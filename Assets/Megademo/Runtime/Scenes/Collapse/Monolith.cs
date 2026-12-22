using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Megademo
{
    /// Convex polyhedron with tagged faces; the only operation needed for Voronoi fracture is a half-space clip.
    public sealed class ConvexCell
    {
        public struct Face { public List<Vector3> loop; public bool inner; } public List<Face> faces = new List<Face>();
        public static ConvexCell Frustum(Vector2[] a, float y0, Vector2[] b, float y1)
        {
            var c = new ConvexCell(); int n = a.Length; Vector3 P(Vector2 p, float y) => new Vector3(p.x, y, p.y); var mid = new Vector3(0, (y0 + y1) / 2, 0);
            void F(List<Vector3> l, bool inner) { var nn = Normal(l); var m = Vector3.zero; foreach (var p in l) m += p; if (Vector3.Dot(nn, m / l.Count - mid) < 0) l.Reverse(); c.faces.Add(new Face { loop = l, inner = inner }); }
            // twisted sides are split into two triangles so every face stays planar
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; F(new List<Vector3> { P(a[i], y0), P(b[i], y1), P(a[j], y0) }, false); F(new List<Vector3> { P(b[i], y1), P(b[j], y1), P(a[j], y0) }, false); }
            var lo = new List<Vector3>(); var hi = new List<Vector3>(); for (int i = 0; i < n; i++) { lo.Add(P(a[i], y0)); hi.Add(P(b[i], y1)); } F(lo, true); F(hi, true); return c;
        }
        public static Vector3 Normal(List<Vector3> l) { var n = Vector3.zero; for (int i = 1; i + 1 < l.Count; i++) n += Vector3.Cross(l[i] - l[0], l[i + 1] - l[0]); return n.normalized; }
        /// Keeps the side dot(n,x) <= d.
        public bool Clip(Vector3 n, float d)
        {
            const float eps = 1e-5f; var o = new List<Face>(); var cut = new List<Vector3>(); bool any = false;
            foreach (var f in faces) { var r = new List<Vector3>(); int c = f.loop.Count; for (int i = 0; i < c; i++) { var a = f.loop[i]; var b = f.loop[(i + 1) % c]; float da = Vector3.Dot(n, a) - d, db = Vector3.Dot(n, b) - d; if (da <= eps) r.Add(a); else any = true; if (da > eps && db < -eps || da < -eps && db > eps) { var x = a + (b - a) * (da / (da - db)); r.Add(x); cut.Add(x); } else if (Mathf.Abs(da) <= eps) cut.Add(a); } if (r.Count >= 3) o.Add(new Face { loop = r, inner = f.inner }); }
            if (!any) return true; if (o.Count == 0) { faces = o; return false; }
            var u = new List<Vector3>(); foreach (var p in cut) { bool dup = false; foreach (var q in u) if ((p - q).sqrMagnitude < 1e-8f) { dup = true; break; } if (!dup) u.Add(p); }
            if (u.Count >= 3) { var m = Vector3.zero; foreach (var p in u) m += p; m /= u.Count; var ax = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized; var ay = Vector3.Cross(n, ax); u.Sort((p, q) => Mathf.Atan2(Vector3.Dot(p - m, ay), Vector3.Dot(p - m, ax)).CompareTo(Mathf.Atan2(Vector3.Dot(q - m, ay), Vector3.Dot(q - m, ax)))); if (Vector3.Dot(Normal(u), n) < 0) u.Reverse(); o.Add(new Face { loop = u, inner = true }); }
            faces = o; return true;
        }
        public float Volume(out Vector3 centroid) { float v = 0; var c = Vector3.zero; var o = faces.Count > 0 ? faces[0].loop[0] : Vector3.zero; foreach (var f in faces) for (int i = 1; i + 1 < f.loop.Count; i++) { Vector3 a = f.loop[0] - o, b = f.loop[i] - o, d = f.loop[i + 1] - o; float t = Vector3.Dot(a, Vector3.Cross(b, d)) / 6; v += t; c += (a + b + d) / 4 * t; } centroid = Mathf.Abs(v) > 1e-9f ? o + c / v : o; return Mathf.Abs(v); }
    }

    /// The fictional tower on the plaza: Voronoi-fractured once, drawn intact by Civilization and collapsed by Collapse.
    public sealed class Monolith : IDisposable
    {
        public static readonly Vector3 Base = new Vector3(0, 1.17f, CityPlan.PlazaZ); public const float Height = 66, KeyRate = 30, SimSeconds = 12; const int Segments = 6;
        public readonly List<ConvexCell> cells = new List<ConvexCell>(); public readonly List<Vector3> centres = new List<Vector3>(); public readonly List<float> volumes = new List<float>(); public readonly float[] release; public readonly Mesh mesh; public readonly Material mat; GraphicsBuffer poses; public int Frames { get; private set; } public bool Baked { get; private set; } public Vector4[] Poses { get; private set; } public double BakeMs { get; private set; } readonly float sourceVolume; public float SourceVolume => sourceVolume;
        public int Count => cells.Count;
        static Vector2[] Ring(float y) { float u = y / Height, r = Mathf.Lerp(7.6f, 4.3f, u) * (1 + .10f * Mathf.Sin(u * 9.42f)), tw = u * 1.35f; var p = new Vector2[6]; for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + tw, k = i % 2 == 0 ? 1 : .90f; p[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (r * k); } return p; }
        public static float Release(Vector3 c, float rnd) { float d = Mathf.Abs(c.y - 21) / 45; return c.y > 27 ? .55f + rnd * .10f : c.y > 14 ? rnd * .35f : 1.6f + (14 - c.y) / 14 * 1.6f + rnd * .8f + d * 0; }
        public Monolith(SceneContext c) : this(c.quality.bodies) { mat = c.assets.NewMaterial("Megademo/Monolith"); }
        public Monolith(int target)
        {
            var r = Seeds.Rng(4, "voronoi"); int per = Mathf.Max(4, target / Segments);
            for (int s = 0; s < Segments; s++)
            {
                float y0 = Height * s / Segments, y1 = Height * (s + 1) / Segments; var a = Ring(y0); var b = Ring(y1); ConvexCell.Frustum(a, y0, b, y1); var sites = new Vector3[per]; for (int i = 0; i < per; i++) { float an = r.NextFloat() * Mathf.PI * 2, rr = Mathf.Sqrt(r.NextFloat()) * 7.4f * Mathf.Lerp(1, .6f, (float)s / Segments); sites[i] = new Vector3(Mathf.Sin(an) * rr, Mathf.Lerp(y0, y1, r.NextFloat(.03f, .97f)), Mathf.Cos(an) * rr); }
                sourceVolume += ConvexCell.Frustum(a, y0, b, y1).Volume(out _); for (int i = 0; i < per; i++) { var cell = ConvexCell.Frustum(a, y0, b, y1); bool ok = true; for (int j = 0; j < per && ok; j++) { if (i == j) continue; var n = (sites[j] - sites[i]).normalized; ok = cell.Clip(n, Vector3.Dot(n, (sites[i] + sites[j]) * .5f)); } if (!ok || cell.faces.Count < 4) continue; float v = cell.Volume(out var ce); if (v < .02f) continue; cells.Add(cell); centres.Add(ce); volumes.Add(v); }
            }
            release = new float[Count]; for (int i = 0; i < Count; i++) release[i] = Release(centres[i], r.NextFloat()); mesh = BuildMesh().ToMesh("Monolith");
        }
        /// uv0 = rest position (xyz) + distance to the cell edge, uv1 = (1 outer / 2 inner, body id, seed, 0)
        public GeometryData BuildMesh()
        {
            var g = new GeometryData(); for (int b = 0; b < Count; b++) foreach (var f in cells[b].faces) { var n = ConvexCell.Normal(f.loop); if (n.sqrMagnitude < .5f) continue; var m = Vector3.zero; foreach (var p in f.loop) m += p; m /= f.loop.Count; float inr = 1e9f; for (int i = 0; i < f.loop.Count; i++) { var p = f.loop[i]; var q = f.loop[(i + 1) % f.loop.Count]; float l = (q - p).magnitude; if (l > 1e-4f) inr = Mathf.Min(inr, Vector3.Cross(q - p, m - p).magnitude / l); } var u1 = new Vector4(f.inner ? 2 : 1, b, 0, 0); int c = g.Add(m - centres[b], n, new Vector4(m.x, m.y, m.z, inr), u1); int s = g.pos.Count; foreach (var p in f.loop) g.Add(p - centres[b], n, new Vector4(p.x, p.y, p.z, 0), u1); for (int i = 0; i < f.loop.Count; i++) { int x = s + i, y = s + (i + 1) % f.loop.Count; if (Vector3.Cross(g.pos[x] - g.pos[c], g.pos[y] - g.pos[c]).sqrMagnitude > 1e-12f) g.Tri(c, x, y); } } return g;
        }
        /// PhysX solve in an isolated scene, stored as 30 Hz key frames so the chapter can seek, pause and run backwards.
        public IEnumerator Bake()
        {
            if (Baked) yield break; var sw = System.Diagnostics.Stopwatch.StartNew(); var scene = SceneManager.CreateScene("MonolithPhysics" + Time.frameCount + "_" + GetHashCode(), new CreateSceneParameters(LocalPhysicsMode.Physics3D)); var ps = scene.GetPhysicsScene(); var root = new GameObject("Physics"); SceneManager.MoveGameObjectToScene(root, scene); var phys = new PhysicsMaterial { dynamicFriction = .62f, staticFriction = .7f, bounciness = .12f, hideFlags = HideFlags.HideAndDontSave }; var tmp = new List<Mesh>();
            void Static(Vector3 c, Vector3 s) { var go = new GameObject("static"); go.transform.SetParent(root.transform, false); go.transform.position = c; var b = go.AddComponent<BoxCollider>(); b.size = s; b.sharedMaterial = phys; }
            Static(new Vector3(0, -4.85f - 1.17f + .0f, 0), new Vector3(400, 10, 400)); for (int k = 0; k < 3; k++) { float rr = 24 - k * 3.2f, y = -1.02f + (k + 1) * .34f; var go = new GameObject("step"); go.transform.SetParent(root.transform, false); var m = Cylinder(rr, y - .34f, y); tmp.Add(m); var mc = go.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = m; mc.sharedMaterial = phys; }
            var body = new Rigidbody[Count]; var rng = Seeds.Rng(4, "impulse"); for (int i = 0; i < Count; i++)
            {
                var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; var pts = new List<Vector3>(); foreach (var f in cells[i].faces) foreach (var p in f.loop) { var q = (p - centres[i]) * .985f; bool dup = false; foreach (var e in pts) if ((e - q).sqrMagnitude < 1e-5f) { dup = true; break; } if (!dup) pts.Add(q); } var tri = new List<int>(); for (int k = 0; k + 2 < pts.Count; k++) { tri.Add(k); tri.Add(k + 1); tri.Add(k + 2); } m.SetVertices(pts); m.SetTriangles(tri, 0); tmp.Add(m);
                var go = new GameObject("f"); go.transform.SetParent(root.transform, false); go.transform.position = centres[i]; var c = go.AddComponent<MeshCollider>(); c.cookingOptions = MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.CookForFasterSimulation; c.sharedMesh = m; c.convex = true; c.sharedMaterial = phys; var rb = go.AddComponent<Rigidbody>(); rb.mass = Mathf.Clamp(volumes[i] * 2.2f, .1f, 200); rb.isKinematic = true; rb.sleepThreshold = .02f; rb.maxDepenetrationVelocity = 3; rb.linearDamping = .02f; rb.angularDamping = .08f; rb.solverIterations = 8; body[i] = rb; if (i % 60 == 59) yield return null;
            }
            Frames = (int)(SimSeconds * KeyRate) + 1; var data = new Vector4[Frames * Count * 2]; const float dt = 1 / 60f; void Store(int f) { for (int i = 0; i < Count; i++) { var tr = body[i].transform; var p = tr.position; var q = tr.rotation; if (f > 0) { int o = ((f - 1) * Count + i) * 2 + 1; if (Vector4.Dot(data[o], new Vector4(q.x, q.y, q.z, q.w)) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); } data[(f * Count + i) * 2] = p; data[(f * Count + i) * 2 + 1] = new Vector4(q.x, q.y, q.z, q.w); } }
            Store(0); var slice = System.Diagnostics.Stopwatch.StartNew(); for (int s = 1; s < (Frames - 1) * 2 + 1; s++)
            {
                float t = s * dt; for (int i = 0; i < Count; i++) if (body[i].isKinematic && t >= release[i]) { var rb = body[i]; rb.isKinematic = false; var c = centres[i]; var o = new Vector3(c.x, 0, c.z); o = o.sqrMagnitude > .01f ? o.normalized : Vector3.forward; float blast = c.y > 14 && c.y <= 27 ? 7.5f : c.y > 27 ? .5f : 1.6f; rb.linearVelocity = o * blast * rng.NextFloat(.35f, 1.15f) + Vector3.up * blast * rng.NextFloat(-.05f, .45f) + (c.y > 27 ? new Vector3(1.1f, 0, -1.5f) * ((c.y - 27) / 39) : Vector3.zero); rb.angularVelocity = new Vector3(rng.NextFloat(-1, 1), rng.NextFloat(-1, 1), rng.NextFloat(-1, 1)) * blast * .22f; }
                ps.Simulate(dt); if (s % 2 == 0) Store(s / 2); if (slice.ElapsedMilliseconds > 30) { yield return null; slice.Restart(); }
            }
            Poses = data; poses = new GraphicsBuffer(GraphicsBuffer.Target.Structured, data.Length, 16); poses.SetData(data); if (mat) { mat.SetBuffer("_Poses", poses); mat.SetInt("_PoseBodies", Count); mat.SetInt("_PoseFrames", Frames); } UnityEngine.Object.Destroy(root); UnityEngine.Object.Destroy(phys); foreach (var m in tmp) UnityEngine.Object.Destroy(m); SceneManager.UnloadSceneAsync(scene); Baked = true; BakeMs = sw.Elapsed.TotalMilliseconds; Debug.Log($"[Physics] bodies={Count} frames={Frames} bake={BakeMs:F0}ms");
        }
        static Mesh Cylinder(float r, float y0, float y1) { var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; v.Add(new Vector3(Mathf.Sin(a) * r, y0, Mathf.Cos(a) * r)); v.Add(new Vector3(Mathf.Sin(a) * r, y1, Mathf.Cos(a) * r)); } for (int i = 0; i < 40; i++) { int a = i * 2, b = (i + 1) % 40 * 2; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); } var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetTriangles(t, 0); return m; }
        static readonly Bounds bounds = new Bounds(new Vector3(0, 60, CityPlan.PlazaZ), new Vector3(260, 260, 260));
        GraphicsBuffer rest; void EnsureRest() { if (rest != null) return; var d = new Vector4[Count * 2]; for (int i = 0; i < Count; i++) { d[i * 2] = centres[i]; d[i * 2 + 1] = new Vector4(0, 0, 0, 1); } rest = new GraphicsBuffer(GraphicsBuffer.Target.Structured, d.Length, 16); rest.SetData(d); mat.SetBuffer("_Rest", rest); if (poses == null) mat.SetBuffer("_Poses", rest); mat.SetVector("_MonoBase", Base); }
        public void DrawIntact(float t, float charge) => Draw(-1, -1, charge, 0, 0, 0);
        public void Draw(float tau, float tauPrev, float charge, float crack, float lift, float liftPrev) { EnsureRest(); mat.SetFloat("_Tau", tau); mat.SetFloat("_TauP", tauPrev); mat.SetFloat("_Charge", charge); mat.SetFloat("_Crack", crack); mat.SetFloat("_Lift", lift); mat.SetFloat("_LiftP", liftPrev); Gpu.DrawMesh(mesh, mat, Matrix4x4.identity, bounds, ShadowCastingMode.On, true); }
        public void Dispose() { poses?.Dispose(); rest?.Dispose(); UnityEngine.Object.Destroy(mesh); if (mat) UnityEngine.Object.Destroy(mat); }
    }
}
