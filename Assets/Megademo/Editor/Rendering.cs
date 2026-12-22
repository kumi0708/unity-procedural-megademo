using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Megademo.Editor
{
    /// Unattended preview: a batch-mode Editor (with a real GPU device) that serves capture requests from .preview/.
    /// Used only to shorten iteration. Acceptance images always come from the built Player.
    [InitializeOnLoad]
    public static class Rendering
    {
        const string Dir = ".preview", Req = Dir + "/request.json", Res = Dir + "/result.json";
        [Serializable] class Request { public string command, plan, scene, quality; }
        [Serializable] class Result { public bool ok; public string message; }

        static Rendering() { if (SessionState.GetBool("md.server", false)) EditorApplication.update += Poll; }

        public static void StartPreview()
        {
            Directory.CreateDirectory(Dir); SessionState.SetBool("md.server", true);
            EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            ShaderUtil.allowAsyncCompilation = false; EditorApplication.update -= Poll; EditorApplication.update += Poll;
            Debug.Log("[Preview] server ready");
        }
        static void Done(bool ok, string msg)
        {
            SessionState.SetString("md.job", ""); File.WriteAllText(Res + ".tmp", JsonUtility.ToJson(new Result { ok = ok, message = msg })); if (File.Exists(Res)) File.Delete(Res); File.Move(Res + ".tmp", Res);
        }
        static double started;
        static void Poll()
        {
            if (EditorApplication.isPlaying)
            {
                if (Bootstrap.Finished) { int code = Bootstrap.ExitCode; Bootstrap.Finished = false; EditorApplication.isPlaying = false; Done(code == 0, $"exit={code} in {EditorApplication.timeSinceStartup - started:F1}s"); }
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string job = SessionState.GetString("md.job", "");
            if (job == "")
            {
                if (!File.Exists(Req)) return;
                job = File.ReadAllText(Req); File.Delete(Req); var r = JsonUtility.FromJson<Request>(job);
                if (r.command == "exit") { SessionState.SetBool("md.server", false); EditorApplication.Exit(0); return; }
                started = EditorApplication.timeSinceStartup; SessionState.SetString("md.job", job); SessionState.SetInt("md.phase", 0);
                Generation.GenerateShaders(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); return; // a domain reload may happen here
            }
            if (EditorUtility.scriptCompilationFailed) { Done(false, "script compilation failed, see Reports/preview.log"); return; }
            var q = JsonUtility.FromJson<Request>(job);
            try
            {
                Generation.GenerateShaders(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); // again: the generator itself may just have been recompiled
                Setup.CreateLibrary(); ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.OpenScene(Setup.ScenePath);
                var args = new System.Collections.Generic.List<string> { "--demo-quality", string.IsNullOrEmpty(q.quality) ? "High" : q.quality, "--demo-capture-plan", q.plan };
                if (!string.IsNullOrEmpty(q.scene)) { args.Add("--demo-scene"); args.Add(q.scene); args.Add("--demo-single"); }
                Bootstrap.ArgsOverride = args.ToArray(); Bootstrap.Finished = false; EditorApplication.isPlaying = true; SessionState.SetString("md.job", "running");
            }
            catch (Exception e) { Debug.LogException(e); Done(false, e.Message); }
        }
    }
}
