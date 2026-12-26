using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What there is to play at the parties. Every game can be won by the automatic checks (IAuto).
public static class FestGames
{
    /// Something was played well: a little money once per party, and after two different things the keepsake of the festival.
    public static void Won(string ev, string game, int money, string say)
    {
        string k = "fg_" + ev + "_" + game; Sfx.Play("win", .8f); if (!Story.Has(k)) { Story.Set(k); Story.Add("fg_" + ev, 1); if (money > 0) Game.I.Earn(money, "Prêmio: " + Fest.Get(ev).name); } Game.I.Say(say, UI.Green); StoryBus.Fire("fest_game:" + ev + "_" + game, 1); if (Story.V("fg_" + ev) >= 2) Souvenir(ev);
    }
    static readonly Dictionary<string, string> names = new Dictionary<string, string> { { "fusca", "Fusquinha de lata" }, { "carnaval", "Máscara do Unidos do Escapamento" }, { "junina", "Balãozinho de papel (que não voa)" }, { "natal", "Globo de neve da Vila, onde nunca nevou" } };
    public static string SouvenirName(string ev) { string n; return names.TryGetValue(ev, out n) ? n : ev; }
    public static void Souvenir(string ev)
    {
        if (Story.Has("sv_" + ev)) return; Story.Set("sv_" + ev, Game.I.day); Game.I.Say("Lembrança: " + SouvenirName(ev) + ". Já está na prateleira da oficina!", UI.Yellow); if (ev == "junina" && Cosmetics.Get("hana_palha") != null && Cosmetics.Owned.Add("hana_palha")) Game.I.Say("E um chapéu de palha para a Hana, no armário.", UI.Yellow); ShowShelf.Refresh(); StoryBus.Fire("fest_gift:" + ev);
    }
    public static bool Press() { return In.GetKeyDown(KeyCode.E) || In.GetKeyDown(KeyCode.Space) || In.GetMouseButtonDown(0); }
    /// Asks for the money and opens the game.
    public static void Play(float price, string what, Func<IPanel> make) { if (Game.I.Pay(price, what)) Game.I.Open(make()); }
}

