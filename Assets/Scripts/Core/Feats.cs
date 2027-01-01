using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// Achievements. They belong to the profile, not to one save, so a lost save does not take them away.
/// Anybody can give one with Feats.Got("id") or StoryBus.Fire("feat:id"); most are found out here from events and from the state of the game.
public class Feats : MonoBehaviour
{
    public class F { public string id, name, how, icon, cat; public bool secret; public Func<bool> ok; public string ev; public int need = 1, max; }
    [Serializable] class One { public string id, when; } [Serializable] class Num { public string k; public int n; } [Serializable] class Data { public List<One> got = new List<One>(); public List<Num> num = new List<Num>(); }
    static Data d = new Data(); static readonly Dictionary<string, int> cnt = new Dictionary<string, int>(); static readonly HashSet<string> have = new HashSet<string>(); static int prof = -2; static bool dirty;
    public static readonly List<F> All = new List<F>(); static readonly Dictionary<string, F> map = new Dictionary<string, F>(); public static Feats I;
    public static readonly string[] Cats = { "Oficina", "Carros", "Estrada", "Vila", "Dinheiro", "Jogos", "Vale" };
    public static int Count { get { return All.Count(f => have.Contains(f.id)); } } public static bool Has(string id) { return have.Contains(id); }
    public static string When(string id) { var o = d.got.Find(x => x.id == id); return o == null ? "" : o.when; }
    static int N(string ev) { int n; return cnt.TryGetValue(ev, out n) ? n : 0; }
    /// How far a counted one is, "" when it is not counted.
    public static string Progress(F f) { return f.ev != null && f.need > 1 && !Has(f.id) ? Mathf.Min(N(f.ev), f.need) + "/" + f.need : ""; }

