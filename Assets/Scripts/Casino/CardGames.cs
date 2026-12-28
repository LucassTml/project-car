using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Bacará (punto banco), eight decks, the usual third-card rules. Player 1:1 (edge 1.24 %), bank 0.95:1 (1.06 %), tie 9:1 (4.8 %).
[DefaultExecutionOrder(200)]
public class Baccarat : TableGame
{
    readonly Shoe shoe = new Shoe(8, 30); readonly List<int> p = new List<int>(), b = new List<int>(); int show; string res;
    public static void Build(Transform stat, Transform dyn, Vector3 at, float yaw)
    {
        Transform s, d; var m = Make<Baccarat>(stat, dyn, at, yaw, "bacara", "Bacará", "Aposte em quem vai chegar mais perto de 9: Jogador, Banca ou Empate.\nÁs vale 1, figuras e 10 valem 0. Só conta o último algarismo da soma (7 + 8 = 15, vale 5).\nJogador paga 1 pra 1. Banca paga 0,95 pra 1. Empate paga 9 pra 1 (e devolve as outras apostas).\nA terceira carta sai sozinha, pela regra da mesa.", out s, out d);
        HalfTable(s, Kit.Hex("1f5a4a"), ""); m.Field(s, "JOGADOR", "1 : 1", new Vector3(.42f, T, .26f), .17f, .085f); m.Field(s, "EMPATE", "9 : 1", new Vector3(0, T, .26f), .17f, .085f); m.Field(s, "BANCA", "0,95 : 1", new Vector3(-.42f, T, .26f), .17f, .085f); Print(s, new Vector3(.36f, T + .001f, .115f), "JOGADOR", .032f, Art.GoldC); Print(s, new Vector3(-.36f, T + .001f, .115f), "BANCA", .032f, Art.GoldC);
        Kit.Model("Models/fun/shoe", s, new Vector3(-.98f, T, -.24f), 28); m.Piles(); m.Staff("ped11", "Nanda", new Vector3(0, 0, -.95f)); m.Prompt(new Vector3(0, .5f, .02f), new Vector3(2.6f, 1, 1.05f)); m.lookL = new Vector3(0, .95f, -.02f);
    }
    static int Val(List<int> c) { int v = 0; foreach (int k in c) { int r = k % 13 + 1; v += r > 9 ? 0 : r; } return v % 10; } static int V1(int c) { int r = c % 13 + 1; return r > 9 ? 0 : r; }
    static bool BankDraws(int bank, int third) { return bank <= 2 || bank == 3 && third != 8 || bank == 4 && third >= 2 && third <= 7 || bank == 5 && third >= 4 && third <= 7 || bank == 6 && (third == 6 || third == 7); }
    void Deal() { p.Clear(); b.Clear(); p.Add(shoe.Draw()); b.Add(shoe.Draw()); p.Add(shoe.Draw()); b.Add(shoe.Draw()); int vp = Val(p), vb = Val(b); if (vp >= 8 || vb >= 8) return; if (vp <= 5) { p.Add(shoe.Draw()); if (BankDraws(vb, V1(p[2]))) b.Add(shoe.Draw()); } else if (vb <= 5) b.Add(shoe.Draw()); }
    float Mult(int s) { int a = Val(p), c = Val(b); if (a == c) return s == 1 ? 10 : 1; return s == 0 && a > c ? 2 : s == 2 && c > a ? 1.95f : 0; }
    protected override IEnumerator Round()
    {
        if (shoe.Check() && !Bot) { Sfx.Play("shuffle"); if (dealer != null) dealer.Say("Oito baralhos novinhos!", "Fun"); yield return W(.8f); } Deal(); show = 0; res = null; int n = Mathf.Max(p.Count, b.Count);
        for (int i = 0; i < n; i++) { if (i == 2) yield return W(.6f); if (i < p.Count) { Lay(p[i], At(.36f, i)); yield return W(.42f); show += 1; } if (i < b.Count) { Lay(b[i], At(-.36f, i)); yield return W(.42f); show += 16; } }
        int vp = Val(p), vb = Val(b); res = vp == vb ? "Empate!" : vp > vb ? "Jogador vence" : "Banca vence"; yield return W(.6f); if (dealer != null && !Bot) dealer.Any("Joy", vp == vb ? "Empate em " + vp + "! Que raridade!" : (vp > vb ? "Jogador" : "Banca") + " com " + Mathf.Max(vp, vb) + "."); yield return PaySpots(s => Mult(spots.IndexOf(s)), res); Sweep_(); show = 0; res = null; yield return W(.3f);
    }
    static Vector3 At(float x, int i) { return i < 2 ? new Vector3(x + .062f - i * .124f, T + .0025f, -.02f) : new Vector3(x + (x > 0 ? .17f : -.17f), T + .0045f, -.02f); }
    protected override void Wipe() { show = 0; res = null; }
    protected override void Extra() { if (show == 0) return; int np = show & 15, nb = show >> 4; Tag(tr.TransformPoint(new Vector3(.36f, T, -.15f)), "Jogador  " + Val(p.GetRange(0, Mathf.Min(np, p.Count))), 24, res == "Jogador vence" ? UI.Yellow : UI.Cream); Tag(tr.TransformPoint(new Vector3(-.36f, T, -.15f)), "Banca  " + Val(b.GetRange(0, Mathf.Min(nb, b.Count))), 24, res == "Banca vence" ? UI.Yellow : UI.Cream); }
    public override double Rtp() { double t = 0; const int N = 150000; for (int i = 0; i < N; i++) { shoe.Check(); Deal(); t += Mult(0) + Mult(1) + Mult(2); } return t / N / 3; }
}

