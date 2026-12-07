using System.Linq;
using DoggoToss.Data;
using DoggoToss.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DoggoToss.Editor
{
    /// <summary>
    /// Generates Assets/_Game/Scenes/Prepare.unity (camera, event system, canvas, bootstrap). The UI itself is
    /// built at runtime by PrepareScreen. Idempotent: regenerates the scene from scratch.
    /// Run: menu DoggoToss/Build Prepare Scene, or -executeMethod DoggoToss.Editor.PrepareSceneBuilder.Build
    /// </summary>
    public static class PrepareSceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Prepare.unity";

        [MenuItem("DoggoToss/Build Prepare Scene")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ItemPalette.Background;
            camGo.transform.position = new Vector3(0, 0, -10);

            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var stage = UiFactory.Rect("Stage", canvasGo.transform);
            UiFactory.Stretch(stage);
            stage.gameObject.AddComponent<SafeAreaFitter>();
            var screen = stage.gameObject.AddComponent<PrepareScreen>();
            stage.gameObject.AddComponent<DragController>();
            stage.gameObject.AddComponent<RunScreen>();
            stage.gameObject.AddComponent<AudioPlayer>();
            stage.gameObject.AddComponent<Tweener>();

            var boot = canvasGo.AddComponent<Bootstrap>();
            var so = new SerializedObject(boot);
            so.FindProperty("config").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BalanceConfigSO>(DataImporter.ConfigPath);
            so.FindProperty("screen").objectReferenceValue = screen;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
        }
    }
}
