using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>M35 (step 5): the pure curves behind press, reward reveal and haptics.</summary>
    public class FeelCurveTests
    {
        [Test]
        public void Press_DipsFast_SpringsBackPastOne_EndsAtOne()
        {
            Assert.That(PressFeel.ScaleAt(true, 0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(PressFeel.ScaleAt(true, PressFeel.DownTime), Is.EqualTo(PressFeel.Pressed).Within(1e-4f));
            Assert.That(PressFeel.ScaleAt(true, 5f), Is.EqualTo(PressFeel.Pressed).Within(1e-4f), "held: stays down");
            Assert.That(PressFeel.ScaleAt(false, 0f), Is.EqualTo(PressFeel.Pressed).Within(1e-4f));
            float peak = 0f;
            for (float t = 0f; t <= PressFeel.UpTime; t += 0.005f) peak = UnityEngine.Mathf.Max(peak, PressFeel.ScaleAt(false, t));
            Assert.That(peak, Is.GreaterThan(1.005f), "a little overshoot: it springs");
            Assert.That(PressFeel.ScaleAt(false, PressFeel.UpTime), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(PressFeel.Pressed, Is.InRange(0.88f, 0.95f));
        }

        [Test]
        public void Stars_PopInTurn_OneAfterAnother()
        {
            for (int i = 0; i < 3; i++)
            {
                float start = RewardReveal.StarStart(i);
                Assert.That(RewardReveal.StarScale(i, start - 0.01f), Is.EqualTo(0f), $"star {i} waits");
                Assert.That(RewardReveal.StarScale(i, start + RewardReveal.StarPop), Is.EqualTo(1f).Within(1e-4f), $"star {i} lands");
                if (i > 0) Assert.That(start, Is.GreaterThan(RewardReveal.StarStart(i - 1) + 0.2f), "a beat between stars");
            }
            float peak = 0f;
            for (float t = 0f; t < 2f; t += 0.01f) peak = UnityEngine.Mathf.Max(peak, RewardReveal.StarScale(0, t));
            Assert.That(peak, Is.GreaterThan(1.05f), "it pops past its size");
        }

        [Test]
        public void Rewards_CountUpFromZero_ToTheExactValue()
        {
            Assert.That(RewardReveal.CountUp(12, 0f), Is.EqualTo(0));
            int mid = RewardReveal.CountUp(12, (RewardReveal.CountFrom + RewardReveal.CountTo) / 2f);
            Assert.That(mid, Is.InRange(1, 11));
            Assert.That(RewardReveal.CountUp(12, RewardReveal.CountTo), Is.EqualTo(12));
            Assert.That(RewardReveal.CountUp(12, 9f), Is.EqualTo(12));
            Assert.That(RewardReveal.CountUp(0, 0.5f), Is.EqualTo(0));
            int last = 0;
            for (float t = 0f; t < 2f; t += 0.02f) { int v = RewardReveal.CountUp(57, t); Assert.That(v, Is.GreaterThanOrEqualTo(last)); last = v; }
            Assert.That(RewardReveal.Done(RewardReveal.Duration(3), 3), Is.True);
            Assert.That(RewardReveal.Done(RewardReveal.StarStart(2), 3), Is.False);
            Assert.That(RewardReveal.Duration(0), Is.LessThan(RewardReveal.Duration(3)));
        }

        [Test]
        public void Haptics_OffWhenDisabled_LightIsThrottled()
        {
            Haptics.Reset();
            Haptics.Enabled = false;
            Assert.That(Haptics.Pulse(HapticKind.Heavy, 0f), Is.False);
            Assert.That(Haptics.Count, Is.EqualTo(0));
            Haptics.Enabled = true;
            Assert.That(Haptics.Pulse(HapticKind.Light, 1f), Is.True);
            Assert.That(Haptics.Pulse(HapticKind.Light, 1.05f), Is.False, "crits in a row do not buzz non-stop");
            Assert.That(Haptics.Pulse(HapticKind.Medium, 1.02f), Is.True, "a stronger buzz is never swallowed by a weaker one");
            Assert.That(Haptics.Pulse(HapticKind.Medium, 1.04f), Is.False, "nothing as strong closer than the minimum gap");
            Assert.That(Haptics.Pulse(HapticKind.Heavy, 1.05f), Is.True, "the wave's last kill right after a crit still lands");
            Assert.That(Haptics.Pulse(HapticKind.Light, 1.3f), Is.True);
            Assert.That(Haptics.Count, Is.EqualTo(4));
            Assert.That(Haptics.Last, Is.EqualTo(HapticKind.Light));
            Haptics.Reset();
        }
        // ---------- M55: the effects the user picked on the effects page ----------

        [Test]
        public void Stars_SlamDownFromBig_FadeIn_SettleAtOne()
        {
            float start = RewardReveal.StarStart(0);
            Assert.That(RewardReveal.StarScale(0, start), Is.EqualTo(RewardReveal.SlamFrom).Within(1e-4f), "starts big");
            Assert.That(RewardReveal.StarAlpha(0, start), Is.EqualTo(0f).Within(1e-4f), "and see-through");
            Assert.That(RewardReveal.StarAlpha(0, start + RewardReveal.StarDrop), Is.EqualTo(1f));
            Assert.That(RewardReveal.StarScale(0, RewardReveal.StarLands(0)), Is.EqualTo(1f).Within(0.01f), "hits its slot at size");
            float lo = 9f, hi = 0f;
            for (float t = RewardReveal.StarLands(0); t < start + RewardReveal.StarPop; t += 0.005f)
            { float k = RewardReveal.StarScale(0, t); lo = UnityEngine.Mathf.Min(lo, k); hi = UnityEngine.Mathf.Max(hi, k); }
            Assert.That(lo, Is.LessThan(0.97f), "squashes on landing");
            Assert.That(hi, Is.LessThan(1.2f), "never balloons again");
            Assert.That(RewardReveal.StarLands(1), Is.GreaterThan(RewardReveal.StarLands(0) + 0.2f), "one after another");
        }

        [Test]
        public void Totals_PunchAndFlashGold_WhenTheyArrive_ThenRest()
        {
            Assert.That(RewardReveal.CountScale(RewardReveal.CountTo - 0.01f), Is.EqualTo(1f));
            float peak = 0f;
            for (float t = RewardReveal.CountTo; t < RewardReveal.CountTo + RewardReveal.Punch; t += 0.005f)
                peak = UnityEngine.Mathf.Max(peak, RewardReveal.CountScale(t));
            Assert.That(peak, Is.InRange(1.2f, 1.5f), "a big punch");
            Assert.That(RewardReveal.CountGold(RewardReveal.CountTo + 0.001f), Is.GreaterThan(0.95f));
            Assert.That(RewardReveal.CountGold(RewardReveal.Duration(0)), Is.EqualTo(0f).Within(1e-4f), "back to ink by the end");
            Assert.That(RewardReveal.CountScale(RewardReveal.Duration(3)), Is.EqualTo(1f));
        }

        [Test]
        public void Coins_BurstOut_Hang_ThenAreSuckedIntoTheWallet_InTurn()
        {
            var from = new UnityEngine.Vector2(500f, 900f);
            var to = new UnityEngine.Vector2(700f, 60f);
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                Assert.That((CoinFly.PathAt(i, n, 0f, from, to, out _, out _) - from).magnitude, Is.LessThan(1f), "all start together");
                var spot = CoinFly.PathAt(i, n, CoinFly.Burst, from, to, out _, out _);
                Assert.That((spot - from).magnitude, Is.InRange(100f, 270f), $"coin {i} bursts onto a ring");
                var landed = CoinFly.PathAt(i, n, CoinFly.LandAt(i) - 1e-4f, from, to, out float size, out _);
                Assert.That((landed - to).magnitude, Is.LessThan(2f), $"coin {i} ends in the wallet");
                Assert.That(size, Is.LessThan(46f), "shrinking as it goes in");
                if (i > 0) Assert.That(CoinFly.LandAt(i), Is.GreaterThan(CoinFly.LandAt(i - 1)), "one after another");
            }
            Assert.That(CoinFly.LandAt(CoinFly.MaxCoins - 1), Is.LessThan(1.3f), "about as long as the old arc");
        }

        [Test]
        public void Banner_SlamsDown_JoltsSideways_LiftsOffAtTheEnd()
        {
            BannerView.Pose(0f, 1.3f, 100f, out float s0, out _, out _, out float a0);
            Assert.That(s0, Is.EqualTo(BannerView.SlamFrom).Within(1e-4f));
            Assert.That(a0, Is.EqualTo(0f));
            BannerView.Pose(BannerView.Slam, 1.3f, 100f, out float s1, out _, out float lift1, out float a1);
            Assert.That(s1, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(a1, Is.EqualTo(1f));
            Assert.That(lift1, Is.EqualTo(0f));
            float jolt = 0f;
            for (float t = BannerView.Slam; t < BannerView.Slam + BannerView.Jolt; t += 0.005f)
            { BannerView.Pose(t, 1.3f, 100f, out _, out float j, out _, out _); jolt = UnityEngine.Mathf.Max(jolt, UnityEngine.Mathf.Abs(j)); }
            Assert.That(jolt, Is.InRange(3f, BannerView.JoltPx), "a small sideways jolt");
            BannerView.Pose(1.3f - 0.001f, 1.3f, 100f, out _, out _, out float lift, out float a);
            Assert.That(lift, Is.GreaterThan(100f), "it lifts off");
            Assert.That(a, Is.LessThan(0.05f), "and fades");
        }

        [Test]
        public void Press_FlashesWhite_WhileHeld_FadesOnRelease()
        {
            Assert.That(PressFeel.FlashAt(true, 0f, 0f), Is.EqualTo(0f));
            Assert.That(PressFeel.FlashAt(true, PressFeel.DownTime, 0f), Is.EqualTo(PressFeel.FlashPeak).Within(1e-4f));
            Assert.That(PressFeel.FlashAt(false, 0f, PressFeel.FlashPeak), Is.EqualTo(PressFeel.FlashPeak).Within(1e-4f));
            Assert.That(PressFeel.FlashAt(false, PressFeel.FlashFade, PressFeel.FlashPeak), Is.EqualTo(0f));
            Assert.That(PressFeel.FlashPeak, Is.InRange(0.3f, 0.7f), "a flash, not a white-out");
        }

        [Test]
        public void BattleButton_Breathes_ByAFewPercent()
        {
            float lo = 9f, hi = 0f;
            for (float t = 0f; t < RunScreen.BreathPeriod; t += 0.01f)
            { float k = RunScreen.BreathAt(t); lo = UnityEngine.Mathf.Min(lo, k); hi = UnityEngine.Mathf.Max(hi, k); }
            Assert.That(hi, Is.InRange(1.03f, 1.05f));
            Assert.That(lo, Is.InRange(0.95f, 0.97f));
        }

        [Test]
        public void NewTag_WobblesOnABeat_ThenRests()
        {
            float tilt = 0f, grow = 0f;
            for (float t = 0f; t < WavePreviewPanel.TagWobble; t += 0.005f)
            { tilt = UnityEngine.Mathf.Max(tilt, UnityEngine.Mathf.Abs(WavePreviewPanel.TagPose(t, out float s))); grow = UnityEngine.Mathf.Max(grow, s); }
            Assert.That(tilt, Is.InRange(6f, 15f), "swings");
            Assert.That(grow, Is.InRange(1.1f, 1.16f), "and swells");
            Assert.That(WavePreviewPanel.TagPose(WavePreviewPanel.TagWobble + 0.1f, out float rest), Is.EqualTo(0f));
            Assert.That(rest, Is.EqualTo(1f));
        }

        [Test]
        public void MapLock_Shakes_ThenDropsAndFades()
        {
            float swing = 0f;
            for (float t = 0f; t < LevelMapPanel.UnlockShake; t += 0.005f)
                swing = UnityEngine.Mathf.Max(swing, UnityEngine.Mathf.Abs(LevelMapPanel.LockPose(t, out float d, out float a)));
            Assert.That(swing, Is.InRange(10f, 12f), "shakes");
            LevelMapPanel.LockPose(LevelMapPanel.UnlockShake + LevelMapPanel.UnlockFall, out float drop, out float alpha);
            Assert.That(drop, Is.GreaterThan(0.4f), "falls off the node");
            Assert.That(alpha, Is.EqualTo(0f));
        }

        [Test]
        public void MergeLabel_SpringsOutOfTheToy()
        {
            Assert.That(PrepareScreen.LevelUpScale(0f), Is.EqualTo(0f).Within(1e-4f));
            float peak = 0f;
            for (float t = 0f; t < 0.3f; t += 0.005f) peak = UnityEngine.Mathf.Max(peak, PrepareScreen.LevelUpScale(t));
            Assert.That(peak, Is.GreaterThan(1.15f), "overshoots");
            Assert.That(PrepareScreen.LevelUpScale(0.5f), Is.EqualTo(1f));
        }
        // ---------- M56: the user's second round of picks ----------

        [Test]
        public void Confetti_TwoCannons_FillTheScreenEvenly()
        {
            const float w = 1080f, h = 1700f;
            int left = 0, right = 0, overMiddle = 0;
            var bins = new int[5];
            for (int i = 0; i < Confetti.Count; i++)
            {
                Confetti.Launch(i, w, h, out var pos, out var vel, out float delay);
                Assert.That(pos.y, Is.GreaterThan(h - 1f), "fired from the bottom");
                bool fromLeft = pos.x < w / 2f;
                if (fromLeft) left++; else right++;
                Assert.That(fromLeft ? vel.x > 0f : vel.x < 0f, Is.True, "aimed inward");
                Assert.That(delay, Is.InRange(0f, 0.4f), "a few quick volleys");
                float top = pos.y, xAtTop = pos.x, age = 0f;
                for (int s = 0; s < 400; s++)
                {
                    Confetti.Advance(ref pos, ref vel, age, i, 1f / 120f);
                    age += 1f / 120f;
                    if (pos.y < top) { top = pos.y; xAtTop = pos.x; }
                }
                Assert.That(top / h, Is.InRange(0.1f, 0.6f), $"bit {i} peaks in the upper half");
                if (xAtTop > w * 0.3f && xAtTop < w * 0.7f) overMiddle++;
                bins[UnityEngine.Mathf.Clamp((int)(xAtTop / w * 5f), 0, 4)]++;
            }
            Assert.That(left, Is.EqualTo(right), "both cannons");
            Assert.That(Confetti.Count, Is.GreaterThan(100), "a bit more than before");
            Assert.That(overMiddle, Is.GreaterThan(Confetti.Count * 0.3f), "the middle is well covered");
            // M56b (user: "spread them out evenly"): every fifth of the width gets its share, none hogs it.
            foreach (int n in bins) Assert.That(n, Is.InRange(Confetti.Count / 5 * 0.5f, Confetti.Count / 5 * 1.6f), "evenly across the width");
        }

        [Test]
        public void PopOut_ShrinksAndFades_InAFifthOfASecond()
        {
            Assert.That(PopOut.Pose(0f, out float a0), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(a0, Is.EqualTo(1f));
            float k = PopOut.Pose(PopOut.Time, out float a1);
            Assert.That(k, Is.EqualTo(PopOut.To).Within(1e-3f));
            Assert.That(a1, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(PopOut.Time, Is.EqualTo(0.2f));
        }
    }
}
