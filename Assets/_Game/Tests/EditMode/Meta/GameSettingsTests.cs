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
            public readonly Dictionary<string, string> Strings = new Dictionary<string, string>();
            public string GetString(string key, string fallback) => Strings.TryGetValue(key, out var v) ? v : fallback;
            public void SetString(string key, string value) => Strings[key] = value;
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
        public void MusicAndSound_SwitchBackToTheirLastLevel()
        {
            var store = new MemoryStore();
            var s = GameSettings.Load(store);
            s.MusicVolume = 0.6f;
            s.SfxVolume = 1f;
            s.ToggleMusic();
            s.ToggleSfx();
            Assert.That(s.MusicVolume, Is.EqualTo(0f));
            Assert.That(s.SfxVolume, Is.EqualTo(0f));
            s.Save(store);
            var back = GameSettings.Load(store); // survives a restart while muted
            back.ToggleMusic();
            back.ToggleSfx();
            Assert.That(back.MusicVolume, Is.EqualTo(0.6f).Within(1e-5f), "music comes back where it was");
            Assert.That(back.SfxVolume, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void MutedFromTheStart_SwitchesOnAtTheDefault()
        {
            var s = GameSettings.Load(new MemoryStore());
            s.MusicVolume = 0f;
            s.ToggleMusic();
            Assert.That(s.MusicVolume, Is.EqualTo(GameSettings.DefaultMusic).Within(1e-5f));
        }
    
        [Test]
        public void Levels_StartAtOne_UnlockOnlyGrows_LevelClampsToUnlocked()
        {
            var s = GameSettings.Load(new MemoryStore());
            Assert.That(s.Level, Is.EqualTo(1));
            Assert.That(s.UnlockedLevel, Is.EqualTo(1));
            s.Level = 3;
            Assert.That(s.Level, Is.EqualTo(1), "level 3 is still locked");
            s.Unlock(3);
            s.Unlock(2);
            Assert.That(s.UnlockedLevel, Is.EqualTo(3), "never goes backwards");
            s.Level = 3;
            Assert.That(s.Level, Is.EqualTo(3));
            s.Unlock(99);
            Assert.That(s.UnlockedLevel, Is.EqualTo(Levels.Count));
        }

        [Test]
        public void BestStars_KeepTheBest_AndRoundTrip()
        {
            var store = new MemoryStore();
            var s = GameSettings.Load(store);
            Assert.That(s.BestStars(2), Is.EqualTo(0));
            s.RecordStars(2, 2);
            s.RecordStars(2, 1);
            s.RecordStars(2, 7);
            Assert.That(s.BestStars(2), Is.EqualTo(3), "best kept, clamped to 3");
            s.Unlock(4);
            s.Level = 4;
            s.Save(store);
            var back = GameSettings.Load(store);
            Assert.That(back.UnlockedLevel, Is.EqualTo(4));
            Assert.That(back.Level, Is.EqualTo(4));
            Assert.That(back.BestStars(2), Is.EqualTo(3));
            Assert.That(back.BestStars(9), Is.EqualTo(0));
        }

        [Test]
        public void Load_BadSavedLevels_AreClamped()
        {
            var store = new MemoryStore();
            store.Ints[GameSettings.UnlockedKey] = 42;
            store.Ints[GameSettings.LevelKey] = -3;
            var s = GameSettings.Load(store);
            Assert.That(s.UnlockedLevel, Is.EqualTo(Levels.Count));
            Assert.That(s.Level, Is.EqualTo(1));
        }

        [Test]
        public void SeenEnemies_StartWithTheTwoSlimes_GrowAndRoundTrip()
        {
            var store = new MemoryStore();
            var s = GameSettings.Load(store);
            Assert.That(s.HasSeen('B') && s.HasSeen('R'), Is.True, "wave 1's slimes are the starting cast");
            Assert.That(s.HasSeen('A'), Is.False);
            Assert.That(s.MarkSeen('A'), Is.True, "first time");
            Assert.That(s.MarkSeen('A'), Is.False, "already seen");
            s.MarkSeen('\u00e9');
            s.Save(store);
            var back = GameSettings.Load(store);
            Assert.That(back.HasSeen('A'), Is.True);
            Assert.That(back.HasSeen('Q'), Is.False);
            Assert.That(back.HasSeen('\u00e9'), Is.False, "only ASCII enemy codes");
        }

        [Test]
        public void Age_IsKept_AndABrokenValueAsksAgain()
        {
            var store = new MemoryStore();
            Assert.That(GameSettings.Load(store).Age, Is.EqualTo(AgeGroup.Unknown), "new player");
            var s = GameSettings.Load(store);
            s.Age = AgeGroup.Child;
            s.Save(store);
            Assert.That(GameSettings.Load(store).Age, Is.EqualTo(AgeGroup.Child));
            store.Ints[GameSettings.AgeKey] = 9;
            Assert.That(GameSettings.Load(store).Age, Is.EqualTo(AgeGroup.Unknown));
        }
    }
}
