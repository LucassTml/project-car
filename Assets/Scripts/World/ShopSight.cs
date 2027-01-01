using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// The inside of the shops: every shop is one small set of merged meshes that is drawn whole or not at all. It is drawn as soon as somebody on the street could look in through the opening
/// (up to Reach metres, in front of the shop, shutter not down). Before v13 these meshes were on the "tiny things" layer and rooms were switched on at 30 m: shelves and wall panels popped up beside the car.
public class ShopSight : MonoBehaviour
{
    public class Hall { public Transform n; public string name; public float w, od; public bool off; public readonly List<Renderer> rs = new List<Renderer>(); public Vector3 c, nrm, along; }
    public static readonly List<Hall> All = new List<Hall>(); static ShopSight I; float t; int turn;
    const int Layer = 14; // no distance limit of its own, the sun ignores it after a few metres (Gfx.Reach)
    public static float Reach { get { return Gfx.Lite ? 38 : Gfx.Quality == 0 ? 48 : Gfx.Quality == 1 ? 62 : 70; } }
    public static void Reset() { All.Clear(); }
    /// A shop, a bank or any other room that is open to the street. n: front at z = 0 facing -Z.
    public static Hall Of(Transform n, float w = 12, float od = 6)
    {
        foreach (var h in All) if (h.n && (h.n.position - n.position).sqrMagnitude < .3f) return h; foreach (var s in ShopTest.All) if (s.n && (s.n.position - n.position).sqrMagnitude < .3f) { n = s.n; w = s.w; od = s.od; }
        var k = new Hall { n = n, name = n.name, w = w, od = od, c = n.position, nrm = -n.forward, along = n.right }; foreach (var s in ShopTest.All) if (s.n == n) k.name = s.name; All.Add(k);
        if (!I) { I = new GameObject("ShopSight").AddComponent<ShopSight>(); Camera.onPreCull -= Look; Camera.onPreCull += Look; } return k;
    }
    void OnDestroy() { Camera.onPreCull -= Look; }
    /// Everything of 'root' that stands completely inside a shop belongs to it. People, cars and things that can be carried look after themselves.
    public static void Take(Transform root)
    {
        if (!root) return; var all = root.GetComponentsInChildren<MeshRenderer>(true); foreach (var s in ShopTest.All) if (s.n) Of(s.n);
        foreach (var r in all)
        {
            if (!r || !r.enabled) continue; { var p0 = r.bounds.center; bool any = false; foreach (var h in All) if (h.n && (p0 - h.c).sqrMagnitude < 200) { any = true; break; } if (!any) continue; }
            if (r.GetComponentInParent<Girl>() || r.GetComponentInParent<Rigidbody>() || r.GetComponentInParent<Car>() || r.GetComponentInParent<Carryable>() || r.GetComponentInParent<Mirror>()) continue; var b = r.bounds; if (b.size.y > 4.6f) continue;
            foreach (var h in All)
            {
                if (!h.n || (b.center - h.c).sqrMagnitude > 200) continue; var c = h.n.InverseTransformPoint(b.center); if (Mathf.Abs(c.x) > h.w / 2 || c.z < 0 || c.z > h.od || c.y > 3.45f || c.y < .05f) continue; var e = h.n.InverseTransformVector(b.extents); float ex = Mathf.Abs(e.x), ez = Mathf.Abs(e.z);
                if (Mathf.Abs(c.x) + ex > h.w / 2 + .02f || c.z - ez < .1f || c.z + ez > h.od + .08f) continue; Put(h, r); break;
            }
        }
    }
    /// Loose furniture of one shop (Fit.Room): all of it, also what reaches over the threshold a little.
    public static void TakeAll(Transform room, Hall h) { foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true)) if (r.enabled) Put(h, r); }
    static readonly Dictionary<Transform, Hall> rooms = new Dictionary<Transform, Hall>(); public static void Room(Transform room, Transform n) { rooms[room] = Of(n); }
    /// Called when an area of the world is finished.
    public static void Area(Transform st, Transform dyn, List<Transform> own) { foreach (var q in own) { Hall h; if (q && rooms.TryGetValue(q, out h)) TakeAll(q, h); } Take(st); Take(dyn); }
    static void Put(Hall h, Renderer r) { if (h.rs.Contains(r)) return; h.rs.Add(r); r.gameObject.layer = r.GetComponent<TextMesh>() && r.bounds.size.y < .3f ? 12 : Layer; /* small writing: every one is a draw of its own, and nobody reads it from 32 m */ r.shadowCastingMode = ShadowCastingMode.Off; r.forceRenderingOff = h.off; }
    /// Could an eye at p look in?
    public static bool Sees(Hall h, Vector3 p)
    {
        var d = p - h.c; float a = Vector3.Dot(d, h.nrm); if (a < -h.od - .5f || Mathf.Abs(d.y) > 40) return false; float x = Vector3.Dot(d, h.along), s = Mathf.Max(0, Mathf.Abs(x) - h.w / 2); if (a < .05f) return s < .6f; /* inside */
        float dist = Mathf.Sqrt(a * a + s * s), max = Reach + (h.off ? 0 : 5); return dist < max && a > s * .045f - .1f && !(ShopHours.Shut(h.n) && dist > .5f);
    }
    static void Look(Camera c)
    {
        if (!c.CompareTag("MainCamera")) return; var p = c.transform.position; foreach (var h in All) { bool off = !Sees(h, p); if (off == h.off) continue; h.off = off; foreach (var r in h.rs) if (r) r.forceRenderingOff = off; }
    }
    /// The areas switch their meshes on again when somebody comes near (Region.Portion): keep the closed rooms dark.
    void Update() { if ((t -= Time.deltaTime) > 0 || All.Count == 0) return; t = .1f; var h = All[turn++ % All.Count]; if (h.off) foreach (var r in h.rs) if (r && !r.forceRenderingOff) r.forceRenderingOff = true; }
}
