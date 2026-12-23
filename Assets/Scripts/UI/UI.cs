using System.Collections.Generic;
using UnityEngine;

/// Screen drawing in a virtual 1920x1080 space: rounded sticker-like shapes, soft shadows, icons, key caps, small animations.
public static class UI
{
    public static GUIStyle Label, Small, H1, H2, H3, Btn, BtnPink, Center, Mono, Paper, PaperH, PaperS, SmallNW, Tiny, Logo, Hand, HandB, Bold; static bool ready; static Texture2D white; static GUIStyle ic, invis, field;
    public static readonly Color Pink = Kit.Hex("ff7fb5"), Dark = Kit.Hex("1d1426"), Cream = Kit.Hex("fff4e6"), Yellow = Kit.Hex("ffd84d"), Green = Kit.Hex("52d681"), Blue = Kit.Hex("7fd6ff"), Plum = Kit.Hex("5b2a5e"), Red = Kit.Hex("ff6b6b"), Ink = Kit.Hex("4a2f3d");
    public static Font Round, RoundB, Black, Lilita, Patrick, Kalam, Icons;
    static readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>(); static readonly Dictionary<string, string> icon = new Dictionary<string, string>();
    public static Texture2D Pic(string n) { Texture2D t; if (pics.TryGetValue(n, out t) && t) return t; t = Resources.Load<Texture2D>("Pic/" + n); if (!t) { Debug.LogError("no picture " + n); t = Texture2D.whiteTexture; } pics[n] = t; return t; }

