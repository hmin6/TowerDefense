using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightHour
{
    /// <summary>
    /// ONE-CLICK SETUP: put this on an empty GameObject in an empty scene and press Play.
    /// It builds the board, path, camera, lighting and every game system at runtime.
    ///
    /// All Persona (tower) / enemy / floor stats live in the lists below and are editable in the Inspector.
    /// Right-click the component header > Reset to restore the defaults.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Content")]
        public List<EnemyDef> enemies = new List<EnemyDef>();
        [Tooltip("The sealed floors of Tartarus, in climbing order (STORY.md §3). Each holds one or more waves,\n" +
                 "and can optionally have its own path.")]
        public List<FloorDef> floors = new List<FloorDef>();

        [Header("S.E.E.S. roster (STORY.md §5). The chosen party decides what's placeable.")]
        [Tooltip("The 8 members who can join Makoto. Each places one tower: their own Persona.")]
        public List<MemberDef> members = new List<MemberDef>();
        [Tooltip("Makoto's Personas (the Wild Card). He can field each one once.")]
        public List<TowerDef> makotoPersonas = new List<TowerDef>();

        [Header("Map")]
        [Tooltip("Optional: an object whose children are path waypoints (in order). Overrides the list below.")]
        public Transform customPathRoot;
        [Tooltip("The board's default path. A floor with its own Path Points uses those instead.")]
        public List<Vector3> pathControlPoints = new List<Vector3>();
        public Vector2 boardHalfSize = new Vector2(20f, 13f);
        public float pathWidth = 2f;
        [Tooltip("Extra ground kept in view around the path, spawn and goal when the camera frames a floor (meters).")]
        public float frameMargin = 1.5f;

        [Header("Rules")]
        [Tooltip("Field limit per floor: the most towers on the field at once (STORY.md §2: 8, 7, 6, 6, 5, 4).\n" +
                 "Floor N uses entry N. Nothing raises it.")]
        public List<int> fieldLimits = new List<int>();

        [Header("SP (STORY.md §2). Each member's own SP is on their Members entry.")]
        [Tooltip("Makoto's pool, shared by all his Personas: SP at the start of the climb.")]
        public int makotoStartSP = DefaultContent.MakotoStartSP;
        public int makotoMaxSP = DefaultContent.MakotoMaxSP;
        [Tooltip("SP the attacking tower's owner gets for each weakness hit.")]
        public float spPerWeakness = 4f;
        [Tooltip("SP every party member and Makoto get at each stairs breather (STORY.md default).")]
        public int breatherTopUp = 40;
        [Tooltip("Fraction of the placement cost refunded when you dismiss a tower with X (STORY.md default: 0.5).")]
        [Range(0f, 1f)] public float dismissRefund = 0.5f;
        [Tooltip("Makoto's one skill: Persona Swap. Its SP cost is the incoming Persona's placement cost.")]
        public SkillDef personaSwap = DefaultContent.PersonaSwap();

        [Header("Opulent Hand (#15, optional)")]
        [Tooltip("Chance per floor that the treasure Shadow shows up and runs for the exit.")]
        [Range(0f, 1f)] public float opulentHandChance = 0.35f;
        [Tooltip("SP every party member and Makoto get for defeating it.")]
        public int opulentHandSP = 40;

        [Header("Story (#26)")]
        [Tooltip("Fuuka's story intro after the briefing (skippable with Esc).")]
        public bool playIntro = true;
        [Tooltip("Floor 1's guided tutorial prompts (also switchable on the party screen).")]
        public bool tutorial = true;

        [Header("Look (Tziah I: gold, palace-like corridors)")]
        public bool buildEnvironment = true;
        public Color groundColor = new Color(0.13f, 0.1f, 0.05f);
        public Color gridColor = new Color(0.62f, 0.47f, 0.16f, 0.35f);
        public Color pathColor = new Color(0.8f, 0.62f, 0.22f);
        [Tooltip("Corridor railings, pillars, arches and the border columns.")]
        public Color wallColor = new Color(0.86f, 0.67f, 0.24f);
        [Tooltip("Meters between the pillars along each side of a corridor.")]
        public float pillarSpacing = 4f;
        [Tooltip("Tartarus beyond the hall: a deep gold-black, also used for the fog.")]
        public Color skyColor = new Color(0.09f, 0.065f, 0.025f);
        [Tooltip("The warm gold light over the hall.")]
        public Color lightColor = new Color(1f, 0.87f, 0.62f);

        [Header("Optional art overrides")]
        public GameObject groundPrefab;
        public GameObject goalPrefab;
        public GameObject spawnPrefab;

        [Header("Art (#20)")]
        [Tooltip("At startup, fill every EMPTY model / sound / music / font slot with the bundled CC0 / OFL assets\n" +
                 "(Assets/Resources/MidnightHour). Anything you assign yourself always wins.")]
        public bool useBundledArt = true;
        [Tooltip("Font for headers, banners, buttons and names (body text keeps the default font).")]
        public Font displayFont;

        [Header("Volume (also live in Play mode; [ and ] change the music in game)")]
        [Tooltip("Music volume, 0-1.")]
        [Range(0f, 1f)] public float musicVolume = 0.4f;
        [Tooltip("Sound-effects volume, 0-1.")]
        [Range(0f, 1f)] public float sfxVolume = 0.7f;

        [Header("Audio (optional)")]
        [Tooltip("Eerie track for the deploy phase and the menus between floors.")]
        public AudioClip deployMusic;
        [Tooltip("Battle track, while the waves are coming.")]
        public AudioClip music;
        [Tooltip("Plays instead of the battle music while the final boss is on the field.")]
        public AudioClip bossMusic;
        [Tooltip("Played when a skill goes off.")]
        public AudioClip skillSound;
        [Tooltip("Played when the Jailer chains a tower.")]
        public AudioClip chainSound;
        public AudioClip weakSound;
        public AudioClip allOutSound;
        public AudioClip killSound;
        public AudioClip gameOverSound;
        public AudioClip victorySound;

        // Bumped when DefaultContent changes in a way old scene data can't follow (Main.unity stores these lists,
        // and the scene's values always win over the defaults).
        //   v1 (#5):  the starter Shadows were replaced by the Tziah I roster, and the floors index the new list.
        //   v2 (#25): every floor has its own Tziah I layout, and the board has the gold Tziah look.
        //   v3 (#6):  the member Personas got their role stats (pushback, combo, pierce, execute, curse, heavy).
        //   v4 (#7):  Makoto's attackers got theirs (chain lightning, multishot, interceptor, anti-air).
        //   v5 (#8):  Jack Frost's mines, Melchizedek's pulse and Shiisaa's last line.
        //   v6 (#9):  Sarasvati's and Lakshmi's auras, Thoth's SP regeneration.
        //   v7 (#10): individual SP (member pools, placement costs) and skills; kills and waves give no SP.
        //   v8 (#11): the members' signature skills.
        //   v9 (#12): the Jailer replaces the Reaper as floor 6's boss.
        //   v10 (#13): Tartarus floor numbers and Fuuka's arrival lines; the gold-black sky.
        //   v11 (#15): the Opulent Hand (appended to the Enemies list).
        //   v12 (#17): balance defaults (SP economy, Makoto's costs, Thoth, the Jailer's summons).
        //   v13: Shinjiro's skill renamed to Akasha Arts; Mudo confirmed. A targeted fix, NOT a reset: from v12 on,
        //        the student may have tuned values in the Inspector, so later steps must only touch what changed.
        //   v14 (#16): the Opulent Hand escapes at 75% of the path; shared speeds / HP nudged apart (targeted: only
        //        values still at their old defaults change).
        const int ContentVersion = 14;
        [SerializeField, HideInInspector] int contentVersion = 0;

        /// <summary>
        /// Replaces outdated saved content with the current defaults, one version step at a time. Nothing has been
        /// tuned in the Inspector yet (that's the balance pass, #17), so each step resets the content lists.
        /// </summary>
        void UpgradeContent()
        {
            if (contentVersion >= ContentVersion) return;
            if (contentVersion < 2)
            {
                groundColor = new Color(0.13f, 0.1f, 0.05f);
                gridColor = new Color(0.62f, 0.47f, 0.16f, 0.35f);
                pathColor = new Color(0.8f, 0.62f, 0.22f);
            }
            if (contentVersion < 10) skyColor = new Color(0.09f, 0.065f, 0.025f);
            if (contentVersion < 12)
            {
                makotoStartSP = DefaultContent.MakotoStartSP;
                makotoMaxSP = DefaultContent.MakotoMaxSP;
                spPerWeakness = 4f;
                breatherTopUp = 40;
                ResetContent(); // up to v12 nothing had been tuned yet, so a full reset was safe
                personaSwap = DefaultContent.PersonaSwap();
            }
            if (contentVersion < 13 && members != null)
            {
                var fresh = DefaultContent.Members();
                foreach (var m in members)
                {
                    if (m == null || m.skill == null) continue;
                    var def = fresh.Find(f => f.id == m.id);
                    if (def == null) continue;
                    if (m.id == PartyMember.Shinjiro || m.id == PartyMember.Koromaru)
                    {
                        m.skill.displayName = def.skill.displayName;
                        m.skill.description = def.skill.description;
                    }
                }
            }
            if (contentVersion < 14 && enemies != null)
            {
                // name -> (old speed, old HP): only values nobody has tuned yet are moved to the new defaults.
                var old = new Dictionary<string, Vector2>
                {
                    { "Death Twins", new Vector2(2.8f, 130f) }, { "Magical Magus", new Vector2(3.0f, 120f) },
                    { "Hakurou Musha", new Vector2(2.6f, 420f) }, { "The Jailer", new Vector2(1.0f, 3200f) },
                    { "Opulent Hand", new Vector2(6.4f, 140f) },
                };
                var fresh = DefaultContent.Enemies();
                foreach (var en in enemies)
                {
                    if (en == null || !old.TryGetValue(en.displayName, out Vector2 was)) continue;
                    var now = fresh.Find(f => f.displayName == en.displayName);
                    if (now == null) continue;
                    if (Mathf.Approximately(en.speed, was.x)) en.speed = now.speed;
                    if (Mathf.Approximately(en.maxHP, was.y)) en.maxHP = now.maxHP;
                    if (en.rank == ShadowRank.Treasure && en.escapeAt <= 0f) en.escapeAt = now.escapeAt;
                }
            }
            contentVersion = ContentVersion;
        }

        void ResetContent()
        {
            enemies = DefaultContent.Enemies();
            floors = DefaultContent.Floors();
            members = DefaultContent.Members();
            makotoPersonas = DefaultContent.MakotoPersonas();
            fieldLimits = DefaultContent.FieldLimits();
        }

        void OnValidate()
        {
            UpgradeContent();
            // Tuning the volumes in the Inspector during Play mode applies right away.
            if (Application.isPlaying && GameManager.Instance != null) GameManager.Instance.SetVolumes(musicVolume, sfxVolume);
        }

        void Reset()
        {
            contentVersion = ContentVersion;
            ResetContent();
            pathControlPoints = DefaultContent.PathPoints();
        }

        void FillMissing()
        {
            if (enemies == null || enemies.Count == 0) enemies = DefaultContent.Enemies();
            if (floors == null || floors.Count == 0) floors = DefaultContent.Floors();
            if (members == null || members.Count == 0) members = DefaultContent.Members();
            if (makotoPersonas == null || makotoPersonas.Count == 0) makotoPersonas = DefaultContent.MakotoPersonas();
            if (fieldLimits == null || fieldLimits.Count == 0) fieldLimits = DefaultContent.FieldLimits();
            if (pathControlPoints == null || pathControlPoints.Count < 2) pathControlPoints = DefaultContent.PathPoints();
        }

        void Awake()
        {
            UpgradeContent();
            FillMissing();
            if (useBundledArt) ArtLibrary.Fill(this);

            Camera cam = SetupCamera();
            SetupLighting();

            // Path: the board's default route. Each floor can swap in its own (ApplyFloorLayout).
            path = new GameObject("Enemy Path").AddComponent<EnemyPath>();
            if (buildEnvironment) BuildGround();
            else EnsureGroundCollider();
            ApplyFloorLayout(floors.Count > 0 ? floors[0].pathPoints : null);

            // Systems (spawner first so GameManager can find it)
            var systems = new GameObject("Game Systems");
            var spawner = systems.AddComponent<WaveSpawner>();
            var gm = systems.AddComponent<GameManager>();
            gm.fieldLimits = fieldLimits;
            gm.makotoStartSP = makotoStartSP;
            gm.makotoMaxSP = makotoMaxSP;
            gm.spPerWeakness = spPerWeakness;
            gm.breatherTopUp = breatherTopUp;
            gm.dismissRefund = dismissRefund;
            gm.personaSwap = personaSwap;
            gm.weakSound = weakSound;
            gm.allOutSound = allOutSound;
            gm.killSound = killSound;
            gm.gameOverSound = gameOverSound;
            gm.victorySound = victorySound;
            gm.skillSound = skillSound;
            gm.chainSound = chainSound;
            gm.Configure(enemies, floors, spawner, ApplyFloorLayout);
            gm.ConfigureRoster(members, makotoPersonas);

            systems.AddComponent<SkillSystem>();
            gm.playIntro = playIntro;
            gm.opulentHandChance = opulentHandChance;
            gm.opulentHandSP = opulentHandSP;
            systems.AddComponent<Tutorial>().enabledThisRun = tutorial;
            var placer = systems.AddComponent<TowerPlacer>();
            placer.mapHalfExtents = boardHalfSize - Vector2.one * 0.8f;
            placer.pathClearance = pathWidth * 0.5f + 0.7f;
            systems.AddComponent<HUD>().displayFont = displayFont;

            var src = cam.gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.spatialBlend = 0f;
            gm.SetMusic(src, deployMusic, music, bossMusic);
            gm.SetVolumes(musicVolume, sfxVolume);
        }

        // ------------------------------------------------------------ Floor layout

        EnemyPath path;
        Transform layoutRoot;
        readonly List<Vector3> layoutPoints = new List<Vector3>();

        List<Vector3> DefaultPathPoints()
        {
            var pts = new List<Vector3>();
            if (customPathRoot != null && customPathRoot.childCount >= 2)
                foreach (Transform t in customPathRoot) pts.Add(new Vector3(t.position.x, 0f, t.position.z));
            else
                pts.AddRange(pathControlPoints);
            return pts;
        }

        /// <summary>
        /// Puts a floor's path in place: the spline the Shadows follow, plus its visuals (path strip, spawn
        /// portal, goal). Fewer than 2 points = the board's default path. Does nothing if the path is unchanged.
        /// </summary>
        public void ApplyFloorLayout(List<Vector3> floorPoints)
        {
            var pts = floorPoints != null && floorPoints.Count >= 2 ? new List<Vector3>(floorPoints) : DefaultPathPoints();
            for (int i = 0; i < pts.Count; i++) pts[i] = new Vector3(pts[i].x, 0f, pts[i].z);
            if (layoutRoot != null && SamePoints(pts, layoutPoints)) return;

            layoutPoints.Clear();
            layoutPoints.AddRange(pts);
            path.SetControlPoints(pts);

            if (layoutRoot != null) Destroy(layoutRoot.gameObject);
            layoutRoot = new GameObject("Floor Layout").transform;
            if (buildEnvironment)
            {
                BuildPathVisuals(path, layoutRoot);
                BuildCorridor(path, layoutRoot);
                BuildSpawnAndGoal(path, layoutRoot);
            }
            if (CameraRig.Instance != null) CameraRig.Instance.SetFrameBounds(LayoutFrameBounds());
        }

        /// <summary>What the camera must keep on screen (#22): every path point, the spawn and the goal, plus a margin.</summary>
        Bounds LayoutFrameBounds()
        {
            var pts = path.Points;
            var b = new Bounds(pts.Count > 0 ? pts[0] : Vector3.zero, Vector3.zero);
            foreach (var p in pts) b.Encapsulate(p);
            b.Encapsulate(path.StartPoint + Vector3.up * 3f);     // spawn portal
            path.Evaluate(path.TotalLength, out Vector3 endDir);
            endDir.y = 0f;
            b.Encapsulate(path.EndPoint + endDir.normalized * 4.5f + Vector3.up * 3.5f);  // the holdout and its sealed stairs
            b.Encapsulate(path.EndPoint + Vector3.up * 3f);
            float m = pathWidth * 0.5f + frameMargin;
            b.Expand(new Vector3(m * 2f, 0f, m * 2f));
            return b;
        }

        static bool SamePoints(List<Vector3> a, List<Vector3> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if ((a[i] - b[i]).sqrMagnitude > 1e-6f) return false;
            return true;
        }

        Camera SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            // Placeholder pose; CameraRig frames the floor's whole layout once it's built (any aspect ratio).
            cam.transform.position = new Vector3(0f, 27f, -23f);
            cam.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyColor;
            cam.farClipPlane = 300f;
            if (cam.GetComponent<CameraRig>() == null) cam.gameObject.AddComponent<CameraRig>();
            return cam;
        }

        void SetupLighting()
        {
            Light sun = null;
            foreach (var l in FindObjectsOfTypeCompat())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Tartarus Light").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.color = lightColor;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.33f, 0.27f, 0.17f); // warm, so the gold reads as gold
            RenderSettings.fog = true;
            RenderSettings.fogColor = skyColor;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 120f;
        }

        static Light[] FindObjectsOfTypeCompat()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<Light>();
