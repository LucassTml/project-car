using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A customer's car coming down the main street, turning into the bay and people getting out; and the way back.
/// Nothing here is saved: until the car stands in the bay the job counts as "on its way", so loading simply plays it again.
public class Arrival : MonoBehaviour
{
    public Car car; Job job; GameObject body; Girl girl; readonly List<GameObject> extras = new List<GameObject>(); Mover mv; bool far; Dictionary<PartItem, float> conds; Vector4 fluids;
    static int dir; static float s0;   // lane of the main street that passes the bay on the shop's side
    static Vector3 Lane(float s) { return Town.Beside(s, 2.25f * dir); }

    // ---------------- way in: street, turn, bay
    static List<Vector3> PathIn(float run, out float turn)
    {
        Vector3 d; s0 = Town.Nearest(new Vector3(Jobs.BayPos.x, 0, 0)); Town.At(s0, out d); dir = d.x < 0 ? 1 : -1; var l = new List<Vector3>(); for (float a = run; a > 7.6f; a -= 1.5f) l.Add(Ground(Lane(s0 - dir * a))); var p0 = Lane(s0 - dir * 7.5f); turn = Length(l) - 1; var p3 = new Vector3(Jobs.BayPos.x, 0, 9.4f); Vector3 p1 = Vector3.Lerp(p0, new Vector3(p3.x, 0, p0.z), .62f), p2 = new Vector3(p3.x, 0, Mathf.Lerp(p3.z, p0.z, .62f));
        for (int i = 0; i <= 14; i++) { float t = i / 14f, u = 1 - t; l.Add(Ground(u * u * u * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * p3)); } for (float z = 10.4f; z < 19; z += 1) l.Add(new Vector3(p3.x, 0, z)); return l;
    }
    static readonly RaycastHit[] gh = new RaycastHit[12];
    static Vector3 Ground(Vector3 p) { int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, gh, 2, 1, QueryTriggerInteraction.Ignore); float y = 0; for (int i = 0; i < n; i++) if (!gh[i].rigidbody && gh[i].normal.y > .8f && gh[i].point.y < .3f) y = Mathf.Max(y, gh[i].point.y); p.y = Mathf.Min(y, .2f); return p; }
    static float Length(List<Vector3> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += Vector3.Distance(l[i - 1], l[i]); return s; }
    static float UOf(List<Vector3> l, Vector3 p) { float best = 1e9f, r = 0, s = 0; for (int i = 1; i < l.Count; i++) { Vector3 a = l[i - 1], b = l[i] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, b) / Mathf.Max(1e-5f, b.sqrMagnitude)), q = new Vector2(a.x + b.x * t - p.x, a.z + b.z * t - p.z).sqrMagnitude; if (q < best) { best = q; r = s + b.magnitude * t; } s += b.magnitude; } return r; }

    public static Arrival In(Job j)
    {
        var a = new GameObject("Arrival").AddComponent<Arrival>(); a.job = j; a.car = Jobs.I.Build(j); a.StartCoroutine(a.ComeIn()); return a;
    }
    public static Arrival Out(Car c, GameObject who, Job j, bool dead) { var a = new GameObject("Departure").AddComponent<Arrival>(); a.job = j; a.car = c; a.body = who; a.girl = who ? who.GetComponentInChildren<Girl>() : null; if (who) { var w = who.GetComponent<Waiter>(); if (w) Destroy(w); foreach (var s in who.GetComponents<Simple>()) Destroy(s); } a.StartCoroutine(a.GoOut(dead)); return a; }
    public void Kill() { foreach (var e in extras) if (e) Destroy(e); if (body) { Npc.Away(job.girl, false); Destroy(body); } if (car && car != Jobs.I.car) Scrap(car); Destroy(gameObject); }
    static void Scrap(Car c) { if (c.motor) Destroy(c.motor.gameObject); Destroy(c.gameObject); }

    bool Dead { get { return !car.motor || car.motor.seized || !car.AllWheels || car.motor.slots.Any(s => !s.part) || !car.Has("battery") || job.tow || job.faults.Any(f => { var x = Faults.Get(f); return x != null && x.dead; }); } }
    void Remember() { conds = new Dictionary<PartItem, float>(); foreach (var a in new Assembly[] { car.motor, car }) if (a) foreach (var s in a.slots) if (s.part) conds[s.part] = s.part.cond; var m = car.motor; fluids = new Vector4(m.oil, m.coolant, car.fuel, car.charge); }
    void Restore() { foreach (var k in conds) if (k.Key) k.Key.cond = k.Value; var m = car.motor; m.oil = fluids.x; m.coolant = fluids.y; car.fuel = fluids.z; car.charge = fluids.w; m.onFire = false; m.seized = false; m.temp = Mathf.Min(m.temp, 88); }
    void EngineOn(bool on) { car.ignitionOn = on; var m = car.motor; if (!m) return; if (on) { m.running = true; m.rpm = 1300; } }

    IEnumerator ComeIn()
    {
        Remember(); bool moto = car.def.kind == Kind.Moto, dead = Dead, truck = dead && !moto && job.colorH > .35f; float turn; var path = PathIn(truck ? 95 : dead ? 26 : 105, out turn); float end = UOf(path, Jobs.BayPos);
        body = Jobs.MakeBody(job, Vector3.zero, 0); girl = body.GetComponentInChildren<Girl>(); body.GetComponent<Collider>().enabled = false; bool walking = dead && moto; if (!walking) Seat(true);
        mv = car.gameObject.AddComponent<Mover>(); mv.Begin(car, path, car.def.wb / 2 + (truck ? 12 : 2), end, 1); mv.turn = turn; car.lights = Game.I.hour > 17.7f || Game.I.hour < 6; yield return null;
        if (truck)
        {
            var tw = Tow(); var tm = tw.gameObject.AddComponent<Mover>(); float gap = tw.def.len / 2 + car.def.len / 2 + 1.5f; var tp = new List<Vector3>(); for (float x = 95; x > -130; x -= 2) tp.Add(Ground(Lane(s0 - dir * x))); tm.Begin(tw, tp, mv.u + gap, 1e9f, 1); tm.end = Length(tp) - 6; tm.cruise = 6.5f; tm.stopAt = turn - 1 + gap; var rope = Kit.Cyl(null, Vector3.zero, .025f, 1, Kit.Mat(Kit.Hex("e0b13a"), .2f)); rope.transform.SetParent(null); extras.Add(rope);
            mv.slave = tm; mv.gap = gap; while (!far && !tm.Waiting) { Vector3 p = car.transform.position + car.transform.forward * car.def.len * .5f + Vector3.up * .4f, q = tw.transform.position - tw.transform.forward * tw.def.len * .5f + Vector3.up * .45f; rope.transform.position = (p + q) / 2; rope.transform.up = (q - p).normalized; rope.transform.localScale = new Vector3(rope.transform.localScale.x, (q - p).magnitude, rope.transform.localScale.z); Far(); yield return null; }
            Destroy(rope); mv.slave = null; mv.hold = true; if (!far) { Game.I.Say("Seu Tião soltou o carro do reboque.", UI.Yellow); yield return new WaitForSeconds(1.2f); } if (tw) { tm.stopAt = 1e9f; StartCoroutine(Vanish(tw)); } mv.hold = false; dead = true;
        }
        if (!dead) { car.ignitionOn = true; yield return new WaitForSeconds(.3f); EngineOn(true); } else { mv.cruise = 1.25f; if (!walking) Pushers(); else { body.transform.SetParent(car.transform, false); body.transform.localPosition = new Vector3(-.62f, 0, .1f); } }
        float sput = 0; while (!far && !mv.Done)
        {
            foreach (var e in extras) if (e) { var g = e.GetComponentInChildren<Girl>(); if (g) g.speed = mv.v; } if (walking && girl) girl.speed = mv.v; if (!dead) { var m = car.motor; if (!m.running && m.FirePower > .05f) { m.running = true; } if (m.running) m.rpm = Mathf.Lerp(m.rpm, 850 + Mathf.Repeat(mv.v, 5.2f) * 420, Time.deltaTime * 4); sput += Time.deltaTime; }
            mv.blink = mv.u > turn - 32 ? 1 : 0; Far(); yield return null;
        }
        mv.blink = 0; Restore(); car.Place(Jobs.BayPos, 0); mv.Straight(); Destroy(mv); car.ignitionOn = false; car.motor.running = false; car.motor.rpm = 0; car.lights = false; foreach (var e in extras.ToList()) if (e) { extras.Remove(e); if (far) Destroy(e); else { e.transform.SetParent(null, true); var gg = e; Walker.Go(gg, new[] { new Vector3(gg.transform.position.x, 0, 9), new Vector3(1.2f, 0, 6), new Vector3(-24, 0, 6.2f) }, 1.4f, () => Destroy(gg)); } }
        if (!far && !walking) { yield return new WaitForSeconds(.5f); yield return Step(true); } var j = Jobs.I; if (!body) yield break; body.transform.SetParent(null, true); body.GetComponent<Collider>().enabled = true; if (girl) { girl.pose = Pose.Idle; girl.transform.localPosition = Vector3.zero; girl.transform.localRotation = Quaternion.identity; }
        j.Adopt(body); var who = body; body = null; if (far) { who.transform.SetPositionAndRotation(Jobs.Counter, Quaternion.Euler(0, 200, 0)); } else Walker.Go(who, ToCounter(who.transform.position), 1.3f, () => who.transform.rotation = Quaternion.Euler(0, 200, 0)); j.Arrived(this); Destroy(gameObject);
    }
    static List<Vector3> ToCounter(Vector3 p) { return new List<Vector3> { new Vector3(p.x, 0, 11.3f), new Vector3(2.6f, 0, 10.9f), new Vector3(4.3f, 0, 10.1f), Jobs.Counter }; }
    void Far() { if (Vector3.Distance(Game.I.player.transform.position, Jobs.BayPos) > 130) far = true; }
    Vector3 Outside { get { return new Vector3(-car.def.wid / 2 - .32f, 0, car.SeatPos(0).z + .15f); } }
    void Seat(bool inside) { body.transform.SetParent(car.transform, false); body.transform.localPosition = car.SeatPos(0) + new Vector3(0, -.02f, 0); body.transform.localRotation = Quaternion.identity; if (girl) { girl.pose = car.def.kind == Kind.Moto ? Pose.Ride : Pose.Drive; girl.speed = 0; } }
    /// Getting out (or in) through the driver's door.
    IEnumerator Step(bool outwards)
    {
        car.Door(-1, true); yield return new WaitForSeconds(.45f); Vector3 a = car.SeatPos(0) + new Vector3(0, -.02f, 0), b = Outside; if (!outwards) { body.transform.SetParent(car.transform, true); } bool bike = car.def.kind == Kind.Moto; if (girl && !bike) girl.pose = Pose.GetOut; float gy = car.transform.InverseTransformPoint(new Vector3(0, 0, 0)).y; b.y = Mathf.Clamp(gy, -.3f, .3f); var ra = Quaternion.identity; var rb = Quaternion.Euler(0, -80, 0);
        for (float t = 0; t < 1; t += Time.deltaTime / .95f) { float k = Mathf.SmoothStep(0, 1, outwards ? t : 1 - t); if (girl) { if (k > .72f) girl.pose = Pose.Idle; else if (k < .22f) girl.pose = bike ? Pose.Ride : Pose.Drive; else if (!bike) girl.pose = Pose.GetOut; } body.transform.localPosition = Vector3.Lerp(a, b, k) - Vector3.up * (bike ? 0 : Mathf.Sin(k * Mathf.PI) * .05f); body.transform.localRotation = Quaternion.Slerp(ra, rb, Mathf.Clamp01(k * 1.7f)); yield return null; } body.transform.localPosition = outwards ? b : a; body.transform.localRotation = outwards ? rb : ra; yield return new WaitForSeconds(.25f); car.Door(-1, false);
    }
    void Pushers()
    {
        for (int i = 0; i < 2; i++) { string id = i == 0 && Resources.Load<GameObject>("Girls/tiao") ? "tiao" : Resources.Load<GameObject>("Girls/ped0" + (3 + i)) ? "ped0" + (3 + i) : i == 0 ? "bia" : "duda"; if (id == job.girl) id = "rafa"; var g = Kit.Node(car.transform, new Vector3(i == 0 ? -.42f : .42f, 0, -car.def.len / 2 - .42f), "pusher"); Girl.Spawn(id, g.transform, Vector3.zero, 0, Pose.Carry); extras.Add(g); }
    }
    /// Seu Tião's Kombi (or whatever van there is) pulling with a rope and a lot of patience.
    Car Tow()
    {
        var d = PartDB.Cars.Find(c => c.id.Contains("guincho")) ?? PartDB.Cars.Find(c => c.body == "pickup") ?? PartDB.Cars.Find(c => c.id == "kombi") ?? PartDB.Cars.Find(c => c.kind == Kind.Van) ?? PartDB.Cars[0]; var t = Car.Create(d, new Vector3(0, -30, 0), 0, Kit.Hex("e8a820")); t.Complete(.8f); t.ignitionOn = true; t.motor.running = true; t.motor.rpm = 1500; extras.Add(t.gameObject); foreach (var s in new[] { -1f, 1f }) Kit.Text(t.transform, new Vector3(s * (d.wid / 2 + .015f), .82f, -.3f), "GUINCHO DO TIÃO", .17f, Kit.Hex("8a1f1f"), new Vector3(0, -s * 90, 0));
        Kit.Ball(t.transform, new Vector3(0, d.hgt + .05f, .3f), new Vector3(.26f, .16f, .2f), Kit.Glow(Kit.Hex("ff9a20"), 2.4f)); if (Resources.Load<GameObject>("Girls/tiao")) { var g = Girl.Spawn("tiao", t.transform, t.SeatPos(0), 0, Pose.Drive); } return t;
    }
    IEnumerator Vanish(Car t) { extras.Remove(t.gameObject); float x = 0; while (t && x < 22) { x += Time.deltaTime; yield return null; } if (t) Scrap(t); }
    void OnDestroy() { foreach (var e in extras) if (e) { var c = e.GetComponent<Car>(); if (c) Scrap(c); else Destroy(e); } }

    // ---------------- way out
    IEnumerator GoOut(bool dead)
    {
        float turn; var path = PathIn(30, out turn); float start = UOf(path, car.transform.position); bool inShop = car.transform.position.z > 7.5f; dead |= !car.motor || !car.motor.Has("starter") || car.motor.seized;
        if (girl) { if (girl.pose == Pose.Sit) { body.transform.position += body.transform.forward * .4f; } girl.pose = Pose.Idle; } body.GetComponent<Collider>().enabled = false;
        var door = car.transform.TransformPoint(Outside); door.y = body.transform.position.y; bool there = false; var way = new List<Vector3>(); if (inShop) { way.Add(new Vector3(4.3f, 0, 10.1f)); way.Add(new Vector3(2.6f, 0, 10.9f)); way.Add(new Vector3(door.x, 0, 11.2f)); } way.Add(door); Walker.Go(body, way, 1.45f, () => there = true); float w = 0; while (!there && w < 16) { w += Time.deltaTime; Far(); if (far) break; yield return null; }
        if (!far && girl) { var pd = Game.I.player.transform.position - body.transform.position; pd.y = 0; if (pd.sqrMagnitude > .1f) body.transform.rotation = Quaternion.LookRotation(pd); girl.pose = Pose.Wave; Voice.Play(job.girl, "bye1", girl); yield return new WaitForSeconds(1.5f); }
        car.hoodOpen = false; if (!far) yield return Step(false); Seat(true); if (!dead) { Sfx.At("crank", car.transform.position, .6f); car.ignitionOn = true; yield return new WaitForSeconds(.7f); EngineOn(true); } else Pushers(); mv = car.gameObject.AddComponent<Mover>();
        if (inShop) { mv.Begin(car, path, start, Mathf.Max(6, turn - 5), -1); mv.cruise = dead ? 1.2f : 2.1f; while (!far && !mv.Done) { Rev(); yield return null; } }
        Vector3 d; s0 = Town.Nearest(car.transform.position); Town.At(s0, out d); dir = d.x < 0 ? 1 : -1; var lane = new List<Vector3>(); if (!inShop) lane.Add(Ground(car.transform.position)); for (float x = inShop ? -7 : 8; x < 150; x += 2) lane.Add(Ground(Lane(s0 + dir * x))); mv.Begin(car, lane, UOf(lane, car.transform.position), Length(lane) - 4, 1); mv.turn = 1e9f; mv.cruise = dead ? 1.5f : 11; if (!dead) Sfx.At("horn", car.transform.position, .7f, 1.2f);
        float t = 0; while (!far && !mv.Done && t < (dead ? 14 : 40)) { t += Time.deltaTime; Rev(); if (t > 6 && Vector3.Distance(Game.I.player.transform.position, car.transform.position) > 95) break; yield return null; }
        Npc.Away(job.girl, false); body = null; if (car) Scrap(car); Destroy(gameObject);
    }
    void Rev() { Far(); foreach (var e in extras) if (e) { var g = e.GetComponentInChildren<Girl>(); if (g) g.speed = mv.v; } if (car.motor && car.motor.running) car.motor.rpm = Mathf.Lerp(car.motor.rpm, 900 + Mathf.Repeat(mv.v, 5.2f) * 420, Time.deltaTime * 4); }
}

