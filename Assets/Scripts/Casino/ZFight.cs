using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Developer check: finds surfaces of different materials that lie (almost) at the same depth, face the same way and overlap, so they would flicker.
public static class ZFight
{
    struct T { public Vector3 a, b, c, n; public float d, area; public int m; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Reg() { SelfTest.Do["zfight"] = () => Run(new Bounds(new Vector3(48, 4, -18), new Vector3(29.4f, 12, 26))); }
    /// Logs every pair closer than 'gap' with more than 4 cm2 in common, largest first.
    public static void Run(Bounds area, float gap = .0045f)
    {
        var mats = new List<string>(); var by = new Dictionary<Vector3Int, List<T>>(); int skipped = 0, total = 0; var tr = new List<int>(); var vs = new List<Vector3>(); var cs = new List<Color32>(); var all = new List<T>(); var ids = new Dictionary<string, int>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || !r.bounds.Intersects(area)) continue; var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || r.GetComponent<TextMesh>()) continue; var me = f.sharedMesh; if (!me.isReadable) { skipped++; continue; } me.GetVertices(vs); me.GetColors(cs); var w = r.localToWorldMatrix; var ms = r.sharedMaterials;
            for (int s = 0; s < me.subMeshCount; s++)
            {
                var mt = ms[Mathf.Min(s, ms.Length - 1)]; if (!mt) continue; string bn = mt.GetInstanceID() + "|" + mt.name + "|" + (mt.HasProperty("_Color") ? ColorUtility.ToHtmlStringRGB(mt.color) : "") + "|"; bool tint = mt.name == "flat" && cs.Count == vs.Count; Color32 last = new Color32(1, 2, 3, 4); int mi = -1; me.GetTriangles(tr, s);
                for (int i = 0; i < tr.Count; i += 3)
                {
                    if (mi < 0 || tint && !cs[tr[i]].Equals(last)) { string mn = bn; if (tint) { last = cs[tr[i]]; mn += ColorUtility.ToHtmlStringRGB(last); } if (!ids.TryGetValue(mn, out mi)) { ids[mn] = mi = mats.Count; mats.Add(mn); } } var t = new T { a = w.MultiplyPoint3x4(vs[tr[i]]), b = w.MultiplyPoint3x4(vs[tr[i + 1]]), c = w.MultiplyPoint3x4(vs[tr[i + 2]]), m = mi }; if (!area.Contains(t.a) && !area.Contains(t.b) && !area.Contains(t.c)) continue; var x = Vector3.Cross(t.b - t.a, t.c - t.a); t.area = x.magnitude / 2; if (t.area < .0006f) continue; t.n = x.normalized; t.d = Vector3.Dot(t.n, t.a); total++;
                    var k = Vector3Int.RoundToInt(t.n * 40); List<T> l; if (!by.TryGetValue(k, out l)) by[k] = l = new List<T>(); l.Add(t); all.Add(t);
                }
            }
        }
        var found = new Dictionary<string, float>(); var where = new Dictionary<string, Vector3>(); var spot = new Dictionary<string, Vector3>();
        foreach (var l in by.Values)
        {
            l.Sort((p, q) => p.d.CompareTo(q.d)); for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count && l[j].d - l[i].d < gap; j++)
                {
                    var p = l[i]; var q = l[j]; if (p.m == q.m || Vector3.Dot(p.n, q.n) < .9995f) continue; Vector3 at; float o = Common(p, q, out at); if (o < .0004f || Buried(all, at + q.n * .012f, q.n)) continue;
                    string k = (Name(mats[p.m]) + "  <>  " + Name(mats[q.m])) + "  n=" + p.n.ToString("F1") + " d=" + q.d.ToString("F2"); float v; found.TryGetValue(k, out v); found[k] = v + o; where[k] = new Vector3(q.d - p.d, 0, 0); spot[k] = at - new Vector3(48, 0, -8);
                }
        }
        Debug.Log("[zfight] triangles " + total + " unreadable meshes " + skipped + " places " + found.Count); foreach (var kv in found.OrderByDescending(x => x.Value).Take(24)) Debug.Log("[zfight] " + (kv.Value * 1e4f).ToString("F0") + " cm2 gap " + (where[kv.Key].x * 1000).ToString("F1") + " mm  " + kv.Key + " at " + spot[kv.Key].ToString("F1"));
    }
    static string Name(string m) { var p = m.Split('|'); return p[1].Substring(0, Mathf.Min(34, p[1].Length)) + "#" + p[2] + "/" + p[3]; }
    // looking out from the surface, the first thing met is the inside of something (or a wall right in front): nobody can see this place
    static bool Buried(List<T> all, Vector3 o, Vector3 dir)
    {
        float best = 40; bool inside = false; foreach (var t in all) { float dn = Vector3.Dot(dir, t.n); if (Mathf.Abs(dn) < 1e-4f) continue; float k = (t.d - Vector3.Dot(t.n, o)) / dn; if (k < 0 || k >= best) continue; var p = o + dir * k; if (Vector3.Dot(Vector3.Cross(t.b - t.a, p - t.a), t.n) < 0 || Vector3.Dot(Vector3.Cross(t.c - t.b, p - t.b), t.n) < 0 || Vector3.Dot(Vector3.Cross(t.a - t.c, p - t.c), t.n) < 0) continue; best = k; inside = dn > 0; }
        return inside || best < .015f;
    }
    // area of the intersection of two coplanar triangles (clip one against the other)
    static float Common(T p, T q, out Vector3 at)
    {
        var poly = new List<Vector3> { p.a, p.b, p.c }; var e = new[] { q.a, q.b, q.c }; at = p.a;
        for (int i = 0; i < 3 && poly.Count > 2; i++) { var o = e[i]; var side = Vector3.Cross(q.n, e[(i + 1) % 3] - o).normalized; var r = new List<Vector3>(); for (int k = 0; k < poly.Count; k++) { Vector3 u = poly[k], v = poly[(k + 1) % poly.Count]; float du = Vector3.Dot(u - o, side), dv = Vector3.Dot(v - o, side); if (du >= 0) r.Add(u); if (du * dv < 0) r.Add(Vector3.Lerp(u, v, du / (du - dv))); } poly = r; }
        if (poly.Count < 3) return 0; var s = Vector3.zero; at = Vector3.zero; for (int k = 1; k + 1 < poly.Count; k++) s += Vector3.Cross(poly[k] - poly[0], poly[k + 1] - poly[0]); foreach (var v in poly) at += v / poly.Count; return s.magnitude / 2;
    }
}
