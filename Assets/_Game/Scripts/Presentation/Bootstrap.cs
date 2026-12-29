using System;
using DoggoToss.Core;
using DoggoToss.Data;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>Scene entry point: builds a new run from the balance config and binds the Prepare screen.</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] BalanceConfigSO config;
        [SerializeField] PrepareScreen screen;

        public BalanceDef Balance { get; private set; }
        /// <summary>M14: the level this run plays (1 = the GD run).</summary>
        public int Level { get; private set; } = 1;
        BalanceDef _gd;
        readonly System.Collections.Generic.Dictionary<int, BalanceDef> _levels = new System.Collections.Generic.Dictionary<int, BalanceDef>();
        public RunFlow Flow { get; private set; }
        public RunState Run => Flow.Run;
        public InventoryService Service => Flow.Inventory;

        public GameSettings Settings { get; private set; }
        static readonly PlayerPrefsStore Store = new PlayerPrefsStore();

        void Awake()
        {
            // Prompt §11: 60 FPS target; vSync off so the target rate decides (mobile ignores vSync anyway).
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Settings = GameSettings.Load(Store);
            ApplySettings();
            // M49 (user): leaving the game is a restart. A launch always opens Home on a fresh run (stars, unlocked
            // levels and settings stay); a run left behind by an older build is dropped.
            PlayerPrefs.DeleteKey(RunKey);
            PlayerPrefs.DeleteKey(RunKey + ".bad");
            NewRun();
            if (ShowHomeOnLaunch)
            {
                screen.GetComponent<RunScreen>()?.ShowHome();
                screen.GetComponent<RunScreen>()?.AskAgeIfUnknown();
            }
        }

        /// <summary>M15: PlayerPrefs key where older builds kept the run in progress (M49: cleared at launch, never written).</summary>
        public const string RunKey = "dt.run";

        /// <summary>M22: the app opens on Home. PlayMode tests switch it off to start straight in the run.</summary>
        public static bool ShowHomeOnLaunch = true;

        BalanceDef BalanceFor(int level)
        {
            _gd ??= config.ToDef();
            level = Levels.Clamp(level);
            if (!_levels.TryGetValue(level, out var balance)) _levels[level] = balance = Levels.Build(_gd, level);
            return balance;
        }

        // M50: kinds met mid-battle are kept too when the app goes away (they used to wait for the battle's end).
        void OnApplicationPause(bool paused) { if (paused) SaveMeta(); }
        void OnApplicationQuit() => SaveMeta();

        void SaveMeta()
        {
            if (Settings != null) Settings.Save(Store);
            PlayerPrefs.Save();
        }

        /// <summary>M14: the level the last win opened for the first time (0 = none).</summary>
        public int JustUnlocked { get; private set; }

        /// <summary>M14: a win opens the next level (remembered at once).</summary>
        void OnPhaseChanged()
        {
            if (Flow.Phase != RunPhase.Battle) Settings.Save(Store); // M18: enemies met in that battle are remembered
            if (Flow.Phase != RunPhase.Victory) return;
            // Stars and the unlock are saved together, the moment the run is won (a restart or a kill during the
            // result delay keeps both — review M14).
            Settings.RecordStars(Level, RunScreen.StarsFor(Flow.Run.Hp, Flow.Run.MaxHp));
            if (Level < Levels.Count)
            {
                int before = Settings.UnlockedLevel;
                Settings.Unlock(Level + 1);
                if (Settings.UnlockedLevel > before) JustUnlocked = Settings.UnlockedLevel;
                Settings.Level = Level + 1; // quitting on the result screen still continues at the next level
            }
            SaveSettings();
        }

        /// <summary>Result button: after a win the next level (if any), otherwise the same level again.</summary>
        public void PlayAgain()
        {
            // After a win Settings.Level already points at the next level; after a loss it is still this one.
            NewRun();
        }

        /// <summary>Level map: start a run at an opened level (a locked one is ignored).</summary>
        public void PlayLevel(int level)
        {
            if (level < 1 || level > Settings.UnlockedLevel) return;
            if (level == Level && Flow != null && Flow.Phase == RunPhase.Prepare) return; // the run being played: keep it
            Settings.Level = level;
            SaveSettings();
            NewRun();
        }

        /// <summary>Pushes the settings into the audio and juice systems (call after any change).</summary>
        public void ApplySettings()
        {
            AudioPlayer.SfxVolume = Settings.SfxVolume;
            AudioPlayer.MusicVolume = Settings.MusicVolume;
            AudioPlayer.RefreshMusicVolume();
            Juice.ReduceMotion = Settings.ReduceMotion;
            Haptics.Enabled = Settings.Vibration;
            AdService.Audience = Settings.Age;
        }

        public void SaveSettings()
        {
            ApplySettings();
            Settings.Save(Store);
            PlayerPrefs.Save();
        }

        public void NewRun()
        {
            JustUnlocked = 0;
            Level = Settings.Level;
            Attach(new RunFlow(BalanceFor(Level), unchecked((uint)Environment.TickCount)));
        }

        void Attach(RunFlow flow)
        {
            Balance = flow.Balance;
            if (Flow != null) Flow.PhaseChanged -= OnPhaseChanged;
            Flow = flow;
            Flow.PhaseChanged += OnPhaseChanged;
            screen.Bind(Flow.Inventory, Flow.Run);
            screen.GetComponent<RunScreen>()?.Bind(Flow);
        }
    }
}
