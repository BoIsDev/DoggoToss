namespace DoggoToss.Core
{
    public static class RunFactory
    {
        /// <summary>
        /// GD start: Tennis Ball + Bone Boomerang L1 in the bag, Water Balloon L1 in the stash.
        /// Positions are not specified by the GD: Bone at (0,0), Tennis at (2,0) leave the largest free block.
        /// </summary>
        public static RunState NewRun(BalanceDef balance)
        {
            var run = new RunState(balance);
            run.Bag.Place(run.CreateItem(balance.Item("bone-boomerang")), new Cell(0, 0));
            run.Bag.Place(run.CreateItem(balance.Item("tennis-ball")), new Cell(2, 0));
            run.Stash.Put(0, run.CreateItem(balance.Item("water-balloon")));
            return run;
        }

        /// <summary>M44: a run with nothing in it yet (levels 2–5 wait for their start kit). Coins and HP as the GD.</summary>
        public static RunState Empty(BalanceDef balance) => new RunState(balance);

        /// <summary>M44: puts a start kit's items in the bag (at their anchors) and the stash (from slot 0), free.</summary>
        public static void ApplyKit(RunState run, StartKit kit)
        {
            foreach (var (id, at) in kit.Bag) run.Bag.Place(run.CreateItem(run.Balance.Item(id)), at);
            for (int i = 0; i < kit.Stash.Count; i++) run.Stash.Put(i, run.CreateItem(run.Balance.Item(kit.Stash[i])));
        }
    }
}
