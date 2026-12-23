using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Scenes and checks for the new regions (developer build only): ./cam.sh out "do:regions;do:air_serra;wait:1;name"
public static class WorldTests
{
    static void Ok(string what, bool ok, string info = "") { if (ok) Debug.Log("[world] PASS " + what + " " + info); else Debug.LogError("[world] FAIL " + what + " " + info); }
    static void Air(string n, float x, float y, float z, float yaw, float pitch) { SelfTest.Do["air_" + n] = () => { var p = Game.I.player; if (p.Driving) p.Leave(); p.Teleport(new Vector3(x, y, z), yaw); p.cc.enabled = false; p.SetPitch(pitch); }; }
    public static void Register()
    {
        SelfTest.Do["parts"] = () => { int k = 0; foreach (var c in PartWatch.All) if (c && c.transform.position.y < 0 && k++ < 12) Debug.Log("[world] low part " + c.Title + " " + c.transform.position.ToString("F1") + " parent " + (c.transform.parent ? c.transform.parent.name : "-")); Debug.Log("[world] parts " + PartWatch.All.Count + " low " + k); };
        Air("all", -240, 420, -420, 0, 52); Air("serra", -290, 150, -20, -42, 26); Air("serra2", -330, 110, 330, -120, 24); Air("praia", -300, 60, -400, 0, 22); Air("praia2", -480, 45, -300, 70, 16); Air("centro", -115, 90, 180, 0, 34); Air("centro2", -20, 55, 380, -140, 26); Air("vila", -60, 60, -60, -60, 20); Air("cach", -560, 66, 80, -70, 0);
        SelfTest.Do["drive_all"] = () => StoryMind.I.StartCoroutine(All());
        foreach (var r in Roads.All) if (r.id != "vila" && r.id != "autodromo") { var q = r; SelfTest.Do["drive_" + q.id] = () => StoryMind.I.StartCoroutine(Drive(q, 1)); SelfTest.Do["driveback_" + q.id] = () => StoryMind.I.StartCoroutine(Drive(q, -1)); }
    }
    static IEnumerator All() { Region.Now(); foreach (var r in Roads.All) if (r.id != "vila" && r.id != "autodromo") foreach (int d in new[] { 1, -1 }) if (!System.Environment.CommandLine.Contains("short") || r.id == "centro" || r.id == "comercio" || r.id == "velha") yield return StoryMind.I.StartCoroutine(Drive(r, d)); Debug.Log("[world] DONE all roads"); }
    /// A complete car follows the centre of the right lane from one end to the other; anything that stops or drops it is an error.
    static IEnumerator Drive(RoadPath r, int dir)
    {
        var p = Game.I.player; if (p.Driving) p.Leave(); float s = dir > 0 ? 3 : r.Length - 3, lane = r.dirt ? 0 : 2.1f; var car = Car.Create(PartDB.Car("escort"), r.Beside(s, lane * dir, .35f), r.Yaw(s) + (dir > 0 ? 0 : 180)); car.Complete(.95f, .02f); car.fuel = 40; car.owned = true; p.auto = true; p.Enter(car); car.ignitionOn = true; car.motor.running = true; car.motor.rpm = 1500; car.autoBox = true; car.gear = 1; yield return new WaitForSeconds(.6f);
        float t = 0, stuck = 0, worst = 0, low = 0, top = 0; string where = ""; while (t < 400)
        {
            float dt = Time.deltaTime; t += dt; float off; s = r.Nearest(car.transform.position, out off); if (dir > 0 ? s > r.Length - 7 : s < 7) break; float v = Mathf.Max(0, car.speed); top = Mathf.Max(top, v); var aim = r.Beside(s + dir * (5 + v * .55f), lane * dir); var l = car.transform.InverseTransformPoint(aim); float ang = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg;
            float bend = Mathf.Abs(r.Turn(Mathf.Clamp(s + (dir > 0 ? v * .6f : -v * .6f - 18), 0, r.Length - 20), 18)), want = Mathf.Clamp(520 / (bend + 14), 5.5f, r.dirt ? 9 : 15); p.TestInput(v < want ? 1 : 0, v > want + 1.2f ? .7f : 0, Mathf.Clamp(ang / 20, -1, 1), false);
            float gap = car.transform.position.y - r.At(s, out _).y; if (Mathf.Abs(off - lane) > worst) { worst = Mathf.Abs(off - lane); where = car.transform.position.ToString("F0"); } if (gap < low) low = gap; if (v < .8f) stuck += dt; else stuck = 0; if (stuck > 6 || gap < -1.5f || car.transform.up.y < .3f) { Ok("drive " + r.id + (dir > 0 ? "" : " back"), false, "stopped at " + car.transform.position.ToString("F1") + " s=" + s.ToString("F0") + "/" + r.Length.ToString("F0") + " v=" + v.ToString("F1") + " gap=" + gap.ToString("F2") + " up=" + car.transform.up.y.ToString("F2") + " running=" + car.motor.running + " temp=" + car.motor.temp.ToString("F0")); yield break; }
            yield return null;
        }
        Ok("drive " + r.id + (dir > 0 ? "" : " back"), t < 400, r.Length.ToString("F0") + " m in " + t.ToString("F0") + " s, top " + (top * 3.6f).ToString("F0") + " km/h, widest " + worst.ToString("F1") + " m at " + where + ", lowest " + low.ToString("F2") + ", temp " + car.motor.temp.ToString("F0")); p.TestInput(0, 1, 0, false); yield return new WaitForSeconds(.5f); p.Leave(); Object.Destroy(car.motor.gameObject); Object.Destroy(car.gameObject); Debug.Log("[world] DONE drive " + r.id);
    }
}
