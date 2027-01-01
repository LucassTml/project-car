using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// Who the player is. Hana, or one of the other grandchildren of Vovô (by blood, by marriage or by lunch). Chosen when a new game starts, stored in the save ("quem"); saves from before version 13 are Hana.
/// The body keeps the id "hana" everywhere: Girl resolves it to the model of the chosen person, texts are renamed when they are shown (`Fix`, called by Lang.T and UI).
public static class Quem
{
    public class P { public string id, model, name, age, line, quirk, voice = "", hat = ""; public bool male; public float hunger = 1, sleep = 1, strip = 1, fuel = 1; }
    public static readonly P[] All = {
        new P { id = "hana", model = "hana", name = "Hana", age = "22 anos", line = "Neta do Vovô, criada debaixo de um Fusca. Aprende rápido e fala com os motores.", quirk = "A vila já conhece: 5% a mais nos serviços da oficina.", hat = "goggles" },
        new P { id = "tadeu", model = "p_tadeu", name = "Tadeu", age = "31 anos", male = true, line = "Dirigiu guincho por dez anos. Tem paciência para barro e para cliente.", quirk = "Mão boa no reboque: 10% a mais em cada guincho.", voice = "kenji" },
        new P { id = "dandara", model = "p_dandara", name = "Dandara", age = "27 anos", line = "Mecânica de pista. Trocava um câmbio em onze minutos e ainda reclamava do tempo.", strip = 1.22f, quirk = "Mão firme: bem mais difícil espanar um parafuso.", voice = "duda" },
        new P { id = "joca", model = "p_joca", name = "Joca", age = "24 anos", male = true, line = "Estudava à noite, consertava de madrugada. Ninguém nunca o viu dormir.", sleep = .7f, quirk = "Coruja: o sono chega 30% mais devagar.", voice = "ped07" },
        new P { id = "ivone", model = "p_ivone", name = "Ivone", age = "48 anos", line = "Trinta anos de balcão de autopeças. Sabe o preço de tudo e a desculpa de todos.", quirk = "Pechincha: 10% de volta em peças e compras na cidade.", voice = "tereza" },
        new P { id = "yara", model = "p_yara", name = "Yara", age = "25 anos", line = "Aprendeu em motor de barco, rio acima, onde a peça demora um mês para chegar.", hunger = .7f, quirk = "Come pouco e dura muito: a fome chega 30% mais devagar.", voice = "carol" },
        new P { id = "gilson", model = "p_gilson", name = "Gilson", age = "56 anos", male = true, line = "Motorista de ônibus aposentado. Aposentou do ônibus, não da graxa.", fuel = .9f, quirk = "Pé leve: os carros gastam 10% menos combustível.", voice = "tiao" } };
    public static P Now = All[0]; public static bool Hana { get { return Now == All[0]; } }
    /// Chosen in the menu for the game that is about to start.
    static string pending; public static bool Picking;
    public static string HatOf(string model) { if (model == "hana_base") return All[0].hat; var p = Array.Find(All, x => x.model == model); return p != null ? p.hat : ""; }
    public static P Get(string id) { return Array.Find(All, p => p.id == id) ?? All[0]; }
    public static void Set(string id) { var p = Get(id); if (p == Now) return; Now = p; fixedT.Clear(); own.Clear(); name1 = null; Voice.Forget(); Cast.Forget(); Girl.NewBody(); UI.ForgetPrompts(); Lang.Again(); }
    [Serializable] class S { public string who = "hana"; }
    public static void Persist()
    {
        SaveGame.Register("quem", () => JsonUtility.ToJson(new S { who = Now.id }), js => { string id = string.IsNullOrEmpty(js) ? pending ?? "hana" : JsonUtility.FromJson<S>(js).who; pending = null; Set(id); Girl.Wardrobe(); if (!Settings.Testing) PlayerPrefs.SetString("quem", Now.id); });
    }
    /// The title picture shows whoever played last.
    public static void Title() { if (!Settings.Testing && !Creative.On) { pending = null; Set(PlayerPrefs.GetString("quem", "hana")); } }

