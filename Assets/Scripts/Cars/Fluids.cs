using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// The liquids of a car at one glance: a see-through bottle of coolant and one of brake fluid in the engine bay with the level inside. Looking at one of them (or at the tank cap) lists everything the car carries.
public partial class Car
{
    public FluidPots pots; Zone fuelZone; string fluidS = ""; float fluidT;
    static string Bar_(float v, string col) { int n = Mathf.Clamp(Mathf.RoundToInt(v * 8), 0, 8); return "<color=#" + col + ">" + new string('▮', n) + "</color>"; }
    static string Word_(float v, float low) { return v > 1.15f ? "<color=#ff8080>demais</color>" : v >= .85f ? "<color=#a8ffb0>cheio</color>" : v < .04f ? "<color=#ff8080>vazio</color>" : v < low ? "<color=#ffc27a>baixo</color>" : v < .6f ? "<color=#fff0a8>pela metade</color>" : "<color=#a8ffb0>bom</color>"; }
    /// One line per liquid: name, amount, bar, a clear word.
    public string FluidList()
    {
        if (fluidS != "" && Time.unscaledTime < fluidT) return fluidS; fluidT = Time.unscaledTime + .2f; var b = new StringBuilder("<color=#e2dcc8>Líquidos: " + def.name.Split('"')[0].Trim() + "</color>"); var m = motor;
        if (!m) b.Append("\nÓleo e água: sem motor"); else { float o = m.oil / Mathf.Max(.1f, m.spec.oilCap); b.Append("\nÓleo  ").Append(m.oil.ToString("F1")).Append(" de ").Append(m.spec.oilCap.ToString("F1")).Append(" L  ").Append(Word_(o, .75f)); if (m.oil > .1f) b.Append(", ").Append(m.OilWord); b.Append("  ").Append(Bar_(o, "e0a93a")); if (m.spec.water) { float w = m.coolant / Mathf.Max(.1f, m.spec.coolCap); b.Append("\nÁgua do radiador  ").Append(m.coolant.ToString("F1")).Append(" de ").Append(m.spec.coolCap.ToString("F1")).Append(" L  ").Append(Word_(Mathf.Min(1, w), .7f)).Append("  ").Append(Bar_(w, "ff7fb5")); } else b.Append("\nÁgua: não usa, esfria com o vento"); }
        b.Append("\nFluido de freio  ").Append((brakeFluid * 100).ToString("F0")).Append("%  ").Append(Word_(brakeFluid, .6f)).Append("  ").Append(Bar_(brakeFluid, "ffe07a")); float f = fuel / Mathf.Max(1, tankCap); b.Append("\nTanque  ").Append(fuel.ToString("F1")).Append(" de ").Append(tankCap.ToString("F0")).Append(" L de ").Append(fuelType).Append("  ").Append(Word_(f, .15f)).Append("  ").Append(Bar_(f, "9fe0c0")); return fluidS = b.ToString();
    }
    /// The bottle in the hand runs into the engine, the radiator or the brake bottle.
    public Zone FuelZone { get { return fuelZone; } } public void RefillFrom(Player p, float dt) { Refill(p, dt); }
    void Refill(Player p, float dt)
    {
        var f = p.held as FluidItem; if (!f || !BayOpen || f is WashKit) return; fluidT = 0; if (f.type == "brake") { brakeFluid = Mathf.Min(1, brakeFluid + dt * .3f); f.litres = Mathf.Max(0, f.litres - dt * .15f); if (brakeFluid < 1 && f.litres > 0) p.PourInto(FillPoint(f.type)); return; }
        if (!motor) return; var r = motor.Pour(f, dt); if (r != null) { if (Time.frameCount % 60 == 0) Game.I.Say(r); } else p.PourInto(FillPoint(f.type));
    }
}

