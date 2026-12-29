using System;
using System.Collections.Generic;
using UnityEngine;

/// Places on the water: Dalva's jetty with the boat hire, the lighthouse island, the sandbank with the bar and the mangrove channel. Only a boat (or a very brave swimmer) gets to the last three.
public static class AguaMapa
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); } static float S(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    public const float Deck = .35f, JX = -198; public static readonly Vector2 Farol = new Vector2(-430, -575), Banco = new Vector2(-262, -500), Mangue = new Vector2(-600, -460);
    public static readonly Vector3 Dalva = new Vector3(-201.1f, Deck, -313.6f), Shore = new Vector3(JX, .55f, -276), FarolCais = new Vector3(-430, .1f, -532), Balcao = new Vector3(-262, .1f, -498.6f);
    /// Small symbols for the maps (read by the map screen).
    public static readonly (string kind, float x, float z)[] AguaDots = { ("pier", JX, -330), ("boat", -205, -334), ("boat", -191, -340), ("lighthouse", -430, -575), ("palm", -278, -497), ("palm", -246, -503), ("house", -262, -500), ("tree", -612, -440), ("tree", -587, -455), ("tree", -613, -478), ("tree", -584, -492), ("rock", -455, -560), ("rock", -405, -590), ("buoy", -250, -420), ("buoy", -340, -455), ("buoy", -480, -440), ("boat", -210, -470), ("boat", -330, -510) };
    public static readonly WorldMap.Mark[] Marks = { Mk("Barcos da Dalva", "directions_boat", JX, -318, "ffd84d", "lancha, jet ski e caiaque a motor"), Mk("Ilha do Farol", "lightbulb", Farol.x, Farol.y, "ff8a7a", "só de barco"), Mk("Bar do Meio", "local_bar", Banco.x, Banco.y, "9be8c8", "só de barco"), Mk("Canal do Mangue", "forest", Mangue.x, Mangue.y, "9bd06a", "só de barco") };
    static WorldMap.Mark Mk(string n, string i, float x, float z, string c, string sub) { return new WorldMap.Mark { name = n, icon = i, p = new Vector3(x, 0, z), c = Kit.Hex(c), sub = sub }; }
    public static void Names(Action<string, string, string, float, float, float> P) { P("dalva", "Barcos da Dalva", "devolva seco, se possível", JX, -322, 34); P("farol", "Ilha do Farol", "quem mora aqui não perde a hora de dormir", Farol.x, Farol.y, 48); P("banco", "Bar do Meio", "no meio do mar, no meio da tarde", Banco.x, Banco.y, 50); P("mangue", "Canal do Mangue", "devagar: tem morador de casca", Mangue.x, Mangue.y, 56); }

    // ---------- the ground of the islands ----------
    public static float Channel(float z) { return -600 + 7 * Mathf.Sin((z + 420) * .07f); }
    /// Height of the islands and of the sea floor around them, -99 where there is none.
    public static float Isle(float x, float z)
    {
        float best = -99, dx = x - Farol.x, dz = z - Farol.y; if (dx * dx + dz * dz < 78 * 78)
        {
            float r = Mathf.Sqrt(dx * dx + dz * dz), a = Mathf.Atan2(dz, dx), e = r - 26 - 4 * Mathf.Sin(3 * a + 1) - 2 * Mathf.Sin(7 * a); best = e < 0 ? Mathf.Lerp(.6f, 4.6f, S(-e / 15)) + (Kit.Noise(x * .16f, z * .16f) - .5f) * .7f * S((r - 10) / 5) : .6f - e * .22f;
        }
        dx = x - Banco.x; dz = z - Banco.y; if (Mathf.Abs(dx) < 100 && Mathf.Abs(dz) < 38)
        { dz += Mathf.Sin(dx * .06f) * 3.2f; float q = Mathf.Sqrt(dx * dx / (34f * 34) + dz * dz / (12f * 12)), d = (q - 1) * 18; best = Mathf.Max(best, q < 1 ? Mathf.Lerp(-.75f, .05f, S((1 - q) * 2.4f)) : -.75f - d * .09f - Mathf.Max(0, d - 12) * .25f); }
        if (x < -550 && x > -650 && z > -514 && z < -406)
        {
            float d = Mathf.Abs(x - Channel(z)), y = d < 20 ? Mathf.Lerp(-2.9f, -.42f + (Kit.Noise(x * .2f, z * .2f) - .5f) * .5f, S((d - 4.8f) / 4.4f)) : -.45f - (d - 20) * .55f, k = S((z + 513) / 14) * S((-407 - z) / 14); best = Mathf.Max(best, Mathf.Lerp(-9, y, k));
        }
        return best;
    }
    static void Ground(Transform p, float x0, float x1, float z0, float z1, float step, bool mud)
    {
        int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step); var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = x0 + i * step, z = z0 + j * step, y = Mathf.Max(-9.2f, Isle(x, z)); v.Add(new Vector3(x, y, z)); n.Add(new Vector3(Mathf.Max(-9.2f, Isle(x - 1, z)) - Mathf.Max(-9.2f, Isle(x + 1, z)), 2, Mathf.Max(-9.2f, Isle(x, z - 1)) - Mathf.Max(-9.2f, Isle(x, z + 1))).normalized); float g = Kit.Noise(x * .23f, z * .23f); c.Add(mud ? new Color32(255, 40, (byte)(200 + 50 * g), 255) : new Color32(255, (byte)(255 * S((2.1f + g - y) / 1.1f)), (byte)(120 * S((g - .5f) * 3)), 255)); }
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int k = j * (nx + 1) + i; if (v[k].y < -8.8f && v[k + 1].y < -8.8f && v[k + nx + 1].y < -8.8f && v[k + nx + 2].y < -8.8f) continue; t.AddRange(new[] { k, k + nx + 1, k + nx + 2, k, k + nx + 2, k + 1 }); }
        var m = Kit.Make(v, t, null, n); m.SetColors(c); var o = Kit.MeshObj(p, m, Land.terra, Vector3.zero, null, null, "terra"); o.AddComponent<MeshCollider>().sharedMesh = m; o.AddComponent<Apart>();
    }

    public static void Plan() { Jetty(); Island(); Bar(); Swamp(); foreach (var id in new[] { "ilhafarol", "bardomeio", "mangue" }) Region.Get(id).sea = 0; Boats.Register(); }

    /// Wooden walkway on posts, lamps, ladders, ropes.
    static void Way(Transform st, float x0, float x1, float z0, float z1, float y, Material wood, Material post, bool posts = true)
    {
        Bits.Bx(st, x0, x1, y - .12f, y, z0, z1, wood, true); Bits.Bx(st, x0 + .06f, x1 - .06f, y - .3f, y - .12f, z0 + .06f, z1 - .06f, post); if (!posts) return; for (float z = z0 + .3f; z <= z1; z += Mathf.Max(2.2f, (z1 - z0 - .6f) / Mathf.Max(1, Mathf.Round((z1 - z0) / 6)))) foreach (float x in new[] { x0 + .14f, x1 - .14f }) { float g = Mathf.Max(-6, Land.Y(x, z)); Kit.Cyl(st, new Vector3(x, (g + y + .5f) / 2, z), .1f, y + .5f - g, post, null, true, 8); }
    }
    /// A ladder out of the water. dir = where you stand afterwards.
    public static void Ladder(Transform st, Vector3 top, float yaw)
    {
        var n = Kit.Node(st, top, "escada", new Vector3(0, yaw, 0)).transform; var m = M("c9d0d4", .6f, .7f); foreach (float x in new[] { -.24f, .24f }) Kit.Cyl(n, new Vector3(x, -.55f, -.14f), .025f, 3.1f, m, null, false, 8); for (int i = 0; i < 7; i++) Kit.Cyl(n, new Vector3(0, -1.95f + i * .36f, -.14f), .018f, .48f, m, new Vector3(0, 0, 90), false, 6);
        var t = Kit.Node(st.parent, top, "escada_uso", new Vector3(0, yaw, 0)); var b = t.AddComponent<BoxCollider>(); b.isTrigger = true; b.center = new Vector3(0, -.5f, -.3f); b.size = new Vector3(.8f, 2.6f, .5f); Simple.On(t, () => Game.I.player.Swimming ? "[E] Subir a escada" : null, p => { p.Teleport(top + Quaternion.Euler(0, yaw, 0) * new Vector3(0, .1f, .7f), yaw); Sfx.Play("splash", .5f); }, 3.6f);
    }
    static void LampPost(Region.Area a, Vector3 p, Material post, string col = "ffd9a0") { Kit.Cyl(a.st, p + Vector3.up * 1.3f, .045f, 2.6f, post, null, false, 8); Kit.Ball(a.st, p + Vector3.up * 2.66f, Vector3.one * .24f, Town.LampMat); Region.Lamp(a, p + new Vector3(.3f, 2.5f, 0), col, 9, 1.2f); }
    static void Tyre(Transform st, Vector3 p, float yaw) { Kit.Torus(st, p, .3f, .1f, M("1d1c20", .2f), new Vector3(90, yaw, 0)); }
    static void Coil(Transform st, Vector3 p) { for (int i = 0; i < 4; i++) Kit.Torus(st, p + Vector3.up * (.03f + i * .05f), .22f - i % 2 * .02f, .026f, M("d9c08a", .1f)); }

    // ---------- the boat hire ----------
    static void Jetty()
    {
        var a = Region.New("trapiche", JX, -318, 40, 330); var st = a.st; Material wood = null, post = null;
        a.Do(() => { wood = Kit.Pbr("wood_floor_deck", 1.7f, Kit.Hex("cdb99a") * 1.25f, .6f, 1, .3f); post = M("5b4632", .1f); Way(st, JX - 1.3f, JX + 1.3f, -346, -283, Deck, wood, post); Way(st, JX - 8, JX + 8, -350, -346, Deck, wood, post); Way(st, -209.5f, JX - 1.3f, -321.5f, -312.5f, Deck, wood, post); var r = new MB(); float g = Land.Y(JX, -280.6f); r.Quad(new Vector3(JX - 1.3f, g + .02f, -280.6f), new Vector3(JX + 1.3f, g + .02f, -280.6f), new Vector3(JX + 1.3f, Deck, -283), new Vector3(JX - 1.3f, Deck, -283), Vector3.up); var m = r.Mesh(); Kit.MeshObj(st, m, wood, Vector3.zero).AddComponent<MeshCollider>().sharedMesh = m; });
        a.Do(() => // Dalva's hut
        {
            var n = Bits.Hut(a, new Vector3(-206, Deck, -317), -90, 6, 4.4f, "BARCOS DA DALVA", "devolva com gasolina e sem peixe dentro", "1a6f9a"); for (int i = 0; i < 4; i++) { var c = new[] { "ff8a3a", "ffd84d", "ff8a3a", "e8447c" }[i]; Kit.Box(n, new Vector3(-2.1f + i * .7f, 1.75f, 1.9f), new Vector3(.42f, .55f, .12f), M(c, .3f), false); Kit.Box(n, new Vector3(-2.1f + i * .7f, 1.75f, 1.83f), new Vector3(.08f, .5f, .02f), M("2b2a30"), false); } // life vests
            Outboard(Kit.Node(n, new Vector3(1.6f, .75f, 1.5f), "motor").transform, 1); Kit.Box(n, new Vector3(1.6f, .72f, 1.5f), new Vector3(.7f, .1f, .12f), post, false); Deco.Prop("plastic_crate_01", n, new Vector3(-2.2f, .16f, .6f), 14); Coil(n, new Vector3(-1.2f, .16f, .7f)); Coil(st, new Vector3(-199.9f, Deck, -320.8f)); Deco.Prop("Barrel_01", st, new Vector3(-208.7f, Deck, -313.3f), 30);
        });
        a.Do(() => { foreach (var q in new[] { new Vector2(JX - 1.1f, -297), new Vector2(JX + 1.1f, -311), new Vector2(JX - 1.1f, -331), new Vector2(JX + 7.7f, -346.4f), new Vector2(JX - 7.7f, -346.4f) }) LampPost(a, new Vector3(q.x, Deck, q.y), post); for (int i = 0; i < 6; i++) { Tyre(st, new Vector3(JX + 1.4f, -.1f, -325 - i * 3.4f), 90); if (i != 0) Tyre(st, new Vector3(JX - 1.4f, -.1f, -325 - i * 3.4f), 90); } Ladder(st, new Vector3(JX, Deck, -350.05f), 0); Ladder(st, new Vector3(JX + 1.35f, Deck, -318), -90); Buildings.Sign(Kit.Node(st, new Vector3(JX, Deck, -283.2f), "placa", new Vector3(0, 180, 0)).transform, -1.25f, 1.25f, 2.3f, 2.85f, 0, "BARCOS DA DALVA", "1a6f9a", "fff6df", "alugo, conserto, dou bronca"); foreach (float x in new[] { -1.2f, 1.2f }) Kit.Cyl(st, new Vector3(JX + x, Deck + 1.4f, -283.2f), .06f, 2.8f, post, null, true, 8); });
        a.Do(() => { var b = Kit.Node(a.dyn, new Vector3(-190.6f, Land.Sea, -322), "pesqueiro", new Vector3(0, 172, 0)); BoatShapes.Trawler(b.transform, "2f8f83", "f4e6c0", "FÉ EM PEÇA"); b.AddComponent<BoatFloat>().Set(.16f, 1.6f); var c = b.AddComponent<BoxCollider>(); c.center = new Vector3(0, .5f, 0); c.size = new Vector3(2.5f, 1.9f, 8); });
        a.Do(() => { Npc.Place("ped10", a.dyn, Dalva, 90, Pose.HandsOnHips, "dalva"); Npc.Place("ped01", a.dyn, new Vector3(JX - 5.6f, Deck, -348.4f), 170, Pose.Think, "lia"); });
        var pr = Region.New("gentepraia", -270, -284, 52, 150); pr.Do(() => { Npc.Place("ped08", pr.dyn, Land.P(-316.5f, -283, .02f), 200, Pose.HandsOnHips, "mirela"); Npc.Place("ped04", pr.dyn, Land.P(-236, -284, .02f), 150, Pose.Point, "zeca"); Npc.Place("ped11", pr.dyn, Land.P(-223.5f, -286, .02f), 90, Pose.Idle, "tati"); });
        SelfTest.Do["at_dalva"] = () => Game.I.player.Teleport(new Vector3(JX, Deck + .1f, -313), -100);
    }
    /// An outboard motor hanging on a board: cowl, leg, propeller.
    public static void Outboard(Transform t, float s, string col = "2b2f36")
    {
        t.localScale = Vector3.one * s; var c = M(col, .55f, .2f); var g = M("8f979c", .5f, .5f); Kit.Ball(t, new Vector3(0, .36f, -.12f), new Vector3(.34f, .42f, .52f), c); Kit.Box(t, new Vector3(0, .22f, -.12f), new Vector3(.3f, .12f, .46f), c, false); Kit.Box(t, new Vector3(0, .345f, -.12f), new Vector3(.345f, .035f, .5f), M("ff8a3a", .5f), false); Kit.Box(t, new Vector3(0, -.12f, -.16f), new Vector3(.1f, .62f, .2f), g, false); Kit.Box(t, new Vector3(0, .02f, .02f), new Vector3(.22f, .24f, .08f), g, false); Kit.Box(t, new Vector3(0, -.44f, -.24f), new Vector3(.26f, .02f, .34f), g, false); Kit.Ball(t, new Vector3(0, -.56f, -.18f), new Vector3(.13f, .13f, .42f), g); Kit.Box(t, new Vector3(0, -.68f, -.16f), new Vector3(.02f, .16f, .16f), g, false);
        var h = Kit.Node(t, new Vector3(0, -.56f, -.42f), "helice").transform; for (int i = 0; i < 3; i++) Kit.Box(h, Quaternion.Euler(0, 0, i * 120) * new Vector3(0, .09f, 0), new Vector3(.07f, .16f, .015f), M("c79a3c", .7f, .8f), false, new Vector3(0, 28, i * 120)); Kit.Cyl(t, new Vector3(0, .24f, .32f), .02f, .42f, M("1d1c20", .3f), new Vector3(82, 0, 0), false, 8);
    }

    /// Radio on a post: nobody stays behind on an island.
    static void Radio(Region.Area a, Vector3 p, float yaw)
    {
        var n = Kit.Node(a.st, p, "radio", new Vector3(0, yaw, 0)).transform; Kit.Cyl(n, new Vector3(0, .6f, 0), .05f, 1.4f, M("5b4632"), null, true, 8); Kit.Box(n, new Vector3(0, 1.35f, -.03f), new Vector3(.34f, .26f, .16f), M("ff8a3a", .4f), false); Kit.Box(n, new Vector3(-.06f, 1.37f, -.115f), new Vector3(.14f, .14f, .01f), M("17151a"), false); Kit.Cyl(n, new Vector3(.12f, 1.7f, 0), .008f, .5f, M("17151a"), null, false, 6);
        var t = Kit.Node(a.dyn, p + Vector3.up * 1.3f, "radio_uso"); var b = t.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(.6f, .6f, .6f); Simple.On(t, () => "[E] Rádio: pedir carona de volta ao trapiche  " + Game.Brl(40), _ => Boats.Lift(), 3);
    }

    // ---------- the lighthouse ----------
    public static readonly Vector3 LampAt = new Vector3(Farol.x, 4.6f + 15.4f, Farol.y); public static Transform Beam;
    static void Island()
    {
        var a = Region.New("ilhafarol", Farol.x, Farol.y, 40, 460); var st = a.st; float X = Farol.x, Z = Farol.y; a.Do(() => Ground(st, X - 78, X + 78, Z - 76, Z + 76, 2.6f, false));
        a.Do(() => // tower
        {
            var n = Kit.Node(st, new Vector3(X, 4.5f, Z), "farol").transform; var w = M("f4f2ea", .25f); var r = M("d23c2e", .3f); var d = M("2b2f36", .4f, .3f); Kit.Cyl(n, new Vector3(0, .3f, 0), 3.3f, .9f, Buildings.Concrete, null, false, 24); for (int i = 0; i < 6; i++) Kit.Cone(n, new Vector3(0, .7f + 1.15f + i * 2.3f, 0), 2.35f - i * .17f, 2.35f - (i + 1) * .17f, 2.3f, i % 2 == 0 ? w : r, null, 28); Kit.Cyl(n, new Vector3(0, 14.62f, 0), 2.0f, .2f, d, null, false, 24);
            for (int i = 0; i < 16; i++) { float q = i * Mathf.PI / 8; Kit.Cyl(n, new Vector3(Mathf.Cos(q) * 1.9f, 15.2f, Mathf.Sin(q) * 1.9f), .025f, 1, d, null, false, 6); } foreach (float y in new[] { 15.3f, 15.7f }) Kit.Torus(n, new Vector3(0, y, 0), 1.9f, .03f, d); Kit.Cyl(n, new Vector3(0, 15.6f, 0), 1.02f, 1.8f, Kit.Glass(new Color(.75f, .9f, 1, .28f)), null, false, 16); for (int i = 0; i < 8; i++) { float q = i * Mathf.PI / 4; Kit.Cyl(n, new Vector3(Mathf.Cos(q) * 1.04f, 15.6f, Mathf.Sin(q) * 1.04f), .03f, 1.8f, d, null, false, 6); } Kit.Cone(n, new Vector3(0, 16.95f, 0), 1.35f, .12f, .95f, r, null, 20); Kit.Ball(n, new Vector3(0, 17.5f, 0), Vector3.one * .26f, d); Kit.Cyl(n, new Vector3(0, 14.92f, 0), .12f, .44f, d); Kit.Ball(n, new Vector3(0, 15.5f, 0), new Vector3(.62f, .8f, .62f), Kit.Glow(Kit.Hex("ffe9b0"), 2.2f));
            for (int i = 0; i < 4; i++) { float q = i * 95 * Mathf.Deg2Rad, y = 3.4f + i * 2.9f, R = 2.34f - y * .074f; Kit.Box(n, new Vector3(Mathf.Sin(q) * R, y, Mathf.Cos(q) * R), new Vector3(.5f, .8f, .16f), d, false, new Vector3(0, i * 95, 0)); } Kit.Box(n, new Vector3(0, 1.75f, 2.26f), new Vector3(1.05f, 2.1f, .14f), M("2f6fb0", .3f), false, new Vector3(-4, 0, 0)); Kit.Ball(n, new Vector3(.36f, 1.7f, 2.34f), Vector3.one * .07f, M("c79a3c", .7f, .8f));
            var c = Kit.Node(n, new Vector3(0, 8, 0), "col").AddComponent<CapsuleCollider>(); c.radius = 2.3f; c.height = 20; var bz = Kit.Node(n, new Vector3(2.9f, 1.2f, 1.2f), "buzina", new Vector3(0, 66, 0)).transform; Kit.Cyl(bz, new Vector3(0, -.3f, 0), .05f, 1.4f, d, null, false, 8); Kit.Cone(bz, new Vector3(0, .5f, .3f), .1f, .42f, .9f, r, new Vector3(90, 0, 0), 20); Kit.Box(bz, new Vector3(0, .5f, -.25f), new Vector3(.36f, .36f, .34f), d, false);
        });
        a.Do(() => // keeper's house, washing, vegetables, a radio
        {
            var n = Kit.Node(st, new Vector3(X + 8.5f, Isle(X + 8.5f, Z + 3), Z + 3), "casafarol", new Vector3(0, 180, 0)).transform; var w = M("f4e6c0", .2f); Bits.Bx(n, -2.6f, 2.6f, -.6f, .12f, -2.2f, 2.2f, Buildings.Concrete, true); Bits.Bx(n, -2.4f, 2.4f, .1f, 2.7f, -1.5f, 2, w, true); foreach (int s in new[] { -1, 1 }) Kit.Box(n, new Vector3(0, 3.15f, .25f + s * 1.12f), new Vector3(5.4f, .1f, 2.6f), Buildings.RoofTile, false, new Vector3(s * 24, 0, 0)); foreach (float x in new[] { -2.4f, 2.4f }) { var g = new MB(); g.Tri(new Vector3(x, 2.68f, -1.5f), new Vector3(x, 2.68f, 2), new Vector3(x, 3.5f, .25f), new Vector3(x, 0, 0)); Kit.MeshObj(n, g.Mesh(), w, Vector3.zero); }
            Kit.Box(n, new Vector3(-.9f, 1.15f, -1.52f), new Vector3(.95f, 2.05f, .08f), M("2f8f83", .3f), false); Kit.Box(n, new Vector3(1, 1.5f, -1.52f), new Vector3(1.1f, .95f, .08f), M("27343c", .88f, .1f), false); Kit.Box(n, new Vector3(1, .98f, -1.62f), new Vector3(1.3f, .12f, .26f), M("a8693c"), false); Deco.Put("pot_bou", n, new Vector3(2.2f, .12f, -1.9f)); Town.Bench(n, new Vector3(-2.0f, .12f, -1.95f), 180); Deco.Prop("boombox", n, new Vector3(.8f, 1.04f, -1.62f), 180, .5f); Deco.Put("clothesline", st, Land.P(X + 13.5f, Z - 6), 40);
        });
        a.Do(() => { var wood = Kit.Pbr("wood_floor_deck", 1.7f, Kit.Hex("cdb99a") * 1.25f, .6f, 1, .3f); var post = M("5b4632", .1f); Way(st, X - 1.1f, X + 1.1f, Z + 28, Z + 44, .1f, wood, post); LampPost(a, new Vector3(X - .9f, .1f, Z + 43.6f), post, "ffb27a"); Radio(a, Land.P(X + 2.6f, Z + 24), 0); Ladder(st, new Vector3(X, .1f, Z + 44.05f), 180); for (int i = 0; i < 5; i++) Tyre(st, new Vector3(X + 1.2f, -.35f, Z + 32 + i * 2.8f), 90); for (int i = 0; i < 9; i++) { float z = Z + 27 - i * 2.4f, y = Isle(X, z); Bits.Bx(st, X - .7f, X + .7f, y - .25f, y + .1f, z - .8f, z + .8f, Buildings.Concrete, true); } });
        a.Do(() => { for (int i = 0; i < 26; i++) { float q = i * .74f + Town.R(0, .3f), r = 29 + Town.R(-2, 8); if (Mathf.Abs(Mathf.DeltaAngle(q * Mathf.Rad2Deg, 90)) < 20) continue; float x = X + Mathf.Cos(q) * r, z = Z + Mathf.Sin(q) * r; Bits.Rock(st, new Vector3(x, Mathf.Max(Land.Y(x, z), -1.7f), z), Town.R(1.6f, 4.6f)); } for (int i = 0; i < 9; i++) { float q = 2.4f + i * .47f, r = Town.R(13, 19); if (Mathf.Abs(Mathf.DeltaAngle(q * Mathf.Rad2Deg, 90)) < 16) continue; Town.Palm(st, Land.P(X + Mathf.Cos(q) * r, Z + Mathf.Sin(q) * r), Town.R(5, 8)); } for (int i = 0; i < 12; i++) Deco.Put("bush", st, Land.P(X + Mathf.Cos(i * 1.9f) * Town.R(7, 20), Z + Mathf.Sin(i * 1.9f) * Town.R(9, 19)), i * 50, Town.R(.7f, 1.2f)); });
        a.Do(() => { var b = Kit.Node(a.dyn, LampAt, "feixe").transform; Beam = b; var mb = new MB(); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 3; k++) { var u = Quaternion.Euler(0, 0, k * 60) * Vector3.right; Vector3 f = Vector3.forward * s; int v0 = mb.v.Count; mb.Quad(f * .8f - u * .35f, f * .8f + u * .35f, f * 95 + u * 8, f * 95 - u * 8, Vector3.up, new Vector2(.12f, .5f), new Vector2(.88f, .5f), new Vector2(.88f, .5f), new Vector2(.12f, .5f)); for (int i = 0; i < 4; i++) mb.c.Add(new Color32(255, 226, 160, (byte)(i < 2 ? 70 : 0))); } var g = Kit.MeshObj(b, mb.Mesh(), FarolBeam.Mat, Vector3.zero, null, null, "luz"); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.gameObject.AddComponent<FarolBeam>(); });
        a.Do(() => Npc.Place("ped06", a.dyn, new Vector3(X + 3.4f, Isle(X + 3.4f, Z + 9), Z + 9), 0, Pose.HandsBehind, "ondino")); SelfTest.Do["at_farol"] = () => Game.I.player.Teleport(new Vector3(X, .2f, Z + 40), 180);
    }

    // ---------- the bar on the sandbank ----------
    static void Bar()
    {
        var a = Region.New("bardomeio", Banco.x, Banco.y, 36, 330); var st = a.st; float X = Banco.x, Z = Banco.y; a.Do(() => Ground(st, X - 98, X + 98, Z - 38, Z + 38, 2.8f, false));
        a.Do(() =>
        {
            var n = Bits.Hut(a, new Vector3(X, .1f, Z + .6f), 180, 6.4f, 4.4f, "BAR DO MEIO", "aberto quando a maré deixa", "2f8f83"); Buildings.Sell(Buildings.Plate(n, new Vector3(1.4f, 1.16f, -1.5f), "pastel"), "Bolinho de siri", 24, 40, 6, "Bebel", null, "Siri fresco. Ele estava andando agora há pouco.", "Bota limão. No mar, tudo se resolve com limão."); Buildings.Sell(Buildings.Plate(n, new Vector3(-1.2f, 1.16f, -1.5f), "copo_suco"), "Suco de caju", 11, 12, 16, "Bebel", null, "Sem canudo, com sombrinha."); foreach (float x in new[] { -2.1f, -.6f, .9f, 2.3f }) { Kit.Cyl(n, new Vector3(x, .42f, -2.7f), .19f, .08f, M("a8693c", .3f), null, true, 14); Kit.Cyl(n, new Vector3(x, .0f, -2.7f), .04f, .8f, M("5b4632")); }
            Deco.Fairy(st, new Vector3(X - 9, 2.6f, Z + 3), new Vector3(X - 3, 2.6f, Z + 2.5f), .4f, 8, "ffe08a", "ff9f6b", "9be8c8"); Deco.Bunting(st, new Vector3(X + 3, 2.6f, Z + 2.5f), new Vector3(X + 10, 2.6f, Z + 1), .4f, .5f, "e8447c", "ffd84d", "2f8f83"); foreach (float x in new[] { -9f, 10 }) Kit.Cyl(st, new Vector3(X + x, 1.3f, Z + (x < 0 ? 3 : 1)), .05f, 2.8f, M("5b4632"), null, true, 8);
        });
        a.Do(() => { foreach (var q in new[] { new Vector3(-14, 2, 0), new Vector3(-20, -2.4f, 0), new Vector3(13, -3, 0), new Vector3(20, 1.4f, 0) }) Bits.Umbrella(st, Land.P(X + q.x, Z + q.y), q.x < 0 ? "2f8f83" : "e0701f", "f7f3e8"); Radio(a, Land.P(X - 6, Z + 6.6f), 180); Town.Palm(st, Land.P(X - 16, Z + 3), 6.5f); Town.Palm(st, Land.P(X + 16, Z - 3), 7.5f); Town.Palm(st, Land.P(X + 18, Z + 2.4f), 5.6f); foreach (var q in new[] { new Vector2(-9, 9.6f), new Vector2(9, 9.4f) }) { Kit.Cyl(st, new Vector3(X + q.x, -.6f, Z + q.y), .09f, 2.4f, M("5b4632"), null, true, 8); Kit.Torus(st, new Vector3(X + q.x, .1f, Z + q.y), .13f, .03f, M("d9c08a")); } });
        a.Do(() => { Npc.Place("ped05", a.dyn, new Vector3(X - 1.6f, .27f, Z + 4.1f), 0, Pose.Wave, "bebel"); Npc.Place("ped09", a.dyn, new Vector3(X + 6.4f, Isle(X + 6.4f, Z + 5) + .02f, Z + 5), 20, Pose.ArmsCrossed, "duarte"); }); SelfTest.Do["at_banco"] = () => Game.I.player.Teleport(Land.P(X, Z + 8, .2f), 180);
    }

    // ---------- the mangrove ----------
    static void Tree(Transform st, Vector3 p, float h, int seed)
    {
        var n = Kit.Node(st, p, "mangue", new Vector3(0, seed * 47, 0)).transform; var m = M("6a5a48", .1f); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + seed * .3f, r = Town.R(.7f, 1.35f); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Kit.Pipe(n, new[] { o * r + Vector3.down * .7f, o * r * .86f + Vector3.up * .35f, o * r * .4f + Vector3.up * (.9f + .1f * (i % 3)), Vector3.up * (1.25f + .12f * i) }, .05f, m, 5); }
        Kit.Pipe(n, new[] { Vector3.up * 1.1f, new Vector3(.1f, h * .6f, .05f), new Vector3(-.12f, h, .1f) }, .11f, m, 6); Deco.Put("bush", n, new Vector3(0, h - .7f, 0), seed * 31, Town.R(1.9f, 2.6f)); Deco.Put("bush", n, new Vector3(.8f, h - 1.1f, .5f), seed * 73, Town.R(1.3f, 1.8f));
    }
    static void Swamp()
    {
        var a = Region.New("mangue", Mangue.x, Mangue.y, 46, 260); var st = a.st; a.Do(() => Ground(st, -648, -552, -514, -406, 2.6f, true));
        for (int k = 0; k < 6; k++) { int i0 = k; a.Do(() => { for (int i = i0 * 7; i < i0 * 7 + 7; i++) { float z = -421 - i * 1.95f, s = i % 2 == 0 ? 1 : -1, d = 8.6f + Town.R(0, 9), x = Channel(z) + s * d; Tree(st, Land.P(x, z), Town.R(2.7f, 4.2f), i); if (d < 11) { var c = Kit.Node(st, Land.P(x, z, 1), "col").AddComponent<CapsuleCollider>(); c.radius = .45f; c.height = 3; } } }); }
        a.Do(() => // the smugglers' hut and what is left in it
        {
            float z = -468, x = Channel(z) + 13; var n = Kit.Node(st, new Vector3(x, -.05f, z), "palafita", new Vector3(0, -90, 0)).transform; var wood = Kit.Pbr("wooden_planks", 1.4f, Kit.Hex("9a8a72") * 1.1f, .3f); var post = M("4a3b2c", .1f); foreach (float px in new[] { -2f, 2 }) foreach (float pz in new[] { -1.6f, 1.6f }) Kit.Cyl(n, new Vector3(px, .7f, pz), .1f, 4.4f, post, null, true, 8); Bits.Bx(n, -2.3f, 2.3f, .1f, .22f, -3.4f, 1.9f, wood, true); Bits.Bx(n, -2.2f, 2.2f, .22f, 2.3f, 1.7f, 1.8f, wood, true); foreach (float px in new[] { -2.2f, 2.1f }) Bits.Bx(n, px, px + .1f, .22f, 2.3f, -1.6f, 1.8f, wood, true); Kit.Box(n, new Vector3(0, 2.75f, 0), new Vector3(5.2f, .08f, 4.6f), Buildings.Zinc, false, new Vector3(-8, 0, 0)); Way(st, x - 7.8f, x - 3.2f, z - .8f, z + .8f, .1f, wood, post); Radio(a, new Vector3(x - 3.7f, .1f, z + .55f), 90);
            Kit.Box(n, new Vector3(1.4f, .5f, 1.1f), new Vector3(.8f, .5f, .5f), wood, true); Deco.Prop("wooden_crate_02", n, new Vector3(-1.4f, .22f, .9f), 12); Deco.Prop("can_rusted", n, new Vector3(-1.3f, .8f, .8f), 40);
            var b = Kit.Node(a.dyn, n.TransformPoint(new Vector3(1.4f, .85f, 1.1f)), "bau"); var bc = b.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(.9f, .5f, .9f); Simple.On(b, () => Story.Has("ag_bau") ? null : "[E] Abrir o caixote da palafita", p => { if (Story.Has("ag_bau")) return; Story.Set("ag_bau"); Sfx.Play("open"); Game.I.Earn(Dif.Pay(450), "Caixote da palafita"); Story.Note("ag_palafita"); Game.I.Say("Notas velhas dentro de um pote de maionese, e um bilhete.", UI.Cream); }, 3);
        });
        a.Do(() => { for (int i = 0; i < 9; i++) { float z = -428 - i * 8.3f, x = Channel(z) + (i % 2 == 0 ? 1 : -1) * Town.R(8.2f, 10); var g = Kit.Node(a.dyn, Land.P(x, z, .06f), "caranguejo"); var m = M(i % 3 == 0 ? "3f7fb0" : "d2562a", .5f); Kit.Ball(g.transform, new Vector3(0, .07f, 0), new Vector3(.24f, .11f, .18f), m); foreach (int s in new[] { -1, 1 }) { Kit.Ball(g.transform, new Vector3(s * .15f, .08f, .11f), new Vector3(.1f, .07f, .12f), m); for (int k = 0; k < 3; k++) Kit.Box(g.transform, new Vector3(s * .16f, .04f, -.07f + k * .06f), new Vector3(.12f, .015f, .015f), m, false, new Vector3(0, 0, s * -30)); Kit.Ball(g.transform, new Vector3(s * .04f, .15f, .07f), Vector3.one * .03f, M("17151a")); } g.AddComponent<Crab>(); } }); SelfTest.Do["at_mangue"] = () => Game.I.player.Teleport(new Vector3(Channel(-468) + 8.4f, .3f, -468), 90);
    }
}
/// The turning light. At night only; Angle is also what the boat mission steers by.
public class FarolBeam : MonoBehaviour
{
    static Material mat; public static Material Mat { get { if (mat) return mat; mat = new Material(Kit.Sh("Particle")); mat.mainTexture = Kit.Tex("feixe", 32, 4, (u, v) => new Color(1, 1, 1, Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2)), false); mat.SetFloat("_Dst", 1); return mat; } }
    public static float Angle { get { return Time.time * 26 % 360; } } public static bool Night { get { var h = Game.I.hour; return h > 18.1f || h < 5.8f; } } GameObject luz; void Start() { luz = transform.GetChild(0).gameObject; } void Update() { if (!Game.I) return; bool n = Night; if (luz.activeSelf != n) luz.SetActive(n); if (n) transform.rotation = Quaternion.Euler(1.5f, Angle, 0); }
    /// Is this point lit by one of the two beams right now?
    public static bool Lit(Vector3 p, float half = 13) { var d = p - AguaMapa.LampAt; float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; return Mathf.Abs(Mathf.DeltaAngle(a, Angle)) < half || Mathf.Abs(Mathf.DeltaAngle(a, Angle + 180)) < half; }
}
/// Runs sideways and digs itself in when somebody comes close.
public class Crab : MonoBehaviour { Vector3 home; void Start() { home = transform.position; } void Update() { var p = Game.I && Game.I.player ? Game.I.player.transform.position : home; if ((p - home).sqrMagnitude > 2500) return; bool near = (p - home).sqrMagnitude < 49; var q = transform.position; q.x = home.x + Mathf.Sin(Time.time * .9f + home.z) * .35f; q.y = Mathf.MoveTowards(q.y, home.y - (near ? .3f : 0), Time.deltaTime * .5f); transform.position = q; } }
