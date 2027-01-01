using System;
using System.Collections.Generic;
using UnityEngine;

/// Houses of the Vila, blocks of flats of the Centro, huts on the hill, farm houses on the horizon: put together from the kit with a seed made of the place, so that no two neighbours are alike.
public static partial class Casario
{
    static System.Random Rng(float x, float z, int k = 0) { return new System.Random(Mathf.RoundToInt(x * 13.7f) * 7919 + Mathf.RoundToInt(z * 11.3f) * 104729 + k * 31); }
    static readonly string[] Trim = { "e6dfcc", "ddd6c4", "5b3a26", "3f5f56", "d8d2c2", "6a4a32" }, DoorCol = { "6a4026", "3f5f74", "7a3a2c", "4c5f3a", "54443a" }, Iron = { "3f5a52", "7a7f80", "6b3328", "3a4a5c", "8a8470" };
    static GameObject Kitted(string name, Transform n, Vector3 at, float yaw = 0, float scale = 1) { return Deco.Put("casa_" + name, n, at, yaw, scale); }

    // ---------- houses ----------
    /// Same frame and size as before: street at z = 0, walls from z = f to f + d. Shapes: flat front with a parapet, porch under the main roof, wing with a gable towards the street, hipped roof, two floors with a veranda and a garage.
    public static Transform House(Transform area, float x, float z, float yaw, float w, float d, int floors, string wall, string band, int roof, bool muro)
    {
        const float F = 2.95f; var n = Kit.Node(area, new Vector3(x, 0, z), "casa", new Vector3(0, yaw, 0)).transform; Town.Occupy(n, -w / 2 - .5f, w / 2 + .5f, -.3f, d + (muro ? 4 : 1)); var wp = n.position; var r = Rng(wp.x, wp.z); int id = r.Next(9999); float f = muro ? 3.6f : .35f, b = f + d, hw = w / 2, g = .18f, h = g + floors * F; Vida.Lots.Add(new Vida.Lot { n = n, w = w, b = b });
        var K = new Bag(n); Color wc = Old(wall), bc = Old(band, .85f, 1.05f); if (id % 5 == 0) wc = Color.Lerp(wc, Kit.Hex("e8e0cc"), .55f); Ink W = Cal(wc), B = Cal(bc), T = id % 3 == 0 ? Cal("e4dcc8") : Cal(Color.Lerp(wc, Color.white, .55f)), Fr = Flat(Trim[id % 6], .25f), C = Of(Buildings.Concrete); var tile = Telha(Tiles[r.Next(7)]); float R(float a, float c) { return a + (c - a) * (float)r.NextDouble(); }
        int shape = roof == 1 ? 0 : floors > 1 ? 4 + id % 2 : 1 + id % 3; // 0 parapet, 1 porch in the corner, 2 wing with gable, 3 hipped with lean-to, 4 two floors with veranda, 5 two floors, hipped, garage
        bool left = id / 7 % 2 == 0; float S(float u) { return left ? u : w - u; } // u from the left end, mirrored for half of the houses
        float deep = shape == 1 ? 1.7f : shape == 2 ? 2.1f : shape == 4 ? 1.3f : 0, split = shape == 1 ? w * .44f : shape == 2 ? w * .52f : 0; // the part in front of the recess starts at 'split'
        int win = id % 4 == 0 ? 2 : id % 4 == 1 ? 0 : 1; float ww = Mathf.Clamp(w * .13f, 1.1f, 1.4f); bool grille = floors == 1 && id % 3 != 1; float baseH = id % 4 == 2 ? 0 : id % 4 == 1 ? .55f : 1.0f; K.top = h;
        K.Box(C, -hw - .15f, hw + .15f, -.1f, g, f - .15f, b + .14f, .8f); Vector2 X(float u0, float u1) { return left ? new Vector2(-hw + u0, -hw + u1) : new Vector2(hw - u1, hw - u0); }
        void Finish(Wall q, float y0, float y1) { q.Skin(W, y0, y1, .5f, baseH > 0 ? g + baseH : 0, B); if (baseH > .9f) { /* thin ledge over the painted base */ } }
        Vector3 door; string dc = DoorCol[r.Next(5)];

        // front
        if (deep > 0 && floors == 1)
        {
            // wing in front, recess with the porch beside it
            var a = X(0, split); var wing = Walls(K, a.x, a.y, f, f + deep, r); wing[0].Window(W, Fr, wing[0].len / 2, g + .95f, Mathf.Min(1.9f, split - 1.1f), 1.25f, win, grille); if (shape == 2) wing[0].Bar(T, 0, wing[0].len, g + 2.62f, g + 2.74f, 0, .05f); Finish(wing[0], g, h); var inner = wing[left ? 1 : 3]; inner.Skin(W, g, h); var outer = wing[left ? 3 : 1]; outer.Skin(W, g, h); K.Solid(a.x, a.y, 0, h, f, f + deep);
            var p = X(split, w); var back = Walls(K, p.x, p.y, f + deep, b, r)[0]; float du = left ? .85f : back.len - .85f; back.Door(W, Fr, du, g, .95f, 2.15f, id % 5 == 0 ? 1 : 0, dc); door = back.P(du, g, .05f); float rest = back.len - 1.7f; if (rest > 1.5f) back.Window(W, Fr, left ? 1.6f + rest / 2 : rest / 2 + .05f, g + .95f, Mathf.Min(1.4f, rest - .5f), 1.2f, win == 1 ? 0 : win); Finish(back, g, h);
            Buildings.Bx(n, p.x, p.y, g - .02f, g + .02f, f - .1f, f + deep, id % 2 == 0 ? Buildings.Caquinho : Buildings.Floor); var col = id % 3 == 0 ? Of(Buildings.Brick) : T; float pe = left ? hw - .16f : -hw + .16f; foreach (float cx in new[] { pe, (p.x + p.y) / 2 + (left ? .45f : -.45f) }) { K.Box(col, cx - .13f, cx + .13f, g, h - .3f, f + .02f, f + .28f, .7f); K.Box(T, cx - .18f, cx + .18f, h - .42f, h - .3f, f - .03f, f + .33f); K.Solid(cx - .13f, cx + .13f, 0, h, f + .02f, f + .28f); } K.Box(T, p.x, p.y, h - .3f, h, f + .03f, f + .22f, .9f, false, true);
            var low = Walls(K, p.x, p.y, f + .06f, f + .2f, r)[0]; if (id % 2 == 1) { float gap0 = left ? 0 : low.len - 1.5f; var q = left ? new Vector2(1.5f, low.len) : new Vector2(0, low.len - 1.5f); K.Box(id % 3 == 0 ? Of(Buildings.Brick) : W, p.x + q.x, p.x + q.y, g, g + .62f, f + .06f, f + .2f, .75f); K.Box(T, p.x + q.x - .03f, p.x + q.y + .03f, g + .62f, g + .68f, f + .02f, f + .24f); K.Solid(p.x + q.x, p.x + q.y, 0, g + .68f, f + .06f, f + .2f); }
            Kit.Cyl(n, new Vector3((p.x + p.y) / 2, h - .065f, f + deep * .55f), .11f, .1f, Town.LampMat, null, false, 10); K.Box(C, p.x + .1f, p.y - .1f, 0, .1f, f - .55f, f - .1f, .8f);
            K.Quad(Flat("cfc4ab", .1f), new Vector3(p.x, h - .02f, f), new Vector3(p.y, h - .02f, f), new Vector3(p.y, h - .02f, f + deep), new Vector3(p.x, h - .02f, f + deep), Vector3.down, .7f, .55f);
            K.Solid(-hw, hw, 0, h, f + deep, b);
        }
        else if (shape == 4)
        {
            // ground floor flush with the street, veranda over the whole width upstairs
            var q = Walls(K, -hw, hw, f, b, r)[0]; bool gar = w > 9.6f; float gu = S(2.0f), du = S(gar ? 4.6f : w * .5f); if (gar) q.Garage(W, T, gu, g - .06f, 2.7f, 2.3f, Iron[id % 5]); else q.Window(W, Fr, S(w * .2f), g + .95f, ww, 1.2f, win, true); q.Door(W, Fr, du, g, 1, 2.15f, id % 3 == 0 ? 1 : 0, dc); door = q.P(du, g, .05f); float re = gar ? 5.7f : w * .62f; if (w - re > 1.7f) q.Window(W, Fr, S((re + w) / 2), g + .95f, Mathf.Min(1.4f, w - re - .7f), 1.2f, win, true); q.Skin(W, g, g + F, .3f, baseH > 0 ? g + baseH : 0, B); K.Solid(-hw, hw, 0, g + F, f, b);
            K.Box(C, door.x - .85f, door.x + .85f, 0, .11f, f - .55f, f - .14f, .8f); float y = g + F; var up = Walls(K, -hw, hw, f + deep, b, r)[0]; up.Door(W, Fr, S(w * .3f), y, 1.5f, 2.15f, 2, dc); up.Window(W, Fr, S(w * .72f), y + .9f, 1.5f, 1.25f, win == 1 ? 1 : 0); up.Skin(W, y, h); K.Box(Of(Buildings.Floor), -hw, hw, y - .01f, y + .02f, f, f + deep); q.Balcony(T, W, .02f, w - .02f, y + .02f, .1f, id % 4 == 3 ? 3 : 1 + id % 2); foreach (float cx in new[] { -hw + .12f, 0, hw - .12f }) { K.Box(T, cx - .1f, cx + .1f, y, h - .2f, f + .02f, f + .2f, .8f); } K.Box(T, -hw, hw, h - .22f, h, f + .01f, f + .21f, .9f, false, true); K.Solid(-hw, hw, g + F, h, f + deep, b); K.Quad(Flat("cfc4ab", .1f), new Vector3(-hw, h - .02f, f), new Vector3(hw, h - .02f, f), new Vector3(hw, h - .02f, f + deep), new Vector3(-hw, h - .02f, f + deep), Vector3.down, .7f, .5f); foreach (int s in new[] { 1, 3 }) { var sd = Walls(K, -hw, hw, f, f + deep, r)[s]; sd.Plate(W, 0, sd.len, y, y + .5f, 0); }
        }
        else
        {
            var q = Walls(K, -hw, hw, f, b, r)[0]; int bays = Mathf.Max(3, Mathf.RoundToInt(w / 3)); float bw = w / bays; int di = left ? 0 : bays - 1; if (id % 4 == 3) di = bays / 2; bool gar = shape == 5 && w > 9; door = Vector3.zero;
            for (int i = 0; i < bays; i++)
            {
                float u = bw * (i + .5f); if (i == di) { q.Door(W, Fr, u, g, 1, 2.15f, id % 4 == 0 ? 1 : 0, dc); door = q.P(u, g, .05f); } else if (gar && i == (di == 0 ? bays - 1 : 0)) q.Garage(W, T, u, g - .06f, Mathf.Min(2.7f, bw - .35f), 2.3f, Iron[id % 5]); else q.Window(W, Fr, u, g + .95f, Mathf.Min(ww + .1f, bw - .75f), 1.25f, win == 1 && bw < 2.9f ? 4 : win, grille);
                if (floors > 1) { float y = g + F; if (i == di && id % 2 == 0 || floors > 1 && bays > 2 && i == bays / 2) { q.Door(W, Fr, u, y + .06f, 1.3f, 2.1f, 2, dc); q.Balcony(T, W, u - 1.15f, u + 1.15f, y + .06f, muro ? 1 : .32f, id % 3, id % 5 == 0); } else q.Window(W, Fr, u, y + .95f, Mathf.Min(ww + .1f, bw - .75f), 1.25f, win == 1 && bw < 2.9f ? 0 : win, false, .14f, true, r.Next(5) == 0); }
            }
            if (floors > 1) q.Bar(T, 0, w, g + F - .1f, g + F + .06f, 0, .06f); Finish(q, g, h); K.Solid(-hw, hw, 0, h, f, b); if (shape == 0) foreach (float e in new[] { 0, w - .32f }) q.Bar(T, e, e + .32f, g + baseH, h, 0, .05f);
            if (shape == 3 || shape == 0 && id % 2 == 0 && floors == 1) { var p = q.o.x + q.len / bays * (di + .5f); float pw = shape == 3 ? Mathf.Min(1.9f, bw) : 1.1f; float dep = muro ? 1.5f : .32f; LeanTo(K, tile, p - pw, p + pw, f - dep - .25f, f, g + 2.32f, g + 2.36f + (dep + .25f) * .34f); if (dep > 1) foreach (int s in new[] { -1, 1 }) { K.Box(Flat("6a4a32", .15f), p + s * (pw - .15f) - .06f, p + s * (pw - .15f) + .06f, 0, g + 2.36f, f - dep, f - dep + .12f, .8f); } }
            K.Box(C, door.x - .85f, door.x + .85f, 0, .11f, f - .55f, f - .14f, .8f);
        }
        Toys.DoorBell(n, new Vector3(door.x, g, door.z - .06f)); Kit.Cyl(n, new Vector3(door.x + (left ? .8f : -.8f), g + 2.0f, door.z + .005f), .06f, .15f, Town.LampMat, null, false, 8); K.Box(Flat("a5773f", .05f), door.x - .4f, door.x + .4f, deep > 0 && floors == 1 ? g + .025f : .115f, deep > 0 && floors == 1 ? g + .04f : .13f, door.z - .53f, door.z - .15f, 1, true); K.Box(Flat("e9e4d4", .2f), door.x + (left ? -.98f : .68f), door.x + (left ? -.68f : .98f), g + 1.62f, g + 1.80f, door.z + .03f, door.z + .05f, 1, true);

        // sides and back
        var body = Walls(K, -hw, hw, f, b, r); float z0 = floors == 1 || shape == 4 ? deep : 0; foreach (int s in new[] { 1, 3 })
        {
            var q = body[s]; float A(float zz) { return s == 1 ? zz : d - zz; } // zz = metres from the front
            for (int k = 0; k < floors; k++) { float y = g + k * F; bool bath = (id + s + k) % 3 == 0; q.Window(W, Fr, A(z0 + (d - z0) * .30f), y + (bath ? 1.5f : .95f), bath ? .8f : 1.15f, bath ? .62f : 1.2f, bath ? 3 : win == 1 ? 0 : win, k == 0 && !bath && grille, .14f, true, !bath && r.Next(4) == 0); if (d - z0 > 6) q.Window(W, Fr, A(z0 + (d - z0) * .74f), y + (bath ? .95f : 1.5f), bath ? 1.15f : .8f, bath ? 1.2f : .62f, bath ? 2 : 3); }
            if (z0 > 0 && floors == 1) { /* the recess has its own walls: the side begins behind it, on the wing side it goes through */ q.Hole(W, s == 1 ? 0 : d - z0, s == 1 ? z0 : d, g, h, .01f); } else if (z0 > 0) q.Hole(W, s == 1 ? 0 : d - z0, s == 1 ? z0 : d, g + F, h, .01f); if (floors > 1) q.Bar(T, 0, d, g + F - .1f, g + F + .06f, 0, .05f); Finish(q, g, h); q.Pipe(A(d - .3f), .1f, h - .15f);
        }
        { var q = body[2]; q.Door(W, Fr, w * .3f, g, .85f, 2.05f, 0, "6f6a5c"); K.Box(C, hw - w * .3f - .6f, hw - w * .3f + .6f, 0, .1f, b + .1f, b + .6f, .8f); q.Window(W, Fr, w * .58f, g + 1.1f, 1.3f, 1, 2); q.Window(W, Fr, w * .84f, g + 1.5f, .7f, .6f, 3); for (int k = 1; k < floors; k++) foreach (float u in new[] { .25f, .7f }) q.Window(W, Fr, w * u, g + k * F + .95f, 1.2f, 1.2f, win == 1 ? 0 : win); if (floors > 1) q.Bar(T, 0, w, g + F - .1f, g + F + .06f, 0, .05f); Finish(q, g, h); }

        // roof
        if (roof == 0)
        {
            float pitch = R(.36f, .46f), yr; int kind = shape == 3 || shape == 5 ? 2 : shape == 4 ? (id % 3 == 0 ? 2 : 0) : shape == 2 ? 2 : id % 2 == 0 ? 0 : 2; yr = Roof(K, tile, W, -hw, hw, f, b, h, pitch, kind, .48f);
            if (shape == 2) { var a = X(0, split); float yy = Roof(K, tile, W, a.x, a.y, f, f + d * .5f, h, Mathf.Min(pitch * 1.02f, (yr - h) / (split / 2 + .5f) * .93f), 1, .42f, true, false); }
            if (id % 3 == 0) { float cx = (left ? -1 : 1) * hw * .5f, cz = b - d * .28f; K.Box(Of(Buildings.Brick), cx - .3f, cx + .3f, h, yr + .55f, cz - .25f, cz + .25f); K.Box(T, cx - .37f, cx + .37f, yr + .55f, yr + .63f, cz - .32f, cz + .32f, 1, false, true); foreach (int s in new[] { -1, 1 }) K.Box(Flat("6b3a2a", .1f), cx + s * .13f - .07f, cx + s * .13f + .07f, yr + .63f, yr + .85f, cz - .07f, cz + .07f); }
            else if (id % 3 == 1) { float cx = (left ? 1 : -1) * hw * .42f, cz = b - 1.35f; K.Box(W, cx - .8f, cx + .8f, h - .1f, h + 1.15f, cz - .7f, cz + .7f); K.Box(T, cx - .9f, cx + .9f, h + 1.15f, h + 1.25f, cz - .8f, cz + .8f, 1, false, true); Kitted("caixa", n, new Vector3(cx, h + 1.25f, cz), id % 90, .8f); }
            if (id % 2 == 0) Kitted("antena", n, new Vector3((left ? 1 : -1) * hw * .3f, yr - .75f, f + d * .52f), id % 60 - 30); if (id % 5 == 1) Kitted("prato", n, new Vector3(0, h + .6f, b - .2f), 160);
        }
        else
        {
            K.top = h + .8f; K.Box(T, -hw - .12f, hw + .12f, h - .02f, h + .14f, f - .12f, b + .12f, .8f, false, true); foreach (int s in new[] { 0, 1, 3 }) { var q = body[s]; float a = s == 0 ? .8f : .55f; q.Plate(W, 0, q.len, h + .14f, h + a, 0, .9f, .8f); } K.Box(W, -hw + .02f, hw - .02f, h + .1f, h + .78f, f + .02f, f + .16f); foreach (float s in new[] { -hw + .02f, hw - .16f }) K.Box(W, s, s + .14f, h + .1f, h + .54f, f + .16f, b - .02f); body[0].Bar(T, -.04f, w + .04f, h + .8f, h + .88f, -.2f, .05f); K.Box(Of(Buildings.Concrete), -hw + .1f, hw - .1f, h + .13f, h + .16f, f + .1f, b - .02f); if (id % 3 != 2) Facade.Parapet(n, hw, f, h + .87f, Buildings.Paint(ColorUtility.ToHtmlStringRGB(wc), 1.35f), Buildings.M("ddd6c4"), id, (1938 + id % 41).ToString());
            float tz = b - 1.6f; if (id % 2 == 0) { float cx = hw * .45f; K.Box(W, cx - 1, cx + 1, h + .14f, h + 1.9f, tz - .9f, tz + .9f); K.Box(T, cx - 1.1f, cx + 1.1f, h + 1.9f, h + 2.02f, tz - 1, tz + 1, 1, false, true); Kitted("caixa", n, new Vector3(cx, h + 2.02f, tz), 0, .85f); } else { K.Box(Of(Buildings.Zinc), -hw + .3f, .4f, h + 2.05f, h + 2.1f, tz - 1.5f, tz + 1.2f, 1, false, true); foreach (float px in new[] { -hw + .4f, .3f }) foreach (float pz in new[] { tz - 1.4f, tz + 1.1f }) K.Box(Flat("6e5438"), px - .04f, px + .04f, h + .14f, h + 2.05f, pz - .04f, pz + .04f); Kitted("caixa", n, new Vector3(hw * .5f, h + .16f, tz), 0, .85f); }
            Vida.Line(n, new Vector3(-hw + .8f, h + 1.75f, f + d * .35f), new Vector3(hw - .8f, h + 1.75f, f + d * .35f), 4, id, false); foreach (float s in new[] { -hw + .8f, hw - .8f }) K.Box(Flat("8b8f92", .4f, .5f), s - .025f, s + .025f, h + .14f, h + 1.78f, f + d * .35f - .025f, f + d * .35f + .025f); if (id % 3 == 0) Kitted("antena", n, new Vector3(-hw * .4f, h + .1f, f + d * .6f), id % 60);
        }
        // the small things of every house
        var ff = body[0]; ff.Pipe(left ? w - .2f : .2f, .1f, h - .2f, "a49e90"); if (deep == 0 || floors > 1) Kitted("medidor", n, new Vector3(left ? hw - .62f : -hw + .62f, 1.25f, f)); if (id % 4 != 0) Kitted("gas", n, new Vector3(left ? -hw + 1.1f : hw - 1.1f, .0f, b + .12f), 180); var br = Walls(K, -hw, hw, f, b, r); // spare
        K.Flush();

        // front garden with wall and gate, or a pot and the number by the door
        if (muro)
        {
            Material mw = Buildings.Paint(ColorUtility.ToHtmlStringRGB(wc), 1.35f), mb = Buildings.Paint(ColorUtility.ToHtmlStringRGB(bc), 1.5f), mt = Buildings.M("ddd6c4", .2f); float g0 = Mathf.Clamp(door.x - .8f, -hw + .3f, hw - 1.9f), g1 = g0 + 1.6f; foreach (var s in new[] { new Vector2(-hw - .3f, g0), new Vector2(g1, hw + .3f) }) if (s.y - s.x > .4f) Facade.GardenWall(n, s.x, s.y, mw, mb, mt, id % 2 == 0); Facade.GatePosts(n, g0, g1, mw);
            foreach (float s in new[] { -hw - .3f, hw + .12f }) Buildings.Bx(n, s, s + .18f, -.1f, 1.7f, .18f, f, mw, true); Buildings.Gate(n, g0, g1, 1.75f, .09f, true); Buildings.Bx(n, g0, g1, 0, .06f, .18f, f - .56f, id % 2 == 0 ? Buildings.Caquinho : Buildings.Concrete); float h0 = g1 + .4f, h1 = hw - .1f; if (h1 - h0 < 1.2f) { h0 = -hw + .1f; h1 = g0 - .4f; } Town.Hedge(n, h0, h1, .75f, .9f, 1.5f, true); Buildings.Pot(n, new Vector3(g0 - .3f, 0, f - .5f), 1.2f, "f2a43a"); if (w > 9.5f) Town.Palm(n, new Vector3(door.x < 0 ? hw - .9f : -hw + .9f, 0, 2.3f), 5);
        }
        else { Buildings.Pot(n, new Vector3(left ? hw - .35f : -hw + .35f, .02f, -.62f), .95f, r.Next(2) == 0 ? "f2a43a" : null); Kit.Text(n, new Vector3(door.x + (left ? -.83f : .83f), g + 1.71f, door.z + .02f), (Mathf.Abs(Mathf.RoundToInt(wp.x * 3)) + 11).ToString(), .13f, Kit.Hex("2b2b2b")); }
        return n;
    }

