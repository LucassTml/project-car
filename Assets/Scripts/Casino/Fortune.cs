using UnityEngine;

/// "Roda da Fortuna": a big vertical wheel with the 25 animals of the jogo do bicho.
/// You bet by putting chips on the animal tiles of the counter in front of the wheel. Each animal fills 1/25 of the wheel and pays 23x its stake, so the return is 23/25 = 92 %.
[DefaultExecutionOrder(200)]
public class Fortune : Seat
{
    const int N = 25, Pays = 23, MaxTotal = 1000; const float Seg = 360f / N, T = 7.5f, R = 1.5f; int picks, result = -1, shown = -1, peg; float t = -1, ang, from, dist, flap; string msg = ""; float msgT; Transform wheel, flapper, tr; readonly ChipStack[] chips = new ChipStack[N]; int hover = -1, den = 1; public static Fortune I;
    static Vector3 P(float r, float deg, float z) { float a = deg * Mathf.Deg2Rad; return new Vector3(-Mathf.Sin(a) * r, Mathf.Cos(a) * r, z); } // clockwise from the top for a viewer on +Z
    public static void Build(Transform stat, Transform dyn, Vector3 at)
    {
        Transform s = Kit.Node(stat, at, "fortune").transform, d = Kit.Node(dyn, at, "fortune").transform; var m = d.gameObject.AddComponent<Fortune>(); Material gold = Art.Gold; const float Y = 1.95f;
        var c = Kit.Node(s, Vector3.zero, "stand"); var p = c.transform; Kit.Box(p, new Vector3(0, .1f, .1f), new Vector3(3.5f, .2f, .9f), Art.WoodM, false); Kit.Box(p, new Vector3(0, .21f, .1f), new Vector3(3.54f, .025f, .94f), gold, false); foreach (int q in new[] { -1, 1 }) { Kit.Box(p, new Vector3(q * .75f, .95f, -.16f), new Vector3(.18f, 1.9f, .16f), Art.WoodM, false, new Vector3(0, 0, q * 16)); Kit.Cyl(p, new Vector3(q * 1.62f, .75f, .4f), .05f, 1.1f, gold); Kit.Ball(p, new Vector3(q * 1.62f, 1.36f, .4f), Vector3.one * .16f, Art.PinkGlow); }
        Kit.Cyl(p, new Vector3(0, Y, -.06f), 1.72f, .1f, Kit.Mat(Art.Plum, .6f), new Vector3(90, 0, 0), false, 48); Kit.Torus(p, new Vector3(0, Y, -.01f), 1.7f, .035f, gold, new Vector3(90, 0, 0)); Kit.Box(p, new Vector3(0, Y + 1.74f, .02f), new Vector3(.2f, .22f, .16f), gold, false); Art.Merge(c);
        Art.Neon(s, new Vector3(0, 4.03f, .02f), "RODA DA FORTUNA", .27f, Kit.Hex("ffe08a")); Marquee.Ring(d, new Vector3(0, Y, 0), 1.61f, 40, .026f, Kit.Hex("ffd27a"));
        m.wheel = Kit.Node(d, new Vector3(0, Y, .06f), "wheel").transform; Color[] cols = { Kit.Hex("c43a78"), Kit.Hex("6a2a86"), Kit.Hex("e0a53c"), Kit.Hex("2f7f95") }; var wedge = new Art.MB[4]; for (int i = 0; i < 4; i++) wedge[i] = new Art.MB(); var icons = new Art.MB(); var line = new Art.MB(); var solid = Kit.Node(m.wheel, Vector3.zero, "solid");
        for (int i = 0; i < N; i++)
        {
            float a = i * Seg, a0 = a - Seg / 2, a1 = a + Seg / 2; var w = wedge[i == N - 1 ? 3 : i % 3]; w.Poly(Vector3.zero, P(R, a0, 0), P(R, a, 0), P(R, a1, 0)); line.Poly(P(.2f, a0 - .9f, .004f), P(R, a0 - .3f, .004f), P(R, a0 + .3f, .004f), P(.2f, a0 + .9f, .004f));
            Vector3 mid = P(1.24f, a, .012f), o = P(1, a, 0), rt = new Vector3(-o.y, o.x, 0); var uv = Art.AnimalUV(i); Vector2 uc = uv.center; const int K = 18; // round badge, upright when it reaches the top
            for (int k = 0; k < K; k++) { float b0 = k * 2 * Mathf.PI / K, b1 = (k + 1) * 2 * Mathf.PI / K; icons.Tri(mid, uc, mid + (rt * Mathf.Sin(b0) + o * Mathf.Cos(b0)) * .165f, uc + new Vector2(Mathf.Sin(b0), Mathf.Cos(b0)) * .096f, mid + (rt * Mathf.Sin(b1) + o * Mathf.Cos(b1)) * .165f, uc + new Vector2(Mathf.Sin(b1), Mathf.Cos(b1)) * .096f); }
            Kit.Cyl(solid.transform, P(R - .03f, a0, .035f), .014f, .07f, gold, new Vector3(90, 0, 0), false, 8); Kit.Text(m.wheel, P(.92f, a, .012f), (i + 1).ToString(), .12f, Color.white, new Vector3(0, 180, -a));
        }
        for (int i = 0; i < 4; i++) Kit.MeshObj(solid.transform, wedge[i].Build(), Kit.Mat(cols[i], .45f, 0, cols[i] * .22f, 0), Vector3.zero); Kit.MeshObj(solid.transform, icons.Build(), Kit.TexMat(Art.Animals(), .3f, null, null, Color.white * .3f), Vector3.zero); Kit.MeshObj(solid.transform, line.Build(), gold, Vector3.zero);
        Kit.Torus(solid.transform, Vector3.zero, R, .03f, gold, new Vector3(90, 0, 0)); Kit.Cyl(solid.transform, new Vector3(0, 0, .02f), .3f, .06f, gold, new Vector3(90, 0, 0), false, 32); Art.Flower(solid.transform, new Vector3(0, 0, .07f), .26f, Kit.Mat(Art.Pink, .4f, 0, Art.Pink * .3f, 0), gold); Art.Merge(solid);
        m.flapper = Kit.Node(d, new Vector3(0, Y + R + .17f, .1f), "flapper").transform; Kit.Cone(m.flapper, new Vector3(0, -.12f, 0), .012f, .055f, .24f, Kit.Mat(Art.Red, .6f, 0, Art.Red * .3f, 0), null, 4); Kit.Ball(m.flapper, Vector3.zero, Vector3.one * .1f, gold);
        // betting counter: 25 animal tiles, 13 + 12, on a sloped top in front of the wheel
        I = m; m.tr = Kit.Node(d, new Vector3(0, .93f, 1.62f), "desk", new Vector3(24, 0, 0)).transform; var dk = Kit.Node(s, Vector3.zero, "desk"); var q0 = dk.transform; Kit.Box(q0, new Vector3(0, .42f, 1.55f), new Vector3(2.7f, .84f, .42f), Art.WoodM, false); Kit.Box(q0, new Vector3(0, .05f, 1.55f), new Vector3(2.8f, .1f, .52f), gold, false); for (int i = 0; i < 5; i++) { Kit.Box(q0, new Vector3(-1.06f + i * .53f, .47f, 1.77f), new Vector3(.46f, .58f, .02f), gold, false); Kit.Box(q0, new Vector3(-1.06f + i * .53f, .47f, 1.776f), new Vector3(.43f, .55f, .02f), Kit.Mat(Art.PlumL, .5f), false); } Kit.Box(q0, new Vector3(0, .895f, 1.62f), new Vector3(2.9f, .05f, .74f), Art.WoodM, false, new Vector3(24, 0, 0)); Art.Merge(dk);
        var tiles = new Art.MB(); for (int i = 0; i < N; i++) { var c0 = Tile(i); var uv = Art.AnimalUV(i); float w = TS * .47f; tiles.Tri(c0 + new Vector3(w, 0, -w), new Vector2(uv.xMin, uv.yMax), c0 + new Vector3(w, 0, w), new Vector2(uv.xMin, uv.yMin), c0 + new Vector3(-w, 0, w), new Vector2(uv.xMax, uv.yMin)); tiles.Tri(c0 + new Vector3(w, 0, -w), new Vector2(uv.xMin, uv.yMax), c0 + new Vector3(-w, 0, w), new Vector2(uv.xMax, uv.yMin), c0 + new Vector3(-w, 0, -w), new Vector2(uv.xMax, uv.yMax)); Kit.Text(m.tr, c0 + new Vector3(0, .001f, w + .017f), (i + 1).ToString("00") + " " + Art.Bichos[i].n, .0185f, Kit.Hex("ffe9c4"), new Vector3(90, 180, 0)); m.chips[i] = new ChipStack(m.tr, c0 + new Vector3(-.05f, .002f, .045f)); }
        var tm = tiles.Build(); var ti = tm.triangles; System.Array.Reverse(ti); tm.triangles = ti; tm.RecalculateNormals(); Kit.MeshObj(m.tr, tm, Kit.TexMat(Art.Animals(), .35f, null, new Color(.92f, .92f, .92f)), Vector3.zero); for (int i = 0; i < 6; i++) Cards.Pile(m.tr, BankAt(i), i, 5); m.Turn();
        Art.Hit(d, new Vector3(0, .5f, 1.6f), new Vector3(2.8f, 1, .7f), () => "[E] Jogar na Roda da Fortuna", _ => m.Sit(), 3); var bc = Kit.Node(d, new Vector3(0, 1.9f, .05f), "solid").AddComponent<BoxCollider>(); bc.size = new Vector3(3.5f, 3.8f, .8f);
    }
    const float TS = .193f; static Vector3 Tile(int i) { return new Vector3((i < 13 ? 6 - i : 18.5f - i) * (TS + .008f), .004f, i < 13 ? -.235f : -.0f); } static Vector3 BankAt(int i) { return new Vector3(.375f - i * .15f, .002f, .245f); }
    // rotating by +Z turns the wheel clockwise for the viewer; animal i is under the pointer when ang = -i*Seg
    void Turn() { wheel.localEulerAngles = new Vector3(0, 0, Mathf.Repeat(ang, 360)); flapper.localEulerAngles = new Vector3(0, 0, -flap); }
    void Update()
    {
        if (flap > 0) { flap = Mathf.Max(0, flap - Time.deltaTime * 160); if (t < 0) Turn(); } if (t < 0) return; t += Time.deltaTime; float x = Mathf.Clamp01(t / T);
        ang = from + dist * (1 - Mathf.Pow(1 - x, 2.4f)); int k = Mathf.FloorToInt((ang + Seg / 2) / Seg); if (k != peg) { peg = k; flap = 24; Sfx.At("tick", flapper.position, .9f); } Turn(); if (t >= T) { t = -1; ang = Mathf.Repeat(ang, 360); Settle(); }
    }
    void Go()
    {
        if (t >= 0 || picks == 0) return; int total = 0; foreach (var c in chips) total += c.Value; if (!Casino.Take(total, "Roda da Fortuna")) return; result = Random.Range(0, N); shown = -1; from = ang; float end = -result * Seg + Random.Range(-.38f, .38f) * Seg; dist = Mathf.Repeat(end - from, 360) + 360 * 5; peg = Mathf.FloorToInt((ang + Seg / 2) / Seg); t = 0; Sfx.At("spin", wheel.position); Note("Lá vai a roda...");
    }
    public void TestBet() { den = 1; Add(3); Add(17); den = 2; Add(9); Add(9); Go(); }
    void Note(string s) { msg = s; msgT = Time.time + 3.5f; }
    int Total { get { int v = 0; foreach (var c in chips) v += c.Value; return v; } }
    // once per paid spin; the chips are locked while the wheel turns
    void Settle()
    {
        shown = result; string n = Art.Bichos[result].n; int v = chips[result].Value; if (v > 0) { float w = v * Pays; Note("Deu " + n + "!  Você recebeu " + Game.Brl(w)); Casino.Give(w, "Roda da Fortuna (" + n + ")"); Sfx.Play("win"); StoryBus.Fire("fortune_win", w); if (!Seated) Game.I.Say(msg, Art.GoldC); Casino.Bar.Say("Deu " + n + "! Eu SABIA! Sonhei com isso!", "Joy", !Seated); } else { Note("Deu " + n + "... quem sabe na próxima!"); Sfx.Play("lose"); }
        foreach (var c in chips) c.Clear(new Vector3(0, .1f, v > 0 ? .5f : -.6f), .8f); picks = 0;
    }
    void Add(int i) { if (t >= 0) return; int v = Cards.Val[den], tot = Total; if (tot + v > MaxTotal) { Note("Limite: R$ 1.000 por rodada"); Sfx.Play("error"); return; } if (tot + v > Game.I.money) { Note("Você não tem tudo isso na carteira"); Sfx.Play("error"); return; } if (chips[i].Value == 0) picks++; chips[i].Add(den, BankAt(den)); shown = -1; }
    protected override void OnSit() { sway = 6; Casino.Bar.Say("Vai no bicho! Que bicho você sonhou hoje?", "Fun", false); }
    protected override void OnLeave() { if (t < 0) { foreach (var c in chips) c.Clear(BankAt(0)); picks = 0; } }
    protected override void View() { var p = transform; if (t >= 0 || shown >= 0 && Time.time < msgT) { eye = p.TransformPoint(new Vector3(0, 1.8f, 4.3f)); look = p.TransformPoint(new Vector3(0, 1.98f, 0)); fov = 50; } else { eye = p.TransformPoint(new Vector3(0, 2.0f, 2.72f)); look = p.TransformPoint(new Vector3(0, 1.06f, 1.42f)); fov = 62; } }
    void LateUpdate() { SeatCam(); if (!Seated || Game.I.paused) return; hover = -1; int bank = -1; Vector3 m; for (int i = 0; i < 6; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) den = i; if (t < 0 && MouseOn(tr, .01f, out m)) { for (int i = 0; i < N; i++) { var c = Tile(i); if (Mathf.Abs(m.x - c.x) < TS / 2 && Mathf.Abs(m.z - c.z) < TS / 2 + .02f) hover = i; } for (int i = 0; i < 6; i++) if ((m - BankAt(i)).magnitude < .06f) bank = i; if (Click()) { if (bank >= 0) { den = bank; Sfx.Play("chips", .6f); } else if (hover >= 0) Add(hover); } if (Click(1) && hover >= 0 && chips[hover].Value > 0) { chips[hover].Pop(BankAt(0)); if (chips[hover].Value == 0) picks--; } } if (Input.GetKeyDown(KeyCode.Space)) Go(); }
    protected override void Overlay()
    {
        if (Time.time < msgT) { float w = TextW(msg, 34) + 70; PillAt(new Rect(960 - w / 2, 912, w, 62), msg, 34, Ink, UI.Yellow); } if (t < 0) { for (int i = 0; i < N; i++) if (chips[i].Value > 0) Tag(tr.TransformPoint(chips[i].pos), "R$ " + chips[i].Value, 18, UI.Yellow, null, -26); if (hover >= 0) Tag(tr.TransformPoint(Tile(hover) + new Vector3(0, 0, -.09f)), Art.Bichos[hover].n + "  •  paga " + Pays + "x", 20); Tag(tr.TransformPoint(BankAt(den) + Vector3.up * .05f), "R$ " + Cards.Val[den] + " na mão", 20, UI.Yellow, null, -18); Hint("Clique nos bichos para apostar"); if (picks > 0) Hint("[Espaço] Girar  (R$ " + Total + ")", Go, true); } Hint("[E] Sair", Leave);
    }
}
