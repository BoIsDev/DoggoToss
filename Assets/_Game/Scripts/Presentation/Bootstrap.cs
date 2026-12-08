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
            Balance ??= config.ToDef();
            Flow = new RunFlow(Balance, unchecked((uint)Environment.TickCount));
            screen.Bind(Flow.Inventory, Flow.Run);
            screen.GetComponent<RunScreen>()?.Bind(Flow);
        }
    }
}
