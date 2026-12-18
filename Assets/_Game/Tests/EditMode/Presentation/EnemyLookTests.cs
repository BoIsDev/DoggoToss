using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DoggoToss.Tests.Presentation
{
    public class EnemyLookTests
    {
        static readonly BalanceDef B = GdV1.Build();

        [Test]
        public void EnemyLook_ColorsDistinct()
        {
            var colors = B.Enemies.Select(e => (Color32)EnemyLook.ColorFor(e.Code)).Select(c => (c.r, c.g, c.b)).ToList();
            Assert.That(colors.Count, Is.EqualTo(14));
            Assert.That(colors, Is.Unique);
        }

        [Test]
        public void EnemyLook_BossBiggest_ChildSmallest()
        {
            var sizes = B.Enemies.ToDictionary(e => e.Code, EnemyLook.SizeFactor);
            Assert.That(sizes['K'], Is.EqualTo(sizes.Values.Max()));
            Assert.That(sizes['p'], Is.EqualTo(sizes.Values.Min()));
            Assert.That(sizes['T'], Is.GreaterThan(sizes['B']));
        }

        [Test]
        public void StatusColours_ComeFromTheEffectColoursTool()
        {
            // M51 (user): the glow colours are tuned in DoggoToss ▸ Effect Colours.
            var a = ScriptableObject.CreateInstance<EffectColors>();
            a.slow = Color.magenta;
            try
            {
                EffectColors.Apply(a);
                Assert.That(EnemyLook.SlowRim, Is.EqualTo(Color.magenta));
                Assert.That(EnemyLook.StatusColor(EnemyLook.Status.Slow), Is.EqualTo(Color.magenta));
            }
            finally
            {
                EffectColors.Reload();
                Object.DestroyImmediate(a);
            }
        }

        [Test]
        public void StatusRim_Priority_ControlWeakenDotSlow()
        {
            var e = new EnemyState { SlowUntil = 5, SlowMul = 0.5f, DotDamage = 2, WeakenUntil = 5, WeakenAmount = .25f, ControlUntil = 5 };
            Assert.That(EnemyLook.StatusRim(in e, 1f), Is.EqualTo(EnemyLook.ControlRim));
            e.ControlUntil = 0;
            Assert.That(EnemyLook.StatusRim(in e, 1f), Is.EqualTo(EnemyLook.WeakenRim));
            e.WeakenUntil = 0;
            Assert.That(EnemyLook.StatusRim(in e, 1f), Is.EqualTo(EnemyLook.DotRim));
            e.DotDamage = 0;
            Assert.That(EnemyLook.StatusRim(in e, 1f), Is.EqualTo(EnemyLook.SlowRim));
            e.SlowUntil = 0;
            Assert.That(EnemyLook.StatusRim(in e, 1f), Is.Null);
        }
    
        [Test]
        public void Facing_EveryEnemyLooksAtDoggo()
        {
            // Doggo stands on the left: after mirroring every enemy must face left or straight at the camera.
            foreach (var e in B.Enemies)
            {
                int native = EnemyLook.NativeFacing(e.Code);
                int shown = native * (EnemyLook.Mirror(e.Code) ? -1 : 1);
                Assert.That(shown, Is.LessThanOrEqualTo(0), $"{e.Code} {e.Name} faces away from Doggo");
            }
            Assert.That(EnemyLook.NativeFacing('C'), Is.EqualTo(1), "kit chicken is drawn facing right");
            Assert.That(EnemyLook.NativeFacing('F'), Is.EqualTo(1), "Flow fish is drawn facing right");
            Assert.That(EnemyLook.Mirror('F'), Is.True);
            // User playtest 10/12: the Flow bat and ice cube look right (eyes) — they must be flipped to face Doggo.
            Assert.That(EnemyLook.NativeFacing('A'), Is.EqualTo(1));
            Assert.That(EnemyLook.Mirror('A'), Is.True);
            Assert.That(EnemyLook.NativeFacing('I'), Is.EqualTo(1));
            Assert.That(EnemyLook.Mirror('I'), Is.True);
            Assert.That(EnemyLook.Mirror('C'), Is.True);
        }

        [Test]
        public void StatusBadge_FollowsTheRimOrder()
        {
            var e = new EnemyState { SlowUntil = 5, SlowMul = 0.5f, DotDamage = 2, WeakenUntil = 5, WeakenAmount = .25f, ControlUntil = 5 };
            Assert.That(EnemyLook.StatusOf(in e, 1f), Is.EqualTo(EnemyLook.Status.Control));
            e.ControlUntil = 0;
            Assert.That(EnemyLook.StatusOf(in e, 1f), Is.EqualTo(EnemyLook.Status.Weaken));
            e.WeakenUntil = 0;
            Assert.That(EnemyLook.StatusOf(in e, 1f), Is.EqualTo(EnemyLook.Status.Dot));
            e.DotDamage = 0;
            Assert.That(EnemyLook.StatusOf(in e, 1f), Is.EqualTo(EnemyLook.Status.Slow));
            Assert.That(EnemyLook.StatusOf(in e, 6f), Is.EqualTo(EnemyLook.Status.None));
        }

        [Test]
        public void StatusBadge_EachStatusHasItsOwnIcon()
        {
            Assert.That(ProceduralArt.StatusIcon(EnemyLook.Status.None), Is.Null);
            var icons = new[] { EnemyLook.Status.Control, EnemyLook.Status.Weaken, EnemyLook.Status.Dot, EnemyLook.Status.Slow }
                .Select(ProceduralArt.StatusIcon).ToArray();
            Assert.That(icons, Has.None.Null);
            Assert.That(icons, Is.Unique);
        }
    }
}
