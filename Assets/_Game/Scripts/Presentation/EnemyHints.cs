using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;

namespace DoggoToss.Presentation
{
    /// <summary>One-line explanations for new threats (GD 9.2) and the wave summary line. English, like GD UI labels.</summary>
    public static class EnemyHints
    {
        public static string For(char code)
        {
            switch (code)
            {
                case 'R': return "speeds up below half HP";
                case 'M': return "dodges the first hit";
                case 'C': return "fast";
                case 'Q': return "steals 3 coins if it gets through";
                case 'A': return "flying — only Frisbee and Kibble hit it";
                case 'T': return "armor 3 — Fish ignores armor";
                case 'O': return "charges at mid-field";
                case 'F': return "jumps — can't be hit mid-air";
                case 'P': return "splits in two on death";
                case 'I': return "immune to slow, root and push";
                case 'K': return "boss — calls monkeys at 60% and 30% HP";
                default: return "";
            }
        }

        /// <summary>Which new kind to explain first: the ones that need a purchase or a plan (bats need Frisbee/Kibble).</summary>
        static int Urgency(char code) => "AKTFIQPORMCB".IndexOf(code) is int i && i >= 0 ? i : 99;

        /// <summary>Longest threat line that stays one readable line on a phone (M14).</summary>
        public const int MaxThreatChars = 84;

        /// <summary>
        /// "New: Monkey — dodges the first hit; Bat — …". At most two kinds are named (each with its hint while it fits);
        /// the rest are counted — "(+2 more)" — since the wave preview shows every icon (M14: bigger levels).
        /// </summary>
        public static string ThreatLine(IReadOnlyList<EnemyDef> threats)
        {
            if (threats == null || threats.Count == 0) return "";
            threats = threats.OrderBy(e => Urgency(e.Code)).ToArray(); // stable: equal ones keep their wave order
            int shown = System.Math.Min(2, threats.Count), more = threats.Count - shown;
            string tail = more > 0 ? $" (+{more} more)" : "";
            var line = new System.Text.StringBuilder("New: ");
            for (int i = 0; i < shown; i++)
            {
                var e = threats[i];
                string sep = i > 0 ? "; " : "";
                string hint = For(e.Code);
                string full = hint.Length > 0 ? $"{sep}{e.Name} — {hint}" : sep + e.Name;
                int restNames = 0; // room kept for the names still to come
                for (int k = i + 1; k < shown; k++) restNames += 2 + threats[k].Name.Length;
                line.Append(line.Length + full.Length + restNames + tail.Length <= MaxThreatChars ? full : sep + e.Name);
            }
            return line.Append(tail).ToString();
        }

        public static string SummaryLine(WaveSummary? s)
        {
            if (!s.HasValue) return "";
            var v = s.Value;
            return v.Penalty > 0
                ? $"Wave {v.Wave} cleared: +{v.Reward} coins (−{v.Penalty} raccoons)"
                : $"Wave {v.Wave} cleared: +{v.Reward} coins";
        }
    }
}
