using System;

namespace DoggoToss.Core
{
    public enum TutorialStep { DragWater, OpenShopCard, PressBattle, Done }

    /// <summary>
    /// The 3 in-place first-run hints (prompt §11). Never blocks: it only watches what the player already did and
    /// moves forward — several steps at once when their conditions already hold. Starting a battle ends it.
    /// </summary>
    public sealed class TutorialFlow
    {
        public TutorialStep Step { get; private set; } = TutorialStep.DragWater;
        public bool IsDone => Step == TutorialStep.Done;
        public event Action Finished;

        public void Notify(bool bagHasWater, bool shopDetailOpen, bool battleStarted)
        {
            if (IsDone) return;
            if (battleStarted) { Finish(); return; }
            if (Step == TutorialStep.DragWater && bagHasWater) Step = TutorialStep.OpenShopCard;
            if (Step == TutorialStep.OpenShopCard && shopDetailOpen) Step = TutorialStep.PressBattle;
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
