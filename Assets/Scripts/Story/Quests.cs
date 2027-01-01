using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// One objective. It is finished when done() says so, when its event arrives, or when its conversation was held.
public class Step { public string text, npc, convo, on; public Func<string> live; public Func<Vector3?> at; public Func<bool> done; public Func<float, bool> val; public Action start; public Func<Act> make; }
public class Quest { public bool grandpa; public string kind = "historia", giver, where; public bool offer, repeat, chain; public int retry; public Action clean; public string id, title, desc, who, need = ""; public bool side; public int money, rep, love; public readonly List<Step> steps = new List<Step>(); public Action end; public string lesson, note; }

public static class Quests
{
    public class Run { public Quest def; public int step; public bool latch; public Step S { get { return step < def.steps.Count ? def.steps[step] : null; } } public string Text { get { var s = S; return s == null ? null : s.live != null ? s.live() ?? s.text : s.text; } } public Vector3? Target { get { var s = S; if (s == null) return null; if (s.at != null) return s.at(); if (s.npc != null) { var n = Missions.Where(s.npc); if (n != null) return n.Value + Vector3.up * 1.75f; } return null; } } }
    public static readonly List<Run> Active = new List<Run>(); static readonly Dictionary<string, Quest> defs = new Dictionary<string, Quest>(); public static readonly List<Quest> Order = new List<Quest>(); static string pinned;
    public static void Init() { defs.Clear(); Order.Clear(); QuestData.Make(); foreach (var q in Order) defs[q.id] = q; foreach (var e in Pay.Split(' ')) { var k = e.Split(':'); Quest q; if (defs.TryGetValue(k[0], out q) && q.money <= 0) { q.money = int.Parse(k[1]); q.grandpa = k.Length > 2; } } }
    /// v13: no mission works for nothing any more. ":v" = a chapter of the main story, paid from the envelopes Grandpa left behind; the rest is a thank-you that fits the work and the moment.
    const string Pay = "c1a:150:v gol:900:v c1b:120:v c2a:180:v c2b:320:v c3a:380:v c3b:650:v festa:400:v divida:200:v c6:900:v c7b:1300:v c8a:900:v c8b:1600:v zoe0:60 mel0:140 pastel:80 chupeta:130 empurra:150 recorde:70 verso:130 panfleto:110 soneca:80 emprestado:160 h_banco:90 h_kenji:110 h_leilao:130 h_pista1:130 h_pista2:180 h_pista3:320 v2:140 v3:220 v5:480 v6:560 v9:700 a_quiz:60 s_chevette:900 mt_neblina:600";
    public static Quest Def(string id) { Quest q; return defs.TryGetValue(id, out q) ? q : null; }
    public static bool Done(string id) { return Story.Has("q_" + id); }
    public static bool IsActive(string id) { return Active.Any(r => r.def.id == id); }
    // ---- missions you pick up from people ("offer"): they wait at their giver until you talk
    public static readonly string[] Kinds = { "historia", "entrega", "corrida", "carro", "ape", "bico" }; static readonly string[] kindNames = { "História", "Entregas e caronas", "Corridas", "Carro preparado", "A pé e curiosas", "Bicos" }, kindIcons = { "auto_stories", "local_shipping", "flag", "bolt", "directions_walk", "attach_money" };
    public static string KindName(Quest q) { return kindNames[Mathf.Max(0, Array.IndexOf(Kinds, q.kind))]; } public static string KindName(string k) { return kindNames[Array.IndexOf(Kinds, k)]; } public static string KindIcon(string k) { return kindIcons[Array.IndexOf(Kinds, k)]; }
    static readonly List<Quest> avail = new List<Quest>(); public static List<Quest> Available() { return avail; }
    static void Refresh() { avail.Clear(); if (Story.Plain && Story.Has("plain")) return; foreach (var q in Order) if (q.offer && !Done(q.id) && !IsActive(q.id) && Story.Ok(q.need, q.giver)) avail.Add(q); }
    /// Where the person stands who hands out this mission.
    public static Vector3? GiverAt(Quest q) { if (q.giver == null) return null; return Missions.Where(q.giver); }
    static Convo Offered(string npc) { foreach (var q in avail) if (q.giver == npc) { Begin(q.id); return TalkFor(npc); } return null; }
    /// What somebody has to say for a running mission, or a new one of theirs.
    public static Convo Mission(string npc) { return TalkFor(npc) ?? Offered(npc); } public static bool HasOffer(string npc) { foreach (var q in avail) if (q.giver == npc) return true; return false; }
    static void Forget(Quest q) { Story.ClearPrefix("mf_" + q.id + "_"); foreach (var s in q.steps) if (s.convo != null) Story.Set("s_" + s.convo, 0); }
    /// Give a mission back ("agora não"): it can be picked up again later.
    public static void Drop(string id) { var r = Active.Find(x => x.def.id == id); if (r == null || !r.def.offer) return; Active.Remove(r); Missions.Stop(id); if (r.def.clean != null) r.def.clean(); Forget(r.def); if (pinned == id) pinned = null; Refresh(); }
    /// Something went wrong: back to the last checkpoint, everything set up again.
    public static void Fail(string id, string why) { var r = Active.Find(x => x.def.id == id); if (r == null) return; Game.I.Say(why + "  Dá para tentar de novo!", UI.Pink); Sfx.Play("lose"); Missions.Stop(id); Minis.Keep = true; if (r.def.clean != null) r.def.clean(); Minis.Keep = false; Story.ClearPrefix("mf_" + id + "_"); r.step = r.def.retry; r.latch = false; Missions.Current = id; if (r.S != null && r.S.start != null) r.S.start(); StoryBus.Fire("mission_fail:" + id); }
    static Run ghost;
    /// What is left of the council tax debt.
    public static float Debt { get { return Mathf.Max(0, 15000 - Story.V("debtpaid")); } }

