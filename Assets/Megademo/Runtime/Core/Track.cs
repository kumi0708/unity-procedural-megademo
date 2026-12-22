using UnityEngine;

namespace Megademo
{
    /// Non-uniform cubic Hermite (Catmull-Rom style) key track. Pure function of time.
    public sealed class Track
    {
        readonly float[] t; readonly Vector3[] v; readonly Vector3[] m;
        public Track(params float[] keys) // t,x,y,z repeated
        {
            int n = keys.Length / 4;
            t = new float[n]; v = new Vector3[n]; m = new Vector3[n];
            for (int i = 0; i < n; i++) { t[i] = keys[i * 4]; v[i] = new Vector3(keys[i * 4 + 1], keys[i * 4 + 2], keys[i * 4 + 3]); }
            Tangents();
        }
        public static Track Scalar(params float[] keys)
        {
            var k = new float[keys.Length * 2];
            for (int i = 0; i < keys.Length / 2; i++) { k[i * 4] = keys[i * 2]; k[i * 4 + 1] = keys[i * 2 + 1]; }
            return new Track(k);
        }
        void Tangents()
        {
            int n = t.Length;
            for (int i = 0; i < n; i++)
            {
                if (n == 1) break;
                if (i == 0) m[i] = (v[1] - v[0]) / (t[1] - t[0]);
                else if (i == n - 1) m[i] = (v[i] - v[i - 1]) / (t[i] - t[i - 1]);
                else
                {
                    float a = t[i] - t[i - 1], b = t[i + 1] - t[i];
                    m[i] = ((v[i] - v[i - 1]) / a * b + (v[i + 1] - v[i]) / b * a) / (a + b);
                }
            }
        }
        public Vector3 At(double time)
        {
            float x = (float)time; int n = t.Length;
            if (x <= t[0]) return v[0];
            if (x >= t[n - 1]) return v[n - 1];
            int i = 0; while (x > t[i + 1]) i++;
            float h = t[i + 1] - t[i], u = (x - t[i]) / h, u2 = u * u, u3 = u2 * u;
            return v[i] * (2 * u3 - 3 * u2 + 1) + m[i] * (h * (u3 - 2 * u2 + u)) + v[i + 1] * (3 * u2 - 2 * u3) + m[i + 1] * (h * (u3 - u2));
        }
        public float F(double time) => At(time).x;
    }

    public static class M
    {
        public static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        public static float Smooth(float a, float b, double x) => Smooth(a, b, (float)x);
        /// Fade in over [a,b], out over [c,d].
        public static float Window(float a, float b, float c, float d, double x) => Smooth(a, b, x) * (1 - Smooth(c, d, x));
        public static float Pulse(double x, float at, float width) { float d = ((float)x - at) / width; return Mathf.Exp(-d * d); }
        public static Color C(float r, float g, float b) => new Color(r, g, b, 1);
    }
}
