using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// What a tower's hit does beyond plain damage, by role (STORY.md §5). Projectiles, explosions and
    /// projectile-less attacks all go through <see cref="Hit"/>, so every role behaves the same way
    /// whatever delivers the hit.
    /// </summary>
    public static class RoleEffects
    {
        /// <summary>True if this tower may target / hit this Shadow (ground-only towers ignore flyers).</summary>
        public static bool CanAffect(TowerDef def, Enemy e)
        {
            return e != null && e.IsAlive && !(def.roleStats.groundOnly && e.IsFlying);
        }

        /// <summary>Damage before weakness / resist, including role bonuses against this particular Shadow.</summary>
        public static float DamageAgainst(TowerDef def, Enemy e, float baseDamage)
        {
            var rs = def.roleStats;
            float dmg = baseDamage;
            if (def.role == TowerRole.TankBuster && rs.heavyBonus > 0f && e.Def.maxHP >= rs.heavyHP) dmg *= 1f + rs.heavyBonus;
            return dmg;
        }

        /// <summary>
        /// One hit from a tower of this type. <paramref name="baseDamage"/> is the tower's damage for this shot
        /// (bonds and combos already applied); <paramref name="dir"/> is the direction the hit travels.
        /// </summary>
        public static HitResult Hit(TowerDef def, Tower source, Enemy e, float baseDamage, Vector3 dir)
        {
            if (!CanAffect(def, e)) return HitResult.None;
            var rs = def.roleStats;
            var hud = HUD.Instance;

            bool heavy = def.role == TowerRole.TankBuster && rs.heavyBonus > 0f && e.Def.maxHP >= rs.heavyHP;
            HitResult r = e.TakeDamage(DamageAgainst(def, e, baseDamage), def.element, dir, source);
            if (heavy)
            {
                if (hud != null) hud.Float(e.AimPoint + Vector3.up * (e.HeightOffset + 1.4f), "HEAVY!", def.color, 26, 0.8f);
                if (CameraRig.Instance != null) CameraRig.Instance.Shake(0.15f);
            }
            if (r == HitResult.Knockdown && source != null) source.OneMore();
            if (!e.IsAlive) return r;

            if (def.slowDuration > 0f) e.ApplySlow(def.slowMultiplier, def.slowDuration);

            switch (def.role)
            {
                case TowerRole.Pushback:
                    // A knockdown already throws it; otherwise the wind shoves it back along the path.
                    if (rs.pushbackMeters > 0f && r != HitResult.Knockdown)
                    {
                        Vector3 back = -e.PathDirection;
                        Vector3 impulse = back * rs.pushbackImpulse + (e.IsFlying ? Vector3.zero : Vector3.up * 1.5f);
                        e.Shove(impulse, rs.pushbackMeters);
                    }
                    break;

                case TowerRole.Debuffer:
                    e.ApplyCurse(rs.curseMultiplier, rs.curseDuration);
                    break;

                case TowerRole.Executioner:
                    if (e.CanBeExecuted && e.HP <= e.Def.maxHP * rs.executeBelow && Random.value < rs.executeChance && e.Execute())
                        r = HitResult.Killed;
                    break;
            }
            return r;
        }
    }
}
