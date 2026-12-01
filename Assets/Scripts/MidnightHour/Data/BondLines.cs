namespace MidnightHour
{
    /// <summary>
    /// What each friend says when Makoto spends the stairs breather with them (STORY.md §2, bonds).
    /// Original writing; one short line each, so the breather stays short.
    /// </summary>
    public static class BondLines
    {
        public static string For(PartyMember who)
        {
            switch (who)
            {
                case PartyMember.Yukari: return "Yukari: \"Hey... thanks for checking on me. I'm fine. Let's just get everyone out of here, okay?\"";
                case PartyMember.Junpei: return "Junpei: \"Dude, did you see that last fireball? Okay, okay, I'll stop showing off. Maybe.\"";
                case PartyMember.Akihiko: return "Akihiko: \"These floors are a good test. Stronger Shadows, tighter limits... I'm not falling behind.\"";
                case PartyMember.Mitsuru: return "Mitsuru: \"Your judgment has been sound. Keep the formation tight, and we'll break the next seal too.\"";
                case PartyMember.Aigis: return "Aigis: \"All systems nominal. I will continue to protect you, Makoto-san. That is my priority.\"";
                case PartyMember.Ken: return "Ken: \"I'm keeping up, right? ...Thanks. I'll make sure I pull my weight on the next floor.\"";
                case PartyMember.Koromaru: return "Koromaru: \"Woof!\" (He seems happy you stopped to pat him. His tail won't stop wagging.)";
                case PartyMember.Shinjiro: return "Shinjiro: \"...Don't push yourself. Eat something on the stairs if you can. We've got a long way up.\"";
                default: return "";
            }
        }

        public const string Fuuka = "Fuuka: \"Oh, you came to see me? I'm okay... I can feel every one of you up here. Let's keep going together.\"";

        public const string FoolGrows = "S.E.E.S. grew closer on that floor: Orpheus (Fool) grows stronger.";
    }
}
