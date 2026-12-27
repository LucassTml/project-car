using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// Barn finds: six forgotten vehicles. Rumour, find, deal, tow home, rebuild, photograph, visit of the family, plaque, collector. The places are built in BarnSites.cs, the words are in Story/RoadBarns.cs.
public static class Barn
{
    /// 0 unknown, 1 rumour, 2 seen, 3 Hana's (still out there), 4 at the workshop, 5 restored, 6 the family came, 7 sold to the collector
    [Serializable] public class F { public string id; public int st, day, n; public bool key, half; public string before = "", after = ""; } [Serializable] class S { public List<F> f = new List<F>(); }
    static S s = new S(); public static F Of(string id) { var f = s.f.Find(x => x.id == id); if (f == null) s.f.Add(f = new F { id = id }); return f; } public static BarnDef Def(string id) { return RoadTalk.Barns.Find(b => b.id == id); } public const string Mark = "achado_"; static float t; static GameObject visitor, board; static string visitFor;
    public static int Found { get { return s.f.Count(x => x.st >= 2); } } public static int Restored { get { return s.f.Count(x => x.st >= 5); } }
    /// Hana's car that came from this find.
    public static Car CarOf(string id) { return Car.All.FirstOrDefault(c => c && c.owned && c.mods.Contains(Mark + id)); } public static BarnDef Of(Car c) { foreach (var m in c.mods) if (m.StartsWith(Mark)) return Def(m.Substring(Mark.Length)); return null; }

    public static void Persist()
    {
        s = new S(); SaveGame.Register("achados", () => JsonUtility.ToJson(s), j => { BarnSites.Clear(); if (visitor) UnityEngine.Object.Destroy(visitor); if (board) UnityEngine.Object.Destroy(board); visitor = board = null; s = string.IsNullOrEmpty(j) ? new S() : JsonUtility.FromJson<S>(j) ?? new S(); foreach (var c in Car.All) if (c && c.owned) { var b = Of(c); if (b != null) Dress(c, b); } });
        foreach (var b in RoadTalk.Barns) { var d = b; if (d.hint != null) Services.Add(d.hint, "Sabe de carro velho esquecido?", () => { Hear(d); var c = RoadTalk.C(d.hint + "_boato", "think: " + d.rumour + "\nhana: Vou dar uma olhada."); TalkPanel.Start(c, d.hint, Npc.Find(d.hint)); }, () => Of(d.id).st == 0 && (Story.Plain || Quests.Done("tutorial"))); if (d.owner != null) RoadLife.Cast_(d.ownerId, d.owner, d.model, d.dye, d.place); }
        Services.Add("helena", "Vender um achado restaurado", () => Game.I.Open(new BarnSale()), () => s.f.Any(x => x.st == 5 || x.st == 6)); StoryBus.OnEvent -= Bus; StoryBus.OnEvent += Bus; BarnSites.Clear();
    }
    static void Bus(string e, float v) { if (!e.StartsWith("tow_done:")) return; foreach (var b in RoadTalk.Barns) if (b.clue == e.Substring(9) && Of(b.id).st == 0) { Hear(b); var c = TowService.Calls_(b.clue); RoadLife.Chat(c.who, c.name, c.model, "think", b.rumour, "Foto nova no caderno [J], em Estrada"); } }
    public static void Hear(BarnDef b) { var f = Of(b.id); if (f.st > 0) return; f.st = 1; f.day = Game.I.day; Game.I.Say("Anotado no caderno [J], em Estrada: " + b.place + "?", UI.Yellow); Sfx.Play("card"); StoryBus.Fire("barn_rumour:" + b.id); }
    /// The moment she sees it: photograph "before".
    public static void See(BarnDef b, Car c) { var f = Of(b.id); if (f.st >= 2) return; f.st = 2; f.day = Game.I.day; f.before = Shot(c); Game.I.fade = .35f; Sfx.Play("click"); Game.I.Say("Achado! " + b.title + ", " + b.year + ". A foto está no caderno.", UI.Green); Sfx.Play("win", .7f); StoryBus.Fire("barn_found:" + b.id); }
    static string Shot(Car c) { var t2 = RoadLife.Photo(c, new Vector3(.8f, .28f, 1)); var js = Convert.ToBase64String(t2.EncodeToJPG(70)); UnityEngine.Object.Destroy(t2); return js; }
    static readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>(); public static Texture2D Pic(string data) { if (string.IsNullOrEmpty(data)) return null; string k = data.Length + data.Substring(data.Length / 2, 40); Texture2D p; if (pics.TryGetValue(k, out p) && p) return p; p = new Texture2D(2, 2); p.LoadImage(Convert.FromBase64String(data)); return pics[k] = p; }

