using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SeatSeven.EditorTools
{
    /// <summary>Menu items for Seat No.7: build the jam submission and check that every station can be solved.</summary>
    public static class SeatTools
    {
        const string OutputFolder = "Builds/WebGL";
        const string ProductName = "Seat No.7";
        const int ViewWidth = 1280;
        const int ViewHeight = 720;

        [MenuItem("Tools/Seat No.7/Build WebGL")]
        public static void BuildWebGL()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.defaultWebScreenWidth = ViewWidth;
            PlayerSettings.defaultWebScreenHeight = ViewHeight;
            PlayerSettings.runInBackground = true;
            // Gzip with the fallback runs on any host, with or without the right compression headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            KeepLinearFog();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/SampleScene.unity" };

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            Debug.Log($"SEAT7 WEB BUILD {summary.result}: {summary.totalSize / (1024 * 1024)} MB in " +
                      $"{summary.totalTime.TotalMinutes:0.0} minutes, {summary.totalErrors} errors");
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// The game turns fog on at runtime, but the sample scene has it off, so automatic stripping
        /// would drop the fog shaders from the build. Keep linear fog explicitly.
        /// </summary>
        static void KeepLinearFog()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            if (asset == null) return;
            var settings = new SerializedObject(asset);
            var stripping = settings.FindProperty("m_FogStripping");
            var linear = settings.FindProperty("m_FogKeepLinear");
            if (stripping == null || linear == null) return;
            stripping.intValue = 1;
            linear.boolValue = true;
            settings.ApplyModifiedProperties();
        }

        [MenuItem("Tools/Seat No.7/Check Levels")]
        public static void CheckLevels()
        {
            bool ok = true;
            foreach (var level in Levels.All)
            {
                var result = Solver.Solve(level);
                bool startSafe = Journey.Run(level, level.StartLayout()).Safe;
                string line = $"{level.Id}: best {result.SafeMoves} safe / {result.PerfectMoves} perfect moves, " +
                              $"{result.SafeLayouts} safe and {result.PerfectLayouts} perfect of {result.AllLayouts} layouts";
                if (result.SafeMoves < 0 || startSafe)
                {
                    ok = false;
                    Debug.LogError("SEAT7 LEVEL PROBLEM " + line + (startSafe ? " (already safe at the start)" : " (unsolvable)"));
                }
                else Debug.Log("SEAT7 " + line);
            }
            Debug.Log(ok ? "SEAT7 LEVELS OK" : "SEAT7 LEVELS HAVE PROBLEMS");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
