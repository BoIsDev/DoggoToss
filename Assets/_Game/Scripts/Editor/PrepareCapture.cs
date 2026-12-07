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
        }

        public static void Capture(string outPath, int width, int height)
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

            Object.FindFirstObjectByType<Bootstrap>().NewRun();
            Canvas.ForceUpdateCanvases();
            Object.FindFirstObjectByType<PrepareScreen>().Relayout();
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
