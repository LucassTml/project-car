using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The sticker shop: shapes, flags and brands that are drawn here, and small pictures of every sticker for the lists. The placing is done in World/BoothStick.cs.
public partial class Wrap
{
    public class Shelf_ { public string name, icon; public Stamp[] all; }
    static Stamp S(string kind, float size, string c1 = "f6f4ee", string c2 = "17171a", bool edge = true, string text = "") { return new Stamp { kind = kind, size = size, c1 = c1, c2 = c2, edge = edge, text = text }; }
    static Shelf_[] shelves; public static Shelf_[] Shelves
    {
        get
        {
            if (shelves != null) return shelves; string[] shp = { "faixa|.55|ff6fa8|f6f4ee", "dupla|.55|f6f4ee|17171a", "tripla|.55|2c5fb0|c9302c", "xadrez|.40|17171a|f6f4ee", "fogo1|.55|ff5a1e|ffd84d", "fogo2|.55|38b0e0|f6f4ee", "fogo3|.55|17171a|c9302c", "raio|.45|ffd84d|17171a", "setas|.45|f07818|f6f4ee", "velocidade|.60|f6f4ee|ff6fa8", "pontos|.60|ff6fa8|ff6fa8", "respingo|.45|8a5ad0|ff6fa8", "garra|.40|17171a|c9302c", "sol|.50|c9302c|f6f4ee", "ondas|.50|2c5fb0|f6f4ee", "sakura|.30|ffb3d4|e0559a", "petalas|.55|ff9cc4|e0559a", "olhos|.40|38b0c8|f6f4ee", "gatinho|.32|f6f4ee|ff6fa8", "nuvem|.35|f6f4ee|38b0e0", "balao|.35|f6f4ee|17171a", "estrelas|.55|ffd84d|ff6fa8" };
            string[] brand = { "akemi", "turbo", "ipe", "capivara", "onca", "tatu", "vagalume", "preguica", "caramelo", "boto", "coruja", "arara", "kombi", "tanaka" };
            return shelves = new[] {
                new Shelf_ { name = "Figuras", icon = "favorite", all = Signs.Select(q => S("i:" + q, .30f, "ff6fa8", "ffffff")).ToArray() },
                new Shelf_ { name = "Formas", icon = "bolt", all = shp.Select(q => { var z = q.Split('|'); return S("s:" + z[0], float.Parse(z[1], System.Globalization.CultureInfo.InvariantCulture), z[2], z[3]); }).ToArray() },
                new Shelf_ { name = "Bandeiras", icon = "flag", all = new[] { "br", "jp", "it", "fr", "de", "pt", "ar", "uy", "se", "ch", "quad", "arco" }.Select(q => S("f:" + q, .22f, "ffffff", "f6f4ee", false)).ToArray() },
                new Shelf_ { name = "Marcas", icon = "verified", all = brand.Select(q => { var b = Brand(q); return S("b:" + q, .20f, b[2], b[3]); }).ToArray() } };
        }
    }
    /// Sponsors that only exist in this town: name, line below, plate, letters, picture letter.
    static string[] Brand(string id)
    {
        switch (id)
        {
            case "akemi": return new[] { "AKEMI", "autopeças", "7a2f5a", "f6f4ee", "build" }; case "turbo": return new[] { "TURBO & CIA", "pressão por atacado", "c02f63", "ffe27a", "speed" }; case "ipe": return new[] { "POSTO IPÊ", "completa aí", "2f8f5a", "ffd84d", "local_florist" }; case "capivara": return new[] { "CAPIVARA", "óleo calmo", "8a5a33", "f6f4ee", "oil_barrel" };
            case "onca": return new[] { "ONÇA", "pneus que mordem", "f2b62a", "17171a", "pets" }; case "tatu": return new[] { "MOLAS TATU", "desce, mas volta", "4a5560", "f6f4ee", "shield" }; case "vagalume": return new[] { "VAGA-LUME", "velas e bobinas", "17171a", "e6ff5a", "bolt" }; case "preguica": return new[] { "PREGUIÇA", "freios sem pressa", "2f7d4f", "f6f4ee", "eco" };
            case "caramelo": return new[] { "CARAMELO", "aprovado pelo cachorro", "e08a2c", "fff4e0", "pets" }; case "boto": return new[] { "GUARANÁ BOTO", "rosa por natureza", "ff6fa8", "f6f4ee", "waves" }; case "coruja": return new[] { "CAFÉ CORUJA", "acorda, motor", "4a2e20", "f3d9b0", "local_cafe" }; case "arara": return new[] { "TINTAS ARARA", "cor que grita", "2c5fb0", "ffd84d", "palette" };
            case "kombi": return new[] { "KOMBI FM", "98,7 e subindo", "38b0c8", "f6f4ee", "radio" }; default: return new[] { "TANAKA", "desde 1974", "c9302c", "f6f4ee", "settings" };
        }
    }
    /// Name for the list of what is on the car.
    public static string NameOf(Stamp p) { string k = p.kind.Substring(2); switch (p.kind[0]) { case 't': return "\"" + p.text + "\""; case 'b': return Brand(k)[0]; case 'f': return "Bandeira"; case 's': return "Forma"; case 'g': case 'p': case 'a': string n; return Girl.Names.TryGetValue(k.Split('+')[0], out n) ? n : k; } return "Figura"; }
    /// Width and height in metres.
    public static Vector2 Dim(Stamp p)
    {
        float s = p.size; string k = p.kind.Substring(2); switch (p.kind[0])
        {
            case 't': { float q; return new Vector2(Wide(FontOf(k), p.text, s * .5f, out q) + .02f, s * .70f); } case 'g': return Vector2.one * s * 1.25f; case 'p': return Vector2.one * s * 1.2f; case 'a': return Vector2.one * s * 1.7f; case 'f': return new Vector2(k == "ch" ? 1 : 1.42f, 1) * s; case 'b': return new Vector2(2.5f, 1) * s; case 's': { float a = Asp(k); return a > 2 ? new Vector2(s * 2.6f, s * 2.6f / a) : new Vector2(s * Mathf.Sqrt(a), s / Mathf.Sqrt(a)) * 1.2f; }
        } return Vector2.one * s * 1.06f;
    }
    static float Asp(string k) { switch (k) { case "faixa": case "dupla": case "tripla": return 7; case "xadrez": return 5; case "fogo1": case "fogo2": case "fogo3": return 2.67f; case "setas": return 3; case "velocidade": case "pontos": case "petalas": case "estrelas": return 2.4f; case "raio": return 1.9f; case "olhos": return 2.3f; case "nuvem": return 1.6f; case "ondas": return 2; case "sol": return 1.8f; case "garra": return 1.3f; case "balao": return 1.35f; } return 1; }

