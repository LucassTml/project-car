using System.Collections.Generic;
using UnityEngine;

/// The one list of vehicle boxes that everybody who walks obeys: player's and customers' cars, the tow truck and what it carries, traffic, bus, motorcycles, bicycles.
/// Boxes are flat rectangles with a heading, renewed once per frame for vehicles near the player. No allocations.
public static class CarBoxes
{
    public struct B { public Transform t; public Car car; public float hx, hz, x, y, z, fx, fz, vx, vz, sp; public bool fresh; }
    static B[] L = new B[64]; static int n, frame = -1; static float listT; public static int Count { get { return n; } }
    /// Things on wheels that are neither Car nor Traffic (bicycles): they add themselves.
    public struct Extra { public Transform t; public float hx, hz; } public static readonly List<Extra> Extras = new List<Extra>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reset() { n = 0; frame = -1; listT = 0; Extras.Clear(); }
    static void Add(Transform t, Car c, float hx, float hz, Vector3 o)
    {
        var p = t.position; if ((p - o).sqrMagnitude > 25600) return; if (n == L.Length) System.Array.Resize(ref L, n * 2); int k = -1; for (int i = n; i < old; i++) if (L[i].t == t) { k = i; break; }
        if (k < 0) { for (int i = 0; i < old && i < O.Length; i++) if (O[i].t == t) { k = i; break; } L[n] = k >= 0 ? O[k] : new B { t = t, car = c, fresh = true }; } else L[n] = O[k]; L[n].hx = hx; L[n].hz = hz; n++;
    }
    static B[] O = new B[64]; static int old;
    static void Relist()
    {
        if (!Game.I || !Game.I.player) { n = 0; return; } listT = Time.time + .25f; if (O.Length < L.Length) O = new B[L.Length]; System.Array.Copy(L, O, n); old = n; n = 0; var me = Game.I.player.transform.position;
        var a = Car.All; for (int i = 0; i < a.Count; i++) { var c = a[i]; if (c && c.isActiveAndEnabled) Add(c.transform, c, c.Moto ? .24f : c.def.wid / 2, c.def.len / 2, me); }
        var tr = Traffic.All; for (int i = 0; i < tr.Count; i++) { var c = tr[i]; if (c && c.isActiveAndEnabled) Add(c.transform, null, c.HalfWide, c.HalfLong, me); }
        for (int i = 0; i < Extras.Count; i++) if (Extras[i].t && Extras[i].t.gameObject.activeInHierarchy) Add(Extras[i].t, null, Extras[i].hx, Extras[i].hz, me);
    }
    public static void Tick()
    {
        if (Time.frameCount == frame) return; frame = Time.frameCount; if (Time.time >= listT || listT > Time.time + 1) Relist(); float dt = Time.deltaTime;
        for (int i = 0; i < n; i++)
        {
            if (!L[i].t) { L[i] = L[--n]; i--; continue; } var p = L[i].t.position; var f = L[i].t.forward; float m = Mathf.Sqrt(f.x * f.x + f.z * f.z); if (m < .05f) { f = L[i].t.up; m = Mathf.Sqrt(f.x * f.x + f.z * f.z); } if (m > .05f) { L[i].fx = f.x / m; L[i].fz = f.z / m; }
            if (L[i].fresh || dt <= 0) { L[i].fresh = false; L[i].vx = L[i].vz = L[i].sp = 0; } else { float vx = (p.x - L[i].x) / dt, vz = (p.z - L[i].z) / dt; if (vx * vx + vz * vz > 3600) vx = vz = 0; float k = 1 - Mathf.Exp(-dt * 14); L[i].vx += (vx - L[i].vx) * k; L[i].vz += (vz - L[i].vz) * k; L[i].sp = Mathf.Sqrt(L[i].vx * L[i].vx + L[i].vz * L[i].vz); }
            L[i].x = p.x; L[i].y = p.y; L[i].z = p.z;
        }
    }
    static void Local(int i, float x, float z, out float lx, out float lz) { float dx = x - L[i].x, dz = z - L[i].z; lz = dx * L[i].fx + dz * L[i].fz; lx = dx * L[i].fz - dz * L[i].fx; }
    static Vector3 World(int i, float lx, float lz, float y) { return new Vector3(L[i].x + lz * L[i].fx + lx * L[i].fz, y, L[i].z + lz * L[i].fz - lx * L[i].fx); }
    static bool Level(int i, float y) { float d = y - L[i].y; return d > -1.45f && d < 1.4f; }
    /// Which vehicle stands on this place (plus margin)? -1 = none.
    public static int In(Vector3 p, float m) { Tick(); for (int i = 0; i < n; i++) { if (!Level(i, p.y)) continue; float a, b; Local(i, p.x, p.z, out a, out b); if (Mathf.Abs(a) < L[i].hx + m && Mathf.Abs(b) < L[i].hz + m) return i; } return -1; }
    /// The nearest free place beside vehicle i: out at the closest side, never through its length, not into a wall or another vehicle.
    public static Vector3 Exit(int i, Vector3 p, float m)
    {
        float a, b; Local(i, p.x, p.z, out a, out b); Vector3 best = p; float bc = 1e9f; float hx = L[i].hx + m, hz = L[i].hz + m;
        for (int k = 0; k < 4; k++) { float qx = k == 0 ? hx : k == 1 ? -hx : Mathf.Clamp(a, -hx, hx), qz = k == 2 ? hz : k == 3 ? -hz : Mathf.Clamp(b, -hz, hz), c = Mathf.Abs(qx - a) + Mathf.Abs(qz - b); if (k > 1 && L[i].sp > .4f) c += 5; if (c > bc) continue; var w = World(i, qx, qz, p.y); if (InOther(w, i, m * .6f)) c += 6; if (c < bc && Solid(w)) c += 8; if (c < bc) { bc = c; best = w; } }
        return best;
    }
    static bool InOther(Vector3 p, int not, float m) { for (int i = 0; i < n; i++) { if (i == not || !Level(i, p.y)) continue; float a, b; Local(i, p.x, p.z, out a, out b); if (Mathf.Abs(a) < L[i].hx + m && Mathf.Abs(b) < L[i].hz + m) return true; } return false; }
    static readonly Collider[] over = new Collider[16]; static readonly RaycastHit[] cast = new RaycastHit[16];
    static bool Wall(Collider c) { var r = c.attachedRigidbody; return !r && !c.GetComponentInParent<Girl>(); }
    /// A wall, post, tree or table stands here.
    public static bool Solid(Vector3 p) { int k = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .5f, p + Vector3.up * 1.3f, .17f, over, 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) if (Wall(over[i])) return true; return false; }
    static bool Walled(Vector3 a, Vector3 b) { var d = b - a; d.y = 0; float l = d.magnitude; if (l < .02f) return false; int k = Physics.SphereCastNonAlloc(a + Vector3.up * .75f, .16f, d / l, cast, l, 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) if (cast[i].distance > 0 && Wall(cast[i].collider)) return true; return false; }
    /// Floor height under a point, looking through vehicles and people.
    public static float Floor(Vector3 p) { int k = Physics.RaycastNonAlloc(p + Vector3.up * .8f, Vector3.down, cast, 2.4f, 1, QueryTriggerInteraction.Ignore); float y = -1e9f; for (int i = 0; i < k; i++) if (cast[i].normal.y > .5f && cast[i].point.y > y && Wall(cast[i].collider)) y = cast[i].point.y; return y < -1e8f ? p.y : y; }

    static bool Clip(float d, float q, ref float t0, ref float t1) { if (Mathf.Abs(d) < 1e-6f) return q >= 0; float r = q / d; if (d < 0) { if (r > t1) return false; if (r > t0) t0 = r; } else { if (r < t0) return false; if (r < t1) t1 = r; } return true; }
    static bool Cuts(int i, float ax, float az, float bx, float bz, float m)
    {
        float px, pz, qx, qz; Local(i, ax, az, out px, out pz); Local(i, bx, bz, out qx, out qz); float hx = L[i].hx, hz = L[i].hz; // somebody already closer than the margin may leave, but not come nearer
        float da = Mathf.Max(Mathf.Abs(px) - hx, Mathf.Abs(pz) - hz), db = Mathf.Max(Mathf.Abs(qx) - hx, Mathf.Abs(qz) - hz); m = Mathf.Min(m, Mathf.Min(da, db) - .01f); if (m < 0) { if (da < 0) return false; m = 0; }
        float t0 = 0, t1 = 1, dx = qx - px, dz = qz - pz; hx += m; hz += m; return Clip(-dx, px + hx, ref t0, ref t1) && Clip(dx, hx - px, ref t0, ref t1) && Clip(-dz, pz + hz, ref t0, ref t1) && Clip(dz, hz - pz, ref t0, ref t1) && t1 - t0 > .001f;
    }
    /// Does the straight line touch a vehicle? Returns its number or -1.
    public static int Crossed(Vector3 a, Vector3 b, float m) { Tick(); for (int i = 0; i < n; i++) if (Level(i, a.y) && Cuts(i, a.x, a.z, b.x, b.z, m)) return i; return -1; }

    // ---------- way round: shortest path over the corners of the boxes between here and there
    const int MaxBox = 7; static readonly int[] near = new int[MaxBox]; static readonly float[] nd = new float[MaxBox]; static readonly Vector3[] P = new Vector3[2 + MaxBox * 8]; static readonly float[] G = new float[P.Length]; static readonly int[] from = new int[P.Length]; static readonly byte[] st = new byte[P.Length]; public static int Routes;
    public static bool Route(Vector3 a, Vector3 b, float m, List<Vector3> o)
    {
        Tick(); Routes++; o.Clear(); int bn = 0; float abx = b.x - a.x, abz = b.z - a.z, ll = Mathf.Max(1e-4f, abx * abx + abz * abz);
        for (int i = 0; i < n; i++) { if (!Level(i, a.y)) continue; float t = Mathf.Clamp01(((L[i].x - a.x) * abx + (L[i].z - a.z) * abz) / ll), dx = a.x + abx * t - L[i].x, dz = a.z + abz * t - L[i].z, d = Mathf.Sqrt(dx * dx + dz * dz) - L[i].hz; if (d > 6) continue; int k = bn < MaxBox ? bn++ : d < nd[MaxBox - 1] ? MaxBox - 1 : -1; if (k < 0) continue; while (k > 0 && nd[k - 1] > d) { nd[k] = nd[k - 1]; near[k] = near[k - 1]; k--; } nd[k] = d; near[k] = i; }
        int c = 2; P[0] = a; P[1] = b; b.y = a.y; for (int k = 0; k < bn; k++) for (int q = 0; q < 8; q++) { int i = near[k]; float e = m + (q < 4 ? .07f : .65f); var w = World(i, ((q & 1) == 0 ? 1 : -1) * (L[i].hx + e), ((q & 2) == 0 ? 1 : -1) * (L[i].hz + e), a.y); bool bad = false; for (int j = 0; j < bn && !bad; j++) { float x, z; Local(near[j], w.x, w.z, out x, out z); bad = Mathf.Abs(x) < L[near[j]].hx + m && Mathf.Abs(z) < L[near[j]].hz + m; } if (!bad) P[c++] = w; }
        for (int i = 0; i < c; i++) { G[i] = 1e9f; st[i] = 0; from[i] = -1; } G[0] = 0;
        while (true)
        {
            int u = -1; float bd = 1e8f; for (int i = 0; i < c; i++) if (st[i] == 0) { float h = G[i] + Mathf.Sqrt((P[i].x - b.x) * (P[i].x - b.x) + (P[i].z - b.z) * (P[i].z - b.z)); if (h < bd) { bd = h; u = i; } } if (u < 0) return false; st[u] = 1; if (u == 1) break; if (u > 1 && Solid(P[u])) continue;
            for (int v = 1; v < c; v++) { if (st[v] != 0) continue; float dx = P[v].x - P[u].x, dz = P[v].z - P[u].z, g = G[u] + Mathf.Sqrt(dx * dx + dz * dz) + .15f; if (g >= G[v]) continue; bool cut = false; for (int k = 0; k < bn && !cut; k++) cut = Cuts(near[k], P[u].x, P[u].z, P[v].x, P[v].z, m); if (cut || Walled(P[u], P[v])) continue; G[v] = g; from[v] = u; }
        }
        for (int v = 1; v > 0; v = from[v]) o.Add(P[v]); o.Reverse(); return true;
    }
    /// A moving vehicle is about to roll over this place: where to step, and in how many seconds it comes.
    public static bool Threat(Vector3 p, float r, float sec, out Vector3 to, out float t)
    {
        Tick(); to = p; t = 99; bool any = false; for (int i = 0; i < n; i++)
        {
            if (L[i].sp < .35f || !Level(i, p.y)) continue; float a, b, ti; if (!Sweeps(i, p, r, sec, out a, out b, out ti) || ti >= t) continue; any = true; t = ti; float need = L[i].hx + r + .12f, sg = a >= 0 ? 1 : -1; var w = World(i, sg * need, b, p.y); if (InOther(w, i, .1f) || Solid(w)) { var w2 = World(i, -sg * need, b, p.y); bool time = Mathf.Abs(a) < .15f || (need + Mathf.Abs(a)) / 2.2f < ti; /* across its nose only when there is time for it */ bool free2 = !InOther(w2, i, .1f) && !Solid(w2); if (time && free2) w = w2; else if (free2 && ti > .15f && L[i].sp < 2.3f) w = World(i, -sg * need, b + (L[i].vx * L[i].fx + L[i].vz * L[i].fz > 0 ? 3.2f : -3.2f), p.y); /* a slow one: run ahead of it and across */ else w = World(i, sg * (L[i].hx + r * .6f), b, p.y); } to = w;
        }
        return any;
    }
    static bool Sweeps(int i, Vector3 p, float r, float sec, out float a, out float b, out float ti) { Local(i, p.x, p.z, out a, out b); float along = L[i].vx * L[i].fx + L[i].vz * L[i].fz, gap = (along >= 0 ? b : -b) - L[i].hz; ti = Mathf.Max(0, gap) / Mathf.Max(.3f, Mathf.Abs(along)); return Mathf.Abs(a) < L[i].hx + r && gap > -2 * L[i].hz && gap < Mathf.Abs(along) * sec + .3f; }
    /// Will something drive over this place in the next seconds? For whoever is about to step there.
    public static bool Swept(Vector3 p, float r, float sec) { Tick(); for (int i = 0; i < n; i++) { float a, b, ti; if (L[i].sp > .5f && Level(i, p.y) && Sweeps(i, p, r, sec, out a, out b, out ti)) return true; } return false; }
    /// The first fast vehicle that reaches this place within a second.
    public static bool Rushing(Vector3 p, out Vector3 at, out Vector3 v) { Tick(); at = v = Vector3.zero; float near = 1; for (int i = 0; i < n; i++) { if (L[i].sp < 2.2f || !Level(i, p.y)) continue; float ux = L[i].vx / L[i].sp, uz = L[i].vz / L[i].sp, dx = p.x - L[i].x, dz = p.z - L[i].z, along = dx * ux + dz * uz, lat = Mathf.Abs(dx * uz - dz * ux), t = (along - L[i].hz) / L[i].sp; if (along < -L[i].hz * .7f || t > near || lat > L[i].hx + .6f) continue; near = Mathf.Max(0, t); at = new Vector3(L[i].x, p.y, L[i].z); v = new Vector3(L[i].vx, 0, L[i].vz); } return v.x != 0 || v.z != 0; }
    /// Does something drive towards this place of a road, closer than far?
    public static bool Coming(Vector3 c, Vector3 dir, float half, float far) { Tick(); for (int i = 0; i < n; i++) { if (L[i].sp < 1) continue; float dx = L[i].x - c.x, dz = L[i].z - c.z, al = dx * dir.x + dz * dir.z, si = dx * dir.z - dz * dir.x; if (Mathf.Abs(si) < half && Mathf.Abs(al) < far && L[i].vx * -dx + L[i].vz * -dz > 0) return true; } return false; }
    public static Transform Of(int i) { return L[i].t; } public static Vector2 ToLocal(int i, Vector3 p) { float a, b; Local(i, p.x, p.z, out a, out b); return new Vector2(a, b); } public static Vector3 FromLocal(int i, Vector2 q, float y) { return World(i, q.x, q.y, y); }
    public static float Speed(int i) { return i >= 0 && i < n ? L[i].sp : 0; }
}

