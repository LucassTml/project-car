using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The engine: slots + fluids + adjustments + simulation. Every failure here comes from something the player did or forgot.
public partial class Motor : Assembly
{
    public EngineSpec spec; public Car car; public Transform stand;
    // fluids and adjustments
    public float oil, oilDirt, coolant, coolMix = 1; public string oilType = ""; public int camTeeth; public float ign, mix, beltTen; public int[] wires;
    // live state
    public float rpm, temp = 28, oilP, power; public bool running, seized, onFire; public float fire; public float knockLevel, missLevel, smokeBlue, smokeWhite, smokeBlack, leak;
    public float[] comp, spark; public float fuelOK, eff; float evalT, catchT, vib, puddleT, bfT; public float lastBoom = -99; public string deathCause = "";
    AudioSource aIdle, aKnock, aCrank, aFire, aBelt; ParticleSystem steam, flames;
    float fanAngle; readonly List<Transform> spinning = new List<Transform>();

    public static Motor Create(EngineSpec s, Transform parent, Vector3 pos)
    {
        var g = Kit.Node(parent, pos, "motor_" + s.id); var m = g.AddComponent<Motor>(); m.spec = s; m.AddSlots(s.slots); m.wires = new int[s.n]; m.comp = new float[s.n]; m.spark = new float[s.n]; m.camTeeth = Random.Range(0, 2) == 0 ? -Random.Range(2, 6) : Random.Range(2, 6); m.ign = Random.Range(0, 2) == 0 ? 0 : 26; m.mix = Random.Range(.3f, 1f); m.beltTen = .1f; if (s.arch == "S") { m.ign = s.ign; m.beltTen = .5f; m.camTeeth = Random.Range(0, 3) - 1; for (int i = 0; i < s.n; i++) m.wires[i] = s.firing[i]; } OilPlug.On(m); Dipstick.On(m); return m;
    }
    /// Factory-correct settings and fluids.
    public void Tune() { camTeeth = 0; ign = spec.ign; mix = spec.mix; beltTen = .5f; for (int i = 0; i < spec.n; i++) wires[i] = spec.firing[i]; oil = spec.oilCap; oilType = spec.oil; coolant = spec.coolCap; coolMix = 1; oilDirt = .15f; }
    public override bool Reachable { get { return car ? car.BayOpen : true; } }
    public override string Label(Slot s) { if (s.def.fam == "head" && spec.arch == "B") return "Cabeçote (lado " + (s.def.id == "headR" ? "1-2" : "3-4") + ")"; return base.Label(s); }
    public bool Small { get { return spec.arch == "S"; } }
    /// Present, or this engine simply has no such part.
    bool H(string id) { var s = this[id]; return s == null || s.part; }
    float Lo(string id) { var s = this[id]; return s == null ? 0 : s.Loose; } float Cd(string id) { var s = this[id]; return s == null ? 1 : s.Cond; } void Hu(string id, float v) { var s = this[id]; if (s != null) s.Hurt(v); }
    string Drive { get { return spec.cam == "belt" ? "timingbelt" : "timingchain"; } }

    protected override void OnChanged(Slot s, bool added)
    {
        string f = s.def.fam;
        if (added && s.torque == 0) { if (f == "timingbelt" || f == "timingchain") camTeeth = Random.Range(0, 2) == 0 ? -Random.Range(1, 5) : Random.Range(1, 5); if (f == "distributor") ign = Mathf.Round(spec.ign + (Random.value < .5f ? -1 : 1) * Random.Range(7, 14)); if (f == "vbelt") beltTen = .1f; if (f == "carb") mix = Mathf.Round(Random.Range(0, 3f) * 4) / 4; if (f == "wires") for (int i = 0; i < wires.Length; i++) wires[i] = 0; }
        if (!added && oil > .1f && (f == "oilpan" || f == "oilfilter")) { Game.I.Say("Glub, glub... o óleo agora mora no chão.", Kit.Hex("ffc27a")); Puddle(Kit.Hex("1a120a"), 1.3f); oil = f == "oilpan" ? 0 : oil * .6f; Sfx.At("splash", transform.position, .6f); }
        if (!added && coolant > .2f && (f == "waterpump" || f == "thermostat" || f == "head")) { Game.I.Say("Água do radiador para todo lado. Que beleza.", Kit.Hex("ffc27a")); Puddle(Kit.Hex("8f3a63"), 1.2f); coolant = 0; }
        if (!added && f == "block") running = false; evalT = 0;
    }

