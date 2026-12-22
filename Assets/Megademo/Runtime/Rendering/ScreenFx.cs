using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo
{
    /// One full-screen draw. scale<1 renders `pass` into a reduced buffer and composites with `composite`.
    public sealed class Fx
    {
        public Material material; public int pass; public float scale = 1; public int composite = -1; public bool enabled = true;
        public bool depthTarget;
    }

    /// Schedules the chapters' ray-marched / compositing shaders inside HDRP's frame.
    public sealed class ScreenFx : System.IDisposable
    {
        public readonly List<Fx> early = new List<Fx>();  // after depth+normal: may write depth
        public readonly List<Fx> world = new List<Fx>();  // before transparents
        public readonly List<Fx> post = new List<Fx>();   // before post processing
        readonly GameObject go;

        public ScreenFx(Transform parent)
        {
            go = new GameObject("ScreenFx"); go.transform.SetParent(parent, false);
            Wire(CustomPassInjectionPoint.BeforeRendering, true, 100); Wire(CustomPassInjectionPoint.AfterOpaqueDepthAndNormal, false, 100);
            Add(CustomPassInjectionPoint.AfterOpaqueDepthAndNormal, early, "Megademo Early");
            Add(CustomPassInjectionPoint.BeforeTransparent, world, "Megademo World");
            Add(CustomPassInjectionPoint.BeforePostProcess, post, "Megademo Post");
        }
        void Add(CustomPassInjectionPoint p, List<Fx> list, string name)
        {
            var v = go.AddComponent<CustomPassVolume>();
            v.isGlobal = true; v.injectionPoint = p;
            v.customPasses.Add(new FxPass { list = list, name = name, targetColorBuffer = CustomPass.TargetBuffer.Camera, targetDepthBuffer = CustomPass.TargetBuffer.Camera, clearFlags = ClearFlag.None });
        }
        /// Debug view: the rasteriser itself draws the opaque geometry as lines between the two injection points.
        public static bool Wireframe;
        void Wire(CustomPassInjectionPoint p, bool on, float priority) { var v = go.AddComponent<CustomPassVolume>(); v.isGlobal = true; v.injectionPoint = p; v.priority = priority; v.customPasses.Add(new WirePass { on = on, name = on ? "Wireframe on" : "Wireframe off", targetColorBuffer = CustomPass.TargetBuffer.None, targetDepthBuffer = CustomPass.TargetBuffer.None, clearFlags = ClearFlag.None }); }
        sealed class WirePass : CustomPass { public bool on; protected override void Execute(CustomPassContext c) { if (Wireframe) c.cmd.SetWireframe(on); } }
        public void Clear() { early.Clear(); world.Clear(); post.Clear(); }
        public void Dispose() { Clear(); if (go) Object.Destroy(go); }

        sealed class FxPass : CustomPass
        {
            public List<Fx> list;
            readonly Dictionary<int, RTHandle> reduced = new Dictionary<int, RTHandle>();
            static readonly int FxTex = Shader.PropertyToID("_FxTex"), FxSize = Shader.PropertyToID("_FxSize"), FxTexScale = Shader.PropertyToID("_FxTexScale");
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

            RTHandle Reduced(float s)
            {
                int k = Mathf.RoundToInt(s * 100);
                if (!reduced.TryGetValue(k, out var h))
                    reduced[k] = h = RTHandles.Alloc(Vector2.one * s, TextureXR.slices, dimension: TextureXR.dimension, colorFormat: GraphicsFormat.R16G16B16A16_SFloat, filterMode: FilterMode.Bilinear, wrapMode: TextureWrapMode.Clamp, useDynamicScale: true, name: "MegademoFx" + k);
                return h;
            }
            protected override void Execute(CustomPassContext c)
            {
                if (list == null || list.Count == 0) return;
                float w = c.hdCamera.actualWidth, h = c.hdCamera.actualHeight;
                foreach (var f in list)
                {
                    if (!f.enabled || !f.material) continue;
                    block.Clear();
                    if (f.scale < 0.999f)
                    {
                        var rt = Reduced(f.scale);
                        CoreUtils.SetRenderTarget(c.cmd, rt, ClearFlag.None);
                        var vp = rt.GetScaledSize(new Vector2Int((int)w, (int)h));
                        block.SetVector(FxSize, new Vector4(vp.x, vp.y, 1f / vp.x, 1f / vp.y));
                        CoreUtils.DrawFullScreen(c.cmd, f.material, block, f.pass);
                        block.SetTexture(FxTex, rt);
                        block.SetVector(FxTexScale, new Vector4((float)vp.x / rt.rt.width, (float)vp.y / rt.rt.height, 1f / rt.rt.width, 1f / rt.rt.height));
                        block.SetVector(FxSize, new Vector4(w, h, 1 / w, 1 / h));
                        CoreUtils.SetRenderTarget(c.cmd, c.cameraColorBuffer, c.cameraDepthBuffer, ClearFlag.None);
                        CoreUtils.DrawFullScreen(c.cmd, f.material, block, f.composite);
                    }
                    else
                    {
                        block.SetVector(FxSize, new Vector4(w, h, 1 / w, 1 / h));
                        CoreUtils.SetRenderTarget(c.cmd, c.cameraColorBuffer, c.cameraDepthBuffer, ClearFlag.None);
                        CoreUtils.DrawFullScreen(c.cmd, f.material, block, f.pass);
                    }
                }
            }
            protected override void Cleanup() { foreach (var h in reduced.Values) h.Release(); reduced.Clear(); }
        }
    }
}
