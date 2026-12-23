using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo
{
    [DefaultExecutionOrder(-1000)]
    public sealed class Bootstrap : MonoBehaviour
    {
        public MegademoAssets assets;
        public static Bootstrap Instance { get; private set; }
        public DemoClock Clock { get; } = new DemoClock();
        public DemoDirector Director { get; private set; }
        public SceneContext Context { get; private set; }
        public AudioDirector Audio { get; private set; }
        public DemoHud Hud { get; private set; }
        public PerfMonitor Perf { get; private set; }
        public AppSettings Settings { get; private set; } = new AppSettings();
        /// Started by a person (no --demo-* options): title screen, saved settings. Automated runs stay deterministic.
        public bool IsApp { get; private set; }
        static bool resumeSettings;
        public CommandLine Args { get; private set; }
        public bool ManualTime { get; set; }
        public static string Commit = "unknown";
        public static string[] ArgsOverride; // used by tests and the preview runner
        public double StartupSeconds { get; private set; }
        public Exception LoadError { get; private set; }

        void Awake()
        {
            Instance = this; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            Args = CommandLine.Parse(ArgsOverride ?? Environment.GetCommandLineArgs());
            var ta = Path.Combine(Application.streamingAssetsPath, "commit.txt"); if (File.Exists(ta)) Commit = File.ReadAllText(ta).Trim();
            if (Args.errors.Count > 0) { foreach (var e in Args.errors) Debug.LogError("[Args] " + e); Quit(2); return; }
            Application.logMessageReceived += OnLog;
            StartCoroutine(Main());
        }
        int errorCount; public int ErrorCount => errorCount;
        void OnLog(string msg, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errorCount++; }

        IEnumerator Main()
        {
            IsApp = !Args.any; if (IsApp) { Settings = AppSettings.Load(); Settings.ApplyDisplay(); } Quality.TryParse(Args.quality, out var level); if (IsApp) level = (QualityLevel)Settings.quality;
            var cg = new GameObject("Camera"); cg.transform.SetParent(transform, false); cg.tag = "MainCamera";
            var cam = cg.AddComponent<Camera>(); cam.allowHDR = true; cg.AddComponent<AudioListener>();
            var hd = cg.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; hd.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High; hd.taaSharpenStrength = 0.35f; hd.allowDynamicResolution = true; cam.allowDynamicResolution = true;
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = Color.black;
            Context = new SceneContext { assets = assets, quality = Quality.Get(level), clock = Clock, camera = cam, root = transform }; float scale = float.IsNaN(Args.scale) ? Context.quality.renderScale : Args.scale; Context.quality.renderScale = scale; Quality.ApplyScale(scale);
            Director = new DemoDirector(Context); Audio = new AudioDirector(gameObject, assets.music, Args.mute);
            Perf = new PerfMonitor(); Hud = new DemoHud(this);
            Debug.Log($"[Caps] gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} vramMB={SystemInfo.graphicsMemorySize} compute={SystemInfo.supportsComputeShaders} instancing={SystemInfo.supportsInstancing} indirect={SystemInfo.supportsIndirectArgumentsBuffer} readback={SystemInfo.supportsAsyncGPUReadback} rayTracing={SystemInfo.supportsRayTracing}");
            int only = Args.single && Args.scene != null ? Chapters.Parse(Args.scene) : -1;
            var load = Director.Load(only);
            while (true)
            {
                bool more; try { more = load.MoveNext(); } catch (Exception e) { LoadError = e; Debug.LogException(e); break; }
                if (!more) break; yield return load.Current;
            }
            if (LoadError != null) { Quit(3); yield break; }
            StartupSeconds = Time.realtimeSinceStartupAsDouble;
            Debug.Log($"[Boot] ready in {StartupSeconds:F2}s gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} chapters(ms)={string.Join(",", Array.ConvertAll(Director.loadMilliseconds, x => x.ToString("F0")))}");
            // Draw every kind of view once behind the loading screen: pipeline states are created here, not during the film.
            if (only < 0 && !(Args.capture != null || Args.capturePlan != null)) foreach (double t in new[] { 3, 9, 15, 23, 27.8, 34, 43, 47.5, 55, 72, 84, 105, 112, 117, 133, 145, 158, 168, 173, 178 }) { Clock.Seek(t); Director.Frame(); yield return null; Director.Frame(); yield return null; }
            Clock.Loop = !Args.noLoop; Director.cameras.shot = Args.camera;
            if (!double.IsNaN(Args.time)) Clock.Seek(Args.time); else if (Args.scene != null) Clock.Seek(Chapters.Starts[Chapters.Parse(Args.scene)]); else Clock.Seek(0);
            Clock.Paused = Args.paused; Hud.Visible = Args.hud;
            Audio.Volume = IsApp ? Settings.volume : 1; Hud.LoadingDone(); Running = true;
            if (IsApp) { Hud.Interactive = true; Hud.ShowTitle(); if (resumeSettings) { resumeSettings = false; Hud.Open(UiScreen.Settings); } yield break; }
            if (Args.uiPlan != null) { var u = new UiShots(this); yield return u.Run(Args.uiPlan); Status("ui", errorCount == 0 && u.Passed); Quit(errorCount == 0 && u.Passed ? 0 : 8); yield break; }

            if (Args.capturePlan != null || Args.capture != null)
            {
                Audio.Mute = true;
                CapturePlan plan;
                if (Args.capturePlan != null) plan = JsonUtility.FromJson<CapturePlan>(File.ReadAllText(Args.capturePlan));
                else plan = new CapturePlan { width = Screen.width, height = Screen.height, output = Path.GetDirectoryName(Args.capture), shots = new[] { new Shot { name = Path.GetFileNameWithoutExtension(Args.capture), time = Clock.Time, camera = Args.camera } } };
                var cap = new CaptureController(this); yield return cap.Run(plan);
                Debug.Log($"[Capture] shots={cap.done.Count} anomalies={cap.failures} errors={errorCount}");
                Status("capture", cap.failures == 0 && errorCount == 0);
                Quit(cap.failures == 0 && errorCount == 0 ? 0 : 4); yield break;
            }
            if (Args.benchmark != null) { var b = new BenchmarkRunner(this); yield return b.Run(Args.benchmark, Args.warmup, Args.duration); Status("benchmark", errorCount == 0); Quit(errorCount == 0 ? 0 : 5); yield break; }
            if (Args.smoke) { var s = new SmokeRunner(this); yield return s.Run(); Status("smoke", s.Passed); Quit(s.Passed ? 0 : 6); yield break; }
            if (Args.autoExit) { double end = Time.realtimeSinceStartupAsDouble + Args.duration; while (Time.realtimeSinceStartupAsDouble < end && !Clock.Ended) yield return null; Status("run", errorCount == 0); Quit(errorCount == 0 ? 0 : 7); }
        }
        public bool Running { get; private set; }

        void Update()
        {
            if (!Running) { Hud?.UpdateLoading(); return; }
            if (!ManualTime) { DemoInput.Update(this); Clock.Tick(Time.unscaledDeltaTime > 0.25f ? 0.25 : Time.unscaledDeltaTime); Audio.Sync(Clock); }
            Context.flashScale = Settings.reduceFlashes ? .25f : 1; Perf.Tick(); Director.Frame(); Hud.Update();
        }
        [Serializable] class StatusFile { public string mode; public bool ok; public int errors; public string commit, unity; public double time; }
        void Status(string mode, bool ok)
        {
            Directory.CreateDirectory("Reports");
            File.WriteAllText("Reports/player-status.json", JsonUtility.ToJson(new StatusFile { mode = mode, ok = ok, errors = errorCount, commit = Commit, unity = Application.unityVersion, time = Clock.Time }, true));
        }
        /// Reload with the saved settings (used when the quality level changes).
        public void Restart() { resumeSettings = true; Running = false; UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex); }
        public static void Quit(int code)
        {
#if UNITY_EDITOR
            Debug.Log("[Boot] quit " + code); ExitCode = code; Finished = true;
#else
            Application.Quit(code);
#endif
        }
        public static int ExitCode; public static bool Finished;
        void OnDestroy() { Application.logMessageReceived -= OnLog; Hud?.Dispose(); Perf?.Dispose(); Audio?.Dispose(); Director?.Dispose(); if (Instance == this) Instance = null; }
    }
}
