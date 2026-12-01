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

                case SkillEffect.Magaru:
                    // Wind on an area that blows every Shadow back along the path (real physics shoves).
                    foreach (var e in AreaDamage(who, skill, point))
                        if (e.IsAlive)
                            e.Shove(-e.PathDirection * (4f + skill.magnitude * 1.5f) + (e.IsFlying ? Vector3.zero : Vector3.up * 2f),
                                    skill.magnitude, 0.5f);
                    return true;

                case SkillEffect.Agilao:
                    // One huge fire hit on a single Shadow.
                    if (target == null || !target.IsAlive) return false;
                    Vector3 dir = target.AimPoint - (caster != null ? caster.transform.position : point);
                    target.TakeDamage(skill.power, skill.element, dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up, null, who);
                    Flash.Spawn(target.AimPoint, ElementInfo.GetColor(skill.element), 2.2f, 0.5f);
                    if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.35f);
                    return true;

                case SkillEffect.Mazio:   // electric area, chance to stun
                case SkillEffect.Mabufu:  // ice area, chance to freeze
                    foreach (var e in AreaDamage(who, skill, point))
                        if (e.IsAlive && Random.value < skill.chance) e.ApplyHold(skill.duration, skill.effect == SkillEffect.Mabufu);
                    return true;

                case SkillEffect.OrgiaMode:
                    // Aigis: Palladion fires much faster for a while, then overheats.
                    if (caster == null) return false;
                    caster.StartOrgia(skill.duration, skill.magnitude, skill.power);
                    return true;

                case SkillEffect.Hama:
                    // Light on an area, with an instant-kill chance on normal Shadows.
                    foreach (var e in AreaDamage(who, skill, point))
                        if (e.IsAlive && e.CanBeExecuted && Random.value < skill.chance) e.Execute();
                    return true;

                case SkillEffect.Mudo:
                    // Curses every Shadow in the area: they take more damage from everyone.
                    foreach (var e in AreaDamage(who, skill, point))
                        if (e.IsAlive) e.ApplyCurse(skill.magnitude, skill.duration);
                    return true;

                case SkillEffect.AkashaArts:
                    // Shinjiro's Akasha Arts: a crushing Strike slam. Double damage to heavy Shadows, and it throws them.
                    var heavy = new SkillDef
                    {
                        displayName = skill.displayName, element = skill.element, power = skill.power, radius = skill.radius,
                    };
                    var hit = AreaDamage(who, heavy, point, e => e.Def.maxHP >= 200f ? 2f : 1f);
                    foreach (var e in hit)
                        if (e.IsAlive) e.Shove(Vector3.up * 5f + Random.insideUnitSphere, skill.magnitude, 0.6f);
                    if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.45f);
                    return true;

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
        public static List<Enemy> AreaDamage(PartyMember who, SkillDef skill, Vector3 point, System.Func<Enemy, float> multiplier = null)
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
                e.TakeDamage(skill.power * (multiplier != null ? multiplier(e) : 1f), skill.element, dir, null, who);
            }
            Color c = ElementInfo.GetColor(skill.element);
            Flash.Spawn(center + Vector3.up * 0.2f, c, skill.radius, 0.5f, flat: true);
            Flash.Spawn(center + Vector3.up * 1f, c, skill.radius * 0.6f, 0.35f);
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.2f);
            return hit;
        }
    }
}
