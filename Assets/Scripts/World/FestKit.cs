using System;
using System.Collections.Generic;
using UnityEngine;

/// Things every party needs: stalls, arches, strings of flags and lamps, hats, food, cups, confetti. All plain meshes that get merged.
public static class FestKit
{
    static Material M(string h, float s = .25f, float m = 0) { return Buildings.M(h, s, m); }
    static void Bx(Transform p, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool col = false) { Buildings.Bx(p, x0, x1, y0, y1, z0, z1, m, col); }
    public static Material Wood { get { return Kit.Pbr("wooden_planks", 1.4f, Kit.Hex("ffe2bd"), .8f); } }

    /// Fair stall, counter towards -Z of the node (yaw 0 = the customer stands south of it and looks north).
    public static Transform Stall(Transform p, Vector3 at, float yaw, string name, string sub, string a, string b, float w = 3)
    {
        var n = Kit.Node(p, at, "barraca", new Vector3(0, yaw, 0)).transform; float h = w / 2; var post = M("8a5a34", .15f); foreach (int x in new[] { -1, 1 }) { Kit.Cyl(n, new Vector3(x * h, 1.2f, -.7f), .045f, 2.4f, post, null, false, 8); Kit.Cyl(n, new Vector3(x * h, 1.35f, .9f), .045f, 2.7f, post, null, false, 8); Bx(n, x * h - .02f, x * h + .02f, .1f, .95f, -.66f, .86f, Buildings.Dbl(b)); }
        Bx(n, -h, h, .1f, .95f, -.72f, -.66f, Wood); Bx(n, -h - .08f, h + .08f, .95f, 1, -.86f, -.3f, Wood); Bx(n, -h, h, .1f, 2.5f, .86f, .9f, Buildings.Dbl(b)); Deco.Col(n, new Vector3(0, .55f, -.5f), new Vector3(w, 1.1f, .6f)); Deco.Col(n, new Vector3(0, 1.2f, .88f), new Vector3(w, 2.4f, .1f));
        int k = Mathf.RoundToInt(w / .4f); for (int i = 0; i < k; i++) { float x = -h - .1f + (i + .5f) * (w + .2f) / k, d = (w + .2f) / k; var m = Buildings.Dbl(i % 2 == 0 ? a : b); Kit.Box(n, new Vector3(x, 2.62f, .06f), new Vector3(d, .03f, 2.1f), m, false, new Vector3(-9, 0, 0)); Kit.Box(n, new Vector3(x, 2.33f, -1), new Vector3(d, .26f, .02f), m, false); }
        Buildings.Sign(n, -h + .15f, h - .15f, 2.02f, 2.42f, -1.06f, name, "5a2430", "fff4dc", sub); return n;
    }
    /// Entrance arch; its text is read when walking along the node's +Z.
    public static Transform Arch(Transform p, Vector3 at, float yaw, float w, string text, string sub, string bg, string fg, string c1, string c2)
    {
        var n = Kit.Node(p, at, "portal", new Vector3(0, yaw, 0)).transform; foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 8; i++) Kit.Cyl(n, new Vector3(s * w / 2, .22f + i * .44f, 0), .14f, .44f, M(i % 2 == 0 ? c1 : c2, .3f), null, false, 12); Kit.Ball(n, new Vector3(s * w / 2, 3.72f, 0), Vector3.one * .42f, M(fg, .4f)); Deco.Col(n, new Vector3(s * w / 2, 1.8f, 0), new Vector3(.3f, 3.6f, .3f)); }
        Bx(n, -w / 2, w / 2, 3, 3.95f, -.05f, .05f, M(bg, .3f)); Bx(n, -w / 2, w / 2, 2.94f, 3, -.07f, .07f, M(fg, .3f)); Bx(n, -w / 2, w / 2, 3.95f, 4.01f, -.07f, .07f, M(fg, .3f)); foreach (int s in new[] { -1, 1 }) { var e = new Vector3(0, s < 0 ? 0 : 180, 0); Kit.Text(n, new Vector3(0, 3.55f, s * .07f), text, Mathf.Min(.52f, w * .9f / (text.Length * .62f)), Kit.Hex(fg), e); Kit.Text(n, new Vector3(0, 3.17f, s * .07f), sub, .17f, Kit.Hex(fg), e); } return n;
    }
    public static void Pole(Transform p, Vector3 at, float h, string col) { Kit.Cyl(p, at + Vector3.up * h / 2, .05f, h, M(col, .3f), null, false, 8); Kit.Ball(p, at + Vector3.up * h, Vector3.one * .14f, M("f6e6b0", .4f)); Deco.Col(p, at + Vector3.up * 1, new Vector3(.14f, 2, .14f)); }
    /// Flags and lamps over the party ground, from pole to pole, and over the street in front of the church (high enough for lorries).
    public static void Strings(Venue v, string pole, string[] flags, string[] bulbs, bool star = true)
    {
        var o = v.O; var P = new[] { new Vector3(-9.6f, 0, -13.5f), new Vector3(9.4f, 0, -13.5f), new Vector3(-9.6f, 0, 0), new Vector3(9.4f, 0, 0), new Vector3(-9.6f, 0, 13.4f), new Vector3(9.4f, 0, 13.4f) }; const float H = 4.4f; var up = Vector3.up * (H - .1f);
        v.steps.Add(() => { foreach (var q in P) Pole(v.st, o + q, H, pole); });
        int[,] L = { { 0, 3 }, { 1, 2 }, { 2, 3 }, { 2, 5 }, { 3, 4 }, { 4, 5 }, { 0, 1 }, { 0, 2 }, { 1, 3 } }; for (int i = 0; i < L.GetLength(0); i++) { var a = o + P[L[i, 0]] + up; var b = o + P[L[i, 1]] + up; int k = i; v.steps.Add(() => { Deco.Bunting(v.st, a, b, .035f * (a - b).magnitude, .3f, flags); if (k < 6) Deco.Fairy(v.st, a + Vector3.down * .12f, b + Vector3.down * .12f, .04f * (a - b).magnitude, (int)((a - b).magnitude / .95f), bulbs); }); }
        v.steps.Add(() => { for (int i = 0; i < 5; i++) { float x = -114 + i * 8.6f; if (i == 2) x += 1.2f; foreach (int s in new[] { -1, 1 }) Kit.Cyl(v.st, new Vector3(x, 3, s * 5.35f), .04f, 5.9f, M(pole, .3f), null, false, 8); Vector3 a = new Vector3(x, 5.85f, -5.35f), b = new Vector3(x, 5.85f, 5.35f); Deco.Bunting(v.st, a, b, .25f, .34f, flags); Deco.Fairy(v.st, a + Vector3.down * .1f, b + Vector3.down * .1f, .3f, 10, bulbs); } });
        v.Lamp(o + new Vector3(-6, 4, -8), "ffd09a", 13, 1.5f); v.Lamp(o + new Vector3(5, 4, 1), "ffd09a", 14, 1.5f); v.Lamp(o + new Vector3(-5, 4, 9), "ffd09a", 13, 1.5f);
    }
    /// Loudspeaker tower.
    public static void Speakers(Transform p, Vector3 at, float yaw, int n = 2) { var q = Kit.Node(p, at, "caixas", new Vector3(0, yaw, 0)).transform; for (int i = 0; i < n; i++) { Bx(q, -.34f, .34f, i * .82f, i * .82f + .8f, -.26f, .26f, M("1c1c22", .3f)); Kit.Cyl(q, new Vector3(0, i * .82f + .3f, -.265f), .24f, .02f, M("3a3a44", .5f), new Vector3(90, 0, 0), false, 18); Kit.Cyl(q, new Vector3(0, i * .82f + .65f, -.265f), .09f, .02f, M("4a4a56", .5f), new Vector3(90, 0, 0), false, 12); } Deco.Col(q, new Vector3(0, n * .41f, 0), new Vector3(.7f, n * .82f, .54f)); }
    public static void Table(Transform p, Vector3 at, float yaw, string col) { Buildings.PlasticSet(p, at.x, at.y, at.z, yaw, 3, col); Deco.Col(p, at + Vector3.up * .37f, new Vector3(.75f, .75f, .75f)); }
    /// Food or drink on a counter that you can buy.
    public static void Food(Venue v, Transform stall, float x, string label, float price, float hunger, float tired, string who, Action<Transform> look, params string[] lines)
    {
        var g = Kit.Node(v.root, stall.TransformPoint(new Vector3(x, 1.0f, -.58f)), "comida", stall.eulerAngles); look(g.transform); var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(.62f, .5f, .5f); c.center = Vector3.up * .2f; string id = Npc.ModelOf(who); float t = -9;
        Simple.On(g, () => Fest.Open(v.ev) ? "[E] " + label + "  " + Game.Brl(price) : null, p => { if (!Fest.Open(v.ev) || Time.time - t < .6f || !Game.I.Pay(price, label)) return; t = Time.time; Game.I.hunger = Mathf.Max(0, Game.I.hunger - hunger); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - tired); Sfx.Play("eat"); if (lines.Length > 0) Game.I.Speak(Cast.Name(who), lines[UnityEngine.Random.Range(0, lines.Length)], Girl.Portrait(id)); StoryBus.Fire("fest_food:" + label, price); }, 2.8f);
    }
    // ---------- looks of the food ----------
    public static void Bowls(Transform t, string inside, string bowl = "f4f0e6") { for (int i = 0; i < 3; i++) { var p = new Vector3((i - 1) * .17f, .035f, i % 2 * .1f); Kit.Cone(t, p, .045f, .075f, .07f, M(bowl, .5f), null, 14); Kit.Cyl(t, p + Vector3.up * .032f, .066f, .012f, M(inside, .4f), null, false, 14); } }
    public static void Pamonha(Transform t) { for (int i = 0; i < 5; i++) { var p = new Vector3((i % 3 - 1) * .15f, .04f + i / 3 * .07f, i / 3 * .02f); Kit.Box(t, p, new Vector3(.12f, .06f, .2f), M("b9cf62", .2f), false, new Vector3(0, i * 9, 0)); Kit.Box(t, p + Vector3.up * .004f, new Vector3(.125f, .065f, .02f), M("7f9a3a", .2f), false, new Vector3(0, i * 9, 0)); } }
    public static void Pot(Transform t, string liquid) { Kit.Cyl(t, new Vector3(0, .13f, 0), .17f, .26f, M("8f959c", .6f, .7f), null, false, 20); Kit.Cyl(t, new Vector3(0, .255f, 0), .155f, .02f, M(liquid, .7f), null, false, 20); Kit.Cyl(t, new Vector3(.12f, .32f, 0), .008f, .3f, M("d9dde2", .7f, .8f), new Vector3(0, 0, -25), false, 6); for (int i = 0; i < 3; i++) Kit.Cone(t, new Vector3(.27f, .04f, -.12f + i * .11f), .025f, .035f, .08f, M("d8a26a", .3f), null, 10); }
    public static void Goods_(Transform t, string id, int n, float s = 1) { for (int i = 0; i < n; i++) Goods.Put(id, t, new Vector3((i - (n - 1) / 2f) * .16f, 0, i % 2 * .06f), i * 37, s); }
    public static void Corn(Transform t) { for (int i = 0; i < 5; i++) { var p = new Vector3((i - 2) * .1f, .035f, i % 2 * .05f); Kit.Cyl(t, p, .026f, .2f, M("ffc83a", .3f), new Vector3(90, i * 7, 0), false, 10); Kit.Cone(t, p + new Vector3(0, 0, .11f), .03f, .008f, .1f, M("8ab04a", .2f), new Vector3(90, 0, 0), 8); } }

    // ---------- hats ----------
    static readonly HashSet<string> baked = new HashSet<string> { "goggles", "cap", "beret", "strawhat", "catears", "crown", "helmet", "glasses_round", "glasses_heart", "sunglasses", "headphones", "djphones", "scarf" };
    /// Puts something on somebody's head: a wearable of the girls, or noel, elfo, bobo, peruca:<colour>, cartola, flor.
    public static void Hat(Girl g, string kind)
    {
        foreach (var k in kind.Split('+'))
        {
            var head = g.Bone(k == "scarf" ? "neck" : "head"); if (!head) continue; if (baked.Contains(k)) { var w = Girl.WearItem(k, head); if (w) { Kit.SetLayer(w, g.gameObject.layer); foreach (var c in w.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(c); } continue; }
            var q = k.Split(':'); var n = Kit.Node(null, Vector3.zero, "chapeu").transform; n.SetPositionAndRotation(new Vector3(head.position.x, g.transform.position.y + g.Height * g.transform.lossyScale.y, head.position.z), g.transform.rotation); Build(n, q[0], q.Length > 1 ? q[1] : "ff6fb0"); n.SetParent(head, true); Kit.SetLayer(n.gameObject, g.gameObject.layer); foreach (var r in n.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    static void Build(Transform n, string k, string col)
    {
        if (k == "noel" || k == "elfo") { var r = M(k == "noel" ? "d8262c" : "2f9a4a", .1f); var w = M("fbf8f2", .05f); Kit.Torus(n, new Vector3(0, -.075f, .005f), .105f, .028f, w); Kit.Cone(n, new Vector3(0, .01f, 0), .115f, .06f, .16f, r, null, 18); Kit.Cone(n, new Vector3(.045f, .12f, -.015f), .062f, .02f, .13f, r, new Vector3(0, 0, -38), 14); Kit.Ball(n, new Vector3(.115f, .155f, -.015f), Vector3.one * .065f, w); if (k == "elfo") foreach (int s in new[] { -1, 1 }) Kit.Cone(n, new Vector3(s * .115f, -.16f, 0), .022f, .002f, .09f, M("ffd9c0", .1f), new Vector3(0, 0, -s * 65), 8); }
        else if (k == "barba") { var w = M("fbf8f2", .02f); Kit.Ball(n, new Vector3(0, -.27f, .1f), new Vector3(.18f, .2f, .13f), w); Kit.Ball(n, new Vector3(0, -.35f, .095f), new Vector3(.13f, .17f, .11f), w); foreach (int s in new[] { -1, 1 }) Kit.Ball(n, new Vector3(s * .035f, -.205f, .15f), new Vector3(.08f, .035f, .04f), w, new Vector3(0, 0, -s * 14)); }
        else if (k == "bobo") { string[] c = { "e8447c", "ffd23a", "3aa6e0" }; for (int i = 0; i < 3; i++) { float a = (i - 1) * 62; var d = Quaternion.Euler(0, 0, -a); Kit.Cone(n, d * new Vector3(0, .075f, 0), .07f, .018f, .2f, M(c[i], .2f), new Vector3(0, 0, -a), 12); Kit.Ball(n, d * new Vector3(0, .19f, 0), Vector3.one * .045f, M("ffe27a", .7f, .6f)); } Kit.Torus(n, new Vector3(0, -.055f, 0), .1f, .018f, M("5a2a8a", .3f)); }
        else if (k == "peruca") { var m = M(col, .15f); for (int i = 0; i < 11; i++) { float a = i * 2.4f, y = -.02f - i * .012f, r = .035f + i * .008f; Kit.Ball(n, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r - .015f), Vector3.one * .13f, m); } }
        else if (k == "cartola") { var m = M(col, .5f); Kit.Cyl(n, new Vector3(0, -.055f, 0), .17f, .014f, m, null, false, 22); Kit.Cone(n, new Vector3(0, .055f, 0), .1f, .115f, .21f, m, null, 22); Kit.Cyl(n, new Vector3(0, -.02f, 0), .107f, .04f, M("ffd23a", .5f, .4f), null, false, 22); }
        else if (k == "flor") { for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; Kit.Ball(n, new Vector3(.095f + Mathf.Cos(a) * .026f, -.095f + Mathf.Sin(a) * .026f, .045f), new Vector3(.034f, .034f, .014f), M(col, .2f)); } Kit.Ball(n, new Vector3(.095f, -.095f, .052f), Vector3.one * .024f, M("ffd23a", .3f)); }
    }

    // ---------- paper in the air ----------
    static readonly string[] paper = { "ff5fa2", "ffd23a", "43b7ea", "58cf7a", "b98aff" }; static readonly Dictionary<string, Material> bits = new Dictionary<string, Material>();
    static ParticleSystem Paper(Transform p, Vector3 at, string col, float rate, float speed, float cone, float life, float size) { var s = Fx.PS(p, at, false, Kit.Hex(col), size, 1, life, speed, .16f, rate, cone); Material m; if (!bits.TryGetValue(col, out m) || !m) { m = new Material(Kit.Sh("Particle")); m.SetFloat("_Dst", 10); bits[col] = m; } s.GetComponent<ParticleSystemRenderer>().sharedMaterial = m; var r = s.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-5, 5); return s; }
    /// A handful at once.
    public static void Confetti(Vector3 at, int n = 40, float speed = 4.5f) { Sfx.At("snap", at, .8f, 1.2f); foreach (var c in paper) { var s = Paper(null, at, c, 0, speed, 38, 3.2f, .05f); s.Emit(n / paper.Length); UnityEngine.Object.Destroy(s.gameObject, 5); } }
    /// A machine that keeps throwing it.
    public static List<ParticleSystem> Cannon(Transform p, Vector3 at, float rate) { var l = new List<ParticleSystem>(); foreach (var c in paper) l.Add(Paper(p, at, c, rate / paper.Length, 5, 42, 4.5f, .05f)); return l; }

    // ---------- keepsakes for the shelf in the workshop, about 25 cm ----------
    public static void Keepsake(Transform t, string id)
    {
        if (id == "fusca") { var c = M("6fc3df", .7f); Bx(t, -.12f, .12f, 0, .02f, -.07f, .07f, Wood); Kit.Ball(t, new Vector3(0, .075f, 0), new Vector3(.2f, .07f, .095f), c); Kit.Ball(t, new Vector3(-.005f, .105f, 0), new Vector3(.12f, .085f, .08f), c); Kit.Ball(t, new Vector3(-.005f, .108f, 0), new Vector3(.1f, .068f, .084f), M("22303a", .8f)); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { Kit.Cyl(t, new Vector3(x * .06f, .045f, z * .043f), .024f, .014f, M("1a1a1e", .3f), new Vector3(90, 0, 0), false, 14); Kit.Ball(t, new Vector3(x * .06f, .066f, z * .04f), new Vector3(.062f, .04f, .03f), c); } }
        else if (id == "carnaval") { Bx(t, -.09f, .09f, 0, .02f, -.05f, .05f, M("3a1f4f", .4f)); Kit.Cyl(t, new Vector3(0, .09f, 0), .006f, .16f, M("e0b84a", .8f, .9f), null, false, 8); foreach (int s in new[] { -1, 1 }) { Kit.Ball(t, new Vector3(s * .05f, .2f, 0), new Vector3(.11f, .07f, .03f), M("e86ad0", .6f)); Kit.Ball(t, new Vector3(s * .05f, .2f, -.013f), new Vector3(.05f, .028f, .012f), M("241428", .3f)); } for (int i = 0; i < 5; i++) Kit.Cone(t, new Vector3((i - 2) * .025f, .275f, 0), .012f, .002f, .13f, M(paper[i], .3f), new Vector3(0, 0, (2 - i) * 17), 8); }
        else if (id == "junina") { Bx(t, -.07f, .07f, 0, .02f, -.05f, .05f, Wood); Kit.Cyl(t, new Vector3(0, .15f, .03f), .005f, .3f, M("8a5a34"), null, false, 6); for (int i = 0; i < 6; i++) { Kit.Cone(t, new Vector3(0, .1f + i * .03f, 0), i < 3 ? .03f + i * .014f : .072f - (i - 3) * .014f, i < 3 ? .044f + i * .014f : .058f - (i - 3) * .014f, .03f, Kit.Glow(Kit.Hex(i % 2 == 0 ? "ff7a3a" : "ffd23a"), .5f), null, 14); } }
        else { Kit.Cyl(t, new Vector3(0, .02f, 0), .09f, .04f, M("8a3a2a", .4f), null, false, 20); Kit.Cone(t, new Vector3(0, .075f, 0), .045f, .02f, .07f, M("2f8a4a", .2f), null, 12); Kit.Cone(t, new Vector3(0, .12f, 0), .032f, .002f, .06f, M("2f8a4a", .2f), null, 12); Bx(t, .03f, .075f, .04f, .058f, -.02f, .015f, M("d8262c", .6f)); Kit.Ball(t, new Vector3(0, .11f, 0), Vector3.one * .19f, Kit.Glass(new Color(.8f, .92f, 1, .22f))); }
    }
}
