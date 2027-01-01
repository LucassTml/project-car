using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The customization screen: the real car, a camera that turns around it, categories at the right, the bill at the bottom. Nothing is paid before "Aplicar"; closing puts everything back.
public partial class CustomPanel : IPanel, IEscape
{
    readonly Car car; readonly Style from; Style w; readonly List<string> undo = new List<string>(), redo = new List<string>(); string lastKey = ""; int serial; float lastT; Camera cam; readonly Camera old; bool done; static int tab; Vector2 scroll; float inner = 900; readonly float t0 = Time.unscaledTime; string pick = ""; bool dragging, moved; Vector2 downAt, lastAt; int sel = -1; Stamp brush; int kind; string words = "Kawaii"; int font; string dname = ""; bool copying; List<Style.Line> bill = new List<Style.Line>(); float total;
    public float yaw = 145, pitch = 12, dist = 4.6f; float vy, vp, vd; bool inside; float iy, ip; Vector3 look; public static CustomPanel Now; string warn;
    public static string Block(Car c) { if (!c) return "vazia"; if (c.owned) return c.Rolling ? "espere o carro parar" : null; if (CustomJobs.Wants(c)) return null; return Minis.IsLoan(c) || c.job != null ? "pintar carro de cliente, só se ela pedir" : "este carro não é seu"; }
    public static void Open(Car c) { var b = Block(c); if (b != null) { Game.I.Say(char.ToUpper(b[0]) + b.Substring(1) + ".", UI.Yellow); return; } if (Game.I.player.car == c) Game.I.player.Leave(); Game.I.Open(new CustomPanel(c)); }
    CustomPanel(Car c)
    {
        car = c; from = c.FullLook(); w = from.Clone(); old = Game.I.player.cam; Now = this; cam = new GameObject("CustomCam").AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 220; cam.fieldOfView = 50; cam.cullingMask = old.cullingMask; Gfx.Setup(cam); old.enabled = false; float s = Mathf.Max(c.def.len, 2.2f); dist = Mathf.Min(s * 1.05f + (c.Moto ? .6f : .3f), 4.9f); vy = yaw = c.transform.eulerAngles.y + 145; vp = pitch; vd = dist; look = Centre; if (Creative.On) c.StyleSettle(); Recount(); StoryBus.Fire("booth_open"); Aim(1);
    }
    Vector3 Centre { get { return car.transform.position + Vector3.up * (car.def.hgt * .42f); } }
    public void OnClose() { Now = null; Wrap.Select = -1; if (!done && car) car.SetLook(from); if (cam) UnityEngine.Object.Destroy(cam.gameObject); if (old) old.enabled = true; }
    public bool OnEscape() { if (sel >= 0 || brush != null) { sel = -1; brush = null; Show(); return true; } if (pick != "") { pick = ""; return true; } return false; }