/// Arrows (or WASD) in time with the music: quadrilha, marchinha, gift wrapping.
public class Ritmo : IPanel, IAuto
{
    readonly string ev, game, title, win; readonly string[] calls; readonly float beat; readonly int need; readonly int[] keys; readonly float[] at; readonly int[] hit; float t = -2.2f, last = -1, flash; int good, idx; string say = ""; bool done; readonly Action after; static readonly string[] arrow = { "arrow_back", "arrow_downward", "arrow_upward", "arrow_forward" }; static readonly string[] col = { "ff6fa8", "7fd6ff", "ffd84d", "52d681" };
    static readonly KeyCode[][] K = { new[] { KeyCode.LeftArrow, KeyCode.A }, new[] { KeyCode.DownArrow, KeyCode.S }, new[] { KeyCode.UpArrow, KeyCode.W }, new[] { KeyCode.RightArrow, KeyCode.D } };
    public Ritmo(string ev, string game, string title, float bpm, int notes, string win, Action after, params string[] calls)
    {
        this.ev = ev; this.game = game; this.title = title; this.win = win; this.calls = calls; this.after = after; beat = 60 / bpm; keys = new int[notes]; at = new float[notes]; hit = new int[notes]; float b = 0; for (int i = 0; i < notes; i++) { keys[i] = UnityEngine.Random.Range(0, 4); if (i > 0 && keys[i] == keys[i - 1] && UnityEngine.Random.value < .6f) keys[i] = (keys[i] + 1) % 4; at[i] = b * beat; b += i > notes / 2 && UnityEngine.Random.value < .35f ? .5f : 1; } need = Mathf.CeilToInt(notes * .65f);
    }
    public void OnClose() { foreach (var g in Party()) if (g) g.pose = Pose.Dance; }
    static IEnumerable<Girl> Party() { return FestDirector.Cur != null ? FestDirector.Cur.dancers : Enumerable.Empty<Girl>(); }
    public void Auto() { if (done) { Game.I.Close(); return; } good = at.Length; for (int i = 0; i < hit.Length; i++) hit[i] = 1; End(); }
    void End() { if (done) return; done = true; if (good >= need) { FestGames.Won(ev, game, 40, win); if (after != null) after(); } else { Sfx.Play("lose"); say = "Quase! De novo?"; } }
    void Step(float dt)
    {
        t += dt; flash = Mathf.Max(0, flash - dt * 4); if (done) return; for (int k = 0; k < 4; k++) if (In.GetKeyDown(K[k][0]) || In.GetKeyDown(K[k][1])) { int b = -1; float d = .19f; for (int i = 0; i < at.Length; i++) if (hit[i] == 0 && Mathf.Abs(at[i] - t) < d) { d = Mathf.Abs(at[i] - t); b = i; } if (b >= 0 && keys[b] == k) { hit[b] = 1; good++; flash = 1; Sfx.Play("tick", .8f, .9f + k * .12f); say = d < .07f ? "Perfeito!" : "Boa!"; } else { if (b >= 0) hit[b] = -1; Sfx.Play("error", .4f); say = "Opa!"; } }
        while (idx < at.Length && t > at[idx] + .2f) { if (hit[idx] == 0) { hit[idx] = -1; say = "Passou!"; } if (idx % 6 == 5 && calls.Length > 0) { int c = idx / 6 % calls.Length; Game.I.subtitle = null; call = calls[c]; callT = 2.6f; Sfx.Play("talk", .6f); foreach (var g in Party()) if (g) g.pose = c % 3 == 0 ? Pose.Clap : c % 3 == 1 ? Pose.Cheer : Pose.Dance; } idx++; } callT -= dt; if (idx >= at.Length && t > at[at.Length - 1] + .7f) End();
    }
    string call = ""; float callT;
    public void Draw()
    {
        if (Event.current.type == EventType.Repaint) { float n = Time.unscaledTime; if (last > 0) Step(Mathf.Min(.05f, n - last)); last = n; } var r = new Rect(560, 700, 800, 330); UI.Panel(r); UI.T(new Rect(r.x + 34, r.y + 18, 500, 44), title, UI.H2, 30); if (UI.Close(r)) { Game.I.Close(); return; } UI.T(new Rect(r.x + 500, r.y + 22, 220, 36), good + " / " + at.Length, UI.Bold, 24, TextAnchor.MiddleRight, good >= need ? UI.Green : UI.Cream);
        if (callT > 0) UI.Outline(new Rect(360, 560, 1200, 90), call, UI.H1, UI.Yellow, UI.Plum, 54, TextAnchor.MiddleCenter, 4); var l = new Rect(r.x + 40, r.y + 96, 720, 110); UI.Chip(l, new Color(0, 0, 0, .4f), 10); float x0 = l.x + 90; UI.Chip(new Rect(x0 - 44, l.y + 11, 88, 88), new Color(1, .44f, .66f, .25f + .5f * flash), 12); GUI.BeginGroup(l);
        for (int i = 0; i < at.Length; i++) { if (hit[i] != 0) continue; float x = 90 + (at[i] - t) * 260; if (x < -40 || x > 760) continue; var q = new Rect(x - 34, 21, 68, 68); UI.Chip(q, Kit.Hex(col[keys[i]]), 14); UI.Icon(q, arrow[keys[i]], Kit.Hex("2a1530"), 50); } GUI.EndGroup();
        UI.T(new Rect(r.x + 40, r.y + 218, 720, 40), t < 0 ? "Aperte as setas (ou W A S D) quando chegarem no quadro." : say, UI.Label, 23, TextAnchor.MiddleCenter); if (done) { if (good < need && UI.Button(new Rect(r.x + 230, r.y + 262, 160, 50), "De novo", true)) { Game.I.panel = new Ritmo(ev, game, title, 60 / beat, at.Length, win, after, calls); return; } if (UI.Button(new Rect(r.x + 410, r.y + 262, 160, 50), good >= need ? "Que beleza!" : "Chega", false)) Game.I.Close(); } else UI.T(new Rect(r.x + 40, r.y + 266, 720, 30), "Acerte pelo menos " + need, UI.Small, 18, TextAnchor.MiddleCenter);
    }
}

