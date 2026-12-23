using System;
using System.IO;
using UnityEngine;

namespace Megademo
{
    /// Facts about the build, recorded by the build itself (Editor/Build.cs) and shown on the information screen. Nothing here is typed in by hand.
    [Serializable]
    public sealed class BuildInfo
    {
        [Serializable] public class Package { public string name, version; }
        public string unity = "", backend = "", api = "", stripping = "", target = "", graphics = "", built = "", commit = "", os = "", configuration = "", colorSpace = "";
        public Package[] packages = new Package[0]; public int csFiles, csLines, shaderFiles, shaderLines, computeFiles, scenes, editModeTests, playModeTests;
        public const string FileName = "buildinfo.json";
        static BuildInfo current;
        public static BuildInfo Current
        {
            get
            {
                if (current != null) return current; current = new BuildInfo { unity = Application.unityVersion, commit = Bootstrap.Commit };
                try { var p = Path.Combine(Application.streamingAssetsPath, FileName); if (File.Exists(p)) JsonUtility.FromJsonOverwrite(File.ReadAllText(p), current); } catch (Exception e) { Debug.LogWarning("[Info] " + e.Message); }
                return current;
            }
        }
        public string Version(string package) { foreach (var p in packages) if (p.name == package) return p.version; return "N/A"; }
    }
}
