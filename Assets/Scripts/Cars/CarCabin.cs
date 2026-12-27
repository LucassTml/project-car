using System.Linq;
using System.Collections.Generic;
using UnityEngine;

/// What happens around the driver: lamps, gauges, wipers, radio, dust, trip events and road surface.
public partial class Car
{
    public int indicate; /* -1 left, 1 right, 2 both */ public int radio = -1; public bool wipers; float blinkT, wipeT, needleS, needleR, needleT, needleF, brakeGlow, slide; AudioSource radioSrc; static readonly string[] Tunes = { "bossa_tarde", "city_pop", "phonk_corrida", "future_funk", "forro_radio", "eurobeat_turbo", "lofi_oficina", "samba_lounge", "praia_dub", "piano_noite" }, TuneNames = { "Rádio Vila 98,7: Bossa da Tarde", "Kawaii Station: city pop, Avenida Neon", "Rádio Madrugada: phonk de garagem", "Fita Cassete FM: future funk", "Rádio Forró da Serra", "Turbo FM: eurobeat para curva fechada", "Rádio Chuva: lo-fi, graxa e café", "Rádio Lounge: samba baixinho", "Rádio Maresia: dub de praia", "Rádio Lua: piano da noite" }; float bulbT;
    /// 0 asphalt, 1 dirt or grass, 2 race track. World code may set Ground to answer for places it knows.
    public static System.Func<Vector3, int> Ground; public int surface; float grip0 = 1, surfT;
    void Surface()
    {
        if (rb.isKinematic || (surfT -= Time.fixedDeltaTime) > 0) return; surfT = .15f; int s = 0; if (Ground != null) s = Ground(transform.position); else { WheelHit h; if (wc[2].enabled && wc[2].GetGroundHit(out h) && h.collider) { string n = h.collider.name.ToLower(); if (n.Contains("gram") || n.Contains("grass") || n.Contains("terra") || n.Contains("dirt") || n.Contains("areia")) s = 1; else if (n.Contains("track") || n.Contains("pista")) s = 2; } }
        surface = s; float wet = Weather.Wet; grip0 = (s == 1 ? .66f : s == 2 ? 1.08f : 1) * (1 - wet * .22f); float v = Mathf.Abs(speed); dirt = Mathf.Clamp01(dirt + v * .15f / (s == 1 ? 900 : 16000) - Weather.Rain * .0006f);
    }
    void Cabin()
    {
        float dt = Time.deltaTime; bool power = charge > .05f && Has("battery"), night = lightMode > 0 && power; Beams(power); if (night && !(motor && motor.running)) charge = Mathf.Max(0, charge - dt * .002f);
        bool br = driver && driver.brakeIn > .1f && power && gear >= 0; brakeGlow = Mathf.MoveTowards(brakeGlow, br ? 1.6f : 0, dt * 14); blinkT = indicate != 0 && power ? blinkT + dt : 0; bool bl = indicate != 0 && power && Mathf.Repeat(blinkT, .72f) < .38f; if (driver && bl != wasBl) Sfx.Play("tick", .22f); wasBl = bl; if (indicate == 1 && steer > .5f || indicate == -1 && steer < -.5f) turned = true; if (turned && Mathf.Abs(steer) < .08f && indicate != 2) { indicate = 0; turned = false; }
        body.Lamps(power ? FrontGlow : 0, Mathf.Max(brakeGlow, night ? .4f : 0), bl && indicate > 0 ? 1.3f : 0, bl && (indicate < 0 || indicate == 2) ? 1.3f : 0, gear == -1 && power && ignitionOn ? 1 : 0, night ? .8f : 0, power && ignitionOn ? (night ? 1 : .25f) : 0);
        bool on = ignitionOn && power, run = motor && motor.running; bulbT = on ? bulbT + dt : 0; float test = on && bulbT < 1.7f ? 1 : 0; /* every lamp lights for a moment when the key is turned, like in a real car */
        for (int i = 0; i < 8; i++) { var id = CarBody.LampIds[i]; body.AutoLamp(id, Mathf.Max(LampState(id), i > 1 && i != 5 && i != 7 ? test : 0)); } body.AutoLamp("abs", test); body.AutoLamp("left", bl && indicate != 1 ? 1 : 0); body.AutoLamp("right", bl && indicate > 0 ? 1 : 0); body.Levers(gear, hand01, KeyPos, def.ratios != null && def.ratios.Length > 5, dt);
        if (!driver && radio < 0 && !(motor && motor.running)) { if (needleS + needleR + needleF > .002f) Needles(0, 0, 0, 0, dt); return; }
        Needles(on ? Mathf.Clamp01(Mathf.Abs(speed) * 3.6f / 200) : 0, motor && on ? Mathf.Clamp01(motor.rpm / (Moto ? 14000 : 8000)) : 0, on && motor ? Mathf.InverseLerp(40, 130, motor.temp) : 0, on ? fuel / tankCap : 0, dt);
        bool wipe = wipers || Weather.Rain > .15f && driver && on; if (wipe || wipeT > 0) { wipeT += dt * (Weather.Rain > .6f ? 1.5f : 1); if (wipeT > 1.3f) wipeT = wipe ? 0 : -1; body.Wipe(wipeT > 0 ? .5f - .5f * Mathf.Cos(Mathf.Clamp01(wipeT / 1.3f) * Mathf.PI * 2) : 0); if (wipeT < 0) wipeT = 0; }
        Swing(dt);
        if (radioSrc) radioSrc.volume = radio >= 0 && power ? (driver ? .62f : .8f) * Settings.Music : 0;
    }
    bool wasBl, turned;
    void Needles(float s, float r, float t, float f, float dt) { float k = 1 - Mathf.Exp(-dt * 9); needleS = Mathf.Lerp(needleS, s, k); needleR = Mathf.Lerp(needleR, r, k); needleT = Mathf.Lerp(needleT, t, k * .4f); needleF = Mathf.Lerp(needleF, f, k * .4f); body.Needle("speed", needleS, 135, -135); body.Needle("rpm", needleR, 135, -135); body.Needle("temp", needleT, 60, -60); body.Needle("fuel", needleF, 60, -60); }
    public void RadioOff() { if (Moto) return; radio = -1; if (radioSrc) radioSrc.Stop(); Sfx.Play("tick"); Game.I.Say("Rádio desligado."); }
    /// Angle the driver gave each mirror (left, inside, right): x = sideways, y = up, in degrees of the view.
    public readonly Vector2[] mirrorAim = new Vector2[3]; readonly Quaternion[] mirrorRest = new Quaternion[3];
    public void TurnMirror(int i, Vector2 by) { var a = mirrorAim[i] + by; mirrorAim[i] = new Vector2(Mathf.Clamp(a.x, -24, 24), Mathf.Clamp(a.y, -16, 16)); var r = body.mirrors[i]; if (!r) return; if (mirrorRest[i].w == 0 && mirrorRest[i].x == 0 && mirrorRest[i].y == 0) mirrorRest[i] = r.transform.localRotation; r.transform.localRotation = mirrorRest[i] * Quaternion.Euler(-mirrorAim[i].y * .22f, mirrorAim[i].x * .22f, 0); }
    public string MirrorText { get { if (!mirrorAim.Any(m => m != Vector2.zero)) return null; return string.Join(";", mirrorAim.Select(m => m.x.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "," + m.y.ToString("F1", System.Globalization.CultureInfo.InvariantCulture))); } set { if (string.IsNullOrEmpty(value)) return; var q = value.Split(';'); for (int i = 0; i < 3 && i < q.Length; i++) { var k = q[i].Split(','); mirrorAim[i] = new Vector2(float.Parse(k[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(k[1], System.Globalization.CultureInfo.InvariantCulture)); TurnMirror(i, Vector2.zero); } } }
    public void NextTune()
    {
        if (Moto) { Game.I.Say("Moto não tem rádio. Cante você mesma."); return; } radio = radio >= Tunes.Length - 1 ? -1 : radio + 1; if (!radioSrc) { radioSrc = Sfx.Loop(Tunes[0], transform, new Vector3(0, 1, .4f), 0, 35); radioSrc.spatialBlend = .6f; } if (radio < 0) { radioSrc.Stop(); Game.I.Say("Rádio desligado."); return; } radioSrc.clip = Sfx.Clip(Tunes[radio]); radioSrc.Play(); Game.I.Say(TuneNames[radio]);
    }
    // ---- story events
    static readonly HashSet<string> firsts = new HashSet<string>(); float trip; bool tripped, wasRun;
    public static void Persist() { SaveGame.Register("carFirsts", () => string.Join(",", firsts), t => { firsts.Clear(); if (!string.IsNullOrEmpty(t)) foreach (var x in t.Split(',')) firsts.Add(x); }); }
    void Started() { bool r = motor.running; if (r && !wasRun && owned && firsts.Add(def.id)) StoryBus.Fire("first_start:" + def.id); wasRun = r; }
    void Trip(float m) { if (!driver) return; trip += m; if (trip > 1000 && !tripped) { tripped = true; StoryBus.Fire("test_drive:" + def.id, trip / 1000); } }
    /// A vehicle that appears on top of the player pushes her to its side: someone standing inside a collider could walk through it.
    void Shoo()
    {
        var p = Game.I ? Game.I.player : null; if (!p || p.Driving || !p.cc || !p.cc.enabled) return; var l = transform.InverseTransformPoint(p.transform.position); float w = (Moto ? .18f : def.wid / 2) + .32f; if (Mathf.Abs(l.x) > w || Mathf.Abs(l.z) > def.len / 2 + .32f || l.y < -1 || l.y > 1.6f) return; l.x = l.x < 0 ? -w : w; p.cc.enabled = false; p.transform.position = transform.TransformPoint(l); Physics.SyncTransforms(); p.cc.enabled = true;
    }
    public void NewTrip() { trip = 0; tripped = false; }

    // ---- motorcycles: the physics stands upright, only the picture leans
    public bool fallen; float leanA, spin; Quaternion forkBase = Quaternion.identity;
    void Balance(float dt)
    {
        var up = transform.up; var want = Vector3.up; WheelHit h; if (wc[0].GetGroundHit(out h)) want = Vector3.Slerp(Vector3.up, h.normal, .5f); float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(want, transform.forward), up, transform.forward); float rate = Vector3.Dot(rb.angularVelocity, transform.forward); rb.AddTorque(transform.forward * Mathf.Clamp(-roll * 2.4f - rate * 17, -160, 160), ForceMode.Acceleration);
    }
    public void Fall() { if (fallen) return; fallen = true; if (motor) motor.running = false; Sfx.At("clunk", transform.position, 1, 1.2f); Game.I.Say("Capotei a minha dignidade! ...Tudo bem, só ralou a calça.", Kit.Hex("ffc27a")); var p = driver; if (p) { p.Shake(.7f); p.Leave(); } rb.linearVelocity *= .2f; }
    void BikeLook()
    {
        float dt = Time.deltaTime, v = speed; float yr = rb.isKinematic ? 0 : rb.angularVelocity.y; float want = fallen ? 76 : dyno ? 0 : driver || !rb.isKinematic && Mathf.Abs(v) > .5f ? Mathf.Clamp(-Mathf.Atan2(v * yr, 9.81f) * Mathf.Rad2Deg * 1.05f, -44, 44) * Mathf.Clamp01(Mathf.Abs(v) / 2) : lifted ? 0 : 9; leanA = Mathf.Lerp(leanA, want, 1 - Mathf.Exp(-dt * (fallen ? 5 : 7))); lean.localRotation = Quaternion.Euler(0, 0, leanA);
        spin += v / WheelR * Mathf.Rad2Deg * dt; for (int k = 0; k < 2; k++) { var s = this[k == 0 ? "wheelFL" : "wheelRL"]; float dy = 0; var c = wc[k * 2]; if (!rb.isKinematic && c.enabled) { Vector3 p; Quaternion q; c.GetWorldPose(out p, out q); dy = Mathf.Clamp(transform.InverseTransformPoint(p).y - WheelR, -.06f, .08f); } var a = s.anchor; var l = a.localPosition; l.y = Mathf.Lerp(l.y, WheelR + dy, .4f); a.localPosition = l; if (s.part) s.part.Vis.localRotation = (k == 0 ? Quaternion.Euler(0, steer * 30, 0) : Quaternion.identity) * Quaternion.Euler(k == 0 && dyno ? 0 : spin, 0, 0); }
    }
}

/// Real mirrors: one small camera picture per frame at most (inside mirror every second frame, the two outside ones share the others), only for the car being driven (first person) or a parked one right next to you.
public class CarMirrors : MonoBehaviour
{
    static readonly Camera[] cam = new Camera[3]; static readonly RenderTexture[] rt = new RenderTexture[3]; static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock(); static readonly int Tex = Shader.PropertyToID("_MainTex"), On = Shader.PropertyToID("_On"); Car cur; float scan; readonly float[] drawn = new float[3];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { new GameObject("CarMirrors").AddComponent<CarMirrors>(); }
    void LateUpdate()
    {
        var p = Game.I ? Game.I.player : null; if (!p || Game.I.title) return; if ((scan -= Time.deltaTime) < 0 || p.car != cur && p.car) { scan = .4f; Car want = null; if (Gfx.Mirrors) { if (p.car) { if (!p.third) want = p.car; } else { float best = 3.2f; foreach (var c in Car.All) if (c && c.gameObject.activeInHierarchy) { float d = Vector3.Distance(c.transform.position + c.transform.up * .8f + c.transform.forward * c.def.prof[5], p.transform.position); if (d < best) { best = d; want = c; } } } } if (want != cur) { Show(cur, false); cur = want; Show(cur, true); } }
        if (!cur) return;
        // the inside mirror gets 40 pictures a second, each outside one 24, whatever the frame rate; never two in one frame
        float now = Time.unscaledTime; int pick = -1; float late = 0; for (int i = 0; i < 3; i++) { var r = cur.body.mirrors[i]; if (!r || !r.isVisible) continue; float q = (now - drawn[i]) * (i == 1 ? 40 : 24); if (q >= 1 && q > late) { late = q; pick = i; } } if (pick >= 0) { drawn[pick] = now; Draw(pick, cur.body.mirrors[pick], p); }
    }
    public static RenderTexture Picture(int i) { return rt[i]; }
    static void Show(Car c, bool on) { if (!c || c.body == null) return; for (int i = 0; i < 3; i++) { var r = c.body.mirrors[i]; if (!r) continue; if (!cam[i]) { cam[i] = Gfx.MirrorCam("mirror" + i, i == 1 ? 768 : 320, i == 1 ? 192 : 200, i == 1 ? 14 : 24, out rt[i]); cam[i].farClipPlane = 180; cam[i].layerCullDistances = Game.I.player.cam.layerCullDistances; cam[i].layerCullSpherical = true; } if (on) { var b = r.localBounds.size; cam[i].aspect = b.y > .01f ? Mathf.Clamp(b.x / b.y, .8f, 5) : 1.6f; } mpb.Clear(); mpb.SetTexture(Tex, rt[i]); mpb.SetFloat(On, on ? 1 : 0); r.SetPropertyBlock(on ? mpb : null); } }
    void Draw(int i, Renderer r, Player p)
    {
        var c = cur.transform; Vector3 pos = r.transform.position, dir; bool drv = p.car == cur; float near = .05f; if (drv) { dir = -c.forward + c.right * (i == 1 ? 0 : i == 0 ? -.13f : .13f) - c.up * (i == 1 ? .035f : .05f); var aim = cur.mirrorAim[i]; if (aim != Vector2.zero) dir = Quaternion.AngleAxis(-aim.x, c.up) * Quaternion.AngleAxis(aim.y, c.right) * dir; if (i == 1 && !cur.Moto) near = c.InverseTransformPoint(pos).z + cur.def.len / 2 + .12f; /* true place of the mirror; the near plane cuts away the own seats, heads and rear pillars */ } else dir = Vector3.Reflect(pos - p.cam.transform.position, -c.forward);
        cam[i].transform.SetPositionAndRotation(pos + dir.normalized * .06f, Quaternion.LookRotation(dir, c.up)); cam[i].nearClipPlane = near; float sd = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 0; cam[i].Render(); QualitySettings.shadowDistance = sd;
    }
}
