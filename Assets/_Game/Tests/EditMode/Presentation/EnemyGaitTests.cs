using System.Collections.Generic;
using System.Linq;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>M45: every enemy but the bat moves its picture in its own way, within sane limits.</summary>
    public class EnemyGaitTests
    {
        // The gait maths is checked at speed 1; the user's multipliers from the Animation Speeds tool are tested apart.
        [SetUp]
        public void NeutralSpeeds() => AnimationSpeeds.Apply(null);

        [TearDown]
        public void ShippedSpeeds() => AnimationSpeeds.Reload();

        const string Animated = "BRPpMmCQOTKFI";

        static IEnumerable<EnemyGait.Pose> Cycle(char code, int samples = 64)
        {
            float period = 1f / EnemyGait.Rate(EnemyGait.KindOf(code));
            for (int i = 0; i < samples; i++) yield return EnemyGait.For(code, period * i / samples);
        }

        /// <summary>M47 (user): battles run at 2x, so legged walkers and the fish step at about half their M46b rate.</summary>
        [Test]
        public void Rates_TunedFor2x()
        {
            var want = new Dictionary<EnemyGait.Kind, float>
            {
                // M48: the walkers with Flow-video loops play them at 12 frames/s x the reviewed speed in a 2x battle
                // (rate = 12 x speed / (2 x frames)); the slimes keep their M47 rate.
                { EnemyGait.Kind.Slime, 1.6f }, { EnemyGait.Kind.Monkey, 0.4688f }, { EnemyGait.Kind.Chicken, 0.5769f },
                { EnemyGait.Kind.Raccoon, 0.5f }, { EnemyGait.Kind.Boar, 0.6667f }, { EnemyGait.Kind.Turtle, 0.4286f },
                { EnemyGait.Kind.King, 0.375f }, { EnemyGait.Kind.Fish, 0.6f }, { EnemyGait.Kind.Ice, 0.75f },
            };
            foreach (var kv in want) Assert.That(EnemyGait.Rate(kv.Key), Is.EqualTo(kv.Value).Within(1e-4f), kv.Key.ToString());
        }

        [Test]
        public void EveryEnemyButTheBat_Moves()
        {
            foreach (char c in Animated)
            {
                var poses = Cycle(c).ToList();
                float tilt = poses.Max(p => p.Tilt) - poses.Min(p => p.Tilt);
                float squash = poses.Max(p => p.ScaleY) - poses.Min(p => p.ScaleY);
                float bob = poses.Max(p => p.Bob) - poses.Min(p => p.Bob);
                Assert.That(tilt + squash * 100f + bob * 100f, Is.GreaterThan(3f), $"{c} moves");
            }
            var bat = EnemyGait.For('A', 0.37f);
            Assert.That(bat.Tilt, Is.Zero);
            Assert.That(bat.Bob, Is.Zero);
            Assert.That(bat.ScaleX, Is.EqualTo(1f));
            Assert.That(bat.ScaleY, Is.EqualTo(1f));
        }

        [Test]
        public void Poses_StayGentle()
        {
            foreach (char c in Animated)
                foreach (var p in Cycle(c))
                {
                    Assert.That(System.Math.Abs(p.Tilt), Is.LessThanOrEqualTo(12f), $"{c} tilt");
                    Assert.That(p.Bob, Is.InRange(0f, 0.1f), $"{c} bob");
                    Assert.That(p.ScaleX, Is.InRange(0.9f, 1.1f), $"{c} scale x");
                    Assert.That(p.ScaleY, Is.InRange(0.9f, 1.1f), $"{c} scale y");
                }
        }

        [Test]
        public void Gaits_Loop()
        {
            foreach (char c in Animated)
            {
                float period = 1f / EnemyGait.Rate(EnemyGait.KindOf(c));
                var a = EnemyGait.For(c, 0.3f);
                var b = EnemyGait.For(c, 0.3f + period * 3f);
                Assert.That(b.Tilt, Is.EqualTo(a.Tilt).Within(1e-2f), $"{c}");
                Assert.That(b.ScaleY, Is.EqualTo(a.ScaleY).Within(1e-3f), $"{c}");
                Assert.That(b.Bob, Is.EqualTo(a.Bob).Within(1e-3f), $"{c}");
            }
        }

        [Test]
        public void Kinds_LookDifferent()
        {
            // The families must not share one motion: slimes hop and stretch, the ice cube never leaves the ground,
            // the fish flops hardest, the turtle is the slowest.
            var slime = Cycle('B').ToList();
            Assert.That(slime.Max(p => p.ScaleY), Is.GreaterThan(1.05f));
            Assert.That(slime.Min(p => p.ScaleY), Is.LessThan(0.95f));
            Assert.That(Cycle('I').All(p => p.Bob == 0f), "the ice cube slides");
            float FishTilt(char c) => Cycle(c).Max(p => System.Math.Abs(p.Tilt));
            foreach (char c in "BMCQOTKI") Assert.That(FishTilt('F'), Is.GreaterThan(FishTilt(c)), $"fish flops more than {c}");
            // M48: video walkers' rates loop whole clips of different lengths, so rates no longer rank the gaits.
            Assert.That(EnemyGait.KindOf('p'), Is.EqualTo(EnemyGait.KindOf('P')), "split slimes move like their parent");
            Assert.That(EnemyGait.KindOf('m'), Is.EqualTo(EnemyGait.KindOf('M')), "summoned monkeys too");
        }

        [Test]
        public void WalkFrame_OneLoopPerGaitCycle()
        {
            foreach (int walk in new[] { 6, 8 }) // slimes, fish and ice walk in 6 frames, the legged ones in an 8-frame stride
            foreach (char c in Animated)
            {
                float period = 1f / EnemyGait.Rate(EnemyGait.KindOf(c));
                for (int k = 0; k < walk; k++)
                {
                    float mid = period * (k + 0.5f) / walk;
                    Assert.That(EnemyGait.WalkFrame(c, mid, walk), Is.EqualTo(k), $"{c} frame {k}");
                    Assert.That(EnemyGait.WalkFrame(c, mid + 2f * period, walk), Is.EqualTo(k), $"{c} loops");
                }
            }
            Assert.That(EnemyGait.WalkFrame('B', 0f, 6), Is.Zero);
            Assert.That(EnemyGait.WalkFrame('B', -1f, 6), Is.Zero, "a clock before the start stands on frame 0");
            float turtle = 1f / EnemyGait.Rate(EnemyGait.Kind.Turtle), chicken = 1f / EnemyGait.Rate(EnemyGait.Kind.Chicken);
            Assert.That(turtle / 6, Is.GreaterThan(chicken / 6), "the turtle steps slowest");
        }

        [Test]
        public void WalkFrame_FullStride_SpansTwoSteps()
        {
            // A left-right stride covers two gait steps: one step in, it is halfway through its loop.
            float step = 1f / EnemyGait.Rate(EnemyGait.Kind.Chicken);
            Assert.That(EnemyGait.WalkFrame('C', step * 0.99f, 8, 2), Is.EqualTo(3), "end of the first step");
            Assert.That(EnemyGait.WalkFrame('C', step * 1.01f, 8, 2), Is.EqualTo(4), "the other leg's step starts");
            Assert.That(EnemyGait.WalkFrame('C', step * 2.01f, 8, 2), Is.Zero, "two steps: the loop starts over");
        }
    }
}
