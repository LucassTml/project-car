using System.Collections.Generic;
using UnityEngine;

/// "Pastel Run": Caramelo runs through the neighbourhood after stealing a pastel. Jump (hold = higher, twice = double jump), duck, collect.
public class GamePastel : MiniGame
{
    public override string Id { get { return "pastel"; } } public override string Title { get { return "Pastel Run"; } } public override string Keys { get { return "[Espaço] Pular (segure: mais alto, duas vezes: pulo duplo)   [S] Abaixar"; } } public override int TicketScale { get { return 260; } }
    class Ob { public float x, y; public Spr s, s2; public int kind; public bool hit, done; } /* 0 obstacle 1 bird 2 item */ readonly List<Ob> obs = new List<Ob>(); float dist, sp, y, vy, inv, turbo, mag, gap, anim, combT, stopT; int jumps, hearts, combo, food, hood; bool duck; const float G = 198; string note; float noteT;
    static readonly string[] ob = { "o_cone", "o_hyd", "o_trash", "o_crate" }, hoods = { "RUA DO VOVÔ", "FEIRA DE SÁBADO", "BECO DO GRAFITE", "AVENIDA BRASIL", "PRAÇA DA MATRIZ", "LADEIRA DO MORRO" };
    public override void Begin() { obs.Clear(); pops.Clear(); dist = 0; sp = 135; y = 0; vy = 0; inv = turbo = mag = 0; gap = 260; jumps = 0; hearts = 3; combo = 0; food = 0; duck = false; hood = 0; note = hoods[0]; noteT = 2.5f; stopT = 0; }
    void Spawn()
    {
        float x = p.W + 30, lv = Mathf.Clamp01(dist / 9000); int r = Ri(0, 100); if (r < 24 && dist > 900) { bool high = Ri(0, 3) > 0; obs.Add(new Ob { kind = 1, x = x, y = high ? 34 : 12, s = Px.S("o_bird0"), s2 = Px.S("o_bird1") }); if (high) Food(x + 6, 6, 3); }
        else { var s = Px.S(ob[Ri(0, 4)]); obs.Add(new Ob { x = x, s = s }); if (r > 62 && dist > 1500) obs.Add(new Ob { x = x + s.w - 1, s = Px.S(ob[Ri(0, 2)]) }); if (r > 88 && dist > 3500) obs.Add(new Ob { x = x + s.w + 18, s = Px.S("o_crate") }); if (r % 3 != 0) for (int i = 0; i < 5; i++) { float u = i / 4f; Item("i_pastel", x - 34 + i * 20, 44 + Mathf.Sin(u * 3.14f) * 34); } }
        if (Ri(0, 9) == 0) Item(turbo > 0 ? "i_cox" : new[] { "i_can", "i_mag", "i_heart", "i_bone" }[Ri(0, 4)], x + 90, R(20, 70)); else if (Ri(0, 3) == 0) Food(x + 80, 8, 4); gap = Mathf.Lerp(175, 118, lv) * R(.92f, 1.5f) + sp * .36f;
    }
    void Food(float x, float y, int n) { for (int i = 0; i < n; i++) Item(i == n - 1 && Ri(0, 3) == 0 ? "i_cox" : "i_pastel", x + i * 20, y); } void Item(string s, float x, float yy) { obs.Add(new Ob { kind = 2, x = x, y = yy, s = Px.S(s) }); }
    public override void Step(float dt, Inp i)
    {
        if (stopT > 0) { stopT -= dt; if (stopT <= 0) over = true; return; } sp = Mathf.Min(330, 135 + dist * .0135f); float v = sp * (turbo > 0 ? 1.45f : 1); dist += v * dt * .5f; score = (int)(dist / 4) + food; anim += dt * v * .055f; inv -= dt; turbo -= dt; mag -= dt; noteT -= dt; combT -= dt; if (combT <= 0) combo = 0;
        int h = (int)(dist / 1600) % hoods.Length; if (h != hood) { hood = h; note = hoods[h]; noteT = 2.5f; S("level"); }
        bool ground = y <= 0; if (ground) { jumps = 0; } if ((i.aD || i.uD) && jumps < 2) { vy = jumps == 0 ? 300 : 260; jumps++; y = Mathf.Max(y, .1f); S("jump"); duck = false; } bool nd = i.d; if (nd && !duck && ground) S("duck", .6f); duck = nd; float g = vy > 0 && (i.a || i.u) ? 720 : 1250; if (duck && !ground) g = 2600; if (y > 0 || vy > 0) { vy -= g * dt; y += vy * dt; if (y <= 0) { y = 0; vy = 0; } }
        gap -= v * dt; if (gap <= 0) Spawn(); float ph = duck && y <= 0 ? 15 : 24;
        for (int k = 0; k < obs.Count; k++)
        {
            var o = obs[k]; o.x -= v * dt * (o.kind == 1 ? 1.25f : 1); if (o.x < -60) { obs.RemoveAt(k--); continue; } if (o.kind == 2 && mag > 0) { float dx = 80 - o.x, dy = y + 12 - o.y; if (dx * dx + dy * dy < 9000) { o.x += dx * dt * 9; o.y += dy * dt * 9; } }
            float ox0 = o.x + 3, ox1 = o.x + o.s.w - 3, oy0 = o.y + 2, oy1 = o.y + o.s.h - 3; bool t_ = ox1 > 62 && ox0 < 96 && oy1 > y && oy0 < y + ph; if (o.kind == 2) { if (ox1 > 54 && ox0 < 104 && oy1 > y - 4 && oy0 < y + 34) { Eat(o); obs.RemoveAt(k--); } continue; }
            if (t_ && !o.hit) { o.hit = true; if (turbo > 0) { food += 25; Pop_("+25", o.x, G - 40, Yellow); S("boom"); obs.RemoveAt(k--); continue; } if (inv > 0) continue; hearts--; inv = 1.5f; combo = 0; S(hearts > 0 ? "hit" : "die"); Pop_("AI!", 80, G - y - 40, Red); if (hearts <= 0) { stopT = .9f; } } else if (!o.done && !o.hit && ox1 < 58) { o.done = true; food += 5; }
        }
        Pops(dt);
    }
    void Eat(Ob o)
    {
        if (o.s == Px.S("i_can")) { turbo = 5; inv = 5.4f; S("power"); Pop_("GUARANÁ TURBO!", 110, 90, Green); return; } if (o.s == Px.S("i_mag")) { mag = 9; S("power"); Pop_("ÍMÃ DE PASTEL!", 110, 90, Red); return; } if (o.s == Px.S("i_heart")) { hearts = Mathf.Min(4, hearts + 1); S("power"); return; }
        combo++; combT = 2.2f; int m = 1 + combo / 10, v = (o.s == Px.S("i_cox") ? 15 : o.s == Px.S("i_bone") ? 40 : 5) * m; food += v; S("item", .7f); if (combo % 10 == 0) Pop_("COMBO x" + (m), 90, 110, Cyan);
    }
    static readonly Spr[] run = { Px.S("dog0"), Px.S("dog1"), Px.S("dog2"), Px.S("dog3"), Px.S("dog4"), Px.S("dog5") }; static readonly Spr heart = Px.S("i_heart");
    public override void Render()
    {
        int ph = (int)(dist / 3200) % 3; p.Clear(Px.C("58b8e8")); if (ph == 0) p.Strip(Px.S("bg_morro"), dist * .12f, 8); else { p.Clear(ph == 1 ? Px.C("4a2a78") : Px.C("0c0a24")); p.Strip(Px.S(ph == 1 ? "bg_praia" : "bg_noite"), dist * .12f, 22); } p.Strip(Px.S("bg_rua"), dist * 1.1f, (int)G - 96 - 10); p.Strip(Px.S("bg_calc"), dist * 2, (int)G - 10); p.Rect(0, (int)G + 18, p.W, 3, Px.C("d8d0c0")); p.Rect(0, (int)G + 21, p.W, 30, Px.C("4a4854")); for (int i = 0; i < 6; i++) p.Rect((int)Mathf.Repeat(i * 64 - dist * 2, 384) - 40, (int)G + 32, 30, 3, Px.C("f0c040")); if (ph == 2) p.Rect(0, 0, p.W, (int)G + 60, new Color32(20, 16, 60, 70));
        foreach (var o in obs) { var s = o.kind == 1 && Mathf.Repeat(t * 6, 1) < .5f ? o.s2 : o.s; float yy = G - o.y - s.h + (o.kind == 2 ? Mathf.Sin(t * 5 + o.x * .04f) * 2 : 0); if (o.y < 8 && o.kind != 2) p.Rect((int)o.x, (int)G - 1, s.w, 2, new Color32(20, 10, 30, 90)); p.Draw(s, o.x, yy, o.kind == 1); }
        if (stopT <= 0 && !(inv > 0 && turbo <= 0 && Mathf.Repeat(t * 12, 1) < .5f)) { var s = y > 0 ? Px.S("dogj") : duck ? Px.S(((int)anim & 1) == 0 ? "dogd0" : "dogd1") : run[(int)anim % 6]; p.Rect(60, (int)G - 1, 34, 2, new Color32(20, 10, 30, (byte)Mathf.Clamp(100 - y, 20, 100))); if (turbo > 0) for (int i = 1; i < 5; i++) p.Draw(s, 54 - i * 11, G - y - 29 + Mathf.Sin(t * 20 + i) * 2, false, i % 2 == 0 ? Yellow : Pink); p.Draw(s, 54, G - y - 29); } else if (stopT > 0) p.Rot(Px.S("dogj"), 78, G - 12 - stopT * 20, 3.1f - stopT);
        p.Rect(0, 0, p.W, 22, new Color32(20, 8, 32, 190)); for (int i = 0; i < hearts; i++) p.Draw(heart, 6 + i * 14, 6); p.Text(score + "", p.W - 8, 4, Yellow, 0, 2); p.Text((int)(dist / 4) + " m", p.W / 2, 4, White, 0, 1); if (combo > 3) p.Text("x" + (1 + combo / 10) + "  " + combo, 80, 4, Cyan); if (turbo > 0) p.Rect(6, 25, (int)(turbo * 20), 4, Green); if (mag > 0) p.Rect(6, 31, (int)(mag * 11), 4, Red); if (noteT > 0) p.Text(note, p.W / 2, 44, White, 1, 1); DrawPops();
    }
    bool held; float bh; public override Inp Bot()
    {
        var o = new Inp(); bh -= 1 / 60f; if (bh > 0) o.a = true; float v = sp * (turbo > 0 ? 1.45f : 1); foreach (var q in obs) { if (q.kind == 2 || q.x < 50) continue; float d = q.x - 96; if (q.kind == 1 && q.y > 25) { if (d < v * .25f && q.x > 30) o.d = true; continue; } if (d > 0 && d < v * .17f + 4 && y <= 0) { o.aD = true; o.a = true; bh = .24f; } else if (d > 0 && d < 30 && y > 0 && y < 24 && vy < 0 && jumps == 1) { o.aD = true; bh = .2f; } } return o;
    }
}
