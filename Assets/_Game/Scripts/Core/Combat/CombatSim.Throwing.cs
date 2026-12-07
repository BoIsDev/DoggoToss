using System;
using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>GD 6.1 throw batches: ready items share one 0.9583 s motion and leave the hand at 0.625 s.</summary>
    public sealed partial class CombatSim
    {
        ItemRuntime[] _items = Array.Empty<ItemRuntime>();
        bool _released;

        public bool MotionActive { get; private set; }
        public float MotionTime { get; private set; }
        public int ItemCount => _items.Length;
        public ref readonly ItemRuntime Item(int i) => ref _items[i];

        public static float EffectiveCooldown(CombatDef c, in ItemRuntime it) =>
            Math.Max(c.ThrowMotion, it.Def.Cooldown * (1f - it.CdReduction));

        void InitItems()
        {
            var buffs = AdjacencyResolver.Resolve(_run.Bag);
            var ordered = new List<(Cell anchor, ItemInstance item)>();
            foreach (var item in _run.Bag.Items)
            {
                if (item.Def.Kind != ItemKind.Attack) continue;
                _run.Bag.TryGetAnchor(item.Uid, out var anchor);
                ordered.Add((anchor, item));
            }
            _items = ordered.OrderBy(o => o.anchor.Y).ThenBy(o => o.anchor.X).ThenBy(o => o.item.Uid)
                .Select((o, index) =>
                {
                    buffs.TryGetValue(o.item.Uid, out var b);
                    return new ItemRuntime
                    {
                        Uid = o.item.Uid,
                        Def = o.item.Def,
                        Level = o.item.Level,
                        CdReduction = b.CdReduction,
                        DmgBonus = b.DmgBonus,
                        CritBonus = b.CritBonus,
                        Cooldown = _c.StartOffset + _c.StartOffsetStep * index,
                    };
                }).ToArray();
        }

        int SelectFor(in ItemRuntime it) => Targeting.Select(this, it.Def.Targets, it.Def.Range);

        void UpdateThrowing()
        {
            bool anyReadyWithTarget = false;
            for (int i = 0; i < _items.Length; i++)
            {
                ref var it = ref _items[i];
                bool hasTarget = SelectFor(in it) >= 0;
                if (!it.Ready && hasTarget)
                {
                    it.Cooldown -= Dt;
                    if (it.Cooldown <= 1e-5f) { it.Cooldown = 0f; if (!it.InBatch) it.Ready = true; }
                }
                if (it.Ready && hasTarget) anyReadyWithTarget = true;
            }

            if (!MotionActive)
            {
                if (!anyReadyWithTarget) return;
                MotionActive = true;
                MotionTime = 0f;
                _released = false;
            }

            if (!_released)
            {
                for (int i = 0; i < _items.Length; i++)
                {
                    ref var it = ref _items[i];
                    if (!it.Ready) continue;
                    it.Ready = false;
                    it.InBatch = true;
                    it.Cooldown = EffectiveCooldown(_c, in it); // GD: cooldown starts when accepted into the batch
                }
            }

            MotionTime += Dt;

            if (!_released && MotionTime >= _c.ThrowRelease - 1e-5f)
            {
                _released = true;
                for (int i = 0; i < _items.Length; i++)
                {
                    ref var it = ref _items[i];
                    if (!it.InBatch) continue;
                    it.InBatch = false;
                    int target = SelectFor(in it);
                    if (target >= 0)
                    {
                        Emit(CombatEventType.Throw, enemyId: _enemies[target].Id, itemUid: it.Uid, pos: _c.DoggoPos);
                        Launch(in it, target);
                    }
                    else
                    {
                        it.Ready = true; // no target at release: keep the turn, nothing is lost
                        it.Cooldown = 0f;
                    }
                }
            }

            if (MotionTime >= _c.ThrowMotion - 1e-5f) MotionActive = false;
        }

        // ---- test hooks ----

        internal int DebugPlaceEnemy(char code, float p, int lane) => Spawn(_balance.Enemy(code), p, lane);

        internal void DebugKill(int slot) => _enemies[slot].Alive = false;
    }
}
