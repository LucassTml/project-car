using System;
using UnityEngine;

/// Windows, doors, parapets and garden walls of the houses, made as few small meshes without hidden faces. Fronts look along -Z, z = face of the wall.
/// Vertex colour red = baked shading (see Town.Merge). Meshes named "detail" are only drawn up to 110 m.
public static class Facade
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }
    static readonly string[] Cloth = { "fff3e2", "f0d8b0", "cfe3f2", "f6e2a8", "d9ecd0" }, Wood = { "2f6f66", "8c3b2a", "315f7c", "5b3a26", "4c6b3a", "7a3b2a" };

    /// Box without its back face; low = shading at the bottom, top = at the top (0..255).
    static void Bar(MB b, float x0, float x1, float y0, float y1, float z0, float z1, int low = 255, int top = 255, bool ends = true)
    {
        Vector3 a = new Vector3(x0, y0, z0), c = new Vector3(x1, y0, z0), d = new Vector3(x1, y1, z0), e = new Vector3(x0, y1, z0), k = new Vector3(0, 0, z1 - z0); Color32 L = new Color32((byte)low, 0, 0, 255), T = new Color32((byte)top, 0, 0, 255), D = new Color32((byte)(low * .72f), 0, 0, 255);
        b.Quad(a, c, d, e, Vector3.back); b.c.Add(L); b.c.Add(L); b.c.Add(T); b.c.Add(T); b.Quad(a, a + k, e + k, e, Vector3.left); b.c.Add(L); b.c.Add(D); b.c.Add(D); b.c.Add(T); b.Quad(c, c + k, d + k, d, Vector3.right); b.c.Add(L); b.c.Add(D); b.c.Add(D); b.c.Add(T);
        if (!ends) return; b.Quad(e, d, d + k, e + k, Vector3.up); for (int i = 0; i < 4; i++) b.c.Add(T); b.Quad(a, c, c + k, a + k, Vector3.down); for (int i = 0; i < 4; i++) b.c.Add(D);
    }
    static void Plate(MB b, float x0, float x1, float y0, float y1, float z, int low, int top) { b.Quad(new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.back); Color32 L = new Color32((byte)low, 0, 0, 255), T = new Color32((byte)top, 0, 0, 255); b.c.Add(L); b.c.Add(L); b.c.Add(T); b.c.Add(T); }
    static void Put(Transform p, MB b, Material m, string name = "fachada") { if (b.v.Count > 0) Kit.MeshObj(p, b.Mesh(), m, Vector3.zero, null, null, name); }
    static void Turn(Transform p, float x, float z, float yaw, Action<Transform> make) { make(Kit.Node(p, new Vector3(x, 0, z), "lado", new Vector3(0, yaw, 0)).transform); }

    /// style: 0 plain, 1 wooden shutters, 2 little ledge above
    public static void Window(Transform p, float x, float y, float z, float w, float h, Material frame, bool grille, bool lit, bool box, int style = 0)
    {
        int id = Mathf.Abs(Mathf.RoundToInt(x * 13 + y * 7 + p.position.x * 3 + p.position.z)); var f = new MB(); var g = new MB(); float l = x - w / 2, r = x + w / 2, t = y + h; lit |= id % 5 < 2; /* its own hours, see BR/Window */ const float A = .085f;
        Bar(f, l - A, l, y - .02f, t + A, z - .085f, z, 225, 255); Bar(f, r, r + A, y - .02f, t + A, z - .085f, z, 225, 255); Bar(f, l, r, t, t + A, z - .085f, z, 200, 255, true); Bar(f, l - A - .05f, r + A + .05f, y - .085f, y - .015f, z - .15f, z, 235, 255);
        if (style == 2) { Bar(f, l - A - .10f, r + A + .10f, t + A + .02f, t + A + .08f, z - .20f, z, 215, 255); }
        // two leaves with a cross bar, set back behind the surround
        float s = .038f; Bar(f, x - .035f, x + .035f, y, t, z - .058f, z - .02f, 235, 190, false); foreach (float q in new[] { l, r - s }) Bar(f, q, q + s, y, t, z - .050f, z - .02f, 235, 190, false); Bar(f, l + s, r - s, y + h * .70f, y + h * .70f + .032f, z - .046f, z - .02f, 225, 225); Bar(f, l + s, r - s, y, y + s, z - .050f, z - .02f, 235, 235); Put(p, f, frame);
        Plate(g, l, r, y, t, z - .012f, 255, 120); if (lit) for (int i = 0; i < 4; i++) { var wc = g.c[i]; wc.g = (byte)(id * 73 % 250); wc.b = (byte)(id * 37 % 251); g.c[i] = wc; } Put(p, g, lit ? Town.WinMat : M("35464f", .88f, .1f));
        // curtains drawn to the sides, with folds
        var c = new MB(); float cw = w * (.20f + id % 3 * .05f); foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float a0 = (q < 0 ? l + s : r - s) - q * cw * i / 4, a1 = (q < 0 ? l + s : r - s) - q * cw * (i + 1) / 4; float n0 = i % 2 == 0 ? .020f : .031f, n1 = i % 2 == 0 ? .031f : .020f; float yb = y + s; c.Quad(new Vector3(a0, yb, z - n0), new Vector3(a1, yb, z - n1), new Vector3(a1, t, z - n1), new Vector3(a0, t, z - n0), Vector3.back); byte k0 = (byte)(i % 2 == 0 ? 165 : 245), k1 = (byte)(i % 2 == 0 ? 245 : 165); c.c.Add(new Color32(k0, 0, 0, 255)); c.c.Add(new Color32(k1, 0, 0, 255)); c.c.Add(new Color32((byte)(k1 * .7f), 0, 0, 255)); c.c.Add(new Color32((byte)(k0 * .7f), 0, 0, 255)); }
        Put(p, c, M(Cloth[Mathf.Abs(Mathf.RoundToInt(p.position.x)) % 5], .1f), "detail");
        if (style == 1)
        {
            var v = new MB(); var d = new MB(); float sw = Mathf.Min(.46f, w * .46f); foreach (int q in new[] { -1, 1 })
            {
                float a = q < 0 ? l - A - .02f - sw : r + A + .02f, b = a + sw; Bar(v, a, a + .05f, y - .01f, t + .03f, z - .055f, z, 225, 255); Bar(v, b - .05f, b, y - .01f, t + .03f, z - .055f, z, 225, 255); foreach (float yy in new[] { y - .01f, y + h * .47f, t - .03f }) Bar(v, a + .05f, b - .05f, yy, yy + .06f, z - .055f, z, 230, 230); Plate(v, a + .05f, b - .05f, y, t, z - .012f, 120, 120);
                int N = Mathf.Max(4, Mathf.RoundToInt(h / .11f)); for (int i = 0; i < N; i++) { float y0 = y + .05f + (h - .08f) * i / N, y1 = y0 + (h - .08f) / N * .86f; d.Quad(new Vector3(a + .05f, y0, z - .046f), new Vector3(b - .05f, y0, z - .046f), new Vector3(b - .05f, y1, z - .020f), new Vector3(a + .05f, y1, z - .020f), Vector3.back); d.c.Add(new Color32(255, 0, 0, 255)); d.c.Add(new Color32(255, 0, 0, 255)); d.c.Add(new Color32(170, 0, 0, 255)); d.c.Add(new Color32(170, 0, 0, 255)); }
            }
            var wood = M(Wood[Mathf.Abs(Mathf.RoundToInt(p.position.x * 1.7f)) % 6], .3f); Put(p, v, wood); Put(p, d, wood, "detail");
        }
        if (grille) { var b = new MB(); int n = Mathf.Max(3, Mathf.RoundToInt(w / .17f)); for (int i = 0; i <= n; i++) { float gx = Mathf.Lerp(l + .02f, r - .02f, i / (float)n); Bar(b, gx - .009f, gx + .009f, y, t, z - .135f, z - .118f, 255, 255, false); } foreach (float gy in new[] { .10f, .52f, .90f }) Bar(b, l, r, y + h * gy - .011f, y + h * gy + .011f, z - .142f, z - .118f, 255, 255, false); for (int i = 0; i < n; i++) { float gx = Mathf.Lerp(l + .02f, r - .02f, (i + .5f) / n), gy = y + h * .71f, q = .045f; b.Quad(new Vector3(gx - q, gy, z - .128f), new Vector3(gx, gy - q, z - .128f), new Vector3(gx + q, gy, z - .128f), new Vector3(gx, gy + q, z - .128f), Vector3.back); for (int k = 0; k < 4; k++) b.c.Add(new Color32(255, 0, 0, 255)); } Put(p, b, M("e9e6dc", .4f), "detail"); }
        if (box) { var b = new MB(); Bar(b, l, r, y - .34f, y - .13f, z - .30f, z, 200, 255); Bar(b, l - .02f, r + .02f, y - .16f, y - .12f, z - .32f, z, 255, 255); Put(p, b, M("9c4f2c")); int n = Mathf.Max(2, Mathf.RoundToInt(w / .42f)); for (int i = 0; i < n; i++) Deco.Put((id + i) % 2 == 0 ? "bush_flor" : "bougain", p, new Vector3(Mathf.Lerp(l, r, (i + .5f) / n), y - .17f, z - .17f), i * 77, .34f); }
    }

    /// Panelled door set back in its surround, letter slot, handle, glass above, mat.
    public static void Door(Transform p, float x, float y, float z, float w, float h, Material m, Material frame)
    {
        var f = new MB(); var d = new MB(); float l = x - w / 2, r = x + w / 2, t = y + h; const float A = .10f; bool glazed = m.name != null && m.color.maxColorComponent < .26f; // balcony doors are glass
        Bar(f, l - A, l, y, t + A, z - .10f, z, 200, 255); Bar(f, r, r + A, y, t + A, z - .10f, z, 200, 255); Bar(f, l, r, t, t + A, z - .10f, z, 205, 255); Plate(d, l, r, y, t, z - .018f, 215, 150);
        if (glazed) { Bar(f, x - .04f, x + .04f, y, t, z - .055f, z - .018f, 230, 190, false); foreach (float q in new[] { .02f, .36f, .68f }) Bar(f, l, r, y + h * q, y + h * q + .05f, z - .05f, z - .018f, 230, 230); Put(p, f, frame); Put(p, d, m); return; }
        foreach (float k in new[] { .07f, .40f }) foreach (int s in new[] { -1, 1 }) { float a = x + s * w * .235f - w * .165f, b = a + w * .33f, y0 = y + h * k, y1 = y + h * (k + .28f); Bar(d, a, b, y0, y1, z - .036f, z - .018f, 255, 235); Plate(d, a + .035f, b - .035f, y0 + .035f, y1 - .035f, z - .042f, 235, 200); }
        Put(p, f, frame); Put(p, d, m); var g = new MB(); foreach (int s in new[] { -1, 1 }) Plate(g, x + s * w * .235f - w * .165f, x + s * w * .235f + w * .165f, y + h * .74f, y + h * .94f, z - .030f, 255, 150); Put(p, g, M("8fb0b8", .85f, .1f), "detail"); var br = new MB(); Bar(br, x + w * .38f, x + w * .42f, y + h * .42f, y + h * .52f, z - .032f, z - .018f); Bar(br, x + w * .30f, x + w * .415f, y + h * .475f, y + h * .49f, z - .075f, z - .055f); Bar(br, x - .12f, x + .12f, y + h * .355f, y + h * .385f, z - .030f, z - .018f); Put(p, br, M("d6b45a", .7f, .8f), "detail");
    }
    /// Straw mat in front of a door, and a small tiled roof above it.
    public static void Porch(Transform n, float x, float y, float f, Material frame)
    {
        var k = new MB(); k.Quad(new Vector3(x - .38f, .126f, f - .50f), new Vector3(x + .38f, .126f, f - .50f), new Vector3(x + .38f, .126f, f - .14f), new Vector3(x - .38f, .126f, f - .14f), Vector3.up); Put(n, k, M("a5773f", .05f), "detail");
        var b = new MB(); float w = .98f, y0 = y + 2.42f, y1 = y + 2.78f, d = .82f; var up = Vector3.up * .07f; Vector3 a = new Vector3(x - w, y0, f - d), c = new Vector3(x + w, y0, f - d), e = new Vector3(x + w, y1, f), g = new Vector3(x - w, y1, f); var nn = Vector3.Cross(g - a, c - a).normalized; if (nn.y < 0) nn = -nn; const int N = 8;
        for (int i = 0; i < N * 2; i++) { float u0 = i / (N * 2f), u1 = (i + 1) / (N * 2f), h0 = i % 2 == 0 ? 0 : .045f, h1 = i % 2 == 0 ? .045f : 0; b.Quad(Vector3.Lerp(a, c, u0) + up + nn * h0, Vector3.Lerp(a, c, u1) + up + nn * h1, Vector3.Lerp(g, e, u1) + up + nn * h1, Vector3.Lerp(g, e, u0) + up + nn * h0, nn); b.c.Add(new Color32((byte)(h0 > 0 ? 255 : 150), 255, 255, 255)); b.c.Add(new Color32((byte)(h1 > 0 ? 255 : 150), 255, 255, 255)); b.c.Add(new Color32((byte)(h1 > 0 ? 235 : 130), 255, 255, 255)); b.c.Add(new Color32((byte)(h0 > 0 ? 235 : 130), 255, 255, 255)); } Put(n, b, Buildings.RoofTile, "telhadinho");
        var q = new MB(); q.Quad(a, c, e, g, -nn); q.Quad(a, c, c + up, a + up, Vector3.back); q.Tri(a, g, new Vector3(x - w, y0, f), Vector3.left); q.Tri(c, e, new Vector3(x + w, y0, f), Vector3.right); q.Quad(a, g, g + up, a + up, Vector3.left); q.Quad(c, e, e + up, c + up, Vector3.right); while (q.c.Count < q.v.Count) q.c.Add(new Color32(170, 0, 0, 255)); Put(n, q, frame);
    }
    /// The shaped front wall that hides a flat roof (platibanda): stepped or curved pediment, trims and a year in relief.
    public static void Parapet(Transform n, float hw, float f, float y, Material wall, Material trim, int style, string year)
    {
        float W = hw * .52f; Vector2[] o = style % 3 == 0 ? new[] { new Vector2(W, 0), new Vector2(W, .22f), new Vector2(W * .62f, .22f), new Vector2(W * .62f, .50f), new Vector2(0, .50f) } : style % 3 == 1 ? new[] { new Vector2(W, 0), new Vector2(W * .97f, .16f), new Vector2(W * .86f, .33f), new Vector2(W * .66f, .47f), new Vector2(W * .36f, .56f), new Vector2(0, .60f) } : new[] { new Vector2(W * .9f, 0), new Vector2(W * .9f, .18f), new Vector2(W * .55f, .18f), new Vector2(0, .64f) };
        var b = new MB(); var t = new MB(); foreach (int s in new[] { -1, 1 }) for (int i = 0; i + 1 < o.Length; i++)
            {
                Vector3 a = new Vector3(s * o[i].x, y + o[i].y, f), c = new Vector3(s * o[i + 1].x, y + o[i + 1].y, f), k = Vector3.forward * .15f; if (Mathf.Abs(o[i].x - o[i + 1].x) > .001f) { b.Quad(new Vector3(a.x, y, f), new Vector3(c.x, y, f), c, a, Vector3.back); b.Quad(new Vector3(a.x, y, f + .15f), new Vector3(c.x, y, f + .15f), c + k, a + k, Vector3.forward); }
                Vector3 dir = (c - a).normalized, nn = new Vector3(-dir.y, dir.x, 0) * (s < 0 ? 1 : -1); if (Vector3.Dot(nn, new Vector3(s * .3f, 1, 0)) < 0) nn = -nn; Vector3 z0 = Vector3.back * .05f, z1 = Vector3.forward * .20f, h = nn * .065f; t.Quad(a + z0, c + z0, c + z0 + h, a + z0 + h, Vector3.back); t.Quad(a + z0 + h, c + z0 + h, c + z1 + h, a + z1 + h, nn); t.Quad(a + z0, c + z0, c, a, -nn); t.Quad(a + z1, c + z1, c + z1 + h, a + z1 + h, Vector3.forward);
            }
        while (b.c.Count < b.v.Count) b.c.Add(new Color32(255, 255, 255, 255)); while (t.c.Count < t.v.Count) t.c.Add(new Color32(255, 0, 0, 255)); Put(n, b, wall, "platibanda");
        for (int i = 0; i < 2; i++) foreach (int s in new[] { -1, 1 }) Bar(t, s < 0 ? -hw + .3f : W + .15f, s < 0 ? -W - .15f : hw - .3f, y - .46f + i * .17f, y - .42f + i * .17f, f - .025f, f, 230, 255); // relief lines on the straight part
        float cy = y + .10f; for (int i = 0; i < 12; i++) { float a0 = i * Mathf.PI / 6, a1 = (i + 1) * Mathf.PI / 6; Vector3 q0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0), q1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0), c = new Vector3(0, cy, f - .03f); t.Quad(c + q0 * .21f, c + q1 * .21f, c + q1 * .165f, c + q0 * .165f, Vector3.back); t.Quad(c + q0 * .21f, c + q1 * .21f, c + q1 * .21f + Vector3.forward * .03f, c + q0 * .21f + Vector3.forward * .03f, q0 + q1); for (int k = 0; k < 8; k++) t.c.Add(new Color32(255, 0, 0, 255)); }
        Put(n, t, trim); Kit.Text(n, new Vector3(0, cy, f - .012f), year, .13f, Kit.Hex("6b4a34"));
    }
    /// Garden wall between a and b: base band, pillars with caps, and a breeze-block panel (cobogó).
    public static void GardenWall(Transform n, float a, float b, Material W, Material B, Material F, bool cobogo)
    {
        Buildings.Bx(n, a, b, -.1f, 1.62f, .03f, .17f, W, true); Buildings.Bx(n, a - .01f, b + .01f, -.1f, .5f, .005f, .195f, B); Buildings.Bx(n, a - .03f, b + .03f, 1.62f, 1.69f, -.02f, .22f, F); float len = b - a; int k = Mathf.Max(1, Mathf.RoundToInt(len / 2.4f)); var cap = new MB();
        for (int i = 0; i <= k; i++) { float x = Mathf.Lerp(a + .13f, b - .13f, i / (float)k); Buildings.Bx(n, x - .14f, x + .14f, -.1f, 1.80f, -.035f, .235f, W); Bar(cap, x - .19f, x + .19f, 1.80f, 1.86f, -.085f, .285f); Vector3 top = new Vector3(x, 1.96f, .1f), p0 = new Vector3(x - .15f, 1.86f, -.045f), p1 = new Vector3(x + .15f, 1.86f, -.045f), p2 = new Vector3(x + .15f, 1.86f, .245f), p3 = new Vector3(x - .15f, 1.86f, .245f); cap.Tri(p0, p1, top, Vector3.back + Vector3.up); cap.Tri(p1, p2, top, Vector3.right + Vector3.up); cap.Tri(p2, p3, top, Vector3.forward + Vector3.up); cap.Tri(p3, p0, top, Vector3.left + Vector3.up); }
        while (cap.c.Count < cap.v.Count) cap.c.Add(new Color32(255, 0, 0, 255)); Put(n, cap, F); if (!cobogo) return;
        var hole = new MB(); var grid = new MB(); for (int i = 0; i < k; i++) { float x0 = Mathf.Lerp(a + .13f, b - .13f, i / (float)k) + .34f, x1 = Mathf.Lerp(a + .13f, b - .13f, (i + 1) / (float)k) - .34f; int c = Mathf.RoundToInt((x1 - x0) / .235f); if (c < 2) continue; Plate(hole, x0, x1, .80f, 1.42f, .024f, 90, 60); float d = (x1 - x0) / c; for (int j = 0; j <= c; j++) Bar(grid, x0 + j * d - .018f, x0 + j * d + .018f, .80f, 1.42f, -.004f, .024f, 235, 255, false); for (int j = 0; j < 4; j++) Bar(grid, x0 - .018f, x1 + .018f, .782f + j * .2067f, .818f + j * .2067f, -.006f, .024f, 235, 255); }
        Put(n, hole, M("6b5a4c", .05f)); Put(n, grid, F, "detail");
    }
    /// Iron gate: bars with spear heads, seen from both sides; every bar is a four-sided stick.
    public static void Gate(Transform p, float x0, float x1, float h, float z)
    {
        var b = new MB(); Action<float, float, float, float, float> S = (a, c, y0, y1, q) => { b.Quad(new Vector3(a, y0, z - q), new Vector3(c, y0, z - q), new Vector3(c, y1, z - q), new Vector3(a, y1, z - q), Vector3.back); b.Quad(new Vector3(a, y0, z + q), new Vector3(c, y0, z + q), new Vector3(c, y1, z + q), new Vector3(a, y1, z + q), Vector3.forward); if (c - a < y1 - y0) { b.Quad(new Vector3(a, y0, z - q), new Vector3(a, y0, z + q), new Vector3(a, y1, z + q), new Vector3(a, y1, z - q), Vector3.left); b.Quad(new Vector3(c, y0, z - q), new Vector3(c, y0, z + q), new Vector3(c, y1, z + q), new Vector3(c, y1, z - q), Vector3.right); } else b.Quad(new Vector3(a, y1, z - q), new Vector3(c, y1, z - q), new Vector3(c, y1, z + q), new Vector3(a, y1, z + q), Vector3.up); };
        foreach (float y in new[] { .12f, h * .55f, h - .1f }) S(x0, x1, y, y + .045f, .022f); int n = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) / .135f)); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0 + .03f, x1 - .03f, i / (float)n), up = h + .10f * Mathf.Sin(i * Mathf.PI / n); S(x - .010f, x + .010f, .08f, up, .010f); Vector3 t = new Vector3(x, up + .11f, z), l = new Vector3(x - .026f, up, z), r = new Vector3(x + .026f, up, z), f = new Vector3(x, up, z - .02f), k = new Vector3(x, up, z + .02f); b.Tri(l, f, t, new Vector3(-1, 0, -1)); b.Tri(f, r, t, new Vector3(1, 0, -1)); b.Tri(r, k, t, new Vector3(1, 0, 1)); b.Tri(k, l, t, new Vector3(-1, 0, 1)); }
        float cx = (x0 + x1) / 2; foreach (float s in new[] { -1f, 1f }) S(cx - .5f * s * .04f - .012f, cx - .5f * s * .04f + .012f, .08f, h, .014f); S(cx + .03f, cx + .15f, h * .55f - .11f, h * .55f, .03f); Kit.MeshObj(p, b.Mesh(), M("23282b", .45f, .6f), Vector3.zero, null, null, "portao");
    }
    /// Lamps on the gate pillars and a letter box: the friendly end of a garden wall.
    public static void GatePosts(Transform n, float g0, float g1, Material W)
    {
        foreach (float x in new[] { g0 - .13f, g1 + .13f }) { Kit.Cyl(n, new Vector3(x, 1.99f, .1f), .035f, .08f, M("23282b", .45f, .6f), null, false, 8); Kit.Ball(n, new Vector3(x, 2.11f, .1f), Vector3.one * .19f, Town.LampMat); } var b = new MB(); float l = g0 - .62f; Bar(b, l, l + .30f, 1.05f, 1.27f, -.12f, .03f); Bar(b, l - .015f, l + .315f, 1.27f, 1.30f, -.14f, .03f); Put(n, b, M("e8b52c", .4f), "detail"); var s = new MB(); Plate(s, l + .04f, l + .26f, 1.19f, 1.215f, -.126f, 255, 255); Put(n, s, M("17171a"), "detail");
    }
    /// Small windows and a vent on the sides of a house, which used to be blank.
    public static void Sides(Transform n, float hw, float f, float b, int floors, Material F, int id)
    {
        foreach (int s in new[] { -1, 1 }) Turn(n, s * hw, 0, s < 0 ? 90 : -90, q => { for (int k = 0; k < floors; k++) { float y = .18f + k * 2.95f, d = b - f; foreach (float u in d > 9 ? new[] { .27f, .70f } : new[] { .36f }) { float zc = f + d * u; Window(q, s < 0 ? -zc : zc, y + ((id + k) % 2 == 0 ? 1.05f : 1.45f), 0, 1.0f, (id + k) % 2 == 0 ? 1.05f : .62f, F, false, false, false, 0); } } });
    }
    static readonly string[,] Ads = { { "GUARANÁ CAPIVARA", "geladinho até em agosto", "1f8f4d", "fff2a8" }, { "SABÃO TUBARÃO", "lava até mágoa", "2f7fa8", "fff6f0" }, { "CAFÉ DA VILA", "acorda até motor afogado", "6b3a22", "ffe6b0" }, { "RÁDIO DA SERRA", "157 FM   só modão e chiado", "315f9c", "ffe9c0" } };
    /// The long blank flanks of the shops: base band, ledge, high windows, a rain pipe and here and there an old painted advertisement.
    public static void ShopSides(Transform n, float hw, float d, Material B, Material F, int id)
    {
        foreach (int s in new[] { -1, 1 }) Turn(n, s * hw, 0, s < 0 ? 90 : -90, q =>
        {
            float a = s < 0 ? -d : .32f, b = s < 0 ? -.32f : d; var k = new MB(); Bar(k, a, b, 0, 1.0f, -.025f, 0, 190, 255); Put(q, k, B); var t = new MB(); Bar(t, a, b, 1.0f, 1.06f, -.045f, 0); Bar(t, a, b, 3.40f, 3.50f, -.06f, 0); Put(q, t, F); float at = (a + b) / 2; bool ad = (id + (s > 0 ? 1 : 0)) % 3 == 0 && d > 7;
            foreach (float u in ad ? new[] { .10f, .90f } : new[] { .22f, .52f, .82f }) Window(q, Mathf.Lerp(a, b, u), 2.25f, 0, .95f, .55f, F, false, false, false); var p = new MB(); float px = s < 0 ? a + .25f : b - .25f; Bar(p, px - .04f, px + .04f, 0, 3.4f, -.10f, 0, 235, 255, false); Put(q, p, M("c9c4b6", .3f)); if (!ad) return;
            int c = id / 3 % 4; var bg = new MB(); Plate(bg, at - 1.75f, at + 1.75f, 1.35f, 3.05f, -.008f, 225, 255); Put(q, bg, M(Ads[c, 3], .05f)); var fg = new MB(); Plate(fg, at - 1.66f, at + 1.66f, 1.44f, 2.96f, -.014f, 225, 255); Put(q, fg, M(Ads[c, 2], .05f)); Kit.Text(q, new Vector3(at, 2.36f, -.022f), Ads[c, 0], Mathf.Min(.42f, 3.0f / (Ads[c, 0].Length * .58f)), Kit.Hex(Ads[c, 3])); Kit.Text(q, new Vector3(at, 1.80f, -.022f), Ads[c, 1], .20f, Kit.Hex(Ads[c, 3]), null, TextAnchor.MiddleCenter, FontStyle.Normal);
        });
    }
    /// The same for the floors above a shop.
    public static void UpperSides(Transform n, float hw, float b, float y, int floors, Material T, int id) { foreach (int s in new[] { -1, 1 }) Turn(n, s * hw, 0, s < 0 ? 90 : -90, q => { for (int k = 0; k < floors; k++) foreach (float u in b > 7 ? new[] { .28f, .72f } : new[] { .5f }) Window(q, (s < 0 ? -1 : 1) * b * u, y + k * 2.9f + .95f, 0, .95f, 1.2f, T, false, (id + k) % 4 == 0, false, 2); }); }
}
