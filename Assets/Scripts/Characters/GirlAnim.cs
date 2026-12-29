using System.Collections.Generic;
using UnityEngine;

/// All movement: Solve() decides target rotations for a pose (hands and feet by IK), Write() blends them onto the bones, then face, eyes and springs.
public partial class Girl
{
    const int Hips = 0, Spine = 1, Chest = 2, UChest = 3, Neck = 4, Head = 5, LSh = 6, LUA = 7, LLA = 8, LHa = 9, RSh = 10, RUA = 11, RLA = 12, RHa = 13, LUL = 14, LLL = 15, LFo = 16, LTo = 17, RUL = 18, RLL = 19, RFo = 20, RTo = 21, NB = 22;
    static readonly string[] BN = { "hips", "spine", "chest", "upperChest", "neck", "head", "leftShoulder", "leftUpperArm", "leftLowerArm", "leftHand", "rightShoulder", "rightUpperArm", "rightLowerArm", "rightHand", "leftUpperLeg", "leftLowerLeg", "leftFoot", "leftToes", "rightUpperLeg", "rightLowerLeg", "rightFoot", "rightToes" };
    static readonly string[] FN = { "Thumb", "Index", "Middle", "Ring", "Little" }, FS = { "Proximal", "Intermediate", "Distal" };
    Transform[] B = new Transform[NB]; readonly Transform[] fing = new Transform[30]; Transform eyeL, eyeR; Vector3 eyeL0, eyeR0; readonly Quaternion[] T = new Quaternion[NB], C1 = new Quaternion[NB], C2 = new Quaternion[NB]; readonly float[] curl = new float[10], curlC = new float[10]; float thumbL, thumbR;
    Vector3 hipRest, hipT; float U, upL, loL, armU, armL, ankle, legLen; readonly Vector3[] off = new Vector3[NB]; Vector3 lastRoot;
    float phase, wSpeed, headY, headX, idleT, blinkT = 1, blink, dbl, gazeT, tick; Vector2 gaze, gazeC, eyeC; int lod, idle, home; bool vis = true; Vector3? camLook; GameObject wrench, phone, broom, brolly, glass; float twitch;

    // -------- personality
    float sway = 1, energy = 1, smile = .28f; static readonly int[] PIdle = { 0, 1, 2 }; int[] idles = PIdle;
    // 14 shades the eyes and looks down the street, 15 pulls the gloves tight
    // idle variants: 0 relaxed, 1 hand on hip, 2 hands clasped in front, 3 holds own arm, 4 arms crossed, 5 checks the watch, 6 stretches, 7 hands behind the back, 8 phone, 9 touches hair, 10 both hands on hips, 11 bounces, 12 thinks, 13 hands in pockets
    void Style()
    {
        switch (id)
        {
            case "hana": idles = new[] { 0, 1, 7, 9, 11, 14, 15 }; home = 0; energy = 1.15f; smile = .4f; break;
            case "akemi": idles = new[] { 4, 1, 12, 5, 14 }; home = 4; sway = .8f; smile = .12f; break;
            case "mika": idles = new[] { 1, 11, 9, 10, 1 }; home = 1; sway = 1.5f; energy = 1.4f; smile = .5f; break;
            case "sakura": idles = new[] { 2, 1, 9, 2 }; home = 2; sway = 1.2f; energy = .75f; smile = .4f; break;
            case "luna": idles = new[] { 3, 7, 12, 0 }; home = 3; energy = .7f; smile = .15f; break;
            case "yuki": idles = new[] { 2, 7, 3, 2 }; home = 2; energy = .9f; smile = .35f; break;
            case "yumi": idles = new[] { 6, 8, 0, 13 }; home = 13; energy = .55f; smile = .1f; break;
            case "bia": idles = new[] { 11, 10, 1, 6 }; home = 10; energy = 1.4f; smile = .5f; break;
            case "nina": idles = new[] { 8, 8, 9, 11 }; home = 8; smile = .4f; break;
            case "duda": idles = new[] { 13, 4, 5, 1 }; home = 1; smile = .3f; break;
            case "rafa": idles = new[] { 13, 10, 11, 6 }; home = 10; energy = 1.2f; smile = .4f; break;
            case "aya": idles = new[] { 4, 1, 4, 5 }; home = 4; energy = .8f; smile = .08f; break;
            case "malu": idles = new[] { 0, 11, 9, 2 }; home = 2; energy = 1.2f; smile = .45f; break;
            case "tereza": case "ped03": idles = new[] { 2, 0, 1 }; home = 2; sway = .6f; energy = .6f; smile = .45f; break;
            case "tiao": case "ped06": case "ped12": idles = new[] { 10, 0, 13, 7 }; home = 10; sway = .5f; energy = .6f; smile = .25f; break;
            case "vo": idles = new[] { 7, 0, 7 }; home = 7; sway = .4f; energy = .5f; smile = .4f; break;
            case "kenji": idles = new[] { 13, 4, 5, 9 }; home = 13; sway = .5f; smile = .22f; break;
            case "cris": idles = new[] { 10, 4, 7, 5 }; home = 10; sway = .8f; smile = .18f; break;
            case "lara": idles = new[] { 10, 1, 0, 9 }; home = 1; smile = .5f; break;
            case "iris": idles = new[] { 3, 12, 2, 8 }; home = 3; energy = .7f; smile = .05f; break;
            case "jo": idles = new[] { 4, 10, 5, 13 }; home = 4; sway = .6f; smile = .3f; break;
            case "carol": idles = new[] { 2, 13, 9, 0 }; home = 13; smile = .45f; break;
            case "helena": idles = new[] { 1, 2, 15, 5 }; home = 1; sway = 1.1f; energy = .75f; smile = .35f; break;
            case "rin": idles = new[] { 13, 4, 15, 14 }; home = 13; sway = .7f; energy = .7f; smile = .04f; break;
            case "mel": idles = new[] { 11, 10, 6, 1 }; home = 10; energy = 1.5f; smile = .55f; break;
            case "valentina": idles = new[] { 1, 2, 5, 8 }; home = 2; sway = 1.2f; energy = 1; smile = .5f; break;
            case "kaori": idles = new[] { 4, 1, 15, 14 }; home = 4; sway = .8f; energy = .8f; smile = .12f; break;
            case "jade": idles = new[] { 11, 13, 9, 8 }; home = 13; sway = 1.4f; energy = 1.1f; smile = .4f; break;
            case "zoe": idles = new[] { 12, 0, 10, 8 }; home = 12; energy = 1.2f; smile = .42f; break;
            case "clara": idles = new[] { 6, 10, 9, 14 }; home = 10; sway = 1.3f; energy = 1.05f; smile = .5f; break;
            default: idles = rig.male ? new[] { 0, 13, 5, 8, 10 } : new[] { 0, 1, 2, 8, 9, 14 }; home = idles[(int)seed % idles.Length]; if (rig.male) sway = .5f; break;
        }
        idle = home; idleT = 5 + seed % 6;
    }
    /// Wide skirts: the arms hang further out, or the fingers come through the cloth.
    float skirtW; static float Skirt(string m) { switch (m) { case "ivete": case "ped03": case "tereza": return 15; case "iris": return 13; case "ligia": case "mika": case "sakura": case "hana_verao": return 10; default: return 0; } }
    void Bones()
    {
        skirtW = Skirt(id == "hana" ? Look.model : id); for (int i = 0; i < NB; i++) B[i] = Bone(BN[i]); for (int s = 0; s < 2; s++) for (int f = 0; f < 5; f++) for (int k = 0; k < 3; k++) fing[s * 15 + f * 3 + k] = Bone((s == 0 ? "left" : "right") + FN[f] + FS[k]); eyeL = Bone("leftEye"); eyeR = Bone("rightEye"); if (eyeL) { eyeL0 = eyeL.localPosition; eyeR0 = eyeR.localPosition; }
        for (int i = 0; i < NB; i++) { T[i] = C1[i] = C2[i] = Quaternion.identity; off[i] = B[i] ? B[i].localPosition : Vector3.zero; } U = rig.height / 1.6f; hipRest = hipT = hipS = off[Hips]; upL = -off[LLL].y; loL = -off[LFo].y; legLen = Mathf.Sqrt(off[LLL].sqrMagnitude) + Mathf.Sqrt(off[LFo].sqrMagnitude); armU = off[LLA].magnitude; armL = off[LHa].magnitude; ankle = hipRest.y + off[LUL].y + off[LLL].y + off[LFo].y; lastRoot = rootWas = transform.position; yawWas = transform.eulerAngles.y; GaitStyle();
    }

