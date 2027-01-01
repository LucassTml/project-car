using UnityEngine;

/// "Cassino da Sakura": the building, its staff, bar, cashier and prize counter. Games live in Roulette, Slots, Blackjack and Fortune.
/// Local space: origin at the front centre, entrance facing +Z, building x -14..14, z 0..-22.
public static class Casino
{
    public static Talker Bar; static float net;
    /// Pay a bet. False when the player cannot afford it.
    /// The house does not know a new face: small bets first, more with fame. Keeps an early lucky night from paying for the whole game.
    public static float Limit { get { float r = Game.I.rep; return Creative.On || Settings.Testing ? 1e9f : r < 15 ? 100 : r < 35 ? 250 : r < 60 ? 500 : 5000; } }
    public static bool Take(float v, string why) { if (v > Limit) { Game.I.Say("Limite por aposta para você: " + Game.Brl(Limit) + ". Ele sobe com a sua fama.", UI.Yellow); Sfx.Play("error", .6f); return false; } if (!Game.I.Pay(v, why)) return false; net -= v; return true; }
    public static void Give(float v, string why) { net += v; Game.I.Earn(v, why); }

    public static Transform Fun(Transform p, string model, Vector3 at, float yaw = 0, bool collider = false, float scale = 1) { return Kit.Model("Models/fun/" + model, p, at, yaw, scale, collider).transform; }
    static Material mirrorM; /// Make the shiny part of a 'mirror' model reflect the room.
    public static Transform Mirror(Transform p, Vector3 at, float yaw, float scale = 1) { if (!mirrorM) mirrorM = new Material(Kit.Sh("ProbeMirror")); var t = Fun(p, "mirror", at, yaw, false, scale); foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial.name.Contains("s=.98")) r.sharedMaterial = mirrorM; return t; }
    static Material Wood { get { return Kit.Pbr("wood_table_001", 1.3f, Kit.Hex("8a4436"), 1.1f); } } static Material Marble { get { return Kit.Pbr("marble_01", 2f, Kit.Hex("ffeef2"), 1.15f); } }

    public static void Build(Transform root)
    {
        var sw_ = System.Diagnostics.Stopwatch.StartNew(); Build_(root); Debug.Log("[fun] build Casino " + sw_.ElapsedMilliseconds + " ms");
    }
    static void Build_(Transform root)
    {
        SlotMachine.All.Clear(); var n = Kit.Node(root, Layout.Casino, "Casino").transform; GameObject sg = Kit.Node(n, Vector3.zero, "static"); Transform s = sg.transform, d = Kit.Node(n, Vector3.zero, "moving").transform, far = Kit.Node(n, Vector3.zero, "facade").transform; net = 0;
        Shell(s); Facade(s, d); Interior(s, d);
        for (int i = 0; i < 6; i++) SlotMachine.Build(s, d, new Vector3(-13.15f, 0, -3.2f - i * 1.3f), 90, i < 3 ? 0 : 1, i + 1); // wall row
        for (int i = 0; i < 6; i++) SlotMachine.Build(s, d, new Vector3(i < 3 ? -9.55f : -8.85f, 0, -3.6f - i % 3 * 1.15f), i < 3 ? -90 : 90, i % 2, i + 7); // back-to-back island
        var sakura = new Talker("sakura", "Sakura"); var luna = new Talker("luna", "Luna"); Bar = new Talker("mika", "Mika"); var bia = new Talker("ped10", "Rê");
        sakura.girl = Npc.Place("sakura", d, new Vector3(-4.6f, 0, -10.15f), 0, Pose.Deal).girl; Roulette.Build(s, d, new Vector3(-4.2f, 0, -9), sakura); luna.girl = Npc.Place("luna", d, new Vector3(4.2f, 0, -9.95f), 0, Pose.Deal).girl; Blackjack.Build(s, d, new Vector3(4.2f, 0, -9), luna);
        Fortune.Build(s, d, new Vector3(-4.5f, 0, -21.05f)); BarCounter(s, d); Prizes(s, d, bia); Cashier(s, d); Stage(s, d); Lounge(s, d);
        // guests; ped models are used when they exist
        var g = Kit.Node(n, Vector3.zero, "guests").transform; Guest(g, 0, new Vector3(-12.32f, .26f, -4.5f), -90, Pose.Sit); Guest(g, 1, new Vector3(-8.03f, .26f, -4.75f), -90, Pose.Sit); Guest(g, 2, new Vector3(10.95f, .34f, -7.15f), 90, Pose.Sit); Guest(g, 3, new Vector3(10.95f, .34f, -8.4f), 90, Pose.Sit); Guest(g, 4, new Vector3(-6.2f, 0, -8.6f), 100, Pose.Idle); Guest(g, 5, new Vector3(-12.5f, .06f, -16.9f), 90, Pose.Sit); Guest(g, 6, new Vector3(6.6f, 0, -5.2f), 25, Pose.Cheer); Guest(g, 7, new Vector3(1.8f, 0, -17.3f), 195, Pose.Idle);
        var s2 = Kit.Node(s, Vector3.zero, "lift").transform; Town.Merge(s, 14); foreach (var r in s.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial && r.sharedMaterial.name.StartsWith("pbr")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        var nr = Near.On(n.gameObject, Layout.Casino + new Vector3(0, 0, -10), 55, d.gameObject, g.gameObject); Gfx.AddRoom(Layout.Casino + new Vector3(-13.85f, 0, -21.85f), Layout.Casino + new Vector3(13.85f, 4.6f, -.15f), .20f, .12f, 1.6f); var pb = Gfx.Probe(Layout.Casino + new Vector3(0, 2.2f, -11), new Vector3(27.5f, 4.6f, 21.6f), 256); nr.changed = on => { if (on) nr.StartCoroutine(Reflect(pb)); }; Upstairs.Build(n, s2, d, nr, sg, d.gameObject, g.gameObject);
    }
    /// Reflections must be taken while the lamps are on.
    public static System.Collections.IEnumerator Reflect(ReflectionProbe p) { yield return null; yield return null; if (p) p.RenderProbe();
    }
    static readonly string[] peds = { "ped03", "ped05", "ped07", "ped02", "ped09", "ped11", "ped04", "ped06" };
    static void Guest(Transform p, int i, Vector3 at, float yaw, Pose pose) { if (!Resources.Load<GameObject>("Girls/" + peds[i])) return; var g = Girl.Spawn(peds[i], p, at, yaw, pose); if (g) g.lookAtPlayer = pose != Pose.Sit; }

    // ---------- structure ----------
    static void Shell(Transform s)
    {
        Material ext = Kit.Pbr("white_plaster_rough_01", 2.5f, Kit.Hex("6a2a78"), .6f, 1, 0), roof = Kit.Mat(Kit.Hex("241029"), .2f), carpet = Kit.TexMat(Cards.Tex("carpet"), .06f, new Vector2(7, 5.5f)), ceil = Kit.Mat(Kit.Hex("45203f"), .35f), gold = Art.Gold; carpet.mainTexture.wrapMode = TextureWrapMode.Repeat;
        foreach (int q in new[] { -1, 1 })
        {
            Kit.Box(s, new Vector3(q * 13.85f, 2.4f, -11), new Vector3(.3f, 4.8f, 22), ext); Kit.Box(s, new Vector3(q * 7.75f, 2.4f, -.15f), new Vector3(12.5f, 4.8f, .3f), ext); Kit.Box(s, new Vector3(q * 13.9f, 5.1f, -11), new Vector3(.3f, .7f, 22), ext);
            foreach (float z in new[] { -5.6f, -16.4f }) { Kit.Box(s, new Vector3(q * 6.9f, -.06f, z), new Vector3(13.8f, .14f, 10.8f), roof); Kit.Box(s, new Vector3(q * 6.9f, 4.6f, z), new Vector3(13.8f, .2f, 10.8f), ceil); } // the edges stay inside the walls
        }
        Kit.Card(s, new Vector3(0, .027f, -11), new Vector2(28, 22), carpet, new Vector3(90, 0, 0)); Kit.Box(s, new Vector3(0, 2.4f, -21.85f), new Vector3(27.4f, 4.8f, .3f), ext); Kit.Box(s, new Vector3(0, 3.95f, -.15f), new Vector3(3, 1.7f, .3f), ext); Kit.Box(s, new Vector3(0, 5.65f, -.15f), new Vector3(28.1f, 1.8f, .34f), ext); Kit.Box(s, new Vector3(0, 4.78f, -11), new Vector3(27.6f, .16f, 21.6f), roof);
        Lining(s, new Vector3(0, 0, -21.7f), 0, 27.4f); Lining(s, new Vector3(-13.7f, 0, -11), 90, 21.4f); Lining(s, new Vector3(13.7f, 0, -11), -90, 21.4f); Lining(s, new Vector3(7.6f, 0, -.3f), 180, 12.2f); Lining(s, new Vector3(-7.6f, 0, -.3f), 180, 12.2f);
        // marble avenue from the door to the fountain, with a brass edge
        Kit.Box(s, new Vector3(0, .032f, -2.2f), new Vector3(2.7f, .02f, 4.2f), Marble, false); foreach (int q in new[] { -1, 1 }) Kit.Box(s, new Vector3(q * 1.37f, .038f, -2.2f), new Vector3(.05f, .022f, 4.24f), gold, false); Kit.Cyl(s, new Vector3(0, .032f, -5.6f), 2.15f, .022f, Marble, null, false, 64); Kit.Torus(s, new Vector3(0, .035f, -5.6f), 2.16f, .022f, gold);
        // coffered ceiling: dark beams, brass strips and warm glowing panels
        for (int i = 0; i < 6; i++) { float x = -13.4f + i * 5.36f; Kit.Box(s, new Vector3(x, 4.40f, -11), new Vector3(.3f, .24f, 21.4f), Wood, false); Kit.Box(s, new Vector3(x, 4.275f, -11), new Vector3(.1f, .015f, 21.4f), gold, false); } for (int i = 0; i < 5; i++) { float z = -.5f - i * 5.27f; Kit.Box(s, new Vector3(0, 4.41f, z), new Vector3(27.4f, .22f, .3f), Wood, false); Kit.Box(s, new Vector3(0, 4.295f, z), new Vector3(27.4f, .015f, .1f), gold, false); }
        var pan = Kit.Mat(Kit.Hex("ffe2c0"), .3f, 0, Kit.Hex("ffd9a8") * .9f, 0); for (int i = 0; i < 5; i++) for (int k = 0; k < 4; k++) { float x = -10.72f + i * 5.36f, z = -3.13f - k * 5.27f; Kit.Box(s, new Vector3(x, 4.485f, z), new Vector3(4.6f, .03f, 4.5f), Kit.Mat(Kit.Hex("5c2450"), .4f), false); Kit.Box(s, new Vector3(x, 4.47f, z), new Vector3(3.5f, .03f, 3.4f), gold, false); Kit.Box(s, new Vector3(x, 4.462f, z), new Vector3(3.42f, .03f, 3.32f), Kit.Mat(Kit.Hex("3a1436"), .45f), false); if ((i + k) % 2 == 0) Kit.Cyl(s, new Vector3(x, 4.44f, z), .95f, .03f, pan, null, false, 48); else foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) Kit.Cyl(s, new Vector3(x + a * 1.2f, 4.44f, z + c * 1.15f), .11f, .03f, pan, null, false, 20); }
        foreach (int q in new[] { -1, 1 }) Kit.Box(s, new Vector3(q * 13.5f, 4.2f, -11), new Vector3(.04f, .035f, 21.2f), Art.PinkGlow, false); Kit.Box(s, new Vector3(0, 4.2f, -21.5f), new Vector3(27, .035f, .04f), Art.PinkGlow, false);
        // door frame and open glass doors
        foreach (int q in new[] { -1, 1 }) { Kit.Box(s, new Vector3(q * 1.57f, 1.55f, -.15f), new Vector3(.18f, 3.1f, .54f), gold, false); var dr = Kit.Node(s, new Vector3(q * 1.435f, 0, -.46f), "door", new Vector3(0, q * -84, 0)).transform; /* the frame covers the wall end (they shared a plane and flickered); the doors open inwards and stay clear of the frame */ Kit.Box(dr, new Vector3(-q * .7f, 1.5f, 0), new Vector3(1.36f, 2.86f, .025f), Kit.Glass(new Color(.9f, .75f, .85f, .2f))); foreach (float y in new[] { .06f, 2.94f }) Kit.Box(dr, new Vector3(-q * .7f, y, 0), new Vector3(1.4f, .1f, .05f), gold, false); foreach (float x in new[] { .03f, 1.37f }) Kit.Box(dr, new Vector3(-q * x, 1.5f, 0), new Vector3(.06f, 2.9f, .05f), gold, false); foreach (float z in new[] { -.06f, .06f }) Kit.Cyl(dr, new Vector3(-q * 1.2f, 1.2f, z), .018f, .7f, gold); } Kit.Box(s, new Vector3(0, 3.1f, -.15f), new Vector3(3.32f, .18f, .5f), gold, false);
        Kit.Box(s, new Vector3(0, .0f, .25f), new Vector3(4.6f, .05f, .5f), Marble); Kit.Box(s, new Vector3(0, .02f, -.15f), new Vector3(3, .035f, .4f), Marble, false);
        foreach (var c in new[] { new Vector3(-7.1f, 0, -6.2f), new Vector3(7.1f, 0, -6.2f), new Vector3(-7.4f, 0, -14.6f), new Vector3(7.9f, 0, -14.6f) }) { Fun(s, "column", c); var bc = Kit.Node(s, c + Vector3.up * 2.2f, "col").AddComponent<BoxCollider>(); bc.size = new Vector3(.66f, 4.4f, .66f); }
    }
    /// Damask wall with panelled wainscot; the node faces +Z into the room.
    public static void Lining(Transform s, Vector3 at, float yaw, float len, float top = 4.5f)
    {
        var p = Kit.Node(s, at, "lining", new Vector3(0, yaw, 0)).transform; var dt = Cards.Tex("damask"); dt.wrapMode = TextureWrapMode.Repeat; Kit.Card(p, new Vector3(0, (1.1f + top) / 2, .012f), new Vector2(len, top - 1.1f), Kit.TexMat(dt, .28f, new Vector2(Mathf.Round(len / 1.5f), 2.2f), new Color(.82f, .72f, .78f)), new Vector3(0, 180, 0));
        Material gold = Art.Gold, wood = Wood; Kit.Box(p, new Vector3(0, .55f, .025f), new Vector3(len, 1.1f, .05f), wood, false); Kit.Box(p, new Vector3(0, .1f, .045f), new Vector3(len, .2f, .09f), wood, false); Kit.Box(p, new Vector3(0, .205f, .06f), new Vector3(len, .015f, .07f), gold, false); Kit.Box(p, new Vector3(0, 1.12f, .05f), new Vector3(len, .06f, .1f), wood, false); Kit.Box(p, new Vector3(0, 1.155f, .05f), new Vector3(len, .014f, .11f), gold, false); Kit.Box(p, new Vector3(0, top - .12f, .08f), new Vector3(len, .22f, .16f), wood, false); Kit.Box(p, new Vector3(0, top - .25f, .06f), new Vector3(len, .03f, .13f), gold, false);
        int n = Mathf.RoundToInt(len / 1.3f); float w = len / n; for (int i = 0; i < n; i++) { float x = -len / 2 + (i + .5f) * w; Kit.Box(p, new Vector3(x, .65f, .055f), new Vector3(w - .2f, .72f, .02f), wood, false); Kit.Box(p, new Vector3(x, .65f, .064f), new Vector3(w - .28f, .64f, .016f), gold, false); Kit.Box(p, new Vector3(x, .65f, .071f), new Vector3(w - .30f, .62f, .018f), wood, false); }
    }

    static void Facade(Transform s, Transform d)
    {
        Material gold = Art.Gold, pink = Kit.Glow(Art.Pink, 2), violet = Kit.Glow(Art.Violet, 2), dark = Kit.Mat(Kit.Hex("1a0a20"), .6f); var g = Kit.Node(s, Vector3.zero, "facade"); var p = g.transform;
        Kit.Box(p, new Vector3(0, 5.62f, .08f), new Vector3(15.6f, 1.36f, .12f), dark, false); foreach (float y in new[] { 4.92f, 6.32f }) Kit.Box(p, new Vector3(0, y, .1f), new Vector3(15.8f, .06f, .18f), gold, false); foreach (int q in new[] { -1, 1 }) Kit.Box(p, new Vector3(q * 7.87f, 5.62f, .1f), new Vector3(.06f, 1.44f, .18f), gold, false);
        Kit.Box(p, new Vector3(0, 6.56f, -.1f), new Vector3(28.4f, .12f, .55f), gold, false); Kit.Box(p, new Vector3(0, 6.46f, .1f), new Vector3(28.2f, .045f, .045f), violet, false); Kit.Box(p, new Vector3(0, 4.68f, .06f), new Vector3(28.2f, .05f, .05f), pink, false);
        foreach (int q in new[] { -1, 1 })
        {
            Kit.Box(p, new Vector3(q * 7.86f, .35f, .03f), new Vector3(12.38f, .7f, .06f), dark, false); Kit.Box(p, new Vector3(q * 7.86f, .72f, .05f), new Vector3(12.38f, .04f, .05f), gold, false);
            foreach (float x in new[] { 3.6f, 8.8f, 13.75f }) { Kit.Box(p, new Vector3(q * x, 2.7f, .07f), new Vector3(.5f, 3.95f, .14f), Kit.Mat(Kit.Hex("6b2c74"), .3f), false); Kit.Box(p, new Vector3(q * x, 2.7f, .16f), new Vector3(.05f, 3.7f, .04f), x == 8.8f ? violet : pink, false); }
            Kit.Box(p, new Vector3(q * 11.3f, 2.4f, .02f), new Vector3(3.2f, 2.3f, .04f), Kit.Mat(Kit.Hex("170b1e"), .95f, .2f), false); foreach (float y in new[] { 1.22f, 3.58f }) Kit.Box(p, new Vector3(q * 11.3f, y, .05f), new Vector3(3.36f, .07f, .1f), gold, false); foreach (float x in new[] { 9.65f, 11.3f, 12.95f }) Kit.Box(p, new Vector3(q * x, 2.4f, .05f), new Vector3(.06f, 2.36f, .08f), gold, false);
            Art.Flower(p, new Vector3(q * 11.3f, 2.4f, .12f), .62f, pink, gold); Art.Flower(p, new Vector3(q * 6.75f, 5.62f, .2f), .48f, pink, Kit.Glow(Kit.Hex("ffd76a"), 1.6f));
            
        }
        Art.Flower(p, new Vector3(0, 7.55f, -.05f), 1.05f, pink, Kit.Glow(Kit.Hex("ffd76a"), 1.8f)); Kit.Box(p, new Vector3(0, 6.75f, -.1f), new Vector3(.16f, .5f, .12f), gold, false);
        // striped awning over the door
        Material stripe = Kit.TexMat(Kit.Tex("cas_awning", 64, 8, (u, v) => Mathf.Repeat(u * 8, 1) < .5f ? Kit.Hex("ff7ab2") : Kit.Hex("fff0f6")), .2f); Kit.Box(p, new Vector3(0, 3.62f, .66f), new Vector3(4.8f, .06f, 1.5f), stripe, false, new Vector3(20, 0, 0)); Kit.Box(p, new Vector3(0, 3.26f, 1.36f), new Vector3(4.8f, .26f, .04f), stripe, false); Kit.Box(p, new Vector3(0, 3.12f, 1.36f), new Vector3(4.84f, .03f, .06f), gold, false);
        foreach (int q in new[] { -1, 1 }) Kit.Pipe(p, new[] { new Vector3(q * 2.3f, 2.9f, .02f), new Vector3(q * 2.3f, 3.0f, .7f), new Vector3(q * 2.3f, 3.32f, 1.3f) }, .025f, gold); Art.Merge(g);
        Art.Neon(s, new Vector3(0, 5.64f, .16f), "CASSINO DA SAKURA", .86f, Kit.Hex("ffc4de")); Art.Neon(s, new Vector3(0, 3.26f, 1.4f), "BEM-VINDOS", .15f, Kit.Hex("a3245f")); Art.Neon(s, new Vector3(6.4f, 3.95f, .06f), "ABERTO 24H", .32f, Kit.Hex("9ff3ff")); Art.Neon(s, new Vector3(-6.4f, 3.95f, .06f), "JOGOS & GUARANÁ", .26f, Kit.Hex("ffe08a"));
        Marquee.Rect(d, new Vector3(0, 5.62f, .15f), 15.3f, 1.18f, .34f, .035f, Kit.Hex("ffd27a")); Decor.Poster(s, new Vector3(6.2f, 2.3f, .05f), 0, "sakura", 2.5f); Decor.Poster(s, new Vector3(-6.2f, 2.3f, .05f), 0, "mika", 2.5f); foreach (int q in new[] { -1, 1 }) { Fun(s, "vase", new Vector3(q * 2.75f, 0, .5f), q * 40, true); Fun(s, "sconce", new Vector3(q * 2.05f, 2.3f, .02f)); }
    }

    static void Interior(Transform s, Transform d)
    {
        // light: warm pools over the tables, soft fill elsewhere. Only the three table spots cast shadows.
        Color warm = Kit.Hex("ffd09a"), rose = Kit.Hex("ff9cc0"); foreach (var q in new[] { new Vector3(-4.2f, 2.72f, -8.75f), new Vector3(4.2f, 2.72f, -8.75f), new Vector3(0, 4.1f, -4.6f) }) { var l = Kit.Lamp(d, q, Kit.Hex("ffe0b8"), 6.5f, 1.9f, true); l.type = LightType.Spot; l.spotAngle = 125; l.innerSpotAngle = 70; l.transform.localEulerAngles = new Vector3(90, 0, 0); l.shadowStrength = .7f; l.shadowBias = .03f; l.shadowNormalBias = .2f; }
        foreach (var q in new[] { new Vector3(0, 3.2f, -2.2f), new Vector3(-4.2f, 3.1f, -11.5f), new Vector3(4.2f, 3.1f, -12), new Vector3(0, 3.2f, -17.5f), new Vector3(7.2f, 3.2f, -17.4f), new Vector3(-7.6f, 3.2f, -17.4f) }) Kit.Lamp(d, q, warm, 9.5f, 2.1f); Kit.Lamp(d, new Vector3(-11.2f, 3.1f, -4.6f), rose, 8, 2.4f); Kit.Lamp(d, new Vector3(-11.2f, 3.1f, -8.6f), rose, 8, 2.2f); Kit.Lamp(d, new Vector3(-11.6f, 2.8f, -16.8f), Kit.Hex("a8e0ff"), 7, 2.2f); Kit.Lamp(d, new Vector3(11.2f, 3, -9), warm, 7.5f, 2.4f);
        Fun(s, "chand", new Vector3(-4.2f, 3.45f, -9), 0, false, 1.05f); Fun(s, "chand", new Vector3(4.2f, 3.45f, -9), 15, false, 1.05f); Fun(s, "chand", new Vector3(0, 3.35f, -5.6f), 8, false, 1.25f); foreach (float x in new[] { -9.5f, 0, 9.5f }) Decor.Pendant(s, new Vector3(x, 3.8f, -17.6f));
        // the golden capybara: rub its nose for luck
        var pool = Fun(s, "pool", new Vector3(0, .03f, -5.6f)); foreach (var r in pool.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial.name.Contains("2f9fc0")) r.transform.position += Vector3.down * .014f; /* the water was flush with the marble step */ Fun(s, "capy", new Vector3(0, .73f, -5.6f), 0, false, 1.25f); var pc = Kit.Node(s, new Vector3(0, .25f, -5.6f), "poolcol").AddComponent<CapsuleCollider>(); pc.radius = 1.27f; pc.height = 2.6f; Kit.Text(s, new Vector3(0, .58f, -4.94f), "CAPI, A CAPIVARA DA SORTE", .055f, Kit.Hex("ffe9a8"), new Vector3(0, 180, 0)); float rub = -99;
        Art.Hit(d, new Vector3(0, .9f, -5.6f), new Vector3(1.6f, 1.8f, 1.6f), () => Time.time < rub + 60 ? null : "[E] Jogar uma moeda para a Capi (R$ 1)", _ => { if (!Game.I.Pay(1, "Moeda da sorte")) return; rub = Time.time; var c = Kit.Cyl(d, new Vector3(0, 1.4f, -3.8f), .02f, .004f, Art.Gold, null, false, 14).transform; Tw.Move(c, new Vector3(Random.Range(-.4f, .4f), .36f, -4.72f), Quaternion.Euler(10, 700, 5), .8f, .6f, 0, () => Sfx.At("splash", c.position, .5f, 1.6f)); Object.Destroy(c.gameObject, 40); Game.I.Say(new[] { "A Capi piscou pra você. Ou foi o reflexo.", "Sorte +1. Garantia: nenhuma.", "A capivara aprova o seu gesto, em silêncio.", "Plim! Pedido anotado pela gerência das capivaras." }[Random.Range(0, 4)], Art.GoldC); StoryBus.Fire("capi_coin", 1); }, 3);
        // jackpot sign hanging in the middle of the room
        var g = Kit.Node(s, new Vector3(0, 3.42f, -13), "jackpot"); var p = g.transform; Kit.Box(p, Vector3.zero, new Vector3(5.2f, 1.2f, .22f), Kit.Mat(Kit.Hex("1a0a20"), .6f), false); foreach (float y in new[] { -.62f, .62f }) Kit.Box(p, new Vector3(0, y, 0), new Vector3(5.32f, .06f, .3f), Art.Gold, false);
        foreach (int q in new[] { -1, 1 }) { Kit.Box(p, new Vector3(q * 2.63f, 0, 0), new Vector3(.06f, 1.3f, .3f), Art.Gold, false); Kit.Cyl(p, new Vector3(q * 2, .85f, 0), .02f, .5f, Art.Gold); Art.Flower(p, new Vector3(q * 2.12f, 0, .16f), .28f, Art.PinkGlow, Art.Gold); } Art.Flower(p, new Vector3(0, 0, -.16f), .45f, Art.PinkGlow, Art.Gold);
        Art.Neon(p, new Vector3(0, .32f, .14f), "JACKPOT", .3f, Kit.Hex("ff8fc4")); Jackpot.Bind(Art.Text(Kit.Node(d, g.transform.localPosition, "pot").transform, new Vector3(0, -.17f, .14f), "", .46f, Kit.Hex("ffe27a"))); Marquee.Rect(d, g.transform.localPosition + new Vector3(0, 0, .12f), 5, 1.06f, .24f, .026f, Kit.Hex("ffd27a"));
        foreach (int q in new[] { -1, 1 }) Decor.Rope(s, new Vector3(q * 1.75f, 0, -1.1f), new Vector3(q * 1.75f, 0, -3.5f), 3);
        // walls: framed posters, mirrors and sconces take turns
        string[] ids = { "mika", "sakura", "luna", "yuki", "hana", "bia" }; Vector3[] pp = { new Vector3(-13.68f, 2.55f, -13.6f), new Vector3(13.68f, 2.55f, -13.9f), new Vector3(-5.2f, 2.55f, -.32f), new Vector3(-10.6f, 2.55f, -.32f), new Vector3(-10.2f, 2.6f, -21.68f) }; float[] py = { 90, -90, 180, 180, 0 }; for (int i = 0; i < 5; i++) Decor.Poster(s, pp[i], py[i], ids[i], 2.1f, i / 4);
        foreach (var q in new[] { new Vector4(-13.66f, 2.5f, -15.7f, 90), new Vector4(-7.9f, 2.55f, -.34f, 180), new Vector4(13.66f, 2.5f, -16.1f, -90), new Vector4(-12.2f, 2.55f, -21.66f, 0), new Vector4(-13.66f, 2.55f, -1.5f, 90) }) Mirror(s, q, q.w); foreach (var q in new[] { new Vector4(-13.62f, 2.3f, -14.65f, 90), new Vector4(-6.6f, 2.3f, -.36f, 180), new Vector4(-9.2f, 2.3f, -.36f, 180), new Vector4(-3.2f, 2.3f, -.36f, 180), new Vector4(13.62f, 2.3f, -15.05f, -90), new Vector4(-8.2f, 2.3f, -21.64f, 0), new Vector4(-1.3f, 2.3f, -21.64f, 0), new Vector4(1.4f, 2.3f, -21.64f, 0), new Vector4(-13.62f, 2.3f, -11.6f, 90) }) Fun(s, "sconce", q, q.w);
        foreach (var q in new[] { new Vector3(-13.1f, 0, -21.0f), new Vector3(1.5f, 0, -21.1f), new Vector3(13, 0, -14.6f), new Vector3(-13.1f, 0, -11.2f), new Vector3(-2.6f, 0, -.9f), new Vector3(2.6f, 0, -.9f), new Vector3(-9.2f, 0, -2.5f), new Vector3(-9.2f, 0, -7.0f) }) Fun(s, "vase", q, q.x * 77, true);
        // "play responsibly"
        g = Kit.Node(s, new Vector3(3.4f, 0, -2.0f), "sign", new Vector3(0, 25, 0)); p = g.transform; Kit.Cyl(p, new Vector3(0, .02f, 0), .22f, .04f, Art.Gold); Kit.Cyl(p, new Vector3(0, .6f, 0), .02f, 1.15f, Art.Gold); Kit.Box(p, new Vector3(0, 1.4f, 0), new Vector3(.86f, .56f, .04f), Art.Gold); Kit.Box(p, new Vector3(0, 1.4f, .012f), new Vector3(.8f, .5f, .04f), Kit.Mat(Art.Cream, .3f), false); Art.Text(p, new Vector3(0, 1.4f, .036f), "Jogue com\nresponsabilidade  \u2665\n<size=44>A casa sempre leva vantagem. +18</size>", .075f, Kit.Hex("8a1f55"));
        // slot area name
        Art.Neon(Kit.Node(s, new Vector3(-13.55f, 3.75f, -6.4f), "t", new Vector3(0, 90, 0)).transform, Vector3.zero, "CAÇA-NÍQUEIS", .36f, Kit.Hex("ffe08a"));
    }

    // ---------- stage with a singer and a grand piano ----------
    static void Stage(Transform s, Transform d)
    {
        var o = new Vector3(10.2f, 0, -2.75f); Material gold = Art.Gold; Kit.Box(s, o + new Vector3(.1f, .14f, .2f), new Vector3(6.6f, .28f, 4.2f), Wood); Kit.Box(s, o + new Vector3(.1f, .285f, .2f), new Vector3(6.5f, .02f, 4.1f), Kit.Pbr("wood_floor_deck", 1.6f, Kit.Hex("d08a58"), 1.3f), false); Kit.Box(s, o + new Vector3(.1f, .25f, -1.91f), new Vector3(6.6f, .04f, .03f), Art.PinkGlow, false); Kit.Box(s, o + new Vector3(-3.21f, .25f, .2f), new Vector3(.03f, .04f, 4.2f), Art.PinkGlow, false); for (int i = 0; i < 9; i++) Kit.Ball(s, o + new Vector3(-2.9f + i * .75f, .31f, -1.75f), new Vector3(.1f, .06f, .1f), Kit.Glow(Kit.Hex("ffe0a0"), 1.8f));
        for (int i = 0; i < 3; i++) Fun(s, "curtain", new Vector3(8 + i * 2, .3f, -.5f), 0); for (int i = 0; i < 2; i++) Fun(s, "curtain", new Vector3(13.45f, .3f, -1.6f - i * 2), 90); Kit.Box(s, new Vector3(10.2f, 3.98f, -.5f), new Vector3(6.6f, .3f, .35f), gold, false); Kit.Box(s, new Vector3(13.4f, 3.98f, -2.6f), new Vector3(.35f, .3f, 4.2f), gold, false);
        Fun(s, "piano", new Vector3(11.9f, .29f, -2.0f), 215, true, .92f); Fun(s, "mic", new Vector3(9.1f, .29f, -3.1f), 200); Fun(s, "speaker", new Vector3(7.35f, .29f, -1.2f), 200, true); Fun(s, "speaker", new Vector3(13f, .29f, -4.2f), 215, true); Art.Neon(Kit.Node(s, new Vector3(9.6f, 3.3f, -.72f), "t", new Vector3(0, 180, 0)).transform, Vector3.zero, "SAKURA AO VIVO", .34f, Kit.Hex("ff9fd0"));
        Kit.Cone(s, new Vector3(9.1f, 4.2f, -4.2f), .09f, .05f, .22f, Kit.Mat(Art.Black, .5f), new Vector3(35, 0, 0)); var l = Kit.Lamp(d, new Vector3(9.1f, 4.1f, -4.3f), Kit.Hex("ffd8ee"), 7, 3.6f, true); l.type = LightType.Spot; l.spotAngle = 50; l.transform.LookAt(d.TransformPoint(new Vector3(9.5f, .6f, -2.3f))); Kit.Lamp(d, new Vector3(11.4f, 2.8f, -1.8f), Kit.Hex("c07aff"), 5, 1.4f);
        var g = Girl.Spawn("ped08", d, new Vector3(9.05f, .29f, -2.78f), 195, Pose.Dance); if (g) g.lookAtPlayer = false; // the music comes from Jukebox
    }

    // ---------- lounge with the big aquarium ----------
    static void Lounge(Transform s, Transform d)
    {
        Fun(s, "sofa", new Vector3(-13.05f, .03f, -17.6f), 90, true); Fun(s, "sofa", new Vector3(-10.9f, .03f, -20.5f), 0, true, .95f); Fun(s, "table", new Vector3(-11.3f, .03f, -18.2f), 0, true); for (int i = 0; i < 2; i++) { Kit.Cone(s, new Vector3(-11.4f + i * .25f, .6f, -18.2f + i * .1f), .03f, .042f, .14f, Kit.Glass(new Color(1, .7f, .85f, .5f))); }
        var a = Kit.Node(s, new Vector3(-9.9f, 0, -14.7f), "aquario").transform; Kit.Box(a, new Vector3(0, .4f, 0), new Vector3(3.3f, .8f, .8f), Wood); foreach (float y in new[] { .06f, .8f }) Kit.Box(a, new Vector3(0, y, 0), new Vector3(3.36f, .05f, .86f), Art.Gold, false); for (int i = 0; i < 4; i++) foreach (int q in new[] { -1, 1 }) Kit.Box(a, new Vector3(-1.2f + i * .8f, .42f, q * .405f), new Vector3(.68f, .54f, .02f), Art.Gold, false); Fun(a, "coral", new Vector3(0, .82f, 0)); Kit.Box(a, new Vector3(0, 1.4f, 0), new Vector3(3.2f, 1.2f, .72f), Kit.Glass(new Color(.35f, .75f, .95f, .20f))); Kit.Box(a, new Vector3(0, 2.04f, 0), new Vector3(3.36f, .12f, .86f), Wood, false); Kit.Box(a, new Vector3(0, 1.975f, 0), new Vector3(3.1f, .02f, .6f), Kit.Glow(Kit.Hex("9fe8ff"), 1.7f), false); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Kit.Box(a, new Vector3(x * 1.63f, 1.4f, z * .38f), new Vector3(.05f, 1.2f, .05f), Art.Gold, false);
        Kit.Lamp(d, new Vector3(-9.9f, 1.6f, -14.7f), Kit.Hex("6fd8ff"), 4.2f, 1.6f); var f = Kit.Node(d, new Vector3(-9.9f, 1.4f, -14.7f), "fish").AddComponent<Fish>(); f.Fill(16, new Vector3(1.4f, .42f, .26f));
        Art.Hit(d, new Vector3(-9.9f, 1.2f, -14.7f), new Vector3(3.3f, 2.2f, .9f), () => "[E] Olhar os peixinhos", _ => Game.I.Say(new[] { "O peixe laranja se chama Radiador. Ninguém sabe por quê.", "Eles também não sabem se é dia ou noite aqui dentro.", "Um deles está claramente contando cartas.", "Paz, borbulhas e um motorzinho de aquário em perfeito estado." }[Random.Range(0, 4)], Kit.Hex("8fe0ff")));
    }

    // ---------- bar ----------
    static void BarCounter(Transform stat, Transform dyn)
    {
        Vector3 at = new Vector3(11.8f, 0, -9), yaw = new Vector3(0, -90, 0); Transform s = Kit.Node(stat, at, "bar", yaw).transform, d = Kit.Node(dyn, at, "bar", yaw).transform, p = s; Material gold = Art.Gold, wood = Wood;
        Kit.Box(p, new Vector3(0, .52f, 0), new Vector3(7.6f, 1.04f, .5f), wood); Kit.Box(p, new Vector3(0, 1.075f, .04f), new Vector3(7.8f, .06f, .72f), Marble, false); Kit.Box(p, new Vector3(0, 1.04f, .39f), new Vector3(7.8f, .02f, .03f), gold, false); Kit.Box(p, new Vector3(0, .985f, .3f), new Vector3(7.7f, .03f, .05f), Art.PinkGlow, false); for (int i = 0; i < 7; i++) { Kit.Box(p, new Vector3(-3.24f + i * 1.08f, .54f, .26f), new Vector3(.94f, .72f, .03f), gold, false); Kit.Box(p, new Vector3(-3.24f + i * 1.08f, .54f, .268f), new Vector3(.9f, .68f, .03f), Kit.Mat(Art.PlumL, .5f), false); Art.Flower(p, new Vector3(-3.24f + i * 1.08f, .54f, .29f), .16f, gold, Art.PinkGlow); }
        Kit.Cyl(p, new Vector3(0, .2f, .42f), .025f, 7.6f, gold, new Vector3(0, 0, 90)); for (int i = 0; i < 6; i++) Fun(p, "stool", new Vector3(-3.1f + i * 1.24f, .02f, .85f), i * 9 - 20, false, 1.12f);
        Kit.Box(p, new Vector3(0, .5f, -1.62f), new Vector3(7.6f, 1, .5f), wood); Kit.Box(p, new Vector3(0, 1.02f, -1.6f), new Vector3(7.7f, .05f, .56f), Marble, false); Kit.Box(p, new Vector3(0, 2.1f, -1.83f), new Vector3(7.4f, 2.1f, .04f), Kit.Mat(Kit.Hex("c8a8c8"), .97f, .95f, null, 0), false); for (int i = 0; i < 5; i++) { Kit.Box(p, new Vector3(-3.76f + i * 1.88f, 2.1f, -1.68f), new Vector3(.12f, 2.2f, .34f), wood, false); Kit.Box(p, new Vector3(-3.76f + i * 1.88f, 2.1f, -1.505f), new Vector3(.03f, 2.2f, .012f), gold, false); } Kit.Box(p, new Vector3(0, 3.24f, -1.66f), new Vector3(7.8f, .16f, .42f), wood, false); Kit.Box(p, new Vector3(0, 3.15f, -1.46f), new Vector3(7.8f, .02f, .03f), gold, false);
        foreach (float y in new[] { 1.68f, 2.34f }) { Kit.Box(p, new Vector3(0, y, -1.68f), new Vector3(7.4f, .03f, .28f), Kit.Glass(new Color(1, .85f, .92f, .35f)), false); Kit.Box(p, new Vector3(0, y - .022f, -1.8f), new Vector3(7.4f, .02f, .02f), Kit.Glow(Kit.Hex("ffb0d8"), 1.6f), false); } for (int k = 0; k < 3; k++) for (int i = 0; i < 7; i++) Fun(p, "bottles", new Vector3(-3.18f + i * 1.06f, k == 0 ? 1.045f : k == 1 ? 1.695f : 2.355f, -1.66f), (i + k) % 2 * 180);
        Fun(p, "tap", new Vector3(1.6f, 1.105f, -.04f), 180); for (int i = 0; i < 5; i++) Kit.Cone(p, new Vector3(2.4f + i * .11f, 1.165f, -.08f - i % 2 * .09f), .028f, .038f, .12f, Kit.Glass(new Color(.8f, .9f, 1, .3f))); Kit.Box(p, new Vector3(-2.6f, 1.29f, -.08f), new Vector3(.4f, .36f, .3f), Kit.Mat(Kit.Hex("c0c6d0"), .8f, .7f), false); Kit.Box(p, new Vector3(-2.6f, 1.49f, -.08f), new Vector3(.44f, .04f, .34f), Kit.Mat(Art.Red, .5f), false); foreach (float x in new[] { -2.7f, -2.5f }) Kit.Cyl(p, new Vector3(x, 1.25f, .09f), .012f, .06f, Kit.Mat(Art.Black, .5f)); Art.Text(s, new Vector3(-2.6f, 1.4f, .075f), "CAFÉ", .06f, Art.Red); for (int i = 0; i < 3; i++) Kit.Cone(p, new Vector3(-1.9f + i * .16f, 1.14f, 0), .025f, .036f, .06f, Kit.Mat(Color.white, .7f));
        Art.Neon(s, new Vector3(0, 3.7f, -1.62f), "BAR DA MIKA", .42f, Kit.Hex("ff9fd0")); foreach (float x in new[] { -2.4f, 0, 2.4f }) { Kit.Cyl(p, new Vector3(x, 3.6f, .05f), .008f, 1.6f, gold, null, false, 6); Kit.Cone(p, new Vector3(x, 2.72f, .05f), .17f, .05f, .2f, gold); Kit.Ball(p, new Vector3(x, 2.63f, .05f), Vector3.one * .1f, Kit.Glow(Kit.Hex("ffe0a8"), 2.2f)); Kit.Lamp(d, new Vector3(x, 2.4f, .15f), Kit.Hex("ffcf90"), 3.2f, 1.2f); }
        Bar.girl = Npc.Place("mika", d, new Vector3(-.6f, 0, -.72f), 0, Pose.Lean).girl;
        Art.Hit(d, new Vector3(1.6f, .8f, 0), new Vector3(4.4f, 1.6f, .7f), () => "[E] Pedir um guaraná gelado (R$ 8)", _ =>
        {
            if (Game.I.hunger <= 0) { Bar.Say("Você já tá cheia, amiga! Volta quando der sede.", "Fun"); return; } if (!Game.I.Pay(8, "Guaraná no bar")) { Bar.Say("Sem trocado? Relaxa, a água é por conta da casa!", "Sorrow"); return; }
            Game.I.hunger = Mathf.Max(0, Game.I.hunger - 10); Sfx.Play("pop"); StoryBus.Fire("bar_guarana", 1); Bar.Any("Joy", "Um guaraná trincando! Zero álcool, cem por cento Brasil!", "Saúúúde! Bom pra gente, ruim pra carburador.", "Prontinho! As bolhinhas são cortesia.", "Esse aqui tem brilho extra. É o gelo. Mas é brilho!");
        }, 2.8f);
    }

    // ---------- cashier ----------
    static void Cashier(Transform stat, Transform dyn)
    {
        Vector3 at = new Vector3(11.1f, 0, -19.5f); Transform s = Kit.Node(stat, at, "cashier").transform; var g = Kit.Node(s, Vector3.zero, "cage"); var p = g.transform; Material gold = Art.Gold, wood = Art.WoodM;
        Kit.Box(p, new Vector3(0, .52f, 0), new Vector3(4, 1.04f, .5f), wood); Kit.Box(p, new Vector3(0, 1.07f, .05f), new Vector3(4.1f, .06f, .66f), Art.Marble, false); Kit.Box(p, new Vector3(0, .55f, .26f), new Vector3(3.7f, .72f, .03f), Kit.Mat(Art.PlumL, .5f), false); Art.Flower(p, new Vector3(0, .55f, .3f), .26f, gold, Art.PinkGlow); Kit.Box(p, new Vector3(0, 3.02f, 0), new Vector3(4.2f, .6f, .4f), wood, false); foreach (float y in new[] { 2.72f, 3.32f }) Kit.Box(p, new Vector3(0, y, 0), new Vector3(4.24f, .04f, .44f), gold, false);
        foreach (int q in new[] { -1, 1 }) Kit.Box(p, new Vector3(q * 1.96f, 1.6f, 0), new Vector3(.14f, 3.2f, .3f), wood); Kit.Box(p, new Vector3(-1.97f, 1.4f, -1.1f), new Vector3(.08f, 2.8f, 2.1f), wood); for (int i = 0; i < 24; i++) { float x = -1.8f + i * .1565f; if (Mathf.Abs(x) < .4f) { Kit.Cyl(p, new Vector3(x, 2.25f, 0), .011f, .9f, gold, null, false, 8); continue; } Kit.Cyl(p, new Vector3(x, 1.91f, 0), .011f, 1.62f, gold, null, false, 8); } Kit.Box(p, new Vector3(0, 1.8f, 0), new Vector3(3.8f, .03f, .03f), gold, false);
        // safe, money and the self-service screen
        Kit.Box(p, new Vector3(1, .75f, -1.7f), new Vector3(1, 1.5f, .7f), Kit.Mat(Kit.Hex("5d6478"), .6f, .5f)); Kit.Cyl(p, new Vector3(1, .85f, -1.33f), .17f, .05f, gold, new Vector3(90, 0, 0)); for (int i = 0; i < 4; i++) Kit.Box(p, new Vector3(-1.3f + i * .24f, 1.14f, -.08f), new Vector3(.17f, .06f + .03f * (i % 3), .08f), Kit.Mat(i % 2 == 0 ? Kit.Hex("6fae7c") : Kit.Hex("e0b06a"), .15f), false); Kit.Box(p, new Vector3(0, 1.32f, -.02f), new Vector3(.6f, .4f, .04f), Kit.Mat(Art.Black, .6f), false, new Vector3(-12, 0, 0)); Kit.Box(p, new Vector3(0, 1.32f, .004f), new Vector3(.54f, .34f, .02f), Kit.Glow(Kit.Hex("5fd0e8"), .7f), false, new Vector3(-12, 0, 0)); Art.Merge(g);
        Art.Neon(s, new Vector3(0, 3.02f, .22f), "CAIXA", .34f, Kit.Hex("ffe08a")); Kit.Text(s, new Vector3(0, 1.32f, .03f), "SALDO", .09f, Art.Plum, new Vector3(12, 180, 0));
        Art.Hit(Kit.Node(dyn, at, "cashier").transform, new Vector3(0, 1.1f, .05f), new Vector3(4, 2.2f, .62f), () => "[E] Ver meu saldo no cassino", _ => { Sfx.Play("tick"); Game.I.Say(net == 0 ? "Caixa: nenhum ganho ou perda por enquanto." : net > 0 ? "Caixa: você está ganhando " + Game.Brl(net) + ". Que tal parar por aqui?" : "Caixa: você já perdeu " + Game.Brl(-net) + ". Jogue com responsabilidade!", net >= 0 ? UI.Green : UI.Yellow); });
    }

    // ---------- prizes ----------
    static void Prizes(Transform stat, Transform dyn, Talker bia)
    {
        Vector3 at = new Vector3(5f, 0, -19.1f); Transform s = Kit.Node(stat, at, "prizes").transform, d = Kit.Node(dyn, at, "prizes").transform; var g = Kit.Node(s, Vector3.zero, "counter"); var p = g.transform; Material gold = Art.Gold, wood = Art.WoodM;
        Kit.Box(p, new Vector3(0, .25f, 0), new Vector3(4.6f, .5f, .6f), wood); Kit.Box(p, new Vector3(0, .5f, 0), new Vector3(4.64f, .03f, .64f), Art.PinkGlow, false); Kit.Box(p, new Vector3(0, .53f, 0), new Vector3(4.5f, .03f, .54f), Kit.Mat(Art.Cream, .4f), false); Kit.Box(p, new Vector3(0, 1.07f, 0), new Vector3(4.6f, .04f, .6f), gold, false); Kit.Box(p, new Vector3(0, .8f, 0), new Vector3(4.56f, .5f, .56f), Kit.Glass(new Color(.8f, .7f, .85f, .16f)), false);
        foreach (int q in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Kit.Box(p, new Vector3(q * 2.28f, .8f, z * .28f), new Vector3(.04f, .56f, .04f), gold, false); for (int i = 0; i < 6; i++) Decor.Chibi(p, new Vector3(1.8f - i * .72f, .545f, .02f), .4f, i);
        // gift shelves on the wall
        Kit.Box(p, new Vector3(0, 1.75f, -2.52f), new Vector3(4.8f, 2.6f, .06f), Kit.Mat(Art.PlumL, .4f), false); for (int k = 0; k < 3; k++) { float y = .95f + k * .75f; Kit.Box(p, new Vector3(0, y, -2.36f), new Vector3(4.8f, .05f, .34f), wood, false); for (int i = 0; i < 6; i++) { float x = -2 + i * .8f, h = .26f + (i * 5 + k * 3) % 4 * .05f; if ((i + k) % 2 == 0) { Decor.Chibi(p, new Vector3(x, y + .025f, -2.36f), .46f, (i + k * 2) % 6); continue; } var box = Kit.Mat(new[] { Art.Pink, Art.Violet, Kit.Hex("ffe08a"), Kit.Hex("7fd8e8") }[(i + k) % 4], .4f); Kit.Box(p, new Vector3(x, y + .025f + h / 2, -2.36f), new Vector3(.3f, h, .24f), box, false); Kit.Box(p, new Vector3(x, y + .025f + h / 2, -2.36f), new Vector3(.05f, h + .01f, .25f), Kit.Mat(Color.white, .4f), false); Kit.Torus(p, new Vector3(x, y + .06f + h, -2.36f), .035f, .012f, Kit.Mat(Color.white, .4f), new Vector3(90, 0, 0)); } }
        Art.Merge(g); Art.Neon(s, new Vector3(0, 3.4f, -2.45f), "PRÊMIOS DA CASA", .34f, Kit.Hex("9ff3ff")); for (int i = 0; i < 6; i++) Art.Text(s, new Vector3(1.8f - i * .72f, 1.07f, .305f), "R$ " + PrizePanel.Price[i], .045f, Art.Plum);
        bia.girl = Girl.Spawn("ped10", d, new Vector3(0, 0, -.95f), 0, Pose.Wave); var panel = new PrizePanel(bia); Art.Hit(d, new Vector3(0, .55f, 0), new Vector3(4.64f, 1.1f, .64f), () => "[E] Trocar dinheiro por chibis", _ => { Game.I.Open(panel); bia.Any("Joy", "Oi oi! Chibis fresquinhas, zero quilômetro!", "Leva uma! Fica linda no painel do carro.", "Dizem que a coleção completa dá sorte. Dizem."); });
    }
}

