using System.Collections.Generic;
using UnityEngine;

/// Shows the inside of a building only while the player is near, and dims its lamps by day.
public class NearRoom : MonoBehaviour
{
    public Vector3 centre; public float radius, day = .6f; GameObject inside; Light[] lamps; float[] power; float t; bool shown = true;
    public static NearRoom On(GameObject host, Vector3 centre, float radius, GameObject inside, Light[] lamps, float day = .6f) { var n = host.AddComponent<NearRoom>(); n.centre = centre; n.radius = radius; n.inside = inside; n.lamps = lamps ?? new Light[0]; n.power = System.Array.ConvertAll(n.lamps, l => l.intensity); n.day = day; n.t = Random.value; return n; }
    void Update()
    {
        t -= Time.deltaTime; if (t > 0 || !Game.I) return; t = .4f; Vector3 p = Game.I.title || !Game.I.player ? Vector3.zero : Game.I.player.transform.position; float d = Vector3.Distance(p, centre); bool s = d < (shown ? radius + 4 : radius);
        if (s != shown) { shown = s; if (inside) { float t0 = Time.realtimeSinceStartup; inside.SetActive(s); float ms = (Time.realtimeSinceStartup - t0) * 1000; if (ms > 6) Debug.Log("[slow] room " + name + (s ? " on " : " off ") + ms.ToString("F0") + " ms"); } } bool lit = d < Mathf.Max(radius, 60); float k = Game.I.hour > 6.5f && Game.I.hour < 17.8f ? day : 1; for (int i = 0; i < lamps.Length; i++) { if (lamps[i].enabled != lit) lamps[i].enabled = lit; lamps[i].intensity = power[i] * k; }
    }
}

/// A real mirror. The camera sits at the reflected eye and looks out through the glass, so the picture fits exactly. Only the nearest one in view is drawn.
public class Mirror : MonoBehaviour
{
    static readonly List<Mirror> all = new List<Mirror>(); Camera cam; Vector3 c, N, U = Vector3.up, Rt; float w, h; Renderer glass; Renderer[] body; Girl bodyOf; int skip, dressed;
    /// yaw: direction (degrees) in which the glass faces.
    public static Mirror Make(Transform p, Vector3 pos, float yaw, float w, float h, int pw, int ph)
    {
        var g = Kit.Node(p, pos, "mirror", new Vector3(0, yaw + 180, 0)); var m = g.AddComponent<Mirror>(); m.w = w; m.h = h; RenderTexture rt; m.cam = Gfx.MirrorCam("mirrorCam", pw, ph, 60, out rt); m.cam.transform.SetParent(g.transform, false); m.cam.farClipPlane = 40; m.cam.nearClipPlane = .02f;
        // seen from the front the picture must be flipped: u = 1 on the camera's right, which is the viewer's left
        var q = Kit.Make(new List<Vector3> { new Vector3(-w / 2, -h / 2), new Vector3(w / 2, -h / 2), new Vector3(w / 2, h / 2), new Vector3(-w / 2, h / 2) }, new List<int> { 0, 2, 1, 0, 3, 2 }, new List<Vector2> { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) });
        var mat = Kit.NewMat(Color.black, .95f, 0, Color.white * .93f, 0); mat.mainTexture = rt; var o = Kit.MeshObj(g.transform, q, mat, Vector3.zero, null, null, "glass"); m.glass = o.GetComponent<Renderer>(); m.glass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.layer = 21; m.cam.cullingMask = ~((1 << 21) | (1 << 20)); m.c = g.transform.position; m.N = -g.transform.forward; m.Rt = Vector3.Cross(Vector3.up, m.N); all.Add(m); return m;
    }
    void OnDestroy() { all.Remove(this); }
    float Score(Transform eye) { var d = eye.position - c; float f = Vector3.Dot(d, N); if (f < .05f || d.sqrMagnitude > 30 || !glass.isVisible || Vector3.Dot(eye.forward, -d.normalized) < .1f) return 1e9f; return d.sqrMagnitude; }
    void LateUpdate()
    {
        var pl = Game.I ? Game.I.player : null; if (!pl || Game.I.title || !Gfx.Mirrors) return; var eye = pl.cam.transform; float s = Score(eye); if (s > 1e8f) return; foreach (var o in all) if (o != this && o && o.Score(eye) < s) return; if (s > 9 && ++skip % 2 == 0) return;
        Vector3 e = eye.position; float d = Vector3.Dot(e - c, N); var r = e - 2 * d * N; cam.transform.SetPositionAndRotation(r, Quaternion.LookRotation(N, U)); var v = c - r; float x = Vector3.Dot(v, Rt), y = Vector3.Dot(v, U), n = d + .004f, k = n / d; cam.projectionMatrix = Matrix4x4.Frustum((x - w / 2) * k, (x + w / 2) * k, (y - h / 2) * k, (y + h / 2) * k, n, 45);
        // in first person the body only throws a shadow; let the mirror see it
        if (bodyOf != pl.body || dressed != Girl.Dressed) { bodyOf = pl.body; dressed = Girl.Dressed; body = bodyOf ? bodyOf.GetComponentsInChildren<Renderer>(true) : null; } bool hide = body != null && !pl.third && !pl.Driving; if (hide) foreach (var b in body) if (b) b.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; cam.Render(); if (hide) foreach (var b in body) if (b) b.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }
}

