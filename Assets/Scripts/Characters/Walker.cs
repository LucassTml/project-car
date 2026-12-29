using System;
using System.Collections.Generic;
using UnityEngine;

/// Walks a character object (the Girl itself or its Npc parent) along points at ground height, with the walk animation.
/// Speeds up and slows down softly, turns before it walks off, never slides sideways.
public class Walker : MonoBehaviour
{
    Girl girl; readonly List<Vector3> pts = new List<Vector3>(); float speed, v, stuck, no; Action done; int i;
    public static Walker Go(GameObject who, IList<Vector3> path, float speed = 1.35f, Action done = null)
    { var w = who.GetComponent<Walker>(); if (!w) w = who.AddComponent<Walker>(); w.girl = who.GetComponentInChildren<Girl>(); w.pts.Clear(); w.pts.AddRange(path); w.speed = speed; w.done = done; w.i = 0; w.way.Clear(); if (!w.enabled) w.v = 0; w.stuck = 0; w.enabled = true; return w; }
    readonly CarWay way = new CarWay();
    public void Stop() { if (girl) girl.speed = 0; v = 0; enabled = false; }
    void Update()
    {
        if (i >= pts.Count) { Stop(); var d = done; done = null; if (d != null) d(); return; } float dt = Time.deltaTime; if (dt <= 0) return; if (StoryMind.Talks(transform)) { v = 0; if (girl) girl.speed = 0; return; } // round vehicles, out of them, aside from moving ones; a point nobody can reach is given up after a while
        var here = transform.position; var aim = way.Aim(here, pts[i], .24f); var to = aim - here; to.y = 0; float dist = to.magnitude; bool lastPt = i == pts.Count - 1, home = !way.inside && !way.rush; if (home && CarWay.Flat(way.Goal, here) <= Mathf.Max(v * dt, lastPt ? .04f : .22f)) { i++; no = 0; return; } if (way.noway) { v = 0; if (girl) girl.speed = 0; if ((no += dt) > 1.6f) { no = 0; i++; } return; } if (dist < 1e-4f) return;
        float ang = Vector3.Angle(transform.forward, to), want = speed * Mathf.Clamp01(1.15f - ang / 75); if (lastPt && home) want = Mathf.Min(want, Mathf.Max(.3f, Mathf.Sqrt(2 * 1.9f * CarWay.Flat(way.Goal, here)))); if (way.wait) want = 0; else if (!home) want = way.rush ? 2.6f : 1.6f; stuck = want < .1f ? stuck + dt : 0; if (stuck > 1.5f && !way.wait) want = speed * .5f; v = Mathf.MoveTowards(v, want, (want > v ? 3.2f : 5) * dt); if (!home) v = Mathf.Max(v, way.rush ? 1.5f : .8f); float s = Mathf.Min(v * dt, dist);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), Mathf.Lerp(150, 260, ang / 90) * dt); var p = transform.position + to / dist * s; p.y = Mathf.MoveTowards(p.y, Mathf.Lerp(p.y, pts[i].y, Mathf.Clamp01(s / dist * 3)), 1); transform.position = way.Step(here, p); if (girl) girl.speed = Mathf.Max(v, .001f);
    }
}
