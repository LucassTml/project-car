using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Picture actions of version 13 for the places outside: do:via0, do:via1 ... stand on every road in turn, about every 190 m, looking along it (even numbers forward, odd backward).
public partial class SelfTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void V13LugaresDo()
    {
        Do["zvila"] = () => { ZFight.Run(new Bounds(new Vector3(-55, 4, 0), new Vector3(70, 8.6f, 34))); }; Do["zcentro"] = () => { ZFight.Run(new Bounds(new Vector3(-62, 8, 305), new Vector3(36, 17, 60))); }; Do["criativo"] = () => Creative.Start_(0);
        for (int k = 0; k < 90; k++)
        {
            int i = k; Do["via" + i] = () =>
            {
                Region.Now(); int n = 0; foreach (var r in Roads.All) for (float s = 25; s < r.Length - 20; s += 190) if (n++ == i) { var p = r.At(s, out _) + Vector3.up * .3f; float yaw = r.Yaw(s) + (i % 2 == 0 ? 0 : 180); Game.I.player.Teleport(p, yaw); Debug.Log("[via] " + i + " " + r.id + " " + s.ToString("F0") + " " + p.ToString("F0")); return; }
                Debug.Log("[via] " + i + " none, " + n + " in all");
            };
        }
    }

    /// "some13": 100 km/h along the Vila, the Centro road and the road to the sea. Writes down every big piece (over 2.5 m high) of the areas that appears closer than 150 m, and takes a picture every second.
    IEnumerator V13Pop()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 11; g.minutesPerSecond = 0; Hud.Hide = true; float w0 = Time.unscaledTime; while (!Region.AllIn && Time.unscaledTime - w0 < 70) yield return null; P("world complete " + Region.AllIn); foreach (var a in Region.Areas) if (a.show < 150 && a.rs != null) { float big = 0; foreach (var r in a.rs) if (r) big = Mathf.Max(big, r.bounds.size.y); if (big > 2.5f) P("  short area " + a.id + " show " + a.show + " tallest " + big.ToString("F1")); }
        int bad = 0; foreach (var id in new[] { "vila", "centro", "praia" })
        {
            var r = Roads.Get(id); float s = 5, snap = 0, pic = 0; int k = 0; var was = new Dictionary<Renderer, bool>(); var seen = new Dictionary<string, (int n, float d)>(); float t0 = Time.time; bool first = true;
            while (s < r.Length - 5 && Time.time - t0 < 34)
            {
                var at = r.At(s, out _); p.Teleport(at + Vector3.up * .2f, r.Yaw(s)); yield return null; s += 27.8f * Mathf.Min(Time.deltaTime, .05f); if (Time.time - t0 < 1.5f) s = 5; var me = p.transform.position; var fw = Quaternion.Euler(0, r.Yaw(s), 0) * Vector3.forward;
                if (Time.time - t0 > 1.4f && Time.time > snap) { snap = Time.time + .25f; foreach (var a in Region.Areas) if (a.rs != null) foreach (var q in a.rs) { if (!q || q.bounds.size.y < 2.5f || q.gameObject.layer >= 12 && q.gameObject.layer <= 14) continue; bool on = !q.forceRenderingOff && q.enabled, o; if (!was.TryGetValue(q, out o)) o = first && on; if (on && !o && !first) { float d = Mathf.Sqrt(q.bounds.SqrDistance(me)); if (d < 150 && Vector3.Dot(q.bounds.center - me, fw) > 0) { (int n, float d) e; if (!seen.TryGetValue(a.id, out e)) e = (0, 999); seen[a.id] = (e.n + 1, Mathf.Min(e.d, d)); } } was[q] = on; } first = false; }
                if (Time.time > pic) { pic = Time.time + 1; yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "some_" + id + "_" + (k++).ToString("00") + ".jpg"), t.EncodeToJPG(70)); Destroy(t); }
            }
            foreach (var e in seen) P("  " + id + ": " + e.Key + " " + e.Value.n + " pieces, nearest " + e.Value.d.ToString("F0") + " m"); bad += seen.Count; P(id + " driven to " + s.ToString("F0") + " of " + r.Length.ToString("F0"));
        }
        Check("nothing big appears nearer than 150 m at 100 km/h", bad == 0, bad + " areas");
    }
}
