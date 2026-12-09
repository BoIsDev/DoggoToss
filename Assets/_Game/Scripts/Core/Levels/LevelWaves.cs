using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DoggoToss.Core
{
    /// <summary>
    /// M8: the five waves of a level, grown around the GD run. Level 1 is the GD schedule untouched; higher levels keep
    /// every GD wave as an ordered backbone and insert extra enemies — more each level, unlocked earlier, tilted by the
    /// level's theme. The King still closes wave 5. Deterministic per level.
    /// </summary>
    public static class LevelWaves
    {
        public static WaveDef[] Generate(BalanceDef gd, int level, float hpScale = 1f)
        {
            if (level <= 1) return gd.Waves.Select(w => new WaveDef(w.Number, w.SpawnCodes, hpScale)).ToArray();

            // When each regular enemy first appears in the GD run (its "tier").
            var firstWave = new Dictionary<char, int>();
            foreach (var w in gd.Waves)
                foreach (var c in w.SpawnCodes)
                    if (!firstWave.ContainsKey(c) && !IsBoss(gd, c)) firstWave[c] = w.Number;

            var theme = Levels.Theme(level);
            uint rng = (uint)(level * 7919 + 17);
            var result = new WaveDef[gd.Waves.Count];
            for (int i = 0; i < gd.Waves.Count; i++)
            {
                var gdWave = gd.Waves[i];
                int w = gdWave.Number;
                int extra = (int)Math.Round((level - 1) * 0.3 * (0.6 + 0.2 * w));
                int reach = w + (level - 1) / 6; // tougher enemies arrive earlier on later levels
                var pool = firstWave.Where(kv => kv.Value <= reach).Select(kv => kv.Key).OrderBy(c => c).ToArray();
                var weights = pool.Select(c => Weight(theme, c)).ToArray();
                float total = weights.Sum();

                var backbone = gdWave.SpawnCodes;
                bool kingLast = backbone.Length > 0 && IsBoss(gd, backbone[backbone.Length - 1]);
                string body = kingLast ? backbone.Substring(0, backbone.Length - 1) : backbone;
                var sb = new StringBuilder(body.Length + extra + 1);
                // Spread the extras evenly through the backbone.
                int inserted = 0;
                for (int k = 0; k <= body.Length; k++)
                {
                    int due = body.Length == 0 ? extra : (int)Math.Round((double)extra * k / body.Length);
                    while (inserted < due) { sb.Append(Pick(pool, weights, total, ref rng)); inserted++; }
                    if (k < body.Length) sb.Append(body[k]);
                }
                if (kingLast) sb.Append(backbone[backbone.Length - 1]);
                result[i] = new WaveDef(w, sb.ToString(), hpScale);
            }
            return result;
        }

        static bool IsBoss(BalanceDef gd, char c) => (gd.Enemy(c).Skills & EnemySkill.Boss) != 0;

        static float Weight(LevelTheme theme, char c)
        {
            switch (theme)
            {
                case LevelTheme.Swarm: return "BRCQ".IndexOf(c) >= 0 ? 3f : 1f;
                case LevelTheme.Sky: return c == 'A' ? 4f : 1f;
                case LevelTheme.Shell: return "TIO".IndexOf(c) >= 0 ? 3f : 1f;
                case LevelTheme.Tricks: return "MFP".IndexOf(c) >= 0 ? 3f : 1f;
                default: return 1f;
            }
        }

        static char Pick(char[] pool, float[] weights, float total, ref uint rng)
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            float r = (rng >> 8) * (1f / 16777216f) * total;
            for (int i = 0; i < pool.Length; i++)
            {
                r -= weights[i];
                if (r < 0f) return pool[i];
            }
            return pool[pool.Length - 1];
        }
    }
}
