using System.Linq;
using DoggoToss.Core;
using DoggoToss.Tests.Balance;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>
    /// M47 (step 8): the generated levels 6–20 with their tuned HP scales. Each can be won by buying well, none by the
    /// start kit alone, and the last levels are harder than the first generated ones. (LevelTuner sets the curve.)
    /// </summary>
    public class LevelLadderTests
    {
        const int Seeds = 8;

        [Test, Timeout(900000)]
        public void GeneratedLevels_Winnable_NeverByTheKitAlone_AndHarderLater()
        {
            var gd = GdV1.Build();
            var rates = new float[Levels.Count + 1];
            for (int level = Levels.HandMade + 1; level <= Levels.Count; level++)
            {
                rates[level] = LevelTuner.Rate(gd, level, Levels.HpScale(level), Seeds, 7001);
                // The hardest levels win ~15%: 24 runs can all lose by chance, so look further before calling it unwinnable.
                float more = rates[level] > 0f ? rates[level] : LevelTuner.Rate(gd, level, Levels.HpScale(level), 40, 9001);
                Assert.That(more, Is.GreaterThan(0f), $"L{level} must be winnable by buying well");
                var b = Levels.Build(gd, level);
                for (int k = 0; k < b.StartKits.Count; k++)
                    Assert.That(EconomyBot.Play(b, 7001, false, k).won, Is.False, $"L{level} kit {k}: the start kit alone must not win");
            }
            float early = Enumerable.Range(6, 4).Average(l => rates[l]), late = Enumerable.Range(17, 4).Average(l => rates[l]);
            string all = string.Join(" ", Enumerable.Range(6, 15).Select(l => $"L{l}:{rates[l]:P0}"));
            Assert.That(late, Is.LessThan(early), $"levels 17–20 harder than 6–9: {all}");
        }
    }
}
