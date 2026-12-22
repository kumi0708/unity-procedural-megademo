using System;

namespace Megademo
{
    /// The only time source of the demo. Seconds as double; no accumulation of Time.time anywhere else.
    public sealed class DemoClock
    {
        public const double Duration = 180.0;
        public static readonly float[] Speeds = { 0.25f, 0.5f, 1f, 2f };

        public double Time { get; private set; }
        public float Speed { get; private set; } = 1f;
        public bool Paused { get; set; }
        public bool Loop { get; set; } = true;
        public int SeekVersion { get; private set; }
        public int LoopCount { get; private set; }
        public bool Ended { get; private set; }

        public void SetSpeed(float s) => Speed = Math.Clamp(s, -2f, 4f);
        public void CycleSpeed()
        {
            int i = Array.IndexOf(Speeds, Speed);
            Speed = Speeds[(i + 1) % Speeds.Length];
        }

        // Exploration: time swings back and forth inside [regionA, regionB]. Every chapter is a pure function of time, so this is seamless.
        double regionA, regionB; int dir = 1; public bool HasRegion { get; private set; }
        public void SetRegion(double a, double b) { regionA = a; regionB = Math.Max(a + .1, b); HasRegion = true; dir = 1; }
        public void ClearRegion() { HasRegion = false; dir = 1; }

        public void Tick(double realDelta)
        {
            if (Paused || realDelta <= 0) return;
            if (HasRegion)
            {
                // ease near both ends so the turn is not visible as a jolt
                double edge = Math.Min(Time - regionA, regionB - Time), ease = Math.Clamp(.12 + edge / .8, .12, 1);
                Time += realDelta * Speed * dir * ease; if (Time >= regionB) { Time = regionB; dir = -1; } else if (Time <= regionA) { Time = regionA; dir = 1; } return;
            }
            Time += realDelta * Speed;
            if (Time >= Duration)
            {
                if (Loop) { Time %= Duration; LoopCount++; SeekVersion++; }
                else { Time = Duration; Ended = true; Paused = true; }
            }
            else if (Time < 0) { Time = 0; Paused = true; }
        }

        /// Small corrections from the audio clock; does not count as a seek.
        public void Nudge(double delta) { if (!Paused) Time = Math.Clamp(Time + delta, 0, Duration - 1e-6); }

        public void Seek(double t)
        {
            if (double.IsNaN(t)) t = 0;
            Time = Math.Clamp(t, 0, Duration - 1e-4);
            Ended = false;
            SeekVersion++;
        }
        public void Step(double d) => Seek(Time + d);
    }

    public static class Chapters
    {
        public static readonly string[] Names = { "Origin", "Genesis", "Life", "Civilization", "Collapse", "Beyond", "Return" };
        public static readonly double[] Starts = { 0, 20, 50, 80, 110, 140, 170, 180 };
        public const double Bpm = 96;
        public const int Bars = 72;
        public static int Count => Names.Length;

        public static int At(double t)
        {
            for (int i = Count - 1; i > 0; i--) if (t >= Starts[i]) return i;
            return 0;
        }
        public static int Parse(string name)
        {
            for (int i = 0; i < Count; i++) if (string.Equals(Names[i], name, StringComparison.OrdinalIgnoreCase)) return i;
            return int.TryParse(name, out var n) && n >= 1 && n <= Count ? n - 1 : -1;
        }
    }

    /// Seeds derived from (chapter, kind, id) so generation order never changes results.
    public static class Seeds
    {
        public const uint Master = 0x9E3779B9u;
        public static uint Derive(int chapter, string kind, int id = 0)
        {
            uint h = 2166136261u ^ Master;
            void Mix(uint v) { h ^= v; h *= 16777619u; h ^= h >> 13; }
            Mix((uint)chapter + 1);
            foreach (char c in kind) Mix(c);
            Mix((uint)id * 0x85EBCA6Bu + 1);
            h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15;
            return h == 0 ? 1u : h;
        }
        public static Unity.Mathematics.Random Rng(int chapter, string kind, int id = 0) => new Unity.Mathematics.Random(Derive(chapter, kind, id));
    }
}
