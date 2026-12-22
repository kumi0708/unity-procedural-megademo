using UnityEngine;
namespace Megademo
{
    /// Plays the synthesised score and keeps it locked to DemoClock.
    public sealed class AudioDirector : System.IDisposable
    {
        readonly AudioSource src; readonly AudioClip clip; int seekSeen = -1; public bool Mute { get; set; }
        public double LastDrift { get; private set; } public double MaxDrift { get; private set; } public int Resyncs { get; private set; }
        public AudioDirector(GameObject go, AudioClip c, bool mute) { clip = c; Mute = mute; src = go.AddComponent<AudioSource>(); src.clip = c; src.playOnAwake = false; src.loop = false; src.spatialBlend = 0; }
        public double Position => clip ? (double)src.timeSamples / clip.frequency : 0;
        public void ResetStats() { MaxDrift = 0; Resyncs = 0; }
        public void Sync(DemoClock k)
        {
            if (!clip) return;
            bool want = !k.Paused && k.Speed > 0 && !Mute && k.Time < clip.length - 0.02;
            if (!want) { if (src.isPlaying) src.Pause(); seekSeen = -1; return; }
            src.pitch = k.Speed;
            if (seekSeen != k.SeekVersion || !src.isPlaying)
            {
                seekSeen = k.SeekVersion; src.Stop(); src.timeSamples = Mathf.Clamp((int)(k.Time * clip.frequency), 0, clip.samples - 1); src.Play(); LastDrift = 0; return;
            }
            LastDrift = Position - k.Time; double a = System.Math.Abs(LastDrift);
            if (a > MaxDrift) MaxDrift = a;
            if (a > 0.12) { src.timeSamples = Mathf.Clamp((int)(k.Time * clip.frequency), 0, clip.samples - 1); Resyncs++; }
            else k.Nudge(LastDrift * 0.06);
        }
        public void Dispose() { if (src) Object.Destroy(src); }
    }
}
