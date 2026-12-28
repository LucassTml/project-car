using System.Collections.Generic;
using UnityEngine;

/// Every adjustment is a small job of its own: a timing light for the ignition, the ear for the carburettor, a pry bar for the belt, two marks for the camshaft. Nothing says "right": what one sees and hears does.
public abstract class TunePanel : IPanel
{
    protected readonly Motor m; protected readonly Slot s; readonly float t0 = Time.unscaledTime; AudioSource snd; string loop; protected Vector2 last; protected string grab; protected static readonly Rect R = new Rect(240, 70, 1440, 940); protected float dt; int frame; protected bool rep;
    protected TunePanel(Motor mo, Slot sl) { m = mo; s = sl; }
    public static TunePanel For(Motor m, Slot s) { string f = s.def.fam; return f == "distributor" ? new IgnitionPanel(m, s) : f == "carb" ? new CarbPanel(m, s) : f == "vbelt" ? (TunePanel)new BeltPanel(m, s) : new CamPanel(m, s); }
    public virtual void OnClose() { if (snd) Object.Destroy(snd.gameObject); snd = null; }
    protected abstract string Title { get; } protected abstract string Page { get; } protected abstract string[] Steps { get; } protected virtual string Blocked { get { return null; } } protected abstract void Scene(Event e); protected virtual bool CanLeave { get { return true; } }
    public void Draw()
    {
        if (s != null && !s.part) { Game.I.Close(); return; } var e = Event.current; rep = e.type == EventType.Repaint; dt = 0; if (rep && Time.frameCount != frame) { frame = Time.frameCount; dt = Mathf.Min(.05f, Time.unscaledDeltaTime); } float k = UI.Pop(t0); UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.05f, .03f, .07f, .62f * k)); GUI.color = new Color(1, 1, 1, k); UI.Panel(R); UI.Icon(new Rect(R.x + 30, R.y + 22, 56, 56), "tune", UI.Yellow, 40); UI.T(new Rect(R.x + 98, R.y + 22, 900, 56), Title, UI.H2, 38, TextAnchor.MiddleLeft); if (UI.Close(R) && Leave()) return;
        if (e.type == EventType.MouseUp && e.button == 0) grab = null; { var bg = new Rect(R.x + 22, R.y + 92, R.width - 44, R.height - 272); UI.Chip(bg, Kit.Hex("565b67"), 14); UI.Img(new Rect(bg.x, bg.y, bg.width, bg.height), "soft", new Color(1, 1, 1, .10f)); } Scene(e); last = e.mousePosition; var w = Blocked; if (w != null) { UI.Chip(new Rect(R.center.x - 460, R.yMax - 236, 920, 48), new Color(.10f, .06f, .12f, .94f), 12); UI.T(new Rect(R.center.x - 450, R.yMax - 236, 900, 48), w, UI.Bold, 22, TextAnchor.MiddleCenter, UI.Yellow); }
        var st = Steps; for (int i = 0; i < st.Length; i++) UI.T(new Rect(R.x + 40 + i * ((R.width - 80) / st.Length), R.yMax - 168, (R.width - 80) / st.Length - 22, 82), (i + 1) + ".  " + st[i], UI.Label, 19, TextAnchor.UpperLeft, UI.Cream);
        if (UI.Button(new Rect(R.x + 36, R.yMax - 74, 270, 54), "Ver no manual", false, true, "menu_book", 19)) { BookPanel.GoTo(Page); Game.I.Open(new BookPanel()); return; } if (UI.Button(new Rect(R.xMax - 280, R.yMax - 74, 244, 54), "Pronto", true, true, "check")) { if (Leave()) return; } GUI.color = Color.white;
    }
    bool Leave() { if (!CanLeave) return false; Game.I.Close(); return true; }

    // ---- drawing and hands
    protected static void Rot(string pic, Vector2 c, float size, float deg, Color? col = null) { var o = GUI.matrix; GUIUtility.RotateAroundPivot(deg, o.MultiplyPoint(new Vector3(c.x, c.y, 0))); UI.Img(new Rect(c.x - size / 2, c.y - size / 2, size, size), pic, col); GUI.matrix = o; }
    protected static void Bar(Vector2 a, Vector2 b, float w, Color c) { var d = b - a; float L = d.magnitude; if (L < .5f) return; var o = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, o.MultiplyPoint(new Vector3(a.x, a.y, 0))); UI.Rect(new Rect(a.x, a.y - w / 2, L, w), c); GUI.matrix = o; }
    protected static Vector2 P(Vector2 c, float r, float deg) { return c + new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), -Mathf.Cos(deg * Mathf.Deg2Rad)) * r; }
    /// Turning something round with the mouse: degrees since the last event while it is held.
    protected float Turn(Event e, string id, Vector2 c, float r)
    {
        var p = e.mousePosition; if (e.type == EventType.MouseDown && e.button == 0 && (p - c).magnitude < r) { grab = id; Sfx.Play("tool", .25f); e.Use(); return 0; } if (grab != id || e.type != EventType.MouseDrag) return 0; Vector2 a = p - e.delta - c, b = p - c; if (a.magnitude < 12 || b.magnitude < 12) return 0; float d = Vector2.SignedAngle(a, b); e.Use(); return d;
    }
    /// A and D, arrows and the wheel do the same slowly (also the controller).
    protected float Keys(float speed) { if (!rep) return 0; float v = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0); return dt > 0 ? v * speed * dt + Input.mouseScrollDelta.y * speed * .06f : 0; }
    protected static bool Key(KeyCode k) { return Input.GetKeyDown(k) && Event.current.type == EventType.Repaint; }
    protected void Sound(string clip, float vol, float pitch) { if (!rep) return; if (loop != clip) { loop = clip; if (snd) Object.Destroy(snd.gameObject); snd = Sfx.Loop(clip, Game.I.player.cam.transform, Vector3.zero, 0); snd.spatialBlend = 0; } snd.volume = Mathf.MoveTowards(snd.volume, vol * Settings.SfxVol, Time.unscaledDeltaTime * 3); snd.pitch = pitch; }
    protected float Wob(float speed, float seed = 0) { return Mathf.PerlinNoise(Time.unscaledTime * speed, seed) * 2 - 1; }
    /// A round dial with a needle.
    protected static void Dial(Vector2 c, float size, float v, float max, string unit) { UI.Img(new Rect(c.x - size / 2 - 7, c.y - size / 2 - 7, size + 14, size + 14), "dot", Kit.Hex("b9bdc4")); UI.Img(new Rect(c.x - size / 2, c.y - size / 2, size, size), "dot", Kit.Hex("16161a")); for (int i = 0; i <= 10; i++) { float a = -130 + 26 * i; bool big = i % 2 == 0; Bar(P(c, size * .46f, a), P(c, size * (big ? .38f : .42f), a), big ? 5 : 3, UI.Cream); if (big) { var q = P(c, size * .30f, a); UI.T(new Rect(q.x - 40, q.y - 16, 80, 32), (max / 10 * i / 100).ToString("0"), UI.H3, 22, TextAnchor.MiddleCenter, UI.Cream); } } UI.T(new Rect(c.x - 80, c.y + size * .20f, 160, 28), unit, UI.Bold, 17, TextAnchor.MiddleCenter, Kit.Hex("a9a3b4")); float n = -130 + 260 * Mathf.Clamp01(v / max); Bar(P(c, -size * .08f, n), P(c, size * .41f, n), 6, Kit.Hex("ff5a3c")); UI.Img(new Rect(c.x - 15, c.y - 15, 30, 30), "dot", Kit.Hex("3a3b42")); }
}

