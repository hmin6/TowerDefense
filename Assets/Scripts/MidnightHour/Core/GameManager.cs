using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    public enum GameState { Briefing, Planning, Battle, Scan, Victory, GameOver, PartySelect, Bond, Intro }

    /// <summary>
    /// Game rules and flow (STORY.md §2). S.E.E.S. climbs 6 sealed floors of Tartarus:
    ///
    ///   Briefing -> Intro (Fuuka explains) -> PartySelect (Makoto + 3) -> Scan (arrive: the stairs seal, Fuuka scans floor 1)
    ///     -> Planning (deploy) -> Battle (the floor's waves) -> SEAL BROKEN
    ///     -> Scan (the stairs breather: Fuuka previews the next floor) -> Bond (talk with a friend)
    ///     -> PartySelect (swap members)
    ///     -> Planning (next floor, on its own layout, with an empty field) -> ...
    ///   Clearing floor 6 is a victory.
    ///
    /// The game ends the moment any Shadow reaches the team's position (S.E.E.S. is overrun).
    /// Then: Retry floor (same party, this floor again, empty field) or Retreat (restart from floor 1).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Rules")]
        public float weaknessMultiplier = 1.5f;
        public float resistMultiplier = 0.5f;
        public float knockdownDuration = 1.6f;

        [Header("Shadows")]
        [Tooltip("How high flying Shadows (Writhing Tiara, Tranquil Idol) hover above the path, in meters.")]
        public float flyingHeight = 2.5f;

        [Header("Floors")]
        [Tooltip("Seconds between two waves on the same floor (towers can still be placed).")]
        public float wavePause = 4f;

        [Header("Field limit (STORY.md §2)")]
        [Tooltip("Most towers allowed on the field at once, per floor (STORY.md: 8, 7, 6, 6, 5, 4). " +
                 "Floor N uses entry N; later floors reuse the last entry.")]
        public List<int> fieldLimits = new List<int> { 8, 7, 6, 6, 5, 4 };

        [Header("SP (STORY.md §2): each member has their own; Makoto's Personas share his")]
        public int makotoStartSP = 150;
        public int makotoMaxSP = 200;
        [Tooltip("SP the attacking tower's owner gets for each weakness hit.")]
        public float spPerWeakness = 4f;
        [Tooltip("SP every party member and Makoto get at each stairs breather.")]
        public int breatherTopUp = 40;
        [Tooltip("Fraction of the placement cost refunded when a tower is dismissed with X.")]
        [Range(0f, 1f)] public float dismissRefund = 0.5f;
        [Tooltip("Makoto's one skill.")]
        public SkillDef personaSwap = new SkillDef();

        [Header("Party (STORY.md §2)")]
        [Tooltip("How many members join Makoto. STORY.md: 3. Keys 1-3 pick their Personas, so 3 is the maximum.")]
        [Range(1, 3)] public int partySize = 3;

        [Header("Bonds (STORY.md §2): per rank of the Persona's Arcana")]
        [Tooltip("Damage bonus per bond rank (0.1 = +10%).")]
        public float bondDamageBonus = 0.1f;
        [Tooltip("Fire-rate bonus per bond rank (0.05 = +5%).")]
        public float bondFireRateBonus = 0.05f;
        [Tooltip("Highest rank a bond can reach (talking again keeps adding a rank until then).")]
        public int maxBondRank = 5;

        [Header("Opulent Hand (#15, optional)")]
        [Tooltip("Chance per floor that the treasure Shadow shows up during the battle (0 = never).")]
        [Range(0f, 1f)] public float opulentHandChance = 0.35f;
        [Tooltip("SP every party member and Makoto get for defeating it.")]
        public int opulentHandSP = 40;

        [Header("Story (#26)")]
        [Tooltip("Play Fuuka's story intro after the briefing.")]
        public bool playIntro = true;

        [Header("All-Out Attack")]
        [Tooltip("Fraction of each Shadow's MAX HP dealt when every Shadow on the field is knocked down.")]
        public float allOutDamageFraction = 0.5f;
        public float allOutCooldown = 6f;

        [Header("Showcase toggles (also P / L in game)")]
        [Tooltip("OFF = lead from current velocity (assignment spec). ON = predict along the path, around corners.")]
        public bool pathAwareAim = false;
        public bool showAimLines = false;

        [Header("Audio (optional)")]
        public AudioClip weakSound;
        public AudioClip allOutSound;
        public AudioClip killSound;
        public AudioClip gameOverSound;
        public AudioClip victorySound;
        public AudioClip skillSound;
        public AudioClip chainSound;

        AudioSource musicSource;
        AudioClip deployMusic, battleMusic, bossMusic;

        /// <summary>Music volume (0-1). Set from GameBootstrap; [ and ] change it in game.</summary>
        public float MusicVolume { get; private set; } = 0.4f;
        /// <summary>Sound-effects volume (0-1).</summary>
        public float SfxVolume { get; private set; } = 0.7f;

        /// <summary>
        /// The music player (on the camera). An eerie track for deploying and the menus between floors, a tense one
        /// while the waves come, and a heavy one while the final boss is on the field (<see cref="UpdateMusic"/>).
        /// </summary>
        public void SetMusic(AudioSource source, AudioClip deploy, AudioClip battle, AudioClip boss)
        {
            musicSource = source;
            deployMusic = deploy;
            battleMusic = battle;
            bossMusic = boss;
            UpdateMusic();
        }

        public void SetVolumes(float music, float sfxVol)
        {
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfxVol);
            if (musicSource != null) musicSource.volume = MusicVolume;
            if (sfx != null) sfx.volume = SfxVolume;
        }

        void UpdateMusic()
        {
            bool bossOut = false;
            foreach (var e in Enemy.All) if (e != null && e.IsAlive && e.Def.IsBoss) { bossOut = true; break; }
            AudioClip want = bossOut && bossMusic != null ? bossMusic
                           : State == GameState.Battle && battleMusic != null ? battleMusic
                           : deployMusic != null ? deployMusic : battleMusic;
            SwitchMusic(want);
        }

        void SwitchMusic(AudioClip clip)
        {
            if (musicSource == null || clip == null || musicSource.clip == clip) return;
            musicSource.clip = clip;
            musicSource.Play();
        }

        void StepMusicVolume(float delta)
        {
            SetVolumes(Mathf.Round((MusicVolume + delta) * 10f) / 10f, SfxVolume);
            if (HUD.Instance != null) HUD.Instance.Notice($"MUSIC {Mathf.RoundToInt(MusicVolume * 100f)}%");
        }

        /// <summary>What the player can place right now: the party members' Personas first, then Makoto's.</summary>
        public List<TowerDef> Towers { get; private set; } = new List<TowerDef>();
        /// <summary>How many entries at the start of <see cref="Towers"/> belong to party members (keys 1-3).</summary>
        public int MemberTowerCount { get; private set; }
        public List<EnemyDef> Enemies { get; private set; } = new List<EnemyDef>();
        public List<FloorDef> Floors { get; private set; } = new List<FloorDef>();
        public List<MemberDef> Members { get; private set; } = new List<MemberDef>();
        public List<TowerDef> MakotoPersonas { get; private set; } = new List<TowerDef>();

        public GameState State { get; private set; } = GameState.Briefing;
        public int StateChangedFrame { get; private set; } = -1;
        /// <summary>0-based floor the team is on (or, during the breather, the floor it's climbing to).</summary>
        public int FloorIndex { get; private set; }
        /// <summary>0-based wave within the current floor.</summary>
        public int WaveInFloor { get; private set; }
        /// <summary>Seconds until the next wave on this floor starts (0 = a wave is running).</summary>
        public float WaveGapTimer { get; private set; }
        /// <summary>True when the Scan screen is the stairs breather (preview of the next floor), false on arrival at floor 1.</summary>
        public bool ScanIsBreather { get; private set; }
        public int Kills { get; private set; }
        public int AllOutCount { get; private set; }
        public bool IsPaused { get; private set; }
        public int GameSpeed { get; private set; } = 1;

        public int TowerCount { get { return Tower.All.Count; } }
        /// <summary>The current floor's field limit. Placing is free; this is the only limit, and nothing raises it.</summary>
        public int FieldLimit { get { return LimitForFloor(FloorIndex); } }
        public bool FieldFull { get { return TowerCount >= FieldLimit; } }
        public bool CanPlaceNow { get { return State == GameState.Planning || State == GameState.Battle; } }
        public bool IsModalState
        {
            get
            {
                return State == GameState.Briefing || State == GameState.Intro || State == GameState.PartySelect || State == GameState.Bond ||
                       State == GameState.Scan || State == GameState.Victory || State == GameState.GameOver;
            }
        }
        public int ShadowsRemaining
        {
            get
            {
                int queued = 0;
                var floor = CurrentFloor;
                if (State == GameState.Battle && floor != null)
                    for (int w = WaveInFloor + (WaveGapTimer > 0f ? 0 : 1); w < floor.waves.Count; w++)
                        queued += CountShadows(floor.waves[w]);
                return queued + (spawner != null ? spawner.RemainingToSpawn : 0) + Enemy.AliveCount;
            }
        }

        public FloorDef CurrentFloor { get { return FloorIndex >= 0 && FloorIndex < Floors.Count ? Floors[FloorIndex] : null; } }
        public int FloorNumber { get { return Mathf.Min(FloorIndex + 1, Floors.Count); } }
        public int WaveCount { get { var f = CurrentFloor; return f != null ? f.waves.Count : 0; } }

        public string FloorTitle(int floor)
        {
            if (floor < 0 || floor >= Floors.Count) return "";
            var t = Floors[floor].title;
            return string.IsNullOrEmpty(t) ? $"Floor {floor + 1}" : t;
        }

        /// <summary>"Floor 1  ·  116F": the title plus its Tartarus floor number (if it has one).</summary>
        public string FloorLabel(int floor)
        {
            if (floor < 0 || floor >= Floors.Count) return "";
            int tf = Floors[floor].tartarusFloor;
            return tf > 0 ? $"{FloorTitle(floor)}  ·  {tf}F" : FloorTitle(floor);
        }

        /// <summary>Fuuka speaks (the navigator's line box). Interrupting lines replace whatever she was saying.</summary>
        public void Fuuka(string line, bool interrupt = false)
        {
            if (HUD.Instance != null && !string.IsNullOrEmpty(line)) HUD.Instance.Fuuka(line, interrupt);
        }

        // The members chosen to go with Makoto. Cleared on restart: starting over means choosing again.
        readonly List<PartyMember> party = new List<PartyMember>();
        WaveSpawner spawner;
        System.Action<List<Vector3>> applyLayout;
        AudioSource sfx;
        float allOutTimer;
        // Snapshot taken when a floor's deploy phase starts, so Retry floor can rewind to it.
        int floorStartKills, floorStartAllOuts;
        readonly Dictionary<PartyMember, float> floorStartSP = new Dictionary<PartyMember, float>();

        static readonly Color SealGold = new Color(1f, 0.85f, 0.2f);
        static readonly Color DangerRed = new Color(0.86f, 0.06f, 0.12f);

        void Awake()
        {
            Instance = this;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            sfx.volume = SfxVolume;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        /// <param name="layout">Builds a floor's path and its visuals (null or under 2 points = the board's default path).</param>
        public void Configure(List<EnemyDef> enemies, List<FloorDef> floors, WaveSpawner waveSpawner,
                              System.Action<List<Vector3>> layout)
        {
            Enemies = enemies;
            Floors = floors ?? new List<FloorDef>();
            spawner = waveSpawner;
            applyLayout = layout;
            Time.timeScale = 1f;
        }

        /// <summary>The S.E.E.S. roster. Party selection turns it into the placeable <see cref="Towers"/>.</summary>
        public void ConfigureRoster(List<MemberDef> members, List<TowerDef> makotoPersonas)
        {
            Members = members ?? new List<MemberDef>();
            MakotoPersonas = makotoPersonas ?? new List<TowerDef>();
        }

        // ------------------------------------------------------------ Loop

        void Update()
        {
            HandleKeys();
            UpdateMusic();
            if (tutorialHold > 0f)
            {
                tutorialHold -= Time.unscaledDeltaTime;
                if (tutorialHold <= 0f) ApplyTimeScale();
            }

            if (State == GameState.Battle)
            {
                RegenerateSP(Time.deltaTime);
                UpdateTreasure(Time.deltaTime);
                CheckAllOutAttack();
                if (WaveGapTimer > 0f)
                {
                    WaveGapTimer -= Time.deltaTime;
                    if (WaveGapTimer <= 0f) BeginWave();
                }
                else if (spawner != null && spawner.Done && Enemy.AliveCount == 0)
                {
                    WaveCleared();
                }
            }
        }

        void HandleKeys()
        {
            // Music volume works on every screen, even with the scan open or paused.
            if (InputCompat.Down(GameKey.MusicDown)) StepMusicVolume(-0.1f);
            if (InputCompat.Down(GameKey.MusicUp)) StepMusicVolume(0.1f);

            // Fuuka's scan, reopened mid-floor: while it's open, the game waits and only closing it does anything.
            if (ScanOpen)
            {
                if (InputCompat.Down(GameKey.Scan) || InputCompat.Down(GameKey.Cancel) || InputCompat.Down(GameKey.StartNight))
                    ToggleScan();
                return;
            }
            if (InputCompat.Down(GameKey.Scan) && CanOpenScan && !IsPaused)
            {
                ToggleScan();
                return;
            }

            if (InputCompat.Down(GameKey.StartNight))
            {
                if (State == GameState.Briefing) BeginGame();
                else if (State == GameState.Intro) NextIntroPage();
                else if (State == GameState.Planning) StartBattle();
                else if (State == GameState.Scan) ContinueFromScan();
                else if (State == GameState.PartySelect) ConfirmParty();
                else if (State == GameState.Bond) ContinueFromBond();
                else if (State == GameState.GameOver) RetryFloor();
            }

            // Keys 1-8 toggle members. Skip the frame the screen opened, so the key that opened it can't also toggle.
            if (State == GameState.PartySelect && Time.frameCount != StateChangedFrame)
            {
                for (int i = 0; i < PartyKeys.Length; i++)
                    if (InputCompat.Down(PartyKeys[i])) TogglePartyMember(i);
            }

            // Keys 1-4 pick who to talk to at the breather (the party, then Fuuka).
            if (State == GameState.Bond && Time.frameCount != StateChangedFrame && BondPick < 0)
            {
                for (int i = 0; i < 4; i++)
                    if (InputCompat.Down(PartyKeys[i])) ChooseBond(i);
            }

            if (State == GameState.Intro && InputCompat.Down(GameKey.Cancel)) SkipIntro();

            if (InputCompat.Down(GameKey.Pause) && CanPlaceNow) TogglePause();
            if (InputCompat.Down(GameKey.Speed)) CycleSpeed();
            if (InputCompat.Down(GameKey.AimMode))
            {
                pathAwareAim = !pathAwareAim;
                Banner(pathAwareAim ? "PATH-AWARE AIM" : "LINEAR LEAD AIM", Color.white);
            }
            if (InputCompat.Down(GameKey.AimLines)) showAimLines = !showAimLines;
            if (InputCompat.Down(GameKey.Restart) && (State == GameState.Victory || State == GameState.GameOver || IsPaused))
                ResetGame();
        }

        void SetState(GameState s)
        {
            ScanOpen = false;
            State = s;
            StateChangedFrame = Time.frameCount;
            ApplyTimeScale();
        }

        void ApplyTimeScale()
        {
            float speed = tutorialHold > 0f ? 0.2f : GameSpeed; // the tutorial's slow-motion hold
            Time.timeScale = (State == GameState.GameOver || IsPaused || ScanOpen) ? 0f : speed;
        }

        /// <summary>True while Fuuka's scan of the current floor is open over the deploy phase or a battle.</summary>
        public bool ScanOpen { get; private set; }

        /// <summary>
        /// Where Fuuka's scan can be reopened: deploy and battle (this floor), and every party screen: before the
        /// climb it shows Floor 1, at a stairs breather the NEXT floor (FloorIndex already points at it), so the
        /// party can be picked to counter what's coming.
        /// </summary>
        public bool CanOpenScan
        {
            get { return CanPlaceNow || State == GameState.PartySelect; }
        }

        /// <summary>Opens or closes Fuuka's scan of the current (or, at the breather, the next) floor. The game waits while it's open.</summary>
        public void ToggleScan()
        {
            if (!ScanOpen && !CanOpenScan) return;
            ScanOpen = !ScanOpen;
            if (ScanOpen)
            {
                if (TowerPlacer.Instance != null) TowerPlacer.Instance.Cancel();
                if (SkillSystem.Instance != null) SkillSystem.Instance.Cancel();
            }
            ApplyTimeScale();
        }

        float tutorialHold;

        /// <summary>Slow motion for a moment, so an important tutorial prompt can be read (real seconds).</summary>
        public void TutorialHold(float seconds)
        {
            tutorialHold = Mathf.Max(tutorialHold, seconds);
            ApplyTimeScale();
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            ApplyTimeScale();
        }

        public void CycleSpeed()
        {
            GameSpeed = GameSpeed >= 3 ? 1 : GameSpeed + 1;
            ApplyTimeScale();
        }

        // ------------------------------------------------------------ Flow: floors and waves

        public void BeginGame()
        {
            ResetGame();
            if (playIntro)
            {
                IntroPage = 0;
                SetState(GameState.Intro); // the stairs seal, and Fuuka explains (then the party screen)
            }
        }

        // ---- story intro (STORY.md §2: before the party screen)

        public int IntroPage { get; private set; }
        public int IntroPages { get { return FuukaLines.Intro.Length; } }

        public void NextIntroPage()
        {
            if (State != GameState.Intro) return;
            IntroPage++;
            if (IntroPage >= IntroPages) SkipIntro();
        }

        public void SkipIntro()
        {
            if (State == GameState.Intro) SetState(GameState.PartySelect);
        }

        /// <summary>Planning -> Battle: the floor's waves start, one after another.</summary>
        public void StartBattle()
        {
            if (State != GameState.Planning || CurrentFloor == null || spawner == null) return;
            SetState(GameState.Battle);
            WaveInFloor = 0;
            WaveGapTimer = 0f;
            Banner("THE SHADOWS ARE COMING", DangerRed);
            // The Opulent Hand (#15): a roll per floor; if it hits, it shows up at a random moment of the battle.
            treasureTimer = Random.value < opulentHandChance && TreasureIndex() >= 0 ? Random.Range(6f, 20f) : -1f;
            if (FloorIndex == 0) Fuuka(FuukaLines.FirstBattle);
            BeginWave();
        }

        void BeginWave()
        {
            WaveGapTimer = 0f;
            var floor = CurrentFloor;
            if (floor == null || WaveInFloor >= floor.waves.Count)
            {
                FloorCleared(); // a floor with no (more) waves breaks its seal right away
                return;
            }
            spawner.Begin(floor.waves[WaveInFloor], Enemies);
            // Fuuka calls out a floor boss (the Arcane Turrets, the Sleeping Table) as its wave starts.
            foreach (var g in floor.waves[WaveInFloor].groups)
                if (g.enemyIndex >= 0 && g.enemyIndex < Enemies.Count && Enemies[g.enemyIndex].rank == ShadowRank.FloorBoss)
                {
                    Fuuka(FuukaLines.FloorBoss(Enemies[g.enemyIndex], g.count), true);
                    break;
                }
            if (floor.waves.Count > 1 && WaveInFloor > 0)
                Banner($"WAVE {WaveInFloor + 1} / {floor.waves.Count}", DangerRed);
        }

        void WaveCleared()
        {
            var floor = CurrentFloor;
            WaveInFloor++;
            if (WaveInFloor < floor.waves.Count)
            {
                // More waves on this floor: short pause, then the next one.
                WaveGapTimer = Mathf.Max(0.01f, wavePause);
                Banner($"WAVE CLEARED  -  {floor.waves.Count - WaveInFloor} MORE", SealGold);
                return;
            }
            FloorCleared();
        }

        /// <summary>
        /// Every wave on the floor is cleared: its seal breaks and the stairs up open. Towers don't carry over
        /// (each floor has its own layout), so the field is cleared and the next floor starts empty.
        /// </summary>
        void FloorCleared()
        {
            if (spawner != null) spawner.Stop();
            ClearField();
            FloorIndex++;
            WaveInFloor = 0;
            WaveGapTimer = 0f;
            treasureTimer = -1f;
            if (FloorIndex >= Floors.Count)
            {
                SetState(GameState.Victory);
                Banner("THE LAST SEAL BREAKS", SealGold);
                Fuuka(FuukaLines.Victory, true);
                PlaySfx(victorySound);
                return;
            }
            ApplyFloorLayout();
            // The Fool bond is S.E.E.S. as a whole: Orpheus grows a little with every floor cleared (STORY.md §2).
            RaiseBond(Arcana.Fool);
            // The breather on the stairs: a small SP top-up for the party and Makoto (STORY.md default).
            if (breatherTopUp > 0) GainSPAll(breatherTopUp);
            ScanIsBreather = true;
            SetState(GameState.Scan); // the breather on the stairs, with Fuuka's preview of the next floor
            Banner("SEAL BROKEN", SealGold);
            Fuuka(FuukaLines.SealBroken, true);
        }

        /// <summary>Scan screen -> next step: Planning on arrival at floor 1, the party screen at a breather.</summary>
        public void ContinueFromScan()
        {
            if (State != GameState.Scan) return;
            if (ScanIsBreather)
            {
                BondPick = -1;
                SetState(GameState.Bond); // a moment with a friend on the stairs, then the party screen
            }
            else EnterFloor();
        }

        /// <summary>Starts the floor's deploy phase. The field is empty: every floor is redeployed from scratch.</summary>
        void EnterFloor()
        {
            SetState(GameState.Planning);
            floorStartSP.Clear();
            foreach (var kv in sp) floorStartSP[kv.Key] = kv.Value;
            floorStartKills = Kills;
            floorStartAllOuts = AllOutCount;
            if (SkillSystem.Instance != null) SkillSystem.Instance.ResetCooldowns();
            var floor = CurrentFloor;
            if (floor != null) Fuuka(floor.fuukaArrival, true);
            Fuuka(FuukaLines.Callout(ScanFloor(FloorIndex)));
            if (!AnyoneCanPlace())
            {
                Banner("S.E.E.S. IS OUT OF SP!", DangerRed); // Fuuka's warning; there's no extra game-over rule
                Fuuka(FuukaLines.OutOfSP, true);
            }
            else
                Banner($"{FloorLabel(FloorIndex).ToUpperInvariant()}  -  THE STAIRS SEAL BEHIND YOU", Color.white);
        }

        void ApplyFloorLayout()
        {
            var floor = CurrentFloor;
            if (applyLayout != null) applyLayout(floor != null ? floor.pathPoints : null);
        }

        public void EnemyReachedGoal(Enemy e)
        {
            // Any Shadow that completes its path ends the game, no exceptions (requirement C).
            // The Opulent Hand never gets here: it escapes partway along (EnemyDef.escapeAt).
            if (State != GameState.Battle) return;
            if (spawner != null) spawner.Stop();
            SetState(GameState.GameOver);
            Banner("S.E.E.S. IS OVERRUN", DangerRed);
            Fuuka(FuukaLines.Overrun, true);
            PlaySfx(gameOverSound);
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.8f);
        }

        /// <summary>A boss with abilities entered the field (the Jailer).</summary>
        public void OnBossAppeared(Enemy boss)
        {
            Banner($"{boss.Def.displayName.ToUpperInvariant()}  -  ITS CHAINS HOLD EVERY SEAL", DangerRed);
            Fuuka(FuukaLines.BossAppears, true);
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.5f);
        }

        /// <summary>The treasure Shadow slipped away before reaching the team: nothing happens, Fuuka just says so.</summary>
        public void OnTreasureEscaped(Enemy e)
        {
            if (State != GameState.Battle) return;
            Fuuka(FuukaLines.TreasureEscaped, true);
        }

        public void OnEnemyKilled(Enemy e)
        {
            if (e.Def.rank == ShadowRank.Treasure && opulentHandSP > 0)
            {
                GainSPAll(opulentHandSP);
                Banner($"OPULENT HAND DEFEATED  +{opulentHandSP} SP", SealGold);
                Fuuka(FuukaLines.TreasureCaught, true);
            }
            if (e.Def.IsBoss)
            {
                Banner("THE CHAINS SHATTER", SealGold);
                Fuuka(FuukaLines.BossFalls, true);
            }
            Kills++; // kills give no SP (STORY.md §2)
            PlaySfx(killSound, 0.5f);
        }

        /// <summary>Removes every Shadow, tower and projectile right away (deactivated now, destroyed at frame end).</summary>
        void ClearBoard()
        {
            if (spawner != null) spawner.Stop();
            foreach (var e in new List<Enemy>(Enemy.All)) if (e != null) { e.gameObject.SetActive(false); Destroy(e.gameObject); }
            ClearField();
        }

        /// <summary>Removes every placed tower and projectile in flight (the field starts empty on every floor).</summary>
        void ClearField()
        {
            foreach (var t in new List<Tower>(Tower.All)) if (t != null) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            foreach (var p in new List<Projectile>(Projectile.All)) if (p != null) { p.gameObject.SetActive(false); Destroy(p.gameObject); }
            FrostMine.ClearAll();
            if (TowerPlacer.Instance != null) TowerPlacer.Instance.Cancel();
        }

        /// <summary>
        /// Lost: "Retry floor". Same party, same floor, rewound to the start of its deploy phase (SP and
        /// stats as they were then). The field starts empty, so you redeploy.
        /// </summary>
        public void RetryFloor()
        {
            if (State != GameState.GameOver || CurrentFloor == null) return;
            ClearBoard();
            sp.Clear();
            foreach (var kv in floorStartSP) sp[kv.Key] = kv.Value;
            if (SkillSystem.Instance != null) SkillSystem.Instance.ResetCooldowns();
            Kills = floorStartKills;
            AllOutCount = floorStartAllOuts;
            allOutTimer = 0f;
            WaveInFloor = 0;
            WaveGapTimer = 0f;
            IsPaused = false;
            GameSpeed = 1;
            ScanIsBreather = false;
            SetState(GameState.Scan); // arrival again: the stairs seal, Fuuka scans the floor
            Banner($"RETRY  -  {FloorLabel(FloorIndex).ToUpperInvariant()}", Color.white);
            Fuuka(FuukaLines.Retry, true);
        }

        /// <summary>"Retreat": wipes the board and starts the climb again from floor 1 at the party screen (no scene reload).</summary>
        public void ResetGame()
        {
            ClearBoard();

            bondRanks.Clear();
            ResetSP();
            if (SkillSystem.Instance != null) SkillSystem.Instance.ResetCooldowns();
            FloorIndex = 0;
            WaveInFloor = 0;
            WaveGapTimer = 0f;
            Kills = 0;
            AllOutCount = 0;
            allOutTimer = 0f;
            IsPaused = false;
            GameSpeed = 1;
            ApplyFloorLayout();
            // Like entering Tartarus: pick who goes in. Starting over means choosing the party again.
            party.Clear();
            Towers = new List<TowerDef>();
            MemberTowerCount = 0;
            SetState(GameState.PartySelect);
        }

        // ------------------------------------------------------------ Fuuka's scan (from data)

        public struct ScanEntry
        {
            public EnemyDef def;
            public int count;
        }

        /// <summary>Every Shadow type on a floor, in order of first appearance, with how many come.</summary>
        public List<ScanEntry> ScanFloor(int floor)
        {
            var list = new List<ScanEntry>();
            if (floor < 0 || floor >= Floors.Count) return list;
            foreach (var wave in Floors[floor].waves)
                foreach (var g in wave.groups)
                {
                    if (g.enemyIndex < 0 || g.enemyIndex >= Enemies.Count || g.count <= 0) continue;
                    var def = Enemies[g.enemyIndex];
                    int at = list.FindIndex(x => x.def == def);
                    if (at < 0) list.Add(new ScanEntry { def = def, count = g.count });
                    else list[at] = new ScanEntry { def = def, count = list[at].count + g.count };
                }
            return list;
        }

        static int CountShadows(WaveDef wave)
        {
            int n = 0;
            foreach (var g in wave.groups) n += Mathf.Max(0, g.count);
            return n;
        }

        // ------------------------------------------------------------ Party (STORY.md §2)

        static readonly GameKey[] PartyKeys =
        {
            GameKey.Tower1, GameKey.Tower2, GameKey.Tower3, GameKey.Choice4,
            GameKey.Choice5, GameKey.Choice6, GameKey.Choice7, GameKey.Choice8,
        };

        /// <summary>Members needed besides Makoto (fewer only if the roster is smaller than the party size).</summary>
        public int PartySizeRequired { get { return Mathf.Min(partySize, Members.Count); } }
        public int PartyCount { get { return party.Count; } }
        public bool CanConfirmParty { get { return State == GameState.PartySelect && party.Count == PartySizeRequired; } }
        /// <summary>True before the climb starts; false at a stairs breather.</summary>
        public bool IsFirstPartySelect { get { return FloorIndex == 0; } }

        public bool IsInParty(PartyMember id) { return party.Contains(id); }

        /// <summary>Adds or removes a member (index into Members). Returns false if the party is already full.</summary>
        public bool TogglePartyMember(int memberIndex)
        {
            if (State != GameState.PartySelect || memberIndex < 0 || memberIndex >= Members.Count) return false;
            var id = Members[memberIndex].id;
            if (party.Remove(id)) return true;
            if (party.Count >= PartySizeRequired) return false;
            party.Add(id);
            return true;
        }

        public string MemberName(PartyMember id)
        {
            if (id == PartyMember.Makoto) return "Makoto";
            foreach (var m in Members) if (m.id == id) return m.displayName;
            return id.ToString();
        }

        /// <summary>Locks in the party and rebuilds the tower bar. The field is always empty here (start of the climb or a breather).</summary>
        public void ConfirmParty()
        {
            if (!CanConfirmParty) return;

            var placeable = new List<TowerDef>();
            foreach (var m in Members)                       // roster order, so keys 1-3 are predictable
                if (party.Contains(m.id) && m.persona != null) placeable.Add(m.persona);
            MemberTowerCount = placeable.Count;
            placeable.AddRange(MakotoPersonas);
            Towers = placeable;
            if (TowerPlacer.Instance != null) TowerPlacer.Instance.Cancel();

            if (IsFirstPartySelect)
            {
                // Before the climb: arrive at floor 1. The stairs seal, and Fuuka scans the floor.
                ScanIsBreather = false;
                SetState(GameState.Scan);
                return;
            }
            EnterFloor();
        }

        // ------------------------------------------------------------ Field limit (STORY.md §2)

        public int LimitForFloor(int floor)
        {
            if (fieldLimits == null || fieldLimits.Count == 0) return 6;
            return Mathf.Max(1, fieldLimits[Mathf.Clamp(floor, 0, fieldLimits.Count - 1)]);
        }

        /// <summary>The limit on the floor before this one (equal to FieldLimit on the first floor).</summary>
        public int PreviousFieldLimit { get { return LimitForFloor(FloorIndex - 1); } }

        public bool IsOnField(TowerDef def)
        {
            foreach (var t in Tower.All) if (t != null && t.Def == def) return true;
            return false;
        }

        /// <summary>Why this Persona can't be placed right now (rules only, not the spot), or null if it can.</summary>
        public string PlacementBlockReason(TowerDef def)
        {
            if (def == null) return "Nothing selected";
            if (IsOnField(def))
                return def.user == PartyMember.Makoto
                    ? $"{def.displayName} is already on the field (each Persona only once)"
                    : $"{MemberName(def.user)}'s {def.displayName} is already on the field (one tower per member)";
            if (FieldFull) return $"Field limit reached ({TowerCount}/{FieldLimit}). Press X on a tower to dismiss it.";
            if (!CanAfford(def.user, def.placementCost))
                return $"{MemberName(def.user)} needs {def.placementCost} SP (has {SP(def.user)})";
            return null;
        }

        /// <summary>Takes a tower off the field right away (deactivated now, destroyed at the end of the frame).</summary>
        void RemoveTower(Tower t)
        {
            if (t == null) return;
            Flash.Spawn(t.transform.position + Vector3.up, Color.white, 1.2f, 0.3f);
            t.gameObject.SetActive(false); // leaves Tower.All immediately, so counts are right this frame
            Destroy(t.gameObject);
        }

        // ------------------------------------------------------------ Towers

        public bool TryBuildTower(int typeIndex, Vector3 position)
        {
            if (!CanPlaceNow || typeIndex < 0 || typeIndex >= Towers.Count) return false;
            var def = Towers[typeIndex];
            if (PlacementBlockReason(def) != null) return false; // rules: once each, field limit, the owner's SP
            if (!SpendSP(def.user, def.placementCost)) return false;
            Factory.BuildTower(def, typeIndex, position);
            return true;
        }

        /// <summary>Persona Swap: <paramref name="outgoing"/> leaves and <paramref name="incoming"/> is built on the same spot.</summary>
        public bool SwapTower(Tower outgoing, TowerDef incoming)
        {
            int index = Towers.IndexOf(incoming);
            if (outgoing == null || index < 0) return false;
            Vector3 at = outgoing.transform.position;
            RemoveTower(outgoing);
            Factory.BuildTower(incoming, index, at);
            return true;
        }

        /// <summary>X on a tower: it leaves the field, freeing its slot, and refunds part of its placement cost.</summary>
        public void DismissTower(Tower t)
        {
            if (t == null || !CanPlaceNow) return;
            int refund = t.Def != null ? Mathf.FloorToInt(t.Def.placementCost * dismissRefund) : 0;
            if (refund > 0)
            {
                GainSP(t.Def.user, refund);
                if (HUD.Instance != null) HUD.Instance.Float(t.transform.position + Vector3.up * 2.5f, $"+{refund} SP", SpBlue, 22, 1f);
            }
            RemoveTower(t);
        }

        // ------------------------------------------------------------ SP (STORY.md §2): individual pools

        public static readonly Color SpBlue = new Color(0.45f, 0.7f, 1f);
        readonly Dictionary<PartyMember, float> sp = new Dictionary<PartyMember, float>();

        /// <summary>Everyone's SP back to their starting values (a new climb). Benched members keep their pool between floors.</summary>
        void ResetSP()
        {
            sp.Clear();
            sp[PartyMember.Makoto] = Mathf.Min(makotoStartSP, makotoMaxSP);
            foreach (var m in Members) sp[m.id] = Mathf.Min(m.startSP, m.maxSP);
        }

        public int SP(PartyMember who)
        {
            return sp.TryGetValue(who, out float v) ? Mathf.FloorToInt(v) : 0;
        }

        public int MaxSP(PartyMember who)
        {
            if (who == PartyMember.Makoto) return makotoMaxSP;
            var m = Member(who);
            return m != null ? m.maxSP : 0;
        }

        public MemberDef Member(PartyMember who)
        {
            foreach (var m in Members) if (m.id == who) return m;
            return null;
        }

        public bool CanAfford(PartyMember who, int cost)
        {
            return cost <= 0 || SP(who) >= cost;
        }

        public bool SpendSP(PartyMember who, int cost)
        {
            if (cost <= 0) return true;
            if (!CanAfford(who, cost)) return false;
            sp[who] = sp[who] - cost;
            return true;
        }

        /// <summary>Adds SP to one pool, up to its maximum.</summary>
        public void GainSP(PartyMember who, float amount)
        {
            if (amount <= 0f || who == PartyMember.None) return;
            sp.TryGetValue(who, out float v);
            sp[who] = Mathf.Min(MaxSP(who), v + amount);
        }

        /// <summary>SP to every party member and Makoto (Thoth, the breather top-up, the Opulent Hand).</summary>
        public void GainSPAll(float amount)
        {
            GainSP(PartyMember.Makoto, amount);
            foreach (var id in party) GainSP(id, amount);
        }

        /// <summary>A weakness hit gives the attacker's owner a little SP.</summary>
        public void OnWeaknessHit(PartyMember attacker, Vector3 at)
        {
            if (attacker == PartyMember.None || spPerWeakness <= 0f) return;
            int before = SP(attacker);
            GainSP(attacker, spPerWeakness);
            if (SP(attacker) > before && HUD.Instance != null)
                HUD.Instance.Float(at + Vector3.up * 1.8f, $"+{spPerWeakness:0} SP", SpBlue, 16, 0.7f);
        }

        /// <summary>True if any party member (or Makoto) can afford to place at least one of their Personas.</summary>
        public bool AnyoneCanPlace()
        {
            foreach (var d in Towers) if (CanAfford(d.user, d.placementCost)) return true;
            return false;
        }

        /// <summary>The party members in tower-bar order (keys 1-3, skills Q/E/T).</summary>
        public List<PartyMember> PartyInOrder()
        {
            var list = new List<PartyMember>();
            for (int i = 0; i < MemberTowerCount && i < Towers.Count; i++) list.Add(Towers[i].user);
            return list;
        }

        public Tower TowerOf(TowerDef def)
        {
            foreach (var t in Tower.All) if (t != null && t.Def == def) return t;
            return null;
        }

        // ------------------------------------------------------------ Bonds (STORY.md §2)
        // Talking with a party member at the breather raises the bond of their Persona's Arcana, which boosts their
        // Persona AND Makoto's Personas of the same Arcana (matched by TowerDef.arcana, so Shinjiro's Hierophant
        // boosts Castor, Thoth and Shiisaa). Fuuka is the Priestess (Sarasvati). Orpheus (Fool) grows every floor.
        // Bonds never add tower slots: nothing raises the field limit.

        readonly Dictionary<Arcana, int> bondRanks = new Dictionary<Arcana, int>();

        public struct BondOption
        {
            public string name;
            public Arcana arcana;
            public PartyMember member; // None = Fuuka
        }

        /// <summary>The breather pick currently showing its line (-1 = still choosing).</summary>
        public int BondPick { get; private set; } = -1;

        public int BondRank(Arcana a)
        {
            return bondRanks.TryGetValue(a, out int r) ? r : 0;
        }

        void RaiseBond(Arcana a)
        {
            if (a == Arcana.None) return;
            bondRanks[a] = Mathf.Min(Mathf.Max(1, maxBondRank), BondRank(a) + 1);
        }

        /// <summary>Who you can talk to at the breather: the current party (keys 1-3), then Fuuka (key 4).</summary>
        public List<BondOption> BondOptions()
        {
            var list = new List<BondOption>();
            foreach (var m in Members)
                if (party.Contains(m.id) && m.persona != null)
                    list.Add(new BondOption { name = m.displayName, arcana = m.persona.arcana, member = m.id });
            list.Add(new BondOption { name = "Fuuka", arcana = Arcana.Priestess, member = PartyMember.None });
            return list;
        }

        /// <summary>Every Persona a bond of this Arcana boosts (the member's own and Makoto's).</summary>
        public List<TowerDef> BoostedBy(Arcana a)
        {
            var list = new List<TowerDef>();
            foreach (var m in Members) if (m.persona != null && m.persona.arcana == a) list.Add(m.persona);
            foreach (var p in MakotoPersonas) if (p.arcana == a) list.Add(p);
            return list;
        }

        public void ChooseBond(int index)
        {
            var options = BondOptions();
            if (State != GameState.Bond || BondPick >= 0 || index < 0 || index >= options.Count) return;
            BondPick = index;
            RaiseBond(options[index].arcana);
        }

        public void ContinueFromBond()
        {
            if (State != GameState.Bond || BondPick < 0) return;
            SetState(GameState.PartySelect);
        }

        public float EffectiveDamage(TowerDef d) { return d.damage * (1f + bondDamageBonus * BondRank(d.arcana)); }
        public float EffectiveFireRate(TowerDef d) { return d.fireRate * (1f + bondFireRateBonus * BondRank(d.arcana)); }

        // ------------------------------------------------------------ Thoth (SP battery)

        /// <summary>
        /// Thoth regenerates SP for every party member, Makoto included (STORY.md default), while he's on the
        /// field during a battle.
        /// </summary>
        void RegenerateSP(float dt)
        {
            foreach (var t in Tower.All)
                if (t != null && t.Def != null && t.Def.role == TowerRole.SpBattery && !t.IsChained)
                    GainSPAll(t.Def.roleStats.spPerSecond * dt);
        }

        // ------------------------------------------------------------ Opulent Hand (#15)

        float treasureTimer = -1f;

        /// <summary>The first treasure-rank Shadow in the Enemies list (the Opulent Hand), or -1.</summary>
        int TreasureIndex()
        {
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].rank == ShadowRank.Treasure) return i;
            return -1;
        }

        void UpdateTreasure(float dt)
        {
            if (treasureTimer < 0f) return;
            treasureTimer -= dt;
            if (treasureTimer > 0f) return;
            treasureTimer = -1f;
            int index = TreasureIndex();
            // Only while the floor's waves are still coming, so it can't hold up a cleared floor on its own.
            if (index < 0 || (spawner != null && spawner.Done && Enemy.AliveCount == 0)) return;
            Factory.SpawnEnemy(Enemies[index], index);
            Banner("A TREASURE SHADOW!", SealGold);
            Fuuka(FuukaLines.TreasureAppears, true);
        }

        // ------------------------------------------------------------ All-Out Attack

        void CheckAllOutAttack()
        {
            allOutTimer -= Time.deltaTime;
            if (allOutTimer > 0f) return;

            int alive = 0, down = 0;
            foreach (var e in Enemy.All)
            {
                if (!e.IsAlive) continue;
                alive++;
                if (e.IsKnockedDown) down++;
            }
            if (alive < 2 || down != alive) return;

            allOutTimer = allOutCooldown;
            AllOutCount++;
            Banner("ALL-OUT ATTACK!", DangerRed);
            PlaySfx(allOutSound);
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.5f);

            foreach (var e in new List<Enemy>(Enemy.All))
            {
                if (e == null || !e.IsAlive) continue;
                Flash.Spawn(e.AimPoint, Color.white, 1.4f, 0.4f);
                e.TakeDamage(e.Def.maxHP * allOutDamageFraction, Element.Almighty, Vector3.up, null);
            }
        }

        // ------------------------------------------------------------ Helpers

        public void Banner(string text, Color color)
        {
            if (HUD.Instance != null) HUD.Instance.Banner(text, color);
        }

        public void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (clip != null && sfx != null) sfx.PlayOneShot(clip, volume);
        }
    }
}
