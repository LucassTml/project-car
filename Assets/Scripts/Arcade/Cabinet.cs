using System;
using System.Collections.Generic;
using UnityEngine;

/// What the player (or the demo bot) presses this step.
public struct Inp { public bool l, r, u, d, a, b, lD, rD, uD, dD, aD, bD; }

/// One arcade game: fixed 60 Hz steps, drawn into a Px. Runs by itself as a demo when nobody plays.
public abstract class MiniGame
{
    public Px p; public Cabinet cab; public float t; public int score; public bool over, demo; protected System.Random rnd = new System.Random(); protected float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); } protected int Ri(int a, int b) { return rnd.Next(a, b); }
    public abstract string Id { get; } public abstract string Title { get; } public abstract string Keys { get; } public virtual int Price { get { return 2; } } public virtual string Music { get { return Id; } } public virtual int TicketScale { get { return 400; } }
    public virtual bool Portrait { get { return false; } }
    public abstract void Begin(); public abstract void Step(float dt, Inp i); public abstract void Render(); public abstract Inp Bot();
    protected void S(string n, float v = 1) { if (!demo) ArcSound.Play(cab.fx, n, v); }
    protected static readonly Color32 White = new Color32(255, 255, 255, 255), Yellow = Px.C("ffd84a"), Pink = Px.C("ff5fa8"), Cyan = Px.C("6fe8ff"), Green = Px.C("6af08a"), Red = Px.C("ff4a5a"), Dark = Px.C("180c24");
    protected class Pop { public string s; public float x, y, t; public Color32 c; } protected readonly List<Pop> pops = new List<Pop>(); protected void Pop_(string s, float x, float y, Color32 c) { pops.Add(new Pop { s = s, x = x, y = y, c = c }); }
    protected void Pops(float dt) { for (int i = 0; i < pops.Count; i++) { pops[i].t += dt; pops[i].y -= dt * 26; if (pops[i].t > .9f) pops.RemoveAt(i--); } } protected void DrawPops() { foreach (var q in pops) p.Text(q.s, q.x, q.y, q.c, 0, 1); }
    /// Press helper for bots: a fresh press this step.
    protected static Inp Press(bool l = false, bool r = false, bool u = false, bool d = false, bool a = false, bool b = false) { return new Inp { l = l, r = r, u = u, d = d, a = a, b = b, lD = l, rD = r, uD = u, dD = d, aD = a, bD = b }; }
}

/// Tickets, prizes and high-score tables (saved).
public static class ArcadeSave
{
    [Serializable] public class Hs { public string game, name; public int score; } [Serializable] class Data { public int tickets; public List<Hs> hs = new List<Hs>(); public List<string> prizes = new List<string>(); public int gasha; }
    static Data d = new Data(); public static int Tickets { get { return d.tickets; } } public static event Action Changed; public static int Gasha { get { return d.gasha; } set { d.gasha = value; } }
    public static void Reg() { SaveGame.Register("arcade", () => JsonUtility.ToJson(d), j => { d = string.IsNullOrEmpty(j) ? new Data() : JsonUtility.FromJson<Data>(j) ?? new Data(); if (Changed != null) Changed(); }); }
    public static void AddTickets(int n) { d.tickets = Mathf.Max(0, d.tickets + n); if (n > 0) StoryBus.Fire("arcade_tickets", n); if (Changed != null) Changed(); }
    public static bool Has(string prize) { return d.prizes.Contains(prize); } public static void Give(string prize) { if (!Has(prize)) d.prizes.Add(prize); if (Changed != null) Changed(); }
    static readonly string[] names = { "MALU", "NINA", "RAFA", "KENJI", "DUDA", "BIA" };
    public static List<Hs> Table(string game, int scale) { var l = d.hs.FindAll(h => h.game == game); if (l.Count == 0) { for (int i = 0; i < 6; i++) { var h = new Hs { game = game, name = names[i], score = scale * new[] { 40, 28, 20, 13, 8, 4 }[i] }; d.hs.Add(h); l.Add(h); } } l.Sort((a, b) => b.score - a.score); return l; }
    /// Returns the place 1..6, or 0 when the score did not make the table.
    public static int Submit(string game, int scale, int score) { var l = Table(game, scale); int k = l.FindIndex(h => score > h.score); if (k < 0 || score <= 0) return 0; d.hs.Remove(l[l.Count - 1]); d.hs.Add(new Hs { game = game, name = "HANA", score = score }); return k + 1; }
}

