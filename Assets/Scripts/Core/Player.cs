using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum Tool { Hands, Wrench, Driver, Light, Scan }

/// Hana: first/third person movement, interaction, tools, carrying, driving input.
public partial class Player : MonoBehaviour
{
    public Camera cam; public CharacterController cc; public Carryable held; public Tool tool; public Car car; public Girl body; [System.NonSerialized] public Photo photo; public Interactable target; [System.NonSerialized] public Hands hands; [System.NonSerialized] public float ratchDir; public Slot targetSlot, ghostSlot; public string prompt = "";
    public float throttleIn, brakeIn, steerIn; public bool handIn, third; public bool Driving { get { return car; } }
    float yaw, pitch, vy, step, shake, lookYaw, lookPitch, hintT, orbit = 5.2f; Light torch; AudioSource ratchet, pour; float pourT; readonly RaycastHit[] hits = new RaycastHit[48]; public float wrenchNm; float bob; public bool thirdCar; public bool auto { get { return Settings.AutoGear; } set { Settings.AutoGear = value; } } ParticleSystem foam;
    readonly List<Assembly> near = new List<Assembly>(); float scanT;

    public static Player Create(Vector3 pos, float yaw)
    {
        var g = new GameObject("Player"); g.layer = 2; g.transform.position = pos; var p = g.AddComponent<Player>(); p.cc = g.AddComponent<CharacterController>(); p.cc.height = 1.6f; p.cc.radius = .27f; p.cc.center = new Vector3(0, .82f, 0); p.cc.stepOffset = .35f; p.cc.slopeLimit = 50; p.yaw = yaw;
        var c = new GameObject("Cam"); c.tag = "MainCamera"; p.cam = c.AddComponent<Camera>(); p.cam.nearClipPlane = .05f; p.cam.farClipPlane = 900; p.cam.fieldOfView = 68; p.cam.allowHDR = true; c.AddComponent<AudioListener>(); Gfx.Setup(p.cam); p.torch = Kit.Lamp(c.transform, new Vector3(.1f, -.1f, .1f), Kit.Hex("fff4dc"), 16, 1.8f); p.torch.type = LightType.Spot; p.torch.spotAngle = 55; p.torch.enabled = false;
        p.body = Girl.Spawn("hana", g.transform, Vector3.zero, 0, Pose.Idle); if (p.body) { p.body.lookAtPlayer = false; p.body.isPlayer = true; } p.hands = Hands.Create(p); p.ApplyView(); return p;
    }
    /// Turns the head towards a point (tests).
    public void LookAt(Vector3 at) { var d = at - (transform.position + Vector3.up * (cc.height - .12f)); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -85, 85); transform.rotation = Quaternion.Euler(0, yaw, 0); }
    public void Teleport(Vector3 pos, float y) { cc.enabled = false; transform.position = pos; yaw = y; pitch = 0; transform.rotation = Quaternion.Euler(0, y, 0); cc.enabled = true; }
    /// 0..1 while the right button zooms in.
    public float Zoom; public float charge; public bool charging; public float WantFov { get { return Mathf.Lerp(Settings.Fov, Settings.Fov * .36f, Mathf.SmoothStep(0, 1, Zoom)); } }
    /// Where the held part goes and why it might not go in yet (shown next to the crosshair).
    public readonly List<string> fitHelp = new List<string>(); public readonly List<Slot> fitSlots = new List<Slot>(); float fitT;
    Vector3 vel; float stepD, fallV, dip, dipV;
    public float Yaw { get { return yaw; } } public float Pitch { get { return pitch; } } public bool TorchOn { get { return torch && torch.enabled; } } public Light Torch { get { return torch; } }
    public void Shake(float v) { shake = Mathf.Max(shake, v); Pad.Kick(v); }
    void ApplyView() { if (body) body.SetHidden(!third); }
    public void TestAim(Assembly a, Vector3 feet, Vector3 at, bool crouch) { near.Clear(); near.Add(a); scanT = 9; transform.position = feet; cc.height = crouch ? .8f : 1.6f; cc.center = new Vector3(0, cc.height / 2 + .02f, 0); var eye = feet + Vector3.up * (cc.height - .12f); var d = at - eye; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -85, 85); transform.rotation = Quaternion.Euler(0, yaw, 0); cam.transform.position = eye; cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0); Interact(); }
    public void ForceView() { ApplyView(); }
    public void SetPitch(float p) { pitch = p; }
    bool testing; float tt, tb, ts; bool tst, thb; public void TestInput(float thr, float brk, float st, bool starter, bool hand = false) { testing = true; tt = thr; tb = brk; ts = st; tst = starter; thb = hand; }
    public void PourSound() { pourT = .2f; }
    /// The bottle in the hand empties into this place (seen and heard).
    public void PourInto(Vector3 at) { var f = held as FluidItem; if (f) PourFx.Pour(f, at); else PourSound(); }

    void Update()
    {
        var gm = Game.I; if (gm.title) return; if (In.GetKeyDown(KeyCode.V) && !gm.Busy && (Driving || Bikes.Riding || Swimming || Boats.Riding)) { third = thirdCar = !third; ApplyView(); } // third person exists only at the wheel
        bool busy = gm.Busy; bool zoomKey = !busy && WorldMap.Over == null && !WorldMap.Point && !held && In.GetMouseButton(1) && !(tool == Tool.Wrench && targetSlot != null && !Driving); Zoom = Mathf.MoveTowards(Zoom, zoomKey ? 1 : 0, Time.deltaTime * 5.5f); if (!busy) Look(); if (Driving) Drive(busy); else if (Boats.Riding) BoatDrive(busy); else if (Bikes.Riding) BikeDrive(busy); else { Walk(busy); if (!busy) { Tools(); Interact(); if (Swimming && prompt == "") prompt = swimHint; } else { prompt = ""; } }
        if (pourT > 0) { pourT -= Time.deltaTime; if (!pour) pour = Sfx.Loop("hiss", transform, Vector3.up, 0); pour.pitch = .35f; } if (pour) pour.volume = pourT > 0 ? .5f : 0;
        if (In.GetKeyDown(KeyCode.B) && !gm.paused) { if (gm.panel is BookPanel) gm.Close(); else if (gm.panel == null) gm.Open(new BookPanel()); }
        if (In.GetKeyDown(KeyCode.P) && !gm.paused && gm.panel == null && !Hud.Hide) { photo = new Photo(); gm.Open(photo); }
    }
    void Look()
    {
        float zs = Mathf.Lerp(1, .38f, Zoom), mx = In.GetAxisRaw("Mouse X") * 1.9f * Settings.Sens * zs, my = In.GetAxisRaw("Mouse Y") * 1.9f * Settings.Sens * zs * (Settings.InvertY ? -1 : 1); if (WorldMap.Over != null || WorldMap.Point) return; if (Driving) { if (MirrorHand(mx, my)) return; bool alt = In.GetKey(KeyCode.LeftAlt); if (alt && !freeLook) { keepYaw = lookYaw; keepPitch = lookPitch; } if (!alt && freeLook) goBack = .5f; freeLook = alt; if (goBack > 0 && !alt) { goBack -= Time.deltaTime; float bk = 1 - Mathf.Exp(-Time.deltaTime * 12); lookYaw = Mathf.Lerp(lookYaw, keepYaw, bk); lookPitch = Mathf.Lerp(lookPitch, keepPitch, bk); if (Mathf.Abs(mx) + Mathf.Abs(my) > .4f) goBack = 0; } float lim = third ? 720 : 165; lookYaw = Mathf.Clamp(lookYaw + mx, -lim, lim); lookPitch = Mathf.Clamp(lookPitch - my, alt ? -60 : -40, alt ? 70 : 50); if (third && !alt) { if (Mathf.Abs(lookYaw) > 190) lookYaw = Mathf.DeltaAngle(0, lookYaw); if (Mathf.Abs(mx) + Mathf.Abs(my) < .01f && Mathf.Abs(car.speed) > 3) { lookYaw = Mathf.Lerp(lookYaw, 0, Time.deltaTime * 1.4f); lookPitch = Mathf.Lerp(lookPitch, 8, Time.deltaTime); } } }
        else if (Boats.Riding) BoatLook(mx, my); else if (Bikes.Riding) BikeLook(mx, my);
        else { yaw += mx; pitch = Mathf.Clamp(pitch - my, -85, 85); transform.rotation = Quaternion.Euler(0, yaw, 0); }
    }
    /// Is there no room to stand up here (under a car, a table, a shelf)?
    bool LowCeiling() { var f = transform.position; return Physics.CheckCapsule(f + Vector3.up * (cc.height - .20f), f + Vector3.up * (1.66f - .24f), .24f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore); }
    void Walk(bool busy)
    {
        if (Swim(busy)) return; // World/AguaNado.cs
        Vector3 mv = Vector3.zero; bool run = false; if (!busy) { mv = transform.right * In.GetAxisRaw("Horizontal") + transform.forward * In.GetAxisRaw("Vertical"); mv = Vector3.ClampMagnitude(mv, 1); run = In.GetKey(KeyCode.LeftShift) && !Tired.Weak; }
        bool crouch = !busy && In.GetKey(KeyCode.LeftControl); if (!crouch && cc.height < 1.58f && LowCeiling()) crouch = true; /* something is right above the head: stay down */ cc.height = Mathf.MoveTowards(cc.height, crouch ? .8f : 1.6f, Time.deltaTime * 4); cc.center = new Vector3(0, cc.height / 2 + .02f, 0);
        float sp = (crouch ? 1.3f : run ? 5.4f : 2.9f) * Mathf.Lerp(1, .7f, Mathf.Clamp01((Game.I.hunger - 80) / 20)) * (held && held.rb && held.rb.mass > 15 ? .7f : 1); vel = Vector3.MoveTowards(vel, mv * sp, Time.deltaTime * (cc.isGrounded ? mv.sqrMagnitude > .01f ? 26 : 32 : 7)); if (cc.isGrounded) { if (fallV < -3.4f) { dipV -= Mathf.Min(1.6f, -fallV * .16f); Sfx.Play("step", 1, .8f); if (hands) hands.Kick(Vector3.down * .5f, new Vector3(60, 0, 0)); } fallV = 0; vy = -2; if (!busy && In.GetKeyDown(KeyCode.Space) && !crouch) vy = 4.4f; } vy -= 13.5f * Time.deltaTime; if (!cc.isGrounded) fallV = Mathf.Min(fallV, vy); if (cc.enabled) cc.Move((vel + Vector3.up * vy) * Time.deltaTime); dipV += (-dip * 150 - dipV * 17) * Time.deltaTime; dip += dipV * Time.deltaTime; if (transform.position.y < -10) Teleport(Layout.Workshop + new Vector3(0, .3f, -3), 0);
        float v = new Vector2(vel.x, vel.z).magnitude; bob += v * Time.deltaTime; if (cc.isGrounded && v > .4f) { stepD += v * Time.deltaTime; if (stepD > (run ? 1.55f : crouch ? .85f : 1.05f)) { stepD = 0; Sfx.Play("step", (run ? 1 : crouch ? .35f : .7f), Random.Range(.93f, 1.07f)); } } if (body) { body.speed = v; body.crouch = crouch; if (photo == null) body.pose = held ? Pose.Carry : Pose.Idle; if (third && v > .1f) { var ld = transform.InverseTransformDirection(mv); body.transform.localRotation = Quaternion.Slerp(body.transform.localRotation, Quaternion.LookRotation(ld), Time.deltaTime * 10); } else if (third) body.transform.localRotation = Quaternion.Slerp(body.transform.localRotation, Quaternion.identity, Time.deltaTime * 2); }
        if (In.GetKeyDown(KeyCode.F) && !busy) { torch.enabled = !torch.enabled; Sfx.Play("click"); }
    }
    void LateUpdate()
    {
        if (!cam) return; if (Game.I.title) return; if (photo != null) { photo.Tick(); return; } shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 1.5f); var sh = Random.insideUnitSphere * shake * 1.8f;
        if (Driving)
        {
            DriveCam(sh);
        }
        else if (Boats.Riding) BoatCam(sh); else if (Swimming && third) SwimCam(sh); else if (Bikes.Riding) BikeCam(sh);
        else
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, WantFov, 1 - Mathf.Exp(-Time.deltaTime * 14)); var eye = transform.position + Vector3.up * (cc.height - .12f + (Settings.HeadBob ? Mathf.Sin(bob * 4.4f) * .014f : 0) + dip * .12f); var q = Quaternion.Euler(pitch, yaw, 0); if (third) { var c = eye + q * new Vector3(.38f, 0, 0); Vector3 want = c - q * Vector3.forward * 2.3f; RaycastHit h; if (Physics.SphereCast(c, .12f, (want - c).normalized, out h, 2.3f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) want = c + (want - c).normalized * Mathf.Max(.2f, h.distance); cam.transform.position = want; } else cam.transform.position = eye; Vector3 rr, ro; RumbleNow(out rr, out ro); cam.transform.position += q * ro; cam.transform.rotation = q * Quaternion.Euler(sh + rr);
        }
        if (held && PourFx.Active && !third) PourFx.Hold(held.transform, cam.transform);
        else if (held)
        {
            var t = held.transform; float near = third ? 0 : .78f; Vector3 p; Quaternion r = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, held is PartItem ? 20 : 0, 0); if (third) p = transform.position + transform.up * 1.02f + (body ? body.transform.forward : transform.forward) * .42f; else p = cam.transform.position + cam.transform.forward * near + cam.transform.right * .24f - cam.transform.up * .3f; // pulled back while a throw is being charged, never through a wall
            float cw = charging ? Mathf.SmoothStep(0, 1, charge) : 0; p -= cam.transform.forward * cw * .22f - cam.transform.up * cw * .10f; RaycastHit wh; if (!third && Physics.SphereCast(cam.transform.position, .10f, (p - cam.transform.position).normalized, out wh, (p - cam.transform.position).magnitude, ~((1 << 2) | (1 << 9) | (1 << 10) | (1 << 11)), QueryTriggerInteraction.Ignore)) p = cam.transform.position + (p - cam.transform.position).normalized * Mathf.Max(.32f, wh.distance);
            if (held is WashKit) p += cam.transform.right * .17f - cam.transform.up * .20f + cam.transform.forward * .06f; if (charging) p += Random.insideUnitSphere * cw * .004f; t.position = Vector3.Lerp(t.position, p, 1 - Mathf.Exp(-Time.deltaTime * 20)); t.rotation = Quaternion.Slerp(t.rotation, r * Quaternion.Euler(-cw * 25, 0, 0), 1 - Mathf.Exp(-Time.deltaTime * 11));
        }
    }

    // ------------- tools and interaction
    void Tools()
    {
        for (int i = 0; i < 5; i++) if (In.GetKeyDown(KeyCode.Alpha1 + i) && (i < 4 || Scanner.Owned)) { if (i == 3) { torch.enabled = !torch.enabled; Sfx.Play("click"); } else { tool = (Tool)i; Sfx.Play("tick"); } }
        if (body) body.toolInHand = held || tool == Tool.Scan ? Tool.Hands : tool;
    }
    void Scan() { scanT -= Time.deltaTime; if (scanT > 0) return; scanT = .4f; near.Clear(); foreach (var a in Assembly.On) { if (Vector3.Distance(a.transform.position, transform.position) < 5.5f) near.Add(a); else a.ShowGhosts(null); } }
    void Interact()
    {
        Scan(); var part = held as PartItem; foreach (var a in near) if (a) a.ShowGhosts(part); ghostSlot = null; target = null; targetSlot = null; prompt = ""; wrenchNm = -1; var ray = new Ray(cam.transform.position, cam.transform.forward); float extra = third ? 2.3f : 0;
        if (part) FitHelp(part); else { fitHelp.Clear(); fitSlots.Clear(); }
        if (part)
        {
            float best = 26; foreach (var a in near) if (a) foreach (var s in a.slots) if (s.ghost) { var v = GhostCentre(s) - ray.origin; if (v.magnitude > 3.6f + extra) continue; float an = Vector3.Angle(ray.direction, v); if (an < best) { best = an; ghostSlot = s; } }
            if (ghostSlot != null) { prompt = "[LMB] Encaixar aqui   <color=#e5daed>" + ghostSlot.asm.Label(ghostSlot) + "</color>"; if (In.GetMouseButtonDown(0) || In.GetKeyDown(KeyCode.E)) { var why = ghostSlot.asm.BlockedInstall(ghostSlot); if (why != null) { Game.I.Say(why, Kit.Hex("ffc27a")); Sfx.Play("clunk", .5f); } else { var s = ghostSlot; held = null; s.asm.ShowGhosts(null); s.asm.Install(part, s); charging = false; charge = 0; Sfx.At("clunk", s.anchor.position); PopIn.On(part); if (AdjustPanel.Has(s.def.fam)) Game.I.Say("Essa peça precisa de regulagem: chave de fenda [3], mire nela e aperte [E].", UI.Yellow); StoryBus.Fire("fit:" + s.def.fam); if (s.def.nm > 0) Game.I.Say("Encaixado, só com os dedos. Agora aperte com a chave [2] até " + s.def.nm.ToString("F0") + " N·m."); if (s.def.fam == "wires" && s.asm is Motor) Game.I.Open(new WirePanel((Motor)s.asm)); } return; } }
        }
        // look for the thing under the crosshair
        // Everything the ray touches down to the first solid surface (and a finger behind it, so flat things lying on a table count); the smallest wins, so a letter beats the bench it lies on.
        int n = Physics.RaycastNonAlloc(ray, hits, 3.2f + extra, ~(1 << 2), QueryTriggerInteraction.Collide); System.Array.Sort(hits, 0, n, HitCmp.I); float bestVol = 1e9f, otherVol = 1e9f, stop = 99; PartItem bp = null; Interactable other = null; float od = 99;
        for (int i = 0; i < n; i++)
        {
            var h = hits[i]; if (h.distance > stop + .10f) break; if (held && h.collider.transform.IsChildOf(held.transform)) continue; if (h.collider.gameObject.layer == 10) continue; var it = h.collider.GetComponentInParent<Interactable>(); var pi = it as PartItem; var bs = h.collider.bounds.size; float vol = bs.x * bs.y * bs.z;
            if (pi && pi.slot != null) { if (!pi.slot.asm.Reach(pi.slot) || Covered(pi.slot)) continue; if (vol < bestVol) { bestVol = vol; bp = pi; } continue; }
            if (it && h.distance - extra < it.Range && !string.IsNullOrEmpty(it.Prompt(this))) { if (vol < otherVol) { other = it; otherVol = vol; od = h.distance; } if (!h.collider.isTrigger) stop = Mathf.Min(stop, h.distance); continue; } if (!h.collider.isTrigger) stop = Mathf.Min(stop, h.distance + (h.collider.GetComponentInParent<Assembly>() ? 1f : 0));
        }
        // nothing exactly under the crosshair: take the closest usable thing within a few centimetres of it
        if (!bp && !other && !part)
        {
            int m = Physics.SphereCastNonAlloc(ray, .09f, hits, Mathf.Min(2.4f + extra, stop + .05f), ~((1 << 2) | (1 << 10)), QueryTriggerInteraction.Collide); float ba = 9;
            for (int i = 0; i < m; i++) { var it = hits[i].collider.GetComponentInParent<Interactable>(); if (!it || it is PartItem && ((PartItem)it).slot != null || held && it == (Interactable)held || string.IsNullOrEmpty(it.Prompt(this))) continue; var cp = hits[i].collider.bounds.ClosestPoint(ray.GetPoint(hits[i].distance)); var v = cp - ray.origin; if (v.magnitude - extra > it.Range) continue; float an = Vector3.Angle(ray.direction, v); if (an < ba) { ba = an; other = it; od = v.magnitude; } }
        }
        bool preferZone = other != null && (held is FluidItem || held && other is Stow.Door || other is CargoDoor || other is OilPlug || other is Dipstick || other is Reservoir || other is Zone && (bp == null || other.GetComponentInParent<Car>() is Car oc && oc.Flipped)); target = bp && !preferZone && !(held && !(held is PartItem)) ? bp : other != null ? other : (Interactable)bp; if (target && !(target == bp && ghostSlot != null)) { var pr = target.Prompt(this); if (ghostSlot == null) prompt = pr ?? ""; }
        if (target is PartItem && ((PartItem)target).slot != null) targetSlot = ((PartItem)target).slot;
        // wrench / screwdriver
        bool ratch = false; if (targetSlot != null && tool == Tool.Wrench && !held) { wrenchNm = targetSlot.torque; if (In.GetMouseButton(0)) { targetSlot.asm.Wrench(targetSlot, 1, Time.deltaTime); ratch = true; ratchDir = 1; } else if (In.GetMouseButton(1)) { targetSlot.asm.Wrench(targetSlot, -1, Time.deltaTime); ratch = true; ratchDir = -1; } } if (!ratch) ratchDir = 0;
        if (body) body.working = ratch;
        if (In.GetKeyDown(KeyCode.E) && target && ghostSlot == null && !(part && held == null)) { var t = target; t.Use(this); } if (In.GetKey(KeyCode.E) && target) target.Hold(this, Time.deltaTime);
        if (In.GetKeyDown(KeyCode.Q)) { var bx = held as BoxItem ?? target as BoxItem; if (bx) { if (held == bx) Drop(); bx.OpenBox(); } }
        if (held) { if (string.IsNullOrEmpty(prompt)) prompt = "Na mão:  " + held.Title + "\n<color=#e5daed>[G] soltar   segure [RMB] para jogar" + (held is BoxItem ? "   [Q] abrir" : "") + "</color>"; if (In.GetKeyDown(KeyCode.G)) { charging = false; charge = 0; Drop(); }
            else if (In.GetMouseButtonDown(1) && !(held is WashKit)) { charging = true; charge = 0; }
            else if (charging && In.GetMouseButton(1)) charge = Mathf.Min(1, charge + Time.deltaTime / 1.15f);
            else if (charging) { var r = held; var tv = ThrowVelocity(r); if (charge > .55f) Voice.React("hana", "throw", null, .7f, 10); charging = false; charge = 0; Drop(true); if (r.rb) { r.rb.linearVelocity = tv; r.rb.angularVelocity = cam.transform.right * 3 + Random.insideUnitSphere * 2; } Sfx.Play("throw"); if (hands) hands.Kick(Vector3.forward * .6f, Vector3.zero); } } else { charging = false; charge = 0; }
        if (held is WashKit && !(target is Stow.Door)) prompt = ((WashKit)held).Tick(this) ?? prompt; if (held is ModItem && !(target is Stow.Door)) FitKit((ModItem)held);
        if (held is ToolItem && In.GetMouseButton(0)) Spray(); else if (foam) { var e = foam.emission; e.rateOverTime = 0; }
        if (!target && !held && n > 0 && In.GetKeyDown(KeyCode.E)) { RaycastHit h; if (Physics.Raycast(ray, out h, 3, 1, QueryTriggerInteraction.Ignore) && Fx.CleanPuddle(h.point)) { Sfx.Play("splash", .4f); Game.I.Say("Limpinho."); } }
    }
    /// Light things fly further; holding the button longer throws harder.
    public Vector3 ThrowVelocity(Carryable c) { float m = c.rb ? c.rb.mass : 1; float top = Mathf.Lerp(17, 4.5f, Mathf.Clamp01(m / 28)); return (cam.transform.forward + Vector3.up * .12f).normalized * Mathf.Lerp(1.6f, top, charge * charge * .6f + charge * .4f) + vel * .6f; }
    /// Says where the part in the hand belongs and what is still in the way.
    void FitHelp(PartItem p)
    {
        fitT -= Time.deltaTime; if (fitT > 0) return; fitT = .3f; fitHelp.Clear(); fitSlots.Clear(); string closed = null, taken = null; var seen = new HashSet<string>();
        foreach (var a in near) if (a) foreach (var s in a.slots)
        {
            if (p.def.fam != s.def.fam) continue; var c = a as Car ?? (a is Motor ? ((Motor)a).car : null); string wh = c ? c.def.name : "motor no cavalete";
            if (p.def.cls != s.def.cls) { if (seen.Add("cls")) fitHelp.Add("Não serve no " + wh + ": essa peça é de outro motor"); continue; }
            if (s.part) { taken = wh; continue; } if (!a.Reach(s)) { closed = c ? (s.def.fam == "exhaust" || s.def.fam == "fueltank" ? "Suba o " + c.def.name + " no elevador para alcançar o lugar" : "Abra " + (c.def.rear ? "a tampa do motor" : "o capô") + " do " + c.def.name) : null; continue; }
            var miss = a.Missing(s); if (miss != null) { if (seen.Add("m" + miss.def.id)) fitHelp.Add("Antes coloque: <b>" + a.Label(miss) + "</b>"); continue; } var cov = a.CoveredBy(s); if (cov != null) { if (seen.Add("c" + cov.def.id)) fitHelp.Add("Tem peça na frente: tire <b>" + a.Label(cov) + "</b>"); fitSlots.Add(s); continue; } fitSlots.Add(s); if (seen.Add("ok")) fitHelp.Insert(0, "O lugar está brilhando no " + wh + ". Mire nele e clique");
        }
        if (fitSlots.Count == 0 && closed != null) fitHelp.Insert(0, closed); if (fitHelp.Count == 0) fitHelp.Add(taken != null ? "O " + taken + " já tem essa peça" : "Leve até um carro ou motor que use essa peça");
    }
    void FitKit(ModItem m)
    {
        Car c = null; float bd = 3.4f; foreach (var q in Car.All) if (q) { float d = Vector3.Distance(q.transform.position, transform.position) - q.def.len / 2 + .6f; if (d < bd) { bd = d; c = q; } } if (!c) { prompt = "Na mão:  " + m.Title + "\n<color=#e5daed>Leve até um carro e segure [E] para instalar</color>"; m.done = 0; return; }
        var why = c.ModBlocked(m.mod); if (why != null) { prompt = m.Title + "\n<color=#ffc27a>" + why + "</color>"; m.done = 0; return; }
        if (In.GetKey(KeyCode.E)) { float o = m.done; m.done += Time.deltaTime / 3.2f; if (Mathf.FloorToInt(o * 9) != Mathf.FloorToInt(m.done * 9)) Sfx.At("bolt", c.transform.position, .8f, Random.Range(.9f, 1.15f)); if (body) body.working = true; if (m.done >= 1) { c.AddMod(m.mod); held = null; Destroy(m.gameObject); return; } } else m.done = Mathf.Max(0, m.done - Time.deltaTime); prompt = (m.done > .01f ? "Instalando " + m.Title + "...  " + Mathf.RoundToInt(m.done * 100) + "%" : "segure [E]  Instalar " + m.Title + " no " + c.def.name);
    }
    /// Walking into loose things pushes them.
    void OnControllerColliderHit(ControllerColliderHit h) { var r = h.collider.attachedRigidbody; if (!r || r.isKinematic || h.moveDirection.y < -.4f || r.mass > 120) return; r.AddForceAtPosition(new Vector3(h.moveDirection.x, .05f, h.moveDirection.z) * vel.magnitude * Mathf.Min(6, r.mass) * .22f, h.point, ForceMode.Impulse); }
    static bool Covered(Slot s) { foreach (var c in s.def.cover) if (s.asm.Has(c)) return true; return false; }
    public static Vector3 GhostPos(Slot s) { return GhostCentre(s); } static Vector3 GhostCentre(Slot s) { var r = s.ghost.GetComponentInChildren<Renderer>(); if (s.def.fam == "wheel" || !r) return s.anchor.position; var b = r.bounds; foreach (var q in s.ghost.GetComponentsInChildren<Renderer>()) b.Encapsulate(q.bounds); return b.center; }
    class HitCmp : IComparer<RaycastHit> { public static readonly HitCmp I = new HitCmp(); public int Compare(RaycastHit a, RaycastHit b) { return a.distance.CompareTo(b.distance); } }
    void Spray()
    {
        if (!foam) { foam = Fx.PS(cam.transform, new Vector3(.2f, -.2f, .5f), false, new Color(1, 1, 1, .7f), .12f, 5, .8f, 6, .1f, 0, 8); foam.transform.localRotation = Quaternion.identity; } var e = foam.emission; e.rateOverTime = 90; PourSound(); foreach (var m in FindObjectsByType<Motor>(FindObjectsSortMode.None)) if (m.onFire && Vector3.Distance(m.transform.position, cam.transform.position) < 4 && Vector3.Angle(cam.transform.forward, m.transform.position - cam.transform.position) < 30) m.fire -= Time.deltaTime * .5f;
    }
    public void Pick(Carryable c) { if (held) return; held = c; c.held = true; if (c.rb) c.rb.isKinematic = true; foreach (var k in c.GetComponentsInChildren<Collider>()) k.enabled = false; Sfx.Play("pickup"); }
    /// Lets go without putting it anywhere: the caller takes over.
    public void Release() { if (!held) return; var c = held; held = null; c.held = false; charging = false; charge = 0; foreach (var a in near) if (a) a.ShowGhosts(null); foreach (var k in c.GetComponentsInChildren<Collider>()) k.enabled = true; }
    public void Drop(bool thrown = false)
    {
        if (!held) return; var c = held; held = null; c.held = false; foreach (var a in near) if (a) a.ShowGhosts(null); foreach (var k in c.GetComponentsInChildren<Collider>()) k.enabled = true; RaycastHit h; if (!thrown) { if (Physics.Raycast(cam.transform.position, cam.transform.forward, out h, 2.2f + (third ? 2.3f : 0), ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore)) { var b = c.GetComponent<BoxCollider>(); c.transform.position = h.point + h.normal * .04f + Vector3.up * (b ? b.size.y / 2 - b.center.y + .02f : .1f); } } if (c.rb) { c.rb.isKinematic = false; c.rb.position = c.transform.position; c.rb.rotation = c.transform.rotation; c.rb.interpolation = RigidbodyInterpolation.Interpolate; c.rb.linearVelocity = Vector3.zero; c.rb.angularVelocity = Vector3.zero; } PartWatch.Dropped(c);
    }
}

