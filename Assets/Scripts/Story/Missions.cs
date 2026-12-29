using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// One thing the player has to do in the world for a mission step. The quest engine reads Text, At and Done.
public abstract class Act
{
    public string quest; public bool Done; public virtual string Text { get { return ""; } } public virtual Vector3? At { get { return null; } }
    public virtual void Start() { } public virtual void Tick(float dt) { } public virtual void Fixed(float dt) { } public virtual void Gui() { } public virtual void Stop() { }
    /// Plays the step by itself, for the automatic checks: called again and again until Done.
    public virtual void Test() { Done = true; }
    protected void Fail(string why) { Quests.Fail(quest, why); }
}

/// Runs the acts of all active missions, floats "!" over people who have one, and holds the helpers MissionData is written with.
public class Missions : MonoBehaviour
{
    public static Missions I; public static string Current; static readonly Dictionary<string, Act> acts = new Dictionary<string, Act>(); static readonly Dictionary<string, GameObject> bangs = new Dictionary<string, GameObject>(); float t;
    public static void Init() { if (!I) I = new GameObject("Missions").AddComponent<Missions>(); Gigs.Init(); EngineGuide.Init(); Story.Acts["recusar"] = () => Quests.Drop(Current); MissionBoard(); }
    /// Cork board outside the workshop: all missions, and the paid jobs of the day.
    static void MissionBoard() { var b = Kit.Node(null, new Vector3(-9.35f, 0, 7.72f), "quadro_missoes").transform; Kit.Box(b, new Vector3(0, 1.62f, 0), new Vector3(1.5f, 1.2f, .06f), Kit.Mat(Kit.Hex("5b3a22"), .3f)); Kit.Box(b, new Vector3(0, 1.58f, -.025f), new Vector3(1.38f, 1, .03f), Kit.Pbr("curly_teddy_natural", .7f, Kit.Hex("b98350"), .1f, 1, .2f), false); foreach (int s in new[] { -1, 1 }) Kit.Box(b, new Vector3(s * .66f, .55f, .02f), new Vector3(.08f, 1.1f, .08f), Kit.Mat(Kit.Hex("5b3a22"), .3f), false); Kit.Box(b, new Vector3(0, 2.32f, -.01f), new Vector3(1.56f, .26f, .08f), Kit.Mat(Kit.Hex("ff7fb5"), .4f), false); Kit.Text(b, new Vector3(0, 2.32f, -.06f), "MISSÕES & BICOS", .13f, Color.white); string[] c = { "fff6df", "ffe08a", "bfe0ee", "ffd9ea", "c9f0c0", "fff6df", "ffe08a" }; for (int i = 0; i < 7; i++) { var q = new Vector3(-.48f + i % 4 * .32f, 1.83f - i / 4 * .44f, -.05f); Kit.Box(b, q, new Vector3(.26f, .32f, .006f), Kit.Mat(Kit.Hex(c[i]), .1f), false, new Vector3(0, 0, i * 7 % 15 - 7)); Kit.Ball(b, q + new Vector3(0, .13f, -.01f), Vector3.one * .03f, Kit.Mat(Kit.Hex("d8342c"), .6f)); } Simple.On(b.gameObject, () => "[E] Quadro de missões e bicos", p => Game.I.Open(new BoardMenu()), 3); }
    public static void Run(Act a) { a.quest = Current; Stop(Current); acts[Current] = a; a.Start(); }
    public static void Stop(string id) { Act a; if (id != null && acts.TryGetValue(id, out a)) { acts.Remove(id); a.Stop(); } }
    public static void StopAll() { foreach (var k in acts.Keys.ToList()) Stop(k); foreach (var q in Quests.Order) if (q.offer && q.clean != null) q.clean(); }
    public static Act Of(string id) { Act a; return acts.TryGetValue(id, out a) ? a : null; }
    void FixedUpdate() { if (Game.I && !Game.I.title) foreach (var a in acts.Values.ToArray()) if (!a.Done) a.Fixed(Time.fixedDeltaTime); }
    void Update()
    {
        if (!Game.I || Game.I.title || !Game.I.player || Game.I.paused) return; foreach (var a in acts.Values.ToArray()) if (!a.Done) a.Tick(Time.deltaTime); var cam = Game.I.player.cam.transform.position; foreach (var b in bangs.Values) if (b && b.activeInHierarchy) { var d = b.transform.position - cam; d.y = 0; if (d.sqrMagnitude > .01f) b.transform.rotation = Quaternion.LookRotation(d); b.transform.localPosition = Vector3.up * (1.92f + Mathf.Sin(Time.time * 3) * .05f); }
        t -= Time.deltaTime; if (t > 0) return; t = .5f; foreach (var q in Quests.Available()) if (q.giver != null) { GameObject g; if (!bangs.TryGetValue(q.giver, out g) || !g) { var n = Npc.Find(q.giver); if (!n) continue; g = Kit.Node(n.transform, Vector3.up * 1.92f, "bang"); var y = Kit.Glow(Kit.Hex("ffc21e"), 1.3f); Kit.Box(g.transform, new Vector3(0, .1f, 0), new Vector3(.055f, .2f, .055f), y, false); Kit.Ball(g.transform, new Vector3(0, -.05f, 0), Vector3.one * .065f, y); bangs[q.giver] = g; } } foreach (var b in bangs) if (b.Value) { var n = b.Value.GetComponentInParent<Npc>(); bool on = Quests.HasOffer(b.Key) && n && !n.Hidden; if (b.Value.activeSelf != on) b.Value.SetActive(on); }
    }
    void OnGUI() { if (!Game.I || Game.I.title || Game.I.panel != null || Game.I.paused || Hud.Hide) return; UI.Begin(); GUI.depth = 1; foreach (var a in acts.Values) if (!a.Done) a.Gui(); }

