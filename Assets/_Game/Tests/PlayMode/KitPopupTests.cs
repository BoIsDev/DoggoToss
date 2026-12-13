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
    /// <summary>
    /// M44: a run on levels 2–5 opens on CHOOSE YOUR KIT (level 1 never does); tapping a kit fills the bag and opens the
    /// wave preview; Home covers a pending choice and PLAY brings it back; the smart shop shows GOOD VS tags and LV 2 deals.
    /// </summary>
    public class KitPopupTests
    {
        RunScreen _run;
        Bootstrap _boot;

        /// <summary>Taps a kit on the open popup (default: Classic, the GD start), as other tests do to start a level ≥ 2.</summary>
        public static void PickKit(RunScreen run, int kit = 2)
        {
            Assert.That(run.KitPopup.IsShown, Is.True, "the kit popup is up");
            run.KitPopup.Card(kit).onClick.Invoke();
        }

        /// <summary>For tests that start any level: picks a kit only when the run waits for one (levels 2–5).</summary>
        public static void PickKit(int kit = 2)
        {
            var run = Object.FindFirstObjectByType<RunScreen>();
            if (run.KitPopup.IsShown) PickKit(run, kit);
        }

        IEnumerator Launch(int unlocked = 2, int level = 2, bool home = false)
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            PlayerPrefs.SetInt(GameSettings.UnlockedKey, unlocked);
            PlayerPrefs.SetInt(GameSettings.LevelKey, level);
            Bootstrap.ShowHomeOnLaunch = home;
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            SettingsTests.ClearPrefs();
            PlayerPrefs.DeleteKey(GameSettings.UnlockedKey);
        }

        [UnityTest]
        public IEnumerator Level2_ShowsKitPopup_TapFillsBag_ThenWavePopup_ThenBanner()
        {
            yield return Launch();
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(_boot.Flow.KitPending, Is.True);
            Assert.That(_run.KitPopup.IsShown, Is.True);
            Assert.That(_run.WavePanel.Expanded, Is.False, "the wave preview waits for the kit");
            Assert.That(_run.LevelBanner.Showing, Is.False, "the banner follows the wave preview");
            var kits = _boot.Flow.Balance.StartKits;
            for (int i = 0; i < 3; i++) Assert.That(_run.KitPopup.Name(i).text, Is.EqualTo(kits[i].Name));
            _run.KitPopup.Card(0).onClick.Invoke();
            yield return null;
            Assert.That(_run.KitPopup.IsShown, Is.False);
            Assert.That(_boot.Flow.KitIndex, Is.EqualTo(0));
            Assert.That(_boot.Run.Bag.Items.Select(i => i.Def.Id), Is.EquivalentTo(kits[0].Bag.Select(b => b.item)));
            Assert.That(_run.WavePanel.Expanded, Is.True);
            Assert.That(_run.Shop.CardButton(0).gameObject.activeSelf, Is.True, "the shop opened");
            Assert.That(PlayerPrefs.GetString(Bootstrap.RunKey, ""), Does.StartWith("v4|2|1|").And.EndWith("|0"), "saved with the kit");
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            Assert.That(_run.LevelBanner.Showing, Is.True);
        }

        [UnityTest]
        public IEnumerator Level1_NoKitPopup()
        {
            yield return Launch(unlocked: 1, level: 1);
            Assert.That(_boot.Flow.KitPending, Is.False);
            Assert.That(_run.KitPopup.IsShown, Is.False);
            Assert.That(_run.WavePanel.Expanded, Is.True);
        }

        [UnityTest]
        public IEnumerator PendingKitRun_FromHome_ShowsThePopup()
        {
            yield return Launch(home: true);
            Assert.That(_run.Home.IsShown, Is.True);
            Assert.That(_run.Home.transform.GetSiblingIndex(), Is.GreaterThan(_run.KitPopup.transform.GetSiblingIndex()), "Home covers it");
            _run.Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Home.IsShown, Is.False);
            Assert.That(_run.KitPopup.IsShown, Is.True);
            Assert.That(_boot.Flow.KitPending, Is.True);
            PickKit(_run, 1);
            yield return null;
            Assert.That(_boot.Flow.KitIndex, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Back_GoesHome_AndPlayBringsThePopupBack_AndAPendingSaveResumesPending()
        {
            yield return Launch();
            _run.Back();
            yield return null;
            Assert.That(_run.Home.IsShown, Is.True);
            _run.Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.KitPopup.IsShown, Is.True);
            // The app closed while choosing: it comes back choosing (same level, no kit forced).
            yield return Launch();
            Assert.That(_boot.Flow.KitPending, Is.True);
            Assert.That(_run.KitPopup.IsShown, Is.True);
        }

        [UnityTest]
        public IEnumerator PlayAgain_OnLevel2_ShowsKitPopupAgain_Level1Never()
        {
            yield return Launch();
            PickKit(_run);
            yield return null;
            _boot.Flow.DebugFinish(won: false);
            yield return new WaitForSecondsRealtime(0.9f);
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(_run.KitPopup.IsShown, Is.True, "TRY AGAIN chooses again");
            _boot.PlayLevel(1);
            yield return null;
            Assert.That(_run.KitPopup.IsShown, Is.False);
            Assert.That(_boot.Flow.KitPending, Is.False);
        }

        [UnityTest]
        public IEnumerator KitPopup_FitsPhoneAndTablet()
        {
            foreach (var size in new[] { new Vector2Int(1080, 1920), new Vector2Int(1536, 2048) })
            {
                yield return Launch(unlocked: 5, level: 4);
                var bot = new UiBot(size.x, size.y, $"docs/superpowers/evidence/m44/kit-popup-{size.x}x{size.y}");
                yield return null;
                yield return null;
                yield return new WaitForSecondsRealtime(0.6f); // the pop-in settles
                bot.Screenshot("kit-popup-level4");
                var body = _run.KitPopup.Body;
                var stage = (RectTransform)_run.transform;
                var bodyRect = Rect(body, stage);
                Assert.That(bodyRect.xMin, Is.GreaterThanOrEqualTo(-0.5f));
                Assert.That(bodyRect.xMax, Is.LessThanOrEqualTo(stage.rect.width + 0.5f));
                Assert.That(bodyRect.yMin, Is.GreaterThanOrEqualTo(-0.5f));
                Assert.That(bodyRect.yMax, Is.LessThanOrEqualTo(stage.rect.height + 0.5f));
                for (int i = 0; i < 3; i++)
                {
                    var card = Rect((RectTransform)_run.KitPopup.Card(i).transform, stage);
                    Assert.That(card.xMin, Is.GreaterThanOrEqualTo(bodyRect.xMin + PopupFrame.Border.x - 1f), $"card {i} inside the frame");
                    Assert.That(card.xMax, Is.LessThanOrEqualTo(bodyRect.xMax - PopupFrame.Border.z + 1f));
                    Assert.That(_run.KitPopup.Title.preferredWidth, Is.LessThanOrEqualTo(_run.KitPopup.Title.transform.parent.GetComponent<RectTransform>().rect.width), "the title on its plank");
                    var name = _run.KitPopup.Name(i);
                    Canvas.ForceUpdateCanvases();
                    Assert.That(name.cachedTextGenerator.lineCount, Is.EqualTo(1), $"{name.text} on one line ({size})");
                    Assert.That(name.cachedTextGenerator.characterCountVisible, Is.EqualTo(name.text.Length), $"{name.text} not clipped ({size})");
                }
                // Evidence: the smart shop with a GOOD VS tag and a LV 2 deal (wave 3 shop, test only).
                PickKit(_run, 0);
                yield return null;
                _run.WavePanel.CloseTap();
                var flow = _boot.Flow;
                flow.Run.Coins = 400;
                flow.Shop.Open(3, false);
                for (int r = 0; r < 400; r++)
                {
                    bool tag = Enumerable.Range(0, 3).Any(i => flow.Shop.TagFor(i) != '\0');
                    if (tag && flow.Shop.Cards.Any(c => c.Level == 2)) break;
                    flow.Shop.Reroll();
                    flow.Run.Coins = 400;
                }
                yield return new WaitForSecondsRealtime(3.2f); // the preview folds and the level banner passes
                bot.Screenshot("smart-shop-tag-and-lv2");
            }
        }

        static Rect Rect(RectTransform rt, RectTransform space)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            var a = space.InverseTransformPoint(c[0]);
            var b = space.InverseTransformPoint(c[2]);
            var r = space.rect;
            return new Rect(a.x - r.xMin, r.yMax - b.y, b.x - a.x, b.y - a.y);
        }

        [UnityTest]
        public IEnumerator SmartShop_TagsAndLevel2Deal_Show_Level1ShowsNone()
        {
            yield return Launch();
            PickKit(_run);
            yield return null;
            var flow = _boot.Flow;
            flow.Run.Coins = 1 << 20;
            bool tagged = false, deal = false;
            for (int r = 0; r < 400 && !(tagged && deal); r++)
            {
                if (r == 60) { flow.Shop.Open(3, false); } // deals start at wave 3 (test only: the shop's wave)
                for (int i = 0; i < 3; i++)
                {
                    var card = flow.Shop.Cards[i];
                    char vs = flow.Shop.TagFor(i);
                    Assert.That(_run.Shop.TagShown(i), Is.EqualTo(vs != '\0'), $"card {i}");
                    if (vs != '\0')
                    {
                        tagged = true;
                        Assert.That(_run.Shop.TagText(i).text, Is.EqualTo("GOOD VS").Or.EqualTo("VS").Or.EqualTo(""));
                        if (_run.Shop.TagText(i).text.Length > 0) Assert.That(_run.Shop.TagText(i).preferredWidth, Is.LessThanOrEqualTo(_run.Shop.TagText(i).rectTransform.rect.width + 0.5f), "the words stop before the enemy");
                        Assert.That(_run.Shop.TagIcon(i).sprite, Is.EqualTo(KitArt.Enemy(vs)));
                        var cardRt = (RectTransform)_run.Shop.CardButton(i).transform;
                        var tag = Rect(_run.Shop.TagRect(i), cardRt);
                        Assert.That(tag.xMin, Is.GreaterThanOrEqualTo(-0.5f), "inside the card");
                        Assert.That(tag.xMax, Is.LessThanOrEqualTo(cardRt.rect.width + 0.5f));
                        var coin = Rect((RectTransform)_run.Shop.PriceChip(i).Find("Coin"), cardRt);
                        var chip = Rect(_run.Shop.PriceChip(i), cardRt);
                        Assert.That(tag.yMax, Is.LessThanOrEqualTo(Mathf.Min(coin.yMin, chip.yMin) + 0.5f), "above the price and its coin");
                        var name = Rect(_run.Shop.NameText(i).rectTransform, cardRt);
                        Assert.That(tag.yMin, Is.GreaterThanOrEqualTo(name.yMax - 0.5f), "under the name");
                        var toy = Rect(_run.Shop.Icon(i).rectTransform, cardRt);
                        Assert.That(toy.yMax, Is.LessThanOrEqualTo(tag.yMin + tag.height * 0.6f), "the tag only tucks under the toy's edge");
                    }
                    Assert.That(_run.Shop.LevelMark(i).gameObject.activeSelf, Is.EqualTo(card.Level == 2));
                    Assert.That(_run.Shop.PriceText(i).text, Is.EqualTo(card.Price.ToString()));
                    if (card.Level == 2)
                    {
                        deal = true;
                        Assert.That(_run.Shop.Icon(i).sprite, Is.EqualTo(GameArt.Item(card.Item.Id, 2)));
                        Assert.That(card.Price, Is.EqualTo(flow.Balance.ShopRules.Level2Price(card.Item)));
                        var detail = _run.GetComponent<PrepareScreen>().Detail;
                        detail.ShowShopCard(flow.Shop, i);
                        Assert.That(detail.Body, Does.Contain($"Price {card.Price} ").And.Contain("Level 2"), "the detail shows the deal's price");
                        detail.Hide();
                    }
                }
                flow.Shop.Reroll();
                yield return null;
            }
            Assert.That(tagged, "a GOOD VS tag showed up");
            Assert.That(deal, "a level-2 deal showed up");

            _boot.PlayLevel(1);
            yield return null;
            _boot.Flow.Run.Coins = 1 << 20;
            for (int r = 0; r < 30; r++)
            {
                for (int i = 0; i < 3; i++)
                {
                    Assert.That(_run.Shop.TagShown(i), Is.False, "level 1 has no tags");
                    Assert.That(_run.Shop.LevelMark(i).gameObject.activeSelf, Is.False);
                }
                _boot.Flow.Shop.Reroll();
                yield return null;
            }
        }
    }
}
