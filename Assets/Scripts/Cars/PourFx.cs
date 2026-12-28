using System.Collections.Generic;
using UnityEngine;

/// Liquids that can be seen and heard: a tilted bottle with a thread of oil, water or fuel into the opening, and the hose of a petrol pump.
public class PourFx : MonoBehaviour
{
    static PourFx I; float till; FluidItem f; Vector3 target; LineRenderer line; AudioSource snd; ParticleSystem drops; float tilt, vol; string loop; public static bool Active { get { return I && Time.time < I.till && I.f; } }
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    public static Color Colour(string type) { return Kit.Hex(type.StartsWith("oil") ? "b9811c" : type == "coolant" ? "e2508f" : type == "brake" ? "d9a53a" : type == "etanol" ? "cfe3c0" : "e6cf7a"); }
    public static Material Mat(string type) { string k = type.StartsWith("oil") ? "oil" : type; Material m; if (mats.TryGetValue(k, out m) && m) return m; m = Kit.NewMat(Colour(type), .95f); return mats[k] = m; }
    static PourFx Get() { if (!I) { I = new GameObject("PourFx").AddComponent<PourFx>(); I.line = I.gameObject.AddComponent<LineRenderer>(); I.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; I.line.numCapVertices = 3; I.line.positionCount = 0; I.line.useWorldSpace = true; } return I; }
    /// Call every frame while the bottle in the hand empties into this place.
    public static void Pour(FluidItem f, Vector3 target) { if (!f) return; var p = Get(); if (p.f != f || Time.time > p.till + .3f) { p.tilt = 0; if (Time.time > p.till + .3f) Sfx.At("cap_open", target, .5f); } p.f = f; p.target = target; p.till = Time.time + .15f; }
    static float Full(FluidItem f) { return Mathf.Clamp01(f.litres / Mathf.Max(.1f, f.cap)); }
    /// Where and how the bottle is held while pouring. Called by the player instead of the usual place in the hand.
    public static void Hold(Transform t, Transform cam)
    {
        var p = I; /* from the right side, so that the bottle does not hide what runs out of it */ var d = -cam.right; d.y = 0; d.Normalize(); float want = Mathf.Lerp(138, 96, Full(p.f)); p.tilt = Mathf.Lerp(p.tilt, want, 1 - Mathf.Exp(-Time.deltaTime * 5)); float wob = Mathf.Sin(Time.time * 5.3f) * 1.6f; var axis = Vector3.Cross(Vector3.up, d); var rot = Quaternion.AngleAxis(p.tilt + wob, axis) * Quaternion.LookRotation(-d); float up = p.f.Big ? .17f : .13f;
        var spout = p.target + Vector3.up * up - d * (p.f.Big ? .07f : .045f); var at = spout - rot * p.f.Spout; t.position = Vector3.Lerp(t.position, at, 1 - Mathf.Exp(-Time.deltaTime * 12)); t.rotation = Quaternion.Slerp(t.rotation, rot, 1 - Mathf.Exp(-Time.deltaTime * 12));
    }
    void Update()
    {
        bool on = Active && f.litres > .01f; bool flow = on && tilt > 72; string want = f ? f.type.StartsWith("oil") ? "pour_oil" : f.Big ? "pour_can" : "pour_water" : loop; if (flow && loop != want) { loop = want; if (snd) Destroy(snd.gameObject); snd = Sfx.Loop(loop, transform, Vector3.zero, 0, 12); }
        vol = Mathf.MoveTowards(vol, flow ? 1 : 0, Time.deltaTime * (flow ? 5 : 7)); if (snd) { snd.transform.position = target; snd.volume = vol * .75f * Settings.SfxVol; if (f) snd.pitch = Mathf.Lerp(1.12f, .9f, Full(f)); if (vol <= 0 && snd.isPlaying) snd.Pause(); else if (vol > 0 && !snd.isPlaying) snd.Play(); } if (f && f.Cap && f.Cap.activeSelf == on) f.Cap.SetActive(!on);
        if (!flow) { if (line.positionCount > 0) { line.positionCount = 0; Sfx.At("drip", target, .5f); } if (drops) { var e0 = drops.emission; e0.rateOverTime = 0; } if (f && !Active) f = null; return; }
        var a = f.transform.TransformPoint(f.Spout); var b = target; line.sharedMaterial = Mat(f.type); const int N = 9; if (line.positionCount != N) line.positionCount = N; float h = Mathf.Max(.02f, a.y - b.y), thick = f.type.StartsWith("oil") ? .011f : f.Big ? .016f : .012f, wob = Mathf.Sin(Time.time * 23) * .0016f; for (int i = 0; i < N; i++) { float u = i / (N - 1f); var q = Vector3.Lerp(a, b, u); q.y = a.y - h * (.35f * u + .65f * u * u); q.x += wob * u; line.SetPosition(i, q); } line.startWidth = thick * (1 + .12f * Mathf.Sin(Time.time * 17)); line.endWidth = thick * .62f;
        if (!drops) { drops = Fx.PS(transform, Vector3.zero, false, Color.white, .012f, .6f, .28f, .55f, 1.1f, 0, 38); } drops.transform.position = target; var m = drops.main; m.startColor = Colour(f.type); var e = drops.emission; e.rateOverTime = f.type.StartsWith("oil") ? 5 : 22;
    }
}