    // ---------------- changes
    public Style Look { get { return w; } }
    void Mark(string key) { if (key == lastKey && Time.unscaledTime - lastT < .7f) { lastT = Time.unscaledTime; return; } lastKey = key; lastT = Time.unscaledTime; undo.Add(w.Text); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); }
    public void Set(string key, string v) { if (w[key] == v) return; Mark(key); w[key] = v; if (key == "adesivo" && v == "") w["itlay"] = ""; if (key == "fx" && v != "" && w["faixa"] == "" && car.Look("faixa") != null) w["faixa"] = "-"; Show(); }
    void Show() { Wrap.Select = Sticking ? sel : -1; car.SetLook(w); Recount(); }
    void Recount() { bill = Style.Bill(from, w); total = Free ? 0 : bill.Sum(b => b.price); }
    bool Free { get { return Creative.On || CustomJobs.Wants(car); } } public float Total { get { return bill.Sum(b => b.price); } }
    public void Undo() { if (undo.Count == 0) return; redo.Add(w.Text); w.Text = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1); lastKey = ""; sel = -1; Show(); } void Redo() { if (redo.Count == 0) return; undo.Add(w.Text); w.Text = redo[redo.Count - 1]; redo.RemoveAt(redo.Count - 1); lastKey = ""; sel = -1; Show(); }
    public void Wear(Style s) { Mark("wear" + ++serial); var n = s.For(car); w = n; if (w["col"] == "") w["col"] = from["col"]; sel = -1; Show(); }
    /// Pays and keeps the look. True when it worked.
    public bool Apply(bool show = true)
    {
        if (bill.Count == 0) { Game.I.Close(); return true; } if (CustomJobs.Wants(car)) { var b = CustomJobs.Budget(car); if (b > 0 && Total > b) { warn = "O orçamento da cliente é de " + Game.Brl(b) + "."; Sfx.Play("error"); return false; } } else if (!Game.I.Pay(total, "Cabine: " + car.def.name)) return false;
        bool paint = bill.Any(b => b.paint) || Wrap.Needed(w); done = true; Wrap.Select = -1; if (w.stamps.Count >= 5 && from.stamps.Count < w.stamps.Count) StoryBus.Fire("feat:adesivo5", 1); car.SetLook(w); var c = car; var f = from; var to = w; Game.I.Close(); StoryBus.Fire("booth_done:" + c.def.id, total); CustomJobs.Check(c); if (show && paint && Booth.InPaint(c.transform.position)) PaintShow.Play(c, f, to); else { Sfx.Play("coin", .7f); Game.I.Say(c.def.name + " de cara nova!", UI.Green); } return true;
    }

    // ---------------- camera
    void Aim(float k)
    {
        if (!cam || !car) return; inside = tab == 6 && !car.Moto; vy = Mathf.LerpAngle(vy, yaw, k); vp = Mathf.Lerp(vp, pitch, k); vd = Mathf.Lerp(vd, dist, k); float a = Screen.width / (float)Screen.height, shift = .30f;
        if (inside) { var s = car.body.seat; var p = car.transform.TransformPoint(new Vector3(0, s.y + (car.def.kind == Kind.Van ? .70f : .60f), s.z - .34f)); cam.transform.SetPositionAndRotation(p, car.transform.rotation * Quaternion.Euler(16 + ip, iy, 0)); cam.fieldOfView = 66; cam.nearClipPlane = .03f; }
        else
        {
            look = Vector3.Lerp(look, Centre, k); var q = Quaternion.Euler(vp, vy, 0); var dr = q * Vector3.back; float d = vd; if (Booth.InPaint(car.transform.position)) { var o = look; for (int ax = 0; ax < 3; ax++) { float lo = ax == 0 ? -8.0f : ax == 1 ? .22f : 35.65f, hi = ax == 0 ? -.75f : ax == 1 ? 3.75f : 45.5f; if (dr[ax] > .001f) d = Mathf.Min(d, (hi - o[ax]) / dr[ax]); else if (dr[ax] < -.001f) d = Mathf.Min(d, (lo - o[ax]) / dr[ax]); } } else if (dr.y < 0) d = Mathf.Min(d, (car.transform.position.y + .2f - look.y) / dr.y);
            cam.transform.SetPositionAndRotation(look + dr * d, q); cam.fieldOfView = 50 + Mathf.Clamp((vd - d) * 9, 0, 22); cam.nearClipPlane = .05f;
        }
        var m = Matrix4x4.Perspective(cam.fieldOfView, a, cam.nearClipPlane, cam.farClipPlane); m[0, 2] = shift; cam.projectionMatrix = m;
    }
    /// Test and pictures: puts the camera somewhere at once.
    public void View(float y, float p, float d, int t = -1) { if (t >= 0) { tab = t; scroll = Vector2.zero; } yaw = vy = car.transform.eulerAngles.y + y; pitch = vp = p; dist = vd = d; Aim(1); }
    BodyRay.Hit Pointed(out Vector3 local) { var r = cam.ScreenPointToRay(Input.mousePosition); var t = car.Moto ? car.lean : car.transform; var h = BodyRay.Of(car.def).Cast(t.InverseTransformPoint(r.origin), t.InverseTransformDirection(r.direction), 1); local = h.p; return h; }
    static readonly Rect Side = new Rect(1262, 24, 634, 1032);
    bool held;
    /// Test: glue something at a place of the body.
    public void Stick(Stamp s, Vector3 from_, Vector3 dir) { var h = BodyRay.Of(car.def).Cast(from_, dir, 1); if (!h.ok) return; brush = s; Stick(h, h.p); }

    // ---------------- the screen
    public void Draw()
    {
        if (!car) { Game.I.Close(); return; } if (Event.current.type == EventType.Repaint) Aim(1 - Mathf.Exp(-Time.unscaledDeltaTime * 9)); float k = UI.Pop(t0); if (Event.current.type != EventType.Repaint && k < .5f) return; GUI.color = new Color(1, 1, 1, k);
        // title
        UI.Soft(new Rect(24, 24, 640, 88)); UI.Icon(new Rect(44, 40, 50, 54), "format_paint", UI.Pink, 40); UI.T(new Rect(112, 30, 540, 46), "CABINE DE PINTURA", UI.H2, 32, TextAnchor.MiddleLeft); UI.T(new Rect(112, 70, 540, 32), car.def.name + (Style.NameOf(car.Paint) != "" ? "   •   " + Style.NameOf(car.Paint) : ""), UI.Label, 20, TextAnchor.MiddleLeft, UI.Cream);
        string brief = CustomJobs.Brief(car); if (brief != null) { float h = UI.Height(brief, UI.Label, 560) * .92f + 58; UI.Soft(new Rect(24, 124, 640, h)); UI.T(new Rect(48, 134, 500, 30), "O PEDIDO", UI.Bold, 18, TextAnchor.MiddleLeft, UI.Pink); UI.T(new Rect(48, 164, 592, h - 48), brief, UI.Label, 20, TextAnchor.UpperLeft); }
        Bottom(); UI.Panel(Side); float x = Side.x + 24, wd = Side.width - 48; for (int i = 0; i < 8; i++) { var q = new Rect(x + i * wd / 8, Side.y + 20, wd / 8 - 6, 62); float h = UI.Hover(q); UI.Slot(q, i == tab || h > .5f); if (i == tab) UI.Rect(new Rect(q.x + 6, q.yMax - 5, q.width - 12, 3), UI.Pink); UI.Icon(new Rect(q.x, q.y + 4, q.width, 50), Style.CatIcons[i], i == tab ? UI.Pink : UI.Cream, 32); if (UI.Hit(q)) { tab = i; scroll = Vector2.zero; pick = ""; sel = -1; brush = null; copying = false; Show(); } } UI.T(new Rect(x, Side.y + 90, wd, 48), Style.Cats[tab], UI.H2, 32, TextAnchor.MiddleLeft);
        var v = new Rect(x - 6, Side.y + 142, wd + 14, Side.height - 166); scroll = GUI.BeginScrollView(v, scroll, new Rect(0, 0, wd - 14, inner)); float y = 0; if (tab == 7) Mine(ref y, wd - 18); else { if (tab == 2) Stickers(ref y, wd - 18); int id = 0; foreach (var o in Style.All) { if (o.cat != Style.Cats[tab] || !o.fits(car) || !w.Open(o) || o.key == "c.seg" && !BodyRay.Of(car.def).twoTone) continue; Option(o, ref y, wd - 18, id++); } if (tab == 5 && !car.Moto) { UI.T(new Rect(0, y, wd - 18, 30), "Dica: apague a luz do dia com paciência. O neon agradece.", UI.Hand, 21, TextAnchor.MiddleLeft, new Color(1, 1, 1, .55f)); y += 40; } } inner = y + 10; GUI.EndScrollView(); GUI.color = Color.white; if (ComputerPanel.TestMouse) { Event.current.mousePosition = ComputerPanel.TestAt; GUIUtility.hotControl = 0; } Mouse();
    }
    void Bottom()
    {
        var r = new Rect(24, 912, 1214, 144); UI.Panel(r); if (UI.Button(new Rect(r.x + 24, r.y + 22, 52, 46), "", false, undo.Count > 0, "undo")) Undo(); if (UI.Button(new Rect(r.x + 82, r.y + 22, 52, 46), "", false, redo.Count > 0, "redo")) Redo(); if (UI.Button(new Rect(r.x + 24, r.y + 76, 110, 46), "Sortear", false, true, "casino", 17)) Wear(Style.Dice(car));
        string t = bill.Count == 0 ? "Nada mudou ainda." : string.Join("  •  ", bill.OrderByDescending(b => b.price).Take(5).Select(b => b.name + (b.price > 0 ? " <color=#ffd84d>" + b.price.ToString("N0", Pt) + "</color>" : ""))) + (bill.Count > 5 ? "  •  e mais " + (bill.Count - 5) : ""); UI.T(new Rect(r.x + 156, r.y + 18, 610, 74), t, UI.Label, 18, TextAnchor.UpperLeft); UI.T(new Rect(r.x + 156, r.y + 96, 610, 30), warn ?? (tab == 2 ? brush != null ? "Leve o mouse até o carro e clique para colar." : sel >= 0 ? Tips : "Clique num adesivo para mexer nele. Arraste para mudar de lugar." : "Arraste para girar, role para chegar perto."), UI.Small, 17, TextAnchor.MiddleLeft, warn != null ? UI.Yellow : new Color(1, 1, 1, .6f));
        float b0 = CustomJobs.Wants(car) ? CustomJobs.Budget(car) : 0; bool over = b0 > 0 && Total > b0; UI.T(new Rect(r.x + 780, r.y + 14, 410, 46), Creative.On ? "Tudo liberado" : b0 > 0 ? Total.ToString("N0", Pt) + " de " + b0.ToString("N0", Pt) : Game.Brl(total), UI.H2, 34, TextAnchor.MiddleRight, over || !Creative.On && b0 <= 0 && Game.I.money < total ? UI.Red : UI.Yellow);
        if (UI.Button(new Rect(r.x + 780, r.y + 70, 176, 52), "Cancelar", false, true, "close", 20)) { Game.I.Close(); return; } if (UI.Button(new Rect(r.x + 966, r.y + 70, 224, 52), bill.Count == 0 ? "Fechar" : "Aplicar", true, true, "check", 22)) { warn = null; Apply(); }
    }
    static readonly System.Globalization.CultureInfo Pt = new System.Globalization.CultureInfo("pt-BR");
    void Head(string t, string right, ref float y, float wd) { UI.T(new Rect(0, y, wd, 32), t, UI.H3, 21, TextAnchor.MiddleLeft); if (right != null) UI.T(new Rect(0, y, wd, 32), right, UI.Label, 18, TextAnchor.MiddleRight, UI.Yellow); y += 35; }
    static string Pr(float p) { return p <= 0 || Creative.On ? null : "R$ " + p.ToString("N0", Pt); }
    void Option(Style.Opt o, ref float y, float wd, int id)
    {
        string v = w[o.key]; switch (o.kind)
        {
            case 'l': { Head(o.name, null, ref y, wd); int n = 0; string note = null; foreach (var q in o.vals) { var r = new Rect(n % 2 * (wd / 2 + 3), y + n / 2 * 50, wd / 2 - 3, 46); bool on = v == q.v || v == "-" && q.v == ""; float h = UI.Hover(r); UI.Slot(r, on || h > .5f); if (on) UI.Rect(new Rect(r.x + 4, r.y + 8, 3, r.height - 16), UI.Pink); float pr = Style.PriceOf(o.key, q.v); string ps = q.v == "" || Creative.On ? null : pr > 0 ? pr.ToString("N0", Pt) : null; UI.T(new Rect(r.x + 14, r.y, r.width - (ps != null ? 78 : 20), r.height), q.name, UI.Bold, 17, TextAnchor.MiddleLeft, on ? Color.white : UI.Cream); if (ps != null) UI.T(new Rect(r.xMax - 70, r.y, 60, r.height), ps, UI.Label, 16, TextAnchor.MiddleRight, UI.Yellow); if (h > .5f && q.note != "") note = q.note; if (on && note == null && q.note != "") note = q.note; if (UI.Hit(r)) Set(o.key, q.v == "" && car.LookGlobal(o.key) ? "-" : q.v); n++; } y += (n + 1) / 2 * 50 + 2; if (o.vals.Any(q => q.note != "")) { UI.T(new Rect(4, y, wd - 8, 28), note ?? "", UI.Hand, 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, .7f)); y += 32; } else y += 8; break; }
            case 'c': Colour(o, ref y, wd); break;
            case 's': { float f = w.F(o.key, o.def); string tx = o.unit == "cm" ? (f * 100).ToString("+0.0;-0.0;0") + " cm" : o.unit == "°" ? f.ToString("0.0") + "°" : o.unit == "m" ? (f * 100).ToString("0") + " cm" : o.unit == "x" ? (f * 100).ToString("0") + "%" : (f * 100).ToString("0") + "%"; Head(o.name, tx + (o.price > 0 && v == "" ? "     " + Pr(o.price) : ""), ref y, wd); float g = UI.Slider(new Rect(12, y, wd - (v != "" ? 76 : 24), 34), f, o.a, o.b); if (v != "" && UI.Button(new Rect(wd - 46, y - 2, 42, 38), "", false, true, "restart_alt")) Set(o.key, ""); else if (Mathf.Abs(g - f) > (o.b - o.a) * .002f) { Mark(o.key); w.F_(o.key, g); Show(); } y += 46; break; }
            case 't': { Head(o.name, Pr(Style.PriceOf(o.key, "x")), ref y, wd); var n = UI.Field(new Rect(0, y, wd, 46), v, (int)o.b, o.note == "" ? "Escreva aqui" : o.note, false, "cabine", 100 + id + tab * 40); if (n != v) Set(o.key, n); y += 56; LooseBtn(o, ref y, wd); break; }
            case 'g': { Head(o.name, Pr(o.price), ref y, wd); var ids = Girls; const int C = 8; float s = wd / C; for (int i = 0; i <= ids.Count; i++) { var r = new Rect(i % C * s, y + i / C * s, s - 5, s - 5); string g = i == 0 ? "" : ids[i - 1]; bool on = v == g; UI.Slot(r, on || UI.Hover(r) > .5f); if (i == 0) UI.Icon(r, "block", new Color(1, 1, 1, .4f), 26); else { var p = Girl.ChibiFace(g, "happy"); if (p) UI.Img(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), p); } if (on) UI.Rect(new Rect(r.x + 6, r.yMax - 5, r.width - 12, 3), UI.Pink); if (UI.Hit(r)) Set(o.key, g); } y += (ids.Count + C) / C * s + 10; LooseBtn(o, ref y, wd); break; }
        }
    }
    static List<string> girls; static List<string> Girls { get { return girls ?? (girls = Girl.Names.Keys.Where(g => !g.StartsWith("ped") && g != "tiao" && g != "vo" && g != "kenji" && Girl.Exists(g)).ToList()); } }
    static readonly string[] Quick = { "f6f4ee", "17171a", "c9302c", "ff6fa8", "f07818", "f2c23a", "2f7d4f", "38b0c8", "2c5fb0", "8a5ad0", "8a4a22", "c9ccd0" };
    void Colour(Style.Opt o, ref float y, float wd)
    {
        string v = w[o.key]; float pr = o.kind == 'c' ? Style.PriceOf(o.key, "x") : 0; Head(o.name, Pr(pr), ref y, wd); bool can = o.key != "col" && o.need == null, op = pick == o.key; float s = 38, gap = (wd - 50 - s * 12) / 12; int n = 0; var L = op ? Style.Factory.Select(f => f.Substring(0, 6)).ToArray() : Quick; if (can) { var r = new Rect(0, y, s, s); UI.Slot(r, v == "" || UI.Hover(r) > .5f); UI.Icon(r, "block", new Color(1, 1, 1, .45f), 22); if (UI.Hit(r)) Set(o.key, ""); }
        float x0 = can ? s + gap : 0; foreach (var c in L) { if (!op && n >= (can ? 11 : 12)) break; var r = new Rect((can && n < 11 ? x0 + n * (s + gap) : can ? (n - 11) % 12 * (s + gap) : n % 12 * (s + gap)), y + (can ? n < 11 ? 0 : 1 + (n - 11) / 12 : n / 12) * (s + 6), s, s); bool on = v == c; UI.Chip(r, on ? Color.white : new Color(1, 1, 1, .18f + .5f * UI.Hover(r)), 10); UI.Chip(new Rect(r.x + 3, r.y + 3, s - 6, s - 6), Kit.Hex(c), 8); if (UI.Hit(r)) Set(o.key, c); n++; }
        var b = new Rect(wd - 40, y, 40, s); float hb = UI.Hover(b); UI.Slot(b, op || hb > .5f); if (v != "") UI.Chip(new Rect(b.x + 5, b.y + 5, 30, 28), Kit.Hex(v), 7); UI.Icon(b, op ? "expand_less" : "tune", v == "" ? UI.Cream : new Color(1, 1, 1, .95f), 24); if (UI.Hit(b)) pick = op ? "" : o.key; int rows = can ? n <= 11 ? 1 : 2 + (n - 12) / 12 : (n + 11) / 12; y += rows * (s + 6) + 6; if (!op) { y += 4; return; }
        if (o.key == "col" && Style.NameOf(Kit.Hex(v == "" ? "ffffff" : v)) != "") { UI.T(new Rect(4, y - 4, wd, 26), Style.NameOf(Kit.Hex(v)), UI.Hand, 21, TextAnchor.MiddleLeft, UI.Pink); y += 26; } Hsv(o.key, v == "" ? "ff6fa8" : v, ref y, wd, c => Set(o.key, c));
    }
    string hsvKey = ""; float hh, hs, hv; string hsvHex = "";
    void Hsv(string key, string hex, ref float y, float wd, Action<string> set)
    {
        if (hsvKey != key || hsvHex != hex) { hsvKey = key; hsvHex = hex; float a, b, c; Color.RGBToHSV(Kit.Hex(hex), out a, out b, out c); if (b > .01f && c > .01f) hh = a; hs = b; hv = c; } var bar = new[] { Kit.Tex("hsv_h", 128, 2, (u, q) => Color.HSVToRGB(u * .999f, .8f, 1)), null, null }; string[] nm = { "Tom", "Força", "Luz" }; float[] val = { hh, hs, hv }; bool ch = false; for (int i = 0; i < 3; i++) { UI.T(new Rect(4, y, 80, 32), nm[i], UI.Bold, 17, TextAnchor.MiddleLeft); var r = new Rect(90, y + 9, wd - 108, 14); if (i == 0) UI.Img(r, bar[0]); else for (int j = 0; j < 24; j++) UI.Rect(new Rect(r.x + j * r.width / 24, r.y, r.width / 24 + 1, r.height), i == 1 ? Color.HSVToRGB(hh, j / 23f, Mathf.Max(.25f, hv)) : Color.HSVToRGB(hh, hs, j / 23f)); float f = UI.Slider(new Rect(90, y, wd - 108, 32), val[i], 0, i == 0 ? .999f : 1); if (Mathf.Abs(f - val[i]) > .001f) { val[i] = f; ch = true; } y += 40; }
        if (ch) { hh = val[0]; hs = val[1]; hv = val[2]; hsvHex = ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(hh, hs, hv)).ToLower(); set(hsvHex); } y += 8;
    }
    bool Tog(string t, bool v, ref float y) { UI.T(new Rect(76, y, 400, 36), t, UI.Label, 19, TextAnchor.MiddleLeft); bool n = UI.Toggle(new Rect(4, y, 64, 36), v); y += 42; return n != v; }
    void StampCol(string t, string v, string key, ref float y, float wd, Action<string> set) { Head(t, null, ref y, wd); float s = 38, g = (wd - 50 - s * 12) / 12; for (int i = 0; i < 12; i++) { var r = new Rect(i * (s + g), y, s, s); UI.Chip(r, v == Quick[i] ? Color.white : new Color(1, 1, 1, .18f + .5f * UI.Hover(r)), 10); UI.Chip(new Rect(r.x + 3, r.y + 3, s - 6, s - 6), Kit.Hex(Quick[i]), 8); if (UI.Hit(r)) { Mark(key + ++serial); set(Quick[i]); Show(); } } var b = new Rect(wd - 40, y, 40, s); bool op = pick == key; UI.Slot(b, op || UI.Hover(b) > .5f); UI.Icon(b, op ? "expand_less" : "tune", UI.Cream, 24); if (UI.Hit(b)) pick = op ? "" : key; y += s + 12; if (op) Hsv(key + sel, v, ref y, wd, c => { Mark(key); set(c); Show(); }); }
    void Mine(ref float y, float wd)
    {
        UI.T(new Rect(0, y, wd, 30), "Guardar o visual que está no carro", UI.Bold, 18, TextAnchor.MiddleLeft); y += 34; dname = UI.Field(new Rect(0, y, wd - 150, 48), dname, 22, "Dê um nome", false, "cabine", 61); if (UI.Button(new Rect(wd - 142, y, 142, 48), "Guardar", true, dname.Trim() != "" && Booth.Designs.Count < 24, "save", 18)) { Keep(dname.Trim()); dname = ""; } y += 66; if (Booth.Designs.Count == 0) { UI.T(new Rect(0, y, wd, 60), "Nenhum visual guardado ainda. O primeiro costuma ser rosa.", UI.Hand, 23, TextAnchor.UpperLeft, new Color(1, 1, 1, .6f)); y += 70; }
        for (int i = 0; i < Booth.Designs.Count; i++) { var r = new Rect(0, y, wd, 60); UI.Slot(r); var s = Swatch(i); for (int j = 0; j < 3; j++) UI.Chip(new Rect(r.x + 12 + j * 20, r.y + 14, 30, 32), s[j], 8); UI.T(new Rect(r.x + 100, r.y, wd - 270, 60), Booth.DesignNames[i], UI.H3, 21, TextAnchor.MiddleLeft); if (UI.Button(new Rect(r.xMax - 164, r.y + 8, 104, 44), "Vestir", false, true, null, 18)) Wear(new Style(Booth.Designs[i])); if (UI.Button(new Rect(r.xMax - 54, r.y + 8, 46, 44), "", false, true, "delete")) { Booth.Designs.RemoveAt(i); Booth.DesignNames.RemoveAt(i); sw.Clear(); break; } y += 66; }
        if (!car.owned) return; y += 8; Head("Copiar para outro carro seu", null, ref y, wd); var L = Car.All.Where(c => c && c.owned && c != car).ToList(); if (L.Count == 0) { UI.T(new Rect(0, y, wd, 34), "Só há este carro na garagem.", UI.Small, 18, TextAnchor.MiddleLeft, new Color(1, 1, 1, .6f)); y += 40; } foreach (var c in L) { var n = w.For(c); if (n["col"] == "") n["col"] = w["col"]; float p = Creative.On ? 0 : Style.Bill(c.FullLook(), n).Sum(b => b.price); var r = new Rect(0, y, wd, 52); UI.Slot(r); UI.Chip(new Rect(12, y + 12, 28, 28), c.Paint, 8); UI.T(new Rect(54, y, wd - 250, 52), c.def.name, UI.Bold, 18, TextAnchor.MiddleLeft); if (UI.Button(new Rect(wd - 186, y + 5, 178, 42), p > 0 ? Pr(p) : "Copiar", false, p <= 0 || Game.I.money >= p, "content_copy", 17)) { if (p <= 0 || Game.I.Pay(p, "Cabine: " + c.def.name)) { c.SetLook(n); Sfx.Play("coin", .7f); warn = c.def.name + " agora está igual."; } } y += 58; }
    }
    static readonly Dictionary<int, Color[]> sw = new Dictionary<int, Color[]>(); static Color[] Swatch(int i) { Color[] c; if (sw.TryGetValue(i, out c)) return c; var s = new Style(Booth.Designs[i]); string b = s["c.f1"] != "" ? s["c.f1"] : s["c.two"] != "" ? s["c.two"] : s["c.teto"] != "" ? s["c.teto"] : s["col"]; string d = s["c.roda"] != "" ? s["c.roda"] : s["neon"] != "" ? s["neon"] : "c9ccd0"; return sw[i] = new[] { s.C("col", "ffffff"), Kit.Hex(b == "" ? "ffffff" : b), Kit.Hex(d) }; }
    public void Keep(string name) { Booth.Designs.Add(w.Text); Booth.DesignNames.Add(name.Replace('\n', ' ')); sw.Clear(); Sfx.Play("coin", .6f); warn = "Guardado: " + name + "."; }
}

