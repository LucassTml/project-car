using System.Collections.Generic;
using UnityEngine;

/// Geometry of the circuit: a closed spline sampled every ~2 m, curvature, racing line. Index 0 = start/finish line, driving direction = increasing index.
public static class TrackMap
{
    public const float HW = 5.5f; public static Vector3[] p, d, r; public static float[] k, line; public static int n; public static float ds, L;
    static readonly float[] cp = { 255, -20, 300, -20, 340, -20, 400, -20, 450, -20, 484, -19, 514, -8, 524, 20, 514, 48, 497, 72, 500, 100, 518, 126, 520, 154, 498, 175, 460, 180, 415, 172, 372, 174, 335, 184, 302, 172, 288, 144, 306, 116, 342, 106, 384, 114, 418, 102, 427, 74, 406, 50, 360, 46, 310, 54, 270, 50, 243, 32, 234, 4 };
    public static void Init()
    {
        var c = new List<Vector2>(); for (int i = 0; i < cp.Length; i += 2) c.Add(new Vector2(cp[i], cp[i + 1])); int m = c.Count; var fine = new List<Vector2>(); for (int i = 0; i < m; i++) { Vector2 a = c[(i - 1 + m) % m], b = c[i], e = c[(i + 1) % m], f = c[(i + 2) % m]; float t0 = 0, t1 = Mathf.Sqrt((b - a).magnitude), t2 = t1 + Mathf.Sqrt((e - b).magnitude), t3 = t2 + Mathf.Sqrt((f - e).magnitude); for (int q = 0; q < 40; q++) { float t = Mathf.Lerp(t1, t2, q / 40f); Vector2 A1 = (t1 - t) / (t1 - t0) * a + (t - t0) / (t1 - t0) * b, A2 = (t2 - t) / (t2 - t1) * b + (t - t1) / (t2 - t1) * e, A3 = (t3 - t) / (t3 - t2) * e + (t - t2) / (t3 - t2) * f, B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2, B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3; fine.Add((t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2); } }
        L = 0; int fn = fine.Count; for (int i = 0; i < fn; i++) L += (fine[(i + 1) % fn] - fine[i]).magnitude; n = Mathf.RoundToInt(L / 2); ds = L / n; var pts = new List<Vector2>(); float acc = 0; int j = 0; Vector2 cur = fine[0]; for (int i = 0; i < n; i++) { float want = i * ds; while (true) { float sl = (fine[(j + 1) % fn] - fine[j]).magnitude; if (acc + sl >= want || j >= fn - 1) { pts.Add(Vector2.Lerp(fine[j], fine[(j + 1) % fn], (want - acc) / Mathf.Max(sl, 1e-4f))); break; } acc += sl; j++; } }
        int s0 = 0; float bd = 1e9f; for (int i = 0; i < n; i++) { float q = (pts[i] - new Vector2(340, -20)).sqrMagnitude; if (q < bd) { bd = q; s0 = i; } } p = new Vector3[n]; d = new Vector3[n]; r = new Vector3[n]; k = new float[n]; line = new float[n]; for (int i = 0; i < n; i++) { var q = pts[(i + s0) % n]; p[i] = new Vector3(q.x, 0, q.y); } for (int i = 0; i < n; i++) { d[i] = (p[(i + 1) % n] - p[(i - 1 + n) % n]).normalized; r[i] = new Vector3(d[i].z, 0, -d[i].x); }
        for (int i = 0; i < n; i++) { float a = 0; for (int q = -2; q <= 2; q++) a += Vector3.SignedAngle(d[(i + q - 1 + n) % n], d[(i + q + 1 + n) % n], Vector3.up); k[i] = a / 5 * Mathf.Deg2Rad / (2 * ds); }
        // racing line: relax towards the straightest path inside the edges
        var o = line; for (int it = 0; it < 700; it++) for (int i = 0; i < n; i++) { int a = (i - 3 + n) % n, b = (i + 3) % n; var mid = (p[a] + r[a] * o[a] + p[b] + r[b] * o[b]) * .5f; o[i] = Mathf.Clamp(Mathf.Lerp(o[i], Vector3.Dot(mid - p[i], r[i]), .55f), -HW + 1.5f, HW - 1.5f); }
    }
    public static int W(int i) { return (i % n + n) % n; }
    public static Vector3 Line(int i) { i = W(i); return p[i] + r[i] * line[i]; }
    /// Position at distance s with a sideways offset from the centre line (right = positive).
    public static Vector3 At(float s, float off, out Vector3 dir) { float f = Mathf.Repeat(s, L) / ds; int i = (int)f; float u = f - i; int a = W(i), b = W(i + 1); dir = Vector3.Slerp(d[a], d[b], u); return Vector3.Lerp(p[a] + r[a] * off, p[b] + r[b] * off, u); }
    public static float LineAt(float s) { float f = Mathf.Repeat(s, L) / ds; int i = (int)f; return Mathf.Lerp(line[W(i)], line[W(i + 1)], f - i); }
    /// Nearest sample; hint keeps it on the same stretch where legs run close together (-1 = search everything).
    public static int Nearest(Vector3 q, int hint, int back = 8, int ahead = 14) { int best = 0; float bd = 1e9f; if (hint < 0) { for (int i = 0; i < n; i++) { float e = Sq(p[i], q); if (e < bd) { bd = e; best = i; } } return best; } for (int i = hint - back; i <= hint + ahead; i++) { float e = Sq(p[W(i)], q); if (e < bd) { bd = e; best = W(i); } } return best; }
    static float Sq(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return x * x + z * z; }
    public static float Off(Vector3 q, int i) { return Vector3.Dot(q - p[i], r[i]); }
    /// Speed profile for a driver: grip in g, top speed, acceleration and braking in m/s2, all along the racing line.
    public static float[] Profile(float grip, float vmax, float acc, float brk)
    {
        var v = new float[n]; for (int i = 0; i < n; i++) { Vector3 a = Line(i - 4), b = Line(i), c = Line(i + 4); float ang = Vector3.Angle(b - a, c - b) * Mathf.Deg2Rad, len = (c - a).magnitude * .5f; float kk = ang / Mathf.Max(.1f, len); v[i] = Mathf.Min(vmax, Mathf.Sqrt(grip * 9.8f / Mathf.Max(kk, 1e-4f))); }
        for (int q = 0; q < 2; q++) { for (int i = n - 1; i >= 0; i--) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[W(i + 1)] * v[W(i + 1)] + 2 * brk * ds)); for (int i = 0; i < n; i++) { float pv = v[W(i - 1)], a = acc * Mathf.Clamp01(1.15f - pv / vmax); v[i] = Mathf.Min(v[i], Mathf.Sqrt(pv * pv + 2 * a * ds)); } } return v;
    }
    public static float LapTime(float[] v) { float t = 0; foreach (var x in v) t += ds / Mathf.Max(1, x); return t; }
}
