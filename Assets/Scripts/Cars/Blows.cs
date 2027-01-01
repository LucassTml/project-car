using System.Collections.Generic;
using UnityEngine;

/// What a crash costs. One mistake never ends a healthy part; many bumps in a short time, or one really fast one, do. The damage grows with the square of the speed and goes to the side that was hit.
public partial class Car
{
    /// Hits of the last minutes add up here and fade slowly: a car that is knocked about all day suffers more from every new knock.
    public float battered; float blowT; public static bool BlowTest;
    static readonly (string id, float k)[] Nose_ = { ("radiator", 1f), ("fan", .55f), ("hoses", .4f), ("shocksF", .45f), ("wheelFL", .3f), ("wheelFR", .3f), ("battery", .16f) }, NoseR_ = { ("fueltank", .45f), ("shocksF", .85f), ("wheelFL", .5f), ("wheelFR", .5f) }, NoseM_ = { ("shocksF", 1f), ("wheelFL", .7f) }, Tail_ = { ("exhaust", .85f), ("shocksR", .5f), ("wheelRL", .25f), ("wheelRR", .25f), ("fueltank", .3f) }, TailR_ = { ("exhaust", .7f), ("shocksR", .5f), ("fan", .4f), ("wheelRL", .25f), ("wheelRR", .25f) }, Left_ = { ("wheelFL", .6f), ("wheelRL", .6f), ("shocksF", .35f), ("shocksR", .35f) }, Right_ = { ("wheelFR", .6f), ("wheelRR", .6f), ("shocksF", .35f), ("shocksR", .35f) }, Below_ = { ("shocksF", .8f), ("shocksR", .8f), ("exhaust", .5f), ("wheelFL", .25f), ("wheelFR", .25f), ("wheelRL", .25f), ("wheelRR", .25f) };
    /// Share of a part's life that a blow of v m/s takes at most (22 km/h: nothing, 50: 3 %, 80: 14 %, 110: 33 %).
    public static float Cost(float v) { return v <= 6 ? 0 : .00056f * (v - 6) * (v - 6); }
    /// at = where, n = direction of the blow, both seen from the car; v = speed against the thing that was hit.
    public float Blow(Vector3 at, Vector3 n, float v)
    {
        if (!BlowTest && (Creative.On || Dev.NoWear || Story.Plain || !owned)) return 0; bool under = Mathf.Abs(n.y) > .6f; if (under) v -= 2; float d = Cost(v) * Dif.Now.wear; if (d <= 0) return 0;
        d *= 1 + Mathf.Min(1.5f, battered * 1.6f); battered += Cost(v); var l = under ? Below_ : Mathf.Abs(n.z) > .6f ? at.z > 0 ? Moto ? NoseM_ : def.rear ? NoseR_ : Nose_ : def.rear ? TailR_ : Tail_ : at.x < 0 ? Left_ : Right_;
        foreach (var q in l) { var s = this[q.id]; if (s == null || !s.part) continue; float h = Mathf.Min(d * q.k, .42f), c0 = s.part.cond; /* a sound part survives any single blow, tired or not */ if (c0 > .5f) h = Mathf.Min(h, c0 - .2f); s.Hurt(h); }
        if (d > .09f && driver && Time.time > blowT) { blowT = Time.time + 20; Game.I.Say(d > .25f ? "Isso fez um barulho caro." : under ? "Alguma coisa bateu seco lá embaixo." : at.z > 0 && Mathf.Abs(n.z) > .6f ? "Alguma coisa estalou lá na frente." : Mathf.Abs(n.z) > .6f ? "Alguma coisa estalou lá atrás." : "O volante tremeu com a pancada.", UI.Yellow); }
        return d;
    }
    /// Fell off the tow truck: springs, wheels and exhaust pay for it, whoever owns the car.
    public void Fell(float h) { foreach (var id in new[] { "shocksF", "shocksR", "exhaust", "wheelFL", "wheelFR", "wheelRL", "wheelRR" }) { var s = this[id]; if (s != null && s.part && !Creative.On) s.Hurt(Mathf.Min(h, Mathf.Max(0, s.part.cond - .22f))); } }
    void BlowTick(float dt) { if (battered > 0) battered = Mathf.Max(0, battered - dt * .0012f); }
}
