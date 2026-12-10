using System.Collections;
using System.Linq;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M24 screenshots: Home with COLLECTION, the collection with a few kinds met, a known and an unknown card. Explicit.</summary>
    [Explicit]
    public class CollectionGallery
    {
        [TearDown]
        public void TearDown() => Bootstrap.ShowHomeOnLaunch = false;

        [UnityTest]
        public IEnumerator CaptureCollection([Values("1080x1920", "1536x2048", "1080x2400")] string size)
        {
            var wh = size.Split('x');
            SettingsTests.ResetPrefs(tutorialDone: true);
            Bootstrap.ShowHomeOnLaunch = true;
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(int.Parse(wh[0]), int.Parse(wh[1]), "docs/superpowers/evidence/m24/" + size);
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            foreach (var c in "MCAQT") boot.Settings.MarkSeen(c);
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("home");
            run.Home.CollectionButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("collection");
            var col = run.Collection;
            col.Card(Enumerable.Range(0, col.CardCount).First(i => col.CodeOf(i) == 'A')).onClick.Invoke();
            yield return null;
            bot.Screenshot("collection-bat");
            col.Card(Enumerable.Range(0, col.CardCount).First(i => col.CodeOf(i) == 'K')).onClick.Invoke();
            yield return null;
            bot.Screenshot("collection-unknown-boss");
            bot.SaveLog();
        }
    }
}
