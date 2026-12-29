using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Finds places on a vehicle: rays against its own meshes, in car space. Triangles are read once per model.
public class BodyRay
{
    public struct Hit { public Vector3 p, n; public string part; public bool ok; }
    Vector3[] a, e1, e2, n; string[] part; byte[] kind; static readonly Dictionary<string, BodyRay> all = new Dictionary<string, BodyRay>();
    public Vector3 doorMin, doorMax; public float plateF = -9, plateR = -9, plateFz, plateRz, glassTop, glassTopZ; public bool twoTone;
    public static BodyRay Of(CarDef d) { BodyRay r; if (all.TryGetValue(d.id, out r)) return r; return all[d.id] = new BodyRay(CarModel.Get(d.id), d); }
    BodyRay(CarModel m, CarDef d)
    {
        var A = new List<Vector3>(); var B = new List<Vector3>(); var C = new List<Vector3>(); var N = new List<Vector3>(); var P = new List<string>(); var G = new List<byte>(); doorMin = new Vector3(0, 9, 9); doorMax = new Vector3(0, -9, -9); glassTop = 0; bool dr = false;
        foreach (var q in m.pieces)
        {
            bool gl = q.mat == "glass", pt = q.mat == "paint"; if (q.part == "lod" || q.part.StartsWith("wheel") || q.part.StartsWith("lodw")) continue; var pv = m.pivot[q.part]; var v = q.mesh.vertices;
            if (q.part == "shell" && q.mat == "trim") { var cl = q.mesh.colors32; float f0 = 9, f1 = -9, r0 = 9, r1 = -9; for (int i = 0; i < v.Length; i++) if (cl[i].r > 228 && cl[i].r < 237 && cl[i].g > 229 && cl[i].b > 231 && cl[i].b < 240) { var w = v[i] + pv; if (Mathf.Abs(w.x) > .22f || Mathf.Abs(w.z) < d.len * .36f) continue; if (w.z > 0) { f0 = Mathf.Min(f0, w.y); f1 = Mathf.Max(f1, w.y); plateFz = Mathf.Max(plateFz, w.z); } else { r0 = Mathf.Min(r0, w.y); r1 = Mathf.Max(r1, w.y); plateRz = Mathf.Min(plateRz, w.z); } } if (f1 > f0) plateF = (f0 + f1) / 2; if (r1 > r0) plateR = (r0 + r1) / 2; }
            bool tr = q.mat == "trim" && q.part == "shell"; if (!gl && !pt && !tr) continue; if (pt && q.mesh.colors32.Any(c => c.g > 127)) twoTone = true; if (q.part == "doorR" && pt) { dr = true; foreach (var w in v) { doorMin = Vector3.Min(doorMin, w + pv); doorMax = Vector3.Max(doorMax, w + pv); } }
            var nr = q.mesh.normals; var t = q.mesh.triangles; for (int i = 0; i < t.Length; i += 3) { Vector3 x = v[t[i]] + pv, y = v[t[i + 1]] + pv, z = v[t[i + 2]] + pv; var nn = (nr[t[i]] + nr[t[i + 1]] + nr[t[i + 2]]).normalized; A.Add(x); B.Add(y - x); C.Add(z - x); N.Add(nn); P.Add(q.part); G.Add((byte)(gl ? 1 : pt ? 0 : 2)); if (gl && nn.z > .2f && x.y > glassTop && Mathf.Abs(x.x) < .3f) { glassTop = x.y; glassTopZ = x.z; } }
        }
        a = A.ToArray(); e1 = B.ToArray(); e2 = C.ToArray(); n = N.ToArray(); part = P.ToArray(); kind = G.ToArray(); if (!dr) { doorMin = new Vector3(0, .3f, -.4f); doorMax = new Vector3(0, d.hgt * .7f, .5f); }
    }
    /// First outer surface along the ray. what: 0 paint and glass, 1 paint only, 2 glass only, 3 everything of the shell.
    public Hit Cast(Vector3 o, Vector3 d, int what = 1, Func<string, bool> ok = null)
    {
        d.Normalize(); float best = 1e9f; int bi = -1; for (int i = 0; i < a.Length; i++)
        {
            if (what == 1 && kind[i] != 0 || what == 2 && kind[i] != 1 || what == 0 && kind[i] == 2 || Vector3.Dot(n[i], d) > -.02f) continue; var q = Vector3.Cross(d, e2[i]); float det = Vector3.Dot(e1[i], q); if (det > -1e-9f && det < 1e-9f) continue; float inv = 1 / det; var s = o - a[i]; float u = Vector3.Dot(s, q) * inv; if (u < 0 || u > 1) continue; var r = Vector3.Cross(s, e1[i]); float v = Vector3.Dot(d, r) * inv; if (v < 0 || u + v > 1) continue; float t = Vector3.Dot(e2[i], r) * inv; if (t > .0001f && t < best && (ok == null || ok(part[i]))) { best = t; bi = i; }
        }
        return bi < 0 ? new Hit() : new Hit { ok = true, p = o + d * best, n = n[bi], part = part[bi] };
    }
    /// Points spread evenly over the outside of the body (paint and windows), for counting how much of it is clean.
    public void Probe(int count, out List<Vector3> P, out List<Vector3> Q)
    {
        P = new List<Vector3>(); Q = new List<Vector3>(); float sum = 0; var area = new float[a.Length]; for (int i = 0; i < a.Length; i++) { if (kind[i] == 2) continue; var q = a[i] + (e1[i] + e2[i]) / 3; if (n[i].y < -.3f || q.x * n[i].x < -.05f || q.y < .25f) continue; sum += area[i] = Vector3.Cross(e1[i], e2[i]).magnitude; } if (sum <= 0) return;
        float step = sum / count, at = step / 2, run = 0; for (int i = 0; i < a.Length && P.Count < count; i++) { if (area[i] <= 0) continue; run += area[i]; if (run < at) continue; while (at <= run) at += step; var q = a[i] + (e1[i] + e2[i]) / 3; var h = Cast(q + n[i] * 1.2f, -n[i], 0); if (h.ok && (h.p - q).magnitude < .05f) { P.Add(q); Q.Add(n[i]); } }
    }
    public Hit Top(float x, float z, int what = 0) { return Cast(new Vector3(x, 4, z), Vector3.down, what); } public Hit Side(float s, float y, float z, int what = 1) { return Cast(new Vector3(s * 3, y, z), new Vector3(-s, 0, 0), what); }
    public Hit Front(float x, float y, int what = 1) { return Cast(new Vector3(x, y, 5), Vector3.back, what); } public Hit Back(float x, float y, int what = 1) { return Cast(new Vector3(x, y, -5), Vector3.forward, what); }
}

