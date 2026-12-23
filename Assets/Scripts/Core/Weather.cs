using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// Summer afternoons: now and then the sky closes and it rains for a while. Rain 0..1 is read by the sky, the roads and the sound.
public class Weather : MonoBehaviour
{
    public static Weather I; public static float Rain, Wet; float want, left, next = 60, thunderT = 9, flash; int plannedDay = -1; float startHour = 16; AudioSource snd; Material mat; MeshRenderer mr; Light bolt;
    [Serializable] class S { public float want, left, wet; public int day; public float start; }
    public static void Build(Transform root)
    {
        var g = Kit.Node(root, Vector3.zero, "Weather"); I = g.AddComponent<Weather>(); Rain = Wet = 0; Shader.SetGlobalFloat("_Wet", 0);
        const int N = 5200; var v = new System.Collections.Generic.List<Vector3>(); var u = new System.Collections.Generic.List<Vector2>(); var s = new System.Collections.Generic.List<Vector2>(); var t = new System.Collections.Generic.List<int>(); var r = new System.Random(5);
        for (int i = 0; i < N; i++) { var p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); var q = new Vector2((float)r.NextDouble(), i / (float)N); int k = v.Count; for (int j = 0; j < 4; j++) { v.Add(p); s.Add(q); u.Add(new Vector2(j % 3 == 0 ? -1 : 1, j < 2 ? 0 : 1)); } t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        var m = new Mesh { name = "rain" }; m.SetVertices(v); m.SetUVs(0, u); m.SetUVs(1, s); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); I.mat = new Material(Kit.Sh("Rain")); I.mr = Kit.MeshObj(g.transform, m, I.mat, Vector3.zero, null, null, "rain").GetComponent<MeshRenderer>(); I.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; I.mr.receiveShadows = false; I.mr.enabled = false;
        I.snd = Sfx.Loop("rain", g.transform, Vector3.zero, 0); I.snd.spatialBlend = 0; I.snd.loop = true; SaveGame.Register("tempo", () => JsonUtility.ToJson(new S { want = I.want, left = I.left, wet = Wet, day = I.plannedDay, start = I.startHour }), j => { var d = j == null ? new S { day = -1 } : JsonUtility.FromJson<S>(j); I.want = d.want; I.left = d.left; Wet = d.wet; Rain = d.want; I.plannedDay = d.day; I.startHour = d.start; });
    }
    /// Start or stop rain by hand (story, dev panel).
    public static void Set(float amount, float seconds = 150) { if (!I) return; I.want = amount; I.left = seconds; }
    void Update()
    {
        var g = Game.I; if (!g || g.title || !g.player) return; float dt = Time.deltaTime; if (plannedDay != g.day) { plannedDay = g.day; startHour = g.day > 1 && Random.value < .38f ? Random.Range(13.5f, 19.5f) : 99; }
        if (want <= 0 && startHour < 30 && g.hour > startHour && g.hour < startHour + .5f) { want = Random.Range(.35f, 1); left = Random.Range(90, 240); startHour = 99; g.Say(want > .7f ? "Lá vem o temporal de verão!" : "Começou a garoar."); }
        if (want > 0) { left -= dt; if (left <= 0) want = 0; } Rain = Mathf.MoveTowards(Rain, want, dt * .05f); Wet = Mathf.MoveTowards(Wet, Rain > .05f ? 1 : 0, dt * (Rain > .05f ? .04f : .009f)); Shader.SetGlobalFloat("_Wet", Wet); bool on = Rain > .02f; if (mr.enabled != on) mr.enabled = on; if (on) mat.SetFloat("_Amount", Rain); bool ind = Gfx.Inside(g.player.cam.transform.position); snd.volume = Mathf.Lerp(snd.volume, Rain * (ind ? .28f : .6f) * Settings.Ambient, dt * 3);
        if (Rain > .65f) { thunderT -= dt; if (thunderT < 0) { thunderT = Random.Range(14, 40); flash = 1; Invoke("Thunder", Random.Range(.6f, 2.4f)); } } if (flash > 0) { flash = Mathf.Max(0, flash - dt * 2.6f); Flash = flash * (Random.value > .35f ? 1 : .3f); } else Flash = 0;
    }
    public static float Flash; void Thunder() { Sfx.Play("explode", .35f, Random.Range(.28f, .42f)); }
}
