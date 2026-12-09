using System.Collections.Generic;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Meta
{
    public class GameSettingsTests
    {
        sealed class MemoryStore : ISettingsStore
        {
            public readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
            public readonly Dictionary<string, int> Ints = new Dictionary<string, int>();
            public float GetFloat(string key, float fallback) => Floats.TryGetValue(key, out var v) ? v : fallback;
            public void SetFloat(string key, float value) => Floats[key] = value;
            public int GetInt(string key, int fallback) => Ints.TryGetValue(key, out var v) ? v : fallback;
            public void SetInt(string key, int value) => Ints[key] = value;
        }

        [Test]
        public void Load_EmptyStore_GivesDefaults()
        {
            var s = GameSettings.Load(new MemoryStore());
            Assert.That(s.MusicVolume, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(s.SfxVolume, Is.EqualTo(0.7f).Within(1e-5f));
            Assert.That(s.ReduceMotion, Is.False);
            Assert.That(s.TutorialDone, Is.False);
        }

        [Test]
        public void Volume_ClampsAndSnapsToTenths()
        {
            var s = new GameSettings();
            s.MusicVolume = 1.37f;
            Assert.That(s.MusicVolume, Is.EqualTo(1f));
            s.SfxVolume = -0.2f;
            Assert.That(s.SfxVolume, Is.EqualTo(0f));
            s.SfxVolume = 0.44f;
            Assert.That(s.SfxVolume, Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void Load_ClampsOutOfRange()
        {
            var store = new MemoryStore();
            store.SetFloat(GameSettings.MusicKey, 7.5f);
            store.SetFloat(GameSettings.SfxKey, float.NaN);
            var s = GameSettings.Load(store);
            Assert.That(s.MusicVolume, Is.EqualTo(1f));
            Assert.That(s.SfxVolume, Is.EqualTo(0.7f).Within(1e-5f), "NaN falls back to default");
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var store = new MemoryStore();
            var s = new GameSettings { MusicVolume = 0.5f, SfxVolume = 0.2f, ReduceMotion = true, TutorialDone = true };
            s.Save(store);
            var back = GameSettings.Load(store);
            Assert.That(back.MusicVolume, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(back.SfxVolume, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(back.ReduceMotion, Is.True);
            Assert.That(back.TutorialDone, Is.True);
        }

        [Test]
        public void Level_DefaultsToOne_ClampsToUnlocked_AndPersists()
        {
            var store = new MemoryStore();
            var s = GameSettings.Load(store);
            Assert.That(s.Level, Is.EqualTo(1));
            Assert.That(s.UnlockedLevel, Is.EqualTo(1));
            s.Level = 3;
            Assert.That(s.Level, Is.EqualTo(1), "locked levels can't be picked");
            s.Unlock(4);
            s.Level = 3;
            Assert.That(s.Level, Is.EqualTo(3));
            s.Unlock(2);
            Assert.That(s.UnlockedLevel, Is.EqualTo(4), "unlocking never goes backwards");
            s.Unlock(99);
            Assert.That(s.UnlockedLevel, Is.EqualTo(Levels.Count));
            s.Level = 0;
            Assert.That(s.Level, Is.EqualTo(1));
            s.Level = 7;
            s.Save(store);
            var back = GameSettings.Load(store);
            Assert.That(back.UnlockedLevel, Is.EqualTo(Levels.Count));
            Assert.That(back.Level, Is.EqualTo(7));
        }
    }
}
