using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Meta
{
    public class TutorialFlowTests
    {
        static TutorialFacts Prepare => new TutorialFacts { Phase = RunPhase.Prepare };

        static TutorialFacts With(System.Func<TutorialFacts, TutorialFacts> f) => f(Prepare);

        [Test]
        public void TwoTurns_InOrder()
        {
            // M52 (user): buy → drag into the bag → stats → BATTLE; after the battle: buy the twin → merge → BATTLE.
            var t = new TutorialFlow();
            int finished = 0;
            t.Finished += () => finished++;
            Assert.That(t.Step, Is.EqualTo(TutorialStep.BuyToy));
            Assert.That(t.Turn, Is.EqualTo(1));
            t.Notify(With(f => { f.ToyInBag = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.BuyToy), "a later step's fact alone does not finish this one");
            t.Notify(With(f => { f.Bought = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.PlaceToy));
            t.Notify(With(f => { f.ToyInBag = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.OpenStats));
            t.Notify(With(f => { f.DetailOnBagToy = true; f.DetailOpen = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.ReadStats));
            t.Notify(With(f => { f.DetailOpen = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.ReadStats), "reading until the panel is closed");
            t.Notify(Prepare);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.BagTotals));
            t.Notify(Prepare);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.BagTotals), "the totals wait for a tap");
            t.Notify(With(f => { f.Tapped = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.PressBattle));
            t.Notify(new TutorialFacts { Phase = RunPhase.Battle });
            Assert.That(t.Step, Is.EqualTo(TutorialStep.WatchBattle));
            t.Notify(new TutorialFacts { Phase = RunPhase.Battle });
            Assert.That(t.Step, Is.EqualTo(TutorialStep.WatchBattle));
            t.Notify(Prepare);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.BuyTwin));
            Assert.That(t.Turn, Is.EqualTo(2));
            t.Notify(With(f => { f.Bought = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.MergeTwin));
            t.Notify(Prepare);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.MergeTwin));
            t.Notify(With(f => { f.Merged = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.PressBattle2));
            Assert.That(finished, Is.EqualTo(0));
            t.Notify(new TutorialFacts { Phase = RunPhase.Battle });
            Assert.That(t.IsDone, Is.True);
            Assert.That(finished, Is.EqualTo(1));
        }

        [Test]
        public void OneStepPerCall()
        {
            var t = new TutorialFlow();
            t.Notify(With(f => { f.Bought = true; f.ToyInBag = true; f.DetailOnBagToy = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.PlaceToy), "the next step reads its own facts next frame");
        }

        [Test]
        public void NothingToBuy_PassesTheBuyingSteps()
        {
            var t = new TutorialFlow();
            t.Notify(With(f => { f.CannotBuy = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.OpenStats), "no coins or no room: straight to the stats");
            var u = new TutorialFlow();
            u.Notify(new TutorialFacts { Phase = RunPhase.Battle });
            u.Notify(Prepare);
            u.Notify(With(f => { f.CannotBuy = true; return f; }));
            Assert.That(u.Step, Is.EqualTo(TutorialStep.PressBattle2));
        }

        [Test]
        public void EarlyBattle_JumpsToTheNextTurn_AndEndsInTurnTwo()
        {
            var t = new TutorialFlow();
            t.Notify(new TutorialFacts { Phase = RunPhase.Battle });
            Assert.That(t.Step, Is.EqualTo(TutorialStep.WatchBattle));
            t.Notify(Prepare);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.BuyTwin));
            t.Notify(new TutorialFacts { Phase = RunPhase.Battle });
            Assert.That(t.IsDone, Is.True);
        }

        [TestCase(RunPhase.Victory)]
        [TestCase(RunPhase.Defeat)]
        public void FinishedRun_EndsIt(RunPhase phase)
        {
            var t = new TutorialFlow();
            t.Notify(new TutorialFacts { Phase = RunPhase.Battle });
            t.Notify(new TutorialFacts { Phase = phase });
            Assert.That(t.IsDone, Is.True);
        }

        [Test]
        public void Skip_FinishesOnce_AndNeverRegresses()
        {
            var t = new TutorialFlow();
            int finished = 0;
            t.Finished += () => finished++;
            t.Skip();
            t.Skip();
            t.Notify(With(f => { f.Bought = true; return f; }));
            Assert.That(t.Step, Is.EqualTo(TutorialStep.Done));
            Assert.That(finished, Is.EqualTo(1));
        }
    }
}
