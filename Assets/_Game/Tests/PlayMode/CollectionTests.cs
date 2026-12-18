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
    /// <summary>M24 (step 4, Flow mockup): the enemy collection — met kinds in colour with their facts, the rest "???".</summary>
    public class CollectionTests
    {
        RunScreen _run;
        Bootstrap _boot;
        CollectionScreen Col => _run.Collection;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Bootstrap.ShowHomeOnLaunch = true;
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
        }

        [UnityTest]
        public IEnumerator FoundLine_CentredAndBigLikeTheTitle()
        {
            // M50 (user): "n/12 FOUND" was small, brown and read off-centre: now white with the ink outline, near title size.
            _run.Home.CollectionButton.onClick.Invoke();
            yield return null;
            var found = Col.FoundText;
            var root = (RectTransform)Col.transform;
            var c = found.rectTransform.TransformPoint(found.rectTransform.rect.center);
            float cx = root.InverseTransformPoint(c).x - root.rect.xMin;
            Assert.That(cx, Is.EqualTo(root.rect.width / 2f).Within(1f), "centred on the screen");
            Assert.That(found.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(found.fontSize, Is.GreaterThanOrEqualTo(Col.TitleText.fontSize * 0.8f), "about as big as COLLECTION");
            Assert.That(found.color, Is.EqualTo(Color.white));
            Assert.That(found.GetComponent<Outline>(), Is.Not.Null);
            Assert.That(found.preferredWidth, Is.LessThanOrEqualTo(found.rectTransform.rect.width), "fits on one line");
            Assert.That(found.preferredHeight, Is.LessThanOrEqualTo(found.rectTransform.rect.height + 1f));

            // M50b (user: "vẫn bị lệch"): it sat across the board's stitched seam; now it is centred in the wooden header band.
            float Top(RectTransform r) => root.rect.yMax - root.InverseTransformPoint(r.TransformPoint(new Vector3(0f, r.rect.yMax))).y;
            float Bottom(RectTransform r) => root.rect.yMax - root.InverseTransformPoint(r.TransformPoint(new Vector3(0f, r.rect.yMin))).y;
            float boardTop = Top(Col.BoardRect);
            float band = CollectionScreen.HeaderBand(Col.BoardRect.rect.width);
            float mid = (Top(found.rectTransform) + Bottom(found.rectTransform)) / 2f;
            Assert.That(mid, Is.EqualTo(boardTop + band / 2f).Within(1f), "centred in the header band");
            Assert.That(boardTop + band / 2f + found.preferredHeight / 2f, Is.LessThanOrEqualTo(boardTop + band), "the letters clear the seam");
            Assert.That(Top(Col.TrackRect), Is.GreaterThanOrEqualTo(boardTop + band), "the progress bar starts under the seam");
        }

        [UnityTest]
        public IEnumerator HomeOpensIt_TwelveKinds_TheTwoSlimesKnown()
        {
            Assert.That(_run.Home.CollectionButton.gameObject.activeSelf, Is.True, "M24: the middle Home button");
            _run.Home.CollectionButton.onClick.Invoke();
            yield return null;
            Assert.That(Col.IsShown, Is.True);
            Assert.That(Col.CardCount, Is.EqualTo(11), "every kind but the summoned children and the hidden fish (M51)");
            Assert.That(Enumerable.Range(0, Col.CardCount).Any(i => Col.CodeOf(i) == 'F'), Is.False, "M51: no fish card");
            Assert.That(Col.FoundLabel, Is.EqualTo("2/11 FOUND"));
            for (int i = 0; i < Col.CardCount; i++)
            {
                bool known = Col.CodeOf(i) == 'B' || Col.CodeOf(i) == 'R';
                Assert.That(Col.IsKnown(i), Is.EqualTo(known), Col.CodeOf(i).ToString());
                Assert.That(Col.NameOf(i), Is.EqualTo(known ? _boot.Balance.Enemy(Col.CodeOf(i)).Name : "???"));
            }
            Col.BackButton.onClick.Invoke();
            Assert.That(Col.IsShown, Is.False);
            Assert.That(_run.Home.IsShown, Is.True, "back to Home");
        }

        [UnityTest]
        public IEnumerator MetEnemies_ShowTheirFacts_UnknownOnesInviteToMeetThem()
        {
            _boot.Settings.MarkSeen('A');
            _run.Home.CollectionButton.onClick.Invoke();
            yield return null;
            Assert.That(Col.FoundLabel, Is.EqualTo("3/11 FOUND"));
            int bat = Enumerable.Range(0, Col.CardCount).First(i => Col.CodeOf(i) == 'A');
            Col.Card(bat).onClick.Invoke();
            Assert.That(Col.DetailName, Is.EqualTo("Bat"));
            StringAssert.Contains("Frisbee", Col.DetailText, "what it does");
            StringAssert.Contains("DMG: 20", Col.DetailStats);
            int boar = Enumerable.Range(0, Col.CardCount).First(i => Col.CodeOf(i) == 'O');
            Col.Card(boar).onClick.Invoke();
            Assert.That(Col.DetailName, Is.EqualTo("???"));
            StringAssert.Contains("Not met yet", Col.DetailText);
            Assert.That(Col.DetailStats, Is.Empty, "no spoilers");
        }

        [UnityTest]
        public IEnumerator Texts_FitTheirBoxes()
        {
            foreach (var c in "RMCQATOFPIK") _boot.Settings.MarkSeen(c);
            _run.Home.CollectionButton.onClick.Invoke();
            yield return null;
            for (int i = 0; i < Col.CardCount; i++)
            {
                Col.Card(i).onClick.Invoke();
                foreach (var t in Col.GetComponentsInChildren<Text>())
                {
                    if (string.IsNullOrEmpty(t.text)) continue;
                    var r = t.rectTransform.rect;
                    if (t.horizontalOverflow != HorizontalWrapMode.Wrap)
                        Assert.That(t.preferredWidth, Is.LessThanOrEqualTo(r.width + 1f), $"'{t.text}' too wide");
                    Assert.That(t.preferredHeight, Is.LessThanOrEqualTo(r.height + 1f), $"'{t.text}' too tall");
                }
            }
        }

        [UnityTest]
        public IEnumerator DetailPicture_StaysInsideThePanel_EvenWhenMirrored()
        {
            _boot.Settings.MarkSeen('A'); // the bat's art faces right: it is mirrored to face Doggo
            _run.Home.CollectionButton.onClick.Invoke();
            yield return null;
            Col.Card(Enumerable.Range(0, Col.CardCount).First(i => Col.CodeOf(i) == 'A')).onClick.Invoke();
            var panel = World(Col.DetailRect);
            var icon = World(Col.DetailIconRect);
            Assert.That(icon.xMin >= panel.xMin - 0.01f && icon.xMax <= panel.xMax + 0.01f, Is.True, $"picture {icon} inside the panel {panel}");
        }

        [UnityTest]
        public IEnumerator Fix_Stats_ReadTheSameInEveryLanguage_AndTheSelectedCardShows()
        {
            var was = System.Threading.Thread.CurrentThread.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("vi-VN");
            try
            {
                _boot.Settings.MarkSeen('A');
                _run.Home.CollectionButton.onClick.Invoke();
                yield return null;
                int bat = Enumerable.Range(0, Col.CardCount).First(i => Col.CodeOf(i) == 'A');
                Col.Card(bat).onClick.Invoke();
                StringAssert.Contains("x0.45", Col.DetailStats, "not 'x0,45' on a Vietnamese phone");
                Assert.That(Col.SelectedIndex, Is.EqualTo(bat));
                Assert.That(Col.IsHighlighted(bat), Is.True, "the card the panel talks about is marked");
                Assert.That(Col.IsHighlighted(0), Is.False);
                var card = (RectTransform)Col.Card(bat).transform;
                Assert.That(Col.SelectionFrameShown, Is.True, "user: a clear frame on top of the selected card");
                Assert.That(Col.SelectionFrame.GetSiblingIndex(), Is.GreaterThan(card.GetSiblingIndex()), "drawn above every card");
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = was; }
        }

        [UnityTest]
        public IEnumerator Fix_CardsStayOnTheCreamBoard_PictureInsideTheDetailFrame()
        {
            _run.Home.CollectionButton.onClick.Invoke();
            yield return null;
            var inner = World(Col.BoardInnerRect);
            for (int i = 0; i < Col.CardCount; i++)
            {
                var c = World((RectTransform)Col.Card(i).transform);
                Assert.That(c.yMin >= inner.yMin - 0.01f && c.yMax <= inner.yMax + 0.01f && c.xMin >= inner.xMin - 0.01f && c.xMax <= inner.xMax + 0.01f,
                    Is.True, $"card {i} {c} on the cream inset {inner}");
            }
            var frame = World(Col.DetailInnerRect);
            var icon = World((RectTransform)Col.DetailIconRect.parent);
            Assert.That(frame.Contains(icon.min) && frame.Contains(icon.max), Is.True, $"picture {icon} inside the detail frame {frame}");
        }

        [UnityTest]
        public IEnumerator Grid_HasTheMockupsThreeColumns_OnAPhone()
        {
            _run.Home.CollectionButton.onClick.Invoke();
            yield return null;
            var size = ((RectTransform)_run.transform.parent).rect.size;
            if (size.x / size.y < 0.62f) // a portrait phone (the test window may be wide)
                Assert.That(Col.ColumnCount, Is.EqualTo(3));
            else
                Assert.That(Col.ColumnCount, Is.InRange(3, 4));
        }

        static Rect World(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            float x0 = Mathf.Min(c[0].x, c[2].x), x1 = Mathf.Max(c[0].x, c[2].x), y0 = Mathf.Min(c[0].y, c[2].y), y1 = Mathf.Max(c[0].y, c[2].y);
            return new Rect(x0, y0, x1 - x0, y1 - y0); // min/max: a mirrored rect swaps its corners
        }

    }
}
