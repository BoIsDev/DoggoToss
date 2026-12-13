using System;
using System.Collections.Generic;

namespace DoggoToss.Core
{
    /// <summary>
    /// M44: which items answer which enemy, from the notes column of GD section 7. Blue slime, raccoon and jumping fish
    /// have no entry (the GD names nothing specific for them).
    /// </summary>
    public static class Counters
    {
        static readonly Dictionary<char, string[]> Table = new Dictionary<char, string[]>
        {
            { 'R', new[] { "fish-toy", "water-balloon" } },
            { 'M', new[] { "tennis-ball", "kibble-bag" } },
            { 'C', new[] { "water-balloon", "banana-peel", "rope-knot" } },
            { 'A', new[] { "frisbee", "kibble-bag" } },
            { 'T', new[] { "fish-toy", "mud-ball" } },
            { 'O', new[] { "banana-peel", "rope-knot", "rubber-chicken" } },
            { 'P', new[] { "bone-boomerang", "frisbee", "water-balloon" } },
            { 'I', new[] { "fish-toy", "bone-boomerang", "treat-jar" } },
            { 'K', new[] { "fish-toy", "mud-ball", "treat-jar" } },
        };

        public static IReadOnlyList<string> For(char enemy) => Table.TryGetValue(enemy, out var ids) ? ids : Array.Empty<string>();

        /// <summary>True when the item is listed as an answer to that enemy kind.</summary>
        public static bool Answers(string itemId, char enemy) =>
            Table.TryGetValue(enemy, out var ids) && Array.IndexOf(ids, itemId) >= 0;
    }
}