/// Builds the bottles when somebody stands at the open bay, keeps the levels, tells the story that they were looked at.
public class FluidPots : MonoBehaviour
{
    Car c; Transform root; readonly Reservoir[] pot = new Reservoir[2]; float t, look; bool told, asked; public Reservoir Water { get { return pot[0]; } } public Reservoir Brake { get { return pot[1]; } }
    public static void On(Car c) { var f = c.gameObject.AddComponent<FluidPots>(); f.c = c; c.pots = f; f.t = Random.value; }
    static string Key(CarDef d) { return d.id; }
    /// Where the bottles stand (car space, foot of the bottle), found by Find() in the test "potes12" for every vehicle as it leaves the factory: coolant x y z, brake fluid x y z.
    static readonly Dictionary<string, float[]> Table = new Dictionary<string, float[]> {
        { "gol", new[] { 0.578f, 0.6f, 0.879f, -0.613f, 0.639f, 1.158f } }, { "fusca", new[] { -0.302f, 0.554f, -1.628f, -0.302f, 0.554f, -1.628f } }, { "opala", new[] { 0.649f, 0.629f, 0.82f, -0.684f, 0.66f, 0.81f } }, { "chevette", new[] { 0.568f, 0.592f, 0.819f, -0.603f, 0.664f, 0.809f } },
        { "uno", new[] { 0.579f, 0.528f, 0.978f, -0.614f, 0.649f, 1.142f } }, { "miata", new[] { 0.447f, 0.589f, 0.679f, -0.478f, 0.622f, 0.669f } }, { "m3", new[] { 0.591f, 0.546f, 0.834f, -0.548f, 0.62f, 0.824f } }, { "supra", new[] { 0.532f, 0.594f, 0.739f, -0.496f, 0.629f, 0.729f } },
        { "voyage", new[] { 0.578f, 0.6f, 1.004f, -0.613f, 0.639f, 1.283f } }, { "parati", new[] { 0.578f, 0.6f, 1.014f, -0.613f, 0.639f, 1.293f } }, { "saveiro", new[] { 0.578f, 0.6f, 1.024f, -0.613f, 0.639f, 1.303f } }, { "corsa", new[] { 0.482f, 0.552f, 1.019f, -0.512f, 0.68f, 1.165f } },
        { "palio", new[] { 0.481f, 0.593f, 1.059f, -0.512f, 0.649f, 1.147f } }, { "strada", new[] { 0.481f, 0.592f, 1.399f, -0.511f, 0.689f, 1.487f } }, { "monza", new[] { 0.613f, 0.614f, 0.939f, -0.324f, 0.694f, 0.929f } }, { "escort", new[] { 0.593f, 0.608f, 0.969f, -0.549f, 0.655f, 1.178f } },
        { "santana", new[] { 0.623f, 0.589f, 1.039f, -0.658f, 0.672f, 1.297f } }, { "delrey", new[] { 0.614f, 0.618f, 0.919f, -0.649f, 0.667f, 1.2f } }, { "puma", new[] { -0.056f, 0.586f, -1.342f, -0.056f, 0.586f, -1.342f } }, { "civic", new[] { 0.59f, 0.547f, 1.119f, -0.547f, 0.646f, 1.226f } },
        { "c20", new[] { 0.734f, 0.617f, 1.14f, -0.769f, 0.848f, 1.13f } }, { "fiorino", new[] { 0.579f, 0.608f, 1.208f, -0.614f, 0.689f, 1.372f } }, { "maverick", new[] { 0.654f, 0.559f, 0.82f, -0.689f, 0.669f, 0.81f } }, { "charger", new[] { 0.694f, 0.566f, 0.92f, -0.729f, 0.676f, 0.91f } },
        { "etype", new[] { 0.478f, 0.599f, 0.58f, -0.508f, 0.67f, 0.57f } }, { "p911", new[] { -0.347f, 0.565f, -1.678f, -0.347f, 0.565f, -1.678f } }, { "r34", new[] { 0.637f, 0.572f, 0.82f, -0.672f, 0.643f, 0.81f } }, { "rx7", new[] { 0.366f, 0.497f, 1.329f, -0.393f, 0.556f, 0.849f } },
        { "m4", new[] { 0.66f, 0.566f, 0.999f, -0.608f, 0.681f, 0.989f } },
        { "kombi", new[] { -0.549f, 0.635f, -1.32f, -0.549f, 0.635f, -1.32f } }, { "brasilia", new[] { -0.446f, 0.585f, -1.575f, -0.446f, 0.585f, -1.575f } }, { "furgao", new[] { -0.549f, 0.635f, -1.32f, -0.549f, 0.635f, -1.32f } }, { "besta", new[] { -0.542f, 0.595f, -1.32f, -0.542f, 0.595f, -1.32f } },
        { "sprinter", new[] { -0.614f, 0.595f, -1.695f, -0.614f, 0.595f, -1.695f } }, { "cg", new[] { 0.215f, 0.382f, -0.032f, 0.208f, 1.076f, 0.285f } }, { "biz", new[] { 0.215f, 0.362f, -0.032f, 0.208f, 1.056f, 0.265f } }, { "xt", new[] { 0.215f, 0.417f, -0.032f, 0.178f, 1.133f, 0.319f } },
        { "cb", new[] { 0.237f, 0.383f, -0.028f, 0.208f, 1.106f, 0.305f } }, { "ninja", new[] { 0.329f, 0.368f, -0.022f, 0.183f, 0.882f, 0.364f } }, { "gt3", new[] { 0.35f, 0.632f, -1.347f, -0.35f, 0.632f, -1.347f } },
        { "kombipk", new[] { -0.549f, 0.635f, -1.32f, -0.549f, 0.635f, -1.32f } },
        //TABLE
    };
    public void Build(bool search = false)
    {
        if (root) { if (pot[1]) DestroyImmediate(pot[1].gameObject); DestroyImmediate(root.gameObject); pot[0] = pot[1] = null; } root = Kit.Node(c.Moto ? c.lean : c.transform, Vector3.zero, "potes").transform; float[] q; Vector3 w, b; bool water = c.motor ? c.motor.spec.water : PartDB.Engines[c.def.engine].water;
        if (!search && !c.Swapped && Table.TryGetValue(Key(c.def), out q)) { w = new Vector3(q[0], q[1], q[2]); b = new Vector3(q[3], q[4], q[5]); } else Find(c, water, out w, out b);
        if (water) pot[0] = Reservoir.Make(this, c, root, w, false); pot[1] = Reservoir.Make(this, c, root, b, true); if (c.Moto && c.body.steering) pot[1].transform.SetParent(c.body.steering, true); /* turns with the bars */ Levels();
    }
    void Levels() { if (pot[0]) pot[0].Level(c.motor ? c.motor.coolant / Mathf.Max(.1f, c.motor.spec.coolCap) : 0); if (pot[1]) pot[1].Level(c.brakeFluid); }
    void Update()
    {
        var p = Game.I ? Game.I.player : null; if (!p) return; var tg = p.target; bool mine = tg && !p.Driving && (tg == pot[0] || tg == pot[1] || tg == c.FuelZone); if (mine) { look += Time.deltaTime; if (look > .45f && !told) { told = true; StoryBus.Fire("fluids_seen:" + c.def.id, 1); } } else { look = 0; told = false; }
        if ((t -= Time.deltaTime) > 0) return; t = .25f; bool on = (p.transform.position - transform.position).sqrMagnitude < 64 && c.BayOpen; if (on && (!root || c.motor && c.motor.spec.water != (pot[0] != null))) Build(); if (!root) return; if (root.gameObject.activeSelf != on) Show(on); if (on) Levels();
    }
    /// Test and tools: bottles there at once.
    public void Now() { if (!root) Build(); Show(true); Levels(); t = 3; } void Show(bool on) { root.gameObject.SetActive(on); if (pot[1]) pot[1].gameObject.SetActive(on); }
    public static string Row(Car c) { Vector3 w, b; bool wa = c.motor && c.motor.spec.water; Find(c, wa, out w, out b); System.Func<float, string> F = x => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "f"; return "{ \"" + c.def.id + "\", new[] { " + string.Join(", ", F(w.x), F(w.y), F(w.z), F(b.x), F(b.y), F(b.z)) + " } },"; }

