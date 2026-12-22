using System.Collections.Generic;
using UnityEngine;

namespace Megademo
{
    /// Parametric humpback whale. Head +X, up +Y, width Z. Original implementation; no imported mesh.
    public static class WhaleGeometry
    {
        public const float L = 14f;
        public const int Body = 0, Fluke = 1, FlipperR = 2, FlipperL = 3, Dorsal = 4, Eye = 5;
        // Spec control points, plus extra points near the snout for a rounded rostrum and a slimmer peduncle.
        static readonly float[] S = { 0, .008f, .022f, .045f, .10f, .20f, .30f, .42f, .55f, .62f, .70f, .82f, .92f, 1f };
        static readonly float[] W = { .03f, .20f, .35f, .51f, .79f, 1.16f, 1.30f, 1.20f, .95f, .79f, .60f, .33f, .17f, .10f };
        static readonly float[] T = { .04f, .11f, .17f, .25f, .42f, .76f, 1.00f, 1.06f, .95f, .86f, .68f, .43f, .28f, .15f };
        static readonly float[] B = { .06f, .20f, .34f, .51f, .83f, 1.34f, 1.46f, 1.24f, .90f, .74f, .58f, .38f, .25f, .14f };
        public static float Width(float s) => Curves.Pchip(S, W, s);
        public static float Top(float s) => Curves.Pchip(S, T, s);
        public static float Bottom(float s) => Curves.Pchip(S, B, s);
        public static float Center(float s) => 0.12f * Mathf.Sin(s * 3f) - 0.10f * (1 - M.Smooth(0, .16f, s));

        struct Bump { public float s, a, r, h; }
        static readonly List<Bump> bumps = MakeBumps();
        static List<Bump> MakeBumps()
        {
            var l = new List<Bump>(); float up = Mathf.PI / 2;
            void Both(float s, float a, float r, float h) { l.Add(new Bump { s = s, a = a, r = r, h = h }); l.Add(new Bump { s = s, a = Mathf.PI - a, r = r, h = h }); }
            for (int i = 0; i < 5; i++) l.Add(new Bump { s = .026f + i * .022f, a = up, r = .085f, h = .060f });           // median row
            for (int i = 0; i < 7; i++) Both(.014f + i * .020f, up - .62f - i * .025f, .085f + .01f * (i % 3), .062f);          // lateral rostrum rows
            for (int i = 0; i < 6; i++) Both(.020f + i * .021f, -.42f - (i % 2) * .17f, .075f, .036f);                       // lower jaw
            for (int i = 0; i < 3; i++) Both(.012f + i * .012f, -1.05f + i * .12f, .07f, .035f);                                // chin
            l.Add(new Bump { s = .168f, a = up, r = .27f, h = .085f });                                                         // splash guard
            Both(.205f, .06f, .17f, .050f);                                                                                    // eyelid swelling
            return l;
        }
        /// Mouth line as an angle around the body.
        public static float MouthAngle(float s) => Mathf.Lerp(.30f, .20f, M.Smooth(0, .08f, s)) - .50f * M.Smooth(.10f, .19f, s);

        public static Vector3 BodyPoint(float s, float th, bool detail = true)
        {
            float c = Mathf.Cos(th), sn = Mathf.Sin(th), head = 1 - M.Smooth(.10f, .30f, s);
            float w = Width(s), up = Top(s), lo = Bottom(s);
            float py = sn >= 0 ? Mathf.Pow(sn, 1 - .22f * head) : sn, pz = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 1 - .12f * head);
            // peduncle keels: lens shaped section near the tail
            float keel = M.Smooth(.66f, .92f, s); pz *= 1 - .22f * keel * Mathf.Abs(sn);
            float k = 1;
            if (detail)
            {
                float side = c >= 0 ? th : Mathf.PI - th; if (side < -Mathf.PI) side += 2 * Mathf.PI; if (side > Mathf.PI) side -= 2 * Mathf.PI; // mirrored angle, -pi/2..pi/2
                float m = MouthAngle(s), mw = M.Window(.004f, .02f, .185f, .215f, s);
                k += mw * (.055f * (1 - M.Smooth(m - .05f, m + .02f, side)) * M.Smooth(-1.3f, -.2f, side) - .075f * Mathf.Exp(-Sq((side - m - .015f) / .035f)));
                float phi = side + Mathf.PI / 2; // 0 straight down
                k -= Pleat(s, phi) * .024f;
                foreach (var b in bumps)
                {
                    float ds = (s - b.s) * L; if (Mathf.Abs(ds) > b.r * 3) continue;
                    float da = Mathf.DeltaAngle(th * Mathf.Rad2Deg, b.a * Mathf.Rad2Deg) * Mathf.Deg2Rad * Mathf.Max(.25f, w); float q = (ds * ds + da * da) / (b.r * b.r); if (q < 9) k += b.h * Mathf.Exp(-q) / Mathf.Max(.3f, w);
                }
                k += .012f * Mathf.Sin(s * 160) * M.Window(.70f, .76f, .90f, .97f, s) * Mathf.Pow(Mathf.Max(0, sn), 6); // knuckles on the tail stock
            }
            return new Vector3(-L * s, Center(s) + (sn >= 0 ? up : lo) * py * k, w * pz * k);
        }
        static float Sq(float x) => x * x;
        /// 1 inside a groove, 0 on a ridge. phi = angle from straight down.
        public static float Pleat(float s, float phi)
        {
            float reach = Mathf.Lerp(1.38f, .55f, M.Smooth(.18f, .54f, s)); float mask = M.Window(.012f, .05f, .40f, .55f, s) * (1 - M.Smooth(reach - .22f, reach, Mathf.Abs(phi)));
            return mask * Mathf.Pow(Mathf.Abs(Mathf.Cos(phi * 23f)), 3);
        }

