using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Jobs that need an engine swap: one big story job and four from the neighbourhood. Conversations: _talk/trocas.txt.
static class SwapJobs
{
    public class Info { public string id, car, col, engine; public string[] kits; } static readonly List<Info> all = new List<Info>(); public static IEnumerable<string> Ids { get { return all.Select(a => a.id); } }
    public static Info Get(string id) { return all.Find(a => a.id == id); }
    /// Is this borrowed car here for an engine swap (with this engine)?
    public static bool Wants(Car c, string eng) { foreach (var a in all) if (Minis.Get(a.id) == c && (eng == null || eng == a.engine)) return true; return false; }
    static Quest Q { get { return Quests.Last; } } static void T(string npc, string convo, string text = null) { Quests.TalkTo(npc, convo, text); } static readonly Vector3 Mir = new Vector3(-541, 70.6f, 230), Meet = new Vector3(-203, .05f, 308), Sitio = new Vector3(-226.4f, .8f, 200);

    /// The borrowed car, in the state it was in: from the save, finished, or as it arrived.
    public static Car Bring(string id)
    {
        var c = Minis.Get(id); if (c) return c; var a = Get(id); c = Minis.Loan(id, Minis.Def(a.car), new Vector3(-13, .05f, 5.9f), 90, a.col); var s = SwapWorld.TakeLoan(id); bool ready = Story.Has("mf_" + id + "_fixed"); if (s == null && !ready) return c;
        foreach (var m in s != null ? s.mods : new List<string> { "coxins", "agua", "radg", "embr" }) if (s != null || c.ModBlocked(m) == null) c.mods.Add(m); string e = s != null ? s.eng : a.engine; var old = c.UnmountMotor(); UnityEngine.Object.Destroy(old.gameObject); foreach (var i in c.Refit(e)) UnityEngine.Object.Destroy(i.gameObject);
        foreach (var x in c.slots) if (x.part) { var i = c.Remove(x); i.gameObject.SetActive(false); UnityEngine.Object.Destroy(i.gameObject); } if (s == null) { c.Complete(.9f, .05f); c.fuel = 25; return c; } SaveGame.PartsFrom(c, s.parts); if (s.has) c.MountMotor(SaveGame.MotorFrom(s.motor, c.bay)); c.hoodOpen = s.hood; return c;
    }
    static void Job(string id, string title, string giver, string where, string need, string desc, int money, int love, int rep, string car, string col, string engine, string what, string[] kits, Func<Trip> trip)
    {
        all.Add(new Info { id = id, car = car, col = col, engine = engine, kits = kits }); Missions.Offer(id, "carro", title, giver, where, "golruns, " + need, desc, money, love, rep); T(giver, giver + "_t1");
        Missions.Do(what, () => new SwapAct { id = id, what = what }); if (trip != null) Missions.Do("", () => { var t = trip(); t.car = c => false; t.Loan = Bring(id); t.carText = "Entre no carro com o motor novo, na oficina."; return t; }); T(giver, giver + "_t2", "Entregue a chave: " + Cast.Name(giver) + "."); Q.retry = trip != null ? 2 : 1; string g = id; Q.clean = () => { if (!Story.Has("mf_" + g + "_fixed") && !Minis.Keep) SwapWorld.TakeBack(g); Minis.Return(g); };
    }
    public static void Make()
    {
        all.Clear();
        Job("s_biz", "A Biz que queria subir", "duda", "na rua, de moto", "sj>=9", "A Biz da Duda para no meio da ladeira com duas pizzas na garupa. Ela achou um motor de CG e já comprou os coxins.", 950, 5, 3, "biz", "e86aa6", "m125", "A Biz da Duda está na frente da oficina. O motor de CG espera no palete.", new[] { "coxins" }, () => new Trip().To(Folk.At("padaria.vaga"), "Leve a Biz até a padaria, onde a Duda espera.", true, 8));
        Job("s_uno", "Jornal não espera", "nelson", "na banca de jornal", "sj>=14", "O Uno do Nelson leva quatrocentos quilos de jornal com um motor de liquidificador. Ele arranjou o de uma Fiorino batida.", 3900, 5, 4, "uno", "e9e6da", "fiasa", "O Uno do Nelson está na frente da oficina. O motor da Fiorino e o que ele usa em volta já chegaram. Os coxins são por sua conta.", new string[0], () => new Trip().To(Folk.At("banca.vaga"), "Leve o Uno até a banca.", true, 8));
        Job("s_kombi", "Manga gelada, motor nem tanto", "lara", "na feira", "sj>=17", "A Kombi da Lara cozinha na serra com a carga cheia. Ela quer um motor com água, e que a manga chegue antes de virar suco.", 5400, 6, 5, "kombi", "f0b24a", "ap", "A Kombi da Lara está na frente da oficina. O motor AP e o radiador dela já chegaram. Kit de água e coxins são por sua conta.", new string[0], () => new Trip().To(Sitio, "Leve a Kombi até o sítio, na beira da serra.", true, 8));
        Job("s_opala", "Seis em linha, dois sotaques", "theo", "no Encontro, das 19h às 4h", "sj>=26, done=o_opala", "O Theo quer um 2JZ no Opala dele. A Dani, dona de um Supra, disse que ele não teria coragem.", 8800, 6, 6, "opala", "2a2f3a", "jz", "O Opala do Theo está na frente da oficina e o 2JZ, no palete. O resto é com você. Pense no calor e na embreagem.", new[] { "coxins" }, () => new Trip { maxTemp = 114 }.To(Meet, "Leve o Opala até o Encontro sem deixar ferver.", true, 9));
        // the big one
        all.Add(new Info { id = "s_chevette", car = "chevette", col = "d9a13a", engine = "gm6", kits = new string[0] }); Missions.Offer("s_chevette", "historia", "O Chevette de 1991", "tiao", "no ferro-velho", "golruns, done=c3a, sj>=20", "O Vovô prometeu a si mesmo pôr um seis cilindros num Chevette. O carro ficou trinta anos embaixo de uma lona, no fundo do ferro-velho. O desenho dos coxins também.", 0, 8, 10); T("tiao", "tiao_t1");
        Missions.Do("O Chevette do Vovô está na frente da oficina.", () => new SwapAct { id = "s_chevette", what = "O Chevette do Vovô está na frente da oficina. O 4100 e o que ele usa em volta já chegaram. Pense em como tirar tanto calor de um cofre tão pequeno." }); Missions.Do("", () => new Trip { maxTemp = 113, car = c => false, Loan = Bring("s_chevette"), carText = "Entre no Chevette, na oficina." }.To(new Vector3(-176, .05f, 102.2f), "Leve o Chevette até o pé da serra.", false, 9).To(Mir, "Suba até o Mirante sem deixar ferver.", true, 9)); T("tiao", "tiao_t2", "Conte ao Seu Tião que ele subiu a serra."); Quests.Ring("vo", "vo_t1"); Q.retry = 2; Q.clean = () => { if (!Story.Has("mf_s_chevette_fixed") && !Minis.Keep) SwapWorld.TakeBack("s_chevette"); Minis.Return("s_chevette"); };
        Q.end = () => { var c = Car.Create(Swap.Def(PartDB.Car("chevette"), "gm6"), new Vector3(-13, .05f, 5.9f) + Vector3.left * (Car.All.Any(o => o && (o.transform.position - new Vector3(-13, 0, 5.9f)).magnitude < 4.6f) ? 5.4f : 0), 90, Kit.Hex("d9a13a")); c.Complete(.9f, .05f); foreach (var m in new[] { "coxins", "radg", "embr" }) c.mods.Add(m); c.fuel = 25; c.owned = true; Story.Set("ran_chevette"); Story.Set("swapran_chevette_gm6"); StoryBus.Fire("car_bought:chevette"); Game.I.Say("O Chevette seis cilindros é seu! Está na frente da oficina.", UI.Green); };
    }
}

