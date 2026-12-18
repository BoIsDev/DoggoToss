using System.Collections;
using System.Linq;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    public class DockTests
    {
        RunScreen _run;
        PrepareScreen _screen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        Vector2 ScreenCenter(RectTransform rt)
        {
            var cam = _screen.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        static string LabelOf(Component c) => c.GetComponentInChildren<PanelPlaque>(true)?.Label.text;

        [UnityTest]
        public IEnumerator Panels_HaveDemoLabels()
        {
            yield return null;
            Assert.That(LabelOf(_screen.Backpack), Is.EqualTo("BACKPACK"));
            Assert.That(LabelOf(_screen.StashRow), Is.EqualTo("STASH"));
            Assert.That(LabelOf(_screen.Supplies), Is.EqualTo("SUPPLIES"));
        }

        [UnityTest]
        public IEnumerator ShopOffers_LiveInsideSupplies()
        {
            yield return null;
            var supplies = WorldRect(_screen.Supplies.Rect);
            for (int i = 0; i < 3; i++)
            {
                var offer = WorldRect((RectTransform)_run.Shop.CardButton(i).transform);
                Assert.That(supplies.Contains(offer.min) && supplies.Contains(offer.max), Is.True, $"offer {i} inside Supplies");
            }
            var reroll = WorldRect((RectTransform)_run.Shop.RerollButton.transform);
            Assert.That(supplies.Contains(reroll.center), Is.True, "reroll inside Supplies");
        }

        [UnityTest]
        public IEnumerator DropOnShop_Sells()
        {
            var drag = _screen.GetComponent<DragController>();
            var tennis = _screen.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            int coins = _screen.Run.Coins;
            var onOffer = ScreenCenter((RectTransform)_run.Shop.CardButton(1).transform);
            drag.Begin(tennis.Uid, 0, ScreenCenter(_screen.ViewOf(tennis.Uid).FirstTile));
            drag.Move(0, onOffer);
            drag.End(0, onOffer);
            yield return null;
            Assert.That(_screen.Run.Bag.Get(tennis.Uid), Is.Null, "sold");
            Assert.That(_screen.Run.Coins, Is.GreaterThan(coins));
        }

        [UnityTest]
        public IEnumerator PhaseChange_ArenaDoesNotMove()
        {
            yield return null;
            var arena = WorldRect((RectTransform)_run.Arena.transform);
            var field = WorldRect(_run.Battle.Rect);
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(WorldRect((RectTransform)_run.Arena.transform), Is.EqualTo(arena), "meadow fixed while the dock moves");
            Assert.That(WorldRect(_run.Battle.Rect).position, Is.EqualTo(field.position), "field does not slide");
        }

        [UnityTest]
        public IEnumerator BattleButton_HasPlayIcon()
        {
            yield return null;
            var icon = _run.BattleButton.transform.Find("PlayIcon")?.GetComponent<Image>();
            Assert.That(icon, Is.Not.Null);
            Assert.That(icon.sprite, Is.SameAs(KitArt.Popup("icon-play")), "M28: the white ▶ of Home's PLAY");
            var label = _run.BattleButton.GetComponentInChildren<Text>();
            var ic = new Vector3[4]; ((RectTransform)icon.transform).GetWorldCorners(ic);
            var lc = new Vector3[4]; label.rectTransform.GetWorldCorners(lc);
            float textLeft = lc[0].x; // left-aligned after the icon
            Assert.That(ic[2].x, Is.LessThanOrEqualTo(textLeft + 0.01f), "▶ before the word, not after it");
            Assert.That(_run.BattleLabel, Does.Contain("BATTLE"));
        }
    
        [UnityTest]
        public IEnumerator KitItems_SitOnTheGreenCells()
        {
            yield return null;
            var tennis = _screen.ViewOf(_screen.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid);
            foreach (var img in tennis.GetComponentsInChildren<Image>())
                if (img.name.StartsWith("Tile") || img.name == "Fill")
                    Assert.That(img.color.a, Is.EqualTo(0f), $"{img.name}: no parchment tile under kit art (demo)");
            Assert.That(tennis.FirstTile.GetComponent<Image>().raycastTarget, Is.True, "still grabbable");
        }
    
        [UnityTest]
        public IEnumerator DraggedItem_DrawsAboveShopAndSellOverlay()
        {
            var drag = _screen.GetComponent<DragController>();
            var tennis = _screen.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            var onOffer = ScreenCenter((RectTransform)_run.Shop.CardButton(1).transform);
            drag.Begin(tennis.Uid, 0, ScreenCenter(_screen.ViewOf(tennis.Uid).FirstTile));
            drag.Move(0, onOffer);
            yield return null;
            var stage = _screen.Stage;
            int items = _screen.ItemLayer.GetSiblingIndex();
            Assert.That(items, Is.GreaterThan(_run.Shop.transform.GetSiblingIndex()), "above the offers");
            Assert.That(items, Is.GreaterThan(stage.Find("SellOverlay").GetSiblingIndex()), "above Sell +N");
            Assert.That(items, Is.GreaterThan(_run.BattleButton.transform.GetSiblingIndex()), "above BATTLE");
            drag.Cancel();
        }

        [UnityTest]
        public IEnumerator Arena_CoversTheWholeCanvas_NotJustTheSafeArea()
        {
            yield return null;
            var canvas = (RectTransform)_screen.GetComponentInParent<Canvas>().rootCanvas.transform;
            Assert.That(_run.Arena.transform.parent, Is.SameAs(canvas), "outside the safe-area stage");
            var a = WorldRect((RectTransform)_run.Arena.transform);
            var c = WorldRect(canvas);
            Assert.That(a.xMin <= c.xMin + 0.01f && a.xMax >= c.xMax - 0.01f && a.yMin <= c.yMin + 0.01f && a.yMax >= c.yMax - 0.01f, Is.True);
        }
    
        [UnityTest]
        public IEnumerator BuffGlow_ThickNeonRing_OnlyOnThePiecesOuterEdges()
        {
            // M50 (user): the buffed toy's outline must read at a glance: neon, thick, one ring round the whole piece.
            yield return null;
            float cell = _screen.Backpack.Cell;
            foreach (var (id, outer) in new[] { ("tennis-ball", 4), ("bone-boomerang", 8) }) // the L: 2 + 3 + 3 open sides
            {
                var item = _screen.Run.Bag.Items.First(i => i.Def.Id == id);
                var view = _screen.ViewOf(item.Uid);
                view.Render(item, true, cell);
                var on = view.GlowBars.Where(g => g.enabled).ToList();
                Assert.That(on.Count, Is.EqualTo(outer), $"{id}: a bar per open side, none through the middle");
                foreach (var g in on)
                {
                    Assert.That(g.color, Is.EqualTo(ItemPalette.BuffNeon), id);
                    Assert.That(g.sprite, Is.Not.Null, $"{id}: its own white bar sprite, not the tinted green cell");
                    var r = g.rectTransform.rect;
                    Assert.That(Mathf.Min(r.width, r.height), Is.GreaterThanOrEqualTo(Mathf.Max(10f, cell * 0.15f) - 0.01f), $"{id}: thick");
                }
                view.Render(item, false, cell);
                Assert.That(view.GlowBars.Any(g => g.enabled), Is.False, $"{id}: no glow when not buffed");
            }
        }
    }
}
