using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// Shared part of the upstairs games: bets with real chips on spots, one paid round at a time, rules sheet, payout, bot.
/// Money: Take() before the round, Settle() exactly once at the end. If the room is switched off in between, OnDisable gives the open bet back.
[DefaultExecutionOrder(200)]
public abstract class TableGame : Seat
{
    public class Spot { public string name, pay; public Vector3 at; public float hx, hz; public ChipStack chips; public int last; }
    public static readonly List<TableGame> All = new List<TableGame>(); /// The bot plays without sitting down and without waiting.
    public static bool Bot;
    public string id, title, rules; protected Transform tr; protected Talker dealer; protected readonly List<Spot> spots = new List<Spot>(); protected int den = 1, hover = -1, betIx = 1; protected bool busy; protected float risk; public int rounds; public double taken, given;
    protected string note; protected float noteT; bool sheet; protected Vector3 eyeL = new Vector3(0, 1.62f, 1.25f), lookL = new Vector3(0, .95f, -.05f); protected float fovL = 50, planeY = T; public const float T = .9095f; protected Vector3 rack = new Vector3(0, T, -.36f), home = new Vector3(0, T, .75f); protected readonly List<Transform> cards = new List<Transform>();
    /// Exact or simulated long-run return per R$ 1 staked.
    public abstract double Rtp();
    protected abstract IEnumerator Round();
    protected virtual int Max { get { return 1000; } } protected virtual int[] Bets { get { return null; } } protected int Bet { get { return Bets[betIx]; } } protected virtual int Stake { get { return Bets != null ? Bet : Total; } } protected virtual string GoText { get { return "[Espaço] Jogar"; } }
    public bool Busy { get { return busy; } }

