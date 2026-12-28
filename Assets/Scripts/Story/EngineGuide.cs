using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Says what an engine still needs without solving the puzzle: first what KIND of piece, later its name, at the end the reason and the manual page.
/// Hints ripen while the player is near the engine without progress, slower from chapter to chapter. [T] asks for the next one.
public class EngineGuide : MonoBehaviour
{
    public static EngineGuide I; static string focus; static float stuck; static int extra, lastHave; static float near, asked; const float First = 170; /* before [T] is offered there is time to try things out (Dif.think), again after every hint */ static bool MayAsk { get { return stuck - asked >= Dif.Now.think; } }
    public static void Init() { if (!I) I = new GameObject("EngineGuide").AddComponent<EngineGuide>(); focus = null; Projects.Init(); }
    /// What a family does, for the first hint. Nobody gets the name yet.
    static readonly Dictionary<string, string> kind = new Dictionary<string, string> {
        { "block", "o corpo do motor, onde tudo se prende" }, { "mainbearing", "as meias-luas que forram os berços do bloco, onde o virabrequim gira" }, { "crank", "o eixo torto que transforma sobe-e-desce em giro" }, { "rodbearing", "algo macio entre a biela e o virabrequim (parte de baixo)" }, { "piston", "quem sobe e desce dentro do cilindro" },
        { "oilpump", "quem empurra o óleo para cima" }, { "oilpan", "a bacia onde o óleo descansa" }, { "oilfilter", "quem segura a sujeira do óleo" }, { "headgasket", "algo fininho que veda entre o bloco e o cabeçote" }, { "head", "a tampa dos cilindros, onde moram as válvulas" }, { "camshaft", "o eixo que abre as válvulas" }, { "valvecover", "a tampa de cima, que segura o óleo do comando" },
        { "crankpulley", "a roda na ponta do virabrequim" }, { "campulley", "a roda dentada na ponta do comando" }, { "tensioner", "quem mantém a correia esticada" }, { "timingbelt", "quem liga o giro de baixo ao giro de cima" }, { "timingchain", "quem liga o giro de baixo ao giro de cima" }, { "vbelt", "a correia de fora, que toca os acessórios" },
        { "flywheel", "o disco pesado que guarda o embalo" }, { "clutch", "quem liga e desliga o motor das rodas" }, { "gearbox", "a caixa das marchas" }, { "plug", "quem faz a faísca dentro do cilindro" }, { "wires", "quem leva a alta tensão" }, { "distributor", "quem reparte a faísca" } };
    public enum Bad { None, Missing, Loose, Stripped, Worn, Wrong }
    public static Bad Check(Slot s) { return !s.part ? Bad.Missing : !s.RightTag ? Bad.Wrong : s.part.cond <= .3f ? Bad.Worn : s.stripped ? Bad.Stripped : !s.Tight ? Bad.Loose : Bad.None; }
    static string Low(string s) { return char.ToLower(s[0]) + s.Substring(1); } static string What(Slot s) { string k; return kind.TryGetValue(s.def.fam, out k) ? k : "uma peça da parte \"" + PartDB.Fam[s.def.fam].cat.ToLower() + "\""; }
    static int Known { get { return Story.Lessons.Count(l => l == "bottom" || l == "head" || l == "oil" || l == "timing" || l == "belts" || l == "clutch" || l == "plugs"); } }
    static int Level { get { float slow = 1 + Known * .22f; int l = Dif.Now.id == 3 ? 0 : stuck > First * 2.4f * slow ? 2 : stuck > First * slow ? 1 : 0; return Mathf.Min(2, l + extra); } }

