using System.Collections.Generic;
using UnityEngine;

/// Recorded Japanese voices (Kokoro-82M, generated offline by Tools/voice_ja.py from Resources/Voice/_jp/<id>.txt): Resources/Voice/<id>/<key>. Subtitles stay Portuguese.
/// Lines are stored as l_<hash of the Portuguese text>, reactions as happy1, think1, surprised1, sad1, laugh1, angry1, hi1...
public static class Voice
{
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); static AudioSource flat, cur; static string lastEmo; static float lastT;
    public static string Key(string text) { uint h = 2166136261; foreach (var b in System.Text.Encoding.UTF8.GetBytes(text)) h = (h ^ b) * 16777619; return "l_" + h.ToString("x8"); }
    public static void Forget() { clips.Clear(); }
    public static AudioClip Clip(string id, string key) { if (id == "hana" && Quem.Now.voice != "") { id = Quem.Now.voice; key = Quem.VoiceKey(id, key); } string k = id + "/" + key; AudioClip c; if (!clips.TryGetValue(k, out c)) { string o; c = Resources.Load<AudioClip>("Voice/" + k); if (!c && Girl.VoiceOf.TryGetValue(id, out o)) c = Clip(o, key); clips[k] = c; } return c; }
    public static bool Exists(string id, string key) { return Clip(id, key); }
    /// Plays a clip on a person (their mouth follows it) or flat when g is null. Returns its length, 0 if there is none.
    public static float Play(string id, string key, Girl g = null, float vol = 1)
    {
        var c = Clip(id, key); if (!c) return 0; Stop(); AudioSource a;
        if (g) { a = g.voice; if (!a) { a = g.gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = .75f; a.minDistance = 2.5f; a.maxDistance = 18; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; g.voice = a; } }
        else { if (!flat) { flat = Game.I.gameObject.AddComponent<AudioSource>(); flat.spatialBlend = 0; flat.playOnAwake = false; } a = flat; }
        a.clip = c; a.volume = vol * Settings.Voice; a.pitch = 1; a.Play(); cur = a; return c.length;
    }
    public static float Emote(string id, string emo, Girl g = null) { string k = emo == "n" || emo == "fun" ? "happy" : emo == "shy" ? "think" : emo; int n = Random.Range(1, 3); float l = Play(id, k + n, g); return l > 0 ? l : Play(id, k + "1", g); }
    /// Voice for a dialogue line: the recording if there is one, otherwise now and then a short reaction. Returns the length of a full recording only.
    public static float Say(string id, Line l, Girl g)
    {
        Stop(); if (id == "nar") return 0; float len = Play(id, Key(l.text), g); if (len > 0) { lastEmo = null; return len; }
        string e = id + l.emo; if (l.emo != "n" && (e != lastEmo || Time.unscaledTime - lastT > 25)) { lastEmo = e; lastT = Time.unscaledTime; Emote(id, l.emo, g); } else Sfx.Play("talk", .5f); return 0;
    }
    /// Short spontaneous exclamation, e.g. Voice.React("hana", "fit"). Hana knows: fit tight start stall drop throw lift found money win eat hurt tired go happy laugh think surprised sad angry hi bye; everybody else the last nine.
    /// Never interrupts a talking person and never spams: at most one per person every `cool` seconds and the same kind only every 3 x cool. Returns the length (0 = kept quiet).
    public static float React(string id, string kind, Girl g = null, float chance = 1, float cool = 7, float vol = .8f)
    {
        if (Settings.Voice <= .01f || Random.value > chance || cur && cur.isPlaying || TalkPanel.Cur != null || !Game.I || Game.I.title) return 0; float now = Time.unscaledTime, t; string k = id + "/" + kind; if (nextBy.TryGetValue(id, out t) && now < t || nextBy.TryGetValue(k, out t) && now < t) return 0;
        int n = 0; while (n < 4 && Exists(id, kind + (n + 1))) n++; if (n == 0) return 0; int o; lastVar.TryGetValue(k, out o); int v = Random.Range(1, n + 1); if (n > 1 && v == o) v = v % n + 1; lastVar[k] = v; nextBy[id] = now + cool; nextBy[k] = now + cool * 3; return Play(id, kind + v, g, vol);
    }
    /// Hana comments on what happens in the game by herself (the cool-down keeps it rare).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Listen() { StoryBus.OnEvent -= Heard; StoryBus.OnEvent += Heard; }
    static void Heard(string e, float v)
    {
        if (e.StartsWith("fit:")) React("hana", "fit", null, .3f, 12); else if (e.StartsWith("first_start:")) React("hana", "start"); else if (e.StartsWith("race_finish:")) React("hana", v == 1 ? "win" : v <= 3 ? "happy" : "sad");
        else if (e.StartsWith("job_done:") || e == "slot_jackpot" || e == "roulette_win" || e == "blackjack_natural") React("hana", "money", null, .7f); else if (e == "dog_pet") React("hana", "laugh", null, .5f, 12); else if (e.StartsWith("arcade_record:")) React("hana", "happy");
    }
    static readonly Dictionary<string, float> nextBy = new Dictionary<string, float>(); static readonly Dictionary<string, int> lastVar = new Dictionary<string, int>();
    public static void Stop() { if (cur) cur.Stop(); cur = null; }
}