    // ---------- where people are, also before their part of the world is built ----------
    static readonly Dictionary<string, Vector3> homes = new Dictionary<string, Vector3> { { "neide", new Vector3(-209, 1.8f, 217) }, { "marina", new Vector3(-255, 2.2f, -280) }, { "batista", new Vector3(-297.6f, 2.8f, -346) }, { "renata", new Vector3(-127, 1.8f, 282) }, { "marcelo", new Vector3(-150, 2.2f, 382) }, { "paula", new Vector3(-31, 1.8f, 301) }, { "vick", new Vector3(-202, 1.8f, 312) }, { "taina", new Vector3(-538.6f, 72.3f, 230) }, { "caio", new Vector3(-128.3f, 1.8f, 261) }, { "felipe", new Vector3(-103, 1.8f, 301) }, { "jorge", new Vector3(-389.4f, 2.5f, -239) }, { "farmacia", new Vector3(-127.6f, 1.8f, 243.5f) }, { "dirce", new Vector3(-325.2f, 12, -37.5f) }, { "jura", new Vector3(-295.6f, 12, -49.6f) },
        { "dalva", new Vector3(-201.1f, 2.1f, -313.6f) }, { "lia", new Vector3(-203.6f, 2.1f, -348.4f) }, { "ondino", new Vector3(-426.6f, 6.3f, -566) }, { "bebel", new Vector3(-263.6f, 2.1f, -495.9f) }, { "duarte", new Vector3(-255.6f, 1.6f, -495) }, { "mirela", new Vector3(-316.5f, 1.8f, -283) }, { "zeca", new Vector3(-236, 1.8f, -284) }, { "tati", new Vector3(-223.5f, 1.8f, -286) } };
    public static Vector3? Where(string npc) { var n = Npc.Find(npc); if (n) return n.transform.position; var f = Folk.Where(npc); if (f != null) return f; Vector3 v; return homes.TryGetValue(npc, out v) ? v : (Vector3?)null; }

