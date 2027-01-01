using System.Collections.Generic;
using UnityEngine;

/// Helpers to furnish rooms: Blender models, pictures from the atlases, walls with soft corner shading, overlay floors, bunting, little moving things.
/// Local convention for all places: the room front is at -Z, so things against the back wall face -Z (yaw 0).
public static class Deco
{
    /// Model made for this game (Models/world). At yaw 0 its front looks along local -Z.
    public static GameObject Put(string name, Transform p, Vector3 pos, float yaw = 0, float scale = 1, bool collider = false) { var o = Kit.Model("Models/world/" + name, p, pos, yaw, scale, collider); if (name == "partswall" || name == "akemidesk") Dry(o); return o; }
    /// The fittings of the part shops were pink once: petrol green, cream and amber instead.
    static readonly string[] dry = { "d8347c:C=1f6a64;s=.4", "ff86b8:C=e8a53a;s=.4", "f4e6f0:C=efe6d2;s=.4", "ff8fc0:C=ffb43a;s=.5;e=ff9a1f;p=1.3", "3a2436:C=1c3a38;s=.5", "7a1f3f:C=7a3a1f;s=.3", "8a2f4f:C=7a4a2a;s=.6", "8a6fff:C=3fae8a;s=.4;e=3fae8a;p=1;g=0" };
    static void Dry(GameObject o) { foreach (var r in o.GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i]) foreach (var d in dry) if (m[i].name.Contains("C=" + d.Substring(0, 6))) { m[i] = Kit.ModelMat(d.Substring(7)); break; } r.sharedMaterials = m; } }
    /// Scanned prop, same convention.
    /// Sets a thing down on whatever stands right below it inside 'among' (a table, a crate, the floor), or on the ground.
    public static GameObject Rest(GameObject g, Transform among, float sink = .012f)
    {
        var mine = g.GetComponentsInChildren<Renderer>(); if (mine.Length == 0) return g; var b = mine[0].bounds; foreach (var r in mine) b.Encapsulate(r.bounds); float top = Land.Y(b.center.x, b.center.z); foreach (var r in among.GetComponentsInChildren<Renderer>()) { if (r.transform.IsChildOf(g.transform)) continue; var o = r.bounds; if (o.min.x < b.center.x && o.max.x > b.center.x && o.min.z < b.center.z && o.max.z > b.center.z && o.max.y < b.center.y) top = Mathf.Max(top, o.max.y); } g.transform.position += Vector3.up * (top - sink - b.min.y); return g;
    }
    public static GameObject Prop(string name, Transform p, Vector3 pos, float yaw = 0, float scale = 1, bool collider = false) { return Kit.Prop(name, p, pos, yaw, scale, collider); }
    public static GameObject Prop(string name, Transform p, float x, float y, float z, float yaw = 0, float scale = 1) { return Prop(name, p, new Vector3(x, y, z), yaw, scale); }
    public static BoxCollider Col(Transform p, Vector3 centre, Vector3 size) { var b = Kit.Node(p, centre, "col").AddComponent<BoxCollider>(); b.size = size; return b; }

    static readonly Dictionary<string, Material> atlas = new Dictionary<string, Material>();
    public static Material Atlas(string name) { Material m; if (atlas.TryGetValue(name, out m) && m) return m; return atlas[name] = Kit.ModelMat("T=" + name); }
    /// Flat picture (poster, plate, note) from an atlas: "w_signs/cal". Faces local -Z.
    public static GameObject Pic(string cell, Transform p, Vector3 pos, float w, float h, Vector3? euler = null)
    {
        Vector4 u; if (!DecorCells.Uv.TryGetValue(cell, out u)) { Debug.LogError("no picture " + cell); return Kit.Node(p, pos); } w /= 2; h /= 2;
        var m = Kit.Make(new List<Vector3> { new Vector3(-w, -h), new Vector3(w, -h), new Vector3(w, h), new Vector3(-w, h) }, new List<int> { 0, 2, 1, 0, 3, 2 }, new List<Vector2> { new Vector2(u.x, u.y), new Vector2(u.z, u.y), new Vector2(u.z, u.w), new Vector2(u.x, u.w) });
        return Kit.MeshObj(p, m, Atlas(cell.Substring(0, cell.IndexOf('/'))), pos, euler, null, "pic");
    }

    // ---------- shaded slabs ----------
    /// Box whose faces are cut finely enough to carry soft shading where it meets the floor, the ceiling and the corners of 'room' (null: only near the ground).
    public static GameObject Slab(Transform p, Vector3 min, Vector3 max, Material m, bool collider = true, Bounds? room = null, float strength = .55f)
    {
        var b = new MB(); Vector3 c = (min + max) / 2, s = max - min; float ground = room.HasValue ? room.Value.min.y : 0;
        foreach (int ax in new[] { 0, 1, 2 }) foreach (int sg in new[] { -1, 1 })
        {
            int u = (ax + 1) % 3, v = (ax + 2) % 3; if (s[u] < .001f || s[v] < .001f) continue; var N = Vector3.zero; N[ax] = sg; var U = Cuts(min[u], max[u], u, room, ground); var V = Cuts(min[v], max[v], v, room, ground); int k0 = b.v.Count;
            foreach (float a in U) foreach (float d in V)
            {
                var q = Vector3.zero; q[ax] = sg > 0 ? max[ax] : min[ax]; q[u] = a; q[v] = d; b.v.Add(q - c); b.n.Add(N); b.uv.Add(new Vector2(a, d)); float o = 1; bool inside = room.HasValue && room.Value.Contains(q + N * .05f);
                if (inside) { var r = room.Value; foreach (int e in new[] { u, v }) { o *= 1 - strength * Mathf.Exp(-(q[e] - r.min[e]) / .22f); o *= 1 - strength * Mathf.Exp(-(r.max[e] - q[e]) / .22f); } } else if (ax != 1) o *= 1 - strength * Mathf.Exp(-Mathf.Max(0, q.y - ground) / .25f);
                byte g = (byte)(255 * Mathf.Clamp01(o)); b.c.Add(new Color32(g, g, g, 255));
            }
            int nv = V.Count; for (int i = 0; i < U.Count - 1; i++) for (int j = 0; j < nv - 1; j++) { int q = k0 + i * nv + j; if (sg > 0) b.t.AddRange(new[] { q, q + nv, q + nv + 1, q, q + nv + 1, q + 1 }); else b.t.AddRange(new[] { q, q + nv + 1, q + nv, q, q + 1, q + nv + 1 }); }
        }
        // the loops above give clockwise faces for the X,Y,Z axis order used here
        var g2 = Kit.MeshObj(p, b.Mesh(), m, c, null, null, "slab"); if (collider) { var bc = g2.AddComponent<BoxCollider>(); bc.center = Vector3.zero; bc.size = s; } return g2;
    }
    static List<float> Cuts(float a, float b, int axis, Bounds? room, float ground)
    {
        var l = new List<float> { a, b }; var near = new List<float>(); if (room.HasValue) { near.Add(room.Value.min[axis]); near.Add(room.Value.max[axis]); } else if (axis == 1) near.Add(ground);
        foreach (float n in near) foreach (float d in new[] { -.7f, -.35f, -.15f, 0, .15f, .35f, .7f }) if (n + d > a + .02f && n + d < b - .02f) l.Add(n + d); l.Sort(); return l;
    }
    /// Straight wall along X or Z with openings (from, to, bottom, top) sorted along the wall.
    public static void Wall(Transform p, bool alongX, float a0, float a1, float c, float th, float h0, float h1, Material m, bool col, Bounds? room, params float[] op)
    {
        System.Action<float, float, float, float> S = (s, e, b, t) => { if (e - s < .01f || t - b < .01f) return; if (alongX) Slab(p, new Vector3(s, b, c - th / 2), new Vector3(e, t, c + th / 2), m, col, room); else Slab(p, new Vector3(c - th / 2, b, s), new Vector3(c + th / 2, t, e), m, col, room); };
        float x = a0; for (int i = 0; i + 3 < op.Length; i += 4) { float o0 = Mathf.Max(h0, op[i + 2]), o1 = Mathf.Min(h1, op[i + 3]); S(x, op[i], h0, h1); if (o1 > o0) { S(op[i], op[i + 1], h0, o0); S(op[i], op[i + 1], o1, h1); } else S(op[i], op[i + 1], h0, h1); x = op[i + 1]; } S(x, a1, h0, h1);
    }

    // ---------- floors with a painted overlay ----------
    static Texture2D Bytes(string name, bool linear) { var t = Resources.Load<TextAsset>("Tex/" + name); var x = new Texture2D(4, 4, TextureFormat.RGBA32, true, linear); if (!t) { Debug.LogError("no overlay " + name); return x; } x.LoadImage(t.bytes); if (x.width % 4 == 0 && x.height % 4 == 0) x.Compress(true); x.anisoLevel = 8; x.filterMode = FilterMode.Trilinear; x.wrapMode = TextureWrapMode.Repeat; x.Apply(false, true); return x; }
    public static Material FloorMat(string surface, string overlay, float metres, Color tint, float smooth = 1, float bump = 1, float sat = 1)
    {
        var m = new Material(Kit.Sh("PbrFloor")) { name = "floor_" + overlay, color = tint }; m.mainTexture = Resources.Load<Texture2D>("Tex/" + surface + "_d"); m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Tex/" + surface + "_n")); m.SetTexture("_Arm", Resources.Load<Texture2D>("Tex/" + surface + "_arm"));
        m.SetTexture("_Over", Bytes(overlay + "_over", false)); m.SetTexture("_Mask", Bytes(overlay + "_mask", true)); m.SetFloat("_Scale", metres); m.SetFloat("_Smooth", smooth); m.SetFloat("_Bump", bump); m.SetFloat("_Sat", sat); return m;
    }
    /// Flat floor with UV 0..1 over the whole rectangle, shaded along the edges.
    public static GameObject Floor(Transform p, float x0, float x1, float z0, float z1, float y, Material m, Bounds? room = null, float strength = .5f)
    {
        var b = new MB(); var U = Cuts(x0, x1, 0, room, 0); var V = Cuts(z0, z1, 2, room, 0); foreach (float a in U) foreach (float d in V) { b.v.Add(new Vector3(a, y, d)); b.n.Add(Vector3.up); b.uv.Add(new Vector2((a - x0) / (x1 - x0), (d - z0) / (z1 - z0))); float o = 1; if (room.HasValue) { var r = room.Value; foreach (float e in new[] { a - r.min.x, r.max.x - a, r.max.z - d }) o *= 1 - strength * Mathf.Exp(-Mathf.Max(0, e) / .25f); } byte g = (byte)(255 * o); b.c.Add(new Color32(g, g, g, 255)); }
        int nv = V.Count; for (int i = 0; i < U.Count - 1; i++) for (int j = 0; j < nv - 1; j++) { int q = i * nv + j; b.t.AddRange(new[] { q, q + 1, q + nv + 1, q, q + nv + 1, q + nv }); } return Kit.MeshObj(p, b.Mesh(), m, Vector3.zero, null, null, "floor");
    }

    // ---------- small decoration ----------
    /// String of little flags in the given colours, one mesh per colour.
    public static void Bunting(Transform p, Vector3 a, Vector3 b, float sag, float step, params string[] colours)
    {
        var mb = new MB[colours.Length]; for (int i = 0; i < mb.Length; i++) mb[i] = new MB(); int n = Mathf.Max(3, (int)(Vector3.Distance(a, b) / step)); var pts = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n; pts[i] = Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t); } Kit.Pipe(p, pts, .004f, Kit.Mat(Kit.Hex("f4f0e4")), 3);
        var side = Vector3.Cross((b - a).normalized, Vector3.up); for (int i = 0; i < n; i++) { Vector3 q = pts[i], r = pts[i + 1], d = (r - q) * .42f, c = (q + r) / 2; mb[i % mb.Length].Tri(c - d, c + d, c - Vector3.up * step * .85f + side * Mathf.Sin(i * 2.1f) * .04f, side); } for (int i = 0; i < mb.Length; i++) Kit.MeshObj(p, mb[i].Mesh(), Buildings.Dbl(colours[i]), Vector3.zero);
    }
    /// Little light bulbs on a wire.
    public static void Fairy(Transform p, Vector3 a, Vector3 b, float sag, int n, params string[] colours)
    {
        var pts = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n; pts[i] = Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t); } Kit.Pipe(p, pts, .004f, Kit.Mat(Kit.Hex("2f4a36")), 3); var bulb = Kit.Lathe("bulb", new[] { new Vector2(0, -.035f), new Vector2(.016f, -.02f), new Vector2(.013f, .005f), new Vector2(0, .01f) }, 6, true); for (int i = 0; i <= n; i++) Kit.MeshObj(p, bulb, Kit.Glow(Kit.Hex(colours[i % colours.Length]), 2.4f), pts[i]);
    }
    /// Framed or plain poster of a character.
    public static void Poster(Transform p, string id, int variant, Vector3 pos, float h, float yaw, float tilt = 0, string frame = null)
    {
        var t = Girl.Poster(id, variant); if (!t) t = Girl.Poster("bia", variant); if (!t) return; float w = h * t.width / t.height; var n = Kit.Node(p, pos, "poster", new Vector3(0, yaw, tilt)).transform; Material m; if (!posters.TryGetValue(t, out m) || !m) posters[t] = m = Kit.TexMat(t, .45f); Kit.Card(n, new Vector3(0, 0, frame != null ? -.026f : -.006f), new Vector2(w, h), m); if (frame != null) Kit.Box(n, new Vector3(0, 0, -.008f), new Vector3(w + .07f, h + .07f, .024f), Kit.Mat(Kit.Hex(frame), .4f), false);
    }
    static readonly Dictionary<Texture, Material> posters = new Dictionary<Texture, Material>();
}

/// Turns its transform (fans, wheels, signs).
public class Spinner : MonoBehaviour { public Vector3 axis = Vector3.up; public float speed = 180, swing; float t; Quaternion q0; void Start() { q0 = transform.localRotation; } void Update() { if (swing > 0) { t += Time.deltaTime; transform.localRotation = q0 * Quaternion.AngleAxis(Mathf.Sin(t * speed) * swing, axis); } else transform.Rotate(axis, speed * Time.deltaTime, Space.Self); } }
