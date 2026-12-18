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
    /// Scripted play session through real UI raycasts. Run explicitly:
    /// PLATFORM=PlayMode tools/run-tests.sh DoggoToss.Tests.PlayMode.FullRunPlaytest
    /// Screenshots + log land in docs/superpowers/evidence/playtest/.
    /// </summary>
    [Explicit, Category("Playtest")]
    public class FullRunPlaytest
    {
        UiBot _bot;
        Bootstrap _boot;
        PrepareScreen _screen;
        RunScreen _run;

        RunFlow Flow => _boot.Flow;
        float Scale => _screen.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;

        Vector2 BagCell(int x, int y) => _bot.ScreenOf((RectTransform)_screen.Backpack.transform.Find($"Cell{x}{y}"));
        Vector2 FingerFor(int x, int y) => BagCell(x, y) - new Vector2(0, DragController.LiftCells * _screen.Backpack.Cell * Scale);
        Vector2 ItemTile(int uid) => _bot.ScreenOf(_screen.ViewOf(uid).FirstTile);
        Vector2 Named(string name) => _bot.ScreenOf((RectTransform)_screen.Stage.GetComponentsInChildren<RectTransform>(true).First(r => r.name == name));
        int Uid(string id, int level = 1) => Flow.Run.Bag.Items.Concat(Flow.Run.Stash.Items).First(i => i.Def.Id == id && i.Level == level).Uid;

        string State() =>
            $"phase={Flow.Phase} wave={Flow.Wave} hp={Flow.Run.Hp} coins={Flow.Run.Coins} bag=[{string.Join(",", Flow.Run.Bag.Items.Select(i => i.Def.Id + "L" + i.Level))}] stash=[{string.Join(",", Flow.Run.Stash.Items.Select(i => i.Def.Id))}]";

        [UnityTest]
        public IEnumerator PlayFullRun()
        {
            SettingsTests.ClearPrefs(); // first launch: the tutorial shows
            SceneManager.LoadScene("Prepare");
            yield return null;
            _bot = new UiBot(1080, 1920, "docs/superpowers/evidence/playtest");
            yield return null;
            yield return null;
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _run = Object.FindFirstObjectByType<RunScreen>();
            _bot.Note("start " + State());
            _bot.Screenshot("start");

            // 1. M52: the WAVE 1 popup first, then the tutorial (played in TutorialPlaytest): skip it here.
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.WavePanel.transform));
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.2f);
            _bot.Note($"tutorial step={_run.Tutorial.Step} text='{_run.Tutorial.Text}'");
            _bot.Screenshot("tutorial");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Tutorial.SkipButton.transform));
            yield return null;
            _bot.Note($"after Skip tutorial shown={_run.Tutorial.IsShown}");
            yield return _bot.Drag(ItemTile(Uid("water-balloon")), FingerFor(3, 0));
            _bot.Note("after water drag " + State());

            // Settings: open from the HUD, raise music, look, close.
            _bot.Tap(Named("Settings"));
            yield return null;
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Settings.MusicToggle.transform));
            yield return null;
            _bot.Note($"settings open={_run.Settings.gameObject.activeSelf} music={_boot.Settings.MusicVolume}");
            _bot.Screenshot("settings");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Settings.CloseButton.transform));
            yield return null;

            // 2. Tap Tennis to read its details.
            _bot.Tap(ItemTile(Uid("tennis-ball")));
            yield return null;
            _bot.Note($"detail shown={_screen.Detail.gameObject.activeSelf}");
            _bot.Screenshot("detail-tennis");
            _bot.Tap(ItemTile(Uid("tennis-ball")));
            yield return null;

            // 3. Buy-ish (debug) a Biscuit and place it under Tennis. The debug panel is closed by default (M3b).
            if (!_screen.DebugOpen) { _bot.Tap(Named("Dev")); yield return null; }
            _bot.Note($"debug open={_screen.DebugOpen}");
            _bot.Tap(Named("+Biscuit"));
            yield return null;
            yield return _bot.Drag(ItemTile(Uid("bone-biscuit")), FingerFor(2, 1));
            _bot.Note($"after biscuit {State()} tennisBuffed={_screen.CurrentBuffs.ContainsKey(Uid("tennis-ball"))}");

            // 4. Merge a second Tennis onto the first.
            _bot.Tap(Named("+Tennis"));
            yield return null;
            var extra = Flow.Run.Stash.Items.First(i => i.Def.Id == "tennis-ball").Uid;
            yield return _bot.Drag(ItemTile(extra), FingerFor(2, 0));
            _bot.Note("after merge " + State());
            _bot.Screenshot("merged-and-buffed");

            // 5. A bad drop: Bone onto Tennis must bounce back.
            yield return _bot.Drag(ItemTile(Uid("bone-boomerang")), FingerFor(2, 0));
            Flow.Run.Bag.TryGetAnchor(Uid("bone-boomerang"), out var boneAt);
            _bot.Note($"bone after bad drop at {boneAt}");

            // 6. Sell something through Supplies.
            _bot.Tap(Named("+Mud"));
            yield return null;
            int coins = Flow.Run.Coins;
            yield return _bot.Drag(ItemTile(Uid("mud-ball")), _bot.ScreenOf(_screen.Supplies.Rect));
            _bot.Note($"sold mud: coins {coins} -> {Flow.Run.Coins}");
            _bot.Screenshot("prepare-ready");

            // 7. Build a late-game bag through the UI: sell the starters, place Frisbee/Kibble/Fish/Jar/Water/Mud,
            //    merge a second Frisbee. (Visual playtest: HP is then raised so all 5 waves can be watched.)
            yield return _bot.Drag(ItemTile(Uid("bone-boomerang")), _bot.ScreenOf(_screen.Supplies.Rect));
            yield return _bot.Drag(ItemTile(Uid("tennis-ball", 2)), _bot.ScreenOf(_screen.Supplies.Rect));
            yield return _bot.Drag(ItemTile(Uid("bone-biscuit")), _bot.ScreenOf(_screen.Supplies.Rect));
            yield return _bot.Drag(ItemTile(Uid("water-balloon")), _bot.ScreenOf(_screen.Supplies.Rect));
            foreach (var (button, id, x, y) in new[] { ("+Frisbee", "frisbee", 0, 0), ("+Kibble", "kibble-bag", 2, 0),
                         ("+Fish", "fish-toy", 0, 2), ("+Jar", "treat-jar", 2, 2), ("+Water", "water-balloon", 0, 3), ("+Mud", "mud-ball", 1, 3) })
            {
                _bot.Tap(Named(button));
                yield return null;
                yield return _bot.Drag(ItemTile(Flow.Run.Stash.Items.First(i => i.Def.Id == id).Uid), FingerFor(x, y));
            }
            _bot.Tap(Named("+Frisbee"));
            yield return null;
            yield return _bot.Drag(ItemTile(Flow.Run.Stash.Items.First(i => i.Def.Id == "frisbee").Uid), FingerFor(0, 0));
            _bot.Note("late-game bag " + State());
            _bot.Screenshot("late-game-bag");
            Flow.Run.Hp = 100000;
            _bot.Note("visual playtest: HP raised to watch all five waves");

            for (int w = 1; w <= 5 && Flow.Phase == RunPhase.Prepare; w++)
                yield return Battle($"wave{w}");
            yield return new WaitForSecondsRealtime(1f); // the result opens after the death dust (GD 9.1)
            _bot.Screenshot("result");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Result.ViewBag.transform));
            yield return null;
            _bot.Screenshot("result-bag");

            // 9. Play again.
            if (_run.Result.gameObject.activeSelf)
            {
                _bot.Tap(_bot.ScreenOf((RectTransform)_run.Result.PlayAgain.transform));
                yield return null;
                yield return null;
                _bot.Note("after play again " + State());
                _bot.Screenshot("play-again");
            }

            _bot.SaveLog();
            _bot.Release();
            Assert.Pass("playtest finished — read playtest-log.txt and screenshots");
        }

        IEnumerator Battle(string name)
        {
            yield return null; // UI shown this frame is not raycastable until it has been drawn once (a finger is never that fast)
            // A person waits for the Prepare slide to land before aiming at Battle (M4a slide, 0.25 s).
            var tweens = Object.FindFirstObjectByType<Tweener>();
            for (float t = 0f; tweens != null && tweens.ActiveCount > 0 && t < 2f; t += Time.unscaledDeltaTime) yield return null;
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.BattleButton.transform));
            yield return null;
            _bot.Note($"{name} started {State()}");
            for (int i = 0; i < 3 && _run.Speed < 4f; i++) _bot.Tap(Named("Speed"));
            yield return null;
            float start = Time.realtimeSinceStartup;
            int shots = 0;
            float nextShot = start + 1.5f;
            while (Flow.Phase == RunPhase.Battle && Time.realtimeSinceStartup - start < 40f)
            {
                if (Time.realtimeSinceStartup >= nextShot && shots < 2)
                {
                    int keep = Flow.Run.Hp; // shots show a normal HP pill, not the bot's 100000
                    Flow.Run.Hp = Flow.Run.MaxHp;
                    _screen.Hud.Render(Flow.Run);
                    Canvas.ForceUpdateCanvases();
                    _bot.Screenshot($"{name}-t{Flow.Battle.Time:00}");
                    Flow.Run.Hp = keep;
                    shots++;
                    nextShot += 4f;
                }
                yield return null;
            }
            _bot.Note($"{name} ended after {Time.realtimeSinceStartup - start:0.0}s real, sim {Flow.Battle.Time:0.0}s: {State()}");
        }
    }
}
