using UnityEngine;

/// Body on a bicycle: feet on the turning pedals, hands on the grips, one foot down when it stands still. Only the player's body uses it.
public partial class Girl
{
    [System.NonSerialized] public Bikes.Rig bike; float bikeStill;
    void BikeSolve(float dt, ref float sx, ref float sy, ref float sz)
    {
        var g = bike; if (!g.root) { bike = null; return; } c2r = transform.worldToLocalMatrix * g.lean.localToWorldMatrix; c2rQ = Quaternion.Inverse(transform.rotation) * g.lean.rotation; var pl = Game.I.player; bikeStill = Mathf.MoveTowards(bikeStill, Mathf.Abs(pl.BikeSpeed) < .4f ? 1 : 0, dt * 3.2f); float dn = Ease(bikeStill), lean = 13 + Mathf.Clamp(pl.BikeSpeed - 5, 0, 4) * 2.5f; sx = lean;
        T[Hips] = c2rQ * E(lean * .5f, 0, 0); hipT = C(Vector3.Lerp(new Vector3(Mathf.Sin(g.crankA * Mathf.Deg2Rad) * .008f, .885f + .085f * U, -.265f), new Vector3(-.045f, .845f + .06f * U, -.12f), dn));
        for (int i = 0; i < 2; i++) { bool l = i == 0; float q = l ? -1 : 1; Vector3 ped = (l ? g.pl : g.pr).localPosition, f = ped + new Vector3(q * .012f, ankle * .92f + .015f, -.075f); float pitch = 6 + (ped.z - Bikes.Crank.z) * -45; Vector3 at = C(f); if (l && dn > 0) { at = Vector3.Lerp(at, new Vector3(-.25f * U, ankle + .035f, .03f), dn); pitch = Mathf.Lerp(pitch, 16, dn); } LegIK(l, at, pitch, q * 5, .12f); }
        Vector3 cp; Quaternion cq; ChestAt(sx, sy, sz, out cp, out cq); Quaternion iq = Quaternion.Inverse(cq), sr = g.steer.localRotation;
        for (int i = 0; i < 2; i++) { bool l = i == 0; float q = l ? -1 : 1; Vector3 grip = Bikes.Steer + sr * (new Vector3(q * .287f, 1.035f, .265f) - Bikes.Steer); Hold(l, C(grip + sr * new Vector3(-q * .008f, .030f, -.062f)), cp, iq, c2rQ * sr * new Vector3(-q * .12f, -.12f, 1), c2rQ * sr * new Vector3(-q * .1f, -1, .12f), new Vector3(1, -.9f, -.35f)); Fingers(l, 60, 24); } lookX = -lean * .45f; lookY = pl.BikeSpeed > .5f ? -pl.BikeLean * .5f : 0;
    }
}
