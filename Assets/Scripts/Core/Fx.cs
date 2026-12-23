using UnityEngine;

/// Particles and decals.
public static class Fx
{
    static Material soft, add; static Texture2D Puff() { return Kit.Tex("puff", 64, 64, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), Vector2.one * .5f) * 2; float a = Mathf.Clamp01(1 - d); return new Color(1, 1, 1, a * a * (3 - 2 * a)); }, false); }
    static Material Soft(bool additive) { if (additive) { if (!add) { add = new Material(Kit.Sh("Particle")); add.mainTexture = Puff(); add.SetFloat("_Dst", 1); } return add; } if (!soft) { soft = new Material(Kit.Sh("Particle")); soft.mainTexture = Puff(); soft.SetFloat("_Dst", 10); } return soft; }
    public static ParticleSystem PS(Transform parent, Vector3 pos, bool additive, Color c, float size, float grow, float life, float speed, float gravity, float rate, float cone = 12)
    {
        var g = Kit.Node(parent, pos, "fx", new Vector3(-90, 0, 0)); g.SetActive(false); var p = g.AddComponent<ParticleSystem>(); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life * 1.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .6f, speed * 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(size * .7f, size * 1.2f); m.startColor = c; m.gravityModifier = gravity; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 400; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
        var e = p.emission; e.rateOverTime = rate; var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = cone; s.radius = .04f; var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1 / Mathf.Max(1, grow), 1, 1)); m.startSizeMultiplier = size * grow;
        var col = p.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(additive ? new Color(1, .3f, .1f) : Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(0, 1) }); col.color = gr;
        var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Soft(additive); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.SetActive(true); return p;
    }
    public static ParticleSystem Steam(Transform t, Vector3 p) { return PS(t, p, false, new Color(1, 1, 1, .4f), .15f, 4, 2, 1.6f, -.05f, 0); }
    public static ParticleSystem Flames(Transform t, Vector3 p) { var f = PS(t, p, true, new Color(1, .55f, .15f, .8f), .3f, 1.6f, .7f, 1.3f, -.15f, 0, 25); var s = f.shape; s.radius = .22f; var l = Kit.Lamp(t, p + Vector3.up * .4f, new Color(1, .5f, .15f), 6, 1.6f); l.gameObject.AddComponent<Flicker>().ps = f; return f; }
    public static ParticleSystem Smoke(Transform t, Vector3 p, Vector3 euler) { var s = PS(t, p, false, new Color(.6f, .6f, .6f, .3f), .1f, 6, 2.2f, 1.1f, -.04f, 0); s.transform.localEulerAngles = euler; return s; }
    public static void Burst(Vector3 pos, Color c, int n, float speed, float size) { var p = PS(null, pos, true, c, size, 1.5f, .35f, speed, 0, 0, 40); p.Emit(n); Object.Destroy(p.gameObject, 2); }
    public static void Explosion(Vector3 pos)
    {
        var a = PS(null, pos, true, new Color(1, .6f, .2f, 1), .7f, 2, .5f, 4, 0, 0, 80); a.Emit(45); Object.Destroy(a.gameObject, 3); var b = PS(null, pos, false, new Color(.09f, .08f, .08f, .75f), .6f, 4, 3, 2.4f, -.06f, 0, 50); b.Emit(40); Object.Destroy(b.gameObject, 6);
        for (int i = 0; i < 14; i++) { var g = Kit.Box(null, pos + Random.insideUnitSphere * .2f, new Vector3(Random.Range(.02f, .08f), Random.Range(.02f, .05f), Random.Range(.02f, .09f)), Kit.Mat(Kit.Hex("4a4c50"), .4f, .6f)); var r = g.AddComponent<Rigidbody>(); r.mass = .3f; r.linearVelocity = Random.insideUnitSphere * 7 + Vector3.up * 4; r.angularVelocity = Random.insideUnitSphere * 20; Object.Destroy(g, 25); }
        var l = Kit.Lamp(null, pos + Vector3.up * .5f, new Color(1, .6f, .25f), 14, 5); Object.Destroy(l.gameObject, .18f);
    }
    static readonly System.Collections.Generic.Queue<GameObject> puddles = new System.Collections.Generic.Queue<GameObject>(); static float py;
    public static void Puddle(Vector3 p, Color c, float size)
    {
        var tex = Kit.Tex("puddle", 128, 128, (u, v) => { float a = Mathf.Atan2(v - .5f, u - .5f), d = Vector2.Distance(new Vector2(u, v), Vector2.one * .5f) * 2; float e = .72f + .2f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.7f + 5, Mathf.Sin(a) * 1.7f + 5); return new Color(1, 1, 1, Mathf.Clamp01((e - d) * 14)); }, false);
        var m = new Material(Kit.Sh("Glass")); m.mainTexture = tex; c.a = .92f; m.color = c; py = (py + .0004f) % .006f; var g = Kit.Card(null, p + Vector3.up * (.006f + py), Vector2.one * size, m, new Vector3(90, Random.Range(0, 360), 0), "puddle"); puddles.Enqueue(g); if (puddles.Count > 70) { var o = puddles.Dequeue(); if (o) Object.Destroy(o); }
    }
    public static bool CleanPuddle(Vector3 p) { foreach (var g in puddles) if (g && Vector3.Distance(g.transform.position, p) < .9f) { Object.Destroy(g); return true; } return false; }
}
public class Flicker : MonoBehaviour { public ParticleSystem ps; Light l; float b; void Start() { l = GetComponent<Light>(); b = l.intensity; } void Update() { l.enabled = ps && ps.particleCount > 3; l.intensity = b * (.8f + .4f * Mathf.PerlinNoise(Time.time * 9, 0)); } }