public partial class Girl
{
    /// Cut-out picture from the chest up, for big art on cars. 1024 x 1024, transparent.
    public static Texture Cutout(string id) { Texture2D t; string k = "cut_" + id; if (pics.TryGetValue(k, out t) && t) return t; t = Shoot(id, Pose.Wave, 18, .81f, 1.85f, 1024, 1024, "Joy", 0); if (t) { t.wrapMode = TextureWrapMode.Clamp; pics[k] = t; } return t; }
}

/// Draws stripes, flames, letters and stickers of a Style into one texture that the paint shader projects onto the car from five sides. Redrawn only when something changed.
public partial class Wrap
{
    public RenderTexture rt, banner, plate; readonly CarDef d; readonly BodyRay ray; public readonly float L, W, H; Style s; static Material mat; static readonly Dictionary<string, Texture2D> masks = new Dictionary<string, Texture2D>(); static Dictionary<string, string> glyph; public static int Select = -1; static readonly Color Ink = Kit.Hex("1a1418");
    public Wrap(CarDef def) { d = def; ray = BodyRay.Of(def); L = d.len + .24f; W = d.wid + .2f; H = d.hgt + .12f; }
    public static bool Needed(Style s) { return s.stamps.Count > 0 || s["fx"] != "" || s["chama"] != "" || s["xad"] != "" || s["num"] != "" || s["nome"] != "" || s["itlay"] != "" && s["adesivo"] != ""; }
    public Vector4 A { get { return new Vector4(L / 2, H, W / 2, 0); } } public Vector4 B { get { return new Vector4(1 / (L + W), 1 / (2 * H + W), 0, 0); } }
    static RenderTexture Make(int w, int h) { var r = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, anisoLevel = 8, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "livery" }; r.Create(); return r; }
    public void Free() { foreach (var r in new[] { rt, banner, plate }) if (r) { r.Release(); UnityEngine.Object.Destroy(r); } rt = banner = plate = null; }
    public bool Lost { get { return rt && !rt.IsCreated() || banner && !banner.IsCreated() || plate && !plate.IsCreated(); } }

    // ---------------- target
    static RenderTexture back; float cx0, cy0, cx1, cy1; int face;
    void Open(RenderTexture r, float w, float h) { back = RenderTexture.active; RenderTexture.active = r; GL.PushMatrix(); GL.LoadPixelMatrix(0, w, 0, h); GL.Viewport(new Rect(0, 0, r.width, r.height)); GL.Clear(false, true, Color.clear); cx0 = cy0 = 0; cx1 = w; cy1 = h; }
    static void Shut(RenderTexture r) { GL.PopMatrix(); RenderTexture.active = back; r.GenerateMips(); }
    void Face(int f) { face = f; if (f < 2) { cx0 = 0; cx1 = L; cy0 = f == 1 ? 0 : H; cy1 = cy0 + H; } else if (f == 2) { cx0 = 0; cx1 = L; cy0 = 2 * H; cy1 = 2 * H + W; } else if (f < 5) { cx0 = L; cx1 = L + W; cy0 = f == 3 ? 0 : H; cy1 = cy0 + H; } }
    /// Face coordinates (metres, right and up for somebody looking at that face) -> place in the texture.
    Vector2 At(float a, float b) { return face < 2 ? new Vector2(L / 2 + a, b + (face == 0 ? H : 0)) : face == 2 ? new Vector2(L / 2 - b, 2 * H + W / 2 + a) : face < 5 ? new Vector2(L + W / 2 + a, b + (face == 4 ? H : 0)) : new Vector2(a, b); }
    /// Where a point of the car lies on a face.
    public static void Local(int f, Vector3 p, out float a, out float b) { a = f == 0 ? -p.z : f == 1 ? p.z : f == 4 ? p.x : -p.x; b = f == 2 ? -p.z : p.y; }
    public static int FaceOf(Vector3 n) { return n.y > .56f ? 2 : Mathf.Abs(n.z) > Mathf.Abs(n.x) ? n.z > 0 ? 3 : 4 : n.x > 0 ? 1 : 0; }
    void Pass(Texture t, int mode, Color? c2 = null) { if (!mat) mat = new Material(Kit.Sh("Stamp")); mat.mainTexture = t ? t : Texture2D.whiteTexture; mat.SetFloat("_Mode", mode); mat.SetVector("_Clip", new Vector4(cx0, cy0, cx1, cy1)); mat.SetColor("_C2", c2 ?? Color.white); mat.SetPass(0); }
    void V(float a, float b, float u, float v) { var p = At(a, b); GL.TexCoord2(u, v); GL.Vertex3(p.x, p.y, 0); }
    void Pic(Texture t, float a, float b, float w, float h, float rot, Color c, bool flip = false, int mode = 0, Color? c2 = null) { if (!t) return; Pass(t, mode, c2); GL.Begin(GL.QUADS); GL.Color(c); float s = Mathf.Sin(rot * Mathf.Deg2Rad), k = Mathf.Cos(rot * Mathf.Deg2Rad); for (int i = 0; i < 4; i++) { float x = (i == 1 || i == 2 ? .5f : -.5f) * w, y = (i > 1 ? .5f : -.5f) * h; V(a + x * k - y * s, b + x * s + y * k, (i == 1 || i == 2) != flip ? 1 : 0, i > 1 ? 1 : 0); } GL.End(); }
    void Box(float a0, float b0, float a1, float b1, Color c) { Pass(null, 0); GL.Begin(GL.QUADS); GL.Color(c); V(a0, b0, 0, 0); V(a1, b0, 1, 0); V(a1, b1, 1, 1); V(a0, b1, 0, 1); GL.End(); }
    void Poly(Color c, params float[] q) { Pass(null, 0); GL.Begin(GL.TRIANGLES); GL.Color(c); for (int i = 2; i < q.Length / 2; i++) { V(q[0], q[1], 0, 0); V(q[i * 2 - 2], q[i * 2 - 1], 0, 0); V(q[i * 2], q[i * 2 + 1], 0, 0); } GL.End(); }
    /// Band along a curve: points a,b and the half width at each.
    void Band(Color c, float o, float w, params Vector3[] p) { Pass(null, 0); const int N = 40; GL.Begin(GL.QUADS); GL.Color(c); Vector2 l0 = Vector2.zero, r0 = l0; for (int i = 0; i <= N; i++) { float t = i / (float)N * (p.Length - 1); int k = Mathf.Min((int)t, p.Length - 2); float f = t - k; Func<int, Vector3> Q = j => p[Mathf.Clamp(j, 0, p.Length - 1)]; Func<float, Vector3> S = x => .5f * (2 * Q(k) + (Q(k + 1) - Q(k - 1)) * x + (2 * Q(k - 1) - 5 * Q(k) + 4 * Q(k + 1) - Q(k + 2)) * x * x + (3 * Q(k) - Q(k - 1) - 3 * Q(k + 1) + Q(k + 2)) * x * x * x); var m = S(f); var dr = S(f + .02f) - S(f - .02f); var nn = new Vector2(-dr.y, dr.x).normalized; float hw = Mathf.Max(0, m.z) * w; Vector2 cc = new Vector2(m.x, m.y) + nn * (o * m.z), l = cc + nn * hw, r = cc - nn * hw; if (i > 0) { V(l0.x, l0.y, 0, 0); V(l.x, l.y, 0, 0); V(r.x, r.y, 0, 0); V(r0.x, r0.y, 0, 0); } l0 = l; r0 = r; } GL.End(); }

    // ---------------- letters
    static Font FontOf(string st) { return st == "mao" ? UI.Kalam : st == "fina" ? UI.Cond : st == "fofa" ? UI.Black : UI.Lilita; }
    /// Width of the text when its capitals are h high.
    static float Wide(Font f, string t, float h, out float scale) { const int Z = 150; f.RequestCharactersInTexture(t, Z); float x = 0; CharacterInfo i; foreach (char c in t) if (f.GetCharacterInfo(c, out i, Z)) x += i.advance; float cap = Z * .70f; scale = h / cap; return x * scale; }
    void Txt(Font f, string t, float a, float b, float h, float rot, Color c, float max = 99, Color? edge = null, float ew = .09f, float slant = 0)
    {
        if (string.IsNullOrEmpty(t) || !f) return; const int Z = 150; float k, w = Wide(f, t, h, out k); if (w > max) { h *= max / w; k *= max / w; w = max; } Pass(f.material.mainTexture, 1); GL.Begin(GL.QUADS); float s = Mathf.Sin(rot * Mathf.Deg2Rad), q = Mathf.Cos(rot * Mathf.Deg2Rad); int n = edge.HasValue ? 12 : 0;
        for (int e = 0; e <= n; e++)
        {
            float ox = e < n ? Mathf.Cos(e * Mathf.PI * 2 / n) * ew * h : 0, oy = e < n ? Mathf.Sin(e * Mathf.PI * 2 / n) * ew * h : 0, x = -w / 2; GL.Color(e < n ? edge.Value : c); CharacterInfo i;
            foreach (char ch in t) { if (!f.GetCharacterInfo(ch, out i, Z)) continue; float x0 = x + i.minX * k + ox, x1 = x + i.maxX * k + ox, y0 = i.minY * k - h / 2 + oy, y1 = i.maxY * k - h / 2 + oy; x += i.advance * k; G(a, b, x0 + y0 * slant, y0, s, q, i.uvBottomLeft); G(a, b, x1 + y0 * slant, y0, s, q, i.uvBottomRight); G(a, b, x1 + y1 * slant, y1, s, q, i.uvTopRight); G(a, b, x0 + y1 * slant, y1, s, q, i.uvTopLeft); }
        }
        GL.End();
    }
    void G(float a, float b, float x, float y, float s, float q, Vector2 uv) { V(a + x * q - y * s, b + x * s + y * q, uv.x, uv.y); }
    public static string Icon(string name) { if (glyph == null) { glyph = new Dictionary<string, string>(); foreach (var l in Resources.Load<TextAsset>("Fonts/icons").text.Split('\n')) { int i = l.IndexOf(' '), v; if (i > 0 && int.TryParse(l.Substring(i + 1).Trim(), System.Globalization.NumberStyles.HexNumber, null, out v)) glyph[l.Substring(0, i)] = char.ConvertFromUtf32(v); } } string g; return glyph.TryGetValue(name, out g) ? g : "?"; }
    /// A picture letter, centred on a,b, sz metres big.
    void Sign(string name, float a, float b, float sz, float rot, Color c, Color? edge = null, bool flip = false)
    {
        const int Z = 220; var f = UI.Icons; string g = Icon(name); f.RequestCharactersInTexture(g, Z); CharacterInfo i; if (!f.GetCharacterInfo(g[0], out i, Z)) return; Pass(f.material.mainTexture, 1); GL.Begin(GL.QUADS); float s = Mathf.Sin(rot * Mathf.Deg2Rad), q = Mathf.Cos(rot * Mathf.Deg2Rad), w = (i.maxX - i.minX) / (float)Z * sz / 2, h = (i.maxY - i.minY) / (float)Z * sz / 2; int n = edge.HasValue ? 14 : 0; var u = new[] { i.uvBottomLeft, i.uvBottomRight, i.uvTopRight, i.uvTopLeft }; if (flip) { var t = u[0]; u[0] = u[1]; u[1] = t; t = u[2]; u[2] = u[3]; u[3] = t; }
        for (int e = 0; e <= n; e++) { float ox = e < n ? Mathf.Cos(e * 6.2832f / n) * .055f * sz : 0, oy = e < n ? Mathf.Sin(e * 6.2832f / n) * .055f * sz : 0; GL.Color(e < n ? edge.Value : c); G(a, b, -w + ox, -h + oy, s, q, u[0]); G(a, b, w + ox, -h + oy, s, q, u[1]); G(a, b, w + ox, h + oy, s, q, u[2]); G(a, b, -w + ox, h + oy, s, q, u[3]); } GL.End();
    }
    static Texture2D Mask(string key, int w, int h, Func<float, float, Color> f) { Texture2D t; if (masks.TryGetValue(key, out t) && t) return t; t = Kit.Tex("wrap" + key, w, h, f, false); t.wrapMode = TextureWrapMode.Clamp; return masks[key] = t; }
    static Texture2D Dot { get { return Mask("dot", 128, 128, (u, v) => new Color(1, 1, 1, Mathf.Clamp01((.47f - new Vector2(u - .5f, v - .5f).magnitude) * 60))); } }
    /// Fire licking back from the front edge (u = 0). r = heart of the flame, g = outline, a = flame.
    static Texture2D Fire(int kind)
    {
        int N = kind == 2 ? 11 : kind == 3 ? 6 : 8; float amp = kind == 3 ? .16f : .07f, fat = kind == 2 ? .62f : .86f; var rg = new System.Random(kind * 7 + 3); var v0 = new float[N]; var ln = new float[N]; var ph = new float[N]; for (int i = 0; i < N; i++) { v0[i] = (i + .5f) / N + (float)(rg.NextDouble() - .5) * .03f; ln[i] = (i % 2 == 0 ? .92f : .60f) - (float)rg.NextDouble() * .22f; ph[i] = (float)rg.NextDouble() * 6.28f; }
        return Mask("fire" + kind, 1024, 384, (u, v) =>
        {
            float best = -1, heart = 0; for (int i = 0; i < N; i++) { float t = u / ln[i]; if (t > 1) continue; float c = v0[i] + amp * Mathf.Sin(u * 5.2f + ph[i]) * Mathf.Min(1, u * 3) , w = .5f / N * (1.55f * fat) * Mathf.Pow(1 - t, kind == 3 ? 1.15f : .72f) * (1 + (kind == 3 ? .5f * Mathf.Sin(t * 9 + i) : .16f * Mathf.Sin(t * 11 + ph[i]))) + Mathf.Max(0, .11f - u) * .9f; float e = w - Mathf.Abs(v - c); if (e > best) { best = e; heart = Mathf.Clamp01(e / Mathf.Max(.002f, w) * 1.5f - .15f) * Mathf.Clamp01(1.25f - t * 1.5f); } }
            float edge = Mathf.Clamp01(Mathf.Min(v, 1 - v) * 30); return new Color(heart, 1 - Mathf.Clamp01((best - .010f) * 260), 0, Mathf.Clamp01(best * 320) * edge);
        });
    }

    // ---------------- the whole livery
    public void Draw(Style st)
    {
        s = st; if (Needed(s)) { if (!rt) { float k = 420; rt = Make(Mathf.RoundToInt((L + W) * k), Mathf.RoundToInt((2 * H + W) * k)); } Open(rt, L + W, 2 * H + W); try { Art(); Stripes(); Flames(); Chequer(); Number(); Name(); for (int i = 0; i < s.stamps.Count; i++) Put(s.stamps[i], i == Select); } finally { Shut(rt); } }
        if (s["banner"] != "") { if (!banner) banner = Make(1024, 160); Open(banner, 1, .15625f); face = 9; var c = s.C("c.ban", "ff6fa8"); Box(0, .012f, 1, .15625f, c); Box(0, .006f, 1, .014f, s.C("c.bant", "ffffff")); Txt(UI.Lilita, s["banner"], .5f, .086f, .074f, 0, s.C("c.bant", "ffffff"), .88f, Color.Lerp(c, Ink, .55f), .06f); Shut(banner); }
        if (s["placa"] != "") { if (!plate) plate = Make(512, 168); Open(plate, .40f, .13125f); face = 9; Box(0, 0, .4f, .132f, Kit.Hex("c9ccd0")); Box(.004f, .004f, .396f, .127f, Kit.Hex("f2f3f4")); Box(.004f, .099f, .396f, .127f, Kit.Hex("1b3fa0")); Txt(UI.Cond, "VILA KAWAII", .2f, .113f, .014f, 0, Color.white); Txt(UI.Cond, s["placa"].ToUpper(), .2f, .051f, .066f, 0, Kit.Hex("16171a"), .36f); Shut(plate); }
    }
    float Pf(int i) { return i < d.prof.Length ? d.prof[i] : (i == 5 ? .2f : i == 6 ? .1f : i == 7 ? -.2f : -.3f) * d.len; }
    float Belt { get { return Mathf.Min(d.prof[2], d.hgt * .72f); } } float Low { get { return d.Moto ? .45f : .24f + (d.wr - .29f); } } float DoorZ { get { return (ray.doorMin.z + ray.doorMax.z) / 2; } } float Dir { get { return face == 1 ? 1 : -1; } }
    void Sides(Action<float> f) { Face(0); f(-1); Face(1); f(1); }
    void Stripes()
    {
        string k = s["fx"]; if (k == "") return; Color c = s.C("c.f1", "f6f4ee"), e = s.C("c.f2", "ff6fa8"), g = s.C("c.f3", "38b0e0"); float w = s.F("fxw", 1), E = L / 2, y = Belt, z0 = Pf(5);
        Action<float, float, Color> Along = (a, hw, col) => { Face(2); Box(a - hw, -E, a + hw, E, col); Face(3); Box(a - hw, 0, a + hw, H, col); Face(4); Box(-a - hw, 0, -a + hw, H, col); };
        switch (k)
        {
            case "dupla": Along(-.17f, .10f * w, c); Along(.17f, .10f * w, c); if (s.Has("c.f2")) foreach (int q in new[] { -1, 1 }) { Along(q * (.17f + .10f * w + .03f), .010f, e); Along(q * (.17f - .10f * w - .03f), .010f, e); } break;
            case "central": Along(0, .24f * w, c); foreach (int q in new[] { -1, 1 }) Along(q * (.24f * w + .045f), .018f, e); break;
            case "lado": Along(.30f, .13f * w, c); Along(.30f - .13f * w - .055f, .022f, e); break;
            case "trio": { var cs = new[] { c, e, g }; for (int i = 0; i < 3; i++) { Along(-.42f + i * .085f * w, .036f * w, cs[i]); int j = i; Sides(q => Band(cs[j], (j - 1) * .092f, .040f, new Vector3(q * E, y - .34f, w), new Vector3(q * E * .4f, y - .30f, w), new Vector3(-q * E * .3f, y - .18f, w), new Vector3(-q * E, y + .08f, w))); } break; }
            case "gti": foreach (int f in new[] { 0, 1, 3, 4 }) { Face(f); float b = y - .20f; Box(-E, b, E, b + .022f * w, c); if (s.Has("c.f2")) Box(-E, b - .030f, E, b - .014f, e); } break;
            case "baixa": Sides(q => { float b = Low + .14f; Box(-E, b, E, b + .15f * w, c); Box(-E, b + .15f * w + .02f, E, b + .15f * w + .035f, e); }); break;
            case "ss": Face(2); foreach (int q in new[] { -1, 1 }) { float ed = d.wid / 2 - .16f; Box(q > 0 ? .07f : -ed, -E, q > 0 ? ed : -.07f, -z0 + .02f, c); } Face(2); Box(-d.wid / 2 + .2f, Pf(8) < -E + .5f ? E : -Pf(8) + .1f, d.wid / 2 - .2f, E, c); Sides(q => { Box(-E, y - .13f, E, y - .13f + .055f * w, c); Box(-E, y - .165f, E, y - .15f, c); }); break;
            case "hockey": Sides(q => { Band(c, 0, .5f, new Vector3(q * E, y - .15f, .02f * w), new Vector3(q * E * .3f, y - .13f, .06f * w), new Vector3(-q * E * .42f, y - .12f, .10f * w), new Vector3(-q * E * .52f, y - .10f, .11f * w)); Poly(c, -q * E * .50f, y - .155f * w, -q * E * .50f, y - .045f * w, -q * E * .66f, y + .20f, -q * E * .80f, y + .20f, -q * E * .66f, y - .155f * w); Band(e, 0, .5f, new Vector3(q * E, y - .19f, .012f), new Vector3(0, y - .20f, .016f), new Vector3(-q * E * .7f, y - .21f, .016f)); }); break;
            case "anos70": { var cs = new[] { c, e, g }; for (int i = 0; i < 3; i++) { int j = i; Sides(q => Band(cs[j], (j - 1) * .095f, .046f, new Vector3(q * E, Low + .12f, .8f * w), new Vector3(q * E * .45f, Low + .16f, w), new Vector3(-q * E * .05f, y - .36f, 1.15f * w), new Vector3(-q * E * .5f, y - .06f, 1.25f * w), new Vector3(-q * E, y + .25f, 1.3f * w))); } break; }
            case "raio": Sides(q => { float b = y - .30f, t = .13f * w; foreach (var o in new[] { 1.28f, 1f }) { var col = o > 1 ? e : c; float x = t * o, m = (o - 1) * .4f; Poly(col, q * (E * .72f + m), b, q * E * .10f, b + x * 1.35f, q * (E * .16f), b + x * .1f); Poly(col, q * (E * .26f), b + x * .62f, -q * E * .22f, b + x * 1.6f, -q * E * .16f, b - x * .2f, q * E * .16f, b - x * .75f); Poly(col, -q * (E * .10f), b + x * .75f, -q * (E * .80f + m), b - x * .1f, -q * E * .16f, b - x * 1.15f); } }); break;
            case "golfo": Along(0, .26f * w, c); foreach (int q in new[] { -1, 1 }) Along(q * (.26f * w + .02f), .02f, e); Sides(q => { foreach (var o in new[] { 1.22f, 1f }) Band(o > 1 ? e : c, 0, o, new Vector3(q * E * .55f, y + .3f, .16f * w), new Vector3(q * E * .50f, y - .10f, .15f * w), new Vector3(q * E * .28f, y - .30f, .14f * w), new Vector3(0, y - .34f, .13f * w), new Vector3(-q * E, y - .34f, .13f * w)); }); break;
            case "pontos": Sides(q => { const int N = 26; for (int i = 0; i < N; i++) for (int j = 0; j < 14; j++) { float z = -E + .06f + i * .105f + (j % 2) * .052f, b = Low + j * .092f, r = (1 - i / (float)N) * .058f * w; if (r > .006f) Pic(Dot, q * z, b, r * 2, r * 2, 0, (i + j) % 5 == 0 ? e : c); } }); break;
            case "fita": Along(0, .11f * w, c); Face(2); float cz = -(Pf(5) + Pf(8)) / 2; Box(-W / 2, cz - .11f * w, W / 2, cz + .11f * w, c); foreach (int q in new[] { -1, 1 }) Along(q * .11f * w, .012f, e); Face(2); Box(-W / 2, cz - .11f * w - .012f, W / 2, cz - .11f * w + .012f, e); Box(-W / 2, cz + .11f * w - .012f, W / 2, cz + .11f * w + .012f, e); Sides(q => { Box(-q * cz - .11f * w, 0, -q * cz + .11f * w, H, c); Box(-q * cz - .11f * w - .012f, 0, -q * cz - .11f * w + .012f, H, e); Box(-q * cz + .11f * w - .012f, 0, -q * cz + .11f * w + .012f, H, e); }); Face(2); foreach (int q in new[] { -1, 1 }) Sign("favorite", q * .24f, cz, .52f, q * 90, c, e); Pic(Dot, 0, cz, .20f, .20f, 0, e); Pic(Dot, 0, cz, .15f, .15f, 0, c); break;
        }
    }
    void Flames()
    {
        string k = s["chama"]; if (k == "") return; int n = int.Parse(k); var t = Fire(n == 4 ? 1 : n); Color a = s.C("c.ch1", "ff5a1e"), b = s.C("c.ch2", "ffd84d"); float len = d.len * (d.Moto ? .55f : .60f), h = Belt + .02f - Low; if (n != 4) Sides(q => Pic(t, q * (d.len / 2 + .02f - len / 2), Low + h / 2, len, h, 0, a, q > 0, 2, b));
        if (!d.Moto) { Face(2); float hl = Mathf.Max(.9f, d.len / 2 - Pf(5)) * (n == 4 ? 1.35f : 1.05f); Pic(t, 0, -(d.len / 2 - hl / 2), hl, d.wid * .96f, 90, a, false, 2, b); }
    }
    void Chequer()
    {
        string k = s["xad"]; if (k == "") return; Color c = s.C("c.xad", "17171a"), w = Kit.Hex("f6f4ee"); float E = L / 2;
        if (k == "barra") Sides(q => { float b = Low + .10f, z = .085f; for (int j = 0; j < 3; j++) for (int i = 0; i * z < L; i++) Box(-E + i * z, b + j * z, -E + (i + 1) * z, b + (j + 1) * z, (i + j) % 2 == 0 ? c : w); });
        else if (k == "fim") Sides(q => { const float z = .125f; for (int i = 0; i < 18; i++) for (int j = 0; j < 14; j++) { float f = Town.Hash(i * 1.7f + 3, j * 2.3f + 1) + i * .058f; if ((i + j) % 2 != 0 || f > 1.05f) continue; float a = -q * (E - .02f - i * z), r = z / 2 * Mathf.Clamp01(1.25f - i * .055f); Box(a - r, Low + (j + .5f) * z - r, a + r, Low + (j + .5f) * z + r, c); } });
        else { Face(2); float z0 = k == "teto" ? -Pf(6) - .1f : -d.len / 2, z1 = k == "teto" ? -Pf(7) + .1f : -Pf(5) + .05f, hw = d.wid / 2 - (k == "teto" ? .18f : .1f); int n = 8; float z = hw * 2 / n; for (int j = 0; z0 + j * z < z1; j++) for (int i = k == "capo" ? 4 : 0; i < n; i++) Box(-hw + i * z, z0 + j * z, -hw + (i + 1) * z, Mathf.Min(z1, z0 + (j + 1) * z), (i + j) % 2 == 0 ? c : w); }
    }
    void Number()
    {
        string n = s["num"]; if (n == "") return; string st = s["numst"]; Color c = s.C("c.num", "17171a"), b = s.C("c.numb", "f6f4ee"); float r = d.Moto ? .15f : Mathf.Min(.25f, (Belt - Low) * .40f), y = d.Moto ? d.hgt * .60f : (Belt + Low) / 2 + .05f, z = d.Moto ? -.1f : DoorZ;
        Action<float, float, float> One = (a, h, k) => { if (st == "") { Pic(Dot, a, h, r * 2.14f * k, r * 2.14f * k, 0, c); Pic(Dot, a, h, r * 2 * k, r * 2 * k, 0, b); } else if (st == "quadro") { Box(a - r * 1.12f * k, h - r * .95f * k, a + r * 1.12f * k, h + r * .95f * k, c); Box(a - r * 1.05f * k, h - r * .88f * k, a + r * 1.05f * k, h + r * .88f * k, b); } Txt(UI.Lilita, n, a, h, r * (st == "seco" || st == "neon" ? 1.5f : 1.12f) * k, 0, c, r * 1.7f * k, st == "neon" ? b : (Color?)null, .12f); };
        Sides(q => One(q * z, y, 1)); if (!d.Moto && s["itacapo"] == "") { Face(2); One(.0f, -(d.len / 2 + Pf(5)) / 2 + (d.kind == Kind.Van ? 9 : 0), 1); }
    }
    void Name()
    {
        string n = s["nome"]; if (n == "") return; var f = FontOf(s["nomest"]); Color c = s.C("c.nome", "d8347c"), b = s.C("c.nomeb", "fff4e0"); bool van = d.kind == Kind.Van, box = van && d.id == "furgao" || d.id == "fiorino"; float k = s.F("nomes", 1), h = (d.Moto ? .10f : van ? .26f : .19f) * k, y = d.Moto ? d.hgt * .60f : box ? Belt - .14f - h * .3f : Belt - .30f, z = van || box ? -.35f : -.02f, m = (d.Moto ? .7f : van ? d.len * .60f : d.len * .56f) * Mathf.Max(1, k * .9f);
        Sides(q => { Txt(f, n, q * z, y, h, 0, c, m, b, .075f); if (s["nome2"] != "") Txt(UI.Cond, s["nome2"], q * z, y - h * .98f, h * .40f, 0, Color.Lerp(c, Ink, .25f), m, b, .09f); });
    }
    /// Big art of a girl on the side: a slanted field of colour, dots, hearts, her name and herself.
    void Art()
    {
        string lay = s["itlay"], id = s["adesivo"]; if (lay == "" || id == "" || id == "-") return; Color c = s.C("c.ita", "ffb3d4"), dk = Color.Lerp(c, Ink, .35f), lt = Color.Lerp(c, Color.white, .55f); float E = L / 2, x = lay == "lado" ? E * .62f : -E * .02f, y0 = 0, y1 = Belt + .5f; var t = Girl.Cutout(id); string nm; if (!Girl.Names.TryGetValue(id, out nm)) nm = id;
        Sides(q =>
        {
            Poly(dk, q * (x + .16f), y0, q * (x - .34f), y1, -q * E, y1, -q * E, y0); Poly(c, q * (x + .06f), y0, q * (x - .44f), y1, -q * E, y1, -q * E, y0); Poly(lt, q * (x - .16f), y0, q * (x - .66f), y1, q * (x - .86f), y1, q * (x - .36f), y0);
            for (int i = 0; i < 16; i++) for (int j = 0; j < 12; j++) { float z = -E + .08f + i * .11f + (j % 2) * .055f, r = .036f * (1 - i / 16f); Pic(Dot, q * z, Low + j * .08f, r * 2, r * 2, 0, new Color(1, 1, 1, .5f)); }
            for (int i = 0; i < 7; i++) { float z = Mathf.Lerp(-E + .15f, x - .3f, Town.Hash(i * 3.1f, 2.2f)); Sign(i % 3 == 0 ? "star" : "favorite", q * z, Low + .1f + (Belt - Low) * Town.Hash(i * 5.3f, 7.1f), .10f + .10f * Town.Hash(i, 4), 20 * (i % 2 * 2 - 1), i % 3 == 0 ? Kit.Hex("fff0a0") : Color.white); }
            float gz = lay == "lado" ? DoorZ - .05f : -E * .48f, hh = (Belt - Low + .04f) * 1.12f; Txt(UI.Lilita, nm.ToUpper(), q * (lay == "lado" ? -E * .52f : -E * .10f), Low + .21f, .22f, 0, Color.white, d.len * .38f, dk, .13f, .18f); if (t) Pic(t, q * gz, Belt + .03f - hh / 2, hh, hh, 0, Color.white, q > 0);
        });
    }
    // ---------------- free stickers
    public static readonly string[] Signs = { "favorite", "star", "auto_awesome", "pets", "cruelty_free", "bolt", "local_fire_department", "whatshot", "local_florist", "filter_vintage", "ac_unit", "wb_sunny", "nightlight_round", "cloud", "music_note", "headphones", "rocket_launch", "sports_esports", "local_cafe", "ramen_dining", "icecream", "cake", "local_pizza", "lunch_dining", "anchor", "surfing", "beach_access", "skateboarding", "sports_soccer", "emoji_events", "diamond", "military_tech", "build", "settings", "speed", "flag", "sports_score", "warning", "dangerous", "sick", "sentiment_very_satisfied", "face_retouching_natural", "smart_toy", "vpn_key", "eco", "bubble_chart", "looks", "emoji_nature", "bug_report", "egg_alt", "savings", "thumb_up", "sentiment_satisfied", "mood", "mood_bad", "psychology", "theater_comedy", "sports_martial_arts", "sports_motorsports", "car_repair", "castle", "temple_buddhist", "rice_bowl", "set_meal", "emoji_food_beverage", "local_bar", "spa", "yard", "park", "agriculture", "sailing", "waves", "water_drop", "thunderstorm", "flight", "train", "satellite", "public", "radio", "mic", "piano", "nightlife", "celebration", "casino", "toys", "extension", "palette", "brush", "photo_camera", "visibility", "shield", "verified", "hive", "pest_control", "change_history", "hexagon", "circle", "square", "double_arrow" };
    void Rot(Stamp p, float x, float y, float hw, float hh, Color c) { float s = Mathf.Sin(p.rot * Mathf.Deg2Rad), k = Mathf.Cos(p.rot * Mathf.Deg2Rad); Pic(Texture2D.whiteTexture, p.x + x * k - y * s, p.y + x * s + y * k, hw * 2, hh * 2, p.rot, c); }
}
