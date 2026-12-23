using System.Collections.Generic;
using UnityEngine;

/// Shared look of the casino: palette, procedural icons, mesh helpers and IMGUI widgets.
public static class Art
{
    static readonly Dictionary<string, Color> hex = new Dictionary<string, Color>();
    static Color H(string h) { Color c; if (!hex.TryGetValue(h, out c)) hex[h] = c = Kit.Hex(h); return c; } // cached: used per pixel
    public static readonly Color Plum = H("2b1033"), PlumL = H("571f5e"), Pink = H("ff5fa8"), Violet = H("a45cff"), GoldC = H("e6b650"), Wood = H("3b1c1a"), Felt = H("5c1744"), Cream = H("fff1df"), Red = H("c9234a"), Black = H("1b1420"), Green = H("1f8a55");
    public static Material Gold { get { return Kit.Mat(GoldC, .72f, .6f, null, .04f); } }
    public static Material WoodM { get { return Kit.Mat(Wood, .55f, .05f, null, .1f); } }
    public static Material FeltM { get { return Kit.Mat(Felt, .05f, 0, null, .06f); } }
    public static Material Marble { get { return Kit.Mat(H("e9d8dd"), .75f, .05f, null, .16f); } }
    public static Material PinkGlow { get { return Kit.Glow(Pink, 1.7f); } }

