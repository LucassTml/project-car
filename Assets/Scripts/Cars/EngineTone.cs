using System.Collections.Generic;
using UnityEngine;

/// Engine loops made from single exhaust pulses: every cylinder slightly different, uneven spacing for the boxer, a deeper pipe for big engines. Two recordings (low and high revs) are cross-faded.
static class EngineTone
{
    public const float Low = 1400, High = 4200; const int SR = 32000; static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>();
    /// Bikes rev higher: their recordings are made at proportionally higher revs.
    public static float Scale(EngineSpec s) { return s.arch == "S" ? 6000 / s.redline : 1; }
    public static AudioClip Get(EngineSpec s, bool high)
    {
        string kind = s.arch == "B" ? "b4" : s.arch == "S" ? s.n == 1 ? "s1" : s.n == 2 ? "s2" : "s4" : s.arch == "V" ? "v8" : s.n > 5 ? "i6" : s.disp < 1.25f || s.redline > 6800 ? "i4s" : "i4"; var rc = Resources.Load<AudioClip>("Audio/engine/" + kind + (high ? "_high" : "_low")); if (!rc && kind == "v8") rc = Resources.Load<AudioClip>("Audio/engine/i6" + (high ? "_high" : "_low")); if (rc) return rc;
        string key = s.id + high; AudioClip c; if (made.TryGetValue(key, out c) && c) return c; var rng = new System.Random(key.GetHashCode()); float rpm = (high ? High : Low) / Scale(s), cyc = 120 / rpm; int cycles = high ? 12 : 5, n = (int)(cyc * cycles * SR); var d = new float[n]; float pipe = Mathf.Lerp(148, 62, Mathf.InverseLerp(.1f, 4, s.disp)), body = Mathf.Lerp(620, 240, Mathf.InverseLerp(.1f, 4, s.disp)); if (s.arch == "B") { pipe = 96; body = 410; }
        var amp = new float[s.n]; var off = new float[s.n]; for (int i = 0; i < s.n; i++) { amp[i] = .82f + .36f * (float)rng.NextDouble(); off[i] = ((float)rng.NextDouble() - .5f) * .05f + (s.arch == "B" && i % 2 == 1 ? .13f : 0) + (s.n == 2 && i == 1 ? .06f : 0); }
        float dec = high ? 95 : 58; for (int y = -2; y < cycles; y++) for (int i = 0; i < s.n; i++)
            {
                float t0 = (y + (i + off[i]) / s.n) * cyc, a = amp[i] * (.94f + .12f * (float)rng.NextDouble()); int i0 = (int)(t0 * SR), len = (int)(SR * (high ? .05f : .09f)); float lp = 0; for (int k = 0; k < len; k++) { int q = i0 + k; float t = k / (float)SR; lp += ((float)rng.NextDouble() * 2 - 1 - lp) * .22f; if (q < 0) continue; float e = Mathf.Exp(-t * dec) * Mathf.Min(1, t * 1500); d[((q % n) + n) % n] += a * e * (Mathf.Sin(6.2832f * pipe * t * (1 + .25f * Mathf.Exp(-t * 80))) + .45f * Mathf.Sin(6.2832f * body * t) * Mathf.Exp(-t * 60) + .55f * lp + (s.arch == "B" ? .22f * Mathf.Sin(6.2832f * 1250 * t) * Mathf.Exp(-t * 180) : 0)); }
            }
        float mx = 0, m = 0; foreach (var x in d) m += x / n; for (int i = 0; i < n; i++) { d[i] -= m; mx = Mathf.Max(mx, Mathf.Abs(d[i])); } for (int i = 0; i < n; i++) { float x = d[i] / mx * 1.7f; d[i] = x / (1 + Mathf.Abs(x)) * 1.25f; }
        c = AudioClip.Create("engine_" + key, n, 1, SR, false); c.SetData(d, 0); return made[key] = c;
    }
}
