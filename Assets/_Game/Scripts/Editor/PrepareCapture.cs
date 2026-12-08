using System.IO;
using DoggoToss.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Editor
{
    /// <summary>
    /// Renders the Prepare scene (edit mode) to a PNG for visual evidence without opening the Game view.
    /// Run: -executeMethod DoggoToss.Editor.PrepareCapture.CaptureDefault
    /// </summary>
    public static class PrepareCapture
    {
        public static void CaptureDefault()
        {
            Capture("docs/superpowers/evidence/m1-prepare-1080x1920.png", 1080, 1920);
            Capture("docs/superpowers/evidence/m1-prepare-1170x2532.png", 1170, 2532);
            Capture("docs/superpowers/evidence/m1-prepare-buff-detail.png", 1080, 1920, BuffAndDetailScenario);
            Capture("docs/superpowers/evidence/m1-prepare-tablet-1536x2048.png", 1536, 2048, BuffAndDetailScenario);
            Capture("docs/superpowers/evidence/m3b-prepare-1080x1920.png", 1080, 1920);
            Capture("docs/superpowers/evidence/m3b-shop-detail-1080x1920.png", 1080, 1920, ShopDetailScenario);
            Capture("docs/superpowers/evidence/m3b-prepare-tablet-1536x2048.png", 1536, 2048);
            Capture("docs/superpowers/evidence/m2-battle-1080x1920.png", 1080, 1920, BattleScenario);
        }

        static void ShopDetailScenario(Bootstrap boot, PrepareScreen screen) =>
            screen.Detail.ShowShopCard(boot.Flow.Shop, 2);

        /// <summary>Starter bag + Water and Frisbee, ~9.3 s into wave 1 (first throws in flight).</summary>
        static void BattleScenario(Bootstrap boot, PrepareScreen screen)
        {
            var flow = boot.Flow;
            flow.Inventory.MoveToBag(flow.Run.Stash.Get(0).Uid, new DoggoToss.Core.Cell(3, 0));
            var frisbee = flow.Inventory.AddToStash(flow.Balance.Item("frisbee"));
            flow.Inventory.MoveToBag(frisbee.Uid, new DoggoToss.Core.Cell(0, 2));
            flow.StartBattle();
            screen.GetComponent<RunScreen>().StepTicks(60 * 9 + 20);
        }

        /// <summary>Biscuit under Tennis (buff outline), a merged Tennis L2, and Tennis' detail panel open.</summary>
        static void BuffAndDetailScenario(Bootstrap boot, PrepareScreen screen)
        {
            var svc = boot.Service;
            var run = boot.Run;
            var biscuit = svc.AddToStash(run.Balance.Item("bone-biscuit"));
            svc.MoveToBag(biscuit.Uid, new DoggoToss.Core.Cell(2, 1));
            var extra = svc.AddToStash(run.Balance.Item("tennis-ball"));
            int tennis = System.Linq.Enumerable.First(run.Bag.Items, i => i.Def.Id == "tennis-ball").Uid;
            svc.Merge(extra.Uid, tennis);
            svc.AddToStash(run.Balance.Item("frisbee"));
            screen.Detail.Show(tennis);
        }

        public static void Capture(string outPath, int width, int height,
            System.Action<Bootstrap, PrepareScreen> scenario = null)
        {
            EditorSceneManager.OpenScene(PrepareSceneBuilder.ScenePath);
            var cam = Camera.main;
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;

            var canvas = Object.FindFirstObjectByType<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            float logW = Mathf.Log(width / scaler.referenceResolution.x, 2);
            float logH = Mathf.Log(height / scaler.referenceResolution.y, 2);
            float scale = Mathf.Pow(2, Mathf.Lerp(logW, logH, scaler.matchWidthOrHeight));
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            var canvasRt = (RectTransform)canvas.transform;
            canvasRt.sizeDelta = new Vector2(width / scale, height / scale);
            canvas.scaleFactor = scale;

            var boot = Object.FindFirstObjectByType<Bootstrap>();
            boot.NewRun();
            Canvas.ForceUpdateCanvases();
            var screen = Object.FindFirstObjectByType<PrepareScreen>();
            screen.Relayout();
            scenario?.Invoke(boot, screen);
            // Edit mode never ticks the Tweener: land every slide/pop where it is going before taking the picture.
            Object.FindFirstObjectByType<Tweener>()?.CompleteAll();
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            cam.targetTexture = null;
            Debug.Log($"[PrepareCapture] wrote {outPath}");
        }
    }
}
