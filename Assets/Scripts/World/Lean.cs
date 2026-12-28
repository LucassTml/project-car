using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Rooms that are not drawn while nobody can see into them. Everything that stands completely inside a room is merged apart from the outside of the house (Town.Merge asks Box) and switched off when the camera is outside and none of the openings is on the screen.
public class Lean : MonoBehaviour
{
    struct Port { public Vector3 c, n, r; public float w, h; } // middle of the opening at the ground, outward direction, direction along the wall, half width, height
    class Hall { public string name; public Bounds b, cam; public float show, graze = .06f; public Port[] ports; public bool dyn, off, noShadow; public readonly List<Renderer> rs = new List<Renderer>(), moving = new List<Renderer>(); public readonly List<Car> cars = new List<Car>(); }
    static List<Hall> halls = new List<Hall>(); float t; public static bool Always; public static string Keep = ""; static Port P(float x, float y, float z, float nx, float nz, float w, float h) { return new Port { c = new Vector3(x, y, z), n = new Vector3(nx, 0, nz), r = new Vector3(nz, 0, -nx), w = w, h = h }; }
    static Hall H(string name, Vector3 min, Vector3 max, float show, bool noShadow, bool dyn, params Port[] ports) { var h = new Hall { name = name, show = show, ports = ports, noShadow = noShadow, dyn = dyn }; h.b.SetMinMax(min, max); h.cam = h.b; h.cam.Expand(1.2f); return h; }
    static List<Hall> Plan()
    {
        Vector3 A = Layout.Arcade, C = Layout.Casino; var l = new List<Hall> {
            H("Arcade", A + new Vector3(-6.95f, -.2f, .5f), A + new Vector3(6.95f, 3.85f, 12.2f), 42, true, false, P(A.x, 0, A.z, 0, -1, 7, 4)),
            H("Casino", C + new Vector3(-13.7f, -.2f, -21.6f), C + new Vector3(13.7f, 4.3f, -.7f), 34, true, false, P(C.x, 0, C.z, 0, 1, 14, 4.6f)),
            H("CasinoUp", C + new Vector3(-13.5f, 4.7f, -21.4f), C + new Vector3(13.5f, 8.7f, -1.25f), 20, true, false),
            H("workshop", new Vector3(-9.12f, -.05f, 8.1f), new Vector3(9.12f, 6.4f, 21.95f), 60, false, true, P(0, 0, 8, 0, -1, 9.1f, 5), P(0, 0, 22, 0, 1, 9.1f, 5)),
            H("booth", new Vector3(-9.15f, -.05f, 35.1f), new Vector3(9.15f, 4.4f, 46.15f), 38, false, true, P(0, 0, 35, 0, -1, 9.2f, 4.3f)),
            H("House", new Vector3(-35.97f, .02f, 11.5f), new Vector3(-24.03f, 3.6f, 22.9f), 26, false, false, P(-30, 0, 9, 0, -1, 6, 3.4f), P(-30, 0, 22.9f, 0, 1, 6, 3.4f), P(-36, 0, 16, -1, 0, 7, 3.4f), P(-24, 0, 16, 1, 0, 7, 3.4f)),
            H("homegarage", new Vector3(-51.95f, -.05f, 36.1f), new Vector3(-26.05f, 4.4f, 47.4f), 45, false, true, P(-39, 0, 36, 0, -1, 13, 4.3f)) };
        l[0].graze = l[1].graze = .12f; l[2].cam = l[1].cam; l[2].cam.Encapsulate(l[2].b.max); return l;
    }
    static List<Hall> plan; /// Which room holds this completely (-1 = none).
    public static int Box(Bounds b) { if (plan == null) plan = Plan(); for (int i = 0; i < plan.Count; i++) if (plan[i].b.Contains(b.min) && plan[i].b.Contains(b.max)) return i; return -1; }

