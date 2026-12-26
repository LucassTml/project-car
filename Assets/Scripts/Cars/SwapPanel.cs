using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Planning an engine swap (Caio, Turbo & Cia) and used engines of the week (Seu Tião). Says what does not fit and why; the work is yours.
public class SwapPanel : IPanel
{
    readonly int page; static string carId = "", eng = ""; Vector2 sc; readonly float t0 = Time.unscaledTime; List<string> ids; string idsFor;
    public SwapPanel(int p) { page = p; } public void OnClose() { }
    static List<Car> Mine() { return Car.All.Where(c => c && c.owned || c && SwapJobs.Wants(c, null)).Take(7).ToList(); }
    public void Draw()
    {
        float o = UI.Pop(t0, .25f); UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.1f, .04f, .1f, .55f * o)); var W = new Rect(150, 60 + (1 - o) * 40, 1620, 960); UI.CreamPanel(W); if (UI.Close(W)) { Game.I.Close(); return; } if (page == 0) Plan(W); else Yard(W);
    }
    void Plan(Rect W)
    {
        var face = Cast.Chibi("caio", "think"); if (face) UI.Img(new Rect(W.x + 34, W.y + 10, 92, 92), face, null, ScaleMode.ScaleToFit); UI.T(new Rect(W.x + 136, W.y + 18, 900, 48), "Troca de motor", UI.PaperH, 38); UI.T(new Rect(W.x + 138, W.y + 66, 1200, 30), "\"Tudo encaixa em tudo. É só questão de esmerilhadeira. Brincadeira. Quase nada encaixa.\"", UI.PaperS, 20);
        var cars = Mine(); if (cars.Count == 0) { UI.T(new Rect(W.x, W.y + 400, W.width, 60), "Traga um carro seu primeiro.", UI.Hand, 30, TextAnchor.MiddleCenter); return; } var car = cars.Find(c => c.def.id == carId) ?? cars[0]; carId = car.def.id; float x = W.x + 40; foreach (var c in cars) { string nm = c.def.name.Split('"')[0].Trim(); float w = Mathf.Min(220, UI.Width(nm, UI.Bold) * .9f + 34); if (UI.Button(new Rect(x, W.y + 116, w, 46), nm, c == car, true, null, 17)) carId = c.def.id; x += w + 8; if (x > W.xMax - 230) break; }
        if (idsFor != carId) { idsFor = carId; sc = Vector2.zero; ids = PartDB.Engines.Values.Where(e => (car.Moto ? e.arch == "S" : e.arch != "S" || e.disp > .39f)).OrderBy(e => Swap.Blocked(car.def, e) == null ? 0 : 1).ThenBy(e => e.hp).Select(e => e.id).ToList(); if (!ids.Contains(eng)) eng = ids.Find(i => Swap.Blocked(car.def, PartDB.Engines[i]) == null && PartDB.Engines[i].hp > PartDB.Engines[car.def.Stock.engine].hp * 1.2f) ?? ids[0]; }
        var v = new Rect(W.x + 40, W.y + 180, 560, W.height - 214); sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, v.width - 24, ids.Count * 54)); for (int i = 0; i < ids.Count; i++)
        {
            var e = PartDB.Engines[ids[i]]; bool ok = Swap.Blocked(car.def, e) == null, on = eng == e.id; var r = new Rect(0, i * 54, v.width - 26, 48); float h = UI.Hover(r); UI.Chip(r, on ? new Color(1, .5f, .71f, .5f) : new Color(1, 1, 1, .35f + .3f * h), 10); UI.Icon(new Rect(8, r.y + 8, 32, 32), ok ? "check_circle" : "close", ok ? Kit.Hex("2f7a45") : Kit.Hex("b0304f"), 26); UI.T(new Rect(48, r.y, 360, 48), Swap.Name(e) + (e.id == car.def.engine ? "  (o atual)" : ""), UI.PaperS, 20, TextAnchor.MiddleLeft); UI.T(new Rect(r.xMax - 120, r.y, 108, 48), e.hp.ToString("F0") + " cv", UI.PaperS, 19, TextAnchor.MiddleRight); if (UI.Hit(r)) { eng = e.id; Sfx.Play("card"); }
        }
        GUI.EndScrollView();
        var q = new Rect(W.x + 640, W.y + 180, W.width - 680, W.height - 214); var en = PartDB.Engines[eng]; var why = Swap.Blocked(car.def, en); float y = q.y; UI.T(new Rect(q.x, y, q.width, 44), Swap.Name(en) + " no " + car.def.name, UI.PaperH, 30); y += 54; var pic = BookStage.EnginePic(eng); if (pic) UI.Img(new Rect(q.xMax - 330, y - 6, 330, 220), pic, null, ScaleMode.ScaleToFit);
        if (en.id == car.def.engine) { UI.T(new Rect(q.x, y, 560, 90), "É o motor que está nele.", UI.Paper, 24); return; }
        if (why != null) { UI.T(new Rect(q.x, y, 570, 200), why, UI.Paper, 24, TextAnchor.UpperLeft, Kit.Hex("b0304f")); return; }
        var n = Swap.Def(car.def, eng); float k0 = car.def.Stock.mass / PartDB.Engines[car.def.Stock.engine].hp, k1 = n.mass / en.hp; UI.T(new Rect(q.x, y, 570, 34), "Cada cavalo carrega " + k1.ToString("F1") + " kg. De fábrica eram " + k0.ToString("F1") + ".", UI.PaperS, 21); y += 44;
        foreach (var s in Swap.Notes(car.def, en)) { float h = UI.Height("• " + s, UI.Paper, 560); UI.T(new Rect(q.x, y, 570, h + 4), "• " + s + ".", UI.Paper, 21); y += h + 2; } y = Mathf.Max(y + 14, q.y + 300);
        UI.T(new Rect(q.x, y, q.width, 36), "O que essa troca pede", UI.PaperH, 25, TextAnchor.MiddleLeft, Kit.Hex("b0304f")); y += 42; var need = Swap.Need(car, en); foreach (var k in Swap.Kits)
        {
            if (k.id == "coxinsc" || k.id == "agua" && (car.Moto || !en.water || PartDB.Engines[car.def.Stock.engine].water) || car.Moto && !k.moto || k.id == "radg" && !en.water) continue; bool has = car.Mod(k.id) || k.id == "coxins" && car.Mod("coxinsc"), must = need.Contains(k); var r = new Rect(q.x, y, q.width, 78); UI.Chip(r, new Color(1, 1, 1, .5f), 12); UI.Icon(new Rect(r.x + 10, r.y + 16, 46, 46), k.icon, Kit.Hex(must ? "b0304f" : "7a5a6a"), 36); UI.T(new Rect(r.x + 68, r.y + 6, 560, 30), k.name + (has ? "" : must ? "   (sem isso não encaixa)" : "   (recomendado)"), UI.PaperH, 20); UI.T(new Rect(r.x + 68, r.y + 36, 600, 40), k.what, UI.PaperS, 16);
            if (has) UI.T(new Rect(r.xMax - 190, r.y, 176, 78), "já está no carro", UI.PaperS, 18, TextAnchor.MiddleRight); else if (UI.Button(new Rect(r.xMax - 214, r.y + 16, 200, 46), Game.Brl(ShopStock.Price("mod:" + k.id)), must, true, "local_shipping", 18) && Game.I.Pay(ShopStock.Price("mod:" + k.id), k.name)) { Deliveries.I.Add(new List<string> { "mod:" + k.id }, true); Game.I.Say("A Duda leva na oficina.", UI.Green); } y += 86;
        }
        UI.T(new Rect(q.x, q.yMax - 62, q.width, 60), (car.Moto || en.arch == "S" ? "" : "Em volta do motor ele ainda vai pedir peças da versão dele: " + string.Join(", ", Swap.Around(car.def, eng).Select(i => PartDB.Parts[i].F.title.ToLower())) + ". ") + "Motor inteiro, só com o Seu Tião ou de outro carro.", UI.PaperS, 18);
    }
    // ---------------- Seu Tião
    class Offer { public EngineSpec e; public float cond; public string key; public float km; }
    /// Five used engines a week.
    static List<Offer> Week() { int w = (Game.I.day - 1) / 7; var r = new System.Random(w * 131 + 17); var l = new List<Offer>(); var pool = PartDB.Engines.Values.Where(e => Swap.Price(e) < 24000).ToList(); while (l.Count < 5) { var e = pool[r.Next(pool.Count)]; double f = r.NextDouble(); if (l.Any(x => x.e == e) || Swap.Price(e) > 9000 && f > .22) continue; float c = .42f + (float)r.NextDouble() * .4f; l.Add(new Offer { e = e, cond = c, key = "swapeng_" + w + "_" + e.id, km = Mathf.Round((1.15f - c) * 260) * 1000 }); } return l; }
    static float Cost(Offer f, bool around) { return Mathf.Round(Swap.Price(f.e) * (.45f + .65f * f.cond) * (around ? 1.3f : 1) / 10) * 10; }
    List<Offer> week;
    void Yard(Rect W)
    {
        if (week == null) week = Week(); var face = Girl.Chibi("tiao", "happy"); if (face) UI.Img(new Rect(W.x + 34, W.y + 10, 92, 92), face, null, ScaleMode.ScaleToFit); UI.T(new Rect(W.x + 136, W.y + 18, 900, 48), "Motores do Seu Tião", UI.PaperH, 38); UI.T(new Rect(W.x + 138, W.y + 66, 1200, 30), "\"Testado eu não testei. Mas gira. Quase todos giram.\"   Chegam secos, no palete da oficina.", UI.PaperS, 20); bool room = SwapWorld.Free != null; float y = W.y + 124;
        foreach (var f in week)
        {
            var r = new Rect(W.x + 40, y, W.width - 80, 112); UI.Chip(r, new Color(1, 1, 1, .6f), 16); var pic = BookStage.EnginePic(f.e.id); if (pic) UI.Img(new Rect(r.x + 10, r.y + 4, 160, 104), pic, null, ScaleMode.ScaleToFit); UI.T(new Rect(r.x + 186, r.y + 14, 560, 36), f.e.title, UI.PaperH, 25); UI.T(new Rect(r.x + 186, r.y + 52, 620, 30), f.e.hp.ToString("F0") + " cv, " + f.e.fuel + ", uns " + f.km.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + " km. Estado: " + PartItem.Word(f.cond) + ".", UI.PaperS, 20);
            if (Story.Has(f.key)) UI.T(new Rect(r.xMax - 300, r.y, 280, 112), "já foi", UI.Hand, 28, TextAnchor.MiddleRight); else for (int k = 0; k < 2; k++) { bool ar = k == 1; if (ar && f.e.arch == "S") continue; float p = Cost(f, ar); if (UI.Button(new Rect(r.xMax - 500 + k * 250, r.y + 28, 236, 58), (ar ? "Com agregados " : "Só o motor ") + Game.Brl(p), !ar, room && Game.I.money >= p, null, 17) && Game.I.Pay(p, "Motor usado: " + Swap.Name(f.e))) { Story.Set(f.key); SwapWorld.Deliver(f.e.id, f.cond); if (ar) BoxItem.Make(Extras(f.e.id), SwapWorld.Pallets[0].t.position + new Vector3(-.6f, .3f, -1.2f)); Game.I.Say(Swap.Name(f.e) + " a caminho do palete.", UI.Green); } } y += 122;
        }
        UI.T(new Rect(W.x + 40, y + 2, 900, 30), room ? "Agregados: radiador, mangueiras, escapamento e o que mais ele usar em volta." : "Os paletes da oficina estão ocupados.", UI.PaperS, 18, null, room ? (Color?)null : Kit.Hex("b0304f")); y += 36; int i = 0; foreach (var p in SwapWorld.Pallets) { if (!p.m || p.quest != "") continue; float v = SwapWorld.Value(p.m); if (UI.Button(new Rect(W.x + 40 + i++ * 520, y, 500, 52), "Vender o " + Swap.Name(p.m.spec) + " do palete: " + Game.Brl(v), false, true, "sell", 18)) { SwapWorld.Sell(p); return; } }
    }
    /// Radiator, hoses, exhaust... for an engine, taken from the car it came in.
    public static List<string> Extras(string eng) { var d = PartDB.Cars.First(c => c.engine == eng); return PartDB.CarSlots(d).Where(s => s.cls == eng).Select(s => PartDB.Right(s).id).ToList(); }
}