    // ---------- cars ----------
    /// A car of yours that runs (and fits), the closest first. Null filter = any.
    public static Car Mine(Func<Car, bool> ok) { Car b = null; float d = 1e9f; var p = Game.I && Game.I.player ? Game.I.player.transform.position : Vector3.zero; foreach (var c in Car.All) if (c && c.owned && c.motor && (Story.Has("ran_" + c.def.id) || c.motor.running) && (ok == null || ok(c))) { float q = (c.transform.position - p).sqrMagnitude; if (q < d) { d = q; b = c; } } return b; }
    public static bool Cargo(Car c) { return c.def.kind == Kind.Van || c.def.body == "pickup" || c.def.id == "fiorino" || c.def.id == "c20" || c.def.id == "kombipk"; }
    public static bool Red(Car c) { float h, s, v; Color.RGBToHSV(c.Paint, out h, out s, out v); return (h < .045f || h > .93f) && s > .5f && v > .3f; }
    // ---------- parts for the data ----------
    public static Step Do(string text, Func<Act> make) { Act a = null; string id = Quests.Last.id; var s = Quests.S(text, () => { a = Of(id); return a != null && a.Done; }, () => { var x = Of(id); return x == null ? null : x.At; }, () => Run(make())); s.live = () => { var x = Of(id); return x == null || string.IsNullOrEmpty(x.Text) ? text : x.Text; }; s.make = make; return s; }
    /// Needs an upgrade on one of your cars.
    public static Step Mod(string mod, string text) { return Quests.S(text, () => Car.All.Any(c => c && c.owned && c.Mod(mod)), () => Car.All.Any(c => c && c.owned && c.mods.Contains(mod)) ? (Vector3?)null : Layout.Workshop + new Vector3(5, 1.6f, 11)); }
    public static void Offer(string id, string kind, string title, string giver, string where, string need, string desc, int money, int love, int rep = 0) { var q = Quests.Q(id, title, giver, need, desc, true); q.offer = true; q.kind = kind; q.giver = giver; q.where = where; q.money = money; q.love = love; q.rep = rep; }
    /// A small thing on the ground or a counter that you use once.
    public static Step Use(string text, string prompt, Vector3 at, string say, Action<Transform> look = null, Action then = null) { string id = Quests.Last.id, key = "mf_" + id + "_u" + Quests.Last.steps.Count; return Quests.S(text, () => Story.Has(key), () => at + Vector3.up, () => { if (Story.Has(key)) return; Minis.Thing(key, at, () => "[E] " + prompt, () => { Story.Set(key); Minis.Remove(key); if (say != null) Game.I.Say(say, UI.Cream); Sfx.Play("card"); if (then != null) then(); }, look ?? Star); }); }
    public static void Star(Transform t) { var m = Kit.Glow(Kit.Hex("ffc21e"), 1.2f); var g = Kit.Box(t, new Vector3(0, .35f, 0), new Vector3(.16f, .16f, .16f), m, false, new Vector3(45, 0, 45)); g.AddComponent<Spinner>().speed = 90; }
    public static void BoxLook(Transform t) { Deco.Prop("cardboard_box_01", t, Vector3.zero, 15); }
}