    // ---------- the vehicle as it was left
    public static Car Make(BarnDef b, Vector3 pos, float yaw)
    {
        var c = Car.Create(PartDB.Car(b.car), pos, yaw, Kit.Hex(b.col)); c.Complete(.5f, .05f); var r = new System.Random(b.id.GetHashCode() & 0xffff); foreach (var id in b.miss) foreach (var a in new Assembly[] { c.motor, c }) { var q = a[id]; if (q == null || !q.part) continue; var it = a.Remove(q); it.gameObject.SetActive(false); UnityEngine.Object.Destroy(it.gameObject); }
        foreach (var a in new Assembly[] { c.motor, c }) foreach (var q in a.slots) if (q.part) { q.part.cond = q.def.fam == "wheel" ? .06f : Mathf.Clamp(b.cond + (float)(r.NextDouble() - .5) * .44f, .06f, .62f); q.torque = q.def.nm * (.4f + .6f * (float)r.NextDouble()); q.part.Refresh(); } c.motor.oil = .4f; c.motor.oilDirt = 1; c.motor.coolant = 0; c.fuel = 0; c.charge = 0; c.brakeFluid = .1f; c.dirt = 1; c.rust = .85f; c.odo = 40000 + r.Next(90000); c.mods.Add(Mark + b.id); Dress(c, b); return c;
    }
    /// Factory colours and badge of the special version. Also called for saved cars.
    public static void Dress(Car c, BarnDef b)
    {
        c.body.paint.SetColor("_Color2", Kit.Hex(b.col2)); if (!c.transform.Find("emblema")) { var t2 = Kit.Node(c.Moto ? c.lean : c.transform, Vector3.zero, "emblema").transform; if (!c.Moto) { var p = c.def.prof; foreach (int q in new[] { -1, 1 }) { var k = Kit.Box(t2, new Vector3(q * (c.def.wid / 2 - .012f), p[1] - .16f, p[5] + .18f), new Vector3(.012f, .05f, .20f), Kit.Mat(Kit.Hex("d8b050"), .8f, .9f), false); Kit.Text(t2, new Vector3(q * (c.def.wid / 2 - .004f), p[1] - .16f, p[5] + .18f), b.year, .038f, Kit.Hex("2a1a10"), new Vector3(0, -q * 90, 0)); } } }
        if (c.dirt > .6f && !c.transform.Find("folhas")) Leaves(c);
    }
    /// Straw, leaves and droppings lying on the car. They go with the first wash.
    static void Leaves(Car c)
    {
        var n = Kit.Node(c.Moto ? c.lean : c.transform, Vector3.zero, "folhas").transform; var r = new System.Random(c.def.id.GetHashCode() & 0xffff); Func<float, float, float> R = (a, b) => a + (float)r.NextDouble() * (b - a); var p = c.def.prof; string[] col = { "7a5a2c", "8f6b34", "5f4a28", "a88a4a", "4f5a2c" }; var mb = new MB[col.Length]; for (int i = 0; i < mb.Length; i++) mb[i] = new MB(); int N = c.Moto ? 26 : 150;
        for (int i = 0; i < N; i++) { float x = R(-.42f, .42f) * c.def.wid, z = R(-.46f, .46f) * c.def.len, y; if (c.Moto) { z = R(-.35f, .3f); x = R(-.07f, .07f); y = p[2] + .06f; } else if (z > p[5] + .05f) y = Mathf.Lerp(p[1], p[0], (z - p[5]) / Mathf.Max(.1f, c.def.len / 2 - p[5])) + .02f; else if (z < p[6] && z > p[7]) { y = c.def.hgt + .012f; x *= .72f; } else if (z < p[8] && c.def.kind != Kind.Van) y = Mathf.Lerp(p[3], p[4], (p[8] - z) / Mathf.Max(.1f, p[8] + c.def.len / 2)) + .02f; else continue; float a = R(0, 6.28f), l = R(.025f, .06f); var u = new Vector3(Mathf.Cos(a), R(-.15f, .15f), Mathf.Sin(a)) * l; var v = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * l * .45f; var o = new Vector3(x, y, z); mb[i % mb.Length].Quad(o - u, o + v, o + u, o - v, Vector3.up); }
        for (int i = 0; i < mb.Length; i++) if (mb[i].v.Count > 0) { var g = Kit.MeshObj(n, mb[i].Mesh(), Buildings.Dbl(col[i], .05f), Vector3.zero); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
    }
    /// She has it: from now on it is an ordinary car of hers, saved like the others.
    public static void Take(BarnDef b, Car c, string note) { var f = Of(b.id); if (f.st < 2) See(b, c); f.st = 3; c.owned = true; BarnSites.Opened(b.id); Game.I.Say(b.title + " é seu! " + note, UI.Green); Sfx.Play("win"); StoryBus.Fire("barn_mine:" + b.id, b.price); }
    /// What the owner wants, said and settled.
    public static void Deal(BarnDef b, Car c, Girl g)
    {
        var f = Of(b.id); if (!c) return; if (f.st >= 3) { TalkPanel.Start(RoadTalk.C(b.ownerId + "_oi", f.st >= 5 ? "love: Me contaram que ele está andando. Eu fui dormir sorrindo." : "happy: E aí, como vai o velhinho? Traga o guincho de costas, que ele sai no cabo."), b.ownerId, null, g); return; } if (f.st < 2) See(b, c);
        Action yes = () => TalkPanel.Start(RoadTalk.C(b.ownerId + "_sim", b.talkYes), b.ownerId, null, g, () => Take(b, c, "Traga o guincho.")), no = () => TalkPanel.Start(RoadTalk.C(b.ownerId + "_nao", b.talkNo), b.ownerId, null, g); string q = ""; var A = Story.Acts;
        if (b.deal == "pay") { q = "\n? Fechado: " + Game.Brl(b.price).Replace(",00", "") + " {act:_bsim}\n? Preciso juntar o dinheiro {act:_bnao}"; A["_bsim"] = () => { Game.I.Close(); if (Game.I.Pay(b.price, b.title)) yes(); }; A["_bnao"] = () => { Game.I.Close(); no(); }; }
        else if (b.deal.StartsWith("gift:")) { string it = b.deal.Substring(5); bool has = Story.V("g_" + it) > 0; q = has ? "\n? Trouxe o bolo de rolo {act:_bsim}\n? Já volto" : "\n? Vou atrás do bolo {act:_bnao}"; A["_bsim"] = () => { Game.I.Close(); Story.Add("g_" + it, -1); yes(); }; A["_bnao"] = () => { Game.I.Close(); no(); }; }
        else if (b.deal == "quiz") { q = f.half ? "\n? Mil e novecentos, como combinado {act:_bsim}\n? Já volto" : f.key ? "\n? Três mil e oitocentos, então {act:_bcaro}\n? Já volto" : "\n? Atrás, esfriado a ar, e grita porque está dando tudo {act:_bsim}\n? Na frente, e é falta de óleo {act:_bnao}\n? Embaixo do banco. Ela tem medo de altura {act:_bnao}"; A["_bsim"] = () => { Game.I.Close(); f.half = true; if (Game.I.Pay(b.price / 2, b.title)) yes(); }; A["_bnao"] = () => { Game.I.Close(); f.key = true; no(); }; A["_bcaro"] = () => { Game.I.Close(); if (Game.I.Pay(b.price, b.title)) yes(); }; }
        else if (b.deal == "oil") { var h = Game.I.player.held as FluidItem; bool has = h && h.type.StartsWith("oil") && h.litres > .8f; q = has ? "\n? Aqui está o óleo, Mestre {act:_bsim}\n? Já volto" : "\n? Já trago a lata de óleo {act:_bnao}"; A["_bsim"] = () => { Game.I.Close(); var p = Game.I.player; var k = p.held; if (k) { p.Drop(); UnityEngine.Object.Destroy(k.gameObject); } yes(); }; A["_bnao"] = () => { Game.I.Close(); no(); }; }
        TalkPanel.Start(RoadTalk.C(b.ownerId + "_trato", (Story.Has("met_" + b.ownerId) ? b.talk.Substring(b.talk.LastIndexOf('\n') + 1) : b.talk) + q), b.ownerId, null, g); Story.Set("met_" + b.ownerId);
    }

    // ---------- after the rescue
    /// Null = done, otherwise the first thing that is still missing.
    public static string Left(Car c) { if (!c || !c.motor) return "falta o motor"; var l = c.Faults(); if (l.Count > 0) return l[0] + (l.Count > 1 ? " e mais " + (l.Count - 1) : ""); if (c.dirt > .2f) return "lavar"; if (c.rust > .15f) return "funilaria: tirar a ferrugem (no computador, em Estrada, ou com uma pintura nova)"; if (!c.motor.running) return "ligar o motor"; return null; }
    public static void Tick(float dt)
    {
        BarnSites.Tick(dt); t -= dt; if (t > 0) return; t = .8f; var p = Game.I.player.transform.position; foreach (var f in s.f)
        {
            if (f.st < 3 || f.st > 6) continue; var c = CarOf(f.id); if (!c) continue; var b = Def(f.id); Color pc; if (f.st > 3 && paint.TryGetValue(f.id, out pc) && pc != c.Paint) c.rust = 0; /* a new coat of paint starts on bare metal */ paint[f.id] = c.Paint; if (c.dirt < .45f) { var l = c.transform.Find("folhas") ?? (c.Moto ? c.lean.Find("folhas") : null); if (l) UnityEngine.Object.Destroy(l.gameObject); }
            if (f.st == 3 && TowRig.Carrying(c) == null && (c.transform.position - Layout.Workshop).magnitude < 32) { f.st = 4; f.day = Game.I.day; Game.I.Say(b.title + " chegou em casa. Agora é com você.", UI.Green); StoryBus.Fire("barn_home:" + f.id); }
            if (f.st == 4 && (c.transform.position - p).magnitude < 14 && Left(c) == null) { f.st = 5; f.day = Game.I.day; f.after = Shot(c); Game.I.fade = .35f; Sfx.Play("click"); Game.I.rep = Mathf.Min(100, Game.I.rep + 6); Game.I.Say(b.title + " restaurado! O antes e depois está no caderno.", UI.Green); Sfx.Play("win"); StoryBus.Fire("barn_restored:" + f.id); }
            if (f.st == 5 && !visitor && Game.I.day > f.day && Game.I.hour > 9 && Game.I.hour < 18.5f && (p - Layout.Workshop).magnitude < 40) Visit(f, b);
        }
        if (visitor && (visitFor == null || Of(visitFor).st != 5) && (visitor.transform.position - p).magnitude > 25) { UnityEngine.Object.Destroy(visitor); visitor = null; } int n = s.f.Count(x => x.st >= 6); if (n > 0 && (!board || board.name != "placas" + n)) Plaques(n);
    }
    static readonly Dictionary<string, Color> paint = new Dictionary<string, Color>();
    /// Body shop: rust out, primer on, the original colour back.
    public static float BodyPrice(Car c) { return Mathf.Round((350 + c.rust * 1400) * (c.Moto ? .5f : 1) / 10) * 10; } public static void Body(Car c) { if (!Game.I.Pay(BodyPrice(c), "Funilaria: " + c.def.name)) return; c.rust = 0; Sfx.Play("bolt"); Game.I.Say("Lata lixada, massa, primer e a cor original de volta.", UI.Green); }
    static void Visit(F f, BarnDef b) { visitFor = f.id; var at = new Vector3(4.6f, .02f, 4.9f); at.y = RoadLife.Ground(at); visitor = RoadLife.Person(b.visitId, b.visit, b.visitModel, b.visitDye, at, 330, Pose.HandsBehind, () => f.st == 5 ? "[E] Falar com " + b.visit : null, () => { var g = visitor.GetComponentInChildren<Girl>(); TalkPanel.Start(RoadTalk.C(b.visitId + "_visita", b.family), b.visitId, null, g, () => { if (f.st != 5) return; f.st = 6; if (g) g.pose = Pose.Wave; Game.I.Say("Placa nova na parede da oficina: " + b.plaque, UI.Yellow); Sfx.Play("card"); Game.I.rep = Mathf.Min(100, Game.I.rep + 3); StoryBus.Fire("barn_family:" + f.id); }); }); Game.I.Say(b.visit + " está na porta da oficina.", UI.Yellow); Sfx.Play("horn", .4f, 1.2f); }
    public static Vector3 WallAt = new Vector3(-8.86f, 2.36f, 11.32f); public static float WallYaw = 90;
    static void Plaques(int n)
    {
        if (board) UnityEngine.Object.Destroy(board); board = Kit.Node(null, WallAt, "placas" + n, new Vector3(0, WallYaw, 0)); var w = board.transform; Kit.Box(w, new Vector3(0, 0, .02f), new Vector3(1.6f, 1.12f, .035f), Kit.Pbr("wooden_planks", 1.2f, Kit.Hex("8a5a38"), .8f), false); Kit.Text(w, new Vector3(0, .47f, .045f), "ACHADOS", .11f, Kit.Hex("ffe6b0"), new Vector3(0, 180, 0)); int i = 0; foreach (var f in s.f) if (f.st >= 6) { var b = Def(f.id); float y = .32f - i * .145f; Kit.Box(w, new Vector3(0, y, .045f), new Vector3(1.46f, .115f, .012f), Kit.Mat(Kit.Hex("d8b050"), .75f, .9f), false); Kit.Text(w, new Vector3(0, y, .054f), b.plaque, .048f, Kit.Hex("2a1a10"), new Vector3(0, 180, 0)); i++; }
    }
    public static bool Sell(string id) { var f = Of(id); var c = CarOf(id); if (!c || f.st < 5) return false; if (TowRig.Carrying(c) != null || c == Game.I.player.car) { Game.I.Say("Desça do carro e tire ele do guincho primeiro."); return false; } float v = Value(id); RoadLife.Scrap(c); f.st = 7; Game.I.Earn(v, "Colecionadora: " + Def(id).title); Game.I.Say("Helena mandou buscar o carro com luvas de pelica.", UI.Yellow); StoryBus.Fire("barn_sold:" + id, v); return true; }
    public static float Value(string id) { var c = CarOf(id); if (!c) return 0; float k = 1 - Mathf.Min(.4f, c.Faults().Count * .05f) - c.rust * .2f - c.dirt * .1f; return Mathf.Round(Def(id).sell * k / 100) * 100; }
    public static IEnumerable<BarnDef> ForSale { get { return RoadTalk.Barns.Where(b => { var f = Of(b.id); return (f.st == 5 || f.st == 6) && CarOf(b.id); }); } }
    /// Tracker text: only for a find that waits to be fetched and lies close by.
    /// Something bought still waits to be fetched: then the tow truck is lent for it.
    public static bool Waiting { get { foreach (var f in s.f) if (f.st == 3) return true; return false; } }
    public static string Hint(out string head, out Vector3? at) { head = null; at = null; var p = Game.I.player.transform.position; foreach (var f in s.f) if (f.st == 3) { var c = CarOf(f.id); if (c && (c.transform.position - p).magnitude < 90 && TowRig.Carrying(c) == null) { head = Def(f.id).title; at = c.transform.position + Vector3.up * 1.8f; return "Leve para a oficina com o guincho, ou peça transporte no computador."; } } return null; }

    // ---------- pages: PC and notebook show the same
    static int sel; public static string StateText(F f) { switch (f.st) { case 1: return "boato"; case 2: return "encontrado"; case 3: return "buscar"; case 4: return "em restauração"; case 5: return "restaurado"; case 6: return "placa na parede"; case 7: return "com a Helena"; } return "???"; }
    public static void Page(Rect q)
    {
        ComputerPanel.T(new Rect(q.x, q.y, q.width, 40), "Achados", 28, null, TextAnchor.UpperLeft, true); ComputerPanel.T(new Rect(q.x, q.y + 40, q.width, 30), "Carros esquecidos da região. Pergunte por aí, siga as fotos e olhe atrás das portas.", 18, Kit.Hex("5e5b50")); var l = RoadTalk.Barns; for (int i = 0; i < l.Count; i++) { var f = Of(l[i].id); var r = new Rect(q.x, q.y + 84 + i * 66, 400, 60); if (ComputerPanel.Btn(r, (f.st >= 2 ? l[i].title : f.st == 1 ? l[i].place + "?" : "???") + "\n<size=15>" + StateText(f) + "</size>", sel == i, true, 18)) sel = i; }
        var b = l[sel]; var F_ = Of(b.id); float x = q.x + 430, w = q.width - 430, y = q.y + 84; if (F_.st == 0) { ComputerPanel.T(new Rect(x, y + 60, w, 100), "Ninguém falou deste ainda. Os vizinhos sabem de tudo, é só perguntar.", 20, Kit.Hex("5e5b50"), TextAnchor.UpperCenter); return; }
        var a = Pic(F_.before); var z = Pic(F_.after); float pw = (w - 14) / 2, ph = pw * .625f; if (a) { UI.Img(new Rect(x, y, pw, ph), a, null, ScaleMode.ScaleAndCrop); ComputerPanel.T(new Rect(x, y + ph + 2, pw, 24), "antes", 16, Kit.Hex("5e5b50"), TextAnchor.UpperCenter); } if (z) { UI.Img(new Rect(x + pw + 14, y, pw, ph), z, null, ScaleMode.ScaleAndCrop); ComputerPanel.T(new Rect(x + pw + 14, y + ph + 2, pw, 24), "depois", 16, Kit.Hex("5e5b50"), TextAnchor.UpperCenter); } y += a ? ph + 34 : 0; ComputerPanel.T(new Rect(x, y, w, 60), Text(b, F_), 18); y += ComputerPanel.H(Text(b, F_), 18, w) + 16; if (F_.st >= 5 && F_.st < 7 && CarOf(b.id)) if (ComputerPanel.Btn(new Rect(x, Mathf.Min(y, q.yMax - 56), 380, 50), "Vender à Helena: " + Game.Brl(Value(b.id)), false, true, 18)) Sell(b.id); if (F_.st == 4) { var rc = CarOf(b.id); if (rc && rc.rust > .15f && ComputerPanel.Btn(new Rect(x, Mathf.Min(y, q.yMax - 56), 420, 50), "Funilaria, tirar a ferrugem: " + Game.Brl(BodyPrice(rc)), true, true, 18, "build")) Body(rc); } if (F_.st <= 2) if (ComputerPanel.Btn(new Rect(x, Mathf.Min(y, q.yMax - 56), 300, 50), "Marcar no mapa", true, true, 18, "map")) Mark_(b);
    }
    public static string Text(BarnDef b, F f) { string r = f.st == 1 ? b.told + "\n\n\"" + b.rumour + "\"" : "<b>" + b.title + ", " + b.year + "</b>\n" + b.special + "\n\n" + b.tale + (b.letter != null && f.st >= 3 ? "\n\n" + b.letter : ""); if (f.st == 4) { var c = CarOf(b.id); if (c) r += "\n\n<b>Falta: </b>" + (Left(c) ?? "nada!"); } if (f.st >= 6) r += "\n\nPlaca: " + b.plaque; return r; }
    /// The rumour only knows the area; once seen, the exact place.
    public static void Mark_(BarnDef b) { var p = BarnSites.At(b.id); if (Of(b.id).st < 2) { var r = new System.Random(b.id.GetHashCode()); p += new Vector3((float)r.NextDouble() * 70 - 35, 0, (float)r.NextDouble() * 70 - 35); } Route.To(p); Game.I.Say("Caminho marcado" + (Of(b.id).st < 2 ? ", mais ou menos. Procure por perto." : "."), UI.Yellow); }
    public static void TestSet(string id, int st) { Of(id).st = st; }
}

/// Helena looks at restored finds and names a price.
public class BarnSale : IPanel
{
    public void OnClose() { }
    public void Draw()
    {
        var l = Barn.ForSale.ToList(); var p = new Rect(460, 200, 1000, 180 + Mathf.Max(1, l.Count) * 116); UI.CreamPanel(p); UI.T(new Rect(p.x + 50, p.y + 28, 800, 50), "Helena escolhe com cuidado", UI.PaperH, 34); if (UI.Close(p)) { Game.I.Close(); return; } if (l.Count == 0) UI.T(new Rect(p.x + 50, p.y + 100, 900, 60), "\"Traga um achado pronto, querida, e conversamos.\"", UI.Paper, 22);
        for (int i = 0; i < l.Count; i++) { var r = new Rect(p.x + 50, p.y + 96 + i * 116, 900, 106); UI.Chip(r, new Color(1, 1, 1, .6f), 12); var t = Barn.Pic(Barn.Of(l[i].id).after); if (t) UI.Img(new Rect(r.x + 8, r.y + 8, 144, 90), t, null, ScaleMode.ScaleAndCrop); UI.T(new Rect(r.x + 170, r.y + 12, 430, 34), l[i].title + ", " + l[i].year, UI.PaperH, 24); UI.T(new Rect(r.x + 170, r.y + 46, 430, 50), l[i].plaque, UI.PaperS, 17); if (UI.Button(new Rect(r.xMax - 262, r.y + 24, 246, 58), Game.Brl(Barn.Value(l[i].id)), true)) { Barn.Sell(l[i].id); return; } }
    }
}
