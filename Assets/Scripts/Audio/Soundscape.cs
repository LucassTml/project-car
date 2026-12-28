using System.Collections.Generic;
using UnityEngine;

/// Background noise of the place the player is in: birds, crickets, wind, sea, woods, city, casino, crowd, workshop. Volume = Settings.Ambient. Outdoor sounds get dull and quiet indoors.
public class Soundscape : MonoBehaviour
{
    class Bed { public string id; public bool outdoor; public float want, vol; public AudioSource src; public AudioLowPassFilter lp; public bool asked; }
    static readonly string[] Out = { "dia", "noite", "vento", "mar", "cidade", "mata", "torcida" }, In_ = { "cassino", "oficina" }; readonly List<Bed> beds = new List<Bed>(); float next; public static Soundscape I; /// 0..1: the forest holds its breath (missions of the valley).
    public static float Hush;
    /// Where am I? Rectangles of rooms with their own sound, in x and z.
    public static bool InCasino(Vector3 p) { return p.x > 34 && p.x < 62 && p.z < -8 && p.z > -30 && p.y < 9; } public static bool InArcade(Vector3 p) { return p.x > 13 && p.x < 27 && p.z > 8 && p.z < 20 && p.y < 5; } public static bool InWorkshop(Vector3 p) { return Mathf.Abs(p.x) < 9 && p.z > 8 && p.z < 22 && p.y < 7; } public static bool InHouse(Vector3 p) { return p.x > -36 && p.x < -24 && p.z > 9 && p.z < 20 && p.y < 7; }
    /// 1 at the water, 0 far inland.
    public static float Sea(Vector3 p) { float dx = Mathf.Max(0, Mathf.Max(-470 - p.x, p.x + 130)), dz = Mathf.Max(0, p.z + 285); return Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dz * dz) / 130); }
    public static float Night(float h) { return Mathf.Clamp01(Mathf.Max((h - 17.8f) / 1.2f, (6 - h) / .8f)); }
    void Awake() { I = this; foreach (var s in Out) beds.Add(new Bed { id = s, outdoor = true }); foreach (var s in In_) beds.Add(new Bed { id = s }); }
    void Set(string id, float v) { foreach (var b in beds) if (b.id == id) { b.want = Mathf.Clamp01(v); return; } }
    void Think()
    {
        var g = Game.I; if (!g || !Boot.Ready) return; if (g.title || !g.player || !g.player.cam) { foreach (var b in beds) b.want = 0; Set("dia", .55f); return; }
        var p = g.player.cam.transform.position; float n = Night(g.hour), dry = 1 - .85f * Weather.Rain, sea = Sea(p), wood = Mathf.InverseLerp(90, 190, p.z) * Mathf.InverseLerp(-110, -210, p.x), high = Mathf.InverseLerp(25, 65, p.y), town = Mathf.Clamp01(1.5f - new Vector2(p.x, p.z).magnitude / 130) * (1 - sea), quiet = 1 - .75f * sea;
        Set("dia", (1 - n) * dry * quiet * (.85f - .45f * wood)); Set("noite", n * dry * quiet * .6f); Set("vento", .10f + .7f * high + .22f * sea + .45f * Weather.Rain); Set("mar", sea * sea); Set("mata", wood * (1 - .55f * n) * dry * .9f); Set("cidade", town * Mathf.Lerp(.55f, .3f, n)); Set("torcida", Race.I && Race.I.Racing ? .7f : 0);
        Set("cassino", InCasino(p) ? .9f : 0); Set("oficina", InWorkshop(p) ? .6f : 0);
    }
    void Update()
    {
        if ((next -= Time.unscaledDeltaTime) < 0) { next = .25f; Think(); } float dt = Time.unscaledDeltaTime, st = Sfx.Street, amb = Settings.Ambient * (1 - Hush);
        for (int i = 0; i < beds.Count; i++)
        {
            var b = beds[i]; float to = b.want * (b.outdoor ? Mathf.Lerp(.16f, 1, st) : 1); b.vol = Mathf.MoveTowards(b.vol, to, dt * .5f); if (b.vol < .004f && to < .004f || amb <= 0) { if (b.src && b.src.isPlaying) b.src.Pause(); continue; }
            if (!b.src) { if (b.asked) continue; b.asked = true; StartCoroutine(Load(b)); continue; } if (!b.src.isPlaying) b.src.Play(); b.src.volume = b.vol * amb; bool dull = b.outdoor && st < .98f; if (b.lp.enabled != dull) b.lp.enabled = dull; if (dull) b.lp.cutoffFrequency = Mathf.Lerp(650, 12000, st * st);
        }
    }
    System.Collections.IEnumerator Load(Bed b)
    {
        var r = Resources.LoadAsync<AudioClip>("Audio/amb/" + b.id); yield return r; var c = r.asset as AudioClip; if (!c) { Debug.LogError("no ambience " + b.id); yield break; } var g = new GameObject("amb_" + b.id); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); b.lp = g.AddComponent<AudioLowPassFilter>(); b.lp.enabled = false; a.clip = c; a.loop = true; a.spatialBlend = 0; a.volume = 0; a.playOnAwake = false; a.time = Random.value * c.length * .9f; b.src = a;
    }
    /// For the self-test: what is playing now.
    public string Info() { string s = ""; foreach (var b in beds) if (b.src && b.src.isPlaying) s += b.id + " " + b.src.volume.ToString("F2") + "  "; return s; }
}

