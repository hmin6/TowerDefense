using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// Frames the whole floor (every path point, the spawn and the goal, plus a margin) inside the part of
    /// the screen the HUD leaves free, at any aspect ratio. The framing is recomputed when the window is
    /// resized, when the HUD's free area changes, and when a floor's layout changes.
    /// WASD / arrow keys pan, the scroll wheel zooms, plus screen shake. Works while paused.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        public float panSpeed = 18f;
        public float zoomStep = 3f;
        [Tooltip("Closest zoom (meters from the focus point).")]
        public float minDistance = 10f;
        [Tooltip("Furthest zoom, as a multiple of the framed (home) distance.")]
        public float maxZoomOut = 1.6f;
        [Tooltip("How far past the framed area the focus point can be panned (meters).")]
        public float panSlack = 4f;
        [Tooltip("Camera pitch in degrees (looking down at the board).")]
        public float pitch = 52f;
        [Tooltip("Empty space kept around the framed area, in screen pixels at 1080p.")]
        public float framePadding = 12f;

        Vector3 focus;
        Vector3 backDir;
        float distance;
        float shake;

        Camera cam;
        Bounds frame = new Bounds(Vector3.zero, new Vector3(40f, 3f, 26f));
        bool frameDirty = true;
        int lastW, lastH, lastHudVersion = -1;
        float homeDistance = 32f;

        void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            backDir = -transform.forward;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>The area to keep on screen: the floor's path, spawn and goal (with a margin).</summary>
        public void SetFrameBounds(Bounds b)
        {
            frame = b;
            frameDirty = true;
        }

        public void Shake(float amount)
        {
            shake = Mathf.Max(shake, amount);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            // Re-frame on resize, when the HUD's free area changes, or when the floor layout changes.
            var hud = HUD.Instance;
            int hudVersion = hud != null ? hud.SafeAreaVersion : 0;
            if (frameDirty || Screen.width != lastW || Screen.height != lastH || hudVersion != lastHudVersion)
            {
                frameDirty = false;
                lastW = Screen.width;
                lastH = Screen.height;
                lastHudVersion = hudVersion;
                FrameHome();
            }

            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            Vector3 move = Vector3.zero;
            if (InputCompat.Held(GameKey.PanUp)) move += fwd;
            if (InputCompat.Held(GameKey.PanDown)) move -= fwd;
            if (InputCompat.Held(GameKey.PanRight)) move += right;
            if (InputCompat.Held(GameKey.PanLeft)) move -= right;

            focus += move * panSpeed * dt * (distance / 32f);
            Vector3 c = frame.center, e = frame.extents;
            focus.x = Mathf.Clamp(focus.x, c.x - e.x - panSlack, c.x + e.x + panSlack);
            focus.z = Mathf.Clamp(focus.z, c.z - e.z - panSlack, c.z + e.z + panSlack);
            focus.y = 0f;

            bool overHud = hud != null && hud.IsPointerOverHUD(InputCompat.MousePosition);
            float maxDistance = Mathf.Max(minDistance + 1f, homeDistance * maxZoomOut);
            if (!overHud) distance = Mathf.Clamp(distance - InputCompat.Scroll * zoomStep, minDistance, maxDistance);

            Vector3 pos = focus + backDir * distance;
            if (shake > 0f)
            {
                pos += Random.insideUnitSphere * shake;
                shake = Mathf.MoveTowards(shake, 0f, dt * 2.5f);
            }
            transform.position = pos;
        }

        // ------------------------------------------------------------ Framing

        /// <summary>
        /// Puts the camera where the whole frame fits inside the HUD's free area. The HUD offers two
        /// candidate areas (below every top panel, or beside the help panel); the one that shows the
        /// board largest wins.
        /// </summary>
        void FrameHome()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) return;
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            backDir = -transform.forward;

            var hud = HUD.Instance;
            Rect a = new Rect(0f, 0f, 1f, 1f), b = a;
            if (hud != null) hud.GetSafeViewports(out a, out b);

            float pad = framePadding / 1080f;
            Vector3 posA = Solve(Shrink(a, pad), out float depthA);
            Vector3 posB = Solve(Shrink(b, pad), out float depthB);
            Vector3 pos = depthA <= depthB ? posA : posB;

            // Turn the camera position into the rig's focus point (on the ground) and distance.
            Vector3 f = transform.forward;
            float t = f.y < -1e-3f ? -pos.y / f.y : 30f;
            focus = pos + f * t;
            focus.y = 0f;
            distance = t;
            homeDistance = t;
            transform.position = pos;
        }

        static Rect Shrink(Rect r, float pad)
        {
            float px = Mathf.Min(pad, r.width * 0.2f), py = Mathf.Min(pad, r.height * 0.2f);
            return new Rect(r.x + px, r.y + py, Mathf.Max(0.05f, r.width - 2f * px), Mathf.Max(0.05f, r.height - 2f * py));
        }

        /// <summary>
        /// Finds a camera position (with the current rotation and field of view) where every corner of the
        /// frame projects inside <paramref name="safe"/> (viewport coordinates, 0-1, y up), as large as possible.
        /// Each step re-centres the projected box on the safe area, then moves along the view direction by the
        /// ratio it's too big or too small. <paramref name="depth"/> is the camera's distance to the frame centre.
        /// </summary>
        Vector3 Solve(Rect safe, out float depth)
        {
            Quaternion q = transform.rotation;
            Quaternion inv = Quaternion.Inverse(q);
            Vector3 fwd = q * Vector3.forward, right = q * Vector3.right, up = q * Vector3.up;
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * Mathf.Max(0.1f, cam.aspect);

            Vector3 center = frame.center;
            Vector3 ext = frame.extents;
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
                corners[i] = center + new Vector3((i & 1) == 0 ? -ext.x : ext.x, (i & 2) == 0 ? -ext.y : ext.y, (i & 4) == 0 ? -ext.z : ext.z);

            Vector3 pos = center - fwd * 40f;
            for (int iter = 0; iter < 60; iter++)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                bool behind = false;
                foreach (var p in corners)
                {
                    Vector3 l = inv * (p - pos);
                    if (l.z < 0.5f) { behind = true; break; }
                    float vx = 0.5f + l.x / (2f * l.z * tanH);
                    float vy = 0.5f + l.y / (2f * l.z * tanV);
                    minX = Mathf.Min(minX, vx); maxX = Mathf.Max(maxX, vx);
                    minY = Mathf.Min(minY, vy); maxY = Mathf.Max(maxY, vy);
                }
                if (behind) { pos -= fwd * 10f; continue; }

                float dc = Vector3.Dot(center - pos, fwd);
                float cx = (minX + maxX) * 0.5f, cy = (minY + maxY) * 0.5f;
                float ratio = Mathf.Max((maxX - minX) / safe.width, (maxY - minY) / safe.height);
                float shiftX = (cx - safe.center.x) * 2f * dc * tanH;
                float shiftY = (cy - safe.center.y) * 2f * dc * tanV;
                pos += right * shiftX + up * shiftY;
                pos += fwd * (dc - dc * Mathf.Clamp(ratio, 0.5f, 2f));
                if (Mathf.Abs(ratio - 1f) < 0.002f && Mathf.Abs(shiftX) + Mathf.Abs(shiftY) < 0.01f) break;
            }
            depth = Vector3.Dot(center - pos, fwd);
            return pos;
        }
    }
}
