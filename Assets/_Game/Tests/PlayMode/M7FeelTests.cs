using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M7 group A game feel: bag kick, impact stars, enemy squash, death pop, lane warning, low HP, coin flight.</summary>
    public class M7FeelTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        RunFlow Flow => _boot.Flow;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Juice.ReduceMotion = false;
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown()
        {
            Juice.ReduceMotion = false;
            SettingsTests.ClearPrefs();
        }

        ItemInstance BagOnly(string id)
        {
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var uid in Flow.Run.Stash.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            var item = _screen.Service.AddToStash(Flow.Balance.Item(id));
            Assert.That(_screen.Service.Drop(item.Uid, DropTarget.Bag(new Cell(0, 0))).Ok, Is.True, id);
            return item;
        }

        IEnumerator StartPaused()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f); // the dock slide is over
            _run.Paused = true;
        }

        /// <summary>Steps until an event of this type; its enemy id goes to <see cref="_lastEnemy"/>.</summary>
        bool StepUntil(CombatEventType type, int maxTicks = 3000)
        {
            for (int i = 0; i < maxTicks && Flow.Phase == RunPhase.Battle; i++)
            {
                _run.StepTicks(1);
                for (int k = 0; k < Flow.Battle.EventCount; k++)
                    if (Flow.Battle.Event(k).Type == type) { _lastEnemy = Flow.Battle.Event(k).EnemyId; return true; }
            }
            return false;
        }
        int _lastEnemy = -1;

        [UnityTest]
        public IEnumerator Throw_KicksTheBagPieceThatThrew()
        {
            var tennis = BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(StepUntil(CombatEventType.Throw), Is.True);
            var view = _screen.ViewOf(tennis.Uid);
            Assert.That(view.Kicking, Is.True, "the piece answers its own throw");
            Assert.That(view.Rect.localScale.x, Is.GreaterThan(1.05f));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(view.Kicking, Is.False);
            Assert.That(view.Rect.localScale.x, Is.EqualTo(1f).Within(1e-4f), "back to its exact size");
        }

        [UnityTest]
        public IEnumerator Hit_PopsAStar_AndSquashesTheEnemy()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            Assert.That(_run.Battle.Impacts.ActiveCount, Is.GreaterThan(0), "impact star at the hit");
            var v = _run.Battle.ViewOfEnemy(_lastEnemy); // the enemy this hit landed on
            Assert.That(v.HitSquash.x, Is.GreaterThan(1.05f), "squashed wide");
            Assert.That(v.BodyOffsetX, Is.GreaterThan(1f), "knocked back from Doggo");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(v.HitSquash.x, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(v.BodyOffsetX, Is.EqualTo(0f).Within(1e-3f));
        }

        [UnityTest]
        public IEnumerator Word_DoesNotCoverALiveNumber()
        {
            yield return StartPaused();
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            pool.Clear();
            pool.ShowHit(3, 136, true, new Vector2(500f, 500f));
            pool.Spawn(WeaponFx.Squeak, new Vector2(500f, 500f), Color.yellow, 34);
            var live = Enumerable.Range(0, 32).Where(pool.IsLive).Select(pool.Box).ToList();
            Assert.That(live.Count, Is.EqualTo(2));
            Assert.That(live[0].Overlaps(live[1]), Is.False, $"{live[0]} vs {live[1]}: SQUEAK! sat on CRIT 136 in a crowd");
        }

        [UnityTest]
        public IEnumerator Bat_ShadowStaysOnTheGround()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Juice.ReduceMotion = true; // no bob: only the flight height moves the shadow
            int slot = Flow.Battle.DebugPlaceEnemy('A', 0.3f, 1);
            int bird = Flow.Battle.Enemy(slot).Id;
            int dog = Flow.Battle.Enemy(Flow.Battle.DebugPlaceEnemy('Q', 0.3f, 2)).Id; // M51: a walker that never leaves the ground
            _run.Battle.Sync(Flow.Battle);
            Assert.That(_run.Battle.ViewOfEnemy(bird).ShadowDrop, Is.GreaterThan(10f), "the bat flies above its shadow");
            Assert.That(_run.Battle.ViewOfEnemy(dog).ShadowDrop, Is.EqualTo(0f).Within(1e-3f), "a walker stands on its shadow");
            Assert.That(_run.Battle.ViewOfEnemy(bird).ShadowShown && _run.Battle.ViewOfEnemy(dog).ShadowShown, Is.True,
                "M51 (user): the shadow is back");
            var v = _run.Battle.ViewOfEnemy(dog);
            Assert.That(v.ShadowCentreY, Is.EqualTo(v.GroundLine).Within(v.ShadowWidth * 0.1f), "M51: under the drawn feet, not below them");
        }

        [UnityTest]
        public IEnumerator Hopper_ShadowStaysOnTheGround_SmallerWhileTheBodyIsUp([Values('B', 'R', 'P')] char code)
        {
            // M51 (user): the slimes' walk cut hops; the shadow must stay on the ground and shrink, not ride along.
            // The red slime too (user: its shadow must act like the blue one's).
            BagOnly("tennis-ball");
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy(code, 0.05f, 1);
            Flow.Battle.DebugSetHp(slot, 100000); // it lives through the whole walk
            int id = Flow.Battle.Enemy(slot).Id;
            float minY = float.MaxValue, maxY = float.MinValue, maxLift = 0f, wGround = 0f, wUp = float.MaxValue;
            for (int i = 0; i < 240; i++)
            {
                _run.StepTicks(1);
                var v = _run.Battle.ViewOfEnemy(id);
                if (v == null) break;
                minY = Mathf.Min(minY, v.ShadowCentreY - v.GroundLine);
                maxY = Mathf.Max(maxY, v.ShadowCentreY - v.GroundLine);
                if (v.BodyLift < 0.5f) wGround = Mathf.Max(wGround, v.ShadowWidth);
                if (v.BodyLift > maxLift) { maxLift = v.BodyLift; wUp = v.ShadowWidth; }
            }
            Assert.That(maxLift, Is.GreaterThan(5f), "the slime's walk cut leaves the ground");
            Assert.That(maxY - minY, Is.LessThan(1f), "the shadow stays on the ground line");
            Assert.That(wUp, Is.LessThan(wGround * 0.75f), "M51 (user): clearly smaller while the body is up");
        }

        [UnityTest]
        public IEnumerator HitFlash_IsSoft_NoStrobe()
        {
            // M51 (user: "chớp chớp choé choé"): a crit no longer flashes the field; a hit flash is soft.
            Assert.That(EffectColors.Current.critFlashesScreen, Is.False);
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.3f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            yield return null;
            Assert.That(_run.Battle.ViewOfEnemy(_lastEnemy).FlashAlpha, Is.LessThanOrEqualTo(EffectColors.Current.hitFlash + 1e-3f));
            Assert.That(EffectColors.Current.hitFlash, Is.LessThanOrEqualTo(0.5f));
        }

        [UnityTest]
        public IEnumerator SlowedEnemy_ShowsASnowflakeBadge()
        {
            BagOnly("water-balloon");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            _run.Battle.Sync(Flow.Battle);
            var v = _run.Battle.ViewOfEnemy(_lastEnemy);
            Assert.That(v, Is.Not.Null);
            Assert.That(v.ShownStatus, Is.EqualTo(EnemyLook.Status.Slow), "a soaked enemy wears the slow badge");
        }

        [UnityTest]
        public IEnumerator Hit_ShowsTheToysOwnDebris()
        {
            BagOnly("fish-toy");
            yield return StartPaused();
            _run.Battle.Particles.Clear();
            Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            Assert.That(_run.Battle.LastHitFx, Is.EqualTo("fish-toy"), "the hit knows which toy landed it");
            Assert.That(_run.Battle.Particles.ActiveCount, Is.GreaterThanOrEqualTo(WeaponFx.For("fish-toy").BitCount), "water drops at the hit");
        }

        [UnityTest]
        public IEnumerator Kill_PopsInsteadOfVanishing_ThenReturnsToThePool()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.3f, 1);
            Assert.That(StepUntil(CombatEventType.Kill), Is.True);
            _run.StepTicks(0); // sync
            Assert.That(_run.Battle.DyingCount, Is.GreaterThanOrEqualTo(1), "the fallen slime plays its pop");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_run.Battle.DyingCount, Is.Zero, "and goes back to the pool");
        }

        [UnityTest]
        public IEnumerator ReduceMotion_NoKick_NoSquash_NoPop()
        {
            Juice.ReduceMotion = true;
            var tennis = BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.3f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            Assert.That(_screen.ViewOf(tennis.Uid).Kicking, Is.False);
            Assert.That(_run.Battle.ViewOfEnemy(_lastEnemy).HitSquash.x, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(StepUntil(CombatEventType.Kill), Is.True);
            _run.StepTicks(0);
            Assert.That(_run.Battle.DyingCount, Is.Zero);
            Assert.That(_run.Battle.ScreenFlashing, Is.False);
        }

        [UnityTest]
        public IEnumerator LaneGlows_WhenAnEnemyIsAboutToGetThrough()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.9f, 2);
            _run.StepTicks(1);
            Assert.That(_run.Battle.LaneWarned(2), Is.True);
            Assert.That(_run.Battle.LaneWarned(0), Is.False);
            Assert.That(_run.Battle.LaneWarned(1), Is.False);
        }

        [UnityTest]
        public IEnumerator LowHp_PulsesTheBar()
        {
            yield return null;
            var hud = _screen.Hud;
            Flow.Run.Hp = 100;
            hud.Render(Flow.Run);
            Assert.That(hud.LowHp, Is.False);
            Flow.Run.Hp = 20;
            hud.Render(Flow.Run);
            Assert.That(hud.LowHp, Is.True, "20/100 is low");
            yield return new WaitForSecondsRealtime(0.08f);
            Assert.That(hud.LowHpGlowing, Is.True);
            Flow.Run.Hp = 100;
            hud.Render(Flow.Run);
            yield return null;
            Assert.That(hud.LowHpGlowing, Is.False);
        }

        [UnityTest]
        public IEnumerator RewardCoins_FlyIn_AndTheWalletCountsUp()
        {
            yield return null;
            var hud = _screen.Hud;
            Flow.Run.Coins = 30;
            hud.Render(Flow.Run);
            _run.Coins.Fly(new Vector2(500f, 400f), 14, 16, hud);
            Assert.That(hud.ShownCoins, Is.EqualTo(14), "the wallet waits for the coins");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(hud.ShownCoins, Is.InRange(14, 30));
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.That(hud.ShownCoins, Is.EqualTo(30), "every coin landed");
            Assert.That(hud.HoldingCoins, Is.False);
            Assert.That(_run.Coins.Flying, Is.False);
        }

        [UnityTest]
        public IEnumerator SpendingWhileCoinsFly_ShowsTheRealTotal()
        {
            yield return null;
            var hud = _screen.Hud;
            Flow.Run.Coins = 30;
            hud.Render(Flow.Run);
            _run.Coins.Fly(new Vector2(500f, 400f), 14, 16, hud);
            Flow.Run.Coins = 10; // bought something mid-flight
            hud.Render(Flow.Run);
            Assert.That(hud.ShownCoins, Is.LessThanOrEqualTo(10), "never shows coins the player no longer has");
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(hud.ShownCoins, Is.EqualTo(10));
        }

        // ---------- A7–A11 (from the Mac game-feel playtest) ----------

        static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        [UnityTest]
        public IEnumerator WaveBanner_SweepsIn_ClearOfTheDock()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Battle.BannerText, Is.EqualTo("Wave 1"));
            yield return new WaitForSecondsRealtime(0.35f); // swept in, dock settled
            var banner = WorldRect(_run.Battle.BannerBox);
            var plaque = WorldRect(_screen.Backpack.Plaque.Visual);
            Assert.That(banner.Overlaps(plaque), Is.False, "the banner never sits on BACKPACK");
            var hud = WorldRect(_screen.Hud.HpPill);
            Assert.That(banner.yMax, Is.LessThanOrEqualTo(hud.yMin + 1e-3f), "and stays under the HUD");
        }

        [UnityTest]
        public IEnumerator WaveCleared_BannerShows()
        {
            yield return null;
            _run.ClearBanner.Show("Wave cleared!", 1.3f);
            Assert.That(_run.ClearBanner.Showing, Is.True);
            Assert.That(_run.ClearBanner.Caption, Is.EqualTo("Wave cleared!"));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(_run.ClearBanner.Showing, Is.False);
        }

        [UnityTest]
        public IEnumerator Enemies_WalkInTheirOwnGait_OnTheBattleClock()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            int chicken = Flow.Battle.DebugPlaceEnemy('C', 0.3f, 0);
            int slime = Flow.Battle.DebugPlaceEnemy('B', 0.3f, 2);
            _run.StepTicks(1);
            var c = _run.Battle.ViewOfEnemy(Flow.Battle.Enemy(chicken).Id);
            var s = _run.Battle.ViewOfEnemy(Flow.Battle.Enemy(slime).Id);
            float clock = c.GaitClock;
            int frame = c.Frame;
            Assert.That(c.Walker, Is.True, "M46: the chicken walks frame by frame");
            Assert.That(frame, Is.InRange(0, KitArt.WalkFrameCount('C') - 1));
            yield return null; // paused: the walk waits for the battle
            Assert.That(c.GaitClock, Is.EqualTo(clock));
            Assert.That(c.Frame, Is.EqualTo(frame));
            var seen = new System.Collections.Generic.HashSet<int>();
            int slimeId = Flow.Battle.Enemy(slime).Id;
            var slimeFrames = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 80; i++) // M47: gaits step at half their old rate, so watch twice as long
            {
                _run.StepTicks(1);
                seen.Add(c.Frame);
                if (s.EnemyId == slimeId && !s.Busy) slimeFrames.Add(s.Frame);
                Assert.That(c.Frame, Is.InRange(0, KitArt.WalkFrameCount('C') - 1), "walking, never the attack frames");
            }
            Assert.That(c.GaitClock, Is.GreaterThan(clock + 0.05f), "the walk runs on battle time");
            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(6), "the chicken steps through its walk loop");
            Assert.That(slimeFrames.Count, Is.GreaterThanOrEqualTo(2), "the slime hops through its frames");
            Assert.That(c.Pose.ScaleY, Is.EqualTo(1f), "frames carry the motion: no squash on top");
            Assert.That(c.Pose.Tilt, Is.EqualTo(0f));
            Assert.That(c.FacingLeft, Is.True, "the frames are mirrored to face Doggo");
            Juice.ReduceMotion = true;
            _run.StepTicks(1);
            Assert.That(c.BodyLean, Is.EqualTo(0f).Within(1e-3f), "Reduce Motion: no lean");
            Assert.That(c.Pose.Bob, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator Leak_TheEnemyGoesStraightBackToThePool()
        {
            // M48 (user): only the bat keeps an attack animation; a walker that reaches Doggo just goes.
            BagOnly("tennis-ball");
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy('M', 0.99f, 1);
            _run.StepTicks(1);
            var v = _run.Battle.ViewOfEnemy(Flow.Battle.Enemy(slot).Id);
            Assert.That(v, Is.Not.Null);
            Assert.That(StepUntil(CombatEventType.Leak), Is.True, "the monkey gets through");
            Assert.That(_run.Battle.ViewOfEnemy(_lastEnemy), Is.Null, "released by the sync of that tick");
            Assert.That(v.gameObject.activeSelf, Is.False, "no attack: hidden at once");
            Assert.That(_run.Battle.DyingCount, Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Leak_ReduceMotion_NoAttack()
        {
            Juice.ReduceMotion = true;
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('M', 0.99f, 1);
            Assert.That(StepUntil(CombatEventType.Leak), Is.True);
            Assert.That(_run.Battle.DyingCount, Is.Zero, "Reduce Motion: it just goes");
        }

        [UnityTest]
        public IEnumerator NewEnemy_GrowsIn()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy('B', 0.4f, 0);
            _run.StepTicks(1);
            var v = _run.Battle.ViewOfEnemy(Flow.Battle.Enemy(slot).Id);
            Assert.That(v.Spawning, Is.True);
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.That(v.Spawning, Is.False);
            Assert.That(v.HitSquash.y, Is.EqualTo(1f).Within(1e-3f), "full size once grown");
        }

        [UnityTest]
        public IEnumerator HitNumbers_AreLight_WithADarkOutline()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            var shown = pool.GetComponentsInChildren<UnityEngine.UI.Text>().Where(t => t.text.Length > 0).ToList();
            Assert.That(shown, Is.Not.Empty);
            foreach (var t in shown)
            {
                Assert.That(t.color.grayscale, Is.GreaterThan(0.55f), $"'{t.text}' is light");
                Assert.That(t.GetComponent<UnityEngine.UI.Outline>().effectColor.grayscale, Is.LessThan(0.2f), "outline is dark");
                Assert.That(t.fontSize, Is.GreaterThanOrEqualTo(FloatingTextPool.HitSize));
            }
        }

        [UnityTest]
        public IEnumerator Leak_DoggoFlinches_AndTheHpPillShakes()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.999f, 1);
            Assert.That(StepUntil(CombatEventType.Leak, 60), Is.True);
            Assert.That(_run.Battle.DoggoHurt, Is.True);
            Assert.That(_screen.Hud.HpHurt, Is.True);
            yield return null;
            Assert.That(_run.Battle.DoggoTint.g, Is.LessThan(0.99f), "Doggo blushes red");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(_run.Battle.DoggoHurt, Is.False);
            Assert.That(_run.Battle.DoggoTint, Is.EqualTo(Color.white));
        }

        [UnityTest]
        public IEnumerator Kills_AreCounted_ForTheVictorySummary()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.3f, 1);
            int before = _run.RunKills;
            Assert.That(StepUntil(CombatEventType.Kill), Is.True);
            Assert.That(_run.RunKills, Is.EqualTo(before + 1));
            Assert.That(_run.VictorySummary, Does.Contain("defeated").And.Contain("coin"));
        }

        [UnityTest]
        public IEnumerator Victory_Confetti_DefeatNone()
        {
            yield return null;
            _run.Result.Show("Victory!", defeat: false);
            Assert.That(_run.Result.Celebrating, Is.True);
            Assert.That(_run.Result.TitleStyle, Is.EqualTo(FontStyle.Bold), "a headline, not body text");
            _run.Result.Show("Defeat", defeat: true);
            Assert.That(_run.Result.Celebrating, Is.False, "no confetti for a loss");
            _run.Result.Hide();
        }

        [UnityTest]
        public IEnumerator Victory_DoggoKeepsCheering()
        {
            yield return null;
            _run.Battle.Cheer();
            yield return new WaitForSecondsRealtime(2.8f); // the old hop stopped at 2.4 s while the result was still up
            Assert.That(_run.Battle.Cheering, Is.True, "Doggo cheers for as long as the Victory result shows");
        }

        [UnityTest]
        public IEnumerator Frisbee_AtRest_StaysInsideItsCells()
        {
            var frisbee = BagOnly("frisbee");
            var tweens = Object.FindFirstObjectByType<Tweener>();
            for (float t = 0f; tweens != null && tweens.ActiveCount > 0 && t < 2f; t += Time.unscaledDeltaTime) yield return null;
            yield return null;
            var v = _screen.ViewOf(frisbee.Uid);
            Assert.That(v.Rect.localScale.x, Is.EqualTo(1f).Within(1e-4f));
            var piece = WorldRect(v.Rect);
            var icon = WorldRect(v.IconRect);
            const float eps = 0.01f;
            Assert.That(icon.xMin >= piece.xMin - eps && icon.xMax <= piece.xMax + eps
                        && icon.yMin >= piece.yMin - eps && icon.yMax <= piece.yMax + eps, Is.True,
                $"icon {icon} inside its 2×2 piece {piece}");
        }
    }
}
