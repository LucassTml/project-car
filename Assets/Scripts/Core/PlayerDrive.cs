using UnityEngine;

/// Getting in and out of vehicles, driving input and the driving camera.
public partial class Player
{
    /// For the self-test: look at a point from the seat, with a fixed zoom.
    public float testFov; public void SeatLook(Vector3 w) { var t = car.transform; var d = Quaternion.Inverse(t.rotation) * (w - (car.Moto ? car.lean : t).TransformPoint(car.body.Eye)); lookYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; lookPitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg - 3; }
    float radioT, keepYaw, keepPitch, goBack; bool freeLook; int hand = -1; /// Outside or inside mirror under the crosshair, -1 = none.
    public int aimMirror = -1; public bool MirrorHeld { get { return hand >= 0; } }
    /// Look at a mirror from the seat, hold the left button and move the mouse: the glass turns. Middle button puts it back.
    bool MirrorHand(float mx, float my)
    {
        if (third || car == null || car.body == null || !Gfx.Mirrors) { aimMirror = hand = -1; return false; } if (hand >= 0) { if (!In.GetMouseButton(0)) { hand = -1; return false; } car.TurnMirror(hand, new Vector2(mx, my) * .55f); return true; }
        aimMirror = -1; float best = .1f; for (int i = 0; i < 3; i++) { var r = car.body.mirrors[i]; if (!r || !r.isVisible) continue; var c = r.bounds.center; var v = cam.WorldToViewportPoint(c); if (v.z < .05f) continue; float half = Mathf.Max(r.bounds.extents.magnitude * .8f, .05f) / (v.z * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 2); float d = new Vector2((v.x - .5f) * cam.aspect, v.y - .5f).magnitude; if (d < half && d < best + half) { best = d - half; aimMirror = i; } }
        if (aimMirror < 0) return false; if (In.GetMouseButtonDown(2)) { car.mirrorAim[aimMirror] = Vector2.zero; car.TurnMirror(aimMirror, Vector2.zero); } if (In.GetMouseButtonDown(0)) { hand = aimMirror; Sfx.Play("tick", .5f); return true; } return false;
    }
    float stallT, camYaw, camSway, camDip, hipY, exitT; Vector3 camVel;
    void DriveCam(Vector3 sh)
    {
        var b = car.body; var ct = car.transform; float dt = Mathf.Max(Time.deltaTime, 1e-4f), v = Mathf.Abs(car.speed); Vector3 lv = ct.InverseTransformDirection(car.rb.isKinematic ? Vector3.zero : car.rb.linearVelocity), acc = Vector3.ClampMagnitude((lv - camVel) / dt, 14); camVel = lv; float k = 1 - Mathf.Exp(-dt * 5);
        camSway = Mathf.Lerp(camSway, Mathf.Clamp(car.rb.angularVelocity.y * car.speed * .0035f, -.09f, .09f), k); camDip = Mathf.Lerp(camDip, Mathf.Clamp(-acc.z * .004f, -.05f, .06f), k);
        if (third)
        {
            camYaw = Mathf.LerpAngle(camYaw, ct.eulerAngles.y, 1 - Mathf.Exp(-dt * (4 + v * .22f))); if (Mathf.Abs(Mathf.DeltaAngle(camYaw, ct.eulerAngles.y)) > 70) camYaw = ct.eulerAngles.y; float big = car.Moto ? .72f : Mathf.Max(1, car.def.len / 4.2f); var c = ct.position + Vector3.up * (car.Moto ? 1 : Mathf.Max(1.1f, car.def.hgt * .72f)); var q = Quaternion.Euler(12 + lookPitch * .7f, camYaw + lookYaw, 0); cam.transform.position = c - q * Vector3.forward * (orbit * big + v * .03f); cam.transform.rotation = q; RaycastHit h; if (Physics.Linecast(c, cam.transform.position, out h, 1, QueryTriggerInteraction.Ignore)) cam.transform.position = h.point + h.normal * .15f;
        }
        else
        {
            var eye = b.Eye + new Vector3(-camSway * .5f, -Mathf.Abs(camSway) * .15f, -camDip); var up = car.Moto ? car.lean : ct; cam.transform.position = up.TransformPoint(eye); cam.transform.rotation = ct.rotation * Quaternion.Euler(lookPitch + 3 + camDip * 14, lookYaw, car.Moto ? Mathf.DeltaAngle(0, car.lean.localEulerAngles.z) * .55f : camSway * 16);
        }
        if (car.motor && car.motor.running) sh += Random.insideUnitSphere * (.015f + car.motor.missLevel * .15f + car.motor.knockLevel * .1f); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Zoom > .01f ? WantFov : (third ? 66 : Settings.SeatFov) + Mathf.Clamp(v * (third ? .5f : .22f), 0, third ? 16 : 8) + (car.nitroOn ? 9 : 0), dt * (Zoom > .01f ? 12 : 3.5f)); Vector3 rr, ro; RumbleNow(out rr, out ro); if (!third) cam.transform.position += cam.transform.rotation * ro; cam.transform.rotation *= Quaternion.Euler(sh + rr * (third ? .3f : 1)); if (testFov > 0) cam.fieldOfView = testFov;
    }
    // ------------- driving
    public void Enter(Car c)
    {
        if (held) { Game.I.Say("Largue isso primeiro [G]."); return; } if (c.lifted) { Game.I.Say("Está lá em cima no elevador."); return; } if (TowService.Lock(c) != null) { Game.I.Say("Trancado. A chave do guincho só sai com um chamado aceito.", UI.Yellow); Sfx.Play("clunk", .5f); return; } if (c.job != null && c.job.state == JobState.Waiting) { Game.I.Say("Fale com a dona do carro primeiro."); return; } if (c.fallen) { Game.I.Say("Levante a moto primeiro."); return; }
        car = c; third = thirdCar; ApplyView(); c.driver = this; c.autoBox = auto; c.NewTrip(); cc.enabled = false; lookYaw = 0; lookPitch = 0; camYaw = c.transform.eulerAngles.y; camVel = Vector3.zero; torch.enabled = false; foreach (var a in near) if (a) a.ShowGhosts(null);
        if (body) { body.transform.SetParent(c.Moto ? c.lean : c.transform, false); body.transform.localPosition = c.body.seat + (c.Moto ? new Vector3(0, .02f, -.02f) : new Vector3(0, -.02f, 0)); body.transform.localRotation = Quaternion.Euler(c.Moto ? 6 : 0, 0, 0); body.pose = c.def.kind == Kind.Moto ? Pose.Ride : Pose.Drive; body.speed = 0; } if (!c.Moto) { c.Door(-1, true); StartCoroutine(Shut(c)); } else Sfx.At("clunk", c.transform.position, .4f, 1.4f); if (!c.AllWheels) Game.I.Say(c.Moto ? "Falta roda. Assim só na imaginação." : "Falta coisa nos cantos do carro. Você não vai longe."); else hintT = 14;
    }
    System.Collections.IEnumerator Shut(Car c) { yield return new WaitForSeconds(.55f); if (c) { c.body.Door(-1, false); Sfx.At("clunk", c.transform.position, .5f, .8f); } }
    public void Leave()
    {
        testing = false; var c = car; if (!c) return; c.driver = null; third = false; ApplyView(); c.starterHeld = false; car = null; Vector3 p = c.transform.TransformPoint(new Vector3(-c.def.wid / 2 - .55f, .2f, c.body.seat.z)); if (Physics.CheckSphere(p + Vector3.up * .8f, .3f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) p = c.transform.TransformPoint(new Vector3(c.def.wid / 2 + .55f, .2f, c.body.seat.z)); if (body) { body.transform.SetParent(transform, false); body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.pose = Pose.Idle; } Teleport(p, c.transform.eulerAngles.y); if (!c.Moto) { c.Door(-1, true); StartCoroutine(Shut(c)); }
    }
    float lightT, backT; void Drive(bool busy)
    {
        prompt = ""; if (testing) { throttleIn = tt; brakeIn = tb; steerIn = ts; handIn = thb; car.handOn = false; car.starterHeld = tst; return; } if (busy) { throttleIn = 0; brakeIn = .3f; steerIn = 0; car.starterHeld = false; return; }
        var c = car; float dt = Time.deltaTime, v = In.GetAxisRaw("Vertical"); bool map = WorldMap.Over != null, autoCar = c.autoBox && !c.Moto;
        // fully automatic: forwards with W, S brakes and then reverses, the handbrake comes off by itself
        if (autoCar) { if (v < 0 && c.gear >= 0 && c.speed < .7f) c.gear = -1; else if (v > 0 && c.gear <= 0 && c.speed > -.9f) c.gear = 1; if (c.handOn && v != 0 && c.motor && c.motor.running) c.Hand(false); }
        bool rev = autoCar && c.gear == -1; float gas = Mathf.Max(0, rev ? -v : v), brk = Mathf.Max(0, rev ? v : -v); throttleIn = Mathf.MoveTowards(throttleIn, gas * (rev ? .75f : 1), dt * 3.5f); brakeIn = Mathf.MoveTowards(brakeIn, brk, dt * 5); float h = In.GetAxisRaw("Horizontal"); steerIn = Mathf.MoveTowards(steerIn, h, dt * (h == 0 || h * steerIn < 0 ? 4.4f : 2.6f)); handIn = In.GetKey(KeyCode.Space); if (In.GetKeyDown(KeyCode.C) && !c.Moto && Phone.Ringing == null) c.Hand(!c.handOn); float wh = map ? 0 : In.GetAxis("Mouse ScrollWheel"); if (Mathf.Abs(wh) > .001f) { if (third) orbit = Mathf.Clamp(orbit - wh * 6, 3.2f, 11); else Settings.SeatFov -= wh * 28; }
        if (c.Moto) { if (c.autoBox && c.gear == 0 && v > 0) c.gear = 1; if (v < 0 && c.speed < .35f && c.speed > -1.6f && !c.fallen) { backT += dt; bool down = lookPitch > 16 || third && backT > .5f; if (down) c.Paddle(); else if (backT > .35f) prompt = "Olhe para baixo e segure [S] para voltar com o pé"; } else backT = 0; if (!third && lookPitch > 14 && v >= 0) { var tk = c.TankMouth - cam.transform.position; if (Vector3.Angle(cam.transform.forward, tk) < 15) prompt = "Tanque: " + c.fuel.ToString("F1") + " L de " + c.tankCap + " L, " + c.fuelType; } }
        if (In.GetKeyDown(KeyCode.I)) c.Key(!c.ignitionOn); c.starterHeld = In.GetKey(KeyCode.K); if (c.starterHeld && !c.ignitionOn) c.Key(true); if (In.GetKeyDown(KeyCode.R)) c.Shift(1); if (In.GetKeyDown(KeyCode.F)) c.Shift(-1); if (In.GetKey(KeyCode.L)) { lightT += dt; if (lightT > .45f && lightT - dt <= .45f) c.ToggleFog(); } else { if (lightT > 0 && lightT <= .45f) c.NextLight(); lightT = 0; } if (In.GetKeyDown(KeyCode.Q)) c.ToggleMain(); c.flash = In.GetKey(KeyCode.Q) && c.lightMode < 2; if (In.GetKeyDown(KeyCode.H)) Sfx.At("horn", c.transform.position, 1, c.Moto ? 1.4f : 1); if (In.GetKey(KeyCode.M)) { radioT += dt; if (radioT > .5f && radioT - dt <= .5f) c.RadioOff(); } else { if (radioT > 0 && radioT <= .5f) c.NextTune(); radioT = 0; } if (In.GetKeyDown(KeyCode.N)) { c.wipers = !c.wipers; Sfx.Play("tick"); }
        if (In.GetKeyDown(KeyCode.Z)) c.indicate = c.indicate == -1 ? 0 : -1; if (In.GetKeyDown(KeyCode.X)) c.indicate = c.indicate == 1 ? 0 : 1;
        if (In.GetKeyDown(KeyCode.T)) { auto = c.autoBox = !c.autoBox; Settings.Save(); Game.I.Say(auto ? "Marchas automáticas." : "Marchas manuais: [R] sobe, [F] desce."); } if (In.GetKeyDown(KeyCode.E) && Mathf.Abs(c.speed) < 1.5f) { Leave(); return; } if (c.Flipped) { prompt = Car.FlipSeat; if (In.GetKeyDown(KeyCode.Backspace)) c.Upright(); return; }
        // the key list at the side of the screen (Hud.DriveKeys) says the rest
        if (c.motor && c.motor.running) stallT = 0; else if (!c.ignitionOn || c.starterHeld) prompt = "";
    }
}
