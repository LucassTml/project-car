using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The radio stations of the region, one genre each, and one that plays everything. The boombox in the workshop, the car radios and the PC share them.
public static class Radio
{
    public class St { public string id, name, freq, sub; public string[] songs; }
    public class Song { public string file, title, by; }
    static readonly Dictionary<string, Song> songs = new Dictionary<string, Song>(); static St[] all;
    static void S(string f, string t, string by) { songs[f] = new Song { file = f, title = t, by = by }; }
    static St N(string id, string name, string freq, string sub, params string[] s) { return new St { id = id, name = name, freq = freq, sub = sub, songs = s }; }
    public static St[] All
    {
        get
        {
            if (all != null) return all; const string R = "Rádio Vila";
            S("gr_raspberry", "Raspberry Jam", "congusbongus"); S("gr_factory", "Rhythm Factory", "Zane Little Music"); S("gr_garden", "Rhythm Garden", "congusbongus"); S("gr_wednesday", "Wednesday Night", "Zane Little Music"); S("gr_disco", "Funky Disco Beats", "Fupi"); S("nt_cruiser", "Midnight Cruiser", "Zane Little Music"); S("nt_synth", "Synthwave", "G_P");
            S("rk_ransom", "Rock City Ransom", "Ragnar Random"); S("rk_spike", "Last Spike", "Ragnar Random"); S("rk_downtown", "Downtown Destruction", "Ragnar Random"); S("rk_sawit", "I Swear I Saw It", "yd"); S("bl_jazzy", "Jazzy Blues", "LushoGames"); S("bl_blues", "Blues", "Spring Spring"); S("bl_icy", "Icy Cold Blues", "Spring Spring"); S("bl_mister", "Mister Blues", "iamoneabe"); S("bl_mocha", "Mocha Frapp", "Pro Sensory");
            S("bs_shop", "Buy Something!", "CleytonKauffman"); S("bs_mustard", "Which Brand of Mustard Shall I Buy", "congusbongus"); S("bs_ladada", "LaDaDa Guitar", "Pro Sensory"); S("rg_reggae", "Reggae", "Pro Sensory"); S("lf_loop", "Lofi Hip Hop Loop", "omfgdude"); S("lf_hiphop", "Lofi Hip Hop", "omfgdude"); S("lf_chill", "Chill Lofi", "omfgdude"); S("lf_happy", "Poor, But Happy", "HoliznaCC0"); S("lf_blue", "Blue Skies", "HoliznaCC0"); S("lf_puppy", "Puppy Love", "HoliznaCC0");
            foreach (var q in Sfx.Songs) if (!songs.ContainsKey(q[0])) S(q[0], q[1], R);
            var l = new List<St> { N("bossa", "Bossa 88,3", "88,3", "bossa, samba e violão", "bossa_tarde", "bs_shop", "samba_lounge", "bs_mustard", "bs_ladada"), N("groove", "Groove 91,7", "91,7", "funk e disco de baile", "gr_raspberry", "gr_factory", "gr_disco", "gr_garden", "gr_wednesday"), N("rock", "Rock da Graxa 94,5", "94,5", "guitarra alta, ajuda a soltar parafuso", "rk_ransom", "rk_sawit", "rk_downtown", "rk_spike"), N("blues", "Boteco Blues 97,1", "97,1", "blues e jazz de balcão", "bl_mister", "bl_jazzy", "bl_blues", "bl_mocha", "bl_icy", "jazz_cassino"),
                N("lofi", "Turno da Noite 100,9", "100,9", "lo-fi para trabalhar devagar", "lf_happy", "lf_hiphop", "lofi_oficina", "lf_blue", "lf_loop", "lf_puppy", "lf_chill"), N("neon", "Avenida 103,3", "103,3", "synth e city pop para dirigir", "nt_synth", "city_pop", "nt_cruiser", "future_funk", "phonk_corrida", "eurobeat_turbo"), N("praia", "Maré 105,7", "105,7", "reggae e mar", "rg_reggae", "praia_dub", "mar_calmo"), N("forro", "Serra Forró 107,5", "107,5", "sanfona, zabumba e poeira", "forro_radio", "arraial") };
            l.Insert(0, N("vila", "Rádio Vila 98,7", "98,7", "de tudo um pouco, muda a cada música", l.SelectMany(x => x.songs).ToArray())); return all = l.ToArray();
        }
    }
    public static Song Get(string file) { var a = All; Song s; return songs.TryGetValue(file, out s) ? s : new Song { file = file, title = file, by = "" }; }
    public static IEnumerable<Song> Songs { get { return All.Skip(1).SelectMany(x => x.songs).Select(Get); } }

