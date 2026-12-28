using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Checks added in version 5: "heat" (hard and normal driving of every car), "mirrors" (what the driver sees in each mirror).
public partial class SelfTest
{
    Dictionary<string, System.Func<IEnumerator>> Modes() { return new Dictionary<string, System.Func<IEnumerator>> { { "heat", Heat }, { "mirrors", MirrorSheet }, { "mirfit", MirFit }, { "v5", V5 }, { "v6", V6 }, { "swap", V7Swap }, { "loja10", V10Shops }, { "motor10", V10Motor }, { "voando10", V10Air }, { "vista10", V10View }, { "ingles10", Ingles10 }, { "custom", V8Custom }, { "vale10", V10Vale }, { "dyno", V8Dyno }, { "road", V8Road }, { "v7", V7 }, { "v7b", V7b }, { "plugs", Plugs }, { "rua8", V8Street }, { "rua9", V9Street }, { "poke", PokeMode }, { "mapcost", MapCost }, { "item9", V9Items }, { "loja9", V9Shops }, { "guincho9", V9Tow }, { "dica9", V9Hints }, { "fraco9", V9Weak }, { "perfx", PerfX }, { "perfs", PerfS }, { "hitch", Hitch }, { "bolo8", V8Cake }, { "booth8", V8BoothDrive }, { "barn8", V8Barn }, { "menu8", V8Menu }, { "perfd", PerfD }, { "zebra8", V8Cross }, { "loja8", V8Shop }, { "pc8", V8Pc }, { "update", UpdateRun }, { "fest", V7Fest }, { "leak", Leak }, { "dump", Dump }, { "tris", Tris }, { "bookpics", BookPics }, { "bookshots", BookShots } }; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void V5Do()
    {
        Do["nohud"] = () => { Story.Set("q_tutorial"); Hud.Hide = true; }; Do["night"] = () => Game.I.hour = 20.6f; Do["gt"] = () => ShowCar("supra", new Vector3(-196, .1f, 318), 200); Do["serra"] = () => ShowCar("maverick", new Vector3(-520, 69.6f, 256), 300); Do["rua"] = () => ShowCar("gol", new Vector3(-30, .1f, -2.2f), 90);
        Do["reta"] = () => { Creative.Start_(); }; Do["retao"] = () => Strip.Go(); Do["bay"] = () => { var c = Car.Create(PartDB.Car("gol"), new Vector3(3, .1f, -7.5f), 180); c.Complete(1, 0); foreach (var m in new[] { "turbo", "intercooler", "escape", "weber" }) c.AddMod(m, false); c.hoodOpen = true; };
    }
    static void ShowCar(string id, Vector3 at, float yaw) { var c = Car.Create(PartDB.Car(id), at, yaw); c.Complete(1, 0); c.lights = true; }

    /// Temperature after minutes of the same driving, for every car: idling in the sun, town, flat out at top speed, and flat out with a turbo.
    IEnumerator Heat()
    {
        foreach (var d in PartDB.Cars)
        {
            string line = d.id.PadRight(10); bool ok = true; float hot = PartDB.Engines[d.engine].water ? 104 : 112; foreach (var run in new[] { "parado", "cidade", "fundo", "turbo", "usado" })
            {
                if (run == "turbo" && d.kind == Kind.Moto) continue; var c = Car.Create(d, new Vector3(-300, .1f, -400), 0); c.Complete(run == "usado" ? .6f : .95f, 0); c.fuel = 40; c.charge = .95f; var m = c.motor; m.bowl = .3f; c.ignitionOn = true; const float dt = .02f; float t = 0, max = 0; while (t < 9 && !m.running) { m.Step(dt, .2f, true, 0); t += dt; } bool full = run != "parado" && run != "cidade"; if (!m.running) { line += " " + run + " não pegou"; ok = false; }
                for (t = 0; t < 420 && m.running; t += dt) { float want = full ? .93f * m.spec.redline : run == "cidade" ? .42f * m.spec.redline : 0, th = full ? 1 : run == "cidade" ? .35f : 0; c.speed = full ? 45 : run == "cidade" ? (t % 40 < 25 ? 9 : 0) : 0; c.throttle = th; float load = want > 0 ? m.spec.torque * 4 * Mathf.Clamp01((m.rpm - want) / 300) : 0; m.Step(dt, th, false, load); if (run == "turbo") m.temp += dt * .55f; max = Mathf.Max(max, m.temp); }
                line += "  " + run + " " + max.ToString("F0") + (m.running ? "" : " PAROU " + m.deathCause); if (max > hot || !m.running) ok = false; if (c.motor) DestroyImmediate(c.motor.gameObject); DestroyImmediate(c.gameObject);
            }
            Check("heat " + line, ok); yield return null;
        }
    }

    void Hold(params KeyCode[] k) { In.held.Clear(); foreach (var q in k) In.held.Add(q); }
    /// Driving helpers: automatic gearbox with reverse, shift hints, Alt look, mirrors by hand, radio, map while driving, route.
    IEnumerator V5()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 10; In.fake = true; var c = Car.Create(PartDB.Car("gol"), new Vector3(-20, .1f, -2.2f), 90); c.Complete(1, 0); c.owned = true; c.fuel = 30; p.thirdCar = false; Settings.AutoGear = true; p.Enter(c); yield return new WaitForSeconds(1.2f); c.ignitionOn = true; Hold(KeyCode.K); yield return new WaitForSeconds(2.5f); Hold(); Check("engine runs", c.motor.running); c.Hand(true);
        float x0 = c.transform.position.x; Hold(KeyCode.W); yield return new WaitForSeconds(5); Check("automatic: goes, releases the handbrake, changes up", c.speed > 9 && !c.handOn && c.gear >= 2, "speed " + c.speed.ToString("F1") + " gear " + c.gear); Hold(KeyCode.S); float t = 0; while (t < 9 && c.speed > -2.5f) { t += Time.deltaTime; yield return null; } Check("holding S stops and reverses", c.speed <= -2.5f && c.gear == -1, "speed " + c.speed.ToString("F1") + " gear " + c.gear + " after " + t.ToString("F1") + "s"); float rv = c.speed; Hold(KeyCode.W); t = 0; while (t < 7 && c.speed < 3) { t += Time.deltaTime; yield return null; } Check("W brakes the reverse and goes forward", c.speed >= 3 && c.gear >= 1, "speed " + c.speed.ToString("F1") + " gear " + c.gear); Hold(KeyCode.S); t = 0; while (t < 5 && c.speed > .8f) { t += Time.deltaTime; yield return null; } Hold(); c.Hand(true); yield return new WaitForSeconds(.5f); c.rb.isKinematic = true; c.transform.SetPositionAndRotation(new Vector3(-20, .1f, -2.2f), Quaternion.Euler(0, 90, 0));
        // hints: what a manual driver is told
        Settings.AutoGear = false; Settings.ShiftHint = true; Check("manual again", !c.autoBox); c.gear = 2; c.speed = 12; c.motor.rpm = c.motor.spec.redline * .9f; c.throttle = 1; int up = c.WantShift(); c.gear = 4; c.motor.rpm = c.motor.spec.redline * .2f; int dn = c.WantShift(); c.gear = 3; c.motor.rpm = c.motor.spec.redline * .55f; int st = c.WantShift(); Check("hints: up, down, stay", up == 1 && dn == -1 && st == 0, up + " " + dn + " " + st); c.gear = 0;
        // mirrors by hand
        for (int i = 0; i < 3; i++) { p.testFov = 0; p.SeatLook(c.body.mirrors[i].bounds.center); yield return null; yield return null; yield return null; int a = p.aimMirror; Check("mirror " + i + " under the crosshair", a == i, a.ToString()); In.mbd[0] = In.mb[0] = true; yield return null; In.mbd[0] = false; yield return null; Check("mirror " + i + " held", p.MirrorHeld); c.TurnMirror(i, new Vector2(8, -5)); yield return null; yield return null; if (i == 1) yield return Shot("v5_mirror"); In.mb[0] = false; yield return null; yield return null; Check("let go", !p.MirrorHeld); } string mt = c.MirrorText; c.MirrorText = mt; Check("mirror angles are stored", mt != null && mt.StartsWith("8"), mt);
        // radio
        Hold(KeyCode.M); yield return null; yield return null; Hold(); yield return null; yield return null; Check("M: radio on", c.radio >= 0); Hold(KeyCode.M); yield return new WaitForSeconds(.8f); Hold(); yield return null; Check("hold M: radio off", c.radio < 0);
        // map at the wheel and the route
        In.down.Add(KeyCode.Tab); yield return null; In.down.Clear(); yield return null; Check("map opens at the wheel without stopping the game", WorldMap.Over != null && !g.Busy); Route.To(new Vector3(-196, 0, 306)); yield return new WaitForSeconds(.4f); Check("route to the car meet", Route.On && Route.Path.Count > 20 && Route.Left > 250 && Route.Left < 1200, "points " + Route.Path.Count + " metres " + Route.Left.ToString("F0")); yield return Shot("v5_mapdrive"); foreach (var q in new[] { new Vector3(-530, 0, 222), new Vector3(-300, 0, -262), new Vector3(340, 0, -20), new Vector3(-424, 0, -249), new Vector3(100, 0, -8), new Vector3(40, 0, 128) }) { float t0 = Time.realtimeSinceStartup; Route.To(q); float ms = (Time.realtimeSinceStartup - t0) * 1000; float air = Vector3.Distance(c.transform.position, q), jump = 0; for (int i = 1; i < Route.Path.Count; i++) jump = Mathf.Max(jump, new Vector2(Route.Path[i].x - Route.Path[i - 1].x, Route.Path[i].z - Route.Path[i - 1].z).magnitude); Check("route to " + q.ToString("F0"), Route.Left >= air * .95f && Route.Left < air * 5 + 200 && jump < 70, "path " + Route.Left.ToString("F0") + " m, straight " + air.ToString("F0") + " m, longest step " + jump.ToString("F0") + ", " + ms.ToString("F1") + " ms"); }
        Route.To(new Vector3(100, 0, -9)); In.down.Add(KeyCode.Tab); yield return null; In.down.Clear(); WorldMap.Mini = true; p.SeatLook(c.transform.position + c.transform.forward * 9 + Vector3.up * .3f); yield return new WaitForSeconds(.6f); yield return Shot("v5_trail"); p.third = p.thirdCar = true; yield return new WaitForSeconds(.8f); yield return Shot("v5_trail3"); WorldMap.Mini = false; Route.Clear(); p.thirdCar = p.third = false; p.Leave(); In.fake = false;
        BookPanel.GoTo("Para minha neta"); g.Open(new BookPanel()); yield return new WaitForSeconds(.5f); BookPanel.TestGrid("piston"); yield return new WaitForSeconds(2.2f); yield return Shot("v5_grid"); g.Close(); g.Open(new WorldMap()); yield return new WaitForSeconds(.6f); yield return Shot("v5_map"); g.Close();
    }