/// Fishing for paper fish in a box of sawdust: the ring swings over them, drop it at the right moment.
public class Pescaria : IPanel, IAuto
{
    readonly float[] fx = { .12f, .3f, .5f, .7f, .88f }; readonly int[] prize = { 1, 2, 3, 2, 1 }; readonly bool[] got = new bool[5]; float t, last = -1, drop = -1, dropX; int tries = 4, points; string say = "Aperte [E] quando a argola estiver em cima de um peixe."; bool done;
    public void OnClose() { } public void Auto() { if (done) { Game.I.Close(); return; } points = 6; End(); }
    float X { get { return .5f + .47f * Mathf.Sin(t * 1.9f) * Mathf.Cos(t * .37f); } }
    void End() { if (done) return; done = true; if (points >= 4) { FestGames.Won("junina", "pesca", 35, "Pescaria: " + points + " pontos! A moça da barraca bateu palma com a vara na mão."); say = points + " pontos! Prêmio garantido."; } else { say = points + " pontos. Os peixes riram. Eram de papel, mas riram."; Sfx.Play("lose"); } }
    void Step(float dt) { if (done) return; if (drop < 0) { t += dt; if (FestGames.Press() && Event.current != null && t > .4f) { drop = 0; dropX = X; Sfx.Play("throw", .5f); } } else { drop += dt * 2.2f; if (drop >= 1) { int b = -1; for (int i = 0; i < 5; i++) if (!got[i] && Mathf.Abs(fx[i] + Wob(i) - dropX) < .045f) b = i; if (b >= 0) { got[b] = true; points += prize[b]; Sfx.Play("coin"); say = "Pegou! +" + prize[b]; } else { say = "Só serragem."; Sfx.Play("dropsoft", .6f); } drop = -1; tries--; if (tries <= 0 || got.All(g => g)) End(); } } }
    float Wob(int i) { return Mathf.Sin(t * (.8f + i * .23f) + i) * .025f; }
    public void Draw()
    {
        if (Event.current.type == EventType.Repaint) { float n = Time.unscaledTime; if (last > 0) Step(Mathf.Min(.05f, n - last)); last = n; } var r = new Rect(510, 250, 900, 580); UI.Panel(r); UI.T(new Rect(r.x + 36, r.y + 22, 500, 50), "Pescaria", UI.H2, 34); if (UI.Close(r)) { Game.I.Close(); return; } UI.T(new Rect(r.x + 420, r.y + 28, 390, 40), "Jogadas: " + tries + "    Pontos: " + points, UI.Bold, 23, TextAnchor.MiddleRight);
        var b = new Rect(r.x + 50, r.y + 330, 800, 130); UI.Chip(b, Kit.Hex("8a5a34"), 10); UI.Chip(new Rect(b.x + 10, b.y + 10, b.width - 20, b.height - 20), Kit.Hex("e8c07a"), 8); for (int i = 0; i < 5; i++) if (!got[i]) { float x = b.x + (fx[i] + Wob(i)) * b.width; UI.Icon(new Rect(x - 44, b.y + 24, 88, 88), "set_meal", Kit.Hex(prize[i] == 3 ? "e8447c" : prize[i] == 2 ? "2f7fd0" : "2f9a5a"), 72); UI.T(new Rect(x - 20, b.y + 4, 40, 28), prize[i].ToString(), UI.Bold, 20, TextAnchor.MiddleCenter, Kit.Hex("4a2a1a")); }
        float rx = b.x + (drop < 0 ? X : dropX) * b.width, ry = Mathf.Lerp(b.y - 110, b.y + 52, drop < 0 ? 0 : Mathf.Sin(drop * Mathf.PI * .5f)); if (!done) { UI.Rect(new Rect(rx - 1, r.y + 110, 2, ry - r.y - 110), Kit.Hex("f4f0e4")); UI.Chip(new Rect(rx - 20, ry - 6, 40, 14), Kit.Hex("ffd84d"), 7); UI.Rect(new Rect(b.x, r.y + 106, b.width, 6), Kit.Hex("a8703c")); }
        UI.T(new Rect(r.x + 50, r.y + 480, 800, 40), say, UI.Label, 23, TextAnchor.MiddleCenter); if (done && UI.Button(new Rect(r.center.x - 90, r.y + 520, 180, 46), "Valeu!", true)) Game.I.Close();
    }
}

