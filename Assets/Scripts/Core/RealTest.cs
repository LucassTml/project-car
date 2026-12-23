using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// "real-gol,fusca,m3": takes every single part out of a healthy car, then looks at what the engine does. Runs the simulation directly, much faster than real time.
public partial class SelfTest
{
    // what must happen without the part: X does not start, B starts but runs badly or gets into trouble, D engine fine but the car is not drivable or not safe, - no effect on the engine
    static readonly Dictionary<string, string> Want = new Dictionary<string, string> {
        { "block", "X" }, { "crank", "X" }, { "mainbearing", "B" }, { "rodbearing", "B" }, { "piston", "B" }, { "oilpump", "B" }, { "oilpan", "B" }, { "oilfilter", "B" }, { "oilcooler", "B" }, { "headgasket", "XB" }, { "head", "X" }, { "camshaft", "X" }, { "pushrods", "X" }, { "valvecover", "B" }, { "crankpulley", "XB" }, { "campulley", "X" }, { "tensioner", "XB" }, { "timingbelt", "X" }, { "timingchain", "X" }, { "waterpump", "B" }, { "thermostat", "B" }, { "fanshroud", "B" }, { "radiator", "B" }, { "hoses", "B" }, { "fan", "B" },
        { "distributor", "X" }, { "coil", "X" }, { "coilpack", "X" }, { "plug", "B" }, { "wires", "X" }, { "ecu", "X" }, { "sensor", "X" }, { "battery", "X" }, { "alternator", "B" }, { "vbelt", "B" }, { "starter", "X" }, { "intake", "X" }, { "carb", "X" }, { "throttle", "X" }, { "injectors", "X" }, { "airfilter", "B-" }, { "fuelpump", "XB" }, { "fuelline", "XB" }, { "fueltank", "XB" }, { "exmanifold", "B-" }, { "exhaust", "B" }, { "flywheel", "X" }, { "clutch", "D" }, { "gearbox", "XD" }, { "shocksF", "D" }, { "shocksR", "D" }, { "brakesF", "D" }, { "brakesR", "D" }, { "wheel", "D" }, { "chain", "D" } };
    struct Res { public bool start, seized; public float crank, t, idle, power, temp, oil, charge, miss, knock, cool, sump, tank; public string say, signs; }

