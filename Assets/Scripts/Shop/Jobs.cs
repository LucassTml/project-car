using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum JobState { Offered, Coming, Waiting, Working, Done }
[System.Serializable]
public class Job { public string girl, who, car, text, subject; public string[] faults; public float labour, partsCost, eta; public JobState state; public int day; public float colorH; /* v2 */ public string story = "", via = "email"; public string[] bad = new string[0]; public bool quirkDone, tow; /* v4: hints bought from Zoe */ public int hints; /* v9: help with one's own mistakes */ public int mess; /* v7: wrong hand-overs */ public int tries; /* v8: sent home for now; the car exactly as it left */ public string hold = ""; public bool back; /* v12: washed here by hand or in the car wash */ public bool washed; }

/// Customers: offers, their car in the bay, the talk at the counter, payment. Arrival.cs does the driving in and out.
public class Jobs : MonoBehaviour
{
    public static Jobs I; public readonly List<Job> offers = new List<Job>(); public Car car; public Job cur; Girl npc; GameObject npcGo; float idle, walkIn = 240; public Arrival arrival; readonly List<Arrival> leaving = new List<Arrival>();
    public static readonly Vector3 BayPos = new Vector3(1.2f, 0, 14.2f), Counter = new Vector3(6.3f, 0, 9.6f);
    public Girl Body { get { return npc; } } public GameObject BodyRoot { get { return npcGo; } }
    void Awake() { I = this; }
    void Start() { Game.I.OnNewDay += () => { offers.RemoveAll(o => o.story == "" && o.day < Game.I.day - 2); Offer(Random.Range(1, 3)); }; }
    static readonly string[] Cols = { "c9302c", "f4f4f0", "2c4f9e", "1d1d20", "8a8f96", "2f7d4f", "e6c22e", "7fc6d6", "d98cae", "e07a2a", "6b4a2f" };