/// Pushing a Fusca against the club: A and D in turns, as fast as you can.
public class Empurra : IPanel, IAuto
{
    float pos = .5f, t = -1.8f, last = -1, foe = .115f; int next; bool done, won; public Transform car; public Vector3 a, b; public Empurra() { foe = Mathf.Min(.2f, .115f + .012f * Story.V("empurra")); }
    public void OnClose() { if (car) car.position = (a + b) / 2; } public void Auto() { if (done) { Game.I.Close(); return; } pos = 1; End(); }
    void End() { if (done) return; done = true; won = pos >= 1; if (won) { Story.Add("empurra", 1); FestGames.Won("fusca", "empurra", 45, "O Fusca andou, o clube caiu sentado. Vitória!"); } else Sfx.Play("lose"); }
    void Step(float dt)
    {
        t += dt; if (done || t < 0) return; bool l = In.GetKeyDown(KeyCode.A) || In.GetKeyDown(KeyCode.LeftArrow), r = In.GetKeyDown(KeyCode.D) || In.GetKeyDown(KeyCode.RightArrow); if (l && next == 0 || r && next == 1) { pos += .034f; next = 1 - next; Sfx.Play("step", .4f); } else if (l || r) pos -= .012f; pos -= foe * dt * (1 + .35f * Mathf.Sin(t * 1.7f)); if (car) car.position = Vector3.Lerp(a, b, Mathf.Clamp01(pos)); if (pos <= 0 || pos >= 1 || t > 22) End();
    }
    public void Draw()
    {
        if (Event.current.type == EventType.Repaint) { float n = Time.unscaledTime; if (last > 0) Step(Mathf.Min(.05f, n - last)); last = n; } var r = new Rect(560, 730, 800, 290); UI.Panel(r); UI.T(new Rect(r.x + 34, r.y + 18, 600, 44), "Empurra-empurra de Fusca", UI.H2, 30); if (UI.Close(r)) { Game.I.Close(); return; }
        var l = new Rect(r.x + 60, r.y + 96, 680, 44); UI.Chip(l, new Color(0, 0, 0, .45f), 12); UI.Rect(new Rect(l.x + 4, l.y + 4, (l.width - 8) * Mathf.Clamp01(pos), 36), UI.Pink); UI.Icon(new Rect(l.x + l.width * Mathf.Clamp01(pos) - 34, l.y - 14, 68, 68), "directions_car", UI.Cream, 60); UI.T(new Rect(l.x, l.y + 46, 200, 30), "Clube", UI.Small, 19); UI.T(new Rect(l.xMax - 200, l.y + 46, 200, 30), "Vila", UI.Small, 19, TextAnchor.MiddleRight);
        if (!done) { UI.T(new Rect(r.x + 40, r.y + 190, 720, 36), t < 0 ? "Preparar..." : "Alterne depressa:", UI.Label, 24, TextAnchor.MiddleCenter); UI.Key(r.center.x - 60, r.y + 232, "A", next == 0 ? 40 : 32); UI.Key(r.center.x + 24, r.y + 232, "D", next == 1 ? 40 : 32); } else { UI.T(new Rect(r.x + 40, r.y + 186, 720, 40), won ? "A Vila inteira gritou o seu nome. Ou \"cuidado\"." : "O clube tem quarenta anos de prática. Você tem duas pernas.", UI.Label, 22, TextAnchor.MiddleCenter); if (UI.Button(new Rect(r.center.x - 90, r.y + 232, 180, 46), won ? "Valeu!" : "Sair", true)) Game.I.Close(); }
    }
}