/// A small school of fish swimming inside a box.
public class Fish : MonoBehaviour
{
    Transform[] f; Vector3 box; Vector3[] c; float[] sp, ph; public void Fill(int n, Vector3 half) { box = half; f = new Transform[n]; c = new Vector3[n]; sp = new float[n]; ph = new float[n]; for (int i = 0; i < n; i++) { f[i] = Kit.Model("Models/fun/fish", transform, Vector3.zero, 0, Random.Range(.7f, 1.5f)).transform; c[i] = new Vector3(Random.Range(-.5f, .5f) * half.x, Random.Range(-.8f, .8f) * half.y, Random.Range(-.4f, .4f) * half.z); sp[i] = Random.Range(.18f, .5f) * (Random.value < .5f ? 1 : -1); ph[i] = Random.value * 9; } }
    void Update() { for (int i = 0; i < f.Length; i++) { float t = Time.time * sp[i] + ph[i]; var p = At(i, t); var d = At(i, t + .06f * Mathf.Sign(sp[i])) - p; f[i].localPosition = p; if (d.sqrMagnitude > 1e-8f) f[i].localRotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, Mathf.Sin(Time.time * 9 + ph[i]) * 9, 0); } }
    Vector3 At(int i, float t) { return new Vector3(Mathf.Clamp(c[i].x + Mathf.Sin(t) * box.x * .62f, -box.x, box.x), c[i].y + Mathf.Sin(t * 1.7f) * .05f, Mathf.Clamp(c[i].z + Mathf.Cos(t) * box.z * .6f, -box.z, box.z)); }
}