/// The engine idles, the lamp flashes with cylinder 1 and freezes the white notch of the pulley. Turn the distributor until the notch stands at the red arrow.
public class IgnitionPanel : TunePanel
{
    float a, flash, ping; public IgnitionPanel(Motor mo, Slot sl) : base(mo, sl) { }
    protected override string Title { get { return "Ponto da ignição"; } } protected override string Page { get { return "Regular o ponto da ignição"; } } protected override string Blocked { get { return s.torque > s.def.nm * .5f ? "A trava do distribuidor está apertada. Afrouxe um pouco com a chave [2] e volte aqui." : null; } }
    protected override string[] Steps { get { return new[] { "A luz pisca junto com a vela do cilindro 1 e a marca branca da polia parece parada.", "Segure o distribuidor e gire com o mouse. A marca anda junto.", "Pare com a marca na seta. Depois aperte a trava, ou ele gira sozinho." }; } }
    protected override void Scene(Event e)
    {
        Vector2 c = new Vector2(R.x + 470, R.y + 470), d = new Vector2(R.x + 1090, R.y + 420); bool can = Blocked == null; float by = can ? Turn(e, "dist", d, 190) * .16f + Keys(5) : 0; if (by != 0) { m.ign = Mathf.Clamp(m.ign + by, -10, 45); }
        const float V = 3; float off = m.ign - m.spec.ign, rpm = 850 + Mathf.Clamp(off, -14, 9) * 14; if (dt > 0) { flash += dt * 2.6f; a = Mathf.Repeat(a + dt * 700, 360); if (off > 6 && Random.value < dt * (off - 5) * 1.3f) Sfx.Play("tick", .5f); }
        float f = Mathf.Repeat(flash, 1), lit = Mathf.Clamp01(1 - f * 1.5f); Rot("tune_pulley", c, 500, a, new Color(.52f, .52f, .56f, 1)); Rot("tune_pulley", c, 500, a + 47, new Color(.5f, .5f, .55f, .35f)); // the turning blur
        float mark = -m.ign * V + Wob(3) * (s.Cond < .4f ? 5 : .8f); if (lit > 0) Rot("tune_pulley", c, 500, mark, new Color(1, 1, .94f, lit * .85f));
        // fixed scale on the engine: degrees before top dead centre
        for (int g = 0; g <= 40; g += 1) { float q = -g * V; bool big = g % 5 == 0; Bar(P(c, 260, q), P(c, big ? 288 : 274, q), big ? 4 : 2, UI.Cream); if (big) { var tp = P(c, 310, q); UI.T(new Rect(tp.x - 30, tp.y - 16, 60, 32), g.ToString(), UI.H3, 22, TextAnchor.MiddleCenter, UI.Cream); } }
        { float q = -m.spec.ign * V; var tip = P(c, 254, q); Bar(P(c, 300, q), tip, 9, Kit.Hex("ff4a3c")); Bar(tip, P(c, 274, q - 4), 8, Kit.Hex("ff4a3c")); Bar(tip, P(c, 274, q + 4), 8, Kit.Hex("ff4a3c")); }
        // lamp
        var gun = new Vector2(R.x + 150, R.y + 640); UI.Img(new Rect(gun.x - 110, gun.y - 110, 220, 220), "tune_gun"); if (lit > 0) UI.Img(new Rect(gun.x + 10, gun.y - 170, 420, 280), "soft", new Color(1, .95f, .75f, lit * .30f));
        Rot("tune_dist", d, 420, m.ign * 4, can ? Color.white : new Color(.7f, .7f, .7f)); if (UI.Hover(new Rect(d.x - 190, d.y - 190, 380, 380)) > .3f && can) UI.T(new Rect(d.x - 220, d.y + 196, 440, 30), grab == "dist" ? "girando..." : "segure e gire", UI.Hand, 24, TextAnchor.MiddleCenter, UI.Cream); UI.T(new Rect(d.x - 260, d.y - 262, 520, 30), "Distribuidor, visto de cima", UI.Bold, 19, TextAnchor.MiddleCenter, Kit.Hex("efe9f4"));
        UI.T(new Rect(d.x - 260, d.y + 236, 520, 60), off > 6 ? "Bate pino: tec-tec-tec na carga." : off < -7 ? "Fraco e quente. O motor pede mais cedo." : "", UI.Label, 20, TextAnchor.MiddleCenter, UI.Yellow); Sound("idle", .42f, rpm / 850 * (1 + .02f * Wob(6, 4)));
    }
}

