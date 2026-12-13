using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>
    /// M44: one of the three ways a run on levels 2–5 can start — items placed in the bag (anchor = top-left of the
    /// footprint) and items put in the stash from slot 0. Level 1 has no kits: it starts as the GD says.
    /// </summary>
    public sealed class StartKit
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>One line on how the kit plays (shown under its name).</summary>
        public string Blurb { get; }
        public IReadOnlyList<(string item, Cell at)> Bag { get; }
        public IReadOnlyList<string> Stash { get; }

        public StartKit(string id, string name, string blurb, IEnumerable<(string item, Cell at)> bag, IEnumerable<string> stash)
        {
            Id = id;
            Name = name;
            Blurb = blurb;
            Bag = bag.ToArray();
            Stash = stash.ToArray();
        }
    }
}
