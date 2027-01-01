using System.Collections.Generic;
using UnityEngine;

/// "Pinball da Hana": a real little table with its own 2D ball physics on the tilted playfield. A / D or the arrows flip, hold Space for the plunger, W nudges.
/// Playfield coordinates: u to the right, v up the slope, metres. The plunger lane is on the right.
[DefaultExecutionOrder(200)]
public class Pinball : Seat, IEscape
{
    public static Pinball I; public static bool Bot; const float R = .0132f, G = 1.75f; enum S { Idle, Play, Over }
    class Ball { public Vector2 p, v; public bool lane = true; public Transform t; public float held, still; } class Seg { public Vector2 a, b; public float e = .45f, kick; public int id = -1; public Material m; public float glow; } class Bump { public Vector2 c; public float r; public Transform cap; public Material m; public float glow; } class Flip { public Vector2 p; public float side, ang, w; public Transform t; public bool on; }
    readonly List<Ball> balls = new List<Ball>(); readonly List<Seg> segs = new List<Seg>(); readonly List<Bump> bumps = new List<Bump>(); readonly Flip[] fl = new Flip[2]; Transform pf, plunger; AudioSource fx, roll; S st = S.Idle; int score, left, mult = 1, rank, won, combo; float saveT, pull, tiltT, nudge, overT, comboT, msgT, acc, holeCd; string msg = ""; bool paused, letters6; readonly bool[] lit = new bool[6], lane = new bool[3]; readonly Material[] litM = new Material[6], laneM = new Material[3]; Material holeM; readonly TextMesh[] letter = new TextMesh[6]; static readonly Vector2 Hole = new Vector2(-.02f, .505f); static readonly float[] LaneU = { -.10f, -.02f, .06f };
    const string Word = "FUSCAO";

