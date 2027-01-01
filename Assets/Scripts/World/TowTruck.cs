using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The flat-bed tow truck: a Chevrolet C-40 (model: Models/cars/src~/truck_def.py). It is a normal Car with this component on top.
/// Work order: slide and tilt the bed, take the hook, walk the cable to the car, winch it up, strap the wheels, level the bed. Unloading is the same backwards.
public class TowRig : MonoBehaviour
{
    public const string Id = "guincho"; static CarDef def;
    /// Not in PartDB.Cars: customers, the classifieds and the showroom never pick it. PartDB.Car finds it here.
    public static CarDef Def
    {
        get
        {
            if (def == null) { def = new CarDef { id = Id, name = "Chevrolet C-40 Plataforma", year = "1992", engine = "gm6", drive = "RWD", body = "pickup", price = 46000, len = 8, wid = 2, hgt = 1.94f, wb = 4.5f, mass = 2500, gr = 6.6f, wr = .40f, ax = .75f, color = Kit.Hex("f1efe8"), color2 = Kit.Hex("e8641c"), flake = .05f, blurb = "Guincho de plataforma. Leva o problema dos outros nas costas e ainda cobra por quilômetro.", prof = new[] { 1.12f, 1.19f, 1.22f, 1.21f, 1.21f, 2.515f, 2.045f, 1.285f, 1.185f } }; PartDB.CarSlots(def); }
            return def;
        }
    }
    public static CarDef Find(string id) { return id == Id ? Def : null; }

    // ---------- shape of the bed (metres, truck space; must agree with truck_def.py)
    const float DeckY = 1.02f, HingeY = .98f, HingeZ = -3.05f, Z0 = -4.12f, Z1 = 1.02f, Slide = 2.35f, Reach = 16; static readonly Vector3 WinchAt = new Vector3(0, DeckY + .17f, Z1 - .30f);
    public Car car, load, hooked; public float k; /* 0 level, 1 on the ground */ float want, tiltTo = 15.5f, humT; public int straps; public bool hookInHand; public float shake, dmg; public Transform bed, deck, hinge; Zone[] strapZone; readonly List<GameObject> strapVis = new List<GameObject>(), hookZones = new List<GameObject>();
    readonly List<Vector3> path = new List<Vector3>(); readonly List<float> cum = new List<float>(); float u, uEnd, foot; int sign = 1; bool up; LineRenderer rope; Transform hook; Renderer[] bulbs; Light glow; BoxCollider ghost; Vector3 lastV, vs; float zoneT, warnT; readonly List<Collider> off = new List<Collider>(); AudioSource hum;
    Vector3 deckPos; Quaternion deckRot; bool dual; static Material ropeM, strapM;
    public static readonly List<TowRig> All = new List<TowRig>();
    public static TowRig Of(Car c) { if (!c || c.def.id != Id) return null; return c.GetComponent<TowRig>() ?? c.gameObject.AddComponent<TowRig>(); }
    public static TowRig Carrying(Car c) { foreach (var r in All) if (r && c && (r.load == c || r.hooked == c)) return r; return null; }
    public bool Level { get { return k < .001f; } } public bool Down { get { return k > .999f; } } public bool Secure { get { return load && straps == Full; } } int Full { get { return load && load.Moto ? 3 : 15; } }