    // ---------------------------------------------------------------- names and gender in the texts
    static string name1, upper1; static readonly Dictionary<string, string> fixedT = new Dictionary<string, string>(), own = new Dictionary<string, string>();
    static readonly Regex Nm = new Regex(@"\b(?:([Aa]|[Dd]a|[Nn]a|[Pp]ela|[Pp]ra|À|à|DA|NA|PRA|PELA) )?(?:Hana(a*)|HANA(A*))\b");
    /// Text as it is shown: the player's name instead of "Hana" (whole words), and "neto", "rapaz", "bem-vindo" for a man.
    public static string Fix(string s)
    {
        if (Now == All[0] || raw || string.IsNullOrEmpty(s) || s.Length < 3) return s; string r; if (fixedT.TryGetValue(s, out r)) return r; if (fixedT.Count > 6000) fixedT.Clear(); r = s; if (Now.male) r = Man(r); if (r.IndexOf("Hana", StringComparison.Ordinal) >= 0 || r.IndexOf("HANA", StringComparison.Ordinal) >= 0) r = Nm.Replace(r, Name); return fixedT[s] = r;
    }
    static string Name(Match m)
    {
        if (name1 == null) { name1 = Now.name; upper1 = name1.ToUpper(); } bool up = m.Groups[3].Success; string n = up ? upper1 : name1, more = up ? m.Groups[3].Value : m.Groups[2].Value; if (more.Length > 0) { char l = n[n.Length - 1]; if ("aeiouAEIOU".IndexOf(l) >= 0) n += new string(l, more.Length); }
        string a = m.Groups[1].Value; if (a == "") return n; if (Now.male) switch (a) { case "a": a = "o"; break; case "A": a = "O"; break; case "da": a = "do"; break; case "Da": a = "Do"; break; case "na": a = "no"; break; case "Na": a = "No"; break; case "pela": a = "pelo"; break; case "Pela": a = "Pelo"; break; case "pra": a = "pro"; break; case "Pra": a = "Pro"; break; case "à": a = "ao"; break; case "À": a = "Ao"; break; case "DA": a = "DO"; break; case "NA": a = "NO"; break; case "PRA": a = "PRO"; break; case "PELA": a = "PELO"; break; } return a + " " + n;
    }
    struct Sw { public Regex r; public string to; } static List<Sw> man, me;
    static string Run(List<Sw> l, string s) { foreach (var x in l) s = x.r.Replace(s, x.to); return s; }
    /// "a=>b" keeps a capital first letter. Only what is said TO the player or about them.
    static List<Sw> Table(params string[] t) { var l = new List<Sw>(); foreach (var q in t) { int i = q.IndexOf("=>", StringComparison.Ordinal); string a = q.Substring(0, i), b = q.Substring(i + 2); l.Add(new Sw { r = new Regex(a), to = b }); int k = 0; while (k < a.Length && !char.IsLetter(a[k])) k++; if (a.StartsWith(@"\b") && char.IsLower(a[2]) && char.IsLower(b[0])) l.Add(new Sw { r = new Regex(@"\b" + char.ToUpper(a[2]) + a.Substring(3)), to = char.ToUpper(b[0]) + b.Substring(1) }); } return l; }
    static string Man(string s)
    {
        if (man == null) man = Table(@"\bbem-vinda\b=>bem-vindo", @"\bBEM-VINDA\b=>BEM-VINDO", @"\bbem vinda\b=>bem vindo", @"\bminha filha(?=[,.!?…:]|$)=>meu filho", @"\bminha neta\b(?! ganhar)=>meu neto", @"\ba neta d(?!a Princesa)=>o neto d", @"\bé neta d=>é neto d", @"\bsou neta d=>sou neto d", @"\bneta (?=do Vovô|do seu|do Tanaka|dele|do Japa|do velho)=>neto ", @"\bÔ,? menina\b=>Ô, rapaz", @"(?<=, |: |^|\. |! |\? )menina(?=[,.!?…])=>rapaz", @"(?<=^|[.!?:] |\n)Menina(?=[,.!?…])=>Rapaz", @"\bboa menina\b=>bom rapaz", @"\bmenina esperta\b=>rapaz esperto", @"\bessa menina nasceu\b=>esse menino nasceu", @"\baté a menina precisar\b=>até o menino precisar",
            @"(?<=, |: |^|\. |! |\? )moça(?=[,.!?…])=>moço", @"(?<=^|[.!?:] |\n)Moça(?=[,.!?…])=>Moço", @"\bdia, moça da\b=>dia, moço da", @"\ba moça d(?=[ao] (?:oficina|Tanaka|graxa|guincho|Vovô|Gol))=>o moço d", @"\bA MOÇA D(?=[AO] )=>O MOÇO D", @"\bpra moça d(?=[ao] )=>pro moço d", @"\bcontrate essa moça\b=>contrate esse moço", @"\besta moça com\b=>este moço com", @"(?<=, )querida\b=>querido", @"\bQuerida(?=[, ])=>Querido", @"(?<=[!?.] |^)Querida\b=>Querido", @"\bnovata\b=>novato", @"(?<=, |! |^)campeã\b=>campeão", @"\ba campeã!=>o campeão!", @"\bchefa\b=>chefe", @"(?<=, )guria\b=>guri", @"(?<=, )teimosa\b=>teimoso", @"(?<=^|[:.!?] )Corajosa\b=>Corajoso", @"(?<=, )amiga(?=[,.!?])=>amigo", @"(?<=^|[:.!?] )Amiga,=>Amigo,", @"(?<=, )filha(?=[,.!?])=>filho", @"\bAMIGA\.=>AMIGO.",
            @"\bvocê é (louca|maluca)=>você é louco", @"\bvocê é corajosa=>você é corajoso", @"\bvocê fica linda=>você fica lindo", @"\bvocê tá linda=>você tá lindo", @"\bvocê ficou famosa=>você ficou famoso", @"\bvocê mesma\b=>você mesmo", @"\bcontra você mesma=>contra você mesmo", @"\bestá contratada=>está contratado", @"\bestá sentada\?=>está sentado?", @"\bestá pronta\?=>está pronto?", @"\bdeve estar orgulhosa=>deve estar orgulhoso", @"\bnem uma de nós=>nem um de nós", @"\ba dona da oficina=>o dono da oficina", @"\bA dona da casa é você=>O dono da casa é você", @"\bquando ela tiver graxa=>quando ele tiver graxa", @"\bolha ela! A doutora=>olha ele! O doutor", @"\bMagrinha, mão suja=>Mão suja", @"\bvolte inteira=>volte inteiro", @"\bvocê acordou descansada=>você acordou descansado", @"\bcansada demais=>cansado demais",
            @"\bgranddaughter\b=>grandson", @"\byoung lady\b=>young man", @"\bgood girl\b=>good lad", @"(?<=, )girl(?=[,.!?])=>lad", @"\bthe girl from the=>the guy from the", @"(?<=, )miss(?=[,.!?])=>mister", @"\bmy girl(?=[,.!?])=>my boy");
        return Run(man, s);
    }
    /// What the player says: also the words about oneself.
    public static string Own(string s)
    {
        if (!Now.male || string.IsNullOrEmpty(s)) return s; string r; if (own.TryGetValue(s, out r)) return r;
        if (me == null) me = Table(@"\bobrigada\b=>obrigado", @"\bsozinha\b=>sozinho", @"\bpronta\b=>pronto", @"\beu mesma\b=>eu mesmo", @"\bmim mesma\b=>mim mesmo", @"\batrasada\b=>atrasado", @"\bcansada\b=>cansado", @"\bacordada\b=>acordado", @"\bnervosa\b=>nervoso", @"\bperdida\b=>perdido", @"\borgulhosa\b=>orgulhoso", @"\bocupada\b=>ocupado", @"\bmecânica d(?=[aeo]s? )=>mecânico d", @"\bsou a mecânica\b=>sou o mecânico", @"\bparada\b=>parado", @"\bneta\b=>neto", @"\bcurada\b=>curado", @"\bviva\?=>vivo?", @"\bcontratada\b=>contratado", @"\bcuriosa\b=>curioso", @"\bsegura\?=>seguro?", @"\bpreocupada\b=>preocupado", @"\bmolhada\b=>molhado");
        return own[s] = Run(me, s);
    }

