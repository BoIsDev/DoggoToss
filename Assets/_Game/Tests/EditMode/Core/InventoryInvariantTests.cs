using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class InventoryInvariantTests
    {
        [Test]
        public void RandomOps_PreserveItemsAndCoins()
        {
            var b = GdV1.Build();
            var run = RunFactory.NewRun(b);
            var svc = new InventoryService(run);
            var rng = new System.Random(12345);

            int investedAdded = AllItems(run).Sum(i => i.Invested);
            int investedSold = 0;
            int coinsFromSales = 0;

            for (int step = 0; step < 1000; step++)
            {
                if (rng.NextDouble() < 0.15)
                {
                    var added = svc.AddToStash(b.Items[rng.Next(b.Items.Count)]);
                    if (added != null) investedAdded += added.Invested;
                    continue;
                }

                var items = AllItems(run).ToList();
                if (items.Count == 0) continue;
                var item = items[rng.Next(items.Count)];

                double roll = rng.NextDouble();
                DropTarget target = roll < 0.10 ? DropTarget.Supplies
                    : roll < 0.35 ? DropTarget.StashAt(rng.Next(Stash.Capacity))
                    : DropTarget.Bag(new Cell(rng.Next(-1, 5), rng.Next(-1, 5)));

                var before = InventorySnapshot.Of(run);
                int price = svc.SellPrice(item.Uid);
                int invested = item.Invested;
                var result = svc.Drop(item.Uid, target);

                if (!result.Ok)
                {
                    Assert.That(InventorySnapshot.Of(run), Is.EqualTo(before), $"step {step}: failed drop mutated state");
                }
                else if (target.Kind == DropTargetKind.Supplies)
                {
                    coinsFromSales += price;
                    investedSold += invested;
                }

                AssertInvariants(run, step);
                Assert.That(run.Coins, Is.EqualTo(b.Economy.StartCoins + coinsFromSales), $"step {step}: coins");
                Assert.That(AllItems(run).Sum(i => i.Invested) + investedSold, Is.EqualTo(investedAdded), $"step {step}: invested");
            }
        }

        static IEnumerable<ItemInstance> AllItems(RunState run) => run.Bag.Items.Concat(run.Stash.Items);

        static void AssertInvariants(RunState run, int step)
        {
            var bagUids = run.Bag.Items.Select(i => i.Uid).ToList();
            var stashUids = run.Stash.Items.Select(i => i.Uid).ToList();
            Assert.That(bagUids.Intersect(stashUids), Is.Empty, $"step {step}: uid in bag and stash");
            Assert.That(stashUids.Distinct().Count(), Is.EqualTo(stashUids.Count), $"step {step}: duplicate in stash");

            int occupied = 0;
            for (int x = 0; x < BackpackGrid.Width; x++)
                for (int y = 0; y < BackpackGrid.Height; y++)
                {
                    int uid = run.Bag.UidAt(new Cell(x, y));
                    if (uid == -1) continue;
                    occupied++;
                    Assert.That(bagUids, Has.Member(uid), $"step {step}: cell ({x},{y}) points to missing uid");
                }
            Assert.That(occupied, Is.EqualTo(run.Bag.Items.Sum(i => i.Def.Footprint.Cells.Count)), $"step {step}: cell count");
            Assert.That(AllItems(run).All(i => i.Level >= 1 && i.Level <= ItemInstance.MaxLevel), Is.True, $"step {step}: level");
        }
    }
}
