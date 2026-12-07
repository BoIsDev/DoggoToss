using System;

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
                case "kibble-bag": return ProjectileKind.Pellet;
                default: return ProjectileKind.Arc;
            }
        }

        /// <summary>Area radius when the item hits everything around its landing point (Water, Chicken), else 0.</summary>
        float SplashRadius(ItemDef def) =>
            def.Id == "water-balloon" ? _c.WaterRadius : def.Id == "rubber-chicken" ? _c.ChickenRadius : 0f;

        static bool SetsTrap(ItemDef def) => def.Id == "banana-peel";

        void Launch(in ItemRuntime item, int targetSlot)
        {
            var hit = HitInfo.For(item.Def, item.Level, item.DmgBonus, item.CritBonus, _c, item.Uid);
            var start = _c.DoggoPos;
            var targetPos = EnemyPos(targetSlot);
            if (KindOf(item.Def) == ProjectileKind.Pellet) { LaunchPellets(in hit, start, targetPos); return; }

            int p = FreeProjectile();
            if (p < 0) { ReportOverflow(); return; }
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
                    case ProjectileKind.Pellet:
                        UpdatePellet(ref pr);
                        break;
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
            if (SetsTrap(pr.Hit.Def))
            {
                PlaceTrap(pr.End, in pr.Hit); // GD 6.2: Banana always leaves its trap, even if the target died
                pr.Active = false;
                return;
            }

            float radius = SplashRadius(pr.Hit.Def);
            if (radius > 0f)
            {
                Emit(CombatEventType.Land, itemUid: pr.Hit.ItemUid, pos: pr.End);
                for (int i = 0; i < MaxEnemies; i++)
                {
                    if (!_enemies[i].Alive) continue;
                    if (Vec2.Distance(EnemyPos(i), pr.End) <= radius) ApplyHit(i, in pr.Hit);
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
            if (pr.Kind == ProjectileKind.Pierce || pr.Kind == ProjectileKind.Boomerang)
            {
                // GD 6.2: fly along the aim ray to the field edge in 0.85 s; does not follow the target.
                pr.End = RayExit(pr.Start, pr.End - pr.Start);
                pr.Duration = _c.PierceDuration;
                pr.TargetSlot = -1;
                pr.TargetId = -1;
                return;
            }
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

        /// <summary>Where a ray from start along dir leaves the field rectangle.</summary>
        Vec2 RayExit(Vec2 start, Vec2 dir)
        {
            float len = dir.Length;
            if (len < 1e-6f) dir = new Vec2(1f, 0f); else dir = dir * (1f / len);
            float t = float.MaxValue;
            if (dir.X > 1e-6f) t = Math.Min(t, (_c.FieldMaxX - start.X) / dir.X);
            if (dir.X < -1e-6f) t = Math.Min(t, (_c.FieldMinX - start.X) / dir.X);
            if (dir.Y > 1e-6f) t = Math.Min(t, (_c.FieldMaxY - start.Y) / dir.Y);
            if (dir.Y < -1e-6f) t = Math.Min(t, (_c.FieldMinY - start.Y) / dir.Y);
            return start + dir * t;
        }

        /// <summary>
        /// Frisbee/Bone: straight flight with a slight sideways curve, swept collision along the tick's segment so
        /// nothing is skipped at low frame rates. Each enemy is hit once per direction; Bone flies back and resets.
        /// </summary>
        void UpdatePierce(ref ProjectileState pr)
        {
            var prev = pr.Pos;
            pr.T += Dt;
            float u = pr.T >= pr.Duration ? 1f : pr.T / pr.Duration;
            var from = pr.Phase == 0 ? pr.Start : pr.End;
            var to = pr.Phase == 0 ? pr.End : pr.Start;
            var dir = to - from;
            float len = dir.Length;
            var normal = len > 1e-6f ? new Vec2(-dir.Y / len, dir.X / len) : default;
            pr.Pos = Vec2.Lerp(from, to, u) + normal * (_c.PierceCurve * (float)Math.Sin(Math.PI * u));
            pr.Height = 0f;

            for (int i = 0; i < MaxEnemies; i++)
            {
                ref readonly var e = ref _enemies[i];
                if (!Targeting.CanHit(in e, pr.Hit.Def.Targets)) continue;
                ulong bit = 1UL << (e.Id & 63);
                if ((pr.HitMask & bit) != 0) continue;
                if (Vec2.DistanceToSegment(EnemyPos(i), prev, pr.Pos) > _c.PierceRadius) continue;
                pr.HitMask |= bit;
                ApplyHit(i, in pr.Hit);
            }

            if (u < 1f) return;
            if (pr.Kind == ProjectileKind.Boomerang && pr.Phase == 0)
            {
                pr.Phase = 1;
                pr.T = 0f;
                pr.HitMask = 0; // the way back may hit the same enemies again
            }
            else
            {
                pr.Active = false;
            }
        }

        /// <summary>GD 4.2/6.2 Kibble: n pellets at once, evenly across a 30° fan around the aim direction.</summary>
        void LaunchPellets(in HitInfo hit, Vec2 start, Vec2 targetPos)
        {
            int n = (int)hit.Def.LevelStat(StatKeys.Pellets, hit.Level);
            var aim = targetPos - start;
            double baseAngle = Math.Atan2(aim.Y, aim.X);
            double spread = _c.KibbleSpreadDeg * Math.PI / 180.0;
            for (int i = 0; i < n; i++)
            {
                double a = baseAngle + (n == 1 ? 0.0 : -spread / 2 + spread * i / (n - 1));
                int p = FreeProjectile();
                if (p < 0) { ReportOverflow(); return; }
                _projectiles[p] = new ProjectileState
                {
                    Active = true,
                    Kind = ProjectileKind.Pellet,
                    Hit = hit,
                    Start = start,
                    Pos = start,
                    Dir = new Vec2((float)Math.Cos(a), (float)Math.Sin(a)),
                    TargetSlot = -1,
                    TargetId = -1,
                };
            }
        }

        /// <summary>Straight flight; stops at the first hittable enemy its swept segment touches, or at max distance.</summary>
        void UpdatePellet(ref ProjectileState pr)
        {
            float step = Math.Min(_c.KibbleSpeed * Dt, _c.KibbleMaxDistance - pr.Traveled);
            var prev = pr.Pos;
            pr.Pos = prev + pr.Dir * step;
            pr.Traveled += step;

            int first = -1;
            float firstAlong = float.MaxValue;
            for (int i = 0; i < MaxEnemies; i++)
            {
                ref readonly var e = ref _enemies[i];
                if (!Targeting.CanHit(in e, pr.Hit.Def.Targets)) continue;
                var ep = EnemyPos(i);
                if (Vec2.DistanceToSegment(ep, prev, pr.Pos) > _c.PelletRadius) continue;
                float along = (ep.X - prev.X) * pr.Dir.X + (ep.Y - prev.Y) * pr.Dir.Y;
                if (along < firstAlong || (along == firstAlong && e.Id < _enemies[first].Id)) { first = i; firstAlong = along; }
            }
            if (first >= 0)
            {
                ApplyHit(first, in pr.Hit);
                pr.Active = false;
                return;
            }
            if (pr.Traveled >= _c.KibbleMaxDistance - 1e-6f) pr.Active = false;
        }
    }
}