    // ---------------------------------------------------------------- quirks
    static bool busy;
    /// Called by Game.Earn after the money is in.
    public static void Earned(float v, string why)
    {
        if (busy || Creative.On || v <= 0 || why == null) return; float k = Now.id == "tadeu" && why.StartsWith("Guincho:") ? .10f : Now.id == "hana" && why.StartsWith("Serviço:") ? .05f : 0; if (k <= 0) return; float b = Mathf.Max(1, Mathf.Round(v * k)); busy = true; try { Game.I.money += b; Game.I.Log(b, Now.id == "tadeu" ? "Mão boa no reboque" : "Agrado de quem conhece a família"); } finally { busy = false; }
    }
    /// Called by Game.Pay: what comes back when one knows how to haggle. Taxes, debts, bets and the site of the workshop looks are not up for discussion.
    static readonly string[] Fixed = { "multa", "dívida", "parcela", "aposta", "ficha", "aluguel", "imposto", "fatura", "cobrança", "empréstimo", "inscrição", "fachada", "cassino", "roleta", "caça" };
    public static void Paid(float v, string why)
    {
        if (busy || Now.id != "ivone" || Creative.On || v < 5 || why == null) return; var w = why.ToLowerInvariant(); foreach (var f in Fixed) if (w.Contains(f)) return; float b = Mathf.Min(400, Mathf.Round(v * .10f)); if (b < 1) return; Game.I.money += b; Game.I.Log(b, "Pechincha");
    }

