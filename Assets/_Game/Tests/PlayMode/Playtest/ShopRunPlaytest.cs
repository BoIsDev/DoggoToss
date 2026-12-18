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
    /// <summary>
    /// A whole run played like a player: shop cards → Buy → drag from stash into the bag or onto a copy to merge,
    /// one reroll when nothing is affordable, Battle at 4×. No debug panel, no HP changes.
    /// PLATFORM=PlayMode tools/run-tests.sh DoggoToss.Tests.PlayMode.ShopRunPlaytest
    /// </summary>
    [Explicit, Category("Playtest")]
    public class ShopRunPlaytest
    {
        UiBot _bot;
        Bootstrap _boot;
        PrepareScreen _screen;
        RunScreen _run;
        RunFlow Flow => _boot.Flow;
        float Scale => _screen.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;

        Vector2 BagCell(int x, int y) => _bot.ScreenOf((RectTransform)_screen.Backpack.transform.Find($"Cell{x}{y}"));
        Vector2 FingerFor(Cell c) => BagCell(c.X, c.Y) - new Vector2(0, DragController.LiftCells * _screen.Backpack.Cell * Scale);
        Vector2 Tile(int uid) => _bot.ScreenOf(_screen.ViewOf(uid).FirstTile);

        string State() =>
            $"wave={Flow.Wave} phase={Flow.Phase} hp={Flow.Run.Hp} coins={Flow.Run.Coins} bag=[{string.Join(",", Flow.Run.Bag.Items.Select(i => i.Def.Id.Split('-')[0] + i.Level))}] stash=[{string.Join(",", Flow.Run.Stash.Items.Select(i => i.Def.Id.Split('-')[0]))}]";

        [UnityTest]
        public IEnumerator PlayRunWithShopOnly()
        {
            SettingsTests.ClearPrefs(); // first launch: the tutorial shows
            SceneManager.LoadScene("Prepare");
            yield return null;
            _bot = new UiBot(1080, 1920, "docs/superpowers/evidence/playtest-shop");
            yield return null;
            yield return null;
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _run = Object.FindFirstObjectByType<RunScreen>();

            // M52: the WAVE 1 popup comes first; the tutorial waits under it.
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.WavePanel.transform));
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.2f);
            _bot.Note($"tutorial shown={_run.Tutorial.IsShown} text='{_run.Tutorial.Text}'");
            _bot.Screenshot("tutorial");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Tutorial.SkipButton.transform));
            yield return null;
            _bot.Note($"after Skip tutorial shown={_run.Tutorial.IsShown}");

            while (Flow.Phase == RunPhase.Prepare)
            {
                yield return Shop();
                // Snap/pop tweens of the last drop must settle, or the shot catches a piece mid-overshoot (it looked
                // like an oversized Frisbee spilling over its 2×2 cells).
                var settle = Object.FindFirstObjectByType<Tweener>();
                for (float t = 0f; settle != null && settle.ActiveCount > 0 && t < 2f; t += Time.unscaledDeltaTime) yield return null;
                // A throw on the battle's last frame leaves a 0.2 s kick running into Prepare: let it land too.
                for (float t = 0f; t < 1f && Flow.Run.Bag.Items.Any(i => _screen.ViewOf(i.Uid)?.Kicking == true); t += Time.unscaledDeltaTime) yield return null;
                CheckBagPiecesFit();
                _bot.Note($"prepare done: {State()} warning={Flow.NeedsAntiAirWarning} summary='{_run.SummaryText.text}' threats='{_run.ThreatText.text}'");
                _bot.Screenshot($"w{Flow.Wave}-prepare");
                yield return Battle();
            }
            _bot.Note("END " + State());
            yield return new WaitForSecondsRealtime(1f); // the result opens after the death dust (GD 9.1)
            _bot.Screenshot("result");
            // A short burst so confetti rain and Doggo's cheer can be judged (one still can't show motion).
            yield return new WaitForSecondsRealtime(0.5f);
            _bot.Screenshot("result-b");
            yield return new WaitForSecondsRealtime(0.5f);
            _bot.Screenshot("result-c");
            _bot.Note($"cheering={_run.Battle.Cheering} confetti={_run.Result.Celebrating}");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Result.ViewBag.transform));
            yield return null;
            _bot.Screenshot("result-bag");
            _bot.SaveLog();
            _bot.Release();
            Assert.Pass(State());
        }

        static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        /// <summary>
        /// Every resting bag piece is drawn inside its own cells (the shop run once showed a Frisbee spilling over its
        /// neighbours). Logs the numbers of any piece that doesn't fit, then fails.
        /// </summary>
        void CheckBagPiecesFit()
        {
            var bad = new System.Collections.Generic.List<string>();
            float cell = _screen.Backpack.Cell;
            foreach (var item in Flow.Run.Bag.Items)
            {
                var v = _screen.ViewOf(item.Uid);
                if (v == null) continue;
                Flow.Run.Bag.TryGetAnchor(item.Uid, out var anchor);
                var expect = LayoutMath.ItemRect(item.Def.Footprint, anchor, cell, LayoutMath.Spacing);
                var piece = WorldRect(v.Rect);
                var icon = WorldRect(v.IconRect);
                float s = v.Rect.lossyScale.x / _screen.Backpack.Rect.lossyScale.x;
                bool ok = Mathf.Abs(v.Rect.localScale.x - 1f) < 1e-3f
                          && Mathf.Abs(v.Rect.rect.width - expect.width) < 0.5f && Mathf.Abs(v.Rect.rect.height - expect.height) < 0.5f
                          && icon.xMin >= piece.xMin - 0.5f && icon.xMax <= piece.xMax + 0.5f
                          && icon.yMin >= piece.yMin - 0.5f && icon.yMax <= piece.yMax + 0.5f;
                if (!ok)
                    bad.Add($"{item.Def.Id} L{item.Level} at {anchor} scale={v.Rect.localScale.x:0.###} rel={s:0.###} " +
                            $"size={v.Rect.rect.size} expect={expect.size} icon={v.IconRect.rect.size}@{v.IconRect.anchoredPosition} " +
                            $"iconScale={v.IconRect.localScale} kicking={v.Kicking}");
            }
            foreach (var b in bad) _bot.Note("PIECE DOES NOT FIT: " + b);
            Assert.That(bad, Is.Empty, "bag pieces drawn inside their cells");
        }

        IEnumerator Shop()
        {
            // A person waits for the dock to finish rising after a wave before touching the shop (M4d slide).
            var tweens = Object.FindFirstObjectByType<Tweener>();
            for (float t = 0f; tweens != null && tweens.ActiveCount > 0 && t < 2f; t += Time.unscaledDeltaTime) yield return null;
            bool rerolled = false;
            for (int guard = 0; guard < 12; guard++)
            {
                yield return Tidy();
                int card = Choose();
                if (card < 0)
                {
                    if (!rerolled && Flow.Run.Coins >= Flow.Shop.RerollCost + 6)
                    {
                        _bot.Tap(_bot.ScreenOf((RectTransform)_run.Shop.RerollButton.transform));
                        rerolled = true;
                        yield return null;
                        continue;
                    }
                    break;
                }
                int coins = Flow.Run.Coins;
                _bot.Tap(_bot.ScreenOf((RectTransform)_run.Shop.CardButton(card).transform)); // a tap buys (M7c)
                yield return null;
                _bot.Note($"bought card {card} ({Flow.Shop.Cards[card].Item.Id}) coins {coins}->{Flow.Run.Coins} msg='{_run.Shop.Message}'");
                yield return null;
            }
            yield return Tidy();
        }

        int Choose()
        {
            var run = Flow.Run;
            if (run.Stash.FirstEmpty() < 0) return -1;
            int best = -1, bestScore = 0;
            for (int c = 0; c < Flow.Shop.Cards.Count; c++)
            {
                var card = Flow.Shop.Cards[c];
                if (card.Sold || card.Price > run.Coins) continue;
                var def = card.Item;
                int score = 0;
                if (Flow.NeedsAntiAirWarning && def.Targets == TargetMask.GroundAndAir) score = 100;
                else if (run.Bag.Items.Any(i => i.Def == def && i.Level < ItemInstance.MaxLevel)) score = 50;
                else if (FirstFit(def).HasValue) score = def.Kind == ItemKind.Attack ? 30 - def.Price : 10;
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        /// <summary>Real drags: stash item onto a same-level copy (merge) or into the first free spot.</summary>
        IEnumerator Tidy()
        {
            for (int guard = 0; guard < 10; guard++)
            {
                bool moved = false;
                foreach (var s in Flow.Run.Stash.Items.ToList())
                {
                    var target = Flow.Run.Bag.Items.FirstOrDefault(i => i.Def == s.Def && i.Level == s.Level && i.Level < ItemInstance.MaxLevel);
                    Cell? to = null;
                    if (target != null && Flow.Run.Bag.TryGetAnchor(target.Uid, out var a)) to = a;
                    else to = FirstFit(s.Def);
                    if (!to.HasValue) continue;
                    yield return _bot.Drag(Tile(s.Uid), FingerFor(to.Value));
                    moved = true;
                    break;
                }
                if (!moved) yield break;
            }
        }

        Cell? FirstFit(ItemDef def)
        {
            for (int y = 0; y < BackpackGrid.Height; y++)
                for (int x = 0; x < BackpackGrid.Width; x++)
                    if (Flow.Run.Bag.CanPlace(def, new Cell(x, y))) return new Cell(x, y);
            return null;
        }

        IEnumerator Battle()
        {
            yield return null;
            // A person waits for the Prepare slide to land before aiming at Battle (M4a slide, 0.25 s).
            var tweens = Object.FindFirstObjectByType<Tweener>();
            for (float t = 0f; tweens != null && tweens.ActiveCount > 0 && t < 2f; t += Time.unscaledDeltaTime) yield return null;
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.BattleButton.transform));
            yield return null;
            for (int i = 0; i < 3 && _run.Speed < 4f; i++) _bot.Tap(_bot.ScreenOf((RectTransform)_screen.Hud.transform.Find("Speed")));
            float start = Time.realtimeSinceStartup;
            bool shot = false;
            while (Flow.Phase == RunPhase.Battle && Time.realtimeSinceStartup - start < 45f)
            {
                if (!shot && Time.realtimeSinceStartup - start > 4f) { _bot.Screenshot($"w{Flow.Wave}-battle"); shot = true; }
                yield return null;
            }
            _bot.Note($"battle ended: {State()} lastSummary={(Flow.LastSummary.HasValue ? Flow.LastSummary.Value.Reward.ToString() : "-")}");
        }
    }
}
