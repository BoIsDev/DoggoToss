using System.Linq;
using System.Text;
using DoggoToss.Core;

namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// A simple, deterministic "reasonable" shopper (spec M3b 5.5): anti-air first when the next wave flies and the
    /// bag lacks it, then cards that merge with a level-1 copy in the bag, then the cheapest attack item that fits,
    /// then supports that fit; at most one reroll per Prepare when nothing was bought and coins stay comfortable.
    /// </summary>
    static class BuyerBot
    {
        /// <summary>M44: the Classic kit (the GD start) unless a test picks another; level 1 has none to pick.</summary>
        public const int ClassicKit = 2;

        public static void ChooseKit(RunFlow flow, int kit = ClassicKit)
        {
            if (flow.KitPending) flow.ChooseKit(kit);
        }

        public static void Prepare(RunFlow flow)
        {
            ChooseKit(flow);
            bool rerolled = false;
            while (true)
            {
                Tidy(flow);
                if (TryBuyOne(flow)) continue;
                if (!rerolled && flow.Run.Coins >= flow.Shop.RerollCost + 6)
                {
                    flow.Shop.Reroll();
                    rerolled = true;
                    continue;
                }
                break;
            }
            Tidy(flow);
        }

        public static (bool won, int reached, string log) PlayRun(BalanceDef b, uint seed, bool buy, int kit = ClassicKit)
        {
            var flow = new RunFlow(b, seed);
            ChooseKit(flow, kit);
            var log = new StringBuilder();
            while (flow.Phase == RunPhase.Prepare)
            {
                if (buy) Prepare(flow);
                log.Append($"w{flow.Wave}[coins {flow.Run.Coins}, bag {string.Join(",", flow.Run.Bag.Items.Select(i => Short(i)))}] ");
                if (!flow.StartBattle())
                    throw new System.InvalidOperationException($"could not start wave {flow.Wave}: {log}");
                for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
                if (flow.Phase == RunPhase.Battle)
                    throw new System.InvalidOperationException($"wave {flow.Wave} did not end in 180 s: {log}");
                log.Append($"→ hp {flow.Run.Hp}; ");
            }
            return (flow.Phase == RunPhase.Victory, flow.Wave, log.ToString());
        }

        static string Short(ItemInstance i) => i.Def.Id.Split('-')[0] + i.Level;

        static bool TryBuyOne(RunFlow flow)
        {
            var run = flow.Run;
            if (run.Stash.FirstEmpty() < 0) return false;
            bool needAntiAir = flow.CurrentWave.SpawnCodes.Any(c => flow.Balance.Enemy(c).Flying)
                               && !run.Bag.Items.Any(i => i.Def.Targets == TargetMask.GroundAndAir);
            int best = -1, bestScore = 0;
            for (int c = 0; c < flow.Shop.Cards.Count; c++)
            {
                var card = flow.Shop.Cards[c];
                if (card.Sold || card.Price > run.Coins) continue;
                var def = card.Item;
                int score = 0;
                if (needAntiAir && def.Targets == TargetMask.GroundAndAir) score = 100;
                // M44 (spec 4.7): a level-2 deal is a merge only onto a level-2 copy; otherwise it is valued like a new
                // item at its level-1 price.
                else if (card.Level >= 2 && run.Bag.Items.Any(i => i.Def == def && i.Level == card.Level && i.Level < ItemInstance.MaxLevel)) score = 50;
                else if (card.Level == 1 && run.Bag.Items.Any(i => i.Def == def && i.Level < ItemInstance.MaxLevel)) score = 50;
                else if (Fits(run, def)) score = def.Kind == ItemKind.Attack ? 30 - def.Price : 10;
                if (score > 0 && flow.Shop.TagFor(c) != '\0') score += 5; // M44: the "GOOD VS" tag
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best >= 0 && flow.Shop.Buy(best) == ShopResult.Ok;
        }

        /// <summary>Merge stash items into same-level copies, merge pairs inside the bag, place the rest where they fit.</summary>
        internal static void Tidy(RunFlow flow)
        {
            var run = flow.Run;
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var s in run.Stash.Items.ToList())
                {
                    var target = run.Bag.Items.FirstOrDefault(i => i.Def == s.Def && i.Level == s.Level && i.Level < ItemInstance.MaxLevel);
                    if (target != null && flow.Inventory.Merge(s.Uid, target.Uid).Ok) { changed = true; continue; }
                    var anchor = FirstFit(run, s.Def);
                    if (anchor.HasValue && flow.Inventory.MoveToBag(s.Uid, anchor.Value).Ok) changed = true;
                }
                var bag = run.Bag.Items.ToList();
                foreach (var a in bag)
                {
                    var b = bag.FirstOrDefault(x => x != a && x.Def == a.Def && x.Level == a.Level && x.Level < ItemInstance.MaxLevel
                                                    && run.Bag.Get(x.Uid) != null && run.Bag.Get(a.Uid) != null);
                    if (b != null && flow.Inventory.Merge(a.Uid, b.Uid).Ok) { changed = true; break; }
                }
            }
        }

        static bool Fits(RunState run, ItemDef def) => FirstFit(run, def).HasValue;

        internal static Cell? FirstFit(RunState run, ItemDef def)
        {
            for (int y = 0; y < BackpackGrid.Height; y++)
                for (int x = 0; x < BackpackGrid.Width; x++)
                    if (run.Bag.CanPlace(def, new Cell(x, y))) return new Cell(x, y);
            return null;
        }
    }
}
