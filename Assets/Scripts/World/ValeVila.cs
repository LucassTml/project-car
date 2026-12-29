using System;
using System.Collections.Generic;
using UnityEngine;

/// The ghost village of the closed sugar mill: buildings, what lies around, bridge and signs. Static things are merged by the Region.
public static class ValeVila
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }
    static Vector3 P(float x, float z, float y = 0) { return Vale.P(x, z, y); }
    /// On the real ground, which rises at the edges of the village.
    public static Vector3 G(float x, float z, float up = 0) { var q = P(x, z); q.y = Land.Y(q.x, q.z) + up; return q; }
    static Transform N(Transform p, float x, float z, float yaw, string name, float y = 0) { return Kit.Node(p, P(x, z, y), name, new Vector3(0, yaw, 0)).transform; }
    // ---------- places (local to the village) used by the mystery ----------
    public static readonly Vector2 Usina = new Vector2(10, 12), Capela = new Vector2(-27, 14), Loja = new Vector2(-14, -8), Galpao = new Vector2(-38, 25), Paiol = new Vector2(-16, 33), Chamine = new Vector2(29, 23), Caixa = new Vector2(36, 9);
    /// Row houses: x of the middle, all look north. 0 Neide's, 1 ruin, 2 the radio's, 3 Olavo's, 4 beside the store.
    public static readonly float[] Casas = { 3, 12, 21, 30, -31 };
    public static Vector3 Casa(int i, float x, float z, float y = .12f) { return P(Casas[i] - x, -8 - z, y); }
    public static Vector3 Na(Vector2 b, float x, float z, float y = .14f) { return P(b.x + x, b.y + z, y); }
    public static readonly Vector3 Praca = Vale.P(-20, 6), Banco = Vale.P(-15.5f, 9.2f);

    /// Every mesh stands in the way as it is (walls with their real openings).
    static GameObject Solid(string name, Transform p, Vector3 at, float yaw = 0)
    {
        var g = Deco.Put(name, p, at, yaw); foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; var m = f.GetComponent<Renderer>().sharedMaterial; if (m && m.name.StartsWith("mmP=") && lit.Add(m)) m.color *= m.name.Contains("plaster") ? 2.3f : m.name.Contains("brick") ? 1.8f : 1.45f; } return g;
    }
    /// The scanned textures are dark; model material names cannot go above white, so it is done here, once per material.
    static readonly HashSet<Material> lit = new HashSet<Material>();
    static void Green(Transform st, Vector3 at, float s, int k) { Deco.Put(k % 4 == 0 ? "bush_flor" : k % 4 == 1 ? "fern" : k % 4 == 2 ? "samambaia" : "bush", st, at + Vector3.up * (k % 4 == 2 ? .4f * s : -.06f), k * 77, s); }

    public static void Plan()
    {
        Deck(); var ch = Region.New("valechamine", P(29, 23).x, P(29, 23).z, 6, 700); ch.Do(() => { Solid("vale_chamine", ch.st, P(Chamine.x, Chamine.y, -.1f)); Solid("vale_caixa", ch.st, P(Caixa.x, Caixa.y, -.3f), 20); });
        var a = Region.New("usina", Vale.O.x - 2, Vale.O.z + 8, 50, 185); a.cell = 48; var st = a.st;
        a.Do(() => { Solid("vale_usina", st, P(Usina.x, Usina.y)); Kit.Box(st, P(Usina.x, Usina.y - .5f, 5.3f), new Vector3(9.4f, 1.15f, .08f), M("dccda6", .08f), false); ValeLife.Fit(Kit.Text(st, P(Usina.x, Usina.y - .56f, 5.45f), "USINA BOA ESPERANÇA", .6f, Kit.Hex("4a2a18")), 8.8f); Kit.Text(st, P(Usina.x, Usina.y - .56f, 4.96f), "açúcar • aguardente • 1921", .27f, Kit.Hex("5e3a24")); });
        a.Do(() => { var n = Kit.Node(st, P(Usina.x + 10.8f, Usina.y + 10.8f, .12f), "escritorio").transform; Deco.Put("desk", n, new Vector3(-.2f, 0, .9f), 180); Deco.Prop("wooden_bookshelf_worn", n, new Vector3(1.6f, 0, -1), 270, 1, true); Deco.Prop("painted_wooden_chair_01", n, new Vector3(-.3f, 0, -.1f), 20); Deco.Prop("wall_clock", n, new Vector3(-.3f, 2, 1.86f), 180, 1.4f); Deco.Prop("office_notepads", n, new Vector3(-.7f, .78f, .9f), 12); foreach (int i in new[] { 0, 1, 2 }) Deco.Prop("cardboard_box_01", n, new Vector3(1.4f, i * .33f, .9f - (i == 2 ? .1f : 0)), i * 14); });
        a.Do(() => { Solid("vale_capela", st, P(Capela.x, Capela.y)); Kit.Text(st, P(Capela.x, Capela.y - .19f, 3.1f), "1928", .3f, Kit.Hex("4a3b28")); for (int i = 0; i < 9; i++) Kit.Cyl(st, Na(Capela, -.75f + i * .19f, 7.45f + (i % 2) * .16f, 1.4f + .045f), .022f, .09f + (i % 3) * .03f, M("f2ead2", .5f), null, false, 8); foreach (int s in new[] { -1, 1 }) Deco.Prop("planter_pot_clay", st, Na(Capela, s * 1.7f, -.7f), 0, 1.1f); foreach (int s in new[] { -1, 1 }) Deco.Put("bush_flor", st, Na(Capela, s * 1.7f, -.7f, .3f), 40, .6f); });
        a.Do(() => { Solid("vale_armazem", st, P(Loja.x, Loja.y), 180); var n = N(st, Loja.x, Loja.y, 180, "loja"); Kit.Text(n, new Vector3(0, 3.83f, -.2f), "ARMAZÉM DO POVO", .36f, Kit.Hex("f0e0bd")); Kit.Text(n, new Vector3(0, 3.54f, -.2f), "secos, molhados e fiado (até 1987)", .14f, Kit.Hex("e2cfa6")); Deco.Prop("cashregister_01", n, new Vector3(1.6f, 1.22f, 3.5f), 190); foreach (var q in new[] { new Vector3(-3.6f, .55f, 6.9f), new Vector3(-2.7f, 1.2f, 6.9f), new Vector3(.4f, .55f, 6.9f), new Vector3(3.6f, 1.2f, 6.9f) }) Deco.Prop(q.x > 3 ? "can_rusted" : q.x > 0 ? "wooden_crate_01" : "oil_tin", n, q, q.x * 40, q.x > 0 && q.x < 1 ? .7f : 1.3f); Deco.Prop("wooden_crate_02", n, new Vector3(-3.6f, .16f, 1.4f), 14, 1, true); Deco.Prop("barrel_03", n, new Vector3(4.1f, .16f, 1.6f), 0, 1, true); Deco.Prop("wicker_basket_01", n, new Vector3(-3, .16f, 2.1f), 0, 1.4f); });
        a.Do(() => { var n = N(st, -21.6f, -5.6f, 180, "bomba"); Solid("vale_bomba", n, Vector3.zero); Bits.Bx(n, -1.4f, 1.4f, -.1f, .06f, -.8f, .8f, Buildings.Concrete, true); Kit.Text(n, new Vector3(0, .72f, -.24f), "0,17 o litro", .07f, Kit.Hex("f0e0bd")); Green(st, P(-22.6f, -6.2f), 1.1f, 1); });
        for (int k = 0; k < 5; k++) { int i = k; a.Do(() => House(st, i)); }
        a.Do(() => { Solid("vale_galpao", st, P(Galpao.x, Galpao.y)); Kit.Text(st, Na(Galpao, 0, -.09f, 3.25f), "OFICINA DA USINA", .26f, Kit.Hex("d9c9a4")); });
        a.Do(() => { Solid("vale_paiol", st, P(Paiol.x, Paiol.y)); for (int i = 0; i < 26; i++) { float t = i * 2.4f; float x = Mathf.Lerp(-6.4f, 6.4f, (i * .37f) % 1), z = 1 + (i * .61f % 1) * 9; Green(st, Na(Paiol, x, z, 4.1f * Mathf.Pow(Mathf.Max(.02f, 1 - Mathf.Pow(Mathf.Abs(x) / 7, 2.4f)), .55f) - .15f), Town.R(.8f, 1.7f), i); } });
        a.Do(() => Rails(st));
        // the square: flagpole, dry fountain, benches, mango tree
        a.Do(() => { Kit.Cyl(st, P(-20, 7, .02f), 3.4f, .06f, Kit.Pbr("brick_pavement_02", 1.6f, Kit.Hex("c9b9a4")), null, false, 28); Kit.Cyl(st, P(-20, 7, .3f), 1.35f, .6f, Buildings.Concrete, null, true, 18); Kit.Cyl(st, P(-20, 7, .61f), 1.12f, .02f, M("4b5a34"), null, false, 18); Kit.Cyl(st, P(-20, 7, .9f), .16f, 1.1f, Buildings.Concrete, null, true, 10); Kit.Cyl(st, P(-20, 7, 1.45f), .5f, .12f, Buildings.Concrete, null, false, 16); Green(st, P(-20.4f, 7.5f, .6f), .7f, 1); Town.Tree(st, P(-33.5f, 5.5f), 0, 1.7f); Town.Tree(st, P(-7.5f, 31), 0, 1.4f); foreach (var q in new[] { new Vector3(-24.4f, 9.6f, -60), new Vector3(-24.6f, 4.8f, -110) }) Town.Bench(st, P(q.x, q.y, .03f), q.z); });
        // wrecks taken over by plants
        a.Do(() => { Wreck(st, "c20", "7a8a72", 27.5f, 6.5f, 78); Wreck(st, "kombi", "9a8f70", 7.4f, 8.4f, 200); Wreck(st, "fusca", "8a5a48", 15.8f, -17, 25); });
        a.Do(() => { Deco.Put("wreck", st, P(-43, 20.5f), 60); Deco.Col(st, P(-43, 20.5f, .7f), new Vector3(3, 1.4f, 3)); Deco.Put("tyrestack", st, P(-42.4f, 27), 10); Deco.Prop("barrel_03", st, P(-33.3f, 27), 0, 1, true); Deco.Prop("wooden_ladder", st, P(-33.7f, 29.4f), 90); Deco.Put("clothesline", st, P(25.5f, -14.5f), 90); });
        // overgrowth along the walls, stumps of cane, fallen posts
        for (int part = 0; part < 4; part++) { int pt = part; a.Do(() => { for (int i = 0; i < 34; i++) { float x = Town.R(-45, 39), z = Town.R(-22, 32); if (Mathf.Abs(z) < 5 || Blocked(x, z)) continue; if (i % 3 == 0 && !(z > 0 && z < 12)) Bits.Wild(st, G(x, z, -.05f), pt % 4, Town.R(.35f, .6f), false); else Green(st, G(x, z), Town.R(.8f, 1.9f), i + pt); } }); }
        a.Do(() => { for (int i = 0; i < 30; i++) { float u = i / 30f; var q = i < 15 ? new Vector2(Mathf.Lerp(-2, 22.5f, u * 2), 11.5f) : i < 24 ? new Vector2(Mathf.Lerp(-2.5f, 22.5f, (i - 15) / 9f), 25.7f) : new Vector2(23.6f, 13 + (i - 24) * 2); if (i < 15 && Mathf.Abs(q.x - 10) < 3) continue; Green(st, P(q.x, q.y), Town.R(.7f, 1.7f), i); } for (int i = 0; i < 8; i++) { var w = P(Usina.x - 12.4f + i * 3.3f, Usina.y - .35f, 4.4f + (i % 3) * .7f); if (Mathf.Abs(w.x - P(Usina.x, 0).x) > 3) Deco.Put("samambaia", st, w, i * 60, Town.R(1, 1.8f)); } });
        // old street lamps without light, power line down, fence
        a.Do(() => { foreach (float x in new[] { -8f, 9, 26 }) { Kit.Cyl(st, P(x, 5.2f, 2.15f), .09f, 4.9f, M("5b4a38"), new Vector3(x == 9 ? 9 : 0, 0, x == 26 ? -4 : 2), true, 8); Kit.Box(st, P(x + (x == 26 ? .147f : -.073f), x == 9 ? 5.45f : 5.1f, 4.4f), new Vector3(.06f, .06f, .9f), M("4c5154", .4f, .6f), false); } Bits.Fence(st, new Vector2(P(-46, 0).x, P(0, 5).z), new Vector2(P(-46, 0).x, P(0, 18).z), "6f5a44", 1.05f); Bits.Fence(st, new Vector2(P(33, 0).x, P(0, -18).z), new Vector2(P(6, 0).x, P(0, -21).z), "6f5a44", 1.05f); });
        a.Do(() => ValeLife.Make(a));
        Signs(); Mato.Plan();
    }
    static bool Blocked(float x, float z)
    {
        if (x > -5 && x < 25 && z > 10 && z < 27 || x > -31 && x < -23 && z > 11 && z < 24 || x > -43 && x < -33 && z > 21 && z < 32 || x > -21 && x < -11 && z > 17 || x > -20 && x < -8 && z < -4 && z > -17 || x > -26 && x < -14 && z > 1 && z < 12 || Mathf.Abs(x - Caixa.x) < 3 && Mathf.Abs(z - Caixa.y) < 3 || Mathf.Abs(x + 32) < 8 && z > 15 && z < 28) return true; foreach (float h in Casas) if (Mathf.Abs(x - h) < 4 && z < -4 && z > -15) return true; return Land.RoadDist(P(x, z).x, P(x, z).z) < 5.5f;
    }
    static void Wreck(Transform st, string id, string col, float x, float z, float yaw)
    {
        var n = N(st, x, z, yaw, "carcaca", Land.Y(P(x, z).x, P(x, z).z) - Vale.H - .1f); Bits.ParkedCar(n, id, col, Vector3.zero, 0, 1, 1); var d = PartDB.Car(id); for (int i = 0; i < 9; i++) { float t = i * .7f; Green(n, new Vector3(Mathf.Cos(t) * d.wid * .62f, .12f, Mathf.Sin(t) * d.len * .52f), .7f + (i % 3) * .35f, i); } Green(n, new Vector3(.1f, d.kind == Kind.Van || id == "c20" ? .9f : d.prof[1] - .05f, d.len * .28f), .8f, 1);
    }
    static void House(Transform st, int i)
    {
        string kind = i == 1 ? "c" : i == 2 || i == 4 ? "b" : "a"; Solid("vale_casa_" + kind, st, P(Casas[i], -8), 180); var n = N(st, Casas[i], -8, 180, "casa" + i, .12f); Bits.Bx(n, -3.2f, 3.2f, -.9f, -.13f, .02f, 5.58f, Buildings.Concrete); int no = i == 4 ? 1 : 3 + i; Kit.Text(n, new Vector3(.35f, 1.75f, -.12f), "nº " + no, .16f, Kit.Hex("3a2f28"));
        if (i == 1) { Green(st, Casa(1, -1.6f, 3.6f), 1.7f, 0); Green(st, Casa(1, -2, 2), 1.4f, 1); Bits.Wild(st, Casa(1, -1.4f, 4.4f, 0), 1, .5f, false); return; }
        var bed = Kit.Node(n, new Vector3(-1.9f, 0, 4.3f), "cama", new Vector3(0, 90, 0)).transform; Bits.Bx(bed, -.42f, .42f, .22f, .32f, -.95f, .95f, M("6b4c30")); Bits.Bx(bed, -.4f, .4f, .32f, .44f, -.92f, .92f, M(i == 0 ? "c99a9a" : "a7a08a", .05f)); foreach (float z in new[] { -.95f, .95f }) Bits.Bx(bed, -.42f, .42f, 0, z < 0 ? .9f : .6f, z - .03f, z + .03f, M("5b3f28"));
        Deco.Prop("painted_wooden_chair_01", n, new Vector3(1.3f, 0, 3.4f), i * 50); Deco.Prop("dining_table", n, new Vector3(1.9f, 0, 2.2f), 90, .62f, true); Deco.Prop(i == 3 ? "vintage_flashlight" : "pot_enamel_01", n, new Vector3(1.8f, .5f, 2), i * 33); Deco.Prop("painted_wooden_cabinet", n, new Vector3(2.7f, 0, 4.8f), 270, .8f, true); Deco.Prop(i % 2 == 0 ? "wooden_broom" : "wooden_bucket_01", n, new Vector3(-2.9f, 0, .5f), 30);
        if (i == 0) { Deco.Prop("rubber_duck_toy", n, new Vector3(-1.4f, .46f, 4.2f), 60, 1.2f); Deco.Prop("hanging_picture_frame_01", n, new Vector3(-1.4f, 1.6f, 5.44f), 180, .8f); }
        if (i == 3)
        { // Olavo, who drove the cane train: chalk on the wall, for eyes only
            var w = Kit.Node(n, new Vector3(.275f, 0, 4.6f), "giz", new Vector3(0, 90, 0)).transform; w.localEulerAngles = new Vector3(0, 270, 0); var c = Buildings.M("eeeae0", .05f); Action<float, float, float, float> L = (x, y, len, rot) => Kit.Box(w, new Vector3(x, y, 0), new Vector3(.014f, len, .004f), c, false, new Vector3(0, 0, rot));
            for (int k = 0; k < 4; k++) L(-.62f + k * .07f, 1.35f, .2f, 4 - k * 2); L(-.52f, 1.35f, .36f, 66); foreach (int k in new[] { 0, 1 }) L(.02f + k * .07f, 1.35f, .2f, k * 5 - 2); // five, a gap, two
            L(.42f, 1.36f, .3f, 90); L(.42f, 1.24f, .3f, 90); L(.27f, 1.3f, .12f, 0); L(.57f, 1.3f, .12f, 0); L(.33f, 1.42f, .1f, 0); L(.38f, 1.42f, .1f, 0); L(.355f, 1.47f, .06f, 90); for (int k = 0; k < 8; k++) foreach (float x in new[] { .34f, .5f }) { float a = k * 45 * Mathf.Deg2Rad; Kit.Box(w, new Vector3(x + Mathf.Cos(a) * .04f, 1.19f + Mathf.Sin(a) * .04f, 0), new Vector3(.012f, .034f, .004f), c, false, new Vector3(0, 0, k * 45)); } // and a little engine
            Deco.Prop("planter_pot_clay", n, new Vector3(-2.7f, 0, 5.1f));
        }
    }
    /// Cane railway: out of the mill's side door, past the trolley, and into the bushes.
    static void Rails(Transform st)
    {
        var pts = new List<Vector2>(); var c = new[] { new Vector2(5, 18.5f), new Vector2(-4, 18.5f), new Vector2(-9, 18.7f), new Vector2(-13, 20.6f), new Vector2(-15.4f, 24), new Vector2(-16, 28), new Vector2(-16, 32), new Vector2(-16, 38) }; for (int i = 0; i < c.Length - 1; i++) for (int k = 0; k < 4; k++) { Vector2 a = c[Mathf.Max(0, i - 1)], b = c[i], e = c[i + 1], f = c[Mathf.Min(c.Length - 1, i + 2)]; float t = k / 4f; pts.Add(.5f * (2 * b + (e - a) * t + (2 * a - 5 * b + 4 * e - f) * t * t + (3 * b - a - 3 * e + f) * t * t * t)); } pts.Add(c[c.Length - 1]);
        var rust = M("7a4e34", .3f, .5f); var wood = M("54432f"); float acc = 0; for (int i = 0; i < pts.Count - 1; i++) { var d = (pts[i + 1] - pts[i]); float len = d.magnitude; var n = d / len; var side = new Vector2(n.y, -n.x); float yaw = Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg; bool inside = pts[i].x > -3.2f || pts[i].y > 32.8f; float y = inside ? .155f : .06f; foreach (int s in new[] { -1, 1 }) { var q = (pts[i] + pts[i + 1]) / 2 + side * s * .5f; Kit.Box(st, P(q.x, q.y, y), new Vector3(.06f, .1f, len + .03f), rust, false, new Vector3(0, yaw, 0)); } acc += len; if (inside) continue; Kit.Box(st, P(pts[i].x, pts[i].y, .015f), new Vector3(1.6f, .07f, .2f), wood, false, new Vector3(0, yaw, 0)); if (len > .9f) { var h = (pts[i] + pts[i + 1]) / 2; Kit.Box(st, P(h.x, h.y, .015f), new Vector3(1.6f, .07f, .2f), wood, false, new Vector3(0, yaw, 0)); } }
        var tr = N(st, -14.35f, 22.2f, -36, "trole", .1f); Deco.Put("vale_trole", tr, Vector3.zero); Deco.Col(tr, new Vector3(0, .8f, 0), new Vector3(1.6f, 1.5f, 2.7f)); Green(st, P(-13, 23.4f), .9f, 1);
    }

    // ---------- bridge over the stream, there from the start (the road has a hole) ----------
    static void Deck()
    {
        var r = Roads.Get("ponte"); var b = r.bridges[0]; float s0 = b.x - 2.4f, s1 = b.y + 2.4f; var mb = new MB(); for (float s = s0; s < s1; s += 1) { float e = Mathf.Min(s1, s + 1); mb.Quad(r.Beside(s, -2.6f, .07f), r.Beside(s, 2.6f, .07f), r.Beside(e, 2.6f, .07f), r.Beside(e, -2.6f, .07f), Vector3.up); }
        var g = new GameObject("dirt_ponte_deck"); g.transform.SetParent(Region.I.transform, false); g.AddComponent<MeshCollider>().sharedMesh = mb.Mesh(); foreach (int k in new[] { -1, 1 }) for (float s = s0; s < s1; s += 4) { float e = Mathf.Min(s1, s + 4); Vector3 p = r.Beside(s, k * 2.55f), q = r.Beside(e, k * 2.55f); var c = Kit.Node(g.transform, (p + q) / 2 + Vector3.up * .6f, "col").AddComponent<BoxCollider>(); c.transform.rotation = Quaternion.LookRotation(q - p); c.size = new Vector3(.16f, 1.2f, (q - p).magnitude + .05f); }
        var a = Region.New("valeponte", r.At((s0 + s1) / 2, out _).x, r.At((s0 + s1) / 2, out _).z, 22, 260); var st = a.st;
        a.Do(() => { var w = new[] { M("7d6a50", .1f), M("8b765a", .1f), M("6f5d46", .1f) }; int i = 0; for (float s = s0; s < s1; s += .36f, i++) Kit.Box(st, r.Beside(s + .17f, 0, .02f), new Vector3(5.5f + (i * 7 % 5) * .06f, .1f, .335f), w[i * 5 % 3], false, new Vector3(0, r.Yaw(s), (i * 13 % 7 - 3) * .12f)); });
        a.Do(() => { var wood = Kit.Pbr("wooden_planks", 1.7f, Kit.Hex("9a8468")); var stone = Kit.Pbr("concrete_wall_006", 2.4f, Kit.Hex("b9ad98")); foreach (int k in new[] { -1, 1 }) { for (float s = s0; s < s1 - .1f; s += 2) { float e = Mathf.Min(s1, s + 2); Vector3 p = r.Beside(s, k * 2.55f), q = r.Beside(e, k * 2.55f); var rot = Quaternion.LookRotation(q - p).eulerAngles; float len = (q - p).magnitude; Kit.Box(st, p + Vector3.up * .55f, new Vector3(.14f, 1.15f, .14f), wood, false, rot); Kit.Box(st, (p + q) / 2 + Vector3.up * 1.05f, new Vector3(.1f, .16f, len), wood, false, rot); Kit.Box(st, (p + q) / 2 + Vector3.up * .55f, new Vector3(.06f, .12f, len), wood, false, rot); Kit.Box(st, (p + q) / 2 + r.At(s, out _) * 0 + Vector3.down * .22f, new Vector3(.24f, .34f, len + .02f), wood, false, rot); } }
            for (float s = s0 + 5; s < s1 - 3; s += 5.4f) { float yaw = r.Yaw(s); Vector3 c = r.Beside(s, 0, -.4f); Kit.Box(st, c, new Vector3(5.6f, .3f, .3f), wood, false, new Vector3(0, yaw, 0)); foreach (float x in new[] { -2.2f, 0, 2.2f }) { var top = r.Beside(s, x, -.4f); var bot = r.Beside(s, x * 1.25f); bot.y = Land.Y(bot.x, bot.z) - .3f; if (top.y - bot.y < .5f) continue; Kit.Pipe(st, new[] { top, bot }, .15f, wood, 7); } Vector3 l = r.Beside(s, -2.4f, -.6f), h = r.Beside(s, 2.6f); h.y = Mathf.Max(Land.Y(h.x, h.z), h.y - 5); Kit.Pipe(st, new[] { l, h }, .06f, wood, 5); }
            foreach (float s in new[] { s0 + .6f, s1 - .6f }) { var c = r.Beside(s, 0, -1.6f); Kit.Box(st, c, new Vector3(6.2f, 3, 1.4f), stone, true, new Vector3(0, r.Yaw(s), 0)); } });
        a.Do(() => { for (int i = 0; i < 16; i++) { var c = r.At((s0 + s1) / 2, out _); float x = c.x + Town.R(-16, 16), z = c.z + Town.R(-16, 16); if (Land.RoadDist(x, z) < 5) continue; if (Land.StreamDist(x, z) < 7) Bits.Rock(st, Land.P(x, z, -.1f), Town.R(.7f, 1.8f), false); else Green(st, Land.P(x, z), Town.R(1, 1.9f), i); } });
    }

    // ---------- signs at the junctions ----------
    /// Hand painted boards on two posts, readable by somebody looking in direction yaw.
    public static void Sign(Transform st, Vector3 at, float yaw, params string[] lines)
    {
        var n = Kit.Node(st, at, "placa", new Vector3(0, yaw, 0)).transform; var wood = Kit.Pbr("wooden_planks", 1.3f, Kit.Hex("b89a72")); foreach (int s in new[] { -1, 1 }) Kit.Box(n, new Vector3(s * 1.15f, 1.15f, .06f), new Vector3(.13f, 2.9f, .13f), wood, false, new Vector3(0, 0, s * 1.5f)); Deco.Col(n, new Vector3(0, 1.4f, .06f), new Vector3(2.5f, 2.6f, .2f)); float y = 2.42f; for (int i = 0; i < lines.Length; i++, y -= .47f) { Kit.Box(n, new Vector3(0, y, -.03f), new Vector3(2.8f, .43f, .05f), wood, false, new Vector3(0, 0, i % 2 == 0 ? .8f : -.7f)); Kit.Text(n, new Vector3(0, y, -.06f), lines[i], Mathf.Min(i == 0 ? .3f : .2f, 2.55f / (lines[i].Length * .56f)), Kit.Hex(i == 0 ? "3a2413" : "553a22")); }
    }
    static void Signs()
    {
        var a = Region.New("valeplacas", -300, -120, 1, 330); a.r = 260; var st = a.st; Func<string, float, float, float, Vector3> B = (id, s, off, up) => { var r = Roads.Get(id); if (s < 0) s = r.Length + s; var p = r.Beside(s, off); p.y = Mathf.Max(Land.Y(p.x, p.z), p.y - .3f) + up; return p; };
        a.Do(() =>
        { // from the praia road, both directions; from the avenue; from the serra; at the fork
            var pr = Roads.Get("praia"); Func<float, float, int, Vector3> Q = (x, z, _) => new Vector3(x, Mathf.Max(Land.Y(x, z), 0) + .02f, z); Sign(st, Q(-116.8f, -59.8f, 0), 0, "VILA DO APITO  ►", "Estrada da Usina"); Sign(st, Q(-116.8f, -59.5f, 0), 180, "◄  VILA DO APITO", "Pista do Barro"); Sign(st, Q(-126, -73.4f, 0), 270, "USINA BOA ESPERANÇA", "Não venha. Fechou.", "Pode vir. É bonito.");
            Sign(st, Q(-160.6f, -253.4f, 0), 90, "◄  PISTA DO BARRO", "Estrada do Canavial"); Sign(st, Q(-148.8f, -251.4f, 0), 262, "PISTA DO BARRO  ►", "Estrada do Canavial"); Sign(st, Q(-191.5f, -68.5f, 0), 300, "◄  PISTA  •  PRAIA", "VILA DO APITO  ►");
            var sr = Roads.Get("serra"); var po = Roads.Get("ponte"); var end = po.At(po.Length, out _); float s0 = sr.Nearest(end, out _); foreach (int d in new[] { -1, 1 }) { var p = sr.Beside(s0 + d * 9.5f, -6.4f); p.y = sr.At(s0 + d * 9.5f, out _).y - .2f; Sign(st, p, sr.Yaw(s0) + (d < 0 ? 0 : 180), d < 0 ? "◄  VILA DO APITO" : "VILA DO APITO  ►", "Estrada do Riacho", "uma ponte. aguenta."); }
            var e = po.Beside(po.Length - 46, -4.6f); e.y = Land.Y(e.x, e.z); Roads.Warn(st, e, po.Yaw(po.Length - 46) + 180, "▲", "PONTE ESTREITA");
        });
    }
}
