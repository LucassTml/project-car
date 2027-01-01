using System.Collections.Generic;
using UnityEngine;

/// Screen drawing in a virtual 1920x1080 space: rounded sticker-like shapes, soft shadows, icons, key caps, small animations.
public static class UI
{
    public static GUIStyle Label, Small, H1, H2, H3, Btn, BtnPink, Center, Mono, Paper, PaperH, PaperS, SmallNW, Tiny, Logo, Hand, HandB, Bold; static bool ready; static Texture2D white; static GUIStyle ic, invis, field;
    /* "Pink" is the accent of the style in use: orange in the plain workshop, pink in the Kawaii one */ public static Color Pink { get { return Look.Now.accent; } } public static Color Dark { get { return Look.Now.dark; } } public static Color Cream { get { return Look.Now.cream; } } public static Color Yellow { get { return Look.Now.yellow; } } public static Color Green { get { return Look.Now.green; } } public static Color Blue { get { return Look.Now.blue; } } public static Color Plum { get { return Look.Now.plum; } } public static Color Red { get { return Look.Now.red; } } public static Color Ink { get { return Look.Now.ink; } } public static Color Muted { get { return Look.Now.muted; } }
    /// The accent, see-through. Dk: the dark of the style, a little lighter by k.
    public static Color Acc(float a) { var c = Pink; c.a = a; return c; } public static Color Dk(float k, float a) { var c = Color.Lerp(Dark, Muted, k * .8f); c.a = a; return c; }
    public static void Restyle() { ready = false; pics.Clear(); prompts.Clear(); h3w = null; }
    public static Font Cond, Round, RoundB, Black, Lilita, Patrick, Kalam, Icons;
    static readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>(); static readonly Dictionary<string, string> icon = new Dictionary<string, string>();
    public static Texture2D Pic(string n) { Texture2D t; if (pics.TryGetValue(n, out t) && t) return t; if (Look.Now.pics != "") t = Resources.Load<Texture2D>("Pic/" + Look.Now.pics + n); if (!t) t = Resources.Load<Texture2D>("Pic/" + n); if (!t) { Debug.LogError("no picture " + n); t = Texture2D.whiteTexture; } pics[n] = t; return t; }

