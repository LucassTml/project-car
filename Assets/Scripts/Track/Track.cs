using System.Collections.Generic;
using UnityEngine;

/// "Autódromo Tanaka-Interlaguinhos": circuit, pits, paddock, drift pad. Races live in Race.cs. Everything stands on flat land at y = 0.
public static class Track
{
    static Transform Fun(Transform p, string m, Vector3 at, float yaw = 0, bool col = false, float scale = 1) { return Casino.Fun(p, "t_" + m, at, yaw, col, scale); }
    public static readonly Vector3 Office = new Vector3(285, 0, -40.8f), Pad = new Vector3(230, 0, 140); public static Material[] Lights = new Material[5], Tree = new Material[8]; public static TextMesh Board; static Material white, red, yellow;

    public static void Build(Transform root)
    {
        var sw_ = System.Diagnostics.Stopwatch.StartNew(); Build_(root); Debug.Log("[fun] build Track " + sw_.ElapsedMilliseconds + " ms");
    }
    static void Build_(Transform root)
    {
        TrackMap.Init(); Shells.Clear(); var n = Kit.Node(root, Vector3.zero, "Autodromo").transform; Transform g = Kit.Node(n, Vector3.zero, "ground").transform, s = Kit.Node(n, Vector3.zero, "static").transform, d = Kit.Node(n, Vector3.zero, "moving").transform; white = Kit.Mat(Kit.Hex("ece8dc"), .3f, 0, null, .2f); red = Kit.Mat(Kit.Hex("c0262c"), .4f, 0, null, .15f); yellow = Kit.Mat(Kit.Hex("e8b820"), .35f, 0, null, .15f);
        Surface(g); Barriers(s); Main(s, d); Paddock(s, d); Nature(s); PadArea(g, s);
        Town.Merge(g, 100); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Town.Merge(s, 80); var near = Near.On(n.gameObject, new Vector3(350, 0, 65), 330, s.gameObject, d.gameObject); var race = n.gameObject.AddComponent<Race>(); race.near = near;
    }

