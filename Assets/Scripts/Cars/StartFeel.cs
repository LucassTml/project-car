using UnityEngine;

/// How it feels when an engine comes to life: the starter engages, turns against every compression, the first cylinders catch, the revs flare up and the car rocks. The stronger the engine, the more it shakes.
public partial class Motor
{
    bool crankWas; float crankT;
    /// 0 = moped, about .3 = Gol, 1 = big V8.
    public float Punch { get { return Mathf.Clamp01((spec.torque * (car ? car.PowerMul : 1) - 8) / 430); } }
    string CrankClip { get { return "crank_" + (Small ? 1 : spec.n >= 8 ? 8 : spec.n == 6 ? 6 : 4); } }
    void Cranking(bool on, float dt)
    {
        if (on && !crankWas) { crankT = 0; Sfx.At("start_engage", transform.position, Small ? .35f : .7f, Small ? 1.35f : 1.05f - Punch * .15f); } if (!on && crankWas && !running) Sfx.At("start_release", transform.position, .4f, Small ? 1.3f : 1); crankWas = on; crankT += dt;
        if (aCrank) { aCrank.volume = Mathf.MoveTowards(aCrank.volume, on && !running ? (Small ? .32f : .62f) * Settings.SfxVol : 0, dt * 9); if (on) aCrank.pitch = Mathf.Lerp(aCrank.pitch, Mathf.Clamp(rpm / 250, .32f, 1.35f), dt * 8); }
        if (on && car) Rock(.10f + .12f * Punch, false);
    }
    /// The first explosions: revs jump up, then settle.
    void Caught()
    {
        float p = Punch; rpm = Mathf.Max(rpm, Mathf.Min(spec.redline * .45f, (Small ? 2300 : 1250) + 500 * p)); Sfx.At("fireup" + (Small ? 1 : spec.n >= 8 ? 8 : spec.n == 6 ? 6 : 4), transform.position, (Small ? .4f : .6f) + .35f * p, Random.Range(.95f, 1.06f)); Rock(.25f + p, true);
        if (car && !car.rb.isKinematic) car.rb.AddRelativeTorque(0, 0, -(.25f + p) * (Small ? .2f : .85f), ForceMode.VelocityChange);
    }
    void Rock(float s, bool kick) { var pl = Game.I.player; if (pl.car == car) pl.Rumble(s, kick); else if (kick) { float d = Vector3.Distance(pl.transform.position, transform.position); if (d < 5) pl.Rumble(s * .35f * (1 - d / 5), true); } }
}
public partial class Player
{
    float kickA, kickT, buzz;
    /// Shaking from the engine. kick = one swing that dies out, otherwise a buzz that has to be renewed every frame.
    public void Rumble(float s, bool kick) { s *= Settings.Shake; if (kick) { kickA = Mathf.Max(kickA * Mathf.Exp(-kickT * 4.2f), s); kickT = 0; } else buzz = Mathf.Max(buzz, s); }
    /// Turn (degrees) and shift (metres) of the camera now.
    void RumbleNow(out Vector3 rot, out Vector3 off)
    {
        float dt = Time.deltaTime, t = Time.time; kickT += dt; float a = kickA * Mathf.Exp(-kickT * 4.2f); if (a < .002f) a = kickA = 0; float b = buzz; buzz = Mathf.MoveTowards(buzz, 0, dt * 2.5f);
        var m = Driving && car ? car.motor : null; if (m && m.running) b = Mathf.Max(b, (.02f + .10f * m.Punch * m.Punch) * Mathf.Clamp01(1.25f - m.rpm / 2600) * Settings.Shake + m.Rough * .16f * Mathf.Clamp01(1.5f - m.rpm / 4200) * Settings.Shake);
        rot = new Vector3(Mathf.Sin(kickT * 62) * a * .35f + (Mathf.PerlinNoise(t * 21, 3) - .5f) * b * 1.1f, (Mathf.PerlinNoise(t * 19, 8) - .5f) * b * .5f, Mathf.Sin(kickT * 47) * a * 1.5f + (Mathf.PerlinNoise(t * 23, 5) - .5f) * b * 1.4f);
        off = new Vector3(Mathf.Sin(kickT * 47 + 1) * a * .008f, Mathf.Sin(kickT * 62) * a * .010f + (Mathf.PerlinNoise(t * 27, 1) - .5f) * b * .009f, 0);
    }
}
