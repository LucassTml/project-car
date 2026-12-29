using System;
using System.Collections.Generic;
using UnityEngine;

/// The roads between the places: farms, cattle, stands, shelters, billboards, guard rails; and the horizon with woods, farm houses, coffee rows, a chapel and an aerial mast.
public static partial class Fill
{
    /// Meadows of the farm at the Estrada da Praia (Town.Nature keeps them free of trees).
    static readonly Rect[] Farms = { Rect.MinMaxRect(-178, -78, -121, -24), Rect.MinMaxRect(-100, -78, -72, -40) };
    /// Houses along the Serra, chosen before the woods grow: the trees keep out (Serra.Clear).
    static readonly List<Vector3> Homes = new List<Vector3>(); public static bool Home(float x, float z) { foreach (var h in Homes) if ((h.x - x) * (h.x - x) + (h.z - z) * (h.z - z) < 81) return true; return false; }
    static void RoadPlan() { Homes.Clear(); BeachRoad(); OldRoad(); Mountain(); }

    /// Point beside a road on the real ground; side +1 right, -1 left of the driving direction. yaw: the thing looks at the road.
    static Vector3 By(RoadPath r, float s, int side, float d, out float yaw, float up = 0) { var p = r.Beside(s, side * (r.half + d)); p.y = Land.Y(p.x, p.z) + up; yaw = r.Yaw(s) + (side > 0 ? 90 : -90); return p; }
    /// Billboards are turned towards the cars that drive on their side.
    static void Ad(Transform st, RoadPath r, float s, int side, float d, string t, string sub, string bg, string fg, float w = 6.4f) { float yaw; var p = By(r, s, side, d + w * .4f, out yaw); if (Bad(p)) return; Billboard(st, p, r.Yaw(s) + (side > 0 ? 16 : 164), t, sub, bg, fg, w); }
    static bool Bad(Vector3 p) { return BarnSites.Keep(p.x, p.z) || Land.RoadDist(p.x, p.z) < 5.2f || Land.StreamDist(p.x, p.z) < 5 && p.x < -330 && p.z < 130 || Vale(p); }
    /// The valley above the beach belongs to somebody else.
    static bool Vale(Vector3 p) { return p.x > -540 && p.x < -215 && p.z > -225 && p.z < 95; }
    static void Shelter(Transform st, RoadPath r, float s, int side) { float yaw; var p = By(r, s, side, 2.7f, out yaw, .02f); if (Bad(p) && Land.RoadDist(p.x, p.z) > 5.3f) return; var n = N(st, p, yaw + 180, "abrigo"); Bx(n, -2.3f, 2.3f, -.5f, .05f, -.9f, 1.1f, Buildings.Concrete, true); Deco.Put("ponto", n, new Vector3(0, .03f, 0)); Deco.Col(n, new Vector3(0, 1.3f, -.65f), new Vector3(4, 2.6f, .1f)); }

