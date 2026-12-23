using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// European roulette (single zero) on the real table. A bet is a set of numbers and returns 36/n times its stake, so every bet keeps the usual 1/37 house edge.
/// Chips go straight onto the cloth: middle of a number = straight, on a line = split, on a corner = four numbers, plus dozens, columns and even chances.
[DefaultExecutionOrder(200)]
public class Roulette : Seat
{
    static readonly int[] Order = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
    static readonly bool[] red = new bool[37]; const float Step = 360f / 37, Spin_T = 7.2f, Y = .912f; const int MaxTotal = 1000;
    class Bet { public string key, name; public int[] n; public Vector2 at; public ChipStack st; public bool npc; } readonly List<Bet> bets = new List<Bet>(), last = new List<Bet>(); readonly List<int> lastV = new List<int>();
    int den = 1, result = -1, hot = -1; readonly List<int> history = new List<int>(); float t = -1, wheel, speed = 20, rel, relFrom, relTo; int tickAt; Transform rotor, ball, tr, dolly; Talker girl; Near near; bool wait, go, show; string note; float noteT; TextMesh[] board; Bet hover;
    public static bool Bot; public static Roulette I;

    static Roulette() { foreach (int n in new[] { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 }) red[n] = true; }
    static Color Col(int n) { return n == 0 ? Art.Green : red[n] ? Art.Red : Art.Black; }
    static string Name(int n) { return n + (n == 0 ? " verde" : red[n] ? " vermelho" : " preto"); }
    // the cloth picture is 2048 px wide for 1.76 m; 14 x 5 cells of 140 px
    static Vector3 OnFelt(float cx, float cy) { return new Vector3(.40f - (44 + cx * 140) / 2048 * 1.76f, Y, -.44f + (162 + cy * 140) / 1024 * .88f); }
    static Vector2 ToCell(Vector3 p) { return new Vector2(((.40f - p.x) / 1.76f * 2048 - 44) / 140, ((p.z + .44f) / .88f * 1024 - 162) / 140); }
    static int At(float x, float y) { if (y < 0 || y >= 3 || x < 0 || x >= 13) return -1; return x < 1 ? 0 : ((int)x - 1) * 3 + 3 - (int)y; }
    static int[] Set(System.Func<int, bool> f) { var l = new List<int>(); for (int i = 1; i <= 36; i++) if (f(i)) l.Add(i); return l.ToArray(); }
    /// Which bet is under this point of the cloth (null = none).
    static Bet Find(Vector2 c)
    {
        float x = c.x, y = c.y; if (x < 0 || x >= 14 || y < 0 || y >= 5) return null; if (y >= 4) { if (x < 1 || x >= 13) return null; int k = (int)((x - 1) / 2); var at = new Vector2(2 + k * 2, 4.5f); switch (k) { case 0: return B("1-18", "1 a 18", at, Set(i => i <= 18)); case 1: return B("par", "Par", at, Set(i => i % 2 == 0)); case 2: return B("ver", "Vermelho", at, Set(i => red[i])); case 3: return B("pre", "Preto", at, Set(i => !red[i])); case 4: return B("imp", "Ímpar", at, Set(i => i % 2 == 1)); default: return B("19-36", "19 a 36", at, Set(i => i > 18)); } }
        if (y >= 3) { if (x < 1 || x >= 13) return null; int k = (int)((x - 1) / 4); return B("d" + k, (k + 1) + "ª dúzia", new Vector2(3 + k * 4, 3.5f), Set(i => (i - 1) / 12 == k)); }
        if (x >= 13) { int r = 2 - (int)y; return B("c" + r, (r + 1) + "ª coluna", new Vector2(13.5f, (int)y + .5f), Set(i => (i - 1) % 3 == r)); }
        const float E = .2f; float bx = Mathf.Round(x), by = Mathf.Round(y); bool ex = Mathf.Abs(x - bx) < E && bx >= 1 && bx <= 12, ey = Mathf.Abs(y - by) < E && by >= 1 && by <= 2 && x > 1 - (ex ? E : 0); if (x < 1 && !ex) return B("0", "Zero", new Vector2(.5f, 1.5f), 0);
        var p = new Vector2(ex ? bx : (int)x + .5f, ey ? by : (int)y + .5f); var l = new List<int>(); foreach (float dx in ex ? new[] { -.3f, .3f } : new[] { 0f }) foreach (float dy in ey ? new[] { -.3f, .3f } : new[] { 0f }) { int n = At(p.x + dx, p.y + dy); if (n >= 0 && !l.Contains(n)) l.Add(n); } l.Sort(); string s = string.Join("-", l); return B(s, l.Count == 1 ? "Número " + s : l.Count == 2 ? "Dupla " + s : l.Count == 3 ? "Trio " + s : "Quadra " + s, p, l.ToArray());
    }
    static Bet B(string k, string name, Vector2 at, params int[] n) { return new Bet { key = k, name = name, at = at, n = n }; }

