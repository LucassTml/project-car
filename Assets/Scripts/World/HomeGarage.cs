using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Hana's big garage behind the house: eight places, four roller doors, a drive from the street. It starts empty; cars from the dealer arrive here (Dealer.Garage).
public static partial class Buildings
{
    public const float GX0 = -52, GX1 = -26, GZ0 = 36, GZ1 = 47.5f, GH = 4.3f; const float DoorW = 5.4f, Pier = .88f;
    static float DoorX(int i) { return GX0 + Pier + DoorW / 2 + i * (DoorW + Pier); }
    /// Things cosmetics change: everything loose hangs under GDeco.
    public static Transform GDeco; static readonly List<RollDoor> doors = new List<RollDoor>(); static TextMesh tally;

    static void Garage(Transform town, Transform dynTown)
    {
        Town.Occupy(-53.5f, -24.8f, 26.6f, 49); Town.Occupy(-43.2f, -36, 7, 28); doors.Clear(); Dealer.Garage.Clear();
        var st = Kit.Node(town.parent, Vector3.zero, "GarageStatic").transform; var i = Kit.Node(town.parent, Vector3.zero, "GarageInside").transform; var dyn = Kit.Node(dynTown, Vector3.zero, "GarageDynamic").transform; GDeco = Kit.Node(dyn, Vector3.zero, "GarageDeco").transform;
        Material W = Kit.Pbr("painted_plaster_wall", 3, Kit.Hex("ffc04a") * 1.15f, .7f, 1.2f, 0), B = Kit.Pbr("painted_plaster_wall", 2.4f, Kit.Hex("2a9a92"), 1.2f, 1, 0), F = M("f8f4ea", .4f), In = Kit.Pbr("painted_plaster_wall", 3.1f, Kit.Hex("fff4e2") * 1.55f, .7f, 1, 0), Lo = EstiloCasa.Dual(Kit.Pbr("painted_plaster_wall", 2.5f, Kit.Hex("e8a0bc") * 1.1f, 1.2f, 1, 0), Kit.Pbr("painted_plaster_wall", 2.5f, Kit.Hex("5f8a7c") * 1.1f, 1.2f, 1, 0)), steel = M("59626b", .45f, .45f), brick = Kit.Pbr("brick_pavement_02", 2.4f, Kit.Hex("ffeada") * 1.05f, .8f), line = M("f4f0e2", .3f);
        var room = Bd(GX0 + .2f, GX1 - .2f, .04f, GH, GZ0 + .2f, GZ1 - .2f);

        // ---- drive and yard
        Bx(st, -42.75f, -36.65f, -.1f, .03f, 7.56f, 27, brick, true); Bx(st, GX0 - 1, GX1 + 1, -.1f, .03f, 27, GZ0, brick, true); foreach (float x in new[] { -42.85f, -36.55f }) Bx(st, x - .1f, x + .1f, -.1f, .1f, 9, 27, Concrete, true);
        foreach (float x in new[] { -41.1f, -38.3f }) Bx(st, x - .3f, x + .3f, .03f, .036f, 7.7f, 26.9f, Concrete);
        foreach (float s in new[] { -43.1f, -36.3f }) { Bx(st, s - .22f, s + .22f, 0, 3.5f, 9.1f, 9.55f, W, true); Bx(st, s - .24f, s + .24f, 0, .5f, 9.08f, 9.57f, B); Bx(st, s - .28f, s + .28f, 3.5f, 3.6f, 9.04f, 9.61f, F); Kit.Ball(st, new Vector3(s, 3.76f, 9.32f), Vector3.one * .3f, Town.LampMat); }
        EstiloCasa.Sign(st, new Vector3(-39.7f, 3.32f, 9.24f), "GARAGEM DA HANA", "carro velho é carro com história", 3.3f); EstiloCasa.Only(true, st, q => { Bx(q, -42.9f, -36.5f, 3.0f, 3.62f, 9.22f, 9.42f, Kit.Pbr("wooden_planks", 1.8f, Kit.Hex("4a3a52"), .9f, 1, .3f)); Kit.Text(q, new Vector3(-39.7f, 3.31f, 9.2f), "GARAGEM DA HANA", .4f, Kit.Hex("ff9cc8")); Kit.Text(q, new Vector3(-39.7f, 3.31f, 9.44f), "boa viagem, volte inteira ♥", .24f, Kit.Hex("ffe6a8"), new Vector3(0, 180, 0)); }, false);
        Town.Hedge(st, -52.6f, -43.4f, .7f, 26.3f, 26.9f, true); foreach (var q in new[] { new Vector3(-53.2f, 0, 30), new Vector3(-24.9f, 0, 33) }) Town.Tree(st, q, q.x < -40 ? 2 : 1, .9f); Pot(st, new Vector3(GX1 + .4f, .03f, GZ0 - .5f), 1.3f, "f2a43a"); Pot(st, new Vector3(GX0 - .4f, .03f, GZ0 - .5f), 1.3f, "e8447c");
        Deco.Prop("painted_wooden_bench", st, new Vector3(-26.2f, .03f, 28), 90, 1, true); Kit.Pipe(st, new[] { new Vector3(-25.6f, .03f, 30.4f), new Vector3(-25.6f, 2.6f, 30.4f) }, .05f, steel, 8); Kit.Torus(st, new Vector3(-26.02f, 2.55f, 30.4f), .24f, .018f, M("e8562a", .4f)); Bx(st, -25.72f, -25.66f, 2.4f, 3.3f, 29.8f, 31, F);

        // ---- shell
        Bx(st, GX0 - .15f, GX1 + .15f, -.1f, .028f, GZ0 + .02f, GZ1 + .15f, Concrete, true); var op = new float[16]; for (int k = 0; k < 4; k++) { op[k * 4] = DoorX(k) - DoorW / 2; op[k * 4 + 1] = DoorX(k) + DoorW / 2; op[k * 4 + 2] = 0; op[k * 4 + 3] = 3.05f; }
        Deco.Wall(st, true, GX0, GX1, GZ0 + .12f, .16f, 0, GH + .1f, W, true, null, op); Deco.Wall(st, true, GX0, GX1, GZ1 - .12f, .16f, 0, GH + .1f, W, true, null); foreach (float x in new[] { GX0 + .12f, GX1 - .12f }) Deco.Wall(st, false, GZ0 + .04f, GZ1 - .04f, x, .16f, 0, GH + .1f, W, true, null);
        for (int k = 0; k < 5; k++) { float x = GX0 + Pier / 2 + k * (DoorW + Pier); Bx(st, x - Pier / 2 - .02f, x + Pier / 2 + .02f, 0, .9f, GZ0 + .01f, GZ0 + .23f, B); if (k > 0 && k < 4 || true) { Bx(st, x - .07f, x + .07f, 2.55f, 2.7f, GZ0 - .14f, GZ0 + .04f, M("2a2c30", .4f)); Kit.Ball(st, new Vector3(x, 2.46f, GZ0 - .1f), Vector3.one * .19f, Town.LampMat); } }
        foreach (float x in new[] { GX0 - .02f, GX1 - .01f }) Bx(st, x, x + .03f, 0, .9f, GZ0 + .02f, GZ1, B); Bx(st, GX0 - .1f, GX1 + .1f, 3.22f, 3.32f, GZ0 - .05f, GZ0 + .06f, F);
        Gable(st, GX0, GX1, GZ0, GZ1, GH + .1f, 1.75f, .5f, Kit.Pbr("clay_roof_tiles_02", 2.2f, Kit.Hex("ffd9c4") * 1.15f), W); Bx(st, GX0 - .5f, GX1 + .5f, GH - .15f, GH - .03f, GZ0 - .56f, GZ0 - .46f, M("8b8f92", .4f, .4f)); Tank(st, new Vector3(-29, GH + 1.35f, 43.2f), .7f);
        // inner skins, ceiling, floor
        Deco.Wall(i, true, GX0 + .2f, GX1 - .2f, GZ0 + .215f, .024f, 1.2f, GH, In, false, room, op); Deco.Wall(i, true, GX0 + .2f, GX1 - .2f, GZ1 - .215f, .024f, 1.2f, GH, In, false, room); foreach (float x in new[] { GX0 + .215f, GX1 - .215f }) Deco.Wall(i, false, GZ0 + .2f, GZ1 - .2f, x, .024f, 1.2f, GH, In, false, room);
        Deco.Wall(i, true, GX0 + .2f, GX1 - .2f, GZ0 + .22f, .034f, .04f, 1.2f, Lo, false, room, op); Deco.Wall(i, true, GX0 + .2f, GX1 - .2f, GZ1 - .22f, .034f, .04f, 1.2f, Lo, false, room); foreach (float x in new[] { GX0 + .22f, GX1 - .22f }) Deco.Wall(i, false, GZ0 + .2f, GZ1 - .2f, x, .034f, .04f, 1.2f, Lo, false, room);
        foreach (float x in new[] { GX0 + .245f, GX1 - .245f }) Bx(i, x - .015f, x + .015f, 1.18f, 1.24f, GZ0 + .25f, GZ1 - .25f, F); Bx(i, GX0 + .25f, GX1 - .25f, 1.18f, 1.24f, GZ1 - .26f, GZ1 - .23f, F);
        Deco.Slab(i, new Vector3(GX0 + .2f, GH, GZ0 + .2f), new Vector3(GX1 - .2f, GH + .03f, GZ1 - .2f), M("fffaf0", .1f), false, room); for (int k = 0; k < 5; k++) { float x = GX0 + Pier / 2 + k * (DoorW + Pier); if (k > 0 && k < 4) { Bx(i, x - .12f, x + .12f, .04f, GH, 43.2f, 43.44f, F, true); Bx(i, x - .135f, x + .135f, .04f, 1.1f, 43.185f, 43.455f, Kit.Mat(Kit.Hex("f2c21e"), .4f)); } Bx(i, x - .1f, x + .1f, GH - .24f, GH, GZ0 + .25f, GZ1 - .25f, steel); }
        var fl = Kit.Pbr("concrete_floor_worn_001", 3.2f, Kit.Hex("e6e2da") * 1.6f, 1.5f, .7f, .3f); Deco.Floor(i, GX0 + .2f, GX1 - .2f, GZ0 + .03f, GZ1 - .2f, .036f, fl, room);

        // ---- eight places with painted lines and numbers, four doors
        for (int k = 0; k < 4; k++)
        {
            for (int s = -1; s <= 1; s += 2) { int no = k * 2 + (s < 0 ? 1 : 2); float x = DoorX(k) + s * 1.4f; Dealer.Garage.Add(new Vector4(x, .1f, 39.55f, 180)); Bx(i, x + s * 1.32f - .05f, x + s * 1.32f + .05f, .04f, .046f, 37, 42.2f, line); Bx(i, x - .9f, x + .9f, .04f, .046f, 42.15f, 42.25f, line); Kit.Text(i, new Vector3(x, .05f, 42.65f), no.ToString(), .55f, Kit.Hex("ff8fbe"), new Vector3(90, 180, 0)); Bx(i, x - .75f, x + .75f, .036f, .13f, 41.98f, 42.1f, Kit.Mat(Kit.Hex("f2c21e"), .3f), true); }
            Bx(i, DoorX(k) - .05f, DoorX(k) + .05f, .04f, .046f, 37, 42.2f, line);
            var g = Kit.Node(dyn, new Vector3(DoorX(k), 3.06f, GZ0 + .12f), "portao" + (k + 1)); var pn = Kit.Box(g.transform, new Vector3(0, -1.52f, 0), new Vector3(DoorW + .1f, 3.04f, .05f), Kit.Pbr("corrugated_iron", 1.5f, Kit.Hex(new[] { "ff9cc4", "8fd6cf", "ffd06a", "b9a2ee" }[k]) * 1.15f, 1.1f, .7f, .1f)); var d = g.AddComponent<RollDoor>(); d.panel = pn; d.no = k + 1; doors.Add(d);
            int dn = k + 1; Simple.On(pn, () => d.open ? null : "[E] Abrir o portão " + dn, p => d.Set(true), 3); Kit.Cyl(st, new Vector3(DoorX(k), 3.24f, GZ0 + .42f), .17f, DoorW + .2f, steel, new Vector3(0, 0, 90), false, 14); foreach (int s in new[] { -1, 1 }) Bx(st, DoorX(k) + s * (DoorW / 2 - .02f) - .04f, DoorX(k) + s * (DoorW / 2 - .02f) + .04f, 0, 3.1f, GZ0 + .21f, GZ0 + .3f, steel);
            foreach (int side in new[] { -1, 1 }) { var b = Kit.Node(dyn, new Vector3(DoorX(k) + DoorW / 2 + .3f, 1.3f, side < 0 ? GZ0 - .03f : GZ0 + .27f), "botao", new Vector3(0, side < 0 ? 0 : 180, 0)); Kit.Box(b.transform, Vector3.zero, new Vector3(.14f, .24f, .06f), M("e6d23a", .4f), false); Kit.Cyl(b.transform, new Vector3(0, .05f, -.035f), .03f, .02f, M("30b050", .5f), new Vector3(90, 0, 0)); Kit.Cyl(b.transform, new Vector3(0, -.05f, -.035f), .03f, .02f, M("d8322c", .5f), new Vector3(90, 0, 0)); Kit.Text(b.transform, new Vector3(0, .19f, -.02f), "P" + dn, .08f, side < 0 ? Kit.Hex("2b2b2b") : Kit.Hex("5b2a5e")); var bc = b.AddComponent<BoxCollider>(); bc.size = new Vector3(.24f, .34f, .14f); Simple.On(b, () => d.open ? "[E] Fechar o portão " + dn : "[E] Abrir o portão " + dn, p => d.Set(!d.open), 2.6f); }
        }
        // ---- the back wall: tools on the left, sofa corner on the right
        const float zb = GZ1 - .24f; Deco.Put("workbench", i, new Vector3(-47.2f, .04f, zb - .45f)); Deco.Col(i, new Vector3(-47.2f, .5f, zb - .45f), new Vector3(7.6f, .92f, .8f)); Deco.Put("pegboard", i, new Vector3(-47.2f, 1.95f, zb)); Deco.Put("vise", i, new Vector3(-44.1f, .95f, zb - .6f), -12); Deco.Prop("desk_lamp_arm_01", i, -49.9f, .95f, zb - .3f, 200, .75f); Deco.Prop("spray_paint_bottles", i, -45.4f, .95f, zb - .3f, 10); Deco.Prop("cardboard_box_01", i, -48.6f, .95f, zb - .35f, 12, .6f);
        Deco.Prop("metal_tool_chest", i, new Vector3(-42.5f, .04f, zb - .42f), 0, 1.15f, true); Deco.Put("tyrewall", i, new Vector3(-40.4f, .14f, zb - .06f)); Deco.Put("compressor", i, new Vector3(GX0 + .75f, .04f, 44.2f), -90); Deco.Col(i, new Vector3(GX0 + .75f, .5f, 44.2f), new Vector3(.7f, .9f, 1.3f)); Deco.Put("tyrestack", i, new Vector3(GX0 + .8f, .04f, 45.9f)); Deco.Put("trolley_jack", i, new Vector3(-43.4f, .04f, 45.2f), 60); Deco.Put("exhausts", i, new Vector3(GX0 + .24f, 2.7f, 41.5f), -90); Deco.Prop("ladder_sectioned_01", i, new Vector3(GX1 - .5f, .04f, 38.2f), 90); Deco.Prop("korean_fire_extinguisher_01", i, new Vector3(GX1 - .32f, .9f, 37.1f), 90, .8f);
        Deco.Put("sofa2", i, new Vector3(-31.2f, .04f, zb - .55f), 0, 1.1f); Deco.Col(i, new Vector3(-31.2f, .4f, zb - .5f), new Vector3(2.2f, .72f, .85f)); Deco.Prop("coffee_table_round_01", i, new Vector3(-31.2f, .05f, 45.1f), 0, .75f, true); Deco.Prop("gamepad", i, -31.35f, .44f, 45.1f, 40); Deco.Prop("mid_century_lounge_chair", i, new Vector3(-28.6f, .04f, 45.3f), 240, 1, true); Deco.Prop("potted_plant_01", i, -26.8f, .04f, 46.7f, 40, 1.1f); Deco.Prop("potted_plant_02", i, -33.5f, .04f, 46.9f, 0, .9f); Rug(i, new Vector3(-31.2f, .037f, 45.2f), 1.7f, "ffc2dc", "fff4f8");
            Deco.Pic("w_signs/preco", i, new Vector3(GX0 + .235f, 2.2f, 38.4f), 1, 1, new Vector3(0, -90, 0)); Deco.Pic("w_signs/hexa", i, new Vector3(-42.5f, 2.6f, zb), 1.2f, .4f);
         
        for (int k = 0; k < 4; k++) foreach (float z in new[] { 39.2f, 44.6f }) Deco.Put("tubelight", i, new Vector3(DoorX(k), GH - .22f, z), 0, 1.1f);
        EstiloCasa.Only(true, i, q => { Deco.Poster(q, "hana", 0, new Vector3(-32.4f, 2.45f, zb), 1.35f, 0, 0, "fff4f8"); Deco.Poster(q, "sakura", 0, new Vector3(-31.2f, 2.5f, zb), 1.35f, 0, 0, "fff4f8"); Deco.Poster(q, "mika", 1, new Vector3(-30f, 2.45f, zb), 1.35f, 0, 0, "fff4f8"); foreach (var k in new[] { new Vector3(37.9f, 0, 0), new Vector3(39.3f, 1, 0), new Vector3(40.7f, 2, 0) }) Deco.Poster(q, new[] { "luna", "akemi", "yuki" }[(int)k.y], (int)k.y % 2, new Vector3(GX1 - .235f, 2.3f, k.x), 1.25f, 90, k.y - 1); Deco.Fairy(q, new Vector3(GX0 + .3f, GH - .3f, zb - .02f), new Vector3(-39, GH - .3f, zb - .02f), .22f, 40, "ffd27a", "ff9cc8", "9fe0ff"); Deco.Fairy(q, new Vector3(-39, GH - .3f, zb - .02f), new Vector3(GX1 - .3f, GH - .3f, zb - .02f), .22f, 40, "ffd27a", "ff9cc8", "9fe0ff"); });
        EstiloCasa.Only(false, i, q => { float x = 0; foreach (var c in new[] { "ad_kombi", "ad_gp", "ad_opala" }) { EstiloCasa.Print(q, "v_deco/" + c, new Vector3(-32.4f + x, 2.45f, GZ1 - .245f), 1.3f, 0); x += 1.2f; } x = 0; foreach (var c in new[] { "ad_puma", "ad_fusca", "ad_cg" }) { EstiloCasa.Print(q, "v_deco/" + c, new Vector3(GX1 - .24f, 2.3f, 37.9f + x), 1.2f, 90); x += 1.4f; } Deco.Pic("v_deco/pl_gas", q, new Vector3(-34.7f, 2.5f, GZ1 - .245f), .6f, .84f); Deco.Pic("v_deco/pl_pneu", q, new Vector3(-40.4f, 3.2f, GZ1 - .245f), 1f, .72f); Deco.Pic("v_deco/pl_bat", q, new Vector3(GX0 + .24f, 2.4f, 39.9f), 1f, .57f, new Vector3(0, -90, 0)); });
        // ---- things to use
        var fr = Kit.Node(dyn, new Vector3(-35.0f, .04f, zb - .35f), "frigobar"); Deco.Put("minifridge", fr.transform, Vector3.zero, 0, 1.15f); int sodaDay = -1; Simple.On(fr, () => "[E] Pegar um guaraná gelado", p => { if (sodaDay == Game.I.day) { Game.I.Say("Só um por dia. Regra da casa. A dona da casa é você, mas regra é regra."); return; } sodaDay = Game.I.day; Game.I.hunger = Mathf.Max(0, Game.I.hunger - 6); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 6); Sfx.Play("open"); Sfx.Play("eat", .6f); Game.I.Say("Tssss! Guaraná na garagem tem outro gosto.", Kit.Hex("a8ffb0")); }, 2.4f);
        var dt = Kit.Node(dyn, new Vector3(-36.6f, 1.75f, zb - .03f), "dardos"); Deco.Prop("dartboard", dt.transform, Vector3.zero, 0, 1.25f); int best = 0; Simple.On(dt, () => "[E] Jogar três dardos" + (best > 0 ? "   recorde " + best : ""), p => { int a = 0; for (int k = 0; k < 3; k++) a += UnityEngine.Random.Range(0, 21) * (UnityEngine.Random.value < .15f ? 3 : 1); Sfx.Play("bolt"); if (a > best) { best = a; Game.I.Say("Três dardos: " + a + " pontos. Recorde da garagem!", Kit.Hex("ffe08a")); StoryBus.Fire("dardos", a); } else Game.I.Say(a < 12 ? a + " pontos. A parede agradece a atenção." : "Três dardos: " + a + " pontos."); }, 3);
        // the tally of the collection
        var bd = Kit.Node(dyn, new Vector3(-38.6f, 2.45f, zb - .02f), "colecao"); Kit.Box(bd.transform, Vector3.zero, new Vector3(1.9f, 1.05f, .05f), M("33403c", .2f)); Kit.Box(bd.transform, new Vector3(0, 0, .01f), new Vector3(2.02f, 1.17f, .04f), M("a8703c", .2f), false); Kit.Text(bd.transform, new Vector3(0, .32f, -.035f), "MINHA COLEÇÃO", .17f, Kit.Hex("ffd9ea")); tally = Kit.Text(bd.transform, new Vector3(0, -.1f, -.035f), "0 de 8", .34f, Color.white); Simple.On(bd, () => "[E] Ver a coleção", p => Game.I.Say(Parked().Count == 0 ? "Oito vagas e nenhum carro. Todo sonho começa com espaço para estacionar." : "Na garagem: " + string.Join(", ", Parked().Select(c => c.def.name)) + ".", Kit.Hex("ffd9ea")), 3);

