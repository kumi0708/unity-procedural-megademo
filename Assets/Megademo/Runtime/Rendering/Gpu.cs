using UnityEngine;
using UnityEngine.Rendering;

namespace Megademo
{
    /// GPU-instanced draw backed by RenderMeshIndirect. Instance data is fetched in the shader by instance id.
    public sealed class IndirectBatch : System.IDisposable
    {
        public readonly Mesh mesh; public readonly Material material; readonly GraphicsBuffer args; readonly GraphicsBuffer.IndirectDrawIndexedArgs[] cmd = new GraphicsBuffer.IndirectDrawIndexedArgs[1];
        public MaterialPropertyBlock props = new MaterialPropertyBlock(); public int Count { get; private set; } = -1;
        public Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 20000); public ShadowCastingMode shadows = ShadowCastingMode.On; public bool motion = true;
        public static bool ForceFallback;
        public static bool IndirectSupported => !ForceFallback && SystemInfo.supportsIndirectArgumentsBuffer && SystemInfo.supportsInstancing;

        public IndirectBatch(Mesh m, Material mat, int count, int first = 0)
        {
            mesh = m; material = mat; material.enableInstancing = true;
            args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size);
            props.SetInteger("_InstanceBase", first);
            SetCount(count);
        }
        public void SetCount(int n)
        {
            if (n == Count) return; Count = n;
            cmd[0] = new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = mesh.GetIndexCount(0), instanceCount = (uint)n, startIndex = mesh.GetIndexStart(0), baseVertexIndex = mesh.GetBaseVertex(0), startInstance = 0 };
            args.SetData(cmd);
        }
        public int Triangles => (int)(mesh.GetIndexCount(0) / 3) * Count;
        public void Draw()
        {
            if (Count <= 0) return;
            var rp = new RenderParams(material) { matProps = props, worldBounds = new Bounds(Vector3.zero, 2 * (new Vector3(Mathf.Abs(bounds.center.x), Mathf.Abs(bounds.center.y), Mathf.Abs(bounds.center.z)) + bounds.extents)), /* Unity uses the bounds centre as the object origin, so it must stay at zero */ shadowCastingMode = shadows, receiveShadows = true, motionVectorMode = motion ? MotionVectorGenerationMode.Object : MotionVectorGenerationMode.Camera };
            if (IndirectSupported) Graphics.RenderMeshIndirect(rp, mesh, args);
            else Graphics.RenderMeshPrimitives(rp, mesh, 0, Count);
        }
        public void Dispose() => args.Dispose();
    }

    public static class Gpu
    {
        public static void DrawMesh(Mesh mesh, Material mat, Matrix4x4 m, Bounds world, ShadowCastingMode shadows = ShadowCastingMode.On, bool motion = false, MaterialPropertyBlock props = null, Matrix4x4? prev = null, int sub = 0)
        {
            var rp = new RenderParams(mat) { matProps = props, worldBounds = world, shadowCastingMode = shadows, receiveShadows = true, motionVectorMode = motion ? MotionVectorGenerationMode.Object : MotionVectorGenerationMode.Camera };
            Graphics.RenderMesh(rp, mesh, sub, m, prev ?? m);
        }
        /// Procedural quads: the shader expands SV_VertexID/6 into camera-facing sprites.
        public static void DrawSprites(Material mat, int count, Bounds world, MaterialPropertyBlock props = null, int vertsPerSprite = 6, MeshTopology topology = MeshTopology.Triangles)
        {
            if (count <= 0) return;
            var rp = new RenderParams(mat) { matProps = props, worldBounds = world, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, motionVectorMode = MotionVectorGenerationMode.Camera };
            Graphics.RenderPrimitives(rp, topology, count * vertsPerSprite);
        }
    }

    /// Tiling noise volumes generated once by compute and bound globally.
    public sealed class NoiseTextures : System.IDisposable
    {
        public readonly RenderTexture volume, plane;
        public NoiseTextures(MegademoAssets a)
        {
            var cs = a.GetCompute("NoiseGen");
            volume = new RenderTexture(128, 128, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { dimension = TextureDimension.Tex3D, volumeDepth = 128, enableRandomWrite = true, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, useMipMap = true, autoGenerateMips = false, name = "Noise3D" };
            volume.Create();
            cs.SetTexture(0, "_Out3", volume); cs.Dispatch(0, 32, 32, 32); volume.GenerateMips();
            plane = new RenderTexture(1024, 1024, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { enableRandomWrite = true, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, useMipMap = true, autoGenerateMips = false, anisoLevel = 8, name = "Noise2D" };
            plane.Create();
            cs.SetTexture(1, "_Out2", plane); cs.Dispatch(1, 128, 128, 1); plane.GenerateMips();
            Shader.SetGlobalTexture("_Noise3D", volume); Shader.SetGlobalTexture("_Noise2D", plane);
        }
        public void Dispose() { volume.Release(); plane.Release(); Object.Destroy(volume); Object.Destroy(plane); }
    }
}