    static F A(string cat, string id, string icon, string name, string how, Func<bool> ok = null) { var f = new F { cat = cat, id = id, icon = icon, name = name, how = how, ok = ok }; All.Add(f); map[id] = f; return f; }
    /// ev: name of an event, with * at the end for "starts with". Counted until need.
    static F E(string cat, string id, string icon, string name, string how, string ev, int need = 1, int max = 0) { var f = A(cat, id, icon, name, how); f.ev = ev; f.need = need; f.max = max; return f; }
    static F S(F f) { f.secret = true; return f; }
    static float V(string k) { return Story.V(k); } static IEnumerable<Car> Mine { get { return Car.All.Where(c => c && c.owned && c.def.id != TowRig.Id); } }
    static void Build()
    {
        if (All.Count > 0) return; string o = "Oficina", c = "Carros", e = "Estrada", v = "Vila", m = "Dinheiro", j = "Jogos", w = "Vale";
        A(o, "tutorial", "build", "Primeira graxa", "Conserte o Fusca da Dona Tereza.", () => Quests.Done("tutorial")); A(o, "gol", "directions_car", "Ele vive!", "Faça o Gol do Vovô ligar.", () => Story.Has("golruns")); A(o, "jobs10", "handyman", "Dez clientes satisfeitos", "Entregue 10 serviços.", () => Game.I.jobsDone >= 10); A(o, "jobs30", "engineering", "A fila dobra a esquina", "Entregue 30 serviços.", () => Game.I.jobsDone >= 30); A(o, "jobs75", "workspace_premium", "Patrimônio da vila", "Entregue 75 serviços.", () => Game.I.jobsDone >= 75);
        A(o, "fama", "star", "Todo mundo sabe seu nome", "Chegue a 100 de fama.", () => Game.I.rep >= 99.5f); E(o, "oleo", "oil_barrel", "Sem pingar no pé", "Troque o óleo de um motor pelo bujão.", "oil_plug"); A(o, "licoes", "menu_book", "Leu o manual inteiro", "Aprenda 9 lições sobre motor.", () => Story.Lessons.Count >= 9); E(o, "swap", "swap_horiz", "Coração transplantado", "Ligue um carro com motor de outro.", "swap_run:*"); E(o, "turbo", "air", "Espirro de turbo", "Instale um turbo.", "mod:turbo"); E(o, "dyno", "speed", "A verdade dói", "Meça um carro no dinamômetro.", "dyno_run:*"); E(o, "pintura", "palette", "Cor de personalidade", "Termine um trabalho na cabine de pintura.", "booth_done:*");
        S(E(o, "espanou", "settings", "Só mais um tequinho", "Espane uma rosca.", "strip")); S(E(o, "biela", "warning", "Biela na janela", "Estoure um motor.", "boom")); S(E(o, "fogo", "local_fire_department", "Bombeira de plantão", "Apague o fogo de um motor.", "fire_out")); S(E(o, "errou", "sentiment_dissatisfied", "Volta aqui, moça", "Entregue um carro que ainda tinha defeito.", "job_wrong:*"));
        A(c, "carros3", "garage", "Virou coleção", "Tenha 3 carros ou motos.", () => Mine.Count() >= 3); A(c, "carros8", "warehouse", "Precisa de terreno", "Tenha 8 carros ou motos.", () => Mine.Count() >= 8); A(c, "km50", "route", "Já dá para ir até o mar", "Rode 50 km com carros seus.", () => Mine.Sum(x => x.odo) >= 50); A(c, "km250", "public", "Brasil afora", "Rode 250 km com carros seus.", () => Mine.Sum(x => x.odo) >= 250); A(c, "v150", "speed", "O volante treme", "Passe de 150 km/h num carro seu.", () => Fast(150, false)); A(c, "v220", "rocket_launch", "A paisagem virou risco", "Passe de 220 km/h num carro seu.", () => Fast(220, false)); A(c, "moto90", "two_wheeler", "Vento no dente", "Passe de 90 km/h numa moto.", () => Fast(90, true)); E(c, "mods5", "tune", "Nada original", "Instale 5 peças de preparação.", "mod:*", 5); S(E(c, "virou", "sync_problem", "Teto também é chão", "Desvire um carro.", "upright")); S(E(c, "guinchada", "phone_in_talk", "Alô, Seu Tião?", "Volte para casa de guincho.", "tow"));
        E(e, "guincho1", "local_shipping", "O problema dos outros", "Termine um chamado de guincho.", "tow_done:*"); E(e, "guincho10", "local_shipping", "Plantão 24 horas", "Termine 10 chamados de guincho.", "tow_done:*", 10); E(e, "celeiro", "home_work", "Debaixo da lona", "Encontre um carro abandonado.", "barn_found:*"); E(e, "restauro", "auto_awesome", "Do galinheiro ao brilho", "Restaure um carro abandonado.", "barn_restored:*"); E(e, "corrida1", "sports_score", "Bandeira quadriculada", "Vença uma corrida no autódromo.", "race_finish:*", 1, 1); E(e, "corujas", "nightlight", "Rainha da noite", "Vença todos os rivais da noite.", "night_queen"); E(e, "raro", "diamond", "Só existem três", "Ache uma peça rara.", "rare:*"); E(e, "raro6", "diamond", "Museu particular", "Ache 6 peças raras.", "rare:*", 6); E(e, "expo", "emoji_events", "A mais bonita do sábado", "Fique em 1º na exposição de carros.", "show_end:*", 1, 1);
        A(v, "amiga", "favorite", "Amiga de verdade", "Chegue a 80 de amizade com alguém.", () => Cast.Order.Any(x => V("hp_" + x) >= 80)); E(v, "presentes", "redeem", "Mão aberta", "Dê 5 presentes.", "gift:*", 5); A(v, "conhece", "groups", "Bom dia, vizinhança", "Conheça 15 pessoas.", () => Cast.Order.Count(x => Story.Has("met_" + x)) >= 15); E(v, "dog", "pets", "Quem é o bom menino?", "Faça carinho no Caramelo 10 vezes.", "dog_pet", 10); E(v, "peixe", "phishing", "História de pescadora", "Pegue 5 peixes.", "fish:*", 5); E(v, "festa", "celebration", "Arroz de festa", "Vá a uma festa da vila.", "fest_game:*"); E(v, "foto", "photo_camera", "Sorria", "Tire 5 fotos.", "photo", 5); A(v, "missoes10", "flag", "Pau para toda obra", "Termine 10 missões.", () => Quests.Order.Count(q => Quests.Done(q.id)) >= 10); A(v, "missoes40", "military_tech", "A vila deve uma para você", "Termine 40 missões.", () => Quests.Order.Count(q => Quests.Done(q.id)) >= 40); E(v, "castelo", "beach_access", "Engenharia de areia", "Faça um castelo na praia.", "sandcastle"); E(v, "final", "menu_book", "O que o Vovô deixou", "Termine a história principal.", "ending");
        A(m, "rico1", "savings", "Colchão recheado", "Tenha R$ 10.000.", () => Game.I.money >= 10000); A(m, "rico2", "account_balance", "Gerente liga no aniversário", "Tenha R$ 50.000.", () => Game.I.money >= 50000); A(m, "rico3", "diamond", "Troca o carro porque sujou", "Tenha R$ 200.000.", () => Game.I.money >= 200000); E(m, "iptu", "receipt_long", "De papel passado", "Quite o IPTU da oficina.", "debt_paid"); E(m, "nome", "verified", "Nome limpo", "Pague um empréstimo no prazo.", "loan_paid"); E(m, "nome5", "handshake", "Fio do bigode", "Pague 5 empréstimos no prazo.", "loan_paid", 5); S(E(m, "cobranca", "nights_stay", "Bateram na porta", "Não pague o banco.", "loan_death")); S(A(m, "zerada", "money_off", "Nem para o pastel", "Fique com menos de R$ 1.", () => Game.I.money < 1 && Quests.Done("tutorial")));
        A(c, "bike_first", "pedal_bike", "Sem gasolina", "Ande numa bicicleta da vila."); A(c, "bike_fast", "downhill_skiing", "Ladeira abaixo", "Passe de 38 km/h de bicicleta."); A(c, "bike_10km", "directions_bike", "Perna de aço", "Pedale 10 km."); A(e, "bike_stations", "route", "Volta completa", "Pegue uma bicicleta em cada um dos 12 pontos.");
        E(j, "natural", "style", "Vinte e um de mão", "Faça um blackjack natural.", "blackjack_natural"); E(j, "jackpot", "casino", "Três capivaras", "Ganhe o jackpot do caça-níquel.", "slot_jackpot"); E(j, "recorde", "sports_esports", "Suas iniciais na tela", "Bata um recorde no fliperama.", "arcade_record:*"); E(j, "garra", "precision_manufacturing", "A garra é justa", "Pegue um prêmio na máquina de garra.", "claw_win:*"); E(j, "pinball", "blur_circular", "Três bolas no ar", "Faça multibola no pinball.", "pinball_multiball"); E(j, "minas", "flag", "Pisou em ovos", "Vença o Campo Minado.", "mines_win");
        var ic = new Dictionary<string, string> { { "vale_desenhos", "draw" }, { "vale_clotilde", "egg" }, { "vale_bomba", "water_drop" }, { "vale_foto", "photo_camera" }, { "vale_ceci", "menu_book" }, { "vale_comprido", "visibility" }, { "vale_olavo", "cookie" }, { "mar_tereza", "beach_access" } }; foreach (var l in MatoTalk.Feats) { var q = l.Split('|'); string pic; var f = A(q[0] == "mar_tereza" ? v : w, q[0], ic.TryGetValue(q[0], out pic) ? pic : "forest", q[1], q[2]); f.secret = q.Length > 3 && q[3].Trim() != ""; }
        S(E(w, "vale_carro", "key", "O que ela guardava", "Ache o segredo do Vale do Apito.", "vale_secret:car"));
        foreach (var l in Extra) l();
    }
    /// Other files add theirs here (before the first use): Feats.Extra.Add(() => Feats.Add(...)).
    public static readonly List<Action> Extra = new List<Action>();
    public static void Add(string cat, string id, string icon, string name, string how, bool secret = false) { if (map.ContainsKey(id)) return; var f = A(cat, id, icon, name, how); f.secret = secret; }
    static bool Fast(float kmh, bool moto) { var p = Game.I.player; return p && p.Driving && p.car && p.car.owned && p.car.Moto == moto && Mathf.Abs(p.car.speed) * 3.6f >= kmh; }

