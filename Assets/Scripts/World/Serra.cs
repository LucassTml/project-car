using System;
using System.Collections.Generic;
using UnityEngine;

/// The mountain: woods, the viewpoint with its giant capybara, the waterfall and its bridge, Lara's family farm.
public static class Serra
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }
    public static readonly Vector3 Mirante = new Vector3(-530, 70.5f, 222), Farm = new Vector3(-206, .35f, 214), Falls = new Vector3(-586, 62.6f, 122); public static Transform Scope;
    public static void Plan() { Woods(); Viewpoint(); Waterfall(); Sitio(); RoadSide(); }

    // ---------- woods in four parts ----------
    static void Woods()
    {
        foreach (var q in new[] { new Vector4(-672, -430, 60, 330), new Vector4(-430, -200, 60, 330), new Vector4(-672, -430, -250, 60), new Vector4(-430, -60, -250, 60) })
        {
            var a = Region.New("mata" + q.x + "_" + q.z, (q.x + q.y) / 2, (q.z + q.w) / 2, 150, 640); a.cell = 80; float area = (q.y - q.x) * (q.w - q.z); int want = (int)(area / 150);
            for (int k = 0; k < 24; k++) a.Do(() =>
            {
                for (int i = 0; i < want / 24 * 2; i++)
                {
                    float x = Town.R(q.x + 2, q.y), z = Town.R(q.z, q.w); if (!Clear(x, z, 9) || Kit.Noise(x * .017f + 40, z * .017f) < Town.R(.28f, .62f)) continue; float y = Land.Y(x, z), rd = Land.RoadDist(x, z); if (y < 1.2f) continue; bool high = y > 38; int kind = high && Town.R(0, 1) < .5f ? 4 + (Town.R(0, 1) < .5f ? 1 : 0) : (int)Town.R(0, 3.99f);
                    if (rd < 24 && kind < 4 && Town.R(0, 1) < .55f) Town.Tree(a.st, new Vector3(x, y - .1f, z), Town.R(0, 1) < .55f ? 3 : Town.R(0, 1) < .5f ? 1 : 2, Town.R(1, 1.6f)); else Bits.Wild(a.st, new Vector3(x, y - .1f, z), kind, Town.R(.85f, 1.45f) * (rd > 60 ? 1.25f : 1), rd < 30);
                }
            });
            a.Do(() => { for (int i = 0; i < area / 1500; i++) { float x = Town.R(q.x, q.y), z = Town.R(q.z, q.w); if (Clear(x, z, 8) && (Land.Slope(x, z) > .35f || Town.R(0, 1) < .3f)) Bits.Rock(a.st, Land.P(x, z), Town.R(.8f, 3.4f), Land.RoadDist(x, z) < 40); } });
        }
    }
    /// Free of roads, water and the places people use.
    static bool Clear(float x, float z, float m)
    {
        if (BarnSites.Keep(x, z) || Vale.Used(x, z) || Fill.Home(x, z) || Land.RoadDist(x, z) < m || x > -205 && z > -84 && z < 210 || x > -230 && z > 200 || Land.StreamDist(x, z) < 5 && z < 130 || z < -196) return false; foreach (var q in new[] { new Vector3(-530, 222, 21), new Vector3(-206, 214, 27), new Vector3(-586, 116, 15), new Vector3(-592, 93, 13) }) if (new Vector2(x - q.x, z - q.y).magnitude < q.z) return false;
        // open view from the terrace towards the town and the sea
        float vx = x + 530, vz = z - 222; return !(vx > 0 && vx < 90 && vz < vx * .5f && vz > -120 && Land.Y(x, z) > 40) || Town.R(0, 1) < .12f;
    }
    // ---------- grass, flowers and signs along the road ----------
    static void RoadSide()
    {
        var r = Roads.Get("serra"); for (int part = 0; part < 4; part++)
        {
            float s0 = 60 + part * (r.Length - 90) / 4, s1 = s0 + (r.Length - 90) / 4; var m = r.At((s0 + s1) / 2, out _); var a = Region.New("beira" + part, m.x, m.z, 190, 60); a.cell = 28; for (int k = 0; k < 14; k++) a.Do(() => { for (int i = 0; i < 26; i++) { float s = Town.R(s0, s1); if (r.OnBridge(s)) continue; var p = r.Beside(s, (Town.R(0, 1) < .5f ? -1 : 1) * (r.half + 3.2f + Mathf.Pow(Town.R(0, 1), 2) * 11)); if (Land.StreamDist(p.x, p.z) < 4 && p.x < -330 && p.z < 130) continue; int q = (int)Town.R(0, 12); p.y = Land.Y(p.x, p.z) - .07f; Deco.Put(q < 7 ? "grass" : q < 9 ? "wild" : q == 9 ? "fern" : q == 10 ? "bush_flor" : "bush", a.st, p, Town.R(0, 360), Town.R(.8f, 1.7f)); } });
        }
        var g = Region.New("placas", -400, 40, 330, 200); var st = g.st; g.Do(() =>
        {
            Portal(g, r, 52, "SERRA DA CAPIVARA", "bem-vindo • reduza, respire, buzine na curva"); Board(st, r, 120, 1, 2.9f, "MIRANTE  1 km", "CACHOEIRA  1,2 km"); Board(st, r, 250, 1, 2.9f, "DESCE COM O MOTOR", "não com o freio"); Board(st, r, 610, 1, 3, "MIRANTE", "logo ali, à esquerda  ◄"); Board(st, r, 950, 1, 3.1f, "CACHOEIRA DO VÉU", "estacione no recuo  ►"); Board(st, r, r.Length - 210, 1, 2.7f, "PRAIA DO SOSSEGO", "sinta o cheiro de sal"); Board(st, r, r.Length - 60, -1, 2.9f, "SERRA DA CAPIVARA", "VILA KAWAII  1,9 km");
            for (int k = 1; k < 9; k++) { float s = k * 200; if (s > r.Length - 30 || r.OnBridge(s)) continue; var n = Kit.Node(st, r.Beside(s, r.half + 1.7f, -.1f), "km", new Vector3(0, r.Yaw(s), 0)).transform; Kit.Box(n, new Vector3(0, .5f, 0), new Vector3(.34f, 1, .1f), M("f2f0e8", .3f), false); Kit.Text(n, new Vector3(0, .78f, -.06f), "km", .1f, Color.black); Kit.Text(n, new Vector3(0, .55f, -.06f), (k * .2f).ToString("0.0").Replace('.', ','), .16f, Color.black); }
        });
        // two humps before the village and a rest place half way up
        g.Do(() => { var p = r.Beside(300, -(r.half + 3)); Town.Bench(st, new Vector3(p.x, Land.Y(p.x, p.z), p.z), r.Yaw(300) - 90); });
        g.Do(() => { float s = 480; var p = r.Beside(s, r.half + 3.4f); p.y = Land.Y(p.x, p.z); var n = Kit.Node(st, p, "capelinha", new Vector3(0, r.Yaw(s) + 90, 0)).transform; Bits.Bx(n, -.8f, .8f, -.3f, .5f, 0, 1.4f, M("c9c2b4")); Bits.Bx(n, -.65f, .65f, .5f, 1.9f, .15f, 1.3f, M("faf6ec"), true); Bits.Bx(n, -.35f, .35f, .75f, 1.6f, .1f, .16f, M("2f6fb0", .3f)); Kit.Cone(n, new Vector3(0, 2.25f, .7f), 1.05f, .03f, .75f, M("b5532f"), new Vector3(0, 45, 0), 4); Kit.Box(n, new Vector3(0, 2.8f, .7f), new Vector3(.05f, .5f, .05f), M("e0b84a", .7f, .8f), false); Kit.Box(n, new Vector3(0, 2.9f, .7f), new Vector3(.26f, .05f, .05f), M("e0b84a", .7f, .8f), false); Deco.Put("pot_flor", n, new Vector3(-.6f, .5f, -.1f), 0, .6f); Deco.Put("pot_flor", n, new Vector3(.6f, .5f, -.1f), 70, .6f); Kit.Text(n, new Vector3(0, .25f, -.02f), "S. Cristóvão, olhai pelos freios", .085f, Kit.Hex("2f3f6f")); });
    }
    static void Board(Transform st, RoadPath r, float s, int dir, float w, string a, string b) { Roads.Board(st, r.Beside(s, dir * (r.half + 2.4f + w * .3f), -.25f), r.Yaw(s) + (dir > 0 ? 0 : 180), w, a, b); }
    static void Portal(Region.Area a, RoadPath r, float s, string t, string sub)
    {
        var n = Kit.Node(a.st, r.At(s, out _), "portal", new Vector3(0, r.Yaw(s), 0)).transform; var wood = Kit.Pbr("wooden_planks", 1.3f, Kit.Hex("d9a877"), .8f); var st = Bits.RockMat; foreach (int k in new[] { -1, 1 }) { Bits.Bx(n, k * 6.3f - .7f, k * 6.3f + .7f, -.6f, 2.2f, -.7f, .7f, st, true); Bits.Bx(n, k * 6.3f - .3f, k * 6.3f + .3f, 2.2f, 6, -.3f, .3f, wood); } Bits.Bx(n, -7.4f, 7.4f, 5.6f, 5.95f, -.22f, .22f, wood); Bits.Bx(n, -4.6f, 4.6f, 4.35f, 5.45f, -.08f, .08f, M("5b3a22", .3f)); foreach (int k in new[] { 0, 1 }) { var e = new Vector3(0, k * 180, 0); float z = k == 0 ? -.1f : .1f; Kit.Text(n, new Vector3(0, 5.02f, z), t, .5f, Kit.Hex("ffe9b8"), e); Kit.Text(n, new Vector3(0, 4.58f, z), sub, .2f, Kit.Hex("ffd27a"), e); } foreach (float x in new[] { -4f, 4 }) Kit.Cyl(n, new Vector3(x, 5.5f, 0), .02f, .3f, M("2a2a2a"), null, false, 6); Region.Lamp(a, n.TransformPoint(new Vector3(0, 4.1f, -1.4f)), "ffd9a0", 11, 1.4f);
    }

    // ---------- viewpoint ----------
    static void Viewpoint()
    {
        var a = Region.New("mirante", -530, 222, 22, 420); var st = a.st; Vector3 o = Mirante; Vector3 P(float x, float z, float y = 0) { return o + new Vector3(x, y + .02f, z); }
        a.Do(() =>
        {
            Kit.Cyl(st, P(0, 0, -.35f), 13.2f, .8f, Buildings.Concrete, null, false, 40); var c = Kit.Node(st, P(0, 0, -.35f), "terraco"); var mc = c.AddComponent<MeshCollider>(); mc.sharedMesh = Kit.Frustum(1, 1, 40); c.transform.localScale = new Vector3(13.2f, .8f, 13.2f); Kit.Cyl(st, P(0, 0, .055f), 6.4f, .02f, Buildings.Caquinho, null, false, 40);
            // way in from the road
            var r = Roads.Get("serra"); float s = r.Nearest(o, out _); var e = r.Beside(s, -4.2f); var d = o - e; d.y = 0; var b = new MB(); var sd = Vector3.Cross(Vector3.up, d.normalized) * 7; var up = Vector3.up * .05f; b.Quad(e - sd * 1.2f + up, e + sd * 1.2f + up, o + sd * .9f + up * .8f, o - sd * .9f + up * .8f, Vector3.up); var m = b.Mesh(); Kit.MeshObj(st, m, Buildings.Concrete, Vector3.zero).AddComponent<MeshCollider>().sharedMesh = m;
        });
        a.Do(() => { var rail = M("e8e2d2", .3f); var top = M("2f8f83", .4f); for (int i = 0; i < 26; i++) { float t0 = -118 + i * 8.4f, t1 = t0 + 8.4f; Vector3 A = Q(t0), B = Q(t1); var mid = (A + B) / 2; float yaw = Quaternion.LookRotation(B - A).eulerAngles.y; Kit.Box(st, A + Vector3.up * .5f, new Vector3(.16f, 1.05f, .16f), rail, false, new Vector3(0, yaw, 0)); Kit.Box(st, mid + Vector3.up * 1.02f, new Vector3(.2f, .08f, (B - A).magnitude + .05f), top, false, new Vector3(0, yaw, 0)); foreach (float y in new[] { .3f, .65f }) Kit.Box(st, mid + Vector3.up * y, new Vector3(.05f, .06f, (B - A).magnitude), rail, false, new Vector3(0, yaw, 0)); var c = Kit.Node(st, mid + Vector3.up * .6f, "col", new Vector3(0, yaw, 0)).AddComponent<BoxCollider>(); c.size = new Vector3(.2f, 1.3f, (B - A).magnitude + .1f); }
            Vector3 Q(float deg) { float q = deg * Mathf.Deg2Rad; return o + new Vector3(Mathf.Cos(q - .35f), 0, Mathf.Sin(q - .35f)) * 12.6f; } });
        a.Do(() => { Kit.Cyl(st, P(-3, 3, .5f), 2.1f, 1, Kit.Pbr("brick_pavement_02", 1.6f), null, false, 8); Kit.Cyl(st, P(-3, 3, 1.03f), 2.2f, .1f, M("e8e2d2", .3f), null, false, 8); var c = Kit.Node(st, P(-3, 3, 1.7f), "col").AddComponent<BoxCollider>(); c.size = new Vector3(3.2f, 4, 3.6f); Deco.Put("capivara", st, P(-3, 3, 1.07f), 200, 1.25f); var q = Kit.Node(st, P(-3, 3), "placa", new Vector3(0, 20, 0)).transform; Bits.Bx(q, -.9f, .9f, .3f, .85f, -2.18f, -2.05f, M("6b4a22", .6f, .6f)); Kit.Text(q, new Vector3(0, .68f, -2.2f), "CAPIVARA MECÂNICA", .14f, Kit.Hex("ffe6a0")); Kit.Text(q, new Vector3(0, .46f, -2.2f), "obra do povo da vila, 1989", .09f, Kit.Hex("ffe6a0")); });
        a.Do(() =>
        {
            foreach (var t in new[] { new Vector3(8, -5, 60), new Vector3(9.8f, 3, 100), new Vector3(3, -10, 20) }) Town.Bench(st, P(t.x, t.y), t.z + 180); Deco.Prop("outdoor_table_chair_set_01", st, P(-7.5f, -5.5f), 30, 1, true); Deco.Prop("outdoor_table_chair_set_01", st, P(-3.5f, -9), 80, 1, true); Kit.Cyl(st, P(-10.4f, 1.5f, 3.6f), .05f, 7.2f, M("d9dde0", .6f, .6f), null, true, 10); Kit.Card(st, P(-9.6f, 1.5f, 6.5f), new Vector2(1.6f, 1.1f), Buildings.Flag, new Vector3(0, 0, 0)); Kit.Card(st, P(-9.6f, 1.52f, 6.5f), new Vector2(1.6f, 1.1f), Buildings.Flag, new Vector3(0, 180, 0));
            foreach (var t in new[] { new Vector2(-10, 6), new Vector2(-10.6f, -3), new Vector2(5, 11) }) { Deco.Prop("planter_box_01", st, P(t.x, t.y), t.x * 9); Deco.Put("bush_flor", st, P(t.x, t.y, .38f), 0, .8f); } Bits.Post(a, P(6, 9.5f), 200); Bits.Post(a, P(-6, -10.5f), 20);
        });
        a.Do(() => { var n = Bits.Hut(a, P(-8.6f, 8.2f), 120, 3.4f, 2.6f, "MILHO DA SERRA", "pamonha • curau • café coado", "3f7a3a"); Buildings.Sell(Buildings.Plate(n, new Vector3(-.7f, 1.16f, -.65f), "pamonha"), "Pamonha quentinha", 8, 30, 4, "Tainá", "taina", "Pamonha doce ou salgada? Essa briga divide famílias.", "Come olhando a vista. Rende mais.", "Milho daqui, vento de brinde."); Deco.Prop("pot_enamel_01", n, new Vector3(.4f, 1.15f, -.65f), 0, 1.2f); Deco.Prop("modified_thermos", n, new Vector3(1, 1.15f, -.65f)); Npc.Place("ped08", a.dyn, n.TransformPoint(new Vector3(0, .16f, .05f)), n.eulerAngles.y + 180, Pose.Idle, "taina"); });
        // coin telescope
        a.Do(() =>
        {
            var n = Kit.Node(a.dyn, P(11, -2.6f), "luneta", new Vector3(0, 105, 0)).transform; Kit.Cyl(n, new Vector3(0, .6f, 0), .07f, 1.2f, M("5a6a78", .5f, .6f), null, true, 12); Scope = Kit.Node(n, new Vector3(0, 1.32f, 0), "tubo").transform; Kit.Ball(Scope, Vector3.zero, new Vector3(.3f, .34f, .42f), M("2f6fb0", .5f, .3f)); foreach (int s in new[] { -1, 1 }) Kit.Cyl(Scope, new Vector3(s * .07f, .02f, .2f), .055f, .3f, M("1b1b20", .6f), new Vector3(90, 0, 0), false, 12); var h = Kit.Node(n, new Vector3(0, 1.3f, 0), "uso"); h.AddComponent<BoxCollider>().size = new Vector3(.5f, .6f, .6f);
            string[] see = { "Lá embaixo a oficina parece de brinquedo. Dá até vontade de guardar no bolso.", "Um navio no horizonte. Ou uma sujeira na lente. Vamos de navio.", "O Caramelo está dormindo no meio da rua. O trânsito respeita.", "Dá para ver a Casinha Azul na praia. Tem roupa no varal." }; int k = 0; Simple.On(h, () => "[E] Luneta (R$ 1,00)", p => { if (Game.I.Pay(1, "Luneta do mirante")) { StoryBus.Fire("luneta"); Game.I.Say(see[k++ % see.Length], UI.Cream); } });
        });
        SelfTest.Do["at_mirante"] = () => Game.I.player.Teleport(o + new Vector3(2, .3f, -4), 60);
    }

    // ---------- waterfall and bridge ----------
    static void Waterfall()
    {
        var a = Region.New("cachoeira", -582, 100, 30, 380); var st = a.st; var r = Roads.Get("serra"); a.Do(() =>
        {
            // bridge: deck under the asphalt, parapets, pillars, name plate
            var c = Kit.Pbr("concrete_wall_006", 2.2f, Kit.Hex("e9e4d6") * 1.3f, .7f); var b = r.bridges[0]; for (float s = b.x - 1; s < b.y + 1; s += 2.2f) { Vector3 p = r.At(s, out _), q = r.At(s + 2.2f, out _); var mid = (p + q) / 2; var rot = Quaternion.LookRotation(q - p); Kit.Box(st, mid + Vector3.down * .32f, new Vector3(11, .62f, 2.4f), c, false).transform.rotation = rot; foreach (int k in new[] { -1, 1 }) { var w = Kit.Box(st, mid + rot * new Vector3(k * 5.15f, .42f, 0), new Vector3(.3f, .9f, 2.35f), c, true); w.transform.rotation = rot; Kit.Box(st, mid + rot * new Vector3(k * 5.15f, .92f, 0), new Vector3(.42f, .12f, 2.4f), M("f2c12e", .3f), false).transform.rotation = rot; } }
            foreach (float s in new[] { b.x + 2.5f, b.y - 2.5f }) { var p = r.At(s, out _); foreach (int k in new[] { -1, 1 }) { var q = r.Beside(s, k * 3.4f); Kit.Cyl(st, new Vector3(q.x, p.y - 5, q.z), .6f, 9.4f, c, null, true, 14); } } var n = r.Beside(b.x - 2, r.half + 1.7f, -.2f); Roads.Board(st, n, r.Yaw(b.x - 2), 2.7f, "PONTE DO VÉU", "um carro de cada vez, por educação", "6b4a22");
        });
        a.Do(() => { for (int i = 0; i < 26; i++) { float t = i * 2.4f, q = Town.R(5.5f, 10); float x = -592 + Mathf.Cos(t) * q * 1.1f, z = 93 + Mathf.Sin(t) * q; if (Land.RoadDist(x, z) < 6) continue; Bits.Rock(st, Land.P(x, z), Town.R(1, 2.8f)); } foreach (int k in new[] { -1, 1 }) for (int i = 0; i < 7; i++) Bits.Rock(st, new Vector3(-600 - i * .8f, 54 + i * 5f, 93 + k * (4.4f + Town.R(0, 1.6f))), Town.R(3, 5)); });
        a.Do(() => { for (int i = 0; i < 30; i++) { float t = Town.R(0, 6.28f), q = Town.R(7, 15); float x = -590 + Mathf.Cos(t) * q, z = 97 + Mathf.Sin(t) * q; if (Land.RoadDist(x, z) < 7 || Land.StreamDist(x, z) < 4) continue; Deco.Put(i % 3 == 0 ? "fern" : i % 3 == 1 ? "bush" : "samambaia", st, Land.P(x, z, i % 3 == 2 ? .5f : -.05f), i * 50, Town.R(1, 2)); } Bits.Post(a, Land.P(-581.5f, 124), -120); Town.Bench(st, Land.P(-589, 119), 200); Deco.Prop("wooden_crate_02", st, Land.P(-590.5f, 123), 30); Buildings.Sign(Kit.Node(st, Land.P(-588.5f, 126.4f), "s", new Vector3(0, 20, 0)).transform, -1.75f, 1.75f, 1, 1.9f, 0, "CACHOEIRA DO VÉU", "2f6f66", "f4f0dc", "não alimente os micos (eles cobram)"); var sg = st.GetChild(st.childCount - 1); foreach (float x in new[] { -1.4f, 1.4f }) Kit.Box(sg, new Vector3(x, .65f, .06f), new Vector3(.1f, 2.4f, .1f), M("6b4a2c"), true); });
        a.Do(() =>
        {
            // spray at the foot of the fall and its sound
            var ps = new GameObject("nevoa").AddComponent<ParticleSystem>(); ps.transform.SetParent(a.dyn, false); ps.transform.position = new Vector3(-594.5f, 54.4f, 93); var m = ps.main; m.startLifetime = 2.6f; m.startSpeed = 1.1f; m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3.2f); m.startColor = new Color(.93f, .98f, 1, .13f); m.maxParticles = 90; m.gravityModifier = -.02f; var em = ps.emission; em.rateOverTime = 22; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(2, .4f, 6); ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(Kit.Sh("Particle")) { mainTexture = Kit.Tex("softdot", 32, 32, (x, y) => { float q = new Vector2(x - .5f, y - .5f).magnitude * 2; return new Color(1, 1, 1, Mathf.Clamp01(1 - q)); }, false) };
            var s = Sfx.Loop("hiss", ps.transform, Vector3.zero, .55f, 60); s.pitch = .38f;
        });
        SelfTest.Do["at_cachoeira"] = () => Game.I.player.Teleport(Land.P(-583, 108, .3f), 215);
    }

    // ---------- the farm ----------
    static void Sitio()
    {
        var a = Region.New("sitio", -206, 214, 26, 330); var st = a.st; Vector3 L(float x, float z, float y = 0) { return Land.P(Farm.x + x, Farm.z + z, y); }
        a.Do(() => { Buildings.House(st, -204, 221.4f, 0, 11, 8, 1, "f4efe2", "2f6fb0", 0); }); // front looks at the yard (south)
        a.Do(() => { // veranda with a hammock
            var w = M("2f6fb0", .3f); foreach (float x in new[] { -6.2f, -2.1f, 2.1f, 6.2f }) Kit.Cyl(st, L(2 + x, 7, 1.25f), .07f, 2.6f, w, null, true, 8); Kit.Box(st, L(2, 8.2f, 2.65f), new Vector3(13.4f, .1f, 3.2f), Buildings.RoofTile, false, new Vector3(-9, 0, 0)); Kit.Box(st, L(2, 8.2f, .06f), new Vector3(13, .14f, 3), Buildings.Caquinho, true); var h = new MB(); for (int i = 0; i < 10; i++) { float u = i / 10f, v = (i + 1) / 10f; Func<float, float, Vector3> H = (t, s) => L(-4, 7.4f) + new Vector3(4 * t, 1.55f - 2.9f * t * (1 - t), s * (.15f + 1.6f * t * (1 - t))); foreach (var q in new[] { Vector3.up, Vector3.down }) h.Quad(H(u, -1), H(v, -1), H(v, 1), H(u, 1), q); } Kit.MeshObj(st, h.Mesh(), M("e85a6b", .1f), Vector3.zero, null, null, "rede"); });
        a.Do(() => { // barn
            var n = Bits.N(st, -221, 212, 90, "celeiro"); var w = Kit.Pbr("wooden_planks", 1.5f, Kit.Hex("c0563a"), .6f); Bits.Bx(n, -4, 4, -.3f, 3.4f, 7.8f, 8, w, true); foreach (int s in new[] { -1, 1 }) { Bits.Bx(n, s * 4 - .1f, s * 4 + .1f, -.3f, 3.4f, 0, 8, w, true); Bits.Bx(n, s > 0 ? 1.7f : -4, s > 0 ? 4 : -1.7f, -.3f, 3.4f, 0, .2f, w, true); } Bits.Bx(n, -4, 4, 2.9f, 3.4f, 0, .2f, w); Buildings.Gable(n, -4, 4, 0, 8, 3.4f, 1.8f, .5f, Buildings.Zinc, w); Deco.Prop("wooden_crate_01", n, new Vector3(-2.6f, 0, 6.4f), 10, 1, true); Deco.Prop("wooden_crate_02", n, new Vector3(-1.5f, 0, 6.8f), 40, 1, true); Deco.Prop("hand_truck", n, new Vector3(2.9f, 0, 6.8f)); Deco.Prop("cement_bag", n, new Vector3(2.4f, 0, 5), 60); Deco.Prop("wooden_ladder", n, new Vector3(3.7f, 0, 3), 90); for (int i = 0; i < 5; i++) Kit.Cyl(n, new Vector3(-2.6f + i % 3 * 1.2f, .45f + i / 3 * .85f, 4.6f), .45f, 1.1f, Kit.Pbr("curly_teddy_natural", .8f, Kit.Hex("e2bd62") * 1.2f, .1f, 1.8f, .2f), new Vector3(90, 0, 0), true, 14); });
        a.Do(() => { // vegetable beds
            var soil = M("5a3c26", .05f); for (int r = 0; r < 5; r++) { float z = -4 - r * 1.7f; Kit.Box(st, L(10, z, .06f), new Vector3(11, .2f, .8f), soil, false); for (int i = 0; i < 13; i++) { var p = L(5 + i * .84f, z, .14f); if (r % 2 == 0) Deco.Put("bush", st, p, i * 40, .3f); else if (r == 1) { Kit.Ball(st, p + Vector3.up * .1f, new Vector3(.3f, .22f, .3f), M("8fbf4a")); } else { Kit.Cyl(st, p + Vector3.up * .3f, .015f, .7f, M("7a5b3c"), null, false, 5); Kit.Ball(st, p + Vector3.up * .45f, Vector3.one * .11f, M("d8342c", .5f)); Deco.Put("wild", st, p, i * 30, .5f); } } } });
        a.Do(() => { foreach (var t in new[] { new Vector3(-6, -13, 1.2f), new Vector3(1, -16, 1.35f), new Vector3(16, 6, 1.3f), new Vector3(-13, 14, 1.2f), new Vector3(15, 14, 1.4f) }) Town.Tree(st, L(t.x, t.y), 0, t.z); Deco.Put("clothesline", st, L(13, 1), 20); Buildings.Tank(st, L(9.4f, 12, 1.8f), 1); Bits.Bx(st, -198.2f, -195, 0, 2.2f, 224.6f, 227.4f, Buildings.Brick, true); });
        a.Do(() => { // hen house and hens
            var n = Bits.N(st, -217, 224, 140, "galinheiro"); var w = M("8a6a44"); Bits.Bx(n, -1.4f, 1.4f, .5f, 1.9f, 0, 1.6f, Kit.Pbr("wooden_planks", 1.2f, Kit.Hex("e8c690"), .6f), true); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { .1f, 1.5f }) Bits.Bx(n, s * 1.3f - .06f, s * 1.3f + .06f, 0, .5f, z - .06f, z + .06f, w); Kit.Box(n, new Vector3(0, 2.05f, .8f), new Vector3(3.3f, .07f, 2.2f), Buildings.Zinc, false, new Vector3(-10, 0, 0)); Bits.Bx(n, -.3f, .3f, .55f, 1.2f, -.03f, 0, M("2a1d12")); Kit.Box(n, new Vector3(0, .25f, -.6f), new Vector3(.45f, .05f, 1.3f), w, false, new Vector3(-22, 0, 0)); });
        for (int k = 0; k < 6; k++) { int i = k; a.Do(() => Hen.Make(a.dyn, L(-7 + i * 1.3f, 2 + (i * 37 % 5)), i)); }
        a.Do(() => { var F = Farm; Vector2 C(float x, float z) { return new Vector2(F.x + x, F.z + z); } Bits.Fence(st, C(-20, -14), C(-20, 17)); Bits.Fence(st, C(-20, 17), C(18, 17)); Bits.Fence(st, C(18, 17), C(18, -18)); Bits.Fence(st, C(18, -18), C(-14, -18)); var g = L(-20.5f, -16.2f); Roads.Board(st, L(-19, -19.5f), 65, 2.7f, "SÍTIO DA LARA", "ovos • mangas • conselhos", "a8562a"); foreach (float z in new[] { -17.8f, -14 }) Kit.Cyl(st, L(-20, z, .9f), .13f, 2, M("6b4a2c"), null, true, 8); });
        a.Do(() => { Npc.Place("ped03", a.dyn, L(-3, 3.4f, .05f), 200, Pose.Idle, "neide"); Deco.Prop("wicker_basket_01", st, L(-2, 3.9f), 0, 1.3f); Deco.Prop("wooden_bucket_01", st, L(-1.2f, 4.4f), 40); var n = Bits.N(st, -223, 200, 118, "carro"); Bits.ParkedCar(st, "c20", "8a9a6a", L(-15.5f, -9), 20, .55f, .35f); Bits.Post(a, L(-10, -2), 90); });
        SelfTest.Do["at_sitio"] = () => Game.I.player.Teleport(L(-14, -10, .2f), 40);
    }
}