/// A playable arcade machine. The game is drawn on the real monitor; the camera leans in.
[DefaultExecutionOrder(200)]
public class Cabinet : Seat, IEscape
{
    public static readonly List<Cabinet> All = new List<Cabinet>(); public static bool Bot; static Near near;
    public MiniGame g; public AudioSource fx, music; public Vector3 sc; public Quaternion sq; public Vector2 size; Transform tr; float acc, stT, dim; int st, idx, rank, won; bool close = true, paused; Px p; List<ArcadeSave.Hs> table; Material mat; // st: 0 title 1 table 2 demo 3 countdown 4 play 5 game over
    public Action<Inp> onInput; public string blockedText;

    /// sc = screen centre, tilt = degrees the screen leans back, both local to 'at'.
    public static Cabinet Build(Transform parent, Vector3 at, float yaw, MiniGame game, Vector3 sc, float tilt, Vector2 size, Vector3 hitSize, float hitZ = 0)
    {
        var d = Kit.Node(parent, at, "arcade_" + game.Id, new Vector3(0, yaw, 0)); var c = d.AddComponent<Cabinet>(); c.tr = d.transform; c.g = game; c.idx = All.Count; All.Add(c); c.sc = sc; c.size = size; c.p = game.Portrait ? new Px(240, 320) : new Px(320, 240); game.p = c.p; game.cab = c; game.demo = true; c.sq = Quaternion.Euler(tilt, 180, 0);
        c.mat = new Material(Kit.Sh("PxCrt")); c.mat.mainTexture = c.p.tex; c.mat.SetVector("_Lines", new Vector4(c.p.W, c.p.H)); var q = Kit.Card(d.transform, sc, size, c.mat, null, "screen"); q.transform.localRotation = c.sq; q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        c.fx = Snd(d.transform, sc); c.music = Snd(d.transform, sc); c.music.loop = true; Art.Hit(d.transform, new Vector3(0, .95f, hitZ), hitSize, () => "[E] Jogar " + game.Title, _ => c.Sit()); c.stT = c.idx * 1.7f; game.Begin(); return c;
    }
    static AudioSource Snd(Transform t, Vector3 at) { var a = Kit.Node(t, at, "snd").AddComponent<AudioSource>(); a.spatialBlend = .85f; a.minDistance = 1.2f; a.maxDistance = 16; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; a.playOnAwake = false; a.volume = .75f; return a; }
    public static void SetNear(Near n) { near = n; }

