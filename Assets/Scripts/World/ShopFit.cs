using System;
using UnityEngine;

/// Fittings for shops: other building shapes above the ground floor, mouldings, show windows, hanging signs, floors, lamps. Shop frame as in Buildings.Shop: front at z = 0 facing -Z, floor at y .14, front wall ends at y 4.35.
public static class Fit
{
    const float g = .14f; static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); } static void Bx(Transform p, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool c = false) { Buildings.Bx(p, x0, x1, y0, y1, z0, z1, m, c); }
    /// Node for loose furniture of a shop: merged on its own and only drawn when the player is near.
    public static Transform Room(Region.Area a, Transform n, float near = 40) { var t = Kit.Node(a.dyn, n.position, "dentro", n.eulerAngles).transform; a.rooms.Add(t); NearRoom.On(a.dyn.gameObject, n.TransformPoint(new Vector3(0, 1, 3)), near, t.gameObject, null); return t; }
    public static void Floor(Transform n, float w, float od, Material m, float z0 = .02f) { Bx(n, -w / 2 + .2f, w / 2 - .2f, g, g + .012f, z0, od - .055f, m); }
    /// Panelling on the three inner walls up to height h.
    public static void Panel(Transform n, float w, float od, float h, Material m, float y0 = g, float t = .07f) { float i = w / 2 - .2f; Bx(n, -i, -i + t, y0, y0 + h, .32f, od, m); Bx(n, i - t, i, y0, y0 + h, .32f, od, m); Bx(n, -i, i, y0, y0 + h, od - t, od, m); }
    public static void Rail(Transform n, float w, float od, float y, Material m, float t = .09f, float hh = .05f) { float i = w / 2 - .2f; Bx(n, -i, -i + t, y, y + hh, .32f, od, m); Bx(n, i - t, i, y, y + hh, .32f, od, m); Bx(n, -i, i, y, y + hh, od - t, od, m); }

    // ---------- outside ----------
    static void Win(Transform n, float x, float y, float z, float w, float h, Material fr, string shut, bool box, bool arch)
    {
        Buildings.Window(n, x, y, z, w, h, fr, false, Town.R(0, 1) < .3f, box); if (arch) { Kit.MeshObj(n, Arch(), fr, new Vector3(x, y + h + .08f, z - .02f), null, new Vector3(w + .3f, w * .55f, .1f)); Kit.Ball(n, new Vector3(x, y + h + .1f + w * .2f, z - .07f), Vector3.one * .09f, fr); } else Bx(n, x - w / 2 - .16f, x + w / 2 + .16f, y + h + .1f, y + h + .19f, z - .13f, z, fr);
        if (shut != null) foreach (int s in new[] { -1, 1 }) { float c = x + s * (w / 2 + .1f + w * .24f); Bx(n, c - w * .23f, c + w * .23f, y - .06f, y + h + .06f, z - .06f, z - .02f, M(shut, .3f)); for (int i = 0; i < 7; i++) Kit.Box(n, new Vector3(c, y + h * (i + .5f) / 7, z - .07f), new Vector3(w * .36f, .03f, .035f), M(shut, .3f), false, new Vector3(35, 0, 0)); }
    }
    public static Mesh Arch() { var q = new Vector2[13]; q[12] = new Vector2(.5f, 0); for (int i = 0; i < 12; i++) q[i] = new Vector2(Mathf.Cos(Mathf.PI * (i + 1) / 12.5f + .0f) * .5f, Mathf.Sin(Mathf.PI * (i + 1) / 12.5f) * .5f); q[11] = new Vector2(-.5f, 0); return Kit.Extrude("fitarch", q, 1); }
    /// Extra floors on top of the front part of a shop. top: "platibanda", "telhado", "voluta", "deco". Returns the height of the wall top.
    public static float Upper(Transform n, float w, float d, int floors, string wall, string trim, string shut, string top, bool arch = false, bool boxes = false, string band = null, bool balcony = false)
    {
        float hw = w / 2, y = 4.35f, b = d - 2.7f, h = y + floors * 2.9f; var W = Buildings.Paint(wall); var T = M(trim, .3f); if (floors > 0) { Bx(n, -hw, hw, y, h, .02f, b, W, true); if (band != null) Bx(n, -hw - .02f, hw + .02f, y + .02f, y + .5f, 0, b + .02f, Buildings.Paint(band, 1.7f)); int bays = Mathf.Max(2, Mathf.RoundToInt(w / 3.1f)); float bw = (w - .9f) / bays;
        for (int k = 0; k < floors; k++) { float fy = y + k * 2.9f; if (k > 0) Bx(n, -hw - .07f, hw + .07f, fy - .07f, fy + .07f, -.07f, b, T); for (int i = 0; i < bays; i++) { float x = -hw + .45f + bw * (i + .5f); bool door = balcony && k == 0 && (bays % 2 == 1 ? i == bays / 2 : i == bays / 2 || i == bays / 2 - 1); Win(n, x, fy + (door ? .25f : .95f), .02f, Mathf.Min(1.15f, bw * .5f), door ? 2 : 1.35f, T, shut, boxes && !door, arch); if (door) Balcony(n, x, fy + .1f, Mathf.Min(2, bw - .1f)); } }
        foreach (int s in new[] { -1, 1 }) { Bx(n, s * hw - (s > 0 ? .3f : -.0f) - (s < 0 ? .04f : 0), s * hw + (s < 0 ? .3f : 0) + (s > 0 ? .04f : 0), y, h, -.04f, .1f, T); } Facade.UpperSides(n, hw, b, y, floors, T, Mathf.Abs(Mathf.RoundToInt(n.position.x * .7f))); } else h = y; 
        if (top == "platibanda") { Bx(n, -hw - .16f, hw + .16f, h, h + .13f, -.16f, b + .05f, T); Bx(n, -hw - .08f, hw + .08f, h - .12f, h, -.09f, .2f, T); for (float x = -hw + .3f; x < hw - .2f; x += .34f) Kit.MeshObj(n, Kit.Lathe("balaustre", new[] { new Vector2(.05f, 0), new Vector2(.05f, .05f), new Vector2(.03f, .1f), new Vector2(.07f, .22f), new Vector2(.03f, .42f), new Vector2(.05f, .48f), new Vector2(.05f, .55f) }, 8, true), T, new Vector3(x, h + .13f, .06f)); Bx(n, -hw - .05f, hw + .05f, h + .68f, h + .8f, -.04f, .16f, T); foreach (int s in new[] { -1, 1 }) { Bx(n, s * (hw - .12f) - .17f, s * (hw - .12f) + .17f, h + .13f, h + .9f, -.08f, .24f, W); Kit.Ball(n, new Vector3(s * (hw - .12f), h + 1.05f, .08f), Vector3.one * .3f, T); } }
        else if (top == "telhado") { Buildings.Gable(n, -hw, hw, .02f, b, h, 1.5f, .6f, Buildings.RoofTile, W); }
        else if (top == "voluta")
        {
            Vector2[] q = { new Vector2(-hw, 0), new Vector2(hw, 0), new Vector2(hw, .55f), new Vector2(hw * .72f, .6f), new Vector2(hw * .55f, 1.0f), new Vector2(hw * .42f, 1.45f), new Vector2(hw * .22f, 1.75f), new Vector2(0, 1.95f), new Vector2(-hw * .22f, 1.75f), new Vector2(-hw * .42f, 1.45f), new Vector2(-hw * .55f, 1.0f), new Vector2(-hw * .72f, .6f), new Vector2(-hw, .55f) };
            Kit.MeshObj(n, Kit.Extrude("voluta" + w.ToString("F1"), q, .3f), W, new Vector3(0, h, .17f)); Bx(n, -hw - .1f, hw + .1f, h - .06f, h + .1f, -.12f, .34f, T); for (int i = 2; i < 12; i++) { Vector2 a = q[i], c = q[i + 1]; var m = (a + c) / 2; Kit.Box(n, new Vector3(m.x, h + m.y + .03f, .17f), new Vector3((c - a).magnitude + .06f, .1f, .44f), T, false, new Vector3(0, 0, Mathf.Atan2(c.y - a.y, c.x - a.x) * 57.3f)); }
            foreach (int s in new[] { -1, 1 }) { Kit.Cone(n, new Vector3(s * (hw - .2f), h + .75f, .17f), .13f, .05f, .3f, T, null, 10); Kit.Ball(n, new Vector3(s * (hw - .2f), h + .98f, .17f), Vector3.one * .24f, T); } Kit.Cyl(n, new Vector3(0, h + 1.05f, -.0f), .42f, .08f, T, new Vector3(90, 0, 0), false, 24); Kit.Cyl(n, new Vector3(0, h + 1.05f, -.05f), .32f, .04f, M("27343c", .8f), new Vector3(90, 0, 0), false, 24);
        }
        else if (top == "deco") { Bx(n, -hw - .1f, hw + .1f, h, h + .14f, -.1f, b, T); float[] sx = { .82f, .55f, .3f }; for (int i = 0; i < 3; i++) { Bx(n, -hw * sx[i], hw * sx[i], h + .14f + i * .5f, h + .64f + i * .5f, -.0f, .5f, W); Bx(n, -hw * sx[i] - .05f, hw * sx[i] + .05f, h + .6f + i * .5f, h + .68f + i * .5f, -.05f, .55f, T); } for (int i = -2; i <= 2; i++) Bx(n, i * .34f - .06f, i * .34f + .06f, y + .1f, h + 1.55f, -.12f, .05f, T); }
        return h;
    }
    public static void Balcony(Transform n, float x, float y, float w, float dp = .75f, string col = "23282b")
    {
        var m = M(col, .45f, .5f); Bx(n, x - w / 2, x + w / 2, y - .1f, y + .04f, -dp, 0, M("e6e0d2", .2f)); foreach (int s in new[] { -1, 1 }) Bx(n, x + s * w * .36f - .06f, x + s * w * .36f + .06f, y - .4f, y - .1f, -.4f, 0, M("e6e0d2", .2f)); for (float q = -w / 2 + .04f; q < w / 2; q += .13f) { Bx(n, x + q - .01f, x + q + .01f, y + .04f, y + .95f, -dp + .03f, -dp + .05f, m); if ((int)((q + 9) / .13f) % 3 == 0) Kit.Torus(n, new Vector3(x + q + .065f, y + .5f, -dp + .04f), .055f, .008f, m, new Vector3(90, 0, 0)); }
        Bx(n, x - w / 2, x + w / 2, y + .95f, y + 1, -dp + .015f, -dp + .065f, m); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Bx(n, x + s * (w / 2 - .02f) - .012f, x + s * (w / 2 - .02f) + .012f, y + .5f * i + .45f, y + .5f * i + .49f, -dp + .04f, 0, m); Deco.Put("pot_flor", n, new Vector3(x - w * .32f, y + .04f, -.4f), 30, .8f);
    }
    /// Show window between x0 and x1 with a lit deck behind the glass. Returns the height of the deck; put goods at z .3 .. .75.
    public static float Vitrine(Transform n, float x0, float x1, Material skirt, string frame, float deck = .62f)
    {
        var f = M(frame, .4f, .1f); Bx(n, x0, x1, g, deck - .06f, .06f, .92f, skirt); Bx(n, x0, x1, deck - .06f, deck, .02f, .96f, M("f1ead9", .4f)); Bx(n, x0 + .05f, x1 - .05f, deck, 2.6f, .085f, .1f, Kit.Glass(new Color(.55f, .66f, .72f, .14f))); foreach (float x in new[] { x0, x1 - .06f }) Bx(n, x, x + .06f, deck, 2.6f, .05f, .14f, f); if (x1 - x0 > 2) Bx(n, (x0 + x1) / 2 - .025f, (x0 + x1) / 2 + .025f, deck, 2.6f, .055f, .135f, f); Bx(n, x0, x1, 2.1f, 2.15f, .05f, .14f, f); Bx(n, x0, x1, 2.56f, 2.62f, .05f, .14f, f);
        Deco.Col(n, new Vector3((x0 + x1) / 2, 1.35f, .5f), new Vector3(x1 - x0, 2.5f, .92f)); return deck;
    }
    /// Sign that sticks out over the pavement; readable from both sides.
    public static void Flag(Transform n, float x, float y, string text, string bg, string fg, float h = .8f, float w = .8f)
    {
        var m = M("2a2c30", .4f, .5f); Bx(n, x - .015f, x + .015f, y + h / 2 - .01f, y + h / 2 + .02f, -w - .25f, 0, m); Kit.Torus(n, new Vector3(x, y + h / 2 + .12f, -.16f), .1f, .01f, m, new Vector3(0, 0, 90)); Bx(n, x - .05f, x + .05f, y - h / 2, y + h / 2, -w - .15f, -.15f, M(fg, .3f)); Bx(n, x - .06f, x + .06f, y - h / 2 + .05f, y + h / 2 - .05f, -w - .1f, -.2f, M(bg, .35f)); float sz = Mathf.Min(h * .5f, w / Mathf.Max(1, LongLine(text)) * 1.35f); foreach (int s in new[] { -1, 1 }) Kit.Text(n, new Vector3(x - s * .068f, y, -.15f - w / 2), text, sz, Kit.Hex(fg), new Vector3(0, s * 90, 0));
    }
    static int LongLine(string t) { int m = 0; foreach (var l in t.Split('\n')) m = Mathf.Max(m, l.Length); return m; }
    /// Flat pilasters left and right of the shop front with base and capital.
    public static void Pilasters(Transform n, float w, string col, float top = 4.25f) { var T = M(col, .3f); foreach (int s in new[] { -1, 1 }) { float x = s * (w / 2 - .23f); Bx(n, x - .19f, x + .19f, 1.1f, top - .2f, -.07f, .02f, T); Bx(n, x - .25f, x + .25f, g, 1.1f, -.1f, .0f, T); Bx(n, x - .24f, x + .24f, top - .2f, top - .06f, -.12f, .02f, T); Bx(n, x - .11f, x + .11f, 1.3f, top - .4f, -.09f, -.07f, T); } }
    public static void Lantern(Transform n, float x, float y, float z = 0) { var m = M("23282b", .4f, .5f); Kit.Pipe(n, new[] { new Vector3(x, y, z), new Vector3(x, y + .12f, z - .15f), new Vector3(x, y + .02f, z - .28f) }, .012f, m, 5); Kit.Cone(n, new Vector3(x, y - .02f, z - .28f), .1f, .02f, .08f, m, null, 6); Kit.Cone(n, new Vector3(x, y - .16f, z - .28f), .05f, .085f, .2f, Town.LampMat, null, 6); Kit.Cyl(n, new Vector3(x, y - .27f, z - .28f), .05f, .02f, m, null, false, 6); }
    /// Wooden flower trough.
    public static void Planter(Transform n, float x, float z, float w, string plant = "bush_flor", string col = "8a5a34") { var m = M(col, .2f); Bx(n, x - w / 2, x + w / 2, .1f, .5f, z - .2f, z + .2f, m, true); Bx(n, x - w / 2 - .03f, x + w / 2 + .03f, .47f, .52f, z - .23f, z + .23f, m); int k = Mathf.Max(1, Mathf.RoundToInt(w / .5f)); for (int i = 0; i < k; i++) Deco.Put(plant, n, new Vector3(x - w / 2 + (i + .5f) * w / k, .44f, z), i * 77, .5f); }
    public static void Aircon(Transform n, float x, float y, float z = 0) { Deco.Prop("exterior_aircon_unit", n, x, y, z - .24f, 0, .55f); foreach (float s in new[] { -.3f, .3f }) Bx(n, x + s - .02f, x + s + .02f, y - .05f, y, z - .45f, z, M("8b8f92", .4f, .5f)); }

    static readonly System.Collections.Generic.Dictionary<string, Material> pics = new System.Collections.Generic.Dictionary<string, Material>();
    /// Poster from a finished picture (Resources/Pic). Deco.Poster takes a photograph of a girl instead, which costs 90 ms: not for places that are built while you play.
    public static void Poster(Transform p, string pic, Vector3 pos, float h, float yaw = 0, string frame = "f7f2ea") { Material m; if (!pics.TryGetValue(pic, out m) || !m) { var t = Resources.Load<Texture2D>("Pic/" + pic); if (!t) { Debug.LogError("no picture " + pic); return; } pics[pic] = m = Kit.TexMat(t, .4f); } float w = h * m.mainTexture.width / m.mainTexture.height; var n = Kit.Node(p, pos, "poster", new Vector3(0, yaw, 0)).transform; Kit.Box(n, new Vector3(0, 0, .012f), new Vector3(w + .08f, h + .08f, .024f), M(frame, .35f), false); Kit.Card(n, new Vector3(0, 0, -.006f), new Vector2(w, h), m); }

    // ---------- inside ----------
    public static void Counter(Transform n, float x, float z, float w, Material front, Material top, float h = 1.02f, float yaw = 0) { var c = Kit.Node(n, new Vector3(x, g, z), "balcao", new Vector3(0, yaw, 0)).transform; Bx(c, -w / 2, w / 2, .1f, h - .05f, -.27f, .27f, front, true); Bx(c, -w / 2 + .05f, w / 2 - .05f, 0, .1f, -.22f, .24f, M("26221f")); Bx(c, -w / 2 - .06f, w / 2 + .06f, h - .05f, h, -.34f, .32f, top); Bx(c, -w / 2, w / 2, h - .13f, h - .09f, -.29f, -.27f, top); for (int i = 0; i <= Mathf.RoundToInt(w / .8f); i++) { float q = -w / 2 + i * w / Mathf.RoundToInt(w / .8f); Bx(c, Mathf.Max(-w / 2, q - .03f), Mathf.Min(w / 2, q + .03f), .1f, h - .13f, -.29f, -.27f, top); } }
    public static void Pendant(Transform n, float x, float z, string shade, float y = 2.25f, float r = .2f) { Bx(n, x - .006f, x + .006f, y + .14f, 3.34f, z - .006f, z + .006f, M("1c1c20")); Kit.Cone(n, new Vector3(x, y + .08f, z), r, r * .25f, .16f, M(shade, .4f), null, 18); Kit.Ball(n, new Vector3(x, y + .02f, z), Vector3.one * .1f, Town.LampMat); }
    public static void Rug(Transform n, float x, float z, float w, float d, string col, string edge, float y = g + .012f) { Bx(n, x - w / 2, x + w / 2, y, y + .012f, z - d / 2, z + d / 2, Kit.Pbr("curly_teddy_natural", .8f, Kit.Hex(edge), .2f, 1.2f, 0)); Bx(n, x - w / 2 + .12f, x + w / 2 - .12f, y, y + .018f, z - d / 2 + .12f, z + d / 2 - .12f, Kit.Pbr("curly_teddy_natural", .8f, Kit.Hex(col), .2f, 1.2f, 0)); }
    /// Chair turned so that whoever sits looks along yaw (0 = away from the street). Registers <id>.mesaK on it.
    public static void Seat(Transform room, Transform n, string id, int k, float x, float z, float yaw, string model = "cadeira", float scale = 1) { if (model != null) Goods.Put(model, room, x, g, z, yaw, scale); if (k > 0) Spots.Set(id + ".mesa" + k, n, new Vector3(x, g, z), yaw + 180); }
}