/// A hen that wanders around its yard.
public class Hen : MonoBehaviour
{
    Vector3 home, to; float t, peck; Transform head; public static void Make(Transform p, Vector3 at, int i)
    {
        var g = Kit.Node(p, at, "galinha"); var h = g.AddComponent<Hen>(); h.home = at; h.to = at; var c = Kit.Mat(Kit.Hex(new[] { "f4efe4", "a8562a", "3a2a24", "e8c690", "f4efe4", "8c3b2a" }[i % 6]), .1f); var red = Kit.Mat(Kit.Hex("d8342c"), .3f); var y = Kit.Mat(Kit.Hex("f0a62a"), .3f);
        Kit.Ball(g.transform, new Vector3(0, .24f, 0), new Vector3(.22f, .24f, .32f), c); Kit.Ball(g.transform, new Vector3(0, .33f, -.17f), new Vector3(.1f, .24f, .14f), c, new Vector3(-35, 0, 0)); foreach (int s in new[] { -1, 1 }) { Kit.Cyl(g.transform, new Vector3(s * .05f, .07f, 0), .01f, .15f, y, null, false, 5); Kit.Ball(g.transform, new Vector3(s * .11f, .25f, -.01f), new Vector3(.04f, .15f, .22f), c); } h.head = Kit.Node(g.transform, new Vector3(0, .32f, .13f), "head").transform; Kit.Ball(h.head, new Vector3(0, .07f, 0), new Vector3(.1f, .2f, .1f), c); Kit.Ball(h.head, new Vector3(0, .17f, 0), new Vector3(.03f, .07f, .09f), red); Kit.Cone(h.head, new Vector3(0, .12f, .07f), .02f, .002f, .06f, y, new Vector3(90, 0, 0), 6); Kit.Ball(h.head, new Vector3(0, .06f, .05f), new Vector3(.02f, .05f, .02f), red);
    }
    void Update()
    {
        var p = Game.I.player ? Game.I.player.transform.position : Vector3.one * 999; if ((p - transform.position).sqrMagnitude > 1600) return; float dt = Time.deltaTime; t -= dt; bool scared = (p - transform.position).sqrMagnitude < 3; if (scared && t < 2) { var d = transform.position - p; d.y = 0; to = home + Vector3.ClampMagnitude(transform.position + d.normalized * 3 - home, 6); t = 3; if (UnityEngine.Random.value < .5f) Sfx.At("tick", transform.position, .3f, 2.2f); } else if (t < 0) { t = UnityEngine.Random.Range(2f, 7f); to = home + new Vector3(UnityEngine.Random.Range(-4f, 4f), 0, UnityEngine.Random.Range(-3f, 3f)); }
        var v = to - transform.position; v.y = 0; if (v.magnitude > .15f) { transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 400 * dt); var q = transform.position + transform.forward * (scared ? 2.4f : .7f) * dt; q.y = Land.Y(q.x, q.z); transform.position = q; head.localPosition = new Vector3(0, .32f, .13f + Mathf.Sin(Time.time * 14) * .02f); head.localRotation = Quaternion.identity; } else { peck += dt; head.localRotation = Quaternion.Euler(Mathf.Repeat(peck, 1.7f) < .35f ? 75 : 0, 0, 0); }
    }
}