/// Casino hold'em against the dealer: ante, then call (2x) or fold after the flop. Dealer needs a pair of fours. Ante bonus: flush 2, full house 3, four 10, straight flush 20, royal 100.
[DefaultExecutionOrder(200)]
public class Holdem : TableGame
{
    readonly Shoe shoe = new Shoe(1, 51); readonly List<int> me = new List<int>(), him = new List<int>(), mid = new List<int>(); int act, shown; bool ask, open; string mine, his; Spot call;
    public static void Build(Transform stat, Transform dyn, Vector3 at, float yaw)
    {
        Transform s, d; var m = Make<Holdem>(stat, dyn, at, yaw, "holdem", "Pôquer da Madrugada", "Texas hold'em contra a banca. Aposte o ante e receba 2 cartas; 3 cartas abrem na mesa.\n[1] Pagar: põe mais 2x o ante e vê as outras 2 cartas.   [2] Correr: perde o ante.\nVence a melhor mão de 5 entre as suas 2 e as 5 da mesa.\nA banca só joga com par de 4 ou mais; se não tiver, o ante paga e o resto volta.\nAnte paga 1:1, flush 2, full house 3, quadra 10, straight flush 20, royal 100.", out s, out d);
        HalfTable(s, Kit.Hex("5a1f35"), ""); m.Field(s, "ANTE", "1:1 a 100:1", new Vector3(.36f, T, .3f), .14f, .085f); m.call = new Spot { name = "PAGAR", at = new Vector3(-.36f, T, .3f), hx = .14f, hz = .085f, chips = new ChipStack(m.tr, new Vector3(-.36f, T + .002f, .3f)) }; foreach (int q in new[] { -1, 1 }) { Kit.Box(s, m.call.at + new Vector3(q * .14f, .001f, 0), new Vector3(.006f, .012f, .176f), Art.Gold, false); Kit.Box(s, m.call.at + new Vector3(0, .001f, q * .085f), new Vector3(.274f, .012f, .006f), Art.Gold, false); } Print(s, m.call.at + new Vector3(0, .0015f, -.045f), "PAGAR 2x", .032f, UI.Cream);
        for (int i = 0; i < 5; i++) foreach (int q in new[] { -1, 1 }) Kit.Box(s, At(i) + new Vector3(q * .061f, -.0025f, 0), new Vector3(.003f, .010f, .165f), Art.Gold, false); Kit.Model("Models/fun/shoe", s, new Vector3(-.98f, T, -.24f), 28); m.Piles(); m.Staff("ped09", "Bel", new Vector3(0, 0, -.95f)); m.Prompt(new Vector3(0, .5f, .02f), new Vector3(2.6f, 1, 1.05f)); m.lookL = new Vector3(0, .95f, -.02f);
        foreach (int q in new[] { -1, 1 }) { var g = Girl.Spawn(q < 0 ? "ped05" : "ped12", d, new Vector3(q * 1.32f, .25f, .27f), q * -118, Pose.Sit); if (g) g.lookAtPlayer = false; }
    }
    static Vector3 At(int i) { return new Vector3(.26f - i * .13f, T + .003f, -.05f); }
    static float Ante(int score) { switch (score >> 20) { case 9: return 101; case 8: return 21; case 7: return 11; case 6: return 4; case 5: return 3; default: return 2; } }
    static bool Plays(int s) { return s >> 20 > 1 || Poker.PairRank(s) >= 4; }
    void Start_() { shoe.Check(); me.Clear(); him.Clear(); mid.Clear(); for (int i = 0; i < 2; i++) { me.Add(shoe.Draw()); him.Add(shoe.Draw()); } for (int i = 0; i < 5; i++) mid.Add(shoe.Draw()); }
    static int All7(List<int> h, List<int> m, int n) { var l = new List<int>(h); l.AddRange(m.GetRange(0, n)); return Poker.Best(l); }
    static bool GoodCall(List<int> h, List<int> m) { int s = All7(h, m, 3) >> 20; if (s > 1 || h[0] % 13 == h[1] % 13) return true; for (int i = 0; i < 3; i++) if (m[i] % 13 == h[0] % 13 || m[i] % 13 == h[1] % 13) return true; /* a pair on the table belongs to both */ int a = h[0] % 13, b = h[1] % 13; a = a == 0 ? 14 : a + 1; b = b == 0 ? 14 : b + 1; if (Mathf.Max(a, b) >= (s == 1 ? 13 : 10)) return true; var c = new int[4]; foreach (int k in h) c[k / 13]++; for (int i = 0; i < 3; i++) c[m[i] / 13]++; return Mathf.Max(c[0], c[1]) == 4 || Mathf.Max(c[2], c[3]) == 4; }
    /// Everything the player gets back for ante 1 and call 2.
    static float Back(int a, int b) { if (!Plays(b)) return Ante(a) + 2; return a > b ? Ante(a) + 4 : a == b ? 3 : 0; }
    protected override string GoText { get { return "[Espaço] Dar as cartas"; } } protected override int Max { get { return 500; } }
    protected override IEnumerator Round()
    {
        if (!Bot) { Sfx.Play("shuffle", .6f); yield return W(.5f); } Start_(); int ante = Total; shown = 0; open = ask = false; act = 0; mine = his = null; var hid = new List<Transform>();
        for (int i = 0; i < 2; i++) { Lay(me[i], new Vector3(.065f - i * .13f, T + .003f, .27f)); yield return W(.3f); hid.Add(Lay(him[i], new Vector3(.065f - i * .13f, T + .003f, -.245f), false)); yield return W(.3f); } for (int i = 0; i < 3; i++) { Lay(mid[i], At(i)); yield return W(.24f); } shown = 3; mine = Poker.Names[All7(me, mid, 3) >> 20];
        ask = true; if (!Bot && dealer != null) dealer.Any(false, "Fun", "E aí, paga pra ver?", "Tá com cara de quem tem par...", "Pensa com calma. Ou não."); while (act == 0) { if (Bot) act = GoodCall(me, mid) ? 1 : 2; else if (!Seated) act = 2; else yield return null; } ask = false;
        if (act == 1 && !Take(ante * 2)) { Note("Sem saldo para pagar: você correu"); act = 2; yield return W(1); }
        if (act == 2) { if (dealer != null && !Bot) dealer.Any("Sorrow", "Correu! Às vezes é o melhor.", "Prudência também é estratégia."); yield return PaySpots(s => 0, "Você correu."); }
        else
        {
            if (!Bot) call.chips.Add(ante * 2, home, true); for (int i = 3; i < 5; i++) { yield return W(.5f); Lay(mid[i], At(i)); shown = i + 1; } int a = All7(me, mid, 5), b = All7(him, mid, 5); mine = Poker.Names[a >> 20]; yield return W(.7f); foreach (var h in hid) Flip(h); open = true; his = Poker.Names[b >> 20]; yield return W(.9f); float back = Back(a, b) * ante; bool plays = Plays(b); string t = !plays ? "A banca não jogou." : a > b ? mine + " ganha!" : a == b ? "Empate!" : his + " da banca."; bool win = back > 3 * ante;
            if (!Bot) { foreach (var s in spots) if (s.chips.Value > 0) { if (back == 0) s.chips.Clear(rack); else if (win) s.chips.Add(Mathf.Min(2500, Mathf.RoundToInt(ante * (Ante(a) - 1) / 5) * 5), rack, true); } if (back == 0) call.chips.Clear(rack); else if (win && plays) call.chips.Add(ante * 2, rack, true); if (dealer != null) dealer.Any(win ? "Joy" : back == 0 ? "Sorrow" : "Fun", win ? "Mandou bem demais!" : back == 0 ? "Essa ficou pra mim." : "Iguaizinhos!"); }
            Settle(back, t); yield return W(2.1f); foreach (var s in spots) if (Bot) s.chips.Drop(); else s.chips.Clear(home); if (Bot) call.chips.Drop(); else call.chips.Clear(home);
        }
        Sweep_(); shown = 0; mine = his = null; yield return W(.5f);
    }
    protected override void OnDisable() { base.OnDisable(); if (call != null) call.chips.Drop(); } protected override void Wipe() { ask = open = false; shown = 0; mine = his = null; act = 0; }
    protected override void Keys() { if (!ask) return; if (Input.GetKeyDown(KeyCode.Alpha1)) act = 1; if (Input.GetKeyDown(KeyCode.Alpha2)) act = 2; }
    protected override void Extra() { if (mine != null) Tag(tr.TransformPoint(new Vector3(0, T, .375f)), mine, 24, UI.Yellow); if (his != null) Tag(tr.TransformPoint(new Vector3(0, T, -.35f)), "Banca: " + his, 22); if (call.chips.Value > 0) Tag(tr.TransformPoint(call.chips.pos), "R$ " + call.chips.Value, 19, UI.Yellow, null, 30); if (ask) { Hint("[1] Pagar R$ " + Total * 2, () => act = 1, true); Hint("[2] Correr", () => act = 2, true); } }
    public override double Rtp() { double t = 0, put = 0; for (int i = 0; i < 100000; i++) { Start_(); put += 1; if (!GoodCall(me, mid)) continue; put += 2; t += Back(All7(me, mid, 5), All7(him, mid, 5)); } return t / put; }
}

