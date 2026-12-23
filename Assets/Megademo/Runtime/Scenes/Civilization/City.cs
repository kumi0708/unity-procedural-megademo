using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Random = Unity.Mathematics.Random;

namespace Megademo
{
    /// Deterministic city: road graph -> blocks -> lots -> shape grammar -> merged chunk meshes + traffic lanes.
    /// Roads sit on a 96 m lattice (small jitter) and traffic moves in platoons of period 192 m, so opposing and crossing flows never meet in an intersection.
    public sealed class CityPlan
    {
        public const float Grid = 96, Speed = 14, PlazaZ = 480, PlazaR = 84, Walk = 4.2f; public const int N = 9;
        public struct Road { public float at, half; public int lanes; }
        public struct Lane { public List<Vector3> path; public float phase; public bool busy; public float priority; }
        public struct Building { public Vector3 centre; public Vector2 size; public float height; public int style; public uint seed; }
        public readonly Road[] ave = new Road[2 * N + 1], str = new Road[2 * N + 1]; public readonly List<Building> buildings = new List<Building>(); public readonly List<Lane> lanes = new List<Lane>(); public readonly List<Vector3> lamps = new List<Vector3>(); public readonly List<Vector4> windowPoints = new List<Vector4>();
        public readonly List<Vector3> viaduct = new List<Vector3>(); public const float ViaductHalf = 7.6f;
        readonly Dictionary<Vector2Int, GeometryData> chunks = new Dictionary<Vector2Int, GeometryData>(); public IReadOnlyDictionary<Vector2Int, GeometryData> Chunks => chunks;
        GeometryData Chunk(Vector3 p) { var k = new Vector2Int(Mathf.FloorToInt(p.x / 288f), Mathf.FloorToInt(p.z / 288f)); if (!chunks.TryGetValue(k, out var g)) chunks[k] = g = new GeometryData(); return g; }
        public readonly List<Vector3> streetTrees = new List<Vector3>();
        public static bool InPlaza(int k, int i) => k >= -1 && k <= 0 && i >= 4 && i <= 5; // block (k,i) spans avenue k..k+1, street i..i+1

        public CityPlan(int target)
        {
            var r = Seeds.Rng(3, "roads");
            for (int k = -N; k <= N; k++) { ave[k + N] = new Road { at = k * Grid + (k == 0 ? 0 : r.NextFloat(-4, 4)), half = k == 0 ? 12.5f : k % 3 == 0 ? 9.5f : 6.8f, lanes = k == 0 ? 3 : k % 3 == 0 ? 2 : 1 }; str[k + N] = new Road { at = k * Grid + (k == 4 || k == 6 || k == 5 ? 0 : r.NextFloat(-4, 4)), half = k % 4 == 0 ? 9.5f : 6.8f, lanes = k % 4 == 0 ? 2 : 1 }; }
            for (int i = 0; i <= 220; i++) { float u = i / 220f, z = Mathf.Lerp(-900, 900, u); viaduct.Add(new Vector3(Mathf.Lerp(-520, 700, M.Smooth(.05f, .75f, u)) + 40 * Mathf.Sin(u * 9), 15.5f + 3 * Mathf.Sin(u * 5), z)); }
            Roads(); Lots(target); Props(); Viaduct(); Lanes();
        }
        float DistViaduct(Vector2 p) { float b = 1e9f; foreach (var v in viaduct) b = Mathf.Min(b, (new Vector2(v.x, v.z) - p).sqrMagnitude); return Mathf.Sqrt(b); }

