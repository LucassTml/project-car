using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Six-deck blackjack played on the real table: the dealer stands on every 17 and peeks, a natural pays 3:2, double on any two cards, one split (split aces get one card each).
/// Two guests keep playing even when you are not seated. All money moves inside the Round coroutine, so every bet is settled exactly once, also when you leave mid-hand.
[DefaultExecutionOrder(200)]
public class Blackjack : Seat
{
    class Hand { public readonly List<int> c = new List<int>(); public readonly List<Transform> obj = new List<Transform>(); public int bet; public ChipStack chips; public bool fromSplit, done; public string res; public Color col; public Vector3 at; public float yaw; }
    class Place { public Vector3 spot; public float yaw; public Talker who; public readonly List<Hand> hands = new List<Hand>(); }
    const float Y = .9095f; const int Max = 1000;
    readonly List<int> shoe = new List<int>(); readonly Place[] place = new Place[3]; Hand dealer = new Hand(); readonly List<Transform> trash = new List<Transform>(); Talker girl; Near near; Transform tr; ChipStack bet; Material felt;
    bool wait, turn, deal, hole; int act, active = -1, lastBet; float idle; string note; float noteT; Transform discard;
    static readonly Vector3 ShoeAt = new Vector3(-.93f, Y + .035f, -.14f), RackAt = new Vector3(0, Y + .03f, -.34f), Discard = new Vector3(.92f, Y, -.24f), Bank = new Vector3(0, Y, .7f);
    public static bool Bot; public static Blackjack I;

