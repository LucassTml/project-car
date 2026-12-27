using System.Collections.Generic;
using UnityEngine;

/// The outside mirrors were modelled pointing straight back, so the driver saw their edge. This turns each housing towards the driver's seat and moves it to a place the pillars do not hide.
/// Table: car -> left x,y,z,yaw then right x,y,z,yaw (metres and degrees, car space), found by the self-test "mirfit".
public static class MirrorFix
{
    public struct Pose { public Vector3 off; public float yaw; }
    const float Size = 1.18f;
    public static readonly Dictionary<string, float[]> Table = new Dictionary<string, float[]> {
        { "gol", new[] { 0.04f, 0.02f, 0.00f, -15f, -0.04f, 0.02f, 0.32f, 23f } },
        { "fusca", new[] { 0.04f, 0.06f, 0.08f, -12f, -0.04f, 0.06f, -0.04f, 28f } },
        { "opala", new[] { 0.00f, 0.02f, 0.04f, -14f, -0.04f, 0.06f, 0.24f, 23f } },
        { "chevette", new[] { 0.00f, 0.02f, 0.04f, -13f, -0.04f, 0.02f, 0.28f, 23f } },
        { "uno", new[] { 0.04f, 0.02f, -0.04f, -14f, -0.04f, 0.02f, 0.36f, 22f } },
        { "kombi", new[] { 0.04f, 0.06f, 0.04f, -21f, -0.04f, 0.10f, 0.00f, 32f } },
        { "brasilia", new[] { 0.04f, 0.02f, 0.08f, -13f, -0.04f, 0.02f, 0.40f, 22f } },
        { "miata", new[] { 0.04f, 0.02f, 0.12f, -15f, -0.04f, 0.02f, 0.36f, 24f } },
        { "m3", new[] { -0.04f, 0.02f, 0.00f, -15f, -0.04f, -0.02f, 0.28f, 22f } },
        { "supra", new[] { -0.04f, 0.02f, 0.04f, -14f, -0.04f, -0.02f, 0.28f, 22f } },
        { "voyage", new[] { 0.04f, 0.02f, 0.00f, -15f, -0.04f, 0.02f, 0.32f, 23f } },
        { "parati", new[] { 0.04f, 0.02f, 0.00f, -15f, -0.04f, 0.02f, 0.32f, 23f } },
        { "saveiro", new[] { 0.00f, 0.02f, 0.04f, -18f, -0.04f, -0.02f, 0.44f, 24f } },
        { "corsa", new[] { 0.04f, 0.02f, -0.04f, -15f, -0.04f, 0.02f, 0.32f, 23f } },
        { "palio", new[] { 0.04f, 0.02f, -0.04f, -16f, -0.04f, 0.02f, 0.32f, 23f } },
        { "strada", new[] { 0.04f, 0.02f, -0.04f, -19f, -0.04f, -0.02f, 0.44f, 24f } },
        { "monza", new[] { 0.00f, 0.02f, 0.04f, -16f, -0.04f, 0.02f, 0.32f, 24f } },
        { "escort", new[] { 0.04f, 0.02f, 0.00f, -15f, -0.04f, 0.02f, 0.32f, 23f } },
        { "santana", new[] { 0.00f, 0.02f, 0.04f, -16f, -0.04f, 0.02f, 0.32f, 24f } },
        { "delrey", new[] { 0.00f, 0.02f, 0.04f, -16f, -0.04f, 0.02f, 0.32f, 24f } },
        { "puma", new[] { 0.00f, 0.02f, 0.04f, -13f, -0.04f, -0.02f, 0.32f, 22f } },
        { "civic", new[] { 0.00f, 0.02f, -0.04f, -17f, -0.04f, -0.02f, 0.32f, 23f } },
        { "c20", new[] { 0.04f, -0.02f, 0.60f, -13f, -0.04f, -0.02f, 0.48f, 25f } },
        { "furgao", new[] { 0.04f, 0.06f, 0.04f, -21f, -0.04f, 0.10f, 0.00f, 32f } },
        { "kombipk", new[] { 0.04f, 0.06f, 0.04f, -21f, -0.04f, 0.10f, 0.00f, 32f } },
        { "fiorino", new[] { 0.04f, 0.02f, -0.04f, -14f, -0.04f, 0.02f, 0.36f, 22f } },
        { "besta", new[] { 0.00f, 0.02f, 0.08f, -22f, -0.04f, 0.06f, -0.04f, 34f } },
        { "guincho", new[] { 0.04f, 0.02f, -0.04f, -24f, -0.04f, -0.02f, 0.48f, 26f } },
        { "sprinter", new[] { 0.04f, 0.06f, 0.04f, -23f, 0.00f, 0.06f, 0.00f, 34f } },
        { "maverick", new[] { -0.68f, 0.02f, -0.07f, -15f, 0.60f, -0.02f, 0.17f, 23f } },
        { "charger", new[] { -0.39f, 0.02f, -0.11f, -17f, 0.31f, -0.02f, 0.17f, 24f } },
        { "etype", new[] { 0.00f, 0.02f, 0.00f, -14f, -0.04f, 0.06f, 0.24f, 24f } },
        { "p911", new[] { 0.04f, 0.06f, 0.08f, -13f, -0.04f, 0.06f, 0.36f, 23f } },
        { "r34", new[] { 0.00f, 0.02f, -0.08f, -17f, -0.04f, -0.02f, 0.32f, 23f } },
        { "rx7", new[] { 0.00f, 0.02f, 0.04f, -14f, -0.04f, 0.06f, 0.28f, 23f } },
        { "gt3", new[] { 0.04f, 0.02f, 0.04f, -15f, -0.04f, 0.02f, 0.40f, 23f } },
        { "m4", new[] { -0.04f, 0.02f, -0.08f, -19f, -0.04f, 0.02f, -0.20f, 32f } },
    };
    public static bool Get(string id, int side, out Pose p) { float[] f; p = new Pose(); if (!Table.TryGetValue(id, out f)) return false; int k = side == 0 ? 0 : 4; p.off = new Vector3(f[k], f[k + 1], f[k + 2]); p.yaw = f[k + 3]; return true; }
    static Vector3 Turn(Vector3 v, Vector3 c, Pose p) { return Quaternion.Euler(0, p.yaw, 0) * ((v - c) * Size) + c + p.off; }