    static GUIStyle St(Font f, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool wrap = true) { var s = new GUIStyle { font = f, fontSize = size, alignment = a, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow }; s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = c.gamma; return s; }
    public static void Begin()
    {
        float s = Screen.height / 1080f; px = s; ox = (Screen.width - 1920 * s) / 2; GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * s) / 2, 0, 0), Quaternion.identity, new Vector3(s, s, 1));
        if (ready && white) return; ready = true; white = Texture2D.whiteTexture; System.Func<string, Font> F = n => Resources.Load<Font>("Fonts/" + n);
        Round = F("MPLUSRounded1c-Medium"); RoundB = F("MPLUSRounded1c-Bold"); Black = F("MPLUSRounded1c-Black"); Lilita = F("LilitaOne-Regular"); Patrick = F("PatrickHand-Regular"); Kalam = F("Kalam-Bold"); Icons = F("MaterialIconsRound-Regular");
        var cp = Resources.Load<TextAsset>("Fonts/icons"); if (cp) foreach (var l in cp.text.Split('\n')) { int i = l.IndexOf(' '); if (i > 0) { int v; if (int.TryParse(l.Substring(i + 1).Trim(), System.Globalization.NumberStyles.HexNumber, null, out v)) icon[l.Substring(0, i)] = char.ConvertFromUtf32(v); } }
        Label = St(Round, 23, Cream); Small = St(Round, 19, Cream); Tiny = St(Round, 17, Kit.Hex("cbbcd6")); Bold = St(RoundB, 23, Cream); H1 = St(Black, 50, Cream); H2 = St(Black, 34, Cream); H3 = St(RoundB, 26, Pink); Center = St(Round, 23, Cream, TextAnchor.MiddleCenter); Mono = St(Round, 19, Cream, TextAnchor.UpperLeft, false); SmallNW = St(Round, 19, Cream, TextAnchor.UpperLeft, false); SmallNW.clipping = TextClipping.Clip;
        Paper = St(Round, 22, Ink); PaperS = St(Round, 18, Ink); PaperH = St(Lilita, 42, Kit.Hex("a8324f"), TextAnchor.UpperLeft, false); Hand = St(Patrick, 25, Kit.Hex("35507e")); HandB = St(Kalam, 25, Kit.Hex("35507e")); Logo = St(Lilita, 60, Color.white, TextAnchor.MiddleLeft, false);
        Btn = St(RoundB, 22, Cream, TextAnchor.MiddleCenter); Btn.padding = new RectOffset(12, 12, 0, 2); BtnPink = new GUIStyle(Btn); ic = St(Icons, 32, Color.white, TextAnchor.MiddleCenter, false); invis = new GUIStyle(); field = St(Round, 22, Ink, TextAnchor.MiddleLeft, false); field.clipping = TextClipping.Clip; field.padding = new RectOffset(14, 14, 0, 0); GUI.skin.settings.cursorColor = Pink; GUI.skin.settings.selectionColor = new Color(1, .5f, .7f, .5f);
        var sb = GUI.skin.verticalScrollbar; sb.fixedWidth = 14; sb.normal.background = null; var th = GUI.skin.verticalScrollbarThumb; th.normal.background = Pic("chip"); th.border = new RectOffset(20, 20, 20, 20); th.fixedWidth = 10; th.normal.background = SolidRound(Pink); th.hover.background = th.active.background = th.normal.background; th.border = new RectOffset(5, 5, 5, 5);
    }
    static Texture2D SolidRound(Color c) { int n = 12; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * 6); c.a = Mathf.Clamp01(5.6f - d) * .85f; t.SetPixel(x, y, c); } t.Apply(); return t; }

    // ---------- shapes ----------
    public static void Rect(Rect r, Color c) { var o = GUI.color; GUI.color = c * new Color(1, 1, 1, o.a); GUI.DrawTexture(r, white); GUI.color = o; }
    public static void Img(Rect r, string pic, Color? c = null) { Img(r, Pic(pic), c); }
    public static void Img(Rect r, Texture t, Color? c = null, ScaleMode m = ScaleMode.StretchToFill) { if (!t) return; var o = GUI.color; GUI.color = (c ?? Color.white) * new Color(1, 1, 1, o.a); GUI.DrawTexture(r, t, m); GUI.color = o; }
    /// Nine-part stretch; r is the visible shape, pad the shadow margin in the picture, b the corner size (both in picture pixels). Corners shrink for small shapes, so any size works.
    public static void Slice(Rect r, string pic, float pad, float b, Color? tint = null, float maxCorner = 99)
    {
        if (Event.current.type != EventType.Repaint) return; var t = Pic(pic); float n = t.width, k = Mathf.Min(1, Mathf.Min(r.width, r.height) / (2 * (b - pad)), maxCorner / (b - pad)); float P = pad * k, B = b * k, u = b / n; var o = GUI.color; if (tint.HasValue) GUI.color = tint.Value * new Color(1, 1, 1, o.a);
        float x0 = SX(r.x - P), x1 = SX(r.x - P + B), x3 = SX(r.xMax + P), x2 = SX(r.xMax + P - B), y0 = SY(r.y - P), y1 = SY(r.y - P + B), y3 = SY(r.yMax + P), y2 = SY(r.yMax + P - B);
        P9(t, x0, y0, x1, y1, 0, 1 - u, u, u); P9(t, x1, y0, x2, y1, u, 1 - u, 1 - 2 * u, u); P9(t, x2, y0, x3, y1, 1 - u, 1 - u, u, u); P9(t, x0, y1, x1, y2, 0, u, u, 1 - 2 * u); P9(t, x1, y1, x2, y2, u, u, 1 - 2 * u, 1 - 2 * u); P9(t, x2, y1, x3, y2, 1 - u, u, u, 1 - 2 * u); P9(t, x0, y2, x1, y3, 0, 0, u, u); P9(t, x1, y2, x2, y3, u, 0, 1 - 2 * u, u); P9(t, x2, y2, x3, y3, 1 - u, 0, u, u); GUI.color = o;
    }
    static float px = 1, ox; static float SX(float x) { return (Mathf.Round(x * px + ox) - ox) / px; } static float SY(float y) { return Mathf.Round(y * px) / px; } // whole pixels, or seams show between the parts
    static void P9(Texture t, float x0, float y0, float x1, float y1, float u, float v, float w, float h) { if (x1 - x0 > .01f && y1 - y0 > .01f) GUI.DrawTextureWithTexCoords(new Rect(x0, y0, x1 - x0, y1 - y0), t, new Rect(u, v, w, h)); }
    /// Dark rounded window with pink edge.
    public static void Panel(Rect r) { Slice(r, "panel", 24, 62); }
    public static void Soft(Rect r, float a = 1) { Slice(r, "panel_soft", 16, 46, new Color(1, 1, 1, a)); }
    public static void CreamPanel(Rect r) { Slice(r, "panel_cream", 24, 66); }
    public static void Slot(Rect r, bool hot = false) { Slice(r, hot ? "slot_h" : "slot", 0, 30); }
    /// Solid rounded shape in any colour.
    public static void Chip(Rect r, Color c, float corner = 20) { Slice(r, "chip", 0, 22, c, corner); }
    public static void Glow(Rect r, Color c) { Img(new Rect(r.x - r.width * .4f, r.y - r.height * .8f, r.width * 1.8f, r.height * 2.6f), "soft", c); }

    // ---------- text ----------
    static readonly GUIContent gc = new GUIContent();
    public static float Width(string t, GUIStyle s) { gc.text = t; return s.CalcSize(gc).x; }
    public static float Height(string t, GUIStyle s, float w) { gc.text = t; return s.CalcHeight(gc, w); }
    static GUIStyle tmp; static GUIStyle Tmp(GUIStyle s, int size, TextAnchor? a, Color? c) { if (tmp == null) tmp = new GUIStyle(); tmp.font = s.font; tmp.fontSize = size > 0 ? size : s.fontSize; tmp.fontStyle = s.fontStyle; tmp.alignment = a ?? s.alignment; tmp.wordWrap = s.wordWrap; tmp.richText = true; tmp.clipping = s.clipping; tmp.normal.textColor = c.HasValue ? c.Value.gamma : s.normal.textColor; return tmp; }
    /// Text with size / alignment / colour overrides and no garbage.
    public static void T(Rect r, string t, GUIStyle s, int size = 0, TextAnchor? a = null, Color? c = null) { GUI.Label(r, t, Tmp(s, size, a, c)); }
    public static void Text(Rect r, string t, GUIStyle s, Color c) { GUI.Label(r, t, Tmp(s, 0, null, c)); }
    public static void Shadow(Rect r, string t, GUIStyle s, Color c) { Text(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, s, new Color(0, 0, 0, .75f)); Text(r, t, s, c); }
    /// Thick outline, for text over the 3D picture.
    public static void Outline(Rect r, string t, GUIStyle s, Color c, Color edge, int size = 0, TextAnchor? a = null, float w = 2.5f) { var st = Tmp(s, size, a, edge); for (int i = 0; i < 8; i++) { float q = i * Mathf.PI / 4; GUI.Label(new Rect(r.x + Mathf.Cos(q) * w, r.y + Mathf.Sin(q) * w, r.width, r.height), t, st); } st.normal.textColor = c.gamma; GUI.Label(r, t, st); }
    static GUIStyle h3w; public static GUIStyle H3Style(Color c) { if (h3w == null) h3w = new GUIStyle(H3); h3w.normal.textColor = h3w.hover.textColor = c.gamma; return h3w; }
    /// Material icon by name (see fonts.google.com/icons), e.g. "build", "home", "save".
    public static void Icon(Rect r, string name, Color c, float size = 0) { string g; if (!icon.TryGetValue(name, out g)) { g = "?"; } ic.fontSize = Mathf.RoundToInt(size > 0 ? size : r.height * .8f); ic.normal.textColor = c.gamma; GUI.Label(r, g, ic); }

    // ---------- controls ----------
    static readonly Dictionary<int, float> hov = new Dictionary<int, float>(); static int hotId, lastHot;
    /// 0..1 smooth hover amount for a rectangle. Silent on purpose: nested controls used to fight over the sound.
    public static float Hover(Rect r, bool enabled = true)
    {
        int id = Mathf.RoundToInt(r.x) * 73856093 ^ Mathf.RoundToInt(r.y) * 19349663 ^ Mathf.RoundToInt(r.width) * 83492791; bool on = enabled && GUI.enabled && r.Contains(Event.current.mousePosition); float v; hov.TryGetValue(id, out v);
        if (Event.current.type == EventType.Repaint) { if (on) { hotId = id; lastHot = id; } else if (lastHot == id) lastHot = 0; v = Mathf.MoveTowards(v, on ? 1 : 0, Time.unscaledDeltaTime * 9); hov[id] = v; if (hov.Count > 900) hov.Clear(); } return v;
    }
    public static bool Button(Rect r, string t, bool primary = false, bool enabled = true, string iconName = null, int size = 0)
    {
        var e = GUI.enabled; GUI.enabled = e && enabled; float h = Hover(r, enabled); bool down = h > 0 && r.Contains(Event.current.mousePosition) && Input.GetMouseButton(0); var o = GUI.color; if (!GUI.enabled) GUI.color = new Color(1, 1, 1, .6f * o.a); var q = Grow(r, down ? -.02f : h * .03f);
        Slice(q, primary ? h > .5f ? "pink_h" : "pink" : down ? "btn_a" : h > .5f ? "btn_h" : "btn", 16, 47); int fs = size > 0 ? size : Mathf.RoundToInt(Mathf.Clamp(r.height * .38f, 15, 27)); if (iconName != null) { float iw = r.height * .62f; if (string.IsNullOrEmpty(t)) Icon(q, iconName, primary ? Color.white : Cream, r.height * .55f); else { Icon(new Rect(q.x + r.height * .22f, q.y, iw, q.height), iconName, primary ? Color.white : Pink, r.height * .52f); T(new Rect(q.x + iw + r.height * .32f, q.y, q.width - iw - r.height * .45f, q.height - 2), t, Btn, fs, TextAnchor.MiddleLeft); } }
        else T(new Rect(q.x + 8, q.y, q.width - 16, q.height - 2), t, Btn, fs); bool b = GUI.Button(r, GUIContent.none, invis); GUI.enabled = e; GUI.color = o; if (b) Sfx.Play("click"); return b;
    }
    static Rect Grow(Rect r, float k) { float dx = r.width * k * .5f, dy = r.height * k * .5f; float d = Mathf.Max(-4, Mathf.Min(6, Mathf.Max(dx, dy))); if (k < 0) d = -2; return new Rect(r.x - d, r.y - d * .6f, r.width + d * 2, r.height + d * 1.2f); }
    /// Invisible clickable area.
    public static bool Hit(Rect r, bool sound = true) { bool b = GUI.Button(r, GUIContent.none, invis); if (b && sound) Sfx.Play("click"); return b; }
    public static void Bar(Rect r, float v, Color c) { Chip(r, new Color(0, 0, 0, .5f)); float w = (r.width - 4) * Mathf.Clamp01(v); if (w > 1) Chip(new Rect(r.x + 2, r.y + 2, Mathf.Max(w, Mathf.Min(r.height - 4, w + 4)), r.height - 4), c); }
    public static float Slider(Rect r, float v, float a, float b)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive, r); var ev = Event.current; float k = Mathf.InverseLerp(a, b, v); var hitr = new Rect(r.x - 14, r.y - 8, r.width + 28, r.height + 16);
        if (ev.type == EventType.MouseDown && hitr.Contains(ev.mousePosition) && GUI.enabled) { GUIUtility.hotControl = id; ev.Use(); k = Mathf.Clamp01((ev.mousePosition.x - r.x) / r.width); v = Mathf.Lerp(a, b, k); } else if (GUIUtility.hotControl == id) { if (ev.type == EventType.MouseUp) { GUIUtility.hotControl = 0; ev.Use(); } else if (ev.type == EventType.MouseDrag || ev.type == EventType.Repaint) { k = Mathf.Clamp01((ev.mousePosition.x - r.x) / r.width); v = Mathf.Lerp(a, b, k); if (ev.type == EventType.MouseDrag) ev.Use(); } }
        var t = new Rect(r.x, r.center.y - 5, r.width, 10); Chip(t, new Color(0, 0, 0, .45f)); Chip(new Rect(t.x, t.y, Mathf.Max(10, t.width * k), 10), Pink); Img(new Rect(r.x + r.width * k - 18, r.center.y - 18, 36, 36), "knob"); return v;
    }
    public static bool Toggle(Rect r, bool v) { var t = new Rect(r.x, r.center.y - 17, 66, 34); Hover(t); Chip(t, v ? Pink : new Color(0, 0, 0, .5f)); Img(new Rect(v ? t.xMax - 35 : t.x - 1, t.y - 1, 36, 36), "knob"); return Hit(t) ? !v : v; }
    public static string Field(Rect r, string v, int max = 40, string hint = null, bool secret = false) { Slice(r, "field", 0, 24); var s = Tmp(field, 0, null, null); v = secret ? GUI.PasswordField(r, v, '●', max, field) : GUI.TextField(r, v, max, field); if (string.IsNullOrEmpty(v) && hint != null) T(new Rect(r.x + 16, r.y, r.width - 20, r.height), hint, field, 0, null, Kit.Hex("b89aa6")); return v; }
    public static int Tabs(Rect r, string[] names, int cur, string[] icons = null) { Slot(r); float w = (r.width - 12) / names.Length; for (int i = 0; i < names.Length; i++) { var q = new Rect(r.x + 6 + i * w, r.y + 6, w, r.height - 12); float h = Hover(q); if (i == cur) Slice(q, "pink", 16, 47); else if (h > 0) Chip(q, new Color(1, 1, 1, .08f * h)); if (icons != null) { float tw = Mathf.Min(Width(names[i], Btn) * .87f, w - 60); Icon(new Rect(q.center.x - tw / 2 - 26, q.y, 30, q.height), icons[i], i == cur ? Color.white : Pink, 25); T(new Rect(q.center.x - tw / 2 + 10, q.y, w, q.height - 2), names[i], Btn, 19, TextAnchor.MiddleLeft); } else T(q, names[i], Btn, 19); if (Hit(q)) cur = i; } return cur; }
    /// One of the small key caps used in hints.
    public static float Key(float x, float y, string k, float h = 32) { bool mouse = k == "LMB" || k == "RMB" || k == "clique" || k == "clique dir."; string t = mouse ? "" : k; float w = mouse ? h : Mathf.Max(h, Width(k, Bold) * h * .026f + 18); var r = new Rect(x, y, w, h); Chip(new Rect(r.x, r.y + 3, w, h), new Color(.45f, .3f, .42f), 9); Chip(new Rect(r.x, r.y, w, h - 1), Cream, 9); if (mouse) { Icon(r, "mouse", Plum, h * .78f); Chip(new Rect(k == "LMB" || k == "clique" ? r.x + h * .27f : r.center.x, r.y + h * .16f, h * .22f, h * .26f), Pink, 4); } else T(r, t, Bold, Mathf.RoundToInt(h * .58f), TextAnchor.MiddleCenter, Plum); return w; }
    struct Tok { public string key, text; public float w; } static readonly Dictionary<string, List<List<Tok>>> prompts = new Dictionary<string, List<List<Tok>>>();
    /// Hint line(s) with "[E] do this" turned into key caps, centred on cx. Returns height used.
    public static float Prompt(float cx, float y, string s, int size = 23, bool back = true)
    {
        List<List<Tok>> L; if (!prompts.TryGetValue(s, out L)) { if (prompts.Count > 300) prompts.Clear(); L = new List<List<Tok>>(); foreach (var line in s.Split('\n')) { var l = new List<Tok>(); int i = 0; while (i < line.Length) { int a = line.IndexOf('[', i), b = a < 0 ? -1 : line.IndexOf(']', a); if (a < 0 || b < 0 || b - a > 18) { l.Add(new Tok { text = line.Substring(i) }); break; } if (a > i) l.Add(new Tok { text = line.Substring(i, a - i) }); l.Add(new Tok { key = line.Substring(a + 1, b - a - 1) }); i = b + 1; } for (int k = 0; k < l.Count; k++) { var t = l[k]; t.w = t.key != null ? Mathf.Max(30, (t.key == "LMB" || t.key == "RMB" ? 12 : Width(t.key, Bold) * .78f) + 18) + 8 : Width(t.text, Tmp(Center, size, null, null)); l[k] = t; } L.Add(l); } prompts[s] = L; }
        float mw = 0; foreach (var l in L) { float w = 0; foreach (var t in l) w += t.w; mw = Mathf.Max(mw, w); } float lh = size * 1.62f, H = L.Count * lh + 16; if (back) Soft(new Rect(cx - mw / 2 - 24, y, mw + 48, H), .92f); float yy = y + 8; foreach (var l in L) { float w = 0; foreach (var t in l) w += t.w; float x = cx - w / 2; foreach (var t in l) { if (t.key != null) Key(x + 2, yy + (lh - 32) / 2, t.key, 30); else T(new Rect(x, yy - 1, t.w + 40, lh), t.text, Center, size, TextAnchor.MiddleLeft); x += t.w; } yy += lh; } return H;
    }
    public static bool Close(Rect panel) { return Button(new Rect(panel.xMax - 66, panel.y + 18, 46, 46), "", false, true, "close"); }
    /// Smooth 0..1 opening animation for a screen: pass Time.unscaledTime at opening.
    public static float Pop(float since, float dur = .28f) { float k = Mathf.Clamp01((Time.unscaledTime - since) / dur); k = 1 - k; return 1 - k * k * k; }
}
