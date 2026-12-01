using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// The bundled CC0 / OFL assets (#20), in Assets/Resources/MidnightHour. At startup <see cref="Fill"/> puts them into
    /// every EMPTY art and audio slot on GameBootstrap (Shadows' and Personas' Model Prefab, sounds, music, font).
    /// Anything assigned in the Inspector wins, and GameBootstrap > Art can switch this off.
    /// Sources and licenses: README "Credits", and the LICENSE files next to the assets.
    /// </summary>
    public static class ArtLibrary
    {
        const string Root = "MidnightHour/";
        const string Shadows = Root + "Models/Shadows/", Personas = Root + "Models/Personas/";
        const string Sfx = Root + "Audio/SFX/", Music = Root + "Audio/Music/";

        // Quaternius "Animated Monster Pack": four models shared by the Tziah Shadows. Each Shadow keeps its own tint,
        // size and weakness-coloured eyes. The Arcane Turret, Sleeping Table, the Jailer and the Opulent Hand keep their
        // built shapes (structures, chains, the gold hand).
        static readonly Dictionary<string, string> ShadowModels = new Dictionary<string, string>
        {
            { "Ill-fated Maya", "Slime" }, { "Blue Sigil", "Slime" }, { "Constancy Relic", "Slime" },
            { "Killer Drive", "Skeleton" }, { "Brave Wheel", "Skeleton" }, { "Champion Knight", "Skeleton" },
            { "Death Twins", "Skeleton" }, { "Magical Magus", "Skeleton" }, { "Hakurou Musha", "Skeleton" },
            { "Writhing Tiara", "Bat" },
            { "Tranquil Idol", "Dragon" }, { "Elegant Mother", "Dragon" },
        };

        // Quaternius "LowPoly RPG Characters": stand-in figures for the Personas (no Persona likeness), tinted with
        // each Persona's colour and standing on its pillar.
        static readonly Dictionary<string, string> PersonaModels = new Dictionary<string, string>
        {
            // members
            { "Io", "Ranger" }, { "Hermes", "Wizard" }, { "Polydeuces", "Monk" }, { "Penthesilea", "Rogue" },
            { "Palladion", "Warrior" }, { "Nemesis", "Cleric" }, { "Cerberus", "Rogue" }, { "Castor", "Warrior" },
            // Makoto
            { "Orpheus", "Cleric" }, { "Jack Frost", "Monk" }, { "Sarasvati", "Cleric" }, { "Oberon", "Wizard" },
            { "Thoth", "Wizard" }, { "Shiisaa", "Monk" }, { "Thor", "Warrior" }, { "Melchizedek", "Cleric" },
            { "Lakshmi", "Rogue" }, { "Pixie", "Ranger" }, { "Valkyrie", "Warrior" },
        };

        // Where each loaded model came from, so its animation clips can be found (Resources.LoadAll on the same path).
        static readonly Dictionary<GameObject, string> modelPaths = new Dictionary<GameObject, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { modelPaths.Clear(); }

        static GameObject Model(string path)
        {
            var go = Resources.Load<GameObject>(path);
            if (go != null) modelPaths[go] = path;
            return go;
        }

        static AudioClip Clip(string name) { return Resources.Load<AudioClip>(name); }

        /// <summary>The animation clips stored in a bundled model (empty for models assigned by hand).</summary>
        public static AnimationClip[] ClipsFor(GameObject prefab)
        {
            if (prefab != null && modelPaths.TryGetValue(prefab, out string path))
                return Resources.LoadAll<AnimationClip>(path);
            return new AnimationClip[0];
        }

        /// <summary>Fills the empty slots on the bootstrap's content and audio with the bundled assets.</summary>
        public static void Fill(GameBootstrap b)
        {
            foreach (var e in b.enemies)
            {
                if (e == null) continue;
                if (e.modelPrefab == null && ShadowModels.TryGetValue(e.displayName, out string m)) e.modelPrefab = Model(Shadows + m);
                if (e.deathSound == null)
                {
                    if (e.rank == ShadowRank.Boss) e.deathSound = Clip(Sfx + "creature_roar_03");
                    else if (e.rank == ShadowRank.Treasure) e.deathSound = Clip(Sfx + "item_coins_02");
                }
            }
            foreach (var mem in b.members) if (mem != null) FillTower(mem.persona);
            foreach (var t in b.makotoPersonas) FillTower(t);

            if (b.deployMusic == null) b.deployMusic = Clip(Music + "Deploy");
            if (b.music == null) b.music = Clip(Music + "Battle");
            if (b.bossMusic == null) b.bossMusic = Clip(Music + "Boss");
            if (b.weakSound == null) b.weakSound = Clip(Sfx + "metal_01");
            if (b.allOutSound == null) b.allOutSound = Clip(Sfx + "spell_fire_05");
            if (b.killSound == null) b.killSound = Clip(Sfx + "creature_die_01");
            if (b.gameOverSound == null) b.gameOverSound = Clip(Sfx + "creature_roar_02");
            if (b.victorySound == null) b.victorySound = Clip(Sfx + "item_gem_04");
            if (b.skillSound == null) b.skillSound = Clip(Sfx + "spell_01");
            if (b.chainSound == null) b.chainSound = Clip(Sfx + "chain_01");
            if (b.displayFont == null) b.displayFont = Resources.Load<Font>(Root + "Fonts/BebasNeue-Regular");
        }

        static void FillTower(TowerDef t)
        {
            if (t == null) return;
            if (t.modelPrefab == null && PersonaModels.TryGetValue(t.displayName, out string m)) t.modelPrefab = Model(Personas + m);
            // Firing sounds by damage type. The very fast towers (over 2 shots/s) stay quiet so the mix doesn't turn to noise.
            if (t.fireSound == null && t.fireRate <= 2f)
            {
                if (ElementInfo.IsPhysical(t.element)) t.fireSound = Clip(Sfx + "swing2");
                else if (t.element == Element.Fire) t.fireSound = Clip(Sfx + "spell_fire_01");
                else t.fireSound = Clip(Sfx + "spell_02");
            }
        }
    }
}