    // ---------------- drawing one
    void Ink_(Stamp p, float a, float b, float rot, bool flip)
    {
        string k = p.kind.Substring(2); Color c = Kit.Hex(p.c1), e = Kit.Hex(p.c2); c.a = p.alpha; e.a = p.alpha >= .99f ? 1 : 1 - Mathf.Pow(1 - p.alpha, .2f); Color? ed = p.edge ? e : (Color?)null; var d = Dim(p); var w = new Color(1, 1, 1, p.alpha);
        switch (p.kind[0])
        {
            case 'i': Sign(k, a, b, p.size, rot, c, ed, flip); break; case 't': Txt(FontOf(k), p.text, a, b, p.size * .5f, rot, c, 9, ed, .1f); break;
            case 'g': { var q = k.Split('+'); Pic(Girl.Chibi(q[0], q.Length > 1 ? q[1] : "happy"), a, b, d.x, d.y, rot, w, flip); break; } case 'p': Pic(Girl.Poster(k, 2), a, b, d.x, d.y, rot, w, flip); break; case 'a': Pic(Girl.Cutout(k), a, b, d.x, d.y, rot, w, flip); break;
            case 's': Pic(Shape(k), a, b, d.x, d.y, rot, c, flip, 2, e); break;
            case 'f': if (p.edge) Pic(Plate(1.42f), a, b, d.x * 1.07f, d.y * 1.10f, rot, e); Pic(Flag(k), a, b, d.x, d.y, rot, w); break;
            case 'b':
                {
                    var q = Brand(k); if (p.edge) Pic(Plate(2.5f), a, b, d.x, d.y, rot, e); Pic(Plate(2.5f), a, b, d.x * (p.edge ? .955f : 1), d.y * (p.edge ? .89f : 1), rot, c); float sn = Mathf.Sin(rot * Mathf.Deg2Rad), cs = Mathf.Cos(rot * Mathf.Deg2Rad); Func<float, float, Vector2> R = (x, y) => new Vector2(a + (x * cs - y * sn) * d.x, b + (x * sn + y * cs) * d.x); var tc = Kit.Hex(p.c2); tc.a = p.alpha;
                    var o = R(-.375f, .005f); Sign(q[4], o.x, o.y, d.y * .62f, rot, tc); o = R(.115f, .035f); Txt(UI.Lilita, q[0], o.x, o.y, d.y * .36f, rot, tc, d.x * .68f); o = R(.115f, -.105f); Txt(UI.Cond, q[1].ToUpper(), o.x, o.y, d.y * .125f, rot, tc, d.x * .68f); break;
                }
        }
    }
    void One(Stamp p, int f, float a, bool flip) { Face(f); Ink_(p, a, p.y, p.mirror && a != p.x ? -p.rot : p.rot, flip); }
    /// Letters, brands and flags stay readable in the mirror copy.
    public static bool Turns(Stamp p) { char k = p.kind[0]; return k != 't' && k != 'b' && k != 'f'; }
    void Put(Stamp p, bool sel)
    {
        One(p, p.face, p.x, p.flip); if (p.mirror) { int f = p.face < 2 ? 1 - p.face : p.face; One(p, f, -p.x, Turns(p) ? !p.flip : p.flip); }
        if (!sel) return; Face(p.face); var d = Dim(p); float w = d.x / 2 + .02f, h = d.y / 2 + .02f, th = Mathf.Clamp(p.size * .012f, .0035f, .008f); var c = Color.white; foreach (int i in new[] { -1, 1 }) { Rot(p, 0, i * h, w, th * 2, Ink); Rot(p, i * w, 0, th * 2, h, Ink); Rot(p, 0, i * h, w, th, c); Rot(p, i * w, 0, th, h, c); foreach (int j in new[] { -1, 1 }) { Rot(p, i * w, j * h, th * 4, th * 4, Ink); Rot(p, i * w, j * h, th * 3, th * 3, Kit.Hex("ff6fa8")); } }
    }