    public static void Build(Transform stat, Transform dyn, Vector3 at, Talker girl)
    {
        Transform s = Kit.Node(stat, at, "roulette").transform, d = Kit.Node(dyn, at, "roulette").transform; var m = d.gameObject.AddComponent<Roulette>(); I = m; m.girl = girl; m.tr = d; Material wood = Art.WoodM, gold = Art.Gold; Kit.Model("Models/fun/rl_table", s, Vector3.zero);
        Kit.Card(s, new Vector3(-.48f, Y - .002f, 0), new Vector2(1.76f, .88f), Kit.TexMat(Cards.Tex("felt_rl"), .06f), new Vector3(90, 180, 0)); Kit.Box(s, new Vector3(0, .893f, 0), new Vector3(2.84f, .012f, 1.27f), Kit.Mat(Kit.Hex("5c1744"), .06f, 0, null, .08f), false);
        for (int i = 0; i < 6; i++) { Cards.Pile(s, new Vector3(.22f - i * .075f, Y - .01f, -.55f), i, 14); Cards.Pile(s, new Vector3(.22f - i * .075f, Y - .01f, -.485f), i, 9 + i * 3 % 5); Cards.Pile(d, BankAt(i), i, 6); } Kit.Model("Models/fun/stool", s, new Vector3(.35f, 0, 1.2f)); Kit.Model("Models/fun/stool", s, new Vector3(-1.5f, 0, 1.15f), 15); Kit.Model("Models/fun/stool", s, new Vector3(-1.95f, 0, .2f), -90);
        // winning-number marker and the board with the last numbers
        m.dolly = Kit.MeshObj(d, Kit.Lathe("rl_dolly", new[] { new Vector2(0, 0), new Vector2(.026f, 0), new Vector2(.026f, .006f), new Vector2(.012f, .012f), new Vector2(.008f, .04f), new Vector2(.018f, .055f), new Vector2(.018f, .068f), new Vector2(.007f, .08f), new Vector2(0, .083f) }, 20, true), Kit.Mat(Kit.Hex("ffe9a8"), .9f, .6f, Kit.Hex("ffc84a") * .25f, 0), new Vector3(-.4f, Y, -.55f)).transform;
        var bd = Kit.Node(s, new Vector3(1.62f, 0, -.35f), "board", new Vector3(0, -24, 0)).transform; Kit.Cyl(bd, new Vector3(0, .02f, 0), .17f, .04f, gold); Kit.Cyl(bd, new Vector3(0, .8f, 0), .018f, 1.5f, gold); Kit.Box(bd, new Vector3(0, 1.72f, 0), new Vector3(.36f, .96f, .05f), gold, false); Kit.Box(bd, new Vector3(0, 1.72f, .008f), new Vector3(.33f, .93f, .05f), Kit.Mat(Kit.Hex("12081a"), .7f), false); Art.Text(bd, new Vector3(0, 2.13f, .036f), "ÚLTIMOS", .055f, Kit.Hex("ffd98a")); m.board = new TextMesh[9]; for (int i = 0; i < 9; i++) m.board[i] = Art.Text(bd, new Vector3(i % 2 == 0 ? .07f : -.07f, 2.03f - i * .088f, .036f), "", .078f, Color.white);

        // spinning part
        var wh = Kit.Node(d, new Vector3(.94f, .9f, 0), "wheel").transform; m.rotor = Kit.Node(wh, Vector3.zero, "rotor").transform; var g = Kit.Node(m.rotor, Vector3.zero, "metal"); Mesh[] part = new Mesh[3]; var b = new[] { new Art.MB(), new Art.MB(), new Art.MB() }; var fr = new Art.MB();
        for (int i = 0; i < 37; i++)
        {
            float a0 = (i - .5f) * Step * Mathf.Deg2Rad, a1 = (i + .5f) * Step * Mathf.Deg2Rad; var q = b[Order[i] == 0 ? 2 : red[Order[i]] ? 0 : 1];
            q.Poly(P(.285f, .05f, a0), P(.357f, .055f, a0), P(.357f, .055f, a1), P(.285f, .05f, a1)); q.Poly(P(.205f, .028f, a0), P(.285f, .03f, a0), P(.285f, .03f, a1), P(.205f, .028f, a1)); q.Poly(P(.285f, .03f, a0), P(.285f, .05f, a0), P(.285f, .05f, a1), P(.285f, .03f, a1));
            float w = .006f; Vector3 r0 = P(.205f, .05f, a0), r1 = P(.285f, .053f, a0); fr.Poly(P(.205f, .028f, a0 - w * 1.4f), P(.285f, .03f, a0 - w), r1, r0); fr.Poly(r0, r1, P(.285f, .03f, a0 + w), P(.205f, .028f, a0 + w * 1.4f)); fr.Poly(P(.285f, .0505f, a0 - .004f), P(.357f, .0555f, a0 - .003f), P(.357f, .0555f, a0 + .003f), P(.285f, .0505f, a0 + .004f));
            Kit.Text(m.rotor, P(.322f, .0555f, i * Step * Mathf.Deg2Rad), Order[i].ToString(), .032f, Color.white, new Vector3(90, i * Step, 0));
        }
        Color[] cols = { Art.Red, Art.Black, Art.Green }; for (int i = 0; i < 3; i++) { part[i] = b[i].Build(); Kit.MeshObj(g.transform, part[i], Kit.Mat(cols[i], .55f, 0, cols[i] * .15f, 0), Vector3.zero); } Kit.MeshObj(g.transform, fr.Build(), gold, Vector3.zero);
        Kit.MeshObj(g.transform, Kit.Lathe("cas_cone", new[] { new Vector2(.206f, .028f), new Vector2(.198f, .048f), new Vector2(.07f, .08f), new Vector2(0, .085f) }, 40), wood, Vector3.zero); Kit.MeshObj(g.transform, Kit.Lathe("cas_turret", new[] { new Vector2(.05f, .078f), new Vector2(.04f, .1f), new Vector2(.018f, .115f), new Vector2(.02f, .15f), new Vector2(.03f, .165f), new Vector2(.016f, .185f), new Vector2(0, .195f) }, 20, true), gold, Vector3.zero);
        for (int i = 0; i < 2; i++) Kit.Cyl(g.transform, new Vector3(0, .13f, 0), .006f, .2f, gold, new Vector3(90, i * 90, 0), false, 8); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; Kit.Ball(g.transform, new Vector3(Mathf.Sin(a) * .1f, .13f, Mathf.Cos(a) * .1f), Vector3.one * .024f, gold); }
        Art.Merge(g); m.ball = Kit.Ball(wh, Vector3.zero, Vector3.one * .024f, Kit.Mat(Color.white, .9f, 0, Color.white * .25f, 0)).transform; m.Place(1);
        Art.Hit(d, new Vector3(0, .52f, 0), new Vector3(2.94f, 1.06f, 1.4f), () => "[E] Jogar na roleta", _ => m.Sit()); m.near = Near.On(d.gameObject, d.position, 13); m.loop = m.StartCoroutine(m.Loop());
    }
    static Vector3 BankAt(int i) { return new Vector3(-.17f - i * .115f, Y - .012f, .535f); }
    static Vector3 P(float r, float y, float a) { return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }

    void Update()
    {
        if (!near.Is) return; bool spin = t >= 0; speed = Mathf.MoveTowards(speed, spin ? 95 : 20, Time.deltaTime * (spin ? 70 : 14)); wheel = Mathf.Repeat(wheel + speed * Time.deltaTime, 360);
        if (spin)
        {
            t += Time.deltaTime; float x = Mathf.Clamp01(t / Spin_T); rel = relTo + (relFrom - relTo) * Mathf.Pow(1 - x, 2.1f); Place(x); int k = Mathf.FloorToInt(rel / Step); if (x > .62f && x < 1 && k != tickAt) Sfx.At("tick", ball.position, .8f, Random.Range(.9f, 1.2f)); tickAt = k; if (t >= Spin_T) t = -1;
        }
        else Place(1);
        if (Seated && !Game.I.paused) Play();
    }
    // the ball rides the rim, loses speed, drops over the deflectors, hops across the frets and settles in the pocket (angles are relative to the rotor)
    void Place(float x)
    {
        rotor.localEulerAngles = new Vector3(0, wheel, 0); float r, y; if (x < .6f) { r = .425f; y = .118f; } else if (x < .8f) { float k = Mathf.SmoothStep(0, 1, (x - .6f) / .2f); r = Mathf.Lerp(.425f, .3f, k); y = Mathf.Lerp(.118f, .066f, k); } else { float k = Mathf.SmoothStep(0, 1, (x - .8f) / .14f); r = Mathf.Lerp(.3f, .25f, k); y = Mathf.Lerp(.066f, .042f, k); }
        if (x > .68f && x < 1) y += .045f * Mathf.Abs(Mathf.Sin((x - .68f) * 46)) * Mathf.Pow((1 - x) / .32f, 1.4f); float a = (wheel + rel) * Mathf.Deg2Rad; ball.localPosition = P(r, y, a);
    }

    // see Blackjack: the room is switched off when the player is far away, so start fresh when it wakes up and give an open bet back
    Coroutine loop; float risk;
    void OnEnable() { if (!tr) return; if (loop != null) StopCoroutine(loop); wait = go = show = false; t = -1; foreach (var b in bets) if (b.st != null && b.st.den.Count > 0) b.st.Clear(BankAt(0)); bets.Clear(); loop = StartCoroutine(Loop()); }
    void OnDisable() { if (risk > 0 && Game.I) { Casino.Give(risk, "Roleta (aposta devolvida)"); risk = 0; } }
    IEnumerator Loop() { yield return null; while (true) { while (!near.Is || Game.I.title) yield return null; yield return Round(); } }
    IEnumerator Round()
    {
        int npc = Random.Range(2, 6); for (int i = 0; i < npc; i++) { yield return new WaitForSeconds(.35f); var b = Find(new Vector2(Random.Range(0f, 14), Random.Range(0f, 5))); if (b == null || bets.Exists(o => o.key == b.key)) continue; b.npc = true; b.st = new ChipStack(tr, OnFelt(b.at.x, b.at.y) + new Vector3(.02f, 0, -.02f)); int d = Random.Range(0, 5); for (int k = Random.Range(1, 4); k > 0; k--) b.st.Add(d, new Vector3(-1.7f, 1.2f, Random.Range(-.3f, .8f))); bets.Add(b); }
        wait = true; go = false; float idle = 0; while (!go) { if (Seated) { idle = 0; if (Bot) { for (int i = 0; i < 4; i++) { Put(Find(new Vector2(Random.Range(0f, 14), Random.Range(0f, 5))), 1); yield return new WaitForSeconds(.25f); } if (Total > 0) go = true; } } else { idle += Time.deltaTime; if (idle > 7) break; } yield return null; }
        int paid = Total; bool me = paid > 0; if (me && !Casino.Take(paid, "Roleta")) { ClearMine(); me = false; paid = 0; } wait = false; risk = me ? paid : 0; if (me) { last.Clear(); lastV.Clear(); foreach (var b in bets) if (!b.npc) { last.Add(b); lastV.Add(b.st.Value); } }
        Tw.Move(dolly, new Vector3(-.4f, Y, -.55f), Quaternion.identity, .4f, .1f); if (Seated) girl.Any("Fun", "Lá vai a bolinha!", "Gira, gira, gira... e que gire bonito.", "Façam suas apostas... feitas! Nada mais."); int pocket = Random.Range(0, 37); result = Order[pocket]; relTo = pocket * Step; relFrom = relTo + Mathf.Repeat(rel - relTo, 360) + 360 * 9; t = 0; show = false; Sfx.At("spin", ball.position, .8f); yield return new WaitForSeconds(1.6f); Sfx.At("spin", ball.position, .6f); while (t >= 0) yield return null;
        // result
        risk = 0;
        yield return new WaitForSeconds(Seated ? 1.1f : .3f); history.Insert(0, result); if (history.Count > 9) history.RemoveAt(9); for (int i = 0; i < history.Count; i++) { int n = history[i]; board[i].text = n + ""; board[i].color = n == 0 ? Kit.Hex("4be08a") : red[n] ? Kit.Hex("ff5570") : Color.white; board[i].transform.localPosition = new Vector3(red[n] ? .07f : n == 0 ? 0 : -.07f, 2.03f - i * .088f, .036f); }
        show = true; var w = new Vector2(result == 0 ? .5f : 1.5f + (result - 1) / 3, result == 0 ? 1.5f : 2.5f - (result - 1) % 3); Tw.Move(dolly, OnFelt(w.x, w.y) + new Vector3(0, 0, -.035f), Quaternion.identity, .6f, .15f); Sfx.At("pop", tr.position, .7f); yield return new WaitForSeconds(.7f); float win = 0; Vector3 bank = new Vector3(0, Y + .02f, -.52f);
        foreach (var b in bets) { if (System.Array.IndexOf(b.n, result) < 0) { b.st.Clear(bank); continue; } int v = b.st.Value, r = 36 / b.n.Length; if (!b.npc) win += v * r; b.st.Add(Mathf.Min(1500, v * (r - 1)), bank, true); }
        if (me)
        {
            if (win > 0) Casino.Give(win, "Roleta (" + result + ")"); note = Name(result) + (win > 0 ? "  •  você recebeu " + Game.Brl(win) : ""); noteT = Time.time + 4; if (!Seated) Game.I.Say("Roleta: deu " + Name(result) + (win > 0 ? ". Você recebeu " + Game.Brl(win) + "!" : ".")); if (win > paid) StoryBus.Fire("roulette_win", win - paid);
            if (win > paid) { Sfx.Play("win"); girl.Any("Joy", Name(result) + "! Que sorte, hein? Quase desconfio.", "Uau, " + Name(result) + "! A casa se curva.", "Parabéns! Eu já sabia. Eu sempre sei."); } else if (win > 0) girl.Any("Fun", Name(result) + ". Um pouquinho voltou, melhor que nada."); else { Sfx.Play("lose"); girl.Any("Sorrow", Name(result) + "... foi quase.", Name(result) + ". Que pena. A roleta não tem freio.", Name(result) + ". Aceita um guaraná de consolação?"); }
        }
        else if (Seated) { note = Name(result); noteT = Time.time + 3; }
        yield return new WaitForSeconds(Seated ? 2.4f : 4); foreach (var b in bets) if (b.st.den.Count > 0) b.st.Clear(b.npc ? new Vector3(-1.75f, 1.1f, .3f) : new Vector3(-.4f, 1f, .9f)); bets.Clear(); show = false; yield return new WaitForSeconds(.6f);
    }
    int Total { get { int v = 0; foreach (var b in bets) if (!b.npc) v += b.st.Value; return v; } }
    void Put(Bet b, int d) { if (b == null || !wait) return; int v = Cards.Val[d], tot = Total; if (tot + v > MaxTotal) { Note("Limite da mesa: R$ 1.000 por rodada"); Sfx.Play("error"); return; } if (tot + v > Game.I.money) { Note("Você não tem tudo isso na carteira"); Sfx.Play("error"); return; } var o = bets.Find(q => q.key == b.key && !q.npc); if (o == null) { o = b; o.st = new ChipStack(tr, OnFelt(b.at.x, b.at.y)); bets.Add(o); } o.st.Add(d, BankAt(d) + Vector3.up * .06f); }
    void Note(string s) { note = s; noteT = Time.time + 2.2f; }
    void ClearMine() { foreach (var b in bets) if (!b.npc) b.st.Clear(BankAt(0)); bets.RemoveAll(b => !b.npc); }
    void Repeat() { if (!wait || Total > 0 || last.Count == 0) return; int v = 0; foreach (int x in lastV) v += x; if (v > Game.I.money) { Note("Você não tem tudo isso na carteira"); return; } for (int i = 0; i < last.Count; i++) { var b = new Bet { key = last[i].key, name = last[i].name, n = last[i].n, at = last[i].at }; b.st = new ChipStack(tr, OnFelt(b.at.x, b.at.y)); b.st.Add(lastV[i], BankAt(2), true); bets.Add(b); } }

    protected override void OnSit() { sway = 9; girl.Any("Joy", "Bem-vinda à roleta. Façam suas apostas, meus amores.", "A roda está melhor lubrificada que o seu carro. Aposta aí.", "Vermelho, preto... ou o número da sua placa?"); }
    protected override void OnLeave() { if (wait) ClearMine(); }
    protected override void View()
    {
        if (t >= 0 || !wait && !show) { eye = tr.TransformPoint(new Vector3(.62f, 1.66f, .82f)); look = tr.TransformPoint(new Vector3(.94f, .95f, -.02f)); fov = 46; } else { eye = tr.TransformPoint(new Vector3(-.40f, 2.02f, .98f)); look = tr.TransformPoint(new Vector3(-.40f, .92f, .0f)); fov = 53; }
    }
    void Play()
    {
        for (int i = 0; i < 6; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { den = i; Sfx.Play("chips", .5f); } hover = null; hot = -1; Vector3 p; if (!wait || !MouseOn(tr, Y + .01f, out p)) return; for (int i = 0; i < 6; i++) if (new Vector2(p.x - BankAt(i).x, p.z - BankAt(i).z).magnitude < .05f) hot = i; hover = hot >= 0 ? null : Find(ToCell(p));
        if (Click()) { if (hot >= 0) { den = hot; Sfx.Play("chips", .6f); } else Put(hover, den); } if (Click(1) && hover != null) { var o = bets.Find(q => q.key == hover.key && !q.npc); if (o != null) { o.st.Pop(BankAt(0)); if (o.st.den.Count == 0) bets.Remove(o); } } if (Input.GetKeyDown(KeyCode.R)) Repeat(); if (Input.GetKeyDown(KeyCode.Space) && Total > 0) go = true;
    }
    void LateUpdate() { SeatCam(); }
    protected override void Overlay()
    {
        Bubble(girl.Head, girl.name, girl.Now); if (note != null && Time.time < noteT) { float w = TextW(note, 32) + 64; PillAt(new Rect(960 - w / 2, 916, w, 60), note, 32, Ink, UI.Yellow); } for (int i = 0; i < history.Count; i++) PillAt(new Rect(28 + i * 58, 1008, 52, 52), history[i] + "", 24, Color.Lerp(Col(history[i]), Color.white, i == 0 ? .12f : 0), Color.white);
        if (wait) { foreach (var b in bets) if (!b.npc && b.st.den.Count > 0) Tag(tr.TransformPoint(b.st.pos + Vector3.up * b.st.den.Count * Cards.ChipH), b.st.Value + "", 18, UI.Yellow, null, -20); if (hover != null) { var m = Event.current.mousePosition; string s = hover.name + "  •  paga " + (36 / hover.n.Length - 1) + " : 1"; float w = TextW(s, 20) + 30; PillAt(new Rect(m.x - w / 2, m.y - 62, w, 32), s, 20, Ink, UI.Cream); } for (int i = 0; i < 6; i++) if (i == den || i == hot) Tag(tr.TransformPoint(BankAt(i) + Vector3.up * .06f), i == den ? "R$ " + Cards.Val[i] + " na mão" : "R$ " + Cards.Val[i], 20, i == den ? UI.Yellow : UI.Cream, null, -22); Hint("Clique no pano para apostar  •  [botão direito] tirar"); if (Total == 0 && last.Count > 0) Hint("[R] Repetir", Repeat); if (Total > 0) Hint("[Espaço] Girar  (R$ " + Total + ")", () => go = true, true); }
        else if (t >= 0) Hint("Girando..."); Hint("[E] Sair", Leave);
    }
}