    // ---------------------------------------------------------------- voice: the others borrow one
    public static string VoiceKey(string voice, string key)
    {
        if (Voice.Exists(voice, key)) return key; int n = 0; while (n < key.Length && !char.IsDigit(key[n])) n++; if (n == 0 || n == key.Length) return key; string k = key.Substring(0, n), t = "happy";
        switch (k) { case "stall": case "tired": case "hungry": t = "sad"; break; case "drop": case "lift": t = "surprised"; break; case "hurt": t = "angry"; break; case "throw": t = "laugh"; break; case "found": t = "surprised"; break; case "happy": case "laugh": case "think": case "surprised": case "sad": case "angry": case "hi": case "bye": return key; } return t + key.Substring(n);
    }

    // ---------------------------------------------------------------- moods for the little pictures
    static readonly string[][] Words = {
        new[] { "angry", "absurdo", "raiva", "chega!", "vergonha", "brava", "bravo", "furios", "cobrança", "reclam", "inaceit", "multa" }, new[] { "sad", "triste", "infeliz", "saudade", "desculp", "chora", "quebrou", "morreu", "perdi", "não pega", "socorro", "coitad", "estragou", "pifou" }, new[] { "surprised", "?!", "!?", "nossa", "caramba", "uau", "jura", "sério?", "meu deus", "fumaça", "explod" },
        new[] { "love", "♥", "obrigad", "adorei", "amei", "te amo", "abraço", "beijo", "carinho" }, new[] { "sleepy", "sono", "zzz", "bocej", "dormi", "cansad" }, new[] { "think", "hmm", "hm.", "será", "talvez", "acho que", "por quê", "...?" }, new[] { "thumbs", "beleza", "pronto", "perfeito", "combinado", "fechado", "parabéns", "mandou bem", "deixa comigo" } };
    /// Mood of a chibi that fits a text.
    public static string Mood(string t) { if (string.IsNullOrEmpty(t)) return "happy"; var s = t.ToLowerInvariant(); foreach (var w in Words) for (int i = 1; i < w.Length; i++) if (s.Contains(w[i])) return w[0]; return s.EndsWith("?") ? "think" : "happy"; }
    static Dictionary<string, string> ids;
    /// Id of somebody by the name that is shown, or null.
    public static string IdOf(string name) { if (string.IsNullOrEmpty(name)) return null; if (ids == null) { ids = new Dictionary<string, string>(); foreach (var k in Girl.Names) if (Girl.Exists(k.Key)) ids[k.Value] = k.Key; foreach (var c in Cast.All) if (Girl.Exists(c.Key) || Cast.Models.ContainsKey(c.Key)) ids[c.Value.name] = c.Key; } string r; return ids.TryGetValue(name, out r) ? r : null; }
    /// Chibi of a speaker with the mood of the line, null for people without a body.
    public static Texture Face(string name, string line) { var id = IdOf(name); if (id == null) return null; var t = Cast.Chibi(id, Mood(line)); return t; }