    // ---------------- small pictures for the lists
    static readonly Dictionary<string, RenderTexture> thumbs = new Dictionary<string, RenderTexture>(); static int thumbF, thumbN;
    /// Null while it is not drawn yet (a few are made per frame).
    public Texture Thumb(Stamp p)
    {
        string key = p.kind + p.c1 + p.c2 + p.text + p.edge; RenderTexture r; if (thumbs.TryGetValue(key, out r) && r && r.IsCreated()) return r; if (Event.current != null && Event.current.type != EventType.Repaint) return null; if (thumbF != Time.frameCount) { thumbF = Time.frameCount; thumbN = 0; } if (thumbN++ > 1) return null;
        if (thumbs.Count > 260) { foreach (var t in thumbs.Values) if (t) { t.Release(); UnityEngine.Object.Destroy(t); } thumbs.Clear(); } if (!r) r = Make(128, 96); thumbs[key] = r; var q = p.Copy(); q.size = 1; q.alpha = 1; q.rot = 0; q.flip = false; var d = Dim(q); q.size = Mathf.Min(.90f / d.x, .66f / d.y); Open(r, 1, .75f); face = 9; try { Ink_(q, .5f, .375f, 0, false); } finally { Shut(r); } return r;
    }

    // ---------------- pictures made of formulas. Shapes: r = second colour, g = ink, a = there
    static float St(float a, float b, float x) { return Mathf.Clamp01((x - a) / (b - a)); }
    static Texture2D Plate(float asp) { return Mask("plate" + asp, 256, Mathf.RoundToInt(256 / asp), (u, v) => { float x = Mathf.Abs(u - .5f) * asp, y = Mathf.Abs(v - .5f), r = .20f; float dx = Mathf.Max(0, x - (asp / 2 - r)), dy = Mathf.Max(0, y - (.5f - r)); return new Color(1, 1, 1, Mathf.Clamp01((r - .008f - Mathf.Sqrt(dx * dx + dy * dy)) * 110)); }); }
    static float Petals(float x, float y, float r, out float heart) { float a = Mathf.Atan2(y, x), d = Mathf.Sqrt(x * x + y * y) / r; float s = Mathf.Repeat(a / (Mathf.PI * 2) * 5 + .25f, 1) - .5f; float edge = .62f + .38f * Mathf.Cos(s * Mathf.PI) - .16f * Mathf.Max(0, 1 - Mathf.Abs(s) * 14); heart = Mathf.Clamp01((.42f - d) * 6) * Mathf.Clamp01(1.2f - Mathf.Abs(s) * 5) + Mathf.Clamp01((.14f - d) * 20); return Mathf.Clamp01((edge - d) * r * 260); }
    static float Star(float x, float y, float r) { float a = Mathf.Atan2(x, y), s = Mathf.Abs(Mathf.Repeat(a / (Mathf.PI * 2) * 5 + .5f, 1) - .5f) * 2; float d = Mathf.Sqrt(x * x + y * y), e = r * .42f / Mathf.Lerp(.42f, 1, 1 - s); return Mathf.Clamp01((Mathf.Lerp(e, r, Mathf.Pow(1 - s, 2.2f)) - d) * 220); }
    static bool Inside(float x, float y, float[] q) { bool r = false; for (int i = 0, j = q.Length / 2 - 1; i < q.Length / 2; j = i++) if (q[i * 2 + 1] > y != q[j * 2 + 1] > y && x < (q[j * 2] - q[i * 2]) * (y - q[i * 2 + 1]) / (q[j * 2 + 1] - q[i * 2 + 1]) + q[i * 2]) r = !r; return r; }
    static readonly float[] Bolt = { .02f, .58f, .46f, .98f, .43f, .66f, .70f, .74f, .66f, .50f, .98f, .40f, .40f, .02f, .50f, .34f, .27f, .27f, .33f, .50f };
    static Texture2D Shape(string k)
    {
        if (k.StartsWith("fogo")) return Fire(k[4] - '0'); float asp = Asp(k); int w = asp > 2 ? 768 : 384, h = Mathf.RoundToInt(w / asp); var rg = new System.Random(k.GetHashCode_()); Func<float> R = () => (float)rg.NextDouble();
        switch (k)
        {
            case "faixa": return Mask(k, w, h, (u, v) => { float x = u * asp; return new Color(v < .16f || v > .84f ? 1 : 0, 0, 0, Mathf.Clamp01((x - v * .55f) * 60) * Mathf.Clamp01((asp - .55f + v * .55f - x) * 60) * Mathf.Clamp01(Mathf.Min(v, 1 - v) * 60)); });
            case "dupla": return Mask(k, w, h, (u, v) => { float x = u * asp; bool two = v > .5f; float q = two ? v - .5f : v, b = Mathf.Clamp01(Mathf.Min(q - .02f, .40f - q) * 60); if (two) b = Mathf.Clamp01(Mathf.Min(v - .60f, .98f - v) * 60); return new Color(two ? 1 : 0, 0, 0, b * Mathf.Clamp01((x - v * .55f) * 60) * Mathf.Clamp01((asp - .55f + v * .55f - x) * 60)); });
            case "tripla": return Mask(k, w, h, (u, v) => { float x = u * asp; int i = Mathf.Min(2, (int)(v * 3)); float q = v * 3 - i; return new Color(i == 1 ? 1 : 0, 0, 0, Mathf.Clamp01(Mathf.Min(q - .08f, .92f - q) * 24) * Mathf.Clamp01((x - v * .55f - i * .12f) * 60) * Mathf.Clamp01((asp - .55f + v * .55f - x) * 60)); });
            case "xadrez": return Mask(k, w, h, (u, v) => new Color(((int)(u * 15) + (int)(v * 3)) % 2, 0, 0, Mathf.Clamp01(Mathf.Min(Mathf.Min(u * asp, (1 - u) * asp), Mathf.Min(v, 1 - v)) * 90)));
            case "raio": return Mask(k, w, h, (u, v) => { int n = 0, m = 0; for (int i = 0; i < 4; i++) { float x = u + (i % 2 - .5f) * .0016f, y = v + (i / 2 - .5f) * .003f; if (Inside(x, y, Bolt)) n++; if (Inside(.5f + (x - .5f) * 1.16f, .5f + (y - .5f) * 1.30f, Bolt)) m++; } return new Color(1 - m / 4f, 0, 0, n / 4f); });
            case "setas": return Mask(k, w, h, (u, v) => { float x = u * asp + Mathf.Abs(v - .5f) * 1.0f, q = Mathf.Repeat(x, .72f), i = Mathf.Floor(x / .72f); return new Color(i % 2, 0, 0, Mathf.Clamp01(Mathf.Min(q - .04f, .46f - q) * 60) * (x > .5f && x < asp - .1f ? 1 : 0)); });
            case "velocidade": { var y0 = new float[17]; var x0 = new float[17]; var t0 = new float[17]; for (int i = 0; i < 17; i++) { y0[i] = (i + .5f) / 17; x0[i] = R() * .45f; t0[i] = .008f + R() * .020f; } return Mask(k, w, h, (u, v) => { float a = 0, r = 0; for (int i = 0; i < 17; i++) { float t = St(x0[i], 1, u); if (t <= 0) continue; float e = Mathf.Clamp01((t0[i] * Mathf.Sin(Mathf.Pow(t, .7f) * Mathf.PI) - Mathf.Abs(v - y0[i])) * 260); if (e > a) { a = e; r = i % 4 == 1 ? 1 : 0; } } return new Color(r, 0, 0, a); }); }
            case "pontos": return Mask(k, w, h, (u, v) => { float n = 13, x = u * asp * n, y = v * n, sh = Mathf.Repeat(Mathf.Floor(y), 2) * .5f, cx = Mathf.Floor(x + sh) + .5f - sh, cy = Mathf.Floor(y) + .5f, r = .56f * Mathf.Clamp01(1.02f - cx / (asp * n)); return new Color(0, 0, 0, Mathf.Clamp01((r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))) * 9)); });
            case "respingo": { var q = new Vector3[26]; for (int i = 0; i < 26; i++) { float a = R() * 6.283f, d = .26f + R() * .20f; q[i] = new Vector3(.5f + Mathf.Cos(a) * d, .5f + Mathf.Sin(a) * d, .008f + R() * R() * .035f); } return Mask(k, w, h, (u, v) => { float x = u - .5f, y = v - .5f, a = Mathf.Atan2(y, x), d = Mathf.Sqrt(x * x + y * y), n = Mathf.PerlinNoise(Mathf.Cos(a) * 3.4f + 9, Mathf.Sin(a) * 3.4f + 9), e = .16f + .30f * n * n + .10f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 5.5f + 1)), 9), o = Mathf.Clamp01((e - d) * 160); foreach (var s in q) o = Mathf.Max(o, Mathf.Clamp01((s.z - Vector2.Distance(new Vector2(s.x, s.y), new Vector2(u, v))) * 260)); return new Color(Mathf.Clamp01((.12f - Vector2.Distance(new Vector2(u, v), new Vector2(.42f, .58f))) * 60) * .9f, 0, 0, o); }); }
            case "garra": return Mask(k, w, h, (u, v) => { float a = 0, r = 0; for (int i = 0; i < 4; i++) { float c = .20f + i * .20f + (v - .5f) * .22f + .02f * Mathf.Sin(v * 9 + i), t = Mathf.Sin(St(.04f + (i % 2) * .06f, .98f - (i % 3) * .05f, v) * Mathf.PI), b = .050f * t - Mathf.Abs(u - c); a = Mathf.Max(a, Mathf.Clamp01(b * 190)); if (b > 0) r = Mathf.Clamp01((.016f * t - Mathf.Abs(u - c + .012f)) * 190); } return new Color(r, 0, 0, a); });
            case "sol": return Mask(k, w, h, (u, v) => { float x = (u - .5f) * asp, y = v - .04f, d = Mathf.Sqrt(x * x + y * y), s = Mathf.Repeat(Mathf.Atan2(y, x) / Mathf.PI * 11, 1); float ray = d < .30f ? 0 : Mathf.Clamp01((Mathf.Abs(s - .5f) - .25f) * 24 * d); return new Color(ray, 0, 0, y < 0 ? 0 : Mathf.Clamp01((.92f - d) * 120)); });
            case "ondas": return Mask(k, w, h, (u, v) => { const float n = 7; float x = u * asp * n / asp * 1, y = v * 5; for (int j = (int)y + 1; j >= (int)y - 1; j--) { float ox = Mathf.Repeat(j, 2) * .5f, cx = Mathf.Round(x - ox) + ox, dx = x - cx, dy = (y - (j - .0f)) * .5f * 1.4f; float d = Mathf.Sqrt(dx * dx + dy * dy); if (dy >= -.36f && d < .5f && j >= 0 && (y >= j - 1 || true) && dy >= 0) { float ring = Mathf.Repeat(d * 7.2f, 1); return new Color(ring > .55f ? 1 : 0, 0, 0, Mathf.Clamp01(Mathf.Min(Mathf.Min(u * asp, (1 - u) * asp), Mathf.Min(v, 1 - v)) * 60)); } } return new Color(0, 0, 0, Mathf.Clamp01(Mathf.Min(Mathf.Min(u * asp, (1 - u) * asp), Mathf.Min(v, 1 - v)) * 60)); });
            case "sakura": return Mask(k, w, h, (u, v) => { float q, a = Petals(u - .5f, v - .5f, .48f, out q); return new Color(Mathf.Clamp01(q), 0, 0, a); });
            case "petalas": { var q = new Vector4[15]; for (int i = 0; i < 15; i++) q[i] = new Vector4((i + .5f) / 15 * asp, .18f + R() * .64f, .05f + .13f * (1 - i / 15f) * (.6f + R() * .5f), R() * 6); return Mask(k, w, h, (u, v) => { float a = 0, r = 0; foreach (var s in q) { float x = u * asp - s.x, y = v - s.y; if (x * x + y * y > s.z * s.z) continue; float c = Mathf.Cos(s.w), n = Mathf.Sin(s.w), t, e = Petals(x * c - y * n, x * n + y * c, s.z, out t); if (e > a) { a = e; r = Mathf.Clamp01(t); } } return new Color(r, 0, 0, a); }); }
            case "estrelas": { var q = new Vector3[13]; for (int i = 0; i < 13; i++) q[i] = new Vector3((i + .5f) / 13 * asp, .22f + R() * .56f, (.05f + .15f * (1 - i / 13f)) * (.7f + R() * .4f)); return Mask(k, w, h, (u, v) => { float a = 0, r = 0; for (int i = 0; i < 13; i++) { float e = Star(u * asp - q[i].x, v - q[i].y, q[i].z); if (e > a) { a = e; r = i % 3 == 1 ? 1 : 0; } } return new Color(r, 0, 0, a); }); }
            case "olhos": return Mask(k, w, h, (u, v) => { float x = Mathf.Abs(u - .5f) * asp - .62f, y = v - .46f; float sg = u < .5f ? -1 : 1, lid = .36f - x * x * 1.1f + x * .10f, low = -.36f + x * x * .9f; bool eye = y < lid && y > low && Mathf.Abs(x) < .43f; float lash = Mathf.Clamp01((.075f + .03f * x - Mathf.Abs(y - lid + .01f)) * 60) * Mathf.Clamp01((.50f - Mathf.Abs(x)) * 40); float ix = x * 1.0f, d = Mathf.Sqrt(ix * ix * 1.5f + y * y), iris = eye ? Mathf.Clamp01((.31f - d) * 60) : 0; float g = Mathf.Max(lash, iris * Mathf.Clamp01((d - .27f) * 60)); g = Mathf.Max(g, iris * Mathf.Clamp01((.13f - d) * 40)); float hx = x * sg, shine = Mathf.Clamp01((.085f - Vector2.Distance(new Vector2(hx, y), new Vector2(-.10f, .14f))) * 60) + Mathf.Clamp01((.045f - Vector2.Distance(new Vector2(hx, y), new Vector2(.11f, -.13f))) * 60); shine = Mathf.Clamp01(shine); float a = Mathf.Max(lash, eye ? 1 : 0); float brow = Mathf.Clamp01((.022f - Mathf.Abs(y - lid - .13f)) * 90) * Mathf.Clamp01((.34f - Mathf.Abs(x)) * 30); return new Color(Mathf.Clamp01(shine + (eye ? 1 - iris : 0)) * (1 - lash), Mathf.Max(g * (1 - shine), brow), 0, Mathf.Max(a, brow)); });
            case "gatinho": return Mask(k, w, h, (u, v) => { float x = Mathf.Abs(u - .5f), y = v - .42f, d = Mathf.Sqrt(x * x * .82f + y * y * 1.15f); float ear = Inside(x, y, new[] { .10f, .26f, .37f, .50f, .40f, .10f }) ? 1 : 0, a = Mathf.Max(Mathf.Clamp01((.38f - d) * 160), ear), ie = Inside(x, y, new[] { .20f, .28f, .335f, .41f, .34f, .20f }) ? 1 : 0; float eye = Mathf.Clamp01((.048f - Mathf.Sqrt((x - .16f) * (x - .16f) + (y - .02f) * (y - .02f) * .6f)) * 160), nose = Mathf.Clamp01((.024f - Mathf.Sqrt(x * x + (y + .06f) * (y + .06f) * 2)) * 160), mouth = Mathf.Clamp01((.010f - Mathf.Abs(Mathf.Sqrt((x - .045f) * (x - .045f) + (y + .085f) * (y + .085f)) - .045f)) * 160) * (y < -.08f ? 1 : 0), wh = Mathf.Clamp01((.007f - Mathf.Abs(y + .05f + (x - .2f) * .10f)) * 200) * (x > .24f && x < .47f ? 1 : 0) + Mathf.Clamp01((.007f - Mathf.Abs(y + .11f - (x - .2f) * .10f)) * 200) * (x > .24f && x < .46f ? 1 : 0), bl = Mathf.Clamp01((.05f - Mathf.Sqrt((x - .24f) * (x - .24f) + (y + .07f) * (y + .07f) * 2)) * 60) * .8f; return new Color(Mathf.Clamp01(ie + bl + nose), Mathf.Clamp01(eye + mouth + wh), 0, Mathf.Max(a, wh)); });
            case "nuvem": { var q = new[] { new Vector3(.38f, .36f, .24f), new Vector3(.70f, .46f, .30f), new Vector3(1.05f, .42f, .27f), new Vector3(1.28f, .32f, .19f), new Vector3(.80f, .30f, .24f) }; return Mask(k, w, h, (u, v) => { float e = -1; foreach (var s in q) e = Mathf.Max(e, s.z - Vector2.Distance(new Vector2(u * asp, v), new Vector2(s.x, s.y))); if (v > .12f && v < .36f && u * asp > .36f && u * asp < 1.3f) e = Mathf.Max(e, v - .12f); return new Color(Mathf.Clamp01((.035f - e) * 80), 0, 0, Mathf.Clamp01(e * 160)); }); }
            default: return Mask("balao", w, h, (u, v) => { float x = (u - .5f) * asp, y = v - .57f, e = .40f - Mathf.Sqrt(x * x * .46f + y * y); if (Inside(u * asp, v, new[] { .30f, .36f, .20f, .02f, .60f, .24f })) e = Mathf.Max(e, .05f); return new Color(Mathf.Clamp01((.030f - e) * 90), 0, 0, Mathf.Clamp01(e * 160)); });
        }
    }
    static Texture2D Flag(string k)
    {
        Color G = Kit.Hex("009b3a"), Y = Kit.Hex("fedf00"), B = Kit.Hex("0a2a7a"), R = Kit.Hex("ce2b37"), W = Color.white, K = Kit.Hex("1a1a1c"); float asp = k == "ch" ? 1 : 1.42f; Func<Color, float, Color> A = (c, a) => { c.a = a; return c; }; Func<Color, Color, Color, bool, Func<float, float, Color>> Three = (a, b, c, up) => (u, v) => { float t = up ? 1 - v : u; return t < .3333f ? a : t < .6667f ? b : c; };
        Func<float, float, Color> f; switch (k)
        {
            case "br": f = (u, v) => { float x = Mathf.Abs(u - .5f) * asp, y = Mathf.Abs(v - .5f), d = Mathf.Sqrt(x * x + y * y); if (d < .245f) { float q = Vector2.Distance(new Vector2((u - .5f) * asp, v - .5f), new Vector2(-.14f, -.52f)); return Mathf.Abs(q - .55f) < .026f ? W : B; } return x / .61f + y / .42f < 1 ? Y : G; }; break;
            case "jp": f = (u, v) => Vector2.Distance(new Vector2((u - .5f) * asp, v - .5f), Vector2.zero) < .30f ? Kit.Hex("bc002d") : W; break; case "it": f = Three(Kit.Hex("009246"), W, R, false); break; case "fr": f = Three(Kit.Hex("0055a4"), W, Kit.Hex("ef4135"), false); break; case "de": f = Three(K, Kit.Hex("dd0000"), Kit.Hex("ffce00"), true); break;
            case "pt": f = (u, v) => { float d = Vector2.Distance(new Vector2(u * asp, v), new Vector2(.4f * asp, .5f)); return d < .10f ? W : d < .13f ? R : d < .21f ? Kit.Hex("ffe000") : u < .4f ? Kit.Hex("006600") : Kit.Hex("ff0000"); }; break;
            case "ar": f = (u, v) => { float d = Vector2.Distance(new Vector2(u * asp, v), new Vector2(.5f * asp, .5f)), a = Mathf.Atan2(v - .5f, (u - .5f) * asp); return d < .075f + .035f * Mathf.Abs(Mathf.Sin(a * 8)) ? Kit.Hex("f6b40e") : v < .3333f || v > .6667f ? Kit.Hex("74acdf") : W; }; break;
            case "uy": f = (u, v) => { if (u < .42f && v > .445f) { float d = Vector2.Distance(new Vector2(u * asp, v), new Vector2(.21f * asp, .72f)), a = Mathf.Atan2(v - .72f, (u - .21f) * asp); return d < .10f + .05f * Mathf.Abs(Mathf.Sin(a * 8)) ? Kit.Hex("fcd116") : W; } return (int)((1 - v) * 9) % 2 == 1 ? Kit.Hex("0038a8") : W; }; break;
            case "se": f = (u, v) => Mathf.Abs(u - .36f) * asp < .085f || Mathf.Abs(v - .5f) < .085f ? Kit.Hex("fecc00") : Kit.Hex("006aa7"); break; case "ch": f = (u, v) => { float x = Mathf.Abs(u - .5f), y = Mathf.Abs(v - .5f); return x < .10f && y < .31f || y < .10f && x < .31f ? W : Kit.Hex("d52b1e"); }; break;
            case "quad": f = (u, v) => ((int)(u * 9) + (int)(v * 6)) % 2 == 0 ? K : W; break; default: { var c = new[] { "e40303", "ff8c00", "ffed00", "008026", "24408e", "732982" }.Select(Kit.Hex).ToArray(); f = (u, v) => c[Mathf.Clamp((int)((1 - v) * 6), 0, 5)]; break; }
        }
        return Mask("flag" + k, 288, Mathf.RoundToInt(288 / asp), (u, v) => { float x = Mathf.Min(u, 1 - u) * asp, y = Mathf.Min(v, 1 - v); return A(f(u, v), Mathf.Clamp01(Mathf.Min(x, y) * 130)); });
    }
}
static class HashX { /// The same number on every computer.
    public static int GetHashCode_(this string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }
