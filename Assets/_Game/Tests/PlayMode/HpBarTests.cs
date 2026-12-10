using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>User playtest: at low HP the red fill turned into a squashed blob. The 9-sliced fill keeps its full length and is clipped.</summary>
    public class HpBarTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        [UnityTest]
        public IEnumerator LowHp_FillIsClippedNotSquashed()
        {
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            var hud = Object.FindFirstObjectByType<RunScreen>().Hud;
            boot.Flow.Run.Hp = 5; // 5 of 100
            hud.Render(boot.Flow.Run);
            yield return new WaitForSecondsRealtime(1.2f); // the drain animation settles
            Assert.That(hud.FillVisibleWidth, Is.EqualTo(hud.BarWidth * 0.05f).Within(hud.BarWidth * 0.02f), "shows 5%");
            Assert.That(hud.FillArtWidth, Is.EqualTo(hud.BarWidth).Within(1f), "the 9-sliced art keeps its whole length (no blob)");
        }
    }
}