/// Filling up at the pump: nozzle in the tank, the meter runs, the money goes as it runs. [E] at the pump, a full tank, an empty purse or walking off ends it.
public class Refuel : MonoBehaviour
{
    public static Refuel I; FuelPump pump; Car car; FluidItem can; float litres, paid, start, flow; LineRenderer hose; Transform nozzle; AudioSource snd; const float Rate = 2.4f; public static bool At(FuelPump p) { return I && I.pump == p; } public float Litres { get { return litres; } }
    public static string Meter { get { return I ? (I.can ? "Enchendo o galão   " : "Abastecendo " + I.car.def.name + "   ") + I.litres.ToString("F1") + " L   " + Game.Brl(I.litres * I.pump.price) + "\n[E] Parar" : null; } }
    public static void Begin(FuelPump p, Car c, FluidItem f)
    {
        if (I) I.End(null); var g = new GameObject("Refuel"); I = g.AddComponent<Refuel>(); I.pump = p; I.car = c; I.can = f; I.start = c ? c.fuel : f.litres; if (f) f.type = p.fuel; I.hose = g.AddComponent<LineRenderer>(); I.hose.sharedMaterial = Kit.Mat(Kit.Hex("1b1c20"), .4f); I.hose.widthMultiplier = .034f; I.hose.numCapVertices = 3; I.hose.numCornerVertices = 3; I.hose.positionCount = 18;
        var n = I.nozzle = Kit.Node(g.transform, p.transform.position, "bico").transform; var k = Kit.Mat(Kit.Hex(p.fuel == "etanol" ? "2f9f5a" : "d8342c"), .5f); var s = Kit.Mat(Kit.Hex("c9ced6"), .75f, .85f); Kit.Cyl(n, new Vector3(0, 0, .02f), .011f, .13f, s, new Vector3(78, 0, 0), false, 14); Kit.Box(n, new Vector3(0, .03f, -.09f), new Vector3(.036f, .05f, .12f), k, false, new Vector3(-12, 0, 0)); Kit.Box(n, new Vector3(0, -.045f, -.11f), new Vector3(.026f, .11f, .034f), k, false, new Vector3(14, 0, 0)); Kit.Pipe(n, new[] { new Vector3(0, .0f, -.05f), new Vector3(0, -.07f, -.055f), new Vector3(0, -.10f, -.09f) }, .005f, s, 6);
        Sfx.At("clunk", I.Mouth, .8f, 1.5f); I.snd = Sfx.Loop("fuel_pump", g.transform, Vector3.zero, 0, 16); I.snd.transform.position = Vector3.Lerp(p.transform.position + Vector3.up, I.Mouth, .4f); if (c && c.owned) StoryBus.Fire("refuel:" + c.def.id);
    }
    Vector3 Mouth { get { if (can) return can.transform.TransformPoint(can.Spout); return car.TankMouth; } }
    /// true = finished properly.
    public void End(string say)
    {
        if (I != this) return; I = null; Sfx.At("clunk", nozzle.position, .7f, 1.3f); Sfx.At("drip", nozzle.position, .5f); if (snd) snd.volume = 0; float cost = Mathf.Round(litres * pump.price); float rest = cost - paid; if (Mathf.Abs(rest) >= 1) { Game.I.money = Mathf.Max(0, Game.I.money - rest); } if (cost >= 1) Game.I.ledger.Add("-" + Game.Brl(cost) + "  " + litres.ToString("F0") + " L " + pump.fuel); if (say != null) Game.I.Say(say); else if (litres > .2f) Game.I.Say(can ? "Galão com " + can.litres.ToString("F0") + " L de " + can.type + ". Deu " + Game.Brl(cost) + "." : "Abastecido: " + litres.ToString("F1") + " L de " + pump.fuel + ", " + Game.Brl(cost) + "."); Destroy(gameObject);
    }
    void Update()
    {
        if (I != this) return; if (!car && !can || !pump) { End(null); return; } var m = Mouth; float dt = Time.deltaTime; if (car && (car.driver || car.motor && car.motor.running)) { End("Desligou a bomba: com o motor ligado não dá."); return; } if ((m - pump.transform.position).magnitude > 6.5f) { End("A mangueira não estica até aí."); return; }
        flow = Mathf.MoveTowards(flow, 1, dt * 1.6f); float room = car ? car.tankCap - car.fuel : can.cap - can.litres, q = Mathf.Min(Rate * flow * dt, room, Mathf.Max(0, (Game.I.money + paid) / pump.price - litres)); if (q > 0) { litres += q; if (car) car.AddFuel(pump.fuel, q); else can.litres += q; float due = Mathf.Floor(litres * pump.price); if (due > paid) { Game.I.money -= due - paid; paid = due; } } else { End(room <= .001f ? null : "Acabou o dinheiro. " + litres.ToString("F1") + " L colocados."); return; }
        // hose: hangs from the pump to the nozzle
        var a = pump.transform.position + pump.transform.up * 1.05f + (m - pump.transform.position).normalized * .28f; var dir = m - a; dir.y = 0; dir = dir.sqrMagnitude < .01f ? Vector3.forward : dir.normalized; nozzle.position = Vector3.Lerp(nozzle.position, m, 1 - Mathf.Exp(-dt * 14)); nozzle.rotation = Quaternion.Slerp(nozzle.rotation, Quaternion.LookRotation(can ? Vector3.down * .6f + dir : car.TankNormal * -1), 1 - Mathf.Exp(-dt * 14)); var b = nozzle.TransformPoint(new Vector3(0, -.09f, -.12f)); float sag = Mathf.Min(a.y, b.y) - Mathf.Min(.55f, .22f * (b - a).magnitude), low = pump.transform.position.y + .06f; for (int i = 0; i < 18; i++) { float u = i / 17f; var p2 = Vector3.Lerp(a, b, u); p2.y = Mathf.Max(low, p2.y - 4 * u * (1 - u) * (Mathf.Lerp(a.y, b.y, .5f) - sag)); hose.SetPosition(i, p2); }
        snd.volume = Mathf.MoveTowards(snd.volume, .6f * Settings.SfxVol, dt * 2.5f); snd.pitch = Mathf.Lerp(.94f, 1.05f, car ? car.fuel / car.tankCap : can.litres / can.cap);
    }
    void OnDestroy() { if (I == this) I = null; }
}
