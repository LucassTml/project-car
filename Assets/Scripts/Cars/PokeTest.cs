using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Self-test "poke": closes the bonnet of every car (also with swapped engines and tuning kits) and looks for engine and bay parts that stand outside the bodywork.
public partial class SelfTest
{
    static readonly HashSet<string> PokeSkip = new HashSet<string> { "wheel", "exhaust", "shocksF", "shocksR", "brakesF", "brakesR", "fueltank" };
    static readonly Vector3[] PokeDirs = new[] { new Vector3(0, 1, 0), new Vector3(.7f, .7f, 0), new Vector3(-.7f, .7f, 0), new Vector3(0, .7f, .7f), new Vector3(0, .7f, -.7f), new Vector3(.92f, .39f, 0), new Vector3(-.92f, .39f, 0), new Vector3(0, .25f, .97f), new Vector3(0, .25f, -.97f), new Vector3(.6f, .5f, .62f), new Vector3(-.6f, .5f, .62f), new Vector3(.6f, .5f, -.62f), new Vector3(-.6f, .5f, -.62f) }.Select(v => v.normalized).ToArray();
    const int PokeLayer = 31; /* used by nothing else out here */ const float PokeMin = .004f;
    class Poke { public string part; public float cm; public Vector3 at, dir; public int n; }

    /// Copies of the panels as colliders, on their own layer; glass gets another one, because it is see-through.
    static GameObject PokeShell(Car c)
    {
        var g = Kit.Node(c.transform, Vector3.zero, "pokeshell"); foreach (var r in c.body.Part("shell").parent.GetComponentsInChildren<MeshFilter>()) { if (r.transform.parent.name == "lod" || !r.sharedMesh || !r.GetComponent<Renderer>().enabled) continue; var q = new GameObject(r.transform.parent.name + "." + r.name) { layer = r.name == "glass" ? PokeLayer - 1 : PokeLayer }; q.transform.SetParent(g.transform, false); q.transform.position = r.transform.position; q.transform.rotation = r.transform.rotation; q.AddComponent<MeshCollider>().sharedMesh = r.sharedMesh; }
        foreach (var s in c.slots) if (s.def.fam == "wheel") { var q = new GameObject("tyre") { layer = PokeLayer }; q.transform.SetParent(g.transform, false); q.transform.position = s.anchor.position; q.AddComponent<SphereCollider>().radius = c.WheelR * .92f; }
        return g;
    }
    static List<Poke> PokeLook(Car c, bool cabin)
    {
        var l = new Dictionary<string, Poke>(); int mask = 1 << PokeLayer; var T = c.transform; var seen = new HashSet<int>(); var things = new List<KeyValuePair<string, Transform>>();
        foreach (var a in new Assembly[] { c.motor, c }) foreach (var s in a.slots) if (s.part && !PokeSkip.Contains(s.def.fam)) things.Add(new KeyValuePair<string, Transform>(s.def.id, s.part.transform)); foreach (var n in new[] { "kits", "intercooler" }) foreach (var t in T.GetComponentsInChildren<Transform>()) if (t.name == n) things.Add(new KeyValuePair<string, Transform>(n, t));
        Vector3 eye = c.body.Eye, eye2 = new Vector3(0, eye.y + .1f, eye.z - .8f);
        foreach (var th in things) foreach (var f in th.Value.GetComponentsInChildren<MeshFilter>())
        {
            var r = f.GetComponent<MeshRenderer>(); if (!f.sharedMesh || !r || !r.enabled || r.forceRenderingOff || !f.sharedMesh.isReadable) continue; seen.Clear(); var mx = T.worldToLocalMatrix * f.transform.localToWorldMatrix;
            foreach (var v0 in f.sharedMesh.vertices)
            {
                var v = mx.MultiplyPoint3x4(v0); int key = Mathf.RoundToInt(v.x * 80) * 73856093 ^ Mathf.RoundToInt(v.y * 80) * 19349663 ^ Mathf.RoundToInt(v.z * 80) * 83492791; if (!seen.Add(key)) continue; var w = T.TransformPoint(v); float best = 9; Vector3 bd = Vector3.zero; RaycastHit h;
                for (int pass = 0; pass < (v.y > .3f ? 2 : 1); pass++) // first with the glass as a wall (really outside), then looking through it
                {
                    int m = pass == 0 ? mask | mask >> 1 : mask; best = 9; foreach (var d in PokeDirs)
                    {
                        var wd = T.TransformDirection(d); if (Physics.Raycast(w + wd * 3, -wd, out h, 3, m)) continue; /* covered from here */ float t = 9; if (Physics.Raycast(w, -wd, out h, .4f, mask) && Vector3.Dot(h.normal, wd) > .3f) t = h.distance; else if (d.y > .99f || pass == 1) t = .4f; else continue;
                        if (t > .012f) { /* a slit between two panels does not count */ var sx = Vector3.Cross(wd, Mathf.Abs(d.y) > .9f ? T.forward : T.up).normalized * .02f; var sy = Vector3.Cross(wd, sx); int open = 0; foreach (var o in new[] { sx, -sx, sy, -sy }) if (!Physics.Raycast(w + o + wd * 3, -wd, 3, m)) open++; if (open < 3) continue; foreach (var o in new[] { sx, -sx, sy, -sy }) if (Physics.Raycast(w + o * 4.5f + wd * 3, -wd, 3, m)) open = 0; if (open == 0) continue; /* nor does the bottom of a grille or an air intake */ }
                        if (t < best) { best = t; bd = d; }
                    }
                    if (best < 8 && best > PokeMin) { Add(l, (pass == 0 ? "" : "GLASS:") + th.Key, best, v, bd); break; }
                }
                if (cabin) foreach (var e in new[] { eye, eye2 }) { var we = T.TransformPoint(e); var wd = w - we; if (v.y > .42f && !Physics.Raycast(we, wd, wd.magnitude, mask)) { Add(l, "CABIN:" + th.Key, .01f, v, (e - v).normalized); break; } }
            }
        }
        return l.Values.OrderByDescending(p => p.cm).ToList();
    }
    static void Add(Dictionary<string, Poke> l, string k, float d, Vector3 v, Vector3 dir) { Poke p; if (!l.TryGetValue(k, out p)) l[k] = p = new Poke { part = k }; p.n++; if (d * 100 > p.cm) { p.cm = d * 100; p.at = v; p.dir = dir; } }

