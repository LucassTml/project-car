using System;
using System.Collections.Generic;
using UnityEngine;

/// One road: a centre line sampled every two metres. Traffic, missions, the map and the terrain all read this.
public class RoadPath
{
    public string id, name; public bool dirt, town, closed; public float half = 4.5f, drop = .32f, limit = 60, Length; public Vector3[] p, r; public float[] cum; public readonly List<Vector2> bridges = new List<Vector2>();
    public bool OnBridge(float s) { foreach (var b in bridges) if (s > b.x && s < b.y) return true; return false; }
    int Seg(float s) { int i = Array.BinarySearch(cum, s); return Mathf.Clamp(i < 0 ? ~i - 1 : i, 0, p.Length - 2); }
    public Vector3 At(float s, out Vector3 dir) { s = closed ? Mathf.Repeat(s, Length) : Mathf.Clamp(s, 0, Length); int i = Seg(s); dir = (p[i + 1] - p[i]).normalized; return Vector3.Lerp(p[i], p[i + 1], (s - cum[i]) / Mathf.Max(.001f, cum[i + 1] - cum[i])); }
    /// Point beside the centre line, off metres to the right of the driving direction.
    public Vector3 Beside(float s, float off, float y = 0) { Vector3 d; var q = At(s, out d); int i = Seg(closed ? Mathf.Repeat(s, Length) : Mathf.Clamp(s, 0, Length)); return q + Vector3.Lerp(r[i], r[i + 1], (Mathf.Clamp(s, 0, Length) - cum[i]) / Mathf.Max(.001f, cum[i + 1] - cum[i])) * off + Vector3.up * y; }
    public float Yaw(float s) { Vector3 d; At(s, out d); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
    /// Change of direction in degrees over the next metres (right positive).
    public float Turn(float s, float len) { return Mathf.DeltaAngle(Yaw(s), Yaw(s + len)); }
    public float Nearest(Vector3 q, out float dist)
    {
        float best = 1e12f, bs = 0; for (int i = 0; i < p.Length - 1; i++) { float dx = p[i + 1].x - p[i].x, dz = p[i + 1].z - p[i].z, L = dx * dx + dz * dz, t = Mathf.Clamp01(((q.x - p[i].x) * dx + (q.z - p[i].z) * dz) / Mathf.Max(L, 1e-4f)), ex = p[i].x + dx * t - q.x, ez = p[i].z + dz * t - q.z, e = ex * ex + ez * ez; if (e < best) { best = e; bs = Mathf.Lerp(cum[i], cum[i + 1], t); } } dist = Mathf.Sqrt(best); return bs;
    }
    /// Smooth line through the control points (x, height, z), resampled every 2 m; heights are averaged so that there are no kinks.
    public static RoadPath Make(string id, string name, float half, params Vector3[] c)
    {
        var fine = new List<Vector3>(); int m = c.Length; if (m == 2) fine.Add(c[0]);
        else for (int i = 0; i < m - 1; i++)
        {
            Vector3 a = i > 0 ? c[i - 1] : c[0] * 2 - c[1], b = c[i], e = c[i + 1], f = i + 2 < m ? c[i + 2] : c[m - 1] * 2 - c[m - 2]; float t1 = Mathf.Sqrt((b - a).magnitude), t2 = t1 + Mathf.Sqrt((e - b).magnitude), t3 = t2 + Mathf.Sqrt((f - e).magnitude); int n = Mathf.CeilToInt((e - b).magnitude / .7f);
            for (int q = 0; q < n; q++) { float t = Mathf.Lerp(t1, t2, q / (float)n); Vector3 A = Vector3.LerpUnclamped(a, b, t / t1), B = Vector3.LerpUnclamped(b, e, (t - t1) / (t2 - t1)), C = Vector3.LerpUnclamped(e, f, (t - t2) / (t3 - t2)), D = Vector3.LerpUnclamped(A, B, t / t2), E = Vector3.LerpUnclamped(B, C, (t - t1) / (t3 - t1)); fine.Add(Vector3.LerpUnclamped(D, E, (t - t1) / (t2 - t1))); }
        }
        fine.Add(c[m - 1]); float L = 0; for (int i = 1; i < fine.Count; i++) L += (fine[i] - fine[i - 1]).magnitude; int N = Mathf.Max(2, Mathf.RoundToInt(L / 2) + 1); var pts = new Vector3[N]; float acc = 0; int j = 0; for (int i = 0; i < N; i++) { float want = L * i / (N - 1); while (j < fine.Count - 2 && acc + (fine[j + 1] - fine[j]).magnitude < want) { acc += (fine[j + 1] - fine[j]).magnitude; j++; } float sl = (fine[j + 1] - fine[j]).magnitude; pts[i] = Vector3.Lerp(fine[j], fine[j + 1], (want - acc) / Mathf.Max(sl, 1e-4f)); }
        for (int it = 0; it < 3; it++) { var y = new float[N]; for (int i = 0; i < N; i++) { int w = Mathf.Min(7, Mathf.Min(i, N - 1 - i)); float s = 0; for (int k = -w; k <= w; k++) s += pts[i + k].y; y[i] = s / (2 * w + 1); } for (int i = 0; i < N; i++) pts[i].y = y[i]; }
        return new RoadPath { id = id, name = name, half = half, p = pts }.Finish();
    }
    public RoadPath Finish()
    {
        int N = p.Length; r = new Vector3[N]; cum = new float[N]; for (int i = 0; i < N; i++) { var d = p[Mathf.Min(N - 1, i + 1)] - p[Mathf.Max(0, i - 1)]; if (closed && (i == 0 || i == N - 1)) d = p[1] - p[N - 2]; d.y = 0; d.Normalize(); r[i] = new Vector3(d.z, 0, -d.x); if (i > 0) cum[i] = cum[i - 1] + (p[i] - p[i - 1]).magnitude; } Length = cum[N - 1]; return this;
    }
}

/// The road network outside the track. All[0] is the old loop around the block.
public static class Roads
{
    public static readonly List<RoadPath> All = new List<RoadPath>();
    /// Where a side road leaves another one: position, direction away from the main road.
    public struct Joint { public Vector3 at, dir; public string from, to; } public static readonly List<Joint> Joints = new List<Joint>();
    public static RoadPath Get(string id) { return All.Find(r => r.id == id); }
    public static RoadPath Nearest(Vector3 q, out float s, out float dist) { RoadPath b = null; s = 0; dist = 1e9f; foreach (var r in All) { float d, t = r.Nearest(q, out d); if (d < dist) { dist = d; s = t; b = r; } } return b; }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static RoadPath Add(RoadPath r) { All.Add(r); return r; }
    static void Join(string from, string to, float x, float z, float dx, float dz) { Joints.Add(new Joint { at = V(x, 0, z), dir = V(dx, 0, dz), from = from, to = to }); }
    /// True within 'm' metres of the mouth of a side road (lamp posts, trees and signs stay clear of it).
    public static bool NearJoint(Vector3 q, float m) { foreach (var j in Joints) if (new Vector2(q.x - j.at.x - j.dir.x * 5, q.z - j.at.z - j.dir.z * 5).magnitude < m) return true; return false; }

