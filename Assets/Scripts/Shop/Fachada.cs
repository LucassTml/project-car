using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Which looks of the workshop the player owns and which one is on. Bought once on the PC site "Fachada & Cia", changed for free afterwards.
public static class Estilos
{
    public static readonly HashSet<string> Owned = new HashSet<string> { "mecanica" };
    public static bool Has(string id) { return Look.Get(id).price <= 0 || Owned.Contains(id) || Creative.On; }
    public static bool Buy(string id) { var s = Look.Get(id); if (Has(id) || !Game.I.Pay(s.price, "Fachada & Cia: " + s.name)) return false; Owned.Add(id); Use(id); StoryBus.Fire("estilo:" + id, s.price); return true; }
    public static bool Use(string id) { if (!Has(id)) return false; Look.Set(id); Sfx.At("shutter", new Vector3(-2, 3, 8), .5f); return true; }
    [Serializable] class S { public List<string> own = new List<string>(); public string on = "mecanica"; }
    /// Saves from before version 13 have no entry: they start with Vovô's workshop.
    public static void Persist() { SaveGame.Register("estilo", () => JsonUtility.ToJson(new S { own = Owned.ToList(), on = Look.Id }), js => { var s = string.IsNullOrEmpty(js) ? new S() : JsonUtility.FromJson<S>(js); Owned.Clear(); Owned.Add("mecanica"); if (s.own != null) foreach (var o in s.own) if (Look.All.Any(x => x.id == o)) Owned.Add(o); Look.Set(string.IsNullOrEmpty(s.on) || !Has(s.on) ? "mecanica" : s.on); }); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Tests() { SelfTest.Do["fachada"] = () => { ComputerPanel.Show("fachada"); Game.I.Open(new ComputerPanel()); }; }
}

/// The site itself.
public partial class ComputerPanel
{
    static string fcMsg; static float fcT; static int fcPick = -1;
    static readonly string[][] FcWhat = {
        new[] { "Placa pintada à mão com quatro luminárias", "Azulejo verde, paredes creme e piso de cimento", "Escrivaninha de aço, sofá de couro e ventilador" },
        new[] { "Placa com quadriculado e números de porta", "Faixa laranja em volta da sala, piso claro", "Bancos de corrida, troféus, capacetes e mesa de pneu" },
        new[] { "Neon vermelho e azul", "Grafites, paredes escuras e fitas de luz", "Sofá de paletes, caixas de som e um semáforo que ninguém devolveu" },
        new[] { "Letras claras de alumínio", "Parede branca, piso epóxi e luz de hospital", "Armários brancos, bancada longa e sofá cinza" },
        new[] { "Neon rosa com coração e gatinho", "Cantinho rosa, tapete fofo e luzinhas", "Cadeira gamer, sofá, pelúcia e pôsteres da turma" } };
    void Fachada(Rect W)
    {
        UI.Rect(W, Kit.Hex("f3efe4")); Banner(new Rect(W.x, W.y, W.width, 84), "Fachada & Cia", "Visuais para oficina. Medimos, pintamos e penduramos a placa enquanto você toma um café.", "2f5a50", "c8862a");
        var L = Look.All; if (fcPick < 0 || fcPick >= L.Count) fcPick = L.FindIndex(x => x.id == Look.Id); var p = L[fcPick]; bool has = Estilos.Has(p.id), on = Look.Id == p.id;
        // big picture of the chosen one
        var big = new Rect(W.x + 18, W.y + 100, 800, 450); UI.Rect(new Rect(big.x - 4, big.y - 4, big.width + 8, big.height + 8), Color.white); var t = Resources.Load<Texture2D>("Pic/estilo_" + p.id); if (t) UI.Img(big, t, null, ScaleMode.ScaleAndCrop); if (on) { var tag = new Rect(big.x + 14, big.y + 14, 190, 36); UI.Rect(tag, Kit.Hex("1f7a34")); T(tag, "É o visual de hoje", 18, Color.white, TextAnchor.MiddleCenter, true); }
        float x = big.xMax + 26, w = W.xMax - x - 20, y = big.y - 4; T(new Rect(x, y, w, 44), p.name, 32, Kit.Hex("2f5a50"), TextAnchor.UpperLeft, true); y += 50; T(new Rect(x, y, w, 90), p.note, 20, Ink); y += H(p.note, 20, w) + 18;
        var fw = FcWhat[Mathf.Min(fcPick, FcWhat.Length - 1)]; foreach (var s in fw) { UI.Icon(new Rect(x, y - 1, 26, 26), "check", Money, 22); float h = H(s, 18, w - 34); T(new Rect(x + 34, y, w - 34, h + 6), s, 18, Ink); y += h + 12; } y += 8;
        T(new Rect(x, y, w, 40), has ? p.price <= 0 ? "Já é seu, de herança" : "Já é seu. Trocar é de graça" : Game.Brl(p.price), has ? 21 : 32, has ? Money : Kit.Hex("a8431c"), TextAnchor.UpperLeft, true); y += 50; var b = new Rect(x, y, Mathf.Min(w, 330), 50);
        if (on) Btn(b, "Em uso", false, false, 20, "check"); else if (has) { if (Btn(b, "Usar este visual", true, true, 20, "format_paint")) { Estilos.Use(p.id); Say_("Pronto! A equipe já foi embora e só deixou uma escada."); } }
        else if (Btn(b, "Comprar e instalar", true, Game.I.money >= p.price, 20, "shopping_bag")) { if (Estilos.Buy(p.id)) { Sfx.Play("xp_ding"); Say_("Instalado. A placa ficou reta, conferimos duas vezes."); } }
        if (!has && Game.I.money < p.price) T(new Rect(x, y + 58, w, 28), "Faltam " + Game.Brl(p.price - Game.I.money), 17, Grey); if (Time.unscaledTime < fcT) T(new Rect(x, y + 58, w, 60), fcMsg, 18, Money, TextAnchor.UpperLeft, true);
        // the five of them
        float cw = (W.width - 36) / L.Count; for (int i = 0; i < L.Count; i++) { var r = new Rect(W.x + 18 + i * cw, big.yMax + 22, cw - 12, W.yMax - big.yMax - 74); P(r, i == fcPick ? "card_h" : "card"); var im = new Rect(r.x + 8, r.y + 8, r.width - 16, Mathf.Min((r.width - 16) * .5625f, r.height - 72)); var q = Resources.Load<Texture2D>("Pic/estilo_" + L[i].id); if (q) UI.Img(im, q, null, ScaleMode.ScaleAndCrop); T(new Rect(r.x, im.yMax + 6, r.width, 26), L[i].name, 18, Ink, TextAnchor.MiddleCenter, true); T(new Rect(r.x, im.yMax + 32, r.width, 24), Look.Id == L[i].id ? "em uso" : Estilos.Has(L[i].id) ? "seu" : Game.Brl(L[i].price), 17, Estilos.Has(L[i].id) ? Money : Kit.Hex("a8431c"), TextAnchor.MiddleCenter); if (i == fcPick) UI.Rect(new Rect(r.x + 8, r.yMax - 6, r.width - 16, 3), Kit.Hex("c8862a")); if (UI.Hit(r, false)) { fcPick = i; Sfx.Play("xp_click", .6f); } }
        T(new Rect(W.x + 18, W.yMax - 34, W.width - 36, 26), "Comprou uma vez, é seu para sempre. Trocamos quantas vezes quiser. As cores dos menus vão junto.", 17, Grey);
    }
    static void Say_(string s) { fcMsg = s; fcT = Time.unscaledTime + 6; }
}
