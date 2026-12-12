using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// Review set for the user (requested via the Windows session): every scene on a 1080x1920 phone after playing through
    /// level 1 — Home, map, collection, waves, the shop between waves, the boss, pause, settings, victory, defeat, quit. Explicit.
    /// </summary>
    [Explicit]
    public class ReviewGallery
    {
        [TearDown]
        public void TearDown() => Bootstrap.ShowHomeOnLaunch = false;

        RunScreen _run;
        Bootstrap _boot;

        /// <summary>Plays the battle with the bag the player has (HP kept full so the run reaches the next wave).</summary>
        IEnumerator FightToEnd(UiBot bot, string shotAt, float shotAfter)
        {
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(0.4f);
            _run.BattleButton.onClick.Invoke();
            float t = 0f;
            bool shot = shotAt == null;
            while (_boot.Flow.Phase == RunPhase.Battle)
            {
                _boot.Flow.Run.Hp = _boot.Flow.Run.MaxHp;
                yield return null;
                t += Time.unscaledDeltaTime;
                if (!shot && t >= shotAfter) { bot.Screenshot(shotAt); shot = true; }
                if (t > 1f) _run.StepTicks(6); // fast-forward after the moment worth seeing
            }
        }

        void BuyWhatFits()
        {
            var shop = _boot.Flow.Shop;
            for (int i = 0; i < shop.Cards.Count; i++) shop.Buy(i);
            foreach (var item in new System.Collections.Generic.List<ItemInstance>(_boot.Flow.Run.Stash.Items))
                for (int y = 0; y < BackpackGrid.Height; y++)
                    for (int x = 0; x < BackpackGrid.Width; x++)
                        if (_boot.Flow.Run.Stash.TryFind(item.Uid, out _) && _boot.Flow.Inventory.MoveToBag(item.Uid, new Cell(x, y)).Ok) { }
        }

        [UnityTest]
        public IEnumerator CaptureEverything()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Bootstrap.ShowHomeOnLaunch = true;
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m43-review");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _boot.Settings.Unlock(3);
            _boot.Settings.RecordStars(1, 3);
            _boot.Settings.RecordStars(2, 2);
            foreach (var c in "MCQA") _boot.Settings.MarkSeen(c);
            _run.ShowHome();
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("home");

            _run.Home.LevelsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("map-1-current-2-3-open-4-5-locked");
            _run.LevelMap.Card(2).onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.2f);
            bot.Screenshot("map-level2-selected");
            _run.LevelMap.Hide();

            _run.Home.CollectionButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("collection");
            _run.Collection.Hide();

            _run.Home.PlayButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("wave1-preview-popup");
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(3f);
            bot.Screenshot("shop-wave1");

            yield return FightToEnd(bot, "battle-wave1", 3f);
            yield return new WaitForSecondsRealtime(1.5f);
            bot.Screenshot("wave2-preview-popup");
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(1.2f);
            bot.Screenshot("shop-between-waves-wave2");
            BuyWhatFits();
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("shop-wave2-after-buying");

            yield return FightToEnd(bot, "battle-wave2", 3f);
            for (int w = 3; w <= 4; w++)
            {
                yield return new WaitForSecondsRealtime(0.6f + RunScreen.ClearHold); // M35: past the field's beat
                _run.WavePanel.CloseTap();
                yield return new WaitForSecondsRealtime(0.6f);
                bot.Screenshot($"shop-wave{w}");
                BuyWhatFits();
                yield return FightToEnd(bot, $"battle-wave{w}", 3f);
            }
            yield return new WaitForSecondsRealtime(0.6f + RunScreen.ClearHold);
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(0.6f);
            bot.Screenshot("shop-wave5");
            BuyWhatFits();

            // Wave 5 until the King walks in, then the boss shot, pause, settings.
            _run.BattleButton.onClick.Invoke();
            bool boss = false;
            float t = 0f;
            while (_boot.Flow.Phase == RunPhase.Battle && !boss)
            {
                _boot.Flow.Run.Hp = _boot.Flow.Run.MaxHp;
                _run.StepTicks(4);
                yield return null;
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < _boot.Flow.Battle.EnemyCapacity; i++)
                {
                    var e = _boot.Flow.Battle.Enemy(i);
                    if (e.Def != null && e.Def.Code == 'K' && e.Hp > 0) boss = true;
                }
            }
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("battle-wave5-boss");
            _run.Paused = true;
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("pause");
            _run.Paused = false;
            while (_boot.Flow.Phase == RunPhase.Battle)
            {
                _boot.Flow.Run.Hp = _boot.Flow.Run.MaxHp;
                _run.StepTicks(8);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.8f);
            bot.Screenshot("victory");
            _run.Result.ViewBag.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("victory-view-bag");

            _boot.PlayAgain();
            yield return null;
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(0.5f);
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("settings");
            _run.Settings.CloseButton.onClick.Invoke();
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            _boot.Flow.DebugFinish(won: false); // a loss on wave 1 of level 2
            yield return new WaitForSecondsRealtime(1.8f);
            bot.Screenshot("defeat");

            _run.ShowHome();
            yield return new WaitForSecondsRealtime(0.3f);
            _run.Back();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("quit-popup");
            bot.SaveLog();
        }
    }
}
