using System.Collections.Generic;
using UnityEngine;

/// People walking along the pavements: they stroll, cross at the crossings, chat, wait for the bus, look at the workshop, use umbrellas, step aside for the player and jump away from cars (nobody ever gets hurt).
/// The crowd follows the player around the loop, so the street always looks alive with few people. `Pedestrians.Limit` caps the number.
public class Pedestrian : MonoBehaviour
{
    enum S { Walk, Stop, Chat, Wait, Cross, Jump, Mad, Talk, Go, Sit, Back, Out }
    public Girl girl; float s, off, offT, turned = -9, speed, timer, think, danger; int dir = 1, side = 1; S st; CapsuleCollider cap; Vector3 jumpA, jumpB; float jumpT, pace; Pedestrian mate; float crossTo; string[] mine; Vector3 look; bool umbrella, away; int bench = -1;
    static readonly List<Pedestrian> all = new List<Pedestrian>(); static readonly Collider[] hit = new Collider[24]; static float[] blocked; static readonly float[] Cross = { 122.5f, 38, 201 }; static float bs; static int busy;
    public static int Limit = 18; static float want = 18; static Transform root;

    // id, hue variant (0 = as made), preferred pace
    static readonly string[] Who = { "ped01", "ped02", "ped03", "ped04", "ped05", "ped06", "ped07", "ped08", "ped09", "ped10", "ped11", "ped12", "ped02:1:Bruno", "ped05:1:Bianca", "ped10:1:Sônia", "ped09:1:Mateus", "ped01:1:Letícia", "ped12:1:Rogério" };
    static readonly Color[] Tints = { Color.white, new Color(.86f, .62f, .95f), new Color(.70f, .86f, .72f), new Color(1.05f, .74f, .62f) };

