using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// v10 "ingles10": the game in English. Opens the menus, the notebook, the manual and the PC, goes through every conversation, mission and part,
/// lists what still shows Portuguese or does not fit its box, and checks that Portuguese draws exactly the original strings.
public partial class SelfTest
{
    static readonly Regex PtNames = new Regex(@"\b(Tião|Silêncio|SILÊNCIO|Vírgula|Camélia|CAMÉLIA|FAÍSCA|ONÇA|Cecília|Jô|Íris|Tainá|Rê|Nonna|Rogério|Lígia|Otávio|Marcelão|Rosângela|Kátia|Sônia|Letícia|São|Glória|Vovô|Vovó|Zé|Nenê|açaí|Açaí|pastéis|guaraná|Guaraná|GUARANÁ|Camélias|Brasília|Português|Anarriê|anarriê|alavantú|Alavantú|forró|Forró|TROVÃO|Cléo|Horácio|Conceição|Maré|Inês|Célia|Graça|Cacá|Damião|Américo|Dodjão|Bênção|Evidências|José|Bárbara|Lívia|Jéssica|Jurema|Autódromo|arraiá|Arraiá|ARRAIÁ|pão|Pão|Itaú|Solex|Sambódromo|Liberdade|Sé|Maré Alta|MARÉ ALTA|NENÊ|TIÃO|ZÃO|Dois Irmãos|quentão|Quentão|Faísca|Bento Gonçalves|AutoPeças|Mão Fria|Tesoura Louca|Vê Bem|Ótica|ENTREGA JÁ|Entrega Já|Traça|ANARRIÊ|pinhão|AÇAÍ|MARÉ|União|Furgão|Família|Tanaka|Ipê|IPÊ|São Paulo|São Jorge|Estrela|Móveis|Gosto|BOA ESPERANÇA|cachaça)\b");
    static readonly Regex PtWords = new Regex(@"\b(que|não|você|uma|para|seu|sua|está|pra|dos|das|mais|mas|meu|minha|aqui|ela|ele|isso|esse|essa|hoje|agora|então|com|sem|por|foi|tem|muito|nada|tudo|quando|onde|como|carro|oficina|peça|dinheiro|amanhã|noite|bom|boa|obrigad[ao])\b", RegexOptions.IgnoreCase);
    static readonly Regex PtMarks = new Regex("[ãõçáâêíóôúàÃÕÇÁÂÊÍÓÔÚ]|é |É ");
    static bool StillPt(string s)
    {
        if (string.IsNullOrEmpty(s)) return false; var t = PtNames.Replace(Regex.Replace(s, "<[^>]*>", ""), "x"); if (t.Replace("\n", "").Length * 2 <= t.Length + 1) return false; // letters stacked on a sign
        // one stray word can be a name; an accent or two short Portuguese words are not English
        return PtMarks.IsMatch(t) || PtWords.Matches(t).Cast<Match>().Count(m => m.Value != "com" || !t.Contains(".com")) >= 2;
    }

    class Gui10 : MonoBehaviour { public System.Action run; void OnGUI() { if (run == null || Event.current.type != EventType.Repaint) return; var r = run; run = null; UI.Begin(); r(); } }