/// The swap itself: the car waits outside, the donor engine on a pallet. Finished when the car runs on the new engine without anything missing.
public class SwapAct : Act
{
    public string id, what; Car c; float t; string text = ""; bool good; string K { get { return "mf_" + quest + "_fixed"; } } string Sent { get { return "mf_" + quest + "_sent"; } }
    public override void Start() { c = SwapJobs.Bring(quest); t = 0; }
    void Send()
    {
        var a = SwapJobs.Get(quest); if (!SwapWorld.Deliver(a.engine, .84f, quest)) return; Story.Set(Sent); var l = Swap.Around(c.def, a.engine); foreach (var k in a.kits) l.Add("mod:" + k); if (l.Count > 0) BoxItem.Make(l, SwapWorld.Pallets[1].t.position + new Vector3(-.1f, .3f, -1.25f)); Game.I.Say("O motor novo está no palete da oficina" + (l.Count > 0 ? ", com uma caixa do lado." : "."), UI.Yellow);
    }
    public override void Tick(float dt)
    {
        t -= dt; if (t > 0 || !c) return; t = .5f; if (!Story.Has(Sent)) { Send(); if (!Story.Has(Sent)) { text = "Os paletes da oficina estão ocupados. Libere um para receber o motor."; return; } } var a = SwapJobs.Get(quest); var e = PartDB.Engines[a.engine]; good = false; string nm = c.def.name;
        if (c.def.engine != a.engine) { var need = Swap.Need(c, e); text = c.motor ? what : need.Count > 0 ? "O " + nm + " está sem motor. Antes do novo, ele ainda pede: " + string.Join(" e ", need.Select(k => k.name.ToLower())) + "." : "O cofre está vazio e preparado. O motor novo espera a girafa."; return; }
        if (!c.motor) { text = "O motor novo saiu do carro. Ele precisa voltar."; return; } var f = c.Faults(); if (f.Count > 0) { text = "Motor novo no " + nm + ". Falta acertar " + f.Count + (f.Count == 1 ? " coisa" : " coisas") + ". A primeira que eu vejo: " + f[0] + "."; return; } good = true; text = "Tudo no lugar. Ligue o motor e escute."; if (c.motor.running) { Story.Set(K); SwapWorld.Keep(quest); Done = true; }
    }
    public override string Text { get { return text == "" ? what : text; } } public override Vector3? At { get { return !c ? (Vector3?)null : c.def.engine != SwapJobs.Get(quest).engine && !c.motor ? SwapWorld.Where(quest) ?? c.transform.position + Vector3.up * 1.8f : c.transform.position + Vector3.up * 1.8f; } }
    public override void Test() { var a = SwapJobs.Get(quest); if (!c || !Story.Has(Sent)) { if (c && SwapWorld.Free == null) SwapWorld.Sell(SwapWorld.Pallets[0]); return; } if (c.def.engine != a.engine) { foreach (var k in new[] { "coxins", "agua" }) if (c.ModBlocked(k) == null) c.AddMod(k, false); if (c.motor) UnityEngine.Object.Destroy(c.UnmountMotor().gameObject); c.Refit(a.engine); SwapWorld.TakeBack(quest); c.Complete(.9f, .05f); return; } c.fuel = 25; c.charge = 1; c.ignitionOn = true; if (c.motor) { c.motor.running = true; c.motor.rpm = 900; } }
}
