using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DoggoToss.Tests.Presentation
{
    public class FieldMapperTests
    {
        static readonly CombatDef C = GdV1.Build().Combat;

        [Test]
        public void FieldMapper_UniformScale_Centered()
        {
            var map = new FieldMapper(C, new Rect(0, 0, 1000, 500));
            float scale = 1000f / 1.12f; // width-limited: 1000/1.12 < 500/0.5
            Assert.That(map.Scale, Is.EqualTo(scale).Within(1e-2f));
            var doggo = map.ToLocal(C.DoggoPos);
            Assert.That(doggo.x, Is.EqualTo(0.16f * scale).Within(0.05f));
            Assert.That(doggo.y, Is.EqualTo((500f - 0.5f * scale) / 2f + 0.25f * scale).Within(0.05f));
        }

        [Test]
        public void FieldMapper_DepthScale_FarLaneSmaller()
        {
            var map = new FieldMapper(C, new Rect(0, 0, 1000, 500));
            Assert.That(map.DepthScale(0.53f), Is.EqualTo(0.85f).Within(1e-4f));
            Assert.That(map.DepthScale(0.83f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(map.DepthScale(0.40f), Is.EqualTo(0.85f).Within(1e-4f));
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
