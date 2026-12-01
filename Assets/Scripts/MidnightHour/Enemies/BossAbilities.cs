using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// A boss's abilities, driven by its EnemyDef (STORY.md §4, the Jailer): every few seconds it chains one
    /// tower (shutting it down for a while), and every few seconds it summons Shadows at its own feet.
    /// Timers run in game time and only during a battle.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public class BossAbilities : MonoBehaviour
    {
        static readonly Color ChainColor = new Color(0.55f, 0.5f, 0.42f);

        Enemy enemy;
        float chainTimer, summonTimer;

        void Start()
        {
            enemy = GetComponent<Enemy>();
            var def = enemy.Def;
            chainTimer = def.chainEvery * 0.5f;   // the first chain comes quickly
            summonTimer = def.summonEvery;
            var gm = GameManager.Instance;
            if (gm != null) gm.OnBossAppeared(enemy);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (enemy == null || !enemy.IsAlive || gm == null || gm.State != GameState.Battle) return;
            var def = enemy.Def;
            float dt = Time.deltaTime;

            if (def.chainEvery > 0f)
            {
                chainTimer -= dt;
                if (chainTimer <= 0f)
                {
                    chainTimer = def.chainEvery;
                    ChainATower(def.chainDuration);
                }
            }

            if (def.summonEvery > 0f && def.summonCount > 0)
            {
                summonTimer -= dt;
                if (summonTimer <= 0f)
                {
                    summonTimer = def.summonEvery;
                    Summon(gm, def);
                }
            }
        }

        /// <summary>Picks an unchained tower (the strongest hitter first) and binds it in chains.</summary>
        void ChainATower(float duration)
        {
            Tower best = null;
            float bestScore = -1f;
            foreach (var t in Tower.All)
            {
                if (t == null || t.Def == null || t.IsChained) continue;
                float score = t.Def.damage * t.Def.fireRate + Random.value; // a little randomness between equals
                if (score > bestScore) { bestScore = score; best = t; }
            }
            if (best == null) return;
            best.Chain(duration);
            var gm = GameManager.Instance;
            if (gm != null) gm.PlaySfx(gm.chainSound, 0.8f);
            Zap.Spawn(enemy.AimPoint, best.transform.position + Vector3.up * 1.5f, ChainColor, 0.18f, 0.6f, 0.15f);
            if (HUD.Instance != null)
                HUD.Instance.Float(best.transform.position + Vector3.up * 3f, "CHAINED!", ChainColor, 28, 1.2f);
        }

        /// <summary>Summons Shadows at the boss's own place on the path, so they come at the team from there.</summary>
        void Summon(GameManager gm, EnemyDef def)
        {
            int index = def.summonEnemyIndex;
            if (index < 0 || index >= gm.Enemies.Count) return;
            for (int i = 0; i < def.summonCount; i++)
            {
                float at = Mathf.Max(0f, enemy.Distance - 1.5f - i * 1.2f);
                Factory.SpawnEnemy(gm.Enemies[index], index, at);
            }
            Flash.Spawn(enemy.AimPoint, new Color(0.6f, 0.2f, 1f), 2.5f, 0.5f);
            if (HUD.Instance != null)
                HUD.Instance.Float(enemy.AimPoint + Vector3.up * 3f, "SUMMON", new Color(0.75f, 0.45f, 1f), 26, 1f);
        }
    }
}
