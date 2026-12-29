using System;
using System.Collections.Generic;
using UnityEngine;

/// Small mesh builder. Quads and triangles are wound to face the hint direction.
public class MB
{
    public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>(); public readonly List<Color32> c = new List<Color32>();
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        var N = Vector3.Cross(b - a, c - a); if (N.sqrMagnitude < 1e-10f) N = Vector3.Cross(c - a, d - a); N.Normalize(); bool f = Vector3.Dot(N, hint) < 0; if (f) N = -N; int k = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud); for (int i = 0; i < 4; i++) n.Add(N);
        t.AddRange(f ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
    }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint) { Quad(a, b, c, d, hint, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
    {
        var N = Vector3.Cross(b - a, c - a).normalized; bool f = Vector3.Dot(N, hint) < 0; if (f) N = -N; int k = v.Count; v.Add(a); v.Add(b); v.Add(c); uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.up); for (int i = 0; i < 3; i++) n.Add(N);
        t.AddRange(f ? new[] { k, k + 2, k + 1 } : new[] { k, k + 1, k + 2 });
    }
    public Mesh Mesh() { var m = Kit.Make(v, t, uv, n); if (c.Count == v.Count && c.Count > 0) m.SetColors(c); return m; }
}

/// The outdoor world: ground, road loop, street furniture, nature. Buildings live in Buildings*.cs.
public static partial class Town
{
    public static readonly List<Vector3> Potholes = new List<Vector3>();          // each about .6 m radius
    public static readonly List<Light> StreetLights = new List<Light>();          // max 14, disabled at start
    public static readonly List<float> Lombadas = new List<float>();              // path distances of the speed bumps
    public static Material LampMat, Road; static Material win; /* windows with their own hours, shader BR/Window */ public static Material WinMat { get { if (!win) win = new Material(Kit.Sh("Window")) { name = "janela_acesa" }; return win; } } public static Vector3 JunkyardCounter;
    public static readonly Dictionary<Material, float> Planar = new Dictionary<Material, float>(); // materials whose UVs are projected from world space when merged (metres per repeat)

    static System.Random rng = new System.Random(7); public static void Seed(int s) { rng = new System.Random(s); }
    public static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    public static T Pick<T>(params T[] a) { return a[rng.Next(a.Length)]; }