/// Hana's television: a tiny football match drawn into a small texture.
public class TvSet : MonoBehaviour
{
    public bool on = true; Texture2D tex; Color32[] px; Material m; float t, ball; Vector2 b = new Vector2(80, 45), v = new Vector2(34, 17); readonly Vector2[] pl = new Vector2[12]; float goal; int a, z; AudioSource crowd; const int W = 160, H = 90;
    public void Init(Vector3 pos, float w, float h)
    {
        tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear }; px = new Color32[W * H]; m = Kit.TexMat(tex, .7f, null, Color.black, Color.white * .95f); Kit.Card(transform, pos, new Vector2(w, h), m, null, "screen"); var l = Kit.Lamp(transform, new Vector3(0, .9f, -.7f), Kit.Hex("8fffb0"), 2.6f, .8f); l.name = "tvglow"; for (int i = 0; i < 12; i++) pl[i] = new Vector2(20 + i % 6 * 24, 18 + i * 37 % 60); Draw();
    }
    public void Toggle() { on = !on; Sfx.Play("click"); m.SetColor("_Emission", on ? Color.white * .95f : Color.black); foreach (var l in GetComponentsInChildren<Light>()) l.enabled = on; if (on) Game.I.Say("Na TV: reprise da final de 2002. De novo. E que venha de novo.", Kit.Hex("ffe08a")); }
    void Update()
    {
        if (!on || !Game.I || !Game.I.player || (Game.I.player.transform.position - transform.position).sqrMagnitude > 90) return; t += Time.deltaTime; if (t < .08f) return; float dt = t; t = 0;
        if (goal > 0) { goal -= dt; if (goal <= 0) { b = new Vector2(80, 45); v = new Vector2(Random.value < .5f ? 34 : -34, Random.Range(-20f, 20f)); } } else { b += v * dt * 1.6f; if (b.y < 12 || b.y > 76) { v.y = -v.y; b.y = Mathf.Clamp(b.y, 12, 76); } if (b.x < 10 || b.x > 150) { if (b.y > 34 && b.y < 56) { goal = 2.4f; if (b.x > 80) a++; else z++; if (a > 9 || z > 9) a = z = 0; } else v.x = -v.x; b.x = Mathf.Clamp(b.x, 10, 150); } }
        for (int i = 0; i < 12; i++) { var h = new Vector2(20 + i % 6 * 24, 18 + i * 37 % 60); var tgt = Vector2.Lerp(h, b, .35f); if ((pl[i] - b).sqrMagnitude < 20 && goal <= 0) { v = new Vector2((i < 6 ? 1 : -1) * Random.Range(25f, 48f), Random.Range(-28f, 28f)); } pl[i] = Vector2.MoveTowards(pl[i], tgt, 15 * dt); } Draw();
    }
    void Dot(float x, float y, int r, Color32 c) { for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) { int X = (int)x + i, Y = (int)y + j; if (i * i + j * j <= r * r + 1 && X >= 0 && Y >= 0 && X < W && Y < H) px[Y * W + X] = c; } }
    void Draw()
    {
        Color32 g1 = new Color32(44, 142, 62, 255), g2 = new Color32(52, 158, 70, 255), wh = new Color32(235, 245, 235, 255); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float cx = x - 80, cy = y - 44, r = cx * cx + cy * cy; bool line = x == 8 || x == 151 || y == 10 || y == 78 || x == 80 || r > 160 && r < 196 || (x < 30 || x > 129) && (y == 26 || y == 62) || (x == 30 || x == 129) && y > 26 && y < 62; px[y * W + x] = y > 80 ? new Color32((byte)(60 + x * 7 % 90), (byte)(50 + (x * 13 + y * 5) % 80), 110, 255) : line ? wh : x / 13 % 2 == 0 ? g1 : g2; }
        for (int i = 0; i < 12; i++) { Dot(pl[i].x + 1, pl[i].y - 1, 1, new Color32(24, 84, 38, 255)); Dot(pl[i].x, pl[i].y + 1, 2, i < 6 ? new Color32(250, 214, 40, 255) : new Color32(240, 240, 240, 255)); } Dot(b.x, b.y, 1, wh);
        for (int i = 0; i < 9; i++) { Dot(12 + i * 3, 85, 1, i < a ? new Color32(250, 214, 40, 255) : new Color32(20, 24, 40, 255)); Dot(148 - i * 3, 85, 1, i < z ? new Color32(240, 240, 240, 255) : new Color32(20, 24, 40, 255)); } if (goal > 0 && (int)(goal * 6) % 2 == 0) for (int i = 0; i < W * H; i++) if (i / W > 36 && i / W < 54) px[i] = new Color32(250, 214, 40, 255);
        tex.SetPixels32(px); tex.Apply(false);
    }
}
