using System.Collections.Generic;
using UnityEngine;

/// Test scenes for ./cam.sh: veh_<id> puts one vehicle on the quiet end of the street, carsA/B/C.. line them up, plus small switches for the last one.
static class CarLab
{
    static readonly List<Car> made = new List<Car>(); static Car C { get { return made[made.Count - 1]; } }
    static void Clear() { foreach (var c in made) if (c) { if (c.motor) Object.Destroy(c.motor.gameObject); Object.Destroy(c.gameObject); } made.Clear(); }
    static Car Put(CarDef d, Vector3 p, float yaw) { var c = Car.Create(d, p, yaw); c.Complete(.95f, .02f); made.Add(c); return c; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Reg()
    {
        Car.Diag = System.Environment.CommandLine.Contains("cardiag"); PartDB.Init(); foreach (var d in PartDB.Cars) { var q = d; SelfTest.Do["veh_" + d.id] = () => { Clear(); Put(q, new Vector3(-104, .04f, 0), 205); }; }
        for (int k = 0; k * 5 < PartDB.Cars.Count; k++) { int g = k; SelfTest.Do["cars" + (char)('A' + k)] = () => { Clear(); for (int i = 0; i < 5 && g * 5 + i < PartDB.Cars.Count; i++) Put(PartDB.Cars[g * 5 + i], new Vector3(-110 + i * 3.1f, .04f, 0), 205); }; }
        SelfTest.Do["shop"] = () => { var d = made.Count > 0 ? C.def : PartDB.Car("gol"); Clear(); Put(d, Jobs.BayPos, 180); };
        SelfTest.Do["dump"] = () => { var q = C.body.model.Find("shell", "trim"); var a = q.colors; float r = 0; foreach (var x in a) r += x.r; Debug.Log("[car] mean r " + r / a.Length + " mat " + C.body.trim.shader.name + " ok " + C.body.trim.shader.isSupported + " attr " + string.Join(",", System.Linq.Enumerable.Select(q.GetVertexAttributes(), y => y.ToString()))); };
        SelfTest.Do["hood"] = () => C.hoodOpen = true; SelfTest.Do["doors"] = () => { C.Door(-1, true); C.Door(1, true); C.body.bootOpen = true; }; SelfTest.Do["lights"] = () => C.lights = true; SelfTest.Do["dirty"] = () => { C.dirt = 1; }; SelfTest.Do["rusty"] = () => { C.rust = .8f; C.dirt = .4f; }; SelfTest.Do["drive"] = () => { C.owned = true; Game.I.player.Enter(C); C.ignitionOn = true; }; SelfTest.Do["go"] = () => { var p = Game.I.player; C.starterHeld = true; p.auto = C.autoBox = true; C.gear = 1; C.motor.running = true; C.motor.rpm = 1500; p.TestInput(.55f, 0, .0f, false); }; SelfTest.Do["curve"] = () => Game.I.player.TestInput(.5f, 0, .5f, false); SelfTest.Do["halt"] = () => Game.I.player.TestInput(0, 1, 0, false); SelfTest.Do["mirror"] = () => { C.transform.rotation = Quaternion.Euler(0, 90, 0); };
        SelfTest.Do["lift"] = () => C.SetLift(true, 1.45f);
        for (int g = -1; g < 7; g++) { int q = g; SelfTest.Do["gear" + (q < 0 ? "R" : q.ToString())] = () => { C.autoBox = false; C.gear = q; }; } SelfTest.Do["hand"] = () => C.hand01 = 1; SelfTest.Do["lookdown"] = () => Look(22, 28); SelfTest.Do["lookleft"] = () => Look(4, -38); SelfTest.Do["lookhand"] = () => Look(48, 40); SelfTest.Do["lookright"] = () => Look(4, 34);
        foreach (var m in Car.Mods) { var id = m.id; SelfTest.Do["mod_" + id] = () => C.AddMod(id, false); }
        foreach (var x in new[] { "rodas_estrela", "rodas_tela", "rodas_coracao", "rodas_panela", "volante_esportivo", "volante_coracao", "capa_oncinha", "capa_pelucia", "capa_xadrez", "espelho_dados", "painel_gato", "painel_capivara", "neon_rosa", "neon_azul", "tip_canhao", "tip_coracao", "vidro_escuro", "adesivo_akemi", "faixa_branca", "faixa_rosa" }) { var id = x; SelfTest.Do["look_" + id] = () => { C.owned = true; Cosmetics.Get("carro_" + id).apply(true); }; }
        SelfTest.Do["nose"] = () => C.Place(new Vector3(-104, .04f, 0), 180); SelfTest.Do["unseat"] = () => { if (Game.I.player.Driving) Game.I.player.Leave(); }; SelfTest.Do["carwalk"] = Walk; SelfTest.Do["eyes"] = () => Run(Sheet("eyes", null)); SelfTest.Do["eyesnew"] = () => Run(Sheet("eyesnew", New)); SelfTest.Do["behind"] = () => { var a = C; var b = Car.Create(PartDB.Car("kombi"), a.transform.position - a.transform.forward * 9 + a.transform.right * .4f, a.transform.eulerAngles.y); b.Complete(1, 0); b.lights = false; var c = Car.Create(PartDB.Car("fusca"), a.transform.position - a.transform.forward * 7 - a.transform.right * 3.2f, a.transform.eulerAngles.y); c.Complete(1, 0); made.Insert(0, b); made.Insert(0, c); };
    }
    static void Look(float pitch, float yaw) { var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var t = typeof(Player); t.GetField("lookPitch", f).SetValue(Game.I.player, pitch); t.GetField("lookYaw", f).SetValue(Game.I.player, yaw); }
    static readonly string[] New = { "maverick", "charger", "etype", "p911", "r34", "rx7", "gt3", "m4", "f40", "m3", "miata", "supra" };
    class Runner : MonoBehaviour { } static void Run(System.Collections.IEnumerator e) { new GameObject("lab").AddComponent<Runner>().StartCoroutine(e); }
    public static string Dir { get { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-selftest"); return i < 0 ? "." : a[i + 1]; } }
    /// The player pushes against every vehicle from 12 sides: nobody may get through. Also reports scenery cars without a collider.
    static void Walk()
    {
        Clear(); var p = Game.I.player; var keep = p.transform.position; int bad = 0, n = 0; var o = new Vector3(-104, .04f, 0); foreach (var d in PartDB.Cars) foreach (bool kin in new[] { true, false })
            {
                var c = Car.Create(d, o, 90); c.Complete(1, 0); c.rb.isKinematic = kin; Physics.SyncTransforms(); string w = ""; for (int k = 0; k < 12; k++)
                {
                    var dir = Quaternion.Euler(0, k * 30, 0) * Vector3.forward; p.cc.enabled = false; p.transform.position = o + dir * (d.len / 2 + .9f) + Vector3.up * .06f; Physics.SyncTransforms(); p.cc.enabled = true; float near = 9; for (int i = 0; i < 160; i++) { p.cc.Move(-dir * .045f + Vector3.down * .03f); var l = c.transform.InverseTransformPoint(p.transform.position); near = Mathf.Min(near, l.y > .5f ? 9 : Mathf.Max(Mathf.Abs(l.x) - (d.kind == Kind.Moto ? .15f : d.wid / 2), Mathf.Abs(l.z) - d.len / 2)); } if (near < -.08f) w += " " + k * 30 + ":" + near.ToString("F2");
                }
                n++; if (w != "") { bad++; Debug.LogError("[walk] " + d.id + (kin ? " kinematic" : " free") + " lets the player in at" + w); } Object.DestroyImmediate(c.motor.gameObject); Object.DestroyImmediate(c.gameObject);
            }
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if ((t.name.StartsWith("shell_") || t.name.StartsWith("carro_") || t.name.StartsWith("car_")) && !t.GetComponentInChildren<Collider>()) { bad++; Debug.LogError("[walk] scenery car without collider: " + t.name + " at " + t.position); }
        p.Teleport(keep, 0); Debug.Log("[walk] " + n + " cases, bad " + bad);
    }
    /// One picture with the driver's view of every vehicle.
    static System.Collections.IEnumerator Sheet(string name, string[] ids)
    {
        Clear(); var L = PartDB.Cars.FindAll(d => ids == null || System.Array.IndexOf(ids, d.id) >= 0); int w = 384, h = 216, nx = 6, ny = (L.Count + nx - 1) / nx; var atlas = new Texture2D(w * nx, h * ny, TextureFormat.RGB24, false); var rt = new RenderTexture(w, h, 24); var cam = new GameObject("eyecam").AddComponent<Camera>(); cam.enabled = false; cam.targetTexture = rt; cam.fieldOfView = 72; cam.nearClipPlane = .05f; cam.farClipPlane = 250; cam.renderingPath = RenderingPath.Forward;
        for (int i = 0; i < L.Count; i++)
        {
            var c = Put(L[i], new Vector3(-104, .04f, 0), 90); c.ignitionOn = true; c.lights = true; c.radio = 0; yield return null; yield return null; cam.transform.SetPositionAndRotation((c.Moto ? c.lean : c.transform).TransformPoint(c.body.Eye), c.transform.rotation * Quaternion.Euler(3, 0, 0)); cam.Render(); RenderTexture.active = rt; atlas.ReadPixels(new Rect(0, 0, w, h), i % nx * w, (ny - 1 - i / nx) * h); RenderTexture.active = null; Debug.Log("[eye] " + L[i].id + " " + c.body.Eye.ToString("F2") + c.body.eyeNote); Clear(); yield return null;
        }
        atlas.Apply(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(Dir, name + ".jpg"), atlas.EncodeToJPG(88)); Debug.Log("[eye] sheet done");
    }
}
