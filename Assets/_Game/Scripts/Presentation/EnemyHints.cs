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

        public static string ThreatLine(IReadOnlyList<EnemyDef> threats)
        {
            if (threats == null || threats.Count == 0) return "";
            return "New: " + string.Join("; ", threats.Select(e =>
            {
                var hint = For(e.Code);
                return hint.Length > 0 ? $"{e.Name} — {hint}" : e.Name;
            }));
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
