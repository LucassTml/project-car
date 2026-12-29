using UnityEngine;

/// Swimming and riding boats: the parts of the player that belong to the water.
public partial class Player
{
    [System.NonSerialized] public bool Swimming; float air = 1, strokeT, swimV, swimVy, waded, climbT; bool diving, gasp; public float Air01 { get { return air; } } public bool Diving { get { return Swimming && diving; } } const float Eye = 1.22f; /* feet below the surface while floating */
    /// Metres swum so far, for the achievement.
    public static float Swum; public static string SwumText { get { return Mathf.Round(Swum).ToString(); } } public static void SwumLoad(string s) { float v; Swum = s != null && float.TryParse(s, out v) ? v : 0; }
    public void StartSwim() { if (Swimming) return; Swimming = true; diving = false; air = 1; strokeT = 0; swimVy = Mathf.Clamp(vy, -5, 0); vel *= .5f; vy = 0; fallV = 0; cc.height = 1.6f; cc.center = new Vector3(0, .82f, 0); var p = transform.position; Agua.Splash(p, Mathf.Clamp(.5f - swimVy * .28f, .5f, 1.8f)); if (torch.enabled) torch.enabled = false; if (held) Game.I.Say("Nadar com uma mão só cansa mais. E molha a peça.", UI.Yellow); StoryBus.Fire("swim"); }
    void EndSwim() { Swimming = false; diving = false; vy = -1; air = 1; if (third) { third = false; ApplyView(); } if (body) { body.pose = Pose.Idle; body.swim = body.dive = 0; body.transform.localRotation = Quaternion.identity; body.transform.localPosition = Vector3.zero; } wetT = 7; }
    float wetT;
    /// True while the water carries her. Called first thing by Walk.
    bool Swim(bool busy)
    {
        float dt = Mathf.Min(Time.deltaTime, .05f), lv, dep; var p = transform.position; bool water = Agua.At(p, out lv, out dep); float deep = water ? lv - p.y : 0; if (wetT > 0) { wetT -= dt; if (Random.value < dt * 7) Agua.Spray(p + Vector3.up * Random.Range(.4f, 1.1f), Vector3.down * .3f, .3f, .05f, 1); }
        if (!Swimming)
        {
            if (water && dep > 1.32f && deep > 1.08f && cc.enabled) StartSwim(); else { if (water && deep > .06f) { float v = new Vector2(vel.x, vel.z).magnitude, slow = Mathf.Lerp(.95f, .42f, deep / 1.1f); if (cc.isGrounded) { float max = 5.4f * slow; vel = Vector3.ClampMagnitude(new Vector3(vel.x, 0, vel.z), max); } waded += v * dt; if (waded > .95f) { waded = 0; Sfx.Play("slosh", Mathf.Clamp01(.25f + deep * .3f), Random.Range(.9f, 1.15f)); Agua.Foam(p, Vector3.zero, .5f + deep * .5f, 1.4f); Agua.Spray(new Vector3(p.x, lv, p.z), vel * .5f + Vector3.up, .8f, .07f, 3); } } return false; }
        }
        if (!water || dep < 1.16f || cc.isGrounded && deep < 1.1f) { EndSwim(); return false; }
        bool keys = !busy && !testing; float fx = keys ? In.GetAxisRaw("Horizontal") : 0, fz = keys ? In.GetAxisRaw("Vertical") : 0; bool fast = keys && In.GetKey(KeyCode.LeftShift), up = keys && In.GetKey(KeyCode.Space), down = keys && In.GetKey(KeyCode.LeftControl); float head = lv - (p.y + 1.48f); // > 0: head under water
        if (down && !gasp) diving = true; if (diving && head < .06f && !down && !(fz > 0 && pitch > 25 && head > -.05f)) diving = false; if (gasp && head < 0) gasp = false;
        var fwd = diving ? Quaternion.Euler(Mathf.Clamp(pitch, -70, 70), yaw, 0) * Vector3.forward : transform.forward; var mv = Vector3.ClampMagnitude(transform.right * fx + fwd * fz, 1); float tired = Mathf.InverseLerp(70, 97, Game.I.fatigue), sp = (fast ? 2.75f : 1.65f) * (diving ? .92f : 1) * (1 - .35f * tired) * (held ? .7f : 1); Vector3 flat = new Vector3(mv.x, 0, mv.z); vel = Vector3.MoveTowards(vel, flat * sp, dt * (flat.sqrMagnitude > .01f ? 4.2f : 2.1f)); vel.y = 0;
        if (diving) { float w = mv.y * sp + (up || gasp ? 1.7f : 0) - (down ? 1.45f : 0); if (w == 0) w = .16f; swimVy = Mathf.MoveTowards(swimVy, w, dt * 5); if (p.y - Land.Y(p.x, p.z) < .12f && swimVy < 0) swimVy = 0; }
        else { float want = lv - Eye + Mathf.Sin(Time.time * 1.9f) * .022f - (1 - Mathf.Clamp01(vel.magnitude * .6f)) * .02f; float d = want - p.y; swimVy += (d * 26 - swimVy * 6.2f) * dt; swimVy = Mathf.Clamp(swimVy, -4, 2.6f); }
        air = head > .02f ? Mathf.Max(0, air - dt / 28) : Mathf.Min(1, air + dt / 3); if (air <= 0 && !gasp) { gasp = true; Game.I.Say("Ar! Ar! Ar!", UI.Yellow); } if (cc.enabled) cc.Move((vel + Vector3.up * swimVy) * dt);
        float v2 = vel.magnitude; Swum += v2 * dt; if (Swum >= 500 && Swum - v2 * dt < 500) StoryBus.Fire("feat:agua_nado", 1); Game.I.fatigue = Mathf.Min(100, Game.I.fatigue + dt * (v2 > .3f ? fast ? .30f : .13f : .05f)); swimV = Mathf.Lerp(swimV, v2, 1 - Mathf.Exp(-dt * 6)); strokeT += dt * (fast ? 1.35f : .85f) * Mathf.Clamp01(v2 * 1.2f + .25f);
        if (strokeT > 1) { strokeT -= 1; var h = p + transform.forward * .55f + transform.right * (Random.value < .5f ? -.38f : .38f); if (!diving) { if (v2 > .4f) Sfx.Play("slosh", fast ? .55f : .32f, Random.Range(.85f, 1.1f)); Agua.Foam(h, vel * .2f, v2 > .4f ? .75f : .5f, 1.9f, .42f); if (v2 > .4f) { h.y = lv; Agua.Spray(h, transform.forward * 1.2f + Vector3.up * 1.3f, .9f, .08f, fast ? 9 : 5); } } else Agua.Bubble(p + Vector3.up * 1.2f, 3, .3f); }
        // a ledge, a pier or a boat deck ahead: up with Space
        if (!diving && (climbT -= dt) < 0) { climbT = .12f; ledge = Ledge(lv); } if (!diving && ledge.y > -900 && up) { Teleport(ledge, yaw); Swimming = true; EndSwim(); Sfx.Play("splash", .6f, .9f); ledge.y = -999; return true; }
        bob += v2 * dt * .4f; stepD = 0; if (body) { body.speed = 0; body.crouch = false; body.pose = Pose.Swim; body.swim = Mathf.Clamp01(swimV / 1.5f); body.swimFast = fast ? 1 : 0; body.dive = Mathf.MoveTowards(body.dive, diving ? 1 : 0, dt * 2); body.swimPitch = diving ? Mathf.Clamp(-swimVy * 22, -50, 60) : 0; if (third) { var ld = transform.InverseTransformDirection(flat); if (ld.sqrMagnitude > .02f) body.transform.localRotation = Quaternion.Slerp(body.transform.localRotation, Quaternion.LookRotation(ld), dt * 5); } }
        cc.height = 1.6f; dip = dipV = 0; swimHint = ledge.y > -900 ? "[Space] subir aqui" : hintSwim > 0 ? "[Ctrl] mergulhar    [Space] subir    [Shift] nadar forte" : ""; if (keys) hintSwim -= dt; return true;
    }
    Vector3 ledge = new Vector3(0, -999, 0); string swimHint = ""; float hintSwim = 9;
    static readonly RaycastHit[] ledgeHits = new RaycastHit[8];
    /// Solid floor right in front, at most 2.4 m above the water, with room to stand.
    Vector3 Ledge(float lv)
    {
        foreach (float d in new[] { .55f, .95f, 1.35f }) { var o = transform.position + transform.forward * d; o.y = lv + 3; int n = Physics.RaycastNonAlloc(o, Vector3.down, ledgeHits, 3.2f, 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var h = ledgeHits[i]; if (h.normal.y < .7f || h.point.y < lv - .12f || h.point.y > lv + 2.4f || h.collider.GetComponentInParent<Boat>()) continue; if (!Physics.CheckCapsule(h.point + Vector3.up * .42f, h.point + Vector3.up * 1.5f, .26f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) return h.point + Vector3.up * .05f; } } return new Vector3(0, -999, 0);
    }

    /// After a small game: level head, free hands.
    public void RestoreSpot() { pitch = Mathf.Clamp(pitch, -30, 30); vel = Vector3.zero; prompt = ""; }

    // ---------- boats ----------
    float boatYaw;
    public void Board(Boat b)
    {
        if (Driving || Bikes.Riding || Boats.Riding || !b) return; if (held) { Game.I.Say("Largue isso primeiro [G]. O barco já tem peso demais."); return; } if (Swimming) EndSwim(); Boats.Ridden = b; b.Crewed(true); cc.enabled = false; vel = Vector3.zero; vy = 0; torch.enabled = false; prompt = ""; target = null; foreach (var a in near) if (a) a.ShowGhosts(null); lookYaw = 0; lookPitch = 8; boatYaw = b.yaw; third = thirdCar; ApplyView();
        if (body) { body.speed = 0; body.crouch = false; body.pose = b.spec.pose; body.transform.SetParent(b.transform, false); body.transform.localPosition = b.spec.seat; body.transform.localRotation = Quaternion.identity; } Sfx.At("slosh", b.transform.position, .7f); BoatSeat(b); StoryBus.Fire("boat_on:" + b.spec.kind);
    }
    void BoatSeat(Boat b) { transform.SetPositionAndRotation(b.transform.position + b.transform.rotation * new Vector3(0, .1f, b.spec.seat.z), Quaternion.Euler(0, b.yaw + Mathf.Clamp(lookYaw, -150, 150), 0)); yaw = b.yaw + lookYaw; }
    /// Leaves the boat: onto something solid if there is any, else into the water. pos = put her there instead.
    public void Unboard(bool stay = false)
    {
        var b = Boats.Ridden; if (!b) { Boats.Ridden = null; return; } Boats.Ridden = null; b.Crewed(false); third = false; ApplyView(); if (body) { body.transform.SetParent(transform, false); body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.pose = Pose.Idle; } prompt = ""; vel = Vector3.zero; vy = -1; if (stay) { cc.enabled = true; return; }
        float ly = b.yaw + lookYaw; Vector3 best = Vector3.zero; float bd = 1e9f, lv = Agua.Level(b.transform.position); for (int ring = 0; ring < 3; ring++) for (int i = 0; i < 12; i++) { float a = i * 30 * Mathf.Deg2Rad; var o = b.transform.position + b.transform.rotation * new Vector3(Mathf.Sin(a) * (b.spec.W * .5f + .5f + ring * .55f), 0, Mathf.Cos(a) * (b.spec.L * .5f + .3f + ring * .5f)); o.y = lv + 3.2f; int n = Physics.RaycastNonAlloc(o, Vector3.down, ledgeHits, 4.4f, 1, QueryTriggerInteraction.Ignore); for (int k = 0; k < n; k++) { var h = ledgeHits[k]; if (h.normal.y < .7f || h.point.y > lv + 2.3f || h.point.y < lv - .7f || h.collider.GetComponentInParent<Boat>() || Physics.CheckCapsule(h.point + Vector3.up * .42f, h.point + Vector3.up * 1.5f, .26f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) continue; float d = (h.point - b.transform.position).magnitude + Mathf.Max(0, lv - h.point.y) * 1.5f; if (d < bd) { bd = d; best = h.point; } } }
        if (bd < 1e8f) { Teleport(best + Vector3.up * .06f, ly); return; } var w = b.transform.position - b.transform.right * (b.spec.W * .5f + .55f); w.y = Agua.Level(w) - Eye; if (Agua.Depth(w) < 1.3f) w.y = Mathf.Max(w.y, Land.Y(w.x, w.z) + .05f); Teleport(w, ly); if (Agua.Depth(w) > 1.4f) StartSwim();
    }
    void BoatDrive(bool busy)
    {
        var b = Boats.Ridden; if (!b || Driving) { Unboard(true); return; } if (cc.enabled) { var at = transform.position; Unboard(true); Teleport(at, yaw); return; } /* a story put her somewhere else */ float t = 0, s = 0; if (testing) { t = tt - tb; s = ts; } else if (!busy) { t = In.GetAxisRaw("Vertical"); s = In.GetAxisRaw("Horizontal"); } b.Input(t, s, !busy && In.GetKey(KeyCode.LeftShift)); BoatSeat(b); prompt = "";
        if (busy) return; if (In.GetKeyDown(KeyCode.H)) Sfx.At("horn", b.transform.position, .9f, b.spec.kind == "lancha" ? .8f : 1.5f); if (In.GetKeyDown(KeyCode.E) && !Boats.HoldE) { if (Mathf.Abs(b.v) < 3) { Unboard(); return; } Game.I.Say("Tire a mão do acelerador primeiro."); } if ((b.hint -= Time.deltaTime) > 0) prompt = b.spec.kind == "caiaque" ? "[W] [S] motor    [A] [D] virar    [E] descer    [V] ver de fora" : "[W] [S] acelerar e ré    [A] [D] virar    [E] descer    [V] ver de fora    [H] buzina";
    }
    void SwimCam(Vector3 sh)
    {
        var c = transform.position + Vector3.up * (diving ? 1.15f : 1.55f); var q = Quaternion.Euler(diving ? pitch : Mathf.Max(pitch, -8) + 12, yaw, 0); var want = c - q * Vector3.forward * 3.1f; RaycastHit h; if (Physics.Linecast(c, want, out h, 1, QueryTriggerInteraction.Ignore)) want = h.point + h.normal * .15f; if (!diving) want.y = Mathf.Max(want.y, Agua.Level(want) + .3f); else want.y = Mathf.Max(want.y, Land.Y(want.x, want.z) + .2f); cam.transform.SetPositionAndRotation(want, q * Quaternion.Euler(sh)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, WantFov, 1 - Mathf.Exp(-Time.deltaTime * 14));
    }
    void BoatLook(float mx, float my) { float lim = third ? 720 : 150; lookYaw = Mathf.Clamp(lookYaw + mx, -lim, lim); lookPitch = Mathf.Clamp(lookPitch - my, -50, 62); }
    void BoatCam(Vector3 sh)
    {
        var b = Boats.Ridden; if (!b) return; float dt = Time.deltaTime, v = Mathf.Abs(b.v); var t = b.transform; if (third)
        { boatYaw = Mathf.LerpAngle(boatYaw, b.yaw, 1 - Mathf.Exp(-dt * (2.2f + v * .16f))); var c = t.position + Vector3.up * 1.25f; var q = Quaternion.Euler(11 + (lookPitch - 8) * .8f, boatYaw + lookYaw, 0); float od = b.spec.L * .95f + 1.9f; var want = c - q * Vector3.forward * (od + v * .05f); RaycastHit h; if (Physics.Linecast(c + (want - c).normalized * (b.spec.L * .6f + .3f), want, out h, 1, QueryTriggerInteraction.Ignore)) want = h.point + h.normal * .15f; want.y = Mathf.Max(want.y, Agua.Level(want) + .3f); cam.transform.SetPositionAndRotation(want, q * Quaternion.Euler(sh * .3f)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Zoom > .01f ? WantFov : 64 + v * .7f, 1 - Mathf.Exp(-dt * 5)); return; }
        var e = t.eulerAngles; cam.transform.SetPositionAndRotation(t.TransformPoint(b.spec.eye), Quaternion.Euler(Mathf.DeltaAngle(0, e.x) * .55f, b.yaw, Mathf.DeltaAngle(0, e.z) * .5f) * Quaternion.Euler(lookPitch, lookYaw, 0) * Quaternion.Euler(sh)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, WantFov + Mathf.Clamp(v * .6f, 0, 11), 1 - Mathf.Exp(-dt * 5));
    }
    public void BoatView(bool tp, float side = 0, float down = 8) { thirdCar = tp; third = tp; ApplyView(); lookYaw = side; lookPitch = down; } public void SwimView(bool tp) { third = tp; ApplyView(); }
}
