using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    public class RunLoopTests
    {
        Bootstrap _boot;
        RunScreen _runScreen;
        PrepareScreen _screen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true); // never inherit the developer's saved settings
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _runScreen = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
        }

        RunFlow Flow => _boot.Flow;

        void AddStrongItems()
        {
            Flow.Run.Bag.Place(Flow.Run.CreateItem(Flow.Balance.Item("frisbee"), 4), new Cell(0, 2));
            Flow.Run.Bag.Place(Flow.Run.CreateItem(Flow.Balance.Item("frisbee"), 4), new Cell(2, 2));
            _screen.Refresh();
        }

        void FinishBattle()
        {
            for (int i = 0; i < 60 * 180 && Flow.Phase == RunPhase.Battle; i++) _runScreen.StepTicks(1);
            Assert.That(Flow.Phase, Is.Not.EqualTo(RunPhase.Battle));
        }

        [UnityTest]
        public IEnumerator BattleButton_DisabledWithoutAttackItem()
        {
            Assert.That(_runScreen.BattleButton.interactable, Is.True);
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            yield return null;
            Assert.That(_runScreen.BattleButton.interactable, Is.False);
        }

        [UnityTest]
        public IEnumerator StartBattle_HidesStashAndSupplies_ShowsField()
        {
            _runScreen.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Battle));
            Assert.That(_screen.StashRow.gameObject.activeSelf, Is.False);
            Assert.That(_screen.Supplies.gameObject.activeSelf, Is.False);
            Assert.That(_runScreen.Battle.gameObject.activeSelf, Is.True);
            Assert.That(_runScreen.BattleButton.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator WaveCleared_ReturnsToPrepare_WithReward()
        {
            AddStrongItems();
            _runScreen.BattleButton.onClick.Invoke();
            FinishBattle();
            _runScreen.FinishClearHold(); // M35: past the field's beat
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(Flow.Run.Coins, Is.EqualTo(32));
            Assert.That(_screen.StashRow.gameObject.activeSelf, Is.True);
            Assert.That(_runScreen.Battle.gameObject.activeSelf, Is.False);
            Assert.That(_runScreen.PreviewSummary, Does.Contain("Red Slime ×4")); // M53: level 1 wave 2 is slimes only
        }

        [UnityTest]
        public IEnumerator Defeat_ShowsResult_PlayAgainResets()
        {
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            Flow.Inventory.MoveToBag(Flow.Run.Stash.Get(0).Uid, new Cell(0, 0));
            Flow.Run.Hp = 1;
            _runScreen.BattleButton.onClick.Invoke();
            FinishBattle();
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            yield return new WaitForSecondsRealtime(0.9f); // M6: results open once the death dust has settled
            Assert.That(_runScreen.Result.gameObject.activeSelf, Is.True);
            Assert.That(_runScreen.Result.Title, Does.Contain("Defeat"));
            _runScreen.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(_boot.Flow.Run.Coins, Is.EqualTo(18));
            Assert.That(_boot.Flow.Run.Hp, Is.EqualTo(100));
            Assert.That(_runScreen.Result.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator Pause_StopsSim()
        {
            _runScreen.BattleButton.onClick.Invoke();
            yield return null;
            _runScreen.Paused = true;
            float t = Flow.Battle.Time;
            yield return new WaitForSecondsRealtime(0.3f); // real time: batchmode frames are far shorter than a tick
            Assert.That(Flow.Battle.Time, Is.EqualTo(t));
            _runScreen.Paused = false;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Flow.Battle.Time, Is.GreaterThan(t));
        }

        [UnityTest]
        public IEnumerator DragDisabled_DuringBattle()
        {
            _runScreen.BattleButton.onClick.Invoke();
            yield return null;
            var drag = _screen.GetComponent<DragController>();
            int uid = Flow.Run.Bag.Items.First().Uid;
            drag.Begin(uid, 0, Vector2.zero);
            Assert.That(drag.IsDragging, Is.False);
        }

        [UnityTest]
        public IEnumerator DragInProgress_WhenBattleStarts_IsCancelled_NoSell()
        {
            var drag = _screen.GetComponent<DragController>();
            int tennis = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid;
            var tile = _screen.ViewOf(tennis).FirstTile;
            var cam = _screen.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            var supplies = _screen.Supplies.Rect;
            Vector2 Center(RectTransform rt) => RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            drag.Begin(tennis, 0, Center(tile));
            drag.Move(0, Center(supplies));
            _runScreen.BattleButton.onClick.Invoke(); // second finger taps Battle mid-drag
            drag.End(0, Center(supplies));
            yield return null;
            Assert.That(Flow.Run.Bag.Get(tennis), Is.Not.Null, "item must not be sold during battle");
            Assert.That(Flow.Run.Coins, Is.EqualTo(18));
            Assert.That(drag.IsDragging, Is.False);
        }

        [UnityTest]
        public IEnumerator BattleView_ShowsEnemiesWhileFighting()
        {
            _runScreen.BattleButton.onClick.Invoke();
            _runScreen.StepTicks(60 * 4);
            yield return null;
            Assert.That(_runScreen.Battle.VisibleEnemyCount, Is.GreaterThan(0));
        }
    }
}
