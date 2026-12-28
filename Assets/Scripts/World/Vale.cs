using System;
using System.Collections.Generic;
using UnityEngine;

/// Vale do Apito: the valley between the Serra road, the beach avenue and the Estrada da Praia. Shape of the land, roads, names and places.
/// The village is in ValeVila.cs, the mud park in ValePark.cs, the mystery in ValeMist.cs, all words in Story/ValeTalk.cs.
public static class Vale
{
    /// Origin of the village (on the main street): local x = east, z = north.
    public static readonly Vector3 O = new Vector3(-300, 12, -44); public const float H = 12;
    public static Vector3 P(float x, float z, float y = 0) { return new Vector3(O.x + x, H + y, O.z + z); }
    static float S(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    static float Rect(float x, float z, float x0, float x1, float z0, float z1) { float dx = Mathf.Max(0, Mathf.Max(x0 - x, x - x1)), dz = Mathf.Max(0, Mathf.Max(z0 - z, z - z1)); return Mathf.Sqrt(dx * dx + dz * dz); }
    /// Levels the ground for village and park. Called by Land before the roads are cut in.
    public static float Shape(float x, float z, float y)
    {
        if (x < -349 && x > -405 && z > -30 && z < 28) y = Mato.Shape(x, z, y); if (x < -390 || x > -160 || z < -190 || z > 50) return y;
        float d = Rect(x, z, O.x - 47, O.x + 40, O.z - 23, O.z + 34), e = Rect(x, z, O.x - 26, O.x - 6, O.z + 30, O.z + 47); d = Mathf.Min(d, e); y = Mathf.Lerp(H, y, S(d / 25));
        d = Rect(x, z, -226, -196, -96, -78); return Mathf.Lerp(3, y, S(d / 17));
    }
    /// No wild trees on the village green, in the start area and around the bridge.
    public static bool Used(float x, float z) { return Rect(x, z, O.x - 46, O.x + 39, O.z - 24, O.z + 47) <= 0 || Rect(x, z, -224, -186, -110, -68) <= 0 || Mato.Used(x, z); }
    /// The dry stream under the log bridge, dug after the roads.
    public static readonly Vector2 DitchA = new Vector2(-268, -106), DitchB = new Vector2(-222, -92);
    public static float Dig(float x, float z, float y)
    {
        if (x < -285 || x > -205 || z < -125 || z > -75) return y; var q = new Vector2(x, z); var d = DitchB - DitchA; float t = Mathf.Clamp01(Vector2.Dot(q - DitchA, d) / d.sqrMagnitude), w = (DitchA + d * t - q).magnitude; float k = 1 - S((w - 1.6f) / 4.6f); return y - 3.1f * k * S(Mathf.Min(t, 1 - t) * 6);
    }

    // ---------- roads ----------
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    public static RoadPath Track { get { return Roads.Get("parque"); } }
    public static void Define(Action<string, string, float, float, float, float> join)
    {
        Func<RoadPath, RoadPath> add = r => { r.dirt = true; r.limit = 40; r.drop = .16f; Roads.All.Add(r); return r; };
        add(RoadPath.Make("usina", "Estrada da Usina", 3.2f, V(-114.5f, 0, -68), V(-132, 0, -68), V(-156, .4f, -67), V(-180, 1.8f, -64), V(-205, 4.4f, -60), V(-232, 7.8f, -54), V(-255, 10.8f, -47), V(-274, 12, -44), V(-300, 12, -44)));
        var serra = Roads.Get("serra"); float s = serra.Nearest(V(-511, 0, -44), out _); var ve = serra.Beside(s, -4.5f); ve.y = serra.At(s, out _).y; var near = serra.Beside(s, -20);
        var c = add(RoadPath.Make("ponte", "Estrada do Riacho", 3.2f, V(-300, 12, -44), V(-322, 12, -44), V(-341, 12.8f, -43), V(-358, 15.6f, -38), V(-374, 18, -35), V(-391, 18, -34), V(-408, 19.6f, -37), V(-430, 23.6f, -44), V(-455, 28, -50), V(-478, 31, -50), near, ve)); float b = c.Nearest(V(-388, 0, -34), out _); /* over the stream */ float best = 1e9f; for (float q = b - 25; q < b + 25; q += .5f) { var p = c.At(q, out _); float w = Land.StreamDist(p.x, p.z); if (w < best) { best = w; b = q; } } c.bridges.Add(new Vector2(b - 11.5f, b + 11.5f));
        add(RoadPath.Make("canavial", "Estrada do Canavial", 3.2f, V(-155, .72f, -257.5f), V(-155, .9f, -238), V(-163, 1.4f, -212), V(-179, 3.8f, -187), V(-190, 7.6f, -160), V(-185, 7.6f, -135), V(-180, 5.4f, -112), V(-181, 3.4f, -90), V(-184, 2.2f, -76), V(-185, 2.2f, -66.5f)));
        var t = RoadPath.Make("parque", "Pista do Barro", 3f, V(-200, 3, -92), V(-200, 3.1f, -104), V(-201.5f, 5, -122), V(-209, 9, -139), V(-225, 13.6f, -151), V(-244, 16.6f, -150), V(-262, 19.4f, -142), V(-277, 23.4f, -130), V(-291, 27.6f, -118), V(-303, 29, -105), V(-296, 26.6f, -91), V(-279, 22.4f, -87), V(-263, 18.2f, -84), V(-251.5f, 15.2f, -86), V(-244.5f, 13.2f, -95), V(-238, 11.2f, -105), V(-227, 8.2f, -112), V(-218, 5.6f, -103), V(-216, 3.8f, -89), V(-214, 3.2f, -79), V(-207, 3, -72.5f), V(-201, 3, -78), V(-200, 3, -92)); t.p[t.p.Length - 1] = t.p[0]; t.closed = true; add(t.Finish()); t.limit = 60; float l = t.Nearest(V(-243, 0, -97), out _); best = 1e9f; for (float q = l - 14; q < l + 14; q += .5f) { var p = t.At(q, out _); var d2 = DitchB - DitchA; var z2 = new Vector2(p.x, p.z) - DitchA; float w = Mathf.Abs(d2.x * z2.y - d2.y * z2.x) / d2.magnitude; if (w < best) { best = w; l = q; } } Log = l; t.bridges.Add(new Vector2(l - 5.2f, l + 5.2f));
        join("praia", "usina", -110, -68, -1, 0); join("beiramar", "canavial", -155, -262, 0, 1); join("usina", "canavial", -185, -62.9f, 0, -1);
    }
    /// The barns keep the places they had before these roads were there.
    public static bool Keep(Vector3 q) { foreach (var id in new[] { "usina", "ponte", "canavial", "parque" }) { float d; Roads.Get(id).Nearest(q, out d); if (d < 22) return true; } return false; }
    /// The old mill's barn stays exactly where it was: its stretch of the Serra road, distance and side.
    public static void Mill(out float s, out float d, out int side) { var r = Roads.Get("serra"); float q; var p = new Vector3(-486.14f, 0, -21.95f); s = r.Nearest(p, out q); d = q - r.half; side = (r.Beside(s, q) - p).sqrMagnitude < 400 && new Vector2(r.Beside(s, q).x - p.x, r.Beside(s, q).z - p.z).magnitude < 4 ? 1 : -1; }
    /// Distance along the lap of the middle of the log bridge.
    public static float Log;

    public static void Names(Action<string, string, string, float, float, float> pl)
    {
        pl("vapito", "Vila do Apito", "população: 0, uma galinha e uma dúvida", O.x - 2, O.z + 6, 52); pl("barro", "Pista do Barro", "lave o carro depois. ou não", -240, -112, 58); pl("vale", "Vale do Apito", "o eco daqui responde com atraso", -300, -85, 122);
    }
}
