using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// The default game content. GameBootstrap copies this into its Inspector lists
    /// (right-click the component > Reset to restore these values).
    /// </summary>
    public static class DefaultContent
    {
        // Indices into Enemies(), used by the floors below. Order = STORY.md §3, floor by floor.
        public const int Maya = 0, Sigil = 1, Drive = 2, Wheel = 3, Knight = 4, Turret = 5, Tiara = 6, Idol = 7,
                         Twins = 8, Mother = 9, Relic = 10, Magus = 11, Musha = 12, Table = 13, Jailer = 14,
                         OpulentHand = 15; // the treasure Shadow (#15): never in a wave, it appears by chance

        /// <summary>Field limit per floor (STORY.md §2): the closer to the Jailer, the stricter.</summary>
        public static List<int> FieldLimits()
        {
            return new List<int> { 8, 7, 6, 6, 5, 4 };
        }

        static EnemyDef S(string name, float hp, float speed, Element[] weak, Element[] resist,
                          PrimitiveType shape, Vector3 scale, Color color,
                          ShadowMovement movement = ShadowMovement.Ground, ShadowRank rank = ShadowRank.Normal)
        {
            var e = new EnemyDef
            {
                displayName = name, maxHP = hp, speed = speed,
                movement = movement, rank = rank, shape = shape, scale = scale, color = color,
            };
            e.weaknesses.AddRange(weak);
            e.resists.AddRange(resist);
            return e;
        }

        static readonly Element[] None = new Element[0];
        static Element[] E(params Element[] e) { return e; }

        /// <summary>
        /// The Tziah I Shadows (STORY.md §3). Weaknesses and resistances are from the original Persona 3 table.
        /// HP and speed are PLACEHOLDERS to tune in playtesting (#17), but every type keeps its own HP and its own speed
        /// (requirement A; #16 nudged the shared ones apart). STORY.md only fixes these relations:
        /// Drives and Wheels are fast, Tiaras and Idols fly, Champion Knight is tanky and resists physical,
        /// the Arcane Turret has the highest HP of the regular Shadows, and Hakurou Musha is the strongest
        /// Shadow in Tziah I. Floor 6's boss is the Jailer, an original Shadow (STORY.md §4).
        /// </summary>
        public static List<EnemyDef> Enemies()
        {
            const ShadowMovement Fast = ShadowMovement.Fast, Fly = ShadowMovement.Flying;
            const ShadowRank FloorBoss = ShadowRank.FloorBoss;
            var table = S("Sleeping Table", 1500f, 0.9f, E(Element.Ice, Element.Light, Element.Dark), None,
                          PrimitiveType.Cube, new Vector3(2.2f, 1.1f, 1.6f), new Color(0.3f, 0.22f, 0.08f), rank: FloorBoss);
            table.blocksAilments = true;
            // Floor 6: the Jailer (STORY.md §4). Its chains seal the stairs and suppress the Personas: in the fight it
            // chains one tower at a time and summons Shadows at its feet. It can't be knocked down.
            // Treasure (#15, optional): a rare, fast Shadow with no weaknesses that runs for it, and slips away
            // three quarters of the way along the path (#16), so it never reaches the team.
            var hand = S("Opulent Hand", 150f, 6.4f, None, None,
                         PrimitiveType.Sphere, new Vector3(0.8f, 0.8f, 0.8f), new Color(0.95f, 0.75f, 0.2f), ShadowMovement.Fast, ShadowRank.Treasure);
            hand.escapeAt = 0.75f;
            var jailer = S("The Jailer", 3200f, 1.1f, None, None,
                           PrimitiveType.Capsule, new Vector3(1.5f, 1.7f, 1.5f), new Color(0.09f, 0.08f, 0.07f), rank: ShadowRank.Boss);
            jailer.chainEvery = 8f;
            jailer.chainDuration = 4f;
            jailer.summonEvery = 18f;
            jailer.summonEnemyIndex = Magus;
            jailer.summonCount = 2;
            return new List<EnemyDef>
            {
                // Floor 1: basic Shadows
                S("Ill-fated Maya", 40f, 3.2f, E(Element.Elec, Element.Wind), None,
                  PrimitiveType.Sphere, new Vector3(0.9f, 0.9f, 0.9f), new Color(0.16f, 0.1f, 0.22f)),
                S("Blue Sigil", 55f, 2.8f, E(Element.Dark), None,
                  PrimitiveType.Cylinder, new Vector3(0.9f, 0.7f, 0.9f), new Color(0.08f, 0.12f, 0.3f)),
                // Floor 2: fast Shadows (vehicles)
                S("Killer Drive", 45f, 5.6f, E(Element.Light), None,
                  PrimitiveType.Cube, new Vector3(1.1f, 0.6f, 1.6f), new Color(0.25f, 0.06f, 0.06f), Fast),
                S("Brave Wheel", 70f, 4.8f, E(Element.Ice), None,
                  PrimitiveType.Cylinder, new Vector3(1.3f, 0.45f, 1.3f), new Color(0.22f, 0.16f, 0.05f), Fast),
                // Floor 3: tanky Shadows, ending with three Arcane Turrets
                S("Champion Knight", 230f, 1.8f, E(Element.Wind), E(Element.Slash, Element.Strike, Element.Pierce),
                  PrimitiveType.Capsule, new Vector3(0.95f, 0.95f, 0.95f), new Color(0.14f, 0.14f, 0.18f)),
                S("Arcane Turret", 600f, 1.0f, E(Element.Elec), None,
                  PrimitiveType.Cylinder, new Vector3(1.4f, 1.1f, 1.4f), new Color(0.2f, 0.18f, 0.1f), rank: FloorBoss),
                // Floor 4: flying Shadows
                S("Writhing Tiara", 60f, 3.0f, E(Element.Ice), None,
                  PrimitiveType.Sphere, new Vector3(0.8f, 0.55f, 0.8f), new Color(0.28f, 0.2f, 0.06f), Fly),
                S("Tranquil Idol", 85f, 2.6f, E(Element.Dark), None,
                  PrimitiveType.Capsule, new Vector3(0.6f, 0.6f, 0.6f), new Color(0.12f, 0.2f, 0.18f), Fly),
                // Floor 5: everything at once, ending with the Sleeping Table
                S("Death Twins", 130f, 2.9f, E(Element.Strike), None,
                  PrimitiveType.Capsule, new Vector3(0.8f, 0.8f, 0.8f), new Color(0.2f, 0.04f, 0.1f)),
                S("Elegant Mother", 160f, 2.2f, E(Element.Elec, Element.Dark), None,
                  PrimitiveType.Sphere, new Vector3(1.35f, 1.1f, 1.35f), new Color(0.25f, 0.08f, 0.2f)),
                S("Constancy Relic", 140f, 2.4f, E(Element.Fire), None,
                  PrimitiveType.Cube, new Vector3(1f, 1f, 1f), new Color(0.18f, 0.16f, 0.12f)),
                S("Magical Magus", 120f, 3.1f, E(Element.Fire), None,
                  PrimitiveType.Capsule, new Vector3(0.75f, 0.85f, 0.75f), new Color(0.1f, 0.06f, 0.22f)),
                S("Hakurou Musha", 420f, 2.7f, E(Element.Light, Element.Dark), None,
                  PrimitiveType.Capsule, new Vector3(1.1f, 1.2f, 1.1f), new Color(0.3f, 0.3f, 0.32f)),
                table,
                jailer,
                hand,
            };
        }

        // ------------------------------------------------------------ S.E.E.S. roster (STORY.md §5)
        // Identity (Persona, Arcana, element, role) comes from STORY.md. The stats are PLACEHOLDERS that
        // already differ in fire rate, projectile speed and height; the real numbers come with the
        // role issues (#6-#9) and the balance pass (#17).

        static TowerDef P(string persona, PartyMember user, Arcana arcana, Element element, TowerRole role,
                          PersonaSource source, string description,
                          float fireRate, float projectileSpeed, float damage, float range, float height,
                          float projectileScale, Color color)
        {
            return new TowerDef
            {
                displayName = persona, description = description, element = element,
                user = user, arcana = arcana, role = role, source = source,
                fireRate = fireRate, projectileSpeed = projectileSpeed, damage = damage, range = range, height = height,
                projectileScale = projectileScale, color = color,
            };
        }

        // SP numbers (STORY.md §2): all PLACEHOLDERS to tune in playtesting (#17).
        // Balance pass defaults (#17, from a paper model, not yet playtested): Makoto pays for up to 5 Personas on
        // floor 1 and for (field limit - 3) on later floors, so his pool and his Personas' costs carry the economy.
        public const int MemberStartSP = 70, MemberMaxSP = 100, MakotoStartSP = 150, MakotoMaxSP = 200;

        /// <summary>Placement cost of each Persona (its owner's SP). Placeholders to tune (#17).</summary>
        static readonly Dictionary<string, int> PlacementCosts = new Dictionary<string, int>
        {
            // members
            { "Io", 30 }, { "Hermes", 40 }, { "Polydeuces", 30 }, { "Penthesilea", 35 },
            { "Palladion", 45 }, { "Nemesis", 35 }, { "Cerberus", 30 }, { "Castor", 45 },
            // Makoto (about 26 on average, #17)
            { "Orpheus", 20 }, { "Jack Frost", 25 }, { "Sarasvati", 30 }, { "Oberon", 25 }, { "Thoth", 35 }, { "Shiisaa", 20 },
            { "Thor", 30 }, { "Melchizedek", 30 }, { "Lakshmi", 25 }, { "Pixie", 20 }, { "Valkyrie", 25 },
        };

        static TowerDef Cost(TowerDef t)
        {
            if (PlacementCosts.TryGetValue(t.displayName, out int cost)) t.placementCost = cost;
            return t;
        }

        static MemberDef M(PartyMember id, string name, TowerDef persona)
        {
            return new MemberDef
            {
                id = id, displayName = name, persona = Cost(persona),
                startSP = MemberStartSP, maxSP = MemberMaxSP,
                skill = Skills.For(id, persona.element),
            };
        }

        static TowerDef With(TowerDef t, System.Action<TowerDef, RoleStats> tune)
        {
            tune(t, t.roleStats);
            return t;
        }

        /// <summary>
        /// The 8 S.E.E.S. members who can join Makoto. Each places one tower: their own Persona.
        /// Every member's fire rate, projectile speed and height differ from every other tower's (requirement B).
        /// </summary>
        public static List<MemberDef> Members()
        {
            const PersonaSource Own = PersonaSource.Own;
            return new List<MemberDef>
            {
                M(PartyMember.Yukari, "Yukari", With(P("Io", PartyMember.Yukari, Arcana.Lovers, Element.Wind, TowerRole.Pushback, Own,
                    "Pushback. Wind arrows knock Shadows backward along the path.",
                    1.6f, 24f, 9f, 8f, 2.0f, 0.25f, new Color(0.4f, 1f, 0.55f)),
                    (t, r) => { r.pushbackMeters = 1.6f; r.pushbackImpulse = 5f; })),
                M(PartyMember.Junpei, "Junpei", With(P("Hermes", PartyMember.Junpei, Arcana.Magician, Element.Fire, TowerRole.Artillery, Own,
                    "Artillery. Slow, arcing fireballs that explode on an area. Ground splash: it can't hit flying Shadows.",
                    0.5f, 9f, 36f, 11f, 4.0f, 0.55f, new Color(1f, 0.42f, 0.1f)),
                    (t, r) => { t.ballistic = true; t.splashRadius = 2.2f; r.groundOnly = true; })),
                M(PartyMember.Akihiko, "Akihiko", With(P("Polydeuces", PartyMember.Akihiko, Arcana.Emperor, Element.Elec, TowerRole.Brawler, Own,
                    "Brawler. Rapid, short-range hits that stack damage on one Shadow.",
                    4.0f, 32f, 5f, 5.5f, 1.0f, 0.2f, new Color(1f, 0.88f, 0.2f)),
                    (t, r) => { r.stackBonus = 0.15f; r.maxStacks = 6; })),
                M(PartyMember.Mitsuru, "Mitsuru", With(P("Penthesilea", PartyMember.Mitsuru, Arcana.Empress, Element.Ice, TowerRole.Controller, Own,
                    "Controller. Slows the Shadows she hits.",
                    1.1f, 16f, 12f, 8.5f, 2.4f, 0.35f, new Color(0.4f, 0.85f, 1f)),
                    (t, r) => { t.slowMultiplier = 0.5f; t.slowDuration = 2f; })),
                M(PartyMember.Aigis, "Aigis", With(P("Palladion", PartyMember.Aigis, Arcana.Chariot, Element.Pierce, TowerRole.Sniper, Own,
                    "Sniper. Longest range; bullets pierce through a line of Shadows.",
                    0.8f, 45f, 22f, 16f, 3.4f, 0.2f, new Color(0.6f, 0.75f, 0.9f)),
                    (t, r) => { r.pierce = 2; })),
                M(PartyMember.Ken, "Ken", With(P("Nemesis", PartyMember.Ken, Arcana.Justice, Element.Light, TowerRole.Executioner, Own,
                    "Executioner. Chance to instantly kill weakened Shadows (not floor bosses or the boss).",
                    1.0f, 20f, 14f, 9f, 2.8f, 0.3f, new Color(1f, 0.96f, 0.6f)),
                    (t, r) => { r.executeBelow = 0.3f; r.executeChance = 0.35f; })),
                // STORY.md lists Cerberus as "Mudo / Agi": Dark is his element, and Fire is flavour only (decided 2026-11-18).
                M(PartyMember.Koromaru, "Koromaru", With(P("Cerberus", PartyMember.Koromaru, Arcana.Strength, Element.Dark, TowerRole.Debuffer, Own,
                    "Debuffer. Curses Shadows, so they take more damage from everyone.",
                    1.4f, 18f, 8f, 8f, 1.6f, 0.3f, new Color(0.62f, 0.18f, 0.8f)),
                    (t, r) => { r.curseMultiplier = 1.3f; r.curseDuration = 4f; })),
                M(PartyMember.Shinjiro, "Shinjiro", With(P("Castor", PartyMember.Shinjiro, Arcana.Hierophant, Element.Strike, TowerRole.TankBuster, Own,
                    "Tank buster. Very slow but massive physical hits; double damage to high-HP Shadows.",
                    0.35f, 14f, 60f, 7f, 3.0f, 0.5f, new Color(0.8f, 0.56f, 0.36f)),
                    (t, r) => { r.heavyHP = 200f; r.heavyBonus = 1f; })),
            };
        }

        /// <summary>
        /// Makoto's 11 Personas (the Wild Card). He can field each one once.
        /// Elements are from STORY.md §5 (decided 2026-11-18). Sarasvati is neutral (Element.None).
        /// </summary>
        public static List<TowerDef> MakotoPersonas()
        {
            const PartyMember Mk = PartyMember.Makoto;
            const PersonaSource Movie = PersonaSource.Movie, Game = PersonaSource.Game;
            var list = new List<TowerDef>
            {
                P("Orpheus", Mk, Arcana.Fool, Element.Fire, TowerRole.Generalist, Movie,
                  "Generalist. Balanced at everything; a solid tower to place first.",
                  1.2f, 21f, 12f, 8.5f, 2.2f, 0.3f, new Color(0.85f, 0.3f, 0.35f)),
                With(P("Jack Frost", Mk, Arcana.Magician, Element.Ice, TowerRole.Trapper, Movie,
                  "Trapper. Lobs frost mines onto the path that burst when ground Shadows step on them (flyers pass over).",
                  0.6f, 12f, 18f, 7.5f, 1.3f, 0.4f, new Color(0.7f, 0.92f, 1f)),
                  (t, r) =>
                  {
                      t.ballistic = true;            // the mine is lobbed in an arc, aimed where the Shadow will be
                      t.slowMultiplier = 0.6f;       // the burst chills
                      t.slowDuration = 1.5f;
                      r.groundOnly = true;
                      r.mineCap = 4; r.mineLife = 20f; r.mineTriggerRadius = 0.9f; r.mineBurstRadius = 2f;
                  }),
                With(P("Sarasvati", Mk, Arcana.Priestess, Element.None, TowerRole.SupportAura, Movie,
                  "Support aura. Makes nearby towers fire faster (her aura doesn't stack).",
                  0.9f, 17f, 6f, 7f, 2.6f, 0.25f, new Color(0.55f, 0.95f, 0.85f)),
                  (t, r) => { r.auraRadius = 6f; r.auraFireRateBonus = 0.35f; }),
                With(P("Oberon", Mk, Arcana.Emperor, Element.Elec, TowerRole.ChainLightning, Movie,
                  "Chain lightning. Each hit jumps to several more Shadows.",
                  1.3f, 26f, 9f, 8f, 2.1f, 0.25f, new Color(1f, 0.8f, 0.35f)),
                  (t, r) => { r.chainJumps = 3; r.chainRange = 4.5f; r.chainFalloff = 0.7f; }),
                With(P("Thoth", Mk, Arcana.Hierophant, Element.Fire, TowerRole.SpBattery, Movie,
                  "SP battery. While he's on the field in battle, he regenerates SP for every party member.",
                  0.7f, 13f, 8f, 7.5f, 3.6f, 0.3f, new Color(0.45f, 0.6f, 1f)),
                  (t, r) => { r.spPerSecond = 0.5f; }), // to EVERY pool, so 2/s filled everyone within one floor (#17)
                With(P("Shiisaa", Mk, Arcana.Hierophant, Element.Strike, TowerRole.LastLine, Movie,
                  "Last line of defense. Short range, but very heavy damage to any Shadow close to the team. Place her near the holdout.",
                  2.2f, 22f, 30f, 4.5f, 1.1f, 0.35f, new Color(0.95f, 0.55f, 0.25f)),
                  (t, r) => { r.lastLineMeters = 14f; }),
                With(P("Thor", Mk, Arcana.Chariot, Element.Elec, TowerRole.AntiAir, Movie,
                  "Anti-air. Heavy damage to flying Shadows, which he targets first.",
                  0.75f, 34f, 24f, 10f, 3.8f, 0.4f, new Color(0.75f, 0.8f, 1f)),
                  (t, r) => { r.flyingBonus = 1.5f; }),
                P("Melchizedek", Mk, Arcana.Justice, Element.Light, TowerRole.Pulse, Movie,
                  "Pulse. Damages every Shadow around him every few seconds, with no projectile (so no projectile speed).",
                  0.4f, 11f, 16f, 6f, 3.2f, 0.45f, new Color(1f, 0.9f, 0.75f)),
                With(P("Lakshmi", Mk, Arcana.Empress, Element.Ice, TowerRole.ResistanceBreaker, Game,
                  "Resistance breaker. Shadows in her aura lose their resistances, so resisted elements do normal damage.",
                  0.85f, 15f, 9f, 7f, 2.9f, 0.3f, new Color(1f, 0.6f, 0.8f)),
                  (t, r) => { r.auraRadius = 6f; }),
                With(P("Pixie", Mk, Arcana.Lovers, Element.Elec, TowerRole.Multishot, Game,
                  "Multishot. Fires small shots at up to 3 Shadows at once.",
                  2.6f, 28f, 4f, 7.5f, 1.4f, 0.18f, new Color(1f, 0.75f, 0.95f)),
                  (t, r) => { r.multishotTargets = 3; }),
                With(P("Valkyrie", Mk, Arcana.Strength, Element.Slash, TowerRole.Interceptor, Game,
                  "Interceptor. Targets the fastest Shadow in range first and hits fast Shadows harder.",
                  1.8f, 38f, 11f, 9f, 1.8f, 0.25f, new Color(0.9f, 0.3f, 0.3f)),
                  (t, r) => { r.fastBonus = 1f; }),
            };
            foreach (var t in list) Cost(t);
            return list;
        }

        static SkillDef K(string name, string description, int cost, float cooldown, SkillTargeting targeting, SkillEffect effect,
                          Element element, float power, float radius, float chance = 0f, float duration = 0f, float magnitude = 0f)
        {
            return new SkillDef
            {
                displayName = name, description = description, cost = cost, cooldown = cooldown, targeting = targeting,
                effect = effect, element = element, power = power, radius = radius, chance = chance, duration = duration,
                magnitude = magnitude,
            };
        }

        /// <summary>
        /// Each member's signature skill (STORY.md §5). Costs 30-45 SP and cooldowns 15-30 s, inside STORY.md's
        /// 20-50 / 10-30 ranges; all numbers are placeholders to tune (#17).
        /// Koromaru's Mudo and Shinjiro's Akasha Arts were confirmed by the student on 2026-11-30.
        /// </summary>
        static class Skills
        {
            const SkillTargeting Area = SkillTargeting.Area;

            public static SkillDef For(PartyMember id, Element element)
            {
                switch (id)
                {
                    case PartyMember.Yukari:
                        return K("Magaru", "Wind on an area that blows every Shadow back along the path.",
                                 30, 15f, Area, SkillEffect.Magaru, Element.Wind, 35f, 3.5f, magnitude: 3f);
                    case PartyMember.Junpei:
                        return K("Agilao", "One huge fire hit on a single Shadow (click a Shadow).",
                                 35, 18f, SkillTargeting.Shadow, SkillEffect.Agilao, Element.Fire, 160f, 2f);
                    case PartyMember.Akihiko:
                        return K("Mazio", "Electric damage on an area, with a 50% chance to stun each Shadow for 2 s.",
                                 35, 18f, Area, SkillEffect.Mazio, Element.Elec, 40f, 3.5f, chance: 0.5f, duration: 2f);
                    case PartyMember.Mitsuru:
                        return K("Mabufu", "Ice damage on an area, with a 50% chance to freeze each Shadow for 2.5 s.",
                                 35, 20f, Area, SkillEffect.Mabufu, Element.Ice, 40f, 3.5f, chance: 0.5f, duration: 2.5f);
                    case PartyMember.Aigis:
                        // Orgia Mode has no damage of its own: power = overheat seconds, magnitude = fire-rate multiplier.
                        return K("Orgia Mode", "Palladion fires 3x faster for 6 s, then overheats for 3 s. Fires at once (no target).",
                                 40, 30f, SkillTargeting.Self, SkillEffect.OrgiaMode, Element.Pierce, 3f, 0f, duration: 6f, magnitude: 3f);
                    case PartyMember.Ken:
                        return K("Hama", "Light on an area, with a 35% chance to instantly kill each normal Shadow.",
                                 40, 25f, Area, SkillEffect.Hama, Element.Light, 30f, 3.5f, chance: 0.35f);
                    case PartyMember.Koromaru:
                        return K("Mudo", "Curses every Shadow in an area: +50% damage taken from everyone for 6 s.",
                                 30, 20f, Area, SkillEffect.Mudo, Element.Dark, 20f, 4f, duration: 6f, magnitude: 1.5f);
                    case PartyMember.Shinjiro:
                        return K("Akasha Arts", "A crushing Strike slam on a small area: double damage to heavy Shadows, and it throws them.",
                                 45, 25f, Area, SkillEffect.AkashaArts, Element.Strike, 120f, 2.5f, magnitude: 1f);
                    default:
                        return K("Burst", "Damages every Shadow in an area.", 30, 15f, Area, SkillEffect.AreaDamage, element, 40f, 3f);
                }
            }

            /// <summary>Makoto's one skill: swap a placed Persona for another (the Wild Card).</summary>
            public static SkillDef PersonaSwap()
            {
                return new SkillDef
                {
                    displayName = "Persona Swap",
                    description = "Swap one of Makoto's placed Personas for another in the same spot. Costs the incoming Persona's placement cost.",
                    cost = 0, cooldown = 20f, targeting = SkillTargeting.Swap, effect = SkillEffect.PersonaSwap,
                };
            }
        }

        public static SkillDef PersonaSwap() { return Skills.PersonaSwap(); }

        static SpawnGroup G(int enemy, int count, float interval, float delay = 0f)
        {
            return new SpawnGroup { enemyIndex = enemy, count = count, interval = interval, delayBefore = delay };
        }

        static WaveDef W(params SpawnGroup[] groups)
        {
            var w = new WaveDef { title = "Wave" };
            w.groups.AddRange(groups);
            return w;
        }

        // Tartarus floor numbers (Tziah I is 114-138F): floor 3 is the 122F Arcane Turrets, floor 5 the 135F Sleeping
        // Table, and the Jailer's lair sits just below the 139F barrier. The others are spaced in between.
        static readonly int[] TartarusFloors = { 116, 119, 122, 128, 135, 138 };

        // Fuuka's arrival line for each floor (original writing).
        static readonly string[] Arrivals =
        {
            "The stairs just sealed behind us... and ahead too. Something higher up is locking these floors. Hold here and break this floor's seal. I'll guide you.",
            "Fast readings on this floor: vehicle-type Shadows. They'll reach you quickly, so save your skills for when they bunch up.",
            "These Shadows are heavily armoured. And at the very end... three huge readings. Arcane Turrets!",
            "They're flying on this floor! Ground traps and ground splash won't reach them. Thor, or anything that shoots straight, will.",
            "Everything at once... and something massive waiting at the end. The Sleeping Table. Stay calm, we've seen all of these before.",
            "This is it. The source of the seals is right ahead... I can feel its chains on every Persona. Please, everyone, be careful.",
        };

        static FloorDef F(int number, Vector3[] path, params WaveDef[] waves)
        {
            var f = new FloorDef { title = $"Floor {number}" };
            if (number >= 1 && number <= TartarusFloors.Length)
            {
                f.tartarusFloor = TartarusFloors[number - 1];
                f.fuukaArrival = Arrivals[number - 1];
            }
            f.pathPoints.AddRange(path);
            f.waves.AddRange(waves);
            for (int i = 0; i < f.waves.Count; i++) f.waves[i].title = $"Floor {number} - wave {i + 1}";
            return f;
        }

        static Vector3[] Path(params float[] xz)
        {
            var p = new Vector3[xz.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector3(xz[i * 2], 0f, xz[i * 2 + 1]);
            return p;
        }

        // Tziah I layouts (#25), one per floor, on the 40 x 26 m board. Each is a winding corridor from the
        // spawn to the team's holdout, and they get longer and more twisted as the team climbs.
        // Parallel corridors stay at least 6 m apart, so there's room to place towers between them.
        static readonly Vector3[] Layout1 = Path(-18, 8, -8, 8, -8, -6, 8, -6, 8, 6, 18, 6);                         // an S: the tutorial floor
        static readonly Vector3[] Layout2 = Path(-18, 10, 10, 10, 10, 1, -10, 1, -10, -8, 18, -8);                   // long straights for fast Shadows
        static readonly Vector3[] Layout3 = Path(-18, -10, 14, -10, 14, 9, -13, 9, -13, -3, 6, -3, 6, 3);            // a spiral ending mid-floor
        static readonly Vector3[] Layout4 = Path(-18, -9, -12, -9, -12, 9, -4, 9, -4, -9, 4, -9, 4, 9, 12, 9, 12, -6, 18, -6); // zigzag halls
        static readonly Vector3[] Layout5 = Path(-18, 10, 14, 10, 14, 3.5f, -14, 3.5f, -14, -3, 14, -3, 14, -10, -18, -10);      // a long snake
        static readonly Vector3[] Layout6 = Path(-18, -10, 14, -10, 14, 10, -14, 10, -14, -4, 7, -4, 7, 4, -6, 4);   // the Jailer's lair: a spiral inward

        /// <summary>
        /// Six sealed floors with the Tziah I lineup (STORY.md §3), each on its own layout. Each floor introduces
        /// one new thing. Wave sizes and spacing are PLACEHOLDERS to tune in playtesting (#17).
        /// </summary>
        public static List<FloorDef> Floors()
        {
            return new List<FloorDef>
            {
                // 1: basic Shadows (teaches placement and weaknesses)
                F(1, Layout1, W(G(Maya, 6, 1.1f)),
                     W(G(Sigil, 4, 1.5f), G(Maya, 6, 0.9f, 1.5f))),
                // 2: fast Shadows (teaches skills)
                F(2, Layout2, W(G(Drive, 5, 1.2f)),
                     W(G(Wheel, 4, 1.4f), G(Drive, 6, 0.8f, 1.5f))),
                // 3: tanky Shadows, ending with three Arcane Turrets (the 122F boss in the original game)
                F(3, Layout3, W(G(Knight, 3, 2.5f)),
                     W(G(Knight, 4, 2f)),
                     W(G(Turret, 3, 3f))),
                // 4: flying Shadows
                F(4, Layout4, W(G(Tiara, 6, 1f)),
                     W(G(Idol, 4, 1.4f), G(Tiara, 5, 0.8f, 1.5f))),
                // 5: everything at once, plus Hakurou Musha, ending with the Sleeping Table (the 135F sub-boss)
                F(5, Layout5, W(G(Twins, 4, 1.2f), G(Relic, 3, 1.6f, 1f)),
                     W(G(Mother, 3, 1.8f), G(Magus, 4, 1.1f, 1f)),
                     W(G(Musha, 2, 3f), G(Twins, 3, 1f, 1f), G(Magus, 3, 1f, 1f)),
                     W(G(Table, 1, 1f))),
                // 6: boss floor. Mixed Shadows, then the Jailer with an escort (it summons more during the fight)
                F(6, Layout6, W(G(Maya, 6, 0.6f), G(Drive, 4, 0.8f, 1f), G(Tiara, 4, 0.9f, 1f)),
                     W(G(Jailer, 1, 1f), G(Knight, 3, 2f, 2f), G(Idol, 3, 1.2f, 1f))),
            };
        }

        /// <summary>The board's default path (used by a floor without its own). Smoothed with Catmull-Rom curves.</summary>
        public static List<Vector3> PathPoints()
        {
            return new List<Vector3>
            {
                new Vector3(-18f, 0f, 9f),
                new Vector3(-9f, 0f, 9f),
                new Vector3(-9f, 0f, -7f),
                new Vector3(0f, 0f, -7f),
                new Vector3(0f, 0f, 7f),
                new Vector3(9f, 0f, 7f),
                new Vector3(9f, 0f, -9f),
                new Vector3(18f, 0f, -9f),
            };
        }
    }
}