    // -------- small maths
    static Quaternion E(float x, float y, float z) { return Quaternion.Euler(x, y, z); }
    void ArmFK(bool left, float lower, float fwd, float elbow, float twist = 0, float hand = 6) { float s = left ? 1 : -1; int i = left ? LUA : RUA; T[i] = E(-fwd, 0, 0) * E(0, 0, s * lower) * E(twist, 0, 0); T[i + 1] = E(0, s * elbow, 0); T[i + 2] = E(0, 0, s * hand); }
    /// Hand to a point in chest space (metres on a 1.6 m person, x+ = her right side for `right` semantics already mirrored by s). hint = where the elbow points; fingers/palm directions orient the hand.
    void ArmIK(bool left, Vector3 p, Vector3 hint, Vector3? fingers = null, Vector3? palm = null, float shrug = 0)
    {
        int i = left ? LUA : RUA; float s = left ? -1 : 1; p.x *= s; hint.x *= s; p *= U; T[i - 1] = E(0, 0, -s * -shrug); Vector3 S = off[i - 1] + T[i - 1] * off[i], d = p - S; float a = armU, b = armL, L = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + .02f, (a + b) * .995f); d.Normalize(); float x = (a * a - b * b + L * L) / (2 * L), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); Vector3 pr = Vector3.ProjectOnPlane(hint, d).normalized;
        Vector3 u = (d * x + pr * h) / a, el = u * a, f = (d * L - el) / b; Vector3 z = Vector3.ProjectOnPlane(f, u); if (z.sqrMagnitude < 1e-4f) z = -pr; z.Normalize(); Vector3 ax = left ? -u : u; Quaternion Q = Quaternion.LookRotation(z, Vector3.Cross(z, ax)), pq = T[i - 1]; T[i] = Quaternion.Inverse(pq) * Q; float e = Vector3.Angle(u, f); T[i + 1] = E(0, left ? e : -e, 0); Quaternion fore = Q * T[i + 1];
        if (fingers.HasValue)
        {
            Vector3 fg = fingers.Value, pm = palm.Value; fg.x *= s; pm.x *= s; fg.Normalize(); Vector3 up = -Vector3.ProjectOnPlane(pm, fg).normalized, hx = left ? -fg : fg; Quaternion hw = Quaternion.LookRotation(Vector3.Cross(hx, up), up); Quaternion l = Quaternion.Inverse(fore) * hw;
            // share the twist between forearm and wrist, then keep the wrist in a human range
            Quaternion tw = new Quaternion(l.x, 0, 0, l.w); float n = Mathf.Sqrt(tw.x * tw.x + tw.w * tw.w); if (n > 1e-4f) { tw.x /= n; tw.w /= n; } else tw = Quaternion.identity; float ang = 2 * Mathf.Atan2(tw.x, tw.w) * Mathf.Rad2Deg; ang = Mathf.DeltaAngle(0, ang); float fa = Mathf.Clamp(ang * .6f, -80, 80); T[i + 1] = T[i + 1] * E(fa, 0, 0); l = E(-fa, 0, 0) * l; T[i + 2] = Quaternion.RotateTowards(Quaternion.identity, l, 78);
        }
        else T[i + 2] = E(0, 0, left ? 6 : -6);
    }
    /// Foot on a point (root space). Hips must be set first.
    void LegIK(bool left, Vector3 foot, float pitch, float turn, float kneeOut = .12f)
    {
        int i = left ? LUL : RUL; float s = left ? -1 : 1; Quaternion hq = T[Hips], ih = Quaternion.Inverse(hq); Vector3 S = hipT + hq * off[i], d = foot - S; float a = off[i + 1].magnitude, b = off[i + 2].magnitude, L = Mathf.Clamp(d.magnitude, .1f, (a + b) * .9985f); d.Normalize(); float x = (a * a - b * b + L * L) / (2 * L), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); Vector3 fw = Quaternion.Euler(0, turn, 0) * new Vector3(s * kneeOut, 0, 1), pr = Vector3.ProjectOnPlane(fw, d); if (pr.sqrMagnitude < 1e-5f) pr = Vector3.up; pr.Normalize();
        Vector3 u = (d * x + pr * h) / a, f = (d * L - u * a) / b; Quaternion Q = Aim(u, pr), K = Aim(f, Vector3.ProjectOnPlane(pr, f).sqrMagnitude > 1e-4f ? pr : fw); T[i] = ih * Q; T[i + 1] = Quaternion.Inverse(Q) * K; T[i + 2] = Quaternion.Inverse(K) * E(pitch, turn, 0); T[i + 3] = E(pitch > 8 ? -(pitch - 8) * .8f : 0, 0, 0);
    }
    static Quaternion Aim(Vector3 down, Vector3 fwd) { return Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, down).normalized, -down); }
    void LegFK(bool left, float fwd, float knee, float outw) { int i = left ? LUL : RUL; T[i] = E(-fwd, 0, left ? -outw : outw); T[i + 1] = E(knee, 0, 0); T[i + 2] = E(Mathf.Clamp(fwd - knee, -30, 30) * .5f, 0, 0); T[i + 3] = Quaternion.identity; }
    void Fingers(bool left, float c, float thumb = -1, float spread = 0) { int o = left ? 0 : 5; for (int k = 0; k < 5; k++) curl[o + k] = k == 0 ? (thumb < 0 ? c * .5f : thumb) : c + (k - 1) * 3f * (c > 2 ? 1 : 0); if (left) thumbL = spread; else thumbR = spread; }
    float N(float f, float o) { return Mathf.PerlinNoise(Time.time * f + seed * 3.1f + o, seed + o) * 2 - 1; }
    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

    // -------- the poses
    void Solve(float dt)
    {
        float t = Time.time + seed, br = Mathf.Sin(t * 1.55f * Mathf.Lerp(.8f, 1.2f, energy - .5f)), slow = N(.13f, 3), sx = 0, sy = 0, sz = 0, hYaw = 0, hRoll = 0; bool sit = pose == Pose.Sit || seated || pose == Pose.Drink, ride = FindCar(dt), fk = ride || pose == Pose.Drive || pose == Pose.Ride || pose == Pose.SitGround || pose == Pose.Swim, move = wSpeed > .12f && !sit && !fk, snap = dt >= .5f; Motion(dt, move); gTy = gTz = 0; kneeOut = 0; hipT = hipRest; T[LSh] = T[RSh] = Quaternion.identity; Fingers(true, 16); Fingers(false, 16); lookX = lookY = 0; hop = 0; crossed = false; gaitOff = Vector3.zero; Pose p = pose; T[Hips] = Quaternion.identity;
        if (!sit && !fk)
        {
            // standing: weight moves from one foot to the other, feet stay planted
            float w = Mathf.Sin(t * .42f + Mathf.Sin(t * .17f) * 2) , k = Mathf.Clamp(w * 1.7f, -1, 1), sh = .021f * sway * U, stance = (rig.male ? .115f : .078f) * U; if (p == Pose.Lean) k = .5f; hipT.x += k * sh; hipT.y -= (.003f + Mathf.Abs(k) * .007f * sway) * U; hRoll = k * 2.6f * sway; hYaw = slow * 3; sz = -k * 2.0f * sway; sy = slow * 3;
            if (p == Pose.Dance) { float d = Mathf.Sin(t * 5.2f); hipT.x += d * .035f; hipT.y -= .03f + .012f * Mathf.Cos(t * 10.4f); hRoll = d * 6; sz = -d * 7; hYaw = Mathf.Sin(t * 2.6f) * 10; }
            if (p == Pose.Cheer || p == Pose.Idle && idle == 11) { float d = Mathf.Abs(Mathf.Sin(t * (p == Pose.Cheer ? 6 : 3.4f))); hipT.y += (p == Pose.Cheer ? .055f : .012f) * d - .015f; }
            if (p == Pose.Bow) { sx = 34; hipT.z -= .07f; } if (p == Pose.Shock) { sx = -9; hipT.z -= .03f; hipT.y -= .02f; } if (p == Pose.Laugh) sx = 7 + 3 * Mathf.Sin(t * 13) * Mathf.Clamp01(Mathf.Sin(t * 1.7f) + .6f); if (p == Pose.Lean) { sx = 16; hipT.z -= .07f; } if (p == Pose.Sweep) { sx = 11; sy = Mathf.Sin(t * 2.3f) * 13; } if (p == Pose.Stretch) sx = -9; if (p == Pose.OpenDoor) { sx = 9; sy = 8; } if (p == Pose.GetOut) { sx = 26; hipT.y -= .20f; hipT.z -= .10f; } if (working) sx = 11;
            if (p == Pose.PickUp) { sx = 42; hipT.y -= .34f * U; hipT.z -= .10f * U; } if (crouch && p != Pose.PickUp) { hipT.y = hipRest.y - .40f * U; hipT.z = -.05f; sx += 16; } T[Hips] = E(0, hYaw, hRoll); bool low = crouch || p == Pose.PickUp; float tw = rig.male ? 14 : 7;
            hop = p == Pose.Cheer ? Mathf.Max(0, hipT.y - hipRest.y - .01f) : 0; restP[0] = new Vector3(-stance, 0, low ? .10f : .012f); restP[1] = new Vector3(stance, 0, low ? -.16f : p == Pose.GetOut ? .16f : -.012f); restYaw[0] = -tw; restYaw[1] = tw + 3; restPitch[0] = hop * 260; restPitch[1] = low ? 42 : hop * 260; if (low) kneeOut = .12f;
            float bodyLag = N(.21f, 9) * 1.5f; sx += bodyLag * .6f; if (gaitW < 1) Arms(p, t, br, k * (1 - gaitW), ref sx, ref sy, ref sz);
            if (gaitW > 0)
            {
                float q = gaitW; Vector3 h0 = hipT; GaitBody(ref sx, ref sy, ref sz, ref hYaw, ref hRoll); gaitOff = hipT - h0; if (p == Pose.Carry) CarryArms(); else if (p == Pose.Phone && q >= 1) { GaitArms(1); PhoneArms(t); } else if (p == Pose.Call && q >= 1) { GaitArms(1); CallArm(); } else if (p == Pose.Umbrella && q >= 1) { GaitArms(1); ArmIK(false, new Vector3(.10f, -.03f, .19f), new Vector3(.5f, -1, -.3f), new Vector3(-.4f, .3f, .9f), new Vector3(-1, .1f, -.2f)); Fingers(false, 62, 30); } else if (p != Pose.Phone && p != Pose.Call && p != Pose.Umbrella) { Quaternion r0 = T[RUA], r1 = T[RLA], r2 = T[RHa]; GaitArms(q); if (p == Pose.Wave && q >= 1) { ArmIK(false, new Vector3(.205f + Mathf.Sin(t * 8.5f) * .035f, .20f, .09f), new Vector3(1, -.7f, -.2f), new Vector3(Mathf.Sin(t * 8.5f) * .5f, 1, .05f), new Vector3(0, 0, 1), 4); Fingers(false, 3, 2, 8); } if (talking > .05f && !isPlayer) Gesture(t, talking * .6f * q); }
            }
        }
        if (bike != null && p == Pose.Ride) BikeSolve(dt, ref sx, ref sy, ref sz);
        else if (p == Pose.Swim) SwimSolve(dt, t, ref sx, ref sy, ref sz);
        else if (ride) RideSolve(dt, t, br, ref sx, ref sy, ref sz);
        else if (sit || p == Pose.SitGround || p == Pose.Drive || p == Pose.Ride)
        {
            switch (p)
            {
                case Pose.Drive: LegFK(true, 74, 46, 6); LegFK(false, 72, 42, 5); hipT = new Vector3(0, .14f * U, -.1f); sx = -9; WheelArms(.26f, .02f, .36f, t); break;
                case Pose.Ride: LegFK(true, 62, 96, 13); LegFK(false, 62, 96, 13); hipT = new Vector3(0, .12f * U, -.06f); sx = 17; WheelArms(.27f, -.13f, .39f, t); break;
                case Pose.SitGround: hipT = new Vector3(0, .10f * U, 0); LegFK(true, 96, 100, 10); LegFK(false, 96, 100, 10); sx = 10; ArmIK(true, new Vector3(.07f, -.18f, .26f), new Vector3(1, -.5f, 0)); ArmIK(false, new Vector3(.07f, -.18f, .26f), new Vector3(1, -.5f, 0)); break;
                default:
                    {
                        hipT = new Vector3(0, .53f * Mathf.Lerp(1, U, .5f), .0f); float cross = !rig.male && ((int)seed & 1) == 0 && p != Pose.Type ? 1 : 0, open = rig.male ? .115f : .055f; T[Hips] = E(-4, slow * 3, 0);
                        if (cross > 0 && legMode == 1 && sitT > 1.1f) { crossed = true; LegFK(false, 98, 62, -15); T[RFo] = E(18, 0, 0); } restP[0] = new Vector3(-open - .01f, 0, .38f * U); restP[1] = new Vector3(open + .01f, 0, .36f * U); restYaw[0] = -5; restYaw[1] = 5; restPitch[0] = restPitch[1] = 0; kneeOut = .2f; sx = 4 + br; sy = slow * 4;
                        if (p == Pose.Sit) { ArmIK(true, new Vector3(.055f, -.245f, .19f), new Vector3(1, -.6f, -.3f), new Vector3(-.5f, -.1f, .9f), new Vector3(0, -1, 0)); ArmIK(false, new Vector3(.045f, -.225f, .21f), new Vector3(1, -.6f, -.3f), new Vector3(-.6f, -.1f, .8f), new Vector3(0, -1, 0)); Fingers(true, 14); Fingers(false, 14); if (talking > .05f) Gesture(t, talking); } else { float q = 0; Arms(p, t, br, 0, ref sx, ref sy, ref q); }
                        break;
                    }
            }
        }
        // rising or sinking (sit down, stand up, out of the car): the trunk leans over the feet
        int mode = fk ? 2 : sit ? 1 : 0; if (snap || legMode < 0) { legMode = mode; legX = 1; sitT = 9; crossWas = crossed; } if (mode != legMode) { sitT = 0; if (mode == 2 || legMode == 2) { Snap8(); if (legMode == 2) { for (int i = 0; i < 2; i++) { ref Foot f = ref feet[i]; var a = B[i == 0 ? LFo : RFo].position; f.p = new Vector3(a.x, a.y - ankle, a.z); f.yaw = transform.eulerAngles.y; f.pitch = f.lift = 0; f.sw = false; } feetOk = true; } } legMode = mode; } if (crossed != crossWas) { crossWas = crossed; Snap8(); } sitT += dt; legX = Mathf.MoveTowards(legX, 1, dt * 2.2f);
        float st = sitT < 1.2f ? .20f : .085f; if (snap || ride) { hipS = hipT; hipV = Vector3.zero; hipQ = T[Hips]; } else { Vector3 go = hipT - gaitOff; hipS = Vector3.SmoothDamp(hipS, go, ref hipV, st, 9, dt); hipT = hipS + gaitOff; Quaternion gq = T[Hips]; hipQ = Quaternion.Slerp(hipQ, gq, 1 - Mathf.Exp(-dt * Mathf.Lerp(sitT < 1.2f ? 7 : 11, 45, gaitW))); T[Hips] = hipQ; if (sitT < 1.2f && mode < 2) sx += Mathf.Clamp(Mathf.Abs(hipV.y) * 26, 0, 32); }
        if (mode < 2) { Feet(snap ? 1 : dt, move); if (hop > 0) feet[0].lift = feet[1].lift = hop; Legs(dt, snap, !crossed); } else { feetOk = false; dropS = 0; }
        // spine: breathing on top, spread over the chain
        float bre = br * (.9f + .3f * energy); T[Spine] = E(sx * .38f, (sy + gTy) * .3f - hYaw * .4f, (sz + gTz) * .4f - hRoll * .55f); T[Chest] = E(sx * .34f + bre * .5f, (sy + gTy) * .4f - hYaw * .3f, (sz + gTz) * .35f - hRoll * .35f); T[UChest] = E(sx * .28f - bre * .45f, (sy + gTy) * .3f - hYaw * .3f, (sz + gTz) * .25f - hRoll * .1f); float sr = 1.2f * br; T[LSh] *= E(0, 0, -sr * .5f); T[RSh] *= E(0, 0, sr * .5f); bodyPitch = sx; bodyYaw = sy;
    }
    float bodyPitch, bodyYaw, lookX, lookY, talking, hop; bool crossed, crossWas; Vector3 gaitOff; void Snap8() { for (int i = 0; i < 8; i++) legSnap[i] = C2[LUL + i]; legX = 0; }
    void CarryArms() { ArmIK(true, new Vector3(.12f, -.13f, .27f), new Vector3(.7f, -1, -.4f), new Vector3(-.35f, .1f, 1), new Vector3(-.6f, .8f, 0)); ArmIK(false, new Vector3(.12f, -.13f, .27f), new Vector3(.7f, -1, -.4f), new Vector3(-.35f, .1f, 1), new Vector3(-.6f, .8f, 0)); Fingers(true, 38); Fingers(false, 38); }
    void WheelArms(float half, float y, float z, float t) { half *= .62f; ArmIK(true, new Vector3(half, y, z), new Vector3(.8f, -1, 0), new Vector3(-.25f, .35f, 1), new Vector3(-.5f, -.6f, .3f)); ArmIK(false, new Vector3(half, y, z), new Vector3(.8f, -1, 0), new Vector3(-.25f, .35f, 1), new Vector3(-.5f, -.6f, .3f)); Fingers(true, 58, 30); Fingers(false, 58, 30); }
    void Hang(bool left, float br, float slow, float k) { float s = left ? 1 : -1; ArmFK(left, (rig.male ? 72 : 75) - skirtW + br * .8f + s * k * 1.5f, 3 + slow * 3, 13, left ? 10 : 10, 5); }
    void PhoneArms(float t) { ArmIK(false, new Vector3(.045f, -.02f, .235f), new Vector3(.5f, -1, .1f), new Vector3(-.35f, .75f, .55f), new Vector3(-.15f, .35f, -1)); Fingers(false, 34, 22); lookX = 24; lookY = 3; }
    void CallArm() { ArmIK(false, new Vector3(.108f, .185f, .055f), new Vector3(.9f, -.8f, .35f), new Vector3(-.12f, .95f, -.2f), new Vector3(-1, -.1f, .1f)); Fingers(false, 42, 12); lookY = 5; }
    /// Hands talk along: amount 0..1
    void Gesture(float t, float a)
    {
        float x = N(.8f, 21), y = N(1.05f, 22), z = N(.7f, 23), q = N(.5f, 24); float up = 0, wide = 1, beat = 0; bool fist = false; float lk = 0;
        switch (emo) { case "Joy": case "Fun": up = .035f; wide = 1.18f; lk = .35f; break; case "Angry": up = .02f; beat = Mathf.Abs(Mathf.Sin(t * 5.2f)) * .06f; fist = true; break; case "Sorrow": case "Shy": up = -.05f; wide = .62f; break; case "Surprised": up = .10f; wide = 1.25f; lk = .8f; break; }   // the mood shapes the hands
        Vector3 r = new Vector3((.135f + x * .05f) * wide, -.10f + up - beat + y * .07f, .205f + z * .05f), l = new Vector3((.13f - z * .05f) * wide, -.12f + up + x * .06f, .20f + y * .05f); Quaternion a0 = T[RUA], a1 = T[RLA], a2 = T[RHa], b0 = T[LUA], b1 = T[LLA], b2 = T[LHa]; a *= Mathf.Clamp01(.55f + energy * .35f);
        ArmIK(false, r, new Vector3(.75f, -1, -.35f), new Vector3(-.15f + x * .3f, .35f + y * .4f, 1), new Vector3(-.55f, .65f + q * .3f, -.25f)); Fingers(false, fist ? 62 : 14 + 14 * q, 6); if (emo == "Angry") curl[6] = 6; T[RUA] = Quaternion.Slerp(a0, T[RUA], a); T[RLA] = Quaternion.Slerp(a1, T[RLA], a); T[RHa] = Quaternion.Slerp(a2, T[RHa], a);
        float m = a * Mathf.Clamp01(.5f + lk + q * 1.4f); ArmIK(true, l, new Vector3(.75f, -1, -.35f), new Vector3(-.15f, .3f + x * .4f, 1), new Vector3(-.55f, .65f, -.25f)); T[LUA] = Quaternion.Slerp(b0, T[LUA], m); T[LLA] = Quaternion.Slerp(b1, T[LLA], m); T[LHa] = Quaternion.Slerp(b2, T[LHa], m);
    }
    static readonly Vector3 Dn = new Vector3(.6f, -1, -.35f);
    void HipHand(bool left) { ArmIK(left, new Vector3(rig.male ? .165f : .148f, -.265f, .035f), new Vector3(1, .05f, -.55f), new Vector3(-.72f, -.35f, .55f), new Vector3(-.65f, -.25f, -.45f), 2); Fingers(left, 24, 34); }
    void Arms(Pose p, float t, float br, float k, ref float sx, ref float sy, ref float sz)
    {
        float slow = N(.16f, 5); if (working && p == Pose.Idle) p = Pose.Work;
        switch (p)
        {
            case Pose.Carry: CarryArms(); sx -= 3; break;
            case Pose.Wave: Hang(true, br, slow, k); ArmIK(false, new Vector3(.205f + Mathf.Sin(t * 8.5f) * .035f, .20f, .09f), new Vector3(1, -.7f, -.2f), new Vector3(Mathf.Sin(t * 8.5f) * .5f, 1, .05f), new Vector3(0, 0, 1), 4); Fingers(false, 3, 2, 8); lookY = 2; sz += 2; break;
            case Pose.Lean: ArmIK(true, new Vector3(.085f, -.215f, .245f), new Vector3(1, -.6f, -.2f), new Vector3(-.85f, 0, .5f), new Vector3(0, -1, 0)); ArmIK(false, new Vector3(.095f, -.21f, .25f), new Vector3(1, -.6f, -.2f), new Vector3(-.8f, 0, .5f), new Vector3(0, -1, 0)); if (talking > .05f) Gesture(t, talking * .7f); break;
            case Pose.Deal: { float d = Mathf.Repeat(t * .55f, 1), g = d < .35f ? Mathf.Sin(d / .35f * Mathf.PI) : 0; ArmIK(true, new Vector3(.055f, -.13f, .20f), Dn, new Vector3(-.75f, .15f, .7f), new Vector3(0, .9f, -.4f)); Fingers(true, 38, 10); ArmIK(false, new Vector3(.03f + g * .10f, -.115f - g * .03f, .20f + g * .15f), Dn, new Vector3(-.6f + g, 0, 1), new Vector3(-.1f, -1, 0)); Fingers(false, 24 - g * 14, 18); sx += 4 + g * 3; lookX = 10; break; }
            case Pose.Dance: { float d = Mathf.Sin(t * 5.2f), c = Mathf.Cos(t * 5.2f); ArmIK(true, new Vector3(.17f + d * .03f, .02f + d * .10f, .16f), new Vector3(1, -.9f, -.2f), new Vector3(-.3f, 1, .2f), new Vector3(-.6f, 0, .6f)); ArmIK(false, new Vector3(.17f - d * .03f, .02f - d * .10f, .16f), new Vector3(1, -.9f, -.2f), new Vector3(-.3f, 1, .2f), new Vector3(-.6f, 0, .6f)); Fingers(true, 40); Fingers(false, 40); lookY = c * 8; break; }
            case Pose.Cheer: ArmIK(true, new Vector3(.23f, .43f, .05f), new Vector3(1, 0, -.1f), new Vector3(.1f, 1, 0), new Vector3(0, 0, 1), 10); ArmIK(false, new Vector3(.23f, .43f, .05f), new Vector3(1, 0, -.1f), new Vector3(.1f, 1, 0), new Vector3(0, 0, 1), 10); Fingers(true, 60, 30); Fingers(false, 60, 30); lookX = -6; break;
            case Pose.Work: { float d = Mathf.Sin(t * 10); ArmIK(true, new Vector3(.075f, -.12f, .285f), Dn, new Vector3(-.2f, 0, 1), new Vector3(-.4f, -1, 0)); ArmIK(false, new Vector3(.065f + d * .02f, -.10f + d * .028f, .30f), Dn, new Vector3(-.2f, .1f, 1), new Vector3(-1, -.2f, 0)); Fingers(true, 40); Fingers(false, 62, 40); lookX = 14; break; }
            case Pose.Phone: Hang(true, br, slow, k); ArmIK(true, new Vector3(-.035f, -.135f, .135f), new Vector3(1, -1, -.3f), new Vector3(-1, .15f, .1f), new Vector3(0, .5f, -.8f)); PhoneArms(t); if (Mathf.Repeat(t, 5) < 3) curl[5] = 22 + Mathf.Abs(Mathf.Sin(t * 7)) * 18; break;
            case Pose.Call: HipHand(true); CallArm(); sz += 2; break;
            case Pose.ArmsCrossed: Cross(); break;
            case Pose.HandsOnHips: HipHand(true); HipHand(false); sx -= 3; break;
            case Pose.Think: ArmIK(true, new Vector3(-.045f, -.125f, .155f), new Vector3(1, -1, -.2f), new Vector3(-1, .1f, .15f), new Vector3(0, .4f, -.8f)); ArmIK(false, new Vector3(.022f, .098f, .150f), new Vector3(.4f, -1, .4f), new Vector3(-.45f, .9f, -.05f), new Vector3(-.3f, -.2f, -1)); Fingers(false, 48, 6); curl[6] = 12; lookX = -5; lookY = 11; break;
            case Pose.Shy: ArmIK(true, new Vector3(.012f, -.235f + br * .003f, .155f), new Vector3(1, -.6f, -.3f), new Vector3(-.55f, -.75f, .35f), new Vector3(-.3f, .2f, -1)); ArmIK(false, new Vector3(.022f, -.225f + br * .003f, .168f), new Vector3(1, -.6f, -.3f), new Vector3(-.55f, -.75f, .35f), new Vector3(-.3f, .2f, -1)); Fingers(true, 26); Fingers(false, 30); lookX = 12; lookY = -9; sy += 5; break;
            case Pose.HandsBehind: Behind(); break;
            case Pose.Talk: Hang(true, br, slow, k); Hang(false, br, slow, k); Gesture(t, 1); break;
            case Pose.Laugh: ArmIK(true, new Vector3(-.01f, -.17f, .135f), new Vector3(1, -.7f, -.2f), new Vector3(-1, 0, .1f), new Vector3(0, 0, -1)); ArmIK(false, new Vector3(.028f, .112f, .165f), new Vector3(.7f, -1, .2f), new Vector3(-.75f, .65f, -.1f), new Vector3(-.1f, 0, -1)); Fingers(false, 26, 8); lookX = 4; break;
            case Pose.Clap: { float d = Mathf.Abs(Mathf.Sin(t * 7)); if (camLook.HasValue) d = .06f; ArmIK(true, new Vector3(.018f + d * .065f, .0f, .20f), new Vector3(1, -.9f, -.2f), new Vector3(-.12f, .85f, .5f), new Vector3(-1, 0, 0)); ArmIK(false, new Vector3(.018f + d * .065f, .0f, .20f), new Vector3(1, -.9f, -.2f), new Vector3(-.12f, .85f, .5f), new Vector3(-1, 0, 0)); Fingers(true, 6); Fingers(false, 6); break; }
            case Pose.Point: HipHand(true); ArmIK(false, new Vector3(.115f, .055f + br * .004f, .255f), new Vector3(.8f, -1, -.2f), new Vector3(-.12f, .8f, .55f), new Vector3(-.8f, -.1f, .5f)); Fingers(false, 72, 44); curl[6] = 2; break;
            case Pose.Shock: ArmIK(true, new Vector3(.115f, .05f, .185f), new Vector3(1, -.8f, -.2f), new Vector3(.1f, 1, 0), new Vector3(-.1f, 0, 1), 9); ArmIK(false, new Vector3(.115f, .05f, .185f), new Vector3(1, -.8f, -.2f), new Vector3(.1f, 1, 0), new Vector3(-.1f, 0, 1), 9); Fingers(true, 4, 2, 9); Fingers(false, 4, 2, 9); break;
            case Pose.Bow: ArmIK(true, new Vector3(.02f, -.25f, .13f), new Vector3(1, -.5f, -.3f), new Vector3(-.4f, -.9f, .2f), new Vector3(0, 0, -1)); ArmIK(false, new Vector3(.02f, -.24f, .14f), new Vector3(1, -.5f, -.3f), new Vector3(-.4f, -.9f, .2f), new Vector3(0, 0, -1)); lookX = 12; break;
            case Pose.Stretch: StretchArms(1); break;
            case Pose.Sweep: { float d = Mathf.Sin(t * 2.3f); ArmIK(false, new Vector3(.02f + d * .05f, .01f, .21f), Dn, new Vector3(-.9f, -.1f, .3f), new Vector3(0, -.3f, -1)); ArmIK(true, new Vector3(.02f - d * .09f, -.215f, .25f), Dn, new Vector3(-.9f, -.1f, .4f), new Vector3(0, -.3f, -1)); Fingers(true, 66, 40); Fingers(false, 66, 40); lookX = 22; lookY = d * 8; break; }
            case Pose.Umbrella: Hang(true, br, slow, k); ArmIK(false, new Vector3(.10f, -.03f, .19f), new Vector3(.5f, -1, -.3f), new Vector3(-.4f, .3f, .9f), new Vector3(-1, .1f, -.2f)); Fingers(false, 62, 30); break;
            case Pose.OpenDoor: Hang(false, br, slow, k); ArmIK(true, new Vector3(.12f, -.14f, .40f), Dn, new Vector3(0, 0, 1), new Vector3(-.3f, -1, .2f)); Fingers(true, 50); lookX = 14; lookY = -10; break;
            case Pose.GetOut: ArmIK(true, new Vector3(.27f, -.02f, .26f), new Vector3(1, -.6f, -.4f), new Vector3(.2f, .3f, 1), new Vector3(0, -.8f, .5f)); ArmIK(false, new Vector3(.18f, -.22f, .16f), new Vector3(1, -.3f, -.7f), new Vector3(0, -.2f, 1), new Vector3(0, -1, 0)); Fingers(true, 44); break;
            case Pose.PickUp: ArmIK(false, new Vector3(.10f, -.36f, .30f), new Vector3(1, -.2f, -.5f), new Vector3(-.1f, -1, .35f), new Vector3(-.4f, 0, -1)); ArmIK(true, new Vector3(.12f, -.27f, .24f), new Vector3(1, -.2f, -.4f), new Vector3(-.3f, -.6f, .7f), new Vector3(0, -1, 0)); Fingers(false, 40, 26); lookX = 22; lookY = 6; break;
            case Pose.Type: { float a = Mathf.Sin(t * 13), c = Mathf.Sin(t * 11 + 2); ArmIK(true, new Vector3(.075f, -.165f + a * .004f, .295f), Dn, new Vector3(-.15f, -.05f, 1), new Vector3(-.1f, -1, .1f)); ArmIK(false, new Vector3(.075f + N(.4f, 31) * .02f, -.165f + c * .004f, .295f), Dn, new Vector3(-.15f, -.05f, 1), new Vector3(-.1f, -1, .1f)); Fingers(true, 20 + a * 9); Fingers(false, 20 + c * 9); lookX = 7; break; }
            case Pose.Drink: { float d = Ease(Mathf.Sin(t * .55f) * 3 - 1.9f); ArmIK(true, new Vector3(.07f, -.225f, .20f), Dn, new Vector3(-.5f, 0, .9f), new Vector3(0, -1, 0)); ArmIK(false, Vector3.Lerp(new Vector3(.125f, -.125f, .275f), new Vector3(.040f, .125f, .185f), d), new Vector3(.9f, -.8f, -.1f), Vector3.Lerp(new Vector3(-.75f, .05f, .7f), new Vector3(-.95f, .45f, .1f), d), Vector3.Lerp(new Vector3(-.6f, 0, -.7f), new Vector3(-.2f, -.1f, -1), d)); Fingers(false, 46, 30); lookX = -d * 9; break; }
            default: Idle(t, br, k, slow, ref sx, ref sy, ref sz); break;
        }
    }
    void Cross() { ArmIK(true, new Vector3(-.088f, -.075f, .150f), new Vector3(1, -.95f, .15f), new Vector3(-.95f, .22f, -.15f), new Vector3(.05f, -.35f, -1)); ArmIK(false, new Vector3(-.075f, -.115f, .172f), new Vector3(1, -.95f, .15f), new Vector3(-.92f, .30f, -.30f), new Vector3(.05f, -.2f, -1)); Fingers(true, 20); Fingers(false, 16, 12); }
    void Behind() { ArmIK(true, new Vector3(.02f, -.255f, -.125f), new Vector3(1, -.4f, -.5f), new Vector3(-.75f, -.6f, .05f), new Vector3(0, .1f, -1)); ArmIK(false, new Vector3(.02f, -.235f, -.14f), new Vector3(1, -.4f, -.5f), new Vector3(-.75f, -.6f, .05f), new Vector3(0, .1f, -1)); }
    void StretchArms(float a) { ArmIK(true, Vector3.Lerp(new Vector3(.2f, -.2f, .1f), new Vector3(.035f, .44f, -.01f), a), new Vector3(1, .2f, -.1f), new Vector3(-.4f, 1, 0), new Vector3(0, .4f, 1), 13 * a); ArmIK(false, Vector3.Lerp(new Vector3(.2f, -.2f, .1f), new Vector3(.035f, .44f, .0f), a), new Vector3(1, .2f, -.1f), new Vector3(-.4f, 1, 0), new Vector3(0, .4f, 1), 13 * a); lookX = -12 * a; }
    void Idle(float t, float br, float k, float slow, ref float sx, ref float sy, ref float sz)
    {
        if (isPlayer) { Hang(true, br, slow, k); Hang(false, br, slow, k); if (toolInHand != Tool.Hands) { ArmIK(false, new Vector3(.15f, -.17f, .20f), Dn, new Vector3(-.1f, .1f, 1), new Vector3(-1, 0, 0)); Fingers(false, 60, 34); } return; }
        switch (idle)
        {
            case 1: HipHand(true); Hang(false, br, slow, k); sz += 1.5f; break;
            case 2: ArmIK(true, new Vector3(.010f, -.215f + br * .003f, .165f), new Vector3(1, -.6f, -.3f), new Vector3(-.75f, -.55f, .35f), new Vector3(-.1f, .3f, -1)); ArmIK(false, new Vector3(.016f, -.205f + br * .003f, .18f), new Vector3(1, -.6f, -.3f), new Vector3(-.75f, -.55f, .35f), new Vector3(-.1f, .3f, -1)); Fingers(true, 24); Fingers(false, 26); break;
            case 3: Hang(false, br, slow, k); ArmIK(true, new Vector3(-.125f, -.125f, .095f), new Vector3(1, -.9f, .1f), new Vector3(-.95f, .1f, -.3f), new Vector3(-.1f, 0, -1)); Fingers(true, 30); lookX = 5; break;
            case 4: Cross(); break;
            case 5: Hang(false, br, slow, k); { float d = Ease(Mathf.Sin((t - idleAt) * .9f) * 2.2f); Hang(true, br, slow, k); Quaternion a = T[LUA], b = T[LLA], c = T[LHa]; ArmIK(true, new Vector3(.0f, -.005f, .19f), new Vector3(1, -.7f, .1f), new Vector3(-1, .12f, .1f), new Vector3(0, -.5f, .8f)); T[LUA] = Quaternion.Slerp(a, T[LUA], d); T[LLA] = Quaternion.Slerp(b, T[LLA], d); T[LHa] = Quaternion.Slerp(c, T[LHa], d); lookX = 22 * d; lookY = -8 * d; } break;
            case 6: { float d = Ease(Mathf.Sin(Mathf.Clamp((t - idleAt) * .8f, 0, 3.14f)) * 1.6f); if (d > .02f) { StretchArms(d); sx -= 8 * d; } else { Hang(true, br, slow, k); Hang(false, br, slow, k); } break; }
            case 7: Behind(); break;
            case 8: ArmIK(true, new Vector3(-.035f, -.135f, .135f), new Vector3(1, -1, -.3f), new Vector3(-1, .15f, .1f), new Vector3(0, .5f, -.8f)); PhoneArms(t); if (Mathf.Repeat(t, 5) < 3) curl[5] = 22 + Mathf.Abs(Mathf.Sin(t * 7)) * 18; break;
            case 9: Hang(true, br, slow, k); { float d = Ease(Mathf.Sin((t - idleAt) * 1.1f) * 2); Hang(false, br, slow, k); Quaternion a = T[RUA], b = T[RLA], c = T[RHa]; ArmIK(false, new Vector3(.118f, .15f + Mathf.Sin(t * 2.2f) * .02f, .065f), new Vector3(1, -.8f, .3f), new Vector3(-.35f, .8f, -.5f), new Vector3(-1, 0, -.1f)); T[RUA] = Quaternion.Slerp(a, T[RUA], d); T[RLA] = Quaternion.Slerp(b, T[RLA], d); T[RHa] = Quaternion.Slerp(c, T[RHa], d); sz -= 2 * d; lookY = -5 * d; } break;
            case 10: HipHand(true); HipHand(false); break;
            case 11: ArmIK(true, new Vector3(.16f, -.20f + br * .01f, .10f), new Vector3(1, -.4f, -.7f), new Vector3(.2f, -.5f, .8f), new Vector3(-.4f, -.6f, -.2f)); ArmIK(false, new Vector3(.16f, -.20f - br * .01f, .10f), new Vector3(1, -.4f, -.7f), new Vector3(.2f, -.5f, .8f), new Vector3(-.4f, -.6f, -.2f)); Fingers(true, 46); Fingers(false, 46); break;
            case 12: ArmIK(true, new Vector3(-.045f, -.125f, .155f), new Vector3(1, -1, -.2f), new Vector3(-1, .1f, .15f), new Vector3(0, .4f, -.8f)); ArmIK(false, new Vector3(.022f, .098f, .150f), new Vector3(.4f, -1, .4f), new Vector3(-.45f, .9f, -.05f), new Vector3(-.3f, -.2f, -1)); Fingers(false, 48, 6); curl[6] = 12; lookX = -4; lookY = 9; break;
            case 13: { float px = rig.male ? .158f : .150f, pz = rig.male ? -.08f : .02f; ArmIK(true, new Vector3(px, -.285f, rig.male ? -.006f : .004f), new Vector3(1, .05f, -.8f), new Vector3(-.10f, -1, pz), new Vector3(-1, 0, .1f)); ArmIK(false, new Vector3(px, -.285f, rig.male ? -.006f : .004f), new Vector3(1, .05f, -.8f), new Vector3(-.10f, -1, pz), new Vector3(-1, 0, .1f)); } Fingers(true, 34); Fingers(false, 34); break;
            case 14: Hang(true, br, slow, k); { float d = Ease(Mathf.Sin((t - idleAt) * .8f) * 2); Hang(false, br, slow, k); Quaternion a = T[RUA], b = T[RLA], c = T[RHa]; ArmIK(false, new Vector3(.072f, .175f, .165f), new Vector3(1, -.3f, .2f), new Vector3(-.95f, .15f, .1f), new Vector3(0, -1, .2f)); T[RUA] = Quaternion.Slerp(a, T[RUA], d); T[RLA] = Quaternion.Slerp(b, T[RLA], d); T[RHa] = Quaternion.Slerp(c, T[RHa], d); lookY = Mathf.Sin((t - idleAt) * .7f) * 34 * d; lookX = -4 * d; } break;   // looks down the street
            case 15: { float d = .5f + .5f * Mathf.Sin(t * 2.1f); ArmIK(true, new Vector3(-.015f, -.12f, .205f), Dn, new Vector3(-.7f, .3f, .7f), new Vector3(0, .9f, -.4f)); ArmIK(false, new Vector3(-.010f + d * .035f, -.085f, .215f), Dn, new Vector3(-.75f, -.1f, .65f), new Vector3(0, -1, .1f)); Fingers(true, 22); Fingers(false, 40); lookX = 18; lookY = -7; } break;   // pulls the gloves tight
            default: Hang(true, br, slow, k); Hang(false, br, -slow, k); break;
        }
        if (talking > .02f && idle != 8) Gesture(t, talking * .85f);
    }
    float idleAt; public void TestIdle(int n) { idle = home = n; idleT = 99; idleAt = Time.time + seed; }

    // -------- blending onto the skeleton
    static Quaternion NL(Quaternion a, Quaternion b, float k) { if (a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0) { b.x = -b.x; b.y = -b.y; b.z = -b.z; b.w = -b.w; } float j = 1 - k; var q = new Quaternion(a.x * j + b.x * k, a.y * j + b.y * k, a.z * j + b.z * k, a.w * j + b.w * k); float n = 1 / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); q.x *= n; q.y *= n; q.z *= n; q.w *= n; return q; }
    int poseWas = -1; float poseT = 9;
    /// 0 right after a change of pose, 1 half a second later: arms start slowly instead of jumping off.
    float Soft(float dt) { int now = (int)pose * 64 + (pose == Pose.Idle ? idle : 0) + (working ? 32 : 0); if (now != poseWas) { poseWas = now; if (!isPlayer) poseT = 0; } poseT += dt; return Ease(poseT / .55f); }
    void Write(float k, float dt)
    {
        bool snap = k >= 1; float fast = Mathf.Max(gaitW, rb_ != null ? .8f : 0), soft = Soft(dt), ka = snap ? 1 : 1 - Mathf.Exp(-dt * Mathf.Lerp(Mathf.Lerp(3.5f, 13, soft), 38, fast)), kb = snap ? 1 : 1 - Mathf.Exp(-dt * Mathf.Lerp(Mathf.Lerp(9, 17, soft), 45, fast)); B[Hips].localPosition = hipT; HeadAim(dt, snap); float lx = Ease(legX);
        for (int i = 0; i < NB; i++) { if (!B[i]) continue; if (i == Hips || i == Neck || i == Head) C1[i] = C2[i] = T[i]; else if (i >= LUL) { if (lx < 1) T[i] = NL(legSnap[i - LUL], T[i], lx); C1[i] = C2[i] = T[i]; } else { C1[i] = NL(C1[i], T[i], ka); C2[i] = snap ? C1[i] : NL(C2[i], C1[i], kb); } B[i].localRotation = C2[i]; }
        if (lod > 1 && !snap) return; bool ch = snap; for (int i = 0; i < 10; i++) { float n = Mathf.Lerp(curlC[i], curl[i], ka); if (Mathf.Abs(n - curlC[i]) > .02f) ch = true; curlC[i] = n; } if (!ch) return;
        for (int s = 0; s < 2; s++) { float g = s == 0 ? 1 : -1; for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) { var tr = fing[s * 15 + f * 3 + j]; if (!tr) continue; float c = curlC[s * 5 + f], sp = s == 0 ? thumbL : thumbR; tr.localRotation = f == 0 ? E(0, g * (j == 0 ? c * .35f - 8 : c * .7f), g * (j == 0 ? 12 : 0)) : E(0, j == 0 ? g * (f - 2.4f) * -(1.6f + sp * .5f) : 0, g * c * (j == 2 ? .65f : 1)); } }
    }
    void HeadAim(float dt, bool snap)
    {
        // where to look: eyes jump first, the head follows softer
        float hy = lookY, hx = lookX - bodyPitch * .55f; Vector3 tg = Vector3.zero; bool look = false; var cam = Game.I && Game.I.player && Game.I.player.cam ? Game.I.player.cam.transform : null; Vector3 me = B[Head].position + Vector3.up * .06f * U;
        if (camLook.HasValue) { tg = camLook.Value; look = true; } else if (lookAt) { tg = lookAt.position; look = true; } else if (lookAtPlayer && cam && !isPlayer && (cam.position - me).sqrMagnitude < 30 && Mathf.Abs(lookX) < 18) { tg = cam.position; look = true; }
        if (isPlayer && cam) hx += Mathf.DeltaAngle(0, cam.eulerAngles.x) * .55f; gazeT -= dt; if (gazeT < 0) { gazeT = Random.Range(.7f, 3.2f); bool away = Random.value < (look ? .25f : .8f); gaze = away ? new Vector2(Random.Range(-1f, 1f) * (look ? 9 : 22), Random.Range(-4f, 5f)) : new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 1f)); }
        float ey = 0, ex = 0; if (look) { var l = transform.InverseTransformDirection(tg - me); float yw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, pt = -Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg; if (Mathf.Abs(yw) < 105) { hy = Mathf.Clamp(yw * .86f, -64, 64); hx += Mathf.Clamp(pt, -28, 30) * .82f; ey = yw - headY; ex = pt - headX; } } else if (!isPlayer) hy += N(.12f, 40) * 16;
        hy -= bodyYaw * .6f; gazeC = Vector2.Lerp(gazeC, gaze, snap ? 0 : 1 - Mathf.Exp(-dt * 22)); if (snap) { headY = hy; headX = hx; } else { float w = 1 - Mathf.Exp(-dt * 5.2f); headY = Mathf.Lerp(headY, hy + gaze.x * .18f, w); headX = Mathf.Lerp(headX, hx + gaze.y * .2f, w); } if (camLook.HasValue) { ey = ex = 0; }
        float tilt = N(.17f, 44) * 2.5f + (emo == "Fun" || emo == "Joy" || emo == "Shy" || emo == "Wink" ? 6 * emoW : 0); T[Neck] = E(headX * .38f, headY * .4f - gTy * .5f, tilt * .4f - gTz * .5f); T[Head] = E(headX * .62f, headY * .6f - gTy * .4f, tilt * .6f - gTz * .4f);
        if (eyeL && lod == 0) { eyeC = new Vector2(Mathf.Clamp(ey + gazeC.x, -13, 13), Mathf.Clamp(ex + gazeC.y, -7, 7)); var q = new Vector3(eyeC.x * .00022f, -eyeC.y * .0002f, 0) * U; eyeL.localPosition = eyeL0 + q; eyeR.localPosition = eyeR0 + q; }
    }

    // -------- face
    static readonly string[] XN = { "Blink", "Blink_L", "Blink_R", "A", "I", "U", "E", "O", "Joy", "Fun", "Angry", "Sorrow", "Surprised", "EyeJoy", "MouthFun", "MouthDown", "BrowSad", "BrowUp", "BrowAngry" }; const int XB = 0, XBL = 1, XBR = 2, XA = 3, XI = 4, XU = 5, XE = 6, XO = 7, XJoy = 8, XFun = 9, XAng = 10, XSor = 11, XSur = 12, XEJ = 13, XMF = 14, XMD = 15, XBS = 16, XBU = 17, XBA = 18;
    readonly int[] xi = new int[19]; readonly float[] xw = new float[19], xo = new float[19]; SkinnedMeshRenderer face; float mouth, mv, vow = .4f; static readonly float[] snd = new float[512];
    void FaceSetup() { for (int i = 0; i < 19; i++) { xi[i] = -1; xo[i] = -1; foreach (var e in rig.exprs) if (e.name == XN[i]) { xi[i] = e.index; face = e.smr; } } }
    public float MouthOpen { get { return mouth; } } public float MouthVowel { get { return vow; } }
    void FaceNow() { FaceTick(0); }
    void FaceTick(float dt)
    {
        if (!face) return; if (talkT > 0) talkT -= dt; float lv = 0; bool sp = voice && voice.isPlaying; if (sp && voice.clip && voice.clip.loadType == AudioClipLoadType.DecompressOnLoad) { var c = voice.clip; int at = Mathf.Min(voice.timeSamples + c.frequency / 40, c.samples - 513); if (at >= 0 && c.channels == 1) c.GetData(snd, at); float q = 1e-9f, h = 0; for (int i = 1; i < 512; i++) { q += snd[i] * snd[i]; float w = snd[i] - snd[i - 1]; h += w * w; } lv = Mathf.Clamp01(Mathf.Sqrt(q / 512) * 5.2f - .05f); if (lv > .06f) vow = Mathf.Lerp(vow, Mathf.Clamp01((Mathf.Sqrt(h / q) - .05f) * 4), 1 - Mathf.Exp(-dt * 20)); } else if (talkT > 0) lv = Mathf.Clamp01(.35f + .65f * Mathf.Sin(Time.time * 15 + Mathf.Sin(Time.time * 6.3f) * 2)) * .75f;
        talking = Mathf.MoveTowards(talking, sp || talkT > 0 ? 1 : 0, dt * 2.5f); mouth = Mathf.Lerp(mouth, lv, 1 - Mathf.Exp(-dt * (lv > mouth ? 34 : 17))); if (dt == 0) mouth = 0; mv += dt * 5.5f;
        blinkT -= dt; if (blinkT < 0) { blink = 1; dbl = Random.value < .18f ? .22f : 0; blinkT = dbl > 0 ? dbl : Random.Range(1.8f, 5.2f); } blink = Mathf.MoveTowards(blink, 0, dt * 6.5f); if (emoT > 0) emoT -= dt; emoW = Mathf.MoveTowards(emoW, emoT > 0 ? 1 : 0, dt * 4.5f); if (emoW <= 0) emo = "";
        for (int i = 0; i < 19; i++) xw[i] = 0; float e = emoW, close = Mathf.Sin(blink * Mathf.PI) + rig.sleepy; float vA = .5f + .5f * Mathf.Sin(mv), vI = .5f + .5f * Mathf.Sin(mv * 1.37f + 1), vO = .5f + .5f * Mathf.Sin(mv * .83f + 2.4f); if (sp) { vA = 1 - Mathf.Abs(vow - .42f) * 1.7f; vI = Mathf.Clamp01(vow * 2 - .9f) * 1.6f; vO = Mathf.Clamp01(1 - vow * 3) * 1.6f; } // recorded voice: dark sound = o/u, middle = a, bright = i/e
       
        switch (emo) { case "Joy": xw[XJoy] = e; close *= 1 - e; break; case "Fun": xw[XFun] = e * .9f; break; case "Angry": xw[XAng] = e * .9f; break; case "Sorrow": xw[XSor] = e * .95f; break; case "Surprised": xw[XSur] = e * .85f; close *= 1 - e; break; case "Wink": xw[XBL] = e; xw[XMF] = e * .9f; xw[XBU] = e * .4f; break; case "Shy": xw[XBS] = e * .7f; xw[XMF] = e * .55f; close += .12f * e; break; case "Smug": xw[XMF] = e * .85f; xw[XBA] = e * .45f; close += .22f * e; break; case "Sleepy": close += .5f * e; xw[XO] = .12f * e; break; }
        float sm = (1 - e) * smile * (isPlayer ? .6f : 1); xw[XMF] += sm * (1 - mouth * .6f); xw[XBU] += talking * .22f * Mathf.Max(0, Mathf.Sin(mv * .31f)); float mj = emo == "Joy" ? .35f : 1; xw[XA] += mouth * (.35f + .5f * vA) * mj; xw[XI] += mouth * .35f * vI * mj; xw[XO] += mouth * .35f * vO * mj; if (pose == Pose.Laugh && emo == "") { xw[XJoy] = .9f; close = 0; } xw[XB] = Mathf.Max(0, close);
        for (int i = 0; i < 19; i++) { if (xi[i] < 0) continue; float w = Mathf.Clamp01(xw[i]); if (Mathf.Abs(w - xo[i]) > .008f) { xo[i] = w; face.SetBlendShapeWeight(xi[i], w * 100); } }
    }

    // -------- springs: hair, skirt, sleeves (one bone write per joint, no other transform traffic)
    struct Joint { public Transform t; public int parent; public Vector3 local, axis, tail, prev; public float len, stiff, grav, drag, rad; public int g; public Quaternion rest, w; public Vector3 pos; }
    Joint[] J; Transform[] jr; int[] jrOf; Vector3[] colP; bool springLive;
    void SpringSetup()
    {
        var l = new List<Joint>(); var rt = new List<Transform>(); var rof = new List<int>(); if (rig.springs != null) for (int gi = 0; gi < rig.springs.Length; gi++) foreach (var r in rig.springs[gi].roots) if (r) AddJoint(r, -1, gi, l, rt, rof); J = l.ToArray(); jr = rt.ToArray(); jrOf = rof.ToArray(); colP = new Vector3[rig.colliders.Length];
    }
    void AddJoint(Transform t, int parent, int gi, List<Joint> l, List<Transform> rt, List<int> rof)
    {
        var g = rig.springs[gi]; Vector3 tail = t.childCount > 0 ? t.GetChild(0).localPosition : t.localPosition.normalized * .05f; if (tail.sqrMagnitude < 1e-7f) tail = Vector3.down * .04f; int root = parent < 0 ? rt.IndexOf(t.parent) : 0; if (parent < 0 && root < 0) { rt.Add(t.parent); root = rt.Count - 1; }
        bool cloth = g.colliders.Length > 0 && g.colliders[0] == 6; l.Add(new Joint { t = t, parent = parent, local = t.localPosition, axis = tail.normalized, len = tail.magnitude, stiff = g.stiff * (cloth ? 1.8f : 1), grav = g.gravity + (cloth ? .1f : .03f), drag = Mathf.Max(g.drag, cloth ? .35f : .25f), rad = g.radius + (cloth ? .024f * U : 0), g = gi, rest = t.localRotation }); rof.Add(root); int me = l.Count - 1; for (int i = 0; i < t.childCount; i++) if (t.GetChild(i).childCount > 0 || t.childCount == 1 && l.Count - me < 9 && t.GetChild(i).childCount > 0) AddJoint(t.GetChild(i), me, gi, l, rt, rof);
    }
    void SpringReset() { if (J == null) return; for (int i = 0; i < J.Length; i++) { ref Joint j = ref J[i]; j.t.localRotation = j.rest; j.tail = j.prev = j.t.TransformPoint(j.axis * j.len); } lastRoot = transform.position; springLive = true; }
    static Vector3[] rp = new Vector3[8]; static Quaternion[] rq = new Quaternion[8];
    void Springs(float dt)
    {
        if (J == null || J.Length == 0) return; var rootNow = transform.position; var rd = rootNow - lastRoot; lastRoot = rootNow; if (rd.sqrMagnitude > .5f) { SpringReset(); return; } rd *= .84f; if (jr.Length > rp.Length) { rp = new Vector3[jr.Length]; rq = new Quaternion[jr.Length]; } for (int i = 0; i < jr.Length; i++) jr[i].GetPositionAndRotation(out rp[i], out rq[i]); var cs = rig.colliders; for (int i = 0; i < cs.Length; i++) colP[i] = cs[i].bone.TransformPoint(cs[i].offset);
        float dd = dt * dt * 60, wind = (Mathf.PerlinNoise(Time.time * .7f, seed) - .4f) * .05f; Vector3 wv = new Vector3(wind, 0, wind * .6f); int steps = 1; _ = steps;
        for (int i = 0; i < J.Length; i++)
        {
            ref Joint j = ref J[i]; Vector3 pp; Quaternion pq; if (j.parent < 0) { pp = rp[jrOf[i]]; pq = rq[jrOf[i]]; } else { pp = J[j.parent].pos; pq = J[j.parent].w; } Vector3 o = pp + pq * j.local; Quaternion rw = pq * j.rest; Vector3 dir = rw * j.axis, tail = j.tail + rd, prev = j.prev + rd; float dr = Mathf.Pow(1 - j.drag, dt * 60); Vector3 next = tail + (tail - prev) * dr + (dir * j.stiff + Vector3.down * j.grav + wv) * dd; Vector3 q = next - o; float m = q.magnitude; next = m > 1e-5f ? o + q * (j.len / m) : o + dir * j.len;
            var cl = rig.springs[j.g].colliders; for (int c = 0; c < cl.Length; c++) { var cp = colP[cl[c]]; float r = cs[cl[c]].radius + j.rad; Vector3 e = next - cp; float s2 = e.sqrMagnitude; if (s2 < r * r && s2 > 1e-8f) { next = cp + e * (r / Mathf.Sqrt(s2)); q = next - o; m = q.magnitude; if (m > 1e-5f) next = o + q * (j.len / m); } }
            j.prev = tail; j.tail = next; j.pos = o; j.w = Quaternion.FromToRotation(dir, next - o) * rw; j.t.localRotation = Quaternion.Inverse(pq) * j.w;
        }
        // verlet memory for the next frame length
        if (dt > 0 && lastDt > 0 && Mathf.Abs(dt - lastDt) > dt * .2f) { float f = dt / lastDt; for (int i = 0; i < J.Length; i++) J[i].prev = J[i].tail - (J[i].tail - J[i].prev) * Mathf.Clamp(f, .4f, 2.5f); } lastDt = dt;
    }
    float lastDt;

    // -------- props that belong to a pose
    void Props()
    {
        bool ph = pose == Pose.Phone || pose == Pose.Call || pose == Pose.Idle && idle == 8 && !isPlayer; if (ph && lod < 2) { if (!phone) phone = MakePhone(); if (!phone.activeSelf) phone.SetActive(true); } else if (phone && phone.activeSelf) phone.SetActive(false);
        bool wr = working || isPlayer && toolInHand == Tool.Wrench && !crouch; if (wr && !wrench) wrench = MakeWrench(); if (wrench && wrench.activeSelf != wr) wrench.SetActive(wr); bool bw = pose == Pose.Sweep; if (bw && !broom) broom = MakeBroom(); if (broom && broom.activeSelf != bw) broom.SetActive(bw); bool um = pose == Pose.Umbrella; if (um && !brolly) brolly = MakeBrolly(); if (brolly && brolly.activeSelf != um) brolly.SetActive(um); bool gl = pose == Pose.Drink; if (gl && !glass) glass = MakeGlass(); if (glass && glass.activeSelf != gl) glass.SetActive(gl);
        if (bw) { Vector3 a = B[RHa].position, b = B[LHa].position; var d = (b - a).normalized; broom.transform.SetPositionAndRotation(a, Quaternion.LookRotation(transform.forward, -d)); }
        if (um) { var hp = B[RHa].TransformPoint(new Vector3(.055f, -.02f, 0)); brolly.transform.SetPositionAndRotation(hp, Quaternion.Slerp(transform.rotation, Quaternion.identity, .2f)); } if (gl) glass.transform.SetPositionAndRotation(B[RHa].TransformPoint(new Vector3(.06f, -.045f, .0f)), Quaternion.Euler(0, transform.eulerAngles.y, 0) * Quaternion.Euler(-Mathf.Clamp(lookX * -5, 0, 50) * -1, 0, 0));
    }
    static readonly Dictionary<string, Material> pm = new Dictionary<string, Material>(); static Material PM(string h) { Material m; if (pm.TryGetValue(h, out m) && m) return m; m = new Material(Kit.Sh("Toon")); m.color = Kit.Hex(h); m.SetFloat("_Cutoff", 0); m.SetFloat("_Outline", .0007f); pm[h] = m; return m; }
    GameObject Prop(Transform p, Vector3 at, string n, Vector3 e = default(Vector3)) { var g = Kit.Node(p, at, n, e); return g; }
    GameObject MakePhone() { var g = Prop(B[RHa], new Vector3(.068f, -.026f, .012f), "phone", new Vector3(0, 0, 0)); var t = g.transform; Kit.Box(t, Vector3.zero, new Vector3(.142f, .009f, .07f), PM(id == "nina" ? "ff8ab8" : "20222a"), false); Kit.Box(t, new Vector3(0, -.0052f, 0), new Vector3(.130f, .001f, .062f), Kit.Glow(Kit.Hex("a8dcff"), .6f), false); return Fin(g); }
    GameObject MakeWrench() { var g = Prop(B[RHa], new Vector3(.07f, -.025f, .02f), "wrench"); var cm = PM("c8d0d8"); Kit.Box(g.transform, new Vector3(0, 0, .06f), new Vector3(.016f, .008f, .17f), cm, false); Kit.Torus(g.transform, new Vector3(0, 0, .155f), .017f, .006f, cm); Kit.Torus(g.transform, new Vector3(0, 0, -.03f), .014f, .005f, cm); return Fin(g); }
    GameObject MakeBroom() { var g = Prop(transform, Vector3.zero, "broom"); var t = g.transform; Kit.Cyl(t, new Vector3(0, -.42f, 0), .0125f, 1.35f, PM("c89a5a")); Kit.Box(t, new Vector3(0, -1.08f, 0), new Vector3(.30f, .05f, .05f), PM("c8302a"), false); Kit.Box(t, new Vector3(0, -1.15f, 0), new Vector3(.31f, .10f, .04f), PM("e8c870"), false); return Fin(g); }
    GameObject MakeBrolly() { var g = Prop(transform, Vector3.zero, "umbrella"); var t = g.transform; string c = new[] { "ff7a9a", "4aa8e0", "f0c040", "5ab87a" }[(int)seed % 4]; Kit.Cyl(t, new Vector3(0, .30f, 0), .008f, .85f, PM("5a4a44")); Kit.Cone(t, new Vector3(0, .74f, 0), .55f, .03f, .20f, PM(c)); Kit.Cyl(t, new Vector3(0, .87f, 0), .006f, .08f, PM("5a4a44")); return Fin(g); }
    GameObject MakeGlass() { var g = Prop(transform, Vector3.zero, "glass"); var t = g.transform; Kit.Cone(t, new Vector3(0, .0f, 0), .026f, .034f, .10f, PM("f0b030")); Kit.Cyl(t, new Vector3(0, .058f, 0), .033f, .018f, PM("fffaf0")); return Fin(g); }
    GameObject Fin(GameObject g) { foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c); Kit.SetLayer(g, gameObject.layer); /* a body that only casts its shadow (first person) must not show the thing in its hand either: that was the second wrench */ if (rends != null) foreach (var r in rends) if (r && r.name != "face") { if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) foreach (var q in g.GetComponentsInChildren<Renderer>()) q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; break; } return g; }

    // -------- frame loop with level of detail
    float acc; int frame;
    public static bool Measure, AllVisible; public static double Cpu; static readonly System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
    void Update() { if (Measure) { sw.Restart(); Tick(); Cpu += sw.Elapsed.TotalMilliseconds; } else Tick(); }
    void LateUpdate() { if (Measure) { sw.Restart(); Late(); Cpu += sw.Elapsed.TotalMilliseconds; } else Late(); }
    void Tick()
    {
        if (Time.timeScale == 0) return; float dt = Time.deltaTime; if ((++frame & 7) == 0 || frame < 3) Level(); Settle(dt); wSpeed = Mathf.Lerp(wSpeed, speed, 1 - Mathf.Exp(-dt * 9)); if (speed == 0 && wSpeed < .08f) wSpeed = 0;
        if (!isPlayer) Room(dt); if (!vis) { phase = Mathf.Repeat(phase + wSpeed * dt / 1.4f, 1); springLive = false; feetOk = false; rootWas = transform.position; return; }
        acc += dt; bool mv = wSpeed > .1f || gaitW > 0, slowPc = Gfx.Quality < 2; float step = lod < 2 ? 0 : mv ? (lod == 2 ? (slowPc ? .030f : 0) : slowPc ? .055f : .030f) : lod == 2 ? .04f : .09f; if (acc < step) return; float d = acc; acc = 0;
        if (!isPlayer && pose == Pose.Idle && wSpeed < .1f) { idleT -= d; if (idleT < 0) { idleT = Random.Range(7f, 15f); idleAt = Time.time + seed; int n = Random.value < .4f ? home : idles[Random.Range(0, idles.Length)]; idle = n; if (n == 6) idleT = 4.6f; } }
        Solve(d); Write(1 - Mathf.Exp(-d * 15), d); if (lod < 2) FaceTick(d); Props(); Lights(d); if (isPlayer) Room(d);
    }
    void Level()
    {
        var cam = Game.I && Game.I.player && Game.I.player.cam && Game.I.player.cam.isActiveAndEnabled ? Game.I.player.cam : Camera.main; if (!cam || isPlayer || AllVisible) { lod = 0; vis = true; return; } float f = cam.fieldOfView / 60, d = Vector3.Distance(cam.transform.position, transform.position) * f; if (cheap) d = Mathf.Max(d * 1.7f, 16); int q = Gfx.Quality; d *= q == 0 || Gfx.Fast == 2 ? 1.8f : q == 1 || Gfx.Fast == 1 ? 1.35f : 1; int n = Lod(d); if (n < lod && Lod(d * 1.06f) >= lod) n = lod; if (n != lod || q != farQ) { bool fr = n == 3 || n == 2 && q == 0; if (fr != far) Far(fr); farQ = q; lod = n; lightDirty = true; } bool v = false; foreach (var r in rends) if (r && r.isVisible) { v = true; break; } vis = v || d < 3 || frame < 20;
    }
    static int Lod(float d) { return d < 7 ? 0 : d < 15 ? 1 : d < 27 ? 2 : 3; }
    bool far; int farQ = -1;
    /// Far away: no outline pass, plain shading and no shadow (both invisible there), saves two draws each.
    static readonly Dictionary<Material, Material> farMat = new Dictionary<Material, Material>(); static readonly Dictionary<Material, Material> nearMat = new Dictionary<Material, Material>();
    void Far(bool on)
    {
        far = on; bool low = Gfx.Quality < 2;
        foreach (var r in rends)
        {
            if (!r) continue; var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) { Material q; if (!m[i]) continue; if (on) { if (nearMat.ContainsKey(m[i])) continue; if (!farMat.TryGetValue(m[i], out q) || !q) { q = new Material(m[i]); q.SetShaderPassEnabled("Always", false); q.SetFloat("_Far", 1); farMat[m[i]] = q; nearMat[q] = m[i]; } m[i] = q; } else if (nearMat.TryGetValue(m[i], out q)) m[i] = q; }
            r.sharedMaterials = m; var sk = r as SkinnedMeshRenderer; if (sk) sk.quality = on && low ? SkinQuality.Bone2 : SkinQuality.Bone4; if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) r.shadowCastingMode = on || r.name == "face" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
    void Late() { if (Time.timeScale == 0 || Time.deltaTime <= 0 || !vis) return; if (lod < 2) { if (!springLive) SpringReset(); Springs(Mathf.Min(Time.deltaTime, .034f)); } else springLive = false; }
}