    /// The hint text for one group of slots.
    public static string Text(string head, List<Slot> slots, bool light = false)
    {
        var bad = slots.Where(s => Check(s) != Bad.None).ToList(); int have = slots.Count - bad.Count; string t = head + "  (" + have + "/" + slots.Count + ")"; if (bad.Count == 0) return t; var f = bad.FirstOrDefault(s => s.part || s.asm.BlockedInstall(s) == null) ?? bad[0];
        // something under it is wrong too: that comes first
        foreach (var n in f.def.needs) { var o = f.asm[n]; if (o != null && Check(o) != Bad.None && slots.Contains(o)) { f = o; break; } } var deep = bad.Find(s => s.def.cover.Any(c => s.asm.Has(c))); if (deep != null) f = deep;
        string key = f.asm.GetInstanceID() + f.def.id + Check(f); if (key != focus || have > lastHave) { focus = key; stuck = asked = 0; extra = 0; } lastHave = have; near = Time.time; string n2 = f.asm.Label(f); var b = Check(f); int l = light ? Mathf.Max(0, Level - 1) : Level;
        string h; if (l == 0) h = b == Bad.Missing ? "Falta: " + What(f) + "." : b == Bad.Loose ? "Tem algo só encostado, sem aperto: " + What(f) + "." : b == Bad.Worn ? "Tem uma peça no lugar, mas gasta demais para confiar. Olhe o estado de cada uma." : b == Bad.Wrong ? "Uma das peças parece certa, mas é de outro motor." : "Um parafuso espanou.";
        else h = b == Bad.Missing ? "Falta: " + Low(n2) + "." : b == Bad.Loose ? Cap(n2) + ": ainda sem o aperto certo." : b == Bad.Worn ? Cap(n2) + ": gasta demais (" + Mathf.RoundToInt(f.part.cond * 100) + "%)." : b == Bad.Wrong ? Cap(n2) + ": a medida não é a deste motor." : Cap(n2) + ": o parafuso espanou.";
        if (l >= 2) { var c = f.def.cover.Where(x => f.asm.Has(x)).Select(x => Low(f.asm.Label(f.asm[x]))).ToList(); h += (b == Bad.Missing ? " Compre no computador, se não achar na oficina [X]." : b == Bad.Loose ? " Chave [2], até " + f.def.nm.ToString("F0") + " N·m." : b == Bad.Worn ? " Troque por uma acima de 30%." : b == Bad.Wrong ? " A certa é \"" + f.def.want + "\"." : " Troque a peça.") + (c.Count > 0 ? " Antes, tire: " + (c.Count > 3 ? c[0] + " e mais " + (c.Count - 1) : string.Join(", ", c)) + "." : "") + " Manual [B]: \"" + PartDB.Fam[f.def.fam].title + "\"."; }
        t += "\n" + (bad.Count > 1 ? "Faltam " + bad.Count + ". " : "Última! ") + h; if (!light) { var ok = slots.Where(s => Check(s) == Bad.None).GroupBy(s => PartDB.Fam[s.def.fam].title).Select(g => (g.Count() > 1 ? g.Count() + "× " : "") + Low(g.Key)).ToList(); if (ok.Count > 0 && ok.Count < 6) t += "\nPronto: " + string.Join(", ", ok) + "."; } if (l < 2 && MayAsk) t += "\n[T] mais uma dica"; return t;
    }
    static string Cap(string s) { return char.ToUpper(s[0]) + s.Substring(1); }
    public static List<Slot> Slots(params string[] lessons) { var fams = new HashSet<string>(lessons.SelectMany(l => Campaign.Lesson(l).fams)); var g = Campaign.Gol; Motor m = g && g.motor ? g.motor : Workshop.OnStand; var r = new List<Slot>(); foreach (var a in new Assembly[] { m, g }) if (a) r.AddRange(a.slots.Where(s => fams.Contains(s.def.fam))); return r; }

    // ---------- what was learned at the end of a phase
    static readonly Dictionary<string, string> learned = new Dictionary<string, string> {
        { "bottom", "Aprendido: a parte de baixo. Agora você sabe por que o pistão sobe, desce e não bate: tudo flutua em óleo." }, { "head", "Aprendido: a parte de cima. A junta vai antes do cabeçote, e a medida dela muda de motor para motor." }, { "oil", "" }, { "timing", "Aprendido: o ponto. Uma correia só mantém pistão e válvula sem se encontrarem." }, { "belts", "" }, { "clutch", "Aprendido: do motor até as rodas. O volante guarda o embalo, a embreagem empresta." }, { "plugs", "" } };
    /// End of a phase of the Gol: one short line, and the lesson goes into the notebook.
    public static void Learned(params string[] ls) { foreach (var l in ls) { if (Story.Has("golph_" + l)) continue; Story.Set("golph_" + l); Story.Learn(l); if (learned[l] != "") Game.I.Speak("Hana", learned[l], Cast.Face("hana")); } focus = null; stuck = asked = 0; }
    public static void TestWait() { stuck += Dif.Now.think + 1; }

