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
            Assert.That(C.RunWaveCount, Is.EqualTo(2));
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
