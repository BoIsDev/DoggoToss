using System.IO;
using System.Linq;
using System.Text;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>M37 tuning aid: buyer win rate per level over a range of HP scales (48 seeds). Explicit.</summary>
    [Explicit("tuning sweep")]
    public class EconomySweep
    {
        [Test]
        public void Sweep()
        {
            var gd = GdV1.Build();
            var md = new StringBuilder("level | scale | buyer win | starter win | max unspent\n");
            for (int level = 1; level <= Levels.HandMade; level++)
                foreach (float scale in new[] { 0.7f, 0.78f, 0.86f, 0.94f, 1.02f, 1.1f })
                {
                    var b = Levels.Build(gd, level, scale);
                    int wins = 0, starter = 0, unspent = 0;
                    for (uint s = 1; s <= 48; s++)
                    {
                        var r = EconomyBot.Play(b, s, true);
                        if (r.won) wins++;
                        unspent = System.Math.Max(unspent, r.maxUnspent);
                        if (BuyerBot.PlayRun(b, s, buy: false).won) starter++;
                    }
                    md.AppendLine($"{level} | {scale:0.00} | {wins * 100 / 48}% | {starter} | {unspent}");
                }
            Directory.CreateDirectory("TestResults");
            File.WriteAllText("TestResults/economy-sweep.md", md.ToString());
        }
    }

    /// <summary>BuyerBot's run, also noting the most coins left unspent going into a battle.</summary>
    static class EconomyBot
    {
        public static (bool won, int reached, int maxUnspent) Play(BalanceDef b, uint seed, bool buy, int kit = BuyerBot.ClassicKit)
        {
            var flow = new RunFlow(b, seed);
            BuyerBot.ChooseKit(flow, kit);
            int unspent = 0;
            while (flow.Phase == RunPhase.Prepare)
            {
                if (buy) BuyerBot.Prepare(flow);
                unspent = System.Math.Max(unspent, flow.Run.Coins);
                flow.StartBattle();
                for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            }
            return (flow.Phase == RunPhase.Victory, flow.Wave, unspent);
        }
    }
}
