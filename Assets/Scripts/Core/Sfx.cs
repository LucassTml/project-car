using System;
using System.Collections.Generic;
using UnityEngine;

/// Recorded effects from Resources/Audio/sfx (several takes each) with synthesised ones as fallback. Outdoor sounds are muffled away while the player is indoors.
public class Sfx : MonoBehaviour
{
    const int SR = 32000; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); static AudioSource ui; static Sfx I; static System.Random rng = new System.Random(4);
    static float N() { return (float)rng.NextDouble() * 2 - 1; }
    static float S(float f, float t) { return Mathf.Sin(2 * Mathf.PI * f * t); }
    static float Sq(float f, float t) { return Mathf.Repeat(f * t, 1) < .5f ? 1 : -1; }
    static float Saw(float f, float t) { return Mathf.Repeat(f * t, 1) * 2 - 1; }

    static void Add(string n, float len, Func<float, float> f, bool loop = false)
    {
        int c = (int)(len * SR); var d = new float[c]; for (int i = 0; i < c; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1, 1);
        if (!loop) { int k = Mathf.Min(200, c / 4); for (int i = 0; i < k; i++) d[c - 1 - i] *= i / (float)k; }
        var a = AudioClip.Create(n, c, 1, SR, false); a.SetData(d, 0); clips[n] = a;
    }
    /// More loops: start_slow belt_squeal bearing_hum vacuum_hiss brake_grind brake_squeal tappet rod_knock ping exhaust_leak cv_click boil fuel_pump turbo_spool gear_whine wheel_hum nitro. One-shots: hand_up hand_down key_on key_off engine_off start_click gear_grind blowoff xp_start xp_ding xp_error xp_click mail paper door_garage cash_big (Tools/car_sounds.py)
    /// Names: click error cash coin talk pickup drop bolt strip clunk snap explode backfire pop spin tick win lose card chips door box splash bark horn eat crank idle(loop) knock(loop) fire(loop) hiss(loop) skid(loop) rain birds(loop) crickets(loop) reel shutter
    public static void Init(GameObject host)
    {
        I = host.AddComponent<Sfx>(); ui = host.AddComponent<AudioSource>(); ui.spatialBlend = 0; ui.ignoreListenerPause = true;
        float lp = 0, lp2 = 0;
        Add("click", .05f, t => S(900, t) * Mathf.Exp(-t * 90) * .4f);
        Add("error", .25f, t => Sq(t < .12f ? 220 : 165, t) * .16f * Mathf.Exp(-t * 6));
        Add("cash", .5f, t => (S(1320, t) * Mathf.Exp(-t * 9) + (t > .09f ? S(1760, t) * Mathf.Exp(-(t - .09f) * 8) : 0) + N() * Mathf.Exp(-t * 60) * .5f) * .35f);
        Add("coin", .35f, t => (S(1976, t) * (t < .07f ? 1 : 0) + (t >= .07f ? S(2637, t) * Mathf.Exp(-(t - .07f) * 11) : 0)) * .3f);
        Add("talk", .22f, t => S(520 + 160 * Mathf.Sin(t * 55), t) * Mathf.Sin(t / .22f * Mathf.PI) * .16f);
        Add("pickup", .12f, t => (S(300 + t * 1800, t) * .3f + N() * .1f) * Mathf.Exp(-t * 22));
        Add("drop", .2f, t => { lp = Mathf.Lerp(lp, N(), .15f); return (lp * 1.6f + S(90, t)) * Mathf.Exp(-t * 26) * .7f; });
        Add("bolt", .09f, t => (S(2300, t) * .3f + N() * .5f) * Mathf.Exp(-Mathf.Repeat(t, .045f) * 160) * .5f);
        Add("strip", .3f, t => (Saw(170 + 60 * S(30, t), t) * .4f + N() * .4f) * Mathf.Exp(-t * 9) * .7f);
        Add("clunk", .3f, t => (S(140, t) + S(233, t) * .6f + S(611, t) * .3f + N() * .3f * Mathf.Exp(-t * 60)) * Mathf.Exp(-t * 16) * .5f);
        Add("snap", .25f, t => (N() * Mathf.Exp(-t * 70) + S(1200 - t * 2000, t) * Mathf.Exp(-t * 25) * .5f) * .8f);
        Add("explode", 2.2f, t => { lp = Mathf.Lerp(lp, N(), Mathf.Lerp(.5f, .03f, Mathf.Clamp01(t * 1.4f))); return (lp * 2.6f * Mathf.Exp(-t * 2.1f) + S(48 - t * 10, t) * Mathf.Exp(-t * 3) + (t < .3f ? S(900, t) * Mathf.Exp(-t * 14) * .4f : 0)) * .95f; });
        Add("backfire", .4f, t => { lp = Mathf.Lerp(lp, N(), .35f); return (lp * 2.2f + S(80, t) * .8f) * Mathf.Exp(-t * 15); });
        Add("pop", .15f, t => S(500 + t * 3500, t) * Mathf.Exp(-t * 20) * .35f);
        Add("tick", .025f, t => (S(2600, t) + N() * .4f) * Mathf.Exp(-t * 220) * .4f);
        Add("detector", .09f, t => (S(980, t) + S(1960, t) * .3f) * Mathf.Sin(Mathf.Clamp01(t / .09f) * Mathf.PI) * .35f);
        Add("spin", 1.6f, t => { lp2 = Mathf.Lerp(lp2, N(), .08f); return lp2 * 1.5f * (1 - t / 1.8f) * (.7f + .3f * S(14 * (1.3f - t * .6f), t)); });
        Add("reel", .12f, t => (S(180, t) + S(420, t) * .5f) * Mathf.Exp(-t * 34) * .5f);
        float[] win = { 523, 659, 784, 1047, 784, 1047, 1319 }; Add("win", 1.1f, t => { int i = Mathf.Min(6, (int)(t / .11f)); float u = t - i * .11f; return (Sq(win[i], t) * .12f + S(win[i], t) * .22f) * Mathf.Exp(-u * (i == 6 ? 4 : 7)); });
        float[] fe = { 784, 988, 1175, 1568 }; Add("feat", 1.5f, t => { float v = 0; for (int i = 0; i < 4; i++) { float u = t - i * .085f; if (u < 0) continue; v += (S(fe[i], u) * .5f + S(fe[i] * 2.01f, u) * .22f + S(fe[i] * 3.98f, u) * .10f * Mathf.Exp(-u * 9)) * Mathf.Exp(-u * (i == 3 ? 3.2f : 6)) * Mathf.Clamp01(u * 260); } return v * .26f; });
        Add("lose", .7f, t => S(t < .2f ? 392 : t < .4f ? 330 : 262, t) * .22f * Mathf.Exp(-Mathf.Repeat(t, .2f) * 5));
        Add("card", .09f, t => N() * Mathf.Sin(t / .09f * Mathf.PI) * .28f);
        Add("chips", .2f, t => (S(3100, t) + S(4270, t)) * Mathf.Exp(-Mathf.Repeat(t, .055f) * 95) * .2f);
        Add("door", .5f, t => { lp = Mathf.Lerp(lp, N(), .1f); return S(120 + 40 * S(6, t), t) * .1f * Mathf.Sin(t / .5f * Mathf.PI) + (t > .4f ? lp * 2 * Mathf.Exp(-(t - .4f) * 40) : 0); });
        Add("shutter", 1.4f, t => N() * .3f * Mathf.Exp(-Mathf.Repeat(t, .07f) * 60) * Mathf.Sin(t / 1.4f * Mathf.PI));
        Add("box", .4f, t => { lp = Mathf.Lerp(lp, N(), .4f); return lp * (Mathf.Repeat(t * 9, 1) < .6f ? .7f : .2f) * Mathf.Exp(-t * 4); });
        Add("splash", .9f, t => { lp = Mathf.Lerp(lp, N(), .22f); return lp * .7f * (.6f + .4f * S(11 + 5 * S(3, t), t)); });
        Add("bark", .28f, t => (Saw(330 - t * 420, t) * .5f + N() * .2f) * Mathf.Sin(Mathf.Clamp01(t / .2f) * Mathf.PI) * .6f);
        Add("croak", .46f, t => { float u = t < .17f ? t / .17f : (t - .2f) / .24f, e = u < 0 || u > 1 ? 0 : Mathf.Sin(u * Mathf.PI), f = t < .17f ? 760 : 940 + 260 * u; return (S(f, t) * .6f + S(f * 2.02f, t) * .35f + Sq(f * .5f, t) * .12f) * Mathf.Pow(.5f + .5f * S(t < .17f ? 52 : 68, t), 2) * e * .75f; });
        Add("horn", .5f, t => (Sq(415, t) + Sq(523, t)) * .16f * Mathf.Clamp01((.5f - t) * 20));
        Add("eat", .5f, t => N() * .35f * Mathf.Exp(-Mathf.Repeat(t, .16f) * 34));
        Add("crank", .24f, t => { lp = Mathf.Lerp(lp, N(), .2f); return (Saw(95 + 25 * S(8.33f, t), t) * .35f + lp * .5f) * (.65f + .35f * S(8.33f, t)); }, true);
        // engine: four soft pulses per loop at a base of 25 firing events per second
        Add("idle", .16f, t => { float p = Mathf.Repeat(t * 25, 1); lp = Mathf.Lerp(lp, N(), .12f); return (Mathf.Exp(-p * 5) * S(62.5f, t) * .9f + S(125, t) * .22f + S(50, t) * .35f + lp * .35f * Mathf.Exp(-p * 3)) * .75f; }, true);
        Add("knock", .16f, t => (S(700, t) + S(1330, t) * .6f) * Mathf.Exp(-Mathf.Repeat(t, .08f) * 85) * .8f, true);
        Add("fire", 1f, t => { lp = Mathf.Lerp(lp, N(), .06f); return lp * 1.7f + (rng.NextDouble() < .0012 ? N() : 0); }, true);
        Add("hydraulic", 1f, t => { lp = Mathf.Lerp(lp, N(), .06f); return (S(98, t) * .16f + S(196, t) * .10f + S(294, t) * .05f) * (.9f + .1f * S(12, t)) + lp * .22f; }, true);
        Add("scrub", .8f, t => { lp = Mathf.Lerp(lp, N(), .35f); float k = Mathf.Repeat(t, .2f) / .2f; return (N() - lp) * (.10f + .22f * Mathf.Pow(Mathf.Sin(k * Mathf.PI), 2)); }, true);
        Add("hiss", 1f, t => { lp = Mathf.Lerp(lp, N(), .7f); return (N() - lp) * .35f; }, true);
        Add("skid", .4f, t => (Saw(620 + 25 * S(5, t), t) * .12f + N() * .16f), true);
        Add("birds", .1f, t => 0, true); Add("crickets", .1f, t => 0, true); // silent: Soundscape plays the noise of each place now
        LoadBank(); FadeIn(); host.AddComponent<Soundscape>(); host.AddComponent<Jukebox>();
    }
    static readonly Dictionary<string, List<AudioClip>> takes = new Dictionary<string, List<AudioClip>>(); static readonly Dictionary<string, float> lastAt = new Dictionary<string, float>(); static readonly Dictionary<string, int> lastTake = new Dictionary<string, int>();
    static void LoadBank()
    {
        takes.Clear(); foreach (var c in Resources.LoadAll<AudioClip>("Audio/sfx")) { string k = c.name.Substring(0, c.name.LastIndexOf('_')); List<AudioClip> l; if (!takes.TryGetValue(k, out l)) takes[k] = l = new List<AudioClip>(); l.Add(c); }
        foreach (var c in Resources.LoadAll<AudioClip>("Audio/engine")) clips[c.name] = c; foreach (var c in Resources.LoadAll<AudioClip>("Audio/loops")) clips[c.name] = c;
    }
    public static AudioClip Clip(string n) { List<AudioClip> l; if (takes.TryGetValue(n, out l)) { int k = l.Count == 1 ? 0 : UnityEngine.Random.Range(0, l.Count), o; if (l.Count > 1 && lastTake.TryGetValue(n, out o) && o == k) k = (k + 1) % l.Count; lastTake[n] = k; return l[k]; } AudioClip c; if (clips.TryGetValue(n, out c)) return c; string r; if (!old.TryGetValue(n, out r)) r = n; c = Resources.Load<AudioClip>("Audio/music/" + r); if (!c) c = Resources.Load<AudioClip>("Audio/amb/" + r); clips[n] = c; return c; }
    /// Songs and place noise are loaded when first asked for. Old names still work.
    static readonly Dictionary<string, string> old = new Dictionary<string, string> { { "bossa", "bossa_tarde" }, { "funk", "future_funk" }, { "jpop", "city_pop" }, { "rain", "chuva" } };
    /// All songs with a name for the radio display.
    public static readonly string[][] Songs = { new[] { "bossa_tarde", "Bossa da Tarde" }, new[] { "samba_lounge", "Samba no Lounge" }, new[] { "city_pop", "Avenida Neon" }, new[] { "lofi_oficina", "Graxa e Chuva" }, new[] { "future_funk", "Fita Cassete" }, new[] { "phonk_corrida", "Marcha Fantasma" }, new[] { "eurobeat_turbo", "Turbo no Coração" }, new[] { "piano_noite", "Rua Vazia" }, new[] { "jazz_cassino", "Meia-noite na Roleta" }, new[] { "forro_radio", "Forró do Radiador" }, new[] { "praia_dub", "Maré Mansa" } };
    /// The same effect never stacks up into a loud burst.
    static bool Soon(string n, float gap = .045f) { float t, now = Time.unscaledTime; if (lastAt.TryGetValue(n, out t) && now - t < gap && now >= t) return true; lastAt[n] = now; return false; }
    /// 1 = the player hears the street, 0 = inside a building. Smoothed. Multiply the volume of traffic, birds, crowds... with it.
    public static float Street = 1; static float master = 0, masterTo = 1;
    /// Everything starts silent and comes in softly (start-up, loading, leaving the menu).
    public static void FadeIn(float from = 0) { master = from; AudioListener.volume = master * Settings.Master; }
    void Update()
    {
        bool quiet = !Boot.Ready; master = Mathf.MoveTowards(master, quiet ? 0 : masterTo, Time.unscaledDeltaTime * (quiet ? 4 : .55f)); if (!Settings.Testing) AudioListener.volume = master * master * Settings.Master;
        var g = Game.I; float to = 1; if (g && g.player && g.player.cam && !g.title) to = Gfx.Inside(g.player.cam.transform.position) ? 0 : 1; Street = Mathf.MoveTowards(Street, to, Time.unscaledDeltaTime * 2.2f);
    }
    static AudioSource[] pit; static int pi;
    public static void Play(string n, float vol = 1, float pitch = 1) { if (!ui || Soon("u" + n)) return; var c = Clip(n); if (!c) return; if (Mathf.Abs(pitch - 1) < .01f) { ui.PlayOneShot(c, vol * .8f * Settings.SfxVol); return; } if (pit == null || !pit[0]) { pit = new AudioSource[4]; for (int i = 0; i < 4; i++) { pit[i] = I.gameObject.AddComponent<AudioSource>(); pit[i].ignoreListenerPause = true; } } var a = pit[pi++ % 4]; a.pitch = pitch; a.PlayOneShot(c, vol * .8f * Settings.SfxVol); }
    public static void At(string n, Vector3 p, float vol = 1, float pitch = 1)
    { if (Soon("w" + n)) return; var c = Clip(n); if (!c) return; var g = new GameObject("sfx_" + n); g.transform.position = p; var a = g.AddComponent<AudioSource>(); a.clip = c; a.volume = vol * Settings.SfxVol; a.pitch = pitch; a.spatialBlend = 1; a.minDistance = 1.6f; a.maxDistance = 45; a.rolloffMode = AudioRolloffMode.Custom; a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Fall); a.dopplerLevel = 0; a.Play(); Destroy(g, c.length / Mathf.Max(.1f, pitch) + .1f); }
    /// Natural fall-off: quick near the source, a long quiet tail.
    public static readonly AnimationCurve Fall = new AnimationCurve(new Keyframe(0, 1, 0, -1), new Keyframe(.06f, .72f), new Keyframe(.2f, .28f), new Keyframe(.5f, .07f), new Keyframe(1, 0));
    /// Looping 3D source; set volume to 0 to mute.
    public static AudioSource Loop(string n, Transform parent, Vector3 pos, float vol = 1, float maxDist = 40)
    { var g = Kit.Node(parent, pos, "loop_" + n); var a = g.AddComponent<AudioSource>(); a.clip = Clip(n); a.loop = true; a.volume = vol; a.spatialBlend = 1; a.minDistance = 2.5f; a.maxDistance = maxDist; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; a.Play(); return a; }
}