    public static void Define()
    {
        All.Clear(); Joints.Clear(); var loop = new List<Vector3>(); for (float s = 0; s < Town.PathLength; s += 2) { Vector3 d; loop.Add(Town.At(s, out d)); } loop.Add(loop[0]); Add(new RoadPath { id = "vila", name = "Rua das Camélias", town = true, closed = true, limit = 40, drop = .04f, p = loop.ToArray() }.Finish());
        Add(RoadPath.Make("autodromo", "Acesso ao Autódromo", 4.5f, V(154.5f, 0, 70), V(210, 0, 70))).town = true;
        var serra = Add(RoadPath.Make("serra", "Estrada da Serra", 4.5f, V(-154.5f, 0, 100), V(-180, 0, 100), V(-208, 0, 100), V(-250, 2.5f, 104), V(-300, 8, 118), V(-345, 14, 146), V(-398, 20, 160), V(-446, 26, 152), V(-478, 31, 172), V(-464, 35, 204), V(-412, 40, 213), V(-358, 45, 222), V(-322, 49, 243), V(-322, 53, 274), V(-358, 57, 290), V(-408, 61, 283), V(-458, 65, 272), V(-508, 69, 262), V(-545, 71, 238), V(-562, 70, 196), V(-554, 67, 158), V(-560, 64, 126), V(-574, 61.5f, 94), V(-585, 57, 62), V(-572, 50, 30), V(-536, 43, 8), V(-506, 37, -22), V(-516, 30, -62), V(-545, 23, -100), V(-536, 16, -142), V(-505, 9, -182), V(-482, 4, -218), V(-462, 1.4f, -246), V(-436, .75f, -260.5f), V(-410, .7f, -262)));
        float ds, bs = serra.Nearest(V(-574, 0, 94), out ds); serra.bridges.Add(new Vector2(bs - 10, bs + 10));
        var bm = Add(RoadPath.Make("beiramar", "Avenida Beira-Mar", 4.5f, V(-410, .7f, -262), V(-150, .7f, -262))); bm.town = true; bm.limit = 40;
        Add(RoadPath.Make("praia", "Estrada da Praia", 4.5f, V(-150, .7f, -262), V(-128, .9f, -254), V(-114, 1.5f, -226), V(-112, 3.5f, -180), V(-113, 3.2f, -130), V(-110, 0, -84), V(-110, 0, -45), V(-110, 0, -4.5f)));
        var c = Add(RoadPath.Make("centro", "Avenida Central", 4.5f, Round(12, V(-53, 0, 144.5f), V(-53, 0, 338), V(-178, 0, 338), V(-178, 0, 232), V(-57.5f, 0, 232)))); c.town = true; c.limit = 40; c.drop = .05f;
        c = Add(RoadPath.Make("comercio", "Rua do Comércio", 4.5f, V(-115, 0, 236.5f), V(-115, 0, 333.5f))); c.town = true; c.limit = 40; c.drop = .05f;
        float vs = serra.Nearest(V(-241, 0, 103), out ds); var ve = serra.Beside(vs, 4.5f); var vd = serra.Beside(vs, 26); ve.y = serra.At(vs, out vd).y; var near = serra.Beside(vs, 22);
        c = Add(RoadPath.Make("velha", "Estrada Velha", 3.2f, V(-182.5f, 0, 285), V(-205, 0, 285), V(-224, .3f, 272), V(-231, .6f, 246), V(-229, .7f, 212), V(-236, 1.2f, 178), V(-243, 1.8f, 146), near, ve)); c.dirt = true; c.limit = 40; c.drop = .16f;
        Vale.Define(Join); Join("vila", "serra", -150, 100, -1, 0); Join("vila", "praia", -110, 0, 0, -1); Join("vila", "centro", -53, 140, 0, 1); Join("centro", "centro", -53, 232, -1, 0); Join("centro", "comercio", -115, 232, 0, 1); Join("centro", "comercio", -115, 338, 0, -1); Join("centro", "velha", -178, 285, -1, 0); Join("vila", "autodromo", 150, 70, 1, 0);
    }
    static Vector3[] Round(float R, params Vector3[] c)
    {
        var l = new List<Vector3> { c[0] }; for (int i = 0; i < c.Length - 1; i++) { Vector3 a = c[i], b = c[i + 1], d = (b - a).normalized; float t0 = i > 0 ? R : 0, t1 = (b - a).magnitude - (i < c.Length - 2 ? R : 0); int n = Mathf.Max(1, Mathf.RoundToInt((t1 - t0) / 25)); if (i > 0) l.Add(a + d * t0); for (int k = 1; k < n; k++) l.Add(a + d * Mathf.Lerp(t0, t1, k / (float)n)); l.Add(a + d * t1); if (i < c.Length - 2) { var e = (c[i + 2] - b).normalized; var o = b - d * R + e * R; foreach (float q in new[] { 30f, 60f }) l.Add(o + (d * Mathf.Sin(q * Mathf.Deg2Rad) - e * Mathf.Cos(q * Mathf.Deg2Rad)) * R); } } return l.ToArray();
    }

