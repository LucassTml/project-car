using UnityEngine;

/// Feet and gait. Both feet live in WORLD space: a planted foot never moves, it only rolls (heel strike, flat, toe-off) while the body travels over it;
/// a swinging foot flies to the predicted landing point. The same feet make small steps when the person turns on the spot, stops or changes stance.
public partial class Girl
{
    struct Foot { public Vector3 p, from; public float yaw, fyaw, q, q0, pitch, fpitch, lift, flift; public bool sw; }
    readonly Foot[] feet = new Foot[2]; bool feetOk, wasMove; Vector3 rootWas, vel, accel; float yawWas, yawRate, vyS, tread, gaitW, airW, ballZ, ballY, heelZ, gTy, gTz, dropS; CharacterController cc; bool ccLooked;
    Vector3 hipS, hipV; Quaternion hipQ = Quaternion.identity; readonly Vector3[] restP = new Vector3[2]; readonly float[] restYaw = new float[2], restPitch = new float[2]; float legX; int legMode = -1; readonly Quaternion[] legSnap = new Quaternion[8]; float sitT;

    // how this person walks: step length, half track width, hip roll, hip yaw, arm swing, bounce, forward lean, toes out, elbow bend, arm distance
    float gStep = 1, gWide = .05f, gRoll = 4, gYaw = 6, gArm = 21, gBob = 1, gLean = 2, gOut = 3, gElbow = 14, gAway = 0;
    void Walk(float step, float wide, float roll, float yaw, float arm, float bob, float lean, float toes, float elbow = 14, float away = 0) { gStep = step; gWide = wide; gRoll = roll; gYaw = yaw; gArm = arm; gBob = bob; gLean = lean; gOut = toes; gElbow = elbow; gAway = away; }
    void GaitStyle()
    {
        switch (id)
        {
            case "hana": Walk(1, .058f, 3.6f, 6, 23, 1.1f, 2, 3); break;
            case "akemi": Walk(1.02f, .042f, 3.8f, 6, 15, .8f, 0, 3, 10); break;
            case "mika": Walk(.95f, .040f, 6.2f, 8, 26, 1.25f, 0, 3, 22); break;
            case "sakura": Walk(.93f, .036f, 5.2f, 6, 14, .75f, 0, 2, 18); break;
            case "luna": case "iris": Walk(.88f, .046f, 2.8f, 4, 12, .8f, 4, 1, 12); break;
            case "yuki": Walk(.84f, .044f, 3, 4, 14, 1, 3, -1, 20); break;
            case "yumi": case "ped07": Walk(.84f, .065f, 3, 4, 11, .8f, 7, 6, 8); break;
            case "bia": case "malu": case "ped05": Walk(1.05f, .050f, 4, 7, 27, 1.35f, 3, 3, 22); break;
            case "duda": case "jo": case "rafa": case "ped11": Walk(1.03f, .068f, 2.2f, 5, 24, 1.1f, 3, 7, 16, 2); break;
            case "aya": Walk(1.06f, .038f, 4.6f, 7, 18, .8f, -1, 2, 10); break;
            case "tereza": case "ped03": Walk(.76f, .072f, 3.6f, 4, 13, .9f, 8, 7, 24, 3); break;
            case "vo": case "ped06": Walk(.74f, .078f, 2, 3, 12, .7f, 10, 10, 20, 2); break;
            case "tiao": case "ped12": Walk(.88f, .100f, 3.4f, 4, 17, .9f, 1, 12, 16, 6); break;
            case "helena": case "valentina": Walk(1.03f, .034f, 5.6f, 7, 15, .75f, 0, 2, 14); break;
            case "rin": case "kaori": Walk(1.06f, .040f, 4.2f, 6, 17, .8f, 0, 2, 10); break;
            case "mel": case "zoe": Walk(.92f, .052f, 4, 7, 28, 1.45f, 4, 2, 26); break;
            case "jade": case "clara": Walk(.98f, .055f, 5.2f, 8, 25, 1.3f, 1, 5, 14, 1); break;
            case "kenji": Walk(1.04f, .076f, 2.6f, 5, 20, .9f, -2, 9, 12, 2); break;
            case "cris": Walk(1.05f, .052f, 3, 5, 20, .9f, 1, 4, 12); break;
            default: if (rig.male) Walk(1, .074f, 2, 5, 21, 1, 2, 7, 14, 1); else Walk(.96f, .052f, 4, 6, 20, 1, 2, 3); if (rig.age > 60) { gStep *= .78f; gLean += 7; } float r = seed % 1; gStep *= .96f + r * .08f; gArm *= .85f + r * .3f; break;
        }
        ballZ = off[LTo].z; ballY = -off[LTo].y; heelZ = .048f * U; if (ballZ < .03f) ballZ = .10f * U;
    }

