using System;
using System.Collections.Generic;
using UnityEngine;

/// Seu Tião's junkyard (version 12). Everything of metal is one material (BR/Scrap): vertex colour = paint, alpha = rust. Bodies come from the game's own cars, see Tools/sucata.py.
/// Local axes: gate at z 0, x to the right when walking in, the yard is 32 x 28 m. World = Layout.Junkyard - (x, z).
public static class Patio
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }
    static GameObject Bx(Transform p, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool c = false) { return Buildings.Bx(p, x0, x1, y0, y1, z0, z1, m, c); }
    static float R(float a, float b) { return Town.R(a, b); }
    static Material scrap; public static Material Scrap { get { if (!scrap) { scrap = new Material(Kit.Sh("Scrap")) { name = "sucata" }; scrap.mainTexture = Resources.Load<Texture2D>("Tex/sucata_d"); scrap.SetTexture("_BumpMap", Resources.Load<Texture2D>("Tex/sucata_n")); scrap.SetTexture("_Arm", Resources.Load<Texture2D>("Tex/sucata_arm")); } return scrap; } }
    static readonly string[] Paints = { "b8402e", "3f6f9e", "d9d3c2", "c99a2e", "4d7a58", "8a2f38", "7fa3b0", "e0ddd4", "5a5f66", "a85a2a" };

    // ---------- pieces of scrap ----------
    static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
    /// A model of Tools/sucata.py in a colour. Vertex g of the model says paint or bare metal.
    public static Mesh Body(string model, string paint, float rust, int seed = 0)
    {
        string k = model + paint + rust.ToString("F2") + seed; Mesh m; if (cache.TryGetValue(k, out m) && m) return m; var f = Resources.Load<GameObject>("Models/world/" + model); if (!f) { Debug.LogError("no scrap " + model); return Kit.Cube(); }
        var mf = f.GetComponentInChildren<MeshFilter>(); var src = mf.sharedMesh; m = UnityEngine.Object.Instantiate(src); m.name = "sc_" + k; var v = src.vertices; var c = src.colors32; var o = new Color32[v.Length]; Color pc = Kit.Hex(paint);
        var t = f.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix; if (!t.isIdentity) { var n = src.normals; for (int i = 0; i < v.Length; i++) { v[i] = t.MultiplyPoint3x4(v[i]); n[i] = t.MultiplyVector(n[i]).normalized; } m.vertices = v; m.normals = n; m.RecalculateBounds(); }
        float top = m.bounds.max.y; for (int i = 0; i < v.Length; i++)
        {
            float ao = c.Length > 0 ? c[i].r / 255f : 1; bool p = c.Length > 0 && c[i].g > 127; float n = Kit.Noise(v[i].x * 1.3f + seed * 3.1f + 7, v[i].z * 1.3f + v[i].y * 1.9f + seed), low = Mathf.Clamp01(1 - v[i].y / Mathf.Max(.5f, top * .55f));
            var q = p ? pc : (model == "motor_velho" ? new Color(.44f, .43f, .41f) : new Color(.21f, .195f, .18f)); q *= Mathf.Lerp(.42f, 1, ao); o[i] = new Color(q.r, q.g, q.b, Mathf.Clamp01(p ? rust + (n - .5f) * .75f + low * .22f : rust * .8f + (n - .5f) * .5f));
        }
        m.colors32 = o; m.tangents = null; return cache[k] = m;
    }
    static GameObject Put(Transform p, string model, Vector3 at, float yaw, string paint, float rust, int seed = 0, float pitch = 0, float roll = 0, float s = 1) { return Kit.MeshObj(p, Body(model, paint, rust, seed), Scrap, at, new Vector3(pitch, yaw, roll), Vector3.one * s, "sucata"); }
    static readonly string[] Flat_ = { "cr_gol", "cr_opala", "cr_fusca", "cr_monza", "cr_kombi" };
    /// Pile of flattened cars, optionally with a whole body on top. Every one rests on the highest point of the one below, pushed in a little.
    static void Stack(Transform n, float x, float z, float yaw, int levels, int seed, string crown = null)
    {
        var g = Kit.Node(n, new Vector3(x, 0, z), "pilha", new Vector3(0, yaw, 0)).transform; float y = -.03f, len = 3.6f, wid = 1.6f; for (int i = 0; i < levels; i++) { var b = Body(Flat_[(seed + i * 3) % 5], Paints[(seed * 3 + i * 7) % 10], .34f + .09f * ((seed + i) % 4), seed % 2); Kit.MeshObj(g, b, Scrap, new Vector3(R(-.09f, .09f), y - b.bounds.min.y, R(-.12f, .12f)), new Vector3(R(-1.2f, 1.2f), (i + seed) % 2 * 180 + R(-4, 4), R(-1.4f, 1.4f)), null, "sucata"); y += b.bounds.size.y - .34f; }
        if (crown != null) { var b = Body(crown, Paints[(seed * 5 + 2) % 10], .42f, seed % 2); Kit.MeshObj(g, b, Scrap, new Vector3(0, y - b.bounds.min.y - .03f, 0), new Vector3(R(-1, 1), R(-5, 5), R(-1.5f, 1.5f)), null, "sucata"); y += b.bounds.size.y; } var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, y / 2, 0); c.size = new Vector3(wid, y, len);
    }
    /// Whole empty body on blocks or on what is left of its wheels.
    public static Transform Shell(Transform n, string model, float x, float z, float yaw, string paint, float rust, float y) { return Shell(n, model, x, z, yaw, paint, rust, 2, y); }
    static Transform Shell(Transform n, string model, float x, float z, float yaw, string paint, float rust, int wheels = 0, float y0 = 0)
    {
        var g = Kit.Node(n, new Vector3(x, y0, z), "carcaca", new Vector3(0, yaw, 0)).transform; var b = Body(model, paint, rust); float up = .17f; Kit.MeshObj(g, b, Scrap, new Vector3(0, up - b.bounds.min.y, 0), new Vector3(0, 0, R(-1, 1)), null, "sucata"); var e = b.bounds.extents; int i = 0;
        foreach (float sx in new[] { -1f, 1 }) foreach (float sz in new[] { -1f, 1 }) { var at = new Vector3(sx * e.x * .62f, 0, sz * e.z * .56f); if (i++ < wheels) Tyre(g, at + new Vector3(sx * .08f, .1f, 0), 0, 0); else { Kit.Box(g, at + Vector3.up * .12f, new Vector3(.38f, .24f, .2f), Buildings.Brick, false, new Vector3(0, R(-14, 14), 0)); Kit.Box(g, at + Vector3.up * .28f, new Vector3(.3f, .08f, .26f), Buildings.Wood, false, new Vector3(0, R(-20, 20), 0)); } }
        var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, b.bounds.size.y / 2 + .1f, 0); c.size = new Vector3(e.x * 1.9f, b.bounds.size.y, e.z * 1.94f); return g;
    }
    static Mesh tyre; static Material rubber { get { return M("1f1f21", .16f); } }
    static GameObject Tyre(Transform p, Vector3 at, float yaw, float tilt) { if (!tyre) tyre = Kit.Lathe("pneu12", new[] { new Vector2(.165f, -.075f), new Vector2(.2f, -.092f), new Vector2(.27f, -.09f), new Vector2(.297f, -.062f), new Vector2(.297f, .062f), new Vector2(.27f, .09f), new Vector2(.2f, .092f), new Vector2(.165f, .075f), new Vector2(.165f, -.075f) }, 13, true); return Kit.MeshObj(p, tyre, rubber, at, new Vector3(tilt, yaw, 0), null, "pneu"); }
    static void Tyres(Transform n, float x, float z, int c) { for (int i = 0; i < c; i++) Tyre(n, new Vector3(x + R(-.035f, .035f), .092f + i * .183f, z + R(-.035f, .035f)), 0, 0); Deco.Col(n, new Vector3(x, c * .092f, z), new Vector3(.56f, c * .184f, .56f)); }
    static Mesh sheet; /// Corrugated sheet 1.04 m wide, 1 m high, both sides visible.
    static Mesh Sheet() { if (sheet) return sheet; var b = new MB(); const int N = 28; for (int i = 0; i <= N; i++) { float u = i / (float)N, x = (u - .5f) * 1.04f, a = u * 7 * 2 * Mathf.PI; for (int k = 0; k < 2; k++) { b.v.Add(new Vector3(x, k, Mathf.Sin(a) * .017f)); b.n.Add(new Vector3(-Mathf.Cos(a) * .6f, 0, 1).normalized * -1); b.uv.Add(new Vector2(u, k)); } } for (int i = 0; i < N; i++) { int q = i * 2; b.t.AddRange(new[] { q, q + 1, q + 3, q, q + 3, q + 2 }); } return sheet = b.Mesh(); }
    static readonly string[] TinCol = { "aab0ae", "8f9a9c", "b9b3a4", "6f8c93", "9a5a48", "7d8a6c" }; static readonly Dictionary<int, Mesh> tins = new Dictionary<int, Mesh>();
    /// Tin sheet in one of 12 looks; z faces the viewer at -Z.
    static void Zinc(Transform p, Vector3 foot, float yaw, float h, int k, float w = 1, float tilt = 0, float lean = 0)
    {
        Mesh m; k = ((k % 12) + 12) % 12; if (!tins.TryGetValue(k, out m) || !m) { m = UnityEngine.Object.Instantiate(Sheet()); var v = m.vertices; var c = new Color32[v.Length]; var q = Kit.Hex(TinCol[k % 6]); for (int i = 0; i < v.Length; i++) c[i] = new Color(q.r, q.g, q.b, Mathf.Clamp01((k % 5 == 4 ? .62f : .26f) + (v[i].y < .5f ? .24f : -.04f) + .3f * (Kit.Noise(v[i].x * 3 + k * 5, k) - .5f))); m.colors32 = c; tins[k] = m; }
        Kit.MeshObj(p, m, Scrap, foot, new Vector3(lean, yaw, tilt), new Vector3(w, h, 1), "zinco");
    }

    static readonly Dictionary<string, Mesh> painted = new Dictionary<string, Mesh>();
    /// Painted sheet for containers and such.
    public static void Tin(Transform p, Vector3 foot, float yaw, float h, string col, float rust, int k)
    {
        string key = col + rust + k; Mesh m; if (!painted.TryGetValue(key, out m) || !m) { m = UnityEngine.Object.Instantiate(Sheet()); var v = m.vertices; var c = new Color32[v.Length]; var q = Kit.Hex(col); for (int i = 0; i < v.Length; i++) c[i] = new Color(q.r, q.g, q.b, Mathf.Clamp01(rust + (v[i].y < .5f ? .14f : 0) + .3f * (Kit.Noise(v[i].x * 3 + k * 5, k * 3) - .5f))); m.colors32 = c; painted[key] = m; }
        Kit.MeshObj(p, m, Scrap, foot, new Vector3(0, yaw, 0), new Vector3(1, h, 1), "chapa");
    }
    public static void Engine(Transform p, Vector3 at, float yaw, string paint) { Put(p, "motor_velho", at, yaw, paint, .35f); }

    // ---------- the yard ----------
    public static void Plan()
    {
        var J = Layout.Junkyard; var a = Region.New("ferrovelho", J.x, J.z - 14, 21, 125); a.cell = 40; a.soon = true; var n = Kit.Node(a.st, J, "patio", new Vector3(0, 180, 0)).transform; var d = Kit.Node(a.dyn, J, "patio", new Vector3(0, 180, 0)).transform;
        a.Do(() => Fence(n)); a.Do(() => Gate(n)); a.Do(() => Shack(a, n, d));
        for (int k = 0; k < 5; k++) { int i = k; a.Do(() => { float z = 11.2f + i * 2.15f; int[] lv = { 3, 4, 2, 4, 3 }; Stack(n, -13.55f, z, 90, lv[i], i + 1, i == 2 ? "sc_uno" : null); }); }
        for (int k = 0; k < 8; k++) { int i = k; a.Do(() => { int[] lv = { 4, 2, 3, 1, 4, 2, 3, 1 }; string[] top = { null, "sc_gol", null, "sc_opala", null, "sc_chevette", null, "sc_fusca" }; Stack(n, -13.3f + i * 2.2f, 25.35f, R(-3, 3), lv[i], i + 7, top[i]); }); }
        a.Do(() => { Stack(n, 11.1f, 25.3f, 4, 5, 21); Shell(n, "sc_kombi", 13.9f, 25.0f, -4, "cfd6c4", .36f); });
        a.Do(() => { Shell(n, "sc_opala", .9f, 15.3f, 14, "3c6a58", .3f, 1); Tyre(n, new Vector3(-.3f, .55f, 13.22f), 14, 74); Tyre(n, new Vector3(2.3f, .1f, 13.2f), 0, 0); Shell(n, "sc_chevette", -8.8f, 17.5f, 97, "c7a04a", .4f, 2); Shell(n, "sc_c20", -8.6f, 20.4f, 84, "8fa7b5", .33f); });
        a.Do(() => Shed(a, n)); a.Do(() => Crane(n)); a.Do(() => Racks(n)); a.Do(() => { int s = 0; foreach (var q in new[] { new Vector3(14.75f, 10.75f, 3), new Vector3(14.75f, 11.95f, 4), new Vector3(14.75f, 13.15f, 3), new Vector3(13.85f, 11.4f, 2), new Vector3(13.85f, 12.65f, 1) }) { for (int l = 0; l < q.z; l++) Put(n, s % 2 == 0 ? "fardo_a" : "fardo_b", new Vector3(q.x + R(-.05f, .05f), l * .67f - .02f, q.y), 90 + s % 3 * 180 + R(-4, 4), Paints[(s++ * 7 + 1) % 10], .44f, s % 3); Deco.Col(n, new Vector3(q.x, q.z * .34f, q.y), new Vector3(.85f, q.z * .68f, 1.2f)); } });
        a.Do(() => Kennel(a, n, d)); a.Do(() => Lights(a, n)); a.Do(() => Weeds(n)); a.Do(() => Scale(n, d));
    }
    static readonly Vector2 Half = new Vector2(16, 28);
    static void Fence(Transform n)
    {
        var post = M("5d4630"); var wire = M("6a6d70", .3f, .5f); int k = 0; Action<Vector2, Vector2, float> Run = (p, q, yaw) =>
        {
            float L = (q - p).magnitude; var dir = (q - p) / L; int c = Mathf.RoundToInt(L); float step = L / c; for (int i = 0; i < c; i++) { var m = p + dir * (step * (i + .5f)); float h = R(2.0f, 2.32f); Zinc(n, new Vector3(m.x, -.06f, m.y) + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, i % 2 * .036f), yaw, h, k * 5 + i % 3, 1, R(-.9f, .9f)); k++; if (i % 2 == 0) { var w = p + dir * (step * i); Bx(n, w.x - .05f, w.x + .05f, -.1f, 2.62f, w.y - .05f, w.y + .05f, post); } }
            var nn = new Vector2(-dir.y, dir.x); var mid = (p + q) / 2; Kit.Box(n, new Vector3(mid.x, 1.9f, mid.y), new Vector3(Mathf.Abs(dir.x) > .5f ? L : .06f, .07f, Mathf.Abs(dir.x) > .5f ? .06f : L), post, false); foreach (float y in new[] { 2.42f, 2.57f }) Kit.Box(n, new Vector3(mid.x, y, mid.y), new Vector3(Mathf.Abs(dir.x) > .5f ? L : .014f, .014f, Mathf.Abs(dir.x) > .5f ? .014f : L), wire, false); Deco.Col(n, new Vector3(mid.x, 1.15f, mid.y), new Vector3(Mathf.Abs(dir.x) > .5f ? L : .12f, 2.4f, Mathf.Abs(dir.x) > .5f ? .12f : L));
        };
        Run(new Vector2(-16, 0), new Vector2(-4.1f, 0), 0); Run(new Vector2(4.1f, 0), new Vector2(16, 0), 0); Run(new Vector2(-16, 28), new Vector2(16, 28), 180); Run(new Vector2(-16, 0), new Vector2(-16, 28), 90); Run(new Vector2(16, 0), new Vector2(16, 28), 270);
        // patches: boards, a bonnet and road signs where the tin gave up
        foreach (var q in new[] { new Vector3(-13.2f, .5f, 4), new Vector3(7.6f, .9f, -6), new Vector3(12.9f, .35f, 8) }) for (int i = 0; i < 3; i++) Kit.Box(n, new Vector3(q.x + R(-.1f, .1f), q.y + i * .2f, -.062f), new Vector3(1.5f, .16f, .025f), Buildings.Wood, false, new Vector3(0, 0, q.z + R(-3, 3)));
        Put(n, "capo_gol", new Vector3(-6.2f, .35f, -.03f), 180, "b8402e", .3f, 1); Put(n, "capo_fusca", new Vector3(10.4f, .4f, -.02f), 180, "3f6f9e", .35f, 1);
        // hand painted on the street side
        Paint(n, new Vector3(-9.9f, 1.62f, -.075f), "COMPRO CARRO BATIDO", .46f, "f4efe2", -1.2f); Paint(n, new Vector3(-10.4f, 1.12f, -.075f), "pago na hora • busco com guincho", .2f, "f2c53a", .6f); Paint(n, new Vector3(10.6f, 1.68f, -.075f), "VELHO NÃO: EXPERIENTE", .38f, "f2c53a", 1);
        // caps and plates collected on the inside of the left fence
        for (int i = 0; i < 9; i++) Kit.Cyl(n, new Vector3(-15.93f, 1.35f + i % 3 * .42f, 2.6f + i / 3 * .5f + i % 3 * .16f), .17f, .035f, M(i % 4 == 1 ? "8d9296" : "c2c7ca", .7f, .75f), new Vector3(0, 0, 90), false, 18);
    }
    static void Paint(Transform n, Vector3 at, string text, float size, string col, float roll) { var tx = Kit.Text(n, at, text, size, Kit.Hex(col), new Vector3(0, 0, roll)); Kit.Box(n, at + new Vector3(0, 0, .012f), new Vector3(tx.GetComponent<Renderer>().localBounds.size.x + size * .9f, size * 1.75f, .014f), M(col == "f4efe2" ? "8c2f26" : "3b3a36", .15f), false, new Vector3(0, 0, roll)); }
    static void Board(Transform n, Vector3 at, float yaw, string text, float size, string bg, string fg, float roll = 0, bool stand = false)
    {
        var g = Kit.Node(n, at, "placa", new Vector3(0, yaw, 0)).transform; var t = Kit.Node(g, Vector3.zero, "tabua", new Vector3(0, 0, roll)).transform; var tx = Kit.Text(t, new Vector3(0, 0, -.018f), text, size, Kit.Hex(fg)); var e = tx.GetComponent<Renderer>().localBounds.size; float w = e.x + size * 1.1f, h = e.y + size * .5f; Kit.Box(t, Vector3.zero, new Vector3(w, h, .022f), M(bg, .12f), false); if (stand) foreach (float x in new[] { -w * .36f, w * .36f }) Kit.Box(g, new Vector3(x, -at.y / 2 - .02f, .03f), new Vector3(.05f, at.y + .1f, .04f), Buildings.Wood, false);
    }
    static void Gate(Transform n)
    {
        var K = M("2c2a2a", .3f, .4f); foreach (float x in new[] { -4.1f, 4.1f }) { Bx(n, x - .14f, x + .14f, -.1f, 4.7f, -.14f, .14f, K, true); Kit.Box(n, new Vector3(x, .12f, 0), new Vector3(.6f, .34f, .6f), Buildings.Concrete, true); }
        Buildings.Sign(n, -4.0f, 4.0f, 3.5f, 4.7f, -.14f, "FERRO-VELHO DO TIÃO", "e8b21c", "3a1f10", "compro e vendo • peças • sucata • amizade"); foreach (float x in new[] { -3, 0, 3f }) Bx(n, x - .05f, x + .05f, 3.55f, 4.65f, -.13f, -.02f, K); Bx(n, -4.1f, 4.1f, 3.42f, 3.5f, -.12f, .06f, K);
        // an Uno sits on top of the sign, two tyres beside it
        foreach (float x in new[] { -4.1f, 4.1f }) { Tyre(n, new Vector3(x, 5.0f, 0), 0, 90); } Put(n, "sc_uno", new Vector3(0, 4.86f - Body("sc_uno", "e8a21c", .14f).bounds.min.y, .1f), 90, "e8a21c", .14f); foreach (float x in new[] { -1.15f, 1.15f }) { Bx(n, x - .07f, x + .07f, 4.6f, 5.1f, -.45f, .65f, K); Bx(n, x - .05f, x + .05f, 3.5f, 4.65f, .0f, .1f, K); }
        // open gate leaves against the fence, chain and padlock
        foreach (int s in new[] { -1, 1 }) { var g = Kit.Node(n, new Vector3(s * 4.3f, .06f, .24f), "portao", new Vector3(0, s * -4, 0)).transform; float x1 = s * 3.6f; Kit.Pipe(g, new[] { new Vector3(0, 0, 0), new Vector3(0, 2.1f, 0), new Vector3(x1, 2.1f, 0), new Vector3(x1, 0, 0), new Vector3(0, 0, 0) }, .03f, K, 6); Kit.Pipe(g, new[] { new Vector3(0, .05f, 0), new Vector3(x1, 2.05f, 0) }, .022f, K, 5); for (int i = 1; i < 12; i++) Kit.Cyl(g, new Vector3(x1 * i / 12, 1.05f, 0), .011f, 2.1f, K, null, false, 5); }
        Board(n, new Vector3(4.75f, 1.35f, -.035f), 0, "SE MEXEU,\nCOMPROU", .17f, "f1ead8", "a3271c", -3); Board(n, new Vector3(-4.85f, 1.3f, -.035f), 0, "seg a sáb\n8h às 18h\nou grite", .12f, "26323a", "f4efe2", 2);
        // the flower Fusca beside the entrance
        var f = Shell(n, "sc_fusca", 7.0f, 2.6f, 62, "d8788a", .12f, 0); for (int i = 0; i < 5; i++) Deco.Put(i % 2 == 0 ? "bush_flor" : "fern", f, new Vector3((i % 2 - .5f) * .55f, .55f, 1.05f + i * .14f), i * 70, .5f + i % 3 * .09f); Deco.Put("bush_flor", f, new Vector3(-.2f, .42f, -.2f), 40, .7f); Board(n, new Vector3(4.9f, .62f, 1.05f), 20, "este não vendo.\né da Zuleide", .07f, "f1ead8", "4a2a18", -2, true);
    }
    static void Shack(Region.Area a, Transform n, Transform d)
    {
        var K = M("26262a", .3f, .4f); var post = M("5d4630"); var W = Buildings.Wood; Bx(n, -14.6f, -7.4f, -.1f, .1f, 2.9f, 8.6f, Buildings.Concrete, true); Bx(n, -14.5f, -7.5f, .1f, 2.7f, 8.35f, 8.5f, W, true); foreach (float x in new[] { -14.5f, -7.65f }) Bx(n, x, x + .15f, .1f, 2.7f, 5, 8.35f, W, true); foreach (float x in new[] { -14.2f, -11, -7.8f }) Bx(n, x - .06f, x + .06f, .1f, 3.0f, 3.1f, 3.22f, post, x != -11);
        // roof of real sheets on beams, held down with tyres
        foreach (float z in new[] { 3.16f, 5.6f, 8.42f }) Bx(n, -14.8f, -7.2f, 2.98f - (z - 3.16f) * .055f, 3.06f - (z - 3.16f) * .055f, z - .05f, z + .05f, post); for (int i = 0; i < 8; i++) Zinc(n, new Vector3(-14.45f + i * .985f, 3.12f + i % 2 * .03f, 2.6f), 0, 6.35f, i * 5 + 1, 1, 0, 93.1f); foreach (var q in new[] { new Vector3(-13.4f, 0, 4.4f), new Vector3(-9.1f, 0, 7.1f), new Vector3(-11.4f, 0, 5.9f) }) Tyre(n, new Vector3(q.x, 3.275f - (q.z - 2.6f) * .054f, q.z), 0, 3.1f); Deco.Col(n, new Vector3(-11, 2.98f, 5.75f), new Vector3(7.8f, .14f, 6.4f));
        Bx(n, -13.4f, -8.6f, .1f, 1, 4.6f, 5.1f, Buildings.Zinc, true); Bx(n, -13.5f, -8.5f, 1, 1.06f, 4.5f, 5.2f, W, true); Buildings.Sign(n, -13, -9, 2.25f, 2.7f, 3.08f, "PEÇAS USADAS", "f4efe2", "b3201f"); Kit.Cyl(n, new Vector3(-9, 1.16f, 4.9f), .04f, .2f, M("c22a2a", .5f), null, false, 12);
        for (int i = 0; i < 3; i++) Buildings.Shelf(n, -13.2f + i * 2.2f, 8.1f, 0, 2, 1.8f); for (int i = 0; i < 6; i++) Kit.MeshObj(n, Kit.TorusMesh(.17f, .03f, 16, 7), M("aeb3b6", .7f, .8f), new Vector3(-13.6f + i * 1.05f, 2.25f, 8.3f), new Vector3(90, 0, 0));
        // life at the counter
        Deco.Prop("cashregister_01", n, new Vector3(-12.9f, 1.06f, 4.88f), 8, .9f); Deco.Prop("desk_lamp_arm_01", n, new Vector3(-9.7f, 1.06f, 4.95f), 200, .8f); Deco.Prop("modified_thermos", n, new Vector3(-12.2f, 1.06f, 4.9f), 40); Deco.Prop("small_oil_can_01", n, new Vector3(-8.8f, 1.06f, 4.75f), 100); Deco.Put("minifridge", n, new Vector3(-8.25f, .1f, 7.6f), 0, 1, true); Deco.Prop("television_02", n, new Vector3(-8.25f, .98f, 7.65f), 10, .7f); Deco.Prop("wall_clock", n, new Vector3(-7.72f, 2.1f, 6.4f), 90, 1.1f); foreach (var q in new[] { new Vector3(-6.7f, 3.9f, 200), new Vector3(-6.2f, 5.2f, 250) }) Deco.Prop("plastic_monobloc_chair_01", n, new Vector3(q.x, .02f, q.y), q.z, 1, true); Kit.Cyl(n, new Vector3(-5.5f, .3f, 4.4f), .34f, .6f, M("7a4a2a", .3f), null, true, 16); Deco.Prop("tea_set_01", n, new Vector3(-5.5f, .6f, 4.4f), 30, .8f);
        foreach (var q in new[] { new Vector3(-15.2f, 9.6f, 0), new Vector3(-14.55f, 9.45f, 1), new Vector3(-7.0f, 7.9f, 2) }) Deco.Prop("barrel_03", n, new Vector3(q.x, 0, q.y), q.z * 70, 1, true); Deco.Prop("metal_jerrycan", n, new Vector3(-7.0f, 0, 7.1f), 20); Deco.Prop("hand_truck", n, new Vector3(-7.25f, .02f, 9.1f), 200);
        var tv = Kit.Card(d, new Vector3(-8.25f, 1.26f, 7.36f), new Vector2(.36f, .26f), Kit.Glow(Kit.Hex("8fb8ff"), .9f)); tv.SetActive(false); Deco.Prop("hanging_industrial_lamp", n, new Vector3(-11, 2.86f, 5.9f), 0, .8f); Region.Inner(a, n.TransformPoint(new Vector3(-11, 2.2f, 5.9f)), "ffcf90", 8, 1.5f);
        // the wall of doors number 1 and what is glued on the wood
        Deco.Pic("w_signs/cal", n, new Vector3(-9.4f, 1.75f, 8.335f), .42f, .56f); Board(n, new Vector3(-12.4f, 1.86f, 4.2f), 0, "FIADO SÓ AMANHÃ", .11f, "f1ead8", "2a2a2a", 1.5f); foreach (float x in new[] { -12.9f, -11.9f }) Kit.Cyl(n, new Vector3(x, 2.42f, 4.2f), .004f, .92f, K, null, false, 4);
    }
    /// Open shed for engines on the right.
    static void Shed(Region.Area a, Transform n)
    {
        var post = M("5d4630"); foreach (float x in new[] { 9.9f, 15.4f }) foreach (float z in new[] { 4.6f, 9.4f }) Bx(n, x - .07f, x + .07f, -.1f, x < 12 ? 2.75f : 2.45f, z - .07f, z + .07f, post, true); foreach (float z in new[] { 4.6f, 7, 9.4f }) { var b = Kit.Box(n, new Vector3(12.65f, 2.63f, z), new Vector3(6.2f, .09f, .08f), post, false, new Vector3(0, 0, -3.1f)); } for (int i = 0; i < 6; i++) Zinc(n, new Vector3(9.45f, 2.84f + i % 2 * .028f, 4.55f + i * .985f), 90, 6.35f, i * 7 + 3, 1, 0, 93.1f);
        string[] cv = { "b3201f", "2f5f8f", "3b3b3b", "c9861f", "3f6f3a", "8d9296", "7a2f3f" }; int k = 0; foreach (var q in new[] { new Vector2(14.2f, 5.4f), new Vector2(14.2f, 7.0f), new Vector2(14.2f, 8.6f), new Vector2(11.9f, 5.5f), new Vector2(11.9f, 8.5f) })
        {
            var g = Kit.Node(n, new Vector3(q.x, .02f, q.y), "palete", new Vector3(0, 90 + R(-6, 6), 0)).transform; foreach (float z in new[] { -.4f, 0, .4f }) Kit.Box(g, new Vector3(0, .05f, z), new Vector3(1.2f, .1f, .09f), post, false); for (int i = 0; i < 5; i++) Kit.Box(g, new Vector3(-.5f + i * .25f, .112f, 0), new Vector3(.16f, .026f, 1), post, false); Put(g, "motor_velho", new Vector3(-.2f, .115f, 0), R(-8, 8), cv[k % 7], .3f + k % 3 * .1f, k % 3); if (k % 2 == 0) Put(g, "motor_velho", new Vector3(.36f, .115f, .28f), 90, cv[(k + 3) % 7], .5f, k % 3, 0, 0, .55f); Deco.Col(g, new Vector3(0, .4f, 0), new Vector3(1.2f, .8f, 1)); k++;
        }
        Deco.Put("engine_crane", n, new Vector3(10.4f, .02f, 7.1f), 70, 1, true); Deco.Prop("hanging_industrial_lamp", n, new Vector3(12.6f, 2.55f, 7), 0, .8f); Region.Lamp(a, n.TransformPoint(new Vector3(12.6f, 2, 7)), "ffcf90", 9, 1.5f); Board(n, new Vector3(9.8f, 2.2f, 7), 90, "MOTORES (rodavam)", .15f, "f2c53a", "2a1a10", 1.5f); foreach (float z in new[] { 6.2f, 7.8f }) Kit.Cyl(n, new Vector3(9.8f, 2.55f, z), .01f, .6f, M("26262a", .3f, .4f), null, false, 5); Deco.Prop("oil_tin", n, new Vector3(12.9f, .02f, 9.1f), 30, 1.2f); Deco.Prop("metal_trash_can", n, new Vector3(9.5f, .02f, 9.9f), 0, 1, true);
        // tyres along the front fence, sorted by someone patient
        for (int i = 0; i < 9; i++) Tyres(n, 9.7f + i * .68f, .75f, 5 + (i * 5) % 4); for (int i = 0; i < 7; i++) Tyres(n, 10.6f + i * .68f, 1.48f, 3 + (i * 3) % 4); for (int i = 0; i < 4; i++) Tyres(n, 12.6f + i * .68f, 2.2f, 2 + i % 3); foreach (var q in new[] { new Vector3(9.3f, 1.55f, 0), new Vector3(9.75f, 2.2f, 0), new Vector3(11.9f, 2.75f, 0), new Vector3(15.2f, 3.1f, 0) }) Tyre(n, new Vector3(q.x, .1f, q.y), 0, 0); Board(n, new Vector3(9.3f, 1.55f, .42f), 0, "PNEUS\nR$ 20 a R$ 60", .13f, "f1ead8", "1f3f6f", -2, true);
    }
    static void Crane(Transform n)
    {
        var c = Kit.Node(n, new Vector3(11.6f, .02f, 17.2f), "guindaste", new Vector3(0, -33, 0)).transform; Put(c, "guindaste", Vector3.zero, 0, "d9a21e", .26f); Deco.Col(c, new Vector3(0, 1.2f, -.2f), new Vector3(2.9f, 2.4f, 3.6f)); var Y = M("b9891f", .25f, .1f); var K = M("26262a", .3f, .4f);
        // lattice boom
        Vector3 f0 = new Vector3(-.45f, 1.25f, 1.0f), f1 = new Vector3(-.45f, 6.6f, 6.9f); var up = Vector3.Cross(Vector3.right, (f1 - f0).normalized) * -1; Func<float, int, int, Vector3> P = (t, x, y) => { float w = Mathf.Lerp(.30f, .14f, t); return Vector3.Lerp(f0, f1, t) + Vector3.right * x * w + up * y * w; }; foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) Kit.Pipe(c, new[] { P(0, x, y), P(1, x, y) }, .036f, Y, 5);
        for (int i = 0; i < 12; i++) { float t = i / 12f, u = (i + 1) / 12f; int s = i % 2 == 0 ? 1 : -1; foreach (int x in new[] { -1, 1 }) Kit.Pipe(c, new[] { P(t, x, -s), P(u, x, s) }, .018f, Y, 4); foreach (int y in new[] { -1, 1 }) Kit.Pipe(c, new[] { P(t, -s, y), P(u, s, y) }, .018f, Y, 4); }
        Kit.Cyl(c, f1, .24f, .1f, K, new Vector3(0, 0, 90), false, 16); Kit.Pipe(c, new[] { new Vector3(-.45f, 2.35f, -1.5f), f1 + up * .1f }, .014f, K, 4); Kit.Pipe(c, new[] { new Vector3(-.2f, 2.35f, -1.5f), f1 + new Vector3(.1f, 0, 0) + up * .1f }, .014f, K, 4);
        // magnet with a flattened car under it, still switched on
        var h = new Vector3(-.45f, 0, 7.14f); Kit.Cyl(c, h + Vector3.up * 5.22f, .013f, 2.6f, K, null, false, 5); for (int i = 0; i < 3; i++) { float q = i * 2.094f; Kit.Pipe(c, new[] { h + Vector3.up * 3.95f, h + new Vector3(Mathf.Cos(q) * .45f, 3.4f, Mathf.Sin(q) * .45f) }, .014f, K, 4); } Kit.Cyl(c, h + Vector3.up * 3.3f, .62f, .2f, K, null, false, 22); Kit.Cyl(c, h + Vector3.up * 3.42f, .4f, .08f, M("8a5a2a", .3f, .3f), null, false, 18); Kit.Pipe(c, new[] { h + new Vector3(.2f, 3.45f, 0), h + new Vector3(.5f, 4.4f, -.4f), f1 + new Vector3(.12f, -.1f, 0) }, .018f, rubber, 5);
        var b = Body("cr_monza", "3f6f9e", .4f, 1); Kit.MeshObj(c, b, Scrap, h + new Vector3(0, 3.215f - b.bounds.max.y, 0), new Vector3(2, 40, -3), null, "sucata"); Board(n, new Vector3(9.1f, 1.0f, 14.6f), 0, "NÃO FIQUE\nEMBAIXO.\nnem ele fica", .13f, "f2c53a", "2a1a10", 1, true);
        Stack(n, 6.7f, 25.3f, 2, 2, 31); // the pile below the magnet
    }
    /// Doors in rows like books, bonnets, bumpers, wheels.
    static void Racks(Transform n)
    {
        var K = M("4a4038", .3f, .4f); for (int r = 0; r < 2; r++)
        {
            var g = Kit.Node(n, new Vector3(-8.2f, 0, 11.4f + r * 2.3f), "portas").transform; foreach (float x in new[] { -2.1f, 0, 2.1f }) { Kit.Pipe(g, new[] { new Vector3(x, -.05f, -.5f), new Vector3(x, 1.05f, 0), new Vector3(x, -.05f, .5f) }, .028f, K, 6); } Kit.Pipe(g, new[] { new Vector3(-2.15f, 1.03f, 0), new Vector3(2.15f, 1.03f, 0) }, .028f, K, 6); for (int i = 0; i < 13; i++) { int q = i * 3 + r; Put(g, q % 4 == 1 ? "porta_fusca" : "porta_gol", new Vector3(-1.95f + i * .325f, .02f, -.05f + R(-.04f, .04f)), 90 + R(-5, 5), Paints[(q * 7 + r) % 10], .22f + q % 3 * .1f, q % 2, 0, 0); } Deco.Col(g, new Vector3(0, .55f, 0), new Vector3(4.4f, 1.1f, 1.1f));
        }
        Board(n, new Vector3(-5.75f, 1.05f, 10.6f), 0, "PORTAS\nà direita: esquerdas", .11f, "f1ead8", "8c2f26", 1.5f, true);
        for (int i = 0; i < 6; i++) Put(n, i % 3 == 1 ? "capo_fusca" : "capo_gol", new Vector3(-10.9f + i * .14f, .01f, 22.55f - i * .1f), 180 + R(-4, 4), Paints[(i * 3 + 4) % 10], .3f, i % 2, 14); for (int i = 0; i < 11; i++) Kit.MeshObj(n, Kit.TorusMesh(.165f, .035f, 16, 7), M(i % 3 == 0 ? "8d6a4a" : "a4a9ac", .5f, .7f), new Vector3(9.1f + i % 4 * .37f, .035f + i / 8 * .07f, 20.8f + i % 8 / 4 * .38f));
        // cable drums and pipes
        foreach (var q in new[] { new Vector3(8.4f, 11.6f, 20), new Vector3(9.3f, 12.9f, 80) }) { var g = Kit.Node(n, new Vector3(q.x, 0, q.y), "bobina", new Vector3(0, q.z, 0)).transform; foreach (float y in new[] { .04f, .74f }) Kit.Cyl(g, new Vector3(0, y, 0), .55f, .07f, Buildings.Wood, null, false, 18); Kit.Cyl(g, new Vector3(0, .39f, 0), .34f, .64f, M(q.z > 50 ? "2a2a2c" : "9a4a22", .3f, q.z > 50 ? 0 : .5f), null, false, 16); Deco.Col(g, new Vector3(0, .4f, 0), new Vector3(1, .8f, 1)); }
        for (int i = 0; i < 9; i++) Kit.Cyl(n, new Vector3(15.3f - i % 5 * .13f, .07f + i / 5 * .12f, 20.2f), .055f, 3.4f, M(i % 3 == 0 ? "8a5636" : "6c6f72", .3f, .3f), new Vector3(90, R(-1, 1), 0), false, 8);
    }
    static void Kennel(Region.Area a, Transform n, Transform d)
    {
        var g = Kit.Node(n, new Vector3(-5.7f, 0, 8.3f), "casinha", new Vector3(0, -74, 0)).transform; var W = Buildings.Wood; var dk = M("171210", .05f); Bx(g, -.5f, .5f, 0, .08f, -.6f, .6f, W); foreach (float x in new[] { -.5f, .46f }) Bx(g, x, x + .04f, .08f, .75f, -.6f, .6f, W); Bx(g, -.46f, .46f, .08f, .75f, .56f, .6f, W); foreach (float x in new[] { -.46f, .24f }) Bx(g, x, x + .22f, .08f, .75f, -.6f, -.56f, W); Bx(g, -.24f, .24f, .6f, .75f, -.6f, -.56f, W); Bx(g, -.24f, .24f, .085f, .6f, .1f, .14f, dk);
        foreach (float z in new[] { -.57f, .57f }) Bx(g, -.03f, .03f, .7f, 1.13f, z - .02f, z + .02f, W); Bx(g, -.03f, .03f, 1.07f, 1.13f, -.6f, .6f, W); foreach (int s in new[] { -1, 1 }) Put(g, "capo_gol", new Vector3(s * .02f, 1.10f, 0), s * 90, s < 0 ? "c99a2e" : "3f6f9e", .24f, 0, -56, 0, .98f); Deco.Col(g, new Vector3(0, .5f, 0), new Vector3(1.05f, 1, 1.25f)); Board(g, new Vector3(0, .68f, -.63f), 0, "BOLINHA", .085f, "f1ead8", "a3271c", 0); Kit.Cyl(g, new Vector3(.75f, .05f, -.9f), .14f, .1f, M("9fb4bd", .6f, .6f), null, false, 16); Kit.Cyl(g, new Vector3(.75f, .092f, -.9f), .115f, .02f, M("5a8aa0", .9f), null, false, 16); Kit.Pipe(g, new[] { new Vector3(-.62f, .32f, -.62f), new Vector3(-.75f, .02f, -.95f), new Vector3(-.2f, .02f, -1.4f), new Vector3(.3f, .02f, -1.15f), new Vector3(.1f, .1f, -.5f), new Vector3(0, .16f, -.1f) }, .012f, M("8d9296", .5f, .7f), 5);
        Board(n, new Vector3(-4.5f, .75f, 7.3f), 0, "CUIDADO\nCÃO IDOSO", .12f, "f2c53a", "2a1a10", -2, true); var use = Kit.Trigger(d, new Vector3(-5.75f, .45f, 8.3f), new Vector3(1.3f, .9f, 1.3f), "bolinha"); int say = 0; string[] line = { "Bolinha abriu um olho, conferiu que não era comida e fechou.", "Um rosnado longo, sério, profissional. Seguido de um ronco.", "Bolinha tem catorze anos, dois dentes e muita moral." }; Simple.On(use.gameObject, () => "[E] Espiar a casinha do Bolinha", p => { Game.I.Say(line[say++ % 3], UI.Cream); Sfx.At("bark", use.transform.position, .35f, .62f); }, 2.4f);
    }
    static void Lights(Region.Area a, Transform n)
    {
        var w = M("5b4a38"); var k = M("1b1b1d", .3f); var bulb = Kit.Glow(Kit.Hex("ffd9a0"), 1.5f); Vector3[] top = { new Vector3(-6.4f, 5.1f, 9.7f), new Vector3(8.4f, 5.1f, 13.9f), new Vector3(-5.6f, 5.1f, 22.9f), new Vector3(9.0f, 5.1f, 23.2f) };
        foreach (var t in top) { Kit.Cyl(n, new Vector3(t.x, 2.6f, t.z), .085f, 5.3f, w, new Vector3(R(-1, 1), 0, R(-1, 1)), true, 8); int s = t.x < 0 ? 1 : -1; Kit.Pipe(n, new[] { new Vector3(t.x, 4.7f, t.z), new Vector3(t.x + s * .6f, 4.95f, t.z), new Vector3(t.x + s * .95f, 4.8f, t.z) }, .02f, k, 5); Kit.Cone(n, new Vector3(t.x + s * .95f, 4.72f, t.z), .24f, .05f, .18f, M("3f5a4a", .4f, .2f), null, 14); Kit.Ball(n, new Vector3(t.x + s * .95f, 4.62f, t.z), Vector3.one * .12f, Town.LampMat); Region.Lamp(a, n.TransformPoint(new Vector3(t.x + s * .95f, 4.4f, t.z)), "ffc27a", 15, 1.7f); }
        Action<Vector3, Vector3, float, int> Cable = (p, q, sag, lamps) => { var pt = new Vector3[11]; for (int i = 0; i < 11; i++) { float u = i / 10f; pt[i] = Vector3.Lerp(p, q, u) + Vector3.down * sag * 4 * u * (1 - u); } Kit.Pipe(n, pt, .009f, k, 4); for (int i = 1; i <= lamps; i++) { float u = i / (lamps + 1f); var c = Vector3.Lerp(p, q, u) + Vector3.down * (sag * 4 * u * (1 - u) + .06f); Kit.Cyl(n, c, .018f, .07f, k, null, false, 6); Kit.Ball(n, c + Vector3.down * .06f, Vector3.one * .075f, Town.LampMat); } };
        Cable(new Vector3(-4.1f, 4.6f, .1f), top[0], .5f, 7); Cable(new Vector3(4.1f, 4.6f, .1f), top[1], .8f, 9); Cable(top[0], top[1], .9f, 11); Cable(top[0], top[2], .6f, 0); Cable(top[1], top[3], .5f, 0); Cable(new Vector3(-10.9f, 2.9f, 8.4f), top[0], .2f, 0);
    }
    static void Weed(Transform n, Vector3 at, int k, float s) { var w = n.TransformPoint(at); w.y = .02f; Beiras.Capim(n, w, k * 61, s, k % 4, k % 5 == 0 ? 1 : 2); }
    static void Weeds(Transform n)
    {
        for (int i = 0; i < 58; i++) { float u = i / 58f * 88, x, z; if (u < 28) { x = -15.7f; z = u; } else if (u < 60) { x = u - 44; z = 27.7f; } else { x = 15.7f; z = 88 - u; } if (z < .4f || x < 0 && z > 2.2f && z < 10) continue; var at = new Vector3(x + R(-.12f, .12f), 0, z + R(-.4f, .4f)); if (i % 9 == 0) Deco.Put("wild", n, at + Vector3.down * .03f, i * 61, R(.7f, 1)); else Weed(n, at, i, R(.6f, 1.2f)); if (i % 3 == 0) Weed(n, at + new Vector3(.2f, 0, .35f), i + 1, .7f); }
        foreach (var q in new[] { new Vector3(-6.2f, 18.6f, .9f), new Vector3(2.6f, 17.2f, .8f), new Vector3(-.6f, 16.9f, .7f), new Vector3(9.4f, 19.6f, .9f), new Vector3(-11.3f, 18.9f, .8f), new Vector3(12.8f, 20.6f, 1), new Vector3(5.2f, 3.6f, .7f), new Vector3(8.9f, 3.4f, .8f), new Vector3(-10.8f, 21.7f, 1) }) { for (int k = 0; k < 4; k++) Weed(n, new Vector3(q.x + k % 2 * .32f, 0, q.y + k / 2 * .28f), k, q.z * (1 - k * .13f)); if (q.x > 5) Deco.Put("wild", n, new Vector3(q.x + .3f, -.03f, q.y + .2f), q.x * 80, q.z * .8f); }
        for (int i = 0; i < 34; i++) { float x = R(-11, 9), z = R(9, 22.6f); var m = M(i % 3 == 0 ? "8a5636" : i % 3 == 1 ? "8d9296" : "3a3532", .4f, .5f); if (i % 2 == 0) Kit.Cyl(n, new Vector3(x, .035f, z), R(.02f, .045f), R(.02f, .03f), m, new Vector3(0, 0, R(-8, 8)), false, 8); else Kit.Box(n, new Vector3(x, .035f, z), new Vector3(R(.05f, .22f), .025f, R(.03f, .09f)), m, false, new Vector3(0, R(0, 180), 0)); }
    }
    /// Drive-on scale: the needle knows everything.
    static void Scale(Transform n, Transform d)
    {
        var K = M("3a3f44", .4f, .6f); var pl = Kit.Pbr("corrugated_iron", 1.1f, Kit.Hex("8a8f92"), 1, .5f, .2f); Bx(n, -1.45f, 1.45f, -.1f, .06f, 3.0f, 7.4f, pl, true); foreach (float z in new[] { 2.96f, 7.44f }) Bx(n, -1.5f, 1.5f, -.1f, .045f, z - .05f, z + .05f, M("c9a22a", .3f)); foreach (float x in new[] { -1.5f, 1.5f }) Bx(n, x - .05f, x + .05f, -.1f, .064f, 2.94f, 7.46f, K);
        Kit.Box(n, new Vector3(2.35f, .6f, 5.2f), new Vector3(.34f, 1.24f, .3f), M("a8352c", .4f, .2f), true); Kit.Cyl(n, new Vector3(2.35f, 1.55f, 5.2f), .44f, .16f, M("a8352c", .4f, .2f), new Vector3(0, 0, 90), true, 26); Kit.Cyl(n, new Vector3(2.262f, 1.55f, 5.2f), .38f, .01f, M("f4efe2", .5f), new Vector3(0, 0, 90), false, 26); for (int i = 0; i < 11; i++) { float a = (-135 + i * 27) * Mathf.Deg2Rad; Kit.Box(n, new Vector3(2.252f, 1.55f + Mathf.Cos(a) * .32f, 5.2f + Mathf.Sin(a) * .32f), new Vector3(.008f, .06f, .012f), M("22262b"), false, new Vector3(a * Mathf.Rad2Deg, 0, 0)); }
        var nd = Kit.Node(d, new Vector3(2.244f, 1.55f, 5.2f), "ponteiro", new Vector3(-135, 0, 0)).transform; Kit.Box(nd, new Vector3(0, .13f, 0), new Vector3(.006f, .28f, .016f), M("c22a2a", .4f), false); Board(n, new Vector3(2.35f, 2.2f, 5.2f), 90, "BALANÇA", .12f, "f2c53a", "2a1a10"); Kit.Cyl(n, new Vector3(2.38f, 2.05f, 5.2f), .02f, .4f, K, null, false, 6);
        d.gameObject.AddComponent<Weigh>().Init(nd, n.TransformPoint(new Vector3(0, .06f, 5.2f)));
    }
}

