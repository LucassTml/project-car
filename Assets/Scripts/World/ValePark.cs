using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Pista do Barro: one lap of mud, humps, stones, a climb, a jump and a log bridge, with a clock, three medals and people who know better.
public static class ValePark
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }
    public static RoadPath T { get { return Vale.Track; } } public static float S(float x, float z) { return T.Nearest(new Vector3(x, 0, z), out _); }
    /// Stretches in metres along the lap: humps, mud, stones, kicker.
    public static Vector2 Humps, Mud, Mud2, Stones, Jump; public static readonly Vector3 Hut = new Vector3(-207.6f, 3, -88.5f), Zito = new Vector3(-205.2f, 3, -92.6f);
    public static readonly float[] Medal = { 65, 47, 38 }; public static readonly string[] MedalName = { "Tampa de bronze", "Tampa de prata", "Tampa de ouro" };

    static void Measure() { Humps = new Vector2(14, 33); Stones = new Vector2(S(-228, -151.4f), S(-258, -144)); Jump = new Vector2(S(-281, -87), S(-281, -87) + 6); Mud = new Vector2(S(-234.5f, -109), S(-219, -105)); Mud2 = new Vector2(S(-203, -127), S(-212, -143)); }
    static float Hump(float s) { if (s <= Humps.x || s >= Humps.y) return 0; return .13f * (1 - Mathf.Cos((s - Humps.x) / (Humps.y - Humps.x) * 5 * Mathf.PI * 2)); }
    static float Kick(float s) { float t = (s - Jump.x) / (Jump.y - Jump.x); if (t <= 0 || t >= 1) return 0; return t < .8f ? .5f * Mathf.Pow(t / .8f, 1.4f) : .5f * (1 - (t - .8f) / .2f); }
    static float Up(float s) { return Mathf.Max(Hump(s), Kick(s)); }
    /// Strip across the track with a side skirt. up = height over the ground of the road.
    static Mesh Strip(float s0, float s1, float step, float half, Func<float, float> up, float skirt, float drop, float uv)
    {
        var r = T; var m = new MB(); float[] x = { -half - skirt, -half, 0, half, half + skirt }; Vector3 Q(float s, int i) { float u = up(s); return r.Beside(s, x[i], i == 0 || i == 4 ? -drop : u); }
        for (float s = s0; s < s1 - .01f; s += step) { float e = Mathf.Min(s1, s + step); for (int i = 0; i < 4; i++) m.Quad(Q(s, i), Q(s, i + 1), Q(e, i + 1), Q(e, i), Vector3.up, new Vector2(s / uv, x[i] / uv), new Vector2(s / uv, x[i + 1] / uv), new Vector2(e / uv, x[i + 1] / uv), new Vector2(e / uv, x[i] / uv)); } return m.Mesh();
    }
    static void Put(Transform p, Mesh m, Material mat, string name, bool solid) { var o = Kit.MeshObj(p, m, mat, Vector3.zero, null, null, name); if (solid) o.AddComponent<MeshCollider>().sharedMesh = m; o.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

    public static void Plan()
    {
        Measure(); ParkRun.Make(); var r = T; var b = r.bridges[0]; var a = Region.New("barro", -248, -112, 56, 170); a.cell = 56; var st = a.st; var dirt = Kit.Pbr("park_dirt", 3.4f, Kit.Hex("c08a5c") * 1.05f, .5f, 1.4f); var wet = Kit.Pbr("park_dirt", 2.2f, Kit.Hex("5a3a24") * .9f, 3.4f, 1.8f);
        for (int k = 0; k < 6; k++) { int i = k; a.Do(() => { float s0 = r.Length * i / 6, s1 = r.Length * (i + 1) / 6; if (b.x > s0 && b.y < s1) { Put(st, Strip(s0, b.x, 1, 3, _ => .035f, 2.6f, .32f, 3.4f), dirt, "dirt_parque", true); Put(st, Strip(b.y, s1, 1, 3, _ => .035f, 2.6f, .32f, 3.4f), dirt, "dirt_parque", true); } else Put(st, Strip(s0, s1, 1, 3, _ => .035f, 2.6f, .32f, 3.4f), dirt, "dirt_parque", true); }); }
        a.Do(() => { Put(st, Strip(Humps.x, Humps.y, .35f, 2.7f, s => .04f + Hump(s), .5f, .02f, 3), dirt, "dirt_costelas", true); Put(st, Strip(Jump.x, Jump.y, .3f, 2.5f, s => .04f + Kick(s), .5f, .02f, 3), dirt, "dirt_salto", true); foreach (var q in new[] { Mud, Mud2 }) Put(st, Strip(q.x, q.y, .8f, 2.75f, s => .062f + .02f * Mathf.Sin(s * 3), .4f, -.03f, 2.2f), wet, "dirt_lama", false); for (int i = 0; i < 22; i++) { var q = i < 14 ? Mud : Mud2; float s = Mathf.Lerp(q.x, q.y, (i * .37f) % 1), x = ((i * .61f) % 1 - .5f) * 4.6f; Kit.Cyl(st, r.Beside(s, x, .088f), .2f + (i % 4) * .13f, .008f, M("3a2616", .92f), null, false, 12); } });
        // stones to drive over: low, round, solid
        a.Do(() => { var rn = new System.Random(8); var m = Kit.Pbr("concrete_wall_006", 1.4f, Kit.Hex("9a9184"), .5f, 1.4f); for (int i = 0; i < 30; i++) { float s = Mathf.Lerp(Stones.x, Stones.y, (i + (float)rn.NextDouble()) / 30), x = ((float)rn.NextDouble() - .5f) * 5, w = .5f + (float)rn.NextDouble() * .5f; var g = Kit.Ball(st, r.Beside(s, x, -.02f), new Vector3(w, .24f + (float)rn.NextDouble() * .12f, w * .8f), m, new Vector3(0, i * 57, (float)rn.NextDouble() * 12 - 6), "dirt_pedra"); var c = g.GetComponent<Collider>(); if (c) UnityEngine.Object.DestroyImmediate(c); var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; mc.convex = true; } for (int i = 0; i < 14; i++) { float s = Mathf.Lerp(Stones.x, Stones.y, i / 13f); Bits.Rock(st, r.Beside(s, (i % 2 == 0 ? 1 : -1) * (4.4f + i % 3 * .5f), -.2f), .8f + i % 4 * .3f, false); } });
        // log bridge: trunks along the way, one flat collider
        a.Do(() => { float s0 = b.x - .7f, s1 = b.y + .7f; Vector3 p = r.Beside(s0, 0, 0), q = r.Beside(s1, 0, 0), side = Vector3.Cross(Vector3.up, (q - p).normalized); float len = (q - p).magnitude; var rot = Quaternion.LookRotation(q - p).eulerAngles; var bark = Kit.Pbr("wooden_planks", 1.1f, Kit.Hex("7a5c40"), .4f, 1.6f); for (int i = 0; i < 12; i++) { float x = (i - 5.5f) * .4f; Kit.Cyl(st, (p + q) / 2 + side * x + Vector3.down * (.155f + (i % 3) * .012f), .2f, len + (i % 4) * .22f, bark, new Vector3(90 + rot.x, rot.y, 0), false, 10); }
            foreach (int k in new[] { -1, 1 }) { Kit.Cyl(st, (p + q) / 2 + side * k * 2.62f + Vector3.up * .12f, .2f, len + .5f, bark, new Vector3(90 + rot.x, rot.y, 0), false, 10); var c = Kit.Node(st, (p + q) / 2 + side * k * 2.62f + Vector3.up * .14f, "dirt_guia", rot).AddComponent<BoxCollider>(); c.size = new Vector3(.36f, .42f, len - 1.6f); foreach (float z in new[] { .28f, .72f }) { var e = Vector3.Lerp(p, q, z) + side * k * 1.9f; e.y = Land.Y(e.x, e.z) - .3f; Kit.Pipe(st, new[] { e, Vector3.Lerp(p, q, z) + side * k * 1.9f + Vector3.down * .3f }, .17f, bark, 8); } } foreach (float z in new[] { .28f, .72f }) Kit.Cyl(st, Vector3.Lerp(p, q, z) + Vector3.down * .52f, .17f, 5, bark, new Vector3(90, rot.y + 90, 0), false, 10);
            var d = Kit.Node(st, (p + q) / 2 + Vector3.down * .06f, "dirt_ponte", rot).AddComponent<BoxCollider>(); d.size = new Vector3(5, .2f, len + .6f); });
        // tyres and tape on the outside of the bends
        a.Do(() => { var red = M("c8302a", .35f); var wh = M("ece6d6", .3f); float last = -9; for (float s = 6; s < r.Length - 4; s += 2) { float t = r.Turn(s - 6, 12); if (s < 6 || Mathf.Abs(t) < 17 || s - last < 4.4f || s > b.x - 5 && s < b.y + 5) continue; last = s; int o = t > 0 ? -1 : 1; var p = r.Beside(s, o * 4.9f); p.y = Land.Y(p.x, p.z) - .02f; for (int k = 0; k < 3; k++) Kit.MeshObj(st, Kit.TorusMesh(.27f, .11f, 14, 7), k % 2 == 0 ? red : wh, p + Vector3.up * (.11f + k * .21f)); Deco.Col(st, p + Vector3.up * .35f, new Vector3(.7f, .7f, .7f)).name = "dirt_pneus"; } });
        // start: arch, chequered line, hut with the clock, cane juice
        a.Do(() => { var c = r.At(3, out _); float yaw = r.Yaw(3); var n = Kit.Node(st, r.Beside(3, 0, .04f), "largada", new Vector3(0, yaw, 0)).transform; var wood = Kit.Pbr("wooden_planks", 1.4f, Kit.Hex("a5865f")); foreach (int s in new[] { -1, 1 }) { Kit.Cyl(n, new Vector3(s * 3.9f, 2.2f, 0), .17f, 4.6f, wood, null, true, 10); Kit.Cyl(n, new Vector3(s * 3.5f, 1.9f, .5f), .09f, 4, wood, new Vector3(-14, 0, 0), false, 8); } Kit.Box(n, new Vector3(0, 4.15f, 0), new Vector3(8.6f, .95f, .1f), wood, false); foreach (int s in new[] { -1, 1 }) Kit.Text(n, new Vector3(0, 4.15f, s * -.07f), "PISTA DO BARRO", .62f, Kit.Hex("fff0cf"), new Vector3(0, s > 0 ? 0 : 180, 0)); for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) Kit.Box(n, new Vector3(-2.75f + i * .5f, .012f, (j - .5f) * .5f), new Vector3(.5f, .012f, .5f), M((i + j) % 2 == 0 ? "efeae0" : "1f1c1a", .2f), false); Deco.Bunting(st, n.TransformPoint(new Vector3(-3.9f, 4.4f, 0)), new Vector3(-207, 5.6f, -86), .5f, .45f, "f0c04a", "d9583f", "5fa08a", "f2ead2"); });
        a.Do(() => { var n = Bits.Hut(a, Hut, 90, 3.6f, 2.6f, "CRONOMETRAGEM", "o relógio é justo. a pista, não", "8a4a2c", false); Deco.Prop("wall_clock", n, new Vector3(0, 1.75f, .98f), 180, 2); for (int i = 0; i < 3; i++) { Kit.Cyl(n, new Vector3(-1 + i * .5f, 1.42f, -.62f), .17f, .02f, Kit.Mat(Kit.Hex(new[] { "b87a45", "cfd3d6", "e6b93c" }[i]), .75f, .8f), new Vector3(78, 0, 0), false, 24); Kit.Ball(n, new Vector3(-1 + i * .5f, 1.42f, -.65f), Vector3.one * .05f, M("2a2622", .4f)); } });
        a.Do(() => { var n = Bits.Hut(a, new Vector3(-190.6f, Land.Y(-190.6f, -99), -99), 270, 3.4f, 2.6f, "CALDO DA LURDINHA", "cana do vale, moída na hora", "4f7a3a"); Buildings.Sell(Buildings.Plate(n, new Vector3(.9f, 1.2f, -.65f), "suco"), "Caldo de cana", 6, 16, 12, "Lurdinha", "lurdinha", "Com limão? Boa escolha. Sem limão? Boa escolha.", "Direto da moenda. Cuidado que dá velocidade."); for (int i = 0; i < 14; i++) Kit.Cyl(n, new Vector3(-1.5f + i * .06f, .9f, .7f + (i % 3) * .06f), .02f, 1.6f, M(i % 2 == 0 ? "8fae4e" : "6f8f3c"), new Vector3(8, 0, i % 5 - 2), false, 6); Buildings.PlasticSet(st, -191, Land.Y(-191, -104.2f), -104.2f, 20, 4, "9bd06a"); });
        a.Do(() => { foreach (var q in new[] { new Vector4(-189.4f, -87, 200, 0), new Vector4(-189.6f, -82.6f, 95, 1) }) Bits.ParkedCar(st, q.w == 0 ? "xt" : "c20", q.w == 0 ? "2f6fb0" : "b0643a", new Vector3(q.x, Land.Y(q.x, q.y) + .02f, q.y), q.z, .9f); foreach (var q in new[] { new Vector3(-204.6f, -98.4f, 90), new Vector3(-204.6f, -101.4f, 90) }) Town.Bench(st, new Vector3(q.x, Land.Y(q.x, q.y) + .02f, q.y), q.z); var g = Kit.Node(st, new Vector3(-196.4f, 3, -82.4f), "quadro", new Vector3(0, 235, 0)).transform; ValeVila.Sign(st, new Vector3(-195.2f, Land.Y(-195.2f, -80), -80), 250, "UMA VOLTA, UM RELÓGIO", "passe na linha e vá", "capacete é bom. juízo também"); });
        // names of the bends
        a.Do(() => { foreach (var q in new[] { ("COSTELAS", Humps.x - 3), ("CURVA DA GALINHA", Mud2.x - 4), ("PEDREIRA", Stones.x - 5), ("SUBIDA DO ARREPENDIMENTO", S(-268, -138)), ("VOO DO TICO-TICO", Jump.x - 7), ("PINGUELA", b.x - 7), ("BANHO DE LAMA", Mud.x - 3), ("MAMÃE", Mud.y + 8) }) { var p = r.Beside(q.Item2, 4.7f); p.y = Land.Y(p.x, p.z); var n = Kit.Node(st, p, "nome", new Vector3(0, r.Yaw(q.Item2) + 8, 0)).transform; Kit.Box(n, new Vector3(0, .6f, .02f), new Vector3(.08f, 1.3f, .08f), M("6f5a44"), false); float w = .35f + q.Item1.Length * .125f; Kit.Box(n, new Vector3(0, 1.25f, -.03f), new Vector3(w, .36f, .04f), Kit.Pbr("wooden_planks", 1.3f, Kit.Hex("c2a276")), false); Kit.Text(n, new Vector3(0, 1.25f, -.055f), q.Item1, .2f, Kit.Hex("3a2413")); } });
        a.Do(() => { for (int i = 0; i < 60; i++) { float x = Town.R(-305, -186), z = Town.R(-158, -66); if (Land.RoadDist(x, z) < 6.4f || Mathf.Abs(x + 207) < 4 && Mathf.Abs(z + 88) < 5 || x > -196 && z > -108 && z < -76) continue; if (i % 4 == 0) Bits.Rock(st, Land.P(x, z, -.1f), Town.R(.7f, 1.9f), true); else Deco.Put(i % 3 == 0 ? "fern" : "bush", st, Land.P(x, z, -.05f), i * 50, Town.R(.9f, 1.8f)); } });
        a.Do(() =>
        { // people by day
            var n = Kit.Node(a.dyn, Vector3.zero, "gente"); n.SetActive(false); Npc.Place("ped04", n.transform, new Vector3(Zito.x, Land.Y(Zito.x, Zito.z) + .03f, Zito.z), 90, Pose.HandsOnHips, "zito"); Npc.Place("ped10", n.transform, new Vector3(-190.4f, Land.Y(-190.6f, -99) + .17f, -99), 270, Pose.Idle, "lurdinha"); Npc.Place("ped02", n.transform, new Vector3(-191.4f, Land.Y(-191.4f, -88.5f) + .03f, -88.5f), 250, Pose.ArmsCrossed, "gil"); a.dyn.gameObject.AddComponent<ParkDay>().people = n;
            var h = Kit.Node(a.dyn, Hut + new Vector3(1.5f, 1.35f, -.4f), "quadro_tempos"); h.AddComponent<BoxCollider>().size = new Vector3(1, .7f, 2.2f); h.GetComponent<BoxCollider>().isTrigger = true; Simple.On(h, () => "[E] Tempos e medalhas", _ => Game.I.Open(new ParkBoard()), 3);
        });
    }
    /// Easier on soft ground: work vehicles and the trail bike, engines over the driven wheels.
    public static float Soft(Car c) { return c.def.id == "xt" ? .14f : c.Moto ? .34f : c.def.body == "pickup" || c.def.id == "c20" || c.def.id == "kombipk" ? .2f : c.def.rear || c.def.kind == Kind.Van ? .34f : .8f; }
}
public class ParkDay : MonoBehaviour { public GameObject people; float t; void Update() { if ((t -= Time.deltaTime) > 0) return; t = 1; bool on = Game.I.hour >= 8 && Game.I.hour < 18; if (people.activeSelf != on) people.SetActive(on); } }

