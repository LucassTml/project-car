using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// One very rare part: fits like any other of its family, but is better, and has a past.
public class RareDef { public string id, fam, cls, tag, name, what, story, engine; public int price, set = 1; public float power, grip, brake, cool = 1, mass = 1; public PartDef Def { get { return PartDB.Parts["rara." + id]; } } }

/// The rare parts and the hunt: about one turns up every two weeks, somewhere, for a few days. Nobody sells them on purpose.
public static class Rare
{
    public static readonly RareDef[] All = {
        new RareDef { id = "weber48", fam = "carb", cls = "vwcarb", tag = "gasolina", name = "Dupla de corrida 48 para boxer", power = .15f, price = 9800, engine = "f27", what = "Carburador duplo enorme para motor boxer a gasolina.", story = "Veio num engradado de laranja, sem nota. Dizem que andou num Puma que só sabia fazer curva para a esquerda." },
        new RareDef { id = "quadrijet", fam = "carb", cls = "carb", tag = "gasolina", name = "Quadrijet de pista", power = .13f, price = 11500, engine = "v302", what = "Quatro bocas para motor em linha ou V8 a gasolina. As duas últimas só acordam no fundo.", story = "A etiqueta da vistoria ainda está colada: \"aprovado, mas eu fiquei de olho\". A assinatura não se lê." },
        new RareDef { id = "comando", fam = "camshaft", cls = "ap", name = "Comando 312 graus do AP", power = .13f, price = 7600, engine = "gmf2", what = "Comando bravo para o VW AP. A marcha lenta embola. O resto compensa.", story = "Retificado à mão por alguém que assinava só com um peixinho gravado na ponta do eixo. Existem três. Ou diziam que existiam três." },
        new RareDef { id = "cab16", fam = "head", cls = "ap", name = "Cabeçote de 16 válvulas do AP", power = .20f, price = 16800, engine = "s50", what = "Cabeçote importado de dezesseis válvulas que aceita o bloco do AP.", story = "Entrou no país dentro de uma mala, enrolado em toalha de hotel. A toalha se perdeu. O cabeçote, quase." },
        new RareDef { id = "dimensionado", fam = "exmanifold", cls = "gm6", name = "Coletor 6x2 dimensionado do Opala", power = .12f, price = 8900, engine = "v318", what = "Seis canos do mesmo comprimento, para o 4100 respirar em ritmo.", story = "Curvado com areia quente dentro do cano, um por um. Quem fez jurou que nunca mais. Cumpriu." },
        new RareDef { id = "kadron", fam = "exhaust", cls = "vw", name = "Escape esportivo de época do Fusca", power = .08f, price = 4800, engine = "ap", what = "Cromado, de duas saídas, som de domingo.", story = "Passou trinta anos embrulhado em jornal. A manchete falava do preço do feijão." },
        new RareDef { id = "magnesio", fam = "fanshroud", cls = "vw", name = "Capela de magnésio do boxer", power = .03f, cool = 1.45f, mass = .995f, price = 7200, engine = "gmf2", what = "Capela levíssima que sopra quase metade a mais de ar no boxer.", story = "Magnésio pega fogo, avisa o papel dobrado lá dentro. Embaixo, outra letra respondeu: \"não se ela funcionar\"." },
        new RareDef { id = "magneto", fam = "distributor", cls = "vw", name = "Magneto de avião agrícola", power = .07f, price = 6400, engine = "cht", what = "Ignição de motor de avião adaptada para o boxer. Faísca forte em qualquer giro.", story = "Pulverizou algodão por vinte safras. Depois ninguém mais achou o avião. Só o magneto." },
        new RareDef { id = "roda71", fam = "wheel", cls = "uni", set = 4, name = "Roda de magnésio de 71", grip = .08f, mass = .97f, price = 3600, engine = "d16", what = "Jogo de quatro rodas leves. Servem em qualquer carro.", story = "Cada uma tem um número riscado por dentro: 2, 7, 2, 7. O Vovô fez uma cara estranha quando viu a foto." },
        new RareDef { id = "rali", fam = "shocksF", cls = "uni", name = "Amortecedores de rali", grip = .08f, price = 6900, engine = "b6", what = "Par dianteiro a gás. Engole valeta e devolve asfalto.", story = "Atravessaram um rali inteiro num carro que não atravessou. Foram a única coisa que chegou." },
        new RareDef { id = "prototipo", fam = "brakesF", cls = "uni", name = "Pastilhas de protótipo", brake = .40f, price = 5600, engine = "gmf2", what = "Mordem frio, mordem quente, mordem sempre.", story = "Na caixa está escrito \"amostra, não vender\". Alguém obedeceu por muito tempo." },
        new RareDef { id = "quatro1", fam = "exhaust", cls = "moto", name = "Escape 4 em 1 artesanal", power = .11f, price = 4300, engine = "m600", what = "Cano feito à mão para moto. Leve, alto e sem um pingo de vergonha.", story = "O soldador fazia grade de janela. Fez um escape só, para o casamento da filha. Ela foi de moto." } };
    public static RareDef Get(string id) { foreach (var r in All) if (r.id == id) return r; return null; }
    public static RareDef Of(PartDef d) { foreach (var r in All) if (d.id.Length == r.id.Length + 5 && d.id.EndsWith(r.id)) return r; return null; }
    /// Called once from PartDB.Init.
    public static void Register() { foreach (var r in All) PartDB.Parts["rara." + r.id] = new PartDef { id = "rara." + r.id, fam = r.fam, cls = r.cls, tag = r.tag, name = r.name, note = r.what, rare = true, price = r.price, quality = r.fam == "wheel" || r.fam == "shocksF" || r.fam == "brakesF" ? 1.35f : 1.4f, mass = PartDB.Fam[r.fam].mass * .8f }; }