    public static void Begin(string id)
    {
        var q = Def(id); if (q == null) { Debug.LogWarning("no quest " + id); return; } if (IsActive(id) || Done(id)) return; var r = new Run { def = q }; if (q.offer) Forget(q); Active.Add(r); avail.Remove(q); if (!q.side || q.offer || Focus == null) pinned = id; Missions.Current = id; Game.I.Say((q.repeat ? "Bico: " : q.offer ? "Missão: " : q.side ? "Nova missãozinha: " : "Novo capítulo: ") + q.title, UI.Pink); Sfx.Play("card"); if (r.S != null && r.S.start != null) r.S.start();
    }
    public static void Resume(string id, int step, bool latch) { var q = Def(id); if (q == null) return; var r = new Run { def = q, step = Mathf.Min(step, q.steps.Count - 1), latch = latch }; Active.Add(r); Missions.Current = id; if (r.S != null && r.S.start != null) r.S.start(); }
    public static void Pin(string id) { pinned = id; }
    /// The quest shown on screen.
    public static string Pinned { get { return pinned; } } public static Run Focus { get { var a = avail.Find(q => q.id == pinned); if (a != null) { if (ghost == null || ghost.def != a) { ghost = new Run { def = new Quest { id = a.id, title = a.title, desc = a.desc, side = true, offer = true } }; var g = a; ghost.def.steps.Add(new Step { text = "Fale com " + Cast.Name(a.giver) + (a.where != null ? ", " + Folk.Text(a.giver, a.where) : "") + ".", at = () => { var v = GiverAt(g); return v == null ? v : v.Value + Vector3.up * 1.75f; } }); } return ghost; } return Active.FirstOrDefault(r => r.def.id == pinned) ?? Active.FirstOrDefault(r => !r.def.side) ?? Active.FirstOrDefault(); } }

