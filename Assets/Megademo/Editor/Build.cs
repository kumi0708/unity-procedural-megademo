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

        /// Everything the information screen says about the build is read here from the project itself.
        static void WriteInfo(bool dev)
        {
            var nt = UnityEditor.Build.NamedBuildTarget.Standalone; int Lines(string[] f) { int n = 0; foreach (var p in f) n += File.ReadAllLines(p).Length; return n; } string[] In(string d, params string[] ext) => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(Directory.GetFiles("Assets/Megademo/" + d, "*", SearchOption.AllDirectories), p => Array.IndexOf(ext, Path.GetExtension(p)) >= 0 && !p.Replace('\\', '/').Contains("/Generated/")));
            var cs = In("Runtime", ".cs"); var sh = In("Shaders", ".shader", ".hlsl"); var co = In("ComputeShaders", ".compute"); var pk = new System.Collections.Generic.List<BuildInfo.Package>(); foreach (var p in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()) if (!p.name.StartsWith("com.unity.modules")) pk.Add(new BuildInfo.Package { name = p.name, version = p.version });
            var i = new BuildInfo { unity = Application.unityVersion, backend = PlayerSettings.GetScriptingBackend(nt).ToString().Replace("Mono2x", "Mono"), api = PlayerSettings.GetApiCompatibilityLevel(nt).ToString().Replace("NET_Standard_2_0", ".NET Standard 2.1").Replace("NET_Standard", ".NET Standard 2.1").Replace("_", " "), stripping = PlayerSettings.GetManagedStrippingLevel(nt).ToString(), target = "Windows x64", graphics = string.Join(", ", PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64)), built = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), commit = File.ReadAllText("Assets/StreamingAssets/commit.txt").Trim(), os = SystemInfo.operatingSystem, configuration = dev ? "Development" : "Release", colorSpace = PlayerSettings.colorSpace.ToString(), packages = pk.ToArray(), csFiles = cs.Length, csLines = Lines(cs), shaderFiles = sh.Length, computeFiles = co.Length, shaderLines = Lines(sh) + Lines(co), scenes = 7 };
            File.WriteAllText("Assets/StreamingAssets/" + BuildInfo.FileName, JsonUtility.ToJson(i, true));
        }
        public static void BuildWindows()
        {
            bool dev = Arg("-mdConfig", "Release") == "Development";
            string dir = Path.GetFullPath(Path.Combine("Builds", dev ? "Development" : "Release"));
            Directory.CreateDirectory(dir);
            AppIcon.Apply(); Generation.GenerateAll(); WriteInfo(dev); AssetDatabase.Refresh();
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