    // ---- the boombox in the workshop: on from the first day, changes the genre with every song unless a station is chosen
    [System.Serializable] class D { public bool on = true; public int st; } static D d = new D(); public static RadioPlayer Box;
    public static int Station { get { return d.on ? d.st : -1; } set { d.on = value >= 0; if (value >= 0) d.st = value; if (Box) Box.Tune(Station); } }
    public static void Persist() { SaveGame.Register("radio", () => JsonUtility.ToJson(d), t => { d = string.IsNullOrEmpty(t) ? new D() : JsonUtility.FromJson<D>(t); if (Box) Box.Tune(Station); }); }
}

/// Plays one station from one place in the world, song after song in mixed order, never the same genre twice in a row on the mixed station.
public class RadioPlayer : MonoBehaviour
{
    AudioSource src; int st = -1; readonly List<string> queue = new List<string>(); string now, last = ""; bool loading; float vol = 1, fade; public float volume = 1, hold; float shownAt = -99; int ticket;
    public Radio.Song Now { get { return now == null ? null : Radio.Get(now); } } public int StationNow { get { return st; } } public bool Playing { get { return src && src.isPlaying; } } public float Shown { get { return Time.unscaledTime - shownAt; } }
    public static RadioPlayer On(Transform at, Vector3 pos, float near, float far) { var g = Kit.Node(at, pos, "radio_som"); var p = g.AddComponent<RadioPlayer>(); p.src = g.AddComponent<AudioSource>(); p.src.playOnAwake = false; p.src.spatialBlend = .85f; p.src.dopplerLevel = 0; p.src.rolloffMode = AudioRolloffMode.Linear; p.src.minDistance = near; p.src.maxDistance = far; p.src.volume = 0; return p; }
    public void Tune(int station) { if (station == st && (station < 0 || now != null)) return; st = station; queue.Clear(); ticket++; loading = false; fade = 0; now = null; if (src) { src.Stop(); src.clip = null; } }
    public void Next() { if (st < 0) return; ticket++; loading = false; fade = 0; if (src) { src.Stop(); src.clip = null; } now = null; }
    string Pick()
    {
        var s = Radio.All[Mathf.Clamp(st, 0, Radio.All.Length - 1)]; if (queue.Count == 0) { queue.AddRange(s.songs.OrderBy(x => Random.value)); if (queue.Count > 1 && queue[0] == last) { queue.RemoveAt(0); queue.Add(last); } } string pre = last.Length > 2 ? last.Substring(0, 2) : "";
        int i = 0; if (st == 0) for (int k = 0; k < queue.Count; k++) if (!queue[k].StartsWith(pre)) { i = k; break; } var r = queue[i]; queue.RemoveAt(i); return last = r;
    }
    void Update()
    {
        if (!src) return; float dt = Time.unscaledDeltaTime; if (st < 0) return; bool near = Game.I && Game.I.player && (Game.I.player.transform.position - transform.position).sqrMagnitude < (src.maxDistance + 6) * (src.maxDistance + 6); if (now == null) { if (near && !loading && (hold -= dt) < 0) StartCoroutine(Play(Pick())); return; }
        bool mute = this == Radio.Box && Jukebox.PcOn; fade = Mathf.MoveTowards(fade, mute ? 0 : 1, dt * .7f); src.volume = fade * vol * volume * Settings.Music * Settings.RadioVol; if (!loading && !AudioListener.pause && !src.isPlaying) { now = null; hold = 1.2f; } else if (!near && src.isPlaying && src.clip && src.time > src.clip.length - 2) { now = null; hold = 1; }
    }
    IEnumerator Play(string file)
    {
        loading = true; int my = ++ticket; now = file; var r = Resources.LoadAsync<AudioClip>("Audio/music/" + file); yield return r; if (my != ticket) yield break; loading = false; var c = r.asset as AudioClip; if (!c) { Debug.LogError("no song " + file); now = null; hold = 5; yield break; } src.clip = c; vol = 1; fade = 0; src.volume = 0; src.Play(); shownAt = Time.unscaledTime;
    }
}

