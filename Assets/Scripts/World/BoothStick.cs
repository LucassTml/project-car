using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Placing stickers with the mouse: the picture follows the pointer over the body, a click glues it, dragging moves it, the wheel changes the size, [Q] [E] or the right button turn it.
public partial class CustomPanel
{
    Vector2 leftAt = Vector2.one * -999; int btn; bool turn, ghosted, mirrorHeld; Vector2 off; Vector3 ghostAt; bool Sticking { get { return tab == 1 || tab == 2; } } int hoverSel = -1;
    const string Tips = "Arraste: mover  •  Roda: tamanho  •  [Q] [E] ou botão direito: girar";
    void Mouse()
    {
        var e = Event.current; bool over = Side.Contains(e.mousePosition) || e.mousePosition.y > 900 && e.mousePosition.x < 1240 || e.mousePosition.y < 120 && e.mousePosition.x < 700;
        if (e.type == EventType.MouseDown && !over && GUIUtility.hotControl == 0) { TextBox.Blur(); dragging = true; moved = turn = false; btn = e.button; downAt = lastAt = e.mousePosition; if (Sticking && brush == null) { if (btn == 0) Grab(); else if (btn == 1 && sel >= 0) turn = true; } }
        if (!dragging)
        {
            if (e.type == EventType.ScrollWheel && !over) { if (Sticking && brush != null) { brush.size = Mathf.Clamp(brush.size * (1 - e.delta.y * .04f), .04f, Max(brush)); ghostAt = Vector3.one * 99; } else if (Sticking && sel >= 0 && (e.shift || (e.mousePosition - leftAt).magnitude < 50 || OnSel())) { Mark("size"); w.stamps[sel].size = Mathf.Clamp(w.stamps[sel].size * (1 - e.delta.y * .04f), .04f, Max(w.stamps[sel])); Show(); } else dist = Mathf.Clamp(dist * (1 + e.delta.y * .05f), 1.2f, 7.5f); e.Use(); }
            if (e.type == EventType.Repaint) { Ghost(over); Keys(); } return;
        }
        if (e.type == EventType.MouseDrag)
        {
            var by = e.mousePosition - lastAt; lastAt = e.mousePosition; if ((e.mousePosition - downAt).magnitude > 5) moved = true; if (held && moved) Move(); else if (turn && moved && sel >= 0) { Mark("rot"); var s = w.stamps[sel]; s.rot = Wrap180(s.rot - by.x * .5f); Show(); }
            else if (moved) { if (inside) { iy = Mathf.Clamp(iy + by.x * .15f, -170, 170); ip = Mathf.Clamp(ip + by.y * .15f, -50, 50); } else { yaw += by.x * .22f; pitch = Mathf.Clamp(pitch + by.y * .16f, -4, 78); } } e.Use();
        }
        if (e.rawType == EventType.MouseUp) { if (!moved && !over && btn == 0 && tab != 6) Click(); if (sel >= 0 && (held || turn || !moved)) leftAt = e.mousePosition; /* the wheel right after letting go always means the sticker */ dragging = held = turn = false; }
    }
    static float Wrap180(float a) { return Mathf.Repeat(a + 180, 360) - 180; } static float Max(Stamp s) { return s.kind[0] == 's' || s.kind[0] == 'a' ? 2f : 1.6f; }
    /// Like Pointed, but lamps, handles and glass count too: enough for picking up what is already there.
    BodyRay.Hit Touch(out Vector3 l) { var h = Pointed(out l); if (h.ok) return h; var r = cam.ScreenPointToRay(Input.mousePosition); var t = car.Moto ? car.lean : car.transform; h = BodyRay.Of(car.def).Cast(t.InverseTransformPoint(r.origin), t.InverseTransformDirection(r.direction), 3); l = h.p; return h; }
    bool OnSel() { Vector3 l; var h = Touch(out l); bool m; return h.ok && Hits(w.stamps[sel], h, l, out m); }
    static readonly Vector3[] Nm = { Vector3.left, Vector3.right, Vector3.up, Vector3.forward, Vector3.back };
    /// Is this point of the body under the sticker (or its mirror copy)?
    static bool Hits(Stamp s, BodyRay.Hit h, Vector3 l, out bool mirror)
    {
        mirror = false; var d = Wrap.Dim(s); for (int k = 0; k < (s.mirror ? 2 : 1); k++) { int f = k == 0 ? s.face : s.face < 2 ? 1 - s.face : s.face; if (Vector3.Dot(h.n, Nm[f]) < (f > 2 ? .54f : .40f)) continue; float a, b; Wrap.Local(f, l, out a, out b); float dx = a - (k == 0 ? s.x : -s.x), dy = b - s.y, r = (k == 0 ? s.rot : -s.rot) * Mathf.Deg2Rad, c = Mathf.Cos(r), n = Mathf.Sin(r); if (Mathf.Abs(dx * c + dy * n) < Mathf.Max(.05f, d.x / 2 + .01f) && Mathf.Abs(-dx * n + dy * c) < Mathf.Max(.05f, d.y / 2 + .01f)) { mirror = k == 1; return true; } } return false;
    }
    int Under(BodyRay.Hit h, Vector3 l, out bool mirror) { if (sel >= 0 && sel < w.stamps.Count && Hits(w.stamps[sel], h, l, out mirror)) return sel; for (int i = w.stamps.Count - 1; i >= 0; i--) if (Hits(w.stamps[i], h, l, out mirror)) return i; mirror = false; return -1; }
    void Grab()
    {
        Vector3 l; var h = Touch(out l); if (!h.ok) return; bool m; int i = Under(h, l, out m); if (i < 0) return; Mark("move" + ++serial); if (tab != 2) { tab = 2; scroll = Vector2.zero; } if (sel != i) { sel = i; Show(); } held = true; mirrorHeld = m; var s = w.stamps[i]; float a, b; Wrap.Local(m && s.face < 2 ? 1 - s.face : s.face, l, out a, out b); off = new Vector2((m ? -s.x : s.x) - a, s.y - b);
    }
    void Move()
    {
        Vector3 l; var h = Pointed(out l); if (!h.ok || sel < 0) return; var s = w.stamps[sel]; bool m = mirrorHeld; int now = m && s.face < 2 ? 1 - s.face : s.face, f = Vector3.Dot(h.n, Nm[now]) > .42f ? now : Wrap.FaceOf(h.n); if (f != now) { off = Vector2.zero; if (f > 1) mirrorHeld = m = false; }
        float a, b; Wrap.Local(f, l, out a, out b); s.face = m && f < 2 ? 1 - f : f; s.x = m ? -(a + off.x) : a + off.x; s.y = b + off.y; Show();
    }
    void Click()
    {
        Vector3 l; var h = Pointed(out l); if (!h.ok) { if (sel >= 0) { sel = -1; Show(); } return; } if (brush == null) { bool m; int i = Under(h, l, out m); if (i >= 0 && tab != 2) { tab = 2; scroll = Vector2.zero; } if (i != sel) { sel = i; Show(); } return; } if (brush.size > 0) Stick(h, l);
    }
    void Stick(BodyRay.Hit h, Vector3 l) { if (w.stamps.Count >= 60) { warn = "Sessenta adesivos. Tem carro embaixo disso?"; return; } Mark("stick" + ++serial); var s = brush.Copy(); s.face = Wrap.FaceOf(h.n); Wrap.Local(s.face, l, out s.x, out s.y); w.stamps.Add(s); sel = w.stamps.Count - 1; brush = null; ghosted = false; Sfx.Play("paper", .7f); Show(); }
    /// The sticker in the hand is shown on the body before it is glued.
    void Ghost(bool over)
    {
        if (brush == null) { if (ghosted) { ghosted = false; Show(); } return; } Vector3 l = Vector3.zero; bool ok = false; var h = new BodyRay.Hit(); if (!over) { h = Pointed(out l); ok = h.ok; } if (!ok) { if (ghosted) { ghosted = false; Show(); } return; } if (ghosted && (l - ghostAt).sqrMagnitude < .000004f) return;
        ghostAt = l; ghosted = true; brush.face = Wrap.FaceOf(h.n); Wrap.Local(brush.face, l, out brush.x, out brush.y); w.stamps.Add(brush); Wrap.Select = w.stamps.Count - 1; car.SetLook(w); w.stamps.RemoveAt(w.stamps.Count - 1);
    }
    void Keys()
    {
        if (UI.Typing) return; bool ctrl = In.GetKey(KeyCode.LeftControl) || In.GetKey(KeyCode.RightControl); if (ctrl && In.GetKeyDown(KeyCode.Z)) { Undo(); return; } if (ctrl && In.GetKeyDown(KeyCode.Y)) { Redo(); return; } float dt = Time.unscaledDeltaTime, r = (In.GetKey(KeyCode.Q) ? 1 : 0) - (In.GetKey(KeyCode.E) ? 1 : 0); if (!Sticking) return;
        if (brush != null) { if (r != 0) { brush.rot = Wrap180(brush.rot + r * dt * 80); ghostAt = Vector3.one * 99; } return; } if (sel < 0 || sel >= w.stamps.Count) return; var s = w.stamps[sel]; if (r != 0) { Mark("rot"); s.rot = Wrap180(s.rot + r * dt * 80); Show(); }
        float x = (In.GetKey(KeyCode.RightArrow) ? 1 : 0) - (In.GetKey(KeyCode.LeftArrow) ? 1 : 0), y = (In.GetKey(KeyCode.UpArrow) ? 1 : 0) - (In.GetKey(KeyCode.DownArrow) ? 1 : 0); if (x != 0 || y != 0) { Mark("nudge"); s.x += x * dt * .12f; s.y += y * dt * .12f; Show(); } if (In.GetKeyDown(KeyCode.Delete) || In.GetKeyDown(KeyCode.Backspace)) Remove(); else if (ctrl && In.GetKeyDown(KeyCode.D)) Copy_();
    }
    void Remove() { Mark("del" + ++serial); w.stamps.RemoveAt(sel); sel = -1; Sfx.Play("paper", .5f, 1.3f); Show(); }
    void Copy_() { if (w.stamps.Count >= 60) return; Mark("dup" + ++serial); var n = w.stamps[sel].Copy(); n.x += .08f; n.y -= .06f; w.stamps.Add(n); sel = w.stamps.Count - 1; Show(); }
    void Layer(int d) { int to = Mathf.Clamp(sel + d, 0, w.stamps.Count - 1); if (to == sel) return; Mark("layer" + ++serial); var s = w.stamps[sel]; w.stamps.RemoveAt(sel); w.stamps.Insert(to, s); sel = to; Show(); }