    static GUIStyle St(Font f, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool wrap = true) { var s = new GUIStyle { font = f, fontSize = size, alignment = a, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow }; s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = c.gamma; return s; }
    public static void Begin()
    {
        float s = Screen.height / 1080f; px = s; ox = (Screen.width - 1920 * s) / 2; GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * s) / 2, 0, 0), Quaternion.identity, new Vector3(s, s, 1));
        if (ready && white) return; ready = true; white = Texture2D.whiteTexture; System.Func<string, Font> F = n => Resources.Load<Font>("Fonts/" + n);
        Round = F("Barlow-Medium"); RoundB = F("Barlow-SemiBold"); Black = F(Look.Kawaii ? "BarlowCondensed-Bold" : "SairaStencilOne-Regular"); Cond = F(Look.Kawaii ? "BarlowCondensed-SemiBold" : "SairaCondensed-SemiBold"); foreach (var f in new[] { Round, RoundB, Black, Cond }) f.fontNames = new[] { f.name, "M PLUS Rounded 1c", "Yu Gothic UI", "Segoe UI Symbol" }; Lilita = F(Look.Kawaii ? "LilitaOne-Regular" : "SairaStencilOne-Regular"); Lilita.fontNames = new[] { Lilita.name, "Segoe UI Symbol" }; Patrick = F("PatrickHand-Regular"); Kalam = F("Kalam-Bold"); Icons = F("MaterialIconsRound-Regular");
        var cp = Resources.Load<TextAsset>("Fonts/icons"); if (cp) foreach (var l in cp.text.Split('\n')) { int i = l.IndexOf(' '); if (i > 0) { int v; if (int.TryParse(l.Substring(i + 1).Trim(), System.Globalization.NumberStyles.HexNumber, null, out v)) icon[l.Substring(0, i)] = char.ConvertFromUtf32(v); } }
        Label = St(Round, 23, Cream); Small = St(Round, 19, Cream); Tiny = St(Round, 17, Look.Now.muted); Bold = St(RoundB, 23, Cream); H1 = St(Black, 56, Cream); H2 = St(Black, 40, Cream); H3 = St(Cond, 29, Pink); Center = St(Round, 23, Cream, TextAnchor.MiddleCenter); Mono = St(Round, 19, Cream, TextAnchor.UpperLeft, false); SmallNW = St(Round, 19, Cream, TextAnchor.UpperLeft, false); SmallNW.clipping = TextClipping.Clip;
        Paper = St(Round, 22, Ink); PaperS = St(Round, 18, Ink); PaperH = St(Lilita, 42, Look.Now.paperHead, TextAnchor.UpperLeft, false); Hand = St(Patrick, 25, Kit.Hex("35507e")); HandB = St(Kalam, 25, Kit.Hex("35507e")); Logo = St(Lilita, 60, Color.white, TextAnchor.MiddleLeft, false);
        Btn = St(Cond, 25, Cream, TextAnchor.MiddleCenter); Btn.padding = new RectOffset(12, 12, 0, 2); BtnPink = new GUIStyle(Btn); ic = St(Icons, 32, Color.white, TextAnchor.MiddleCenter, false); invis = new GUIStyle(); field = St(Round, 22, Ink, TextAnchor.MiddleLeft, false); field.clipping = TextClipping.Clip; field.padding = new RectOffset(14, 14, 0, 0); GUI.skin.settings.cursorColor = Pink; GUI.skin.settings.selectionColor = new Color(Look.Now.accent.r, Look.Now.accent.g, Look.Now.accent.b, .45f);
        var sb = GUI.skin.verticalScrollbar; sb.fixedWidth = 14; sb.normal.background = null; var th = GUI.skin.verticalScrollbarThumb; th.fixedWidth = 5; var fl = new Texture2D(1, 1); fl.SetPixel(0, 0, Look.Now.accent.gamma); fl.Apply(); th.normal.background = fl; th.hover.background = th.active.background = th.normal.background; th.border = new RectOffset(0, 0, 0, 0);
    }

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
    public static void Chip(Rect r, Color c, float corner = 6) { Slice(r, "chip", 0, 22, c, Mathf.Min(corner, 14)); } // the picture has a radius of 6 in 22: about 4 px on screen
    public static void Glow(Rect r, Color c) { Img(new Rect(r.x - r.width * .4f, r.y - r.height * .8f, r.width * 1.8f, r.height * 2.6f), "soft", c); }

    // ---------- text ----------
    static readonly GUIContent gc = new GUIContent();
    public static float Width(string t, GUIStyle s) { gc.text = Lang.T(t); return s.CalcSize(gc).x; }
    public static float Height(string t, GUIStyle s, float w) { gc.text = Lang.T(t); return s.CalcHeight(gc, w); }
    static GUIStyle tmp; static GUIStyle Tmp(GUIStyle s, int size, TextAnchor? a, Color? c) { if (tmp == null) tmp = new GUIStyle(); tmp.font = s.font; tmp.fontSize = size > 0 ? size : s.fontSize; tmp.fontStyle = s.fontStyle; tmp.alignment = a ?? s.alignment; tmp.wordWrap = s.wordWrap; tmp.richText = true; tmp.clipping = s.clipping; tmp.normal.textColor = c.HasValue ? c.Value.gamma : s.normal.textColor; return tmp; }
    /// Text with size / alignment / colour overrides and no garbage.
    public static void T(Rect r, string t, GUIStyle s, int size = 0, TextAnchor? a = null, Color? c = null) { var st = Tmp(s, size, a, c); GUI.Label(r, Fit(r, t, st), st); }
    public static void Text(Rect r, string t, GUIStyle s, Color c) { var st = Tmp(s, 0, null, c); GUI.Label(r, Fit(r, t, st), st); }
    /// GUI.Label in the player's language.
    public static void L(Rect r, string t, GUIStyle s) { if (!Lang.En) { t = Quem.Fix(t); GUI.Label(r, t, s); Probe?.Invoke(r, t, t, s, s.fontSize); return; } var st = Tmp(s, 0, null, null); GUI.Label(r, Fit(r, t, st), st); }
    /// Test hook: rectangle, original, shown, style, size used.
    public static System.Action<Rect, string, string, GUIStyle, int> Probe;
    static readonly Dictionary<(string, int, int, int, Font), int> fits = new Dictionary<(string, int, int, int, Font), int>(); static readonly GUIContent fc = new GUIContent();
    static bool Fits(Rect r, string t, GUIStyle s) { fc.text = t; if (!s.wordWrap) return s.CalcSize(fc).x <= r.width + 4; return s.CalcHeight(fc, r.width) <= Mathf.Max(r.height, s.fontSize * 1.6f) + 4; }
    /// The text to draw. English is often longer than Portuguese: where the Portuguese fits its box and the English does not, the letters get smaller (down to 68%).
    static string Fit(Rect r, string t, GUIStyle s)
    {
        if (!Lang.En) { Probe?.Invoke(r, t, t, s, s.fontSize); return Quem.Fix(t); }
        var e = Lang.T(t); if (string.IsNullOrEmpty(e) || e == t || r.width < 8) { Probe?.Invoke(r, t, e, s, s.fontSize); return e; }
        var key = (e, (int)r.width, (int)r.height, s.fontSize, s.font); int size;
        if (!fits.TryGetValue(key, out size))
        {
            size = s.fontSize; if (!Fits(r, e, s) && Fits(r, t, s)) { int min = Mathf.CeilToInt(size * .68f); while (s.fontSize > min && !Fits(r, e, s)) s.fontSize--; size = s.fontSize; }
            if (fits.Count > 4000) fits.Clear(); fits[key] = size;
        }
        s.fontSize = size; Probe?.Invoke(r, t, e, s, size); return e;
    }
    public static void Shadow(Rect r, string t, GUIStyle s, Color c) { Text(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, s, new Color(0, 0, 0, .75f)); Text(r, t, s, c); }
    /// Thick outline, for text over the 3D picture.
    public static void Outline(Rect r, string t, GUIStyle s, Color c, Color edge, int size = 0, TextAnchor? a = null, float w = 2.5f) { var st = Tmp(s, size, a, edge); t = Lang.T(t); for (int i = 0; i < 8; i++) { float q = i * Mathf.PI / 4; GUI.Label(new Rect(r.x + Mathf.Cos(q) * w, r.y + Mathf.Sin(q) * w, r.width, r.height), t, st); } st.normal.textColor = c.gamma; GUI.Label(r, t, st); }
    static GUIStyle h3w; public static GUIStyle H3Style(Color c) { if (h3w == null) h3w = new GUIStyle(H3); h3w.normal.textColor = h3w.hover.textColor = c.gamma; return h3w; }
    /// Material icon by name (see fonts.google.com/icons), e.g. "build", "home", "save".
    public static void Icon(Rect r, string name, Color c, float size = 0) { string g; if (!icon.TryGetValue(name, out g)) { g = "?"; } ic.fontSize = Mathf.RoundToInt(size > 0 ? size : r.height * .8f); ic.normal.textColor = c.gamma; GUI.Label(r, g, ic); }

    // ---------- controls ----------
    /// True while something is drawn that lies under another window: no hover there.
    public static bool Blind; static readonly Dictionary<int, float> hov = new Dictionary<int, float>(); static int hotId, lastHot;
    /// 0..1 smooth hover amount for a rectangle. Silent on purpose: nested controls used to fight over the sound.
    public static float Hover(Rect r, bool enabled = true)
    {
        int id = Mathf.RoundToInt(r.x) * 73856093 ^ Mathf.RoundToInt(r.y) * 19349663 ^ Mathf.RoundToInt(r.width) * 83492791; bool on = enabled && !Blind && GUI.enabled && r.Contains(Event.current.mousePosition); float v; hov.TryGetValue(id, out v);
        if (Event.current.type == EventType.Repaint) { if (on) { hotId = id; lastHot = id; } else if (lastHot == id) lastHot = 0; v = Mathf.MoveTowards(v, on ? 1 : 0, Time.unscaledDeltaTime * 9); hov[id] = v; if (hov.Count > 900) hov.Clear(); } return v;
    }
    public static bool Button(Rect r, string t, bool primary = false, bool enabled = true, string iconName = null, int size = 0)
    {
        var e = GUI.enabled; GUI.enabled = e && enabled; float h = Hover(r, enabled); bool down = h > 0 && r.Contains(Event.current.mousePosition) && Input.GetMouseButton(0); var o = GUI.color; if (!GUI.enabled) GUI.color = new Color(1, 1, 1, .6f * o.a); var q = down ? new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2) : r;
        Slice(q, primary ? h > .5f ? "pink_h" : "pink" : down ? "btn_a" : h > .5f ? "btn_h" : "btn", 16, 47); int fs = size > 0 ? size : Mathf.RoundToInt(Mathf.Clamp(r.height * .44f, 17, 31)); if (iconName != null) { float iw = r.height * .62f; if (string.IsNullOrEmpty(t)) Icon(q, iconName, primary ? Color.white : Cream, r.height * .55f); else { Icon(new Rect(q.x + r.height * .22f, q.y, iw, q.height), iconName, primary ? Color.white : Pink, r.height * .52f); T(new Rect(q.x + iw + r.height * .32f, q.y, q.width - iw - r.height * .45f, q.height - 2), t, Btn, fs, TextAnchor.MiddleLeft); } }
        else T(new Rect(q.x + 8, q.y, q.width - 16, q.height - 2), t, Btn, fs); if (Pad.Active && enabled) Pad.Spot(r); bool b = GUI.Button(r, GUIContent.none, invis); GUI.enabled = e; GUI.color = o; if (b) Sfx.Play("click"); return b;
    }
    /// Invisible clickable area.
    public static bool Hit(Rect r, bool sound = true) { if (Pad.Active && !Blind) Pad.Spot(r); bool b = GUI.Button(r, GUIContent.none, invis); if (b && sound) Sfx.Play("click"); return b; }
    public static void Bar(Rect r, float v, Color c) { Rect(r, new Color(1, 1, 1, .14f)); float w = r.width * Mathf.Clamp01(v); if (w > 1) Rect(new Rect(r.x, r.y, w, r.height), c); }
    public static float Slider(Rect r, float v, float a, float b)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive, r); var ev = Event.current; float k = Mathf.InverseLerp(a, b, v); var hitr = new Rect(r.x - 14, r.y - 8, r.width + 28, r.height + 16);
        if (ev.type == EventType.MouseDown && hitr.Contains(ev.mousePosition) && GUI.enabled) { GUIUtility.hotControl = id; ev.Use(); k = Mathf.Clamp01((ev.mousePosition.x - r.x) / r.width); v = Mathf.Lerp(a, b, k); } else if (GUIUtility.hotControl == id) { if (ev.type == EventType.MouseUp) { GUIUtility.hotControl = 0; ev.Use(); } else if (ev.type == EventType.MouseDrag || ev.type == EventType.Repaint) { k = Mathf.Clamp01((ev.mousePosition.x - r.x) / r.width); v = Mathf.Lerp(a, b, k); if (ev.type == EventType.MouseDrag) ev.Use(); } }
        var t = new Rect(r.x, r.center.y - 2, r.width, 4); for (int i = 0; i <= 10; i++) Rect(new Rect(r.x + r.width * i / 10 - 1, r.center.y + 9, 1.5f, i % 5 == 0 ? 8 : 5), new Color(1, 1, 1, .28f)); Rect(t, new Color(1, 1, 1, .18f)); Rect(new Rect(t.x, t.y, t.width * k, 4), Pink); Chip(new Rect(r.x + r.width * k - 6, r.center.y - 13, 12, 26), Cream, 8); Rect(new Rect(r.x + r.width * k - 1, r.center.y - 8, 2, 16), Pink); return v;
    }
    public static bool Toggle(Rect r, bool v) { var t = new Rect(r.x, r.center.y - 14, 60, 28); float h = Hover(t); Slot(t, h > .5f); if (v) Rect(new Rect(t.x + 4, t.y + 4, 52, 20), new Color(Pink.r, Pink.g, Pink.b, .28f)); Chip(new Rect(v ? t.x + 32 : t.x + 4, t.y + 4, 24, 20), v ? Pink : Look.Now.muted * .8f, 8); return Hit(t) ? !v : v; }
    /// True while a text box has the keyboard: letters then belong to the box, not to the game.
    public static bool Typing { get { return TextBox.Active; } }
    public static string Field(Rect r, string v, int max = 40, string hint = null, bool secret = false, [System.Runtime.CompilerServices.CallerFilePath] string file = "", [System.Runtime.CompilerServices.CallerLineNumber] int line = 0) { Slice(r, "field", 0, 24); v = TextBox.Do(TextBox.Key(file, line, max), r, v, max, field, secret); if (string.IsNullOrEmpty(v) && hint != null) T(new Rect(r.x + 16, r.y, r.width - 20, r.height), hint, field, 0, null, Kit.Hex("8f866c")); return v; }
    public static int Tabs(Rect r, string[] names, int cur, string[] icons = null) { Slot(r); float w = (r.width - 12) / names.Length; for (int i = 0; i < names.Length; i++) { var q = new Rect(r.x + 6 + i * w, r.y + 6, w, r.height - 12); float h = Hover(q); if (i == cur) { Rect(q, new Color(1, 1, 1, .07f)); Rect(new Rect(q.x, q.yMax - 3, q.width, 3), Pink); } else if (h > 0) Rect(q, new Color(1, 1, 1, .05f * h)); if (icons != null) { float tw = Mathf.Min(Width(names[i], Btn) * .87f, w - 60); Icon(new Rect(q.center.x - tw / 2 - 26, q.y, 30, q.height), icons[i], i == cur ? Color.white : Pink, 25); T(new Rect(q.center.x - tw / 2 + 10, q.y, w, q.height - 2), names[i], Btn, 19, TextAnchor.MiddleLeft); } else T(q, names[i], Btn, 19); if (Hit(q)) cur = i; } return cur; }
    /// One of the small key caps used in hints.
    public static float Key(float x, float y, string k, float h = 32) { if (Pad.Active) { string pk = Pad.Cap(k); var pt = Pad.Tint(pk); if (pk != k) return PadKey(x, y, pk, h, pt); } k = Binds.Cap(k); bool mouse = k == "LMB" || k == "RMB" || k == "clique" || k == "clique dir."; string t = mouse ? "" : k; float w = mouse ? h : Mathf.Max(h, Width(k, Bold) * h * .026f + 18); var r = new Rect(x, y, w, h); Chip(r, new Color(1, 1, 1, .5f), 12); Chip(new Rect(r.x + 1.5f, r.y + 1.5f, w - 3, h - 3), Dark, 11); if (mouse) { Icon(r, "mouse", Cream, h * .74f); Rect(new Rect(k == "LMB" || k == "clique" ? r.x + h * .3f : r.center.x + 1, r.y + h * .2f, h * .17f, h * .2f), Pink); } else T(r, t, Bold, Mathf.RoundToInt(h * .55f), TextAnchor.MiddleCenter, Cream); return w; }
    /// The same hint as a button of the controller: round and coloured for A B X Y, a small bar for the others.
    static float PadKey(float x, float y, string t, float h, Color? c) { string lead = ""; if (t.StartsWith("segure ")) { lead = "segure"; t = t.Substring(7); c = Pad.Tint(t); } float x0 = x; if (lead != "") { T(new Rect(x, y, 90, h), lead, Bold, Mathf.RoundToInt(h * .5f), TextAnchor.MiddleLeft, Cream); x += Width(lead, Bold) * h * .022f + 6; } bool round = t.Length == 1; float w = round ? h : Mathf.Max(h * 1.3f, Width(t, Bold) * h * .024f + 14); var r = new Rect(x, y, w, h); if (round) { Img(r, "dot", c ?? UI.Dk(.21f, 1)); Img(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), "dot", (c ?? UI.Dk(.15f, 1)) * new Color(.8f, .8f, .8f, 1)); } else { Chip(r, new Color(1, 1, 1, .5f), 12); Chip(new Rect(r.x + 1.5f, r.y + 1.5f, w - 3, h - 3), UI.Dk(.15f, 1), 11); } T(r, t, Bold, Mathf.RoundToInt(h * .56f), TextAnchor.MiddleCenter, Color.white); return x - x0 + w; }
    public static void PadCap(Rect r, string t) { PadKey(r.x + (t.Length == 1 ? 14 : 0), r.y, t, r.height, t.Length == 1 && "ABXY".Contains(t) ? (t == "A" ? Kit.Hex("5fbf4f") : t == "B" ? Kit.Hex("d8483c") : t == "X" ? Kit.Hex("3f7fd6") : Kit.Hex("e0b02c")) : (Color?)null); }

    public static void ForgetPrompts() { prompts.Clear(); }
    public static float RealKey(float x, float y, string k, float h) { bool a = Pad.Active; Pad.Active = false; float w = Key(x, y, k, h); Pad.Active = a; return w; }

    struct Tok { public string key, text; public float w; } static readonly Dictionary<string, List<List<Tok>>> prompts = new Dictionary<string, List<List<Tok>>>();
    /// Hint line(s) with "[E] do this" turned into key caps, centred on cx. Returns height used.
    public static float Prompt(float cx, float y, string s, int size = 23, bool back = true)
    {
        List<List<Tok>> L; if (!prompts.TryGetValue(s, out L)) { if (prompts.Count > 300) prompts.Clear(); L = new List<List<Tok>>(); foreach (var line in Lang.T(s).Split('\n')) { var l = new List<Tok>(); int i = 0; while (i < line.Length) { int a = line.IndexOf('[', i), b = a < 0 ? -1 : line.IndexOf(']', a); if (a < 0 || b < 0 || b - a > 18) { l.Add(new Tok { text = line.Substring(i) }); break; } if (a > i) l.Add(new Tok { text = line.Substring(i, a - i) }); l.Add(new Tok { key = line.Substring(a + 1, b - a - 1) }); i = b + 1; } for (int k = 0; k < l.Count; k++) { var t = l[k]; t.w = t.key != null ? Mathf.Max(30, (t.key == "LMB" || t.key == "RMB" ? 12 : Width(t.key, Bold) * .78f) + 18) + 8 : Width(t.text, Tmp(Center, size, null, null)); l[k] = t; } L.Add(l); } prompts[s] = L; }
        float mw = 0; foreach (var l in L) { float w = 0; foreach (var t in l) w += t.w; mw = Mathf.Max(mw, w); } float lh = size * 1.62f, H = L.Count * lh + 16; if (back) Soft(new Rect(cx - mw / 2 - 24, y, mw + 48, H), .92f); float yy = y + 8; foreach (var l in L) { float w = 0; foreach (var t in l) w += t.w; float x = cx - w / 2; foreach (var t in l) { if (t.key != null) Key(x + 2, yy + (lh - 32) / 2, t.key, 30); else T(new Rect(x, yy - 1, t.w + 40, lh), t.text, Center, size, TextAnchor.MiddleLeft); x += t.w; } yy += lh; } return H;
    }
    public static bool Close(Rect panel) { return Button(new Rect(panel.xMax - 66, panel.y + 18, 46, 46), "", false, true, "close"); }
    /// Smooth 0..1 opening animation for a screen: pass Time.unscaledTime at opening.
    public static float Pop(float since, float dur = .28f) { float k = Mathf.Clamp01((Time.unscaledTime - since) / dur); k = 1 - k; return 1 - k * k * k; }
}
