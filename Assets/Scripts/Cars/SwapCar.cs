using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The car side of an engine swap: slots that change with the engine, position of the engine, balance, heat and wear.
public partial class Car
{
    public bool Swapped { get { return def.stock != null; } }
    /// Multiplies how much heat the cooling system carries away (see Motor.Step).
    public float CoolK = 1; float rareP, rareG, rareB, rareM = 1; static readonly string[] BayFams = { "radiator", "hoses", "fan", "coil", "battery", "ecu", "fuelline", "fuelpump", "exhaust" };
    /// Can this engine turn the wheels, and how well? A motorcycle engine brings its own gearbox.
    bool Drives { get { return Moto ? motor.Has("clutch") && Has("chain") : motor.Small ? motor.Has("clutch") : motor.Has("gearbox") && motor.Has("clutch") && motor.Has("flywheel"); } }
    float DriveK { get { return Moto ? K("chain") : !motor ? 0 : motor.Small ? 1 : motor.Has("gearbox") ? Mathf.Clamp01(motor["gearbox"].Cond * 2) : 0; } }

    /// Make this a car for another engine. The engine must be out. Returns the parts that no longer fit; they lie beside the car.
    public List<PartItem> Refit(string eng)
    {
        var loose = new List<PartItem>(); var nd = Swap.Def(def, eng); if (nd == def || motor) return loose; var want = PartDB.CarSlots(nd);
        foreach (var s in slots.ToList()) { var w = want.Find(x => x.id == s.def.id); if (w != null && w.cls == s.def.cls) { if (System.Array.IndexOf(BayFams, w.fam) >= 0) s.anchor.localPosition = w.pos; s.def = w; continue; } if (s.part) loose.Add(Remove(s)); Unslot(s); }
        def = nd; AddSlots(want.Where(w => this[w.id] == null).ToList()); if (Moto) foreach (var s in slots) if (s.anchor.parent == transform) s.anchor.SetParent(lean, false); int i = 0;
        foreach (var it in loose) { var p = transform.TransformPoint(new Vector3(def.wid / 2 + .55f + i % 2 * .5f, .35f, def.len * .3f - i / 2 * .6f)); it.transform.position = p; it.rb.position = p; it.rb.linearVelocity = Vector3.zero; i++; }
        BayPose(); return loose;
    }
    /// Puts the engine bay where this engine sits, and moves the centre of mass with the weight.
    void BayPose()
    {
        modsDirty = true; if (Moto) return; Vector3 p, r; float s; Swap.Pose(def, out p, out r, out s); bay.localPosition = p; bay.localEulerAngles = r; bay.localScale = Vector3.one * s; var f = transform.Find("fill"); if (f) f.localPosition = BayPoint(new Vector3(.05f, .5f, .1f)); var o = def.Stock;
        var com = new Vector3(0, .44f + (def.wr - .29f), (def.rear ? -.12f : .12f) + def.ax); float dm = def.mass - o.mass; rb.centerOfMass = (com * o.mass + new Vector3(0, .45f, p.z) * dm) / def.mass;
    }
    /// Bonus of rare parts, heat balance and wear. Called a few times a second by SwapWorld.
    public void SwapTick(float dt)
    {
        float p = 0, g = 0, b = 0, m = 1, c = 1; if (motor) RareSum(motor, ref p, ref g, ref b, ref m, ref c); RareSum(this, ref p, ref g, ref b, ref m, ref c); if (p != rareP || g != rareG || b != rareB || m != rareM) { rareP = p; rareG = g; rareB = b; rareM = m; modsDirty = true; }
        CoolK = c; if (!motor || Moto) return; var o = PartDB.Engines[def.Stock.engine];
        if (Swapped && motor.spec.water) { float q = motor.spec.hp * modPower / o.hp; if (!o.water) CoolK *= .7f; else if (q > 1.25f) CoolK *= Mathf.Clamp(Mathf.Pow(1 / q, 1.35f), .38f, 1); } if (Mod("radg") && motor.spec.water) CoolK = Mathf.Min(1.3f, CoolK * 1.9f);
        if (!Swapped || !motor.running) return; float over = motor.spec.torque * PowerMul / o.torque;
        if (over > 1.5f && !Mod("embr") && throttle > .6f && gear != 0) { float w = dt * .0018f * (over - 1.4f) * throttle; motor["clutch"].Hurt(w); if (motor["gearbox"] != null) motor["gearbox"].Hurt(w * .35f); }
        // home-made mounts shake, and what shakes comes loose
        if (Mod("coxinsc") && motor.rpm > motor.spec.redline * .45f && Random.value < dt * .25f) { var s = motor.slots[Random.Range(0, motor.slots.Count)]; if (s.part && s.def.nm > 0 && s.torque > 0) s.torque = Mathf.Max(0, s.torque - s.def.nm * .08f); if (driver) driver.Shake(.08f); }
    }
    static void RareSum(Assembly a, ref float p, ref float g, ref float b, ref float m, ref float c)
    {
        var l = a.slots; for (int i = 0; i < l.Count; i++) { var it = l[i].part; if (!it || !it.def.rare || it.cond < .15f) continue; var r = Rare.Of(it.def); if (r == null) continue; float k = r.set > 1 ? 1f / r.set : 1; p += r.power * k; g += r.grip * k; b += r.brake * k; c += r.cool * k; m += r.mass * k; }
    }
    /// Called by ModTick after the tuning kits were summed up.
    void RareMods() { modPower += rareP; modGrip += rareG; modBrake += rareB; }
}
