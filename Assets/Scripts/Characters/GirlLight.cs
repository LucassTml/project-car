using System.Collections.Generic;
using UnityEngine;

/// Feeds the toon shader: is the head in the sun, which lamps are near (one pass instead of one per lamp, and walls block them).
public partial class Girl
{
    static readonly List<Light> lamps = new List<Light>(); static Light sun; static float nextScan; static readonly int SunId = Shader.PropertyToID("_Sun"), LampsId = Shader.PropertyToID("_Lamps"), LP = Shader.PropertyToID("_LP"), LC = Shader.PropertyToID("_LC"), StudioId = Shader.PropertyToID("_Studio");
    MaterialPropertyBlock mpb; readonly Vector4[] lp = new Vector4[3], lc = new Vector4[3]; readonly Light[] slot = new Light[3]; readonly float[] fade = new float[3], block = new float[3]; float sunK = 1, sunT = 1, lightT; bool studio, lightDirty = true; Renderer[] rends;
    static void Scan() { nextScan = Time.time + 3; lamps.Clear(); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { if (!sun || l.intensity > sun.intensity) sun = l; } else lamps.Add(l); }
    void LightSetup() { mpb = new MaterialPropertyBlock(); rends = GetComponentsInChildren<SkinnedMeshRenderer>(true); foreach (var r in rends) if (r.name == "face") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lightT = Random.value * .3f; }
    static float Power(Light l, Vector3 p) { if (!l || !l.isActiveAndEnabled || l.intensity < .02f) return 0; var d = p - l.transform.position; float r = l.range, q = d.sqrMagnitude / (r * r); if (q >= 1) return 0; float x = 1 - q; x = x * x / (1 + 5 * q) * l.intensity * l.color.maxColorComponent; if (l.type == LightType.Spot) { float a = Vector3.Angle(l.transform.forward, d); x *= Mathf.Clamp01((l.spotAngle * .5f - a) / 8 + .5f); } return x; }
    void Lights(float dt)
    {
        if (studio) return; if (Time.time > nextScan || Time.time < nextScan - 4) Scan(); lightT -= dt; Vector3 h = B[Head].position + Vector3.up * .08f;
        if (lightT < 0)
        {
            lightT = lod == 0 ? .22f : lod == 1 ? .5f : 1.2f; if (sun && sun.isActiveAndEnabled && sun.intensity > .02f) { var to = -sun.transform.forward; sunT = Physics.Raycast(h + to * .3f, to, 70, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore) ? 0 : 1; } else sunT = 1;
            Light a = null, b = null, c = null; float pa = .012f, pb = .012f, pc = .012f; for (int i = 0; i < lamps.Count; i++) { var l = lamps[i]; if (!l) continue; float p = Power(l, h); if (p > pa) { c = b; pc = pb; b = a; pb = pa; a = l; pa = p; } else if (p > pb) { c = b; pc = pb; b = l; pb = p; } else if (p > pc) { c = l; pc = p; } }
            want[0] = a; want[1] = b; want[2] = c; lightDirty = true;
            for (int i = 0; i < 3; i++) if (slot[i]) { var o = slot[i].transform.position; var d = h - o; float m = d.magnitude; block[i] = m > .9f && Physics.Raycast(o + d / m * .35f, d / m, m - .8f, ~((1 << 2) | (1 << 9) | (1 << 11) | (1 << 20)), QueryTriggerInteraction.Ignore) ? .12f : 1; }
        }
        bool move = Mathf.Abs(sunK - sunT) > .004f; sunK = Mathf.MoveTowards(sunK, sunT, dt * 4);
        for (int i = 0; i < 3; i++)
        {
            bool keep = slot[i] && (slot[i] == want[0] || slot[i] == want[1] || slot[i] == want[2]); float g = keep ? block[i] : 0; if (Mathf.Abs(fade[i] - g) > .004f) { fade[i] = Mathf.MoveTowards(fade[i], g, dt * 3.5f); move = true; }
            if (!keep && fade[i] <= .01f) { slot[i] = null; for (int k = 0; k < 3; k++) if (want[k] && want[k] != slot[0] && want[k] != slot[1] && want[k] != slot[2]) { slot[i] = want[k]; block[i] = 1; fade[i] = 0; move = true; break; } }
        }
        if (!move && !lightDirty) return; lightDirty = false;
        for (int i = 0; i < 3; i++) { var l = slot[i]; if (!l || fade[i] <= .001f) { lc[i] = Vector4.zero; continue; } var p = l.transform.position; lp[i] = new Vector4(p.x, p.y, p.z, 1 / l.range); var c = (l.color * l.intensity).linear * fade[i]; if (l.type == LightType.Spot) c *= Mathf.Clamp01(Power(l, h) * 50); lc[i] = new Vector4(c.r, c.g, c.b, 0); }
        Push(0);
    }
    readonly Light[] want = new Light[3];
    void Push(float st) { mpb.SetFloat(SunId, sunK); mpb.SetFloat(LampsId, 1); mpb.SetFloat(StudioId, st); mpb.SetVectorArray(LP, lp); mpb.SetVectorArray(LC, lc); foreach (var r in rends) if (r) r.SetPropertyBlock(mpb); }
    void StudioLight()
    {
        var h = B[Head].position; lp[0] = V4(h + new Vector3(-1.5f, 1.3f, -2.4f)); lc[0] = new Vector4(1.32f, 1.24f, 1.16f, 0); lp[1] = V4(h + new Vector3(2.2f, .2f, -1.6f)); lc[1] = new Vector4(.34f, .36f, .46f, 0); lp[2] = V4(h + new Vector3(1.4f, 1.2f, 2.2f)); lc[2] = new Vector4(.40f, .34f, .42f, 0); Push(1);
    }
    static Vector4 V4(Vector3 p) { return new Vector4(p.x, p.y, p.z, 1 / 9f); }
}
