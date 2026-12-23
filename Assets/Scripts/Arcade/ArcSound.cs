using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// Chip sounds and procedurally composed chiptunes for the arcade. Everything is synthesised.
public static class ArcSound
{
    const int SR = 22050; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static float Sq(float p, float d = .5f) { return Mathf.Repeat(p, 1) < d ? 1 : -1; } static float Tri(float p) { return Mathf.Abs(Mathf.Repeat(p, 1) * 4 - 2) - 1; }
    static AudioClip Make(string n, float len, Func<float, float> f) { int c = (int)(len * SR); var d = new float[c]; for (int i = 0; i < c; i++) d[i] = Mathf.Clamp(f(i / (float)SR) * Mathf.Clamp01((c - i) / 200f), -1, 1); var a = AudioClip.Create(n, c, 1, SR, false); a.SetData(d, 0); return a; }
    /// coin jump duck item hit die shot boom power ui move lock line level perfect miss go beep crash
    public static AudioClip Get(string n)
    {
        AudioClip c; if (clips.TryGetValue(n, out c)) return c; var r = new System.Random(3); Func<float> N = () => (float)r.NextDouble() * 2 - 1; float ph = 0; Func<float, float> P = f => ph += f / SR; float hold = 0; int hc = 0;
        switch (n)
        {
            case "coin": c = Make(n, .35f, t => Sq(P(t < .07f ? 988 : 1319)) * .18f * Mathf.Exp(-t * 6)); break; case "jump": c = Make(n, .18f, t => Sq(P(260 + t * 2600), .3f) * .16f * Mathf.Exp(-t * 9)); break; case "duck": c = Make(n, .1f, t => Sq(P(300 - t * 1600), .3f) * .13f); break;
            case "item": c = Make(n, .16f, t => Sq(P(t < .05f ? 880 : t < .1f ? 1175 : 1568), .25f) * .15f * Mathf.Exp(-t * 7)); break; case "hit": c = Make(n, .25f, t => (N() * .3f + Sq(P(180 - t * 400)) * .2f) * Mathf.Exp(-t * 12)); break; case "die": c = Make(n, .9f, t => Sq(P(520 * Mathf.Pow(.18f, t)) + .1f * Mathf.Sin(t * 60)) * .2f * (1 - t / .9f)); break;
            case "shot": c = Make(n, .09f, t => Sq(P(1500 - t * 12000), .3f) * .09f); break; case "boom": c = Make(n, .4f, t => { if (++hc > 2 + t * 30) { hc = 0; hold = N(); } return hold * .32f * Mathf.Exp(-t * 8); }); break; case "crash": c = Make(n, .7f, t => { if (++hc > 4 + t * 40) { hc = 0; hold = N(); } return hold * .4f * Mathf.Exp(-t * 4.5f); }); break;
            case "power": c = Make(n, .5f, t => Sq(P(440 * Mathf.Pow(2, Mathf.Floor(t / .05f) * 2 / 12f)), .25f) * .15f * (1 - t * 1.6f)); break; case "ui": c = Make(n, .06f, t => Sq(P(700)) * .12f); break; case "move": c = Make(n, .03f, t => Sq(P(420), .3f) * .1f); break; case "lock": c = Make(n, .1f, t => (Tri(P(150 - t * 500)) * .4f + N() * .08f) * Mathf.Exp(-t * 20)); break;
            case "line": c = Make(n, .4f, t => (Sq(P(523 * Mathf.Pow(2, Mathf.Floor(t / .06f) * 4 / 12f)), .5f) * .14f) * Mathf.Exp(-t * 4)); break; case "level": c = Make(n, .8f, t => { float[] a = { 523, 659, 784, 1047, 784, 1047 }; return Sq(P(a[Mathf.Min(5, (int)(t / .1f))]), .25f) * .15f * Mathf.Clamp01((.8f - t) * 4); }); break;
            case "perfect": c = Make(n, .12f, t => (Sq(P(1760), .2f) * .1f + N() * .06f) * Mathf.Exp(-t * 26)); break; case "miss": c = Make(n, .12f, t => Sq(P(130), .5f) * .14f * Mathf.Exp(-t * 16)); break; case "go": c = Make(n, .5f, t => Sq(P(1047), .5f) * .16f * Mathf.Exp(-t * 4)); break; default: c = Make(n, .16f, t => Sq(P(523), .5f) * .15f * Mathf.Exp(-t * 6)); break;
        }
        return clips[n] = c;
    }
    public static void Play(AudioSource s, string n, float v = 1) { if (s && s.isActiveAndEnabled) s.PlayOneShot(Get(n), v); }

