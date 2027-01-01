using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Checks of the shops added in version 13: "abre13" (every shop opens in its hours and can be walked into, also when the areas were built while playing) and "vista13" (from the road the inside is there at 15, 35 and 60 m).
public partial class SelfTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void V13Lojas()
    {
        foreach (int k in new[] { 15, 35, 60 }) for (int i = 0; i < 40; i++) { int d = k, n = i; Do["rua" + d + "_" + n] = () => { Region.Now(); Hud.Hide = true; var s = ShopTest.All[n]; var p = Game.I.player; p.Teleport(s.n.TransformPoint(new Vector3(-d * .985f, .1f, -7.5f)), s.n.eulerAngles.y + 78); p.cc.enabled = false; p.SetPitch(0); }; }
        for (int i = 0; i < 8; i++) { int n = i; Do["fechada" + n] = () => { Region.Now(); var t = Shops13.Closed[n]; var p = Game.I.player; p.Teleport(t.TransformPoint(new Vector3(-1.6f, .2f, -5.6f)), t.eulerAngles.y + 14); p.SetPitch(-5); }; }
        Do["semhud"] = () => Hud.Hide = true; Do["tudo"] = () => { Region.Now(); ShopHours.Always = true; };
        // things drawn right now: for comparing the street before and after
        Do["conta"] = () => { var c = Game.I.player.cam; var pl = GeometryUtility.CalculateFrustumPlanes(c); var far = c.layerCullDistances; int n = 0, sh = 0; long tr = 0; var ct = new Dictionary<int, int>(); foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.enabled || r.forceRenderingOff || !GeometryUtility.TestPlanesAABB(pl, r.bounds)) continue; int l = r.gameObject.layer; float dd = (r.bounds.center - c.transform.position).magnitude; if (far[l] > 0 && dd > far[l] || dd > c.farClipPlane) continue; int m = r.sharedMaterials.Length; n += m; if (l == 14) sh += m; } Debug.Log("[conta] " + n + " draws, " + sh + " inside shops, limits " + far[12] + "/" + far[13] + " at " + c.transform.position.ToString("F0")); };
    }
    static bool Room13(Transform n, Renderer r, float w, float od) { var c = n.InverseTransformPoint(r.bounds.center); return Mathf.Abs(c.x) < w / 2 && c.z > .3f && c.z < od && c.y > .1f && c.y < 3.3f; }

    // ---- "vista13": what one sees from a car
    IEnumerator Vista13()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.minutesPerSecond = 0; g.hour = 14; ShopHours.Always = true; Region.Now(); Pedestrians.Limit = 0; yield return new WaitForSeconds(2); var cam = p.cam; var far = cam.layerCullDistances;
        foreach (var s in ShopTest.All.ToList())
        {
            if (!s.n) continue; p.Teleport(s.n.TransformPoint(new Vector3(0, .4f, -7.5f)), 0); yield return new WaitForSeconds(1); /* the area itself appears */ var list = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.enabled && r.name != "goldfig" && !(r.GetComponent<TextMesh>() && r.gameObject.layer == 12) && r.name != "pombo" && (r.bounds.center - s.n.position).sqrMagnitude < 150 && Room13(s.n, r, s.w, s.od) && !r.GetComponentInParent<Rigidbody>() && !r.GetComponentInParent<Girl>() && !r.GetComponentInParent<Mirror>()).ToList(); foreach (int side in new[] { -1, 1 }) foreach (float d in new[] { 15f, 35, 60 })
            {
                p.cc.enabled = false; p.Teleport(s.n.TransformPoint(new Vector3(side * d, .4f, -7.5f)), s.n.eulerAngles.y - side * 82); p.cc.enabled = false; for (int i = 0; i < 4; i++) yield return null; int all = 0, gone = 0; string by = "";
                foreach (var r in list) { all++; float lim = far[r.gameObject.layer], dist = (r.bounds.center - cam.transform.position).magnitude; if (r.forceRenderingOff || !r.gameObject.activeInHierarchy || lim > 0 && dist > lim) { gone++; if (gone < 4) by += r.name + " of " + (r.transform.parent ? r.transform.parent.name : "-") + " layer " + r.gameObject.layer + "; "; } }
                if (all == 0 || gone > 0) Check(s.name + " is complete from " + d + " m", false, gone + " of " + all + " missing " + by); else if (side > 0 && d == 60) Check(s.name + " is complete from the road", true, all + " meshes");
            }
        }
        // drive along the Rua do Comércio at 60 km/h: nothing may switch on closer than 45 m
        int flips = 0; string wh = ""; var was = new Dictionary<ShopSight.Hall, bool>(); for (float z = 210; z < 335; z += 16.7f * Mathf.Max(.01f, Time.deltaTime)) { p.Teleport(new Vector3(-117, .5f, z), 0); p.cc.enabled = false; yield return null; foreach (var h in ShopSight.All) { if (!h.n) continue; bool o; float d = (h.c - cam.transform.position).magnitude; if (was.TryGetValue(h, out o) && o && !h.off && d < 45) { flips++; wh += h.name + " " + d.ToString("F0") + "; "; } was[h] = h.off; } }
        Check("nothing pops up beside the car", flips == 0, flips + " " + wh); p.cc.enabled = true; ShopHours.Always = false;
    }

    // ---- "abre13": opening hours and doors
    IEnumerator Abre13()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.minutesPerSecond = 0; g.hour = 4.5f; Pedestrians.Limit = 0; float t0 = Time.realtimeSinceStartup; // everything shut while the areas are built, exactly as on a drive at night
        p.Teleport(new Vector3(-112, .3f, 262), 0); while (!Region.AllIn && Time.realtimeSinceStartup - t0 < 60) yield return null; P("areas built after " + (Time.realtimeSinceStartup - t0).ToString("F0") + " s"); if (!Region.AllIn) Region.Now(); yield return new WaitForSeconds(1);
        foreach (var s in ShopTest.All.ToList())
        {
            if (!s.n) continue; var h = ShopHours.Hours(s.name); if (h == Vector2.zero) { if (!s.n.IsChildOf(Region.I.transform) || s.name.Contains("Quinta")) continue; Check(s.name + " has opening hours", false); continue; } string bad = "";
            var front = s.n.TransformPoint(new Vector3(0, .14f, -1.6f)); foreach (float at in new[] { h.x + .1f, (h.x + h.y) / 2, h.y - .1f })
            {
                g.hour = Mathf.Repeat(h.x - 1, 24); p.Teleport(s.n.TransformPoint(new Vector3(0, .3f, -9)), s.n.eulerAngles.y); yield return new WaitForSeconds(.1f); g.hour = Mathf.Repeat(at, 24); float w = 0; while (ShopHours.StateOf(s.n) > 0 && w < 4) { w += Time.deltaTime; yield return null; } if (ShopHours.StateOf(s.n) != 0) { bad += "shut at " + g.hour.ToString("F1") + " (" + ShopHours.StateOf(s.n) + "); "; continue; }
                Physics.SyncTransforms(); string why; if (!ShopTest.WalkIn(s, out why)) bad += why + "; ";
                // the real body walks in through the middle of the door
                if (at == h.x + .1f) { var free = ShopTest.Door(s); p.Teleport(s.n.TransformPoint(new Vector3(free, .3f, -1.5f)), s.n.eulerAngles.y); yield return null; var cc = p.cc; for (float t = 0; t < 1.6f; t += Time.deltaTime) { cc.Move(s.n.forward * 2.2f * Time.deltaTime + Vector3.down * 2 * Time.deltaTime); yield return null; } float z = s.n.InverseTransformPoint(p.transform.position).z; if (z < .8f) bad += "the body stops at z " + z.ToString("F1") + "; "; }
            }
            p.Teleport(front, s.n.eulerAngles.y); g.hour = Mathf.Repeat(h.y + 1, 24); for (float t = 0; t < 4 && ShopHours.StateOf(s.n) < 1; t += Time.deltaTime) yield return null; if (ShopHours.StateOf(s.n) < 1) bad += "still open at night; "; else { Physics.SyncTransforms(); string why; if (ShopTest.WalkIn(s, out why)) bad += "one can walk through the closed curtain; "; }
            Check(s.name + " opens and closes (" + ShopHours.T_(h.x) + " to " + ShopHours.T_(h.y) + ")", bad == "", bad);
        }
    }
}
