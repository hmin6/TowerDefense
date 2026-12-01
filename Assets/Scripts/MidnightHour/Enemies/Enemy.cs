using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// A Shadow walking the path. While walking it is a KINEMATIC rigidbody driven along the path.
    /// When hit on its weakness it becomes a DYNAMIC rigidbody, gets launched by real physics
    /// (knockdown), then recovers and walks back onto the path.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }

        public static int AliveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < All.Count; i++) if (All[i].IsAlive) n++;
                return n;
            }
        }

        // Shoved = thrown back by a pushback hit (real physics), like a knockdown but not "down" for an All-Out Attack.
        enum State { Walking, KnockedDown, Shoved, Recovering, Dead }

        public EnemyDef Def { get; private set; }
        public int TypeIndex { get; private set; }
        public float HP { get; private set; }
        /// <summary>Meters travelled along the path (used for "first in line" targeting).</summary>
        public float Distance { get; private set; }
        /// <summary>Current world velocity. Towers read this to lead their shots.</summary>
        public Vector3 Velocity { get; private set; }
        /// <summary>Distance from the ground to this enemy's center.</summary>
        public float HeightOffset { get; private set; }
        /// <summary>Height of this enemy's center above the path: HeightOffset, plus the hover height for flying Shadows.</summary>
        public float RideHeight
        {
            get
            {
                if (Def == null || Def.movement != ShadowMovement.Flying) return HeightOffset;
                var gm = GameManager.Instance;
                return HeightOffset + (gm != null ? gm.flyingHeight : 2.5f);
            }
        }
        public bool IsFlying { get { return Def != null && Def.movement == ShadowMovement.Flying; } }

        public bool IsAlive { get { return state != State.Dead; } }
        public bool IsKnockedDown { get { return state == State.KnockedDown; } }
        public bool IsSlowed { get { return slowTimer > 0f; } }
        public bool IsCursed { get { return curseTimer > 0f; } }
        /// <summary>Stunned (Mazio) or frozen (Mabufu): held in place.</summary>
        public bool IsHeld { get { return holdTimer > 0f; } }
        public bool IsFrozen { get { return holdTimer > 0f && holdIsFreeze; } }
        /// <summary>Normal Shadows only: floor bosses, the boss and treasure Shadows can't be instantly killed.</summary>
        public bool CanBeExecuted { get { return Def != null && Def.rank == ShadowRank.Normal && !Def.blocksAilments; } }
        public float CurrentSpeed { get { return holdTimer > 0f ? 0f : Def.speed * (slowTimer > 0f ? slowMultiplier : 1f); } }
        public Vector3 AimPoint { get { return rb != null ? rb.position : transform.position; } }
        /// <summary>The direction the path runs at this Shadow's place on it (towards the team).</summary>
        public Vector3 PathDirection
        {
            get
            {
                if (path == null) return transform.forward;
                path.Evaluate(Distance, out Vector3 dir);
                return dir;
            }
        }
        /// <summary>Meters of path left before this Shadow reaches the team.</summary>
        public float RemainingDistance { get { return path != null ? Mathf.Max(0f, path.TotalLength - Distance) : 0f; } }

        State state = State.Walking;
        Rigidbody rb;
        EnemyPath path;
        float slowTimer;
        float slowMultiplier = 1f;
        float curseTimer;
        float curseMultiplier = 1f;
        float holdTimer;
        bool holdIsFreeze;
        GameObject iceShell;
        float stunTimer;
        const float RecoverSpeed = 6f;

        void Awake() { rb = GetComponent<Rigidbody>(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <param name="startDistance">Where on the path it appears (0 = the spawn; the Jailer summons at its own feet).</param>
        public void Init(EnemyDef def, int typeIndex, EnemyPath enemyPath, float startDistance = 0f)
        {
            Def = def;
            TypeIndex = typeIndex;
            path = enemyPath;
            HP = def.maxHP;
            Distance = Mathf.Clamp(startDistance, 0f, path.TotalLength);
            if (rb == null) rb = GetComponent<Rigidbody>();

            // Measure how far the model reaches below its pivot so it walks ON the ground.
            transform.position = Vector3.zero;
            Bounds b = VisualFactory.RendererBounds(gameObject);
            HeightOffset = Mathf.Max(0.1f, -b.min.y);

            Vector3 p = path.Evaluate(Distance, out Vector3 dir) + Vector3.up * RideHeight;
            transform.SetPositionAndRotation(p, Flat(dir));
            rb.position = p;
            rb.rotation = transform.rotation;
        }

        static Quaternion Flat(Vector3 dir)
        {
            dir.y = 0f;
            return dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir) : Quaternion.identity;
        }

        /// <summary>Where this enemy will be in t seconds if it keeps following the path (path-aware aim mode).</summary>
        public Vector3 PredictPosition(float t)
        {
            if (state == State.Walking && path != null)
            {
                float d = Mathf.Min(Distance + CurrentSpeed * t, path.TotalLength);
                return path.Evaluate(d, out _) + Vector3.up * RideHeight;
            }
            return AimPoint + Velocity * t;
        }

        void FixedUpdate()
        {
            if (Def == null || path == null) return;
            float dt = Time.fixedDeltaTime;
            if (slowTimer > 0f) slowTimer -= dt;
            if (curseTimer > 0f) curseTimer -= dt;
            if (holdTimer > 0f)
            {
                holdTimer -= dt;
                if (holdTimer <= 0f && iceShell != null) Destroy(iceShell);
            }

            switch (state)
            {
                case State.Walking:
                {
                    float spd = CurrentSpeed;
                    Distance += spd * dt;
                    // The Opulent Hand slips away partway along the path, so it never reaches the team.
                    if (Def.escapeAt > 0f && Distance >= path.TotalLength * Def.escapeAt)
                    {
                        Escape();
                        return;
                    }
                    if (Distance >= path.TotalLength)
                    {
                        ReachedGoal();
                        return;
                    }
                    Vector3 p = path.Evaluate(Distance, out Vector3 dir) + Vector3.up * RideHeight;
                    rb.MovePosition(p);
                    rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Flat(dir), 720f * dt));
                    Velocity = dir * spd;
                    break;
                }
                case State.KnockedDown:
                case State.Shoved:
                {
                    Velocity = rb.GetVelocity();
                    stunTimer -= dt;
                    if (stunTimer <= 0f || rb.position.y < -5f)
                    {
                        rb.isKinematic = true;
                        state = State.Recovering;
                    }
                    break;
                }
                case State.Recovering:
                {
                    Vector3 target = path.Evaluate(Distance, out Vector3 dir) + Vector3.up * RideHeight;
                    Vector3 next = Vector3.MoveTowards(rb.position, target, RecoverSpeed * dt);
                    Velocity = (next - rb.position) / dt;
                    rb.MovePosition(next);
                    Quaternion want = Flat(dir);
                    rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, want, 540f * dt));
                    if ((next - target).sqrMagnitude < 0.0025f && Quaternion.Angle(rb.rotation, want) < 8f)
                        state = State.Walking;
                    break;
                }
            }
        }

        public void ApplySlow(float multiplier, float duration)
        {
            if (!IsAlive || duration <= 0f) return;
            if (Def.blocksAilments) return; // e.g. the Sleeping Table blocks all ailments
            slowMultiplier = Mathf.Min(multiplier, slowTimer > 0f ? slowMultiplier : 1f);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        /// <summary>Cerberus's curse (an ailment): the Shadow takes <paramref name="multiplier"/>x damage from everyone.</summary>
        public void ApplyCurse(float multiplier, float duration)
        {
            if (!IsAlive || duration <= 0f || multiplier <= 1f || Def.blocksAilments) return;
            if (curseTimer <= 0f && HUD.Instance != null)
                HUD.Instance.Float(AimPoint + Vector3.up * (HeightOffset + 0.9f), "CURSED", ElementInfo.GetColor(Element.Dark), 20, 0.8f);
            curseMultiplier = Mathf.Max(multiplier, curseTimer > 0f ? curseMultiplier : 1f);
            curseTimer = Mathf.Max(curseTimer, duration);
        }

        /// <summary>
        /// Io's pushback: real physics throws the Shadow back (a dynamic Rigidbody with an impulse), and its place on
        /// the path moves back by <paramref name="metersBack"/>. It then recovers onto the path from there.
        /// Only a walking Shadow can be shoved, and the final boss can't be.
        /// </summary>
        public void Shove(Vector3 impulse, float metersBack, float time = 0.35f)
        {
            if (!IsAlive || state != State.Walking || Def.IsBoss) return;
            state = State.Shoved;
            stunTimer = time;
            Distance = Mathf.Max(0f, Distance - Mathf.Max(0f, metersBack));
            rb.isKinematic = false;
            rb.useGravity = !IsFlying; // flyers are blown back through the air, not dropped
            rb.AddForce(impulse, ForceMode.VelocityChange);
        }

        /// <summary>
        /// Stun (Mazio) or freeze (Mabufu): an ailment that holds the Shadow in place. The Sleeping Table blocks it,
        /// and the final boss shrugs it off. Returns true if it took hold.
        /// </summary>
        public bool ApplyHold(float duration, bool freeze)
        {
            if (!IsAlive || duration <= 0f || Def.blocksAilments || Def.IsBoss) return false;
            holdTimer = Mathf.Max(holdTimer, duration);
            holdIsFreeze = freeze;
            if (HUD.Instance != null)
                HUD.Instance.Float(AimPoint + Vector3.up * (HeightOffset + 1.1f), freeze ? "FROZEN" : "STUNNED",
                                   ElementInfo.GetColor(freeze ? Element.Ice : Element.Elec), 24, 0.9f);
            if (freeze && iceShell == null)
            {
                Bounds b = VisualFactory.RendererBounds(gameObject);
                iceShell = VisualFactory.Prim(PrimitiveType.Cube, null, b.center, b.size * 1.15f + Vector3.one * 0.1f,
                                              new Color(0.6f, 0.9f, 1f), 0.8f, false, "Ice");
                iceShell.transform.SetParent(transform, true);
                iceShell.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return true;
        }

        void OnDestroy()
        {
            if (iceShell != null) Destroy(iceShell);
        }

        /// <summary>Nemesis's instant kill. Returns true if the Shadow died.</summary>
        public bool Execute()
        {
            if (!IsAlive || !CanBeExecuted) return false;
            if (HUD.Instance != null)
                HUD.Instance.Float(AimPoint + Vector3.up * (HeightOffset + 1f), "EXECUTED", ElementInfo.GetColor(Element.Light), 30, 1f);
            Flash.Spawn(AimPoint, ElementInfo.GetColor(Element.Light), 1.6f, 0.4f);
            HP = 0f;
            Die();
            return true;
        }

        /// <summary>Deals damage with Persona-style weakness / resist rules. Returns what happened.</summary>
        /// <param name="attacker">Who gets the weakness-hit SP when there's no tower (a skill). A tower's owner wins otherwise.</param>
        public HitResult TakeDamage(float amount, Element element, Vector3 hitDirection, Tower source,
                                    PartyMember attacker = PartyMember.None)
        {
            if (!IsAlive) return HitResult.None;
            var gm = GameManager.Instance;
            float weakMult = gm != null ? gm.weaknessMultiplier : 1.5f;
            float resistMult = gm != null ? gm.resistMultiplier : 0.5f;

            // Almighty (and None) ignore affinities. If a type is somehow listed as both, the weakness wins.
            bool weak = Def.IsWeakTo(element);
            bool resist = !weak && Def.Resists(element);
            // Lakshmi: inside her aura, resistances don't apply (weaknesses still do).
            bool broken = resist && RoleEffects.ResistBrokenAt(AimPoint);
            if (broken) resist = false;

            float dmg = amount * (weak ? weakMult : resist ? resistMult : 1f);
            if (curseTimer > 0f) dmg *= curseMultiplier;
            HP -= dmg;

            var hud = HUD.Instance;
            Vector3 above = AimPoint + Vector3.up * (HeightOffset + 0.6f);
            if (hud != null)
            {
                hud.Float(AimPoint, Mathf.RoundToInt(dmg).ToString(), Color.white, 18, 0.6f);
                if (weak) hud.Float(above, "WEAK!", new Color(1f, 0.85f, 0.2f), 30, 0.9f);
                else if (resist) hud.Float(above, "RESIST", new Color(0.65f, 0.65f, 0.7f), 20, 0.7f);
                else if (broken) hud.Float(above, "RESIST BROKEN", new Color(1f, 0.6f, 0.8f), 20, 0.7f);
            }

            // A weakness hit gives the attacker's owner a little SP (STORY.md §2).
            if (weak && gm != null)
                gm.OnWeaknessHit(source != null && source.Def != null ? source.Def.user : attacker, AimPoint);

            if (HP <= 0f)
            {
                Die();
                return HitResult.Killed;
            }

            if (weak && state == State.Walking && !Def.IsBoss)
            {
                KnockDown(hitDirection);
                if (gm != null) gm.PlaySfx(gm.weakSound, 0.7f);
                return HitResult.Knockdown;
            }
            return weak ? HitResult.Weak : resist ? HitResult.Resisted : HitResult.Normal;
        }

        void KnockDown(Vector3 hitDirection)
        {
            var gm = GameManager.Instance;
            state = State.KnockedDown;
            stunTimer = gm != null ? gm.knockdownDuration : 1.5f;

            Vector3 push = hitDirection;
            push.y = 0f;
            if (push.sqrMagnitude < 1e-4f) push = -transform.forward;
            push.Normalize();

            rb.isKinematic = false;
            rb.useGravity = true; // flyers are knocked out of the air
            rb.AddForce(push * 2.5f + Vector3.up * 4.5f, ForceMode.VelocityChange);
            rb.AddTorque(Random.onUnitSphere * 6f, ForceMode.VelocityChange);

            if (HUD.Instance != null)
                HUD.Instance.Float(AimPoint + Vector3.up * (HeightOffset + 1.2f), "DOWN", new Color(1f, 0.3f, 0.3f), 24, 0.9f);
        }

        void Die()
        {
            state = State.Dead;
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnEnemyKilled(this);
                gm.PlaySfx(Def.deathSound, 0.6f);
            }
            Factory.Shatter(AimPoint, Def.color, Def.IsBoss ? 24 : 7, Def.IsBoss ? 0.5f : 0.25f);
            Destroy(gameObject);
        }

        void ReachedGoal()
        {
            state = State.Dead;
            if (GameManager.Instance != null) GameManager.Instance.EnemyReachedGoal(this);
            Destroy(gameObject);
        }

        /// <summary>A treasure Shadow gets away: a golden poof, and it's gone. No game over, no reward.</summary>
        void Escape()
        {
            state = State.Dead;
            Flash.Spawn(AimPoint, Def.color, 1.8f, 0.45f);
            Flash.Spawn(AimPoint + Vector3.up * 0.6f, Color.white, 0.9f, 0.3f);
            if (GameManager.Instance != null) GameManager.Instance.OnTreasureEscaped(this);
            Destroy(gameObject);
        }
    }
}
