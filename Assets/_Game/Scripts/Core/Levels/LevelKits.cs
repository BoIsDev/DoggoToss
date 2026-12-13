using System.Collections.Generic;

namespace DoggoToss.Core
{
    /// <summary>
    /// M44: the three start kits of levels 2–5 (spec 4.2; tuned by EconomyReportTests). Each kit is worth about the GD
    /// start (24 coins) and has an attack item in the bag. "Classic" (the GD start) is always the third.
    /// </summary>
    public static class LevelKits
    {
        static StartKit Kit(string id, string name, string blurb, string a, Cell atA, string b, Cell atB, string stash) =>
            new StartKit(id, name, blurb, new[] { (a, atA), (b, atB) }, new[] { stash });

        static readonly Cell C00 = new Cell(0, 0), C20 = new Cell(2, 0), C01 = new Cell(0, 1);

        static StartKit Classic() =>
            Kit("classic", "Classic", "Boomerang and ball, like the first level", "bone-boomerang", C00, "tennis-ball", C20, "water-balloon");

        static readonly StartKit[][] Kits =
        {
            null,
            new[]
            {
                Kit("sky-guard", "Sky Guard", "A frisbee from the start: bats beware", "frisbee", C00, "tennis-ball", C20, "water-balloon"),
                Kit("pellet-party", "Pellet Party", "Kibble sprays the sky, fish hits hard", "kibble-bag", C00, "fish-toy", C20, "bone-biscuit"),
                Classic(),
            },
            new[]
            {
                Kit("armor-breaker", "Armor Breaker", "Fish ignores shells, mud softens them", "fish-toy", C00, "mud-ball", C20, "water-balloon"),
                Kit("trapper", "Trapper", "Peels and ropes stop the chargers", "banana-peel", C00, "rope-knot", C20, "fish-toy"),
                Classic(),
            },
            new[]
            {
                Kit("splash", "Splash", "Balloons slow, the boomerang mops up", "water-balloon", C20, "bone-boomerang", C00, "tennis-ball"),
                Kit("crowd-control", "Crowd Control", "Squeak them back, then trip them", "rubber-chicken", C00, "tennis-ball", C20, "banana-peel"),
                Classic(),
            },
            new[]
            {
                Kit("heavy-hitter", "Heavy Hitter", "A treat-fed fish for the King", "fish-toy", C00, "treat-jar", C01, "tennis-ball"),
                Kit("swarm", "Swarm", "Many small hits, ground and air", "kibble-bag", C00, "tennis-ball", C20, "bone-biscuit"),
                Classic(),
            },
        };

        /// <summary>The level's kits, or null for level 1 (the GD start).</summary>
        public static IReadOnlyList<StartKit> For(int level)
        {
            level = Levels.Clamp(level);
            return level == 1 ? null : Kits[level - 1];
        }
    }
}
