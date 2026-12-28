using System;
using System.Collections.Generic;
using UnityEngine;

/// Loans of the "Banco do Brasilzinho". The better one pays, the more it lends. Whoever does not pay in time gets a visit, and the save is over: the contract says so twice.
public static class Loans
{
    [Serializable] public class L { public string id = ""; public float amount, total, left; public int from, due; public bool auto = true, warned1, warned0, warnedN; public float score0; }
    [Serializable] class St { public float score = 30; public int paid, taken; public bool on; public L cur = new L(); public List<string> log = new List<string>(); }
    static St s = new St(); public static L Cur { get { return s.on ? s.cur : null; } } public static float Score { get { return s.score; } } public static int Paid { get { return s.paid; } }
    public static void Persist() { SaveGame.Register("emprestimo", () => JsonUtility.ToJson(s), js => { s = js != null ? JsonUtility.FromJson<St>(js) ?? new St() : new St(); dying = -1; sent = false; }); }

    // ---------- the rules
    static readonly float[] steps = { 200, 300, 500, 800, 1200, 2000, 3000, 5000, 8000, 12000, 20000, 30000 };
    static int D { get { return Dif.Now.id; } } /* 1 easy, 0 normal, 2 hard, 3 raw */
    static float Pick(float easy, float normal, float hard, float raw) { return D == 1 ? easy : D == 0 ? normal : D == 2 ? hard : raw; }
    /// The most the bank lends today.
    public static float Limit { get { float q = s.score, m = q < 40 ? 500 : q < 50 ? 1200 : q < 62 ? 3000 : q < 75 ? 8000 : q < 90 ? 20000 : 30000; m *= Pick(1.6f, 1, .8f, .6f); float b = steps[0]; foreach (var x in steps) if (x <= m + 1) b = x; return b; } }
    /// Interest for the whole time: 24 % for a stranger, 8 % for an old friend of the house.
    public static float Rate { get { return Mathf.Round((Mathf.Lerp(.24f, .08f, Mathf.InverseLerp(30, 95, s.score)) + Pick(-.04f, 0, .04f, .08f)) * 100) / 100; } }
    /// Days to pay: more for bigger sums, for good payers and for an easier game.
    public static int Days(float amount) { float d = 5 + 10 * Mathf.Log10(Mathf.Max(1, amount / 300)) + Mathf.Max(0, s.score - 30) * .06f; return Mathf.Max(3, Mathf.RoundToInt(d * Pick(1.5f, 1, .8f, .65f))); }
    public static float Total(float amount) { return Mathf.Round(amount * (1 + Rate)); }
    public static float[] Offers { get { var l = new List<float>(); foreach (var x in steps) if (x <= Limit) l.Add(x); return l.ToArray(); } }
    public static string Word { get { float q = s.score; return q < 25 ? "Nome sujo" : q < 40 ? "Desconhecida" : q < 55 ? "Conhecida da casa" : q < 72 ? "Boa pagadora" : q < 90 ? "Cliente de confiança" : "Fio do bigode"; } }
    /// Whole days until the end of the last day.
    public static int Left { get { return Cur == null ? 99 : Cur.due - Game.I.day; } }