        var ls = new List<Light>(); for (int k = 0; k < 4; k++) ls.Add(Kit.Lamp(dyn, new Vector3(DoorX(k), 3.7f, 40.8f), Kit.Hex("fff0da"), 9.5f, 1.75f)); ls.Add(Kit.Lamp(dyn, new Vector3(-31.2f, 2.6f, 45.4f), Kit.Hex("ffc9b0"), 5, 1.2f)); ls.Add(Kit.Lamp(dyn, new Vector3(-47.2f, 2.6f, 45.6f), Kit.Hex("ffe2b0"), 5, 1.2f)); GLamps = ls;
        var out0 = Kit.Lamp(dyn, new Vector3(-39.5f, 3, 33.6f), Kit.Hex("ffca86"), 13, 1.3f); out0.enabled = false; Town.StreetLights.Add(out0);
        EstiloCasa.Repaint(st); EstiloCasa.Repaint(i); EstiloCasa.Repaint(dyn); Town.Merge(st, 0); Town.Merge(i, 0); EstiloCasa.Refresh(); Restyle.Learn("gfloor", i, fl); Restyle.Learn("gwall", i, In); Restyle.Learn("glow", i, Lo); NearRoom.On(dyn.gameObject, new Vector3(-39, 1, 40), 42, i.gameObject, ls.ToArray(), .75f); dyn.gameObject.AddComponent<GarageMind>().Init(doors);
        Gfx.AddRoom(new Vector3(GX0 + .1f, 0, GZ0 + .1f), new Vector3(GX1 - .1f, GH + .1f, GZ1 - .1f), .66f, 3.5f, .12f, .12f); Gfx.Probe(new Vector3(-39, 2, 41.6f), new Vector3(26, 4.4f, 11.6f), 128, true, 2);
        SelfTest.Do["garage_open"] = () => { foreach (var d in doors) d.Set(true); }; SelfTest.Do["garage_fill"] = () => { string[] ids = { "miata", "m3", "supra", "opala", "puma", "c20", "civic", "fusca" }; for (int k = 0; k < 8; k++) { var s = Dealer.Garage[k]; var c = Car.Create(PartDB.Car(ids[k]), new Vector3(s.x, s.y, s.z), s.w); c.Complete(.98f, .02f); c.owned = true; } };
        SelfTest.Do["garage_drive"] = () => dyn.GetComponent<GarageMind>().StartCoroutine(GarageMind.DriveTest());
    }
    public static List<Light> GLamps;
    /// The player's cars standing inside.
    public static List<Car> Parked() { return Car.All.Where(c => c && c.owned && c.transform.position.x > GX0 && c.transform.position.x < GX1 && c.transform.position.z > GZ0 && c.transform.position.z < GZ1).ToList(); }
    public static void Tally(int n) { if (tally) tally.text = Lang.T(n + " de 8"); }
}

