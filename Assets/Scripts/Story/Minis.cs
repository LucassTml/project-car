using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Little helpers for the odd jobs: borrowed cars, timed routes, a cake that must survive, a car to push, a camera on a tripod.
public class Minis : MonoBehaviour
{
    static Minis me; static Minis I { get { if (!me) me = new GameObject("Minis").AddComponent<Minis>(); return me; } }
    static readonly Dictionary<string, Car> loans = new Dictionary<string, Car>(); static readonly Dictionary<string, GameObject> things = new Dictionary<string, GameObject>();
    static List<Vector3> route; static int ri; static float left, full; static string routeFlag, routeText; static bool routeCar; static float cake = -1; static Vector3 lastV; static float shake; public static float Cake { get { return cake; } }
    public static void Reset() { foreach (var c in loans.Values) if (c) { if (c.motor) Destroy(c.motor.gameObject); Destroy(c.gameObject); } loans.Clear(); foreach (var t in things.Values) if (t) Destroy(t); things.Clear(); route = null; cake = -1; }

    // ---- borrowed cars (not saved: the quest step puts them back when loading)
    public static CarDef Def(params string[] ids) { foreach (var i in ids) { var d = PartDB.Cars.Find(c => c.id == i) ?? (i == "van" ? PartDB.Cars.Find(c => c.kind == Kind.Van) : i == "moto" ? PartDB.Cars.Find(c => c.kind == Kind.Moto) : null); if (d != null) return d; } return PartDB.Cars[0]; }
    public static Car Loan(string key, CarDef d, Vector3 pos, float yaw, string col = null)
    {
        Car c; if (loans.TryGetValue(key, out c) && c) return c; for (int i = 0; i < 6 && Car.All.Any(o => o && (o.transform.position - pos).magnitude < 4.6f); i++) pos += Quaternion.Euler(0, yaw, 0) * Vector3.back * 5; c = Car.Create(d, pos, yaw, col == null ? (Color?)null : Kit.Hex(col)); c.Complete(.9f, .05f); c.fuel = 25; loans[key] = c; return c;
    }
    public static Car Get(string key) { Car c; return loans.TryGetValue(key, out c) ? c : null; }
    /// Gives the car back: it disappears when nobody is looking.
    public static void Return(string key) { Car c; if (!loans.TryGetValue(key, out c)) return; loans.Remove(key); if (c) I.gone.Add(c); }
    readonly List<Car> gone = new List<Car>();
    public static bool IsLoan(Car c) { return loans.ContainsValue(c); }
    public static bool Driving(string key) { var c = Get(key); return c && Game.I.player.car == c; }

    // ---- things in the world
    public static GameObject Thing(string key, Vector3 pos, Func<string> prompt, Action use, Action<Transform> look = null, float range = 3)
    { GameObject g; if (things.TryGetValue(key, out g) && g) return g; g = Kit.Node(null, pos, "mini_" + key); if (look != null) look(g.transform); if (!g.GetComponentInChildren<Collider>()) { var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(.5f, .5f, .5f); b.center = Vector3.up * .25f; b.isTrigger = true; } Simple.On(g, prompt, p => use(), range); things[key] = g; return g; }
    public static void Remove(string key) { GameObject g; if (things.TryGetValue(key, out g) && g) Destroy(g); things.Remove(key); }
    /// Uses whatever mission things are lying around (checks).
    public static void UseAll() { foreach (var t in things.Values.ToList()) if (t) { Game.I.player.Teleport(t.transform.position + Vector3.back, 0); var s = t.GetComponent<Simple>(); if (s) s.use(Game.I.player); } }
    public static Vector3? Spot(string key) { GameObject g; return things.TryGetValue(key, out g) && g ? g.transform.position + Vector3.up * .5f : (Vector3?)null; }

    // ---- timed route through points; sets flag when done
    public static void Route(string flag, string text, float seconds, bool byCar, params Vector3[] pts) { route = pts.ToList(); ri = 0; full = left = seconds; routeFlag = flag; routeText = text; routeCar = byCar; Gate(); }
    static GameObject gate; static void Gate() { if (gate) Destroy(gate); if (route == null || ri >= route.Count) return; gate = Kit.Node(null, route[ri], "gate"); var m = new Material(Kit.Sh("Particle")); m.color = Color.white; var ring = Kit.Torus(gate.transform, Vector3.up * .15f, 3.2f, .12f, Kit.Glow(Kit.Hex("ff7fb5"), 2)); Kit.Lamp(gate.transform, Vector3.up * 1.5f, Kit.Hex("ff7fb5"), 9, 1.4f); }
    public static Vector3? RouteAt() { return route != null && ri < route.Count ? route[ri] + Vector3.up * 1.5f : (Vector3?)null; }
    public static string RouteText() { return route == null ? null : routeText + "  " + (ri + 1) + "/" + route.Count + (started ? "   " + Mathf.CeilToInt(left) + " s" : ""); } static bool started { get { return ri > 0; } }

    // ---- the cake on the passenger seat
    public static void CakeOn() { cake = 100; lastV = Vector3.zero; shake = 0; } public static void CakeOff() { cake = -1; }

