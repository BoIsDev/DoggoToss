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
        /// <summary>M8: the level this run plays (1 = the GD run).</summary>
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
            NewRun();
        }

        /// <summary>M8: a win opens the next level (remembered at once).</summary>
        void OnPhaseChanged()
        {
            if (Flow.Phase != RunPhase.Victory || Level >= Levels.Count) return;
            Settings.Unlock(Level + 1);
            SaveSettings();
        }

        /// <summary>Result button: after a win the next level (if any), otherwise the same level again.</summary>
        public void PlayAgain()
        {
            if (Flow.Phase == RunPhase.Victory && Level < Levels.Count)
            {
                Settings.Level = Level + 1;
                SaveSettings();
            }
            NewRun();
        }

        /// <summary>Settings: start a run at an opened level.</summary>
        public void PlayLevel(int level)
        {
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
        }

        public void SaveSettings()
        {
            ApplySettings();
            Settings.Save(Store);
            PlayerPrefs.Save();
        }

        public void NewRun()
        {
            _gd ??= config.ToDef();
            Level = Settings.Level;
            if (!_levels.TryGetValue(Level, out var balance)) _levels[Level] = balance = Levels.Build(_gd, Level);
            Balance = balance;
            if (Flow != null) Flow.PhaseChanged -= OnPhaseChanged;
            Flow = new RunFlow(Balance, unchecked((uint)Environment.TickCount));
            Flow.PhaseChanged += OnPhaseChanged;
            screen.Bind(Flow.Inventory, Flow.Run);
            screen.GetComponent<RunScreen>()?.Bind(Flow);
        }
    }
}