    // ---------- road ----------
    static void Ribbon(Transform t, Material m, float y, System.Func<int, Vector2?> off, int step = 1)
    {
        int n = TrackMap.n; MB b = null; int c = 0; System.Action Flush = () => { if (b != null && b.t.Count > 0) Kit.MeshObj(t, b.Mesh(), m, Vector3.zero, null, null, "ribbon"); b = null; c = 0; };
        for (int i = 0; i < n; i += step) { var o = off(i); if (o == null) continue; int j = TrackMap.W(i + step); var q = off(j) ?? o; if (b == null) b = new MB(); Vector3 u = Vector3.up * y; b.Quad(TrackMap.p[i] + TrackMap.r[i] * o.Value.x + u, TrackMap.p[i] + TrackMap.r[i] * o.Value.y + u, TrackMap.p[j] + TrackMap.r[j] * q.Value.y + u, TrackMap.p[j] + TrackMap.r[j] * q.Value.x + u, Vector3.up); if (++c > 40) Flush(); } Flush();
    }
    static void Slab(Transform t, float x0, float x1, float z0, float z1, float y, Material m) { Kit.Card(t, new Vector3((x0 + x1) / 2, y, (z0 + z1) / 2), new Vector2(x1 - x0, z1 - z0), m, new Vector3(90, 0, 0), "slab"); }
    static void Surface(Transform g)
    {
        var road = Kit.Pbr("asphalt_track", 5, Kit.Hex("c8c8cc"), .9f); var lane = Kit.Pbr("asphalt_02", 5, Kit.Hex("d8d4cc"), .8f); var gravel = Kit.Pbr("park_dirt", 3, Kit.Hex("e8d2a4") * 1.15f, .4f, 1, .5f); var kk = TrackMap.k; const float H = TrackMap.HW; System.Func<int, float> K = i => { float a = 0; for (int q = -5; q <= 5; q++) a += kk[TrackMap.W(i + q)]; return a / 11; };
        Slab(g, 205, 223, 65.5f, 74.5f, .012f, lane); Slab(g, 213, 223, -44, 100, .012f, lane); Slab(g, 212, 505, -68, -25, .012f, lane); // access road, paddock and pit lane
        Ribbon(g, gravel, .017f, i => { float c = K(i); if (Mathf.Abs(c) < 1 / 48f) return null; return c > 0 ? new Vector2(-H - 9.2f, -H - .8f) : new Vector2(H + .8f, H + 9.2f); });
        Ribbon(g, road, .024f, i => new Vector2(-H, H)); Ribbon(g, white, .030f, i => new Vector2(-H + .12f, -H + .30f)); Ribbon(g, white, .030f, i => new Vector2(H - .30f, H - .12f));
        for (int side = -1; side <= 1; side += 2) for (int col = 0; col < 2; col++) { int sd = side, cl = col; Ribbon(g, col == 0 ? red : white, .042f, i => { float c = K(i); if (Mathf.Abs(c) < 1 / 95f || i / 1 % 2 != cl) return null; return sd > 0 ? new Vector2(H - .05f, H + .95f) : new Vector2(-H - .95f, -H + .05f); }); }
        var rub = new Material(Kit.Sh("Glass")) { color = new Color(.02f, .02f, .025f, .34f) }; rub.SetFloat("_Glossiness", 0); Ribbon(g, rub, .036f, i => new Vector2(TrackMap.line[i] - 1.5f, TrackMap.line[i] + 1.5f)); // rubbered-in line
        // start line and grid
        for (int a = 0; a < 22; a++) for (int b = 0; b < 3; b++) if ((a + b) % 2 == 0) Slab(g, 340 + b * .5f, 340.5f + b * .5f, -25.4f + a * .49f, -24.9f + a * .49f, .042f, white); for (int i = 0; i < 8; i++) { float x = 334 - i * 8, z = i % 2 == 0 ? -17.6f : -22.4f; Slab(g, x, x + .14f, z - 1.2f, z + 1.2f, .042f, white); foreach (int q in new[] { -1, 1 }) Slab(g, x - 2.2f, x + .1f, z + q * 1.2f - .06f, z + q * 1.2f + .06f, .042f, white); }
        // drag strip marks: 201 m
        foreach (float x in new[] { 262f, 463f }) Slab(g, x, x + .35f, -25.3f, -14.7f, .042f, yellow); Slab(g, 262, 463, -20.05f, -19.95f, .042f, yellow); Kit.Text(g, new Vector3(258.5f, .047f, -20), "ARRANCADA 201 m", 1.1f, new Color(.95f, .85f, .4f), new Vector3(90, 90, 0));
        // pit lane paint
        Slab(g, 262, 490, -31.1f, -30.9f, .02f, white); Slab(g, 262, 490, -37.1f, -36.9f, .02f, yellow); for (int i = 0; i < 10; i++) Slab(g, 300 + i * 6, 300.12f + i * 6, -41.6f, -37, .021f, white); Kit.Text(g, new Vector3(270, .025f, -34), "BOXES  60", 1.5f, white.color, new Vector3(90, 90, 0)); for (int i = 0; i < 16; i++) Slab(g, 226 + i * 3.2f, 226.1f + i * 3.2f, -66, -60.5f, .02f, white);
    }
    /// Is this spot clear of every other stretch of road?
    static bool Clear(Vector3 q, int i, float dist) { for (int j = 0; j < TrackMap.n; j += 2) { int e = Mathf.Abs(j - i); e = Mathf.Min(e, TrackMap.n - e); if (e * TrackMap.ds < dist * 1.7f) continue; if ((TrackMap.p[j] - q).sqrMagnitude < dist * dist) return false; } return true; }
    static void Barriers(Transform s)
    {
        var rail = Kit.Mat(Kit.Hex("c4c9d0"), .6f, .75f, null, .2f); var post = Kit.Mat(Kit.Hex("6a6e76"), .4f, .5f); const float D = TrackMap.HW + 10.2f; int st = 4, n = TrackMap.n; var bt = Kit.TexMat(Tex(), .3f, null, new Color(.8f, .8f, .8f)); int ad = 0;
        for (int side = -1; side <= 1; side += 2) for (int i = 0; i < n - st; i += st)
            {
                int j = i + st; Vector3 a = TrackMap.p[i] + TrackMap.r[i] * D * side, b = TrackMap.p[j] + TrackMap.r[j] * D * side; if (!Clear(a, i, D - .3f) || !Clear(b, j, D - .3f) || (side > 0 && a.z < -22 && a.x > 236 && a.x < 512)) continue; var m = (a + b) / 2; var v = b - a; float len = v.magnitude; if (len < .8f) continue; float yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; var o = Kit.Node(s, m, "rail", new Vector3(0, yaw, 0)).transform;
                foreach (float y in new[] { .52f, .82f }) { Kit.Box(o, new Vector3(0, y, 0), new Vector3(.04f, .11f, len + .05f), rail, false); Kit.Box(o, new Vector3(0, y + .075f, 0), new Vector3(.07f, .05f, len + .05f), rail, false); } Kit.Box(o, new Vector3(side * .08f, .45f, 0), new Vector3(.1f, .95f, .12f), post, false); var c = o.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(side * .1f, .7f, 0); c.size = new Vector3(.4f, 1.4f, len + .2f);
                float k = 0; for (int q = -6; q <= 6; q++) k += TrackMap.k[TrackMap.W(i + q)]; k /= 13; if (Mathf.Abs(k) > 1 / 46f && k * side < 0 && len > 3) for (float q = -len / 2 + 2; q < len / 2; q += 4) { var tw = Fun(s, "tyrewall", o.TransformPoint(new Vector3(-side * .75f, 0, Mathf.Min(q, len / 2 - 1.5f))), yaw + (side > 0 ? -90 : 90)).gameObject.AddComponent<BoxCollider>(); tw.center = new Vector3(0, .45f, 0); tw.size = new Vector3(4, .9f, .7f); }
                else if (i / st % 3 == 0 && len > 5) { int w = ad++ % 12; var e = Kit.Node(s, o.TransformPoint(new Vector3(-side * .12f, .72f, 0)), "ad", new Vector3(0, yaw + (side > 0 ? 90 : -90), 0)).transform; Quad(e, bt, w, 6.6f, 1.1f); Quad(Kit.Node(e, new Vector3(0, 0, .06f), "b", new Vector3(0, 180, 0)).transform, bt, (w + 5) % 12, 6.6f, 1.1f); Kit.Box(e, new Vector3(0, 0, .03f), new Vector3(6.7f, 1.16f, .04f), post, false); foreach (float px in new[] { -2.4f, 2.4f }) Kit.Box(e, new Vector3(px, -.45f, .03f), new Vector3(.1f, .8f, .036f), post, false); /* legs */ }
            }
        // pit wall
        for (int i = 0; i < 48; i++) Kit.Box(s, new Vector3(277 + i * 4, .5f, -28.6f), new Vector3(4, 1, .35f), i % 2 == 0 ? white : red); Kit.Box(s, new Vector3(372.5f, 1.35f, -28.6f), new Vector3(190, .05f, .06f), rail, false); for (int i = 0; i < 48; i++) Kit.Box(s, new Vector3(277 + i * 4, 1.2f, -28.6f), new Vector3(.05f, .4f, .05f), rail, false);
    }
    static Texture2D bt_; static Texture2D Tex() { if (!bt_) { bt_ = Resources.Load<Texture2D>("trk/boards"); if (bt_) { bt_.anisoLevel = 8; bt_.wrapMode = TextureWrapMode.Clamp; } } return bt_; }
    /// One sponsor board out of the sheet, facing local -Z.
    static void Quad(Transform p, Material m, int i, float w, float h) { float u = i % 2 * .5f, v = 1 - (i / 2 + 1) / 6f; Kit.MeshObj(p, Kit.Make(new List<Vector3> { new Vector3(-w / 2, -h / 2), new Vector3(w / 2, -h / 2), new Vector3(w / 2, h / 2), new Vector3(-w / 2, h / 2) }, new List<int> { 0, 2, 1, 0, 3, 2 }, new List<Vector2> { new Vector2(u, v), new Vector2(u + .5f, v), new Vector2(u + .5f, v + 1 / 6f), new Vector2(u, v + 1 / 6f) }), m, Vector3.zero, null, null, "ad"); }