/// Points to reach, on foot or in a car, with everything that can make it interesting: clock, fragile load, passenger, a rival, car conditions.
public class Trip : Act
{
    public class Leg { public Vector3 p; public string text; public bool stop; public float r = 7; public Action done; }
    public readonly List<Leg> legs = new List<Leg>(); public int i; public float seconds, left; public string clock = "Tempo", late = "O tempo acabou!"; public bool foot, started; public Func<Car, bool> car; public string carText = "Entre num carro seu que esteja funcionando.";
    public string load; public float fragile, health = 100; public string broken = "Quebrou tudo..."; public string who; public string[] chat; Girl rider; float chatT = 6, mood = 100; int chatI; public Action<float> scored; public Rider rival; public string rivalWins = "O outro chegou primeiro."; public float rivalSpeed; public string rivalCar, rivalCol, rivalRoad; public int rivalDir = 1; public float maxTemp; public bool night, countdown; float count = -1, wait, notNight;
    public const float Limit = 8; public readonly RideFeel feel = new RideFeel(); public float Mood { get { return mood; } } float ouch; GameObject gate; Car used;
    public Trip To(Vector3 p, string text, bool stop = true, float r = 7, Action done = null) { legs.Add(new Leg { p = p, text = text, stop = stop, r = r, done = done }); return this; }
    public Trip Along(string road, float s0, float s1, int n, string text) { var r = Roads.Get(road); for (int k = 1; k <= n; k++) legs.Add(new Leg { p = r.Beside(Mathf.Lerp(s0, s1, k / (float)n), 0), text = text, r = 9 }); return this; }
    static Car Drv { get { var p = Game.I.player; return p.Driving ? p.car : null; } }
    bool Ok(Car c) { return foot || c && (Minis.IsLoan(c) ? car == null || allowLoan : c.owned && (car == null || car(c))); } public bool allowLoan = true;
    bool Night { get { return Game.I.hour >= 19 || Game.I.hour < 5; } }
    public override Vector3? At { get { if (Done || i >= legs.Count) return null; if (!foot && !Ok(Drv)) { var c = Missions.Mine(car) ?? (Loan ? Loan : null); return c ? c.transform.position + Vector3.up * 1.8f : (Vector3?)null; } return legs[i].p + Vector3.up * 1.6f; } }
    public Car Loan;
    public override string Text { get { if (i >= legs.Count) return ""; if (!foot && !Ok(Drv)) return carText; if (night && !Night) return "Isso só acontece à noite (depois das 19h). Espere, ou durma mais tarde."; string t = legs[i].text + (legs.Count > 2 ? "  " + (i + 1) + "/" + legs.Count : ""); if (legs[i].stop && !foot && Near && Drv && Mathf.Abs(Drv.speed) > 1) t += "\nPare o carro aqui."; return t; } }
    bool Near { get { return Quests.Near(legs[i].p, legs[i].r); } }
    bool set; public override void Start() { if (!set) { set = true; seconds = Dif.Time_(seconds); } left = seconds; Hail(); Gate(); }
    void Gate() { if (gate) UnityEngine.Object.Destroy(gate); if (i >= legs.Count) return; var l = legs[i]; gate = Kit.Node(null, l.p, "gate"); RaycastHit h; if (Physics.Raycast(l.p + Vector3.up * 3, Vector3.down, out h, 9, 1, QueryTriggerInteraction.Ignore)) gate.transform.position = h.point; Marks.Ground(gate.transform, foot ? .9f : 3); gate.SetActive(false); }
    Girl waiting; public Girl Waiting { get { return waiting; } } bool hid; void Hail() { if (who == null || legs.Count == 0) return; float s, off; var p = legs[0].p; var r = Roads.Nearest(p, out s, out off); Vector3 a = r.Beside(s, r.half + 1.6f), b = r.Beside(s, -r.half - 1.6f); p = (a - p).sqrMagnitude < (b - p).sqrMagnitude ? a : b; RaycastHit h; if (Physics.Raycast(p + Vector3.up * 3, Vector3.down, out h, 9, 1, QueryTriggerInteraction.Ignore)) p = h.point; var d = r.At(s, out _) - p; waiting = Girl.Spawn(Npc.ModelOf(who), null, p, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Pose.Wave); if (waiting) waiting.gameObject.AddComponent<FaceFree>(); Npc.Away(who, true); hid = true; }
    void Seat() { if (waiting) UnityEngine.Object.Destroy(waiting.gameObject); waiting = null; var c = Drv; if (!c || c.Moto) return; rider = Girl.Spawn(Npc.ModelOf(who), c.transform, c.SeatPos(1) + new Vector3(0, -.02f, 0), 0, Pose.Drive); }
    void Go() { started = true; left = seconds; feel.Reset(); if (who != null) Seat(); if (rivalCar != null) { rival = Rider.Make(rivalCar, rivalCol, rivalRoad, legs[0].p, rivalDir); count = 3.4f; } else if (countdown) count = 3.4f; }
    /// A run against the clock (or a rival) belongs to the mission on the screen. Driving past the start of another one by chance must not start it, and changing to another mission stops it.
    bool Timed { get { return seconds > 0 || rivalCar != null || countdown; } } bool Mine_ { get { var f = Quests.Focus; return Forced || f == null || f.def.id == quest; } } public static bool Forced;
    public override void Tick(float dt)
    {
        if (Timed && !Mine_) { if (started) { started = false; i = 0; left = seconds; count = -1; Clean(); Hail(); Gate(); } if (gate && gate.activeSelf) gate.SetActive(false); return; }
        var c = Drv; bool show = Mine_ && Ok(c) && Settings.Hints; if (gate && gate.activeSelf != show) gate.SetActive(show); // only the mission on the screen marks the ground, and only once it can be done
        if (night && !Night) return; if (count > 0) { float o = count; count -= dt; if (Mathf.CeilToInt(o - .4f) != Mathf.CeilToInt(count - .4f)) Sfx.Play(count <= .4f ? "win" : "tick"); if (c && count > .4f && c.rb && !c.rb.isKinematic) c.rb.linearVelocity *= .9f; if (count <= .4f && rival != null) rival.speed = rivalSpeed; if (count > .4f) return; }
        bool ok = Ok(c); if (!ok) { if (started && seconds > 0 && count <= .4f) { left -= dt; if (left <= 0) Fail(late); } return; } used = c;
        if (started && seconds > 0) { left -= dt; if (left <= 0) { Fail(late); return; } } if (started && maxTemp > 0 && c && c.motor && c.motor.temp > maxTemp) { Fail("Ferveu! O motor passou de " + maxTemp + " °C."); return; }
        if (rival != null && rival.Finished(legs[legs.Count - 1].p)) { Fail(rivalWins); return; } var l = legs[i]; if (started && chat != null && chatI < chat.Length && c && Mathf.Abs(c.speed) > 2) { chatT -= dt; if (chatT < 0) { chatT = 9 + chat[chatI].Length * .05f; Game.I.Speak(Cast.Name(who), chat[chatI++], Cast.Face(who)); } }
        if (!Near) { wait = 0; return; } if (l.stop && !foot && c && Mathf.Abs(c.speed) > 1) return; if (l.stop && !foot) { wait += dt; if (wait < .7f) return; } wait = 0; Sfx.Play("coin"); if (l.done != null) l.done(); i++; if (i == 1 && legs.Count > 1) Go(); if (i >= legs.Count) { Done = true; if (scored != null) scored(load != null ? health : who != null ? mood : left); Clean(); return; } Gate();
    }
    public override void Fixed(float dt)
    {
        if (!started || load == null && who == null) return; float rough = feel.Step(Drv, dt, Limit); if (rough <= 0) { if (who != null && feel.G < 4) mood = Mathf.Min(100, mood + dt * .35f); return; } if (load != null) { health -= rough * dt * fragile; if (health <= 0) Fail(broken); } else { mood = Mathf.Max(0, mood - rough * dt * 7); if ((ouch -= dt) < 0) { ouch = 6; Game.I.Say(Cast.Name(who) + " se segurou no banco. Freie e vire com calma.", UI.Yellow); } }
    }
    public override void Gui()
    {
        if (!started) return; if (count > .4f) { UI.Outline(new Rect(760, 380, 400, 160), Mathf.CeilToInt(count - .4f).ToString(), UI.H1, Color.white, UI.Plum, 130, TextAnchor.MiddleCenter, 5); return; } float y = 34; if (seconds > 0) { Box(ref y, clock + "   " + (left < 10 ? left.ToString("F1") : Mathf.CeilToInt(left).ToString()) + " s", left / seconds, left < seconds * .2f ? UI.Red : UI.Yellow); } if (load != null) Box(ref y, load, health / 100, health > 45 ? UI.Pink : UI.Red); if (who != null) Box(ref y, Cast.Name(who) + ": " + (mood > 85 ? "adorando" : mood > 60 ? "tranquila" : mood > 30 ? "segurando no banco" : "rezando"), mood / 100, mood > 45 ? UI.Green : UI.Red);
        if (rival != null) { float me = Vector3.Distance(Game.I.player.transform.position, legs[legs.Count - 1].p), he = Vector3.Distance(rival.transform.position, legs[legs.Count - 1].p); Box(ref y, me < he ? "Você está na frente!" : "Atrás: " + (me - he).ToString("F0") + " m", 1, me < he ? UI.Green : UI.Yellow); }
    }
    public static void Box(ref float y, string t, float v, Color c) { var r = new Rect(770, y, 380, 60); UI.Soft(r); UI.T(new Rect(r.x + 20, r.y + 5, 340, 30), t, UI.Bold, 20, TextAnchor.MiddleCenter, Color.white); UI.Bar(new Rect(r.x + 22, r.y + 38, 336, 12), v, c); y += 68; }
    void Clean() { if (gate) UnityEngine.Object.Destroy(gate); if (rider) UnityEngine.Object.Destroy(rider.gameObject); if (waiting) UnityEngine.Object.Destroy(waiting.gameObject); if (hid) { hid = false; Npc.Away(who, false); } if (rival) { rival.Leave(); rival = null; } }
    public override void Stop() { Clean(); }
    public override void Test()
    {
        if (i >= legs.Count) return; if (night && !Night) Game.I.hour = 21; var p = Game.I.player; if (foot) { p.Teleport(legs[i].p + Vector3.up * .3f, 0); return; } if (!Ok(Drv)) { var c = Loan && allowLoan && car == null ? Loan : Missions.Mine(car) ?? Loan; if (c && c != Drv) { if (p.Driving) p.Leave(); p.Enter(c); } return; } if (count > .4f) return; var d = Drv; d.rb.isKinematic = true; d.Place(legs[i].p + Vector3.up * .25f, d.transform.eulerAngles.y); feel.Reset(); Physics.SyncTransforms();
    }
}

