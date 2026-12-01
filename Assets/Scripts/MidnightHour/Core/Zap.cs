using UnityEngine;

namespace MidnightHour
{
    /// <summary>A short-lived jagged bolt between two points (Oberon's chain lightning, the Jailer's chains).</summary>
    public class Zap : MonoBehaviour
    {
        LineRenderer line;
        Color color;
        float age, life;

        public static void Spawn(Vector3 a, Vector3 b, Color color, float width = 0.12f, float life = 0.25f, float jag = 0.35f)
        {
            var go = new GameObject("Zap");
            var z = go.AddComponent<Zap>();
            z.color = color;
            z.life = Mathf.Max(0.05f, life);
            z.line = VisualFactory.Line(go.transform, color, width, "Bolt");
            const int segments = 7;
            z.line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = Vector3.Lerp(a, b, t);
                if (i > 0 && i < segments) p += Random.insideUnitSphere * jag;
                z.line.SetPosition(i, p);
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(age / life);
            if (line != null) line.startColor = line.endColor = new Color(color.r, color.g, color.b, a);
            if (age >= life) Destroy(gameObject);
        }
    }
}