    // ---------------- adjustments (screwdriver)
    public override string AdjustText(Slot s)
    {
        switch (s.def.fam)
        {
            case "timingbelt": case "timingchain": return "[E] abrir a regulagem    marca: <b>" + (camTeeth == 0 ? "no ponto" : Mathf.Abs(camTeeth) + (Mathf.Abs(camTeeth) == 1 ? " dente " : " dentes ") + (camTeeth > 0 ? "adiantada" : "atrasada")) + "</b>";
            case "distributor": return "[E] abrir a regulagem    pistola de ponto: <b>" + ign.ToString("F1") + "° APMS</b>";
            case "carb": return "[E] abrir a regulagem    <b>" + mix.ToString("F2") + " voltas abertas</b>";
            case "vbelt": return "[E] abrir a regulagem    <b>" + (beltTen < .2f ? "caindo de frouxa" : beltTen < .38f ? "frouxa" : beltTen < .65f ? "firme, cede um pouquinho" : beltTen < .85f ? "esticada demais" : "corda de violão") + "</b>";
            case "wires": return "[E] ligar os cabos um por um";
            case "oilpan": return (plugOut ? "[E] recolocar o bujão    óleo: " : "[E] soltar o bujão    óleo: ") + (oil < .1f ? "vazio" : oil.ToString("F1") + " L, " + (oilDirt > .6f ? "uma borra preta" : oilDirt > .3f ? "escuro" : "cor de mel"));
        }
        return null;
    }
    public override void Adjust(Slot s, int dir)
    {
        string f = s.def.fam; if (dir == 0) { if (AdjustPanel.Has(f)) Game.I.Open(TunePanel.For(this, s)); else if (f == "wires") Game.I.Open(new WirePanel(this)); else if (f == "oilpan" && plug) { if (plugOut) { if (oil <= .05f) plug.Shut(); } else if (!plug.Near) Game.I.Say("O bujão fica embaixo. Suba o carro no elevador."); else plug.Open(); } return; }
        if (f == "timingbelt" || f == "timingchain") { if (spec.arch == "B" && Has("crankpulley")) { Game.I.Say("As engrenagens estão escondidas atrás da polia do virabrequim."); return; } camTeeth = Mathf.Clamp(camTeeth + dir, -9, 9); Sfx.At("clunk", transform.position, .4f, 1.6f); }
        else if (f == "distributor") { if (s.torque > s.def.nm * .5f) { Game.I.Say("A trava está apertada, o corpo não gira. Afrouxe um pouco."); return; } ign = Mathf.Clamp(ign + dir * .5f, -10, 45); Sfx.Play("tick", .4f); }
        else if (f == "carb") { mix = Mathf.Clamp(mix + dir * .25f, 0, 7); Sfx.Play("tick", .5f); }
        else if (f == "vbelt") { beltTen = Mathf.Clamp01(beltTen + dir * .05f); Sfx.Play("tick", .5f); }
    }

    // ---------------- evaluation
    float K(string id) { var s = this[id]; return s == null ? 1 : s.part ? Mathf.Clamp01(s.Cond * 1.6f) : 0; }
    float KL(string id) { var s = this[id]; return s == null ? 1 : K(id) * (1 - .75f * s.Loose); }
    Slot HeadOf(int i) { return spec.arch == "B" ? this[i < 2 ? "headR" : "headL"] : this["head"]; }
    /// What reaches the ignition: the battery through its (tight?) clamps, or the alternator while it charges. A running engine survives without a battery only as long as the alternator does.
    public float Volts { get { if (!car) return 0; var b = car["battery"]; float v = b == null ? car.charge : b.part ? car.charge * (1 - .55f * b.Loose) : 0; if (!running && rpm > 220 && b != null && b.part && Charging > .15f) v = Mathf.Max(v, .3f); /* rolling in gear: the alternator is turned by the wheels */ if (running && Charging > .5f) v = Mathf.Max(v, .45f); return v; } }
    /// 0..1 how well the alternator charges right now.
    public float Charging { get { if (this["alternator"] == null) return Small ? 1 : 0; return Has("alternator") && belt > .25f && this["alternator"].Tight ? K("alternator") * belt * Mathf.Clamp01(rpm / 1100) : 0; } }
    /// 0 = healthy .. 1 = finished, for one part. Below 45 % condition a part starts to misbehave in its own way.
    public float Flaw(string id) { var q = this[id] ?? (car ? car[id] : null); return q == null || !q.part ? 0 : Mathf.Clamp01((.45f - q.part.cond) / .42f); }
    /// Fuel waiting in the carburettor: the engine lives on it for a few seconds when the pump, the hose or the tank gives up.
    public float bowl, ageT;
    public float FirePower { get { float a = 0; for (int i = 0; i < spec.n; i++) a += comp[i] * spark[i]; return a / spec.n; } }

