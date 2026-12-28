using System.Collections.Generic;
using UnityEngine;

/// A picture cut out of the pixel-art atlas.
public class Spr { public int x, y, w, h; }

/// Small software screen for the arcade games: a Color32 buffer with sprites, text and shapes. (0,0) = top left. Uploaded to a texture with Flush().
public class Px
{
    public readonly int W, H; public readonly Texture2D tex; readonly Color32[] b;
    static Color32[] A; static int AW, AH; static readonly Dictionary<string, Spr> spr = new Dictionary<string, Spr>(); static readonly Dictionary<char, Spr>[] font = new Dictionary<char, Spr>[3];
    public Px(int w, int h) { W = w; H = h; b = new Color32[w * h]; tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "crt" }; Load(); Clear(new Color32(0, 0, 0, 255)); Flush(); }
    public static void Load()
    {
        if (A != null) return; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(Resources.Load<TextAsset>("arc/atlas").bytes); AW = t.width; AH = t.height; var s = t.GetPixels32(); A = new Color32[s.Length]; for (int y = 0; y < AH; y++) System.Array.Copy(s, (AH - 1 - y) * AW, A, y * AW, AW); Object.Destroy(t); for (int i = 0; i < 3; i++) font[i] = new Dictionary<char, Spr>();
        foreach (var l in Resources.Load<TextAsset>("arc/index").text.Split('\n')) { var q = l.Trim().Split(' '); if (q.Length < 5) continue; var p = new Spr { x = int.Parse(q[1]), y = int.Parse(q[2]), w = int.Parse(q[3]), h = int.Parse(q[4]) }; spr[q[0]] = p; int n; if (q[0][0] >= 'a' && q[0][0] <= 'c' && int.TryParse(q[0].Substring(1), out n)) font[q[0][0] - 'a'][(char)n] = p; }
    }
    public static Spr S(string n) { Load(); Spr s; if (spr.TryGetValue(n, out s)) return s; Debug.LogError("no sprite " + n); return spr["coin"]; }
    public static bool Has(string n) { Load(); return spr.ContainsKey(n); }
    public static Color32 C(string hex) { return (Color32)Kit.Hex(hex); }
    public void Flush() { tex.SetPixels32(b); tex.Apply(false); }
    public void Clear(Color32 c) { for (int i = 0; i < b.Length; i++) b[i] = c; }
    int I(int x, int y) { return (H - 1 - y) * W + x; }
    static Color32 Mix(Color32 a, Color32 c, int k) { return new Color32((byte)(a.r + (c.r - a.r) * k / 255), (byte)(a.g + (c.g - a.g) * k / 255), (byte)(a.b + (c.b - a.b) * k / 255), 255); }
    public void Rect(int x, int y, int w, int h, Color32 c)
    {
        int x1 = Mathf.Min(W, x + w), y1 = Mathf.Min(H, y + h); x = Mathf.Max(0, x); y = Mathf.Max(0, y); if (x1 <= x) return; for (; y < y1; y++) { int o = I(x, y); if (c.a == 255) for (int i = x; i < x1; i++) b[o++] = c; else for (int i = x; i < x1; i++, o++) b[o] = Mix(b[o], c, c.a); }
    }
    public void Frame(int x, int y, int w, int h, Color32 c) { Rect(x, y, w, 1, c); Rect(x, y + h - 1, w, 1, c); Rect(x, y, 1, h, c); Rect(x + w - 1, y, 1, h, c); }
    public void Dot(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) b[I(x, y)] = c.a == 255 ? c : Mix(b[I(x, y)], c, c.a); }
    public void Line(float x0, float y0, float x1, float y1, Color32 c, int w = 1) { int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1; for (int i = 0; i <= n; i++) { float t = (float)i / n; Rect(Mathf.RoundToInt(x0 + (x1 - x0) * t - (w - 1) * .5f), Mathf.RoundToInt(y0 + (y1 - y0) * t - (w - 1) * .5f), w, w, c); } }
    public void Disc(float cx, float cy, float r, Color32 c) { for (int y = Mathf.FloorToInt(cy - r); y <= cy + r; y++) { float d = r * r - (y - cy) * (y - cy); if (d < 0) continue; int s = Mathf.RoundToInt(Mathf.Sqrt(d)); Rect(Mathf.RoundToInt(cx) - s, y, s * 2 + 1, 1, c); } }
    public void Ring(float cx, float cy, float r, float w, Color32 c) { for (int y = Mathf.FloorToInt(cy - r); y <= cy + r; y++) { float dy = y - cy, d = r * r - dy * dy; if (d < 0) continue; int s = Mathf.RoundToInt(Mathf.Sqrt(d)), q = (r - w) * (r - w) > dy * dy ? Mathf.RoundToInt(Mathf.Sqrt((r - w) * (r - w) - dy * dy)) : 0; int x = Mathf.RoundToInt(cx); if (q == 0) Rect(x - s, y, s * 2 + 1, 1, c); else { Rect(x - s, y, s - q, 1, c); Rect(x + q + 1, y, s - q, 1, c); } } }
    /// Vertical colour ramp.
    public void Grad(int y0, int y1, Color32 a, Color32 c) { for (int y = Mathf.Max(0, y0); y < Mathf.Min(H, y1); y++) Rect(0, y, W, 1, Mix(a, c, (y - y0) * 255 / Mathf.Max(1, y1 - y0))); }
    public void Draw(Spr s, float fx, float fy, bool flip = false, Color32? tint = null)
    {
        int x = Mathf.RoundToInt(fx), y = Mathf.RoundToInt(fy); int x0 = Mathf.Max(0, -x), x1 = Mathf.Min(s.w, W - x), y0 = Mathf.Max(0, -y), y1 = Mathf.Min(s.h, H - y); bool tt = tint.HasValue; var tc = tint ?? default(Color32);
        for (int j = y0; j < y1; j++) { int o = I(x + x0, y + j), a = (s.y + j) * AW + s.x; for (int i = x0; i < x1; i++, o++) { var c = A[a + (flip ? s.w - 1 - i : i)]; if (c.a > 127) b[o] = tt ? new Color32(tc.r, tc.g, tc.b, 255) : c; } }
    }
    public void Draw(string s, float x, float y, bool flip = false) { Draw(S(s), x, y, flip); }
    public void Mid(Spr s, float cx, float cy, bool flip = false, Color32? tint = null) { Draw(s, cx - s.w / 2f, cy - s.h / 2f, flip, tint); }
    /// Scaled, clipped so nothing is drawn at or below clipY (used for hills in the racer). fog 0..255 toward fogC.
    public void Scaled(Spr s, float fx, float fy, float fw, float fh, int clipY = 9999, bool flip = false)
    {
        int x = Mathf.RoundToInt(fx), y = Mathf.RoundToInt(fy), w = Mathf.RoundToInt(fw), h = Mathf.RoundToInt(fh); if (w < 1 || h < 1) return; int x0 = Mathf.Max(0, x), x1 = Mathf.Min(W, x + w), y0 = Mathf.Max(0, y), y1 = Mathf.Min(Mathf.Min(H, clipY), y + h); int sx = (s.w << 12) / w, sy = (s.h << 12) / h;
        for (int j = y0; j < y1; j++) { int a = (s.y + ((j - y) * sy >> 12)) * AW + s.x, o = I(x0, j), u = (x0 - x) * sx; for (int i = x0; i < x1; i++, o++, u += sx) { int q = u >> 12; var c = A[a + (flip ? s.w - 1 - q : q)]; if (c.a > 127) b[o] = c; } }
    }
    public void Rot(Spr s, float cx, float cy, float ang, float scale = 1, Color32? tint = null)
    {
        float r = Mathf.Sqrt(s.w * s.w + s.h * s.h) * .5f * scale; int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(W - 1, (int)(cx + r) + 1), y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(H - 1, (int)(cy + r) + 1); float ca = Mathf.Cos(ang) / scale, sa = Mathf.Sin(ang) / scale;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float dx = x - cx, dy = y - cy; int u = Mathf.FloorToInt(dx * ca + dy * sa + s.w * .5f), v = Mathf.FloorToInt(-dx * sa + dy * ca + s.h * .5f); if (u < 0 || v < 0 || u >= s.w || v >= s.h) continue; var c = A[(s.y + v) * AW + s.x + u]; if (c.a > 127) b[I(x, y)] = tint ?? c; }
    }
    /// Horizontally wrapping background strip.
    public void Strip(Spr s, float scroll, int y, int y1 = 9999) { int o = Mathf.FloorToInt(Mathf.Repeat(scroll, s.w)); for (int j = Mathf.Max(0, -y); j < s.h && y + j < Mathf.Min(H, y1); j++) { int a = (s.y + j) * AW + s.x, d = I(0, y + j), u = o; for (int i = 0; i < W; i++, d++) { var c = A[a + u]; if (c.a > 127) b[d] = c; if (++u == s.w) u = 0; } } }
    // ---- text. font 0 small, 1 big, 2 huge
    static readonly Spr none = new Spr(); static Spr G(int f, char c) { Spr s; return font[f].TryGetValue(c, out s) ? s : none; }
    public static int TextW(string t, int f = 0) { t = Lang.T(t); int w = 0; foreach (char c in t) w += G(f, c).w; return w; }
    /// align 0 left, 1 centre, 2 right
    public void Text(string t, float x, float y, Color32 c, int f = 0, int align = 0, bool shadow = true)
    {
        t = Lang.T(t); float x0 = align == 0 ? x : align == 1 ? x - TextW(t, f) / 2 : x - TextW(t, f); var k = new Color32(24, 12, 34, 255); if (shadow) { float q = x0; int d = f == 0 ? 1 : 2; foreach (char ch in t) { var g = G(f, ch); if (g.w > 0) { Draw(g, q + d, y + d, false, k); if (f > 0) { Draw(g, q - 1, y, false, k); Draw(g, q + 1, y, false, k); Draw(g, q, y - 1, false, k); } } q += g.w; } }
        foreach (char ch in t) { var g = G(f, ch); if (g.w > 0) Draw(g, x0, y, false, c); x0 += g.w; }
    }
}
