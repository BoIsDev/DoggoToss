using System;

namespace DoggoToss.Core
{
    /// <summary>
    /// M52 (user): the first-run tutorial, turn by turn. Turn 1 (the first Prepare): buy a toy, drag it into the bag,
    /// open its stats, read them, see the bag's totals, press BATTLE. The battle plays. Turn 2 (the next Prepare): buy
    /// the twin of a toy in the bag, drop it on that toy to merge, press BATTLE. Then it is done.
    /// </summary>
    public enum TutorialStep
    {
        BuyToy, PlaceToy, OpenStats, ReadStats, BagTotals, PressBattle,
        WatchBattle,
        BuyTwin, MergeTwin, PressBattle2,
        Done,
    }

    /// <summary>What the player has done, as the screen sees it this frame (only the current step reads its facts).</summary>
    public struct TutorialFacts
    {
        public RunPhase Phase;
        /// <summary>The shop card the step points at was bought.</summary>
        public bool Bought;
        /// <summary>There is no card to point at (no coins, no room): the buying step is passed over.</summary>
        public bool CannotBuy;
        /// <summary>The bought toy left the stash (placed in the bag, or merged).</summary>
        public bool ToyInBag;
        /// <summary>The detail panel shows a toy of the bag.</summary>
        public bool DetailOnBagToy;
        public bool DetailOpen;
        /// <summary>The player tapped to go on (steps that only show something).</summary>
        public bool Tapped;
        /// <summary>The bought twin merged into a stronger toy (or is gone).</summary>
        public bool Merged;
    }

    /// <summary>
    /// Pure step machine of the tutorial: the screen sends what the player did each frame; it moves on at most one
    /// step per call. A battle the player started early jumps to the next turn; a finished run ends it.
    /// </summary>
    public sealed class TutorialFlow
    {
        public TutorialStep Step { get; private set; } = TutorialStep.BuyToy;
        public bool IsDone => Step == TutorialStep.Done;
        /// <summary>1 or 2 while it runs.</summary>
        public int Turn => Step <= TutorialStep.WatchBattle ? 1 : 2;
        public event Action Finished;

        public void Notify(in TutorialFacts f)
        {
            if (IsDone) return;
            if (f.Phase == RunPhase.Victory || f.Phase == RunPhase.Defeat) { Finish(); return; }
            if (f.Phase == RunPhase.Battle)
            {
                if (Step < TutorialStep.WatchBattle) Step = TutorialStep.WatchBattle;
                else if (Step > TutorialStep.WatchBattle) Finish();
                return;
            }
            // One step per call: the facts were read for the step that was current, so a new step waits for its own.
            switch (Step)
            {
                case TutorialStep.BuyToy:
                    if (f.CannotBuy) Step = TutorialStep.OpenStats;
                    else if (f.Bought) Step = TutorialStep.PlaceToy;
                    break;
                case TutorialStep.PlaceToy:
                    if (f.ToyInBag) Step = TutorialStep.OpenStats;
                    break;
                case TutorialStep.OpenStats:
                    if (f.DetailOnBagToy) Step = TutorialStep.ReadStats;
                    break;
                case TutorialStep.ReadStats:
                    if (!f.DetailOpen) Step = TutorialStep.BagTotals;
                    break;
                case TutorialStep.BagTotals:
                    if (f.Tapped) Step = TutorialStep.PressBattle;
                    break;
                case TutorialStep.WatchBattle:
                    Step = TutorialStep.BuyTwin; // back in Prepare: the next turn
                    break;
                case TutorialStep.BuyTwin:
                    if (f.CannotBuy) Step = TutorialStep.PressBattle2;
                    else if (f.Bought) Step = TutorialStep.MergeTwin;
                    break;
                case TutorialStep.MergeTwin:
                    if (f.Merged) Step = TutorialStep.PressBattle2;
                    break;
            }
        }

        public void Skip() => Finish();

        void Finish()
        {
            if (IsDone) return;
            Step = TutorialStep.Done;
            Finished?.Invoke();
        }
    }
}
