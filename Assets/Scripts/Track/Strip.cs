using System.Collections.Generic;
using UnityEngine;

/// Creative mode: four kilometres of dead straight road far from everything, to find out how fast a car really is. Times start by themselves when the car leaves the line.
public class Strip : MonoBehaviour
{
    public static readonly Vector3 Start_ = new Vector3(-1950, 0, -2600); const float Len = 4000, W = 26; public static Strip I;
    static readonly float[] Marks = { 201, 402, 1000, 2000, 3000 }; readonly float[] when = new float[5], trap = new float[5]; float t, t100, t200, top, best; bool armed, going; Car car; GUIStyle big;
    public static void Build()
    {
        if (I) return; var g = new GameObject("Retao"); I = g.AddComponent<Strip>(); var r = g.transform; r.position = Start_; var asphalt = Kit.Pbr("asphalt_track", 5, Kit.Hex("b9b6bd"), 1); var grass = Kit.Pbr("sparse_grass", 6, Kit.Hex("c9d8a0"), .6f); var white = Kit.Mat(Kit.Hex("f2f0ea"), .3f); var pink = Kit.Glow(Kit.Hex("ff5fa8"), 1.8f); var steel = Kit.Mat(Kit.Hex("a9adb5"), .5f, .7f); var dark = Kit.Mat(Kit.Hex("1b1a20"), .5f);
        for (int i = 0; i < 11; i++) { float x = -150 + i * 400 + 200; Kit.Box(r, new Vector3(x, -.12f, 0), new Vector3(400, .2f, 560), grass); Kit.Box(r, new Vector3(x, -.02f, 0), new Vector3(400, .1f, W), asphalt); }
        var S = Kit.Node(r, Vector3.zero, "marcas").transform; for (float x = 0; x < Len; x += 20) Kit.Box(S, new Vector3(x + 5, .036f, 0), new Vector3(8, .008f, .22f), white, false); foreach (float z in new[] { -W / 2 + .5f, W / 2 - .5f }) for (int i = 0; i < 41; i++) Kit.Box(S, new Vector3(i * 100, .036f, z), new Vector3(100, .008f, .2f), white, false);
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 41; i++) Kit.Box(r, new Vector3(i * 100 - 40, .55f, s * (W / 2 + 1.6f)), new Vector3(100, .34f, .12f), steel);
        for (int i = 0; i <= 40; i++) { float x = i * 100; foreach (float s in new[] { -1f, 1f }) { Kit.Box(S, new Vector3(x, .5f, s * (W / 2 + 1.75f)), new Vector3(.14f, 1, .14f), steel, false); if (i % 2 == 0) { Kit.Box(S, new Vector3(x, 1.9f, s * (W / 2 + 3)), new Vector3(.1f, 3.8f, .1f), steel, false); Kit.Box(S, new Vector3(x, 3.2f, s * (W / 2 + 3)), new Vector3(.08f, 1.2f, 2.6f), dark, false); } } if (i % 2 == 0) foreach (float s in new[] { -1f, 1f }) Kit.Text(r, new Vector3(x - .06f, 3.2f, s * (W / 2 + 3)), x >= 1000 ? (x / 1000).ToString("0.0") + " km" : x.ToString("0") + " m", .62f, Color.white, new Vector3(0, 90, 0)); }
        foreach (float x in new[] { 0f, 402, 1000, 2000, 3000, 4000 }) { foreach (float s in new[] { -1f, 1f }) Kit.Box(S, new Vector3(x, 3.4f, s * (W / 2 + 2.2f)), new Vector3(.5f, 6.8f, .5f), dark, false); Kit.Box(S, new Vector3(x, 6.9f, 0), new Vector3(.7f, 1.4f, W + 5), dark, false); Kit.Box(S, new Vector3(x - .37f, 6.14f, 0), new Vector3(.05f, .08f, W + 5), pink, false); Kit.Box(S, new Vector3(x, .038f, 0), new Vector3(.6f, .01f, W - 1), white, false); Kit.Text(r, new Vector3(x - .38f, 6.95f, 0), x == 0 ? "LARGADA" : x == 4000 ? "FIM" : x.ToString("0") + " m", 1.1f, Color.white, new Vector3(0, 90, 0)); }
        var rng = new System.Random(4); var tr = Kit.Node(r, Vector3.zero, "arvores").transform; var leaf = new[] { Kit.Mat(Kit.Hex("4f8f3a"), .1f), Kit.Mat(Kit.Hex("6aa544"), .1f), Kit.Mat(Kit.Hex("e58ab8"), .1f) }; var bark = Kit.Mat(Kit.Hex("5c4636"), .1f); for (int i = 0; i < 190; i++) { float x = -100 + (float)rng.NextDouble() * 4200, z = (rng.Next(2) * 2 - 1) * (30 + (float)rng.NextDouble() * 110), h = 3 + (float)rng.NextDouble() * 3; Kit.Cyl(tr, new Vector3(x, h / 2, z), .16f, h, bark, null, false, 6); Kit.Ball(tr, new Vector3(x, h + .8f, z), new Vector3(3.2f, 2.4f, 3.2f) * (.8f + (float)rng.NextDouble() * .6f), leaf[rng.Next(12) == 0 ? 2 : rng.Next(2)]); }
        Town.Merge(S, 400); Town.Merge(tr, 400);
    }
    public static void Go() { Build(); Creative.To(Start_ + new Vector3(-6, 0, -4), 90); if (I) I.Reset_(); }
    void Reset_() { armed = true; going = false; t = t100 = t200 = top = 0; for (int i = 0; i < 5; i++) when[i] = trap[i] = 0; }
    void Update()
    {
        var p = Game.I.player; var c = p ? p.car : null; if (!c || Mathf.Abs(c.transform.position.z - Start_.z) > 60 || c.transform.position.x < Start_.x - 160) { car = null; return; } if (c != car) { car = c; Reset_(); } float x = c.transform.position.x - Start_.x, v = Mathf.Abs(c.speed) * 3.6f;
        if (v < .6f && going) { if (top > best) best = top; armed = true; going = false; } if (armed && v > 1.5f) { Reset_(); armed = false; going = true; x0 = x; } if (!going) return; t += Time.deltaTime; top = Mathf.Max(top, v); if (t100 == 0 && v >= 100) t100 = t; if (t200 == 0 && v >= 200) t200 = t; float d = Mathf.Abs(x - x0); for (int i = 0; i < 5; i++) if (when[i] == 0 && d >= Marks[i]) { when[i] = t; trap[i] = v; Sfx.Play("coin", .5f); }
    }
    float x0; static string F(float v) { return v > 0 ? v.ToString("F2") + " s" : "--"; }
    void OnGUI()
    {
        if (!car || Game.I.panel != null || Game.I.paused || Hud.Hide || Event.current.type != EventType.Repaint) return; UI.Begin(); GUI.depth = 2; var r = new Rect(1572, 640, 320, 316); UI.Soft(r); UI.T(new Rect(r.x + 18, r.y + 8, 300, 34), "RETÃO DE TESTE", UI.H3, 24, TextAnchor.MiddleLeft, UI.Pink); float y = r.y + 46; System.Action<string, string> L = (a, b) => { UI.T(new Rect(r.x + 18, y, 150, 28), a, UI.H3, 21, TextAnchor.MiddleLeft, Kit.Hex("b9b0c0")); UI.T(new Rect(r.x + 130, y, 186, 28), b, UI.H3, 22, TextAnchor.MiddleRight, UI.Cream); y += 27; };
        L("0 a 100", F(t100)); L("0 a 200", F(t200)); for (int i = 0; i < 4; i++) L(Marks[i].ToString("0") + " m", when[i] > 0 ? F(when[i]) + "  " + trap[i].ToString("F0") : "--"); L("máxima", top.ToString("F0") + " km/h"); L("recorde", Mathf.Max(best, top).ToString("F0") + " km/h"); UI.T(new Rect(r.x + 18, y + 2, 300, 24), going ? t.ToString("F1") + " s" : "Pare e arranque para medir de novo", UI.Tiny, 16, TextAnchor.MiddleLeft);
    }
}
