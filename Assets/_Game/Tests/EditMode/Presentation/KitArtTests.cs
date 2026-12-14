using System.Linq;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DoggoToss.Tests.Presentation
{
    public class KitArtTests
    {
        static readonly string[] KitItems =
        {
            "tennis-ball", "bone-boomerang", "frisbee", "fish-toy", "banana-peel", "water-balloon", "bone-biscuit",
            "rubber-chicken", "kibble-bag", "mud-ball", "rope-knot", "treat-jar", // M13 Google Flow art
        };

        [Test]
        public void Items_AllFourRanksExistAndDiffer()
        {
            foreach (var id in KitItems)
            {
                var ranks = Enumerable.Range(1, 4).Select(l => KitArt.Item(id, l)).ToArray();
                Assert.That(ranks, Has.All.Not.Null, id);
                Assert.That(ranks.Distinct().Count(), Is.EqualTo(4), $"{id}: each rank has its own art");
            }
        }

        [Test]
        public void Item_LevelClampsAndUnknownIsNull()
        {
            Assert.That(KitArt.Item("frisbee", 9), Is.SameAs(KitArt.Item("frisbee", 4)));
            Assert.That(KitArt.Item("frisbee", 0), Is.SameAs(KitArt.Item("frisbee", 1)));
            Assert.That(KitArt.Item("nope", 1), Is.Null, "no kit art: caller falls back");
            Assert.That(KitArt.HasItem("tennis-ball"), Is.True);
            Assert.That(KitArt.HasItem("treat-jar"), Is.True);
            Assert.That(KitArt.HasItem("nope"), Is.False);
        }

        [Test]
        public void Enemies_KitCodesHaveArtAndSilhouette()
        {
            foreach (var code in "BRMmCTKAQOFIPp")
            {
                Assert.That(KitArt.Enemy(code), Is.Not.Null, code.ToString());
                Assert.That(KitArt.EnemyFlash(code), Is.Not.Null, code.ToString());
            }
            Assert.That(KitArt.Enemy('m'), Is.SameAs(KitArt.Enemy('M')), "summoned monkeys look like monkeys");
            Assert.That(KitArt.Enemy('p'), Is.SameAs(KitArt.Enemy('P')), "split slimes look like their parent (drawn smaller)");
            Assert.That(KitArt.Enemy('?'), Is.Null);
        }

        [Test]
        public void Enemies_WalkFrames()
        {
            // M46/M48: every enemy but the bat has a walk (6 frames for slimes; a Flow-video loop for the rest), no attack,
            // each with its white flash, all one box.
            foreach (var code in "BRMmCTKQOFIPp")
            {
                Assert.That(KitArt.HasEnemyFrames(code), Is.True, code.ToString());
                Assert.That(KitArt.TryFrameBox(code, out var box), Is.True, code.ToString());
                Assert.That(box.CenterX, Is.InRange(0.3f, 0.7f), $"{code} body centre");
                Assert.That(box.Ground, Is.InRange(0.9f, 1f), $"{code} ground near the bottom");
                Assert.That(box.BodyW, Is.InRange(0.3f, 1f), $"{code} body width");
                Assert.That(box.BodyH, Is.InRange(0.3f, 1f), $"{code} body height");
                int walk = KitArt.WalkFrameCount(code);
                bool stride = false; // M48: every legged walker now loops a video clip
                // M48: one loop cut from a Flow video (approved on the review page)
                int video = "Cc".IndexOf(code) >= 0 ? 13 : "Mm".IndexOf(code) >= 0 ? 16 : code == 'Q' ? 12 : code == 'O' ? 9 : code == 'T' ? 14
                    : code == 'K' ? 16 : code == 'F' ? 10 : code == 'I' ? 8 : 0;
                Assert.That(walk, Is.EqualTo(video > 0 ? video : stride ? 8 : 6), $"{code} walk frames");
                Assert.That(KitArt.WalkSteps(code), Is.EqualTo(stride ? 2 : 1), $"{code} steps per loop");
                Assert.That(KitArt.EnemyFrameCount(code), Is.EqualTo(walk), "M48: walk frames only, no attack");
                for (int i = 0; i < KitArt.EnemyFrameCount(code); i++)
                {
                    var f = KitArt.EnemyFrame(code, i);
                    Assert.That(f, Is.Not.Null, $"{code} frame {i}");
                    Assert.That(KitArt.EnemyFrameFlash(code, i), Is.Not.Null, $"{code} flash {i}");
                    Assert.That(f.rect.width, Is.EqualTo(box.W), $"{code} frame {i} shares the box");
                    Assert.That(f.rect.height, Is.EqualTo(box.H), $"{code} frame {i} shares the box");
                }
            }
            Assert.That(KitArt.EnemyFrame('m', 3), Is.SameAs(KitArt.EnemyFrame('M', 3)), "summoned monkeys walk like monkeys");
            Assert.That(KitArt.EnemyFrame('p', 5), Is.SameAs(KitArt.EnemyFrame('P', 5)));
            Assert.That(KitArt.HasEnemyFrames('A'), Is.False, "the bat keeps its own frames");
            Assert.That(KitArt.HasEnemyFrames('?'), Is.False);
            Assert.That(KitArt.EnemyFrame('?', 0), Is.Null);
        }

        [Test]
        public void Doggo_FramesLoaded()
        {
            for (int i = 0; i < KitArt.IdleFrameCount; i++) Assert.That(KitArt.DoggoIdle(i), Is.Not.Null, $"idle {i}");
            for (int i = 0; i < KitArt.ThrowFrameCount; i++) Assert.That(KitArt.DoggoThrow(i), Is.Not.Null, $"throw {i}");
            Assert.That(KitArt.IdleFrameCount, Is.EqualTo(52));
            Assert.That(KitArt.ThrowFrameCount, Is.EqualTo(46));
            Assert.That(KitArt.DoggoIdle(27), Is.SameAs(KitArt.DoggoIdle(25)), "idle plays back down: 26 then 25");
        }

        [Test]
        public void IdleFrame_PingPongsAt24Fps()
        {
            Assert.That(KitArt.IdleFrame(0f), Is.EqualTo(0));
            Assert.That(KitArt.IdleFrame(26f / 24f + 0.001f), Is.EqualTo(26));
            Assert.That(KitArt.IdleFrame(51f / 24f + 0.001f), Is.EqualTo(51));
            Assert.That(KitArt.IdleFrame(52f / 24f + 0.001f), Is.EqualTo(0), "loops");
        }

        [Test]
        public void ThrowFrame_MapsReleaseToFrame30()
        {
            const float release = 0.625f, motion = 0.9583f;
            Assert.That(KitArt.ThrowFrame(0f, release, motion), Is.EqualTo(0));
            Assert.That(KitArt.ThrowFrame(release - 0.001f, release, motion), Is.EqualTo(29));
            Assert.That(KitArt.ThrowFrame(release, release, motion), Is.EqualTo(KitArt.ThrowReleaseFrame));
            Assert.That(KitArt.ThrowFrame(motion, release, motion), Is.EqualTo(45));
            Assert.That(KitArt.ThrowFrame(5f, release, motion), Is.EqualTo(45));
            Assert.That(KitArt.ThrowReleaseFrame, Is.EqualTo(30));
        }

        [Test]
        public void Gui_SlicedSpritesHaveBorders()
        {
            foreach (KitGui g in System.Enum.GetValues(typeof(KitGui)))
            {
                var s = KitArt.Gui(g);
                Assert.That(s, Is.Not.Null, g.ToString());
                if (KitArt.IsSliced(g)) Assert.That(s.border.x + s.border.z, Is.GreaterThan(0f), $"{g} is 9-sliced");
            }
        }

        [Test]
        public void Ground_Tiles()
        {
            var g = KitArt.Ground;
            Assert.That(g, Is.Not.Null);
            Assert.That(g.texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
        }
    
        [Test]
        public void GameArt_FallsBackForMissingArt()
        {
            Assert.That(GameArt.Item("frisbee", 3), Is.SameAs(KitArt.Item("frisbee", 3)));
            Assert.That(GameArt.Item("kibble-bag", 2), Is.SameAs(KitArt.Item("kibble-bag", 2)));
            Assert.That(GameArt.Enemy('A'), Is.SameAs(KitArt.Enemy('A')));
            Assert.That(GameArt.Enemy('?'), Is.SameAs(ProceduralArt.Enemy('?')));
            Assert.That(GameArt.EnemyFlash('?'), Is.SameAs(ProceduralArt.Silhouette('?')));
        }

        [Test]
        public void KitItems_CroppedToTheirFootprintShape()
        {
            // Fish is 2x1: once cropped to its drawn bounds the sprite is about twice as wide as tall.
            var fish = KitArt.Item("fish-toy", 1);
            Assert.That(fish.rect.width / fish.rect.height, Is.GreaterThan(1.6f));
            var rope = KitArt.Item("rope-knot", 1);
            Assert.That(rope.rect.width / rope.rect.height, Is.GreaterThan(1.6f), "rope is 2x1");
            var chicken = KitArt.Item("rubber-chicken", 1);
            Assert.That(chicken.rect.height / chicken.rect.width, Is.GreaterThan(1.6f), "chicken is 1x2");
        }
    }
}
