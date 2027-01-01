using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/// Checks and picture actions added in version 13.
public partial class SelfTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void V13Do()
    {
        for (int k = 0; k < 60; k++) { int i = k; Do["frente" + i] = () => { Region.Now(); if (i >= ShopTest.All.Count) return; var s = ShopTest.All[i]; var p = Game.I.player; p.Teleport(s.n.TransformPoint(new Vector3(-s.w * .28f, .1f, -6.2f)), s.n.eulerAngles.y + 14); p.SetPitch(-6); }; Do["dentro" + i] = () => { Region.Now(); if (i >= ShopTest.All.Count) return; var s = ShopTest.All[i]; var p = Game.I.player; p.Teleport(s.n.TransformPoint(new Vector3(0, .25f, .9f)), s.n.eulerAngles.y); p.SetPitch(6); }; }
        Do["lojas"] = () => { int i = 0; foreach (var s in ShopTest.All) Debug.Log("[loja] " + i++ + " " + s.name + " " + (s.n ? s.n.position.ToString("F0") + " yaw " + s.n.eulerAngles.y.ToString("F0") : "-") + " w " + s.w.ToString("F1") + " deep " + s.od.ToString("F1") + " " + ShopHours.Text(s.name)); };
        Do["cartao"] = () => { MapPins.All.Clear(); var a = MapPins.Add(-120, 60); MapPins.Edit(a, new Vector2(900, 500)); }; Do["rota"] = () => Route.To(new Vector3(-300, 0, -250)); Do["fechar"] = () => Game.I.Close();
    }
    // ---- "batida13": what crashes, use and abuse cost, for a car with an engine in front, one in the back and a motorcycle
    IEnumerator V13Crash()
    {
        Car.BlowTest = true; Story.Plain = true; var g = Game.I; string Worst(Car c, out float w) { w = 1; string n = ""; foreach (var s in c.slots) if (s.part && s.part.cond < w) { w = s.part.cond; n = s.def.id; } return n + " " + w.ToString("F2"); }
        Car New(string id) { var c = Car.Create(PartDB.Car(id), new Vector3(-60, .1f, -40), 0); c.Complete(1, 0); c.owned = true; foreach (var s in c.slots) if (s.part) s.part.cond = 1; return c; }
        foreach (var id in new[] { "gol", "fusca", "opala", "cg" })
        {
            foreach (float kmh in new[] { 20f, 40, 60, 80, 100, 130 })
            {
                var c = New(id); float v = kmh / 3.6f, w; c.Blow(new Vector3(0, .5f, c.def.len / 2), Vector3.back, v); string one = Worst(c, out w); float w1 = w; int n = 1; while (w > .3f && n < 400) { c.battered = Mathf.Max(0, c.battered - 60 * .0012f); c.Blow(new Vector3(0, .5f, c.def.len / 2), Vector3.back, v); n++; Worst(c, out w); }
                P("[batida] " + id + " " + kmh + " km/h: once " + one + ", hits a minute apart until something is worn out: " + (n >= 400 ? "never" : n.ToString()) + " (" + Worst(c, out w) + ")"); if (kmh <= 20) Check(id + " parking knocks cost nothing", w1 > .999f); if (kmh == 60) Check(id + " one crash at 60 is not the end, a dozen are", w1 > .88f && n > 4 && n <= 16, w1.ToString("F2") + " " + n); if (kmh == 100) Check(id + " fast crashes are expensive", w1 > .5f && w1 < .85f && n >= 2 && n <= 5, w1.ToString("F2") + " " + n); if (kmh == 130) Check(id + " even the worst single crash leaves the car running", w1 >= .5f && n >= 2, w1.ToString("F2") + " " + n); Destroy(c.gameObject); yield return null;
            }
        }
        // real contact with a wall: the speed that arrives in the formula
        { var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.localScale = new Vector3(8, 4, 1); wall.transform.position = new Vector3(-300, 40, 20); var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.localScale = new Vector3(20, 1, 120); floor.transform.position = new Vector3(-300, 37.5f, 0); foreach (float kmh in new[] { 30f, 60, 100 }) { var c = New("gol"); c.Place(new Vector3(-300, 38.1f, 0), 0); Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); g.player.Enter(c); c.rb.isKinematic = false; c.rb.linearVelocity = Vector3.forward * kmh / 3.6f; float t = 0; while (t < 3) { t += Time.fixedDeltaTime; if (c.transform.position.z < 15 && c.battered == 0) c.rb.linearVelocity = new Vector3(0, c.rb.linearVelocity.y, kmh / 3.6f); yield return new WaitForFixedUpdate(); } float w; string ws = Worst(c, out w); P("[batida] wall at " + kmh + ": " + ws + " battered " + c.battered.ToString("F3")); Check("wall at " + kmh + " km/h", kmh < 40 ? w > .97f : kmh < 70 ? w > .85f && w < .99f : w > .5f && w < .86f, ws); g.player.Leave(); yield return null; Destroy(c.gameObject); yield return null; } Destroy(wall); Destroy(floor); }
        Car.BlowTest = false;
    }
    // ---- "cinta13": without straps the load falls off, with straps it stays
    IEnumerator V13Straps()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); Story.Set("golruns"); g.hour = 10; g.money = 200000; TowService.Test = true; yield return null; foreach (var o in Car.All.ToList()) if (o) Destroy(o.gameObject); foreach (var tr0 in Traffic.All.ToList()) if (tr0) tr0.gameObject.SetActive(false); yield return null; Region.Now(); yield return null; Check("renting", TowService.Rent(false) && TowService.Truck); var tr = TowService.Truck; var rig = TowService.Rig; int fell = 0; System.Action<string, float> bus = (e, v) => { if (e.StartsWith("tow_fell:")) fell++; }; StoryBus.OnEvent += bus;
        foreach (var k in new[] { ("kombi", 0), ("gol", 0), ("cg", 0), ("gol", 3), ("gol", 15) })
        {
            if (p.Driving) p.Leave(); fell = 0; tr.Place(new Vector3(-51, .1f, 168), 0); var c = Car.Create(PartDB.Car(k.Item1), new Vector3(-190, .1f, 100), 90); c.Complete(.9f); c.owned = true; Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); rig.Quick(c); for (int i = 0; i < 4; i++) if ((k.Item2 & 1 << i) == 0) rig.Strap(i, false, true); p.Enter(tr); tr.Key(true); tr.autoBox = true; float t = 0, at = -1, top = 0, far = 0, vt = 0, tick = 0; string tr_ = ""; while (t < 12) { t += Time.deltaTime; if (!tr.motor.running) { p.TestInput(.1f, 0, 0, true); t = Mathf.Min(t, .5f); } else { if (tr.gear < 1) tr.gear = 1; float yaw = Mathf.DeltaAngle(0, tr.transform.eulerAngles.y); p.TestInput(t < 7 ? 1 : 0, t < 7 ? 0 : 1, Mathf.Clamp(-yaw * .05f - (tr.transform.position.x + 51) * .06f, -1, 1), false); } vt = Mathf.Max(vt, tr.speed); if (tick < t) { tick += 1.5f; tr_ += " t" + t.ToString("F1") + " v" + tr.speed.ToString("F1") + " g" + tr.gear + " rpm" + tr.motor.rpm.ToString("F0") + (tr.motor.running ? "" : " off") + (tr.handOn ? " hand" : ""); } if (fell > 0 && at < 0) { at = t; yield return Shot("cinta_" + k.Item1); } if (at > 0) top = Mathf.Max(top, c.rb.linearVelocity.magnitude); yield return null; }
            far = Vector3.Distance(c.transform.position, tr.transform.position); if (k.Item2 == 15) Check("four straps hold the " + k.Item1, fell == 0 && rig.load == c); else if (k.Item2 == 0) Check(k.Item1 + " without straps falls off", fell == 1 && rig.load == null && c.transform.parent == null && c.transform.position.y < .7f && top < 16, "after " + at.ToString("F1") + " s, up to " + top.ToString("F1") + " m/s, " + far.ToString("F0") + " m away, y " + c.transform.position.y.ToString("F2") + " exhaust " + c["exhaust"].part.cond.ToString("F2") + " " + rig.Info() + " slid " + rig.Slid + " truck top " + (vt * 3.6f).ToString("F0") + tr_); else P("[cinta] two straps: fell " + fell + " after " + at.ToString("F1"));
            if (k.Item2 == 0 && fell == 1) { tr.Place(c.transform.position + Vector3.forward * (c.def.len / 2 + 9), 0); if (p.Driving) p.Leave(); Physics.SyncTransforms(); yield return new WaitForSeconds(.5f); string e = Up(rig, c); Check(k.Item1 + " can be loaded again", e == null, e ?? ""); } p.TestInput(0, 1, 0, false); yield return new WaitForSeconds(.5f); if (p.Driving) p.Leave(); if (rig.load) Off(rig, c); rig.Want(0); for (int i = 0; i < 200 && !rig.Level; i++) rig.Pull(false, .05f); RoadLife.Scrap(c); yield return null; yield return null;
        }
        StoryBus.OnEvent -= bus;
    }
    // ---- "dinheiro13": what every job and mission pays, beside what the Gol, the bills and daily life cost
    IEnumerator V13Money()
    {
        var g = Game.I; yield return null; P("[grana] STORY JOBS id car labour faults"); foreach (var s in Campaign.Jobs_) { P("[grana] job " + s.id + " | " + s.cars + " | " + s.pay + " | " + string.Join("+", s.faults) + " | " + s.need); }
        P("[grana] FAULTS"); foreach (var f in Faults.All) P("[grana] fault " + f.id + " lvl " + f.level + " pay " + f.pay + (f.kit != null ? " kit" : "") + (f.quirk ? " quirk" : ""));
        P("[grana] QUESTS"); foreach (var q in Quests.Order) P("[grana] quest " + q.id + " | " + q.kind + " | " + q.money + " | steps " + q.steps.Count + " | " + q.need + " | " + q.title);
        var gol = PartDB.Car("gol"); float sum = 0, eng = 0; foreach (var sl in PartDB.CarSlots(gol)) { var pd = PartDB.Right(sl); if (pd != null) sum += pd.price; } foreach (var sl in PartDB.Engines[gol.engine].slots) { var pd = PartDB.Right(sl); if (pd != null) eng += pd.price; } float need = 0; int cnt = 0; var mg = Campaign.Gol; var mo = Workshop.OnStand; foreach (var a in new Assembly[] { mg, mo, mg ? mg.motor : null }) if (a) foreach (var sl in a.slots) if (!sl.part || sl.part.cond < .35f || !sl.RightTag) { need += PartDB.Right(sl.def).price; cnt++; } float lying = 0; foreach (var it in FindObjectsByType<PartItem>(FindObjectsSortMode.None)) if (!it.GetComponentInParent<Assembly>() && it.cond > .35f && !it.def.id.StartsWith("mod")) { bool fits = false; foreach (var a in new Assembly[] { mg, mo, mg ? mg.motor : null }) if (a) foreach (var sl in a.slots) if ((!sl.part || sl.part.cond < .35f || !sl.RightTag) && PartDB.Right(sl.def).id == it.def.id) fits = true; if (fits) lying += it.def.price; } P("[grana] lying about in the shop: R$ " + lying); need -= lying; P("[grana] missing, worn or wrong on the first day: " + cnt + " parts, R$ " + need); P("[grana] a whole gol: body parts " + sum + ", engine " + eng);
    }
    // ---- "mapa13": real mouse messages on the map: a mark appears exactly where the click was, the route goes there
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern System.IntPtr FindWindowEx(System.IntPtr p, System.IntPtr after, string c, string t); [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(System.IntPtr w, out uint pid);
    /// The window of this very process: other games may be open during the tests.
    static System.IntPtr Wnd() { uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id, q; var w = System.IntPtr.Zero; for (int i = 0; i < 40; i++) { w = FindWindowEx(System.IntPtr.Zero, w, "UnityWndClass", null); if (w == System.IntPtr.Zero) break; GetWindowThreadProcessId(w, out q); if (q == me) return w; } return System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle; }
    static IEnumerator Tap(Vector2 v, bool right = false) { float s = Screen.height / 1080f; int x = Mathf.RoundToInt((v.x - 960) * s + Screen.width / 2f), y = Mathf.RoundToInt(v.y * s); var l = (System.IntPtr)(y << 16 | x & 0xffff); var w = Wnd(); PostMessage(w, 0x0200, System.IntPtr.Zero, l); yield return null; PostMessage(w, right ? 0x0204u : 0x0201u, (System.IntPtr)(right ? 2 : 1), l); yield return null; PostMessage(w, right ? 0x0205u : 0x0202u, System.IntPtr.Zero, l); yield return null; }
    IEnumerator V13Map()
    {
        var g = Game.I; g.player.Teleport(new Vector3(-20, .1f, -2), 0); MapPins.All.Clear(); foreach (bool wheel in new[] { false, true })
        {
            var m = new WorldMap(); if (wheel) { var c = Car.Create(PartDB.Car("gol"), new Vector3(-60, .05f, -2.2f), 90); c.Complete(1, 0); c.owned = true; g.player.Enter(c); WorldMap.Over = m; WorldMap.Point = true; } else g.Open(m); yield return new WaitForSeconds(.6f); int n0 = MapPins.All.Count; var at = wheel ? m.Screen_(new Vector3(-120, 0, 60)) : m.Screen_(new Vector3(-150, 0, 90)); var want = wheel ? new Vector3(-120, 0, 60) : new Vector3(-150, 0, 90);
            yield return Tap(at); yield return Tap(at); yield return new WaitForSeconds(.3f); bool got = MapPins.All.Count == n0 + 1; var p = got ? MapPins.All[n0] : null; Check((wheel ? "at the wheel" : "on foot") + ": double click puts one mark on the spot", got && Mathf.Abs(p.x - want.x) < 6 && Mathf.Abs(p.z - want.z) < 6, MapPins.All.Count + " marks" + (got ? " at " + p.x.ToString("F0") + "," + p.z.ToString("F0") : "") + ", clicked " + at.ToString("F0")); yield return Shot("mapa13_" + (wheel ? "carro" : "pe")); Check("the card is open", MapPins.edit != null);
            if (got) { MapPins.edit = null; TextBox.Blur(); yield return null; } var rp = wheel ? new Vector3(-20, 0, 140) : new Vector3(-300, 0, 60); yield return Tap(m.Screen_(rp), true); yield return new WaitForSeconds(.4f); Check("right click leads there", Route.On && Mathf.Abs(Route.Goal.x - rp.x) < 6 && Mathf.Abs(Route.Goal.z - rp.z) < 6, Route.On + " " + Route.Goal.ToString("F0")); yield return Shot("rota13_" + (wheel ? "carro" : "pe")); if (wheel) { WorldMap.Over = null; WorldMap.Point = false; } else g.Close(); Route.Clear(); yield return null;
        }
        // the painted line lies on the roads it follows
        Route.To(new Vector3(-300, 0, -250)); yield return null; float worst = 0; for (int i = 2; i < Route.Path.Count - 2; i++) worst = Mathf.Max(worst, Land.RoadDist(Route.Path[i].x, Route.Path[i].z)); Check("route follows the roads", worst < 4, worst.ToString("F1") + " m"); Check("the line has the shape of the map", Route.Shape(), "");
    }
    // ---- "carros13-a": pictures of every vehicle from two sides (a = first half, b = second half; c, d = bonnet and doors open)
    IEnumerator V13Cars(string part)
    {
        var g = Game.I; var p = g.player; g.hour = 10; Hud.Hide = true; foreach (var t in Traffic.All.ToList()) if (t) t.gameObject.SetActive(false); var all = PartDB.Cars.ToList(); int half = all.Count / 2; bool open = part == "c" || part == "d"; var l = part == "a" || part == "c" ? all.Take(half).ToList() : all.Skip(half).ToList(); Strip.Build(); yield return null; var o = Strip.Start_ + new Vector3(240, .3f, 0); o.y = RoadLife.Ground(o, o.y + 2) + .02f;
        foreach (var d in l) { var c = Car.Create(d, o, 30); c.Complete(1, 0); c.owned = true; c.fuel = 20; c.Key(true); if (open) c.hoodOpen = true; float r = Mathf.Max(3.2f, d.len * .82f); for (int k = 0; k < 2; k++) { float a = (open ? k == 0 ? 20 : 45 : k == 0 ? 180 : 115) * Mathf.Deg2Rad; var at = o + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r * (open ? .82f : 1); p.Teleport(at, Quaternion.LookRotation(o - at).eulerAngles.y); p.SetPitch(open ? 16 : 8); yield return new WaitForSeconds(k == 0 ? .7f : .25f); yield return Shot("car_" + d.id + "_" + k); } Destroy(c.gameObject); yield return null; }
        Hud.Hide = false;
    }
    // ---- "uso13": hours of driving until something is worn out, driven normally, hard and brutally
    IEnumerator V13Use()
    {
        Story.Plain = false; Story.Set("plain", 0); foreach (var id in new[] { "gol", "fusca", "opala" }) foreach (var how in new[] { "normal", "hard", "abuse" })
        {
            var c = Car.Create(PartDB.Car(id), new Vector3(-60, .1f, -40), 0); c.Complete(1, 0); c.owned = true; yield return null; var m = c.motor; foreach (var a in new Assembly[] { c, m }) foreach (var s in a.slots) if (s.part) s.part.cond = 1; float red = m.spec.redline, h = 0; var first = new List<string>(); var done = new HashSet<string>(); int n = 0;
            while (h < 60 && first.Count < 5) { m.rpm = how == "normal" ? red * .42f : how == "hard" ? red * .72f : red * .95f; m.temp = how == "abuse" ? 114 : 90; m.oilP = 3; m.oilDirt = how == "abuse" ? .85f : how == "hard" ? .5f : .3f; m.ageT = 60; Aging.Engine(m, .001f, how == "normal" ? .35f : how == "hard" ? .7f : 1); c.speed = how == "normal" ? 14 : how == "hard" ? 22 : 30; Aging.Chassis(c, 60, how == "normal" ? .01f : how == "hard" ? .06f : .35f); h += 1 / 60f; foreach (var a in new Assembly[] { c, m }) foreach (var s in a.slots) if (s.part && s.part.cond < .35f && done.Add(s.def.fam)) first.Add(s.def.fam + " " + h.ToString("F1") + "h"); if (++n % 400 == 0) yield return null; }
            float at = first.Count > 0 ? float.Parse(first[0].Split(' ')[1].TrimEnd('h'), System.Globalization.CultureInfo.InvariantCulture) : 99; P("[uso] " + id + " " + how + ": " + string.Join(", ", first)); Check(id + " " + how, how == "normal" ? at > 5 : how == "hard" ? at > 1.6f : at > .25f && at < 2.5f, at + " h"); Destroy(c.gameObject); yield return null;
        }
    }
}
