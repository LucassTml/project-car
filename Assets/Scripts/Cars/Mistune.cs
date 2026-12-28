using System.Linq;
using UnityEngine;

/// What a badly set engine does to itself. Every wrong setting has its own way: some engines never start, some shake and stay weak, some run nicely until they are revved, some cook for a minute and then let go.
/// The player gets sounds, shakes and smoke first; the bill comes later.
public partial class Motor
{
    float kiss, burnT, muffT, kickT = .5f, popT, tightT, looseT; Vector3 seat; Quaternion seatR; bool seated; float rock;
    /// 0 smooth .. 1 the whole car dances. Cabin shake, idle hunting and the rocking engine follow this.
    public float Rough
    {
        get
        {
            if (!running) return 0; float r = missLevel * .9f, cam = Mathf.Abs(camTeeth); if (Has(Drive)) r = Mathf.Max(r, cam * .33f); if (!spec.efi) { r = Mathf.Max(r, Mathf.Clamp01((Mathf.Abs(adv) - 4) / 14)); r = Mathf.Max(r, Mathf.Clamp01((lean - .5f) * .5f)); r = Mathf.Max(r, Mathf.Clamp01((rich - .7f) * .35f)); }
            if (Has("flywheel")) r = Mathf.Max(r, this["flywheel"].Loose * .7f); return Mathf.Clamp01(r);
        }
    }
    /// How near the valves are to the pistons: grows with revs, 1 = they touch.
    public float Kiss { get { return kiss; } }
    void Mistakes(float dt, float throttle)
    {
        float x = rpm / spec.redline, w = Dif.Now.wear * dt, cam = Mathf.Abs(camTeeth);
        // cam one or two teeth out: pulls badly, and up in the revs the valves reach the pistons
        if (running && cam >= 1 && cam < 3 && Has(Drive) && Has("camshaft") && Has("piston1"))
        {
            float lim = cam < 2 ? .84f : .60f; kiss = x > lim ? kiss + w * (x - lim) * (cam < 2 ? .8f : 1.6f) : Mathf.Max(0, kiss - dt * .02f);
            if (kiss > 1) { kiss = 0; foreach (var h in slots.Where(s => s.def.fam == "head" && s.part && s.part.cond > .05f)) { h.part.cond = .04f; h.part.Refresh(); } Sfx.At("snap", transform.position); Sfx.At("clunk", transform.position); running = false; if (car && car.driver) car.driver.Shake(.7f); Death("TRRRÁ! Em giro alto as válvulas encontraram os pistões. O motor morreu na hora.", "válvulas tortas: comando " + cam + (cam == 1 ? " dente" : " dentes") + " fora do ponto, em giro alto"); return; }
        }
        if (!running) return;
        if (!spec.efi)
        {
            // spark much too early: rattles under load, then burns a hole through one piston
            if (adv > 7 && throttle > .45f && x > .25f) { burnT += w * (adv - 6) * .12f * throttle; if (burnT > 26) { burnT = 6; var p = slots.Where(s => s.def.fam == "piston" && s.part && s.part.cond > .1f).OrderBy(s => s.part.cond).FirstOrDefault(); if (p != null) { p.part.cond = .06f; p.part.Refresh(); Sfx.At("backfire", transform.position, 1); if (car && car.driver) car.driver.Shake(.5f); Death("PÁ! Um cilindro parou de trabalhar e o escapamento cuspiu fumaça azul.", "pistão furado: ponto " + adv.ToString("F0") + "° adiantado demais"); } } }
            else burnT = Mathf.Max(0, burnT - dt * .05f);
            // spark much too late, or crossed leads: fuel burns in the exhaust, bangs, and the silencer opens
            bool crossed = Has("wires") && spark.Any(q => q <= 0) && wires.Count(q => q > 0) == spec.n; if (adv < -7 || crossed) { if (Has("exmanifold")) this["exmanifold"].Hurt(w * .0009f); muffT += w * (throttle > .5f ? 1 : .4f); if ((popT -= dt) < 0) { popT = Random.Range(2.5f, 6f); Sfx.At("backfire", car ? car.transform.TransformPoint(new Vector3(.3f, .3f, -car.def.len / 2)) : transform.position, .5f, 1.2f); if (muffT > 45 && car && car.Has("exhaust") && car["exhaust"].part.cond > .2f) { muffT = 15; car["exhaust"].Hurt(.35f); Sfx.At("explode", car.transform.position, .4f, 1.7f); Game.I.Say("BUM! O escapamento estufou e agora ronca de trator.", Kit.Hex("ffb070")); } } }
            // thin mixture: spits back through the carburettor and burns the valves; thick mixture: black plugs
            if (lean > .9f && throttle > .5f) { foreach (var h in slots) if (h.def.fam == "head") h.Hurt(w * (lean - .8f) * .0022f); if ((popT -= dt) < 0) { popT = Random.Range(3f, 7f); Sfx.At("backfire", transform.position, .35f, 1.7f); if (car && car.driver) car.driver.Shake(.12f); } }
            if (rich > .9f) foreach (var s in slots) if (s.def.fam == "plug") s.Hurt(w * (rich - .7f) * .0016f);
        }
        // generator belt: tight eats bearings and tears, slack jumps off when revved
        if (Has("vbelt"))
        {
            if (beltTen > .72f) { float k = (beltTen - .7f) * 3; if (Has("alternator")) this["alternator"].Hurt(w * k * .0016f); if (Has("waterpump")) this["waterpump"].Hurt(w * k * .0016f); if (beltTen > .85f && x > .55f) { tightT += w; if (tightT > 30) { tightT = 0; Tear("esticada demais"); } } }
            else if (beltTen < .3f && x > .7f) { looseT += w; if (looseT > 6) { looseT = 0; Tear("frouxa demais"); } }
        }
    }
    void Tear(string why) { var s = this["vbelt"]; s.part.cond = .02f; s.part.Refresh(); Sfx.At("snap", transform.position, 1); Game.I.Say("PLAFT! Alguma coisa de borracha chicoteou dentro do cofre.", Kit.Hex("ffb070")); deathCause = "correia do alternador arrebentou: estava " + why; }
    /// Early spark against a slow starter throws the crank back.
    bool Kicks(float dt)
    {
        if (spec.efi || Small || adv < 9 || missLevel > .7f || fuelOK < .2f) return false; if ((kickT -= dt) > 0) return false; kickT = Random.Range(.7f, 1.6f); if (Random.value > .25f + (adv - 9) * .05f) return false; this["starter"].Hurt(.035f * Dif.Now.wear); Sfx.At("clunk", transform.position, .9f, .7f); Sfx.At("backfire", transform.position, .25f, 1.5f); rpm = 0; catchT = 0; if (car && car.driver) car.driver.Shake(.35f); return true;
    }

