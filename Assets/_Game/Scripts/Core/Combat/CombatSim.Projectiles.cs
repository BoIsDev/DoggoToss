namespace DoggoToss.Core
{
    /// <summary>GD 6.2 projectile flights. Arrivals resolve in projectile slot order inside the hit phase.</summary>
    public sealed partial class CombatSim
    {
        const int MaxProjectiles = 64;
        readonly ProjectileState[] _projectiles = new ProjectileState[MaxProjectiles];

        public int ProjectileCapacity => MaxProjectiles;
        public ref readonly ProjectileState Projectile(int i) => ref _projectiles[i];

        static ProjectileKind KindOf(ItemDef def)
        {
            switch (def.Id)
            {
                case "tennis-ball": return ProjectileKind.Tennis;
                case "frisbee": return ProjectileKind.Pierce;
                case "bone-boomerang": return ProjectileKind.Boomerang;
                default: return ProjectileKind.Arc;
            }
        }

        static bool Splashes(ItemDef def) => def.Id == "water-balloon";

        void Launch(in ItemRuntime item, int targetSlot)
        {
            int p = FreeProjectile();
            if (p < 0) return;
            var hit = HitInfo.For(item.Def, item.Level, item.DmgBonus, item.CritBonus, _c, item.Uid);
            var start = _c.DoggoPos;
            var targetPos = EnemyPos(targetSlot);
            ref var pr = ref _projectiles[p];
            pr = new ProjectileState
            {
                Active = true,
                Kind = KindOf(item.Def),
                Hit = hit,
                Start = start,
                End = targetPos,
                Pos = start,
                TargetId = _enemies[targetSlot].Id,
                TargetSlot = targetSlot,
                Duration = _c.ArcDuration,
                PeakHeight = _c.ArcHeight,
            };
            LaunchKind(ref pr);
        }

        int FreeProjectile()
        {
            for (int i = 0; i < MaxProjectiles; i++) if (!_projectiles[i].Active) return i;
            return -1;
        }

        void UpdateProjectiles()
        {
            for (int i = 0; i < MaxProjectiles; i++)
            {
                ref var pr = ref _projectiles[i];
                if (!pr.Active) continue;
                switch (pr.Kind)
                {
                    case ProjectileKind.Pierce:
                    case ProjectileKind.Boomerang:
                        UpdatePierce(ref pr);
                        break;
                    default:
                        UpdateFlight(ref pr);
                        break;
                }
            }
        }

        /// <summary>True when the followed enemy still occupies its slot and can be hit.</summary>
        bool TargetValid(in ProjectileState pr) =>
            pr.TargetSlot >= 0 && _enemies[pr.TargetSlot].Id == pr.TargetId
            && Targeting.CanHit(in _enemies[pr.TargetSlot], pr.Hit.Def.Targets);

        /// <summary>Arc-style flight that follows its target while it lives, else lands at the last known point.</summary>
        void UpdateFlight(ref ProjectileState pr)
        {
            bool valid = TargetValid(in pr);
            if (valid) pr.End = EnemyPos(pr.TargetSlot);
            else pr.TargetSlot = -1;

            pr.T += Dt;
            float u = pr.T >= pr.Duration ? 1f : pr.T / pr.Duration;
            pr.Pos = Vec2.Lerp(pr.Start, pr.End, u);
            pr.Height = 4f * pr.PeakHeight * u * (1f - u);
            if (u < 1f) return;

            Arrive(ref pr, valid);
        }

        void Arrive(ref ProjectileState pr, bool targetValid)
        {
            if (Splashes(pr.Hit.Def))
            {
                Emit(CombatEventType.Land, itemUid: pr.Hit.ItemUid, pos: pr.End);
                for (int i = 0; i < MaxEnemies; i++)
                {
                    if (!_enemies[i].Alive) continue;
                    if (Vec2.Distance(EnemyPos(i), pr.End) <= _c.WaterRadius) ApplyHit(i, in pr.Hit);
                }
                pr.Active = false;
                return;
            }

            if (pr.Kind == ProjectileKind.Tennis) { ArriveTennis(ref pr, targetValid); return; }

            if (targetValid) ApplyHit(pr.TargetSlot, in pr.Hit);
            else Emit(CombatEventType.Land, itemUid: pr.Hit.ItemUid, pos: pr.End);
            pr.Active = false;
        }

        void LaunchKind(ref ProjectileState pr)
        {
            if (pr.Kind == ProjectileKind.Tennis)
            {
                pr.FlightsLeft = 1 + (int)pr.Hit.Def.LevelStat(StatKeys.MaxBounces, pr.Hit.Level);
                pr.TargetsLeft = (int)pr.Hit.Def.LevelStat(StatKeys.MaxTargets, pr.Hit.Level);
            }
        }

        /// <summary>
        /// GD 4.2/6.2 Tennis: every flight (first 0.48 s, hops 0.24 s) uses one flight; only hits use the target
        /// budget. After each landing, hop to the nearest enemy not yet in this chain within 0.32. Hit n deals
        /// ×0.72^n where n = flights flown before it. A lost target still costs its flight [Claude].
        /// </summary>
        void ArriveTennis(ref ProjectileState pr, bool targetValid)
        {
            pr.FlightsLeft--;
            if (targetValid)
            {
                pr.HitMask |= 1UL << (pr.TargetId & 63);
                pr.Hit.Hop = pr.FlightIndex;
                if (ApplyHit(pr.TargetSlot, in pr.Hit)) pr.TargetsLeft--;
            }
            else
            {
                Emit(CombatEventType.Land, itemUid: pr.Hit.ItemUid, pos: pr.End);
            }

            if (pr.FlightsLeft > 0 && pr.TargetsLeft > 0)
            {
                int next = NearestUnhit(pr.End, _c.TennisHopRadius, pr.HitMask, pr.Hit.Def.Targets);
                if (next >= 0)
                {
                    pr.Start = pr.End;
                    pr.End = EnemyPos(next);
                    pr.TargetSlot = next;
                    pr.TargetId = _enemies[next].Id;
                    pr.T = 0f;
                    pr.Duration = _c.TennisHopDuration;
                    pr.PeakHeight = _c.TennisHopHeight;
                    pr.FlightIndex++;
                    return;
                }
            }
            pr.Active = false;
        }

        int NearestUnhit(Vec2 from, float radius, ulong mask, TargetMask targets)
        {
            int best = -1;
            float bestDist = 0f;
            for (int i = 0; i < MaxEnemies; i++)
            {
                ref readonly var e = ref _enemies[i];
                if (!Targeting.CanHit(in e, targets) || (mask & (1UL << (e.Id & 63))) != 0) continue;
                float d = Vec2.Distance(from, EnemyPos(i));
                if (d > radius) continue;
                if (best < 0 || d < bestDist || (d == bestDist && e.Id < _enemies[best].Id)) { best = i; bestDist = d; }
            }
            return best;
        }

        void UpdatePierce(ref ProjectileState pr) => UpdateFlight(ref pr);
    }
}
