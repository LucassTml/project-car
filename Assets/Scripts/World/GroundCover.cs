using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Everything that covers the ground: the painted mask of the town (bare earth at kerbs and walls, trodden paths, gravel, lush spots) and the living grass around the player.
public static class GroundMask
{
    public const float X0 = -205, Z0 = -86, WX = 410, WZ = 296; const int W = 820, H = 592; static byte[] grow; // where blades may stand, 0..255
    static readonly List<Vector3[]> trails = new List<Vector3[]>();
    /// Trodden path across the fields: points x, z, half width.
    public static void Trail(params float[] xzw) { var t = new Vector3[xzw.Length / 3]; for (int i = 0; i < t.Length; i++) t[i] = new Vector3(xzw[i * 3], xzw[i * 3 + 1], xzw[i * 3 + 2]); trails.Add(t); }
    static float S(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    public static Texture2D Paint(List<Rect> lots, List<Vector3> trees)
    {
        var r = new float[W * H]; var g = new float[W * H]; var l = new float[W * H]; const float C = WX / W;
        Func<float, int> I = x => Mathf.Clamp(Mathf.RoundToInt((x - X0) / C), 0, W - 1), J = z => Mathf.Clamp(Mathf.RoundToInt((z - Z0) / C), 0, H - 1);
        // the loop road is a rounded rectangle: earth and gravel where the pavement ends
        for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { float x = X0 + i * C, z = Z0 + j * C, qx = Mathf.Abs(x) - (Layout.LoopX - 14), qz = Mathf.Abs(z - 70) - (70 - 14), sd = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qz, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qz), 0) - 14, e = Mathf.Abs(sd) - 7.5f; int k = j * W + i; if (e < 3) { r[k] = 1 - S((e - .1f) / 1.9f); g[k] = .72f * (1 - S((e - .05f) / .6f)); } }
        foreach (var q in lots) { int i0 = I(q.xMin - 2.2f), i1 = I(q.xMax + 2.2f), j0 = J(q.yMin - 2.2f), j1 = J(q.yMax + 2.2f); if (q.width < 4) continue; for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float x = X0 + i * C, z = Z0 + j * C, dx = Mathf.Max(0, Mathf.Max(q.xMin - x, x - q.xMax)), dz = Mathf.Max(0, Mathf.Max(q.yMin - z, z - q.yMax)), e = Mathf.Sqrt(dx * dx + dz * dz); int k = j * W + i; r[k] = Mathf.Max(r[k], .95f * (1 - S((e - .1f) / 1.7f))); g[k] = Mathf.Max(g[k], .6f * (1 - S(e / .45f))); } }
        foreach (var t in trails) for (int n = 0; n < t.Length - 1; n++) { Vector3 a = t[n], b = t[n + 1]; float m = 3; int i0 = I(Mathf.Min(a.x, b.x) - m), i1 = I(Mathf.Max(a.x, b.x) + m), j0 = J(Mathf.Min(a.y, b.y) - m), j1 = J(Mathf.Max(a.y, b.y) + m); Vector2 d = new Vector2(b.x - a.x, b.y - a.y); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float x = X0 + i * C, z = Z0 + j * C, u = Mathf.Clamp01(((x - a.x) * d.x + (z - a.y) * d.y) / d.sqrMagnitude), w = Mathf.Lerp(a.z, b.z, u); x += (Kit.Noise(z * .11f, 3) - .5f) * 2.4f; z += (Kit.Noise(x * .11f, 9) - .5f) * 2.4f; float e = new Vector2(x - a.x - d.x * u, z - a.y - d.y * u).magnitude; int k = j * W + i; r[k] = Mathf.Max(r[k], 1 - S((e - w * .55f) / (w * .9f))); } }
        foreach (var t in trees) { int i0 = I(t.x - 3.5f), i1 = I(t.x + 3.5f), j0 = J(t.z - 3.5f), j1 = J(t.z + 3.5f); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float x = X0 + i * C - t.x, z = Z0 + j * C - t.z, e = Mathf.Sqrt(x * x + z * z); int k = j * W + i; l[k] = Mathf.Max(l[k], 1 - S((e - 1.2f) / 2.2f)); r[k] = Mathf.Max(r[k], .9f * (1 - S((e - .35f) / .8f))); } }
        var px = new Color32[W * H]; grow = new byte[W * H]; for (int k = 0; k < px.Length; k++) { px[k] = new Color32((byte)(Mathf.Clamp01(r[k]) * 255), (byte)(Mathf.Clamp01(g[k]) * 255), (byte)(Mathf.Clamp01(l[k]) * 255), 255); grow[k] = (byte)(255 * Mathf.Clamp01(1 - Mathf.Max(r[k], g[k]) * 1.5f)); }
        trails.Clear(); var tx = new Texture2D(W, H, TextureFormat.RGBA32, true, true) { name = "groundmask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; tx.SetPixels32(px); tx.Apply(true, true); return tx;
    }
    /// 0..1: how much grass stands here in the town; -1 outside the mask.
    public static float Grow(float x, float z) { float u = (x - X0) / WX * W, v = (z - Z0) / WZ * H; if (grow == null || u < 0 || v < 0 || u >= W || v >= H) return -1; return grow[(int)v * W + (int)u] / 255f; }
}