    void Evaluate()
    {
        int n = spec.n; bool electric = car && car.ignitionOn && Volts > .12f; float cam = Mathf.Abs(camTeeth); float camF = !Has(Drive) || !Has("camshaft") || (this["campulley"] != null && !Has("campulley")) ? 0 : cam == 0 ? 1 : cam < 1.5f ? .72f : cam < 2.5f ? .4f : .1f;
        if (this["pushrods"] != null && !Has("pushrods")) camF = 0;
        float rev = rpm / spec.redline, dist = spec.efi ? K("coilpack") * (car ? car.K("ecu") : 0) * K("sensor") : K("distributor") * (car ? car.K("coil") : 0);
        // tired electrics have moods: a coil gives up when hot, a distributor at high revs, cracked wires in the rain, a loose battery clamp on bumps
        dist *= 1 - Mathf.Clamp01(Flaw("coil") * Mathf.Clamp01((temp - 72) / 14) * 1.15f); dist *= 1 - Flaw(spec.efi ? "coilpack" : "distributor") * Mathf.Clamp01((rev - .5f) * 2.4f) * .8f; float leakV = Flaw("wires") * (Weather.Wet > .3f ? 1 : .3f); if (car && car["battery"] != null && car["battery"].Loose > .5f && Mathf.Abs(car.speed) > 3 && Random.value < .06f) dist *= .1f;
        for (int i = 0; i < n; i++)
        {
            var hd = HeadOf(i); var p = this["piston" + (i + 1)]; var pl = this["plug" + (i + 1)]; float c = 0;
            if (p.part && H("crank") && hd.part)
            {
                c = Mathf.Clamp01(p.Cond * 1.7f) * Mathf.Clamp01(hd.Cond * 1.7f) * camF * (1 - .5f * hd.Loose);
                if (this["headgasket"] != null) c *= !Has("headgasket") ? .22f : (.35f + .65f * K("headgasket")) * (this["headgasket"].RightTag ? 1 : .8f);
                c *= pl.part ? 1 - .5f * pl.Loose : .02f;
            }
            if (spec.arch == "B" && (!Has("headR") || !Has("headL"))) c *= .35f; // one side of a boxer open: the crankcase breathes out there, it never really fires
            comp[i] = c;
            float sp = electric && pl.part && H("wires") ? dist * K("plug" + (i + 1)) * Mathf.Clamp01(K("wires") * 1.2f) : 0; bool right = false; for (int k = 0; k < n; k++) if (spec.firing[k] == i + 1) right = wires[k] == i + 1;
            if (!right) sp = 0; if (leakV > 0 && Random.value < leakV * .55f) sp *= .15f; if (pl.part && !pl.RightTag && pl.part.def.tag == "cold") sp *= .75f; spark[i] = sp;
        }
        // fuel
        float f = car ? car.K("fueltank") * (1 - .5f * car["fueltank"].Loose) * (car.fuel > .05f ? 1 : 0) * car.KL("fuelline") : 0;
        float pumpFlaw = Flaw("fuelpump"); // a weak pump keeps up while cruising and starves the engine at full load
        f *= spec.efi ? (car ? car.K("fuelpump") : 0) * K("injectors") * K("throttle") * (electric ? 1 : 0) : K("fuelpump"); if (spec.efi) { bowl = f; } else { float use = running ? .03f + rev * (.05f + .24f * (car ? Mathf.Abs(car.throttle) : 0)) : rpm > 60 ? .012f : 0; float feed = rpm > 60 ? f * .36f * (1 - .72f * pumpFlaw) : 0; bowl = Mathf.Clamp01(bowl + (feed - use) * .2f); if (!Has("carb")) bowl = 0; f = K("carb") * Mathf.Clamp01(bowl * 5); if (Flaw("carb") > 0 && car && car.throttle < .12f) f *= 1 - Flaw("carb") * (.45f + .4f * Mathf.Sin(Time.time * 2.1f)); } if (!H("intake")) f = 0; fuelOK = f;
        // mixture quality
        float ae; float want = spec.mix; float dm = spec.efi ? 0 : mix - want; string jets = spec.efi ? null : (Has("carb") ? this["carb"].part.def.tag : "gasolina"); string tank = car ? car.fuelType : spec.fuel;
        if (!spec.efi) { if (tank == "etanol" && jets == "gasolina") dm -= 1.6f; if (tank == "gasolina" && jets == "etanol") dm += 1.6f; }
        else if (tank == "etanol") dm -= 1.2f; // no flex-fuel in these ECUs
        if (H("intake")) dm -= Mathf.Max(Lo("intake"), Flaw("intake") * .8f) * 1.2f; if (!Has("airfilter")) dm -= .3f; else dm += (1 - K("airfilter")) * 1.6f;
        lean = Mathf.Max(0, -dm); rich = Mathf.Max(0, dm); ae = Mathf.Exp(-dm * dm * .22f);
        float di = spec.efi ? 0 : ign - spec.ign; float ie = Mathf.Exp(-di * di / 180); if (di < -14 || di > 18) ie *= .4f; adv = di;
        eff = ae * ie * (Has("exmanifold") ? 1 : .93f) * (.6f + .4f * (car ? car.K("exhaust") : 1)); float q = 1; if (Has("carb")) q *= this["carb"].part.def.quality; if (Has("camshaft")) q *= .5f + .5f * this["camshaft"].part.def.quality; if (Has("exmanifold")) q *= .8f + .2f * this["exmanifold"].part.def.quality; if (car && car.Has("exhaust")) q *= .8f + .2f * car["exhaust"].part.def.quality; tuneQ = Mathf.Clamp(q, .6f, 1.7f);
        // detonation: too much advance, lean, wrong fuel for a high-compression ethanol engine, hot plugs
        det = Mathf.Clamp01(Mathf.Max(0, di - 5) * .06f + Mathf.Max(0, lean - .8f) * .3f + (spec.fuel == "etanol" && tank == "gasolina" ? .45f : 0) + (Has("plug1") && !this["plug1"].RightTag && this["plug1"].part.def.tag == "hot" ? .3f : 0) + Mathf.Max(0, temp - 108) * .03f);
        belt = this["vbelt"] == null ? 1 : Has("vbelt") && Has("crankpulley") ? Mathf.Clamp01((beltTen - .08f) * 3.4f) * K("vbelt") : 0;
    }
    float lean, rich, adv, det, belt, tuneQ = 1; public float Belt { get { return belt; } }
    public float Det { get { return det; } } /// Everything that turns with the crank (kg m2), as Step uses it.
    public float Inertia { get { return Small ? .012f + spec.disp * .05f : .06f + (Has("flywheel") ? .13f : 0) + spec.disp * .02f; } } public float Lean { get { return lean; } } public float Rich { get { return rich; } } public string Dbg { get { return "rpm " + rpm.ToString("F0") + " catch " + catchT.ToString("F2") + " fire " + FirePower.ToString("F2") + " fuel " + fuelOK.ToString("F2") + " eff " + eff.ToString("F2") + " volts " + Volts.ToString("F2") + " charging " + Charging.ToString("F2") + " bowl " + bowl.ToString("F2"); } }
    public bool AirCooled { get { return !spec.water; } }