/// The way one walker goes: straight when it is free, round the corners of vehicles when not, out of a box when one was put on it, aside when one comes.
public class CarWay
{
    readonly List<Vector3> pts = new List<Vector3>(); int i; float next, waited; Vector3 goal, last; Transform inBox; Vector2 door; float doorT;
    /// Stand still a moment, a vehicle passes. / There is no way at all. / Get out of the way quickly.
    public bool wait, noway, rush, inside; public Vector3 Goal { get { return last; } }
    public void Clear() { pts.Clear(); i = 0; next = 0; waited = 0; noway = false; }
    public Vector3 Aim(Vector3 me, Vector3 to, float m)
    {
        rush = wait = inside = false; float now = Time.time; int b = CarBoxes.In(me, .06f);
        if (b >= 0) { inside = true; noway = false; pts.Clear(); next = 0; rush = CarBoxes.Speed(b) > .4f; var tr = CarBoxes.Of(b); if (inBox != tr || now > doorT) { inBox = tr; doorT = now + 2.5f; door = CarBoxes.ToLocal(b, CarBoxes.Exit(b, me, m + .06f)); } /* one door until out: no dithering between two sides */ return CarBoxes.FromLocal(b, door, me.y); } inBox = null;
        Vector3 aw; float t; if (CarBoxes.Threat(me, Mathf.Max(.24f, m), 1.7f, out aw, out t)) { rush = true; noway = false; pts.Clear(); next = 0; return aw; }
        if (pts.Count == 0 || (to - goal).sqrMagnitude > .04f || now >= next && (i < pts.Count && CarBoxes.Crossed(me, pts[i], m) >= 0 || i + 1 < pts.Count && CarBoxes.Crossed(pts[i], pts[i + 1], m) >= 0 || CarBoxes.In(last, m) >= 0))
        { if (now < next && pts.Count > 0 && (to - goal).sqrMagnitude < 1) return pts[Mathf.Min(i, pts.Count - 1)]; next = now + .3f; goal = to; last = to; i = 0; int g = CarBoxes.In(to, m); if (g >= 0) last = CarBoxes.Exit(g, to, m + .1f); noway = false; if (CarBoxes.Crossed(me, last, m) < 0 || CarBoxes.Crossed(me, last, m * .5f) < 0 && (last - me).sqrMagnitude < .25f) { pts.Clear(); pts.Add(last); } else if (!CarBoxes.Route(me, last, m, pts) && !CarBoxes.Route(me, last, m * .55f, pts)) { noway = true; pts.Clear(); return me; } }
        while (i < pts.Count - 1 && Flat(pts[i], me) < .14f) i++; var a = pts[Mathf.Min(i, pts.Count - 1)]; var d = a - me; d.y = 0; float l = d.magnitude; if (l > .05f && CarBoxes.Swept(me + d / l * Mathf.Min(l, .7f), .3f, 1.2f)) { waited += Time.deltaTime; if (waited < 2.5f) wait = true; else if (waited > 4) waited = 0; } else waited = Mathf.Max(0, waited - Time.deltaTime); return a;
    }
    public static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
    /// The step of this frame, refused when it would enter a vehicle.
    public Vector3 Step(Vector3 me, Vector3 to) { if (!inside && CarBoxes.In(to, .1f) >= 0 && CarBoxes.In(me, .1f) < 0) { next = 0; return me; } return to; }
}