    // ---------- main straight ----------
    static void Main(Transform s, Transform d)
    {
        // gantry spans the road and the drag lanes; its face looks at the oncoming cars (-X)
        var gt = Fun(s, "gantry", new Vector3(340.6f, 0, -20), -90); foreach (int q in new[] { -1, 1 }) { var c = Kit.Node(s, new Vector3(340.6f, 1.5f, -20 + q * 9.2f), "col").AddComponent<BoxCollider>(); c.size = new Vector3(1.2f, 3, 1.2f); } var f = Kit.Node(d, new Vector3(340.6f, 0, -20), "lights", new Vector3(0, -90, 0)).transform; for (int i = 0; i < 5; i++) { Lights[i] = Kit.NewMat(Kit.Hex("300808"), .7f, 0, Color.black, 0); Kit.Cyl(f, new Vector3(-1.6f + i * .8f, 4.95f, .615f), .165f, .05f, Lights[i], new Vector3(90, 0, 0)); }
        Art.Neon(f, new Vector3(0, 6.27f, .5f), "AUTÓDROMO TANAKA-INTERLAGUINHOS", .5f, Kit.Hex("ffd0ea")); Board = Art.Text(f, new Vector3(0, 5.6f, .5f), "RECORDE DA PISTA  --:--.---", .42f, Kit.Hex("ffe27a")); var bk = Kit.Node(s, new Vector3(340.6f, 0, -20), "back", new Vector3(0, 90, 0)).transform; Art.Neon(bk, new Vector3(0, 6.0f, .5f), "ATÉ A PRÓXIMA VOLTA!", .66f, Kit.Hex("8ff0ff"));
        for (int i = 0; i < 4; i++) { float x = 300 + i * 26; Fun(s, "stand", new Vector3(x, 0, -3.2f), 180, false); var c = Kit.Node(s, new Vector3(x, 1.5f, .2f), "col").AddComponent<BoxCollider>(); c.size = new Vector3(24, 3, 8); for (int row = 0; row < 8; row++) for (int q = 0; q < 2; q++) if ((row * 3 + q + i * 2) % 5 != 0) Fun(s, "crowd", new Vector3(x - 5.8f + q * 11.6f + (row % 2 - .5f) * .6f, .56f + row * .42f, -3.2f + row * .85f), 180); }
        for (int i = 0; i < 9; i++) Fun(s, "lamp", new Vector3(262 + i * 27, 0, -7.6f), 180); foreach (var q in new[] { 80, 170, 250, 330, 410, 480 }) { int i = TrackMap.W(q); var a = TrackMap.p[i] - TrackMap.r[i] * (TrackMap.HW + 11.5f); if (Clear(a, i, 16)) Fun(s, "lamp", a, Mathf.Atan2(TrackMap.r[i].x, TrackMap.r[i].z) * Mathf.Rad2Deg); }
        // christmas tree between the drag lanes' edge and the wall
        var t = new Vector3(268, 0, -27); Fun(s, "xmas", t, -90); string[] tc = { "ffe9c0", "ffe9c0", "ffb020", "ffb020", "ffb020", "30ff60", "ff3030", "ff3030" }; var tn = Kit.Node(d, t, "tree", new Vector3(0, -90, 0)).transform; for (int i = 0; i < 7; i++) { Tree[i] = Kit.NewMat(Kit.Hex(tc[i]) * .15f, .7f, 0, Color.black, 0); foreach (int q in new[] { -1, 1 }) Kit.Cyl(tn, new Vector3(q * .15f, 2.9f - i * .29f, .13f), .1f, .05f, Tree[i], new Vector3(90, 0, 0)); }
    }
    public static void Lamp(Material m, string hex, bool on) { if (m) m.SetColor("_Emission", on ? Kit.Hex(hex) * 3 : Color.black); }