/// Grass blades around the camera, drawn with GPU instancing. Cells of 6 m are planted when the player comes near and kept; only cells in view are sent to the GPU.
public class GrassField : MonoBehaviour
{
    const float Cell = 6; const int Base = 40, Near = 118; public static float Reach = 46; static float NearReach = 17; public static GrassField I;
    class Plot { public Matrix4x4[] m, f; public int b; public Bounds box; } // m[0..b) base layer, the rest only close by; f flowers
    readonly Dictionary<long, Plot> plots = new Dictionary<long, Plot>(); readonly Matrix4x4[] far = new Matrix4x4[1023], close = new Matrix4x4[1023], flo = new Matrix4x4[1023]; int nf, nc, nl; Mesh wide, tuft, flower; Material mf, mc, ml; readonly Plane[] fr = new Plane[6]; RaycastHit hit; static readonly int PushId = Shader.PropertyToID("_Push"); Camera cam; readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
    public static void Make(Transform p) { I = Kit.Node(p, Vector3.zero, "GrassField").AddComponent<GrassField>(); SelfTest.Do["nograss"] = () => I.enabled = false; SelfTest.Do["grass"] = () => I.enabled = true; }
    void Awake() { wide = Blades(3, 9, 3, .030f, .36f); tuft = Blades(8, 15, 3, .017f, .28f); flower = Flowers(); mf = Mat(Reach * .72f, Reach); mc = Mat(NearReach * .55f, NearReach); ml = Mat(22, 34); }
    float was = -1; static Material Mat(float a, float b) { var m = new Material(Kit.Sh("Grass")) { enableInstancing = true }; m.SetVector("_Fade", new Vector4(a, b, 0, 0)); return m; }
    static Mesh Blades(int seed, int n, int seg, float w, float spread)
    {
        var rn = new System.Random(seed); Func<float, float, float> R = (a, b) => a + (float)rn.NextDouble() * (b - a); var v = new List<Vector3>(); var c = new List<Color32>(); var nn = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float an = R(0, 6.28f), h = R(.13f, .30f), lean = R(.03f, .14f), yaw = R(0, 6.28f), rr = Mathf.Sqrt(R(0, 1)) * spread; var o = new Vector3(Mathf.Cos(an) * rr, -.02f, Mathf.Sin(an) * rr); var side = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)); var fw = new Vector3(-side.z, 0, side.x); byte rnd = (byte)rn.Next(256); int k = v.Count;
            for (int s = 0; s < seg; s++) { float u = s / (float)seg; var q = o + Vector3.up * h * u + fw * lean * u * u; float ww = w * (1 - u * .55f); v.Add(q - side * ww / 2); v.Add(q + side * ww / 2); for (int e = 0; e < 2; e++) { c.Add(new Color32((byte)(u * 255), 0, rnd, 255)); nn.Add(fw); } if (s > 0) t.AddRange(new[] { k + s * 2 - 2, k + s * 2, k + s * 2 - 1, k + s * 2 - 1, k + s * 2, k + s * 2 + 1 }); }
            v.Add(o + Vector3.up * h + fw * lean); c.Add(new Color32(255, 0, rnd, 255)); nn.Add(fw); int m = k + seg * 2; t.AddRange(new[] { m - 2, m, m - 1 });
        }
        return Fin(v, nn, c, t);
    }
    static Mesh Fin(List<Vector3> v, List<Vector3> n, List<Color32> c, List<int> t) { var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.up * .2f, new Vector3(1.4f, .8f, 1.4f)); m.UploadMeshData(true); return m; }
    static Mesh Flowers()
    {
        var rn = new System.Random(5); Func<float, float, float> R = (a, b) => a + (float)rn.NextDouble() * (b - a); var v = new List<Vector3>(); var c = new List<Color32>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < 7; i++) { float a = R(0, 6.28f), r = R(.02f, .3f), h = R(.14f, .27f), pr = R(.024f, .038f); var o = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); var top = o + new Vector3(R(-.04f, .04f), h, R(-.04f, .04f)); int k = v.Count; v.Add(o - Vector3.right * .004f); v.Add(o + Vector3.right * .004f); v.Add(top); for (int q = 0; q < 3; q++) { n.Add(Vector3.up); c.Add(new Color32((byte)(q == 2 ? 200 : 0), 0, 90, 255)); } t.AddRange(new[] { k, k + 2, k + 1 }); k = v.Count; v.Add(top - Vector3.up * .004f); n.Add(Vector3.up); c.Add(new Color32(150, 210, 60, 255)); for (int q = 0; q < 10; q++) { float w = q * Mathf.PI / 5, rr = q % 2 == 0 ? pr : pr * .5f; v.Add(top + new Vector3(Mathf.Cos(w) * rr, .006f, Mathf.Sin(w) * rr)); n.Add(Vector3.up); c.Add(new Color32(255, 255, 128, 255)); } for (int q = 0; q < 10; q++) t.AddRange(new[] { k, k + 1 + (q + 1) % 10, k + 1 + q }); }
        return Fin(v, n, c, t);
    }
    /// Places that are still being built get their grass afterwards (their floors are not there yet).
    static bool Building(float x, float z) { foreach (var a in Region.Areas) if (!a.Built && new Vector2(x - a.c.x, z - a.c.z).sqrMagnitude < (a.r + 30) * (a.r + 30)) return true; return false; }
    Plot Plant(int ci, int cj)
    {
        var p = new Plot(); var rn = new System.Random(ci * 73856093 ^ cj * 19349663); Func<float, float, float> R = (a, b) => a + (float)rn.NextDouble() * (b - a); var l = new List<Matrix4x4>(); var fl = new List<Matrix4x4>(); float lo = 1e9f, hi = -1e9f;
        for (int i = 0; i < Near; i++)
        {
            float x = (ci + R(0, 1)) * Cell, z = (cj + R(0, 1)) * Cell, s = R(.75f, 1.35f), yaw = R(0, 360), keep = R(0, 1); if (i == Base) p.b = l.Count; float y; if (!Ok(x, z, keep, out y)) continue; float pat = Kit.Noise(x * .07f, z * .07f + 40); s *= .7f + pat * .75f; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); l.Add(Matrix4x4.TRS(new Vector3(x, y - .03f, z), Quaternion.Euler(0, yaw, 0), new Vector3(s, s * (.8f + keep * .4f), s)));
            if (i < 60 && Kit.Noise(x * .055f + 80, z * .055f) > .56f && i % 3 == 0) fl.Add(Matrix4x4.TRS(new Vector3(x + .2f, y - .02f, z), Quaternion.Euler(0, yaw, 0), Vector3.one * R(.9f, 1.5f)));
        }
        if (l.Count == 0) return p; if (p.b == 0) p.b = Mathf.Min(l.Count, Base); p.m = l.ToArray(); p.f = fl.ToArray(); p.box = new Bounds(new Vector3((ci + .5f) * Cell, (lo + hi) / 2 + .2f, (cj + .5f) * Cell), new Vector3(Cell + 1, hi - lo + 1, Cell + 1)); return p;
    }
    static readonly List<long> gone = new List<long>();
    /// Where every tuft of this cell stands (again = plant it anew). For the test: a cell must always grow the same way.
    public List<Vector3> Feet(Vector3 at, bool again) { int i = Mathf.FloorToInt(at.x / Cell), j = Mathf.FloorToInt(at.z / Cell); Plot p; var l = new List<Vector3>(); if (again) p = Plant(i, j); else if (!plots.TryGetValue(((long)i << 32) ^ (uint)j, out p)) return l; if (p.m != null) foreach (var m in p.m) l.Add(m.GetColumn(3)); return l; }
    public bool Grows(float x, float z) { float y; return Ok(x, z, 1, out y) || Ok(x, z, 0, out y); }
    bool Ok(float x, float z, float keep, out float y)
    {
        y = Land.Y(x, z); float gm = GroundMask.Grow(x, z); if (x > 200 || Land.RoadDist(x, z) < 5.6f || gm >= 0 && gm < .25f + keep * .7f || y < 1.7f && z < -240) return false; if (gm < 0) { if (Land.RoadDist(x, z) < 8.6f + keep * 1.6f || Land.Slope(x, z) > .75f || Land.StreamDist(x, z) < 5 && x < -330) return false; foreach (var w in Land.Worn) if (new Vector2(x - w.x, z - w.y).sqrMagnitude < w.z * w.z * .8f) return false; }
        // nearest hit only (RaycastNonAlloc gives any hit, which put grass on shop floors). Nothing may stand on it: floors, walls, pavements, parked things
        if (Physics.Raycast(new Vector3(x, y + 9, z), Vector3.down, out hit, 9.4f, 1, QueryTriggerInteraction.Ignore) && !hit.rigidbody && hit.collider.name != "terra" && hit.collider.name != "groundCollider") return false; var m = new Vector2(x + 530, z - 222); return m.sqrMagnitude > 200; /* the paved lookout is part of the ground mesh */
    }
    void LateUpdate()
    {
        var g = Game.I; if (!g || g.title || !g.player) return; cam = g.player.cam; var e = cam.transform.position; if (!cam.enabled || e.y > 200) return; if (was != Reach) { was = Reach; mf.SetVector("_Fade", new Vector4(Reach * .72f, Reach, 0, 0)); float nr = Mathf.Min(NearReach, Reach); mc.SetVector("_Fade", new Vector4(nr * .55f, nr, 0, 0)); } Shader.SetGlobalVector(PushId, g.player.Driving ? new Vector3(0, -99, 0) : g.player.transform.position); GeometryUtility.CalculateFrustumPlanes(cam, fr); nf = nc = nl = 0; int ci = Mathf.FloorToInt(e.x / Cell), cj = Mathf.FloorToInt(e.z / Cell), rc = Mathf.CeilToInt(Reach / Cell);  if (plots.Count > 1500) { /* forget the far ones only: throwing all away made the grass vanish and grow again around you */ gone.Clear(); foreach (var q in plots) { int px = (int)(q.Key >> 32), pz = (int)(uint)q.Key; if (Mathf.Abs(px - ci) > rc * 2 || Mathf.Abs(pz - cj) > rc * 2) gone.Add(q.Key); } foreach (var q in gone) plots.Remove(q); } watch.Restart(); long most = (long)(System.Diagnostics.Stopwatch.Frequency * (plots.Count < 30 ? .003 : .0006)); // planting may take .6 ms per frame
        for (int r = 0; r <= rc; r++) for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i += Mathf.Abs(j) == r ? 1 : Mathf.Max(1, 2 * r))
        {
            float dx = Mathf.Max(0, Mathf.Abs((ci + i + .5f) * Cell - e.x) - Cell / 2), dz = Mathf.Max(0, Mathf.Abs((cj + j + .5f) * Cell - e.z) - Cell / 2), d = Mathf.Sqrt(dx * dx + dz * dz); if (d > Reach) continue; long key = ((long)(ci + i) << 32) ^ (uint)(cj + j); Plot p; if (!plots.TryGetValue(key, out p)) { if (watch.ElapsedTicks > most || Building((ci + i + .5f) * Cell, (cj + j + .5f) * Cell)) continue; plots[key] = p = Plant(ci + i, cj + j); }
            if (p.m == null || !GeometryUtility.TestPlanesAABB(fr, p.box)) continue; Add(p.m, 0, p.b, far, ref nf, wide, mf); if (d < NearReach) Add(p.m, p.b, p.m.Length - p.b, close, ref nc, tuft, mc); if (d < 34) Add(p.f, 0, p.f.Length, flo, ref nl, flower, ml);
        }
        Flush(far, ref nf, wide, mf); Flush(close, ref nc, tuft, mc); Flush(flo, ref nl, flower, ml);
    }
    void Add(Matrix4x4[] s, int a, int n, Matrix4x4[] b, ref int c, Mesh m, Material mat) { if (n <= 0) return; if (c + n > 1023) Flush(b, ref c, m, mat); Array.Copy(s, a, b, c, n); c += n; }
    void Flush(Matrix4x4[] b, ref int c, Mesh m, Material mat) { if (c > 0) Graphics.DrawMeshInstanced(m, 0, mat, b, c, null, ShadowCastingMode.Off, true, 0, cam, LightProbeUsage.Off); c = 0; }
}
