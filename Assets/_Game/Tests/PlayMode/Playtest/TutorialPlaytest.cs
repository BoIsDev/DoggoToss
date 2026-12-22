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
    /// M52 (user): a first launch played through the tutorial with real UI raycasts, a screenshot per step:
    /// PLATFORM=PlayMode tools/run-tests.sh TutorialPlaytest → docs/superpowers/evidence/m58-tutorial/<size>/.
    /// Also checks that a touch outside the hole does nothing.
    /// </summary>
    [Explicit, Category("Playtest")]
    public class TutorialPlaytest
    {
        UiBot _bot;
        Bootstrap _boot;
        PrepareScreen _screen;
        RunScreen _run;
        RunFlow Flow => _boot.Flow;
        TutorialOverlay T => _run.Tutorial;
        float Scale => _screen.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;

        Vector2 Tile(int uid) => _bot.ScreenOf(_screen.ViewOf(uid).FirstTile);
        Vector2 FingerFor(Cell c) => _bot.ScreenOf((RectTransform)_screen.Backpack.transform.Find($"Cell{c.X}{c.Y}"))
                                     - new Vector2(0, DragController.LiftCells * _screen.Backpack.Cell * Scale);

        string State() =>
            $"step={T.Step} phase={Flow.Phase} wave={Flow.Wave} coins={Flow.Run.Coins} bag=[{string.Join(",", Flow.Run.Bag.Items.Select(i => i.Def.Id + "L" + i.Level))}] stash=[{string.Join(",", Flow.Run.Stash.Items.Select(i => i.Def.Id))}] text='{T.Text}'";

        /// <summary>A shot mid-animation: the paw is shown where the loop has it now.</summary>
        IEnumerator Shot(string name, float wait = 0.6f)
        {
            yield return new WaitForSecondsRealtime(wait);
            _bot.Note(State());
            _bot.Screenshot(name);
        }

        /// <summary>Holds the toy over a cell for a shot, then lets the drag be cancelled.</summary>
        IEnumerator HoldShot(string name, int uid, Cell cell)
        {
            var drag = _screen.GetComponent<DragController>();
            drag.Begin(uid, 0, Tile(uid));
            drag.Move(0, FingerFor(cell));
            yield return Shot(name, 0.25f);
            drag.Cancel();
            yield return new WaitForSecondsRealtime(0.3f);
        }

        IEnumerator ClosePopup()
        {
            yield return null;
            // A wave's popup opens after the coins have flown in: wait for it, like a player would.
            for (float t = 0f; !_run.WavePanel.Expanded && t < 5f; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.5f); // it pops in; a player reads it before tapping
            _bot.Note($"popup expanded={_run.WavePanel.Expanded} waiting={_run.PreviewWaiting} hold={_run.ClearHolding}");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.WavePanel.transform));
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.3f);
            _bot.Note($"after tap: popup expanded={_run.WavePanel.Expanded} {State()}");
            _bot.SaveLog();
        }

        [UnityTest]
        public IEnumerator PlayTheTutorial([Values("1080x1920", "1080x2400", "1536x2048")] string size)
        {
            SettingsTests.ClearPrefs(); // first launch
            SceneManager.LoadScene("Prepare");
            yield return null;
            var wh = size.Split('x');
            _bot = new UiBot(int.Parse(wh[0]), int.Parse(wh[1]), "docs/superpowers/evidence/m58-tutorial/" + size);
            yield return null;
            yield return null;
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _run = Object.FindFirstObjectByType<RunScreen>();
            yield return Shot("0-wave1-popup-first", 0.2f);
            Assert.That(T.Visible, Is.False, "the tutorial waits under the WAVE 1 popup");
            yield return ClosePopup();

            // Turn 1 · buy.
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BuyToy));
            yield return Shot("1-buy");
            int other = T.TargetCard == 0 ? 1 : 0;
            int coins = Flow.Run.Coins;
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Shop.CardButton(other).transform));
            yield return null;
            Assert.That(Flow.Run.Coins, Is.EqualTo(coins), "a card outside the hole does not buy");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.BattleButton.transform));
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Prepare), "BATTLE waits its turn");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Shop.CardButton(T.TargetCard).transform));
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.PlaceToy));

            // Turn 1 · drag into the bag (the paw carries a ghost of the toy).
            yield return Shot("2-drag-into-bag-a", 0.55f);
            yield return Shot("2-drag-into-bag-b", 0.6f);
            int toy = T.ToyUid;
            yield return HoldShot("2-held-over-bag", toy, T.TargetSpot);
            yield return _bot.Drag(Tile(toy), FingerFor(T.TargetSpot));
            yield return null;
            Assert.That(Flow.Run.Bag.Get(toy), Is.Not.Null, "the toy sits in the bag");
            Assert.That(T.Step, Is.EqualTo(TutorialStep.OpenStats));

            // Turn 1 · stats of a toy, then the bag's totals.
            yield return Shot("3-just-dropped", 0.05f);
            yield return Shot("3-tap-for-stats");
            _bot.Tap(Tile(toy));
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.ReadStats));
            yield return Shot("4-read-stats");
            _bot.Tap(_bot.ScreenOf((RectTransform)_screen.Detail.CloseButton.transform));
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BagTotals));
            yield return Shot("5-bag-totals");
            _bot.Tap(_bot.ScreenOf(_screen.StashRow.Rect)); // anywhere goes on
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.PressBattle));
            yield return Shot("6-press-battle");

            // The battle: one line, nothing blocks.
            Flow.Run.Hp = 100000;
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.BattleButton.transform));
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Battle));
            yield return Shot("7-battle-line", 1.2f);
            for (int i = 0; i < 60 * 180 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return new WaitForSecondsRealtime(RunScreen.ClearHold + 0.3f);
            Flow.Run.Hp = Flow.Run.MaxHp;
            _screen.Hud.Render(Flow.Run);
            yield return Shot("8-wave2-popup-first", 0.1f);
            yield return ClosePopup();

            // Turn 2 · buy the twin, merge.
            Assert.That(T.Step, Is.EqualTo(TutorialStep.BuyTwin));
            var twinDef = Flow.Run.Bag.Get(T.TwinUid).Def;
            Assert.That(Flow.Shop.Cards.Count(c => c.Item == twinDef), Is.EqualTo(1), "one card sells the twin");
            yield return Shot("9-buy-the-twin");
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.Shop.CardButton(T.TargetCard).transform));
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.MergeTwin));
            yield return Shot("10-merge-a", 0.55f);
            yield return Shot("10-merge-b", 0.6f);
            Flow.Run.Bag.TryGetAnchor(T.TwinUid, out var twinAt);
            yield return HoldShot("10-held-over-twin", T.ToyUid, twinAt);
            yield return _bot.Drag(Tile(T.ToyUid), FingerFor(twinAt));
            yield return null;
            yield return null;
            Assert.That(T.Step, Is.EqualTo(TutorialStep.PressBattle2));
            yield return Shot("11-merged-label", 0.15f);
            yield return Shot("11-merged-press-battle", 0.8f);
            _bot.Tap(_bot.ScreenOf((RectTransform)_run.BattleButton.transform));
            yield return null;
            yield return null;
            Assert.That(T.IsShown, Is.False);
            Assert.That(_boot.Settings.TutorialDone, Is.True);
            yield return Shot("12-done-battle", 1f);
            _bot.SaveLog();
            _bot.Release();
        }
    }
}
