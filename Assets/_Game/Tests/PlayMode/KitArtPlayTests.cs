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
        public IEnumerator FallbackItem_KeepsProceduralIconAndLabel()
        {
            var kibble = _screen.Service.AddToStash(_screen.Run.Balance.Item("kibble-bag"));
            yield return null;
            var view = _screen.ViewOf(kibble.Uid);
            Assert.That(view.IconSprite, Is.SameAs(ProceduralArt.Item("kibble-bag")));
            Assert.That(view.LabelShown, Is.True);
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
            Assert.That(SpriteOf(_run.BattleButton), Is.SameAs(KitArt.Gui(KitGui.ButtonPrimary)));
            Assert.That(SpriteOf(_screen.Detail.BuyButton), Is.SameAs(KitArt.Gui(KitGui.ButtonPrimary)));
            Assert.That(SpriteOf(_run.Hud.SettingsButton), Is.SameAs(KitArt.Gui(KitGui.Plaque)));
            Assert.That(SpriteOf(_screen.Supplies), Is.SameAs(KitArt.Gui(KitGui.SuppliesPanel)));
            Assert.That(SpriteOf(_screen.Backpack.transform.Find("Cell00")), Is.SameAs(KitArt.Gui(KitGui.Cell)));
            Assert.That(_run.Battle.GroundSprite, Is.SameAs(KitArt.Ground));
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
        public IEnumerator ShopCard_IconClearsNameAndPrice()
        {
            yield return null;
            var card = (RectTransform)_run.Shop.CardButton(0).transform;
            var icon = WorldRect((RectTransform)card.Find("Icon"));
            var c = WorldRect(card);
            var name = card.GetComponentsInChildren<UnityEngine.UI.Text>().First(t => t.name == "Label");
            var price = card.GetComponentsInChildren<UnityEngine.UI.Text>().First(t => t.name == "Price");
            float unit = c.height / card.rect.height; // world units per canvas unit
            Assert.That(icon.yMax, Is.LessThanOrEqualTo(c.yMax - name.fontSize * unit), "icon below the name");
            Assert.That(icon.yMin, Is.GreaterThanOrEqualTo(c.yMin + price.fontSize * unit), "icon above the price");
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
            var back = _screen.StashRow.transform.Find("Slot0/Back").GetComponent<UnityEngine.UI.Image>();
            _screen.StashRow.Highlight(0, ItemPalette.Invalid);
            Assert.That(back.color, Is.Not.EqualTo(ItemPalette.Background), "the slot centre shows the preview colour");
            _screen.StashRow.ClearHighlight();
            Assert.That(back.color, Is.EqualTo(ItemPalette.Background));
        }

        [UnityTest]
        public IEnumerator BattleStart_PrewarmsWaveEnemyArt()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            foreach (var code in "BRMCTK") Assert.That(KitArt.IsEnemyLoaded(code), Is.True, $"{code} loaded before it walks in");
        }
    }
}