    /// The engine rocks on its rubbers: a little always, a lot when something is wrong.
    void LateUpdate()
    {
        if (!car || !car.bay || transform.parent != car.bay) { seated = false; return; } var p = Game.I ? Game.I.player : null; bool see = running && p && p.cam && (car.hoodOpen || car.Moto) && (p.cam.transform.position - transform.position).sqrMagnitude < 100; float want = see ? .12f + Rough * 1.5f : 0; if (rock <= 0 && want <= 0) return;
        if (!seated) { seated = true; seat = transform.localPosition; seatR = transform.localRotation; } rock = Mathf.MoveTowards(rock, want, Time.deltaTime * 2); if (rock <= 0) { transform.localPosition = seat; transform.localRotation = seatR; seated = false; return; }
        float t = Time.time, slow = Mathf.Clamp01(1.6f - rpm / 2200), beat = Mathf.Sin(t * Mathf.Clamp(rpm / 60, 8, 21) * 6.28f * .5f), gallop = Mathf.Sin(t * 13) * Mathf.PerlinNoise(t * 3.1f, 4); transform.localRotation = seatR * Quaternion.Euler(0, 0, rock * (beat * .35f + gallop * Rough * 1.1f) * (.35f + .65f * slow)); transform.localPosition = seat + Vector3.up * beat * rock * .0012f;
    }
}