    IEnumerator Ingles10()
    {
        var g = Game.I; Story.Set("q_tutorial"); Story.Set("golruns"); g.hour = 10; g.money = 90000; yield return new WaitForSeconds(1);
        var bad = new Dictionary<string, string>(); var tight = new Dictionary<string, string>(); var ptTight = new HashSet<string>(); string screen = ""; int shown = 0; bool same = true;
        Lang.Seen = (pt, en) => { shown++; if (StillPt(en) && !bad.ContainsKey(en)) bad[en] = screen; };
        UI.Probe = (r, pt, en, st, size) =>
        {
            if (!Lang.En && !object.ReferenceEquals(pt, en)) same = false; if (string.IsNullOrEmpty(en) || r.width < 8) return;
            var c = new GUIContent(en); bool over = st.wordWrap ? st.CalcHeight(c, r.width) > Mathf.Max(r.height, st.fontSize * 1.6f) * 1.2f + 6 : st.CalcSize(c).x > r.width + 12;
            var key = screen + "|" + (int)r.x + "," + (int)r.y + "," + (int)r.width; if (!over) return; if (!Lang.En) ptTight.Add(key); else if (!ptTight.Contains(key) && !tight.ContainsKey(key)) tight[key] = en;
        };
        var shots = new List<string>();
        // ---- the screens, first in Portuguese (to know which boxes were already tight) and then in English
        var missions = Quests.Order.Select(q => q.id).ToList(); var papers = Papers_.Ids.ToList(); foreach (var id in papers) if (!Story.Diary.Contains(id)) Story.Diary.Add(id);
        foreach (bool english in new[] { false, true })
        {
            Lang.Set(english); yield return null;
            // notebook: every tab, then every mission, lesson, person and paper
            for (int t = 0; t < 8; t++) { screen = "notebook" + t; g.Open(new Notebook(t, "")); yield return null; yield return null; if (english && (t == 0 || t == 7)) { yield return Shot("en_note" + t); shots.Add("en_note" + t); } g.Close(); }
            var sels = missions.Select(m => (0, m)).Concat(Campaign.Lessons.Select(l => (1, l.id))).Concat(Cast.Order.Select(i => (2, i))).Concat(papers.Select(p => (3, p))).ToList();
            foreach (var s in sels) { screen = "note " + s.Item2; g.Open(new Notebook(s.Item1, s.Item2)); yield return null; g.Close(); }
            // manual
            var book = new BookPanel(); g.Open(book); int pages = BookPanel.PageCount;
            for (int i = 0; i < pages; i++) { BookPanel.TestPage(i); screen = "book " + i; yield return null; if (english && i == 1) { yield return Shot("en_book"); shots.Add("en_book"); } }
            g.Close();
            // computer
            screen = "pc"; var pc = new ComputerPanel(); g.Open(pc); yield return new WaitForSeconds(3); 
            foreach (var id in new[] { "mail", "pecas", "doutora", "loja", "classificados", "estetica", "presentes", "garagem", "banco", "zap", "estrada", "calendario", "mina", "notas", "musica", "calc", "aparencia", "lixo" })
            { screen = "pc " + id; ComputerPanel.Show(id); yield return null; yield return null; if (english && id == "banco") { yield return Shot("en_pc"); shots.Add("en_pc"); } }
            g.Close();
            // menus
            g.paused = true;
            for (int s = 1; s <= 8; s++) { screen = "menu" + s; Menu.TestScreen(s); yield return null; yield return null; }
            for (int t = 0; t < 4; t++) { screen = "options" + t; Menu.TestScreen(4, t); yield return null; yield return null; if (english && t == 2) { yield return Shot("en_options"); shots.Add("en_options"); } }
            Menu.ResetPause(); screen = "pause"; yield return null; yield return null; g.paused = false; yield return null;
            // world, hud and a conversation
            screen = "hud"; yield return new WaitForSeconds(1); if (english) { yield return Shot("en_hud"); shots.Add("en_hud"); }
            screen = "talk"; var convo = Talk.All.Values.FirstOrDefault(c => c.id.StartsWith("tereza") && c.lines.Any(l => l.choices != null)); if (convo != null) { TalkPanel.Start(convo, convo.npc); yield return new WaitForSeconds(.5f); TalkPanel.Cur?.Advance(); yield return new WaitForSeconds(2.5f); if (english) { yield return Shot("en_talk"); shots.Add("en_talk"); } g.Close(); }
            g.player.Teleport(new Vector3(6, .1f, -6), 200); g.player.SetPitch(-4); yield return new WaitForSeconds(1); screen = "street"; if (english) { yield return Shot("en_street"); shots.Add("en_street"); }
        }
        Lang.Set(true); yield return null;
        // ---- world signs
        var signs = FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None); var ptSigns = signs.Where(m => StillPt(m.text)).Select(m => m.text.Replace("\n", " / ")).Distinct().ToList();
        // ---- every conversation line and answer: translated, and inside the speech box
        var lines = new List<string>(); void Walk(List<Line> l) { foreach (var x in l) { if (x.text != null) lines.Add(x.text); if (x.choices != null) foreach (var c in x.choices) { lines.Add(c.text); Walk(c.then); } } }
        foreach (var c in Talk.All.Values) Walk(c.lines);
        screen = "data"; var miss = new List<string>(); int big = 0; var gui = g.gameObject.AddComponent<Gui10>(); bool done = false;
        var data = lines.Concat(Quests.Order.SelectMany(q => new[] { q.title, q.desc })).Concat(Papers_.Ids.Select(Papers_.Get).SelectMany(p => new[] { p.title, p.text })).Concat(PartDB.Parts.Values.Select(p => p.name)).Concat(PartDB.Cars.Select(c => c.blurb)).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
        Lang.Missed = new HashSet<string>(); foreach (var x in data) Lang.T(x); miss = Lang.Missed.Where(StillPt).ToList(); Lang.Missed = null;
        gui.run = () => { var st = new GUIStyle(UI.Label) { fontSize = 29 }; foreach (var x in lines) if (st.CalcHeight(new GUIContent(Lang.T(x)), 1032) > 172) { big++; P("   long line: " + Lang.T(x)); } done = true; };
        float wait = 0; while (!done && wait < 5) { wait += Time.unscaledDeltaTime; yield return null; } Destroy(gui);
        // ---- cost per call, repeated text
        Lang.Seen = null;
        var some = data.Take(200).ToList(); foreach (var x in some) Lang.T(x); var sw = System.Diagnostics.Stopwatch.StartNew(); for (int k = 0; k < 500; k++) foreach (var x in some) Lang.T(x); double nsEn = sw.Elapsed.TotalMilliseconds * 10;
        Lang.Set(false); sw.Restart(); for (int k = 0; k < 500; k++) foreach (var x in some) Lang.T(x); double nsPt = sw.Elapsed.TotalMilliseconds * 10;
        bool back = signs.Count(m => m && StillPt(m.text)) > 20; UI.Probe = null;
        P("   table " + Lang.Count + " entries, texts checked on screen " + shown + ", conversation lines " + lines.Count + ", per repeated text: english " + nsEn.ToString("F0") + " ns, portuguese " + nsPt.ToString("F0") + " ns");
        foreach (var kv in bad.Take(60)) P("   PT on " + kv.Value + ": " + kv.Key.Replace("\n", " / "));
        foreach (var s in ptSigns.Take(30)) P("   PT sign: " + s);
        foreach (var s in miss.Take(30)) P("   PT data: " + s.Replace("\n", " / "));
        foreach (var kv in tight.Take(40)) P("   tight " + kv.Key + ": " + kv.Value.Replace("\n", " / "));
        Check("no Portuguese left on the screens", bad.Count == 0, bad.Count + " texts");
        Check("world signs are English", ptSigns.Count == 0, ptSigns.Count + " of " + signs.Length);
        Check("data is translated", miss.Count == 0, miss.Count + " of " + data.Count());
        Check("texts fit their boxes", tight.Count <= 10, tight.Count + " tighter than in Portuguese");
        Check("conversation lines fit", big == 0, big + " too long");
        Check("Portuguese draws the original strings", same && ReferenceEquals(Lang.T(some[0]), some[0]));
        Check("switching back restores the signs", back);
    }
}