    public static void Build(Transform r)
    {
        all.Clear(); blocked = null; root = Kit.Node(r, Vector3.zero, "Pedestrians").transform; bs = Town.Nearest(new Vector3(18, 0, 0));
        for (int i = 0; i < Who.Length; i++)
        {
            var q = Who[i].Split(':'); if (!Girl.Exists(q[0])) continue; var go = Kit.Node(root, new Vector3(0, -50 - i, 0), "ped_" + q[0]); var p = go.AddComponent<Pedestrian>(); p.girl = Girl.Spawn(q[0], go.transform, Vector3.zero, 0); if (!p.girl) { Destroy(go); continue; }
            if (q.Length > 1) { p.girl.displayName = q[2]; p.girl.Tint(Tints[1 + i % 3]); } p.mine = Lines(q[0]); p.cap = go.AddComponent<CapsuleCollider>(); p.cap.height = p.girl.Height; p.cap.radius = .24f; p.cap.center = Vector3.up * p.girl.Height * .5f; var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 60;
            Simple.On(go, () => p.st == S.Jump ? "" : "[E] Falar com " + p.girl.displayName, x => p.Greet(x), 3); p.speed = p.girl.id == "ped04" ? 2.9f : p.girl.id == "ped06" || p.girl.id == "ped03" ? .82f : Random.Range(1.05f, 1.4f); p.away = true; go.SetActive(false); all.Add(p);
        }
        root.gameObject.AddComponent<Crowd>();
    }
    /// Decides who is outside: fewer at night and in the rain; people far behind the player reappear ahead of him.
    class Crowd : MonoBehaviour
    {
        float t = .5f; void Update()
        {
            t -= Time.deltaTime; if (t > 0 || !Game.I || !Game.I.player || Game.I.title) return; t = .4f; var g = Game.I; if (blocked == null) Survey(); Parked(); float h = g.hour; want = h < 5 || h > 23 ? 2 : h < 6.5f || h > 21 ? 5 : h > 18.5f ? 11 : 18; if (Weather.Rain > .3f) want *= .6f; want = Mathf.Min(want, Mathf.Min(Limit, Gfx.Crowd)); Vector3 pp = g.player.transform.position; int on = 0; foreach (var p in all) if (!p.away) on++;
            float me = Town.Nearest(pp); foreach (var p in all)
            {
                if (!p.away) { float d = (p.transform.position - pp).magnitude; if (d > 125 || on > want && d > 45 && !p.girl.Visible) { p.Leave(); on--; } }
                else if (on < want && Random.value < .5f) { bool first = Time.timeSinceLevelLoad < 40 && on < want - 3; float a = first ? Random.Range(-95f, 95f) : (Random.value < .5f ? -1 : 1) * Random.Range(62f, 105f); if (p.Enter(me + a, pp)) on++; }
            }
        }
    }
    /// One look at the world: which spots of the pavement are taken by poles, trees and tables.
    static readonly float[] Lanes = { 5.75f, 6.35f, 6.95f }; static int n;
    static void Survey()
    {
        Seats();
        n = Mathf.CeilToInt(Town.PathLength); blocked = new float[n * 6]; for (int i = 0; i < n; i++) for (int k = 0; k < 6; k++) { var p = Town.Beside(i, (k < 3 ? 1 : -1) * Lanes[k % 3]); RaycastHit h; float y = 0; bool ok = Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, out h, 3, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore); if (ok) y = h.point.y; if (!ok || y > .32f || Physics.CheckCapsule(p + Vector3.up * (y + .5f), p + Vector3.up * (y + 1.5f), .24f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) y = -1; blocked[i * 6 + k] = y; }
    }
    static readonly List<KeyValuePair<Vector3, Vector3>> seats = new List<KeyValuePair<Vector3, Vector3>>(); static bool[] taken = new bool[0]; Vector3 seatAt, seatDir;
    static void Seats() { seats.Clear(); foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "cadeira" && t.parent) { var p = t.position; if (Mathf.Abs(p.z) > 10.5f || Mathf.Abs(p.z) < 5 || p.x < -75 || p.x > 90) continue; var d = t.parent.position - p; d.y = 0; if (d.magnitude > .4f && d.magnitude < 1.3f) seats.Add(new KeyValuePair<Vector3, Vector3>(p, d.normalized)); } taken = new bool[seats.Count]; }
    static float Ground(float s, float off) { int i = (int)Mathf.Repeat(s, n) % n, k = off > 0 ? 0 : 3; float a = Mathf.Abs(off); int l = a < 6.05f ? 0 : a < 6.65f ? 1 : 2; if (parked.Length == blocked.Length && parked[i * 6 + k + l]) return -1; return blocked[i * 6 + k + l]; }
    /// Cars left on the pavement close those spots.
    static bool[] parked = new bool[0]; static readonly List<int> flagged = new List<int>(); static float parkT;
    static void Parked()
    {
        if (parked.Length != n * 6) parked = new bool[n * 6]; foreach (int f in flagged) if (f < parked.Length) parked[f] = false; flagged.Clear(); Vector3 e;
        foreach (var c in Car.All) { if (!c || !c.isActiveAndEnabled || Mathf.Abs(c.speed) > 2) continue; float at = Town.Nearest(c.transform.position); if ((Town.Beside(at, 0) - c.transform.position).magnitude > 12) continue; for (int d = -5; d <= 5; d++) for (int k = 0; k < 6; k++) { int i = (int)Mathf.Repeat(at + d, n) % n, j = i * 6 + k; if (!parked[j] && Girl.InCar(Town.Beside(i, (k < 3 ? 1 : -1) * Lanes[k % 3]), .3f, out e)) { parked[j] = true; flagged.Add(j); } } }
    }
    float Free(float at, float want) { float sg = Mathf.Sign(want), best = -1, bd = 9; for (int l = 0; l < 3; l++) { float o = Lanes[l] * sg; if (Ground(at, o) < 0 || Ground(at + dir, o) < 0 || Ground(at + dir * 2, o) < 0) continue; float d = Mathf.Abs(Lanes[l] - Mathf.Abs(want)); if (d < bd) { bd = d; best = o; } } return bd > 8 ? 0 : best; }

    bool Enter(float at, Vector3 player)
    {
        s = Mathf.Repeat(at, Town.PathLength); side = Random.value < .5f ? 1 : -1; dir = Random.value < .5f ? 1 : -1; off = Free(s, side * 6.35f); if (off == 0) return false; offT = off; var p = Town.Beside(s, off, Mathf.Max(0, Ground(s, off))); var cam = Game.I.player.cam; if (cam && Time.timeSinceLevelLoad > 40 && (p - player).magnitude > 32) { var v = cam.WorldToViewportPoint(p + Vector3.up); if (v.z > 0 && v.x > -.1f && v.x < 1.1f && v.z < 80) return false; }
        away = false; st = S.Walk; think = Random.Range(3f, 14f); bench = -1; transform.position = p; transform.rotation = Quaternion.Euler(0, Town.Yaw(s) + (dir > 0 ? 0 : 180), 0); gameObject.SetActive(true); umbrella = false; pace = speed; girl.pose = Pose.Idle; girl.seated = false; return true;
    }
    void Leave() { if (bench >= 0) taken[bench] = false; bench = -1;  if (mate) { mate.mate = null; mate.st = S.Walk; mate = null; } away = true; gameObject.SetActive(false); }

    void Update()
    {
        if (blocked == null || Time.timeScale == 0) return; float dt = Time.deltaTime; var pl = Game.I.player; Vector3 pos = transform.position, pp = pl.transform.position; float pd = (pp - pos).magnitude; danger -= dt; if (danger < 0) { danger = pd < 45 ? .1f : .5f; if (pd < 60 && st != S.Jump) Danger(pos); }
        if ((wedge -= dt) < 0) { wedge = .3f + .1f * Random.value; if (pd < 90 && st != S.Jump && st != S.Out) { Vector3 ex; if (Wedged(pos, .02f, out ex)) StepOut(ex); } if (st == S.Walk) { if ((pos - wasAt).sqrMagnitude > .06f) { wasAt = pos; idle = 0; } else if ((idle += .35f) > 6) { idle = 0; if (!girl.Visible) { Leave(); return; } st = S.Stop; timer = Random.Range(5f, 10f); look = transform.forward; girl.pose = Pose.Phone; } } else idle = 0; }
        switch (st)
        {
            case S.Out: { var d = outTo - pos; d.y = 0; timer -= dt; if (d.magnitude < .1f || timer < 0) { Vector3 ex; pace = 0; if (Wedged(pos, .02f, out ex)) { if (!girl.Visible || ++tries > 4) { tries = 0; Leave(); return; } StepOut(ex); break; } tries = 0; Rejoin(); break; } float v = Pace(1.5f, d, dt); if (v < .25f) v = .25f; transform.position = pos + d.normalized * Mathf.Min(v * dt, d.magnitude) + Vector3.up * Mathf.Clamp(outTo.y - pos.y, -dt, dt); Turn(d, dt); girl.speed = v; break; }
            case S.Walk: Walk(dt, pos, pp, pd); break;
            case S.Cross: Crossing(dt); break;
            case S.Stop: case S.Chat: case S.Wait: girl.speed = 0; Coast(dt); Turn(look, dt); timer -= dt; if (timer < 0 || st == S.Chat && !mate) Resume(); else if (st == S.Chat && girl.pose != Pose.Laugh && (think -= dt) < 0) { think = Random.Range(2.5f, 6f); if (Random.value < .55f) { girl.Talk(Random.Range(1.5f, 3.5f)); girl.pose = Pose.Idle; if (pd < 9) Voice.React(girl.id, Random.value < .5f ? "think" : "happy", girl, .35f, 20, .5f); } else { girl.pose = Random.value < .3f ? Pose.Laugh : Pose.Idle; if (girl.pose == Pose.Laugh) girl.Emote("Joy", 1.6f); timer = Mathf.Max(timer, 1); Invoke("Calm", 1.6f); } } break;
            case S.Jump: { jumpT += dt / .46f; float k = Mathf.Clamp01(jumpT), e = 1 - (1 - k) * (1 - k); var q = Vector3.Lerp(jumpA, jumpB, e); q.y += Mathf.Sin(k * Mathf.PI) * .42f; transform.position = q; if (k >= 1) { st = S.Mad; timer = Random.Range(2.2f, 3.2f); girl.pose = Random.value < .5f ? Pose.HandsOnHips : Pose.Point; girl.Emote("Angry", 3); Voice.React(girl.id, "angry", girl, .8f, .5f); cap.isTrigger = false; } break; }
            case S.Go: case S.Back: { var to = st == S.Go ? seatAt + seatDir * .42f : Town.Beside(s, off, Mathf.Max(0, Ground(s, off))); var d = to - pos; d.y = 0; if (d.magnitude < .08f || (timer -= dt) < 0) { girl.speed = pace = 0; if (st == S.Go) { st = S.Sit; timer = Random.Range(35f, 90f); girl.seated = true; girl.pose = Random.value < .6f ? Pose.Drink : Pose.Phone; think = 3; } else { st = S.Walk; think = 12; } break; } float v = Pace(Mathf.Min(speed, .35f + d.magnitude * 1.6f), d, dt); transform.position = pos + d.normalized * v * dt + Vector3.up * Mathf.Clamp(to.y - pos.y, -dt, dt); Turn(d, dt); girl.speed = v; break; }
            case S.Sit: { girl.speed = 0; var q = seatAt; q.y = pos.y; transform.position = Vector3.MoveTowards(pos, q + seatDir * .06f, dt * .9f); Turn(seatDir, dt); timer -= dt; if ((think -= dt) < 0) { think = Random.Range(4f, 9f); if (Random.value < .4f) { girl.Talk(2.5f); girl.Emote("Joy", 2); } } if (timer < 0) { girl.seated = false; girl.pose = Pose.Idle; if (bench >= 0) taken[bench] = false; bench = -1; st = S.Back; timer = 14; } break; }
            case S.Mad: girl.speed = 0; Turn(look, dt); timer -= dt; if (timer < 0) Rejoin(); break;
            case S.Talk: girl.speed = 0; Coast(dt); Turn(pp - pos, dt); timer -= dt; if (timer < 0 && pd > 1.1f || timer < -6) { girl.pose = Pose.Idle; Resume(); } break;
        }
    }
    float wedge, idle; int tries; Vector3 outTo, wasAt; static readonly Collider[] hit3 = new Collider[12];
    /// Is this body inside a vehicle (one of ours or the traffic)? ex = the nearest free place beside it.
    static bool Wedged(Vector3 p, float margin, out Vector3 ex)
    {
        if (Girl.InCar(p, margin, out ex)) { Vector3 e2; Girl.InCar(p, .36f, out ex); for (int i = 0; i < 3 && Girl.InCar(ex, .2f, out e2); i++) Girl.InCar(ex, .36f, out ex); return true; }
        int k = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .5f, p + Vector3.up * 1.2f, .1f, hit3, ~((1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) { var r = hit3[i].attachedRigidbody; if (!r || r.mass < 100 || r.GetComponent<Car>()) continue; var q = r.transform.InverseTransformPoint(p); ex = r.transform.TransformPoint(new Vector3(Mathf.Sign(q.x) * (hit3[i].bounds.extents.magnitude > 3.4f ? 1.75f : 1.4f), q.y, q.z)); ex.y = p.y; return true; } return false;
    }
    void StepOut(Vector3 ex) { if (mate) { mate.mate = null; mate = null; } if (bench >= 0) { taken[bench] = false; bench = -1; } CancelInvoke(); girl.seated = false; girl.pose = Pose.Idle; outTo = ex; RaycastHit h; if (Physics.Raycast(ex + Vector3.up * 1.2f, Vector3.down, out h, 2.4f, 1, QueryTriggerInteraction.Ignore)) outTo.y = h.point.y; timer = 3.5f; st = S.Out; }
    /// Back into the stream from wherever the body stands now.
    void Rejoin() { girl.pose = Pose.Idle; s = Town.Nearest(transform.position); /* exactly here, not at the next metre mark */ { Vector3 d0; for (int i = 0; i < 4; i++) { var c0 = Town.At(s, out d0); s = Mathf.Repeat(s + Vector3.Dot(transform.position - c0, d0.normalized), Town.PathLength); } } Vector3 d; var c = Town.At(s, out d); off = Vector3.Dot(transform.position - c, Vector3.Cross(Vector3.up, d)); if (Mathf.Abs(off) > 2) side = off > 0 ? 1 : -1; dir = Random.value < .5f ? 1 : -1; offT = Free(s, side * 6.35f); if (offT == 0) { dir = -dir; offT = Free(s, side * 6.35f); } if (offT == 0) offT = off; st = S.Walk; think = 8; }
    /// Nothing but a parked vehicle closes the pavement here: then people go round it along the kerb.
    static bool OnlyCar(float at, float o) { bool any = false; for (int l = 0; l < 3; l++) { int i = (int)Mathf.Repeat(at, n) % n, j = i * 6 + (o > 0 ? 0 : 3) + l; if (blocked[j] >= 0) { if (parked.Length == blocked.Length && parked[j]) any = true; } } return any; }
    void Calm() { if (st == S.Chat) girl.pose = Pose.Idle; }
    /// The step of one frame can be under a millimetre: only the direction counts.
    void Turn(Vector3 d, float dt) { d.y = 0; if (d.sqrMagnitude > 1e-10f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 200 * dt); }
    void Resume() { if (mate) { var m = mate; mate = null; m.mate = null; m.timer = Mathf.Min(m.timer, Random.Range(.2f, 1.2f)); } girl.pose = Pose.Idle; girl.seated = false; bench = -1; st = S.Walk; think = Random.Range(9f, 26f); offT = Free(s, side * 6.35f); if (offT == 0) offT = off; }
    void Walk(float dt, Vector3 pos, Vector3 pp, float pd)
    {
        bool rain = Weather.Rain > .25f; if (rain != umbrella) { umbrella = rain; } girl.pose = umbrella && girl.id != "ped04" ? Pose.Umbrella : girl.pose == Pose.Phone || girl.pose == Pose.Call ? girl.pose : Pose.Idle; float v = speed * (rain ? 1.15f : 1), look2 = s + dir * 2.4f;
        float o = Free(look2, offT); if (o == 0) { Vector3 e1; if ((OnlyCar(look2, side) || OnlyCar(look2 + dir, side) || OnlyCar(look2 + dir * 2, side)) && !Girl.InCar(Town.Beside(look2, side * 4.55f), .3f, out e1) && !Girl.InCar(Town.Beside(s + dir * 1.2f, side * 4.55f), .3f, out e1)) o = side * 4.55f; else { if (Time.time - turned < 4) { st = S.Stop; timer = Random.Range(4f, 9f); look = transform.forward; girl.pose = Pose.Phone; } turned = Time.time; dir = -dir; think = 5; return; } } if (Mathf.Abs(o - offT) > .05f) offT = o; float goal = offT;
        // make room for the player and for each other
        if (pd < 3.2f) { Vector3 rel = transform.InverseTransformPoint(pp); if (rel.z > -.2f && rel.z < 2.8f && Mathf.Abs(rel.x) < .75f) { float sg = rel.x > 0 ? -1 : 1; Vector3 r; Town.At(s, out r); float outw = Vector3.Dot(transform.right * sg, Vector3.Cross(Vector3.up, r)); float alt = off + outw * .85f; if (Mathf.Abs(alt) < 5.5f || Mathf.Abs(alt) > 7.3f) alt = off - outw * .85f; goal = Mathf.Clamp(Mathf.Abs(alt), 5.5f, 7.3f) * side; if (rel.z < .75f && Mathf.Abs(rel.x) < .42f && rel.z > 0) v = 0; else if (rel.z < 1.3f) v *= .55f; } }
        for (int i = 0; i < all.Count; i++) { var p = all[i]; if (p == this || p.away || p.side != side) continue; float ds = Mathf.DeltaAngle(s / Town.PathLength * 360, p.s / Town.PathLength * 360) / 360 * Town.PathLength * dir; if (ds < 0 || ds > 2.2f) continue; if (Mathf.Abs(p.off - off) < .5f) { if (p.dir == dir && p.st == S.Walk) v = Mathf.Min(v, p.speed * .95f); else goal = Mathf.Clamp(Mathf.Abs(off) + (Mathf.Abs(off) > 6.3f ? -.7f : .7f), 5.6f, 7.2f) * side; } }
        { Vector3 way = Way(0) + Way(1) * Mathf.Clamp(goal - off, -.6f, .6f); v = Pace(v, way, dt); if (pace < .3f) Turn(way, dt); } { float o2 = Mathf.MoveTowards(off, goal, dt * Mathf.Min(1.1f, v * .75f)), s2 = Mathf.Repeat(s + dir * v * dt / Mathf.Max(.6f, Curve(s, off)), Town.PathLength); Vector3 e3; if (Girl.InCar(Town.Beside(s2, o2), .16f, out e3)) { /* beside the bodywork: first sideways, then on */ s2 = s; if (Girl.InCar(Town.Beside(s2, o2), .16f, out e3)) o2 = off; v = Mathf.Min(v, .5f); } off = o2; s = s2; } float y = Mathf.Abs(off) < 4.9f ? 0 : Mathf.Max(0, Ground(s, off)); var to = Town.Beside(s, off, 0); to.y = Mathf.MoveTowards(pos.y, y, dt * .8f); var mv = to - pos; mv.y = 0; transform.position = to; if (v > .1f && mv.sqrMagnitude > 1e-8f) Turn(mv, dt); girl.speed = v;
        think -= dt; if (think > 0) return; think = Random.Range(8f, 22f); Decide(pos);
    }
    /// Real pace: softly up and down, and slow until the body faces the way it goes.
    float Pace(float want, Vector3 way, float dt) { way.y = 0; if (way.sqrMagnitude > 1e-6f) want *= Mathf.Clamp(1.15f - Vector3.Angle(transform.forward, way) / 75, .02f, 1); return pace = Mathf.MoveTowards(pace, want, (want > pace ? 2.6f : 4.5f) * dt); }
    Vector3 Way(float side) { Vector3 d; Town.At(s, out d); return side == 0 ? d * dir : Vector3.Cross(Vector3.up, d) * side; }
    void Coast(float dt) { if (pace < .03f) { pace = 0; return; } pace = Mathf.MoveTowards(pace, 0, 4.5f * dt); if (Ground(s + dir * .3f, off) >= 0) { s = Mathf.Repeat(s + dir * pace * dt, Town.PathLength); var to = Town.Beside(s, off, 0); to.y = transform.position.y; transform.position = to; } }
    static float Curve(float s, float off) { Vector3 a = Town.Beside(s - .5f, off), b = Town.Beside(s + .5f, off); return Vector3.Distance(a, b); }
    void Decide(Vector3 pos)
    {
        foreach (float c in Cross) if (Mathf.Abs(c - s) < 14 && Random.value < .55f) { crossTo = c; st = S.Cross; timer = 0; girl.pose = Pose.Idle; return; }
        float r = Random.value; if (side < 0 && Mathf.Abs(pos.x) < 14 && pos.z > 0 || Mathf.Abs(pos.x) < 14 && pos.z > 0) { if (r < .6f) { st = S.Stop; look = new Vector3(0, 0, 12) - pos; timer = Random.Range(4f, 9f); girl.pose = Random.value < .5f ? Pose.HandsOnHips : Pose.Think; return; } }
        if (Mathf.Abs(pos.x - 18) < 9 && pos.z < 0 && r < .6f) { int c = 0; foreach (var p in all) if (!p.away && p.st == S.Wait) c++; if (c < 3) { st = S.Wait; look = Vector3.forward + Vector3.right * .4f; timer = Random.Range(14f, 40f); girl.pose = Random.value < .6f ? Pose.Phone : Pose.ArmsCrossed; return; } }
        if (r < .55f && seats.Count > 0 && Weather.Rain < .3f) { int b = -1; float bd = 9; for (int i = 0; i < seats.Count; i++) if (!taken[i]) { float d = (seats[i].Key - pos).magnitude; if (d < bd) { bd = d; b = i; } } if (b >= 0 && !Physics.Linecast(pos + Vector3.up * .95f, seats[b].Key + seats[b].Value * .42f + Vector3.up * .95f, 1, QueryTriggerInteraction.Ignore)) { bench = b; taken[b] = true; seatAt = seats[b].Key; seatDir = seats[b].Value; st = S.Go; timer = 14; girl.pose = Pose.Idle; return; } }
        foreach (var p in all) if (p != this && !p.away && !p.mate && p.st == S.Walk && p.side == side && (p.transform.position - pos).sqrMagnitude < 12 && r < .7f) { mate = p; p.mate = this; st = p.st = S.Chat; timer = Random.Range(12f, 26f); p.timer = timer + .5f; look = p.transform.position - pos; p.look = -look; girl.pose = p.girl.pose = Pose.Idle; think = .5f; p.think = 2.5f; girl.lookAt = null; return; }
        if (r < .22f) girl.pose = girl.pose == Pose.Phone ? Pose.Idle : Pose.Phone; else if (r < .30f) girl.pose = girl.pose == Pose.Call ? Pose.Idle : Pose.Call; else if (r < .42f) { st = S.Stop; timer = Random.Range(3f, 7f); look = Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * transform.forward; girl.pose = Random.value < .5f ? Pose.Phone : Pose.Stretch; } else if (r < .50f) dir = -dir;
    }
    /// Walk to the zebra, wait until it is clear, walk over.
    void Crossing(float dt)
    {
        float ds = Mathf.DeltaAngle(s / Town.PathLength * 360, crossTo / Town.PathLength * 360) / 360 * Town.PathLength; if (Mathf.Abs(ds) > .3f && Mathf.Abs(off) > 5) { dir = ds > 0 ? 1 : -1; float v = Pace(speed, Way(0), dt); if (v < .3f) Turn(Way(0), dt); s = Mathf.Repeat(s + dir * v * dt, Town.PathLength); float f = Free(s, offT); if (f != 0) off = Mathf.MoveTowards(off, f, dt * Mathf.Min(.7f, v * .5f)); Put(dt, v); return; }
        float goal = -side * 6.35f; if (Mathf.Abs(off) > 5 && Mathf.Sign(off) == side) { float v = Pace(speed, Way(-side), dt); if (v < .3f) Turn(Way(-side), dt); if (Mathf.Abs(off) > 5.02f) { off = Mathf.MoveTowards(off, side * 5.0f, dt * v); if (Mathf.Abs(off) > 5.05f) { Put(dt, v); return; } } pace = 0; timer -= dt; girl.speed = 0; Vector3 d; Town.At(s, out d); Turn(Vector3.Cross(Vector3.up, d) * -side, dt); if (timer > 0) return; timer = .5f; if (!Clear()) { if ((jumpT += .5f) > 25) { jumpT = 0; Resume(); } return; } jumpT = 0; off = side * 4.99f; }
        // a car stands on the crossing: walk round it, never through it
        if (Car_(s, Mathf.MoveTowards(off, goal, .55f)))
        {
            if (dodge == 0) { dodge = 1; for (float k = .5f; k < 9; k += .5f) { if (!Car_(s + k, Mathf.MoveTowards(off, goal, .55f))) break; if (!Car_(s - k, Mathf.MoveTowards(off, goal, .55f))) { dodge = -1; break; } } }
            var side2 = Way(0) * (dir * dodge); if (Car_(s + dodge * .45f, off)) { pace = 0; girl.speed = 0; if ((stand += dt) > 3) { stand = 0; dodge = -dodge; } return; } float v = Pace(speed, side2, dt); if (v < .3f) Turn(side2, dt); s = Mathf.Repeat(s + dodge * v * dt, Town.PathLength); Put(dt, v); return;
        }
        dodge = 0; { float v = Pace(speed * 1.12f, Way(-side), dt); if (v < .3f) Turn(Way(-side), dt); off = Mathf.MoveTowards(off, goal, dt * v); Put(dt, v); } if (Mathf.Abs(off - goal) < .05f) { side = -side; offT = off; st = S.Walk; think = Random.Range(8f, 20f); dir = Random.value < .5f ? 1 : -1; }
    }
    /// Test: the closest walker crosses the road at s now.
    public static Pedestrian TestCross(float at) { if (blocked == null) Survey(); foreach (var p in all) { if (!p.away) continue; if (!p.Enter(at + 3, Vector3.up * 500)) continue; p.s = at; p.crossTo = at; p.off = p.side * 5.6f; p.offT = p.off; p.st = S.Cross; p.timer = 0; p.jumpT = 0; return p; } return null; } public bool InsideCar { get { return st == S.Cross && Car_(s, off); } } public string Trace { get { return "[" + s.ToString("F1") + "/" + off.ToString("F1") + " d" + dodge + " p" + pace.ToString("F1") + (Car_(s, Mathf.MoveTowards(off, -side * 6.35f, .55f)) ? " car" : "") + "]"; } } public string Say_ { get { return st + " s" + s.ToString("F1") + " off" + off.ToString("F1") + " " + girl.displayName; } } public bool Crossing_ { get { return st == S.Cross; } } public float Off { get { return off; } } public void TestEnd() { Leave(); }
    int dodge; float stand; static readonly Collider[] hit2 = new Collider[12];
    /// Is there a vehicle at this place of the road?
    static bool Car_(float at, float o) { var p = Town.Beside(at, o); int k = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .45f, p + Vector3.up * 1.3f, .3f, hit2, ~((1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) { var r = hit2[i].attachedRigidbody; if (r && r.mass >= 100) return true; } return false; }
    void Put(float dt, float v) { float a = Mathf.Abs(off), y = a > 4.9f ? Mathf.Max(0, Ground(s, off)) : 0; var to = Town.Beside(s, off, 0); to.y = Mathf.MoveTowards(transform.position.y, y, dt * 1.2f); var mv = to - transform.position; mv.y = 0; transform.position = to; if (mv.sqrMagnitude > 1e-8f) Turn(mv, dt); girl.speed = v; }
    bool Clear() { Vector3 d; var c = Town.At(s, out d); int k = Physics.OverlapBoxNonAlloc(c + Vector3.up, new Vector3(4.4f, 1, 20), hit, Quaternion.LookRotation(d), ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) { var r = hit[i].attachedRigidbody; if (!r || r.mass < 100) continue; var v = Vel(r); if (v.sqrMagnitude > 1 && Vector3.Dot(v, c - r.position) > 0) return false; } return true; }
    static readonly Dictionary<Rigidbody, KeyValuePair<float, Vector3>> last = new Dictionary<Rigidbody, KeyValuePair<float, Vector3>>(); static readonly Dictionary<Rigidbody, Vector3> vel = new Dictionary<Rigidbody, Vector3>();
    static Vector3 Vel(Rigidbody r) { if (!r.isKinematic) return r.linearVelocity; KeyValuePair<float, Vector3> o; Vector3 v; if (last.TryGetValue(r, out o)) { float d = Time.time - o.Key; if (d < .05f) return vel.TryGetValue(r, out v) ? v : Vector3.zero; if (d < .8f) { v = (r.position - o.Value) / d; vel[r] = v; last[r] = new KeyValuePair<float, Vector3>(Time.time, r.position); return v; } } last[r] = new KeyValuePair<float, Vector3>(Time.time, r.position); vel[r] = Vector3.zero; return Vector3.zero; }
    void Danger(Vector3 pos)
    {
        int k = Physics.OverlapSphereNonAlloc(pos + Vector3.up * .7f, 11, hit, ~((1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore); float near = 99; Rigidbody bad = null; Vector3 bv = Vector3.zero;
        for (int i = 0; i < k; i++)
        {
            var r = hit[i].attachedRigidbody; if (!r || r.mass < 100) continue; var v = Vel(r); v.y = 0; float sp = v.magnitude; if (sp < 2.2f) continue; Vector3 d = pos - r.position; d.y = 0; float along = Vector3.Dot(d, v / sp), t = (along - 2.1f) / sp, lat = (d - v / sp * along).magnitude; if (along < -1.5f || t > .85f || lat > 1.45f) continue; if (t < near) { near = t; bad = r; bv = v; }
        }
        if (!bad) return; Vector3 n0 = bv.normalized, rel = pos - bad.position; rel.y = 0; Vector3 sidev = rel - n0 * Vector3.Dot(rel, n0); if (sidev.sqrMagnitude < .02f) sidev = Vector3.Cross(Vector3.up, n0); sidev.Normalize(); Vector3 dd; var c = Town.At(Town.Nearest(pos), out dd); var o = pos - c; o.y = 0; if (Vector3.Dot(sidev, o) < 0 && (pos - bad.position).magnitude > 3 && Mathf.Abs(Vector3.Dot(sidev, o.normalized)) > .5f && o.magnitude > 5.5f) sidev = o.normalized; Vector3 to = pos + sidev * 1.9f + n0 * .25f; RaycastHit h; if (Physics.SphereCast(pos + Vector3.up * .9f, .22f, (to - pos).normalized, out h, 1.9f, 1, QueryTriggerInteraction.Ignore)) { var alt = pos - sidev * 1.9f; if (!Physics.SphereCast(pos + Vector3.up * .9f, .22f, (alt - pos).normalized, out h, 1.9f, 1, QueryTriggerInteraction.Ignore)) to = alt; }
        if (Physics.Raycast(to + Vector3.up * 1.4f, Vector3.down, out h, 3, ~((1 << 2) | (1 << 9) | (1 << 10) | (1 << 11)), QueryTriggerInteraction.Ignore)) to.y = h.point.y; else to.y = pos.y;
        if (mate) { mate.mate = null; mate = null; } CancelInvoke(); cap.isTrigger = true; jumpA = pos; jumpB = to; jumpT = 0; st = S.Jump; pace = 0; girl.speed = 0; girl.seated = false; girl.pose = Pose.Shock; girl.Emote("Surprised", 1.2f); Voice.React(girl.id, "surprised", girl, 1, 3); look = bad.position - to; Sfx.At("pop", pos, .35f, .8f); var pl = Game.I.player; if ((pl.transform.position - bad.position).sqrMagnitude < 9 && pl.Driving && Time.time > shout) { shout = Time.time + 5; Game.I.Speak(girl.displayName, Mad[Random.Range(0, Mad.Length)], Girl.Portrait(girl.id)); girl.Talk(2); }
    }
    public static string Report() { int bl = 0; if (blocked != null) foreach (var b in blocked) if (b < 0) bl++; var t = "[peds] seats " + seats.Count + " want " + want + " blocked " + bl + "/" + (blocked == null ? 0 : blocked.Length); foreach (var p in all) if (!p.away) t += "\n" + p.girl.displayName + " " + p.st + " " + p.transform.position.ToString("F1") + " s" + p.s.ToString("F0") + " side" + p.side; return t; }
    /// Test helper: bring everybody close to a place.
    public static void Gather(Vector3 c) { if (blocked == null) Survey(); float me = Town.Nearest(c); int i = 0; foreach (var p in all) { if (!p.away) p.Leave(); p.away = true; for (int k = 0; k < 6; k++) if (p.Enter(me + (i % 2 == 0 ? 1 : -1) * (4 + i * 1.6f) + k, c)) break; i++; } }
    public static void Empty() { Limit = 0; foreach (var p in all) if (!p.away) p.Leave(); }
    static float shout;
    static readonly string[] Mad = { "Ô! A calçada é minha, a rua é sua!", "Tirou carta onde, no bingo?!", "Ai, meu coração! Em jejum, Hana!", "Ô, Senninha! Aqui tem gente a pé!", "Meu pastel! Quase foi o pastel!", "O pedal do meio! O do MEIO!", "Vai tirar o pai da forca, é?", "Anotei a placa! Quer dizer, metade dela.", "Cris! CRIS! ...Nunca tá quando precisa." };

    void Greet(Player p)
    {
        if (st == S.Jump) return; if (mate) { mate.mate = null; mate.timer = .5f; mate = null; } st = S.Talk; timer = 4.2f; bool rain = Weather.Rain > .25f; float h = Game.I.hour; string line; if (umbrella) girl.pose = Pose.Umbrella; else girl.pose = Pose.Wave; CancelInvoke(); Invoke("Down", 1.5f);
        float r = Random.value; if (rain && r < .4f) line = Pick(Rain); else if ((h > 19 || h < 5.5f) && r < .4f) line = Pick(Night); else if (h < 10.5f && r < .25f) line = Pick(Morning); else if (r < .72f && mine.Length > 0) line = Pick(mine); else line = Pick(Any); girl.Emote(Random.value < .6f ? "Fun" : "Joy", 3); girl.Say(line); Voice.Play(girl.id, Random.value < .5f ? "hi1" : "hi2", girl, .9f); StoryBus.Fire("ped_talk:" + girl.id, 1);
    }
    void Down() { if (st == S.Talk && girl.pose == Pose.Wave) girl.pose = Pose.Idle; }
    static string Pick(string[] a) { return a[Random.Range(0, a.Length)]; }
    static readonly string[] Morning = { "Dia, Hana! Se tiver café sobrando, eu aceito.", "Saiu fornada na Yuki! Corre que eu já peguei duas!", "Dia! Hoje eu acordei antes do galo. Ele ficou ofendido." };
    static readonly string[] Night = { "Boa noite! Eu não vou no cassino. De novo. Hoje.", "Com essa hora e essa graxa? Banho e cama!", "De noite, com esse neon, até o buraco da rua fica bonito.", "Boa noite! Se ouvir um violão, sou eu. Desculpa desde já." };
    static readonly string[] Rain = { "Lavei a calçada de manhã. São Pedro viu e riu.", "Chuva de verão é assim: dura até a gente achar o guarda-chuva.", "Meu guarda-chuva abriu! Na chuva! Anota a data!" };
    static readonly string[] Any = { "Hana! E o Gol do velho, já saiu do lugar?", "Meu carro não faz barulho. Meu rádio é que não deixa.", "Meu carro faz téc-téc. Quanto custa um téc?", "Calor desses, meu banco vira chapa de lanche.", "Pedi um parafuso pra Akemi. Ela perguntou o passo. Saí correndo.", "Você viu o Caramelo? Ele me deve um chinelo.", "Calendário da sua oficina ainda tá em março, sabia?", "Gasolina subiu. Meu carro agora é enfeite de garagem.", "Se eu ganhar no cassino, compro um Opala. Se perder, compro um pastel.", "Tô procurando vaga faz vinte minutos. E eu tô a pé!", "Minha sogra disse que a luz do óleo é decoração.", "A sua oficina tá um brinco! Seu avô ia reclamar, de tão feliz." };
    static string[] Lines(string id)
    {
        switch (id)
        {
            case "ped01": return new[] { "Só um minutinho! Reunião às nove, ônibus às nove...", "Só um minutinho: se perguntarem, eu tô em reunião.", "Só um minutinho atrás do poste. Aquele carro é do meu chefe." };
            case "ped02": return new[] { "Tenho prova de física. Torque é força vezes braço, né? Me salva!", "Tipo, minha mochila pesa mais que um cabeçote.", "Tipo, quando eu crescer quero um Gol quadrado. Pera." };
            case "ped03": return new[] { "Ô minha filha, você tá comendo direito? Tá magrinha!", "Ô minha filha, mamão na Lara! Solta o intestino e o bolso!", "Ô minha filha, troquei pneu em 1982. De salto!" };
            case "ped04": return new[] { "Cinco... quilômetros... só falta... o resto!", "Uf... correr... é de graça... uf... joelho não...", "Uf... terceira volta... ou primeira... muito longa..." };
            case "ped05": return new[] { "A praia é logo ali e eu aqui, de sapato.", "Aí, ó: num Fusca cabem duas pranchas. Se tiver fé.", "Relaxa! Parafuso enferrujado passa anos parado e ninguém cobra dele." };
            case "ped06": return new[] { "No meu tempo, seu avô consertava rádio com durepox. E pegava.", "No meu tempo carburador se regulava de ouvido!", "No meu tempo dominó era às quatro. Ainda é. Não conta pra Neide." };
            case "ped07": return new[] { "Já desligou e ligou? Então abre um chamado.", "Eu trabalho com suporte. Chego em casa e o carro também quer abrir um chamado.", "Hoje é sexta? Se não for, eu já respondi e-mail errado." };
            case "ped08": return new[] { "Postura, Hana! Agacha com o joelho, não com as costas!", "Vai trocar pneu? Três séries de cada lado!", "Bora, água! Você e o radiador, juntos!" };
            case "ped09": return new[] { "Seu motor tá em 6/8. Isso aí é samba-rock puro!", "Hoje tem som no Bar do Zé. Traz a chave de roda que vira agogô.", "Tava compondo uma: 'Meu amor é flex'." };
            case "ped10": return new[] { "Doze horas de plantão. Se eu dormir em pé, anota o horário.", "Mão cortada? Lava com sabão e para de teimosia!", "Batimento do seu motor tá 900 por minuto. Pra motor, tá ótimo." };
            case "ped11": return new[] { "Pinto o cabelo com a mesma cor do líquido de arrefecimento.", "Que ronco, mano! Furo artístico!", "Punk não morreu, só trocou a correia dentada." };
            case "ped12": return new[] { "As crianças tão com a avó. Escuta... silêncio. Que maravilha.", "Eu ia arrumar o carro eu mesmo. Aí sobraram seis parafusos.", "Churrasco domingo! Traz gelo, carne e criança que não seja minha." };
        }
        return new string[0];
    }
}
/// Entry point called by Boot.
public static class Pedestrians { public static int Limit { get { return Pedestrian.Limit; } set { Pedestrian.Limit = value; } } public static void Build(Transform root) { Pedestrian.Build(root); } }
