using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Megademo
{
    public struct CameraPose
    {
        public Vector3 position, target; public float roll, fov;
        public CameraPose(Vector3 p, Vector3 t, float fov = 50, float roll = 0) { position = p; target = t; this.fov = fov; this.roll = roll; }
        public Quaternion Rotation
        {
            get
            {
                var f = target - position; if (f.sqrMagnitude < 1e-10f) f = Vector3.forward;
                return Quaternion.LookRotation(f, Mathf.Abs(f.normalized.y) > 0.9995f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, roll);
            }
        }
    }

    /// Everything global a chapter may drive. Reset to defaults every frame, so no chapter leaks state.
    public struct Look
    {
        public Color skyTop, skyMid, skyBottom; public float ambient;
        public Vector3 sunDir; public Color sunColor; public float sunLux; public bool sunShadows; public float shadowDistance;
        public RenderTexture sunCookie; public float sunCookieSize;
        public bool fog; public float fogDistance, fogBase, fogTop, fogMax; public Color fogColor; public bool volumetric; public float fogAnisotropy;
        public float exposure, contrast, saturation, bloom, bloomThreshold, bloomScatter, vignette, chromatic, grain; public Color filter, bloomTint;
        public float temperature;
        public bool ssr, ssao; public float ssaoIntensity;
        public float dofFocus, dofRange; public float motionBlur;
        public Color flash; public float flashAmount;
        public float near, far;
        public static Look Default => new Look
        {
            skyTop = Color.black, skyMid = Color.black, skyBottom = Color.black, ambient = 1,
            sunDir = new Vector3(0.3f, 0.8f, 0.2f), sunColor = Color.white, sunLux = 0, sunShadows = false, shadowDistance = 100, sunCookieSize = 20,
            fogDistance = 400, fogTop = 100, fogMax = 5000, fogColor = Color.black,
            exposure = 0, contrast = 0, saturation = 0, bloom = 0.25f, bloomThreshold = 0, bloomScatter = 0.7f, vignette = 0.25f, filter = Color.white, bloomTint = Color.white,
            ssaoIntensity = 1, near = 0.1f, far = 5000
        };
    }

    public struct SceneStats { public int particles, instances, triangles; }

    /// Life cycle: Initialize -> (Enter -> Evaluate* -> Exit)* -> Dispose. Evaluate is a pure function of demo time.
    public interface IDemoScene : IDisposable
    {
        int Chapter { get; }
        IEnumerator Initialize(SceneContext context);
        void Enter();
        void Exit();
        void Evaluate(double demoTime);
        void Seek(double demoTime);
        CameraPose GetCamera(string name, double demoTime);
        IReadOnlyList<string> CameraNames { get; }
        SceneStats Stats { get; }
        float FreeSpeed { get; }   // metres per second
        float FreeRange { get; }   // free camera stays within this distance of the origin
        Vector3 ClampFree(Vector3 p); // keeps the free camera out of the ground
    }

    public sealed class SceneContext
    {
        public MegademoAssets assets;
        public Quality quality;
        public DemoClock clock;
        public ScreenFx fx;
        public Look look;
        public Camera camera;
        public CameraPose pose;     // pose used this frame
        public Transform root;
        public DebugOptions debug = new DebugOptions();
        public double evaluatedTime;
        public double previousTime;
        public float flashScale = 1; // accessibility: < 1 softens white transitions
    }

    public sealed class DebugOptions
    {
        public int view;        // 0 off, 1 normal, 2 uv, 3 part/lod, 4 depth, 5 wireframe, 6 bounds
        public float generation = 1; // 0..1 construction progress shown in Generation mode
        public bool generationMode;
        public float paramA = .5f, paramB = .5f; // chapter specific preview sliders
        /// Offsets in -1..1, always zero outside generation mode so the film never changes.
        public float A => generationMode ? paramA * 2 - 1 : 0; public float B => generationMode ? paramB * 2 - 1 : 0;
    }

    public abstract class DemoScene : IDemoScene
    {
        protected SceneContext ctx;
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly List<GraphicsBuffer> buffers = new List<GraphicsBuffer>();
        protected SceneStats stats;
        bool initialized, disposed;

        public abstract int Chapter { get; }
        public virtual IReadOnlyList<string> CameraNames => new[] { "cinematic" };
        public SceneStats Stats => stats;
        public virtual float FreeSpeed => 8;
        public virtual float FreeRange => 200;
        public virtual Vector3 ClampFree(Vector3 p) => p;
        public bool Active { get; private set; }

        public IEnumerator Initialize(SceneContext c)
        {
            if (initialized) yield break;
            initialized = true; ctx = c;
            var e = Build();
            while (!disposed && e.MoveNext()) yield return e.Current;
        }
        protected abstract IEnumerator Build();
        public virtual void Enter() { Active = true; }
        public virtual void Exit() { Active = false; }
        public abstract void Evaluate(double t);
        public virtual void Seek(double t) { }
        public abstract CameraPose GetCamera(string name, double t);

        protected T Own<T>(T o) where T : UnityEngine.Object { owned.Add(o); return o; }
        protected Material Mat(string shader) => Own(ctx.assets.NewMaterial(shader));
        protected GraphicsBuffer Own(GraphicsBuffer b) { buffers.Add(b); return b; }
        protected GraphicsBuffer Buffer<T>(T[] data) where T : struct
        {
            var b = Own(new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(1, data.Length), System.Runtime.InteropServices.Marshal.SizeOf<T>()));
            if (data.Length > 0) b.SetData(data);
            return b;
        }
        public virtual void Dispose()
        {
            if (disposed) return;
            disposed = true; Active = false;
            foreach (var b in buffers) b.Dispose();
            foreach (var o in owned) if (o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
            buffers.Clear(); owned.Clear();
        }
        public int LiveBuffers => buffers.Count;
    }
}
