using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>M49 (user): per-animation speed multipliers from the editor tool's asset.</summary>
    public class AnimationSpeedsTests
    {
        [TearDown]
        public void Reset() => AnimationSpeeds.Reload();

        [Test]
        public void ShippedAsset_ListsEveryAnimation_AtOne()
        {
            var asset = Resources.Load<AnimationSpeeds>(AnimationSpeeds.ResourcePath);
            Assert.That(asset, Is.Not.Null, "Resources/Tuning/AnimationSpeeds.asset");
            foreach (var (key, _) in AnimationSpeeds.Known) Assert.That(asset.Get(key), Is.EqualTo(1f), key);
            Assert.That(AnimationSpeeds.Walk('M'), Is.EqualTo(1f));
        }

        [Test]
        public void Multiplier_SpeedsTheWalkUp_AndSummonsFollowTheirParent()
        {
            var a = ScriptableObject.CreateInstance<AnimationSpeeds>();
            a.Set("walk:M", 2f);
            a.Set("bat:fly", 0.5f);
            AnimationSpeeds.Apply(a);
            Assert.That(AnimationSpeeds.Walk('M'), Is.EqualTo(2f));
            Assert.That(AnimationSpeeds.Walk('m'), Is.EqualTo(2f), "summoned monkeys walk like monkeys");
            Assert.That(AnimationSpeeds.Walk('C'), Is.EqualTo(1f), "the others are untouched");
            Assert.That(AnimationSpeeds.BatFly, Is.EqualTo(0.5f));
            // Twice the speed: the frame a quarter loop in now shows half a loop in.
            float quarter = 0.26f / EnemyGait.Rate(EnemyGait.Kind.Monkey); // just past a quarter loop
            Assert.That(EnemyGait.WalkFrame('M', quarter, 16), Is.EqualTo(8));
            a.Set("walk:M", 99f);
            Assert.That(a.Get("walk:M"), Is.EqualTo(AnimationSpeeds.Max), "clamped");
            Object.DestroyImmediate(a);
        }
    }
}
