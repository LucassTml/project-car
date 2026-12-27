using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// First and last script of every step of a frame: tells in which step the time went.
[DefaultExecutionOrder(-32000)] public class PhaseA : MonoBehaviour { public static readonly System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); public static readonly double[] at = new double[8], took = new double[4]; public static double fix, fixA; void FixedUpdate() { fixA = w.Elapsed.TotalMilliseconds; } void Update() { at[0] = w.Elapsed.TotalMilliseconds; } void LateUpdate() { at[2] = w.Elapsed.TotalMilliseconds; } }
[DefaultExecutionOrder(32000)] public class PhaseZ : MonoBehaviour { public static double end, scripts, late, between, draw, fixedT; void FixedUpdate() { PhaseA.fix += PhaseA.w.Elapsed.TotalMilliseconds - PhaseA.fixA; } void Update() { var t = PhaseA.w.Elapsed.TotalMilliseconds; draw = PhaseA.at[0] - end; scripts = t - PhaseA.at[0]; PhaseA.at[1] = t; fixedT = PhaseA.fix; PhaseA.fix = 0; } void LateUpdate() { end = PhaseA.w.Elapsed.TotalMilliseconds; between = PhaseA.at[2] - PhaseA.at[1]; late = end - PhaseA.at[2]; } }

