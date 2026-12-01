using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// A summoned Persona's presence: a soft glow and rising motes in its colour (with a small light), and a burst of
    /// blue flame whenever it fires or its owner uses a skill. Built with particles at runtime, so it needs no assets.
    /// </summary>
    public class PersonaAura : MonoBehaviour
    {
        static readonly Color FlameInner = new Color(0.55f, 0.85f, 1f, 0.95f);
        static readonly Color FlameOuter = new Color(0.12f, 0.35f, 1f, 0f);

        ParticleSystem motes;
        ParticleSystem flames;
        Light glow;
        float baseIntensity = 1.4f;
        Color baseColor;
        float flash;

        /// <param name="anchor">Where the figure (or orb) is: the aura wraps around it.</param>
        /// <param name="height">How tall the figure is, so the aura and flames fit it.</param>
        public void Init(Color color, Transform anchor, float height)
        {
            Vector3 mid = Vector3.up * height * 0.5f;

            // The aura: motes in the Persona's colour drifting up around the figure, plus a soft coloured light.
            motes = VisualFactory.Particles(anchor, "Aura", mid);
            var m = motes.main;
            m.loop = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            m.startColor = new Color(color.r, color.g, color.b, 0.55f);
            m.gravityModifier = -0.08f; // they float upward
            m.maxParticles = 60;
            var e = motes.emission;
            e.rateOverTime = 16f;
            var s = motes.shape;
            s.shapeType = ParticleSystemShapeType.Box;          // a column around the figure
            s.scale = new Vector3(0.9f, height, 0.9f);
            var col = motes.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(new Color(color.r, color.g, color.b, 0.6f), new Color(color.r, color.g, color.b, 0f));
            motes.Play();

            var lightGo = new GameObject("Aura Light");
            lightGo.transform.SetParent(anchor, false);
            lightGo.transform.localPosition = mid;
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = baseColor = color;
            glow.range = 3.2f;
            glow.intensity = baseIntensity;
            glow.shadows = LightShadows.None;

            // Blue flame, burst on demand (Flare): licks upward from the figure, bright at the core, fading to deep blue.
            flames = VisualFactory.Particles(anchor, "Blue Flame", Vector3.up * height * 0.3f);
            var f = flames.main;
            f.loop = false;
            f.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            f.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            f.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            f.startColor = FlameInner;
            f.maxParticles = 120;
            var fe = flames.emission;
            fe.rateOverTime = 0f;
            var fs = flames.shape;
            fs.shapeType = ParticleSystemShapeType.Cone;
            fs.angle = 18f;
            fs.radius = 0.35f;
            fs.rotation = new Vector3(-90f, 0f, 0f); // the cone points up
            var fc = flames.colorOverLifetime;
            fc.enabled = true;
            fc.color = Fade(FlameInner, FlameOuter);
            var fsz = flames.sizeOverLifetime;
            fsz.enabled = true;
            fsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        }

        static ParticleSystem.MinMaxGradient Fade(Color from, Color to)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                      new[] { new GradientAlphaKey(from.a, 0f), new GradientAlphaKey(to.a, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        /// <summary>A blue-flame shimmer: a few particles for a shot, a big burst for a skill.</summary>
        public void Flare(int particles)
        {
            if (flames != null) flames.Emit(Mathf.Max(1, particles));
            flash = Mathf.Max(flash, Mathf.Clamp01(particles / 20f));
        }

        void Update()
        {
            if (glow == null) return;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
            glow.intensity = baseIntensity + flash * 2.5f;
            glow.color = Color.Lerp(baseColor, new Color(0.45f, 0.7f, 1f), flash); // flares blue, settles back
        }
    }
}
