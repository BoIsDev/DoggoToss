using System;

namespace DoggoToss.Core
{
    /// <summary>GD 6.3/6.4: hittable → dodge → damage → effects → death (+ Bone heal).</summary>
    public sealed partial class CombatSim
    {
        int _healedThisWave;

        /// <summary>Applies one hit; false when it did nothing (dead, unhittable or dodged).</summary>
        internal bool ApplyHit(int slot, in HitInfo hit)
        {
            ref var e = ref _enemies[slot];
            if (!Targeting.CanHit(in e, hit.Def.Targets)) return false;
            var pos = EnemyPos(slot);

            if (e.DodgeAvailable)
            {
                e.DodgeAvailable = false;
                Emit(CombatEventType.Dodge, enemyId: e.Id, itemUid: hit.ItemUid, pos: pos);
                return false;
            }

            bool crit = hit.CritChance > 0f && _rng.NextFloat() < hit.CritChance;
            float hopPow = (float)Math.Pow(_c.TennisHopFactor, hit.Hop);
            float raw = DamageCalc.Raw(hit.Def.BaseDamage, hit.Level, hit.DmgBonus, hopPow, crit, _c.CritMultiplier);
            int dmg = DamageCalc.Final(raw, e.Def.Armor, 0f);
            e.Hp -= dmg;
            Emit(CombatEventType.Hit, enemyId: e.Id, itemUid: hit.ItemUid, amount: dmg, crit: crit, pos: pos);

            if (hit.SlowDuration > 0f) ApplySlow(ref e, _c.WaterSlow, hit.SlowDuration);
            UpdateEnrage(ref e);

            if (e.Hp <= 0)
            {
                e.Alive = false;
                Emit(CombatEventType.Kill, enemyId: e.Id, itemUid: hit.ItemUid, pos: pos);
                if (hit.HealPerKill > 0) Heal(hit.HealPerKill, hit.ItemUid);
            }
            return true;
        }

        /// <summary>Strongest slow wins; the same strength refreshes the duration; weaker is ignored.</summary>
        void ApplySlow(ref EnemyState e, float mul, float duration)
        {
            bool active = Time < e.SlowUntil;
            if (active && mul > e.SlowMul) return;
            e.SlowMul = mul;
            e.SlowUntil = Time + duration;
        }

        void Heal(int amount, int itemUid)
        {
            if (_run.Hp <= 0) return; // a downed Doggo is never healed back up (GD 6.4)
            int give = Math.Min(amount, Math.Min(_c.BoneHealCapPerWave - _healedThisWave, _run.MaxHp - _run.Hp));
            if (give <= 0) return;
            _run.Hp += give;
            _healedThisWave += give;
            Emit(CombatEventType.Heal, itemUid: itemUid, amount: give, pos: _c.DoggoPos);
        }
    }
}