    // ---------------- looking for a place
    static readonly List<Bounds> wall = new List<Bounds>(); static readonly Vector3 WaterSize = new Vector3(.17f, .20f, .12f), BrakeSize = new Vector3(.10f, .13f, .10f);
    static Bounds In(Transform to, Transform t, Bounds b) { var o = new Bounds(to.InverseTransformPoint(t.TransformPoint(b.center)), Vector3.zero); for (int i = 0; i < 8; i++) o.Encapsulate(to.InverseTransformPoint(t.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))))); return o; }
    /// Free of parts and sheet metal, under the closed lid, and in plain sight of somebody who stands at the open bay.
    static void Find(Car c, bool water, out Vector3 w, out Vector3 b)
    {
        var d = c.def; var T = c.Moto ? c.lean : c.transform; wall.Clear(); Bounds eng = new Bounds(T.InverseTransformPoint(c.bay.position), Vector3.one * .2f); foreach (var a in new Assembly[] { c.motor, c }) if (a) foreach (var s in a.slots) { if (!s.part || !s.part.Vis) continue; string f = s.def.fam; if (f == "wheel" || f.StartsWith("shocks") || f.StartsWith("brakes") || f == "exhaust" || f == "chain") continue; foreach (var r in s.part.Vis.GetComponentsInChildren<MeshRenderer>()) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || r.GetComponent<TextMesh>()) continue; var q = In(T, r.transform, mf.sharedMesh.bounds); wall.Add(q); if (a == c.motor) eng.Encapsulate(q); } }
        if (c.motor) { var st = c.motor.GetComponentInChildren<Dipstick>(); if (st) wall.Add(new Bounds(T.InverseTransformPoint(st.transform.position), new Vector3(.09f, .14f, .09f))); }
        if (c.Moto) { var P = new List<Vector3>(); float my = -9; foreach (var q in c.body.model.pieces) if (q.part == "steer") foreach (var v in q.mesh.vertices) { var k = v + c.body.model.pivot[q.part]; if (k.x < .13f || k.x > .21f) continue; P.Add(k); my = Mathf.Max(my, k.y); } var sum = Vector3.zero; int n = 0; foreach (var k in P) if (k.y > my - .035f) { sum += k; n++; } b = n > 0 ? new Vector3(sum.x / n, my + .006f, sum.z / n) : new Vector3(.17f, d.hgt * .9f, d.wb * .25f); w = Side(c, eng); return; }
        b = Best(c, eng, BrakeSize, true, default(Bounds)); w = b; if (water) w = Best(c, eng, WaterSize, false, new Bounds(b + Vector3.up * BrakeSize.y / 2, BrakeSize + Vector3.one * .03f));
    }
    static Vector3 Side(Car c, Bounds e) { var ray = BodyRay.Of(c.def); Vector3 best = new Vector3(e.max.x + .06f, e.center.y, e.center.z); float bs = -9; foreach (float s in new[] { 1f, -1f }) for (int i = 0; i < 8; i++) for (int j = 0; j < 5; j++) { var p = new Vector3(s * (Mathf.Max(e.max.x, -e.min.x) + .05f), Mathf.Lerp(e.center.y, e.max.y + .12f, j / 4f), Mathf.Lerp(e.min.z - .08f, e.max.z + .08f, i / 7f)); var o = new Bounds(p + Vector3.up * .07f, new Vector3(.08f, .13f, .08f)); float v = 0; foreach (var w in wall) if (w.Intersects(o)) v -= 2; var eye = new Vector3(s * 1.1f, 1.45f, p.z); if (Free(ray, eye, o.center, null)) v += 5; v -= Mathf.Abs(p.z - e.center.z); if (v > bs) { bs = v; best = p; } } return best; }
    static bool Free(BodyRay ray, Vector3 eye, Vector3 at, string lid) { var to = at - eye; float l = to.magnitude, u; var r = new Ray(eye, to / l); foreach (var w in wall) if (w.IntersectRay(r, out u) && u < l - .04f) return false; var h = ray.Cast(eye, to, 3, x => x != lid); return !h.ok || (h.p - eye).magnitude > l - .04f; }
    struct Cand { public Vector3 p; public float s; }
    static Vector3 Best(Car c, Bounds eng, Vector3 size, bool brake, Bounds other)
    {
        var d = c.def; var ray = BodyRay.Of(d); string lid = d.rear ? "boot" : "hood"; bool end = c.body.endLid; float dir = d.rear ? -1 : 1, up = d.wr - .29f; Bounds L = new Bounds(); bool any = false; foreach (var q in c.body.model.pieces) if (q.part == lid && q.mat == "paint") { var k = q.mesh.bounds; k.center += c.body.model.pivot[q.part]; if (any) L.Encapsulate(k); else { L = k; any = true; } } if (!any || end) L = new Bounds(new Vector3(0, .6f, dir * (d.len / 2 - .55f)), new Vector3(d.wid * .72f, .5f, 1)); float da, db; if (end && CarDeck.Range(d.id, out da, out db)) L = new Bounds(new Vector3(0, .6f, (da + db) / 2), new Vector3(d.wid * .72f, .5f, Mathf.Abs(da - db)));
        bool lowEyes = d.id == "gt3" || d.id == "kombipk"; /* bed or wing in the way: one bends down behind them */ var eyes = new Vector3[3]; for (int i = 0; i < 3; i++) eyes[i] = lowEyes ? d.id == "kombipk" ? new Vector3((i - 1) * .3f, .78f, dir * (d.len / 2 + .8f)) : new Vector3((i - 1) * .35f, 1.02f, dir * (d.len / 2 + .5f)) : new Vector3((i - 1) * .55f, 1.58f + up, dir * (d.len / 2 + .18f)); var list = new List<Cand>(); int nx = 17, nz = 13; float roof = Mathf.Min(eng.max.y + .16f, 1.15f + up), low = Mathf.Max(.36f + up, eng.center.y - .05f);
        for (int x = 0; x < nx; x++) for (int z = 0; z < nz; z++)
        {
            float px = Mathf.Lerp(L.min.x + size.x / 2 + .02f, L.max.x - size.x / 2 - .02f, x / (nx - 1f)), pz = Mathf.Lerp(L.min.z + size.z / 2 + .02f, L.max.z - size.z / 2 - .02f, z / (nz - 1f)), top = end ? (d.kind == Kind.Van ? .80f : .83f) : 0; if (!end) { top = 9; for (int k = 0; k < 4; k++) { var h = ray.Top(px + (k % 2 == 0 ? -1 : 1) * size.x / 2, pz + (k < 2 ? -1 : 1) * size.z / 2, 3); if (!h.ok || h.part != lid) { top = 0; break; } top = Mathf.Min(top, h.p.y); } if (top <= 0) continue; }
            for (float y = Mathf.Min(top - .035f, roof + size.y) - size.y; y > low; y -= .04f) { var o = new Bounds(new Vector3(px, y + size.y / 2, pz), size + new Vector3(.02f, .01f, .02f)); if (brake == false && o.Intersects(other)) continue; bool hit = false; foreach (var w in wall) if (w.Intersects(o)) { hit = true; break; } if (hit) continue; float back = Mathf.Abs(pz - dir * d.len / 2), s = Mathf.Abs(px) * 3.2f + (brake ? back * 3 + (px < 0 ? 1.2f : 0) : back * 1.0f) - Mathf.Abs(y + size.y - eng.max.y) * 2.5f; list.Add(new Cand { p = new Vector3(px, y, pz), s = s }); }
        }
        list.Sort((a, q) => q.s.CompareTo(a.s)); Vector3 best = list.Count > 0 ? list[0].p : new Vector3(brake ? -.35f : .35f, eng.max.y, eng.center.z); float bs = -99; int tries = 0; foreach (var k in list) { if (tries++ > 260 || k.s + 9 < bs) break; float s = k.s; var ctr = k.p + Vector3.up * size.y * .62f; for (int i = 0; i < 3; i++) if (Free(ray, eyes[i], ctr, lid) && Free(ray, eyes[i], ctr + new Vector3(-size.x * .35f, 0, 0), lid) && Free(ray, eyes[i], ctr + new Vector3(size.x * .35f, 0, 0), lid)) s += 3; if (s > bs) { bs = s; best = k.p; } } return best;
    }
}

