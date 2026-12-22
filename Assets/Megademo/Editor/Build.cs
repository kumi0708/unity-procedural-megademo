using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Megademo.Editor
{
    public static class Build
    {
        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }

        public static void BuildWindows()
        {
            bool dev = Arg("-mdConfig", "Release") == "Development";
            string dir = Path.GetFullPath(Path.Combine("Builds", dev ? "Development" : "Release"));
            Directory.CreateDirectory(dir);
            AppIcon.Apply(); Generation.WriteCommit(); AssetDatabase.Refresh();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Setup.ScenePath },
                locationPathName = Path.Combine(dir, "BeyondTheEditor.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = dev ? BuildOptions.Development : BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"[Build] result={s.result} errors={s.totalErrors} warnings={s.totalWarnings} size={s.totalSize} time={s.totalTime}");
            if (s.result != BuildResult.Succeeded) throw new Exception("Build failed: " + s.result);
        }
    }
}