/// Background songs. Every place has its own list; songs fade into each other when the place, the hour or the song changes. Volume = Settings.Music.
/// Outdoors there are long pauses between songs, and nothing plays while driving (an engine has to be heard) or while the car radio is on.
public class Jukebox : MonoBehaviour
{
    class Mood { public string id; public string[] songs; public float vol, gap; public int at = -1; } class Deck { public AudioSource src; public AudioLowPassFilter lp; public float fade, to, vol = 1; }
    static readonly Mood[] moods = {
        new Mood { id = "race", songs = new[] { "eurobeat_turbo", "phonk_corrida" }, vol = .8f }, new Mood { id = "casino", songs = new[] { "jazz_cassino", "samba_lounge", "bossa_tarde" }, vol = .55f }, new Mood { id = "arcade", songs = new[] { "future_funk", "city_pop", "eurobeat_turbo" }, vol = .42f },
        new Mood { id = "home", songs = new[] { "chuva_manha", "gatos", "piano_noite" }, vol = .36f, gap = 25 }, new Mood { id = "beach", songs = new[] { "mar_calmo", "praia_dub" }, vol = .30f, gap = 70 }, new Mood { id = "day", songs = new[] { "campo", "cha", "flores", "bossa_tarde", "planicie", "sidra" }, vol = .22f, gap = 120 }, new Mood { id = "night", songs = new[] { "agosto", "chuva_manha", "piano_noite" }, vol = .18f, gap = 140 } };
    readonly Deck[] deck = new Deck[2]; int cur; Mood mood; float think, wait, door; bool loading; public static Jukebox I;
    void Awake() { I = this; for (int i = 0; i < 2; i++) { var g = new GameObject("song" + i); g.transform.SetParent(transform, false); var d = deck[i] = new Deck(); d.src = g.AddComponent<AudioSource>(); d.lp = g.AddComponent<AudioLowPassFilter>(); d.lp.enabled = false; /* the filter needs a source first */ d.src.spatialBlend = 0; d.src.ignoreListenerPause = true; d.src.playOnAwake = false; d.src.volume = 0; d.src.priority = 10; } }
    /// Songs chosen on the shop PC: heard in and around the workshop.
    static readonly Mood pc = new Mood { id = "pc", songs = new[] { "lofi_oficina" }, vol = .34f, gap = 0 }; public static bool PcOn; /* the PC plays: the boombox keeps quiet */ public static string PcSong { get { return pc.songs[0]; } } public static void Pc(string song) { PcOn = song != null; if (song == null) return; if (pc.songs[0] != song) { pc.songs[0] = song; if (I && I.mood == pc) { I.mood = null; I.think = 0; foreach (var x in I.deck) x.to = 0; } } if (I) I.think = 0; } public float PcTime { get { var d = deck[cur]; return mood == pc && d.src.clip && d.src.isPlaying ? d.src.time : -1; } } public float PcLen { get { var d = deck[cur]; return d.src.clip ? d.src.clip.length : 1; } }
    static Mood Find(string id) { foreach (var m in moods) if (m.id == id) return m; return null; }
    Mood Want()
    {
        var g = Game.I; door = 1; if (!g || !Boot.Ready || g.title || !g.player || !g.player.cam) return null; if (Soundscape.Hush > .25f) return null; var pl = g.player; var p = pl.cam.transform.position; if (pl.car && pl.car.radio >= 0) return null; if (Race.I && Race.I.Racing) return Find("race"); if (pl.Driving || FestDirector.Loud) return null;
        if (Soundscape.InCasino(p)) return Find("casino"); if (Soundscape.InArcade(p)) return Find("arcade"); float dc = new Vector2(p.x - 48, p.z + 8).magnitude; if (dc < 13 && !Gfx.Inside(p)) { door = Mathf.Lerp(.5f, .1f, dc / 13); return Find("casino"); } // the band can be heard through the open door
        if (PcOn && new Vector2(p.x - 5, p.z - 17).magnitude < 15) return pc; if (Radio.Station >= 0 && Radio.Box && (Radio.Box.transform.position - p).magnitude < 20) return null; if (Soundscape.InHouse(p)) return Find("home"); if (Gfx.Inside(p)) return null; if (Soundscape.Sea(p) > .35f) return Find("beach"); return Find(Soundscape.Night(g.hour) > .5f ? "night" : "day");
    }
    void Update()
    {
        float dt = Time.unscaledDeltaTime; if ((think -= dt) < 0) { think = .3f; var w = Want(); if (w != mood) { mood = w; foreach (var x in deck) x.to = 0; wait = w == null ? 0 : w.gap > 0 ? 6 : .4f; } } var d = deck[cur];
        if (mood != null && !loading) { if (d.to <= 0) { wait -= dt; if (wait <= 0) StartCoroutine(Next(mood)); } else if (!d.src.isPlaying || d.src.clip && d.src.time > d.src.clip.length - 3.2f) { d.to = 0; wait = mood.gap; } }
        for (int i = 0; i < 2; i++) { var x = deck[i]; if (!x.src.clip) continue; x.fade = Mathf.MoveTowards(x.fade, x.to, dt * (x.to > x.fade ? .55f : .4f)); if (x.fade <= 0 && x.to <= 0) { if (x.src.isPlaying) x.src.Stop(); x.src.clip = null; continue; } float dr = mood != null && mood.id == "casino" ? door : 1; x.src.volume = x.fade * x.fade * x.vol * dr * Settings.Music; bool dull = dr < 1; if (x.lp.enabled != dull) x.lp.enabled = dull; if (dull) x.lp.cutoffFrequency = 300 + 1500 * dr; }
    }
    System.Collections.IEnumerator Next(Mood m)
    {
        loading = true; m.at = m.at < 0 ? (m.gap > 0 ? Random.Range(0, m.songs.Length) : 0) : (m.at + 1) % m.songs.Length; var r = Resources.LoadAsync<AudioClip>("Audio/music/" + m.songs[m.at]); yield return r; loading = false; var c = r.asset as AudioClip; if (!c) { Debug.LogError("no song " + m.songs[m.at]); wait = 30; yield break; } if (mood != m) yield break;
        cur = 1 - cur; var d = deck[cur]; d.src.clip = c; d.src.loop = false; d.vol = m.vol; d.fade = 0; d.to = 1; d.src.volume = 0; d.src.Play();
    }
    public string Info() { string s = "mood " + (mood == null ? "none" : mood.id); foreach (var d in deck) if (d.src.clip) s += "  " + d.src.clip.name + " " + d.src.volume.ToString("F2") + " t" + d.src.time.ToString("F0"); return s; }
}