    // ---------------- the hunt
    public class Place { public string id, region, find; public string[] say; }
    /// Where a part can turn up. The rumour names a region, never the pile.
    public static readonly Place[] Places = {
        new Place { id = "patio", region = "ferro-velho", find = "Embaixo de uma porta de Corcel, enrolada num macacão:", say = new[] { "tiao|Comprei um lote de um galpão que fechou. Nem olhei tudo. Tinha uma coisa brilhando no meio, ou era sol.", "duda|Passei no Tião e tinha um caminhão descarregando tralha de oficina antiga. Tralha boa, eu acho." } },
        new Place { id = "celeiro", region = "sítio", find = "Atrás do feno, dentro de um saco de ração:", say = new[] { "neide|Meu cunhado limpou a garagem dele e largou tudo aqui no sítio. Diz que tem peça. Eu digo que tem rato.", "lara|Tem uns ferros velhos no celeiro da mãe que não são de trator. A galinha está chocando em cima de um." } },
        new Place { id = "paiol", region = "Estrada da Serra", find = "Debaixo de uma lona dura de tão velha:", say = new[] { "taina|Lá na serra tem um paiol abandonado. Ontem tinha marca de pneu na porta. Hoje não tem ninguém.", "zoe|Um cliente meu jura que o tio guardava peça de corrida num barraco na beira da serra. O tio não confirma. O tio já morreu." } },
        new Place { id = "rancho", region = "praia", find = "Dentro de uma caixa de isca, que ainda cheira a isca:", say = new[] { "marina|O rancho dos pescadores lá na praia vai ser esvaziado. Tem rede, remo e uma caixa que ninguém consegue levantar.", "batista|Teve um pescador aqui que corria de carro antes de correr de onda. As coisas dele ficaram no rancho." } },
        new Place { id = "feira", region = "feira do fim de semana", find = "No fundo da banca, entre um ferro de passar e um rádio:", say = new[] { "nelson|Fim de semana tem banca de antiguidade perto da feira. Tem um sujeito novo que não sabe o preço do que vende.", "ligia|Vi uma peça de carro no meio dos bules, na banca de sábado. Achei que fosse um bule feio." } },
        new Place { id = "lote", region = "Pátio de Leilões", find = "No fundo do lote, com a etiqueta \"diversos\":", say = new[] { "marcelo|Dou-lhe uma dica: os lotes fechados desta semana vieram de uma oficina de competição. Dou-lhe duas: eu não disse nada.", "renata|O banco mandou a leilão as coisas de um preparador que quebrou. Tudo em caixa fechada, sem lista." } },
        new Place { id = "cliente", region = "clientes", find = "", say = new[] { "tereza|Tem gente na vila que deve favor para o seu avô há trinta anos. Trabalhe direito que uma hora alguém lembra." } } };
    [Serializable] class Data { public string cur = "", place = "", clue = "", clueWho = ""; public int until, pile, last, day, lot = -1; public bool told; public List<string> found = new List<string>(), gone = new List<string>(), dug = new List<string>(); }
    static Data d = new Data(); static float tellT = 200;
    public static bool Found(string id) { return d.found.Contains(id); } public static bool Gone(string id) { return d.gone.Contains(id); } public static int Count { get { return d.found.Count; } }
    public static string Clue { get { return d.told && d.cur != "" ? d.clue : ""; } } public static string ClueWho { get { return d.clueWho; } } public static string TestCur { get { return d.cur + "@" + d.place + "#" + d.pile; } }
    public static Place Now { get { return d.cur == "" ? null : Places.First(p => p.id == d.place); } } public static bool Weekend { get { return Shelf.Weekday(Game.I.day) >= 5; } }
    public static void Init() { SaveGame.Register("rare", () => JsonUtility.ToJson(d), js => { d = string.IsNullOrEmpty(js) ? new Data() : JsonUtility.FromJson<Data>(js); tellT = 200; if (d.day == 0) d.day = Game.I.day; }); StoryBus.OnEvent -= Bus; StoryBus.OnEvent += Bus; }