/// The big scale of the yard: looks a few times a second who stands on it, only when you are close.
public class Weigh : MonoBehaviour
{
    Transform nd; Vector3 c; float t, kg, show, said = -99; Car last; public void Init(Transform needle, Vector3 at) { nd = needle; c = at; }
    void Update()
    {
        if (!Game.I || !Game.I.player) return; var p = Game.I.player; if ((p.transform.position - c).sqrMagnitude > 900) return; t -= Time.deltaTime;
        if (t <= 0) { t = .25f; kg = 0; Car on = null; foreach (var car in Car.All) if (car) { var q = car.transform.position - c; if (Mathf.Abs(q.x) < 1.1f && Mathf.Abs(q.z) < 1.6f && Mathf.Abs(q.y) < 1) { kg += car.def.mass; on = car; } } if (!p.Driving) { var q = p.transform.position - c; if (Mathf.Abs(q.x) < 1.4f && Mathf.Abs(q.z) < 2.2f && Mathf.Abs(q.y) < 1) kg += 54; } if (on != last) { last = on; if (on && Time.time - said > 20) { said = Time.time; Game.I.Say("Balança do Tião: " + Mathf.RoundToInt(on.def.mass) + " kg de " + on.def.name + ". O ponteiro tremeu de respeito.", UI.Cream); Sfx.At("clunk", c, .5f, .8f); } } }
        show = Mathf.Lerp(show, kg, 1 - Mathf.Exp(-Time.deltaTime * 4)); if (nd) nd.localEulerAngles = new Vector3(-135 + Mathf.Clamp01(show / 3000) * 270, 0, 0);
    }
}