    /// "poke" = everything; "poke-gol,fusca" = those cars; "poke-kits" / "poke-stock" / "poke-swap" = only that round.
    IEnumerator PokeMode()
    {
        foreach (var o in Car.All.ToList()) if (o) Destroy(o.gameObject); yield return null; var bad = new List<string>(); int looked = 0; bool all = sub == "", some = !all && sub != "kits" && sub != "stock" && sub != "swap"; var pick = sub.Split(',');
        foreach (var d in PartDB.Cars.ToList())
        {
            if (d.kind == Kind.Moto || some && !pick.Contains(d.id)) continue; var runs = new List<KeyValuePair<CarDef, string>>(); if (all || some || sub == "stock") runs.Add(new KeyValuePair<CarDef, string>(d, "")); bool v8 = PartDB.Engines[d.engine].arch == "V";
            if (all || some || sub == "kits") { runs.Add(new KeyValuePair<CarDef, string>(d, "race")); runs.Add(new KeyValuePair<CarDef, string>(d, "turbo intercooler weber nitro escape")); runs.Add(new KeyValuePair<CarDef, string>(d, "turbo suspensao")); if (v8) runs.Add(new KeyValuePair<CarDef, string>(d, "blower")); }
            if (all || some || sub == "swap") foreach (var e in PartDB.Engines.Values) if (e.id != d.engine && Swap.Blocked(d, e) == null) { runs.Add(new KeyValuePair<CarDef, string>(Swap.Def(d, e.id), "")); runs.Add(new KeyValuePair<CarDef, string>(Swap.Def(d, e.id), "turbo intercooler weber nitro")); if (e.arch == "V") runs.Add(new KeyValuePair<CarDef, string>(Swap.Def(d, e.id), "blower")); }
            foreach (var r in runs)
            {
                var c = Car.Create(r.Key, new Vector3(-300, .05f, -400), 0); c.Complete(.95f, .01f); if (r.Value == "race") foreach (var a in new Assembly[] { c.motor, c }) foreach (var s in a.slots) { PartDef pd; if (s.part && PartDB.Parts.TryGetValue(s.part.def.id + ".race", out pd)) { s.part.def = pd; s.part.Refresh(); } } else foreach (var m in r.Value.Split(' ')) if (m != "") c.AddMod(m, false);
                yield return null; yield return null; yield return null; var sh = PokeShell(c); Physics.SyncTransforms(); var l = PokeLook(c, r.Value == ""); looked++; string nm = d.id + (r.Key.stock != null ? "+" + r.Key.engine : "") + (r.Value != "" ? " [" + r.Value + "]" : "");
                foreach (var p in l) P("   " + nm + "  " + p.part + "  " + p.cm.ToString("F1") + " cm  n " + p.n + "  at " + p.at.ToString("F2") + " seen from " + p.dir.ToString("F1")); l.RemoveAll(p => p.n < 3 && p.cm < 1.2f); /* one corner by a hair is not visible */ if (l.Any(p => !p.part.Contains(":"))) bad.Add(nm + " " + string.Join(" ", l.Where(p => !p.part.Contains(":")).Take(3).Select(p => p.part + " " + p.cm.ToString("F1")))); Destroy(sh); Destroy(c.gameObject); yield return null;
            }
        }
        P("   looked at " + looked); Check("no engine part stands outside a closed bonnet", bad.Count == 0, bad.Count + ": " + string.Join(" | ", bad.Take(20)));
    }
}