/// Maior ou menor: guess the next card, the prize grows with every hit. Each step pays 98 % of the fair price; the same rank again changes nothing.
[DefaultExecutionOrder(200)]
public class HighLow : TableGame
{
    readonly Shoe shoe = new Shoe(4, 60); readonly List<int> row = new List<int>(); float mult = 1; int act, streak; bool ask; const int Steps = 12;
    public static void Build(Transform stat, Transform dyn, Vector3 at, float yaw)
    {
        Transform s, d; var m = Make<HighLow>(stat, dyn, at, yaw, "maior", "Maior ou Menor", "Uma carta abre na mesa. A próxima vai ser maior ou menor?\n[1] Maior   [2] Menor   [3] Parar e receber\nCada acerto aumenta o prêmio: quanto mais difícil o palpite, mais ele paga. Carta igual não muda nada.\nErrou, perde a aposta. Quem sai da mesa recebe o que já ganhou.\nO Ás é a menor carta e o Rei é a maior.", out s, out d);
        HalfTable(s, Kit.Hex("2a3a78"), ""); m.Field(s, "APOSTA", "cresce a cada acerto", new Vector3(0, T, .33f), .2f, .085f); Print(s, new Vector3(0, T + .001f, .14f), "MENOR   ◄      ►   MAIOR", .04f, Art.GoldC); Kit.Model("Models/fun/shoe", s, new Vector3(-.98f, T, -.24f), 28); m.Piles(); m.Staff("ped04", "Lia", new Vector3(0, 0, -.95f)); m.Prompt(new Vector3(0, .5f, .02f), new Vector3(2.6f, 1, 1.05f)); m.lookL = new Vector3(0, .95f, -.02f);
    }
    static float Up(int c) { int k = 12 - c % 13; return k == 0 ? 0 : .98f * 12f / k; } static float Low(int c) { int k = c % 13; return k == 0 ? 0 : .98f * 12f / k; }
    protected override int Max { get { return 500; } }
    void Put(int c) { row.Add(c); if (row.Count > 8) { row.RemoveAt(0); var o = cards[0]; cards.RemoveAt(0); if (Bot) Destroy(o.gameObject); else Tw.Move(o, new Vector3(.95f, T + .02f, -.2f), FaceDown, .4f, .05f, 0, () => { if (o) Destroy(o.gameObject); }); for (int i = 0; i < cards.Count; i++) if (!Bot) Tw.Move(cards[i], At(i), Flat, .3f); } Lay(c, At(row.Count - 1)); }
    static Vector3 At(int i) { return new Vector3(.455f - i * .13f, T + .003f, -.03f); }
    protected override IEnumerator Round()
    {
        shoe.Check(); row.Clear(); mult = 1; streak = 0; Put(shoe.Draw()); yield return W(.5f); int stake = Total;
        while (true)
        {
            act = 0; ask = true; int c = row[row.Count - 1]; while (act == 0) { if (Bot) act = streak >= 1 && Random.value < .35f ? 3 : c % 13 < 6 ? 1 : 2; else if (!Seated) act = streak == 0 ? 4 : 3; else yield return null; if (act == 1 && Up(c) == 0 || act == 2 && Low(c) == 0 || act == 3 && streak == 0) act = 0; if (Bot && act == 0) act = Up(c) > 0 ? 1 : 2; } ask = false;
            if (act >= 3) { if (dealer != null && !Bot) dealer.Any("Joy", "Parou na hora certa? Só o baralho sabe.", "Prêmio na mão é melhor que sorte voando."); yield return PaySpots(s => mult, act == 4 ? "Você saiu antes de jogar." : "Você parou em " + mult.ToString("0.00").Replace('.', ',') + "x."); break; }
            float f = act == 1 ? Up(c) : Low(c); int n = shoe.Draw(); Put(n); yield return W(.7f); int a = c % 13, b = n % 13; if (a == b) { Note("Igual! Vale de novo."); continue; }
            if (act == 1 == b > a) { mult *= f; streak++; if (!Bot) { Sfx.Play("coin", .6f, 1 + streak * .06f); Note("Acertou!  " + mult.ToString("0.00").Replace('.', ',') + "x"); } if (streak >= Steps || mult >= 200) { yield return PaySpots(s => mult, "Limite da mesa!"); break; } } else { if (dealer != null && !Bot) dealer.Any("Sorrow", "Ai, por pouco!", "Essa carta não tem coração."); yield return PaySpots(s => 0, "Errou."); break; }
        }
        Sweep_(); row.Clear(); yield return W(.4f);
    }
    protected override void Wipe() { ask = false; act = 0; row.Clear(); } protected override void Keys() { if (!ask) return; for (int i = 1; i <= 3; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i)) act = i; if (Input.GetKeyDown(KeyCode.Space) && streak > 0) act = 3; }
    protected override void Extra() { if (row.Count == 0) return; int c = row[row.Count - 1]; if (streak > 0) Tag(tr.TransformPoint(new Vector3(0, T, -.2f)), mult.ToString("0.00").Replace('.', ',') + "x  =  " + Game.Brl(Total * mult), 28, UI.Green); if (!ask) return; if (Up(c) > 0) Hint("[1] Maior  (" + (mult * Up(c)).ToString("0.00").Replace('.', ',') + "x)", () => act = 1, true); if (Low(c) > 0) Hint("[2] Menor  (" + (mult * Low(c)).ToString("0.00").Replace('.', ',') + "x)", () => act = 2, true); if (streak > 0) Hint("[3] Parar: " + Game.Brl(Total * mult), () => act = 3); }
    public override double Rtp() { return .98; } // one step; every further step multiplies by 0.98
}

