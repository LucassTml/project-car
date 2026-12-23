using System.Collections.Generic;
using UnityEngine;

/// A vehicle body made in Blender (Resources/Models/cars/<id>.fbx, generator in src~): meshes by "part.material", pivots by part.
public class CarModel
{
    public class Piece { public string part, mat; public Mesh mesh; }
    public readonly List<Piece> pieces = new List<Piece>(); public readonly Dictionary<string, Vector3> pivot = new Dictionary<string, Vector3>();
    static readonly Dictionary<string, CarModel> all = new Dictionary<string, CarModel>();
    public static Shader Sh(string n) { return Resources.Load<Shader>("Models/cars/" + n); }

    public static CarModel Get(string id)
    {
        CarModel m; if (all.TryGetValue(id, out m)) return m; var pf = Resources.Load<GameObject>("Models/cars/" + id); if (!pf) { Debug.LogError("no vehicle model " + id); all[id] = m = id == "gol" ? new CarModel() : Get("gol"); return m; }
        m = new CarModel(); foreach (var _ in Read(id, m, pf)) { } MirrorFix.Apply(m, id); all[id] = m; return m;
    }
    /// The same work, one mesh per frame, before the car is needed.
    public static System.Collections.IEnumerator Warm(string id) { var pf = Resources.Load<GameObject>("Models/cars/" + id); if (all.ContainsKey(id) || !pf) yield break; var m = new CarModel(); foreach (var _ in Read(id, m, pf)) { yield return null; if (all.ContainsKey(id)) yield break; } MirrorFix.Apply(m, id); all[id] = m; }
    static IEnumerable<int> Read(string id, CarModel m, GameObject pf)
    {
        var inv = pf.transform.worldToLocalMatrix; foreach (var f in pf.GetComponentsInChildren<MeshFilter>(true))
        {
            string n = f.name; int d = n.IndexOf('.'); if (d < 0) continue; string part = n.Substring(0, d), mat = n.Substring(d + 1); var mx = inv * f.transform.localToWorldMatrix; Vector3 pv = mx.GetColumn(3); var src = f.sharedMesh; mx.SetColumn(3, new Vector4(0, 0, 0, 1));
            var v = src.vertices; var nr = src.normals; bool turned = (mx.GetColumn(0) - new Vector4(1, 0, 0, 0)).sqrMagnitude + (mx.GetColumn(1) - new Vector4(0, 1, 0, 0)).sqrMagnitude > 1e-6f; if (turned) for (int i = 0; i < v.Length; i++) { v[i] = mx.MultiplyPoint3x4(v[i]); nr[i] = mx.MultiplyVector(nr[i]).normalized; }
            var p = new List<Vector4>(v.Length); for (int i = 0; i < v.Length; i++) p.Add(new Vector4(v[i].x + pv.x, v[i].y + pv.y, v[i].z + pv.z, 1)); var me = new Mesh { name = id + "." + n }; if (v.Length > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; me.SetVertices(v); me.SetNormals(nr); me.SetColors(src.colors32); me.SetUVs(0, src.uv); me.SetUVs(1, src.uv2); me.SetUVs(2, p); me.SetTriangles(src.triangles, 0); me.RecalculateBounds(); m.pieces.Add(new Piece { part = part, mat = mat, mesh = me }); m.pivot[part] = pv; yield return 0;
        }
    }
    public bool Has(string part) { return pivot.ContainsKey(part); }
    public Mesh Find(string part, string mat) { foreach (var p in pieces) if (p.part == part && p.mat == mat) return p.mesh; return null; }

    // ---- shared materials for parts that are not tied to one vehicle: 5 steps of rust
    static readonly Material[] trims = new Material[10];
    public static Material Trim(float cond = 1, bool race = false)
    {
        int k = Mathf.Clamp(Mathf.RoundToInt((1 - Mathf.Clamp01(cond)) * 4), 0, 4) + (race ? 5 : 0); if (trims[k]) return trims[k]; var m = new Material(Sh("CarTrim")) { name = "trim" + k }; m.SetFloat("_Rust", (k % 5) * .25f); if (race) m.SetColor("_Tint", Kit.Hex("ffb3d4")); return trims[k] = m;
    }
}