    /// Fixed art (door, bonnet, race number, sign writing) becomes a sticker that can be moved like any other.
    string Worn(string key) { string v = w[key]; return v != "" ? v : key == "adesivo" && car.LookGlobal(key) ? (car.Look(key) ?? "").Split(':')[0] : ""; } // also the door sticker from the PC shop, which every car wears
    public bool Loosen(string key)
    {
        string v = Worn(key); if (v == "" || v == "-" || w.stamps.Count >= 60) return false; Mark("loose" + ++serial); var d = car.def; var ray = BodyRay.Of(d); float dz = (ray.doorMin.z + ray.doorMax.z) / 2, mid = d.Moto ? d.hgt * .6f : (ray.doorMin.y + Mathf.Min(ray.doorMax.y, d.prof[2])) / 2; Stamp s; switch (key)
        {
            case "itacapo": s = new Stamp { kind = "p:" + v, face = 2, x = 0, y = -(d.len / 2 + d.prof[5]) / 2, size = Mathf.Min(1.1f, d.wid * .62f) / 1.2f }; w["itacapo"] = "-"; break;
            case "adesivo": s = new Stamp { kind = "a:" + v, face = 0, x = -dz, y = mid + .06f, size = d.hgt * .42f, mirror = true }; w["adesivo"] = car.LookGlobal("adesivo") ? "-" : ""; w["itlay"] = ""; break;
            case "num": s = new Stamp { kind = "t:", text = v, face = 0, x = -dz, y = mid, size = d.Moto ? .3f : .5f, mirror = true, c1 = w["c.num"] == "" ? "17171a" : w["c.num"], c2 = w["c.numb"] == "" ? "f6f4ee" : w["c.numb"] }; w["num"] = ""; break;
            default: s = new Stamp { kind = "t:" + w["nomest"], text = v, face = 0, x = -dz, y = mid, size = .38f * w.F("nomes", 1), mirror = true, c1 = w["c.nome"] == "" ? "d8347c" : w["c.nome"], c2 = w["c.nomeb"] == "" ? "fff4e0" : w["c.nomeb"] }; w["nome"] = ""; w["nome2"] = ""; break;
        }
        if (key == "itacapo") w["itacapo"] = ""; w.stamps.Add(s); sel = w.stamps.Count - 1; tab = 2; scroll = Vector2.zero; Show(); return true;
    }
    void LooseBtn(Style.Opt o, ref float y, float wd) { if (o.key != "adesivo" && o.key != "itacapo" && o.key != "num" && o.key != "nome" || Worn(o.key) == "" || Worn(o.key) == "-") return; if (UI.Button(new Rect(0, y, wd, 44), "Soltar para mover com o mouse", true, w.stamps.Count < 60, "open_with", 18)) Loosen(o.key); y += 54; }