/// Vídeo pôquer "valetes ou melhor", 8/5 table with 800x royal: 97.3 % with good play.
[DefaultExecutionOrder(200)]
public class VideoPoker : TableGame
{
    static readonly int[] B = { 5, 10, 25, 50, 100 }; public static readonly int[] Pay = { 0, 1, 2, 3, 4, 5, 8, 25, 50, 800 }; readonly Shoe shoe = new Shoe(1, 51); readonly int[] hand = new int[5]; readonly bool[] hold = new bool[5]; readonly TextMesh[] held = new TextMesh[5]; TextMesh msg; readonly TextMesh[] line = new TextMesh[9]; bool ask, draw; protected override int[] Bets { get { return B; } } protected override string GoText { get { return "[Espaço] Dar as cartas"; } }
    public static void Build(Transform stat, Transform dyn, Vector3 at, float yaw, int n)
    {
        Transform s, d; var m = Make<VideoPoker>(stat, dyn, at, yaw, "video" + n, "Vídeo Pôquer", "Você recebe 5 cartas. Escolha quais segurar com [1] a [5] (ou clique nelas) e troque o resto com [Espaço].\nGanha a partir de um par de valetes.\nPar J+ 1x, dois pares 2x, trinca 3x, sequência 4x, flush 5x, full house 8x, quadra 25x, straight flush 50x, royal flush 800x.", out s, out d);
        Material body = Kit.Mat(Kit.Hex("3a1548"), .75f, .1f), gold = Art.Gold, scr = Kit.Mat(Kit.Hex("0c1440"), .35f, 0, Kit.Hex("1c2f9a") * .55f, 0); Kit.Box(s, new Vector3(0, .5f, 0), new Vector3(.86f, 1, .62f), body, false); Kit.Box(s, new Vector3(0, 1.0f, .16f), new Vector3(.9f, .05f, .5f), gold, false, new Vector3(14, 0, 0)); Kit.Box(s, new Vector3(0, 1.47f, -.09f), new Vector3(.86f, .92f, .42f), body, false); Kit.Box(s, new Vector3(0, 1.44f, .122f), new Vector3(.78f, .76f, .02f), scr, false); foreach (int q in new[] { -1, 1 }) { Kit.Box(s, new Vector3(q * .409f, 1.44f, .125f), new Vector3(.03f, .82f, .04f), gold, false); Kit.Box(s, new Vector3(q * .437f, 1.47f, .1f), new Vector3(.02f, .9f, .025f), Kit.Glow(Art.Violet, 1.5f), false); } Kit.Box(s, new Vector3(0, 2.03f, -.05f), new Vector3(.88f, .24f, .4f), Kit.Mat(Art.Plum, .7f), false); Kit.Box(s, new Vector3(0, 2.16f, -.05f), new Vector3(.92f, .03f, .44f), gold, false); Art.Neon(s, new Vector3(0, 2.03f, .165f), "VÍDEO PÔQUER", .09f, Kit.Hex("9ff3ff")); Kit.Model("Models/fun/stool", s, new Vector3(0, 0, .9f)); Kit.Box(s, new Vector3(0, .5f, .32f), new Vector3(.7f, .6f, .02f), Kit.Mat(Art.PlumL, .5f), false); Art.Flower(s, new Vector3(0, .52f, .34f), .2f, gold, Art.PinkGlow);
        for (int i = 0; i < 9; i++) { int k = 9 - i; float x = i < 5 ? .355f : -.02f, y = 1.775f - i % 5 * .036f; m.line[k - 1] = Art.Text(d, new Vector3(x, y, .1345f), (k == 1 ? "Par J+" : Poker.Names[k]) + "  " + Pay[k] + "x", .026f, UI.Cream); m.line[k - 1].anchor = TextAnchor.MiddleLeft; }
        for (int i = 0; i < 5; i++) { m.held[i] = Art.Text(d, new Vector3(Cx(i), 1.505f, .1345f), "", .024f, Kit.Hex("ffe27a")); var bt = Kit.Node(d, new Vector3(Cx(i), 1.04f, .2f), "b", new Vector3(14, 0, 0)).transform; Kit.Box(bt, Vector3.zero, new Vector3(.11f, .03f, .07f), Kit.Mat(Kit.Hex("ffd35a"), .6f, 0, Kit.Hex("ffb52e") * .5f, 0), false); Kit.Text(bt, new Vector3(0, .0165f, 0), (i + 1).ToString(), .04f, Kit.Hex("5a2a10"), new Vector3(90, 180, 0)); } m.msg = Art.Text(d, new Vector3(0, 1.15f, .1345f), "INSIRA A SORTE", .045f, Kit.Hex("ffe27a"));
        m.eyeL = new Vector3(0, 1.56f, 1.02f); m.lookL = new Vector3(0, 1.43f, 0); m.fovL = 54; m.sway = 5; Art.Hit(d, new Vector3(0, 1.05f, 0), new Vector3(.9f, 2.1f, .66f), () => "[E] Jogar: Vídeo Pôquer", _ => m.Sit()); m.BetChanged();
    }
    static float Cx(int i) { return .29f - i * .145f; } static readonly Quaternion Up = Quaternion.Euler(90, 0, 0), Back_ = Quaternion.Euler(90, 180, 0);
    void Show(int i) { var t = Cards.Make(hand[i], tr, new Vector3(Cx(i), 1.355f, .142f), Bot ? Up : Back_); if (cards.Count > i) { if (cards[i]) Destroy(cards[i].gameObject); cards[i] = t; } else cards.Add(t); if (!Bot) { Tw.Move(t, t.localPosition, Up, .22f); Sfx.At("card", t.position, .7f, 1.2f); } }
    static int Win(int[] h) { int s = Poker.Five(h[0], h[1], h[2], h[3], h[4]), k = s >> 20; return k == 1 && Poker.PairRank(s) < 11 ? 0 : k; }
    void Best() // simple, decent strategy for the bot
    {
        for (int i = 0; i < 5; i++) hold[i] = false; int w = Win(hand); if (w >= 4) { for (int i = 0; i < 5; i++) hold[i] = true; if (w != 7) return; } var n = new int[13]; var su = new int[4]; foreach (int c in hand) { n[c % 13]++; su[c / 13]++; } int fl = -1; for (int k = 0; k < 4; k++) if (su[k] == 4) fl = k; bool pair = false; for (int i = 0; i < 5; i++) if (n[hand[i] % 13] >= 2) { hold[i] = true; pair = true; } if (pair && (w > 0 || fl < 0)) return; if (fl >= 0) { for (int i = 0; i < 5; i++) hold[i] = hand[i] / 13 == fl; return; }
        for (int lo = 1; lo + 3 <= 13; lo++) { int k = 0; for (int r = lo; r < lo + 4; r++) if (n[r % 13] > 0) k++; if (k == 4 && lo + 3 < 13) { for (int i = 0; i < 5; i++) { int r = hand[i] % 13; hold[i] = r >= lo && r <= lo + 3; } return; } } int hi = 0; for (int i = 0; i < 5 && hi < 2; i++) { int r = hand[i] % 13; if (r == 0 || r >= 10) { hold[i] = true; hi++; } }
    }
    protected override IEnumerator Round()
    {
        shoe.Check(); int bet = Bet; for (int i = 0; i < 5; i++) hold[i] = false; Lights(-1); msg.text = Lang.T("SEGURE AS BOAS"); for (int i = 0; i < 5; i++) { hand[i] = shoe.Draw(); Show(i); yield return W(.11f); } int w0 = Win(hand); Lights(w0); Tags(); ask = true; draw = false; while (!draw) { if (Bot) { Best(); draw = true; } else if (!Seated) { Best(); draw = true; } else yield return null; } ask = false; for (int i = 0; i < 5; i++) if (!hold[i]) { hand[i] = shoe.Draw(); Show(i); yield return W(.14f); } int w = Win(hand); Lights(w); yield return W(.25f); msg.text = Lang.T(w > 0 ? (w == 1 ? "PAR ALTO" : Poker.Names[w].ToUpper()) + "  " + Pay[w] + "x" : "FIM DE JOGO"); Settle(bet * Pay[w], w > 0 ? Poker.Names[w] + "!" : null); if (w >= 7 && !Bot) StoryBus.Fire("video_quadra", bet * Pay[w]); yield return W(.7f); for (int i = 0; i < 5; i++) hold[i] = false; Tags();
    }
    void Lights(int w) { for (int k = 1; k < 10; k++) line[k - 1].color = k == w ? Kit.Hex("ffe27a") : new Color(1, .95f, .9f, .65f); } void Tags() { for (int i = 0; i < 5; i++) held[i].text = hold[i] ? Lang.T("SEGURA") : ""; } protected override void Wipe() { ask = false; if (msg) msg.text = Lang.T("INSIRA A SORTE"); } protected override void BetChanged() { if (!busy) msg.text = "APOSTA R$ " + Bet; }
    void Toggle(int i) { if (!ask) return; hold[i] = !hold[i]; Sfx.Play("tick", .7f); Tags(); }
    protected override void Keys() { if (!ask) return; for (int i = 0; i < 5; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Toggle(i); if (Input.GetKeyDown(KeyCode.Space)) draw = true; if (Click()) { var r = MouseRay; for (int i = 0; i < 5; i++) foreach (float y in new[] { 1.355f, 1.04f }) { var c = tr.TransformPoint(new Vector3(Cx(i), y, .14f)); if (Vector3.Cross(r.direction, c - r.origin).magnitude < .066f) { Toggle(i); return; } } } }
    protected override void Extra() { if (ask) { Hint("[1-5] Segurar"); Hint("[Espaço] Trocar o resto", () => draw = true, true); } }
    public override double Rtp() { double t = 0; const int N = 200000; for (int k = 0; k < N; k++) { shoe.Check(); for (int i = 0; i < 5; i++) hand[i] = shoe.Draw(); Best(); for (int i = 0; i < 5; i++) if (!hold[i]) hand[i] = shoe.Draw(); t += Pay[Win(hand)]; } return t / N; }
}
