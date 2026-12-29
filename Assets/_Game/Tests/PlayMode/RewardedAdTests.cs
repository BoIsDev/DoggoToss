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
        public void TearDown() { FakeAds.NoFill = FakeAds.PrivacyRequired = false; SettingsTests.ClearPrefs(); }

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
        public IEnumerator Shop_Broke_RerollOffersAnAd_ThatPaysTheDearestCard()
        {
            _run.WavePanel.CloseTap();
            yield return null;
            Flow.Run.Coins = 50;
            _run.RefreshPrepareForTests();
            Assert.That(_run.Shop.RerollAd, Is.False, "can pay: the normal price");
            Flow.Run.Coins = 0;
            _run.RefreshPrepareForTests();
            Assert.That(_run.Shop.RerollAd, Is.True, "broke: an ad instead of a price");
            int pay = Flow.Shop.AdCoins;
            Assert.That(_run.Shop.RerollLabel, Is.EqualTo("+" + pay), "M55: the button says how much the ad pays");
            _run.Shop.RerollButton.onClick.Invoke();
            Assert.That(_run.Ads.Showing, Is.False, "M63: a quick second tap on REROLL opens no ad");
            yield return new WaitForSecondsRealtime(ShopView.AdArmSeconds + 0.1f);
            string before = string.Join(",", Flow.Shop.Cards.Select(c => c.Item.Id));
            _run.Shop.RerollButton.onClick.Invoke();
            Assert.That(_run.Ads.Showing, Is.True);
            yield return new WaitForSecondsRealtime(FakeAds.Seconds + 0.3f);
            Assert.That(Flow.Shop.AdBonusUsed, Is.True);
            Assert.That(Flow.Run.Coins, Is.EqualTo(pay), "M55: coins, not a reroll");
            Assert.That(string.Join(",", Flow.Shop.Cards.Select(c => c.Item.Id)), Is.EqualTo(before), "the cards stay");
            Assert.That(_run.Shop.RerollAd, Is.False, "once per wave");
        }

        [UnityTest]
        public IEnumerator AdsComeAndGo_TheButtonsFollow_WithoutMoving()
        {
            _run.WavePanel.CloseTap();
            yield return null;
            Flow.Run.Coins = 0;
            FakeAds.NoFill = true;
            _run.RefreshPrepareForTests();
            Assert.That(_run.Shop.RerollAd, Is.False);
            FakeAds.NoFill = false; // the ad finished loading while the player looks at the shop
            yield return new WaitForSecondsRealtime(ShopView.AdPollSeconds + 0.3f);
            Assert.That(_run.Shop.RerollAd, Is.True, "offered without another tap");
            yield return Lose();
            var b = _run.Result.ReviveButton;
            float h = _run.Result.BodyHeight;
            FakeAds.NoFill = true;
            yield return new WaitForSecondsRealtime(ShopView.AdPollSeconds + 0.3f);
            Assert.That(b.interactable, Is.False, "no ad: no dead tap");
            Assert.That(b.gameObject.activeInHierarchy, Is.True);
            Assert.That(_run.Result.BodyHeight, Is.EqualTo(h), "nothing moves under the finger");
            FakeAds.NoFill = false;
            yield return new WaitForSecondsRealtime(ShopView.AdPollSeconds + 0.3f);
            Assert.That(b.interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator AdPrivacyRow_OnlyWhereRequired_OpensTheChoices()
        {
            _run.WavePanel.CloseTap();
            yield return null;
            var s = _run.Settings;
            s.Show(null);
            Assert.That(s.PrivacyButton.gameObject.activeInHierarchy, Is.False);
            float h = s.BodyHeight;
            s.Hide();
            FakeAds.PrivacyRequired = true;
            foreach (bool battle in new[] { false, true })
            {
                s.Show(null, battle: battle);
                yield return new WaitForSecondsRealtime(0.5f);
                Assert.That(s.PrivacyButton.gameObject.activeInHierarchy, Is.True);
                if (!battle) Assert.That(s.BodyHeight, Is.EqualTo(h + SettingsPanel.RowHeight).Within(0.1f));
                var c = new Vector3[4];
                ((RectTransform)s.PrivacyButton.transform).GetWorldCorners(c);
                float bottom = c[0].y;
                ((RectTransform)(battle ? s.ResumeButton : s.LevelsButton).transform).GetWorldCorners(c);
                Assert.That(bottom, Is.GreaterThanOrEqualTo(c[1].y - 0.5f), "clear of the buttons below");
                s.HideSilently();
            }
            s.Show(null);
            s.PrivacyButton.onClick.Invoke();
            Assert.That(_run.Ads.PrivacyOpened, Is.EqualTo(1));
        }

        // M49 (user): a relaunch always starts a fresh run on Home, so the M37 "reopen on the defeat" test is gone (RunSaveTests).
    }
}
