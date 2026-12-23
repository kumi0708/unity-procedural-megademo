using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Megademo.Editor
{
    /// Generates every derived asset (HDRP shader wrappers, score, shader index). Safe to run repeatedly.
    public static class Generation
    {
        struct LitDef { public string name, include, cull, defines; }
        static readonly LitDef[] Lits =
        {
            new LitDef { name = "Whale", include = "Whale.hlsl", cull = "Back" },
            new LitDef { name = "WhaleGen", include = "Whale.hlsl", cull = "Off", defines = "#define MD_CLIP\n    #define MD_WHALE_GEN" },
            new LitDef { name = "Fish", include = "Fish.hlsl", cull = "Off", defines = "#define MD_DOUBLESIDED" },
            new LitDef { name = "Terrain", include = "Terrain.hlsl", cull = "Back" },
            new LitDef { name = "Tree", include = "Tree.hlsl", cull = "Off", defines = "#define MD_CLIP\n    #define MD_PREPASS\n    #define MD_DOUBLESIDED" },
            new LitDef { name = "TreeCaster", include = "Tree.hlsl", cull = "Off" },
            new LitDef { name = "Undergrowth", include = "Undergrowth.hlsl", cull = "Off", defines = "#define MD_DOUBLESIDED" },
            new LitDef { name = "City", include = "City.hlsl", cull = "Back" },
            new LitDef { name = "Car", include = "Car.hlsl", cull = "Back" },
            new LitDef { name = "Walker", include = "Walker.hlsl", cull = "Back" },
            new LitDef { name = "Monolith", include = "Monolith.hlsl", cull = "Back" },
            new LitDef { name = "Debris", include = "Debris.hlsl", cull = "Back" },
            new LitDef { name = "Ship", include = "Ship.hlsl", cull = "Off", defines = "#define MD_CLIP" },
        };

        public static void GenerateAll()
        {
            GenerateShaders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            GenerateAudio();
            WriteCommit();
            Setup.ApplyHdrp(AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset>(Setup.HdrpPath));
            Setup.CreateLibrary();
            Validation.ValidateGeneratedAssets();
            Debug.Log("[Generate] complete");
        }

        /// Cut-out materials resolve their holes in HDRP's depth prepass, so the G-buffer shades each visible pixel once.
        static bool Prepass(LitDef d) => (d.defines ?? "").Contains("MD_PREPASS");

        public static void GenerateShaders()
        {
            string dir = Setup.Root + "/Shaders/Generated"; Directory.CreateDirectory(dir);
            string t = File.ReadAllText(Setup.Root + "/Shaders/LitTemplate.txt");
            foreach (var d in Lits)
            {
                string s = t.Replace("{{NAME}}", d.name).Replace("{{INCLUDE}}", d.include).Replace("{{CULL}}", d.cull).Replace("{{SHADOWCULL}}", d.cull == "Off" ? "Off" : "Back").Replace("{{DEFINES}}", d.defines ?? "").Replace("{{QUEUE}}", Prepass(d) ? "AlphaTest+0" : "Geometry+0").Replace("{{GBZ}}", Prepass(d) ? "ZTest Equal ZWrite Off" : "ZTest LEqual");
                WriteIfChanged($"{dir}/{d.name}.shader", s);
            }
        }
        public static bool WriteIfChanged(string path, string text)
        {
            if (File.Exists(path) && File.ReadAllText(path) == text) return false;
            File.WriteAllText(path, text); return true;
        }
        /// The score is deterministic, so it is rendered again only when the synthesiser source changes (or the file is missing).
        public static void GenerateAudio()
        {
            string dir = Setup.Root + "/Generated/Audio", wav = dir + "/score.wav", stamp = "Library/megademo-score.hash"; Directory.CreateDirectory(dir);
            string h = Hash128.Compute(File.ReadAllText(Setup.Root + "/Runtime/Audio/ScoreSynth.cs")).ToString(); if (File.Exists(wav) && File.Exists(stamp) && File.ReadAllText(stamp) == h) return;
            var sw = System.Diagnostics.Stopwatch.StartNew(); var pcm = ScoreSynth.Render(out float peak, out float rms); ScoreSynth.WriteWav(wav, pcm); File.WriteAllText(stamp, h);
            Debug.Log($"[Score] {pcm.Length / 2 / 48000.0:F1}s peak={peak:F3} rms={rms:F3} in {sw.Elapsed.TotalSeconds:F1}s");
            AssetDatabase.ImportAsset(wav, ImportAssetOptions.ForceSynchronousImport);
            var im = (AudioImporter)AssetImporter.GetAtPath(wav); var st = im.defaultSampleSettings;
            if (st.loadType != AudioClipLoadType.CompressedInMemory || st.preloadAudioData == false) { st.loadType = AudioClipLoadType.CompressedInMemory; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = .9f; st.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; st.preloadAudioData = true; im.forceToMono = false; im.loadInBackground = false; im.defaultSampleSettings = st; im.SaveAndReimport(); }
        }
        internal static void WriteCommit()
        {
            Directory.CreateDirectory("Assets/StreamingAssets");
            string c = "uncommitted";
            try
            {
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                string o = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(); if (p.ExitCode == 0 && o.Length > 0) c = o;
            }
            catch (System.Exception e) { Debug.LogWarning("git unavailable: " + e.Message); }
            WriteIfChanged("Assets/StreamingAssets/commit.txt", c);
        }
    }

    public static class Validation
    {
        public static void ValidateGeneratedAssets()
        {
            var problems = new List<string>();
            var lib = AssetDatabase.LoadAssetAtPath<MegademoAssets>(Setup.LibraryPath);
            if (!lib) problems.Add("missing asset library");
            else
            {
                foreach (var s in lib.shaders) { if (!s) problems.Add("missing shader reference"); else foreach (var m in ShaderUtil.GetShaderMessages(s)) if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) problems.Add($"{s.name}: {m.message} ({m.file}:{m.line})"); }
                foreach (var c in lib.computes) if (!c) problems.Add("missing compute reference"); else foreach (var m in ShaderUtil.GetComputeShaderMessages(c)) if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) problems.Add($"{c.name}: {m.message}");
            }
            if (!File.Exists(Setup.ScenePath)) problems.Add("missing bootstrap scene");
            foreach (var p in problems) Debug.LogError("[Validate] Shader error/asset problem: " + p);
            if (problems.Count > 0) throw new System.Exception("Validation failed: " + problems.Count);
            Debug.Log($"[Validate] ok shaders={lib.shaders.Length} computes={lib.computes.Length}");
        }
    }
}