    // ---------------- offers
    static readonly string[] Regulars = { "yuki", "bia", "nina", "duda", "rafa", "luna", "lara", "cris", "carol", "iris", "mika", "yumi", "malu", "jo" };
    static string[] people; static string[] People { get { if (people == null) people = Regulars.Concat(Enumerable.Range(1, 12).Select(i => "ped" + i.ToString("00"))).Where(id => Resources.Load<GameObject>("Girls/" + id)).ToArray(); return people; } }
    static string PersonName(string id) { return Cast.All.ContainsKey(id) ? Cast.Name(id) : Girl.Names.ContainsKey(id) ? Girl.Names[id] : new[] { "Dona Cida", "Seu Valdir", "Marlene", "Ju", "Toninho", "Dalva", "Beto", "Sueli", "Nando", "Rosana", "Zeca", "Pri" }[Mathf.Abs(id[id.Length - 1]) % 12]; }
    public static bool CampaignOnly { get { return !Story.Plain && !Quests.Done("tutorial"); } }
    /// Random customers. Difficulty follows the reputation.
    public void Offer(int n)
    {
        if (CampaignOnly || Coach.Early) return; for (int i = 0; i < n && offers.Count < 6; i++) { Job j = null; for (int t = 0; t < 6 && j == null; t++) j = Make(); if (j != null) offers.Add(j); }
    }
    static Job Make()
    {
        float rep = Game.I.rep; int lvl = rep < 10 ? 0 : rep < 28 ? 1 : rep < 55 ? 2 : 3; var pool = PartDB.Cars.Where(c => c.price < 36000 || rep > 40 || rep > 20 && c.price < 100000).ToList(); var cd = pool[Random.Range(0, pool.Count)]; int k = lvl == 0 ? 1 : Random.Range(1, 2 + Mathf.Min(2, lvl)); var fs = new List<Fault>(); int guard = 0;
        if (!Story.Plain && rep > 30 && Random.value < .16f) { var ks = Faults.All.Where(f => f.kit != null && Faults.Fits(f, cd)).ToList(); if (ks.Count > 0) { fs.Add(ks[Random.Range(0, ks.Count)]); k = Random.value < .5f ? 1 : 2; } }
        else if (Random.value < .1f && !Story.Plain) { var qs = Faults.All.Where(f => f.quirk && Faults.Fits(f, cd)).ToList(); if (qs.Count > 0) { fs.Add(qs[Random.Range(0, qs.Count)]); k = 1; } }
        while (fs.Count < k && guard++ < 80) { var f = Faults.All[Random.Range(0, Faults.All.Count)]; if (Story.Plain && (f.id == "brakefluid" || f.id == "wrongplugs" || f.id == "carbjets")) continue; /* the regression test only swaps worn parts */ if (f.level > lvl || f.quirk || f.kit != null || fs.Contains(f) || !Faults.Fits(f, cd) || fs.Any(x => x.sys == f.sys)) continue; if (lvl >= 2 && fs.Count == 0 && f.level < lvl - 1) continue; fs.Add(f); }
        if (fs.Count == 0) return null; var P = People.Where(x => I.offers.All(o => o.girl != x)).ToArray(); if (P.Length == 0) return null; var g = P[Random.Range(0, P.Length)]; float pf = Mathf.Lerp(1, PartDB.Engines[cd.engine].pf, .5f), lab = Mathf.Round(fs.Sum(f => f.pay) * pf * Random.Range(1f, 1.25f) / 10) * 10; string nm = PersonName(g);
        string body = string.Join("\n\nAh, e mais uma coisa: ", fs.Select(f => f.say)), hi = Pick("Oi, Hana!", "Bom dia, moça da oficina!", "Hanaaa, socorro!", "Oi, querida, tudo bem?", "E aí, Hana?");
        return new Job { girl = g, who = nm, car = cd.id, day = Game.I.day, faults = fs.Select(f => f.id).ToArray(), labour = lab, subject = cd.name + ": " + Pick("socorro!", "tá doente", "dá uma olhada?", "urgente (de novo)"), text = hi + "\n\nÉ sobre o meu " + cd.name + ", " + cd.year + ".\n\n" + body + "\n\nPosso pagar " + Game.Brl(lab) + " pela mão de obra, mais as peças que estiverem ruins de verdade.\n\nBeijo,\n" + nm, colorH = Random.value, tow = fs.Any(f => f.dead) };
    }
    // ---------------- "come back another day": the job waits on the PC until it is called again
    public readonly List<Job> later = new List<Job>(); [System.Serializable] class SLater { public List<Job> l = new List<Job>(); }
    public static void Persist() { SaveGame.Register("depois", () => JsonUtility.ToJson(new SLater { l = I.later }), js => { I.later.Clear(); if (js != null) { var d = JsonUtility.FromJson<SLater>(js); if (d.l != null) I.later.AddRange(d.l); } }); }
    bool CanWait { get { return cur != null && !CampaignOnly && !Coach.Early && cur.story != "tutorial" && later.Count < 8; } }
    static bool Whole(Car c) { return c && c.motor && !c.motor.seized && c.AllWheels && c.motor.slots.All(s => s.part) && c.Has("battery"); }
    public void Postpone()
    {
        var g = Game.I; if (cur == null || !car) return; if (!Near) { g.Say("Traga o carro de volta para a oficina primeiro."); return; } if (g.player.car == car) { g.Say("Saia do carro primeiro."); return; } if (car.lifted) { g.Say("Desça o elevador primeiro."); return; }
        var j = cur; j.hold = SaveGame.CarText(car); j.back = true; j.day = g.day; later.Add(j); g.Say(j.who + " volta quando você chamar: computador, Correio, \"Combinados\".", UI.Yellow); StoryBus.Fire("job_later:" + j.car); var a = Arrival.Out(car, npcGo, j, !Whole(car)); leaving.Add(a); car.job = null; car = null; cur = null; npcGo = null; npc = null; idle = 0;
    }
    public void Recall(Job j) { if (cur != null || BayBlocked() || !later.Contains(j)) return; later.Remove(j); Accept(j); }
    public void Forget(Job j) { if (!later.Remove(j)) return; Game.I.rep = Mathf.Max(0, Game.I.rep - 1); if (j.story != "") Campaign.Again(j); }
    static string Pick(params string[] a) { return a[Random.Range(0, a.Length)]; }
    public static IEnumerable<string> FaultIds() { return Faults.All.Where(f => !f.quirk && f.kit == null).Select(f => f.id); }
    public static bool CanApply(string f, string car) { return Faults.Fits(Faults.Get(f), PartDB.Car(car)); }