/// "perfx": what costs how much. Measures a few places with single things switched off.
public partial class SelfTest
{
    IEnumerator Cost(string n, float sec = .9f)
    {
        yield return new WaitForSeconds(.25f); var p = Game.I.player; float yaw = p.Yaw; var ft = new FrameTiming[1]; float t = 0; int c = 0, f = 0; double cpu = 0, gpu = 0, rt = 0; var l = new List<float>(); while (t < sec) { p.Teleport(p.transform.position, yaw + t / sec * 360); yield return null; float d = Time.unscaledDeltaTime; t += d; c++; l.Add(d * 1000); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu += ft[0].cpuMainThreadFrameTime; rt += ft[0].cpuRenderThreadFrameTime; gpu += ft[0].gpuFrameTime; f++; } } p.Teleport(p.transform.position, yaw); f = Mathf.Max(1, f); l.Sort();
        P(string.Format("{0,-26} {1,5:F2} ms  p95 {5,5:F2}  main {2,5:F2}  render {3,5:F2}  gpu {4,5:F2}", n, t * 1000 / c, cpu / f, rt / f, gpu / f, l[(int)(l.Count * .95f)]));
    }
    /// Cost of every script type: all of one type off, then on again.
    IEnumerator PerfS()
    {
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Gfx.SetQuality(2); QualitySettings.vSyncCount = 0; var g = Game.I; var p = g.player; g.hour = 11; p.Teleport(new Vector3(0, .1f, 14), 0); yield return new WaitForSeconds(3); var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic; var ft = new FrameTiming[1]; var res = new List<KeyValuePair<float, string>>();
        // run every script method by itself many times: exact, and other programs do not disturb much
        var sw = new System.Diagnostics.Stopwatch(); float fps = 0; { float t = 0; int n = 0; while (t < 1) { yield return null; t += Time.unscaledDeltaTime; n++; } fps = n / t; }
        foreach (var where in new[] { "oficina", "rua" }) { if (where == "rua") { p.Teleport(new Vector3(-20, .1f, 6.3f), 90); yield return new WaitForSeconds(2); } res.Clear(); foreach (var m in new[] { "Update", "LateUpdate", "FixedUpdate" }) foreach (var tg in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x.enabled && x != this).GroupBy(x => x.GetType()))
        {
            System.Reflection.MethodInfo mi = null; for (var ty = tg.Key; ty != null && ty != typeof(MonoBehaviour) && mi == null; ty = ty.BaseType) mi = ty.GetMethod(m, F | System.Reflection.BindingFlags.DeclaredOnly, null, System.Type.EmptyTypes, null); if (mi == null || tg.Key.Namespace != null) continue; var ds = tg.Select(x => (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), x, mi)).ToArray(); double best = 1e9; for (int k = 0; k < 8; k++) { sw.Restart(); try { foreach (var d in ds) d(); } catch { } best = System.Math.Min(best, k < 2 ? 1e9 : sw.Elapsed.TotalMilliseconds); } res.Add(new KeyValuePair<float, string>((float)best * (m == "FixedUpdate" ? 1 / Time.fixedDeltaTime / fps : 1), tg.Key.Name + "." + m + " x" + ds.Length)); if (sw.ElapsedMilliseconds > 3) yield return null;
        }
        P("--- " + where + " at " + fps.ToString("F0") + " fps, all scripts " + res.Sum(x => x.Key).ToString("F2") + " ms"); foreach (var r in res.OrderByDescending(x => x.Key).Take(22)) P(r.Key.ToString("F3") + " ms  " + r.Value); }
    }
    /// Driving round the village with everything on Ultra, as the owner plays; then single things off.
    IEnumerator PerfD()
    {
        QualitySettings.vSyncCount = 0; Gfx.VSync = false; Settings.Quality = 3; Gfx.AA = 3; Gfx.Shadows = 3; Gfx.AO = 1; Gfx.SSR = 1; Gfx.Textures = 2; Gfx.View = 2; Gfx.MirrorQ = 2; Gfx.Mirrors = true; Gfx.Apply(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 11; yield return new WaitForSeconds(1); p.Teleport(new Vector3(-60, .1f, 6), 0); float w = 0; while (w < 14) { w += Time.unscaledDeltaTime; yield return null; }
        var c = Car.Create(PartDB.Car("gol"), new Vector3(-60, .05f, -2.2f), 90); c.Complete(1, 0); c.owned = true; c.autoBox = true; yield return new WaitForSeconds(.5f); p.Enter(c); c.Key(true); c.motor.running = true; c.motor.rpm = 2500; var ft = new FrameTiming[1];
        IEnumerator Run(string n, float from, float len)
        {
            var l = new List<float>(); double cpu = 0, rt = 0, gpu = 0; int f = 0; float s = from; float t = 0; while (s < from + len) { float d = Time.unscaledDeltaTime; s += 17 * Mathf.Min(d, .05f); Vector3 dir; Town.At(s, out dir); var at = Town.Beside(s, 2.25f); c.rb.isKinematic = true; c.transform.SetPositionAndRotation(at + Vector3.up * .05f, Quaternion.LookRotation(dir)); c.rb.position = c.transform.position; c.rb.rotation = c.transform.rotation; p.TestInput(.4f, 0, 0, false); yield return null; t += d; if (s < from + 5) continue; l.Add(Time.unscaledDeltaTime * 1000); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu += ft[0].cpuMainThreadFrameTime; rt += ft[0].cpuRenderThreadFrameTime; gpu += ft[0].gpuFrameTime; f++; } }
            l.Sort(); f = Mathf.Max(1, f); P(string.Format("{0,-22} avg {1:F2} ms ({2:F0} fps)  p95 {3:F2}  p99 {4:F2}  max {5:F1}   main {6:F2} render {7:F2} gpu {8:F2}", n, l.Average(), 1000 / l.Average(), l[(int)(l.Count * .95f)], l[(int)(l.Count * .99f)], l[l.Count - 1], cpu / f, rt / f, gpu / f));
        }
        float s0 = Town.Nearest(new Vector3(-60, 0, 0)); yield return Run("warm up", s0, 60); yield return Run("everything", s0, 90); Gfx.Mirrors = false; yield return new WaitForSeconds(.6f); yield return Run("no mirrors", s0, 90); Gfx.Mirrors = true; Gfx.SSR = 0; Gfx.Apply(); yield return Run("no floor reflections", s0, 90); Gfx.SSR = 1; Gfx.AO = 0; Gfx.Apply(); yield return Run("no contact shadow", s0, 90); Gfx.AO = 1; Gfx.AA = 1; Gfx.Apply(); yield return Run("FXAA", s0, 90); Gfx.AA = 3; Gfx.Shadows = 1; Gfx.Apply(); yield return Run("shadows medium", s0, 90); Gfx.Shadows = 3; Gfx.Apply(); QualitySettings.shadowDistance = 80; yield return Run("shadow distance 80", s0, 90); QualitySettings.vSyncCount = 0; Gfx.Apply(); g.enabled = false; yield return Run("no screen texts", s0, 90); g.enabled = true; yield return Run("everything again", s0, 90);
    }
    /// Every slow frame of a minute of driving, with what changed in it.
    static int Folks_() { return FindObjectsByType<Girl>(FindObjectsSortMode.None).Length; }
    IEnumerator Hitch()
    {
        QualitySettings.vSyncCount = 0; Settings.Quality = 3; Gfx.AA = 3; Gfx.Shadows = 3; Gfx.SSR = 1; Gfx.MirrorQ = 2; Gfx.Mirrors = true; Gfx.Apply(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 11; { float w0 = Time.unscaledTime; while (!Region.AllIn && Time.unscaledTime - w0 < 60) yield return null; P("world complete after " + (Time.unscaledTime - w0).ToString("F0") + " s"); } var c = Car.Create(PartDB.Car("gol"), new Vector3(-60, .05f, -2.2f), 90); c.Complete(1, 0); c.owned = true; c.autoBox = true; yield return null; p.Enter(c); c.Key(true); c.motor.running = true; string logs = ""; Application.logMessageReceived += (m, st, t) => logs += " | " + m.Split('\n')[0];
        new GameObject("phase").AddComponent<PhaseA>().gameObject.AddComponent<PhaseZ>(); double pd = 0, pf = 0, pu = 0, pb = 0, pl = 0; float s = Town.Nearest(new Vector3(-60, 0, 0)), t0 = Time.unscaledTime; int gc = System.GC.CollectionCount(0), n = 0, slow = 0; int cars = Car.All.Count, girls = 0, objs = 0; float probe = Gfx.Probed; long mem = 0; while (Time.unscaledTime - t0 < 60)
        {
            float d = Time.unscaledDeltaTime; n++; if (d > .018f && n > 30) { slow++; int c2 = Car.All.Count, g2 = Folks_(); string w = ""; if (System.GC.CollectionCount(0) != gc) w += " GC"; if (c2 != cars) w += " cars " + cars + ">" + c2; if (g2 != girls) w += " people " + girls + ">" + g2; if (Gfx.Probed != probe) w += " probes"; w += string.Format(" drawing+wait {0:F0} (fixed {1:F0}) updates {2:F0} coroutines {3:F0} late {4:F0}", pd, pf, pu, pb, pl); P((Time.unscaledTime - t0).ToString("F1") + " s  " + (d * 1000).ToString("F0") + " ms " + w + " mem " + (System.GC.GetTotalMemory(false) - mem) / 1024 + "k" + logs); } logs = ""; gc = System.GC.CollectionCount(0); cars = Car.All.Count; girls = Folks_(); probe = Gfx.Probed; pd = PhaseZ.draw; pf = PhaseZ.fixedT; pu = PhaseZ.scripts; pb = PhaseZ.between; pl = PhaseZ.late; mem = System.GC.GetTotalMemory(false);
            s += 17 * Mathf.Min(d, .05f); Vector3 dir; Town.At(s, out dir); var at = Town.Beside(s, 2.25f); c.rb.isKinematic = true; c.transform.SetPositionAndRotation(at + Vector3.up * .05f, Quaternion.LookRotation(dir)); c.rb.position = c.transform.position; c.rb.rotation = c.transform.rotation; p.TestInput(.4f, 0, 0, false); yield return null;
        }
        P("slow frames " + slow + " of " + n + ", " + (n / 60f).ToString("F0") + " fps"); objs++;
    }
    IEnumerator PerfX()
    {
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Gfx.SetQuality(sub == "" ? 3 : int.Parse(sub)); QualitySettings.vSyncCount = 0; var g = Game.I; var p = g.player; g.hour = 11; yield return new WaitForSeconds(3);
        foreach (var s in new[] { new KeyValuePair<string, Vector4>("oficina", new Vector4(0, .1f, 14, 0)), new KeyValuePair<string, Vector4>("casa", new Vector4(-30, .1f, 7, 0)), new KeyValuePair<string, Vector4>("fliperama", new Vector4(20, .1f, 6, 0)) })
        {
            p.Teleport(s.Value, s.Value.w); yield return new WaitForSeconds(1); string n = s.Key + " "; yield return Cost(n + "all"); var sh = QualitySettings.shadows; QualitySettings.shadows = ShadowQuality.Disable; yield return Cost(n + "no shadows"); QualitySettings.shadows = sh;
            var gs = FindObjectsByType<Girl>(FindObjectsSortMode.None).Where(x => !x.isPlayer).ToList(); foreach (var x in gs) x.gameObject.SetActive(false); yield return Cost(n + "no people (" + gs.Count + ")"); foreach (var x in gs) x.gameObject.SetActive(true);
            var tr = Traffic.All.ToList(); foreach (var x in tr) x.gameObject.SetActive(false); yield return Cost(n + "no traffic"); foreach (var x in tr) x.gameObject.SetActive(true); g.enabled = false; yield return Cost(n + "no Game+HUD"); g.enabled = true; var pp = p.cam.GetComponent<UnityEngine.Rendering.PostProcessing.PostProcessLayer>(); if (pp) { pp.enabled = false; yield return Cost(n + "no post"); pp.enabled = true; }
            var ls = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(x => x.enabled && x.type != LightType.Directional).ToList(); foreach (var x in ls) x.enabled = false; yield return Cost(n + "no lamps (" + ls.Count + ")"); foreach (var x in ls) x.enabled = true; var mb = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x.enabled && x != this && !(x is Game) && !(x is Player) && !(x is Pad)).ToList(); foreach (var x in mb) x.enabled = false; yield return Cost(n + "no scripts (" + mb.Count + ")"); foreach (var x in mb) if (x) x.enabled = true; var cm = p.cam.cullingMask; p.cam.cullingMask = 0; yield return Cost(n + "nothing drawn"); p.cam.cullingMask = cm;
        }
        // which scripts run most
        var types = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x.enabled).GroupBy(x => x.GetType().Name).OrderByDescending(x => x.Count()).Take(16); P("scripts: " + string.Join(", ", types.Select(x => x.Key + " " + x.Count())));
    }
}