    // ---------- meshes ----------
    static Mesh Strip(RoadPath r, int a, int b, Vector2[] prof, float us, bool tex) // prof: x offset, y
    {
        var m = new MB(); for (int i = a; i < b; i++) for (int k = 0; k < prof.Length - 1; k++) { if (r.dirt && r.OnBridge(r.cum[i])) continue; /* the bridge has its own deck */ Vector2 q = prof[k], w = prof[k + 1]; Vector3 up = Vector3.up; float s0 = r.cum[i] / us, s1 = r.cum[i + 1] / us; Func<int, Vector2, Vector3> P = (n, z) => { var o = r.p[n] + r.r[n] * z.x + up * z.y; return r.dirt && (r.cum[n] < 16 || r.cum[n] > r.Length - 16) ? Under(r, o) : o; }; m.Quad(P(i, q), P(i, w), P(i + 1, w), P(i + 1, q), Vector3.up, new Vector2(s0, q.x / (2 * r.half) + .5f), new Vector2(s0, w.x / (2 * r.half) + .5f), new Vector2(s1, w.x / (2 * r.half) + .5f), new Vector2(s1, q.x / (2 * r.half) + .5f)); }
        return m.Mesh();
    }
    /// Where a dirt road meets a paved one it dives under the asphalt instead of lying on top of it.
    static Vector3 Under(RoadPath r, Vector3 q) { foreach (var o in All) { if (o.dirt || o == r || o.id == "autodromo" || o.id == "vila") continue; float d, s = o.Nearest(q, out d); if (d < o.half + .05f) { float y = o.At(s, out _).y - .06f - .10f * Mathf.Clamp01((o.half - d) / 1.2f); if (y < q.y) q.y = y; } } return q; }
    /// Surfaces, shoulders, guard rails, curve signs. g = ground (no shadows), st = merged later.
    public static void Build(Transform g, Transform st)
    {
        var dirt = Kit.Pbr("park_dirt", 4.5f, Kit.Hex("e9c9a4") * 1.15f, .5f, 1.2f); var gravel = Kit.Pbr("park_dirt", 3.2f, Kit.Hex("d9cfc0") * 1.1f, .5f, 1.2f, .5f); var rail = Kit.Mat(Kit.Hex("aab2b8"), .5f, .7f); var post = Kit.Mat(Kit.Hex("7d8387"), .4f, .6f);
        foreach (var r in All)
        {
            if (r.id == "vila" || r.id == "autodromo" || r.id == "parque") continue; int n = r.p.Length - 1; const int step = 40;
            for (int a = 0; a < n; a += step)
            {
                int b = Mathf.Min(n, a + step); var m = Strip(r, a, b, r.dirt ? new[] { new Vector2(-r.half, .02f), new Vector2(-r.half * .5f, .02f), new Vector2(0, .02f), new Vector2(r.half * .5f, .02f), new Vector2(r.half, .02f) } : new[] { new Vector2(-r.half, .02f), new Vector2(r.half, .02f) }, 36, true); Kit.MeshObj(g, m, r.dirt ? dirt : Town.Road, Vector3.zero, null, null, "road_" + r.id).AddComponent<MeshCollider>().sharedMesh = m;
                if (!r.town) foreach (int s in new[] { -1, 1 }) { var e = Strip(r, a, b, new[] { new Vector2(s * r.half, .02f), new Vector2(s * (r.half + .9f), -.03f), new Vector2(s * (r.half + 3.4f), -r.drop - .25f) }, 6, false); Kit.MeshObj(g, e, r.dirt ? dirt : gravel, Vector3.zero, null, null, "shoulder").AddComponent<MeshCollider>().sharedMesh = e; }
            }
            if (!r.town && !r.dirt) { foreach (int s in new[] { -1, 1 }) Rails(r, s, st, rail, post); Chevrons(r, st, post); }
        }
        foreach (var j in Joints) if (j.to != "autodromo") Mouth(j, g, st);
    }
    static readonly HashSet<(string, int, int)> railed = new HashSet<(string, int, int)>();
    /// Is there already a guard rail on this side? (a second one stood one metre behind it and ran down into the stream)
    public static bool Railed(RoadPath r, float s, int side) { int i = 0; while (i < r.cum.Length - 1 && r.cum[i + 1] < s) i++; return railed.Contains((r.id, side, i)) || railed.Contains((r.id, side, i + 1)); }
    static void Rails(RoadPath r, int side, Transform st, Material rail, Material post)
    {
        float off = side * (r.half + .75f); int n = r.p.Length; var need = new bool[n]; for (int i = 2; i < n - 2; i++) { var q = r.p[i] + r.r[i] * side * (r.half + 9.5f); need[i] = r.p[i].y - Land.Y(q.x, q.z) > 2.2f && !r.OnBridge(r.cum[i]); }
        for (int i = 0; i < n; i++) if (need[i]) { int e = i; while (e + 1 < n && (need[e + 1] || e + 5 < n && (need[e + 2] || need[e + 3] || need[e + 4] || need[e + 5]))) e++; int a = Mathf.Max(1, i - 3), b = Mathf.Min(n - 2, e + 3); i = e; if (b - a < 5) continue; for (int k = a; k <= b; k++) if (r.OnBridge(r.cum[k])) need[k] = false; Beam(r, off, side, a, b, st, rail, post); }
    }
    static void Beam(RoadPath r, float off, int side, int a, int b, Transform st, Material rail, Material post)
    {
        float[] px = { 0, -.05f, 0, 0, -.05f, 0 }, py = { .42f, .48f, .54f, .62f, .68f, .74f }; var m = new MB(); Func<int, int, Vector3> P = (i, k) => r.p[i] + r.r[i] * (off + side * px[k]) + Vector3.up * py[k];
        for (int i = a; i < b; i++) { if (r.OnBridge(r.cum[i]) || r.OnBridge(r.cum[i + 1])) continue; for (int k = 0; k < 5; k++) { m.Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), -r.r[i] * side); m.Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), r.r[i] * side); } if ((i - a) % 2 == 0) Kit.Box(st, r.p[i] + r.r[i] * (off + side * .09f) + Vector3.up * .3f, new Vector3(.12f, 1, .12f), post, false, new Vector3(0, r.Yaw(r.cum[i]), 0)); }
        for (int i = a; i <= b; i++) railed.Add((r.id, side, i)); if (m.v.Count == 0) return; Kit.MeshObj(st, m.Mesh(), rail, Vector3.zero, null, null, "rail");
        for (int i = a; i < b; i += 3) { int e = Mathf.Min(b, i + 3); if (r.OnBridge(r.cum[i]) || r.OnBridge(r.cum[e])) continue; Vector3 p0 = r.p[i] + r.r[i] * off, p1 = r.p[e] + r.r[e] * off; var c = Kit.Node(st, (p0 + p1) / 2 + Vector3.up * .5f, "railcol").AddComponent<BoxCollider>(); c.transform.rotation = Quaternion.LookRotation(p1 - p0); c.size = new Vector3(.2f, 1.1f, (p1 - p0).magnitude + .1f); }
    }
    static void Chevrons(RoadPath r, Transform st, Material post)
    {
        var y = Kit.Mat(Kit.Hex("f2b81e"), .4f); var k = Kit.Mat(Kit.Hex("1a1a1c"), .3f); float last = -99; for (float s = 20; s < r.Length - 20; s += 2) { float t = r.Turn(s - 8, 16); if (Mathf.Abs(t) < 24 || s - last < 9 || r.OnBridge(s)) continue; last = s; int side = t > 0 ? -1 : 1; var n = Kit.Node(st, r.Beside(s, side * (r.half + 1.5f), -.15f), "chevron", new Vector3(0, r.Yaw(s) + (side > 0 ? 62 : -62), 0)).transform; Kit.Box(n, new Vector3(0, .75f, .03f), new Vector3(.07f, 1.5f, .05f), post, false); Kit.Box(n, new Vector3(0, 1.35f, 0), new Vector3(.62f, .75f, .02f), y, false); for (int q = -1; q <= 1; q += 2) Kit.Box(n, new Vector3(-side * .02f, 1.35f + q * .14f, -.014f), new Vector3(.12f, .42f, .012f), k, false, new Vector3(0, 0, q * -side * 42)); }
        // warning sign before the hairpins, one per direction
        for (float s = 60; s < r.Length - 60; s += 10) if (Mathf.Abs(r.Turn(s, 44)) > 105) { Warn(st, r.Beside(s - 26, r.half + 1.5f, -.1f), r.Yaw(s - 26), r.Turn(s, 44) > 0 ? "►" : "◄"); s += 70; }
    }
    /// Yellow diamond with a symbol, read by somebody driving in direction 'yaw'.
    public static void Warn(Transform st, Vector3 at, float yaw, string sym, string under = null)
    {
        var n = Kit.Node(st, at, "placa", new Vector3(0, yaw, 0)).transform; Kit.Cyl(n, new Vector3(0, 1.2f, .02f), .03f, 2.4f, Kit.Mat(Kit.Hex("8b9196"), .4f, .6f), null, true, 8); Kit.Box(n, new Vector3(0, 2.3f, -.02f), new Vector3(.56f, .56f, .02f), Kit.Mat(Kit.Hex("f0b41c"), .4f), false, new Vector3(0, 0, 45)); Kit.Text(n, new Vector3(0, 2.3f, -.04f), sym, sym.Length > 2 ? .13f : .34f, Color.black); if (under != null) { Kit.Box(n, new Vector3(0, 1.72f, -.02f), new Vector3(.9f, .26f, .02f), Kit.Mat(Kit.Hex("f0b41c"), .4f), false); Kit.Text(n, new Vector3(0, 1.72f, -.04f), under, .12f, Color.black); }
    }
    /// Green board on two poles.
    public static void Board(Transform st, Vector3 at, float yaw, float w, string title, string sub, string col = "1d7f4a")
    {
        var n = Kit.Node(st, at, "placa", new Vector3(0, yaw, 0)).transform; var pole = Kit.Mat(Kit.Hex("7d8387"), .45f, .7f); foreach (float x in new[] { -w * .36f, w * .36f }) Kit.Cyl(n, new Vector3(x, 1.4f, .03f), .04f, 2.8f, pole, null, true, 8); Kit.Box(n, new Vector3(0, 2.3f, 0), new Vector3(w + .1f, 1.1f, .025f), Kit.Mat(Color.white, .4f), false); Kit.Box(n, new Vector3(0, 2.3f, -.014f), new Vector3(w, 1f, .02f), Kit.Mat(Kit.Hex(col), .4f), false); Kit.Text(n, new Vector3(0, 2.5f, -.035f), title, Mathf.Min(.24f, w * 1.5f / title.Length), Color.white); if (sub != null) Kit.Text(n, new Vector3(0, 2.12f, -.035f), sub, Mathf.Min(.17f, w * 1.5f / sub.Length), Kit.Hex("ffe24a"));
    }
    /// The mouth of a side road: asphalt with rounded corners, zebra, stop line, name board.
    static void Mouth(Joint j, Transform g, Transform st)
    {
        var to = Get(j.to); bool centre = j.from == "centro"; float w = to.half, R = centre ? 5 : 4.2f; var side = new Vector3(j.dir.z, 0, -j.dir.x); var b = new MB(); Vector3 o = j.at + Vector3.up * (centre ? .034f : .028f) /* clear of the road (2 cm) */; Func<float, float, Vector3> P = (u, v) => o + j.dir * u + side * v; var mat = Kit.Pbr("asphalt_02", 3.2f, Kit.Hex("c9c9cc"), 1.1f, 1, .7f);
        for (float u = 4.3f; u < 4.5f + R - .01f; u += .6f) { float u1 = Mathf.Min(4.5f + R, u + .6f); Func<float, float> W = z => { float q = Mathf.Clamp01((4.5f + R - z) / R); return w + R * (1 - Mathf.Sqrt(Mathf.Max(0, 1 - q * q))); }; b.Quad(P(u, -W(u)), P(u, W(u)), P(u1, W(u1)), P(u1, -W(u1)), Vector3.up); } Kit.MeshObj(g, b.Mesh(), to.dirt ? Kit.Pbr("park_dirt", 4.5f, Kit.Hex("e9c9a4") * 1.15f, .5f, 1.2f) : mat, Vector3.zero, null, null, "mouth");
        if (!to.dirt) { var white = Buildings.M("d8d5ca"); float yaw = Mathf.Atan2(j.dir.x, j.dir.z) * Mathf.Rad2Deg; for (int i = 0; i < 8; i++) Kit.Box(st, P(4.5f + R + 1.4f, -3.6f + i * 1.03f) + Vector3.up * .012f, new Vector3(.52f, .014f, 2.4f), white, false, new Vector3(0, yaw, 0)); Kit.Box(st, P(4.5f + R + 3.4f, -2.2f) + Vector3.up * .012f, new Vector3(4.1f, .014f, .4f), white, false, new Vector3(0, yaw, 0)); }
    }
}
