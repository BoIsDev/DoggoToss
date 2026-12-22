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
            _run.FinishClearHold(); // M35: past the field's beat
            yield return null;
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            Assert.That(_run.ClearBanner.Showing, Is.False, "no fading banner over the card");
            var card = World(_run.InfoCard.rectTransform);
            Assert.That(Inside(World(_run.WavePanel.Badge.GetComponent<RectTransform>()), card), Is.True, "badge in the card");
            foreach (var t in new[] { _run.SummaryText, _run.ThreatText })
            {
                if (t == _run.ThreatText && t.text.Length == 0) continue; // M53: level 1 wave 2 is plain slimes, no threat line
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

        // 8) M34: every wooden popup uses one frame — its buttons sit on the bottom wood, the same gap above and below,
        //    clear of the sides and of each other, under the content.
        static void AssertFrame(string what, RectTransform bodyRt, params Button[] buttons)
        {
            var img = bodyRt.GetComponent<Image>();
            Assert.That(img.sprite, Is.Not.Null.And.SameAs(KitArt.Popup(PopupFrame.Sprite)), what + ": the shared frame");
            Assert.That(img.sprite.border, Is.EqualTo(PopupFrame.Border), what + ": the bands the constants were measured on");
            Assert.That(img.pixelsPerUnitMultiplier, Is.EqualTo(PopupFrame.Border.y / PopupFrame.Bottom).Within(0.01f), what + ": drawn at the frame's scale");
            var body = World(bodyRt);
            float s = body.height / bodyRt.rect.height; // world per layout unit
            float woodFrom = body.yMin + PopupFrame.WoodFrom * s, woodTo = body.yMin + PopupFrame.WoodTo * s;
            Rect? prev = null;
            foreach (var bt in buttons.Where(x => x != null && x.gameObject.activeInHierarchy))
            {
                var r = World((RectTransform)bt.transform);
                string n = what + " " + bt.name;
                Assert.That(r.yMin - woodFrom, Is.GreaterThanOrEqualTo(10f * s), n + ": a gap above the bottom rim");
                Assert.That(woodTo - r.yMax, Is.GreaterThanOrEqualTo(10f * s), n + ": a gap under the cream's rim");
                Assert.That(Mathf.Abs((r.yMin - woodFrom) - (woodTo - r.yMax)), Is.LessThan(2f * s), n + ": centred on the wood");
                Assert.That(r.xMin - body.xMin, Is.GreaterThanOrEqualTo(40f * s), n + ": clear of the left side");
                Assert.That(body.xMax - r.xMax, Is.GreaterThanOrEqualTo(40f * s), n + ": clear of the right side");
                if (prev.HasValue) Assert.That(r.Overlaps(prev.Value), Is.False, n + ": not over its neighbour");
                var t = bt.GetComponentInChildren<Text>();
                if (t != null && t.text.Length > 0)
                {
                    Canvas.ForceUpdateCanvases();
                    int size = t.resizeTextForBestFit ? t.cachedTextGenerator.fontSizeUsedForBestFit : t.fontSize;
                    var gs = t.GetGenerationSettings(t.rectTransform.rect.size);
                    gs.fontSize = size; gs.resizeTextForBestFit = false;
                    float need = new TextGenerator().GetPreferredWidth(t.text, gs) / t.pixelsPerUnit;
                    Assert.That(need, Is.LessThanOrEqualTo(t.rectTransform.rect.width + 0.5f), n + ": the word fits inside the pill's ends");
                    Assert.That(t.cachedTextGenerator.lineCount, Is.EqualTo(1), n + ": one line, not wrapped");
                    Assert.That(t.rectTransform.rect.width, Is.LessThanOrEqualTo(((RectTransform)bt.transform).rect.width - 40f), n + ": padded off the ends");
                }
                prev = r;
            }
        }

        [UnityTest]
        public IEnumerator Popups_ButtonsOnTheBottomWood_EvenMargins()
        {
            _run.QuitPopup.Show();
            yield return null;
            var q = _run.QuitPopup;
            AssertFrame("quit", (RectTransform)q.transform.Find("Panel/Body"), q.StayButton, q.QuitButton);
            Assert.That(World((RectTransform)q.transform.Find("Panel/Line")).yMin, Is.GreaterThan(World((RectTransform)q.StayButton.transform).yMax),
                "the line above the buttons");
            q.Hide();

            foreach (bool battle in new[] { false, true })
            {
                _run.Settings.Show(null, battle: battle);
                yield return null;
                var p = _run.Settings;
                AssertFrame(battle ? "pause" : "settings", (RectTransform)p.transform.Find("Panel/Body"),
                    p.HomeButton, p.CloseButton, p.ResumeButton, p.RestartButton);
                p.HideSilently();
            }

            foreach (bool won in new[] { true, false })
            {
                _run.Result.Show(new ResultInfo { Won = won, Title = won ? "Victory" : "Defeat", Wave = 3, WaveCount = 5, Coins = 3 });
                yield return new WaitForSecondsRealtime(1.5f); // past the pop-in (PLAY AGAIN follows the panel's scale)
                var r = _run.Result;
                AssertFrame(won ? "victory" : "defeat", (RectTransform)r.Panel.Find("Body"), r.HomeButton, r.PlayAgain, r.ViewBag);
            }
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

        // Windows review of m37-review: M34's best fit capped every pill word at 38, so the big BATTLE (64) shrank
        // and its ▶-plus-word centring (measured at 64) drifted off the pill's middle.
        [UnityTest]
        public IEnumerator BigPill_WordKeepsItsSize()
        {
            yield return null;
            var t = _run.BattleButton.GetComponentInChildren<Text>();
            Canvas.ForceUpdateCanvases();
            // M59: a narrow pill (a landscape window, a tablet) shrinks the word, but only until ▶ BATTLE fits its face.
            float pill = ((RectTransform)_run.BattleButton.transform).sizeDelta.x;
            Assert.That(t.fontSize > 38 || t.preferredWidth > pill * 0.45f, "BATTLE is big for its pill: " + t.fontSize);
            Assert.That(t.preferredWidth, Is.LessThan(pill * 0.8f), "BATTLE stays on its pill");
            Assert.That(t.resizeTextMaxSize, Is.GreaterThanOrEqualTo(t.fontSize), "best fit may not cap it below its size");
            Assert.That(t.resizeTextForBestFit, Is.False, "drawn at its size: best fit had shrunk BATTLE to 14");
            var play = _run.Home.PlayButton.GetComponentInChildren<Text>();
            Assert.That(play.fontSize, Is.GreaterThan(38), "PLAY is a big pill");
            Assert.That(play.resizeTextForBestFit, Is.False);
        }
    }
}
