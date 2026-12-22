using UnityEngine;

namespace Megademo
{
    /// Cinematic and free cameras keep independent state; leaving free mode returns to the shared clock's pose.
    public sealed class CameraDirector
    {
        public bool Free { get; private set; }
        public string shot = "cinematic";
        Vector3 pos; float yaw, pitch; public float speed = 8, fov = 55; public int HoldChapter = -1; Vector3 vel;
        public CameraPose Current { get; private set; }

        public void SetFree(bool on, CameraPose from)
        {
            if (on && !Free)
            {
                pos = from.position; fov = from.fov;
                var e = Quaternion.LookRotation(from.target - from.position).eulerAngles; yaw = e.y; pitch = Mathf.DeltaAngle(0, e.x);
            }
            Free = on; vel = Vector3.zero;
        }
        public void Rebase(CameraPose from) { if (Free) { Free = false; SetFree(true, from); } }
        public void Look(Vector2 deltaPixels) { yaw += deltaPixels.x * 0.12f; pitch = Mathf.Clamp(pitch - deltaPixels.y * 0.12f, -89, 89); }
        public void Move(Vector3 local, bool boost, float realDt, float limit)
        {
            var q = Quaternion.Euler(pitch, yaw, 0);
            pos += (q * new Vector3(local.x, 0, local.z) + Vector3.up * local.y) * (speed * (boost ? 5 : 1) * realDt);
            if (limit > 0 && pos.magnitude > limit) pos = pos.normalized * limit;
        }
        public void Stop() => vel = Vector3.zero;
        public void ScaleSpeed(float steps) => speed = Mathf.Clamp(speed * Mathf.Pow(1.25f, steps), .2f, 400);
        /// Interactive movement with short acceleration and glide; stays inside the chapter's explorable volume.
        public void Move(Vector3 local, bool boost, float realDt, IDemoScene scene)
        {
            var want = (Quaternion.Euler(pitch, yaw, 0) * new Vector3(local.x, 0, local.z) + Vector3.up * local.y) * (speed * (boost ? 4 : 1)); vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-realDt * 7)); if (vel.sqrMagnitude < 1e-8f) return;
            pos += vel * realDt; if (scene.FreeRange > 0) pos = Vector3.ClampMagnitude(pos, scene.FreeRange); pos = scene.ClampFree(pos);
        }
        public CameraPose Evaluate(IDemoScene scene, double t)
        {
            if (Free) return Current = new CameraPose(pos, pos + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward, fov);
            return Current = scene.GetCamera(shot, t);
        }
    }
}
