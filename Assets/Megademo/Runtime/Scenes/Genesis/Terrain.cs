using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Megademo
{
    /// 4 km height field: domain-warped ridged noise, carved valley, coast, then droplet erosion.
    public sealed class TerrainField : IDisposable
    {
        public const int Sim = 1024, Res = 2048; public const float Size = 4096f;
        public NativeArray<float> height; public Texture2D heightTex, normalTex; NativeArray<float> flow; public int stage;

        public static float ValleyX(float z) => 240f * math.sin(z * .0016f + .5f) + 90f * math.sin(z * .0041f);

        [BurstCompile(FloatMode = FloatMode.Fast)] struct BaseJob : IJobParallelFor
        {
            [WriteOnly] public NativeArray<float> h; public float ridge;
            public void Execute(int i)
            {
                float2 p = new float2(i % Sim + .5f, i / Sim + .5f) * (Size / Sim) - Size / 2; float vx = 240f * math.sin(p.y * .0016f + .5f) + 90f * math.sin(p.y * .0041f);
                float coast = 760 + 190 * noise.snoise(p * .0011f + 3) + 60 * noise.snoise(p * .0043f + 9); float d = coast - p.y; float ax = math.abs(p.x - vx);
                float side = math.smoothstep(260, 1250, ax); float inland = math.smoothstep(60, 1500, d);
                float2 w = p + 130 * new float2(noise.snoise(p * .0016f + 11), noise.snoise(p * .0016f + 27));
                float amp = 1, freq = .00105f, sum = 0, prev = 1, tot = 0;
                for (int o = 0; o < 7; o++) { float n = 1 - math.abs(noise.snoise(w * freq + o * 17.3f)); n *= n; sum += n * amp * prev; tot += amp; prev = math.saturate(n * 1.35f); amp *= .5f; freq *= 2.03f; w = math.mul(new float2x2(.8f, -.6f, .6f, .8f), w); }
                float ridged = sum / tot; float smooth = .5f + .5f * (noise.snoise(p * .0013f + 5) * .6f + noise.snoise(p * .0031f + 8) * .3f + noise.snoise(p * .008f) * .1f);
                float m = math.lerp(smooth * .55f, ridged, ridge); float valley = .05f + .95f * math.smoothstep(40, 620, ax);
                float land = 5 + math.max(d, 0) * .020f + 74 * smooth * math.smoothstep(20, 420, d) * (.25f + .75f * valley) + (930 * m * m + 260 * m) * math.max(inland * valley, side * .42f * math.smoothstep(-40, 260, d));
                float sea = -92 * (1 - math.exp(math.min(d, 0) / 330)) + 3; float k = math.smoothstep(-70, 70, d); h[i] = math.lerp(sea, land, k);
            }
        }
        [BurstCompile(FloatMode = FloatMode.Fast)] struct ErodeJob : IJob
        {
            public NativeArray<float> h, flow; public int drops; public uint seed;
            public void Execute()
            {
                var r = new Unity.Mathematics.Random(seed); const int N = Sim; const float cell = Size / Sim; const int R = 3; var off = new NativeList<int>(64, Allocator.Temp); var wt = new NativeList<float>(64, Allocator.Temp); float ws = 0;
                for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) { float w = R - math.sqrt(x * x + y * y); if (w > 0) { off.Add(y * N + x); wt.Add(w); ws += w; } } for (int i = 0; i < wt.Length; i++) wt[i] /= ws;
                for (int k = 0; k < drops; k++)
                {
                    float2 p = r.NextFloat2(new float2(5), new float2(N - 6)); float2 dir = 0; float speed = 1, water = 1, sed = 0;
                    for (int life = 0; life < 56; life++)
                    {
                        int2 c = (int2)p; float2 f = p - c; int i = c.y * N + c.x; float a = h[i], b = h[i + 1], e = h[i + N], g = h[i + N + 1]; float2 grad = new float2(math.lerp(b - a, g - e, f.y), math.lerp(e - a, g - b, f.x)); float hh = math.lerp(math.lerp(a, b, f.x), math.lerp(e, g, f.x), f.y); if (hh < 1) break;
                        dir = dir * .08f - grad * .92f; float l = math.length(dir); if (l < 1e-5f) break; dir /= l; float2 q = p + dir; if (math.any(q < 4) || math.any(q > N - 5)) break; int2 c2 = (int2)q; float2 f2 = q - c2; int j = c2.y * N + c2.x; float nh = math.lerp(math.lerp(h[j], h[j + 1], f2.x), math.lerp(h[j + N], h[j + N + 1], f2.x), f2.y), dh = (nh - hh); float slope = -dh / cell;
                        float cap = math.max(slope, .012f) * speed * water * 9f; flow[i] += water;
                        if (sed > cap || dh > 0) { float dep = dh > 0 ? math.min(dh, sed) : (sed - cap) * .30f; sed -= dep; h[i] += dep * (1 - f.x) * (1 - f.y); h[i + 1] += dep * f.x * (1 - f.y); h[i + N] += dep * (1 - f.x) * f.y; h[i + N + 1] += dep * f.x * f.y; }
                        else { float er = math.min((cap - sed) * .30f, -dh * .9f); for (int m = 0; m < off.Length; m++) h[i + off[m]] -= er * wt[m]; sed += er; }
                        speed = math.sqrt(math.max(0, speed * speed + slope * 4f)); water *= .985f; p = q;
                    }
                }
            }
        }
        /// Thermal erosion: material above the angle of repose slides down, which turns needles into broad shoulders and scree fans.
        [BurstCompile(FloatMode = FloatMode.Fast)] struct TalusJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float> a; [WriteOnly] public NativeArray<float> o; public float hard;
            public void Execute(int i)
            {
                int x = i % Sim, y = i / Sim; float h = a[i]; if (x < 1 || y < 1 || x > Sim - 2 || y > Sim - 2) { o[i] = h; return; } const float cell = Size / Sim; float move = 0;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { if (dx == 0 && dy == 0) continue; float d = a[(y + dy) * Sim + x + dx] - h; float n = .5f + .5f * noise.snoise(new float2(x, y) * .021f); float lim = cell * (dx != 0 && dy != 0 ? 1.4142f : 1) * (hard * (.72f + .75f * n * n)); move += math.sign(d) * math.max(math.abs(d) - lim, 0); }
                o[i] = h + move * .085f;
            }
        }
        [BurstCompile(FloatMode = FloatMode.Fast)] struct UpJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float> h; [WriteOnly] public NativeArray<float> o; public float detail;
            static float4 W(float t) { float t2 = t * t, t3 = t2 * t; return new float4(-t3 + 3 * t2 - 3 * t + 1, 3 * t3 - 6 * t2 + 4, -3 * t3 + 3 * t2 + 3 * t + 1, t3) / 6; }
            public void Execute(int i)
            {
                float2 g = new float2(i % Res + .5f, i / Res + .5f) * ((float)Sim / Res) - .5f; int2 c = (int2)math.floor(g); float2 f = g - c; float4 wx = W(f.x), wy = W(f.y); float s = 0, mn = 1e9f, mx = -1e9f;
                for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) { int2 q = math.clamp(c + new int2(x - 1, y - 1), 0, Sim - 1); float v = h[q.y * Sim + q.x]; s += v * wx[x] * wy[y]; mn = math.min(mn, v); mx = math.max(mx, v); }
                float2 p = new float2(i % Res + .5f, i / Res + .5f) * (Size / Res); float slope = math.saturate((mx - mn) / 14f); float n = (1 - math.abs(noise.snoise(p * .035f))) * .6f + (1 - math.abs(noise.snoise(p * .083f + 4))) * .4f - .62f; o[i] = s + n * detail * (.35f + 4.2f * slope) * math.smoothstep(0, 8, s);
            }
        }
        [BurstCompile(FloatMode = FloatMode.Fast)] struct NormalJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float> h, flow; [WriteOnly] public NativeArray<Color32> o;
            public void Execute(int i)
            {
                int x = i % Res, y = i / Res; int x0 = math.max(x - 1, 0), x1 = math.min(x + 1, Res - 1), y0 = math.max(y - 1, 0), y1 = math.min(y + 1, Res - 1); float c = 2 * Size / Res; float3 n = math.normalize(new float3(h[y * Res + x0] - h[y * Res + x1], c, h[y0 * Res + x] - h[y1 * Res + x]));
                float ao = 0; for (int k = 1; k <= 4; k++) { int r = k * k * 2; float a = h[y * Res + math.max(x - r, 0)] + h[y * Res + math.min(x + r, Res - 1)] + h[math.max(y - r, 0) * Res + x] + h[math.min(y + r, Res - 1) * Res + x]; ao += math.saturate((a * .25f - h[i]) / (r * 2f) * 1.5f); }
                float fl = math.saturate(math.log2(1 + flow[(y / 2) * Sim + x / 2]) / 9f); o[i] = new Color32((byte)((n.x * .5f + .5f) * 255), (byte)((n.z * .5f + .5f) * 255), (byte)(fl * 255), (byte)(255 * (1 - math.saturate(ao * .4f))));
            }
        }

        /// stage 0 base noise, 1 ridges, 2+ eroded result.
        public void Generate(int upTo = 9)
        {
            stage = upTo; var sim = new NativeArray<float>(Sim * Sim, Allocator.TempJob); flow = new NativeArray<float>(Sim * Sim, Allocator.TempJob);
            if (!height.IsCreated) height = new NativeArray<float>(Res * Res, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            new BaseJob { h = sim, ridge = upTo == 0 ? 0 : 1 }.Schedule(Sim * Sim, 2048).Complete(); if (upTo >= 1) new ErodeJob { h = sim, flow = flow, drops = 260000, seed = Seeds.Derive(1, "erosion") }.Run();
            if (upTo >= 1) { var tmp = new NativeArray<float>(sim.Length, Allocator.TempJob); for (int k = 0; k < 110; k++) { new TalusJob { a = sim, o = tmp, hard = .80f }.Schedule(Sim * Sim, 4096).Complete(); new TalusJob { a = tmp, o = sim, hard = .80f }.Schedule(Sim * Sim, 4096).Complete(); } tmp.Dispose(); new ErodeJob { h = sim, flow = flow, drops = 60000, seed = Seeds.Derive(1, "erosion", 2) }.Run(); }
            new UpJob { h = sim, o = height, detail = upTo >= 1 ? 1 : 0 }.Schedule(Res * Res, 4096).Complete();
            if (!heightTex) { heightTex = new Texture2D(Res, Res, TextureFormat.RFloat, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "TerrainHeight" }; normalTex = new Texture2D(Res, Res, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8, name = "TerrainNormal" }; }
            heightTex.SetPixelData(height, 0); heightTex.Apply(false); var nrm = new NativeArray<Color32>(Res * Res, Allocator.TempJob); new NormalJob { h = height, flow = flow, o = nrm }.Schedule(Res * Res, 4096).Complete(); normalTex.SetPixelData(nrm, 0); normalTex.Apply(true);
            nrm.Dispose(); sim.Dispose(); flow.Dispose();
        }
        public float Height(float x, float z)
        {
            float gx = (x + Size / 2) * Res / Size - .5f, gz = (z + Size / 2) * Res / Size - .5f; int ix = Mathf.Clamp((int)Mathf.Floor(gx), 0, Res - 2), iz = Mathf.Clamp((int)Mathf.Floor(gz), 0, Res - 2); float fx = Mathf.Clamp01(gx - ix), fz = Mathf.Clamp01(gz - iz); int i = iz * Res + ix;
            return Mathf.Lerp(Mathf.Lerp(height[i], height[i + 1], fx), Mathf.Lerp(height[i + Res], height[i + Res + 1], fx), fz);
        }
        public Vector3 Normal(float x, float z) { const float e = 4; return new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).normalized; }
        public void Dispose() { if (height.IsCreated) height.Dispose(); if (heightTex) { UnityEngine.Object.Destroy(heightTex); UnityEngine.Object.Destroy(normalTex); } }
    }

    /// Continuous distance-dependent LOD: one 32x32 patch mesh, quadtree selection, geomorphing in the vertex shader (no cracks).
    public sealed class TerrainRenderer : IDisposable
    {
        const int Patch = 32; const float Leaf = 64; const int Levels = 7; public const float Range = 2.3f; readonly TerrainField field; readonly Mesh mesh; readonly GraphicsBuffer nodes; readonly Vector4[] data = new Vector4[2048]; int count; readonly IndirectBatch batch; readonly float[][] minmax = new float[Levels][];
        public int Patches => count; public int Triangles => batch.Triangles;
        public TerrainRenderer(TerrainField f, Material m)
        {
            field = f; var g = new GeometryData(); for (int z = 0; z <= Patch; z++) for (int x = 0; x <= Patch; x++) g.Add(new Vector3((float)x / Patch, 0, (float)z / Patch), Vector3.up, new Vector4(x, z, 0, 0));
            for (int z = 0; z < Patch; z++) for (int x = 0; x < Patch; x++) { int a = z * (Patch + 1) + x, b = a + Patch + 1; if (((x + z) & 1) == 0) { g.Tri(a, b, b + 1); g.Tri(a, b + 1, a + 1); } else { g.Tri(a, b, a + 1); g.Tri(b, b + 1, a + 1); } }
            mesh = g.ToMesh("TerrainPatch"); nodes = new GraphicsBuffer(GraphicsBuffer.Target.Structured, data.Length, 16); m.SetBuffer("_Nodes", nodes); m.SetTexture("_HeightTex", f.heightTex); m.SetTexture("_NormalTex", f.normalTex); m.SetFloat("_PatchN", Patch); m.SetFloat("_LodRange", Range); batch = new IndirectBatch(mesh, m, 0) { motion = false }; BuildBounds();
        }
        public void BuildBounds()
        {
            for (int l = 0; l < Levels; l++)
            {
                int n = 1 << (Levels - 1 - l); minmax[l] = new float[n * n * 2]; int step = TerrainField.Res / n;
                for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { float lo = 1e9f, hi = -1e9f; if (l == 0) { for (int j = 0; j <= step; j += 4) for (int i = 0; i <= step; i += 4) { float h = field.height[Mathf.Min(z * step + j, TerrainField.Res - 1) * TerrainField.Res + Mathf.Min(x * step + i, TerrainField.Res - 1)]; lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } lo -= 4; hi += 4; } else for (int k = 0; k < 4; k++) { int q = ((z * 2 + (k >> 1)) * n * 2 + x * 2 + (k & 1)) * 2; lo = Mathf.Min(lo, minmax[l - 1][q]); hi = Mathf.Max(hi, minmax[l - 1][q + 1]); } minmax[l][(z * n + x) * 2] = lo; minmax[l][(z * n + x) * 2 + 1] = hi; }
            }
        }
        public void Draw(Vector3 cam, Plane[] planes, float shadowReach) { count = 0; Visit(Levels - 1, 0, 0, cam, planes, shadowReach); nodes.SetData(data, 0, 0, count); batch.SetCount(count); batch.Draw(); }
        void Visit(int l, int x, int z, Vector3 cam, Plane[] pl, float reach)
        {
            float s = Leaf * (1 << l); int n = 1 << (Levels - 1 - l); float lo = minmax[l][(z * n + x) * 2], hi = minmax[l][(z * n + x) * 2 + 1]; float ox = -TerrainField.Size / 2 + x * s, oz = -TerrainField.Size / 2 + z * s; var b = new Bounds(new Vector3(ox + s / 2, (lo + hi) / 2, oz + s / 2), new Vector3(s, hi - lo, s)); float d = Mathf.Sqrt(b.SqrDistance(cam)); if (d > reach && !GeometryUtility.TestPlanesAABB(pl, b)) return;
            if (l > 0 && d < s * Range) { for (int k = 0; k < 4; k++) Visit(l - 1, x * 2 + (k & 1), z * 2 + (k >> 1), cam, pl, reach); return; }
            if (count < data.Length) data[count++] = new Vector4(ox, oz, s, l);
        }
        public void Dispose() { batch.Dispose(); nodes.Dispose(); UnityEngine.Object.Destroy(mesh); }
    }
}