/// A short scene after paying: paper over the windows, mist, the robot on one side, Hana on the other, warm lamps. Any click ends it.
public class PaintShow : MonoBehaviour, IPanel
{
    Car car; Style from, to; float t; Camera cam, old; Girl hana; ParticleSystem mist, mist2; Material paper; readonly List<KeyValuePair<Renderer, Material>> glass = new List<KeyValuePair<Renderer, Material>>(); bool swapped, over; string line = ""; float snd; public const float Long = 10.5f; Vector3 lampHome; Transform hand, gun;
    public static void Play(Car c, Style a, Style b) { var s = new GameObject("PaintShow").AddComponent<PaintShow>(); s.car = c; s.from = a; s.to = b; s.Begin(); Game.I.Open(s); }
    void Begin()
    {
        old = Game.I.player.cam; cam = new GameObject("ShowCam").AddComponent<Camera>(); cam.nearClipPlane = .08f; cam.farClipPlane = 200; cam.fieldOfView = 48; cam.cullingMask = old.cullingMask; Gfx.Setup(cam); old.enabled = false; car.SetLook(from); paper = Kit.NewMat(Kit.Hex("d8b57c"), .05f, 0, null, .2f); foreach (var r in car.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == car.body.glass) { glass.Add(new KeyValuePair<Renderer, Material>(r, r.sharedMaterial)); r.sharedMaterial = paper; }
        var col = to.C("col", "ff8fc0"); mist = Mist(col); mist2 = Mist(col); hana = Girl.Spawn("hana", null, car.transform.TransformPoint(new Vector3(car.def.wid / 2 + .75f, 0, car.def.len * .3f)), car.transform.eulerAngles.y - 90, global::Pose.Point); if (hana) { hana.lookAtPlayer = false; var rg = hana.GetComponentInChildren<GirlRig>(); int hb = rg ? Array.IndexOf(rg.boneNames, "rightHand") : -1; if (hb >= 0) { hand = rg.bones[hb]; gun = Booth.SprayGun(null, hand.position, Vector3.zero, "ff6fa8"); } } lampHome = Booth.Lamps_ ? Booth.Lamps_.position : Vector3.zero; Update();
    }
    static ParticleSystem Mist(Color c) { c = Color.Lerp(c, Color.white, .25f); c.a = .42f; var p = Fx.PS(null, Vector3.zero, false, c, .16f, 7, 1.3f, 2.0f, -.02f, 0, 16); p.transform.localScale = Vector3.one; return p; }
    void Update()
    {
        if (over || !car) return; t += Time.deltaTime; if (In.GetKeyDown(KeyCode.E) || In.GetKeyDown(KeyCode.Space) || In.GetMouseButtonDown(0) && t > .4f) { Game.I.Close(); return; } if (t > Long) { Game.I.Close(); return; } var c = car.transform; float L = car.def.len, W = car.def.wid / 2, sp = Mathf.Clamp01((t - 1.4f) / 5.4f), dry = Mathf.Clamp01((t - 7) / 1.0f); bool on = t > 1.4f && t < 6.8f;
        line = t < 1.4f ? "Papel, fita e um pouco de fé" : t < 6.8f ? "Tinta" : "Secando"; float z = L * .5f * Mathf.Cos(sp * Mathf.PI * 3) * 1.05f, zh = -z; float y = .55f + .3f * Mathf.Sin(sp * 19);
        if (hana) { hana.transform.position = c.TransformPoint(new Vector3(W + .82f, 0, zh)); hana.transform.rotation = Quaternion.Euler(0, c.eulerAngles.y - 90, 0); hana.pose = t < 1.4f ? global::Pose.Work : t < 6.8f ? global::Pose.Point : global::Pose.HandsOnHips; }
        if (Booth.Arm) { var a = Booth.Arm.position; a.z = Mathf.Clamp(c.position.z + z, 38, 43.5f); Booth.Arm.position = Vector3.Lerp(Booth.Arm.position, a, .2f); Booth.Pose(on ? 1 : Mathf.Max(0, 1 - dry), t); if (Booth.Gun) { mist.transform.position = Booth.Gun.position; mist.transform.rotation = Quaternion.LookRotation(c.TransformPoint(new Vector3(-W * .6f, .6f, z)) - Booth.Gun.position) * Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(90, 0, 0); } }
        if (gun && hand) { gun.position = hand.position + Vector3.up * .05f; gun.rotation = Quaternion.LookRotation(gun.position - c.TransformPoint(new Vector3(0, y, zh))); } mist2.transform.position = gun ? gun.position - gun.forward * .12f : c.TransformPoint(new Vector3(W + .45f, 1.02f, zh)); mist2.transform.rotation = Quaternion.LookRotation(c.TransformPoint(new Vector3(0, y, zh)) - mist2.transform.position); foreach (var m in new[] { mist, mist2 }) { var e = m.emission; e.rateOverTime = on ? 120 : 0; } if (on && (snd -= Time.deltaTime) < 0) { snd = .9f; Sfx.At("throw", c.position, .25f, 1.7f); }
        // the colour comes with the mist, the rest when it is thickest
        if (on && !swapped) { var a = from.C("col", "ffffff"); var b = to.C("col", "ffffff"); car.Paint = Color.Lerp(a, b, Mathf.SmoothStep(0, 1, sp * 1.7f)); if (sp > .62f) { swapped = true; car.SetLook(to); foreach (var g in glass) if (g.Key) g.Key.sharedMaterial = paper; } }
        if (Booth.Lamps_) Booth.Lamps_.position = Vector3.Lerp(lampHome, new Vector3(Mathf.Min(lampHome.x, c.position.x + W + 1.25f), lampHome.y, c.position.z), Mathf.SmoothStep(0, 1, dry)); Booth.Heater(dry * (t > Long - .8f ? (Long - t) / .8f : 1)); if (t > 8.4f && glass.Count > 0) { Peel(); Sfx.At("paper", c.position, .9f); }
        float yaw = c.eulerAngles.y + 215 - t * 9, d = Mathf.Max(3.5f, L * .82f); var q = Quaternion.Euler(16, yaw, 0); var o = c.position + Vector3.up * .75f; var pos = o + q * Vector3.back * d; if (Booth.InPaint(c.position)) { pos.x = Mathf.Clamp(pos.x, -7.9f, -.7f); pos.z = Mathf.Clamp(pos.z, 35.8f, 45.3f); } cam.transform.position = pos; cam.transform.rotation = Quaternion.LookRotation(o - pos);
    }
    void Peel() { foreach (var g in glass) if (g.Key) g.Key.sharedMaterial = g.Value; glass.Clear(); }
    public void Draw() { UI.Rect(new Rect(-700, 0, 3320, 90), new Color(0, 0, 0, .75f)); UI.Rect(new Rect(-700, 990, 3320, 90), new Color(0, 0, 0, .75f)); UI.T(new Rect(460, 996, 1000, 50), line, UI.H3, 30, TextAnchor.MiddleCenter, UI.Cream); UI.Bar(new Rect(760, 1052, 400, 5), t / Long, UI.Pink); UI.Prompt(1760, 1008, "[E] Pular", 21, false); }
    public void OnClose()
    {
        if (over) return; over = true; Peel(); if (car) car.SetLook(to); foreach (var m in new[] { mist, mist2 }) if (m) Destroy(m.gameObject, 0); if (hana) Destroy(hana.gameObject); if (gun) Destroy(gun.gameObject); if (cam) Destroy(cam.gameObject); if (old) old.enabled = true; Destroy(paper); Booth.Heater(0); if (Booth.Lamps_) Booth.Lamps_.position = lampHome; Booth.Pose(0); Sfx.Play("coin", .7f); if (car) Game.I.Say(car.def.name + " de cara nova. Não encoste ainda!", UI.Green); Destroy(gameObject);
    }
}
