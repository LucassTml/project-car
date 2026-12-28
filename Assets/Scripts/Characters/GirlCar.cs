using System.Collections.Generic;
using UnityEngine;

/// People in and on vehicles. The cabin is measured once per car model with rays against its own mesh (floor, cushion, backrest, roof, pedals, wheel, knob),
/// so hands, feet and knees fit every car. k = 0 sitting, 1 standing beside the door; in between she climbs in or out over the sill.
public partial class Girl
{
    public class Cab { public float floor, wall, cush, roof, back, rim, dash, sill; public Vector3 knob, grip, peg, brake; }
    static readonly Dictionary<string, Cab> cabs = new Dictionary<string, Cab>();
    static float Ray(List<CarModel.Piece> ps, CarModel m, Vector3 o, Vector3 d, float miss)
    {
        float best = 1e9f; foreach (var p in ps)
        {
            var q = o - m.pivot[p.part]; var b = p.mesh.bounds; b.Expand(.01f); if (!b.IntersectRay(new UnityEngine.Ray(q, d))) continue; var v = Verts(p.mesh); var t = Tris(p.mesh);
            for (int i = 0; i < t.Length; i += 3) { Vector3 a = v[t[i]], e1 = v[t[i + 1]] - a, e2 = v[t[i + 2]] - a, h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (det > -1e-9f && det < 1e-9f) continue; float f = 1 / det; Vector3 s = q - a; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue; Vector3 c = Vector3.Cross(s, e1); float w = f * Vector3.Dot(d, c); if (w < 0 || u + w > 1) continue; float x = f * Vector3.Dot(e2, c); if (x > .001f && x < best) best = x; }
        }
        return best > 1e8f ? miss : best;
    }
    static Mesh vm; static Vector3[] vv; static int[] vt; static Vector3[] Verts(Mesh m) { if (vm != m) { vm = m; vv = m.vertices; vt = m.triangles; } return vv; } static int[] Tris(Mesh m) { Verts(m); return vt; }
    /// Measure a car model ahead of time (about 20 ms): the loading screen does it for the traffic, or it would be a stutter in the street.
    public static void Premeasure(CarBody b, CarDef d) { if (b != null && b.model != null) Measure_(b, d); }
    static Cab Measure_(CarBody b, CarDef d)
    {
        Cab c; if (cabs.TryGetValue(d.id, out c)) return c; c = cabs[d.id] = new Cab(); var m = b.model; Vector3 s = b.seat; var st = m.Find("steer", "trim"); Vector3 sp = m.pivot.ContainsKey("steer") ? m.pivot["steer"] : s + new Vector3(0, .56f, .53f);
        if (b.moto)
        {
            // grips = outermost part of the bars, pegs = the lowest thing that sticks out on the left
            c.grip = new Vector3(.31f, .12f, -.08f); if (st) { var v = st.vertices; float mx = 0; foreach (var q in v) mx = Mathf.Max(mx, q.x); Vector3 a = Vector3.zero; int n = 0; foreach (var q in v) if (q.x > mx - .12f) { a += q; n++; } if (n > 0) c.grip = a / n; } c.grip += sp;
            c.peg = new Vector3(.16f, .32f, .0f); var sh = m.Find("shell", "trim"); if (sh) { Vector3 a = Vector3.zero; int n = 0; foreach (var q0 in sh.vertices) { var q = q0 + m.pivot["shell"]; if (q.x < -.15f && q.x > -.34f && q.y < s.y - .28f && q.y > .18f && q.z < s.z + .52f && q.z > s.z - .22f) { a += q; n++; } } if (n > 0) { a /= n; c.peg = new Vector3(Mathf.Clamp(-a.x, .13f, .20f), a.y, a.z); } } return c;
        }
        var ps = m.pieces.FindAll(p => (p.part == "shell" || p.part == "seats") && p.mat != "glass"); Vector3 up = Vector3.up, fw = Vector3.forward; c.rim = st ? Mathf.Clamp(st.bounds.extents.x, .14f, .23f) : .18f;
        float bz = sp.z - .22f; c.back = bz - Ray(ps, m, new Vector3(s.x, s.y + .42f, bz), Vector3.back, bz - s.z + .22f) + .05f; c.cush = s.y + .45f - Ray(ps, m, new Vector3(s.x, s.y + .45f, c.back + .26f), Vector3.down, .32f); c.roof = s.y + .45f + Ray(ps, m, new Vector3(s.x, s.y + .45f, c.back + .14f), up, 9);
        c.floor = s.y + .22f - Ray(ps, m, new Vector3(s.x + .05f, s.y + .22f, sp.z + .06f), Vector3.down, .22f); c.wall = sp.z + Ray(ps, m, new Vector3(s.x + .11f, c.floor + .13f, sp.z), fw, .40f); c.dash = c.floor + .12f + Ray(ps, m, new Vector3(s.x + .11f, c.floor + .12f, sp.z + .16f), up, .4f); c.sill = c.floor + .14f;
        var k = m.Find("lever", "trim"); if (k) { var bb = k.bounds; c.knob = new Vector3(0, bb.max.y - .03f, bb.min.z + .04f); } k = m.Find("hbrake", "trim"); if (k) foreach (var q in k.vertices) if (q.sqrMagnitude > c.brake.sqrMagnitude) c.brake = q; return c;
    }
    /// Fits of the last measured cars, for the tests.
    public static string CabReport() { string r = "[cab]"; foreach (var q in cabs) r += "\n" + q.Key + " floor " + q.Value.floor.ToString("F2") + " cush " + q.Value.cush.ToString("F2") + " back " + q.Value.back.ToString("F2") + " roof " + q.Value.roof.ToString("F2") + " wall " + q.Value.wall.ToString("F2") + " rim " + q.Value.rim.ToString("F2") + " knob " + q.Value.knob.ToString("F2") + " grip " + q.Value.grip.ToString("F2") + " peg " + q.Value.peg.ToString("F2"); return r; }