/// One brass screw and an engine that answers. In = lean, out = rich; the smoothest and fastest idle is the right place.
public class CarbPanel : TunePanel
{
    float rpm = 850, stall, puff; public CarbPanel(Motor mo, Slot sl) : base(mo, sl) { }
    protected override string Title { get { return "Mistura do carburador, de ouvido"; } } protected override string Page { get { return "Regular a mistura"; } }
    protected override string[] Steps { get { return new[] { "Segure o parafuso e gire com o mouse. Para dentro tira combustível, para fora põe.", "Escute. Pobre: o giro sobe e desce, dá soquinhos. Rica: pesado, galopa e solta fumaça.", "O ponto certo é onde o motor gira mais alto e mais liso." }; } }
    protected override void Scene(Event e)
    {
        Vector2 c = new Vector2(R.x + 400, R.y + 420), g = new Vector2(R.x + 1010, R.y + 330); float by = Turn(e, "screw", c, 230) / 360 + Keys(.35f); if (by != 0) { float o = m.mix; m.mix = Mathf.Clamp(m.mix + by, 0, 7); if ((int)(o * 8) != (int)(m.mix * 8)) Sfx.Play("tick", .3f); }
        float x = m.mix - m.spec.mix, ax = Mathf.Abs(x), idle = m.Small ? 1300 : 900, best = idle * (1 - Mathf.Min(.42f, .075f * ax * ax + .05f * ax)); bool dead = ax > 2.6f; float hunt = x < -.4f ? Mathf.Sin(Time.unscaledTime * 3.1f) * Mathf.Min(1, (ax - .4f) / 1.2f) * 170 + Wob(9) * 60 * ax : x > .4f ? (Mathf.Repeat(Time.unscaledTime * 1.9f, 1) < .5f ? 1 : -1) * Mathf.Min(1, (ax - .4f) / 1.3f) * 95 : Wob(4) * 12;
        if (dt > 0) { if (dead) { stall += dt; rpm = Mathf.MoveTowards(rpm, stall > 1.6f ? 220 + Wob(12) * 40 : 0, dt * 1500); } else { stall = 0; rpm = Mathf.Lerp(rpm, best + hunt, 1 - Mathf.Exp(-dt * 5)); } if (x < -1.1f && !dead && Random.value < dt * 1.4f) Sfx.Play("backfire", .16f); puff += dt; }
        Rot("tune_screw", c, 480, m.mix * 360); UI.T(new Rect(c.x - 260, c.y - 290, 520, 30), "Parafuso da mistura", UI.Bold, 19, TextAnchor.MiddleCenter, Kit.Hex("efe9f4")); UI.T(new Rect(c.x - 330, c.y + 222, 200, 30), "−  pobre", UI.Hand, 24, TextAnchor.MiddleCenter, UI.Cream); UI.T(new Rect(c.x + 130, c.y + 222, 200, 30), "rica  +", UI.Hand, 24, TextAnchor.MiddleCenter, UI.Cream);
        Dial(g, 330, rpm, m.Small ? 2000 : 1500, "rpm x100"); if (dead) UI.T(new Rect(g.x - 200, g.y + 178, 400, 34), x < 0 ? "Apagou. Falta combustível." : "Afogou. Combustível demais.", UI.Bold, 21, TextAnchor.MiddleCenter, UI.Red);
        // the tail pipe and a plug that was in for a minute
        var ex = new Vector2(R.x + 800, R.y + 640); Bar(ex + new Vector2(-120, 0), ex, 44, Kit.Hex("8b9199")); Bar(ex + new Vector2(-120, -9), ex + new Vector2(0, -9), 9, Kit.Hex("c4c9d0")); UI.Img(new Rect(ex.x - 14, ex.y - 22, 28, 44), "dot", Kit.Hex("1a1a1e")); if (!dead) for (int i = 0; i < 5; i++) { float u = Mathf.Repeat(puff * .55f + i * .2f, 1), al = Mathf.Clamp01((x > .3f ? .12f + x * .28f : .05f)) * (1 - u); UI.Img(new Rect(ex.x + u * 190, ex.y - 34 - u * 34, 50 + u * 90, 50 + u * 90), "soft", x > .3f ? new Color(.05f, .05f, .06f, al * 1.5f) : new Color(.85f, .87f, .9f, al)); }
        var v = new Vector2(R.x + 1200, R.y + 640); var tip = x < 0 ? Color.Lerp(Kit.Hex("b5714a"), Kit.Hex("f1eee6"), Mathf.Clamp01(ax / 1.6f)) : Color.Lerp(Kit.Hex("b5714a"), Kit.Hex("121014"), Mathf.Clamp01(ax / 1.4f)); UI.Rect(new Rect(v.x - 18, v.y - 74, 36, 60), Kit.Hex("f3f1ea")); UI.Rect(new Rect(v.x - 28, v.y - 16, 56, 22), Kit.Hex("aab0b8")); UI.Rect(new Rect(v.x - 20, v.y + 6, 40, 40), Kit.Hex("8f959d")); for (int i = 0; i < 5; i++) UI.Rect(new Rect(v.x - 20, v.y + 10 + i * 8, 40, 2), Kit.Hex("5e636b")); UI.Rect(new Rect(v.x - 9, v.y + 46, 18, 20), tip); UI.Rect(new Rect(v.x - 20, v.y + 46, 6, 30), Color.Lerp(tip, Kit.Hex("8f959d"), .5f)); UI.Rect(new Rect(v.x - 20, v.y + 72, 24, 6), Color.Lerp(tip, Kit.Hex("8f959d"), .5f)); UI.T(new Rect(v.x - 140, v.y + 84, 280, 26), "vela de teste", UI.Hand, 22, TextAnchor.MiddleCenter, UI.Cream); UI.T(new Rect(ex.x - 140, ex.y + 40, 280, 26), "escapamento", UI.Hand, 22, TextAnchor.MiddleCenter, UI.Cream);
        if (dead && stall > 1.6f) Sound("crank", .4f, .9f); else Sound("idle", dead ? 0 : .46f * (x > .8f ? .75f + .25f * Mathf.Sign(hunt) : 1), Mathf.Max(.35f, rpm / 850));
    }
}

