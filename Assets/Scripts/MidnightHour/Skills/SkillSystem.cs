using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// Skills (STORY.md §2): each deployed party member has a signature skill, and Makoto has Persona Swap.
    /// Click a skill's button (or press Q / E / T, G for Makoto), then click the target. A skill spends its
    /// owner's own SP and then cools down in game time, so pause and game speed apply. Right-click or Esc cancels.
    /// </summary>
    public class SkillSystem : MonoBehaviour
    {
        public static SkillSystem Instance { get; private set; }

        /// <summary>The member whose skill is waiting for a target (None = not targeting).</summary>
        public PartyMember Pending { get; private set; } = PartyMember.None;
        public bool IsTargeting { get { return Pending != PartyMember.None; } }
        /// <summary>Persona Swap, step 2: the placed Persona being swapped out (null while picking it).</summary>
        public Tower SwapOut { get; private set; }
        /// <summary>A Shadow-targeted skill: the Shadow under the cursor (null if none).</summary>
        public Enemy HoveredShadow { get; private set; }

        readonly Dictionary<PartyMember, float> cooldowns = new Dictionary<PartyMember, float>();
        LineRenderer preview;
        int beganFrame = -1;

        static readonly GameKey[] SkillKeys = { GameKey.Skill1, GameKey.Skill2, GameKey.Skill3 };

        void Awake()
        {
            Instance = this;
            preview = VisualFactory.Line(transform, Color.white, 0.09f, "Skill Preview");
            preview.enabled = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------ Queries (used by the HUD)

        public SkillDef SkillOf(PartyMember who)
        {
            var gm = GameManager.Instance;
            if (gm == null) return null;
            if (who == PartyMember.Makoto) return gm.personaSwap;
            var m = gm.Member(who);
            return m != null ? m.skill : null;
        }

        public float CooldownLeft(PartyMember who)
        {
            return cooldowns.TryGetValue(who, out float t) ? Mathf.Max(0f, t) : 0f;
        }

        public void ResetCooldowns()
        {
            cooldowns.Clear();
            Cancel();
        }

        /// <summary>The member's own tower on the field (null if it isn't placed).</summary>
        public Tower CasterTower(PartyMember who)
        {
            foreach (var t in Tower.All)
                if (t != null && t.Def != null && t.Def.user == who) return t;
            return null;
        }

        /// <summary>Why this member's skill can't be used right now, or null if it can.</summary>
        public string BlockReason(PartyMember who)
        {
            var gm = GameManager.Instance;
            var skill = SkillOf(who);
            if (gm == null || skill == null) return "No skill";
            if (gm.State != GameState.Battle) return "Skills work in battle";
            if (CasterTower(who) == null)
                return who == PartyMember.Makoto ? "Place one of Makoto's Personas first" : $"{gm.MemberName(who)}'s Persona isn't on the field";
            float cd = CooldownLeft(who);
            if (cd > 0f) return $"Ready in {Mathf.CeilToInt(cd)}s";
            if (!gm.CanAfford(who, skill.cost)) return $"{gm.MemberName(who)} needs {skill.cost} SP (has {gm.SP(who)})";
            return null;
        }

        // ------------------------------------------------------------ Targeting

        /// <summary>Starts (or, if it's already pending, cancels) this member's skill.</summary>
        public void Toggle(PartyMember who)
        {
            if (Pending == who) { Cancel(); return; }
            Begin(who);
        }

        public void Begin(PartyMember who)
        {
            var gm = GameManager.Instance;
            string reason = BlockReason(who);
            if (reason != null)
            {
                if (gm != null) gm.Banner(reason.ToUpperInvariant(), new Color(1f, 0.45f, 0.45f));
                return;
            }
            if (TowerPlacer.Instance != null) TowerPlacer.Instance.Cancel();
            var skill = SkillOf(who);
            if (skill.targeting == SkillTargeting.Self)
            {
                var caster = CasterTower(who);
                Execute(who, caster.transform.position, null, null);
                return;
            }
            Pending = who;
            SwapOut = null;
            beganFrame = Time.frameCount;
        }

        public void Cancel()
        {
            Pending = PartyMember.None;
            SwapOut = null;
            HoveredShadow = null;
            if (preview != null) preview.enabled = false;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // Cooldowns tick in game time: they freeze while paused and speed up with the game speed.
            float dt = Time.deltaTime;
            var keys = new List<PartyMember>(cooldowns.Keys);
            foreach (var k in keys) cooldowns[k] = Mathf.Max(0f, cooldowns[k] - dt);

            if (gm.State != GameState.Battle || gm.IsPaused || gm.ScanOpen)
            {
                if (IsTargeting) Cancel();
                return;
            }

            if (Time.frameCount != gm.StateChangedFrame)
            {
                var order = gm.PartyInOrder();
                for (int i = 0; i < SkillKeys.Length && i < order.Count; i++)
                    if (InputCompat.Down(SkillKeys[i])) Toggle(order[i]);
                if (InputCompat.Down(GameKey.SkillSwap)) Toggle(PartyMember.Makoto);
            }

            if (!IsTargeting) return;
            if (InputCompat.Down(GameKey.Cancel) || InputCompat.RightClickDown)
            {
                Cancel();
                return;
            }

            // The pending skill may have become unusable (its Persona dismissed, SP spent elsewhere).
            if (BlockReason(Pending) != null)
            {
                Cancel();
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector2 mouse = InputCompat.MousePosition;
            bool overHud = HUD.Instance != null && HUD.Instance.IsPointerOverHUD(mouse);
            Ray ray = cam.ScreenPointToRay(mouse);
            var skill = SkillOf(Pending);

            if (skill.targeting == SkillTargeting.Swap)
            {
                UpdateSwapTargeting(gm, ray, overHud);
                return;
            }

            if (overHud || !new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float enter))
            {
                preview.enabled = false;
                HoveredShadow = null;
                return;
            }
            Vector3 point = ray.GetPoint(enter);
            point.y = 0f;
            Color c = ElementInfo.GetColor(skill.element);
            preview.startColor = preview.endColor = new Color(c.r, c.g, c.b, 0.9f);
            preview.enabled = true;

            if (skill.targeting == SkillTargeting.Shadow)
            {
                HoveredShadow = NearestShadow(point, Mathf.Max(1.5f, skill.radius));
                if (HoveredShadow != null) VisualFactory.SetCircle(preview, Flat(HoveredShadow.AimPoint), 1.2f);
                else VisualFactory.SetCircle(preview, point, 0.5f);
                if (InputCompat.LeftClickDown && Time.frameCount != beganFrame && HoveredShadow != null)
                    Execute(Pending, HoveredShadow.AimPoint, HoveredShadow, null);
                return;
            }

            VisualFactory.SetCircle(preview, point, skill.radius);
            if (InputCompat.LeftClickDown && Time.frameCount != beganFrame)
                Execute(Pending, point, null, null);
        }

        void UpdateSwapTargeting(GameManager gm, Ray ray, bool overHud)
        {
            // Step 1: click one of Makoto's placed Personas. Step 2 happens on the Makoto card row (HUD).
            if (SwapOut != null)
            {
                VisualFactory.SetCircle(preview, SwapOut.transform.position, 1.4f);
                preview.enabled = true;
                return;
            }
            preview.enabled = false;
            if (overHud) return;
            Tower hovered = null;
            foreach (var h in Physics.RaycastAll(ray, 300f, ~0, QueryTriggerInteraction.Ignore))
            {
                var t = h.collider.GetComponentInParent<Tower>();
                if (t != null && t.Def != null && t.Def.user == PartyMember.Makoto) { hovered = t; break; }
            }
            if (hovered != null)
            {
                VisualFactory.SetCircle(preview, hovered.transform.position, 1.4f);
                preview.enabled = true;
                if (InputCompat.LeftClickDown && Time.frameCount != beganFrame) SwapOut = hovered;
            }
        }

        /// <summary>Persona Swap, step 2: the incoming Persona was picked on the card row.</summary>
        public bool CompleteSwap(TowerDef incoming)
        {
            if (Pending != PartyMember.Makoto || SwapOut == null || incoming == null) return false;
            return Execute(PartyMember.Makoto, SwapOut.transform.position, null, incoming);
        }

        static Vector3 Flat(Vector3 p) { p.y = 0f; return p; }

        static Enemy NearestShadow(Vector3 point, float within)
        {
            Enemy best = null;
            float bestD = within * within;
            foreach (var e in Enemy.All)
            {
                if (!e.IsAlive) continue;
                float d2 = (Flat(e.AimPoint) - point).sqrMagnitude;
                if (d2 <= bestD) { bestD = d2; best = e; }
            }
            return best;
        }

        // ------------------------------------------------------------ Execute

        bool Execute(PartyMember who, Vector3 point, Enemy target, TowerDef incoming)
        {
            var gm = GameManager.Instance;
            var skill = SkillOf(who);
            if (gm == null || skill == null) return false;
            int cost = skill.effect == SkillEffect.PersonaSwap && incoming != null ? skill.cost + incoming.placementCost : skill.cost;
            if (!gm.CanAfford(who, cost)) return false;
            if (!SkillEffects.Apply(who, skill, CasterTower(who), point, target, SwapOut, incoming)) return false;

            gm.SpendSP(who, cost);
            gm.PlaySfx(gm.skillSound, 0.8f);
            // The caster's Persona flares with blue flame (for Persona Swap: the Persona that just came in).
            var flaring = skill.effect == SkillEffect.PersonaSwap && incoming != null ? gm.TowerOf(incoming) : CasterTower(who);
            if (flaring != null) flaring.Flare(40);
            cooldowns[who] = Mathf.Max(0f, skill.cooldown);
            gm.Banner($"{skill.displayName.ToUpperInvariant()}!", ElementInfo.GetColor(skill.element));
            Cancel();
            return true;
        }
    }
}