    // ---------- building ----------
    protected static T_ Make<T_>(Transform stat, Transform dyn, Vector3 at, float yaw, string id, string title, string rules, out Transform s, out Transform d) where T_ : TableGame
    {
        s = Kit.Node(stat, at, id, new Vector3(0, yaw, 0)).transform; d = Kit.Node(dyn, at, id, new Vector3(0, yaw, 0)).transform; var m = d.gameObject.AddComponent<T_>(); m.tr = d; m.id = id; m.title = title; m.rules = rules; All.Add(m); return m;
    }
    protected void Prompt(Vector3 c, Vector3 size, float range = 3) { Art.Hit(tr, c, size, () => "[E] Jogar: " + title + Also, _ => Sit(), range); }
    /// Second line of the prompt and extra buttons for tables with a second game.
    protected virtual string Also { get { return ""; } } protected virtual void Extras() { }
    protected void Staff(string girl, string name, Vector3 at, float yaw = 0, Pose pose = Pose.Deal) { dealer = new Talker(girl, name); dealer.girl = Girl.Spawn(girl, tr, at, yaw, pose); }
    /// Half-round card table with a plain felt.
    protected static void HalfTable(Transform s, Color felt, string print)
    {
        Kit.Model("Models/fun/bj_table", s, Vector3.zero); var v = new List<Vector3> { new Vector3(0, 0, -.1f) }; var uv = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i <= 40; i++) { float a = i * Mathf.PI / 40; v.Add(new Vector3(Mathf.Cos(a) * 1.255f, 0, -.44f + Mathf.Sin(a) * 1.075f)); if (i > 0) t.AddRange(new[] { 0, i + 1, i }); } t.AddRange(new[] { 0, 1, 41 }); foreach (var p in v) uv.Add(new Vector2(p.x, p.z) * 3);
        var m = Kit.Make(v, t, uv); if (m.normals[0].y < 0) { t.Reverse(); m = Kit.Make(v, t, uv); } Kit.MeshObj(s, m, Cloth(felt), new Vector3(0, T, 0)); Print(s, new Vector3(0, T + .001f, -.22f), print, .055f, Art.GoldC); foreach (float a in new[] { -62f, -21f, 21f, 62f }) { if (Mathf.Abs(a) < 30) continue; var o = Quaternion.Euler(0, a, 0) * Vector3.forward; Kit.Model("Models/fun/stool", s, new Vector3(o.x * 1.5f, 0, -.4f + o.z * 1.42f), a); }
    }
    static readonly Dictionary<Color, Material> cloth = new Dictionary<Color, Material>();
    protected static Material Cloth(Color c) { Material m; if (cloth.TryGetValue(c, out m) && m) return m; return cloth[c] = Kit.TexMat(Kit.Tex("cas_cloth", 128, 128, (u, v) => Color.white * (.86f + .14f * Mathf.PerlinNoise(u * 60, v * 60)) + new Color(0, 0, 0, 1)), .05f, null, c); }
    /// Text lying on the table, read by the player on the +Z side.
    protected static TextMesh Print(Transform p, Vector3 at, string s, float size, Color c) { return Kit.Text(p, at, s, size, c, new Vector3(90, 180, 0)); }
    /// A betting field with a brass outline.
    protected Spot Field(Transform s, string name, string pay, Vector3 at, float hx, float hz, Color? fill = null)
    {
        var g = Art.Gold; const float w = .006f; foreach (int q in new[] { -1, 1 }) { Kit.Box(s, at + new Vector3(q * hx, .001f, 0), new Vector3(w, .012f, hz * 2 + w), g, false); Kit.Box(s, at + new Vector3(0, .001f, q * hz), new Vector3(hx * 2 - w, .012f, w), g, false); } if (fill.HasValue) Kit.Box(s, at, new Vector3(hx * 2 - w, .010f, hz * 2 - w), Kit.Mat(fill.Value, .1f), false); float y = fill.HasValue ? .0065f : .0015f;
        Print(s, at + new Vector3(0, y, -hz * .48f), name, Mathf.Min(hz * .42f, hx * 2.6f / Mathf.Max(4, name.Length)), UI.Cream); Print(s, at + new Vector3(0, y, hz * .62f), pay, hz * .34f, Art.GoldC); var f = new Spot { name = name, pay = pay, at = at, hx = hx, hz = hz, chips = new ChipStack(tr, at + new Vector3(0, y, hz * .05f)) }; spots.Add(f); return f;
    }
    protected Vector3 bank = new Vector3(0, T, .53f); protected virtual Vector3 BankAt(int i) { return bank + new Vector3(.375f - i * .15f, 0, i == 0 || i == 5 ? -.045f : i == 1 || i == 4 ? -.015f : 0); }
    protected void Piles() { for (int i = 0; i < 6; i++) Cards.Pile(tr, BankAt(i), i, 6); }
    /// Rules board on a stand next to the game.
    public static void Board(Transform s, Vector3 at, float yaw, string title, string rules)
    {
        var p = Kit.Node(s, at, "rules", new Vector3(0, yaw, 0)).transform; Kit.Cyl(p, new Vector3(0, .02f, 0), .2f, .04f, Art.Gold); Kit.Cyl(p, new Vector3(0, .55f, -.02f), .018f, 1.05f, Art.Gold); var b = Kit.Node(p, new Vector3(0, 1.3f, 0), "b", new Vector3(-12, 0, 0)).transform; Kit.Box(b, Vector3.zero, new Vector3(.74f, .66f, .03f), Art.Gold); Kit.Box(b, new Vector3(0, 0, .012f), new Vector3(.69f, .61f, .02f), Kit.Mat(Art.Cream, .2f), false); Art.Text(b, new Vector3(0, .24f, .0275f), title, .058f, Kit.Hex("8a1f55")); Art.Text(b, new Vector3(0, -.055f, .0275f), Wrap(rules, 38), .0245f, Art.Plum);
    }
    static string Wrap(string t, int n) { string o = ""; foreach (var line in t.Split('\n')) { int k = 0; foreach (var w in line.Split(' ')) { if (k + w.Length > n) { o += "\n"; k = 0; } o += (k > 0 ? " " : "") + w; k += w.Length + 1; } o += "\n"; } return o.TrimEnd(); }

    // ---------- money ----------
    protected int Total { get { int v = 0; foreach (var s in spots) v += s.chips.Value; return v; } }
    protected bool Take(float v) { if (!Casino.Take(v, title)) return false; risk += v; taken += v; return true; }
    /// Ends the paid part of a round: 'back' is everything the player gets.
    protected void Settle(float back, string text = null)
    {
        float staked = risk; risk = 0; if (back > 0) { Casino.Give(back, title); given += back; } float net = back - staked; string s = (text != null ? text + "  " : "") + (net > .004f ? "+" + Game.Brl(net) : net > -.004f ? "Aposta devolvida" : "-" + Game.Brl(-net)); if (Bot) return; Note(s, 3.2f); if (!Seated) Game.I.Say(title + ": " + s, net > 0 ? Art.GoldC : UI.Cream); if (net > .004f) { Sfx.Play(net >= staked * 8 ? "cash_big" : "win", .8f); StoryBus.Fire(id + "_win", net); } else if (net < -.004f) Sfx.Play("lose", .6f);
    }
    protected void Note(string s, float t = 2.5f) { note = s; noteT = Time.time + t; }
    /// Pays every spot with its multiplier (0 = lost, 1 = back, 2 = doubled) and moves the chips.
    protected IEnumerator PaySpots(Func<Spot, float> mult, string text = null)
    {
        float back = 0; foreach (var s in spots) { int v = s.chips.Value; if (v == 0) continue; float m = mult(s); back += v * m; if (Bot) continue; if (m <= 0) s.chips.Clear(rack); else if (m > 1) s.chips.Add(Mathf.Min(2500, Mathf.RoundToInt(v * (m - 1) / 5) * 5), rack, true); } Settle(back, text); yield return W(1.7f); foreach (var s in spots) if (Bot) s.chips.Drop(); else if (s.chips.den.Count > 0) s.chips.Clear(home); yield return W(.5f);
    }
    protected object W(float s) { return Bot ? null : new WaitForSeconds(s); }

    // ---------- life cycle ----------
    protected virtual bool Ready { get { return Bets != null || Total > 0; } }
    protected void Go()
    {
        if (busy || !isActiveAndEnabled) return; if (!Ready) { Note("Aposte primeiro: clique nas fichas e na mesa"); return; } if (!Take(Stake)) { Sfx.Play("error"); return; } foreach (var s in spots) s.last = s.chips.Value; busy = true; StartCoroutine(Run());
    }
    IEnumerator Run() { yield return Round(); if (risk > 0) { Debug.LogError(id + ": round ended with an open bet"); Settle(risk); } rounds++; busy = false; }
    protected virtual void OnDisable() { StopAllCoroutines(); if (risk > 0 && Game.I) { Casino.Give(risk, title + " (aposta devolvida)"); given += risk; risk = 0; } busy = false; if (!tr) return; foreach (var s in spots) s.chips.Drop(); foreach (var c in cards) if (c) Destroy(c.gameObject); cards.Clear(); Wipe(); }
    /// Back to the waiting state after an interruption.
    protected virtual void Wipe() { }
    protected override void OnSit() { sheet = rounds == 0; if (dealer != null) dealer.Any(false, "Joy", Hello); }
    protected virtual string[] Hello { get { return new[] { "Boa noite! Fica à vontade.", "Senta aí! A sorte tá de plantão.", "Oi! Já conhece as regras? Aperta [H]." }; } }
    protected override void OnLeave() { if (!busy) foreach (var s in spots) if (s.chips.Value > 0) s.chips.Clear(home); }
    protected override void View() { eye = tr.TransformPoint(eyeL); look = tr.TransformPoint(lookL); fov = fovL; }

    // ---------- input ----------
    protected void AddTo(Spot s, int d) { if (busy) return; int v = Cards.Val[d], tot = Total; if (tot + v > Max) { Note("Limite da mesa: " + Game.Brl(Max)); Sfx.Play("error"); return; } if (tot + v > Game.I.money) { Note("Você não tem tudo isso na carteira"); Sfx.Play("error"); return; } s.chips.Add(d, BankAt(d) + Vector3.up * .05f); }
    void Repeat() { if (busy || Total > 0) return; int v = 0; foreach (var s in spots) v += s.last; if (v == 0 || v > Game.I.money) return; foreach (var s in spots) if (s.last > 0) s.chips.Add(s.last, home, true); }
    protected virtual void Keys() { } protected virtual void BotBet() { if (spots.Count > 0) { int n = Random.Range(1, 4); for (int i = 0; i < n; i++) { var s = spots[Random.Range(0, spots.Count)]; int d = Random.Range(0, 5); if (Total + Cards.Val[d] <= Max) { s.chips.den.Add(d); } } } else betIx = Random.Range(0, Bets.Length); }
    public int botLeft; public void BotStart(int n) { botLeft = n; } public void TestRound() { sheet = false; BotBet(); Go(); } public float Open { get { return risk; } }
    protected virtual void Update()
    {
        if (botLeft > 0 && Bot && !busy) { botLeft--; BotBet(); Go(); } if (!Seated || Game.I.paused) return; if (Input.GetKeyDown(KeyCode.H)) sheet = !sheet; if (sheet && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))) { sheet = false; return; } Keys(); if (busy) { hover = -1; return; } if (Input.GetKeyDown(KeyCode.Space)) Go();
        if (Bets != null) { if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Step(-1); if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Step(1); return; }
        for (int i = 0; i < 6; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { den = i; Sfx.Play("chips", .5f); } if (Input.GetKeyDown(KeyCode.R)) Repeat(); hover = -1; Vector3 m; if (!MouseOn(tr, planeY + .008f, out m)) return; int b = -1; for (int i = 0; i < 6; i++) { var q = BankAt(i); if (new Vector2(m.x - q.x, m.z - q.z).magnitude < .05f) b = i; } for (int i = 0; i < spots.Count; i++) if (Mathf.Abs(m.x - spots[i].at.x) < spots[i].hx && Mathf.Abs(m.z - spots[i].at.z) < spots[i].hz) hover = i;
        if (Click()) { if (b >= 0) { den = b; Sfx.Play("chips", .6f); } else if (hover >= 0) AddTo(spots[hover], den); } if (Click(1) && hover >= 0 && spots[hover].chips.Value > 0) spots[hover].chips.Pop(home);
    }
    protected void Step(int d) { if (busy) return; betIx = Mathf.Clamp(betIx + d, 0, Bets.Length - 1); Sfx.Play("tick"); BetChanged(); } protected virtual void BetChanged() { }
    protected virtual void LateUpdate() { SeatCam(); }

    // ---------- overlay ----------
    protected virtual void Extra() { }
    protected override void Overlay()
    {
        if (dealer != null) Bubble(dealer.Head, dealer.name, dealer.Now); foreach (var s in spots) if (s.chips.Value > 0) Tag(tr.TransformPoint(s.chips.pos + new Vector3(0, 0, s.hz * .3f)), "R$ " + s.chips.Value, 19, UI.Yellow, null, 14); if (hover >= 0) Tag(tr.TransformPoint(spots[hover].at), spots[hover].name + "  •  " + spots[hover].pay, 20, null, null, -38); if (spots.Count > 0 && !busy) Tag(tr.TransformPoint(BankAt(den) + Vector3.up * .05f), "R$ " + Cards.Val[den], 20, UI.Yellow, null, -16); Extra();
        if (note != null && Time.time < noteT) { float w = TextW(note, 34) + 68; PillAt(new Rect(960 - w / 2, 918, w, 62), note, 34, Ink, note.Contains("+R$") ? UI.Green : UI.Yellow); }
        if (sheet) { const int fs = 25; var st = Art.St(fs, false, TextAnchor.UpperLeft); string w = Wrap(Lang.T(rules), 62); var c = new GUIContent(w); var z = st.CalcSize(c); var r = new Rect(960 - z.x / 2 - 40, 500 - z.y / 2 - 60, z.x + 80, z.y + 130); Round(r, new Color(1, .96f, .98f, .96f)); UI.Text(new Rect(r.x, r.y + 16, r.width, 50), title, Art.St(36), Kit.Hex("b02a72")); UI.Text(new Rect(r.x + 40, r.y + 78, z.x + 4, z.y + 4), w, st, Kit.Hex("3a1c3c")); }
        if (!busy) { if (Bets != null) Hint("[A] [D] Aposta: R$ " + Bet, () => Step(betIx == Bets.Length - 1 ? -betIx : 1)); else { Hint("[1-6] Ficha  •  clique para apostar"); if (Total == 0) { foreach (var s in spots) if (s.last > 0) { Hint("[R] Repetir", Repeat); break; } } else Hint("[Botão direito] Tirar"); } if (Ready) Hint(GoText + (Bets == null ? "  (R$ " + Total + ")" : ""), Go, true); } if (!busy) Extras(); Hint(sheet ? "[H] Fechar regras" : "[H] Regras", () => sheet = !sheet); Hint("[E] Sair", Leave);
    }

    // ---------- cards ----------
    protected static readonly Quaternion Flat = Quaternion.identity, FaceDown = Quaternion.Euler(0, 0, 180);
    protected Transform Lay(int c, Vector3 to, bool up = true, float yaw = 0) { var t = Cards.Make(c, tr, new Vector3(-.95f, T + .04f, -.2f), Quaternion.Euler(0, 28, 180)); cards.Add(t); var q = Quaternion.Euler(0, yaw, up ? 0 : 180); if (Bot) { t.localPosition = to; t.localRotation = q; } else { Tw.Move(t, to, q, .42f, .07f); Sfx.At("card", tr.TransformPoint(to), 1, Random.Range(.92f, 1.08f)); } return t; }
    protected void Flip(Transform t) { if (Bot || !t) return; Tw.Move(t, t.localPosition, Flat, .36f, .1f); Sfx.At("card", t.position, .9f, 1.1f); }
    protected void Sweep_() { float d = 0; foreach (var c in cards) { var q = c; if (Bot) Destroy(q.gameObject); else { Tw.Move(q, new Vector3(.95f, T + .02f, -.2f), FaceDown, .4f, .06f, d, () => { if (q) Destroy(q.gameObject); }); d += .025f; } } cards.Clear(); }
}