    /// A new morning. Roughly one part in two weeks, gone again after a few days.
    public static void Morning(int day)
    {
        for (; d.day < day; d.day++) { d.dug.Clear(); if (d.cur != "") { if (d.day + 1 > d.until) Clear(); continue; } if (d.day + 1 < 4 || d.day + 1 - d.last < 4 || UnityEngine.Random.value > .085f) continue; var left = All.Where(r => !Found(r.id)).ToList(); if (left.Count == 0) continue; Spawn(left[UnityEngine.Random.Range(0, left.Count)].id, Places[UnityEngine.Random.Range(0, Places.Length)].id, d.day + 1); }
    }
    static void Clear() { d.cur = d.place = d.clue = d.clueWho = ""; d.told = false; d.last = d.day; }
    public static void Spawn(string id, string place, int day)
    {
        var p = Places.First(x => x.id == place); d.cur = id; d.place = place; d.pile = UnityEngine.Random.Range(0, 97); d.until = day + UnityEngine.Random.Range(3, 6); if (place == "feira" || place == "lote") d.until = day + 7; if (place == "cliente") d.until = day + 9; d.told = false; tellT = UnityEngine.Random.Range(60, 420); var q = p.say[UnityEngine.Random.Range(0, p.say.Length)].Split('|'); d.clueWho = q[0]; d.clue = UnityEngine.Random.value < .7f ? q[1] : "";
    }
    /// Somebody mentions it, once, when Hana has a moment. Three in ten come without any word.
    public static void Tick(float dt) { if (d.cur == "" || d.told || d.clue == "") return; tellT -= dt; if (tellT > 0 || Game.I.Busy || Game.I.hour < 7 || Game.I.hour > 21) return; d.told = true; Game.I.Speak(Cast.Name(d.clueWho), d.clue, Cast.Face(d.clueWho)); }
    /// Turning over a pile. Every pile once a day.
    public static bool Dug(string pile) { return d.dug.Contains(pile); }
    public static RareDef Dig(string place, int pile, int piles, Vector3 at)
    {
        string k = place + pile; if (d.dug.Contains(k)) return null; d.dug.Add(k); if (d.place != place || d.cur == "" || d.pile % piles != pile) return null; return Win(at);
    }
    static RareDef Win(Vector3 at)
    {
        var r = Get(d.cur); var p = Now; if (!Found(r.id)) d.found.Add(r.id); Clear(); if (p != null && p.find != "") Game.I.Say(p.find, UI.Cream); Give(r.id, at); Game.I.Say(r.name + "!!", UI.Yellow); Sfx.Play("win"); Game.I.rep = Mathf.Min(100, Game.I.rep + 1); StoryBus.Fire("rare:" + r.id); return r;
    }
    /// Puts the part into the world and into the collection.
    public static Carryable Give(string id, Vector3 at) { var r = Get(id); if (!Found(id)) d.found.Add(id); d.gone.Remove(id); return r.set > 1 ? (Carryable)BoxItem.Make(Enumerable.Repeat(r.Def.id, r.set).ToList(), at) : PartItem.Make(r.Def, UnityEngine.Random.Range(.72f, .92f), at); }
    /// The sealed lot at the auction yard: one every three days, never a promise.
    public static int Lot { get { return Game.I.day / 3; } } public static bool LotSold { get { return d.lot == Lot; } }
    public static bool OpenLot(Vector3 at)
    {
        d.lot = Lot; var pool = PartDB.Parts.Values.Where(x => !x.rare && x.price > 30 && x.mass < 15).ToList(); int n = UnityEngine.Random.Range(3, 6); for (int i = 0; i < n; i++) PartItem.Make(pool[UnityEngine.Random.Range(0, pool.Count)], UnityEngine.Random.Range(.2f, .9f), at + new Vector3((i - n / 2) * .45f, .4f, .5f)); if (d.place != "lote" || d.cur == "") return false; Win(at + new Vector3(0, .6f, -.5f)); return true;
    }
    static void Bus(string e, float v)
    {
        if (d.place != "cliente" || d.cur == "" || v < 1 || !e.StartsWith("job_done:") || UnityEngine.Random.value > .4f) return; Win(new Vector3(6.1f, 1.35f, 10.8f)); Game.I.Say("Em cima do balcão, com um bilhete: \"Era para o seu avô. Fica com você.\"", UI.Cream);
    }
    // ---------------- the collector
    /// Loose rare parts near Hana or in the workshop. A wheel set counts when all four are there.
    public static List<RareDef> Loose() { return All.Where(r => Items(r).Count > 0 || Boxes(r) != null).ToList(); }
    static List<PartItem> Items(RareDef r) { var l = PartWatch.All.OfType<PartItem>().Where(i => i && i.slot == null && i.gameObject.activeInHierarchy && i.def == r.Def).ToList(); return l.Count >= r.set ? l.Take(r.set).ToList() : new List<PartItem>(); }
    static BoxItem Boxes(RareDef r) { return PartWatch.All.OfType<BoxItem>().FirstOrDefault(b => b && b.gameObject.activeInHierarchy && b.parts.Count(i => i == r.Def.id) >= r.set); }
    public static float Offer(RareDef r) { return Mathf.Round(r.price * r.set * (r.set > 1 ? .8f : 1.25f) * (1 + .04f * Story.HeartLevel("helena")) / 50) * 50; }
    public static void HandOver(RareDef r)
    {
        var l = Items(r); if (l.Count > 0) foreach (var i in l) { if (Game.I.player.held == i) Game.I.player.held = null; UnityEngine.Object.Destroy(i.gameObject); } else { var b = Boxes(r); if (!b) return; b.parts.RemoveAll(i => i == r.Def.id); if (b.parts.Count == 0) { if (Game.I.player.held == b) Game.I.player.held = null; UnityEngine.Object.Destroy(b.gameObject); } } if (!d.gone.Contains(r.id)) d.gone.Add(r.id); Story.Love("helena", 3); StoryBus.Fire("rare_sold:" + r.id);
    }
    /// For the developer tools: name, description, action.
    public static void Dev_(Action<string, string, Action> D)
    {
        foreach (var x in All) { var r = x; D("rara.trazer:" + r.id, "Peça rara na sua frente: " + r.name, () => { var p = Game.I.player; Give(r.id, p.transform.position + p.transform.forward * .9f + Vector3.up); }); } foreach (var x in Places) { var p = x; D("rara.esconder:" + p.id, "Esconder uma peça rara: " + p.region, () => { var l = All.Where(r => !Found(r.id)).ToList(); if (l.Count == 0) return; Spawn(l[UnityEngine.Random.Range(0, l.Count)].id, p.id, Game.I.day); tellT = 1; Game.I.Say(d.cur + " em " + p.region + ", monte " + d.pile); }); }
        foreach (var x in PartDB.Engines.Values) { var e = x; D("motor.palete:" + e.id, "Motor completo no palete: " + e.title, () => { if (!SwapWorld.Deliver(e.id, .9f)) Game.I.Say("Paletes ocupados."); }); } D("troca.kits", "Todos os kits de troca no carro mais perto", () => { var p = Game.I.player.transform.position; var c = Car.All.Where(q => q).OrderBy(q => (q.transform.position - p).sqrMagnitude).FirstOrDefault(); if (c) foreach (var k in Swap.Kits) if (k.id != "coxinsc" && c.ModBlocked(k.id) == null) c.AddMod(k.id, false); });
    }
}