    public static void Build(Transform root)
    {
        rng = new System.Random(7); Potholes.Clear(); StreetLights.Clear(); Lombadas.Clear(); Planar.Clear(); occupied.Clear(); isFlat.Clear();
        LampMat = Kit.NewMat(Kit.Hex("f3e3bb"), .4f, 0, Color.black, 0);
        Buildings.Init(); MakePath(); Roads.Define(); Region.Reset();
        Transform ground = Kit.Node(root, Vector3.zero, "TownGround").transform, st = Kit.Node(root, Vector3.zero, "TownStatic").transform, dyn = Kit.Node(root, Vector3.zero, "TownDynamic").transform;
        Occupy(-12, 12, 4, 26); Booth.Reserve(); Occupy(31, 65, -33, -4); Occupy(84, 116, -34, -4); Occupy(12, 28, 4, 21); Occupy(150, 210, 62, 78); Occupy(207, 245, 170, 196);
        Ground(ground); Streets(ground, st); Vida.Lots.Clear(); Buildings.All(st, dyn); Vida.Yards(st, true); Furniture(st); Morro(st); TrackRoad(ground, st); Roads.Build(ground, st); Nature(st); Region.Build(root, ground, st);
        foreach (var r in ground.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Merge(st, 64); dyn.gameObject.AddComponent<TownView>();
        People(dyn); Traffic.SpawnAll(dyn); Dog.Spawn(dyn, new Vector3(5.4f, 0, 6.2f)); SelfTest.Do["dogsit"] = () => Dog.I.Command("senta"); SelfTest.Do["doglie"] = () => Dog.I.Command("deita"); SelfTest.Do["dogpaw"] = () => Dog.I.Command("pata"); SelfTest.Do["dogcome"] = () => Dog.I.Command("vem"); SelfTest.Do["dogpanel"] = () => Game.I.Open(new DogPanel());
    }

    // ---------- merging: one mesh per material and grid cell (true draw-call reduction, colliders stay) ----------
    struct Src { public Color32[] c; public Vector3[] v, n; public Vector2[] uv; public int[] t; }
    /// Number of the shop in whose room this stands (furniture, things on the walls), or -1. Such things are only drawn from close by, like the goods: walls hide them anyway.
    static int Inside(Renderer r, List<(Matrix4x4 m, Vector3 s, int i)> shops)
    {
        if (shops.Count == 0) return -1; var b = r.bounds; foreach (var q in shops) { var c = q.m.MultiplyPoint3x4(b.center); if (c.x < -q.s.x || c.x > q.s.x || c.z < .4f || c.z > q.s.y || c.y > 3.4f || c.y < .16f) continue; var e = q.m.MultiplyVector(b.extents); float ex = Mathf.Abs(e.x), ez = Mathf.Abs(e.z); if (c.x - ex > -q.s.x - .1f && c.x + ex < q.s.x + .1f && c.z - ez > .3f && c.z + ez < q.s.y + .05f) return q.i; }
        return -1;
    }
    static float Big(Renderer r) { var b = r.bounds.size; return Mathf.Max(b.x, Mathf.Max(b.y, b.z)); }
    static Material flat; static readonly Dictionary<Material, bool> isFlat = new Dictionary<Material, bool>();
    /// Plain BR/Lit colours can share one material (colour goes into the vertices).
    static bool Flat(Material m) { bool b; if (isFlat.TryGetValue(m, out b)) return b; b = m != LampMat && m.shader.name == "BR/Lit" && !m.mainTexture && m.GetColor("_Emission").maxColorComponent < .001f && m.GetFloat("_Cull") > 1.5f && m.name != "skylight"; return isFlat[m] = b; }
    /// Self-test "mapcost" only: which shapes the merged triangles come from.
    static readonly bool Count = Environment.CommandLine.Contains("mapcost"); public static readonly Dictionary<string, Vector2Int> Heavy = new Dictionary<string, Vector2Int>();
    public static void Merge(Transform root, float cell) { foreach (var _ in MergeSteps(root, cell)) { } }
    /// The same work in small steps, so that it can be spread over many frames.
    /// Plants: merging would turn the height above the root into the height above the sea (the wind then pushed whole plants about). It is kept in the alpha of the vertex colour, 0..SwayTop metres; 255 = not merged.
    public const float SwayTop = 12.05f;
    public static IEnumerable<int> MergeSteps(Transform root, float cell)
    {
        if (!flat) flat = new Material(Kit.Sh("TintLit")) { name = "flat" };
        var cache = new Dictionary<Mesh, Src>(); var groups = new Dictionary<(Material, int, int), MB>(); var inv = root.worldToLocalMatrix;
        var apart = new HashSet<MeshFilter>(); foreach (var z in root.GetComponentsInChildren<Apart>()) foreach (var f in z.GetComponentsInChildren<MeshFilter>(true)) apart.Add(f); var goods = Goods.Mat; var shops = new List<(Matrix4x4, Vector3, int)>(); if (cell > 0) for (int i = 0; i < ShopTest.All.Count; i++) { var h = ShopTest.All[i]; if (h.n && h.n.IsChildOf(root)) shops.Add((h.n.worldToLocalMatrix, new Vector3(h.w / 2 - .12f, h.od - .02f, 0), i)); } foreach (var f in root.GetComponentsInChildren<MeshFilter>())
        {
            if (!f || apart.Contains(f)) continue; var r = f.GetComponent<MeshRenderer>(); var mesh = f.sharedMesh; if (!r || !mesh || !r.sharedMaterial) continue;
            Src s; if (!cache.TryGetValue(mesh, out s)) { s = new Src { c = mesh.colors32, v = mesh.vertices, n = mesh.normals, uv = mesh.uv, t = mesh.triangles }; cache[mesh] = s; }
            var c = f.transform.TransformPoint(mesh.bounds.center); bool fl = Flat(r.sharedMaterial); Color32 fc = r.sharedMaterial.HasProperty("_Color") ? (Color32)r.sharedMaterial.color : new Color32(255, 255, 255, 255); var sm = fl ? new Vector2(r.sharedMaterial.GetFloat("_Glossiness"), r.sharedMaterial.GetFloat("_Metallic")) : Vector2.zero; /* shelf goods: own small groups that are only drawn close by and cast no shadow */ int shop = cell > 0 ? Inside(r, shops) : -1; bool ware = r.sharedMaterial == goods && r.bounds.size.magnitude < .8f; int hall = shop >= 0 ? -1 : Lean.Box(r.bounds); var key = hall >= 0 ? (fl ? flat : r.sharedMaterial, 260000 + hall, 0) : shop >= 0 ? (fl ? flat : r.sharedMaterial, 250000 + shop, 0) : ware ? (goods, 100000 + Mathf.FloorToInt(c.x / 9), 100000 + Mathf.FloorToInt(c.z / 9)) : !fl && cell > 0 && Big(r) < 1.5f ? (r.sharedMaterial, 300000 + Mathf.FloorToInt(c.x / 44), 300000 + Mathf.FloorToInt(c.z / 44)) : fl && cell > 0 && (Big(r) < 1.5f || f.name == "detail") ? (Big(r) < .3f ? (flat, 200000 + Mathf.FloorToInt(c.x / 16), 200000 + Mathf.FloorToInt(c.z / 16)) : (flat, 300000 + Mathf.FloorToInt(c.x / 44), 300000 + Mathf.FloorToInt(c.z / 44))) : (fl ? flat : r.sharedMaterial, cell > 0 ? Mathf.FloorToInt(c.x / cell) : 0, cell > 0 ? Mathf.FloorToInt(c.z / cell) : 0);
            if (Air.On) Air.Note(f, r, root); if (MapCheck.On) MapCheck.Note(f, r, root); if (Count) { string hk = mesh.name + " @" + (f.transform.parent ? f.transform.parent.name : "") + " " + r.sharedMaterial.name; Vector2Int ho; Heavy.TryGetValue(hk, out ho); Heavy[hk] = ho + new Vector2Int(1, s.t.Length / 3); }
            MB b; if (!groups.TryGetValue(key, out b)) groups[key] = b = new MB();
            Matrix4x4 l2w = f.transform.localToWorldMatrix, m = inv * l2w, nm = m.inverse.transpose; float scale; bool planar = Planar.TryGetValue(r.sharedMaterial, out scale); int k = b.v.Count; bool flip = m.determinant < 0, wind = !fl && r.sharedMaterial.HasProperty("_Wind") && r.sharedMaterial.GetFloat("_Wind") > 0; float foot = f.transform.position.y;
            for (int i = 0; i < s.v.Length; i++)
            {
                b.v.Add(m.MultiplyPoint3x4(s.v[i])); { var vc = i < s.c.Length ? s.c[i] : new Color32(255, 255, 255, 255); if (wind) vc.a = (byte)Mathf.Clamp((l2w.MultiplyPoint3x4(s.v[i]).y - foot) / SwayTop * 255, 0, 254); b.c.Add(fl ? new Color32(fc.r, fc.g, fc.b, vc.r) : vc); } var n = nm.MultiplyVector(s.n[i]).normalized; b.n.Add(n);
                if (fl) { b.uv.Add(sm); continue; }
                if (planar) { var w = l2w.MultiplyPoint3x4(s.v[i]) / scale; float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z); b.uv.Add(ay >= ax && ay >= az ? new Vector2(w.x, w.z) : ax > az ? new Vector2(w.z, w.y) : new Vector2(w.x, w.y)); }
                else b.uv.Add(i < s.uv.Length ? s.uv[i] : Vector2.zero);
            }
            for (int i = 0; i < s.t.Length; i += 3) { b.t.Add(k + s.t[i]); b.t.Add(k + s.t[flip ? i + 2 : i + 1]); b.t.Add(k + s.t[flip ? i + 1 : i + 2]); }
            r.enabled = false;
            if (f.transform.childCount == 0 && f.GetComponents<Component>().Length == (f.GetComponent<OwnMesh>() ? 4 : 3)) { f.transform.gameObject.SetActive(false); UnityEngine.Object.Destroy(f.gameObject); } else { UnityEngine.Object.Destroy(r); UnityEngine.Object.Destroy(f); }
            yield return 0;
        }
        foreach (var g in groups) { var mesh = g.Value.Mesh(); if (g.Key.Item1.shader.name == "BR/Prop" && g.Key.Item1.GetTexture("_BumpMap")) mesh.RecalculateTangents(); var made = Kit.MeshObj(root, mesh, g.Key.Item1, Vector3.zero, null, null, "merged"); OwnMesh.On(made, mesh); if (g.Key.Item2 >= 260000 && g.Key.Item2 < 261000) made.layer = 14; /* furniture of a room: Lean decides when it is drawn, and the sun ignores it a few metres away (Gfx.Reach) */ else if (g.Key.Item2 >= 290000) made.layer = 13; /* Gfx: small things, 110 m */ else if (g.Key.Item2 >= 90000) { made.layer = 12; /* Gfx: tiny things, 32 m */ made.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } yield return 1; }
    }

