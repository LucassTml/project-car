using System.Collections.Generic;
using UnityEngine;

/// Test scenes for ./cam.sh: car_<id> puts one vehicle on the quiet end of the street, carsA/B/C.. line them up, plus small switches for the last one.
static class CarLab
{
    static readonly List<Car> made = new List<Car>(); static Car C { get { return made[made.Count - 1]; } }
    static void Clear() { foreach (var c in made) if (c) { if (c.motor) Object.Destroy(c.motor.gameObject); Object.Destroy(c.gameObject); } made.Clear(); }
    static Car Put(CarDef d, Vector3 p, float yaw) { var c = Car.Create(d, p, yaw); c.Complete(.95f, .02f); made.Add(c); return c; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Reg()
    {
        Car.Diag = System.Environment.CommandLine.Contains("cardiag"); PartDB.Init(); foreach (var d in PartDB.Cars) { var q = d; SelfTest.Do["car_" + d.id] = () => { Clear(); Put(q, new Vector3(-104, .04f, 0), 205); }; }
        for (int k = 0; k * 5 < PartDB.Cars.Count; k++) { int g = k; SelfTest.Do["cars" + (char)('A' + k)] = () => { Clear(); for (int i = 0; i < 5 && g * 5 + i < PartDB.Cars.Count; i++) Put(PartDB.Cars[g * 5 + i], new Vector3(-110 + i * 3.1f, .04f, 0), 205); }; }
        SelfTest.Do["shop"] = () => { var d = made.Count > 0 ? C.def : PartDB.Car("gol"); Clear(); Put(d, Jobs.BayPos, 180); };
        SelfTest.Do["dump"] = () => { var q = C.body.model.Find("shell", "trim"); var a = q.colors; float r = 0; foreach (var x in a) r += x.r; Debug.Log("[car] mean r " + r / a.Length + " mat " + C.body.trim.shader.name + " ok " + C.body.trim.shader.isSupported + " attr " + string.Join(",", System.Linq.Enumerable.Select(q.GetVertexAttributes(), y => y.ToString()))); };
        SelfTest.Do["hood"] = () => C.hoodOpen = true; SelfTest.Do["doors"] = () => { C.Door(-1, true); C.Door(1, true); C.body.bootOpen = true; }; SelfTest.Do["lights"] = () => C.lights = true; SelfTest.Do["dirty"] = () => { C.dirt = 1; }; SelfTest.Do["rusty"] = () => { C.rust = .8f; C.dirt = .4f; }; SelfTest.Do["drive"] = () => { C.owned = true; Game.I.player.Enter(C); C.ignitionOn = true; }; SelfTest.Do["go"] = () => { var p = Game.I.player; C.starterHeld = true; p.auto = C.autoBox = true; C.gear = 1; C.motor.running = true; C.motor.rpm = 1500; p.TestInput(.55f, 0, .0f, false); }; SelfTest.Do["curve"] = () => Game.I.player.TestInput(.5f, 0, .5f, false); SelfTest.Do["halt"] = () => Game.I.player.TestInput(0, 1, 0, false); SelfTest.Do["mirror"] = () => { C.transform.rotation = Quaternion.Euler(0, 90, 0); };
        SelfTest.Do["lift"] = () => C.SetLift(true, 1.45f);
    }
}
