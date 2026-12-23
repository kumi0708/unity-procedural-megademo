using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace Megademo
{
    /// Twigs drawn leaf by leaf and needle by needle. R = signed coverage, G = shade (dark = wood), BA = tilt of the leaf.
    /// Each mip is re-levelled so that a crown keeps its density in the distance.
    public static class FoliageCards
    {
        public const int Size = 512, Leaves = 8, Fronds = 4, Slices = Leaves + Fronds; public const float FrondHalfWidth = .34f;
        sealed class Canvas
        {
            public readonly float[] a = new float[Size * Size]; public readonly Vector3[] c = new Vector3[Size * Size]; readonly float x0, y0, sx, sy;
            public Canvas(float x0, float x1, float y0, float y1) { this.x0 = x0; this.y0 = y0; sx = Size / (x1 - x0); sy = Size / (y1 - y0); for (int i = 0; i < a.Length; i++) { a[i] = -1; c[i] = new Vector3(.5f, .5f, .5f); } }
            /// Lens shaped blade from centre p, half length l, half width w. A blade also claims the pixels just outside it, so mips never blend in a foreign colour.
            public void Blade(float2 p, float2 d, float l, float w, float shade, float2 tilt, float fold, float rib)
            {
                float2 n = new float2(-d.y, d.x), e = math.abs(d) * l * 1.35f + math.abs(n) * w * 2.2f; int ax = Mathf.Max(0, (int)((p.x - e.x - x0) * sx)), bx = Mathf.Min(Size - 1, (int)((p.x + e.x - x0) * sx) + 1), ay = Mathf.Max(0, (int)((p.y - e.y - y0) * sy)), by = Mathf.Min(Size - 1, (int)((p.y + e.y - y0) * sy) + 1);
                for (int y = ay; y <= by; y++) for (int x = ax; x <= bx; x++)
                    {
                        var q = new float2((x + .5f) / sx + x0, (y + .5f) / sy + y0) - p; float u = math.dot(q, d) / l, v = math.dot(q, n) / w, f = 1 - u * u - math.abs(v) * (1 + .4f * u); int i = y * Size + x; if (f <= 0 ? f <= a[i] : false) continue; if (f < -1) continue;
                        a[i] = f > 0 ? Mathf.Max(f, .02f) : f; float s = shade + fold * .10f * math.sign(v) * math.saturate(math.abs(v) * 6) + rib * math.exp(-v * v * 90) - .10f * math.saturate(u); var t = tilt + n * (math.sign(v) * fold * .38f); c[i] = new Vector3(math.saturate(s), math.saturate(t.x * .5f + .5f), math.saturate(t.y * .5f + .5f));
                    }
            }
            public void Twig(float2 a0, float2 b0, float w) { float2 d = b0 - a0; float l = math.length(d); if (l > 1e-4f) Blade((a0 + b0) * .5f, d / l, l * .62f, w, .03f, 0, 0, 0); }
        }
        static float2 Dir(float a) => new float2(math.sin(a), math.cos(a));
        static Canvas LeafCard(int v)
        {
            var r = new Random((uint)(v * 7919 + 17)); var c = new Canvas(-1, 1, -1, 1); float ph = r.NextFloat(6.28f); var leaves = new List<(float2 p, float2 d, float l, float w)>();
            for (int k = 0; k < 7; k++) { float a = ph + (k + r.NextFloat(-.3f, .3f)) * 6.283f / 7; var p = float2.zero; for (int i = 0; i < 7; i++) { var q = p + Dir(a) * .105f; c.Twig(p, q, .007f * (1 - .1f * i)); p = q; a += r.NextFloat(-.22f, .22f); } }
            for (int k = 0; k < 44; k++)
            {   // sprays of leaves spread evenly over the disc
                float rad = .80f * math.sqrt((k + .5f) / 44) * r.NextFloat(.93f, 1.04f), an = ph + k * 2.39996f; var p = Dir(an) * rad; float a = an + r.NextFloat(-1.1f, 1.1f); if (rad > .74f && r.NextFloat() < .3f) continue; p -= Dir(a) * .08f;
                for (int i = 0; i < 3; i++) { var q = p + Dir(a) * .055f; c.Twig(p, q, .0036f); p = q; a += r.NextFloat(-.2f, .2f); for (int z = -1; z <= 1; z += 2) { if (r.NextFloat() < .08f) continue; float l = r.NextFloat(.056f, .086f); var d = Dir(a + z * r.NextFloat(.6f, 1.2f)); leaves.Add((p + d * (l * 1.08f), d, l, l * r.NextFloat(.40f, .54f))); } }
                leaves.Add((p + Dir(a) * .07f, Dir(a), .074f, .034f));
            }
            for (int i = leaves.Count - 1; i > 0; i--) { int j = r.NextInt(i + 1); (leaves[i], leaves[j]) = (leaves[j], leaves[i]); }
            for (int i = 0; i < leaves.Count; i++) { var f = leaves[i]; c.Blade(f.p, f.d, f.l, f.w, .36f + .44f * i / leaves.Count + r.NextFloat(-.10f, .10f), (r.NextFloat2() * 2 - 1) * .55f, 1, .16f); }
            return c;
        }
        static void Needles(Canvas c, ref Random r, float2 a, float2 b, float len, float step)
        {
            float2 d = b - a; float l = math.length(d); if (l < .004f) return; d /= l; float an = math.atan2(d.x, d.y); int n = Mathf.CeilToInt(l / step);
            for (int i = 0; i <= n; i++) { float t = (float)i / n; for (int s = -1; s <= 1; s += 2) { var e = Dir(an + s * r.NextFloat(.50f, .95f)); float q = len * r.NextFloat(.75f, 1.15f) * (1 - .25f * t); c.Blade(a + d * (l * t) + e * q * .5f, e, q * .5f, .0021f, r.NextFloat(.30f, .78f), (r.NextFloat2() * 2 - 1) * .5f, 0, 0); } }
            c.Blade(b + d * len * .3f, d, len * .5f, .0024f, .7f, 0, 0, 0);
        }
        static Canvas FrondCard(int v)
        {
            var r = new Random((uint)(v * 6151 + 401)); const float W = FrondHalfWidth; var c = new Canvas(-W, W, 0, 1); var p = new float2(0, 0); float a = r.NextFloat(-.04f, .04f); const int n = 26; var side = new List<(float2 a, float2 b)>();
            for (int i = 0; i < n; i++)
            {
                float u = (i + .5f) / n; var q = p + Dir(a) * (.95f / n); a = a * .8f + r.NextFloat(-.05f, .05f); c.Twig(p, q, .0075f * (1 - .8f * u)); Needles(c, ref r, p, q, .030f, .0075f); p = q;
                for (int s = -1; s <= 1; s += 2)
                {
                    if (r.NextFloat() < .08f) continue; float l = .31f * Mathf.Pow(1 - u, .62f) * Mathf.Lerp(.55f, 1, Mathf.Clamp01(u * 5)) * r.NextFloat(.70f, 1.12f) + .012f, sa = a + s * r.NextFloat(.72f, 1.02f); var m = p; int k = Mathf.Max(1, Mathf.CeilToInt(l / .045f));
                    for (int j = 0; j < k; j++) { var o = m + Dir(sa) * (l / k); sa -= s * .06f; c.Twig(m, o, .0036f); side.Add((m, o)); m = o; if (l > .10f && j > 0 && j < k - 1) { int z = (j & 1) * 2 - 1; side.Add((m, m + Dir(sa + z * .75f) * (l * .30f * (1 - .5f * j / k)))); } }
                }
            }
            foreach (var s in side) Needles(c, ref r, s.a, s.b, .026f, .0085f); return c;
        }
        static Texture2DArray shared; static int users; public static Texture2DArray Acquire() { users++; return shared ? shared : shared = Build(); } public static void Release() { if (--users > 0) return; UnityEngine.Object.Destroy(shared); shared = null; }
        public static Texture2DArray Build()
        {
            var t = new Texture2DArray(Size, Size, Slices, TextureFormat.RGBA32, true, true) { name = "FoliageCards", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave }; var all = new List<Color32[]>[Slices];
            System.Threading.Tasks.Parallel.For(0, Slices, v => all[v] = Mips(v < Leaves ? LeafCard(v) : FrondCard(v - Leaves))); for (int v = 0; v < Slices; v++) for (int m = 0; m < all[v].Count; m++) t.SetPixelData(all[v][m], m, v); t.Apply(false, true); return t;
        }
        static List<Color32[]> Mips(Canvas c)
        {
            var f = c.a; var g = c.c; int inside = 0; foreach (var z in f) if (z > 0) inside++; float cover = (float)inside / f.Length; var res = new List<Color32[]>(); int n = Size;
            for (int i = 0; i < f.Length; i++) f[i] = Mathf.Clamp(f[i], -.6f, .6f);
            while (true)
            {
                float level = 0; if (n < Size) { var s = (float[])f.Clone(); Array.Sort(s); level = s[Mathf.Clamp((int)(s.Length * (1 - cover)), 0, s.Length - 1)]; }
                var b = new Color32[n * n]; byte B(float x) => (byte)Mathf.Clamp(Mathf.RoundToInt(x * 255), 0, 255); for (int i = 0; i < b.Length; i++) b[i] = new Color32(B((f[i] - level) * .8f + .5f), B(g[i].x), B(g[i].y), B(g[i].z)); res.Add(b); if (n == 1) break;
                int h = n / 2; var f2 = new float[h * h]; var g2 = new Vector3[h * h]; for (int y = 0; y < h; y++) for (int x = 0; x < h; x++) { float w = 0, a = 0; var q = Vector3.zero; for (int k = 0; k < 4; k++) { int i = (y * 2 + (k >> 1)) * n + x * 2 + (k & 1); float wi = f[i] > level ? 1 : .05f; w += wi; q += g[i] * wi; a += f[i]; } f2[y * h + x] = a * .25f; g2[y * h + x] = q / w; }
                f = f2; g = g2; n = h;
            }
            return res;
        }
    }
}