/// Several decks, shuffled.
public class Shoe
{
    readonly List<int> l = new List<int>(); readonly int decks, cut; public Shoe(int decks, int cut) { this.decks = decks; this.cut = cut; }
    /// Call between rounds.
    public bool Check() { if (l.Count > cut) return false; l.Clear(); for (int i = 0; i < decks * 52; i++) l.Add(i % 52); for (int i = l.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1), x = l[i]; l[i] = l[j]; l[j] = x; } return true; }
    public int Draw() { if (l.Count == 0) Check(); int c = l[l.Count - 1]; l.RemoveAt(l.Count - 1); return c; }
}

/// Poker hands. Card c: rank c % 13 (0 = ace), suit c / 13. Categories: 0 high card, 1 pair, 2 two pairs, 3 three, 4 straight, 5 flush, 6 full house, 7 four, 8 straight flush, 9 royal.
public static class Poker
{
    public static readonly string[] Names = { "Carta alta", "Par", "Dois pares", "Trinca", "Sequência", "Flush", "Full house", "Quadra", "Straight flush", "Royal flush" }; static readonly int[] cnt = new int[15];
    /// Bigger is better; category = result >> 20.
    public static int Five(int a, int b, int c, int d, int e)
    {
        bool fl = a / 13 == b / 13 && b / 13 == c / 13 && c / 13 == d / 13 && d / 13 == e / 13; Array.Clear(cnt, 0, 15); int mask = 0; for (int i = 0; i < 5; i++) { int k = i == 0 ? a : i == 1 ? b : i == 2 ? c : i == 3 ? d : e, r = k % 13; r = r == 0 ? 14 : r + 1; cnt[r]++; mask |= 1 << r; }
        int st = 0; for (int h = 14; h >= 6; h--) if ((mask >> (h - 4) & 31) == 31) { st = h; break; } if (st == 0 && (mask & 0x403C) == 0x403C) st = 5; if (fl && st > 0) return (st == 14 ? 9 : 8) << 20 | st;
        int four = 0, three = 0, p1 = 0, p2 = 0, rest = 0, n = 0; for (int r = 14; r >= 2; r--) { if (cnt[r] == 4) four = r; else if (cnt[r] == 3) three = r; else if (cnt[r] == 2) { if (p1 == 0) p1 = r; else p2 = r; } else if (cnt[r] == 1) { rest = rest << 4 | r; n++; } }
        if (four > 0) return 7 << 20 | four << 4 | rest; if (three > 0 && p1 > 0) return 6 << 20 | three << 4 | p1; if (fl) return 5 << 20 | rest; if (st > 0) return 4 << 20 | st; if (three > 0) return 3 << 20 | three << 8 | rest; if (p2 > 0) return 2 << 20 | p1 << 8 | p2 << 4 | rest; if (p1 > 0) return 1 << 20 | p1 << 12 | rest; return rest;
    }
    public static int Best(IList<int> c) { int n = c.Count, best = -1; for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int d = b + 1; d < n; d++) for (int e = d + 1; e < n; e++) for (int f = e + 1; f < n; f++) best = Mathf.Max(best, Five(c[a], c[b], c[d], c[e], c[f])); return best; }
    public static int PairRank(int score) { return score >> 20 == 1 ? score >> 12 & 15 : 0; }
}