    void Update()
    {
        var g = Game.I; if (!g || g.title || !g.player || g.paused) return; Projects.Tick(); if (Time.time - near > 1.5f) return; if (!g.player.Driving && Workshop.Stand && (g.player.transform.position - Workshop.Stand.position).sqrMagnitude < 90) stuck += Time.deltaTime; if (!g.Busy && In.GetKeyDown(KeyCode.T) && Level < 2 && MayAsk) { extra++; asked = stuck; Sfx.Play("card"); }
    }
    string line; float lineT; void OnGUI()
    { // the project engine: only next to the stand, only the short form
        var g = Game.I; if (!g || g.title || g.panel != null || g.paused || Hud.Hide || !g.player || g.player.Driving || !Workshop.Stand || (g.player.transform.position - Workshop.Stand.position).sqrMagnitude > 14 || Quests.IsActive("gol")) return; if (Time.time > lineT) { lineT = Time.time + .4f; line = Projects.Hint(); } if (line == null) return; UI.Begin(); var r = new Rect(660, 34, 600, 118); UI.Soft(r); UI.T(new Rect(r.x + 20, r.y + 8, 560, 102), line, UI.Bold, 19, TextAnchor.MiddleCenter, Color.white);
    }
    /// Stops the two mistakes that cost a whole evening: closing the bottom end over a missing or worn bearing, and the head over the wrong gasket.
    public static void Fitted(string fam)
    {
        var m = Workshop.OnStand; if (!m || fam != "crank" && fam != "piston" && fam != "head") return; var id = fam == "crank" ? "mainbearing" : fam == "piston" ? "rodbearing" : "headgasket"; var s = m[id]; if (s == null || Check(s) == Bad.None) return; string k = "warn_" + id; if (Time.time - warned < 20 && lastWarn == k) return; warned = Time.time; lastWarn = k; bool gone = !s.part;
        Game.I.Say(fam == "crank" ? gone ? "Espere: o virabrequim ficou direto no ferro. Não devia ter algo macio embaixo dele?" : "O que ficou embaixo do virabrequim está bem gasto. Melhor trocar antes de fechar." : fam == "piston" ? gone ? "Espere: a biela fechou direto no virabrequim. Não devia ter algo macio entre os dois?" : "O que ficou entre a biela e o virabrequim está gasto. Melhor trocar antes de fechar." : gone ? "Espere: o cabeçote ficou direto no bloco. O que vai vedar isso?" : "Essa vedação embaixo do cabeçote não parece a deste motor. Confira a medida.", UI.Yellow); Sfx.Play("error", .5f);
    }
    static float warned; static string lastWarn;
}

