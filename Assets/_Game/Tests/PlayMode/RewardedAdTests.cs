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
    /// <summary>M37 (step 6): the two rewarded ads with the fake ad service — revive after a defeat, a free reroll when broke.</summary>
    public class RewardedAdTests
    {
        RunScreen _run;
        Bootstrap _boot;
        RunFlow Flow => _boot.Flow;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            FakeAds.NoFill = false;
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() { FakeAds.NoFill = false; SettingsTests.ClearPrefs(); }

        IEnumerator Lose()
        {
            _run.WavePanel.CloseTap();
            if (Flow.Run.Stash.Get(0) != null) // first time: a bag too weak to hold wave 1
            {
                foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
                Flow.Inventory.MoveToBag(Flow.Run.Stash.Get(0).Uid, new Cell(0, 0));
            }
            Flow.Run.Hp = 1;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 180 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            yield return new WaitForSecondsRealtime(RunScreen.ResultDelay + 0.3f);
            Assert.That(_run.Result.gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator Defeat_Revive_WatchTheAd_SameWaveAtHalfHp()
        {
            yield return Lose();
            Assert.That(_run.Result.ReviveButton.gameObject.activeInHierarchy, Is.True, "offered once");
            _run.Result.ReviveButton.onClick.Invoke();
            Assert.That(_run.Ads.Showing, Is.True, "the ad plays");
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat), "nothing before the ad has played");
            yield return new WaitForSecondsRealtime(FakeAds.Seconds + 0.3f);
            Assert.That(_run.Ads.Showing, Is.False);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(Flow.Wave, Is.EqualTo(1));
            Assert.That(Flow.Run.Hp, Is.EqualTo(Flow.Run.MaxHp / 2));
            Assert.That(_run.Result.gameObject.activeSelf, Is.False);
            Assert.That(_run.BattleButton.gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator Revive_ClosingTheAdEarly_GivesNothing_ButtonStays()
        {
            yield return Lose();
            _run.Result.ReviveButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            _run.Ads.CloseButton.onClick.Invoke();
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(_run.Result.ReviveButton.gameObject.activeInHierarchy, Is.True, "still there to try again");
        }

        [UnityTest]
        public IEnumerator NoFill_HidesTheReviveButton()
        {
            FakeAds.NoFill = true;
            yield return Lose();
            Assert.That(_run.Result.ReviveButton.gameObject.activeInHierarchy, Is.False, "no dead button");
            Assert.That(_run.Result.FooterText, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator SecondDefeat_NoReviveOffered()
        {
            yield return Lose();
            _run.Result.ReviveButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(FakeAds.Seconds + 0.3f);
            _run.FinishClearHold();
            yield return Lose();
            Assert.That(_run.Result.ReviveButton.gameObject.activeInHierarchy, Is.False, "once per run");
        }

        [UnityTest]
        public IEnumerator Shop_Broke_RerollOffersAnAd_ThenRerollsForFree()
        {
            _run.WavePanel.CloseTap();
            yield return null;
            Flow.Run.Coins = 50;
            _run.RefreshPrepareForTests();
            Assert.That(_run.Shop.RerollAd, Is.False, "can pay: the normal price");
            Flow.Run.Coins = 0;
            _run.RefreshPrepareForTests();
            Assert.That(_run.Shop.RerollAd, Is.True, "broke: an ad instead of a price");
            string before = string.Join(",", Flow.Shop.Cards.Select(c => c.Item.Id));
            _run.Shop.RerollButton.onClick.Invoke();
            Assert.That(_run.Ads.Showing, Is.True);
            yield return new WaitForSecondsRealtime(FakeAds.Seconds + 0.3f);
            Assert.That(Flow.Shop.FreeRerollUsed, Is.True);
            Assert.That(Flow.Run.Coins, Is.EqualTo(0));
            Assert.That(_run.Shop.RerollAd, Is.False, "once per wave");
            Assert.That(before, Is.Not.Empty);
        }

        // Review M37: the app closed on the defeat (or killed during the ad) reopens on that defeat with its offer.
        [UnityTest]
        public IEnumerator Relaunch_OnTheDefeat_KeepsTheReviveOffer()
        {
            yield return Lose();
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            if (_run.Home.gameObject.activeSelf) _run.Home.Hide();
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat), "not a free retry of the battle");
            yield return new WaitForSecondsRealtime(RunScreen.ResultDelay + 0.3f);
            Assert.That(_run.Result.ReviveButton.gameObject.activeInHierarchy, Is.True);
            _run.Result.ReviveButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(FakeAds.Seconds + 0.3f);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(Flow.Run.Hp, Is.EqualTo(Flow.Run.MaxHp / 2));
        }
    }
}
