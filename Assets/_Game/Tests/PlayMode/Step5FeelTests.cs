using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M35 (step 5): press feedback, popups springing in, the Victory reveal, haptics and the wave finale.</summary>
    public class Step5FeelTests
    {
        RunScreen _run;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Juice.ReduceMotion = false;
            Haptics.Reset();
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown()
        {
            Juice.ReduceMotion = false;
            Haptics.Reset();
            SettingsTests.ClearPrefs();
        }

        static PointerEventData Pointer() => new PointerEventData(EventSystem.current);

        [UnityTest]
        public IEnumerator Buttons_DipWhilePressed_SpringBackToTheirScale()
        {
            Assert.That(_run.BattleButton.GetComponent<PressFeel>(), Is.Not.Null, "every factory button has the press feel");
            var b = StillButton(); // M55: BATTLE breathes, so the press is checked on a button that keeps still
            var rt = (RectTransform)b.transform;
            var rest = b.transform.localScale;
            var restPos = rt.anchoredPosition;
            var centre = rt.TransformPoint(rt.rect.center);
            ExecuteEvents.Execute(b.gameObject, Pointer(), ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(b.transform.localScale.x, Is.EqualTo(rest.x * PressFeel.Pressed).Within(0.01f), "dipped");
            Assert.That((rt.TransformPoint(rt.rect.center) - centre).magnitude, Is.LessThan(0.01f), "M55: about its middle");
            Assert.That(b.GetComponent<PressFeel>().FlashAlpha, Is.GreaterThan(0.3f), "M55: its face flashes white");
            ExecuteEvents.Execute(b.gameObject, Pointer(), ExecuteEvents.pointerUpHandler);
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.That(b.transform.localScale, Is.EqualTo(rest), "back exactly");
            Assert.That((rt.anchoredPosition - restPos).magnitude, Is.LessThan(0.01f), "and in place"); // float rounding
            Assert.That(b.GetComponent<PressFeel>().FlashAlpha, Is.EqualTo(0f), "the flash is gone");

            Juice.ReduceMotion = true;
            ExecuteEvents.Execute(b.gameObject, Pointer(), ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(b.transform.localScale, Is.EqualTo(rest), "Reduce Motion: no dip");
            ExecuteEvents.Execute(b.gameObject, Pointer(), ExecuteEvents.pointerUpHandler);
            Object.Destroy(b.gameObject);
        }

        [UnityTest]
        public IEnumerator M56_SettingsClose_ShrinksAway_ButIsClosedAtOnce()
        {
            yield return null;
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            _run.Settings.CloseButton.onClick.Invoke();
            Assert.That(_run.Settings.gameObject.activeSelf, Is.False, "closed at once: nothing waits for the effect");
            var ghost = _run.Settings.transform.parent.Find(_run.Settings.name + "Closing");
            Assert.That(ghost, Is.Not.Null, "a copy shrinks away on top");
            Assert.That(ghost.GetComponentInChildren<CanvasGroup>().blocksRaycasts, Is.False, "and takes no taps");
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(ghost.GetComponentInChildren<CanvasGroup>().alpha, Is.InRange(0.05f, 0.99f), "fading");
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(ghost == null, Is.True, "gone after the effect");

            Juice.ReduceMotion = true;
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            _run.Settings.CloseButton.onClick.Invoke();
            Assert.That(_run.Settings.transform.parent.Find(_run.Settings.name + "Closing"), Is.Null, "Reduce Motion: just closes");
            Juice.ReduceMotion = false;
        }

        [UnityTest]
        public IEnumerator M56_QuitAndResult_ShrinkAway_ButCloseAtOnce()
        {
            yield return null;
            _run.QuitPopup.Show();
            yield return new WaitForSecondsRealtime(0.4f);
            _run.QuitPopup.Hide();
            Assert.That(_run.QuitPopup.gameObject.activeSelf, Is.False);
            Assert.That(_run.QuitPopup.transform.parent.Find(_run.QuitPopup.name + "Closing"), Is.Not.Null, "Quit shrinks away");

            _run.Result.Show(new ResultInfo { Won = true, Title = "Victory", Wave = 5, WaveCount = 5, Stars = 3, Coins = 40, Kills = 30 });
            yield return new WaitForSecondsRealtime(0.4f);
            _run.Result.Hide();
            Assert.That(_run.Result.gameObject.activeSelf, Is.False);
            var ghost = _run.Result.transform.parent.Find(_run.Result.name + "Closing");
            Assert.That(ghost, Is.Not.Null, "Victory shrinks away");
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.That(ghost == null, Is.True, "and is gone");
        }

        Button StillButton()
        {
            var b = ResultPanel.PillButton(_run.BattleButton.transform.parent, "PressProbe", "TEST", "button-green", () => { }, out _);
            UiFactory.Place((RectTransform)b.transform, 40f, 40f, 300f, 110f);
            return b;
        }

        [UnityTest]
        public IEnumerator M55_BattleButton_Breathes_AboutItsMiddle_WhileReady()
        {
            yield return null;
            var rt = (RectTransform)_run.BattleButton.transform;
            Assume.That(_run.BattleButton.interactable, Is.True);
            var centre = rt.TransformPoint(rt.rect.center);
            float lo = 9f, hi = 0f;
            for (float t = 0f; t < RunScreen.BreathPeriod; t += Time.unscaledDeltaTime)
            {
                yield return null;
                lo = Mathf.Min(lo, rt.localScale.x); hi = Mathf.Max(hi, rt.localScale.x);
                Assert.That((rt.TransformPoint(rt.rect.center) - centre).magnitude, Is.LessThan(0.5f), "its middle stays put");
            }
            Assert.That(hi - lo, Is.GreaterThan(0.04f), "it breathes");
        }

        [UnityTest]
        public IEnumerator Popups_SpringIn_DimFadesIn_ClicksStillWork()
        {
            var q = _run.QuitPopup;
            q.Show();
            var panel = (RectTransform)q.transform.Find("Panel");
            var dim = q.GetComponent<Image>();
            yield return null;
            Assert.That(dim.color.a, Is.LessThan(0.5f), "the dim fades in");
            Assert.That(panel.localScale.x, Is.LessThan(0.99f), "the panel springs in");
            q.StayButton.onClick.Invoke(); // a tap mid-animation is not swallowed
            Assert.That(q.gameObject.activeSelf, Is.False);

            _run.Settings.Show(null, battle: true);
            var sp = (RectTransform)_run.Settings.transform.Find("Panel");
            float rest = sp.localScale.x;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(_run.Settings.GetComponent<Image>().color.a, Is.EqualTo(0.55f).Within(0.01f));
            Assert.That(sp.localScale.x, Is.GreaterThanOrEqualTo(rest * 0.999f), "settled at its own (fit) scale");
            _run.Settings.HideSilently();

            Juice.ReduceMotion = true;
            q.Show();
            Assert.That(dim.color.a, Is.EqualTo(0.55f).Within(0.01f), "Reduce Motion: at once");
            q.Hide();
        }

        [UnityTest]
        public IEnumerator Screens_FadeIn()
        {
            _run.LevelMap.Show();
            var cg = _run.LevelMap.GetComponent<CanvasGroup>();
            Assert.That(cg, Is.Not.Null);
            yield return null;
            Assert.That(cg.alpha, Is.LessThan(1f));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(cg.alpha, Is.EqualTo(1f));
            _run.LevelMap.Hide();
        }

        [UnityTest]
        public IEnumerator Victory_StarsPopInTurn_NumbersCountUp()
        {
            var r = _run.Result;
            r.Show(new ResultInfo { Won = true, Title = "Victory", Wave = 5, WaveCount = 5, Stars = 3, Coins = 40, Kills = 30 });
            yield return null;
            Assert.That(r.Revealing, Is.True);
            Assert.That(r.StarLit(0), Is.False, "stars wait their turn: the empty slot shows");
            Assert.That(r.ShownReward(0), Is.EqualTo("+0"), "coins count up from zero");
            yield return new WaitForSecondsRealtime(RewardReveal.StarStart(1) + 0.05f);
            Assert.That(r.StarLit(0), Is.True);
            Assert.That(r.StarScaleOf(0), Is.GreaterThan(0.95f), "the first has landed");
            Assert.That(r.StarLit(2), Is.False, "the third is still to come");
            r.FinishReveal();
            Assert.That(r.Revealing, Is.False);
            for (int i = 0; i < 3; i++) { Assert.That(r.StarLit(i), Is.True); Assert.That(r.StarScaleOf(i), Is.EqualTo(1f)); }
            Assert.That(r.ShownReward(0), Is.EqualTo("+40"));
            Assert.That(r.ShownReward(1), Is.EqualTo("30"));
            Assert.That(Haptics.Last, Is.EqualTo(HapticKind.Heavy), "victory buzzes");
            r.Hide();
        }

        [UnityTest]
        public IEnumerator WaveFinale_OnTheClearingKill_Once()
        {
            var f = _boot.Flow;
            _run.BattleButton.onClick.Invoke(); // the starter bag clears wave 1's slimes
            yield return null;
            int before = _run.Battle.FinaleCount;
            bool lastWasKill = false;
            for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++)
            {
                int midway = _run.Battle.FinaleCount;
                _run.StepTicks(1);
                if (f.Phase == RunPhase.Battle) Assert.That(_run.Battle.FinaleCount, Is.EqualTo(midway), "no finale while enemies remain");
                else
                    for (int k = 0; k < f.Battle.EventCount; k++)
                        if (f.Battle.Event(k).Type == CombatEventType.Kill) lastWasKill = true;
            }
            Assert.That(f.Phase, Is.EqualTo(RunPhase.Prepare), "wave 1 cleared");
            Assert.That(_run.ClearHolding, Is.True, "the field stays up for a beat");
            Assert.That(_run.Battle.gameObject.activeSelf, Is.True);
            Assert.That(_run.BattleButton.gameObject.activeSelf, Is.False, "the dock waits");
            Assert.That(_run.ClearBanner.gameObject.activeSelf, Is.True, "Wave cleared! over the field");
            yield return null;
            Assert.That(_run.ThreatText.gameObject.activeSelf, Is.False, "no shop text over the field's beat");
            yield return new WaitForSecondsRealtime(RunScreen.ClearHold + 0.1f);
            Assert.That(_run.ClearHolding, Is.False);
            Assert.That(_run.BattleButton.gameObject.activeSelf, Is.True, "then the dock slides in");
            Assert.That(_run.Battle.gameObject.activeSelf, Is.False);
            Assume.That(lastWasKill, "the wave ended on a kill (not a leak)");
            Assert.That(_run.Battle.FinaleCount, Is.EqualTo(before + 1), "one finale, on the last kill");
            Assert.That(Haptics.Last, Is.EqualTo(HapticKind.Heavy));
        }

        IEnumerator ClearWave1()
        {
            _boot.Flow.Run.Hp = 100000;
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.1f);
            _run.BattleButton.onClick.Invoke();
            yield return null;
            for (int i = 0; i < 60 * 180 && _boot.Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(_run.ClearHolding, Is.True);
        }

        // Review M35: leaving the field during its beat ends the beat first — nothing of it lands over Home later.
        [UnityTest]
        public IEnumerator ClearHold_HomeDuringTheBeat_EndsIt_NothingLandsOverHome()
        {
            yield return ClearWave1();
            _run.ShowHome();
            Assert.That(_run.ClearHolding, Is.False);
            yield return new WaitForSecondsRealtime(RunScreen.ClearHold + 0.2f);
            Assert.That(_run.Home.transform.GetSiblingIndex(), Is.GreaterThan(_run.ClearBanner.transform.GetSiblingIndex()), "Home stays on top");
        }

        // Review M35: a battle started during the beat is set up once, and the beat does not replay over it.
        [UnityTest]
        public IEnumerator ClearHold_BattleStartedDuringTheBeat_IsNotSetUpTwice()
        {
            yield return ClearWave1();
            Assert.That(_boot.Flow.StartBattle(), Is.True);
            Assert.That(_run.ClearHolding, Is.False, "the beat ends when the next phase arrives");
            int before = _run.BattleBegins;
            yield return new WaitForSecondsRealtime(RunScreen.ClearHold + 0.2f);
            Assert.That(_run.BattleBegins, Is.EqualTo(before), "no second set-up");
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Battle));
        }

        // Review M35: a press on a card whose pop is still running does not leave it shrunk.
        [UnityTest]
        public IEnumerator Press_DuringAScaleTween_EndsAtFullSize()
        {
            var b = StillButton();
            var rt = (RectTransform)b.transform;
            var tw = b.GetComponentInParent<Tweener>();
            Assume.That(tw, Is.Not.Null);
            tw.Scale(rt, 0.6f, 1f, 0.2f, Ease.OutBack);
            yield return null;
            ExecuteEvents.Execute(b.gameObject, Pointer(), ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(b.gameObject, Pointer(), ExecuteEvents.pointerUpHandler);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(rt.localScale.x, Is.EqualTo(1f).Within(0.001f));
            Object.Destroy(b.gameObject);
        }

        // M36 (user): the coins land in the wallet first, then the next wave's enemies are shown — not both at once.
        [UnityTest]
        public IEnumerator NextWavePreview_WaitsForTheCoinsToLand()
        {
            yield return ClearWave1();
            Assume.That(_run.Coins.Flying, Is.True, "wave 1 pays coins");
            Assert.That(_run.WavePanel.Expanded, Is.False, "wave 1's preview was closed");
            bool sawOverlap = false;
            float t = 0f;
            while (t < 4f && !_run.WavePanel.Expanded)
            {
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            Assert.That(_run.WavePanel.Expanded, Is.True, "the preview does open");
            if (_run.Coins.Flying) sawOverlap = true;
            Assert.That(sawOverlap, Is.False, "no coins still flying when the preview opens");
        }
    }
}