/// Pull the alternator outwards with a pry bar, tighten its bolt while pulling, press the belt with a finger.
public class BeltPanel : TunePanel
{
    float pull, finger, push; bool loose; public BeltPanel(Motor mo, Slot sl) : base(mo, sl) { pull = m.beltTen; }
    protected override string Title { get { return "Tensão da correia"; } } protected override string Page { get { return "Esticar a correia"; } } protected override bool CanLeave { get { if (loose) { m.beltTen = .10f; Game.I.Say("O parafuso do alternador ficou solto: a correia afrouxou toda.", UI.Yellow); } return true; } }
    protected override string[] Steps { get { return new[] { "Solte o parafuso do alternador. Depois segure a alavanca e puxe para a direita.", "Continue puxando e aperte o parafuso com [Espaço]. Se soltar antes, a correia afrouxa.", "Segure o dedo na correia: ela deve ceder um dedo, de 12 a 18 mm." }; } }
    protected override void Scene(Event e)
    {
        float tr = Mathf.Sin(Time.unscaledTime * 7.3f) * .018f + Wob(5) * .022f, now = loose ? grab == "bar" || Input.GetKey(KeyCode.D) ? Mathf.Clamp01(pull + tr * (1 + pull)) : pull : m.beltTen; Vector2 k = new Vector2(R.x + 470, R.y + 590), w = new Vector2(R.x + 470, R.y + 260), a = new Vector2(R.x + 890 + now * 70, R.y + 330 - now * 26); const float rk = 120, rw = 92, ra = 66;
        if (dt > 0 && loose) { if (grab != "bar" && !Input.GetKey(KeyCode.D)) pull = Mathf.MoveTowards(pull, .06f, dt * 1.9f); else if (Input.GetKey(KeyCode.D) && grab != "bar") pull = Mathf.MoveTowards(pull, 1, dt * .35f); } push = Mathf.MoveTowards(push, finger, dt * 6);
        // belt: three pulleys, the long run on the right gives way under the finger
        var dark = Kit.Hex("101114"); System.Action<Vector2, float, Vector2, float> Side = (p, r1, q, r2) => { var d = (q - p).normalized; var n = new Vector2(d.y, -d.x); Bar(p + n * r1, q + n * r2, 17, dark); }; Side(k, rk, w, rw); Side(w, rw, a, ra); float mm = Mathf.Lerp(30, 3, now), sag = push * mm * 2.6f; { var d = (k - a).normalized; var n = new Vector2(d.y, -d.x); Vector2 p0 = a + n * ra, p1 = k + n * rk, mid = (p0 + p1) / 2 - n * sag; Bar(p0, mid, 17, dark); Bar(mid, p1, 17, dark); UI.Img(new Rect(mid.x - 9, mid.y - 9, 18, 18), "dot", dark); var fp = mid + n * (30 + (1 - push) * 26); UI.Img(new Rect(fp.x - 27, fp.y - 27, 54, 54), "dot", Kit.Hex("f0c3a0")); Bar(fp, fp + n * 110, 46, Kit.Hex("f0c3a0")); UI.Img(new Rect(fp.x - 15, fp.y - 19, 26, 26), "dot", Kit.Hex("ffe3d2"));
            var hit = new Rect(fp.x - 70, fp.y - 70, 160, 160); if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition)) { grab = "finger"; e.Use(); } finger = grab == "finger" || Input.GetKey(KeyCode.F) ? 1 : 0; if (push > .85f) UI.T(new Rect(fp.x + 60, fp.y + 40, 240, 40), "cede " + (mm + Wob(2) * .4f).ToString("0") + " mm", UI.H3, 28, TextAnchor.MiddleLeft, UI.Yellow); else UI.T(new Rect(fp.x + 104, fp.y + 22, 260, 30), "segure o dedo aqui", UI.Hand, 23, TextAnchor.MiddleLeft, UI.Cream); }
        Rot("tune_pulley", k, rk * 2 + 22, 20); Rot("tune_pulley", w, rw * 2 + 18, 65); Rot("tune_alt", a, 300, 0); Rot("tune_pulley", a, ra * 2 + 14, 110); UI.T(new Rect(k.x - 150, k.y + 134, 300, 26), "virabrequim", UI.Hand, 21, TextAnchor.MiddleCenter, UI.Cream); UI.T(new Rect(w.x - 390, w.y - 14, 270, 26), "bomba d'água", UI.Hand, 21, TextAnchor.MiddleRight, UI.Cream);
        // pry bar and bolt
        var lv = a + new Vector2(150, 60); if (loose) { Rot("tune_lever", lv, 460, 16 + now * 14); var lr = new Rect(lv.x - 90, lv.y - 220, 220, 460); if (e.type == EventType.MouseDown && e.button == 0 && lr.Contains(e.mousePosition)) { grab = "bar"; e.Use(); } if (grab == "bar" && e.type == EventType.MouseDrag) { pull = Mathf.Clamp01(pull + e.delta.x / 420); e.Use(); } UI.T(new Rect(lv.x - 30, lv.y + 226, 330, 30), grab == "bar" ? "puxando..." : "segure e puxe  →", UI.Hand, 24, TextAnchor.MiddleLeft, UI.Cream); }
        var bt = new Rect(R.xMax - 380, R.y + 130, 330, 62); if (!loose) { if (UI.Button(bt, "Soltar o parafuso", true, true, "lock_open", 20)) { loose = true; pull = Mathf.Max(.06f, m.beltTen); Sfx.Play("bolt"); } } else if (UI.Button(bt, "Apertar  [Espaço]", true, true, "lock", 20) || Key(KeyCode.Space)) { m.beltTen = Mathf.Clamp01(now - .02f); loose = false; grab = null; Sfx.Play("bolt"); Sfx.Play("clunk", .4f); }
        UI.T(new Rect(bt.x, bt.yMax + 8, bt.width, 30), loose ? "parafuso solto" : "parafuso apertado", UI.Bold, 18, TextAnchor.MiddleCenter, loose ? UI.Yellow : UI.Green); if (loose && now > .8f && rep && Random.value < Time.unscaledDeltaTime * 4) Sfx.Play("spring", .12f, 1.5f);
    }
}

