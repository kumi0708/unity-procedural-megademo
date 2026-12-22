using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Megademo
{
    /// Original score, synthesised sample by sample: 48 kHz stereo, 96 BPM, 72 bars = 180 s.
    /// Every chapter restates the same eight-note theme with a different instrumentation.
    public static class ScoreSynth
    {
        public const int Rate = 48000; public const double Seconds = 180, Beat = 60.0 / Chapters.Bpm, Bar = Beat * 4;
        public static readonly int Samples = (int)(Seconds * Rate);
        // theme as (beat, midi, beats); resolves only in the last chapter
        static readonly (double b, int n, double d)[] Theme = { (0, 74, 1.5), (1.5, 81, 2.0), (3.5, 79, .5), (4, 77, 1.5), (5.5, 76, 2.5), (8, 74, 1.5), (9.5, 77, 2), (11.5, 76, .5), (12, 72, 1.5), (13.5, 69, 2.5) };

        sealed class Bus
        {
            public readonly float[] l = new float[Samples], r = new float[Samples], sl = new float[Samples], sr = new float[Samples];
            public void Add(int i, float a, float pan, float send) { if ((uint)i >= (uint)Samples) return; float gl = (float)Math.Sqrt(.5 * (1 - pan)), gr = (float)Math.Sqrt(.5 * (1 + pan)); l[i] += a * gl; r[i] += a * gr; sl[i] += a * gl * send; sr[i] += a * gr * send; }
        }
        static double F(double midi) => 440 * Math.Pow(2, (midi - 69) / 12);
        static double BarT(double bar, double beat = 0) => bar * Bar + beat * Beat;
        sealed class Rnd { uint s; public Rnd(uint seed) { s = seed | 1; } public float N() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s / 2147483648f - 1; } public float U() => N() * .5f + .5f; }
        static float Blep(double p, double dt) { if (p < dt) { p /= dt; return (float)(p + p - p * p - 1); } if (p > 1 - dt) { p = (p - 1) / dt; return (float)(p * p + p + p + 1); } return 0; }
        static float Env(double t, double dur, double a, double r) => (float)(Math.Min(1, t / a) * (t > dur ? Math.Max(0, 1 - (t - dur) / r) : 1));
        struct Svf { double a, b; public float Low(double x, double cut, double q) { double g = Math.Tan(Math.PI * Math.Min(cut, 20000) / Rate), k = 1 / q, h = 1 / (1 + g * (g + k)); double v3 = x - b, v1 = h * (a + g * v3), v2 = b + g * v1; a = 2 * v1 - a; b = 2 * v2 - b; return (float)v2; } public float Band(double x, double cut, double q) { double g = Math.Tan(Math.PI * Math.Min(cut, 20000) / Rate), k = 1 / q, h = 1 / (1 + g * (g + k)); double v3 = x - b, v1 = h * (a + g * v3), v2 = b + g * v1; a = 2 * v1 - a; b = 2 * v2 - b; return (float)(v1 * k); } public float High(double x, double cut, double q) { double g = Math.Tan(Math.PI * Math.Min(cut, 20000) / Rate), k = 1 / q, h = 1 / (1 + g * (g + k)); double v3 = x - b, v1 = h * (a + g * v3), v2 = b + g * v1; a = 2 * v1 - a; b = 2 * v2 - b; return (float)(x - k * v1 - v2); } }

        // ---- instruments -------------------------------------------------------------------------------------------
        static void Pad(Bus o, double t0, double dur, double midi, float vol, double cutA, double cutB, double atk = 1.2, double rel = 2.0, float width = .8f, float send = .5f)
        {
            int n0 = (int)(t0 * Rate), n = (int)((dur + rel) * Rate); double f = F(midi); var ph = new double[5]; double[] det = { -.13, -.06, 0, .07, .14 }; var rn = new Rnd((uint)(midi * 977 + t0 * 131)); for (int k = 0; k < 5; k++) ph[k] = rn.U(); var fl = new Svf(); var fr = new Svf(); 
            var inc = new double[5]; for (int k = 0; k < 5; k++) inc[k] = f * Math.Pow(2, det[k] / 12) / Rate;
            for (int i = 0; i < n; i++)
            {
                int j = n0 + i; if (j < 0) continue; if (j >= Samples) break; double t = (double)i / Rate; float l = 0, r = 0;
                for (int k = 0; k < 5; k++) { ph[k] += inc[k]; if (ph[k] >= 1) ph[k] -= 1; float v = (float)(2 * ph[k] - 1) - Blep(ph[k], inc[k]); float p = (k - 2) * .5f * width; l += v * (1 - p); r += v * (1 + p); }
                double cut = cutA + (cutB - cutA) * Math.Min(1, t / dur) + 120 * Math.Sin(t * 1.3 + midi); float e = Env(t, dur, atk, rel); e *= e; float a = vol * .1f * e; l = fl.Low(l, cut, .8) * a; r = fr.Low(r, cut, .8) * a;
                o.l[j] += l; o.r[j] += r; o.sl[j] += l * send; o.sr[j] += r * send;
            }
        }
        static void Bell(Bus o, double t0, double midi, float vol, float pan, double decay = 2.4, double ratio = 3.5, double index = 2.2, float send = .6f)
        {
            int n0 = (int)(t0 * Rate), n = (int)(decay * 3 * Rate); double w = 2 * Math.PI * F(midi) / Rate;
            for (int i = 0; i < n; i++) { double t = (double)i / Rate, e = Math.Exp(-t / decay * 2.2), m = Math.Exp(-t / decay * 6); double v = Math.Sin(w * i + index * m * Math.Sin(w * ratio * i)) + .35 * Math.Sin(w * 2.001 * i) * m; o.Add(n0 + i, (float)(v * e * Math.Min(1, t * 400)) * vol * .3f, pan, send); }
        }
        static void Keys(Bus o, double t0, double dur, double midi, float vol, float pan, float send = .45f)
        {
            double f = F(midi); int n0 = (int)(t0 * Rate), n = (int)((dur + 1.2) * Rate);
            for (int i = 0; i < n; i++) { double t = (double)i / Rate, v = 0; for (int h = 1; h <= 7; h++) { double fh = f * h * Math.Sqrt(1 + .0004 * h * h); if (fh > 16000) break; v += Math.Sin(2 * Math.PI * fh * t) * Math.Exp(-t * (.9 + h * .75)) / (h * (1 + .25 * h)); } double e = t > dur ? Math.Exp(-(t - dur) * 5) : 1; o.Add(n0 + i, (float)(v * e * Math.Min(1, t * 250)) * vol * .42f, pan, send); }
        }
        static void Pluck(Bus o, double t0, double midi, float vol, float pan, double cut, double decay = .28, float send = .3f)
        {
            double inc = F(midi) / Rate, inc2 = inc * 1.006, p = .1, q = .6; int n0 = (int)(t0 * Rate), n = (int)(decay * 5 * Rate); var f = new Svf();
            for (int i = 0; i < n; i++) { double t = (double)i / Rate; p += inc; if (p >= 1) p--; q += inc2; if (q >= 1) q--; float v = (float)(2 * p - 1) - Blep(p, inc) + (float)(2 * q - 1) - Blep(q, inc2); double e = Math.Exp(-t / decay); v = f.Low(v, 140 + cut * e * e, 1.6); o.Add(n0 + i, v * (float)(e * Math.Min(1, t * 500)) * vol * .24f, pan, send); }
        }
        static void Bass(Bus o, double t0, double dur, double midi, float vol, double cut, float drive = 1.4f)
        {
            double inc = F(midi) / Rate, p = 0; int n0 = (int)(t0 * Rate), n = (int)((dur + .05) * Rate); var f = new Svf();
            for (int i = 0; i < n; i++) { double t = (double)i / Rate; p += inc; if (p >= 1) p--; float v = (float)(2 * p - 1) - Blep(p, inc); v = f.Low(v, 60 + cut * Math.Exp(-t * 9), 1.9) + .8f * (float)Math.Sin(2 * Math.PI * p); v = (float)Math.Tanh(v * drive); o.Add(n0 + i, v * Env(t, dur, .004, .05) * vol * .34f, 0, .02f); }
        }
        static void Lead(Bus o, double t0, double dur, double midi, float vol, float pan, double cut = 3800, float send = .4f)
        {
            double f0 = F(midi), p = 0, q = .3, z = .7; int n0 = (int)(t0 * Rate), n = (int)((dur + .25) * Rate); var fl = new Svf();
            for (int i = 0; i < n; i++) { double t = (double)i / Rate, vib = 1 + .0045 * Math.Sin(t * 33) * Math.Min(1, t * 2.5), inc = f0 * vib / Rate; p += inc; if (p >= 1) p--; q += inc * 1.007; if (q >= 1) q--; z += inc * .5; if (z >= 1) z--; float v = (float)(2 * p - 1) - Blep(p, inc) + (float)(2 * q - 1) - Blep(q, inc) + (z < .5 ? .5f : -.5f); v = fl.Low(v, cut * (.45 + .55 * Math.Min(1, t * 6)), 1.1); o.Add(n0 + i, v * Env(t, dur, .015, .25) * vol * .17f, pan, send); }
        }
        static void Kick(Bus o, double t0, float vol, double tail = .32) { int n0 = (int)(t0 * Rate), n = (int)(tail * 3 * Rate); double ph = 0; for (int i = 0; i < n; i++) { double t = (double)i / Rate; ph += (46 + 150 * Math.Exp(-t * 38)) / Rate; double v = Math.Sin(2 * Math.PI * ph) * Math.Exp(-t / tail * 1.6) + .35 * Math.Exp(-t * 900); o.Add(n0 + i, (float)Math.Tanh(v * 1.7) * vol * .62f, 0, .02f); } }
        static void Noise(Bus o, double t0, double dur, float vol, double cutA, double cutB, double q, int mode, double atk, double decay, float pan, float send, uint seed)
        {
            int n0 = (int)(t0 * Rate), n = (int)(dur * Rate); var r = new Rnd(seed); var f = new Svf(); var g = new Svf(); bool stereo = pan > 1; 
            for (int i = 0; i < n; i++) { int j = n0 + i; if (j < 0) { r.N(); continue; } if (j >= Samples) break; double t = (double)i / Rate, u = t / dur, c = cutA * Math.Pow(cutB / cutA, u); float x = r.N(), v = mode == 0 ? f.Low(x, c, q) : mode == 1 ? f.Band(x, c, q) : f.High(x, c, q); float e = (float)(Math.Min(1, t / atk) * Math.Exp(-Math.Max(0, t - atk) / decay) * Math.Min(1, (dur - t) * 20)); if (stereo) { float y = r.N(), w = mode == 0 ? g.Low(y, c, q) : mode == 1 ? g.Band(y, c, q) : g.High(y, c, q); o.l[j] += v * e * vol; o.r[j] += w * e * vol; o.sl[j] += v * e * vol * send; o.sr[j] += w * e * vol * send; } else o.Add(j, v * e * vol, pan, send); }
        }
        static void Snare(Bus o, double t0, float vol, uint s) { Noise(o, t0, .32, .55f * vol, 2600, 1500, .7, 1, .001, .085, 0, .28f, s); int n0 = (int)(t0 * Rate); for (int i = 0; i < 9000; i++) { double t = (double)i / Rate; o.Add(n0 + i, (float)(Math.Sin(2 * Math.PI * (178 + 60 * Math.Exp(-t * 60)) * t) * Math.Exp(-t * 26)) * vol * .28f, 0, .15f); } }
        static void Hat(Bus o, double t0, float vol, bool open, float pan, uint s) => Noise(o, t0, open ? .30 : .07, .22f * vol, 8200, 9000, .8, 2, .0008, open ? .10 : .018, pan, .06f, s);
        static void Tom(Bus o, double t0, double hz, float vol, float pan) { int n0 = (int)(t0 * Rate); double ph = 0; for (int i = 0; i < Rate; i++) { double t = (double)i / Rate; ph += hz * (1 + .7 * Math.Exp(-t * 22)) / Rate; o.Add(n0 + i, (float)(Math.Sin(2 * Math.PI * ph) * Math.Exp(-t * 5.2)) * vol * .5f, pan, .35f); } }
        static void Impact(Bus o, double t0, float vol, uint s) { int n0 = (int)(t0 * Rate); double ph = 0; for (int i = 0; i < Rate * 5; i++) { double t = (double)i / Rate; ph += (27 + 70 * Math.Exp(-t * 7)) / Rate; o.Add(n0 + i, (float)(Math.Tanh(Math.Sin(2 * Math.PI * ph) * 2) * Math.Exp(-t * .95)) * vol * .6f, 0, .25f); } Noise(o, t0, 4.5, .55f * vol, 5200, 130, .6, 0, .002, .9, 2, .6f, s); }
        static void Riser(Bus o, double t0, double dur, float vol, uint s) { Noise(o, t0, dur, .30f * vol, 260, 7800, 1.4, 1, dur * .98, .1, 2, .4f, s); int n0 = (int)(t0 * Rate), n = (int)(dur * Rate); double p = 0; for (int i = 0; i < n; i++) { double u = (double)i / n; p += 90 * Math.Pow(8, u) / Rate; o.Add(n0 + i, (float)(Math.Sin(2 * Math.PI * p) * u * u) * vol * .07f, (float)Math.Sin(u * 20) * .5f, .5f); } }
        /// Humpback-like phrase: gliding harmonic voice through moving formants. Synthetic, not a recording.
        static void Whale(Bus o, double t0, double dur, double f0, double f1, double f2, float vol, float pan)
        {
            int n0 = (int)(t0 * Rate), n = (int)(dur * Rate); double p = 0; var a = new Svf(); var b = new Svf(); var r = new Rnd((uint)(t0 * 991));
            for (int i = 0; i < n; i++) { double t = (double)i / Rate, u = t / dur, f = (1 - u) * (1 - u) * f0 + 2 * u * (1 - u) * f1 + u * u * f2; f *= 1 + .018 * Math.Sin(t * 27 * (1 + .3 * u)) + .006 * r.N(); p += f / Rate; double w = 2 * Math.PI * p, v = Math.Sin(w) + .55 * Math.Sin(2 * w + .4) + .34 * Math.Sin(3 * w) + .16 * Math.Sin(4 * w + 1) + .10 * Math.Sin(6 * w); v = Math.Tanh(v * 1.1) * (1 + .22 * Math.Sin(t * 61 * (1 - u * .4))); double e = Math.Pow(Math.Sin(Math.PI * Math.Pow(u, .7)), 1.3); float x = a.Band(v, 420 + 520 * Math.Sin(Math.PI * u), 1.6) + .5f * b.Low(v, 340, .9); o.Add(n0 + i, x * (float)e * vol * .30f, pan + .25f * (float)Math.Sin(t), 1.0f); }
        }
        static void Drone(Bus o, double t0, double dur, double midi, float vol, double atk, double rel) { double w = 2 * Math.PI * F(midi) / Rate; int n0 = (int)(t0 * Rate), n = (int)((dur + rel) * Rate); for (int i = 0; i < n; i++) { double t = (double)i / Rate; double v = Math.Sin(w * i) + .5 * Math.Sin(w * 1.003 * i + 1) + .28 * Math.Sin(w * 2.002 * i) * (1 + Math.Sin(t * .7)) + .12 * Math.Sin(w * 3.01 * i) * (1 + Math.Sin(t * 1.13 + 2)); o.Add(n0 + i, (float)v * Env(t, dur, atk, rel) * vol * .16f, .3f * (float)Math.Sin(t * .31), .25f); } }
        static void Chord(Bus o, double bar, double bars, int[] notes, float vol, double c0, double c1, double atk = .8, double rel = 1.8) { foreach (int n in notes) Pad(o, BarT(bar), bars * Bar, n, vol, c0, c1, atk, rel); }
        static void PlayTheme(double bar, int transpose, Action<double, double, int> f, int from = 0, int to = 99, double stretch = 1) { for (int i = from; i < Math.Min(to, Theme.Length); i++) f(BarT(bar) + Theme[i].b * Beat * stretch, Theme[i].d * Beat * stretch, Theme[i].n + transpose); }

        static readonly int[] Dm = { 50, 57, 62, 65, 69 }, Bb = { 46, 58, 62, 65, 69 }, FM = { 53, 57, 60, 65, 72 }, C = { 48, 55, 60, 64, 67 }, Gm = { 43, 58, 62, 67, 69 }, Am = { 45, 57, 60, 64, 67 }, Eb = { 51, 58, 62, 67, 70 }, D = { 50, 57, 62, 66, 69, 76 }, A7 = { 45, 57, 61, 64, 67 };

        // ---- chapters ----------------------------------------------------------------------------------------------
        static void Origin(Bus o)
        {
            Drone(o, 0, 19, 26, .9f, 4, 3); Drone(o, 2.5, 17, 38, .55f, 5, 3); Drone(o, 7.5, 12, 33, .45f, 3, 3);
            for (int i = 0; i < 9; i++) Bell(o, i * Beat * 1.0 + (i > 4 ? Beat : 0), 86 - (i % 3) * 5, .10f + .02f * i, (i % 2) * .8f - .4f, 1.6);           // pulse of the first light
            Impact(o, BarT(2), .42f, 11); Riser(o, BarT(1), Bar, .7f, 5);
            Chord(o, 2, 2, Dm, .55f, 300, 1100, 1.5, 2.5); Chord(o, 4, 2, Bb, .6f, 500, 1500, 1.2, 2.5); Chord(o, 6, 1, Gm, .65f, 700, 1800); Chord(o, 7, 1, A7, .7f, 800, 3200, .6, .6);
            PlayTheme(3, 0, (t, d, n) => { Bell(o, t, n + 12, .34f, .3f, 2.8); Bell(o, t + Beat * .75, n + 24, .09f, -.5f, 1.6); }, 0, 10);
            Noise(o, BarT(4.8), Bar * 2.2, .10f, 90, 420, 2.5, 1, 2.6, 2.0, 2, .5f, 21); Riser(o, BarT(6), Bar * 2, 1.0f, 7);
        }
        static void Genesis(Bus o)
        {
            Impact(o, BarT(8), .75f, 12); int[][] ch = { Dm, Bb, FM, C, Dm, Bb, Gm, A7, Bb, C, D, D };
            for (int i = 0; i < 12; i++) Chord(o, 8 + i, 1, ch[i], i < 8 ? .62f : .8f, 600 + i * 90, 1200 + i * 190, .35, 1.4);
            for (int i = 0; i < 12; i++) Drone(o, BarT(8 + i), Bar * .9, ch[i][0] - 12, .55f, .15, .5);
            for (int b = 3; b < 11; b++) for (int k = 0; k < 16; k++) { var c = ch[b]; int nt = c[(k * 3 + b) % c.Length] + 12 + (k % 8 == 5 ? 12 : 0); Pluck(o, BarT(8 + b, k * .25), nt, .28f + (k % 4 == 0 ? .14f : 0), (float)Math.Sin(k * 1.7) * .7f, 1500 + b * 260, .22, .45f); }
            PlayTheme(12, 0, (t, d, n) => { Lead(o, t, d, n, .42f, -.1f, 2200, .6f); Keys(o, t, d, n - 12, .3f, .2f); });
            for (int b = 3; b < 8; b++) { Tom(o, BarT(8 + b), 62, .65f, 0); Tom(o, BarT(8 + b, 2.5), 78, .38f, -.4f); Tom(o, BarT(8 + b, 3), 92, .42f, .4f); if (b > 5) for (int k = 0; k < 4; k++) Tom(o, BarT(8 + b, 3 + k * .25), 100 + 14 * k, .28f, .3f * k - .4f); }
            Impact(o, BarT(15.2), .55f, 13); Noise(o, BarT(15), 12.5, .16f, 700, 380, .5, 0, 3, 14, 2, .2f, 31); for (int k = 0; k < 4; k++) Noise(o, BarT(15.4 + k * .85), 3.6, .15f, 2400, 300, .5, 0, 1.3, .9, k % 2 * .8f - .4f, .3f, (uint)(41 + k));
            Riser(o, BarT(17.8), Bar * .8, .5f, 8); Noise(o, 46.6, 3.6, .8f, 2600, 90, .7, 0, .03, 1.3, 2, .5f, 51);
        }
        static void Life(Bus o)
        {
            int[][] ch = { Gm, Gm, Dm, Bb, Gm, Eb, Bb, FM, Gm, Eb, Bb, A7 };
            for (int i = 0; i < 12; i++) { Chord(o, 20 + i, 1, ch[i], .62f, 260 + i * 45, 420 + i * 75, 1.1, 2.4); Drone(o, BarT(20 + i), Bar, ch[i][0] - 12 < 30 ? ch[i][0] : ch[i][0] - 12, .6f, .5, 1.2); }
            Whale(o, 51.4, 3.2, 150, 330, 210, .95f, -.4f); Whale(o, 55.4, 2.4, 260, 180, 420, .75f, .4f); Whale(o, 58.4, 4.2, 120, 260, 95, 1.1f, 0); Whale(o, 63.2, 2.2, 340, 520, 260, .7f, .3f); Whale(o, 66.0, 3.8, 110, 90, 240, 1.0f, -.2f); Whale(o, 70.6, 2.8, 300, 640, 380, .65f, .1f); Whale(o, 75.0, 4.0, 180, 420, 720, .7f, 0);
            PlayTheme(23, -12, (t, d, n) => Keys(o, t, d * 1.4, n, .50f, -.15f, .8f)); PlayTheme(27, 0, (t, d, n) => { Keys(o, t, d * 1.4, n, .45f, .15f, .8f); Bell(o, t, n + 12, .07f, -.3f, 1.8); });
            for (int i = 0; i < 40; i++) { var r = new Rnd((uint)(900 + i * 37)); r.N(); double t = 50 + 28 * r.U(); int m = (int)(70 + r.U() * 18); Bubble(o, t, m, .05f + .05f * r.U(), r.N() * .8f); }
            for (int b = 9; b < 12; b++) for (int k = 0; k < 16; k++) { var c = ch[b]; Bell(o, BarT(20 + b, k * .25), c[1 + k * 3 % 4] + 24, .035f + .03f * (b - 8), (float)Math.Sin(k * 2.1) * .8f, .7, 2, 1.2); }
            Noise(o, 50, 29, .07f, 190, 240, .6, 0, 2, 40, 2, .1f, 61); Riser(o, BarT(30), Bar * 2, .8f, 9);
            for (int i = 0; i < 8; i++) { Kick(o, BarT(24 + i), .22f, .5); Kick(o, BarT(24 + i) + .24, .12f, .5); } // heartbeat
        }
        static void Bubble(Bus o, double t0, int m, float v, float pan) { int n0 = (int)(t0 * Rate); double p = 0; for (int i = 0; i < 6000; i++) { double t = (double)i / Rate; p += F(m) * (1 + t * 7) / Rate; o.Add(n0 + i, (float)(Math.Sin(2 * Math.PI * p) * Math.Exp(-t * 38)) * v, pan, .5f); } }
        static void Civilization(Bus o, Bus beat)
        {
            Impact(o, BarT(32), .7f, 14); int[][] ch = { Dm, Dm, Bb, C, Dm, Am, Bb, C, Dm, FM, Bb, A7 };
            for (int i = 0; i < 12; i++)
            {
                var c = ch[i]; double b = 32 + i; Chord(o, b, 1, c, i < 3 ? .36f : .42f, 500 + i * 120, 1300 + i * 170, .05, .8); int root = c[0] - 12 < 33 ? c[0] : c[0] - 12;
                for (int k = 0; k < 16; k++) { if (i < 1 && k < 8) continue; int nt = root + (k % 8 == 3 || k % 8 == 6 ? 12 : k % 16 == 14 ? 7 : 0); Bass(o, BarT(b, k * .25), .13, nt, .60f, 500 + 120 * i + (k % 4 == 2 ? 500 : 0)); }
                if (i >= 1) for (int k = 0; k < 4; k++) Kick(beat, BarT(b, k), .95f);
                if (i >= 3) { Snare(beat, BarT(b, 1), .7f, (uint)(100 + i)); Snare(beat, BarT(b, 3), .74f, (uint)(200 + i)); if (i % 4 == 3) for (int k = 0; k < 4; k++) Snare(beat, BarT(b, 3 + k * .25), .3f + k * .1f, (uint)(230 + k + i)); }
                if (i >= 2) for (int k = 0; k < 16; k++) Hat(beat, BarT(b, k * .25), k % 4 == 2 ? .9f : .45f + .2f * (k % 2), k % 8 == 6, k % 2 * .5f - .25f, (uint)(300 + k + i * 16));
                for (int k = 0; k < 16; k++) if ((k * 5 + i) % 3 != 0) Pluck(o, BarT(b, k * .25), c[1 + (k * 2 + i) % 4] + 12, .20f, (float)Math.Cos(k * 2.3) * .8f, 1600 + 260 * i, .13, .35f);
            }
            PlayTheme(36, 0, (t, d, n) => Lead(o, t, d, n, .58f, 0, 3600)); PlayTheme(40, 0, (t, d, n) => { Lead(o, t, d, n, .60f, -.2f, 4600); Lead(o, t, d, n + (n % 12 == 9 || n % 12 == 2 ? 3 : 4), .30f, .4f, 3600); });
            Noise(o, 100.5, 9.6, .085f, 3200, 2600, .4, 2, 2.0, 20, 2, .05f, 71); Riser(o, BarT(42), Bar * 2, 1.2f, 10);
        }
        static void Collapse(Bus o, Bus beat)
        {
            Impact(o, 110, 1.0f, 15); Impact(o, 116, 1.15f, 16); Impact(o, 121.25, .65f, 17); Impact(o, 125, .8f, 18); int[] roots = { 26, 26, 26, 27, 26, 25, 22, 24, 26, 26, 22, 33 };
            Noise(o, 110.2, 5.7, .16f, 60, 900, 3.0, 1, 5.4, .2, 2, .4f, 81); // the light wave charging up
            for (int i = 0; i < 8; i++)
            {
                double b = 44 + i; int r = roots[i]; Bass(o, BarT(b), Bar * .95, r + 12, .62f, 900, 3.2f); Drone(o, BarT(b), Bar, r + 12, .55f, .05, .4); foreach (int n in new[] { r + 36, r + 37 + (i % 2) * 5, r + 43 }) Pad(o, BarT(b), Bar, n, .42f, 700, 2200, .02, .6);
                if (i >= 2) { Kick(beat, BarT(b), 1.1f, .5); Kick(beat, BarT(b, 1.75), .7f, .4); Kick(beat, BarT(b, 2.5), .6f, .4); Snare(beat, BarT(b, 2), 1.0f, (uint)(400 + i)); Tom(beat, BarT(b, 3), 70, .8f, -.4f); Tom(beat, BarT(b, 3.25), 60, .8f, 0); Tom(beat, BarT(b, 3.5), 50, .9f, .4f); }
            }
            var rn = new Rnd(4242); for (int i = 0; i < 70; i++) { double t = 116.2 + 13 * Math.Pow(rn.U(), 1.4); float v = .10f + .28f * rn.U(); Noise(o, t, .5, v, 300 + 900 * rn.U(), 90, 1.2, 0, .002, .07 + .1 * rn.U(), rn.N() * .8f, .35f, (uint)(500 + i)); }
            Noise(o, 116.1, 13, .22f, 420, 90, .7, 0, .5, 5, 2, .3f, 91);
            Chord(o, 52, 2, Bb, .5f, 400, 1500, 1.8, 2.5); Chord(o, 54, 1, Gm, .5f, 900, 2400, .8, 2); Chord(o, 55, 1, A7, .6f, 1200, 4800, .6, .5); Drone(o, 130, 9.5, 34, .6f, 1.5, 1);
            PlayTheme(52, 0, (t, d, n) => { Bell(o, t, n + 12, .30f, .2f, 2.4); Keys(o, t, d, n, .34f, -.2f, .9f); }); Riser(o, BarT(54), Bar * 2, 1.2f, 19);
        }
        static void Beyond(Bus o, Bus beat)
        {
            Impact(o, 140, .95f, 20); Impact(o, 160, .8f, 22); int[][] ch = { Dm, Bb, FM, C, Dm, Bb, Gm, A7, Bb, C, Dm, A7 };
            for (int i = 0; i < 12; i++)
            {
                var c = ch[i]; double b = 56 + i; Chord(o, b, 1, c, .60f, 900 + i * 180, 2200 + i * 330, .03, .9); int root = c[0] - 12 < 33 ? c[0] : c[0] - 12; for (int k = 0; k < 16; k++) if (k % 4 != 0) Bass(o, BarT(b, k * .25), .14, root + (k % 4 == 3 ? 12 : 0), .60f, 1100);
                bool full = i < 11; if (full) for (int k = 0; k < 4; k++) Kick(beat, BarT(b, k), 1.0f); if (i >= 1) { Snare(beat, BarT(b, 1), .72f, (uint)(600 + i)); Snare(beat, BarT(b, 3), .76f, (uint)(640 + i)); }
                for (int k = 0; k < 16; k++) Hat(beat, BarT(b, k * .25), k % 4 == 2 ? 1f : .5f, k % 4 == 2, k % 2 * .5f - .25f, (uint)(700 + k + i * 16));
                for (int k = 0; k < 24; k++) { int nt = c[1 + k % 4] + 12 + 12 * (k / 4 % 3 == 2 ? 1 : 0); Pluck(o, BarT(b, k / 6.0), nt, .26f, (float)Math.Sin(k * 1.9) * .85f, 2400 + 380 * i, .12, .45f); }
            }
            PlayTheme(56, 0, (t, d, n) => { Lead(o, t, d, n, .68f, -.15f, 5200); Lead(o, t, d, n + 12, .26f, .3f, 6200); }); PlayTheme(60, 3, (t, d, n) => { Lead(o, t, d, n - 3, .70f, 0, 5600); Bell(o, t, n + 9, .16f, .4f, 1.6); }, 0, 10); PlayTheme(64, 0, (t, d, n) => { Lead(o, t, d, n, .62f, -.2f, 6000); Lead(o, t, d, n - 12, .4f, .3f, 4000); Bell(o, t, n + 24, .1f, 0, 1.6); });
            Riser(o, BarT(66), Bar * 2, 1.4f, 23);
        }
        static void Return(Bus o)
        {
            Impact(o, 170, .6f, 24); Chord(o, 68, 1, Bb, .62f, 2600, 1500, .05, 1.6); Chord(o, 69, 1, C, .56f, 1700, 1300, .3, 1.8); Chord(o, 70, 1.3, D, .62f, 1500, 380, .3, 1.6); Drone(o, 170, 5, 34, .5f, .1, .8); Drone(o, 175, 2.6, 38, .55f, .3, 2.0); Drone(o, 175, 2.6, 26, .55f, .3, 2.0);
            int[] last = { 74, 81, 79, 78, 76, 74 }; double[] at = { 0, 1.5, 3.5, 4, 6, 8 }; for (int i = 0; i < last.Length; i++) { Keys(o, BarT(68, at[i]), Beat * 2, last[i], .50f, 0, .9f); Bell(o, BarT(68, at[i]), last[i] + 12, .24f, .15f, 2.4); }
            for (int k = 0; k < 24; k++) Bell(o, 170 + 4.9 * Math.Pow(k / 24.0, .72), D[1 + k % 5] + 24, .07f, (float)Math.Sin(k * 1.3) * .9f * (1 - k / 24f), .8); Bell(o, 177.5, 86, .30f, 0, 1.3); // same pitch as the first light
        }

        // ---- mix ---------------------------------------------------------------------------------------------------
        static void Reverb(float[] l, float[] r, float gain, float[] ol, float[] or)
        {
            int[] d = { 1687, 1933, 2287, 2677, 3067, 3499, 3989, 4513 }; var buf = new float[8][]; var pos = new int[8]; var lp = new float[8]; for (int i = 0; i < 8; i++) buf[i] = new float[d[i]]; var v = new float[8]; const float fb = .865f, damp = .32f; int pre = 1100;
            var ap = new float[4][]; int[] ad = { 241, 557, 379, 683 }; var ai = new int[4]; for (int i = 0; i < 4; i++) ap[i] = new float[ad[i]]; float hl = 0, hr = 0;
            for (int n = 0; n < Samples; n++)
            {
                float a = n >= pre ? l[n - pre] : 0, b = n >= pre ? r[n - pre] : 0; for (int k = 0; k < 4; k++) { ref float x = ref (k < 2 ? ref a : ref b); float z = ap[k][ai[k]]; float y = -0.6f * x + z; ap[k][ai[k]] = x + .6f * y; ai[k] = (ai[k] + 1) % ad[k]; x = y; }
                float sum = 0; for (int k = 0; k < 8; k++) { v[k] = buf[k][pos[k]]; sum += v[k]; } sum *= .25f; float wl = 0, wr = 0;
                for (int k = 0; k < 8; k++) { float x = (v[k] - sum) * fb; lp[k] += (x - lp[k]) * (1 - damp); buf[k][pos[k]] = lp[k] + (k % 2 == 0 ? a : b); pos[k] = (pos[k] + 1) % d[k]; if (k % 2 == 0) wl += v[k]; else wr += v[k]; }
                hl += (wl - hl) * .012f; hr += (wr - hr) * .012f; ol[n] += (wl - hl) * gain; or[n] += (wr - hr) * gain;
            }
        }
        static void Delay(float[] l, float[] r, float gain, float[] ol, float[] or) { int d = (int)(Beat * .75 * Rate); var a = new float[Samples]; var b = new float[Samples]; for (int n = d; n < Samples; n++) { a[n] = l[n - d] + b[n - d] * .42f; b[n] = r[n - d] * .3f + a[n - d] * .42f; ol[n] += a[n] * gain; or[n] += b[n] * gain; } }

        public static float[] Render(out float peak, out float rms)
        {
            var tune = new Bus[7]; var drums = new Bus(); for (int i = 0; i < 7; i++) tune[i] = new Bus(); var d2 = new Bus(); var d3 = new Bus();
            Parallel.Invoke(new ParallelOptions { MaxDegreeOfParallelism = 4 }, () => Origin(tune[0]), () => Genesis(tune[1]), () => Life(tune[2]), () => Civilization(tune[3], drums), () => Collapse(tune[4], d2), () => Beyond(tune[5], d3), () => Return(tune[6]));
            var L = new float[Samples]; var R = new float[Samples]; var SL = new float[Samples]; var SR = new float[Samples]; float[] gain = { .95f, .92f, 1.05f, .80f, .82f, .74f, 1.0f };
            for (int c = 0; c < 7; c++) { var b = tune[c]; for (int i = 0; i < Samples; i++) { L[i] += b.l[i] * gain[c]; R[i] += b.r[i] * gain[c]; SL[i] += b.sl[i] * gain[c]; SR[i] += b.sr[i] * gain[c]; } }
            // sidechain: melodic material breathes with the kick in the two beat-driven chapters
            for (int i = 0; i < Samples; i++) { double t = (double)i / Rate; bool on = (t >= BarT(33) && t < 110) || (t >= 140 && t < BarT(67)); if (!on) continue; double p = t / Beat % 1; float g = 1 - .52f * (float)Math.Pow(Math.Max(0, 1 - p * 2.0), 1.6); L[i] *= g; R[i] *= g; SL[i] *= .5f + .5f * g; SR[i] *= .5f + .5f * g; }
            foreach (var b in new[] { drums, d2, d3 }) for (int i = 0; i < Samples; i++) { L[i] += b.l[i] * .82f; R[i] += b.r[i] * .82f; SL[i] += b.sl[i] * .8f; SR[i] += b.sr[i] * .8f; }
            tune = null; var el = new float[Samples]; var er = new float[Samples]; Delay(SL, SR, .16f, el, er); Reverb(SL, SR, .20f, el, er);
            var o = new float[Samples * 2]; float env = 0; double sum = 0; peak = 0; const float ceil = .89f; int look = 240; float dl = 0, dr = 0, xl = 0, xr = 0;
            for (int i = 0; i < Samples; i++) { float a = L[i] + el[i], b = R[i] + er[i]; dl = a - xl + .9995f * dl; xl = a; dr = b - xr + .9995f * dr; xr = b; L[i] = dl * 1.12f; R[i] = dr * 1.12f; }
            var g2 = new float[Samples + look]; for (int i = 0; i < Samples; i++) { float p = Math.Max(Math.Abs(L[i]), Math.Abs(R[i])); env = Math.Max(p, env * .99985f); g2[i] = env > ceil ? ceil / env : 1; } for (int i = Samples; i < g2.Length; i++) g2[i] = 1;
            float gs = 1; for (int i = 0; i < Samples; i++) { float want = Math.Min(g2[i], g2[Math.Min(i + look, Samples - 1)]); gs = want < gs ? gs + (want - gs) * .02f : gs + (want - gs) * .0004f; float t = (float)i / Rate, fade = Math.Min(1, t * 20) * (t > 178.6f ? Math.Max(0, 1 - (t - 178.6f) / 1.38f) : 1); float a = Soft(L[i] * gs) * fade, b = Soft(R[i] * gs) * fade; o[i * 2] = a; o[i * 2 + 1] = b; peak = Math.Max(peak, Math.Max(Math.Abs(a), Math.Abs(b))); sum += a * a + b * b; }
            rms = (float)Math.Sqrt(sum / (Samples * 2.0)); return o;
        }
        static float Soft(float x) { float a = Math.Abs(x); if (a < .8f) return x; return Math.Sign(x) * (.8f + .17f * (float)Math.Tanh((a - .8f) / .17f)); }

        public static void WriteWav(string path, float[] pcm)
        {
            using (var f = new System.IO.BinaryWriter(System.IO.File.Create(path)))
            {
                int bytes = pcm.Length * 2; f.Write(new[] { 'R', 'I', 'F', 'F' }); f.Write(36 + bytes); f.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(Rate); f.Write(Rate * 4); f.Write((short)4); f.Write((short)16); f.Write(new[] { 'd', 'a', 't', 'a' }); f.Write(bytes);
                var b = new byte[bytes]; for (int i = 0; i < pcm.Length; i++) { short s = (short)Math.Round(Math.Clamp(pcm[i], -1f, 1f) * 32767); b[i * 2] = (byte)s; b[i * 2 + 1] = (byte)(s >> 8); } f.Write(b);
            }
        }
    }
}
