using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// Floor 1 is a guided tutorial (STORY.md §2): Fuuka explains things the first time they happen. Each prompt
    /// shows once per session, so it doesn't replay after Retry floor. The important ones (the first Shadow, the
    /// first knockdown) hold the game in slow motion for a moment. It can be turned off on the party screen or in
    /// the Inspector (GameBootstrap > Story).
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        public static Tutorial Instance { get; private set; }

        [Tooltip("Play the Floor 1 tutorial prompts.")]
        public bool enabledThisRun = true;
        [Tooltip("Real seconds the game runs in slow motion after an important prompt.")]
        public float holdSeconds = 1.6f;

        readonly HashSet<string> shown = new HashSet<string>();

        void Awake() { Instance = this; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (!enabledThisRun || gm == null || gm.FloorIndex != 0) return;

            if (gm.State == GameState.Planning)
                Once("deploy", $"Let's set up! Press 1-3 for your friends' Personas, or 4 for Makoto's, then left-click the ground beside the corridor. " +
                               $"Only {gm.FieldLimit} Personas fit on the field here.", false);

            if (gm.CanPlaceNow && Tower.All.Count > 0)
                Once("placed", "Summoning costs SP: see the bar on each card. Makoto's Personas share his pool. At 0 SP a friend can't summon " +
                               "or use skills until weakness hits or Thoth bring SP back.", false);

            if (gm.State != GameState.Battle) return;

            Enemy first = null;
            foreach (var e in Enemy.All) if (e != null && e.IsAlive) { first = e; break; }
            if (first != null && !shown.Contains("shadow"))
            {
                string weak = first.Def.PrimaryWeakness != Element.None ? ElementInfo.Label(first.Def.PrimaryWeakness) : "nothing";
                Once("shadow", $"A Shadow! Its glowing eyes show its weakness: {first.Def.displayName}'s mean {weak}. " +
                               "Personas of that element hit it much harder.", true);
            }

            foreach (var e in Enemy.All)
                if (e != null && e.IsKnockedDown)
                {
                    Once("down", "Down! A weakness hit knocks a Shadow over, and that Persona gets ONE MORE shot right away. " +
                                 "Knock them ALL down at once for an All-Out Attack!", true);
                    break;
                }

            var skills = SkillSystem.Instance;
            if (skills != null && !shown.Contains("skill"))
                foreach (var who in gm.PartyInOrder())
                    if (skills.BlockReason(who) == null)
                    {
                        var skill = skills.SkillOf(who);
                        Once("skill", $"{gm.MemberName(who)}'s {skill.displayName} is ready! Click the button under their card (or Q / E / T), " +
                                      $"then click where to use it. It costs {skill.cost} of their SP.", false);
                        break;
                    }
        }

        void Once(string key, string line, bool important)
        {
            if (!shown.Add(key)) return;
            var gm = GameManager.Instance;
            gm.Fuuka(line, important);
            if (important) gm.TutorialHold(holdSeconds);
        }
    }
}
