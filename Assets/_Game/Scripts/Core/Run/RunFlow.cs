using System;
using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>
    /// One run (GD 2): Prepare → Battle → (reward → next Prepare | Victory) or Defeat. HP and items persist across
    /// waves; the bag is only editable in Prepare. The last battle stays readable after it ends so a view can show
    /// its final events.
    /// </summary>
    public sealed class RunFlow
    {
        readonly BalanceDef _balance;
        readonly uint _runSeed;

        public RunState Run { get; }
        public InventoryService Inventory { get; }
        public RunPhase Phase { get; private set; } = RunPhase.Prepare;
        /// <summary>1-based wave being fought or prepared for.</summary>
        public int Wave { get; private set; } = 1;
        public int WaveCount => _balance.Combat.RunWaveCount;
        public WaveDef CurrentWave => _balance.Waves[Wave - 1];
        public CombatSim Battle { get; private set; }
        public uint BattleSeed { get; private set; }
        public int LastReward { get; private set; }
        /// <summary>Coins actually taken off the last reward by raccoon leaks (GD 5.1), never more than the reward.</summary>
        public int LastPenalty { get; private set; }
        public WaveSummary? LastSummary { get; internal set; }
        /// <summary>M17: enemies defeated / got through so far this run (the result popup's numbers; kept by the run save).</summary>
        public int Kills { get; internal set; }
        public int Leaks { get; internal set; }
        public ShopService Shop { get; }
        public BalanceDef Balance => _balance;

        public event Action PhaseChanged;

        public RunFlow(BalanceDef balance, uint runSeed)
            : this(balance, runSeed, balance.StartKits == null ? RunFactory.NewRun(balance) : RunFactory.Empty(balance), 1)
        {
            // M44: levels 2–5 wait for a start kit (ChooseKit opens the shop); level 1 starts as the GD says.
            if (balance.StartKits == null) Shop.Open(1, firstShop: true);
            else KitPending = true;
        }

        /// <summary>M44: the run waits for its start kit (levels 2–5, before anything else happens).</summary>
        public bool KitPending { get; internal set; }
        /// <summary>M44: the chosen kit's index in <see cref="BalanceDef.StartKits"/>; −1 while pending and on level 1.</summary>
        public int KitIndex { get; internal set; } = -1;

        /// <summary>M44: once per run, while pending — places the kit and opens the wave-1 shop.</summary>
        public bool ChooseKit(int index)
        {
            var kits = _balance.StartKits;
            if (!KitPending || kits == null || index < 0 || index >= kits.Count) return false;
            RunFactory.ApplyKit(Run, kits[index]);
            KitIndex = index;
            KitPending = false;
            Shop.Open(1, firstShop: false); // first, so a save made on either change event is a whole run
            Inventory.NotifyChanged();
            return true;
        }

        /// <summary>M15 run save: a run put back at the Prepare of <paramref name="wave"/> (the caller restores the shop).</summary>
        RunFlow(BalanceDef balance, uint runSeed, RunState run, int wave)
        {
            _balance = balance;
            _runSeed = runSeed;
            Run = run;
            Wave = wave;
            Inventory = new InventoryService(Run);
            Shop = new ShopService(balance, Run, Inventory, runSeed);
        }

        internal static RunFlow Resume(BalanceDef balance, uint runSeed, RunState run, int wave) => new RunFlow(balance, runSeed, run, wave);

        internal uint RunSeed => _runSeed;

        public bool CanStartBattle => Phase == RunPhase.Prepare && !KitPending && Inventory.HasAttackItemInBag();

        public bool StartBattle()
        {
            if (!CanStartBattle) return false;
            _killsAtStart = Kills;
            _leaksAtStart = Leaks;
            BattleSeed = unchecked(_runSeed * 31u + (uint)Wave);
            Battle = new CombatSim(_balance, Run, CurrentWave, BattleSeed);
            SetPhase(RunPhase.Battle);
            return true;
        }

        /// <summary>Advances the battle by one fixed tick and resolves its outcome.</summary>
        public void Tick()
        {
            if (Phase != RunPhase.Battle) return;
            Battle.Tick();
            for (int k = 0; k < Battle.EventCount; k++)
            {
                var t = Battle.Event(k).Type;
                if (t == CombatEventType.Kill) Kills++;
                else if (t == CombatEventType.Leak) Leaks++;
            }
            switch (Battle.Outcome)
            {
                case CombatOutcome.Defeat:
                    SetPhase(RunPhase.Defeat);
                    break;
                case CombatOutcome.WaveCleared:
                    var rewards = _balance.Economy.WaveRewards;
                    int baseReward = Wave <= rewards.Count ? rewards[Wave - 1] : 0;
                    int nominalPenalty = _balance.Combat.RaccoonPenalty * Battle.RewardStealingLeaks;
                    LastReward = Math.Max(0, baseReward - nominalPenalty);
                    LastPenalty = baseReward - LastReward;
                    LastSummary = new WaveSummary(Wave, LastReward, LastPenalty);
                    Run.Coins += LastReward;
                    if (Wave >= WaveCount)
                    {
                        SetPhase(RunPhase.Victory);
                    }
                    else
                    {
                        Wave++;
                        Shop.Open(Wave, firstShop: false);
                        SetPhase(RunPhase.Prepare);
                    }
                    break;
            }
        }

        /// <summary>GD 5.2: the coming wave has flyers and nothing in the bag can hit air (stash does not count).</summary>
        public bool NeedsAntiAirWarning =>
            Phase == RunPhase.Prepare
            && CurrentWave.SpawnCodes.Any(c => _balance.Enemy(c).Flying)
            && !Run.Bag.Items.Any(i => i.Def.Kind == ItemKind.Attack && i.Def.Targets == TargetMask.GroundAndAir);

        /// <summary>Enemy kinds in the coming wave that no earlier wave of this run had, in order of appearance.</summary>
        public IReadOnlyList<EnemyDef> NewThreats
        {
            get
            {
                var earlier = new HashSet<char>(_balance.Waves.Where(w => w.Number < Wave).SelectMany(w => w.SpawnCodes));
                return CurrentWave.SpawnCodes.Distinct().Where(c => !earlier.Contains(c))
                    .Select(c => _balance.Enemy(c)).Where(e => !e.IsSummon).ToList();
            }
        }

        /// <summary>M37 (step 6): the rewarded revive was used this run (saved).</summary>
        public bool Revived { get; internal set; }
        int _killsAtStart, _leaksAtStart;

        /// <summary>M37 save: the run comes back as its saved Defeat (Prepare state, battle lost).</summary>
        internal void RestoreDefeat()
        {
            _killsAtStart = Kills;
            _leaksAtStart = Leaks;
            Phase = RunPhase.Defeat; // no listeners yet: the screens bind to it afterwards
        }
        public bool CanRevive => Phase == RunPhase.Defeat && !Revived;

        /// <summary>
        /// M37: after a defeat, once per run — the same wave again from its Prepare at half HP. The bag and the shop are
        /// as they were when the battle started (a battle changes neither).
        /// </summary>
        public bool Revive()
        {
            if (!CanRevive) return false;
            Revived = true;
            Run.Hp = Math.Max(1, Run.MaxHp / 2);
            Kills = _killsAtStart; // the lost battle is replayed: its kills and leaks do not count twice
            Leaks = _leaksAtStart;
            Battle = null;
            SetPhase(RunPhase.Prepare);
            return true;
        }

        /// <summary>Tests: ends the run now as a win or a loss (result/level flow without playing five waves).</summary>
        internal void DebugFinish(bool won) => SetPhase(won ? RunPhase.Victory : RunPhase.Defeat);

        void SetPhase(RunPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke();
        }
    }
}
