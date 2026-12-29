using System;
using System.Collections.Generic;
using UnityEngine;

/// Height of the ground everywhere, fine terrain chunks around the new roads, the sea, the stream and the edges of the world.
/// The old town (x -200..200, z -82..205) stays flat at 0; mountains, beach and centre are shaped from the road heights.
public static class Land
{
    public const float C = 3.5f, Sea = -1f; const float X0 = -672, Z0 = -448; const int NX = 193, NZ = 257, CH = 16; // fine lattice, 56 m chunks
    static float[] d, ry, dr, hgt; const int GX = 70, GZ = 80; const float QX = -868, QZ = -630, Q = 14; static float[] cw, cy, cd;
    static readonly Vector2[] stream = { new Vector2(-660, 90), new Vector2(-602, 93), new Vector2(-596, 93), new Vector2(-574, 94), new Vector2(-556, 104), new Vector2(-532, 98), new Vector2(-508, 78), new Vector2(-480, 58), new Vector2(-440, 30), new Vector2(-400, -20), new Vector2(-370, -80), new Vector2(-352, -150), new Vector2(-344, -215), new Vector2(-340, -262), new Vector2(-338, -312) }; static readonly float[] bed = { 88, 85, 53.5f, 53.2f, 50, 46, 39, 31, 22, 13, 7, 3.2f, .2f, -.9f, -2.4f };
    static float S(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    static float Box(float x, float z, float x0, float x1, float z0, float z1, float fall) { float dx = Mathf.Max(0, Mathf.Max(x0 - x, x - x1)), dz = Mathf.Max(0, Mathf.Max(z0 - z, z - z1)); return 1 - S(Mathf.Sqrt(dx * dx + dz * dz) / fall); }
    static float G(float x, float z, float cx, float cz, float h, float r) { float q = ((x - cx) * (x - cx) + (z - cz) * (z - cz)) / (r * r); return q > 9 ? 0 : h * Mathf.Exp(-q); }

    // ---------- height ----------
    static void Raster()
    {
        d = new float[NX * NZ]; ry = new float[NX * NZ]; dr = new float[NX * NZ]; for (int i = 0; i < d.Length; i++) d[i] = 1e4f; cw = new float[GX * GZ]; cy = new float[GX * GZ]; cd = new float[GX * GZ]; for (int i = 0; i < cd.Length; i++) cd[i] = 1e4f;
        foreach (var r in Roads.All)
        {
            if (r.id == "autodromo") continue; for (int k = 0; k < r.p.Length; k += 2)
            {
                var p = r.p[k]; if (!r.OnBridge(r.cum[k])) { int ci = Mathf.RoundToInt((p.x - X0) / C), cj = Mathf.RoundToInt((p.z - Z0) / C); for (int j = Mathf.Max(0, cj - 13); j <= Mathf.Min(NZ - 1, cj + 13); j++) for (int i = Mathf.Max(0, ci - 13); i <= Mathf.Min(NX - 1, ci + 13); i++) { float dx = X0 + i * C - p.x, dz = Z0 + j * C - p.z, e = Mathf.Sqrt(dx * dx + dz * dz) - (r.half - 4.5f); int q = j * NX + i; if (e < d[q]) { d[q] = e; ry[q] = p.y; dr[q] = Mathf.Lerp(.05f, r.drop, r.town ? 0 : S(Mathf.Abs(p.y) / 3 + (r.dirt ? 1 : 0))); } } }
                if (k % 8 != 0) continue; int a = Mathf.RoundToInt((p.x - QX) / Q), b = Mathf.RoundToInt((p.z - QZ) / Q); for (int j = Mathf.Max(0, b - 12); j <= Mathf.Min(GZ - 1, b + 12); j++) for (int i = Mathf.Max(0, a - 12); i <= Mathf.Min(GX - 1, a + 12); i++) { float dx = QX + i * Q - p.x, dz = QZ + j * Q - p.z, e = dx * dx + dz * dz, w = 1 / ((e + 250) * (e + 250)); int q = j * GX + i; cw[q] += w; cy[q] += w * p.y; e = Mathf.Sqrt(e); if (e < cd[q]) cd[q] = e; }
            }
        }
        for (int i = 0; i < cw.Length; i++) if (cw[i] > 0) cy[i] /= cw[i];
    }
    static float Bil(float[] a, int w, int h, float u, float v) { int i = Mathf.Clamp((int)u, 0, w - 2), j = Mathf.Clamp((int)v, 0, h - 2); u = Mathf.Clamp01(u - i); v = Mathf.Clamp01(v - j); int k = j * w + i; return Mathf.Lerp(Mathf.Lerp(a[k], a[k + 1], u), Mathf.Lerp(a[k + w], a[k + w + 1], u), v); }
    /// Shape of the land without the road cuts.
    static float Nat(float x, float z)
    {
        float wild = Town.HillH(x, z) + (x < 0 ? G(x, z, -470, 372, 70, 95) + G(x, z, -668, 205, 78, 85) + G(x, z, -430, 80, 34, 62) + G(x, z, -690, 60, 62, 80) + G(x, z, -634, 100, 30, 34) + G(x, z, -690, -130, 58, 90) + G(x, z, -430, -110, 26, 70) : 0), y = wild;
        if (x < 60 && x > QX && z > QZ && z < 480) { float u = (x - QX) / Q, v = (z - QZ) / Q, near = Bil(cd, GX, GZ, u, v), b = Bil(cy, GX, GZ, u, v); float t = S((near - 20) / 125); y = Mathf.Lerp(b, wild, t) + (Kit.Noise(x * .021f, z * .021f) - .45f) * 13 * S((near - 12) / 55) + (Kit.Noise(x * .09f, z * .09f) - .5f) * 2.4f * S((near - 9) / 14); }
        y = Mathf.Lerp(y, 0, Box(x, z, -222, -8, 160, 400, 34) /* wide enough for the car meet: the meadow used to cover its asphalt */); y = Mathf.Lerp(y, .72f + (Kit.Noise(x * .05f, z * .05f) - .5f) * .5f, Box(x, z, -455, -118, -275, -196, 38));
        if (x < 160) { float head = 46 * S((Mathf.Abs(x + 285) - 165) / 70) + 170 * S((x + 75) / 200), zs = -270 - head + Mathf.Sin(x * .028f) * 5 + Mathf.Sin(x * .071f) * 2.5f, e = zs - z; if (e > -30) { float sand = .72f - e * .047f; if (e > 60) sand -= (e - 60) * .05f; y = Mathf.Lerp(y, Mathf.Max(sand, -9), S((e + (head > 1 ? 10 : 6)) / (head > 1 ? 26 : 10))); } }
        if (x >= 0 && z < -430) y = Mathf.Lerp(y, -9, S((-430 - z) / 40) * S((60 - x) / 60));
        float ox = Mathf.Max(0, Mathf.Abs(x) - 200), oz = Mathf.Max(0, Mathf.Max(-82 - z, z - 205)); if (x > 0 && ox > 0) return y; return y * S(Mathf.Sqrt(ox * ox + oz * oz) / 22);
    }
    /// Levelled spots: x, z, radius, height.
    static readonly Vector4[] Pads = { new Vector4(-530, 222, 14, 70.5f), new Vector4(-206, 214, 19, .35f), new Vector4(-586, 122, 7, 62.6f) };
    static float StreamDist(float x, float z, out float b) { float best = 1e9f; b = 0; for (int i = 0; i < stream.Length - 1; i++) { Vector2 p = stream[i], e = stream[i + 1] - p; float t = Mathf.Clamp01(((x - p.x) * e.x + (z - p.y) * e.y) / e.sqrMagnitude), q = new Vector2(p.x + e.x * t - x, p.y + e.y * t - z).magnitude; if (q < best) { best = q; b = Mathf.Lerp(bed[i], bed[i + 1], t); } } return best; }
    static float Raw(float x, float z, int q)
    {
        float y = Vale.Shape(x, z, Nat(x, z)); foreach (var p in Pads) { float e = new Vector2(x - p.x, z - p.y).magnitude; if (e < p.z + 14) y = Mathf.Lerp(p.w, y, S((e - p.z) / 14)); } if (q >= 0 && d[q] < 45) { float flat = 4.5f + 4.3f, df = Mathf.Abs(y - ry[q]); y = Mathf.Lerp(ry[q] - dr[q], y, S((d[q] - flat) / Mathf.Min(34, 7 + df * 1.5f))); }
        if (x < -330 && z < 130 && z > -330) { float b, s = StreamDist(x, z, out b); if (s < 26) { bool cliff = x < -596 && x > -622; float w = cliff ? 9 : 5; y = Mathf.Min(y, Mathf.Lerp(b, y, S((s - w * .45f) / (w + (y - b) * .8f)))); if (x < -601 && x > -650 && s < 34) y = Mathf.Max(y, Mathf.Lerp(b, Mathf.Lerp(90, 66, S((s - 8) / 26)) + 5 * Kit.Noise(x * .13f, z * .13f), S((s - 2.5f) / 6)) * S((34 - s) / 16)); } }
        { float px = (x - Falls.Pool.x) / Falls.Rx, pz = (z - Falls.Pool.z) / Falls.Rz, e = Mathf.Sqrt(px * px + pz * pz); if (e < 1.4f) y = Mathf.Min(y, Mathf.Lerp(Falls.Pool.y - 1, y, S((e - .55f) / .75f))); } // the pool under the waterfall
        return Vale.Dig(x, z, y);
    }
    /// Ground height at any point (what you see and stand on).
    public static float Y(float x, float z) { if (hgt == null) return 0; if (z < -392.1f) { float isle = AguaMapa.Isle(x, z); if (isle > -8.9f) return isle; } /* islands: their own fine ground, World/AguaMapa.cs */ float u = (x - X0) / C, v = (z - Z0) / C; if (u >= 0 && v >= 0 && u <= NX - 1 && v <= NZ - 1 && Fine(x, z)) { int i = Mathf.Min((int)u, NX - 2), j = Mathf.Min((int)v, NZ - 2); u -= i; v -= j; int k = j * NX + i; float a = hgt[k], b = hgt[k + 1], c = hgt[k + NX], e = hgt[k + NX + 1]; return u > v ? a + (b - a) * u + (e - b) * v : a + (c - a) * v + (e - c) * u; } if (farY != null) { u = (x - FX) / 14; v = (z - FZ) / 14; if (u >= 0 && v >= 0 && u <= FN && v <= FM) { /* the coarse mesh has straight 14 m triangles: follow them, or houses on the far hills hang in the air */ int i = Mathf.Min((int)u, FN - 1), j = Mathf.Min((int)v, FM - 1); u -= i; v -= j; int k = j * (FN + 1) + i; float a = farY[k], b = farY[k + 1], c = farY[k + FN + 1], e = farY[k + FN + 2]; return u > v ? a + (b - a) * u + (e - b) * v : a + (c - a) * v + (e - c) * u; } } return Raw(x, z, -1); }
    static float[] farY; const int FN = 114, FM = 101; const float FX = -868, FZ = -630;
    public static Vector3 P(float x, float z, float up = 0) { return new Vector3(x, Y(x, z) + up, z); }
    /// Distance to the nearest road edge line (1e4 when far), for keeping trees off the tarmac.
    public static float RoadDist(float x, float z) { int i = Mathf.RoundToInt((x - X0) / C), j = Mathf.RoundToInt((z - Z0) / C); return d == null || i < 0 || j < 0 || i >= NX || j >= NZ ? 1e4f : d[j * NX + i]; }
    public static float StreamDist(float x, float z) { float b; return StreamDist(x, z, out b); }
    public static float Slope(float x, float z) { return new Vector2(Y(x + 2, z) - Y(x - 2, z), Y(x, z + 2) - Y(x, z - 2)).magnitude / 4; }
    static bool Fine(float x, float z) { return Chunk(Mathf.FloorToInt(x / 56), Mathf.FloorToInt(z / 56)); }
    static bool Chunk(int i, int j) { return i >= -12 && i <= -4 && j >= -7 && j <= 5 || i >= -3 && i <= -2 && j >= -7 && j <= -2 || i >= -4 && i <= -1 && j >= 3 && j <= 7; }

    // ---------- meshes ----------
    public static Material terra;
    public static void Build(Transform g)
    {
        farY = null; Raster(); hgt = new float[NX * NZ]; for (int j = 0; j < NZ; j++) for (int i = 0; i < NX; i++) { float x = X0 + i * C, z = Z0 + j * C; if (Fine(x, z) || Fine(x - 1, z) || Fine(x, z - 1) || Fine(x - 1, z - 1)) hgt[j * NX + i] = Raw(x, z, j * NX + i); else hgt[j * NX + i] = Raw(x, z, -1); }
        for (int k = 0; k < 6; k++) Fit(k < 3);
        // edges next to the coarse ground follow its straight 14 m lines
        for (int cj = -8; cj < 8; cj++) for (int ci = -12; ci < 0; ci++) { if (!Chunk(ci, cj)) continue; int i0 = (ci + 12) * CH, j0 = (cj + 8) * CH; if (!Chunk(ci - 1, cj)) Edge(i0, j0, 0, 1); if (!Chunk(ci + 1, cj)) Edge(i0 + CH, j0, 0, 1); if (!Chunk(ci, cj - 1)) Edge(i0, j0, 1, 0); if (!Chunk(ci, cj + 1)) Edge(i0, j0 + CH, 1, 0); }
        terra = new Material(Kit.Sh("Terra")) { name = "terra" }; terra.mainTexture = Resources.Load<Texture2D>("Tex/leafy_grass_d"); terra.SetTexture("_BumpMap", Resources.Load<Texture2D>("Tex/leafy_grass_n")); terra.SetTexture("_Dirt", Resources.Load<Texture2D>("Tex/park_dirt_d")); terra.SetTexture("_DirtN", Resources.Load<Texture2D>("Tex/park_dirt_n")); terra.SetTexture("_Sparse", Resources.Load<Texture2D>("Tex/sparse_grass_d")); terra.SetVector("_MaskR", new Vector4(GroundMask.X0, GroundMask.Z0, 1 / GroundMask.WX, 1 / GroundMask.WZ));
        for (int cj = -8; cj < 8; cj++) for (int ci = -12; ci < 0; ci++) if (Chunk(ci, cj)) Chunk_(g, (ci + 12) * CH, (cj + 8) * CH);
        Far(g); Water(g); Walls(g);
    }
    /// The lattice is 3.5 m wide, so between two of its points the ground may cut through a road or hang far below it: move the corners there.
    static void Fit(bool raise)
    {
        foreach (var r in Roads.All)
        {
            if (r.id == "autodromo" || r.id == "vila") continue; for (int k = 0; k < r.p.Length; k++)
            {
                float s = r.cum[k]; if (r.OnBridge(s)) continue; bool by = r.OnBridge(s - 6) || r.OnBridge(s + 6); foreach (float off in new[] { -r.half - .5f, -r.half * .75f, -r.half * .38f, 0, r.half * .38f, r.half * .75f, r.half + .5f })
                {
                    var q = r.p[k] + r.r[k] * off; float u = (q.x - X0) / C, v = (q.z - Z0) / C; if (u < 1 || v < 1 || u > NX - 2 || v > NZ - 2 || !Fine(q.x, q.z)) continue; int i = (int)u, j = (int)v; u -= i; v -= j; int a = j * NX + i, b = u > v ? a + 1 : a + NX, c = a + NX + 1; float wa = 1 - Mathf.Max(u, v), wc = Mathf.Min(u, v), wb = 1 - wa - wc, y = hgt[a] * wa + hgt[b] * wb + hgt[c] * wc, d = 0;
                    if (y > q.y - .03f) d = q.y - .07f - y; else if (raise && !by && y < q.y - .5f && StreamDist(q.x, q.z) > 10) d = q.y - .42f - y; if (d == 0) continue; d /= wa * wa + wb * wb + wc * wc; hgt[a] += d * wa; hgt[b] += d * wb; hgt[c] += d * wc;
                }
            }
        }
    }
    static void Edge(int i, int j, int di, int dj) { for (int k = 0; k < CH; k += 4) { float a = hgt[(j + dj * k) * NX + i + di * k], b = hgt[(j + dj * (k + 4)) * NX + i + di * (k + 4)]; for (int q = 1; q < 4; q++) hgt[(j + dj * (k + q)) * NX + i + di * (k + q)] = Mathf.Lerp(a, b, q / 4f); } }
    static float H(int i, int j) { return hgt[Mathf.Clamp(j, 0, NZ - 1) * NX + Mathf.Clamp(i, 0, NX - 1)]; }
    static Color32 Col(float x, float z, float y, float dist)
    {
        float sand = z < -196 ? S((-262 - z) / 9 + (Kit.Noise(x * .2f, z * .2f) - .5f) * .8f) * S((3.4f - y) / 1.6f) : 0, dirt = 0; var r = dist; if (r < 8.5f) dirt = S((8.8f - r) / 3) * .9f; float b, s = x < -330 && z < 130 ? StreamDist(x, z, out b) : 99; if (s < 5) dirt = Mathf.Max(dirt, S((5.5f - s) / 3)); foreach (var p in Worn) { float q = new Vector2(x - p.x, z - p.y).magnitude; if (q < p.z) dirt = Mathf.Max(dirt, S((p.z - q) / 5) * p.w); }
        return new Color32(255, (byte)(sand * 255), (byte)(Mathf.Clamp01(dirt) * 255), 255);
    }
    /// Bare earth patches: x, z, radius, strength.
    public static readonly Vector4[] Worn = { new Vector4(-206, 214, 17, .95f), new Vector4(-586, 122, 9, .9f), new Vector4(-330, -214, 12, .6f), new Vector4(-204, -190, 14, .5f), new Vector4(-190, 372, 20, .6f), new Vector4(-379.6f, 2.8f, 7.5f, .95f) /* bare earth in the forest clearing */ };
    static void Chunk_(Transform g, int i0, int j0)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); for (int j = 0; j <= CH; j++) for (int i = 0; i <= CH; i++) { int a = i0 + i, b = j0 + j; float x = X0 + a * C, z = Z0 + b * C, y = H(a, b); v.Add(new Vector3(x, y - .04f, z)); n.Add(new Vector3(H(a - 1, b) - H(a + 1, b), 2 * C, H(a, b - 1) - H(a, b + 1)).normalized); c.Add(Col(x, z, y, d[Mathf.Min(b, NZ - 1) * NX + Mathf.Min(a, NX - 1)])); }
        for (int j = 0; j < CH; j++) for (int i = 0; i < CH; i++) { int k = j * (CH + 1) + i; t.AddRange(new[] { k, k + CH + 1, k + CH + 2, k, k + CH + 2, k + 1 }); }
        var m = Kit.Make(v, t, null, n); m.SetColors(c); var o = Kit.MeshObj(g, m, terra, Vector3.zero, null, null, "terra"); o.AddComponent<MeshCollider>().sharedMesh = m;
    }
    /// Coarse ground around everything else, seen from far away.
    static void Far(Transform g)
    {
        const int N = FN, M = FM; const float x0 = FX, z0 = FZ; var fy = new float[(N + 1) * (M + 1)]; var v = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
        for (int j = 0; j <= M; j++) for (int i = 0; i <= N; i++) { float x = x0 + i * 14, z = z0 + j * 14; int a = Mathf.RoundToInt((x - X0) / C), b = Mathf.RoundToInt((z - Z0) / C); float y = a >= 0 && b >= 0 && a < NX && b < NZ ? hgt[b * NX + a] : Raw(x, z, -1); fy[v.Count] = y; v.Add(new Vector3(x, y - .04f, z)); c.Add(new Color32(255, (byte)(z < -260 && y < 1 && x < 40 ? 255 : 0), 0, 255)); }
        for (int j = 0; j < M; j++) for (int i = 0; i < N; i++) { float x = x0 + i * 14 + 7, z = z0 + j * 14 + 7; if (Fine(x, z)) continue; int k = j * (N + 1) + i; t.AddRange(new[] { k, k + N + 1, k + N + 2, k, k + N + 2, k + 1 }); }
        var m = Kit.Make(v, t); m.SetColors(c); Kit.MeshObj(g, m, terra, Vector3.zero, null, null, "far"); farY = fy;
    }
    static void Walls(Transform g)
    {
        var col = Kit.Node(g, new Vector3(172.5f, -1, 61.5f), "groundCollider").AddComponent<BoxCollider>(); col.size = new Vector3(745, 2, 287); // flat town and race track: x -200..545, z -82..205
        Action<float, float, float, float> W = (x0, x1, z0, z1) => Kit.Node(g, new Vector3((x0 + x1) / 2, 100, (z0 + z1) / 2), "limit").AddComponent<BoxCollider>().size = new Vector3(x1 - x0 + 1, 400, z1 - z0 + 1); var T = Layout.Track;
        W(200, 200, -82, 65); W(200, 200, 75, 205); W(T.xMax, T.xMax, -70, 200); W(200, T.xMax, T.yMin, T.yMin); W(200, T.xMax, T.yMax, T.yMax); // track, as before
        W(-56, 200, -82, -82); W(0, 200, 205, 205); W(-56, -56, -660, -82); W(0, 0, 205, 447); W(-224, 0, 447, 447); W(-224, -224, 336, 447); W(-671, -224, 335, 335); W(-671, -671, -660, 335); W(-671, -56, -648, -648); /* the sea is open for boats down to the fog banks */
    }

    // ---------- water ----------
    public static Material WaterMat(float wave, string deep, string shallow) { var m = new Material(Kit.Sh("TideWater")); m.SetColor("_Deep", Kit.Hex(deep)); m.SetColor("_Shallow", Kit.Hex(shallow)); m.SetFloat("_Wave", wave); return m; }
    static void Water(Transform g)
    {
        var sea = WaterMat(1, "0b3f52", "2f9f98"); var near = new MB(); float[] zs = new float[92]; for (int i = 0; i < zs.Length; i++) zs[i] = i < 26 ? -262 - i * 4 : i < 84 ? -366 - (i - 26) * 5 : -656 - Mathf.Pow(i - 84, 2.2f) * 9; // finer rows at the shore and round the islands
        int nx = 140; for (int j = 0; j < zs.Length; j++) for (int i = 0; i <= nx; i++) { float x = -668 + i * 5, z = zs[j]; float dep = z < -656 ? 8 : Sea - Y(x, z); near.v.Add(new Vector3(x, Sea, z)); near.n.Add(Vector3.up); near.uv.Add(Vector2.zero); near.c.Add(new Color32((byte)(Mathf.Clamp01(dep / 8) * 255), 0, 0, 255)); }
        for (int j = 0; j < zs.Length - 1; j++) for (int i = 0; i < nx; i++) { int k = j * (nx + 1) + i; if (zs[j] > -650 && Mathf.Max(near.c[k].r, Mathf.Max(near.c[k + 1].r, Mathf.Max(near.c[k + nx + 1].r, near.c[k + nx + 2].r))) == 0) continue; near.t.AddRange(new[] { k, k + 1, k + nx + 2, k, k + nx + 2, k + nx + 1 }); } var top = near.Mesh(); NoShadow(Kit.MeshObj(g, top, sea, Vector3.zero, null, null, "mar")); Agua.Build(g, top);
        var far = new MB(); float e = zs[zs.Length - 1]; Action<float, float, float, float> F = (x0, x1, z0, z1) => { far.Quad(new Vector3(x0, Sea, z0), new Vector3(x1, Sea, z0), new Vector3(x1, Sea, z1), new Vector3(x0, Sea, z1), Vector3.up); for (int k = 0; k < 4; k++) far.c.Add(new Color32(255, 0, 0, 255)); }; F(-1700, 900, -2000, e); F(-1700, -668, e, -330); F(32, 900, e, -520); NoShadow(Kit.MeshObj(g, far.Mesh(), sea, Vector3.zero, null, null, "marlonge"));
        // stream and waterfall
        var st = WaterMat(.35f, "2b6b62", "7fc0ae"); var m = new MB(); float len = 0; for (int i = 0; i < stream.Length - 1; i++) { bool fall = i == 1; int n = fall ? 1 : Mathf.CeilToInt((stream[i + 1] - stream[i]).magnitude / 4); for (int k = 0; k < n; k++) { if (fall || i == 2 && Mathf.Lerp(stream[2].x, stream[3].x, (k + 1f) / n) < Falls.Pool.x + Falls.Rx * .8f) continue; /* fall and pool: Falls.cs */ Vector3 a = St(i, k / (float)n), b = St(i, (k + 1f) / n); float l = (b - a).magnitude; var s = new Vector3(b.z - a.z, 0, a.x - b.x).normalized; float w = i == 2 ? 4.2f : 2.7f; m.Quad(a - s * w, a + s * w, b + s * w, b - s * w, Vector3.up, new Vector2(0, len / 3), new Vector2(1, len / 3), new Vector2(1, (len + l) / 3), new Vector2(0, (len + l) / 3)); byte fo = (byte)(70); for (int q = 0; q < 4; q++) m.c.Add(new Color32(45, (byte)(i == 2 ? 90 : 200), fo, 255)); len += l; } }
        NoShadow(Kit.MeshObj(g, m.Mesh(), st, Vector3.zero, null, null, "riacho"));
    }
    static Vector3 St(int i, float t) { var p = Vector2.Lerp(stream[i], stream[i + 1], t); return new Vector3(p.x, Mathf.Lerp(bed[i], bed[i + 1], t) + .42f, p.y); }
    static void NoShadow(GameObject o) { var r = o.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; }
}
