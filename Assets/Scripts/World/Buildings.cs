using System;
using System.Collections.Generic;
using UnityEngine;

/// Building toolkit and generic houses. Local frame: front on z=0 facing local -Z, building extends to +Z.
public static partial class Buildings
{
    public static Material Brick, RoofTile, Caquinho, Floor, Wood, Concrete, Dirt, Zinc, Fence, Flag, Azulejo; public static Material[] Leaf; public static Texture2D ConcreteTex;
    static readonly Dictionary<string, Material> dbl = new Dictionary<string, Material>();
    public static Material M(string h, float s = .15f, float m = 0) { return Kit.Mat(Kit.Hex(h), s, m); }
    /// Double-sided cached material.
    public static Material Dbl(string h, float s = .1f) { Material m; if (dbl.TryGetValue(h, out m) && m) return m; m = Kit.NewMat(Kit.Hex(h), s); m.SetFloat("_Cull", 0); return dbl[h] = m; }
    /// Painted plaster in any colour (keeps the relief and stains of the scan).
    public static Material Paint(string h, float light = 1.5f) { return Kit.Pbr("painted_plaster_wall", 3, Kit.Hex(h) * light, .7f, 1.2f, .06f); }
    static float Tn(float u, float v, float f, float o = 0) { return Town.TN(u, v, f, o); }
    static Material Pl(Texture2D t, float metres, float smooth = .15f, Color? tint = null) { var m = Kit.TexMat(t, smooth, null, tint); Town.Planar[m] = metres; return m; }

