using System;
using System.Collections.Generic;
using UnityEngine;

/// Ambient vehicle driving around the loop on the right-hand side: same bodies as the player's cars, no engine inside.
public class Traffic : MonoBehaviour
{
    float s, len, width, speed, cruise, blocked, honk, lane, laneR, passLeft, passT, wantLane, ghostT, brakeG, blink; Rigidbody around; BoxCollider box; int dir, tick; bool stop, bus, moto; Rigidbody rb; AudioSource snd, road; AudioLowPassFilter low; float wheelR = .3f; CarBody body; Transform lean; readonly List<Transform> wheels = new List<Transform>(); static readonly Collider[] hits = new Collider[24]; static readonly List<Traffic> all = new List<Traffic>(); Collider ahead;
    const float Lane = 2.25f;
    static readonly string[] Fleet = { "uno:e9e4d6:9.5:1", "santana:39424e:9:-1", "kombi:c8543c:7.5:1", "bus:f2c12e:7.5:1", "cg:c0262b:10.5:-1", "fusca:e8d9a0:8:-1", "c20:2f5f8f:8.5:1", "palio:4f7a5a:9.5:-1", "besta:d9d6cc:8:1", "chevette:8a5a3a:8.5:-1", "strada:b9bcc0:9:1" };

    public static void SpawnAll(Transform root)
    {
        Car.Persist(); Radio.Persist(); Cosmetics.Persist(); Dealer.Persist(); Shelf.Persist(); Doc.Persist(); Zap.Persist(); Jobs.Persist(); PcDesk.Persist(); Loans.Persist(); MapPins.Persist(); all.Clear(); int n = Fleet.Length; for (int i = 0; i < n; i++) { var a = Fleet[i].Split(':'); Spawn(root, a[0], a[1], 40 + i * Town.PathLength / n, int.Parse(a[3]), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture)); }
    }
    static void Spawn(Transform root, string id, string col, float s, int dir, float cruise)
    {
        var g = Kit.Node(root, Vector3.zero, "Traffic_" + id); var t = g.AddComponent<Traffic>(); t.bus = id == "bus"; t.s = s; t.dir = dir; t.cruise = cruise; t.tick = all.Count & 3; t.lane = t.laneR = t.wantLane = Lane; all.Add(t); float h;
        if (t.bus) { var b = Kit.Node(g.transform, Vector3.zero, "body").transform; foreach (var w in Shell(b, "bus", Kit.Mat(Kit.Hex(col), .75f, .1f, null, .06f), true)) { w.SetParent(g.transform, true); Town.Merge(w, 0); t.wheels.Add(w); } Town.Merge(b, 0); t.len = 9.6f; t.width = 2.4f; h = 3.1f; t.wheelR = .48f; }
        else
        {
            var d = PartDB.Car(id); t.moto = d.kind == Kind.Moto; t.lean = Kit.Node(g.transform, Vector3.zero, "lean").transform; t.body = new CarBody(d, d.wr); t.body.Build(t.lean, Kit.Hex(col)); t.body.Wear(.12f + (all.Count * 37 % 50) * .01f, all.Count % 3 == 0 ? .15f : 0); t.len = d.len; t.width = t.moto ? .75f : d.wid; h = d.hgt; t.wheelR = d.wr; var m = t.body.model;
            for (int i = 0; i < (t.moto ? 2 : 4); i++) { bool front = t.moto ? i == 0 : i < 2, left = i % 2 == 0; var n = Kit.Node(t.lean, new Vector3(t.moto ? 0 : (left ? -1 : 1) * (d.wid / 2 - .115f), d.wr, (front ? 1 : -1) * d.wb / 2 + d.ax), "roda").transform; string suf = t.moto && !front ? "R" : ""; var turn = new Vector3(0, !t.moto && left ? 180 : 0, 0); var r = new[] { Kit.MeshObj(n, m.Find("wheel" + suf, "trim"), t.body.trim, Vector3.zero, turn).GetComponent<Renderer>() }; var q = m.Find("lodw" + suf, "trim"); if (q) { var f = Kit.MeshObj(n, q, t.body.trim, Vector3.zero, turn).GetComponent<Renderer>(); var lg = n.gameObject.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.028f, r), new LOD(.002f, new[] { f }) }); lg.size = d.wr * 2; } t.wheels.Add(n); }
            if (t.moto) { foreach (var q in new[] { "paint", "trim" }) { var tm = m.Find("tank", q); if (tm) Kit.MeshObj(t.lean, tm, q == "paint" ? t.body.paint : t.body.trim, m.pivot["tank"]); } var bay = Kit.Node(t.lean, new Vector3(0, d.wr - .1f, .02f), "motor").transform; foreach (var f in new[] { "block", "head", "valvecover", "carb", "exmanifold" }) PartShapes.Build(PartDB.Parts[f == "carb" ? "carb.motocarb.gasolina" : f + "." + d.engine], Kit.Node(bay, f == "block" ? new Vector3(0, .12f, 0) : f == "head" ? new Vector3(0, .32f, .04f) : f == "valvecover" ? new Vector3(0, .40f, .045f) : f == "carb" ? new Vector3(0, .33f, -.1f) : new Vector3(.05f, .28f, .13f), f).transform, null, 1); }
            t.def = d; Girl.Premeasure(t.body, d);
        }
        var c = t.box = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, h / 2 + .12f, 0); c.size = new Vector3(t.width, h - .2f, t.len); t.rb = g.AddComponent<Rigidbody>(); t.rb.isKinematic = true; t.rb.interpolation = RigidbodyInterpolation.Interpolate; t.rb.mass = t.moto ? 200 : 1200;
        Vector3 p; Quaternion rq; t.Place(out p, out rq); g.transform.SetPositionAndRotation(p, rq); t.snd = Sfx.Loop("idle", g.transform, Vector3.up, 0, 42); t.road = Sfx.Loop("road", g.transform, Vector3.up * .3f, 0, 42); foreach (var q in new[] { t.snd, t.road }) { q.rolloffMode = AudioRolloffMode.Custom; q.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Sfx.Fall); q.time = UnityEngine.Random.value * q.clip.length; } t.low = t.snd.gameObject.AddComponent<AudioLowPassFilter>(); t.low.cutoffFrequency = 1800; if (!t.bus) { t.snd.clip = EngineTone.Get(PartDB.Engines[PartDB.Car(id).engine], false); t.snd.Play(); } t.snd.pitch = .8f;
    }
    // ---------- people inside: made when you first come near, hidden when far away
    CarDef def; readonly List<Girl> crew = new List<Girl>(); int seated; float crewT; bool crewOn = true; static float nextCrew;
    /// Who sits where, by fleet order: driver first, then passengers. "model:tint". Seats of the bus are in Bus().
    static readonly string[] Crews = { "ped10", "ped12 ped01:2", "ped04:1 ped03", "ped06 ped07 ped05:3 ped02 ped03:2", "duda", "ped03:3", "ped12:3", "ped01 ped08", "ped12:1 ped07:2", "ped06:1 ped03:1", "ped02:2" };
    static readonly Color[] Dyes = { Color.white, new Color(.70f, .86f, 1.05f), new Color(1.05f, .80f, .62f), new Color(.80f, 1.02f, .74f) };
    static readonly Vector3[] BusSeats = { new Vector3(-.62f, 1.12f, 3.66f), /* the rows of seats stand at -3.6, -2.7 ... 1.8 */ new Vector3(-.64f, .98f, .88f), new Vector3(.64f, .98f, .88f), new Vector3(-.64f, .98f, -.92f), new Vector3(.64f, .98f, -2.72f) };
    void People(float dt)
    {
        crewT -= dt; if (crewT > 0 || !Game.I || !Game.I.player || !Game.I.player.cam) return; crewT = .4f; float d = (Game.I.player.cam.transform.position - transform.position).magnitude; bool near = d < 95; var w = Crews[all.IndexOf(this) % Crews.Length].Split(' ');
        if (near && seated < w.Length) { crewT = .05f; if (Time.time >= nextCrew) { nextCrew = Time.time + .12f; float t0 = Time.realtimeSinceStartup; Seat(seated++, w); float ms = (Time.realtimeSinceStartup - t0) * 1000; if (ms > 6) Debug.Log("[slow] seat " + name + " " + ms.ToString("F0") + " ms"); } } if (near != crewOn) { crewOn = near; foreach (var g in crew) if (g) g.gameObject.SetActive(near); }
    }
    void Seat(int i, string[] w)
    {
        var q = w[i].Split(':'); Vector3 at = bus ? BusSeats[i] : body.seat; if (!bus && i > 0) at.x = -at.x; var g = Girl.Spawn(q[0], bus ? transform : lean, at, 0, bus && i > 0 ? Pose.Phone : Pose.Drive); if (!g) return; g.lookAtPlayer = false; g.cheap = true; if (q.Length > 1) g.Tint(Dyes[int.Parse(q[1])]);
        if (bus) { g.seated = i > 0; if (i > 0) { g.transform.localPosition = new Vector3(at.x, .67f, at.z); g.pose = i % 2 == 0 ? Pose.Phone : Pose.Sit; } } else g.Ride(body, lean, def); crew.Add(g);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reg() { foreach (var id in Fleet) { string n = id.Split(':')[0]; SelfTest.Do["ride_" + n] = () => Pose_(n); foreach (var side in new[] { "l", "r", "f", "b", "2", "3" }) { string sd = side; SelfTest.Do["peek" + sd + "_" + n] = () => Peek(n, sd); } }  SelfTest.Do["traffic"] = () => { Debug.Log("[traffic] " + string.Join(" | ", all.ConvertAll(t => t.name.Substring(8) + " s=" + t.s.ToString("F0") + " v=" + t.speed.ToString("F1") + " b=" + t.blocked.ToString("F0")))); float best = 1e9f; Traffic q = null; foreach (var t in all) { float d = Mathf.Abs(Mathf.DeltaAngle(0, t.transform.position.x + 40)) + Mathf.Abs(t.transform.position.z) * 4; if (d < best) { best = d; q = t; } } var p = Game.I.player; if (q) { var e = q.transform.TransformPoint(new Vector3(-3.2f, 0, q.len / 2 + 5.5f)); e.y = .1f; p.Teleport(e, Quaternion.LookRotation(q.transform.position - e).eulerAngles.y); p.SetPitch(4); } }; }
    static void Peek(string n, string sd) { var t = all.Find(x => x.name == "Traffic_" + n); Vector3 s = t.bus ? new Vector3(0, 1.7f, 1f) : t.body.seat + new Vector3(-t.body.seat.x, t.moto ? .4f : .42f, 0); float d = t.bus ? 3.6f : 2.0f; if (sd == "2" || sd == "3") { float q = sd == "2" ? 20 : 34; Photo.Peek(t.transform, s + new Vector3(-q, 1.2f, q * .5f), s, (t.bus ? 260 : 150) / q); return; } Photo.Peek(t.transform, s + (sd == "l" ? new Vector3(-d, .15f, .5f) : sd == "r" ? new Vector3(d, .15f, .5f) : sd == "f" ? new Vector3(0, .15f, t.len / 2 + 1.2f) : new Vector3(.7f, .3f, -t.len / 2 - .6f)), s, t.bus ? 62 : 46); }
    /// Picture helper: holds one vehicle still and looks at it from the side.
    static void Pose_(string n) { foreach (var t in all) { bool on = t.name == "Traffic_" + n; t.held = on; if (!on) continue; var p = Game.I.player; float s = n == "bus" ? 6.4f : 4.4f; var e = t.transform.TransformPoint(new Vector3(-s, 0, t.bus ? 2.6f : 1.6f)); p.Teleport(e, Quaternion.LookRotation(t.transform.TransformPoint(new Vector3(0, 0, t.bus ? 2f : .2f)) - e).eulerAngles.y); p.SetPitch(t.bus ? -4 : 8); } } bool held;
    void OnDestroy() { all.Remove(this); if (body != null) body.Free(); }
    void Place(out Vector3 p, out Quaternion q)
    { float a = len * .36f; Vector3 f = Town.Beside(s + dir * a, lane * dir), r = Town.Beside(s - dir * a, laneR * dir); p = (f + r) / 2; p.y = Bump(); q = Quaternion.LookRotation((f - r).normalized); }
    float Bump() { float y = 0; foreach (float l in Town.Lombadas) foreach (int k in new[] { -1, 1 }) { float d = Mathf.Abs(Mathf.DeltaAngle(0, (l - s - k * len * .33f) / Town.PathLength * 360)) / 360 * Town.PathLength; if (d < 1.8f) y += .05f * Mathf.Pow(Mathf.Cos(d / 1.8f * Mathf.PI / 2), 2); } return y; }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; if (dt <= 0 || held) return; if ((++tick & 3) == 0) stop = ghostT <= 0 && Blocked(lane * dir, Passing ? 1.1f + speed * speed / 11 : 2.2f + speed * speed / 11);
        float want = cruise; foreach (float l in Town.Lombadas) { float a = Mathf.Repeat((l - s) * dir + len / 2 + 2, Town.PathLength); if (a < 14 + len) want = Mathf.Min(want, a < len + 5 ? 2.6f : 4.5f); }
        Vector3 d0, d1; Town.At(s, out d0); Town.At(s + dir * (6 + speed), out d1); float turn = Vector3.SignedAngle(d0, d1, Vector3.up) * dir; bool curve = Vector3.Dot(d0, d1) < .97f; if (curve) want = Mathf.Min(want, bus ? 4 : 5.2f); foreach (var o in all) if (o != this && o.dir == dir) { float gap = Mathf.Repeat((o.s - s) * dir, Town.PathLength) - (o.len + len) / 2; if (gap > 0 && gap < 14) want = Mathf.Min(want, Mathf.Max(0, (gap - 3) * .8f + o.speed * .4f)); }
        // a car coming the other way is going round something: leave it room
        foreach (var o in all) if (o != this && o.dir != dir && o.Passing && !Passing) { float gap = Mathf.Repeat((o.s - s) * dir, Town.PathLength) - (o.len + len) / 2; if (gap > 0 && gap < 34 && blocked < 14) want = Mathf.Min(want, Mathf.Max(0, (gap - 16) * .5f)); }
        Around(dt, curve); if (Passing) want = Mathf.Min(want, Mathf.Abs(lane - wantLane) > .5f ? 2.4f : 4.5f); if (ghostT > 0) { ghostT -= dt; want = Mathf.Min(want, 3.5f); }
        lane = Mathf.MoveTowards(lane, wantLane, dt * Mathf.Min(1.9f, speed * .85f)); laneR = Mathf.Lerp(laneR, lane, 1 - Mathf.Exp(-speed * dt / (len * .55f)));
        if (stop) { want = 0; blocked += dt; if (blocked > 3 && (honk -= dt) < 0) { honk = UnityEngine.Random.Range(3.5f, 8); Sfx.At("horn", transform.position + Vector3.up, .7f, bus ? .7f : moto ? 1.35f : 1); } } else { blocked = Mathf.Max(0, blocked - dt * 2); honk = .5f; }
        float before = speed; speed = Mathf.MoveTowards(speed, want, (want < speed ? 7.5f : 2.2f) * dt); braking = want < before - .3f || speed < .1f; sig = Passing ? (wantLane < lane - .2f ? -1 : wantLane > lane + .2f ? 1 : 0) : curve ? (turn > 0 ? 1 : -1) : 0; s = Mathf.Repeat(s + dir * speed * dt, Town.PathLength); Vector3 p; Quaternion q; Place(out p, out q); rb.MovePosition(p); rb.MoveRotation(q); bend = Mathf.Lerp(bend, curve ? Mathf.Clamp(turn * speed * .045f, -22, 22) : 0, dt * 4);
    }
    bool braking; int sig; float bend;
    bool Passing { get { return passLeft > 0; } }
    /// Will the thing in front stay where it is? Parked or broken cars, loose parts, another driver who waits for ever; people get more patience.
    bool Stays(Collider c)
    {
        var r = c.attachedRigidbody; if (!r) return blocked > 7; var t = r.GetComponent<Traffic>(); if (t) return t.dir != dir && t.speed < .1f && blocked > 8; var k = r.GetComponent<Car>(); if (k && k.driver) return blocked > 7 && Mathf.Abs(k.speed) < .3f; if (r.GetComponent<Pedestrian>()) return blocked > 7; return r.isKinematic || r.linearVelocity.sqrMagnitude < .15f;
    }
    static readonly float[] Ways = { -1.7f, -2.25f, 3.7f, -3.5f };
    /// Something stands in the lane. Wait a moment, go round it where there is room, and never let the whole street stop: with no room the car slips past slowly, or skips ahead when nobody looks.
    void Around(float dt, bool curve)
    {
        if (Passing)
        {
            passLeft -= speed * dt; passT += dt; if (passLeft <= 0) { if (passT < 40 && Blocked(Lane * dir, 5)) passLeft = 3; else EndPass(); } else if (stop && blocked > 6 && ghostT <= 0) ghostT = 5; return;
        }
        if (!stop || !ahead || blocked < 2.5f || curve && blocked < 6 || !Stays(ahead)) return;
        foreach (var o in all) if (o != this && o.Passing && Mathf.Abs(Mathf.DeltaAngle(o.s / Town.PathLength * 360, s / Town.PathLength * 360)) / 360 * Town.PathLength < 45 && blocked < 16) return; // one at a time
        var bad = ahead.attachedRigidbody; float look = blocked < 6 ? 26 : blocked < 10 ? 17 : 11; around = bad; foreach (float w in Ways) if (!(bus && Mathf.Abs(w) > 3) && !Blocked(w * dir, look)) { Go(w, bad); return; } around = null;
        if (blocked > 12 && !Seen()) { for (float k = len + 5; k < 70; k += 3) { float q = s; s = Mathf.Repeat(q + dir * k, Town.PathLength); if (!Blocked(Lane * dir, 5) && !Blocked(Lane * dir, -len - 4)) { blocked = 0; stop = false; Vector3 p; Quaternion r; Place(out p, out r); transform.SetPositionAndRotation(p, r); rb.position = p; rb.rotation = r; return; } s = q; } }
        if (blocked > 18) { Go(Ways[0], bad); ghostT = 7; }
    }
    void Go(float w, Rigidbody bad) { wantLane = w; around = bad; passT = 0; blocked = 0; stop = false; float far = 3; if (bad) { Bounds b = new Bounds(bad.position, Vector3.zero); foreach (var c in bad.GetComponentsInChildren<Collider>()) if (!c.isTrigger) { b.Encapsulate(c.bounds); Physics.IgnoreCollision(box, c, true); } far = Mathf.Max(b.size.x, b.size.z); } passLeft = 2.5f + far + len; passes++; }
    void EndPass() { passLeft = 0; wantLane = Lane; if (around) foreach (var c in around.GetComponentsInChildren<Collider>()) if (!c.isTrigger) Physics.IgnoreCollision(box, c, false); around = null; }
    bool Seen() { var c = Game.I.player.cam; if (!c) return false; var v = transform.position - c.transform.position; return v.magnitude < 35 || v.magnitude < 130 && Vector3.Dot(v.normalized, c.transform.forward) > .35f; }
    public static int passes; public static List<Traffic> All { get { return all; } } public float Speed { get { return speed; } } public float HalfWide { get { return moto ? .28f : width / 2; } } public float HalfLong { get { return len / 2; } } public float S { get { return s; } } public float Waited { get { return blocked; } }
    /// Test helper: put one vehicle at a place of the loop.
    public void Jump(float at) { s = at; lane = laneR = wantLane = Lane; passLeft = blocked = ghostT = speed = 0; Vector3 p; Quaternion r; Place(out p, out r); transform.SetPositionAndRotation(p, r); rb.position = p; rb.rotation = r; } public int Dir { get { return dir; } }
    void Update()
    {
        float dt = Time.deltaTime; People(dt); foreach (var w in wheels) w.Rotate(speed / wheelR * Mathf.Rad2Deg * dt, 0, 0, Space.Self); if (snd) { snd.pitch = Mathf.Lerp(snd.pitch, (bus ? .5f : moto ? .85f : .62f) + speed * .045f, dt * 4); float st = Sfx.Street * Settings.SfxVol, near = Mathf.Clamp01(speed / 9); if (st > .01f != snd.enabled) { snd.enabled = road.enabled = st > .01f; if (snd.enabled) { snd.Play(); road.Play(); } } snd.volume = st * (bus ? .30f : moto ? .24f : .17f) * (.55f + .45f * near); road.volume = st * .22f * near; road.pitch = .7f + near * .5f; } if (body == null) return; if (moto) lean.localRotation = Quaternion.Euler(0, 0, -bend);
        float h = Game.I ? Game.I.hour : 12; bool night = h > 18.1f || h < 5.9f; brakeG = Mathf.MoveTowards(brakeG, braking ? 1.6f : 0, dt * 9); blink = sig != 0 ? blink + dt : 0; float b = sig != 0 && Mathf.Repeat(blink, .72f) < .38f ? 1.3f : 0; int key = (night ? 1 : 0) + (b > 0 ? 2 : 0) + (sig > 0 ? 4 : 0) + (int)(brakeG * 4) * 8; if (key != lampKey) { lampKey = key; body.Lamps(night ? 1 : 0, Mathf.Max(brakeG, night ? .4f : 0), sig > 0 ? b : 0, sig < 0 ? b : 0, 0, 0, 0); }
    }
    int lampKey = -1;
    bool Blocked(float off, float look)
    {
        float c = look > 0 ? s + dir * (len / 2 + look / 2 + .1f) : s; look = Mathf.Abs(look); /* negative: the place itself */ Vector3 d; Town.At(c, out d); int n = Physics.OverlapBoxNonAlloc(Town.Beside(c, off, .9f), new Vector3(width / 2 + .15f, .65f, look / 2), hits, Quaternion.LookRotation(d), ~0, QueryTriggerInteraction.Ignore); ahead = null;
        for (int i = 0; i < n; i++) { var r = hits[i].attachedRigidbody; if (r == rb || r && r == around) continue; if (r) { if (r.mass >= 5 || blocked < 5 && r.mass > 1) { ahead = hits[i]; return true; } } else if (hits[i].GetComponentInParent<Player>() || hits[i].GetComponentInParent<Girl>()) { ahead = hits[i]; return true; } }
        return false;
    }

    // ---------- models: forward is +Z, ground at y=0 ----------
    static void Ex(Transform p, string key, float depth, Material m, float x, params float[] q) { var v = new Vector2[q.Length / 2]; for (int i = 0; i < v.Length; i++) v[i] = new Vector2(q[i * 2], q[i * 2 + 1]); Kit.MeshObj(p, Kit.Extrude("veh" + key, v, depth), m, new Vector3(x, 0, 0), new Vector3(0, -90, 0)); }
    static Material M(string h, float s = .3f, float m = 0) { return Buildings.M(h, s, m); }
    static Transform Wheel(Transform p, float x, float z, float r, float w, List<Transform> l)
    { var n = Kit.Node(p, new Vector3(x, r, z), "roda").transform; var e = new Vector3(0, 0, 90); Kit.Cyl(n, Vector3.zero, r, w, M("18181b", .1f), e, false, 18); Kit.Cyl(n, Vector3.zero, r * .62f, w + .02f, M("b9bdc0", .7f, .7f), e, false, 14); Kit.Cyl(n, Vector3.zero, r * .2f, w + .05f, M("55585c", .5f, .5f), e, false, 8); for (int i = 0; i < 4; i++) Kit.Box(n, Quaternion.Euler(i * 90, 0, 0) * new Vector3(0, r * .42f, 0), new Vector3(w + .035f, r * .16f, r * .16f), M("2a2a2e"), false, new Vector3(i * 90, 0, 0)); l.Add(n); return n; }
    /// Builds a vehicle body under p (kinds: hatch, van, pickup, bus, moto) and returns its wheel pivots.
    public static List<Transform> Shell(Transform p, string kind, Material paint, bool withWheels)
    {
        var l = new List<Transform>(); Material gl = M("1f2a30", .92f, .1f), K = M("1b1b1f", .3f), ch = M("c9ccce", .8f, .8f), red = M("b3161a", .7f), W = M("f4f1e6", .6f); bool wr = !withWheels; Material head = wr ? K : Town.LampMat;
        Action<float, float, float, float, float, float, Material> B = (x0, x1, y0, y1, z0, z1, m) => Buildings.Bx(p, x0, x1, y0, y1, z0, z1, m); Action<float, float, float> Lights = (y, zf, x) => { foreach (int s in new[] { -1, 1 }) { B(s * x - .16f, s * x + .16f, y - .08f, y + .08f, zf - .1f, zf + .015f, head); B(s * x - .19f, s * x + .19f, y - .11f, y + .11f, zf - .12f, zf, ch); } };
        Action<float, float, float> Arches = (x, z, r) => { foreach (int s in new[] { -1, 1 }) Kit.Cyl(p, new Vector3(s * x, r, z), r * 1.24f, .06f, K, new Vector3(0, 0, 90), false, 18); }; Action<float, float, float, float> Four = (x, zf, zr, r) => { foreach (float z in new[] { zf, zr }) { Arches(x + .005f, z, r); if (withWheels) foreach (int s in new[] { -1, 1 }) Wheel(p, s * (x - .05f), z, r, .2f, l); } };
        if (kind == "hatch")
        {
            Ex(p, "h1", 1.6f, paint, 0, -1.9f, .3f, 1.85f, .3f, 1.92f, .6f, 1.78f, .8f, .8f, .95f, -1.86f, .98f); Ex(p, "h2", 1.38f, gl, 0, -1.72f, .95f, .85f, .93f, .15f, 1.4f, -1.4f, 1.4f); Ex(p, "h3", 1.42f, paint, 0, -1.44f, 1.38f, .17f, 1.38f, .1f, 1.44f, -1.38f, 1.44f); foreach (int s in new[] { -1, 1 }) { Ex(p, "h4", .05f, paint, s * .69f, .85f, .93f, .77f, .93f, .07f, 1.4f, .16f, 1.4f); Ex(p, "h5", .05f, paint, s * .69f, -1.78f, .95f, -1.15f, .95f, -1.12f, 1.4f, -1.42f, 1.4f); B(s * .665f, s * .715f, .95f, 1.4f, -.42f, -.32f, paint); B(s * .8f, s * .815f, .3f, .38f, -1.1f, 1, K); B(s * .8f, s * .83f, .76f, .8f, -.3f, -.12f, K); B(s * .72f, s * .9f, .95f, 1.08f, .55f, .66f, K); B(s * .5f, s * .76f, .68f, .86f, -1.9f, -1.86f, red); }
            B(-.8f, .8f, .32f, .5f, 1.86f, 1.98f, K); B(-.8f, .8f, .32f, .5f, -1.97f, -1.86f, K); B(-.32f, .32f, .56f, .7f, 1.82f, 1.915f, K); Lights(.68f, 1.88f, .56f); B(-.2f, .2f, .37f, .47f, 1.97f, 1.995f, W); B(-.2f, .2f, .6f, .7f, -1.915f, -1.88f, W); Four(.78f, 1.2f, -1.2f, .3f);
        }
        else if (kind == "van")
        {
            Ex(p, "v1", 1.68f, paint, 0, -2.1f, .3f, 2.05f, .3f, 2.16f, .6f, 2.13f, 1.08f, -2.12f, 1.08f); Ex(p, "v2", 1.66f, W, 0, -2.12f, 1.08f, 2.13f, 1.08f, 1.88f, 1.72f, 1.6f, 1.93f, -1.9f, 1.93f, -2.1f, 1.75f); B(-.86f, .86f, 1.06f, 1.1f, -2.13f, 2.1f, ch); foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) B(s * .8f, s * .845f, 1.22f, 1.63f, -1.85f + i * .9f, -1.08f + i * .9f, gl); Kit.Box(p, new Vector3(s * .4f, 1.41f, 2.025f), new Vector3(.72f, .5f, .05f), gl, false, new Vector3(-21.5f, 0, 0)); B(s * .84f, s * .855f, .4f, 1.05f, .87f, .89f, K); Kit.Cyl(p, new Vector3(s * .58f, .78f, 2.14f), .13f, .06f, ch, new Vector3(90, 0, 0), false, 16); Kit.Cyl(p, new Vector3(s * .58f, .78f, 2.16f), .11f, .06f, head, new Vector3(90, 0, 0), false, 16); B(s * .6f, s * .78f, .72f, .92f, -2.14f, -2.08f, red); }
            Kit.Box(p, new Vector3(0, 1.45f, -2.1f), new Vector3(1.2f, .38f, .05f), gl, false); Kit.Cyl(p, new Vector3(0, .82f, 2.14f), .17f, .06f, W, new Vector3(90, 0, 0), false, 18); B(-.84f, .84f, .3f, .44f, 2.06f, 2.24f, W); B(-.84f, .84f, .3f, .44f, -2.2f, -2.08f, W); Four(.82f, 1.35f, -1.35f, .31f); if (!wr) { B(-.6f, .6f, 1.93f, 2.0f, -1.5f, 1, K); for (int i = 0; i < 4; i++) B(-.55f, .55f, 2, 2.25f + i % 2 * .12f, -1.4f + i * .55f, -.95f + i * .55f, M(i % 2 == 0 ? "b98a52" : "d9694f")); }
        }
        else if (kind == "pickup")
        {
            Ex(p, "p1", 1.64f, paint, 0, -2.15f, .36f, 2, .36f, 2.07f, .68f, 1.92f, .9f, 1, 1.02f, -2.15f, 1.0f); Ex(p, "p2", 1.42f, gl, 0, -.38f, 1, 1.02f, 1, .42f, 1.47f, -.3f, 1.47f); Ex(p, "p3", 1.46f, paint, 0, -.36f, 1.45f, .44f, 1.45f, .36f, 1.52f, -.3f, 1.52f); foreach (int s in new[] { -1, 1 }) { Ex(p, "p4", .05f, paint, s * .71f, 1.02f, 1, .93f, 1, .34f, 1.47f, .43f, 1.47f); B(s * .69f, s * .735f, 1, 1.47f, -.4f, -.24f, paint); B(s * .82f, s * .74f, 1, 1.12f, -2.15f, -.42f, paint); B(s * .82f, s * .84f, .38f, .48f, -1.2f, 1.1f, K); B(s * .74f, s * .92f, 1.0f, 1.13f, .7f, .8f, K); B(s * .66f, s * .8f, .6f, .9f, -2.17f, -2.13f, red); }
            B(-.74f, .74f, 1.0f, 1.018f, -2.1f, -.42f, K); B(-.82f, .82f, 1, 1.12f, -2.15f, -2.08f, paint); B(-.82f, .82f, .36f, .54f, 2, 2.14f, K); B(-.8f, .8f, .4f, .54f, -2.26f, -2.14f, K); B(-.36f, .36f, .62f, .8f, 1.96f, 2.07f, K); Lights(.74f, 2.05f, .6f); Four(.8f, 1.35f, -1.35f, .31f); if (!wr) for (int i = 0; i < 9; i++) Kit.Ball(p, new Vector3(-.45f + i % 3 * .45f, 1.18f + (i == 4 ? .16f : 0), -1.75f + i / 3 * .48f), new Vector3(.36f, .33f, .46f), M(i % 2 == 0 ? "2f7f3a" : "4f9f3f", .5f), new Vector3(0, i * 40, 0));
        }
        else if (kind == "bus")
        {
            var glass = Kit.Glass(); B(-1.2f, 1.2f, .4f, .55f, -4.75f, 4.7f, paint); B(-1.2f, 1.2f, 2.45f, 2.95f, -4.75f, 4.7f, paint); B(-1.2f, 1.2f, .55f, 1.5f, -4.75f, -4.62f, paint); B(-1.2f, 1.2f, .55f, 1.3f, 4.58f, 4.7f, paint); foreach (int s in new[] { -1, 1 }) { B(s * 1.12f, s * 1.2f, .55f, 1.42f, -4.75f, 4.7f, paint); for (int i = 0; i < 9; i++) B(s * 1.12f, s * 1.2f, 1.42f, 2.45f, i == 0 ? -4.75f : -4.62f + i * 1.13f, i == 8 ? 4.7f : -4.5f + i * 1.13f, paint); }
            B(-1.1f, 1.1f, .55f, .57f, -4.6f, 4.56f, M("4a4e54", .1f)); B(-1.1f, 1.1f, 2.43f, 2.445f, -4.6f, 4.56f, W); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 7; i++) if (!(s > 0 && (i == 6 || i == 4 || i == 3))) { float z = -3.6f + i * .9f; B(s * .28f, s * 1.0f, .95f, 1.09f, z - .22f, z + .2f, M("2f5fae", .2f)); B(s * .28f, s * 1.0f, 1.09f, 1.62f, z - .3f, z - .22f, M("2f5fae", .2f)); B(s * .3f, s * .34f, .57f, .95f, z - .1f, z + .1f, ch); } // the last seat on the left is far enough behind the driver
            B(-.95f, -.3f, .57f, 1.06f, 3.24f, 3.76f, K); B(-.95f, -.3f, 1.06f, 1.72f, 3.16f, 3.24f, K); B(-1.08f, 1.08f, .57f, 1.32f, 4.2f, 4.56f, M("33363c", .25f)); Kit.MeshObj(p, Kit.TorusMesh(.25f, .018f, 20, 8), K, new Vector3(-.62f, 1.66f, 4.06f), new Vector3(-38, 0, 0)); Kit.Pipe(p, new[] { new Vector3(-.62f, 1.65f, 4.07f), new Vector3(-.62f, 1.25f, 4.34f) }, .025f, K, 6); Kit.Pipe(p, new[] { new Vector3(-.2f, 2.3f, -4.4f), new Vector3(-.2f, 2.3f, 3.4f) }, .014f, ch, 6); Kit.Pipe(p, new[] { new Vector3(.95f, 2.3f, -4.4f), new Vector3(.95f, 2.3f, 3.4f) }, .014f, ch, 6);
            B(-1.12f, 1.12f, 2.95f, 3.08f, -4.5f, 4.4f, W); foreach (int s in new[] { -1, 1 }) { B(s * 1.2f, s * 1.215f, .85f, 1.15f, -4.77f, 4.72f, M("2467b5", .6f)); B(s * 1.2f, s * 1.216f, .72f, .82f, -4.775f, 4.725f, W); }  B(-1.215f, 1.215f, .85f, 1.15f, 4.7f, 4.72f, M("2467b5", .6f)); B(-1.215f, 1.215f, .85f, 1.15f, -4.77f, -4.75f, M("2467b5", .6f)); foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 8; i++) B(s * 1.15f, s * 1.16f, 1.42f, 2.45f, -4.5f + i * 1.13f, -3.49f + i * 1.13f, glass); B(s * 1.2f, s * 1.45f, 2.1f, 2.45f, 4.55f, 4.65f, K); B(s * .75f, s * 1.1f, .9f, 1.3f, -4.8f, -4.74f, red); Kit.Text(p, new Vector3(s * 1.24f, 2.7f, 0), "VIAÇÃO KAWAII", .26f, Kit.Hex("b3161a"), new Vector3(0, s * -90, 0)); }
            foreach (float z in new[] { 3.3f, -.4f }) { B(1.21f, 1.235f, .5f, 2.42f, z, z + .95f, K); B(1.22f, 1.245f, .62f, 2.35f, z + .06f, z + .45f, gl); B(1.22f, 1.245f, .62f, 2.35f, z + .5f, z + .89f, gl); } B(-1.1f, 1.1f, 1.3f, 2.45f, 4.66f, 4.67f, Kit.Glass()); B(-.95f, .95f, 2.5f, 2.85f, 4.68f, 4.73f, K); Kit.Text(p, new Vector3(0, 2.67f, 4.75f), "157 VILA KAWAII", .15f, Kit.Hex("ffb52e"), new Vector3(0, 180, 0)); B(-.9f, .9f, 1.6f, 2.4f, -4.79f, -4.74f, gl); B(-1.2f, 1.2f, .36f, .62f, 4.68f, 4.84f, K); B(-1.2f, 1.2f, .36f, .62f, -4.86f, -4.72f, K); Lights(1.0f, 4.75f, .85f); foreach (float z in new[] { 2.5f, -2.7f }) { Arches(1.2f, z, .48f); foreach (int s in new[] { -1, 1 }) Wheel(p, s * 1.13f, z, .48f, .26f, l); }
        }
        else
        {
            foreach (float z in new[] { .68f, -.62f }) { var n = Kit.Node(p, new Vector3(0, .3f, z), "roda").transform; Kit.MeshObj(n, Kit.TorusMesh(.25f, .05f, 18, 8), K, Vector3.zero, new Vector3(0, 0, 90)); Kit.Cyl(n, Vector3.zero, .05f, .12f, ch, new Vector3(0, 0, 90), false, 8); for (int i = 0; i < 3; i++) Kit.Box(n, Vector3.zero, new Vector3(.03f, .48f, .04f), ch, false, new Vector3(i * 60, 0, 0)); l.Add(n); }
            B(-.12f, .12f, .32f, .58f, -.18f, .25f, M("7d8387", .6f, .7f)); Kit.Ball(p, new Vector3(0, .78f, .2f), new Vector3(.27f, .26f, .52f), paint); B(-.13f, .13f, .72f, .8f, -.62f, .02f, K); foreach (int s in new[] { -1, 1 }) { Kit.Pipe(p, new[] { new Vector3(s * .07f, .3f, .68f), new Vector3(s * .08f, .95f, .42f) }, .022f, ch, 6); Kit.Pipe(p, new[] { new Vector3(s * .08f, .3f, -.62f), new Vector3(s * .1f, .72f, -.4f) }, .02f, ch, 6); Kit.Pipe(p, new[] { new Vector3(s * .05f, .98f, .42f), new Vector3(s * .34f, 1.03f, .3f) }, .018f, K, 6);
                Kit.Pipe(p, new[] { new Vector3(s * .11f, .86f, -.22f), new Vector3(s * .19f, .78f, .2f), new Vector3(s * .16f, .36f, .02f) }, .072f, M("2f4a7a"), 8); Kit.Ball(p, new Vector3(s * .16f, .33f, .08f), new Vector3(.1f, .1f, .26f), K); Kit.Pipe(p, new[] { new Vector3(s * .19f, 1.32f, -.12f), new Vector3(s * .29f, 1.1f, .08f), new Vector3(s * .31f, 1.05f, .28f) }, .05f, M("e8447c"), 8); }
            Kit.Ball(p, new Vector3(0, .95f, .55f), new Vector3(.2f, .2f, .16f), head); Kit.Ball(p, new Vector3(0, 1.13f, -.16f), new Vector3(.4f, .62f, .3f), M("e8447c")); Kit.Ball(p, new Vector3(0, 1.58f, -.08f), new Vector3(.3f, .32f, .33f), paint); Kit.Ball(p, new Vector3(0, 1.58f, .02f), new Vector3(.25f, .15f, .26f), gl); B(-.27f, .27f, .84f, 1.36f, -.98f, -.42f, M("d92a2a", .4f)); Kit.Text(p, new Vector3(0, 1.12f, -1.0f), "iFominha", .11f, Color.white); foreach (int s in new[] { -1, 1 }) Kit.Text(p, new Vector3(s * .29f, 1.12f, -.7f), "iFominha", .1f, Color.white, new Vector3(0, s * -90, 0)); B(-.05f, .05f, .66f, .72f, -.86f, -.6f, red);
        }
        return l;
    }
}
