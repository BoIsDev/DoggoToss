using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode.Playtest
{
    /// <summary>M37 (step 6): the rewarded-ad screens for review. Explicit.</summary>
    [Explicit("evidence capture")]
    public class AdsGallery
    {
        [UnityTest]
        public IEnumerator CaptureAds()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m63");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var flow = Object.FindFirstObjectByType<Bootstrap>().Flow;
            run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(0.6f);
            flow.Run.Coins = 0;
            run.RefreshPrepareForTests();
            yield return new WaitForSecondsRealtime(0.8f);
            bot.Screenshot("shop-broke-reroll-ad");
            run.Shop.RerollButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);
            bot.Screenshot("ad-playing");
            yield return new WaitForSecondsRealtime(FakeAds.Seconds);
            bot.Screenshot("shop-after-free-reroll");

            foreach (var uid in flow.Run.Bag.Items.Select(i => i.Uid).ToList()) flow.Inventory.Sell(uid);
            flow.Inventory.MoveToBag(flow.Run.Stash.Items.First().Uid, new Cell(0, 0));
            flow.Run.Hp = 1;
            run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) run.StepTicks(1);
            yield return new WaitForSecondsRealtime(RunScreen.ResultDelay + 1.5f);
            bot.Screenshot("defeat-revive-offer");
            run.Result.ReviveButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(FakeAds.Seconds + 1.2f);
            bot.Screenshot("revived-same-wave-half-hp");
            // M63: the AD PRIVACY row (EEA, UK), tallest first.
            FakeAds.PrivacyRequired = true;
            run.Settings.Show(null);
            yield return new WaitForSecondsRealtime(0.6f);
            bot.Screenshot("settings-ad-privacy");
            run.Settings.Hide();
            yield return new WaitForSecondsRealtime(0.5f);
            run.Settings.Show(null, battle: true);
            yield return new WaitForSecondsRealtime(0.6f);
            bot.Screenshot("pause-ad-privacy");
            FakeAds.PrivacyRequired = false;
            bot.SaveLog();
        }
    }
}
