using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>Demo mapping (render.mjs): x·W, y·H of the arena; sizes from the demo's formulas.</summary>
    public class FieldMapperTests
    {
        static readonly CombatDef C = GdV1.Build().Combat;

        [Test]
        public void ToLocal_MapsXIntoTheView_YTimesArenaHeight()
        {
            var map = new FieldMapper(1000f, 600f);
            var doggo = map.ToLocal(C.DoggoPos);
            Assert.That(doggo.x, Is.EqualTo((0.04f + 0.16f * 0.86f) * 1000f).Within(1e-3f));
            Assert.That(doggo.y, Is.EqualTo(420f).Within(1e-3f));
            // M32 (review): where enemies can be hit (x = 1.0) a whole enemy shows; the spawn point is at the very edge.
            float atOne = map.ToLocal(new Vec2(1f, 0.53f)).x, half = map.EnemyWidth(0.53f, false) / 2f;
            Assert.That(atOne + half, Is.LessThanOrEqualTo(1000f), "a hittable enemy is fully on screen");
            Assert.That(map.ToLocal(new Vec2(1.08f, 0.53f)).x, Is.GreaterThan(950f), "spawns at the right edge (walks in)");
        }

        [Test]
        public void Depth_AndSizes_FollowDemo()
        {
            var map = new FieldMapper(1000f, 600f);
            Assert.That(map.Depth(0.50f), Is.EqualTo(0.90f).Within(1e-5f));
            Assert.That(map.Depth(0.83f), Is.EqualTo(0.90f + 0.33f * 0.35f).Within(1e-5f));
            Assert.That(map.EnemyWidth(0.70f, false), Is.EqualTo(Mathf.Min(180f, 234f) * map.Depth(0.70f)).Within(1e-3f));
            Assert.That(map.EnemyWidth(0.70f, true), Is.EqualTo(Mathf.Min(270f, 234f) * map.Depth(0.70f)).Within(1e-3f), "boss");
            Assert.That(map.HeroHeight(0.70f), Is.EqualTo(Mathf.Min(245f, 288f) * map.Depth(0.70f) * 1.25f).Within(1e-3f));
            Assert.That(map.ProjectileSize(false), Is.EqualTo(80f).Within(1e-3f));
            Assert.That(map.ProjectileSize(true), Is.EqualTo(100f).Within(1e-3f));
            Assert.That(map.TrapSize, Is.EqualTo(90f).Within(1e-3f));
        }
    }

    public class FixedStepperTests
    {
        static int Total(params float[] frames)
        {
            double acc = 0;
            int steps = 0;
            foreach (var f in frames) steps += FixedStepper.Steps(ref acc, f, 1f, 1f / 60f, 8);
            return steps;
        }

        [Test]
        public void SameTotalTime_SameSteps_RegardlessOfChunking()
        {
            Assert.That(Total(Enumerable.Repeat(1f / 60f, 60).ToArray()), Is.EqualTo(60));
            Assert.That(Total(Enumerable.Repeat(1f / 30f, 30).ToArray()), Is.EqualTo(60));
            Assert.That(Total(Enumerable.Repeat(0.1f, 10).ToArray()), Is.EqualTo(60));
            Assert.That(Total(0.005f, 0.045f, 0.1f, 0.05f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f), Is.EqualTo(60));
        }

        [Test]
        public void Speed_MultipliesSteps()
        {
            double acc = 0;
            Assert.That(FixedStepper.Steps(ref acc, 1f / 60f, 4f, 1f / 60f, 8), Is.EqualTo(4));
        }

        [Test]
        public void LongFrame_CapsSteps_AndDropsBacklog()
        {
            double acc = 0;
            Assert.That(FixedStepper.Steps(ref acc, 2f, 1f, 1f / 60f, 8), Is.EqualTo(8));
            Assert.That(acc, Is.LessThan(1f / 60f), "no fast-forward after a stall");
        }
    }
}
