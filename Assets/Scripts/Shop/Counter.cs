using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Buying over the counter: what you pay for is in your hands at once. Akemi sells every part and fluid, Rafa wheels, brakes and suspension, the petrol station fluids, Turbo & Cia the upgrade kits. A little dearer than ordering on the computer, but without waiting.
public class CounterPanel : IPanel
{
    class Shop { public string id, name, line, who, col; public string[] cats; public float mark; }
    static readonly Shop[] Shops = {
        new Shop { id = "akemi", name = "AutoPeças Akemi", line = "\"Fala a peça e o carro. O resto eu sei.\"", who = "akemi", col = "7a2f5a", mark = 1.08f },
        new Shop { id = "borracharia", name = "Borracharia do Rafa", line = "\"Roda, freio, mola. Se encosta no chão, é comigo.\"", who = "rafa", col = "2f3f8f", cats = new[] { "Suspensão e freios" }, mark = 1.05f },
        new Shop { id = "posto", name = "Posto Ipê: loja de óleo", line = "\"Óleo, água, fluido... e pão de queijo, mas esse é no outro balcão.\"", who = "yumi", col = "2f8f5a", cats = new[] { "Fluidos e segurança" }, mark = 1.1f },
        new Shop { id = "turbo", name = "Turbo & Cia", line = "\"Pressão por atacado, juízo no varejo.\"", who = "caio", col = "c02f63", cats = new[] { "Preparação", "Fluidos e segurança" }, mark = 1.05f } };
    readonly Shop s; readonly List<string> bag = new List<string>(); string cat, q = ""; static string who = ""; Vector2 sc, sb; readonly float t0 = Time.unscaledTime; List<string> list; string key = "";
    static readonly Dictionary<string, List<string>> need = new Dictionary<string, List<string>>();
    public CounterPanel(string shop, string category = null) { s = Shops.First(x => x.id == shop); cat = category ?? (s.cats == null ? "O que falta" : s.cats[0]); need.Clear(); boxed.Clear(); }
    public void OnClose() { }
    static int Price(string id, Shop s) { return Mathf.RoundToInt(ShopStock.Price(id) * s.mark); }

