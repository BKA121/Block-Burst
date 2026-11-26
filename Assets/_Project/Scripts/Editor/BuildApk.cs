using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BlockBurst.EditorTools
{
    public static class BuildApk
    {
        const string OutputPath = "Builds/BlockBurst.apk";

        [MenuItem("BlockBurst/Build APK", priority = 40)]
        public static void Run()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            var summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result == BuildResult.Succeeded)
            {
                var megabytes = new FileInfo(OutputPath).Length / (1024f * 1024f);
                Debug.Log("[BlockBurst] APK: " + Path.GetFullPath(OutputPath)
                          + " (" + megabytes.ToString("0.0") + " MB)");
                return;
            }

            Debug.LogError("[BlockBurst] Build APK thất bại: " + summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
