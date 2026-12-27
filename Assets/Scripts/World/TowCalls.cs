using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// One breakdown somewhere on the map. The hand-written ones live in Story/RoadTalk.cs, the others are rolled in TowService.Roll.
[Serializable] public class TowCall
{
    public string id = "", who = "", name = "", model = "ped01", car = "uno", col = "f4f4f0", road = "", dest = "oficina", fault = "battery", text = "", twist = ""; public int dye, side = 1, day, order; public float at, bonus, par, d1, d2, t; public string[] faults = new string[0]; public Vector3 pos; public float yaw, roll; public bool night, rain, pos_;
    /// 0 waiting on the PC, 1 on the way, 2 load it, 3 drive it, 4 unload it, 5 talk and be paid
    public int stage; public Job job; public string carText = "";
}
/// The tow business: the truck (rented, then your own), the calls, the way through a job, the bill, and the paid competition.
public static class TowService
{
    public const float RentJob = 60, RentDay = 120, Price = 46000;
    [Serializable] class S { public TowCall cur; public bool has, rented, told; public List<TowCall> offers = new List<TowCall>(); public List<string> done = new List<string>(); public RoadLife.CarS truck, car; public int jobs, day, loadIx = -1, straps; public bool aboard, back; public Vector3 loadPos; public string loadDef = ""; public List<RoadLife.CarS> yard = new List<RoadLife.CarS>(); public List<Job> yardJob = new List<Job>(); public float next = 240, earned; public int fuelDay; }
    static S s = new S(); public static TowCall Cur { get { return s.has ? s.cur : null; } } public static List<TowCall> Offers { get { return s.offers; } } public static int Jobs_ { get { return s.jobs; } } public static float Earned { get { return s.earned; } } public static bool Rented { get { return s.rented; } }
    static Car truck, stranded; static GameObject person; static Girl girl; static float tick, dmg0; static readonly List<Car> yard = new List<Car>(), gone = new List<Car>(); static bool riding;
    public static Car Stranded { get { return stranded; } } public static GameObject Person { get { return person; } } public static bool DoneCall(string id) { return s.done.Contains(id); } public static int DoneCount { get { return s.done.Count; } }

    // ---------- the truck
    public static Car OwnTruck { get { return Car.All.FirstOrDefault(c => c && c.owned && c.def.id == TowRig.Id); } }
    public static Car Truck { get { var o = OwnTruck; if (o) return o; return truck; } } public static TowRig Rig { get { return TowRig.Of(Truck); } }
    public static string WantFuel { get { return stranded ? stranded.fuelType : Game.I.player.car ? Game.I.player.car.fuelType : "gasolina"; } }
    /// A free stretch of kerb in front of the workshop, long enough for the truck.
    static Vector3 Kerb(float need, float step = 6.5f) { var at = new Vector3(-10.5f, .15f, 5.7f); for (int i = 0; i < 9 && Car.All.Any(c => c && (c.transform.position - at).magnitude < need + c.def.len * .3f); i++) at += Vector3.left * step; return at; }
    static Car NewTruck(bool own) { var c = Car.Create(TowRig.Def, Kerb(5.4f), 90); c.Complete(.92f, .05f); c.fuel = 48; c.owned = own; TowRig.Of(c); Sfx.At("horn", c.transform.position, .7f, .75f); return c; }
    public static bool Buy() { if (OwnTruck) return false; if (!Game.I.Pay(Price, "Chevrolet C-40 Plataforma")) return false; if (truck) { truck.owned = true; truck = null; s.rented = false; } else NewTruck(true); Game.I.Say("O guincho é seu! Está na frente da oficina.", UI.Green); StoryBus.Fire("car_bought:" + TowRig.Id); return true; }
    /// Rent it for the day (your own errands) or for one job.
    public static bool Rent(bool job) { if (Truck) return true; if (!job && !Game.I.Pay(RentDay, "Aluguel do guincho por um dia")) return false; truck = NewTruck(false); s.rented = true; s.day = Game.I.day; Game.I.Say("O guincho alugado está na frente da oficina.", UI.Yellow); return true; }
    public static bool GiveBack() { if (!truck) return true; var r = Rig; if (r.load || r.hooked) { Game.I.Say("Tem um carro no guincho. Descarregue antes de devolver.", UI.Yellow); return false; } if (Game.I.player.car == truck) { Game.I.Say("Saia do guincho primeiro."); return false; } RoadLife.Scrap(truck); truck = null; s.rented = false; Game.I.Say("Guincho devolvido. Obrigada por não riscar."); return true; }

