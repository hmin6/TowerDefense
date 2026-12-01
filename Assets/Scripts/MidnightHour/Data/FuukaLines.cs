using System.Collections.Generic;

namespace MidnightHour
{
    /// <summary>
    /// Fuuka's lines as the navigator (STORY.md §1-2). Each floor's arrival line lives on its FloorDef; these are
    /// the lines for the story beats every floor shares. Original writing in her voice: gentle, focused, encouraging.
    /// </summary>
    public static class FuukaLines
    {
        /// <summary>The story intro before the party screen (STORY.md §1-2): the stairs seal, and Fuuka explains.</summary>
        public static readonly string[] Intro =
        {
            "Everyone, can you hear me? The stairs behind you just sealed shut... and the ones ahead of you too. We can't go up or down.",
            "There's something powerful higher up in this block. It's locking the floors with... chains? And it's sending its Shadows down at us to wear us out.",
            "Every floor has a seal. If we hold out and clear all the Shadows on a floor, its seal breaks and the stairs open. " +
            "But its hold is pressing on your Personas, too. The closer we get, the fewer of them you'll be able to summon at once.",
            "So we fight our way up, floor by floor, and find the Shadow behind all this. Choose who climbs with Makoto. I'll be right here, navigating.",
        };

        public const string SealBroken = "The seal broke! That was one of its locks giving way... The stairs up are open. Take a breath, everyone.";
        public const string OutOfSP = "S.E.E.S. is out of SP! Nobody can summon right now. Hit Shadows on their weaknesses to get some back.";
        public const string Retry = "Okay, one more time. Same floor, same team. I'll keep scanning for you.";
        public const string Overrun = "They broke through to us! We can try this floor again... or retreat out of Tartarus and climb from the start.";
        public const string Victory = "The last lock is gone... The stairs are free! We made it out, everyone. I'm so proud of you all.";
        public const string BossAppears = "That's it, the one holding the chains! Every seal we broke was one of its locks. It's going to bind your Personas, so keep moving!";
        public const string BossFalls = "Its chains are shattering! The seal on Tartarus is breaking!";
        public const string TreasureAppears = "Wait, that reading... a treasure Shadow! The Opulent Hand! It's fast, and it's running for the exit. Catch it!";
        public const string TreasureEscaped = "It's getting away! ...And it's gone. Oh well, it was only running, not attacking us.";
        public const string TreasureCaught = "You caught it! It was carrying so much... everyone's SP is up!";
        public const string FirstBattle = "Here they come! Watch their eyes: that colour is the weakness I scanned.";

        /// <summary>A floor boss is coming (Arcane Turrets, the Sleeping Table): its name and weaknesses.</summary>
        public static string FloorBoss(EnemyDef def, int count)
        {
            string who = count > 1 ? $"{count} {def.displayName}s" : $"the {def.displayName}";
            string weak = Weaknesses(def);
            string tail = def.blocksAilments ? " Ailments won't work on it, so go for its weaknesses." : "";
            return $"A huge reading... it's {who}! " + (weak.Length > 0 ? $"Hit it with {weak}." : "I can't find a weakness.") + tail;
        }

        /// <summary>Fuuka's weakness callout for a floor, from her scan: "Maya is weak to Elec and Wind; ..."</summary>
        public static string Callout(List<GameManager.ScanEntry> scan)
        {
            var parts = new List<string>();
            foreach (var entry in scan)
            {
                if (parts.Count >= 3) break;
                string weak = Weaknesses(entry.def);
                if (weak.Length > 0) parts.Add($"{entry.def.displayName} is weak to {weak}");
            }
            if (parts.Count == 0) return "I can't find any weaknesses on this floor. Just hit them hard!";
            return "Scan complete. " + string.Join("; ", parts) + ".";
        }

        static string Weaknesses(EnemyDef def)
        {
            var names = new List<string>();
            if (def.weaknesses != null)
                foreach (var e in def.weaknesses)
                    if (ElementInfo.HasAffinity(e)) names.Add(Name(e));
            if (names.Count == 0) return "";
            if (names.Count == 1) return names[0];
            return string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
        }

        static string Name(Element e)
        {
            string s = e.ToString();
            string family = ElementInfo.SpellFamily(e);
            return family.Length > 0 ? $"{s} ({family})" : s;
        }
    }
}
