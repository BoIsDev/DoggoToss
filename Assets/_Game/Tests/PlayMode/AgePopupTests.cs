using System;
using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M64: the first launch asks the birth year (neutral, once); no ads before the answer.</summary>
    public class AgePopupTests
    {
        RunScreen _run;
        Bootstrap _boot;
        AgePopup Age => _run.AgePopup;

        IEnumerator Launch()
        {
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ClearPrefs();
            AgePopup.NowYear = () => 2026;
            Bootstrap.ShowHomeOnLaunch = true;
            yield return Launch();
        }

        [TearDown]
        public void TearDown()
        {
            AgePopup.NowYear = () => DateTime.Now.Year;
            Bootstrap.ShowHomeOnLaunch = false;
            SettingsTests.ClearPrefs();
        }

        void Type(string digits) { foreach (char c in digits) Age.Key(c - '0').onClick.Invoke(); }

        [UnityTest]
        public IEnumerator FirstLaunch_AsksOnce_AndKeepsOnlyTheGroup()
        {
            Assert.That(Age.IsShown, Is.True);
            Assert.That(Age.transform.GetSiblingIndex(), Is.GreaterThan(_run.Home.transform.GetSiblingIndex()), "over Home");
            Assert.That(Age.Typed, Is.Empty, "neutral: nothing filled in");
            Assert.That(Age.OkButton.interactable, Is.False);
            Assert.That(AdService.Ready, Is.False, "age unknown: no ads");
            Type("20189"); // the fifth digit is ignored
            Assert.That(Age.Typed, Is.EqualTo("2018"));
            Age.OkButton.onClick.Invoke();
            Assert.That(Age.IsShown, Is.False);
            Assert.That(_run.Home.IsShown, Is.True);
            Assert.That(_boot.Settings.Age, Is.EqualTo(AgeGroup.Child));
            Assert.That(AdService.Audience, Is.EqualTo(AgeGroup.Child));
            Assert.That(AdService.Ready, Is.True);
            Assert.That(PlayerPrefs.GetInt(GameSettings.AgeKey), Is.EqualTo((int)AgeGroup.Child));
            yield return Launch();
            Assert.That(Age.IsShown, Is.False, "never asked again");
            Assert.That(AdService.Audience, Is.EqualTo(AgeGroup.Child));
        }

        [UnityTest]
        public IEnumerator ImpossibleYear_AsksAgain_DeleteFixesATypo()
        {
            Type("2050");
            Age.OkButton.onClick.Invoke();
            Assert.That(Age.IsShown, Is.True);
            Assert.That(Age.Line, Does.Contain("check the year"));
            Assert.That(Age.Typed, Is.Empty);
            Assert.That(_boot.Settings.Age, Is.EqualTo(AgeGroup.Unknown));
            Type("1991");
            Age.DeleteButton.onClick.Invoke();
            Assert.That(Age.OkButton.interactable, Is.False);
            Type("0");
            Age.OkButton.onClick.Invoke();
            Assert.That(_boot.Settings.Age, Is.EqualTo(AgeGroup.Adult));
            yield return null;
        }

        [UnityTest]
        public IEnumerator LaidOutAnewWhileSpringingIn_EndsAtTheNewSize()
        {
            Age.Layout(1080f, 500f); // the first frames of a launch, or a rotation
            Age.Show(null);
            yield return null;
            float small = Age.PanelScale;
            Age.Layout(1080f, 1920f);
            yield return new WaitForSecondsRealtime(PopIn.PanelTime + 0.2f);
            Assert.That(small, Is.LessThan(0.7f));
            Assert.That(Age.PanelScale, Is.EqualTo(1f).Within(1e-3f));
        }

        [UnityTest]
        public IEnumerator Back_CannotSkipTheQuestion()
        {
            _run.Back();
            Assert.That(_run.QuitPopup.IsShown, Is.True, "back offers to quit, over the question");
            Assert.That(_run.QuitPopup.transform.GetSiblingIndex(), Is.GreaterThan(Age.transform.GetSiblingIndex()));
            _run.Back();
            Assert.That(_run.QuitPopup.IsShown, Is.False);
            Assert.That(Age.IsShown, Is.True);
            yield return Launch();
            Assert.That(Age.IsShown, Is.True, "closed without an answer: asked at the next launch");
        }
    }
}
