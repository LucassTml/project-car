using System.Collections.Generic;
using UnityEngine;

/// "Bate-Bate Brasil": bumper-car sumo on a shrinking platform. Shove everybody off.
public class GameBateBate : MiniGame
{
    public override string Id { get { return "batebate"; } } public override string Title { get { return "Bate-Bate Brasil"; } } public override string Keys { get { return "[A][D] Virar   [W] Acelerar   [S] Ré   [Espaço] Turbo"; } } public override int TicketScale { get { return 300; } }
    class Kart { public Vector2 p, v; public float a, m, r, thr, boost, fall, stun, brain, skill; public Spr s; public bool me; public Kart by; public float byT; } readonly List<Kart> k = new List<Kart>(); float rad, energy, waveT, inv; int wave, lives, ko; Kart me; static readonly Vector2 C = new Vector2(160, 128); Vector2 star; float starT;
    public override void Begin() { k.Clear(); pops.Clear(); wave = 0; lives = 3; ko = 0; me = new Kart { me = true, p = C, r = 12, m = 1, s = Px.S("bump0"), a = -1.57f }; k.Add(me); waveT = .6f; energy = 1; rad = 104; inv = 2; starT = 8; }
    void Wave()
    {
        wave++; rad = 104; k.RemoveAll(q => !q.me); int n = Mathf.Min(6, 1 + wave - wave / 4); bool boss = wave % 4 == 0; if (boss) n = wave / 4; for (int i = 0; i < n; i++) { float a = i * 6.283f / n + R(0, 1); k.Add(new Kart { p = C + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 74, a = a + 3.14f, r = boss ? 19 : 12, m = boss ? 2.6f : 1 + wave * .02f, s = Px.S("bump" + (boss ? 5 : 1 + (i + wave) % 4)), skill = Mathf.Min(1, .35f + wave * .06f) }); }
        if (me.fall > 0) { me.fall = 0; } Pop_(boss ? "O CHEFÃO CHEGOU!" : "RODADA " + wave, 160, 90, boss ? Red : Yellow); S("level"); inv = 1.2f;
    }
    public override void Step(float dt, Inp i)
    {
        Pops(dt); inv -= dt; bool foes = false; foreach (var q in k) foes |= !q.me; if (!foes) { waveT -= dt; if (waveT <= 0) { Wave(); waveT = 1.6f; } } rad = Mathf.Max(52, rad - dt * (foes ? 1.5f : 0)); energy = Mathf.Min(1, energy + dt * .22f); starT -= dt; if (starT < -9) starT = R(8, 14); if (starT < 0 && starT + dt >= 0) star = C + new Vector2(R(-1, 1), R(-1, 1)) * rad * .5f;
        if (me.fall <= 0) { if (i.l) me.a -= dt * 4.6f; if (i.r) me.a += dt * 4.6f; me.thr = i.u ? 1 : i.d ? -.6f : 0; if (i.aD && energy >= .5f) { energy -= .5f; me.boost = .28f; S("jump"); } if (starT < 0 && (star - me.p).magnitude < 20) { starT = 12; energy = 1; me.m = 1.9f; score += 150; Pop_("CARRO PESADO! +150", star.x, star.y, Green); S("power"); } } me.m = Mathf.MoveTowards(me.m, 1, dt * .12f);
        foreach (var q in k)
        {
            if (q.fall > 0) { q.fall += dt; continue; } if (!q.me) Think(q, dt); var f = new Vector2(Mathf.Cos(q.a), Mathf.Sin(q.a)); float pow = q.stun > 0 ? 0 : 250 * q.thr; q.stun -= dt; q.boost -= dt; if (q.boost > 0) pow = 1050; q.v += f * pow * dt; var side = new Vector2(-f.y, f.x); q.v -= side * Vector2.Dot(q.v, side) * Mathf.Min(1, dt * 3.2f); q.v *= Mathf.Exp(-dt * 1.35f); q.p += q.v * dt; q.byT -= dt; if (q.byT < 0) q.by = null; if ((q.p - C).magnitude > rad + 3) { q.fall = .01f; S(q.me ? "die" : "duck"); }
        }
        for (int a = 0; a < k.Count; a++) for (int b = a + 1; b < k.Count; b++) { var A = k[a]; var B = k[b]; if (A.fall > 0 || B.fall > 0) continue; var d = B.p - A.p; float l = d.magnitude, o = A.r + B.r - l; if (o <= 0 || l < .01f) continue; d /= l; float ma = A.m, mb = B.m; A.p -= d * o * mb / (ma + mb); B.p += d * o * ma / (ma + mb); float rv = Vector2.Dot(A.v - B.v, d); if (rv <= 0) continue; float j = 1.75f * rv / (1 / ma + 1 / mb); if (A.boost > 0 || B.boost > 0) j *= 1.35f; A.v -= d * j / ma; B.v += d * j / mb; A.by = B; B.by = A; A.byT = B.byT = 3; if (rv > 50) { S("hit", Mathf.Clamp01(rv / 220)); A.stun = Mathf.Max(A.stun, rv * .0012f * mb); B.stun = Mathf.Max(B.stun, rv * .0012f * ma); if (A.me || B.me) { score += (int)(rv / 12); } sparks.Add(new Vector3((A.p + d * A.r).x, (A.p + d * A.r).y, .18f)); } }
        for (int q = 0; q < sparks.Count; q++) { var s = sparks[q]; s.z -= dt; sparks[q] = s; if (s.z <= 0) sparks.RemoveAt(q--); }
        for (int q = 0; q < k.Count; q++) { var e = k[q]; if (e.fall < .8f) continue; if (e.me) { lives--; if (lives <= 0) { over = true; return; } e.p = C; e.v = Vector2.zero; e.fall = 0; inv = 2; rad = Mathf.Max(rad, 80); foreach (var z in k) if (!z.me && (z.p - C).magnitude < 34) z.v += (z.p - C + Vector2.one).normalized * 120; } else { ko++; bool mine = e.by == me; int v = (mine ? 200 : 80) + wave * 20 + (e.m > 2 ? 800 : 0); score += v; Pop_((mine ? "TCHAU! +" : "+") + v, e.p.x, e.p.y, mine ? Yellow : White); S("item"); k.RemoveAt(q--); } }
    }
    readonly List<Vector3> sparks = new List<Vector3>();
    void Think(Kart q, float dt)
    {
        q.brain -= dt; Vector2 tg = me.fall > 0 || inv > 0 ? C : me.p + me.v * .25f * q.skill; if (q.brain < 0) q.brain = R(.5f, 1.4f); float edge = (q.p - C).magnitude / rad; if (edge > .72f && Vector2.Dot(q.v, q.p - C) > 0) tg = C; var d = tg - q.p; float want = Mathf.Atan2(d.y, d.x), da = Mathf.DeltaAngle(q.a * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad; q.a += Mathf.Clamp(da, -dt * (2.2f + 2 * q.skill), dt * (2.2f + 2 * q.skill)); q.thr = Mathf.Abs(da) < 1.2f ? .55f + .4f * q.skill : .1f; if (q.skill > .5f && Mathf.Abs(da) < .15f && d.magnitude < 70 && edge < .6f && q.boost < -2.5f && Ri(0, 60) == 0) q.boost = .22f;
    }
    public override void Render()
    {
        p.Grad(0, p.H, Px.C("2a1050"), Px.C("0c5a6a")); for (int i = 0; i < 9; i++) p.Ring(160, 128, 120 + i * 26 + Mathf.Repeat(t * 14, 26), 2, new Color32(255, 255, 255, 14)); p.Disc(C.x, C.y + 9, rad + 6, Px.C("1a0c30")); p.Disc(C.x, C.y, rad + 6, Mathf.Repeat(t * 2, 1) < .5f ? Px.C("f0c030") : Px.C("ff7a4a")); p.Disc(C.x, C.y, rad, Px.C("2f9a5a")); p.Disc(C.x, C.y, rad * .8f, Px.C("38a864")); p.Line(C.x, C.y - rad * .7f, C.x + rad * .75f, C.y, Px.C("f0d040"), 2); p.Line(C.x + rad * .75f, C.y, C.x, C.y + rad * .7f, Px.C("f0d040"), 2); p.Line(C.x, C.y + rad * .7f, C.x - rad * .75f, C.y, Px.C("f0d040"), 2); p.Line(C.x - rad * .75f, C.y, C.x, C.y - rad * .7f, Px.C("f0d040"), 2); p.Ring(C.x, C.y, rad * .34f, 2, Px.C("4a7ae0"));
        if (starT < 0) { p.Mid(Px.S("i_can"), star.x, star.y + Mathf.Sin(t * 6) * 2); } foreach (var q in k) if (q.fall > 0) p.Rot(q.s, q.p.x + q.v.x * q.fall * .4f, q.p.y + q.v.y * q.fall * .4f + q.fall * q.fall * 90, q.a + q.fall * 9, Mathf.Max(.2f, 1 - q.fall)); foreach (var q in k) if (q.fall <= 0) { p.Disc(q.p.x + 2, q.p.y + 4, q.r, new Color32(10, 30, 20, 90)); if (q.boost > 0) for (int i = 0; i < 4; i++) p.Disc(q.p.x - Mathf.Cos(q.a) * (14 + i * 6) + R(-3, 3), q.p.y - Mathf.Sin(q.a) * (14 + i * 6) + R(-3, 3), 5 - i, i < 2 ? Yellow : Red); if (!(q.me && inv > 0 && Mathf.Repeat(t * 9, 1) < .4f)) p.Rot(q.s, q.p.x, q.p.y, q.a, q.r / 12f * (q.me ? 1 + (q.m - 1) * .25f : 1)); }
        foreach (var s in sparks) for (int i = 0; i < 6; i++) p.Line(s.x, s.y, s.x + Mathf.Cos(i * 1.05f + s.x) * (22 - s.z * 70), s.y + Mathf.Sin(i * 1.05f + s.x) * (22 - s.z * 70), Yellow); p.Rect(0, 0, 320, 20, new Color32(16, 6, 30, 180)); for (int i = 0; i < lives; i++) p.Draw("i_heart", 6 + i * 14, 5); p.Text("RODADA " + wave, 160, 3, White, 0, 1); p.Text(score + "", 312, 3, Yellow, 0, 2); p.Rect(110, 226, 102, 8, Dark); p.Rect(111, 227, (int)(100 * energy), 6, energy >= .5f ? Green : Px.C("8a90a8")); p.Text("TURBO", 104, 223, White, 0, 2); DrawPops();
    }
    public override Inp Bot()
    {
        Kart tg = null; float b = 999; foreach (var q in k) if (!q.me && q.fall <= 0) { float d = (q.p - me.p).magnitude - (q.p - C).magnitude * .6f; if (d < b) { b = d; tg = q; } } Vector2 at = tg == null ? C : tg.p + (tg.p - C) * -.1f; if ((me.p - C).magnitude > rad * .7f && Vector2.Dot(me.v, me.p - C) > 0) at = C; var dd = at - me.p; float da = Mathf.DeltaAngle(me.a * Mathf.Rad2Deg, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg); return new Inp { l = da < -8, r = da > 8, u = Mathf.Abs(da) < 70, aD = tg != null && Mathf.Abs(da) < 12 && dd.magnitude < 60 && (tg.p - C).magnitude > rad * .4f && (me.p - C).magnitude < rad * .55f };
    }
}