    public static void Build(Transform stat, Transform dyn, Vector3 at, Talker girl)
    {
        Transform s = Kit.Node(stat, at, "blackjack").transform, d = Kit.Node(dyn, at, "blackjack").transform; var m = d.gameObject.AddComponent<Blackjack>(); I = m; m.girl = girl; m.tr = d; Kit.Model("Models/fun/bj_table", s, Vector3.zero);
        // felt: half ellipse with the printed layout
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); v.Add(new Vector3(0, 0, -.1f)); for (int i = 0; i <= 40; i++) { float a = i * Mathf.PI / 40; v.Add(new Vector3(Mathf.Cos(a) * 1.255f, 0, -.44f + Mathf.Sin(a) * 1.075f)); if (i > 0) t.AddRange(new[] { 0, i + 1, i }); }
        t.AddRange(new[] { 0, 1, 41 }); foreach (var p in v) uv.Add(new Vector2(.5f - p.x / 2.56f, 1 - (p.z + .45f) / 1.28f)); var fm = Kit.Make(v, t, uv); fm.RecalculateNormals(); if (fm.normals[0].y < 0) { t.Reverse(); fm = Kit.Make(v, t, uv); } var ft = Kit.TexMat(Cards.Tex("felt_bj"), .06f); Kit.MeshObj(s, fm, ft, new Vector3(0, Y - .001f, 0));
        Kit.Model("Models/fun/rack", s, new Vector3(0, Y, -.34f)); Kit.Model("Models/fun/shoe", s, new Vector3(-.98f, Y, -.24f), 28); for (int i = 0; i < 6; i++) { var pile = Cards.Pile(s, new Vector3(.25f - i * .1f, Y + .032f + .031f * 0, -.39f), i, 12); pile.transform.localEulerAngles = new Vector3(90, 0, 0); }
        Kit.Box(s, new Vector3(.92f, Y + .008f, -.24f), new Vector3(.15f, .016f, .2f), Kit.Mat(Art.Black, .7f), false); Kit.Box(s, new Vector3(.92f, Y + .04f, -.335f), new Vector3(.15f, .08f, .008f), Kit.Mat(Art.Black, .7f), false); m.discard = Kit.Box(d, Discard + new Vector3(0, .017f, 0), new Vector3(Cards.W, .002f, Cards.H), Kit.Mat(Kit.Hex("f3e9e4"), .4f), false).transform;
        foreach (var a in new[] { -78f, -39f, 0, 39f, 78f }) if (Mathf.Abs(a) != 39) { var o = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 1); Kit.Model("Models/fun/stool", s, new Vector3(o.x * 1.5f, 0, -.4f + o.z * 1.42f), a); }
        // my bank of chips at the edge
        for (int i = 0; i < 6; i++) Cards.Pile(d, BankAt(i), i, 6);
        m.place[0] = new Place { spot = new Vector3(-.74f, Y, .2f), yaw = 34, who = Guest("ped01", "Dri", d, new Vector3(-1.5f, .25f, -.09f), 90) }; m.place[1] = new Place { spot = new Vector3(0, Y, .37f) }; m.place[2] = new Place { spot = new Vector3(.74f, Y, .2f), yaw = -34, who = Guest("ped12", "Alex", d, new Vector3(1.5f, .25f, -.09f), -90) };
        m.bet = new ChipStack(d, m.place[1].spot); Art.Hit(d, new Vector3(0, .5f, .02f), new Vector3(2.6f, 1, 1.05f), () => "[E] Sentar na mesa de blackjack", _ => m.Sit());
        m.near = Near.On(d.gameObject, d.position, 13); m.loop = m.StartCoroutine(m.Loop());
    }
    static Talker Guest(string id, string name, Transform d, Vector3 at, float yaw) { var t = new Talker(id, name); t.girl = Girl.Spawn(id, d, at, yaw, Pose.Sit); if (t.girl) t.girl.lookAtPlayer = false; return t; }
    static Vector3 BankAt(int i) { return new Vector3(.375f - i * .15f, Y, i == 0 || i == 5 ? .485f : i == 1 || i == 4 ? .515f : .53f); }

    // ---------- rules ----------
    static int Value(List<int> c) { int v = 0, aces = 0; foreach (int k in c) { int r = k % 13; if (r == 0) { aces++; v += 11; } else v += Mathf.Min(10, r + 1); } while (v > 21 && aces > 0) { v -= 10; aces--; } return v; }
    static bool Soft(List<int> c) { int v = 0; bool a = false; foreach (int k in c) { int r = k % 13; if (r == 0) a = true; v += r == 0 ? 1 : Mathf.Min(10, r + 1); } return a && v <= 11; }
    static bool Natural(Hand h) { return !h.fromSplit && h.c.Count == 2 && Value(h.c) == 21; }
    void Shuffle() { shoe.Clear(); for (int i = 0; i < 312; i++) shoe.Add(i % 52); for (int i = 311; i > 0; i--) { int j = Random.Range(0, i + 1), x = shoe[i]; shoe[i] = shoe[j]; shoe[j] = x; } }
    int Up { get { int r = dealer.c[0] % 13; return r == 0 ? 11 : Mathf.Min(10, r + 1); } }
    static int Basic(Hand h, int up, bool canD, bool canS)
    {
        int v = Value(h.c), r = h.c[0] % 13; if (canS && (r == 0 || r == 7 || (r == 1 || r == 2 || r == 5 || r == 6) && up < 7 || r == 8 && up != 7 && up < 10)) return 4; if (Soft(h.c)) return v >= 19 || v == 18 && up < 9 ? 2 : 1;
        if (canD && (v == 11 && up < 11 || v == 10 && up < 10 || v == 9 && up > 2 && up < 7)) return 3; return v >= 17 || v >= 13 && up < 7 || v == 12 && up > 3 && up < 7 ? 2 : 1;
    }

    // ---------- the table ----------
    Vector3 CardAt(Hand h, int i) { var o = new Vector3((h.c.Count - 1) * .5f * Gap(h) - i * Gap(h), .0012f + i * .0013f, -i * .004f); return h.at + Quaternion.Euler(0, h.yaw, 0) * o; }
    static float Gap(Hand h) { return h.c.Count > 6 ? .036f : .05f; }
    void DrawTo(Hand h, bool faceUp = true)
    {
        if (shoe.Count == 0) Shuffle(); int k = shoe.Count - 1, c = shoe[k]; shoe.RemoveAt(k); h.c.Add(c); var t = Cards.Make(c, tr, ShoeAt, Quaternion.Euler(0, 28, 180)); h.obj.Add(t); Lay(h, h.c.Count - 1); Tw.Move(t, CardAt(h, h.c.Count - 1), Quaternion.Euler(0, h.yaw, faceUp ? 0 : 180), .42f, .07f); Sfx.At("card", tr.TransformPoint(h.at), 1, Random.Range(.92f, 1.08f)); if (faceUp) StartCoroutine(Later(.22f, () => Sfx.At("card", tr.TransformPoint(h.at), .45f, 1.35f)));
    }
    void Lay(Hand h, int n) { for (int i = 0; i < n; i++) Tw.Move(h.obj[i], CardAt(h, i), Quaternion.Euler(0, h.yaw, h == dealer && i == 1 && !hole ? 180 : 0), .25f); }
    IEnumerator Later(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }
    WaitForSeconds W(float s) { return new WaitForSeconds(Seated && !wait && place[1].hands.Count == 0 ? s * .22f : s); } // hurry up while the player waits for the next round
    void Collect(Hand h) { float d = 0; foreach (var o in h.obj) { var q = o; Tw.Move(q, Discard + Vector3.up * .02f, Down, .45f, .06f, d, () => { if (q) Destroy(q.gameObject); }); d += .03f; } h.obj.Clear(); }
    static readonly Quaternion Down = Quaternion.Euler(0, 0, 180);
    Hand Mine { get { return active >= 0 && active < place[1].hands.Count ? place[1].hands[active] : null; } }
    bool CanDouble { get { return turn && Mine != null && Mine.c.Count == 2 && Game.I.money >= Mine.bet; } }
    bool CanSplit { get { var p = place[1]; return turn && p.hands.Count == 1 && Mine.c.Count == 2 && Mine.c[0] % 13 == Mine.c[1] % 13 && Game.I.money >= Mine.bet; } }
    void Note(string s) { note = s; noteT = Time.time + 2.5f; }

    // The casino is switched off while the player is far away, and that kills coroutines: start a fresh round every time the room wakes up, and never keep somebody's bet.
    Coroutine loop; float risk;
    void OnEnable() { if (!tr) return; if (loop != null) StopCoroutine(loop); Abort(); loop = StartCoroutine(Loop()); }
    void OnDisable() { if (risk > 0 && Game.I) { Casino.Give(risk, "Blackjack (aposta devolvida)"); risk = 0; } }
    void Abort()
    {
        wait = turn = deal = hole = false; act = 0; active = -1; foreach (var p in place) { if (p == null) continue; foreach (var h in p.hands) Wipe(h); p.hands.Clear(); } if (dealer != null) Wipe(dealer); dealer = new Hand(); if (bet != null && bet.Value > 0) bet.Clear(Bank);
    }
    void Wipe(Hand h) { foreach (var o in h.obj) if (o) Destroy(o.gameObject); h.obj.Clear(); h.c.Clear(); if (h.chips != null && h.chips.den.Count > 0) h.chips.Clear(Bank); }
    IEnumerator Loop() { yield return null; while (true) { while (!near.Is || Game.I.title) yield return null; yield return Round(); } }
    IEnumerator Round()
    {
        // ---- bets
        if (shoe.Count < 80) { Shuffle(); if (Seated) { girl.Any("Fun", "Seis baralhos embaralhados. Tipo a minha vida amorosa.", "Embaralhei tudo! Até as metáforas."); for (int i = 0; i < 5; i++) { Sfx.At("card", tr.position, .7f, .8f + i * .08f); yield return W(.09f); } } }
        discard.localScale = new Vector3(Cards.W, Mathf.Max(.007f, (312 - shoe.Count) * .0003f), Cards.H); discard.localPosition = Discard + Vector3.up * (.016f + discard.localScale.y / 2); hole = false; dealer = new Hand { at = new Vector3(0, Y, -.125f) }; active = -1;
        foreach (var p in place) { p.hands.Clear(); if (p.who == null) continue; yield return W(.25f); var h = NewHand(p, Pick(10, 15, 25, 25, 50, 75, 100)); h.chips = new ChipStack(tr, p.spot); h.chips.Add(h.bet, p.spot + p.spot.normalized * .5f, true); }
        wait = true; deal = false; idle = 0; while (!deal) { if (Seated) { idle = 0; if (Bot) { if (bet.Value == 0) { AddBet(3); AddBet(2); } yield return W(.4f); deal = true; } } else { idle += Time.deltaTime; if (idle > 2.2f) { if (bet.Value > 0) bet.Clear(Bank); break; } } yield return null; }
        wait = false; bool me = Seated && bet.Value > 0 && Casino.Take(bet.Value, "Blackjack"); risk = me ? bet.Value : 0; if (me) { lastBet = bet.Value; var h = NewHand(place[1], bet.Value); h.chips = bet; bet = new ChipStack(tr, place[1].spot); if (Random.value < .3f) girl.Any("Joy", "Apostas feitas. Que a lua te ilumine.", "Lá vão as cartas, voando feito poesia.", "Boa sorte! Você vai precisar... quer dizer, você merece."); } else if (bet.Value > 0) bet.Clear(Bank);
        // ---- deal
        for (int r = 0; r < 2; r++) { foreach (var p in place) foreach (var h in p.hands) { DrawTo(h); yield return W(.3f); } DrawTo(dealer, r == 0); yield return W(.36f); }
        if (Up >= 10) { yield return W(.35f); if (Seated && Natural(dealer)) girl.Say("Hmm... deixa eu espiar esta carta aqui.", "Surprised"); yield return W(.5f); }
        if (!Natural(dealer)) foreach (var p in place)
            {
                if (p.who != null) { foreach (var h in p.hands) { while (Value(h.c) < 21) { yield return W(Random.Range(.45f, .9f)); if (Basic(h, Up, false, false) != 1) break; DrawTo(h); yield return W(.45f); } if (Value(h.c) > 21) { p.who.Any(false, "Sorrow", "Aaaah, estourei!", "Não acredito...", "Fui com muita sede ao pote."); yield return Bust(p, h); } else if (Random.value < .16f) p.who.Any(false, "Fun", "Tô bem aqui.", "Fico nessa.", "Parou, parou!"); } continue; }
                for (active = 0; active < p.hands.Count; active++)
                {
                    var h = p.hands[active]; if (h.done) continue; while (Value(h.c) < 21 && !h.done)
                    {
                        turn = true; act = 0; float t = 0; while (act == 0) { if (!Seated) act = 2; else if (Bot) { t += Time.deltaTime; if (t > .7f) act = Basic(h, Up, CanDouble, CanSplit); } yield return null; } int a = act; if (a == 3 && !CanDouble) a = 1; if (a == 4 && !CanSplit) a = 1; turn = false;
                        if (a == 2) h.done = true;
                        else if (a == 1) { DrawTo(h); yield return W(.5f); }
                        else if (a == 3 && Casino.Take(h.bet, "Blackjack (dobra)")) { risk += h.bet; h.chips.Add(h.bet, Bank, true); h.bet *= 2; yield return W(.35f); DrawTo(h); h.done = true; yield return W(.55f); }
                        else if (a == 4 && Casino.Take(h.bet, "Blackjack (divisão)"))
                        {
                            risk += h.bet;
                            var b = new Hand { bet = h.bet, fromSplit = true, at = h.at + new Vector3(-.19f, 0, 0), chips = new ChipStack(tr, p.spot + new Vector3(-.17f, 0, .0f)) }; h.fromSplit = true; h.at += new Vector3(.19f, 0, 0); b.c.Add(h.c[1]); b.obj.Add(h.obj[1]); h.c.RemoveAt(1); h.obj.RemoveAt(1); p.hands.Add(b); b.chips.Add(b.bet, Bank, true); Lay(h, 1); Lay(b, 1); yield return W(.4f); DrawTo(h); yield return W(.4f); DrawTo(b); yield return W(.45f); if (h.c[0] % 13 == 0) h.done = b.done = true;
                        }
                    }
                    if (Value(h.c) > 21) { girl.Any("Sorrow", "Estourou... feito balão de festa junina.", "Passou! A ambição tem dessas coisas.", "Ai. Vinte e um e... mais um pouquinho."); yield return Bust(p, h); }
                }
                active = -1;
            }
        // ---- dealer
        bool alive = false; foreach (var p in place) foreach (var h in p.hands) alive |= h.res == null; yield return W(.35f); hole = true; Tw.Move(dealer.obj[1], CardAt(dealer, 1), Cards.Up, .38f, .09f); Sfx.At("card", tr.position, 1); yield return W(.6f);
        if (alive) while (Value(dealer.c) < 17) { DrawTo(dealer); yield return W(.75f); }
        risk = 0; int dv = Value(dealer.c); bool dn = Natural(dealer); float back = 0; int paid = 0; bool bj = false, mine = false;
        foreach (var p in place) foreach (var h in p.hands)
            {
                int v = Value(h.c); float m; if (h.res != null) m = 0; else if (Natural(h)) { m = dn ? 1 : 2.5f; h.res = dn ? "Empate" : "BLACKJACK!"; } else if (dn) { m = 0; h.res = "Banca: blackjack"; } else if (dv > 21 || v > dv) { m = 2; h.res = "Ganhou!"; } else if (v == dv) { m = 1; h.res = "Empate"; } else { m = 0; h.res = "Perdeu"; }
                h.col = m > 1 ? UI.Green : m == 1 ? UI.Yellow : Kit.Hex("ff9aa8"); if (p.who == null) { mine = true; back += h.bet * m; paid += h.bet; bj |= m == 2.5f; } else if (m > 1 && Random.value < .5f) p.who.Any(false, "Joy", "Aí sim!", "Boa, Luna!", "Hoje eu janto fora!"); else if (m == 0 && Random.value < .25f) p.who.Any(false, "Sorrow", "Poxa vida...", "De novo?!");
                if (m > 1) h.chips.Add(Mathf.RoundToInt(h.bet * (m - 1) / 5) * 5, RackAt, true); else if (m == 0 && h.chips.den.Count > 0) h.chips.Clear(RackAt);
            }
        if (mine)
        {
            if (back > 0) Casino.Give(back, "Blackjack"); if (back > paid) StoryBus.Fire("blackjack_win", back - paid); Note(back > paid ? "+" + Game.Brl(back - paid) : back == paid ? "Aposta devolvida" : "-" + Game.Brl(paid - back)); if (!Seated) Game.I.Say("Blackjack: " + (back > paid ? "você ganhou " + Game.Brl(back - paid) + "!" : back == paid ? "empate, aposta devolvida." : "você perdeu " + Game.Brl(paid - back) + "."));
            if (bj) { StoryBus.Fire("blackjack_natural", back - paid); Sfx.Play("win"); girl.Any("Surprised", "BLACKJACK! Que as estrelas me expliquem isso!", "Vinte e um de primeira! Isso dá um poema inteiro."); } else if (back > paid) { Sfx.Play("win"); girl.Any("Joy", dv > 21 ? "Estourei! Feito pneu careca na serra." : "Você ganhou! Mandou bem demais!", "Olha só... a noite gosta de você.", "Boa! Suas mãos cheiram a graxa e a sorte."); }
            else if (back == paid) girl.Any("Fun", "Empate. Ninguém chora hoje.", "Iguaizinhos. Almas gêmeas, né?"); else { Sfx.Play("lose"); girl.Any("Sorrow", dn ? "Blackjack da banca... desculpa, viu?" : "Ai, essa doeu até em mim. Bora outra?", "A casa ganhou. Te pago um pão de queijo.", "Perder também rima. Com 'beber guaraná'."); }
        }
        yield return W(mine ? 2.1f : 1.3f); foreach (var p in place) foreach (var h in p.hands) { Collect(h); if (h.chips.den.Count > 0) h.chips.Clear(p.who == null ? Bank : p.spot * 1.6f + Vector3.up * .1f); } Collect(dealer); yield return W(.7f);
    }
    IEnumerator Bust(Place p, Hand h) { h.res = "Estourou!"; h.col = Kit.Hex("ff9aa8"); h.done = true; if (p.who == null && Seated) Sfx.Play("lose", .6f); yield return W(.55f); h.chips.Clear(RackAt); }
    Hand NewHand(Place p, int b) { var h = new Hand { bet = b, yaw = p.yaw, at = p.who == null ? new Vector3(0, Y, .185f) : p.spot + Quaternion.Euler(0, p.yaw, 0) * new Vector3(0, 0, -.2f) }; p.hands.Add(h); return h; }
    static int Pick(params int[] a) { return a[Random.Range(0, a.Length)]; }
    void AddBet(int d) { if (!wait) return; if (bet.Value + Cards.Val[d] > Max) { Note("Limite da mesa: R$ 1.000"); Sfx.Play("error"); return; } if (bet.Value + Cards.Val[d] > Game.I.money) { Note("Você não tem tudo isso na carteira"); Sfx.Play("error"); return; } bet.Add(d, BankAt(d) + Vector3.up * .05f); }

    // ---------- sitting down ----------
    protected override void OnSit() { sway = 15; girl.Any("Joy", "Boa noite! Senta, a noite é uma criança e as cartas também.", "Você voltou! Guardei a melhor cadeira.", "Vinte e um... a idade em que larguei a poesia. Mentira, nunca larguei."); }
    protected override void OnLeave() { act = 2; if (wait && bet.Value > 0) bet.Clear(Bank); }
    protected override void View()
    {
        bool cards = !wait && place[1].hands.Count > 0 && noteT < Time.time; eye = tr.TransformPoint(new Vector3(0, 1.62f, 1.22f)); look = tr.TransformPoint(cards ? new Vector3(0, .93f, -.02f) : new Vector3(0, 1.08f, -.4f)); fov = cards ? 41 : 50;
    }
    void Update()
    {
        if (!Seated || Game.I.paused) return; if (wait)
        {
            for (int i = 0; i < 6; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) AddBet(i); if (Input.GetKeyDown(KeyCode.R)) Repeat(); if (Input.GetKeyDown(KeyCode.Space) && bet.Value > 0) deal = true;
            if (Input.GetMouseButtonDown(1) && bet.Value > 0) bet.Pop(Bank); Vector3 p; if (Click() && MouseOn(tr, Y + .03f, out p)) { for (int i = 0; i < 6; i++) if (Flat(p, BankAt(i)) < .05f) { AddBet(i); return; } if (Flat(p, place[1].spot) < .09f && bet.Value > 0) bet.Pop(Bank); }
        }
        else if (turn)
        {
            for (int i = 1; i <= 4; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i)) act = i; if (Input.GetMouseButtonDown(1)) act = 2; Vector3 p; if (act == 0 && Mine != null && Click() && MouseOn(tr, Y, out p)) { if (Mathf.Abs(p.x - Mine.at.x) < .16f && Mathf.Abs(p.z - Mine.at.z) < .09f) act = 1; else if (Flat(p, Mine.chips.pos) < .08f && CanDouble) act = 3; }
        }
    }
    static float Flat(Vector3 a, Vector3 b) { a.y = b.y; return Vector3.Distance(a, b); }
    void Repeat() { if (!wait || lastBet == 0 || bet.Value > 0) return; if (lastBet > Game.I.money) { Note("Você não tem tudo isso na carteira"); return; } bet.Add(lastBet, Bank, true); }
    void LateUpdate() { SeatCam(); }
    protected override void Overlay()
    {
        Bubble(girl.Head, girl.name, girl.Now); foreach (var p in place) if (p.who != null && p.who.girl && p.who.Now != null) { bool f; var u = ToUi(p.who.Head - Vector3.up * .3f, out f); if (f && u.x > 100 && u.x < 1820) Tag(p.who.Head - Vector3.up * .3f, p.who.Now, 20); }
        if (dealer.c.Count > 0 && !wait) { int v = hole ? Value(dealer.c) : Value(dealer.c.GetRange(0, 1)); Tag(tr.TransformPoint(CardAt(dealer, 0) + new Vector3(.105f, 0, 0)), v + (hole ? "" : " + ?"), 24); }
        foreach (var p in place) foreach (var h in p.hands)
            {
                if (h.c.Count == 0 || h.obj.Count == 0) continue; bool me = p.who == null; string v = Value(h.c) + ""; if (h.res == null && Soft(h.c) && Value(h.c) < 21) v = (Value(h.c) - 10) + "/" + v; var e = Quaternion.Euler(0, h.yaw, 0) * new Vector3(.1f, 0, me ? 0 : -.09f); bool now = turn && h == Mine;
                Tag(tr.TransformPoint(CardAt(h, 0) + e), v, me ? 28 : 19, now ? Kit.Hex("3a1030") : (Color?)null, now ? UI.Yellow : (Color?)null); if (h.res != null) Tag(tr.TransformPoint(h.at), h.res, me ? 32 : 19, Kit.Hex("2a1026"), h.col, me ? -4 : 0); if (me && h.chips.den.Count > 0) Tag(tr.TransformPoint(h.chips.pos + new Vector3(-.09f, 0, .02f)), "R$ " + h.bet, 21, UI.Yellow);
            }
        if (note != null && Time.time < noteT) PillAt(new Rect(960 - TextW(note, 34) / 2 - 34, 918, TextW(note, 34) + 68, 62), note, 34, Ink, note[0] == '+' ? UI.Green : UI.Yellow);
        if (wait)
        {
            Vector3 m; int hot = -1; if (MouseOn(tr, Y + .03f, out m)) for (int i = 0; i < 6; i++) if (Flat(m, BankAt(i)) < .05f) hot = i; for (int i = 0; i < 6; i++) if (i == hot) Tag(tr.TransformPoint(BankAt(i) + Vector3.up * .08f), "R$ " + Cards.Val[i], 24, UI.Yellow, null, -14);
            if (bet.Value > 0) Tag(tr.TransformPoint(bet.pos + new Vector3(-.1f, 0, .0f)), "R$ " + bet.Value, 25, UI.Yellow); else Tag(tr.TransformPoint(bet.pos), "sua aposta", 19);
            Hint("Clique nas fichas para apostar"); if (bet.Value == 0 && lastBet > 0) Hint("[R] Repetir R$ " + lastBet, Repeat); if (bet.Value > 0) { Hint("[Botão direito] Tirar", () => bet.Pop(Bank)); Hint("[Espaço] Dar as cartas", () => deal = true, true); }
        }
        else if (turn) { Hint("[1] Pedir", () => act = 1, true); Hint("[2] Parar", () => act = 2, true); if (CanDouble) Hint("[3] Dobrar", () => act = 3); if (CanSplit) Hint("[4] Dividir", () => act = 4); }
        else if (place[1].hands.Count == 0) Hint("A Luna está terminando a rodada. A próxima é sua!"); Hint("[E] Sair", Leave);
    }
}
