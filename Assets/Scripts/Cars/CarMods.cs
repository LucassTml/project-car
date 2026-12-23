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
        new ModDef { id = "aerofolio", name = "Aerofólio", what = "Segura a traseira em alta velocidade. E o estilo, claro.", icon = "flight", price = 540, grip = .02f } };
    public static ModDef ModOf(string id) { return Mods.FirstOrDefault(m => m.id == id); }
    /// null = can be fitted, otherwise the reason.
    public string ModBlocked(string id) { var m = ModOf(id); if (m == null) return "Isso não vai em carro nenhum."; if (Mod(id)) return "O " + def.name + " já tem isso."; if (Moto && !m.moto) return "Esse kit não cabe em moto."; if (m.need != null && !Mod(m.need)) return "Antes precisa do " + ModOf(m.need).name.ToLower() + "."; if ((m.power > 0) && !motor) return "Sem motor não dá para instalar isso."; return null; }
    public void AddMod(string id, bool tell = true) { if (!mods.Add(id)) return; modsDirty = true; if (tell) { Sfx.At("clunk", transform.position); Game.I.Say(ModOf(id).name + " instalado no " + def.name + "!", UI.Green); } StoryBus.Fire("mod:" + id); }
    public void RemoveMod(string id) { if (mods.Remove(id)) modsDirty = true; }
    bool modsDirty = true; int modsSeen = -1; float modPower = 1, modGrip = 1, modBrake = 1, modMass = 1, boost, thrWas; public float nitro = 5; public bool nitroOn; readonly List<GameObject> modVis = new List<GameObject>(); AudioSource turboSnd; float lowered;
    public float Boost { get { return boost; } } public float SpringK { get { return Mod("suspensao") ? 1.3f : 1; } } public float ModGrip { get { return modGrip; } } public float ModBrake { get { return modBrake; } } public float TargetMass { get { return def.mass * modMass; } }
    public float CvNow { get { var s = PartDB.Engines[def.engine]; return s.hp * (1 + Mods.Where(m => Mod(m.id)).Sum(m => m.power)); } }
    void ModTick(float dt)
    {
        if (modsDirty || modsSeen != mods.Count) { modsDirty = false; modsSeen = mods.Count; modPower = 1; modGrip = 1; modBrake = 1; foreach (var m in Mods) if (Mod(m.id)) { if (m.id != "turbo") modPower += m.power; modGrip += m.grip; modBrake += m.brake; } modMass = Mod("leve") ? .88f : 1; lowered = Mod("suspensao") ? .035f : 0; ModLook(); if (!Moto) rb.mass = TargetMass; for (int i = 0; i < 4; i++) { var sp = wc[i].suspensionSpring; sp.spring = def.mass * 27 * SpringK; sp.targetPosition = .5f + lowered / .2f; wc[i].suspensionSpring = sp; } }
        bool run = motor && motor.running; float want = Mod("turbo") && run ? Mathf.InverseLerp(1900, 3600, motor.rpm) * Mathf.Clamp01(throttle * 1.4f) : 0; boost = Mathf.MoveTowards(boost, want, dt * (want > boost ? 1.5f : 5));
        if (Mod("turbo")) { if (!turboSnd) { turboSnd = Sfx.Loop("steam", transform, new Vector3(0, .6f, def.rear ? -1 : 1), 0, 25); } turboSnd.volume = boost * .16f * Settings.SfxVol; turboSnd.pitch = .7f + boost * .9f; if (thrWas > .6f && throttle < .2f && boost > .45f) Sfx.At("throw", transform.position, .9f, 1.5f); if (Mathf.Abs(throttle - thrWas) > .01f) thrWas = Mathf.MoveTowards(thrWas, throttle, dt * 6); if (boost > .5f && motor && driver) { float cost = Mod("intercooler") ? .25f : 1; motor.temp += dt * .55f * boost * cost; foreach (var id in new[] { "headgasket", "rodbearing", "piston2" }) if (motor[id] != null) motor[id].Hurt(dt * .00012f * cost * boost); } }
        nitroOn = Mod("nitro") && run && driver && nitro > 0 && throttle > .3f && gear > 0 && In.GetKey(KeyCode.LeftShift); nitro = Mathf.Clamp(nitro + (nitroOn ? -dt : dt * .05f), 0, 5); if (nitroOn) driver.Shake(.05f);
    }
    /// Multiplies the engine's torque.
    public float PowerMul { get { return modPower * (1 + (Mod("turbo") ? .45f * boost : 0)) * (nitroOn ? 1.55f : 1); } }
    void ModLook()
    {
        foreach (var g in modVis) if (g) Destroy(g); modVis.Clear(); var chrome = Kit.Mat(Kit.Hex("d5dae2"), .9f, 1, null, 0); var alu = Kit.Mat(Kit.Hex("aab0b8"), .6f, .8f); if (Moto) return; float z = def.rear ? -1 : 1;
        if (Mod("turbo") && bay) { var g = Kit.Node(bay, new Vector3(.20f, .20f, .10f), "turbo"); Kit.Torus(g.transform, Vector3.zero, .055f, .028f, alu, new Vector3(0, 0, 90)); Kit.Cyl(g.transform, new Vector3(-.05f, 0, 0), .045f, .05f, Kit.Mat(Kit.Hex("5a4a42"), .4f, .7f), new Vector3(0, 0, 90)); Kit.Pipe(g.transform, new[] { new Vector3(.02f, .05f, 0), new Vector3(.04f, .16f, .05f), new Vector3(-.05f, .22f, .12f), new Vector3(-.16f, .20f, .10f) }, .022f, chrome, 12); modVis.Add(g); }
        if (Mod("intercooler")) { var g = Kit.Node(transform, new Vector3(0, .36f, def.len / 2 - .06f), "intercooler"); Kit.Box(g.transform, Vector3.zero, new Vector3(.62f, .16f, .05f), alu, false); for (int i = 0; i < 7; i++) Kit.Box(g.transform, new Vector3(0, -.06f + i * .02f, .026f), new Vector3(.60f, .006f, .004f), Kit.Mat(Kit.Hex("5e646c"), .4f, .6f), false); modVis.Add(g); }
        if (Mod("escape")) { var g = Kit.Node(transform, new Vector3(.42f, .24f, -def.len / 2 - .02f), "ponteira"); foreach (float x in new[] { -.05f, .05f }) { Kit.Cyl(g.transform, new Vector3(x, 0, 0), .040f, .18f, chrome, new Vector3(90, 0, 0)); Kit.Cyl(g.transform, new Vector3(x, 0, -.0905f), .034f, .004f, Kit.Mat(Kit.Hex("0c0c0e"), .1f), new Vector3(90, 0, 0)); } modVis.Add(g); }
        if (Mod("aerofolio")) { float top = def.prof[2] + .10f; var g = Kit.Node(transform, new Vector3(0, top, -def.len / 2 + .20f), "aerofolio"); var bk = Kit.Mat(Kit.Hex("17171b"), .75f); foreach (float s in new[] { -1f, 1f }) { Kit.Box(g.transform, new Vector3(s * .42f, .07f, 0), new Vector3(.03f, .18f, .10f), bk, false); Kit.Box(g.transform, new Vector3(s * (def.wid / 2 - .10f), .17f, 0), new Vector3(.018f, .11f, .24f), body.paint, false); } Kit.Box(g.transform, new Vector3(0, .165f, 0), new Vector3(def.wid - .20f, .022f, .20f), bk, false, new Vector3(-7, 0, 0)); modVis.Add(g); }
        if (Mod("nitro")) { var g = Kit.Node(transform, new Vector3(.36f, .62f, -def.len / 2 + .75f), "nitro"); Kit.Cyl(g.transform, Vector3.zero, .085f, .42f, Kit.Mat(Kit.Hex("2a6ad8"), .7f, .3f), new Vector3(90, 0, 0)); modVis.Add(g); }
    }
}

/// An upgrade kit in its crate. Carry it to a car and hold E.
public class ModItem : Carryable
{
    public string mod; public float done; public static ModItem Make(string id, Vector3 pos)
    {
        var d = Car.ModOf(id); var g = new GameObject("mod_" + id); g.transform.position = pos; var m = g.AddComponent<ModItem>(); m.mod = id; var c = Kit.Mat(Kit.Hex("2b1a3a"), .5f); Kit.Box(g.transform, new Vector3(0, .13f, 0), new Vector3(.46f, .26f, .32f), c, false); Kit.Box(g.transform, new Vector3(0, .13f, 0), new Vector3(.47f, .05f, .33f), Kit.Mat(Kit.Hex("ff7fb5"), .6f), false); Kit.Text(g.transform, new Vector3(0, .20f, -.163f), d.name.ToUpper(), .034f, Kit.Hex("ffe27a")); Kit.Text(g.transform, new Vector3(0, .07f, -.163f), "PREPARAÇÃO AKEMI", .02f, Color.white); m.MakePhysical(8); return m;
    }
    public override string Title { get { return Car.ModOf(mod).name; } }
}
