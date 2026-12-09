using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace DoggoToss.Tests.Presentation
{
    public class ProceduralArtTests
    {
        static readonly BalanceDef B = GdV1.Build();

        static int Hash(Sprite s) =>
            s.texture.GetPixels32().Aggregate(17, (h, c) => unchecked(h * 31 + c.r * 7 + c.g * 13 + c.b * 19 + c.a));

        [Test]
        public void Sizes()
        {
            Assert.That(ProceduralArt.Enemy('B').texture.width, Is.EqualTo(128));
            Assert.That(ProceduralArt.Item("frisbee").texture.width, Is.EqualTo(256));
            Assert.That(ProceduralArt.Doggo(0).texture.width, Is.EqualTo(192));
        }

        [Test]
        public void CornersAreTransparent()
        {
            foreach (var s in new[] { ProceduralArt.Enemy('K'), ProceduralArt.Item("treat-jar"), ProceduralArt.Doggo(2) })
                Assert.That(s.texture.GetPixel(0, 0).a, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void AllEnemiesDistinct()
        {
            var hashes = B.Enemies.Select(e => Hash(ProceduralArt.Enemy(e.Code))).ToList();
            Assert.That(hashes, Is.Unique);
        }

        [Test]
        public void AllItemsDistinct()
        {
            var hashes = B.Items.Select(i => Hash(ProceduralArt.Item(i.Id))).ToList();
            Assert.That(hashes, Is.Unique);
        }

        [Test]
        public void SpritesHaveVisiblePixels()
        {
            foreach (var e in B.Enemies)
                Assert.That(ProceduralArt.Enemy(e.Code).texture.GetPixels32().Count(c => c.a > 200), Is.GreaterThan(2000), e.Id);
        }

        [Test]
        public void Cached_SameInstance() =>
            Assert.That(ProceduralArt.Item("tennis-ball"), Is.SameAs(ProceduralArt.Item("tennis-ball")));

        [Test]
        public void UnknownIds_Fallback()
        {
            Assert.That(ProceduralArt.Enemy('?'), Is.Not.Null);
            Assert.That(ProceduralArt.Item("no-such-item"), Is.Not.Null);
        }

        [Test]
        public void DoggoFramesDiffer() =>
            Assert.That(new[] { 0, 1, 2 }.Select(f => Hash(ProceduralArt.Doggo(f))), Is.Unique);
    
        /// <summary>Runs once (JIT, first use) then asserts the next call allocates nothing.</summary>
        static void NoAlloc(NUnit.Framework.TestDelegate d)
        {
            d();
            Assert.That(d, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void CachedLookups_DoNotAllocate()
        {
            // Called on every spawn/throw mid-battle (prompt §11: 0 B GC per frame). '?' keeps the procedural fallback covered (M13: A has kit art).
            ProceduralArt.Item("kibble-bag"); ProceduralArt.Enemy('A'); ProceduralArt.Silhouette('A'); ProceduralArt.Doggo(1);
            GameArt.Item("kibble-bag", 2); GameArt.Enemy('?'); GameArt.EnemyFlash('?'); GameArt.Item("frisbee", 3);
            NoAlloc(() => { ProceduralArt.Item("kibble-bag"); });
            NoAlloc(() => { ProceduralArt.Enemy('A'); });
            NoAlloc(() => { ProceduralArt.Silhouette('A'); });
            NoAlloc(() => { ProceduralArt.Doggo(1); });
            NoAlloc(() => { var _ = ProceduralArt.Particle; var __ = ProceduralArt.Shadow; });
            NoAlloc(() => { GameArt.Item("kibble-bag", 2); });
            NoAlloc(() => { GameArt.Enemy('?'); });
            NoAlloc(() => { GameArt.EnemyFlash('?'); });
            NoAlloc(() => { GameArt.Item("frisbee", 3); });
        }
    }
}