/// Another vehicle on a road: rivals, somebody to follow.
public class Rider : MonoBehaviour
{
    RoadPath r; public float s, speed, v; int dir; float lane; Rigidbody rb; readonly List<Transform> wheels = new List<Transform>(); float wr; AudioSource snd; bool gone; float stuckT;
    public static Rider Make(string car, string col, string road, Vector3 near, int dir, float lane = 2.2f)
    {
        var path = Roads.Get(road); float s = path.Nearest(near, out _) + dir * 5; var g = Kit.Node(null, Vector3.zero, "rival"); var m = g.AddComponent<Rider>(); m.r = path; m.s = s; m.dir = dir; m.lane = lane; Bits.ParkedCar(g.transform, car, col, Vector3.zero, 0, .03f); foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name == "roda") m.wheels.Add(t); m.wr = PartDB.Car(car).wr; m.rb = g.AddComponent<Rigidbody>(); m.rb.isKinematic = true; m.rb.interpolation = RigidbodyInterpolation.Interpolate; Vector3 p; Quaternion q; m.Pose(out p, out q); g.transform.SetPositionAndRotation(p, q); m.snd = Sfx.Loop("idle", g.transform, Vector3.up, .5f, 45); m.snd.clip = EngineTone.Get(PartDB.Engines[PartDB.Car(car).engine], false); m.snd.Play(); return m;
    }
    void Pose(out Vector3 p, out Quaternion q) { Vector3 a = r.Beside(s + dir * 1.4f, lane * dir, .03f), b = r.Beside(s - dir * 1.4f, lane * dir, .03f); p = (a + b) / 2; var d = a - b; q = d.sqrMagnitude > .01f ? Quaternion.LookRotation(d) : transform.rotation; }
    public bool Finished(Vector3 goal) { return speed > 0 && (new Vector2(transform.position.x - goal.x, transform.position.z - goal.z).magnitude < 9 || dir > 0 && s >= r.Length - 1 || dir < 0 && s <= 1); }
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; float a = dir > 0 ? s : s - 20 - v * .5f, bend = r.closed ? 0 : Mathf.Abs(r.Turn(Mathf.Clamp(a, 0, r.Length - 22), 20 + v * .5f)), want = Mathf.Min(speed, 560 / (bend + 12) * Mathf.Max(1, speed / 15)); var p = Game.I.player.Driving ? Game.I.player.car.transform.position : Game.I.player.transform.position; var l = transform.InverseTransformPoint(p); if (l.z > 0 && l.z < 5 + v && Mathf.Abs(l.x) < 1.3f && Mathf.Abs(l.y) < 2) want = Mathf.Min(want, 1.5f); v = Mathf.MoveTowards(v, want, (want < v ? 9 : 4.2f) * dt); s += dir * v * dt; if (r.closed) s = Mathf.Repeat(s, r.Length); else s = Mathf.Clamp(s, 0, r.Length); Vector3 q; Quaternion o; Pose(out q, out o); rb.MovePosition(q); rb.MoveRotation(o); foreach (var w in wheels) w.Rotate(v / wr * Mathf.Rad2Deg * dt, 0, 0, Space.Self); snd.pitch = .75f + v * .05f; if (gone && Vector3.Distance(p, transform.position) > 70) Destroy(gameObject);
    }
    /// Done with it: drives on and disappears when far away.
    public void Leave() { gone = true; if (speed < 6) speed = 9; if (Vector3.Distance(Game.I.player.transform.position, transform.position) > 70) Destroy(gameObject); }
}