    public static void Build(Transform dyn, Vector3 at, float yaw)
    {
        var d = Kit.Node(dyn, at, "pinball", new Vector3(0, yaw, 0)); var b = d.AddComponent<Pinball>(); I = b; var body = Kit.Model("Models/fun/pinball", d.transform, Vector3.zero); foreach (var r in body.GetComponentsInChildren<MeshRenderer>()) { var c = r.bounds; string n = r.sharedMaterial.name; if (n.Contains("2a6ad0") || n.Contains("ff5a9a") || n.Contains("ffd040") || n.Contains("40d8ff")) r.enabled = false; }
        Vector3 f = new Vector3(0, .742f, .588f), k = new Vector3(0, .978f, -.575f); b.pf = Kit.Node(d.transform, f, "playfield").transform; b.pf.localRotation = Quaternion.LookRotation((k - f).normalized, Vector3.up); b.Table(); b.fx = Kit.Node(d.transform, new Vector3(0, 1, 0), "snd").AddComponent<AudioSource>(); b.fx.spatialBlend = .7f; b.fx.minDistance = 1.2f; b.fx.maxDistance = 14; b.fx.rolloffMode = AudioRolloffMode.Linear;
        b.roll = Sfx.Loop("road", d.transform, Vector3.up, 0, 8); b.roll.pitch = 1.8f; var col = d.AddComponent<BoxCollider>(); col.center = new Vector3(0, .8f, 0); col.size = new Vector3(.66f, 1.6f, 1.36f); Art.Hit(d.transform, new Vector3(0, .9f, .1f), new Vector3(.75f, 1.5f, 1.5f), () => "[E] Jogar Pinball da Hana", _ => b.Sit());
    }
    static Vector3 P3(Vector2 p, float h = 0) { return new Vector3(p.x, h, p.y); }
    Material Glow(string c, float k) { return Kit.NewMat(Kit.Hex(c) * .55f, .6f, 0, Kit.Hex(c) * k, 0); }
    Seg Wall(Vector2 a, Vector2 b, float e = .45f, bool rail = true) { var s = new Seg { a = a, b = b, e = e }; segs.Add(s); if (rail) { var d = b - a; Kit.Box(pf, P3((a + b) / 2, .010f), new Vector3(.005f, .020f, d.magnitude + .005f), Kit.Mat(Kit.Hex("dfe3ee"), .85f, .9f), false, new Vector3(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0)); } return s; }
    void Post(Vector2 p, float r = .006f, string c = "ff8fc0") { Kit.Cyl(pf, P3(p, .011f), r, .022f, Kit.Mat(Kit.Hex(c), .6f), null, false, 12); var s = new Seg { a = p, b = p + Vector2.one * .0001f, e = .6f }; segs.Add(s); }
    void Table()
    {
        // painted playfield
        var art = Kit.Tex("pinball_field", 512, 1024, (u, v) => { float x = u * 2 - 1, y = v * 2.2f; Color c = Color.Lerp(Kit.Hex("3b1470"), Kit.Hex("ff5fa8"), Mathf.Pow(v, 1.4f)); float ray = Mathf.Repeat(Mathf.Atan2(x, y - 1.0f) / Mathf.PI * 9, 1) < .5f ? .10f : 0; c += new Color(ray, ray * .5f, ray); float d = Mathf.Repeat(u * 22, 1) - .5f, e = Mathf.Repeat(v * 46, 1) - .5f; if (d * d + e * e < .05f * (1 - v)) c = Color.Lerp(c, Kit.Hex("7fe6ff"), .45f); float ring = Mathf.Abs(new Vector2(x + .075f, (v - .43f) * 2.2f).magnitude - .34f); if (ring < .018f) c = Kit.Hex("ffe27a"); c.a = 1; return c; }, false);
        var field = Kit.MeshObj(pf, Kit.Make(new List<Vector3> { new Vector3(-.268f, 0, -.005f), new Vector3(-.268f, 0, 1.18f), new Vector3(.268f, 0, 1.18f), new Vector3(.268f, 0, -.005f) }, new List<int> { 0, 1, 2, 0, 2, 3 }, new List<Vector2> { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }), Kit.TexMat(art, .55f, null, new Color(.8f, .8f, .8f), Color.white * .22f), Vector3.zero);
        var dome = new List<Vector2> { new Vector2(-.262f, 0), new Vector2(-.262f, .80f) }; for (int i = 1; i < 22; i++) { float a = Mathf.PI - i / 22f * Mathf.PI; dome.Add(new Vector2(Mathf.Cos(a) * .262f, .80f + Mathf.Sin(a) * .335f)); } dome.Add(new Vector2(.262f, .80f)); dome.Add(new Vector2(.262f, 0)); for (int i = 1; i < dome.Count; i++) Wall(dome[i - 1], dome[i], .35f);
        Wall(new Vector2(.222f, 0), new Vector2(.222f, .78f), .4f); // plunger lane
        foreach (float s in new[] { -1f, 1f }) { System.Func<float, float, Vector2> Q = (u, v) => new Vector2(-.02f + s * (u + .02f) * -1, v); // u given for the left side, mirrored around -.02
            Wall(Q(-.222f, .36f), Q(-.222f, .236f)); Wall(Q(-.222f, .236f), Q(-.128f, .181f), .25f); Post(Q(-.222f, .366f)); var a = Q(-.185f, .355f); var b = Q(-.185f, .262f); var c = Q(-.126f, .218f); Wall(a, b); Wall(b, c, .3f); var k = Wall(a, c, .5f, false); k.kick = 1.15f; k.id = 100 + (s < 0 ? 0 : 1); k.m = Glow("ff9a3c", .5f); var d2 = c - a; Kit.Box(pf, P3((a + c) / 2, .011f), new Vector3(.007f, .018f, d2.magnitude), k.m, false, new Vector3(0, Mathf.Atan2(d2.x, d2.y) * Mathf.Rad2Deg, 0)); foreach (var q in new[] { a, b, c }) Post(q, .005f, "fff0c0"); }
        string[] bc = { "ff4f9e", "ffd23c", "46d9ff" }; Vector2[] bp = { new Vector2(-.105f, .80f), new Vector2(.065f, .80f), new Vector2(-.02f, .675f) }; for (int i = 0; i < 3; i++) { var m = Glow(bc[i], .8f); Kit.Cyl(pf, P3(bp[i], .012f), .034f, .024f, Kit.Mat(Color.white, .7f), null, false, 28); var cap = Kit.Cyl(pf, P3(bp[i], .029f), .040f, .010f, m, null, false, 28).transform; bumps.Add(new Bump { c = bp[i], r = .036f, cap = cap, m = m }); }
        foreach (float u in new[] { -.14f, -.06f, .02f, .10f }) Wall(new Vector2(u, .93f), new Vector2(u, .985f), .4f); for (int i = 0; i < 3; i++) { laneM[i] = Glow("9af0b0", .1f); Kit.Cyl(pf, P3(new Vector2(LaneU[i], .957f), .0015f), .013f, .003f, laneM[i], null, false, 18); }
        for (int i = 0; i < 6; i++) { bool l = i < 3; float v = .60f - (i % 3) * .058f; var a = new Vector2(l ? -.250f : .211f, v + .021f); var b = new Vector2(a.x, v - .021f); litM[i] = Glow("ffe27a", .08f); var s = new Seg { a = a, b = b, e = .55f, id = i, m = litM[i] }; segs.Add(s); Kit.Box(pf, P3((a + b) / 2, .013f), new Vector3(.006f, .024f, .040f), litM[i], false); letter[i] = Kit.Text(pf, P3(new Vector2(l ? -.222f : .182f, v), .002f), Word[i].ToString(), .030f, new Color(1, 1, 1, .5f), new Vector3(90, 0, 0)); }
        holeM = Glow("ffb347", .7f); Kit.Cyl(pf, P3(Hole, .0012f), .021f, .0024f, holeM, null, false, 24); Kit.Cyl(pf, P3(Hole, .0028f), .016f, .001f, Kit.Mat(Kit.Hex("180818"), .3f), null, false, 24); Kit.Text(pf, P3(Hole + new Vector2(0, -.038f), .002f), "CARAMELO", .014f, Kit.Hex("ffe9b0"), new Vector3(90, 0, 0));
        for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; var f = fl[i] = new Flip { p = new Vector2(-.02f + s * .098f, .172f), side = s, ang = Rest }; f.t = Kit.Node(pf, P3(f.p, .012f), "flipper").transform; var m = Glow("ff5fa8", .5f); Kit.Cone(f.t, new Vector3(0, 0, .040f), .0095f, .0060f, .078f, m, new Vector3(90, 0, 0), 14); Kit.Ball(f.t, Vector3.zero, Vector3.one * .021f, m); Kit.Ball(f.t, new Vector3(0, 0, .079f), Vector3.one * .013f, m); }
        plunger = Kit.Cyl(pf, P3(new Vector2(.242f, .018f), .012f), .010f, .030f, Kit.Mat(Kit.Hex("d8dde8"), .85f, .9f), new Vector3(90, 0, 0), false, 14).transform; Kit.Text(pf, P3(new Vector2(-.02f, .395f), .0015f), "OFICINA\nDO VOVÔ", .034f, new Color(1, .95f, .6f, .85f), new Vector3(90, 0, 0)); Pose();
    }
    const float Rest = -30, Up = 32;
    Vector2 Tip(Flip f, float a) { float r = a * Mathf.Deg2Rad; return f.p + new Vector2(-f.side * Mathf.Cos(r), Mathf.Sin(r)) * .079f; }
    void Pose() { foreach (var f in fl) { var d = Tip(f, f.ang) - f.p; f.t.localRotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y), Vector3.up); } foreach (var b in balls) if (b.t) { b.t.localPosition = P3(b.p, R + .001f); } if (plunger) plunger.localPosition = P3(new Vector2(.242f, .022f - pull * .030f), .012f); }

    // ---------- the game ----------
    void New() { if (!Game.I.Pay(3, "Pinball da Hana")) return; Clear(); score = 0; left = 3; mult = 1; combo = 0; won = rank = 0; for (int i = 0; i < 6; i++) lit[i] = false; for (int i = 0; i < 3; i++) lane[i] = false; st = S.Play; paused = false; Say("Bola 1 de 3"); Snd("coin"); Feed(); Lights(); }
    void Clear() { foreach (var b in balls) if (b.t) Destroy(b.t.gameObject); balls.Clear(); }
    void Feed(bool auto = false) { var b = new Ball { p = new Vector2(.242f, .06f) }; b.t = Kit.Ball(pf, P3(b.p, R), Vector3.one * R * 2, Kit.Mat(Kit.Hex("e8ecf4"), .97f, 1f, null, 0)).transform; balls.Add(b); saveT = 11; if (auto) b.v = new Vector2(0, 2.35f); }
    void Say(string s) { msg = s; msgT = Time.time + 1.9f; } void Snd(string n, float v = .8f) { ArcSound.Play(fx, n, v * Settings.SfxVol); }
    void Add(int n) { if (tiltT > 0) return; combo = comboT > 0 ? Mathf.Min(combo + 1, 20) : 1; comboT = 2.2f; score += n * mult + (combo > 5 ? combo * 10 : 0); }
    void Lights() { for (int i = 0; i < 6; i++) { litM[i].SetColor("_Emission", Kit.Hex("ffe27a") * (lit[i] ? 1.9f : .08f)); letter[i].color = lit[i] ? Kit.Hex("ffe27a") : new Color(1, 1, 1, .45f); } for (int i = 0; i < 3; i++) laneM[i].SetColor("_Emission", Kit.Hex("9af0b0") * (lane[i] ? 1.9f : .1f)); }
    void Hit(Seg s, Ball b)
    {
        if (s.id >= 100) { s.glow = 1; Snd("jump", .5f); Add(10); return; } if (s.id < 0) return; if (!lit[s.id]) { lit[s.id] = true; Snd("item"); Add(250); Lights(); int n = 0; foreach (var l in lit) if (l) n++; if (n == 6) { for (int i = 0; i < 6; i++) lit[i] = false; letters6 = true; Snd("power"); Say("FUSCÃO! MULTIBOLA!"); Add(5000); Feed(true); holeCd = .6f; Lights(); StoryBus.Fire("pinball_multiball"); } } else { Add(50); Snd("ui", .5f); }
    }
    void Step(float dt)
    {
        foreach (var f in fl) { float to = f.on && tiltT <= 0 ? Up : Rest, o = f.ang; f.ang = Mathf.MoveTowards(f.ang, to, (f.on ? 1500 : 900) * dt); f.w = (f.ang - o) / dt * Mathf.Deg2Rad; }
        for (int i = balls.Count - 1; i >= 0; i--)
        {
            var b = balls[i]; if (b.held > 0) { b.held -= dt; b.p = Hole; b.v = Vector2.zero; if (b.held <= 0) { b.v = new Vector2(Random.Range(-.5f, .5f), -1.0f); Snd("jump"); holeCd = 1; } continue; }
            b.v.y -= G * dt; b.v *= 1 - .10f * dt; float sp = b.v.magnitude; if (sp > 4.2f) b.v *= 4.2f / sp; b.p += b.v * dt;
            if (b.lane) { if (b.p.x < .20f || b.p.y > .90f && b.p.x < .235f) b.lane = false; if (b.p.y < .045f) { b.p.y = .045f; if (b.v.y < 0) b.v.y *= -.15f; } }
            else { // one-way gate at the top of the plunger lane
                Line(b, new Vector2(.222f, .78f), new Vector2(.262f, .835f), .3f, 0); }
            foreach (var s in segs) if (Line(b, s.a, s.b, s.e, s.kick)) Hit(s, b);
            foreach (var q in bumps) { var d = b.p - q.c; float m = d.magnitude; if (m < q.r + R) { d /= Mathf.Max(m, 1e-5f); b.p = q.c + d * (q.r + R); float vn = Vector2.Dot(b.v, d); b.v += d * (-vn + Mathf.Max(1.25f, -vn * .9f)); q.glow = 1; Snd("hit", .45f); Add(100); } }
            foreach (var f in fl) Bat(b, f);
            for (int k = 0; k < 3; k++) if (Mathf.Abs(b.p.x - LaneU[k]) < .018f && Mathf.Abs(b.p.y - .957f) < .012f && !lane[k]) { lane[k] = true; Snd("ui"); Add(150); if (lane[0] && lane[1] && lane[2]) { lane[0] = lane[1] = lane[2] = false; mult = Mathf.Min(mult + 1, 6); Say("Multiplicador x" + mult); Snd("line"); } Lights(); }
            if (holeCd <= 0 && (b.p - Hole).magnitude < .013f && b.v.magnitude < 1.5f) { b.held = 1.1f; Snd("level", .6f); int v = letters6 ? 3000 : 1000; Add(v); Say("Caramelo achou! +" + v * mult); saveT = Mathf.Max(saveT, 4); }
            b.still = b.v.magnitude < .03f && !b.lane ? b.still + dt : 0; if (b.still > 2.5f) { b.v = new Vector2(Random.Range(-.6f, .6f), .9f); b.still = 0; }
            if (b.p.y < -.01f || Mathf.Abs(b.p.x) > .30f || b.p.y > 1.2f) { Destroy(b.t.gameObject); balls.RemoveAt(i); Drain(); }
        }
    }
    void Drain()
    {
        if (balls.Count > 0) { if (balls.Count == 1) Say("Só uma bola agora"); letters6 = false; return; } letters6 = false; if (saveT > 0 && tiltT <= 0) { Say("Bola salva!"); Feed(); Snd("coin", .6f); return; }
        left--; tiltT = 0; mult = 1; Snd("miss"); if (left > 0) { Say("Bola " + (4 - left) + " de 3"); Feed(); return; } Finish();
    }
    void Finish() { st = S.Over; overT = 0; rank = ArcadeSave.Submit("pinball", 2500, score); won = score <= 0 ? 0 : Mathf.Clamp(score / 2500 + (rank == 1 ? 15 : rank > 0 ? 5 : 0), 1, 120); if (won > 0) ArcadeSave.AddTickets(won); StoryBus.Fire("arcade:pinball", score / 10f); if (rank == 1) StoryBus.Fire("arcade_record:pinball", score); Snd(rank > 0 ? "level" : "beep"); }
    static bool Near(Vector2 p, Vector2 a, Vector2 b, float r, out Vector2 n, out float d, out float k) { var ab = b - a; k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude)); var q = p - (a + ab * k); d = q.magnitude; n = d > 1e-6f ? q / d : new Vector2(-ab.y, ab.x).normalized; return d < r; }
    bool Line(Ball b, Vector2 p, Vector2 q, float e, float kick) { Vector2 n; float d, k; if (!Near(b.p, p, q, R + .0025f, out n, out d, out k)) return false; b.p += n * (R + .0025f - d); float vn = Vector2.Dot(b.v, n); if (vn >= 0) return false; bool hard = vn < -.12f; b.v -= n * vn * (1 + (hard ? e : 0)); if (kick > 0 && hard) { b.v += n * kick; return true; } return hard; }
    void Bat(Ball b, Flip f)
    {
        var tip = Tip(f, f.ang); Vector2 n; float d, k; float r0 = R + Mathf.Lerp(.0095f, .0062f, Mathf.Clamp01(Vector2.Dot(b.p - f.p, tip - f.p) / (tip - f.p).sqrMagnitude)); if (!Near(b.p, f.p, tip, r0, out n, out d, out k)) return; b.p += n * (r0 - d); var arm = (tip - f.p) * k; float w = f.w * -f.side * -1; /* turning speed: positive lifts the tip */ Vector2 surf = new Vector2(-arm.y, arm.x) * (f.side < 0 ? 1 : -1) * f.w; float vn = Vector2.Dot(b.v - surf, n); if (vn >= 0) return; float e = f.w > 1 ? .55f : .28f; b.v -= n * vn * (1 + e); if (f.w > 1) Snd("ui", .2f);
    }

    void Update()
    {
        foreach (var q in bumps) { q.glow = Mathf.MoveTowards(q.glow, 0, Time.deltaTime * 5); q.cap.localScale = new Vector3(.040f, .010f, .040f) * (1 + q.glow * .10f); q.m.SetColor("_Emission", q.m.color * (1.2f + q.glow * 5)); } foreach (var s in segs) if (s.id >= 100) { s.glow = Mathf.MoveTowards(s.glow, 0, Time.deltaTime * 6); s.m.SetColor("_Emission", Kit.Hex("ff9a3c") * (.4f + s.glow * 3)); }
        if (!Seated || paused || Game.I.paused) { roll.volume = 0; return; } float dt = Mathf.Min(Time.deltaTime, .05f); saveT -= dt; tiltT -= dt; comboT -= dt; holeCd -= dt; nudge = Mathf.MoveTowards(nudge, 0, dt * .45f); if (st != S.Play) { overT += dt; if (Input.GetKeyDown(KeyCode.Space) && (st == S.Idle || overT > .8f) || Bot && overT > 1.5f) New(); return; }
        fl[0].on = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.LeftShift) || Input.GetMouseButton(0); fl[1].on = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.RightShift) || Input.GetMouseButton(1); if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)) Sfx.Play("switch", .5f);
        if (Bot) foreach (var f in fl) { f.on = false; foreach (var b in balls) { float x = (b.p.x - f.p.x) * -f.side; if (x > .01f && x < .085f && b.p.y < .205f && b.p.y > .12f && b.v.y < .2f) f.on = true; } }
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) { nudge += .42f; foreach (var b in balls) if (!b.lane) b.v += new Vector2(Random.Range(-.35f, .35f), .45f); Snd("hit", .3f); if (nudge > 1) { tiltT = 6; Say("TILT!"); Snd("boom", .5f); } }
        Ball wait = null; foreach (var b in balls) if (b.lane && b.p.y < .07f && b.v.magnitude < .2f) wait = b; if (Input.GetKey(KeyCode.Space) || Bot && wait != null && pull < .82f) pull = Mathf.Min(1, pull + dt * .9f); else if (pull > 0) { if (wait != null) { wait.v = new Vector2(0, .9f + pull * 1.75f); Sfx.Play("spring", .8f); saveT = 11; } pull = 0; }
        acc += dt; int guard = 0; while (acc > 1 / 960f && guard++ < 60) { acc -= 1 / 960f; Step(1 / 960f); if (st != S.Play) break; } if (guard >= 60) acc = 0; Pose(); float top = 0; foreach (var b in balls) if (b.held <= 0) top = Mathf.Max(top, b.v.magnitude); roll.volume = Mathf.Clamp01(top * .10f) * Settings.SfxVol;
    }
    void LateUpdate() { SeatCam(); }
    protected override void OnSit() { sway = 0; if (st == S.Over) st = S.Idle; paused = false; overT = 0; }
    protected override void OnLeave() { if (st == S.Play) { if (score > 0) Finish(); st = S.Idle; } Clear(); pull = 0; paused = false; roll.volume = 0; foreach (var f in fl) { f.on = false; f.ang = Rest; } Pose(); }
    public bool OnEscape() { if (st == S.Play) { paused = !paused; return true; } return false; }
    protected override bool Money { get { return st != S.Play; } }
    protected override void View() { float sh = nudge > .3f ? .004f : 0; eye = pf.TransformPoint(new Vector3(Random.Range(-sh, sh), 1.02f, -.20f)); look = pf.TransformPoint(new Vector3(0, 0, .50f)); fov = 47; }
    protected override void Overlay()
    {
        if (paused) { UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.08f, .02f, .1f, .55f)); var r = new Rect(710, 370, 500, 320); UI.Panel(r); UI.T(new Rect(r.x, r.y + 26, r.width, 54), "Pinball pausado", UI.H2, 34, TextAnchor.MiddleCenter); if (UI.Button(new Rect(r.x + 50, r.y + 104, 400, 72), "Continuar", true, true, "play_arrow")) paused = false; if (UI.Button(new Rect(r.x + 50, r.y + 190, 400, 72), "Sair do pinball", false, true, "logout")) Leave(); return; }
        var c = new Rect(60, 60, 400, st == S.Play ? 220 : 170); UI.Soft(c, .95f); UI.T(new Rect(c.x + 24, c.y + 14, 350, 34), "PONTOS", UI.Bold, 19, null, UI.Pink); UI.T(new Rect(c.x + 24, c.y + 40, 350, 70), score.ToString("N0", new System.Globalization.CultureInfo("pt-BR")), UI.H1, 54, TextAnchor.MiddleLeft, UI.Yellow); if (st == S.Play) { UI.T(new Rect(c.x + 24, c.y + 116, 350, 32), "Bola " + (4 - left) + " de 3     x" + mult + (combo > 5 ? "     combo " + combo : ""), UI.Bold, 21); if (saveT > 0) UI.T(new Rect(c.x + 24, c.y + 150, 350, 30), "bola protegida", UI.Small, 18, null, UI.Green); if (tiltT > 0) UI.T(new Rect(c.x + 24, c.y + 178, 350, 30), "TILT: palhetas desligadas", UI.Small, 18, null, UI.Red); } else UI.T(new Rect(c.x + 24, c.y + 116, 350, 32), ArcadeSave.Tickets + " tíquetes", UI.Bold, 21, null, UI.Pink);
        if (Time.time < msgT) UI.Outline(new Rect(460, 150, 1000, 80), msg, UI.H1, UI.Yellow, UI.Plum, 52, TextAnchor.MiddleCenter, 4);
        if (st == S.Over) { var t = ArcadeSave.Table("pinball", 2500); var r = new Rect(1440, 180, 420, 420); UI.Panel(r); UI.T(new Rect(r.x, r.y + 18, r.width, 46), "Recordes", UI.H2, 30, TextAnchor.MiddleCenter); for (int i = 0; i < t.Count && i < 6; i++) { bool me = rank == i + 1; UI.T(new Rect(r.x + 34, r.y + 74 + i * 42, 200, 38), (i + 1) + "º  " + t[i].name, UI.Bold, 22, null, me ? UI.Yellow : UI.Cream); UI.T(new Rect(r.x + 200, r.y + 74 + i * 42, 190, 38), t[i].score.ToString("N0"), UI.Bold, 22, TextAnchor.UpperRight, me ? UI.Yellow : UI.Cream); } if (won > 0) UI.T(new Rect(r.x, r.y + 346, r.width, 40), "+" + won + " tíquetes!", UI.Bold, 25, TextAnchor.MiddleCenter, UI.Pink); }
        if (st == S.Play) { Hint("[A] [D] Palhetas"); Hint("segure [Espaço] Lançar"); Hint("[W] Cutucar"); Hint("[Esc] Pausa", () => OnEscape()); } else { Hint("[Espaço] Jogar  •  R$ 3", New, true); } Hint("[E] Sair", Leave);
    }
}