    // ---------------- arriving
    public void Accept(Job j)
    {
        if (cur != null) { Game.I.Say("O box de clientes está ocupado. Um de cada vez."); return; } if (BayBlocked()) { Game.I.Say("Tem alguma coisa parada no box de clientes. Tire dali primeiro."); return; } offers.Remove(j); cur = j; j.state = JobState.Coming; j.eta = Story.Plain ? 1 : 7; Game.I.Say(j.who + (j.tow ? " vem vindo, com ajuda." : " está a caminho com o " + PartDB.Car(j.car).name + "."));
    }
    public bool BayBlocked() { return Car.All.Any(c => c && c != car && (arrival == null || c != arrival.car) && Mathf.Abs(c.transform.position.x - BayPos.x) < 2 && c.transform.position.z > 6.5f && c.transform.position.z < 20); }
    public Car Build(Job j) { if (!string.IsNullOrEmpty(j.hold)) { try { var o = SaveGame.CarFrom(j.hold); o.owned = false; o.job = j; o.hoodOpen = false; o.Place(BayPos, 0); Quirk.Attach(o, j); return o; } catch (System.Exception e) { Debug.LogException(e); j.hold = ""; } } var d = PartDB.Cars.Find(c => c.id == j.car) ?? PartDB.Cars[0]; var c = Car.Create(d, BayPos, 0, Kit.Hex(Cols[(int)(j.colorH * Cols.Length) % Cols.Length])); c.Complete(.82f); if (j.story == "" && !Story.Plain && Random.value < .6f) c.dirt = Random.Range(.35f, .9f); /* they come from the street */ c.job = j; Faults.Make(c, j); Quirk.Attach(c, j); return c; }
    /// Everything standing where it should, without any driving (tests, far away players).
    /// A customer with one given fault, at once (tests).
    public void TestJob(string girl, string def, string fault) { if (arrival) { arrival.Kill(); arrival = null; } cur = null; car = null; var j = Make(); if (j == null) j = new Job(); j.girl = girl; j.who = Cast.All[girl].name; j.car = def; j.faults = new[] { fault }; j.story = ""; j.labour = 160; cur = j; Arrive(); }
    public void Arrive() { cur.state = JobState.Waiting; if (!car) car = Build(cur); Sfx.At("horn", BayPos); SpawnNpc(); Game.I.Say(cur.who + " chegou na oficina.", UI.Yellow); StoryBus.Fire("customer:" + cur.girl); }
    public void SpawnNpc()
    {
        if (npcGo) { Npc.Away(npcGo.name.Substring(9), false); Destroy(npcGo); } Adopt(MakeBody(cur, Counter, 200)); if (car && cur.state != JobState.Coming) Quirk.Attach(car, cur);
    }
    public static GameObject MakeBody(Job j, Vector3 pos, float yaw)
    {
        var go = Kit.Node(null, pos, "customer_" + j.girl, new Vector3(0, yaw, 0)); var cap = go.AddComponent<CapsuleCollider>(); cap.height = 1.6f; cap.radius = .28f; cap.center = Vector3.up * .8f; var b = Girl.Spawn(j.girl, go.transform, Vector3.zero, 0) ?? Girl.Spawn(Npc.ModelOf(j.girl), go.transform, Vector3.zero, 0); if (b) b.displayName = j.who; Npc.Away(j.girl, true); return go;
    }
    /// The body becomes the customer you can talk to.
    public void Adopt(GameObject go)
    {
        npcGo = go; npc = go.GetComponentInChildren<Girl>(); var j = cur; var s = go.GetComponent<Simple>(); if (!s) Simple.On(go, () => cur == j && j.state != JobState.Coming ? "[E] Falar com " + j.who : null, p => Counterside(), 3); var w = go.GetComponent<Waiter>(); if (!w) w = go.AddComponent<Waiter>(); w.job = j; w.body = npc;
    }
    public void ResetScene() { if (arrival) { arrival.Kill(); arrival = null; } foreach (var a in leaving) if (a) a.Kill(); leaving.Clear(); walkIn = 240; }

