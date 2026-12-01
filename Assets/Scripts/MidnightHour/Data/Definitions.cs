using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    // Enums below are saved as ints in Main.unity: append new values at the end, never reorder.

    /// <summary>Who summons a Persona tower. Fuuka is the navigator, so she never places a tower.</summary>
    public enum PartyMember { None, Makoto, Yukari, Junpei, Akihiko, Mitsuru, Aigis, Ken, Koromaru, Shinjiro }

    /// <summary>The Major Arcana, in tarot order.</summary>
    public enum Arcana
    {
        None, Fool, Magician, Priestess, Empress, Emperor, Hierophant, Lovers, Chariot, Justice, Hermit,
        Fortune, Strength, HangedMan, Death, Temperance, Devil, Tower, Star, Moon, Sun, Judgement
    }

    /// <summary>Every tower's job (STORY.md §5). No two towers share a role. None = a starter-kit tower.</summary>
    public enum TowerRole
    {
        None,
        // S.E.E.S. members
        Pushback, Artillery, Brawler, Controller, Sniper, Executioner, Debuffer, TankBuster,
        // Makoto's Personas
        Generalist, Trapper, SupportAura, ChainLightning, SpBattery, LastLine, AntiAir, Pulse,
        ResistanceBreaker, Multishot, Interceptor
    }

    /// <summary>Where a Persona comes from. Own = a member's own Persona. Movie / Game = how Makoto has it by September.</summary>
    public enum PersonaSource { Own, Movie, Game }

    /// <summary>How a Shadow moves along the path. Fast = data only (its speed). Flying = hovers above the path.</summary>
    public enum ShadowMovement { Ground, Fast, Flying }

    /// <summary>Normal Shadow, a floor finale (Arcane Turret, Sleeping Table), the final boss, or a treasure Shadow.</summary>
    public enum ShadowRank { Normal, FloorBoss, Boss, Treasure }

    /// <summary>How a skill picks its target: a spot on the ground (area), one Shadow, the caster's own tower, or a tower to swap.</summary>
    public enum SkillTargeting { Area, Shadow, Self, Swap }

    /// <summary>What a skill does (STORY.md §2, §5). Area damage is the generic effect; the rest are the signature skills (#11).</summary>
    // Saved as ints: renaming a value is safe, reordering is not (AkashaArts was HeavyBlow, same value).
    public enum SkillEffect { AreaDamage, Magaru, Agilao, Mazio, Mabufu, OrgiaMode, Hama, Mudo, AkashaArts, PersonaSwap }

    /// <summary>Readable names for the UI.</summary>
    public static class DefInfo
    {
        public static string RoleLabel(TowerRole r)
        {
            switch (r)
            {
                case TowerRole.TankBuster: return "Tank buster";
                case TowerRole.SupportAura: return "Support aura";
                case TowerRole.ChainLightning: return "Chain lightning";
                case TowerRole.SpBattery: return "SP battery";
                case TowerRole.LastLine: return "Last line of defense";
                case TowerRole.AntiAir: return "Anti-air";
                case TowerRole.ResistanceBreaker: return "Resistance breaker";
                case TowerRole.None: return "";
                default: return r.ToString();
            }
        }

        /// <summary>One line describing what this tower's role does, with its numbers (for tooltips).</summary>
        public static string RoleDetail(TowerDef d)
        {
            var r = d.roleStats;
            switch (d.role)
            {
                case TowerRole.Pushback: return $"Pushback {r.pushbackMeters:0.#} m along the path";
                case TowerRole.Artillery: return $"Splash {d.splashRadius:0.#} m" + (r.groundOnly ? ", ground only (misses flyers)" : "");
                case TowerRole.Brawler: return $"Combo +{r.stackBonus * 100f:0}% per hit, up to x{r.maxStacks + 1}";
                case TowerRole.Controller: return $"Slow {Mathf.RoundToInt((1f - d.slowMultiplier) * 100f)}% for {d.slowDuration:0.#}s";
                case TowerRole.Sniper: return $"Pierces {r.pierce} Shadow{(r.pierce == 1 ? "" : "s")}";
                case TowerRole.Executioner: return $"{r.executeChance * 100f:0}% instant kill at or below {r.executeBelow * 100f:0}% HP";
                case TowerRole.Debuffer: return $"Curse: +{(r.curseMultiplier - 1f) * 100f:0}% damage taken for {r.curseDuration:0.#}s";
                case TowerRole.TankBuster: return $"+{r.heavyBonus * 100f:0}% vs Shadows with {r.heavyHP:0}+ max HP";
                case TowerRole.Generalist: return "No special trick: solid at everything";
                case TowerRole.ChainLightning: return $"Jumps to {r.chainJumps} more Shadows within {r.chainRange:0.#} m (x{r.chainFalloff:0.##} each)";
                case TowerRole.Multishot: return $"Fires at up to {r.multishotTargets} Shadows at once";
                case TowerRole.Interceptor: return $"Fastest Shadow first; +{r.fastBonus * 100f:0}% vs fast Shadows";
                case TowerRole.AntiAir: return $"Flyers first; +{r.flyingBonus * 100f:0}% vs flying Shadows";
                case TowerRole.Trapper: return $"Lobs frost mines on the path (up to {r.mineCap}); burst {r.mineBurstRadius:0.#} m, ground only";
                case TowerRole.Pulse: return $"No projectile: hits every Shadow within {d.range:0.#} m every {1f / Mathf.Max(0.01f, d.fireRate):0.#}s";
                case TowerRole.LastLine: return $"Only engages Shadows within {r.lastLineMeters:0} m of the team";
                case TowerRole.SupportAura: return $"Towers within {r.auraRadius:0.#} m fire {r.auraFireRateBonus * 100f:0}% faster";
                case TowerRole.SpBattery: return $"+{r.spPerSecond:0.#} SP/s while on the field in battle";
                case TowerRole.ResistanceBreaker: return $"Shadows within {r.auraRadius:0.#} m lose their resistances";
                default: return "";
            }
        }

        public static string ArcanaLabel(Arcana a)
        {
            return a == Arcana.HangedMan ? "Hanged Man" : a == Arcana.None ? "" : a.ToString();
        }
    }

    /// <summary>All stats for one tower type: a Persona. Edit these in the Inspector on the GameBootstrap object.</summary>
    [System.Serializable]
    public class TowerDef
    {
        [Tooltip("The Persona's name, shown on its card.")]
        public string displayName = "Tower";
        [TextArea(1, 3)] public string description = "";
        public Element element = Element.Elec;

        [Header("Persona")]
        [Tooltip("Who summons this Persona. Each member has exactly one; Makoto can field each of his once.")]
        public PartyMember user = PartyMember.None;
        public Arcana arcana = Arcana.None;
        [Tooltip("The tower's job (STORY.md §5). Behaviours arrive in M2.")]
        public TowerRole role = TowerRole.None;
        public PersonaSource source = PersonaSource.Own;

        [Header("Stats")]
        [Tooltip("SP its owner spends to place it (each member's own SP; Makoto's Personas share his pool).")]
        public int placementCost = 30;
        [Tooltip("Shots per second.")]
        public float fireRate = 1f;

        [Tooltip("Straight shots: speed along the flight line (m/s).\nBallistic shots: HORIZONTAL speed (m/s); gravity handles the vertical.")]
        public float projectileSpeed = 20f;

        public float damage = 10f;
        [Tooltip("Targeting radius measured on the ground (XZ).")]
        public float range = 8f;

        [Tooltip("Height of the tower pillar in meters (the muzzle sits just above it).")]
        public float height = 2f;

        [Tooltip("Ballistic = projectile uses gravity and the tower solves an arc.")]
        public bool ballistic = false;

        [Tooltip("0 = single target. > 0 = explosion radius.")]
        public float splashRadius = 0f;

        [Range(0.1f, 1f)] public float slowMultiplier = 1f;
        public float slowDuration = 0f;

        public float projectileScale = 0.3f;
        public Color color = Color.white;

        [Tooltip("What makes this Persona's role special (STORY.md §5). Only the fields for its role are used.")]
        public RoleStats roleStats = new RoleStats();

        [Header("Optional art")]
        [Tooltip("Optional figure that stands on the tower's pillar and turns to aim (the bundled Quaternius figures fill this\n" +
                 "when it's empty). A child named 'Muzzle' is used as the shot origin if it has one.")]
        public GameObject modelPrefab;
        [Tooltip("Height of the figure in meters (0 = 1.5 m).")]
        public float modelHeight = 0f;
        [Tooltip("Turns the figure (degrees) if the model faces the wrong way.")]
        public float modelYaw = 0f;
        [Tooltip("How strongly the figure is tinted with this Persona's colour (0 = its own colours).")]
        [Range(0f, 1f)] public float modelTint = 0.45f;
        public AudioClip fireSound;
    }

    /// <summary>
    /// Role-specific numbers for a tower (STORY.md §5). Each role reads only its own fields; the rest stay at 0.
    /// All are placeholders to tune in playtesting (#17).
    /// </summary>
    [System.Serializable]
    public class RoleStats
    {
        [Header("Targeting")]
        [Tooltip("Never targets flying Shadows, and its splash misses them (Hermes's ground splash; Jack Frost's mines).")]
        public bool groundOnly = false;

        [Header("Pushback (Io)")]
        [Tooltip("Meters a hit knocks the Shadow back along the path.")]
        public float pushbackMeters = 0f;
        [Tooltip("Physics impulse of the shove (m/s, applied as a velocity change).")]
        public float pushbackImpulse = 0f;

        [Header("Brawler (Polydeuces)")]
        [Tooltip("Extra damage per consecutive shot at the same Shadow (0.15 = +15% per stack).")]
        public float stackBonus = 0f;
        public int maxStacks = 0;

        [Header("Sniper (Palladion)")]
        [Tooltip("How many extra Shadows one bullet passes through (0 = it stops at the first).")]
        public int pierce = 0;

        [Header("Executioner (Nemesis)")]
        [Tooltip("At or below this fraction of max HP, a hit can kill a normal Shadow instantly.")]
        [Range(0f, 1f)] public float executeBelow = 0f;
        [Range(0f, 1f)] public float executeChance = 0f;

        [Header("Debuffer (Cerberus)")]
        [Tooltip("A cursed Shadow takes this much damage from everyone (1.25 = +25%).")]
        public float curseMultiplier = 1f;
        public float curseDuration = 0f;

        [Header("Tank buster (Castor)")]
        [Tooltip("Shadows with at least this max HP count as heavy.")]
        public float heavyHP = 0f;
        [Tooltip("Extra damage against heavy Shadows (1 = double damage).")]
        public float heavyBonus = 0f;

        [Header("Chain lightning (Oberon)")]
        [Tooltip("How many more Shadows each hit jumps to.")]
        public int chainJumps = 0;
        [Tooltip("Furthest a jump can reach from the last Shadow hit (meters).")]
        public float chainRange = 0f;
        [Tooltip("Damage multiplier per jump (0.7 = each jump deals 70% of the one before).")]
        [Range(0f, 1f)] public float chainFalloff = 0.7f;

        [Header("Multishot (Pixie)")]
        [Tooltip("Shadows targeted at once (one shot each).")]
        public int multishotTargets = 0;

        [Header("Interceptor (Valkyrie)")]
        [Tooltip("Extra damage against fast Shadows (1 = double). Valkyrie also targets the fastest Shadow in range first.")]
        public float fastBonus = 0f;

        [Header("Anti-air (Thor)")]
        [Tooltip("Extra damage against flying Shadows (1.5 = 2.5x). Thor also targets flyers first.")]
        public float flyingBonus = 0f;

        [Header("Trapper (Jack Frost)")]
        [Tooltip("Most frost mines this tower can have on the field at once.")]
        public int mineCap = 0;
        [Tooltip("Seconds before an untouched mine melts away (0 = never).")]
        public float mineLife = 0f;
        [Tooltip("A ground Shadow this close to the mine sets it off (meters).")]
        public float mineTriggerRadius = 0.9f;
        [Tooltip("Every ground Shadow this close is caught in the burst (meters).")]
        public float mineBurstRadius = 2f;

        [Header("Last line of defense (Shiisaa)")]
        [Tooltip("Only engages Shadows with at most this many meters of path left before the team.")]
        public float lastLineMeters = 0f;

        [Header("Auras (Sarasvati, Lakshmi)")]
        [Tooltip("Radius of the aura around the tower (meters), shown as a ring on the ground.")]
        public float auraRadius = 0f;
        [Tooltip("Sarasvati: other towers in her aura fire this much faster (0.35 = +35%). Doesn't stack.")]
        public float auraFireRateBonus = 0f;

        [Header("SP battery (Thoth)")]
        [Tooltip("SP regenerated per second while he's on the field during a battle.")]
        public float spPerSecond = 0f;
    }

    /// <summary>A skill a party member triggers: click its button, then click the target (STORY.md §2).</summary>
    [System.Serializable]
    public class SkillDef
    {
        public string displayName = "Skill";
        [TextArea(1, 3)] public string description = "";
        [Tooltip("SP spent from the owner's own pool (STORY.md: 20-50).")]
        public int cost = 30;
        [Tooltip("Seconds of game time before it can be used again (STORY.md: 10-30).")]
        public float cooldown = 15f;
        public SkillTargeting targeting = SkillTargeting.Area;
        public SkillEffect effect = SkillEffect.AreaDamage;
        public Element element = Element.Almighty;
        [Tooltip("Damage dealt to each Shadow hit. (Orgia Mode: seconds of overheat afterwards.)")]
        public float power = 40f;
        [Tooltip("Area radius (meters). For single-target skills, how close to the click a Shadow must be.")]
        public float radius = 3f;
        [Tooltip("Chance of the extra effect (stun, freeze, instant kill).")]
        [Range(0f, 1f)] public float chance = 0f;
        [Tooltip("Seconds the extra effect lasts (stun, freeze, curse, Orgia Mode).")]
        public float duration = 0f;
        [Tooltip("Strength of the extra effect: pushback meters, curse multiplier, fire-rate multiplier...")]
        public float magnitude = 0f;
    }

    /// <summary>A S.E.E.S. member who can join the party. Each places exactly one tower: their own Persona.</summary>
    [System.Serializable]
    public class MemberDef
    {
        public PartyMember id = PartyMember.None;
        public string displayName = "Member";
        [Tooltip("This member's Persona: the one tower they can place. Its element, Arcana and role describe the member.")]
        public TowerDef persona = new TowerDef();

        [Header("SP (their own pool)")]
        [Tooltip("SP at the start of the climb.")]
        public int startSP = 70;
        public int maxSP = 100;
        [Tooltip("Their signature skill. It needs their Persona on the field.")]
        public SkillDef skill = new SkillDef();
    }

    /// <summary>All stats for one enemy (Shadow) type.</summary>
    [System.Serializable]
    public class EnemyDef : ISerializationCallbackReceiver
    {
        public string displayName = "Shadow";
        public float maxHP = 50f;
        [Tooltip("Meters per second along the path.")]
        public float speed = 3f;

        [Header("Affinities")]
        [Tooltip("Damage types that deal extra damage and knock this Shadow down.")]
        public List<Element> weaknesses = new List<Element>();
        [Tooltip("Damage types that deal reduced damage.")]
        public List<Element> resists = new List<Element>();

        [Header("Type")]
        public ShadowMovement movement = ShadowMovement.Ground;
        [Tooltip("Boss = the final boss: can't be knocked down, big health bar.\n" +
                 "FloorBoss = a floor's finale: big health bar, but weaknesses still knock it down.")]
        public ShadowRank rank = ShadowRank.Normal;
        [Tooltip("Immune to ailments (STORY.md: the Sleeping Table): slow, freeze, stun, curse and instant kill. Knockdowns still work.")]
        public bool blocksAilments = false;
        [Tooltip("Treasure Shadows: the fraction of the path at which it escapes (vanishes) instead of reaching the team.\n" +
                 "0 = never. Any Shadow that does reach the team ends the game (requirement C).")]
        [Range(0f, 1f)] public float escapeAt = 0f;

        [Header("Boss abilities (the Jailer, STORY.md §4)")]
        [Tooltip("Seconds between chaining one tower (0 = never).")]
        public float chainEvery = 0f;
        [Tooltip("Seconds a chained tower stays shut down.")]
        public float chainDuration = 0f;
        [Tooltip("Seconds between summons (0 = never).")]
        public float summonEvery = 0f;
        [Tooltip("Index into the Enemies list of the Shadow it summons.")]
        public int summonEnemyIndex = 0;
        public int summonCount = 0;

        [Header("Placeholder look (ignored if modelPrefab is set)")]
        public PrimitiveType shape = PrimitiveType.Sphere;
        public Vector3 scale = Vector3.one;
        public Color color = new Color(0.1f, 0.1f, 0.12f);

        [Header("Optional art")]
        [Tooltip("Optional model (the bundled Quaternius monsters fill this when it's empty). It still gets its weakness-coloured eyes.")]
        public GameObject modelPrefab;
        [Tooltip("Height of the model in meters (0 = the size of the placeholder shape).")]
        public float modelHeight = 0f;
        [Tooltip("Turns the model (degrees) if it faces the wrong way along the path.")]
        public float modelYaw = 0f;
        [Tooltip("Shadow look: how much of this Shadow's colour shows through the near-black body (0 = pitch black).\n" +
                 "Treasure Shadows keep their own colours, tinted by this amount.")]
        [Range(0f, 1f)] public float modelTint = 0.45f;
        public AudioClip deathSound;

        // Starter-kit fields, kept only so old scene data migrates into the lists above.
        [SerializeField, HideInInspector] Element weakness = Element.None;
        [SerializeField, HideInInspector] Element resist = Element.None;
        [SerializeField, HideInInspector] bool isBoss = false;

        public bool IsBoss { get { return rank == ShadowRank.Boss; } }

        public bool IsWeakTo(Element e)
        {
            return ElementInfo.HasAffinity(e) && weaknesses != null && weaknesses.Contains(e);
        }

        public bool Resists(Element e)
        {
            return ElementInfo.HasAffinity(e) && resists != null && resists.Contains(e);
        }

        /// <summary>The first listed weakness (used for the eye colour), or None.</summary>
        public Element PrimaryWeakness
        {
            get
            {
                if (weaknesses != null)
                    foreach (var e in weaknesses) if (ElementInfo.HasAffinity(e)) return e;
                return Element.None;
            }
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            if (weaknesses == null) weaknesses = new List<Element>();
            if (resists == null) resists = new List<Element>();
            if (weakness != Element.None && !weaknesses.Contains(weakness)) weaknesses.Add(weakness);
            if (resist != Element.None && !resists.Contains(resist)) resists.Add(resist);
            if (isBoss) rank = ShadowRank.Boss;
            weakness = Element.None;
            resist = Element.None;
            isBoss = false;
        }
    }

    [System.Serializable]
    public class SpawnGroup
    {
        [Tooltip("Index into the Enemies list.")]
        public int enemyIndex = 0;
        public int count = 5;
        [Tooltip("Seconds between spawns inside this group.")]
        public float interval = 1f;
        [Tooltip("Seconds to wait before this group starts.")]
        public float delayBefore = 0f;
    }

    [System.Serializable]
    public class WaveDef
    {
        [Tooltip("Only used in warnings and logs.")]
        public string title = "Wave";
        public List<SpawnGroup> groups = new List<SpawnGroup>();
    }

    /// <summary>One sealed floor of Tartarus (STORY.md §2-3): its waves and its own Tziah I layout (#25).</summary>
    [System.Serializable]
    public class FloorDef
    {
        [Tooltip("Shown on banners, the status panel and Fuuka's scan.")]
        public string title = "Floor";
        [Tooltip("Its floor number in Tartarus's Tziah I block (114-138F), shown next to the title. 0 = hide.")]
        public int tartarusFloor = 0;
        [Tooltip("What Fuuka says when the team arrives on this floor.")]
        [TextArea(2, 4)] public string fuukaArrival = "";
        [Tooltip("The floor's waves, in order. The seal breaks when the last one is cleared.")]
        public List<WaveDef> waves = new List<WaveDef>();
        [Tooltip("This floor's layout: its path from the spawn to the team's holdout (2+ points on the 40 x 26 m board,\n" +
                 "smoothed into a winding corridor). The gold corridor walls, spawn arch and holdout are built around it.\n" +
                 "Empty = the board's default path (GameBootstrap > Map).")]
        public List<Vector3> pathPoints = new List<Vector3>();
    }
}