    public static void Init()
    {
        ConcreteTex = Kit.Tex("concrete", 256, 256, (u, v) => { float l = .56f + Tn(u, v, 6) * .13f + (Town.Hash(Mathf.Floor(u * 256), Mathf.Floor(v * 256)) - .5f) * .06f; if (Mathf.Min(Mathf.Repeat(u * 2, 1), Mathf.Repeat(v * 2, 1)) < .018f) l *= .7f; if (Tn(u, v, 8, 30) > .68f) l *= .88f; return new Color(l * 1.02f, l, l * .93f); });
        Brick = Kit.Pbr("red_brick_03", 1.8f); RoofTile = Kit.Pbr("clay_roof_tiles_02", 2.2f, Kit.Hex("ffd2ba") * 1.2f);
        Caquinho = Pl(Kit.Tex("caquinho", 256, 256, (u, v) =>
        {
            float x = u * 11, y = v * 11, d1 = 9, d2 = 9, id = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { float cx = Mathf.Floor(x) + i, cy = Mathf.Floor(y) + j, wx = Mathf.Repeat(cx, 11), wy = Mathf.Repeat(cy, 11); float px = cx + .15f + .7f * Town.Hash(wx, wy + 3), py = cy + .15f + .7f * Town.Hash(wx + 9, wy), d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py)); if (d < d1) { d2 = d1; d1 = d; id = Town.Hash(wx + 2, wy + 7); } else if (d < d2) d2 = d; }
            if (d2 - d1 < .07f) return new Color(.75f, .71f, .64f); return id < .7f ? new Color(.62f, .2f, .15f) * (.85f + id * .4f) : id < .87f ? new Color(.88f, .7f, .3f) : new Color(.13f, .12f, .13f);
        }), 1.5f, .45f);
        Floor = Pl(Kit.Tex("piso", 128, 128, (u, v) => { float a = Mathf.Repeat(u * 2, 1), b = Mathf.Repeat(v * 2, 1); if (Mathf.Min(a, b) < .02f) return new Color(.6f, .55f, .5f); float d = Mathf.Abs(a - .51f) + Mathf.Abs(b - .51f); return d > .36f && d < .42f ? new Color(.72f, .6f, .48f) : new Color(.88f, .83f, .74f) * (.94f + .1f * Tn(u, v, 6)); }), .9f, .6f);
        Azulejo = Pl(Kit.Tex("azulejo", 128, 128, (u, v) => { float a = Mathf.Repeat(u * 2, 1), b = Mathf.Repeat(v * 2, 1), x = a - .5f, y = b - .5f, r = Mathf.Sqrt(x * x + y * y), an = Mathf.Atan2(y, x); if (Mathf.Min(a, b) < .02f) return new Color(.7f, .72f, .74f); return r < .3f + .1f * Mathf.Cos(an * 4) && r > .17f || r < .07f || r > .6f ? new Color(.13f, .33f, .66f) : new Color(.93f, .94f, .95f); }), .4f, .7f);
        Wood = Kit.Pbr("wooden_planks", 1.6f, Kit.Hex("ffe6c8"), .9f);
        Concrete = Kit.Pbr("concrete_pavement", 3, Kit.Hex("f2ece0") * 1.5f, .9f, 1, .2f);
        Dirt = Kit.Pbr("dirt_floor", 4, Kit.Hex("ffe0c0") * 1.15f, .6f);
        Zinc = Kit.Pbr("corrugated_iron", 2.4f, Kit.Hex("e6ecee") * 1.1f, 1);
        Fence = new Material(Kit.Sh("Toon")); Fence.mainTexture = Kit.Tex("alambrado", 64, 64, (u, v) => { float a = Mathf.Repeat((u + v) * 2, 1), b = Mathf.Repeat((u - v) * 2, 1); return new Color(.62f, .66f, .68f, Mathf.Min(Mathf.Min(a, 1 - a), Mathf.Min(b, 1 - b)) < .07f ? 1 : 0); }); Fence.SetFloat("_Outline", 0); Fence.SetFloat("_Cull", 0); Fence.SetFloat("_Cutoff", .22f); Town.Planar[Fence] = .28f;
        Flag = Kit.TexMat(Kit.Tex("bandeira", 256, 180, (u, v) => { float x = (u - .5f) * 20, y = (v - .5f) * 14; if (Mathf.Abs(x) / 8.3f + Mathf.Abs(y) / 5.3f > 1) return new Color(0, .55f, .24f); float r = x * x + y * y; if (r > 12.2f) return new Color(1, .85f, .05f); float a = Mathf.Sqrt((x + 2) * (x + 2) + (y + 8) * (y + 8)); return a > 8 && a < 8.85f ? Color.white : new Color(.05f, .14f, .45f); }, false), .1f); Flag.SetFloat("_Cull", 0);
        var lt = Kit.Tex("folhas", 128, 128, (u, v) => { float a = Tn(u, v, 24), b = Tn(u, v, 11, 50); float l = .62f + .75f * (a - .3f) + .35f * (b - .4f); return new Color(l, l, l); }); string[] lc = { "2f6a2a", "f7c51d", "ee7fb4", "5d9a35", "5fa03c", "93a94a" };
        Leaf = Array.ConvertAll(lc, c => { var m = Pl(lt, 1.1f, .12f, Kit.Hex(c)); m.SetFloat("_Cull", 0); return m; });
    }

    // ---------- primitives ----------
    /// Box from min/max coordinates.
    public static GameObject Bx(Transform p, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool col = false) { return Kit.Box(p, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), m, col); }
    /// Straight wall with rectangular openings, given as (from, to, bottom, top) groups sorted along the wall.
    static void Wall(Transform p, bool alongX, float a0, float a1, float c, float th, float h0, float h1, Material m, bool col, params float[] op)
    {
        Action<float, float, float, float> S = (s, e, b, t) => { if (e - s < .01f || t - b < .01f) return; if (alongX) Bx(p, s, e, b, t, c - th / 2, c + th / 2, m, col); else Bx(p, c - th / 2, c + th / 2, b, t, s, e, m, col); };
        float x = a0; for (int i = 0; i + 3 < op.Length; i += 4) { S(x, op[i], h0, h1); S(op[i], op[i + 1], h0, op[i + 2]); S(op[i], op[i + 1], op[i + 3], h1); x = op[i + 1]; } S(x, a1, h0, h1);
    }
    /// Gable roof, ridge along X, walls end at height y.
    public static void Gable(Transform p, float x0, float x1, float z0, float z1, float y, float rise, float ov, Material roof, Material end)
    {
        float zm = (z0 + z1) / 2, hz = (z1 - z0) / 2, sl = rise / hz, X0 = x0 - ov, X1 = x1 + ov, ye = y - ov * sl, yr = y + rise, L = Mathf.Sqrt((hz + ov) * (hz + ov) + (yr - ye) * (yr - ye)) / 1.2f; var b = new MB(); var e = new MB(); var up = Vector3.up * .12f;
        foreach (int s in new[] { -1, 1 })
        {
            float zE = zm + s * (hz + ov); var n = new Vector3(0, hz, s * rise).normalized; Vector3 a = new Vector3(X0, ye, zE), c = new Vector3(X1, ye, zE), d = new Vector3(X1, yr, zm), f = new Vector3(X0, yr, zm); float U = (X1 - X0) / 1.2f;
Vector3 along = (f - a); int N = Mathf.Max(4, Mathf.RoundToInt((X1 - X0) / .2f)); for (int q = 0; q < N * 4; q++) { float w0 = Mathf.Abs(Mathf.Sin(q * Mathf.PI / 4)) * .055f, w1 = Mathf.Abs(Mathf.Sin((q + 1) * Mathf.PI / 4)) * .055f, u0 = (X1 - X0) * q / (N * 4f), u1 = (X1 - X0) * (q + 1) / (N * 4f); int k0 = b.v.Count; b.Quad(a + up + Vector3.right * u0 + n * w0, a + up + Vector3.right * u1 + n * w1, f + up + Vector3.right * u1 + n * w1, f + up + Vector3.right * u0 + n * w0, n); foreach (float w in new[] { w0, w1, w1, w0 }) b.c.Add(new Color32((byte)(130 + w * 2270), 255, 255, 255)); } while (b.c.Count < b.v.Count) b.c.Add(new Color32(255, 255, 255, 255)); b.Quad(a, c, d, f, -n, Vector2.zero, new Vector2(U, 0), new Vector2(U, L), new Vector2(0, L)); b.Quad(a, c, c + up, a + up, new Vector3(0, 0, s), Vector2.zero, new Vector2(U, 0), new Vector2(U, .1f), new Vector2(0, .1f));
            b.Quad(a, f, f + up, a + up, Vector3.left); b.Quad(c, d, d + up, c + up, Vector3.right);
        }
        e.Tri(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, yr, zm), Vector3.left); e.Tri(new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x1, yr, zm), Vector3.right);
        while (b.c.Count < b.v.Count) b.c.Add(new Color32(200, 255, 255, 255)); Kit.MeshObj(p, b.Mesh(), roof, Vector3.zero, null, null, "telhado"); Kit.MeshObj(p, e.Mesh(), end, Vector3.zero, null, null, "oitao"); Kit.Cyl(p, new Vector3((X0 + X1) / 2, yr + .1f, zm), .12f, X1 - X0, M("a8492c", .1f), new Vector3(0, 0, 90), false, 8);
    }
    static Material glass { get { return M("27343c", .88f, .1f); } }
    public static void Window(Transform p, float x, float y, float z, float w, float h, Material frame, bool grille, bool lit = false, bool box = false)
    {
        Bx(p, x - w / 2 - .09f, x + w / 2 + .09f, y - .09f, y + h + .09f, z - .05f, z + .02f, frame); Bx(p, x - w / 2, x + w / 2, y, y + h, z - .07f, z, lit ? Town.LampMat : glass); Bx(p, x - .03f, x + .03f, y, y + h, z - .095f, z - .02f, frame); Bx(p, x - w / 2 - .14f, x + w / 2 + .14f, y - .15f, y - .085f, z - .16f, z, frame);
        if (grille) { var g = M("e9e6dc", .4f); for (float gx = x - w / 2 + .08f; gx < x + w / 2; gx += .16f) Bx(p, gx - .01f, gx + .01f, y, y + h, z - .15f, z - .13f, g); foreach (float gy in new[] { .12f, .5f, .88f }) Bx(p, x - w / 2, x + w / 2, y + h * gy - .01f, y + h * gy + .01f, z - .155f, z - .125f, g); }
        if (box) { Bx(p, x - w / 2, x + w / 2, y - .36f, y - .16f, z - .32f, z - .06f, M("9c4f2c")); for (int i = 0; i < 6; i++) Kit.Box(p, new Vector3(x - w / 2 + (i + .5f) * w / 6, y - .1f, z - .2f), new Vector3(.16f, .18f, .16f), i % 2 == 0 ? M("e8447c") : Leaf[3], false, new Vector3(20 * i, 33 * i, 10)); }
    }
    public static void Door(Transform p, float x, float y, float z, float w, float h, Material m, Material frame)
    { Bx(p, x - w / 2 - .1f, x + w / 2 + .1f, y, y + h + .1f, z - .05f, z + .02f, frame); Bx(p, x - w / 2, x + w / 2, y, y + h, z - .08f, z, m); foreach (float k in new[] { .12f, .56f }) foreach (int s in new[] { -1, 1 }) Bx(p, x + s * w * .24f - w * .17f, x + s * w * .24f + w * .17f, y + h * k, y + h * (k + .34f), z - .1f, z, m); Kit.Ball(p, new Vector3(x + w * .4f, y + h * .47f, z - .12f), Vector3.one * .07f, M("d6b45a", .7f, .8f)); }
    public static void Tank(Transform p, Vector3 pos, float r = .7f) { var b = M("2470bf", .45f); Kit.Cone(p, pos + Vector3.up * .45f, r * .85f, r, .9f, b, null, 18); Kit.Cyl(p, pos + Vector3.up * .93f, r * 1.05f, .07f, b, null, false, 18); Kit.Cone(p, pos + Vector3.up * 1.05f, r, r * .25f, .18f, b, null, 18); }
    public static void Pot(Transform p, Vector3 pos, float s = 1, string flower = null) { Deco.Put(flower == null ? "pot_fern" : Town.R(0, 1) < .5f ? "pot_flor" : "pot_bou", p, pos, Town.R(0, 360), s * 1.05f); }
    public static void Sign(Transform p, float x0, float x1, float y0, float y1, float z, string text, string bg, string fg, string sub = null)
    {
        Bx(p, x0 - .06f, x1 + .06f, y0 - .06f, y1 + .06f, z - .06f, z, M(fg, .3f)); Bx(p, x0, x1, y0, y1, z - .09f, z - .03f, M(bg, .35f)); float h = y1 - y0, s = Mathf.Min(h * (sub == null ? .62f : .46f), (x1 - x0) * .94f / (text.Length * .6f)); Kit.Text(p, new Vector3((x0 + x1) / 2, (y0 + y1) / 2 + (sub == null ? 0 : h * .14f), z - .11f), text, s, Kit.Hex(fg)); if (sub != null) Kit.Text(p, new Vector3((x0 + x1) / 2, y0 + h * .17f, z - .11f), sub, Mathf.Min(h * .2f, (x1 - x0) * .9f / (sub.Length * .56f)), Kit.Hex(fg), null, TextAnchor.MiddleCenter, FontStyle.Normal);
    }
    public static void Awning(Transform p, float x0, float x1, float y, float depth, string a, string b) { int n = Mathf.RoundToInt((x1 - x0) / .45f); float w = (x1 - x0) / n; for (int i = 0; i < n; i++) { var m = M(i % 2 == 0 ? a : b); float x = x0 + (i + .5f) * w; Kit.Box(p, new Vector3(x, y - .16f, -depth / 2), new Vector3(w, .03f, depth), m, false, new Vector3(-18, 0, 0)); Kit.Box(p, new Vector3(x, y - .16f - depth * .16f - .1f, -depth * .97f), new Vector3(w, .22f, .02f), m, false); } }

    // ---------- generic houses ----------
    /// roof 0 gable tiles, 1 flat slab with parapet. muro: garden wall with gate in front.
    public static Transform House(Transform area, float x, float z, float yaw, float w, float d, int floors, string wall, string band, int roof, bool muro = false)
    {
        var n = Kit.Node(area, new Vector3(x, 0, z), "casa", new Vector3(0, yaw, 0)).transform; Town.Occupy(n, -w / 2 - .5f, w / 2 + .5f, -.3f, d + (muro ? 4 : 1)); float f = muro ? 3.6f : .35f, b = f + d, h = .18f + floors * 2.95f, hw = w / 2; Material W = Paint(wall), B = Paint(band, 1.7f), F = M(Town.Pick("f4f0e4", "f4f0e4", "5b3a26", "2f5d50"), .3f); bool gate = muro;
        Bx(n, -hw - .15f, hw + .15f, -.1f, .18f, f - .15f, b + .15f, M("a39d91")); Deco.Slab(n, new Vector3(-hw, .18f, f), new Vector3(hw, h, b), W); Deco.Slab(n, new Vector3(-hw - .025f, .18f, f - .025f), new Vector3(hw + .025f, 1.05f, b + .025f), B, false); Bx(n, -hw - .035f, hw + .035f, 1.04f, 1.09f, f - .035f, b + .035f, F); Extras(n, hw, f, h, floors); foreach (float s in new[] { -hw, hw - .3f }) Bx(n, s - .04f, s + .34f, 1.05f, h, f - .04f, f + .3f, F);
        for (int i = 1; i < floors; i++) Bx(n, -hw - .08f, hw + .08f, .18f + i * 2.95f - .1f, .18f + i * 2.95f + .1f, f - .1f, b + .08f, F);
        int bays = Mathf.Max(2, Mathf.RoundToInt(w / 3.2f)), door = Town.Pick(0, bays - 1, bays / 2); float bw = (w - .8f) / bays;
        for (int k = 0; k < floors; k++) for (int i = 0; i < bays; i++)
        {
            float cx = -hw + .4f + bw * (i + .5f), y = .18f + k * 2.95f; bool lit = Town.R(0, 1) < .35f;
            if (k == 0 && i == door) { Toys.DoorBell(n, new Vector3(cx, y, f - .1f)); Door(n, cx, y, f, 1, 2.15f, M(Town.Pick("7a4322", "315f7c", "8c2f2f", "4c6b3a"), .35f), F); Bx(n, cx - .8f, cx + .8f, 0, .12f, f - .6f, f, M("8f8a80")); Bx(n, cx - .9f, cx + .9f, y + 2.45f, y + 2.55f, f - .8f, f, F); Kit.Cyl(n, new Vector3(cx + .75f, y + 2.1f, f - .1f), .08f, .16f, Town.LampMat, null, false, 10); }
            else if (k == 1 && i == bays / 2) { Bx(n, cx - 1.3f, cx + 1.3f, y - .02f, y + .12f, f - 1, f, F); Door(n, cx, y + .12f, f, 1.2f, 2.05f, glass, F); var rail = M("33373a", .4f, .5f); for (float rx = cx - 1.25f; rx <= cx + 1.26f; rx += .156f) Bx(n, rx - .01f, rx + .01f, y + .12f, y + 1, f - .97f, f - .95f, rail); Bx(n, cx - 1.28f, cx + 1.28f, y + 1, y + 1.05f, f - .99f, f - .93f, rail); foreach (int s in new[] { -1, 1 }) Bx(n, cx + s * 1.26f - .015f, cx + s * 1.26f + .015f, y + 1, y + 1.05f, f - .95f, f, rail); if (Town.R(0, 1) < .6f) Kit.Card(n, new Vector3(cx, y + .62f, f - 1.02f), new Vector2(1.1f, .77f), Flag); }
            else Window(n, cx, y + 1.0f, f, Mathf.Min(1.5f, bw - .7f), 1.15f, F, k == 0, lit, Town.R(0, 1) < .3f);
        }
        if (roof == 0) { Gable(n, -hw, hw, f, b, h, d * .2f, .55f, RoofTile, W); Bx(n, -hw - .55f, hw + .55f, h - .33f, h - .22f, f - .68f, f - .6f, M("8b8f92", .4f, .4f)); if (Town.R(0, 1) < .5f) { Bx(n, -1, 1, h, h + d * .2f + .3f, b - 2, b - .5f, W); Tank(n, new Vector3(0, h + d * .2f + .3f, b - 1.25f)); } }
        else
        {
            Bx(n, -hw - .1f, hw + .1f, h, h + .14f, f - .1f, b + .1f, F); Bx(n, -hw, hw, h + .14f, h + .8f, f, f + .15f, W); foreach (float s in new[] { -hw, hw - .15f }) Bx(n, s, s + .15f, h + .14f, h + .8f, f + .15f, b, W); Bx(n, -hw - .04f, hw + .04f, h + .8f, h + .88f, f - .04f, f + .19f, F); Tank(n, new Vector3(hw * .45f, h + .14f, b - 2));
            var bar = M("8a4a2c", .2f, .4f); for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) Kit.Box(n, new Vector3(-hw + .4f + i * (w - .8f) / 2 + (j % 2) * .12f, h + 1.2f, b - .3f - (j / 2) * .12f), new Vector3(.02f, .9f, .02f), bar, false, new Vector3(Town.R(-6, 6), 0, Town.R(-6, 6)));
            for (int i = 0; i < 6; i++) Bx(n, -hw + 1 + i * .55f, -hw + 1.4f + i * .55f, h + 1.05f - i % 2 * .1f, h + 1.7f, b - 1.52f, b - 1.5f, M(Town.Pick("f4f4f0", "e85a6b", "4aa3d8", "f6d04a", "77c37a"))); Bx(n, -hw + .4f, hw - .4f, h + 1.69f, h + 1.71f, b - 1.52f, b - 1.5f, bar);
        }
        if (Town.R(0, 1) < .6f) { float ax = -hw + .4f + bw, ay = h - .82f; Deco.Prop("exterior_aircon_unit", n, ax, ay, f - .22f, 0, .52f); foreach (float s in new[] { -.3f, .3f }) Bx(n, ax + s - .02f, ax + s + .02f, ay - .04f, ay, f - .4f, f, M("8b8f92", .4f, .5f)); Kit.Pipe(n, new[] { new Vector3(ax + .4f, ay + .1f, f - .05f), new Vector3(ax + .48f, ay - .3f, f - .04f), new Vector3(ax + .48f, .3f, f - .04f) }, .015f, M("e6e2d8"), 5); }
        if (Town.R(0, 1) < .5f) { var dish = Kit.MeshObj(n, Kit.Lathe("dish", new[] { new Vector2(0, 0), new Vector2(.25f, .04f), new Vector2(.45f, .15f), new Vector2(.44f, .17f), new Vector2(.24f, .06f), new Vector2(0, .02f) }, 16), M("c9ccd0", .4f), new Vector3(-hw + 1, h + (roof == 0 ? .55f : 1.2f), f + .4f), new Vector3(-50, 25, 0)); }
        if (gate)
        {
            float g0 = door <= bays / 2 && door == 0 ? -hw + .8f : -.8f, g1 = g0 + 1.6f; foreach (var s in new[] { new Vector2(-hw - .3f, g0), new Vector2(g1, hw + .3f) }) { Bx(n, s.x, s.y, -.1f, 1.7f, 0, .18f, W, true); Bx(n, s.x - .02f, s.y + .02f, -.1f, .6f, -.02f, .2f, B); Bx(n, s.x - .05f, s.y + .05f, 1.7f, 1.78f, -.05f, .23f, F); }
            foreach (float s in new[] { -hw - .3f, hw + .12f }) Bx(n, s, s + .18f, -.1f, 1.7f, .18f, f, W, true); Gate(n, g0, g1, 1.75f, .09f, true); Bx(n, g0, g1, 0, .06f, .18f, f - .6f, Concrete); Town.Hedge(n, g1 + .4f, hw - .1f, .75f, .9f, 1.5f, true); Pot(n, new Vector3(g0 - .3f, 0, f - .5f), 1.2f, "f2a43a"); if (w > 9.5f) Town.Palm(n, new Vector3(door == 0 ? hw - .9f : -hw + .9f, 0, 2.3f), 5);
        }
        else { Pot(n, new Vector3(-hw + .3f, .12f, -.75f), 1.1f, Town.Pick("e8447c", "f2a43a", null)); Kit.Text(n, new Vector3(-hw + .4f + bw * (door + .5f) - .85f, 1.75f, f - .03f), Mathf.RoundToInt(Mathf.Abs(x) * 3 + 11).ToString(), .16f, Kit.Hex("2b2b2b")); }
        return n;
    }
    /// Meter box, downpipes, wall lamp, cables: the small things every house has.
    static void Extras(Transform n, float hw, float f, float h, int floors)
    {
        var pipe = M("c9c4b6", .3f); foreach (float s in new[] { -hw + .18f, hw - .18f }) { Kit.Cyl(n, new Vector3(s, h / 2, f - .1f), .045f, h, pipe, null, false, 8); foreach (float y in new[] { .8f, h * .55f, h - .4f }) Bx(n, s - .06f, s + .06f, y, y + .04f, f - .14f, f, M("8b8f92", .4f, .5f)); }
        Bx(n, hw - .75f, hw - .4f, 1.25f, 1.7f, f - .1f, f, M("9ba2a6", .4f, .3f)); Kit.Cyl(n, new Vector3(hw - .575f, 1.52f, f - .11f), .09f, .03f, M("dfe9ee", .8f), new Vector3(90, 0, 0), false, 14); Kit.Pipe(n, new[] { new Vector3(hw - .5f, 1.7f, f - .04f), new Vector3(hw - .5f, h - .3f, f - .04f) }, .018f, M("4b4f52"), 5);
        if (Town.R(0, 1) < .5f) Kit.Pipe(n, new[] { new Vector3(-hw + .3f, h - .25f, f - .05f), new Vector3(0, h - .38f, f - .06f), new Vector3(hw - .5f, h - .28f, f - .05f) }, .012f, M("17171a"), 4); if (Town.R(0, 1) < .35f) Deco.Put("samambaia", n, new Vector3(-hw + .9f, Mathf.Min(h, 3.1f) - .1f, f - .45f), 0, .75f);
    }
    public static void Gate(Transform p, float x0, float x1, float h, float z, bool col)
    { var m = M("23282b", .45f, .6f); foreach (float y in new[] { .12f, h * .55f, h - .1f }) Bx(p, x0, x1, y, y + .05f, z - .025f, z + .025f, m); for (float x = x0 + .04f; x < x1; x += .13f) { Bx(p, x - .011f, x + .011f, .08f, h + .08f, z - .012f, z + .012f, m); Kit.Cone(p, new Vector3(x, h + .13f, z), .025f, 0, .1f, m, null, 6); } if (col) { var c = Kit.Node(p, new Vector3((x0 + x1) / 2, h / 2, z), "gate").AddComponent<BoxCollider>(); c.size = new Vector3(x1 - x0, h, .08f); } }

    // ---------- open-fronted shop you can walk into ----------
    /// od = depth of the walkable part. Floor top is at y .14.
    public static Transform Shop(Transform area, float x, float z, float yaw, float w, float d, float od, string wall, string band, string sign, string sub, string bg, string fg, string awn = null)
    {
        var n = Kit.Node(area, new Vector3(x, 0, z), "loja", new Vector3(0, yaw, 0)).transform; const float h = 3.5f; float hw = w / 2; Town.Occupy(n, -hw, hw, -.3f, d); Material W = Paint(wall), B = Paint(band, 1.7f), In = Paint("fff2dc", 1.6f), F = M("f4f0e4", .3f); var room = new Bounds(); { Vector3 q0 = new Vector3(-hw + .2f, .14f, -3), q1 = new Vector3(hw - .2f, h - .16f, od); room.SetMinMax(q0, q1); }
        Bx(n, -hw, hw, -.1f, .14f, 0, d, Floor, true); foreach (int s in new[] { -1, 1 }) { float a = s * hw, b = s * (hw - .2f); Bx(n, a, b, .14f, h, 0, od, W, true); Deco.Slab(n, new Vector3(Mathf.Min(b, b - s * .03f), .14f, .2f), new Vector3(Mathf.Max(b, b - s * .03f), h - .16f, od), In, false, room); Deco.Slab(n, new Vector3(Mathf.Min(b, b - s * .055f), .14f, .2f), new Vector3(Mathf.Max(b, b - s * .055f), 1.2f, od), B, false, room); Bx(n, b, b - s * .45f, .14f, 2.75f, .02f, .3f, W, true); Bx(n, a + s * .02f, b - s * .47f, .14f, 1.1f, -.02f, .32f, B); }
        Bx(n, -hw, hw, .14f, h, od, d, W, true); Deco.Slab(n, new Vector3(-hw + .2f, .14f, od - .03f), new Vector3(hw - .2f, h - .16f, od), In, false, room); Deco.Slab(n, new Vector3(-hw + .2f, .14f, od - .055f), new Vector3(hw - .2f, 1.2f, od), B, false, room); Bx(n, -hw + .2f, hw - .2f, h - .16f, h, .2f, od, F); Bx(n, -hw, hw, 2.75f, h + .75f, 0, .2f, W, true); Bx(n, -hw - .06f, hw + .06f, h + .75f, h + .85f, -.06f, .26f, F); Bx(n, -hw, hw, h, h + .12f, .2f, d, M("9d978c")); foreach (float s in new[] { -hw, hw - .15f }) Bx(n, s, s + .15f, h + .12f, h + .6f, .2f, d, W);
        Kit.Cyl(n, new Vector3(0, 2.72f, .16f), .15f, w - 1.35f, Zinc, new Vector3(0, 0, 90), false, 12); Sign(n, -hw + .35f, hw - .35f, 2.98f, h + .55f, 0, sign, bg, fg, sub); foreach (float s in new[] { -hw * .5f, hw * .5f }) { Deco.Put("tubelight", n, new Vector3(s, h - .32f, od * .5f), 0, .9f); Bx(n, s - .25f, s + .25f, h + .62f, h + .68f, -.4f, -.12f, Town.LampMat); }
        if (awn != null) Awning(n, -hw + .1f, hw - .1f, 2.92f, 1.2f, awn, "f7f3e8"); Tank(n, new Vector3(hw - 1.4f, h + .12f, d - 1.4f)); return n;
    }

    // ---------- interactions and shared props ----------
    public static void Sell(GameObject g, string label, float price, float hunger, float fatigue, string who, string id, params string[] lines)
    {
        Simple.On(g, () => "[E] " + label + "  " + Game.Brl(price), p =>
        {
            if (!Game.I.Pay(price, label)) return; Game.I.hunger = Mathf.Max(0, Game.I.hunger - hunger); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - fatigue); Sfx.Play("eat");
            if (who != null && lines.Length > 0) Game.I.Speak(who, lines[UnityEngine.Random.Range(0, lines.Length)], id == null ? null : Girl.Portrait(id)); else Game.I.Say("Hmm, " + label + "! Delícia.", Kit.Hex("ffe08a"));
        });
    }
    static readonly string[] groceries = { "arroz", "feijao", "cafe", "biscoito", "leite", "sabao", "macarrao", "bolacha", "achoc", "molho", "milho", "racao" };
    static readonly Dictionary<string, Mesh> boxMesh = new Dictionary<string, Mesh>();
    /// Product box with a printed front (atlas w_boxes). pos = bottom centre.
    public static void BoxOf(Transform p, Vector3 pos, float w, float h, float d, string cell)
    {
        Mesh m; if (!boxMesh.TryGetValue(cell, out m) || !m) { var u = DecorCells.Uv["w_boxes/" + cell]; Vector2 a = new Vector2(u.x, u.y), b = new Vector2(u.z, u.y), c = new Vector2(u.z, u.w), e = new Vector2(u.x, u.w), t = new Vector2(u.x + .004f, u.w - .02f); var q = new MB(); q.Quad(new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(.5f, 1, -.5f), new Vector3(-.5f, 1, -.5f), Vector3.back, a, b, c, e); q.Quad(new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 1, .5f), new Vector3(.5f, 1, -.5f), Vector3.right, a, b, c, e); q.Quad(new Vector3(-.5f, 0, .5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1, -.5f), new Vector3(-.5f, 1, .5f), Vector3.left, a, b, c, e); q.Quad(new Vector3(-.5f, 1, -.5f), new Vector3(.5f, 1, -.5f), new Vector3(.5f, 1, .5f), new Vector3(-.5f, 1, .5f), Vector3.up, t, t, t, t); boxMesh[cell] = m = q.Mesh(); }
        Kit.MeshObj(p, m, Deco.Atlas("w_boxes"), pos, new Vector3(0, Town.R(-5, 5), 0), new Vector3(w, h, d), "caixa");
    }
    static readonly string[] pack = { "e84b3c", "f5b921", "2f8fd0", "3aa655", "f2f0e6", "d454a0", "8a4fbf", "f07f2a" };
    public static void Shelf(Transform p, float x, float z, float yaw, float w, float h, bool bottles = false)
    {
        var n = Kit.Node(p, new Vector3(x, .14f, z), "prateleira", new Vector3(0, yaw, 0)).transform; var m = M("d9d5ca", .3f); Bx(n, -w / 2, w / 2, 0, h, .17f, .2f, m); foreach (float s in new[] { -w / 2, w / 2 - .03f }) Bx(n, s, s + .03f, 0, h, -.18f, .17f, m); int L = Mathf.RoundToInt(h / .45f);
        for (int l = 0; l < L; l++) { float y = .08f + l * h / L; Bx(n, -w / 2 + .03f, w / 2 - .03f, y, y + .025f, -.18f, .17f, m); var c = M(pack[(l * 3 + (int)(Mathf.Abs(x) * 7)) % 8], .4f); for (float bx = -w / 2 + .12f; bx < w / 2 - .08f; bx += .17f) { if (Town.R(0, 1) < .3f) c = M(Town.Pick(pack), .4f); float bh = Town.R(.16f, .27f); if (bottles) { Kit.Cyl(n, new Vector3(bx, y + .13f, -.05f), .04f, .2f, c, null, false, 8); Kit.Cyl(n, new Vector3(bx, y + .27f, -.05f), .015f, .09f, c, null, false, 6); } else BoxOf(n, new Vector3(bx, y + .025f, -.02f), .145f, bh, .2f, Town.Pick(groceries)); } }
        var col = n.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, h / 2, 0); col.size = new Vector3(w, h, .4f);
    }
    public static void PlasticSet(Transform p, float x, float y, float z, float yaw, int chairs = 4, string c = "f6c915")
    {
        var n = Kit.Node(p, new Vector3(x, y, z), "mesa", new Vector3(0, yaw, 0)).transform; var m = M(c, .45f); var leg = M("e9e4d4", .4f); Bx(n, -.35f, .35f, .7f, .74f, -.35f, .35f, m, true); Kit.Text(n, new Vector3(0, .757f, 0), "Guaraná\nKawaii", .1f, Kit.Hex("c22a2a"), new Vector3(90, 0, 0));
        foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Kit.Box(n, new Vector3(s * .3f, .35f, 0), new Vector3(.035f, .8f, .035f), leg, false, new Vector3(k * 27, 0, 0));
        for (int i = 0; i < chairs; i++) { var q = Kit.Node(n, Quaternion.Euler(0, i * 90, 0) * new Vector3(0, 0, .72f + i % 2 * .1f), "cadeira", new Vector3(0, i * 90 + Town.R(-14, 14), 0)).transform; Bx(q, -.2f, .2f, .42f, .455f, -.2f, .2f, m); foreach (int s in new[] { -1, 1 }) { Kit.Box(q, new Vector3(s * .18f, .22f, 0), new Vector3(.03f, .5f, .03f), leg, false, new Vector3(28, 0, 0)); Kit.Box(q, new Vector3(s * .18f, .45f, .06f), new Vector3(.03f, .95f, .03f), leg, false, new Vector3(14, 0, 0)); } Kit.Box(q, new Vector3(0, .76f, .17f), new Vector3(.38f, .24f, .025f), m, false, new Vector3(14, 0, 0)); var c2 = q.gameObject.AddComponent<BoxCollider>(); c2.center = new Vector3(0, .3f, .05f); c2.size = new Vector3(.4f, .6f, .4f); }
        if (chairs > 2) { Kit.Cyl(n, new Vector3(.12f, .87f, .08f), .035f, .24f, M("2f6b34", .8f), null, false, 10); Kit.Cyl(n, new Vector3(-.13f, .79f, -.05f), .03f, .1f, M("d9a441", .8f), null, false, 10); }
    }
    public static GameObject Fridge(Transform p, float x, float y, float z, float yaw, string brand, string col) { var g = Kit.Node(p, new Vector3(x, y, z), "geladeira", new Vector3(0, yaw, 0)); Deco.Put("drinks", g.transform, Vector3.zero); return g; }
    static void Poster(Transform p, string id, Vector3 pos, float h, float yaw, bool frame = true, int variant = 0)
    {
        var t = Girl.Poster(id, variant); float w = t && t.height > 0 ? h * t.width / t.height : h * .7f; var n = Kit.Node(p, pos, "poster_" + id, new Vector3(0, yaw, 0)).transform; if (frame) Kit.Box(n, Vector3.zero, new Vector3(w + .06f, h + .06f, .02f), M("f7f2ea", .3f), false);
        if (t) Kit.Card(n, new Vector3(0, 0, -.03f), new Vector2(w, h), Kit.TexMat(t, .25f)); else { Kit.Card(n, new Vector3(0, 0, -.03f), new Vector2(w, h), M("f7a8c8")); Kit.Text(n, new Vector3(0, 0, -.05f), "♥\n" + id, h * .16f, Color.white); }
    }
}
