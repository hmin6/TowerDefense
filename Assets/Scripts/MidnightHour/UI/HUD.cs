using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// The whole UI, drawn with IMGUI so it needs no Canvas, prefabs or TextMeshPro setup.
    /// Everything is laid out on a virtual 1080p-tall canvas and scaled to the real screen.
    /// Style: red / black / white slanted panels.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        public bool showHelp = true;
        [Tooltip("Font for headers, banners, buttons and names (set by GameBootstrap; the bundled Bebas Neue by default).")]
        public Font displayFont;

        const float RefHeight = 1080f;
        const float H = RefHeight;
        const float BannerLife = 1.8f;

        static readonly Color Red = new Color(0.86f, 0.06f, 0.12f);
        static readonly Color Panel = new Color(0.03f, 0.03f, 0.04f, 0.92f);
        static readonly Color White = new Color(0.97f, 0.97f, 0.97f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.2f);
        static readonly Color Grey = new Color(0.62f, 0.62f, 0.66f);

        class FloatEntry
        {
            public Vector3 world;
            public string text;
            public Color color;
            public float age;
            public float life;
            public int size;
        }

        readonly List<Rect> blockers = new List<Rect>();
        readonly List<FloatEntry> floats = new List<FloatEntry>();
        int blockerFrame = -1;
        float scale = 1f;
        float W { get { return Screen.width / scale; } }

        string bannerText;
        Color bannerColor = Color.white;
        float bannerAge = 99f;

        Texture2D tex;
        GUIStyle sBody, sSmall, sHeader, sTitle, sTitleCenter, sCenter, sBanner, sFloat, sButton, sTiny;
        GUIStyle sCardTitle, sMini, sMiniWrap, sTagRight, sHint;
        bool stylesBuilt;

        void Awake()
        {
            Instance = this;
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (tex != null) Destroy(tex);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bannerAge += dt;
            noticeAge += dt;
            UpdateFuuka(dt);
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                floats[i].age += dt;
                if (floats[i].age >= floats[i].life) floats.RemoveAt(i);
            }
            if (InputCompat.Down(GameKey.Help)) showHelp = !showHelp;
        }

        // ------------------------------------------------------------ Public API

        public void Float(Vector3 world, string text, Color color, int size = 22, float life = 0.9f)
        {
            if (floats.Count > 90) floats.RemoveAt(0);
            floats.Add(new FloatEntry { world = world, text = text, color = color, size = size, life = life });
        }

        public void Banner(string text, Color color)
        {
            bannerText = text;
            bannerColor = color;
            bannerAge = 0f;
        }

        // ---- a small notice (e.g. the music volume), top centre, for a moment
        string notice;
        float noticeAge = 99f;

        public void Notice(string text)
        {
            notice = text;
            noticeAge = 0f;
        }

        void DrawNotice()
        {
            if (string.IsNullOrEmpty(notice) || noticeAge > 1.4f) return;
            float a = noticeAge < 1f ? 1f : 1f - (noticeAge - 1f) / 0.4f;
            Rect r = new Rect((W - 260f) * 0.5f, 196f, 260f, 40f);
            Fill(r, new Color(0f, 0f, 0f, 0.8f * a));
            Text(r, notice, sButton, new Color(1f, 1f, 1f, a), false);
        }

        // ---- Fuuka, the navigator: one line at a time, queued, each shown long enough to read.
        readonly List<string> fuukaQueue = new List<string>();
        string fuukaLine;
        float fuukaAge, fuukaLife;

        public void Fuuka(string line, bool interrupt = false)
        {
            if (interrupt)
            {
                fuukaQueue.Clear();
                ShowFuuka(line);
                return;
            }
            if (fuukaLine == null) ShowFuuka(line);
            else
            {
                if (fuukaQueue.Count >= 2) fuukaQueue.RemoveAt(0); // keep the newest
                fuukaQueue.Add(line);
            }
        }

        void ShowFuuka(string line)
        {
            fuukaLine = line;
            fuukaAge = 0f;
            fuukaLife = Mathf.Clamp(2.5f + line.Length * 0.045f, 3.5f, 9f);
        }

        void UpdateFuuka(float dt)
        {
            if (fuukaLine == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.ScanOpen) return; // hidden behind the scan: don't let her line time out unseen
            fuukaAge += dt;
            if (fuukaAge < fuukaLife) return;
            fuukaLine = null;
            if (fuukaQueue.Count > 0)
            {
                ShowFuuka(fuukaQueue[0]);
                fuukaQueue.RemoveAt(0);
            }
        }

        /// <summary>The line Fuuka is saying right now (null if none).</summary>
        public string FuukaLine { get { return fuukaLine; } }

        // ------------------------------------------------------------ Free screen area (for the camera, #22)

        // Two candidate areas the board can be framed in (virtual 1080p coords):
        //   A = below every top panel (status and help), full width
        //   B = below the status panel, left of the help panel
        // Both end above the tower bar (and the strip above it for the start button).
        Rect safeA = new Rect(0, 0, 1920, 1080), safeB = new Rect(0, 0, 1920, 1080);
        float safeW = 1920f;

        /// <summary>Changes whenever the free area changes (resize, help toggled, the tower bar grows), so the camera re-frames.</summary>
        public int SafeAreaVersion { get; private set; }

        /// <summary>The two candidate free areas as viewport rects (0-1, y up). The camera uses whichever shows the board largest.</summary>
        public void GetSafeViewports(out Rect a, out Rect b)
        {
            a = ToViewport(safeA);
            b = ToViewport(safeB);
        }

        Rect ToViewport(Rect g)
        {
            float w = Mathf.Max(1f, safeW);
            return new Rect(g.x / w, 1f - g.yMax / H, g.width / w, g.height / H);
        }

        const float StatusBottom = 190f;

        void UpdateSafeArea(GameManager gm)
        {
            float top = StatusBottom;
            float bottom = gm.Towers.Count > 0 ? LayoutBar(gm).startY - 8f : H - 16f;
            Rect help = HelpRect(gm);
            float helpBottom = showHelp ? help.yMax + 8f : 0f;
            float helpLeft = showHelp ? help.x - 8f : W;

            float aTop = Mathf.Max(top, helpBottom);
            Rect a = new Rect(0f, aTop, W, Mathf.Max(40f, bottom - aTop));
            Rect b = new Rect(0f, top, Mathf.Max(80f, helpLeft), Mathf.Max(40f, bottom - top));
            if (!Near(a, safeA) || !Near(b, safeB) || Mathf.Abs(W - safeW) > 0.5f)
            {
                safeA = a;
                safeB = b;
                safeW = W;
                SafeAreaVersion++;
            }
        }

        static bool Near(Rect p, Rect q)
        {
            return Mathf.Abs(p.x - q.x) < 1f && Mathf.Abs(p.y - q.y) < 1f &&
                   Mathf.Abs(p.width - q.width) < 1f && Mathf.Abs(p.height - q.height) < 1f;
        }

        /// <summary>True if the mouse is over a HUD panel (so clicks there don't place towers).</summary>
        public bool IsPointerOverHUD(Vector2 screenPos)
        {
            var gm = GameManager.Instance;
            if (gm != null && (gm.IsModalState || gm.ScanOpen)) return true;
            Vector2 g = new Vector2(screenPos.x / scale, (Screen.height - screenPos.y) / scale);
            for (int i = 0; i < blockers.Count; i++)
                if (blockers[i].Contains(g)) return true;
            return false;
        }

        // ------------------------------------------------------------ Drawing

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (!stylesBuilt) BuildStyles();
            if (Time.frameCount != blockerFrame)
            {
                blockers.Clear();
                blockerFrame = Time.frameCount;
            }

            scale = Mathf.Max(0.1f, Screen.height / RefHeight);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            if (Event.current.type == EventType.Layout) UpdateSafeArea(gm);

            Camera cam = Camera.main;
            if (cam != null && gm.State != GameState.Briefing)
            {
                DrawEnemyBars(cam);
                DrawFloats(cam);
            }

            // The status panel (floor, phase, FIELD, SHADOWS) belongs to the floor: it only shows during deploy and
            // battle. Every full-screen menu (intro, scans, bond, party, victory / defeat) has its own banner over that spot.
            if (gm.CanPlaceNow) DrawStatus(gm);
            DrawBossBar();

            if (gm.CanPlaceNow && !gm.ScanOpen)
            {
                DrawTowerCards(gm);
                if (showHelp) DrawHelp(gm);
                DrawPlacementHint(gm);
            }
            if (gm.State == GameState.Planning && !gm.ScanOpen) DrawStartButton(gm);
            if (gm.CanPlaceNow && gm.Towers.Count > 0 && !gm.ScanOpen) DrawScanButton(gm);

            DrawBanner();

            switch (gm.State)
            {
                case GameState.Briefing: DrawBriefing(gm); break;
                case GameState.Intro: DrawIntro(gm); break;
                case GameState.PartySelect: DrawPartySelect(gm); break;
                case GameState.Bond: DrawBond(gm); break;
                case GameState.Scan: DrawScan(gm); break;
                case GameState.Victory: DrawEnd(gm, true); break;
                case GameState.GameOver: DrawEnd(gm, false); break;
            }

            if (gm.ScanOpen) DrawScanOverlay(gm);
            // Fuuka's box stays hidden while the Tab scan is open (her line waits and comes back when it closes).
            if (gm.State != GameState.Briefing && gm.State != GameState.Intro && !gm.ScanOpen) DrawFuuka(gm);

            DrawNotice();

            if (gm.IsPaused)
            {
                Fill(new Rect(0, H * 0.5f - 50, W, 100), new Color(0, 0, 0, 0.7f));
                Text(new Rect(0, H * 0.5f - 50, W, 100), "PAUSED   -   Space: resume    R: retreat (restart the climb)", sBanner, White);
                Text(new Rect(0, H * 0.5f + 56, W, 36), $"[ and ]  music volume: {Mathf.RoundToInt(gm.MusicVolume * 100f)}%", sCenter, Gold);
            }
        }

        void BuildStyles()
        {
            stylesBuilt = true;
            sBody = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, richText = false };
            StripInteractionStates(sBody); // every other style is copied from sBody
            SetTextColor(sBody, White);
            sSmall = new GUIStyle(sBody) { fontSize = 16 };
            sTiny = new GUIStyle(sBody) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            sHeader = new GUIStyle(sBody) { fontSize = 28, fontStyle = FontStyle.Bold, wordWrap = false };
            if (displayFont != null) sHeader.font = displayFont; // titles, banners, floats and buttons below copy sHeader
            sTitle = new GUIStyle(sHeader) { fontSize = 84, fontStyle = FontStyle.BoldAndItalic };
            sTitleCenter = new GUIStyle(sTitle) { alignment = TextAnchor.MiddleCenter };
            sCenter = new GUIStyle(sBody) { alignment = TextAnchor.UpperCenter };
            sBanner = new GUIStyle(sHeader) { fontSize = 60, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleCenter };
            sFloat = new GUIStyle(sHeader) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            sButton = new GUIStyle(sHeader) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            sCardTitle = new GUIStyle(sBody) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            if (displayFont != null) sCardTitle.font = displayFont;
            sMini = new GUIStyle(sBody) { fontSize = 14, wordWrap = false, clipping = TextClipping.Clip };
            sMiniWrap = new GUIStyle(sBody) { fontSize = 14 };
            sHint = new GUIStyle(sBody) { wordWrap = false };
            sTagRight = new GUIStyle(sBody) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false, alignment = TextAnchor.UpperRight };
        }

        // ---- primitives

        void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        void Block(Rect r) { blockers.Add(r); }

        /// <summary>
        /// Plain text. The colour is set on EVERY interaction state, because the built-in label style
        /// has its own hover colour: without this, any text under the mouse (and its shadow) would
        /// "light up" as if it were clickable. Only buttons and cards draw a hover look.
        /// </summary>
        void Text(Rect r, string s, GUIStyle st, Color c, bool shadow = true)
        {
            if (shadow)
            {
                SetTextColor(st, new Color(0f, 0f, 0f, 0.85f * c.a));
                GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), s, st);
            }
            SetTextColor(st, c);
            GUI.Label(r, s, st);
        }

        static void SetTextColor(GUIStyle st, Color c)
        {
            st.normal.textColor = c;
            st.hover.textColor = c;
            st.active.textColor = c;
            st.focused.textColor = c;
            st.onNormal.textColor = c;
            st.onHover.textColor = c;
            st.onActive.textColor = c;
            st.onFocused.textColor = c;
        }

        /// <summary>Labels never draw a hover/active background either.</summary>
        static void StripInteractionStates(GUIStyle st)
        {
            st.hover.background = null;
            st.active.background = null;
            st.focused.background = null;
            st.onHover.background = null;
            st.onActive.background = null;
            st.onFocused.background = null;
        }

        /// <summary>Runs draw() rotated around a pivot (virtual coords) - the slanted "persona" look.</summary>
        void Slanted(float angle, Vector2 pivot, System.Action draw)
        {
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, pivot * scale);
            draw();
            GUI.matrix = m;
        }

        // Interaction looks, used by every clickable element:
        //   hover    = slightly lighter fill + thin faint outline (only when the element can be clicked)
        //   selected = bright red fill + thick white border (clearly not a hover)
        //   disabled = dimmed, no hover, never returns a click
        static readonly Color HoverFill = new Color(0.2f, 0.2f, 0.23f, 0.96f);
        static readonly Color SelectedFill = new Color(0.8f, 0.05f, 0.11f, 0.98f);
        static readonly Color HoverOutline = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color DisabledVeil = new Color(0f, 0f, 0f, 0.5f);

        void Outline(Rect r, float t, Color c)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y, t, r.height), c);
            Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        bool Button(Rect r, string label, Color bg, Color fg, bool enabled = true)
        {
            Block(r);
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            Fill(new Rect(r.x + 6, r.y + 6, r.width, r.height), new Color(0, 0, 0, 0.6f));
            Fill(r, enabled ? (hover ? Color.Lerp(bg, White, 0.2f) : bg) : new Color(0.3f, 0.3f, 0.32f));
            if (hover) Outline(r, 2f, HoverOutline);
            Text(r, label, sButton, enabled ? fg : Grey, false);
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        static readonly Color TagGreen = new Color(0.55f, 1f, 0.65f);

        bool Card(Rect r, string title, string body, Color accent, bool selected, bool interactive = true, string tag = null)
        {
            Block(r);
            bool hover = interactive && r.Contains(Event.current.mousePosition);
            Fill(r, selected ? SelectedFill : hover ? HoverFill : Panel);
            Fill(new Rect(r.x, r.y, 10, r.height), accent);
            if (selected) Outline(r, 4f, White);
            else if (hover) Outline(r, 2f, HoverOutline);
            Text(new Rect(r.x + 24, r.y + 12, r.width - 34, 36), title, sHeader, White);
            Text(new Rect(r.x + 24, r.y + 52, r.width - 34, r.height - 60), body, sSmall,
                 selected ? White : new Color(0.88f, 0.88f, 0.9f));
            if (!interactive) Fill(r, DisabledVeil);
            if (tag != null) Text(new Rect(r.x + 24, r.yMax - 30, r.width - 34, 24), tag, sCardTitle, TagGreen);
            return interactive && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // ---- world-space overlays

        bool ToGui(Camera cam, Vector3 world, out Vector2 g)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            g = new Vector2(sp.x / scale, (Screen.height - sp.y) / scale);
            return sp.z > 0f;
        }

        void DrawEnemyBars(Camera cam)
        {
            foreach (var e in Enemy.All)
            {
                if (!e.IsAlive || HasBigBar(e)) continue;
                if (!ToGui(cam, e.AimPoint + Vector3.up * (e.HeightOffset + 0.45f), out Vector2 g)) continue;
                const float w = 58f, h = 8f;
                Rect bg = new Rect(g.x - w * 0.5f, g.y, w, h);
                Fill(bg, new Color(0, 0, 0, 0.85f));
                float pct = Mathf.Clamp01(e.HP / e.Def.maxHP);
                Fill(new Rect(bg.x + 1, bg.y + 1, (w - 2) * pct, h - 2), e.IsKnockedDown ? Gold : Red);
                // One pip per weakness on the left (grey = no weakness), slow pip on the right.
                int pips = 0;
                if (e.Def.weaknesses != null)
                    foreach (var el in e.Def.weaknesses)
                    {
                        if (!ElementInfo.HasAffinity(el)) continue;
                        Fill(new Rect(bg.x - 11 - pips * 10, bg.y, 8, h), ElementInfo.GetColor(el));
                        pips++;
                    }
                if (pips == 0) Fill(new Rect(bg.x - 11, bg.y, 8, h), ElementInfo.GetColor(Element.None));
                // Ailment pips on the right: slow (ice blue), curse (dark purple).
                float ax = bg.xMax + 3;
                if (e.IsSlowed) { Fill(new Rect(ax, bg.y, 8, h), ElementInfo.GetColor(Element.Ice)); ax += 10; }
                if (e.IsCursed) { Fill(new Rect(ax, bg.y, 8, h), ElementInfo.GetColor(Element.Dark)); ax += 10; }
                if (e.IsHeld) { Fill(new Rect(ax, bg.y, 8, h), e.IsFrozen ? Color.white : ElementInfo.GetColor(Element.Elec)); ax += 10; }
                // In Lakshmi's aura with something to break: a pink pip.
                if (e.Def.resists != null && e.Def.resists.Count > 0 && RoleEffects.ResistBrokenAt(e.AimPoint))
                { Fill(new Rect(ax, bg.y, 8, h), new Color(1f, 0.6f, 0.8f)); ax += 10; }
            }
        }

        void DrawFloats(Camera cam)
        {
            foreach (var f in floats)
            {
                if (!ToGui(cam, f.world, out Vector2 g)) continue;
                float t = f.age / f.life;
                g.y -= t * 55f;
                int oldSize = sFloat.fontSize;
                sFloat.fontSize = f.size;
                Text(new Rect(g.x - 160, g.y - 22, 320, 44), f.text, sFloat, new Color(f.color.r, f.color.g, f.color.b, 1f - t * t));
                sFloat.fontSize = oldSize;
            }
        }

        /// <summary>The final boss and floor bosses (Arcane Turrets, Sleeping Table) get a big bar at the top (STORY.md default).</summary>
        static bool HasBigBar(Enemy e) { return e.Def.IsBoss || e.Def.rank == ShadowRank.FloorBoss; }

        readonly List<Enemy> bigBars = new List<Enemy>();

        /// <summary>Big health bars at the top centre, stacked (up to 3), with weakness pips and DOWN when knocked down.</summary>
        void DrawBossBar()
        {
            bigBars.Clear();
            foreach (var e in Enemy.All)
                if (e.IsAlive && HasBigBar(e) && bigBars.Count < 3) bigBars.Add(e);
            if (bigBars.Count == 0) return;

            float w = Mathf.Clamp(W - 1100f, 360f, 760f);
            float y = 16f;
            foreach (var boss in bigBars)
            {
                bool final = boss.Def.IsBoss;
                float nameH = final ? 40f : 24f, barH = final ? 24f : 16f;
                Rect bar = new Rect((W - w) * 0.5f, y + nameH + 2f, w, barH);
                Text(new Rect(bar.x, y, w, nameH), boss.Def.displayName.ToUpperInvariant() + (boss.IsKnockedDown ? "   DOWN" : ""),
                     final ? sHeader : sCardTitle, White);
                Fill(new Rect(bar.x - 3, bar.y - 3, bar.width + 6, bar.height + 6), Color.black);
                Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(boss.HP / boss.Def.maxHP), bar.height), boss.IsKnockedDown ? Gold : Red);
                Text(new Rect(bar.x, bar.y - (final ? 2f : 4f), w, barH + 4f), $"{Mathf.CeilToInt(boss.HP)} / {boss.Def.maxHP:0}", sTiny, White);
                int pips = 0;
                if (boss.Def.weaknesses != null)
                    foreach (var el in boss.Def.weaknesses)
                    {
                        if (!ElementInfo.HasAffinity(el)) continue;
                        Fill(new Rect(bar.x - 16 - pips * 12, bar.y, 10, bar.height), ElementInfo.GetColor(el));
                        pips++;
                    }
                y = bar.yMax + 10f;
            }
        }

        // ---- panels

        void DrawStatus(GameManager gm)
        {
            Block(new Rect(0, 0, 540, 185));
            Slanted(-3f, new Vector2(260f, 95f), () =>
            {
                Rect panel = new Rect(-30, 18, 560, 152);
                Fill(panel, Panel);
                Fill(new Rect(panel.x, panel.yMax - 8, panel.width, 8), Red);

                string floorTitle = gm.CurrentFloor != null ? gm.FloorLabel(gm.FloorIndex) : "Tartarus";
                Text(new Rect(36, 26, 500, 40), floorTitle.ToUpperInvariant(), sHeader, White);

                string phase;
                switch (gm.State)
                {
                    case GameState.Battle:
                        phase = gm.WaveGapTimer > 0f
                            ? $"BATTLE - next wave in {Mathf.CeilToInt(gm.WaveGapTimer)}s"
                            : $"BATTLE - wave {gm.WaveInFloor + 1} of {gm.WaveCount}";
                        break;
                    case GameState.Planning: phase = "DEPLOY - place towers, then face the Shadows"; break;
                    case GameState.Scan: phase = gm.ScanIsBreather ? "THE STAIRS - a short breather" : "ARRIVAL - Fuuka scans the floor"; break;
                    case GameState.PartySelect: phase = "PARTY - choose who climbs with Makoto"; break;
                    case GameState.Bond: phase = "THE STAIRS - a moment with a friend"; break;
                    case GameState.Victory: phase = "ALL SEALS BROKEN"; break;
                    case GameState.GameOver: phase = "OVERRUN"; break;
                    default: phase = ""; break;
                }
                Text(new Rect(36, 64, 500, 28), phase, sSmall, Red);
                Text(new Rect(36, 92, 500, 30),
                     $"FIELD {gm.TowerCount}/{gm.FieldLimit}     SHADOWS {gm.ShadowsRemaining}", sBody, White);
                Text(new Rect(36, 122, 500, 26),
                     $"Floor {gm.FloorNumber} of {gm.Floors.Count}     Defeated {gm.Kills}", sSmall, Gold);
            });
        }

        // Help overlay (requirement B: a text overlay explaining how to place towers), top-right.
        // It also holds the control hints. Its size follows its text, so the camera can frame around it.
        const float HelpW = 450f, HelpPad = 16f;

        string HelpBody(GameManager gm)
        {
            return
                "1.  Pick a Persona: 1-3 for your party, 4 to cycle Makoto's, or click a card (hover it for stats).\n" +
                "2.  Move over the ground: GREEN ghost = valid spot, RED = blocked.\n" +
                "3.  LEFT-CLICK to place. The ring shows its range.\n" +
                "4.  RIGHT-CLICK or Esc to stop placing.\n" +
                $"Placing costs its owner's SP. The FIELD LIMIT here is {gm.FieldLimit}, and each Persona goes on once. Hover a tower + X to dismiss it (50% SP back).\n" +
                "SKILLS (in battle): Q / E / T or click a skill, then click the target. G = Persona Swap.";
        }

        string HelpControls(GameManager gm)
        {
            return
                $"[P] Aim: {(gm.pathAwareAim ? "PATH-AWARE" : "LINEAR LEAD")}    [L] Aim lines: {(gm.showAimLines ? "ON" : "OFF")}\n" +
                $"[F] Speed x{gm.GameSpeed}    [Space] Pause    [WASD] Pan    [Scroll] Zoom\n" +
                "[Tab] Fuuka's scan of this floor (the game waits)    [ ] Music volume\n" +
                "WEAKNESS hit = DOWN.  All down = ALL-OUT ATTACK!";
        }

        Rect HelpRect(GameManager gm)
        {
            float inner = HelpW - 2f * HelpPad;
            float h = HelpPad + 34f + sSmall.CalcHeight(new GUIContent(HelpBody(gm)), inner) + 10f +
                      sMiniWrap.CalcHeight(new GUIContent(HelpControls(gm)), inner) + 8f + 24f + HelpPad;
            return new Rect(W - HelpW - 16f, 16f, HelpW, h);
        }

        void DrawHelp(GameManager gm)
        {
            Rect r = HelpRect(gm);
            float inner = r.width - 2f * HelpPad;
            Block(r);
            Fill(r, Panel);
            Fill(new Rect(r.x, r.y, r.width, 6), Red);
            float y = r.y + HelpPad;
            Text(new Rect(r.x + HelpPad, y - 4f, inner, 34), "HOW TO PLACE TOWERS", sHeader, White);
            y += 34f;
            string body = HelpBody(gm);
            float bh = sSmall.CalcHeight(new GUIContent(body), inner);
            Text(new Rect(r.x + HelpPad, y, inner, bh), body, sSmall, White);
            y += bh + 10f;
            string controls = HelpControls(gm);
            float ch = sMiniWrap.CalcHeight(new GUIContent(controls), inner);
            Text(new Rect(r.x + HelpPad, y, inner, ch), controls, sMiniWrap, new Color(1f, 0.7f, 0.7f));
            y += ch + 8f;
            Text(new Rect(r.x + HelpPad, y, inner, 24), "Shadow eye colour = its weakness.     [H] hide", sMini, Gold);
        }

        // Tower bar layout (virtual 1080p): Makoto's Personas at the bottom (one or two rows),
        // the party row above them, and the start button above both.
        const float BarBottom = 16f, MiniH = 80f, MiniGap = 8f, MiniMaxW = 190f, MiniPad = 48f; // pad leaves room for the cost
        const float PartyCardW = 360f, PartyCardH = 122f, PartyGap = 14f, RowLabelH = 24f;
        const float SkillH = 46f, MakotoLabelH = 50f, FuukaStripH = 76f;

        struct BarLayout
        {
            public int members, makotoCount, perRow, rows;
            public float miniW, makotoTop, partyY, skillY, startY;
        }

        /// <summary>
        /// Makoto's cards are never narrower than their longest text (name, element, role), so nothing
        /// is cut off. If they don't fit in one row at that width (e.g. 4:3), they split into balanced rows.
        /// </summary>
        BarLayout LayoutBar(GameManager gm)
        {
            var L = new BarLayout { members = gm.MemberTowerCount };
            L.makotoCount = Mathf.Max(0, gm.Towers.Count - L.members);
            L.makotoTop = H - BarBottom;
            if (L.makotoCount > 0)
            {
                float minW = 0f;
                for (int i = L.members; i < gm.Towers.Count; i++)
                {
                    var d = gm.Towers[i];
                    minW = Mathf.Max(minW, sCardTitle.CalcSize(new GUIContent(d.displayName)).x);
                    minW = Mathf.Max(minW, sMini.CalcSize(new GUIContent(ElementInfo.Label(d.element))).x);
                    minW = Mathf.Max(minW, sMini.CalcSize(new GUIContent(DefInfo.RoleLabel(d.role))).x);
                }
                minW += MiniPad;
                float avail = W - 40f;
                int fit = Mathf.Clamp(Mathf.FloorToInt((avail + MiniGap) / (minW + MiniGap)), 1, L.makotoCount);
                L.rows = Mathf.CeilToInt(L.makotoCount / (float)fit);
                L.perRow = Mathf.CeilToInt(L.makotoCount / (float)L.rows);
                L.miniW = Mathf.Clamp((avail - (L.perRow - 1) * MiniGap) / L.perRow, minW, Mathf.Max(minW, MiniMaxW));
                L.makotoTop = H - BarBottom - L.rows * MiniH - (L.rows - 1) * MiniGap;
            }
            float above = L.makotoCount > 0 ? L.makotoTop - MakotoLabelH - 6f : L.makotoTop;
            L.skillY = L.members > 0 ? above - SkillH : above;
            L.partyY = L.members > 0 ? L.skillY - 4f - PartyCardH : above;
            L.startY = (L.members > 0 ? L.partyY - RowLabelH : L.partyY) - 8f - FuukaStripH;
            return L;
        }

        void DrawTowerCards(GameManager gm)
        {
            var placer = TowerPlacer.Instance;
            var L = LayoutBar(gm);
            // A card is disabled (dimmed, no hover, no click) when the field is full or its Persona is already placed.
            bool full = gm.FieldFull;
            TowerDef hovered = null;
            Rect hoveredRect = default;
            Vector2 mouse = Event.current.mousePosition;

            // Party row: the members' Personas, keys 1-3.
            float partyRowW = L.members * PartyCardW + (L.members - 1) * PartyGap;
            float px0 = (W - partyRowW) * 0.5f;
            if (L.members > 0)
            {
                Rect label = new Rect(px0, L.partyY - RowLabelH, partyRowW, RowLabelH);
                RowLabel(label, "PARTY   [1] [2] [3]", Gold);
                if (full)
                    Text(label, $"Field limit reached ({gm.TowerCount}/{gm.FieldLimit}): press X on a tower to dismiss it", sTagRight,
                         new Color(1f, 0.45f, 0.45f));
            }
            var skills = SkillSystem.Instance;
            for (int i = 0; i < L.members; i++)
            {
                var d = gm.Towers[i];
                Rect r = new Rect(px0 + i * (PartyCardW + PartyGap), L.partyY, PartyCardW, PartyCardH);
                bool selected = placer != null && placer.Selected == i;
                bool placed = gm.IsOnField(d);
                bool affordable = gm.CanAfford(d.user, d.placementCost);
                string lineA = $"{gm.MemberName(d.user)}  ·  {ElementInfo.Label(d.element)}  ·  {DefInfo.RoleLabel(d.role)}";
                string lineB = $"Rate {gm.EffectiveFireRate(d):0.0#}/s  ·  Proj {d.projectileSpeed:0} m/s{(d.ballistic ? " arc" : "")}  ·  H {d.height:0.0} m";
                string bottom = placed ? "ON FIELD" : $"Place {d.placementCost} SP";
                Color bottomColor = placed ? TagGreen : affordable ? GameManager.SpBlue : new Color(1f, 0.45f, 0.45f);
                if (PartyCard(r, $"[{i + 1}] {d.displayName}", lineA, lineB, bottom, bottomColor, d.color, selected,
                              TowerPlacer.CanPick(gm, i)) && placer != null)
                    placer.Select(i);
                DrawSP(gm, d.user, new Rect(r.xMax - 164f, r.yMax - 34f, 150f, 28f), !placed && !affordable);
                if (r.Contains(mouse)) { hovered = d; hoveredRect = r; }

                // The member's skill, right under their card.
                if (skills != null)
                {
                    string key = i < SkillKeyLabels.Length ? SkillKeyLabels[i] : "";
                    DrawSkillButton(gm, skills, d.user, new Rect(r.x, L.skillY, PartyCardW, SkillH), key);
                }
            }

            // Makoto's rows: the Wild Card's Personas, key 4 cycles.
            if (L.makotoCount > 0)
            {
                float rowW = L.perRow * L.miniW + (L.perRow - 1) * MiniGap;
                float mx0 = (W - rowW) * 0.5f;
                const string makotoTitle = "MAKOTO  ·  WILD CARD   [4] cycle, or click";
                float titleW = sMini.CalcSize(new GUIContent(makotoTitle)).x;
                const float spW = 150f, swapW = 300f;
                float need = titleW + 16f + spW + 16f + swapW;
                float labelW = Mathf.Min(W - 32f, Mathf.Max(rowW, need));
                Rect label = new Rect((W - labelW) * 0.5f, L.makotoTop - MakotoLabelH - 2f, labelW, MakotoLabelH);
                Block(label);
                Text(new Rect(label.x, label.y + 14f, titleW + 4f, 22f), makotoTitle, sMini, Gold);
                bool anyAffordable = false;
                for (int k = 0; k < L.makotoCount; k++)
                {
                    var md = gm.Towers[L.members + k];
                    if (!gm.IsOnField(md) && gm.CanAfford(PartyMember.Makoto, md.placementCost)) anyAffordable = true;
                }
                DrawSP(gm, PartyMember.Makoto, new Rect(label.x + titleW + 16f, label.y + 10f, spW, 28f), !anyAffordable);
                if (skills != null)
                    DrawSkillButton(gm, skills, PartyMember.Makoto, new Rect(label.xMax - swapW, label.y + 2f, swapW, SkillH), "G");
                for (int k = 0; k < L.makotoCount; k++)
                {
                    int i = L.members + k;
                    int row = k / L.perRow, col = k % L.perRow;
                    int inRow = Mathf.Min(L.perRow, L.makotoCount - row * L.perRow);
                    float rx0 = (W - (inRow * L.miniW + (inRow - 1) * MiniGap)) * 0.5f; // centre a shorter last row
                    var d = gm.Towers[i];
                    Rect r = new Rect(rx0 + col * (L.miniW + MiniGap), L.makotoTop + row * (MiniH + MiniGap), L.miniW, MiniH);
                    bool selected = placer != null && placer.Selected == i;
                    bool placed = gm.IsOnField(d);
                    bool affordable = gm.CanAfford(PartyMember.Makoto, d.placementCost);
                    // Persona Swap, step 2: pick the incoming Persona (any of his not on the field that he can afford).
                    bool swapPick = skills != null && skills.Pending == PartyMember.Makoto && skills.SwapOut != null;
                    bool interactive = swapPick ? !placed && affordable : TowerPlacer.CanPick(gm, i);
                    if (MiniCard(r, d.displayName, ElementInfo.Label(d.element), DefInfo.RoleLabel(d.role),
                                 d.color, ElementInfo.GetColor(d.element), selected, interactive,
                                 placed ? "ON FIELD" : null))
                    {
                        if (swapPick) skills.CompleteSwap(d);
                        else if (placer != null) placer.Select(i);
                    }
                    Text(new Rect(r.x + 8, r.y + 10, r.width - 14, 22), $"{d.placementCost}", sTagRight,
                         affordable || placed ? GameManager.SpBlue : new Color(1f, 0.45f, 0.45f));
                    if (r.Contains(mouse)) { hovered = d; hoveredRect = r; }
                }
            }

            // The stats tooltip is information, not a highlight, so it shows even when the cards are disabled.
            if (hovered != null) DrawTowerTooltip(gm, hovered, hoveredRect);
        }

        static readonly string[] SkillKeyLabels = { "Q", "E", "T" };

        /// <summary>One member's SP: "SP 45/100" with a bar. Red when they can't afford what they need.</summary>
        void DrawSP(GameManager gm, PartyMember who, Rect r, bool short_)
        {
            int cur = gm.SP(who), max = Mathf.Max(1, gm.MaxSP(who));
            Color c = short_ ? new Color(1f, 0.45f, 0.45f) : GameManager.SpBlue;
            Text(new Rect(r.x, r.y, r.width, 18f), cur <= 0 ? $"SP 0/{max}  OUT" : $"SP {cur}/{max}", sTagRight, c);
            Rect bar = new Rect(r.x, r.y + 20f, r.width, 6f);
            Fill(bar, new Color(0f, 0f, 0f, 0.8f));
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(cur / (float)max), bar.height), c);
        }

        /// <summary>A skill button: key, name, cost, and its state (ready, cooling down, why it can't be used).</summary>
        void DrawSkillButton(GameManager gm, SkillSystem skills, PartyMember who, Rect r, string key)
        {
            var skill = skills.SkillOf(who);
            if (skill == null) return;
            Block(r);
            string reason = skills.BlockReason(who);
            bool pending = skills.Pending == who;
            bool usable = reason == null || pending;
            bool hover = usable && r.Contains(Event.current.mousePosition);
            Color el = who == PartyMember.Makoto ? Gold : ElementInfo.GetColor(skill.element);
            Fill(r, pending ? SelectedFill : hover ? HoverFill : Panel);
            Fill(new Rect(r.x, r.y, 6, r.height), el);
            float cd = skills.CooldownLeft(who);
            if (cd > 0f && skill.cooldown > 0f)
                Fill(new Rect(r.x + 6, r.yMax - 4, (r.width - 6) * (cd / skill.cooldown), 4), new Color(1f, 1f, 1f, 0.5f));
            if (pending) Outline(r, 3f, White);
            else if (hover) Outline(r, 2f, HoverOutline);
            // Two lines, so nothing shares space: the name, then the cost (left) and the state (right).
            string cost = who == PartyMember.Makoto ? "cost: new Persona" : $"{skill.cost} SP";
            Text(new Rect(r.x + 14, r.y + 3, r.width - 20, 22), $"[{key}] {skill.displayName.ToUpperInvariant()}", sCardTitle, White);
            string state = pending ? (who == PartyMember.Makoto
                                          ? (skills.SwapOut == null ? "PICK ON FIELD" : "PICK A CARD")
                                          : "AIMING")
                         : reason == null ? "READY" : ShortReason(reason);
            float stateW = sTagRight.CalcSize(new GUIContent(state)).x;
            Text(new Rect(r.x + 14, r.y + 24, Mathf.Max(20f, r.width - 36f - stateW), 18), cost, sMini, GameManager.SpBlue);
            Text(new Rect(r.xMax - 10f - stateW - 4f, r.y + 23, stateW + 4f, 18), state, sTagRight,
                 pending ? White : reason == null ? TagGreen : Grey);
            if (!usable) Fill(r, new Color(0f, 0f, 0f, 0.35f));
            if (usable && GUI.Button(r, GUIContent.none, GUIStyle.none)) skills.Toggle(who);

            // Hover: what it does, and the full reason it's unavailable.
            if (r.Contains(Event.current.mousePosition))
            {
                string tip = skill.description + (reason != null && !pending ? $"\n{reason}." : "") +
                             (skill.cooldown > 0f ? $"\nCooldown {skill.cooldown:0}s." : "");
                float tw = Mathf.Max(r.width, 360f);
                float th = sSmall.CalcHeight(new GUIContent(tip), tw - 24f) + 16f;
                Rect tr = new Rect(Mathf.Clamp(r.x, 10f, W - tw - 10f), r.y - th - 6f, tw, th);
                Fill(tr, new Color(0.02f, 0.02f, 0.03f, 0.97f));
                Fill(new Rect(tr.x, tr.y, 6, tr.height), el);
                Text(new Rect(tr.x + 14, tr.y + 8, tw - 24, th - 12), tip, sSmall, new Color(0.9f, 0.9f, 0.92f));
            }
        }

        /// <summary>A short version of a skill's block reason that fits on its button.</summary>
        static string ShortReason(string reason)
        {
            if (reason.StartsWith("Ready in ")) return reason.Substring(9);
            if (reason.Contains("needs")) return "NO SP";
            if (reason.Contains("on the field") || reason.Contains("Place one")) return "NOT PLACED";
            if (reason.Contains("battle")) return "IN BATTLE";
            return "UNAVAILABLE"; // the full reason is on hover
        }

        /// <summary>
        /// A party member's card: title, member / element / role, the three requirement-B stats, and a bottom row
        /// with the placement cost (or ON FIELD) on the left. Their SP readout goes on the right of that bottom row.
        /// </summary>
        bool PartyCard(Rect r, string title, string lineA, string lineB, string bottom, Color bottomColor, Color accent,
                       bool selected, bool interactive)
        {
            Block(r);
            bool hover = interactive && r.Contains(Event.current.mousePosition);
            Fill(r, selected ? SelectedFill : hover ? HoverFill : Panel);
            Fill(new Rect(r.x, r.y, 10, r.height), accent);
            if (selected) Outline(r, 4f, White);
            else if (hover) Outline(r, 2f, HoverOutline);
            Text(new Rect(r.x + 24, r.y + 8, r.width - 34, 34), title, sHeader, White);
            Text(new Rect(r.x + 24, r.y + 44, r.width - 34, 20), lineA, sMini, selected ? White : new Color(0.88f, 0.88f, 0.9f));
            Text(new Rect(r.x + 24, r.y + 64, r.width - 34, 20), lineB, sMini, selected ? White : Grey);
            if (!interactive) Fill(r, DisabledVeil);
            Text(new Rect(r.x + 24, r.yMax - 30, r.width - 200f, 22), bottom, sCardTitle, bottomColor);
            return interactive && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void RowLabel(Rect r, string text, Color c)
        {
            Block(r);
            Text(r, text, sMini, c);
        }

        bool MiniCard(Rect r, string title, string line1, string line2, Color accent, Color line1Color, bool selected, bool interactive,
                      string tag = null)
        {
            Block(r);
            bool hover = interactive && r.Contains(Event.current.mousePosition);
            Fill(r, selected ? SelectedFill : hover ? HoverFill : Panel);
            Fill(new Rect(r.x, r.y, r.width, 6), accent);
            if (selected) Outline(r, 3f, White);
            else if (hover) Outline(r, 2f, HoverOutline);
            Text(new Rect(r.x + 8, r.y + 10, r.width - 12, 24), title, sCardTitle, White);
            Text(new Rect(r.x + 8, r.y + 34, r.width - 12, 20), line1, sMini, selected ? White : line1Color);
            if (tag == null) Text(new Rect(r.x + 8, r.y + 54, r.width - 12, 20), line2, sMini, selected ? White : Grey);
            if (!interactive) Fill(r, DisabledVeil);
            if (tag != null) Text(new Rect(r.x + 8, r.y + 54, r.width - 12, 20), tag, sMini, TagGreen);
            return interactive && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>Full stats for the hovered card, floating just above it.</summary>
        void DrawTowerTooltip(GameManager gm, TowerDef d, Rect anchor)
        {
            const float w = 500f;
            string detail = DefInfo.RoleDetail(d);
            string stats = TowerStatsLine(gm, d) + "\n" +
                           $"Range {d.range:0.#} m   Dmg {gm.EffectiveDamage(d):0}" + (detail.Length > 0 ? $"   ·   {detail}" : "") + "\n" +
                           d.description;
            float h = 72f + sSmall.CalcHeight(new GUIContent(stats), w - 30f);
            float x = Mathf.Clamp(anchor.center.x - w * 0.5f, 10f, W - w - 10f);
            Rect r = new Rect(x, anchor.y - h - 8f, w, h);
            Fill(r, new Color(0.02f, 0.02f, 0.03f, 0.97f));
            Fill(new Rect(r.x, r.y, 8, r.height), d.color);
            string who = d.user == PartyMember.Makoto ? "Makoto (Wild Card)" : gm.MemberName(d.user);
            Text(new Rect(r.x + 20, r.y + 8, w - 30, 30), d.displayName, sHeader, White);
            int bond = gm.BondRank(d.arcana);
            Text(new Rect(r.x + 20, r.y + 40, w - 30, 22),
                 $"{who}  ·  {DefInfo.ArcanaLabel(d.arcana)}{(bond > 0 ? $" (bond {bond})" : "")}  ·  {DefInfo.RoleLabel(d.role)}  ·  {ElementInfo.Label(d.element)}", sMini, Gold);
            Text(new Rect(r.x + 20, r.y + 64, w - 30, h - 68), stats, sSmall, new Color(0.88f, 0.88f, 0.9f));
        }

        /// <summary>Rate, projectile speed and height: the three numbers requirement B compares.</summary>
        string TowerStatsLine(GameManager gm, TowerDef d)
        {
            string proj = d.role == TowerRole.Pulse ? "No projectile (pulse)" : $"Proj {d.projectileSpeed:0} m/s{(d.ballistic ? " (arc)" : "")}";
            return $"Rate {gm.EffectiveFireRate(d):0.0#}/s   {proj}   Height {d.height:0.0} m";
        }

        void DrawPlacementHint(GameManager gm)
        {
            var p = TowerPlacer.Instance;
            if (p == null) return;
            Vector2 m = Event.current.mousePosition;
            var ss = SkillSystem.Instance;
            if (ss != null && ss.IsTargeting)
            {
                var skill = ss.SkillOf(ss.Pending);
                string hint;
                if (skill.targeting == SkillTargeting.Swap)
                    hint = ss.SwapOut == null ? "Persona Swap: click one of Makoto's Personas on the field"
                                              : $"Swap out {ss.SwapOut.Def.displayName}: click the incoming Persona's card";
                else if (skill.targeting == SkillTargeting.Shadow)
                    hint = ss.HoveredShadow != null ? $"{skill.displayName}: click to strike {ss.HoveredShadow.Def.displayName}" : $"{skill.displayName}: point at a Shadow";
                else hint = $"{skill.displayName}: click a spot ({skill.radius:0.#} m)";
                // Skills are battle-only, so the start button's place in the strip is free: the instruction lives there.
                Rect panel = new Rect(W - StartW - 24f, LayoutBar(gm).startY + 4f, StartW, FuukaStripH - 8f);
                Block(panel);
                Fill(panel, new Color(0.08f, 0.06f, 0.02f, 0.92f));
                Fill(new Rect(panel.x, panel.y, 6, panel.height), Gold);
                Text(new Rect(panel.x + 16, panel.y + 6, panel.width - 24, panel.height - 10),
                     hint + "\nRight-click / Esc: cancel", sSmall, Gold);
                return;
            }
            if (p.Selected >= 0 && p.GhostVisible)
            {
                string s = p.CurrentValid
                    ? $"Left-click: place {gm.Towers[p.Selected].displayName}   (right-click to cancel)"
                    : p.InvalidReason;
                CursorHint(m, s, p.CurrentValid ? new Color(0.55f, 1f, 0.65f) : new Color(1f, 0.45f, 0.45f));
            }
            else if (p.HoveredTower != null)
            {
                var t = p.HoveredTower;
                CursorHint(m, $"{t.Def.displayName}  -  X: dismiss (50% SP back; it can be placed again)", White);
            }
        }

        /// <summary>
        /// A one-line hint next to the cursor. It flips left at the right edge and above the cursor if it would
        /// land on a HUD panel, so it never covers the tower bar or the help overlay.
        /// </summary>
        void CursorHint(Vector2 m, string text, Color c)
        {
            Vector2 size = sHint.CalcSize(new GUIContent(text));
            Rect r = new Rect(m.x + 26f, m.y + 14f, size.x + 4f, size.y + 2f);
            if (r.xMax > W - 8f) r.x = Mathf.Max(8f, m.x - 26f - r.width);
            foreach (var b in blockers)
                if (b.Overlaps(r)) { r.y = m.y - 14f - r.height; break; }
            Text(r, text, sHint, c);
        }

        const float StartW = 470f, ScanBtnW = 210f;

        /// <summary>FUUKA'S SCAN [Tab]: reopens the scan of the current floor (deploy and battle), between Fuuka's box and the start button.</summary>
        void DrawScanButton(GameManager gm)
        {
            Rect r = new Rect(W - StartW - 24f - 16f - ScanBtnW, LayoutBar(gm).startY + 8f, ScanBtnW, 60f);
            if (Button(r, "SCAN  [Tab]", new Color(0.1f, 0.4f, 0.38f), White)) gm.ToggleScan();
        }

        /// <summary>Fuuka's scan of the current floor, reopened mid-floor. The game waits while it's open.</summary>
        void DrawScanOverlay(GameManager gm)
        {
            Dim();
            Text(new Rect(0f, 120f, W, 60f), "FUUKA'S SCAN", sBanner, FuukaTeal);
            Rect panel = DrawScanPanel(gm, gm.FloorIndex, 200f);
            Rect btn = new Rect((W - 460f) * 0.5f, panel.yMax + 28f, 460f, 68f);
            string back = gm.State == GameState.PartySelect ? "BACK TO THE PARTY   [Tab]" : "BACK TO THE FIGHT   [Tab]";
            if (Button(btn, back, Red, White)) gm.ToggleScan();
            Text(new Rect(0f, btn.yMax + 16f, W, 30f), "The game waits while the scan is open.   Tab, Esc or Enter closes it.", sCenter, Grey);
        }

        void DrawStartButton(GameManager gm)
        {
            // Right side of the strip above the party row; Fuuka's box takes the left.
            Rect r = new Rect(W - StartW - 24f, LayoutBar(gm).startY + 8f, StartW, 60f);
            if (Button(r, ">>  FACE THE SHADOWS   [Enter]", Red, White)) gm.StartBattle();
        }

        static readonly Color FuukaTeal = new Color(0.45f, 0.9f, 0.85f);

        /// <summary>
        /// Fuuka's line box. While deploying or fighting it sits in the strip above the party row (left of the
        /// start button), so it never covers the board; on the full-screen menus it sits near the bottom.
        /// </summary>
        void DrawFuuka(GameManager gm)
        {
            if (fuukaLine == null) return;
            float t = fuukaAge / Mathf.Max(0.1f, fuukaLife);
            float a = Mathf.Clamp01(fuukaAge / 0.2f) * (t > 0.9f ? 1f - (t - 0.9f) / 0.1f : 1f);
            Rect r;
            if (gm.CanPlaceNow && gm.Towers.Count > 0)
            {
                float y = LayoutBar(gm).startY;
                r = new Rect(16f, y, Mathf.Min(980f, W - StartW - ScanBtnW - 80f), FuukaStripH);
            }
            else
            {
                float w = Mathf.Min(1000f, W - 80f);
                r = new Rect((W - w) * 0.5f, H - 132f, w, FuukaStripH + 10f);
            }
            float textH = sSmall.CalcHeight(new GUIContent(fuukaLine), r.width - 150f);
            if (textH + 16f > r.height) r = new Rect(r.x, r.yMax - textH - 16f, r.width, textH + 16f); // grows upward
            Block(r);
            Fill(r, new Color(0.02f, 0.05f, 0.06f, 0.9f * a));
            Fill(new Rect(r.x, r.y, 8, r.height), new Color(FuukaTeal.r, FuukaTeal.g, FuukaTeal.b, a));
            Text(new Rect(r.x + 20, r.y + 8, 120, 24), "FUUKA", sCardTitle, new Color(FuukaTeal.r, FuukaTeal.g, FuukaTeal.b, a));
            Text(new Rect(r.x + 20, r.y + 30, 120, 20), "navigator", sMini, new Color(0.7f, 0.8f, 0.8f, a));
            Text(new Rect(r.x + 140, r.y + 8, r.width - 150, r.height - 12), fuukaLine, sSmall, new Color(1f, 1f, 1f, a));
        }

        void DrawBanner()
        {
            if (string.IsNullOrEmpty(bannerText) || bannerAge > BannerLife) return;
            float t = bannerAge / BannerLife;
            float a = t < 0.75f ? 1f : 1f - (t - 0.75f) / 0.25f;
            float slide = Mathf.Clamp01(bannerAge / 0.18f);
            float cy = H * 0.36f;
            Slanted(-5f, new Vector2(W * 0.5f, cy), () =>
            {
                float bandW = (W + 300f) * slide;
                Fill(new Rect(-150f, cy - 56f, bandW, 112f), new Color(0f, 0f, 0f, 0.85f * a));
                Fill(new Rect(-150f, cy - 64f, bandW, 8f), new Color(bannerColor.r, bannerColor.g, bannerColor.b, a));
                Fill(new Rect(-150f, cy + 56f, bandW, 8f), new Color(bannerColor.r, bannerColor.g, bannerColor.b, a));
                Text(new Rect(0f, cy - 56f, W, 112f), bannerText, sBanner, new Color(1f, 1f, 1f, a * slide));
            });
        }

        // ---- full-screen states

        void Dim()
        {
            Rect all = new Rect(0, 0, W, H);
            Block(all);
            Fill(all, new Color(0f, 0f, 0f, 0.72f));
        }

        void DrawBriefing(GameManager gm)
        {
            Dim();
            Slanted(-4f, new Vector2(W * 0.5f, 250f), () =>
            {
                Fill(new Rect(-100f, 160f, W + 200f, 170f), Red);
                Fill(new Rect(-100f, 330f, W + 200f, 10f), White);
                Text(new Rect(0f, 168f, W, 110f), "MIDNIGHT HOUR", sTitleCenter, White);
                Text(new Rect(0f, 276f, W, 40f), "a Persona-inspired tower defense", sCenter, new Color(0.05f, 0.05f, 0.05f), false);
            });

            const float w = 980f;
            string story =
                "September. S.E.E.S. is climbing Tartarus through Tziah, the golden block. Partway up, the stairs seal shut " +
                "behind them and ahead: a powerful Shadow higher up has locked the floors with its chains, and it's sending " +
                "its Shadows to wear the team down. Its hold even suppresses their Personas.\n\n" +
                "Each floor's seal breaks only when its waves are cleared. Deploy Personas around the team's position, " +
                "hit every Shadow's weakness (the colour of its eyes) to knock it DOWN, and climb floor by floor to the " +
                "Shadow behind it all. Fuuka will navigate.\n\n" +
                "If a single Shadow reaches the team, S.E.E.S. is overrun.";
            Text(new Rect((W - w) * 0.5f, 400f, w, 300f), story, sCenter, White);

            if (Button(new Rect((W - 380f) * 0.5f, 760f, 380f, 72f), "START   [Enter]", Red, White)) gm.BeginGame();
            Text(new Rect(0f, 860f, W, 30f), "1-3 party Persona  -  4 Makoto's Personas  -  Left-click place  -  Right-click cancel  -  Enter continue / face the Shadows  -  Space pause  -  F speed",
                 sCenter, Grey);
        }

        /// <summary>The story intro (STORY.md §2): the stairs seal, and Fuuka explains, a page at a time.</summary>
        void DrawIntro(GameManager gm)
        {
            Dim();
            Slanted(-3f, new Vector2(W * 0.5f, 150f), () =>
            {
                Fill(new Rect(-100f, 90f, W + 200f, 120f), new Color(0.1f, 0.08f, 0.03f, 0.95f));
                Fill(new Rect(-100f, 200f, W + 200f, 8f), Gold);
                Text(new Rect(0f, 98f, W, 70f), "THE STAIRS SEAL", sBanner, Gold);
                Text(new Rect(0f, 166f, W, 34f), "Tartarus  ·  Tziah  ·  September", sCenter, White);
            });

            int page = Mathf.Clamp(gm.IntroPage, 0, gm.IntroPages - 1);
            float w = Mathf.Min(1100f, W - 80f);
            string line = FuukaLines.Intro[page];
            float th = sBody.CalcHeight(new GUIContent(line), w - 200f);
            Rect box = new Rect((W - w) * 0.5f, 330f, w, Mathf.Max(150f, th + 50f));
            Block(box);
            Fill(box, new Color(0.02f, 0.05f, 0.06f, 0.95f));
            Fill(new Rect(box.x, box.y, 10, box.height), FuukaTeal);
            Text(new Rect(box.x + 28, box.y + 22, 140, 30), "FUUKA", sHeader, FuukaTeal);
            Text(new Rect(box.x + 28, box.y + 56, 140, 24), "navigator", sSmall, new Color(0.7f, 0.8f, 0.8f));
            Text(new Rect(box.x + 180, box.y + 24, w - 200f, th + 10f), line, sBody, White);
            Text(new Rect(box.x, box.yMax - 32, w - 24, 26), $"{page + 1} / {gm.IntroPages}", sTagRight, Grey);

            float by = box.yMax + 40f;
            const float bw = 380f, gap = 40f;
            float x0 = (W - (bw * 2f + gap)) * 0.5f;
            bool last = page >= gm.IntroPages - 1;
            if (Button(new Rect(x0, by, bw, 68f), last ? "CHOOSE THE PARTY   [Enter]" : "NEXT   [Enter]", Red, White)) gm.NextIntroPage();
            if (Button(new Rect(x0 + bw + gap, by, bw, 68f), "SKIP   [Esc]", new Color(0.22f, 0.22f, 0.26f), White)) gm.SkipIntro();
        }

        void DrawPartySelect(GameManager gm)
        {
            // Fuuka's scan of the next floor is open on top: draw nothing clickable underneath it.
            if (gm.ScanOpen) return;
            Dim();
            bool first = gm.IsFirstPartySelect;
            int need = gm.PartySizeRequired;
            string next = gm.FloorTitle(gm.FloorIndex);
            Slanted(-3f, new Vector2(W * 0.5f, 150f), () =>
            {
                Fill(new Rect(-100f, 90f, W + 200f, 120f), Red);
                Text(new Rect(0f, 98f, W, 70f), first ? "CHOOSE YOUR PARTY" : "CHANGE THE PARTY?", sBanner, White);
                Text(new Rect(0f, 166f, W, 34f),
                     first ? $"Makoto leads. Pick {need} members to climb with him."
                           : $"A short breather before {next}. Swap members, or keep the team.",
                     sCenter, White);
            });

            // Makoto: fixed leader.
            Rect lead = new Rect((W - 900f) * 0.5f, 236f, 900f, 70f);
            Block(lead);
            Fill(lead, Panel);
            Fill(new Rect(lead.x, lead.y, 10, lead.height), Red);
            Text(new Rect(lead.x + 24, lead.y + 8, lead.width - 34, 28), "MAKOTO   ·   Leader, always in the party", sCardTitle, White);
            Text(new Rect(lead.x + 24, lead.y + 38, lead.width - 34, 24),
                 $"Wild Card: he can field any of his {gm.MakotoPersonas.Count} Personas (bottom row of the tower bar).", sSmall, Gold);

            // The 8 members, 4 x 2.
            const int cols = 4;
            const float ch = 170f, gap = 18f, y0 = 330f;
            float cw = Mathf.Min(410f, (W - 80f - (cols - 1) * gap) / cols);
            float x0 = (W - (cols * cw + (cols - 1) * gap)) * 0.5f;
            int count = gm.PartyCount;
            for (int i = 0; i < gm.Members.Count; i++)
            {
                var m = gm.Members[i];
                var p = m.persona;
                Rect r = new Rect(x0 + (i % cols) * (cw + gap), y0 + (i / cols) * (ch + gap), cw, ch);
                bool inParty = gm.IsInParty(m.id);
                string key = i < 8 ? $"[{i + 1}] " : "";
                string body = $"{p.displayName}  ·  {DefInfo.ArcanaLabel(p.arcana)}  ·  {ElementInfo.Label(p.element)}\n{p.description}";
                // When the party is full, only members already in it can be clicked (to take them out).
                bool clickable = inParty || count < need;
                if (Card(r, key + m.displayName.ToUpperInvariant(), body, p.color, inParty, clickable)) gm.TogglePartyMember(i);
                if (inParty)
                {
                    Rect badge = new Rect(r.xMax - 124f, r.yMax - 34f, 112f, 26f);
                    Fill(badge, White);
                    Text(badge, "IN PARTY", sTiny, Red, false);
                }
            }

            float infoY = y0 + 2f * (ch + gap) + 4f;
            string status = count < need ? $"Party: {count} / {need}   -   pick {need - count} more."
                                         : $"Party: {count} / {need}   -   full. Click a member to take them out.";
            Text(new Rect(0f, infoY, W, 30f), status, sCenter, count == need ? Gold : White);

            // Field limit for the coming floor (it only ever drops). Every floor starts with an empty field.
            int limit = gm.FieldLimit, prev = gm.PreviousFieldLimit;
            string limitText = first
                ? $"Field limit: {limit} towers on the field at once. It drops as you climb, and every floor is redeployed from scratch."
                : (limit < prev ? $"The seal tightens: the field limit drops from {prev} to {limit}." : $"The field limit stays at {limit}.") +
                  "  The new floor starts with an empty field.";
            Text(new Rect(0f, infoY + 32f, W, 30f), limitText, sCenter, Gold);

            bool ok = gm.CanConfirmParty;
            Rect btn = new Rect((W - 440f) * 0.5f, infoY + 96f, 440f, 68f);
            if (Button(btn, first ? "ENTER TARTARUS   [Enter]" : "CONTINUE   [Enter]", Red, White, ok))
                gm.ConfirmParty();
            Text(new Rect(0f, btn.yMax + 18f, W, 30f),
                 "Press 1-8 or click a member to add or remove them.   Enter to confirm.   " +
                 (first ? "Tab: Fuuka's scan of Floor 1." : "Tab: Fuuka's scan of the next floor."),
                 sCenter, Grey);

            // Fuuka's scan of the floor ahead (Floor 1 before the climb, the next floor at a breather), so the party
            // can be picked to counter its Shadows. The button is sized to its label, left of the confirm button.
            string scanLabel = first ? "SCAN FLOOR 1  [Tab]" : "SCAN NEXT FLOOR  [Tab]";
            float scanW = Mathf.Min(sButton.CalcSize(new GUIContent(scanLabel)).x + 40f, btn.x - 50f);
            Rect scanBtn = new Rect(btn.x - 30f - scanW, btn.y + 10f, scanW, 48f);
            if (Button(scanBtn, scanLabel, new Color(0.1f, 0.4f, 0.38f), White)) gm.ToggleScan();

            // Floor 1's guided tutorial can be switched off before the climb.
            var tut = Tutorial.Instance;
            if (first && tut != null)
            {
                Rect toggle = new Rect(btn.xMax + 30f, btn.y + 10f, 300f, 48f);
                if (Button(toggle, tut.enabledThisRun ? "TUTORIAL: ON" : "TUTORIAL: OFF",
                           tut.enabledThisRun ? new Color(0.1f, 0.4f, 0.38f) : new Color(0.22f, 0.22f, 0.26f), White))
                    tut.enabledThisRun = !tut.enabledThisRun;
            }
        }

        /// <summary>
        /// The stairs breather (STORY.md §2): talk with one party member or Fuuka. Their Arcana's bond rises,
        /// boosting their Persona and Makoto's Personas of the same Arcana. Then a short line plays.
        /// </summary>
        void DrawBond(GameManager gm)
        {
            Dim();
            var options = gm.BondOptions();
            int pick = gm.BondPick;
            Slanted(-3f, new Vector2(W * 0.5f, 150f), () =>
            {
                Fill(new Rect(-100f, 90f, W + 200f, 120f), Red);
                Text(new Rect(0f, 98f, W, 70f), "A MOMENT ON THE STAIRS", sBanner, White);
                Text(new Rect(0f, 166f, W, 34f),
                     "Talk with someone. Their bond strengthens their Persona, and Makoto's Personas of the same Arcana.", sCenter, White);
            });

            Text(new Rect(0f, 222f, W, 28f), $"{BondLines.FoolGrows}  (Fool bond: rank {gm.BondRank(Arcana.Fool)})", sCenter, Gold);

            int n = options.Count;
            const float ch = 200f, gap = 18f, y0 = 268f;
            float cw = Mathf.Min(380f, (W - 80f - (n - 1) * gap) / Mathf.Max(1, n));
            float x0 = (W - (n * cw + (n - 1) * gap)) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var o = options[i];
                Rect r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                var boosted = gm.BoostedBy(o.arcana);
                var names = new List<string>();
                foreach (var d in boosted) names.Add(d.displayName);
                int rank = gm.BondRank(o.arcana);
                string body = $"{DefInfo.ArcanaLabel(o.arcana)}  ·  bond rank {rank}/{gm.maxBondRank}\n" +
                              $"Boosts: {string.Join(", ", names)}\n" +
                              $"+{gm.bondDamageBonus * 100f:0}% damage, +{gm.bondFireRateBonus * 100f:0}% fire rate per rank" +
                              (o.member == PartyMember.None ? "\n(Fuuka is the navigator, never a tower)" : "");
                Color accent = o.member == PartyMember.None ? FuukaTeal : (gm.Member(o.member) != null ? gm.Member(o.member).persona.color : Gold);
                bool chosen = pick == i;
                if (Card(r, $"[{i + 1}] {o.name.ToUpperInvariant()}", body, accent, chosen, pick < 0) && pick < 0) gm.ChooseBond(i);
            }

            float y = y0 + ch + 30f;
            if (pick >= 0 && pick < n)
            {
                var o = options[pick];
                string line = o.member == PartyMember.None ? BondLines.Fuuka : BondLines.For(o.member);
                float w = Mathf.Min(1100f, W - 80f);
                Rect box = new Rect((W - w) * 0.5f, y, w, 110f);
                Fill(box, Panel);
                Fill(new Rect(box.x, box.y, 8, box.height), Gold);
                Text(new Rect(box.x + 24, box.y + 12, w - 40, 60), line, sBody, White);
                Text(new Rect(box.x + 24, box.y + 74, w - 40, 26),
                     $"{DefInfo.ArcanaLabel(o.arcana)} bond is now rank {gm.BondRank(o.arcana)}.", sSmall, Gold);
                Rect btn = new Rect((W - 440f) * 0.5f, box.yMax + 24f, 440f, 68f);
                if (Button(btn, "TO THE PARTY   [Enter]", Red, White)) gm.ContinueFromBond();
            }
            else
                Text(new Rect(0f, y, W, 30f), "Press 1-4 or click someone to talk with them.", sCenter, Grey);
        }

        /// <summary>
        /// Fuuka's scan of a floor, generated from its waves: every Shadow type, how many come, and their
        /// weaknesses and resistances. Shown on arrival at floor 1, and at every stairs breather for the floor ahead.
        /// </summary>
        void DrawScan(GameManager gm)
        {
            Dim();
            bool breather = gm.ScanIsBreather;
            int floor = gm.FloorIndex;
            string floorTitle = gm.FloorLabel(floor);
            Slanted(-3f, new Vector2(W * 0.5f, 150f), () =>
            {
                Fill(new Rect(-100f, 90f, W + 200f, 120f), Red);
                Text(new Rect(0f, 98f, W, 70f), breather ? "THE STAIRS" : floorTitle.ToUpperInvariant(), sBanner, White);
                Text(new Rect(0f, 166f, W, 34f),
                     breather ? $"The seal is broken. A short breather before {floorTitle}, while Fuuka scans ahead."
                              : "The stairs seal behind S.E.E.S. Fuuka scans the floor.",
                     sCenter, White);
            });

            Rect panel = DrawScanPanel(gm, floor, 240f);

            Rect btn = new Rect((W - 460f) * 0.5f, panel.yMax + 28f, 460f, 68f);
            if (Button(btn, breather ? "CONTINUE   [Enter]" : "DEPLOY   [Enter]", Red, White)) gm.ContinueFromScan();
            Text(new Rect(0f, btn.yMax + 16f, W, 30f),
                 breather ? "Next: a moment with a friend, then swap party members if you want, then deploy on the new floor (the field starts empty)." : "Next: deploy your Personas around the team.",
                 sCenter, Grey);
        }

        /// <summary>The scan panel itself: Fuuka's line, then every Shadow type with its count, HP, speed and affinities.</summary>
        Rect DrawScanPanel(GameManager gm, int floor, float top)
        {
            string floorTitle = gm.FloorLabel(floor);
            var scan = gm.ScanFloor(floor);
            int waves = floor < gm.Floors.Count ? gm.Floors[floor].waves.Count : 0;
            // Fuuka's read on the floor, under the header.
            string arrival = floor < gm.Floors.Count ? gm.Floors[floor].fuukaArrival : "";
            const float rowH = 58f, headH = 56f;
            float w = Mathf.Min(1120f, W - 80f);
            float lineH = string.IsNullOrEmpty(arrival) ? 0f : sSmall.CalcHeight(new GUIContent("FUUKA:  " + arrival), w - 40f) + 10f;
            Rect panel = new Rect((W - w) * 0.5f, top, w, headH + lineH + Mathf.Max(1, scan.Count) * rowH + 14f);
            Block(panel);
            Fill(panel, Panel);
            Fill(new Rect(panel.x, panel.y, panel.width, 5), Gold);
            Text(new Rect(panel.x + 20, panel.y + 14, w - 40, 30),
                 $"FUUKA'S SCAN   ·   {floorTitle}   ·   {waves} wave{(waves == 1 ? "" : "s")}   ·   field limit {gm.LimitForFloor(floor)}",
                 sCardTitle, Gold);

            float y = panel.y + headH;
            if (lineH > 0f)
            {
                Text(new Rect(panel.x + 20, y - 6, w - 40, lineH), "FUUKA:  " + arrival, sSmall, FuukaTeal);
                y += lineH;
            }
            if (scan.Count == 0)
                Text(new Rect(panel.x + 20, y + 16, w - 40, 26), "No Shadows detected.", sSmall, Grey);
            float nameW = w * 0.26f, statW = w * 0.2f, weakW = w * 0.3f;
            foreach (var entry in scan)
            {
                var d = entry.def;
                float x = panel.x + 20;
                Fill(new Rect(panel.x + 12, y + 4, w - 24, rowH - 8), new Color(1f, 1f, 1f, 0.04f));
                Fill(new Rect(x, y + 12, 10, rowH - 24), d.IsBoss ? Red : ElementInfo.GetColor(d.PrimaryWeakness));
                string tags = (d.IsBoss ? "  BOSS" : d.rank == ShadowRank.FloorBoss ? "  FLOOR BOSS" : "") +
                              (d.movement == ShadowMovement.Fast ? "  FAST" : d.movement == ShadowMovement.Flying ? "  FLYING" : "") +
                              (d.blocksAilments ? "  NO AILMENTS" : "");
                Text(new Rect(x + 22, y + 8, nameW - 30, 24), d.displayName, sCardTitle, White);
                Text(new Rect(x + 22, y + 32, nameW - 30, 20), $"x{entry.count}{tags}", sMini, d.IsBoss ? new Color(1f, 0.45f, 0.45f) : Grey);
                Text(new Rect(x + nameW, y + 18, statW, 22), $"HP {d.maxHP:0}   ·   {d.speed:0.#} m/s", sSmall, new Color(0.88f, 0.88f, 0.9f));
                AffinityChips(new Rect(x + nameW + statW, y + 8, weakW - 10, 44), "WEAK", d.weaknesses, Gold);
                AffinityChips(new Rect(x + nameW + statW + weakW, y + 8, w - (nameW + statW + weakW) - 40, 44), "RESISTS", d.resists, Grey);
                y += rowH;
            }
            return panel;
        }

        /// <summary>"WEAK" / "RESISTS" label with one coloured element name per entry (or "none").</summary>
        void AffinityChips(Rect r, string label, List<Element> elements, Color labelColor)
        {
            Text(new Rect(r.x, r.y, r.width, 18), label, sMini, labelColor);
            float x = r.x;
            int shown = 0;
            if (elements != null)
                foreach (var e in elements)
                {
                    if (!ElementInfo.HasAffinity(e)) continue;
                    string t = ElementInfo.Label(e);
                    float tw = sMini.CalcSize(new GUIContent(t)).x;
                    Text(new Rect(x, r.y + 20, tw + 4, 20), t, sMini, ElementInfo.GetColor(e));
                    x += tw + 14f;
                    shown++;
                }
            if (shown == 0) Text(new Rect(x, r.y + 20, 80, 20), "none", sMini, Grey);
        }

        void DrawEnd(GameManager gm, bool won)
        {
            Dim();
            Slanted(-4f, new Vector2(W * 0.5f, 330f), () =>
            {
                Fill(new Rect(-100f, 250f, W + 200f, 160f), won ? Gold : Red);
                Text(new Rect(0f, 255f, W, 150f), won ? "THE LAST SEAL BREAKS" : "S.E.E.S. IS OVERRUN",
                     won ? sTitleCenter : sBanner, won ? new Color(0.05f, 0.05f, 0.05f) : White, !won);
            });
            string stats = won
                ? $"S.E.E.S. broke all {gm.Floors.Count} seals.\nShadows defeated: {gm.Kills}     All-Out Attacks: {gm.AllOutCount}"
                : $"A Shadow broke through to the team on {gm.FloorTitle(gm.FloorIndex)}.\nShadows defeated: {gm.Kills}     All-Out Attacks: {gm.AllOutCount}";
            Text(new Rect(0f, 470f, W, 80f), stats, sCenter, White);

            if (won)
            {
                if (Button(new Rect((W - 380f) * 0.5f, 600f, 380f, 72f), "PLAY AGAIN   [R]", Red, White)) gm.ResetGame();
                return;
            }

            // Lost: retry this floor with the same party, or retreat and start the climb over.
            const float bw = 400f, gap = 40f;
            float x0 = (W - (bw * 2f + gap)) * 0.5f;
            Rect retry = new Rect(x0, 600f, bw, 72f), retreat = new Rect(x0 + bw + gap, 600f, bw, 72f);
            if (Button(retry, "RETRY FLOOR   [Enter]", Red, White)) gm.RetryFloor();
            if (Button(retreat, "RETREAT   [R]", new Color(0.22f, 0.22f, 0.26f), White)) gm.ResetGame();
            Text(new Rect(retry.x, retry.yMax + 16f, bw, 50f),
                 $"{gm.FloorTitle(gm.FloorIndex)} again with the same party.\nThe field starts empty: redeploy.", sCenter, Grey);
            Text(new Rect(retreat.x, retreat.yMax + 16f, bw, 50f),
                 "Leave Tartarus and climb again from Floor 1.\nYou choose the party again.", sCenter, Grey);
        }
    }
}
