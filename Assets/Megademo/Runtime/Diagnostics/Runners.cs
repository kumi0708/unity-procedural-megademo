using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace Megademo
{
    /// Live counters. Values that cannot be measured stay NaN and are printed as N/A - never substituted.
    public sealed class PerfMonitor : IDisposable
    {
        ProfilerRecorder draws, tris, gc, mem; readonly FrameTiming[] ft = new FrameTiming[1]; float acc; int n; float lastGc;
        public float Fps, FrameMs; public double CpuMs = double.NaN, GpuMs = double.NaN; public float MemoryMb; public long GcBytes;
        public PerfMonitor() { draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); mem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory"); }
        public void Tick()
        {
            float dt = Time.unscaledDeltaTime; acc += dt; n++; if (acc > .25f) { Fps = n / acc; FrameMs = acc / n * 1000; acc = 0; n = 0; }
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { CpuMs = ft[0].cpuFrameTime > 0 ? ft[0].cpuFrameTime : double.NaN; GpuMs = ft[0].gpuFrameTime > 0 ? ft[0].gpuFrameTime : double.NaN; } else { CpuMs = GpuMs = double.NaN; }
            GcBytes = gc.Valid ? gc.LastValue : -1; MemoryMb = mem.Valid ? mem.LastValue / 1048576f : 0;
        }
        static string Ms(double v) => double.IsNaN(v) ? "N/A" : v.ToString("F2", CultureInfo.InvariantCulture) + " ms";
        public string Cpu => Ms(CpuMs); public string Gpu => Ms(GpuMs); public string Draws => draws.Valid && draws.LastValue > 0 ? draws.LastValue.ToString("N0") : "N/A"; public string Tris => tris.Valid && tris.LastValue > 0 ? tris.LastValue.ToString("N0") : "N/A";
        public long DrawCount => draws.Valid && draws.LastValue > 0 ? draws.LastValue : -1; public long TriCount => tris.Valid && tris.LastValue > 0 ? tris.LastValue : -1;
        public void Dispose() { draws.Dispose(); tris.Dispose(); gc.Dispose(); mem.Dispose(); }
    }

    /// Fixed camera + real-time clock. Writes per-frame CSV and per-chapter summary JSON.
    public sealed class BenchmarkRunner
    {
        readonly Bootstrap b; public BenchmarkRunner(Bootstrap b) { this.b = b; }
        [Serializable] public class Row { public string scope; public int frames; public double seconds, avgFps, low1Fps, p50, p95, p99, max, cpuMs, gpuMs, gcBytesPerFrame; public float memoryMb; }
        [Serializable] class Summary { public string engine = "Unity", unity, commit, gpu, api, quality, low1Definition = "1000 / mean(frame ms of the slowest 1% frames)"; public int width, height, loops; public double startupSeconds, warmupSeconds; public double[] chapterLoadMs; public Row[] rows; }
        struct S { public int ch; public double t, ms, cpu, gpu; public long gc, draws, tris; public int parts, inst; public float mem; }
        public IEnumerator Run(string path, double warm, double duration)
        {
            var list = new List<S>(200000); var ic = CultureInfo.InvariantCulture; b.Clock.Loop = true; double start = b.Clock.Time, w = Time.realtimeSinceStartupAsDouble + warm; bool single = b.Args.scene != null; int only = single ? Chapters.Parse(b.Args.scene) : Chapters.At(start); if (single) b.Clock.Seek(Chapters.Starts[only]);
            void Wrap() { if (single && Chapters.At(b.Clock.Time) != only) b.Clock.Seek(Chapters.Starts[only]); }
            while (Time.realtimeSinceStartupAsDouble < w) { Wrap(); yield return null; }
            b.Clock.Seek(single ? Chapters.Starts[only] : 0); GC.Collect(); for (int i = 0; i < 8; i++) yield return null; double end = Time.realtimeSinceStartupAsDouble + duration;
            while (Time.realtimeSinceStartupAsDouble < end)
            {
                yield return null; Wrap(); var p = b.Perf; var st = b.Director.Active.Stats;
                list.Add(new S { ch = b.Director.ActiveChapter, t = b.Clock.Time, ms = Time.unscaledDeltaTime * 1000.0, cpu = p.CpuMs, gpu = p.GpuMs, gc = p.GcBytes, draws = p.DrawCount, tris = st.triangles, parts = st.particles, inst = st.instances, mem = p.MemoryMb });
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path)); string N(double v) => double.IsNaN(v) || v < 0 ? "" : v.ToString("0.###", ic);
            using (var f = new StreamWriter(Path.ChangeExtension(path, ".csv"), false, new UTF8Encoding(false))) { f.WriteLine("engine,commit,run,scene,demo_time_s,frame_ms,cpu_ms,gpu_ms,triangles,draw_calls,visible_particles,visible_instances,memory_mb,width,height,quality"); foreach (var s in list) f.WriteLine($"Unity,{Bootstrap.Commit},{Path.GetFileNameWithoutExtension(path)},{Chapters.Names[s.ch]},{N(s.t)},{N(s.ms)},{N(s.cpu)},{N(s.gpu)},{N(s.tris)},{N(s.draws)},{s.parts},{s.inst},{N(s.mem)},{Screen.width},{Screen.height},{b.Context.quality.level}"); }
            var rows = new List<Row> { Agg("all", list) }; for (int c = 0; c < 7; c++) { var l = list.Where(x => x.ch == c).ToList(); if (l.Count > 10) rows.Add(Agg(Chapters.Names[c], l)); }
            File.WriteAllText(path, JsonUtility.ToJson(new Summary { unity = Application.unityVersion, commit = Bootstrap.Commit, gpu = SystemInfo.graphicsDeviceName, api = SystemInfo.graphicsDeviceType.ToString(), quality = b.Context.quality.level.ToString(), width = Screen.width, height = Screen.height, startupSeconds = b.StartupSeconds, warmupSeconds = warm, chapterLoadMs = b.Director.loadMilliseconds, loops = b.Clock.LoopCount, rows = rows.ToArray() }, true));
            foreach (var r in rows) Debug.Log($"[Bench] {r.scope} fps={r.avgFps:F1} low1={r.low1Fps:F1} p95={r.p95:F2} p99={r.p99:F2} cpu={r.cpuMs:F2} gpu={r.gpuMs:F2} gc={r.gcBytesPerFrame:F0} mem={r.memoryMb:F0}");
        }
        public static Row Aggregate(string scope, double[] ms) { var o = ms.OrderBy(x => x).ToArray(); double Q(double q) => o[Math.Min(o.Length - 1, (int)Math.Ceiling(q * o.Length) - 1 < 0 ? 0 : (int)Math.Ceiling(q * o.Length) - 1)]; int k = Math.Max(1, o.Length / 100); double sum = ms.Sum(); return new Row { scope = scope, frames = ms.Length, seconds = sum / 1000, avgFps = ms.Length * 1000 / sum, low1Fps = 1000 / o.Skip(o.Length - k).Average(), p50 = Q(.5), p95 = Q(.95), p99 = Q(.99), max = o[o.Length - 1] }; }
        static Row Agg(string scope, List<S> l) { var r = Aggregate(scope, l.Select(x => x.ms).ToArray()); double Av(IEnumerable<double> e) { var a = e.Where(x => !double.IsNaN(x)).ToArray(); return a.Length > 0 ? a.Average() : -1; } r.cpuMs = Av(l.Select(x => x.cpu)); r.gpuMs = Av(l.Select(x => x.gpu)); r.gcBytesPerFrame = l.Average(x => (double)x.gc); r.memoryMb = l.Max(x => x.mem); return r; }
    }

    /// In-player regression: every control path, every chapter, seek / pause / slow motion / loop, resource balance.
    public sealed class SmokeRunner
    {
        readonly Bootstrap b; public bool Passed { get; private set; } readonly List<string> log = new List<string>(); int fails; public SmokeRunner(Bootstrap b) { this.b = b; }
        void Check(bool ok, string what) { log.Add((ok ? "PASS " : "FAIL ") + what); if (!ok) { fails++; Debug.LogWarning("[Smoke] FAIL " + what); } }
        static IEnumerator Wait(double s) { double e = Time.realtimeSinceStartupAsDouble + s; while (Time.realtimeSinceStartupAsDouble < e) yield return null; }
        public IEnumerator Run()
        {
            var c = b.Clock; b.Audio.ResetStats();
            for (int i = 0; i < 7; i++) { int e0 = b.ErrorCount; c.Seek(Chapters.Starts[i] + .5); c.Paused = false; yield return Wait(1.4); Check(b.Director.ActiveChapter == i, "chapter jump " + Chapters.Names[i]); double t = c.Time; Check(t > Chapters.Starts[i] + .9, $"{Chapters.Names[i]} time advances"); Check(b.ErrorCount == e0, Chapters.Names[i] + " without errors"); var p = b.Context.camera.transform.position; Check(!float.IsNaN(p.x + p.y + p.z), Chapters.Names[i] + " finite camera"); }
            c.Seek(60); c.Paused = true; yield return Wait(.3); double a = c.Time; yield return Wait(.4); Check(c.Time == a, "pause holds time"); var p0 = b.Context.camera.transform.position; b.Director.cameras.SetFree(true, b.Director.cameras.Current); b.Director.cameras.Move(Vector3.forward, false, .5f, 0); yield return Wait(.1); Check((b.Context.camera.transform.position - p0).magnitude > .5f, "free camera moves while paused"); b.Director.cameras.SetFree(false, default); yield return Wait(.1); Check((b.Context.camera.transform.position - p0).magnitude < 1e-3f, "director camera returns to the same pose");
            c.Paused = false; c.SetSpeed(.25f); a = c.Time; double r0 = Time.realtimeSinceStartupAsDouble; yield return Wait(1); Check(Math.Abs((c.Time - a) / (Time.realtimeSinceStartupAsDouble - r0) - .25) < .06, "quarter speed"); c.SetSpeed(2); a = c.Time; r0 = Time.realtimeSinceStartupAsDouble; yield return Wait(1); Check(Math.Abs((c.Time - a) / (Time.realtimeSinceStartupAsDouble - r0) - 2) < .3, "double speed"); c.SetSpeed(1);
            c.Seek(120); yield return Wait(.2); c.Step(-5); Check(Math.Abs(c.Time - 115) < .5, "step back"); c.Step(5); Check(Math.Abs(c.Time - 120) < .7, "step forward"); c.SetSpeed(-1); a = c.Time; yield return Wait(.5); Check(c.Time < a, "reverse in Collapse (baked)"); c.SetSpeed(1);
            b.Hud.Visible = true; b.Hud.SetGeneration(true); for (int v = 0; v < DemoHud.ViewNames.Length; v++) { b.Context.debug.view = v; yield return Wait(.12); } b.Context.debug.view = 0; b.Hud.SetGeneration(false); b.Hud.Menu(true); yield return Wait(.1); Check(c.Paused, "menu pauses"); b.Hud.Menu(false); Check(!c.Paused, "menu resumes"); b.Hud.Visible = false;
            b.Audio.ResetStats(); c.Seek(82); yield return Wait(3); double drift = b.Audio.MaxDrift * 1000; if (!b.Audio.Mute) Check(drift < 50, $"audio drift max {drift:F1} ms < 50 ms");
            int loops = c.LoopCount; c.Loop = true; c.Seek(179.3); yield return Wait(1.4); Check(c.LoopCount == loops + 1 && c.Time < 5, "loops to the first light"); Check(b.ErrorCount == 0, "no errors logged");
            Passed = fails == 0; Directory.CreateDirectory("Reports"); File.WriteAllLines("Reports/smoke.txt", log); Debug.Log($"[Smoke] {log.Count - fails}/{log.Count} passed");
        }
    }
}
