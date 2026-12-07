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
    public class TutorialTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;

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

        Vector2 ScreenCenter(RectTransform rt)
        {
            var cam = _screen.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        void DragWaterIntoBag()
        {
            var drag = _screen.GetComponent<DragController>();
            var canvas = _screen.GetComponentInParent<Canvas>().rootCanvas;
            int water = _screen.Run.Stash.Items.First(i => i.Def.Id == "water-balloon").Uid;
            var finger = ScreenCenter((RectTransform)_screen.Backpack.transform.Find("Cell33"))
                         - new Vector2(0f, DragController.LiftCells * _screen.Backpack.Cell * canvas.scaleFactor);
            drag.Begin(water, 0, ScreenCenter(_screen.ViewOf(water).FirstTile));
            drag.Move(0, finger);
            drag.End(0, finger);
        }

        [UnityTest]
        public IEnumerator Tutorial_FirstRun_ThreeSteps()
        {
            var t = _run.Tutorial;
            Assert.That(t.IsShown, Is.True);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.DragWater));
            Assert.That(t.Text, Does.Contain("Water"));
            DragWaterIntoBag();
            yield return null;
            Assert.That(t.Step, Is.EqualTo(TutorialStep.OpenShopCard));
            _run.Shop.CardButton(0).onClick.Invoke();
            yield return null;
            Assert.That(t.Step, Is.EqualTo(TutorialStep.PressBattle));
            Assert.That(t.Text, Does.Contain("Battle"));
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(t.IsShown, Is.False);
            Assert.That(PlayerPrefs.GetInt(GameSettings.TutorialDoneKey, 0), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator BagItemDetail_DoesNotCountAsShop()
        {
            DragWaterIntoBag();
            yield return null;
            _screen.GetComponent<DragController>().Tap(_screen.Run.Bag.Items.First().Uid);
            yield return null;
            Assert.That(_run.Tutorial.Step, Is.EqualTo(TutorialStep.OpenShopCard));
        }

        [UnityTest]
        public IEnumerator Skip_HidesAndNeverReturns()
        {
            _run.Tutorial.SkipButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Tutorial.IsShown, Is.False);
            _boot.NewRun();
            yield return null;
            Assert.That(_run.Tutorial.IsShown, Is.False);
        }

        [UnityTest]
        public IEnumerator TutorialDone_NotShownOnNextRun()
        {
            _run.Tutorial.SkipButton.onClick.Invoke();
            yield return Load();
            Assert.That(_run.Tutorial.IsShown, Is.False);
        }

        [UnityTest]
        public IEnumerator ReplayTutorial_ShowsAgain()
        {
            _run.Tutorial.SkipButton.onClick.Invoke();
            yield return null;
            _run.Hud.SettingsButton.onClick.Invoke();
            _run.Settings.ReplayTutorial.onClick.Invoke();
            yield return null;
            Assert.That(_run.Settings.gameObject.activeSelf, Is.False);
            Assert.That(_run.Tutorial.IsShown, Is.True);
            Assert.That(_run.Tutorial.Step, Is.EqualTo(TutorialStep.DragWater));
        }
    
        [UnityTest]
        public IEnumerator Highlight_FramesTheTarget()
        {
            DragWaterIntoBag();
            yield return null;
            _run.Shop.CardButton(0).onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(_run.Tutorial.Step, Is.EqualTo(TutorialStep.PressBattle));
            var target = (RectTransform)_run.BattleButton.transform;
            var top = (RectTransform)_run.Tutorial.transform.Find("Edge0");
            var t = new Vector3[4];
            var e = new Vector3[4];
            target.GetWorldCorners(t);
            top.GetWorldCorners(e);
            float tol = (t[2].x - t[0].x) * 0.05f;
            Assert.That(e[0].x, Is.LessThanOrEqualTo(t[0].x + tol), "frame starts at the target's left");
            Assert.That(e[2].x, Is.GreaterThanOrEqualTo(t[2].x - tol), "frame reaches the target's right");
            Assert.That(e[0].y, Is.EqualTo(t[1].y).Within(tol), "top edge sits on the target's top");
        }
    }
}
