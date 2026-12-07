namespace DoggoToss.Core
{
    /// <summary>
    /// GD 7.2: purple slimes split on death, the gorilla calls monkeys at HP thresholds. New enemies are queued
    /// during the hit phase and spawned in the death step, so they never receive hits already resolved this tick.
    /// </summary>
    public sealed partial class CombatSim
    {
        const int MaxPending = 32;
        readonly EnemyDef[] _pendingDef = new EnemyDef[MaxPending];
        readonly float[] _pendingP = new float[MaxPending];
        readonly int[] _pendingLane = new int[MaxPending];
        int _pendingCount;
        EnemyDef _childDef, _summonDef;

        void InitSummons()
        {
            foreach (var e in _balance.Enemies)
            {
                if (e.Code == 'p') _childDef = e;
                if (e.Code == 'm') _summonDef = e;
            }
        }

        void Queue(EnemyDef def, float p, int lane, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (_pendingCount >= MaxPending) { ReportOverflow(); return; }
                _pendingDef[_pendingCount] = def;
                _pendingP[_pendingCount] = p;
                _pendingLane[_pendingCount] = lane;
                _pendingCount++;
            }
        }

        /// <summary>Called on death (not on leak): a purple slime leaves its children where it fell.</summary>
        void OnDeathSpawns(in EnemyState e)
        {
            if ((e.Def.Skills & EnemySkill.SplitOnDeath) != 0 && _childDef != null)
                Queue(_childDef, e.P, e.Lane, _c.SplitCount);
        }

        /// <summary>After damage on a living boss: every threshold crossed for the first time calls monkeys.</summary>
        void CheckSummons(ref EnemyState e)
        {
            if ((e.Def.Skills & EnemySkill.BossSummons) == 0 || e.Hp <= 0 || _summonDef == null) return;
            var thresholds = _c.SummonThresholds;
            while (e.SummonStage < thresholds.Length && e.Hp <= e.MaxHp * thresholds[e.SummonStage])
            {
                e.SummonStage++;
                Queue(_summonDef, e.P, e.Lane, _c.SummonCount);
            }
        }

        void SpawnPending()
        {
            for (int i = 0; i < _pendingCount; i++) Spawn(_pendingDef[i], _pendingP[i], _pendingLane[i]);
            _pendingCount = 0;
        }
    }
}