    // ---------------- simulation, called by the car at fixed step
    /// Returns torque at the crank (Nm) the car can use. clutchTorque is what the drivetrain takes.
    public void Step(float dt, float throttle, bool starter, float clutchTorque)
    {
        evalT -= dt; if (evalT <= 0) { Evaluate(); evalT = .2f; }
        if (starter && !wasStart) stuck = Random.value < Flaw("starter") * .75f; wasStart = starter; // a dying starter sometimes only clicks; try again and it turns
        bool rotates = H("crank") && Has("block") && !seized; float w = rpm * Mathf.PI / 30, inertia = Inertia, tq = 0; bool cranking = false;
        // starter motor
        if (starter)
        {
            bool turn = Has("starter") && this["starter"].Tight && !stuck && H("flywheel") && H("gearbox") && Volts > .1f && this["starter"].Cond > .1f;
            if (turn && rotates && !Kicks(dt)) { float target = 250 * Mathf.Clamp01(Volts * 2.1f) * (.45f + .55f * K("starter")) * (1 - .35f * Mathf.Clamp01((15 - temp) / 40)); if (rpm < target) { tq += (target - rpm) * Mathf.Min(.9f, inertia * 4); cranking = true; } car.charge = Mathf.Max(0, car.charge - dt * .006f); this["starter"].Hurt(dt * .00022f); }
            else if (clickT <= 0) { Sfx.At(Volts > .1f && !seized ? "start_click" : "clunk", transform.position, Volts < .03f ? 0 : .7f, seized ? .6f : 1); clickT = Volts < .25f ? .16f : .5f; if (seized) Game.I.Say("CLAQUE. Não gira nem um pouquinho."); }
        }
        clickT -= dt; Cranking(cranking, dt);
        // valves meet pistons
        if (rotates && rpm > 90 && Mathf.Abs(camTeeth) >= 3 && Has(Drive) && Has("camshaft") && (Has("piston1"))) { foreach (var h in slots.Where(s => s.def.fam == "head" && s.part && s.part.cond > .05f)) { h.part.cond = .04f; h.part.Refresh(); Sfx.At("snap", transform.position); Sfx.At("clunk", transform.position); Death("TLEC-TLEC-TLEC... Era metal encontrando metal em cada subida. Adeus, compressão.", "válvulas bateram nos pistões: comando " + Mathf.Abs(camTeeth) + " dentes fora do ponto"); } running = false; }
        float fp = FirePower, need = .30f; float cold = car && car.fuelType == "etanol" && temp < 35 ? .5f : 1; // ethanol hates cold starts
        // pushed or rolling in gear with the key on, an engine starts without any starter
        bool dragged = !cranking && car && car.ignitionOn && !running && clutchTorque < 1.5f && rpm > 230; /* only the wheels can still turn a dead engine this fast */
        if (!running && (cranking && rpm > 110 || dragged))
        {
            if (fp * fuelOK * eff > need * .75f) { catchT += dt * cold * fp * fuelOK * (throttle > .15f && !spec.efi ? 1.6f : 1); if (catchT > (dragged ? .35f : 1.1f)) { running = true; catchT = 0; Caught(); } }
            // crossed wires / silly timing: backfire
            bool crossed = Has("wires") && wires.Any(x => x > 0) && spark.Any(x => x <= 0) && fuelOK > .2f; bfT -= dt; if ((crossed || Mathf.Abs(adv) > 13 && fp > .2f) && bfT <= 0) { bfT = Random.Range(.5f, 1.6f); Backfire(); }
        }
        else if (!cranking && !dragged) catchT = rpm > 200 ? Mathf.Max(0, catchT - dt * .3f) : 0;
        if (running && (fp * fuelOK * eff < need * .55f || !car || !car.ignitionOn)) { running = false; if (car && car.ignitionOn) { Game.I.Say("O motor tosse e morre."); if (car.driver) Voice.React("hana", "stall"); } }
        missLevel = Mathf.Clamp01(1 - fp * 1.15f); knockLevel = 0;
        if (running)
        {
            float x = rpm / spec.redline; float curve = Mathf.Clamp01(.55f + 1.1f * x - .85f * x * x); float idleT = Mathf.Clamp01((900 - rpm) / 500f) * .35f; float rough = Rough; float th = Mathf.Clamp01(throttle + idleT + (rough > .1f && rpm < 1500 ? rough * .07f * Mathf.Sin(Time.time * 2.6f) : 0) + (rpm < 880 ? .07f : .03f)); if (rpm > spec.redline * 1.04f) th = 0;
            float cut = missLevel > .15f && Random.value < missLevel * .3f ? .2f : 1; power = fp * Mathf.Clamp01(fuelOK * 1.3f) * eff * tuneQ; tq += spec.torque * curve * th * power * cut * (car ? car.PowerMul : 1) * (temp > 118 ? .7f : 1); if (cut < 1) bfT -= dt;
        }
        // friction rises without bearings/oil
        float fr = spec.disp * (3.2f + rpm * .0016f) * (running ? 1 : 1.3f); if (!H("mainbearing")) fr *= 2.2f; if (!H("rodbearing")) fr *= 1.6f; if (oilP < .3f && rpm > 500) fr *= 1.25f; tq -= rpm > 5 ? fr : 0; tq -= clutchTorque;
        if (rotates) { w = rpm * Mathf.PI / 30 + tq / inertia * dt; rpm = Mathf.Max(0, w * 30 / Mathf.PI); } else rpm = 0; if (running && rpm < 330) { running = false; Game.I.Say("Morreu."); if (car && car.driver) Voice.React("hana", "stall"); }
        Fluids(dt); Wear(dt, throttle); Fire(dt); Sounds(dt, throttle);
        foreach (var t in spinning) if (t) t.Rotate(0, 0, rpm * 6 * dt, Space.Self);
    }
    float clickT; bool stuck, wasStart;
    /// Revs on the scale of a car engine, so that wear and heat of a screaming little bike stay sane.
    float Rn { get { return Small ? rpm * 6000 / spec.redline : rpm; } }

