using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo
{
    [Serializable] public class Shot { public string name; public double time; public string camera = "cinematic"; public int frames = 1; public double step = 1 / 60.0; public int every = 1; public bool screen; public int debug; public float gen = -1, a = .5f, b = .5f; }
    [Serializable] public class CapturePlan { public int width = 1920, height = 1080, settle = 40; public string output = "Reports/Captures"; public Shot[] shots; }
    [Serializable] public class ShotMeta
    {
        public string file, commit, unity, hdrp = "17.6.0", chapter, camera, quality, gpu, api; public double time; public Vector3 cameraPosition; public Quaternion cameraRotation; public float fov;
        public uint seed = Seeds.Master; public int width, height, particles, instances, triangles; public float mean, maxValue, blackFraction, clippedFraction, magentaFraction; public bool ok; public string problem;
    }

    /// Deterministic stills and frame sequences rendered by the real Player into an off-screen target.
    public sealed class CaptureController
    {
        readonly Bootstrap boot; public int failures; public readonly List<ShotMeta> done = new List<ShotMeta>();
        RenderTexture rt; Texture2D read;
        public CaptureController(Bootstrap b) { boot = b; }

        public IEnumerator Run(CapturePlan plan)
        {
            string dir = CommandLine.Out(null, plan.output); Directory.CreateDirectory(dir);
            var cam = boot.Context.camera; var clock = boot.Clock;
            rt = new RenderTexture(plan.width, plan.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Capture" }; rt.Create();
            read = new Texture2D(plan.width, plan.height, TextureFormat.RGB24, false);
            cam.targetTexture = rt; boot.ManualTime = true;
            foreach (var s in plan.shots)
            {
                boot.Director.cameras.SetFree(false, default); boot.Director.cameras.shot = string.IsNullOrEmpty(s.camera) ? "cinematic" : s.camera;
                boot.Context.debug.view = s.debug; boot.Context.debug.generationMode = s.gen >= 0; boot.Context.debug.generation = Mathf.Max(0, s.gen); boot.Context.debug.paramA = s.a; boot.Context.debug.paramB = s.b;
                clock.Paused = false; int warm = s.frames > 1 ? 12 : plan.settle; bool seq = s.frames > 1;
                clock.Seek(Math.Max(0, s.time - (seq ? warm * s.step : 0)));
                for (int i = 0; i < warm; i++) { yield return null; if (seq) clock.Nudge(s.step); }
                // A coroutine resumes after Update, so the target still holds the previous frame. This also works in batch mode, where WaitForEndOfFrame never fires.
                double shown = clock.Time;
                for (int f = 0; f <= s.frames; f++)
                {
                    double now = clock.Time; yield return null;
                    if (f > 0 && (f - 1) % Mathf.Max(1, s.every) == 0) Save(dir, seq ? $"{s.name}_{f - 1:000}" : s.name, s, rt, read, shown);
                    shown = now; if (seq) clock.Nudge(s.step);
                }
                if (s.screen) yield return Screenshot(dir, s);
            }
            boot.Context.debug.view = 0; boot.Context.debug.generationMode = false; boot.Context.debug.paramA = boot.Context.debug.paramB = .5f;
            File.WriteAllText(Path.Combine(dir, "captures.json"), JsonUtility.ToJson(new Metas { failures = failures, shots = done.ToArray() }, true));
            cam.targetTexture = null; boot.ManualTime = false; UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(read);
        }
        [Serializable] class Metas { public int failures; public ShotMeta[] shots; }

        /// Back buffer including the HUD; Player only.
        IEnumerator Screenshot(string dir, Shot s)
        {
            var cam = boot.Context.camera; cam.targetTexture = null; boot.Hud.Visible = true; boot.Hud.Tech = s.camera != "menu"; if (s.gen >= 0) boot.Hud.SetGeneration(true); if (s.camera == "menu") boot.Hud.Menu(true);
            for (int i = 0; i < 25; i++) yield return null;
            yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, s.name + "_hud.png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t);
            boot.Hud.Menu(false); boot.Hud.SetGeneration(false); boot.Hud.Visible = false; cam.targetTexture = rt;
        }

        void Save(string dir, string name, Shot s, RenderTexture rt, Texture2D read, double time)
        {
            var old = RenderTexture.active; RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); read.Apply(false); RenderTexture.active = old;
            var cam = boot.Context.camera; var st = boot.Director.Active.Stats;
            var m = new ShotMeta { file = name + ".png", commit = Bootstrap.Commit, unity = Application.unityVersion, chapter = Chapters.Names[boot.Director.ActiveChapter], camera = s.camera, quality = boot.Context.quality.level.ToString(), gpu = SystemInfo.graphicsDeviceName, api = SystemInfo.graphicsDeviceType.ToString(), time = time, cameraPosition = cam.transform.position, cameraRotation = cam.transform.rotation, fov = cam.fieldOfView, width = rt.width, height = rt.height, particles = st.particles, instances = st.instances, triangles = st.triangles };
            Analyse(read, m); if (!m.ok) failures++;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), read.EncodeToPNG());
            if (s.frames <= 1) File.WriteAllText(Path.Combine(dir, name + ".json"), JsonUtility.ToJson(m, true));
            done.Add(m);
        }
        /// Anomaly detection only; it never claims that a picture looks good.
        public static void Analyse(Texture2D t, ShotMeta m)
        {
            var p = t.GetRawTextureData<byte>(); long n = 0, black = 0, clip = 0, mag = 0; double sum = 0; int max = 0;
            for (int i = 0; i + 2 < p.Length; i += 3 * 7)
            {
                int r = p[i], g = p[i + 1], b = p[i + 2], hi = Mathf.Max(r, Mathf.Max(g, b)); n++; sum += (r + g + b) / 3.0; if (hi > max) max = hi;
                if (hi < 4) black++; if (r > 252 && g > 252 && b > 252) clip++; if (r > 200 && b > 200 && g < 40) mag++;
            }
            m.mean = (float)(sum / n / 255); m.maxValue = max / 255f; m.blackFraction = (float)black / n; m.clippedFraction = (float)clip / n; m.magentaFraction = (float)mag / n;
            m.problem = m.maxValue < 0.03f ? "black" : m.magentaFraction > 0.02f ? "magenta" : m.clippedFraction > 0.6f ? "overexposed" : null; m.ok = m.problem == null;
        }
    }
}
