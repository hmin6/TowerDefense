using System.Collections.Generic;
using UnityEngine;

namespace MidnightHour
{
    /// <summary>What each skill does (STORY.md §5). SkillSystem handles the buttons, targeting, SP and cooldowns.</summary>
    public static class SkillEffects
    {
        /// <summary>Applies a skill. Returns false if it couldn't be used (nothing changed, no SP spent).</summary>
        public static bool Apply(PartyMember who, SkillDef skill, Tower caster, Vector3 point, Enemy target,
                                 Tower swapOut, TowerDef incoming)
        {
            switch (skill.effect)
            {
                case SkillEffect.PersonaSwap:
                    return PersonaSwap(swapOut, incoming);
                default:
                    AreaDamage(who, skill, point);
                    return true;
            }
        }

        /// <summary>
        /// Makoto's Wild Card: one of his placed Personas leaves and another of his (not on the field) takes its
        /// exact spot. The field count doesn't change, and each Persona is still on the field at most once.
        /// </summary>
        static bool PersonaSwap(Tower swapOut, TowerDef incoming)
        {
            var gm = GameManager.Instance;
            if (gm == null || swapOut == null || swapOut.Def == null || incoming == null) return false;
            if (swapOut.Def.user != PartyMember.Makoto || incoming.user != PartyMember.Makoto) return false;
            if (gm.IsOnField(incoming)) return false;
            return gm.SwapTower(swapOut, incoming);
        }

        /// <summary>Every Shadow within the radius (flyers too) takes the skill's damage, element and knockdown rules.</summary>
        public static List<Enemy> AreaDamage(PartyMember who, SkillDef skill, Vector3 point)
        {
            var hit = new List<Enemy>();
            Vector3 center = new Vector3(point.x, 0f, point.z);
            foreach (var e in new List<Enemy>(Enemy.All))
            {
                if (e == null || !e.IsAlive) continue;
                Vector3 off = e.AimPoint - center;
                off.y = 0f;
                if (off.magnitude > skill.radius) continue;
                hit.Add(e);
                Vector3 dir = off.sqrMagnitude > 1e-4f ? off.normalized : Vector3.up;
                e.TakeDamage(skill.power, skill.element, dir, null, who);
            }
            Color c = ElementInfo.GetColor(skill.element);
            Flash.Spawn(center + Vector3.up * 0.2f, c, skill.radius, 0.5f, flat: true);
            Flash.Spawn(center + Vector3.up * 1f, c, skill.radius * 0.6f, 0.35f);
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.2f);
            return hit;
        }
    }
}