    static void BeachRoad()
    {
        var r = Roads.Get("praia"); var a = Extra("estrada_praia", -113, -150, 95, 300, 160); var st = a.st;
        a.Do(() => { Ad(st, r, 52, 1, 2, "PROTETOR DONA SOL", "fator 50, preço fator 10", "f2b81e", "7a2f1f"); Ad(st, r, 201, -1, 1.2f, "PNEU CARECA?", "Borracharia do Akemi, 200 m", "1d2a4a", "ffd84d"); Ad(st, r, 238, 1, 2, "PRAIA A 2 MINUTOS", "ou 6, se for de Kombi", "2f8fb0", "ffffff"); });
        a.Do(() => { float yaw; var p = By(r, 86, -1, 5.2f, out yaw); if (Bad(p)) p = By(r, 104, -1, 5.2f, out yaw); Bits.Bx(N(st, p, yaw, "recuo"), -5.5f, 5.5f, -.4f, .05f, -4, 2.2f, Kit.Pbr("park_dirt", 4.5f, Kit.Hex("e9c9a4") * 1.15f, .5f, 1.2f), true); var n = Stand(a, p, yaw, "FRUTAS DA BEIRA", "água de coco • manga • jaca", "3f7a3a", "f2a43a", "f6d23a", "d8342c", "8fae4a"); Buildings.Sell(Buildings.Plate(n, new Vector3(1.9f, 1.16f, -1.2f), "copo_suco"), "Água de coco gelada", 6, 12, 10, null, null, "Direto do pé. O pé é ali atrás.", "Leva a manga também! Está chorando de madura."); Npc.Place("ped03", a.dyn, n.TransformPoint(new Vector3(-.4f, .16f, .3f)), yaw, Pose.Idle); });
        a.Do(() => { Shelter(st, r, 142, 1); Shelter(st, r, 226, -1); float yaw; var p = By(r, 122, 1, 6, out yaw); if (!Bad(p)) Chapel(st, p, yaw); });
        // guard rail and reflector posts
        a.Do(() => Posts(st, r, 20, r.Length - 12)); a.Do(() => Rails(st, r, 10, r.Length - 80));
        // the farm on the flat land before the Vila
        var b = Extra("fazenda_praia", -130, -51, 55, 330, 170); var t = b.st; b.Do(() => { Wire(t, -116.5f, -78, -116.5f, -56, -116.5f, -24, -178, -24, -178, -78, -116.5f, -78); Wire(t, -103.5f, -78, -103.5f, -40, -72, -40, -72, -78, -103.5f, -78); });
        b.Do(() => Herd(t, -134, -62, 13, 7)); b.Do(() => Herd(t, -88, -58, 10, 5));
        b.Do(() => { var n = Buildings.House(t, -164, -42, -90, 12, 9, 1, "f4efe2", "2f6fb0", 0, false); Town.Tree(t, new Vector3(-158.5f, -.04f, -53), 0, 1.3f); Town.Bench(t, new Vector3(-162.2f, 0, -36.6f), 90); foreach (float z in new[] { -46f, -38 }) Buildings.Pot(t, new Vector3(-163, 0, z), 1.2f, "e8447c"); Deco.Put("clothesline", t, new Vector3(-170, 0, -53), 0); });
        b.Do(() => Barn_(t, new Vector3(-150, 0, -31.5f), 180)); b.Do(() => { Silo(t, new Vector3(-162.4f, 0, -29)); Windmill(b, new Vector3(-126, 0, -34)); for (int i = 0; i < 7; i++) Bale(t, -139 + i % 4 * 1.7f, -29.5f - i / 4 * 1.6f, 90 + R(-6, 6)); Bits.ParkedCar(t, "c20", "8c3b2a", new Vector3(-143, .02f, -36.5f), 250, .7f, .3f); });
        // corn
        b.Do(() => { var leaf = Buildings.Dbl("6f9a3a", .1f); var tas = M("d9b45a", .1f); for (int row = 0; row < 9; row++) { var m = new MB(); var q = new MB(); for (int i = 0; i < 26; i++) { float x = -176 + i * .95f + R(-.1f, .1f), z = -76 + row * 1.35f, h = R(1.6f, 2.1f); for (int k = 0; k < 4; k++) { float an = k * 1.57f + i * .7f + row, y = .25f + k * h * .2f; Vector3 d = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)), s = new Vector3(-d.z, 0, d.x) * .055f, o = new Vector3(x, y, z); m.Quad(o - s, o + s, o + d * .42f + Vector3.up * .5f + s, o + d * .42f + Vector3.up * .5f - s, Vector3.up); m.Tri(o + d * .42f + Vector3.up * .5f - s, o + d * .42f + Vector3.up * .5f + s, o + d * .75f + Vector3.up * .22f, Vector3.up); } m.Quad(new Vector3(x - .02f, 0, z), new Vector3(x + .02f, 0, z), new Vector3(x + .02f, h, z), new Vector3(x - .02f, h, z), Vector3.back); q.Tri(new Vector3(x - .07f, h, z), new Vector3(x + .07f, h, z), new Vector3(x, h + .3f, z), Vector3.back); q.Tri(new Vector3(x, h, z - .07f), new Vector3(x, h, z + .07f), new Vector3(x, h + .3f, z), Vector3.right); } Kit.MeshObj(t, m.Mesh(), leaf, Vector3.zero, null, null, "milho"); Kit.MeshObj(t, q.Mesh(), Buildings.Dbl("d9b45a", .1f), Vector3.zero, null, null, "milho"); } });
        b.Do(() => { var n = N(t, new Vector3(-117.4f, 0, -46), -90, "porteira"); var w = M("7a5b3c", .1f); foreach (int s in new[] { -1, 1 }) Bx(n, s * 2.2f - .14f, s * 2.2f + .14f, -.3f, 3.6f, -.14f, .14f, w, true); Bx(n, -2.9f, 2.9f, 3.3f, 3.6f, -.1f, .1f, w); Buildings.Sign(n, -1.7f, 1.7f, 2.6f, 3.25f, -.12f, "SÍTIO BOI MANSO", "5b3a22", "ffe9b8", "leite, queijo e paciência"); var troughs = M("9d978c", .1f); Bx(t, -131, -128, 0, .5f, -48.6f, -47.8f, troughs, true); Bx(t, -130.9f, -128.1f, .42f, .47f, -48.5f, -47.9f, M("5f8f9f", .85f)); });
    }
    static void Chapel(Transform st, Vector3 at, float yaw)
    {
        var n = N(st, at, yaw, "capela"); var w = Buildings.Paint("faf6ec"); var b = M("2f6fb0", .3f); Bx(n, -2.4f, 2.4f, -1.4f, .2f, -.8f, 5.6f, M("c9c2b4"), true); Bx(n, -2, 2, .2f, 3.4f, 0, 5, w, true); Buildings.Gable(n, -2, 2, 0, 5, 3.4f, 1.1f, .3f, Buildings.RoofTile, w); Bx(n, -.6f, .6f, .2f, 2.3f, -.05f, 0, b); foreach (float s in new[] { -1.35f, 1.35f }) Bx(n, s - .3f, s + .3f, 1.3f, 2.3f, -.04f, 0, b); Bx(n, -.65f, .65f, 3.4f, 5.6f, -.1f, .9f, w); Bx(n, -.3f, .3f, 4.3f, 5.1f, -.13f, -.1f, M("27343c", .5f)); Kit.Cone(n, new Vector3(0, 6, .4f), .85f, .03f, .9f, Buildings.RoofTile, new Vector3(0, 45, 0), 4); Kit.Box(n, new Vector3(0, 6.8f, .4f), new Vector3(.07f, .8f, .07f), M("e0b84a", .7f, .8f), false); Kit.Box(n, new Vector3(0, 6.95f, .4f), new Vector3(.4f, .07f, .07f), M("e0b84a", .7f, .8f), false); foreach (int s in new[] { -1, 1 }) Buildings.Pot(n, new Vector3(s * 1.4f, .2f, -.4f), 1, "e8447c"); Kit.Text(n, new Vector3(0, 2.75f, -.06f), "N. S. DA BOA VIAGEM", .2f, Kit.Hex("28527a"));
    }
    static void Barn_(Transform st, Vector3 at, float yaw) { var n = N(st, at, yaw, "galpao_sitio"); var w = Kit.Pbr("wooden_planks", 1.6f, Kit.Hex("a8503a"), .5f); Bx(n, -4.5f, 4.5f, -.2f, 3.4f, 0, 7, w, true); Buildings.Gable(n, -4.5f, 4.5f, 0, 7, 3.4f, 1.8f, .5f, Buildings.Zinc, w); Bx(n, -1.6f, 1.6f, 0, 2.8f, -.06f, 0, M("5b2f22", .1f)); foreach (float x in new[] { -1.6f, 0, 1.6f }) Bx(n, x - .06f, x + .06f, 0, 2.8f, -.09f, -.05f, M("f0e6d2")); Bx(n, -1.7f, 1.7f, 2.74f, 2.88f, -.09f, -.05f, M("f0e6d2")); Bx(n, 4.48f, 4.58f, 3.5f, 4.3f, 2.9f, 4.1f, M("3a2018")); }
    static void Silo(Transform st, Vector3 at) { var n = N(st, at, 0, "silo"); var m = M("c3cacf", .55f, .6f); Kit.Cyl(n, new Vector3(0, 4, 0), 1.9f, 8, m, null, true, 20); Kit.Cone(n, new Vector3(0, 8.7f, 0), 2, .25f, 1.4f, M("9aa3a8", .5f, .6f), null, 20); for (int i = 1; i < 8; i++) Kit.Torus(n, new Vector3(0, i, 0), 1.91f, .03f, M("8b949a", .5f, .6f)); }
    /// Farm wind pump; the wheel turns.
    static void Windmill(Region.Area a, Vector3 at)
    {
        var n = N(a.st, at, 0, "catavento"); var m = M("aeb6bc", .5f, .6f); for (int i = 0; i < 4; i++) { float an = i * 1.5708f + .785f; Vector3 f = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); Kit.Pipe(n, new[] { f * 1.5f, f * .2f + Vector3.up * 9 }, .05f, m, 5); var g = new Vector3(Mathf.Cos(an + 1.5708f), 0, Mathf.Sin(an + 1.5708f)); for (int k = 1; k < 5; k++) { float r = Mathf.Lerp(1.5f, .2f, k * 1.9f / 9), y = k * 1.9f; Kit.Pipe(n, new[] { f * r + Vector3.up * y, g * r + Vector3.up * y }, .025f, m, 4); } } Deco.Col(n, new Vector3(0, 2, 0), new Vector3(2, 4, 2));
        var h = N(a.dyn, at + Vector3.up * 9.2f, 60, "roda"); Kit.Box(h, new Vector3(0, .1f, 1), new Vector3(.03f, .8f, 1.2f), M("d8342c", .3f), false); Kit.Cyl(h, new Vector3(0, -.15f, 0), .05f, .6f, m, null, false, 6); Kit.Cyl(h, new Vector3(0, .1f, .2f), .05f, 1, m, new Vector3(90, 0, 0), false, 6); var w = Kit.Node(h, new Vector3(0, .1f, -.35f), "giro").transform; var b = new MB(); for (int i = 0; i < 14; i++) { float u = i * Mathf.PI / 7; Vector3 d = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0), s = new Vector3(-d.y, d.x, 0); b.Quad(-s * .02f, s * .02f, d * .45f + s * .02f, d * .45f - s * .02f, Vector3.back); b.Quad(d * .4f - s * .07f, d * .4f + s * .07f + Vector3.forward * .05f, d * 1.5f + s * .24f + Vector3.forward * .12f, d * 1.5f - s * .24f, Vector3.back); } Kit.MeshObj(w, b.Mesh(), Buildings.Dbl("d5dbde", .4f), Vector3.zero); w.gameObject.AddComponent<SlowTurn>();
    }
    /// White posts with a reflector every 24 m, both sides.
    static void Posts(Transform st, RoadPath r, float s0, float s1) { var w = M("f2f0e8", .3f); var k = M("1d1d20", .3f); for (float s = s0; s < s1; s += 24) foreach (int side in new[] { -1, 1 }) { var p = r.Beside(s + side * 6, side * (r.half + 1.5f)); p.y = Land.Y(p.x, p.z); if (r.At(s, out _).y - p.y > .9f || Roads.NearJoint(p, 14) || r.OnBridge(s) || Vale(p)) continue; var n = N(st, p, r.Yaw(s), "marco"); Bx(n, -.05f, .05f, -.4f, .95f, -.05f, .05f, w); Bx(n, -.055f, .055f, .68f, .84f, -.055f, .055f, k); foreach (int z in new[] { -1, 1 }) Bx(n, -.03f, .03f, .7f, .82f, z * .062f - .004f, z * .062f + .004f, M(z < 0 ? "f2a43a" : "e2463c", .8f)); } }
    /// Steel guard rail wherever the ground falls away beside the road.
    static void Rails(Transform st, RoadPath r, float s0, float s1)
    {
        var steel = M("b9c0c4", .5f, .6f); foreach (int side in new[] { -1, 1 })
        {
            var run = new List<Vector3>(); Action flush = () => { if (run.Count > 3) { var b = new MB(); float[] py = { .42f, .5f, .58f, .66f, .74f }, px = { 0, .05f, 0, .05f, 0 }; for (int i = 0; i + 1 < run.Count; i++) { var d = (run[i + 1] - run[i]); d.y = 0; d.Normalize(); var o = new Vector3(d.z, 0, -d.x) * -side; for (int k = 0; k < 4; k++) { b.Quad(run[i] + Vector3.up * py[k] + o * px[k], run[i + 1] + Vector3.up * py[k] + o * px[k], run[i + 1] + Vector3.up * py[k + 1] + o * px[k + 1], run[i] + Vector3.up * py[k + 1] + o * px[k + 1], o + Vector3.up * (k % 2 == 0 ? -.4f : .4f)); } b.Quad(run[i] + Vector3.up * .42f, run[i + 1] + Vector3.up * .42f, run[i + 1] + Vector3.up * .74f, run[i] + Vector3.up * .74f, -o); if (i % 2 == 0) { Kit.Box(st, run[i] + Vector3.up * .2f - o * .08f, new Vector3(.1f, 1.1f, .1f), steel, false, new Vector3(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0)); } var c = Kit.Node(st, (run[i] + run[i + 1]) / 2 + Vector3.up * .5f, "grade").AddComponent<BoxCollider>(); c.size = new Vector3(.12f, .7f, (run[i + 1] - run[i]).magnitude); c.transform.rotation = Quaternion.LookRotation(run[i + 1] - run[i]); } Kit.MeshObj(st, b.Mesh(), steel, Vector3.zero, null, null, "guardrail"); } run.Clear(); };
            for (float s = s0; s < s1; s += 3) { var e = r.Beside(s, side * (r.half + 1.7f)); var f = r.Beside(s, side * (r.half + 9)); float y = r.At(s, out _).y, drop = y - Land.Y(f.x, f.z); if (drop > 2.1f && !Roads.Railed(r, s, side) && y - Land.Y(e.x, e.z) < 1 && !r.OnBridge(s) && !Roads.NearJoint(e, 16) && !BarnSites.Keep(e.x, e.z) && !Vale(e)) { e.y = Land.Y(e.x, e.z); run.Add(e); } else flush(); } flush();
        }
    }

    // ---------- Estrada Velha and the pastures around the Sítio ----------
    static void OldRoad()
    {
        var r = Roads.Get("velha"); var a = Extra("estrada_velha", -228, 200, 80, 300, 150); var st = a.st;
        a.Do(() => { float yaw; for (int i = 0; i < 2; i++) { Vector3 last = Vector3.zero; for (float s = 60; s < r.Length - 24; s += 9) { var p = By(r, s, i == 0 ? -1 : 1, 2.6f, out yaw); var m = By(r, s - 4.5f, i == 0 ? -1 : 1, 2.6f, out yaw); bool ok = !Bad(p) && !Bad(m) && (p - Serra.Farm).magnitude > 38 && !BarnSites.Keep(p.x + 5, p.z) && !BarnSites.Keep(p.x - 5, p.z); if (ok && last != Vector3.zero) Wire(st, last.x, last.z, p.x, p.z); last = ok ? p : Vector3.zero; } } });
        a.Do(() => { Herd(st, -217, 158, 8, 5); Herd(st, -213, 130, 9, 4); for (int i = 0; i < 6; i++) Bale(st, -211 + i % 3 * 1.8f, 146 + i / 3 * 1.7f, R(80, 100)); Wire(st, -204, 118, -204, 170); });
        // milk stand, water trough, signs, wayside cross
        a.Do(() => { float yaw; var p = By(r, 78, -1, 2.4f, out yaw); if (!Bad(p) || Land.RoadDist(p.x, p.z) < 6) { var n = N(st, p, yaw, "leite"); var w = Buildings.Wood; Bx(n, -1.3f, 1.3f, .7f, .82f, -.7f, .7f, w, true); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -.55f, .55f }) Bx(n, s * 1.15f - .06f, s * 1.15f + .06f, -.4f, .7f, z - .06f, z + .06f, w); for (int i = 0; i < 3; i++) { float x = -.75f + i * .7f; Kit.Cyl(n, new Vector3(x, 1.06f, 0), .19f, .48f, M("c3cacf", .6f, .7f), null, false, 12); Kit.Cone(n, new Vector3(x, 1.38f, 0), .19f, .1f, .16f, M("c3cacf", .6f, .7f), null, 12); Kit.Cyl(n, new Vector3(x, 1.49f, 0), .13f, .06f, M("aab2b8", .6f, .7f), null, false, 12); } } });
        a.Do(() => { Ad(st, r, 40, 1, 1.4f, "OVOS, QUEIJO E PROSA", "Sítio da Lara, logo ali", "f4efe2", "8c3b2a", 4.6f); float yaw; var p = By(r, 128, -1, 1.7f, out yaw); if (Land.RoadDist(p.x, p.z) > 4) { var n = N(st, p, yaw, "cruzeiro"); var w = M("5b4632", .1f); Bx(n, -.6f, .6f, -.2f, .3f, -.6f, .6f, Bits.RockMat, true); Bx(n, -.08f, .08f, .3f, 2.7f, -.08f, .08f, w); Bx(n, -.65f, .65f, 1.85f, 2.02f, -.07f, .07f, w); Buildings.Pot(n, new Vector3(.4f, .3f, -.4f), .6f, "e8447c"); } });
        a.Do(() => { for (int i = 0; i < 26; i++) { float s = R(8, r.Length - 12), d = R(1.6f, 7); int side = R(0, 1) < .5f ? -1 : 1; var p = r.Beside(s, side * (r.half + d)); if (Bad(p) || Roads.NearJoint(p, 10)) continue; int q = i % 7; if (q == 0) Kit.Cone(st, S(p.x, p.z, .25f), .45f, .16f, 1.1f, M("a8683c", .05f), new Vector3(R(-6, 6), R(0, 360), R(-6, 6)), 7); else if (q == 1) Bits.Rock(st, S(p.x, p.z), R(.5f, 1.1f)); else Deco.Put(q < 4 ? "wild" : q < 6 ? "bush" : "bush_flor", st, S(p.x, p.z, -.05f), R(0, 360), R(.9f, 1.6f)); } });
    }

    // ---------- Estrada da Serra ----------
    static void Mountain()
    {
        var r = Roads.Get("serra"); int parts = 5; for (int part = 0; part < parts; part++)
        {
            float s0 = 70 + part * (r.Length - 140) / parts, s1 = s0 + (r.Length - 140) / parts; var m = r.At((s0 + s1) / 2, out _); var a = Extra("serra_beira" + part, m.x, m.z, 125, 210, 90); a.cell = 80; var st = a.st; int k = part; a.Do(() => Rails(st, r, s0, s1)); a.Do(() => Posts(st, r, s0, s1));
            a.Do(() => { if (k == 0) { Ad(st, r, 170, 1, 1.6f, "FREIO CHIANDO?", "a Oficina fica lá embaixo", "8c2a2a", "ffe9b8", 5.4f); Shelter(st, r, 205, -1); } if (k == 1) { Ad(st, r, s0 + 90, -1, 1.6f, "PAMONHA QUENTINHA", "300 m, siga o cheiro", "f2c53a", "3f6f2a", 5); Shelter(st, r, s0 + 200, 1); } if (k == 2) Ad(st, r, s0 + 60, 1, 1.6f, "MEL DA SERRA", "a abelha assina embaixo", "e09a1f", "3a2414", 5); });
            a.Do(() => { if (k == 1) Roadside(a, r, s0 + 130, "PAMONHA DA LURDES", "doce • salgada • com queijo", "f2b81e", "Pamonha com queijo", 9, 36, "Cuidado que está fervendo! A palha é o prato.", "e8d24a", "8fae4a", "f6d23a"); if (k == 2) Roadside(a, r, s0 + 120, "MEL E QUEIJO DA SERRA", "prova sem compromisso", "8a5a1f", "Queijo com mel", 11, 30, "O queijo é da cabra, o mel é da briga.", "e09a1f", "f4e2b0", "d88a2a"); });
            // a few houses where the slope allows it
            for (int h0 = 0; h0 < 3; h0++)
            {
                int h = h0; float best = .75f, bs = 0; int bk = 0; for (float s = s0 + h * (s1 - s0) / 3 + 8; s < s0 + (h + 1) * (s1 - s0) / 3 - 8; s += 6) foreach (int side in new[] { -1, 1 }) { var p = r.Beside(s, side * (r.half + 13)); var q = r.Beside(s, side * (r.half + 7)); if (Bad(p) || Bad(q) || Land.RoadDist(p.x, p.z) < 9 || Land.RoadDist(q.x, q.z) < 6 || r.OnBridge(s) || Roads.NearJoint(p, 34) || (p - Serra.Mirante).magnitude < 42 || (p - Serra.Farm).magnitude < 45 || (p - new Vector3(-586, 62.6f, 122)).magnitude < 42) continue; float v = Land.Slope(p.x, p.z) + Land.Slope(q.x, q.z) + Mathf.Abs(Land.Y(q.x, q.z) - r.At(s, out _).y) * .08f; if (v < best) { best = v; bs = s; bk = side; } } if (bk == 0) continue; Homes.Add(r.Beside(bs, bk * (r.half + 11.5f)));
                a.Do(() => { float yaw; var p = By(r, bs, bk, 7, out yaw); HillHouse(st, p.x, p.z, yaw, 9.5f, 7.5f, 1, k * 3 + h, 0); });
            }
        }
    }
    static void Roadside(Region.Area a, RoadPath r, float s, string name, string sub, string col, string what, float price, float food, string say, params string[] fruit)
    {
        for (int i = 0; i < 24; i++) { float q = s + (i / 4 % 2 == 0 ? 1 : -1) * (i / 4) * 9; foreach (int side in new[] { -1, 1 }) { float yaw; var p = By(r, q, side, 4.6f, out yaw); if (Bad(p) || r.OnBridge(q) || Land.Slope(p.x, p.z) > .22f || Mathf.Abs(p.y - r.At(q, out _).y) > .9f) continue; var n = Stand(a, p, yaw, name, sub, col, fruit); Buildings.Sell(Buildings.Plate(n, new Vector3(1.9f, 1.16f, -1.2f), "pastel"), what, price, food, 6, null, null, say); return; } }
    }

    // ---------- horizon ----------
    static void Horizon()
    {
        var a = Extra("horizonte", 0, 3000, 1, 9999, 0) /* centre far away: built last, always drawn */; a.cell = 230; var st = a.st;
        // woods on the bare hills: one small mesh of a whole clump, thousands of triangles instead of millions
        for (int k = 0; k < 36; k++) a.Do(() =>
        {
            for (int i = 0; i < 42; i++) { float x = R(-860, 720), z = R(-620, 780); if (!Hill(x, z) || Kit.Noise(x * .013f + 9, z * .013f + 4) < R(.36f, .62f)) continue; float y = Land.Y(x, z); if (y < 3 || Land.Slope(x, z) > .75f) continue; Clump(st, new Vector3(x, y, z), R(.8f, 1.5f), (int)R(0, 2.99f)); }
        });
        // coffee and orange rows drawn over the slopes
        foreach (var q0 in new[] { new Vector4(-150, 440, 20, 34), new Vector4(-30, 430, -15, 26), new Vector4(150, 250, 30, 38), new Vector4(330, 260, 5, 40), new Vector4(60, -128, 0, 26), new Vector4(260, -130, 12, 34), new Vector4(620, 60, 80, 40), new Vector4(-20, 250, 90, 0) }) { var q = q0; if (q.w > 0) a.Do(() => Rows(st, q.x, q.y, q.z, q.w)); }
        // farm houses, a chapel on a hill, an aerial with red lamps, sails far out
        for (int k = 0; k < 6; k++) { int i = k; a.Do(() => { for (int j = 0; j < 60; j++) { float x = R(-240, 700), z = i % 3 == 0 ? R(-260, -96) : R(206, 560); if (!Hill(x, z) || Land.Slope(x, z) > .3f || Land.Y(x, z) < 2.5f) continue; FarHouse(st, x, z, R(-40, 40) + (z > 0 ? 0 : 180), j); if (j % 5 != 0) FarHouse(st, x + R(9, 14), z + R(-6, 6), R(-40, 40) + (z > 0 ? 0 : 180), j + 3); if (j > 24) break; } }); }
        a.Do(() => { float x = 110, z = -190, y = Land.Y(x, z) - .4f; var n = N(st, new Vector3(x, y, z), 0, "igrejinha"); n.localScale = Vector3.one * 1.7f; Chapel(n, Vector3.zero, 0); });
        a.Do(() => { float x = 75, z = 330, y = Land.Y(x, z); var n = N(st, new Vector3(x, y, z), 0, "antena"); var r = M("c8322a", .3f); var w = M("f0ede6", .3f); for (int i = 0; i < 9; i++) { float y0 = i * 4 - 1, y1 = y0 + 4, r0 = 1.5f - i * .15f, r1 = 1.5f - (i + 1) * .15f; for (int c = 0; c < 4; c++) { float u = c * 1.5708f, v = u + 1.5708f; Vector3 A = new Vector3(Mathf.Cos(u) * r0, y0, Mathf.Sin(u) * r0), B = new Vector3(Mathf.Cos(u) * r1, y1, Mathf.Sin(u) * r1), C = new Vector3(Mathf.Cos(v) * r1, y1, Mathf.Sin(v) * r1); Kit.Pipe(n, new[] { A, B }, .09f, i % 2 == 0 ? r : w, 4); Kit.Pipe(n, new[] { A, C }, .05f, i % 2 == 0 ? r : w, 3); } } Kit.Cyl(n, new Vector3(0, 38, 0), .06f, 7, w, null, false, 5); foreach (float h in new[] { 22f, 35, 41.4f }) Kit.Ball(n, new Vector3(h < 30 ? .68f : 0, h, 0), Vector3.one * .7f, Kit.Glow(Kit.Hex("ff3a2a"), 1.6f)); foreach (float h in new[] { 27f, 31 }) Kit.Cyl(n, new Vector3(.62f, h, 0), .8f, .25f, w, new Vector3(0, 0, 90), false, 12); });
        a.Do(() => { foreach (var q in new[] { new Vector3(-420, -455, 30), new Vector3(-330, -510, -40), new Vector3(-210, -470, 65), new Vector3(-120, -545, 10), new Vector3(-520, -540, -15) }) { var n = N(st, new Vector3(q.x, Land.Sea, q.y), q.z, "veleiro"); Kit.Ball(n, new Vector3(0, .5f, 0), new Vector3(2.4f, 1.9f, 8.5f), M("f4f4f0", .4f)); var b = new MB(); b.Tri(new Vector3(0, 12, .4f), new Vector3(0, 1.9f, .4f), new Vector3(.5f, 2, -4), Vector3.right); b.Tri(new Vector3(0, 11, .57f), new Vector3(0, 1.9f, .57f), new Vector3(.1f, 1.3f, 4), Vector3.right); Kit.MeshObj(n, b.Mesh(), Buildings.Dbl(q.z > 20 ? "f4f4f0" : "ffd0a0", .1f), Vector3.zero, null, null, "vela"); Kit.Cyl(n, new Vector3(0, 6.5f, .5f), .08f, 12, M("8b9196", .4f, .4f), null, false, 5); } var s = N(st, new Vector3(-560, Land.Sea, -600), 80, "navio"); Bx(s, -5, 5, 0, 5, -45, 45, M("7a2f2a", .2f)); Bx(s, -5.2f, 5.2f, 4, 6, -45, 45, M("2f3a42", .2f)); Bx(s, -4, 4, 6, 17, -40, -29, M("ece8dc", .2f)); for (int i = 0; i < 12; i++) Bx(s, -4.4f, 4.4f, 6, 8.6f + i * 7 % 3 * 2.6f, -26 + i * 5.7f, -21 + i * 5.7f, M(new[] { "b5532f", "2f6fb0", "3f7a4a", "d9a03a" }[i % 4], .15f)); });
    }
    /// Hills nobody reaches: outside the woods of the Serra, the town, the Centro and the race track.
    static bool Hill(float x, float z)
    {
        var T = Layout.Track; if (x > -675 && x < -200 && z > -250 && z < 332) return false; if (x > -432 && x < -58 && z > -252 && z < 60) return false; if (x > -226 && x < 4 && z > 150 && z < 412) return false; if (x > -206 && x < 206 && z > -88 && z < 211) return false; if (x > 190 && x < T.xMax + 14 && z > T.yMin - 14 && z < T.yMax + 14) return false; if (new Vector2(x + 25, z + 165).magnitude < 72 || new Vector2(x - 75, z - 292).magnitude < 74 && z < 312) return false; return z > -430 || x < -455 || x > 60;
    }
    static Mesh[] clump; static Material[] leaf;
    static void Clump(Transform st, Vector3 at, float s, int k)
    {
        if (clump == null || !clump[0]) { clump = new Mesh[3]; leaf = new[] { M("4a7a34", .05f), M("5a8a3a", .05f), M("3b6a34", .05f) }; for (int q = 0; q < 3; q++) { var b = new MB(); var rn = new System.Random(q + 3); for (int i = 0; i < 5; i++) { float a = i * 1.3f + q, d = i == 0 ? 0 : 3 + (float)rn.NextDouble() * 4, w = 2.6f + (float)rn.NextDouble() * 1.4f, h = 4.2f + (float)rn.NextDouble() * 2.4f; var o = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); Vector3 P(int u, float r, float y) { float t = u * Mathf.PI / 3; return o + new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); } { int U = 8, s0 = b.v.Count; float[] ry = { -.45f, .05f, .38f, .68f, .9f, 1 }, rr = { .5f, .92f, 1, .8f, .46f, 0 }; for (int j = 0; j < 6; j++) for (int u = 0; u <= U; u++) { float t = u % U * Mathf.PI * 2 / U, no = .72f + .56f * Kit.Noise(Mathf.Cos(t) * 1.4f + i * 3 + q * 7, Mathf.Sin(t) * 1.4f + j * .9f); var d3 = new Vector3(Mathf.Cos(t) * rr[j], ry[j] * 1.3f - .55f, Mathf.Sin(t) * rr[j]); b.v.Add(o + new Vector3(d3.x * w * no, h * ry[j] * Mathf.Lerp(1, no, .5f), d3.z * w * no)); b.n.Add((d3 + Vector3.up * .35f).normalized); b.uv.Add(Vector2.zero); byte g = (byte)(new[] { 70, 120, 175, 225, 250, 255 }[j]); b.c.Add(new Color32(g, 255, 255, 255)); } for (int j = 0; j < 5; j++) for (int u = 0; u < U; u++) { int e = s0 + j * (U + 1) + u; b.t.AddRange(new[] { e, e + U + 1, e + U + 2, e, e + U + 2, e + 1 }); } } } clump[q] = b.Mesh(); clump[q].name = "capao" + q; } }
        Kit.MeshObj(st, clump[k], leaf[k], at, (Quaternion.FromToRotation(Vector3.up, new Vector3(Land.Y(at.x - 8, at.z) - Land.Y(at.x + 8, at.z), 16, Land.Y(at.x, at.z - 8) - Land.Y(at.x, at.z + 8)).normalized) * Quaternion.Euler(0, R(0, 360), 0)).eulerAngles, new Vector3(s, s * R(.8f, 1.2f), s), "capao");
    }
    static void Rows(Transform st, float x, float z, float yaw, float w)
    {
// rows of round bushes, not ribbons
        var b = new MB(); var q = Quaternion.Euler(0, yaw, 0); var side = q * Vector3.forward; const int S = 5; for (float v = -w * .55f; v < w * .55f; v += 4.2f)
        {
            float half = Mathf.Sqrt(Mathf.Max(0, 1 - v * v / (w * w * .4f))) * w; int run = 0; for (float u = -half; u < half; u += 2.1f)
            {
                var p = new Vector3(x, 0, z) + q * new Vector3(u, 0, v); if (!Hill(p.x, p.z)) { run = 0; continue; } p.y = Land.Y(p.x, p.z); float k = (int)(u / 2.1f + 500) % 2 == 0 ? 1.15f : .62f, r = k * (.8f + .4f * Kit.Noise(p.x * .7f, p.z * .7f)); int s0 = b.v.Count; for (int i = 0; i < S; i++) { float t = Mathf.PI * i / (S - 1); var d = side * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t); b.v.Add(p + side * Mathf.Cos(t) * r + Vector3.up * (Mathf.Sin(t) * r * 1.35f - (i == 0 || i == S - 1 ? .7f : 0))); b.n.Add((d + Vector3.up * .3f).normalized); b.uv.Add(Vector2.zero); byte g = (byte)Mathf.Lerp(105, 250, Mathf.Sin(t) * (k > 1 ? 1 : .6f)); b.c.Add(new Color32(g, 255, 255, 255)); }
                if (run++ > 0) for (int i = 0; i < S - 1; i++) { int o = s0 - S + i; b.t.AddRange(new[] { o, o + 1, o + S + 1, o, o + S + 1, o + S }); }
            }
        }
        if (b.v.Count == 0) return; { var A = b.v[b.t[0]]; var N = Vector3.Cross(b.v[b.t[1]] - A, b.v[b.t[2]] - A); if (Vector3.Dot(N, b.n[b.t[0]]) < 0) for (int i = 0; i < b.t.Count; i += 3) { int t = b.t[i + 1]; b.t[i + 1] = b.t[i + 2]; b.t[i + 2] = t; } } Kit.MeshObj(st, b.Mesh(), M("44702f", .05f), Vector3.zero, null, null, "cafezal");
    }
    static void FarHouse(Transform st, float x, float z, float yaw, int id)
    {
        if (!Hill(x, z)) return; float y = Land.Y(x, z), w = 5.5f + id % 3, d = 5; var n = N(st, new Vector3(x, y, z), yaw, "casinha"); Kit.Box(n, new Vector3(0, -.12f, 0), new Vector3(w * 2 * .8f, 6.96f, d * 1.5f), M(Wall[id % 8], .1f), false); var b = new MB(); float hw = w * .92f, hd = d * .95f, y0 = 2.9f, y1 = 5; Vector3 A = new Vector3(-hw, y0, -hd), B = new Vector3(hw, y0, -hd), C = new Vector3(hw, y0, hd), D = new Vector3(-hw, y0, hd), E = new Vector3(-hw, y1, 0), F = new Vector3(hw, y1, 0); b.Quad(A, B, F, E, new Vector3(0, 1, -1)); b.Quad(D, C, F, E, new Vector3(0, 1, 1)); b.Tri(A, D, E, Vector3.left); b.Tri(B, C, F, Vector3.right); Kit.MeshObj(n, b.Mesh(), M("a84f30", .05f), Vector3.zero, null, null, "telhado"); foreach (float e in new[] { -.5f, .1f, .55f }) Bx(n, e * w - .45f, e * w + .45f, e == .1f ? 0 : .9f, 2.2f, -d * .75f - .04f, -d * .75f + .02f, M("2a2f35", .4f));
    }
}
/// A wheel in the wind.
public class SlowTurn : MonoBehaviour { void Update() { transform.Rotate(0, 0, -38 * Time.deltaTime, Space.Self); } }