/// Keep behind another car without losing or bothering it.
public class Follow : Act
{
    public string car, col, road, text, lost = "Você perdeu o carro de vista.", seen = "Colou demais! Ele percebeu e sumiu numa travessa."; public float speed = 9, s0, s1; public int dir = 1; Rider m; float far, near; bool go;
    public override string Text { get { return !m ? text : !go ? "Entre num carro seu e chegue perto do carro da frente." : text + "\nDistância: " + D.ToString("F0") + " m  (entre 10 e 60)"; } } public override Vector3? At { get { return m ? m.transform.position + Vector3.up * 2 : (Vector3?)null; } }
    float D { get { var p = Game.I.player; return Vector3.Distance(p.Driving ? p.car.transform.position : p.transform.position, m.transform.position); } }
    public override void Start() { var r = Roads.Get(road); m = Rider.Make(car, col, road, r.At(s0, out _), dir); }
    public override void Tick(float dt) { if (!m) return; if (!go) { if (Game.I.player.Driving && D < 26) { go = true; m.speed = speed; } return; } float d = D; far = d > 75 ? far + dt : Mathf.Max(0, far - dt); near = d < 8 ? near + dt : Mathf.Max(0, near - dt * .5f); if (far > 7) { Fail(lost); return; } if (near > 4) { Fail(seen); return; } if (dir > 0 ? m.s >= s1 : m.s <= s1) Done = true; }
    public override void Stop() { if (m) m.Leave(); m = null; }
    public override void Test() { var p = Game.I.player; if (!p.Driving) { var c = Missions.Mine(null); if (c) p.Enter(c); return; } if (!m) return; m.speed = 60; m.s = Mathf.MoveTowards(m.s, s1, 6); p.car.rb.isKinematic = true; p.car.Place(m.transform.position - m.transform.forward * 16 + Vector3.up * .3f, m.transform.eulerAngles.y); }
}