/// A customer's engine on the stand and a box of parts. Finished when everything in the given families is right.
public class Bench : Act
{
    public string engine = "ap", what; public string[] fams, ready = new string[0], missing = new string[0]; public Func<PartDef, float> cond; string K { get { return "mf_" + quest + "_bench"; } } bool Mine { get { return Story.Has(K) && Workshop.OnStand && Workshop.OnStand.spec.id == engine; } }
    public override void Start() { Tick(0); }
    public override void Tick(float dt)
    {
        if (!Story.Has(K)) { if (Workshop.OnStand) return; var m = Motor.Create(PartDB.Engines[engine], Workshop.Stand, Vector3.zero); Workshop.PutOnStand(m); foreach (var s in m.slots) if (s.def.id == "block" || ready.Contains(s.def.fam)) m.Fill(s, PartDB.Right(s.def), .85f, s.def.nm); var l = m.slots.Where(s => !s.part && fams.Contains(s.def.fam) && !missing.Contains(s.def.fam)).Select(s => PartDB.Right(s.def).id).ToList(); if (l.Count > 0) BoxItem.Make(l, Workshop.Stand.position + new Vector3(1.3f, .3f, -.8f)); Story.Set(K); Game.I.Say("O motor está no cavalete, com uma caixa de peças do lado.", UI.Yellow); return; }
        if (Mine && Need.All(s => EngineGuide.Check(s) == EngineGuide.Bad.None)) { Take(quest); Done = true; }
    }
    List<Slot> Need { get { return Workshop.OnStand.slots.Where(s => fams.Contains(s.def.fam)).ToList(); } }
    /// The customer picks the engine up.
    public static void Take(string q) { string k = "mf_" + q + "_bench"; if (!Story.Has(k)) return; Story.Set(k, 0); var m = Workshop.OnStand; if (!m) return; Workshop.OnStand = null; UnityEngine.Object.Destroy(m.gameObject); Sfx.Play("shutter", .6f); }
    public override string Text { get { return !Story.Has(K) ? "O cavalete está ocupado. Termine o motor que está nele, ou desça num carro com a girafa." : !Mine ? "Devolva o motor do cliente ao cavalete, com a girafa." : EngineGuide.Text(what, Need, true); } } public override Vector3? At { get { return Workshop.Stand ? Workshop.Stand.position + Vector3.up * .6f : (Vector3?)null; } }
    public override void Test() { if (!Mine) { if (Workshop.OnStand && !Story.Has(K)) { UnityEngine.Object.Destroy(Workshop.OnStand.gameObject); Workshop.OnStand = null; } return; } foreach (var s in Need) if (EngineGuide.Check(s) != EngineGuide.Bad.None) Workshop.OnStand.Fill(s, PartDB.Right(s.def), .95f, s.def.nm); }
}

