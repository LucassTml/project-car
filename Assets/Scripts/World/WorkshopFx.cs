using System.Collections.Generic;
using UnityEngine;

/// Daylight in the workshop: glowing roof panels, sun shafts, floating dust; and the lamps (cosy at night, discreet by day).
public class WorkshopFx : MonoBehaviour
{
    List<Vector3[]> panels; Material sky; Mesh shafts; Renderer shaftR; readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tri = new List<int>(); float t; Light[] lamps; float[] power; ParticleSystem dust;
    static WorkshopFx I; /// Strength of one lamp at night (the style changes it).
    public static void Power(Light l, float k) { l.intensity = k; if (!I || I.lamps == null) return; int i = System.Array.IndexOf(I.lamps, l); if (i >= 0) I.power[i] = k; I.t = 0; }
    public void Init(List<Vector3[]> p, Transform dyn)
    {
        I = this; panels = p; foreach (var r in dyn.GetComponentsInChildren<MeshRenderer>()) if (r.name == "skylight") sky = r.sharedMaterial; lamps = dyn.GetComponentsInChildren<Light>(); power = System.Array.ConvertAll(lamps, l => l.intensity);
        var m = new Material(Kit.Sh("Particle")); m.SetFloat("_Dst", 1); m.mainTexture = Texture2D.whiteTexture; var g = new GameObject("shafts"); g.transform.SetParent(transform, false); shafts = new Mesh(); shafts.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = shafts; shaftR = g.AddComponent<MeshRenderer>(); shaftR.sharedMaterial = m; shaftR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var d = new GameObject("dust"); d.transform.SetParent(transform, false); d.transform.localPosition = new Vector3(0, 2.4f, 15); dust = d.AddComponent<ParticleSystem>(); var mn = dust.main; mn.startLifetime = 14; mn.startSpeed = .03f; mn.startSize = new ParticleSystem.MinMaxCurve(.006f, .016f); mn.maxParticles = 220; mn.startColor = new Color(1, .93f, .75f, .5f); mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.prewarm = true; var e = dust.emission; e.rateOverTime = 15; var s = dust.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(16, 4, 12); var n = dust.noise; n.enabled = true; n.strength = .06f; n.frequency = .3f;
        var pr = d.GetComponent<ParticleSystemRenderer>(); var dm = new Material(m); dm.mainTexture = Kit.Tex("softdot", 32, 32, (x, y) => { float r = new Vector2(x - .5f, y - .5f).magnitude * 2; return new Color(1, 1, 1, Mathf.Clamp01(1 - r)); }, false); pr.sharedMaterial = dm; dust.Play();
    }
    void Update()
    {
        t -= Time.deltaTime; if (t > 0) return; t = .5f; var sun = RenderSettings.sun; if (!sun || panels == null || !Game.I) return; float h = Game.I.title ? 16.6f : Game.I.hour; bool day = h > 6 && h < 18.2f; var dir = sun.transform.forward; float k = day ? Mathf.Clamp01(sun.intensity) * Mathf.Clamp01(-dir.y * 2.5f) : 0;
        if (sky) sky.SetColor("_Emission", Color.Lerp(new Color(.012f, .015f, .03f), Color.Lerp(sun.color, new Color(.85f, 1, .95f), .5f) * .85f, day ? Mathf.Clamp01(sun.intensity) : 0));
        for (int i = 0; i < lamps.Length; i++) { bool outside = lamps[i].name == "neon" || lamps[i].name == "front"; lamps[i].enabled = !(outside && day); lamps[i].intensity = power[i] * (day ? lamps[i].name == "bay" ? .8f : .6f : 1); }
        shaftR.enabled = k > .05f; if (!shaftR.enabled) return; v.Clear(); c.Clear(); uv.Clear(); tri.Clear(); var top = sun.color; top.a = .02f * k; var end = top; end.a = 0;
        foreach (var p in panels)
        {
            float L = Mathf.Min(8, (p[0].y - .02f) / Mathf.Max(.12f, -dir.y)); for (int q = 0; q < 4; q++) Sheet(p[q], p[(q + 1) % 4], dir * L, top, end);
            for (int q = 1; q < 4; q++) Sheet(Vector3.Lerp(p[0], p[3], q / 4f), Vector3.Lerp(p[1], p[2], q / 4f), dir * L, top, end);
        }
        shafts.Clear(); shafts.SetVertices(v); shafts.SetColors(c); shafts.SetUVs(0, uv); shafts.SetTriangles(tri, 0); shafts.RecalculateBounds();
    }
    void Sheet(Vector3 a, Vector3 b, Vector3 d, Color top, Color end)
    {
        int o = v.Count; v.Add(a); v.Add(b); v.Add(b + d); v.Add(a + d); c.Add(top); c.Add(top); c.Add(end); c.Add(end); for (int i = 0; i < 4; i++) uv.Add(Vector2.zero); tri.Add(o); tri.Add(o + 1); tri.Add(o + 2); tri.Add(o); tri.Add(o + 2); tri.Add(o + 3);
    }
}
