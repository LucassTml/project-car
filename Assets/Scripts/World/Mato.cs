using System;
using System.Collections.Generic;
using UnityEngine;

/// The forest round the Vila do Apito: the clearing in the west, the stone on the hill, the pump beside the stream, three old oil lamps. Only what the missions need. Acts in MatoActs.cs, the tall one in Vulto.cs, words in Story/MatoTalk.cs.
public static class Mato
{
    /// The clearing where the hen stopped. Level ground, trees all round, gaps where somebody could stand.
    public static readonly Vector2 Clear2 = new Vector2(-377, -1); public const float ClearY = 18, ClearR = 13;
    public static Vector3 G(float x, float z, float up = 0) { return new Vector3(x, Land.Y(x, z) + up, z); }
    public static Vector3 Clareira { get { return G(Clear2.x, Clear2.y); } }
    /// The big stone on the hill north of the chapel: one sees the whole village from there.
    public static Vector3 Pedra { get { return G(-327, 45); } }
    /// The pump stands beside the Estrada do Riacho, before the wooden bridge.
    public static Vector3 Pump { get { return G(-379.5f, -26.5f); } } public const float PumpYaw = 180;
    /// Lamp posts: behind the store under the mound, on the hill, in the clearing.
    public static Vector3 Lamp(int i) { return i == 0 ? G(-326, 6.5f) : i == 1 ? G(-324.2f, 41.5f) : G(Clear2.x + 1.5f, Clear2.y + 1); }
    static readonly float[] LampYaw = { 180, 200, 90 };
    /// Where it can stand: round the clearing, always between two trunks, always with free sight from the middle.
    public static Vector3 Gap(int i) { float a = (i * 45 + 22) * Mathf.Deg2Rad; return G(Clear2.x + Mathf.Sin(a) * 13.9f, Clear2.y + Mathf.Cos(a) * 13.9f); } public const int Gaps = 8;
    public static bool Used(float x, float z) { return new Vector2(x - Clear2.x, z - Clear2.y).sqrMagnitude < 23 * 23 || new Vector2(x + 327, z - 45).sqrMagnitude < 90 || new Vector2(x + 379.5f, z + 26.5f).sqrMagnitude < 36 || x > -340 && x < -308 && z > 4 && z < 46; } // the open slope between the stone and the village: one sees every house
    static float S(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    public static float Shape(float x, float z, float y) { float d = new Vector2(x - Clear2.x, z - Clear2.y).magnitude; if (d < ClearR + 13) y = Mathf.Lerp(ClearY, y, S((d - ClearR) / 13)); return y; }

    public static void Plan()
    {
        var a = Region.New("clareira", Clear2.x, Clear2.y, 26, 210); a.cell = 40; var st = a.st;
        a.Do(() =>
        { // the ring: two rows of trunks with eight gaps, thicker behind
            for (int i = 0; i < 8; i++) foreach (var q in new[] { new Vector3(-15, 16.6f, .95f), new Vector3(-9.5f, 20.2f, 1.2f), new Vector3(9.5f, 19.6f, 1.15f), new Vector3(14.5f, 17.2f, 1), new Vector3(1.5f, 24.6f, 1.35f) }) { float ang = (i * 45 + 22 + q.x + Town.R(-1.2f, 1.2f)) * Mathf.Deg2Rad, r = q.y + Town.R(-.4f, .6f), x = Clear2.x + Mathf.Sin(ang) * r, z = Clear2.y + Mathf.Cos(ang) * r; if (Land.RoadDist(x, z) < 6 || Land.StreamDist(x, z) < 4) continue; Trunk(st, G(x, z, -.25f), q.z * Town.R(.9f, 1.15f), i * 5 + (int)(q.x + 20)); }
        });
        a.Do(() => { for (int i = 0; i < 40; i++) { float an = Town.R(0, 6.28f), r = 6 + Mathf.Sqrt(Town.R(0, 1)) * 17; var p = G(Clear2.x + Mathf.Sin(an) * r, Clear2.y + Mathf.Cos(an) * r, -.06f); if (Land.RoadDist(p.x, p.z) < 5) continue; Deco.Put(i % 3 == 0 ? "fern" : "grass", st, p, Town.R(0, 360), Town.R(.8f, 1.5f)); } Bits.Rock(st, G(Clear2.x - 8, Clear2.y + .4f), .9f); Kit.Cyl(st, G(Clear2.x - 3.4f, Clear2.y - 5.2f, .22f), .24f, 2.6f, Kit.Pbr("wooden_planks", .8f, Kit.Hex("6a5846")), new Vector3(0, 34, 90), true, 9); });
        a.Do(() => MatoLife.Make(a));
        var b = Region.New("pedra", -327, 45, 10, 260); b.Do(() => { Bits.Rock(b.st, G(-328.5f, 46, -.2f), 3.6f); Bits.Rock(b.st, G(-331.4f, 43.4f), 1.4f); Bits.Rock(b.st, G(-325.6f, 49.6f), 1.1f); LampPost(b, 1); });
        var c = Region.New("bomba", Pump.x, Pump.z, 8, 150); c.Do(() => { var n = Kit.Node(c.st, Pump, "bomba", new Vector3(0, PumpYaw, 0)).transform; Kit.Model("Models/world/mato_bomba", n, Vector3.zero); Deco.Col(n, new Vector3(-.1f, .45f, .02f), new Vector3(1.4f, .9f, .6f)); Deco.Put("fern", n, new Vector3(-1.2f, -.1f, -.5f), 40, 1.1f); }); var d = Region.New("lampiao0", Lamp(0).x, Lamp(0).z, 4, 120); d.Do(() => LampPost(d, 0));
    }
    /// A bare, straight trunk with branches only high up: the sight between them stays free.
    static void Trunk(Transform st, Vector3 at, float s, int k)
    {
        Bits.Wild(st, at, k % 3 == 0 ? 1 : k % 3 == 1 ? 2 : 0, s * 1.15f, true); var m = Buildings.M(k % 4 == 0 ? "4a3d33" : "3f342c", .06f); if (k % 2 == 0) { var p = at + Quaternion.Euler(0, k * 71, 0) * Vector3.forward * 1.1f; p.y = Land.Y(p.x, p.z) - .2f; float h = 5.4f * s; Kit.Cyl(st, p + Vector3.up * h / 2, .085f * s, h, m, new Vector3((k * 13 % 7 - 3) * 1.1f, k * 40, (k * 7 % 9 - 4) * 1.1f), true, 7); }
    }
    public static readonly GameObject[] Lit = new GameObject[3];
    public static void LampPost(Region.Area a, int i)
    {
        var p = Lamp(i); Kit.Model("Models/world/mato_lampiao", a.st, p, LampYaw[i], 1.15f); Deco.Col(a.st, p + Vector3.up * .9f, new Vector3(.18f, 1.9f, .18f)); var n = Kit.Node(a.dyn, p, "chama", new Vector3(0, LampYaw[i], 0)); var q = Flame; Kit.Ball(n.transform, q, new Vector3(.024f, .06f, .024f), Kit.Glow(Kit.Hex("ffb648"), 3.4f)); Kit.Lamp(n.transform, q + Vector3.up * .05f, Kit.Hex("ffa860"), 9, 1.4f); n.SetActive(false); Lit[i] = n; n.AddComponent<Flick>();
    }
    /// The flame, from the foot of the post.
    static readonly Vector3 Flame = new Vector3(.023f, 1.72f, -.31f);
    class Flick : MonoBehaviour { Light l; void Start() { l = GetComponentInChildren<Light>(); } void Update() { if (l) l.intensity = 1.1f + Mathf.PerlinNoise(Time.time * 6, transform.position.x) * .5f; } }
    /// Light and dark of the three lamps, asked now and then.
    public static void Lamps()
    {
        bool night = Game.I.hour >= 19 || Game.I.hour < 5; bool after = Quests.Done("mt_neblina"); for (int i = 0; i < 3; i++) if (Lit[i]) { bool on = night && (after || Quests.IsActive("mt_neblina") && Story.Has("mt_luz" + i)); if (Lit[i].activeSelf != on) Lit[i].SetActive(on); }
    }
    /// Is the player somewhere in the valley's forest or village?
    public static bool Here { get { return Quests.Near(ValeVila.Praca, 110); } }
    /// No arrows inside: the map knows the village, and only until the player is there.
    public static Vector3? Veil(Vector3? t)
    {
        if (t == null) return null; var c = ValeVila.Praca; if ((t.Value - ValeMist.Hook).sqrMagnitude < 9) return null; if (new Vector2(t.Value.x - c.x, t.Value.z - c.z).magnitude > 125) return t; return Here ? (Vector3?)null : c + Vector3.up * 1.5f;
    }
    /// Takes the arrows out of every step of a mission.
    public static void Quiet(Quest q) { foreach (var s in q.steps) { var at = s.at; string npc = s.npc; if (at != null) s.at = () => Veil(at()); else if (npc != null) s.at = () => { var n = Missions.Where(npc); return n == null ? n : Veil(n.Value + Vector3.up * 1.75f); }; } }
}

/// What the forest does by itself: the lamps, the footprints that stay, the silence.
public class MatoLife : MonoBehaviour
{
    static Transform prints; float t; public static void Make(Region.Area a) { var m = Kit.Node(a.dyn, Vector3.zero, "MatoLife").AddComponent<MatoLife>(); prints = Kit.Node(m.transform, Vector3.zero, "pes").transform; Foot(prints, FootAt(0), 62); Foot(prints, FootAt(1), 66); prints.gameObject.SetActive(false); Mato.LampPost(a, 2); }
    /// Two prints, three metres apart. There is no third.
    public static Vector3 FootAt(int i) { return Mato.G(Mato.Clear2.x - 4.2f + i * 2.7f, Mato.Clear2.y + 3.2f + i * 1.3f, .015f); }
    static void Foot(Transform p, Vector3 at, float yaw)
    {
        var g = Kit.Node(p, at, "pe", new Vector3(0, yaw, 0)).transform; var m = Kit.Mat(Kit.Hex("1d150e"), .45f); Kit.Ball(g, new Vector3(0, 0, -.17f), new Vector3(.12f, .02f, .15f), m); Kit.Ball(g, new Vector3(.012f, 0, .0f), new Vector3(.075f, .018f, .34f), m); Kit.Ball(g, new Vector3(0, 0, .17f), new Vector3(.13f, .02f, .14f), m); for (int i = 0; i < 5; i++) Kit.Ball(g, new Vector3(-.055f + i * .028f, 0, .30f - Mathf.Abs(i - 1) * .018f), new Vector3(.022f, .018f, .12f - i * .009f), m, new Vector3(0, (i - 2) * 5, 0));
    }
    public static bool Prints { get { return Story.Has("mt_pes"); } }
    void Update() { if ((t -= Time.deltaTime) > 0) return; t = .5f; Mato.Lamps(); if (prints && prints.gameObject.activeSelf != Prints) prints.gameObject.SetActive(Prints); }
}

/// Sounds of the forest, computed once: a hen that calls, a hum without a source.
public static class MatoSound
{
    static AudioClip cluck, hum, breath; static AudioClip Clip(string n, float sec, Func<float, float> f) { int hz = 22050, N = (int)(sec * hz); var d = new float[N]; for (int i = 0; i < N; i++) d[i] = Mathf.Clamp(f(i / (float)hz), -1, 1); var c = AudioClip.Create(n, N, 1, hz, false); c.SetData(d, 0); return c; }
    static float N01(int i) { return Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.547f, 1) * 2 - 1; }
    static AudioSource Src(AudioClip c, Vector3 at, float vol, float min, float far, bool loop) { var g = new GameObject("mato_som"); g.transform.position = at; var a = g.AddComponent<AudioSource>(); a.clip = c; a.spatialBlend = 1; a.minDistance = min; a.maxDistance = far; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; a.volume = vol * Settings.SfxVol; a.loop = loop; a.Play(); if (!loop) UnityEngine.Object.Destroy(g, c.length + .2f); return a; }
    /// Co-co-có... CÓ! Several short nasal notes, the last one long and high.
    public static void Cluck(Vector3 at)
    {
        if (!cluck) { float[] s = { 0, .19f, .37f, .53f }, l = { .09f, .085f, .09f, .30f }, f0 = { 470, 455, 480, 640 }; cluck = Clip("coco", .95f, t => { float o = 0; for (int i = 0; i < 4; i++) { float u = t - s[i]; if (u < 0 || u > l[i]) continue; float k = u / l[i], f = f0[i] * (1 + .22f * Mathf.Sin(k * 3.1f) - .18f * k), e = Mathf.Sin(Mathf.PI * Mathf.Pow(k, .6f)), ph = u * f * 6.2832f; o += e * (.42f * Mathf.Sin(ph) + .34f * Mathf.Sin(ph * 2 + .4f) + .3f * Mathf.Sin(ph * 3) + .16f * Mathf.Sin(ph * 5) + .10f * N01((int)(t * 22050))) * .6f; } return o; }); }
        Src(cluck, at, .85f, 5, 75, false).pitch = UnityEngine.Random.Range(.95f, 1.06f);
    }
    /// Low, almost a feeling. Beats slowly against itself.
    public static AudioSource Hum(Vector3 at, float vol) { if (!hum) hum = Clip("zumbido", 8, t => { float k = 6.2832f * t; return .33f * Mathf.Sin(k * 55) + .30f * Mathf.Sin(k * 55.5f) + .18f * Mathf.Sin(k * 82.5f + Mathf.Sin(k * .25f)) + .10f * Mathf.Sin(k * 110) * (1 + Mathf.Sin(k * .125f * 3)) * .5f; }); return Src(hum, at, vol, 14, 90, true); }
    /// One long breath out, far too long.
    public static void Breath(Vector3 at) { if (!breath) { float lp = 0, l2 = 0; breath = Clip("sopro", 4.2f, t => { float e = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 4.2f)); lp += (N01((int)(t * 22050) * 7 + 3) - lp) * (.05f + .05f * e); l2 += (lp - l2) * .4f; return l2 * e * e * 2.2f; }); } Src(breath, at, .7f, 9, 60, false); }
}
