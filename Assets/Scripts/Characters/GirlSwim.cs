using UnityEngine;

/// Body in the water: treading water upright, crawl when she moves, a frog kick when she dives. The root stands 1.22 m below the surface.
public partial class Girl
{
    [System.NonSerialized] public float swim, swimFast, dive, swimPitch; float swA, swK;
    void SwimSolve(float dt, float t, ref float sx, ref float sy, ref float sz)
    {
        swK = Mathf.MoveTowards(swK, Mathf.Max(swim, dive * .8f), dt * 1.8f); float k = Ease(swK), d = Ease(dive), rate = Mathf.Lerp(3.2f, Mathf.Lerp(4.6f, 7.4f, swimFast), k); swA += dt * rate; float a = swA, lean = Mathf.Lerp(10, 80, k) + swimPitch * d, roll = Mathf.Sin(a) * 16 * k * (1 - d);
        T[Hips] = E(lean, 0, roll); hipT = new Vector3(0, Mathf.Lerp(.60f, 1.15f - .1f * d, k), Mathf.Lerp(-.02f, -.30f, k)); sx = Mathf.Lerp(4, -14, k); lookX = Mathf.Lerp(-8, -46 + 18 * d, k); lookY = Mathf.Sin(a) * 14 * k * (1 - d) * swimFast;
        for (int i = 0; i < 2; i++)
        {
            bool l = i == 0; float s = l ? 0 : Mathf.PI, c = a + s; // legs: bicycle while treading, flutter in the crawl, frog under water
            float tf = 34 + 24 * Mathf.Sin(a * 1.1f + s), tk = 62 + 26 * Mathf.Cos(a * 1.1f + s), ff = 9 * Mathf.Sin(a * 3 + s) - 4, fk = 16 + 10 * Mathf.Cos(a * 3 + s), pf = Mathf.Sin(a * .8f) * .5f + .5f; LegFK(l, Mathf.Lerp(tf, Mathf.Lerp(ff, 4 + 52 * pf * pf, d), k), Mathf.Lerp(tk, Mathf.Lerp(fk, 8 + 84 * pf * pf, d), k), Mathf.Lerp(12, Mathf.Lerp(4, 6 + 26 * pf, d), k)); T[l ? LFo : RFo] = E(Mathf.Lerp(20, 48, k), 0, 0);
            // arms: sculling; crawl circle (reach ahead, pull below, out at the hip, over the water); breast stroke
            float u = a * 1.0f; Vector3 tr = new Vector3(.30f + .10f * Mathf.Sin(u), -.12f + .03f * Mathf.Cos(u), .22f + .05f * Mathf.Sin(u * 2)), cr = new Vector3(.12f + .10f * Mathf.Max(0, -Mathf.Sin(c)), .07f + .43f * Mathf.Cos(c), .05f + .30f * Mathf.Sin(c)), br = new Vector3(.08f + .32f * Mathf.Sin(Mathf.PI * pf), .46f - .52f * pf * Mathf.Clamp01(1.4f - pf), .12f); var p = Vector3.Lerp(tr, Vector3.Lerp(cr, br, d), k); bool over = Mathf.Sin(c) < 0;
            ArmIK(l, p, Vector3.Lerp(new Vector3(1, -.8f, -.3f), over ? new Vector3(1, .1f, -1) : new Vector3(1, .3f, -.3f), k * (1 - d)), Vector3.Lerp(new Vector3(.2f, .1f, 1), new Vector3(0, over ? .8f : .3f, over ? .3f : .9f), k), Vector3.Lerp(new Vector3(0, -1, .1f), new Vector3(0, -.6f, 1), k)); Fingers(l, 8, 8);
        }
    }
}