/// Things to find or places to photograph, in any order. Progress is kept in the save.
public class Hunt : Act
{
    public class Spot { public Vector3 p; public string name, say; public float yaw; } public readonly List<Spot> spots = new List<Spot>(); public string text, verb = "Pegar"; public bool photo, hidden; public Action<Transform> look; public Func<bool> when; public string notNow; readonly List<GameObject> things = new List<GameObject>();
    public Hunt Add(Vector3 p, string name, string say, float yaw = 0) { spots.Add(new Spot { p = p, name = name, say = say, yaw = yaw }); return this; }
    string K(int i) { return "mf_" + quest + "_h" + i; } int Got { get { int n = 0; for (int i = 0; i < spots.Count; i++) if (Story.Has(K(i))) n++; return n; } }
    public override string Text { get { return text + "  (" + Got + "/" + spots.Count + ")"; } }
    public override Vector3? At { get { if (hidden) return null; Vector3? b = null; float d = 1e9f; var p = Game.I.player.transform.position; for (int i = 0; i < spots.Count; i++) if (!Story.Has(K(i))) { float q = (spots[i].p - p).sqrMagnitude; if (q < d) { d = q; b = spots[i].p + Vector3.up * .8f; } } return b; } }
    public override void Start() { for (int k = 0; k < spots.Count; k++) { int i = k; var s = spots[i]; if (Story.Has(K(i))) continue; var g = Kit.Node(null, s.p, "achado", new Vector3(0, s.yaw, 0)); if (photo) Frame(g.transform); else if (look != null) look(g.transform); else Missions.Star(g.transform); var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.center = Vector3.up * (photo ? .8f : .25f); b.size = photo ? new Vector3(1, 1.6f, 1) : new Vector3(.6f, .6f, .6f); Simple.On(g, () => when != null && !when() ? s.name + "\n" + notNow : "[E] " + verb + " " + s.name, p => { if (when != null && !when()) { Sfx.Play("error"); return; } if (photo) Minis.Photo(s.say, () => { }); else Game.I.Say(s.say, UI.Cream); Sfx.Play(photo ? "click" : "coin"); Story.Set(K(i)); UnityEngine.Object.Destroy(g, .02f); StoryBus.Fire("found:" + quest, Got); }, 3); things.Add(g); } }
    static void Frame(Transform t) { var m = Kit.Glow(Kit.Hex("7fd6ff"), 1.4f); Kit.Torus(t, new Vector3(0, .06f, 0), .5f, .03f, m); foreach (float x in new[] { -.3f, .3f }) foreach (float y in new[] { 1.1f, 1.5f }) { Kit.Box(t, new Vector3(x * .85f, y, 0), new Vector3(.12f, .025f, .025f), m, false); Kit.Box(t, new Vector3(x, y + (y > 1.3f ? -.05f : .05f), 0), new Vector3(.025f, .12f, .025f), m, false); } }
    public override void Tick(float dt) { if (Got >= spots.Count) Done = true; }
    public override void Stop() { foreach (var g in things) if (g) UnityEngine.Object.Destroy(g); things.Clear(); }
    public override void Test() { foreach (var g in things) if (g) { Game.I.player.Teleport(g.transform.position + Vector3.back, 0); g.GetComponent<Simple>().use(Game.I.player); return; } if (Game.I.panel is PhotoPanel) Game.I.Close(); }
}
/// The choice in front of the workshop's board.
public class BoardMenu : IPanel { public void OnClose() { } public void Draw() { var r = new Rect(660, 340, 600, 330); UI.Panel(r); UI.T(new Rect(r.x, r.y + 28, 600, 50), "Quadro da oficina", UI.H2, 34, TextAnchor.MiddleCenter); int n = Quests.Available().Count(q => q.giver != null); if (UI.Button(new Rect(r.x + 60, r.y + 100, 480, 66), "Missões disponíveis: " + n, true, true, "flag")) { Game.I.Open(new Notebook(0)); return; } if (UI.Button(new Rect(r.x + 60, r.y + 182, 480, 66), "Bicos pagos do dia", false, true, "attach_money")) { Gigs.UseBoard(); return; } if (UI.Close(r)) Game.I.Close(); } }