    // ---------------- the side panel
    static Wrap tool; static string toolCar = ""; static Vector2 listScroll; Wrap Tool_ { get { if (tool == null || toolCar != car.def.id) { tool = new Wrap(car.def); toolCar = car.def.id; } return tool; } }
    void Thumb(Rect r, Stamp s) { var t = Tool_.Thumb(s); if (t) UI.Img(r, t, null, ScaleMode.ScaleToFit); else UI.Icon(r, "hourglass_empty", new Color(1, 1, 1, .2f), 20); }
    void Stickers(ref float y, float wd)
    {
        if (sel >= 0 && sel < w.stamps.Count) { Edit(ref y, wd); Pile(ref y, wd); return; }
        int k = UI.Tabs(new Rect(0, y, wd, 46), new[] { "Figuras", "Formas", "Bandeiras" }, kind > 2 ? -1 : kind); if (k >= 0) kind = k; y += 50; k = UI.Tabs(new Rect(0, y, wd, 46), new[] { "Marcas", "Letras", "Meninas" }, kind > 2 ? kind - 3 : -1); if (k >= 0) kind = k + 3; y += 56;
        if (brush != null) { var q = new Rect(0, y, wd, 54); UI.Slot(q, true); UI.T(new Rect(16, y, wd - 130, 54), "Clique no carro para colar.  [Q] [E]: girar", UI.H3, 20, TextAnchor.MiddleLeft, UI.Green); if (UI.Button(new Rect(wd - 116, y + 7, 106, 40), "Largar", false, true, null, 17)) { brush = null; Show(); } y += 62; }
        float mk = car.Moto ? .5f : 1; if (kind < 4)
        {
            var all = Wrap.Shelves[kind].all; int C = kind == 0 ? 8 : kind == 3 ? 3 : 4; float s = wd / C, h = kind == 0 ? s : kind == 3 ? s * .52f : s * .72f; for (int i = 0; i < all.Length; i++) { var r = new Rect(i % C * s, y + i / C * h, s - 5, h - 5); if (r.yMax < scroll.y - 40 || r.y > scroll.y + 940) continue; bool on = brush != null && brush.kind == all[i].kind; UI.Slot(r, on || UI.Hover(r) > .5f); if (kind == 0) UI.Icon(r, all[i].kind.Substring(2), on ? UI.Pink : UI.Cream, 32); else Thumb(new Rect(r.x + 5, r.y + 3, r.width - 10, r.height - 6), all[i]); if (UI.Hit(r)) { brush = all[i].Copy(); brush.size *= mk; warn = null; } } y += (all.Length + C - 1) / C * h + 8;
        }
        else if (kind == 4)
        {
            UI.T(new Rect(0, y, wd, 28), "Seu texto", UI.Bold, 17, TextAnchor.MiddleLeft); y += 30; words = UI.Field(new Rect(0, y, wd, 48), words, 24, "Escreva aqui", false, "cabine", 60); y += 58; string[] fn = { "Cartaz", "Pincel", "Reta", "Fofa" }, fk = { "", "mao", "fina", "fofa" }; font = UI.Tabs(new Rect(0, y, wd, 46), fn, font); y += 56; Action<string> Take = t => { brush = new Stamp { kind = "t:" + fk[font], text = t, size = car.Moto ? .14f : .34f, c1 = "f6f4ee", c2 = "17171a" }; warn = null; }; if (UI.Button(new Rect(0, y, wd, 50), "Pegar as letras", brush == null, words.Trim() != "", "title", 20)) Take(words.Trim()); y += 60;
            UI.T(new Rect(0, y, wd, 28), "Números", UI.Bold, 17, TextAnchor.MiddleLeft); y += 30; for (int i = 0; i < 10; i++) if (UI.Button(new Rect(i * wd / 10, y, wd / 10 - 5, 48), i.ToString(), false, true, null, 24)) Take(i.ToString()); y += 58; string[] say = { "JDM", "TURBO", "ETANOL", "4x4", "V8", "Vovô aprova", "Não encoste", "Bebê a bordo", "Feito em casa", "Baixo é o céu" }; for (int i = 0; i < say.Length; i++) if (UI.Button(new Rect(i % 3 * wd / 3, y + i / 3 * 48, wd / 3 - 5, 43), say[i], false, true, null, 16)) Take(say[i]); y += (say.Length + 2) / 3 * 48 + 8;
        }
        else { var ids = Girls; const int C = 8; float s = wd / C; string[] md = { "happy", "love", "thumbs", "surprised" }; for (int i = 0; i < ids.Count; i++) { var r = new Rect(i % C * s, y + i / C * s, s - 5, s - 5); bool on = brush != null && brush.kind.Length > 2 && brush.kind.Substring(2).Split('+')[0] == ids[i]; UI.Slot(r, on || UI.Hover(r) > .5f); var p = Girl.ChibiFace(ids[i], "happy"); if (p) UI.Img(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), p); if (UI.Hit(r)) { if (on) mood = (mood + 1) % 6; brush = new Stamp { kind = mood < 4 ? "g:" + ids[i] + "+" + md[mood] : mood == 4 ? "a:" + ids[i] : "p:" + ids[i], size = (car.Moto ? .18f : mood == 4 ? .55f : .42f) }; warn = null; } } y += (ids.Count + C - 1) / C * s + 4; UI.T(new Rect(0, y, wd, 28), "Clique de novo: outra cara, retrato grande ou pôster.", UI.Hand, 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, .6f)); y += 34; }
        Pile(ref y, wd);
    }
    int mood;
    /// Everything that is on the car, the uppermost first.
    void Pile(ref float y, float wd)
    {
        y += 6; UI.T(new Rect(0, y, wd, 30), "No carro", UI.H3, 21, TextAnchor.MiddleLeft); UI.T(new Rect(0, y, wd, 30), w.stamps.Count + " de 60", UI.Label, 17, TextAnchor.MiddleRight, new Color(1, 1, 1, .6f)); y += 36; if (w.stamps.Count == 0) { UI.T(new Rect(0, y, wd, 34), "Nenhum adesivo ainda.", UI.Small, 18, TextAnchor.MiddleLeft, new Color(1, 1, 1, .6f)); y += 40; return; }
        for (int i = w.stamps.Count - 1; i >= 0; i--) { var s = w.stamps[i]; var r = new Rect(0, y, wd, 44); if (r.yMax > scroll.y - 40 && r.y < scroll.y + 940) { UI.Slot(r, i == sel || UI.Hover(r) > .5f); Thumb(new Rect(8, y + 4, 58, 36), s); UI.T(new Rect(76, y, wd - 190, 44), Wrap.NameOf(s), UI.Bold, 17, TextAnchor.MiddleLeft, i == sel ? UI.Pink : UI.Cream); UI.T(new Rect(76, y, wd - 140, 44), Faces[s.face] + (s.mirror ? ", dos dois lados" : ""), UI.Small, 15, TextAnchor.MiddleRight, new Color(1, 1, 1, .55f)); var x = new Rect(wd - 48, y + 5, 40, 34); if (UI.Button(x, "", false, true, "delete")) { int was = sel; sel = i; Remove(); if (was >= 0 && was != i) { sel = was > i ? was - 1 : was; Show(); } return; } if (UI.Hit(new Rect(0, y, wd - 54, 44))) { sel = i; brush = null; LookAtFace(s); Show(); } } y += 48; }
        if (UI.Button(new Rect(0, y + 4, 250, 42), "Tirar todos", false, true, "delete", 17)) { Mark("clear"); w.stamps.Clear(); sel = -1; Show(); } y += 56;
    }
    static readonly string[] Faces = { "esquerda", "direita", "em cima", "frente", "traseira" };
    void LookAtFace(Stamp s) { float b = car.transform.eulerAngles.y; if (s.face == 2) pitch = 58; else { pitch = 10; yaw = b + (s.face == 0 ? 90 : s.face == 1 ? -90 : s.face == 3 ? 180 : 0) + (s.face < 2 ? 0 : 12); } }
    void Edit(ref float y, float wd)
    {
        var s = w.stamps[sel]; UI.T(new Rect(0, y, wd - 130, 40), Wrap.NameOf(s), UI.H3, 24, TextAnchor.MiddleLeft, UI.Pink); if (UI.Button(new Rect(wd - 118, y, 118, 42), "Pronto", true, true, "check", 17)) { sel = -1; Show(); return; } y += 50;
        if (s.kind[0] == 't') { var n = UI.Field(new Rect(0, y, wd, 46), s.text, 24, "Texto", false, "cabine", 62); if (n != s.text && n.Trim() != "") { Mark("text"); s.text = n; Show(); } y += 54; }
        Head("Tamanho", (Wrap.Dim(s).x * 100).ToString("0") + " cm", ref y, wd); float f = UI.Slider(new Rect(12, y, wd - 24, 34), s.size, .04f, Max(s)); if (Mathf.Abs(f - s.size) > .002f) { Mark("size"); s.size = f; Show(); } y += 42; Head("Giro", s.rot.ToString("0") + "°", ref y, wd); f = UI.Slider(new Rect(12, y, wd - 24, 34), s.rot, -180, 180); if (Mathf.Abs(f - s.rot) > .4f) { Mark("rot"); s.rot = Mathf.Abs(f) < 3 ? 0 : f; Show(); } y += 42;
        Head("Opacidade", (s.alpha * 100).ToString("0") + "%", ref y, wd); f = UI.Slider(new Rect(12, y, wd - 24, 34), s.alpha, .15f, 1); if (Mathf.Abs(f - s.alpha) > .004f) { Mark("alpha"); s.alpha = f; Show(); } y += 44;
        char k = s.kind[0]; bool two = k == 's' || k == 'b'; if (k == 'i' || k == 't' || two) StampCol(k == 'b' ? "Fundo" : "Cor", s.c1, "s1", ref y, wd, c => { s.c1 = c; }); if (two || s.edge && (k == 'i' || k == 't' || k == 'f')) StampCol(k == 'b' ? "Letras" : two ? "Segunda cor" : "Contorno", s.c2, "s2", ref y, wd, c => { s.c2 = c; });
        if ((k == 'i' || k == 't' || k == 'b' || k == 'f') && Tog("Com contorno", s.edge, ref y)) { Mark("edge" + ++serial); s.edge = !s.edge; Show(); } if (Tog("Igual do outro lado", s.mirror, ref y)) { Mark("mir" + ++serial); s.mirror = !s.mirror; Show(); } if (Wrap.Turns(s) && Tog("Virar a figura", s.flip, ref y)) { Mark("flip" + ++serial); s.flip = !s.flip; Show(); } y += 8;
        float b = (wd - 24) / 5; if (UI.Button(new Rect(0, y, b, 46), "", false, w.stamps.Count < 60, "content_copy")) Copy_(); else if (UI.Button(new Rect(b + 6, y, b, 46), "", false, sel < w.stamps.Count - 1, "flip_to_front")) Layer(1); else if (UI.Button(new Rect(b * 2 + 12, y, b, 46), "", false, sel > 0, "flip_to_back")) Layer(-1); else if (UI.Button(new Rect(b * 3 + 18, y, b, 46), "", false, undo.Count > 0, "undo")) Undo(); else if (UI.Button(new Rect(b * 4 + 24, y, b, 46), "", false, true, "delete")) Remove();
        string[] cap = { "copiar", "para cima", "para baixo", "desfazer", "tirar" }; for (int i = 0; i < 5; i++) UI.T(new Rect(i * (b + 6), y + 46, b, 22), cap[i], UI.Small, 14, TextAnchor.MiddleCenter, new Color(1, 1, 1, .6f)); y += 78;
    }
}
