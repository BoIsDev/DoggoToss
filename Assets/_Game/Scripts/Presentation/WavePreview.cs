using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// What the "Wave N" row shows: enemy kinds in first-appearance order with counts. When they do not all fit, the
    /// boss is always kept and the rest are summed into "+k" (wave 5 lists ten kinds, the Gorilla King last).
    /// </summary>
    public static class WavePreview
    {
        public sealed class Row
        {
            public char[] Codes;
            public int[] Counts;
            public int Hidden;
        }

        public static Row Kinds(string spawnCodes, int max, Func<char, bool> isBoss)
        {
            var order = new List<char>();
            var counts = new Dictionary<char, int>();
            foreach (var c in spawnCodes)
            {
                if (!counts.ContainsKey(c)) { counts[c] = 0; order.Add(c); }
                counts[c]++;
            }
            var keep = new List<char>(order);
            if (order.Count > max)
            {
                int bosses = 0;
                foreach (var c in order) if (isBoss(c)) bosses++;
                int others = Mathf.Max(0, max - bosses);
                keep.Clear();
                foreach (var c in order)
                {
                    if (isBoss(c)) keep.Add(c);
                    else if (others > 0) { keep.Add(c); others--; }
                }
                if (keep.Count > max) keep.RemoveRange(max, keep.Count - max);
            }
            var row = new Row { Codes = keep.ToArray(), Counts = new int[keep.Count], Hidden = order.Count - keep.Count };
            for (int i = 0; i < keep.Count; i++) row.Counts[i] = counts[keep[i]];
            return row;
        }

        /// <summary>How many icon+count entries fit after the "Wave N" label, leaving room for "+k".</summary>
        public static int MaxIcons(float width, float labelW, float icon, float countW) =>
            Mathf.Max(1, Mathf.FloorToInt((width - 2 * LayoutMath.Margin - labelW - 70f) / (icon + countW)));
    }
}