    Vector3 Local(Vector3 w) { return transform.InverseTransformPoint(w); }
    /// Height of the floor under a landing foot; ignores furniture, people and cars.
    float FloorAt(Vector3 p, float y) { RaycastHit h; if (lod < 2 && Physics.Raycast(new Vector3(p.x, y + .45f, p.z), Vector3.down, out h, .8f, ~((1 << 2) | (1 << 9) | (1 << 10) | (1 << 11)), QueryTriggerInteraction.Ignore) && h.normal.y > .7f && Mathf.Abs(h.point.y - y) < .28f && !h.rigidbody) return h.point.y; return y; }
    Vector3 Rest(int i, Quaternion rq) { return transform.position + rq * new Vector3(restP[i].x, 0, restP[i].z); }

    float StepLen(float v, float run) { float walk = legLen * .74f * Mathf.Pow(Mathf.Clamp(v / 1.3f, .12f, 2), .5f), r = v / (2.55f + .11f * v); return Mathf.Lerp(walk * gStep, r, run); }
    static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

    float gv, gRun, gSt, gTravel, gFront, gCyc;
    /// Speed, direction and the numbers of the current stride.
    void Motion(float dt, bool move)
    {
        Vector3 pos = transform.position, d = pos - rootWas; float ya = transform.eulerAngles.y, dy = Mathf.DeltaAngle(yawWas, ya); rootWas = pos; yawWas = ya; if (d.sqrMagnitude > .64f || dt >= .5f) { feetOk = false; d = Vector3.zero; dy = 0; } float inv = 1 / Mathf.Max(dt, .001f); vyS = Mathf.Lerp(vyS, d.y * inv, 1 - Mathf.Exp(-dt * 12)); d.y = 0; Vector3 raw = d * inv;
        // walking on the spot (somebody else moves the world): the floor runs backwards under the feet
        if (move && raw.sqrMagnitude < .0025f && speed > .3f) tread += dt; else tread = 0; if (tread > .12f || dt >= .5f && move) { raw = transform.forward * wSpeed; Vector3 s = raw * Mathf.Min(dt, .1f); for (int i = 0; i < 2; i++) { feet[i].p -= s; feet[i].from -= s; } }
        Vector3 v0 = vel; vel = feetOk ? Vector3.Lerp(vel, raw, 1 - Mathf.Exp(-dt * 16)) : move ? transform.forward * wSpeed : Vector3.zero; accel = Vector3.Lerp(accel, feetOk ? (vel - v0) * inv : Vector3.zero, 1 - Mathf.Exp(-dt * 6)); yawRate = Mathf.Lerp(yawRate, dy * inv, 1 - Mathf.Exp(-dt * 10));
        gaitW = dt >= .5f ? (move ? 1 : 0) : Mathf.MoveTowards(gaitW, move ? 1 : 0, dt * 4); gv = Mathf.Max(vel.magnitude, .22f); gRun = Mathf.InverseLerp(2.05f, 2.75f, gv); float L = StepLen(gv, gRun); gCyc = 2 * L; gSt = Mathf.Lerp(.60f, Mathf.Min(.40f, .92f * legLen / gCyc), gRun); gTravel = gSt * gCyc; gFront = gTravel * Mathf.Lerp(.44f, .44f, gRun);
        if (!ccLooked) { ccLooked = true; cc = GetComponentInParent<CharacterController>(); } bool air = cc ? cc.enabled && !cc.isGrounded && Mathf.Abs(vyS) > .8f : pose == Pose.Shock && Mathf.Abs(vyS) > .5f; airW = Mathf.MoveTowards(airW, air ? 1 : 0, dt * 9);
    }
    void SnapFeet(bool move, Quaternion rq)
    {
        Vector3 dir = vel.sqrMagnitude > .01f ? vel.normalized : transform.forward; for (int i = 0; i < 2; i++)
        {
            ref Foot f = ref feet[i]; f.sw = false; f.pitch = f.lift = 0; f.yaw = transform.eulerAngles.y + restYaw[i]; f.p = Rest(i, rq); f.p.y = transform.position.y;
            if (move) { float p = Mathf.Repeat(phase + i * .5f, 1); f.p = transform.position + rq * new Vector3((i == 0 ? -1 : 1) * gWide * U, 0, 0) + dir * (gFront - gTravel * Mathf.Min(1, p / gSt)); if (p >= gSt) { f.sw = true; f.from = f.p; f.fyaw = f.yaw; f.q0 = 0; f.flift = 0; f.fpitch = 40; } }
        }
        feetOk = true; wasMove = move;
    }
    void Feet(float dt, bool move)
    {
        float ya = transform.eulerAngles.y, y0 = transform.position.y; Quaternion rq = Quaternion.Euler(0, ya, 0); if (!feetOk) SnapFeet(move, rq); Vector3 dir = vel.sqrMagnitude > .01f ? vel.normalized : transform.forward; float fw = Mathf.Clamp01(Vector3.Dot(dir, transform.forward) * 1.5f), strike = Mathf.Lerp(20, 6, gRun) * fw, toe = Mathf.Lerp(46, 58, gRun) * Mathf.Clamp01(gv / .9f) * Mathf.Lerp(.35f, 1, fw);
        if (move && !wasMove) { // first step: the foot that is further behind goes, already a bit into its swing
            float a = Vector3.Dot(feet[0].p - feet[1].p, dir); int k = feet[0].sw ? 0 : feet[1].sw ? 1 : Mathf.Abs(a) < .02f ? (int)seed & 1 : a < 0 ? 0 : 1; phase = Mathf.Repeat(gSt + (1 - gSt) * .3f + (k == 0 ? 0 : .5f), 1); feet[1 - k].sw = false; Lift(k, .3f); }
        else if (!move && wasMove) for (int i = 0; i < 2; i++) if (feet[i].sw) Lift(i, 0);
        if (move) phase = Mathf.Repeat(phase + gv / gCyc * dt, 1); wasMove = move;
        for (int i = 0; i < 2; i++)
        {
            ref Foot f = ref feet[i]; float sd = i == 0 ? -1 : 1;
            if (airW > .5f) { f.p += Vector3.up * (y0 - f.p.y) * (1 - Mathf.Exp(-dt * 18)); var h = Rest(i, rq) + dir * Mathf.Min(gv, 3) * (i == 0 ? .10f : -.09f); h.y = f.p.y; f.p = Vector3.Lerp(f.p, h, 1 - Mathf.Exp(-dt * 16)); f.lift = Mathf.Lerp(f.lift, i == 0 ? .16f * U : .05f * U, 1 - Mathf.Exp(-dt * 14)); f.pitch = Mathf.Lerp(f.pitch, 28, 1 - Mathf.Exp(-dt * 14)); f.yaw = ya + restYaw[i]; f.sw = false; continue; }
            if (move)
            {
                float p = Mathf.Repeat(phase + i * .5f, 1); if (p >= gSt && !f.sw) Lift(i, 0); else if (p < gSt && f.sw) { f.sw = false; f.lift = 0; f.p.y = FloorAt(f.p, y0); }
                if (!f.sw) { float q = p / gSt; f.lift = Mathf.Lerp(f.lift, 0, 1 - Mathf.Exp(-dt * 25)); f.pitch = q < .16f ? -strike * (1 - Smooth(0, .16f, q)) : q > .46f ? toe * Mathf.Pow((q - .46f) / .54f, 1.8f) : 0; if (f.pitch < 0 && f.fpitch == -99) f.pitch = 0; }
                else
                {
                    float q = Mathf.Clamp01(((p - gSt) / (1 - gSt) - f.q0) / (1 - f.q0)), tl = (1 - p) * gCyc / gv; Vector3 to = transform.position + vel * tl + dir * gFront + rq * new Vector3(sd * gWide * U, 0, 0); to.y = y0; f.q = q; float e = q * q * (3 - 2 * q); var np = Vector3.Lerp(f.from, to, e); f.p = np; f.yaw = Mathf.LerpAngle(f.fyaw, ya + Mathf.Clamp(yawRate * tl, -35, 35) + sd * gOut, e);
                    f.pitch = q < .55f ? Mathf.Lerp(f.fpitch, gRun * 22, Smooth(0, .55f, q)) : Mathf.Lerp(gRun * 22, -strike, Smooth(.55f, .97f, q)); if (gRun > 0) f.pitch += gRun * 34 * Mathf.Sin(Mathf.Clamp01(q / .7f) * Mathf.PI); float arch = Mathf.Sin(Mathf.Pow(q, .8f) * Mathf.PI); f.lift = f.flift * (1 - q) * (1 - q) + arch * arch * Mathf.Lerp(.030f, .20f * Mathf.InverseLerp(2, 5, gv) + .06f, gRun) * U;
                }
            }
            else
            {
                Vector3 to = Rest(i, rq); float ty = ya + restYaw[i];
                if (!f.sw)
                {
                    f.lift = Mathf.Lerp(f.lift, 0, 1 - Mathf.Exp(-dt * 14)); f.pitch = Mathf.Lerp(f.pitch, restPitch[i], 1 - Mathf.Exp(-dt * 12)); var o = to - f.p; o.y = 0; float far = o.magnitude, dy = Mathf.Abs(Mathf.DeltaAngle(f.yaw, ty)); if ((far > .055f * U || dy > 24) && (!feet[1 - i].sw || feet[1 - i].q > .8f)) { var o2 = Rest(1 - i, rq) - feet[1 - i].p; o2.y = 0; if (feet[1 - i].sw || far + dy * .004f >= o2.magnitude + Mathf.Abs(Mathf.DeltaAngle(feet[1 - i].yaw, ya + restYaw[1 - i])) * .004f - .01f) Lift(i, 0); }
                }
                else
                {
                    var o = to - f.from; o.y = 0; float dist = o.magnitude, dur = Mathf.Lerp(.34f, .24f, dist * 2); f.q = Mathf.Min(1, f.q + dt / dur); float q = f.q, e = q * q * (3 - 2 * q); to += vel * (1 - q) * dur; to.y = q > .5f ? f.p.y : y0; if (q >= .5f && f.q0 >= 0) { f.q0 = -1; to.y = FloorAt(to, y0); } var np = Vector3.Lerp(f.from, to, e); np.y = q > .5f ? to.y : Mathf.Lerp(f.from.y, y0, q * 2); f.p = np; f.yaw = Mathf.LerpAngle(f.fyaw, ty, e);
                    f.pitch = Mathf.Lerp(f.fpitch, restPitch[i], e) + Mathf.Sin(q * Mathf.PI) * Mathf.Min(16, dist * 60) * (1 - q); f.lift = f.flift * (1 - q) + Mathf.Sin(q * Mathf.PI) * (.022f + Mathf.Min(dist, .5f) * .07f) * U; if (q >= 1) { f.sw = false; f.lift = 0; }
                }
            }
        }
    }
    void Lift(int i, float q0) { ref Foot f = ref feet[i]; f.sw = true; f.from = f.p; f.fyaw = f.yaw; f.q = 0; f.q0 = q0; f.fpitch = f.pitch; f.flift = f.lift; }

