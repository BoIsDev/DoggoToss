using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M27: what the 8-device screenshots showed — checked here on the test window (a wide 4:3-ish screen).</summary>
    public class DeviceLayoutTests
    {
        RunScreen _run;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
        }

        [TearDown]
        public void TearDown()
        {
            SafeAreaFitter.SimulatedInsets = null;
            SettingsTests.ClearPrefs();
        }

        [UnityTest]
        public IEnumerator WideScreen_StatsValuesAndPanelLabelsFit()
        {
            yield return null;
            Assert.That(_run.StatsBar.AllFit, Is.True, "24 · 1.2/s · 5% · 0 inside their slots (fold-open / iPad overlapped)");
            foreach (var name in new[] { "BACKPACK", "STASH", "SUPPLIES" })
            {
                Text label = null;
                foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)) if (t.text == name) label = t;
                Assert.That(label, Is.Not.Null, name);
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 1f), $"{name} on one line");
            }
        }

        [UnityTest]
        public IEnumerator Notch_PopupDimsCoverTheBandsOutsideTheSafeArea()
        {
            SafeAreaFitter.SimulatedInsets = new Vector4(0f, 0.05f, 0f, 0.08f); // an iPhone's island + home indicator
            yield return null;
            yield return null;
            foreach (var dim in new Graphic[] { _run.WavePanel.Dim, _run.Settings.GetComponent<Graphic>() })
            {
                if (dim == _run.Settings.GetComponent<Graphic>()) _run.Hud.SettingsButton.onClick.Invoke();
                yield return null;
                var bleed = dim.GetComponent<DimBleed>();
                Assert.That(bleed, Is.Not.Null, dim.name);
                Assert.That(bleed.StripColor, Is.EqualTo(dim.color), $"{dim.name}: the bands match the dim");
                var stage = new Vector3[4];
                ((RectTransform)dim.transform).GetWorldCorners(stage);
                var top = new Vector3[4];
                ((RectTransform)dim.transform.Find("Bleed0")).GetWorldCorners(top);
                Assert.That(top[0].y, Is.EqualTo(stage[1].y).Within(0.01f), "the top band starts where the dim ends");
            }
        }
    }
}