/// Two pulleys with a mark each. Without the belt both turn freely, and the valve springs push the camshaft off its mark: hold it there and put the belt on.
public class CamPanel : TunePanel
{
    float ca, ka, spin; bool off; int tooth0; const float T = 9; public CamPanel(Motor mo, Slot sl) : base(mo, sl) { ca = m.camTeeth * T; tooth0 = m.camTeeth; }
    bool Chain { get { return m.spec.cam == "chain" || s.def.fam == "timingchain"; } } string It { get { return m.spec.arch == "B" ? "a engrenagem" : Chain ? "a corrente" : "a correia"; } }
    protected override string Title { get { return "Ponto do comando"; } } protected override string Page { get { return "Acertar o ponto do comando"; } } protected override string Blocked { get { return m.spec.arch == "B" && m.Has("crankpulley") ? "As engrenagens estão atrás da polia do virabrequim. Tire a polia primeiro." : null; } } protected override bool CanLeave { get { if (off) Fit(); return true; } }
    protected override string[] Steps { get { return new[] { "Solte o tensor e tire " + It + ". Gire as duas rodas até a marca amarela parar na seta vermelha.", "O comando foge: as molas das válvulas empurram. Segure ele na marca e encaixe com [Espaço].", "Dê duas voltas na mão. Se fizer TEC, o pistão encontrou a válvula: refaça." }; } }
    static float Norm(float a) { return Mathf.DeltaAngle(0, a); }
    void Fit() { off = false; grab = null; ca = Norm(ca); ka = Norm(ka); m.camTeeth = Mathf.Clamp(Mathf.RoundToInt(ca / T) - Mathf.RoundToInt(ka / 18), -9, 9); ca = m.camTeeth * T; ka = 0; Sfx.Play("clunk", .6f, 1.4f); Sfx.Play("spring", .3f); }
    protected override void Scene(Event e)
    {
        Vector2 c = new Vector2(R.x + 520, R.y + 320), k = new Vector2(R.x + 520, R.y + 650); const float rc = 190, rk = 95; bool can = Blocked == null; bool held = grab == "cam";
        if (off && can) { ca += Turn(e, "cam", c, rc) * .7f; ka += Turn(e, "crank", k, rk + 14); if (Input.GetKey(KeyCode.LeftShift)) ka += Keys(60); else { float q = Keys(40); if (q != 0) held = true; ca += q; } if (dt > 0 && !held) { float x = Norm(ca), rest = x >= 0 ? 24 : -24; ca = Mathf.MoveTowards(x, rest, dt * 9 * (1 + Mathf.Abs(x) * .05f)); } }
        float turn = 0; if (spin > 0 && dt > 0) { float o = spin; spin = Mathf.Max(0, spin - dt * 200); if (Mathf.Abs(m.camTeeth) > 3 && o > 610 && spin <= 610) { spin = 0; Sfx.Play("clunk", 1, .7f); Sfx.Play("snap", .7f); Game.I.Say("TEC. O pistão encostou na válvula. As marcas não estão juntas.", UI.Red); } else if ((int)(o / 90) != (int)(spin / 90)) Sfx.Play("tick", .35f); if (spin <= 0 && Mathf.Abs(m.camTeeth) <= 3) Game.I.Say("Duas voltas livres. Olhe as marcas de novo.", UI.Cream); } turn = 720 - spin; if (spin <= 0) turn = 0;
        var dark = Kit.Hex("101114"); float bx = off ? 46 : 0; var bc = off ? new Color(dark.r, dark.g, dark.b, .35f) : dark; Bar(c + new Vector2(-rc - bx, 0), k + new Vector2(-rk - bx * .6f, 0), 18, bc); Bar(c + new Vector2(rc + bx, 0), k + new Vector2(rk + bx * .6f, 0), 18, bc); if (!off) { UI.Img(new Rect(c.x - rc - 12, c.y - rc - 12, rc * 2 + 24, rc * 2 + 24), "dot", dark); UI.Img(new Rect(k.x - rk - 12, k.y - rk - 12, rk * 2 + 24, rk * 2 + 24), "dot", dark); }
        Rot("tune_cam", c, rc * 2 + 14, ca + turn / 2); Rot("tune_crank", k, rk * 2 + 10, ka + turn); foreach (var q in new[] { c + new Vector2(0, -rc - 16), k + new Vector2(0, -rk - 14) }) { Bar(q + new Vector2(0, -40), q, 9, Kit.Hex("ff4a3c")); Bar(q, q + new Vector2(-12, -18), 8, Kit.Hex("ff4a3c")); Bar(q, q + new Vector2(12, -18), 8, Kit.Hex("ff4a3c")); }
        UI.T(new Rect(c.x + 250, c.y - 18, 330, 34), "comando de válvulas" + (off ? "  (segure e gire)" : ""), UI.Hand, 24, TextAnchor.MiddleLeft, UI.Cream); UI.T(new Rect(k.x + 170, k.y - 18, 330, 34), "virabrequim" + (off ? "  (segure e gire)" : ""), UI.Hand, 24, TextAnchor.MiddleLeft, UI.Cream);
        // two valves over a piston: what happens inside
        float ph = (ka + turn) * Mathf.Deg2Rad; var v = new Vector2(R.x + 1180, R.y + 470); UI.Rect(new Rect(v.x - 100, v.y - 160, 200, 300), Kit.Hex("23222a")); UI.Rect(new Rect(v.x - 116, v.y - 160, 16, 300), Kit.Hex("8b9199")); UI.Rect(new Rect(v.x + 100, v.y - 160, 16, 300), Kit.Hex("8b9199")); UI.Rect(new Rect(v.x - 116, v.y - 176, 232, 18), Kit.Hex("8b9199")); float py = v.y - 100 + 90 * (1 - Mathf.Cos(ph)); UI.Rect(new Rect(v.x - 96, py, 192, 74), Kit.Hex("c4c9d0")); for (int i = 0; i < 3; i++) UI.Rect(new Rect(v.x - 96, py + 10 + i * 12, 192, 4), Kit.Hex("5e636b")); float cp = (ca + turn / 2) * Mathf.Deg2Rad; for (int i = 0; i < 2; i++) { float open = Mathf.Max(0, Mathf.Cos(cp - (i == 0 ? 1.05f : -1.05f)) - .55f) / .45f * 62; float x = v.x + (i == 0 ? -48 : 48); UI.Rect(new Rect(x - 5, v.y - 230 + open, 10, 74), Kit.Hex("dfe2e6")); UI.Rect(new Rect(x - 36, v.y - 158 + open, 72, 10), Kit.Hex("dfe2e6")); } UI.T(new Rect(v.x - 180, v.y + 150, 360, 28), "cilindro 1, por dentro", UI.Hand, 22, TextAnchor.MiddleCenter, UI.Cream);
        var b1 = new Rect(R.xMax - 390, R.y + 110, 340, 58); if (!off) { if (UI.Button(b1, "Soltar o tensor", true, can && spin <= 0, "lock_open", 20)) { off = true; Sfx.Play("bolt"); } if (UI.Button(new Rect(b1.x - 300, b1.y, 286, 58), "Girar duas voltas", false, can && spin <= 0, "autorenew", 19)) spin = 720; } else if (UI.Button(b1, "Encaixar  [Espaço]", true, can, "lock", 20) || Key(KeyCode.Space)) Fit();
    }
}