    static Res Probe(string car, string without, float worn = -1)
    {
        Random.InitState(7); var c = Car.Create(PartDB.Car(car), new Vector3(-300, .1f, -400), 0); c.Complete(.95f, 0); c.fuel = 40; c.charge = .95f; var m = c.motor; m.bowl = .3f; var r = new Res();
        if (without != "") { var s = m[without] ?? c[without]; var q = new List<Slot>(); System.Action<Slot> Off = null; Off = x => { foreach (var a in new Assembly[] { m, c }) foreach (var o in a.slots) if (o.part && o.asm == x.asm && o.def.needs.Contains(x.def.id) && false) Off(o); if (x.part) { var it = x.asm.Remove(x); DestroyImmediate(it.gameObject); } }; if (worn >= 0) { foreach (var a in new Assembly[] { m, c }) foreach (var x in a.slots) if (x.def.id == without || x.def.fam == s.def.fam && s.def.fam != "piston" && s.def.fam != "plug" && s.def.fam != "wheel") x.part.cond = worn; } else Off(s); }
        r.signs = ""; Car.TestNear = true; System.Action Look = () => { foreach (var x in c.TestSigns()) if (!r.signs.Contains(x)) r.signs += x + ", "; };
        c.ignitionOn = true; const float dt = .02f; float t = 0; while (t < 9 && !m.running) { m.Step(dt, .2f, true, 0); r.crank = Mathf.Max(r.crank, m.rpm); t += dt; } r.start = m.running; r.t = t;
        if (r.start)
        {
            float sum = 0; int n = 0; for (t = 0; t < 12; t += dt) { m.Step(dt, 0, false, 0); if (t > 6) { sum += m.rpm; n++; } } Look(); r.idle = m.running ? sum / n : 0; r.miss = m.missLevel;
            for (t = 0; t < 300 && m.running && !m.seized; t += dt) { float load = m.spec.torque * .32f * Mathf.Clamp01((m.rpm - 1800) / 900); m.Step(dt, .45f, false, load); r.power = Mathf.Max(r.power, m.power); r.knock = Mathf.Max(r.knock, m.knockLevel); r.temp = Mathf.Max(r.temp, m.temp); }
            r.oil = m.oilP; c.throttle = .6f; Look(); c.throttle = 0;
        }
        r.seized = m.seized; r.charge = c.charge; r.cool = m.coolant; r.sump = m.oil; r.tank = c.fuel; r.say = (m.running ? "" : "parou ") + m.deathCause; if (c.motor) DestroyImmediate(c.motor.gameObject); DestroyImmediate(c.gameObject); return r;
    }
    IEnumerator Real()
    {
        foreach (var car in (sub == "" ? "gol" : sub).Split(','))
        {
            var h = Probe(car, ""); P("[" + car + "] healthy: start " + h.t.ToString("F1") + "s idle " + h.idle.ToString("F0") + " power " + h.power.ToString("F2") + " temp " + h.temp.ToString("F0") + " oil " + h.oil.ToString("F1") + " charge " + h.charge.ToString("F2")); Check(car + " healthy runs", h.start && !h.seized && h.temp < 104 && h.oil > 1, h.say);
            var d = PartDB.Car(car); foreach (var s in PartDB.Engines[d.engine].slots.Concat(PartDB.CarSlots(d)).ToList())
            {
                if (s.idx > 0 && (s.fam == "plug" || s.fam == "piston")) continue; string w; if (!Want.TryGetValue(s.fam, out w)) { P("no rule for " + s.fam); continue; } var r = Probe(car, s.id); bool bad = r.start && (r.seized || r.say != "" || r.idle < h.idle * .8f || r.power < h.power * .93f || r.temp > h.temp + 8 || PartDB.Engines[d.engine].water && r.temp < 72 || r.oil < h.oil * .6f || r.charge < h.charge - .08f || r.miss > .15f || r.knock > h.knock + .1f || r.cool < 1 && PartDB.Engines[d.engine].water); string got = !r.start ? "X" : bad ? "B" : "-"; if (w == "D") got = r.start && !bad ? "D" : got; if (w == "XD" && r.start) got = "D";
                Check(car + " without " + s.id + ": " + got, w.Contains(got), "want " + w + " | crank " + r.crank.ToString("F0") + " start " + r.start + " idle " + r.idle.ToString("F0") + " pow " + r.power.ToString("F2") + " temp " + r.temp.ToString("F0") + " oil " + r.oil.ToString("F1") + " ch " + r.charge.ToString("F2") + " miss " + r.miss.ToString("F2") + " " + r.say); if (got == "X" ) P("   crank " + r.crank.ToString("F0")); yield return null;
                // the same part worn out: there must be something to notice
                if (s.fam == "block" || s.fam == "fueltank" || s.fam == "flywheel") continue; r = Probe(car, s.id, .12f); string sg = r.signs; if (h.signs != "") foreach (var x in h.signs.Split(',')) if (x.Trim() != "") sg = sg.Replace(x.Trim() + ", ", ""); if (!r.start) sg += "no start "; else { if (r.say != "") sg += r.say + " "; if (r.t > h.t * 1.4f) sg += "slow start "; if (r.idle < h.idle * .9f) sg += "bad idle "; if (r.power < h.power * .92f) sg += "weak "; if (Mathf.Abs(r.temp - h.temp) > 7) sg += "temperature " + r.temp.ToString("F0") + " "; if (r.charge < h.charge - .08f) sg += "flat battery "; if (r.miss > h.miss + .1f) sg += "misfire "; if (r.knock > h.knock + .08f) sg += "knock "; if (r.oil < h.oil * .7f) sg += "oil pressure "; if (r.sump < h.sump - .4f) sg += "loses oil "; if (r.tank < h.tank - .8f) sg += "fuel leak and smell "; if (r.crank < h.crank * .8f) sg += "slow cranking "; if (r.cool < h.cool - .4f) sg += "loses water "; } bool drive = s.fam == "starter" || s.fam == "clutch" || s.fam == "gearbox" || s.fam.StartsWith("shocks") || s.fam.StartsWith("brakes") || s.fam == "wheel" || s.fam == "chain"; Check(car + " worn " + s.id + ": " + (sg == "" ? drive ? "felt while driving" : "NOTHING" : sg), sg != "" || drive); yield return null;
            }
        }
    }