    /// What the triangles on screen belong to.
    IEnumerator Tris()
    {
        var p = Game.I.player; Game.I.hour = 10; foreach (var s in new Dictionary<string, Vector4> { { "frente", new Vector4(0, .1f, -4, 0) }, { "casa", new Vector4(-28.6f, .3f, 15, 0) }, { "cassino", new Vector4(48, .1f, -11, 180) }, { "oficina", new Vector4(3.5f, .1f, 9.5f, 0) }, { "centro", new Vector4(-112, .2f, 262, 0) } })
        {
            p.Teleport(s.Value, s.Value.w); yield return new WaitForSeconds(2.5f); long all = 0; var by = new Dictionary<string, long>(); var cnt = new Dictionary<string, int>(); foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.isVisible && r.enabled) { Mesh m = r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null; if (!m) continue; long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3; all += t; var up = r.transform; string sub = ""; string k = r is SkinnedMeshRenderer ? "SKIN " + r.transform.root.name : null; while (k == null) { if (up.GetComponent<Car>()) k = "CAR " + (up.GetComponent<Car>().enabled ? "" : "off"); else if (up.name.StartsWith("Traffic")) k = "TRAFFIC"; else if (up.name.StartsWith("girl_") || up.name.StartsWith("ped")) k = "GIRL"; else if (!up.parent || up.parent.parent == null) k = up.name == "Regions" ? "Regions " + sub + (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off ? "" : " (shadow)") + " " + (r.sharedMaterial ? r.sharedMaterial.name : "") : up.name == "TownStatic" || up.name == "Arcade" || up.name == "workshop_static" ? up.name + " " + (r.sharedMaterial ? r.sharedMaterial.name : "") : up.name + "/" + r.name; else { sub = up.name == "dentro" ? "dentro" : sub == "dentro" ? "dentro " + up.name : up.name; up = up.parent; } } k = System.Text.RegularExpressions.Regex.Replace(k, "[0-9]+", "#"); long o; by.TryGetValue(k, out o); by[k] = o + t; int q; cnt.TryGetValue(k, out q); cnt[k] = q + 1; }
            P("== " + s.Key + " " + (all / 1000) + "k triangles in visible objects"); foreach (var q in by.OrderByDescending(x => x.Value).Take(90)) P("   " + (q.Value / 1000) + "k in " + cnt[q.Key] + "  " + q.Key);
        }
    }
    /// Numbers for the printed guide, straight from the game's data.
    IEnumerator Dump()
    {
        var o = new System.Text.StringBuilder(); System.Func<string, string> T = s => (s ?? "").Replace("\t", " ").Replace("\n", " "); foreach (var m in Car.Mods) o.AppendLine("MOD\t" + m.id + "\t" + T(m.name) + "\t" + m.price + "\t" + m.power + "\t" + m.grip + "\t" + m.brake + "\t" + m.moto + "\t" + m.need + "\t" + T(m.what)); foreach (var c in PartDB.Cars) { var e = PartDB.Engines[c.engine]; o.AppendLine("CAR\t" + c.id + "\t" + T(c.name) + "\t" + c.year + "\t" + e.id + "\t" + e.hp + "\t" + c.mass + "\t" + c.drive + "\t" + c.price + "\t" + c.kind); } foreach (var e in PartDB.Engines.Values) o.AppendLine("ENG\t" + e.id + "\t" + T(e.title) + "\t" + e.n + "\t" + e.hp + "\t" + e.torque + "\t" + e.redline + "\t" + e.oil + "\t" + e.oilCap + "\t" + e.coolCap + "\t" + e.fuel + "\t" + e.ign + "\t" + e.mix + "\t" + string.Join("-", e.firing) + "\t" + e.efi + "\t" + e.water);
        foreach (var f in PartDB.Fam.Values) { var g = PartDB.Engines["ap"].slots.Concat(PartDB.CarSlots(PartDB.Car("gol"))).FirstOrDefault(s => s.fam == f.id); o.AppendLine("FAM\t" + f.id + "\t" + T(f.title) + "\t" + T(f.cat) + "\t" + (g == null ? "" : g.nm.ToString("0")) + "\t" + (g == null ? "" : g.bolts.ToString()) + "\t" + (g == null ? "" : string.Join(",", g.needs)) + "\t" + T(f.fail)); } System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "dump.tsv"), o.ToString()); P("dumped"); yield return null;
    }
    static Dictionary<string, int> Census()
    {
        var d = new Dictionary<string, int>(); System.Action<string, Object[]> A = (k, l) => { foreach (var o in l) { var go = o as GameObject; if (go && (go.GetComponentInParent<Traffic>(true) || go.GetComponentInParent<Girl>(true))) continue; /* drivers come and go with the player */ string n = k + " " + (o.name == "" && o is Mesh ? "unnamed v" + ((Mesh)o).vertexCount.ToString().Aggregate("", (s, c) => s + (char)(c + 17)) : "") + System.Text.RegularExpressions.Regex.Replace(o.name, "[0-9]+", "#"); int c; d.TryGetValue(n, out c); d[n] = c + 1; } d["TOTAL " + k] = l.Length; };
        A("Mesh", Resources.FindObjectsOfTypeAll<Mesh>()); A("Material", Resources.FindObjectsOfTypeAll<Material>()); A("Texture", Resources.FindObjectsOfTypeAll<Texture>()); A("GameObject", Resources.FindObjectsOfTypeAll<GameObject>()); A("AudioClip", Resources.FindObjectsOfTypeAll<AudioClip>()); return d;
    }
    /// Repeats each activity and counts what stays behind in memory. The first rounds may fill caches; later rounds must not grow.
    IEnumerator Leak()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.money = 1e6f; float w0 = Time.realtimeSinceStartup; while (Region.Areas.Any(x => !x.Built) && Time.realtimeSinceStartup - w0 < 90) yield return null; yield return new WaitForSeconds(4); P("world complete after " + (Time.realtimeSinceStartup - w0).ToString("F0") + " s"); var acts = new Dictionary<string, System.Func<int, IEnumerator>> { { "cars", LeakCar }, { "panels", LeakPanels }, { "sounds", LeakSfx }, { "book", LeakBook } }; int k0 = 0;
        foreach (var a in acts) if (sub == "" || sub == a.Key)
            {
                for (int i = 0; i < 2; i++) yield return a.Value(k0++); yield return new WaitForSeconds(3); yield return Resources.UnloadUnusedAssets(); System.GC.Collect(); var c0 = Census(); long m0 = System.GC.GetTotalMemory(true); for (int i = 0; i < 4; i++) yield return a.Value(k0++); yield return new WaitForSeconds(3); var c1 = Census(); long m1 = System.GC.GetTotalMemory(true); yield return Resources.UnloadUnusedAssets(); var c2 = Census(); int grow = 0; var top = new List<string>();
                foreach (var q in c1) { int o; c0.TryGetValue(q.Key, out o); int o2; c2.TryGetValue(q.Key, out o2); if (q.Value - o >= 4 && !q.Key.StartsWith("GameObject ped") && !q.Key.StartsWith("TOTAL")) { top.Add(q.Key + " +" + (q.Value - o) + " (after clean-up +" + (o2 - o) + ")"); grow += q.Value - o; } } foreach (var t in new[] { "Mesh", "Material", "Texture", "GameObject", "AudioClip" }) P("  " + a.Key + " " + t + " " + c0["TOTAL " + t] + " -> " + c1["TOTAL " + t] + " -> " + c2["TOTAL " + t]); foreach (var t in top.OrderByDescending(x => int.Parse(x.Split('+')[1].Split(' ')[0])).Take(14)) P("    " + t); Check("no leak: " + a.Key, grow < 40, "left behind " + grow + ", managed " + ((m1 - m0) / 1024) + " KB");
            }
    }
    IEnumerator LeakCar(int k) { var ids = new[] { "gol", "m3", "maverick", "cg" }; foreach (var id in ids) { var c = Car.Create(PartDB.Car(id), new Vector3(-120, .2f, -2.2f), 90); c.Complete(.9f); foreach (var m in Car.Mods) if (c.ModBlocked(m.id) == null && m.id != "blower") c.AddMod(m.id, false); Game.I.player.Enter(c); c.ignitionOn = true; c.motor.running = true; yield return new WaitForSeconds(.5f); foreach (var s in c.motor.slots.Take(5).ToList()) if (s.part) Destroy(c.motor.Remove(s).gameObject); Game.I.player.Leave(); Creative.Remove(c); yield return null; } }
    IEnumerator LeakPanels(int k) { var g = Game.I; foreach (var pn in new System.Func<IPanel>[] { () => new ComputerPanel(), () => new WorldMap(), () => new Notebook() }) { g.Open(pn()); for (int i = 0; i < 12; i++) yield return null; g.Close(); yield return null; } Route.To(new Vector3(-530 + k * 9, 0, 222)); yield return new WaitForSeconds(.3f); Route.Clear(); }
    IEnumerator LeakSfx(int k) { foreach (var n in new[] { "clunk", "coin", "horn", "splash", "explode", "door", "bolt" }) { Sfx.At(n, Game.I.player.transform.position + Vector3.forward * 3); Sfx.Play(n, .3f, 1.1f); yield return new WaitForSeconds(.06f); } Fx.Steam(null, Game.I.player.transform.position); yield return new WaitForSeconds(.2f); foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) if (!ps.transform.parent) Destroy(ps.gameObject); }
    IEnumerator LeakBook(int k) { var g = Game.I; g.Open(new BookPanel()); foreach (var t in new[] { "piston", "crank", "radiator", "gearbox", "carb", "@gol", "#ap", "Fumaça tem cor, cheiro tem dono", "O carro não pega", "Trabalhando para os outros", "*" }) { BookPanel.GoTo(t); yield return new WaitForSeconds(.15f); } g.Close(); yield return null; }

    IEnumerator MirFit()
    {
        foreach (var d in PartDB.Cars.Concat(new[] { TowRig.Def })) if (d.kind != Kind.Moto && (sub == "" || sub.Split(',').Contains(d.id))) { string id = d.id; var b = Car.Create(d, new Vector3(-300, .1f, -400), 0); var m = b.body.model; var eye = b.body.Eye; DestroyImmediate(b.gameObject); float[] l, r; float b0, a0, b1, a1; string x = MirrorFix.Fit(m, 0, eye, out l, out b0, out a0), y = MirrorFix.Fit(m, 2, eye, out r, out b1, out a1); if (sub != "") P("BITS " + d.id + MirrorFix.Describe(m, 0)); P("ROW         { \"" + d.id + "\", new[] { " + string.Join(", ", l.Concat(r).Select((q, i) => q.ToString(i % 4 == 3 ? "F0" : "F2", System.Globalization.CultureInfo.InvariantCulture) + "f")) + " } },"); P("   eye " + eye.ToString("F2") + " L " + MirrorFix.Centre(m, "mirL").ToString("F2") + " R " + MirrorFix.Centre(m, "mirR").ToString("F2") + " size " + m.Find("mirL", "mirror").bounds.size.ToString("F2") + " n " + m.Find("mirL", "mirror").normals[0].ToString("F1")); Check(d.id + "  L " + b0.ToString("F2") + " -> " + a0.ToString("F2") + " " + x + "   R " + b1.ToString("F2") + " -> " + a1.ToString("F2") + " " + y, a0 > .55f && a1 > .55f); yield return null; }
    }

    /// One picture per mirror and car, zoomed in from the driver's seat, plus the brightness of what the mirror camera saw.
    bool close; IEnumerator MirrorSheet()
    {
        var p = Game.I.player; Game.I.hour = 10; var at = new Vector3(-40, .05f, 2.2f); close = sub.Contains(","); var list = PartDB.Cars.Where(c => sub == "" || (sub == "a" ? PartDB.Cars.IndexOf(c) % 2 == 0 : sub == "b" ? PartDB.Cars.IndexOf(c) % 2 == 1 : sub.Split(',').Contains(c.id))).ToList(); int n = 0;
        foreach (var o in new[] { new Vector3(-54, .05f, 2.2f), new Vector3(-50, .05f, -2.2f), new Vector3(-58, .05f, 6.6f) }) { var b = Car.Create(PartDB.Car("fusca"), o, 90, Kit.Hex("e8447c")); b.Complete(1, 0); b.rb.isKinematic = true; }
        foreach (var d in list)
        {
            var c = Car.Create(d, at, 90); c.Complete(1, 0); c.owned = true; p.third = p.thirdCar = false; p.Enter(c); p.third = false; c.rb.isKinematic = true; yield return new WaitForSeconds(1.5f); /* the door has to shut first */
            for (int i = 0; i < 3; i++)
            {
                var r = c.body.mirrors[i]; string nm = n.ToString("00") + "_" + i + "_" + d.id; if (!r) { if (!(c.Moto && i == 1)) Check(d.id + " mirror " + i + " exists", false); continue; } p.testFov = i == 1 ? 26 : close ? 6 : 22; p.SeatLook(r.bounds.center); for (int k = 0; k < 9; k++) yield return null; var rt = CarMirrors.Picture(i); float lum = 0, var_ = 0; if (rt) { var a = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = a; var px = t.GetPixels(); Destroy(t); lum = px.Average(q => q.grayscale); var_ = Mathf.Sqrt(px.Average(q => (q.grayscale - lum) * (q.grayscale - lum))); }
                var v = p.cam.WorldToViewportPoint(r.bounds.center); Check(nm + " seen", r.isVisible && v.z > 0 && lum > .05f && var_ > .03f, "lum " + lum.ToString("F2") + " contrast " + var_.ToString("F2") + " visible " + r.isVisible); yield return Shot(nm);
            }
            p.testFov = 0; p.Leave(); Destroy(c.gameObject); n++; yield return null;
        }
    }
}
