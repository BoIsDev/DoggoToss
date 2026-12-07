using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    public class PrepareJuiceTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        Tweener _tweens;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Juice.ReduceMotion = false;
            SettingsTests.ResetPrefs(tutorialDone: true); // never inherit the developer's saved settings
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _tweens = Object.FindFirstObjectByType<Tweener>();
        }

        [TearDown]
        public void TearDown() => Juice.ReduceMotion = false;

        Dictionary<int, Vector2> BagPositions()
        {
            var d = new Dictionary<int, Vector2>();
            foreach (var item in _boot.Flow.Run.Bag.Items) d[item.Uid] = _screen.ViewOf(item.Uid).Rect.anchoredPosition;
            return d;
        }

        [UnityTest]
        public IEnumerator BattleStart_SlidesBag_ThenSettles()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_tweens.ActiveCount, Is.GreaterThan(0), "phase change slides");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_tweens.ActiveCount, Is.EqualTo(0));
            var settled = BagPositions();
            _screen.Relayout();
            Assert.That(BagPositions(), Is.EqualTo(settled), "slide ends exactly at the layout target");
        }

        [UnityTest]
        public IEnumerator PhaseChange_MidTween_EndsAtTarget()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _boot.NewRun(); // Play again while the slide is still running
            yield return null;
            _tweens.CompleteAll();
            var afterTweens = BagPositions();
            var backpack = _screen.Backpack.Rect.anchoredPosition;
            _screen.Relayout();
            Assert.That(BagPositions(), Is.EqualTo(afterTweens), "no item stuck mid-way or pushed by a stale tween");
            Assert.That(_screen.Backpack.Rect.anchoredPosition, Is.EqualTo(backpack));
            foreach (var item in _boot.Flow.Run.Bag.Items)
                Assert.That(_screen.ViewOf(item.Uid).Rect.localScale, Is.EqualTo(Vector3.one));
        }

        [UnityTest]
        public IEnumerator ReduceMotion_PhaseChangeIsInstant()
        {
            Juice.ReduceMotion = true;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_tweens.ActiveCount, Is.EqualTo(0));
        }
    

        int Uid(string id) => _screen.Run.Bag.Items.Concat(_screen.Run.Stash.Items).First(i => i.Def.Id == id).Uid;

        Vector2 ScreenCenter(RectTransform rt)
        {
            var cam = _screen.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        [UnityTest]
        public IEnumerator NewStashItem_PopsIn()
        {
            var item = _screen.Service.AddToStash(_screen.Run.Balance.Item("tennis-ball"));
            yield return null;
            float early = _screen.ViewOf(item.Uid).Rect.localScale.x;
            yield return new WaitForSecondsRealtime(0.5f);
            float rest = _screen.ViewOf(item.Uid).Rect.localScale.x;
            Assert.That(early, Is.LessThan(rest * 0.97f), "bought item pops into its slot");
            Assert.That(_tweens.ActiveCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Merge_SquashesTarget_AndBursts()
        {
            var extra = _screen.Service.AddToStash(_screen.Run.Balance.Item("tennis-ball"));
            yield return new WaitForSecondsRealtime(0.5f);
            int target = _screen.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid;
            Assert.That(_screen.Service.Merge(extra.Uid, target).Ok, Is.True);
            yield return null;
            Assert.That(_screen.ViewOf(target).Rect.localScale.x, Is.Not.EqualTo(1f).Within(1e-3f), "squash");
            Assert.That(_screen.Particles.ActiveCount, Is.GreaterThan(0), "burst");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(_screen.ViewOf(target).Rect.localScale.x, Is.EqualTo(1f).Within(1e-4f));
        }

        [UnityTest]
        public IEnumerator ValidDrop_SnapsIntoPlace()
        {
            var drag = _screen.GetComponent<DragController>();
            var canvas = _screen.GetComponentInParent<Canvas>().rootCanvas;
            int water = Uid("water-balloon");
            var cell = ScreenCenter((RectTransform)_screen.Backpack.transform.Find("Cell33"));
            var finger = cell - new Vector2(0f, DragController.LiftCells * _screen.Backpack.Cell * canvas.scaleFactor);
            drag.Begin(water, 0, ScreenCenter(_screen.ViewOf(water).FirstTile));
            drag.Move(0, finger);
            drag.End(0, finger);
            yield return null;
            Assert.That(_tweens.ActiveCount, Is.GreaterThan(0), "snap animates");
            yield return new WaitForSecondsRealtime(0.4f);
            var settled = _screen.ViewOf(water).Rect.anchoredPosition;
            _screen.Relayout();
            Assert.That(_screen.ViewOf(water).Rect.anchoredPosition, Is.EqualTo(settled));
            Assert.That(_screen.ViewOf(water).Rect.localScale, Is.EqualTo(Vector3.one));
        }
    
        [UnityTest]
        public IEnumerator Buy_FlipsCardToSold()
        {
            _run.Shop.CardButton(0).onClick.Invoke();
            _screen.Detail.BuyButton.onClick.Invoke();
            yield return null;
            var card = (RectTransform)_run.Shop.CardButton(0).transform;
            Assert.That(_run.Shop.IsShownSold(0), Is.True);
            Assert.That(card.localScale.x, Is.LessThan(0.99f), "card flips");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(card.localScale.x, Is.EqualTo(1f).Within(1e-4f));
        }
    
        static Vector2 Center(RectTransform rt) => (Vector2)rt.TransformPoint(rt.rect.center);

        [UnityTest]
        public IEnumerator Pop_ScalesAroundCenter()
        {
            var item = _screen.Service.AddToStash(_screen.Run.Balance.Item("tennis-ball"));
            yield return null;
            var rt = _screen.ViewOf(item.Uid).Rect;
            var early = Center(rt);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Vector2.Distance(early, Center(rt)), Is.LessThan(0.01f), "pop must not drift toward a corner");
        }

        [UnityTest]
        public IEnumerator LongWavePreview_FitsItsBox()
        {
            var text = _run.PreviewText;
            text.text = "Next: Red Slime ×2, Monkey ×2, Chicken ×2, Bat ×3, Raccoon ×1, Turtle ×1, Boar ×1, Purple Slime ×1, Ice Cube ×2, Gorilla King ×1";
            var rt = text.rectTransform;
            rt.sizeDelta = new Vector2(1080f - 2f * LayoutMath.Margin, rt.sizeDelta.y); // phone portrait width
            yield return null;
            Canvas.ForceUpdateCanvases();
            var gen = text.cachedTextGenerator;
            var last = gen.lines[gen.lineCount - 1];
            float used = (gen.lines[0].topY - (last.topY - last.height)) / text.pixelsPerUnit;
            Assert.That(used, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 1f), "preview text overflows into the threat line");
        }
    
        [UnityTest]
        public IEnumerator DragDuringPop_FollowsFinger()
        {
            var item = _screen.Service.AddToStash(_screen.Run.Balance.Item("tennis-ball"));
            yield return null; // pop-in running
            var drag = _screen.GetComponent<DragController>();
            var start = ScreenCenter(_screen.ViewOf(item.Uid).FirstTile);
            drag.Begin(item.Uid, 0, start);
            drag.Move(0, start + new Vector2(0f, 200f));
            var held = _screen.ViewOf(item.Uid).Rect.anchoredPosition;
            yield return null;
            Assert.That(_screen.ViewOf(item.Uid).Rect.anchoredPosition, Is.EqualTo(held), "no tween drags the held piece");
            Assert.That(_screen.ViewOf(item.Uid).Rect.localScale.x, Is.EqualTo(1.1f).Within(1e-3f));
            drag.Cancel();
        }
    }
}
