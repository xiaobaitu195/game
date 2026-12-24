using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Qingming.Editor
{
    /// <summary>Android APK 一键构建。本地菜单用，也供云端 CI 通过 -executeMethod 调用。</summary>
    public static class QingmingAndroidBuild
    {
        private const string DefaultOutput = "build/Qingming.apk";

        [MenuItem("青冥/P1-A/打包 Android APK")]
        public static void BuildApkFromMenu()
        {
            Build(DefaultOutput);
            EditorUtility.RevealInFinder(DefaultOutput);
        }

        /// <summary>CI 入口：Unity -batchmode -quit -executeMethod Qingming.Editor.QingmingAndroidBuild.BuildFromCli</summary>
        public static void BuildFromCli()
        {
            string output = Environment.GetEnvironmentVariable("QINGMING_APK_PATH");
            if (string.IsNullOrEmpty(output))
            {
                output = DefaultOutput;
            }
            Build(output);
        }

        private static void Build(string outputPath)
        {
            QingmingProjectSetup.ConfigureProject();

            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { QingmingProjectSetup.ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Android build failed: {summary.result}, errors={summary.totalErrors}, output={outputPath}");
            }

            Debug.Log($"[青冥构建] APK OK -> {Path.GetFullPath(outputPath)}，" +
                      $"大小 {summary.totalSize / (1024f * 1024f):F1} MB，耗时 {summary.totalTime.TotalSeconds:F0}s");
        }
    }
}