#endif
        }

        // ------------------------------------------------------------ Environment

        void BuildGround()
        {
            var env = new GameObject("Environment").transform;

            GameObject ground;
            if (groundPrefab != null)
            {
                ground = Instantiate(groundPrefab, env);
                EnsureGroundCollider();
            }
            else
            {
                ground = VisualFactory.Prim(PrimitiveType.Cube, env, new Vector3(0f, -0.5f, 0f),
                                            new Vector3(boardHalfSize.x * 2f, 1f, boardHalfSize.y * 2f), groundColor, 0f,
                                            keepCollider: true, name: "Ground");
            }
            ground.AddComponent<GroundMarker>();

            // Faint grid so players can read placement spots.
            var grid = new GameObject("Grid").transform;
            grid.SetParent(env, false);
            for (float x = -boardHalfSize.x; x <= boardHalfSize.x + 0.01f; x += 2f)
            {
                var lr = VisualFactory.Line(grid, gridColor, 0.03f, "GridX");
                lr.positionCount = 2;
                lr.SetPosition(0, new Vector3(x, 0.01f, -boardHalfSize.y));
                lr.SetPosition(1, new Vector3(x, 0.01f, boardHalfSize.y));
            }
            for (float z = -boardHalfSize.y; z <= boardHalfSize.y + 0.01f; z += 2f)
            {
                var lr = VisualFactory.Line(grid, gridColor, 0.03f, "GridZ");
                lr.positionCount = 2;
                lr.SetPosition(0, new Vector3(-boardHalfSize.x, 0.01f, z));
                lr.SetPosition(1, new Vector3(boardHalfSize.x, 0.01f, z));
            }

            // Palace colonnade around the board (decoration only: outside the build area, no colliders).
            var deco = new GameObject("Decor").transform;
            deco.SetParent(env, false);
            float bx = boardHalfSize.x + 1.4f, bz = boardHalfSize.y + 1.4f;
            for (int i = 0; i <= 12; i++)
                Column(deco, new Vector3(Mathf.Lerp(-bx, bx, i / 12f), 0f, bz), 5.5f, 0.75f);   // far side: tall
            for (int i = 0; i <= 7; i++)
            {
                float z = Mathf.Lerp(-bz, bz, i / 7f);
                Column(deco, new Vector3(-bx, 0f, z), 3.2f, 0.6f);                              // sides: lower
                Column(deco, new Vector3(bx, 0f, z), 3.2f, 0.6f);
            }
            // A low gilded wall on the near side, so the board reads as a hall without hiding anything.
            VisualFactory.Prim(PrimitiveType.Cube, deco, new Vector3(0f, 0.2f, -bz), new Vector3(bx * 2f, 0.4f, 0.5f), wallColor * 0.8f, 0.1f);
        }

        /// <summary>A Tziah palace column: base, shaft and a glowing gold capital.</summary>
        void Column(Transform parent, Vector3 at, float height, float width)
        {
            VisualFactory.Prim(PrimitiveType.Cube, parent, at + Vector3.up * 0.15f, new Vector3(width * 1.5f, 0.3f, width * 1.5f), wallColor * 0.7f);
            VisualFactory.Prim(PrimitiveType.Cylinder, parent, at + Vector3.up * height * 0.5f, new Vector3(width, height * 0.5f, width), wallColor * 0.85f, 0.05f);
            VisualFactory.Prim(PrimitiveType.Cube, parent, at + Vector3.up * (height + 0.2f), new Vector3(width * 1.6f, 0.4f, width * 1.6f), wallColor, 0.35f);
        }

        void EnsureGroundCollider()
        {
            foreach (var gmk in FindGroundMarkers()) if (gmk != null) return;
            var floor = new GameObject("Invisible Ground");
            var box = floor.AddComponent<BoxCollider>();
            box.size = new Vector3(boardHalfSize.x * 2f, 1f, boardHalfSize.y * 2f);
            box.center = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<GroundMarker>();
        }

        static GroundMarker[] FindGroundMarkers()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<GroundMarker>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<GroundMarker>();
