using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Upgrades ("preparação"): kits that are ordered, carried to the car and fitted. Each one changes how the car drives, sounds and looks.
public class ModDef { public string id, name, what, icon; public int price; public float power, grip, brake; public bool moto; public string need; }
public partial class Car
{
    public static readonly ModDef[] Mods = {
        new ModDef { id = "escape", name = "Escape esportivo", what = "Ronca bonito e solta uns 6% a mais de potência.", icon = "graphic_eq", price = 780, power = .06f, moto = true },
        new ModDef { id = "weber", name = "Kit de admissão e acerto", what = "Dupla de Weber ou remapeamento, conforme o motor. +12% de potência.", icon = "air", price = 1450, power = .12f, moto = true },
        new ModDef { id = "turbo", name = "Kit turbo", what = "+45% de potência acima de 2.500 rpm. Esquenta e cobra caro de motor cansado.", icon = "cyclone", price = 4200, power = .45f },
        new ModDef { id = "intercooler", name = "Intercooler", what = "Esfria o ar do turbo: +8% e o motor sofre bem menos.", icon = "ac_unit", price = 1600, power = .08f, need = "turbo" },
        new ModDef { id = "nitro", name = "Garrafa de nitro", what = "Segure [Shift] ao volante: 5 segundos de empurrão. Recarrega sozinha, devagar.", icon = "bolt", price = 2300 },
        new ModDef { id = "suspensao", name = "Suspensão esportiva", what = "Mais baixa e firme. Inclina menos e segura mais na curva.", icon = "height", price = 1350, grip = .07f },
        new ModDef { id = "pneus", name = "Pneus macios", what = "+16% de aderência, em qualquer piso.", icon = "trip_origin", price = 1100, grip = .16f, moto = true },
        new ModDef { id = "freios", name = "Freios maiores", what = "Freia 40% mais forte.", icon = "do_not_disturb_on", price = 950, brake = .4f, moto = true },
        new ModDef { id = "leve", name = "Alívio de peso", what = "Tira 12% do peso. Tchau, forro do porta-malas.", icon = "fitness_center", price = 600, moto = true },
        new ModDef { id = "aerofolio", name = "Aerofólio", what = "Segura a traseira em alta velocidade. E o estilo, claro.", icon = "flight", price = 540, grip = .02f },
        new ModDef { id = "blower", name = "Blower 6-71", what = "O compressor que fura o capô. Só em V8: +30% de força desde a marcha lenta.", icon = "local_fire_department", price = 6800, power = .30f },
        new ModDef { id = "gaiola", name = "Gaiola de proteção", what = "Tubos soldados de ponta a ponta. O carro torce menos e segura mais na curva.", icon = "grid_on", price = 1900, grip = .04f },
        new ModDef { id = "bancos", name = "Bancos concha", what = "Seguram você no lugar quando a curva não segura. Cinto de quatro pontos incluso.", icon = "airline_seat_recline_extra", price = 980 } };
    public static ModDef ModOf(string id) { return Mods.FirstOrDefault(m => m.id == id) ?? Swap.KitOf(id); }
    /// null = can be fitted, otherwise the reason.
    public string ModBlocked(string id) { var m = ModOf(id); if (m == null) return "Isso não vai em carro nenhum."; if (Mod(id)) return "O " + def.name + " já tem isso."; var sk = Swap.KitBlocked(this, id); if (sk != null) return sk; if (Moto && !m.moto) return "Esse kit não cabe em moto."; if (id == "blower" && PartDB.Engines[def.engine].arch != "V") return "Blower só combina com V8. O " + def.name + " tem outro tipo de motor."; if (id == "blower" && Mod("turbo") || id == "turbo" && Mod("blower")) return "Blower e turbo juntos? O capô não fecha e o bolso também não."; if (id == "gaiola" && def.kind == Kind.Van) return "Gaiola em van? Vira viveiro. Melhor não."; if (m.need != null && !Mod(m.need)) return "Antes precisa do " + ModOf(m.need).name.ToLower() + "."; if ((m.power > 0) && !motor) return "Sem motor não dá para instalar isso."; return null; }
    public void AddMod(string id, bool tell = true) { if (!mods.Add(id)) return; modsDirty = true; if (tell) { Sfx.At("clunk", transform.position); Game.I.Say(ModOf(id).name + " instalado no " + def.name + "!", UI.Green); } StoryBus.Fire("mod:" + id); }
    public void RemoveMod(string id) { if (mods.Remove(id)) modsDirty = true; }
    bool modsDirty = true; int modsSeen = -1; float modPower = 1, modGrip = 1, modBrake = 1, modMass = 1, boost, thrWas; public float nitro = 5; public bool nitroOn; readonly List<GameObject> modVis = new List<GameObject>(); AudioSource turboSnd; float lowered;
    public float Boost { get { return boost; } } public float SpringK { get { return Mod("suspensao") ? 1.3f : 1; } } public float ModGrip { get { return modGrip; } } public float ModBrake { get { return modBrake; } } public float TargetMass { get { return def.mass * modMass; } }
    public float CvNow { get { var s = PartDB.Engines[def.engine]; return s.hp * (1 + rareP + Mods.Where(m => Mod(m.id)).Sum(m => m.power)); } }
    void ModTick(float dt)
    {
        LooksTick(); if (modMotor != motor) { modMotor = motor; if (mods.Count > 0) modsDirty = true; } if (modsDirty || modsSeen != mods.Count) { modsDirty = false; modsSeen = mods.Count; modPower = 1; modGrip = 1; modBrake = 1; foreach (var m in Mods) if (Mod(m.id)) { if (m.id != "turbo") modPower += m.power; modGrip += m.grip; modBrake += m.brake; } RareMods(); modMass = (Mod("leve") ? .88f : 1) * (Mod("gaiola") ? 1.02f : 1) * rareM; lowered = Mod("suspensao") ? .05f : 0; ModLook(); if (!Moto) rb.mass = TargetMass; for (int i = 0; i < 4; i++) { var sp = wc[i].suspensionSpring; sp.spring = def.mass * 27 * SpringK; sp.targetPosition = Mathf.Clamp(.5f + (lowered + sDrop[i]) / .2f, .08f, .95f); wc[i].suspensionSpring = sp; } }
        bool run = motor && motor.running; float want = Mod("turbo") && run ? Mathf.InverseLerp(1900, 3600, motor.rpm) * Mathf.Clamp01(throttle * 1.4f) : 0; boost = Mathf.MoveTowards(boost, want, dt * (want > boost ? 1.5f : 5));
        if (Mod("turbo")) { if (!turboSnd) { turboSnd = Sfx.Loop("turbo_spool", transform, new Vector3(0, .6f, def.rear ? -1 : 1), 0, 25); } turboSnd.volume = boost * .10f * Settings.SfxVol; turboSnd.pitch = .7f + boost * .9f; if (thrWas > .6f && throttle < .2f && boost > .45f) Sfx.At("throw", transform.position, .9f, 1.5f); if (Mathf.Abs(throttle - thrWas) > .01f) thrWas = Mathf.MoveTowards(thrWas, throttle, dt * 6); if (boost > .5f && motor && driver) { float cost = Mod("intercooler") ? .25f : 1; motor.temp += dt * .55f * boost * cost; foreach (var id in new[] { "headgasket", "rodbearing", "piston2" }) if (motor[id] != null) motor[id].Hurt(dt * .00012f * cost * boost); } }
        nitroOn = Mod("nitro") && run && driver && nitro > 0 && throttle > .3f && gear > 0 && In.GetKey(KeyCode.LeftShift); nitro = Mathf.Clamp(nitro + (nitroOn ? -dt : dt * .05f), 0, 5); if (nitroOn) driver.Shake(.05f);
    }
    /// Multiplies the engine's torque.
    public float PowerMul { get { return modPower * (1 + (Mod("turbo") ? .45f * boost : 0)) * (nitroOn ? 1.55f : 1); } }
    static readonly Dictionary<string, Material> kitPaint = new Dictionary<string, Material>();
    public static Material KitPaint(string hex, float flake = .2f) { Material m; if (kitPaint.TryGetValue(hex, out m) && m) return m; m = new Material(Kit.Sh("Paint")) { color = Kit.Hex(hex) }; m.SetFloat("_Flake", flake); return kitPaint[hex] = m; }
    /// A part from extras.fbx (Blender): turbo, bottle, bucket seat, rims...
    public static GameObject Extra(string part, Transform parent, Vector3 pos, Vector3? euler = null, Material paint = null, float scale = 1)
    {
        var g = Kit.Node(parent, pos, part, euler); g.transform.localScale = Vector3.one * scale; foreach (var q in CarModel.Get("extras").pieces) if (q.part == part) Kit.MeshObj(g.transform, q.mesh, q.mat == "paint" ? paint ? paint : KitPaint("c8352e") : CarModel.Trim(), Vector3.zero, null, null, q.mat); return g;
    }
    void ModLook()
    {
        foreach (var g in modVis) if (g) Destroy(g); modVis.Clear(); foreach (var a in new Assembly[] { motor, this }) if (a) foreach (var s in a.slots) if (s.part && (PartShapes.IsKitFam(s.def.fam) || s.def.fam == "wheel")) s.part.Refresh();
        float drop = Mod("suspensao") ? .05f : 0; if (!Moto && drop != dropped) { if (rb.isKinematic && !lifted) { transform.position -= Vector3.up * (drop - dropped); rb.position = transform.position; } dropped = drop; } if (Moto) return;
        var bench = body.Part("bench"); if (bench) bench.gameObject.SetActive(!Mod("leve") && !Mod("gaiola")); var seats = body.Part("seats"); if (seats) seats.gameObject.SetActive(!Mod("bancos"));
        var chrome = Kit.Mat(Kit.Hex("e2e6ea"), .92f, 1, null, 0); var alu = Kit.Mat(Kit.Hex("b4bac2"), .6f, .85f); var red = Kit.Mat(Kit.Hex("d8352e"), .6f, .1f); var rub = Kit.Mat(Kit.Hex("17171a"), .3f); var braid = Kit.Mat(Kit.Hex("8fa0c0"), .55f, .7f); var steel = Kit.Mat(Kit.Hex("5e646c"), .45f, .7f);
        System.Action<Transform, float, Vector3[]> Hose = (p, r, pts) => { Kit.Pipe(p, pts, r, chrome, 14); foreach (var e in new[] { 0, pts.Length - 1 }) { var dir = (e == 0 ? pts[1] - pts[0] : pts[e] - pts[e - 1]).normalized; var q = Quaternion.FromToRotation(Vector3.up, dir).eulerAngles; Kit.Cyl(p, pts[e], r * 1.18f, .055f, red, q, false, 16); Kit.Torus(p, pts[e] + dir * .02f, r * 1.2f, .003f, steel, q); Kit.Torus(p, pts[e] - dir * .02f, r * 1.2f, .003f, steel, q); } };
        float up = (WheelR - .29f), front = def.len / 2;
        if (bay && motor && (Mod("turbo") || Mod("nitro") || Mod("blower")))
        {
            var g = Kit.Node(bay, Vector3.zero, "kits"); var t = g.transform; modVis.Add(g); var e = motor.spec; string a = e.arch; float h = e.Len / 2; bool ic = Mod("intercooler"), rear = def.rear; float thx = a == "I" ? -.29f : 0, thy = a == "I" ? .43f : a == "B" ? .44f : .42f, thz = a == "I" ? h * .6f : a == "B" ? .26f : h * .75f;
            if (Mod("turbo") && rear) RearTurbo(t, e, ic, new Vector3(thx, thy, thz), Hose);
            else if (Mod("turbo"))
            {
                if (a == "I")
                {
                    var T = new Vector3(.27f, .35f, h * .15f); Extra("turbo", t, T, new Vector3(0, 0, 0)); Extra("cone", t, T + new Vector3(0, 0, .11f)); Kit.Pipe(t, new[] { new Vector3(-.17f, .20f, -h * .75f), new Vector3(-.13f, .22f, -h - .07f), new Vector3(.12f, .26f, -h - .07f), new Vector3(.26f, .30f, -h * .55f), T + new Vector3(0, 0, -.11f) }, .026f, Kit.Mat(Kit.Hex("d8c8a4"), .1f), 12); Kit.Pipe(t, new[] { T + new Vector3(.0f, -.05f, -.10f), new Vector3(.30f, .12f, -h * .4f), new Vector3(.22f, -.05f, -h - .05f) }, .032f, Kit.Mat(Kit.Hex("5a4a42"), .4f, .7f), 12);
                    if (ic) { float zi = def.trans ? h + .16f : Mathf.Clamp((front - .21f - bay.localPosition.z) / bay.localScale.z, h + .16f, h + .36f), zm = (h + zi) / 2 + .03f; /* never past the bumper */ Hose(t, .028f, new[] { T + new Vector3(-.10f, -.02f, .06f), new Vector3(.24f, .20f, h + .06f), new Vector3(.33f, .16f, zm), new Vector3(.33f, .04f, zi) }); Hose(t, .030f, new[] { new Vector3(-.33f, .04f, zi), new Vector3(-.33f, .20f, zm), new Vector3(-.31f, .41f, h + .08f), new Vector3(thx, thy, thz) }); Extra("bov", t, new Vector3(-.32f, .37f, h + .12f), new Vector3(0, 90, 20)); }
                    else { Hose(t, .030f, new[] { T + new Vector3(-.10f, .0f, .06f), new Vector3(.20f, .43f, h * .7f), new Vector3(.10f, .48f, h + .06f), new Vector3(-.16f, .48f, h + .06f), new Vector3(thx, thy, thz) }); Extra("bov", t, new Vector3(-.03f, .495f, h + .065f), new Vector3(0, 0, 8)); }
                }
                else foreach (float s in new[] { -1f, 1f })
                    {
                        if (a == "B" && s < 0) continue; var T = a == "V" ? new Vector3(s * .37f, .30f, h * .72f) : a == "B" ? new Vector3(.27f, .22f, .32f) : new Vector3(s * (def.trans ? .28f : .33f), .10f, h + (def.trans ? .0f : .12f)); Extra("turbo", t, T, new Vector3(0, a == "V" ? 0 : s * 20, 0), null, a == "V" ? .95f : .9f); Extra("cone", t, T + new Vector3(0, 0, .10f), null, null, .85f); Kit.Pipe(t, a == "V" ? new[] { new Vector3(s * .33f, .14f, -.05f), new Vector3(s * .38f, .20f, .05f), T + new Vector3(0, 0, -.10f) } : new[] { new Vector3(s * .2f, .05f, .14f), new Vector3(s * .29f, .08f, .18f), T + new Vector3(0, 0, -.10f) }, .027f, Kit.Mat(Kit.Hex("d8c8a4"), .1f), 12);
                        Hose(t, .027f, a == "V" ? new[] { T + new Vector3(-s * .08f, .03f, .05f), new Vector3(s * .27f, .46f, h * .9f), new Vector3(s * .12f, .48f, h * .85f), new Vector3(s * .05f, thy + .02f, h * .5f) } : new[] { T + new Vector3(-s * .08f, .02f, .05f), new Vector3(s * .22f, .40f, .34f), new Vector3(s * .10f, .47f, .30f), new Vector3(0, thy, thz) }); if (s > 0) Extra("bov", t, a == "V" ? new Vector3(.20f, .48f, h * .88f) : new Vector3(.17f, .45f, .33f), new Vector3(0, 0, -25));
                    }
            }
            if (Mod("nitro")) { var q = a == "I" ? new Vector3(-.16f, .50f, -h * .55f) : new Vector3(.12f, a == "B" ? .56f : .50f, -h * .6f); var bl = Kit.Mat(Kit.Hex("2a5ad8"), .75f, .7f); var rd = Kit.Mat(Kit.Hex("e0303a"), .75f, .7f); Kit.Box(t, q, new Vector3(.12f, .008f, .07f), alu, false); Kit.Cyl(t, q + new Vector3(-.03f, .035f, 0), .020f, .055f, bl); Kit.Cyl(t, q + new Vector3(.03f, .035f, 0), .020f, .055f, rd); foreach (float s in new[] { -.03f, .03f }) { Kit.Cyl(t, q + new Vector3(s, .066f, 0), .008f, .012f, chrome, null, false, 6); Kit.Box(t, q + new Vector3(s, .012f, 0), new Vector3(.036f, .022f, .036f), chrome, false); } Kit.Pipe(t, new[] { q + new Vector3(-.03f, .012f, -.02f), q + new Vector3(-.05f, .02f, -.12f), new Vector3(q.x - .1f, q.y - .08f, -h - .12f) }, .007f, braid, 8); Kit.Pipe(t, new[] { q + new Vector3(.03f, .012f, .02f), q + new Vector3(.02f, .03f, .10f), new Vector3(Mathf.Lerp(q.x, thx, .8f), thy + .03f, thz * .3f) }, .006f, red, 8); }
            if (Mod("blower") && a == "V") { BonnetScoop(); Extra("blower", t, new Vector3(0, .42f, 0), null, body.paint); foreach (float s in new[] { -1f, 1f }) Kit.Box(t, new Vector3(.024f + s * .058f, .285f, h + .115f), new Vector3(.006f, .44f, .045f), rub, false, new Vector3(0, 0, -s * 1.5f - 4)); Kit.Cyl(t, new Vector3(0, .05f, h + .115f), .06f, .05f, chrome, new Vector3(90, 0, 0)); }
        }
        if (Mod("intercooler"))
        {
            bool rr = def.rear; var uq = BayUpright; bool lay = rr && motor && motor.spec.arch == "I"; var g = Kit.Node(rr ? bay : transform, rr ? uq * (lay ? new Vector3(.32f, .44f, 0) : new Vector3(-.50f, .27f, 0)) : new Vector3(0, .30f + up, front - (def.prof[0] < .72f || def.id == "miata" || def.wid > 1.70f ? .235f : .18f)), "intercooler"); if (rr) g.transform.localRotation = uq * Quaternion.Euler(lay ? -90 : 0, -90, 0); float w = rr ? .24f : Mathf.Min(.52f, def.wid * .32f); Kit.Box(g.transform, Vector3.zero, new Vector3(w, .17f, .06f), steel, false); for (int i = 0; i < 9; i++) Kit.Box(g.transform, new Vector3(0, -.072f + i * .018f, .031f), new Vector3(w - .02f, .007f, .006f), chrome, false); foreach (float s in new[] { -1f, 1f }) { Kit.Cone(g.transform, new Vector3(s * (w / 2 + .035f), 0, 0), .085f, .035f, .07f, alu, new Vector3(0, 0, -s * 90)); if (!rr) Kit.Pipe(g.transform, new[] { new Vector3(s * (w / 2 + .06f), 0, 0), new Vector3(s * (w / 2 + .09f), .04f, -.05f), new Vector3(s * (w / 2 + .05f), .10f, -.16f) }, .028f, chrome, 12); } Kit.Text(g.transform, new Vector3(0, 0, .036f), "FUSCAO", .09f, Color.white, new Vector3(0, 180, 0)); modVis.Add(g);
        }
        if (Mod("escape") && Look("tip") == null) { var g = Extra("tipdual", transform, new Vector3(def.rear ? 0 : def.wid * .26f, .235f + up, -front - .015f)); modVis.Add(g); }
        if (Mod("aerofolio") && def.wing <= 0)
        {
            bool hatch = def.prof[2] + .05f < def.hgt - .25f && def.prof[8] < -front + .5f && def.body != "coupe" && def.body != "roadster" && def.body != "pickup"; float ty = def.kind == Kind.Van || hatch ? def.hgt - .02f : def.prof[4] + .02f, tz = def.kind == Kind.Van || hatch ? def.prof[7] + .02f : -front + .20f; var g = Kit.Node(transform, new Vector3(0, ty, tz), "aerofolio"); var bk = Kit.Mat(Kit.Hex("17171b"), .75f); float H = hatch || def.kind == Kind.Van ? .11f : .20f, W = def.wid * (hatch ? .72f : .86f);
            foreach (float s in new[] { -1f, 1f }) { Kit.Box(g.transform, new Vector3(s * W * .30f, H / 2 - .01f, 0), new Vector3(.016f, H, .10f), bk, false, new Vector3(-8, 0, 0)); Kit.Box(g.transform, new Vector3(s * W / 2, H - .005f, 0), new Vector3(.014f, .12f, .27f), body.paint, false); } Kit.Box(g.transform, new Vector3(0, H, 0), new Vector3(W, .020f, .21f), bk, false, new Vector3(-9, 0, 0)); Kit.Box(g.transform, new Vector3(0, H + .035f, -.10f), new Vector3(W, .012f, .075f), body.paint, false, new Vector3(-28, 0, 0)); modVis.Add(g);
        }
        if (Mod("nitro")) modVis.Add(Extra("bottle", transform, def.rear ? new Vector3(-.05f, .42f + up, front - .72f) : new Vector3(-.03f, (def.kind == Kind.Van ? .62f : .47f) + up, Mathf.Max(-front + .62f, def.prof[8] + .02f)), new Vector3(0, 180, 0), KitPaint("2a6ad8")));
        if (Mod("bancos")) foreach (float s in new[] { -1f, 1f }) modVis.Add(Extra("bucket", transform, new Vector3(s * Mathf.Abs(body.seat.x), body.seat.y, body.seat.z), null, KitPaint("c8352e")));
        if (Mod("gaiola") && def.kind != Kind.Van)
        {
            var g = Kit.Node(transform, Vector3.zero, "gaiola"); var m = Kit.Mat(Kit.Hex("d8dce0"), .55f, .1f); var t = g.transform; bool open = def.body == "roadster"; float yf = .33f + up, yr = open ? def.hgt - .02f : def.hgt - .115f, xb = def.wid / 2 - .17f, xr = def.wid / 2 - (open ? .30f : .31f), zm = body.seat.z - .42f, zf = def.prof[6] - .02f, zd = def.prof[5] - .22f, yd = def.prof[1] - .02f; const float R = .019f;
            Kit.Pipe(t, new[] { new Vector3(-xb, yf, zm), new Vector3(-xb, def.prof[2], zm), new Vector3(-xr, yr - .03f, zm), new Vector3(-xr + .07f, yr, zm), new Vector3(xr - .07f, yr, zm), new Vector3(xr, yr - .03f, zm), new Vector3(xb, def.prof[2], zm), new Vector3(xb, yf, zm) }, R, m, 10); Kit.Pipe(t, new[] { new Vector3(-xb, yf + .05f, zm), new Vector3(xr, yr - .04f, zm) }, R * .85f, m, 10); Kit.Pipe(t, new[] { new Vector3(-xb, .78f + up, zm), new Vector3(xb, .78f + up, zm) }, R * .85f, m, 10);
            foreach (float s in new[] { -1f, 1f }) { if (!open) Kit.Pipe(t, new[] { new Vector3(s * xr, yr - .03f, zm), new Vector3(s * xr, yr - .01f, (zm + zf) / 2), new Vector3(s * xr, yr - .02f, zf), new Vector3(s * (xb + .02f), yd, zd), new Vector3(s * xb, yf, zd - .05f) }, R, m, 10); Kit.Pipe(t, new[] { new Vector3(s * xr, yr - .04f, zm), new Vector3(s * (xb - .05f), .55f + up, Mathf.Max(zm - .75f, -front + .5f)) }, R, m, 10); Kit.Pipe(t, new[] { new Vector3(s * xb, .66f + up, zm), new Vector3(s * xb, .46f + up, zd - .06f) }, R * .85f, m, 10); foreach (var q in new[] { new Vector3(s * xb, yf + .01f, zm), new Vector3(s * xb, yf + .01f, zd - .05f) }) Kit.Box(t, q, new Vector3(.09f, .012f, .09f), steel, false); }
            modVis.Add(g);
        }
        foreach (var g in modVis) foreach (var f in g.GetComponentsInChildren<MeshFilter>()) if (f.GetComponent<Renderer>().sharedMaterial == body.paint && f.sharedMesh.colors32.Length == 0 || f.name == "box" && f.GetComponent<Renderer>().sharedMaterial == body.paint) { var me = Instantiate(f.sharedMesh); var cl = new Color32[me.vertexCount]; for (int i = 0; i < cl.Length; i++) cl[i] = new Color32(255, 0, 0, 255); me.colors32 = cl; f.sharedMesh = me; OwnMesh.On(f.gameObject, me); } /* plain boxes: first paint colour, not the second */
        foreach (var g in modVis) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; foreach (var g in modVis) OwnMesh.Adopt(g.transform); foreach (var g in modVis) if (g.name == "kits" || g.name == "gaiola" || g.name == "intercooler") Town.Merge(g.transform, 0);
    }
    /// The blower comes through the bonnet: rubber collar round the hole and an air scoop with three red flaps. Fixed to the lid, so it opens with it.
    void BonnetScoop()
    {
        if (!body.lid) return; float z = bay.localPosition.z; var g = Kit.Node(body.lid, new Vector3(0, PartDB.HoodAt(def, z) + .03f, z) - body.lid.localPosition, "scoop"); var t = g.transform; float tilt = Mathf.Atan2(def.prof[1] - def.prof[0], def.len / 2 - def.prof[5]) * Mathf.Rad2Deg; t.localEulerAngles = new Vector3(tilt, 0, 0);
        var rub = Kit.Mat(Kit.Hex("17171a"), .3f); var chrome = Kit.Mat(Kit.Hex("e2e6ea"), .92f, 1, null, 0); var red = Kit.Mat(Kit.Hex("e0303a"), .6f, .2f); Kit.Box(t, new Vector3(0, -.005f, 0), new Vector3(.27f, .05f, .40f), rub, false); Kit.Box(t, new Vector3(0, .03f, 0), new Vector3(.23f, .03f, .35f), chrome, false);
        var b = new MB(); Vector3[] q = { new Vector3(0, .045f, -.16f), new Vector3(0, .10f, -.15f), new Vector3(0, .155f, -.04f), new Vector3(0, .165f, .14f), new Vector3(0, .045f, .17f) }; float W = .105f; for (int i = 0; i < 4; i++) { if (i == 3) continue; Vector3 l = Vector3.left * W, r = Vector3.right * W; b.Quad(q[i] + l, q[i] + r, q[i + 1] + r, q[i + 1] + l, Vector3.Cross(q[i + 1] - q[i], Vector3.right) * -1); }
        foreach (float s in new[] { -1f, 1f }) { var o = Vector3.right * s * W; for (int i = 1; i < 4; i++) b.Tri(q[0] + o, q[i] + o, q[i + 1] + o, Vector3.right * s); } Kit.MeshObj(t, b.Mesh(), body.paint, Vector3.zero); Kit.Box(t, new Vector3(0, .105f, .140f), new Vector3(W * 2 - .012f, .11f, .02f), rub, false, new Vector3(8, 0, 0));
        for (int i = -1; i < 2; i++) Kit.Cyl(t, new Vector3(i * .064f, .105f, .152f), .028f, .006f, red, new Vector3(98, 0, 0), false, 14); Kit.Box(t, new Vector3(0, .105f, .158f), new Vector3(W * 2 - .02f, .008f, .006f), chrome, false, new Vector3(8, 0, 0)); modVis.Add(g);
    }
    /// Turns the engine frame upright again (engines laid on their side behind the axle).
    Quaternion BayUpright { get { return bay ? Quaternion.Euler(0, 0, -bay.localEulerAngles.z) : Quaternion.identity; } }
    /// Behind the rear axle there is no room in front of the pulley: the turbo sits beside the engine, behind the wheel, the intercooler on the other side.
    void RearTurbo(Transform kit, EngineSpec e, bool ic, Vector3 thr, System.Action<Transform, float, Vector3[]> Hose)
    {
        var u = Kit.Node(kit, Vector3.zero, "upright").transform; u.localRotation = BayUpright; bool lay = e.arch == "I"; thr = Quaternion.Inverse(u.localRotation) * thr; var clay = Kit.Mat(Kit.Hex("d8c8a4"), .1f); var T = lay ? new Vector3(.40f, .19f, .02f) : def.id == "fusca" ? new Vector3(.43f, .24f, .19f) : new Vector3(.49f, .26f, .02f);
        Extra("turbo", u, T, null, null, .9f); Extra("cone", u, T + new Vector3(0, 0, .10f), null, null, .8f); Kit.Pipe(u, new[] { new Vector3(.18f, .04f, -.10f), new Vector3(.34f, .06f, -.14f), T + new Vector3(0, -.05f, -.13f), T + new Vector3(0, 0, -.10f) }, .026f, clay, 12);
        Vector3 o = T + new Vector3(-.07f, .06f, .04f); if (lay)
        {
            var over = new[] { new Vector3(.18f, .50f, -.18f), new Vector3(-.12f, .50f, -.18f), new Vector3(-.46f, .34f, -.06f), thr }; if (ic) { Hose(u, .026f, new[] { o, new Vector3(.34f, .36f, .17f), new Vector3(.32f, .44f, .17f) }); Hose(u, .026f, new[] { new Vector3(.32f, .44f, -.17f), over[0], over[1], over[2], over[3] }); } else Hose(u, .026f, new[] { o, new Vector3(.30f, .40f, -.08f), over[0], over[1], over[2], over[3] }); Extra("bov", u, over[1] + new Vector3(0, .02f, 0), null, null, .8f); return;
        }
        var back = new[] { new Vector3(.27f, .33f, -.24f), new Vector3(-.27f, .33f, -.24f) }; var last = new[] { new Vector3(-.42f, .37f, .20f), new Vector3(-.20f, thr.y + .01f, thr.z), thr }; if (ic) { Hose(u, .026f, new[] { o, back[0], back[1], new Vector3(-.50f, .27f, -.17f) }); Hose(u, .026f, new[] { new Vector3(-.50f, .27f, .17f), last[0], last[1], last[2] }); } else Hose(u, .026f, new[] { o, back[0], back[1], new Vector3(-.46f, .32f, -.10f), last[0], last[1], last[2] }); Extra("bov", u, new Vector3(-.22f, thr.y + .02f, thr.z), null, null, .8f);
    }
    float dropped; Motor modMotor; /// Cosmetic of a group fitted? (see CarLooks)
    bool Looks(string group) { return looks.ContainsKey(group); }
}

/// An upgrade kit in its crate. Carry it to a car and hold E.
public class ModItem : Carryable
{
    public string mod; public float done; public static ModItem Make(string id, Vector3 pos)
    {
        var d = Car.ModOf(id); var g = new GameObject("mod_" + id); g.transform.position = pos; var m = g.AddComponent<ModItem>(); m.mod = id; var c = Kit.Mat(Kit.Hex("2b1a3a"), .5f); Kit.Box(g.transform, new Vector3(0, .13f, 0), new Vector3(.46f, .26f, .32f), c, false); Kit.Box(g.transform, new Vector3(0, .13f, 0), new Vector3(.47f, .05f, .33f), Kit.Mat(Kit.Hex("c8352e"), .6f), false); Kit.Text(g.transform, new Vector3(0, .20f, -.163f), d.name.ToUpper(), .034f, Kit.Hex("ffe27a")); Kit.Text(g.transform, new Vector3(0, .07f, -.163f), "PREPARAÇÃO AKEMI", .02f, Color.white); m.MakePhysical(8); return m;
    }
    public override string Title { get { return Car.ModOf(mod).name; } }
}
