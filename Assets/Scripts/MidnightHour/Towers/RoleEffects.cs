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

        /// <summary>True if this tower may pick this Shadow as its target. Shiisaa only engages Shadows close to the team.</summary>
        public static bool CanTarget(TowerDef def, Enemy e)
        {
            if (!CanAffect(def, e)) return false;
            if (def.role == TowerRole.LastLine && def.roleStats.lastLineMeters > 0f && e.RemainingDistance > def.roleStats.lastLineMeters)
                return false;
            return true;
        }

        /// <summary>
        /// Sarasvati's fire-rate bonus for a tower standing at <paramref name="pos"/>: the best aura covering it
        /// (auras don't stack), and never her own.
        /// </summary>
        public static float SupportBonusAt(Vector3 pos, Tower self)
        {
            float best = 0f;
            foreach (var t in Tower.All)
            {
                if (t == null || t == self || t.Def == null || t.Def.role != TowerRole.SupportAura) continue;
                if (t.IsChained) continue;
                var rs = t.Def.roleStats;
                if (FlatDistance(t.transform.position, pos) <= rs.auraRadius) best = Mathf.Max(best, rs.auraFireRateBonus);
            }
            return best;
        }

        /// <summary>True if a Shadow at <paramref name="pos"/> stands in Lakshmi's aura (its resistances don't apply).</summary>
        public static bool ResistBrokenAt(Vector3 pos)
        {
            foreach (var t in Tower.All)
            {
                if (t == null || t.Def == null || t.Def.role != TowerRole.ResistanceBreaker || t.IsChained) continue;
                if (FlatDistance(t.transform.position, pos) <= t.Def.roleStats.auraRadius) return true;
            }
            return false;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        /// <summary>Damage before weakness / resist, including role bonuses against this particular Shadow.</summary>
        public static float DamageAgainst(TowerDef def, Enemy e, float baseDamage)
        {
            var rs = def.roleStats;
            float dmg = baseDamage;
            if (def.role == TowerRole.TankBuster && rs.heavyBonus > 0f && e.Def.maxHP >= rs.heavyHP) dmg *= 1f + rs.heavyBonus;
            if (def.role == TowerRole.Interceptor && rs.fastBonus > 0f && e.Def.movement == ShadowMovement.Fast) dmg *= 1f + rs.fastBonus;
            if (def.role == TowerRole.AntiAir && rs.flyingBonus > 0f && e.IsFlying) dmg *= 1f + rs.flyingBonus;
            return dmg;
        }

        /// <summary>
        /// Target priority for a tower of this type (higher wins). Default: the Shadow furthest along the path.
        /// Valkyrie takes the fastest first; Thor takes any flyer first.
        /// </summary>
        public static float TargetScore(TowerDef def, Enemy e)
        {
            float score = e.Distance;
            if (def.role == TowerRole.Interceptor) score += e.CurrentSpeed * 1000f;
            if (def.role == TowerRole.AntiAir && e.IsFlying) score += 100000f;
            return score;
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
            if (def.role == TowerRole.ChainLightning && rs.chainJumps > 0) Chain(def, source, e, baseDamage);
            return r;
        }

        static readonly System.Collections.Generic.List<Enemy> chained = new System.Collections.Generic.List<Enemy>();

        /// <summary>Oberon: the bolt jumps from Shadow to the nearest new Shadow in reach, weaker each time.</summary>
        static void Chain(TowerDef def, Tower source, Enemy first, float baseDamage)
        {
            var rs = def.roleStats;
            chained.Clear();
            chained.Add(first);
            Enemy from = first;
            Vector3 fromPos = first.AimPoint;
            float dmg = baseDamage;
            for (int jump = 0; jump < rs.chainJumps; jump++)
            {
                Enemy next = null;
                float best = rs.chainRange * rs.chainRange;
                foreach (var e in Enemy.All)
                {
                    if (!CanAffect(def, e) || chained.Contains(e)) continue;
                    float d2 = (e.AimPoint - fromPos).sqrMagnitude;
                    if (d2 <= best) { best = d2; next = e; }
                }
                if (next == null) break;
                dmg *= rs.chainFalloff;
                Zap.Spawn(fromPos, next.AimPoint, def.color, 0.1f, 0.22f);
                chained.Add(next);
                Vector3 dir = next.AimPoint - fromPos;
                fromPos = next.AimPoint;
                from = next;
                HitResult r = next.TakeDamage(DamageAgainst(def, next, dmg), def.element, dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up, source);
                if (r == HitResult.Knockdown && source != null) source.OneMore();
            }
        }
    }
}
