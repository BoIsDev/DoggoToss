using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// M55 (user: "show the popup effects again"): every popup's open effect, frame by frame at 30 fps (game clock
    /// locked with captureFramerate, so the frames are the real timeline). Files: evidence/m55-popup-fx/{name}-{frame}.png;
    /// tools/popup_fx_gif.py turns them into GIFs and strips. Explicit.
    /// </summary>
    [Explicit]
    public class PopupFxStrip
    {
        const int Fps = 30;
        UiBot _bot;

        IEnumerator Record(string name, float seconds)
        {
            int frames = Mathf.CeilToInt(seconds * Fps);
            for (int i = 0; i <= frames; i++)
            {
                _bot.Screenshot($"{name}-{i:00}");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator CaptureOpenEffects()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            _bot = new UiBot(540, 960, "docs/superpowers/evidence/m55-popup-fx");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            yield return new WaitForSecondsRealtime(1f);
            Time.captureFramerate = Fps;
            try
            {
                // Wave preview: shrinks into its badge, then opens again from it.
                if (!run.WavePanel.Expanded) run.WavePanel.Expand();
                for (int i = 0; i < 20; i++) yield return null;
                run.WavePanel.CloseTap();
                yield return Record("1-wave-close", 0.6f);
                run.WavePanel.Expand();
                yield return Record("2-wave-open", 0.6f);
                run.WavePanel.CloseTap();
                for (int i = 0; i < 20; i++) yield return null;

                run.Hud.SettingsButton.onClick.Invoke();
                yield return Record("3-settings", 0.5f);
                run.Settings.CloseButton.onClick.Invoke();
                for (int i = 0; i < 10; i++) yield return null;

                run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3, Coins = 46, Kills = 60, Leaks = 0 });
                yield return Record("4-victory", 1.4f);
                run.Result.Show(new ResultInfo { Won = false, Title = "Defeat — reached wave 4", Wave = 4, WaveCount = 5, Coins = 12, Cause = "Boar got through" });
                yield return Record("5-defeat", 0.8f);
                run.Result.Hide();
                for (int i = 0; i < 10; i++) yield return null;

                run.QuitPopup.Show();
                yield return Record("6-quit", 0.5f);
                run.QuitPopup.Hide();
                for (int i = 0; i < 10; i++) yield return null;

                boot.Settings.Unlock(2);
                boot.PlayLevel(2);
                yield return Record("7-kit", 0.6f);
            }
            finally { Time.captureFramerate = 0; }
            _bot.SaveLog();
        }

        /// <summary>M55: the effects the user picked, recorded in the game at 30 fps (evidence/m55-fx-ingame).</summary>
        [UnityTest]
        public IEnumerator CapturePickedEffects()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            _bot = new UiBot(540, 960, "docs/superpowers/evidence/m55-fx-ingame");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            yield return new WaitForSecondsRealtime(1f);
            Time.captureFramerate = Fps;
            try
            {
                if (!run.WavePanel.Expanded) run.WavePanel.Expand();
                yield return Record("1-new-tag", 1.5f);
                run.WavePanel.CloseTap();
                for (int i = 0; i < 40; i++) yield return null;

                yield return Record("2-battle-breathe", 1.3f);
                var pe = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                run.Hud.SettingsButton.gameObject.SetActive(true);
                UnityEngine.EventSystems.ExecuteEvents.Execute(run.Hud.SettingsButton.gameObject, pe, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
                yield return Record("3-press-hold", 0.2f);
                UnityEngine.EventSystems.ExecuteEvents.Execute(run.Hud.SettingsButton.gameObject, pe, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
                yield return Record("3-press-release", 0.35f);

                var size = ((RectTransform)run.transform).rect.size;
                boot.Flow.Run.Coins += 14;
                run.Coins.Fly(new Vector2(size.x * 0.5f, size.y * 0.4f), boot.Flow.Run.Coins - 14, 14, run.Hud);
                yield return Record("4-coins", 1.3f);

                run.ClearBanner.Show("Wave cleared!", 1.3f);
                yield return Record("5-banner", 1.4f);

                run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3, Coins = 46, Kills = 60, Leaks = 0 });
                yield return Record("6-victory", 1.8f);
                run.Result.Hide();
                for (int i = 0; i < 10; i++) yield return null;

                typeof(Bootstrap).GetProperty("JustUnlocked").SetValue(boot, 2);
                boot.Settings.Unlock(2);
                var map = Object.FindFirstObjectByType<LevelMapPanel>(FindObjectsInactive.Include);
                map.Show();
                yield return Record("7-map-unlock", 1.6f);
            }
            finally { Time.captureFramerate = 0; }
            _bot.SaveLog();
        }

        /// <summary>M56: the second round of picks — Settings shrinks away, Victory's two confetti cannons.</summary>
        [UnityTest]
        public IEnumerator CaptureRound2()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            _bot = new UiBot(540, 960, "docs/superpowers/evidence/m56-fx-ingame");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            yield return new WaitForSecondsRealtime(1f);
            if (run.WavePanel.Expanded) run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(3f);
            Time.captureFramerate = Fps;
            try
            {
                run.Hud.SettingsButton.onClick.Invoke();
                for (int i = 0; i < 15; i++) yield return null;
                run.Settings.CloseButton.onClick.Invoke();
                yield return Record("1-settings-close", 0.35f);
                run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3, Coins = 46, Kills = 60, Leaks = 0 });
                run.Result.FinishReveal();
                yield return Record("2-victory-cannons", 3.2f);
                run.Result.Hide();
                yield return Record("3-victory-close", 0.35f);
                run.Result.Show(new ResultInfo { Won = false, Title = "Defeat — reached wave 4", Wave = 4, WaveCount = 5, Coins = 12, Cause = "Boar got through" });
                for (int i = 0; i < 20; i++) yield return null;
                run.Result.Hide();
                yield return Record("4-defeat-close", 0.35f);
                run.QuitPopup.Show();
                for (int i = 0; i < 15; i++) yield return null;
                run.QuitPopup.Hide();
                yield return Record("5-quit-close", 0.35f);
                var boot = Object.FindFirstObjectByType<Bootstrap>();
                boot.Settings.Unlock(2);
                boot.PlayLevel(2);
                for (int i = 0; i < 25; i++) yield return null;
                run.KitPopup.Hide();
                yield return Record("6-kit-close", 0.35f);
            }
            finally { Time.captureFramerate = 0; }
            _bot.SaveLog();
        }

        /// <summary>The camera's picture of <paramref name="panel"/> alone, on a transparent ground (PNG with alpha).</summary>
        static void Cutout(Camera cam, RectTransform panel, string path)
        {
            var off = new System.Collections.Generic.List<Behaviour>();
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
                if (g.enabled && !g.transform.IsChildOf(panel)) { g.enabled = false; off.Add(g); }
            var sr = new System.Collections.Generic.List<Renderer>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.enabled && !(r.transform.IsChildOf(panel))) { r.enabled = false; sr.Add(r); }
            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            var (oldTarget, oldFlags, oldColor) = (cam.targetTexture, cam.clearFlags, cam.backgroundColor);
            cam.targetTexture = rt;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            cam.targetTexture = oldTarget;
            cam.clearFlags = oldFlags;
            cam.backgroundColor = oldColor;
            rt.Release();
            foreach (var b in off) b.enabled = true;
            foreach (var r in sr) r.enabled = true;
        }

        static RectTransform PanelOf(Object o) =>
            (RectTransform)o.GetType().GetField("_panel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(o);

        /// <summary>M55: each popup cut out on a transparent ground, plus the screen behind them, for the effect picker web page.</summary>
        [UnityTest]
        public IEnumerator CapturePanels()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            const string dir = "docs/superpowers/evidence/m55-popup-panels";
            System.IO.Directory.CreateDirectory(dir);
            _bot = new UiBot(1080, 1920, dir);
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            var cam = Camera.main;
            yield return new WaitForSecondsRealtime(1f);
            if (!run.WavePanel.Expanded) run.WavePanel.Expand();
            yield return new WaitForSecondsRealtime(0.6f);
            Cutout(cam, PanelOf(run.WavePanel), dir + "/wave.png");
            run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(3f); // the level banner goes too
            _bot.Screenshot("background");

            run.Hud.SettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Cutout(cam, PanelOf(run.Settings), dir + "/settings.png");
            run.Settings.CloseButton.onClick.Invoke();

            run.QuitPopup.Show();
            yield return new WaitForSecondsRealtime(0.6f);
            Cutout(cam, PanelOf(run.QuitPopup), dir + "/quit.png");
            run.QuitPopup.Hide();

            run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3, Coins = 46, Kills = 60, Leaks = 0 });
            yield return new WaitForSecondsRealtime(2f);
            Cutout(cam, PanelOf(run.Result), dir + "/victory.png");
            run.Result.Show(new ResultInfo { Won = false, Title = "Defeat — reached wave 4", Wave = 4, WaveCount = 5, Coins = 12, Cause = "Boar got through" });
            yield return new WaitForSecondsRealtime(1.2f);
            Cutout(cam, PanelOf(run.Result), dir + "/defeat.png");
            run.Result.Hide();

            boot.Settings.Unlock(2);
            boot.PlayLevel(2);
            yield return new WaitForSecondsRealtime(0.8f);
            var kit = Object.FindFirstObjectByType<KitPopup>();
            Cutout(cam, kit.Panel, dir + "/kit.png");
        }
    }
}
