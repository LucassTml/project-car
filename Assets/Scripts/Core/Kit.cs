using System;
using System.Collections.Generic;
using UnityEngine;

/// Procedural building kit: materials, primitive meshes, text. Everything in the world is built with this.
public static class Kit
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();
    static Font font; static Material fontMat;

    public static Shader Sh(string name) { return Resources.Load<Shader>("Shaders/" + name); }

    // ---------- materials ----------
    /// Shared (cached) opaque material. Do not modify the result; use NewMat for unique ones.
    public static Material Mat(Color c, float smooth = .2f, float metal = 0, Color? emit = null, float grime = .12f)
    {
        string k = ColorUtility.ToHtmlStringRGB(c) + smooth.ToString("F2") + metal.ToString("F2") + (emit.HasValue ? emit.Value.ToString() : "") + grime.ToString("F2");
        Material m; if (mats.TryGetValue(k, out m) && m) return m;
        m = NewMat(c, smooth, metal, emit, grime); mats[k] = m; return m;
    }
    public static Material NewMat(Color c, float smooth = .2f, float metal = 0, Color? emit = null, float grime = .12f)
    {
        var m = new Material(Sh("Lit")); m.color = c; m.SetFloat("_Glossiness", smooth); m.SetFloat("_Metallic", metal); m.SetFloat("_Grime", grime);
        if (emit.HasValue) m.SetColor("_Emission", emit.Value); return m;
    }
    public static Material TexMat(Texture t, float smooth = .15f, Vector2? tile = null, Color? tint = null, Color? emit = null)
    {
        var m = NewMat(tint ?? Color.white, smooth, 0, emit, .08f); m.mainTexture = t; if (tile.HasValue) m.mainTextureScale = tile.Value; return m;
    }
    /// Shared glowing material (neon, lamps, screens).
    public static Material Glow(Color c, float power = 1.6f) { return Mat(c * .3f, .3f, 0, c * power, 0); }
    public static Material Glass(Color? c = null)
    {
        Color col = c ?? new Color(.35f, .45f, .48f, .32f); string k = "glass" + ColorUtility.ToHtmlStringRGBA(col);
        Material m; if (mats.TryGetValue(k, out m) && m) return m;
        m = new Material(Sh("Glass")); m.color = col; mats[k] = m; return m;
    }
    public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h[0] == '#' ? h : "#" + h, out c); return c; }

    // ---------- textures ----------
    /// Cached procedural texture. f(u,v) in 0..1 returns the colour.
    public static Texture2D Tex(string key, int w, int h, Func<float, float, Color> f, bool repeat = true)
    {
        Texture2D t; if (texs.TryGetValue(key, out t) && t) return t;
        t = new Texture2D(w, h, TextureFormat.RGBA32, true); var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f((x + .5f) / w, (y + .5f) / h);
        t.SetPixels(px); t.Apply(true); t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear; texs[key] = t; return t;
    }
    public static float Noise(float x, float y) { return Mathf.PerlinNoise(x + 100, y + 100); }

    // ---------- photo-scanned surfaces, props and Blender models ----------
    static readonly Dictionary<string, float> metres = new Dictionary<string, float>();
    /// Tiling scanned surface from Resources/Tex (<name>_d/_n/_arm), projected in world space: use on static things of any size. scale = metres per repeat. sat 0 = keep only light/dark of the photo so 'tint' decides the colour (painted walls).
    public static Material Pbr(string name, float scale = 2, Color? tint = null, float smooth = 1, float bump = 1, float sat = 1)
    {
        var c = tint ?? Color.white; string k = "pbr" + name + scale.ToString("F2") + ColorUtility.ToHtmlStringRGB(c) + c.maxColorComponent.ToString("F2") + smooth.ToString("F2") + bump.ToString("F2") + sat.ToString("F2"); Material m; if (mats.TryGetValue(k, out m) && m) return m;
        m = new Material(Sh("Pbr")) { name = k, color = c }; var d = Resources.Load<Texture2D>("Tex/" + name + "_d"); if (!d) Debug.LogError("no texture " + name); m.mainTexture = d; m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Tex/" + name + "_n")); m.SetTexture("_Arm", Resources.Load<Texture2D>("Tex/" + name + "_arm")); m.SetFloat("_Scale", scale); m.SetFloat("_Smooth", smooth); m.SetFloat("_Bump", bump); m.SetFloat("_Sat", sat); mats[k] = m; return m;
    }
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    /// Everything loaded so far by path (prefabs, textures of model materials, surfaces): used to make the list for loading ahead.
    public static List<string> Paths() { var l = new List<string>(prefabs.Keys); foreach (var k in mats.Keys) if (k.StartsWith("mmT=")) { int e = k.IndexOf(';'); l.Add("tex Props/" + (e < 0 ? k.Substring(4) : k.Substring(4, e - 4))); } foreach (var m in mats) if (m.Key.StartsWith("pbr") && m.Value && m.Value.mainTexture) l.Add("tex Tex/" + m.Value.mainTexture.name.Replace("_d", "")); return l; }
    static GameObject Prefab(string path) { GameObject g; if (prefabs.TryGetValue(path, out g) && g) return g; g = Resources.Load<GameObject>(path); if (!g) Debug.LogError("no model " + path); prefabs[path] = g; return g; }
    /// Model from Resources/Models (made in Blender) or Resources/Props (Poly Haven). Origin = as exported (props: bottom centre). Materials come from the material names, see ModelMat.
    public static GameObject Model(string path, Transform parent, Vector3 pos, float yaw = 0, float scale = 1, bool collider = false)
    {
        var pf = Prefab(path.Contains("/") ? path : "Models/" + path); if (!pf) return Node(parent, pos, path); var root = Node(parent, pos, path.Substring(path.LastIndexOf('/') + 1), new Vector3(0, yaw, 0)); var g = UnityEngine.Object.Instantiate(pf, root.transform, false); g.name = "m"; root.transform.localScale = Vector3.one * scale;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = ModelMat(ms[i] ? ms[i].name : "C=ff00ff", path); r.sharedMaterials = ms; }
        if (collider) { var b = LocalBounds(root); var bc = root.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; } return root;
    }
    public static GameObject Prop(string name, Transform parent, Vector3 pos, float yaw = 0, float scale = 1, bool collider = false) { return Model("Props/" + name, parent, pos, yaw, scale, collider); }
    /// Find a named object inside a model (Blender object name).
    public static Transform Part(GameObject g, string name) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }
    /// Blender material name -> game material.
    /// "T=metal_toolbox;s=1;cut=.5;wind=1" textures <name>_d/_n/_arm from the Props folder;  "P=wood_table;m=1.5;c=ffffff;sat=1" tiling surface from Resources/Tex;
    /// "C=ff8800;s=.5;m=1;e=ff0000;p=2;g=.1" flat colour (s smoothness, m metal, e emission colour, p its power, g grime);  "G=59737a52" glass (rrggbbaa);  "K=ffcdb8" anime toon colour
    public static Material ModelMat(string name, string path = "")
    {
        int dot = name.IndexOf(".0"); if (dot > 0 && dot == name.Length - 4) name = name.Substring(0, dot); string k = "mm" + name; Material m; if (mats.TryGetValue(k, out m) && m) return m;
        var a = new Dictionary<string, string>(); foreach (var q in name.Split(';')) { int e = q.IndexOf('='); if (e > 0) a[q.Substring(0, e).Trim()] = q.Substring(e + 1).Trim(); }
        Func<string, float, float> F = (n, d) => { string v; float f; return a.TryGetValue(n, out v) && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) ? f : d; }; Func<string, Color, Color> H = (n, d) => { string v; return a.TryGetValue(n, out v) ? Hex(v) : d; };
        if (a.ContainsKey("T")) { string t = "Props/" + a["T"]; m = new Material(Sh("Prop")) { name = k, color = H("c", Color.white) }; m.mainTexture = Resources.Load<Texture2D>(t + "_d"); if (!m.mainTexture) Debug.LogError("no texture " + t); var nm = Resources.Load<Texture2D>(t + "_n"); if (nm) m.SetTexture("_BumpMap", nm); var ar = Resources.Load<Texture2D>(t + "_arm"); if (ar) m.SetTexture("_Arm", ar); m.SetFloat("_Smooth", F("s", 1)); m.SetFloat("_Cutoff", F("cut", 0)); m.SetFloat("_Wind", F("wind", 0)); if (F("cut", 0) > 0) m.SetFloat("_Cull", 0); }
        else if (a.ContainsKey("P")) m = Pbr(a["P"], F("m", 2), H("c", Color.white), F("s", 1), F("b", 1), F("sat", 1));
        else if (a.ContainsKey("G")) m = Glass(Hex(a["G"]));
        else if (a.ContainsKey("K")) { m = new Material(Sh("Toon")) { color = Hex(a["K"]) }; m.SetFloat("_Cutoff", 0); }
        else if (a.ContainsKey("C")) m = NewMat(Hex(a["C"]), F("s", .3f), F("m", 0), a.ContainsKey("e") ? Hex(a["e"]) * F("p", 1.5f) : (Color?)null, F("g", .05f));
        else { Debug.LogWarning("model material without a rule: " + name + " in " + path); m = Mat(new Color(.7f, .7f, .7f)); }
        m.name = k; mats[k] = m; return m;
    }

    // ---------- objects ----------
    public static GameObject Node(Transform parent, Vector3 pos, string name = "node", Vector3? euler = null)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos; if (euler.HasValue) g.transform.localEulerAngles = euler.Value; return g;
    }
    public static GameObject MeshObj(Transform parent, Mesh mesh, Material m, Vector3 pos, Vector3? euler = null, Vector3? scale = null, string name = "mesh")
    {
        var g = Node(parent, pos, name, euler); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m; if (scale.HasValue) g.transform.localScale = scale.Value; return g;
    }
    /// Box centred on pos.
    public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material m, bool collider = true, Vector3? euler = null, string name = "box")
    {
        var g = MeshObj(parent, Cube(), m, pos, euler, size, name); if (collider) g.AddComponent<BoxCollider>(); return g;
    }
    /// Upright cylinder centred on pos (axis = local Y).
    public static GameObject Cyl(Transform parent, Vector3 pos, float radius, float height, Material m, Vector3? euler = null, bool collider = false, int sides = 20, string name = "cyl")
    {
        var g = MeshObj(parent, Frustum(1, 1, sides), m, pos, euler, new Vector3(radius, height, radius), name);
        if (collider) { var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(1.7f, 1, 1.7f); } return g;
    }
    /// Cone / truncated cone, centred, r0 bottom, r1 top.
    public static GameObject Cone(Transform parent, Vector3 pos, float r0, float r1, float height, Material m, Vector3? euler = null, int sides = 20, string name = "cone")
    {
        return MeshObj(parent, Frustum(1, r1 / Mathf.Max(r0, 1e-4f), sides), m, pos, euler, new Vector3(r0, height, r0), name);
    }
    public static GameObject Ball(Transform parent, Vector3 pos, Vector3 size, Material m, Vector3? euler = null, string name = "ball") { return MeshObj(parent, Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < .2f ? BeadMesh() : SphereMesh(), m, pos, euler, size, name); }
    public static GameObject Torus(Transform parent, Vector3 pos, float R, float r, Material m, Vector3? euler = null, string name = "torus") { return MeshObj(parent, TorusMesh(R, r), m, pos, euler, null, name); }
    /// Flat card facing local -Z (like a Unity quad: visible when you look along +Z).
    public static GameObject Card(Transform parent, Vector3 pos, Vector2 size, Material m, Vector3? euler = null, string name = "card") { return MeshObj(parent, QuadMesh(), m, pos, euler, new Vector3(size.x, size.y, 1), name); }
    /// 3D text. size = letter height in metres. Readable when looking along its +Z.
    public static TextMesh Text(Transform parent, Vector3 pos, string text, float size, Color c, Vector3? euler = null, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
        if (!font) { font = Resources.Load<Font>("Fonts/MPLUSRounded1c-Bold"); fontMat = new Material(Sh("Text")); fontMat.mainTexture = font.material.mainTexture; Font.textureRebuilt += f => { if (f == font && fontMat) fontMat.mainTexture = font.material.mainTexture; }; }
        var g = Node(parent, pos, "text", euler); var t = g.AddComponent<TextMesh>(); t.font = font; t.fontSize = 72; t.fontStyle = style == FontStyle.Bold ? FontStyle.Normal : style; t.characterSize = size * .185f; t.anchor = anchor; t.alignment = TextAlignment.Center; t.color = c; t.text = Lang.Sign(t, text); g.GetComponent<MeshRenderer>().sharedMaterial = fontMat; return t;
    }
    public static Light Lamp(Transform parent, Vector3 pos, Color c, float range, float intensity, bool shadows = false)
    {
        var l = Node(parent, pos, "lamp").AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = shadows ? LightShadows.Soft : LightShadows.None; return l;
    }
    public static BoxCollider Trigger(Transform parent, Vector3 pos, Vector3 size, string name = "trigger") { var b = Node(parent, pos, name).AddComponent<BoxCollider>(); b.size = size; b.isTrigger = true; return b; }

    // ---------- meshes (cached, unit sized) ----------
    static Mesh Get(string k, Func<Mesh> f) { Mesh m; if (meshes.TryGetValue(k, out m) && m) return m; m = f(); m.name = k; meshes[k] = m; return m; }
    public static Mesh Make(List<Vector3> v, List<int> t, List<Vector2> uv = null, List<Vector3> n = null)
    {
        var m = new Mesh(); if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); if (uv != null) m.SetUVs(0, uv); m.SetTriangles(t, 0); if (n != null) m.SetNormals(n); else m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    public static Mesh Cube()
    {
        return Get("cube", () =>
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var n = new List<Vector3>();
            Vector3[] d = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (var a in d)
            {
                Vector3 up = Mathf.Abs(a.y) > .5f ? Vector3.forward : Vector3.up, r = Vector3.Cross(up, a); int b = v.Count;
                v.Add((a - r - up) * .5f); v.Add((a + r - up) * .5f); v.Add((a + r + up) * .5f); v.Add((a - r + up) * .5f);
                uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); for (int i = 0; i < 4; i++) n.Add(a);
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            return Make(v, t, uv, n);
        });
    }
    public static Mesh QuadMesh()
    {
        return Get("quad", () => Make(new List<Vector3> { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, new List<int> { 0, 2, 1, 0, 3, 2 }, new List<Vector2> { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }));
    }
    /// radius r0 at y=-.5 to r1 at y=+.5
    public static Mesh Frustum(float r0, float r1, int sides) { return Get("fr" + r0.ToString("F3") + "_" + r1.ToString("F3") + "_" + sides, () => LatheRaw(new[] { new Vector2(0, -.5f), new Vector2(r0, -.5f), new Vector2(r1, .5f), new Vector2(0, .5f) }, sides, false)); }
    /// Sphere for small things: a quarter of the triangles.
    public static Mesh BeadMesh() { return Get("bead", () => { var p = new Vector2[10]; for (int i = 0; i < 10; i++) { float a = Mathf.PI * i / 9 - Mathf.PI / 2; p[i] = new Vector2(Mathf.Max(0, Mathf.Cos(a)) * .5f, Mathf.Sin(a) * .5f); } return LatheRaw(p, 14, true); }); }
    public static Mesh SphereMesh()
    {
        return Get("sph", () => { var p = new Vector2[17]; for (int i = 0; i < 17; i++) { float a = Mathf.PI * i / 16 - Mathf.PI / 2; p[i] = new Vector2(Mathf.Max(0, Mathf.Cos(a)) * .5f, Mathf.Sin(a) * .5f); } return LatheRaw(p, 28, true); });
    }
    public static Mesh TorusMesh(float R, float r, int seg = 32, int sd = 12)
    {
        return Get("tor" + R.ToString("F3") + "_" + r.ToString("F3") + "_" + seg, () => { var p = new Vector2[sd + 1]; for (int i = 0; i <= sd; i++) { float a = 2 * Mathf.PI * i / sd - Mathf.PI; p[i] = new Vector2(R + Mathf.Cos(a) * r, Mathf.Sin(a) * r); } return LatheRaw(p, seg, true); });
    }
    /// Revolve a (radius,y) profile around Y, listed bottom to top. smooth=false gives hard edges per segment.
    public static Mesh Lathe(string key, Vector2[] profile, int sides = 24, bool smooth = false) { return Get("lathe" + key, () => LatheRaw(profile, sides, smooth)); }
    static Mesh LatheRaw(Vector2[] p, int sides, bool smooth)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
        var segN = new Vector2[p.Length - 1]; for (int i = 0; i < p.Length - 1; i++) { var d = p[i + 1] - p[i]; segN[i] = new Vector2(d.y, -d.x).normalized; }
        for (int i = 0; i < p.Length - 1; i++)
        {
            Vector2 a = p[i], b = p[i + 1], na = segN[i], nb = segN[i];
            if (smooth) { if (i > 0) na = (segN[i] + segN[i - 1]).normalized; if (i < p.Length - 2) nb = (segN[i] + segN[i + 1]).normalized; }
            int s0 = v.Count;
            for (int s = 0; s <= sides; s++)
            {
                float an = 2 * Mathf.PI * s / sides, c = Mathf.Cos(an), sn = Mathf.Sin(an);
                v.Add(new Vector3(a.x * c, a.y, a.x * sn)); n.Add(new Vector3(na.x * c, na.y, na.x * sn)); uv.Add(new Vector2((float)s / sides, (float)i / (p.Length - 1)));
                v.Add(new Vector3(b.x * c, b.y, b.x * sn)); n.Add(new Vector3(nb.x * c, nb.y, nb.x * sn)); uv.Add(new Vector2((float)s / sides, (i + 1f) / (p.Length - 1)));
            }
            for (int s = 0; s < sides; s++) { int k = s0 + s * 2; t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); }
        }
        return Make(v, t, uv, n);
    }
    /// Extrude a convex-ish polygon (XY, counter-clockwise) along Z, centred.
    public static Mesh Extrude(string key, Vector2[] poly, float depth)
    {
        return Get("ext" + key, () =>
        {
            var v = new List<Vector3>(); var t = new List<int>(); int n = poly.Length; Vector2 c = Vector2.zero; foreach (var p in poly) c += p / n;
            for (int f = 0; f < 2; f++) { float z = f == 0 ? -depth / 2 : depth / 2; int b = v.Count; v.Add(new Vector3(c.x, c.y, z)); foreach (var p in poly) v.Add(new Vector3(p.x, p.y, z)); for (int i = 0; i < n; i++) { int j = (i + 1) % n; if (f == 0) t.AddRange(new[] { b, b + 1 + j, b + 1 + i }); else t.AddRange(new[] { b, b + 1 + i, b + 1 + j }); } }
            for (int i = 0; i < n; i++) { var p = poly[i]; var q = poly[(i + 1) % n]; int b = v.Count; v.Add(new Vector3(p.x, p.y, -depth / 2)); v.Add(new Vector3(q.x, q.y, -depth / 2)); v.Add(new Vector3(q.x, q.y, depth / 2)); v.Add(new Vector3(p.x, p.y, depth / 2)); t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
            return Make(v, t);
        });
    }
    /// Tube following points.
    public static GameObject Pipe(Transform parent, Vector3[] pts, float r, Material m, int sides = 8, string name = "pipe")
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); Vector3 up = Vector3.up;
        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 d = (i == 0 ? pts[1] - pts[0] : i == pts.Length - 1 ? pts[i] - pts[i - 1] : pts[i + 1] - pts[i - 1]).normalized;
            Vector3 a = Vector3.Cross(d, Mathf.Abs(Vector3.Dot(d, up)) > .95f ? Vector3.right : up).normalized, b = Vector3.Cross(a, d);
            for (int s = 0; s < sides; s++) { float an = 2 * Mathf.PI * s / sides; var o = a * Mathf.Cos(an) + b * Mathf.Sin(an); v.Add(pts[i] + o * r); n.Add(o); }
            if (i > 0) for (int s = 0; s < sides; s++) { int k = (i - 1) * sides, s1 = (s + 1) % sides; t.AddRange(new[] { k + s, k + sides + s1, k + sides + s, k + s, k + s1, k + sides + s1 }); }
        }
        // self-check winding: outward normal should agree with face normal
        Vector3 fn = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]); if (Vector3.Dot(fn, n[t[0]]) < 0) for (int i = 0; i < t.Count; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
        return MeshObj(parent, Make(v, t, null, n), m, Vector3.zero, null, null, name);
    }
    public static void SetLayer(GameObject g, int layer) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
    public static Bounds LocalBounds(GameObject g)
    {
        var inv = g.transform.worldToLocalMatrix; bool first = true; Bounds b = new Bounds();
        foreach (var f in g.GetComponentsInChildren<MeshFilter>())
        {
            if (!f.sharedMesh) continue; var mb = f.sharedMesh.bounds; var mx = inv * f.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++) { var c = mx.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (first) { b = new Bounds(c, Vector3.zero); first = false; } else b.Encapsulate(c); }
        }
        return b;
    }
    /// Batch everything static under root for fewer draw calls.
    public static void Batch(GameObject root) { StaticBatchingUtility.Combine(root); }
}
