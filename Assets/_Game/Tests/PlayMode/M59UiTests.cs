using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M59: the faults of the full UI audit (UiAudit) stay fixed.</summary>
    public class M59UiTests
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
        public void TearDown()
        {
            SafeAreaFitter.SimulatedInsets = null;
            SettingsTests.ClearPrefs();
        }

        static Rect World(Transform t)
        {
            var c = new Vector3[4];
            ((RectTransform)t).GetWorldCorners(c);
            return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), c[0].y, Mathf.Max(c[0].x, c[2].x), c[2].y);
        }

        [UnityTest]
        public IEnumerator SettingsToggles_AreCentredOnTheirRows_WithOneRightEdge()
        {
            var s = _run.Settings;
            s.Show(null);
            yield return null;
            float right = World(s.MusicToggle.transform).xMax, tol = 1.5f * s.transform.lossyScale.x;
            foreach (var b in new[] { s.MusicToggle, s.SoundToggle, s.VibrationToggle, s.ReduceMotionToggle })
            {
                var art = b.image.sprite.rect; // the art fills its rect: no blank side shifts it
                var r = ((RectTransform)b.transform).rect;
                Assert.That(art.width / art.height, Is.EqualTo(r.width / r.height).Within(0.05f), b.transform.parent.name);
                Assert.That(World(b.transform).center.y, Is.EqualTo(World(b.transform.parent).center.y).Within(tol), b.transform.parent.name);
                Assert.That(World(b.transform).xMax, Is.EqualTo(right).Within(tol), b.transform.parent.name);
            }
        }

        [UnityTest]
        public IEnumerator FullScreenArt_CoversTheNotchBands()
        {
            SafeAreaFitter.SimulatedInsets = new Vector4(0f, 0.04f, 0f, 0.07f);
            yield return null;
            yield return null;
            yield return null;
            var canvas = _screen.Stage.GetComponentInParent<Canvas>().rootCanvas.transform;
            var screen = World(canvas);
            float tol = 1f * canvas.lossyScale.x;
            int seen = 0;
            foreach (var img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (img.name != "Meadow" && img.name != "Trail") continue;
                if (img.transform.parent.name != "Home" && img.transform.parent.name != "Collection" && img.transform.parent.name != "LevelMap") continue;
                seen++;
                var r = World(img.transform);
                if (img.name == "Trail") // on wide windows the art is smaller, with sky over it and grass under it
                    foreach (var part in new[] { "Sky", "Ground" })
                    {
                        var e = World(img.transform.parent.Find(part));
                        if (e.height > tol) r = Rect.MinMaxRect(r.xMin, Mathf.Min(r.yMin, e.yMin), r.xMax, Mathf.Max(r.yMax, e.yMax));
                    }
                Assert.That(r.yMax, Is.GreaterThanOrEqualTo(screen.yMax - tol), img.transform.parent.name + " top");
                Assert.That(r.yMin, Is.LessThanOrEqualTo(screen.yMin + tol), img.transform.parent.name + " bottom");
            }
            Assert.That(seen, Is.EqualTo(3), "Home, Collection and the level map");
        }

        [UnityTest]
        public IEnumerator PillIcon_AndItsWord_AreOneCentredGroup()
        {
            yield return null;
            var pill = ResultPanel.PillButton(_screen.Stage, "P", "PLAY", "button-green", () => { }, out var label);
            UiFactory.Place((RectTransform)pill.transform, 0f, 0f, 400f, 100f);
            var icon = UiFactory.Image("Icon", pill.transform, Color.white);
            foreach (var word in new[] { "PLAY", "CONTINUE", "A VERY LONG WORD INDEED" })
                foreach (bool mirrored in new[] { false, true })
                {
                    label.text = word;
                    icon.rectTransform.localScale = new Vector3(mirrored ? -1f : 1f, 1f, 1f);
                    ResultPanel.GroupPill(label, icon, 38, 0.56f, mirrored);
                    var p = World(pill.transform);
                    float k = pill.transform.lossyScale.x, left = World(icon.transform).xMin, w = label.preferredWidth * k;
                    float textLeft = World(label.transform).center.x - w / 2f, right = textLeft + w;
                    Assert.That(left - p.xMin, Is.EqualTo(p.xMax - right).Within(1.5f * k), word + ": equal ends");
                    Assert.That(left - p.xMin, Is.GreaterThan(20f * k), word + ": clear of the rounded end");
                    Assert.That(textLeft, Is.GreaterThan(World(icon.transform).xMax + 5f * k), word + ": the icon is off the word");
                }
            Object.Destroy(pill.gameObject);
        }

        [UnityTest]
        public IEnumerator CollectionStats_StayOnOneLine()
        {
            var c = Object.FindFirstObjectByType<CollectionScreen>(FindObjectsInactive.Include);
            c.DetailStatsText.text = "HP: x1.3 | SPEED: x0.75 | ARMOR: 3 | DMG: 40"; // the turtle, the longest line
            foreach (var size in new[] { new Vector2(1080f, 1920f), new Vector2(1080f, 2100f), new Vector2(1440f, 1920f) })
            {
                c.Layout(size.x, size.y);
                yield return null;
                var t = c.DetailStatsText;
                Assert.That(t.preferredWidth, Is.LessThanOrEqualTo(t.rectTransform.sizeDelta.x), "at " + size + ": " + t.text);
                Assert.That(t.horizontalOverflow, Is.EqualTo(HorizontalWrapMode.Overflow));
            }
        }

        [UnityTest]
        public IEnumerator SoldAndPrices_FitNarrowShopCards()
        {
            yield return null;
            foreach (float width in new[] { 330f, 400f, 600f }) // the Supplies' width on a fold, a tablet and a phone
            {
                _run.Shop.Layout(0f, 0f, width, 100f);
                for (int i = 0; i < 3; i++)
                {
                    var card = _run.Shop.PriceChip(i).parent;
                    var sold = card.Find("Sold/Label").GetComponent<Text>();
                    Assert.That(sold.horizontalOverflow, Is.EqualTo(HorizontalWrapMode.Overflow));
                    Assert.That(sold.preferredWidth, Is.LessThanOrEqualTo(((RectTransform)card).sizeDelta.x), "SOLD on one line at " + width);
                    var price = _run.Shop.PriceText(i);
                    price.text = "10";
                    Assert.That(price.preferredWidth, Is.LessThanOrEqualTo(price.rectTransform.sizeDelta.x + 1f), "a two-digit price at " + width);
                }
            }
        }
    }
}