    static void Paddock(Transform s, Transform d)
    {
        for (int i = 0; i < 11; i++) { float x = 303 + i * 6; Fun(s, "pitbox", new Vector3(x, 0, -46.2f), 0); Art.Text(s, new Vector3(x, 3.55f, -42.05f), i == 0 ? "OFICINA DO VOVÔ" : "BOX " + i.ToString("00"), i == 0 ? .42f : .5f, Color.white); foreach (int q in new[] { -1, 1 }) { var c = Kit.Node(s, new Vector3(x + q * 2.95f, 2, -46.2f), "w").AddComponent<BoxCollider>(); c.size = new Vector3(.15f, 4, 8); } var bk = Kit.Node(s, new Vector3(x, 2, -50.2f), "w").AddComponent<BoxCollider>(); bk.size = new Vector3(6, 4, .15f); }
        Arredores.Pits(s); Fun(s, "tower", new Vector3(285, 0, -46.5f), 0, true); Art.Neon(s, new Vector3(283.6f, 5.95f, -42.6f), "SECRETARIA DE PROVA", .4f, Kit.Hex("fff0c0")); Fun(s, "podium", new Vector3(376.5f, 0, -46), 0, true); Art.Neon(s, new Vector3(376.5f, 3.1f, -46.78f), "PÓDIO INTERLAGUINHOS", .34f, Kit.Hex("ffd0ea")); Fun(s, "trophy", new Vector3(376.5f, .95f, -46), 0, false, 1.5f);
        // sign-up desk
        Kit.Box(s, Office + new Vector3(-1.2f, .5f, 0), new Vector3(3, 1, .6f), Kit.Mat(Kit.Hex("2456b0"), .5f)); Kit.Box(s, Office + new Vector3(-1.2f, 1.02f, 0), new Vector3(3.1f, .05f, .7f), white, false); Art.Text(s, Office + new Vector3(-1.2f, .55f, .31f), "INSCRIÇÕES", .3f, Color.white); Kit.Box(s, Office + new Vector3(-.3f, 1.2f, -.05f), new Vector3(.4f, .3f, .04f), Kit.Mat(Art.Black, .6f), false, new Vector3(-12, 0, 0)); Kit.Box(s, Office + new Vector3(-2.1f, 1.07f, .05f), new Vector3(.3f, .03f, .4f), Kit.Mat(Kit.Hex("fff4d0"), .2f), false); Fun(s, "trophy", Office + new Vector3(-1.4f, 1.08f, 0));
        Npc.Place("aya", d, Office + new Vector3(-1.2f, 0, -.85f), 0, Pose.Lean); Npc.Place("jo", d, new Vector3(304.6f, .06f, -42.6f), 12, Pose.Idle); Art.Hit(d, Office + new Vector3(-1.2f, .7f, .05f), new Vector3(3.1f, 1.4f, .75f), () => "[E] Ver corridas e inscrições", _ => Game.I.Open(new RacePanel()), 3);
        // Aya and her white Supra, plus parked cars
        Shells.Make("supra", Kit.Hex("f4f4f8"), d, new Vector3(292.4f, 0, -39.6f), 35, true); Shells.Make("m3", Kit.Hex("3c4db0"), d, new Vector3(289, 0, -57), 60, true); Npc.Place("kenji", d, new Vector3(291.2f, 0, -55.4f), 30, Pose.Lean); string[] pc = { "gol", "opala", "fusca", "m3", "uno", "miata", "chevette", "brasilia" }; string[] cc = { "f0f0ec", "2a6a4a", "e8c040", "3c4db0", "d8402e", "d11f2a", "8ab4d8", "c86a2a" }; for (int i = 0; i < 8; i++) Shells.Make(pc[i], Kit.Hex(cc[i]), d, new Vector3(227.6f + (i * 2 + i % 3 / 2) * 3.2f, 0, -63.2f), i % 2 == 0 ? 0 : 180, true); Shells.Make("fusca", Kit.Hex("ff8fc0"), d, new Vector3(315, .06f, -46), 0, true); Shells.Make("opala", Kit.Hex("202026"), d, new Vector3(333, .06f, -46), 0, true);
        for (int i = 0; i < 6; i++) Fun(s, "tent", new Vector3(300 + i * 9, 0, -60), i % 2 * 180, false); string[] tn = { "PASTEL", "CALDO DE CANA", "BONÉS", "CHURROS", "PEÇAS USADAS", "GUARANÁ" }; for (int i = 0; i < 6; i++) Art.Text(s, new Vector3(300 + i * 9, 2.18f, -60 + 2.13f), tn[i], .24f, Kit.Hex("b01820")); Art.Hit(d, new Vector3(300, 1, -59.4f), new Vector3(3.4f, 2, 1.6f), () => "[E] Pastel de corrida (R$ 6)", _ => { if (!Game.I.Pay(6, "Pastel no autódromo")) return; Sfx.Play("eat"); Game.I.hunger = Mathf.Max(0, Game.I.hunger - 20); Game.I.Say("Pastel de vento a 200 por hora. Delícia.", UI.Yellow); }, 3);
        string[] ped = { "ped02", "ped05", "ped08", "ped10", "ped04" }; Vector3[] pp = { new Vector3(305, 0, -56.6f), new Vector3(318, 0, -57), new Vector3(309, .06f, -43.5f), new Vector3(327, .06f, -43.8f), new Vector3(296, 0, -56) }; for (int i = 0; i < 5; i++) Girl.Spawn(ped[i], d, pp[i], i * 77, i % 2 == 0 ? Pose.Idle : Pose.Lean);
        var h = Kit.Node(s, new Vector3(222.6f, 1.6f, 78), "sign", new Vector3(0, -90, 0)).transform; Kit.Box(h, Vector3.zero, new Vector3(4.4f, 1.8f, .08f), Kit.Mat(Kit.Hex("1f5a34"), .3f), false); foreach (int q in new[] { -1, 1 }) Kit.Box(h, new Vector3(q * 1.8f, -.9f, -.03f), new Vector3(.1f, 1.8f, .06f), white, false); Art.Text(h, new Vector3(0, .02f, .05f), "BOXES E INSCRIÇÕES  \u2192\n\u2190  PRAÇA DO DRIFT", .3f, Color.white);
    }
    static void PadArea(Transform g, Transform s)
    {
        Slab(g, 209, 251, 98, 186, .013f, Kit.Pbr("asphalt_track", 5, Kit.Hex("a8a8b0"), .9f)); foreach (float z in new[] { 122f, 162f }) { for (int i = 0; i < 40; i++) { float a = i * 9 * Mathf.Deg2Rad; Kit.Box(g, new Vector3(230 + Mathf.Sin(a) * 11, .02f, z + Mathf.Cos(a) * 11), new Vector3(.18f, .008f, 1.2f), i % 2 == 0 ? white : red, false, new Vector3(0, i * 9 + 90, 0)); } for (int i = 0; i < 3; i++) Casino.Fun(s, "t_tyrewall", new Vector3(230, 0, z), i * 60); var c = Kit.Node(s, new Vector3(230, .5f, z), "c").AddComponent<BoxCollider>(); c.size = new Vector3(3, 1, 3); }
        for (int i = 0; i < 12; i++) { float x = i % 2 == 0 ? 209 : 251, z = 100 + i / 2 * 17; Casino.Fun(s, "t_tyrewall", new Vector3(x, 0, z), 90); } Art.Neon(Kit.Node(s, new Vector3(230, 4.3f, 97), "n", new Vector3(0, 180, 0)).transform, Vector3.zero, "PRAÇA DO DRIFT", 1.2f, Kit.Hex("ffd84d")); foreach (int q in new[] { -1, 1 }) Kit.Box(s, new Vector3(230 + q * 5, 2.2f, 97.2f), new Vector3(.15f, 4.4f, .15f), white, false); foreach (int q in new[] { -1, 1 }) Fun(s, "lamp", new Vector3(230 + q * 21.8f, 0, 142), q > 0 ? -90 : 90);
    }
    static void Nature(Transform s)
    {
        var r = new System.Random(5); string[] tr = { "tree0", "tree1", "tree2", "tree3", "palm", "tree0" }; int put = 0; for (int i = 0; i < 700 && put < 95; i++) { var q = new Vector3(208 + (float)r.NextDouble() * 322, 0, -40 + (float)r.NextDouble() * 236); if (q.x < 247 && q.z > 166) continue; /* the creative garage stands here */ if (q.z < -23 && q.x < 512 || q.x < 254 && q.z < 192 || q.z < 9 && q.x > 280 && q.x < 400) continue; bool ok = true; for (int j = 0; j < TrackMap.n && ok; j += 3) if ((TrackMap.p[j] - q).sqrMagnitude < 19.5f * 19.5f) ok = false; if (!ok) continue; put++; string m = tr[r.Next(tr.Length)]; float ts = .85f + (float)r.NextDouble() * .6f; if (m == "palm") Town.Palm(s, q, 7 * ts); else Town.Tree(s, q, m[4] - '0', ts); }
    }
}

