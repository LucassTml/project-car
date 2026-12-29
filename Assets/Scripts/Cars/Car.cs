using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A drivable car: body + chassis slots + optionally a Motor in its bay.
public partial class Car : Assembly
{
    public static readonly List<Car> All = new List<Car>();
    public CarDef def; public Motor motor; public CarBody body; public Rigidbody rb; public Job job; public bool owned;
    public float fuel, tankCap = 45, charge = .9f, burnt, throttle, speed, brakeFluid = 1, odo; public string fuelType = "etanol"; public bool ignitionOn, hoodOpen, lifted, starterHeld, autoBox; public int gear; public float steer; /// Handbrake: handOn = left pulled, hand01 = lever position 0 down .. 1 up (animate the lever with it). keyPos: 0 off, 1 on, 2 start.
    public bool handOn; public float hand01; public int KeyPos { get { return starterHeld ? 2 : ignitionOn ? 1 : 0; } } public string livery = "";
    public Player driver; WheelCollider[] wc = new WheelCollider[4]; Transform[] hub = new Transform[4]; static readonly string[] WN = { "wheelFL", "wheelFR", "wheelRL", "wheelRR" };
    float lidA, lidV, wheelW, clutch; ParticleSystem smoke; Light[] beams; AudioSource skid; public Transform bay; Color color; float liftY, baseY;
    /// Pull or release the handbrake (ratchet up, clunk down).
    public void Hand(bool on) { if (handOn == on || Moto) return; handOn = on; Sfx.At(on ? "hand_up" : "hand_down", transform.TransformPoint(new Vector3(0, .5f, body.seat.z)), .9f); StoryBus.Fire(on ? "hand_on" : "hand_off"); }
    /// Turn the key: on lights the panel, off stops the engine.
    public void Key(bool on) { if (ignitionOn == on) return; ignitionOn = on; Sfx.Play(on ? "key_on" : "key_off", .8f); if (!on && motor && motor.running) Sfx.At("engine_off", transform.position, .8f); if (!on) { lightMode = 0; StoryBus.Fire("key_off"); } }
    public static readonly float[] Ratios = { 3.6f, 2.05f, 1.38f, 1.03f, .82f };
    public float WheelR { get { return def.wr; } }
    /// Upgrades fitted to this car: turbo intercooler weber escape suspensao pneus freios nitro leve
    public readonly HashSet<string> mods = new HashSet<string>(); public bool Mod(string id) { return mods.Contains(id); }
    public float dirt, rust; float dirtT; /// Soap and water.
    public void Wash() { dirt = 0; body.Wear(0, rust); }
    public Color Paint { get { return color; } set { color = value; if (body != null) body.paint.color = value; } }
    public bool Moto { get { return def.kind == Kind.Moto; } }
    /// Everything visible hangs on this node; motorcycles lean it, cars keep it still.
    public Transform lean; string W(int i) { return Moto ? (i < 2 ? "wheelFL" : "wheelRL") : WN[i]; }

