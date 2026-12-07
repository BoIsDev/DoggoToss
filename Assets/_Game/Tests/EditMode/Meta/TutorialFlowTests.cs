using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Meta
{
    public class TutorialFlowTests
    {
        [Test]
        public void Steps_AdvanceInOrder()
        {
            var t = new TutorialFlow();
            int finished = 0;
            t.Finished += () => finished++;
            Assert.That(t.Step, Is.EqualTo(TutorialStep.DragWater));
            t.Notify(bagHasWater: false, shopDetailOpen: true, battleStarted: false);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.DragWater), "step 2's action alone does not finish step 1");
            t.Notify(true, false, false);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.OpenShopCard));
            t.Notify(true, true, false);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.PressBattle));
            t.Notify(true, false, true);
            Assert.That(t.IsDone, Is.True);
            Assert.That(finished, Is.EqualTo(1));
        }

        [Test]
        public void Notify_SkipsAheadWhenAlreadySatisfied()
        {
            var t = new TutorialFlow();
            t.Notify(bagHasWater: true, shopDetailOpen: true, battleStarted: false);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.PressBattle));
        }

        [Test]
        public void BattleStarted_FinishesFromAnyStep()
        {
            var t = new TutorialFlow();
            t.Notify(false, false, battleStarted: true);
            Assert.That(t.IsDone, Is.True, "a player who already battles does not need the rest");
        }

        [Test]
        public void Skip_FinishesOnce_AndNeverRegresses()
        {
            var t = new TutorialFlow();
            int finished = 0;
            t.Finished += () => finished++;
            t.Skip();
            t.Skip();
            t.Notify(false, false, false);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.Done));
            Assert.That(finished, Is.EqualTo(1));
        }
    }
}
