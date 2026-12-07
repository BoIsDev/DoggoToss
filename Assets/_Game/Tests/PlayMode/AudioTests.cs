using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    public class AudioTests
    {
        [UnityTest]
        public IEnumerator AudioPool_ManyPlays_NoThrow()
        {
            SettingsTests.ResetPrefs(tutorialDone: true); // never inherit the developer's saved settings
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            var player = Object.FindFirstObjectByType<AudioPlayer>();
            Assert.That(player, Is.Not.Null, "scene has an AudioPlayer");
            for (int i = 0; i < 200; i++) AudioPlayer.Play((Sfx)(i % 17));
            yield return null;
            Assert.That(player.PlayingCount, Is.LessThanOrEqualTo(AudioPlayer.Voices));
            Assert.That(Object.FindFirstObjectByType<AudioListener>(), Is.Not.Null);
        }
    }
}