/// Moves a parked (kinematic) car along a path: speed profile, wheels, blinkers, waits for whoever stands in the way.
public class Mover : MonoBehaviour
{
    public float u, v, cruise = 9.5f, turn = 1e9f, end, stopAt = 1e9f, gap; public int blink; public bool hold; public Mover slave; public bool Done { get { return Mathf.Abs(u - end) < .03f; } } public bool Waiting { get { return u >= stopAt - .05f; } }
    Car car; List<Vector3> p; readonly List<float> cum = new List<float>(); int sg; float half, spin, blocked, steer; bool stop; int tick; Vector3 off; float offYaw; static readonly Collider[] hits = new Collider[20]; GameObject[] lamps; float honk;
    public void Begin(Car c, List<Vector3> path, float start, float stopU, int sign) { car = c; p = path; cum.Clear(); cum.Add(0); for (int i = 1; i < p.Count; i++) cum.Add(cum[i - 1] + Vector3.Distance(p[i - 1], p[i])); u = start; end = stopU; sg = sign; half = Mathf.Max(.6f, c.def.wb / 2); v = 0; if (cruise > 4 && sign > 0) v = cruise; blocked = 0; car.rb.isKinematic = true; Vector3 q; Quaternion r; Pose(u, out q, out r); off = c.transform.position - q; offYaw = Mathf.DeltaAngle(r.eulerAngles.y, c.transform.eulerAngles.y); if (off.magnitude > 12) { off = Vector3.zero; offYaw = 0; } if (off.sqrMagnitude > .01f) v = 0; else car.Place(q, r.eulerAngles.y); }
    Vector3 At(float s) { s = Mathf.Clamp(s, 0, cum[cum.Count - 1]); int i = cum.BinarySearch(s); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, p.Count - 1); float k = cum[i] - cum[i - 1]; return Vector3.Lerp(p[i - 1], p[i], k < 1e-4f ? 0 : (s - cum[i - 1]) / k); }
    void Pose(float s, out Vector3 q, out Quaternion r) { Vector3 f = At(s + half), b = At(s - half); q = (f + b) / 2; var d = f - b; r = d.sqrMagnitude > .01f ? Quaternion.LookRotation(d) : car.transform.rotation; }
    void FixedUpdate()
    {
        if (!car || p == null) return; float dt = Time.fixedDeltaTime; if ((++tick & 3) == 0) stop = Blocked();
        if (slave) { u = Mathf.Max(u, slave.u - gap); v = slave.v; }
        else
        {
            float goal = Mathf.Min(end, stopAt), left = sg > 0 ? goal - u : u - end, want = Mathf.Min(cruise, Mathf.Sqrt(2 * 1.6f * Mathf.Max(0, left)) + .12f); if (sg > 0 && turn < 1e8f) want = Mathf.Min(want, u > turn - 1 ? 2.7f : Mathf.Sqrt(2.7f * 2.7f + 2 * 2.4f * (turn - 1 - u))); if (hold || stop) want = 0; if (stop || blocked > 5) { blocked += dt; if ((honk -= dt) < 0 && blocked > 1.5f) { honk = Random.Range(2.5f, 5); Sfx.At("horn", transform.position + Vector3.up, .7f, 1.15f); } } else blocked = Mathf.Max(0, blocked - dt);
            v = Mathf.MoveTowards(v, want, (want < v ? 7 : 2) * dt); if (Mathf.Abs(left) < .02f) { v = 0; if (goal == end) u = end; else u = goal; } else u += sg * Mathf.Min(v * dt, Mathf.Abs(left));
        }
        Vector3 q; Quaternion r; Pose(u, out q, out r); off = Vector3.MoveTowards(off, Vector3.zero, v * dt * .35f); offYaw = Mathf.MoveTowards(offYaw, 0, v * dt * 16); car.rb.MovePosition(q + off); car.rb.MoveRotation(r * Quaternion.Euler(0, offYaw, 0)); var ahead = At(u + half + 1.2f) - At(u + half); steer = Mathf.Lerp(steer, Mathf.Clamp(Vector3.SignedAngle(r * Vector3.forward, ahead, Vector3.up) * 1.5f, -34, 34), dt * 6);
    }
    bool Blocked()
    {
        if (blocked > 5) { if (blocked > 11) blocked = 0; return false; } /* polite for five seconds, then squeezes past: a customer never blocks the street */ float reach = 1.4f + v * v / 9; Vector3 c = At(u + sg * (car.def.len / 2 + reach / 2 + .15f)), d = At(u + sg * (car.def.len / 2 + reach)) - At(u + sg * car.def.len / 2); if (d.sqrMagnitude < .01f) return false; int n = Physics.OverlapBoxNonAlloc(c + Vector3.up * .8f, new Vector3(car.def.wid / 2 + .05f, .6f, reach / 2), hits, Quaternion.LookRotation(d), ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) { var h = hits[i]; if (h.transform.IsChildOf(car.transform)) continue; var rb = h.attachedRigidbody; if (rb == car.rb) continue; if (rb && rb.mass >= 60 && (!slave || rb != slave.car.rb) && !(blocked > 2 && Standing(rb))) return true; if (h.GetComponentInParent<Player>() || h.GetComponentInParent<Dog>()) return true; } return false;
    }
    /// Traffic that already stands still waits for us, not we for it.
    static bool Standing(Rigidbody r) { var t = r.GetComponent<Traffic>(); return t && t.Speed < .2f; }
    void Update()
    {
        if (!car) return; spin += sg * v / car.WheelR * Mathf.Rad2Deg * Time.deltaTime; if (car.body != null && car.body.steering) car.steer = steer / 34;
    }
    void LateUpdate()
    {
        if (!car) return; foreach (var s in car.slots) { if (s.def.fam != "wheel" || !s.part) continue; bool front = s.anchor.localPosition.z > 0; s.part.Vis.rotation = car.transform.rotation * Quaternion.Euler(0, front ? steer : 0, 0) * Quaternion.Euler(spin, 0, 0) * s.anchor.localRotation; }
        if (blink != 0 && lamps == null) { lamps = new GameObject[2]; for (int i = 0; i < 2; i++) lamps[i] = Kit.Ball(car.transform, new Vector3(car.def.wid / 2 - .1f, .62f, (i == 0 ? 1 : -1) * (car.def.len / 2 - .04f)), new Vector3(.1f, .07f, .06f), Kit.Glow(Kit.Hex("ff9a20"), 3)); } if (lamps != null) foreach (var l in lamps) if (l) l.SetActive(blink != 0 && Mathf.Repeat(Time.time, .7f) < .36f);
    }
    public void Straight() { if (lamps != null) foreach (var l in lamps) if (l) Destroy(l); if (car) { car.steer = 0; foreach (var s in car.slots) if (s.def.fam == "wheel" && s.part) s.part.Vis.localRotation = Quaternion.identity; } }
    void OnDestroy() { if (lamps != null) foreach (var l in lamps) if (l) Destroy(l); }
}