/// Three questions about cars, from people who will correct you anyway.
public class Quiz : IPanel, IAuto
{
    class Q { public string q, a, b, c, why; } static readonly Q[] all = {
        new Q { q = "Onde fica o motor do Fusca?", a = "Atrás", b = "Na frente", c = "Embaixo do banco", why = "Atrás do eixo traseiro. Na frente vai a mala." }, new Q { q = "O que esfria o motor do Fusca?", a = "O ar", b = "O radiador de água", c = "A esperança", why = "Ar, empurrado por uma ventoinha. Correia arrebentada, motor cozido." }, new Q { q = "A correia do Fusca quebrou na estrada. E agora?", a = "Paro na hora", b = "Sigo devagar até em casa", c = "Aumento o rádio", why = "A mesma correia gira a ventoinha e o dínamo: sem ela o motor ferve sem avisar." },
        new Q { q = "Quantos cilindros tem o motor do Fusca?", a = "Quatro, deitados", b = "Quatro, em linha", c = "Três e meio", why = "Boxer: dois de cada lado, deitados, socando um contra o outro." }, new Q { q = "Que óleo o Fusca prefere?", a = "O mais grosso, 20W-50", b = "0W-20 sintético", c = "De soja", why = "Motor antigo, folga grande, óleo grosso." }, new Q { q = "O Fusca puxa ou empurra?", a = "Empurra: tração traseira", b = "Puxa: tração dianteira", c = "Depende do dia", why = "Motor atrás, roda atrás. Por isso sobe morro de barro." },
        new Q { q = "O carburador do Fusca está gelado e o motor falha. O que falta?", a = "Aquecer o ar da admissão", b = "Trocar o pneu", c = "Um cobertor", why = "Ar úmido congela no carburador. O tubo aquecido existe para isso." }, new Q { q = "Por que o Fusca tem janelinha quebra-vento?", a = "Para ventilar sem chuva no rosto", b = "Para passar o café", c = "Para o vento quebrar", why = "É o ar-condicionado de 1975." } };
    readonly List<Q> qs = new List<Q>(); readonly int[] order = new int[3]; int i, right, pick = -1; bool done;
    public Quiz() { var l = all.OrderBy(x => UnityEngine.Random.value).Take(3); qs.AddRange(l); Mix(); } void Mix() { var o = new[] { 0, 1, 2 }.OrderBy(x => UnityEngine.Random.value).ToArray(); o.CopyTo(order, 0); }
    public void OnClose() { } public void Auto() { if (done) { Game.I.Close(); return; } right = 3; End(); }
    void End() { if (done) return; done = true; if (right >= 2) FestGames.Won("fusca", "quiz", 30, "Quiz do Fusca: " + right + " de 3. O Seu Valdemar tirou o chapéu."); else Sfx.Play("lose"); }
    public void Draw()
    {
        var r = new Rect(510, 280, 900, 500); UI.Panel(r); UI.T(new Rect(r.x + 36, r.y + 22, 600, 50), "Quiz do Clube do Fusca", UI.H2, 32); if (UI.Close(r)) { Game.I.Close(); return; } if (done) { GUI.Label(new Rect(r.x + 50, r.y + 170, 800, 120), "Você acertou " + right + " de 3.\n" + (right == 3 ? "\"Essa menina nasceu no banco de trás de um 67!\"" : right == 2 ? "\"Muito bem. A terceira era pegadinha.\"" : "\"Senta aqui, minha filha. Do começo.\""), UI.Label); if (UI.Button(new Rect(r.center.x - 90, r.y + 400, 180, 52), "Valeu!", true)) Game.I.Close(); return; }
        var q = qs[i]; GUI.Label(new Rect(r.x + 50, r.y + 90, 800, 80), (i + 1) + ". " + q.q, UI.Label); var a = new[] { q.a, q.b, q.c }; for (int k = 0; k < 3; k++) { int o = order[k]; string t = a[o]; if (pick >= 0) t = (o == 0 ? "✓ " : pick == k ? "✗ " : "") + t; if (UI.Button(new Rect(r.x + 50, r.y + 180 + k * 66, 800, 56), t, pick < 0 || o == 0, pick < 0 || o == 0) && pick < 0) { pick = k; if (o == 0) { right++; Sfx.Play("coin"); } else Sfx.Play("error"); } }
        if (pick >= 0) { GUI.Label(new Rect(r.x + 50, r.y + 392, 620, 80), q.why, UI.Small); if (UI.Button(new Rect(r.x + 690, r.y + 410, 160, 52), "Próxima", true)) { pick = -1; i++; Mix(); if (i >= 3) End(); } }
    }
}

