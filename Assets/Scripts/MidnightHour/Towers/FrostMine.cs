using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// Jack Frost's frost mine (the Trapper role). It sits on the path and checks a physics overlap sphere every
    /// physics step. When a ground Shadow steps in, it bursts: damage (and a chill) to every ground Shadow in the
    /// burst radius. Flying Shadows pass over it. Mines expire after a while, and each Jack Frost has a cap.
    /// </summary>
    public class FrostMine : MonoBehaviour
    {
        public static readonly List<FrostMine> All = new List<FrostMine>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }

        static readonly Collider[] overlap = new Collider[32];

        public Tower Owner { get; private set; }
        TowerDef def;
        float damage;
        float age;
        bool burst;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static FrostMine Spawn(Tower owner, TowerDef def, Vector3 groundPoint, float damage)
        {
            var root = new GameObject(def.displayName + " Mine");
            root.transform.position = new Vector3(groundPoint.x, 0.05f, groundPoint.z);
            VisualFactory.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.9f, 0.04f, 0.9f), def.color, 1.2f);
            var spike = VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.28f, 0.45f, 0.28f),
                                           Color.Lerp(def.color, Color.white, 0.4f), 1.6f);
            spike.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            var spin = spike.AddComponent<Spin>();
            spin.degreesPerSecond = new Vector3(0f, 120f, 0f);
            spin.bobHeight = 0.08f;

            var mine = root.AddComponent<FrostMine>();
            mine.Owner = owner;
            mine.def = def;
            mine.damage = damage;
            Flash.Spawn(root.transform.position, def.color, 0.8f, 0.25f);
            return mine;
        }

        public static int CountFor(Tower owner)
        {
            int n = 0;
            foreach (var m in All) if (m != null && m.Owner == owner) n++;
            return n;
        }

        public static void ClearAll()
        {
            foreach (var m in new List<FrostMine>(All)) if (m != null) { m.gameObject.SetActive(false); Destroy(m.gameObject); }
        }

        void FixedUpdate()
        {
            if (burst || def == null) return;
            age += Time.fixedDeltaTime;
            var rs = def.roleStats;
            if (rs.mineLife > 0f && age >= rs.mineLife)
            {
                Destroy(gameObject);
                return;
            }

            // Triggered by a physics overlap: any ground Shadow touching the mine.
            Vector3 at = transform.position;
            int n = Physics.OverlapSphereNonAlloc(at, Mathf.Max(0.2f, rs.mineTriggerRadius), overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var e = overlap[i].GetComponentInParent<Enemy>();
                if (e != null && RoleEffects.CanAffect(def, e))
                {
                    Burst(at);
                    return;
                }
            }
        }

        void Burst(Vector3 at)
        {
            burst = true;
            float radius = Mathf.Max(0.5f, def.roleStats.mineBurstRadius);
            var hit = new HashSet<Enemy>();
            int n = Physics.OverlapSphereNonAlloc(at, radius, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var e = overlap[i].GetComponentInParent<Enemy>();
                if (e == null || !hit.Add(e)) continue;
                Vector3 dir = e.AimPoint - at;
                RoleEffects.Hit(def, Owner, e, damage, dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up);
            }
            Flash.Spawn(at + Vector3.up * 0.3f, def.color, radius, 0.35f);
            Destroy(gameObject);
        }
    }
}