/// Buy the collectable figurines.
public class PrizePanel : IPanel
{
    static readonly string[] ids = { "chibi_hana", "chibi_mika", "chibi_sakura", "chibi_luna", "chibi_yuki", "chibi_bia" }, names = { "Hana", "Mika", "Sakura", "Luna", "Yuki", "Bia" }; public static readonly int[] Price = { 400, 650, 2500, 1800, 1300, 900 };
    static readonly string[] desc = { "Com regador de óleo", "Com bandeja de guaraná", "Edição ouro da roleta", "Embaralha de verdade*", "Com cachecol de inverno", "Com laço de presente" }; readonly Talker bia; public PrizePanel(Talker t) { bia = t; }
    public void OnClose() { }
    public void Draw()
    {
        Art.Frame(new Rect(260, 70, 1400, 940), "Prêmios da Casa"); UI.Text(new Rect(300, 170, 1320, 80), bia.line, Art.St(30, false), UI.Cream);
        for (int i = 0; i < 6; i++)
        {
            var r = new Rect(300 + i % 3 * 446, 300 + i / 3 * 336, 428, 320); bool own = Game.I.collected.Contains(ids[i]); UI.Rect(r, own ? UI.Green : Art.GoldC); UI.Rect(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), Kit.Hex("371540")); var f = Girl.Portrait(ids[i].Substring(6)); var q = new Rect(r.x + 16, r.y + 16, 170, 200); UI.Rect(q, Kit.Hex("ffd9e8")); if (f) GUI.DrawTexture(q, f, ScaleMode.ScaleAndCrop); else UI.Text(q, "\u2665", Art.St(110), Art.Pink);
            UI.Text(new Rect(r.x + 200, r.y + 20, 214, 40), "Chibi " + names[i], Art.St(28, true, TextAnchor.MiddleLeft), UI.Pink); UI.Text(new Rect(r.x + 200, r.y + 66, 214, 80), desc[i], Art.St(22, false, TextAnchor.UpperLeft), UI.Cream); UI.Text(new Rect(r.x + 200, r.y + 160, 214, 50), "R$ " + Price[i], Art.St(34, true, TextAnchor.MiddleLeft), UI.Yellow);
            if (UI.Button(new Rect(r.x + 16, r.y + 234, r.width - 32, 68), own ? "Já é sua!" : "Comprar", true, !own))
            {
                if (Game.I.Pay(Price[i], "Chibi " + names[i])) { Game.I.collected.Add(ids[i]); Sfx.Play("win"); int left = 0; foreach (var c in ids) if (!Game.I.collected.Contains(c)) left++; bia.Say(left == 0 ? "Você completou a coleção! Lendária!" : "Embrulhei com carinho! Faltam " + left + ".", "Joy"); } else bia.Say("Hmm, falta um dinheirinho. Conserta mais um motor e volta!", "Sorrow");
            }
        }
        UI.Text(new Rect(300, 968, 1320, 32), "* não embaralha de verdade", Art.St(18, false), new Color(1, 1, 1, .5f));
    }
}

