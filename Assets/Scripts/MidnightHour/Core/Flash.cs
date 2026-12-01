using UnityEngine;

namespace MidnightHour
{
    /// <summary>Expanding, fading sphere used for hits and explosions.</summary>
    public class Flash : MonoBehaviour
    {
        public float targetRadius = 1f;
        public float life = 0.3f;
        public Color color = Color.white;
        [Tooltip("A flat disc on the ground instead of a sphere (Melchizedek's pulse).")]
        public bool flat;

        float age;
        Material mat;

        public static void Spawn(Vector3 pos, Color color, float radius, float life = 0.3f, bool flat = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Flash";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.2f;
            var f = go.AddComponent<Flash>();
            f.targetRadius = radius;
            f.life = life;
            f.color = color;
            f.flat = flat;
        }

        void Start()
        {
            var r = GetComponent<Renderer>();
            mat = VisualFactory.Unlit(color, shared: false);
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / life);
            float s = Mathf.Lerp(0.2f, targetRadius * 2f, Mathf.Sqrt(t));
            transform.localScale = flat ? new Vector3(s, 0.04f, s) : Vector3.one * s;
            if (mat != null) mat.color = new Color(color.r, color.g, color.b, (1f - t) * 0.7f);
            if (t >= 1f) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
