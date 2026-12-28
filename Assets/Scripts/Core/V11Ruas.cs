using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// v11 "rua11": people, customers and the dog against parked and moving vehicles at the busiest places, with a fixed step so that game minutes pass quickly.
/// Counted with its own arithmetic (not the walkers' own helpers): seconds a body centre or foot is inside a vehicle box, and the longest time somebody stands still who wants to walk.
public partial class SelfTest
{
    class Seen11 { public string name; public Transform t; public Girl g; public Pedestrian p; public Walker w; public Dog d; public float inside, worst, run, still, longest; public Vector3 last, at; public string where = ""; }
    readonly Dictionary<Transform, Seen11> seen11 = new Dictionary<Transform, Seen11>(); float list11, jump11;
    static bool In11(Vector3 p, Transform t, float w, float l, float h) { var q = t.InverseTransformPoint(p); return q.y > -1.2f && q.y < h && Mathf.Abs(q.x) < w / 2 && Mathf.Abs(q.z) < l / 2; }
    static string Car11(Vector3 p)
    {
        foreach (var c in Car.All) if (c && c.isActiveAndEnabled && (c.transform.position - p).sqrMagnitude < 64 && In11(p, c.transform, c.Moto ? .4f : c.def.wid, c.def.len, c.def.hgt)) return c.def.id;
        foreach (var c in Traffic.All) if (c && c.isActiveAndEnabled && (c.transform.position - p).sqrMagnitude < 64) { var b = c.GetComponent<BoxCollider>(); if (In11(p, c.transform, b.size.x * (c.name.EndsWith("cg") ? .5f : 1), b.size.z, b.size.y)) return c.name; }
        return null;
    }
    void Watch11(float dt)
    {
        if ((list11 -= dt) < 0) { list11 = .5f; foreach (var g in FindObjectsByType<Girl>(FindObjectsSortMode.None)) { if (g.isPlayer || g.GetComponentInParent<Car>() || g.GetComponentInParent<Traffic>()) continue; var t = g.transform.parent && g.transform.parent.GetComponent<CapsuleCollider>() ? g.transform.parent : g.transform; if (seen11.ContainsKey(t)) continue; seen11[t] = new Seen11 { t = t, g = g, p = t.GetComponent<Pedestrian>(), name = g.displayName + (t.GetComponent<Pedestrian>() ? "" : "(" + t.name + ")"), last = t.position, at = t.position }; } if (Dog.I && !seen11.ContainsKey(Dog.I.transform)) seen11[Dog.I.transform] = new Seen11 { t = Dog.I.transform, d = Dog.I, name = "Caramelo", last = Dog.I.transform.position, at = Dog.I.transform.position }; }
        foreach (var s in seen11.Values)
        {
            if (!s.t || !s.t.gameObject.activeInHierarchy) { s.run = s.still = 0; if (s.t) s.last = s.at = s.t.position; continue; } if (s.g && s.t.GetComponentInParent<Car>()) { s.run = s.still = 0; s.last = s.at = s.t.position; continue; }
            var p = s.t.position; var f = s.t.forward * (s.d ? .3f : .13f); string c = Car11(p) ?? Car11(p + f) ?? Car11(p - f); float mv = (p - s.last).magnitude; if (mv > 1) { s.run = 0; s.still = 0; s.at = p; if (s.g && s.g.Visible && jump11++ % 90 == 0) P("      .. jump " + s.name + " " + s.last.ToString("F1") + " -> " + p.ToString("F1")); }
            if (c != null) { s.inside += dt; s.run += dt; if (s.run > .8f && (int)(s.run / .4f) != (int)((s.run - dt) / .4f)) { int b = CarBoxes.In(p, .05f); P("      .. " + s.name + " " + s.run.ToString("F1") + " s at " + p.ToString("F2") + " box " + b + (b >= 0 ? " way out " + CarBoxes.Exit(b, p, .3f).ToString("F2") + " v " + CarBoxes.Speed(b).ToString("F1") : "") + " walker " + (s.w && s.w.enabled) + " pose " + (s.g ? s.g.pose + "" : "") + " " + c); } if (s.run > s.worst) { s.worst = s.run; s.where = c + p.ToString("F1") + (s.p ? s.p.Say_ : ""); } } else s.run = 0;
            if (!s.w && !s.p) s.w = s.t.GetComponent<Walker>(); bool wants = s.p ? s.p.Wants : s.w ? s.w.enabled : s.d && s.d.Wants; if (!wants || (p - s.at).sqrMagnitude > .04f) { s.still = 0; s.at = p; } else { s.still += dt; if (s.d && s.still > 2 && (int)s.still != (int)(s.still - dt)) P("      .. dog stands " + s.still.ToString("F0") + " s at " + p.ToString("F2") + " " + s.d.Trace); if (s.still > s.longest) s.longest = s.still; } s.last = p;
        }
    }
    void Report11(string n)
    {
        var l = seen11.Values.ToList(); float inn = l.Sum(s => s.inside), wi = l.Count == 0 ? 0 : l.Max(s => s.worst), st = l.Count == 0 ? 0 : l.Max(s => s.longest); int bad = l.Count(s => s.worst > (s.d ? 1 : .3f)) /* vehicles may drive through the dog, he only has to get out from under them */, stuck = l.Count(s => s.longest > 3);
        P("    " + n + ": " + l.Count + " walkers, inside a vehicle " + inn.ToString("F1") + " s in total, worst " + wi.ToString("F1") + " s, " + bad + " people > 0.3 s; longest stand " + st.ToString("F1") + " s, " + stuck + " stuck > 3 s; jumps in view " + jump11); foreach (var s in l.Where(s => s.worst > .3f || s.longest > 3).OrderByDescending(s => Mathf.Max(s.worst, s.longest)).Take(7)) P("      " + s.name + " inside " + s.worst.ToString("F1") + " stand " + s.longest.ToString("F1") + " " + s.where + " " + (s.t ? s.t.position.ToString("F1") + (s.p ? s.p.Say_ : "") : ""));
        Check(n + ": nobody inside a vehicle", bad == 0, wi.ToString("F2") + " s"); Check(n + ": nobody stuck", stuck == 0, st.ToString("F1") + " s"); seen11.Clear(); list11 = jump11 = 0;
    }
    Car Drop11(string id, Vector3 p, float yaw) { var c = Car.Create(id == TowRig.Id ? TowRig.Def : PartDB.Car(id), p + Vector3.up * .05f, yaw); c.Complete(1, 0); c.owned = true; c.rb.isKinematic = true; c.Place(p + Vector3.up * .02f, yaw); made11.Add(c); return c; } readonly List<Car> made11 = new List<Car>();
    /// A car on the pavement: s = place on the loop, off = metres from the middle of the road, turn = yaw to the road.
    Car Street11(string id, float s, float off, float turn) { return Drop11(id, Town.Beside(s, off, Mathf.Abs(off) > 5 ? .12f : 0), Town.Yaw(s) + turn); }
    void Clean11() { foreach (var c in made11) if (c) Gone(c); made11.Clear(); }
    class Shuttle : MonoBehaviour { public Vector3 a, b; public float v = 2, hold; float k; int d = 1; Car c; void FixedUpdate() { if (!c) c = GetComponent<Car>(); if (hold > 0) { hold -= Time.fixedDeltaTime; c.speed = 0; return; } k += d * v * Time.fixedDeltaTime; float l = (b - a).magnitude; if (k > l || k < 0) { d = -d; k = Mathf.Clamp(k, 0, l); hold = 5; } c.speed = v * d; c.rb.MovePosition(Vector3.Lerp(a, b, k / l)); } }
    void Move11(Car c, float v, float reach) { var s = c.gameObject.AddComponent<Shuttle>(); s.a = c.transform.position; s.b = s.a + c.transform.forward * reach; s.v = v; }
    IEnumerator Run11(float sec, System.Action<float> each = null) { for (float t = 0; t < sec; t += Time.deltaTime) { yield return null; Watch11(Time.deltaTime); if (each != null) each(t); } }
    /// "yard11": only the second half of the test.
    bool yard11; IEnumerator V11Yard() { yard11 = true; return V11Rua(); }
    IEnumerator V11Rua()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 11; g.minutesPerSecond = 0; yield return new WaitForSeconds(1); Region.Now(); yield return new WaitForSeconds(1); Time.captureDeltaTime = 1 / 40f; Pedestrians.Limit = 18; Random.InitState(5);
        if (yard11) goto three;
        // 1: Vila street: five sizes across the pavement, at the crossing and at shop doors
        p.Teleport(new Vector3(8, .1f, -9), 0); float s0 = Town.Nearest(new Vector3(0, 0, 6)); Vector3 dd; Town.At(s0, out dd); Pedestrian.Gather(new Vector3(8, 0, 6));
        Street11("gol", 38, 5.2f, 90); Street11("biz", s0 + 9, 6.3f, 60); Street11("kombi", s0 - 14, 6.2f, 90); Street11("gol", s0 + 24, -6.3f, 0); var tr = Street11(TowRig.Id, s0 - 26, -5.6f, 78); var ld = Drop11("fusca", tr.transform.TransformPoint(new Vector3(0, 1.0f, -1.5f)), tr.transform.eulerAngles.y); ld.transform.position = tr.transform.TransformPoint(new Vector3(0, 1.0f, -1.5f)); Street11("kombi", Town.Nearest(ShopHours.Front("Padaria")), 6.6f, 15); Street11("opala", Town.Nearest(ShopHours.Front("Akemi")), -5.9f, 100);
        yield return Run11(1.2f); seen11.Clear(); /* whoever got a car dropped on the head has a second to step out */ yield return Run11(150, t => { if ((int)(t / 40) != (int)((t - Time.deltaTime) / 40)) Pedestrian.Gather(new Vector3(8, 0, 6)); }); Report11("parked on the pavement");
        // 2: the same street with cars moving over the pavement and the crossing
        Clean11(); Pedestrian.Gather(new Vector3(8, 0, 6)); Move11(Street11("gol", s0 + 6, 0, 90), 1.6f, 9); Move11(Street11("kombi", s0 - 10, 0, 90), 3, 9); Move11(Street11("biz", s0 + 15, 0, -90), 4, 8.5f); Move11(Street11("opala", 38, -7, 90), 1.2f, 14); Move11(Street11("fusca", s0 - 20, 6.3f, 0), 1.5f, 10);
        yield return Run11(1.2f); seen11.Clear(); yield return Run11(150, t => { if ((int)(t / 40) != (int)((t - Time.deltaTime) / 40)) Pedestrian.Gather(new Vector3(8, 0, 6)); }); Report11("cars moving on the pavement"); Clean11();
        three:
        // 3: the workshop yard: the dog, a customer arriving and walking in, cars in the way, one put on the dog
        Pedestrian.Empty(); Pedestrians.Limit = 6; p.Teleport(new Vector3(9, .1f, 3), 0); Drop11("kombi", new Vector3(-4.5f, .03f, 7.6f), 90); Drop11("opala", new Vector3(5.5f, .03f, 8.2f), 20); Drop11("gol", new Vector3(1.5f, .03f, 13.5f), 80); if (Dog.I) { Dog.I.transform.position = new Vector3(-8, 0, 5.8f); Dog.I.Command("livre"); }
        yield return Run11(12); Jobs.I.TestJob("bia", "uno", "plugs"); yield return null; var who = FindFirstObjectByType<Waiter>(); if (who) { who.transform.position = new Vector3(-7, 0, 12); Walker.Go(who.gameObject, new[] { new Vector3(-4.5f, 0, 5.5f), new Vector3(8, 0, 6), new Vector3(8, 0, 11), new Vector3(-7, 0, 12), new Vector3(1.4f, 0, 13.4f), new Vector3(1, 0, 6) }, 1.3f); }
        Move11(Drop11("saveiro", new Vector3(-9.5f, .03f, 5.6f), 90), 1.6f, 7); yield return Run11(70, t => { if (Dog.I && (int)(t / 14) != (int)((t - Time.deltaTime) / 14)) Dog.I.Command((int)(t / 14) % 2 == 0 ? "vem" : "livre"); }); Report11("workshop yard with the dog"); Clean11();
        // 4: the Centro and the beach: people who stand somewhere get a car on their toes
        foreach (var at in new[] { new Vector3(-150, .2f, 285), new Vector3(-300, 1, -262) })
        {
            p.Teleport(at, 0); yield return new WaitForSeconds(1); Region.Now(); yield return Run11(4); Folk.Now(at, 70); yield return Run11(3); seen11.Clear(); var st = FindObjectsByType<Girl>(FindObjectsSortMode.None).Where(x => !x.isPlayer && !x.seated && x.pose != Pose.Sit && !x.GetComponentInParent<Car>() && !x.GetComponentInParent<Traffic>() && x.transform.position.y < 3 && (x.transform.position - at).magnitude < 75 && !Physics.Raycast(x.transform.position + Vector3.up * 2.1f, Vector3.up, 12, 1)).ToList(); P("    standing outside at " + at + ": " + st.Count); int i = 0; foreach (var x in st.Take(5)) Drop11(i++ % 2 == 0 ? "gol" : "kombi", x.transform.position + new Vector3(.4f, 0, .3f), i * 40); yield return Run11(3); foreach (var s in seen11.Values) { s.worst = s.inside = s.run = 0; } yield return Run11(25); Report11("people standing " + (at.z > 0 ? "in the Centro" : "at the beach")); Clean11();
        }
        Time.captureDeltaTime = 0;
    }
    /// "fit11": who stands inside furniture, walls or posts at the busiest places, and do walkers pass through posts?
    static readonly Collider[] fit11 = new Collider[12];
    static string Solid11(Transform t, float r) { int k = Physics.OverlapCapsuleNonAlloc(t.position + Vector3.up * .45f, t.position + Vector3.up * 1.25f, r, fit11, 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) { var c = fit11[i]; if (c.transform.IsChildOf(t) || t.IsChildOf(c.transform) || c.attachedRigidbody || c.GetComponentInParent<Girl>()) continue; string n = c.name; for (var q = c.transform.parent; q && n.Length < 60; q = q.parent) n = q.name + "/" + n; return n; } return null; }
    IEnumerator Fit11()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.minutesPerSecond = 0; Pedestrians.Limit = 18; yield return new WaitForSeconds(1); Time.captureDeltaTime = 1 / 40f; Region.Now(); int bad = 0, all = 0; var known = new HashSet<string>();
        foreach (float h in new[] { 11f, 20.5f }) foreach (var at in new[] { new Vector4(-60, .1f, 3, 0), new Vector4(0, .1f, 3, 0), new Vector4(18, .1f, -3, 0), new Vector4(60, .1f, 3, 0), new Vector4(100, .1f, 3, 0), new Vector4(-150, .3f, 300, 0), new Vector4(-120, .3f, 262, 0), new Vector4(-195, .3f, 315, 0), new Vector4(-262, 1.2f, -258, 0), new Vector4(-300, 1.2f, -258, 0) })
        {
            g.hour = h; p.Teleport(at, 0); yield return new WaitForSeconds(.5f); Region.Now(); yield return new WaitForSeconds(2); Folk.Now(at, 60); if (at.z < 10 && at.z > -10) Pedestrian.Gather(at); yield return new WaitForSeconds(2.5f);
            foreach (var x in FindObjectsByType<Girl>(FindObjectsSortMode.None)) { if (x.isPlayer || x.GetComponentInParent<Car>() || x.GetComponentInParent<Traffic>() || (x.transform.position - (Vector3)at).magnitude > 60) continue; all++; var t = x.transform.parent && x.transform.parent.GetComponent<CapsuleCollider>() ? x.transform.parent : x.transform; if (t.GetComponent<Pedestrian>()) continue; string w = Solid11(t, x.seated || x.pose == Pose.Sit ? .02f : .13f); if (w == null || !known.Add(t.name + t.position.ToString("F0"))) continue; bad++; P("    " + h + "h " + x.displayName + " (" + t.name + ", " + x.pose + (x.seated ? ", seated" : "") + ") " + t.position.ToString("F2") + " in " + w); }
            if (at.z > 10 || at.z < -10) continue; var peds = FindObjectsByType<Pedestrian>(FindObjectsSortMode.None); var ins = new Dictionary<string, float>(); for (float t = 0; t < 20; t += Time.deltaTime) { yield return null; foreach (var q in peds) if (q.isActiveAndEnabled) { string w = Solid11(q.transform, .10f); if (w != null) { float f; string k = w + " " + q.transform.position.ToString("F0") + " " + q.Say_.Split(' ')[0]; ins.TryGetValue(k, out f); ins[k] = f + Time.deltaTime; } } } foreach (var k in ins.OrderByDescending(k => k.Value).Take(6)) P("    " + h + "h walker " + k.Value.ToString("F1") + " s in " + k.Key);
        }
        Check("nobody stands in furniture, walls or posts", bad == 0, bad + " of " + all); Time.captureDeltaTime = 0;
    }
}