    /// Looks at the visible middle of every usable thing from a few places around it: its own prompt has to come up.
    IEnumerator Aim()
    {
        Story.Set("q_tutorial"); yield return new WaitForSeconds(4); var p = Game.I.player; int ok = 0, silent = 0, hidden = 0, bad = 0; var worst = new Dictionary<string, int>(); int k = 0;
        foreach (var it in FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
        {
            if (!it || it is PartItem && ((PartItem)it).slot != null || it is Zone || it.GetComponentInParent<Car>() || it.name.StartsWith("ped_")) continue; /* walkers only have a collider while the player is near */ if ((++k & 15) == 0) yield return null; string pr = null; try { pr = it.Prompt(p); } catch { } if (string.IsNullOrEmpty(pr)) { silent++; continue; }
            var cols = it.GetComponentsInChildren<Collider>().Where(c => c.enabled).ToArray(); if (cols.Length == 0) { bad++; P("BAD no collider: " + it.name); continue; } var rs = it.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray(); Bounds b = rs.Length > 0 ? rs[0].bounds : cols[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); if (b.size.magnitude > 4) b = cols[0].bounds; if (b.size.magnitude < .001f) { silent++; continue; } /* asleep: that building only wakes up when the player is near */ var at = b.center; bool good = false, seen = false; string other = "";
            for (int d = 0; d < 32 && !good; d++)
            {
                if (d == 16) { b = cols[0].bounds; at = b.center; } // things with a small handle on a big body
                var dir = Quaternion.Euler(0, d * 45 + (d > 7 ? 22 : 0), 0) * Vector3.forward; float far = Mathf.Min(it.Range - .3f, (d > 7 ? 1.1f : 1.5f) + Mathf.Max(b.extents.x, b.extents.z) * .8f); var q = at + dir * far; RaycastHit h; if (!Physics.Raycast(q + Vector3.up * 1.2f, Vector3.down, out h, 4.5f, 1, QueryTriggerInteraction.Ignore)) continue; var feet = h.point + Vector3.up * .03f; if (Physics.CheckCapsule(feet + Vector3.up * .35f, feet + Vector3.up * 1.35f, .2f, 1 | 1 << 10, QueryTriggerInteraction.Ignore)) continue; bool low = at.y - feet.y < .5f; var eye = feet + Vector3.up * (low ? .68f : 1.48f);
                if (Physics.Linecast(eye, at, out h, 1, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(it.transform) && Vector3.Distance(h.point, at) > .22f + b.extents.magnitude) continue; seen = true; p.TestAim(null, feet, at, low); if (p.target == it) good = true; else other = p.target ? p.target.name + "/" + p.target.transform.parent?.name : "nothing";
            }
            if (good) ok++; else if (!seen) hidden++; else { bad++; string n = it.name + " in " + it.transform.parent?.name; if (!worst.ContainsKey(n)) { worst[n] = 0; P("BAD " + n + " at " + at.ToString("F1") + " size " + b.size.ToString("F1") + " got: " + other + " | " + pr.Replace("\n", " / ").Substring(0, Mathf.Min(60, pr.Length))); } worst[n]++; }
        }
        P("aim: " + ok + " right, " + bad + " wrong, " + hidden + " not reachable from the test positions, " + silent + " without a prompt now"); Check("prompts match the crosshair", bad == 0, bad + " wrong");
    }

    /// Hard use for several minutes: places, cars, crashes, engines blowing up, screens, saving and reloading the world. Prints the memory after every round, so leaks show.
    IEnumerator Soak()
    {
        float end = Time.realtimeSinceStartup + (sub == "" ? 240 : float.Parse(sub)); int round = 0; var rng = new System.Random(3); long first = 0; var spots = new[] { new Vector3(0, .1f, 12), new Vector3(48, .1f, -14), new Vector3(20, .1f, 14), new Vector3(-30, .3f, 14), new Vector3(-262, 1, -262), new Vector3(-112, 1.5f, 262), new Vector3(300, .1f, -20), new Vector3(-39, .1f, 42), new Vector3(-61, .1f, 11) };
        while (Time.realtimeSinceStartup < end)
        {
            round++; var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.money = 90000; foreach (var s in spots.OrderBy(x => rng.Next())) { g.Close(); p.Teleport(s, rng.Next(360)); g.hour = 6 + rng.Next(17); if (rng.Next(3) == 0) { Weather.Rain = 1; Weather.Set(1, 20); } yield return new WaitForSeconds(1.1f); g.Open(rng.Next(3) == 0 ? new BookPanel() : rng.Next(2) == 0 ? (IPanel)new ComputerPanel() : new Notebook(rng.Next(4))); if (g.panel is ComputerPanel) ComputerPanel.Show(new[] { "loja", "pecas", "zap", "zoe", "classificados" }[rng.Next(5)]); yield return new WaitForSeconds(.5f); g.Close(); }
            for (int k = 0; k < 3; k++) { var d = PartDB.Cars[rng.Next(PartDB.Cars.Count)]; var c = Car.Create(d, new Vector3(-120, .2f, -2.2f), 90); c.Complete(.9f); c.owned = true; foreach (var m in Car.Mods) if (c.ModBlocked(m.id) == null && rng.Next(2) == 0) c.AddMod(m.id, false); p.auto = true; p.Enter(c); c.ignitionOn = true; float t = 0; while (t < 6) { p.third = t > 3; p.ForceView(); p.TestInput(c.motor.running ? 1 : 0, 0, Mathf.Sin(t * 2) * .5f, !c.motor.running); t += Time.deltaTime; yield return null; } if (rng.Next(3) == 0) c.motor.Boom("teste", "teste"); if (p.Driving) p.Leave(); yield return new WaitForSeconds(.3f); Creative.Remove(c); }
            SaveGame.Save(); long mem = System.GC.GetTotalMemory(true) / 1048576, unity = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576, gfx = UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576, proc = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576; P("round " + round + ": script " + mem + " MB, engine " + unity + " MB, graphics " + gfx + " MB, process " + proc + " MB, objects " + FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length); if (round == 2) first = proc; Check("round " + round + " world still fine", Car.All.Count(c => c) < 90 && Game.I.player);
            Boot.Restart(Boot.Go.Load); yield return null; while (!Boot.Ready || Game.I == null || Game.I.title) yield return null; yield return new WaitForSeconds(2.5f);
        }
        P("rounds " + round);
    }
}