    void Update()
    {
        if (Game.I.title) return; leaving.RemoveAll(a => !a);
        if (cur != null && cur.state == JobState.Coming && !arrival)
        {
            cur.eta -= Time.deltaTime; if (cur.eta <= 0) { if (BayBlocked()) { cur.eta = 6; Game.I.Say(cur.who + " está esperando: o box de clientes está ocupado."); } else if (Story.Plain || Vector3.Distance(Game.I.player.transform.position, BayPos) > 75) Arrive(); else { arrival = Arrival.In(cur); } }
        }
        // somebody just turns up
        if (cur == null && !Story.Plain && !Coach.Early && Quests.Done("tutorial") && Game.I.hour > 8.5f && Game.I.hour < 17.5f && Game.I.panel == null) { walkIn -= Time.deltaTime; if (walkIn < 0) { walkIn = Random.Range(260, 480); if (!BayBlocked() && leaving.Count == 0 && Vector3.Distance(Game.I.player.transform.position, BayPos) < 40) { var j = Make(); if (j != null) { j.via = "visita"; cur = j; j.state = JobState.Coming; j.eta = 0; } } } }
    }
    public void Arrived(Arrival a) { car = a.car; arrival = null; cur.state = JobState.Waiting; Game.I.Say(cur.who + " chegou na oficina.", UI.Yellow); StoryBus.Fire("customer:" + cur.girl); }

    // ---------------- at the counter
    static string Clean(string s) { return s.Replace("\n", " ").Replace(":", ","); }
    void Counterside()
    {
        if (cur == null || !car) return; var j = cur; string id = j.girl; Story.Set("met_" + id); var sj = Campaign.Job(j.story); if (Tutorial.Talk(j, npcGo, npc)) return; var fs = j.faults.Select(Faults.Get).Where(f => f != null).ToList(); string dn = car.def.name; var a = Story.Acts;
        a["_take"] = () => { Game.I.Close(); j.state = JobState.Working; StoryBus.Fire("job_taken:" + j.story); }; a["_refuse"] = () => { Game.I.Close(); Refuse(); }; a["_later"] = () => { Game.I.Close(); Postpone(); }; a["_done"] = () => { Game.I.Close(); HandOver(); }; a["_giveup"] = () => { Game.I.Close(); Finish(true); }; a["_chat"] = () => { var g = npc; Game.I.Close(); Npc.Chat(id, null, g); }; a["_quest"] = () => { var g = npc; Game.I.Close(); TalkPanel.Start(Quests.TalkFor(id), id, null, g); };
        var c = new Convo { id = "_counter", npc = id };
        if (j.state == JobState.Waiting)
        {
            string intro = j.back ? Pick("Voltamos! Não mexi em nada. Juro pela minha carteira.", "Chamou, viemos! Ele veio reclamando.", "Eu de novo! Hoje tem vaga pra nós dois?") : sj != null && sj.hello != null ? sj.hello : Pick("Aberta! Ufa! Ele não ia aguentar outra oficina.", "Chegamos! Eu inteira, ele nem tanto.", "Moça, me ajuda? É o meu " + dn + "."); c.lines.Add(new Line { who = id, emo = "happy", text = intro, voiced = true }); foreach (var f in fs) c.lines.Add(new Line { who = id, emo = f.quirk ? "surprised" : "sad", text = sj != null && sj.say != null && f == fs[0] ? sj.say : f.say, voiced = true });
            var o = new Line { choices = new List<Choice>() }; c.lines.Add(o); Choice more = new Choice { text = "Desde quando ele faz isso? Faz o barulho pra mim." }; foreach (var f in fs) more.then.Add(new Line { who = id, emo = "think", text = sj != null && sj.more != null && f == fs[0] ? sj.more : f.more, voiced = true }); more.then.Add(new Line { who = "hana", emo = "n", text = "Tá anotado. Vou escutar o bichinho." }); more.then.Add(new Line { cmd = "+1, act:_take" });
            o.choices.Add(new Choice { text = "Deixa ele comigo. Vai tomar um café", cmd = "act:_take" }); o.choices.Add(more); if (CanWait) o.choices.Add(LaterChoice(id)); if (j.via == "visita") o.choices.Add(new Choice { text = "Hoje tô até o pescoço de graxa", cmd = "act:_refuse" });
        }
        else
        {
            c.lines.Add(new Line { who = id, emo = "fun", text = Pick("E aí? Ele reclamou muito de mim?", "Achou? Pode falar, eu aguento. Acho.", "Sem pressa. Só estou olhando o relógio por esporte.") }); var o = new Line { choices = new List<Choice>() }; c.lines.Add(o); o.choices.Add(new Choice { text = "Novinho! Quer dizer, consertado. Toma a chave", cmd = "act:_done" });
            var again = new Choice { text = "O que ele fazia mesmo?" }; foreach (var f in fs) { again.then.Add(new Line { who = id, emo = "think", text = sj != null && sj.say != null && f == fs[0] ? sj.say : f.say, voiced = true }); again.then.Add(new Line { who = id, emo = "n", text = sj != null && sj.more != null && f == fs[0] ? sj.more : f.more, voiced = true }); } o.choices.Add(again);
            if (Quests.TalkFor(id) != null) o.choices.Add(new Choice { text = "Outro assunto...", cmd = "act:_quest" }); else if (Npc.Fresh(id) != null) o.choices.Add(new Choice { text = "Bater um papo  ✦", cmd = "act:_chat" }); if (CanWait) o.choices.Add(LaterChoice(id)); o.choices.Add(new Choice { text = "Ainda não, volto já" });
        }
        TalkPanel.Start(c, id, null, npc);
    }
    Choice LaterChoice(string id) { var c = new Choice { text = "Pode voltar outro dia? Eu te chamo" }; c.then.Add(new Line { who = id, emo = "n", text = Pick("Claro! Chama no computador. Ele volta com os mesmos defeitos, prometo.", "Tá bom. A gente vai tossindo pra casa. Chama quando der.", "Fechado. Vou ficar olhando pro computador feito boba.") }); c.then.Add(new Line { cmd = "act:_later" }); return c; }
    void Refuse() { var a = Arrival.Out(car, npcGo, cur, false); leaving.Add(a); car.job = null; car = null; cur = null; npcGo = null; npc = null; idle = 0; }