/// The plug leads. The rotor goes round and shows which terminal gets the spark now; at the same moment one cylinder is squeezing its mixture. That cylinder's lead belongs there, and it only clicks in while the rotor points at it.
public class WirePanel : TunePanel
{
    float phi; int hand = -1; float bad; readonly bool rotor; public WirePanel(Motor mo) : base(mo, null) { rotor = !m.spec.efi; phi = 200; }
    protected override string Title { get { return rotor ? "Cabos de vela" : "Cabos da bobina"; } } protected override string Page { get { return "Ligar os cabos de vela"; } }
    protected override string[] Steps { get { return rotor ? new[] { "O rotor gira e aponta para um terminal. Nessa hora, um cilindro está no fim da compressão.", "Clique nesse cilindro para pegar o cabo dele e clique no terminal enquanto o rotor aponta para lá.", "Fora da hora o cabo escapa. A ordem de ignição do motor confirma." } : new[] { "Cada cabo sai da bobina para um cilindro.", "Clique num cilindro para pegar o cabo e depois no terminal dele.", "A ordem está na ficha do motor." }; } }
    static float Ang(int i, int n) { return i / (float)n * 360 + 18; }
    protected override void Scene(Event e)
    {
        int n = m.spec.n; Vector2 c = new Vector2(R.x + 420, R.y + 440); if (dt > 0) { phi = Mathf.Repeat(phi + dt * (n > 4 ? 26 : 34), 360); bad -= dt; } UI.Img(new Rect(c.x - 260, c.y - 260, 520, 520), "dot", Kit.Hex("6f747c")); UI.Img(new Rect(c.x - 248, c.y - 248, 496, 496), "dot", Kit.Hex("7a2f22")); UI.Img(new Rect(c.x - 236, c.y - 236, 472, 472), "dot", Kit.Hex("8f3b2b")); UI.Img(new Rect(c.x - 118, c.y - 118, 236, 236), "dot", Kit.Hex("3a1a14"));
        int now = -1; if (rotor) { for (int i = 0; i < n; i++) if (Mathf.Abs(Mathf.DeltaAngle(phi, Ang(i, n))) < 360f / n * .33f) now = i; var tip = P(c, 128, phi); Bar(P(c, -30, phi), tip, 44, Kit.Hex("1f1c20")); Bar(c, P(c, 134, phi), 12, Kit.Hex("d9a94a")); UI.Img(new Rect(c.x - 30, c.y - 30, 60, 60), "dot", Kit.Hex("2c282e")); UI.Img(new Rect(c.x - 12, c.y - 12, 24, 24), "dot", Kit.Hex("d9a94a")); if (now >= 0) { var q = P(c, 176, Ang(now, n)); for (int i = 0; i < 3; i++) { var a0 = tip; var b0 = q + new Vector2(Wob(30, i) * 14, Wob(30, i + 9) * 14); Bar(a0, (a0 + b0) / 2 + new Vector2(Wob(40, i + 3) * 16, Wob(40, i + 5) * 16), 3, new Color(.65f, .8f, 1, .8f)); Bar((a0 + b0) / 2, b0, 3, new Color(.65f, .8f, 1, .8f)); } } }
        // cylinders in a row on the right, pistons moving with the rotor
        Vector2 CP(int k) { return new Vector2(R.x + 830 + (k - 1) * (n > 4 ? 88 : 132), R.y + 300); } float cw = n > 4 ? 64 : 92; var m0 = e.mousePosition;
        for (int i = 0; i < n; i++) if (m.wires[i] > 0) { var a = P(c, 192, Ang(i, n)); var b = CP(m.wires[i]) + new Vector2(0, -92); Lead(a, b, i == now && rotor ? Kit.Hex("7fb8ff") : Kit.Hex("17171b")); } if (hand > 0) Lead(m0, CP(hand) + new Vector2(0, -92), UI.Yellow);
        for (int k = 1; k <= n; k++)
        {
            var q = CP(k); int idx = System.Array.IndexOf(m.spec.firing, k); float d = rotor ? Mathf.DeltaAngle(Ang(idx, n), phi) : 90; float y = rotor ? 46 * (1 - Mathf.Cos(d * 2 * Mathf.Deg2Rad)) : 50; bool comp = rotor && now == idx; UI.Rect(new Rect(q.x - cw / 2 - 7, q.y - 62, cw + 14, 210), Kit.Hex("8b9199")); UI.Rect(new Rect(q.x - cw / 2, q.y - 54, cw, 200), Color.Lerp(Kit.Hex("24232b"), Kit.Hex("b0522a"), comp ? .75f : 0)); UI.Rect(new Rect(q.x - cw / 2 + 2, q.y - 30 + y, cw - 4, 52), Kit.Hex("c4c9d0")); UI.Rect(new Rect(q.x - cw / 2 + 2, q.y - 22 + y, cw - 4, 4), Kit.Hex("5e636b")); UI.Rect(new Rect(q.x - 6, q.y + 20 + y, 12, 120 - y), Kit.Hex("9aa0a8")); UI.Rect(new Rect(q.x - 9, q.y - 92, 18, 40), Kit.Hex("f3f1ea")); int at = System.Array.IndexOf(m.wires, k); if (comp && at == now) UI.Img(new Rect(q.x - 46, q.y - 88, 92, 92), "soft", new Color(.6f, .8f, 1, .9f));
            var hr = new Rect(q.x - cw / 2 - 7, q.y - 100, cw + 14, 262); float h = UI.Hover(hr); if (hand == k) UI.Rect(new Rect(hr.x, hr.yMax + 4, hr.width, 5), UI.Yellow); else if (h > 0) UI.Rect(new Rect(hr.x, hr.yMax + 4, hr.width, 5), new Color(1, 1, 1, .4f * h)); UI.T(new Rect(q.x - 60, q.y + 156, 120, 34), k.ToString(), UI.H2, 28, TextAnchor.MiddleCenter, comp ? UI.Yellow : UI.Cream); UI.T(new Rect(q.x - 70, q.y + 188, 140, 26), at >= 0 ? "terminal " + (char)('A' + at) : "sem cabo", UI.Bold, 16, TextAnchor.MiddleCenter, at >= 0 ? Kit.Hex("c9bfd6") : UI.Red); if (UI.Hit(hr)) { hand = hand == k ? -1 : k; if (at >= 0 && hand == k) m.wires[at] = 0; Sfx.Play("pickup", .5f); }
        }
        for (int i = 0; i < n; i++)
        {
            var p = P(c, 192, Ang(i, n)); var r = new Rect(p.x - 40, p.y - 40, 80, 80); float h = UI.Hover(r); bool act = i == now; if (act) UI.Img(new Rect(p.x - 66, p.y - 66, 132, 132), "soft", new Color(.6f, .8f, 1, .8f)); UI.Img(new Rect(p.x - 38 - h * 3, p.y - 38 - h * 3, 76 + h * 6, 76 + h * 6), "dot", Kit.Hex(m.wires[i] > 0 ? "26262c" : "3b2320")); UI.T(new Rect(p.x - 38, p.y - 36, 76, 40), ((char)('A' + i)).ToString(), UI.H3, 27, TextAnchor.MiddleCenter, Color.white); UI.T(new Rect(p.x - 38, p.y + 2, 76, 26), m.wires[i] > 0 ? "cil. " + m.wires[i] : "", UI.Bold, 15, TextAnchor.MiddleCenter, UI.Yellow);
            if (UI.Hit(r)) { if (hand < 0) { if (m.wires[i] > 0) { hand = m.wires[i]; m.wires[i] = 0; Sfx.Play("pickup", .5f); } } else if (rotor && !act) { bad = 1.6f; Sfx.Play("error", .5f); hand = -1; } else { m.wires[i] = hand; hand = -1; Sfx.Play("snap", .35f, 1.5f); Sfx.Play("tick"); } }
        }
        UI.T(new Rect(R.x + 770, R.y + 540, 600, 30), "Ordem de ignição deste motor", UI.Bold, 19, TextAnchor.MiddleLeft, UI.Pink); UI.T(new Rect(R.x + 770, R.y + 566, 600, 48), string.Join("  -  ", m.spec.firing), UI.H2, 36, TextAnchor.MiddleLeft, UI.Yellow); if (bad > 0) UI.T(new Rect(R.x + 770, R.y + 624, 620, 34), "Escapou! Espere o rotor apontar para esse terminal.", UI.Bold, 21, TextAnchor.MiddleLeft, UI.Red); else if (hand > 0) UI.T(new Rect(R.x + 770, R.y + 624, 620, 34), "Cabo do cilindro " + hand + " na mão." + (rotor ? " Espere a hora." : ""), UI.Bold, 21, TextAnchor.MiddleLeft, UI.Cream); if (rotor) { UI.T(new Rect(c.x - 200, c.y - 300, 400, 28), "tampa do distribuidor", UI.Hand, 23, TextAnchor.MiddleCenter, UI.Cream); }
    }
    /// A lead hangs in a soft bow.
    static void Lead(Vector2 a, Vector2 b, Color c) { Vector2 p = a; const int N = 12; for (int i = 1; i <= N; i++) { float u = i / (float)N; var q = Vector2.Lerp(a, b, u) + new Vector2(0, -70 * Mathf.Sin(u * Mathf.PI)); Bar(p, q, 9, c); UI.Img(new Rect(q.x - 4.5f, q.y - 4.5f, 9, 9), "dot", c); p = q; } }
}
