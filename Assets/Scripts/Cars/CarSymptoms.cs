using System.Collections.Generic;
using UnityEngine;

/// How a car tells what is wrong with it: noises, warning lamps, smoke and behaviour. Nothing here writes a word to the player.
public partial class Car
{
    class Voice_ { public AudioSource a; public float want, pitch = 1; } readonly Dictionary<string, Voice_> noises = new Dictionary<string, Voice_>(); float symT, popT, bumpV, lampFlick, squealT; ParticleSystem drip; bool wasThrottle;
    /// Set the loudness of one symptom loop (created on first use, silent ones cost nothing).
    void Noise(string clip, float vol, float pitch = 1, Vector3? at = null, float dist = 22) { Voice_ v; if (!noises.TryGetValue(clip, out v)) { if (vol <= .01f) return; v = new Voice_ { a = Sfx.Loop(clip, transform, at ?? BayPoint(new Vector3(0, .3f, 0)), 0, dist) }; if (!v.a) return; noises[clip] = v; } v.want = vol; v.pitch = pitch; }
    float Fl(string id) { return motor ? motor.Flaw(id) : this[id] != null && this[id].part ? Mathf.Clamp01((.45f - this[id].part.cond) / .42f) : 0; }
    float Ls(string id) { var s = (motor ? motor[id] : null) ?? this[id]; return s == null ? 0 : s.Loose; }
    public static bool TestNear; public List<string> TestSigns() { symT = 0; Symptoms(); var l = new List<string>(); foreach (var n in noises) if (n.Value.want > .03f) l.Add(n.Key); foreach (var id in new[] { "oil", "battery", "temp", "engine", "brake" }) if (LampState(id) > .1f) l.Add("lamp " + id); if (drip && drip.emission.rateOverTime.constant > .5f) l.Add("steam"); return l; }
    static float Max(float a, float b, float c = 0) { return Mathf.Max(a, Mathf.Max(b, c)); }

    /// On the hook or on the bed of the tow truck: no engine, no lamps, no rolling, no noises.
    public bool carried; public void Carry(bool on) { carried = on; if (!on) return; ignitionOn = false; starterHeld = false; lightMode = 0; throttle = 0; speed = 0; if (motor) { motor.running = false; motor.rpm = 0; } skid.volume = 0; foreach (var n in noises.Values) { n.want = 0; if (n.a) { n.a.volume = 0; n.a.Pause(); } } }
    void Symptoms()
    {
        if (carried || !Game.I) return; // between two games there is nobody to hear it
        var p = Game.I.player; bool near = TestNear || driver || p && (p.transform.position - transform.position).sqrMagnitude < 900; if (!near && noises.Count == 0) return; float dt = Time.deltaTime; symT -= dt;
        if (symT <= 0)
        {
            symT = .1f; var m = motor; bool run = m && m.running, on = ignitionOn && charge > .04f && Has("battery"); float x = m ? m.rpm / m.spec.redline : 0, v = Mathf.Abs(speed), pit = .75f + x * .9f;
            Noise("bearing_hum", run ? Max(Fl("waterpump"), Fl("alternator"), Fl("tensioner")) * .5f : 0, pit);
            Noise("belt_squeal", run && m.Has("vbelt") ? Mathf.Clamp01(Mathf.Clamp01(.75f - m.Belt) * .9f + Fl("crankpulley") * .35f + Fl("vbelt") * (.25f + throttle * .6f + (lights ? .25f : 0)) + (m.beltTen > .72f ? (m.beltTen - .72f) * 2 : 0)) * .45f : 0, .9f + x * .5f);
            Noise("vacuum_hiss", run ? Mathf.Max(Ls("intake"), Fl("intake") * .8f) * (1 - throttle * .8f) * .5f : 0);
            Noise("tappet", run ? Mathf.Clamp01(Mathf.Max(Max(Fl("camshaft"), Fl("pushrods"), Fl("timingbelt")), Max(Fl("campulley"), Fl("timingchain"))) + (m.camTeeth != 0 ? Mathf.Min(2, Mathf.Abs(m.camTeeth)) * (.15f + x * .5f) + m.Kiss * .6f : 0) + (m.oilP < .9f ? .5f : 0) + (m["tensioner"] != null ? Ls("tensioner") * .7f : 0)) * .45f : 0, .55f + x * 1.5f);
            Noise("ping", run ? Mathf.Clamp01(m.Det - .12f) * throttle * .7f : 0, .85f + x * .5f);
            Noise("exhaust_leak", run ? Mathf.Clamp01(Ls("exmanifold") * (m.Has("exmanifold") ? .8f : 1) + Mathf.Max(Fl("exhaust"), Fl("exmanifold")) * .7f) * (.25f + throttle * .5f) : 0, .6f + x * 1.1f);
            Noise("boil", m && m.spec.water && m.temp > 107 && m.coolant > .1f ? Mathf.Clamp01((m.temp - 104) / 16) * .5f : 0);
            Noise("fuel_pump", m && m.spec.efi && on && this["fuelpump"] != null && Has("fuelpump") ? .07f + Fl("fuelpump") * .5f : 0, 1 + Fl("fuelpump") * .25f, new Vector3(.3f, .3f, -def.wb / 2));
            float bc = this["brakesF"] != null && Has("brakesF") ? this["brakesF"].part.cond : 1; float bi = driver ? driver.brakeIn : 0; Noise("brake_squeal", v > 1.5f && bc < .36f && bc >= .13f ? bi * .5f * Mathf.InverseLerp(.4f, .15f, bc) : 0, .9f + v * .01f, new Vector3(0, .3f, def.wb / 2)); Noise("brake_grind", v > 1 && bc < .13f ? .12f + bi * .7f : 0, .7f + v * .02f, new Vector3(0, .3f, def.wb / 2));
            Noise("gear_whine", v > 2 && gear != 0 ? Fl("gearbox") * .45f : 0, .6f + v * .045f, new Vector3(0, .3f, 0)); Noise("wheel_hum", v > 4 ? (1 - Mathf.Min(K("wheelFL"), K("wheelRL")) ) * .35f : 0, .5f + v * .03f, new Vector3(0, .25f, 0));
            // a weak or loose generator: lamp flickers, headlights breathe
            lampFlick = run && (Fl("alternator") > .15f || Ls("alternator") > .4f || m.Belt < .6f) ? Random.value : 0; float glow = Mathf.Clamp01(run ? .35f + m.Charging * .9f + charge * .3f : charge * 1.15f); for (int lb = 0; lb < beams.Length; lb++) if (beams[lb]) beams[lb].intensity = (lb == 0 ? Moto ? 3.2f : 4 : Moto ? 4.4f : 5.6f) * Mathf.Clamp(glow, .12f, 1);
            // oil from a leaking cover burns on the exhaust: thin smoke under the bonnet
            float burn = run && m.temp > 65 ? Mathf.Clamp01(Mathf.Max(Mathf.Max(Ls("valvecover"), Fl("valvecover") * .9f), Mathf.Max(Ls("valvecoverL"), Ls("valvecoverR"))) - .35f) + burnt * 0 : 0; if (burn > 0 && !drip) drip = Fx.Steam(bay, new Vector3(0, .35f, 0)); if (drip) { var em = drip.emission; em.rateOverTime = burn * 9; }
        }
        foreach (var n in noises.Values) { if (!n.a) continue; float w = n.want * Settings.SfxVol * (driver && !driver.third && !Moto ? .75f : 1); n.a.volume = Mathf.MoveTowards(n.a.volume, w, dt * 2.2f); n.a.pitch = Mathf.Lerp(n.a.pitch, n.pitch, dt * 6); if (n.a.volume <= .002f && n.want <= .01f) { if (n.a.isPlaying) n.a.Pause(); } else if (!n.a.isPlaying) n.a.Play(); }
    }