/// One bottle: a milky shell with ribs, marks and a screw cap; the liquid stands inside.
public class Reservoir : Interactable
{
    Car c; bool brake; Transform fill, cap; float h; static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>(); static Material shell; public Vector3 Mouth { get { return cap.position; } }
    /// A soft-edged box, wide at the shoulders, standing on y = 0.
    static Mesh Shape(float w, float h, float l, float neck)
    {
        string key = "pote" + w + "_" + h + "_" + l + "_" + neck; Mesh m; if (shapes.TryGetValue(key, out m) && m) return m; var V = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<int>(); const int N = 28; float[] y = { 0, 0, .06f, .5f, .78f, .92f, 1, 1 }, k = { 0, .86f, 1, 1, 1, .86f, neck, 0 };
        for (int i = 0; i < y.Length; i++) for (int j = 0; j <= N; j++) { float a = j * Mathf.PI * 2 / N, x = Mathf.Cos(a), z = Mathf.Sin(a), e = .42f; V.Add(new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e) * w / 2 * k[i], y[i] * h, Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), e) * l / 2 * k[i])); U.Add(new Vector2(j / (float)N, y[i])); }
        for (int i = 0; i < y.Length - 1; i++) for (int j = 0; j < N; j++) { int a = i * (N + 1) + j, b = a + N + 1; T.Add(a); T.Add(b); T.Add(a + 1); T.Add(a + 1); T.Add(b); T.Add(b + 1); } m = Kit.Make(V, T, U); m.name = key; return shapes[key] = m;
    }
    public static Reservoir Make(FluidPots f, Car c, Transform root, Vector3 at, bool brake)
    {
        bool sm = c.Moto; var g = Kit.Node(root, at, brake ? "pote_freio" : "pote_agua"); g.layer = 11; var r = g.AddComponent<Reservoir>(); r.c = c; r.brake = brake; var t = g.transform; float w = brake ? .085f : .155f, h = brake ? .085f : .150f, l = brake ? .080f : .105f; if (sm) { w = brake ? .055f : .06f; h = brake ? .042f : .10f; l = brake ? .045f : .055f; } r.h = h;
        if (!shell) { shell = new Material(Kit.Sh("Glass")) { color = new Color(.93f, .95f, .90f, .30f) }; shell.SetFloat("_Glossiness", .55f); } var dark = Kit.Mat(Kit.Hex("1d1e22"), .35f); var steel = Kit.Mat(Kit.Hex("70757e"), .5f, .7f);
        r.fill = Kit.MeshObj(t, Shape(w * .94f, h * .95f, l * .92f, .5f), PourFx.Mat(brake ? "brake" : "coolant"), new Vector3(0, .003f, 0), null, null, "liquido").transform; Kit.MeshObj(t, Shape(w, h, l, .5f), shell, Vector3.zero, null, null, "pote"); float cr = w * (brake ? .33f : .20f); Kit.Cyl(t, new Vector3(0, h + .004f, 0), cr * .86f, .014f, shell, null, false, 20);
        var cp = r.cap = Kit.Node(t, new Vector3(0, h + .014f, 0), "tampa").transform; Kit.Cyl(cp, Vector3.zero, cr, .017f, Kit.Mat(Kit.Hex(brake ? "f2c21e" : "2a5fb8"), .5f), null, false, 22); Kit.Cyl(cp, new Vector3(0, .010f, 0), cr * .82f, .005f, brake ? dark : Kit.Mat(Kit.Hex("f4f4f0"), .5f), null, false, 22);
        if (!sm) { foreach (float s in new[] { -1f, 1f }) foreach (float q in new[] { .30f, .82f }) { Kit.Box(t, new Vector3(0, h * q, s * (l / 2 + .0008f)), new Vector3(w * .42f, .0028f, .0016f), dark, false); } foreach (float s in new[] { -1f, 1f }) { Kit.Text(t, new Vector3(w * .33f, h * .82f, s * (l / 2 + .002f)), "MÁX", h * .085f, Kit.Hex("1d1e22"), new Vector3(0, s < 0 ? 0 : 180, 0)); Kit.Text(t, new Vector3(w * .33f * 1, h * .30f, s * (l / 2 + .002f)), "MÍN", h * .085f, Kit.Hex("1d1e22"), new Vector3(0, s < 0 ? 0 : 180, 0)); } }
        // a bracket to the side of the body, so that it does not float
        float o = Mathf.Sign(at.x == 0 ? 1 : at.x); Kit.Box(t, new Vector3(0, -.004f, 0), new Vector3(w * .9f, .006f, l * .8f), steel, false); if (!sm) { Kit.Box(t, new Vector3(o * (w / 2 + .055f), -.004f, 0), new Vector3(.13f, .005f, .034f), steel, false); Kit.Box(t, new Vector3(o * (w / 2 + .118f), -.05f, 0), new Vector3(.005f, .096f, .034f), steel, false); Kit.Pipe(t, brake ? new[] { new Vector3(0, .004f, dirOf(c) * -l * .3f), new Vector3(0, -.03f, dirOf(c) * -l * .8f), new Vector3(0, -.07f, dirOf(c) * -l * 1.3f) } : new[] { new Vector3(-o * w * .45f, h * .12f, 0), new Vector3(-o * (w * .5f + .035f), h * .06f, 0), new Vector3(-o * (w * .5f + .05f), -.05f, .02f) }, brake ? .005f : .008f, dark, 8); }
        foreach (var q in g.GetComponentsInChildren<Renderer>()) { q.gameObject.layer = 11; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } var bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = new Vector3(0, h / 2 + .008f, 0); bc.size = new Vector3(w + .015f, h + .045f, l + .015f); return r;
    }
    static float dirOf(Car c) { return c.def.rear ? -1 : 1; }
    public void Level(float v) { v = Mathf.Clamp(v, 0, 1.08f); bool on = v > .02f; if (fill.gameObject.activeSelf != on) fill.gameObject.SetActive(on); if (on) fill.localScale = new Vector3(1, Mathf.Max(.05f, v * .82f), 1); }
    public override float Range { get { return c.Moto ? 1.9f : 2.6f; } }
    public override string Prompt(Player p)
    {
        if (!c.BayOpen || c.Flipped || p.held && !(p.held is FluidItem) || p.held is WashKit) return null; var f = p.held as FluidItem; string head = brake ? "Reservatório do freio" : "Reservatório de água";
        if (f) { bool right = f.type == (brake ? "brake" : "coolant"); if (!right) return f.Big ? null : head + "\n<color=#ffc27a>Aqui só vai " + (brake ? "fluido de freio" : "aditivo de radiador") + "</color>"; return head + "\n" + c.FluidList() + "\n[segure E] colocar"; } return head + "\n" + c.FluidList();
    }
    public override void Use(Player p) { }
    public override void Hold(Player p, float dt) { var f = p.held as FluidItem; if (f && f.type == (brake ? "brake" : "coolant")) c.RefillFrom(p, dt); }
}