/// Correio elegante: a verse for a neighbour, delivered by Zulmira. The answer comes the next morning.
public class Correio : IPanel, IAuto
{
    string who; int verse; readonly List<string> ids; Vector2 sc; public Correio() { ids = Cast.Order.Where(i => i != "hana" && i != "vo" && Story.Has("met_" + i)).OrderByDescending(i => Story.V("hp_" + i)).ToList(); if (ids.Count == 0) ids.Add("tereza"); who = ids[0]; }
    public void OnClose() { } public static bool Can { get { return Story.V("carta") != Game.I.day; } }
    public void Auto() { Send(); } void Send() { if (!Can || !Game.I.Pay(5, "Correio elegante")) return; Story.Set("carta", Game.I.day); Story.Set("carta_a", Cast.Order.IndexOf(who) + 1); Story.Love(who, 3); Sfx.Play("mail"); Game.I.Close(); FestGames.Won("junina", "correio", 0, "Bilhete entregue para " + Cast.Name(who) + ". A Zulmira leu antes, claro."); }
    /// Next morning: what came back.
    public static void Answer() { int k = (int)Story.V("carta_a"); if (k <= 0 || Story.V("carta") >= Game.I.day || Game.I.Busy || Game.I.hour < 7) return; Story.Set("carta_a", 0); var id = Cast.Order[Mathf.Min(k - 1, Cast.Order.Count - 1)]; Sfx.Play("mail"); Game.I.Speak(Cast.Name(id), FestTalk.Replies[(int)(Game.I.day + k) % FestTalk.Replies.Length], Girl.Portrait(Npc.ModelOf(id))); }
    public void Draw()
    {
        var r = new Rect(410, 170, 1100, 740); UI.CreamPanel(r); UI.T(new Rect(r.x + 60, r.y + 40, 700, 56), "Correio elegante", UI.PaperH, 40); if (UI.Close(r)) { Game.I.Close(); return; } UI.T(new Rect(r.x + 60, r.y + 106, 400, 30), "Para quem?", UI.PaperH, 24); var v = new Rect(r.x + 56, r.y + 146, 400, 500); sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, 376, ids.Count * 62)); for (int i = 0; i < ids.Count; i++) { var q = new Rect(0, i * 62, 370, 56); UI.Chip(q, ids[i] == who ? new Color(1, .5f, .71f, .5f) : new Color(1, 1, 1, .5f)); var f = Girl.Portrait(Npc.ModelOf(ids[i])); if (f) UI.Img(new Rect(q.x + 4, q.y + 3, 50, 50), f, null, ScaleMode.ScaleAndCrop); UI.T(new Rect(q.x + 66, q.y, 300, 56), Cast.Name(ids[i]), UI.PaperS, 21, TextAnchor.MiddleLeft); if (UI.Hit(q)) who = ids[i]; } GUI.EndScrollView();
        UI.T(new Rect(r.x + 500, r.y + 106, 400, 30), "O que dizer?", UI.PaperH, 24); for (int i = 0; i < FestTalk.Verses.Length; i++) { var q = new Rect(r.x + 496, r.y + 146 + i * 92, 540, 82); UI.Chip(q, verse == i ? new Color(1, .5f, .71f, .5f) : new Color(1, 1, 1, .5f)); GUI.Label(new Rect(q.x + 18, q.y + 12, q.width - 30, 70), FestTalk.Verses[i], UI.Hand); if (UI.Hit(q)) verse = i; } if (!Can) UI.T(new Rect(r.x + 500, r.y + 540, 540, 40), "Um bilhete por dia. A Zulmira também cansa.", UI.PaperS, 20); if (UI.Button(new Rect(r.x + 496, r.y + 590, 340, 60), "Mandar  " + Game.Brl(5), true, Can, "mail")) Send();
    }
}