    // ---------------- the bill
    public float PartsBill()
    {
        float t = 0; if (car) foreach (var id in cur.faults) { var kf = Faults.Get(id); if (kf != null && kf.kit != null && car.Mod(kf.kit)) t += ShopStock.Price("mod:" + kf.kit) * 1.15f; } if (car) foreach (var id in cur.bad) foreach (var a in new Assembly[] { car.motor, car }) if (a) { var s = a[id]; if (s != null && s.part && s.part.cond > .75f && s.RightTag) t += PartDB.Right(s.def).price * 1.15f; } return Mathf.Round(t);
    }
    public bool Near { get { return car && Vector2.Distance(new Vector2(car.transform.position.x, car.transform.position.z), new Vector2(BayPos.x, 10)) < 13; } }
    /// What the owner still notices, in their words. null = the car is fine.
    string Complaint(out bool dead)
    {
        var bad = car.Faults(); var left = cur.faults.Select(Faults.Get).FirstOrDefault(f => f != null && (f.quirk && !cur.quirkDone || f.kit != null && !car.Mod(f.kit))); dead = !car.motor || car.motor.seized || car.motor.slots.Any(s => !s.part); if (dead) return Pick("Virei a chave e... nada. Ele chegou aqui andando! Assim eu não levo.", "Ué. Ele não está inteiro. Tem coisa faltando aí dentro, não tem?");
        if (bad.Count == 0 && left == null) return null; var still = left ?? cur.faults.Select(Faults.Get).FirstOrDefault(f => f != null && Faults.Still(f, car, cur)); if (still != null) return still.after; return cur.tries < 2 ? Pick("Dei uma volta no quarteirão. O que eu pedi melhorou, mas agora tem outra coisa esquisita.", "Hmm. Aquilo sumiu, mas ele não está cem por cento. Sente só.") : "Pedi para um amigo olhar. Ele falou: " + bad[0] + ".";
    }
    /// "It is ready!": the owner tries the car first. When something is still wrong they say so, and the player decides: have another look, or give the job up.
    public void HandOver()
    {
        var g = Game.I; if (cur == null || !car) return; if (!Near) { g.Say("Traga o carro de volta para a oficina primeiro."); return; } if (g.player.car == car) { g.Say("Saia do carro para entregar as chaves."); return; } if (car.lifted) { g.Say("Desça o elevador antes de entregar o carro."); return; }
        bool dead; var bad = Complaint(out dead); if (bad == null) { Finish(); return; } var j = cur; string id = j.girl; j.tries++; if (j.tries > 1) g.rep = Mathf.Max(0, g.rep - .5f); var fs = j.faults.Select(Faults.Get).Where(f => f != null).ToList(); var sj = Campaign.Job(j.story); StoryBus.Fire("job_wrong:" + j.car, j.tries);
        var c = new Convo { id = "_wrong", npc = id }; c.lines.Add(new Line { who = id, emo = "n", text = Pick("Deixa eu ligar e dar uma voltinha antes...", "Posso testar? Rapidinho.", "Vou só ouvir ele um pouco.") }); c.lines.Add(new Line { who = id, emo = dead ? "surprised" : "sad", text = bad, voiced = true }); c.lines.Add(new Line { who = id, emo = "think", text = j.tries > 2 ? "Já é a " + j.tries + "ª vez... Você quer continuar tentando, ou prefere parar por aqui?" : "Ainda está com problema. O que a gente faz?" });
        var o = new Line { choices = new List<Choice>() }; c.lines.Add(o); o.choices.Add(new Choice { text = "Desculpa! Vou olhar de novo" }); var again = new Choice { text = "Me explica de novo o que você sente" }; foreach (var f in fs) again.then.Add(new Line { who = id, emo = "think", text = sj != null && sj.more != null && f == fs[0] ? sj.more : f.more, voiced = true }); again.then.Add(new Line { who = "hana", emo = "n", text = "Entendi. Volto para o carro." }); o.choices.Add(again);
        var quit = new Choice { text = "Não estou conseguindo. Quero desistir deste serviço" }; quit.then.Add(new Line { who = id, emo = "sad", text = dead ? "Desistir, com ele assim? Então você vai ter que me pagar o prejuízo." : "Certo. Eu pago só uma parte das peças, sem mão de obra. É isso mesmo?" }); var sure = new Line { choices = new List<Choice>() }; sure.choices.Add(new Choice { text = "É. Pode levar", cmd = "act:_giveup" }); sure.choices.Add(new Choice { text = "Espera, vou tentar mais uma vez" }); quit.then.Add(sure); if (CanWait) o.choices.Add(LaterChoice(id)); o.choices.Add(quit); Story.Acts["_giveup"] = () => { Game.I.Close(); Finish(true); }; Story.Acts["_later"] = () => { Game.I.Close(); Postpone(); }; TalkPanel.Start(c, id, null, npc);
    }
    /// The keys go back to the owner. Pays by what was really done. giveUp: the player gives the job back unfinished.
    public void Finish(bool giveUp = false)
    {
        var g = Game.I; if (!Near) { g.Say("Traga o carro de volta para a oficina primeiro."); return; } if (g.player.car == car) return; if (car.lifted) { g.Say("Desça o elevador antes de entregar o carro."); return; }
        var bad = car.Faults(); var left = cur.faults.Select(Faults.Get).FirstOrDefault(f => f != null && (f.quirk && !cur.quirkDone || f.kit != null && !car.Mod(f.kit))); float parts = PartsBill(); string line, emo; bool dead = !car.motor || car.motor.seized || car.motor.slots.Any(s => !s.part), good = false; var sj = Campaign.Job(cur.story); string id = cur.girl; int love = 0;
        if (dead) { float fee = Mathf.Min(g.money, cur.labour); if (fee > 0) { g.money -= fee; g.ledger.Insert(0, "Dia " + g.day + "  -" + Game.Brl(fee) + "   Indenização para " + cur.who); } g.rep = Mathf.Max(0, g.rep - 8); line = "Ele chegou aqui andando e vai embora de guincho?! Quem paga isso é você!"; emo = "angry"; love = -2; }
        else if (giveUp) { float pay = Mathf.Round(parts * .7f); if (pay > 0) g.Earn(pay, "Peças do serviço que ficou pela metade: " + cur.who); g.rep = Mathf.Max(0, g.rep - 3); line = Pick("Antes um 'não deu' que um 'quebrou'. Toma pelas peças.", "Vixe. Pago as peças e vou rezar em outra oficina.", "Pelo menos você não culpou o meu jeito de dirigir. Pago as peças."); emo = "sad"; love = -1; }
        else if (bad.Count == 0 && left == null)
        {
            good = true; float tip = Mathf.Round(cur.labour * Random.Range(.08f, .2f) * Mathf.Max(0, 1 - cur.tries * .4f) / 5) * 5; if (cur.washed && car.dirt < .12f) tip += Mathf.Round((10 + cur.labour * .10f) / 5) * 5; g.Earn(Dif.Pay(cur.labour) + parts + Dif.Pay(tip), "Serviço: " + cur.who + ", " + car.def.name + " (gorjeta " + Game.Brl(tip) + ")"); g.rep = Mathf.Min(100, g.rep + (cur.story != "" ? 2.5f : 2) + cur.faults.Length * 1.2f); g.jobsDone++; line = sj != null && sj.thanks != null ? sj.thanks : Pick("Está ronronando! Posso te dar um beijo? Não? Então toma o dinheiro.", "Ele nunca andou assim! Nem quando era novo. Nem quando EU era nova.", "Vou contar na fila do pão. Em voz alta.", "Olha ele! Voltou com cara de quem dormiu a noite toda."); if (cur.washed && car.dirt < .12f && (sj == null || sj.thanks == null)) line = Pick("E veio lavado! Eu nem lembrava que ele era dessa cor.", "Consertado e cheiroso! Toma, isso aqui é pelo capricho.", "Você lavou? Na mão? Agora eu volto sempre."); emo = "happy"; love = 2;
        }
        else { float pay = Mathf.Round(Dif.Pay(cur.labour) * Mathf.Max(0, 1 - Mathf.Max(1, bad.Count) * .35f) + parts * .7f); if (pay > 0) g.Earn(pay, "Serviço (com reclamação): " + cur.who); g.rep = Mathf.Max(0, g.rep - 2 * Mathf.Clamp(bad.Count, 1, 3)); var still = left ?? cur.faults.Select(Faults.Get).FirstOrDefault(f => f != null && Faults.Still(f, car, cur)); line = still != null ? still.after + " Desse jeito eu não pago o preço cheio." : "Hmm. Pedi pra um amigo olhar: " + bad[0] + ". Metade do preço, querida."; emo = "sad"; love = -1; }
        var job = cur; var body = npc; var c = car; var go = npcGo; car = null; cur = null; npcGo = null; npc = null; c.job = null; idle = 0;
        if (good && job.story != "") Campaign.Finished(job); else if (job.story != "" && job.story != "tutorial") Campaign.Again(job); StoryBus.Fire("job_done:" + job.car, good ? 1 : 0);
        var k = new Convo { id = "_bye", npc = id }; k.lines.Add(new Line { who = id, emo = emo, text = line, voiced = true }); if (Cast.All.ContainsKey(id)) k.lines.Add(new Line { cmd = (love >= 0 ? "+" : "") + love });
        System.Action go2 = () => { if (c) leaving.Add(Arrival.Out(c, go, job, dead)); if (good && job.story != "") Campaign.Teach(job); }; if (Story.Plain) { Destroy(c.motor.gameObject); Destroy(c.gameObject); Npc.Away(id, false); Destroy(go); } else TalkPanel.Start(k, id, null, body, go2); if (Story.Plain) return; if (offers.Count(o => o.story == "") < 1) Offer(1);
    }
    /// What the tracker says when no quest is on screen.
    public string Hint(out string head, out Vector3? at)
    {
        head = null; at = null; if (cur == null || CampaignOnly) return null; if (cur.story != "") { var ct = Coach.Text(cur.story, cur.who); if (ct != null) { head = cur.who + ": " + PartDB.Car(cur.car).name; at = Coach.At; return ct; } } head = cur.who + ": " + PartDB.Car(cur.car).name; if (cur.state == JobState.Coming) return "Está a caminho da oficina."; if (npcGo && cur.state == JobState.Waiting) { at = npcGo.transform.position + Vector3.up * 1.75f; return "Converse com " + cur.who + " no balcão."; }
        return "Descubra o defeito, conserte e devolva as chaves.";
    }
}

