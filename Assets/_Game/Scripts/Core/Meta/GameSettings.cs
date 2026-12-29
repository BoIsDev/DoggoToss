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
        public const string VibrationKey = "dt.vibration";
        public const string MusicLastKey = "dt.musicLast";
        public const string SfxLastKey = "dt.sfxLast";
        public const string LevelKey = "dt.level";
        public const string UnlockedKey = "dt.unlocked";
        public const string StarsKeyPrefix = "dt.stars.";
        public const string SeenKey = "dt.seen";
        /// <summary>M50 (user): kinds whose NEW! tag the player has already been shown in a wave preview.</summary>
        public const string NoticedKey = "dt.noticed";
        /// <summary>M64: the age group (never the birth year).</summary>
        public const string AgeKey = "dt.age";
        /// <summary>Wave 1's slimes are the starting cast: never shown as unknown (user, M12).</summary>
        public const string StartingCast = "BR";
        public const float DefaultMusic = 0.3f;
        public const float DefaultSfx = 0.7f;

        float _music = DefaultMusic, _sfx = DefaultSfx;

        public float MusicVolume { get => _music; set => _music = Snap(value, DefaultMusic); }
        public float SfxVolume { get => _sfx; set => _sfx = Snap(value, DefaultSfx); }
        public bool ReduceMotion { get; set; }
        public bool TutorialDone { get; set; }
        /// <summary>Haptics on hits/leaks (the switch is stored now; native vibration comes with M5b).</summary>
        public bool Vibration { get; set; } = true;
        /// <summary>M64: asked once at the first launch; decides which ads may be shown.</summary>
        public AgeGroup Age { get; set; }

        float _lastMusic = DefaultMusic, _lastSfx = DefaultSfx;

        int _unlocked = 1, _level = 1;
        readonly bool[] _seen = NewSeen();
        readonly bool[] _noticed = NewSeen();

        static bool[] NewSeen()
        {
            var seen = new bool[128];
            foreach (var c in StartingCast) seen[c] = true;
            return seen;
        }

        /// <summary>M18: enemy kinds the player has met in a battle (any run). Unknown ones show as silhouettes.</summary>
        public bool HasSeen(char code) => code < 128 && _seen[code];

        /// <summary>Remembers a kind met in battle; true the first time. No allocation (called from battle frames).</summary>
        public bool MarkSeen(char code)
        {
            if (code >= 128 || _seen[code]) return false;
            _seen[code] = true;
            _noticed[code] = true;
            return true;
        }

        /// <summary>
        /// M50 (user): the wave preview's NEW! tag shows once per kind. A kind stays a "???" silhouette until met in battle,
        /// but once its preview has been seen (the popup folded) the tag is gone, even if the run ends before it spawns.
        /// </summary>
        public bool HasNoticed(char code) => code < 128 && _noticed[code];

        public bool MarkNoticed(char code)
        {
            if (code >= 128 || _noticed[code]) return false;
            _noticed[code] = true;
            return true;
        }
        readonly int[] _stars = new int[Levels.Count];

        /// <summary>M14: highest level opened by winning (1..Levels.Count). Never goes backwards.</summary>
        public int UnlockedLevel => _unlocked;

        /// <summary>M14: the level the next run plays — any opened level.</summary>
        public int Level
        {
            get => _level;
            set => _level = Math.Max(1, Math.Min(_unlocked, value));
        }

        public void Unlock(int level) => _unlocked = Math.Max(_unlocked, Levels.Clamp(level));

        /// <summary>M14: best result stars (0–3) for a level; 0 for unknown levels.</summary>
        public int BestStars(int level) => level >= 1 && level <= Levels.Count ? _stars[level - 1] : 0;

        public void RecordStars(int level, int stars)
        {
            if (level < 1 || level > Levels.Count) return;
            _stars[level - 1] = Math.Max(_stars[level - 1], Math.Max(0, Math.Min(3, stars)));
        }

        /// <summary>M12: the Music switch — off remembers the level, on brings it back (the default if it never had one).</summary>
        public void ToggleMusic()
        {
            if (MusicVolume > 0f) { _lastMusic = MusicVolume; MusicVolume = 0f; }
            else MusicVolume = _lastMusic > 0f ? _lastMusic : DefaultMusic;
        }

        /// <summary>M12: the Sound FX switch, same rule.</summary>
        public void ToggleSfx()
        {
            if (SfxVolume > 0f) { _lastSfx = SfxVolume; SfxVolume = 0f; }
            else SfxVolume = _lastSfx > 0f ? _lastSfx : DefaultSfx;
        }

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
                Vibration = store.GetInt(VibrationKey, 1) != 0,
                _lastMusic = store.GetFloat(MusicLastKey, DefaultMusic),
                _lastSfx = store.GetFloat(SfxLastKey, DefaultSfx),
            };
            int age = store.GetInt(AgeKey, 0);
            s.Age = age >= (int)AgeGroup.Child && age <= (int)AgeGroup.Adult ? (AgeGroup)age : AgeGroup.Unknown; // broken value: ask again
            s.Unlock(store.GetInt(UnlockedKey, 1));
            s.Level = store.GetInt(LevelKey, 1);
            for (int l = 1; l <= Levels.Count; l++) s.RecordStars(l, store.GetInt(StarsKeyPrefix + l, 0));
            var seen = store.GetString(SeenKey, "");
            foreach (var c in seen) s.MarkSeen(c);
            foreach (var c in store.GetString(NoticedKey, "")) s.MarkNoticed(c);
            return s;
        }

        public void Save(ISettingsStore store)
        {
            store.SetFloat(MusicKey, _music);
            store.SetFloat(SfxKey, _sfx);
            store.SetInt(ReduceMotionKey, ReduceMotion ? 1 : 0);
            store.SetInt(TutorialDoneKey, TutorialDone ? 1 : 0);
            store.SetInt(VibrationKey, Vibration ? 1 : 0);
            store.SetFloat(MusicLastKey, _lastMusic);
            store.SetFloat(SfxLastKey, _lastSfx);
            store.SetInt(AgeKey, (int)Age);
            store.SetInt(UnlockedKey, _unlocked);
            store.SetInt(LevelKey, _level);
            for (int l = 1; l <= Levels.Count; l++) store.SetInt(StarsKeyPrefix + l, _stars[l - 1]);
            var seen = new System.Text.StringBuilder();
            for (int c = 33; c < 127; c++) if (_seen[c]) seen.Append((char)c);
            store.SetString(SeenKey, seen.ToString());
            var noticed = new System.Text.StringBuilder();
            for (int c = 33; c < 127; c++) if (_noticed[c]) noticed.Append((char)c);
            store.SetString(NoticedKey, noticed.ToString());
        }
    }
}