    // ---------- free-space bookkeeping for trees and grass ----------
    static readonly List<Rect> occupied = new List<Rect>();
    public static void Occupy(float x0, float x1, float z0, float z1) { occupied.Add(Rect.MinMaxRect(x0, z0, x1, z1)); }
    public static void Occupy(Transform n, float x0, float x1, float z0, float z1) { Vector3 a = n.TransformPoint(new Vector3(x0, 0, z0)), b = n.TransformPoint(new Vector3(x1, 0, z1)); Occupy(Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z)); }
    /// Free ground for a back yard: no road, no house, nothing reserved.
    public static bool Clear(float x, float z) { return Free(x, z, .2f); }
    static bool Free(float x, float z, float margin)
    {
        if (Land.RoadDist(x, z) < 8.5f + margin) return false; float road = 8 + margin; if (Mathf.Abs(x) < 150 + road && z > -road && z < 140 + road && (Mathf.Abs(x) > 150 - road || z < road || z > 140 - road)) return false;
        foreach (var r in occupied) if (x > r.xMin - margin && x < r.xMax + margin && z > r.yMin - margin && z < r.yMax + margin) return false; return true;
    }

    // ---------- road path (counter-clockwise seen from above, main street first, heading +X) ----------
    static readonly List<Vector3> path = new List<Vector3>(); static readonly List<Vector3> rights = new List<Vector3>(); static readonly List<float> cum = new List<float>(); public static float PathLength;
    const float CornerR = 14;
    static void MakePath()
    {
        path.Clear(); rights.Clear(); cum.Clear(); float X = Layout.LoopX, Z = Layout.LoopZ, C = CornerR;
        var xs = new SortedSet<float> { -44f, -42.8f, -36.6f, -35.4f, -118.6f, -117.4f, -102.6f, -101.4f, -10.2f, -9, 9, 10.2f, 84.8f, 86, 114, 115.2f }; for (float x = -X + C; x < X - C; x += 4) xs.Add(x);
        foreach (float x in xs) path.Add(new Vector3(x, 0, 0));
        Arc(new Vector3(X - C, 0, C), -90); Line(new Vector3(X, 0, C), new Vector3(X, 0, Z - C)); Arc(new Vector3(X - C, 0, Z - C), 0); Line(new Vector3(X - C, 0, Z), new Vector3(-X + C, 0, Z)); Arc(new Vector3(-X + C, 0, Z - C), 90); Line(new Vector3(-X, 0, Z - C), new Vector3(-X, 0, C)); Arc(new Vector3(-X + C, 0, C), 180);
        int n = path.Count; float s = 0; for (int i = 0; i < n; i++) { cum.Add(s); s += Vector3.Distance(path[i], path[(i + 1) % n]); rights.Add(Vector3.Cross(Vector3.up, ((path[(i + 1) % n] - path[i]).normalized + (path[i] - path[(i + n - 1) % n]).normalized).normalized)); }
        PathLength = s;
    }
    static void Line(Vector3 a, Vector3 b) { int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 5); for (int i = 0; i < n; i++) path.Add(Vector3.Lerp(a, b, i / (float)n)); }
    static void Arc(Vector3 c, float a0) { for (int i = 0; i < 12; i++) { float a = (a0 + i * 7.5f) * Mathf.Deg2Rad; path.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * CornerR); } }
    /// Point on the road centre line at distance s (wraps) and its forward direction.
    public static Vector3 At(float s, out Vector3 dir)
    {
        s = Mathf.Repeat(s, PathLength); int i = Seg(s); Vector3 a = path[i], b = path[(i + 1) % path.Count]; dir = (b - a).normalized; return a + dir * (s - cum[i]);
    }
    /// Point beside the centre line; off is metres to the right of the path direction (positive = outside of the loop).
    public static Vector3 Beside(float s, float off, float y = 0) { Vector3 d; var p = At(s, out d); int i = Seg(s), j = (i + 1) % path.Count; float t = Vector3.Distance(path[i], p) / Vector3.Distance(path[i], path[j]); return p + Vector3.Lerp(rights[i], rights[j], t) * off + Vector3.up * y; }
    static int Seg(float s) { int i = cum.BinarySearch(Mathf.Repeat(s, PathLength)); return Mathf.Clamp(i < 0 ? ~i - 1 : i, 0, path.Count - 1); }
    public static float Yaw(float s) { Vector3 d; At(s, out d); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
    public static float Nearest(Vector3 p)
    {
        float best = 1e9f, bs = 0; for (int i = 0; i < path.Count; i++) { Vector3 a = path[i], d = path[(i + 1) % path.Count] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude), q = (a + d * t - p).sqrMagnitude; if (q < best) { best = q; bs = cum[i] + d.magnitude * t; } } return bs;
    }

    static float Kerb(int i, float side) { var p = path[i]; if (side > 0 && (p.x < -149 && Mathf.Abs(p.z - 100) < 7.5f || Mathf.Abs(p.z) < .01f && Mathf.Abs(p.x + 110) < 7.5f || p.z > 139.9f && Mathf.Abs(p.x + 53) < 7.5f)) return 0; if (side > 0 && p.x > 149 && Mathf.Abs(p.z - 70) < 7.5f) return 0; if (Mathf.Abs(p.z) > .01f) return 1; return side < 0 ? (Mathf.Abs(p.x) < 9.1f || p.x > -42.9f && p.x < -36.5f ? 0 : 1) : (p.x > 85.9f && p.x < 114.1f ? 0 : 1); }
    static Mesh Sweep(Vector2[] prof, Func<int, bool> inc, float us, float vs, float minY)
    {
        var b = new MB(); int n = path.Count;
        Func<int, Vector2, Vector3> P = (i, q) => path[i] + rights[i] * q.x + Vector3.up * (q.y > 0 ? Mathf.Lerp(minY, q.y, Kerb(i, q.x)) : q.y);
        for (int i = 0; i < n; i++)
        {
            if (!inc(i)) continue; int j = (i + 1) % n; float s0 = cum[i] / us, s1 = (j == 0 ? PathLength : cum[j]) / us;
            for (int k = 0; k < prof.Length - 1; k++) { Vector2 q = prof[k], r = prof[k + 1]; b.Quad(P(i, q), P(i, r), P(j, r), P(j, q), Vector3.up, new Vector2(s0, q.x / vs + .5f), new Vector2(s0, r.x / vs + .5f), new Vector2(s1, r.x / vs + .5f), new Vector2(s1, q.x / vs + .5f)); }
        }
        return b.Mesh();
    }

    /// Tileable noise.
    public static float TN(float u, float v, float f, float o = 0)
    { float a = Mathf.Lerp(Kit.Noise(u * f + o, v * f), Kit.Noise((u - 1) * f + o, v * f), u), b = Mathf.Lerp(Kit.Noise(u * f + o, (v - 1) * f), Kit.Noise((u - 1) * f + o, (v - 1) * f), u); return Mathf.Lerp(a, b, v); }
    public static float Hash(float a, float b) { return Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5f, 1); }

    static void Streets(Transform g, Transform st)
    {
        var asphalt = Deco.FloorMat("asphalt_02", "w_road", 3.2f, Kit.Hex("c9c9cc") * 1.0f, 1.1f, 1, .7f); Road = asphalt;
        var wave = Kit.TexMat(Kit.Tex("calcadao", 512, 384, (u, v) =>
        {
            float w = Mathf.Sin(u * 2 * Mathf.PI) * .17f; bool black = Mathf.Repeat(v * 2 + w, 1) < .46f; float row = Mathf.Floor(v * 36), cu = u * 48 + (row % 2) * .5f; float h = Hash(Mathf.Floor(Mathf.Repeat(cu, 48)), row);
            float gap = Mathf.Min(Mathf.Repeat(cu, 1), Mathf.Repeat(v * 36, 1)); var c = black ? new Color(.17f, .165f, .17f) : new Color(.86f, .83f, .77f); c *= .86f + h * .2f; if (gap < .13f) c = Color.Lerp(c, new Color(.45f, .41f, .36f), .55f); c.a = 1; return c;
        }), .25f);
        var walk = Kit.Pbr("concrete_pavement", 3, Kit.Hex("f2ece0") * 1.5f, .9f, 1, .2f);
        Kit.MeshObj(g, Sweep(new[] { new Vector2(-4.5f, 0), new Vector2(4.5f, 0) }, i => true, PathLength / Mathf.Round(PathLength / 36), 9, 0), asphalt, Vector3.zero, null, null, "road");
        Func<int, bool> main = i => Mathf.Abs(path[i].z) < .01f && Mathf.Abs(path[(i + 1) % path.Count].z) < .01f; Vector2[] kerbC = { new Vector2(4.05f, 0), new Vector2(4.6f, .12f), new Vector2(7.5f, .12f), new Vector2(8.05f, 0) }, kerbV = { new Vector2(4.44f, 0), new Vector2(4.5f, .1f), new Vector2(4.54f, .12f), new Vector2(4.68f, .12f) }, paveV = { new Vector2(4.68f, .12f), new Vector2(7.5f, .12f), new Vector2(7.56f, 0) };
        foreach (int side in new[] { 1, -1 })
        {
            Func<Vector2[], Vector2[]> S = a => Array.ConvertAll(a, q => new Vector2(q.x * side, q.y));
            Kit.MeshObj(g, Sweep(S(kerbV), i => true, 1, 1, .015f), Kit.Pbr("concrete_wall_006", 2, Kit.Hex("fff6e6") * 1.3f, .7f), Vector3.zero, null, null, "kerb"); Kit.MeshObj(g, Sweep(S(paveV), main, 4, 3, .015f), wave, Vector3.zero, null, null, "calcadao"); Kit.MeshObj(g, Sweep(S(paveV), i => !main(i), 2, 2, .015f), walk, Vector3.zero, null, null, "sidewalk");
            Kit.Node(g, Vector3.zero, "kerbCollider").AddComponent<MeshCollider>().sharedMesh = Sweep(S(kerbC), i => true, 1, 1, 0);
        }
        Buildings.Bx(st, -9, 9, .0f, .035f, 4.5f, 8, Buildings.Concrete); // workshop apron
        for (int i = -1; i <= 1; i++) Buildings.Bx(st, i * 4.5f - .015f, i * 4.5f + .015f, .036f, .051f, 4.5f, 8, Buildings.M("6d6a64"));

        // speed bumps
        var stripe = Kit.TexMat(Kit.Tex("lombada", 128, 64, (u, v) => { bool y = Mathf.Repeat(u * 2 + v * .8f, 1) < .45f; float w = TN(u, v, 14, 5); return y && w > .3f ? new Color(.93f, .7f, .13f) * (.8f + .25f * w) : new Color(.2f, .2f, .2f) * (.85f + .4f * w); }), .2f);
        foreach (var at in new[] { new Vector3(-46, 0, 0), new Vector3(71, 0, 0), new Vector3(8, 0, 140), new Vector3(-80, 0, 140), new Vector3(150, 0, 48), new Vector3(-150, 0, 72) })
        {
            float s = Nearest(at); Lombadas.Add(s); var b = new MB(); const int N = 12;
            for (int i = 0; i < N; i++) { float a = i / (float)N, c = (i + 1f) / N; Func<float, float> H = q => .008f + .1f * Mathf.Pow(Mathf.Sin(q * Mathf.PI), 2); b.Quad(new Vector3(-4.3f, H(a), a * 3.6f - 1.8f), new Vector3(4.3f, H(a), a * 3.6f - 1.8f), new Vector3(4.3f, H(c), c * 3.6f - 1.8f), new Vector3(-4.3f, H(c), c * 3.6f - 1.8f), Vector3.up, new Vector2(0, a), new Vector2(3.6f, a), new Vector2(3.6f, c), new Vector2(0, c)); }
            var m = b.Mesh(); Kit.MeshObj(g, m, stripe, at, new Vector3(0, Yaw(s), 0), null, "lombada").AddComponent<MeshCollider>().sharedMesh = m;
            foreach (int k in new[] { -1, 1 }) { var n = Kit.Node(st, Beside(s - k * 9, k * 5.05f, .12f), "placa", new Vector3(0, Yaw(s) + (k > 0 ? 0 : 180), 0)).transform; Kit.Cyl(n, new Vector3(0, 1.2f, 0), .03f, 2.4f, Buildings.M("8b9196", .4f, .6f), null, true, 8); Kit.Box(n, new Vector3(0, 2.3f, -.05f), new Vector3(.5f, .5f, .02f), Buildings.M("f0b41c", .4f), false, new Vector3(0, 0, 45)); Kit.Text(n, new Vector3(0, 2.3f, -.075f), "LOMBADA", .08f, Color.black); }
        }
        // potholes
        var rim = Buildings.M("6b655c", .05f); var hole = Buildings.M("1f1d1b", .05f); var gravel = Buildings.M("8a7f70", .05f);
        foreach (var at in new[] { new Vector3(-88, 0, -1.5f), new Vector3(-28, 0, 2.9f), new Vector3(27, 0, -2.9f), new Vector3(81, 0, 1.6f), new Vector3(120, 0, -1.6f), new Vector3(-116, 0, 2.8f), new Vector3(151.6f, 0, 40), new Vector3(147.2f, 0, 104), new Vector3(96, 0, 141.6f), new Vector3(60, 0, 137.2f), new Vector3(-30, 0, 142.8f), new Vector3(-104, 0, 138.4f), new Vector3(-151.5f, 0, 118), new Vector3(-147.1f, 0, 34) })
        {
            Potholes.Add(at); Disc(st, at + Vector3.up * .017f, .78f, rim); Disc(st, at + Vector3.up * .033f, .58f, hole);
            for (int i = 0; i < 7; i++) { float a = R(0, 6.28f), r = R(.5f, 1f); Kit.Box(st, at + new Vector3(Mathf.Cos(a) * r, .035f, Mathf.Sin(a) * r), Vector3.one * R(.04f, .09f), gravel, false, new Vector3(R(0, 90), R(0, 90), 0)); }
        }
        // asphalt repairs
        var pm = new[] { Buildings.M("37363a", .3f), Buildings.M("4b4946", .15f), Buildings.M("2b2b2e", .3f) };
        for (int i = 0; i < 34; i++)
        {
            float s = i * PathLength / 34 + R(0, 8); var p = Beside(s, R(-3, 3)); bool bad = Mathf.Abs(p.x) < 137 != (Mathf.Abs(p.z) < 6 || Mathf.Abs(p.z - 140) < 6); foreach (var h in Potholes) if ((h - p).magnitude < 3.4f) bad = true; foreach (float l in Lombadas) if (Mathf.Abs(l - s) < 5) bad = true; foreach (float c in crossings) if (Mathf.Abs(c - s) < 5) bad = true; if (bad) continue;
            Kit.Box(st, p + Vector3.up * .008f, new Vector3(R(.8f, 2.2f), .018f, R(1, 3.5f)), pm[i % 3], false, new Vector3(0, Yaw(s) + R(-3, 3), 0));
        }
        foreach (float s in crossings) for (int i = 0; i < 8; i++) Kit.Box(st, Beside(s, -3.6f + i * 1.03f, .009f), new Vector3(.52f, .018f, 3), Buildings.M("d8d5ca"), false, new Vector3(0, Yaw(s), 0));
        // World Cup street art
        var flag = Kit.MeshObj(st, Kit.QuadMesh(), Buildings.Flag, new Vector3(-56, .022f, 0), new Vector3(90, 0, 0), new Vector3(7, 4.9f, 1)); flag.name = "streetFlag";
        Kit.Text(st, new Vector3(-36.5f, .025f, 0), "RUMO AO HEXA ★★★★★", 1.1f, new Color(1, .86f, .2f, .75f), new Vector3(90, 0, 0));
    }
    static readonly float[] crossings = { 136 - 13.5f, 136 - 98, 136 + 65 };
    static void Disc(Transform p, Vector3 pos, float r, Material m)
    {
        var b = new MB(); var q = new Vector3[13]; for (int i = 0; i < 13; i++) { float a = i * Mathf.PI * 2 / 13; q[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * R(.8f, 1.12f); } for (int i = 0; i < 13; i++) b.Tri(Vector3.zero, q[i], q[(i + 1) % 13], Vector3.up); Kit.MeshObj(p, b.Mesh(), m, pos);
    }

    // ---------- junction and access road to the race track (gate at x = 200) ----------
    static void TrackRoad(Transform g, Transform st)
    {
        const float z = 70, x0 = 154.2f, x1 = 205; var b = new MB(); b.Quad(new Vector3(x0, .004f, z - 4.5f), new Vector3(x0, .004f, z + 4.5f), new Vector3(x1, .004f, z + 4.5f), new Vector3(x1, .004f, z - 4.5f), Vector3.up, new Vector2(x0 / 36, 0), new Vector2(x0 / 36, 1), new Vector2(x1 / 36, 1), new Vector2(x1 / 36, 0)); Kit.MeshObj(g, b.Mesh(), Road, Vector3.zero, null, null, "trackroad");
        var c = Kit.Pbr("concrete_wall_006", 2, Kit.Hex("fff6e6") * 1.3f, .7f); foreach (int s in new[] { -1, 1 }) { Buildings.Bx(st, 158, 199, -.02f, .07f, z + s * 4.5f, z + s * 4.7f, c); Buildings.Bx(st, 157.6f, 205, -.05f, .015f, z + s * 4.7f, z + s * 7.5f, Buildings.Dirt); var t = new MB(); t.Tri(new Vector3(154.3f, .006f, z + s * 4.5f), new Vector3(158, .006f, z + s * 4.5f), new Vector3(154.3f, .006f, z + s * 7.4f), Vector3.up); Kit.MeshObj(st, t.Mesh(), Buildings.M("4a494c", .2f), Vector3.zero); }
        for (int i = 0; i < 8; i++) Kit.Box(st, new Vector3(156.2f, .013f, z - 3.6f + i * 1.03f), new Vector3(2.4f, .012f, .52f), Buildings.M("d8d5ca"), false);
        Deco.Put("gantry", st, new Vector3(199.5f, 0, z), 90); foreach (int s in new[] { -1, 1 }) Deco.Col(st, new Vector3(199.5f, 3, z + s * 5.6f), new Vector3(.8f, 6, .8f));
        // signs that lead there
        var pole = Buildings.M("7d8387", .45f, .7f); foreach (var q in new[] { new Vector4(144.6f, 60, 0, 1), new Vector4(155.4f, 81, 180, -1), new Vector4(135.5f, 5.6f, 90, 1) }) { var n = Kit.Node(st, new Vector3(q.x, .12f, q.y), "placa", new Vector3(0, q.z, 0)).transform; foreach (float x in new[] { -.7f, .7f }) Kit.Cyl(n, new Vector3(x, 1.3f, 0), .035f, 2.6f, pole, null, true, 8); Buildings.Bx(n, -1.05f, 1.05f, 1.75f, 2.7f, -.05f, -.02f, Buildings.M("1d7f4a", .4f)); Kit.Text(n, new Vector3(0, 2.42f, -.07f), "AUTÓDROMO", .22f, Color.white); Kit.Text(n, new Vector3(0, 2.05f, -.07f), q.z == 90 ? "◄  vire à esquerda" : q.w > 0 ? "à direita  ►" : "◄  à esquerda", .15f, Kit.Hex("ffe24a")); }
        for (float x = 162; x < 196; x += 11) foreach (int s in new[] { -1, 1 }) { Palm(st, new Vector3(x + s * 2, 0, z + s * 8.6f), R(6, 8)); for (int k = 0; k < 3; k++) Kit.MeshObj(st, Kit.TorusMesh(.23f, .095f, 14, 7), Buildings.M(k % 2 == 0 ? "d8262c" : "f4f4f0", .2f), new Vector3(x + 5, .1f + k * .185f, z + s * 5.6f)); }
    }

    // ---------- ground, hills, limits ----------
    static readonly Vector4[] morros = { new Vector4(-25, -165, 50, 52), new Vector4(75, 292, 58, 62), new Vector4(-130, 520, 46, 62), new Vector4(110, -190, 34, 50) }; // x, z, height, radius
    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    public static float HillH(float x, float z)
    {
        float dx = Mathf.Max(0, Mathf.Abs(x) - 200), dz = Mathf.Max(0, Mathf.Max(-82 - z, z - 205)), d = Mathf.Sqrt(dx * dx + dz * dz); if (d <= 0) return 0; if (x > 190) { var T = Layout.Track; float ox = Mathf.Max(0, Mathf.Max(200 - x, x - T.xMax)), oz = Mathf.Max(0, Mathf.Max(T.yMin - z, z - T.yMax)); d = Mathf.Min(d, Mathf.Sqrt(ox * ox + oz * oz)); if (d <= 0) return 0; }
        float h = Smooth(d / 120) * (10 + 46 * Kit.Noise(x * .011f, z * .011f)) + Smooth(d / 60) * 3 * Kit.Noise(x * .05f, z * .05f); foreach (var m in morros) h += m.z * Mathf.Exp(-((x - m.x) * (x - m.x) + (z - m.y) * (z - m.y)) / (m.w * m.w)) * Smooth(d / 30); return h;
    }
    static void Ground(Transform g)
    {
        Land.Build(g);
    }
    static void Morro(Transform st)
    {
        var walls = new[] { Buildings.Brick, Buildings.Brick, Buildings.Brick, Buildings.M("e7a45c"), Buildings.M("7fb8c9"), Buildings.M("e58f9a"), Buildings.M("d9cfb8") }; var dark = Buildings.M("2a2f35", .5f); var slab = Buildings.M("9d978c"); var tank = Buildings.M("2a78c8", .4f);
        for (int k = 0; k < 2; k++)
        {
            var m = morros[k]; int face = k == 0 ? 1 : -1;
            for (int i = 0; i < 130; i++)
            {
                float x = m.x + R(-58, 58), z = m.y + face * R(-14, 66), h = Land.Y(x, z); if (h < 2.5f || x < -96) continue; float w = R(4, 7.5f), d = R(4, 6), fl = 2.8f * (1 + rng.Next(3)), y = h - 1.5f, lo = h; foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) lo = Mathf.Min(lo, Land.Y(x + ex * (w / 2 + .5f), z + ez * (d / 2 + .5f))); lo -= y + .4f; if (lo < -4.5f) continue; /* walls go down to the lowest corner: on the steep side the houses hung in the air */
                var n = Kit.Node(st, new Vector3(x, y, z), "barraco", new Vector3(0, R(-14, 14) + (face > 0 ? 180 : 0), 0)).transform; Kit.Box(n, new Vector3(0, (fl + .5f + Mathf.Min(lo, -.5f)) / 2, 0), new Vector3(w, fl + .5f - Mathf.Min(lo, -.5f), d), walls[i % walls.Length], false); Kit.Box(n, new Vector3(0, fl + .55f, 0), new Vector3(w + .4f, .18f, d + .4f), slab, false);
                for (float yy = 1.9f; yy < fl; yy += 2.8f) for (int c = 0; c < 2; c++) Kit.Box(n, new Vector3((c - .5f) * w * .5f, yy, -d / 2), new Vector3(1, 1.1f, .08f), R(0, 1) < .55f ? WinMat : dark, false);
                if (i % 3 == 0) Kit.Cone(n, new Vector3(w * .25f, fl + 1.1f, 0), .55f, .7f, .9f, tank, null, 10);
            }
        }
        // cattle fence along the limits
        var post = Buildings.M("6e5438"); var wire = Buildings.M("55585a", .3f, .5f);
        for (float x = -199; x <= 199; x += 8) foreach (float z in new[] { -81.4f, 204.4f }) if (x > (z < 0 ? -55 : 1)) Kit.Box(st, new Vector3(x, .6f, z), new Vector3(.12f, 1.3f, .12f), post, false, new Vector3(R(-3, 3), 0, R(-3, 3)));
        for (float z = -81; z <= 204; z += 8) foreach (float x in new[] { 199.4f }) if (Mathf.Abs(z - 70) > 9) Kit.Box(st, new Vector3(x, .6f, z), new Vector3(.12f, 1.3f, .12f), post, false, new Vector3(R(-3, 3), 0, R(-3, 3)));
        for (int i = 0; i < 3; i++) { float y = .4f + i * .35f; Kit.Box(st, new Vector3(72, y, -81.4f), new Vector3(255, .018f, .018f), wire, false); Kit.Box(st, new Vector3(100, y, 204.4f), new Vector3(199, .018f, .018f), wire, false); Kit.Box(st, new Vector3(199.4f, y, -9.5f), new Vector3(.018f, .018f, 144), wire, false); Kit.Box(st, new Vector3(199.4f, y, 141.5f), new Vector3(.018f, .018f, 126), wire, false); }
    }

    // ---------- people ----------
    static void People(Transform dyn)
    {
        // the street regulars; shops place their own people
        Npc.Place("duda", dyn, new Vector3(9.0f, .12f, 6.6f), 205, Pose.Idle); Npc.Place("bia", dyn, new Vector3(64.6f, .12f, 6.4f), 200, Pose.Cheer); Npc.Place("tereza", dyn, new Vector3(-44.3f, .12f, 6.9f), 172, Pose.Sit); Npc.Place("cris", dyn, new Vector3(-82.4f, .12f, 6.3f), 160, Pose.Idle); Npc.Place("nina", dyn, new Vector3(68.2f, .12f, -6.3f), 60, Pose.Wave);
    }
}

/// Keeps grass and small plants (layer 21) from being drawn far away.
public class TownView : MonoBehaviour
{
    Camera done; float t; void Update() { t -= Time.deltaTime; if (t > 0) return; t = 1; var c = Game.I && Game.I.player ? Game.I.player.cam : null; if (!c || c == done) return; done = c; var d = new float[32]; d[21] = 62; c.layerCullDistances = d; c.layerCullSpherical = true; }
}