        // ---------------------------------------------------------------- ground
        static void Flat(GeometryData g, float x0, float x1, float z0, float z1, float y, Vector4 a, Vector4 b, Vector4 c, Vector4 d, Vector4 u1) => g.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), a, b, c, d, u1);
        void Roads()
        {
            for (int k = -N; k <= N; k++) for (int i = -N; i <= N; i++)
                {
                    var a = ave[k + N]; var s = str[i + N]; bool closed = k == 0 && i == 5; var g = Chunk(new Vector3(a.at, 0, s.at));
                    if (!closed) Flat(g, a.at - a.half, a.at + a.half, s.at - s.half, s.at + s.half, 0, new Vector4(-a.half, -s.half), new Vector4(-a.half, s.half), new Vector4(a.half, s.half), new Vector4(a.half, -s.half), new Vector4(4, a.half, s.half, 0));
                    if (i < N && !(k == 0 && (i == 4 || i == 5))) { var t = str[i + 1 + N]; float z0 = s.at + s.half, z1 = t.at - t.half, l = z1 - z0; Flat(Chunk(new Vector3(a.at, 0, (z0 + z1) / 2)), a.at - a.half, a.at + a.half, z0, z1, 0, new Vector4(-a.half, 0), new Vector4(-a.half, l), new Vector4(a.half, l), new Vector4(a.half, 0), new Vector4(3, a.half, l, a.lanes)); }
                    if (k < N && !(i == 5 && (k == -1 || k == 0))) { var t = ave[k + 1 + N]; float x0 = a.at + a.half, x1 = t.at - t.half, l = x1 - x0; Flat(Chunk(new Vector3((x0 + x1) / 2, 0, s.at)), x0, x1, s.at - s.half, s.at + s.half, 0, new Vector4(-s.half, 0), new Vector4(s.half, 0), new Vector4(s.half, l), new Vector4(-s.half, l), new Vector4(3, s.half, l, s.lanes)); }
                }
            // plaza: paved square with concentric steps
            var p = Chunk(new Vector3(0, 0, PlazaZ)); float px0 = ave[N - 1].at + ave[N - 1].half, px1 = ave[N + 1].at - ave[N + 1].half, pz0 = str[N + 4].at + str[N + 4].half, pz1 = str[N + 6].at - str[N + 6].half;
            Flat(p, px0, px1, pz0, pz1, .15f, new Vector4(px0, pz0), new Vector4(px0, pz1), new Vector4(px1, pz1), new Vector4(px1, pz0), new Vector4(5, 0, 0, 0)); Curb(p, px0, px1, pz0, pz1);
            for (int ring = 0; ring < 3; ring++) { float r0 = 24 - ring * 3.2f, y0 = .15f + ring * .34f, y1 = y0 + .34f; const int S = 96; for (int j = 0; j < S; j++) { float a0 = j * Mathf.PI * 2 / S, a1 = (j + 1) * Mathf.PI * 2 / S; Vector3 A(float a, float r, float y) => new Vector3(Mathf.Sin(a) * r, y, PlazaZ + Mathf.Cos(a) * r); float r1 = ring == 2 ? 0 : r0 - 3.2f; Vector4 U(Vector3 q) => new Vector4(q.x, q.z, 0, 0); void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float part) { var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-9f) { p.Quad(a, c, d, d, U(a), U(c), U(d), U(d), new Vector4(part, ring, 0, 0)); return; } p.Quad(a, b, c, d, U(a), U(b), U(c), U(d), new Vector4(part, ring, 0, 0)); } Q(A(a0, r0, y0), A(a0, r0, y1), A(a1, r0, y1), A(a1, r0, y0), 6); if (r1 > 0) Q(A(a0, r0, y1), A(a0, r1, y1), A(a1, r1, y1), A(a1, r0, y1), 5); else { int c = p.Add(new Vector3(0, y1, PlazaZ), Vector3.up, U(new Vector3(0, 0, PlazaZ)), new Vector4(5, ring, 0, 0)), b0 = p.Add(A(a0, r0, y1), Vector3.up, U(A(a0, r0, 0)), new Vector4(5, ring, 0, 0)), b1 = p.Add(A(a1, r0, y1), Vector3.up, U(A(a1, r0, 0)), new Vector4(5, ring, 0, 0)); p.Tri(c, b0, b1); } } }
        }
        void Curb(GeometryData g, float x0, float x1, float z0, float z1) { var u = new Vector4(6, 0, 0, 0); void W(Vector3 a, Vector3 b) { var up = Vector3.up * .15f; g.Quad(a, a + up, b + up, b, new Vector4(0, 0), new Vector4(0, .15f), new Vector4(1, .15f), new Vector4(1, 0), u); } W(new Vector3(x0, 0, z0), new Vector3(x1, 0, z0)); W(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1)); W(new Vector3(x1, 0, z1), new Vector3(x0, 0, z1)); W(new Vector3(x0, 0, z1), new Vector3(x0, 0, z0)); }

        // ---------------------------------------------------------------- lots
        void Lots(int target)
        {
            var lots = new List<(Rect r, uint seed, float d)>();
            for (int k = -N; k < N; k++) for (int i = -N; i < N; i++)
                {
                    if (InPlaza(k, i)) continue; var a = ave[k + N]; var b = ave[k + 1 + N]; var c = str[i + N]; var d = str[i + 1 + N]; var full = Rect.MinMaxRect(a.at + a.half, c.at + c.half, b.at - b.half, d.at - d.half); var g = Chunk(new Vector3(full.center.x, 0, full.center.y));
                    Flat(g, full.xMin, full.xMax, full.yMin, full.yMax, .15f, new Vector4(full.xMin, full.yMin), new Vector4(full.xMin, full.yMax), new Vector4(full.xMax, full.yMax), new Vector4(full.xMax, full.yMin), new Vector4(7, 0, 0, 0)); Curb(g, full.xMin, full.xMax, full.yMin, full.yMax);
                    var rng = Seeds.Rng(3, "block", (k + 50) * 200 + i); Split(Rect.MinMaxRect(full.xMin + Walk, full.yMin + Walk, full.xMax - Walk, full.yMax - Walk), ref rng, 0, lots);
                }
            lots.Sort((x, y) => x.d.CompareTo(y.d)); int n = 0;
            foreach (var l in lots)
            {
                var c = l.r.center; float half = Mathf.Max(l.r.width, l.r.height) * .5f; if (DistViaduct(c) < ViaductHalf + half + 2.5f) continue; var rng = new Random(l.seed); if (n >= target) { Suburb(l.r, l.seed); continue; }
                float core = Mathf.Exp(-(c.x * c.x / 90000f + (c.y - 330) * (c.y - 330) / 160000f)), side = Mathf.Exp(-((c.x + 430) * (c.x + 430) + (c.y + 350) * (c.y + 350)) / 40000f), h = 14 + 34 * rng.NextFloat() + (150 * core + 95 * side) * Mathf.Pow(rng.NextFloat(), 1.25f) * 1.25f; if (rng.NextFloat() < .05f) h *= 1.45f; float min = Mathf.Min(l.r.width, l.r.height); h = Mathf.Min(h, min * 7.5f); if (new Vector2(c.x, c.y - PlazaZ).magnitude < 175) h = Mathf.Clamp(h, 26, 84);
                int style = h < 34 ? (rng.NextFloat() < .6f ? 6 : 1) : h < 75 ? new[] { 0, 1, 2, 4, 6, 7 }[rng.NextInt(6)] : new[] { 0, 1, 2, 3, 4, 5, 7 }[rng.NextInt(7)]; var bd = new Building { centre = new Vector3(c.x, .15f, c.y), size = new Vector2(l.r.width - 1.2f, l.r.height - 1.2f), height = h, style = style, seed = l.seed }; buildings.Add(bd); Build(bd); n++;
            }
        }
        /// Plain blocks that carry the city on past the detailed buildings; not counted as buildings.
        void Suburb(Rect r, uint seed) { rnd = new Random(seed); var o = new Vector3(r.center.x, .15f, r.center.y); G = Chunk(o); seed01 = rnd.NextFloat(); floorH = 3.6f; winW = rnd.NextFloat(2.2f, 3.4f); lit = rnd.NextFloat(.2f, .5f); look = rnd.NextFloat() < .6f ? 1 : 2; float v = rnd.NextFloat(.10f, .26f), H = floorH * rnd.NextInt(3, 9); tint = new Color(v * 1.1f, v, v * .92f, H / 400); var p = RectLoop(r.width - 1.6f, r.height - 1.6f); Walls(o, p, p, 0, H); Cap(o, p, H); Bx(o + new Vector3(r.width * .15f, H + 1.4f, 0), new Vector3(4, 2.8f, 4), 8); }
        static void Split(Rect r, ref Random g, int depth, List<(Rect, uint, float)> o)
        {
            float w = r.width, h = r.height, m = Mathf.Max(w, h); if (depth < 4 && m > 52 || depth < 5 && m > 30 && g.NextFloat() < .72f) { float f = g.NextFloat(.38f, .62f), gap = g.NextFloat() < .3f ? 2.6f : .5f; if (w > h) { float x = r.xMin + w * f; Split(Rect.MinMaxRect(r.xMin, r.yMin, x - gap, r.yMax), ref g, depth + 1, o); Split(Rect.MinMaxRect(x + gap, r.yMin, r.xMax, r.yMax), ref g, depth + 1, o); } else { float y = r.yMin + h * f; Split(Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, y - gap), ref g, depth + 1, o); Split(Rect.MinMaxRect(r.xMin, y + gap, r.xMax, r.yMax), ref g, depth + 1, o); } return; }
            if (Mathf.Min(w, h) < 9) return; var c = r.center; o.Add((r, g.NextUInt() | 1, Mathf.Min(Mathf.Abs(c.x) * 1.4f, 1e9f) + Mathf.Abs(c.y - 60) * .7f));
        }

        // ---------------------------------------------------------------- shape grammar
        GeometryData G; Color tint; float seed01; int look; float floorH, winW, lit; Random rnd;
        static Vector2[] RectLoop(float w, float d, float ch = 0) { w /= 2; d /= 2; if (ch <= 0) return new[] { new Vector2(-w, -d), new Vector2(-w, d), new Vector2(w, d), new Vector2(w, -d) }; return new[] { new Vector2(-w, -d + ch), new Vector2(-w, d - ch), new Vector2(-w + ch, d), new Vector2(w - ch, d), new Vector2(w, d - ch), new Vector2(w, -d + ch), new Vector2(w - ch, -d), new Vector2(-w + ch, -d) }; }
        static Vector2[] SuperLoop(float w, float d, float e, int n) { var p = new Vector2[n]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, s = Mathf.Sin(a), c = Mathf.Cos(a); p[i] = new Vector2(-Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * w / 2, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * d / 2); } return p; }
        static Vector2[] Xf(Vector2[] p, float s, float rot) { var q = new Vector2[p.Length]; float c = Mathf.Cos(rot), n = Mathf.Sin(rot); for (int i = 0; i < p.Length; i++) q[i] = new Vector2(p[i].x * c - p[i].y * n, p[i].x * n + p[i].y * c) * s; return q; }
        /// Walls between two loops; u runs along up x normal in metres, v is metres above ground.
        void Walls(Vector3 o, Vector2[] a, Vector2[] b, float y0, float y1, float part = 1, float window = -1)
        {
            int n = a.Length; float per = 0; for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; Vector3 a0 = o + new Vector3(a[i].x, y0, a[i].y), a1 = o + new Vector3(a[j].x, y0, a[j].y), b0 = o + new Vector3(b[i].x, y1, b[i].y), b1 = o + new Vector3(b[j].x, y1, b[j].y); float l = Vector3.Distance(a0, a1); if (l < .01f) continue; float cells = Mathf.Max(1, Mathf.Round(l / winW)), u0 = Mathf.Round(per / winW) * winW; per += l;
                var nrm = Vector3.Cross(b0 - a0, a1 - a0).normalized; var outw = (a0 + a1) * .5f - o; outw.y = 0; if (Vector3.Dot(nrm, outw) < 0) { (a0, a1) = (a1, a0); (b0, b1) = (b1, b0); }
                float s = Vector3.Dot(a1 - a0, Vector3.Cross(Vector3.up, Vector3.Cross(b0 - a0, a1 - a0))) > 0 ? 1 : -1, ua = u0, ub = u0 + cells * winW; if (s < 0) (ua, ub) = (ub, ua); var u1 = new Vector4(part, floorH, winW, window < 0 ? lit : window);
                G.Quad(a0, b0, b1, a1, new Vector4(ua, y0, look, seed01), new Vector4(ua, y1, look, seed01), new Vector4(ub, y1, look, seed01), new Vector4(ub, y0, look, seed01), u1, tint);
                if (part == 1 && rnd.NextFloat() < .55f) { float t = (Mathf.Floor(rnd.NextFloat() * cells) + .5f) / cells, y = y0 + (Mathf.Floor(rnd.NextFloat() * (y1 - y0) / floorH) + .55f) * floorH; if (y < y1) windowPoints.Add(Vector4.Lerp((Vector4)Vector3.Lerp(a0, b0, (y - y0) / (y1 - y0)), (Vector4)Vector3.Lerp(a1, b1, (y - y0) / (y1 - y0)), t)); }
            }
        }
        void Cap(Vector3 o, Vector2[] a, float y) { int c = G.pos.Count; foreach (var p in a) G.Add(o + new Vector3(p.x, y, p.y), Vector3.up, new Vector4(p.x, p.y, 0, seed01), new Vector4(2, 0, 0, 0), tint); for (int i = 1; i + 1 < a.Length; i++) { bool ok = Vector3.Cross(G.pos[c + i] - G.pos[c], G.pos[c + i + 1] - G.pos[c]).y > 0; if (ok) G.Tri(c, c + i, c + i + 1); else G.Tri(c, c + i + 1, c + i); } }
        void Ledge(Vector3 o, Vector2[] a, float y, float h, float outset, float part = 8) { float w = 0; foreach (var p in a) w = Mathf.Max(w, p.magnitude); var b = Xf(a, 1 + outset / w, 0); Walls(o, b, b, y, y + h, part, 0); Cap(o, b, y + h); int c = G.pos.Count; foreach (var p in b) G.Add(o + new Vector3(p.x, y, p.y), Vector3.down, default, new Vector4(part, 0, 0, 0), tint); for (int i = 1; i + 1 < b.Length; i++) { bool ok = Vector3.Cross(G.pos[c + i] - G.pos[c], G.pos[c + i + 1] - G.pos[c]).y < 0; if (ok) G.Tri(c, c + i, c + i + 1); else G.Tri(c, c + i + 1, c + i); } }
        void Volume(Vector3 o, Vector2[] a, float y0, float y1) { Walls(o, a, a, y0, y1); Cap(o, a, y1); Ledge(o, a, y1 - .1f, .9f, .16f); }
        void Bx(Vector3 c, Vector3 s, float part, float p2 = 0, float p3 = 0, float yaw = 0) => G.Box(c, s, Quaternion.Euler(0, yaw, 0), new Vector4(part, p2, p3, 0), tint, false);
        void Rooftop(Vector3 o, float w, float d, float y, float h)
        {
            int n = rnd.NextInt(3, 8); for (int i = 0; i < n; i++) { var s = new Vector3(rnd.NextFloat(1.4f, 4.2f), rnd.NextFloat(1.0f, 2.8f), rnd.NextFloat(1.4f, 3.6f)); Bx(o + new Vector3(rnd.NextFloat(-.34f, .34f) * w, y + s.y / 2, rnd.NextFloat(-.34f, .34f) * d), s, 9); }
            Bx(o + new Vector3(w * .12f, y + 2.1f, -d * .1f), new Vector3(Mathf.Min(6, w * .35f), 4.2f, Mathf.Min(7, d * .35f)), 8);
            if (rnd.NextFloat() < .35f) { var t = o + new Vector3(-w * .22f, y, d * .2f); for (int j = 0; j < 4; j++) Bx(t + new Vector3((j & 1) * 2 - 1, 1.2f, (j >> 1) * 2 - 1), new Vector3(.16f, 2.4f, .16f), 9); var c = SuperLoop(3.4f, 3.4f, 1, 12); Walls(t, c, c, 2.4f, 5.2f, 9, 0); Cap(t, c, 5.2f); }
            if (h > 85 || rnd.NextFloat() < .12f) { float a = h * rnd.NextFloat(.10f, .22f); Bx(o + new Vector3(0, y + a / 2, 0), new Vector3(.34f, a, .34f), 9); Bx(o + new Vector3(0, y + a * .3f, 0), new Vector3(.9f, a * .6f, .9f), 9); Bx(o + new Vector3(0, y + a + .3f, 0), Vector3.one * .7f, 11, 1); }
        }
        void Build(Building b)
        {
            rnd = new Random(b.seed); G = Chunk(b.centre); seed01 = rnd.NextFloat(); var o = b.centre; float W = b.size.x, D = b.size.y, H = b.height; floorH = rnd.NextFloat(3.3f, 4.0f); winW = rnd.NextFloat(1.6f, 3.4f); lit = Mathf.Clamp01(rnd.NextFloat(.20f, .62f)); bool near = Mathf.Abs(o.x) < 110 || (o.z > 280 && Mathf.Abs(o.x) < 260);
            float v = rnd.NextFloat(.07f, .30f); tint = Color.Lerp(new Color(v, v * 1.02f, v * 1.08f), new Color(v * 1.25f, v * .95f, v * .74f), rnd.NextFloat()); H = Mathf.Round(H / floorH) * floorH; tint.a = Mathf.Min(1, H / 400); look = b.style == 6 ? 1 : b.style == 1 ? 1 : b.style == 4 ? 2 : rnd.NextFloat() < .6f ? 0 : 2; float podium = Mathf.Min(floorH * 2, H * .3f);
            switch (b.style)
            {
                case 0: // slab with real vertical fins and a mechanical crown
                    { var p = RectLoop(W, D); Volume(o, p, 0, podium); float w = W * .88f, d = D * .82f; var q = RectLoop(w, d); Walls(o, q, q, podium, H); Cap(o, q, H); if (near || H > 110) { int nx = Mathf.Clamp((int)(w / winW), 2, 20), nz = Mathf.Clamp((int)(d / winW), 2, 20); for (int i = 0; i <= nx; i++) for (int s = -1; s <= 1; s += 2) Bx(o + new Vector3(-w / 2 + w * i / nx, (podium + H) / 2 + 1, s * (d / 2 + .22f)), new Vector3(.16f, H - podium + 2, .5f), 8); for (int i = 0; i <= nz; i++) for (int s = -1; s <= 1; s += 2) Bx(o + new Vector3(s * (w / 2 + .22f), (podium + H) / 2 + 1, -d / 2 + d * i / nz), new Vector3(.5f, H - podium + 2, .16f), 8); } var c = RectLoop(w * .8f, d * .8f); Walls(o, c, c, H, H + 5, 8, 0); Cap(o, c, H + 5); Rooftop(o, w * .7f, d * .7f, H + 5, H); break; }
                case 1: // stepped masonry tower
                    { float y = 0, w = W, d = D; int n = Mathf.Clamp((int)(H / 22), 1, 6); for (int s = 0; s < n; s++) { float y1 = s == n - 1 ? H : Mathf.Round(Mathf.Lerp(0, H, Mathf.Pow((s + 1f) / n, .82f)) / floorH) * floorH; if (y1 - y < floorH) continue; var p = RectLoop(w, d, s > 0 && s % 2 == 0 ? Mathf.Min(w, d) * .14f : 0); Volume(o, p, y, y1); if (near) for (int j = 1; j * floorH * 4 + y < y1; j++) Ledge(o, p, y + j * floorH * 4 - .15f, .3f, .22f); y = y1; w *= rnd.NextFloat(.72f, .86f); d *= rnd.NextFloat(.72f, .86f); } if (H > 80) { var a = RectLoop(w, d); Walls(o, a, Xf(a, .08f, 0), H, H + w * 1.3f, 8, 0); Bx(o + Vector3.up * (H + w * 1.3f + 3), new Vector3(.3f, 7, .3f), 9); Bx(o + Vector3.up * (H + w * 1.3f + 7), Vector3.one * .6f, 11, 1); } else Rooftop(o, w, d, H, H); break; }
                case 2: // rounded tower with sky lobby bands
                    { var p = RectLoop(W, D); Volume(o, p, 0, podium); var c = SuperLoop(W * .86f, D * .86f, rnd.NextFloat(.55f, 1f), 40); float y = podium; int band = rnd.NextInt(7, 13); while (y < H - 1) { float y1 = Mathf.Min(H, y + band * floorH); Walls(o, c, c, y, y1); y = y1; if (y < H - 1) { var k = Xf(c, .94f, 0); Walls(o, k, k, y, y + 2.2f, 10, .9f); Cap(o, c, y); Ledge(o, c, y + 2.1f, .4f, .05f); y += 2.4f; } } Cap(o, c, y); Ledge(o, c, y - .1f, 1.2f, .2f); Rooftop(o, W * .5f, D * .5f, y + 1, H); break; }
                case 3: // twisting tower
                    { var p = RectLoop(W, D); Volume(o, p, 0, podium); float s = Mathf.Min(W, D) * .80f, tw = rnd.NextFloat(.5f, 1.5f) * (rnd.NextFloat() < .5f ? -1 : 1); var q = RectLoop(s, s, s * .16f); int n = Mathf.CeilToInt((H - podium) / floorH); for (int i = 0; i < n; i++) { float a = (float)i / n, e = (i + 1f) / n; Walls(o, Xf(q, 1 - .22f * a, tw * a * a * (3 - 2 * a)), Xf(q, 1 - .22f * e, tw * e * e * (3 - 2 * e)), podium + i * floorH, podium + (i + 1) * floorH); } float top = podium + n * floorH; Cap(o, Xf(q, .78f, tw), top); Ledge(o, Xf(q, .78f, tw), top - .1f, 1.4f, .2f); Rooftop(o, s * .5f, s * .5f, top + 1, H); break; }
                case 4: // twin blocks on a podium joined by sky bridges
                    { var p = RectLoop(W, D); Volume(o, p, 0, podium); bool x = W > D; float w = x ? W * .36f : W * .84f, d = x ? D * .84f : D * .36f; var off = x ? new Vector3(W * .29f, 0, 0) : new Vector3(0, 0, D * .29f); float h2 = Mathf.Round(H * rnd.NextFloat(.72f, .92f) / floorH) * floorH; var q = RectLoop(w, d); Volume(o + off, q, podium, H); Volume(o - off, q, podium, h2); for (int i = 1; i <= 2; i++) { float y = Mathf.Round(h2 * (.33f * i + .1f) / floorH) * floorH; var bw = x ? RectLoop(W * .24f, D * .3f) : RectLoop(W * .3f, D * .24f); Walls(o, bw, bw, y, y + floorH, 10, .9f); Cap(o, bw, y + floorH); Ledge(o, bw, y - .3f, .3f, .1f); } Rooftop(o + off, w, d, H, H); Rooftop(o - off, w, d, h2, 0); break; }
                case 5: // faceted, tapering crystal
                    { var p = RectLoop(W, D); Volume(o, p, 0, podium); var a = RectLoop(W * .88f, D * .88f, Mathf.Min(W, D) * .02f); var m = RectLoop(W * .80f, D * .80f, Mathf.Min(W, D) * .34f); var t = RectLoop(W * .46f, D * .46f, Mathf.Min(W, D) * .04f); float y = Mathf.Round((podium + (H - podium) * .56f) / floorH) * floorH; Walls(o, a, m, podium, y); Walls(o, m, t, y, H); Cap(o, t, H); Ledge(o, t, H - .1f, 2.4f, .1f, 10); Bx(o + Vector3.up * (H + H * .06f), new Vector3(.3f, H * .12f, .3f), 9); Bx(o + Vector3.up * (H * 1.12f + .3f), Vector3.one * .6f, 11, 1); break; }
                case 6: // low masonry with cornices, stair tower and shopfronts
                    { var p = RectLoop(W, D); Volume(o, p, 0, H); if (near) { Ledge(o, p, 4.1f, .35f, .5f); Ledge(o, p, H - 1.4f, .5f, .45f); for (int j = 2; j * floorH < H - 2; j++) Ledge(o, p, j * floorH - .1f, .16f, .10f); } Rooftop(o, W, D, H, H); break; }
                default: // exoskeleton: diagonal braces in front of a recessed curtain wall
                    { var p = RectLoop(W, D); Volume(o, p, 0, podium); float w = W * .84f, d = D * .84f; var q = RectLoop(w, d); Volume(o, q, podium, H); int n = Mathf.Max(1, Mathf.RoundToInt((H - podium) / 18f)); float bh = (H - podium) / n; void Beam(Vector3 a, Vector3 e, float th) { var m = (a + e) / 2; G.Box(m, new Vector3(th, th, Vector3.Distance(a, e)), Quaternion.LookRotation(e - a), new Vector4(8, 1, 0, 0), tint, true); } for (int s = -1; s <= 1; s += 2) for (int i = 0; i < n; i++) { float y0 = podium + i * bh, y1 = y0 + bh, f = i % 2 == 0 ? 1 : -1, zz = s * (d / 2 + .45f), xx = s * (w / 2 + .45f); Beam(o + new Vector3(-w / 2 * f, y0, zz), o + new Vector3(w / 2 * f, y1, zz), .55f); Beam(o + new Vector3(xx, y0, -d / 2 * f), o + new Vector3(xx, y1, d / 2 * f), .55f); Beam(o + new Vector3(-w / 2 - .4f, y1, zz), o + new Vector3(w / 2 + .4f, y1, zz), .4f); Beam(o + new Vector3(xx, y1, -d / 2 - .4f), o + new Vector3(xx, y1, d / 2 + .4f), .4f); } for (int i = 0; i < 4; i++) Bx(o + new Vector3(((i & 1) * 2 - 1) * (w / 2 + .45f), (podium + H) / 2, ((i >> 1) * 2 - 1) * (d / 2 + .45f)), new Vector3(.7f, H - podium, .7f), 8); Rooftop(o, w, d, H, H); break; }
            }
            // signs: vertical blades and media walls near the main avenue (abstract graphics, no lettering)
            if (near && Mathf.Abs(o.x) < 75) { float s = Mathf.Sign(-o.x), fx = o.x + s * (W / 2 + .15f); if (rnd.NextFloat() < .62f) { float h = rnd.NextFloat(6, 15), y = rnd.NextFloat(6, 11) + h / 2; if (y + h / 2 < H) Bx(new Vector3(fx + s * .9f, y, o.z + rnd.NextFloat(-.4f, .4f) * D), new Vector3(1.7f, h, .32f), 12, rnd.NextFloat(), rnd.NextInt(4)); } if (H > 30 && D > 14 && rnd.NextFloat() < .38f) { float h = rnd.NextFloat(8, 16); Bx(new Vector3(fx, 10 + h / 2, o.z), new Vector3(.5f, h, Mathf.Min(D * .75f, h * 1.6f)), 13, rnd.NextFloat(), rnd.NextInt(4)); } if (rnd.NextFloat() < .7f) Bx(new Vector3(fx + s * .7f, 4.0f, o.z), new Vector3(1.6f, .18f, D * .8f), 14, rnd.NextFloat()); }
        }

        // ---------------------------------------------------------------- street furniture
        void Props()
        {
            tint = new Color(.05f, .055f, .06f); void Lamp(Vector3 p, Vector3 dir) { G = Chunk(p); Bx(p + Vector3.up * 3.8f, new Vector3(.13f, 7.6f, .13f), 9); G.Box(p + Vector3.up * 7.65f + dir * 1.1f, new Vector3(.1f, .1f, 2.3f), Quaternion.LookRotation(dir), new Vector4(9, 0, 0, 0), tint); G.Box(p + Vector3.up * 7.56f + dir * 2.0f, new Vector3(.32f, .09f, .8f), Quaternion.LookRotation(dir), new Vector4(11, 0, 0, 0), tint); lamps.Add(p + Vector3.up * 7.4f + dir * 2.0f); }
            for (int k = -N; k <= N; k++) for (int i = -N; i < N; i++) { var a = ave[k + N]; float z0 = str[i + N].at + str[i + N].half, z1 = str[i + 1 + N].at - str[i + 1 + N].half; if (k == 0 && (i == 4 || i == 5)) continue; for (int j = 0; j < 3; j++) { float z = Mathf.Lerp(z0, z1, (j + .5f) / 3); if (Mathf.Abs(k) < 5) { Lamp(new Vector3(a.at + a.half + .7f, .15f, z), Vector3.left); Lamp(new Vector3(a.at - a.half - .7f, .15f, z + 6), Vector3.right); } } }
            // trees in stone planters along the main avenue, between the lamps
            for (int i = -N; i < 4; i++) { float z0 = str[i + N].at + str[i + N].half, z1 = str[i + 1 + N].at - str[i + 1 + N].half; for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 6; j++) { float z = Mathf.Lerp(z0, z1, (j + .5f) / 6) + (s < 0 ? 4 : 0) + 3.4f; if (z > z1 - 6 || z < z0 + 8) continue; var p = new Vector3(s * 13.75f, .15f, z); G = Chunk(p); tint = new Color(.20f, .195f, .185f); Bx(p + Vector3.up * .22f, new Vector3(1.05f, .44f, 1.9f), 8); tint = new Color(.05f, .055f, .06f); streetTrees.Add(p + Vector3.up * .30f); } }
            for (int i = 0; i < 28; i++) { float an = i * Mathf.PI * 2 / 28; var p = new Vector3(Mathf.Sin(an) * 46, .15f, PlazaZ + Mathf.Cos(an) * 46); G = Chunk(p); Bx(p + Vector3.up * .5f, new Vector3(.32f, 1f, .32f), 9); Bx(p + Vector3.up * 1.03f, new Vector3(.34f, .07f, .34f), 11, 2); }
            var r = Seeds.Rng(3, "props"); for (int i = -N; i < 4; i++) for (int s = -1; s <= 1; s += 2) { float z0 = str[i + N].at + str[i + N].half; var q = new Vector3(s * 14.2f, .15f, z0 + 1.6f); G = Chunk(q); Bx(q + Vector3.up * 2.9f, new Vector3(.15f, 5.8f, .15f), 9); G.Box(q + new Vector3(-s * 2.6f, 5.7f, 0), new Vector3(5.2f, .13f, .13f), Quaternion.identity, new Vector4(9, 0, 0, 0), tint); for (int j = 0; j < 2; j++) { var h = q + new Vector3(-s * (2.4f + j * 2.6f), 5.3f, 0); G.Box(h, new Vector3(.4f, 1.1f, .3f), Quaternion.identity, new Vector4(9, 0, 0, 0), tint); G.Box(h + new Vector3(0, -.3f, -.17f), new Vector3(.24f, .24f, .03f), Quaternion.identity, new Vector4(11, 3, 0, 0), tint); } for (int j = 0; j < 7; j++) { var b = new Vector3(s * (13.4f + r.NextFloat() * .3f), .15f, z0 + 5 + j * 10.5f); G = Chunk(b); Bx(b + Vector3.up * .42f, new Vector3(.14f, .84f, .14f), 9); } }
        }
        // ---------------------------------------------------------------- elevated highway
        void Viaduct()
        {
            tint = new Color(.22f, .225f, .23f); var v = viaduct; float h = ViaductHalf; Vector2[] sec = { new Vector2(-h, .9f), new Vector2(-h, 0), new Vector2(-h + .3f, 0), new Vector2(-h + .3f, 0), new Vector2(h - .3f, 0), new Vector2(h - .3f, .9f), new Vector2(h, .9f), new Vector2(h, -.35f), new Vector2(2.6f, -1.9f), new Vector2(-2.6f, -1.9f), new Vector2(-h, -.35f) }; sec[2] = new Vector2(-h + .3f, .9f); sec[1] = new Vector2(-h, .9f);
            Vector3 R(int i) { var d = v[Mathf.Min(i + 1, v.Count - 1)] - v[Mathf.Max(i - 1, 0)]; return Vector3.Cross(Vector3.up, d).normalized; } float along = 0;
            for (int i = 0; i + 1 < v.Count; i++) { G = Chunk(v[i]); float l = Vector3.Distance(v[i], v[i + 1]); Vector3 r0 = R(i), r1 = R(i + 1); for (int j = 0; j < sec.Length; j++) { var a = sec[j]; var b = sec[(j + 1) % sec.Length]; if ((a - b).sqrMagnitude < 1e-6f) continue; Vector3 a0 = v[i] + r0 * a.x + Vector3.up * a.y, b0 = v[i] + r0 * b.x + Vector3.up * b.y, a1 = v[i + 1] + r1 * a.x + Vector3.up * a.y, b1 = v[i + 1] + r1 * b.x + Vector3.up * b.y; bool deck = j == 3; G.Quad(a0, a1, b1, b0, new Vector4(a.x, along), new Vector4(a.x, along + l), new Vector4(b.x, along + l), new Vector4(b.x, along), new Vector4(deck ? 15 : 8, h, 0, 0), tint); } for (int s = -1; s <= 1; s += 2) { Vector3 o0 = v[i] + r0 * s * (h + .02f) + Vector3.up * .45f, o1 = v[i + 1] + r1 * s * (h + .02f) + Vector3.up * .45f; var up = Vector3.up * .08f; if (s > 0) (o0, o1) = (o1, o0); G.Quad(o0, o0 + up, o1 + up, o1, default, default, default, default, new Vector4(11, 4, 0, 0), tint); } along += l;
                if (i % 5 == 2) { bool clear = true; foreach (var a in ave) if (Mathf.Abs(v[i].x - a.at) < a.half + 1.6f) clear = false; foreach (var s in str) if (Mathf.Abs(v[i].z - s.at) < s.half + 1.6f) clear = false; if (clear) { var c = SuperLoop(2.6f, 2.6f, .7f, 16); var o = new Vector3(v[i].x, 0, v[i].z); Walls(o, c, Xf(c, .9f, 0), 0, v[i].y - 3, 8, 0); Walls(o, Xf(c, .9f, 0), Xf(c, 1.9f, 0), v[i].y - 3, v[i].y - 1.8f, 8, 0); } } }
        }
        // ---------------------------------------------------------------- traffic
        void Lanes()
        {
            float z0 = str[0].at, z1 = str[2 * N].at, x0 = ave[0].at, x1 = ave[2 * N].at; const float P = Grid * 2; float Mod(float a) => a - Mathf.Floor(a / P) * P;
            void Straight(Vector3 a, Vector3 b, float phase, float pr) => lanes.Add(new Lane { path = new List<Vector3> { a, b }, phase = Mod(phase), priority = pr });
            for (int k = 0; k <= 2 * N; k++) { var a = ave[k]; float w = a.half / a.lanes; for (int j = 0; j < a.lanes; j++) { float o = w * (j + .5f), pr = Mathf.Abs(a.at) + j; if (k == N)
                        { // the main avenue ends at the plaza: northbound turns right, southbound enters from the left
                            float zs = str[N + 4].at, r = 7 + (a.lanes - 1 - j) * 3.4f; var up = new List<Vector3> { new Vector3(o, 0, z0) }; float ey = zs - str[N + 4].half * (j + .5f) / a.lanes; for (int q = 0; q <= 10; q++) { float t = q / 10f * Mathf.PI / 2; up.Add(new Vector3(o + r * (1 - Mathf.Cos(t)), 0, ey - r + r * Mathf.Sin(t))); } up.Add(new Vector3(x1, 0, ey)); lanes.Add(new Lane { path = up, phase = Mod(-(z0 + 0)), priority = -10 + j });
                            var dn = new List<Vector3> { new Vector3(x0, 0, ey) }; for (int q = 0; q <= 10; q++) { float t = q / 10f * Mathf.PI / 2; dn.Add(new Vector3(-o - r * (1 - Mathf.Sin(t)), 0, ey - r + r * Mathf.Cos(t))); } dn.Add(new Vector3(-o, 0, z0)); float len = -o - r - x0 + r * Mathf.PI / 2; lanes.Add(new Lane { path = dn, phase = Mod(ey - r + len), priority = -10 + j }); }
                        else { Straight(new Vector3(a.at + o, 0, z0), new Vector3(a.at + o, 0, z1), -(z0 + a.at), pr); Straight(new Vector3(a.at - o, 0, z1), new Vector3(a.at - o, 0, z0), z1 - a.at, pr); } } }
            for (int i = 0; i <= 2 * N; i++) { if (i == N + 4 || i == N + 5) continue; var s = str[i]; float w = s.half / s.lanes; for (int j = 0; j < s.lanes; j++) { float o = w * (j + .5f), pr = 60 + Mathf.Abs(s.at) * .6f + j; Straight(new Vector3(x0, 0, s.at - o), new Vector3(x1, 0, s.at - o), -(x0 + s.at) + Grid, pr); Straight(new Vector3(x1, 0, s.at + o), new Vector3(x0, 0, s.at + o), x1 - s.at + Grid, pr); } }
            foreach (int s in new[] { -1, 1 }) foreach (float o in new[] { 1.9f, 5.3f }) { var p = new List<Vector3>(); for (int i = 0; i < viaduct.Count; i++) { var d = viaduct[Mathf.Min(i + 1, viaduct.Count - 1)] - viaduct[Mathf.Max(i - 1, 0)]; p.Add(viaduct[i] + Vector3.Cross(Vector3.up, d).normalized * o * s); } if (s < 0) p.Reverse(); lanes.Add(new Lane { path = p, phase = o * 7, busy = true, priority = 20 }); }
            lanes.Sort((a, b) => a.priority.CompareTo(b.priority));
        }
        public struct Car { public int first, count; public float length, s0; public Vector4 look; }
        /// Resampled lane points (step 4 m) + cars. s(t) = s0 + Speed t, wrapped to a multiple of the platoon period.
        public void Traffic(int max, out Vector4[] pts, out Car[] cars)
        {
            var P = new List<Vector4>(); var C = new List<Car>(); var r = Seeds.Rng(3, "cars"); const float period = Grid * 2;
            var perLane = new List<List<Car>>(); foreach (var l in lanes)
            {
                int first = P.Count; float len = 0; for (int i = 0; i + 1 < l.path.Count; i++) len += Vector3.Distance(l.path[i], l.path[i + 1]); int n = Mathf.CeilToInt(len / 4) + 1; int seg = 0; float acc = 0, sl = Vector3.Distance(l.path[0], l.path[1]);
                for (int i = 0; i < n; i++) { float d = Mathf.Min(i * 4, len); while (d > acc + sl && seg + 2 < l.path.Count) { acc += sl; seg++; sl = Vector3.Distance(l.path[seg], l.path[seg + 1]); } P.Add(Vector3.Lerp(l.path[seg], l.path[seg + 1], (d - acc) / Mathf.Max(sl, 1e-4f))); }
                float wrap = Mathf.Ceil(len / period) * period; int plat = Mathf.RoundToInt(wrap / period), per = l.busy ? 10 : 7; var list = new List<Car>(); for (int p = 0; p < plat; p++) for (int q = 0; q < per; q++) { if (r.NextFloat() < .16f) continue; float off = l.busy ? q * period / per + r.NextFloat(-4, 4) : -(q * 11.6f + r.NextFloat(0, 3.4f)); list.Add(new Car { first = first, count = n, length = wrap, s0 = l.phase + p * period + off, look = new Vector4(r.NextFloat(), r.NextFloat(), r.NextFloat(), r.NextFloat() < .22f ? 1 : 0) }); } perLane.Add(list);
            }
            for (int pass = 0; C.Count < max; pass++) { bool any = false; for (int li = 0; li < perLane.Count && C.Count < max; li++) { int quota = li < 14 ? 14 : 2; for (int q = 0; q < quota && perLane[li].Count > 0 && C.Count < max; q++) { int k = (int)(r.NextUInt() % (uint)perLane[li].Count); C.Add(perLane[li][k]); perLane[li].RemoveAt(k); any = true; } } if (!any) break; }
            pts = P.ToArray(); cars = C.ToArray();
        }
        /// CPU mirror used by tests.
        public static Vector3 CarPosition(in Car c, Vector4[] pts, double t, out bool visible) { double s = c.s0 + Speed * t; s -= Math.Floor(s / c.length) * c.length; float x = (float)s / 4; int i = (int)x; visible = i + 1 < c.count; i = Mathf.Min(i, c.count - 2); return Vector3.Lerp(pts[c.first + i], pts[c.first + i + 1], Mathf.Min(1, x - i)); }

        public static GeometryData CarMesh()
        {
            var g = new GeometryData(); void Skin(List<Vector3[]> rings, float part) { int s = g.idx.Count, v = g.pos.Count; g.Loft(rings, true, true, new Vector4(part, 0, 0, 0)); if (g.SignedVolume(s) < 0) g.FlipFrom(s); g.SmoothNormals(v, s); }
            float C(float[] k, float z) { float[] x = { -2.27f, -2.18f, -1.9f, -1.2f, -.4f, .5f, 1.25f, 1.85f, 2.14f, 2.27f }; return Curves.Pchip(x, k, z); }
            float[] top = { .74f, .90f, .955f, .965f, .955f, .945f, .885f, .800f, .705f, .56f }, wid = { .70f, .82f, .885f, .905f, .905f, .905f, .895f, .860f, .770f, .60f }, low = { .44f, .30f, .23f, .19f, .19f, .19f, .19f, .21f, .25f, .34f };
            { var rings = new List<Vector3[]>(); for (int i = 0; i <= 22; i++) { float u = i / 22f, z = Mathf.Lerp(-2.27f, 2.27f, .5f - .5f * Mathf.Cos(Mathf.Lerp(.12f, .88f, u) * Mathf.PI) + (u < .5f ? -1 : 1) * (.5f - .5f * Mathf.Cos(.12f * Mathf.PI)) * Mathf.Abs(2 * u - 1)); z = Mathf.Clamp(z, -2.27f, 2.27f); float y0 = C(low, z), y1 = C(top, z), w = C(wid, z), h = y1 - y0; var half = new[] { new Vector2(w * .78f, y0), new Vector2(w * .95f, y0 + h * .08f), new Vector2(w * .985f, y0 + h * .30f), new Vector2(w * .965f, y0 + h * .52f), new Vector2(w, y0 + h * .74f), new Vector2(w * .955f, y0 + h * .90f), new Vector2(w * .82f, y1 - .008f), new Vector2(w * .42f, y1 + .018f) }; var r = new Vector3[16]; for (int k = 0; k < 8; k++) { r[k] = new Vector3(-half[k].x, half[k].y, z); r[15 - k] = new Vector3(half[k].x, half[k].y, z); } rings.Add(r); } Skin(rings, 1); }
            { float[] x = { -1.86f, -1.45f, -1.0f, -.5f, 0, .45f, .85f, 1.22f }, roof = { .95f, 1.16f, 1.335f, 1.415f, 1.425f, 1.355f, 1.14f, .885f }; var rings = new List<Vector3[]>(); for (int i = 0; i <= 20; i++) { float z = Mathf.Lerp(-1.86f, 1.22f, i / 20f), y1 = Curves.Pchip(x, roof, z), h = Mathf.Max(y1 - .88f, .004f), t = Mathf.Clamp01(h / .54f); float wb = Mathf.Lerp(.62f, .765f, Mathf.Clamp01(t * 2.5f)), wt = Mathf.Lerp(wb, .575f, t); var r = new Vector3[12]; var half = new[] { new Vector2(wb, .86f), new Vector2(Mathf.Lerp(wb, wt, .35f), .88f + h * .35f), new Vector2(Mathf.Lerp(wb, wt, .72f), .88f + h * .72f), new Vector2(wt, .88f + h * .90f), new Vector2(wt * .84f, .88f + h * .985f), new Vector2(wt * .4f, .88f + h * 1.015f) }; for (int k = 0; k < 6; k++) { r[k] = new Vector3(-half[k].x, half[k].y, z); r[11 - k] = new Vector3(half[k].x, half[k].y, z); } rings.Add(r); } Skin(rings, 2); }
            foreach (int s in new[] { -1, 1 }) g.Box(new Vector3(s * .93f, .98f, .62f), new Vector3(.16f, .11f, .09f), Quaternion.identity, new Vector4(1, 0, 0, 0));
            void Wheel(float x, float z) { var a = new Vector3[20]; var b = new Vector3[20]; for (int i = 0; i < 20; i++) { float t = i * Mathf.PI * 2 / 20; a[i] = new Vector3(x - .11f, .33f + Mathf.Sin(t) * .33f, z + Mathf.Cos(t) * .33f); b[i] = a[i] + Vector3.right * .22f; } int s = g.idx.Count, v = g.pos.Count; g.Loft(new[] { a, b }, true, true, new Vector4(3, 0, 0, 0)); if (g.SignedVolume(s) < 0) g.FlipFrom(s); g.SmoothNormals(v, s); } foreach (float x in new[] { -.82f, .82f }) { Wheel(x, 1.38f); Wheel(x, -1.36f); }
            foreach (int s in new[] { -1, 1 }) { g.Box(new Vector3(s * .59f, .655f, 2.09f), new Vector3(.36f, .070f, .22f), Quaternion.Euler(0, s * 14, 0), new Vector4(4, 0, 0, 0)); g.Box(new Vector3(s * .60f, .800f, -2.17f), new Vector3(.40f, .075f, .14f), Quaternion.Euler(0, s * -10, 0), new Vector4(5, 0, 0, 0)); } g.Box(new Vector3(0, .815f, -2.225f), new Vector3(.90f, .022f, .05f), Quaternion.identity, new Vector4(5, 1, 0, 0));
            return g;
        }
    }

    /// GPU side of the city, shared by Civilization and Collapse through reference counting.
    public sealed class City : IDisposable
    {
        static City shared; int refs; public readonly CityPlan plan; readonly List<(Mesh m, Bounds b)> meshes = new List<(Mesh, Bounds)>(); public readonly Material mat, carMat; readonly IndirectBatch cars; readonly GraphicsBuffer pts, carBuf; readonly Mesh carMesh; public readonly Monolith monolith; readonly StreetLife street; readonly GameObject lightRoot; readonly List<(HDAdditionalLightData d, Light l)> lamps = new List<(HDAdditionalLightData, Light)>(); public int Triangles, Cars; int cityTriangles; public int People => street.People; public readonly GraphicsBuffer windowBuf, lampBuf; public readonly int WindowPoints;
        public static City Acquire(SceneContext c) { if (shared == null) shared = new City(c); shared.refs++; return shared; }
        City(SceneContext c)
        {
            plan = new CityPlan(c.quality.buildings); mat = c.assets.NewMaterial("Megademo/City"); carMat = c.assets.NewMaterial("Megademo/Car"); foreach (var g in plan.Chunks.Values) { if (g.TriangleCount == 0) continue; var m = g.ToMesh("CityChunk"); meshes.Add((m, m.bounds)); Triangles += g.TriangleCount; }
            cityTriangles = Triangles; plan.Traffic(c.quality.cars, out var p, out var cs); Cars = cs.Length; pts = new GraphicsBuffer(GraphicsBuffer.Target.Structured, p.Length, 16); pts.SetData(p); carBuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, cs.Length, 32); carBuf.SetData(cs); carMat.SetBuffer("_LanePts", pts); carMat.SetBuffer("_Cars", carBuf); carMesh = CityPlan.CarMesh().ToMesh("Car"); cars = new IndirectBatch(carMesh, carMat, Cars) { bounds = new Bounds(new Vector3(0, 20, 0), new Vector3(2000, 80, 2000)), shadows = ShadowCastingMode.Off };
            int want = c.quality.level == QualityLevel.Low ? 12000 : 50000; var w = plan.windowPoints; var r = Seeds.Rng(3, "windowpts"); var wp = new Vector4[want]; for (int i = 0; i < want; i++) { var q = w[(int)(r.NextUInt() % (uint)w.Count)]; wp[i] = new Vector4(q.x, q.y, q.z, r.NextFloat()); } windowBuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, want, 16); windowBuf.SetData(wp); WindowPoints = want; monolith = new Monolith(c); street = new StreetLife(c, plan);
            var lp = new Vector4[Mathf.Max(1, plan.lamps.Count)]; for (int i = 0; i < plan.lamps.Count; i++) { var q = plan.lamps[i]; lp[i] = new Vector4(q.x, q.y, q.z, r.NextFloat()); } lampBuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, lp.Length, 16); lampBuf.SetData(lp);
            lightRoot = new GameObject("CityLights"); lightRoot.transform.SetParent(c.root, false); lightRoot.SetActive(false); int nl = c.quality.level >= QualityLevel.High ? 36 : c.quality.level == QualityLevel.Medium ? 20 : 10; for (int i = 0; i < nl; i++) { var go = new GameObject("Lamp"); go.transform.SetParent(lightRoot.transform, false); go.transform.rotation = Quaternion.Euler(90, 0, 0); var l = go.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 142; l.innerSpotAngle = 60; l.range = 30; l.shadows = LightShadows.None; var d = go.AddComponent<HDAdditionalLightData>(); l.lightUnit = LightUnit.Candela; l.intensity = 260; d.affectsVolumetric = false; d.fadeDistance = 400; lamps.Add((d, l)); }
        }
        public void Draw(SceneContext c, float t, float on, float wet, float power, bool traffic, bool crowd = true)
        {
            mat.SetFloat("_CityOn", on); mat.SetFloat("_Wet", wet); mat.SetFloat("_Power", power); carMat.SetFloat("_Power", power); carMat.SetFloat("_Wet", wet); foreach (var (m, b) in meshes) Gpu.DrawMesh(m, mat, Matrix4x4.identity, b, ShadowCastingMode.Off); if (traffic) cars.Draw(); street.Draw(c.pose.position, wet, power, traffic && crowd); Triangles = cityTriangles + street.Triangles;
            // the realtime lamps follow the camera: nearest street lights of the generated set
            lightRoot.SetActive(power > .01f); var p = c.pose.position; var L = plan.lamps; int used = 0; if (p.y < 90) { var near = scratch; near.Clear(); for (int i = 0; i < L.Count; i++) { float d = (L[i] - p).sqrMagnitude; if (d < 14400) near.Add((d, i)); } near.Sort(cmp); for (; used < lamps.Count && used < near.Count; used++) { var q = lamps[used]; q.l.enabled = true; q.l.transform.position = L[near[used].Item2]; q.l.intensity = 260 * power * (1 - M.Smooth(80, 120, Mathf.Sqrt(near[used].Item1))); q.l.color = new Color(1, .74f, .46f); } } for (; used < lamps.Count; used++) lamps[used].l.enabled = false;
        }
        public void BindCars(Material m) { m.SetBuffer("_LanePts", pts); m.SetBuffer("_Cars", carBuf); }
        readonly List<(float, int)> scratch = new List<(float, int)>(512); static readonly Comparison<(float, int)> cmp = (a, b) => a.Item1.CompareTo(b.Item1);
        public void Hide() { if (lightRoot) lightRoot.SetActive(false); }
        public void Dispose() { if (--refs > 0) return; shared = null; foreach (var m in meshes) UnityEngine.Object.Destroy(m.m); UnityEngine.Object.Destroy(carMesh); UnityEngine.Object.Destroy(mat); UnityEngine.Object.Destroy(carMat); UnityEngine.Object.Destroy(lightRoot); cars.Dispose(); pts.Dispose(); carBuf.Dispose(); windowBuf.Dispose(); lampBuf.Dispose(); street.Dispose(); monolith.Dispose(); }
    }
}
