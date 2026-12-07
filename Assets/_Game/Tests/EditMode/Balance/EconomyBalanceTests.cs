using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    public class EconomyBalanceTests
    {
        static readonly BalanceDef B = GdV1.Build();
        const int Seeds = 20;

        [Test]
        public void NoBuying_Starter_Wins0Of20()
        {
            var runs = Enumerable.Range(1, Seeds).Select(s => BuyerBot.PlayRun(B, (uint)s, buy: false)).ToList();
            TestContext.WriteLine("reached waves: " + string.Join(",", runs.Select(r => r.reached)));
            Assert.That(runs.Count(r => r.won), Is.EqualTo(0), "GD 8: the starter alone must not win");
            Assert.That(runs.All(r => r.reached >= 2), Is.True, "GD 8: the starter does get through wave 1");
        }

        [Test]
        public void ReasonableBuyer_WinsAtLeast1Of20()
        {
            var runs = Enumerable.Range(1, Seeds).Select(s => BuyerBot.PlayRun(B, (uint)s, buy: true)).ToList();
            TestContext.WriteLine($"wins {runs.Count(r => r.won)}/{Seeds}");
            foreach (var r in runs.Take(3)) TestContext.WriteLine(r.log);
            Assert.That(runs.Count(r => r.won), Is.GreaterThanOrEqualTo(1), "GD 8: buying well can win");
        }

        [Test]
        public void CashBeforeWave5_Is86()
        {
            var flow = new RunFlow(B, 3);
            flow.Run.Hp = 100000;
            flow.Run.Bag.Remove(flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid);
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("frisbee"), 4), new Cell(0, 2));
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("kibble-bag"), 4), new Cell(2, 0));
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("fish-toy"), 4), new Cell(2, 2));
            while (flow.Phase == RunPhase.Prepare && flow.Wave < 5)
            {
                flow.StartBattle();
                for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            }
            Assert.That(flow.Wave, Is.EqualTo(5));
            Assert.That(flow.Run.Coins, Is.EqualTo(86), "GD 5.1 example: 18 + 14 + 16 + 18 + 20");
        }

        [Test]
        public void Report_WinRateByWave()
        {
            var runs = Enumerable.Range(1, Seeds).Select(s => BuyerBot.PlayRun(B, (uint)s, buy: true)).ToList();
            var lostAt = runs.Where(r => !r.won).GroupBy(r => r.reached).OrderBy(g => g.Key).Select(g => $"w{g.Key}:{g.Count()}");
            Assert.Pass($"buyer bot: wins {runs.Count(r => r.won)}/{Seeds}; losses by wave {string.Join(" ", lostAt)}");
        }
    }
}