    // ---------- 2D shapes; coordinates -1..1, y up; result = coverage 0..1 ----------
    static float Aa(float d) { return Mathf.Clamp01(.5f - d * 40); }
    static float Len(float x, float y) { return Mathf.Sqrt(x * x + y * y); }
    static float Disc(float x, float y, float cx, float cy, float r) { return Aa(Len(x - cx, y - cy) - r); }
    static float Ell(float x, float y, float cx, float cy, float rx, float ry) { return Aa((Len((x - cx) / rx, (y - cy) / ry) - 1) * Mathf.Min(rx, ry)); }
    static float Box(float x, float y, float cx, float cy, float hx, float hy) { return Aa(Mathf.Max(Mathf.Abs(x - cx) - hx, Mathf.Abs(y - cy) - hy)); }
    static float Seg(float x, float y, float ax, float ay, float bx, float by, float w) { float dx = bx - ax, dy = by - ay, k = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)); return Aa(Len(x - ax - dx * k, y - ay - dy * k) - w); }
    public static float Petals(float x, float y)
    {
        float a = Mathf.Atan2(x, y), m = Mathf.Abs(Mathf.Repeat(a + Mathf.PI / 5, 2 * Mathf.PI / 5) - Mathf.PI / 5);
        return Aa(Len(x, y) - (.35f + .4f * Mathf.Abs(Mathf.Cos(2.5f * a)) - .13f * Mathf.Clamp01(1 - m * 7)));
    }
    static float Star(float x, float y)
    {
        float a = Mathf.Atan2(x, y), l = Len(x, y), m = Mathf.Abs(Mathf.Repeat(a + Mathf.PI / 5, 2 * Mathf.PI / 5) - Mathf.PI / 5);
        return Aa(-(-.475f * l * Mathf.Sin(m) - .2f * (l * Mathf.Cos(m) - .75f)) / .515f);
    }
    static float Heart(float x, float y) { float X = x * 1.6f, Y = y * 1.6f + .05f, q = X * X + Y * Y - 1; return Mathf.Clamp01(.5f - (q * q * q - X * X * Y * Y * Y) * 6); }

    /// 0 seven, 1 star, 2 tyre, 3 gear, 4 spanner, 5 battery, 6 nut, 7 traffic cone, 8 sakura, 9 heart
    public static Color Icon(int id, float x, float y, Color c)
    {
        Color dark = H("2a2030"), steel = H("b9c3d6"), gold = H("ffc93c"); float l = Len(x, y), a = Mathf.Atan2(y, x);
        switch (id)
        {
            case 0:
                for (int k = 0; k < 2; k++) { float w = k == 0 ? .07f : 0; c = Color.Lerp(c, k == 0 ? H("8a1030") : Color.Lerp(gold, Color.white, Mathf.Clamp01(y)), Mathf.Max(Box(x, y, 0, .5f, .48f + w, .13f + w), Seg(x, y, .34f, .48f, -.14f, -.62f, .14f + w))); }
                break;
            case 1: c = Color.Lerp(c, H("d98a10"), Star(x * .9f, y * .9f)); c = Color.Lerp(c, gold, Star(x * 1.12f, y * 1.12f)); break;
            case 2:
                c = Color.Lerp(c, dark, Aa(l - .72f - .03f * Mathf.Sign(Mathf.Cos(a * 18)))); c = Color.Lerp(c, steel, Aa(l - .46f));
                c = Color.Lerp(c, dark, Aa(l - .38f) * (1 - Aa(l - .16f)) * Mathf.Clamp01(.5f + Mathf.Cos(a * 5) * 4 - 1)); c = Color.Lerp(c, Pink, Aa(l - .09f)); break;
            case 3: c = Color.Lerp(c, H("8d98b5"), Aa(l - .62f - .1f * Mathf.Clamp(Mathf.Cos(a * 8) * 4, -1, 1)) * (1 - Aa(l - .24f))); c = Color.Lerp(c, steel, Aa(l - .46f) * (1 - Aa(l - .32f))); break;
            case 4:
                float w4 = Mathf.Max(Seg(x, y, -.4f, -.4f, .35f, .35f, .12f), Disc(x, y, .42f, .42f, .28f)) * (1 - Seg(x, y, .46f, .46f, .9f, .9f, .12f)); w4 = Mathf.Max(w4, Disc(x, y, -.47f, -.47f, .24f)) * (1 - Disc(x, y, -.47f, -.47f, .11f));
                c = Color.Lerp(c, Color.Lerp(H("4f8fe0"), Color.white, Mathf.Clamp01((y - x) * .8f)), w4); break;
            case 5:
                c = Color.Lerp(c, dark, Mathf.Max(Box(x, y, -.36f, .44f, .12f, .12f), Box(x, y, .36f, .44f, .12f, .12f))); c = Color.Lerp(c, H("3fae6a"), Box(x, y, 0, -.08f, .64f, .44f)); c = Color.Lerp(c, dark, Box(x, y, 0, .28f, .64f, .08f));
                c = Color.Lerp(c, gold, Mathf.Max(Seg(x, y, .12f, .14f, -.14f, -.12f, .06f), Mathf.Max(Seg(x, y, -.14f, -.12f, .14f, -.12f, .06f), Seg(x, y, .14f, -.12f, -.1f, -.42f, .06f)))); break;
            case 6:
                float h = Mathf.Max(Mathf.Abs(y), Mathf.Abs(x) * .866f + Mathf.Abs(y) * .5f); c = Color.Lerp(c, H("a9763a"), Aa(h - .64f) * (1 - Aa(l - .27f))); c = Color.Lerp(c, H("e0ab63"), Aa(h - .54f) * (1 - Aa(l - .36f))); break;
            case 7:
                float tri = Aa(Mathf.Abs(x) - .1f - (.62f - y) * .33f) * Box(x, y, 0, .06f, 1, .56f); c = Color.Lerp(c, Mathf.Repeat(y * 2.4f + .1f, 1) < .4f ? Color.white : H("ff7a2a"), tri); c = Color.Lerp(c, H("d9561a"), Box(x, y, 0, -.56f, .68f, .09f)); break;
            case 8: c = Color.Lerp(c, H("d93b84"), Petals(x * .95f, y * .95f)); c = Color.Lerp(c, H("ffb3d3"), Petals(x * 1.12f, y * 1.12f)); c = Color.Lerp(c, gold, Aa(l - .13f)); break;
            case 9: c = Color.Lerp(c, H("ff4f86"), Heart(x, y)); c = Color.Lerp(c, Color.white, Ell(x, y, -.26f, .26f, .1f, .07f) * .85f); break;
        }
        return c;
    }

    // ---------- the 25 animals of the jogo do bicho ----------
    public struct Bicho { public string n; public Color a, b; public int ears, nose, extra; public Bicho(string n, string a, string b, int e, int no, int x = 0) { this.n = n; this.a = H(a); this.b = H(b); ears = e; nose = no; extra = x; } }
    public static readonly Bicho[] Bichos = {
        new Bicho("Avestruz","e9b7a6","4a3a44",0,1,3), new Bicho("Águia","fff6ea","8a5a36",0,1,2), new Bicho("Burro","9b8f8c","d9cfc8",3,3), new Bicho("Borboleta","5a4a6e","ff8ad0",11,0), new Bicho("Cachorro","d99a5b","8a5530",4,0),
        new Bicho("Cabra","f4ece0","cbb8a0",6,3), new Bicho("Carneiro","5b4a4a","fff4e6",12,0), new Bicho("Camelo","d8ab6a","b78445",1,3,3), new Bicho("Cobra","6cc25a","c9e87a",0,6,2), new Bicho("Coelho","fff4f4","ffb3c8",3,0),
        new Bicho("Cavalo","a5673a","4a2a1c",2,3,3), new Bicho("Elefante","9fb0c6","c9d5e4",5,4), new Bicho("Galo","fff1d6","e03a3a",8,1), new Bicho("Gato","f2a65a","ffe0b8",2,0,1), new Bicho("Jacaré","5fae58","dff0b0",1,5),
        new Bicho("Leão","f2b84b","b8641f",13,0), new Bicho("Macaco","8a5a3c","f0c9a0",5,3), new Bicho("Porco","ffb0bd","ff8297",2,2), new Bicho("Pavão","3c7bd6","2fae8a",9,1), new Bicho("Peru","7a4a3a","c98a5a",9,1),
        new Bicho("Touro","6b3a2a","e0b89a",6,2), new Bicho("Tigre","f59a3c","fff0dc",1,0,1), new Bicho("Urso","9a6a45","dcb48a",1,0), new Bicho("Veado","c98a52","f4d9b4",7,0), new Bicho("Vaca","fffaf4","3a3038",6,2,2) };
    static Color Face(int i, float x, float y, Color c)
    {
        var b = Bichos[i]; float X = Mathf.Abs(x), a = Mathf.Atan2(x, y), l = Len(x, y), k; Color ink = H("2b1b2b"), horn = H("efe0c0");
        switch (b.ears)
        {
            case 1: c = Color.Lerp(c, b.a, Disc(X, y, .42f, .4f, .22f)); c = Color.Lerp(c, b.b, Disc(X, y, .42f, .4f, .12f)); break;
            case 2: k = Aa(Mathf.Abs(X - .36f) - .24f * (.86f - y) / .6f) * (y > .1f ? 1 : 0); c = Color.Lerp(c, b.a, k); k = Aa(Mathf.Abs(X - .36f) - .24f * (.7f - y) / .6f) * (y > .1f ? 1 : 0); c = Color.Lerp(c, b.b, k); break;
            case 3: c = Color.Lerp(c, b.a, Ell(X, y, .25f, .58f, .14f, .36f)); c = Color.Lerp(c, b.b, Ell(X, y, .25f, .58f, .07f, .26f)); break;
            case 4: c = Color.Lerp(c, b.b, Ell(X, y, .56f, .02f, .17f, .38f)); break;
            case 5: c = Color.Lerp(c, b.a, Disc(X, y, .6f, .1f, .34f)); c = Color.Lerp(c, b.b, Disc(X, y, .6f, .1f, .22f)); break;
            case 6: case 7: case 10:
                c = Color.Lerp(c, b.a, Ell(X, y, .62f, .22f, .22f, .11f)); c = Color.Lerp(c, horn, b.ears == 6 ? Seg(X, y, .3f, .36f, .5f, .74f, .08f) : Mathf.Max(Seg(X, y, .2f, .4f, .38f, .88f, .045f), Seg(X, y, .28f, .62f, .6f, .74f, .045f))); break;
            case 8: c = Color.Lerp(c, b.b, Mathf.Max(Disc(X, y, .2f, .5f, .15f), Disc(x, y, 0, .6f, .19f))); break;
            case 9: c = Color.Lerp(c, b.b, Aa(l - .86f - .06f * Mathf.Cos(a * 10))); c = Color.Lerp(c, GoldC, Aa(Mathf.Abs(l - .74f) - .07f) * Mathf.Clamp01(Mathf.Cos(a * 10) * 4 - 2)); break;
            case 11: c = Color.Lerp(c, b.b, Mathf.Max(Disc(X, y, .52f, .36f, .4f), Disc(X, y, .5f, -.4f, .32f))); c = Color.Lerp(c, H("ffe08a"), Mathf.Max(Disc(X, y, .66f, .44f, .14f), Disc(X, y, .62f, -.46f, .1f))); break;
            case 12: c = Color.Lerp(c, b.b, Aa(l - .76f - .06f * Mathf.Cos(a * 9))); break;
            case 13: c = Color.Lerp(c, b.b, Aa(l - .78f - .07f * Mathf.Cos(a * 12))); break;
        }
        c = Color.Lerp(c, b.a, Disc(x, y, 0, -.08f, b.ears == 11 ? .42f : .56f));
        if (b.extra == 1) c = Color.Lerp(c, H("5a2f1c"), Mathf.Max(Seg(X, y, 0, .44f, 0, .26f, .035f), Mathf.Max(Seg(X, y, .17f, .4f, .13f, .26f, .03f), Seg(X, y, .54f, -.02f, .42f, -.03f, .03f))));
        if (b.extra == 2) c = Color.Lerp(c, b.b, Mathf.Max(Disc(x, y, -.27f, .1f, .2f), Disc(x, y, .28f, .34f, .1f)) * Disc(x, y, 0, -.08f, .56f));
        if (b.extra == 3) c = Color.Lerp(c, b.b, Mathf.Max(Disc(x, y, 0, .46f, .17f), Disc(X, y, .15f, .42f, .13f)));
        switch (b.nose)
        {
            case 0: c = Color.Lerp(c, Color.Lerp(b.a, Color.white, .6f), Ell(x, y, 0, -.27f, .21f, .15f)); c = Color.Lerp(c, ink, Mathf.Max(Ell(x, y, 0, -.19f, .07f, .05f), Seg(X, y, 0, -.24f, .08f, -.31f, .018f))); break;
            case 1: c = Color.Lerp(c, H("ff9d2e"), Aa(X - .17f * (y + .46f) / .32f) * Box(x, y, 0, -.29f, 1, .16f)); break;
            case 2: c = Color.Lerp(c, b.ears == 2 ? b.b : H("ffb9b4"), Ell(x, y, 0, -.27f, .26f, .17f)); c = Color.Lerp(c, ink, Ell(X, y, .1f, -.26f, .035f, .06f)); break;
            case 3: c = Color.Lerp(c, Color.Lerp(b.b, Color.white, .25f), Ell(x, y, 0, -.36f, .32f, .22f)); c = Color.Lerp(c, ink, Mathf.Max(Ell(X, y, .12f, -.3f, .035f, .045f), Seg(X, y, 0, -.46f, .1f, -.43f, .018f))); break;
            case 4: c = Color.Lerp(c, Color.Lerp(b.a, Color.black, .14f), Seg(x, y, 0, -.15f, .06f, -.72f, .12f)); c = Color.Lerp(c, b.b, Seg(x, y, 0, -.15f, .06f, -.72f, .07f)); break;
            case 5: c = Color.Lerp(c, b.b, Ell(x, y, 0, -.36f, .44f, .2f)); c = Color.Lerp(c, Color.white, Box(x, y, 0, -.34f, .34f, .05f)); c = Color.Lerp(c, ink, Mathf.Max(Box(Mathf.Repeat(x, .14f), y, .07f, -.34f, .008f, .05f), Ell(X, y, .1f, -.21f, .03f, .03f))); break;
            case 6: c = Color.Lerp(c, H("ff4f6e"), Mathf.Max(Seg(x, y, 0, -.34f, 0, -.52f, .025f), Seg(X, y, 0, -.52f, .07f, -.62f, .025f))); c = Color.Lerp(c, ink, Seg(X, y, 0, -.32f, .16f, -.27f, .02f)); break;
        }
        c = Color.Lerp(c, H("ff7f9f"), Disc(X, y, .4f, -.16f, .09f) * .55f); c = Color.Lerp(c, ink, Ell(X, y, .24f, .04f, .085f, .12f)); c = Color.Lerp(c, Color.white, Disc(x < 0 ? -x : x - .05f, y, .22f, .09f, .036f));
        return c;
    }
    public static Color Animal(int i, float x, float y, Color bg) { return Face(i, x, y, bg); }
    /// 0 diamond, 1 bell, 2 watermelon, 3 grapes, 4 lime, 5 orange, 6 strawberry, 7 cherries
    public static Color Fruit(int id, float x, float y, Color c)
    {
        Color leaf = H("3f9a4a"), dark = H("5a2f1c"); float l = Len(x, y), a = Mathf.Atan2(y, x), k;
        switch (id)
        {
            case 0: k = Aa(Mathf.Max(Mathf.Abs(x) * .8f + Mathf.Max(0, -y) * .75f - .56f, y - .5f)) * Aa(Mathf.Abs(x) + Mathf.Max(0, y - .1f) * .7f - .7f); c = Color.Lerp(c, Color.Lerp(H("3fb8f0"), H("c8f4ff"), Mathf.Repeat(Mathf.Floor((x + y * .35f) * 5) * .37f, 1)), k); c = Color.Lerp(c, Color.white, k * Aa(Mathf.Abs(y - .16f) - .02f)); break;
            case 1: c = Color.Lerp(c, H("d9901a"), Disc(x, y, 0, -.56f, .15f)); k = Mathf.Max(Disc(x, y, 0, .18f, .4f), Aa(Mathf.Abs(x) - .4f - Mathf.Max(0, .1f - y) * .42f) * Box(x, y, 0, -.18f, 1, .32f)); c = Color.Lerp(c, H("ffc93c"), k); c = Color.Lerp(c, H("fff0b0"), Ell(x, y, -.17f, .16f, .07f, .24f)); c = Color.Lerp(c, H("d9901a"), Box(x, y, 0, -.44f, .62f, .06f)); break;
            case 2: k = Disc(x, y, 0, .32f, .8f) * Aa(y - .3f); c = Color.Lerp(c, H("2f8a45"), k); c = Color.Lerp(c, H("e8f8d0"), Disc(x, y, 0, .32f, .7f) * Aa(y - .3f)); c = Color.Lerp(c, H("ff4f64"), Disc(x, y, 0, .32f, .63f) * Aa(y - .3f)); foreach (float q in new[] { -.3f, 0, .3f }) c = Color.Lerp(c, H("2b1b2b"), Ell(x, y, q, .04f - (q == 0 ? .16f : 0), .035f, .06f)); break;
            case 3: c = Color.Lerp(c, dark, Seg(x, y, 0, .4f, .08f, .76f, .035f)); c = Color.Lerp(c, leaf, Ell(x, y, .26f, .56f, .2f, .1f)); for (int r = 0; r < 4; r++) for (int i = 0; i < 4 - r; i++) { float cx = (i - (3 - r) / 2f) * .32f, cy = .3f - r * .27f; c = Color.Lerp(c, H("7a3fb8"), Disc(x, y, cx, cy, .185f)); c = Color.Lerp(c, H("c8a0f0"), Disc(x, y, cx - .05f, cy + .06f, .05f)); } break;
            case 4: case 5: { Color rind = H(id == 4 ? "4fae3a" : "ff8a1e"), pulp = H(id == 4 ? "c8f07a" : "ffc25a"); c = Color.Lerp(c, rind, Aa(l - .66f)); c = Color.Lerp(c, Color.white, Aa(l - .58f)); c = Color.Lerp(c, pulp, Aa(l - .54f) * Mathf.Clamp01(Mathf.Abs(Mathf.Sin(a * 4)) * l * 14 - .5f)); break; }
            case 6: k = Aa(Mathf.Sqrt(x * x * (1 + Mathf.Max(0, -y) * 1.5f) + (y + .06f) * (y + .06f) * .8f) - .54f); c = Color.Lerp(c, H("ff3f55"), k); c = Color.Lerp(c, H("ffe08a"), k * Aa(Len(Mathf.Repeat(x + (Mathf.Floor(y * 5) % 2 == 0 ? .1f : 0), .22f) - .11f, Mathf.Repeat(y, .2f) - .1f) - .028f)); c = Color.Lerp(c, leaf, Aa(Len(x, y - .5f) - .2f - .13f * Mathf.Abs(Mathf.Cos(Mathf.Atan2(y - .5f, x) * 2.5f)))); break;
            case 7: c = Color.Lerp(c, leaf, Mathf.Max(Seg(x, y, .05f, .68f, -.3f, -.1f, .035f), Seg(x, y, .05f, .68f, .32f, -.02f, .035f))); c = Color.Lerp(c, leaf, Ell(x, y, .27f, .64f, .22f, .1f)); foreach (float q in new[] { -.32f, .34f }) { c = Color.Lerp(c, H("d91a3c"), Disc(x, y, q, q < 0 ? -.34f : -.26f, .29f)); c = Color.Lerp(c, Color.white, Disc(x, y, q - .1f, q < 0 ? -.23f : -.15f, .06f) * .8f); } break;
        }
        return c;
    }
    public static Texture2D Animals()
    {
        return Kit.Tex("cas_bichos", 480, 480, (u, v) => { int cx = (int)(u * 5), cy = (int)(v * 5), i = cy * 5 + cx; float x = (u * 5 - cx) * 2 - 1, y = (v * 5 - cy) * 2 - 1; return Face(i, x * 1.12f, y * 1.12f, i % 2 == 0 ? H("fff3e2") : H("ffe3ee")); }, false);
    }
    public static Rect AnimalUV(int i) { return new Rect(i % 5 * .2f, i / 5 * .2f, .2f, .2f); }

    // ---------- small textures ----------
    static readonly int[] digits = { 0x7B6F, 0x2C97, 0x73E7, 0x73CF, 0x5BC9, 0x79CF, 0x79EF, 0x7249, 0x7BEF, 0x7BCF };
    /// Pixel-font number centred in a cell; x,y in 0..1 with y down. h = height as a fraction of the cell.
    public static bool Digit(int n, float x, float y, float h, float aspect)
    {
        float px = h / 5, wide = (n > 9 ? 7 : 3) * px / aspect, gx = (x - .5f + wide / 2) / (px / aspect), gy = (y - .5f + h / 2) / px; if (gx < 0 || gy < 0 || gy >= 5) return false;
        int d = n; if (n > 9) { d = gx < 4 ? n / 10 : n % 10; if (gx >= 4) gx -= 4; } int cx = (int)gx; if (cx > 2) return false; return (digits[d] >> (14 - ((int)gy * 3 + cx)) & 1) == 1;
    }
    public static Texture2D Carpet()
    {
        return Kit.Tex("cas_carpet", 256, 256, (u, v) =>
        {
            float a = Mathf.Repeat(u, 1) - .5f, b = Mathf.Repeat(v, 1) - .5f, dm = Mathf.Abs(a) + Mathf.Abs(b); Color c = Color.Lerp(H("3a1140"), H("48164c"), Mathf.PerlinNoise(u * 60, v * 60));
            if (Mathf.Abs(dm - .47f) < .012f || Mathf.Abs(dm - .41f) < .005f) c = H("b98a3c"); if (dm > .485f) c = H("7a1f4e");
            c = Color.Lerp(c, H("c94f86"), Petals(a * 4.2f, b * 4.2f)); if (Len(a, b) < .035f) c = H("e6b650");
            float ca = .5f - Mathf.Abs(a), cb = .5f - Mathf.Abs(b); c = Color.Lerp(c, H("d9a24a"), Petals(ca * 8, cb * 8)); return c * (.92f + .16f * Mathf.PerlinNoise(u * 120, v * 9));
        });
    }
    public static Texture2D Damask()
    {
        return Kit.Tex("cas_damask", 128, 256, (u, v) =>
        {
            float a = u - .5f, b = Mathf.Repeat(v * 2, 1) - .5f; if (v > .5f) a = Mathf.Repeat(u + .5f, 1) - .5f; Color c = H("4a1a52"); if (Mathf.Repeat(u * 8, 1) < .5f) c *= 1.06f;
            c = Color.Lerp(c, H("7a3478"), Mathf.Max(Petals(a * 3.4f, b * 3.4f), Mathf.Max(Heart(a * 7, (b + .38f) * 7), Heart(a * 7, -(b - .38f) * 7)))); c.a = 1; return c;
        });
    }
    static Texture2D cardTex, chipTex, shadeTex;
    public static Texture2D CardTex() { return cardTex ? cardTex : cardTex = Kit.Tex("cas_card", 96, 136, (u, v) => { float x = Mathf.Abs(u * 96 - 48) - 38, y = Mathf.Abs(v * 136 - 68) - 58, d = Len(Mathf.Max(x, 0), Mathf.Max(y, 0)) + Mathf.Min(0, Mathf.Max(x, y)) - 9; var c = Color.Lerp(Color.white, H("b79aa8"), Mathf.Clamp01(d + 2)); c.a = Mathf.Clamp01(.5f - d); return c; }, false); }
    public static Texture2D ChipTex() { return chipTex ? chipTex : chipTex = Kit.Tex("cas_chip", 96, 96, (u, v) => { float x = u * 2 - 1, y = v * 2 - 1, l = Len(x, y), a = Mathf.Atan2(y, x); float g = l > .74f && Mathf.Cos(a * 6) > .35f ? 1 : l > .7f && l < .75f ? .95f : .72f; return new Color(g, g, g, Mathf.Clamp01((1 - l) * 40)); }, false); }
    /// Vertical shading for reels: dark at the top and bottom, clear in the middle.
    public static Texture2D ShadeTex() { return shadeTex ? shadeTex : shadeTex = Kit.Tex("cas_shade", 4, 64, (u, v) => new Color(.1f, .02f, .1f, Mathf.Pow(Mathf.Abs(v - .5f) * 2, 2.6f) * .8f), false); }

    // ---------- meshes ----------
    public class MB
    {
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
        /// Convex polygon, clockwise as seen from its visible side.
        public MB Poly(params Vector3[] p) { int b = v.Count; foreach (var q in p) { v.Add(q); uv.Add(Vector2.zero); } for (int i = 2; i < p.Length; i++) { t.Add(b); t.Add(b + i - 1); t.Add(b + i); } return this; }
        public MB Tri(Vector3 a, Vector2 ua, Vector3 b, Vector2 ub, Vector3 c, Vector2 uc) { int k = v.Count; v.Add(a); v.Add(b); v.Add(c); uv.Add(ua); uv.Add(ub); uv.Add(uc); t.Add(k); t.Add(k + 1); t.Add(k + 2); return this; }
        public Mesh Build() { return Kit.Make(v, t, uv); }
    }
    /// Merge the meshes under g into one renderer per material. Colliders and texts are kept; g itself may still move.
    public static void Merge(GameObject g)
    {
        var inv = g.transform.worldToLocalMatrix; var by = new Dictionary<Material, List<CombineInstance>>(); var fs = g.GetComponentsInChildren<MeshFilter>();
        foreach (var f in fs)
        {
            var r = f.GetComponent<MeshRenderer>(); if (!r || !f.sharedMesh) continue; List<CombineInstance> l; if (!by.TryGetValue(r.sharedMaterial, out l)) by[r.sharedMaterial] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = f.sharedMesh, transform = inv * f.transform.localToWorldMatrix });
        }
        foreach (var f in fs) { var r = f.GetComponent<MeshRenderer>(); if (r) Object.DestroyImmediate(r); Object.DestroyImmediate(f); }
        foreach (var kv in by) { int n = 0; foreach (var c in kv.Value) n += c.mesh.vertexCount; var m = new Mesh(); if (n > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.CombineMeshes(kv.Value.ToArray(), true, true); Kit.MeshObj(g.transform, m, kv.Key, Vector3.zero, null, null, "merged"); }
    }
    /// Sakura blossom standing in the XY plane.
    public static GameObject Flower(Transform p, Vector3 pos, float R, Material petal, Material core)
    {
        var g = Kit.Node(p, pos, "sakura"); for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; Kit.Ball(g.transform, new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0) * R * .56f, new Vector3(.62f, .9f, .16f) * R, petal, new Vector3(0, 0, i * 72)); }
        Kit.Ball(g.transform, Vector3.zero, new Vector3(.34f, .34f, .28f) * R, core); return g;
    }
    /// Text for someone standing on the +Z side looking toward -Z.
    public static TextMesh Text(Transform p, Vector3 pos, string s, float size, Color c) { return Kit.Text(p, pos, s, size, c, new Vector3(0, 180, 0)); }
    public static TextMesh Neon(Transform p, Vector3 pos, string s, float size, Color c) { Text(p, pos + new Vector3(-size * .05f, -size * .05f, -.012f), s, size, new Color(c.r * .35f, c.g * .2f, c.b * .4f, 1)); return Text(p, pos, s, size, c); }
    /// Solid, invisible collider that carries the prompt.
    public static void Hit(Transform p, Vector3 pos, Vector3 size, System.Func<string> prompt, System.Action<Player> use, float range = 2.6f) { var g = Kit.Node(p, pos, "hit"); g.AddComponent<BoxCollider>().size = size; Simple.On(g, prompt, use, range); }

    // ---------- IMGUI ----------
    static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
    public static GUIStyle St(int size, bool bold = true, TextAnchor a = TextAnchor.MiddleCenter) { int k = size * 100 + (int)a * 2 + (bold ? 1 : 0); GUIStyle s; if (styles.TryGetValue(k, out s)) return s; s = new GUIStyle(UI.Label) { fontSize = size, alignment = a, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal }; styles[k] = s; return s; }
    public static void Img(Rect r, Texture t, Color tint) { var o = GUI.color; GUI.color = tint; GUI.DrawTexture(r, t); GUI.color = o; }
    public static readonly int[] Chips = { 5, 10, 25, 50, 100, 500 };
    static readonly string[] chipNames = { "5", "10", "25", "50", "100", "500" };
    static readonly Color[] chipCols = { Pink, H("5aa9ff"), H("3fc47a"), H("ff9a3c"), H("8a5cff"), H("ffcf4a") };
    public static int ChipIx(int v) { int i = 0; while (i < 5 && v >= Chips[i + 1]) i++; return i; }
    public static Material ChipMat(int v) { return Kit.Mat(chipCols[ChipIx(v)], .5f, 0, null, 0); }
    public static void Chip(Rect r, int value, string label) { Img(r, ChipTex(), chipCols[ChipIx(value)]); UI.Shadow(r, label, St((int)(r.height * (label.Length > 3 ? .28f : .36f))), Color.white); }
    public static void ChipRow(float x, float y, ref int chip)
    {
        for (int i = 0; i < 6; i++) { var r = new Rect(x + i * 84, y, 76, 76); if (chip == Chips[i]) UI.Rect(new Rect(r.x + 8, r.yMax + 4, 60, 5), GoldC); else r = new Rect(r.x + 6, r.y + 6, 64, 64); Chip(r, Chips[i], chipNames[i]); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { chip = Chips[i]; Sfx.Play("chips"); } }
    }
    public static bool Key(KeyCode k) { var e = Event.current; if (e.type != EventType.KeyDown || e.keyCode != k) return false; e.Use(); return true; }
    public static void Frame(Rect r, string title)
    {
        UI.Rect(new Rect(-800, 0, 3520, 1080), new Color(.05f, .01f, .07f, .55f)); UI.Panel(r); UI.Shadow(new Rect(r.x + 34, r.y + 14, r.width - 400, 56), title, St(40, true, TextAnchor.MiddleLeft), UI.Pink);
        UI.Text(new Rect(r.xMax - 520, r.y + 18, 420, 48), Game.Brl(Game.I.money), St(32, true, TextAnchor.MiddleRight), UI.Yellow); if (UI.Button(new Rect(r.xMax - 76, r.y + 18, 48, 48), "X")) Game.I.Close();
    }
}

