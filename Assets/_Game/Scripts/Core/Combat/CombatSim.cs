using System;

namespace DoggoToss.Core
{
    /// <summary>
    /// One wave of combat (GD 6). Fixed 1/60 s ticks, deterministic for a seed, no allocations after construction.
    /// Tick order (GD 6.4): timers/spawns → arrivals/hits (deaths resolved inside) → movement & leaks → outcome.
    /// Reads RunState for the bag snapshot and writes only RunState.Hp.
    /// </summary>
    public sealed partial class CombatSim
    {
        public const float Dt = 1f / 60f;
        const int MaxEnemies = 64;
        const int MaxEvents = 256;

        readonly BalanceDef _balance;
        readonly CombatDef _c;
        readonly RunState _run;
        readonly WaveDef _wave;
        readonly float[] _spawnTimes;
        readonly EnemyDef[] _spawnDefs; // resolved once: BalanceDef.Enemy() allocates a lambda per lookup
        readonly EnemyState[] _enemies = new EnemyState[MaxEnemies];
        readonly CombatEvent[] _events = new CombatEvent[MaxEvents];
        XorShift _rng;
        int _nextSpawn;
        int _eventCount;

        public int TickCount { get; private set; }
        /// <summary>Derived from an integer tick count so long waves never drift.</summary>
        public float Time => TickCount * Dt;
        /// <summary>A pool (enemies, projectiles, traps) was full and something was dropped.</summary>
        public bool Overflowed { get; private set; }
        public CombatOutcome Outcome { get; private set; } = CombatOutcome.Running;
        public WaveDef Wave => _wave;
        public CombatDef Combat => _c;
        public BalanceDef Balance => _balance;

        public CombatSim(BalanceDef balance, RunState run, WaveDef wave, uint seed)
        {
            _balance = balance;
            _c = balance.Combat;
            _run = run;
            _wave = wave;
            _rng = new XorShift(seed);
            _spawnTimes = BuildSpawnTimes(wave.SpawnCodes, _c);
            _spawnDefs = new EnemyDef[wave.SpawnCodes.Length];
            for (int i = 0; i < _spawnDefs.Length; i++) _spawnDefs[i] = balance.Enemy(wave.SpawnCodes[i]);
            InitItems();
            InitSummons();
        }

        public int EnemyCapacity => MaxEnemies;
        public ref readonly EnemyState Enemy(int slot) => ref _enemies[slot];
        public Vec2 EnemyPos(int slot) => Field.EnemyPos(_c, _enemies[slot].P, _enemies[slot].Lane);

        public int EventCount => _eventCount;
        public ref readonly CombatEvent Event(int i) => ref _events[i];

        public void Tick()
        {
            if (Outcome != CombatOutcome.Running) { _eventCount = 0; return; }
            _eventCount = 0;

            SpawnDue();
            UpdateThrowing();
            UpdateProjectiles();
            UpdateTraps();
            UpdateDots();
            SpawnPending();
            MoveEnemies();
            ResolveOutcome();

            TickCount++;
        }

        // ---- spawning ----

        static float[] BuildSpawnTimes(string codes, CombatDef c)
        {
            var times = new float[codes.Length];
            for (int i = 1; i < codes.Length; i++)
            {
                float gap = codes[i] == 'K' ? c.BossGap
                    : codes[i] == 'A' && codes[i - 1] == 'A' ? c.FlyerGroupGap
                    : c.SpawnGap;
                times[i] = times[i - 1] + gap;
            }
            return times;
        }

        void SpawnDue()
        {
            // Small epsilon: spawn times are sums of floats, ticks are multiples of Dt.
            while (_nextSpawn < _spawnTimes.Length && _spawnTimes[_nextSpawn] <= Time + 1e-4f)
            {
                Spawn(_spawnDefs[_nextSpawn], 0f, _nextSpawn % _c.LaneY.Length);
                _nextSpawn++;
            }
        }

        int _nextEnemyId;

        int Spawn(EnemyDef def, float p, int lane)
        {
            int slot = FreeSlot();
            if (slot < 0) { ReportOverflow(); return -1; }
            float baseHp = def.FixedHp > 0 ? def.FixedHp : BalanceDef.WaveHp(_wave.Number) * def.HpFactor;
            int hp = Math.Max(1, (int)Math.Round(baseHp * _wave.HpScale, MidpointRounding.AwayFromZero)); // M14: level HP scale
            _enemies[slot] = new EnemyState
            {
                Id = _nextEnemyId++,
                Def = def,
                Alive = true,
                Hp = hp,
                MaxHp = hp,
                P = p,
                Lane = lane,
                SlowMul = 1f,
                DodgeAvailable = (def.Skills & EnemySkill.DodgeFirstHit) != 0,
            };
            Emit(CombatEventType.Spawn, enemyId: _enemies[slot].Id, pos: EnemyPos(slot), code: def.Code);
            return slot;
        }

        int FreeSlot()
        {
            for (int i = 0; i < MaxEnemies; i++) if (!_enemies[i].Alive) return i;
            return -1;
        }

        // ---- movement & leaks ----

        void MoveEnemies()
        {
            for (int i = 0; i < MaxEnemies; i++)
            {
                ref var e = ref _enemies[i];
                if (!e.Alive) continue;
                if (!Move(ref e)) continue;

                e.P = 1f;
                e.Alive = false;
                e.Jumping = false;
                _run.Hp -= e.Def.LeakDamage;
                if ((e.Def.Skills & EnemySkill.StealsReward) != 0) RewardStealingLeaks++;
                Emit(CombatEventType.Leak, enemyId: e.Id, amount: e.Def.LeakDamage, pos: EnemyPos(i), code: e.Def.Code);
            }
        }

