using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// Fires continuously at a set rate at the enemy furthest along the path,
    /// leading the shot to the PREDICTED intercept point (velocity-based by default).
    /// </summary>
    public class Tower : MonoBehaviour
    {
        public static readonly List<Tower> All = new List<Tower>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }

        public TowerDef Def { get; private set; }
        public int TypeIndex { get; private set; }
        public Enemy Target { get; private set; }
        public Vector3 LastAimPoint { get; private set; }

        Transform head;
        Transform muzzle;
        LineRenderer aimLine;
        float cooldown;
        float retargetTimer;
        // Brawler combo: consecutive shots at the same Shadow stack extra damage.
        Enemy comboTarget;
        int comboStacks;
        const float TurnSpeed = 720f;

        public float EffectiveDamage
        {
            get { var gm = GameManager.Instance; return gm != null ? gm.EffectiveDamage(Def) : Def.damage; }
        }

        public float EffectiveFireRate
        {
            get { var gm = GameManager.Instance; return gm != null ? gm.EffectiveFireRate(Def) : Def.fireRate; }
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Init(TowerDef def, int typeIndex, Transform headTransform, Transform muzzleTransform)
        {
            Def = def;
            TypeIndex = typeIndex;
            head = headTransform;
            muzzle = muzzleTransform;
            aimLine = VisualFactory.Line(transform, new Color(def.color.r, def.color.g, def.color.b, 0.8f), 0.05f, "Aim Line");
            aimLine.positionCount = 2;
            aimLine.enabled = false;
            cooldown = 0.25f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool active = gm != null && (gm.State == GameState.Battle || gm.State == GameState.Planning);
            if (!active || Def == null)
            {
                if (aimLine != null) aimLine.enabled = false;
                return;
            }

            float dt = Time.deltaTime;
            cooldown = Mathf.Max(0f, cooldown - dt);
            retargetTimer -= dt;

            if (retargetTimer <= 0f || Target == null || !RoleEffects.CanAffect(Def, Target) || !InRange(Target))
            {
                Target = FindTarget();
                retargetTimer = 0.15f;
            }

            if (Target == null)
            {
                aimLine.enabled = false;
                return;
            }

            Vector3 launch = ComputeShot(Target, out Vector3 aim);
            LastAimPoint = aim;
            if (launch.sqrMagnitude > 1e-4f)
                head.rotation = Quaternion.RotateTowards(head.rotation, Quaternion.LookRotation(launch), TurnSpeed * dt);

            aimLine.enabled = gm.showAimLines;
            if (aimLine.enabled)
            {
                aimLine.SetPosition(0, muzzle.position);
                aimLine.SetPosition(1, aim);
            }

            if (cooldown <= 0f)
            {
                Fire(launch);
                gm.PlaySfx(Def.fireSound, 0.35f);
                cooldown = 1f / Mathf.Max(0.01f, EffectiveFireRate);
            }
        }

        void Fire(Vector3 launch)
        {
            float damage = EffectiveDamage;
            float size = 1f;
            var rs = Def.roleStats;
            if (Def.role == TowerRole.Brawler && rs.maxStacks > 0)
            {
                if (Target == comboTarget) comboStacks = Mathf.Min(comboStacks + 1, rs.maxStacks);
                else { comboTarget = Target; comboStacks = 0; }
                damage *= 1f + rs.stackBonus * comboStacks;
                size = 1f + 0.12f * comboStacks; // the punches visibly grow with the combo
                if (comboStacks == rs.maxStacks && HUD.Instance != null && Target != null)
                    HUD.Instance.Float(Target.AimPoint + Vector3.up * (Target.HeightOffset + 1.3f), $"COMBO x{comboStacks + 1}", Def.color, 20, 0.5f);
            }
            Projectile.Spawn(this, muzzle.position, launch, damage, size);

            // Pixie: the same volley also goes to the next Shadows in range, each with its own predicted aim.
            if (Def.role == TowerRole.Multishot && rs.multishotTargets > 1)
            {
                int extra = rs.multishotTargets - 1;
                foreach (var e in TargetsByPriority())
                {
                    if (extra <= 0) break;
                    if (e == Target) continue;
                    Projectile.Spawn(this, muzzle.position, ComputeShot(e, out _), damage, size);
                    extra--;
                }
            }
        }

        static readonly List<Enemy> candidates = new List<Enemy>();

        /// <summary>Every Shadow this tower can hit right now, best target first.</summary>
        List<Enemy> TargetsByPriority()
        {
            candidates.Clear();
            foreach (var e in Enemy.All)
                if (RoleEffects.CanAffect(Def, e) && InRange(e)) candidates.Add(e);
            candidates.Sort((a, b) => RoleEffects.TargetScore(Def, b).CompareTo(RoleEffects.TargetScore(Def, a)));
            return candidates;
        }

        /// <summary>Returns the launch velocity and the predicted point the shot is aimed at.</summary>
        public Vector3 ComputeShot(Enemy target, out Vector3 aimPoint)
        {
            Vector3 origin = muzzle.position;
            var gm = GameManager.Instance;
            bool pathAware = gm != null && gm.pathAwareAim;

            // Default (assignment spec): predict from CURRENT position + CURRENT velocity.
            Vector3 pos = target.AimPoint, vel = target.Velocity;
            System.Func<float, Vector3> predict;
            if (pathAware) predict = target.PredictPosition;
            else predict = t => pos + vel * t;

            if (Def.ballistic)
                return Aiming.BallisticLaunch(origin, Def.projectileSpeed, Physics.gravity, predict, out aimPoint, out _);

            if (pathAware)
                aimPoint = Aiming.InterceptIterative(origin, Def.projectileSpeed, predict);
            else if (!Aiming.TryIntercept(origin, pos, vel, Def.projectileSpeed, out aimPoint, out _))
                aimPoint = pos;

            return (aimPoint - origin).normalized * Def.projectileSpeed;
        }

        bool InRange(Enemy e)
        {
            Vector3 d = e.AimPoint - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= Def.range * Def.range;
        }

        /// <summary>
        /// "First" targeting: the Shadow in range that is furthest along the path, unless the role says
        /// otherwise (Valkyrie: fastest first; Thor: flyers first). See <see cref="RoleEffects.TargetScore"/>.
        /// </summary>
        Enemy FindTarget()
        {
            Enemy best = null;
            float bestScore = float.MinValue;
            foreach (var e in Enemy.All)
            {
                if (!RoleEffects.CanAffect(Def, e) || !InRange(e)) continue;
                float score = RoleEffects.TargetScore(Def, e);
                if (score > bestScore)
                {
                    best = e;
                    bestScore = score;
                }
            }
            return best;
        }

        /// <summary>Persona "One More": knocking an enemy down gives this tower an instant extra shot.</summary>
        public void OneMore()
        {
            cooldown = 0f;
            if (HUD.Instance != null)
                HUD.Instance.Float(head.position + Vector3.up * 0.8f, "ONE MORE!", new Color(1f, 0.25f, 0.3f), 26, 0.9f);
        }

        void OnDrawGizmosSelected()
        {
            if (Def == null) return;
            Gizmos.color = Def.color;
            Gizmos.DrawWireSphere(transform.position, Def.range);
        }
    }
}