    /// The engine of a car, also while it is still on the stand.
    static Motor MotorOf(Car c) { return c.motor ? c.motor : (c == Campaign.Gol || c == Projects.Cur) && Workshop.OnStand ? Workshop.OnStand : null; }
    /// Parts that are missing or worn out on the cars you are working on, in the version that fits.
    static int have; static readonly List<string> boxed = new List<string>();
    static List<string> Need(Car c)
    {
        List<string> l; if (need.TryGetValue(c.GetInstanceID().ToString(), out l)) return l; l = new List<string>(); have = 0; var loose = PartWatch.All.OfType<PartItem>().Where(i => i && i.slot == null && i.gameObject.activeInHierarchy && i.cond > .35f && (i.transform.position - Layout.Workshop).sqrMagnitude < 900).ToList(); boxed.Clear(); foreach (var bx in PartWatch.All.OfType<BoxItem>()) if (bx) foreach (var id in bx.parts) boxed.Add(id); var m0 = MotorOf(c); foreach (var a in new Assembly[] { m0, c }) if (a) foreach (var x in a.slots) { if (x.part && x.Cond > .35f && x.RightTag) continue; var own = loose.Find(i => i.def.fam == x.def.fam && i.def.cls == x.def.cls && (x.def.want == null || i.def.tag == x.def.want)); if (own) { loose.Remove(own); have++; continue; } var bi = boxed.Find(i => PartDB.Parts.ContainsKey(i) && PartDB.Parts[i].fam == x.def.fam && PartDB.Parts[i].cls == x.def.cls && (x.def.want == null || PartDB.Parts[i].tag == x.def.want)); if (bi != null) { boxed.Remove(bi); have++; continue; } var f = PartDB.Parts.Values.Where(p => p.fam == x.def.fam && p.cls == x.def.cls && (x.def.want == null || p.tag == x.def.want)).OrderBy(p => p.price).FirstOrDefault(); if (f != null) l.Add(f.id); }
        if (m0) { var m = m0; if (m.oil < m.spec.oilCap * .7f || m.oilDirt > .75f) l.Add("oil:" + m.spec.oil); if (m.spec.water && m.coolant < m.spec.coolCap * .7f) l.Add("coolant"); } if (!c.Moto && c.brakeFluid < .5f) l.Add("brake"); if (c.fuel < 4) l.Add(c.fuelType); l.RemoveAll(i => !PartDB.Parts.ContainsKey(i) && ShopStock.X(i) == null); return need[c.GetInstanceID().ToString()] = l;
    }
    List<Car> Mine() { return Car.All.Where(c => c && (c.owned || Jobs.I && c == Jobs.I.car)).OrderBy(c => c == (Jobs.I ? Jobs.I.car : null) ? 0 : 1).Take(5).ToList(); }
    static string Id(Car c) { return c.GetInstanceID().ToString(); }
    void Fill(Car c)
    {
        string k = cat + "|" + q + "|" + (c ? c.GetInstanceID() : 0); if (k == key && list != null) return; key = k; sc = Vector2.zero; IEnumerable<string> ids; var fs = c ? ComputerPanel.Fits(c.def) : null; System.Func<string, IEnumerable<string>> In_ = t => t == "Preparação" ? Car.Mods.Where(m => !c || c.ModBlocked(m.id) == null).Select(m => "mod:" + m.id) : t == "Fluidos e segurança" ? ShopStock.Extras.Where(e => ShopStock.Shown(e.id, s.id)).Select(e => e.id) : PartDB.Parts.Values.Where(p => !p.rare && (t == "Tudo" || p.F.cat == t) && (fs == null || fs.Contains(p.fam + "." + p.cls))).Select(p => p.id);
        if (q != "") { var ql = ComputerPanel.Plain(q); var all = s.cats == null ? In_("Tudo").Concat(In_("Fluidos e segurança")) : s.cats.SelectMany(In_); ids = all.Where(i => ComputerPanel.Plain(ShopStock.Name(i) + (PartDB.Parts.ContainsKey(i) ? " " + PartDB.Parts[i].F.pt + " " + PartDB.Parts[i].F.title : "")).Contains(ql)); } else if (cat == "O que falta") ids = (c ? Need(c) : Mine().SelectMany(Need)).GroupBy(i => i).Select(g => g.Key); else ids = In_(cat); list = ids.OrderBy(i => Shelf.Left(this.s.id, i) > 0 ? 0 : 1).ToList();
    }
    public void Draw()
    {
        float o = UI.Pop(t0, .25f); UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.1f, .04f, .1f, .55f * o)); var W = new Rect(130, 50 + (1 - o) * 40, 1660, 980); UI.CreamPanel(W); UI.Rect(new Rect(W.x + 24, W.y + 98, W.width - 48, 4), Kit.Hex(s.col)); var face = Girl.Chibi(s.who, bag.Count > 0 ? "happy" : "think"); if (face) UI.Img(new Rect(W.x + 34, W.y + 6, 92, 92), face, null, ScaleMode.ScaleToFit); UI.T(new Rect(W.x + 136, W.y + 16, 800, 46), s.name, UI.PaperH, 36, null, Kit.Hex(s.col)); UI.T(new Rect(W.x + 138, W.y + 62, 900, 30), s.line + (Shelf.Endless ? "" : "   Chega mercadoria <b>" + Shelf.NextText + "</b>."), UI.PaperS, 19); if (UI.Close(W)) { Game.I.Close(); return; }
        var cars = Mine(); if (who != "*" && cars.All(c => Id(c) != who)) who = cars.Count > 0 ? Id(cars[0]) : "*"; var car = who == "*" ? null : cars.FirstOrDefault(c => Id(c) == who);
        var cats = s.cats != null ? s.cats.ToList() : new[] { "O que falta" }.Concat(PartDB.Fam.Values.Select(f => f.cat).Distinct()).Concat(new[] { "Fluidos e segurança" }).ToList(); var q2 = UI.Field(new Rect(W.x + 30, W.y + 118, 250, 46), q, 24, "Buscar peça..."); if (q2 != q) q = q2; for (int i = 0; i < cats.Count; i++) { var r = new Rect(W.x + 30, W.y + 176 + i * 45, 250, 41); bool on = q == "" && cats[i] == cat; float h = UI.Hover(r); if (on) UI.Chip(r, Kit.Hex(s.col), 8); else if (h > 0) UI.Chip(r, new Color(.35f, .15f, .25f, .10f * h), 8); int n = cats[i] == "O que falta" && car ? Need(car).Count : 0; UI.T(new Rect(r.x + 14, r.y, 230, 41), cats[i] + (n > 0 ? "  (" + n + ")" : ""), UI.PaperS, 20, TextAnchor.MiddleLeft, on ? Color.white : Kit.Hex("4a2a3f")); if (UI.Hit(r)) { cat = cats[i]; q = ""; } }
        float x = W.x + 300; UI.T(new Rect(x, W.y + 118, 80, 46), "Para:", UI.PaperS, 20, TextAnchor.MiddleLeft); x += 62; foreach (var c in cars) { string nm = c.def.name.Split('"')[0].Trim(); float w = Mathf.Min(210, UI.Width(nm, UI.Bold) * .9f + 34); if (UI.Button(new Rect(x, W.y + 118, w, 46), nm, who == Id(c), true, null, 17)) who = Id(c); x += w + 8; if (x > W.x + 1090) break; } if (UI.Button(new Rect(x, W.y + 118, 110, 46), cat == "O que falta" ? "Todos" : "Qualquer", who == "*", true, null, 17)) who = "*"; Fill(car);
        var v = new Rect(W.x + 300, W.y + 176, 960, W.height - 206); if (list.Count == 0) UI.T(new Rect(v.x, v.y + 120, v.width, 80), q != "" ? "Nada com esse nome para este carro. Tente \"Qualquer\"." : cat == "O que falta" ? car ? "Não falta nada no " + car.def.name.Split('"')[0].Trim() + ". Se ele não anda, o defeito é outro." : "Não falta nada em nenhum dos seus carros." : "Nada desta prateleira serve neste carro.", UI.Paper, 24, TextAnchor.MiddleCenter);
        sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, v.width - 24, (list.Count + 2) / 3 * 232)); for (int i = 0; i < list.Count; i++)
        {
            var r = new Rect(i % 3 * 312, i / 3 * 232, 302, 222); if (r.yMax < sc.y || r.y > sc.y + v.height) continue; string id = list[i]; PartDef pd; PartDB.Parts.TryGetValue(id, out pd); var ex = pd == null ? ShopStock.X(id) : null; float h = UI.Hover(r); UI.Chip(r, Color.Lerp(Kit.Hex("f3e6cd"), Kit.Hex("fff7e6"), h), 10); var ic = pd != null ? PartIcon.Get(pd) : null; if (ic) UI.Img(new Rect(r.x + 60, r.y + 4 - h * 3, 182, 116), ic, null, ScaleMode.ScaleToFit); else if (ex != null) UI.Icon(new Rect(r.x, r.y + 8, r.width, 104), ex.icon, Kit.Hex(s.col), 66);
            UI.T(new Rect(r.x + 10, r.y + 118, 282, 52), ShopStock.Name(id), UI.PaperS, 17, TextAnchor.MiddleCenter, Kit.Hex("3a1f3f")); UI.T(new Rect(r.x + 14, r.y + 174, 120, 38), Game.Brl(Price(id, s)), UI.PaperH, 23, TextAnchor.MiddleLeft, Kit.Hex("2f7a45")); int n = 0; foreach (var b in bag) if (b == id) n++; int left = Shelf.Left(s.id, id) - n;
            if (!Shelf.Endless) { string lt = left + n == 0 ? "ESGOTADO" : left == 0 ? "era a última" : left == 1 ? "última" : "tem " + left; float lw = UI.Width(lt, UI.PaperS) * .8f + 18; UI.Chip(new Rect(r.xMax - lw - 8, r.y + 8, lw, 26), Kit.Hex(left + n == 0 ? "8a4a4a" : left <= 1 ? "b8742a" : "4a7a55"), 8); UI.T(new Rect(r.xMax - lw - 8, r.y + 7, lw, 26), lt, UI.PaperS, 15, TextAnchor.MiddleCenter, Color.white); if (left + n == 0) UI.Rect(new Rect(r.x + 4, r.y + 4, r.width - 8, 112), new Color(.95f, .9f, .82f, .45f)); }
            if (left + n == 0) { bool ask = Shelf.Asked(s.id, id); if (UI.Button(new Rect(r.xMax - 146, r.y + 174, 136, 40), ask ? "Reservada" : "Reservar", false, !ask, ask ? "check" : "schedule", 16)) Shelf.Ask(s.id, id); }
            else if (UI.Button(new Rect(r.xMax - 146, r.y + 174, 136, 40), n > 0 ? "Mais (" + n + ")" : "Pegar", n > 0, left > 0 && !(ShopStock.Single(id) && (n > 0 || Scanner.Owned)), "add_shopping_cart", 16)) bag.Add(id);
            if (pd != null && cars.Count > 1) UI.T(new Rect(r.x + 8, r.y + 100, 286, 20), string.Join("  •  ", ComputerPanel.FitsFor(id).Select(b => b.name).Distinct().Take(3)), UI.PaperS, 14, TextAnchor.MiddleCenter, Kit.Hex(s.col));
        }
        GUI.EndScrollView();
        if (cat == "O que falta" && q == "" && have > 0) UI.T(new Rect(W.x + 24, W.yMax - 78, 262, 66), "Outras " + have + " já estão soltas\npela oficina: segure [X] lá.", UI.PaperS, 16, TextAnchor.MiddleLeft, Kit.Hex("7a2f5a"));
        // the basket
        var k = new Rect(W.x + 1276, W.y + 118, 356, W.height - 146); UI.Chip(k, Kit.Hex("fff9ec"), 10); UI.T(new Rect(k.x + 18, k.y + 8, 320, 40), "No balcão", UI.PaperH, 25); var gr = bag.GroupBy(b => b).ToList(); sb = GUI.BeginScrollView(new Rect(k.x + 12, k.y + 54, k.width - 18, k.height - 268), sb, new Rect(0, 0, k.width - 44, gr.Count * 52)); for (int i = 0; i < gr.Count; i++) { UI.T(new Rect(4, i * 52, 240, 50), gr[i].Count() + "x " + ShopStock.Name(gr[i].Key), UI.PaperS, 16, TextAnchor.MiddleLeft); if (UI.Button(new Rect(k.width - 90, i * 52 + 7, 42, 36), "", false, true, "remove", 16)) { bag.Remove(gr[i].Key); break; } } GUI.EndScrollView();
        float tot = 0; foreach (var b in bag) tot += Price(b, s); var hands = Game.I.player.held; UI.T(new Rect(k.x + 18, k.yMax - 206, 320, 44), "Total  " + Game.Brl(tot), UI.PaperH, 28, null, Kit.Hex("2f7a45")); if (cat == "O que falta" && q == "" && UI.Button(new Rect(k.x + 14, k.yMax - 156, k.width - 28, 54), "Pegar o que tiver da lista", false, list.Count > 0, "playlist_add", 18)) { bag.Clear(); int miss = 0; foreach (var id in car ? Need(car) : cars.SelectMany(Need).ToList()) if (Shelf.Left(s.id, id) > bag.Count(b => b == id)) bag.Add(id); else miss++; if (miss > 0) Game.I.Say(miss + (miss == 1 ? " peça está esgotada" : " peças estão esgotadas") + " aqui. Reserve para " + Shelf.NextText + " ou peça no computador: lá tem de tudo."); }
        if (UI.Button(new Rect(k.x + 14, k.yMax - 92, k.width - 28, 72), hands ? "Largue o que está segurando" : bag.Count == 1 ? "Pagar e levar na mão" : "Pagar e levar na caixa", true, bag.Count > 0 && !hands, "shopping_bag", 20)) Buy(tot);
    }
    public List<string> TestNeed(Car c) { need.Clear(); boxed.Clear(); return Need(c); }
    public int TestCount() { if (s.cats == null) cat = "Ignição"; Fill(null); return list.Count; }
    public void TestBuy(Car c, int n) { bag.Clear(); bag.AddRange(Need(c).Take(n)); while (bag.Count < n) bag.Add("coolant"); float t = 0; foreach (var b in bag) t += Price(b, s); Buy(t); }
    void Buy(float tot)
    {
        if (!Game.I.Pay(tot, s.name)) return; var p = Game.I.player; var at = p.transform.position + Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward * .7f + Vector3.up; Carryable c = bag.Count == 1 && !ShopStock.Single(bag[0]) ? ShopStock.Spawn(bag[0], at) : BoxItem.Make(new List<string>(bag), at); foreach (var b in bag) { Shelf.Take(s.id, b); StoryBus.Fire("counter:" + b); } StoryBus.Fire("counter_buy:" + s.id, tot); Game.I.Close(); p.Pick(c); Sfx.Play("cash"); Game.I.Say(bag.Count == 1 && !ShopStock.Single(bag[0]) ? "É só levar. " + ShopStock.Name(bag[0]) + "." : "Tudo na caixa. [Q] abre, de preferência no chão da oficina.", UI.Green);
    }

    /// Things to press E on in a shop: the counter and the shelves.
    public static void Place(Transform dyn, string shop, Transform n)
    {
        System.Action<Vector3, Vector3, string, string> Z = (at, size, text, c) => { var t = Kit.Trigger(dyn, Vector3.zero, size, "balcao_" + shop).transform; t.position = n.TransformPoint(at); t.rotation = n.rotation; Simple.On(t.gameObject, () => "[E] " + text, p => Game.I.Open(new CounterPanel(shop, c)), 3.2f); };
        if (shop == "akemi") { Z(new Vector3(-1, 1.28f, 4.42f), new Vector3(2.7f, .34f, .5f), "Comprar peças no balcão (leva na hora)", null); Z(new Vector3(2.0f, .8f, 1.7f), new Vector3(1.0f, 1.3f, 1.0f), "Ver óleos e fluidos", "Fluidos e segurança"); Z(new Vector3(4.05f, 1.3f, 4.0f), new Vector3(.4f, 1.9f, 1.7f), "Ver a prateleira de peças do motor", "Parte de baixo"); Z(new Vector3(-4.05f, 1.3f, 2.6f), new Vector3(.4f, 1.9f, 1.7f), "Ver a prateleira de elétrica", "Elétrica"); }
        else Z(new Vector3(1.75f, 1.35f, 5.8f), new Vector3(.8f, .5f, .5f), "Comprar rodas, freios e molas (leva na hora)", null);
    }
    /// Shop owners sell too when you talk to them.
    public static void Owners() { foreach (var x in new[] { "akemi:akemi:Comprar peças no balcão", "rafa:borracharia:Comprar rodas e freios", "yumi:posto:Comprar óleo e fluidos", "caio:turbo:Comprar kits de preparação" }) { var q = x.Split(':'); Services.Add(q[0], q[2], () => { Game.I.Close(); Game.I.Open(new CounterPanel(q[1])); }); } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reg() { SelfTest.Do["counter"] = () => Game.I.Open(new CounterPanel("akemi")); SelfTest.Do["counter2"] = () => Game.I.Open(new CounterPanel("turbo")); }
}