    // ---------- composer ----------
    public class Song { public string name; public float bpm; public int bars, seed, style; public int[] prog; public bool minor; public int root = 57; public float[] data; public readonly List<Vector2> lead = new List<Vector2>(); /* x = beat, y = midi note */ public AudioClip clip; Task job; public float Length { get { return bars * 4 * 60 / bpm; } } public float Beat { get { return 60 / bpm; } }
        public void Prepare() { if (job == null && !clip) job = Task.Run(() => Compose(this)); }
        public bool Ready { get { if (clip) return true; Prepare(); if (!job.IsCompleted) return false; if (job.Exception != null) { Debug.LogException(job.Exception); return true; } clip = AudioClip.Create(name, data.Length, 1, SR, false); clip.SetData(data, 0); data = null; return true; } } }
    static readonly int[] MAJ = { 0, 2, 4, 5, 7, 9, 11 }, MIN = { 0, 2, 3, 5, 7, 8, 10 };
    static float Hz(float m) { return 440 * Mathf.Pow(2, (m - 69) / 12f); }
    static int Deg(Song s, int d) { var sc = s.minor ? MIN : MAJ; int o = Mathf.FloorToInt(d / 7f); return s.root + o * 12 + sc[d - o * 7]; }
    /// Styles: 0 eurobeat (racer), 1 samba-pop, 2 funk carioca, 3 dreamy space, 4 puzzle march
    static void Compose(Song s)
    {
        var r = new System.Random(s.seed); float bt = 60 / s.bpm; int n = (int)(s.bars * 4 * bt * SR); var o = new float[n];
        // a two-bar motif in eighths, answered and varied (A A' B A)
        int[][] rh = { new[] { 1, 0, 1, 1, 0, 1, 1, 0 }, new[] { 1, 0, 0, 1, 0, 0, 1, 0 }, new[] { 1, 1, 0, 1, 1, 0, 1, 1 }, new[] { 1, 0, 1, 0, 1, 1, 1, 0 }, new[] { 1, 0, 0, 1, 1, 0, 1, 1 } }; var motif = new int[3][]; var rhy = new int[3][]; for (int m = 0; m < 3; m++) { motif[m] = new int[16]; rhy[m] = new int[16]; var a = rh[r.Next(rh.Length)]; var b = rh[r.Next(rh.Length)]; int d = new[] { 4, 7, 9 }[m]; for (int i = 0; i < 16; i++) { rhy[m][i] = i < 8 ? a[i] : b[i - 8]; d += r.Next(-2, 3); d = Mathf.Clamp(d, 2 + m, 11 + m); motif[m][i] = d; } }
        Action<float, float, Func<float, float, float>> Note = (t0, len, f) => { int i0 = (int)(t0 * SR), c = (int)(len * SR); for (int i = 0; i < c && i0 + i < n; i++) o[i0 + i] += f(i / (float)SR, i / (float)c); };
        for (int bar = 0; bar < s.bars; bar++)
        {
            int ch = s.prog[bar % s.prog.Length]; float t0 = bar * 4 * bt; int sec = bar / 4 % 4 == 2 ? 1 : bar / 4 % 4 == 3 ? 2 : 0; bool intro = bar < 2;
            // drums
            for (int q = 0; q < 16; q++)
            {
                float t = t0 + q * bt / 4; bool kick = s.style == 0 || s.style == 4 ? q % 4 == 0 : s.style == 1 ? q == 0 || q == 3 || q == 6 || q == 8 || q == 11 || q == 14 : s.style == 2 ? q == 0 || q == 3 || q == 6 || q == 10 || q == 12 : q % 8 == 0; bool snare = s.style == 2 ? q == 4 || q == 7 || q == 12 || q == 15 : q % 8 == 4; int hat = s.style == 1 ? 1 : s.style == 0 ? (q % 4 == 2 ? 2 : 0) : q % 2 == 0 ? 1 : 0;
                if (kick) Note(t, .13f, (u, k) => Mathf.Sin(6.283f * (48 * u + 7 * (1 - Mathf.Exp(-u * 45)))) * .34f * (1 - k)); if (snare && !intro) { var nr = new System.Random(q + bar); Note(t, .1f, (u, k) => ((float)nr.NextDouble() * 2 - 1) * .17f * (1 - k) * (1 - k)); } if (hat > 0) { var nr = new System.Random(q); Note(t, .03f * hat, (u, k) => ((float)nr.NextDouble() * 2 - 1) * .055f * (1 - k)); }
            }
            // bass
            for (int e = 0; e < 8; e++) { if (s.style == 1 && (e == 1 || e == 4) || s.style == 2 && e % 2 == 1 || s.style == 3 && e % 4 != 0) continue; float f = Hz(Deg(s, ch) - 24 + (s.style == 0 && e % 2 == 1 ? 12 : e == 6 ? 7 : 0)); Note(t0 + e * bt / 2, bt * (s.style == 3 ? 1.8f : .42f), (u, k) => Tri(f * u) * .26f * (1 - k * .5f)); }
            // chords: arpeggio in sixteenths
            if (!intro || s.style == 3) for (int q = 0; q < 16; q++) { float f = Hz(Deg(s, ch + new[] { 0, 2, 4, 7 }[(q * (s.style == 2 ? 3 : 1)) % 4])); float v = s.style == 1 && (q % 3 != 0) ? .018f : .036f; Note(t0 + q * bt / 4, bt * .22f, (u, k) => Sq(f * u, .25f) * v * (1 - k)); }
            // lead
            if (bar >= 2) for (int e = 0; e < 8; e++) { int i = bar % 2 * 8 + e; if (rhy[sec][i] == 0 && !(e == 0 && bar % 2 == 0)) continue; int d = motif[sec][i] + ch % 7 - (ch % 7 > 3 ? 7 : 0); if (e % 4 == 0) { int near = d, best = 99; foreach (int c in new[] { 0, 2, 4, 7, 9, 11 }) { int q = Mathf.Abs(ch % 7 + c - d); if (q < best) { best = q; near = ch % 7 + c; } } d = near; } int len = 1; while (e + len < 8 && rhy[sec][i + len] == 0) len++; float m = Deg(s, d), f = Hz(m + 12); s.lead.Add(new Vector2(bar * 4 + e * .5f, m)); float duty = s.style == 3 ? .5f : .25f; Note(t0 + e * bt / 2, bt * .5f * len * .92f, (u, k) => Sq(f * u + .004f * Mathf.Sin(u * 36) * f * .02f * Mathf.Clamp01(u * 5 - .6f), duty) * .085f * Mathf.Min(1, (1 - k) * 4) * Mathf.Exp(-u * 1.6f)); Note(t0 + e * bt / 2 + bt * .75f, bt * .4f * len, (u, k) => Sq(f * u, duty) * .022f * (1 - k)); }
        }
        for (int i = 0; i < n; i++) o[i] = Mathf.Clamp(o[i] * .85f, -1, 1); s.data = o;
    }
    public static readonly Dictionary<string, Song> Songs = new Dictionary<string, Song> {
        { "rodovia", new Song { name = "rodovia", bpm = 152, bars = 16, seed = 11, style = 0, minor = true, root = 57, prog = new[] { 0, 5, 6, 4, 0, 5, 3, 4 } } }, { "pastel", new Song { name = "pastel", bpm = 132, bars = 16, seed = 5, style = 1, root = 60, prog = new[] { 0, 5, 1, 4, 0, 5, 3, 4 } } }, { "pecas", new Song { name = "pecas", bpm = 126, bars = 16, seed = 23, style = 4, minor = true, root = 62, prog = new[] { 0, 3, 6, 2, 5, 1, 4, 0 } } }, { "capivara", new Song { name = "capivara", bpm = 140, bars = 16, seed = 31, style = 3, minor = true, root = 55, prog = new[] { 0, 0, 5, 6, 3, 3, 4, 4 } } }, { "batebate", new Song { name = "batebate", bpm = 144, bars = 16, seed = 8, style = 2, root = 58, prog = new[] { 0, 4, 5, 3 } } },
        { "d0", new Song { name = "Domingo na Laje", bpm = 112, bars = 28, seed = 42, style = 1, root = 60, prog = new[] { 0, 5, 3, 4 } } }, { "d1", new Song { name = "Funk do Carburador", bpm = 130, bars = 32, seed = 77, style = 2, minor = true, root = 57, prog = new[] { 0, 0, 5, 6 } } }, { "d2", new Song { name = "Drift Eterno 86", bpm = 158, bars = 40, seed = 86, style = 0, minor = true, root = 59, prog = new[] { 0, 5, 6, 2, 0, 5, 3, 4 } } } };
}
