using System.Linq;
using UnityEngine;

/// The same reminders as on the computer, in a small pad in the pocket: [N] on foot. It can stay open in the corner of the screen while walking and driving.
public static partial class PcDesk
{
    public static void Test11() { s.list.Clear(); foreach (var x in new[] { "Cabeçote do Gol: 90 Nm", "Comprar vela fria", "Devolver a forma da Dona Tereza", "Óleo 20W50, 3,5 litros.\nO bocal é a tampa amarela em cima do motor, e a vareta fica do lado" }) s.list.Add(new Item { t = x, done = x.StartsWith("Comprar") }); s.pin = true; }
    static int open_ { get { return s.list.Count(x => !x.done && x.t.Trim() != ""); } }
    public static void Pocket() { Game.I.Open(new PadPanel()); Sfx.Play("paper", .8f); }
    class PadPanel : IPanel, IEscape
    {
        Vector2 sc; float total = 60, t0 = Time.unscaledTime; int focus = -1; public void OnClose() { s.list.RemoveAll(x => x.t.Trim() == ""); TextBox.Blur(); }
        public bool OnEscape() { if (!TextBox.Active) return false; TextBox.Blur(); return true; }
        public void Draw()
        {
            float k = UI.Pop(t0); var r = new Rect(1330, 170 + (1 - k) * 60, 540, 760); Sheet(r, 1); UI.T(new Rect(r.x + 44, r.y + 40, 380, 50), "Anotações", UI.PaperH, 36); if (UI.Close(new Rect(r.x, r.y + 14, r.width - 6, r.height))) { Game.I.Close(); return; }
            var v = new Rect(r.x + 30, r.y + 104, r.width - 50, r.height - 262); sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, v.width - 24, total)); float y = 0;
            for (int i = 0; i < s.list.Count; i++)
            {
                var it = s.list[i]; float tw = v.width - 110, ih = Mathf.Max(42, TextBox.Tall(it.t, tw, Pen) + 6); var b = new Rect(4, y + 10, 26, 26); UI.Rect(new Rect(b.x, b.y, 26, 2), Line); UI.Rect(new Rect(b.x, b.yMax - 2, 26, 2), Line); UI.Rect(new Rect(b.x, b.y, 2, 26), Line); UI.Rect(new Rect(b.xMax - 2, b.y, 2, 26), Line); if (it.done) UI.Icon(new Rect(b.x - 3, b.y - 6, 34, 34), "check", Kit.Hex("2f7d32"), 30); if (UI.Hit(b, false)) { it.done = !it.done; Sfx.Play("tick", .5f); }
                var q = new Rect(38, y + 2, tw, ih); it.t = TextBox.Do("bolso" + i, q, it.t, 400, Pen, false); if (focus == i) { focus = -1; TextBox.Focus("bolso" + i); } if (it.t == "") UI.T(new Rect(q.x + 6, q.y, q.width, q.height), "Escreva aqui...", Pen, 21, TextAnchor.MiddleLeft, new Color(.2f, .15f, .25f, .4f)); UI.Rect(new Rect(38, y + ih + 2, v.width - 72, 1), new Color(.3f, .4f, .7f, .35f)); if (it.done) for (float ly = q.y + 7 + Pen.lineHeight / 2; ly < q.yMax - 6; ly += Pen.lineHeight) UI.Rect(new Rect(q.x + 6, ly, ih < 50 ? Mathf.Min(q.width - 10, UI.Width(it.t, Pen)) : q.width - 14, 2), Line);
                var x = new Rect(v.width - 66, y + 8, 30, 30); UI.Icon(x, "close", new Color(.35f, .2f, .3f, .35f + .5f * UI.Hover(x)), 22); if (UI.Hit(x)) { s.list.RemoveAt(i); TextBox.Blur(); break; } y += ih + 5;
            }
            if (Event.current.type == EventType.Repaint) { if (y + 8 > total + 1 && sc.y > total - v.height - 60) sc.y = 99999; total = y + 8; }
            if (s.list.Count == 0) UI.T(new Rect(0, 60, v.width - 30, 80), "Nada anotado.\nTorque, preço, promessa: escreva antes de esquecer.", UI.PaperS, 20, TextAnchor.UpperCenter); GUI.EndScrollView(); float by = r.yMax - 142;
            if (UI.Button(new Rect(r.x + 40, by, 230, 54), "Nova linha", true, s.list.Count < 30, "add", 20) || TextBox.Active && Input.GetKeyDown(KeyCode.Return) && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift) && Event.current.type == EventType.Repaint && s.list.Count < 30 && s.list.Count > 0 && s.list[s.list.Count - 1].t.Trim() != "") { s.list.Add(new Item()); sc.y = 9999; focus = s.list.Count - 1; } if (UI.Button(new Rect(r.x + 284, by, 216, 54), "Apagar feitas", false, s.list.Any(x => x.done), "delete", 19)) s.list.RemoveAll(x => x.done);
            var c = new Rect(r.x + 44, by + 68, 440, 34); UI.Icon(new Rect(c.x, c.y, 32, 32), s.pin ? "check_box" : "check_box_outline_blank", UI.Plum, 30); UI.T(new Rect(c.x + 42, c.y, 400, 32), "Deixar na tela enquanto ando", UI.PaperS, 20, TextAnchor.MiddleLeft); UI.T(new Rect(r.x + 44, by + 104, 460, 26), "Enter: nova linha da lista    Shift + Enter: continua embaixo", UI.PaperS, 15, TextAnchor.MiddleLeft); if (UI.Hit(c)) { s.pin = !s.pin; Sfx.Play("tick"); }
        }
    }
    static readonly Color Line = new Color(.28f, .2f, .32f, .8f); static GUIStyle pen; static GUIStyle Pen { get { if (pen == null) { pen = new GUIStyle(UI.PaperS) { fontSize = 22, alignment = TextAnchor.UpperLeft, wordWrap = true, padding = new RectOffset(6, 6, 6, 4) }; } return pen; } }
    static void Sheet(Rect r, float a) { Skin.Box(new Rect(r.x + 5, r.y + 7, r.width, r.height), new Color(0, 0, 0, .28f * a), 10); Skin.Box(r, new Color(.985f, .955f, .86f, a), 10); UI.Rect(new Rect(r.x, r.y + 12, r.width, 16), new Color(.80f, .34f, .30f, a)); for (float x = r.x + 26; x < r.xMax - 20; x += 34) UI.Img(new Rect(x, r.y + 14, 12, 12), "dot", new Color(.25f, .1f, .12f, .8f * a)); }
    /// The pad in the corner: only what is still to do, never in the way of the mouse.
    public static void PocketHud()
    {
        var g = Game.I; if (!s.pin || !g || g.title || g.paused || Hud.Hide || !g.player || g.panel != null) return; var l = s.list.Where(x => !x.done && x.t.Trim() != "").Take(7).ToList(); if (l.Count == 0) return; UI.Begin(); GUI.depth = 2; float w = 330, h = 44; foreach (var x in l) h += UI.Height("•  " + x.t, UI.PaperS, w - 40) * 18 / Mathf.Max(1, UI.PaperS.fontSize) + 8; var r = new Rect(1920 - 24 - w, 560 - h / 2, w, h); Sheet(r, .86f); float y = r.y + 36; foreach (var x in l) { float hh = UI.Height("•  " + x.t, UI.PaperS, w - 40) * 18 / Mathf.Max(1, UI.PaperS.fontSize) + 8; UI.T(new Rect(r.x + 20, y, w - 36, hh + 6), "•  " + x.t, UI.PaperS, 18); y += hh; }
    }
}