/// Keyboard and mouse, with an override so the self-test can press keys.
public static class In
{
    public static bool fake; public static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(), down = new HashSet<KeyCode>(); public static readonly bool[] mb = new bool[3], mbd = new bool[3];
    static bool Mine(KeyCode k) { return UI.Typing && k != KeyCode.Escape && k < KeyCode.Mouse0 && !(k >= KeyCode.F1 && k <= KeyCode.F15); }
    public static bool GetKey(KeyCode k) { return !Mine(k) && (fake ? held.Contains(k) : Input.GetKey(k)); }
    public static bool GetKeyDown(KeyCode k) { return fake ? !Mine(k) && down.Contains(k) : !Mine(k) && Input.GetKeyDown(k); }
    public static bool GetMouseButton(int b) { return fake ? mb[b] : Input.GetMouseButton(b); }
    public static bool GetMouseButtonDown(int b) { return fake ? mbd[b] : Input.GetMouseButtonDown(b); }
    public static float GetAxis(string a) { return fake ? 0 : Input.GetAxis(a); }
    public static float GetAxisRaw(string a) { if (UI.Typing && !a.StartsWith("Mouse")) return 0; return fake ? (a == "Vertical" ? (held.Contains(KeyCode.W) ? 1 : 0) - (held.Contains(KeyCode.S) ? 1 : 0) : a == "Horizontal" ? (held.Contains(KeyCode.D) ? 1 : 0) - (held.Contains(KeyCode.A) ? 1 : 0) : 0) : Input.GetAxisRaw(a); }
}

/// A part that was just fitted settles in with a small bounce.
public class PopIn : MonoBehaviour
{
    float t; Vector3 off; public static void On(PartItem p) { if (!p || !p.Vis) return; var x = p.Vis.gameObject.AddComponent<PopIn>(); x.off = Vector3.up * .05f; x.transform.localPosition += x.off; }
    void Update() { t += Time.deltaTime / .28f; float k = Mathf.Clamp01(t), b = 1 - (1 - k) * (1 - k) * (1 - k); transform.localPosition -= off; off = Vector3.up * .05f * (1 - b) * Mathf.Cos(k * 9); if (k >= 1) { off = Vector3.zero; Destroy(this); return; } transform.localPosition += off; }
}
