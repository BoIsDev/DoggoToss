using System;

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
        /// <summary>Coins taken off the last reward by raccoon leaks (GD 5.1).</summary>
        public int LastPenalty { get; private set; }
        public BalanceDef Balance => _balance;

        public event Action PhaseChanged;

        public RunFlow(BalanceDef balance, uint runSeed)
        {
            _balance = balance;
            _runSeed = runSeed;
            Run = RunFactory.NewRun(balance);
            Inventory = new InventoryService(Run);
        }

        public bool CanStartBattle => Phase == RunPhase.Prepare && Inventory.HasAttackItemInBag();

        public bool StartBattle()
        {
            if (!CanStartBattle) return false;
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
            switch (Battle.Outcome)
            {
                case CombatOutcome.Defeat:
                    SetPhase(RunPhase.Defeat);
                    break;
                case CombatOutcome.WaveCleared:
                    var rewards = _balance.Economy.WaveRewards;
                    int baseReward = Wave <= rewards.Count ? rewards[Wave - 1] : 0;
                    LastPenalty = _balance.Combat.RaccoonPenalty * Battle.RewardStealingLeaks;
                    LastReward = Math.Max(0, baseReward - LastPenalty);
                    Run.Coins += LastReward;
                    if (Wave >= WaveCount)
                    {
                        SetPhase(RunPhase.Victory);
                    }
                    else
                    {
                        Wave++;
                        SetPhase(RunPhase.Prepare);
                    }
                    break;
            }
        }

        void SetPhase(RunPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke();
        }
    }
}
