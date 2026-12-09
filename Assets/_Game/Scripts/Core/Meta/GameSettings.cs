using System;

namespace DoggoToss.Core
{
    /// <summary>Player options remembered between sessions. Volumes snap to tenths and stay in [0, 1].</summary>
    public sealed class GameSettings
    {
        public const string MusicKey = "dt.music";
        public const string SfxKey = "dt.sfx";
        public const string ReduceMotionKey = "dt.reduceMotion";
        public const string TutorialDoneKey = "dt.tutorialDone";
        public const string LevelKey = "dt.level";
        public const string UnlockedKey = "dt.unlocked";
        public const float DefaultMusic = 0.3f;
        public const float DefaultSfx = 0.7f;

        float _music = DefaultMusic, _sfx = DefaultSfx;

        public float MusicVolume { get => _music; set => _music = Snap(value, DefaultMusic); }
        public float SfxVolume { get => _sfx; set => _sfx = Snap(value, DefaultSfx); }
        public bool ReduceMotion { get; set; }
        public bool TutorialDone { get; set; }

        int _unlocked = 1, _level = 1;

        /// <summary>M8: highest level opened by winning (1..Levels.Count). Never goes backwards.</summary>
        public int UnlockedLevel => _unlocked;

        /// <summary>M8: the level the next run plays — any opened level.</summary>
        public int Level
        {
            get => _level;
            set => _level = Math.Max(1, Math.Min(_unlocked, value));
        }

        public void Unlock(int level) => _unlocked = Math.Max(_unlocked, Levels.Clamp(level));

        static float Snap(float v, float fallback)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return fallback;
            if (v < 0f) v = 0f;
            if (v > 1f) v = 1f;
            return (float)Math.Round(v * 10f) / 10f;
        }

        public static GameSettings Load(ISettingsStore store)
        {
            var s = new GameSettings
            {
                MusicVolume = store.GetFloat(MusicKey, DefaultMusic),
                SfxVolume = store.GetFloat(SfxKey, DefaultSfx),
                ReduceMotion = store.GetInt(ReduceMotionKey, 0) != 0,
                TutorialDone = store.GetInt(TutorialDoneKey, 0) != 0,
            };
            s.Unlock(store.GetInt(UnlockedKey, 1));
            s.Level = store.GetInt(LevelKey, 1);
            return s;
        }

        public void Save(ISettingsStore store)
        {
            store.SetFloat(MusicKey, _music);
            store.SetFloat(SfxKey, _sfx);
            store.SetInt(ReduceMotionKey, ReduceMotion ? 1 : 0);
            store.SetInt(TutorialDoneKey, TutorialDone ? 1 : 0);
            store.SetInt(UnlockedKey, _unlocked);
            store.SetInt(LevelKey, _level);
        }
    }
}
