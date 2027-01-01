using System;
using System.Collections.Generic;
using UnityEngine;

/// Building kit for houses, blocks of flats and huts (version 13): walls with real openings, windows with depth, tiled roofs with waves, balconies.
/// Everything of one house is collected in a few meshes (Bag). Pieces marked "small" are only drawn up to 110 m; the walls, openings, roofs and railings stay, so that a house still reads as a house from far away.
public static partial class Casario
{
    // ---------- what things are painted with ----------
    /// A material and, for the shared plaster and roof tiles, the colour that goes into the vertices.
    public struct Ink { public Material m; public Color32 c; public bool own; }
    static Material cal, telha;
    static Material Reb(string tex, float scale, float gain, float bump, float smooth, float sat, bool uv) { var m = new Material(Kit.Sh("Reboco")) { name = "reboco " + tex }; m.mainTexture = Resources.Load<Texture2D>("Tex/" + tex + "_d"); m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Tex/" + tex + "_n")); m.SetTexture("_Arm", Resources.Load<Texture2D>("Tex/" + tex + "_arm")); m.SetFloat("_Scale", scale); m.SetFloat("_Gain", gain); m.SetFloat("_Bump", bump); m.SetFloat("_Smooth", smooth); m.SetFloat("_Sat", sat); m.SetFloat("_Uv", uv ? 1 : 0); return m; }
    public static Material CalMat { get { if (!cal) cal = Reb("painted_plaster_wall", 3, 2.3f, 1.2f, .55f, .05f, false); return cal; } }
    public static Material TelhaMat { get { if (!telha) telha = Reb("clay_roof_tiles_02", 2.2f, 2.1f, 1, .8f, .55f, true); return telha; } }
    /// Painted plaster in any colour.
    public static Ink Cal(string hex) { return new Ink { m = CalMat, c = Kit.Hex(hex), own = true }; }
    public static Ink Cal(Color c) { return new Ink { m = CalMat, c = c, own = true }; }
    /// Roof tiles in any colour.
    public static Ink Telha(string hex) { return new Ink { m = TelhaMat, c = Kit.Hex(hex), own = true }; }
    public static Ink Flat(string hex, float s = .15f, float m = 0) { return new Ink { m = Buildings.M(hex, s, m) }; }
    public static Ink Of(Material m) { return new Ink { m = m }; }
    /// The old bright colours after thirty summers: paler, a little dirty, pink turned into brick or cream.
    public static Color Old(string hex, float sat = .8f, float val = .95f)
    {
        float h, s, v; Color.RGBToHSV(Kit.Hex(hex), out h, out s, out v); if (h > .82f || h < .035f) h = s < .34f ? .085f : .045f; else if (h > .70f) { h = .58f; s *= .7f; } s = Mathf.Min(s, .72f) * sat; if (v > .55f) v *= val; else { s *= 1.25f; v = Mathf.Lerp(v, .42f, .4f); } return Color.HSVToRGB(h, s, v);
    }
    public static readonly string[] Tiles = { "d98a62", "c87650", "b9684a", "e09a70", "a8644a", "9a7460", "cf8055" };

    // ---------- one house = one bag ----------
    public class Bag
    {
        public readonly Transform n; public float top = 3, floor; readonly Dictionary<(Material, bool), MB> all = new Dictionary<(Material, bool), MB>(); public Bag(Transform n) { this.n = n; }
        public MB Of(Material m, bool small) { MB b; if (!all.TryGetValue((m, small), out b)) all[(m, small)] = b = new MB(); return b; }
        public void Vert(MB b, Vector3 p, Vector3 nn, Ink k, float ao, Vector2? uv = null) { b.v.Add(p); b.n.Add(nn); b.uv.Add(uv ?? new Vector2(p.y - floor, top - p.y)); byte a = (byte)(Mathf.Clamp01(ao) * 255); b.c.Add(k.own ? new Color32(k.c.r, k.c.g, k.c.b, a) : new Color32(a, 0, 0, 255)); }
        /// Four corners in order around the face; seen from the side of nn.
        public void Quad(Ink k, Vector3 a, Vector3 c, Vector3 d, Vector3 e, Vector3 nn, float lo = 1, float hi = 1, bool small = false)
        {
            var b = Of(k.m, small); int q = b.v.Count; Vert(b, a, nn, k, lo); Vert(b, c, nn, k, lo); Vert(b, d, nn, k, hi); Vert(b, e, nn, k, hi); var x = Vector3.Cross(c - a, d - a); if (x.sqrMagnitude < 1e-9f) x = Vector3.Cross(d - a, e - a); if (Vector3.Dot(x, nn) >= 0) b.t.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 }); else b.t.AddRange(new[] { q, q + 2, q + 1, q, q + 3, q + 2 });
        }
        public void Tri(Ink k, Vector3 a, Vector3 c, Vector3 d, Vector3 nn, float ao = 1, bool small = false) { var b = Of(k.m, small); int q = b.v.Count; Vert(b, a, nn, k, ao); Vert(b, c, nn, k, ao); Vert(b, d, nn, k, ao); if (Vector3.Dot(Vector3.Cross(c - a, d - a), nn) >= 0) b.t.AddRange(new[] { q, q + 1, q + 2 }); else b.t.AddRange(new[] { q, q + 2, q + 1 }); }
        /// Box in the axes of the house. lo = shade at the foot.
        public void Box(Ink k, float x0, float x1, float y0, float y1, float z0, float z1, float lo = 1, bool small = false, bool under = false)
        {
            Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); } Quad(k, P(x0, y0, z0), P(x1, y0, z0), P(x1, y1, z0), P(x0, y1, z0), Vector3.back, lo, 1, small); Quad(k, P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), Vector3.forward, lo, 1, small); Quad(k, P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0), Vector3.left, lo, 1, small); Quad(k, P(x1, y0, z0), P(x1, y0, z1), P(x1, y1, z1), P(x1, y1, z0), Vector3.right, lo, 1, small); Quad(k, P(x0, y1, z0), P(x1, y1, z0), P(x1, y1, z1), P(x0, y1, z1), Vector3.up, 1, 1, small); if (under) Quad(k, P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1), Vector3.down, .55f, .55f, small);
        }
        public void Flush() { foreach (var k in all) if (k.Value.v.Count > 0) Kit.MeshObj(n, k.Value.Mesh(), k.Key.Item1, Vector3.zero, null, null, k.Key.Item2 ? "detail" : "casario"); all.Clear(); }
        public void Solid(float x0, float x1, float y0, float y1, float z0, float z1) { var c = Kit.Node(n, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), "parede").AddComponent<BoxCollider>(); c.size = new Vector3(x1 - x0, y1 - y0, z1 - z0); }
    }

    // ---------- one wall with its openings ----------
    /// Wall seen from outside: u runs from left to right, d = distance in front of the wall (negative = into it).
    public class Wall
    {
        public Bag b; public Vector3 o, u, n; public float len; public System.Random r; readonly List<Vector4> holes = new List<Vector4>();
        public Vector3 P(float a, float y, float d) { return o + u * a + Vector3.up * y + n * d; }
        public float R(float a, float c) { return a + (c - a) * (float)r.NextDouble(); }
        /// Box in front of (or inside) the wall, without its back.
        public void Bar(Ink k, float u0, float u1, float y0, float y1, float d0, float d1, float lo = 1, float hi = 1, bool small = false, bool ends = true)
        {
            b.Quad(k, P(u0, y0, d1), P(u1, y0, d1), P(u1, y1, d1), P(u0, y1, d1), n, lo, hi, small); b.Quad(k, P(u0, y0, d0), P(u0, y0, d1), P(u0, y1, d1), P(u0, y1, d0), -u, lo * .85f, hi, small); b.Quad(k, P(u1, y0, d0), P(u1, y0, d1), P(u1, y1, d1), P(u1, y1, d0), u, lo * .85f, hi, small); if (!ends) return; b.Quad(k, P(u0, y1, d0), P(u1, y1, d0), P(u1, y1, d1), P(u0, y1, d1), Vector3.up, hi, hi, small); b.Quad(k, P(u0, y0, d0), P(u1, y0, d0), P(u1, y0, d1), P(u0, y0, d1), Vector3.down, lo * .6f, lo * .6f, small);
        }
        public void Plate(Ink k, float u0, float u1, float y0, float y1, float d, float lo = 1, float hi = 1, bool small = false) { b.Quad(k, P(u0, y0, d), P(u1, y0, d), P(u1, y1, d), P(u0, y1, d), n, lo, hi, small); }
        /// Opening with its reveal.
        public void Hole(Ink k, float u0, float u1, float y0, float y1, float dep)
        {
            holes.Add(new Vector4(u0, u1, y0, y1)); dep += .03f; b.Quad(k, P(u0, y0, 0), P(u0, y0, -dep), P(u0, y1, -dep), P(u0, y1, 0), u, .7f, .6f); b.Quad(k, P(u1, y0, 0), P(u1, y0, -dep), P(u1, y1, -dep), P(u1, y1, 0), -u, .7f, .6f); b.Quad(k, P(u0, y1, 0), P(u1, y1, 0), P(u1, y1, -dep), P(u0, y1, -dep), Vector3.down, .5f, .5f); b.Quad(k, P(u0, y0, 0), P(u1, y0, 0), P(u1, y0, -dep), P(u0, y0, -dep), Vector3.up, .9f, .7f);
        }
        /// The wall itself, around all openings made so far. base1: the lowest part up to this height in another colour.
        public void Skin(Ink k, float y0, float y1, float eave = .5f, float base1 = 0, Ink? low = null)
        {
            var U = new List<float> { 0, len }; var Y = new List<float> { y0, y1 }; void In(List<float> l, float x, float a, float c) { if (x > a + .02f && x < c - .02f && !l.Exists(q => Mathf.Abs(q - x) < .015f)) l.Add(x); }
            foreach (var h in holes) { In(U, h.x, 0, len); In(U, h.y, 0, len); In(Y, h.z, y0, y1); In(Y, h.w, y0, y1); } In(Y, y0 + .35f, y0, y1); In(Y, y1 - eave, y0, y1); if (base1 > 0) In(Y, base1, y0, y1); U.Sort(); Y.Sort();
            for (int j = 0; j + 1 < Y.Count; j++) for (int i = 0; i + 1 < U.Count; )
                { float ym = (Y[j] + Y[j + 1]) / 2; bool Open(int q) { float um = (U[q] + U[q + 1]) / 2; foreach (var h in holes) if (um > h.x && um < h.y && ym > h.z && ym < h.w) return true; return false; } if (Open(i)) { i++; continue; } int e = i + 1; while (e + 1 < U.Count && !Open(e)) e++; b.Quad(ym < base1 && low.HasValue ? low.Value : k, P(U[i], Y[j], 0), P(U[e], Y[j], 0), P(U[e], Y[j + 1], 0), P(U[i], Y[j + 1], 0), n, j == 0 ? .72f : 1, j == Y.Count - 2 && eave > 0 ? .62f : 1); i = e; }
        }

        // ---------- windows ----------
        static readonly string[] Pano = { "d9d0bc", "c8b892", "b8c4c8", "d6c8a0", "c2ccb8", "e2dccc" };
        void Glass(float u0, float u1, float y0, float y1, float d) { u0 -= .015f; u1 += .015f; y0 -= .015f; y1 += .015f; if (r.Next(100) < 55) { var g = new Ink { m = Town.WinMat }; var m = b.Of(g.m, false); int q = m.v.Count; b.Quad(g, P(u0, y0, d), P(u1, y0, d), P(u1, y1, d), P(u0, y1, d), n, 1, .55f); byte c1 = (byte)r.Next(250), c2 = (byte)r.Next(250); for (int i = q; i < m.v.Count; i++) { var c = m.c[i]; c.g = c1; c.b = c2; m.c[i] = c; } } else Plate(Flat("35464f", .88f, .1f), u0, u1, y0, y1, d, 1, .5f); }
        /// style 0 sash with two leaves, 1 the same with open slatted shutters, 2 aluminium slider with a roller blind, 3 small tilting vent of a bathroom, 4 closed wooden shutters.
        public void Window(Ink wall, Ink frame, float cu, float y, float w, float h, int style, bool grille = false, float dep = .14f, bool trim = true, bool air = false)
        {
            float l = cu - w / 2, q = cu + w / 2, t = y + h; Hole(wall, l, q, y, t, dep); if (trim) { Bar(frame, l - .09f, l, y - .02f, t + .09f, 0, .028f, .9f, 1, false, false); Bar(frame, q, q + .09f, y - .02f, t + .09f, 0, .028f, .9f, 1, false, false); Bar(frame, l, q, t, t + .09f, 0, .028f); } Bar(frame, l - .13f, q + .13f, y - .07f, y, -.02f, .085f); Glass(l, q, y, t, -dep);
            var alu = style == 2 ? Flat("a9aeb0", .5f, .5f) : frame; float a = -dep, c = -dep + .035f, s = .045f;
            if (style == 3) { int m = Mathf.Max(2, Mathf.RoundToInt(h / .2f)); for (int i = 0; i <= m; i++) Bar(alu, l, q, y + (h - .03f) * i / m, y + (h - .03f) * i / m + .03f, a, c, 1, 1, false, false); return; }
            Bar(alu, l, l + s, y, t, a, c, 1, 1, false, false); Bar(alu, q - s, q, y, t, a, c, 1, 1, false, false); Bar(alu, cu - .03f, cu + .03f, y, t, a, c + .012f, 1, 1, false, false); Bar(alu, l + s, q - s, t - s, t, a, c, 1, 1, false, false); if (style != 2) Bar(alu, l + s, q - s, y + h * .68f, y + h * .68f + .03f, a, c, 1, 1, false, false);
            if (style == 2) { float dn = R(0, 1) < .4f ? h * R(.15f, .75f) : .1f; Bar(Flat("c9c2ae", .3f), l + .02f, q - .02f, t - dn, t, a, c + .02f, .85f, .6f); for (float yy = t - dn + .09f; yy < t - .05f; yy += .1f) Plate(Flat("8f897a", .2f), l + .02f, q - .02f, yy, yy + .012f, c + .024f, 1, 1, true); }
            else if (style != 4 && r.Next(3) > 0) { var cu2 = Flat(Pano[r.Next(6)], .1f); float cw = w * R(.16f, .34f); foreach (int e in new[] { 0, 1 }) for (int i = 0; i < 3; i++) { float u0 = e == 0 ? l + s + cw * i / 3 : q - s - cw * (i + 1) / 3; Plate(cu2, u0, u0 + cw / 3, y + .04f, t - .04f, a + .012f + (i % 2) * .008f, i % 2 == 0 ? .75f : 1, i % 2 == 0 ? .6f : .8f, true); } }
            if (style == 1 || style == 4)
            {
                float sw = w / 2; foreach (int e in new[] { -1, 1 }) { float u0 = style == 4 ? (e < 0 ? l : cu) : e < 0 ? l - sw - .1f : q + .1f, u1 = u0 + sw, d0 = style == 4 ? -.05f : 0, d1 = d0 + .045f; Bar(frame, u0 + .01f, u0 + .06f, y, t, d0, d1); Bar(frame, u1 - .06f, u1 - .01f, y, t, d0, d1); foreach (float k in new[] { 0, .47f, .95f }) Bar(frame, u0 + .06f, u1 - .06f, y + h * k, y + h * k + .06f, d0, d1); Plate(frame, u0 + .06f, u1 - .06f, y, t, d0 + .010f, .55f, .55f); int m = Mathf.RoundToInt(h / .1f); for (int i = 0; i < m; i++) { float y0 = y + .06f + (h - .1f) * i / m; b.Quad(frame, P(u0 + .06f, y0, d1 - .006f), P(u1 - .06f, y0, d1 - .006f), P(u1 - .06f, y0 + h / m * .8f, d0 + .016f), P(u0 + .06f, y0 + h / m * .8f, d0 + .016f), n, 1, .7f, true); } }
            }
            if (grille) { var ir = Flat("3b4144", .35f, .4f); int m = Mathf.Max(4, Mathf.RoundToInt(w / .16f)); for (int i = 0; i <= m; i++) { float gu = Mathf.Lerp(l + .02f, q - .02f, i / (float)m); Bar(ir, gu - .009f, gu + .009f, y, t, .02f, .038f, 1, 1, true, false); } foreach (float k in new[] { .08f, .5f, .92f }) Bar(ir, l, q, y + h * k - .01f, y + h * k + .01f, .02f, .044f, 1, 1, true, false); }
            if (air) { float ay = y + .02f, au = q - .38f; var ac = Flat("cfcabb", .3f); Bar(ac, au - .33f, au + .33f, ay, ay + .42f, -dep, .30f, .8f); for (int i = 0; i < 5; i++) Plate(Flat("6f6d64", .2f), au - .28f, au + .28f, ay + .06f + i * .065f, ay + .085f + i * .065f, .306f, 1, 1, true); Bar(Flat("6f6d64", .3f), au - .3f, au + .3f, ay - .05f, ay - .005f, .04f, .28f, 1, 1, true); }
        }
        /// Door set back in the wall. kind 0 wood with a light above, 1 iron and glass, 2 balcony door of glass.
        public void Door(Ink wall, Ink frame, float cu, float y, float w, float h, int kind, string col, float dep = .16f)
        {
            float l = cu - w / 2, q = cu + w / 2, t = y + h; Hole(wall, l, q, y, t, dep); Bar(frame, l - .1f, l, y, t + .1f, 0, .03f, .85f, 1, false, false); Bar(frame, q, q + .1f, y, t + .1f, 0, .03f, .85f, 1, false, false); Bar(frame, l, q, t, t + .1f, 0, .03f);
            if (kind == 2) { Glass(l, q, y, t, -dep); foreach (float e in new[] { l, cu - .025f, q - .05f }) Bar(frame, e, e + .05f, y, t, -dep, -dep + .04f, 1, 1, false, false); Bar(frame, l, q, y + .5f, y + .55f, -dep, -dep + .035f, 1, 1, false, false); Bar(frame, l, q, y, y + .08f, -dep, -dep + .035f); return; }
            var k = Flat(col, .3f); if (kind == 1) { var ir = Flat(col, .4f, .3f); Glass(l, q, y, t, -dep); Bar(ir, l, q, y, y + .75f, -dep, -dep + .03f, .8f); for (int i = 0; i <= 6; i++) { float e = Mathf.Lerp(l, q - .03f, i / 6f); Bar(ir, e, e + .03f, y + .75f, t, -dep, -dep + .03f, 1, 1, i > 0 && i < 6 && i != 3, false); } foreach (float e in new[] { .75f, 1.45f, h - .04f }) Bar(ir, l, q, y + e, y + e + .04f, -dep, -dep + .036f); return; }
            Plate(k, l - .012f, q + .012f, y, t - .32f, -dep + .01f, .8f, .8f); Plate(Flat("35464f", .88f, .1f), l, q, t - .32f, t, -dep + .006f, 1, .6f); Bar(k, l, q, t - .34f, t - .29f, -dep, -dep + .05f); foreach (float yy in new[] { .12f, .98f }) foreach (int s in new[] { -1, 1 }) { float c = cu + s * w * .24f; Bar(k, c - w * .17f, c + w * .17f, y + yy, y + yy + .72f, -dep + .01f, -dep + .035f, 1, .9f); } Bar(Flat("a8893c", .6f, .7f), q - .13f, q - .09f, y + .95f, y + 1.1f, -dep + .01f, -dep + .07f, 1, 1, true);
        }
        /// Steel garage door: ribs, a small door in it, a lintel.
        public void Garage(Ink wall, Ink frame, float cu, float y, float w, float h, string col, bool open = false)
        {
            float l = cu - w / 2, q = cu + w / 2; Hole(wall, l, q, y, y + h, .18f); var k = Flat(col, .4f, .25f); Plate(k, l - .012f, q + .012f, y, y + h, -.15f, .6f, .8f); int m = Mathf.RoundToInt(w / .17f); for (int i = 0; i < m; i++) { float e = l + w * (i + .25f) / m; Bar(k, e, e + w / m * .5f, y + .05f, y + h - .05f, -.15f, -.12f, .7f, 1, false, false); } foreach (float yy in new[] { .02f, h * .5f, h - .09f }) Bar(k, l, q, y + yy, y + yy + .07f, -.15f, -.105f); Bar(frame, l - .1f, q + .1f, y + h, y + h + .16f, 0, .05f);
        }
        /// kind 0 masonry, 1 iron bars, 2 half and half, 3 pierced blocks. A pot and washing sometimes.
        public void Balcony(Ink slab, Ink wall, float u0, float u1, float y, float deep, int kind, bool wash = false)
        {
            Bar(slab, u0 - .04f, u1 + .04f, y - .14f, y + .02f, 0, deep + .04f, .75f); var ir = Flat("4a4f50", .35f, .4f); float h = .98f;
            void Rail(Vector3 a, Vector3 c, Vector3 nn) { float L = (c - a).magnitude; var d = (c - a) / L; void Post(float s0, float s1, float y0, float y1, float th, Ink k, bool sm = false) { Vector3 e0 = a + d * s0, e1 = a + d * s1, up0 = Vector3.up * y0, up1 = Vector3.up * y1, t2 = nn * th; b.Quad(k, e0 + up0, e1 + up0, e1 + up1, e0 + up1, nn, 1, 1, sm); b.Quad(k, e0 + up0 - t2, e1 + up0 - t2, e1 + up1 - t2, e0 + up1 - t2, -nn, .7f, .85f, sm); if (!sm) b.Quad(k, e0 + up1, e1 + up1, e1 + up1 - t2, e0 + up1 - t2, Vector3.up, 1, 1, sm); if (!sm && s1 - s0 < .3f) { b.Quad(k, e0 + up0, e0 + up0 - t2, e0 + up1 - t2, e0 + up1, -d); b.Quad(k, e1 + up0, e1 + up0 - t2, e1 + up1 - t2, e1 + up1, d); } }
                float solid = kind == 0 ? h - .06f : kind == 2 ? .5f : 0; if (solid > 0) Post(0, L, .02f, solid, .07f, wall); if (kind == 3) { int m = Mathf.Max(2, Mathf.RoundToInt(L / .22f)); for (int i = 0; i <= m; i++) Post(Mathf.Max(0, L * i / m - .035f), Mathf.Min(L, L * i / m + .035f), .02f, h - .06f, .07f, slab); foreach (float yy in new[] { .30f, .58f }) Post(0, L, yy, yy + .06f, .06f, slab); } else if (kind != 0) { int m = Mathf.Max(2, Mathf.RoundToInt(L / .13f)); for (int i = 0; i <= m; i++) { float e = L * i / m; Post(Mathf.Max(0, e - .009f), Mathf.Min(L, e + .009f), solid, h, .016f, ir, i % 7 != 0 && i != m); } }
                Post(0, L, h - .06f, h, kind == 0 || kind == 3 ? .1f : .045f, kind == 0 || kind == 3 ? slab : ir); }
            Vector3 A = P(u0, y, deep), C = P(u1, y, deep); Rail(A, C, n); Rail(P(u0, y, 0), A, -u); Rail(C, P(u1, y, 0), u);
            if (wash) { float e = u0 + .15f; while (e < u1 - .5f) { float w = R(.32f, .55f); var k = Flat(new[] { "e8e4d8", "8fa8b8", "c8a86a", "b0523a", "5f7f6a", "d8d2c0", "39485c" }[r.Next(7)], .05f); float dn = R(.45f, .85f); b.Quad(k, P(e, y + h - dn, deep + .022f), P(e + w, y + h - dn, deep + .022f), P(e + w, y + h - .012f, deep + .008f), P(e, y + h - .012f, deep + .008f), n, .8f, 1, true); e += w + R(.05f, .3f); } }
        }
        /// Pierced concrete blocks that let air into a stairwell or a laundry: a dark opening behind a grid.
        public void Cobogo(Ink wall, Ink k, float u0, float u1, float y0, float y1, float cell = .28f) { Hole(wall, u0, u1, y0, y1, .2f); Plate(Flat("2b2925", .1f), u0 - .015f, u1 + .015f, y0 - .015f, y1 + .015f, -.19f, .8f, .5f); int m = Mathf.Max(2, Mathf.RoundToInt((u1 - u0) / cell)), q = Mathf.Max(2, Mathf.RoundToInt((y1 - y0) / cell)); for (int i = 0; i <= m; i++) { float e = Mathf.Lerp(u0, u1 - .05f, i / (float)m); Bar(k, e, e + .05f, y0, y1, -.12f, -.02f, .9f, .9f, false, false); } for (int j = 0; j <= q; j++) { float e = Mathf.Lerp(y0, y1 - .05f, j / (float)q); Bar(k, u0, u1, e, e + .05f, -.12f, -.026f); } }
        /// Rain pipe with brackets.
        public void Pipe(float cu, float y0, float y1, string col = "8f8b80") { var k = Flat(col, .3f); Bar(k, cu - .05f, cu + .05f, y0, y1, .02f, .12f, .85f, 1, false, false); for (float y = y0 + .9f; y < y1; y += 2.4f) Bar(k, cu - .08f, cu + .08f, y, y + .04f, 0, .135f, 1, 1, true); }
    }
    /// The four walls of a box of a house: 0 front (looks along -z), 1 right, 2 back, 3 left.
    public static Wall[] Walls(Bag b, float x0, float x1, float z0, float z1, System.Random r)
    {
        return new[] { new Wall { b = b, r = r, o = new Vector3(x0, 0, z0), u = Vector3.right, n = Vector3.back, len = x1 - x0 }, new Wall { b = b, r = r, o = new Vector3(x1, 0, z0), u = Vector3.forward, n = Vector3.right, len = z1 - z0 }, new Wall { b = b, r = r, o = new Vector3(x1, 0, z1), u = Vector3.left, n = Vector3.forward, len = x1 - x0 }, new Wall { b = b, r = r, o = new Vector3(x0, 0, z1), u = Vector3.back, n = Vector3.left, len = z1 - z0 } };
    }

    // ---------- roofs ----------
    /// One slope: eave from a to c, going up to the ridge height along 'inn' (horizontal, unit). cutA / cutC = how fast the sides run together (1 = hip, 0 = straight, -1 = valley).
    static void Slope(Bag b, Ink k, Vector3 a, Vector3 c, Vector3 inn, float run, float rise, float cutA, float cutC, float wave, bool fine)
    {
        float L = (c - a).magnitude; var d = (c - a) / L; var nn = (Vector3.up * run - inn * rise).normalized; var up = inn * run + Vector3.up * rise; float sl = up.magnitude; var m = b.Of(k.m, false); int N = fine ? Mathf.Max(4, Mathf.RoundToInt(L / .115f)) : Mathf.Max(1, Mathf.RoundToInt(L / 2.5f)); float ox = Mathf.Abs(Vector3.Dot(b.n.position, Vector3.one)) % 3;
        float T(float s) { float t = 1; if (cutA > 0) t = Mathf.Min(t, s / (run * cutA)); if (cutC > 0) t = Mathf.Min(t, (L - s) / (run * cutC)); return Mathf.Max(0, t); }
        void V(float s, float t, float h, float sh) { b.Vert(m, a + d * s + up * t + nn * h, (nn + d * (sh)).normalized, k, Mathf.Lerp(.62f, 1, h / Mathf.Max(wave, .001f)), new Vector2(ox + s, t * sl)); }
        var S = new List<float>(); for (int i = 0; i <= N; i++) S.Add(L * i / N); foreach (float q in new[] { cutA > 0 ? run * cutA : -1, cutC > 0 ? L - run * cutC : -1 }) if (q > .01f && q < L - .01f && !S.Exists(x => Mathf.Abs(x - q) < .02f)) S.Add(q); S.Sort(); bool flip = Vector3.Dot(Vector3.Cross(d, up), nn) < 0;
        for (int i = 0; i + 1 < S.Count; i++) { float s0 = S[i], s1 = S[i + 1], t0 = T(s0), t1 = T(s1); if (t0 < .001f && t1 < .001f) continue; int o = i % 4; float h0 = fine ? (o == 0 ? 0 : o == 2 ? 1 : .7f) * wave : 0, h1 = fine ? (o == 3 ? 0 : o == 1 ? 1 : .7f) * wave : 0, g0 = fine ? (o == 0 ? 0 : o == 1 ? -.7f : o == 2 ? 0 : .7f) : 0, g1 = fine ? (o == 0 ? -.7f : o == 1 ? 0 : o == 2 ? .7f : 0) : 0; int q = m.v.Count; V(s0, 0, h0, g0); V(s1, 0, h1, g1); V(s1, t1, h1, g1); V(s0, t0, h0, g0); m.t.AddRange(flip ? new[] { q, q + 2, q + 1, q, q + 3, q + 2 } : new[] { q, q + 1, q + 2, q, q + 2, q + 3 }); }
    }
    /// Half-round tiles along a ridge or a hip.
    static void Ridge(Bag b, Ink k, Vector3 a, Vector3 c, float r = .12f) { var d = (c - a).normalized; var s = Vector3.Cross(Vector3.up, d).normalized; var u = Vector3.Cross(d, s); var m = b.Of(k.m, false); float L = (c - a).magnitude; int q = m.v.Count; for (int i = 0; i < 5; i++) { float t = i * Mathf.PI / 4; var o = s * Mathf.Cos(t) + u * Mathf.Sin(t); foreach (var p in new[] { a, c }) b.Vert(m, p + o * r, o, k, .92f, new Vector2(i * .09f, p == a ? 0 : L)); } for (int i = 0; i < 4; i++) { int e = q + i * 2; bool f = Vector3.Dot(Vector3.Cross(m.v[e + 1] - m.v[e], m.v[e + 2] - m.v[e]), m.n[e]) < 0; m.t.AddRange(f ? new[] { e, e + 2, e + 1, e + 1, e + 2, e + 3 } : new[] { e, e + 1, e + 2, e + 1, e + 3, e + 2 }); } }
    /// Roof over a rectangle whose walls end at y. kind 0 gable with the ridge along x, 1 gable along z, 2 hipped. Returns the ridge height.
    public static float Roof(Bag b, Ink k, Ink wall, float x0, float x1, float z0, float z1, float y, float pitch, int kind, float ov = .5f, bool fine = true, bool gutter = true)
    {
        float X0 = x0 - ov, X1 = x1 + ov, Z0 = z0 - ov, Z1 = z1 + ov, w = X1 - X0, d = Z1 - Z0; bool alongX = kind == 0 || kind == 2 && w >= d; float run = (alongX ? d : w) / 2, rise = run * pitch, y0 = y - ov * pitch * .55f, cut = kind == 2 ? 1 : 0, wv = fine ? .05f : 0; var wood = Flat("6a4a32", .15f); Vector3 A = new Vector3(X0, y0, Z0), B = new Vector3(X1, y0, Z0), C = new Vector3(X1, y0, Z1), D = new Vector3(X0, y0, Z1); var th = Vector3.up * .11f; float yr = y0 + rise; var cap = new Ink { m = k.m, own = true, c = Color32.Lerp(k.c, new Color32(120, 70, 50, 255), .35f) };
        if (kind == 2 || alongX) { Slope(b, k, A + th, B + th, Vector3.forward, run, rise, cut, cut, wv, fine); Slope(b, k, D + th, C + th, Vector3.back, run, rise, cut, cut, wv, fine); }
        if (kind == 2 || !alongX) { Slope(b, k, A + th, D + th, Vector3.right, run, rise, cut, cut, wv, fine); Slope(b, k, B + th, C + th, Vector3.left, run, rise, cut, cut, wv, fine); }
        // board under the edge, gutter, underside
        void Edge(Vector3 a, Vector3 c, Vector3 nn, bool gut) { b.Quad(wood, a - Vector3.up * .05f, c - Vector3.up * .05f, c + th, a + th, nn, .9f, 1); if (gut) { var g = Flat("8b8f92", .4f, .4f); Vector3 o = nn * .11f, h = Vector3.up * .10f; b.Quad(g, a + o - Vector3.up * .02f, c + o - Vector3.up * .02f, c + o + h, a + o + h, nn, .85f, 1); b.Quad(g, a - Vector3.up * .02f, c - Vector3.up * .02f, c + o - Vector3.up * .02f, a + o - Vector3.up * .02f, Vector3.down, .6f, .6f); } }
        var und = Flat("b9ab92", .1f); if (kind == 2) { Edge(A, B, Vector3.back, gutter); Edge(D, C, Vector3.forward, gutter); Edge(A, D, Vector3.left, false); Edge(B, C, Vector3.right, false); b.Quad(und, A, B, C, D, Vector3.down, .55f, .55f); }
        else
        {
            var e = alongX ? Vector3.right : Vector3.forward; Vector3 r0 = alongX ? new Vector3(X0, yr, (Z0 + Z1) / 2) : new Vector3((X0 + X1) / 2, yr, Z0), r1 = alongX ? new Vector3(X1, yr, (Z0 + Z1) / 2) : new Vector3((X0 + X1) / 2, yr, Z1); Vector3 p = alongX ? D : B; // eave corners at the r0 end: A and p
            if (alongX) { Edge(A, B, Vector3.back, gutter); Edge(D, C, Vector3.forward, gutter); b.Quad(und, A, B, r1, r0, new Vector3(0, -1, -pitch).normalized, .5f, .4f); b.Quad(und, D, C, r1, r0, new Vector3(0, -1, pitch).normalized, .5f, .4f); } else { Edge(A, D, Vector3.left, gutter); Edge(B, C, Vector3.right, gutter); b.Quad(und, A, D, r1, r0, new Vector3(-pitch, -1, 0).normalized, .5f, .4f); b.Quad(und, B, C, r1, r0, new Vector3(pitch, -1, 0).normalized, .5f, .4f); }
            foreach (var q in new[] { (A, r0, p, -e), alongX ? (B, r1, C, e) : (D, r1, C, e) }) { b.Quad(wood, q.Item1 - th * .4f, q.Item2 - th * .4f, q.Item2 + th, q.Item1 + th, q.Item4); b.Quad(wood, q.Item3 - th * .4f, q.Item2 - th * .4f, q.Item2 + th, q.Item3 + th, q.Item4); }
            // walls of the gables, up to just under the slope
            float gy = yr - .02f, half = (alongX ? z1 - z0 : x1 - x0) / 2, ys = gy - half * pitch, os = b.top; b.top = gy; foreach (int s in new[] { 0, 1 }) { var nn = s == 0 ? -e : e; Vector3 g0 = alongX ? new Vector3(s == 0 ? x0 : x1, 0, z0) : new Vector3(x0, 0, s == 0 ? z0 : z1), g1 = alongX ? new Vector3(s == 0 ? x0 : x1, 0, z1) : new Vector3(x1, 0, s == 0 ? z0 : z1), gm = (g0 + g1) / 2 + Vector3.up * gy; if (ys > y + .01f) b.Quad(wall, g0 + Vector3.up * y, g1 + Vector3.up * y, g1 + Vector3.up * ys, g0 + Vector3.up * ys, nn, .9f, .8f); b.Tri(wall, g0 + Vector3.up * Mathf.Max(ys, y), g1 + Vector3.up * Mathf.Max(ys, y), gm, nn, .85f); var v0 = (g0 + g1) / 2 + nn * .03f + Vector3.up * (Mathf.Max(ys, y) + (gy - Mathf.Max(ys, y)) * .30f); var side = (g1 - g0).normalized; if (gy - ys > .9f) { b.Quad(wood, v0 - side * .26f, v0 + side * .26f, v0 + side * .26f + Vector3.up * .4f, v0 - side * .26f + Vector3.up * .4f, nn); for (int i = 0; i < 3; i++) b.Quad(und, v0 - side * .22f + nn * .012f + Vector3.up * (.05f + i * .11f), v0 + side * .22f + nn * .012f + Vector3.up * (.05f + i * .11f), v0 + side * .22f + nn * .012f + Vector3.up * (.11f + i * .11f), v0 - side * .22f + nn * .012f + Vector3.up * (.11f + i * .11f), nn, 1, 1, true); } } b.top = os;
        }
        var lift = Vector3.up * (.055f + wv * .6f); if (kind == 2) { Vector3 r0, r1; if (alongX) { r0 = new Vector3(X0 + run, yr, (Z0 + Z1) / 2); r1 = new Vector3(X1 - run, yr, (Z0 + Z1) / 2); } else { r0 = new Vector3((X0 + X1) / 2, yr, Z0 + run); r1 = new Vector3((X0 + X1) / 2, yr, Z1 - run); } Ridge(b, cap, A + lift, r0 + lift); Ridge(b, cap, (alongX ? D : B) + lift, r0 + lift); Ridge(b, cap, (alongX ? B : D) + lift, r1 + lift); Ridge(b, cap, C + lift, r1 + lift); if ((r1 - r0).magnitude > 1.1f) Ridge(b, cap, r0 + lift, r1 + lift, .13f); }
        else Ridge(b, cap, alongX ? new Vector3(X0, yr, (Z0 + Z1) / 2) + lift : new Vector3((X0 + X1) / 2, yr, Z0) + lift, alongX ? new Vector3(X1, yr, (Z0 + Z1) / 2) + lift : new Vector3((X0 + X1) / 2, yr, Z1) + lift, .13f);
        return yr;
    }
    /// Lean-to: one slope from the wall at (z1, y1) down to (z0, y0), for porches and sheds. Tiles or corrugated sheet.
    public static void LeanTo(Bag b, Ink k, float x0, float x1, float z0, float z1, float y0, float y1, bool fine = true)
    {
        var th = Vector3.up * .08f; Vector3 A = new Vector3(x0, y0, z0), B = new Vector3(x1, y0, z0), C = new Vector3(x1, y1, z1), D = new Vector3(x0, y1, z1); if (k.own) Slope(b, k, A + th, B + th, Vector3.forward, z1 - z0, y1 - y0, 0, 0, fine ? .05f : 0, fine); else b.Quad(k, A + th, B + th, C + th, D + th, new Vector3(0, z1 - z0, y0 - y1).normalized); var wood = Flat("6a4a32", .15f); b.Quad(wood, A - th * .5f, B - th * .5f, B + th, A + th, Vector3.back); b.Quad(Flat("b9ab92", .1f), A, B, C, D, new Vector3(0, y0 - y1 - 1, z1 - z0).normalized, .55f, .5f); b.Quad(wood, A - th * .5f, D - th * .5f, D + th, A + th, Vector3.left); b.Quad(wood, B - th * .5f, C - th * .5f, C + th, B + th, Vector3.right);
    }
}