    // ---------------------------------------------------------------- the choice in the menu
    static int sel; static float since; static readonly Dictionary<string, Texture> full = new Dictionary<string, Texture>(); static int lastShot;
    static Texture Full(P p) { Texture t; if (full.TryGetValue(p.id, out t) && t) return t; if (Event.current.type != EventType.Repaint || lastShot == Time.frameCount) return null; lastShot = Time.frameCount; return full[p.id] = Girl.Standing(p.model); }
    public static void Ask() { Picking = true; since = Time.unscaledTime; sel = Mathf.Max(0, Array.IndexOf(All, Now)); }
    /// Draws the page. ok = go on to the difficulty, back = to the main menu.
    static bool raw; public static void Pick(Action back) { raw = true; try { Choose(back); } finally { raw = false; } }
    static void Choose(Action back)
    {
        var r = new Rect(110, 70, 1700, 940); UI.Panel(r); UI.T(new Rect(r.x + 44, r.y + 24, 900, 56), "QUEM FICOU COM A OFICINA?", UI.H2, 42, TextAnchor.MiddleLeft); UI.Rect(new Rect(r.x + 40, r.y + 90, r.width - 80, 1.5f), new Color(1, 1, 1, .14f)); if (UI.Button(new Rect(r.xMax - 210, r.y + 28, 170, 46), "Voltar", false, true, "arrow_back")) { Picking = false; pending = null; back(); return; }
        float w = (r.width - 80) / All.Length; for (int i = 0; i < All.Length; i++)
        {
            var p = All[i]; var q = new Rect(r.x + 40 + i * w, r.y + 112, w - 12, 520); float h = UI.Hover(q); bool on = i == sel; UI.Slot(q, on || h > .4f); UI.Img(new Rect(q.x - 40, q.y - 20, q.width + 80, q.height - 20), "soft", new Color(.93f, .88f, .74f, on ? .55f : .30f)); if (on) UI.Rect(new Rect(q.x + 6, q.yMax - 7, q.width - 12, 4), UI.Pink); var t = Full(p); if (t) { float k = q.height - 74, tw = k * t.width / t.height; GUI.BeginGroup(new Rect(q.x + 4, q.y + 6, q.width - 8, q.height - 60)); UI.Img(new Rect((q.width - 8 - tw) / 2, 4, tw, k), t, on ? Color.white : new Color(.82f, .82f, .82f, 1)); GUI.EndGroup(); }
            UI.T(new Rect(q.x, q.yMax - 58, q.width, 34), p.name, UI.H3, 27, TextAnchor.MiddleCenter, on ? UI.Yellow : UI.Cream); UI.T(new Rect(q.x, q.yMax - 30, q.width, 22), p.age, UI.Tiny, 16, TextAnchor.MiddleCenter); if (UI.Hit(q)) { sel = i; Set(p.id); Voice.React("hana", "hi", null, 1, 0); }
        }
        var s = All[sel]; var d = new Rect(r.x + 40, r.y + 652, r.width - 80, 250); UI.Soft(d); var c = Girl.Chibi("hana", "thumbs"); if (c) UI.Img(new Rect(d.x + 18, d.y + 14, 222, 222), c); UI.T(new Rect(d.x + 262, d.y + 24, 900, 50), s.name, UI.H2, 40, TextAnchor.MiddleLeft, UI.Cream); UI.T(new Rect(d.x + 262, d.y + 78, 940, 64), s.line, UI.Label, 24, TextAnchor.UpperLeft, UI.Cream); UI.Icon(new Rect(d.x + 262, d.y + 156, 34, 34), "auto_awesome", UI.Yellow, 28); UI.T(new Rect(d.x + 304, d.y + 156, 900, 60), s.quirk, UI.Bold, 23, TextAnchor.UpperLeft, UI.Yellow);
        if (UI.Button(new Rect(d.xMax - 330, d.y + 84, 300, 76), "Jogar com " + s.name, true, true, "play_arrow", 26)) { pending = s.id; Set(s.id); Picking = false; }
        UI.T(new Rect(d.xMax - 350, d.y + 172, 340, 50), "Só dá para escolher ao começar um jogo.", UI.Tiny, 16, TextAnchor.UpperCenter);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Tests() { foreach (var p in All) { var id = p.id; SelfTest.Do["quem_" + id] = () => { Set(id); Girl.Wardrobe(); }; } SelfTest.Do["quem_menu"] = () => { Ask(); Game.I.Open(new Page()); }; }
    class Page : IPanel { public void OnClose() { } public void Draw() { Pick(() => { }); } }
}