    /// Called at the end of Gfx.Optimise, when the world stands.
    public static void Apply(Transform world)
    {
        var l = world.GetComponent<Lean>(); if (!l) { l = world.gameObject.AddComponent<Lean>(); Camera.onPreCull -= Look; Camera.onPreCull += Look; } halls = Plan(); int all = 0, n = 0; foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true)) { if (!r.enabled || r.GetComponentInParent<Girl>() || r.GetComponentInParent<Car>() || r.GetComponentInParent<Carryable>() || r.GetComponentInParent<Rigidbody>()) continue; int i = Box(r.bounds); if (i < 0) continue; var h = halls[i]; if (h.noShadow && r.shadowCastingMode == ShadowCastingMode.On) { r.shadowCastingMode = ShadowCastingMode.Off; n++; } h.rs.Add(r); all++; } Debug.Log("[lean] " + all + " things in " + halls.Count + " rooms, " + n + " without sun shadow now");
    }
    void OnDestroy() { Camera.onPreCull -= Look; halls = new List<Hall>(); }
    /// Areas that are built later: the same short-distance layers as Gfx.Optimise gives the rest of the world. Signs you could not read any more count as small.
    public static void Small(Transform root)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.gameObject.layer != 0 || r.GetComponent<Collider>() || r.GetComponentInParent<Rigidbody>() || r.GetComponentInParent<Girl>() || r.GetComponentInParent<Assembly>() || r.GetComponentInParent<Carryable>()) continue; var s = r.bounds.size; float m = Mathf.Max(s.x, Mathf.Max(s.y, s.z)); if (m <= 0) continue;
            if (r.GetComponent<TextMesh>()) { r.shadowCastingMode = ShadowCastingMode.Off; m = s.y * 5; } if (m < .22f) r.shadowCastingMode = ShadowCastingMode.Off; if (m < .55f) r.gameObject.layer = 12; else if (m < 2.2f) r.gameObject.layer = 13;
        }
    }
    static readonly Plane[] pl = new Plane[6]; static bool Sees(Hall h, Camera c, Vector3 p, bool wide)
    {
        if (Always || Keep == h.name || h.cam.Contains(p)) return true; foreach (var o in h.ports)
        {
            var d = p - o.c; float a = Vector3.Dot(d, o.n); if (a < .02f) continue; float x = Mathf.Clamp(Vector3.Dot(d, o.r), -o.w, o.w); var near = o.c + o.r * x; near.y = Mathf.Clamp(p.y, o.c.y, o.c.y + o.h); float dist = (near - p).magnitude, max = h.show + (h.off ? 0 : 3); if (dist > max || a / Mathf.Max(.01f, dist) < h.graze * (h.off ? 1 : .85f)) continue; if (dist < 5 || wide) return true;
            var b = new Bounds(o.c + Vector3.up * o.h / 2, Vector3.zero); b.Encapsulate(o.c + o.r * o.w); b.Encapsulate(o.c - o.r * o.w + Vector3.up * o.h); if (GeometryUtility.TestPlanesAABB(pl, b)) return true;
        }
        return false;
    }
    static void Look(Camera c)
    {
        if (halls.Count == 0 || !c.CompareTag("MainCamera")) return; var p = c.transform.position; GeometryUtility.CalculateFrustumPlanes(c, pl); var g = Game.I; bool wide = g && g.player && g.player.Driving && Gfx.Mirrors; foreach (var h in halls) { bool off = !Sees(h, c, p, wide); if (off != h.off) Switch(h, off); }
    }
    static void Switch(Hall h, bool off)
    {
        h.off = off; foreach (var r in h.rs) if (r) r.forceRenderingOff = off; if (!h.dyn) return; if (!off) { foreach (var r in h.moving) if (r) r.forceRenderingOff = false; h.moving.Clear(); h.cars.Clear(); return; }
        foreach (var c in Car.All) if (c && !c.driver && h.b.Contains(c.transform.position + Vector3.up * .5f)) { h.cars.Add(c); Hide(h, c.transform); } foreach (var i in PartWatch.All) if (i && !i.held && !i.stowed && h.b.Contains(i.transform.position) && !(i.transform.parent && i.GetComponentInParent<Car>())) Hide(h, i.transform);
    }
    static readonly List<Renderer> tmp = new List<Renderer>(); static void Hide(Hall h, Transform t) { t.GetComponentsInChildren(true, tmp); foreach (var r in tmp) if (!r.forceRenderingOff) { r.forceRenderingOff = true; h.moving.Add(r); } }
    /// A car that leaves a hidden room is shown again.
    void Update()
    {
        if ((t -= Time.unscaledDeltaTime) > 0) return; t = .25f; foreach (var h in halls) if (h.off && h.cars.Count > 0) for (int i = h.cars.Count - 1; i >= 0; i--) { var c = h.cars[i]; if (c && h.b.Contains(c.transform.position + Vector3.up * .5f)) continue; h.cars.RemoveAt(i); if (c) { c.GetComponentsInChildren(true, tmp); foreach (var r in tmp) if (r && h.moving.Remove(r)) r.forceRenderingOff = false; } }
    }
    public static string Hidden { get { var s = ""; foreach (var h in halls) if (h.off) s += h.name + " "; return s; } }
}
