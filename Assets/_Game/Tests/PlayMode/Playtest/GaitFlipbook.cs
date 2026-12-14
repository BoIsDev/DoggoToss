using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode.Playtest
{
    /// <summary>M45/M46/M48: every enemy kind walking (M48: loops cut from Flow videos), then three attacking Doggo, as a flipbook page. Explicit.</summary>
    [Explicit("evidence capture")]
    public class GaitFlipbook
    {
        const string Dir = "docs/superpowers/evidence/m48";
        const int Frames = 36, TicksPerFrame = 3, AttackShots = 9; // 20 fps of battle time, 1.8 s; then the attacks

        [UnityTest]
        public IEnumerator CaptureGaits()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Juice.ReduceMotion = false;
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, Dir);
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            var f = boot.Flow;
            f.Run.Hp = 100000;
            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            run.Paused = true;
            run.Settings.gameObject.SetActive(false); // paused for the camera, without the pause menu over the field
            // Clear what the wave sent, then line up one of each kind (the bat for comparison, it has its frames).
            const string kinds = "BRPMCQOTFIAK";
            float[] ps = { 0.18f, 0.34f, 0.50f, 0.66f };
            for (int i = 0; i < kinds.Length; i++) f.Battle.DebugPlaceEnemy(kinds[i], ps[i % 4] - (kinds[i] == 'K' ? 0.1f : 0f), i / 4);
            run.StepTicks(1);
            yield return null;

            var field = run.Battle.Rect;
            var corners = new Vector3[4];
            field.GetWorldCorners(corners);
            var lo = RectTransformUtility.WorldToScreenPoint(bot.Cam, corners[0]);
            var hi = RectTransformUtility.WorldToScreenPoint(bot.Cam, corners[2]);
            var crop = new RectInt(Mathf.Max(0, (int)lo.x), Mathf.Max(0, (int)lo.y),
                Mathf.Min(1080, (int)hi.x) - Mathf.Max(0, (int)lo.x), Mathf.Min(1920, (int)hi.y) - Mathf.Max(0, (int)lo.y));

            Directory.CreateDirectory(Dir);
            var frames = new List<string>();
            for (int n = 0; n < Frames + AttackShots; n++)
            {
                if (n == Frames)
                {
                    // M46: three walk up to Doggo and attack (the attack plays on real time, so the shots follow it).
                    f.Battle.DebugPlaceEnemy('M', 0.975f, 0);
                    f.Battle.DebugPlaceEnemy('O', 0.975f, 1);
                    f.Battle.DebugPlaceEnemy('K', 0.975f, 2);
                    for (int k = 0; k < 120 && run.Battle.DyingCount < 3; k++) run.StepTicks(1);
                }
                if (n < Frames) for (int k = 0; k < TicksPerFrame; k++) run.StepTicks(1);
                else yield return new WaitForSecondsRealtime(0.04f);
                yield return null;
                string path = bot.Screenshot($"gait-{n:00}");
                var full = new Texture2D(2, 2);
                full.LoadImage(File.ReadAllBytes(path));
                var cut = new Texture2D(crop.width, crop.height, TextureFormat.RGB24, false);
                cut.SetPixels(full.GetPixels(crop.x, crop.y, crop.width, crop.height));
                cut.Apply();
                int w = cut.width * 2 / 5, h = cut.height * 2 / 5; // half size: the page stays light enough to open anywhere
                var small = new Texture2D(w, h, TextureFormat.RGB24, false);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++) small.SetPixel(x, y, cut.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h));
                small.Apply();
                var jpg = small.EncodeToJPG(62);
                frames.Add(System.Convert.ToBase64String(jpg));
                if (n % 6 == 0 || n >= Frames) File.WriteAllBytes(Path.Combine(Dir, $"frame-{n:00}.jpg"), jpg); // a few stills to look at

                Object.Destroy(small);
                File.Delete(path);
                Object.Destroy(full);
                Object.Destroy(cut);
            }

            var html = new StringBuilder();
            html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>M48 enemy frames</title><style>")
                .Append("body{margin:0;background:#1d2a1d;color:#f3ead8;font-family:sans-serif;text-align:center}")
                .Append("img{max-width:100%;height:auto;border-radius:12px;margin-top:12px}p{margin:8px}</style></head><body>")
                .Append("<p>M48 — every enemy walks in its loop cut from a Flow video, then three attack Doggo</p><img id=\"f\"><p id=\"n\"></p><script>const F=[");
            html.Append(string.Join(",", frames.Select(b => "\"data:image/jpeg;base64," + b + "\"")));
            html.Append("];let i=0;const im=document.getElementById('f'),n=document.getElementById('n');")
                .Append("setInterval(()=>{im.src=F[i];n.textContent=(i+1)+' / '+F.length;i=(i+1)%F.length},50);</script></body></html>");
            File.WriteAllText(Path.Combine(Dir, "enemy-frames.html"), html.ToString());
            Assert.That(frames.Count, Is.EqualTo(Frames + AttackShots));
        }
    }
}
