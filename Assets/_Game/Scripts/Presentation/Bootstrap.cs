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
            if (!TryResume()) NewRun();
            if (ShowHomeOnLaunch) screen.GetComponent<RunScreen>()?.ShowHome();
        }

        /// <summary>M15: PlayerPrefs key of the run in progress (RunSnapshot text; absent when none).</summary>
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

        /// <summary>M15: picks up the run the OS closed (at its wave's Prepare). False when there is none or it is unusable.</summary>
        bool TryResume()
        {
            string data = PlayerPrefs.GetString(RunKey, "");
            RunFlow flow = null;
            int level = 0;
            bool inBattle = false;
            try { flow = RunSnapshot.Restore(data, BalanceFor, Settings.UnlockedLevel, out level, out inBattle); }
            catch (Exception e) { Debug.LogException(e); } // a bug, not bad data: say so, then start fresh
            if (flow == null)
            {
                if (data.Length > 0)
                {
                    Debug.LogWarning("run save ignored (unreadable or for a locked level); kept as " + RunKey + ".bad");
                    PlayerPrefs.SetString(RunKey + ".bad", data);
                }
                PlayerPrefs.DeleteKey(RunKey);
                return false;
            }
            Level = level;
            Settings.Level = level;
            Attach(flow);
            SaveRun(); // remembers this Prepare (marked again below when its battle restarts)
            if (inBattle) Flow.StartBattle(); // closed mid-battle: the same battle, same bag — no undo
            return true;
        }

        /// <summary>M15: writes the run while preparing; battles keep the save of the Prepare they started from.</summary>
        void SaveRun()
        {
            var data = RunSnapshot.Capture(Flow, Level);
            if (data == null) return; // battles keep the marked save of their Prepare
            _prepareSave = data;
            PlayerPrefs.SetString(RunKey, data);
        }

        string _prepareSave;

        void OnApplicationPause(bool paused) { if (paused) { SaveRun(); PlayerPrefs.Save(); } }
        void OnApplicationQuit() { SaveRun(); PlayerPrefs.Save(); }

        /// <summary>M14: the level the last win opened for the first time (0 = none).</summary>
        public int JustUnlocked { get; private set; }

        /// <summary>M14: a win opens the next level (remembered at once).</summary>
        void OnPhaseChanged()
        {
            if (Flow.Phase != RunPhase.Battle) Settings.Save(Store); // M18: enemies met in that battle are remembered
            if (Flow.Phase == RunPhase.Prepare) { SaveRun(); PlayerPrefs.Save(); } // a new wave's shop: a safe point
            if (Flow.Phase == RunPhase.Battle && _prepareSave != null)
            {
                PlayerPrefs.SetString(RunKey, RunSnapshot.MarkBattle(_prepareSave)); // closing now replays this battle
                PlayerPrefs.Save();
            }
            if (Flow.Phase == RunPhase.Defeat && Flow.CanRevive && _prepareSave != null)
            {
                // M37 (review): the revive offer survives the app closing on the result, or dying while the ad plays.
                PlayerPrefs.SetString(RunKey, RunSnapshot.MarkDefeat(_prepareSave));
                PlayerPrefs.Save();
            }
            else if (Flow.Phase == RunPhase.Victory || Flow.Phase == RunPhase.Defeat) { PlayerPrefs.DeleteKey(RunKey); PlayerPrefs.Save(); }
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
            SaveRun();
            PlayerPrefs.Save();
        }

        void Attach(RunFlow flow)
        {
            Balance = flow.Balance;
            if (Flow != null)
            {
                Flow.PhaseChanged -= OnPhaseChanged;
                Flow.Inventory.Changed -= SaveRun;
                Flow.Shop.Changed -= SaveRun;
            }
            Flow = flow;
            Flow.PhaseChanged += OnPhaseChanged;
            Flow.Inventory.Changed += SaveRun;
            Flow.Shop.Changed += SaveRun;
            screen.Bind(Flow.Inventory, Flow.Run);
            screen.GetComponent<RunScreen>()?.Bind(Flow);
        }
    }
}