        /// Maps an index to an angle with extra resolution on the pleated underside.
        static float ThetaMap(float t) { float a = t * 2 * Mathf.PI; return a + .42f * Mathf.Cos(a); } // denser around -pi/2 (a=3pi/2)

        public static GeometryData Build(int lengthSegments, int radialSegments)
        {
            var g = new GeometryData();
            // --- body (nose and tail are closed with fans)
            int i0 = g.idx.Count, v0 = g.pos.Count; int nr = radialSegments, nl = lengthSegments;
            float MapS(int i) { float u = (float)i / nl; return Mathf.Lerp(u * u * (1.6f - .6f * u), u, .45f); }
            g.Surface(nl, nr, MapS, j => ThetaMap((float)j / nr), (s, th) => BodyPoint(s, th), (s, th) => new Vector4(s, th / (2 * Mathf.PI), 0, 0), (s, th) => Part(Body, BodyPoint(s, th, false)));
            Cap(g, v0, nr, Part(Body, new Vector3(.03f, Center(0), 0)), new Vector3(.03f, Center(0) - .02f, 0), true);
            Cap(g, v0 + nl * (nr + 1), nr, Part(Body, new Vector3(-L - .02f, Center(1), 0)), new Vector3(-L - .02f, Center(1), 0), false);
            Finish(g, v0, i0);
            int fs = Mathf.Max(20, nl / 2), fc = Mathf.Max(14, nr / 5);
            Fin(g, Fluke, fs * 2, fc, FlukeFrame, -1, 1);
            Fin(g, FlipperR, fs, fc, (u) => FlipperFrame(u, 1), 0, 1);
            Fin(g, FlipperL, fs, fc, (u) => FlipperFrame(u, -1), 0, 1);
            Fin(g, Dorsal, fs / 2, fc, DorsalFrame, 0, 1);
            foreach (int side in new[] { 1, -1 })
            {
                v0 = g.pos.Count; i0 = g.idx.Count; var e = BodyPoint(.203f, side > 0 ? .02f : Mathf.PI - .02f, false); e.z += side * .008f;
                g.Surface(12, 18, i => Mathf.PI * i / 12f, j => 2 * Mathf.PI * j / 18f, (a, b) => e + .058f * new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a) * side), (a, b) => new Vector4(.203f, 0, a / Mathf.PI, b), (a, b) => Part(Eye, e));
                Finish(g, v0, i0);
            }
            return g;
        }
        static Vector4 Part(int id, Vector3 rest) => new Vector4(id, rest.x, rest.y, rest.z);
        static void Finish(GeometryData g, int v0, int i0) { double v = 0; var c = Vector3.zero; for (int i = v0; i < g.pos.Count; i++) c += g.pos[i]; c /= g.pos.Count - v0; for (int i = i0; i < g.idx.Count; i += 3) v += Vector3.Dot(g.pos[g.idx[i]] - c, Vector3.Cross(g.pos[g.idx[i + 1]] - c, g.pos[g.idx[i + 2]] - c)); if (v < 0) g.FlipFrom(i0); g.SmoothNormals(v0, i0); }
        static void Cap(GeometryData g, int ring, int n, Vector4 u1, Vector3 tip, bool front)
        {
            int c = g.Add(tip, Vector3.right, new Vector4(front ? 0 : 1, 0, 0, 0), u1);
            for (int j = 0; j < n; j++) if (front) g.Tri(c, ring + j, ring + j + 1); else g.Tri(c, ring + j + 1, ring + j);
        }

        struct Frame { public Vector3 lead, trail, thick; public float t; }
        delegate Frame FrameAt(float u);
        static void Fin(GeometryData g, int part, int nu, int nc, FrameAt f, float uA, float uB)
        {
            int v0 = g.pos.Count, i0 = g.idx.Count;
            // tip spacing is squeezed so the rounded ends are well resolved
            float MapU(int i) { float x = (float)i / nu; float k = uA < 0 ? .5f - .5f * Mathf.Cos(Mathf.PI * x) : 1 - Mathf.Pow(1 - x, 1.5f); return Mathf.Lerp(uA, uB, k); }
            Vector3 P(float u, float a)
            {
                var r = f(u); float v = .5f - .5f * Mathf.Cos(a);
                float th = 5 * (.2969f * Mathf.Sqrt(v) - .1260f * v - .3516f * v * v + .2843f * v * v * v - .1036f * v * v * v * v); // NACA 4-digit, closed trailing edge
                return Vector3.Lerp(r.lead, r.trail, v) + r.thick * (th * r.t * Mathf.Sign(Mathf.Sin(a)) * (Mathf.Abs(Mathf.Sin(a)) < 1e-4f ? 0 : 1));
            }
            g.Surface(nu, nc * 2, MapU, j => Mathf.PI * j / nc, P, (u, a) => new Vector4(-P(u, a).x / L, 0, Mathf.Abs(u), .5f - .5f * Mathf.Cos(a)), (u, a) => Part(part, P(u, a)));
            Finish(g, v0, i0);
        }
        static float TipRound(float u, float from) => u <= from ? 1 : Mathf.Sqrt(Mathf.Max(0, 1 - Sq((u - from) / (1 - from))));

        static Frame FlipperFrame(float u, int sd)
        {
            float span = Mathf.Lerp(-.12f, 1, u), sp = Mathf.Max(0, span);
            var c = new Vector3(-3.55f - 1.75f * span - .95f * sp * sp, -.70f - 1.10f * span - .55f * sp * sp, 1.02f + 3.95f * span - .35f * sp * sp);
            float flare = 1 - M.Smooth(-.02f, .16f, span);
            float ch = Curves.Pchip(new[] { 0, .15f, .35f, .55f, .75f, .9f, 1f }, new[] { 1.02f, .98f, 1.06f, .98f, .80f, .60f, .46f }, sp) * TipRound(sp, .86f) * (1 + .12f * flare) + .004f;
            // leading edge tubercles: irregular rounded knobs, larger towards the wrist and tip
            float[] kn = { .13f, .22f, .32f, .41f, .50f, .585f, .665f, .74f, .81f, .875f, .93f }; float knob = 0;
            for (int i = 0; i < kn.Length; i++) knob += Mathf.Exp(-Sq((sp - kn[i]) / .020f)) * (i % 3 == 1 ? .13f : .085f);
            var chord = new Vector3(-.93f, -.20f, -.16f).normalized; var dir = new Vector3(-1.75f - 1.9f * sp, -1.10f - 1.1f * sp, 3.95f - .7f * sp).normalized;
            chord = (chord - dir * Vector3.Dot(chord, dir)).normalized; var n = Vector3.Cross(chord, dir);
            float trailWave = .025f * Mathf.Sin(sp * 23) * M.Window(.1f, .3f, .85f, .97f, sp);
            Vector3 S(Vector3 v) => new Vector3(v.x, v.y, v.z * sd);
            return new Frame { lead = S(c - chord * (.36f * ch + knob * Mathf.Min(1, ch * 2))), trail = S(c + chord * (.64f * ch + trailWave)), thick = S(n), t = ch * Mathf.Lerp(.23f, .13f, sp) * (1 + .35f * flare) + .01f * knob };
        }
        static Frame FlukeFrame(float u)
        {
            float a = Mathf.Abs(u), sg = Mathf.Sign(u), z = 2.35f * u;
            float le = -13.02f - .30f * M.Smooth(0, .12f, a) - 1.42f * Mathf.Pow(a, 1.35f);
            float te = -14.14f - .52f * M.Smooth(0, .20f, a) - .10f * Mathf.Sin(a * Mathf.PI) - .38f * a * a + .030f * Mathf.Sin(a * 41) * M.Window(.1f, .2f, .85f, .97f, a);
            float tip = TipRound(a, .80f); float mid = Mathf.Lerp(le, te, .62f); le = Mathf.Lerp(mid, le, tip); te = Mathf.Lerp(mid, te, tip); if (le - te < .004f) te = le - .004f;
            float y = Center(1) + .06f * a * a - .02f; float root = 1 - M.Smooth(0, .22f, a);
            return new Frame { lead = new Vector3(le, y, z), trail = new Vector3(te, y + .02f * sg * 0, z), thick = Vector3.up, t = Mathf.Lerp(.17f, .035f, Mathf.Pow(a, .7f)) * Mathf.Max(.05f, tip) + .10f * root };
        }
        static Frame DorsalFrame(float u)
        {
            float h = Mathf.Lerp(-.22f, .50f, u), r = 1 - M.Smooth(0, .5f, u); float le = -8.05f - 1.45f * Mathf.Pow(u, 1.15f), te = -9.95f + .32f * Mathf.Sin(u * 2.6f) - .02f * u; float tip = TipRound(u, .82f);
            float mid = Mathf.Lerp(le, te, .6f); le = Mathf.Lerp(mid, le, tip); te = Mathf.Lerp(mid, te, tip); if (le - te < .004f) te = le - .004f;
            float by = Center(.63f) + Top(.63f); float slope = .10f; // follow the back's slope
            return new Frame { lead = new Vector3(le, by + h + slope * .6f, 0), trail = new Vector3(te, by + h - slope, 0), thick = Vector3.forward, t = (.10f + .30f * r * r) * Mathf.Max(.08f, tip) };
        }
        /// True when a fin sample lies inside the body and would therefore never be visible.
        public static bool InsideBody(Vector3 p, float part)
        {
            if (part < .5f || part > 4.5f) return false; float s = -p.x / L; if (s < 0 || s > 1) return false;
            float y = p.y - Center(s), h = y >= 0 ? Top(s) : Bottom(s); return Sq(y / h) + Sq(p.z / Width(s)) < 1f;
        }
    }

    /// CPU reference of Shaders/WhaleSwim.hlsl. Keep both in sync; PlayMode tests compare them.
    public static class WhaleSwim
    {
        public const float Omega = 1.9f;
        public static Vector3 Deform(Vector3 p, float part, float t, float bend = 0)
        {
            float w = t * Omega;
            if (part > 1.5f && part < 3.5f)
            {
                float sd = part < 2.5f ? 1 : -1, z = p.z * sd, sp = Mathf.Max(z - 1f, 0), k = M.Smooth(0, 1.1f, sp);
                float a = (.26f * Mathf.Sin(w * .5f + .6f - sp * .28f) + .04f) * k; float y = p.y + .78f, zz = z - 1f, sa = Mathf.Sin(a), ca = Mathf.Cos(a);
                p.y = -.78f + y * ca + zz * sa; z = 1f + zz * ca - y * sa; p.z = z * sd; p.x -= sp * .09f * Mathf.Sin(w * .5f - .5f) * k;
            }
            float d = -p.x, s = Mathf.Max(d / WhaleGeometry.L, 0); float A = .05f + 1.15f * Mathf.Pow(s, 2.2f), dA = 1.15f * 2.2f * Mathf.Pow(s, 1.2f) / WhaleGeometry.L;
            const float pivot = 13.1f; float e = Mathf.Max(d - pivot, 0); float dm = Mathf.Min(d, pivot);
            if (e > 0) { float sm = pivot / WhaleGeometry.L; A = .05f + 1.15f * Mathf.Pow(sm, 2.2f); dA = 1.15f * 2.2f * Mathf.Pow(sm, 1.2f) / WhaleGeometry.L; }
            float ph = dm * .30f - w, yc = A * Mathf.Sin(ph), slope = Mathf.Atan(dA * Mathf.Sin(ph) + A * .30f * Mathf.Cos(ph));
            float bx = -dm + p.y * Mathf.Sin(slope), by = yc + p.y * Mathf.Cos(slope);
            if (e > 0) { float b = slope + .42f * Mathf.Cos(ph + .5f) * M.Smooth(0, .5f, e); bx = -dm - e * Mathf.Cos(b) + p.y * Mathf.Sin(b); by = yc + e * Mathf.Sin(b) + p.y * Mathf.Cos(b); }
            float q = Mathf.Max(d - 4, 0); return new Vector3(bx, by, p.z + bend * q * q * .01f);
        }
    }
}
