using UnityEngine;

/// Getting in and out of vehicles, driving input and the driving camera.
public partial class Player
{
    float camYaw, camSway, camDip, hipY, exitT; Vector3 camVel;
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
            var eye = b.seat + (car.Moto ? new Vector3(0, .74f, .10f) : new Vector3(0, b.van ? .82f : .70f, b.van ? .05f : -.02f)) + new Vector3(-camSway * .5f, -Mathf.Abs(camSway) * .15f, -camDip); var up = car.Moto ? car.lean : ct; cam.transform.position = up.TransformPoint(eye); cam.transform.rotation = ct.rotation * Quaternion.Euler(lookPitch + 3 + camDip * 14, lookYaw, car.Moto ? Mathf.DeltaAngle(0, car.lean.localEulerAngles.z) * .55f : camSway * 16);
        }
        if (car.motor && car.motor.running) sh += Random.insideUnitSphere * (.015f + car.motor.missLevel * .15f + car.motor.knockLevel * .1f); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Zoom > .01f ? WantFov : Mathf.Max(68, Settings.Fov - 8) + Mathf.Clamp(v * .5f, 0, 16) + (car.nitroOn ? 9 : 0), dt * (Zoom > .01f ? 12 : 3.5f)); cam.transform.rotation *= Quaternion.Euler(sh);
    }
    // ------------- driving
    public void Enter(Car c)
    {
        if (held) { Game.I.Say("Largue isso primeiro [G]."); return; } if (c.lifted) { Game.I.Say("Está lá em cima no elevador."); return; } if (c.job != null && c.job.state == JobState.Waiting) { Game.I.Say("Fale com a dona do carro primeiro."); return; } if (c.fallen) { Game.I.Say("Levante a moto primeiro."); return; }
        car = c; c.driver = this; c.autoBox = auto; c.NewTrip(); cc.enabled = false; lookYaw = 0; lookPitch = 0; camYaw = c.transform.eulerAngles.y; camVel = Vector3.zero; torch.enabled = false; foreach (var a in near) if (a) a.ShowGhosts(null);
        if (body) { body.transform.SetParent(c.Moto ? c.lean : c.transform, false); body.transform.localPosition = c.body.seat + (c.Moto ? new Vector3(0, .02f, -.02f) : new Vector3(0, -.02f, 0)); body.transform.localRotation = Quaternion.Euler(c.Moto ? 6 : 0, 0, 0); body.pose = c.def.kind == Kind.Moto ? Pose.Ride : Pose.Drive; body.speed = 0; } if (!c.Moto) { c.Door(-1, true); StartCoroutine(Shut(c)); } else Sfx.At("clunk", c.transform.position, .4f, 1.4f); if (!c.AllWheels) Game.I.Say(c.Moto ? "Falta roda. Assim só na imaginação." : "Falta coisa nos cantos do carro. Você não vai longe."); else hintT = 14;
    }
    System.Collections.IEnumerator Shut(Car c) { yield return new WaitForSeconds(.55f); if (c) { c.body.Door(-1, false); Sfx.At("clunk", c.transform.position, .5f, .8f); } }
    public void Leave()
    {
        testing = false; var c = car; if (!c) return; c.driver = null; c.starterHeld = false; car = null; Vector3 p = c.transform.TransformPoint(new Vector3(-c.def.wid / 2 - .55f, .2f, c.body.seat.z)); if (Physics.CheckSphere(p + Vector3.up * .8f, .3f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) p = c.transform.TransformPoint(new Vector3(c.def.wid / 2 + .55f, .2f, c.body.seat.z)); if (body) { body.transform.SetParent(transform, false); body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.pose = Pose.Idle; } Teleport(p, c.transform.eulerAngles.y); if (!c.Moto) { c.Door(-1, true); StartCoroutine(Shut(c)); }
    }
    void Drive(bool busy)
    {
        prompt = ""; if (testing) { throttleIn = tt; brakeIn = tb; steerIn = ts; handIn = thb; car.starterHeld = tst; return; } if (busy) { throttleIn = 0; brakeIn = .3f; steerIn = 0; car.starterHeld = false; return; }
        var c = car; float dt = Time.deltaTime, v = In.GetAxisRaw("Vertical"); throttleIn = Mathf.MoveTowards(throttleIn, Mathf.Max(0, v), dt * 3.5f); brakeIn = Mathf.MoveTowards(brakeIn, Mathf.Max(0, -v), dt * 5); float h = In.GetAxisRaw("Horizontal"); steerIn = Mathf.MoveTowards(steerIn, h, dt * (h == 0 || h * steerIn < 0 ? 4.4f : 2.6f)); handIn = In.GetKey(KeyCode.Space);
        if (!c.Moto) { if (c.autoBox && c.gear >= 0 && v < 0 && Mathf.Abs(c.speed) < .6f && c.motor && c.motor.running) c.gear = -1; else if (c.autoBox && c.gear <= 0 && v > 0 && Mathf.Abs(c.speed) < .8f) c.gear = 1; if (c.autoBox && c.gear == -1) { var t = throttleIn; throttleIn = brakeIn; brakeIn = t; } } else { if (c.autoBox && c.gear == 0 && v > 0) c.gear = 1; if (v < 0 && Mathf.Abs(c.speed) < .3f && !c.rb.isKinematic) c.rb.AddForce(-c.transform.forward * 1.6f, ForceMode.Acceleration); }
        if (In.GetKeyDown(KeyCode.I)) { c.ignitionOn = !c.ignitionOn; Sfx.Play("tick"); } c.starterHeld = In.GetKey(KeyCode.K); if (c.starterHeld && !c.ignitionOn) c.ignitionOn = true; if (In.GetKeyDown(KeyCode.R)) c.Shift(1); if (In.GetKeyDown(KeyCode.F)) c.Shift(-1); if (In.GetKeyDown(KeyCode.L)) { c.lights = !c.lights; Sfx.Play("tick"); } if (In.GetKeyDown(KeyCode.H)) Sfx.At("horn", c.transform.position, 1, c.Moto ? 1.4f : 1); if (In.GetKeyDown(KeyCode.M)) c.NextTune(); if (In.GetKeyDown(KeyCode.N)) { c.wipers = !c.wipers; Sfx.Play("tick"); }
        if (In.GetKeyDown(KeyCode.Z)) c.indicate = c.indicate == -1 ? 0 : -1; if (In.GetKeyDown(KeyCode.X)) c.indicate = c.indicate == 1 ? 0 : 1;
        if (In.GetKeyDown(KeyCode.T)) { auto = c.autoBox = !c.autoBox; Game.I.Say(auto ? "Marchas automáticas." : "Marchas manuais: [R] sobe, [F] desce."); } if (In.GetKeyDown(KeyCode.E) && Mathf.Abs(c.speed) < 1.5f) { Leave(); return; } if (In.GetKeyDown(KeyCode.Backspace) && Vector3.Angle(c.transform.up, Vector3.up) > 40) { c.transform.position += Vector3.up; c.transform.rotation = Quaternion.Euler(0, c.transform.eulerAngles.y, 0); }
        if (In.GetKey(KeyCode.E)) return; if (!c.ignitionOn) prompt = "[I] ignição   [segure K] partida   [E] sair"; else if (!(c.motor && c.motor.running)) prompt = "[segure K] partida   [I] desligar a ignição   [E] sair"; else if (hintT > 0) { hintT -= dt; prompt = "[R]/[F] marcha   [T] automático   [Espaço] freio de mão   [L] farol   [Z]/[X] seta   [H] buzina   [M] rádio   [V] câmera"; }
    }
}
