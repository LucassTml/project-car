using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The screen of the dynamometer: the live curve, what the assistant noticed, the two screws an old engine has, and earlier pulls to lay on top.
public class DynoPanel : IPanel
{
    Vector2 sc; readonly float t0 = Time.unscaledTime; string warn; public void OnClose() { }
    static readonly System.Globalization.CultureInfo Pt = new System.Globalization.CultureInfo("pt-BR");
    public void Draw()
    {
        var g = DynoRig.I; if (!g) { Game.I.Close(); return; } float k = UI.Pop(t0); UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.05f, .03f, .1f, .30f * k)); GUI.color = new Color(1, 1, 1, k); var r = new Rect(50, 34, 1820, 1012); UI.Panel(r); UI.Icon(new Rect(r.x + 30, r.y + 20, 50, 54), "speed", UI.Pink, 40); UI.T(new Rect(r.x + 96, r.y + 18, 700, 58), "DINAMÔMETRO", UI.H2, 38, TextAnchor.MiddleLeft); if (UI.Close(r)) { Game.I.Close(); return; }
        var c = g.Here; UI.T(new Rect(r.x + 700, r.y + 18, 1030, 58), c ? c.def.name + (c.motor ? "   •   " + Swap.Name(c.motor.spec) : "") : "Nenhum veículo na sala", UI.Label, 24, TextAnchor.MiddleRight, UI.Cream);
        var ph = new Rect(r.x + 30, r.y + 88, 1130, 636); UI.Chip(new Rect(ph.x - 5, ph.y - 5, ph.width + 10, ph.height + 10), new Color(1, 1, 1, .10f), 12); if (!g.screen) g.Plot(true); if (g.screen) GUI.DrawTexture(ph, g.screen, ScaleMode.StretchToFill, false);
        // what was noticed
        var ob = new Rect(ph.x, ph.yMax + 16, ph.width, r.yMax - ph.yMax - 40); UI.Slot(ob); var m = g.Main; UI.T(new Rect(ob.x + 22, ob.y + 10, 700, 32), "O que a Dina notou", UI.H3, 22, TextAnchor.MiddleLeft, UI.Pink); if (m != null && m.seen != "" && g.st != DynoRig.S.Pull) { var ln = m.seen.Split('\n'); for (int i = 0; i < ln.Length; i++) UI.T(new Rect(ob.x + 22, ob.y + 46 + i * 36, ob.width - 44, 36), "•  " + ln[i], UI.Label, 20, TextAnchor.MiddleLeft); UI.T(new Rect(ob.x + 500, ob.y + 10, ob.width - 522, 32), "na roda: " + (m.cv * m.loss).ToString("F1", Pt) + " cv   •   máxima " + m.temp.ToString("F0") + "°", UI.Label, 19, TextAnchor.MiddleRight, UI.Yellow); } else UI.T(new Rect(ob.x + 22, ob.y + 50, ob.width - 44, 80), g.st == DynoRig.S.Pull ? "Ouvindo..." : "Faça uma puxada e ela diz o que viu, ouviu e cheirou. O conserto é com você.", UI.Label, 20, TextAnchor.UpperLeft, new Color(1, 1, 1, .7f));
        float x = ph.xMax + 34, w = r.xMax - x - 30, y = r.y + 88; Controls(g, c, x, ref y, w); Tune(g, x, ref y, w); History(g, x, y, w, r.yMax - 26); GUI.color = Color.white;
    }
    void Controls(DynoRig g, Car c, float x, ref float y, float w)
    {
        var b = g.Block(c); string st = b ?? (g.st == DynoRig.S.Empty ? "Solto, em cima dos rolos." : g.st == DynoRig.S.Tied ? "Amarrado. Motor desligado." : g.st == DynoRig.S.Start ? "Dando partida..." : g.st == DynoRig.S.Idle ? "Motor ligado, " + g.car.motor.temp.ToString("F0") + "°." : g.st == DynoRig.S.Pull ? "Puxando em " + g.car.gear + "ª marcha!" : "Desacelerando..."); UI.T(new Rect(x, y, w, 34), warn ?? st, UI.Bold, 20, TextAnchor.MiddleLeft, warn != null || b != null ? UI.Yellow : UI.Cream); y += 42; bool tied = g.car, busy = g.st == DynoRig.S.Pull || g.st == DynoRig.S.Start; float h = (w - 10) / 2;
        if (UI.Button(new Rect(x, y, h, 54), tied ? "Soltar" : "Amarrar", !tied, b == null && !busy, tied ? "lock_open" : "lock", 21)) { if (tied) g.Untie(); else { warn = null; Game.I.fade = .6f; g.Tie(c); } } bool run = tied && g.car.motor && g.car.motor.running; if (UI.Button(new Rect(x + h + 10, y, h, 54), run || g.st == DynoRig.S.Start ? "Desligar" : "Ligar", false, tied, "vpn_key", 21)) { if (run || g.st == DynoRig.S.Start) g.StopEngine(); else g.StartEngine(); } y += 64; if (UI.Button(new Rect(x, y, w, 62), g.st == DynoRig.S.Pull ? "Medindo..." : "Fazer a puxada", true, tied && !busy && g.st != DynoRig.S.Down, "speed", 26)) g.Pull(); y += 80;
    }
    void Tune(DynoRig g, float x, ref float y, float w)
    {
        UI.T(new Rect(x, y, w, 32), "Regulagem", UI.H3, 22, TextAnchor.MiddleLeft, UI.Pink); y += 36; if (!g.car || !g.car.motor) { UI.T(new Rect(x, y, w, 34), "Amarre um veículo para regular.", UI.Label, 19, TextAnchor.MiddleLeft, new Color(1, 1, 1, .6f)); y += 50; return; } var m = g.car.motor; if (m.spec.efi) { UI.T(new Rect(x, y, w, 58), "Este é injetado. O módulo decide o ponto e a mistura sozinho e não aceita palpite.", UI.Label, 19, TextAnchor.UpperLeft, new Color(1, 1, 1, .75f)); y += 70; return; }
        bool d = m.Has("distributor") || m.Small && m["distributor"] == null, cb = m.Has("carb"); if (!m.Small) Step("Ponto da ignição", m.ign.ToString("F1", Pt) + "°", d, x, ref y, w, k => { m.ign = Mathf.Clamp(m.ign + k * .5f, -10, 45); }); Step("Mistura do carburador", m.mix.ToString("F2", Pt) + (m.mix == 1 ? " volta" : " voltas"), cb, x, ref y, w, k => { m.mix = Mathf.Clamp(m.mix + k * .25f, 0, 7); });
    }
    float hold; void Step(string n, string v, bool on, float x, ref float y, float w, Action<int> f)
    {
        UI.T(new Rect(x, y, w - 250, 46), n, UI.Label, 20, TextAnchor.MiddleLeft); var a = new Rect(x + w - 236, y, 52, 46); var b = new Rect(x + w - 52, y, 52, 46); UI.T(new Rect(a.xMax, y, b.x - a.xMax, 46), on ? v : "falta peça", UI.Bold, 20, TextAnchor.MiddleCenter, UI.Yellow); if (UI.Button(a, "", false, on, "remove")) { f(-1); Sfx.Play("tick", .5f); } if (UI.Button(b, "", false, on, "add")) { f(1); Sfx.Play("tick", .5f); }
        if (on && Event.current.type == EventType.Repaint && Input.GetMouseButton(0)) { int d = a.Contains(Event.current.mousePosition) ? -1 : b.Contains(Event.current.mousePosition) ? 1 : 0; if (d != 0) { hold += Time.unscaledDeltaTime; if (hold > .45f) { hold -= .1f; f(d); } } } else if (Event.current.type == EventType.Repaint && !Input.GetMouseButton(0)) hold = 0; y += 54;
    }
    void History(DynoRig g, float x, float y, float w, float y1)
    {
        y += 6; UI.T(new Rect(x, y, w, 32), "Puxadas guardadas", UI.H3, 22, TextAnchor.MiddleLeft, UI.Pink); UI.T(new Rect(x, y, w, 32), "marque até 5 para comparar", UI.Small, 17, TextAnchor.MiddleRight, new Color(1, 1, 1, .6f)); y += 38; var v = new Rect(x, y, w, y1 - y); if (DynoRig.Runs.Count == 0) { UI.T(new Rect(x, y, w, 60), "Nada ainda. O papel está em branco e a Dina está ansiosa.", UI.Hand, 22, TextAnchor.UpperLeft, new Color(1, 1, 1, .6f)); return; } sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, w - 20, DynoRig.Runs.Count * 58)); var L = new List<DynoRun>(); if (g.Main != null) L.Add(g.Main); foreach (var q in DynoRig.Shown) if (q != g.Main) L.Add(q);
        for (int i = 0; i < DynoRig.Runs.Count; i++) { var q = DynoRig.Runs[i]; var r = new Rect(0, i * 58, w - 22, 54); if (r.yMax < sc.y || r.y > sc.y + v.height) continue; int n = L.IndexOf(q); bool on = n >= 0; UI.Slot(r, on || UI.Hover(r) > .5f); if (on) UI.Chip(new Rect(r.x + 10, r.y + 15, 24, 24), n == 0 ? DynoRig.Pens[0] : DynoRig.Pens[n == 1 ? 1 : n == 2 ? 3 : 4], 6); else UI.Icon(new Rect(r.x + 8, r.y + 12, 28, 30), "check_box_outline_blank", new Color(1, 1, 1, .4f), 26); UI.T(new Rect(r.x + 46, r.y + 2, r.width - 220, 30), q.car, UI.Bold, 18, TextAnchor.MiddleLeft); UI.T(new Rect(r.x + 46, r.y + 27, r.width - 220, 24), "dia " + q.day + (string.IsNullOrEmpty(q.tag) ? "" : "  •  " + q.tag), UI.Small, 15, TextAnchor.MiddleLeft, new Color(1, 1, 1, .6f)); UI.T(new Rect(r.xMax - 176, r.y, 164, 54), q.cv.ToString("F1", Pt) + " cv", UI.H3, 22, TextAnchor.MiddleRight, UI.Yellow); if (UI.Hit(r)) { if (DynoRig.Shown.Contains(q)) DynoRig.Shown.Remove(q); else { if (g.st != DynoRig.S.Pull && g.run != null && DynoRig.Shown.Count == 0 && g.run != q) DynoRig.Shown.Add(g.run); if (g.st != DynoRig.S.Pull) g.run = null; if (DynoRig.Shown.Count < 5) DynoRig.Shown.Add(q); } g.Plot(true); } } GUI.EndScrollView();
    }
}
