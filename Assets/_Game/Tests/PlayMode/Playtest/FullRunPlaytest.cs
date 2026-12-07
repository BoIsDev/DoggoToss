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
        Vector2 ItemTile(int uid) => _bot.ScreenOf((RectTransform)_screen.ViewOf(uid).transform.GetChild(1));
        Vector2 Named(string name) => _bot.ScreenOf((RectTransform)_screen.Stage.GetComponentsInChildren<RectTransform>(true).First(r => r.name == name));
        int Uid(string id, int level = 1) => Flow.Run.Bag.Items.Concat(Flow.Run.Stash.Items).First(i => i.Def.Id == id && i.Level == level).Uid;

        string State() =>
            $"phase={Flow.Phase} wave={Flow.Wave} hp={Flow.Run.Hp} coins={Flow.Run.Coins} bag=[{string.Join(",", Flow.Run.Bag.Items.Select(i => i.Def.Id + "L" + i.Level))}] stash=[{string.Join(",", Flow.Run.Stash.Items.Select(i => i.Def.Id))}]";

        [UnityTest]
        public IEnumerator PlayFullRun()
        {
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

            // 1. Move Water from the stash into the bag.
            yield return _bot.Drag(ItemTile(Uid("water-balloon")), FingerFor(3, 0));
            _bot.Note("after water drag " + State());

            // 2. Tap Tennis to read its details.
            _bot.Tap(ItemTile(Uid("tennis-ball")));
            yield return null;
            _bot.Note($"detail shown={_screen.Detail.gameObject.activeSelf}");
            _bot.Screenshot("detail-tennis");
            _bot.Tap(ItemTile(Uid("tennis-ball")));
            yield return null;

            // 3. Buy-ish (debug) a Biscuit and place it under Tennis.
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

            // 7. Wave 1 at 4x.
            yield return Battle("wave1");
            _bot.Screenshot("after-wave1");

            // 8. Wave 2.
            yield return Battle("wave2");
            _bot.Screenshot("result");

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
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.BattleButton.transform));
            yield return null;
            _bot.Note($"{name} started {State()}");
            _bot.Tap(Named("Speed"));
            _bot.Tap(Named("Speed"));
            yield return null;
            float start = Time.realtimeSinceStartup;
            int shots = 0;
            float nextShot = start + 1.5f;
            while (Flow.Phase == RunPhase.Battle && Time.realtimeSinceStartup - start < 40f)
            {
                if (Time.realtimeSinceStartup >= nextShot && shots < 4)
                {
                    _bot.Screenshot($"{name}-t{Flow.Battle.Time:00}");
                    shots++;
                    nextShot += 2.5f;
                }
                yield return null;
            }
            _bot.Note($"{name} ended after {Time.realtimeSinceStartup - start:0.0}s real, sim {Flow.Battle.Time:0.0}s: {State()}");
        }
    }
}