/// Light, merged copies of real cars (no physics, no engine): rivals, parked cars, ghost.
public static class Shells
{
    public class Shell { public GameObject go; public readonly Transform[] wheel = new Transform[4]; public float r = .3f, len = 4, wid = 1.6f; } static readonly Dictionary<string, Shell> cache = new Dictionary<string, Shell>(); static readonly string[] W = { "wheelFL", "wheelFR", "wheelRL", "wheelRR" };
    public static void Clear() { cache.Clear(); }
    public static Shell Make(string id, Color col, Transform parent, Vector3 pos, float yaw, bool solid = false)
    {
        string key = id + ColorUtility.ToHtmlStringRGB(col); Shell t; if (!cache.TryGetValue(key, out t) || !t.go) cache[key] = t = Bake(id, col); var o = Object.Instantiate(t.go, parent, false); o.SetActive(true); o.transform.localPosition = pos; o.transform.localRotation = Quaternion.Euler(0, yaw, 0); var s = new Shell { go = o, r = t.r, len = t.len, wid = t.wid }; for (int i = 0; i < 4; i++) s.wheel[i] = o.transform.Find(W[i]); if (solid) { var b = o.AddComponent<BoxCollider>(); b.center = new Vector3(0, .66f, 0); b.size = new Vector3(s.wid - .05f, 1.1f, s.len - .04f); } return s;
    }
    static Shell Bake(string id, Color col)
    {
        CarDef def = PartDB.Cars.Find(c => c.id == id) ?? PartDB.Cars[0]; var car = Car.Create(def, new Vector3(0, -300, 0), 0, col); car.Complete(1, 0); var root = new GameObject("shell_" + id); root.transform.position = car.transform.position; var body = Kit.Node(root.transform, Vector3.zero, "body").transform; var s = new Shell { go = root, r = car.WheelR, len = def.len, wid = def.wid }; var wv = new Transform[4]; for (int i = 0; i < 4; i++) { var sl = car[W[i]]; s.wheel[i] = Kit.Node(root.transform, car.transform.InverseTransformPoint(sl.anchor.position), W[i]).transform; wv[i] = sl.part ? sl.part.Vis : null; }
        // only the detailed version, and with its own copies of the materials: the car takes its own with it when it is destroyed
        var skip = new HashSet<Renderer>(); foreach (var lg in car.GetComponentsInChildren<LODGroup>()) { var ls = lg.GetLODs(); for (int i = 1; i < ls.Length; i++) foreach (var q in ls[i].renderers) if (q) skip.Add(q); } var mine = new Dictionary<Material, Material>();
        foreach (var f in car.GetComponentsInChildren<MeshFilter>()) { var r = f.GetComponent<MeshRenderer>(); if (!r || !r.enabled || skip.Contains(r) || !f.sharedMesh || car.motor && f.transform.IsChildOf(car.motor.transform) && !def.trans && def.body != "x") continue; int w = -1; for (int i = 0; i < 4; i++) if (wv[i] && f.transform.IsChildOf(wv[i])) w = i; var g = new GameObject(f.name); g.transform.SetParent(w < 0 ? body : s.wheel[w], false); g.transform.position = f.transform.position; g.transform.rotation = f.transform.rotation; g.transform.localScale = f.transform.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => { if (!m) return m; Material c; if (!mine.TryGetValue(m, out c)) mine[m] = c = new Material(m); return c; }); }
        Town.Merge(body, 0); for (int i = 0; i < 4; i++) Town.Merge(s.wheel[i], 0); if (car.motor) Object.DestroyImmediate(car.motor.gameObject); Object.DestroyImmediate(car.gameObject); root.SetActive(false); return s;
    }
}
