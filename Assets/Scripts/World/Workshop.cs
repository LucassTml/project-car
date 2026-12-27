using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Vovô's oficina: two bays with lifts, engine stand, hoist, bench, shelves, and Hana's office corner. x -9..9, z 8..22, street side at z = 8.
public static class Workshop
{
    public static Transform Stand; public static Motor OnStand; public static readonly Vector3 HeroBay = new Vector3(-5.2f, 0, 14.2f);
    static readonly List<Vector4> shelf = new List<Vector4>(); // places for parts: x, y, z, free width (negative: along +Z)
    static readonly Bounds Room = Box(-9, 9, .01f, 4.58f, 8.1f, 21.9f);
    static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b; }
    static Material floorM, Wall, Low, Trim, Brick, Steel, Wood; static Transform st, dyn;
    static Material M(string h, float s = .3f, float m = 0) { return Kit.Mat(Kit.Hex(h), s, m); }

    public static void Build(Transform root)
    {
        st = Kit.Node(root, Vector3.zero, "workshop_static").transform; dyn = Kit.Node(root, Vector3.zero, "workshop").transform; shelf.Clear(); used.Clear(); si = 0;
        Wall = Kit.Pbr("painted_plaster_wall", 3, Kit.Hex("fff3df") * 1.6f, .7f, 1.2f, .1f); Low = Kit.Pbr("painted_plaster_wall", 2.4f, Kit.Hex("4fb0bc") * 1.15f, 1.5f, 1, 0); Trim = M("ffd84d", .35f); Brick = Kit.Pbr("painted_brick", 2.2f, Kit.Hex("fff0da") * 1.5f, .8f, 1.2f, .12f); Steel = M("59626b", .45f, .45f); Wood = Kit.Pbr("wood_table_001", 1.6f, null, .8f);
        Shell(); Roof(); Front(); Lights();
        foreach (var bay in new[] { HeroBay, Jobs.BayPos }) Lift(bay);
        Bench(); Shelving(); LeftSide(); Reception(); Office(); StandAndHoist(); SwapWorld.Build(dyn);
        Town.Merge(st, 0); Restyle.Learn("ofloor", st, floorM); Restyle.Learn("olow", st, Low); Cosmetica.Register(dyn); dyn.gameObject.AddComponent<WorkshopFx>().Init(panels, dyn);
        Gfx.AddRoom(new Vector3(-9.1f, 0, 8), new Vector3(9.1f, 6.4f, 22), .72f, 5, .12f, .12f); Gfx.Probe(new Vector3(-1, 2, 14.8f), new Vector3(18.2f, 6.2f, 14.2f), 128, true, 2);
        SelfTest.Do["novsync"] = () => { Gfx.VSync = false; Gfx.Apply(); };
    }

    // ---------- building ----------
    static void W(bool alongX, float a0, float a1, float c, Material up, params float[] op)
    {
        Deco.Wall(st, alongX, a0, a1, c, .2f, 1.15f, 4.6f, up, true, Room, op); Deco.Wall(st, alongX, a0 - .01f, a1 + .01f, c, .24f, 0, 1.15f, Low, true, Room, op); Deco.Wall(st, alongX, a0 - .015f, a1 + .015f, c, .26f, 1.13f, 1.19f, Trim, false, Room, op); Deco.Wall(st, alongX, a0 - .015f, a1 + .015f, c, .27f, 0, .1f, M("1f4c55", .3f), false, Room, op);
    }
    static void Shell()
    {
        Kit.Box(st, new Vector3(0, -.045f, 15), new Vector3(18, .1f, 14), M("77736c")); Deco.Floor(st, -9, 9, 8, 22, .01f, floorM = Deco.FloorMat("concrete_floor_worn_001", "w_shop", 2.6f, Kit.Hex("e2dcd2") * 1.4f, 1.3f, .8f, .4f), Room);
        W(true, -9.2f, 9.2f, 22, Brick); W(false, 8.1f, 21.9f, -9.1f, Wall); W(false, 8.1f, 21.9f, 9.1f, Wall);
        W(true, -9.1f, 9.1f, 8, Wall, -7.9f, 3.8f, 0, 3.6f, 4.8f, 7.6f, 0, 2.6f);
        foreach (var z in new[] { 8f, 22f }) Kit.MeshObj(st, Kit.Extrude("gable", new[] { new Vector2(-9.2f, 0), new Vector2(9.2f, 0), new Vector2(0, 1.62f) }, .2f), z < 10 ? Wall : Brick, new Vector3(0, 4.58f, z));
        // drain across the entrance, floor plates of the lifts
        Kit.Box(st, new Vector3(-2.05f, .012f, 8.55f), new Vector3(11.4f, .012f, .2f), M("2a2c30", .4f, .5f), false); for (float x = -7.7f; x < 3.7f; x += .06f) Kit.Box(st, new Vector3(x, .019f, 8.55f), new Vector3(.03f, .008f, .19f), M("787f86", .5f, .7f), false);
        // pipes and cables on the walls
        var cond = M("aab0b5", .5f, .6f); foreach (float y in new[] { 2.95f, 3.03f }) { Kit.Pipe(st, new[] { new Vector3(-8.95f, y, 8.4f), new Vector3(-8.95f, y, 21.86f), new Vector3(8.95f, y, 21.86f), new Vector3(8.95f, y, 9) }, .016f, cond, 6); } foreach (float x in new[] { -.2f, 4.15f, 6.6f }) Kit.Pipe(st, new[] { new Vector3(x, 2.95f, 21.86f), new Vector3(x, 1.4f, 21.86f) }, .014f, cond, 6);
        var air = M("d0452f", .5f); Kit.Pipe(st, new[] { new Vector3(-8.94f, 1.0f, 18), new Vector3(-8.94f, 2.75f, 18), new Vector3(-8.94f, 2.75f, 10), new Vector3(-8.94f, 1.6f, 10) }, .02f, air, 8); Kit.Pipe(st, new[] { new Vector3(-8.94f, 2.75f, 15.5f), new Vector3(-8.94f, 2.2f, 15.5f) }, .02f, air, 8);
        foreach (var q in new[] { new Vector2(-.2f, 1.35f), new Vector2(4.15f, 1.35f), new Vector2(6.6f, 1.35f) }) { Kit.Box(st, new Vector3(q.x, q.y, 21.87f), new Vector3(.09f, .13f, .05f), M("f4f0e6", .5f), false); Kit.Box(st, new Vector3(q.x, q.y, 21.84f), new Vector3(.03f, .06f, .01f), M("33363a"), false); }
    }
    static readonly List<Vector3[]> panels = new List<Vector3[]>();
    static Vector3 RoofAt(float s, float u, float z, float lift = 0) { return new Vector3(s * u * .985f, 6.29f - u * .1736f + .018f * Mathf.Sin(z * 34.9f) + lift, z); }
    static void Roof()
    {
        panels.Clear(); var zinc = Kit.Pbr("corrugated_iron", 2.6f, Kit.Hex("dfe6ea"), 1.2f, .4f, .6f); var plastic = Kit.NewMat(Kit.Hex("d9ead8"), .4f, 0, Color.black, .2f); plastic.name = "skylight"; var met = new MB(); var pla = new MB(); float[] us = { 0, 2.6f, 6.2f, 9.9f }; float[,] holes = { { 9.6f, 10.7f }, { 13.0f, 14.1f }, { 16.4f, 17.5f }, { 19.6f, 20.7f } };
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 338; i++) { float z0 = 7.2f + i * .045f, z1 = z0 + .045f; bool hole = false; for (int h = 0; h < 4; h++) if (z0 > holes[h, 0] && z0 < holes[h, 1]) hole = true; for (int k = 0; k < 3; k++) { var b = hole && k == 1 ? pla : met; Vector3 a = RoofAt(s, us[k], z0), c = RoofAt(s, us[k + 1], z0), d = RoofAt(s, us[k + 1], z1), e = RoofAt(s, us[k], z1), up = Vector3.up * .012f; b.Quad(a, c, d, e, Vector3.down); b.Quad(a + up, c + up, d + up, e + up, Vector3.up); } }
            for (int h = 0; h < 4; h++) panels.Add(new[] { RoofAt(s, us[1], holes[h, 0]), RoofAt(s, us[2], holes[h, 0]), RoofAt(s, us[2], holes[h, 1]), RoofAt(s, us[1], holes[h, 1]) });
            var col = Deco.Col(st, new Vector3(s * 4.75f, 5.42f, 14.8f), new Vector3(9.9f, .08f, 15.2f)); col.transform.localEulerAngles = new Vector3(0, 0, -s * 10);
            foreach (float u in new[] { .5f, 2.5f, 4.4f, 6.3f, 8.2f }) { var a = RoofAt(s, u, 15, -.06f); a.z = 14.8f; Kit.Box(st, a, new Vector3(.05f, .09f, 15), M("4c545c", .4f, .4f), false, new Vector3(0, 0, -s * 10)); }
        }
        Kit.MeshObj(st, met.Mesh(), zinc, Vector3.zero, null, null, "roof"); var pg = Kit.MeshObj(dyn, pla.Mesh(), plastic, Vector3.zero, null, null, "skylight"); pg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Kit.Cyl(st, new Vector3(0, 6.32f, 14.8f), .09f, 15.2f, zinc, new Vector3(90, 0, 0), false, 10);
        // lattice trusses
        System.Action<Vector3, Vector3, float> Bar = (a, b, w) => { var d = b - a; Kit.Box(st, (a + b) / 2, new Vector3(w, w, d.magnitude), Steel, false, Quaternion.LookRotation(d).eulerAngles); };
        for (int i = 0; i < 5; i++)
        {
            float z = 9.1f + i * 3; Bar(new Vector3(-8.95f, 4.55f, z), new Vector3(8.95f, 4.55f, z), .08f); foreach (float s in new[] { -1f, 1f }) { System.Func<float, float> T = x => 6.29f - x * .1763f - .14f; Bar(new Vector3(s * 8.95f, T(8.95f), z), new Vector3(0, T(0), z), .08f); float[] xs = { 0, 1.5f, 3, 4.5f, 6, 7.5f }; for (int k = 0; k < 6; k++) { Bar(new Vector3(s * xs[k], 4.55f, z), new Vector3(s * xs[k], T(xs[k]), z), .045f); if (k < 5) Bar(new Vector3(s * xs[k], T(xs[k]), z), new Vector3(s * xs[k + 1], 4.55f, z), .035f); } }
        }
        Kit.Cyl(st, new Vector3(-2.05f, 3.42f, 8.32f), .2f, 11.6f, Kit.Pbr("corrugated_iron", 1.2f, Kit.Hex("9aa7b0"), 1), new Vector3(0, 0, 90)); // rolled-up shutter
        foreach (float x in new[] { -7.86f, 3.76f }) Kit.Box(st, new Vector3(x, 1.8f, 8.16f), new Vector3(.07f, 3.5f, .1f), Steel, false);
        // bunting for the World Cup and hanging ferns
        string[] br = { "119a4c", "f7d21e", "1c4fb0", "f4f4ee" }; Deco.Bunting(st, new Vector3(-8.9f, 4.4f, 9.2f), new Vector3(0, 4.45f, 12), .35f, .3f, br); Deco.Bunting(st, new Vector3(0, 4.45f, 12), new Vector3(8.9f, 4.4f, 9.2f), .35f, .3f, br); Deco.Bunting(st, new Vector3(-8.9f, 4.4f, 18), new Vector3(8.9f, 4.4f, 15), .5f, .3f, br);
        foreach (var q in new[] { new Vector3(8.2f, 4.4f, 16.9f), new Vector3(4.35f, 4.4f, 21.2f), new Vector3(8.3f, 4.4f, 8.9f) }) Deco.Put("samambaia", st, q, q.x * 60);
    }
    static void Front()
    {
        // brick pillars, neon on a dark board, painted sign, lamps, plants
        var brick = Kit.Pbr("red_brick_03", 1.6f); foreach (float x in new[] { -8.55f, 4.3f, 8.45f }) { Deco.Slab(st, new Vector3(x - .42f, 0, 7.8f), new Vector3(x + .42f, 3.55f, 7.92f), brick, false); Kit.Box(st, new Vector3(x, 3.6f, 7.84f), new Vector3(.95f, .1f, .16f), M("f4ead6"), false); }
        Deco.Slab(st, new Vector3(-7.1f, 3.66f, 7.8f), new Vector3(3.0f, 4.86f, 7.92f), Kit.Pbr("wooden_planks", 1.8f, Kit.Hex("4a3a52"), .9f, 1, .3f), false); foreach (float y in new[] { 3.64f, 4.88f }) Kit.Box(st, new Vector3(-2.05f, y, 7.84f), new Vector3(10.2f, .06f, .14f), M("ff86b8", .5f), false);
        Deco.Put("neon", st, new Vector3(-2.35f, 3.98f, 7.8f));
        Kit.Text(st, new Vector3(6.2f, 3.72f, 7.87f), "MECÂNICA EM GERAL", .2f, Kit.Hex("d8347c")); Kit.Text(st, new Vector3(6.2f, 3.36f, 7.87f), "Fusca • Gol • Opala • Kombi\ndesde 1978  ♥  fiado só amanhã", .13f, Kit.Hex("20505c"));
        foreach (float x in new[] { -8.55f, 4.3f, 8.45f }) { Kit.Box(st, new Vector3(x, 2.75f, 7.72f), new Vector3(.1f, .12f, .16f), M("2a2c30", .4f), false); Kit.Ball(st, new Vector3(x, 2.62f, 7.66f), new Vector3(.18f, .2f, .18f), Town.LampMat); }
        Deco.Pic("w_signs/aberto", st, new Vector3(4.32f, 1.75f, 7.79f), .5f, .25f); Deco.Pic("w_signs/troca", st, new Vector3(-8.55f, 2.0f, 7.79f), .74f, .37f); Deco.Pic("w_signs/fiado", st, new Vector3(8.45f, 1.8f, 7.79f), .6f, .4f);
        Deco.Prop("planter_box_01", st, 8.35f, .035f, 7.45f); Deco.Prop("potted_plant_02", st, 8.35f, .3f, 7.45f, 0, .7f); Deco.Prop("potted_plant_01", st, -8.6f, .035f, 7.4f, 40, .8f); Deco.Prop("plastic_monobloc_chair_01", st, 4.35f, .035f, 7.3f, -20);
    }
    static void Lights()
    {
        foreach (var p in new[] { new Vector3(-5.2f, 3.75f, 12), new Vector3(1.2f, 3.75f, 12), new Vector3(-5.2f, 3.75f, 17.6f), new Vector3(1.2f, 3.75f, 17.6f), new Vector3(6.4f, 3.75f, 13), new Vector3(6.9f, 3.75f, 19.3f) }) Deco.Put("tubelight", st, p, p.x > 5 ? 90 : 0);
        foreach (var p in new[] { new Vector3(-5.2f, 3.6f, 14.4f), new Vector3(1.2f, 3.6f, 14.4f) }) { var l = Kit.Lamp(dyn, p, Kit.Hex("fff0d6"), 9.5f, 2.6f, true); l.type = LightType.Spot; l.spotAngle = 138; l.transform.localEulerAngles = new Vector3(90, 0, 0); l.shadowStrength = .75f; l.shadowBias = .04f; l.name = "bay"; }
        foreach (var p in new[] { new Vector3(-5.6f, 3.3f, 19.2f), new Vector3(6.6f, 3.3f, 12.6f), new Vector3(-1.6f, 3.2f, 11), new Vector3(1.6f, 3.3f, 19.2f) }) Kit.Lamp(dyn, p, Kit.Hex("ffeccf"), 9.5f, 1.25f).name = "fill";
        Kit.Lamp(dyn, new Vector3(6.9f, 2.7f, 19.4f), Kit.Hex("ffd9c8"), 6.5f, 1.5f).name = "office"; Kit.Lamp(dyn, new Vector3(6.8f, 1.5f, 21.0f), Kit.Hex("c58aff"), 2.6f, .9f).name = "pcglow"; Kit.Lamp(dyn, new Vector3(-2, 3.9f, 6.4f), Kit.Hex("ff6fb8"), 8, 1.5f).name = "neon"; Kit.Lamp(dyn, new Vector3(5.2f, 2.8f, 6.6f), Kit.Hex("ffca86"), 6, 1.2f).name = "front";
        foreach (var x in new[] { -6.6f, -4.3f, -2f }) { Deco.Prop("hanging_industrial_lamp", st, x, 2.6f, 21.2f); Kit.Lamp(dyn, new Vector3(x, 2.5f, 21.1f), Kit.Hex("ffc98a"), 3.2f, 1.5f).name = "bench"; }
    }
    static void Lift(Vector3 bay)
    {
        var arm = new Transform[2]; int i = 0; foreach (var s in new[] { -1f, 1f }) { Deco.Put("lift_post", st, new Vector3(bay.x + s * 1.5f, .01f, bay.z), s < 0 ? 0 : 180); Deco.Col(st, new Vector3(bay.x + s * 1.53f, 1.5f, bay.z), new Vector3(.24f, 3, .32f)); var a = Kit.Node(dyn, new Vector3(bay.x + s * 1.38f, .1f, bay.z), "arm").transform; Deco.Put("lift_arms", a, Vector3.zero, s < 0 ? 0 : 180); arm[i++] = a; }
        var lf = dyn.gameObject.AddComponent<LiftCtl>(); lf.bay = bay; lf.arms = arm; Deco.Pic("w_signs/atencao", st, new Vector3(bay.x + 1.51f, 1.62f, bay.z - .167f), .19f, .07f);
        var b = Kit.Node(dyn, new Vector3(bay.x + 1.5f, 1.3f, bay.z - .19f), "liftbtn"); Kit.Box(b.transform, Vector3.zero, new Vector3(.19f, .36f, .07f), M("e6d23a", .4f), false); Kit.Pipe(b.transform, new[] { new Vector3(0, .18f, 0), new Vector3(.0f, .9f, .05f), new Vector3(0, 1.7f, .1f) }, .012f, M("222222"), 6);
        foreach (int k in new[] { 1, -1 }) { int q = k; var z = Kit.Node(b.transform, new Vector3(0, k * .085f, -.045f), k > 0 ? "sobe" : "desce"); Kit.Cyl(z.transform, Vector3.zero, .055f, .03f, M(k > 0 ? "30b050" : "d8322c", .5f), new Vector3(90, 0, 0)); Kit.Text(z.transform, new Vector3(0, 0, -.018f), k > 0 ? "SOBE" : "DESCE", .028f, Color.white); var bc = z.AddComponent<BoxCollider>(); bc.size = new Vector3(.19f, .165f, .06f); Simple.On(z, () => q > 0 ? lf.level == 0 ? "[E] Subir o elevador" : lf.level == 1 ? "[E] Subir mais, para ficar em pé embaixo" : "Elevador no alto" : lf.level > 0 ? "[E] Baixar o elevador" : "Elevador no chão", p => { if (q > 0) lf.Go(lf.level + 1); else lf.Go(0); }); }
    }

    // ---------- the bench wall ----------
    static void Bench()
    {
        Deco.Put("workbench", st, new Vector3(-4.3f, 0, 21.45f)); Deco.Col(st, new Vector3(-4.3f, .88f, 21.45f), new Vector3(7.6f, .08f, .8f)); Deco.Col(st, new Vector3(-4.3f, .3f, 21.5f), new Vector3(7.4f, .03f, .6f)); Deco.Col(st, new Vector3(-2.5f, .6f, 21.5f), new Vector3(2.9f, .5f, .7f)); shelf.Add(new Vector4(-7.8f, .94f, 21.45f, 3.4f)); shelf.Add(new Vector4(-7.8f, .34f, 21.5f, 3.7f));
        Deco.Put("pegboard", st, new Vector3(-4.3f, 1.88f, 21.89f)); Deco.Put("vise", st, new Vector3(-1.1f, .92f, 21.3f), -12); Deco.Col(st, new Vector3(-1.1f, 1.02f, 21.35f), new Vector3(.2f, .2f, .3f));
        Deco.Prop("desk_lamp_arm_01", st, -3.75f, .92f, 21.6f, 160, .75f); Deco.Prop("retro_multimeter", st, -.75f, .92f, 21.6f, 12, .8f); Deco.Prop("small_oil_can_01", st, -1.55f, .92f, 21.6f, 40); Deco.Prop("lubricant_spray", st, -1.72f, .92f, 21.68f); Deco.Prop("cross_pein_hammer", st, -2.6f, .945f, 21.62f, 0).transform.localEulerAngles = new Vector3(90, 60, 0); Deco.Prop("measuring_tape_01", st, -2.55f, .92f, 21.25f, 70); Deco.Prop("clipboard", st, -1.55f, .92f, 21.25f, 190);
        // photos of Vovô over the bench, clock, warnings
        for (int i = 0; i < 3; i++) { float x = -7.1f + i * .62f + (i == 2 ? .1f : 0); Kit.Box(st, new Vector3(x, 2.86f, 21.885f), new Vector3(.52f, .44f, .02f), M("5a3a22", .4f), false, new Vector3(0, 0, i * 2 - 2)); Deco.Pic("w_signs/foto" + i, st, new Vector3(x, 2.86f, 21.873f), .46f, .385f, new Vector3(0, 0, i * 2 - 2)); }
        Deco.Prop("wall_clock", st, -4.3f, 2.72f, 21.87f, 0, 1.25f); Deco.Pic("w_signs/oculos", st, new Vector3(-1.45f, 2.75f, 21.88f), .36f, .36f); Deco.Pic("w_signs/fumar", st, new Vector3(-1.0f, 2.75f, 21.88f), .36f, .36f); for (int i = 0; i < 4; i++) Deco.Pic("w_signs/placa" + i, st, new Vector3(-3.2f + i % 2 * .55f, 2.68f + i / 2 * .2f, 21.88f), .5f, .165f, new Vector3(0, 0, i * 2 - 3));
        // manual
        var bk = Kit.Node(dyn, new Vector3(-2.1f, .925f, 21.25f), "book", new Vector3(0, 14, 0)); Kit.Box(bk.transform, new Vector3(0, .025f, 0), new Vector3(.3f, .05f, .4f), M("8c2f3f", .4f)); Kit.Box(bk.transform, new Vector3(.01f, .025f, 0), new Vector3(.29f, .038f, .39f), M("f3e6c8"), false); foreach (float z in new[] { -.17f, .17f }) foreach (float x in new[] { -.125f, .125f }) Kit.Box(bk.transform, new Vector3(x, .0505f, z), new Vector3(.05f, .003f, .05f), M("d9b04a", .7f, .8f), false, new Vector3(0, 45, 0)); Kit.Text(bk.transform, new Vector3(0, .0525f, .03f), "MANUAL\nDO VOVÔ", .05f, Kit.Hex("ffd84d"), new Vector3(90, 0, 0)); Kit.Box(bk.transform, new Vector3(.06f, .03f, -.215f), new Vector3(.02f, .003f, .06f), M("ff5f9a"), false); Simple.On(bk, () => "[E] Ler o manual do Vovô  (ou [B] em qualquer lugar)", p => Game.I.Open(new BookPanel()));
        // radio
        var rd = Kit.Node(dyn, new Vector3(-3.1f, .92f, 21.5f), "radio", new Vector3(0, -8, 0)); Deco.Prop("boombox", rd.transform, Vector3.zero, 0, .72f); string[] ch = { "", "lofi_oficina", "bossa_tarde", "city_pop", "future_funk", "forro_radio" }, cn = { "desligado", "lo-fi, graxa e chuva", "bossa da tarde", "city pop da Liberdade", "fita cassete", "forró da serra" }; int ci = 1; var src = Sfx.Loop("lofi_oficina", rd.transform, Vector3.zero, .22f, 22); Simple.On(rd, () => "[E] Rádio: " + cn[ci], p => { ci = (ci + 1) % ch.Length; src.volume = .5f * Settings.Music; if (ci == 0) src.Stop(); else { src.clip = Sfx.Clip(ch[ci]); src.Play(); } Sfx.Play("click"); });
        // right of the bench: drill press on a chest, parts washer, drums, ladder
        Deco.Prop("metal_tool_chest", st, new Vector3(.02f, .01f, 21.52f), 0, 1.15f, true); Deco.Prop("drill_press_01", st, new Vector3(.02f, .755f, 21.5f), 0, 1, true); Deco.Put("partswasher", st, new Vector3(1.15f, .01f, 21.5f), 0, 1, true); Deco.Put("shelfaltar", st, new Vector3(1.15f, 2.05f, 21.89f), 0, 1.1f); Deco.Put("oils", st, new Vector3(1.15f, 2.07f, 21.78f), 0, .92f);
        Deco.Prop("Barrel_01", st, new Vector3(2.15f, .01f, 21.45f), 20, 1, true); Deco.Prop("barrel_03", st, new Vector3(2.85f, .01f, 21.4f), 130, .95f, true); Deco.Prop("oil_tin", st, 2.15f, .89f, 21.45f, 30); Deco.Prop("can_rusted", st, 2.95f, .9f, 21.4f); Deco.Prop("plastic_jerrycan", st, 2.55f, .01f, 20.85f, 30); Deco.Prop("ladder_sectioned_01", st, 3.6f, .01f, 21.72f, 0).transform.localEulerAngles = new Vector3(5, 0, 0);
        Deco.Poster(st, "bia", 1, new Vector3(2.15f, 2.1f, 21.89f), 1.25f, 0, 2); Deco.Poster(st, "luna", 0, new Vector3(3.05f, 2.15f, 21.89f), 1.2f, 0, -2); Deco.Pic("w_signs/hexa", st, new Vector3(1.15f, 2.72f, 21.88f), .9f, .3f);
        Deco.Prop("korean_fire_extinguisher_01", st, 4.0f, .9f, 21.8f, 0, .8f); Deco.Prop("plastic_broom", st, -.42f, .01f, 21.6f, 100);
        Bin.Make(dyn, new Vector3(.5f, .01f, 20.85f), 0);
        Npc.Place("iris", dyn, new Vector3(2.5f, .01f, 19.9f), 215, Pose.Idle);
    }
    static void Shelving()
    {
        for (int u = 0; u < 2; u++) { float z0 = 11.8f + u * 3.1f; Deco.Put("rack", st, new Vector3(8.68f, 0, z0)); foreach (var y in new[] { .12f, .72f, 1.32f, 1.92f }) { Deco.Col(st, new Vector3(8.68f, y, z0), new Vector3(.66f, .035f, 2.9f)); if (y < 1.9f) shelf.Add(new Vector4(8.68f, y + .03f, z0 - 1.36f, -2.7f)); } foreach (var dz in new[] { -1.43f, 1.43f }) Deco.Col(st, new Vector3(8.68f, 1.05f, z0 + dz), new Vector3(.66f, 2.1f, .045f)); }
        for (int i = 0; i < 4; i++) { float z = 11.1f + i * 1.42f + (i > 1 ? .1f : 0); if (i == 2) { Deco.Put("oils", st, new Vector3(8.55f, 1.945f, z), 90, 1.1f); Deco.Put("oils", st, new Vector3(8.8f, 1.945f, z), 90, 1.1f); } else Deco.Put("boxrow", st, new Vector3(8.68f, 1.945f, z), i == 1 ? 270 : 90, i == 1 ? .94f : 1); } Deco.Prop("metal_jerrycan", st, 8.7f, 1.945f, 13.27f, 60, .8f); Deco.Pic("w_signs/mapa", st, new Vector3(8.985f, 2.85f, 11.8f), 1.1f, .6f, new Vector3(0, 90, 0)); Deco.Pic("w_signs/jp", st, new Vector3(8.985f, 2.85f, 14.6f), .55f, .73f, new Vector3(0, 90, 0));
    }
    static void LeftSide()
    {
        Deco.Put("tyrerack", st, new Vector3(-8.62f, .01f, 9.55f), -90); Deco.Col(st, new Vector3(-8.62f, .7f, 9.55f), new Vector3(.6f, 1.4f, 1.7f)); Deco.Put("tyrestack", st, new Vector3(-7.95f, .01f, 8.65f)); Deco.Col(st, new Vector3(-7.95f, .37f, 8.65f), new Vector3(.58f, .74f, .58f));
        Deco.Put("tyre_machine", st, new Vector3(-8.35f, .01f, 11.5f), -90, 1); Deco.Col(st, new Vector3(-8.35f, .5f, 11.5f), new Vector3(.8f, 1, .8f)); Deco.Put("press", st, new Vector3(-8.55f, .01f, 15.1f), -90); Deco.Col(st, new Vector3(-8.55f, .9f, 15.1f), new Vector3(.5f, 1.8f, .95f)); Deco.Put("compressor", st, new Vector3(-8.5f, .01f, 17.75f), -90); Deco.Col(st, new Vector3(-8.5f, .5f, 17.75f), new Vector3(.5f, 1, 1.3f)); Deco.Put("hosereel", st, new Vector3(-8.98f, 2.0f, 16.4f), -90);
        Deco.Prop("tool_cart", st, new Vector3(-8.4f, .01f, 19.55f), -90, 1, true); Deco.Put("cans", st, new Vector3(-8.55f, .01f, 20.75f), 30); Deco.Prop("spray_paint_bottles", st, -8.45f, .98f, 19.3f, -80); Deco.Prop("portable_welding_cart", st, new Vector3(-7.3f, .01f, 19.9f), -120, .9f, true);
        Deco.Put("exhausts", st, new Vector3(-8.99f, 2.6f, 13.35f), -90); Deco.Put("shelfaltar", st, new Vector3(-8.99f, 2.72f, 19.2f), -90, 2.4f); Deco.Put("boxrow", st, new Vector3(-8.78f, 2.78f, 19.2f), -90, 1.1f);
        Deco.Poster(st, "hana", 0, new Vector3(-8.99f, 2.05f, 18.75f), 1.15f, -90, 1.5f); Deco.Poster(st, "sakura", 1, new Vector3(-8.99f, 2.05f, 19.7f), 1.15f, -90, -2); Deco.Pic("w_signs/preco", st, new Vector3(-8.985f, 2.1f, 9.6f), 1.05f, 1.05f, new Vector3(0, -90, 0)); Deco.Prop("power_box_01", st, new Vector3(-8.85f, 1.5f, 17.1f), -90, 1.1f); Deco.Prop("garden_hose_wall_mounted_01", st, -8.88f, 1.35f, 10.75f, -90);
        Deco.Put("wallfan", st, new Vector3(-8.98f, 3.35f, 13.6f), -90, 1.3f); Fan(new Vector3(-8.98f + .37f, 3.39f, 13.6f), -90, 1.3f);
        // between the bays
        Deco.Prop("metal_toolbox", st, -2.2f, .01f, 16.9f, 25); Deco.Put("trolley_jack", st, new Vector3(-2.7f, .01f, 13.2f), 35); Deco.Put("creeper", st, new Vector3(-2.0f, .01f, 14.9f), 12); foreach (var q in new[] { new Vector2(-2.9f, 17.2f), new Vector2(-2.6f, 17.55f), new Vector2(-3.0f, 17.65f) }) Deco.Put("axle_stand", st, new Vector3(q.x, .01f, q.y), q.x * 40); Deco.Prop("metal_stool_02", st, -1.55f, .01f, 17.6f, 40); Deco.Prop("bolt_cutters_01", st, -2.1f, .33f, 16.9f).transform.localEulerAngles = new Vector3(90, 40, 0);
        Deco.Prop("cardboard_box_01", st, -7.2f, .01f, 8.75f, 20); Deco.Prop("trashbag", st, -7.45f, .01f, 9.4f, 40, .8f);
    }
    static void Fan(Vector3 p, float yaw, float s) { var n = Kit.Node(dyn, p, "fan", new Vector3(0, yaw, 0)); var b = Deco.Put("fanblade", n.transform, Vector3.zero, 0, s).AddComponent<Spinner>(); b.axis = Vector3.forward; b.speed = 900; }
    static void Reception()
    {
        var ct = Deco.Put("counter", st, new Vector3(6.1f, .01f, 10.8f));
        // the clipboard of the model looked exactly like Vovô's letter, which lies right beside it: take it off
        foreach (var r in ct.GetComponentsInChildren<MeshRenderer>()) { var mn = r.sharedMaterial ? r.sharedMaterial.name : ""; if (mn.Contains("d8a878") || mn.Contains("fdfdf6") || mn.Contains("2456b8")) Object.DestroyImmediate(r.gameObject); }
        Deco.Col(st, new Vector3(6.1f, .529f, 10.8f), new Vector3(2.6f, 1.058f, .6f)); /* top = the wood you see, so papers do not sink in */ Deco.Prop("CashRegister_01", st, 6.75f, 1.055f, 10.85f, 180, .62f); Deco.Put("maneki", st, new Vector3(5.75f, 1.055f, 10.95f), 0, .8f); Deco.Prop("potted_plant_04", st, 7.2f, 1.055f, 10.95f, 60);
        Deco.Prop("bar_chair_round_01", st, 6.2f, .01f, 11.6f, 0, .85f); Deco.Prop("potted_plant_01", st, 8.55f, .01f, 10.05f, 80, .75f); Deco.Prop("standing_chalkboard_01", st, 3.95f, .01f, 8.9f, 160, .8f); Deco.Pic("w_signs/jornal", st, new Vector3(6.3f, 1.064f, 10.68f), .4f, .2f, new Vector3(90, 15, 0)); Deco.Pic("w_signs/hexa", st, new Vector3(6.2f, 2.85f, 8.11f), 1.5f, .5f, new Vector3(0, 180, 0)); Deco.Poster(st, "yuki", 0, new Vector3(8.98f, 2.2f, 9.3f), 1.15f, 90, -1.5f);
    }

    // ---------- Hana's corner ----------
    static void Office()
    {
        Kit.Box(st, new Vector3(6.98f, .016f, 19.55f), new Vector3(3.95f, .014f, 4.75f), Kit.Pbr("herringbone_parquet", 1.6f, Kit.Hex("ffe9d2"), 1.1f), false); Kit.Box(st, new Vector3(5, .018f, 19.55f), new Vector3(.05f, .02f, 4.75f), M("ff9cc8", .4f), false); Kit.Box(st, new Vector3(6.98f, .018f, 17.18f), new Vector3(3.95f, .02f, .05f), M("ff9cc8", .4f), false);
        Kit.Cyl(st, new Vector3(7.0f, .03f, 18.9f), 1.05f, .014f, Kit.Pbr("curly_teddy_natural", .7f, Kit.Hex("ffc2dc"), .3f, 1.5f, 0), null, false, 40); Kit.Cyl(st, new Vector3(7.0f, .034f, 18.9f), .8f, .016f, Kit.Pbr("curly_teddy_natural", .7f, Kit.Hex("fff4f8"), .3f, 1.5f, 0), null, false, 40);
        // pink feature wall behind the desk
        Deco.Slab(st, new Vector3(4.55f, 1.2f, 21.875f), new Vector3(8.99f, 2.9f, 21.9f), Kit.Pbr("painted_plaster_wall", 2.2f, Kit.Hex("ffc4dc"), 1, 1, 0), false, Room); Kit.Box(st, new Vector3(6.77f, 2.91f, 21.87f), new Vector3(4.44f, .04f, .05f), M("fff4f8", .4f), false);
        Deco.Put("desk", st, new Vector3(7.6f, .02f, 21.42f)); Deco.Col(st, new Vector3(7.6f, .39f, 21.42f), new Vector3(2.4f, .78f, .8f));
        var pc = Kit.Node(dyn, new Vector3(7.55f, .785f, 21.52f), "pc"); Deco.Put("pc", pc.transform, Vector3.zero); var wall = Girl.Poster("mika", 0); Kit.Card(pc.transform, new Vector3(0, .335f, -.1885f), new Vector2(.345f, .262f), wall ? Kit.TexMat(wall, .7f, new Vector2(1, .55f), Color.black, Color.white * .9f) : Kit.Glow(Kit.Hex("7fd6ff"), 1)).GetComponent<Renderer>().sharedMaterial.mainTextureOffset = new Vector2(0, .4f); var pcc = pc.AddComponent<BoxCollider>(); pcc.center = new Vector3(0, .27f, -.12f); pcc.size = new Vector3(.62f, .54f, .5f); Simple.On(pc, () => "[E] Usar o computador   e-mail, peças e carros", p => DeskSeat.I.Sit(), 3.2f);
        var ch = Kit.Node(dyn, new Vector3(7.5f, .025f, 20.62f), "cadeira_pc", new Vector3(0, 165, 0)); Deco.Put("chair", ch.transform, Vector3.zero); var cc = ch.AddComponent<BoxCollider>(); cc.center = new Vector3(0, .43f, 0); cc.size = new Vector3(.46f, .86f, .46f); DeskSeat.Make(ch.transform, new Vector3(7.55f, 1.12f, 21.332f));
        Chibi.Make("chibi_hana", st, new Vector3(8.15f, .785f, 21.55f), 1.1f, 190); Chibi.Make("chibi_mika", st, new Vector3(8.35f, .785f, 21.62f), 1.0f, 200); Deco.Put("trophies", st, new Vector3(5.45f, 2.17f, 21.76f), 0, .85f); Deco.Prop("rubber_duck_toy", st, 6.75f, .785f, 21.3f, 200, .3f);
        // wall: notice board, altar shelf, fairy lights
        Deco.Put("notice", st, new Vector3(7.85f, 2.2f, 21.875f), 0, 1.05f); Deco.Put("shelfaltar", st, new Vector3(5.55f, 2.15f, 21.87f), 0, 1.25f); Deco.Put("shelfaltar", st, new Vector3(5.55f, 1.62f, 21.87f), 0, 1.25f); Deco.Put("santa", st, new Vector3(5.3f, 1.64f, 21.75f), 0, 1.15f); Deco.Pic("w_signs/jorge", st, new Vector3(5.83f, 1.86f, 21.86f), .24f, .36f); Deco.Prop("alarm_clock_01", st, 6.05f, 1.64f, 21.74f, -10);
        Deco.Fairy(st, new Vector3(4.6f, 2.85f, 21.84f), new Vector3(6.75f, 2.88f, 21.84f), .16f, 14, "ffd27a", "ff9cc8", "9fe0ff"); Deco.Fairy(st, new Vector3(6.75f, 2.88f, 21.84f), new Vector3(8.95f, 2.85f, 21.8f), .1f, 14, "ffd27a", "ff9cc8", "9fe0ff"); Deco.Fairy(st, new Vector3(8.95f, 2.85f, 21.8f), new Vector3(8.95f, 2.85f, 17.2f), .22f, 24, "ffd27a", "ff9cc8", "9fe0ff");
        // sofa side
        Deco.Put("sofa", st, new Vector3(8.5f, .025f, 18.6f), 90); Deco.Col(st, new Vector3(8.5f, .4f, 18.6f), new Vector3(.8f, .8f, 1.9f)); Deco.Put("plushcat", st, new Vector3(8.45f, .5f, 18.65f), 80, .8f); Deco.Put("blinds", st, new Vector3(8.98f, 2.0f, 18.6f), 90, 1); Deco.Prop("coffee_table_round_01", st, 7.05f, .03f, 18.6f, 0, .55f); Deco.Prop("gamepad", st, 7.0f, .3f, 18.6f, 30, .5f); Deco.Pic("w_signs/jornal", st, new Vector3(7.18f, .305f, 18.75f), .3f, .15f, new Vector3(90, 40, 0));
        Deco.Prop("potted_plant_01", st, 8.65f, .02f, 19.95f, 10, .85f); Deco.Prop("potted_plant_02", st, 8.6f, .02f, 17.45f, 60, .7f); Deco.Poster(st, "akemi", 0, new Vector3(8.985f, 2.05f, 20.1f), 1.1f, 90, 1.5f, "fff4f8"); Deco.Poster(st, "hana", 1, new Vector3(8.985f, 2.05f, 21.05f), 1.1f, 90, -1.5f, "fff4f8");
        // coffee corner on the little pink fridge, clay water filter
        Deco.Put("minifridge", st, new Vector3(5.0f, .02f, 21.6f), 0, 1); Deco.Col(st, new Vector3(5.0f, .43f, 21.6f), new Vector3(.48f, .86f, .5f)); var cf = Kit.Node(dyn, new Vector3(5.0f, .875f, 21.6f), "coffee"); Deco.Put("coffee", cf.transform, Vector3.zero, 0, .95f); float cool = -99; Simple.On(cf, () => "[E] Tomar um cafezinho", p => { if (Time.time - cool < 60) { Game.I.Say("Mais um café e você começa a ouvir cores."); return; } cool = Time.time; Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 18); Sfx.Play("eat"); Game.I.Say("Quente, doce e forte. Igual à Hana."); });
        Deco.Prop("painted_wooden_nightstand", st, new Vector3(5.65f, .02f, 21.6f), 0, 1, true); var fi = Kit.Node(dyn, new Vector3(5.65f, .64f, 21.6f), "filtro"); Deco.Put("filtro", fi.transform, Vector3.zero, 0, .85f); Simple.On(fi, () => "[E] Beber água do filtro de barro", p => { Sfx.Play("splash", .4f); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 2); Game.I.Say("Água fresquinha! Filtro de barro ganha de qualquer geladeira."); });
    }
    static void StandAndHoist()
    {
        var o = new Vector3(5.2f, 0, 15.2f); Deco.Put("engine_stand", st, o); Deco.Col(st, o + new Vector3(0, .1f, 0), new Vector3(.8f, .16f, 1.15f)); foreach (float x in new[] { -.24f, .24f }) Deco.Col(st, o + new Vector3(x, .4f, 0), new Vector3(.06f, .7f, .06f)); Stand = Kit.Node(dyn, o + new Vector3(0, .88f, 0), "stand", new Vector3(0, -90, 0)).transform; // pulley end faces the room
        // girafa
        var h = Kit.Node(dyn, new Vector3(3.9f, .01f, 18.6f), "hoist", new Vector3(0, 200, 0)); Deco.Put("engine_crane", h.transform, Vector3.zero, 180); Deco.Col(h.transform, new Vector3(0, .9f, -.4f), new Vector3(.3f, 1.8f, .2f)); foreach (float x in new[] { -.4f, .4f }) Deco.Col(h.transform, new Vector3(x, .09f, .3f), new Vector3(.09f, .16f, 1.5f)); Deco.Col(h.transform, new Vector3(0, 1.82f, .2f), new Vector3(.1f, .14f, 1.4f)); Simple.On(h, HoistText, p => Hoist(), 3);
    }
    static Car HoistCar() { return Car.All.Where(c => c && c.transform.position.z > 8 && c.transform.position.z < 22 && Mathf.Abs(c.transform.position.x) < 9 && !c.lifted).OrderBy(c => OnStand ? (c.motor ? 100 : 0) : (c.motor && c.motor["block"].torque < 1 ? 0 : 100)).ThenBy(c => c.owned ? 0 : 1).FirstOrDefault(); }
    static string HoistText() { var c = HoistCar(); if (OnStand) { if (!c || c.motor) return "Girafa (guincho de motor)\nNenhum carro sem motor nos boxes"; var sw = Swap.HoistText(c, OnStand); if (sw != null) return sw; return c.BayOpen ? "[E] Descer o motor no " + c.def.name : "Girafa: abra antes o capô do " + c.def.name; } if (!c || !c.motor) return "Girafa (guincho de motor)"; if (!c.BayOpen) return "Girafa: abra antes o capô do " + c.def.name; return c.motor["block"].torque < 1 ? "[E] Tirar o motor do " + c.def.name : "Girafa: os coxins do motor do " + c.def.name + " ainda estão parafusados"; }
    static void Hoist()
    {
        var c = HoistCar(); if (!c || !c.BayOpen) { Sfx.Play("error"); return; } if (OnStand) { if (c.motor) return; var m = OnStand; if (!m.Has("block")) { Game.I.Say("Não tem motor nenhum para levantar."); return; } if (!Swap.Ready(c, m)) return; OnStand = null; m["block"].torque = 0; c.MountMotor(m); Sfx.At("shutter", c.transform.position); Game.I.fade = 1; Game.I.Say("O motor está no cofre. Os parafusos dos coxins (no bloco) estão soltos."); }
        else if (c.motor && c.motor["block"].torque < 1) { foreach (var id in new[] { "hoses", "fuelline", "exhaust" }) if (c.Has(id) && c[id].torque > 1) { Game.I.Say("Ainda prende o motor no carro: " + c.Label(c[id]).ToLower() + "."); return; } PutOnStand(c.UnmountMotor()); Sfx.At("shutter", c.transform.position); Game.I.fade = 1; }
    }
    public static void PutOnStand(Motor m) { OnStand = m; m.car = null; m.stand = Stand; m.transform.SetParent(Stand, false); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one; }

    // ------- a new game's shop contents
    public static void NewGame()
    {
        var gol = Car.Create(PartDB.Car("gol"), HeroBay, 180, Kit.Hex("b8453c")); gol.owned = true; gol.fuel = 0; gol.charge = .15f; gol.brakeFluid = .3f; foreach (var id in new[] { "wheelRL", "wheelRR", "shocksR", "brakesR", "fueltank", "shocksF" }) { var s = gol[id]; gol.Fill(s, PartDB.Right(s.def), Random.Range(.6f, .85f), s.def.nm); } gol.body.paint.SetFloat("_Grime", .4f); gol.body.paint.SetFloat("_Glossiness", .5f); gol.hoodOpen = true;
        var m = Motor.Create(PartDB.Engines["ap"], Stand, Vector3.zero); PutOnStand(m); m.Fill(m["block"], PartDB.Right(m["block"].def), .82f, 45);
        // everything Vovô left on the shelves. Missing: rod bearings, timing belt, oil filter, two plugs, a decent battery and the RIGHT head gasket
        var list = new List<KeyValuePair<string, float>>(); System.Action<string, float> A = (id, c) => list.Add(new KeyValuePair<string, float>(id, c)); foreach (var s in m.slots.Concat(gol.slots)) { if (s.part) continue; string f = s.def.fam; if (f == "rodbearing" || f == "timingbelt" || f == "oilfilter" || f == "plug" || f == "headgasket" || f == "battery" || f == "exhaust" || f == "gearbox" || f == "radiator" || f == "wheel") continue; A(PartDB.Right(s.def).id, f == "distributor" ? .55f : f == "mainbearing" ? .22f : f == "vbelt" ? .3f : f == "hoses" ? .5f : Random.Range(.6f, .92f)); } A("plug.uni.hot", .8f); A("plug.uni.hot", .75f); A("plug.uni.cold", .7f); A("plug.uni.cold", .8f); A("headgasket.ap.2.0", .95f); A("battery.uni.eco", .12f); foreach (var l in list.OrderBy(x => x.Key.GetHashCode())) Shelve(PartDB.Parts[l.Key], l.Value);
        PartItem.Make(PartDB.Parts["gearbox.ap"], .8f, new Vector3(6.6f, .25f, 13.2f)); PartItem.Make(PartDB.Parts["exhaust.ap"], .7f, new Vector3(-7.6f, .2f, 16.6f), null, 4); PartItem.Make(PartDB.Parts["radiator.ap"], .72f, new Vector3(-1.9f, .22f, 20.4f), null, 10); PartItem.Make(PartDB.Parts["wheel.uni"], .7f, new Vector3(-8.2f, .4f, 12.6f), null, 80); PartItem.Make(PartDB.Parts["wheel.uni"], .65f, new Vector3(-8.2f, .4f, 13.5f), null, 95);
        FluidItem.Make("oil:20W50", 1.2f, 4, new Vector3(-6.9f, .95f, 21.2f)); FluidItem.Make("etanol", 6, 20, new Vector3(3.2f, .05f, 20.7f)); ToolItem.Extinguisher(new Vector3(3.6f, .02f, 9)); Jobs.I.Offer(3); GiveMoped();
    }
    /// The plain little motorcycle Vovô went to the bakery on: old, slow, faded, and it runs. Saves from before version 9 get it too.
    public const string Moped = "biz"; static readonly Vector3 MopedAt = new Vector3(4.15f, .05f, 12.1f);
    public static void GiveMoped()
    {
        if (Story.Has("motinha")) return; Story.Set("motinha"); if (Car.All.Any(c => c && c.owned && c.def.id == Moped)) return; var at = MopedAt; if (Physics.CheckBox(at + Vector3.up * .7f, new Vector3(.25f, .45f, .8f), Quaternion.Euler(0, 192, 0), ~((1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) at = new Vector3(7.9f, .15f, 6.4f); var m = Car.Create(PartDB.Car(Moped), at, 192, Kit.Hex("b7645a")); m.owned = true; m.Complete(.6f, .06f); m.fuel = 6.5f; m.rust = .3f; m.dirt = .45f; m.charge = .95f;
    }
    static int si; static readonly Dictionary<int, float> used = new Dictionary<int, float>();
    /// The body must follow at once: an interpolated rigidbody would pull the part back to where it was made (they fell out of the world like that).
    static void Shelve(PartDef d, float cond) { var it = Put(d, cond); if (it.rb) { it.rb.position = it.transform.position; it.rb.rotation = it.transform.rotation; it.rb.linearVelocity = Vector3.zero; } }
    static PartItem Put(PartDef d, float cond)
    {
        var it = PartItem.Make(d, cond, new Vector3(0, -50, 0)); var c = it.GetComponent<BoxCollider>(); Vector3 sz = c.size; float w = Mathf.Max(sz.x, .08f) + .05f; bool longZ = sz.z > sz.x; for (int k = 0; k < shelf.Count; k++) { int i = (si + k) % shelf.Count; float u; if (!used.TryGetValue(i, out u)) u = .06f; var s = shelf[i]; bool wall = s.w < 0; float len = Mathf.Abs(s.w); float dim = Mathf.Min(sz.x, sz.z) + .24f, deep = Mathf.Max(sz.x, sz.z); if (deep > .74f) { dim = deep + .24f; deep = Mathf.Min(sz.x, sz.z); } if (u + dim > len || deep > .8f || sz.y > .55f) continue; float yaw = wall ? (sz.x < sz.z ? 90 : 0) : (sz.x < sz.z ? 0 : 90); if (Mathf.Max(sz.x, sz.z) + .24f == dim) yaw += 90; Vector3 p = wall ? new Vector3(s.x, s.y, s.z + u + dim / 2) : new Vector3(s.x + u + dim / 2, s.y, s.z); it.transform.rotation = Quaternion.Euler(0, yaw, 0); it.transform.position = p + Vector3.up * (sz.y / 2 - c.center.y + .015f) - it.transform.rotation * new Vector3(c.center.x, 0, c.center.z); used[i] = u + dim; si = i + 1; return it; }
        it.transform.position = new Vector3(Random.Range(5.6f, 7.4f), .4f, Random.Range(12.6f, 14f)); return it;
    }
}
/// Two-post lift with three heights: on the floor, working height, and high enough to stand underneath.
public class LiftCtl : MonoBehaviour
{
    public Vector3 bay; public Transform[] arms; public bool up { get { return level > 0; } } public int level; float y, want, warn; Car c; public const float H = 1.45f, Top = 1.95f, Ceiling = 3.62f;
    public Car Car { get { return c; } }
    void Find() { c = Car.All.FirstOrDefault(x => x && Mathf.Abs(x.transform.position.x - bay.x) < .9f && Mathf.Abs(x.transform.position.z - bay.z) < 1.8f); }
    /// Tall vans stop earlier, before the roof touches the lamps.
    float Height(int l) { return l == 0 ? 0 : l == 1 ? H : c ? Mathf.Clamp(Ceiling - c.def.hgt, H, Top) : Top; }
    public void Go(int l)
    {
        l = Mathf.Clamp(l, 0, 2); if (l == level) { Game.I.Say(l == 0 ? "O elevador já está no chão." : "Já está lá no alto."); return; }
        if (level == 0) { Find(); if (c && (c.driver || !c.rb.isKinematic && Mathf.Abs(c.speed) > .2f)) { Game.I.Say("Com alguém dentro, não!"); return; } if (!c) Game.I.Say("Os braços sobem, todos orgulhosos, sem nada em cima. O carro precisa ficar entre as colunas."); else c.rb.isKinematic = true; }
        level = l; want = Height(l); if (c) c.SetLift(l > 0, want); Sfx.At("shutter", bay, .7f, .7f);
    }
    public void Toggle() { Go(up ? 0 : 1); }
    void Update()
    {
        warn -= Time.deltaTime; float n = Mathf.MoveTowards(y, want, Time.deltaTime * .5f); if (c && n < y && c.Squash(n)) { n = y; if (warn < 0) { warn = 2.5f; Sfx.At("error", bay, .5f); Game.I.Say("O elevador parou: tem alguém embaixo do carro. Esse alguém é você."); } } if (n == y && y == want) return; y = n; foreach (var a in arms) { var p = a.localPosition; p.y = .1f + y; a.localPosition = p; }
    }
}
