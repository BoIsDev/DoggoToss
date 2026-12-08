using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DoggoToss.Editor
{
    /// <summary>
    /// Batch builds into Builds/ (git-ignored):
    /// Unity -batchmode -quit -projectPath . -executeMethod DoggoToss.Editor.BuildTool.AndroidDev
    /// AndroidDev = development + profiler (M5b device profiling); AndroidRelease; ExportIos = Xcode project.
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

        static void Build(BuildTarget target, string path, BuildOptions options)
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
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
