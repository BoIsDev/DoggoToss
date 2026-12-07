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
            int dmg = DamageCalc.Final(raw, hit.IgnoreArmor ? 0 : e.Def.Armor, ActiveWeaken(in e, false));
            e.Hp -= dmg;
            Emit(CombatEventType.Hit, enemyId: e.Id, itemUid: hit.ItemUid, amount: dmg, crit: crit, pos: pos, code: e.Def.Code);

            UpdateEnrage(ref e);
            CheckSummons(ref e);
            if (e.Hp > 0)
            {
                // Effects after the damage, so Mud's opening hit does not profit from its own weaken (GD 6.3).
                if (hit.SlowDuration > 0f) ApplySlowFor(slot, _c.WaterSlow, hit.SlowDuration);
                if (hit.WeakenAmount > 0f) ApplyWeaken(slot, hit.WeakenAmount, _c.MudWeakenDuration);
                if (hit.DotRawPerTick > 0f)
                    ApplyDot(slot, hit.DotRawPerTick, hit.ItemUid, _c.MudDotInterval, _c.MudDotInterval * _c.MudDotTicks);
                if (hit.ControlDuration > 0f) ApplyControl(slot, hit.ControlDuration);
                if (hit.PushDistance > 0f) ApplyPush(slot, hit.PushDistance, hit.FromChicken);
            }

            if (e.Hp <= 0) Die(slot, hit.ItemUid, hit.HealPerKill);
            return true;
        }

        /// <summary>Death (GD 6.4 "death" step): one kill per enemy, one source. Heals only if that source heals.</summary>
        void Die(int slot, int itemUid, int healPerKill)
        {
            ref var e = ref _enemies[slot];
            if (!e.Alive) return;
            e.Alive = false;
            e.DotDamage = 0f;
            OnDeathSpawns(in e);
            Emit(CombatEventType.Kill, enemyId: e.Id, itemUid: itemUid, pos: EnemyPos(slot), code: e.Def.Code);
            if (healPerKill > 0) Heal(healPerKill, itemUid);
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