/// A staff member plus the line she is saying. While the player sits at a table the line floats above her head (Seat.Bubble).
public class Talker
{
    public Girl girl; public readonly string id, name; public string line = ""; float until; public Talker(string id, string name) { this.id = id; this.name = name; }
    public string Now { get { return Time.time < until ? line : null; } }
    /// loud = also as a normal subtitle for someone standing around.
    public void Say(string l, string emote = null, bool loud = true) { line = l; until = Time.time + 2.2f + l.Length * .055f; if (girl) { if (loud) girl.Say(l); if (emote != null) girl.Emote(emote); } else if (loud) Sfx.Play("talk"); }
    public void Any(string emote, params string[] l) { Say(l[Random.Range(0, l.Length)], emote); }
    public void Any(bool loud, string emote, params string[] l) { Say(l[Random.Range(0, l.Length)], emote, loud); }
    public Vector3 Head { get { return girl ? girl.transform.position + Vector3.up * 1.62f : Vector3.zero; } }
}

/// Chasing light bulbs around a rectangle: two meshes whose glow alternates.
public class Marquee : MonoBehaviour
{
    readonly Material[] m = new Material[2]; Color col; float next; bool flip;
    public static Marquee Rect(Transform p, Vector3 c, float w, float h, float step, float r, Color col)
    {
        var g = Kit.Node(p, c, "marquee"); var q = g.AddComponent<Marquee>(); q.col = col; var b = new[] { new Art.MB(), new Art.MB() }; int nx = Mathf.RoundToInt(w / step), ny = Mathf.RoundToInt(h / step), k = 0;
        for (int i = 0; i < nx; i++) Bulb(b[k++ % 2], new Vector3(-w / 2 + w * i / nx, h / 2, 0), r); for (int i = 0; i < ny; i++) Bulb(b[k++ % 2], new Vector3(w / 2, h / 2 - h * i / ny, 0), r);
        for (int i = 0; i < nx; i++) Bulb(b[k++ % 2], new Vector3(w / 2 - w * i / nx, -h / 2, 0), r); for (int i = 0; i < ny; i++) Bulb(b[k++ % 2], new Vector3(-w / 2, -h / 2 + h * i / ny, 0), r);
        q.Finish(b); return q;
    }
    public static Marquee Ring(Transform p, Vector3 c, float R, int n, float r, Color col) { var g = Kit.Node(p, c, "marquee"); var q = g.AddComponent<Marquee>(); q.col = col; var b = new[] { new Art.MB(), new Art.MB() }; for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n; Bulb(b[i % 2], new Vector3(Mathf.Sin(a) * R, Mathf.Cos(a) * R, 0), r); } q.Finish(b); return q; }
    void Finish(Art.MB[] b) { for (int i = 0; i < 2; i++) { m[i] = Kit.NewMat(col * .4f, .4f, 0, col * 1.8f, 0); Kit.MeshObj(transform, b[i].Build(), m[i], Vector3.zero); } }
    // six-sided dome facing +Z
    static void Bulb(Art.MB b, Vector3 c, float r) { for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3, d = a + Mathf.PI / 3; b.Poly(c + new Vector3(0, 0, r), c + new Vector3(-Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0), c + new Vector3(-Mathf.Sin(d) * r, Mathf.Cos(d) * r, 0)); } }
    void Update() { if (Time.time < next) return; next = Time.time + .38f; flip = !flip; for (int i = 0; i < 2; i++) m[i].SetColor("_Emission", col * (flip == (i == 0) ? 2f : .25f)); }
}
