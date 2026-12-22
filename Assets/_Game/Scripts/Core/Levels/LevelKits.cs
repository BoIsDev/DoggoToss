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

        static readonly Cell C00 = new Cell(0, 0), C20 = new Cell(2, 0);

        static StartKit Classic() =>
            Kit("classic", "Classic", "Boomerang and ball, like the first level", "bone-boomerang", C00, "tennis-ball", C20, "water-balloon");

        static readonly Cell C10 = new Cell(1, 0);

        // Each kit close to the level's Classic. M59: L2 and L4 picked with KitBalance (BuyerBot, 500 seeds):
        // L2 78 / 76 / Classic 85%, L4 52 / 55 / Classic 52%.
        static readonly StartKit[][] Kits =
        {
            null,
            new[]
            {
                Kit("splash-start", "Splash Start", "Balloons slow, the frisbee sails through", "frisbee", C00, "water-balloon", C20, "tennis-ball"), // M59: was balloon + boomerang (91%)
                Kit("muddy-paws", "Muddy Paws", "Mud weakens them, the boomerang mops up", "bone-boomerang", C00, "mud-ball", C20, "tennis-ball"),
                Classic(),
            },
            new[]
            {
                Kit("pellet-party", "Pellet Party", "Kibble sprays, the chicken pushes back", "kibble-bag", C00, "rubber-chicken", C20, "tennis-ball"),
                Kit("shell-cracker", "Shell Cracker", "Fish bites through shells, mud slows them", "rubber-chicken", C00, "fish-toy", C10, "mud-ball"), // M53: mud, not a balloon (70% vs Classic 54%)
                Classic(),
            },
            new[]
            {
                Kit("push-back", "Push Back", "Bananas trip them, the chicken shoves", "banana-peel", C00, "rubber-chicken", C20, "tennis-ball"), // M59: was boomerang + chicken (77%)
                Kit("slow-steady", "Slow & Steady", "Balloons slow, the boomerang mops up", "bone-boomerang", C00, "water-balloon", C20, "tennis-ball"), // M59: was boomerang + fish (37%)
                Classic(),
            },
            new[]
            {
                Kit("hard-hitters", "Hard Hitters", "Boomerang and fish for the King", "bone-boomerang", C00, "fish-toy", C20, "tennis-ball"),
                Kit("splash-guard", "Splash Guard", "Balloons hold the line, the boomerang mops up", "water-balloon", C00, "bone-boomerang", C10, "tennis-ball"),
                Classic(),
            },
        };

        /// <summary>The level's kits, or null for level 1 (the GD start). M47: a generated level uses its template's kits.</summary>
        public static IReadOnlyList<StartKit> For(int level)
        {
            level = LevelGen.Template(Levels.Clamp(level));
            return level == 1 ? null : Kits[level - 1];
        }
    }
}