    void Fluids(float dt)
    {
        // oil
        float seal = 0; foreach (var id in new[] { "oilpan", "oilfilter", "valvecover", "valvecoverL", "valvecoverR", "oilpump", "oilcooler" }) { var s = this[id]; if (s == null || (id == "oilpump")) continue; float r = !s.part ? (id == "oilpan" ? 3 : .25f) : s.Loose * .05f + (s.Cond < .3f ? .01f : 0); if (id != "oilpan" && !running) r = 0; seal += r; }
        leak = seal; if (oil > 0 && seal > 0) { oil = Mathf.Max(0, oil - seal * dt * .6f); puddleT -= dt * Mathf.Min(1, seal * 14); if (puddleT <= 0) { puddleT = 1.2f; Puddle(Kit.Hex("1a120a"), Random.Range(.12f, .35f)); } }
        float lvl = Mathf.Clamp01(oil / (spec.oilCap * .55f)); float visc = 1; if (oilType != spec.oil && oilType != "") visc = spec.oil == "5W30" ? .85f : oilType == "5W30" ? .62f : .88f; float bear = (H("mainbearing") ? .4f + .6f * K("mainbearing") : .15f) * (H("rodbearing") ? .5f + .5f * K("rodbearing") : .3f);
        float target = H("oilpump") && (this["oilfilter"] == null || Has("oilfilter")) ? K("oilpump") * (1 - .6f * Lo("oilpump")) * lvl * lvl * visc * bear * (1 - oilDirt * .3f) * Mathf.Clamp01(rpm / 1400) * 5 * (temp > 110 ? .7f : 1) : 0; oilP = Mathf.Lerp(oilP, target, dt * 3);
        if (running) oilDirt = Mathf.Min(1, oilDirt + dt * .00007f * (temp > 108 ? 4 : 1) * (Has("airfilter") ? 1 : 3));
        // coolant
        if (spec.water)
        {
            float cl = 0; foreach (var id in new[] { "waterpump", "thermostat", "head" }) { var s = this[id]; cl += !s.part ? .6f : s.Loose * .03f + (s.Cond < .25f ? .008f : 0); } if (!Has("headgasket")) cl += .08f; if (car) foreach (var id in new[] { "radiator", "hoses" }) { var s = car[id]; cl += !s.part ? 1.2f : s.Loose * .04f + (s.Cond < .25f ? .012f : 0); }
            if (coolant > 0 && cl > 0) { coolant = Mathf.Max(0, coolant - cl * dt * (temp > 80 ? 1 : .4f)); puddleT -= dt * Mathf.Min(1, cl * 12); if (puddleT <= 0) { puddleT = 1.3f; Puddle(Kit.Hex("8f3a63"), Random.Range(.12f, .3f)); } }
        }
        // temperature
        // Every healthy car is built to hold its own top speed all day: revs count relative to the engine's own red line, and radiator, pump and fan have about a third in reserve. Only a fault, no water or no air makes it boil.
        float amb = 28, heat = running ? Mathf.Max(1.2f, rpm / spec.redline * 6) * (.55f + .8f * Mathf.Min(power, 1.15f) * (car ? Mathf.Abs(car.throttle) : 0)) * (1 + lean * .25f + Mathf.Max(0, -adv) * .03f) * 1.25f : 0; float air = Mathf.Clamp01((car ? Mathf.Abs(car.speed) : 0) / 13f); float cool;
        if (spec.water) { float wl = Mathf.Clamp01(coolant / (spec.coolCap * .7f)); float pumpOk = K("waterpump") * belt; float th = !Has("thermostat") ? 1 : this["thermostat"].Cond < .2f ? .1f : Mathf.Clamp01((temp - 80) / 12); float fan = car && car.Has("fan") && Volts > .1f && temp > 92 ? car.K("fan") * car.K("fan") : 0; cool = .004f + th * wl * pumpOk * (car ? car.K("radiator") * car["radiator"].part_q() : 0) * (.007f + .135f * Mathf.Max(air, fan * .78f)); }
        else { float sh = H("fanshroud") ? K("fanshroud") * belt : 0; cool = .004f + sh * Mathf.Clamp01((temp - 66) / 18) * (.05f + rpm / spec.redline * .07f) * (K("oilcooler") * .4f + .6f) + air * .005f; /* the flap in the shroud is the thermostat of an air-cooled engine */ }
        temp += (heat - (temp - amb) * cool * 1.6f * (car ? car.CoolK : 1)) * dt * .9f; if (temp > 170) temp = 170;
    }
    void Wear(float dt, float throttle)
    {
        smokeBlue = smokeWhite = smokeBlack = 0; if (rpm < 200) return; float r = Rn / 3000f;
        // lubrication
        float starving = Mathf.Clamp01((.8f * Mathf.Clamp01(rpm / 1400) + .15f - oilP) * 1.3f); float bw = dt * r * r * starving * .035f;
        foreach (var id in new[] { "mainbearing", "rodbearing" }) Hu(id, bw + dt * r * .00002f); if (Small) { Hu("block", bw * .8f); if (starving > .3f) knockLevel += starving * .8f; if (this["block"].Cond < .04f) { seized = true; running = false; rpm = 0; Death("O motor travou de vez. Moto sem óleo é peso de papel.", "motor travado: faltou óleo"); return; } } else if (this["crank"].part) { float cw = 0; if (!Has("mainbearing") || this["mainbearing"].Cond < .03f) cw += .03f; if (!Has("rodbearing") || this["rodbearing"].Cond < .03f) cw += .034f; this["crank"].Hurt(dt * r * r * cw); if (this["crank"].Loose > .3f) this["crank"].Hurt(dt * r * .03f * this["crank"].Loose); knockLevel += cw * 16 + this["crank"].Loose * .8f + Flaw("crank") * .5f; }
        knockLevel += Mathf.Clamp01(.45f - Cd("rodbearing")) * 1.4f; if (!running) knockLevel *= .3f;
        // rod bolts
        for (int i = 0; i < spec.n; i++) { var p = this["piston" + (i + 1)]; if (!p.part) continue; if (p.Loose > .15f) { knockLevel += .35f * p.Loose; if (running && Random.value < dt * r * r * p.Loose * .09f) { Boom("Uma biela acabou de sair pela lateral do bloco. BIELA NA JANELA!", "parafusos de biela do cilindro " + (i + 1) + " sem torque"); return; } } p.Hurt(dt * (starving * r * .004f + det * r * throttle * .014f + r * .000012f + (Has("airfilter") ? 0 : .0004f * r)) + (temp > 122 ? dt * .006f : 0)); smokeBlue += Mathf.Clamp01(.45f - p.Cond) * 2.2f / spec.n; }
        if (det > .2f && running && throttle > .2f) knockLevel += det * .25f; if (running) Aging.Engine(this, dt, throttle);
        if (!Small && this["crank"].part && this["crank"].Cond <= .02f) { if (r > .6f) Boom("Ronca... ronca... BUM! O virabrequim desistiu e levou o bloco junto.", oil < .4f ? "rodou sem óleo" : !Has("mainbearing") || !Has("rodbearing") ? "faltavam bronzinas" : "as bronzinas ficaram sem pressão de óleo"); else { seized = true; running = false; rpm = 0; Death("O motor geme e trava. Fundiu.", "virabrequim travado: sem óleo ou sem bronzina"); } return; }
        if (rpm > spec.redline * 1.12f && Random.value < dt * .25f) { Boom("Muito além da faixa vermelha. O motor se desmontou sozinho.", "giro excessivo"); return; }
        // flywheel
        var fw = this["flywheel"]; if (fw != null && fw.part && fw.Loose > .3f && rpm > 2600 && Random.value < dt * .3f * fw.Loose) { Sfx.At("explode", transform.position, .8f, 1.3f); var it = Remove(fw.asm == this ? DropChain(fw) : fw); if (it && it.rb) it.rb.linearVelocity = Vector3.up * 6 + Random.insideUnitSphere * 5; running = false; Death("O volante se soltou girando. Você ainda tem os dois pés. Sorte.", "parafusos do volante frouxos"); return; }
        Mistakes(dt, throttle); if (seized) return;
        // timing drift
        if (Random.value < dt * .08f && ((this["campulley"] != null && this["campulley"].Loose > .4f) || Lo("crankpulley") > .4f || (this["tensioner"] != null && Has(Drive) && this["tensioner"].Loose > .4f))) { camTeeth += Random.value < .5f ? -1 : 1; Sfx.At("clunk", transform.position, .6f, 1.4f); }
        if (this["distributor"] != null && this["distributor"].Loose > .55f) ign += (Random.value - .5f) * dt * 5;
        // vibration undoes loose bolts, slowly
        vib += dt * r; if (vib > 5) { vib = 0; foreach (var s in slots) if (s.part && s.def.nm > 0 && s.torque > 0 && s.torque < s.def.nm * .8f) s.torque = Mathf.Max(0, s.torque - s.def.nm * .06f); }
        // head gasket
        if (this["headgasket"] != null && Has("headgasket")) { var hg = this["headgasket"]; hg.Hurt(dt * ((temp > 112 ? (temp - 112) * .0016f : 0) + this["head"].Loose * .02f * (.3f + throttle) + (hg.RightTag ? 0 : .012f * (.2f + throttle)))); float bad = Mathf.Clamp01(.4f - hg.Cond) * 2.5f; if (bad > 0 && coolant > 0) { smokeWhite += bad; coolant = Mathf.Max(0, coolant - dt * bad * .03f); temp += dt * bad * .6f; } } else if (this["headgasket"] != null && coolant > 0 && running) smokeWhite += 1;
        if (temp > 128) foreach (var h in slots.Where(s => s.def.fam == "head")) h.Hurt(dt * .006f); if (temp > 148 && Random.value < dt * .12f) { seized = true; running = false; rpm = 0; foreach (var p in slots.Where(s => s.def.fam == "piston")) p.Hurt(.7f); Death("Os pistões soldaram nos cilindros. Ferveu até fundir.", "superaqueceu a " + temp.ToString("F0") + " °C"); return; }
        if (temp > 105 && spec.water && steam == null) steam = Fx.Steam(transform, new Vector3(0, .5f, .2f)); if (steam) { var em = steam.emission; em.rateOverTime = temp > 105 ? (temp - 100) * 2 : 0; }
        smokeBlack = Mathf.Clamp01(rich * .5f) + (oilP > 0 && oil > spec.oilCap * 1.35f ? .2f : 0); smokeBlue += oil > spec.oilCap * 1.3f ? .8f : 0; if (belt < .5f && Has("vbelt")) this["vbelt"].Hurt(dt * .002f);
                // charging
        if (car && running && Has("alternator") && belt > .25f && this["alternator"].Tight) car.charge = Mathf.MoveTowards(car.charge, Mathf.Min(1, .25f + car.K("battery")), dt * .012f * Charging); else if (car && running) car.charge = Mathf.Max(0, car.charge - dt * .0022f);
        // backfires while running on crossed wires
        if (running && missLevel > .2f && Has("wires")) { bfT -= dt * missLevel; if (bfT <= 0 && spark.Any(s => s <= 0) && wires.Count(x => x > 0) == spec.n) { bfT = Random.Range(1f, 3f); Backfire(); } }
        // fuel leak above a hot engine
        if (!onFire && car && car.fuel > .2f) { float fl = car.Has("fuelline") ? Mathf.Max(car["fuelline"].Loose, Flaw("fuelline") * .45f) : 0; if (!spec.efi && Has("fuelpump")) fl += this["fuelpump"].Loose * .6f; if (Has("carb")) fl += this["carb"].Loose * .4f; if (fl > .2f && running) { smell += dt * fl; car.fuel -= dt * fl * .01f; if (smell > 6 && smell - dt * fl <= 6) Game.I.Say("Está cheirando a combustível...", Kit.Hex("ffb070")); if (smell > 14 && Random.value < dt * .1f) Ignite("combustível vazou no escapamento quente"); } }
        // explosive belts
        if (Has("timingbelt") && this["timingbelt"].Cond < .12f && Random.value < dt * .03f * r) { this["timingbelt"].part.cond = 0; camTeeth = 6; Sfx.At("snap", transform.position); }
    }
    float smell; Slot DropChain(Slot fw) { foreach (var id in new[] { "clutch" }) if (Has(id)) Remove(this[id]); return fw; }

