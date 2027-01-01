using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Checks every building you can enter: a person must be able to walk in from the pavement, no ground or grass may come through the floor, and the named places must be free. Run: ./cam.sh out "do:shops;wait:9;x,-112,2,262,0,0,14"
public class ShopTest : MonoBehaviour
{
    public class Shop { public Transform n; public string name; public float w, od; }
    public static readonly List<Shop> All = new List<Shop>(); const float R = .27f, C = .2f;
    public static void Register() { SelfTest.Do["shops"] = () => new GameObject("ShopTest").AddComponent<ShopTest>().StartCoroutine(Run()); SelfTest.Do["at_retao"] = () => { Strip.Build(); Game.I.player.Teleport(Strip.Start_ + new Vector3(-6, .3f, -4), 90); };
        SelfTest.Do["preloadlist"] = () => { var a = new HashSet<string>(); Region.Now(); foreach (var q in Kit.Paths()) if (a.Add(q)) Debug.Log("[pre] " + q); };
        SelfTest.Do["novsync"] = () => { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; };
        SelfTest.Do["stripcheck"] = () => { Strip.Build(); Physics.SyncTransforms(); var o = Strip.Start_; string by = ""; foreach (var c in Physics.OverlapBox(o + new Vector3(2000, 2.6f, 0), new Vector3(2100, 2.4f, 12.8f))) if (!c.isTrigger && !c.attachedRigidbody && !(c is CharacterController)) by += c.name + " " + (c.bounds.center - o).ToString("F0") + "; "; Ok("test road is free from side to side", by == "", by); }; }
    static void Ok(string what, bool ok, string info = "") { if (ok) Debug.Log("[world] PASS " + what + " " + info); else Debug.LogError("[world] FAIL " + what + " " + info); }
    static readonly Collider[] hits = new Collider[16];
    /// Room for a standing person? Own body, people and loose parts do not count. y = floor.
    static bool Stand(Vector3 p, out string by, float r = R) { by = ""; int k = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * (.42f + r), p + Vector3.up * (1.72f - r), r, hits, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) { var c = hits[i]; if (c.attachedRigidbody || c is CharacterController || c.GetComponentInParent<Npc>() || c.name.StartsWith("folk_") || c.transform.root.name == "Player") continue; by = c.name + " of " + (c.transform.parent ? c.transform.parent.name : "-"); return false; } return true; }
    static bool Floor(Vector3 p, out RaycastHit h) { return Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 3, ~0, QueryTriggerInteraction.Ignore); }
    /// All cells a person can reach on foot from 'from' within 'reach' metres.
    static Dictionary<Vector2Int, float> Walk(Vector3 from, float reach)
    {
        var seen = new Dictionary<Vector2Int, float>(); var q = new Queue<Vector2Int>(); RaycastHit h; if (!Floor(from, out h)) return seen; var a = new Vector2Int(Mathf.RoundToInt(from.x / C), Mathf.RoundToInt(from.z / C)); seen[a] = h.point.y; q.Enqueue(a); string by;
        while (q.Count > 0 && seen.Count < 9000) { var c = q.Dequeue(); float y = seen[c]; foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var e = c + d; if (seen.ContainsKey(e)) continue; var p = new Vector3(e.x * C, y, e.y * C); if ((p - from).sqrMagnitude > reach * reach || !Floor(p, out h) || h.point.y - y > .36f || y - h.point.y > .5f) continue; p.y = h.point.y; if (!Stand(p, out by)) continue; seen[e] = p.y; q.Enqueue(e); } }
        return seen;
    }
    static bool Near(Dictionary<Vector2Int, float> w, Vector3 p, float r) { int k = Mathf.CeilToInt(r / C), x = Mathf.RoundToInt(p.x / C), z = Mathf.RoundToInt(p.z / C); for (int i = -k; i <= k; i++) for (int j = -k; j <= k; j++) if (w.ContainsKey(new Vector2Int(x + i, z + j))) return true; return false; }
    static void Room(string name, Vector3 outside, Vector3 inside, float reach, Transform n, float w, float od, float z0 = 0)
    {
        var a = Walk(outside, reach); bool got = Near(a, inside, .6f); Ok("way into " + name, got, got ? a.Count + " cells" : "stuck; at the door: " + Why(outside, inside)); int grass = 0, low = 0, n0 = 0; float worst = 9;
        if (n != null) for (float x = -w / 2 + .5f; x < w / 2 - .4f; x += .5f) for (float z = z0 + .3f; z < z0 + od - .2f; z += .5f) { var p = n.TransformPoint(new Vector3(x, 0, z)); RaycastHit h; n0++; if (!Physics.Raycast(new Vector3(p.x, inside.y + .5f, p.z), Vector3.down, out h, 3, ~0, QueryTriggerInteraction.Ignore)) continue; worst = Mathf.Min(worst, h.point.y - Land.Y(p.x, p.z)); if (h.collider.name == "terra" || h.collider.name == "groundCollider" || Land.Y(p.x, p.z) > inside.y - .02f) low++; if (GrassField.I && GrassField.I.Grows(p.x, p.z)) grass++; }
        if (n != null) { Ok("floor of " + name, low == 0, low + " of " + n0 + " points under the ground, " + worst.ToString("F2") + " m above it"); Ok("no grass in " + name, grass == 0, grass + " points"); }
    }
    /// Where the door is: the free place nearest to the middle of the front (counted from the centre line).
    public static float Door(Shop s) { string by; for (int i = 0; i < 30; i++) { float x = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .25f; if (Mathf.Abs(x) > s.w / 2 - .9f) continue; bool ok = true; for (float z = -1.4f; z < 1.35f && ok; z += .15f) { var p = s.n.TransformPoint(new Vector3(x, 0, z)); RaycastHit h; if (Floor(p + Vector3.up * .2f, out h)) p.y = h.point.y; ok = Stand(p, out by); } if (ok) return x; } return 0; }
    /// Can one walk from the pavement to the customer's side of the counter?
    public static bool WalkIn(Shop s, out string why)
    {
        why = ""; float d = Door(s); var a = Walk(s.n.TransformPoint(new Vector3(d, .14f, -1.4f)), 16); string id = Spots.IdOf(s.name); Vector3 to = s.n.TransformPoint(new Vector3(0, .14f, s.od * .5f)); if (id != null && Spots.Has(id + ".cliente1")) to = Spots.Pos(id + ".cliente1"); if (Near(a, to, .9f)) return true; why = "no way to " + s.n.InverseTransformPoint(to).ToString("F1") + ": " + Why(s.n.TransformPoint(new Vector3(d, .14f, -1.4f)), to); return false;
    }
    static string Why(Vector3 a, Vector3 b) { a.y = b.y; for (float t = 0; t < 1; t += .02f) { string by; if (!Stand(Vector3.Lerp(a, b, t), out by)) return by + " at " + Vector3.Lerp(a, b, t).ToString("F1"); } return "nothing in the straight line"; }
    static IEnumerator Run()
    {
        Region.Now(); foreach (var q in FindObjectsByType<NearRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None)) q.enabled = false; foreach (var a in Region.Areas) foreach (var q in a.rooms) if (q) q.gameObject.SetActive(true); yield return null; yield return null; Physics.SyncTransforms();
        foreach (var s in All) { string id = Spots.IdOf(s.name) ?? s.name; Room(s.name, s.n.TransformPoint(new Vector3(0, .14f, -1.4f)), s.n.TransformPoint(new Vector3(0, .14f, 1.3f)), 16, s.n, s.w, s.od); yield return null; }
        var ch = Region.Get("v_igreja").st; Room("igreja", new Vector3(-97, .12f, 26.6f), new Vector3(-97, .53f, 35), 20, Kit.Node(null, new Vector3(-97, 0, 30), "t").transform, 9.4f, 12); Room("banco", new Vector3(-120.6f, .14f, 284), new Vector3(-125, .16f, 284), 14, Kit.Node(null, new Vector3(-122.6f, 0, 284), "t", new Vector3(0, -90, 0)).transform, 13, 4.6f);
        // named places: reachable and free
        foreach (var k in new List<string>(Spots.Names)) { if (k.EndsWith(".vaga") || k.Contains(".mesa") || k.Contains(".banco")) continue; var p = Spots.Pos(k); string by; bool f = Stand(p, out by, .2f); RaycastHit h; bool fl = Floor(p, out h) && Mathf.Abs(h.point.y - p.y) < .12f; if (!f || !fl) Ok("place " + k, false, by + (fl ? "" : " floor at " + h.point.y.ToString("F2") + ", not " + p.y.ToString("F2"))); }
        // the car house: the real player walks through the sliding doors
        var g = Game.I.player; g.Teleport(new Vector3(-110.7f, .3f, 226.5f), 180); yield return new WaitForSeconds(1.6f); var cc = g.GetComponent<CharacterController>(); float t = 0; while (t < 4) { t += Time.deltaTime; cc.Move(new Vector3(0, -2 * Time.deltaTime, -2.4f * Time.deltaTime)); yield return null; } var N = Showroom.N; float z = N.InverseTransformPoint(g.transform.position).z; Ok("walk into Estrela Motors", z > 3, "z " + z.ToString("F1")); Room("Estrela Motors", N.TransformPoint(new Vector3(2.7f, .14f, 2)), N.TransformPoint(new Vector3(0, .14f, 9)), 24, N, 35, 17);
        Debug.Log("[world] shops done");
    }
}
