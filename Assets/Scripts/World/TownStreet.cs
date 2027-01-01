using System;
using System.Collections.Generic;
using UnityEngine;

/// Street furniture, wires, bunting, trees and plants.
public static partial class Town
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }

    static void Furniture(Transform st)
    {
        var concrete = M("a8a49a", .1f); var steel = M("7d8387", .45f, .7f); var wood = M("5d4630"); var black = M("17171a", .2f); var can = M("6f777c", .35f, .4f);
        var S = new List<float>(); foreach (float x in new[] { -130f, -99, -74.5f, -45, -22, 3, 30, 66, 84.5f, 116.5f, 134 }) S.Add(x + 136); int mainCount = S.Count; for (float s = 288; s < PathLength - 12; s += 33.5f) { var q = Beside(s, 5.25f); S.Add(Roads.NearJoint(q, 9) ? s + 13 : s); }
        for (int i = 0; i < S.Count; i++)
        {
            float s = S[i]; var n = Kit.Node(st, Beside(s, 5.25f), "poste", new Vector3(0, Yaw(s), 0)).transform; // local +X = away from the road, +Z = along
            Kit.Cone(n, new Vector3(0, 4.6f, 0), .17f, .11f, 9.2f, concrete, null, 10); var pc = n.gameObject.AddComponent<BoxCollider>(); pc.center = new Vector3(0, 2, 0); pc.size = new Vector3(.3f, 4, .3f);
            Kit.Box(n, new Vector3(0, 8.65f, 0), new Vector3(2, .11f, .1f), wood, false); Kit.Box(n, new Vector3(0, 8.35f, .02f), new Vector3(1.0f, .04f, .04f), steel, false, new Vector3(0, 0, 32)); foreach (float x in new[] { -.85f, 0, .85f }) Kit.Cyl(n, new Vector3(x, 8.8f, 0), .05f, .2f, M("6b3f2c", .7f), null, false, 8);
            foreach (float y in new[] { 7.5f, 7.25f, 7f }) Kit.Cyl(n, new Vector3(-.17f, y, 0), .04f, .09f, M("d8d6cf", .6f), null, false, 8); Kit.Box(n, new Vector3(-.13f, 7.25f, 0), new Vector3(.05f, .7f, .05f), steel, false);
            if (i % 3 == 1) { Kit.Cyl(n, new Vector3(.45f, 6.5f, 0), .32f, .95f, can, null, false, 16); Kit.Cyl(n, new Vector3(.45f, 7f, 0), .34f, .06f, can, null, false, 16); for (int k = -1; k < 2; k++) Kit.Cyl(n, new Vector3(.45f + k * .15f, 7.12f, 0), .035f, .2f, M("6b3f2c", .7f), null, false, 6); for (int k = 0; k < 5; k++) Kit.Box(n, new Vector3(.45f, 6.5f, -.28f + k * .14f), new Vector3(.68f, .7f, .025f), can, false); }
            if (i % 2 == 0) { Kit.Box(n, new Vector3(-.2f, 5.2f, .15f), new Vector3(.2f, .35f, .25f), black, false); Kit.Torus(n, new Vector3(-.2f, 5.75f, 0), .26f, .035f, black, new Vector3(0, 0, 90)); Kit.Torus(n, new Vector3(-.22f, 5.7f, .05f), .2f, .03f, black, new Vector3(0, 20, 90)); }
            Kit.Pipe(n, new[] { new Vector3(0, 6.1f, 0), new Vector3(-.8f, 6.6f, 0), new Vector3(-1.9f, 6.8f, 0) }, .035f, steel, 6); Kit.Box(n, new Vector3(-2.15f, 6.82f, 0), new Vector3(.75f, .12f, .28f), M("6d7277", .4f, .4f), false); Kit.Box(n, new Vector3(-2.2f, 6.75f, 0), new Vector3(.52f, .05f, .2f), LampMat, false);
            if (i < mainCount && StreetLights.Count < 14) { var l = Kit.Lamp(n, new Vector3(-2.2f, 6.5f, 0), Kit.Hex("ffca86"), 17, 1.7f); l.enabled = false; StreetLights.Add(l); }
            if (i % 4 == 2) { Kit.Box(n, new Vector3(-.112f, 1.7f, 0), new Vector3(.012f, .42f, .3f), M(Pick("f6e34a", "e8c49a", "9fd0c4")), false); }
            // spans to the next pole: high voltage, low voltage, messy telecom bundle
            int j = (i + 1) % S.Count; float s2 = S[j]; Vector3 d, a = Beside(s, 5.25f), b = Beside(s2, 5.25f), r1, r2; At(s, out d); r1 = Vector3.Cross(Vector3.up, d); At(s2, out d); r2 = Vector3.Cross(Vector3.up, d); float len = Vector3.Distance(a, b) / 33;
            foreach (float x in new[] { -.85f, 0, .85f }) Wire(st, a + r1 * x + Vector3.up * 8.92f, b + r2 * x + Vector3.up * 8.92f, .45f * len, .014f, black);
            foreach (float y in new[] { 7.5f, 7.25f, 7f }) Wire(st, a - r1 * .2f + Vector3.up * y, b - r2 * .2f + Vector3.up * y, .5f * len, .014f, black);
            for (int k = 0; k < 7; k++) Wire(st, a - r1 * R(.12f, .25f) + Vector3.up * R(5.4f, 6.05f), b - r2 * R(.12f, .25f) + Vector3.up * R(5.4f, 6.05f), R(.45f, 1.3f) * len, R(.01f, .028f), black);
        }
        foreach (var q in new[] { new Vector4(-130, -122, 3.5f, 9), new Vector4(-74.5f, -74, 4.2f, 8), new Vector4(-45, -47, 3.2f, 11.4f), new Vector4(-22, -29, 3.1f, 9.2f), new Vector4(30, 34, 4.2f, 8), new Vector4(30, 43, 4.2f, 8), new Vector4(116.5f, 122, 6, 8.4f), new Vector4(116.5f, 109, 3.2f, 8.4f) })
            for (int k = 0; k < 2; k++) Wire(st, new Vector3(q.x, 5.8f + k * .2f, -5.1f), new Vector3(q.y + k * .15f, q.z, q.w), .5f + k * .2f, .012f, black);

        // litter bins
        foreach (float x in new[] { -118f, -83, -57, -8.9f, 30.5f, 46.4f, 63, 104 }) Bin(st, new Vector3(x, .12f, 5.1f), 0); foreach (float x in new[] { -96f, -60, -26, 20.5f, 68, 121 }) Bin(st, new Vector3(x, .12f, -5.1f), 180);
        // orelhão
        var o = Kit.Node(st, new Vector3(-22.9f, .12f, 6.7f), "orelhao", new Vector3(0, 90, 0)).transform; var egg = new MB(); var blue = Buildings.Dbl("1f5fae", .55f);
        Func<int, int, Vector3> E = (i, j) => { float a = Mathf.Lerp(-118, 118, i / 16f) * Mathf.Deg2Rad, l = Mathf.Lerp(-48, 90, j / 9f) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * Mathf.Cos(l) * .44f, Mathf.Sin(l) * .66f, Mathf.Cos(a) * Mathf.Cos(l) * .44f); };
        for (int i = 0; i < 16; i++) for (int j = 0; j < 9; j++) { var c = E(i, j) + E(i + 1, j + 1); egg.Quad(E(i, j), E(i + 1, j), E(i + 1, j + 1), E(i, j + 1), c); }
        Kit.MeshObj(o, egg.Mesh(), blue, new Vector3(0, 1.6f, 0)); Kit.Cyl(o, new Vector3(0, .6f, .3f), .05f, 1.2f, steel, null, true, 10); Kit.Box(o, new Vector3(0, 1.45f, .27f), new Vector3(.24f, .42f, .16f), M("3c4247", .4f), false); Kit.Box(o, new Vector3(-.17f, 1.47f, .25f), new Vector3(.06f, .24f, .08f), black, false); Kit.Box(o, new Vector3(.03f, 1.5f, .18f), new Vector3(.13f, .16f, .02f), M("c9ccce", .5f, .5f), false);
        Kit.Text(o, new Vector3(0, 1.98f, .47f), "telefone", .13f, Color.white, new Vector3(0, 180, 0)); var oc = o.gameObject.AddComponent<BoxCollider>(); oc.center = new Vector3(0, 1.45f, .1f); oc.size = new Vector3(.8f, 1.4f, .7f);
        string[] trote = { "Tu... tu... tu... Ninguém usa este orelhão desde 2011.", "Uma gravação: \"Chamada a cobrar. Para aceitá-la, continue na linha após a identificação.\"", "Alguém atende: \"Pizzaria?\" Você desliga em pânico.", "O fone tem cheiro de infância e de cartão telefônico." }; Simple.On(o.gameObject, () => "[E] Usar o orelhão", p => { Sfx.Play("coin"); Game.I.Say(trote[UnityEngine.Random.Range(0, trote.Length)]); });

        // bus stop
        var bs = Deco.Put("ponto", st, new Vector3(18, .12f, -6.75f), 0).transform; bs.name = "ponto"; foreach (float x in new[] { -1.95f, 1.95f }) Deco.Col(bs, new Vector3(x, 1.25f, -.62f), new Vector3(.12f, 2.5f, .12f)); { var seat = Deco.Col(bs, new Vector3(-.6f, .25f, -.24f), new Vector3(1.9f, .5f, .5f)); Toys.Bench(seat.gameObject); }
        Kit.Box(bs, new Vector3(-2.65f, 1.35f, .55f), new Vector3(.07f, 2.7f, .07f), steel); Kit.Box(bs, new Vector3(-2.65f, 2.55f, .60f), new Vector3(.52f, .62f, .03f), M("1f5fae", .4f), false); Kit.Box(bs, new Vector3(-2.65f, 2.55f, .585f), new Vector3(.57f, .67f, .02f), M("f4f0e4", .3f), false); Kit.Text(bs, new Vector3(-2.65f, 2.66f, .62f), "ÔNIBUS", .1f, Color.white, new Vector3(0, 180, 0)); Kit.Text(bs, new Vector3(-2.65f, 2.46f, .62f), "Linha 157\nVila Ipê", .06f, Color.white, new Vector3(0, 180, 0)); Kit.Text(bs, new Vector3(1.35f, 1.80f, -.50f), "HORÁRIOS", .075f, Color.white, new Vector3(0, 180, 0));

        // football bunting across the street
        var cols = new[] { Buildings.Dbl("119a4c"), Buildings.Dbl("f7d21e"), Buildings.Dbl("1c4fb0") }; var fl = new[] { new MB(), new MB(), new MB() }; float[] nx = { -69.3f, -55, -43.4f, -23.6f }, sx = { -71, -59, -41, -26.6f }; var white = M("e8e6dd");
        foreach (float x in nx) Kit.Cyl(st, new Vector3(x, 2.7f, 7.2f), .05f, 5.3f, wood, null, true, 8); foreach (float x in sx) Kit.Cyl(st, new Vector3(x, 2.7f, -7.2f), .05f, 5.3f, wood, null, true, 8);
        Action<Vector3, Vector3> Bunt = (a, b) =>
        {
            Wire(st, a, b, .5f, .008f, white); int n = (int)(Vector3.Distance(a, b) / .42f); Vector3 dir = (b - a).normalized;
            for (int i = 1; i < n; i++) { float t = i / (float)n; var p = Vector3.Lerp(a, b, t) - Vector3.up * (2f * t * (1 - t)); var side = Vector3.Cross(dir, Vector3.up) * R(-.1f, .1f); fl[i % 3].Tri(p - dir * .15f, p + dir * .15f, p - Vector3.up * .36f + side, Vector3.Cross(dir, Vector3.up)); }
        };
        for (int j = 0; j < 4; j++) { Bunt(new Vector3(nx[j], 5.2f, 7.2f), new Vector3(sx[j], 5.2f, -7.2f)); if (j < 3) { Bunt(new Vector3(sx[j], 5.2f, -7.2f), new Vector3(nx[j + 1], 5.2f, 7.2f)); Bunt(new Vector3(nx[j], 5.1f, 7.2f), new Vector3(nx[j + 1], 5.1f, 7.2f)); } }
        for (int k = 0; k < 3; k++) Kit.MeshObj(st, fl[k].Mesh(), cols[k], Vector3.zero);
        foreach (var q in new[] { new Vector3(-70.2f, 4.05f, 0), new Vector3(-41.2f, 4.05f, 0) }) Kit.Card(st, q, new Vector2(1.6f, 1.12f), Buildings.Flag, new Vector3(0, 90, 0));
        // street name plates
        foreach (var q in new[] { new Vector4(-134, 5.2f, 0, 0), new Vector4(134.5f, -5.6f, 180, 0), new Vector4(134, 134.6f, 180, 1), new Vector4(-134, 145, 0, 1) }) { var n = Kit.Node(st, new Vector3(q.x, .12f, q.y), "rua", new Vector3(0, q.z, 0)).transform; Kit.Cyl(n, new Vector3(0, 1.35f, 0), .03f, 2.7f, steel, null, true, 8); Kit.Box(n, new Vector3(0, 2.55f, -.04f), new Vector3(1.3f, .34f, .02f), M("1d3f8f", .4f), false); Kit.Text(n, new Vector3(0, 2.55f, -.065f), q.w < 1 ? "Rua das Sakuras" : "Av. Hexacampeão", .13f, Color.white); }
    }
    static void Wire(Transform p, Vector3 a, Vector3 b, float sag, float r, Material m) { var q = new Vector3[9]; for (int i = 0; i < 9; i++) { float t = i / 8f; q[i] = Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t); } Kit.Pipe(p, q, r, m, 3, "fio"); }
    static void Bin(Transform st, Vector3 pos, float yaw)
    {
        var n = Kit.Node(st, pos, "lixeira", new Vector3(0, yaw, 0)).transform; var c = Pick("f07c1c", "1f8f4d", "2467b5"); foreach (var r in Deco.Put("lixeira", n, Vector3.zero, 180).GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial.color.maxColorComponent > .8f) r.sharedMaterial = M(c, .4f); var b = n.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0, .5f, -.1f); b.size = new Vector3(.4f, 1, .5f); Toys.BinUse(n.gameObject);
    }
    public static void Bench(Transform p, Vector3 pos, float yaw)
    {
        var n = Kit.Node(p, pos, "banco", new Vector3(0, yaw, 0)).transform; var w = M("8a5a33", .25f); var c = M("aaa69c"); foreach (float x in new[] { -.7f, .7f }) { Kit.Box(n, new Vector3(x, .21f, 0), new Vector3(.1f, .42f, .4f), c, false); Kit.Box(n, new Vector3(x, .62f, .21f), new Vector3(.08f, .5f, .06f), c, false, new Vector3(10, 0, 0)); }
        for (int i = 0; i < 3; i++) Kit.Box(n, new Vector3(0, .44f, -.15f + i * .145f), new Vector3(1.8f, .04f, .12f), w, false); for (int i = 0; i < 2; i++) Kit.Box(n, new Vector3(0, .62f + i * .17f, .19f + i * .03f), new Vector3(1.8f, .12f, .03f), w, false, new Vector3(10, 0, 0)); var b = n.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0, .25f, 0); b.size = new Vector3(1.8f, .48f, .45f); Toys.Bench(n.gameObject);
    }

    // ---------- plants ----------
    static readonly Dictionary<string, Mesh> plantMeshes = new Dictionary<string, Mesh>();
    static Mesh Plant(string k, Func<Mesh> f) { Mesh m; if (plantMeshes.TryGetValue(k, out m) && m) return m; return plantMeshes[k] = f(); }
    static Mesh Canopy(int seed)
    {
        return Plant("canopy" + seed, () =>
        {
            var b = new MB(); const int U = 10, V = 7;
            for (int k = 0; k < 8; k++)
            {
                float a = k * 2.4f + seed; var c = k == 0 ? new Vector3(0, .25f, 0) : new Vector3(Mathf.Cos(a) * .62f, R(-.3f, .35f), Mathf.Sin(a) * .62f); float r = R(.42f, .6f); int s0 = b.v.Count;
                for (int j = 0; j <= V; j++) for (int i = 0; i <= U; i++) { float an = i * Mathf.PI * 2 / U, la = Mathf.PI * (j / (float)V - .5f); var d = new Vector3(Mathf.Cos(an) * Mathf.Cos(la), Mathf.Sin(la), Mathf.Sin(an) * Mathf.Cos(la)); var p = c + d * r * (.82f + .4f * Kit.Noise(d.x * 1.9f + k * 3 + d.y, d.z * 1.9f + seed * 5)); b.v.Add(p); b.n.Add((d * .7f + p.normalized * .6f).normalized); b.uv.Add(new Vector2(i, j) * .3f); }
                for (int j = 0; j < V; j++) for (int i = 0; i < U; i++) { int q = s0 + j * (U + 1) + i; b.t.AddRange(new[] { q, q + U + 1, q + U + 2, q, q + U + 2, q + 1 }); }
                for (int i = 0; i < 26; i++) { var d = new Vector3(R(-1, 1), R(-.8f, 1), R(-1, 1)).normalized; var p = c + d * r * R(.92f, 1.12f); Vector3 x = Vector3.Cross(d, new Vector3(R(-1, 1), R(-1, 1), R(-1, 1))).normalized * R(.05f, .1f), y = (Vector3.Cross(x, d).normalized + d * .6f) * R(.07f, .13f); b.Quad(p - x, p - y, p + x, p + y, d); }
            }
            return b.Mesh();
        });
    }
    static Mesh Frond() { return Plant("frond", () => { var b = new MB(); const int N = 14; Func<float, Vector3> P = t => new Vector3(0, 1.0f * t - 2.0f * t * t, 2.9f * t); for (int i = 0; i < N; i++) { float t = i / (float)N; Vector3 a = P(t), c = P(t + 1.1f / N); b.Tri(a + Vector3.left * .03f, a + Vector3.right * .03f, P(t + 1f / N), Vector3.up); foreach (int s in new[] { -1, 1 }) b.Tri(a, c, (a + c) / 2 + new Vector3(s * .78f * Mathf.Sin(Mathf.PI * (.18f + .78f * t)), -.22f, .38f), Vector3.up); } return b.Mesh(); }); }
    static Mesh Tuft(int k) { return Plant("tuft" + k, () => { var b = new MB(); for (int i = 0; i < 11; i++) { float a = R(0, 6.28f), h = R(.16f, .42f); var o = new Vector3(R(-.2f, .2f), 0, R(-.2f, .2f)); var w = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .025f; b.Tri(o - w, o + w, o + new Vector3(R(-.13f, .13f), h, R(-.13f, .13f)), Vector3.up); } for (int i = 0; i < b.n.Count; i++) b.n[i] = Vector3.up; return b.Mesh(); }); }

    /// type 0 mango, 1 yellow ipê, 2 pink ipê, 3 generic. Leaf cards from Blender, they move in the wind.
    static readonly string[] trees = { "tree_mango", "tree_ipe", "tree_ipep", "tree_gen" };
    public static void Tree(Transform p, Vector3 pos, int type, float s = 1)
    {
        var wp = p ? p.TransformPoint(pos) : pos; float ly = Land.Y(wp.x, wp.z); if (wp.y < ly - .5f) pos.y += ly - .05f - wp.y; /* never with the trunk in the hill */ var g = Deco.Put(trees[type], p, pos, R(0, 360), s); g.name = "arvore"; var col = g.AddComponent<BoxCollider>(); col.center = new Vector3(0, 1.2f, 0); col.size = new Vector3(.4f, 2.4f, .4f);
        if (type == 1 || type == 2) { var b = new MB(); var gw = g.transform.position; bool hang = Land.Slope(gw.x, gw.z) > .03f && Mathf.Abs(gw.y - Land.Y(gw.x, gw.z)) < .6f; for (int i = 0; i < 90; i++) { float a = R(0, 6.28f), r = Mathf.Sqrt(R(0, 1)) * 2.6f; var c = new Vector3(Mathf.Cos(a) * r, .02f + R(0, .015f), Mathf.Sin(a) * r); if (hang) { var gp = g.transform.TransformPoint(c); gp.y = Land.Y(gp.x, gp.z) + .01f; c.y = g.transform.InverseTransformPoint(gp).y + R(0, .015f); } /* petals lie on the slope */ float q = R(0, 3), w = R(.02f, .045f); Vector3 x = new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)) * w, z = new Vector3(-x.z, 0, x.x); b.Quad(c - x, c + z, c + x, c - z, Vector3.up); } Kit.MeshObj(g.transform, b.Mesh(), Buildings.Leaf[type], Vector3.zero); }
    }
    public static void Palm(Transform p, Vector3 pos, float h) { var g = Deco.Put("palm", p, pos, R(0, 360), h / 7); g.name = "coqueiro"; var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(.05f, 1.3f, 0); c.size = new Vector3(.36f, 2.6f, .36f); }
    public static void Hedge(Transform p, float x0, float x1, float h, float z0, float z1, bool flowers = false)
    {
        Buildings.Bx(p, x0, x1, 0, .12f, z0, z1, Buildings.M("4a3524", .05f)); Deco.Col(p, new Vector3((x0 + x1) / 2, h / 2, (z0 + z1) / 2), new Vector3(x1 - x0, h, z1 - z0)); for (float x = x0 + .35f; x < x1 - .1f; x += .62f) Deco.Put(!flowers ? "bush" : R(0, 1) < .5f ? "bush_flor" : "bougain", p, new Vector3(x, .02f, (z0 + z1) / 2), R(-15, 15), h * R(1.0f, 1.25f));
    }
    /// Plants that are only drawn close to the player: grass, flowers, small bushes. Layer 21 has its own view distance.
    static void Small(Transform root)
    {
        var sm = Kit.Node(root, Vector3.zero, "TownSmall").transform; Kit.ModelMat("T=w_grass;cut=.35;wind=1.6;s=.3");
        System.Action<string, float, float, float> P = (m, x, z, s) => Deco.Put(m, sm, new Vector3(x, -.04f, z), R(0, 360), s);
        // blades of grass come from GrassField; here only the bigger plants
        for (int i = 0; i < 1100; i++) { bool near = i < 750; float x = near ? R(-140, 140) : R(-190, 190), z = near ? (i % 5 == 0 ? R(120, 165) : R(-34, 48)) : R(-75, 195); if (Free(x, z, .25f)) P(i % 3 == 0 ? "wild" : "grass", x, z, R(.7f, 1.35f)); }
        for (int i = 0; i < 560; i++) { float x = i % 2 == 0 ? R(-150, 150) : R(-190, 190), z = i % 2 == 1 ? R(-70, 195) : i % 3 == 0 ? R(120, 165) : R(-34, 48); if (!Free(x, z, .8f)) continue; int n = i % 7 == 0 ? 3 : 1; for (int k = 0; k < n; k++) P((i + k) % 5 == 0 ? "fern" : (i + k) % 5 == 1 ? "bush_flor" : (i + k) % 5 == 2 ? "bougain" : "bush", x + R(-.9f, .9f) * (n - 1) / 2, z + R(-.9f, .9f) * (n - 1) / 2, R(.7f, 1.7f)); }
        for (int i = 0; i < 90; i++) { float x = R(-190, 190), z = R(-75, 195); if (!Free(x, z, 1)) continue; int n = 1 + i % 3; for (int k = 0; k < n; k++) Bits.Rock(root.Find("TownStatic"), new Vector3(x + R(-.8f, .8f), -.04f, z + R(-.8f, .8f)), R(.25f, k == 0 ? 1.1f : .5f), false); }
        Merge(sm, 28); Kit.SetLayer(sm.gameObject, 21); foreach (var r in sm.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static void Nature(Transform st)
    {
        // street trees with pits
        int k = 0; foreach (float x in new[] { -114f, -81, -52.4f, -46.8f, -12.6f, 28.2f, 39.4f, 48.6f, 63.4f, 102.6f, 116 }) { var c = new Vector3(x, .12f, 6.55f); Buildings.Bx(st, x - .5f, x + .5f, .1f, .135f, 6.05f, 7.05f, Buildings.M("4a3524", .05f)); Tree(st, c, k++ % 2 == 0 ? 1 : 2, R(.8f, .95f)); }
        for (float x = -126; x < 130; x += 21) { Palm(st, new Vector3(x + 3, .12f, 133.6f), R(6.5f, 9)); if (Mathf.Abs(x - 6) > 5 && Mathf.Abs(x - 6 + 53) > 8) Palm(st, new Vector3(x - 6, .12f, 146.6f), R(6.5f, 9)); }
        for (float z = 26; z < 125; z += 24) { Palm(st, new Vector3(-143.4f, .12f, z), R(6, 9)); Palm(st, new Vector3(143.4f, .12f, z + 6), R(6, 9)); }
        var grown = new List<Vector3>(); var lots = new List<Rect>(occupied); int made = 0; for (int i = 0; i < 900 && made < 120; i++) { float x = R(-192, 192), z = R(-76, 198); if (!Free(x, z, 3.2f)) continue; made++; var c = new Vector3(x, -.04f, z); grown.Add(c); int t = rng.Next(10); if (t < 3) Palm(st, c, R(6, 10)); else Tree(st, c, t < 6 ? 0 : t < 7 ? 1 : t < 8 ? 2 : 3, R(1f, 1.7f)); if (Fill.Taken(x, z)) UnityEngine.Object.DestroyImmediate(st.GetChild(st.childCount - 1).gameObject); /* fields of the farm, football ground */ Occupy(x - 1.5f, x + 1.5f, z - 1.5f, z + 1.5f); }
        lots.Add(Fest.Ground); lots.Add(Fill.Pitch); Occupy(Fest.Ground.xMin, Fest.Ground.xMax, Fest.Ground.yMin, Fest.Ground.yMax); // bare fairground beside the church: grass and bushes stay away
        // short cuts people walk
        GroundMask.Trail(-1, 23, 1, 6, 45, 1.1f, -4, 74, .9f, 5, 104, 1, 24, 132, 1.1f); GroundMask.Trail(-39, 48, 1.4f, -30, 78, .9f, -34, 104, .9f, -58, 132, 1); GroundMask.Trail(83, 34, 1.4f, 74, 66, 1, 60, 96, .9f, 62, 132, 1); GroundMask.Trail(-97, 45, 1.2f, -108, 82, 1, -96, 108, .9f, -82, 132, 1); GroundMask.Trail(-30, 78, .8f, 5, 84, .7f, 74, 66, .8f); GroundMask.Trail(20, 21, .8f, 6, 45, .9f); GroundMask.Trail(-85, -25, .8f, -40, -40, .9f, 20, -36, .8f, 72, -30, .8f);
        Land.terra.SetTexture("_Mask", GroundMask.Paint(lots, grown)); GrassField.Make(st.parent); foreach (var q in Fill.Bare) Occupy(q.xMin, q.xMax, q.yMin, q.yMax); Small(st.parent);
    }
}
