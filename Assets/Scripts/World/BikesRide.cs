using UnityEngine;

/// Riding a bicycle: the player's own capsule carries it, so it climbs kerbs, never tips over and stops at walls like a person does.
public partial class Player
{
    float bikeV, bikeSteer, bikeLean, bikePitch, bikeRoll, bikeOver, bikeHint, bikeGroundT, bikeF, bikeR, bikeOut, bikeCam; bool bikeLight, bikeAuto; AudioSource bikeRoad; static readonly RaycastHit[] bikeHits = new RaycastHit[12];
    public float BikeSpeed { get { return bikeV; } } public float BikeLean { get { return bikeLean; } } public bool BikeLit { get { return bikeLight; } }
    /// The bicycle moves with this heading; the head turns freely.
    public void Mount(Bikes.Bike b)
    {
        if (Bikes.Riding || Driving || b == null) return; if (held) { Game.I.Say("As duas mãos no guidão: largue isso primeiro [G]."); return; } Bikes.Took(b); b.away = true; b.warned = false; Bikes.Ridden = b; if (b.go) b.go.SetActive(false); Teleport(b.pos + Vector3.up * .06f, b.yaw); bikeV = bikeSteer = bikeLean = bikePitch = bikeOver = 0; vel = Vector3.zero; vy = -1; lookYaw = 0; lookPitch = 12; bikeHint = Bikes.rides < 4 ? 14 : 5; bikeGroundT = 0; bikeCam = yaw; prompt = ""; target = null; foreach (var a in near) if (a) a.ShowGhosts(null);
        var g = Bikes.Wheels(b); bikeAuto = true; bikeLight = false; third = thirdCar; ApplyView(); if (body) { body.bike = g; body.pose = Pose.Ride; body.speed = 0; body.crouch = false; body.transform.localRotation = Quaternion.identity; } cc.height = 1.6f; cc.center = new Vector3(0, .82f, 0); Sfx.At("clunk", b.pos, .25f, 1.6f); if (!bikeRoad) bikeRoad = Sfx.Loop("road", transform, Vector3.up * .2f, 0, 20); BikePose(1);
    }
    /// Steps off and leaves it here on its stand.
    public void DropBike() { LeaveBike(true); }
    void LeaveBike(bool stand)
    {
        var b = Bikes.Ridden; if (b == null) return; Bikes.Ridden = null; var g = Bikes.Wheels(null); if (g != null) Bikes.Lit(g, false); var p = transform.position; p.y = CarBoxes.Floor(p); Bikes.Put(b, p, yaw, bikePitch); if (b.go) b.go.SetActive(true); if (bikeRoad) bikeRoad.volume = 0; if (body) body.bike = null; if (Driving) return; /* a story put her into a car meanwhile */ third = false; ApplyView(); if (body) { body.pose = Pose.Idle; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; } vel = Vector3.zero; prompt = "";
        if (!stand) return; Vector3 r = transform.right; for (int i = 0; i < 4; i++) { var q = p + (i == 0 ? -r * .62f : i == 1 ? r * .62f : i == 2 ? -transform.forward * 1.2f : Vector3.zero) + Vector3.up * .1f; if (i < 3 && (Physics.CheckCapsule(q + Vector3.up * .45f, q + Vector3.up * 1.3f, .27f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore) || Mathf.Abs(CarBoxes.Floor(q) - p.y) > .6f)) continue; float ly = yaw + Mathf.Clamp(lookYaw, -120, 120); Teleport(q, ly); pitch = Mathf.Clamp(lookPitch, -60, 60); break; }
    }
    /// Pictures: third person from this side.
    public void BikeView(float side) { third = true; ApplyView(); lookYaw = side; lookPitch = 2; bikeHint = 0; }
    void BikeLook(float mx, float my) { float lim = third ? 720 : 130; lookYaw = Mathf.Clamp(lookYaw + mx, -lim, lim); lookPitch = Mathf.Clamp(lookPitch - my, -50, 62); }
    void BikeDrive(bool busy)
    {
        float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; var b = Bikes.Ridden; float v = 0, h = 0; bool push = false; if (testing) { v = tt - tb; h = ts; push = thb; } else if (!busy) { v = In.GetAxisRaw("Vertical"); h = In.GetAxisRaw("Horizontal"); push = In.GetKey(KeyCode.LeftShift); }
        bikeHint -= dt; prompt = busy || bikeHint <= 0 ? "" : "[E] descer    [H] campainha    [L] farol    [Shift] pedalar forte";
        if (!busy) { if (In.GetKeyDown(KeyCode.E) && Mathf.Abs(bikeV) < 4.5f) { LeaveBike(true); return; } if (In.GetKeyDown(KeyCode.E)) { bikeHint = 1.5f; Game.I.Say("Freie primeiro [S]."); } if (In.GetKeyDown(KeyCode.H)) Bikes.Bell(transform.position + Vector3.up); if (In.GetKeyDown(KeyCode.L)) { bikeAuto = false; bikeLight = !bikeLight; Sfx.Play("click", .6f); } }
        if (bikeAuto) { float hr = Game.I.hour; bikeLight = hr > 18.1f || hr < 5.9f; }
        // the ground under both wheels
        Vector3 fw = transform.forward, p = transform.position; if ((bikeGroundT -= dt) < 0) { bikeGroundT = .03f; float ya = BikeFloor(p + fw * .61f, p.y), yb = BikeFloor(p - fw * .47f, p.y); bikeF = ya; bikeR = yb; } float grade = Mathf.Clamp((bikeF - bikeR) / 1.08f, -.6f, .6f); bikePitch = Mathf.Lerp(bikePitch, -Mathf.Atan(grade) * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * 14)); float slope = Mathf.Tan(-bikePitch * Mathf.Deg2Rad);
        float top = Mathf.Clamp((push ? 7.8f : 6.7f) - slope * (slope > 0 ? 24 : 16), 2.1f, 11.2f); bool ground = cc.isGrounded; float was = bikeV;
        if (v > .05f && bikeV > -.05f) { if (bikeV < top * v) bikeV = Mathf.MoveTowards(bikeV, top * v, (push ? 2.6f : 2.1f) * Mathf.Clamp(1.25f - bikeV / top, .25f, 1) * dt); else bikeV = Mathf.MoveTowards(bikeV, top * v, .8f * dt); }
        else if (v < -.05f) { if (bikeV > .15f) bikeV = Mathf.MoveTowards(bikeV, 0, 5.2f * dt); else bikeV = Mathf.MoveTowards(bikeV, -.9f, 2 * dt); }
        else { if (bikeV < 0) bikeV = Mathf.MoveTowards(bikeV, 0, 3 * dt); else { float roll = -slope * 9 - .16f - .010f * bikeV * bikeV; if (Mathf.Abs(slope) < .03f || bikeV > .4f || slope < -.05f) bikeV = Mathf.Clamp(bikeV + roll * dt, 0, 11.2f); if (slope > 0 && bikeV < .3f) bikeV = 0; } }
        // handlebar: wide when slow, small when fast; the lean follows from it
        float lim = Mathf.Min(40, Mathf.Atan(1.08f * 4.6f / Mathf.Max(.6f, bikeV * bikeV)) * Mathf.Rad2Deg); bikeSteer = Mathf.MoveTowards(bikeSteer, h * lim, (h == 0 ? 110 : Mathf.Lerp(105, 60, bikeV / 9)) * dt); bikeSteer = Mathf.Clamp(bikeSteer, -lim, lim); float yr = bikeV / 1.08f * Mathf.Tan(bikeSteer * Mathf.Deg2Rad); if (ground || bikeV < 2) { yaw += yr * Mathf.Rad2Deg * dt; } bikeLean = Mathf.Lerp(bikeLean, Mathf.Clamp(-Mathf.Atan(bikeV * yr / 9.81f) * Mathf.Rad2Deg, -28, 28) + 6 * Mathf.Clamp01(1 - Mathf.Abs(bikeV) * 2.5f), 1 - Mathf.Exp(-dt * 8)); transform.rotation = Quaternion.Euler(0, yaw, 0); fw = transform.forward;
        // a wall, a car or deep water ahead of the front wheel
        if (bikeV != 0) { float sg = Mathf.Sign(bikeV), reach = (sg > 0 ? .70f : .60f) + Mathf.Abs(bikeV) * dt; int n = Physics.SphereCastNonAlloc(p + Vector3.up * .72f, .11f, fw * sg, bikeHits, reach, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore); float hit = 9; bool person = false; for (int i = 0; i < n; i++) { var q = bikeHits[i]; if (q.distance <= 0 || q.normal.y > .55f || q.rigidbody && !q.rigidbody.isKinematic && q.rigidbody.mass < 60) continue; if (q.distance < hit) { hit = q.distance; person = q.collider is CapsuleCollider && q.collider.GetComponentInParent<Girl>(); } } if (hit < 9 && person) bikeV = Mathf.Clamp(bikeV, -.5f, hit < .5f ? 0 : 1.2f); /* people step aside, nobody is ever hit */ else if (hit < 9) { if (Mathf.Abs(bikeV) > 3) { Shake(Mathf.Clamp(Mathf.Abs(bikeV) * .06f, .1f, .5f)); Sfx.At("clunk", p + fw, .6f, .8f); } bikeV = hit < .52f ? -sg * .35f : 0; }
            var w = p + fw * sg * 1.3f; if (Land.Y(w.x, w.z) < Land.Sea - .35f && p.y < Land.Sea + 1.2f && BikeFloor(w, p.y) < Land.Sea - .25f) { bikeV = 0; if (Time.time > bikeOut) { bikeOut = Time.time + 6; Game.I.Say("Bicicleta não é pedalinho."); } } }
        if (ground) vy = -3; else vy -= 13.5f * dt; var from = transform.position; if (cc.enabled) cc.Move((fw * bikeV + Vector3.up * vy) * dt); var mv = transform.position - from; mv.y = 0; float real = Vector3.Dot(mv, fw) / dt; if (Mathf.Abs(bikeV) > 1 && Mathf.Abs(real) < Mathf.Abs(bikeV) * .55f) { bikeV = Mathf.MoveTowards(bikeV, real, 14 * dt); } if (transform.position.y < -10) { LeaveBike(false); Teleport(Layout.Workshop + new Vector3(0, .3f, -3), 0); return; }
        Bikes.Rode(Mathf.Abs(real) * dt, bikeV); vel = fw * bikeV; float acc = (bikeV - was) / dt; bool pedal = v > .05f && bikeV > .05f && acc > -.4f; var g = Bikes.Wheels(b); if (pedal) g.crankA += bikeV * dt / .335f * Mathf.Rad2Deg / 2.3f; else if (bikeV < -.05f) g.crankA += bikeV * dt * 60; float spin = real * dt / .335f * Mathf.Rad2Deg; g.wr.Rotate(spin, 0, 0, Space.Self); g.wf.Rotate(spin, 0, 0, Space.Self); if (bikeRoad) { bikeRoad.volume = Mathf.Clamp01(bikeV / 9) * .16f * Settings.SfxVol; bikeRoad.pitch = .8f + bikeV * .06f; } BikePose(dt); Bikes.Lit(g, bikeLight);
    }
    float BikeFloor(Vector3 p, float y) { int n = Physics.RaycastNonAlloc(new Vector3(p.x, y + .75f, p.z), Vector3.down, bikeHits, 2, 1, QueryTriggerInteraction.Ignore); float best = -1e9f; for (int i = 0; i < n; i++) if (bikeHits[i].normal.y > .5f && bikeHits[i].point.y > best) best = bikeHits[i].point.y; return best < -1e8f ? y - .3f : best; }
    /// Puts the bicycle under the player.
    void BikePose(float dt)
    {
        var g = Bikes.Wheels(Bikes.Ridden); float k = 1 - Mathf.Exp(-dt * 22), want = (bikeF * .47f + bikeR * .61f) / 1.08f; if (!cc.isGrounded && want < transform.position.y - .25f) want = transform.position.y; bikeOver = dt >= 1 ? 0 : Mathf.Lerp(bikeOver, Mathf.Clamp(want - transform.position.y, -.35f, .3f), k); g.root.SetPositionAndRotation(transform.position + Vector3.up * bikeOver, Quaternion.Euler(bikePitch, yaw, 0)); g.lean.localRotation = Quaternion.Euler(0, 0, bikeLean); g.steer.localRotation = Quaternion.AngleAxis(bikeSteer, Bikes.SteerAxis);
        g.crank.localRotation = Quaternion.Euler(g.crankA, 0, 0); var a = Quaternion.Euler(g.crankA, 0, 0) * Vector3.up * .165f; g.pr.localPosition = Bikes.Crank + a + Vector3.right * .118f; g.pl.localPosition = Bikes.Crank - a - Vector3.right * .118f;
    }
    void BikeCam(Vector3 sh)
    {
        var g = Bikes.Wheels(Bikes.Ridden); float dt = Time.deltaTime, v = Mathf.Abs(bikeV); if (third)
        {
            bikeCam = Mathf.LerpAngle(bikeCam, yaw, 1 - Mathf.Exp(-dt * (3 + v * .4f))); var c = transform.position + Vector3.up * (1.15f + bikeOver); var q = Quaternion.Euler(10 + (lookPitch - 12) * .8f, bikeCam + lookYaw, 0); var want = c - q * Vector3.forward * (3.1f + v * .05f); RaycastHit h; if (Physics.Linecast(c, want, out h, 1, QueryTriggerInteraction.Ignore)) want = h.point + h.normal * .15f; cam.transform.SetPositionAndRotation(want, q * Quaternion.Euler(sh * .3f)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Zoom > .01f ? WantFov : 64 + v * .6f, 1 - Mathf.Exp(-dt * 6)); return;
        }
        float bobs = Settings.HeadBob ? Mathf.Sin(g.crankA * Mathf.Deg2Rad * 2) * .008f * Mathf.Clamp01(v * .3f) : 0; cam.transform.SetPositionAndRotation(g.lean.TransformPoint(new Vector3(0, 1.50f + bobs, -.13f)), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(bikePitch * .5f, 0, 0) * Quaternion.Euler(lookPitch, lookYaw, bikeLean * .5f) * Quaternion.Euler(sh)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, WantFov + Mathf.Clamp(v - 5, 0, 6) * .8f, 1 - Mathf.Exp(-dt * 8));
    }
}
