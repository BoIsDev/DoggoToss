using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// M59 (user: check the whole UI): every screen and popup on five device shapes, a screenshot and an automatic look
    /// for cut or overflowing text, tiny text and parts outside the screen. Pictures and playtest-log.txt go to
    /// TestResults/ui-audit/ (not committed). Run: PLATFORM=PlayMode tools/run-tests.sh UiAudit
    /// </summary>
    [Explicit, Category("Playtest")]
    public class UiAudit
    {
        static readonly string[] Devices =
        {
            "window-540x960|540|960|0|0|0|0",
            "phone-1080x1920|1080|1920|0|0|0|0",
            "iphone-1179x2556|1179|2556|0|102|0|177",
            "fold-1812x2176|1812|2176|0|0|0|60",
            "ipad-1536x2048|1536|2048|0|40|0|48",
        };

        UiBot _bot;
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        readonly List<string> _problems = new List<string>();

        [TearDown]
        public void TearDown()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            SafeAreaFitter.SimulatedInsets = null;
            SettingsTests.ClearPrefs();
        }

        static string PathOf(Transform t)
        {
            var s = t.name;
            for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        IEnumerator Shot(string name, float wait = 0.6f)
        {
            yield return new WaitForSecondsRealtime(wait);
            _bot.Screenshot(name);
            Inspect(name);
        }

        void Inspect(string shot)
        {
            var stage = _screen.Stage;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (!t.isActiveAndEnabled || t.text.Length == 0 || t.color.a < 0.05f || t.canvasRenderer.cull) continue;
                if (t.GetComponentsInParent<CanvasGroup>().Any(g => g.alpha < 0.05f)) continue;
                var size = t.rectTransform.rect.size;
                var gen = t.cachedTextGenerator;
                string what = null;
                float k = t.pixelsPerUnit;
                var ink = gen.rectExtents; // the box asked for
                float right = float.MinValue, left = float.MaxValue, top = float.MinValue, bottom = float.MaxValue;
                foreach (var v in gen.verts)
                {
                    if (v.position == Vector3.zero) continue;
                    right = Mathf.Max(right, v.position.x / k); left = Mathf.Min(left, v.position.x / k);
                    top = Mathf.Max(top, v.position.y / k); bottom = Mathf.Min(bottom, v.position.y / k);
                }
                int seen = gen.lines.Count == 0 ? 0 : gen.characterCountVisible;
                int plain = System.Text.RegularExpressions.Regex.Replace(t.text, "<[^>]*>", "").Length;
                if (t.verticalOverflow == VerticalWrapMode.Truncate && seen < plain) what = $"cut: {seen}/{plain} characters";
                else if (right - left > size.x + 4f) what = $"wider than its box: {right - left:0} > {size.x:0}";
                else if (top - bottom > size.y + 12f && size.y > 1f) what = $"taller than its box: {top - bottom:0} > {size.y:0}";
                int font = t.resizeTextForBestFit ? Mathf.RoundToInt(gen.fontSizeUsedForBestFit / k) : t.fontSize;
                if (what == null && font * t.transform.lossyScale.x / stage.lossyScale.x < 16f) what = $"tiny: {font}";
                if (what == null && right > left)
                {
                    var a = stage.InverseTransformPoint(t.transform.TransformPoint(new Vector3(left, bottom)));
                    var b = stage.InverseTransformPoint(t.transform.TransformPoint(new Vector3(right, top)));
                    var r = stage.rect;
                    if (a.x < r.xMin - 1f || b.x > r.xMax + 1f || a.y < r.yMin - 1f || b.y > r.yMax + 1f) what = "outside the screen";
                }
                if (what == null) continue;
                var line = $"{shot}: {PathOf(t.transform)} '{t.text.Replace("\n", "|")}' {what}";
                _problems.Add(line);
                _bot.Note("PROBLEM " + line);
            }
        }

        [UnityTest]
        public IEnumerator Capture([ValueSource(nameof(Devices))] string device)
        {
            _problems.Clear();
            var f = device.Split('|');
            int w = int.Parse(f[1]), h = int.Parse(f[2]);
            SettingsTests.ResetPrefs(tutorialDone: true);
            SafeAreaFitter.SimulatedInsets = new Vector4(float.Parse(f[3]) / w, float.Parse(f[4]) / h, float.Parse(f[5]) / w, float.Parse(f[6]) / h);
            Bootstrap.ShowHomeOnLaunch = true;
            SceneManager.LoadScene("Prepare");
            yield return null;
            _bot = new UiBot(w, h, "TestResults/ui-audit/" + f[0]);
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();

            // Home and what opens from it.
            yield return Shot("home-first-launch");
            _boot.Settings.Unlock(8);
            for (int lv = 1; lv <= 7; lv++) _boot.Settings.RecordStars(lv, 1 + lv % 3);
            foreach (var c in "MCAQT") _boot.Settings.MarkSeen(c);
            _run.Home.SettingsButton.onClick.Invoke();
            yield return Shot("home-settings");
            _run.Settings.CloseButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            _run.Home.LevelsButton.onClick.Invoke();
            yield return Shot("map-page1");
            _run.LevelMap.Card(4).onClick.Invoke();
            yield return Shot("map-level4-chosen");
            _run.LevelMap.NextPage.onClick.Invoke();
            yield return Shot("map-page2");
            _run.LevelMap.NextPage.onClick.Invoke();
            _run.LevelMap.NextPage.onClick.Invoke();
            yield return Shot("map-page4");
            _run.LevelMap.Hide();
            yield return new WaitForSecondsRealtime(0.4f);
            _run.Home.CollectionButton.onClick.Invoke();
            yield return Shot("collection");
            var col = _run.Collection;
            col.Card(Enumerable.Range(0, col.CardCount).First(i => col.CodeOf(i) == 'T')).onClick.Invoke();
            yield return Shot("collection-turtle", 0.3f);
            col.Card(Enumerable.Range(0, col.CardCount).First(i => col.CodeOf(i) == 'K')).onClick.Invoke();
            yield return Shot("collection-unknown", 0.3f);
            col.Hide();
            yield return new WaitForSecondsRealtime(0.4f);
            _run.Back();
            yield return Shot("quit");
            _run.QuitPopup.StayButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);

            // Level 4: kit, wave popup, banner, shop.
            _boot.PlayLevel(4);
            yield return null;
            if (_run.Home.IsShown) _run.Home.PlayButton.onClick.Invoke();
            yield return Shot("kit-popup");
            KitPopupTests.PickKit(_run, 0);
            yield return Shot("wave-popup", 0.8f);
            _run.WavePanel.CloseTap();
            yield return Shot("level-banner", 0.9f);
            yield return Shot("prepare", 3f);
            var flow = _boot.Flow;
            _screen.GetComponent<DragController>().Tap(flow.Run.Bag.Items.First().Uid);
            yield return Shot("toy-stats", 0.3f);
            _screen.Detail.CloseButton.onClick.Invoke();
            flow.Run.Coins = 60;
            for (int i = 0; i < flow.Shop.Cards.Count; i++) flow.Shop.Buy(i);
            _run.RefreshPrepareForTests();
            yield return Shot("shop-sold-out-stash-full", 0.5f);
            flow.Run.Coins = 0;
            _run.RefreshPrepareForTests();
            yield return Shot("shop-broke-watch-ad", 0.5f);
            _run.Shop.RerollButton.onClick.Invoke();
            yield return Shot("ad", 0.8f);
            yield return new WaitForSecondsRealtime(FakeAds.Seconds);
            yield return Shot("after-ad", 0.3f);
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return Shot("prepare-settings");
            _run.Settings.CloseButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);

            // The fight, the pause, wave 3 with everything in the shop, both results.
            _run.BattleButton.onClick.Invoke();
            yield return Shot("battle", 4f);
            _run.Paused = true;
            yield return Shot("pause");
            _run.Settings.CloseButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            flow.Run.Hp = flow.Run.MaxHp;
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) { flow.Run.Hp = flow.Run.MaxHp; _run.StepTicks(1); }
            yield return Shot("wave-cleared", 0.5f);
            for (float t = 0f; !_run.WavePanel.Expanded && t < 5f; t += Time.unscaledDeltaTime) yield return null;
            yield return Shot("wave2-popup");
            _run.WavePanel.CloseTap();
            yield return Shot("prepare-wave2", 1f);
            flow.DebugFinish(won: true);
            yield return Shot("victory", RunScreen.ResultDelay + 2f);
            _run.Result.ViewBag.onClick.Invoke();
            yield return Shot("view-bag", 0.4f);

            _boot.PlayLevel(1);
            yield return null;
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(0.5f);
            flow = _boot.Flow;
            foreach (var uid in flow.Run.Bag.Items.Select(i => i.Uid).ToList()) flow.Inventory.Sell(uid);
            flow.Inventory.MoveToBag(flow.Run.Stash.Items.First().Uid, new Cell(0, 0));
            flow.Run.Hp = 1;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return Shot("defeat-revive", RunScreen.ResultDelay + 2f);
            _bot.Note($"{_problems.Count} problems");
            _bot.SaveLog();
            _bot.Release();
        }
    }
}
