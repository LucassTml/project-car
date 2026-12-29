using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

/// Self-test "voando10": nothing in the world hangs in the air or is buried. Every piece is written down before Town.Merge melts it into bigger meshes; afterwards it is compared with the real ground meshes.
/// Self-test "vista10": pictures and costs from a free camera (TestOutput/vista.txt: name,x,y,z,yaw,pitch[,hour[,quality]] per line, y above the ground when it starts with +).
public static class Air
{
    public static readonly bool On = Environment.CommandLine.Contains("voando10") || Environment.CommandLine.Contains("vista10x"); const int L = 31, M = 1 << L;
    public class Bit { public string name, unit, area; public Vector3 at; public Bounds b; public Vector3[] foot; public bool ok, tree, still; public int id, par; public float gap; }
    public static readonly List<Bit> All = new List<Bit>(); static Transform host; static readonly HashSet<string> leafy = new HashSet<string> { "tronco", "mata", "folha" };
    public static void Note(MeshFilter f, Renderer r, Transform root, bool still = true)
    {
        if (!host) { host = new GameObject("airtest").transform; All.Clear(); } var b = r.bounds; var t = f.transform; if (Mathf.Max(b.size.x, b.size.z) > 20) { if (!leafy.Contains(f.name) && (!t.parent || t.parent.name != "arvore")) { Solid(f.sharedMesh, t.localToWorldMatrix, L); return; } }
        var m = f.sharedMesh.bounds; var u = t; while (u.parent && u.parent != root && u.parent.name != "up") u = u.parent; var p = t.parent; string n = t.name; if (p && p != root) n = p.name + "/" + n; var q = new Bit { name = n, unit = u.name, id = u.GetInstanceID(), par = p && p != u && p != root ? p.GetInstanceID() : 0, area = (root.parent ? root.parent.name + "/" : "") + root.name, at = t.position, b = b, still = still, tree = t.name == "tronco" || u.name == "arvore" || u.name == "coqueiro" };
        q.foot = new[] { new Vector3(m.min.x, m.min.y, m.min.z), new Vector3(m.max.x, m.min.y, m.min.z), new Vector3(m.min.x, m.min.y, m.max.z), new Vector3(m.max.x, m.min.y, m.max.z) }.Select(v => t.TransformPoint(v)).ToArray(); if (q.foot.Max(v => v.y) > b.min.y + Mathf.Max(.4f, b.size.y * .4f)) q.foot = new[] { new Vector3(b.min.x, b.min.y, b.min.z), new Vector3(b.max.x, b.min.y, b.min.z), new Vector3(b.min.x, b.min.y, b.max.z), new Vector3(b.max.x, b.min.y, b.max.z) }; All.Add(q);
    }
    public static void Solid(Mesh mesh, Matrix4x4 m, int layer) { if (!mesh.isReadable) return; var g = new GameObject("solid") { layer = layer }; g.transform.SetParent(host, false); var w = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = mesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray() }; var t = mesh.triangles; w.triangles = t.Concat(t.Reverse()).ToArray(); g.AddComponent<MeshCollider>().sharedMesh = w; }
    /// Ground below the point (terrain meshes, roads, flat town).
    public static float Down(Vector3 p, float from) { RaycastHit h; float y = p.x > -200 && p.x < 545 && p.z > -82 && p.z < 205 && from >= 0 ? 0 : -999; if (Physics.Raycast(new Vector3(p.x, from, p.z), Vector3.down, out h, 600, M | 1 << 30)) y = Mathf.Max(y, h.point.y); return y; }
    public static float Top(Vector3 p) { RaycastHit h; float y = p.x > -200 && p.x < 545 && p.z > -82 && p.z < 205 ? 0 : -999; if (Physics.Raycast(new Vector3(p.x, 400, p.z), Vector3.down, out h, 600, 1 << 30)) y = Mathf.Max(y, h.point.y); return y; }

    public static void Rest(Transform w)
    {
        foreach (var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var r = f.GetComponent<MeshRenderer>(); if (!f.sharedMesh || !r || !r.enabled || f.name == "merged" || f.transform.position.y < -100 || f.gameObject.layer == L) continue; if (f.name == "terra" || f.name == "far") { Solid(f.sharedMesh, f.transform.localToWorldMatrix, 30); continue; } if (f.name.StartsWith("mar") || f.name == "riacho" || f.name == "cachoeira") continue; Note(f, r, f.transform.root, false); }
        foreach (var r in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) if (r.enabled) { var b = r.bounds; var u = r.transform.parent ? r.transform.parent : r.transform; All.Add(new Bit { name = u.name + "/" + r.name, unit = u.name, id = u.GetInstanceID(), area = r.transform.root.name, at = r.transform.position, b = b, foot = new[] { b.center - Vector3.up * b.extents.y } }); }
        Physics.SyncTransforms();
    }
    static long Key(int x, int y, int z) { return ((long)(x + 4000) << 40) | ((long)(y + 4000) << 20) | (long)(z + 4000); }
    /// Everything that stands on the ground, or touches something that does.
    public static List<Bit> Loose()
    {
        const float C = 6; var grid = new Dictionary<long, List<Bit>>(); var open = new Queue<Bit>(); foreach (var q in All)
        {
            float best = 1e9f; foreach (var p in q.foot.Concat(new[] { new Vector3(q.b.center.x, q.b.min.y, q.b.center.z) })) best = Mathf.Min(best, q.b.min.y - Mathf.Max(Down(p, q.b.max.y + .3f), Land.Sea - .3f)); q.gap = best; if (Top(q.b.center) > q.b.center.y) best = 0; if (best < .13f) { q.ok = true; open.Enqueue(q); }
            for (int x = Mathf.FloorToInt((q.b.min.x - .1f) / C); x <= Mathf.FloorToInt((q.b.max.x + .1f) / C); x++) for (int y = Mathf.FloorToInt((q.b.min.y - .1f) / C); y <= Mathf.FloorToInt((q.b.max.y + .1f) / C); y++) for (int z = Mathf.FloorToInt((q.b.min.z - .1f) / C); z <= Mathf.FloorToInt((q.b.max.z + .1f) / C); z++) { List<Bit> l; long k = Key(x, y, z); if (!grid.TryGetValue(k, out l)) grid[k] = l = new List<Bit>(); l.Add(q); }
        }
        while (open.Count > 0)
        {
            var q = open.Dequeue(); var e = q.b; e.Expand(.2f); for (int x = Mathf.FloorToInt(e.min.x / C); x <= Mathf.FloorToInt(e.max.x / C); x++) for (int y = Mathf.FloorToInt(e.min.y / C); y <= Mathf.FloorToInt(e.max.y / C); y++) for (int z = Mathf.FloorToInt(e.min.z / C); z <= Mathf.FloorToInt(e.max.z / C); z++) { List<Bit> l; if (!grid.TryGetValue(Key(x, y, z), out l)) continue; for (int i = l.Count - 1; i >= 0; i--) { var o = l[i]; if (o.ok) { l.RemoveAt(i); continue; } if (o.b.Intersects(e)) { o.ok = true; open.Enqueue(o); l.RemoveAt(i); } } }
        }
        var fix = All.Where(q => q.ok && q.b.size.magnitude < 30).ToList(); var l0 = All.Where(q => !q.ok).ToList().Where(q => { var e = q.b; e.Expand(.7f); foreach (var o in fix) if (o.b.Intersects(e)) return false; return !Physics.CheckBox(q.b.center, q.b.extents + Vector3.one * .3f, Quaternion.identity, M) /* a wall or roof that is one big mesh */; }).ToList();
        var air = new HashSet<Bit>(l0); var kin = new HashSet<int>(All.Where(q => q.par != 0 && !air.Contains(q)).Select(q => q.par)); return l0.Where(q => !kin.Contains(q.par)) /* another part of the same model stands */.ToList();
    }
}

