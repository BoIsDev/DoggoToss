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
    /// <summary>M32: the eight points of the Windows review of evidence/m31-review.</summary>
    public class ReviewFixTests
    {
        RunScreen _run;
        Bootstrap _boot;
        PrepareScreen _screen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        static Rect World(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[0].y, c[2].y), Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[0].y, c[2].y));
        }

        static bool Inside(Rect inner, Rect outer) =>
            inner.xMin >= outer.xMin - 0.01f && inner.xMax <= outer.xMax + 0.01f && inner.yMin >= outer.yMin - 0.01f && inner.yMax <= outer.yMax + 0.01f;

        // 1) the summary, the WAVE badge and the "New: …" line share one card; the clear banner leaves with the popup.
        [UnityTest]
        public IEnumerator Info_SitsInOneCard_ClearBannerGoesWithThePopup()
        {
            Assert.That(_boot.Flow.StartBattle(), Is.True);
            _boot.Flow.Run.Hp = 100000;
            for (int i = 0; i < 60 * 180 && _boot.Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return null;
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            Assert.That(_run.ClearBanner.Showing, Is.False, "no fading banner over the card");
            var card = World(_run.InfoCard.rectTransform);
            Assert.That(Inside(World(_run.WavePanel.Badge.GetComponent<RectTransform>()), card), Is.True, "badge in the card");
            foreach (var t in new[] { _run.SummaryText, _run.ThreatText })
            {
                Assert.That(t.text, Is.Not.Empty);
                Assert.That(Inside(World(t.rectTransform), card), Is.True, $"'{t.text}' in the card");
            }
            Assert.That(World(_run.SummaryText.rectTransform).Overlaps(World(_run.WavePanel.Badge.GetComponent<RectTransform>())), Is.False);
            var dev = _run.Hud.DevButton;
            if (dev.gameObject.activeInHierarchy) Assert.That(World((RectTransform)dev.transform).Overlaps(card), Is.False, "clear of the DEV chip");
        }

        // 3) enemies stay on screen where they can be hit; few plain numbers at once.
        [UnityTest]
        public IEnumerator Battle_EnemiesInView_NumbersCapped()
        {
            var view = _run.Battle;
            var map = new FieldMapper(((RectTransform)view.transform).rect.width, 600f);
            float atOne = map.ToLocal(new Vec2(1f, 0.6f)).x + map.EnemyWidth(0.6f, false) / 2f;
            Assert.That(atOne, Is.LessThanOrEqualTo(map.Width + 0.5f), "a hittable enemy is whole on screen");
            var pool = view.GetComponentInChildren<FloatingTextPool>();
            for (int i = 0; i < 20; i++) pool.ShowHit(100 + i, 5, false, new Vector2(500f, 600f));
            Assert.That(pool.LiveHits(), Is.LessThanOrEqualTo(FloatingTextPool.MaxLiveHits));
            pool.ShowHit(999, 50, true, new Vector2(500f, 600f));
            Assert.That(pool.LiveHits(), Is.EqualTo(FloatingTextPool.MaxLiveHits + 1), "a crit still shows");
            pool.Ceiling = 2000f; // a banner over everything: labels already up are cleared
            yield return null;
            Assert.That(pool.LiveHits(), Is.EqualTo(0));
            pool.Ceiling = 0f;
        }

        // 6) every shop offer is named.
        [UnityTest]
        public IEnumerator Shop_EveryOfferHasAName()
        {
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                var name = _run.Shop.NameText(i);
                Assert.That(name.text, Is.Not.Empty, $"card {i}");
                Assert.That(name.preferredWidth, Is.LessThanOrEqualTo(name.rectTransform.rect.width + 1f), $"'{name.text}' fits");
            }
        }

        // 7) the defeat header's line follows the wave reached.
        [UnityTest]
        public IEnumerator Defeat_LineFollowsTheWaveReached()
        {
            Assert.That(ResultPanel.DefeatLine(1, 5), Is.Not.EqualTo("SO CLOSE!"));
            Assert.That(ResultPanel.DefeatLine(5, 5), Is.EqualTo("SO CLOSE!"));
            Assert.That(ResultPanel.DefeatLine(4, 5), Is.EqualTo("SO CLOSE!"));
            Assert.That(ResultPanel.DefeatLine(3, 5), Is.EqualTo("GOOD EFFORT!"));
            Assert.That(ResultPanel.DefeatLine(2, 5), Is.EqualTo("NICE TRY!"));
            Assert.That(ResultPanel.DefeatLine(1, 5), Is.EqualTo("KEEP GOING!"));
            _run.Result.Show(new ResultInfo { Won = false, Title = "Defeat", Wave = 1, WaveCount = 5, Coins = 3 });
            yield return null;
            Assert.That(_run.Result.HeaderLine, Is.EqualTo(ResultPanel.DefeatLine(1, 5)));
            Assert.That(_run.Result.HeaderSprite, Is.SameAs(KitArt.Popup("header-defeat-blank")), "the art's own SO CLOSE! is gone");
        }

        // 4) the collection grid is centred and its names stay on the cream.
        [UnityTest]
        public IEnumerator Collection_GridCentred_NamesInsideTheirCards_OneBack()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            foreach (var c in "MCQA") _boot.Settings.MarkSeen(c);
            _run.Collection.Show();
            yield return null;
            var col = _run.Collection;
            float minX = float.MaxValue, maxX = float.MinValue;
            for (int i = 0; i < col.CardCount; i++)
            {
                var r = World((RectTransform)col.Card(i).transform);
                minX = Mathf.Min(minX, r.xMin); maxX = Mathf.Max(maxX, r.xMax);
                var name = col.Card(i).transform.Find("Name").GetComponent<Text>();
                var nr = World(name.rectTransform);
                Assert.That(nr.yMin, Is.GreaterThan(r.yMin + r.height * 0.18f), $"card {i}: name above the bottom rim");
            }
            var inner = World(col.BoardInnerRect);
            Assert.That((minX + maxX) / 2f, Is.EqualTo(inner.center.x).Within(inner.width * 0.02f), "grid centred on the board");
            var round = col.transform.Find("Back");
            Assert.That(round == null || !round.gameObject.activeSelf, Is.True, "one back button (the pill)");
        }

        // 8) M33: the quit buttons sit on the bottom wooden band (like pause), the body ends right under them.
        [UnityTest]
        public IEnumerator Quit_ButtonsOnTheWoodBand_BodyHugsThem()
        {
            _run.QuitPopup.Show();
            yield return null;
            var body = World((RectTransform)_run.QuitPopup.transform.Find("Panel/Body"));
            var stay = World((RectTransform)_run.QuitPopup.StayButton.transform);
            var line = World((RectTransform)_run.QuitPopup.transform.Find("Panel/Line"));
            float band = body.height * 150f / (2f * 150f + 116f); // the bottom 9-slice band's share of the body
            float wood = band * 140f / 176f;
            Assert.That(stay.yMin, Is.GreaterThanOrEqualTo(body.yMin - 0.01f), "inside the body");
            Assert.That(stay.yMax, Is.LessThanOrEqualTo(body.yMin + wood + stay.height * 0.25f), "on the wood, off the cream's dashed rim");
            Assert.That(stay.center.y, Is.LessThan(body.yMin + band), "on the wood band, not on the cream");
            Assert.That(stay.yMin - body.yMin, Is.LessThan(band * 0.5f), "no empty wood under them");
            Assert.That(line.yMin, Is.GreaterThan(stay.yMax), "the line above the buttons");
        }

        // M33: status words float above the bodies, briefly, a few at a time.
        [UnityTest]
        public IEnumerator Words_AboveTheBodies_FewAndShort()
        {
            yield return null;
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>(true);
            for (int i = 0; i < 6; i++) pool.Spawn("DODGE", new Vector2(300f + i * 5f, 700f), Color.white, 30, flavor: true);
            Assert.That(pool.LiveWords(), Is.EqualTo(FloatingTextPool.MaxLiveWords));
            Assert.That(FloatingTextPool.WordLife, Is.LessThan(0.6f));
            pool.Clear();
            for (int i = 0; i < 4; i++) pool.Spawn("IMMUNE", new Vector2(300f + i * 200f, 700f), Color.white, 30);
            Assert.That(pool.LiveWords(), Is.EqualTo(4), "messages the player needs are never dropped");
            pool.Clear();
            pool.WordFloor = 400f;
            pool.Spawn("SQUEAK!", new Vector2(500f, 900f), Color.white, 34, flavor: true);
            bool above = false;
            for (int i = FloatingTextPool.HitSlotCount; i < FloatingTextPool.HitSlotCount + 8; i++)
                if (pool.IsLive(i)) above |= pool.Box(i).center.y <= 400f + 1f;
            Assert.That(above, Is.True, "a word in the crowd floats over the front lane's heads");
            pool.Clear();
            pool.Spawn("DODGE", new Vector2(500f, 900f), Color.white, 36, flavor: true);
            pool.Spawn("TIED!", new Vector2(500f, 900f), Color.white, 30, flavor: true);
            for (int a = FloatingTextPool.HitSlotCount; a < FloatingTextPool.HitSlotCount + 8; a++)
                for (int b = a + 1; b < FloatingTextPool.HitSlotCount + 8; b++)
                    if (pool.IsLive(a) && pool.IsLive(b)) Assert.That(pool.Box(a).Overlaps(pool.Box(b)), Is.False, "words never stack");
            for (int a = FloatingTextPool.HitSlotCount; a < FloatingTextPool.HitSlotCount + 8; a++)
                if (pool.IsLive(a)) Assert.That(pool.Box(a).center.y, Is.LessThanOrEqualTo(400f + 1f), "no word below the floor (on the bodies)");
        }
    }
}