/// The clock of the lap, the drag of the mud and the prizes. Does nothing away from the park.
public class ParkRun : MonoBehaviour
{
    public static ParkRun I; public bool running; public float time, s, lost; int part; float was = -1, slowT, sayT; bool near; public static float Best { get { return Story.V("pk_best"); } } public static int Got { get { return (int)Story.V("pk_medal"); } }
    public static void Make() { I = Region.I.gameObject.AddComponent<ParkRun>(); }
    static Car C { get { var p = Game.I ? Game.I.player : null; return p && p.Driving ? p.car : null; } }
    void FixedUpdate()
    {
        var c = C; near = c && (new Vector2(c.transform.position.x + 248, c.transform.position.z + 112)).sqrMagnitude < 85 * 85; if (!near) { if (running) Stop("Volta cancelada: você saiu da pista."); was = -1; return; }
        if (c.rb.isKinematic && !Test) return; float dt = Time.fixedDeltaTime, off; var r = ValePark.T; s = r.Nearest(c.transform.position, out off); bool on = off < 4.6f && Mathf.Abs(c.transform.position.y - r.At(s, out _).y) < 2.5f;
        if (on && off < 3.2f && (s > ValePark.Mud.x && s < ValePark.Mud.y || s > ValePark.Mud2.x && s < ValePark.Mud2.y)) { var v = c.rb.linearVelocity; float sp = v.magnitude; if (sp > 1.6f) c.rb.AddForce(-v * ValePark.Soft(c) * Mathf.Clamp01((sp - 1.6f) / 2) * c.rb.mass); c.dirt = Mathf.Min(1, c.dirt + dt * .05f * Mathf.Min(1, sp / 4)); if ((sayT -= dt) < 0 && sp > 2) { sayT = .5f; Fx.Burst(c.transform.position - c.transform.forward * 1.2f + Vector3.up * .2f, new Color(.3f, .19f, .1f), 7, 3.2f, .13f); } }
        float L = r.Length; bool cross = on && was >= 0 && was > L - 14 && s < 14; bool back = on && was >= 0 && was < 14 && s > L - 14;
        if (running)
        {
            time += dt; int k = Mathf.FloorToInt(s / L * 8); if (on && k == part + 1) part = k; if (!on) { lost += dt; if (lost > 4) { Stop("Fora da pista! Volte para a linha e tente de novo."); was = -1; return; } } else lost = 0; if (time > 400 || back) { Stop(null); was = s; return; }
            if (cross) { if (part >= 7) Finish(c); else Stop("Cortou caminho! O Zito viu. O Zito sempre vê."); Go(); }
        }
        else if (cross || on && was >= 0 && was < 3 && s >= 3 && s < 12 && Vector3.Dot(c.transform.forward, Dir(s)) > .5f) Go(); if (on) was = s;
    }
    static Vector3 Dir(float s) { Vector3 d; ValePark.T.At(s, out d); return d; } public static bool Test;
    void Go() { running = true; time = 0; part = 0; lost = 0; Sfx.Play("tick"); if (Best == 0 && !Story.Has("pk_told")) { Story.Set("pk_told"); Game.I.Say("Valendo! Uma volta inteira, sem cortar caminho.", UI.Yellow); } }
    void Stop(string why) { running = false; time = 0; if (why != null) { Game.I.Say(why, UI.Cream); Sfx.Play("error"); } }
    public string Last = "";
    void Finish(Car c)
    {
        float t = time; bool rec = Best == 0 || t < Best; Story.Add("pk_laps", 1); if (rec) Story.Set("pk_best", t); int m = 0; for (int i = 0; i < 3; i++) if (t <= ValePark.Medal[i]) m = i + 1; Last = t.ToString("F2") + " s, medal " + m; Game.I.Say("Volta: " + Txt(t) + (rec ? "  Seu melhor tempo!" : "  (melhor: " + Txt(Best) + ")"), rec ? UI.Green : UI.Cream); Sfx.Play(m > Got ? "win" : "coin"); StoryBus.Fire("park_lap", t);
        while (Got < m) { int g = Got; Story.Set("pk_medal", g + 1); Prize(g); }
    }
    static void Prize(int i)
    {
        var at = ValePark.Zito + new Vector3(1.2f, .7f, .8f); Game.I.Say(ValePark.MedalName[i] + "! " + new[] { "O Zito achou R$ 150 no bolso da camisa.", "R$ 300 e um jogo de pneus macios esperam ao lado do Zito.", "R$ 800 e uma peça rara esperam ao lado do Zito." }[i], UI.Yellow); Game.I.Earn(new[] { 150, 300, 800 }[i], ValePark.MedalName[i]); if (i == 1) ModItem.Make("pneus", at); if (i == 2) { var r = Rare.All.FirstOrDefault(x => !Rare.Found(x.id)); if (r != null) Rare.Give(r.id, at); else Game.I.Earn(1500, "Prêmio extra do barro"); }
    }
    public static string Txt(float t) { return t <= 0 ? "ainda sem tempo" : Mathf.FloorToInt(t / 60) + ":" + (t % 60).ToString("00.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','); }
    void OnGUI()
    {
        if (!running || !near || Game.I.panel != null || Game.I.paused || Game.I.title || Hud.Hide) return; UI.Begin(); GUI.depth = 1; int next = Got < 3 ? Got : 2; float y = 34; Trip.Box(ref y, "Volta  " + Txt(time) + (Best > 0 ? "   melhor " + Txt(Best) : ""), Mathf.Clamp01(s / ValePark.T.Length), time <= ValePark.Medal[2] ? UI.Yellow : time <= ValePark.Medal[1] ? Color.white : time <= ValePark.Medal[0] ? Kit.Hex("d08a50") : UI.Red);
    }
}
/// Times, medals and prizes.
public class ParkBoard : IPanel
{
    public void OnClose() { }
    public void Draw()
    {
        var r = new Rect(560, 230, 800, 600); UI.CreamPanel(r); if (UI.Close(r)) { Game.I.Close(); return; } UI.T(new Rect(r.x, r.y + 28, 800, 54), "Pista do Barro", UI.PaperH, 40, TextAnchor.MiddleCenter); UI.T(new Rect(r.x + 60, r.y + 86, 680, 34), "Seu melhor tempo: " + ParkRun.Txt(ParkRun.Best) + "   Voltas: " + (int)Story.V("pk_laps"), UI.PaperS, 23, TextAnchor.MiddleCenter); string[] pr = { "R$ 150, do bolso do Zito", "R$ 300 e um jogo de pneus macios", "R$ 800 e uma peça rara" };
        for (int i = 0; i < 3; i++) { var q = new Rect(r.x + 60, r.y + 142 + i * 96, 680, 84); bool has = ParkRun.Got > i; UI.Chip(q, has ? Kit.Hex("e9d9a8") : Kit.Hex("efe6d2"), 16); UI.Chip(new Rect(q.x + 14, q.y + 12, 60, 60), Kit.Hex(new[] { "b87a45", "bfc5ca", "e6b93c" }[i]), 30); UI.Icon(new Rect(q.x + 14, q.y + 12, 60, 60), has ? "check" : "flag", Color.white, 34); UI.T(new Rect(q.x + 92, q.y + 8, 440, 36), ValePark.MedalName[i], UI.PaperH, 26); UI.T(new Rect(q.x + 92, q.y + 44, 560, 32), "até " + ParkRun.Txt(ValePark.Medal[i]) + "  •  " + pr[i], UI.PaperS, 21); }
        UI.T(new Rect(r.x + 60, r.y + 446, 680, 110), "No barro, vão melhor: picape, Kombi, Fusca e moto de trilha.\nCruze a linha para começar. Se parar na subida, desça de ré e tente de novo.", UI.PaperS, 21, TextAnchor.UpperCenter);
    }
}