    /// Vertices of all loose bits that lie completely around the mirror glass centred on c (the housing and its foot).
    public static bool[] Housing(Vector3[] v, int[] tri, Vector3 pivot, Vector3 c)
    {
        var box = new Bounds(c + new Vector3(0, -.02f, .07f), new Vector3(.46f, .52f, .40f)); int n = v.Length; var inn = new bool[n]; int cnt = 0; for (int i = 0; i < n; i++) if (box.Contains(v[i] + pivot)) { inn[i] = true; cnt++; } if (cnt == 0) return null;
        var up = new int[n]; for (int i = 0; i < n; i++) up[i] = i; System.Func<int, int> F = null; F = a => { while (up[a] != a) { up[a] = up[up[a]]; a = up[a]; } return a; };
        var weld = new Dictionary<Vector3Int, int>(); for (int i = 0; i < n; i++) if (inn[i]) { var k = Vector3Int.RoundToInt(v[i] * 2000); int o; if (weld.TryGetValue(k, out o)) up[F(i)] = F(o); else weld[k] = i; }
        var bad = new HashSet<int>(); var cut = new List<int>(); for (int t = 0; t < tri.Length; t += 3) { int a = tri[t], b = tri[t + 1], d = tri[t + 2]; bool x = inn[a], y = inn[b], z = inn[d]; if (!x && !y && !z) continue; if (x && y && z) { up[F(b)] = F(a); up[F(d)] = F(a); } else { if (x) cut.Add(a); if (y) cut.Add(b); if (z) cut.Add(d); } } foreach (int q in cut) bad.Add(F(q));
        bool any = false; for (int i = 0; i < n; i++) { if (inn[i] && bad.Contains(F(i))) inn[i] = false; any |= inn[i]; } return any ? inn : null;
    }
    /// Loose bits among the housing vertices: representative -> vertices.
    public static Dictionary<int, List<int>> Bits(Vector3[] v, int[] tri, bool[] h)
    {
        int n = v.Length; var up = new int[n]; for (int i = 0; i < n; i++) up[i] = i; System.Func<int, int> F = null; F = a => { while (up[a] != a) { up[a] = up[up[a]]; a = up[a]; } return a; }; var weld = new Dictionary<Vector3Int, int>(); for (int i = 0; i < n; i++) if (h[i]) { var k = Vector3Int.RoundToInt(v[i] * 2000); int o; if (weld.TryGetValue(k, out o)) up[F(i)] = F(o); else weld[k] = i; } for (int t = 0; t < tri.Length; t += 3) if (h[tri[t]] && h[tri[t + 1]] && h[tri[t + 2]]) { up[F(tri[t + 1])] = F(tri[t]); up[F(tri[t + 2])] = F(tri[t]); }
        var r = new Dictionary<int, List<int>>(); for (int i = 0; i < n; i++) if (h[i]) { int f = F(i); List<int> l; if (!r.TryGetValue(f, out l)) r[f] = l = new List<int>(); l.Add(i); } return r;
    }
    public static string Describe(CarModel m, int s) { string part = CarBody.MirrorNames[s], o = ""; var c = Centre(m, part); foreach (var pc in m.pieces) if (pc.mat == "paint" || pc.mat == "trim") { var v = pc.mesh.vertices; var pv = m.pivot[pc.part]; var tr = pc.mesh.triangles; var h = Housing(v, tr, pv, c); if (h == null) continue; foreach (var b in Bits(v, tr, h)) { var q = new Bounds(v[b.Value[0]] + pv - c, Vector3.zero); foreach (int i in b.Value) q.Encapsulate(v[i] + pv - c); o += "\n      " + pc.part + "." + pc.mat + " n" + b.Value.Count + " min " + q.min.ToString("F3") + " max " + q.max.ToString("F3"); } } return o; }
    public static Vector3 Centre(CarModel m, string part) { var me = m.Find(part, "mirror"); return me ? m.pivot[part] + me.bounds.center : Vector3.zero; }