    Inp Keys()
    {
        Func<KeyCode, KeyCode, bool> H = (a, b) => Input.GetKey(a) || Input.GetKey(b), D = (a, b) => Input.GetKeyDown(a) || Input.GetKeyDown(b);
        return new Inp { l = H(KeyCode.LeftArrow, KeyCode.A), r = H(KeyCode.RightArrow, KeyCode.D), u = H(KeyCode.UpArrow, KeyCode.W), d = H(KeyCode.DownArrow, KeyCode.S), a = H(KeyCode.Space, KeyCode.Return), b = H(KeyCode.C, KeyCode.LeftShift), lD = D(KeyCode.LeftArrow, KeyCode.A), rD = D(KeyCode.RightArrow, KeyCode.D), uD = D(KeyCode.UpArrow, KeyCode.W), dD = D(KeyCode.DownArrow, KeyCode.S), aD = D(KeyCode.Space, KeyCode.Return), bD = D(KeyCode.C, KeyCode.LeftShift) };
    }
    Inp pend; static Inp Or(Inp a, Inp b) { b.lD |= a.lD; b.rD |= a.rD; b.uD |= a.uD; b.dD |= a.dD; b.aD |= a.aD; b.bD |= a.bD; return b; } static Inp Used(Inp a) { a.lD = a.rD = a.uD = a.dD = a.aD = a.bD = false; return a; }
    void Update()
    {
        if (Game.I.paused || near && !near.Is) { if (music.isPlaying && st < 3) music.Stop(); return; } float dt = Mathf.Min(Time.deltaTime, .05f);
        if (!Seated) { if ((Time.frameCount + idx) % 7 != 0) return; Attract(Mathf.Min(Time.deltaTime * 7, .16f)); p.Flush(); return; }
        if (st < 3) { stT += dt; var k = Keys(); if (Time.frameCount - sat > 3 && (k.aD || Bot && stT > .8f)) { Coin(); return; } Attract(dt); p.Flush(); return; }
        if (paused) return; pend = Or(pend, Keys());
        if (st == 3) { float o = stT; stT += dt; if (Mathf.Floor(o * 1.6f) != Mathf.Floor(stT * 1.6f) || o == 0) ArcSound.Play(fx, stT * 1.6f >= 3 ? "go" : "beep"); g.Render(); int n = 3 - (int)(stT * 1.6f); if (n > 0) p.Text(n + "", p.W / 2, p.H / 2 - 40, Px.C("ffd84a"), 2, 1); else { st = 4; pend = default(Inp); StartMusic(); } p.Flush(); return; }
        if (st == 4)
        {
            acc += dt; int guard = 0; while (acc >= 1 / 60f && guard++ < 4) { acc -= 1 / 60f; var i = Bot ? g.Bot() : pend; g.t += 1 / 60f; g.Step(1 / 60f, i); if (onInput != null) onInput(i); pend = Used(pend); if (g.over) { Finish(); break; } } g.Render(); if (st == 4) p.Flush(); return;
        }
        if (st == 5) { stT += dt; GameOver(); p.Flush(); if (stT > 1.1f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Bot && stT > 3)) Coin(); }
    }
    void StartMusic() { ArcSound.Song s; if (string.IsNullOrEmpty(g.Music) || !ArcSound.Songs.TryGetValue(g.Music, out s)) return; StartCoroutine(MusicWhenReady(s)); }
    System.Collections.IEnumerator MusicWhenReady(ArcSound.Song s) { while (!s.Ready) yield return null; if (st == 4) { music.clip = s.clip; music.volume = .42f; music.Play(); } }
    void Coin() { if (!Game.I.Pay(g.Price, "Fliperama: " + g.Title)) return; ArcSound.Play(fx, "coin"); g.demo = false; g.score = 0; g.over = false; g.t = 0; g.Begin(); st = 3; stT = 0; acc = 0; paused = false; }
    void Finish()
    {
        if (st != 4) return; st = 5; stT = 0; music.Stop(); g.demo = true; rank = ArcadeSave.Submit(g.Id, g.TicketScale, g.score); won = Mathf.Clamp(Mathf.RoundToInt(g.score / (float)g.TicketScale) + (rank == 1 ? 15 : rank > 0 ? 5 : 0), 1, 120); ArcadeSave.AddTickets(won); StoryBus.Fire("arcade:" + g.Id, g.score); if (rank == 1) StoryBus.Fire("arcade_record:" + g.Id, g.score); table = ArcadeSave.Table(g.Id, g.TicketScale); ArcSound.Play(fx, rank > 0 ? "level" : "beep");
    }
    void GameOver()
    {
        g.Render(); int cx = p.W / 2, y = p.H / 2 - 92; p.Rect(cx - 104, y, 208, 184, new Color32(20, 8, 32, 226)); p.Frame(cx - 104, y, 208, 184, Px.C("ff5fa8")); p.Text("FIM DE JOGO", cx, y + 6, Px.C("ffd84a"), 1, 1); p.Text(g.score.ToString("N0", Ptbr), cx, y + 34, Color.white, 1, 1);
        for (int i = 0; i < table.Count && i < 5; i++) { bool me = rank == i + 1; var c = me && Mathf.Repeat(stT * 3, 1) < .6f ? Px.C("ffd84a") : Px.C("d8c8e8"); p.Text((i + 1) + "º", cx - 88, y + 66 + i * 14, c); p.Text(table[i].name, cx - 62, y + 66 + i * 14, c); p.Text(table[i].score.ToString("N0", Ptbr), cx + 88, y + 66 + i * 14, c, 0, 2); }
        p.Draw("ticket", cx - 46, y + 142); p.Text("+" + won + " tíquetes", cx - 18, y + 142, Px.C("ff9fd0")); if (Mathf.Repeat(stT, 1) < .65f && stT > 1) p.Text("ESPAÇO: jogar de novo", cx, y + 164, Color.white, 0, 1);
    }
    static readonly System.Globalization.CultureInfo Ptbr = new System.Globalization.CultureInfo("pt-BR");
    void Attract(float dt)
    {
        if (!Seated) stT += dt; float len = st == 0 ? 5 : st == 1 ? 5 : 12; if (stT > len) { st = (st + 1) % 3; if (st > 2) st = 0; stT = 0; if (st == 2 || st == 0) { g.score = 0; g.over = false; g.t = 0; g.demo = true; g.Begin(); } } if (st > 2) st = 0;
        if (st != 1) { int n = Mathf.Clamp(Mathf.RoundToInt(dt * 60), 1, 10); for (int i = 0; i < n && !g.over; i++) { g.t += 1 / 60f; g.Step(1 / 60f, g.Bot()); } if (g.over) { g.over = false; g.score = 0; g.Begin(); } } g.Render(); int cx = p.W / 2; bool bl = Mathf.Repeat(Time.time, 1) < .6f;
        if (st == 0) { int y = p.H / 2 - 62; p.Rect(0, y, p.W, 74, new Color32(20, 8, 32, 200)); p.Rect(0, y, p.W, 2, Px.C("ff5fa8")); p.Rect(0, y + 72, p.W, 2, Px.C("ff5fa8")); string a = g.Title.ToUpper(); int sp = a.Length > 14 ? a.LastIndexOf(' ', Mathf.Min(a.Length - 1, 15)) : -1; if (sp < 0) p.Text(a, cx, y + 22, Px.C("ffd84a"), 1, 1); else { p.Text(a.Substring(0, sp), cx, y + 8, Px.C("ffd84a"), 1, 1); p.Text(a.Substring(sp + 1), cx, y + 36, Px.C("ffd84a"), 1, 1); } }
        if (st == 1) { p.Rect(0, 0, p.W, p.H, new Color32(20, 8, 40, 215)); p.Text("RECORDES", cx, 24, Px.C("6fe8ff"), 1, 1); var l = ArcadeSave.Table(g.Id, g.TicketScale); for (int i = 0; i < l.Count && i < 6; i++) { float x = Mathf.Max(0, 60 - stT * 240 + i * 30); p.Text((i + 1) + "º  " + l[i].name, cx - 80 + x, 66 + i * 20, i == 0 ? Px.C("ffd84a") : (Color32)Color.white); p.Text(l[i].score.ToString("N0", Ptbr), cx + 80 + x, 66 + i * 20, i == 0 ? Px.C("ffd84a") : (Color32)Color.white, 0, 2); } }
        if (bl) p.Text(Seated ? "APERTE ESPAÇO  •  R$ " + g.Price : "INSIRA UMA FICHA", cx, p.H - 26, Color.white, 0, 1);
    }

    // ---------- seat ----------
    int sat; protected override void OnSit() { sway = 0; sat = Time.frameCount; if (st > 2) st = 0; stT = 0; paused = false; ArcSound.Song s; if (!string.IsNullOrEmpty(g.Music) && ArcSound.Songs.TryGetValue(g.Music, out s)) s.Prepare(); }
    protected override void OnLeave() { if (st == 4) Finish(); music.Stop(); st = 0; stT = 0; paused = false; g.demo = true; g.over = false; g.Begin(); if (onInput != null) onInput(default(Inp)); }
    public bool OnEscape() { if (st == 4 || st == 3) { paused = !paused; if (paused) music.Pause(); else music.UnPause(); return true; } return false; }
    protected override bool LeaveKey { get { return Input.GetKeyDown(KeyCode.E); } }
    protected override void View()
    {
        if (Input.GetKeyDown(KeyCode.Z) && Seated) close = !close; fov = 40; var c = tr.TransformPoint(sc); var nrm = tr.rotation * sq * Vector3.back; float h = Mathf.Max(size.y, size.x / Mathf.Max(1.2f, Game.I.player.cam.aspect)) / (close ? .90f : .46f); float d = h * .5f / Mathf.Tan(fov * .5f * Mathf.Deg2Rad); eye = c + nrm * d + (close ? Vector3.zero : Vector3.up * .10f); look = c + (close ? Vector3.zero : Vector3.down * .06f);
    }
    void LateUpdate() { SeatCam(); }
    protected override bool Money { get { return st != 4; } }
    protected override void Overlay()
    {
        if (st != 4 || paused) { string s = ArcadeSave.Tickets + " tíquetes"; float w = TextW(s, 26) + 48; PillAt(new Rect(1892 - w, 88, w, 48), s, 26, Ink, Kit.Hex("ff9fd0")); }
        if (paused)
        {
            UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.08f, .02f, .1f, .55f)); var r = new Rect(710, 330, 500, 400); UI.Panel(r); UI.T(new Rect(r.x, r.y + 26, r.width, 54), "Jogo pausado", UI.H2, 34, TextAnchor.MiddleCenter); if (UI.Button(new Rect(r.x + 50, r.y + 104, 400, 72), "Continuar", true, true, "play_arrow")) OnEscape(); if (UI.Button(new Rect(r.x + 50, r.y + 190, 400, 72), "Começar de novo", false, true, "restart_alt")) { music.Stop(); Coin(); } if (UI.Button(new Rect(r.x + 50, r.y + 276, 400, 72), "Sair da máquina", false, true, "logout")) Leave(); return;
        }
        if (st == 3 || st == 4) { if (st == 3 || g.t < 5) Hint(g.Keys); Hint("[Esc] Pausa", () => OnEscape()); Hint("[E] Sair", Leave); return; } Hint(g.Keys); if (st < 3) Hint("[Espaço] Jogar  •  R$ " + g.Price, Coin, true); if (st == 5 && stT > 1.1f) Hint("[Espaço] De novo  •  R$ " + g.Price, Coin, true); Hint(close ? "[Z] Afastar" : "[Z] Aproximar", () => close = !close); Hint("[E] Sair", Leave);
    }
}