    public static bool Take(float amount, bool auto)
    {
        if (Creative.On || s.on || amount > Limit + 1) return false; s.cur = new L { id = Guid.NewGuid().ToString("N").Substring(0, 12), amount = amount, total = Total(amount), left = Total(amount), from = Game.I.day, due = Game.I.day + Days(amount), auto = auto, score0 = s.score }; s.on = true; s.taken++; Game.I.Earn(amount, "Empréstimo do banco"); Log("Pegou " + Game.Brl(amount)); StoryBus.Fire("loan_taken", amount); return true;
    }
    public static void Pay(float v) { if (!s.on) return; v = Mathf.Min(v, s.cur.left); if (v <= 0 || !Game.I.Pay(v, "Parcela do empréstimo")) return; Sfx.Play("cash"); s.cur.left -= v; if (s.cur.left < 1) Done(false); }
    /// Paying everything early saves part of the interest.
    public static float Settle { get { if (!s.on) return 0; var c = s.cur; float gone = Mathf.Clamp01((Game.I.day - c.from) / (float)Mathf.Max(1, c.due - c.from)), off = (c.total - c.amount) * .5f * (1 - gone); return Mathf.Max(0, Mathf.Round(c.left - Mathf.Min(off, c.left * .5f))); } }
    public static void PayAll() { if (!s.on) return; float v = Settle; if (!Game.I.Pay(v, "Empréstimo quitado")) return; Sfx.Play("cash"); s.cur.left = 0; Done(false); }
    static void Done(bool forced)
    {
        var c = s.cur; float up = forced ? 1 : 5 + Mathf.Clamp(c.amount / Mathf.Max(200, Limit), 0, 1) * 6; int early = c.due - Game.I.day; if (!forced && Game.I.day - c.from < 1) up *= .4f; /* taking and giving back the same day proves little */ s.score = Mathf.Min(100, s.score + up); s.paid++; s.on = false; Log("Quitou " + Game.Brl(c.total) + (early > 0 ? ", " + early + (early == 1 ? " dia antes" : " dias antes") : ", no último dia")); s.cur = new L(); Game.I.Say(forced ? "O banco descontou o empréstimo da sua conta. Nome limpo, carteira também." : "Empréstimo quitado. A sua confiança no banco subiu.", UI.Green); StoryBus.Fire("loan_paid", c.amount);
    }
    static void Log(string t) { s.log.Insert(0, "Dia " + Game.I.day + "  " + t); if (s.log.Count > 12) s.log.RemoveAt(12); }

    // ---------- the clock
    static float t; static float dying = -1; static bool sent; public static bool Dying { get { return dying >= 0; } }
    public static void Tick()
    {
        var g = Game.I; if (!g || g.title || Creative.On) { return; } if (dying >= 0) { Die(); return; } if (!s.on || (t -= Time.deltaTime) > 0) return; t = .5f; var c = s.cur; int left = c.due - g.day;
        if (left <= 2 && left > 0 && !c.warned1) { c.warned1 = true; Note("Faltam " + (left == 1 ? "1 dia" : left + " dias") + " para o vencimento: " + Game.Brl(c.left) + ". Não deixe para a última hora."); }
        if (left == 0 && !c.warned0) { c.warned0 = true; Note("O empréstimo vence HOJE, à meia-noite: " + Game.Brl(c.left) + ". Depois disso, o nosso setor de cobrança faz uma visita."); }
        if (left == 0 && g.hour >= 20 && !c.warnedN) { c.warnedN = true; Note("O carro da cobrança já saiu. Ainda dá tempo de pagar pelo computador."); Sfx.Play("horn", .4f, .6f); }
        if (left < 0) { if (c.auto && g.money >= c.left) { g.Pay(c.left, "Empréstimo: débito automático"); s.cur.left = 0; Done(true); return; } if (g.player && (g.player.Driving && Mathf.Abs(g.player.car.speed) > 2 || g.panel != null)) return; Start(); }
    }
    static void Note(string m) { Game.I.Say("Banco: " + m, UI.Yellow); Sfx.Play("mail", .7f); }
    /// What the player sees on the screen while a loan is about to end.
    public static string Banner { get { if (!s.on || Creative.On) return null; int l = Left; return l > 2 ? null : l > 0 ? "Empréstimo: " + Game.Brl(s.cur.left) + " em " + (l == 1 ? "1 dia" : l + " dias") : "Empréstimo vence hoje: " + Game.Brl(s.cur.left); } }

