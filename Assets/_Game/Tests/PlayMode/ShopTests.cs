using System.Collections;
using System.Linq;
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
        public IEnumerator TapCard_BuysAtOnce_NoDetail()
        {
            _run.Shop.CardButton(0).onClick.Invoke();
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(12));
            Assert.That(Flow.Run.Stash.Items.Count(i => i.Def.Id == "tennis-ball"), Is.EqualTo(1));
            Assert.That(_run.Shop.IsShownSold(0), Is.True);
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.False, "a tap buys; it does not open the detail");
        }

        [UnityTest]
        public IEnumerator TapSoldCard_ChargesOnce_SaysSold()
        {
            _run.Shop.CardButton(0).onClick.Invoke();
            _run.Shop.CardButton(0).onClick.Invoke();
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(12));
            Assert.That(_run.Shop.Message, Is.EqualTo("Sold"));
        }

        [UnityTest]
        public IEnumerator TapWithoutCoins_BuysNothing_SaysWhy()
        {
            Flow.Run.Coins = 2;
            _run.Shop.CardButton(0).onClick.Invoke();
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(2));
            Assert.That(Flow.Run.Stash.Items.Any(i => i.Def.Id == "tennis-ball"), Is.False);
            Assert.That(_run.Shop.Message, Is.EqualTo("Not enough coins"));
            Assert.That(_run.Shop.MessageVisible, Is.True);
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(_run.Shop.MessageVisible, Is.False, "the reason fades");
        }

        [UnityTest]
        public IEnumerator Hover_ShowsInfoWithoutBuy_ExitHides()
        {
            _run.Shop.Hover(1, true);
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.True);
            Assert.That(_screen.Detail.ShownShopCard, Is.EqualTo(1));
            Assert.That(_screen.Detail.BuyButton.gameObject.activeSelf, Is.False, "info only: a tap buys");
            _run.Shop.Hover(1, false);
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator LongPress_ShowsInfo_AndDoesNotBuy()
        {
            var card = _run.Shop.CardButton(2).gameObject;
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(card, data, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(ShopView.HoldSeconds + 0.15f);
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.True, "holding shows what it does");
            ExecuteEvents.Execute(card, data, ExecuteEvents.pointerUpHandler);
            _run.Shop.CardButton(2).onClick.Invoke(); // the click that follows a long press
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(18), "a long press never buys");
        }

        [UnityTest]
        public IEnumerator LongPressReleasedOffTheCard_NextTapStillBuys()
        {
            var card = _run.Shop.CardButton(0).gameObject;
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(card, data, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(ShopView.HoldSeconds + 0.15f);
            ExecuteEvents.Execute(card, data, ExecuteEvents.pointerUpHandler); // lifted off the card: no click follows
            yield return null;
            ExecuteEvents.Execute(card, data, ExecuteEvents.pointerDownHandler); // a real, quick tap later
            ExecuteEvents.Execute(card, data, ExecuteEvents.pointerUpHandler);
            _run.Shop.CardButton(0).onClick.Invoke();
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(12), "the later tap buys");
        }

        [UnityTest]
        public IEnumerator TouchDown_DoesNotFlashTheInfo_MouseHoverDoes()
        {
            _run.Shop.PointerEnter(1, touch: true);
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.False, "touch: info only after a long press");
            _run.Shop.PointerEnter(1, touch: false);
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.True, "mouse hover shows it");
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
        public IEnumerator Warning_IsAPrepareLine_GoneInBattle()
        {
            var b = Flow.Balance;
            var custom = new BalanceDef(b.Version, b.Items, b.Enemies,
                new[] { new WaveDef(1, "BAB") }.Concat(b.Waves.Skip(1)), b.Economy, b.Combat, b.Shop);
            var flow = new RunFlow(custom, 1);
            _screen.Bind(flow.Inventory, flow.Run);
            _run.Bind(flow);
            yield return null;
            _run.WavePanel.CloseTap(); // M49: the red line is in the card, which shows once the wave preview folds away
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            Assert.That(_run.AntiAirWarning.gameObject.activeInHierarchy, Is.True);
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.AntiAirWarning.gameObject.activeInHierarchy, Is.False, "M32: it stayed up into the battle");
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
            _run.WavePanel.CloseTap(); // M49: the red line is in the card, which shows once the wave preview folds away
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            Assert.That(_run.AntiAirWarning.gameObject.activeSelf, Is.True, "M49: the warning is a red line in the WAVE card");
            var w = new Vector3[4]; var c = new Vector3[4];
            _run.AntiAirWarning.rectTransform.GetWorldCorners(w);
            _run.InfoCard.rectTransform.GetWorldCorners(c);
            Assert.That(w[0].x >= c[0].x - 0.5f && w[0].y >= c[0].y - 0.5f && w[2].x <= c[2].x + 0.5f && w[2].y <= c[2].y + 0.5f, Is.True, "inside the card");
            Assert.That(_run.AntiAirWarning.resizeTextForBestFit, Is.True, "shrinks to fit, never past the edge");
            Assert.That(_run.transform.Find("AntiAirTag"), Is.Null, "no tag under BATTLE any more");
            Assert.That(_run.BattleLabel, Is.EqualTo("BATTLE"), "the word stays centred on the button");
            var kibble = flow.Inventory.AddToStash(b.Item("kibble-bag"));
            flow.Inventory.MoveToBag(kibble.Uid, new Cell(2, 2));
            yield return null;
            Assert.That(_run.AntiAirWarning.gameObject.activeSelf, Is.False);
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