#endif
        }

        void BuildPathVisuals(EnemyPath path, Transform parent)
        {
            var root = new GameObject("Path Visual").transform;
            root.SetParent(parent, false);
            var pts = path.Points;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 d = b - a;
                float len = d.magnitude;
                if (len < 1e-3f) continue;
                var seg = VisualFactory.Prim(PrimitiveType.Cube, root, (a + b) * 0.5f + Vector3.up * 0.02f,
                                             new Vector3(pathWidth, 0.04f, len + 0.05f), pathColor, 0.25f);
                seg.transform.rotation = Quaternion.LookRotation(d);
                seg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            for (int i = 0; i < pts.Count; i++)
            {
                var joint = VisualFactory.Prim(PrimitiveType.Cylinder, root, pts[i] + Vector3.up * 0.02f,
                                               new Vector3(pathWidth, 0.02f, pathWidth), pathColor, 0.25f);
                joint.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Tziah I corridor walls: a low gilded railing along both edges of the path, with pillars every
        /// <see cref="pillarSpacing"/> meters. Pieces that would land on another stretch of the corridor (inside a
        /// bend) are skipped. They have no colliders, so they never block placement, shots or knockdowns.
        /// </summary>
        void BuildCorridor(EnemyPath path, Transform parent)
        {
            var root = new GameObject("Corridor").transform;
            root.SetParent(parent, false);
            float half = pathWidth * 0.5f + 0.2f;
            var pts = path.Points;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1], d = b - a;
                float len = d.magnitude;
                if (len < 1e-3f) continue;
                Vector3 n = new Vector3(d.z, 0f, -d.x) / len;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 mid = (a + b) * 0.5f + n * half * side;
                    if (path.DistanceToPathXZ(mid) < half - 0.05f) continue;
                    var rail = VisualFactory.Prim(PrimitiveType.Cube, root, mid + Vector3.up * 0.22f, new Vector3(0.14f, 0.44f, len + 0.1f),
                                                  wallColor * 0.9f, 0.08f);
                    rail.transform.rotation = Quaternion.LookRotation(d);
                    rail.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            for (float dist = 1.5f; dist < path.TotalLength - 1.5f; dist += Mathf.Max(1f, pillarSpacing))
            {
                Vector3 p = path.Evaluate(dist, out Vector3 dir);
                Vector3 n = new Vector3(dir.z, 0f, -dir.x);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 q = p + n * (half + 0.05f) * side;
                    if (path.DistanceToPathXZ(q) < half - 0.05f) continue;
                    VisualFactory.Prim(PrimitiveType.Cylinder, root, q + Vector3.up * 0.65f, new Vector3(0.32f, 0.65f, 0.32f), wallColor * 0.8f);
                    VisualFactory.Prim(PrimitiveType.Sphere, root, q + Vector3.up * 1.45f, Vector3.one * 0.36f, wallColor, 0.9f);
                }
            }
        }

        void BuildSpawnAndGoal(EnemyPath path, Transform parent)
        {
            Vector3 start = path.StartPoint;
            Vector3 end = path.EndPoint;
            path.Evaluate(0f, out Vector3 startDir);
            path.Evaluate(path.TotalLength, out Vector3 endDir);
            startDir.y = 0f;
            endDir.y = 0f;

            // Spawn: a dark gold arch where the Shadows pour out of Tartarus.
            if (spawnPrefab != null) Instantiate(spawnPrefab, start, Quaternion.LookRotation(startDir), parent);
            else
            {
                var portal = new GameObject("Spawn Portal").transform;
                portal.SetParent(parent, false);
                portal.SetPositionAndRotation(start, Quaternion.LookRotation(startDir));
                Color dark = Color.Lerp(wallColor, Color.black, 0.55f);
                VisualFactory.Prim(PrimitiveType.Cube, portal, new Vector3(-1.7f, 1.6f, 0f), new Vector3(0.5f, 3.2f, 0.5f), dark);
                VisualFactory.Prim(PrimitiveType.Cube, portal, new Vector3(1.7f, 1.6f, 0f), new Vector3(0.5f, 3.2f, 0.5f), dark);
                VisualFactory.Prim(PrimitiveType.Cube, portal, new Vector3(0f, 3.35f, 0f), new Vector3(4.1f, 0.4f, 0.6f), wallColor, 0.3f);
                VisualFactory.Prim(PrimitiveType.Cylinder, portal, new Vector3(0f, 0.05f, 0f), new Vector3(2.8f, 0.05f, 2.8f),
                                   new Color(0.3f, 0.05f, 0.45f), 1.8f);
                var cube = VisualFactory.Prim(PrimitiveType.Cube, portal, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.8f,
                                              new Color(0.55f, 0.15f, 0.9f), 2f);
                var spin = cube.AddComponent<Spin>();
                spin.degreesPerSecond = new Vector3(40f, 90f, 25f);
                spin.bobHeight = 0.3f;
            }

            // Goal: the team's holdout. A gold dais in front of the sealed staircase (its chains are the Jailer's).
            if (goalPrefab != null) Instantiate(goalPrefab, end, Quaternion.LookRotation(endDir), parent);
            else
            {
                var hold = new GameObject("Team Position").transform;
                hold.SetParent(parent, false);
                hold.SetPositionAndRotation(end, Quaternion.LookRotation(endDir));
                VisualFactory.Prim(PrimitiveType.Cylinder, hold, new Vector3(0f, 0.12f, 0.6f), new Vector3(3.4f, 0.12f, 3.4f), wallColor, 0.25f, false, "Dais");
                // The sealed stairs up: four gold steps rising away from the corridor.
                for (int s = 0; s < 4; s++)
                    VisualFactory.Prim(PrimitiveType.Cube, hold, new Vector3(0f, 0.25f + s * 0.45f, 2.6f + s * 0.55f),
                                       new Vector3(2.6f, 0.5f + s * 0.9f, 0.6f), Color.Lerp(wallColor, Color.white, 0.1f * s), 0.1f);
                // The seal: two crossed chains and a padlock over the stairs.
                Color chain = new Color(0.16f, 0.15f, 0.17f);
                var c1 = VisualFactory.Prim(PrimitiveType.Cube, hold, new Vector3(0f, 1.7f, 2.2f), new Vector3(3.2f, 0.16f, 0.16f), chain);
                c1.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
                var c2 = VisualFactory.Prim(PrimitiveType.Cube, hold, new Vector3(0f, 1.7f, 2.2f), new Vector3(3.2f, 0.16f, 0.16f), chain);
                c2.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
                VisualFactory.Prim(PrimitiveType.Cube, hold, new Vector3(0f, 1.7f, 2.05f), new Vector3(0.6f, 0.7f, 0.3f), new Color(0.55f, 0.45f, 0.2f), 0.4f, false, "Padlock");
                // S.E.E.S. stands here: a red armband-coloured banner on a pole.
                VisualFactory.Prim(PrimitiveType.Cylinder, hold, new Vector3(-1.3f, 1.4f, 0.6f), new Vector3(0.1f, 1.4f, 0.1f), new Color(0.2f, 0.2f, 0.22f));
                VisualFactory.Prim(PrimitiveType.Cube, hold, new Vector3(-0.8f, 2.4f, 0.6f), new Vector3(0.95f, 0.6f, 0.05f), new Color(0.8f, 0.06f, 0.1f), 0.3f, false, "S.E.E.S. Banner");
            }
        }
    }
}