/// Cars bought as a shell and built from nothing: at Seu Tião's yard, any time after the Gol runs.
public static class Projects
{
    static float t; public static bool Is(Car c) { return c && c.owned && Story.Has("proj_" + c.def.id) && !Story.Has("projdone_" + c.def.id); } public static Car Cur { get { return Car.All.Find(Is); } }
    public static void Init() { Services.Add("tiao", "Carros para montar", () => Game.I.Open(new ProjectPanel()), () => Story.Has("golruns")); }
    /// Four shells a week.
    public static List<CarDef> Week() { var r = new System.Random(Game.I.day / 7 * 71 + 5); return PartDB.Cars.Where(c => c.id != "gol" && c.kind != Kind.Moto && c.price < 70000 && !Car.All.Any(o => o && o.owned && o.def.Stock == c)).OrderBy(c => r.Next()).Take(4).OrderBy(c => c.price).ToList(); }
    public static float Price(CarDef d, bool bits) { return Mathf.Round(d.price * (bits ? .32f : .45f) / 50) * 50; }
    public static readonly Vector3 Spot = new Vector3(-13, .05f, 5.9f);
    public static Car Buy(CarDef d, bool bits)
    {
        if (!Game.I.Pay(Price(d, bits), "Carcaça: " + d.name)) return null; var at = Spot; for (int i = 0; i < 6 && Car.All.Any(o => o && (o.transform.position - at).magnitude < 4.8f); i++) at += Vector3.left * 5.4f; var c = Car.Create(d, at, 90); c.owned = true; c.fuel = 0;
        if (!bits) { c.Complete(.68f, .14f); if (c.motor) { var m = c.UnmountMotor(); UnityEngine.Object.Destroy(m.gameObject); } } else { var l = c.slots.Where(s => !s.part && s.def.fam != "battery").Select(s => PartDB.Right(s.def).id).ToList(); foreach (var s in c.slots) if (!s.part && s.def.fam == "wheel") c.Fill(s, PartDB.Right(s.def), .6f, s.def.nm); l.RemoveAll(x => x.StartsWith("wheel")); if (l.Count > 0) BoxItem.Make(l, at + new Vector3(0, .3f, -2.4f)); }
        Story.Set("proj_" + d.id); Story.Set("projdone_" + d.id, 0); Story.Set("ran_" + d.id, 0); Story.Set("projblock_" + d.id, bits ? 2 : 1); Game.I.Say(d.name + ": está na frente da oficina. O bloco vai para o cavalete assim que ele estiver livre.", UI.Yellow); return c;
    }
    public static void Tick()
    {
        t -= Time.deltaTime; if (t > 0) return; t = 1; var c = Cur; if (!c) return; string id = c.def.id; float w = Story.V("projblock_" + id); if (w > 0 && !Workshop.OnStand && !c.motor && Workshop.Stand) { var m = Motor.Create(PartDB.Engines[c.def.engine], Workshop.Stand, Vector3.zero); Workshop.PutOnStand(m); m.Fill(m["block"], PartDB.Right(m["block"].def), .8f, m["block"].def.nm); if (w > 1) BoxItem.Make(m.slots.Where((s, i) => !s.part && s.def.fam != "headgasket" && i % 4 != 0).Select(s => PartDB.Right(s.def).id).ToList(), Workshop.Stand.position + new Vector3(1.3f, .3f, -.8f)); Story.Set("projblock_" + id, 0); Game.I.Say("O bloco do " + c.def.name + " está no cavalete. Mãos à obra!", UI.Yellow); }
        if (c.motor && c.motor.running) { Story.Set("projdone_" + id); Story.Add("projects", 1); Game.I.rep = Mathf.Min(100, Game.I.rep + 5); Game.I.Say("Projeto concluído: " + c.def.name + "!  Reputação +5", UI.Green); Sfx.Play("win"); int n = (int)Story.V("projects"); if (n % 2 == 1) Game.I.Speak("Vovô", n == 1 ? "Ouvi daqui, pelo telefone. Esse você montou sem mim. Esse é seu." : "Mais um que levantou da cama. Você já perdeu a conta? Eu não.", Cast.Face("vo")); else Game.I.Speak("Seu Tião", "Eu vendi sucata e você me devolve um carro. Isso é feitiçaria ou é torque?", Cast.Face("tiao")); StoryBus.Fire("project:" + id, n); }
    }
    /// One light line for the display when no mission is pinned to the engine. Null when there is nothing to build.
    public static string Hint() { var c = Cur; if (!c) return null; var m = c.motor ? c.motor : Workshop.OnStand; if (!m || m.spec.id != c.def.engine) return null; return EngineGuide.Text("Projeto " + c.def.name, m.slots, true); }
}
public class ProjectPanel : IPanel
{
    public void OnClose() { } public void Draw()
    {
        var l = Projects.Week(); var r = new Rect(480, 150, 960, 740); UI.CreamPanel(r); UI.T(new Rect(r.x + 50, r.y + 28, 660, 56), "Carros para montar", UI.PaperH, 38); UI.T(new Rect(r.x + 50, r.y + 82, 860, 34), "Carcaças da semana. O bloco vai no cavalete, o resto é com você.", UI.PaperS, 20); if (UI.Close(r)) { Game.I.Close(); return; } bool busy = Projects.Cur;
        for (int i = 0; i < l.Count; i++) { var d = l[i]; var q = new Rect(r.x + 50, r.y + 132 + i * 132, 860, 118); UI.Chip(q, new Color(1, 1, 1, .65f), 20); UI.T(new Rect(q.x + 24, q.y + 14, 400, 36), d.name + "   " + d.year, UI.PaperH, 25); UI.L(new Rect(q.x + 24, q.y + 52, 380, 60), "Motor: " + PartDB.Engines[d.engine].title, UI.PaperS); for (int k = 0; k < 2; k++) { bool bits = k == 1; float p = Projects.Price(d, bits); if (UI.Button(new Rect(q.x + 420 + k * 218, q.y + 26, 206, 66), (bits ? "Em peças  " : "Sem motor  ") + Game.Brl(p), !bits, !busy && Game.I.money >= p)) { if (Projects.Buy(d, bits)) Game.I.Close(); return; } } }
        if (busy) UI.T(new Rect(r.x + 50, r.yMax - 66, 860, 34), "Um de cada vez: termine primeiro o " + Projects.Cur.def.name + ".", UI.PaperS, 20);
    }
}