    /// Moves the housings inside the shared meshes, once per model.
    public static void Apply(CarModel m, string id)
    {
        if (!Table.ContainsKey(id) || System.Environment.CommandLine.Contains("mirfit")) return; for (int s = 0; s < 3; s += 2)
        {
            string part = CarBody.MirrorNames[s]; if (!m.Has(part)) continue; Seat(m, id, s); Pose p; Get(id, s, out p); var c = Centre(m, part); var q = Quaternion.Euler(0, p.yaw, 0);
            foreach (var pc in m.pieces) if ((pc.mat == "paint" || pc.mat == "trim") && !pc.part.StartsWith("wheel") && !pc.part.StartsWith("lodw")) { var v = pc.mesh.vertices; var pv = m.pivot[pc.part]; var h = Housing(v, pc.mesh.triangles, pv, c); if (h == null) continue; var nr = pc.mesh.normals; for (int i = 0; i < v.Length; i++) if (h[i]) { v[i] = Turn(v[i] + pv, c, p) - pv; nr[i] = q * nr[i]; } pc.mesh.vertices = v; pc.mesh.normals = nr; pc.mesh.RecalculateBounds(); }
        }
    }
    // The back of most housings is slanted and stuck through the flat glass (half of it was hidden): the glass is laid onto the housing instead. x = depth, y = extra yaw.
    static readonly Dictionary<string, Vector2> seat = new Dictionary<string, Vector2>();
    static Vector2 Seat(CarModel m, string id, int s)
    {
        Vector2 r; string key = id + s; if (seat.TryGetValue(key, out r)) return r; string part = CarBody.MirrorNames[s]; var c = Centre(m, part); var sz = m.Find(part, "mirror").bounds.size; float[] z = { 0, 0 };
        foreach (var pc in m.pieces) if ((pc.mat == "paint" || pc.mat == "trim") && !pc.part.StartsWith("wheel") && !pc.part.StartsWith("lod")) { var v = pc.mesh.vertices; var pv = m.pivot[pc.part]; var tr = pc.mesh.triangles; var h = Housing(v, tr, pv, c); if (h == null) continue; for (int t = 0; t < tr.Length; t += 3) if (h[tr[t]] && h[tr[t + 1]] && h[tr[t + 2]]) { Vector3 a = v[tr[t]] + pv - c, b = v[tr[t + 1]] + pv - c, d = v[tr[t + 2]] + pv - c; for (int k = 0; k < 2; k++) foreach (float y in new[] { -.3f, 0, .3f }) { float x0 = (k == 0 ? -.4f : .4f) * sz.x, y0 = y * sz.y, den = (b.y - d.y) * (a.x - d.x) + (d.x - b.x) * (a.y - d.y); if (Mathf.Abs(den) < 1e-9f) continue; float u = ((b.y - d.y) * (x0 - d.x) + (d.x - b.x) * (y0 - d.y)) / den, w = ((d.y - a.y) * (x0 - d.x) + (a.x - d.x) * (y0 - d.y)) / den; if (u < 0 || w < 0 || u + w > 1) continue; z[k] = Mathf.Min(z[k] == 0 ? 1 : z[k], u * a.z + w * b.z + (1 - u - w) * d.z); } } }
        if (Mathf.Min(z[0], z[1]) > 0 || z[0] == 0 && z[1] == 0) r = Vector2.zero; else r = new Vector2((z[0] + z[1]) / 2 - .0025f, -Mathf.Atan2(z[1] - z[0], sz.x * .8f) * Mathf.Rad2Deg); return seat[key] = r;
    }
    /// Puts the glass (its own renderer) into the moved housing.
    public static void Place(CarModel m, string id, Renderer[] mir)
    {
        for (int s = 0; s < 3; s += 2) { Pose p; if (!mir[s] || !Get(id, s, out p)) continue; var t = mir[s].transform; var c = mir[s].GetComponent<MeshFilter>().sharedMesh.bounds.center; var st = seat.TryGetValue(id + s, out var q0) ? q0 : Vector2.zero; t.localRotation = Quaternion.Euler(0, p.yaw + st.y, 0); t.localScale = Vector3.one * Size; t.localPosition = c + p.off - t.localRotation * (c * Size) + Quaternion.Euler(0, p.yaw, 0) * new Vector3(0, 0, st.x * Size); }
    }