    void Backfire()
    {
        Sfx.At("backfire", transform.position, 1); Fx.Burst(transform.position + Vector3.up * .5f, Kit.Hex("ffb040"), 14, 2.5f, .3f); if (Has("carb")) { this["carb"].Hurt(.02f); if (Random.value < .06f && fuelOK > .4f) Ignite("estouro pelo carburador"); }
    }
    public void Ignite(string why) { if (onFire) return; onFire = true; fire = .3f; Death("FOGO! O motor está pegando fogo! Pega o extintor!", why); }
    void Fire(float dt)
    {
        if (!onFire) { if (flames) { var e0 = flames.emission; e0.rateOverTime = 0; } if (aFire) aFire.volume = 0; return; }
        if (!flames) flames = Fx.Flames(transform, new Vector3(0, .45f, 0)); var em = flames.emission; em.rateOverTime = 40 * fire; fire = Mathf.Min(1.5f, fire + dt * .05f); if (fire <= 0) { onFire = false; StoryBus.Fire("fire_out"); Game.I.Say("Fogo apagado. Agora respira.", Kit.Hex("a8ffb0")); return; }
        foreach (var id in new[] { "wires", "vbelt", "timingbelt", "carb", "distributor", "airfilter", "fuelpump", "injectors", "coilpack" }) if (this[id] != null) this[id].Hurt(dt * .02f * fire); if (car) { foreach (var id in new[] { "hoses", "fuelline", "battery", "ecu", "coil" }) if (car[id] != null) car[id].Hurt(dt * .02f * fire); car.burnt = Mathf.Min(1, car.burnt + dt * .01f * fire); }
    }
    /// The big one.
    public void Boom(string msg, string cause)
    {
        lastBoom = Time.time; StoryBus.Fire("boom"); running = false; seized = true; rpm = 0; Sfx.At("explode", transform.position); Fx.Explosion(transform.position + Vector3.up * .3f);
        this["block"].part.cond = 0; this["block"].part.Refresh(); Hu("crank", 1); int v = Random.Range(1, spec.n + 1); this["piston" + v].Hurt(1); foreach (var s in slots.Where(s => s.def.fam == "piston" || s.def.fam == "oilpan" || s.def.fam == "rodbearing")) s.Hurt(Random.Range(.1f, .5f)); oil = 0; Puddle(Kit.Hex("1a120a"), 1.6f); Death(msg, cause); if (Random.value < .3f && car && car.fuel > .3f) Ignite("óleo quente do bloco quebrado");
        if (Game.I.player) Game.I.player.Shake(1);
    }
    void Death(string msg, string cause) { deathCause = cause; Game.I.Say(msg, Kit.Hex("ff6b6b")); }
    /// After replacing the broken parts.
    public void CheckRevive() { if (seized && Has("block") && this["block"].Cond > .05f && Cd("crank") > (Has("crank") ? .05f : -1) && slots.Where(s => s.def.fam == "piston").All(s => !s.part || s.Cond > .05f)) seized = false; }
    void Puddle(Color c, float size) { RaycastHit h; if (Physics.Raycast(transform.position + Vector3.up * .3f + new Vector3(Random.Range(-.25f, .25f), 0, Random.Range(-.3f, .3f)), Vector3.down, out h, 5, 1, QueryTriggerInteraction.Ignore)) Fx.Puddle(h.point, c, size); }