    // ---------- another tow service: any car of yours, brought to the workshop for money
    public static float OtherPrice(Car c) { return Mathf.Round((90 + Vector3.Distance(c.transform.position, Layout.Workshop) * .32f + c.def.mass * .02f) / 10) * 10; }
    public static IEnumerable<Car> Far { get { return Car.All.Where(c => c && c.owned && (c.transform.position - Layout.Workshop).magnitude > 45 && TowRig.Carrying(c) == null && c != Game.I.player.car); } }
    public static bool Other(Car c) { if (!c || TowRig.Carrying(c)) return false; if (!Game.I.Pay(OtherPrice(c), "Guincho do Tião: " + c.def.name)) return false; var at = Kerb(c.def.len > 6 ? 5.4f : 3.6f, 5.4f); c.lifted = false; c.Place(at, 90); if (!c.Moto) c.Hand(true); Game.I.hour = Mathf.Min(23.9f, Game.I.hour + .3f); Game.I.Say("O Seu Tião deixou o " + c.def.name + " na porta da oficina.", UI.Yellow); Sfx.Play("horn", .5f, .8f); StoryBus.Fire("tow_other:" + c.def.id); return true; }

    // ---------- calls
    public static void Persist()
    {
        s = new S(); Game.I.OnNewDay += () => { s.offers.RemoveAll(o => o.id == "" && o.day < Game.I.day - 1); if (s.rented && Cur == null && truck && s.day < Game.I.day) { if (Rig.load == null && Rig.hooked == null && Game.I.player.car != truck) { RoadLife.Scrap(truck); truck = null; s.rented = false; Game.I.Say("A locadora buscou o guincho de madrugada."); } } };
        SaveGame.Register("guincho", Save, Load);
    }
    public static bool Ready { get { return !Creative.On && (Story.Plain ? Test : Quests.Done("tutorial") && Game.I.jobsDone >= 2); } } public static bool Test;
    /// A new call: first the written ones in their order, in between and afterwards anything.
    public static void Next(bool written = true)
    {
        if (s.offers.Count >= 4) return; TowCall c = null; if (written) c = RoadTalk.Calls.FirstOrDefault(x => !s.done.Contains(x.id) && s.offers.All(o => o.id != x.id) && (Cur == null || Cur.id != x.id) && (!x.night || Game.I.hour >= 18 || Game.I.hour < 3)); if (c == null) c = Roll(); else c = Copy(c); Place(c); c.day = Game.I.day; s.offers.Insert(0, c); RoadLife.Cast_(c.who, c.name, c.model, c.dye, "Cliente do guincho"); Sfx.Play("mail", .7f); RoadLife.Chat(c.who, c.name, c.model, "surprised", c.text.Length > 120 ? c.text.Substring(0, 116) + "..." : c.text, "Chamado de guincho, no computador"); if (!Story.Plain && c.id != "" && s.done.Count < 8) Ring(c);
    }
    static TowCall Copy(TowCall c) { return JsonUtility.FromJson<TowCall>(JsonUtility.ToJson(c)); }
    /// The phone rings too: answer and go straight away.
    static void Ring(TowCall c) { string id = Line_(c); Story.Set("s_" + id, 0); Phone.Call(c.who, id, 6); }
    /// The conversation on the phone has to exist again after loading a game with a call waiting.
    static string Line_(TowCall c) { string id = c.who + "_tel_" + c.id; RoadLife.Cast_(c.who, c.name, c.model, c.dye, "Cliente do guincho"); var k = RoadTalk.Phone(c); k.id = id; k.npc = c.who; Talk.Load(); Talk.All[id] = k; Story.Acts["_tow_" + c.id] = () => { var o = s.offers.Find(x => x.id == c.id); if (o != null) { Game.I.Close(); Accept(o); } }; return id; }
    static readonly string[] Pn = { "Valdir", "Cidinha", "Toninho", "Rosângela", "Beto", "Sueli", "Marquinhos", "Dalva", "Nando", "Priscila", "Zeca", "Marlene", "Wesley", "Jussara", "Adilson", "Kátia" };
    static readonly string[] Pm = { "ped04", "ped01", "ped09", "ped10", "ped07", "ped05", "ped02", "ped08", "ped12", "ped11", "ped06", "ped03", "ped09", "ped08", "ped04", "ped01" };
    static readonly string[][] Why = { new[] { "waterpump", "Subiu um vapor branco do capô, cheiro de chá queimado, e ele deitou." }, new[] { "battery", "Virei a chave e ele fez \"tec\". Só \"tec\". Já conversei com ele." }, new[] { "clutch", "O pé vai até o fundo e o carro não vai a lugar nenhum." }, new[] { "belt", "Fez um barulho de chicote e a luz da bateria acendeu junto com a minha pressão." }, new[] { "coil", "Morreu andando. Sem aviso, sem carta, sem nada." }, new[] { "fuelpump", "Ele tosse, tosse, e apaga. Gasolina tem, eu juro." }, new[] { "starter", "Parei para comprar pastel. O pastel estava bom. O carro não pega mais." }, new[] { "timingold", "Deu um estalo lá dentro e agora o motor gira macio demais. Isso é bom?" }, new[] { "hose", "Tem uma mangueira fazendo chafariz no meu motor. As crianças adoraram." }, new[] { "alt", "Os faróis foram apagando, apagando... romântico, até ficar escuro." } };
    static readonly string[] Open = { "Alô, é do guincho? ", "Moça do guincho, me salva. ", "Oi, me passaram esse número no posto. ", "Socorro, socorro, mas sem pressa. Mentira, com pressa. ", "Boa! Alguém atende. " };
    static readonly string[] CarCols = { "c9302c", "f4f4f0", "2c4f9e", "1d1d20", "8a8f96", "2f7d4f", "e6c22e", "7fc6d6", "e07a2a", "6b4a2f" };
    public static readonly string[] Homes = { "padaria.vaga|a padaria da Vila", "igreja.vaga|a igreja da Vila", "farmacia.vaga|a farmácia, no Centro", "livraria.vaga|a livraria, no Centro", "cantina.vaga|a cantina, no Centro", "#beiramar:.35:1|a avenida da praia", "#comercio:.5:1|a Rua do Comércio" };
    static TowCall Roll()
    {
        int p = Random.Range(0, Pn.Length); var c = new TowCall { who = "rnd" + p, name = Pn[p], model = Pm[p], dye = Random.Range(0, 7), col = CarCols[Random.Range(0, CarCols.Length)], side = Random.value < .5f ? 1 : -1 }; var pool = PartDB.Cars.Where(d => d.price < (Game.I.rep > 40 ? 120000 : 40000) && d.id != "sprinter").ToList(); CarDef cd; string[] w; int g = 0; do { cd = pool[Random.Range(0, pool.Count)]; w = Why[Random.Range(0, Why.Length)]; } while (g++ < 60 && !Faults.Fits(Faults.Get(w[0]), cd)); if (!Faults.Fits(Faults.Get(w[0]), cd)) w = Why[1]; c.car = cd.id; c.fault = w[0]; c.faults = new[] { w[0] };
        string[] roads = { "serra", "praia", "centro", "beiramar", "velha", "comercio", "serra", "praia" }; c.road = roads[Random.Range(0, roads.Length)]; c.at = Random.Range(.12f, .88f); if (Random.value < .45f) c.dest = Homes[Random.Range(0, Homes.Length)]; else c.dest = "oficina"; if (c.road == "serra" && Random.value < .3f) c.twist = "vala"; var rd = Roads.Get(c.road);
        c.text = Open[Random.Range(0, Open.Length)] + "É um " + cd.name + ". " + w[1] + (c.twist == "vala" ? " E, bom, ele está um pouquinho dentro da vala." : "") + " Estou no acostamento: " + rd.name + ". Não tem erro, sou a pessoa abanando os braços."; c.bonus = c.twist == "vala" ? 60 : 0; return c;
    }
    /// Turns "road and fraction" into a place in the world and measures the distances.
    static void Place(TowCall c)
    {
        if (!c.pos_ && c.road != "") { var r = Roads.Get(c.road); float q = r.Length * c.at; for (int i = 0; i < 12 && (r.OnBridge(q) || Mathf.Abs(r.Turn(q - 10, 20)) > 32); i++) q = Mathf.Repeat(q + 14, r.Length - 10); float off = r.town ? 3.25f : r.half + .1f; if (c.twist == "vala") off = r.half + 4.1f; if (r.dirt) off = 1.9f; var p = r.Beside(q, off * c.side); c.pos = new Vector3(p.x, 0, p.z); c.yaw = r.Yaw(q) + (c.side > 0 ? 0 : 180); c.pos_ = true; }
        c.d1 = Vector3.Distance(Layout.Workshop, c.pos); c.d2 = Vector3.Distance(c.pos, DestPos(c.dest)); c.par = 120 + (c.d1 + c.d2) * 1.35f / 8.5f; c.order = s.jobs;
    }
    public static string DestName(string d) { if (d == "oficina") return "a oficina"; int i = d.IndexOf('|'); return i < 0 ? d : d.Substring(i + 1); }
    public static Vector3 DestPos(string d) { if (d == "oficina") return new Vector3(-1, 0, 5); if (d[0] == '#') { var q = d.Substring(1).Split('|')[0].Split(':'); var r = Roads.Get(q[0]); return r.Beside(r.Length * float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture), 3.2f * int.Parse(q[2])); } if (d[0] == '!') { var q = d.Substring(1).Split('|')[0].Split(':'); return Land.P(float.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture)); } return Folk.At(d.Split('|')[0]); }
    public static float Quote(TowCall c) { return Mathf.Round((130 + (c.d1 + c.d2) * .24f + c.bonus) / 5) * 5; }

    public static bool Accept(TowCall c)
    {
        if (Cur != null) { Game.I.Say("Um socorro de cada vez. Termine o do " + PartDB.Car(Cur.car).name + "."); return false; } if (!Rent(true)) return false; s.offers.Remove(c); RoadLife.Read(c.who); s.cur = c; s.has = true; c.stage = 1; c.t = 0; Setup(true); if (c.rain) Weather.Set(.9f, 420); if (c.night && Game.I.hour < 19 && Game.I.hour > 4) { }
        Route.To(c.pos); Game.I.Say("Chamado aceito: " + c.name + ", " + PartDB.Car(c.car).name + ". O caminho está no mapa.", UI.Pink); StoryBus.Fire("tow_call:" + c.id); return true;
    }
    public static void GiveUp() { if (Cur == null) return; var r = Rig; if (r && stranded && (r.load == stranded || r.hooked == stranded)) { Game.I.Say("O carro ainda está no guincho. Descarregue primeiro.", UI.Yellow); return; } Game.I.rep = Mathf.Max(0, Game.I.rep - 1.5f); Game.I.Say(Cur.name + " vai chamar outro guincho. Uma pena."); End(false); }

    /// The stranded car and its owner. Everything about the car comes back from the save when there is one.
    static void Setup(bool fresh, RoadLife.CarS from = null)
    {
        var c = s.cur; CleanScene(); if (from != null) { stranded = RoadLife.Restore(from); stranded.job = null; }
        else
        {
            var d = PartDB.Car(c.car); stranded = Car.Create(d, c.pos + Vector3.up * 2, c.yaw, Kit.Hex(c.col)); stranded.Complete(.8f); var j = c.job = new Job { girl = c.who, who = c.name, car = c.car, faults = c.faults, day = Game.I.day, state = JobState.Working, text = c.text, subject = d.name, via = "guincho", labour = Mathf.Round(c.faults.Sum(f => Faults.Get(f).pay) * 1.15f / 10) * 10 }; Faults.Make(stranded, j); stranded.fuel = c.twist == "seco" ? 0 : 9; stranded.dirt = .25f; if (d.kind != Kind.Moto) stranded.Hand(true);
            var p = c.pos; p.y = RoadLife.Ground(p); stranded.Place(p + Vector3.up * .02f, c.yaw); if (c.twist == "vala") { var q = Quaternion.Euler(3, c.yaw, c.side > 0 ? -13 : 13); stranded.transform.rotation = q; stranded.rb.rotation = q; stranded.transform.position += Vector3.up * .12f; } if (c.twist == "vapor") Fx.Steam(stranded.transform, new Vector3(0, .9f, d.len / 2 - .4f)).Play();
        }
        stranded.owned = false; RoadLife.Cast_(c.who, c.name, c.model, c.dye, "Cliente do guincho"); if (c.stage < 3) Stand(stranded.transform.TransformPoint(new Vector3(-stranded.def.wid / 2 - .9f, 0, .4f)), c.stage == 1 ? "Conversar com " + c.name : null); else if (c.stage == 3) Board(); if (c.id == "noiva") RoadTalk.Cans(stranded);
    }
    static void Stand(Vector3 p, string prompt)
    {
        Drop(); var c = s.cur; p.y = RoadLife.Ground(p); var t = Game.I.player.transform.position - p; person = RoadLife.Person(c.who, c.name, c.model, c.dye, p, Quaternion.LookRotation(new Vector3(t.x, 0, t.z) + Vector3.forward * .01f).eulerAngles.y, c.stage <= 1 ? Pose.Phone : Pose.Idle, () => s.has && (s.cur.stage == 1 || s.cur.stage == 5) ? "[E] Conversar com " + c.name : null, Speak); girl = person.GetComponentInChildren<Girl>();
    }
    static void Drop() { if (person) UnityEngine.Object.Destroy(person); person = null; girl = null; riding = false; }
    /// She sits next to Hana while the truck drives.
    static void Board() { Drop(); var t = Truck; var c = s.cur; if (!t) return; person = Kit.Node(t.transform, t.SeatPos(1) + new Vector3(0, -.02f, 0), "carona"); girl = Girl.Spawn(Girl.Exists(c.model) ? c.model : "ped01", person.transform, Vector3.zero, 0, Pose.Drive); if (girl) { girl.lookAtPlayer = false; if (c.dye > 0) girl.Tint(Folk.Dyes[c.dye]); girl.displayName = c.name; girl.Ride(t.body, t.transform, t.def); } riding = true; }
    static void CleanScene() { Drop(); if (stranded) { var r = TowRig.Carrying(stranded); if (r) { r.hooked = null; } RoadLife.Scrap(stranded); } stranded = null; }

    static void Speak()
    {
        var c = Cur; if (c == null) return; if (c.stage == 1) { TalkPanel.Start(RoadTalk.Meet(c), c.who, null, girl, () => { if (Cur == c && c.stage == 1) { c.stage = 2; dmg0 = Rig ? Rig.dmg : 0; if (Rig) Rig.dmg = 0; } }); }
        else if (c.stage == 5) TalkPanel.Start(RoadTalk.End(c, Damage, c.t > c.par * 1.7f), c.who, null, girl, Finish);
    }
    static float Damage { get { return Rig ? Rig.dmg : 0; } }
    static void Finish()
    {
        var c = Cur; if (c == null || c.stage != 5) return; float pay = Bill(c), rent = s.rented ? RentJob : 0; bool dry = c.twist == "seco" && c.carText == "aqui"; Game.I.Earn(Mathf.Max(20, pay - rent), "Guincho: " + c.name + (rent > 0 ? " (já sem o aluguel do caminhão)" : "")); s.earned += pay; Game.I.rep = Mathf.Clamp(Game.I.rep + (Damage < .15f ? 1.6f : -.5f), 0, 100); s.jobs++; if (c.id != "") s.done.Add(c.id); StoryBus.Fire("tow_done:" + (c.id == "" ? "rnd" : c.id), pay);
        if (c.dest == "oficina" && !dry) { yard.Add(stranded); s.yardJob.Add(c.job); stranded = null; Yard(); } End(true);
    }
    /// What the owner pays: distance, a fifth more when you were quick, less when you were late, and nothing for scratches.
    public static float Bill(TowCall c) { float q = Quote(c); if (c.twist == "seco" && c.carText == "aqui") q *= .75f; q *= c.t < c.par ? 1.2f : c.t > c.par * 1.7f ? .75f : 1; return Mathf.Round(q * (1 - .7f * Mathf.Clamp01(Damage)) / 5) * 5; }
    static void End(bool ok) { if (Rig) Rig.dmg = 0; if (stranded) { stranded.job = null; gone.Add(stranded); stranded = null; } if (person && riding) Drop(); if (person) { var g = person; g.transform.SetParent(null, true); UnityEngine.Object.Destroy(g, ok ? 12 : 2); person = null; girl = null; } s.has = false; s.cur = null; s.next = Random.Range(330, 560); if (Route.On) Route.Clear(); if (s.rented) Game.I.Say("Pode usar o guincho alugado até o fim do dia, ou devolver no computador."); }

    /// Cars delivered to the workshop wait outside until the customer bay is free, then they are an ordinary job.
    static void Yard() { for (int i = 0; i < yard.Count; i++) { var c = yard[i]; if (!c) { yard.RemoveAt(i); s.yardJob.RemoveAt(i); i--; continue; } if (Jobs.I.cur != null || Jobs.I.arrival) return; var j = s.yardJob[i]; yard.RemoveAt(i); s.yardJob.RemoveAt(i); j.state = JobState.Working; c.job = j; Jobs.I.car = c; Jobs.I.cur = j; Jobs.I.SpawnNpc(); Game.I.Say("Serviço novo: " + j.who + ", " + c.def.name + ". Leve o carro para dentro e conserte.", UI.Yellow); StoryBus.Fire("job_taken:"); return; } }

    static bool Here(Vector3 p, Vector3 q, float r) { p.y = q.y = 0; return (p - q).magnitude < r; }
    public static void Tick(float dt)
    {
        for (int i = 0; i < gone.Count; i++) { var g = gone[i]; if (!g) { gone.RemoveAt(i--); continue; } if (Vector3.Distance(g.transform.position, Game.I.player.transform.position) > 60 && TowRig.Carrying(g) == null) { RoadLife.Scrap(g); gone.RemoveAt(i--); } }
        if (Ready && !Story.Plain && Cur == null && Game.I.hour > 7 && Game.I.hour < 23.2f && !Game.I.Busy) { s.next -= dt; if (s.next < 0) { s.next = Random.Range(330, 560); Next(s.jobs == 0 || Random.value < .75f); } }
        var c = Cur; if (c != null) c.t += dt; tick -= dt; if (tick > 0) return; tick = .3f; if (yard.Count > 0) Yard(); if (c == null) return; if (!stranded) return; var rig = Rig;
        if (c.stage == 1 && rig && rig.load == stranded) c.stage = 2; // loaded first, talked later
        if (c.stage == 2)
        {
            if (c.twist == "seco" && stranded.fuel > 1.5f && !TowRig.Carrying(stranded)) { c.carText = "aqui"; c.stage = 5; Face(); Game.I.Say("Tanque com alguma coisa dentro! Fale com " + c.name + ".", UI.Green); return; }
            if (rig && rig.load == stranded && rig.Secure && rig.Level) { c.stage = 3; Board(); Route.To(DestPos(c.dest)); Game.I.Say("Leve o " + stranded.def.name + " até " + DestName(c.dest) + ".", UI.Pink); }
        }
        else if (c.stage == 3 || c.stage == 4)
        {
            var dp = DestPos(c.dest); bool near = Here(Truck ? Truck.transform.position : dp, dp, 27); if (c.stage == 3 && near && Truck && Mathf.Abs(Truck.speed) < 1) { c.stage = 4; Game.I.Say("Chegamos. Agora desça o carro.", UI.Yellow); } var r2 = TowRig.Carrying(stranded); if (r2 == null) { if (Here(stranded.transform.position, dp, 36)) { c.stage = 5; Stand(stranded.transform.TransformPoint(new Vector3(-stranded.def.wid / 2 - 1.1f, 0, 0)), null); if (Route.On) Route.Clear(); Game.I.Say("Fale com " + c.name + " para receber.", UI.Yellow); } else if (c.stage != 2) { c.stage = 2; if (riding) Stand(stranded.transform.TransformPoint(new Vector3(-stranded.def.wid / 2 - .9f, 0, .4f)), null); Game.I.Say("Aqui ainda não é " + DestName(c.dest) + ". Suba o carro de novo."); } }
        }
    }
    static void Face() { if (!person) return; var d = Game.I.player.transform.position - person.transform.position; d.y = 0; if (d.sqrMagnitude > .1f) person.transform.rotation = Quaternion.LookRotation(d); if (girl) girl.pose = Pose.Idle; }
    /// For the tracker on the screen.
    public static string Hint(out string head, out Vector3? at)
    {
        head = null; at = null; var c = Cur; if (c == null || !stranded) return null; head = "Guincho: " + c.name; string left = c.t < c.par ? "   " + Mathf.CeilToInt((c.par - c.t) / 60) + " min para o bônus" : ""; var r = Rig; string car = stranded.def.name;
        if (c.stage == 1) { at = person ? person.transform.position + Vector3.up * 1.8f : c.pos; float d = Vector3.Distance(Game.I.player.transform.position, c.pos); return d > 40 ? "Dirija o guincho até " + c.name + "." + left : "Converse com " + c.name + "."; }
        if (c.stage == 2)
        {
            at = stranded.transform.position + Vector3.up * 1.7f; if (!r) return "Traga o guincho até o carro."; if (r.load == stranded) { at = r.transform.position + Vector3.up * 2.4f; return r.straps == 0 || !r.Secure ? "Prenda as rodas com as cintas." : "Recolha a plataforma (alavanca amarela)."; } if (r.hooked == stranded) { at = r.transform.TransformPoint(new Vector3(-1.1f, 1.4f, .9f)); return "Segure a alavanca vermelha para puxar o " + car + "."; }
            string dry = c.twist == "seco" ? "Ponha combustível no " + car + " (o galão está no armário do guincho) ou leve no guincho. " : ""; float d = Vector3.Distance(r.transform.position, stranded.transform.position); if (d > 20) return dry + "Pare o guincho na frente do " + car + ", de costas para ele."; if (!r.Down) { return dry + "Desça a plataforma: alavanca amarela, do lado esquerdo, atrás da cabine."; } if (!r.hookInHand) { at = r.DeckTail; return "Pegue o gancho na ponta da plataforma."; } return "Prenda o gancho no para-choque do " + car + ".";
        }
        at = DestPos(c.dest) + Vector3.up * 2; if (c.stage == 3) return "Leve o " + car + " até " + DestName(c.dest) + "." + left; if (c.stage == 4) { at = r ? r.transform.TransformPoint(new Vector3(-1.1f, 1.4f, .8f)) : at; return !r || !r.Down ? "Desça a plataforma." : r.straps != 0 ? "Solte as cintas." : "Segure a alavanca vermelha para descer o carro."; } at = person ? person.transform.position + Vector3.up * 1.8f : at; return "Fale com " + c.name + " e receba.";
    }

    // ---------- save
    static string Save()
    {
        s.truck = s.rented && truck ? RoadLife.Store(truck) : null; s.car = s.has && stranded ? RoadLife.Store(stranded) : null; var r = Rig; var l = r ? r.load ? r.load : r.hooked : null; s.aboard = l; s.straps = r && r.load ? r.straps : 0; if (l) { s.loadPos = l.transform.position; s.loadDef = l.def.id; s.back = Vector3.Dot(l.transform.forward, r.transform.forward) < 0; } s.yard.Clear(); foreach (var y in yard) if (y) s.yard.Add(RoadLife.Store(y)); return JsonUtility.ToJson(s);
    }
    static void Load(string js)
    {
        CleanScene(); if (truck) { RoadLife.Scrap(truck); truck = null; } foreach (var y in yard.Concat(gone)) if (y) RoadLife.Scrap(y); yard.Clear(); gone.Clear(); if (string.IsNullOrEmpty(js)) { s = new S(); return; } s = JsonUtility.FromJson<S>(js) ?? new S(); if (s.rented && s.truck != null && !string.IsNullOrEmpty(s.truck.def)) { truck = RoadLife.Restore(s.truck); TowRig.Of(truck); } else s.rented = false; foreach (var y in s.yard) yard.Add(RoadLife.Restore(y)); if (!s.has) s.cur = null; foreach (var o1 in s.offers) if (o1.id != "") Line_(o1);
        var o = Truck; if (s.has) Setup(false, s.car != null && !string.IsNullOrEmpty(s.car.def) ? s.car : null); if (s.aboard && o) { Car best = null; float bd = 6; foreach (var c in Car.All) if (c && c != o && c.def.id == s.loadDef && (c.transform.position - s.loadPos).magnitude < bd) { bd = (c.transform.position - s.loadPos).magnitude; best = c; } var r = TowRig.Of(o); if (best) { r.Attach(best, s.straps, s.back); } }
    }
    public static TowCall Calls_(string id) { return RoadTalk.Calls.Find(c => c.id == id); }
    // ---------- tests
    public static void TestCall(string id) { var c = id == "" ? Roll() : Copy(RoadTalk.Calls.First(x => x.id == id)); Place(c); s.offers.Insert(0, c); } public static void TestClean() { foreach (var g in gone) if (g) RoadLife.Scrap(g); gone.Clear(); } public static void TestSkipTalk() { var c = Cur; if (c.stage == 1) c.stage = 2; if (Rig) Rig.dmg = 0; if (c.stage == 5) Finish(); }
}
