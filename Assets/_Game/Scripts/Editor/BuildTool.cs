using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DoggoToss.Editor
{
    /// <summary>
    /// Batch builds into Builds/ (git-ignored):
    /// Unity -batchmode -quit -projectPath . -executeMethod DoggoToss.Editor.BuildTool.AndroidDev
    /// AndroidDev = development + profiler (M5b device profiling); AndroidRelease; ExportIos = Xcode project;
    /// WindowsDev = Builds/Windows/DoggoToss.exe, MacDev = Builds/Mac/DoggoToss.app for playtesting on a desktop.
    /// </summary>
    public static class BuildTool
    {
        public const string OutputDir = "Builds";

        static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        public static void AndroidDev() =>
            Build(BuildTarget.Android, $"{OutputDir}/Android/DoggoToss-dev.apk", BuildOptions.Development | BuildOptions.ConnectWithProfiler);

        public static void AndroidRelease() =>
            Build(BuildTarget.Android, $"{OutputDir}/Android/DoggoToss.apk", BuildOptions.None);

        /// <summary>Xcode project only: compiling/signing needs Xcode (M5b).</summary>
        public static void ExportIos() =>
            Build(BuildTarget.iOS, $"{OutputDir}/iOS", BuildOptions.None);

        /// <summary>
        /// Windows playtest build (dev: speed buttons, logs). Buildable from a Mac with "Windows Build Support (Mono)":
        /// IL2CPP for Windows only builds on Windows. Portrait window 540×960, resizable; the player settings it
        /// changes are put back afterwards so other standalone runs (player GC gate) are unaffected.
        /// </summary>
        public static void WindowsDev() => DesktopDev(BuildTarget.StandaloneWindows64, $"{OutputDir}/Windows/DoggoToss.exe");

        /// <summary>Same portrait playtest build for macOS: Builds/Mac/DoggoToss.app.</summary>
        public static void MacDev() => DesktopDev(BuildTarget.StandaloneOSX, $"{OutputDir}/Mac/DoggoToss.app");

        static void DesktopDev(BuildTarget target, string path)
        {
            var standalone = NamedBuildTarget.Standalone;
            var backend = PlayerSettings.GetScriptingBackend(standalone);
            var mode = PlayerSettings.fullScreenMode;
            int w = PlayerSettings.defaultScreenWidth, h = PlayerSettings.defaultScreenHeight;
            bool resizable = PlayerSettings.resizableWindow;
            try
            {
                PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.Mono2x);
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 540;
                PlayerSettings.defaultScreenHeight = 960;
                PlayerSettings.resizableWindow = true;
                Build(target, path, BuildOptions.Development, exit: false);
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(standalone, backend);
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.defaultScreenWidth = w;
                PlayerSettings.defaultScreenHeight = h;
                PlayerSettings.resizableWindow = resizable;
                AssetDatabase.SaveAssets();
            }
            if (Application.isBatchMode) EditorApplication.Exit(_lastResult == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildResult _lastResult;

        static void Build(BuildTarget target, string path, BuildOptions options, bool exit = true)
        {
            BuildConfig.Apply();
            AtlasBuilder.Build();
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? OutputDir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes, locationPathName = path, target = target, options = options,
            });
            var s = report.summary;
            Debug.Log($"[BuildTool] {target} {s.result}: {path} {s.totalSize / (1024f * 1024f):0.0} MB in {s.totalTime.TotalSeconds:0}s, {s.totalErrors} errors");
            _lastResult = s.result;
            if (exit && Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
