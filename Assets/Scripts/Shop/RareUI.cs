using System.Linq;
using UnityEngine;

/// The collection in the notebook: silhouettes until a part was found.
public partial class Notebook
{
    void Rares()
    {
        UI.T(new Rect(L.x, L.y, 500, 36), "Raridades  (" + Rare.Count + "/" + Rare.All.Length + ")", UI.PaperH, 27); if (Rare.Get(sel) == null) sel = Rare.All[0].id; const float W = 164, H = 158;
        for (int i = 0; i < Rare.All.Length; i++)
        {
            var r = Rare.All[i]; bool f = Rare.Found(r.id); var c = new Rect(L.x + i % 3 * (W + 8), L.y + 46 + i / 3 * (H + 8), W, H); float h = UI.Hover(c); UI.Chip(c, sel == r.id ? new Color(1, .5f, .71f, .5f) : new Color(1, 1, 1, .4f + .3f * h), 12); Pic(new Rect(c.x + 10, c.y + 6, W - 20, 108), r, f); UI.T(new Rect(c.x + 4, c.y + 114, W - 8, 42), f ? r.name : "???", UI.PaperS, 15, TextAnchor.MiddleCenter); if (UI.Hit(c)) sel = r.id;
        }
        var s = Rare.Get(sel); bool got = Rare.Found(s.id); UI.Chip(new Rect(R.x, R.y + 4, 330, 250), new Color(1, 1, 1, .55f), 14); Pic(new Rect(R.x + 20, R.y + 16, 290, 226), s, got); GUI.BeginGroup(new Rect(R.x + 356, R.y, R.width - 356, 300)); float v = Par(6, got ? s.name : "???", got ? s.what : "Peça de " + PartDB.Fam[s.fam].cat.ToLower() + ". É só o que eu sei.", R.width - 366); if (got) Par(v, null, Gain(s), R.width - 366); GUI.EndGroup();
        GUI.BeginGroup(new Rect(R.x, R.y + 276, R.width, 470)); v = 0; if (got) { v = Par(v, "De onde veio", s.story, R.width - 30); v = Par(v, null, Rare.Gone(s.id) ? "Hoje mora na coleção da Helena." : "Está comigo. A Helena, da garagem de clássicos, paga bem por peças assim.", R.width - 30); } else v = Par(v, null, "Peças assim não se compram. Aparecem: no fundo de um lote, atrás do feno, numa banca de domingo. Quem procura todo dia não acha. Quem para de procurar também não.", R.width - 30);
        v = Mathf.Max(v + 10, 250); var g = new Rect(0, v, R.width - 20, 170); UI.Chip(g, new Color(1, .82f, .42f, .4f)); UI.T(new Rect(24, v + 10, 500, 34), "Boatos", UI.PaperH, 24); string cl = Rare.Clue; UI.T(new Rect(24, v + 48, g.width - 48, 116), cl != "" ? Cast.Name(Rare.ClueWho) + ": \"" + cl + "\"" : "Ninguém comentou nada nos últimos dias.", UI.Hand, 23); GUI.EndGroup();
    }
    static void Pic(Rect r, RareDef d, bool found) { var t = PartIcon.Get(d.Def); if (t) UI.Img(r, t, found ? (Color?)null : new Color(.16f, .08f, .15f, .92f), ScaleMode.ScaleToFit); else UI.Icon(r, "help", new Color(.3f, .15f, .25f, .5f), 50); }
    public static string Gain(RareDef r)
    {
        string s = ""; System.Action<string> A = x => s += (s == "" ? "" : ", ") + x; if (r.power > 0) A("+" + Mathf.RoundToInt(r.power * 100) + "% de potência"); if (r.grip > 0) A("+" + Mathf.RoundToInt(r.grip * 100) + "% de aderência"); if (r.brake > 0) A("+" + Mathf.RoundToInt(r.brake * 100) + "% de freio"); if (r.cool > 1) A("+" + Mathf.RoundToInt(r.cool * 100 - 100) + "% de refrigeração"); if (r.mass < 1) A("carro mais leve"); return s + ".";
    }
}
/// Helena buys, or trades for an engine.
public class CollectorPanel : IPanel
{
    readonly float t0 = Time.unscaledTime; System.Collections.Generic.List<RareDef> l; public void OnClose() { }
    public void Draw()
    {
        if (l == null) l = Rare.Loose(); float o = UI.Pop(t0, .25f); UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.1f, .04f, .1f, .55f * o)); var W = new Rect(360, 130, 1200, 800); UI.CreamPanel(W); if (UI.Close(W)) { Game.I.Close(); return; } var f = Girl.Chibi("helena", l.Count > 0 ? "love" : "think"); if (f) UI.Img(new Rect(W.x + 34, W.y + 14, 110, 110), f, null, ScaleMode.ScaleToFit); UI.T(new Rect(W.x + 160, W.y + 26, 800, 50), "A luva branca da Helena", UI.PaperH, 38); UI.T(new Rect(W.x + 162, W.y + 80, 900, 34), l.Count > 0 ? "\"Não encoste mais nela. Quer dizer, ela é sua. Mas não encoste.\"" : "\"Traga alguma coisa que não esteja em catálogo nenhum. E que não esteja parafusada num carro.\"", UI.PaperS, 21);
        for (int i = 0; i < l.Count && i < 4; i++)
        {
            var r = l[i]; var q = new Rect(W.x + 40, W.y + 150 + i * 152, W.width - 80, 140); UI.Chip(q, new Color(1, 1, 1, .6f), 18); var t = PartIcon.Get(r.Def); if (t) UI.Img(new Rect(q.x + 10, q.y + 10, 180, 120), t, null, ScaleMode.ScaleToFit); UI.T(new Rect(q.x + 206, q.y + 12, 560, 38), r.name + (r.set > 1 ? "  (jogo de " + r.set + ")" : ""), UI.PaperH, 25); UI.T(new Rect(q.x + 206, q.y + 54, 470, 80), r.story, UI.PaperS, 17); float p = Rare.Offer(r); var e = PartDB.Engines[r.engine];
            if (UI.Button(new Rect(q.xMax - 420, q.y + 12, 400, 54), "Vender por " + Game.Brl(p), true, true, "sell", 19)) { Rare.HandOver(r); Game.I.Earn(p, "Raridade: " + r.name); l = null; return; } if (UI.Button(new Rect(q.xMax - 420, q.y + 74, 400, 54), "Trocar por um motor " + Swap.Name(e), false, SwapWorld.Free != null, "swap_horiz", 18)) { Rare.HandOver(r); SwapWorld.Deliver(r.engine, .88f); Game.I.Say(Swap.Name(e) + " a caminho do palete da oficina.", UI.Green); l = null; return; }
        }
    }
}
