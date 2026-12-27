using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Cheaper drawing of the furnished halls on the main street (arcade, casino): what stands inside under a roof throws no sun shadow, and is only drawn when somebody can see it.
public class Lean : MonoBehaviour
{
    class Hall { public Bounds b; public float show; public readonly List<Renderer> rs = new List<Renderer>(); public bool off; }
    readonly List<Hall> halls = new List<Hall>(); float t; Camera seen; int quality = -1;

    /// Called at the end of Gfx.Optimise, when the world stands.
    public static void Apply(Transform world)
    {
        var l = world.GetComponent<Lean>(); if (!l) l = world.gameObject.AddComponent<Lean>(); l.halls.Clear(); l.Add(world.Find("Arcade"), Layout.Arcade + new Vector3(-6.95f, -.2f, .5f), Layout.Arcade + new Vector3(6.95f, 3.85f, 12.2f), 42); l.Add(world.Find("Casino"), Layout.Casino + new Vector3(-13.95f, -.2f, -21.95f), Layout.Casino + new Vector3(13.95f, 4.3f, -.7f), 34);
    }
    void Add(Transform root, Vector3 min, Vector3 max, float show)
    {
        if (!root) return; var h = new Hall { show = show }; h.b.SetMinMax(min, max); int n = 0; foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { if (!(r is MeshRenderer)) continue; var b = r.bounds; if (!h.b.Contains(b.min) || !h.b.Contains(b.max)) continue; if (r.shadowCastingMode == ShadowCastingMode.On) { r.shadowCastingMode = ShadowCastingMode.Off; n++; } h.rs.Add(r); } halls.Add(h); Debug.Log("[lean] " + root.name + ": " + h.rs.Count + " things inside, " + n + " without sun shadow now");
    }
    /// Areas that are built later: the same short-distance layers as Gfx.Optimise gives the rest of the world. Signs you could not read any more count as small.
    public static void Small(Transform root)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.gameObject.layer != 0 || r.GetComponent<Collider>() || r.GetComponentInParent<Rigidbody>() || r.GetComponentInParent<Girl>() || r.GetComponentInParent<Assembly>() || r.GetComponentInParent<Carryable>()) continue; var s = r.bounds.size; float m = Mathf.Max(s.x, Mathf.Max(s.y, s.z)); if (m <= 0) continue;
            if (r.GetComponent<TextMesh>()) { r.shadowCastingMode = ShadowCastingMode.Off; m = s.y * 5; } if (m < .22f) r.shadowCastingMode = ShadowCastingMode.Off; if (m < .55f) r.gameObject.layer = 12; else if (m < 2.2f) r.gameObject.layer = 13;
        }
    }
    void Update()
    {
        if ((t -= Time.unscaledDeltaTime) > 0) return; t = .3f; var c = Camera.main; if (!c) return; /* how far small things are drawn: Gfx.Reach */ var p = c.transform.position; foreach (var h in halls) { bool off = h.b.SqrDistance(p) > (h.show + (h.off ? 0 : 3)) * (h.show + (h.off ? 0 : 3)); if (off == h.off) continue; h.off = off; foreach (var r in h.rs) if (r) r.forceRenderingOff = off; }
    }
}