/// A customer killing time while you work: looks around, sits down, comments.
public class Waiter : MonoBehaviour
{
    public Job job; public Girl body; float t = 14, sayT = 30; int spot; static readonly Vector3 Chair = new Vector3(8.35f, 0, 9.25f);
    static readonly string[] Say = { "Sem pressa... mas a minha novela começa às nove.", "Isso aí no chão era pra estar no chão?", "Tem graxa no seu nariz. Não limpa, passa confiança.", "Quer um cafezinho? Eu busco. Mentira, estou com preguiça.", "O meu último mecânico consertava tudo com martelo. Inclusive o rádio.", "Isso tudo saiu de dentro do meu carro? Ele nem é grande.", "Esse Gol desmontado aí... vai voltar a andar?", "O seu avô aumentava o rádio para eu não ouvir o preço." };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reg() { SelfTest.Do["waitsit"] = () => { var w = FindFirstObjectByType<Waiter>(); if (!w) { Jobs.I.TestJob("bia", "gol", "plugs"); w = FindFirstObjectByType<Waiter>(); } w.job.state = JobState.Working; w.t = 60; w.transform.SetPositionAndRotation(Chair + new Vector3(0, .02f, .02f), Quaternion.Euler(0, 200, 0)); w.body.pose = Pose.Sit; w.spot = 2; }; }
    void Start() { if (!GameObject.Find("customer_chair")) { var g = Kit.Prop("plastic_monobloc_chair_01", null, Chair, 20, 1); if (g) g.name = "customer_chair"; } }
    void Update()
    {
        if (Jobs.I.cur != job || job.state != JobState.Working || !body || TalkPanel.Cur != null) return; t -= Time.deltaTime; sayT -= Time.deltaTime; var pp = Game.I.player.transform.position; float d = Vector3.Distance(pp, transform.position);
        if (sayT < 0) { sayT = Random.Range(45, 90); if (d < 9 && !Game.I.Busy) Game.I.Speak(job.who, Say[Random.Range(0, Say.Length)], Cast.Face(job.girl)); }
        if (t > 0 || d < 2.4f) return; t = Random.Range(18, 40); int s = (spot + Random.Range(1, 4)) % 4; body.pose = Pose.Idle; transform.position = new Vector3(transform.position.x, 0, transform.position.z); var path = new List<Vector3>(); if (spot == 1) path.Add(new Vector3(4.2f, 0, 11.4f)); if (spot == 1 && s != 1) path.Add(new Vector3(4.3f, 0, 10f)); spot = s;
        System.Action end = null; float yaw = 200; if (s == 0) path.Add(Jobs.Counter); else if (s == 1) { path.Add(new Vector3(4.3f, 0, 10f)); path.Add(new Vector3(4.2f, 0, 11.4f)); path.Add(new Vector3(3.3f, 0, 11.7f)); yaw = 300; } else if (s == 2) { path.Add(new Vector3(7.7f, 0, 9)); path.Add(Chair + new Vector3(-.15f, 0, -.35f)); yaw = 200; end = () => { transform.position = Chair + new Vector3(0, .02f, .02f); body.pose = Pose.Sit; }; } else { path.Add(new Vector3(5.6f, 0, 8.9f)); yaw = 180; }
        Walker.Go(gameObject, path, 1.05f, () => { transform.rotation = Quaternion.Euler(0, yaw, 0); if (end != null) end(); });
    }
}