    // ---------- blocks of flats ----------
    /// Places with a painted advertisement on a side wall: no windows behind them.
    public static readonly List<Vector3> Blind = new List<Vector3>();
    /// Front at z = 0. shop = the ground floor of the front stays plain, a shop front is put there by the caller.
    public static Transform Flats(Transform st, float x, float z, float yaw, float w, float d, int floors, string wall, string band, float y0 = 0, bool shop = false)
    {
        const float F = 3, g = .2f; var n = Kit.Node(st, new Vector3(x, y0, z), "predio", new Vector3(0, yaw, 0)).transform; var wp = n.position; var r = Rng(wp.x, wp.z, floors); int id = r.Next(9999), look = id % 5; float hw = w / 2, h = g + floors * F; var K = new Bag(n) { top = h }; Color wc = Old(wall, .74f, .96f), bc = Old(band, .75f, 1.1f); if (id % 4 == 1) wc = Color.Lerp(wc, Kit.Hex("dcd3bf"), .6f); else if (id % 4 == 2) wc = Color.Lerp(wc, Kit.Hex("c9b79a"), .4f);
        Ink W = Cal(wc), B = Cal(bc), T = Cal(Color.Lerp(wc, Color.white, .5f)), Fr = Flat(id % 3 == 0 ? "e2dcca" : id % 3 == 1 ? "8f9698" : "6d5a44", .3f), G = Of(Kit.Pbr("concrete_wall_006", 2.2f, Kit.Hex("cfc9bb") * 1.25f, .7f)); int win = id % 3 == 0 ? 0 : 2;
        // ground floor over the whole width; above it a main body and a lower, set back wing: no more plain boxes
        bool wing = w > 11.5f && look != 2 && floors > 3; bool wl = id / 11 % 2 == 0; float cut = wing ? w * .36f : 0, back = wing ? 1.1f : 0; int wf = wing ? floors - 1 - id % 2 : 0; float m0 = wing && wl ? -hw + cut : -hw, m1 = wing && !wl ? hw - cut : hw; K.Solid(-hw, hw, -.2f, g + F, 0, d); K.Solid(m0, m1, g + F, h, 0, d); if (wing) K.Solid(wl ? -hw : m1, wl ? m0 : hw, g + F, g + wf * F, back, d);
        var gr = Walls(K, -hw, hw, 0, d, r); K.top = g + F + 1;
        { // ground floor
            var q = gr[0]; if (!shop) { float du = wl ? w * .28f : w * .72f; q.Door(W, Fr, du, g, 1.7f, 2.4f, 1, Iron[id % 5], .5f); q.Bar(T, du - 1.4f, du + 1.4f, g + 2.62f, g + 2.78f, 0, 1.1f); K.Box(Of(Buildings.Concrete), -hw + du - 1.2f, -hw + du + 1.2f, 0, .16f, -.6f, 0, .8f); for (float u = 1.7f; u < w - 1.4f; u += 3.1f) if (Mathf.Abs(u - du) > 2.7f) { if (id % 2 == 0) q.Garage(W, T, u, .06f, 2.4f, 2.3f, Iron[(id + 1) % 5]); else q.Window(W, Fr, u, g + 1.1f, 1.5f, 1.2f, win, true); } q.Skin(id % 2 == 0 ? B : W, .02f, g + F, .3f, 1.0f, B); } else q.Skin(B, .02f, g + F, .3f);
            foreach (int s in new[] { 1, 3 }) { var e = gr[s]; for (float u = 2; u < d - 1.2f; u += 3.6f) e.Window(W, Fr, u, g + 1.45f, 1, .75f, 3); e.Skin(id % 2 == 0 ? B : W, .02f, g + F, .3f, 1, B); } var t = gr[2]; t.Door(W, Fr, w * .5f, g, 1, 2.2f, 1, Iron[id % 5]); foreach (float u in new[] { w * .18f, w * .82f }) t.Window(W, Fr, u, g + 1.3f, 1.4f, .9f, 3); t.Skin(id % 2 == 0 ? B : W, .02f, g + F, .3f, 1, B);
            foreach (var e in gr) e.Bar(T, -.05f, e.len + .05f, g + F - .1f, g + F + .1f, -.02f, .07f); K.Box(G, -hw + .02f, hw - .02f, g + F - .1f, g + F + .03f, .02f, d - .02f);
        }
        K.top = h;
        void Body(float x0, float x1, float z0, float z1, int top, bool main)
        {
            var q = Walls(K, x0, x1, z0, z1, r); var a = q[0]; float L = a.len, yt = g + top * F; int bays = Mathf.Max(1, Mathf.RoundToInt(L / 3)); float bw = L / bays; int stair = look == 2 && main ? bays / 2 : -1; K.top = yt; if (stair >= 0) a.Cobogo(W, T, bw * (stair + .5f) - .7f, bw * (stair + .5f) + .7f, g + F + .4f, yt - .6f, .3f);
            for (int f = 1; f < top; f++)
            {
                float y = g + f * F; for (int i = 0; i < bays; i++)
                {
                    if (i == stair) continue; float u = bw * (i + .5f); bool bal = look == 0 ? i % 2 == (main ? 0 : 1) || bays == 1 && main : look == 1 ? false : look == 2 ? i == 0 || i == bays - 1 : look == 3 ? main || i == 0 : (i + f) % 2 == 0;
                    if (bal) { a.Door(W, Fr, u - bw * .12f, y + .04f, 1.4f, 2.1f, 2, "ffffff"); a.Window(W, Fr, u + bw * .33f, y + 1.35f, .5f, .7f, 3, false, .1f, false); a.Balcony(T, look == 3 ? B : W, u - bw * (look == 3 ? .49f : .42f), u + bw * (look == 3 ? .49f : .42f), y + .02f, look == 3 ? 1.05f : .95f, look == 0 ? id % 2 : look == 2 ? 2 : look == 3 ? 0 : 1, r.Next(3) == 0); if (r.Next(3) == 0) Buildings.Pot(n, a.P(u + bw * .3f, y + .04f, .6f), .75f, null); }
                    else { float ww = look == 1 ? Mathf.Min(2.1f, bw - .5f) : 1.45f; a.Window(W, Fr, u, y + .95f, ww, 1.25f, win, false, .14f, look != 1, r.Next(3) == 0); if (look == 1) a.Plate(B, u - ww / 2, u + ww / 2, y + .1f, y + .86f, .02f); }
                }
                if (look != 0) a.Bar(T, 0, L, y - .09f, y + .05f, 0, .045f);
            }
            if (look == 1 || look == 0) for (int i = 0; i <= bays; i++) { float u = Mathf.Clamp(bw * i, .1f, L - .1f); a.Bar(look == 1 ? T : B, u - .1f, u + .1f, g + F, yt + (look == 1 ? .4f : 0), 0, look == 1 ? .28f : .09f); }
            a.Skin(W, g + F, yt);
            foreach (int s in new[] { 1, 3 })
            {
                var e = q[s]; int m = Mathf.Max(2, Mathf.RoundToInt(e.len / 3.6f)); for (int f = 1; f < top; f++) for (int i = 0; i < m; i++) { float u = e.len * (i + .5f) / m, y = g + f * F; var at = n.TransformPoint(e.P(u, y + 1.5f, 0)); bool no = false; foreach (var v in Blind) if (Mathf.Abs(v.y - at.y) < 3.5f && new Vector2(v.x - at.x, v.z - at.z).magnitude < 5) no = true; if (no) continue; if ((i + (s == 1 ? 1 : 0)) % 2 == 0) e.Window(W, Fr, u, y + 1.5f, .8f, .62f, 3, false, .12f, false); else e.Window(W, Fr, u, y + .95f, 1.3f, 1.2f, win, false, .14f, true, r.Next(3) == 0); }
                if (id % 3 == 0 && main) e.Bar(B, e.len * .5f - .5f, e.len * .5f + .5f, g + F, yt, 0, .06f, 1, .7f); e.Skin(W, g + F, yt); e.Pipe(s == 1 ? e.len - .35f : .35f, .2f, yt - .1f); if (look != 0) for (int f = 1; f < top; f++) e.Bar(T, 0, e.len, g + f * F - .09f, g + f * F + .05f, 0, .045f);
            }
            { // back: laundries behind pierced blocks, kitchens, pipes
                var e = q[2]; for (int f = 1; f < top; f++) for (int i = 0; i < bays; i++) { float u = bw * (i + .5f), y = g + f * F; if (i % 2 == id % 2) { e.Cobogo(W, T, u - 1, u + .1f, y + .3f, y + 2.45f, .27f); e.Window(W, Fr, u + .8f, y + 1.45f, .7f, .7f, 3, false, .1f, false); if (r.Next(3) == 0) Kitted("varal", n, e.P(u - .45f, y + 1.1f, .04f), 180); } else e.Window(W, Fr, u, y + .95f, 1.4f, 1.2f, win, false, .14f, true, r.Next(4) == 0); } e.Skin(W, g + F, yt); e.Pipe(bw * .02f + .2f, .2f, yt); e.Pipe(L * .5f, .2f, yt, "8a6a52"); if (look != 0) for (int f = 1; f < top; f++) e.Bar(T, 0, L, g + f * F - .09f, g + f * F + .05f, 0, .045f);
            }
            // roof
            bool tiled = main && look == 2 && floors <= 6; if (tiled) { K.Box(T, x0 - .1f, x1 + .1f, yt - .05f, yt + .1f, z0 - .1f, z1 + .1f, 1, false, true); Roof(K, Telha(Tiles[(id + 2) % 7]), W, x0, x1, z0, z1, yt + .1f, .34f, 2, .55f, false, false); Kitted("antena", n, new Vector3(x0 + 1.5f, yt + 1, z1 - 2), 20); return; }
            K.top = yt + .9f; foreach (var e in q) { e.Plate(W, 0, e.len, yt, yt + .8f, 0, .95f, .75f); e.Bar(T, -.06f, e.len + .06f, yt + .8f, yt + .9f, -.17f, .06f); e.Bar(T, -.04f, e.len + .04f, yt - .08f, yt + .08f, 0, .05f); } K.Box(G, x0 + .02f, x1 - .02f, yt - .02f, yt + .04f, z0 + .02f, z1 - .02f); foreach (var e in new[] { new Vector4(x0 + .02f, x1 - .02f, z0 + .02f, z0 + .15f), new Vector4(x0 + .02f, x1 - .02f, z1 - .15f, z1 - .02f), new Vector4(x0 + .02f, x0 + .15f, z0 + .15f, z1 - .15f), new Vector4(x1 - .15f, x1 - .02f, z0 + .15f, z1 - .15f) }) K.Box(W, e.x, e.y, yt, yt + .78f, e.z, e.w);
            if (!main) { if (id % 2 == 0) { var zc = Of(Buildings.Zinc); K.Box(zc, x0 + .5f, x1 - .3f, yt + 2.2f, yt + 2.25f, z0 + 2, z1 - 3, 1, false, true); foreach (float px in new[] { x0 + .6f, x1 - .4f }) foreach (float pz in new[] { z0 + 2.1f, z1 - 3.1f }) K.Box(Fr, px - .05f, px + .05f, yt, yt + 2.2f, pz - .05f, pz + .05f); } Vida.Line(n, new Vector3(x0 + .6f, yt + 1.75f, z1 - 1.6f), new Vector3(x1 - .6f, yt + 1.75f, z1 - 1.6f), 3, id, false); foreach (float s in new[] { x0 + .6f, x1 - .6f }) K.Box(Fr, s - .03f, s + .03f, yt, yt + 1.8f, z1 - 1.63f, z1 - 1.57f); return; }
            // machine room of the lift with the water on top, aerials, a dish
            float mx = Mathf.Lerp(x0, x1, .5f), mz = Mathf.Lerp(z0, z1, .58f), mh = 2.6f + id % 3 * .5f; K.top = yt + mh; foreach (var e in Walls(K, mx - 1.9f, mx + 1.9f, mz - 1.7f, mz + 1.7f, r)) { if (e.n == Vector3.back) e.Door(W, Fr, 1, yt + .05f, .8f, 1.9f, 1, "7a7f80"); else e.Window(W, Fr, e.len / 2, yt + 1.4f, 1, .5f, 3, false, .1f, false); e.Skin(id % 2 == 0 ? B : W, yt, yt + mh, .3f); } K.Box(T, mx - 2.1f, mx + 2.1f, yt + mh, yt + mh + .15f, mz - 1.9f, mz + 1.9f, 1, false, true); Kitted("caixa", n, new Vector3(mx - .9f, yt + mh + .15f, mz), 0, 1.05f); Kitted("caixa", n, new Vector3(mx + .95f, yt + mh + .15f, mz + .2f), 40, 1.05f);
            Kitted("antena", n, new Vector3(x0 + 1.2f, yt + .03f, z0 + 2.2f), id % 80, 1.35f); Kitted("antena", n, new Vector3(x0 + 2.2f, yt + .03f, z0 + 3), id % 50 + 60, 1.1f); if (id % 2 == 0) Kitted("prato", n, new Vector3(x1 - 1.5f, yt + .04f, z1 - 1.8f), 170, 1.2f);
        }
        Body(m0, m1, 0, d, floors, true); if (wing) { Body(wl ? -hw : m1, wl ? m0 : hw, back, d, wf, false); /* terrace over the set back part */ var tr = Walls(K, wl ? -hw : m1, wl ? m0 : hw, .02f, back, r)[0]; tr.Balcony(T, W, .06f, tr.len - .06f, g + F + .06f, .05f, 0); }
        K.Flush(); return n;
    }

