using UnityEngine;

/// The page "Estrada" of the notebook: barn finds with their photographs, the ladder of the night races, tow jobs.
public partial class Notebook
{
    /// Tow calls stand between the missions: the running one first, then whoever is waiting.
    void TowGoals(ref float y)
    {
        var c = TowService.Cur; int n = TowService.Offers.Count + (c != null ? 1 : 0); if (n == 0) return; if (Head(ref y, "guincho", "Guincho", "local_shipping", n))
        {
            if (c != null) { if (Row(new Rect(0, y, L.width - 30, 42), c.name + ", " + PartDB.Car(c.car).name, sel == "tow:0", "agora", c.who)) sel = "tow:0"; y += 45; }
            for (int i = 0; i < TowService.Offers.Count; i++) { var o = TowService.Offers[i]; string k = "tow:" + (i + 1); if (Row(new Rect(0, y, L.width - 30, 42), o.name + ", " + PartDB.Car(o.car).name, sel == k, "novo", o.who)) sel = k; y += 45; }
        }
        y += 6;
    }
    bool TowGoal(string k)
    {
        int i; if (!int.TryParse(k, out i)) return false; bool now = i == 0; var c = now ? TowService.Cur : i <= TowService.Offers.Count ? TowService.Offers[i - 1] : null; if (c == null) { sel = ""; return false; } var f = RoadLife.Face(c.who, c.model, now ? "happy" : "surprised"); if (f) Glued(new Rect(R.xMax - 232, R.y + 14, 220, 220), f, c.name, 1.5f);
        GUI.BeginGroup(R); UI.Chip(new Rect(0, 2, 150, 32), new Color(1, .5f, .71f, .4f)); UI.Icon(new Rect(8, 4, 28, 28), "local_shipping", UI.Plum, 24); UI.T(new Rect(42, 2, 300, 32), "Guincho", UI.PaperS, 18, TextAnchor.MiddleLeft); float v = Par(44, PartDB.Car(c.car).name + " de " + c.name, "\"" + c.text + "\"", R.width - 260); string h; Vector3? at; if (now) v = Par(v + 6, "Agora", TowService.Hint(out h, out at) ?? "", R.width - 260); v = Par(Mathf.Max(v, 300), "O serviço", "Buscar em: " + Region.Name(c.pos) + "\nLevar até: " + TowService.DestName(c.dest) + "\nCaminho: " + ((c.d1 + c.d2) * 1.35f / 1000).ToString("0.0") + " km\nPagamento: " + Game.Brl(TowService.Quote(c)) + ", mais um quinto se for rápida", R.width - 40);
        if (!now) { if (UI.Button(new Rect(0, 560, 300, 60), "Atender agora", true, TowService.Cur == null, "local_shipping")) { GUI.EndGroup(); if (TowService.Accept(c)) Game.I.Close(); return true; } if (UI.Button(new Rect(320, 560, 260, 60), "Agora não posso")) { TowService.Refuse(c); sel = ""; } }
        else { if (UI.Button(new Rect(0, 560, 260, 60), "Ver no mapa", true, true, "map")) { GUI.EndGroup(); if (TowService.Hint(out h, out at) != null && at != null) Route.To(at.Value); Game.I.Open(new WorldMap()); return true; } if (UI.Button(new Rect(280, 560, 220, 60), "Desistir")) { TowService.GiveUp(); if (TowService.Cur == null) sel = ""; } }
        GUI.EndGroup(); return true;
    }
    void Road()
    {
        UI.T(new Rect(L.x, L.y - 6, 480, 34), "Achados  (" + Barn.Found + "/6)", UI.PaperH, 26); float y = L.y + 36; var l = RoadTalk.Barns; bool any = false; foreach (var b in l) { var f = Barn.Of(b.id); if (f.st == 0) continue; any = true; if (sel == "" || Barn.Def(sel) == null) sel = b.id; if (Row(new Rect(L.x, y, L.width - 20, 44), f.st >= 2 ? b.title : b.place + "?", sel == b.id, Barn.StateText(f))) { sel = b.id; scrR = Vector2.zero; } y += 47; } if (!any) { UI.T(new Rect(L.x, y, 480, 70), "Dizem que tem carro esquecido em celeiro, garagem e mato por aí. Pergunte para quem mora perto.", UI.PaperS, 19); y += 76; }
        y = Mathf.Max(y + 14, L.y + 372); UI.T(new Rect(L.x, y, 480, 34), "Corujas da Serra  (" + Night.Rank + "/8)", UI.PaperH, 26); y += 38; for (int i = 0; i < Night.Ladder.Count; i++) { var w = Night.Ladder[i]; bool b = Night.Beaten(w.id), o = i <= Night.Rank; float x = L.x + i % 4 * 122, yy = y + i / 4 * 124; UI.Chip(new Rect(x, yy, 114, 116), new Color(1, 1, 1, o ? .6f : .28f), 12); if (o) { var f = RoadLife.Face(w.id, w.model, b ? "happy" : "thumbs"); if (f) UI.Img(new Rect(x + 14, yy + 2, 86, 86), f, null, ScaleMode.ScaleToFit); } else UI.Icon(new Rect(x + 32, yy + 22, 50, 50), "lock", new Color(.35f, .2f, .15f, .4f), 36); UI.T(new Rect(x + 2, yy + 88, 110, 24), o ? w.name.Split(' ')[0].Replace("Professora", "Inês").Replace("Dona", "Graça").TrimEnd(',') + (b ? "  ✓" : "") : "???", UI.PaperS, 15, TextAnchor.MiddleCenter); } y += 254; UI.T(new Rect(L.x, y, 480, 30), "Socorros de guincho: " + TowService.Jobs_, UI.PaperS, 19);
        var d = Barn.Def(sel); if (d == null) { UI.T(new Rect(R.x + 40, R.y + 260, 700, 100), "As fotos de antes e depois ficam coladas aqui.", UI.Hand, 27, TextAnchor.MiddleCenter); return; } var F_ = Barn.Of(d.id); var a = Barn.Pic(F_.before); var z = Barn.Pic(F_.after); float v = R.y; if (a) { Glued(new Rect(R.x, v + 6, 372, 232), a, "antes", -1.6f); if (z) Glued(new Rect(R.x + 398, v + 6, 372, 232), z, "depois", 1.4f); v += 286; } string tx = Barn.Text(d, F_); float th = UI.Height(tx, UI.Paper, R.width - 40); scrR = GUI.BeginScrollView(new Rect(R.x, v, R.width, R.yMax - v - 70), scrR, new Rect(0, 0, R.width - 30, th + 10)); GUI.Label(new Rect(0, 0, R.width - 40, th), tx, UI.Paper); GUI.EndScrollView(); if (F_.st < 4 && UI.Button(new Rect(R.x, R.yMax - 58, 280, 54), "Marcar no mapa", false, true, "map", 20)) { Barn.Mark_(d); Game.I.Close(); }
    }
    static void Glued(Rect r, Texture t, string cap, float turn) { var m = GUI.matrix; GUIUtility.RotateAroundPivot(turn, GUI.matrix.MultiplyPoint(new Vector3(r.center.x, r.center.y, 0))); UI.Rect(new Rect(r.x + 3, r.y + 4, r.width, r.height + 34), new Color(0, 0, 0, .18f)); UI.Rect(new Rect(r.x, r.y, r.width, r.height + 34), Kit.Hex("fbf6ea")); UI.Img(new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 14), t, null, ScaleMode.ScaleAndCrop); UI.T(new Rect(r.x, r.yMax - 2, r.width, 32), cap, UI.Hand, 21, TextAnchor.MiddleCenter); GUI.matrix = m; }
}