    void Sounds(float dt, float throttle)
    {
        if (!aIdle) { aIdle = Sfx.Loop("idle", transform, Vector3.zero, 0, 90); aHigh = Sfx.Loop("idle", transform, Vector3.zero, 0, 90); aIdle.clip = EngineTone.Get(spec, false); aHigh.clip = EngineTone.Get(spec, true); aIdle.Play(); aHigh.Play(); lpLow = aIdle.gameObject.AddComponent<AudioLowPassFilter>(); lpHigh = aHigh.gameObject.AddComponent<AudioLowPassFilter>(); aKnock = Sfx.Loop("knock", transform, Vector3.zero, 0, 40); aCrank = Sfx.Loop(CrankClip, transform, Vector3.zero, 0, 30); aFire = Sfx.Loop("fire", transform, Vector3.zero, 0, 30); aBelt = Sfx.Loop("skid", transform, Vector3.zero, 0, 25); }
        float loud = car && car.Mod("escape") ? .62f : car && car.Has("exhaust") ? .42f + (1 - car.K("exhaust")) * .4f : 1; if (!H("exmanifold")) loud = 1; float miss = missLevel > .15f && Random.value < missLevel * .35f ? .25f : 1; load = Mathf.Lerp(load, throttle, dt * 9); float mix = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(EngineTone.Low * 1.5f, EngineTone.High * .8f, rpm * EngineTone.Scale(spec))), v = running ? loud * (.34f + .60f * load) * miss : 0; bool inside = car && car.driver && !car.driver.third && !car.Moto; if (!car || !car.driver) v *= Gfx.Inside(transform.position) == (Sfx.Street < .5f) ? 1 : .22f; v *= .72f * Settings.SfxVol; float cut = (inside ? 900 : 2200) + load * (inside ? 3600 : 9000) + (car && !car.Has("exhaust") ? 6000 : 0);
        aIdle.volume = Mathf.Lerp(aIdle.volume, v * Mathf.Sqrt(1 - mix), .4f); aHigh.volume = Mathf.Lerp(aHigh.volume, v * Mathf.Sqrt(mix) * .9f, .4f); float k = miss < 1 ? .94f : 1; aIdle.pitch = Mathf.Clamp(rpm * EngineTone.Scale(spec) / EngineTone.Low, .2f, 4) * k; aHigh.pitch = Mathf.Clamp(rpm * EngineTone.Scale(spec) / EngineTone.High, .2f, 3) * k; lpLow.cutoffFrequency = lpHigh.cutoffFrequency = Mathf.Lerp(lpLow.cutoffFrequency, Mathf.Clamp(cut, 500, 20000), .25f);
        aKnock.volume = Mathf.Clamp01(knockLevel) * .45f * Settings.SfxVol; aKnock.pitch = Mathf.Clamp(rpm / 750f, .2f, 4); if (aFire) aFire.volume = onFire ? .55f * Settings.SfxVol : 0; aBelt.volume = running && Has("vbelt") && belt < .6f ? (.6f - belt) * .22f : 0; aBelt.pitch = 1.5f;
    }
    AudioSource aHigh; AudioLowPassFilter lpLow, lpHigh; float load;
    protected override void OnDisable() { base.OnDisable(); if (aIdle) aHigh.volume = aIdle.volume = aKnock.volume = aCrank.volume = aBelt.volume = 0; }
    void Update()
    {
        if (!car) { rpm = 0; running = false; if (aIdle) aHigh.volume = aIdle.volume = aKnock.volume = aCrank.volume = aBelt.volume = 0; Fire(Time.deltaTime); temp = Mathf.Lerp(temp, 28, Time.deltaTime * .01f); if (oil > 0 && (!Has("oilpan") || this["oilpan"].Loose > .3f)) Fluids(Time.deltaTime); }
        if (Time.frameCount % 30 == 0) CheckRevive();
    }
    public void ForgetSpin(Transform t) { spinning.Remove(t); }
    public void RegisterSpin(Transform t) { spinning.RemoveAll(x => !x); spinning.Add(t); }

    // filler points: pour from bottles
    public string Pour(FluidItem f, float dt)
    {
        float q = Mathf.Min(f.litres, dt * .8f); if (q <= 0) return "Vazio."; if (f.type.StartsWith("oil")) { string t = f.type.Substring(4); if (oilType != "" && oil > .3f && oilType != t) oilType = "misturado"; else if (oil <= .3f) oilType = t; if (oil < .2f) oilDirt = 0; else oilDirt *= 1 - q / (oil + q); oil += q; f.litres -= q; return null; }
        if (f.type == "coolant") { if (!spec.water) return "Esse motor não tem radiador. É refrigerado a ar e fé."; coolant += q * 1.5f; if (coolant > spec.coolCap * 1.05f) { coolant = spec.coolCap * 1.05f; return "Está transbordando."; } f.litres -= q; return null; } return "Isso não vai aqui.";
    }
}
static class SlotX { public static float part_q(this Slot s) { return s != null && s.part ? Mathf.Clamp(s.part.def.quality, .6f, 1.3f) : 1; } }
