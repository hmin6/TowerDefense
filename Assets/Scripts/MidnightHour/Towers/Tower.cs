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

        /// <summary>Fire rate with bonds and Sarasvati's aura (if this tower stands in it).</summary>
        public float EffectiveFireRate
        {
            get
            {
                var gm = GameManager.Instance;
                float rate = gm != null ? gm.EffectiveFireRate(Def) : Def.fireRate;
                if (orgiaTimer > 0f) rate *= orgiaMultiplier;
                return rate * (1f + RoleEffects.SupportBonusAt(transform.position, this));
            }
        }

        /// <summary>True while the Jailer's chains hold this tower: it can't turn, fire, or use its aura (STORY.md §4).</summary>
        public bool IsChained { get { return chainTimer > 0f; } }

        float chainTimer;
        GameObject chains;

        /// <summary>The Jailer binds this tower for <paramref name="seconds"/>.</summary>
        public void Chain(float seconds)
        {
            chainTimer = Mathf.Max(chainTimer, seconds);
            if (chains == null)
            {
                chains = new GameObject("Chains");
                chains.transform.SetParent(transform, false);
                Color c = new Color(0.42f, 0.4f, 0.36f);
                float h = Mathf.Max(0.5f, Def.height);
                for (int i = 0; i < 3; i++)
                    VisualFactory.Prim(PrimitiveType.Cylinder, chains.transform, new Vector3(0f, h * (0.25f + 0.3f * i), 0f),
                                       new Vector3(1.05f, 0.05f, 1.05f), c, 0.1f);
                VisualFactory.Prim(PrimitiveType.Cube, chains.transform, new Vector3(0f, h * 0.5f, -0.55f), new Vector3(0.3f, 0.36f, 0.14f),
                                   new Color(0.85f, 0.66f, 0.24f), 0.6f, false, "Padlock");
            }
            chains.SetActive(true);
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        Transform figure;

        /// <param name="figureTransform">The Persona's figure standing on the pillar (null for the placeholder orb). It turns with the aim, upright.</param>
        public void Init(TowerDef def, int typeIndex, Transform headTransform, Transform muzzleTransform, Transform figureTransform = null)
        {
            Def = def;
            TypeIndex = typeIndex;
            head = headTransform;
            muzzle = muzzleTransform;
            figure = figureTransform;
            aimLine = VisualFactory.Line(transform, new Color(def.color.r, def.color.g, def.color.b, 0.8f), 0.05f, "Aim Line");
            aimLine.positionCount = 2;
            aimLine.enabled = false;
            cooldown = 0.25f;

            // Aura towers (Sarasvati, Lakshmi) show their aura as a ring on the ground.
            if (def.roleStats.auraRadius > 0f)
            {
                auraRing = VisualFactory.Line(transform, new Color(def.color.r, def.color.g, def.color.b, 0.55f), 0.08f, "Aura Ring");
                VisualFactory.SetCircle(auraRing, transform.position, def.roleStats.auraRadius);
            }
            // A glowing disc at the base, lit while Sarasvati's aura speeds this tower up.
            buffMarker = VisualFactory.Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.7f, 0.02f, 1.7f),
                                            new Color(0.55f, 0.95f, 0.85f), 1.5f, false, "Aura Buff");
            buffMarker.SetActive(false);
        }

        LineRenderer auraRing;
        GameObject buffMarker;
        float spFloatTimer;

        // Aigis's Orgia Mode: a fire-rate burst, then an overheat that stops the tower.
        float orgiaTimer, orgiaMultiplier = 1f, overheatTimer, pendingOverheat;
        public bool InOrgiaMode { get { return orgiaTimer > 0f; } }
        public bool IsOverheated { get { return overheatTimer > 0f; } }

        public void StartOrgia(float seconds, float fireRateMultiplier, float overheatSeconds)
        {
            orgiaTimer = seconds;
            orgiaMultiplier = Mathf.Max(1f, fireRateMultiplier);
            pendingOverheat = overheatSeconds;
            cooldown = 0f;
            Flash.Spawn(head.position, Def.color, 2f, 0.4f);
            if (HUD.Instance != null) HUD.Instance.Float(head.position + Vector3.up, "ORGIA MODE", new Color(1f, 0.5f, 0.2f), 30, 1.2f);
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

            if (buffMarker != null) buffMarker.SetActive(RoleEffects.SupportBonusAt(transform.position, this) > 0f);

            if (chainTimer > 0f)
            {
                chainTimer -= dt;
                if (chainTimer <= 0f && chains != null) chains.SetActive(false);
                if (aimLine != null) aimLine.enabled = false;
                return; // bound by the Jailer's chains: no turning, no firing
            }

            if (orgiaTimer > 0f)
            {
                orgiaTimer -= dt;
                if (orgiaTimer <= 0f && pendingOverheat > 0f)
                {
                    overheatTimer = pendingOverheat;
                    if (HUD.Instance != null) HUD.Instance.Float(head.position + Vector3.up, "OVERHEAT", new Color(0.7f, 0.7f, 0.75f), 26, 1.2f);
                }
            }
            if (overheatTimer > 0f)
            {
                overheatTimer -= dt;
                if (aimLine != null) aimLine.enabled = false;
                return; // cooling down: no turning, no firing
            }
            if (Def.role == TowerRole.SpBattery && gm.State == GameState.Battle && Def.roleStats.spPerSecond > 0f)
            {
                // Thoth's regeneration itself runs in GameManager; this just shows it.
                spFloatTimer -= dt;
                if (spFloatTimer <= 0f && HUD.Instance != null)
                {
                    spFloatTimer = 2f;
                    HUD.Instance.Float(head.position + Vector3.up * 0.9f, $"+{Def.roleStats.spPerSecond * 2f:0} SP", new Color(0.55f, 0.75f, 1f), 20, 1.1f);
                }
            }

            // Melchizedek has no projectile and no aim: he pulses around himself.
            if (Def.role == TowerRole.Pulse)
            {
                UpdatePulse(dt);
                return;
            }

            if (retargetTimer <= 0f || Target == null || !RoleEffects.CanTarget(Def, Target) || !InRange(Target))
            {
                Target = FindTarget();
                retargetTimer = 0.15f;
            }

            if (Target == null)
            {
                aimLine.enabled = false;
                // Jack Frost keeps trapping his stretch of corridor even when nothing is in range yet.
                if (Def.role == TowerRole.Trapper && gm.State == GameState.Battle) PlantIdleMine(gm);
                return;
            }

            // Jack Frost: at his mine cap, he holds his fire until a mine bursts or melts.
            if (Def.role == TowerRole.Trapper && FrostMine.CountFor(this) >= Def.roleStats.mineCap)
            {
                aimLine.enabled = false;
                return;
            }

            Vector3 launch = ComputeShot(Target, out Vector3 aim);
            LastAimPoint = aim;
            if (launch.sqrMagnitude > 1e-4f)
                head.rotation = Quaternion.RotateTowards(head.rotation, Quaternion.LookRotation(launch), TurnSpeed * dt);
            if (figure != null) figure.rotation = Quaternion.Euler(0f, head.eulerAngles.y, 0f);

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

        PersonaAura aura;

        /// <summary>The blue-flame shimmer (a few particles per shot, a burst for a skill).</summary>
        public void Flare(int particles)
        {
            if (aura == null) aura = GetComponent<PersonaAura>();
            if (aura != null) aura.Flare(particles);
        }

        void Fire(Vector3 launch)
        {
            Flare(5);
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

        // ---- Pulse (Melchizedek)

        void UpdatePulse(float dt)
        {
            if (aimLine != null) aimLine.enabled = false;
            head.Rotate(0f, 60f * dt, 0f, Space.World); // he hovers and turns instead of aiming
            if (cooldown > 0f) return;
            bool any = false;
            foreach (var e in Enemy.All)
                if (RoleEffects.CanAffect(Def, e) && InRange(e)) { any = true; break; }
            if (!any) return;

            cooldown = 1f / Mathf.Max(0.01f, EffectiveFireRate);
            Flare(14);
            float damage = EffectiveDamage;
            Vector3 c = transform.position;
            foreach (var e in new List<Enemy>(Enemy.All))
            {
                if (!RoleEffects.CanAffect(Def, e) || !InRange(e)) continue;
                Vector3 dir = e.AimPoint - c;
                dir.y = 0f;
                RoleEffects.Hit(Def, this, e, damage, dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up);
            }
            Flash.Spawn(c + Vector3.up * 0.3f, Def.color, Def.range, 0.45f, flat: true);
            Flash.Spawn(head.position, Def.color, 1.2f, 0.3f);
            GameManager.Instance.PlaySfx(Def.fireSound, 0.35f);
        }

        // ---- Trapper (Jack Frost)

        List<Vector3> trapSpots;

        /// <summary>No Shadow in range: lob a mine onto a random stretch of path within range (up to the cap).</summary>
        void PlantIdleMine(GameManager gm)
        {
            if (cooldown > 0f || FrostMine.CountFor(this) >= Def.roleStats.mineCap) return;
            if (trapSpots == null)
            {
                trapSpots = new List<Vector3>();
                var path = EnemyPath.Instance;
                if (path != null)
                    for (float d = 0f; d <= path.TotalLength; d += 1f)
                    {
                        Vector3 p = path.Evaluate(d, out _);
                        Vector3 off = p - transform.position;
                        off.y = 0f;
                        if (off.magnitude <= Def.range - 0.5f) trapSpots.Add(p);
                    }
            }
            if (trapSpots.Count == 0) return;
            Vector3 spot = trapSpots[Random.Range(0, trapSpots.Count)];
            Vector3 launch = Aiming.BallisticLaunch(muzzle.position, Def.projectileSpeed, Physics.gravity, t => spot, out _, out _);
            if (launch.sqrMagnitude > 1e-4f)
                head.rotation = Quaternion.LookRotation(launch);
            Projectile.Spawn(this, muzzle.position, launch, EffectiveDamage);
            Flare(5);
            cooldown = 1f / Mathf.Max(0.01f, EffectiveFireRate);
        }

        static readonly List<Enemy> candidates = new List<Enemy>();

        /// <summary>Every Shadow this tower can hit right now, best target first.</summary>
        List<Enemy> TargetsByPriority()
        {
            candidates.Clear();
            foreach (var e in Enemy.All)
                if (RoleEffects.CanTarget(Def, e) && InRange(e)) candidates.Add(e);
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
                if (!RoleEffects.CanTarget(Def, e) || !InRange(e)) continue;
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
