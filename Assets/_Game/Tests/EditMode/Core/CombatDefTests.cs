using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class CombatDefTests
    {
        static readonly CombatDef C = GdV1.Build().Combat;
        const float Tol = 1e-5f;

        [Test]
        public void GdV1_Combat_FieldAndPath()
        {
            Assert.That(C.DoggoPos.X, Is.EqualTo(0.16f).Within(Tol));
            Assert.That(C.DoggoPos.Y, Is.EqualTo(0.70f).Within(Tol));
            Assert.That(C.PathStartX, Is.EqualTo(1.08f).Within(Tol));
            Assert.That(C.PathEndX, Is.EqualTo(0.28f).Within(Tol));
            Assert.That(C.LaneY, Is.EqualTo(new[] { 0.53f, 0.68f, 0.83f }));
            Assert.That(C.ConvergeFromP, Is.EqualTo(0.55f).Within(Tol));
            Assert.That(C.ConvergeY, Is.EqualTo(0.70f).Within(Tol));
            Assert.That(C.BaseSpeed, Is.EqualTo(0.0384f).Within(Tol));
            Assert.That((C.FieldMinX, C.FieldMaxX, C.FieldMinY, C.FieldMaxY), Is.EqualTo((0f, 1.12f, 0.45f, 0.95f)));
        }

        [Test]
        public void GdV1_Combat_Timings()
        {
            Assert.That(C.ThrowMotion, Is.EqualTo(0.9583f).Within(Tol));
            Assert.That(C.ThrowRelease, Is.EqualTo(0.625f).Within(Tol));
            Assert.That(C.StartOffset, Is.EqualTo(0.3f).Within(Tol));
            Assert.That(C.StartOffsetStep, Is.EqualTo(0.28f).Within(Tol));
            Assert.That(C.ArcDuration, Is.EqualTo(0.48f).Within(Tol));
            Assert.That(C.ArcHeight, Is.EqualTo(0.13f).Within(Tol));
            Assert.That(C.PierceDuration, Is.EqualTo(0.85f).Within(Tol));
            Assert.That(C.PierceCurve, Is.EqualTo(0.018f).Within(Tol));
            Assert.That(C.PierceRadius, Is.EqualTo(0.055f).Within(Tol));
            Assert.That(C.TennisHopDuration, Is.EqualTo(0.24f).Within(Tol));
            Assert.That(C.TennisHopHeight, Is.EqualTo(0.07f).Within(Tol));
            Assert.That(C.TennisHopRadius, Is.EqualTo(0.32f).Within(Tol));
            Assert.That(C.TennisHopFactor, Is.EqualTo(0.72f).Within(Tol));
            Assert.That(C.SpawnGap, Is.EqualTo(1.5f).Within(Tol));
            Assert.That(C.FlyerGroupGap, Is.EqualTo(0.25f).Within(Tol));
            Assert.That(C.BossGap, Is.EqualTo(2f).Within(Tol));
        }

        [Test]
        public void GdV1_Combat_Rules()
        {
            Assert.That(C.CritCap, Is.EqualTo(0.5f).Within(Tol));
            Assert.That(C.CritMultiplier, Is.EqualTo(2f).Within(Tol));
            Assert.That(C.WaterRadius, Is.EqualTo(0.18f).Within(Tol));
            Assert.That(C.WaterSlow, Is.EqualTo(0.5f).Within(Tol));
            Assert.That(C.BoneHealCapPerWave, Is.EqualTo(10));
            Assert.That(C.EnrageHpRatio, Is.EqualTo(0.5f).Within(Tol));
            Assert.That(C.EnrageSpeedMul, Is.EqualTo(1.3f).Within(Tol));
            Assert.That(C.RunWaveCount, Is.EqualTo(5));
        }

        [Test]
        public void GdV1_M3Constants()
        {
            Assert.That(C.TrapLife, Is.EqualTo(7f).Within(Tol));
            Assert.That(C.TrapRadius, Is.EqualTo(0.09f).Within(Tol));
            Assert.That(C.ChickenRadius, Is.EqualTo(0.12f).Within(Tol));
            Assert.That(C.ChickenStun, Is.EqualTo(0.25f).Within(Tol));
            Assert.That(C.KibbleSpreadDeg, Is.EqualTo(30f).Within(Tol));
            Assert.That(C.KibbleSpeed, Is.EqualTo(1.4f).Within(Tol));
            Assert.That(C.KibbleMaxDistance, Is.EqualTo(0.45f).Within(Tol));
            Assert.That(C.PelletRadius, Is.EqualTo(0.055f).Within(Tol));
            Assert.That(C.MudWeakenDuration, Is.EqualTo(4f).Within(Tol));
            Assert.That(C.MudDotTicks, Is.EqualTo(4));
            Assert.That(C.MudDotInterval, Is.EqualTo(1f).Within(Tol));
            Assert.That(C.MudDotBase, Is.EqualTo(2f).Within(Tol));
            Assert.That(C.RopePull, Is.EqualTo(0.03f).Within(Tol));
            Assert.That(C.BoarChargeAtP, Is.EqualTo(0.32f).Within(Tol));
            Assert.That(C.BoarChargeMul, Is.EqualTo(2.5f).Within(Tol));
            Assert.That(C.BoarChargeDuration, Is.EqualTo(1.5f).Within(Tol));
            Assert.That(C.FishJumpInterval, Is.EqualTo(3f).Within(Tol));
            Assert.That(C.FishJumpDuration, Is.EqualTo(0.4f).Within(Tol));
            Assert.That(C.FishJumpDistance, Is.EqualTo(0.05f).Within(Tol));
            Assert.That(C.SplitCount, Is.EqualTo(2));
            Assert.That(C.SummonThresholds, Is.EqualTo(new[] { 0.6f, 0.3f }));
            Assert.That(C.SummonCount, Is.EqualTo(2));
            Assert.That(C.BossControlFactor, Is.EqualTo(0.5f).Within(Tol));
            Assert.That(C.ArmoredPushFactor, Is.EqualTo(0.5f).Within(Tol));
            Assert.That(C.RaccoonPenalty, Is.EqualTo(3));
        }

        [Test]
        public void GdV1_SummonDefs()
        {
            var b = GdV1.Build();
            var child = b.Enemy('p');
            Assert.That((child.IsSummon, child.HpFactor, child.SpeedFactor, child.Armor, child.LeakDamage), Is.EqualTo((true, 0.3f, 1.2f, 0, 10)));
            var monkey = b.Enemy('m');
            Assert.That((monkey.IsSummon, monkey.HpFactor, monkey.SpeedFactor, monkey.LeakDamage, monkey.Skills), Is.EqualTo((true, 0.5f, 1.1f, 20, EnemySkill.DodgeFirstHit)));
        }

        [Test]
        public void GdV1_EnemySkills_M3()
        {
            var b = GdV1.Build();
            Assert.That(b.Enemy('I').Skills, Is.EqualTo(EnemySkill.ImmuneControl));
            Assert.That(b.Enemy('O').Skills, Is.EqualTo(EnemySkill.ChargeOnce));
            Assert.That(b.Enemy('F').Skills, Is.EqualTo(EnemySkill.Jumper));
            Assert.That(b.Enemy('P').Skills, Is.EqualTo(EnemySkill.SplitOnDeath));
            Assert.That(b.Enemy('K').Skills, Is.EqualTo(EnemySkill.BossSummons | EnemySkill.Boss));
            Assert.That(b.Enemy('Q').Skills, Is.EqualTo(EnemySkill.StealsReward));
            Assert.That(b.Enemy('T').Skills, Is.EqualTo(EnemySkill.Armored));
        }

        [Test]
        public void GdV1_EnemySkills()
        {
            var b = GdV1.Build();
            Assert.That(b.Enemy('R').Skills, Is.EqualTo(EnemySkill.EnrageBelowHalf));
            Assert.That(b.Enemy('M').Skills, Is.EqualTo(EnemySkill.DodgeFirstHit));
            Assert.That(b.Enemy('B').Skills, Is.EqualTo(EnemySkill.None));
        }
    }
}