        /// <summary>Raccoon-type leaks this wave (RunFlow lowers the reward for each, GD 5.1).</summary>
        public int RewardStealingLeaks { get; private set; }

        /// <summary>Advances one enemy by a tick; true when it reached Doggo (p ≥ 1).</summary>
        bool Move(ref EnemyState e)
        {
            bool controlled = Controlled(in e);

            if ((e.Def.Skills & EnemySkill.Jumper) != 0)
            {
                if (e.Jumping)
                {
                    // Linear hop of FishJumpDistance over FishJumpDuration; no normal walking mid-air.
                    float u = (Time + Dt - e.JumpStart) / _c.FishJumpDuration;
                    if (u >= 1f - 1e-4f) { u = 1f; e.Jumping = false; }
                    e.P = e.JumpFromP + _c.FishJumpDistance * u;
                    return e.P >= 1f;
                }
                if (!controlled)
                {
                    e.JumpTimer += Dt;
                    if (e.JumpTimer >= _c.FishJumpInterval - 1e-4f)
                    {
                        e.JumpTimer = 0f;
                        e.Jumping = true;
                        e.JumpStart = Time;
                        e.JumpFromP = e.P;
                        e.P = e.JumpFromP + _c.FishJumpDistance * (Dt / _c.FishJumpDuration);
                        return e.P >= 1f;
                    }
                }
            }

            if (controlled) return false; // rooted/stunned: no movement (GD 6.4)

            if ((e.Def.Skills & EnemySkill.ChargeOnce) != 0 && !e.ChargeUsed && e.P >= _c.BoarChargeAtP)
            {
                e.ChargeUsed = true;
                e.Charging = true;
                e.ChargeUntil = Time + _c.BoarChargeDuration;
            }
            if (e.Charging && Time >= e.ChargeUntil - 1e-4f) e.Charging = false;

            // M39: the bat's dash — wind up (still), dash (fast), brake (slow), then fly on. Once.
            if ((e.Def.Skills & EnemySkill.DashOnce) != 0)
            {
                if (!e.DashUsed && e.P >= _c.BatDashAtP)
                {
                    e.DashUsed = true;
                    e.Dash = DashPhase.Windup;
                    e.DashUntil = Time + _c.BatWindup;
                }
                if (e.Dash != DashPhase.None && Time >= e.DashUntil - 1e-4f)
                {
                    if (e.Dash == DashPhase.Windup) { e.Dash = DashPhase.Dash; e.DashUntil = Time + _c.BatDashTime; }
                    else if (e.Dash == DashPhase.Dash) { e.Dash = DashPhase.Brake; e.DashUntil = Time + _c.BatBrakeTime; }
                    else e.Dash = DashPhase.None;
                }
                if (e.Dash == DashPhase.Windup) return false; // holds still: the player's window
            }

            float speed = _c.BaseSpeed * e.Def.SpeedFactor;
            if (e.Enraged) speed *= _c.EnrageSpeedMul;
            if (e.Charging) speed *= _c.BoarChargeMul;
            if (e.Dash == DashPhase.Dash) speed *= _c.BatDashMul;
            else if (e.Dash == DashPhase.Brake) speed *= _c.BatBrakeMul;
            if (Time < e.SlowUntil) speed *= e.SlowMul;
            e.P += speed * Dt;
            return e.P >= 1f;
        }

        void ResolveOutcome()
        {
            if (_run.Hp <= 0) { Outcome = CombatOutcome.Defeat; return; }
            if (_nextSpawn < _spawnTimes.Length) return;
            for (int i = 0; i < MaxEnemies; i++) if (_enemies[i].Alive) return;
            Outcome = CombatOutcome.WaveCleared;
        }

        void UpdateEnrage(ref EnemyState e)
        {
            if ((e.Def.Skills & EnemySkill.EnrageBelowHalf) != 0 && e.Hp < e.MaxHp * _c.EnrageHpRatio)
                e.Enraged = true;
        }

        // ---- events ----

        void Emit(CombatEventType type, int enemyId = -1, int itemUid = -1, int amount = 0, bool crit = false,
            Vec2 pos = default, char code = '\0')
        {
            if (_eventCount >= MaxEvents) return;
            _events[_eventCount++] = new CombatEvent
            {
                Type = type, EnemyId = enemyId, ItemUid = itemUid, Amount = amount, Crit = crit, Pos = pos, Code = code,
            };
        }

        void ReportOverflow()
        {
            if (Overflowed) return;
            Overflowed = true;
            Emit(CombatEventType.Overflow);
        }

        // ---- test hooks ----

        internal void DebugSetJumpTimer(int slot, float seconds) => _enemies[slot].JumpTimer = seconds;

        internal void DebugSetProgress(int slot, float p) => _enemies[slot].P = p;

        internal void DebugSetDot(int slot, float damage, float nextTick, float until)
        {
            _enemies[slot].DotDamage = damage;
            _enemies[slot].DotNextTick = nextTick;
            _enemies[slot].DotUntil = until;
        }

        internal void DebugSetHp(int slot, int hp)
        {
            _enemies[slot].Hp = hp;
            UpdateEnrage(ref _enemies[slot]);
        }
    }
}