    /// Things the driver feels. Runs with the physics.
    void Moods(float dt)
    {
        if (!driver || rb.isKinematic) return; float v = Mathf.Abs(speed);
        if (Fl("gearbox") > .55f && gear > 1 && throttle < .1f && v > 6 && (popT -= dt) < 0) { popT = 6; if (Random.value < Fl("gearbox") * .35f) { gear = 0; Sfx.Play("gear_grind", .6f); } } // worn dog teeth jump out of gear on the overrun
        if (!Moto && this["wheelFL"] != null && Has("wheelFL") && Has("wheelFR")) { float pull = (this["wheelFR"].part.cond - this["wheelFL"].part.cond) * .05f; if (Mathf.Abs(pull) > .012f && v > 5) steer = Mathf.Clamp(steer + pull * dt * 2.6f, -1, 1); } // uneven tyres pull to the worse side
        float wob = 0; foreach (var id in WN) if (this[id] != null && Has(id)) wob = Mathf.Max(wob, Mathf.Max(this[id].Loose, Mathf.Clamp01((.3f - this[id].part.cond) * 3))); if (wob > .15f && v > 11) driver.Shake(wob * .10f * Mathf.PingPong(v * .13f, 1) + .02f);
        float vy = rb.linearVelocity.y; if (Mathf.Abs(vy - bumpV) > .9f && Mathf.Max(1 - K("shocksF"), 1 - K("shocksR")) > .3f && Time.time > squealT) { squealT = Time.time + .5f; Sfx.At("clunk", transform.position, .45f, 1.3f); } bumpV = vy;
        Aging.Chassis(this, dt, Mathf.Clamp01(slide));
    }
    /// 0..1 for a lamp on the instrument panel, as a real car would light it.
    public float LampState(string id)
    {
        var m = motor; bool on = ignitionOn && charge > .04f && Has("battery"), run = m && m.running; if (id == "handbrake") return on && hand01 > .5f ? 1 : 0; if (id == "lights") return on && lights ? 1 : 0; if (!on) return 0;
        switch (id)
        {
            case "oil": return !run ? 1 : Mathf.Clamp01((.75f - m.oilP) * 3);
            case "battery": return !run || m.Charging < .22f ? 1 : lampFlick > .55f ? .6f : 0;
            case "temp": return m && m.spec.water && m.temp > 106 || m && !m.spec.water && m.temp > 118 ? 1 : 0;
            case "engine": return m && m.spec.efi && (!run || Mathf.Max(Fl("sensor"), Mathf.Max(Fl("coilpack"), Mathf.Max(Fl("injectors"), Fl("throttle")))) > .12f || m.missLevel > .2f) ? 1 : 0;
            case "brake": return brakeFluid < .5f || this["brakesF"] != null && (!Has("brakesF") || this["brakesF"].part.cond < .15f) ? 1 : 0;
            case "fuel": return fuel < tankCap * .12f ? 1 : 0;
        }
        return 0;
    }
}
