using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// A real Rigidbody projectile (gravity on for ballistic shots). Each physics step it sphere-casts
    /// along the distance it just travelled, so even fast shots never tunnel through an enemy.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> All = new List<Projectile>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }

        static readonly RaycastHit[] hitBuffer = new RaycastHit[16];
        static readonly Collider[] overlapBuffer = new Collider[64];

        Tower source;
        TowerDef def;
        float damage;
        Rigidbody rb;
        TrailRenderer trail;
        Vector3 lastPos;
        float radius;
        float life;
        bool done;
        int piercesLeft;
        readonly HashSet<Enemy> pierced = new HashSet<Enemy>();
        static readonly List<RaycastHit> sorted = new List<RaycastHit>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <param name="damage">This shot's damage (negative = the tower's current damage).</param>
        /// <param name="sizeScale">Visual size multiplier (Polydeuces's combo punches grow).</param>
        public static Projectile Spawn(Tower source, Vector3 origin, Vector3 velocity, float damage = -1f, float sizeScale = 1f)
        {
            var def = source.Def;
            var go = VisualFactory.Prim(PrimitiveType.Sphere, null, origin, Vector3.one * def.projectileScale * sizeScale,
                                        def.color, 2.5f, keepCollider: false, name: def.displayName + " Shot");
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(go.transform, false);
            var tr = trailGo.AddComponent<TrailRenderer>();
            tr.time = def.ballistic ? 0.4f : def.roleStats.pierce > 0 ? 0.35f : 0.18f; // piercing rounds leave a long tracer
            tr.startWidth = def.projectileScale * sizeScale * 0.9f;
            tr.endWidth = 0f;
            tr.sharedMaterial = VisualFactory.Unlit(Color.white);
            tr.startColor = def.color;
            tr.endColor = new Color(def.color.r, def.color.g, def.color.b, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = def.ballistic;
            rb.mass = 0.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.SetVelocity(velocity);

            var p = go.AddComponent<Projectile>();
            p.source = source;
            p.def = def;
            p.damage = damage >= 0f ? damage : source.EffectiveDamage;
            p.piercesLeft = Mathf.Max(0, def.roleStats.pierce);
            p.rb = rb;
            p.trail = tr;
            p.lastPos = origin;
            p.radius = Mathf.Max(0.05f, def.projectileScale * 0.5f);
            return p;
        }

        void FixedUpdate()
        {
            if (done) return;
            life += Time.fixedDeltaTime;

            Vector3 pos = rb.position;
            Vector3 delta = pos - lastPos;
            float dist = delta.magnitude;
            if (dist > 1e-4f)
            {
                Vector3 dir = delta / dist;
                int n = Physics.SphereCastNonAlloc(lastPos, radius, dir, hitBuffer, dist, ~0, QueryTriggerInteraction.Ignore);
                sorted.Clear();
                for (int i = 0; i < n; i++) sorted.Add(hitBuffer[i]);
                sorted.Sort((a, b) => a.distance.CompareTo(b.distance));

                // Nearest first. A piercing round (Palladion) passes through Shadows until it runs out of pierces.
                foreach (var h in sorted)
                {
                    var col = h.collider;
                    if (col == null) continue;
                    if (col.GetComponentInParent<Tower>() != null) continue;
                    if (col.GetComponent<Debris>() != null) continue;

                    var enemy = col.GetComponentInParent<Enemy>();
                    bool ground = enemy == null && col.GetComponentInParent<GroundMarker>() != null;
                    if (enemy != null && (!enemy.IsAlive || pierced.Contains(enemy))) continue;
                    if (enemy != null && def.roleStats.groundOnly && enemy.IsFlying) continue; // flies over ground-only shots
                    if (enemy == null && !ground) continue;

                    // A distance of 0 means we started inside the collider; Unity reports point = zero then.
                    Vector3 point = h.distance > 0f ? h.point : lastPos;
                    if (enemy != null && piercesLeft > 0)
                    {
                        pierced.Add(enemy);
                        piercesLeft--;
                        ApplyHit(enemy, dir);
                        Flash.Spawn(point, def.color, 0.45f, 0.15f);
                        continue;
                    }
                    Impact(point, enemy, dir);
                    return;
                }
            }

            lastPos = pos;
            if (life > 8f || pos.y < -5f) Destroy(gameObject);
        }

        void Impact(Vector3 point, Enemy enemy, Vector3 travelDir)
        {
            done = true;
            if (def.role == TowerRole.Trapper)
            {
                // Jack Frost's lob doesn't hurt on landing: it plants a frost mine where it comes down.
                FrostMine.Spawn(source, def, point, damage);
            }
            else if (def.splashRadius > 0.01f)
            {
                Explode(point);
                Flash.Spawn(point, def.color, def.splashRadius, 0.35f);
                if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.12f);
            }
            else
            {
                if (enemy != null) ApplyHit(enemy, travelDir);
                Flash.Spawn(point, def.color, 0.5f, 0.2f);
            }

            // Let the trail fade out on its own instead of popping.
            if (trail != null)
            {
                trail.transform.SetParent(null, true);
                trail.autodestruct = true;
                trail.emitting = false;
            }
            Destroy(gameObject);
        }

        void ApplyHit(Enemy enemy, Vector3 dir)
        {
            RoleEffects.Hit(def, source, enemy, damage, dir);
        }

        void Explode(Vector3 point)
        {
            int n = Physics.OverlapSphereNonAlloc(point, def.splashRadius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            var hitEnemies = new HashSet<Enemy>();
            for (int i = 0; i < n; i++)
            {
                var col = overlapBuffer[i];
                var e = col.GetComponentInParent<Enemy>();
                // Ground splash (Hermes) misses flying Shadows (STORY.md default).
                if (e != null && RoleEffects.CanAffect(def, e) && hitEnemies.Add(e))
                {
                    Vector3 dir = e.AimPoint - point;
                    ApplyHit(e, dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up);
                }
            }

            // Shove any loose physics bodies (knocked-down Shadows, debris) for extra juice.
            n = Physics.OverlapSphereNonAlloc(point, def.splashRadius * 1.5f, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var body = overlapBuffer[i].attachedRigidbody;
                if (body != null && !body.isKinematic)
                    body.AddExplosionForce(6f, point, def.splashRadius * 1.5f, 0.8f, ForceMode.VelocityChange);
            }
        }
    }
}
