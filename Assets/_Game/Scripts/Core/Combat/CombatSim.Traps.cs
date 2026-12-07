namespace DoggoToss.Core
{
    public sealed partial class CombatSim
    {
        const int MaxTraps = 32;
        readonly TrapState[] _traps = new TrapState[MaxTraps];

        public int TrapCapacity => MaxTraps;
        public ref readonly TrapState Trap(int i) => ref _traps[i];

        internal void PlaceTrap(Vec2 pos, in HitInfo hit)
        {
            for (int i = 0; i < MaxTraps; i++)
            {
                if (_traps[i].Active) continue;
                _traps[i] = new TrapState { Active = true, Pos = pos, Until = Time + _c.TrapLife, Hit = hit };
                Emit(CombatEventType.TrapSet, itemUid: hit.ItemUid, pos: pos);
                return;
            }
            ReportOverflow();
        }

        /// <summary>
        /// Hit phase: each trap is triggered by the first (lowest id) living ground enemy within TrapRadius, then
        /// disappears. Traps never hold the wave open and expire after TrapLife.
        /// </summary>
        void UpdateTraps()
        {
            const float eps = 1e-4f;
            for (int t = 0; t < MaxTraps; t++)
            {
                ref var trap = ref _traps[t];
                if (!trap.Active) continue;
                if (Time + eps >= trap.Until) { trap.Active = false; continue; }

                int victim = -1;
                for (int i = 0; i < MaxEnemies; i++)
                {
                    ref readonly var e = ref _enemies[i];
                    if (!Targeting.CanHit(in e, TargetMask.Ground)) continue;
                    if (Vec2.Distance(EnemyPos(i), trap.Pos) > _c.TrapRadius) continue;
                    if (victim < 0 || e.Id < _enemies[victim].Id) victim = i;
                }
                if (victim < 0) continue;

                trap.Active = false;
                Emit(CombatEventType.TrapTriggered, enemyId: _enemies[victim].Id, itemUid: trap.Hit.ItemUid, pos: trap.Pos);
                ApplyHit(victim, in trap.Hit);
            }
        }
    }
}