    void Awake()
    {
        All.Add(this); car = GetComponent<Car>(); car.tankCap = 70; bed = car.body.Part("bed"); hinge = Kit.Node(transform, new Vector3(0, HingeY, HingeZ), "hinge").transform; bed.SetParent(hinge, false); bed.localPosition = Vector3.zero; deck = Kit.Node(bed, new Vector3(0, DeckY - HingeY, -HingeZ), "deck").transform; // deck: x and z as in the truck, y = 0 on the plate
        Lever("plataforma", new Vector3(-1.12f, .95f, .66f), () => load && straps != 0 && straps != Full && Level ? "Prenda ou solte todas as cintas primeiro" : k < .001f ? "[segure E] Descer a plataforma" : Down ? hooked ? "Cabo preso: recolha o cabo antes" : "[segure E] Recolher a plataforma" : "[segure E] " + (want > .5f ? "Descer" : "Recolher") + " a plataforma", p => { if (Level) want = 1; else if (Down) want = 0; else want = 1 - want; }, (p, dt) => Bed(dt));
        Lever("guincho", new Vector3(-1.12f, .95f, .90f), () => !Down ? "Alavanca do cabo (desça a plataforma primeiro)" : load ? rest ? "<color=#a8ffb0>" + load.def.name + " na posição certa!</color>\nSolte o [E] e prenda as cintas" : straps != 0 ? "Solte as cintas antes de descer o carro" : arm > 0 && Time.time - pulled < .3f ? "Descer " + load.def.name + "?  Continue segurando...  " + Mathf.RoundToInt(arm / Arm * 100) + "%" : "[segure E] Soltar o cabo e descer " + load.def.name : hooked ? "[segure E] " + (up ? "Puxar " : "Descer ") + hooked.def.name + "   " + Mathf.CeilToInt(Mathf.Abs(uEnd - u)) + " m" : rest ? "<color=#a8ffb0>Carro no chão.</color>  Solte o [E]" : "Alavanca do cabo (prenda o gancho no carro)", p => { }, (p, dt) => Winch(dt));
        var hz = Zone_(deck, new Vector3(0, .12f, Z0 + .22f), new Vector3(.8f, .3f, .5f), "gancho"); hz.prompt = () => TowService.Lock(car) != null || load || hooked ? null : hookInHand ? "[E] Guardar o gancho" : Game.I.player.held ? null : "[E] Pegar o gancho"; hz.use = p => { hookInHand = !hookInHand; Sfx.At("clunk", hz.transform.position, .7f, 1.3f); if (hookInHand) Game.I.Say(Down ? "Leve o gancho até o para-choque do carro." : "O cabo já alcança, mas desça a plataforma antes de puxar."); else ClearHooks(); };
        strapZone = new Zone[4]; for (int i = 0; i < 4; i++) { int n = i; var z = strapZone[i] = Zone_(deck, Vector3.zero, new Vector3(.55f, .7f, .8f), "cinta" + i); z.prompt = () => !load || load.Moto && n > 1 ? null : (straps & 1 << n) != 0 ? "[E] Soltar a cinta" : "[E] Prender a roda com a cinta"; z.use = p => Strap(n, (straps & 1 << n) == 0); z.gameObject.SetActive(false); }
        var fuel = Zone_(transform, new Vector3(1.1f, .68f, -.3f), new Vector3(.3f, .45f, 1.2f), "armario"); fuel.prompt = () => Game.I.player.held ? null : "[E] Pegar o galão de 5 litros   " + Game.Brl(20); fuel.use = p => { var t = TowService.WantFuel; if (!Game.I.Pay(20, "Galão de emergência")) return; p.Pick(FluidItem.Make(t, 5, 5, fuel.transform.position + transform.right * .4f)); Game.I.Say("Cinco litros de " + t + "."); };
        if (!ropeM) { ropeM = Kit.Mat(Kit.Hex("34363a"), .5f, .7f); strapM = Kit.Mat(Kit.Hex("f0a020"), .15f); } rope = new GameObject("cabo").AddComponent<LineRenderer>(); rope.sharedMaterial = ropeM; rope.widthMultiplier = .022f; rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rope.numCapVertices = 2; rope.positionCount = 0;
        hook = Kit.Node(null, Vector3.zero, "gancho_vis").transform; var st = Kit.Mat(Kit.Hex("c43a24"), .5f, .4f); Kit.Torus(hook, new Vector3(0, 0, .06f), .055f, .014f, st, new Vector3(0, 0, 90)); hook.localScale = Vector3.one * .8f; Kit.Cyl(hook, new Vector3(0, 0, -.02f), .022f, .09f, Kit.Mat(Kit.Hex("9a9da2"), .6f, .8f), new Vector3(90, 0, 0), false, 10);
        // rotating lights on the cab
        bulbs = new Renderer[2]; for (int i = 0; i < 2; i++) { var b = Kit.Ball(transform, new Vector3(i == 0 ? -.40f : .40f, 1.985f, 1.825f), new Vector3(.24f, .15f, .19f), Kit.Glow(Kit.Hex("ff8a10"), .35f)); bulbs[i] = b.GetComponent<Renderer>(); bulbs[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } glow = Kit.Lamp(transform, new Vector3(0, 3.1f, -2.6f), Kit.Hex("ffb868"), 12, 1.5f); glow.enabled = false; bulbOff = Kit.Glow(Kit.Hex("ff8a10"), .35f); bulbOn = Kit.Glow(Kit.Hex("ffa028"), 3.4f);
        ghost = Kit.Node(transform, Vector3.zero, "carga").AddComponent<BoxCollider>(); ghost.gameObject.layer = 10; ghost.enabled = false; hum = Sfx.Loop("hydraulic", hinge, Vector3.zero, 0, 25); hum.Pause(); Pose();
    }
    static Material bulbOff, bulbOn;
    void OnDestroy() { All.Remove(this); if (load) Free(load, true); if (hooked) { var h = hooked; hooked = null; Free(h, true); } if (rope) Destroy(rope.gameObject); if (hook) Destroy(hook.gameObject); ClearHooks(); }
    Zone Zone_(Transform p, Vector3 at, Vector3 size, string n) { var g = Kit.Trigger(p, at, size, n).gameObject; g.layer = 11; var z = g.AddComponent<Zone>(); z.prompt = () => null; z.use = p2 => { }; return z; }
    void Lever(string n, Vector3 at, System.Func<string> prompt, System.Action<Player> use, System.Action<Player, float> hold) { var z = Zone_(transform, at, new Vector3(.26f, .42f, .22f), n); z.prompt = () => TowService.Lock(car) != null ? null : prompt(); z.use = p => { if (TowService.Lock(car) == null) use(p); }; z.hold = (p, dt) => { if (TowService.Lock(car) == null) hold(p, dt); }; var l = Kit.Node(transform, at + new Vector3(.02f, .02f, 0), "alavanca").transform; Kit.Cyl(l, new Vector3(0, .06f, 0), .010f, .16f, Kit.Mat(Kit.Hex("9a9da2"), .6f, .8f), null, false, 8); Kit.Ball(l, new Vector3(0, .15f, 0), Vector3.one * .045f, Kit.Mat(Kit.Hex(n == "guincho" ? "d8342c" : "f0b41c"), .6f)); }

    // ---------- bed
    void Bed(float dt)
    {
        if (hooked) return; if (Mathf.Abs(car.speed) > .4f) { Game.I.Say("Pare o caminhão antes."); return; } if (load && Level && straps != 0 && straps != Full) return; if (load && want > .5f && straps == Full && Level) { /* the straps hold the car while the bed moves */ } if (want > .5f && Level) Aim(); humT = .15f; k = Mathf.MoveTowards(k, want, dt / 3.4f); Pose(); if (Down && want > .5f || Level && want < .5f) { Sfx.At("clunk", bed.position, .9f, .6f); if (Down) StoryBus.Fire("tow_down"); }
    }
    /// How far the bed has to tip until its tail touches the ground here.
    void Aim() { var tail = transform.TransformPoint(new Vector3(0, 1.4f, Z0 - Slide - .1f)); tail.y = RoadLife.Ground(tail, tail.y); float g = transform.InverseTransformPoint(tail).y; tiltTo = Mathf.Clamp(Mathf.Asin(Mathf.Clamp((HingeY - .06f - g) / (HingeZ - Z0 + Slide), .02f, .5f)) * Mathf.Rad2Deg, 4, 25); }
    void Pose() { float s = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k / .55f)), t = Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - .5f) / .5f)); hinge.localRotation = Quaternion.Euler(-tiltTo * t, 0, 0); bed.localPosition = new Vector3(0, 0, -Slide * s); }
    Vector3 DeckW(float z, float y = 0) { return deck.TransformPoint(new Vector3(0, y, z)); }

    // ---------- cable
    /// null = this car can be hooked, otherwise why not.
    public string CanHook(Car c)
    {
        if (load) return "Já tem um carro na plataforma."; if (!c || c == car || c.driver) return "Tem gente dentro."; if (c.def.id == Id) return "Guincho rebocando guincho? A lei da gravidade não permite."; if (c.lifted) return "Está no elevador."; if (!c.owned && c.job == null && c != TowService.Stranded && !Minis.IsLoan(c)) return "Esse carro tem dono. Combine com ele primeiro."; if (c.job != null && c.job.state == JobState.Waiting) return "Fale com a dona do carro primeiro."; float d = Dist(c); if (d > Reach) return "O cabo não chega: faltam " + Mathf.CeilToInt(d - Reach) + " metros. Chegue o caminhão mais perto.";
        var f = c.transform.position - transform.position; f.y = 0; if (Vector3.Angle(-transform.forward, f) > 62) return "O carro precisa estar atrás do caminhão. Manobre de ré."; if (!Down) return "Desça a plataforma primeiro."; return null;
    }
    float Dist(Car c) { var a = DeckW(Z0); var b = c.transform.position; a.y = b.y = 0; return Mathf.Max(0, (a - b).magnitude - c.def.len / 2); }
    /// Puts the hook on a car: front (1) or back (-1) bumper.
    public bool Hook(Car c)
    {
        var why = CanHook(c); if (why != null) { Game.I.Say(why, UI.Yellow); Sfx.Play("error", .5f); return false; }
        hooked = c; hookInHand = false; ClearHooks(); var to = DeckW(Z0) - c.transform.position; sign = Vector3.Dot(c.transform.forward, to) >= 0 ? 1 : -1; c.Hand(false); c.gear = 0; c.hoodOpen = false; c.Carry(true); Lay(c, true); Sfx.At("clunk", c.transform.position, 1, 1.4f); Game.I.Say("Gancho preso. Volte para as alavancas e puxe o cabo.", UI.Green); StoryBus.Fire("tow_hook:" + c.def.id); return true;
    }
    float Half(Car c) { return Mathf.Max(.55f, c.def.wb / 2); }
    /// Where the car ends up on the bed (deck z of its middle).
    static float Seat(Car c) { return Mathf.Min(Z1 - .58f - c.def.len / 2, -.95f); }
    /// Builds the way from the ground to the deck. fromCar: starts under the car as it stands, else straight out behind the bed.
    void Lay(Car c, bool fromCar)
    {
        path.Clear(); cum.Clear(); float h = Half(c); Vector3 f0 = DeckW(Z0, -.09f), tdir = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized; Vector3 a, da; if (fromCar) { da = c.transform.forward * sign; a = c.transform.position - da * h; } else { da = tdir; a = f0 - tdir * (h * 2 + 1.1f + c.def.len / 2 - h); }
        da.y = 0; da.Normalize(); float len = (f0 - a).magnitude, m = len * 1.1f; const int N = 26; for (int i = 0; i < N; i++) { float t = i / (float)N, t2 = t * t, t3 = t2 * t; var q = a * (2 * t3 - 3 * t2 + 1) + da * m * (t3 - 2 * t2 + t) + f0 * (-2 * t3 + 3 * t2) + tdir * m * (t3 - t2); if (i > 0 || !fromCar) q.y = RoadLife.Ground(q, Mathf.Max(a.y, f0.y) + 1.3f); path.Add(q); }
        for (int it = 0; it < 2; it++) for (int i = 1; i < path.Count - 1; i++) { var q = path[i]; q.y = (path[i - 1].y + q.y * 2 + path[i + 1].y) / 4; path[i] = q; } path.Add(f0); path.Add(DeckW(Z0 + .24f)); path.Add(DeckW(Z1 - .2f)); path.Add(DeckW(Z1 + 1)); cum.Add(0); for (int i = 1; i < path.Count; i++) cum.Add(cum[i - 1] + (path[i] - path[i - 1]).magnitude); foot = cum[N]; float top = cum[N + 1] + (Seat(c) - (Z0 + .24f));
        c.transform.SetParent(null, true); c.rb.isKinematic = true; c.rb.interpolation = RigidbodyInterpolation.None; Colliders(c, false); up = fromCar; if (fromCar) { u = Mathf.Min(h, foot); uEnd = top; Blend = 1; from = c.transform.position; fromR = c.transform.rotation; } else { u = top; uEnd = foot - c.def.len / 2 - .7f; Blend = 0; }
    }
    float Blend; Vector3 from; Quaternion fromR;
    Vector3 At(float s) { s = Mathf.Clamp(s, 0, cum[cum.Count - 1]); int i = 1; while (i < cum.Count - 1 && cum[i] < s) i++; float d = cum[i] - cum[i - 1]; return Vector3.Lerp(path[i - 1], path[i], d < 1e-4f ? 0 : (s - cum[i - 1]) / d); }
    void Ride(Car c, float s)
    {
        float h = Half(c); Vector3 f = At(s + h), b = At(s - h), p = (f + b) / 2; var d = f - b; if (d.sqrMagnitude < .01f) return; var r = Quaternion.LookRotation(d * sign, Vector3.up); if (Blend > 0) { p = Vector3.Lerp(p, from, Blend); r = Quaternion.Slerp(r, fromR, Blend); } c.transform.SetPositionAndRotation(p, r); c.rb.position = p; c.rb.rotation = r;
    }
    /// The lever rests when the car has arrived: it moves again only after the key was let go, and taking a car down needs a moment of holding first.
    public void LetGo() { pulled = -9; } bool rest; float pulled = -9, arm; const float Arm = 1;
    void Winch(float dt)
    {
        if (Time.time - pulled > .3f) { rest = false; arm = 0; } pulled = Time.time; if (!Down || rest) return; if (load) { if (straps != 0) return; if ((arm += dt) < Arm) return; arm = 0; var c = load; load = null; Weight(); sign = Vector3.Dot(c.transform.forward, transform.forward) >= 0 ? 1 : -1; foreach (var z in strapZone) z.gameObject.SetActive(false); var bad = Car.All.FirstOrDefault(o => o && o != c && o != car && (o.transform.position - DeckW(Z0 - c.def.len / 2 - 1.2f)).magnitude < 3.6f); if (bad) { load = c; Weight(); Sit(); Game.I.Say("Tem um carro atrás, no caminho da descida.", UI.Yellow); return; } hooked = c; c.Carry(true); Lay(c, false); }
        if (!hooked) return; humT = .15f; float v = up ? 1.05f : .95f, o1 = u; u = Mathf.MoveTowards(u, uEnd, v * dt); if (Blend > 0) Blend = Mathf.Max(0, Blend - (u - o1) / 1.8f); Ride(hooked, u); Spin(hooked, u - o1); if (Mathf.Abs(u - uEnd) > .002f) return;
        var x = hooked; hooked = null; rest = true; if (up) { Attach(x, 0); Sfx.At("clunk", x.transform.position, 1, .7f); Sfx.Play("coin", .6f); Game.I.Say("O " + x.def.name + " está todo em cima, na posição certa. Solte a alavanca e prenda as rodas com as cintas" + (x.Moto ? " (duas)." : " (quatro)."), UI.Green); StoryBus.Fire("tow_up:" + x.def.id); }
        else { Free(x, false); Sfx.At("clunk", x.transform.position, .7f); Game.I.Say(x.def.name + " no chão. Recolha a plataforma.", UI.Green); StoryBus.Fire("tow_off:" + x.def.id); }
    }
    void Spin(Car c, float d) { foreach (var id in new[] { "wheelFL", "wheelFR", "wheelRL", "wheelRR" }) { var s = c[id]; if (s == null || !s.part) continue; s.part.Vis.RotateAround(s.anchor.position, c.transform.right, d * sign / c.WheelR * Mathf.Rad2Deg); } }

    // ---------- the car on the bed: a child of the deck without physics of its own, so nothing can jitter or explode
    void Colliders(Car c, bool on) { if (on) { foreach (var q in off) if (q) q.enabled = true; off.Clear(); return; } if (off.Count > 0) return; foreach (var q in c.GetComponentsInChildren<Collider>()) if (q.enabled && !(q is WheelCollider)) { q.enabled = false; off.Add(q); } }
    /// Fixes a car on the deck at once (after loading a game, tests).
    public void Attach(Car c, int strapBits, bool facingBack = false)
    {
        if (!c) return; Colliders(c, false); if (sign == 0) sign = 1; if (facingBack) sign = -1; load = c; c.Hand(false); c.Carry(true); c.rb.isKinematic = true; c.rb.interpolation = RigidbodyInterpolation.None; c.transform.SetParent(deck, true); bool back = facingBack || Vector3.Dot(c.transform.forward, transform.forward) < 0; deckPos = new Vector3(0, 0, Seat(c)); deckRot = Quaternion.Euler(0, back ? 180 : 0, 0); slid = slidV = Vector3.zero; Sit(); straps = 0; for (int i = 0; i < (c.Moto ? 2 : 4); i++) { float x = c.Moto ? 0 : (i % 2 == 0 ? -1 : 1) * (c.def.wid / 2 - .115f), z = (i % 2 == 0 && c.Moto || i < 2 && !c.Moto ? 1 : -1) * c.def.wb / 2 + c.def.ax; var q = deckPos + deckRot * new Vector3(x, 0, z); strapZone[i].transform.localPosition = q + Vector3.up * .3f; strapZone[i].gameObject.SetActive(true); }
        Weight(); for (int i = 0; i < 4; i++) if ((strapBits & 1 << i) != 0) Strap(i, true, true); shake = 0;
    }
    void Sit() { if (!load) return; var t = load.transform; if (t.parent != deck) t.SetParent(deck, true); float s = Secure ? 0 : Mathf.Sin(Time.time * 2.1f) * Mathf.Clamp01(shake) * .05f; t.localPosition = deckPos + slid + new Vector3(s, 0, s * 1.4f); float over = Mathf.Clamp01((Z0 + load.def.wb * .5f - (deckPos.z + slid.z)) / (load.def.wb * .5f)); t.localRotation = Quaternion.Euler(over * -11, slid.x * 9, load.Moto && !Secure ? slid.x * -70 : 0) * deckRot; }
    // ---------- a load that nobody strapped down
    Vector3 slid, slidV; /// What the straps in place and the tyres can hold, m/s2 lengthways and sideways. All straps: more than any driving asks for.
    int Tied { get { int n = 0; for (int i = 0; i < 4; i++) if ((straps & 1 << i) != 0) n++; return n; } }
    void Slide_(Vector3 acc, float speed, float dt)
    {
        if (!load) return; if (Secure || !Level) { slidV = Vector3.zero; if (slid != Vector3.zero && Level && Secure) { /* tied down where it stands */ } return; }
        var f = deck.InverseTransformDirection(Vector3.down * 9.81f - acc); bool m = load.Moto; float hz = .4f + Tied * 2.8f, hx = (m ? 1.2f : 3.6f) + Tied * 2.2f; float ax = Mathf.Abs(f.x) > hx ? f.x - Mathf.Sign(f.x) * hx * .8f : 0, az = Mathf.Abs(f.z) > hz ? f.z - Mathf.Sign(f.z) * hz * .7f : 0; if (speed < .6f && slidV.sqrMagnitude < .0004f) return;
        slidV.x = ax != 0 ? slidV.x + ax * dt : Mathf.MoveTowards(slidV.x, 0, hx * .6f * dt); slidV.z = az != 0 ? slidV.z + az * dt : Mathf.MoveTowards(slidV.z, 0, hz * .6f * dt); slidV.y = 0; slidV = Vector3.ClampMagnitude(slidV, 4); slid += slidV * dt; if (slid.z > .12f) { if (slidV.z > .5f) { Sfx.At("clunk", load.transform.position, .8f, .8f); dmg = Mathf.Min(1, dmg + .02f * slidV.z); } slid.z = .12f; slidV.z = 0; }
        if (f.sqrMagnitude > dbgA.sqrMagnitude) dbgA = f; if (deckPos.z + slid.z < Z0 + .05f || Mathf.Abs(slid.x) > (m ? .5f : .62f)) Drop();
    }
    /// The load goes over the edge and lands on the road as a real car.
    public void Drop()
    {
        var c = load; if (!c) return; var v = car.rb.linearVelocity + deck.TransformDirection(slidV); bool side = Mathf.Abs(slid.x) > .45f; float sx = Mathf.Sign(slid.x); straps = 0; foreach (var g in strapVis) if (g) Destroy(g); strapVis.Clear(); load = null; foreach (var z in strapZone) if (z) z.gameObject.SetActive(false); slid = slidV = Vector3.zero; c.transform.SetParent(null, true); Colliders(c, true); var tr = car.transform;
        // clear of the truck, still at the height of the bed
        var q = side ? c.transform.position + tr.right * sx * (c.def.wid * .5f + 1.1f) : DeckW(Z0) - tr.forward * (c.def.len / 2 + .5f); q.y = Mathf.Max(RoadLife.Ground(q, q.y + 1) + .5f, DeckW(Z0).y - .1f); c.Place(q, c.transform.eulerAngles.y); c.Carry(false); c.Hand(false); Weight(); Physics.SyncTransforms(); c.rb.isKinematic = false; c.rb.WakeUp(); c.rb.linearVelocity = Vector3.ClampMagnitude(v * .75f, 14) + (side ? tr.right * sx * 1.5f : Vector3.zero); c.rb.angularVelocity = side ? tr.forward * -sx * 1.2f : tr.right * -.5f;
        float hurt = .06f + Mathf.Clamp01(v.magnitude / 25) * .22f; dmg = Mathf.Min(1, dmg + hurt); c.Fell(hurt); Sfx.At("explode", c.transform.position, .5f, 1.5f); Sfx.At("clunk", c.transform.position, 1, .6f); if (Game.I.player) Game.I.player.Shake(.4f); Game.I.Say("O " + c.def.name + " caiu do caminhão! Faltou prender as rodas com a cinta. Volte, desça a plataforma e carregue de novo.", UI.Red); StoryBus.Fire("tow_fell:" + c.def.id); tail = c; tailT = 40;
    }
    Car tail; float tailT;
    void Free(Car c, bool fast) { straps = 0; foreach (var g in strapVis) if (g) Destroy(g); strapVis.Clear(); if (load == c) load = null; foreach (var z in strapZone) if (z) z.gameObject.SetActive(false); c.transform.SetParent(null, true); Colliders(c, true); var e = c.transform.eulerAngles; var p = c.transform.position; p.y = RoadLife.Ground(p, p.y + .8f) + .02f; c.Place(p, e.y); c.Carry(false); if (!c.Moto) c.Hand(true); Weight(); Physics.SyncTransforms(); }
    void Weight()
    {
        if (!car || !car.rb) return; car.rb.mass = car.TargetMass + (load ? load.def.mass : 0); ghost.enabled = load; if (load) { float hh = Mathf.Max(.5f, load.def.hgt - .35f); ghost.center = new Vector3(0, DeckY + .3f + hh / 2, deckPos.z); ghost.size = new Vector3(load.def.wid * .9f, hh, load.def.len * .92f); } car.rb.centerOfMass = new Vector3(0, .62f + (load ? .16f : 0), .35f - (load ? .35f : 0)); car.rb.inertiaTensor = new Vector3(9500, 10500, 2600) * (load ? 1.35f : 1); car.rb.inertiaTensorRotation = Quaternion.identity;
    }
    public void Strap(int i, bool on, bool quiet = false)
    {
        if (!load) return; if (on) straps |= 1 << i; else straps &= ~(1 << i); while (strapVis.Count < 4) strapVis.Add(null); if (strapVis[i]) Destroy(strapVis[i]); if (on) { var a = strapZone[i].transform.localPosition; a.y = 0; float r = load.def.wr; strapVis[i] = Kit.Node(deck, a, "cinta"); var t = strapVis[i].transform; foreach (float x in load.Moto ? new[] { -.42f, .42f } : new[] { 0f }) { var pts = load.Moto ? new[] { new Vector3(x * .1f, r * 2.1f, 0), new Vector3(x, .02f, -.1f) } : new[] { new Vector3(0, .01f, r + .22f), new Vector3(0, r * 1.75f, r * .62f), new Vector3(0, r * 2 + .025f, 0), new Vector3(0, r * 1.75f, -r * .62f), new Vector3(0, .01f, -r - .22f) }; Kit.Pipe(t, pts, .018f, strapM, 6); } Kit.Box(t, load.Moto ? new Vector3(.3f, .2f, -.07f) : new Vector3(0, .09f, r + .19f), new Vector3(.07f, .05f, .10f), Kit.Mat(Kit.Hex("8a8f96"), .5f, .7f), false); }
        if (!quiet) { Sfx.At(on ? "bolt" : "snap", strapZone[i].transform.position, .8f); if (Secure) { Game.I.Say("Tudo preso. Recolha a plataforma e pé na estrada.", UI.Green); StoryBus.Fire("tow_strapped:" + load.def.id); } }
    }
    /// Everything between "hook" and "strapped" without waiting (tests, developer panel).
    public void Quick(Car c) { if (load || !c) return; k = 1; Pose(); hookInHand = false; hooked = null; sign = 1; Attach(c, 15); k = 0; want = 0; Pose(); Sit(); }

    void ClearHooks() { foreach (var g in hookZones) if (g) Destroy(g); hookZones.Clear(); foreach (var c in quiet) if (c) c.enabled = true; quiet.Clear(); }
    readonly List<Collider> quiet = new List<Collider>(); /* bonnet, doors, pushing: silent while the hook is carried */
    /// While the hook is in the hand every car nearby offers its bumpers.
    void HookZones()
    {
        zoneT -= Time.deltaTime; if (zoneT > 0) return; zoneT = .6f; ClearHooks(); foreach (var c in Car.All) if (c && c != car && Dist(c) < Reach + 8 && !c.driver) { foreach (var h in c.GetComponentsInChildren<Zone>()) { var hc = h.GetComponent<Collider>(); if (hc && hc.enabled) { hc.enabled = false; quiet.Add(hc); } } foreach (int s in new[] { 1, -1 }) { var q = c; var g = Kit.Trigger(c.transform, new Vector3(0, .42f + (c.def.wr - .29f), s * (c.def.len / 2 + .12f)), new Vector3(c.Moto ? .5f : c.def.wid * .8f, .55f, .5f), "engate").gameObject; g.layer = 11; var z = g.AddComponent<Zone>(); z.prompt = () => "[E] Prender o gancho no " + q.def.name; z.use = p => Hook(q); hookZones.Add(g); } }
    }

    void Update()
    {
        float dt = Time.deltaTime; var p = Game.I.player; if (hookInHand) { HookZones(); if (p.Driving || p.held || (p.transform.position - transform.position).magnitude > 30) { hookInHand = false; ClearHooks(); Game.I.Say("O gancho voltou para o caminhão."); } }
        // nobody holds the lever any more: a car that hangs on the cable is let down before the truck drives off or the player goes away
        if (hooked && humT <= 0 && Time.time - pulled > 1 && ((p.transform.position - transform.position).magnitude > 28 || car.driver && Mathf.Abs(car.speed) > 2.5f)) { var h = hooked; hooked = null; Free(h, true); Game.I.Say("O cabo se soltou e o " + h.def.name + " ficou no chão.", UI.Yellow); }
        if (humT > 0) humT -= dt; if (humT > 0 || hum.isPlaying) { if (humT > 0 && !hum.isPlaying) hum.Play(); hum.volume = Mathf.MoveTowards(hum.volume, humT > 0 ? .34f * Settings.SfxVol : 0, dt * 3); hum.pitch = Mathf.Lerp(hum.pitch, humT > 0 ? 1 : .8f, dt * 6); if (humT <= 0 && hum.volume <= .001f) hum.Pause(); } bool work = k > .001f || load || hooked, lit = work && Mathf.Repeat(Time.time, .8f) < .4f; for (int i = 0; i < 2; i++) { var m = work && lit == (i == 0) ? bulbOn : bulbOff; if (bulbs[i].sharedMaterial != m) bulbs[i].sharedMaterial = m; } bool night = Game.I.hour > 18 || Game.I.hour < 6; if (glow.enabled != (work && night)) glow.enabled = work && night; if (glow.enabled) glow.intensity = 1.1f + (lit ? .7f : 0);
        // driving off with the bed out: it folds itself when nothing hangs on it
        if (car.driver && k > 0 && !hooked) { want = 0; k = Mathf.MoveTowards(k, 0, dt / 2.4f); Pose(); humT = .1f; if (Mathf.Abs(car.speed) > 1.5f) dmg += load ? dt * .03f : 0; } if (car.driver && hooked && Mathf.Abs(car.speed) > .8f && Time.time > warnT) { warnT = Time.time + 4; Game.I.Say("Tem um carro no cabo! Puxe ou desça antes de andar.", UI.Yellow); }
        if (!dual) Dual();
    }
    /// The inner tyres of the back axle.
    void Dual() { dual = true; var m = car.body.model.Find("lodw", "trim") ?? car.body.model.Find("wheel", "trim"); foreach (var id in new[] { "wheelRL", "wheelRR" }) { var s = car[id]; if (s == null || !s.part || !m) { dual = false; continue; } if (!s.part.Vis.Find("dupla")) { Kit.MeshObj(s.part.Vis, m, car.body.trim, s.part.Vis.InverseTransformVector(transform.right * (id == "wheelRL" ? .27f : -.27f)), null, null, "dupla"); } } }
    void FixedUpdate()
    {
        if (!car) return; if (Mathf.Abs(car.rb.mass - car.TargetMass - (load ? load.def.mass : 0)) > 1) Weight(); if (car.rb.isKinematic) { lastV = vs = Vector3.zero; return; } if (hooked) { var hv = car.rb.linearVelocity; car.rb.linearVelocity = new Vector3(hv.x * .8f, hv.y, hv.z * .8f); }
        var v = car.rb.linearVelocity; vs = Vector3.Lerp(vs, v, .22f); /* the rattle of the suspension does not count */ float a = (vs - lastV).magnitude / Time.fixedDeltaTime; var lastS = lastV; lastV = vs; if (tail) { tailT -= Time.fixedDeltaTime; if (tailT <= 0 || tail.rb.isKinematic) { if (!tail.rb.isKinematic) tail.rb.linearVelocity = Vector3.zero; tail.Hand(!tail.Moto); tail = null; } } if (!load) { shake = 0; return; } var ac = (vs - lastS) / Time.fixedDeltaTime; Slide_(ac, v.magnitude, Time.fixedDeltaTime); if (!load) return; float lim = Secure ? 9.5f : 4.2f; shake = Mathf.Lerp(shake, a > lim ? Mathf.Clamp01((a - lim) / 12) : 0, .08f); if (a > lim && v.magnitude > 1) dmg = Mathf.Min(1, dmg + (a - lim) * (Secure ? .00012f : .0009f)); if (!Secure && v.magnitude > 3 && Time.time > warnT) { warnT = Time.time + 6; Game.I.Say("O carro está escorregando na plataforma! Pare e prenda as rodas com as cintas.", UI.Yellow); Sfx.At("clunk", load.transform.position, .7f, .8f); }
    }
    void OnCollisionEnter(Collision c) { if (load && !Secure && Level && c.relativeVelocity.magnitude > 5.5f && c.collider.gameObject.layer != 9) { slidV += deck.InverseTransformDirection(c.relativeVelocity) * -.35f; slidV.y = 0; } if (load && c.relativeVelocity.magnitude > 4 && c.collider.gameObject.layer != 9) dmg = Mathf.Min(1, dmg + c.relativeVelocity.magnitude * (Secure ? .012f : .03f)); }
    void LateUpdate()
    {
        if (load) { if (!load.gameObject) load = null; else Sit(); } bool show = hookInHand || hooked || !load; if (rope.enabled != show) { rope.enabled = show; hook.gameObject.SetActive(show); } if (!show) return; var w = deck.TransformPoint(WinchAt - new Vector3(0, DeckY, 0)); Vector3 end; var p = Game.I.player; if (hookInHand) { var ct = p.cam.transform; end = p.third ? p.transform.position + Vector3.up : ct.position + ct.forward * .72f + ct.right * .30f - ct.up * .34f; } else if (hooked) end = hooked.transform.TransformPoint(new Vector3(0, .34f + (hooked.def.wr - .29f), sign * (hooked.def.len / 2 - .02f))); else end = DeckW(Z0 + .22f, .06f);
        var edge = DeckW(Z0 + .24f, .03f); bool two = !(hookInHand || hooked) || deck.InverseTransformPoint(end).z > Z0; if (two) { rope.positionCount = 2; rope.SetPosition(0, w); rope.SetPosition(1, end); } else { rope.positionCount = 6; rope.SetPosition(0, w); rope.SetPosition(1, edge); float sag = hookInHand ? .35f : .05f; for (int i = 1; i <= 4; i++) { float t = i / 4f; rope.SetPosition(1 + i, Vector3.Lerp(edge, end, t) + Vector3.down * sag * 4 * t * (1 - t) * Mathf.Min(1, (edge - end).magnitude / 6)); } }
        hook.position = end; var dir = end - (two ? w : edge); if (dir.sqrMagnitude > .01f) hook.rotation = Quaternion.LookRotation(dir);
    }
    public Vector3 DeckTail { get { return DeckW(Z0 + .2f, .5f); } }
    public string Slid { get { return slid.ToString("F2") + " v " + slidV.ToString("F2") + " acc " + dbgA.ToString("F2") + " deck " + deckPos.z.ToString("F2") + " tail " + Z0.ToString("F2") + " level " + Level + " secure " + Secure; } } Vector3 dbgA;
    public string Info() { return "k=" + k.ToString("F2") + " load=" + (load ? load.def.id : "-") + " hooked=" + (hooked ? hooked.def.id : "-") + " straps=" + straps + " dmg=" + dmg.ToString("F3") + " u=" + u.ToString("F1") + "/" + uEnd.ToString("F1"); }
    /// Holds the levers (tests).
    public void Pull(bool winch, float dt) { if (winch) Winch(dt); else Bed(dt); } public void Want(float w) { want = w; }
}
