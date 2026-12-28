using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M62: the faults found by playing the Android build stay fixed.</summary>
    public class M62DeviceTests
    {
        RunScreen _run;
        Keyboard _virtual, _onScreen;
        InputSettings.BackgroundBehavior _background;
        InputSettings.EditorInputBehaviorInPlayMode _editor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // A batch-mode editor has no focused game view: without this the keys never reach the game.
            _background = InputSystem.settings.backgroundBehavior;
            _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_virtual != null) InputSystem.RemoveDevice(_virtual);
            if (_onScreen != null) InputSystem.RemoveDevice(_onScreen);
            _virtual = _onScreen = null;
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
            SettingsTests.ClearPrefs();
        }

        static Rect World(Transform t)
        {
            var c = new Vector3[4];
            ((RectTransform)t).GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        [UnityTest]
        public IEnumerator FirstBack_FromAKeyboardThatIsNotCurrent_DownAndUpInOneFrame_Counts()
        {
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            Assert.That(_run.Home.IsShown, Is.False);
            _virtual = InputSystem.AddDevice<Keyboard>("Virtual"); // Android lists it first; Back comes from it
            _onScreen = InputSystem.AddDevice<Keyboard>("OnScreen");
            yield return null;
            Assert.That(Keyboard.current, Is.Not.SameAs(_virtual));
            InputSystem.QueueStateEvent(_virtual, new KeyboardState(Key.Escape));
            InputSystem.QueueStateEvent(_virtual, new KeyboardState());
            yield return null;
            yield return null;
            Assert.That(_run.Home.IsShown, Is.True, "the first Back goes Home");
        }

        [UnityTest]
        public IEnumerator QuitPopup_TellsTheTruth_TitleInsideThePlank()
        {
            _run.QuitPopup.Show();
            yield return null;
            var panel = _run.QuitPopup.transform.Find("Panel");
            var line = panel.Find("Line").GetComponent<Text>();
            Assert.That(line.text, Does.Not.Contain("run is saved"), "M49: leaving the game ends the run");
            Assert.That(line.preferredHeight, Is.LessThanOrEqualTo(line.rectTransform.rect.height));
            var title = panel.Find("Plaque/Title").GetComponent<Text>();
            Assert.That(title.preferredWidth, Is.LessThanOrEqualTo(((RectTransform)panel.Find("Plaque")).rect.width * 0.8f));
        }

        [UnityTest]
        public IEnumerator VictoryStars_CentredOnThePanel_ArtFillsItsSquare()
        {
            _run.Result.Show(new ResultInfo { Won = true, Title = "Victory", Wave = 5, WaveCount = 5, Stars = 3, Coins = 3 });
            yield return new WaitForSecondsRealtime(3f);
            foreach (var name in new[] { "star", "star-empty" })
            {
                var tex = new Texture2D(2, 2);
                tex.LoadImage(System.IO.File.ReadAllBytes($"Assets/_Game/Resources/Kit/Popup/{name}.png"));
                int min = tex.width, max = 0;
                for (int x = 0; x < tex.width; x++)
                    for (int y = 0; y < tex.height; y++)
                        if (tex.GetPixel(x, y).a > 0.16f) { min = Mathf.Min(min, x); max = Mathf.Max(max, x); }
                Assert.That((min + max + 1) / 2f, Is.EqualTo(tex.width / 2f).Within(3f), name + ": no blank side");
                Object.Destroy(tex);
            }
            Image star = null;
            foreach (var i in _run.Result.GetComponentsInChildren<Image>()) if (i.name == "Star1") star = i;
            Assert.That(star, Is.Not.Null);
            Assert.That(World(star.transform).center.x, Is.EqualTo(World(star.transform.parent).center.x).Within(1.5f));
        }

        [UnityTest]
        public IEnumerator ThreatLine_TwoLines_ClearOfTheCardBorder()
        {
            yield return null;
            var s = _run.transform.lossyScale.x;
            Assert.That(World(_run.ThreatText.transform).yMin - World(_run.InfoCard.transform).yMin, Is.GreaterThanOrEqualTo(15f * s));
        }
    }
}