    /// Self-test helper: looks for the pose with the best view from the driver's eye. Returns "x,y,z,yaw" plus how much of the glass can be seen.
    public static string Fit(CarModel m, int s, Vector3 eye, out float[] best, out float before, out float after)
    {
        string part = CarBody.MirrorNames[s]; best = new float[4]; before = after = 0; if (!m.Has(part)) return "no mirror"; var c = Centre(m, part); var sz = m.Find(part, "mirror").bounds.size * Size; var root = new GameObject("fit").transform; Vector3 far = new Vector3(0, 500, 0); root.position = far; int parts = 0;
        foreach (var pc in m.pieces) if ((pc.mat == "paint" || pc.mat == "trim") && !pc.part.StartsWith("lod") && !pc.part.StartsWith("wheel") && !pc.part.StartsWith("needle") && !pc.part.StartsWith("wiper")) { var v = pc.mesh.vertices; var tr = pc.mesh.triangles; var pv = m.pivot[pc.part]; var h = Housing(v, tr, pv, c); if (h != null) { parts++; var k = new List<int>(); for (int t = 0; t < tr.Length; t += 3) if (!h[tr[t]]) { k.Add(tr[t]); k.Add(tr[t + 1]); k.Add(tr[t + 2]); } tr = k.ToArray(); } if (tr.Length < 3) continue; var me = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; var bt = new int[tr.Length * 2]; for (int t = 0; t < tr.Length; t += 3) { bt[t] = tr[t]; bt[t + 1] = tr[t + 1]; bt[t + 2] = tr[t + 2]; bt[tr.Length + t] = tr[t]; bt[tr.Length + t + 1] = tr[t + 2]; bt[tr.Length + t + 2] = tr[t + 1]; } me.vertices = v; me.triangles = bt; var g = new GameObject("c"); g.transform.SetParent(root, false); g.transform.localPosition = pv; g.AddComponent<MeshCollider>().sharedMesh = me; }
        Physics.SyncTransforms(); float o = s == 0 ? -1 : 1, top = -99; System.Func<Vector3, float, float> See = (off, yaw) => { int hit = 0, n = 0; var q = Quaternion.Euler(0, yaw, 0); for (int i = -2; i <= 2; i++) for (int j = -1; j <= 1; j++) { var w = far + c + off + q * new Vector3(i * .23f * sz.x, j * .4f * sz.y, 0); n++; if (!Physics.Linecast(far + eye, w, 1, QueryTriggerInteraction.Ignore)) hit++; } return hit / (float)n; };
        System.Func<Vector3, float> Yaw = off => { var d = eye - (c + off); d.y = 0; d.Normalize(); var b = (d + Vector3.back).normalized; return Mathf.Atan2(-b.x, -b.z) * Mathf.Rad2Deg; }; before = See(Vector3.zero, 0) * Mathf.Abs(Vector3.Dot((eye - c).normalized, Vector3.back)); float gap0 = Gap(far + c, o); Vector3 pre = Vector3.zero; if (Mathf.Abs(c.x) < .5f) { RaycastHit h; float z = Mathf.Min(c.z, eye.z + .85f); pre = new Vector3(o * .98f - c.x, 0, z - c.z); if (Physics.Raycast(far + new Vector3(o * 1.6f, c.y - .06f, z), new Vector3(-o, 0, 0), out h, 1.5f, 1)) pre.x = h.point.x + o * .09f - c.x; gap0 = .05f; } // modelled in the middle of the bonnet
        for (float dz = -.2f; dz < .62f; dz += .04f) for (float dx = -.04f; dx < .15f; dx += .04f) for (float dy = -.06f; dy < .15f; dy += .04f)
                {
                    var off = pre + new Vector3(o * dx, dy, dz); float yaw = Yaw(off), see = See(off, yaw); var to = c + off - eye; float turn = Vector3.Angle(new Vector3(to.x, 0, to.z), Vector3.forward), face = Mathf.Cos(yaw * Mathf.Deg2Rad); if (Physics.CheckBox(far + c + off + Vector3.forward * .05f, new Vector3(sz.x * .42f, sz.y * .42f, .05f), Quaternion.Euler(0, yaw, 0), 1)) continue; float gap = Mathf.Max(0, Gap(far + c + off, o) - Mathf.Max(gap0, .05f)); float sc = see * face * 10 - turn / 90 * 2.2f - (off - pre).magnitude * 1.6f - gap * 14; if (sc > top) { top = sc; after = see * face; best = new[] { off.x, off.y, off.z, yaw }; }
                }
        Object.DestroyImmediate(root.gameObject); return "bits " + parts + " turn " + Vector3.Angle(new Vector3(c.x + best[0] - eye.x, 0, c.z + best[2] - eye.z), Vector3.forward).ToString("F0") + "°";
    }
    static float Gap(Vector3 w, float o) { RaycastHit h; float b = .5f; foreach (float y in new[] { 0, -.08f, -.15f }) foreach (float z in new[] { 0, .08f }) if (Physics.Raycast(w + new Vector3(0, y, z), new Vector3(-o, 0, 0), out h, .5f, 1)) b = Mathf.Min(b, h.distance); return b; }
}