/// Furniture used in several places.
public static class Decor
{
    public static void Stool(Transform p, Vector3 at, float h)
    {
        Material gold = Art.Gold, seat = Kit.Mat(Kit.Hex("c23a7a"), .35f); Kit.Cyl(p, at + new Vector3(0, .02f, 0), .19f, .04f, gold, null, false, 18); Kit.Cyl(p, at + new Vector3(0, h / 2, 0), .025f, h - .05f, gold, null, false, 10); Kit.Torus(p, at + new Vector3(0, h * .36f, 0), .13f, .01f, gold); Kit.Cyl(p, at + new Vector3(0, h - .03f, 0), .17f, .04f, gold, null, false, 18); Kit.Ball(p, at + new Vector3(0, h + .01f, 0), new Vector3(.38f, .12f, .38f), seat);
    }
    public static void Column(Transform s, Vector3 at)
    {
        var g = Kit.Node(s, at, "column"); var p = g.transform; Material gold = Art.Gold; Kit.Box(p, new Vector3(0, .14f, 0), new Vector3(.8f, .28f, .8f), Art.WoodM); Kit.Cyl(p, new Vector3(0, 2.3f, 0), .28f, 4.4f, Art.Marble, null, true, 28); Kit.Torus(p, new Vector3(0, .32f, 0), .29f, .05f, gold); Kit.Torus(p, new Vector3(0, 1.3f, 0), .285f, .02f, gold); Kit.Torus(p, new Vector3(0, 3.85f, 0), .29f, .035f, gold); Kit.Cone(p, new Vector3(0, 4.08f, 0), .28f, .44f, .36f, gold, null, 28); Kit.Box(p, new Vector3(0, 4.3f, 0), new Vector3(.95f, .1f, .95f), Art.WoodM, false); Kit.Torus(p, new Vector3(0, 3.76f, 0), .3f, .018f, Art.PinkGlow); Art.Merge(g);
    }
    public static void Chandelier(Transform s, Vector3 at)
    {
        var g = Kit.Node(s, at, "chandelier"); var p = g.transform; Material gold = Art.Gold, crystal = Kit.Glass(new Color(1, .85f, .95f, .4f)), bulb = Kit.Glow(Kit.Hex("ffe0b0"), 2.2f); Kit.Cyl(p, new Vector3(0, .45f, 0), .025f, .8f, gold); Kit.Ball(p, Vector3.zero, new Vector3(.3f, .36f, .3f), gold); Kit.Torus(p, new Vector3(0, -.02f, 0), .8f, .022f, gold); Kit.Torus(p, new Vector3(0, .24f, 0), .42f, .016f, gold); Kit.Cone(p, new Vector3(0, -.26f, 0), .01f, .13f, .24f, crystal, null, 8);
        for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; Vector3 o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); if (i % 2 == 0) Kit.Pipe(p, new[] { o * .1f, o * .35f + Vector3.down * .1f, o * .65f + Vector3.down * .08f, o * .8f }, .012f, gold, 6); Kit.Cyl(p, o * .8f + Vector3.up * .06f, .022f, .1f, Kit.Mat(Art.Cream, .4f), null, false, 8); Kit.Ball(p, o * .8f + Vector3.up * .15f, new Vector3(.05f, .09f, .05f), bulb); Kit.Cone(p, o * .8f + Vector3.down * .13f, .004f, .03f, .15f, crystal, null, 6); Kit.Cone(p, o * .42f + Vector3.up * .15f, .004f, .025f, .14f, crystal, null, 6); } Art.Merge(g);
    }
    public static void Pendant(Transform s, Vector3 at) { var g = Kit.Node(s, at, "pendant"); var p = g.transform; Kit.Cyl(p, new Vector3(0, .4f, 0), .012f, .6f, Art.Gold, null, false, 8); Art.Flower(p, Vector3.zero, .3f, Kit.Glow(Kit.Hex("ffb6d6"), 1.5f), Kit.Glow(Kit.Hex("ffe0a0"), 2)); Kit.Torus(p, Vector3.zero, .36f, .014f, Art.Gold, new Vector3(90, 0, 0)); Kit.Torus(p, Vector3.zero, .36f, .014f, Art.Gold, new Vector3(0, 0, 90)); Art.Merge(g); }
    public static void Rope(Transform s, Vector3 a, Vector3 b, int posts)
    {
        var g = Kit.Node(s, a, "rope"); var p = g.transform; b -= a; for (int i = 0; i < posts; i++)
        {
            Vector3 q = b * i / (posts - 1f); Kit.Cyl(p, q + Vector3.up * .02f, .16f, .04f, Art.Gold); Kit.Cyl(p, q + Vector3.up * .48f, .022f, .92f, Art.Gold, null, true, 12); Kit.Ball(p, q + Vector3.up * .97f, Vector3.one * .08f, Art.Gold); if (i == 0) continue;
            var pts = new Vector3[11]; for (int k = 0; k < 11; k++) { float u = k / 10f; pts[k] = Vector3.Lerp(b * (i - 1) / (posts - 1f), q, u) + Vector3.up * (.88f - .9f * u * (1 - u)); } Kit.Pipe(p, pts, .022f, Kit.Mat(Kit.Hex("b0265f"), .2f));
        }
        var c = g.AddComponent<BoxCollider>(); c.center = b / 2 + Vector3.up * .5f; c.size = new Vector3(Mathf.Abs(b.x) + .1f, 1, Mathf.Abs(b.z) + .1f); Art.Merge(g);
    }
    public static void Planter(Transform s, Vector3 at)
    {
        var g = Kit.Node(s, at, "planter"); var p = g.transform; Kit.Cone(p, new Vector3(0, .25f, 0), .18f, .25f, .5f, Art.Gold); Kit.Cyl(p, new Vector3(0, .5f, 0), .225f, .02f, Kit.Mat(Kit.Hex("3a2418"), 0)); Material leaf = Kit.Mat(Kit.Hex("3f8a4f"), .35f), bloom = Kit.Mat(Kit.Hex("ff9cc8"), .3f, 0, Art.Pink * .15f); var c = g.AddComponent<BoxCollider>(); c.center = Vector3.up * .5f; c.size = new Vector3(.45f, 1, .45f);
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .1f + i % 3 * .04f, h = .75f + i % 4 * .13f; Kit.Ball(p, new Vector3(Mathf.Sin(a) * r, h, Mathf.Cos(a) * r), new Vector3(.12f, .55f, .035f), leaf, new Vector3(22 + i % 3 * 10, a * Mathf.Rad2Deg, 0)); if (i % 2 == 0) Kit.Ball(p, new Vector3(Mathf.Sin(a) * (r + .07f), h + .24f, Mathf.Cos(a) * (r + .07f)), new Vector3(.11f, .08f, .11f), bloom); }
        if (s.name != "facade") Art.Merge(g);
    }
    public static void Poster(Transform s, Vector3 at, float yaw, string id, float height, int variant = 0)
    {
        var tex = Girl.Poster(id, variant); if (!tex) return; float w = height * tex.width / Mathf.Max(1f, tex.height); var g = Kit.Node(s, at, "poster", new Vector3(0, yaw, 0)); Kit.Box(g.transform, new Vector3(0, 0, .02f), new Vector3(w + .14f, height + .14f, .05f), Art.Gold, false); Kit.Box(g.transform, new Vector3(0, height / 2 + .12f, .06f), new Vector3(w * .7f, .03f, .05f), Art.PinkGlow, false); Kit.Card(g.transform, new Vector3(0, 0, .052f), new Vector2(w, height), Kit.TexMat(tex, .4f, null, null, Color.white * .3f), new Vector3(0, 180, 0));
    }
    /// Small figurine on a stand, facing +Z; k picks the girl (hana, mika, sakura, luna, yuki, bia).
    public static void Chibi(Transform parent, Vector3 at, float h, int k)
    {
        var g = Kit.Node(parent, at, "chibi"); var p = g.transform; p.localScale = Vector3.one * h; string[] hair = { "a86a4a", "f3b04e", "ff9cc4", "5a4a9a", "cfe4f5", "4f8a5a" }, dress = { "ffe08a", "ff6f61", "e0459a", "2f2a55", "7fb8e8", "ff9f5a" }; Material hm = Kit.Mat(Kit.Hex(hair[k]), .5f, 0, null, 0), dm = Kit.Mat(Kit.Hex(dress[k]), .4f, 0, null, 0), skin = Kit.Mat(Kit.Hex("ffe0d0"), .3f, 0, null, 0), ink = Kit.Mat(Kit.Hex("2b1b2b"), .8f, 0, null, 0);
        Kit.Cyl(p, new Vector3(0, .03f, 0), .3f, .06f, Art.Gold, null, false, 16); Kit.Cone(p, new Vector3(0, .26f, 0), .2f, .08f, .28f, dm, null, 14); Kit.Ball(p, new Vector3(0, .62f, 0), new Vector3(.48f, .44f, .44f), skin); Kit.Ball(p, new Vector3(0, .68f, -.045f), new Vector3(.56f, .5f, .48f), hm); Kit.Ball(p, new Vector3(0, .8f, .1f), new Vector3(.46f, .16f, .28f), hm, new Vector3(20, 0, 0));
        foreach (int q in new[] { -1, 1 }) { Kit.Ball(p, new Vector3(q * .1f, .6f, .205f), new Vector3(.065f, .1f, .04f), ink); Kit.Ball(p, new Vector3(q * .16f, .33f, .03f), new Vector3(.08f, .2f, .08f), skin, new Vector3(0, 0, q * 28)); Kit.Cyl(p, new Vector3(q * .06f, .1f, 0), .035f, .12f, skin, null, false, 8); if (k == 0 || k == 2 || k == 5) Kit.Ball(p, new Vector3(q * .3f, k == 5 ? .8f : .52f, -.04f), k == 5 ? Vector3.one * .18f : new Vector3(.14f, .4f, .14f), hm, new Vector3(0, 0, q * 14)); else Kit.Ball(p, new Vector3(q * .2f, .45f, -.1f), new Vector3(.16f, .5f, .16f), hm); }
    }
}