    public static Car Create(CarDef d, Vector3 pos, float yaw, Color? col = null)
    {
        var g = new GameObject("car_" + d.id); g.SetActive(false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0); var c = g.AddComponent<Car>(); c.def = d; c.color = col ?? d.color; c.fuelType = PartDB.Engines[d.engine].fuel;
        c.rb = g.AddComponent<Rigidbody>(); c.rb.mass = d.mass; c.rb.interpolation = RigidbodyInterpolation.Interpolate; c.rb.isKinematic = true; c.rb.maxDepenetrationVelocity = 2.5f; /* two vehicles that stand inside each other drift apart, they do not explode */ c.Setup(); g.SetActive(true); All.Add(c); c.Shoo(); return c;
    }
    void Setup()
    {
        lean = Kit.Node(transform, Vector3.zero, "lean").transform; body = new CarBody(def, WheelR); body.Build(Moto ? lean : transform, color); foreach (var k in GetComponentsInChildren<Collider>()) DestroyImmediate(k); AddSlots(PartDB.CarSlots(def)); var L = def; if (Moto) foreach (var s in slots) s.anchor.SetParent(lean, false);
        var spec = PartDB.Engines[L.engine]; Vector3 bp, br; float bs; Swap.Pose(L, out bp, out br, out bs); bay = Kit.Node(transform, bp, "bay", br).transform; bay.localScale = Vector3.one * bs; if (Moto) { bay.SetParent(lean, false); bay.localPosition = new Vector3(0, L.wr - .10f, .02f); bay.localRotation = Quaternion.identity; bay.localScale = Vector3.one * (spec.n > 1 ? .92f : 1); } bool swapBay = L.stock != null;
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * (Moto ? .24f : L.wid / 2 - .115f), wz = (i < 2 ? L.wb / 2 : -L.wb / 2) + L.ax; var g = Kit.Node(transform, new Vector3(x, WheelR + .1f, wz), "wc" + i); var w = g.AddComponent<WheelCollider>(); w.radius = WheelR; w.mass = Moto ? 6 : def.mass > 1350 && (def.kind == Kind.Van || def.body == "pickup") ? def.mass * .04f : 18; /* light wheels under a heavy lorry spin up and stop again at every step: that was the endless tyre squeal of the tow truck */ w.suspensionDistance = .2f; w.forceAppPointDistance = .1f; var sp = w.suspensionSpring; sp.spring = def.mass * 27; sp.damper = def.mass * 2.5f; sp.targetPosition = .5f; w.suspensionSpring = sp; if (!Moto) { var ff = w.forwardFriction; ff.extremumSlip = .26f; ff.extremumValue = 1; ff.asymptoteSlip = .85f; ff.asymptoteValue = .66f; w.forwardFriction = ff; ff = w.sidewaysFriction; ff.extremumSlip = .17f; ff.extremumValue = 1; ff.asymptoteSlip = .62f; ff.asymptoteValue = .74f; w.sidewaysFriction = ff; } /* grip builds up, peaks and fades: slides can be felt and caught */ w.ConfigureVehicleSubsteps(5, 12, 15); wc[i] = w; hub[i] = this[W(i)].anchor; hub[i].localPosition = new Vector3(Moto ? 0 : x, WheelR, wz);
        }
        var c = Kit.Node(transform, Vector3.zero, "col"); var b = c.AddComponent<BoxCollider>(); b.center = new Vector3(0, .58f + (L.wr - .29f), 0); b.size = new Vector3(L.wid - .06f, .62f, L.len - .02f); if (Moto) { b.center = new Vector3(0, .62f, 0); b.size = new Vector3(.36f, .62f, L.len - .3f); } else if (L.body != "roadster") { var b2 = c.AddComponent<BoxCollider>(); b2.center = new Vector3(0, (L.prof[2] + L.hgt) / 2, (L.prof[5] + L.prof[8]) / 2); b2.size = new Vector3(L.wid * .8f, L.hgt - L.prof[2], (L.prof[5] - L.prof[8]) * .8f); } var pm = new PhysicsMaterial { dynamicFriction = .35f, staticFriction = .35f }; foreach (var q in c.GetComponents<BoxCollider>()) q.sharedMaterial = pm; c.layer = 10;
        rb.centerOfMass = new Vector3(0, Moto ? .34f : .44f + (L.wr - .29f), (L.rear ? -.12f : .12f) * (Moto ? 0 : 1) + L.ax); if (Moto) { rb.angularDamping = 1.2f; rb.inertiaTensor = new Vector3(.45f, .42f, .16f) * L.mass * .9f; rb.inertiaTensorRotation = Quaternion.identity; }
        var it = Kit.Node(transform, Vector3.zero, "use"); it.layer = 11;
        string lidName = L.rear ? "a tampa do motor" : "o capô"; if (!Moto) Handle("hood", L.rear ? new Vector3(0, .75f, -L.len / 2 - .02f) : new Vector3(0, .72f + (L.wr - .29f) * 2, L.len / 2 + .02f), new Vector3(L.wid * .7f, .5f, .3f), () => (hoodOpen ? "[E] Fechar " : "[E] Abrir ") + lidName, p => { hoodOpen = !hoodOpen; Sfx.At("clunk", transform.position, .6f); });
        if (Moto) Handle("door", new Vector3(0, L.prof[2] + .10f, L.prof[5]), new Vector3(.36f, .22f, .55f), () => Game.I.player.held is CargoItem ? null : fallen ? "[E] Levantar a moto" : "[E] Montar   " + def.name, p => { if (fallen) { fallen = false; Sfx.At("clunk", transform.position, .6f); Game.I.Say("Upa! Lataria intacta. O orgulho, nem tanto."); } else p.Enter(this); });
        else foreach (var s in new[] { -1f, 1f }) Handle("door", new Vector3(s * (L.wid / 2 - .05f), .95f + (L.wr - .29f) * 2, body.seat.z + .25f), new Vector3(.22f, .8f, .9f), () => Game.I.player.held is CargoItem ? null : TowService.Lock(this) ?? "[E] Entrar   " + def.name, p => p.Enter(this));
        fuelZone = Handle("fuel", Moto ? new Vector3(0, L.prof[0] + .16f, L.prof[1] + .04f) : new Vector3(L.wid / 2 - .03f, .72f, L.rear ? L.len / 2 - .7f : -L.len / 2 + .55f), Moto ? new Vector3(.14f, .10f, .14f) : new Vector3(.14f, .2f, .22f), () => { var f = Game.I.player.held as FluidItem; if (Game.I.player.held && !f || f is WashKit) return null; return "Tampa do tanque\n" + FluidList() + (f && (f.type == "etanol" || f.type == "gasolina") ? "\n[segure E] abastecer" : ""); }, p => { }, (p, dt) => { var f = p.held as FluidItem; if (!f || !(f.type == "etanol" || f.type == "gasolina")) return; if (!Has("fueltank")) { Game.I.Say("Sem tanque, isso é só regar o chão."); return; } float q = Mathf.Min(f.litres, dt * 1.1f, tankCap - fuel); AddFuel(f.type, q); f.litres -= q; if (q > 0) p.PourInto(TankMouth); });
        Handle("fill", BayPoint(Moto ? new Vector3(.12f, .16f, .10f) : new Vector3(.05f, .5f, .1f)), Moto ? new Vector3(.12f, .12f, .12f) : new Vector3(.16f, .14f, .16f), () => FillText(), p => { }, (p, dt) => { Refill(p, dt); }).gameObject.name = "fill";
        FluidPots.On(this); LidHandles(lidName); FlipZone(); PushHandles(); beams = new Light[2]; for (int i = 0; i < 2; i++) { var l = Kit.Lamp(transform, new Vector3(Moto ? (i == 0 ? -.05f : .05f) : i == 0 ? -.55f : .55f, Moto ? .85f : .7f + (L.wr - .29f) * 2, L.len / 2 + (Moto ? -.15f : .05f)), Kit.Hex("fff0cf"), 38, 2.2f); l.type = LightType.Spot; l.spotAngle = 62; l.transform.localEulerAngles = new Vector3(6, 0, 0); l.enabled = false; beams[i] = l; }
        smoke = Fx.Smoke(transform, L.rear ? new Vector3(-.2f, .2f, -L.len / 2 - .1f) : new Vector3(.38f, .24f, -L.len / 2 - .05f), new Vector3(0, 180, 0)); skid = Sfx.Loop("skid", transform, Vector3.zero, 0, 50); tankCap = Moto ? 14 : L.kind == Kind.Van ? 52 : 45; if (Moto) fallen = false; if (swapBay) BayPose();
    }
    /// Swing a front door (side -1 left, 1 right).
    public float Door01() { return body.DoorWant; } public void Door(int side, bool open) { body.Door(side, open); Sfx.At("door", transform.TransformPoint(new Vector3(side * def.wid / 2, .8f, body.seat.z)), .7f); }
    /// Where someone sits (local to the car): seat 0 driver, 1 front passenger / pillion.
    public Vector3 SeatPos(int seat = 0) { var p = body.seat; if (seat == 1) p.x = -p.x; return p; }
    Vector3 BayPoint(Vector3 local) { return transform.InverseTransformPoint(bay.TransformPoint(local)); }
    Zone Handle(string n, Vector3 p, Vector3 size, System.Func<string> prompt, System.Action<Player> use, System.Action<Player, float> hold = null) { var g = Kit.Trigger(transform, p, size, n).gameObject; g.layer = 11; var z = g.AddComponent<Zone>(); z.prompt = () => Flipped ? FlipText : prompt(); z.use = q => { if (!Flipped) use(q); }; z.hold = (q, dt) => { if (Flipped) FlipHold(dt); else if (hold != null) hold(q, dt); }; return z; }
    string FillText()
    {
        if (!BayOpen) return null; var f = Game.I.player.held as FluidItem; if (!f || f is WashKit) return null; /* the dipstick (Dipstick.cs) tells the oil */ if (f.type == "etanol" || f.type == "gasolina") return null; if (!motor && f.type != "brake") return "Não tem motor para completar";
        if (f.type.StartsWith("oil")) return "Tampa do óleo   " + motor.oil.ToString("F1") + " L: " + motor.OilLevel + (motor.plugOut ? "\n<color=#ffc27a>O bujão está aberto: vai escorrer tudo pelo chão!</color>" : "\n[segure E] colocar óleo novo"); if (f.type == "coolant") return "Reservatório de água   " + motor.coolant.ToString("F1") + " L\n[segure E] colocar"; return "Fluido de freio  " + (brakeFluid * 100).ToString("F0") + "%\n[segure E] colocar";
    }
    /// The opening of the tank, and which way it faces.
    public Vector3 TankMouth { get { return Moto ? lean.TransformPoint(new Vector3(0, def.prof[0] + .10f, def.prof[1] + .04f)) : transform.TransformPoint(new Vector3(def.wid / 2 + .005f, .74f + (def.wr - .29f), def.rear ? def.len / 2 - .7f : -def.len / 2 + .55f)); } } public Vector3 TankNormal { get { return Moto ? Vector3.up : (transform.right + Vector3.up * .55f).normalized; } }
    /// Where this liquid goes in: oil on top of the engine, water at the radiator, brake fluid at the firewall.
    public Vector3 FillPoint(string type) { if (pots) { var pw = type == "coolant" ? pots.Water : type == "brake" ? pots.Brake : null; if (pw) return pw.Mouth; } if (motor) { var id = type.StartsWith("oil") ? motor["valvecover"] != null ? "valvecover" : "valvecoverL" : null; var s = id != null ? motor[id] : type == "coolant" ? this["radiator"] : null; if (s != null && s.part && s.part.Vis) { var b = new Bounds(); bool any = false; foreach (var r in s.part.Vis.GetComponentsInChildren<MeshRenderer>()) { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } } if (any) return new Vector3(b.center.x, b.max.y, b.center.z); } } return bay.TransformPoint(Moto ? new Vector3(.12f, .20f, .10f) : new Vector3(.05f, .55f, .1f)); }
    public void AddFuel(string type, float q) { if (q <= 0) return; if (fuel < 1) fuelType = type; else if (type != fuelType && q > fuel) fuelType = type; fuel += q; }

    public void MountMotor(Motor m) { motor = m; m.car = this; m.stand = null; m.transform.SetParent(bay, false); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one; }
    public Motor UnmountMotor() { var m = motor; motor = null; m.car = null; m.running = false; m.rpm = 0; return m; }
    /// Complete, healthy car (customers, dealer).
    public void Complete(float cond, float spread = .1f)
    {
        var m = Motor.Create(PartDB.Engines[def.engine], bay, Vector3.zero); MountMotor(m); foreach (var a in new Assembly[] { m, this }) foreach (var s in a.slots) a.Fill(s, PartDB.Right(s.def), Mathf.Clamp(cond + Random.Range(-spread, spread), .35f, 1), s.def.nm * Random.Range(.97f, 1.06f)); m.Tune(); fuel = Random.Range(8, 25) * tankCap / 45; fuelType = m.spec.fuel; charge = .9f; brakeFluid = 1; foreach (var s in m.slots) if (s.def.fam == "wires") s.part.Refresh();
    }
    public bool BayOpen { get { return hoodOpen || lifted || Moto; } }
    public override bool Reachable { get { return true; } }
    public override bool Reach(Slot s) { string f = s.def.fam; if (Moto || f == "wheel" || f == "brakesF" || f == "brakesR" || f == "shocksF" || f == "shocksR") return true; if (f == "exhaust" || f == "fueltank" || f == "fuelpump") return lifted || f == "exhaust" && def.rear; return BayOpen; }
    public override string AdjustText(Slot s) { return null; }
    public float K(string id) { var s = this[id]; return s == null ? 1 : s.part ? Mathf.Clamp01(s.Cond * 1.6f) : 0; }
    public float KL(string id) { var s = this[id]; return s == null ? 1 : K(id) * (1 - .6f * s.Loose); }
    public bool AllWheels { get { return Moto ? Has("wheelFL") && Has("wheelRL") : WN.All(Has); } }

    // ---------- a parked car stands still, but only once it really stands: never in the air
    float stillT, gapT = 1; Vector3 stoodAt = Vector3.one * 1e6f, wasAt;
    float freeV;
    /// A car nobody drives cannot be shot away: squeezed between the player and a wall the solver used to throw it at 180 km/h.
    void Tame() { if (rb.isKinematic) { freeV = 0; return; } var v = rb.linearVelocity; float m = v.magnitude, top = Mathf.Min(freeV + .5f, 60); bool cut = false; if (v.y > 1.5f) { v.y = 1.5f; cut = true; } if (m > top && m > 1.5f) { v = Vector3.ClampMagnitude(v, Mathf.Max(top, 1.5f)); cut = true; } if (cut) { rb.linearVelocity = v; rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, 1.5f); } freeV = v.magnitude; }
    void Rest(float dt)
    {
        Tame();
        if (!rb.isKinematic) { stillT = rollT <= 0 && rb.linearVelocity.magnitude < .15f && Mathf.Abs(speed) < .1f ? stillT + dt : 0; if (stillT > .35f) { stillT = 0; rb.isKinematic = true; stoodAt = wasAt = transform.position; gapT = 1; } return; }
        if ((gapT -= dt) > 0) return; gapT = .8f; var p = transform.position; bool moved = (p - wasAt).sqrMagnitude > .0001f; wasAt = p; if (moved || (p - stoodAt).sqrMagnitude < .0004f || lifted || curLift > .001f || transform.parent || dyno || turning || transform.up.y < .62f || GetComponent<Mover>() || TowRig.Carrying(this)) return;
        if (Air() > .05f) { rb.isKinematic = false; rb.WakeUp(); stillT = 0; } else stoodAt = p;
    }
    /// Metres between the wheels and the ground (the wheel that is nearest to it).
    public float Air() { float best = 9, x = Moto ? 0 : def.wid / 2 - .1f; for (int i = 0; i < 4; i++) { var q = transform.TransformPoint(new Vector3(i % 2 == 0 ? -x : x, 0, (i < 2 ? .5f : -.5f) * def.wb + def.ax)); best = Mathf.Min(best, q.y - RoadLife.Ground(q, q.y + .5f)); } return best; }
    public void SetLift(bool up, float y) { lifted = up; liftY = up ? y : 0; } public float LiftNow { get { return curLift; } }
    /// Height of the underside above the ground the car stands on.
    public float Belly { get { return def.wr - .10f; } }
    /// Somebody would be under the car if it came down to y.
    public bool Squash(float y) { var p = Game.I.player; if (!p || p.Driving) return false; var q = transform.InverseTransformPoint(p.transform.position); return Mathf.Abs(q.x) < def.wid / 2 + .25f && Mathf.Abs(q.z) < def.len / 2 + .25f && p.transform.position.y + p.cc.height + .06f > transform.position.y - curLift + y + Belly; }
    public void Place(Vector3 pos, float yaw) { rb.interpolation = RigidbodyInterpolation.None; /* forget the old place, or the car shows up there again for a frame */ rb.isKinematic = true; transform.position = pos; transform.rotation = Quaternion.Euler(0, yaw, 0); rb.position = pos; rb.rotation = transform.rotation; baseY = 0; curLift = 0; if (!lifted) rb.interpolation = RigidbodyInterpolation.Interpolate; Shoo(); StyleSettle(); }
    float curLift, lift0; public static bool Diag; float diag = Diag ? 1 : 0;
    public void SetLivery(string girl) { livery = girl; if (girl == "") { body.decal.enabled = false; return; } var t = Girl.Poster(girl, 2); if (t) { var m = new Material(Kit.Sh("Glass")); m.mainTexture = t; m.color = Color.white; m.SetFloat("_Glossiness", .8f); body.decal.sharedMaterial = m; body.decal.enabled = true; } }

    void Update()
    {
        if (lidV != 0 || lidA != (hoodOpen ? 1 : 0)) { /* a lid has weight: swings past the stay, bounces once in the lock */ float ld = Mathf.Min(Time.deltaTime, .03f), lt = hoodOpen ? 1 : 0; lidV += ((lt - lidA) * 85 - lidV * 12) * ld; lidA += lidV * ld; if (lidA < 0) { lidA = 0; lidV = lidV < -1.2f ? -lidV * .28f : 0; } if (Mathf.Abs(lidA - lt) < .001f && Mathf.Abs(lidV) < .02f) { lidA = lt; lidV = 0; } } body.Animate(Time.deltaTime, lidA, steer); body.Wear(dirt, rust);
        Cabin(); if (diag > 0 && (diag -= Time.deltaTime) <= 0) { diag = 1; WheelHit h; wc[2].GetGroundHit(out h); Debug.Log("[diag] v=" + speed.ToString("F1") + " rpm=" + (motor ? motor.rpm : 0).ToString("F0") + " pow=" + motor.power.ToString("F2") + " thr=" + throttle.ToString("F2") + " wrpm=" + wc[2].rpm.ToString("F0") + " slip=" + h.forwardSlip.ToString("F2") + " load=" + h.force.ToString("F0") + " tq=" + wc[2].motorTorque.ToString("F0") + " bt=" + wc[2].brakeTorque.ToString("F0") + "/" + wc[0].brakeTorque.ToString("F0") + " gear=" + gear); }
        Symptoms(); BayLight();
        if (rb.isKinematic && Mathf.Abs(curLift - liftY) > .001f) { float n = Mathf.MoveTowards(curLift, liftY, Time.deltaTime * .5f); if (n < curLift && Squash(n)) n = curLift; if (curLift < .001f) lift0 = rb.position.y; curLift = n; var lp = transform.position; lp.y = lift0 + n; rb.interpolation = n > .001f ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate; /* smoothing between physics steps used to swallow most of the way up */ transform.position = lp; rb.position = lp; }
        if (smoke) { var m = smoke.main; var e = smoke.emission; float b = 0, w = 0, k = 0, r = 0; if (motor && motor.running) { b = motor.smokeBlue; w = motor.smokeWhite + (motor.temp < 45 ? .25f : 0); k = motor.smokeBlack + burnt * .2f; r = 4 + (b + w + k) * 38; float s = b + w + k + .1f; m.startColor = new Color((.62f * w + .35f * b + .08f * k + .055f) / s, (.62f * w + .42f * b + .08f * k + .055f) / s, (.62f * w + .62f * b + .08f * k + .055f) / s, Mathf.Clamp(.08f + s * .32f, .05f, .6f)); } e.rateOverTime = r; }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; bool drive = driver; ModTick(dt); if (dyno) { DynoStep(dt); return; } if (carried) { if (motor && (motor.running || starterHeld)) Carry(true); if (motor) motor.Step(dt, 0, false, 0); steer = 0; return; } int have = WN.Count(Has); speed = rb.isKinematic ? 0 : transform.InverseTransformDirection(rb.linearVelocity).z;
        if (walkT > 0) WalkBack(dt); if (Moto) { float ms = def.mass + (drive ? 52 : 0); if (rb.mass != ms) rb.mass = ms; } if (drive) freeV = rb.isKinematic ? 0 : rb.linearVelocity.magnitude; if (!drive) { throttle = 0; PushTick(dt); Rest(dt); } else if (rb.isKinematic && !lifted && curLift < .01f) { rb.isKinematic = false; }
        float brake = 0, hand = 0, sIn = 0; if (drive) { throttle = walkT > 0 ? 0 : driver.throttleIn; brake = walkT > 0 ? 0 : driver.brakeIn; hand = driver.handIn || handOn ? 1 : 0; sIn = driver.steerIn; } else { hand = rollT > 0 && !handOn ? 0 : 1; if (rollT > 0) sIn = pushSteer; }
        hand01 = Mathf.MoveTowards(hand01, handOn || drive && driver.handIn ? 1 : 0, dt * 6);
        float maxS = Mathf.Lerp(34, 9, Mathf.Clamp01(Mathf.Abs(speed) / 30)); steer = Mathf.MoveTowards(steer, sIn * maxS / 34, dt * 2.6f);
        bool front = def.drive == "FWD"; float bikeF = Moto ? def.mass / 900f : 1; Surface(); float gr = gear == 0 ? 0 : (gear < 0 ? -3.4f : def.Ratios[Mathf.Min(gear, def.Ratios.Length) - 1]) * def.gr; float wr = 0; int dn = 0; for (int i = 0; i < 4; i++) { if (wc[i].enabled != Has(W(i))) wc[i].enabled = Has(W(i)); if ((i < 2) == front && wc[i].enabled) { wr += wc[i].rpm; dn++; } } if (dn > 0) wr /= dn;
        float tq = 0; if (motor)
        {
            if (gr != 0 && Drives && !rb.isKinematic && walkT <= 0)
            {
                float target = wr * gr; float slip = motor.rpm - target; float engage = Mathf.Clamp01((motor.rpm - 850) / 900f) * (throttle > .05f || Mathf.Abs(target) > 900 ? 1 : .35f); if (Mathf.Abs(target) > 1000 && motor.running) engage = 1; if (!motor.running) engage = Mathf.Abs(target) > 300 ? 1 : 0; if (shiftT > 0) { engage = 0; shiftT -= dt; }
                float cap = motor.spec.torque * 1.7f * motor["clutch"].Eff * (1 - .7f * motor["clutch"].Loose) * engage; if (Moto) cap = Mathf.Min(cap, def.mass * 6.2f * WheelR / (Mathf.Abs(gr) * .9f)); tq = Mathf.Clamp(slip * (motor.Small ? .035f + motor.spec.disp * .12f : .9f), -cap, cap); if (Mathf.Abs(slip) > 500 && engage > .3f) motor["clutch"].Hurt(dt * .0006f * Mathf.Abs(tq) / 100);
            }
            motor.Step(dt, throttle, starterHeld && ignitionOn, tq); Started(); if (motor.running) fuel = Mathf.Max(0, fuel - dt * motor.rpm * motor.spec.disp * (.25f + throttle) * .0000016f * (fuelType == "etanol" ? 1.3f : 1));
        }
        float wt = tq * gr * .9f * DriveK / Mathf.Max(1, dn); float grip = 0;
        for (int i = 0; i < 4; i++)
        {
            var w = wc[i]; if (!w.enabled) continue; bool f = i < 2; w.steerAngle = f ? steer * (Moto ? 30 : 34) : 0; w.motorTorque = walkT > 0 ? -.6f : !drive && rollT > 0 ? (pushT > 0 ? pushDir * 3f : .001f) : f == front ? wt : 0; /* a standing wheel without any torque sticks to the ground */ string bs = f ? "brakesF" : "brakesR"; float bk = brake * (f ? 1500 : 700) * bikeF * modBrake * K(bs) * Mathf.Clamp01(brakeFluid * 2) * (1 - .5f * this[bs].Loose); /* PhysX locks a standing wheel on any brake torque, so rolling drag is a body force */ if (!f) bk += hand * 1500 * bikeF * K("brakesR"); w.brakeTorque = bk; if (brake > .1f && Mathf.Abs(speed) > 2) this[bs].Hurt(dt * brake * .00006f);
            var ws = this[W(i)]; float q = grip0 * modGrip * Mathf.Lerp(.75f, 1.05f, K(W(i))) * (ws.part.def.quality > 1 ? 1.12f : 1); float s1 = (Moto ? 2.6f : 1.5f) * q, s2 = (hand > 0 && !f && drive ? .62f : f ? 1.55f : (!front && drive && throttle > .85f && Mathf.Abs(steer) > .25f && !Moto ? 1.28f : 1.6f)) * q, s3 = def.mass * 2.5f * SpringK * Mathf.Lerp(.12f, 1f, K(f ? "shocksF" : "shocksR")); var fr = w.forwardFriction; if (Mathf.Abs(fr.stiffness - s1) > .02f) { fr.stiffness = s1; w.forwardFriction = fr; } var sf = w.sidewaysFriction; if (Mathf.Abs(sf.stiffness - s2) > .02f) { sf.stiffness = s2; w.sidewaysFriction = sf; } var ss = w.suspensionSpring; if (Mathf.Abs(ss.damper - s3) > def.mass * .05f) { ss.damper = s3; w.suspensionSpring = ss; }
            WheelHit h; if (w.GetGroundHit(out h)) grip = Mathf.Max(grip, Mathf.Max(Mathf.Abs(h.sidewaysSlip) - .25f, Mathf.Abs(h.forwardSlip) - .5f));
            if (ws.Loose > .25f && Mathf.Abs(speed) > 5) { ws.torque = Mathf.Max(0, ws.torque - dt * 1.4f); if (ws.torque <= 1 && Random.value < dt * .4f) LoseWheel(ws, i); }
        }
        float sq = !rb.isKinematic && Mathf.Abs(speed) > 2 && surface != 1 ? Mathf.Clamp01(grip * 1.6f) * .7f : 0; skid.volume = Mathf.Lerp(skid.volume, sq, dt * 14); skid.pitch = .85f + Mathf.Clamp01(grip) * .25f + (Moto ? .3f : 0); slide = Mathf.Lerp(slide, grip, dt * 8);
        if (!rb.isKinematic) { rb.AddForce(-rb.linearVelocity * rb.linearVelocity.magnitude * (Moto ? .20f : .42f)); if (!Moto) rb.AddForce(-transform.up * speed * speed * (Mod("aerofolio") ? 1.5f : .45f)); if (Mathf.Abs(speed) > .15f) rb.AddForce(-transform.forward * Mathf.Sign(speed) * def.mass * (surface == 1 ? .5f : .16f)); if (Moto) Balance(dt); else { AntiRoll(0, 1); AntiRoll(2, 3); } odo += Mathf.Abs(speed) * dt / 1000; Trip(Mathf.Abs(speed) * dt); }
        Moods(dt); if (autoBox && drive && motor && motor.running) Auto();
        if (drive) foreach (var ph in Town.Potholes) { var p = transform.position; for (int i = 0; i < 4; i++) { var g = wc[i].transform.position; if ((g.x - ph.x) * (g.x - ph.x) + (g.z - ph.z) * (g.z - ph.z) < .36f && Mathf.Abs(speed) > 3 && Time.time > holeT) { holeT = Time.time + .25f; rb.AddForceAtPosition(Vector3.down * def.mass * 2.2f, g, ForceMode.Impulse); Sfx.At("clunk", g, 1, .7f); if (this[i < 2 ? "shocksF" : "shocksR"] != null) this[i < 2 ? "shocksF" : "shocksR"].Hurt(.004f * Mathf.Abs(speed) / 5); if (driver) driver.Shake(.25f); } } }
    }
    float holeT, shiftT;
    void Auto() { float r = motor.rpm, rl = motor.spec.redline; if (shiftT > -1f) shiftT -= Time.fixedDeltaTime; if (gear <= 0) return; int w = WantShift(); if (w > 0 && shiftT <= -.7f || w < 0 && shiftT <= -.35f) Shift(w); }
    /// When a good driver would change gear: early with a light foot, near the red line with the pedal down. +1 up, -1 down, 0 stay.
    public int WantShift()
    {
        if (!motor || !motor.running || gear <= 0 || Mathf.Abs(speed) < 1 && gear == 1) return 0; float r = motor.rpm / motor.spec.redline, th = Mathf.Clamp01(throttle); var R = def.Ratios; int n = R.Length; if (gear < n && r > .46f + .38f * th && r * R[gear] / R[gear - 1] > .24f + .1f * th) return 1; if (gear > 1 && r < .27f + .2f * th * th && r * R[gear - 2] / R[gear - 1] < .74f) return -1; return 0;
    }
    public void Shift(int d) { int g = Mathf.Clamp(gear + d, Moto ? 0 : -1, def.Ratios.Length); if (g == -1 && speed > 2) return; if (g != gear) { gear = g; shiftT = Moto ? .14f : .22f; if (driver) { if (motor && !Moto && (Fl("clutch") > .4f || Fl("gearbox") > .2f) && Random.value < Mathf.Max(Fl("clutch"), Fl("gearbox"))) { Sfx.Play("gear_grind", .7f); motor["gearbox"]?.Hurt(.002f); } else Sfx.Play("gear", .8f, Random.Range(.94f, 1.05f)); } if (motor && !motor.Small && !motor.Has("gearbox")) Game.I.Say("A alavanca mexe, mas não tem câmbio."); } }
    void AntiRoll(int a, int b) { if (!wc[a].enabled || !wc[b].enabled) return; WheelHit h; float ta = 1, tb = 1; bool ga = wc[a].GetGroundHit(out h); if (ga) ta = (-wc[a].transform.InverseTransformPoint(h.point).y - wc[a].radius) / wc[a].suspensionDistance; bool gb = wc[b].GetGroundHit(out h); if (gb) tb = (-wc[b].transform.InverseTransformPoint(h.point).y - wc[b].radius) / wc[b].suspensionDistance; float f = (ta - tb) * def.mass * (Mod("suspensao") ? 6 : 3.6f); if (ga) rb.AddForceAtPosition(transform.up * -f, wc[a].transform.position); if (gb) rb.AddForceAtPosition(transform.up * f, wc[b].transform.position); }
    void LoseWheel(Slot s, int i) { var it = Remove(s); it.rb.linearVelocity = rb.linearVelocity * 1.1f + transform.right * (i % 2 == 0 ? -2 : 2); Sfx.At("clunk", it.transform.position); Game.I.Say("A sua própria roda acabou de te ultrapassar. Parafuso de roda também tem torque, viu?", Kit.Hex("ff8080")); }
    Transform blob; static Material blobM;
    void Blob()
    {
        if (!blob) { if (!blobM) { blobM = new Material(Kit.Sh("Particle")); blobM.mainTexture = Kit.Tex("carblob", 64, 64, (u, v) => { float x = Mathf.Abs(u - .5f) * 2, y = Mathf.Abs(v - .5f) * 2; float a = Mathf.Clamp01((1 - x) * 2.6f) * Mathf.Clamp01((1 - y) * 4.5f); return new Color(0, 0, 0, a * a * (3 - 2 * a) * .62f); }); } blob = Kit.MeshObj(null, Kit.Make(new List<Vector3> { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) }, new List<int> { 0, 1, 2, 0, 2, 3 }, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }), blobM, Vector3.zero, null, null, "carblob").transform; blob.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; blob.GetComponent<MeshFilter>().sharedMesh.colors = new[] { Color.black, Color.black, Color.black, Color.black }; OwnMesh.On(blob.gameObject, blob.GetComponent<MeshFilter>().sharedMesh); blob.localScale = new Vector3((Moto ? .35f : def.wid) + .34f, 1, def.len + .3f); }
        RaycastHit bh; float gy = Mathf.Max(0, transform.position.y - curLift); if (Physics.Raycast(transform.position + Vector3.up * .6f, Vector3.down, out bh, 3, 1, QueryTriggerInteraction.Ignore)) gy = bh.point.y; blob.position = new Vector3(transform.position.x, gy + .045f, transform.position.z); blob.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, bh.collider ? bh.normal : Vector3.up), bh.collider ? bh.normal : Vector3.up);
    }
    void LateUpdate() { Blob(); StyleLate(); if (Moto) { BikeLook(); return; } for (int i = 0; i < 4; i++) { if (rb.isKinematic) { var l = hub[i].localPosition; float ty = WheelR + dropped + sDrop[i] - (lifted ? .08f : 0); if (Mathf.Abs(l.y - ty) > .001f) { l.y = Mathf.Lerp(l.y, ty, .1f); hub[i].localPosition = l; } continue; } if (!wc[i].enabled) continue; var wp = this[WN[i]].part; if (!wp) continue; Vector3 p; Quaternion q; wc[i].GetWorldPose(out p, out q); wp.Vis.position = p; wp.Vis.rotation = Tilt(i) * q * hub[i].localRotation; } }
    /// Only a real blow with the nose reaches the radiator (from about 30 km/h, straight on). Kerbs, landings, scrapes along a wall and nudges do nothing.
    float crashT; void Crash(Collision c)
    {
        if (Time.time < crashT || c.contactCount == 0) return; var k = c.GetContact(0); if (Mathf.Abs(k.normal.y) > .6f) return; float hit = Mathf.Abs(Vector3.Dot(c.relativeVelocity, k.normal)) - 8; if (hit <= 0) return; crashT = Time.time + 1.5f; var at = transform.InverseTransformPoint(k.point); bool nose = at.z > def.len * .3f, ahead = Mathf.Abs(transform.InverseTransformDirection(k.normal).z) > .6f;
        if (nose && ahead && Has("radiator") && !def.rear) this["radiator"].Hurt(hit * .018f * Dif.Now.wear); if (nose) { this["wheelFL"].Hurt(hit * .003f); if (!Moto) this["wheelFR"].Hurt(hit * .003f); }
    }
    void OnCollisionEnter(Collision c) { float v = c.relativeVelocity.magnitude; if (v < 4 || c.collider.gameObject.layer == 9 || c.collider.name.StartsWith("dirt_")) return; /* mud park: bumps, but nothing breaks */ if (Moto && v > 5.5f && driver) Fall(); Sfx.At("clunk", transform.position, 1, .6f); if (v > 6) { Sfx.At("explode", transform.position, .35f, 1.8f); Crash(c); if (driver) driver.Shake(Mathf.Clamp01(v / 15)); } }
    void OnDestroy() { All.Remove(this); if (body != null) body.Free(); StyleFree(); if (blob) Destroy(blob.gameObject); }
    /// Is everything roadworthy? Used for jobs. Returns list of what is still wrong (not shown to the player directly).
    public List<string> Faults()
    {
        var L = new List<string>(); foreach (var a in new Assembly[] { motor, this }) { if (!a) { L.Add("sem motor"); continue; } foreach (var s in a.slots) { string n = a.Label(s).ToLower(); if (!s.part) L.Add(n + ": falta"); else if (s.part.cond < .3f) L.Add(n + ": no fim da vida"); else if (!s.Tight) L.Add(n + ": frouxo"); else if (!s.RightTag) L.Add(n + ": tipo errado"); } }
        if (motor) { var m = motor; if (m.camTeeth != 0) L.Add("comando fora do ponto"); if (!m.spec.efi && Mathf.Abs(m.ign - m.spec.ign) > 2.6f) L.Add("ponto de ignição fora"); if (!m.spec.efi && Mathf.Abs(m.mix - m.spec.mix) > .6f) L.Add("mistura do carburador desregulada"); if (m.beltTen < .3f || m.beltTen > .72f) L.Add("tensão da correia errada"); if (m.oil < m.spec.oilCap * .75f) L.Add("óleo baixo"); if (m.oil > m.spec.oilCap * 1.3f) L.Add("óleo demais"); if (m.oilDirt > .75f) L.Add("óleo velho e preto"); if (m.oilType != m.spec.oil) L.Add("óleo errado"); if (m.spec.water && m.coolant < m.spec.coolCap * .7f) L.Add("água baixa"); for (int i = 0; i < m.spec.n; i++) if (m.wires[i] != m.spec.firing[i]) { L.Add("cabos de vela trocados"); break; } if (m.seized) L.Add("motor travado"); }
        if (brakeFluid < .6f) L.Add("fluido de freio baixo"); if (charge < .25f) L.Add("bateria descarregada"); return L;
    }
}
public class Zone : Interactable
{
    public System.Func<string> prompt; public System.Action<Player> use; public System.Action<Player, float> hold; public override string Prompt(Player p) { return prompt(); }
    public override void Use(Player p) { use(p); } public override void Hold(Player p, float dt) { if (hold != null) hold(p, dt); }
}
