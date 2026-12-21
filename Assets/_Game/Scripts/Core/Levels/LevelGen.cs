using System;
using System.Text;

namespace DoggoToss.Core
{
    /// <summary>
    /// M47 (step 7, level tools): levels past the hand-made ones are made from them. Each generated level takes a
    /// hand-made level as its template (its theme, waves and start kits) and a tier; every wave gets
    /// <c>round(tier × (0.5 + 0.25·wave))</c> extra enemies, picked with the level's own fixed random sequence from the
    /// kinds already in that wave (the theme's signature kinds three times as likely), spread evenly, the King still last.
    /// The HP scale comes from <see cref="LevelTable"/> (written by the tuner).
    /// </summary>
    public static class LevelGen
    {
        /// <summary>Template level of levels 6..20: the four themes three times, then shells, tricks and everything.</summary>
        static readonly int[] Templates = { 2, 3, 4, 5, 2, 3, 4, 5, 2, 3, 4, 5, 3, 4, 5 };

        /// <summary>Kinds that make each template's theme (index = template level).</summary>
        static readonly string[] Signature = { "", "", "M", "TO", "PC", "QTOI" }; // M53: L3 shells, L4 purple + chicken, L5 raccoon, ice; M55: no extra bats

        public const int MaxPerWave = 24;
        public const int MaxPurplePerWave = 6;

        public static bool IsGenerated(int level) => level > Levels.HandMade && level <= Levels.Count;

        /// <summary>The hand-made level this one is built on (a hand-made level is its own template).</summary>
        public static int Template(int level) => IsGenerated(level) ? Templates[level - Levels.HandMade - 1] : Levels.Clamp(level);

        /// <summary>0 for hand-made levels; 6–9: 1, 10–13: 2, 14–17: 3, 18–20: 4.</summary>
        public static int Tier(int level) => IsGenerated(level) ? (level - Levels.HandMade - 1) / 4 + 1 : 0;

        public static int Extra(int tier, int wave) => (int)Math.Round(tier * (0.5 + 0.25 * wave), MidpointRounding.AwayFromZero);

        /// <summary>The level's five waves (one enemy code per char) from its template's waves.</summary>
        public static string[] Waves(int level, string[] template)
        {
            int tier = Tier(level);
            string sig = Signature[Template(level)];
            uint state = 2166136261u ^ (uint)(level * 16777619);
            var waves = new string[template.Length];
            for (int w = 0; w < template.Length; w++)
            {
                string codes = template[w];
                bool hadKing = codes.Length > 0 && codes[codes.Length - 1] == 'K';
                string body = hadKing ? codes.Substring(0, codes.Length - 1) : codes;
                // M53: L1–L2 have no King; every generated level still ends on him.
                bool king = hadKing || w == template.Length - 1;
                int extra = Math.Min(Extra(tier, w + 1), MaxPerWave - body.Length - (king ? 1 : 0));
                var picks = new StringBuilder();
                int purple = Count(body, 'P');
                for (int k = 0; k < extra; k++)
                {
                    char c = Pick(body, sig, ref state, purple >= MaxPurplePerWave);
                    if (c == 'P') purple++;
                    picks.Append(c);
                }
                waves[w] = Spread(body, picks.ToString()) + (king ? "K" : "");
            }
            return waves;
        }

        static int Count(string s, char c)
        {
            int n = 0;
            foreach (var x in s) if (x == c) n++;
            return n;
        }

        /// <summary>One of the wave's own kinds; the theme's kinds weigh 3, the others 1 (no purple once at the cap).</summary>
        static char Pick(string body, string sig, ref uint state, bool noPurple)
        {
            int total = 0;
            for (int i = 0; i < body.Length; i++) total += Weight(body, i, sig, noPurple);
            int r = (int)(Next(ref state) % (uint)Math.Max(1, total));
            for (int i = 0; i < body.Length; i++)
            {
                r -= Weight(body, i, sig, noPurple);
                if (r < 0) return body[i];
            }
            return body[0];
        }

        /// <summary>Each distinct kind counts once (its first appearance), so a crowd of slimes does not drown the theme.</summary>
        static int Weight(string body, int i, string sig, bool noPurple)
        {
            char c = body[i];
            // M55 (M54 report: bats did 90% of the damage): extras never add bats; the template's own bats stay.
            if (body.IndexOf(c) != i || c == 'K' || c == 'A' || (noPurple && c == 'P')) return 0;
            return sig.IndexOf(c) >= 0 ? 3 : 1;
        }

        /// <summary>The picks spread evenly through the wave (never in front of its first enemy).</summary>
        static string Spread(string body, string picks)
        {
            if (picks.Length == 0) return body;
            var sb = new StringBuilder(body.Length + picks.Length);
            int next = 0;
            for (int i = 0; i < body.Length; i++)
            {
                sb.Append(body[i]);
                // pick k goes right after body index (k + 1)·n / (picks + 1) − 1 (at least the first enemy)
                while (next < picks.Length && Math.Max(0, (next + 1) * body.Length / (picks.Length + 1) - 1) <= i)
                    sb.Append(picks[next++]);
            }
            while (next < picks.Length) sb.Append(picks[next++]);
            return sb.ToString();
        }

        static uint Next(ref uint state)
        {
            // xorshift32: the same sequence on every platform
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }
    }
}