/// The panel of the boombox: stations, next song, volume.
public class RadioPanel : IPanel
{
    readonly float t0 = Time.unscaledTime; public void OnClose() { Settings.Save(); }
    public void Draw()
    {
        float k = UI.Pop(t0); var o = GUI.color; GUI.color = new Color(1, 1, 1, k); var r = new Rect(460, 150 + (1 - k) * 30, 1000, 780); UI.CreamPanel(r); UI.T(new Rect(r.x + 50, r.y + 26, 700, 56), "Rádio da oficina", UI.PaperH, 40); if (UI.Close(r)) { Game.I.Close(); GUI.color = o; return; } int cur = Radio.Station;
        for (int i = 0; i < Radio.All.Length; i++) { var s = Radio.All[i]; var q = new Rect(r.x + 50 + i % 2 * 456, r.y + 100 + i / 2 * 96, 444, 86); bool on = i == cur; UI.Chip(q, on ? new Color(1, .82f, .42f, .85f) : new Color(1, 1, 1, .55f + .25f * UI.Hover(q)), 14); UI.T(new Rect(q.x + 20, q.y + 10, 340, 34), s.name, UI.PaperH, 24, TextAnchor.MiddleLeft); UI.T(new Rect(q.x + 20, q.y + 44, 410, 30), s.sub, UI.PaperS, 18, TextAnchor.MiddleLeft); if (on) UI.Icon(new Rect(q.xMax - 54, q.y + 22, 40, 40), "volume_up", UI.Plum, 30); if (UI.Hit(q)) Radio.Station = i; }
        var w = new Rect(r.x + 506, r.y + 100 + 4 * 96, 444, 86); UI.Chip(w, cur < 0 ? new Color(1, .82f, .42f, .85f) : new Color(1, 1, 1, .55f + .25f * UI.Hover(w)), 14); UI.T(new Rect(w.x + 20, w.y, 380, 86), "Desligar", UI.PaperH, 24, TextAnchor.MiddleLeft); if (UI.Hit(w)) Radio.Station = -1;
        float y = r.y + 600; var n = Radio.Box ? Radio.Box.Now : null; UI.T(new Rect(r.x + 50, y, 620, 34), cur < 0 ? "Silêncio na oficina." : n == null ? "Procurando a próxima..." : "Tocando: <b>" + n.title + "</b>" + (n.by != "" ? ", de " + n.by : ""), UI.Paper, 23); if (UI.Button(new Rect(r.xMax - 290, y - 10, 240, 54), "Próxima", false, cur >= 0, "skip_next", 20) && Radio.Box) Radio.Box.Next(); y += 70; UI.T(new Rect(r.x + 50, y, 200, 44), "Volume do rádio", UI.Paper, 22, TextAnchor.MiddleLeft); Settings.RadioVol = UI.Slider(new Rect(r.x + 270, y, 560, 44), Settings.RadioVol, 0, 1.5f); UI.T(new Rect(r.xMax - 150, y, 100, 44), Mathf.RoundToInt(Settings.RadioVol * 100) + "%", UI.Paper, 22, TextAnchor.MiddleRight); GUI.color = o;
    }
}