    /// Ankle position in the person's own space for a rolled foot: heel up turns about the ball, toes up about the heel.
    Vector3 Ankle(int i, float extra) { ref Foot f = ref feet[i]; float a = (f.pitch + extra) * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), y, z; if (a >= 0) { y = ballY * c + ballZ * s - ballY; z = ballZ + ballY * s - ballZ * c; } else { y = ankle * c - heelZ * s - ankle; z = -heelZ + ankle * s + heelZ * c; } var l = Local(f.p); l.y += ankle + y + f.lift; return l + Quaternion.Euler(0, f.yaw - transform.eulerAngles.y, 0) * new Vector3(0, 0, z); }
    /// Puts the legs under the pelvis: lifts a trailing heel or lowers the hips when a foot would be out of reach, then solves both legs.
    void Legs(float dt, bool snap, bool rightToo)
    {
        float R = legLen * .9975f, drop = 0; Quaternion hq = T[Hips]; Vector3 a0 = Vector3.zero, a1 = Vector3.zero; float e0 = 0, e1 = 0; for (int i = 0; i < 2; i++)
        {
            if (i == 1 && !rightToo) break; ref Foot f = ref feet[i]; Vector3 S = hipT + hq * off[i == 0 ? LUL : RUL], A = Ankle(i, 0); float ex = 0; bool back = A.z < S.z; for (int k = 0; k < 5 && !f.sw && back && (A - S).sqrMagnitude > R * R && f.pitch + ex < 62; k++) { ex += 9; A = Ankle(i, ex); }
            float w = f.sw ? Smooth(.55f, 1, f.q) : 1, dx = A.x - S.x, dz = A.z - S.z, h = R * R - dx * dx - dz * dz, need = S.y - (A.y + Mathf.Sqrt(Mathf.Max(.02f, h))); if (need * w > drop) drop = need * w; if (i == 0) { a0 = A; e0 = ex; } else { a1 = A; e1 = ex; }
        }
        drop = Mathf.Min(drop, .30f * U); dropS = snap || drop > dropS ? drop : Mathf.Lerp(dropS, drop, 1 - Mathf.Exp(-dt * 22)); hipT.y -= dropS; float ya = transform.eulerAngles.y; for (int i = 0; i < 2; i++) { if (i == 1 && !rightToo) break; ref Foot f = ref feet[i]; float pt = f.pitch + (i == 0 ? e0 : e1); LegIK(i == 0, i == 0 ? a0 : a1, pt, Mathf.DeltaAngle(ya, f.yaw), .05f + kneeOut); T[i == 0 ? LTo : RTo] = E(pt > 0 ? -pt * (f.sw ? Mathf.Clamp01(1 - f.q * 2) : 1) : 0, 0, 0); }
    }
    float kneeOut;

    /// Hips, back and arms of the walk or run, blended over the standing pose by gaitW.
    void GaitBody(ref float sx, ref float sy, ref float sz, ref float hYaw, ref float hRoll)
    {
        float w = gaitW, run = gRun, amp = Mathf.Clamp01(gv / 1.1f), a = phase * 6.2832f, s = Mathf.Sin(a - .25f), c = Mathf.Cos(a - .12f), big = Mathf.Clamp(gCyc * .5f / (legLen * .76f), .3f, 1.15f), k = legLen / .78f; big *= big;
        float yw = -.019f * big + .001f + .020f * big * gBob * Mathf.Cos(2 * a - 3.75f), yr = -.062f - .026f * gBob * Mathf.Cos(2 * a - 12.566f * gSt * .5f); hipT.y += Mathf.Lerp(yw, yr, run) * k * w; hipT.x -= s * Mathf.Lerp(.017f + gWide * .12f, .006f, run) * U * amp * w; hipT.z += (Mathf.Lerp(.004f, .02f, run) - Mathf.Cos(2 * a - 1.2f) * .006f * (1 - run)) * w;
        float fw = Mathf.Clamp(Vector3.Dot(vel, transform.forward) / gv, -1, 1), gy = c * Mathf.Lerp(gYaw, 9, run) * amp * fw * w, gr = -s * Mathf.Lerp(gRoll, 3, run) * amp * w; hYaw = Mathf.Lerp(hYaw, 0, w) + gy; hRoll = Mathf.Lerp(hRoll, 0, w) + gr; float turn = Mathf.Clamp(-yawRate * gv * .035f, -9, 9) * w;
        gTy = -c * Mathf.Lerp(gYaw * .85f, 11, run) * amp * fw * w; gTz = (s * 1.2f * amp + turn * .5f) * w; float push = Mathf.Clamp(Vector3.Dot(accel, transform.forward) * 1.5f, -7, 8) * w; sx = Mathf.Lerp(sx, gLean + run * 10 + (crouch ? 18 : 0), w) + push + Mathf.Cos(2 * a - 1) * .9f * w; sy = Mathf.Lerp(sy, 0, w); sz = Mathf.Lerp(sz, 0, w); T[Hips] = E(run * 6 * w + push * .3f, hYaw, hRoll + turn * .5f);
    }
    void GaitArms(float w)
    {
        float run = gRun, amp = Mathf.Clamp01(gv / 1.15f), a = phase * 6.2832f - .30f; for (int i = 0; i < 2; i++)
        {
            bool l = i == 0; float c = Mathf.Cos(a) * (l ? -1 : 1), late = Mathf.Cos(a - .5f) * (l ? -1 : 1), am = Mathf.Lerp(gArm, 40, run) * amp; int j = l ? LUA : RUA; Quaternion q0 = T[j], q1 = T[j + 1], q2 = T[j + 2]; float fwd = c * am * (c > 0 ? .86f : 1.08f) - 3 + run * 3, elbow = Mathf.Lerp(gElbow + 4 + (late > 0 ? late * am * 1.05f : late * 5), 82 + late * 14, run);
            ArmFK(l, 76 - Mathf.Max(gAway, skirtW * .85f) - run * 9 - Mathf.Abs(c) * 1.5f, fwd, elbow, 14 + run * 14, 11 + late * 6); if (w < 1) { T[j] = Quaternion.Slerp(q0, T[j], w); T[j + 1] = Quaternion.Slerp(q1, T[j + 1], w); T[j + 2] = Quaternion.Slerp(q2, T[j + 2], w); }
        }
        if (w > .5f) { float cu = 48 + (seed * 7) % 8 + run * 16, sw = Mathf.Cos(a - .9f) * 5; Fingers(true, cu - sw, 20); Fingers(false, cu + sw, 20); }
    }

    /// Scripts sometimes put a person straight onto a chair or turn them at once: show that as a quick slide or turn (the feet then step along).
    Vector3 parWas, slip, loc0; float parYaw, twist0; Quaternion rot0; bool parOk, eased;
    void Settle(float dt)
    {
        var par = transform.parent; if (!par || isPlayer || dt <= 0) return; Vector3 pos = par.position; float yaw = par.eulerAngles.y; if (!eased) { loc0 = transform.localPosition; rot0 = transform.localRotation; }
        if (parOk && vis && legMode < 2) { var d = pos - parWas; d.y = 0; float m = d.magnitude, dy = Mathf.DeltaAngle(parYaw, yaw); if (m > .8f) { slip = Vector3.zero; twist0 = 0; } else { if (m > .10f && m > 7 * dt) slip -= d; if (Mathf.Abs(dy) > 18 && Mathf.Abs(dy) > 500 * dt) twist0 = Mathf.DeltaAngle(0, twist0 - dy); } }
        parWas = pos; parYaw = yaw; parOk = true; if (slip == Vector3.zero && twist0 == 0) { if (eased) { transform.localPosition = loc0; transform.localRotation = rot0; eased = false; } return; }
        eased = true; slip = Vector3.MoveTowards(slip, Vector3.zero, dt * .85f); twist0 = Mathf.MoveTowards(twist0, 0, dt * 210); transform.localPosition = loc0 + par.InverseTransformVector(slip); transform.localRotation = Quaternion.Euler(0, twist0, 0) * rot0;
    }

    /// Largest speed of a planted foot over the floor, for the tests.
    public bool FootPlanted(int i, out Vector3 sole) { sole = B[i == 0 ? LTo : RTo].position; ref Foot f = ref feet[i]; return !f.sw && f.pitch > -.5f && airW < .1f; }
    public float CycleTime(float v) { return 2 * StepLen(v, Mathf.InverseLerp(2.05f, 2.75f, v)) / v; }
    public float KneeBend(int i) { float a; Vector3 x; B[i == 0 ? LLL : RLL].localRotation.ToAngleAxis(out a, out x); return a; }
}
