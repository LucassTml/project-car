using System.Collections.Generic;
using UnityEngine;

/// "Rodovia 86": pseudo-3D sprint against the clock from the hills to the beach and into the night.
public class GameRodovia : MiniGame
{
    public override string Id { get { return "rodovia"; } } public override string Title { get { return "Rodovia 86"; } } public override string Keys { get { return "[A][D] Virar   [W] Acelerar   [S] Frear"; } } public override int TicketScale { get { return 700; } }
    class Seg { public float curve, y; public Spr s; public float sx; public bool check; public float px, py, pw; public int clip; } class Tr { public float z, x, sp; public Spr s; public float w; public bool passed; }
    const int N = 3200, L = 200, View = 110, Zone = 640; const float RW = 2000, CamH = 1050, Depth = .92f, Max = 13000; readonly Seg[] seg = new Seg[N]; readonly List<Tr> cars = new List<Tr>(); float pos, x, speed, time, bgx, steer, crash, shake; int lap, passed, zoneN; string note; float noteT;
    static readonly string[] T = { "t_fusca", "t_uno", "t_opala", "t_kombi", "t_truck", "t_moto", "t_fusca2" }; static readonly Color32[][] pal = { new[] { Px.C("5cb85a"), Px.C("52a852"), Px.C("6a6a74"), Px.C("63636d"), Px.C("e04040"), Px.C("f4f4f4") }, new[] { Px.C("d8a868"), Px.C("cc9a5c"), Px.C("7a6278"), Px.C("725a70"), Px.C("ff7a4a"), Px.C("ffe8c0") }, new[] { Px.C("1c2a48"), Px.C("182440"), Px.C("34324a"), Px.C("2e2c44"), Px.C("8a4ae0"), Px.C("ffd84a") } }; static readonly string[] bgs = { "bg_serra", "bg_praia", "bg_noite" }, zn = { "SERRA DO MAR", "ORLA DO PÔR DO SOL", "CIDADE À NOITE" };
    static readonly string[][] deco = { new[] { "s_tree", "s_ipe", "s_ipe2", "s_cow", "s_b1", "s_tree", "s_capy" }, new[] { "s_palm", "s_palm", "s_palm", "s_b2", "s_palm", "s_b3" }, new[] { "s_palm", "s_b4", "s_b2", "s_b3", "s_tree", "s_post" } };
    public override void Begin()
    {
        var r = new System.Random(86); int i = 0; float y = 0; while (i < N) { int len = r.Next(30, 90); float c = r.NextDouble() < .3 ? 0 : (float)(r.NextDouble() * 2 - 1) * 5.5f, h = r.NextDouble() < .35 ? 0 : (float)(r.NextDouble() * 2 - 1) * 2600; if (i < 60) { c = 0; h = 0; } if (i > N - 200) h = -y; float y0 = y; for (int k = 0; k < len && i < N; k++, i++) { float u = k / (float)len; seg[i] = new Seg { curve = c * Mathf.Sin(u * Mathf.PI), y = y = y0 + h * (u * u * (3 - 2 * u)) }; } }
        for (i = 0; i < N; i++) { int z = i / Zone % 3; if (i % Zone == 0 && i > 0) seg[i].check = true; if (Mathf.Abs(seg[i].curve) > 3 && i % 6 == 0) { seg[i].s = Px.S(seg[i].curve > 0 ? "s_r" : "s_l"); seg[i].sx = seg[i].curve > 0 ? -1.35f : 1.35f; } else if (i % 5 == 2) { seg[i].s = Px.S(deco[z][r.Next(deco[z].Length)]); seg[i].sx = (r.Next(2) * 2 - 1) * (1.45f + (float)r.NextDouble() * 1.6f); } }
        cars.Clear(); pos = 0; x = 0; speed = demo ? Max * .7f : 0; time = 45; lap = 0; passed = 0; zoneN = 0; pops.Clear(); crash = 0; note = zn[0]; noteT = 3; for (i = 0; i < 26; i++) Spawn(6000 + i * 5200 + R(0, 2000));
    }
    void Spawn(float z) { var s = Px.S(T[Ri(0, T.Length)]); cars.Add(new Tr { z = z, x = new[] { -.66f, 0, .66f }[Ri(0, 3)], sp = Max * R(.28f, .52f), s = s, w = s.w }); }
    Seg At(int i) { return seg[(i % N + N) % N]; }
    public override void Step(float dt, Inp i)
    {
        float k = speed / Max; var cur = At((int)(pos / L) + 2); steer = Mathf.MoveTowards(steer, (i.l ? -1 : 0) + (i.r ? 1 : 0), dt * 9); if (crash > 0) { crash -= dt; speed = Mathf.MoveTowards(speed, 0, Max * dt * .9f); x = Mathf.MoveTowards(x, 0, dt * .8f); steer = 0; if (crash <= 0) speed = Max * .1f; }
        else { x += steer * dt * 2.1f * Mathf.Min(1, k * 2.2f); x -= dt * 2.1f * k * k * cur.curve * .16f; speed += (i.u || i.a ? Max / 4.2f * (1.25f - k) : i.d ? -Max * .75f : -Max / 7) * dt; if (Mathf.Abs(x) > 1.02f) { if (speed > Max * .32f) speed -= Max * .9f * dt; shake = .3f; } speed = Mathf.Clamp(speed, 0, Max); x = Mathf.Clamp(x, -2.2f, 2.2f); }
        float o = pos; pos += speed * dt; bgx += cur.curve * k * dt * 42; score += (int)(pos / 100) - (int)(o / 100); shake = Mathf.Max(0, shake - dt); int i0 = (int)(o / L) + 3, i1 = (int)(pos / L) + 3; time -= dt; if (noteT > 0) noteT -= dt;
        for (int q = i0 + 1; q <= i1; q++) { var s = At(q); if (s.check || q % N == 0 && q > 0) { zoneN++; float add = Mathf.Max(17, 30 - zoneN * 1.6f); time += add; score += 1500 + (int)time * 20; note = "+" + add.ToString("F0") + "s   " + zn[q % N / Zone % 3]; noteT = 3; S("level"); for (int c = 0; c < 2; c++) Spawn(pos + View * L * 1.5f + R(0, 9000)); } if (s.s != null && crash <= 0 && s.s != post && Mathf.Abs(x - s.sx) < .34f && speed > Max * .15f) { crash = 1.1f; S("crash"); shake = .6f; } }
        for (int c = 0; c < cars.Count; c++)
        {
            var a = cars[c]; a.z += a.sp * dt; float d = a.z - (pos + 620); if (d < -9000) { cars.RemoveAt(c--); Spawn(pos + View * L * 1.3f + R(0, 26000)); continue; } if (d < -500 && !a.passed && speed > a.sp) { a.passed = true; passed++; bool nm = Mathf.Abs(a.x - x) < .62f; score += nm ? 400 : 120; Pop_(nm ? "FINO! +400" : "+120", p.W / 2 + (a.x > x ? 50 : -50), 150, nm ? Yellow : White); if (nm) S("item"); }
            float w = (a.w / 60f + .95f) * .235f; if (crash <= 0 && d > -160 && d < 260 && Mathf.Abs(a.x - x) < w && speed > a.sp) { speed = a.sp * .5f; a.z += 300; S("hit"); shake = .4f; time -= 1; Pop_("-1s", p.W / 2, 140, Red); }
        }
        Pops(dt); if (time <= 0 && !over) { time = 0; if (speed < 300 || demo) over = true; else { speed = Mathf.Max(0, speed - Max * dt * .6f); if (speed < 400) over = true; } }
    }
    static readonly Spr post = Px.S("s_post"), P0 = Px.S("p86_0"), P1 = Px.S("p86_1"), P2 = Px.S("p86_2"), P3 = Px.S("p86_3"), P4 = Px.S("p86_4");
    public override void Render()
    {
        int W = p.W, H = p.H, b0 = (int)(pos / L); int zone = (b0 + 4) % N / Zone % 3; var c = pal[zone]; float frac = pos / L - b0; var pl = At(b0 + 3); float camY = CamH + Mathf.Lerp(At(b0 + 2).y, At(b0 + 3).y, frac); var bgS = Px.S(bgs[zone]); p.Clear(zone == 0 ? Px.C("3a7fd0") : zone == 1 ? Px.C("4a2a78") : Px.C("0c0a24")); int hor = H / 2 - 4; p.Strip(bgS, bgx, hor - bgS.h + 6 + (int)Mathf.Clamp(-(At(b0 + 30).y - camY + CamH) * .004f, -14, 14)); p.Rect(0, hor + 4, W, H, c[0]);
        float cx = 0, dx = -At(b0).curve * frac; int maxy = H; for (int n = 0; n < View; n++)
        {
            var s = At(b0 + n); float z0 = n * L - frac * L; if (n > 0) { float sc = Depth / z0; s.px = W / 2 + sc * (-x * RW + cx) * W / 2; s.py = hor + 4 - sc * (s.y - camY) * H / 2 * 1.05f; s.pw = sc * RW * W / 2; } cx += dx; dx += s.curve; s.clip = maxy; if (n < 2) continue; var a = At(b0 + n - 1); if (n == 2) { }
            float y1 = n == 1 ? H : a.py, y0 = s.py; if (y0 >= maxy || y0 >= y1) continue; int ya = Mathf.Max(0, Mathf.CeilToInt(y0)), yb = Mathf.Min(maxy, n == 2 ? H : Mathf.CeilToInt(y1)); bool alt = (b0 + n) / 4 % 2 == 0;
            for (int y = ya; y < yb; y++) { float u = Mathf.Clamp((y - y0) / Mathf.Max(.001f, y1 - y0), 0, 6); float mx = Mathf.LerpUnclamped(s.px, a.px, u), mw = Mathf.LerpUnclamped(s.pw, a.pw, u); p.Rect(0, y, W, 1, c[alt ? 0 : 1]); int x0 = (int)(mx - mw), x1 = (int)(mx + mw), rw = Mathf.Max(1, (int)(mw * .09f)); p.Rect(x0 - rw, y, x1 - x0 + rw * 2, 1, alt ? c[4] : White); p.Rect(x0, y, x1 - x0, 1, s.check ? (((int)((y * 7 + 3) / 9) & 1) == 0 ? White : Dark) : c[alt ? 2 : 3]); if (alt) { int lw = Mathf.Max(1, (int)(mw * .022f)); p.Rect((int)(mx - mw * .33f), y, lw, 1, c[5]); p.Rect((int)(mx + mw * .33f), y, lw, 1, c[5]); } } maxy = ya;
        }
        for (int n = View - 1; n > 2; n--)
        {
            var s = At(b0 + n); float sc = s.pw / RW * 2 / W; if (s.s != null) { float w = s.s.w * s.pw / 52, h = s.s.h * s.pw / 52; p.Scaled(s.s, s.px + s.sx * s.pw - w / 2, s.py - h, w, h, s.clip); }
            if (s.check) { float w = s.pw * 2.5f, h = s.pw * .28f, yy = s.py - s.pw * 1.05f; p.Rect((int)(s.px - w / 2), (int)yy, (int)w, (int)h, Px.C("ff5fa8")); p.Rect((int)(s.px - w / 2), (int)yy, (int)Mathf.Max(1, s.pw * .06f), (int)(s.py - yy), White); p.Rect((int)(s.px + w / 2), (int)yy, (int)Mathf.Max(1, s.pw * .06f), (int)(s.py - yy), White); if (s.pw > 60) p.Text("CHECKPOINT", s.px, yy + h / 2 - 7, White, 0, 1); }
            foreach (var a in cars) { int q = Mathf.FloorToInt(a.z / L); if (q != b0 + n) continue; float u = a.z / L - q; var e = At(q + 1); float px = Mathf.Lerp(s.px, e.px, u), py = Mathf.Lerp(s.py, e.py, u), pw = Mathf.Lerp(s.pw, e.pw, u), w = a.s.w * pw / 150f, h = a.s.h * pw / 150f; p.Scaled(a.s, px + a.x * pw - w / 2, py - h, w, h, s.clip); }
        }
        float jx = shake > 0 ? R(-2, 2) : 0, bob = speed > 500 ? Mathf.Sin(pos * .01f) * .8f : 0; var me = steer < -.6f ? P0 : steer < -.15f ? P1 : steer > .6f ? P4 : steer > .15f ? P3 : P2; float cyy = 224; if (crash > 0) p.Rot(me, W / 2 + jx, cyy - 26 - Mathf.Sin(crash * 3) * 14, crash * 11, 1.3f); else { p.Rect(W / 2 - 38, (int)cyy - 3, 76, 4, new Color32(10, 5, 20, 120)); p.Scaled(me, W / 2 - 40 + jx, cyy - 48 + bob, 80, 48); if (Mathf.Abs(steer) > .6f && speed > Max * .6f && Mathf.Abs(At(b0 + 3).curve) > 2) for (int q = 0; q < 6; q++) p.Disc(W / 2 + (q % 2 == 0 ? -30 : 30) + R(-6, 6), cyy - 2 - R(0, 6), R(2, 5), new Color32(230, 230, 240, 120)); }
        p.Text("TEMPO", W / 2, 4, White, 0, 1); p.Text(Mathf.CeilToInt(time) + "", W / 2, 14, time < 8 && Mathf.Repeat(t * 4, 1) < .5f ? Red : Yellow, 1, 1); p.Text("PONTOS", 8, 4, Pink); p.Text(score + "", 8, 17, White); p.Text((int)(speed / Max * 224) + "", W - 42, 8, White, 1, 2); p.Text("km/h", W - 6, 17, Cyan, 0, 2); DrawPops(); if (noteT > 0) p.Text(note, W / 2, 48, Cyan, 0, 1);
    }
    float tgt; public override Inp Bot()
    {
        float best = -9; for (int k = 0; k < 5; k++) { float lx = -.8f + k * .4f, s = -Mathf.Abs(lx - x) * .25f - Mathf.Abs(lx) * .15f; foreach (var a in cars) { float d = a.z - pos - 620; if (d > -300 && d < 5200 && Mathf.Abs(a.x - lx) < .5f) s -= 3 * (1 - d / 6000); } if (s > best) { best = s; tgt = lx; } } float want = tgt + At((int)(pos / L) + 6).curve * .03f; return new Inp { u = Mathf.Abs(At((int)(pos / L) + 14).curve) < 4.6f || speed < Max * .8f, l = x > want + .06f, r = x < want - .06f };
    }
}
