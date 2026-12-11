using System;

namespace DoggoToss.Core
{
    /// <summary>
    /// GD 6.4 status rules in one place. Ice cube is immune to slow/root/stun/push/pull; bats to push/pull;
    /// the boss takes half durations and half push/pull (slow keeps its full strength).
    /// </summary>
    public sealed partial class CombatSim
    {
        bool Has(in EnemyState e, EnemySkill s) => (e.Def.Skills & s) != 0;

        float BossScaled(in EnemyState e, float value) => Has(in e, EnemySkill.Boss) ? value * _c.BossControlFactor : value;

        /// <summary>Root or stun: the later end wins, durations never stack.</summary>
        internal void ApplyControl(int slot, float duration)
        {
            ref var e = ref _enemies[slot];
            if (!e.Alive || duration <= 0f || Has(in e, EnemySkill.ImmuneControl)) return;
            e.ControlUntil = Math.Max(e.ControlUntil, Time + BossScaled(in e, duration));
            OnControlled(ref e);
        }

        /// <summary>Push (Chicken) or pull (Rope): both move the enemy back, away from Doggo.</summary>
        internal void ApplyPush(int slot, float progress, bool fromChicken)
        {
            ref var e = ref _enemies[slot];
            if (!e.Alive || progress <= 0f || Has(in e, EnemySkill.ImmuneControl) || e.Def.Flying) return;
            float factor = Has(in e, EnemySkill.Boss) ? _c.BossControlFactor
                : fromChicken && Has(in e, EnemySkill.Armored) ? _c.ArmoredPushFactor
                : 1f;
            e.P = Math.Max(0f, Math.Min(1f, e.P - progress * factor));
        }

        /// <summary>Strongest slow wins; the same strength refreshes; weaker is ignored. Boss: half duration.</summary>
        internal void ApplySlowFor(int slot, float mul, float duration)
        {
            ref var e = ref _enemies[slot];
            if (!e.Alive || Has(in e, EnemySkill.ImmuneControl)) return;
            bool active = Time < e.SlowUntil;
            if (active && mul > e.SlowMul) return;
            float until = Time + BossScaled(in e, duration);
            // Same strength refreshes but never shortens a longer slow that is already running.
            e.SlowUntil = active && mul == e.SlowMul ? Math.Max(e.SlowUntil, until) : until;
            e.SlowMul = mul;
        }

        /// <summary>One weaken level at a time: stronger replaces, equal refreshes, weaker is ignored.</summary>
        internal void ApplyWeaken(int slot, float amount, float duration)
        {
            ref var e = ref _enemies[slot];
            if (!e.Alive || amount <= 0f) return;
            bool active = Time < e.WeakenUntil;
            if (active && amount < e.WeakenAmount) return;
            e.WeakenAmount = amount;
            e.WeakenUntil = Time + duration;
        }

        /// <summary>
        /// One DoT source (the strongest). Equal strength only moves the end time and keeps the tick rhythm;
        /// a stronger source restarts with its own rhythm.
        /// </summary>
        internal void ApplyDot(int slot, float rawPerTick, int itemUid, float firstTickDelay, float duration)
        {
            ref var e = ref _enemies[slot];
            if (!e.Alive || rawPerTick <= 0f) return;
            bool active = e.DotDamage > 0f;
            if (active && rawPerTick < e.DotDamage) return;
            if (active && rawPerTick == e.DotDamage)
            {
                e.DotUntil = Time + duration;
                return;
            }
            e.DotDamage = rawPerTick;
            e.DotItemUid = itemUid;
            e.DotNextTick = Time + firstTickDelay;
            e.DotUntil = Time + duration;
        }

        /// <summary>Weaken bonus in effect now. DoT ticks landing exactly at expiry still count it (GD 6.4).</summary>
        float ActiveWeaken(in EnemyState e, bool forDotTick)
        {
            const float eps = 1e-4f;
            bool on = forDotTick ? Time <= e.WeakenUntil + eps : Time < e.WeakenUntil;
            return on ? e.WeakenAmount : 0f;
        }

        bool Controlled(in EnemyState e) => Time < e.ControlUntil;

        /// <summary>DoT ticks (in the hit phase): no crit, armor applies, weaken applies, never dodged.</summary>
        void UpdateDots()
        {
            const float eps = 1e-4f;
            for (int i = 0; i < MaxEnemies; i++)
            {
                ref var e = ref _enemies[i];
                if (!e.Alive || e.DotDamage <= 0f) continue;
                while (e.Alive && e.DotDamage > 0f && Time + eps >= e.DotNextTick)
                {
                    if (e.DotNextTick > e.DotUntil + eps) { e.DotDamage = 0f; break; }
                    if (CanTakeDot(in e))
                    {
                        int dmg = DamageCalc.Final(e.DotDamage, e.Def.Armor, ActiveWeaken(in e, true));
                        e.Hp -= dmg;
                        Emit(CombatEventType.Hit, enemyId: e.Id, itemUid: e.DotItemUid, amount: dmg, pos: EnemyPos(i), code: e.Def.Code);
                        UpdateEnrage(ref e);
                        CheckSummons(ref e);
                        if (e.Hp <= 0) { Die(i, e.DotItemUid, 0); break; }
                    }
                    e.DotNextTick += _c.MudDotInterval;
                }
                if (e.Alive && e.DotDamage > 0f && e.DotNextTick > e.DotUntil + eps) e.DotDamage = 0f;
            }
        }

        /// <summary>A jumping fish skips ticks; the DoT does not get extended for it (GD 6.4).</summary>
        static bool CanTakeDot(in EnemyState e) => !e.Jumping;

        /// <summary>Root/stun cancels a running boar charge for good (GD 6.4).</summary>
        static void OnControlled(ref EnemyState e)
        {
            e.Charging = false;
            if (e.Dash == DashPhase.Windup || e.Dash == DashPhase.Dash) e.Dash = DashPhase.None; // M39: control breaks the dash
        }
    }
}
