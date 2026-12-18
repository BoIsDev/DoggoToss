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
    public class KitArtPlayTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        ItemView ViewOf(string id) => _screen.ViewOf(_screen.Run.Bag.Items.Concat(_screen.Run.Stash.Items).First(i => i.Def.Id == id).Uid);

        [UnityTest]
        public IEnumerator KitItem_ShowsRankArt_NoLabel()
        {
            var tennis = ViewOf("tennis-ball");
            Assert.That(tennis.IconSprite, Is.SameAs(KitArt.Item("tennis-ball", 1)));
            Assert.That(tennis.LabelShown, Is.False, "the art says what it is");
            var extra = _screen.Service.AddToStash(_screen.Run.Balance.Item("tennis-ball"));
            yield return null;
            Assert.That(_screen.Service.Merge(extra.Uid, tennis.Uid).Ok, Is.True);
            yield return null;
            Assert.That(_screen.ViewOf(tennis.Uid).IconSprite, Is.SameAs(KitArt.Item("tennis-ball", 2)), "rank 2 art after merge");
        }

        [UnityTest]
        public IEnumerator FlowItem_ShowsKitIconWithoutTextLabel()
        {
            var kibble = _screen.Service.AddToStash(_screen.Run.Balance.Item("kibble-bag"));
            yield return null;
            var view = _screen.ViewOf(kibble.Uid);
            Assert.That(view.IconSprite, Is.SameAs(KitArt.Item("kibble-bag", 1)), "M13 Flow art");
            Assert.That(view.LabelShown, Is.False, "no placeholder text icon");
        }

        [UnityTest]
        public IEnumerator Doggo_ThrowFramesFollowTheSim()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            var sim = _boot.Flow.Battle;
            var c = sim.Combat;
            for (int i = 0; i < 600 && !(sim.MotionActive && sim.MotionTime >= c.ThrowRelease); i++) _run.StepTicks(1);
            Assert.That(sim.MotionActive, Is.True, "a throw started");
            _run.Battle.Sync(sim);
            Assert.That(_run.Battle.DoggoSprite, Is.SameAs(KitArt.DoggoThrow(KitArt.ThrowFrame(sim.MotionTime, c.ThrowRelease, c.ThrowMotion))));
            Assert.That(KitArt.ThrowFrame(sim.MotionTime, c.ThrowRelease, c.ThrowMotion), Is.GreaterThanOrEqualTo(KitArt.ThrowReleaseFrame));
        }

        [UnityTest]
        public IEnumerator ReduceMotion_IdleStill()
        {
            Juice.ReduceMotion = true;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            var a = _run.Battle.DoggoSprite;
            yield return new WaitForSecondsRealtime(0.2f);
            _run.Battle.Sync(_boot.Flow.Battle);
            if (!_boot.Flow.Battle.MotionActive) Assert.That(_run.Battle.DoggoSprite, Is.SameAs(KitArt.DoggoIdle(0)));
            Assert.That(a, Is.Not.Null);
        }
    
        static Sprite SpriteOf(Component c) => c.GetComponent<UnityEngine.UI.Image>().sprite;

        [UnityTest]
        public IEnumerator Skin_UsesKitGui()
        {
            yield return null;
            Assert.That(SpriteOf(_run.BattleButton), Is.SameAs(KitArt.Popup("button-green")), "M28: the Flow pill, like Home's PLAY");
            Assert.That(SpriteOf(_screen.Detail.BuyButton), Is.SameAs(KitArt.Gui(KitGui.ButtonPrimary)));
            Assert.That(SpriteOf(_run.Hud.SettingsButton), Is.SameAs(KitArt.Gui(KitGui.Control)), "demo square wooden button");
            Assert.That(SpriteOf(_screen.Supplies), Is.SameAs(KitArt.Gui(KitGui.SuppliesPanel)));
            Assert.That(SpriteOf(_screen.Backpack.transform.Find("Cell00")), Is.SameAs(KitArt.Gui(KitGui.Cell)));
            Assert.That(_run.Arena.Sprite, Is.SameAs(KitArt.BattleField)); // M51: the side-view field
        }

        [UnityTest]
        public IEnumerator Highlight_StillShowsOnSkinnedCells()
        {
            yield return null;
            _screen.Backpack.Highlight(new Cell(3, 3), ItemPalette.Invalid);
            Assert.That(_screen.Backpack.HighlightOf(new Cell(3, 3)), Is.EqualTo((Color?)ItemPalette.Invalid));
            _screen.Backpack.ClearHighlight();
            Assert.That(_screen.Backpack.HighlightOf(new Cell(3, 3)), Is.Null);
        }
    
        static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        [UnityTest]
        public IEnumerator ShopOffer_IconAbovePrice()
        {
            yield return null;
            var card = (RectTransform)_run.Shop.CardButton(0).transform;
            var icon = WorldRect((RectTransform)card.Find("Icon"));
            var price = WorldRect((RectTransform)card.Find("PriceChip"));
            Assert.That(icon.yMin, Is.GreaterThanOrEqualTo(price.yMax - 0.01f), "the price chip sits under the toy");
        }

        [UnityTest]
        public IEnumerator Panels_AreOpaque()
        {
            yield return null;
            var back = _screen.Detail.transform.Find("Back")?.GetComponent<UnityEngine.UI.Image>();
            Assert.That(back, Is.Not.Null, "solid backing under the painted frame");
            Assert.That(back.color.a, Is.EqualTo(1f));
        }
    
        [UnityTest]
        public IEnumerator Stash_HighlightShowsOverPanel()
        {
            yield return null;
            _screen.StashRow.Highlight(0, ItemPalette.Invalid);
            Assert.That(_screen.StashRow.HighlightOf(0), Is.EqualTo((Color?)ItemPalette.Invalid), "the slot shows the preview colour");
            _screen.StashRow.ClearHighlight();
            Assert.That(_screen.StashRow.HighlightOf(0), Is.Null);
        }

        [UnityTest]
        public IEnumerator BattleStart_PrewarmsWaveEnemyArt()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            foreach (var code in "BRMCTKAQOFIPp") Assert.That(KitArt.IsEnemyLoaded(code), Is.True, $"{code} loaded before it walks in");
        }
    }
}
