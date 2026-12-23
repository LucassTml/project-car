using System;
using System.Collections.Generic;
using UnityEngine;

/// Walks a character object (the Girl itself or its Npc parent) along points at ground height, with the walk animation.
/// Speeds up and slows down softly, turns before it walks off, never slides sideways.
public class Walker : MonoBehaviour
{
    Girl girl; readonly List<Vector3> pts = new List<Vector3>(); float speed, v, stuck; Action done; int i;
    public static Walker Go(GameObject who, IList<Vector3> path, float speed = 1.35f, Action done = null)
    { var w = who.GetComponent<Walker>(); if (!w) w = who.AddComponent<Walker>(); w.girl = who.GetComponentInChildren<Girl>(); w.pts.Clear(); w.pts.AddRange(path); w.speed = speed; w.done = done; w.i = 0; w.ways = 0; w.look = 0; if (!w.enabled) w.v = 0; w.stuck = 0; w.enabled = true; return w; }
    float look; int ways;
    /// Way around parked cars: a target inside a car moves beside it, a line through a car gets the best corner in between.
    void Detour()
    {
        Vector3 e; if (Girl.InCar(pts[i], .12f, out e)) { Girl.InCar(pts[i], .3f, out e); pts[i] = new Vector3(e.x, pts[i].y, e.z); } if (ways > 12) return; Vector3 a = transform.position, b = pts[i]; var c = Through(a, b); if (!c) return; float hx = c.def.wid / 2 + .5f, hz = c.def.len / 2 + .5f, best = 1e9f; Vector3 go = Vector3.zero;
        for (int k = 0; k < 4; k++) { var q = c.transform.TransformPoint(new Vector3((k & 1) == 0 ? -hx : hx, 0, k < 2 ? -hz : hz)); q.y = a.y; if ((q - a).sqrMagnitude < .09f || Through(a, q)) continue; float d = (q - a).magnitude + (b - q).magnitude + (Through(q, b) ? 3 : 0) + (Physics.CheckSphere(q + Vector3.up * .9f, .2f, 1, QueryTriggerInteraction.Ignore) ? 6 : 0); if (d < best) { best = d; go = q; } }
        if (best < 1e8f) { pts.Insert(i, go); ways++; }
    }
    static Car Through(Vector3 a, Vector3 b)
    {
        foreach (var c in Car.All)
        {
            if (!c || !c.isActiveAndEnabled || c.lifted || c.Moto || (c.transform.position - a).sqrMagnitude > 400) continue; Vector3 p = c.transform.InverseTransformPoint(a), q = c.transform.InverseTransformPoint(b); if (p.y > 1.5f || p.y < -1.5f) continue; float hx = c.def.wid / 2 + .12f, hz = c.def.len / 2 + .12f, t0 = 0, t1 = 1, dx = q.x - p.x, dz = q.z - p.z; if (Mathf.Abs(p.x) < hx && Mathf.Abs(p.z) < hz) continue;
            if (Clip(-dx, p.x + hx, ref t0, ref t1) && Clip(dx, hx - p.x, ref t0, ref t1) && Clip(-dz, p.z + hz, ref t0, ref t1) && Clip(dz, hz - p.z, ref t0, ref t1) && t1 - t0 > .001f) return c;
        }
        return null;
    }
    static bool Clip(float d, float n, ref float t0, ref float t1) { if (Mathf.Abs(d) < 1e-6f) return n >= 0; float r = n / d; if (d < 0) { if (r > t1) return false; if (r > t0) t0 = r; } else { if (r < t0) return false; if (r < t1) t1 = r; } return true; }
    public void Stop() { if (girl) girl.speed = 0; v = 0; enabled = false; }
    void Update()
    {
        if ((look -= Time.deltaTime) < 0 && i < pts.Count) { look = .4f; Detour(); }
        if (i >= pts.Count) { Stop(); var d = done; done = null; if (d != null) d(); return; } float dt = Time.deltaTime; if (dt <= 0) return; var to = pts[i] - transform.position; to.y = 0; float dist = to.magnitude; bool lastPt = i == pts.Count - 1; if (dist <= Mathf.Max(v * dt, lastPt ? .04f : .22f)) { i++; return; }
        float ang = Vector3.Angle(transform.forward, to), want = speed * Mathf.Clamp01(1.15f - ang / 75); if (lastPt) want = Mathf.Min(want, Mathf.Max(.3f, Mathf.Sqrt(2 * 1.9f * dist))); stuck = want < .1f ? stuck + dt : 0; if (stuck > 1.5f) want = speed * .5f; v = Mathf.MoveTowards(v, want, (want > v ? 3.2f : 5) * dt); float s = Mathf.Min(v * dt, dist);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), Mathf.Lerp(150, 260, ang / 90) * dt); var p = transform.position + to / dist * s; p.y = Mathf.MoveTowards(p.y, Mathf.Lerp(p.y, pts[i].y, Mathf.Clamp01(s / dist * 3)), 1); transform.position = p; if (girl) girl.speed = Mathf.Max(v, .001f);
    }
}