    void FixedUpdate()
    {
        if (cake <= 0) return; var p = Game.I.player; var v = p.Driving ? p.car.rb.linearVelocity : p.cc.velocity; var a = (v - lastV) / Time.fixedDeltaTime; lastV = v; a.y *= .6f; shake = Mathf.Lerp(shake, a.magnitude, .12f); float lim = p.Driving ? 6.2f : 26; if (shake > lim) { cake = Mathf.Max(0, cake - (shake - lim) * Time.fixedDeltaTime * 3.2f); if (cake <= 0) { Game.I.Say("O bolo virou... pudim. Volte e pegue outro com a Yuki.", UI.Pink); Sfx.Play("lose"); Story.Set("cakefail"); } }
    }
    void Update()
    {
        var g = Game.I; if (g.title || !g.player) return; for (int i = 0; i < gone.Count; i++) { var c = gone[i]; if (!c) { gone.RemoveAt(i--); continue; } if (c.driver || Vector3.Distance(c.transform.position, g.player.transform.position) < 45) continue; if (c.motor) Destroy(c.motor.gameObject); Destroy(c.gameObject); gone.RemoveAt(i--); }
        if (route != null && !g.paused) { if (started) { left -= Time.deltaTime; if (left <= 0) { g.Say("Tempo esgotado! Volte ao começo e tente de novo.", UI.Pink); Sfx.Play("lose"); ri = 0; left = full; Gate(); return; } } if (Quests.Near(route[ri], 4.2f) && (!routeCar || g.player.Driving)) { ri++; Sfx.Play("coin"); if (ri >= route.Count) { Story.Set(routeFlag, Mathf.Max(1, Mathf.Ceil(left))); route = null; if (gate) Destroy(gate); Sfx.Play("win"); } else Gate(); } }
    }
    void OnGUI() { if (cake < 0 || Game.I.panel != null || Game.I.title) return; UI.Begin(); var r = new Rect(810, 36, 300, 58); Skin.Box(r, new Color(.10f, .065f, .14f, .85f), 18); GUI.Label(new Rect(r.x + 18, r.y + 4, 200, 28), "Bolo da Yuki", UI.Small); UI.Bar(new Rect(r.x + 18, r.y + 34, 264, 14), cake / 100, cake > 50 ? UI.Pink : Color.red); }

    // ---- a photograph on the screen, with a flash
    public static void Photo(string caption, Action done) { I.StartCoroutine(I.Snap(caption, done)); }
    System.Collections.IEnumerator Snap(string caption, Action done) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); Sfx.Play("click"); Game.I.fade = .9f; Game.I.Open(new PhotoPanel(t, caption, done)); }
}
public class PhotoPanel : IPanel
{
    readonly Texture2D t; readonly string cap; readonly Action done; readonly float t0 = Time.unscaledTime; public PhotoPanel(Texture2D tx, string c, Action d) { t = tx; cap = c; done = d; }
    public void OnClose() { UnityEngine.Object.Destroy(t, 1); if (done != null) done(); }
    public void Draw() { UI.Rect(new Rect(-400, 0, 2720, 1080), new Color(0, 0, 0, .7f)); var m = GUI.matrix; float a = Mathf.Lerp(-14, -3, Mathf.SmoothStep(0, 1, (Time.unscaledTime - t0) * 2)); GUIUtility.RotateAroundPivot(a, GUI.matrix.MultiplyPoint(new Vector3(960, 520, 0))); UI.Rect(new Rect(480, 170, 960, 680), Kit.Hex("fbf6ea")); GUI.DrawTexture(new Rect(510, 200, 900, 506), t, ScaleMode.ScaleAndCrop); GUI.Label(new Rect(520, 730, 880, 80), cap, UI.PaperH); GUI.matrix = m; if (UI.Button(new Rect(820, 930, 280, 62), "Guardar no caderno", true)) Game.I.Close(); }
}

/// A dead car you push down the street by holding E behind it.
public class Pushable : MonoBehaviour
{
    public Car car; public List<Vector3> path; public Action done; float u, v; List<float> cum = new List<float>();
    public static void On(Car c, Action done, params Vector3[] pts) { var p = c.gameObject.AddComponent<Pushable>(); p.car = c; p.done = done; p.path = new List<Vector3> { c.transform.position }; p.path.AddRange(pts); p.cum.Add(0); for (int i = 1; i < p.path.Count; i++) p.cum.Add(p.cum[i - 1] + Vector3.Distance(p.path[i - 1], p.path[i])); var b = Kit.Trigger(c.transform, new Vector3(0, .8f, -c.def.len / 2 - .1f), new Vector3(c.def.wid, .8f, .4f), "push"); b.gameObject.layer = 11; var z = b.gameObject.AddComponent<Zone>(); z.prompt = () => p.enabled ? "[segure E] Empurrar" : null; z.use = x => { }; z.hold = (x, dt) => { p.v = Mathf.MoveTowards(p.v, 1.7f, dt * 1.2f + .03f); Game.I.fatigue = Mathf.Min(98, Game.I.fatigue + dt * .25f); if (x.body) x.body.working = true; x.cc.Move(c.transform.forward * p.v * dt); }; }
    public float Left { get { return cum[cum.Count - 1] - u; } }
    Vector3 At(float s) { s = Mathf.Clamp(s, 0, cum[cum.Count - 1]); for (int i = 1; i < path.Count; i++) if (s <= cum[i]) return Vector3.Lerp(path[i - 1], path[i], (s - cum[i - 1]) / Mathf.Max(.001f, cum[i] - cum[i - 1])); return path[path.Count - 1]; }
    void Update() { v = Mathf.MoveTowards(v, 0, Time.deltaTime * .5f); if (v <= 0) return; u += v * Time.deltaTime; var a = At(u); var b = At(u + 1.2f); var d = b - a; d.y = 0; float yaw = d.sqrMagnitude > .04f ? Quaternion.LookRotation(d).eulerAngles.y : car.transform.eulerAngles.y; car.Place(a, Mathf.LerpAngle(car.transform.eulerAngles.y, yaw, Time.deltaTime * 1.5f)); if (u >= cum[cum.Count - 1]) { enabled = false; if (done != null) done(); } }
}