    // ---------- giving
    static string File_ { get { return SaveGame.ProfileFile("conquistas.json"); } }
    static string from; /* the file this list was read from */ static void Load() { prof = SaveGame.Cur; from = File_; d = new Data(); cnt.Clear(); have.Clear(); quiet = true; var f = File_; if (f == null || !File.Exists(f)) return; try { d = JsonUtility.FromJson<Data>(File.ReadAllText(f)) ?? new Data(); } catch (Exception x) { Debug.LogWarning(x.Message); } foreach (var g in d.got) have.Add(g.id); foreach (var n in d.num) cnt[n.k] = n.n; }
    static void Write() { dirty = false; var f = File_; if (f == null) return; if (f != from) { if (File.Exists(f)) return; /* a list read while testing must never replace a real one */ from = f; } d.num = cnt.Select(k => new Num { k = k.Key, n = k.Value }).ToList(); try { File.WriteAllText(f, JsonUtility.ToJson(d)); } catch (Exception x) { Debug.LogWarning(x.Message); } }
    public static void Got(string id)
    {
        Build(); F f; if (Creative.On || !map.TryGetValue(id, out f) || !have.Add(id)) return; d.got.Add(new One { id = id, when = DateTime.Now.ToString("dd/MM/yyyy") }); dirty = true; if (quiet) { late++; return; } show.Enqueue(f);
    }
    /// The first look at an old save gives everything that was already reached with one line instead of a parade.
    static bool quiet = true; static int late; static readonly Queue<F> show = new Queue<F>(); static F now; static float at;
    static void On(string ev, float val)
    {
        if (Creative.On || Game.I == null || Game.I.title) return; if (ev.StartsWith("feat:")) { Got(ev.Substring(5)); return; } Build(); foreach (var f in All) { if (f.ev == null || have.Contains(f.id)) continue; bool hit = f.ev.EndsWith("*") ? ev.StartsWith(f.ev.Substring(0, f.ev.Length - 1)) : ev == f.ev; if (!hit || f.max > 0 && (val < 1 || val > f.max)) continue; if (f.need > 1) { int n = N(f.ev + "#" + f.id) + 1; cnt[f.ev + "#" + f.id] = n; cnt[f.ev] = Mathf.Max(N(f.ev), n); dirty = true; if (n < f.need) continue; } Got(f.id); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (I) return; var g = new GameObject("Feats"); DontDestroyOnLoad(g); I = g.AddComponent<Feats>(); StoryBus.OnEvent += On; }
    float t; int turn;
    void Update()
    {
        var g = Game.I; if (g == null) return; Loans.Tick(); Build(); if (prof != SaveGame.Cur) Load(); if (g.title || !g.player || Creative.On || !Boot.Ready) { if (g.title) { quiet = true; turn = 0; } return; } if ((t -= Time.unscaledDeltaTime) > 0) return; t = quiet ? .02f : .12f;
        if (All.Count == 0) return; var f = All[turn++ % All.Count]; if (f.ok != null && !have.Contains(f.id)) { bool ok = false; try { ok = f.ok(); } catch (Exception x) { Debug.LogWarning(f.id + " " + x.Message); } if (ok) Got(f.id); } if (quiet && turn > All.Count) { quiet = false; if (late > 0) g.Say(late == 1 ? "1 conquista que você já tinha feito foi guardada no perfil." : late + " conquistas que você já tinha feito foram guardadas no perfil.", UI.Yellow); late = 0; } if (dirty) Write();
    }
    void OnGUI()
    {
        if (Game.I != null && !Game.I.title) { Loans.Gui(); PcDesk.PocketHud(); }
        if (now == null) { if (show.Count == 0 || Game.I == null || Game.I.title) return; now = show.Dequeue(); at = Time.unscaledTime; Sfx.Play("feat", .8f); } float a = Time.unscaledTime - at; const float D = 5.4f; if (a > D) { now = null; return; } if (Hud.Hide) return;
        // slides in from the right with a small swing, the medal pops and a shine runs over the card
        UI.Begin(); GUI.depth = -5; float inn = Mathf.Clamp01(a / .55f), outt = Mathf.Clamp01((D - a) / .4f), e = 1 - Mathf.Pow(1 - inn, 3) * Mathf.Cos(inn * 5.2f), x = Mathf.Lerp(470, 0, e * outt * outt), half = Screen.width / (Screen.height / 1080f) / 2; var r = new Rect(960 + half - 24 - 420 + x, 196, 420, 88); Skin.Box(new Rect(r.x + 4, r.y + 6, r.width, r.height), new Color(0, 0, 0, .3f), 12); Skin.Box(r, UI.Dk(.04f, .95f), 12); UI.Rect(new Rect(r.x, r.yMax - 4, r.width * Mathf.Clamp01((D - a) / D), 4), Kit.Hex("ffc84a"));
        float pop = Mathf.Clamp01((a - .25f) / .45f), sc = pop <= 0 ? 0 : 1 + Mathf.Sin(pop * Mathf.PI) * .45f * (1 - pop) + (1 - pop) * .3f, z = 64 * Mathf.Min(1.4f, sc); var c = new Vector2(r.x + 48, r.center.y - 1); UI.Img(new Rect(c.x - z * .62f, c.y - z * .62f, z * 1.24f, z * 1.24f), "dot", Kit.Hex("ffc84a")); UI.Icon(new Rect(c.x - z / 2, c.y - z / 2, z, z), now.icon, UI.Dk(.11f, 1), Mathf.Max(1, (int)(z * .62f)));
        UI.T(new Rect(r.x + 100, r.y + 10, 300, 24), "Conquista desbloqueada", UI.Tiny, 16, TextAnchor.UpperLeft, Kit.Hex("ffc84a")); UI.T(new Rect(r.x + 100, r.y + 32, 306, 46), now.name, UI.H3, UI.Width(now.name, UI.H3) > 300 ? 19 : 25, TextAnchor.UpperLeft, Color.white); float sh = (a - .5f) / .7f; if (sh > 0 && sh < 1) { GUI.BeginGroup(r); UI.Img(new Rect(-120 + sh * 560, -20, 110, 130), "soft", new Color(1, .95f, .8f, .34f * Mathf.Sin(sh * Mathf.PI))); GUI.EndGroup(); }
    }

    // ---------- the page in the menu
    static Vector2 sc; static int cat;
    public static void Page(Rect r)
    {
        Build(); if (prof != SaveGame.Cur) Load(); int n = Count; UI.T(new Rect(r.x, r.y, 500, 40), n + " de " + All.Count + " conquistas", UI.H3, 26, TextAnchor.MiddleLeft); UI.Bar(new Rect(r.x + 330, r.y + 13, r.width - 340, 14), n / (float)All.Count, Kit.Hex("ffc84a"));
        var tabs = new[] { "Todas" }.Concat(Cats).ToArray(); cat = UI.Tabs(new Rect(r.x, r.y + 52, r.width, 54), tabs, cat, null); var l = cat == 0 ? All : All.Where(f => f.cat == Cats[cat - 1]).ToList(); l = l.OrderByDescending(f => Has(f.id)).ToList(); var v = new Rect(r.x, r.y + 122, r.width, r.height - 122); const int C = 3; float w = (v.width - 28) / C, h = 104; sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, v.width - 24, (l.Count + C - 1) / C * h));
        for (int i = 0; i < l.Count; i++) { var f = l[i]; bool on = Has(f.id), hide = f.secret && !on; var q = new Rect(i % C * w, i / C * h, w - 12, h - 12); if (q.yMax < sc.y || q.y > sc.y + v.height) continue; Skin.Box(q, on ? new Color(1, .80f, .30f, .16f) : new Color(1, 1, 1, .05f), 12); UI.Icon(new Rect(q.x + 12, q.y + 18, 56, 56), hide ? "help" : f.icon, on ? Kit.Hex("ffc84a") : new Color(1, 1, 1, .30f), 42); UI.T(new Rect(q.x + 82, q.y + 8, q.width - 90, 28), hide ? "???" : f.name, UI.Bold, 20, TextAnchor.UpperLeft, on ? Color.white : new Color(1, 1, 1, .62f)); string pr = Progress(f); UI.T(new Rect(q.x + 82, q.y + 34, q.width - 92, 54), (hide ? "Conquista secreta." : f.how) + (pr != "" ? "  <b>" + pr + "</b>" : "") + (on ? "\n<color=#ffc84a>" + When(f.id) + "</color>" : ""), UI.Small, 16, TextAnchor.UpperLeft); } GUI.EndScrollView();
    }
    /// For tests: forget everything (memory only).
    public static void Clear() { d = new Data(); cnt.Clear(); have.Clear(); show.Clear(); now = null; quiet = false; prof = SaveGame.Cur; }
}