    /// Shop front on the ground floor of a block (nobody can go in): painted base, panes with frames, goods and curtains behind the glass, door with a step, box of the roller shutter, sign, awning. Face of the wall at z = 0.
    public static void Vitrine(Transform st, Vector3 at, float yaw, float w, string name, string sub, string bg, string fg, string aw)
    {
        var n = Kit.Node(st, at, "vitrine", new Vector3(0, yaw, 0)).transform; var wp = n.position; var r = Rng(wp.x, wp.z, 3); int id = r.Next(999); var K = new Bag(n) { top = 3.3f }; float hw = w / 2; var q = new Wall { b = K, r = r, o = new Vector3(-hw, 0, 0), u = Vector3.right, n = Vector3.back, len = w }; var al = Flat(id % 3 == 0 ? "a9aeb0" : id % 3 == 1 ? "5b3a26" : "3f5f56", .4f, id % 3 == 0 ? .5f : 0); var tile = Of(id % 2 == 0 ? Buildings.Azulejo : Kit.Pbr("square_tiled_wall", 1.4f, Kit.Hex(bg) * 1.4f, 1, 1, .2f)); float dw = 1.15f, du = id % 2 == 0 ? w * .5f : id % 4 == 1 ? w - 1.3f : 1.3f;
        q.Bar(Flat("ddd6c4", .2f), 0, w, 2.55f, 2.64f, 0, .12f); foreach (var s in new[] { new Vector2(0, du - dw / 2 - .08f), new Vector2(du + dw / 2 + .08f, w) })
        {
            float a = s.x, b = s.y; if (b - a < .35f) { q.Bar(tile, a, b, .02f, 2.55f, 0, .10f); continue; } q.Bar(tile, a, b, .02f, .62f, 0, .11f, .75f); q.Bar(Flat("ddd6c4", .2f), a, b, .62f, .68f, 0, .15f); q.Plate(Flat("3a3f3e", .1f), a, b, .68f, 2.55f, .012f, .9f, .45f); var gl = Flat("56666c", .88f, .1f);
            // shelf with things, cloth or posters, then thin reflecting strips instead of a real pane
            q.Bar(Flat("8a6a48", .1f), a + .05f, b - .05f, .68f, .74f, .012f, .05f, 1, 1, true); int m = Mathf.RoundToInt((b - a) / .34f); string[] c = { "b0523a", "d8a62a", "3f647c", "4c6b3a", "e2dccb", "8a5a3c", "39485c" }; for (int i = 0; i < m; i++) { float u = a + (b - a) * (i + .5f) / m, h = q.R(.16f, .5f), hh = q.R(.05f, .13f); q.Bar(Flat(c[(id + i * 3) % 7], .3f), u - hh, u + hh, .74f, .74f + h, .012f, .045f, .8f, 1, true); if (i % 2 == id % 2) q.Bar(Flat(c[(id + i) % 7], .3f), u - hh * .8f, u + hh * .8f, 1.52f, 1.52f + h * .6f, .012f, .045f, .8f, .8f, true); } q.Bar(Flat("8a6a48", .1f), a + .05f, b - .05f, 1.48f, 1.52f, .012f, .05f, .9f, .9f, true); if (r.Next(2) == 0) { float u = q.R(a + .1f, b - .7f); q.Plate(Flat("efe6cf", .1f), u, u + .5f, 1.1f, 1.75f, .056f); q.Plate(Flat(c[id % 7], .1f), u + .05f, u + .45f, 1.5f, 1.68f, .06f); for (int i = 0; i < 3; i++) q.Plate(Flat("6b6455", .1f), u + .07f, u + .42f, 1.2f + i * .08f, 1.225f + i * .08f, .06f, 1, 1, true); }
            int p = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.35f)); for (int i = 0; i <= p; i++) { float u = Mathf.Lerp(a, b - .06f, i / (float)p); q.Bar(al, u, u + .06f, .68f, 2.55f, 0, .10f, 1, .8f, false, false); if (i < p) { float e = (b - a) / p; Vector3 A = q.P(u + .06f + e * .18f, .7f, .066f), B = A + n.InverseTransformVector(n.right) * e * .1f, up = new Vector3(e * .42f, 1.8f, 0); K.Quad(gl, A, B, B + up, A + up, Vector3.back); } } q.Bar(al, a, b, 2.1f, 2.15f, 0, .09f); q.Bar(al, a, b, .68f, .755f, 0, .09f);
        }
        q.Bar(al, du - dw / 2 - .08f, du - dw / 2, .02f, 2.55f, 0, .12f, 1, .8f, false, false); q.Bar(al, du + dw / 2, du + dw / 2 + .08f, .02f, 2.55f, 0, .12f, 1, .8f, false, false); q.Plate(Flat("2f3a3c", .85f, .1f), du - dw / 2, du + dw / 2, .1f, 2.55f, .02f, 1, .6f); q.Bar(al, du - .03f, du + .03f, .1f, 2.15f, .02f, .06f, 1, 1, false, false); q.Bar(al, du - dw / 2, du + dw / 2, .1f, .4f, .02f, .055f); q.Bar(al, du - dw / 2, du + dw / 2, 2.1f, 2.16f, .02f, .08f); foreach (int s in new[] { -1, 1 }) q.Bar(Flat("c9b06a", .6f, .7f), du + s * .1f - .015f, du + s * .1f + .015f, .95f, 1.35f, .05f, .1f, 1, 1, true); q.Plate(Flat("d8342c", .2f), du + .16f, du + .46f, 1.45f, 1.62f, .03f); q.Plate(Flat("f0e8d0", .2f), du + .19f, du + .43f, 1.51f, 1.56f, .034f, 1, 1, true); q.Bar(Of(Buildings.Concrete), du - dw / 2 - .3f, du + dw / 2 + .3f, 0, .1f, 0, .5f, .8f);
        q.Bar(Flat("8b8f92", .4f, .5f), .02f, w - .02f, 2.3f, 2.55f, .0f, .16f, .7f, 1); K.Flush(); Buildings.Sign(n, -hw + .05f, hw - .05f, 2.68f, 3.24f, -.04f, name, bg, fg, sub); if (aw != null) Buildings.Awning(n, -hw + .1f, hw - .1f, 2.62f, 1.1f, bg, aw);
    }

    // ---------- huts on the hill ----------
    /// Bare brick between concrete posts, a slab with iron rods sticking out or a tin roof, a terrace, stairs. low = how far the walls go down below the ground.
    public static void Barraco(Transform n, float w, float d, int floors, float low, int id)
    {
        var r = new System.Random(id * 77 + 5); var K = new Bag(n); const float F = 2.8f; float hw = w / 2, hd = d / 2, h = .5f + floors * F; string[] col = { "d8a468", "8fb0b4", "c98f74", "d9cfb8", "a8b48c", "cdbb8a" }; bool bare = id % 7 < 3; Ink W = bare ? Of(Buildings.Brick) : Cal(Old(col[id % 6], .9f)), P = Flat("9d978c", .1f), Fr = Flat(id % 2 == 0 ? "d9d4c6" : "4f6a70", .3f); K.top = h; K.floor = 0; int step = floors > 1 && id % 3 == 0 ? 1 : 0; // top floor smaller, with a terrace
        for (int k = 0; k < floors; k++)
        {
            float y0 = k == 0 ? low : .5f + k * F, y1 = .5f + (k + 1) * F, x1 = k == floors - 1 && step > 0 ? hw - w * .38f : hw; var q = Walls(K, -hw, x1, -hd, hd, r); var f = q[0]; float y = .5f + k * F; int m = f.len > 5 ? 2 : 1; for (int i = 0; i < m; i++) { float u = f.len * (i + .5f) / m; if (i == 0 && (k == 0 || step > 0)) f.Door(W, Fr, u, y, .85f, 2, 0, DoorCol[(id + i) % 5], .12f); else f.Window(W, Fr, u, y + 1, 1.05f, 1.05f, id % 4 == 0 ? 0 : 2, false, .12f, false); }
            foreach (int s in new[] { 1, 3 }) if ((id + s + k) % 3 > 0) q[s].Window(W, Fr, q[s].len * .5f, y + 1.05f, .9f, .95f, 2, false, .12f, false); foreach (var e in q) { e.Skin(k == 0 && !bare && id % 2 == 0 ? Of(Buildings.Brick) : W, y0, y1, .3f); if (bare) foreach (float u in new[] { 0, e.len - .22f }) e.Bar(P, u, u + .22f, y0, y1, 0, .03f, 1, 1, false, false); }
            K.Box(P, -hw - .18f, hw + .18f, y1 - .09f, y1 + .09f, -hd - .3f, hd + .15f, .9f, false, true);
        }
        if (step > 0) { float y = .5f + (floors - 1) * F + .09f, x0 = hw - w * .38f; var q = Walls(K, x0, hw, -hd, hd, r); q[0].Bar(P, 0, q[0].len, y, y + .06f, -.1f, .02f); for (float u = .1f; u < q[0].len; u += .22f) q[0].Bar(Flat("6a5a4c", .2f), u, u + .03f, y, y + .9f, -.05f, -.02f, 1, 1, false, false); q[0].Bar(Flat("6a5a4c", .2f), 0, q[0].len, y + .86f, y + .92f, -.06f, 0); }
        if (id % 5 < 2) { LeanTo(K, Of(Buildings.Zinc), -hw - .35f, (step > 0 ? hw - w * .38f : hw) + .3f, -hd - .55f, hd + .3f, h + .18f, h + .75f, false); K.Box(W, -hw, (step > 0 ? hw - w * .38f : hw), h, h + .3f, hd - .2f, hd); }
        else if (id % 5 == 2) Roof(K, Telha(Tiles[id % 7]), W, -hw, step > 0 ? hw - w * .38f : hw, -hd, hd, h + .1f, .4f, 0, .4f, false, false);
        else { var rod = Flat("7a4a2e", .2f, .4f); float x1 = step > 0 ? hw - w * .38f : hw; foreach (float px in new[] { -hw + .15f, x1 - .15f }) foreach (float pz in new[] { -hd + .15f, hd - .15f }) { K.Box(P, px - .11f, px + .11f, h + .09f, h + .55f, pz - .11f, pz + .11f); foreach (int s in new[] { -1, 1 }) K.Box(rod, px + s * .06f - .012f, px + s * .06f + .012f, h + .55f, h + 1.15f, pz - .012f, pz + .012f); } Kitted("caixa", n, new Vector3(-hw * .35f, h + .09f, hd * .3f), id % 90, .8f); if (id % 2 == 0) Vida.Line(n, new Vector3(-hw + .3f, h + 1.7f, -hd + .5f), new Vector3(x1 - .3f, h + 1.7f, -hd + .5f), 3, id, false); }
        if (id % 3 != 1) Kitted("antena", n, new Vector3(-hw * .7f, h + .09f, -hd * .2f), id % 90, .9f); if (floors > 1 && id % 4 == 1) { var q = Walls(K, -hw, hw, -hd, hd, r)[0]; q.Balcony(P, W, q.len * .5f, q.len - .1f, .5f + F, .9f, bare ? 1 : 0, true); }
        K.Flush();
    }

    // ---------- farm houses on the horizon ----------
    public static void Far(Transform n, float w, float d, int id)
    {
        var r = new System.Random(id * 31 + 7); var K = new Bag(n); string[] col = { "e6dcc4", "d8c08a", "b9c8c4", "dcb898", "e2ddd0" }; Ink W = Cal(col[id % 5]), B = Cal(id % 2 == 0 ? "7a4632" : "46627a"), Fr = Flat(id % 2 == 0 ? "6b3d2c" : "3f5a70", .3f); var T = Telha(Tiles[id % 7]); float hw = w / 2, hd = d / 2, h = 3; K.top = h; var q = Walls(K, -hw, hw, -hd, hd, r); int m = Mathf.Max(3, Mathf.RoundToInt(w / 2.8f)); for (int i = 0; i < m; i++) { float u = w * (i + .5f) / m; if (i == m / 2) q[0].Door(W, Fr, u, .15f, 1.1f, 2.15f, 0, "5b3a26"); else q[0].Window(W, Fr, u, 1, 1.15f, 1.2f, 4); } foreach (int s in new[] { 1, 3 }) q[s].Window(W, Fr, d * .5f, 1, 1.1f, 1.2f, 4); foreach (var e in q) e.Skin(W, -3, h, .5f, .85f, B);
        float yr = Roof(K, T, W, -hw, hw, -hd, hd, h, .44f, id % 3 == 0 ? 0 : 2, .6f, false, false); if (id % 2 == 0) { LeanTo(K, T, -hw - .3f, hw + .3f, -hd - 2.3f, -hd - .35f, 2.35f, 2.8f, false); K.Box(Of(Buildings.Concrete), -hw, hw, -2, .14f, -hd - 2.1f, -hd); for (int i = 0; i <= m; i++) { float px = Mathf.Lerp(-hw + .1f, hw - .1f, i / (float)m); K.Box(Fr, px - .08f, px + .08f, .1f, 2.5f, -hd - 2.05f, -hd - 1.9f); } } else { float sx = id % 4 == 1 ? 1 : -1, a = sx > 0 ? hw - .4f : -hw - 4.2f, c = a + 4.6f; var s2 = Walls(K, a, c, -hd * .1f, hd * 1.35f, r); s2[0].Window(W, Fr, 3, 1, 1, 1.1f, 4); foreach (var e in s2) e.Skin(W, -3, 2.6f, .4f, .85f, B); Roof(K, T, W, a, c, -hd * .1f, hd * 1.35f, 2.6f, .42f, 2, .45f, false, false); }
        if (id % 3 == 1) { K.Box(Of(Buildings.Brick), hw * .5f - .3f, hw * .5f + .3f, h, yr + .62f, -.3f, .3f); K.Box(W, hw * .5f - .38f, hw * .5f + .38f, yr + .6f, yr + .7f, -.38f, .38f, 1, false, true); } K.Flush();
    }
}
