using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A mission load you carry in your hands. Lives only as long as its Haul; never written as a loose item into the save.
public class CargoItem : Carryable
{
    public Haul haul; public int index; public override string Title { get { return haul != null ? haul.things[index].name : "carga"; } }
    protected override void Awake() { }
    public void Init(float mass) { MakePhysical(mass); rb.isKinematic = true; }
    public override string Prompt(Player p) { return haul == null || haul.Done ? null : haul.PickPrompt(index, p); }
    public override void Use(Player p) { if (haul != null) haul.Pick(index, p); }
    void OnCollisionEnter(Collision c) { float v = c.relativeVelocity.magnitude; if (Time.timeSinceLevelLoad < 4 || v < 1.1f) return; Sfx.At("dropsoft", transform.position, Mathf.Clamp01(v / 7) * .8f + .1f); if (haul != null) haul.Bump(index, v); }
}
/// The place on a vehicle where cargo goes in and out.
public class CargoDoor : Zone
{
    public Haul haul; public Car car; public override string Prompt(Player p) { return haul == null ? null : haul.DoorPrompt(this, p); } public override void Use(Player p) { if (haul != null) haul.DoorUse(this, p); }
}

/// Real deliveries: fetch things by hand, put them in a vehicle, drive, take them out and hand them over. Any number of things, each with its own start and goal.
/// Where every thing is lives in the save (mf_<quest>_c<i>...), so nothing gets lost on loading, on leaving the car or when changing vehicles.
public class Haul : Act
{
    public class Thing { public string name, art = "o", where, goal, say, npc; public Func<Vector3> from, to; public Action<Transform> look; public bool big; public float mass = 3, size = .3f; public CargoItem it; public Car car; public GameObject pad; public float anim = 1, turn; public Vector3 a, b; public Quaternion qa; public string The { get { return art + " " + name; } } }
    public readonly List<Thing> things = new List<Thing>(); public Func<Car, bool> car; public Car Loan; public string carText = "Pegue um carro seu que esteja funcionando.", load, broken = "Quebrou tudo...", late = "O tempo acabou!", clock = "Tempo"; public float fragile, seconds, left, health = 100; public bool night, started, loadOnly; public Action<float> scored;
    const int Home = 0, Hand = 1, Aboard = 2, There = 3, Loose = 4; float t, shake, saveT, hurtT, warnT; Vector3 lastV, force, smooth; readonly List<CargoDoor> doors = new List<CargoDoor>();
    public Haul Add(string art, string name, Func<Vector3> from, string where, Func<Vector3> to, string goal, Action<Transform> look, string say = null, bool big = false, string npc = null) { things.Add(new Thing { art = art, name = name, from = from, where = where, to = to, goal = goal, look = look, say = say, big = big, npc = npc, mass = big ? 40 : 3 }); return this; }
    static Player P { get { return Game.I.player; } } static Vector3 Me { get { return P.Driving ? P.car.transform.position : P.transform.position; } }
    static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }
    string K(string k) { return "mf_" + quest + "_c" + k; } int St(int i) { return (int)Story.V(K(i + "")); } void St(int i, int s) { Story.Set(K(i + ""), s); }
    bool Any(int s) { for (int i = 0; i < things.Count; i++) if (St(i) == s) return true; return false; } bool Out(int i) { int s = St(i); return s == Home || s == Loose; }
    bool Night { get { return Game.I.hour >= 19 || Game.I.hour < 5; } }

    // ---------- vehicles
    bool Fits(Car c) { return c && c.motor && (Minis.IsLoan(c) ? c == Loan || car == null || car(c) : c.owned && (car == null || car(c)) && (c == P.car || c.motor.running || Story.Has("ran_" + c.def.id))) && (Missions.Cargo(c) || !things.Any(x => x.big)); }
    Car Best(Vector3 at, float r) { Car b = null; foreach (var c in Car.All) if (Fits(c)) { float d = Flat(c.transform.position, at); if (d < r) { r = d; b = c; } } return b; }
    public static bool Fem(Car c) { var n = c.def.name.ToLower(); return c.Moto || n.Contains("kombi") || n.Contains("bras") || n.Contains("saveiro") || n.Contains("c-20") || n.Contains("variant") || n.Contains("parati") || n.Contains("strada") || n.Contains("belina"); }
    public static string In(Car c) { return (Fem(c) ? "na " : "no ") + Nick(c); } public static string Of(Car c) { return (Fem(c) ? "da " : "do ") + Nick(c); } static string Nick(Car c) { if (c.Moto) return "moto"; var n = c.def.name; int k = n.IndexOf(' '); return k > 0 && k < n.Length - 2 && !char.IsDigit(n[0]) ? n.Substring(k + 1) : n; }
    static bool Bed(Car c) { return c.def.body == "pickup" || c.def.id == "c20"; } static bool Van(Car c) { return c.def.kind == Kind.Van && !Bed(c); }
    /// Where the n-th thing rides (car space).
    static Vector3 Place(Car c, int n, Thing x)
    {
        var s = c.SeatPos(1); if (c.Moto) return new Vector3(0, s.y + .04f + n * (x.size * .9f), s.z - .42f); if (Bed(c)) return new Vector3(n % 2 == 0 ? -.3f : .32f, x.big ? .62f : .64f, -c.def.len * (.24f + .09f * (n / 2))) + (x.big ? new Vector3(.3f, 0, -.05f) : Vector3.zero);
        if (x.big) return new Vector3(0, s.y - .28f, s.z - 1.35f); if (Van(c) && n > 0) return new Vector3(n % 2 == 0 ? .32f : -.3f, s.y - .12f, s.z - .95f - .42f * ((n - 1) / 2)); return n == 0 ? s + new Vector3(0, .04f, .04f) : new Vector3(n % 2 == 0 ? -.33f : .33f, s.y + .04f, s.z - .82f - .3f * ((n - 1) / 2));
    }
    void Doors()
    {
        doors.RemoveAll(d => !d || !d.car); foreach (var c in Car.All)
        {
            bool want = c && !c.driver && Fits(c) && (c.transform.position - P.transform.position).sqrMagnitude < 400 || c && things.Any(x => x.car == c); var old = doors.Find(d => d.car == c); if (!want || old) continue; bool back = c.Moto || Bed(c) || things.Any(x => x.big) || c.def.id == "fiorino" && things.Any(x => x.big);
            var z = Kit.Trigger(c.transform, back ? new Vector3(0, .85f, -c.def.len / 2 - .08f) : new Vector3(c.def.wid / 2 + .08f, .85f, c.SeatPos(1).z - .1f), back ? new Vector3(Mathf.Min(c.def.wid, 1.3f), .8f, .4f) : new Vector3(.3f, .6f, .7f), "cargo"); if (c.Moto) { z.transform.localPosition = new Vector3(0, c.SeatPos(0).y + .05f, c.SeatPos(0).z - .5f); z.size = new Vector3(.34f, .3f, .34f); /* smaller than the saddle zone, or that one wins */ }
            z.gameObject.layer = 11; var k = z.gameObject.AddComponent<CargoDoor>(); k.haul = this; k.car = c; doors.Add(k);
        }
    }
    static string DoorName(Car c) { return c.Moto ? "no bagageiro da moto" : Bed(c) ? "na caçamba " + Of(c) : In(c); }
    int Held { get { var h = P.held as CargoItem; return h && h.haul == this ? h.index : -1; } }
    /// The thing in this car whose goal is closest comes out first.
    int InCar(Car c) { int b = -1; float d = 1e9f; for (int i = 0; i < things.Count; i++) if (things[i].car == c && things[i].anim >= 1) { float q = Flat(Goal(things[i]), c.transform.position); if (q < d) { d = q; b = i; } } return b; }
    public string DoorPrompt(CargoDoor d, Player p)
    {
        if (Done || p.Driving) return null; int h = Held; if (h >= 0) return "[E] Pôr " + things[h].The + " " + DoorName(d.car); if (p.held) return null; int i = InCar(d.car); if (i < 0) return null; var x = things[i];
        if (x.big) return Flat(d.car.transform.position, x.to()) < 16 ? "[E] Descer " + x.The + " com o carrinho de mão" : Cap(x.The) + " está " + In(d.car) + "\nEncoste mais perto da entrega para descer"; return "[E] Tirar " + x.The + " " + Of(d.car);
    }
    public void DoorUse(CargoDoor d, Player p)
    {
        if (Done || p.Driving) return; int h = Held; if (h >= 0) { p.held = null; Board(h, d.car); return; } if (p.held) return; int i = InCar(d.car); if (i < 0) return; var x = things[i];
        if (x.big) { if (Flat(d.car.transform.position, x.to()) >= 16) { Sfx.Play("error"); return; } x.car = null; Sfx.Play("clunk", .7f); Slide(i, Ground(x.to()), true); return; } x.car = null; x.it.transform.SetParent(null, true); p.Pick(x.it); St(i, Hand); Sfx.Play("clunk", .6f);
    }
    void Board(int i, Car c, bool quick = false)
    {
        var x = things[i]; int n = things.Count(o => o.car == c); x.car = c; St(i, Aboard); Story.Set(K(i + "car"), PartDB.Cars.IndexOf(c.def.Stock) + 1); Freeze(x); x.it.transform.SetParent(c.transform, true); x.it.transform.localScale = Vector3.one; x.a = x.it.transform.localPosition; x.qa = x.it.transform.localRotation; x.b = Place(c, n, x); x.turn = x.big && !Bed(c) ? 90 : 0; x.anim = quick ? .99f : 0; if (!quick) Sfx.At(c.Moto ? "clunk" : "pickup", c.transform.position, .8f); lastV = Vector3.zero; shake = 0; Begin();
    }
    void Begin() { if (started) return; started = true; if (seconds > 0 && !Story.Has(K("t"))) { left = seconds; Game.I.Say(clock + ": " + Mathf.RoundToInt(seconds) + " s. Valendo!", UI.Yellow); } }
    static void Freeze(Thing x) { x.it.held = false; if (x.it.rb) x.it.rb.isKinematic = true; foreach (var k in x.it.GetComponentsInChildren<Collider>()) k.enabled = false; }
    void Slide(int i, Vector3 to, bool truck) { var x = things[i]; Freeze(x); x.it.transform.SetParent(null, true); x.a = x.it.transform.position; x.qa = x.it.transform.rotation; x.b = to; x.anim = 0; x.turn = 0; St(i, There); if (truck) { var g = Kit.Node(x.it.transform, new Vector3(0, 0, -.45f), "carrinho"); Deco.Prop("hand_truck", g.transform, Vector3.zero, 180); UnityEngine.Object.Destroy(g, 1.7f); } Handed(i); }

    // ---------- picking up and handing over
    public string PickPrompt(int i, Player p)
    {
        var x = things[i]; int s = St(i); if (s == There || s == Aboard || p.Driving) return null; if (night && !Night) return Cap(x.The) + "\nSó depois das 19h"; if (p.held) return null; if (!x.big) return "[E] Pegar " + x.The; return Best(x.it.transform.position, 11) ? "[E] Carregar " + x.The + " com o carrinho de mão" : Cap(x.The) + "\nPesado! Encoste um carro com espaço aqui do lado";
    }
    public void Pick(int i, Player p) { var x = things[i]; if (p.held || Done || p.Driving || night && !Night || !Out(i)) return; if (x.big) { var c = Best(x.it.transform.position, 11); if (!c) { Sfx.Play("error"); return; } Board(i, c); var g = Kit.Node(x.it.transform, new Vector3(0, 0, -.45f), "carrinho"); Deco.Prop("hand_truck", g.transform, Vector3.zero, 180); UnityEngine.Object.Destroy(g, 1.6f); return; } p.Pick(x.it); St(i, Hand); }
    void Give(int i) { if (Held == i) P.held = null; Slide(i, Ground(Goal(things[i])) + Vector3.up * .01f, false); }
    void Handed(int i) { var x = things[i]; Sfx.Play("coin"); if (x.pad) UnityEngine.Object.Destroy(x.pad); if (x.say != null) Game.I.Say(x.say, UI.Cream); StoryBus.Fire("cargo:" + quest, i); }
    readonly List<GameObject> stands = new List<GameObject>();
    /// A low wooden table under everything that waits to be fetched.
    void Stands() { foreach (var g in things.Where((x, i) => !x.big && St(i) != There).GroupBy(x => { var p = x.from(); return Mathf.RoundToInt(p.x) + ":" + Mathf.RoundToInt(p.z); })) { int n = g.Count(); var o = Kit.Node(null, Ground(g.First().from()), "mesinha"); float w = .55f * n + .1f; Kit.Box(o.transform, new Vector3((n - 1) * .275f, .5f, 0), new Vector3(w, .04f, .5f), M("b98350"), true); foreach (float sx in new[] { -w / 2 + .05f, w / 2 - .05f }) foreach (float sz in new[] { -.2f, .2f }) Kit.Box(o.transform, new Vector3((n - 1) * .275f + sx, .24f, sz), new Vector3(.05f, .48f, .05f), M("7a4f2a"), false); stands.Add(o); } Physics.SyncTransforms(); }
    /// In front of a shop door, dx metres to the side.
    public static Func<Vector3> At_(string place, float dx = 0, float dz = 0) { return () => { float y; var p = Folk.At(place, out y); return p + Quaternion.Euler(0, y, 0) * new Vector3(dx, 0, dz); }; } public static Func<Vector3> At_(Vector3 p) { return () => p; }
    static Vector3 Ground(Vector3 p) { RaycastHit h; return Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, out h, 6, 1, QueryTriggerInteraction.Ignore) ? h.point : p; }
    static Vector3 Goal(Thing x) { if (x.npc != null) { var n = Npc.Find(x.npc); if (n && !n.Hidden && Flat(n.transform.position, x.to()) < 60) return n.transform.position + n.transform.forward * .75f; } return x.to(); }
    void Pads() { for (int i = 0; i < things.Count; i++) { var x = things[i]; if (St(i) == There) { if (x.pad) UnityEngine.Object.Destroy(x.pad); continue; } var g = Goal(x); if (x.pad) { if (Flat(x.pad.transform.position, g) > .8f) x.pad.transform.position = Ground(g); continue; } int k = i; x.pad = Kit.Node(null, Ground(g), "entrega"); Kit.Torus(x.pad.transform, Vector3.up * .03f, .5f, .03f, Kit.Glow(Kit.Hex("ff7fb5"), 1.6f)); var b = x.pad.AddComponent<BoxCollider>(); b.isTrigger = true; b.center = Vector3.up * .5f; b.size = new Vector3(1, 1, 1); Simple.On(x.pad, () => Held == k ? "[E] Entregar " + things[k].The : null, p => { if (Held == k) Give(k); }, 3); x.pad.SetActive(Held == i || St(i) == Loose); } }
    static string Cap(string s) { return char.ToUpper(s[0]) + s.Substring(1); }

    // ---------- the act
    bool timed; public override void Start()
    {
        if (!timed) { timed = true; seconds = Dif.Time_(seconds); } health = Story.Has(K("hp")) ? Story.V(K("hp")) : 100; left = Story.Has(K("t")) ? Story.V(K("t")) : seconds; Stands(); for (int i = 0; i < things.Count; i++)
        {
            var x = things[i]; int s = St(i); var g = Kit.Node(null, Ground(s == There ? Goal(x) : x.from()), "carga_" + i); x.look(g.transform); foreach (var c in g.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c); x.it = g.AddComponent<CargoItem>(); x.it.haul = this; x.it.index = i; x.it.Init(x.mass); x.size = x.it.GetComponent<BoxCollider>().size.y;
            if (s == Home) { int same = things.Take(i).Count(o => Flat(o.from(), x.from()) < .6f); if (same > 0) g.transform.position = Ground(x.from() + new Vector3(.55f * same, 0, 0)); }
            if (s == Hand || s == Loose) { St(i, Loose); g.transform.position = new Vector3(Story.V(K(i + "x")), Story.V(K(i + "y")) + .1f, Story.V(K(i + "z"))); started = true; x.it.rb.isKinematic = false; }
            if (s == There) Freeze(x); if (s == Aboard) { started = true; Car best = null; float d = 1e9f; int id = (int)Story.V(K(i + "car")) - 1; foreach (var c in Car.All) if (c && c.motor && (c.owned || Minis.IsLoan(c)) && PartDB.Cars.IndexOf(c.def.Stock) == id) { float q = Flat(c.transform.position, Me); if (q < d) { d = q; best = c; } } if (best) Board(i, best, true); else ToHome(i); }
        }
    }
    void ToHome(int i) { var x = things[i]; St(i, Home); x.car = null; if (Held == i) P.held = null; x.it.held = false; x.it.transform.SetParent(null, true); x.it.transform.SetPositionAndRotation(Ground(x.from() + new Vector3(.55f * things.Take(i).Count(o => Flat(o.from(), x.from()) < .6f), 0, 0)), Quaternion.identity); if (x.it.rb) x.it.rb.isKinematic = true; foreach (var k in x.it.GetComponentsInChildren<Collider>()) k.enabled = true; }
    /// Broken or too late: a fresh load waits at the start, the vehicle stays with the player.
    void Again(string why) { for (int i = 0; i < things.Count; i++) if (St(i) != There || seconds > 0) { foreach (var tr in things[i].it.GetComponentsInChildren<Transform>()) if (tr.name == "carrinho") UnityEngine.Object.Destroy(tr.gameObject); ToHome(i); } health = 100; left = seconds; started = false; Story.Set(K("hp"), 0); Story.Set(K("t"), 0); shake = 0; Game.I.Say(why + "  Tem outra carga esperando no começo.", UI.Pink); Sfx.Play("lose"); StoryBus.Fire("mission_fail:" + quest); }
    void Hurt(float v) { if (fragile <= 0 || Done) return; health -= v; if (health <= 0) Again(broken); }
    public void Bump(int i, float v) { if (St(i) == Loose && v > 2.6f) Hurt((v - 2.2f) * fragile * 4); }
    public override void Tick(float dt)
    {
        for (int i = 0; i < things.Count; i++)
        {
            var x = things[i]; if (!x.it) continue; if (x.anim < 1) { x.anim = Mathf.Min(1, x.anim + dt / (x.big ? 1.5f : .45f)); float u = Mathf.SmoothStep(0, 1, x.anim); var p = Vector3.Lerp(x.a, x.b, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * .25f; var q = Quaternion.Slerp(x.qa, Quaternion.Euler(0, x.turn, 0), u); if (x.car) { x.it.transform.localPosition = p; x.it.transform.localRotation = q; } else x.it.transform.SetPositionAndRotation(p, q); if (x.anim >= 1 && x.car) Sfx.At("dropsoft", x.it.transform.position, .5f); }
            int s = St(i); if (s == Hand && Held != i) { St(i, Loose); s = Loose; Keep(i); } if (s == Aboard && !x.car) { ToHome(i); Game.I.Say(Cap(x.The) + " voltou para o começo.", UI.Yellow); }
            if (s == Loose && Flat(x.it.transform.position, Goal(x)) < 1.7f) Give(i); else if (s == Loose && (x.it.transform.position.y < Ground(x.it.transform.position + Vector3.up * 40).y - 60 || x.it.transform.position.y < -4)) ToHome(i);
        }
        if (started && seconds > 0 && !(night && !Night && !started)) { left -= dt; if (left <= 0) { Again(late); return; } } t -= dt; if (t <= 0) { t = .4f; Doors(); Pads(); for (int i = 0; i < things.Count; i++) if (things[i].pad) things[i].pad.SetActive(Held == i); }
        saveT -= dt; if (saveT <= 0) { saveT = 1; if (started) { Story.Set(K("hp"), Mathf.Max(1, health)); if (seconds > 0) Story.Set(K("t"), Mathf.Max(1, left)); } for (int i = 0; i < things.Count; i++) if (St(i) == Loose || St(i) == Hand) Keep(i); }
        if (loadOnly && things.All(x => x.anim >= 1 && x.car)) { Done = true; foreach (var d in doors) if (d) UnityEngine.Object.Destroy(d.gameObject); doors.Clear(); foreach (var x in things) if (x.pad) UnityEngine.Object.Destroy(x.pad); return; } if (things.All(x => x.anim >= 1) && Enumerable.Range(0, things.Count).All(i => St(i) == There)) { Done = true; if (scored != null) scored(health); Clear(false); }
    }
    void Keep(int i) { var p = Held == i ? P.transform.position + Vector3.up * .4f : things[i].it.transform.position; Story.Set(K(i + "x"), p.x); Story.Set(K(i + "y"), p.y); Story.Set(K(i + "z"), p.z); }
    const float Calm = 7.2f; public float Shake_ { get { return shake; } } public float Health { get { return health; } }
    public override void Fixed(float dt)
    {
        // Only what the load would really feel counts: hard braking, fast corners, crashes and flying over bumps. The small trembling of wheels and engine averages out.
        var c = P.Driving ? P.car : null; if (fragile <= 0 || !c || c.rb.isKinematic || !things.Any(x => x.car == c)) { lastV = smooth = c ? c.rb.linearVelocity : Vector3.zero; force = Vector3.zero; shake = 0; return; }
        smooth = Vector3.Lerp(smooth, c.rb.linearVelocity, 1 - Mathf.Exp(-dt * 14)); var a = (smooth - lastV) / dt; lastV = smooth; a.y *= .45f; force = Vector3.Lerp(force, a, 1 - Mathf.Exp(-dt * 7)); shake = force.magnitude; warnT -= dt;
        if (shake > Calm) { hurtT += dt; if (hurtT > .12f) { Hurt(Mathf.Min(shake - Calm, 14) * dt * fragile * .9f); if (warnT < 0) { warnT = 5; Game.I.Say(Cap(things.First(x => x.car == c).The) + " balançou! Freie e vire com calma.", UI.Yellow); } } } else hurtT = 0;
    }
    int Next()
    { // what to do first: in the hands, then what still waits, then what is on board and closest
        int h = Held; if (h >= 0) return h; int b = -1; float d = 1e9f; var me = Me; for (int pass = 0; pass < 2 && b < 0; pass++) for (int i = 0; i < things.Count; i++) if (pass == 0 ? Out(i) : St(i) == Aboard) { var x = things[i]; float q = Flat(pass == 0 ? x.it.transform.position : x.to(), me); if (q < d) { d = q; b = i; } } return b;
    }
    string Count { get { int n = 0; for (int i = 0; i < things.Count; i++) if (St(i) == There) n++; return things.Count > 1 ? "  (" + n + "/" + things.Count + ")" : ""; } }
    public override string Text { get { Vector3? a; return Say(out a); } } public override Vector3? At { get { Vector3? a; Say(out a); return a; } }
    /// For the guide.
    public string Describe() { return string.Join(" > ", things.Select(x => "pegar " + x.The + " " + x.where + (loadOnly ? " e pôr na moto" : ", pôr no carro e entregar " + x.goal))) + (seconds > 0 ? " [" + seconds + " s]" : "") + (fragile > 0 ? " [carga frágil]" : "") + (things.Any(x => x.big) ? " [carro de carga]" : "") + (night ? " [noite]" : "") + " {" + carText + "}"; }
    string Say(out Vector3? at)
    {
        at = null; int i = Next(); if (i < 0 || !things[i].it) return ""; var x = things[i]; var pos = x.it.transform.position; int s = St(i); var goal = Goal(x); if (night && !started && !Night) { at = pos + Vector3.up; return "Isso só acontece à noite (depois das 19h). Espere, ou durma mais tarde."; }
        if (s == Hand) { if (Flat(P.transform.position, goal) < 32) { at = goal + Vector3.up; return "Entregue " + x.The + " " + x.goal + "." + Count; } var c = Best(P.transform.position, 60); if (c) { var d = doors.Find(o => o && o.car == c); at = d ? d.transform.position : c.transform.position + Vector3.up; return "Ponha " + x.The + " " + DoorName(c) + "." + (Bed(c) || c.Moto ? "" : things.Any(o => o.big) ? "  (porta de trás)" : "  (lado do passageiro)"); } c = Any1(); at = c ? c.transform.position + Vector3.up * 1.8f : (Vector3?)null; return "Falta um carro por perto. " + carText + "\n[G] deixa " + x.The + " no chão."; }
        if (s != Aboard)
        {
            var c = Best(pos, 45); if (!c && !(P.Driving && Fits(P.car))) { c = Any1(); if (c && Flat(P.transform.position, pos) > 20 || x.big) { at = c ? c.transform.position + Vector3.up * 1.8f : pos + Vector3.up; return carText; } } at = pos + Vector3.up * .7f; string w = s == Loose ? "" : " " + x.where;
            if (P.Driving) return Flat(Me, pos) < 11 ? "Pare aqui, desça e pegue " + x.The + w + "." + Count : "Vá buscar " + x.The + w + "." + Count; return (x.big ? "Carregue " : "Pegue ") + x.The + (s == Loose ? " do chão" : w) + "." + Count;
        }
        if (!P.Driving && Flat(x.car.transform.position, goal) < 32 || P.car == x.car && Flat(Me, goal) < 9) { at = P.Driving ? goal + Vector3.up : DoorAt(x.car); return P.Driving ? "Pare aqui, desça e tire " + x.The + " " + Of(x.car) + "." : (x.big ? "Desça " : "Tire ") + x.The + " " + Of(x.car) + "." + Count; }
        if (P.car == x.car) { at = goal + Vector3.up * 1.4f; return "Vá entregar " + x.The + " " + x.goal + "." + (fragile > 2 ? " Sem freada brusca!" : "") + Count; } at = DoorAt(x.car); return P.Driving ? Cap(x.The) + " ficou " + In(x.car) + ". Volte e troque de carro, ou passe a carga para este." : (x.car.Moto ? "Suba " : "Entre ") + In(x.car) + " e vá entregar " + x.The + " " + x.goal + "." + Count;
    }
    Vector3 DoorAt(Car c) { var d = doors.Find(o => o && o.car == c); return d ? d.transform.position : c.transform.position + Vector3.up; } Car Any1() { return Loan && Fits(Loan) ? Loan : Best(P.transform.position, 1e9f); }
    public override void Gui()
    {
        if (!started) return; float y = 34; if (seconds > 0) Trip.Box(ref y, clock + "   " + (left < 10 ? left.ToString("F1") : Mathf.CeilToInt(left).ToString()) + " s", left / seconds, left < seconds * .2f ? UI.Red : UI.Yellow); if (fragile > 0) Trip.Box(ref y, load ?? Cap(things[0].name), health / 100, health > 45 ? UI.Pink : UI.Red);
    }
    void Clear(bool all) { foreach (var g in stands) if (g) UnityEngine.Object.Destroy(g, all ? 0 : 40); stands.Clear(); foreach (var d in doors) if (d) UnityEngine.Object.Destroy(d.gameObject); doors.Clear(); foreach (var x in things) { if (x.pad) UnityEngine.Object.Destroy(x.pad); if (!x.it) continue; if (P && P.held == x.it) P.held = null; if (all) UnityEngine.Object.Destroy(x.it.gameObject); else UnityEngine.Object.Destroy(x.it.gameObject, 40); } }
    public override void Stop() { Clear(!Done || loadOnly); }
    /// One real move per call: the same methods the player triggers.
    public override void Test()
    {
        if (things.Any(x => x.anim < 1)) return; if (night && !Night) Game.I.hour = 21; int i = Next(); if (i < 0) return; var x = things[i]; int s = St(i); var goal = Goal(x); if (s == Aboard && Flat(x.car.transform.position, goal) < 15) { if (P.Driving) { P.Leave(); return; } Doors(); var d = doors.Find(o => o.car == x.car); if (d && InCar(x.car) >= 0) DoorUse(d, P); return; }
        if (s == Aboard) { if (!P.Driving) { x.car.fallen = false; P.Enter(x.car); return; } x.car.rb.isKinematic = true; x.car.Place(Ground(goal) + Vector3.right * 4 + Vector3.up * .3f, 0); lastV = Vector3.zero; shake = 0; Physics.SyncTransforms(); return; }
        if (s == Hand) { if (Flat(P.transform.position, goal) < 8 || Any(Aboard) && Flat(P.transform.position, goal) < 32) { P.Teleport(Ground(goal) + Vector3.up * .3f, 0); Give(i); return; } var c = Any1(); if (!c) return; Doors(); var d = doors.Find(o => o.car == c); if (d) DoorUse(d, P); else { c.rb.isKinematic = true; c.Place(P.transform.position + Vector3.right * 3, 0); Physics.SyncTransforms(); } return; }
        if (P.Driving) { P.Leave(); return; } P.Teleport(x.it.transform.position + Vector3.back + Vector3.up * .2f, 0); if (x.big && !Best(x.it.transform.position, 11)) { var c = Any1(); if (c) { c.rb.isKinematic = true; c.Place(x.it.transform.position + Vector3.right * 4 + Vector3.up * .2f, 0); Physics.SyncTransforms(); } return; } Pick(i, P);
    }

    /// Load something first, then do the trip with it on board (newspapers that are thrown on the way).
    public class Relay : Act
    {
        public Haul first; public Func<Trip> then; public Trip trip; string K { get { return "mf_" + quest + "_cr"; } } Act Cur { get { return trip ?? (Act)first; } } public override string Text { get { return Cur.Text; } } public override Vector3? At { get { return Cur.At; } }
        public override void Start() { first.quest = quest; if (Story.Has(K)) Next(); else first.Start(); } void Next() { Story.Set(K); trip = then(); trip.quest = quest; trip.Start(); }
        public override void Tick(float dt) { if (trip == null) { first.Tick(dt); if (first.Done) Next(); } else { trip.Tick(dt); Done = trip.Done; } } public override void Fixed(float dt) { Cur.Fixed(dt); } public override void Gui() { if (trip != null) trip.Gui(); } public override void Stop() { first.Stop(); if (trip != null) trip.Stop(); } public override void Test() { Cur.Test(); }
    }

    // ---------- what the loads look like
    static Material M(string h, float s = .3f) { return Kit.Mat(Kit.Hex(h), s); }
    static void Tray(Transform t, float w, float d) { Kit.Box(t, new Vector3(0, .015f, 0), new Vector3(w, .03f, d), M("f4ead8"), false); }
    public static void Cake(Transform t) { Kit.Cyl(t, new Vector3(0, .01f, 0), .2f, .02f, M("e9c46a", .7f), null, false, 28); string[] c = { "fff3f7", "ff9cc4", "fff3f7" }; float[] r = { .165f, .12f, .078f }; for (int i = 0; i < 3; i++) { float y = .02f + i * .095f; Kit.Cyl(t, new Vector3(0, y + .0475f, 0), r[i], .095f, M(c[i], .35f), null, false, 28); Kit.Torus(t, new Vector3(0, y + .012f, 0), r[i], .011f, M(i % 2 == 0 ? "ff7fb5" : "ffffff", .4f)); for (int k = 0; k < 8 - i * 2; k++) { float a = k * Mathf.PI * 2 / (8 - i * 2); Kit.Ball(t, new Vector3(Mathf.Cos(a) * (r[i] - .018f), y + .1f, Mathf.Sin(a) * (r[i] - .018f)), Vector3.one * .024f, M("d8283c", .7f)); } } Kit.Box(t, new Vector3(0, .325f, 0), new Vector3(.07f, .035f, .012f), M("e9c46a", .7f), false); }
    public static void Jars(Transform t) { Kit.Box(t, new Vector3(0, .02f, 0), new Vector3(.44f, .03f, .3f), M("a9743f"), false); foreach (int s in new[] { -1, 1 }) { Kit.Box(t, new Vector3(0, .07f, s * .15f), new Vector3(.44f, .1f, .015f), M("a9743f"), false); Kit.Box(t, new Vector3(s * .22f, .07f, 0), new Vector3(.015f, .1f, .3f), M("a9743f"), false); } for (int i = 0; i < 12; i++) { var p = new Vector3(-.15f + i % 4 * .1f, .105f, -.09f + i / 4 * .09f); Kit.Cyl(t, p, .038f, .14f, M("9a5520", .85f), null, false, 14); Kit.Cyl(t, p + Vector3.up * .078f, .039f, .018f, M(i % 2 == 0 ? "ff7fb5" : "f6ecd2", .4f), null, false, 14); } }
    public static void Cooler(Transform t) { Kit.Box(t, new Vector3(0, .15f, 0), new Vector3(.5f, .28f, .34f), M("f4f7f8", .15f), false); Kit.Box(t, new Vector3(0, .31f, 0), new Vector3(.53f, .05f, .37f), M("e2eaed", .15f), false); Kit.Box(t, new Vector3(0, .15f, -.174f), new Vector3(.3f, .1f, .008f), M("3f8fc4"), false); Kit.Text(t, new Vector3(0, .15f, -.182f), "PEIXE", .07f, Color.white); }
    public static void Sofa(Transform t) { Deco.Prop("sofa_02", t, Vector3.zero, 0); }
    public static void Chairs(Transform t) { for (int i = 0; i < 4; i++) Deco.Prop("plastic_monobloc_chair_01", t, new Vector3(0, i * .09f, i * -.02f), 0); }
    public static void Flowers(Transform t) { Kit.Cyl(t, new Vector3(0, .13f, 0), .1f, .26f, M("c9ced6", .6f), null, false, 18); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = i == 0 ? 0 : .06f + i * .009f; var p = new Vector3(Mathf.Cos(a) * r, .42f + i % 3 * .05f, Mathf.Sin(a) * r); Kit.Cyl(t, new Vector3(p.x * .6f, .32f, p.z * .6f), .008f, .26f, M("3f7a3a"), null, false, 6); Kit.Cyl(t, p, .055f, .015f, M("f7c21c"), new Vector3(p.z * 260, 0, -p.x * 260), false, 14); Kit.Ball(t, p + Vector3.up * .01f, new Vector3(.05f, .03f, .05f), M("5a3214")); } }
    public static void Bouquet(Transform t) { Kit.Cyl(t, new Vector3(0, .1f, 0), .045f, .2f, M("fff3f7"), null, false, 14); for (int i = 0; i < 12; i++) { float a = i * 2.4f, r = Mathf.Sqrt(i) * .034f; Kit.Ball(t, new Vector3(Mathf.Cos(a) * r, .27f - r * .5f, Mathf.Sin(a) * r), Vector3.one * .062f, M(i % 3 == 0 ? "ffffff" : "ff8fb8", .2f)); } Kit.Torus(t, new Vector3(0, .16f, 0), .05f, .012f, M("e9c46a", .6f)); }
    public static void Box(Transform t) { Deco.Prop("cardboard_box_01", t, Vector3.zero, 0); }
    public static void Parcel(Transform t) { Deco.Prop("cardboard_box_01", t, Vector3.zero, 0, .55f); }
    public static void Plant(Transform t) { Deco.Prop("potted_plant_04", t, Vector3.zero, 0); }
    public static void Lunch(Transform t) { Kit.Box(t, new Vector3(0, .06f, 0), new Vector3(.24f, .1f, .18f), M("c9ced6", .8f), false); Kit.Box(t, new Vector3(0, .12f, 0), new Vector3(.25f, .015f, .19f), M("f6ecd2"), false); Kit.Box(t, new Vector3(0, .131f, 0), new Vector3(.1f, .006f, .1f), M("d8342c"), false); }
    public static void Meds(Transform t) { Kit.Box(t, new Vector3(0, .13f, 0), new Vector3(.18f, .26f, .11f), M("fbfbf7", .1f), false); Kit.Box(t, new Vector3(0, .14f, -.057f), new Vector3(.08f, .025f, .004f), M("2fa35c"), false); Kit.Box(t, new Vector3(0, .14f, -.0575f), new Vector3(.025f, .08f, .004f), M("2fa35c"), false); }
    public static void Papers(Transform t) { for (int i = 0; i < 6; i++) Kit.Box(t, new Vector3(0, .02f + i * .032f, 0), new Vector3(.3f, .026f, .21f), M(i % 2 == 0 ? "f3efe4" : "e2dccb", .1f), false, new Vector3(0, i * 5 % 9 - 4, 0)); Kit.Box(t, new Vector3(0, .1f, 0), new Vector3(.03f, .21f, .22f), M("b98350"), false); }
    public static void Eggs(Transform t) { for (int k = 0; k < 2; k++) { Kit.Box(t, new Vector3(0, .02f + k * .07f, 0), new Vector3(.36f, .04f, .3f), M("a7a19a", .05f), false); for (int i = 0; i < 30; i++) Kit.Ball(t, new Vector3(-.145f + i % 6 * .058f, .055f + k * .07f, -.115f + i / 6 * .058f), new Vector3(.044f, .056f, .044f), M(i % 4 == 0 ? "f3e2cc" : "d9a877", .3f)); } }
    public static void Oil(Transform t) { foreach (int s in new[] { -1, 1 }) Deco.Prop("oil_tin", t, new Vector3(s * .1f, 0, 0), s * 8); }
    public static void Speaker(Transform t) { Deco.Prop("boombox", t, Vector3.zero, 180); }
}