    static bool Finished(Run r) { var s = r.S; if (r.latch) return true; if (s.convo != null && Story.WasSeen(s.convo)) return true; return s.done != null && s.done(); }
    public static void Tick()
    {
        if (Story.Plain && Story.Has("plain")) return;
        for (int i = 0; i < Active.Count; i++)
        {
            var r = Active[i]; int guard = 0; bool moved = false; while (r.S != null && Finished(r) && guard++ < 30) { r.step++; r.latch = false; moved = true; Missions.Current = r.def.id; if (r.S != null && r.S.start != null) r.S.start(); }
            if (r.S == null) { Active.RemoveAt(i--); Complete(r.def); } else if (moved) Sfx.Play("coin", .5f);
        }
        Refresh(); foreach (var q in Order) if (!q.offer && q.need != "" && !(q.chain && Active.Any(a => a.def.chain)) && !Done(q.id) && !IsActive(q.id) && (!q.side || Active.Count(a => a.def.side && !a.def.offer) < 3) && Story.Ok(q.need)) { Begin(q.id); break; }
        Campaign.Tick();
    }
    static void Complete(Quest q)
    {
        Missions.Stop(q.id); if (q.clean != null) q.clean(); if (q.repeat) { Game.I.Say("Bico feito: " + q.title, UI.Green); Sfx.Play("win", .8f); if (q.end != null) q.end(); Forget(q); Story.Add("n_" + q.id, 1); StoryBus.Fire("quest:" + q.id); return; }
        Story.Set("q_" + q.id, Mathf.Max(1, Game.I.day)); Game.I.Say("Concluído: " + q.title, UI.Green); Sfx.Play("win", .8f); if (q.money > 0) Game.I.Earn(Dif.Pay(q.money), q.grandpa ? "Envelope do Vovô: " + q.title : q.title); if (q.rep > 0) Game.I.rep = Mathf.Min(100, Game.I.rep + q.rep); if (q.love > 0 && q.who != null) Story.Love(q.who, q.love); if (q.lesson != null) Story.Learn(q.lesson); if (q.note != null) Story.Note(q.note); if (q.end != null) q.end(); if (q.side) Story.Add("sidedone", 1); StoryBus.Fire("quest:" + q.id);
    }
    public static void OnBus(string e, float v) { foreach (var r in Active) { var s = r.S; if (s != null && s.on != null && (s.on.EndsWith("*") ? e.StartsWith(s.on.TrimEnd('*')) : e == s.on) && (s.val == null || s.val(v))) r.latch = true; } }
    /// The conversation a running quest wants with this person now.
    public static Convo TalkFor(string npc) { foreach (var r in Active) { var s = r.S; if (s != null && s.npc == npc && s.convo != null && !Story.WasSeen(s.convo)) return Talk.Get(s.convo); } return null; }

    // ---- building blocks for QuestData
    static Quest cur; public static Quest Last { get { return cur; } }
    public static Quest Q(string id, string title, string who, string need, string desc, bool side = false) { cur = new Quest { id = id, title = title, who = who, need = need, desc = desc, side = side }; Order.Add(cur); return cur; }
    public static Step S(string text, Func<bool> done, Func<Vector3?> at = null, Action start = null) { var s = new Step { text = text, done = done, at = at, start = start }; cur.steps.Add(s); return s; }
    public static Step TalkTo(string npc, string convo, string text = null) { var s = new Step { text = text ?? "Converse com " + Cast.Name(npc) + ".", npc = npc, convo = convo }; cur.steps.Add(s); return s; }
    public static Step Ring(string npc, string convo) { var s = new Step { text = Cast.Name(npc) + " vai ligar. [C] atende o celular.", convo = convo, start = () => Phone.Call(npc, convo) }; cur.steps.Add(s); return s; }
    public static Step On(string ev, string text, Func<float, bool> val = null, Func<Vector3?> at = null) { var s = new Step { text = text, on = ev, val = val, at = at }; cur.steps.Add(s); return s; }
    public static Step Go(string text, Vector3 p, float radius, Func<bool> also = null) { return S(text, () => Near(p, radius) && (also == null || also()), () => p + Vector3.up * 1.5f); }
    public static Step Fix(string job, string text) { var st = S(text, () => Story.Has("job_" + job), () => Coach.Text(job, Who(job)) != null ? Coach.At : Jobs.I.cur != null && Jobs.I.cur.story == job ? (Vector3?)(Jobs.BayPos + Vector3.up * 1.6f) : null, () => Campaign.Push(job)); st.live = () => Coach.Text(job, Who(job)); return st; }
    static string Who(string job) { var j = Campaign.Job(job); return j != null ? Cast.Name(j.girl) : ""; }
    public static bool Near(Vector3 p, float r) { var q = Game.I.player.transform.position; if (Game.I.player.Driving) q = Game.I.player.car.transform.position; return new Vector2(q.x - p.x, q.z - p.z).magnitude < r; }
}