    // ---------- the visit
    static void Start() { dying = 0; sent = false; Hud.Hide = true; Game.I.Close(); StoryBus.Fire("loan_death"); Sfx.Play("horn", .5f, .55f); }
    static readonly string[] lines = { "", "Um carro preto para na frente da oficina.\nNinguém desce por um bom tempo.", "Toc, toc, toc.", "\"Boa noite, dona Hana. É sobre o contrato.\"", "Ninguém mais viu a Hana na Vila Kawaii.\n\nO banco ficou com a oficina. O Caramelo ainda espera na porta." };
    static readonly float[] at = { 0, 1.6f, 6.4f, 9.2f, 13.4f, 21 };
    static void Die()
    {
        float o = dying; dying += Time.unscaledDeltaTime; var p = Game.I.player; if (p) { p.throttleIn = 0; } foreach (float k in new[] { 6.4f, 6.75f, 7.1f }) if (o < k && dying >= k) Sfx.Play("clunk", 1, .6f); if (o < 13.3f && dying >= 13.3f) Sfx.Play("clunk", .9f, .35f);
        if (dying > at[5] && !sent) { sent = true; string id = s.cur.id; s = new St(); SaveGame.LoseRun(id); dying = -1; Hud.Hide = false; Boot.Restart(Boot.Go.Menu); }
    }
    public static void Gui()
    {
        if (dying < 0) { var b = Banner; var g = Game.I; if (b == null || Hud.Hide || g.panel != null || g.paused) return; UI.Begin(); var r = new Rect(1920 - 24 - 380, 128, 380, 40); Skin.Box(r, new Color(.36f, .06f, .10f, .86f), 10); UI.T(r, b, UI.Bold, 19, TextAnchor.MiddleCenter, Color.white); return; }
        UI.Begin(); GUI.depth = -20; UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(0, 0, 0, Mathf.Clamp01(dying / 1.4f))); int i = 0; while (i < 4 && dying > at[i + 1]) i++; float a = Mathf.Clamp01((dying - at[i]) * 1.6f) * Mathf.Clamp01((at[i + 1] - dying) * 1.6f); UI.T(new Rect(360, 400, 1200, 300), lines[i], UI.H2, 36, TextAnchor.MiddleCenter, new Color(1, .96f, .9f, a)); if (i == 4) UI.T(new Rect(360, 760, 1200, 40), "Este jogo salvo foi perdido.", UI.Small, 20, TextAnchor.MiddleCenter, new Color(1, .5f, .5f, a));
    }

    // ---------- the page on the computer
    static float want = 500; static bool auto = true, read; static Vector2 sc;
    static readonly Color Ink = Kit.Hex("1b1b1b"), Grey = Kit.Hex("5e5b50"), Red = Kit.Hex("b01818"), Green = Kit.Hex("2f7d32");
    static void T(Rect r, string t, int z = 18, Color? c = null, TextAnchor a = TextAnchor.UpperLeft, bool b = false) { ComputerPanel.T(r, t, z, c, a, b); }
    public static void Page(Rect r)
    {
        ComputerPanel.P(r, "field"); float x = r.x + 20, w = r.width - 40, y = r.y + 14; T(new Rect(x, y, w, 30), "Empréstimo pessoal", 22, Ink, TextAnchor.UpperLeft, true); T(new Rect(x, y + 32, w, 26), "Confiança do banco: " + Word, 18, Grey); UI.Rect(new Rect(x, y + 60, w, 14), Kit.Hex("dcd8c8")); UI.Rect(new Rect(x, y + 60, w * s.score / 100, 14), s.score < 40 ? Kit.Hex("d98a2a") : Kit.Hex("4a9a4a")); y += 88;
        if (Creative.On) { T(new Rect(x, y, w, 60), "No modo criativo o dinheiro não acaba. Volte quando for pobre."); return; }
        if (s.on)
        {
            var c = s.cur; int l = Left; T(new Rect(x, y, w, 40), "Falta pagar " + Game.Brl(c.left), 28, Red, TextAnchor.UpperLeft, true); T(new Rect(x, y + 42, w, 30), l > 0 ? "Vence no fim do dia " + c.due + " (" + (l == 1 ? "falta 1 dia" : "faltam " + l + " dias") + ")" : "VENCE HOJE, À MEIA-NOITE", 19, l > 1 ? Ink : Red, TextAnchor.UpperLeft, l <= 1); y += 84;
            float[] v = { 100, 500, 2000 }; for (int i = 0; i < 3; i++) if (ComputerPanel.Btn(new Rect(x + i * (w / 3), y, w / 3 - 8, 44), "Pagar " + v[i].ToString("N0", new System.Globalization.CultureInfo("pt-BR")), false, c.left >= v[i] && Game.I.money >= v[i], 17)) Pay(v[i]); y += 54; float q = Settle; if (ComputerPanel.Btn(new Rect(x, y, w - 8, 52), "Quitar tudo agora por " + Game.Brl(q), true, Game.I.money >= q, 20)) { PayAll(); return; } y += 62; c.auto = ComputerPanel.Check(new Rect(x, y, w, 30), c.auto, "Descontar da conta sozinho no vencimento"); y += 40; T(new Rect(x, y, w, 60), "Quem quita antes paga menos juros. Quem não paga recebe a visita da cobrança e <b>perde este jogo salvo</b>.", 17, Red); return;
        }
        var of = Offers; if (Array.IndexOf(of, want) < 0) want = of[Mathf.Min(of.Length - 1, 2)]; int per = 4; float bw = w / per; for (int i = 0; i < of.Length; i++) if (ComputerPanel.Btn(new Rect(x + i % per * bw, y + i / per * 48, bw - 8, 42), of[i].ToString("N0", new System.Globalization.CultureInfo("pt-BR")), of[i] == want, true, 18)) { want = of[i]; read = false; } y += (of.Length + per - 1) / per * 48 + 6;
        T(new Rect(x, y, w, 30), "Você recebe " + Game.Brl(want) + " e devolve <b>" + Game.Brl(Total(want)) + "</b>", 19); T(new Rect(x, y + 28, w, 30), "Juros de " + Mathf.RoundToInt(Rate * 100) + "%. Prazo: " + Days(want) + " dias, até o fim do dia " + (Game.I.day + Days(want)) + ".", 18, Grey); y += 66;
        var bx = new Rect(x, y, w - 8, 92); UI.Rect(bx, Kit.Hex("fbe3df")); UI.Rect(new Rect(bx.x, bx.y, 5, bx.height), Red); T(new Rect(bx.x + 18, bx.y + 8, bx.width - 28, 84), "<b>ATENÇÃO.</b> Se não pagar no prazo, a cobrança vem buscar você: a Hana morre e <b>este jogo salvo é apagado</b>. Só pegue o que consegue devolver.", 18, Red); y += 102;
        auto = ComputerPanel.Check(new Rect(x, y, w, 30), auto, "Descontar da conta sozinho no vencimento"); y += 34; read = ComputerPanel.Check(new Rect(x, y, w, 30), read, "Li e entendi que posso perder o jogo"); y += 40; if (ComputerPanel.Btn(new Rect(x, y, w - 8, 50), "Assinar e receber " + Game.Brl(want), true, read, 20)) { read = false; Take(want, auto); }
    }
    /// The same contract at the counter of the branch in the Centro.
    public class Desk : IPanel { public void OnClose() { } public void Draw() { var r = new Rect(610, 150, 700, 780); UI.CreamPanel(r); UI.T(new Rect(r.x + 40, r.y + 22, 520, 50), "Banco, mesa da Renata", UI.PaperH, 32); if (UI.Close(r)) { Game.I.Close(); return; } Page(new Rect(r.x + 40, r.y + 90, r.width - 80, r.height - 130)); } }
    /// For tests and the developer page.
    public static void Set(float score) { s.score = score; } public static void Expire() { if (s.on) { s.cur.due = Game.I.day - 1; t = 0; } } public static void Rush() { if (dying >= 0) dying = Mathf.Max(dying, at[5] - .2f); }
}
