using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode.Playtest
{
    /// <summary>M35 (step 5): frames over time of each new feel — press, popup, wave finale, victory reveal. Explicit.</summary>
    [Explicit("evidence capture")]
    public class FeelStrip
    {
        [UnityTest]
        public IEnumerator CaptureFeel()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m35-feel");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(1f);

            // 1) Press: BATTLE dips while held and springs back.
            var b = run.BattleButton.gameObject;
            var pe = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(b, pe, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(0.1f);
            bot.Screenshot("press-held");
            ExecuteEvents.Execute(b, pe, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSecondsRealtime(0.09f);
            bot.Screenshot("press-spring");
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("press-rest");

            // 2) Popup: Settings springs in, the dim fades in.
            run.Hud.SettingsButton.onClick.Invoke();
            foreach (float at in new[] { 0.03f, 0.08f, 0.16f, 0.4f })
            {
                yield return new WaitForSecondsRealtime(at);
                bot.Screenshot($"popup-{Mathf.RoundToInt(at * 1000)}ms");
            }
            run.Settings.CloseButton.onClick.Invoke();
            yield return null;

            // 3) Wave finale: the last kill, then the field holds with "Wave cleared!" and the coins flying home.
            boot.Flow.Run.Hp = 100000;
            run.BattleButton.onClick.Invoke();
            yield return null;
            for (int i = 0; i < 60 * 180 && boot.Flow.Phase == RunPhase.Battle; i++) run.StepTicks(1);
            bot.Screenshot("finale-0ms");
            float t = 0f;
            foreach (float at in new[] { 0.3f, 0.75f, 1.1f, 1.4f, 1.9f })
            {
                yield return new WaitForSecondsRealtime(at - t);
                t = at;
                bot.Screenshot($"finale-{Mathf.RoundToInt(at * 1000)}ms");
            }

            // 4) Victory: stars in turn, numbers counting up.
            run.Result.Show(new ResultInfo { Won = true, Title = "Victory", Wave = 5, WaveCount = 5, Stars = 3, Coins = 48, Kills = 63, Leaks = 2 });
            t = 0f;
            foreach (float at in new[] { 0.15f, 0.4f, 0.65f, 0.9f, 1.4f })
            {
                yield return new WaitForSecondsRealtime(at - t);
                t = at;
                bot.Screenshot($"victory-{Mathf.RoundToInt(at * 1000)}ms");
            }
            bot.SaveLog();
        }
    }
}
