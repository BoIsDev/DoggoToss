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
    /// <summary>M52 (user): the turn-by-turn tutorial on the first run.</summary>
    public class TutorialTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        TutorialOverlay T => _run.Tutorial;

        IEnumerator Load()
        {
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ClearPrefs();
            yield return Load();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        IEnumerator ClosePopup()
        {
            // A wave's popup opens after the coins have flown in: wait for it, like a player would.
            for (float t = 0f; !_run.WavePanel.Expanded && t < 5f; t += Time.unscaledDeltaTime) yield return null;
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.1f);
            yield return null;
        }

        Vector2 ScreenCenter(RectTransform rt)
        {
            var cam = _screen.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        /// <summary>Drags a stash toy so that its anchor lands on <paramref name="cell"/> (or onto the toy there).</summary>
        void DragTo(int uid, Cell cell)
        {
            var drag = _screen.GetComponent<DragController>();
            var canvas = _screen.GetComponentInParent<Canvas>().rootCanvas;
            var finger = ScreenCenter((RectTransform)_screen.Backpack.transform.Find($"Cell{cell.X}{cell.Y}"))
                         - new Vector2(0f, DragController.LiftCells * _screen.Backpack.Cell * canvas.scaleFactor);
            drag.Begin(uid, 0, ScreenCenter(_screen.ViewOf(uid).FirstTile));
            drag.Move(0, finger);
            drag.End(0, finger);
        }

        /// <summary>Turn 1 up to BATTLE, as the hints ask.</summary>
        IEnumerator PlayTurnOne()
        {
            yield return ClosePopup();
            _run.Shop.CardButton(T.TargetCard).onClick.Invoke();
            yield return null;
            yield return null;
            DragTo(T.ToyUid, T.TargetSpot);
            yield return null;
            yield return null;
            _screen.GetComponent<DragController>().Tap(T.ToyUid);
            yield return null;
            yield return null;
            _screen.Detail.CloseButton.onClick.Invoke();
            yield return null;
            yield return null;
            T.transform.Find("Catch").GetComponent<PointerRelay>().Down();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaitsUnderTheWavePopup_ThenShows()
        {
            // The bug the playtest found: the hint asked for the bag while the WAVE 1 popup covered it.
            Assert.That(T.IsShown, Is.True);
            Assert.That(_run.WavePanel.Expanded, Is.True);
            Assert.That(T.Visible, Is.False, "nothing of the tutorial over the wave popup");
            yield return ClosePopup();
            Assert.That(T.Visible, Is.True);
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BuyToy));
        }

        [UnityTest]
        public IEnumerator TurnOne_Buy_Place_Stats_Totals_Battle()
        {
            yield return ClosePopup();
            var shop = _boot.Flow.Shop;
            Assert.That(shop.Cards[T.TargetCard].Item.Id, Is.EqualTo("frisbee"), "a new kind of toy: the bag already holds Tennis and Bone");
            Assert.That(T.Text, Does.Contain("Frisbee"));
            _run.Shop.CardButton(T.TargetCard).onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.PlaceToy));
            var toy = _screen.Run.Stash.Items.First(i => i.Uid == T.ToyUid);
            Assert.That(toy.Def.Id, Is.EqualTo("frisbee"));
            Assert.That(_screen.Run.Bag.CanPlace(toy.Def, T.TargetSpot), Is.True, "the paw shows a spot it fits");
            Assert.That(T.Paw.gameObject.activeSelf, Is.True);
            DragTo(T.ToyUid, T.TargetSpot);
            yield return null;
            yield return null;
            Assert.That(_screen.Run.Bag.Get(toy.Uid), Is.Not.Null);
            Assert.That(T.Step, Is.EqualTo(TutorialStep.OpenStats));
            _screen.GetComponent<DragController>().Tap(toy.Uid);
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.ReadStats));
            Assert.That(T.Text, Does.Contain("damage"));
            _screen.Detail.CloseButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BagTotals));
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BagTotals), "waits for a tap");
            T.transform.Find("Catch").GetComponent<PointerRelay>().Down();
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.PressBattle));
            _run.BattleButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.WatchBattle));
            Assert.That(T.Visible, Is.True, "one line about the battle");
            Assert.That(T.Hole.width, Is.EqualTo(0f), "nothing blocks the battle");
            Assert.That(PlayerPrefs.GetInt(GameSettings.TutorialDoneKey, 0), Is.EqualTo(0), "not done before turn 2");
        }

        [UnityTest]
        public IEnumerator TurnTwo_BuyTheTwin_Merge_Battle_ThenDone()
        {
            yield return PlayTurnOne();
            Assert.That(T.Step, Is.EqualTo(TutorialStep.PressBattle));
            _boot.Flow.Run.Hp = 100000;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            for (int i = 0; i < 60 * 180 && _boot.Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return new WaitForSecondsRealtime(RunScreen.ClearHold + 0.3f);
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(_boot.Flow.Wave, Is.EqualTo(2));
            Assert.That(T.Visible, Is.False, "waits for the WAVE 2 popup");
            yield return ClosePopup();
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BuyTwin));
            var card = _boot.Flow.Shop.Cards[T.TargetCard];
            var twin = _screen.Run.Bag.Get(T.TwinUid);
            Assert.That(twin, Is.Not.Null);
            Assert.That(card.Item, Is.EqualTo(twin.Def), "the shop sells the twin of a bag toy");
            Assert.That(card.Level, Is.EqualTo(1));
            _run.Shop.CardButton(T.TargetCard).onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.MergeTwin));
            _screen.Run.Bag.TryGetAnchor(T.TwinUid, out var at);
            DragTo(T.ToyUid, at);
            yield return null;
            yield return null;
            Assert.That(_screen.Run.Bag.Items.Any(i => i.Def == twin.Def && i.Level == 2), Is.True, "merged into level 2");
            Assert.That(T.Step, Is.EqualTo(TutorialStep.PressBattle2));
            Assert.That(_screen.LevelUpShowing, Is.True);
            Assert.That(T.Visible, Is.False, "M58: the merge's label shows on a clear screen first");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(T.Visible, Is.True, "then the last hint");
            _run.BattleButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(T.IsShown, Is.False);
            Assert.That(PlayerPrefs.GetInt(GameSettings.TutorialDoneKey, 0), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator OnlyTheHoleTakesTouches()
        {
            yield return ClosePopup();
            var hole = T.Hole;
            Assert.That(hole.width, Is.GreaterThan(0f));
            var dim0 = T.transform.Find("Dim0").GetComponent<UnityEngine.UI.Image>();
            Assert.That(dim0.color.a, Is.GreaterThan(0.4f), "the screen around the hole is dimmed");
            Assert.That(dim0.gameObject.activeInHierarchy && dim0.enabled, Is.True);
            Assert.That(dim0.rectTransform.sizeDelta.y, Is.GreaterThan(100f), $"dim0 rect {dim0.rectTransform.anchoredPosition} {dim0.rectTransform.sizeDelta}; tutorial index {T.transform.GetSiblingIndex()} of {T.transform.parent.childCount}");
            // The four dims cover everything but the hole.
            foreach (var name in new[] { "Dim0", "Dim1", "Dim2", "Dim3" })
            {
                var img = T.transform.Find(name).GetComponent<UnityEngine.UI.Image>();
                Assert.That(img.raycastTarget, Is.True);
                var rt = img.rectTransform;
                var r = new Rect(rt.anchoredPosition.x, -rt.anchoredPosition.y, rt.sizeDelta.x, rt.sizeDelta.y);
                var inner = Rect.MinMaxRect(hole.xMin + 1f, hole.yMin + 1f, hole.xMax - 1f, hole.yMax - 1f);
                Assert.That(r.Overlaps(inner), Is.False, $"{name} leaves the hole open");
            }
            var bubble = T.Bubble;
            var b = new Rect(bubble.anchoredPosition.x, -bubble.anchoredPosition.y, bubble.sizeDelta.x, bubble.sizeDelta.y);
            Assert.That(b.Overlaps(hole), Is.False, "the bubble never covers the hole");
        }

        static Rect Box(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        void AssertInFront(string when) =>
            Assert.That(T.transform.GetSiblingIndex(), Is.EqualTo(T.transform.parent.childCount - 1), when + ": nothing of the run is drawn over the tutorial");

        [UnityTest]
        public IEnumerator M58_StaysOverTheWaveBadgeAndTheStatsPanel()
        {
            yield return ClosePopup();
            AssertInFront("buying"); // the wave popup's badge used to stay bright on the dim
            _run.Shop.CardButton(T.TargetCard).onClick.Invoke();
            yield return null;
            yield return null;
            DragTo(T.ToyUid, T.TargetSpot);
            yield return null;
            yield return null;
            AssertInFront("after a drag");
            _screen.GetComponent<DragController>().Tap(T.ToyUid);
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.ReadStats));
            AssertInFront("reading stats"); // the panel used to hide the paw
            var close = Box((RectTransform)_screen.Detail.CloseButton.transform);
            var paw = Box(T.Paw);
            Assert.That(paw.center.x, Is.EqualTo(close.center.x).Within(close.width * 0.5f));
            Assert.That(paw.yMin, Is.GreaterThan(close.center.y), "it points at the ✕ without covering it");
        }

        [UnityTest]
        public IEnumerator M58_WhileDragging_TheHintIsClearOfTheToys_AndTheFrameMarksTheSpot()
        {
            yield return ClosePopup();
            _run.Shop.CardButton(T.TargetCard).onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            var drag = _screen.GetComponent<DragController>();
            var p = ScreenCenter(_screen.ViewOf(T.ToyUid).FirstTile);
            var bubbleAt = T.Bubble.anchoredPosition;
            drag.Begin(T.ToyUid, 0, p);
            drag.Move(0, p + new Vector2(0f, 60f));
            yield return null;
            var hole = T.Hole;
            drag.Move(0, p + new Vector2(80f, 160f));
            yield return null;
            Assert.That(T.Hole, Is.EqualTo(hole), "the frame marks the spot, it does not follow the hand");
            Assert.That(T.Bubble.anchoredPosition, Is.EqualTo(bubbleAt), "the hint stays put");
            Assert.That(T.Paw.gameObject.activeSelf, Is.False);
            foreach (var i in _screen.Run.Bag.Items)
                Assert.That(Box(T.Bubble).Overlaps(Box(_screen.ViewOf(i.Uid).Rect)), Is.False, i.Def.Id + " over the hint");
            drag.Cancel();
        }

        [UnityTest]
        public IEnumerator M58_TheDimCoversTheBandsOutsideTheSafeArea()
        {
            yield return ClosePopup();
            var stage = Box((RectTransform)T.transform);
            var top = Box((RectTransform)T.transform.Find("Dim0"));
            var bottom = Box((RectTransform)T.transform.Find("Dim1"));
            Assert.That(top.yMax, Is.GreaterThan(stage.yMax));
            Assert.That(bottom.yMin, Is.LessThan(stage.yMin));
            Assert.That(top.xMin, Is.LessThan(stage.xMin));
            Assert.That(top.xMax, Is.GreaterThan(stage.xMax));
        }

        [UnityTest]
        public IEnumerator Skip_HidesAndNeverReturns()
        {
            T.SkipButton.onClick.Invoke();
            yield return null;
            Assert.That(T.IsShown, Is.False);
            _boot.NewRun();
            yield return null;
            Assert.That(T.IsShown, Is.False);
            yield return Load();
            Assert.That(T.IsShown, Is.False, "remembered");
        }

        [UnityTest]
        public IEnumerator ReplayTutorial_StartsAgain()
        {
            T.SkipButton.onClick.Invoke();
            yield return null;
            _run.Hud.SettingsButton.onClick.Invoke();
            _run.Settings.ReplayTutorial.onClick.Invoke();
            yield return null;
            Assert.That(_run.Settings.gameObject.activeSelf, Is.False);
            Assert.That(T.IsShown, Is.True);
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BuyToy));
        }

        [UnityTest]
        public IEnumerator NoCoins_GoesStraightToTheStats()
        {
            yield return ClosePopup();
            T.SkipButton.onClick.Invoke();
            _boot.Flow.Run.Coins = 0;
            _run.RefreshPrepareForTests();
            _run.Hud.SettingsButton.onClick.Invoke();
            _run.Settings.ReplayTutorial.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.OpenStats), "no hint the player cannot follow");
        }

        [UnityTest]
        public IEnumerator ReplayTutorial_OnlyWhilePreparing()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Hud.SettingsButton.onClick.Invoke();
            Assert.That(_run.Settings.ReplayTutorial.interactable, Is.False);
            _run.Settings.CloseButton.onClick.Invoke();
        }
    }
}
