using System;
using System.Collections.Generic;
using UnityEngine;

/// House and garage follow the style too: everything pink is repainted in plain colours unless the Kawaii look is on, and some things (posters, plush cats, fairy lights) only exist in one of the two.
public static class EstiloCasa
{
    class Two { public Material own, cute, plain; } class Part { public bool cute, still; public Transform at; public Action<Transform> make; public GameObject node; }
    static readonly List<Two> two = new List<Two>(); static readonly List<Part> parts = new List<Part>(); static readonly Dictionary<Material, Material> repaint = new Dictionary<Material, Material>(); static readonly HashSet<Material> mine = new HashSet<Material>();
    /// Forgets what went away with an old world. The house is built before the workshop, so nothing living may be thrown out here.
    public static void Prune() { two.RemoveAll(t => !t.own); parts.RemoveAll(p => !p.at); mine.RemoveWhere(m => !m); }

    /// One material that looks like `cute` in the Kawaii style and like `plain` in all others.
    public static Material Dual(Material cute, Material plain)
    {
        var m = new Material(cute) { name = "duo_" + cute.name }; if (!m.mainTexture) { m.mainTexture = Texture2D.whiteTexture; if (!plain.mainTexture) plain = new Material(plain) { mainTexture = Texture2D.whiteTexture }; if (!cute.mainTexture) cute = new Material(cute) { mainTexture = Texture2D.whiteTexture }; } // with a texture it is never baked into the vertex colours of the merged mesh
        var t = new Two { own = m, cute = cute, plain = plain }; two.Add(t); mine.Add(m); Set(t); return m;
    }
    static void Set(Two t) { string n = t.own.name; var f = Look.Kawaii ? t.cute : t.plain; t.own.shader = f.shader; t.own.CopyPropertiesFromMaterial(f); t.own.name = n; }
    static bool Pinkish(Color c, out Color to)
    {
        float h, s, v, k = c.maxColorComponent; to = c; if (k < .02f) return false; var q = c / Mathf.Max(1, k); Color.RGBToHSV(q, out h, out s, out v); h *= 360; if (h < 252 || h > 352 || s < .05f || v < .25f) return false;
        string hex = h < 292 ? s > .3f ? "3f6a72" : "a9bdb8" : s > .45f ? "a4502f" : s > .16f ? "8aa39a" : "ebe3cf"; to = Kit.Hex(hex); to = to * Mathf.Max(1, k); to.a = c.a; return true;
    }
    /// Gives every pink or lilac surface below `root` a twin in plain colours. Call before the meshes are merged.
    public static void Repaint(Transform root, string only = null)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var ms = r.sharedMaterials; bool any = false; for (int i = 0; i < ms.Length; i++)
            {
                var m = ms[i]; Material o; if (!m || only != null && !m.name.Contains(only) || mine.Contains(m) || !m.HasProperty("_Color")) continue; if (!repaint.TryGetValue(m, out o) || !ReferenceEquals(o, null) && !o) { o = null; Color c, e = Color.black; bool a = Pinkish(m.color, out c), b = m.HasProperty("_Emission") && Pinkish(m.GetColor("_Emission"), out e); if (a || b) { var pl = new Material(m); if (a) pl.color = c; if (b) pl.SetColor("_Emission", Kit.Hex("ffd9a0") * m.GetColor("_Emission").maxColorComponent); o = Dual(m, pl); } repaint[m] = o; }
                if (o) { ms[i] = o; any = true; }
            }
            if (any) r.sharedMaterials = ms;
        }
        foreach (var t in root.GetComponentsInChildren<TextMesh>(true)) { Color c; if (Pinkish(t.color, out c)) { var x = t; var was = t.color; Only(true, t.transform, _ => x.color = was, false); Only(false, t.transform, _ => x.color = Kit.Hex("8c3c1a"), false); } }
    }
    /// Things that exist in one of the two worlds only (cute = Kawaii). They are built when they are needed for the first time; `still` = merge them.
    public static void Only(bool cute, Transform at, Action<Transform> make, bool still = true) { parts.Add(new Part { cute = cute, at = at, make = make, still = still }); }
    /// Call after merging the place, and whenever the style changes.
    public static void Refresh()
    {
        foreach (var t in two) if (t.own) Set(t);
        foreach (var p in parts)
        {
            if (!p.at) continue; bool on = p.cute == Look.Kawaii; if (!on) { if (p.node) p.node.SetActive(false); continue; } if (p.node && p.still) { p.node.SetActive(true); continue; } if (p.node) UnityEngine.Object.Destroy(p.node);
            p.node = Kit.Node(p.at, Vector3.zero, p.cute ? "kawaii" : "simples"); try { p.make(p.node.transform); } catch (Exception e) { Debug.LogException(e); } if (p.still) { Town.Merge(p.node.transform, 0); OwnMesh.Adopt(p.node.transform); }
        }
    }
    /// The little bin: a face and ears in the Kawaii look, a dented drum with a lid otherwise.
    public static void Plain(Transform body, Transform lid)
    {
        var face = new List<Renderer>(); foreach (var r in body.GetComponentsInChildren<Renderer>(true)) { bool ear = r.transform.parent == lid && r.transform.localPosition.y > .07f, f = r.transform.parent == body && r.transform.localPosition.z < -.15f && r.transform.localPosition.y > .15f; if (ear || f) face.Add(r); }
        Repaint(body); System.Action<bool> S = on => { foreach (var r in face) if (r) r.enabled = on; }; Only(true, body, _ => S(true), false); Only(false, body, q => { S(false); var st = Kit.Mat(Kit.Hex("6d7a74"), .5f, .4f); foreach (float y in new[] { .2f, .4f }) Kit.Torus(q, new Vector3(0, y, 0), .19f + y * .05f, .008f, st, new Vector3(90, 0, 0)); Kit.Text(q, new Vector3(0, .30f, -.212f), "LIXO", .06f, Kit.Hex("f3e6c4")); }, false);
    }
    /// Car print in a thin frame.
    public static void Print(Transform p, string cell, Vector3 at, float h, float yaw, string frame = "5a3a22") { var n = Kit.Node(p, at, "quadro", new Vector3(0, yaw, 0)).transform; float w = h * .711f; Kit.Box(n, new Vector3(0, 0, .002f), new Vector3(w + .05f, h + .05f, .018f), Kit.Mat(Kit.Hex(frame), .4f), false); Deco.Pic(cell, n, new Vector3(0, 0, -.0125f), w, h); }
    /// The hanging sign of a place: iron-cornered wood, or the pink one.
    public static void Sign(Transform p, Vector3 at, string text, string small, float scale, bool back = false)
    {
        Only(false, p, q => { var n = Kit.Model("Models/v_placa", q, at, back ? 180 : 0, scale).transform; });
        Only(false, p, q => { var n = Kit.Node(q, at, "placa", new Vector3(0, back ? 180 : 0, 0)).transform; Kit.Text(n, new Vector3(0, .05f * scale, -.03f * scale), text, .2f * scale * Mathf.Min(1, 10.2f / text.Length), Kit.Hex("f3e6c4")); Kit.Text(n, new Vector3(0, -.115f * scale, -.03f * scale), small, .085f * scale * Mathf.Min(1, 27f / small.Length), Kit.Hex("e0b878")); }, false);
    }
}