/// A roller door: the sheet shrinks up into its roll.
public class RollDoor : MonoBehaviour
{
    public GameObject panel; public int no; public bool open; float k; const float H = 3.04f;
    void Awake() { enabled = false; }
    public void Set(bool o, bool now = false)
    {
        if (open == o && !now) return; if (!o && !now) foreach (var c in Physics.OverlapBox(transform.position + new Vector3(0, -1.4f, 0), new Vector3(2.5f, 1.2f, .5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) if (c.GetComponentInParent<Car>() || c.GetComponentInParent<Player>()) { Game.I.Say("O portão não fecha: tem alguma coisa no caminho."); Sfx.Play("error"); return; }
        open = o; if (now) { k = o ? 1 : 0; Shape(); } else { enabled = true; Sfx.At("shutter", transform.position, .8f); StoryBus.Fire("garage_door:" + no, o ? 1 : 0); }
    }
    void Shape() { float h = Mathf.Lerp(H, .1f, k); panel.transform.localScale = new Vector3(panel.transform.localScale.x, h, .05f); panel.transform.localPosition = new Vector3(0, -h / 2, 0); }
    void Update() { k = Mathf.MoveTowards(k, open ? 1 : 0, Time.deltaTime / 1.7f); Shape(); if (k == (open ? 1 : 0)) enabled = false; }
}

/// Doors open by themselves for the player's own car (remote control on the key ring); counts the collection; remembers the doors.
public class GarageMind : MonoBehaviour
{
    List<RollDoor> doors; float t; int last = -1;
    [Serializable] class S { public List<int> open = new List<int>(); }
    public void Init(List<RollDoor> d) { doors = d; SaveGame.Register("homegarage", () => JsonUtility.ToJson(new S { open = doors.Where(x => x.open).Select(x => x.no).ToList() }), s => { var o = string.IsNullOrEmpty(s) ? new S() : JsonUtility.FromJson<S>(s); foreach (var x in doors) x.Set(o.open.Contains(x.no), true); last = -1; }); }
    void Update()
    {
        t -= Time.deltaTime; if (t > 0 || !Game.I || Game.I.title) return; t = .25f; var p = Game.I.player; if (!p) return; var at = p.transform.position; if (Mathf.Abs(at.x + 39) > 40 || Mathf.Abs(at.z - 36) > 40) return;
        if (p.Driving && p.car.owned) { var c = p.car.transform.position; foreach (var d in doors) if (!d.open && Mathf.Abs(c.x - d.transform.position.x) < 3.2f && Mathf.Abs(c.z - d.transform.position.z) < 8) d.Set(true); }
        int n = Buildings.Parked().Count; if (n != last) { if (last >= 0 && n > last) StoryBus.Fire("garage_count", n); if (last >= 0 && last < 8 && n >= 8) { Game.I.Say("Garagem cheia! Oito carros. O Vovô ia chorar de orgulho e de inveja.", Kit.Hex("ffe08a")); StoryBus.Fire("garage_full"); } last = n; Buildings.Tally(n); }
    }
    static void Ok(string what, bool ok, string info) { if (ok) Debug.Log("[world] PASS " + what + " " + info); else Debug.LogError("[world] FAIL " + what + " " + info); }
    /// Check: the longest car drives in from the street and out again, without touching anything on the way in.
    public static System.Collections.IEnumerator DriveTest()
    {
        var p = Game.I.player; if (p.Driving) p.Leave(); var car = Car.Create(PartDB.Car("c20"), new Vector3(-39.7f, .15f, 10.5f), 0); car.Complete(.95f, .02f); car.fuel = 40; car.owned = true; p.auto = true; p.Enter(car); car.ignitionOn = true; car.motor.running = true; car.motor.rpm = 1500; car.autoBox = true; car.gear = 1; yield return new WaitForSeconds(.6f); car.owned = true; float t = 0; Vector2[] way = { new Vector2(-39.7f, 25), new Vector2(-38.2f, 31), new Vector2(-37.26f, 36), new Vector2(-37.26f, 41.4f) }; int w = 0;
        while (t < 45 && w < way.Length) { t += Time.deltaTime; var c = car.transform; var to = new Vector3(way[w].x, c.position.y, way[w].y) - c.position; float want = w == way.Length - 1 ? 1.6f : 3; if (to.magnitude < 1.6f || w == way.Length - 1 && c.position.z > 39) w++; float ang = Vector3.SignedAngle(c.forward, to, Vector3.up), v = car.speed; p.TestInput(v < want ? .6f : 0, v > want + .6f ? .6f : 0, Mathf.Clamp(ang / 22, -1, 1), false); yield return null; }
        Ok("garage: C-20 drives in", w >= way.Length, "t " + t.ToString("F0") + " at " + car.transform.position.ToString("F1") + " doors open " + car.speed.ToString("F1")); p.TestInput(0, 1, 0, false); yield return new WaitForSeconds(1.2f); p.TestInput(0, 0, 0, false); p.Leave();
    }
}
/// Lets cosmetics repaint merged surfaces: remembers which renderers wear a material, by a key.
public static class Restyle
{
    class E { public List<Renderer> r = new List<Renderer>(); public Material m; } static readonly Dictionary<string, E> all = new Dictionary<string, E>();
    public static void Learn(string key, Transform root, Material m) { E e; if (!all.TryGetValue(key, out e)) all[key] = e = new E { m = m }; foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) if (r && r.enabled && r.sharedMaterial == m) e.r.Add(r); }
    public static void Set(string key, Material m) { E e; if (all.TryGetValue(key, out e)) foreach (var r in e.r) if (r) r.sharedMaterial = m ? m : e.m; }
}
/// Makes the bed easy to find: a floating "Zzz" when it is late or Hana is tired, and one reminder per evening.
public class BedCall : MonoBehaviour
{
    TextMesh z; float t; int told = -1;
    public static void On(Transform bed) { var b = bed.gameObject.AddComponent<BedCall>(); b.z = Kit.Text(bed, new Vector3(0, 1.35f, .2f), "Z z z", .26f, Kit.Hex("ffd9ea")); b.z.gameObject.SetActive(false); }
    void Update()
    {
        if (z.gameObject.activeSelf) { z.transform.localPosition = new Vector3(Mathf.Sin(Time.time * .8f) * .08f, 1.35f + Mathf.Sin(Time.time * 1.3f) * .07f, .2f); var c = Game.I.player.cam.transform; z.transform.rotation = Quaternion.LookRotation(z.transform.position - c.position); }
        t -= Time.deltaTime; if (t > 0 || !Game.I || Game.I.title || !Game.I.player) return; t = .5f; var g = Game.I; bool late = g.hour > 20.5f || g.hour < 5 || g.fatigue > 60, near = (g.player.transform.position - transform.position).sqrMagnitude < 200; if (z.gameObject.activeSelf != (late && near)) z.gameObject.SetActive(late && near);
        if (g.hour > 21.5f && told != g.day && !g.Busy) { told = g.day; g.Say("Está tarde. Sua cama fica na casa amarela ao lado da oficina (casinha no mapa, [Tab]).", Kit.Hex("ffd9ea")); }
    }
}
