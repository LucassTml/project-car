using System;
using System.Collections.Generic;
using UnityEngine;

/// Life for the places outside the Vila (version 10): shared pieces (fences, cattle, stands, billboards, flats with roofs) used by FillBeach, FillCentro and FillRoads, and the horizon.
/// Areas made with Extra(...) are decoration: at the lowest quality they are switched off completely, colliders included.
public static partial class Fill
{
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }
    static GameObject Bx(Transform p, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool c = false) { return Buildings.Bx(p, x0, x1, y0, y1, z0, z1, m, c); }
    static float R(float a, float b) { return Town.R(a, b); }
    static Transform N(Transform p, Vector3 at, float yaw, string name = "node") { return Kit.Node(p, at, name, new Vector3(0, yaw, 0)).transform; }
    static Transform N(Transform p, float x, float z, float yaw, string name = "node") { return Bits.N(p, x, z, yaw, name); }
    static readonly string[] Wall = { "f7e08a", "a9d6e5", "f4c28a", "e8a0a0", "f4efe2", "b7dba0", "d9b8e8", "ffd0a8" }, Band = { "1a6f9a", "8c3b2a", "2f8f83", "b5532f", "28527a", "6a3f80", "3f6f3a", "8c3b2a" };

    public static void Plan() { BeachPlan(); CentroPlan(); RoadPlan(); Horizon(); Patio.Plan(); Vida.Plan(); Beiras.Plan(); }
    static Region.Area Extra(string id, float x, float z, float r, float show, float low = -1) { var a = Region.New(id, x, z, r, show); a.low = low; return a; }

    // ---------- pieces ----------
    /// Barbed wire or plank fence that follows the ground. pts = x,z pairs.
    static void Wire(Transform st, params float[] p)
    {
        var post = M("6e5438"); var wire = M("6a6d70", .3f, .5f); for (int i = 0; i + 3 < p.Length; i += 2)
        {
            Vector2 a = new Vector2(p[i], p[i + 1]), b = new Vector2(p[i + 2], p[i + 3]); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 4)); Vector3 last = Vector3.zero; for (int k = 0; k <= n; k++)
            {
                var q = Vector2.Lerp(a, b, k / (float)n); var P = Land.P(q.x, q.y); if (Roads.All.Exists(r => { float d; r.Nearest(P, out d); return r.id != "autodromo" && d < r.half + .6f; })) { last = Vector3.zero; continue; }
                Kit.Box(st, P + Vector3.up * .55f, new Vector3(.12f, 1.4f, .12f), post, false, new Vector3(R(-4, 4), R(0, 90), R(-4, 4))); if (last != Vector3.zero) { foreach (float y in new[] { .4f, .75f, 1.1f }) { var o = Kit.Box(st, (P + last) / 2 + Vector3.up * y, new Vector3(.02f, .02f, (P - last).magnitude), wire, false); o.transform.rotation = Quaternion.LookRotation(P - last); } var c = Kit.Node(st, (P + last) / 2 + Vector3.up * .6f, "cerca").AddComponent<BoxCollider>(); c.size = new Vector3(.12f, 1.2f, (P - last).magnitude); c.transform.rotation = Quaternion.LookRotation(P - last); } last = P;
            }
        }
    }
    static void Cow(Transform st, float x, float z, float yaw) { if (Land.RoadDist(x, z) < 6) return; var g = Deco.Put(R(0, 1) < .6f ? "cow2" : "cow", st, Land.P(x, z, -.03f), yaw, R(.88f, 1.08f)); g.name = "boi"; var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, .8f, 0); c.size = new Vector3(.7f, 1.5f, 1.9f); }
    static void Herd(Transform st, float x, float z, float r, int n) { for (int i = 0; i < n; i++) { float a = i * 2.4f + R(-.3f, .3f), d = r * Mathf.Sqrt((i + .5f) / n); Cow(st, x + Mathf.Cos(a) * d, z + Mathf.Sin(a) * d, R(0, 360)); } }
    static void Bale(Transform st, float x, float z, float yaw) { var hay = Kit.Pbr("curly_teddy_natural", 1.1f, Kit.Hex("d9b36a") * 1.15f, .1f, 1.8f, .25f); Kit.Cyl(st, Land.P(x, z, .58f), .62f, 1.15f, hay, new Vector3(0, yaw, 90), true, 14); }
    /// Two posts and a panel, readable from the car. Lit from above at night by nothing: it is the countryside.
    static void Billboard(Transform st, Vector3 at, float yaw, string title, string sub, string bg, string fg, float w = 6.4f)
    {
        var n = N(st, at, yaw, "outdoor"); var wood = M("5b4632", .1f); foreach (float x in new[] { -w * .34f, w * .34f }) { Bx(n, x - .11f, x + .11f, -1, 5.3f, .06f, .28f, wood, true); Kit.Box(n, new Vector3(x, 1.4f, .95f), new Vector3(.12f, 3.4f, .12f), wood, false, new Vector3(28, 0, 0)); }
        Bx(n, -w / 2 - .12f, w / 2 + .12f, 2.28f, 5.22f, 0, .05f, M("a39a86", .2f)); for (float bx = -w / 2 + .5f; bx < w / 2; bx += 1.1f) Bx(n, bx - .04f, bx + .04f, 2.28f, 5.22f, .05f, .1f, wood); Bx(n, -w / 2, w / 2, 2.4f, 5.1f, -.03f, 0, M(bg, .25f)); Bx(n, -w / 2, w / 2, 2.4f, 2.62f, -.045f, -.03f, M(fg, .25f)); Kit.Text(n, new Vector3(0, 4.2f, -.05f), title, Mathf.Min(.78f, w * 1.3f / title.Length), Kit.Hex(fg)); Kit.Text(n, new Vector3(0, 3.2f, -.05f), sub, Mathf.Min(.42f, w * 1.45f / sub.Length), Kit.Hex(fg)); Bx(n, -w / 2, w / 2, 2.1f, 2.16f, -.5f, .1f, wood);
    }
    /// Stand with a tin or straw roof and crates of fruit, no walls. Somebody may sell there.
    static Transform Stand(Region.Area a, Vector3 at, float yaw, string name, string sub, string col, params string[] fruit)
    {
        var n = Bits.Hut(a, at + Vector3.up * .06f, yaw, 4.8f, 3.2f, name, sub, col, false); for (int i = 0; i < 6; i++) { var c = new Vector3(-2 + i * .8f, 1.14f, -1.28f); string f = fruit[i % fruit.Length]; for (int k = 0; k < 7; k++) Kit.Ball(n, c + new Vector3((k % 3 - 1) * .17f + (k > 5 ? .09f : 0), .09f + (k > 5 ? .13f : 0), (k / 3 - .8f) * .17f), Vector3.one * .19f, M(f, .35f)); }
        foreach (float x in new[] { -1.8f, -.9f, 1.3f }) Deco.Prop("wooden_crate_01", n, new Vector3(x, 0, -2.1f), R(-15, 15)); for (int i = 0; i < 5; i++) Kit.Ball(n, new Vector3(1.9f + i % 2 * .42f, .13f + i / 4 * .3f, -2.1f - i / 2 % 2 * .42f), new Vector3(.4f, .34f, .34f), M("3f7a2f", .45f)); return n;
    }
    static void Pots(Transform st, Vector3 a, Vector3 b, int n) { for (int i = 0; i < n; i++) Buildings.Pot(st, Vector3.Lerp(a, b, n < 2 ? 0 : i / (n - 1f)), R(.9f, 1.2f), i % 2 == 0 ? "e8447c" : null); }
    static void Bike(Transform st, Vector3 at, float yaw, string col)
    {
        var n = N(st, at, yaw, "bicicleta"); var f = M(col, .5f, .2f); var k = M("1d1d20", .3f); foreach (float z in new[] { -.52f, .52f }) { Kit.Torus(n, new Vector3(0, .34f, z), .31f, .022f, k, new Vector3(0, 0, 90)); Kit.Cyl(n, new Vector3(0, .34f, z), .03f, .1f, M("aeb6bc", .6f, .6f), new Vector3(0, 0, 90), false, 6); } Vector3 r = new Vector3(0, .34f, -.52f), b = new Vector3(0, .3f, -.06f), s = new Vector3(0, .82f, -.2f), h = new Vector3(0, .86f, .36f), w = new Vector3(0, .34f, .52f);
        Kit.Pipe(n, new[] { r, b, h, w }, .018f, f, 5); Kit.Pipe(n, new[] { r, s, b }, .016f, f, 5); Kit.Pipe(n, new[] { s, h, h + Vector3.up * .14f }, .018f, f, 5); Kit.Box(n, s + Vector3.up * .03f, new Vector3(.12f, .05f, .24f), k, false); Kit.Pipe(n, new[] { new Vector3(-.26f, 1.02f, .28f), new Vector3(0, 1, .36f), new Vector3(.26f, 1.02f, .28f) }, .014f, k, 5);
    }
    static void BikeRack(Transform st, Vector3 at, float yaw, int n) { var q = N(st, at, yaw, "bicicletario"); var s = M("aeb6bc", .6f, .7f); string[] c = { "d8342c", "2f7fd0", "f2b81e", "2f8f83", "e8447c" }; for (int i = 0; i <= n; i++) Kit.Pipe(q, new[] { new Vector3(i * .6f, 0, -.3f), new Vector3(i * .6f, .7f, -.3f), new Vector3(i * .6f, .7f, .3f), new Vector3(i * .6f, 0, .3f) }, .02f, s, 5); for (int i = 0; i < n; i++) if (i != 1) Bike(q, new Vector3(i * .6f + .3f, 0, R(-.05f, .05f)), R(-3, 3), c[i % 5]); }
    /// What stands on flat roofs: tanks, dishes, aerials, washing. y = roof level.
    static void Roof(Transform n, float w, float d, float y, int id)
    {
        Buildings.Tank(n, new Vector3(-w * .3f, y, d * .2f), .8f); if (id % 2 == 0) Buildings.Tank(n, new Vector3(-w * .3f + 1.9f, y, d * .2f), .8f); var s = M("8b8f92", .4f, .5f); float x = w * .28f; Kit.Cyl(n, new Vector3(x, y + 1.7f, d * .8f), .03f, 3.4f, s, null, false, 6); for (int i = 0; i < 5; i++) Kit.Box(n, new Vector3(x, y + 2.3f + i * .22f, d * .8f), new Vector3(1.2f - i * .14f, .025f, .025f), s, false);
        if (id % 3 != 1) { foreach (float z in new[] { d * .3f, d * .65f }) Bx(n, x - .03f, x + .03f, y, y + 1.8f, z - .03f, z + .03f, s); Bx(n, x - .01f, x + .01f, y + 1.7f, y + 1.72f, d * .3f, d * .65f, s); for (float z = d * .3f + .3f; z < d * .65f - .4f; z += .62f) Bx(n, x - .012f, x + .012f, y + 1.7f - R(.6f, 1.1f), y + 1.7f, z, z + R(.4f, .55f), M(Town.Pick("f4f4f0", "e85a6b", "4aa3d8", "f6d04a", "77c37a", "f4f4f0"))); }
    }
    /// Air conditioners, clothes and plants on the balconies of a block of flats that already stands (front at z = 0).
    static void Lived(Transform n, float w, float d, int floors, int id)
    {
        int bays = Mathf.Max(2, Mathf.RoundToInt(w / 3)); float bw = w / bays, hw = w / 2; var ac = M("dfe0dc", .3f); var fan = M("6f757a", .3f); for (int f = 1; f < floors; f++) for (int i = 0; i < bays; i++) { float cx = -hw + bw * (i + .5f), y = .2f + f * 3; bool bal = i % 2 == (f % 2 == 0 ? 0 : 1) || bays < 3; if (bal) { if (R(0, 1) < .45f) { for (int k = 0; k < 3; k++) Bx(n, cx - .9f + k * .55f, cx - .5f + k * .55f, y + .25f, y + .9f, -.985f, -.965f, M(Town.Pick("f4f4f0", "e85a6b", "4aa3d8", "f6d04a", "77c37a"))); } else if (R(0, 1) < .6f) Buildings.Pot(n, new Vector3(cx + .8f, y + .1f, -.6f), .8f, "e8447c"); } else if (R(0, 1) < .55f) { Bx(n, cx - .4f, cx + .4f, y + .28f, y + .8f, -.36f, 0, ac); Kit.Cyl(n, new Vector3(cx - .1f, y + .54f, -.37f), .2f, .02f, fan, new Vector3(90, 0, 0), false, 12); } }
        Roof(n, w, d, .38f + floors * 3, id);
    }
    /// Iron stairs on the back or side of a block, one flight per floor.
    static void FireStairs(Transform st, Vector3 at, float yaw, int floors)
    {
        var n = N(st, at, yaw, "escada"); var m = M("3a4046", .35f, .5f); for (int f = 1; f < floors; f++) { float y = .2f + f * 3; Bx(n, -1.8f, 1.8f, y - .06f, y, -1.15f, 0, m); foreach (float yy in new[] { .5f, .98f }) Bx(n, -1.8f, 1.8f, y + yy, y + yy + .035f, -1.15f, -1.12f, m); foreach (float x in new[] { -1.78f, -.6f, .6f, 1.75f }) Bx(n, x, x + .035f, y, y + 1, -1.15f, -1.12f, m); float s = f % 2 == 0 ? 1 : -1; var o = Kit.Box(n, new Vector3(0, y - 1.5f, -.85f), new Vector3(4.15f, .05f, .5f), m, false, new Vector3(0, 0, s * 46)); for (int k = 0; k < 9; k++) Bx(n, -1.35f + k * .3f, -1.05f + k * .3f, s > 0 ? y - 2.86f + k * .33f : y - .2f - k * .33f, s > 0 ? y - 2.83f + k * .33f : y - .17f - k * .33f, -1.1f, -.6f, m); foreach (float x in new[] { -1.7f, 1.7f }) Bx(n, x - .04f, x + .04f, y - 3, y, -1.13f, -1.05f, m); }
    }
    static void Flat(Transform st, float x, float z, float yaw, float w, float d, int floors, int col, string shop = null, string sub = null) { var n = Bits.Flats(st, x, z, yaw, w, d, floors, Wall[col % 8], Band[(col + 2) % 8]); Lived(n, w, d, floors, col); if (shop != null) { var g = M("27343c", .88f, .1f); foreach (float e in new[] { -w * .25f, w * .25f }) Bx(n, e - w * .2f, e + w * .2f, .2f, 2.55f, -.063f, 0, g); Buildings.Sign(n, -w * .45f, w * .45f, 2.62f, 3.22f, -.08f, shop, Band[col % 8], "fff6df", sub); Buildings.Awning(n, -w * .45f, w * .45f, 2.6f, 1.1f, Band[col % 8], "f6f0e2"); } }
    /// House on sloping ground: a plinth of stone fills what is missing on the low side.
    static Transform HillHouse(Transform st, float x, float z, float yaw, float w, float d, int floors, int col, int roof)
    {
        float hi = -99, lo = 99; var q = Quaternion.Euler(0, yaw, 0); for (float u = -1; u < 1.1f; u += .5f) for (float v = 0; v < 1.1f; v += .25f) { var p = new Vector3(x, 0, z) + q * new Vector3(u * w / 2, 0, v * (d + .6f)); float y = Land.Y(p.x, p.z); hi = Mathf.Max(hi, y); lo = Mathf.Min(lo, y); } if (hi - lo > 3.2f) return null; float b = hi - .05f; var up = Kit.Node(st, new Vector3(0, b, 0), "up").transform; var n = Buildings.House(up, x, z, yaw, w, d, floors, Wall[col % 8], Band[col % 8], roof);
        if (hi - lo > .15f) { Bx(n, -w / 2 - .3f, w / 2 + .3f, lo - hi - .3f, -.02f, -.9f, d + .5f, Kit.Pbr("concrete_wall_006", 2.2f, Kit.Hex("d9d4c6") * 1.2f, .7f), true); for (int i = 0; i < 6 && i * .3f < hi - lo; i++) Bx(n, -1, 1, -.3f - i * .3f, -.02f - i * .3f, -1.25f - i * .35f, -.9f - i * .35f, Buildings.Concrete, true); } return n;
    }
}