public partial class SelfTest
{
    IEnumerator V10Air()
    {
        var g = Game.I; g.hour = 11; g.minutesPerSecond = 0; yield return new WaitForSeconds(1); Region.Now(); BarnSites.Now(); yield return null; yield return null; Air.Rest(null); yield return null; P("pieces " + Air.All.Count);
        // trees: the foot of the trunk must be in the ground
        var tr = new List<Air.Bit>(); int nt = 0; foreach (var gr in Air.All.Where(x => x.tree).GroupBy(x => x.id)) { var q = gr.OrderBy(x => x.b.min.y).First(); if (q.b.size.y < .1f && gr.Count() > 1) q = gr.Where(x => x.b.size.y >= .1f).OrderBy(x => x.b.min.y).FirstOrDefault() ?? q; nt++; var c = new Vector3(q.at.x, 0, q.at.z); q.gap = q.b.min.y - Air.Down(c, q.at.y + 1.5f); if (q.gap > .02f) tr.Add(q); } Check("trees stand in the ground", tr.Count == 0, tr.Count + " of " + nt + ": " + Say(tr)); Groups("tree", tr);
        var deep = Air.All.Where(q => q.tree && Air.Top(q.at) - q.at.y > 1.3f).ToList(); foreach (var q in deep) q.gap = q.at.y - Air.Top(q.at); Check("trees not buried", deep.Count == 0, deep.Count + ": " + Say(deep)); Groups("deep", deep);
        var loose = Air.Loose(); var units = loose.Where(q => !q.tree).ToList(); var big = units.Where(q => q.gap > .3f && q.b.size.magnitude > .55f && !q.name.StartsWith("urubu") && !q.name.Contains("barco_") && !(q.b.center.z < -300 && q.b.min.y < Land.Sea + 1.6f) /* boats and buoys lie on the water */ && !q.name.Contains("/urubu") && !q.name.StartsWith("poster/") /* hang on strings behind the glass */ && q.unit != "pinballSign" /* hangs on a moving machine */ && !(q.unit == "celeiro" && q.gap < 1.2f) /* round bales on round bales */).ToList(); Check("nothing hangs in the air", big.Count == 0, big.Count + ": " + Say(big.OrderByDescending(q => q.gap).ToList())); Groups("loose", big);
        // one side in the air on slopes
        { var seen = new HashSet<string>(); foreach (var q in big.OrderByDescending(q => q.gap)) if (seen.Add(q.unit + Mathf.RoundToInt(q.b.center.x / 12) + "," + Mathf.RoundToInt(q.b.center.z / 12))) P("  spot " + q.area + " " + q.name + " " + q.b.center.ToString("F1") + " size " + q.b.size.ToString("F2") + " gap " + q.gap.ToString("F1")); } var side = new List<Air.Bit>(); foreach (var q in Air.All) { float w = Mathf.Max(q.b.size.x, q.b.size.z); if (q.tree || !q.still || w < 1.2f || q.b.size.y < .3f || q.foot.Length < 4 || q.b.min.y > Air.Down(q.b.center, q.b.max.y) + .15f) continue; float m = 0; foreach (var p in q.foot) { float dn = Air.Down(p, p.y + 1.5f); if (dn > -900) m = Mathf.Max(m, p.y - dn); } if (m > .6f) { q.gap = m; side.Add(q); } } P("one side in the air: " + side.Count); Groups("side", side);
        // whole things below the ground
        var bur = Air.All.Where(q => q.still).GroupBy(q => q.id).Where(x => { var b = x.First().b; foreach (var q in x) b.Encapsulate(q.b); return b.max.y < Air.Top(b.center) - .02f && b.size.magnitude > .3f && b.size.magnitude < 60; }).Select(x => x.First()).ToList(); foreach (var q in bur) q.gap = q.b.max.y - Air.Top(q.b.center); P("buried: " + bur.Count); Groups("buried", bur);
        // the new scenery stands on no road and in nobody
        var mine = new HashSet<Transform>(Region.Areas.Where(x => Fills.Contains(x.id)).SelectMany(x => new[] { x.st, x.dyn })); System.Func<Collider, bool> my = c => { if (c.isTrigger || c.name == "trilha") return false; var t = c.transform; while (t) { if (mine.Contains(t)) return true; t = t.parent; } return false; }; var block = new List<string>();
        foreach (var r in Roads.All) for (float s = 1; s < r.Length; s += 2) { var q = r.At(s, out _); foreach (var c in Physics.OverlapBox(q + Vector3.up * 1.2f, new Vector3(r.half - .1f, .9f, 1), Quaternion.Euler(0, r.Yaw(s), 0))) if (my(c)) block.Add(r.id + " " + s.ToString("F0") + " " + c.name + " " + c.bounds.center.ToString("F0")); }
        foreach (var x in FindObjectsByType<Girl>(FindObjectsInactive.Include, FindObjectsSortMode.None)) foreach (var c in Physics.OverlapSphere(x.transform.position + Vector3.up * .9f, .22f)) if (my(c) && !c.transform.IsChildOf(x.transform.parent)) block.Add(x.name + " in " + c.name + " " + x.transform.position.ToString("F1")); foreach (var x in Car.All) if (x) foreach (var c in Physics.OverlapSphere(x.transform.position + Vector3.up * .8f, .6f)) if (my(c)) block.Add(x.name + " in " + c.name + " " + x.transform.position.ToString("F1"));
        var cols = Region.Areas.Where(x => Fills.Contains(x.id)).SelectMany(x => x.st.GetComponentsInChildren<BoxCollider>()).Where(c => c.bounds.size.magnitude > 1.5f && c.bounds.size.magnitude < 30 && my(c)).ToList(); foreach (var c in cols) { var b = c.bounds; foreach (var o in Physics.OverlapBox(c.transform.TransformPoint(c.center), Vector3.Scale(c.size, c.transform.lossyScale) * .42f - Vector3.up * .05f, c.transform.rotation)) if (!o.isTrigger && o is BoxCollider && !my(o) && o.bounds.size.magnitude < 40 && o.bounds.max.y > b.min.y + .4f) block.Add(c.transform.parent.name + "/" + c.name + " into " + (o.transform.parent ? o.transform.parent.name + "/" : "") + o.name + " " + b.center.ToString("F0")); }
        Check("roads and people are free", block.Count == 0, block.Count + ": " + string.Join("; ", block.Distinct().Take(30)));
        var sky = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.name != "urubu" && r.bounds.size.magnitude < 400 && r.bounds.min.y > Mathf.Max(0, Air.Top(r.bounds.center)) + 40).ToList(); Check("empty sky", sky.Count == 0, string.Join("; ", sky.Take(8).Select(r => r.transform.root.name + "/" + r.name + " " + r.bounds.center.ToString("F0")))); 
    }
    static string Say(List<Air.Bit> l) { return string.Join("; ", l.Take(5).Select(q => q.unit + "/" + q.name + " " + q.at.ToString("F0") + " +" + q.gap.ToString("F1"))); }
    void Groups(string t, List<Air.Bit> l) { foreach (var x in l.GroupBy(q => q.area + " " + q.unit + " > " + q.name).OrderByDescending(x => x.Count() * Mathf.Min(3, Mathf.Abs(x.Max(q => q.gap)))).Take(40)) { var q = x.OrderByDescending(y => Mathf.Abs(y.gap)).First(); P("  " + t + " " + x.Count() + "x " + x.Key + "  worst " + q.gap.ToString("F2") + " at " + q.b.center.ToString("F0") + " size " + q.b.size.ToString("F2")); } }

    static readonly HashSet<string> Fills = new HashSet<string> { "praia_quiosques", "praia_vida", "praia_calcadao", "praia_fundos", "centro_patios", "centro_quadras", "centro_campo", "centro_calcada", "estrada_praia", "fazenda_praia", "estrada_velha", "horizonte", "serra_beira0", "serra_beira1", "serra_beira2", "serra_beira3", "serra_beira4" };
    IEnumerator V10View()
    {
        var g = Game.I; var p = g.player; g.minutesPerSecond = 0; Hud.Hide = true; Story.Set("q_tutorial"); yield return new WaitForSeconds(1); Region.Now(); yield return null; Gfx.VSync = false; Application.targetFrameRate = -1; var cc = p.GetComponent<CharacterController>(); if (cc) cc.enabled = false; p.enabled = false; var names = new[] { "Batches Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" }; var rec = names.Select(n => ProfilerRecorder.StartNew(ProfilerCategory.Render, n)).ToArray(); int lastQ = -1; bool calm = false;
        foreach (var line in File.ReadAllLines(Path.Combine(dir, "vista.txt")))
        {
            if (line.Trim() == "calm") { calm = true; continue; } if (line.StartsWith("do:")) { Do[line.Substring(3).Trim()](); yield return new WaitForSeconds(.5f); continue; } var q = line.Split(','); if (q.Length < 6) continue; float N(int i) { return float.Parse(q[i].Replace("+", ""), System.Globalization.CultureInfo.InvariantCulture); } var pos = new Vector3(N(1), N(2), N(3)); if (q[2].StartsWith("+")) pos.y += Land.Y(pos.x, pos.z); int ql = q.Length > 7 ? int.Parse(q[7]) : 2; if (ql != lastQ) { Gfx.SetQuality(lastQ = ql); QualitySettings.vSyncCount = 0; } g.hour = q.Length > 6 ? N(6) : 11;
            p.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, N(4), 0)); p.cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(N(5), N(4), 0)); yield return new WaitForSeconds(calm ? 2.5f : 1.6f); if (calm) { foreach (var x in FindObjectsByType<Girl>(FindObjectsSortMode.None)) if (!x.isPlayer) x.gameObject.SetActive(false); foreach (var c in Car.All.ToList()) if (c) c.gameObject.SetActive(false); yield return null; yield return null; }
            foreach (bool mine in calm ? new[] { false, true } : new[] { true }) { if (calm) { foreach (var ar in Region.Areas) if (Fills.Contains(ar.id)) { foreach (var x in ar.rs) if (x) x.enabled = mine; ar.dyn.gameObject.SetActive(mine); } yield return new WaitForSeconds(.4f); } var sum = new double[4]; int n = 0; var fr = new List<float>(); while (n < (calm ? 160 : 40)) { yield return null; n++; fr.Add(Time.unscaledDeltaTime * 1000); for (int i = 0; i < 4; i++) sum[i] += rec[i].LastValue; } fr.Sort(); P("VIEW " + q[0] + (mine ? " with" : " without") + " q" + ql + "  batches " + (sum[0] / n).ToString("F0") + "  setpass " + (sum[1] / n).ToString("F0") + "  tris " + (sum[2] / n / 1000).ToString("F0") + "k  casters " + (sum[3] / n).ToString("F0") + "  median " + fr[n / 2].ToString("F2") + " ms"); if (!calm) yield return Shot("v_" + q[0]); }
        }
        foreach (var r in rec) r.Dispose();
    }
}