    CarBody rb_; Transform rt_; Car rc_; CarDef rd; Cab cab; float seatX, rideK, kWant, fitZ, fitLean, fitY, shiftT = 9, spin, gasA, brkA, cluA; int gearWas; bool handWas, toBrake; Matrix4x4 c2r; Quaternion c2rQ;
    /// Tell somebody which vehicle they ride when it is not a Car (traffic).
    public void Ride(CarBody b, Transform space, CarDef d) { rb_ = b; rt_ = space; rc_ = null; rd = d; cab = Measure_(b, d); Fit(); Solve(1); Solve(1); Write(1, 0); SpringReset(); }
    bool OnBoard() { return pose == Pose.Drive || pose == Pose.Ride || pose == Pose.GetOut; }
    /// True when this pose is played inside / on a known vehicle.
    bool FindCar(float dt)
    {
        if (!OnBoard()) { if (pad && pad.activeSelf) pad.SetActive(false); if (!(isPlayer && rc_ && rideK < 1)) { rc_ = null; if (!(rb_ != null && rt_ && transform.IsChildOf(rt_))) rb_ = null; return false; } if (speed > .8f) { rideK = 1; return false; } rideK = Mathf.MoveTowards(rideK, 1, dt / .8f); if (rideK >= 1) { rc_ = null; return false; } return Seen(); }
        if (rc_ && !transform.IsChildOf(rc_.transform)) { rc_ = null; rb_ = null; }
        if (rb_ == null || !rt_) { var c = GetComponentInParent<Car>(); if (!c || c.body == null || c.body.model == null) return false; rc_ = c; rb_ = c.body; rd = c.def; rt_ = c.Moto ? c.lean : c.transform; cab = Measure_(rb_, rd); gearWas = c.gear; handWas = c.handOn; Fit(); rideK = isPlayer && dt < .5f && !c.Moto ? 1 : 0; }
        if (!Seen()) return false; if (isPlayer) rideK = Mathf.MoveTowards(rideK, 0, dt / .85f); else if (rd.kind == Kind.Moto) rideK = 0; else { float x = Mathf.Abs(rt_.InverseTransformPoint(transform.position).x), a = Mathf.Abs(rb_.seat.x), b = rd.wid / 2 + .32f; rideK = Mathf.Clamp01((x - a) / (b - a)); }
        return true;
    }
    bool Seen() { if (rb_ == null || !rt_) return false; c2r = transform.worldToLocalMatrix * rt_.localToWorldMatrix; c2rQ = Quaternion.Inverse(transform.rotation) * rt_.rotation; seatX = isPlayer ? rb_.seat.x : Mathf.Abs(rt_.InverseTransformPoint(transform.position).x) < .05f && rd.kind != Kind.Moto ? rb_.seat.x : Mathf.Sign(rt_.InverseTransformPoint(transform.position).x) * Mathf.Abs(rb_.seat.x); return true; }
    bool Driver { get { return seatX <= 0; } }
    Vector3 C(Vector3 p) { return c2r.MultiplyPoint3x4(p); }
    /// Upper chest in root space for the given trunk angles (same split as at the end of Solve).
    void ChestAt(float sx, float sy, float sz, out Vector3 p, out Quaternion q) { Quaternion a = T[Hips]; p = hipT + a * off[Spine]; a *= E(sx * .38f, sy * .3f, sz * .4f); p += a * off[Chest]; a *= E(sx * .34f, sy * .4f, sz * .35f); p += a * off[UChest]; q = a * E(sx * .28f, sy * .3f, sz * .25f); }
    /// How far forward this person has to sit to reach the wheel, and how much she slumps to keep her head under the roof.
    void Fit()
    {
        if (rb_ == null) return; var s = rb_.seat; Vector3 sh = off[LSh] + off[LUA]; float reach = (armU + armL) * .97f, top = rig.height - hipRest.y; Vector3 cp; Quaternion cq; Quaternion h0 = T[Hips]; Vector3 ht = hipT; T[Hips] = Quaternion.identity;
        if (rd.kind == Kind.Moto) { fitY = s.y + .075f * U; fitZ = s.z - .04f; fitLean = 40; for (float l = 3; l < 42; l += 2) { hipT = new Vector3(0, fitY, fitZ); ChestAt(l, 0, 0, out cp, out cq); if ((cp + cq * sh - new Vector3(-cab.grip.x, cab.grip.y + .02f, cab.grip.z - .06f)).magnitude < reach * .97f) { fitLean = l; break; } } }
        else
        {
            var w = rb_.model.pivot.ContainsKey("steer") ? rb_.model.pivot["steer"] : s + new Vector3(0, .56f, .53f); Vector3 wr = new Vector3(-cab.rim * .94f, w.y + .06f - s.y, w.z - .07f); fitY = cab.cush + .092f * U - off[LUL].y * .5f; float z0 = cab.back + .115f * U, best = 1e9f; fitZ = z0; fitLean = -8;
            for (int i = 0; i <= 12; i++) for (float l = -10; l < 13; l += 3) { hipT = new Vector3(0, fitY - s.y, z0 + i * .025f); ChestAt(l, 0, 0, out cp, out cq); float miss = Mathf.Max(0, (cp + cq * sh - wr).magnitude - reach), head = Mathf.Max(0, (cp + cq * new Vector3(0, top * .60f, .0f)).y + s.y - cab.roof + .02f), cost = miss * 60 + i * .05f + Mathf.Abs(l + 6) * .018f + head * 12; if (cost < best) { best = cost; fitZ = z0 + i * .025f; fitLean = l; } }
            hipT = new Vector3(0, fitY, fitZ); ChestAt(fitLean, 0, 0, out cp, out cq); float over = hipT.y + (cp.y - hipT.y) + (cq * new Vector3(0, rig.height - hipRest.y - off[Spine].y - off[Chest].y - off[UChest].y, 0)).y - cab.roof + .025f + HairUp; if (over > 0) fitY -= Mathf.Min(over, .085f + HairUp * .7f);
        }
        T[Hips] = h0; hipT = ht;
    }
    static readonly Dictionary<string, float> hairs = new Dictionary<string, float>();
    /// How far the hair stands above the top of the head: curls and buns need room under the roof too.
    float HairUp { get { string k = Look != null ? Look.model : id; float h; if (hairs.TryGetValue(k, out h)) return h; float top = rig.height; foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh) top = Mathf.Max(top, r.sharedMesh.bounds.max.y); return hairs[k] = Mathf.Clamp(top - rig.height, 0, .14f); } }
    /// Legs, hips, arms on board. Everything is worked out in the vehicle's space.
    void RideSolve(float dt, float t, float br, ref float sx, ref float sy, ref float sz)
    {
        var s = rb_.seat; bool moto = rd.kind == Kind.Moto; float k = rideK, side = seatX < 0 ? -1 : 1; Vector3 outP = new Vector3(side * (rd.wid / 2 + .32f), 0, s.z + .15f); float gy = rt_.InverseTransformPoint(new Vector3(rt_.position.x, GroundY(), rt_.position.z)).y; if (rc_) { spin = rc_.steer; if (Driver && !moto && (rc_.gear != gearWas || rc_.handOn != handWas)) { shiftT = 0; toBrake = rc_.handOn != handWas; } gearWas = rc_.gear; handWas = rc_.handOn; }
        shiftT += dt; float gas = rc_ && Driver ? rc_.throttle : .35f, brk = rc_ && rc_.driver && Driver ? rc_.driver.brakeIn : 0; gasA = Mathf.Lerp(gasA, brk > .1f ? 0 : gas, dt * 9); brkA = Mathf.Lerp(brkA, brk, dt * 9); cluA = Mathf.Lerp(cluA, shiftT < .55f && !moto ? 1 : 0, dt * 14);
        if (moto)
        {
            sx = fitLean; T[Hips] = c2rQ * E(fitLean * .35f, 0, 0); hipT = C(new Vector3(0, fitY, fitZ)); bool still = rc_ && Mathf.Abs(rc_.speed) < .7f; feetDown = Mathf.MoveTowards(feetDown, still ? 1 : 0, dt * 3); for (int i = 0; i < 2; i++) { float q = i == 0 ? -1 : 1; Vector3 peg = new Vector3(q * (cab.peg.x + .015f), cab.peg.y + ankle * .9f, cab.peg.z - .03f); float dn = i == 0 ? Ease(feetDown) : 0; if (dn > 0) peg = Vector3.Lerp(peg, new Vector3(-.27f * U, gy + ankle, s.z + .12f), dn) + Vector3.left * Mathf.Sin(dn * Mathf.PI) * .08f; LegIK(i == 0, C(peg), Mathf.Lerp(6, 0, dn), q * 8, .30f); }
            Vector3 cp; Quaternion cq; ChestAt(sx, sy, sz, out cp, out cq); Quaternion iq = Quaternion.Inverse(cq); Transform st = rb_.steering; Quaternion sr = Quaternion.identity; Vector3 pv = Vector3.zero; if (st) { sr = Quaternion.Inverse(rt_.rotation) * st.rotation; pv = rt_.InverseTransformPoint(st.position); Vector3 rest = rb_.model.pivot["steer"]; for (int i = 0; i < 2; i++) { float q = i == 0 ? -1 : 1; Vector3 g = pv + sr * (new Vector3(q * cab.grip.x, cab.grip.y, cab.grip.z) - rest); Hold(i == 0, C(g + new Vector3(-q * .01f, .030f, -.068f)), cp, iq, c2rQ * new Vector3(-q * .10f, -.10f, 1), c2rQ * new Vector3(-q * .1f, -1, .15f), new Vector3(.9f, -.7f, -.2f)); } }
            Fingers(true, 62, 24); Fingers(false, 62, 24); lookX = -fitLean * .25f; return;
        }
        // --- cars: the trunk
        if (Driver) Pad(k < .5f);
        float up = Ease((k - .22f) / .55f), mid = Mathf.Sin(k * Mathf.PI); Vector3 hip = new Vector3(seatX, fitY, Driver ? fitZ : cab.back + .115f * U); float stand = hipRest.y + gy - .10f * mid; hip = new Vector3(Mathf.Lerp(seatX, outP.x, Ease(k)), Mathf.Lerp(hip.y, stand, up), Mathf.Lerp(hip.z, outP.z, Ease(k * 1.1f))); float yaw = side * 80 * Ease(Mathf.Clamp01(k * 1.7f)); if (isPlayer) yaw *= Mathf.Clamp01((1 - k) * 4);
        float bump = rc_ && Mathf.Abs(rc_.speed) > 2 ? N(3.1f, 60) * .004f : 0; hip.y += bump; hipT = C(hip); Quaternion yq = c2rQ * E(0, yaw, 0); T[Hips] = yq * E(-4 * (1 - k), 0, 0); float lean = Driver ? fitLean : -9; sx = Mathf.Lerp(lean, 0, Ease(k * 2)) + 34 * mid + br * .5f; sz = side * 13 * mid; float steer = rc_ && Driver ? rc_.steer : 0, wheelA = Mathf.Clamp(-steer * 320, -320, 320); sz -= steer * 4;
        // --- legs: right foot on the gas or the brake, left one rests beside the clutch; getting out, the outer foot goes first and lifts over the sill
        for (int i = 0; i < 2; i++)
        {
            bool l = i == 0; float q = l ? -1 : 1; Vector3 f; float pitch, turn = q * 4, ko = .16f; float wall = Driver ? cab.wall : cab.wall - .02f;
            if (Driver) { f = l ? new Vector3(seatX - .115f, 0, wall - .19f + cluA * .06f) : new Vector3(seatX + Mathf.Lerp(.115f, -.01f, brkA), 0, wall - .14f + gasA * .018f + brkA * .03f); pitch = l ? Mathf.Lerp(-28, -20, cluA) : -36 + gasA * 13 + brkA * 12; } else { f = new Vector3(seatX + q * .085f, 0, wall - .22f); pitch = -10; }
            f.y = cab.floor + ankle * .82f + Mathf.Max(0, -pitch) * .0004f; Vector3 h = new Vector3(hip.x + off[i == 0 ? LUL : RUL].x, hip.y + off[LUL].y, hip.z); float leg = (off[LLL].magnitude + off[LFo].magnitude) * .975f, dx = f.x - h.x, dy = f.y - h.y, dz2 = leg * leg - dx * dx - dy * dy; if (k < .3f && dz2 > 0 && f.z - h.z > Mathf.Sqrt(dz2)) { f.z = h.z + Mathf.Sqrt(dz2); pitch *= .75f; }
            if (k > 0) { bool first = l == (side < 0); float u = first ? Ease((k - .02f) / .42f) : Ease((k - .46f) / .42f); Vector3 o = new Vector3(outP.x + (first ? side * .07f : -side * .10f), gy + ankle, outP.z + (first ? .10f : -.02f)); f = Vector3.Lerp(f, o, u); f.y += Mathf.Sin(u * Mathf.PI) * (first ? .20f : .26f); pitch = Mathf.Lerp(pitch, 0, u) + Mathf.Sin(u * Mathf.PI) * 12; turn += yaw * u; ko = Mathf.Lerp(ko, .06f, u); }
            float cy = c2rQ.eulerAngles.y; LegIK(l, C(f), pitch, cy + turn, ko);
        }
        // --- arms
        { Vector3 cp; Quaternion cq; ChestAt(sx, sy, sz, out cp, out cq); Quaternion iq = Quaternion.Inverse(cq); float hold = Driver ? 1 - Ease(k * 3) : 0;
            if (Driver && rb_.steering && hold > 0)
            {
                Vector3 wc = rt_.InverseTransformPoint(rb_.steering.position), fw = rt_.InverseTransformDirection(rb_.steering.forward), upv = Vector3.ProjectOnPlane(Vector3.up, fw).normalized, rv = Vector3.Cross(upv, fw); float a = 62 * (float)System.Math.Tanh(wheelA / 62f), shift = shiftT < .75f ? Ease(Mathf.Min(shiftT / .14f, (.75f - shiftT) / .22f)) : 0; bool key = rc_ && rc_.KeyPos == 2;
                for (int i = 0; i < 2; i++)
                {
                    bool l = i == 0; float q = l ? -1 : 1, ang = (l ? 162 : 18) + a; Vector3 rd_ = rv * Mathf.Cos(ang * Mathf.Deg2Rad) + upv * Mathf.Sin(ang * Mathf.Deg2Rad), tan = rv * -Mathf.Sin(ang * Mathf.Deg2Rad) + upv * Mathf.Cos(ang * Mathf.Deg2Rad); if (l) tan = -tan; Vector3 rim = wc + rd_ * cab.rim, fd = (fw * .72f + tan * .55f - rd_ * .30f).normalized, pd = (-rd_ * .75f + fw * .45f - tan * .2f).normalized, w = rim - fd * .062f * U - pd * .024f * U, hint = new Vector3(.75f, -1, -.1f);
                    if (!l && (shift > 0 || key)) { Vector3 kn; if (key) { var ky = rb_.Part("key"); kn = ky ? rt_.InverseTransformPoint(ky.position) : wc + new Vector3(.17f, -.05f, -.03f); shift = 1; } else if (toBrake && rb_.Part("hbrake")) kn = rt_.InverseTransformPoint(rb_.Part("hbrake").TransformPoint(cab.brake)); else { var lv = rb_.Part("lever"); kn = lv ? rt_.InverseTransformPoint(lv.TransformPoint(cab.knob)) : wc + new Vector3(.3f, -.3f, -.1f); } Vector3 f2 = new Vector3(-.1f, key ? .1f : -.35f, 1).normalized, p2 = key ? new Vector3(-1, 0, 0) : new Vector3(-.15f, -1, -.2f); w = Vector3.Lerp(w, kn - f2 * .075f * U - p2 * .03f * U + Vector3.up * .02f * Mathf.Sin(shift * Mathf.PI), shift); fd = Vector3.Slerp(fd, f2, shift); pd = Vector3.Slerp(pd, p2, shift); }
                    Hold(l, C(w), cp, iq, c2rQ * fd, c2rQ * pd, hint);
                }
                Fingers(true, 60, 30); Fingers(false, 60 - shift * 14, 30); lookY = steer * 22; lookX = 2;
                if (hold < 1) { Quaternion a0 = T[LUA], a1 = T[LLA], a2 = T[LHa], b0 = T[RUA], b1 = T[RLA], b2 = T[RHa]; StepArms(side); T[LUA] = Quaternion.Slerp(T[LUA], a0, hold); T[LLA] = Quaternion.Slerp(T[LLA], a1, hold); T[LHa] = Quaternion.Slerp(T[LHa], a2, hold); T[RUA] = Quaternion.Slerp(T[RUA], b0, hold); T[RLA] = Quaternion.Slerp(T[RLA], b1, hold); T[RHa] = Quaternion.Slerp(T[RHa], b2, hold); }
            }
            else if (k > .02f) StepArms(side);
            else { ArmIK(true, new Vector3(.055f, -.235f, .19f), new Vector3(1, -.6f, -.3f), new Vector3(-.5f, -.2f, .9f), new Vector3(0, -1, 0)); ArmIK(false, new Vector3(.045f, -.215f, .21f), new Vector3(1, -.6f, -.3f), new Vector3(-.6f, -.2f, .8f), new Vector3(0, -1, 0)); Fingers(true, 14); Fingers(false, 14); if (talking > .05f) Gesture(t, talking * .8f); lookX = 2; }
        }
    }
    /// Short drivers sit forward with a heart cushion behind the back.
    GameObject pad; void Pad(bool on) { float gap = on ? fitZ - cab.back - .11f * U : 0; on = gap > .07f; if (!on) { if (pad && pad.activeSelf) pad.SetActive(false); return; } if (!pad) { pad = Kit.Node(rt_, Vector3.zero, "almofada"); var m = PM("ff8fc0"); Kit.Ball(pad.transform, new Vector3(-.075f, .05f, 0), new Vector3(.24f, .24f, 1), m); Kit.Ball(pad.transform, new Vector3(.075f, .05f, 0), new Vector3(.24f, .24f, 1), m); var b = Kit.Box(pad.transform, new Vector3(0, .0f, 0), new Vector3(.2f, .2f, .8f), m, false); b.transform.localRotation = Quaternion.Euler(0, 0, 45); Fin(pad); } if (pad.transform.parent != rt_) pad.transform.SetParent(rt_, false); if (!pad.activeSelf) pad.SetActive(true); pad.transform.localPosition = new Vector3(seatX, cab.cush + .20f, cab.back + .02f + gap * .5f); pad.transform.localRotation = Quaternion.Euler(-10, 0, 0); pad.transform.localScale = new Vector3(1, 1, gap * .9f + .05f); }
    float feetDown; void StepArms(float side) { bool l = side < 0; ArmIK(l, new Vector3(.25f, -.02f, .24f), new Vector3(1, -.6f, -.4f), new Vector3(.2f, .3f, 1), new Vector3(0, -.8f, .5f)); ArmIK(!l, new Vector3(.17f, -.22f, .14f), new Vector3(1, -.3f, -.7f), new Vector3(0, -.2f, 1), new Vector3(0, -1, 0)); Fingers(l, 40); Fingers(!l, 20); }
    /// Hand to a root-space point with root-space directions.
    void Hold(bool left, Vector3 w, Vector3 cp, Quaternion iq, Vector3 fd, Vector3 pd, Vector3 hint) { float s = left ? -1 : 1; Vector3 p = iq * (w - cp) / U, f = iq * fd, q = iq * pd; p.x *= s; f.x *= s; q.x *= s; ArmIK(left, p, hint, f, q); }
    float GroundY() { if ((groundT -= Time.deltaTime) < 0) { groundT = .3f; RaycastHit h; Vector3 o = rt_.position + rt_.right * (rd.kind == Kind.Moto ? -.27f : -rd.wid / 2 - .35f) + Vector3.up * .6f; groundV = Physics.Raycast(o, Vector3.down, out h, 1.6f, 1, QueryTriggerInteraction.Ignore) ? h.point.y : rt_.position.y; } return groundV; } float groundT, groundV;

    // ------------------------------------------------ nobody stands inside a car
    /// Is this point inside the footprint of a car (plus margin)? exit = the closest free point beside it.
    public static bool InCar(Vector3 p, float margin, out Vector3 exit, Transform not = null)
    {
        exit = p; var l = Car.All; for (int i = 0; i < l.Count; i++)
        {
            var c = l[i]; if (!c || !c.isActiveAndEnabled || c.lifted || c.transform == not) continue; var q = c.transform.InverseTransformPoint(p); if (q.y < -1.3f || q.y > 1.3f) continue; float hx = (c.Moto ? .22f : c.def.wid / 2) + margin, hz = c.def.len / 2 + margin; if (Mathf.Abs(q.x) > hx || Mathf.Abs(q.z) > hz) continue;
            float dx = hx - Mathf.Abs(q.x), dz = hz - Mathf.Abs(q.z); if (dx < dz) q.x = Mathf.Sign(q.x) * (hx + .06f); else q.z = Mathf.Sign(q.z) * (hz + .06f); var e = c.transform.TransformPoint(q); e.y = p.y; exit = e; return true;
        }
        return false;
    }
    float roomT; Vector3 homeP; Quaternion homeQ; bool moved; Vector3 shove;
    /// Bystanders step aside when a car is put on top of them, and go back when it is gone. The player's own body keeps its knees out of the paint.
    void Room(float dt)
    {
        if (isPlayer)
        {
            Vector3 want = Vector3.zero, e, o = transform.parent ? transform.parent.position : transform.position; if (rb_ == null && transform.parent) { float need = crouch || pose == Pose.PickUp ? .52f * U : .33f; if (InCar(o, need, out e)) { want = e - o; want.y = 0; want = Vector3.ClampMagnitude(want, .30f); } shove = Vector3.Lerp(shove, want, 1 - Mathf.Exp(-dt * 10)); if (shove.sqrMagnitude > 1e-6f || transform.localPosition.sqrMagnitude > 1e-6f && transform.parent.GetComponent<Player>()) transform.localPosition = transform.parent.InverseTransformVector(shove); } return;
        }
        if ((roomT -= dt) > 0) return; roomT = vis ? .12f : .45f; { Vector3 a0; float a1; if (!moved && CarBoxes.In(transform.position, .11f) < 0 && !CarBoxes.Threat(transform.position, .26f, 1.7f, out a0, out a1)) return; } if (seated || working || studio || OnBoard() || pose == Pose.Sit || pose == Pose.SitGround || pose == Pose.Drink || GetComponentInParent<Car>()) return;
        var who = transform.parent && transform.parent.GetComponent<CapsuleCollider>() ? transform.parent : transform; if (who.GetComponent<Pedestrian>()) return; var w = who.GetComponent<Walker>(); if (w && w.enabled) return; Vector3 ex; float ts; int bx = CarBoxes.In(who.position, .10f); if (!moved || bx >= 0) { if (bx < 0 && !CarBoxes.Threat(who.position, .26f, 1.7f, out ex, out ts)) return; if (!moved) { homeP = who.position; homeQ = who.rotation; moved = true; } ex = bx >= 0 ? CarBoxes.Exit(bx, who.position, .36f) : who.position; var q0 = homeQ; if (bx >= 0 && !vis && CarBoxes.In(ex, .05f) < 0) { ex.y = CarBoxes.Floor(ex); who.position = ex; return; } /* nobody looks */  Walker.Go(who.gameObject, new[] { ex }, 1.5f, () => { if (who) who.rotation = q0; }); }
        else if ((who.position - homeP).sqrMagnitude > 25) moved = false; else if (CarBoxes.In(homeP, .32f) < 0 && !CarBoxes.Swept(homeP, .4f, 3)) { moved = false; var q0 = homeQ; Walker.Go(who.gameObject, new[] { homeP }, 1.2f, () => { if (who) who.rotation = q0; }); }
    }
}
