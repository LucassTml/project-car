using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// The story's memory: variables, friendships, lessons, quests. Everything is saved under the key "story".
public static class Story
{
    [Serializable] class KV { public string k; public float v; }
    [Serializable] class QS { public string id; public int step; public bool latch; }
    [Serializable] class Save { public List<KV> vars = new List<KV>(); public List<QS> quests = new List<QS>(); public List<string> lessons = new List<string>(), diary = new List<string>(), missed = new List<string>(); public string car = ""; }
    static readonly Dictionary<string, float> vars = new Dictionary<string, float>(); public static readonly List<string> Lessons = new List<string>(), Diary = new List<string>();
    /// Commands "act:name" in conversations.
    public static readonly Dictionary<string, Action> Acts = new Dictionary<string, Action>();
    public static string LastCar = ""; public static Transform Root;
    /// The regression tests of the car systems start without the tutorial car.
    public static bool Plain { get { if (plain == null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-selftest"); string m = i >= 0 && i + 2 < a.Length ? a[i + 2] : ""; plain = i >= 0 && !m.StartsWith("cam") && !m.StartsWith("restart"); } return plain.Value; } set { plain = value; } } static bool? plain;

    public static void Build(Transform root)
    {
        Root = root; Npc.EnsureCast(root); if (!StoryMind.I) new GameObject("StoryMind").AddComponent<StoryMind>(); Talk.Load(); Quests.Init(); StoryBus.OnEvent -= OnBus; StoryBus.OnEvent += OnBus; Missions.Init(); Folk.Init(); SaveGame.Register("story", ToJson, FromJson); StoryTests.Register(); MakeServices();
        SaveGame.Title = () => Quests.Done("tutorial") ? "Capítulo " + Chapter + ": " + ChapterName : "Prólogo: O Fusca que não quer pegar"; Dev.Extra["Pular objetivo"] = () => { var r = Quests.Focus; if (r != null) { var c = r.S != null ? r.S.convo : null; if (c != null) Seen(c); r.latch = true; } }; Dev.Extra["Terminar serviço"] = StoryTests.FixJob; Dev.Extra["Empréstimo vence hoje"] = () => { if (Loans.Cur == null) Loans.Take(200, false); Loans.Cur.due = Game.I.day; }; Dev.Extra["Confiança do banco 100"] = () => Loans.Set(100); Dev.Extra["Todas as conquistas"] = () => { foreach (var f in Feats.All) Feats.Got(f.id); }; Dev.Extra["+5 serviços da história"] = () => Add("storyjobs", 5); Dev.Extra["Amizades +10"] = () => { foreach (var id in Cast.Order) Love(id, 10); };
    }
    static void MakeServices()
    {
        CounterPanel.Owners(); FestDirector.Init();
        Services.Add("rafa", "Tem roda usada? (R$ 90)", () => { if (Game.I.Pay(90, "Roda usada da Rafa")) { PartItem.Make(PartDB.Parts["wheel.uni"], UnityEngine.Random.Range(.55f, .85f), Game.I.player.transform.position + Game.I.player.transform.forward + Vector3.up * .5f); Game.I.Say("Uma roda usada, escolhida que nem melancia."); } }, () => PartDB.Parts.ContainsKey("wheel.uni"));
        Services.Add("duda", "Dá pra adiantar minha entrega?", () => { foreach (var o in Deliveries.I.orders) o.left = Mathf.Min(o.left, 6); Game.I.Say("A Duda piscou. Já está chegando!"); }, () => Deliveries.I.orders.Count > 0 && HeartLevel("duda") >= 1);
    }
    static string ToJson()
    {
        var s = new Save { lessons = Lessons.ToList(), diary = Diary.ToList(), car = LastCar, missed = Phone.Waiting() }; foreach (var v in vars) s.vars.Add(new KV { k = v.Key, v = v.Value }); foreach (var q in Quests.Active) s.quests.Add(new QS { id = q.def.id, step = q.step, latch = q.latch }); return JsonUtility.ToJson(s);
    }
    /// Save and load without leaving the game (checks).
    public static void Roundtrip() { FromJson(ToJson()); }
    static void FromJson(string js)
    {
        vars.Clear(); Missions.StopAll(); Lessons.Clear(); Diary.Clear(); Quests.Active.Clear(); Phone.Clear(); LastCar = ""; StoryMind.I.ResetAll(); Npc.ResetAll();
        if (string.IsNullOrEmpty(js)) { if (Plain) Set("plain"); else StoryMind.I.NewGame(); return; }
        var s = JsonUtility.FromJson<Save>(js); foreach (var v in s.vars) vars[v.k] = v.v; Lessons.AddRange(s.lessons); Diary.AddRange(s.diary); LastCar = s.car ?? ""; foreach (var q in s.quests) Quests.Resume(q.id, q.step, q.latch); foreach (var m in s.missed) { int i = m.IndexOf('|'); if (i > 0) Phone.Call(m.Substring(0, i), m.Substring(i + 1), 20); }
        QuestData.PlaceVo(); if (Environment.CommandLine.Contains("-selftest")) Debug.Log("[story] loaded " + vars.Count + " vars, quests " + string.Join(",", Quests.Active.Select(q => q.def.id + ":" + q.step)) + ", lessons " + Lessons.Count + ", job " + (Jobs.I.cur == null ? "-" : Jobs.I.cur.story + " " + Jobs.I.cur.state + " car " + (bool)Jobs.I.car + " body " + (bool)Jobs.I.Body) + ", focus: " + (Quests.Focus != null ? Quests.Focus.Text : "-"));
    }

    // ---------------- variables
    public static float V(string k) { float v; return vars.TryGetValue(k, out v) ? v : 0; }
    public static bool Has(string k) { return V(k) != 0; }
    public static void Set(string k, float v = 1) { vars[k] = v; }
    public static void ClearPrefix(string p) { foreach (var k in vars.Keys.Where(k => k.StartsWith(p)).ToList()) vars.Remove(k); }
    public static void Add(string k, float d) { vars[k] = V(k) + d; }
    public static void Seen(string convo) { if (!convo.StartsWith("_")) Set("s_" + convo, Mathf.Max(1, Game.I.day)); }
    public static bool WasSeen(string convo) { return Has("s_" + convo); }
    static readonly int[] lv = { 3, 9, 18, 30, 45 };
    public static int HeartLevel(string npc) { float p = V("hp_" + npc); int n = 0; while (n < 5 && p >= lv[n]) n++; return n; }
    public static void Love(string npc, int d)
    {
        int a = HeartLevel(npc); vars["hp_" + npc] = Mathf.Max(0, V("hp_" + npc) + d); int b = HeartLevel(npc); if (b > a) { Game.I.Say("Amizade com " + Cast.Name(npc) + ": " + new string('♥', b), UI.Pink); Sfx.Play("win", .6f); StoryBus.Fire("heart:" + npc, b); }
    }
    static readonly string[] chapters = { "A chave da oficina", "Graxa até o cotovelo", "Peças no lugar", "Asfalto de verdade", "Coração do motor", "A Liga da Vila", "O caminho do mar", "Quatro minutos e onze", "A rainha da pista", "A Subida" }; public static string ChapterName { get { return chapters[Mathf.Clamp(Chapter, 0, chapters.Length - 1)]; } }
    public static int Chapter { get { return (int)V("chapter"); } }

    static float Val(string n, string npc)
    {
        var g = Game.I; switch (n)
        {
            case "h": return HeartLevel(npc); case "rep": return g.rep; case "day": return g.day; case "hour": return g.hour; case "money": return g.money; case "jobs": return g.jobsDone; case "ch": return Chapter; case "sj": return V("storyjobs"); case "night": return g.hour >= 18 || g.hour < 5.5f ? 1 : 0; case "morning": return g.hour >= 5.5f && g.hour < 12 ? 1 : 0; case "hungry": return g.hunger > 65 ? 1 : 0; case "tired": return g.fatigue > 70 ? 1 : 0; case "wheels": return Missions.Mine(c => c.def.id != Workshop.Moped || V("storyjobs") >= 3) ? 1 : 0; /* the little motorcycle from day one does not open the driving missions at once */ case "moto": { var d = PartDB.Cars.Find(c => c.id == LastCar); return d != null && d.kind == Kind.Moto ? 1 : 0; }
        }
        if (n == "mods" || n == "car_here" || n.StartsWith("mod_")) return ShopWork.Val(n); if (n == "meet") return MeetNight.Open ? 1 : 0; return V(n);
    }
    /// "h>=2, !met_kenji, car=fusca, day>3"
    public static bool Ok(string need, string npc = "")
    {
        if (string.IsNullOrEmpty(need)) return true;
        foreach (var part in need.Split(','))
        {
            var s = part.Trim(); if (s == "") continue; bool neg = s[0] == '!'; if (neg) s = s.Substring(1); int i = s.IndexOfAny(new[] { '<', '>', '=' }); bool ok;
            if (i < 0) ok = Val(s, npc) != 0; else if (s.StartsWith("car=")) ok = LastCar == s.Substring(4); else if (s.StartsWith("done=")) ok = Has("q_" + s.Substring(5)); else if (s.StartsWith("seen=")) ok = WasSeen(s.Substring(5));
            else { string op = i + 1 < s.Length && s[i + 1] == '=' ? s.Substring(i, 2) : s.Substring(i, 1); float a = Val(s.Substring(0, i).Trim(), npc), b; if (!float.TryParse(s.Substring(i + op.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { Debug.LogWarning("bad condition " + need); return false; } ok = op == ">=" ? a >= b : op == "<=" ? a <= b : op == ">" ? a > b : op == "<" ? a < b : a == b; }
            if (ok == neg) return false;
        }
        return true;
    }
    /// Runs "a, b, c" and returns how much the current person's friendship moved.
    public static int Run(string cmds, string npc)
    {
        int love = 0; foreach (var part in cmds.Split(','))
        {
            var s = part.Trim(); if (s == "") continue; if (s[0] == '+' || s[0] == '-') { int c = s.IndexOf(':'); if (c > 0) Love(s.Substring(1, c - 1), int.Parse(s.Substring(c + 1)) * (s[0] == '-' ? -1 : 1)); else { int d = int.Parse(s.Substring(s[0] == '+' ? 1 : 0)); love += d; Love(npc, d); } continue; }
            int k = s.IndexOf(':'); string op = k < 0 ? s : s.Substring(0, k), arg = k < 0 ? "" : s.Substring(k + 1), an = arg; float av = 1; int e = arg.IndexOf('='); if (e > 0) { an = arg.Substring(0, e); av = float.Parse(arg.Substring(e + 1), CultureInfo.InvariantCulture); }
            switch (op)
            {
                case "set": Set(an, av); break; case "add": Add(an, av); break; case "pay": { float v = float.Parse(arg, CultureInfo.InvariantCulture); Set("paid", Game.I.Pay(v, "Papo com " + Cast.Name(npc)) ? 1 : 0); break; }
                case "earn": Game.I.Earn(float.Parse(arg, CultureInfo.InvariantCulture), Cast.Name(npc)); break; case "rep": Game.I.rep = Mathf.Clamp(Game.I.rep + float.Parse(arg, CultureInfo.InvariantCulture), 0, 100); break;
                case "quest": Quests.Begin(arg); break; case "lesson": Learn(arg); break; case "diary": Note(arg); break; case "item": Add("g_" + arg, 1); Game.I.Say("Na mochila: " + Gifts.Get(arg).name, UI.Yellow); break;
                case "give": Deliveries.I.Add(new List<string> { arg }, true); break; case "fire": StoryBus.Fire(arg); break; case "act": { Action f; if (Acts.TryGetValue(arg, out f)) f(); else Debug.LogWarning("no act " + arg); break; }
                default: Debug.LogWarning("unknown command " + s); break;
            }
        }
        return love;
    }
    public static bool KnownCommand(string s) { int k = s.IndexOf(':'); string op = k < 0 ? s : s.Substring(0, k), arg = k < 0 ? "" : s.Substring(k + 1); switch (op) { case "set": case "add": case "diary": case "fire": return arg != ""; case "pay": case "earn": case "rep": float f; return float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out f); case "quest": return Quests.Def(arg) != null; case "lesson": return Campaign.Lesson(arg) != null; case "item": return Gifts.Get(arg) != null; case "give": return PartDB.Parts.ContainsKey(arg) || ShopStock.X(arg) != null; case "act": return Acts.ContainsKey(arg); } return s.Length > 1 && (s[0] == '+' || s[0] == '-'); }
    public static string Fill(string t) { t = Lang.T(t); if (t.IndexOf('{') < 0) return t; var c = PartDB.Cars.Find(x => x.id == LastCar); return t.Replace("{carro}", c != null ? c.name : Lang.T("carro")).Replace("{dia}", Game.I.day.ToString()).Replace("{jobs}", Game.I.jobsDone.ToString()).Replace("{divida}", Game.Brl(Quests.Debt)).Replace("{lastpos}", Mathf.Max(1, (int)V("lastpos")).ToString()); }

    public static void Learn(string id) { var l = Campaign.Lesson(id); if (l == null || Lessons.Contains(id)) return; Lessons.Add(id); Game.I.Say("Lição nova no caderno [J]: " + l.title, UI.Green); Sfx.Play("card"); StoryBus.Fire("lesson:" + id, Lessons.Count); }
    public static void Note(string id) { if (!Diary.Contains(id)) { Diary.Add(id); Game.I.Say("Guardado no caderno [J]", UI.Yellow); } }

    /// Friends' help. 1 = normal price.
    public static float PriceFactor(string part) { float f = 1; int a = HeartLevel("akemi"); if (V("cupom") >= Game.I.day) f -= .10f; f -= a >= 5 ? .15f : a >= 4 ? .1f : a >= 2 ? .05f : 0; if (part != null && part.StartsWith("wheel") && HeartLevel("rafa") >= 3) f -= .15f; if (part != null && part.StartsWith("oil") && HeartLevel("yumi") >= 3) f -= .1f; return f; }

    static void OnBus(string e, float v)
    {
        if (e.StartsWith("fit:")) EngineGuide.Fitted(e.Substring(4)); if (e.StartsWith("first_start:")) { Set("ran_" + e.Substring(12)); if (e == "first_start:gol") Set("golruns"); }
        else if (e.StartsWith("race_finish:")) { Add("races", 1); if (v == 1) { Add("wins", 1); Set("won_" + e.Substring(12)); } if (v <= 3) Set("podium"); Set("lastpos", v); } else if (e.StartsWith("race_best:")) Set("best_" + e.Substring(10), v); else if (e.StartsWith("arcade:")) { string k = "arc_" + e.Substring(7); if (v > V(k)) Set(k, v); Add("arcades", 1); } else if (e == "blackjack_win") { Add("bjwins", 1); if (v > V("bjbest")) Set("bjbest", v); } else if (e == "dog_sit") Set("dogsit"); else if (e == "slot_jackpot") Set("jackpot"); else if (e.StartsWith("car_bought")) Add("bought", 1);
        Quests.OnBus(e, v);
    }
}
