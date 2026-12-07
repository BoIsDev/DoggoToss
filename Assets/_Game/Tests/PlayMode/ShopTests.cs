using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    public class ShopTests
    {
        Bootstrap _boot;
        RunScreen _run;
        PrepareScreen _screen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true); // never inherit the developer's saved settings
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
        }

        RunFlow Flow => _boot.Flow;

        [UnityTest]
        public IEnumerator TapCard_ShowsDetailWithBuy()
        {
            _run.Shop.CardButton(0).onClick.Invoke();
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.True);
            Assert.That(_screen.Detail.BuyButton.gameObject.activeSelf, Is.True);
            Assert.That(_screen.Detail.BuyLabel, Does.Contain("Buy 6"));
        }

        [UnityTest]
        public IEnumerator TapSameCardAgain_ClosesDetail()
        {
            _run.Shop.CardButton(1).onClick.Invoke();
            _run.Shop.CardButton(1).onClick.Invoke();
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator CloseButton_HidesDetail()
        {
            _run.Shop.CardButton(0).onClick.Invoke();
            _screen.Detail.CloseButton.onClick.Invoke();
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator Buy_PutsItemInStash_CardSold_CoinsDrop()
        {
            _run.Shop.CardButton(0).onClick.Invoke();
            _screen.Detail.BuyButton.onClick.Invoke();
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(12));
            Assert.That(Flow.Run.Stash.Items.Count(i => i.Def.Id == "tennis-ball"), Is.EqualTo(1));
            Assert.That(_run.Shop.IsShownSold(0), Is.True);
        }

        [UnityTest]
        public IEnumerator DoubleBuy_ChargesOnce()
        {
            _run.Shop.CardButton(0).onClick.Invoke();
            _screen.Detail.BuyButton.onClick.Invoke();
            _screen.Detail.BuyButton.onClick.Invoke();
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(12));
            Assert.That(_screen.Detail.ErrorText, Does.Contain("Sold"));
        }

        [UnityTest]
        public IEnumerator Reroll_ChangesCost()
        {
            _run.Shop.RerollButton.onClick.Invoke();
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(16));
            Assert.That(_run.Shop.RerollLabel, Does.Contain("3"));
            Assert.That(_screen.Hud.CoinsText, Does.Contain("16"), "HUD must show the coins actually left after a reroll");
        }

        [UnityTest]
        public IEnumerator Warning_ClearsWhenKibblePlaced()
        {
            var b = Flow.Balance;
            var custom = new BalanceDef(b.Version, b.Items, b.Enemies,
                new[] { new WaveDef(1, "BAB") }.Concat(b.Waves.Skip(1)), b.Economy, b.Combat, b.Shop);
            var flow = new RunFlow(custom, 1);
            _screen.Bind(flow.Inventory, flow.Run);
            _run.Bind(flow);
            yield return null;
            Assert.That(_run.BattleLabel, Does.Contain("No anti-air"));
            var kibble = flow.Inventory.AddToStash(b.Item("kibble-bag"));
            flow.Inventory.MoveToBag(kibble.Uid, new Cell(2, 2));
            yield return null;
            Assert.That(_run.BattleLabel, Does.Not.Contain("No anti-air"));
        }

        [UnityTest]
        public IEnumerator DevButton_TogglesDebugPanel()
        {
            Assert.That(_screen.DebugOpen, Is.False);
            _screen.Hud.DevButton.onClick.Invoke();
            yield return null;
            Assert.That(_screen.DebugOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator ShopHidden_DuringBattle()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Shop.gameObject.activeSelf, Is.False);
        }
    }
}
