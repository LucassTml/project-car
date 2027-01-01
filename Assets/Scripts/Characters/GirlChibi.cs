using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Sticker chibis of everybody: the real model with a big head, short limbs and larger eyes, posed by mood, plus small signs (hearts, drops, Zzz), a thick white border and a soft shadow. Rendered on demand, then cached.
public partial class Girl
{
    public static readonly string[] Moods = { "happy", "sad", "angry", "surprised", "love", "sleepy", "think", "thumbs" }; const int CS = 512;
    /// mood: happy, sad, angry, surprised, love, sleepy, think, thumbs. 512 x 512, transparent.
    public static Texture Chibi(string id, string mood)
    {
        if (System.Array.IndexOf(Moods, mood) < 0) mood = mood == "laugh" || mood == "fun" ? "happy" : mood == "shy" ? "love" : "happy"; string k = "c_" + id + "_" + mood; Texture2D t; if (pics.TryGetValue(k, out t) && t) return t; t = Sticker(id, mood); if (t) { pics[k] = t; chibs.Enqueue(k); if (chibs.Count > 90) { var o = chibs.Dequeue(); Texture2D q; if (o != k && pics.TryGetValue(o, out q)) { if (q) Destroy(q); pics.Remove(o); } } } return t;
    }
    /// Head and shoulders of the chibi, for lists and small notices. 256 x 256, transparent.
    public static Texture ChibiFace(string id, string mood)
    {
        string k = "cf_" + id + "_" + mood; Texture2D t; if (pics.TryGetValue(k, out t) && t) return t; var s = Chibi(id, mood) as Texture2D; if (!s) return null; const int W = 300; t = new Texture2D(W, W, TextureFormat.RGBA32, true); t.SetPixels(s.GetPixels((CS - W) / 2, CS - W - 14, W, W)); t.Apply(true); pics[k] = t; return t;
    }
    static readonly Queue<string> chibs = new Queue<string>(); static readonly Dictionary<string, Mesh> cute = new Dictionary<string, Mesh>();

    /// Larger, rounder eyes and a shorter chin; the expressions are carried over.
    static Mesh CuteFace(string key, Mesh m, Vector3 eL, Vector3 eR, float u)
    {
        Mesh r; if (cute.TryGetValue(key, out r) && r) return r; System.Func<Vector3, Vector3> W = p =>
        {
            Vector3 q = p; for (int s = 0; s < 2; s++) { var e = s == 0 ? eL : eR; float dx = p.x - e.x, dy = p.y - e.y, a = dx / (.039f * u), b = dy / (.038f * u), k = Mathf.Exp(-(a * a + b * b) * (a * a + b * b)) * Mathf.Clamp01((p.z - e.z + .05f * u) / (.03f * u)); q.x += dx * .22f * k; q.y += dy * .40f * k - .003f * u * k; }
            float d = (eL.y - p.y) / u; if (d > 0) { q.y += d * u * .17f * Mathf.Clamp01(d / .05f); float c = (d - .042f) / .024f; q.x *= 1 + .07f * Mathf.Exp(-c * c); } return q;
        };
        r = Instantiate(m); r.name = m.name + "_chibi"; var v = m.vertices; var o = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) o[i] = W(v[i]); r.ClearBlendShapes(); r.vertices = o; var dv = new Vector3[v.Length]; var nn = new Vector3[v.Length]; var tt = new Vector3[v.Length]; for (int b = 0; b < m.blendShapeCount; b++) { m.GetBlendShapeFrameVertices(b, 0, dv, nn, tt); for (int i = 0; i < v.Length; i++) dv[i] = dv[i].sqrMagnitude < 1e-12f ? Vector3.zero : W(v[i] + dv[i]) - o[i]; r.AddBlendShapeFrame(m.GetBlendShapeName(b), 100, dv, null, null); }
        return cute[key] = r;
    }
    static Texture2D Sticker(string id, string mood)
    {
        Pose p = mood == "surprised" ? Pose.Shock : mood == "think" ? Pose.Idle : mood == "sad" ? Pose.Shy : mood == "love" ? Pose.Clap : Pose.Idle; string emo = mood == "sad" ? "Sorrow" : mood == "angry" ? "Angry" : mood == "surprised" ? "Surprised" : mood == "sleepy" ? "Sleepy" : mood == "think" ? "Smug" : mood == "thumbs" ? "Wink" : "Joy";
        var g = Spawn(id, null, new Vector3(0, -240, 0), 180, p); if (!g) return null; g.lookAtPlayer = false; g.seed = 3.2f; g.studio = true; g.idle = g.home = 0; g.emo = emo; g.emoW = 1; g.emoT = 9; float U_ = g.U; g.camLook = null;
        for (int i = 0; i < 2; i++) g.Solve(1); float yaw = -12;
        g.T[LUL] = g.T[RUL] = g.T[LLL] = g.T[RLL] = g.T[LFo] = g.T[RFo] = Quaternion.identity; g.T[Hips] = Quaternion.identity; float st = mood == "sad" || mood == "sleepy" ? 1 : 7; g.T[LUL] = E(0, 0, -st); g.T[RUL] = E(0, 0, st); g.T[LFo] = E(0, -12, st); g.T[RFo] = E(0, 12, -st); foreach (int i in new[] { Spine, Chest, UChest }) g.T[i] = Quaternion.identity;
        switch (mood)
        {
            case "happy": g.ArmFK(true, -6, 10, 10, 0, -14); g.ArmFK(false, -6, 10, 10, 0, -14); g.Fingers(true, 6, 2, 8); g.Fingers(false, 6, 2, 8); g.T[RUL] = E(-18, 0, 14); g.T[RLL] = E(52, 0, 0); break;
            case "love": g.ArmFK(true, 72, 14, 122, 0, 0); g.ArmFK(false, 72, 14, 122, 0, 0); g.Fingers(true, 24); g.Fingers(false, 24); break;
            case "thumbs": g.ArmFK(true, 60, -4, 16); g.ArmFK(false, 14, 22, 26); g.T[RHa] = E(-88, 0, 0); g.Fingers(false, 86, 0); break;
            case "think": g.ArmFK(true, 60, 26, 70); g.ArmFK(false, 52, 14, 116, -30, 0); g.Fingers(false, 74, 10); g.curl[6] = 4; break;
            case "angry": g.ArmFK(true, 44, -10, 14, 0, 0); g.ArmFK(false, 44, -10, 14, 0, 0); g.Fingers(true, 82, 40); g.Fingers(false, 82, 40); g.T[LUL] = E(0, 0, -13); g.T[RUL] = E(0, 0, 13); break;
            case "sleepy": g.ArmFK(true, 66, 10, 14); g.ArmFK(false, 66, 10, 14); break;
            case "sad": g.ArmFK(true, 70, 14, 16); g.ArmFK(false, 70, 14, 16); break;
            case "surprised": g.ArmFK(true, -6, 30, 78, 0, 0); g.ArmFK(false, -6, 30, 78, 0, 0); g.Fingers(true, 3, 2, 12); g.Fingers(false, 3, 2, 12); break;
        }
        g.Write(1, 0); g.FaceNow(); g.SpringReset(); Vector3 tilt = mood == "happy" ? new Vector3(-4, 0, 7) : mood == "sad" ? new Vector3(11, 0, -5) : mood == "love" ? new Vector3(0, 0, -9) : mood == "sleepy" ? new Vector3(9, 0, 11) : mood == "think" ? new Vector3(-3, 10, 7) : mood == "thumbs" ? new Vector3(0, 0, 6) : mood == "angry" ? new Vector3(5, 0, 0) : Vector3.zero;
        // proportions: everything below the head shrinks, the head grows
        var B = g.B; g.B[Hips].localRotation = E(0, yaw, 0); B[Neck].localRotation = Quaternion.identity; B[Head].localRotation = E(tilt.x, tilt.y - yaw * .35f, tilt.z); B[Hips].localScale = Vector3.one * .315f; B[Head].localScale = Vector3.one * 3.75f; B[Head].localPosition = g.off[Head] * .10f; B[Neck].localPosition = g.off[Neck] * .80f; var leg = new Vector3(1.55f, .62f, 1.55f); B[LUL].localScale = B[RUL].localScale = leg; B[LFo].localScale = B[RFo].localScale = new Vector3(.95f, 1.75f, .92f); var arm = new Vector3(.80f, 1.5f, 1.5f); B[LUA].localScale = B[RUA].localScale = arm; B[LHa].localScale = B[RHa].localScale = new Vector3(1.75f, 1, 1); if (mood == "thumbs") B[RHa].localScale = new Vector3(2.5f, 1.4f, 1.4f);
        foreach (var sg in g.rig.springs) if (sg.colliders.Length == 0 || sg.colliders[0] != 6) foreach (var r in sg.roots) if (r && r.IsChildOf(B[Head])) r.localScale = new Vector3(1, .60f, 1);
        var pf = Resources.Load<GameObject>("Girls/" + Model(id)).GetComponent<GirlRig>(); if (g.face && g.eyeL) { Vector3 e0 = pf.transform.InverseTransformPoint(pf.bones[System.Array.IndexOf(pf.boneNames, "leftEye")].position), e1 = pf.transform.InverseTransformPoint(pf.bones[System.Array.IndexOf(pf.boneNames, "rightEye")].position); if (!g.rig.male && g.rig.age < 50) g.face.sharedMesh = CuteFace(id == "hana" ? Look.model : id, g.face.sharedMesh, e0, e1, U_); }
        g.mpb.SetFloat("_Outline", .0016f); g.StudioLight(); Kit.SetLayer(g.gameObject, 20); float low = Mathf.Min(B[LTo].position.y, B[RTo].position.y) - .03f, hc = B[Head].position.y + .115f * U_ * 1.13f, top = hc + .175f * U_ * 1.13f; if (g.worn.Count > 0 || !g.isPlayer) top += .02f; float size = (top - low) * 1.17f, dist = 7.5f, fov = 2 * Mathf.Atan(size * .5f / dist) * Mathf.Rad2Deg; Vector3 aim = new Vector3(g.transform.position.x, (top + low) * .5f, g.transform.position.z);
        var rot = Quaternion.Euler(4, 0, 0); var t = PartIcon.Snap(aim, rot, dist, fov, CS, CS, new Color(0, 0, 0, 0)); System.Func<Vector3, Vector2> Px = w => { var q = Quaternion.Inverse(rot) * (w - aim); return new Vector2(CS * .5f + q.x / size * CS, CS * .5f + q.y / size * CS); };
        Vector3 hw = B[Head].TransformPoint(new Vector3(0, .085f * U_, 0)); Vector2 h = Px(hw), cl = Px(B[Head].TransformPoint(new Vector3(-.045f, .026f, .075f) * U_)), cr = Px(B[Head].TransformPoint(new Vector3(.045f, .026f, .075f) * U_)); float R = .135f * U_ * 1.13f / size * CS; Vector2 hand = Px(B[RHa].position); g.gameObject.SetActive(false); Destroy(g.gameObject);
        var c = t.GetPixels(); Signs(c, mood, h, R, cl, cr, hand); Border(c, 11, 7); t.SetPixels(c); t.Apply(true); return t;
    }
    // ------------------------------------------------ little 2D brush (premultiplied colours)
    delegate float Sdf(Vector2 p);
    static void Ink(Color[] c, Vector2 at, float r, float rot, Color col, Sdf f, float edge = 0, Color? line = null)
    {
        float s = Mathf.Sin(rot * Mathf.Deg2Rad), k = Mathf.Cos(rot * Mathf.Deg2Rad); int e = Mathf.CeilToInt(r * 1.6f + edge); for (int y = Mathf.Max(0, (int)at.y - e); y < Mathf.Min(CS, at.y + e); y++) for (int x = Mathf.Max(0, (int)at.x - e); x < Mathf.Min(CS, at.x + e); x++)
            { Vector2 d = new Vector2(x + .5f - at.x, y + .5f - at.y) / r; d = new Vector2(d.x * k + d.y * s, -d.x * s + d.y * k); float v = f(d) * r; for (int q = 0; q < 2; q++) { float a = Mathf.Clamp01(.5f - (q == 0 ? v - edge : v)) * (q == 0 ? (edge > 0 ? 1 : 0) : col.a); if (a <= 0) continue; var w = q == 0 ? line ?? Color.white : col; ref Color o = ref c[y * CS + x]; o.r = w.r * a + o.r * (1 - a); o.g = w.g * a + o.g * (1 - a); o.b = w.b * a + o.b * (1 - a); o.a = a + o.a * (1 - a); } }
    }
    static float Seg(Vector2 p, Vector2 a, Vector2 b, float w) { Vector2 q = p - a, d = b - a; return (q - d * Mathf.Clamp01(Vector2.Dot(q, d) / d.sqrMagnitude)).magnitude - w; }
    static float Heart(Vector2 p) { p.x = Mathf.Abs(p.x) / .95f; p.y = p.y * .95f + .55f; if (p.y + p.x > 1) return (p - new Vector2(.25f, .75f)).magnitude - .35355f; float m = Mathf.Max(p.x + p.y, 0) * .5f; return Mathf.Sqrt(Mathf.Min((p - new Vector2(0, 1)).sqrMagnitude, (p - new Vector2(m, m)).sqrMagnitude)) * Mathf.Sign(p.x - p.y); }
    static float Drop(Vector2 p) { float w = Mathf.Lerp(.62f, 0, Mathf.Clamp01((p.y + .1f) / 1.05f)); return p.y < -.1f ? new Vector2(p.x, p.y + .3f).magnitude - .65f : Mathf.Max(Mathf.Abs(p.x) - w, p.y - .95f) * .85f; }
    static float Star(Vector2 p) { float a = Mathf.Abs(p.x), b = Mathf.Abs(p.y); return Mathf.Pow(Mathf.Pow(a, .55f) + Mathf.Pow(b, .55f), 1 / .55f) * .55f - .55f; }
    static float Zed(Vector2 p) { return Mathf.Min(Seg(p, new Vector2(-.5f, .55f), new Vector2(.5f, .55f), .17f), Mathf.Min(Seg(p, new Vector2(.5f, .55f), new Vector2(-.5f, -.55f), .17f), Seg(p, new Vector2(-.5f, -.55f), new Vector2(.5f, -.55f), .17f))); }
    static float Bang(Vector2 p) { return Mathf.Min(Mathf.Max(Seg(p, new Vector2(0, .75f), new Vector2(0, -.15f), Mathf.Lerp(.12f, .26f, Mathf.Clamp01(p.y + .15f))), -9), (p - new Vector2(0, -.68f)).magnitude - .19f); }
    static float Vein(Vector2 p) { float a = Mathf.Abs(p.x), b = Mathf.Abs(p.y); float c = (new Vector2(a, b) - new Vector2(.98f, .98f)).magnitude; return Mathf.Max(Mathf.Abs(c - .72f) - .13f, Mathf.Max(a, b) - .95f); }
    static void Signs(Color[] c, string mood, Vector2 h, float R, Vector2 cl, Vector2 cr, Vector2 hand)
    {
        Color pink = Kit.Hex("ff5a8f"), red = Kit.Hex("ff4058"), blue = Kit.Hex("6ac4ff"), gold = Kit.Hex("ffc93a"), vio = Kit.Hex("8a7aff"), wh = Color.white;
        if (mood == "love" || mood == "happy" || mood == "thumbs") foreach (var q in new[] { cl, cr }) { Ink(c, q, R * .20f, 0, new Color(1, .38f, .50f, mood == "love" ? .50f : .30f), p => new Vector2(p.x, p.y * 1.7f).magnitude - 1); if (mood == "love") for (int i = -1; i < 2; i++) { int n = i; Ink(c, q, R * .15f, 0, new Color(.95f, .25f, .38f, .75f), p => Seg(p, new Vector2(n * .5f - .12f, -.35f), new Vector2(n * .5f + .12f, .35f), .07f)); } }
        switch (mood)
        {
            case "love": Ink(c, h + new Vector2(R * 1.02f, R * .84f), R * .37f, -14, pink, Heart, 6); Ink(c, h + new Vector2(R * 1.12f, R * .93f), R * .07f, 0, new Color(1, 1, 1, .85f), p => p.magnitude - 1); Ink(c, h + new Vector2(-R * 1.12f, R * .62f), R * .25f, 18, Kit.Hex("ff8fb4"), Heart, 5); Ink(c, h + new Vector2(-R * .92f, R * 1.02f), R * .16f, -8, pink, Heart, 4); break;
            case "happy": Ink(c, h + new Vector2(R * 1.14f, R * .74f), R * .25f, 0, gold, Star, 4); Ink(c, h + new Vector2(-R * 1.14f, R * .80f), R * .19f, 0, gold, Star, 4); Ink(c, h + new Vector2(R * .98f, R * 1.02f), R * .12f, 0, pink, Star, 3); break;
            case "sad": Ink(c, h + new Vector2(R * 1.0f, R * .55f), R * .21f, -16, blue, Drop, 5); Ink(c, h + new Vector2(R * .95f, R * .49f), R * .05f, 0, new Color(1, 1, 1, .8f), p => p.magnitude - 1); foreach (var q in new[] { cl, cr }) { Ink(c, q + new Vector2(0, R * .02f), R * .085f, 0, blue, Drop, 1.5f); Ink(c, q + new Vector2(-R * .02f, 0), R * .025f, 0, new Color(1, 1, 1, .85f), p => p.magnitude - 1); } for (int i = 0; i < 3; i++) { float x = -.95f + i * .17f; Ink(c, h + new Vector2(R * x, R * (.95f - i * .02f)), R * .22f, 0, new Color(.36f, .42f, .75f, .85f), p => Seg(p, new Vector2(0, .8f), new Vector2(0, -.8f), .10f)); } break;
            case "angry": Ink(c, h + new Vector2(R * .86f, R * .74f), R * .27f, 10, red, Vein, 5); for (int s = -1; s < 2; s += 2) { Ink(c, h + new Vector2(s * R * 1.22f, R * .10f), R * .18f, 0, wh, p => Mathf.Min((p - new Vector2(-.3f, 0)).magnitude - .55f, Mathf.Min((p - new Vector2(.35f, .2f)).magnitude - .5f, (p - new Vector2(.2f, -.3f)).magnitude - .42f)), 3, Kit.Hex("c8ccd8")); } break;
            case "surprised": Ink(c, h + new Vector2(R * 1.06f, R * .82f), R * .38f, -14, red, Bang, 6); Ink(c, h + new Vector2(R * .74f, R * 1.03f), R * .27f, 4, gold, Bang, 5); for (int i = 0; i < 3; i++) { float a = 128 + i * 20; var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)); Ink(c, h + d * R * 1.22f, R * .13f, a, gold, p => Seg(p, new Vector2(-.7f, 0), new Vector2(.7f, 0), .22f), 3); } break;
            case "sleepy": Ink(c, h + new Vector2(R * .92f, R * .60f), R * .17f, 8, vio, Zed, 5); Ink(c, h + new Vector2(R * 1.13f, R * .92f), R * .23f, -6, vio, Zed, 5); Ink(c, h + new Vector2(R * 1.02f, R * 1.24f > CS - h.y - 30 ? CS - h.y - R * .28f : R * 1.24f), R * .11f, 8, Kit.Hex("b4a8ff"), Zed, 4); break;
            case "think": for (int i = 0; i < 3; i++) Ink(c, h + new Vector2(R * (.78f + i * .17f), R * (.62f + i * .17f)), R * (.05f + i * .03f), 0, wh, p => p.magnitude - 1, 3, Kit.Hex("a8b4d0")); Ink(c, h + new Vector2(-R * 1.05f, R * .78f), R * .30f, 12, vio, p => { float a = Mathf.Atan2(p.y - .35f, p.x) * Mathf.Rad2Deg; float r = (p - new Vector2(0, .35f)).magnitude; float arc = a > -50 || a < -178 ? Mathf.Abs(r - .38f) - .15f : 9; return Mathf.Min(arc, Mathf.Min(Seg(p, new Vector2(.22f, .06f), new Vector2(0, -.25f), .15f), (p - new Vector2(0, -.72f)).magnitude - .18f)); }, 5); break;
            case "thumbs": Ink(c, h + new Vector2(R * 1.12f, R * .66f), R * .21f, 0, gold, Star, 4); Ink(c, hand + new Vector2(-R * .34f, R * .30f), R * .14f, 0, gold, Star, 3); break;
        }
    }
    /// White sticker border and a soft shadow under it.
    static void Border(Color[] c, float w, float soft)
    {
        var d = new float[c.Length]; for (int i = 0; i < d.Length; i++) d[i] = c[i].a > .45f ? 0 : 1e6f; const float D = 1.4142f; for (int y = 0; y < CS; y++) for (int x = 0; x < CS; x++) { int i = y * CS + x; float v = d[i]; if (x > 0) v = Mathf.Min(v, d[i - 1] + 1); if (y > 0) { v = Mathf.Min(v, d[i - CS] + 1); if (x > 0) v = Mathf.Min(v, d[i - CS - 1] + D); if (x < CS - 1) v = Mathf.Min(v, d[i - CS + 1] + D); } d[i] = v; }
        for (int y = CS - 1; y >= 0; y--) for (int x = CS - 1; x >= 0; x--) { int i = y * CS + x; float v = d[i]; if (x < CS - 1) v = Mathf.Min(v, d[i + 1] + 1); if (y < CS - 1) { v = Mathf.Min(v, d[i + CS] + 1); if (x < CS - 1) v = Mathf.Min(v, d[i + CS + 1] + D); if (x > 0) v = Mathf.Min(v, d[i + CS - 1] + D); } d[i] = v; }
        for (int i = 0; i < c.Length; i++) { float k = Mathf.Clamp01(w - d[i] + .5f), sh = Mathf.Clamp01(1 - (d[i] - w) / soft); sh = sh * sh * .30f; var o = c[i]; float ua = k + sh * (1 - k); Color u = new Color(k + .25f * sh * (1 - k), k + .16f * sh * (1 - k), k + .32f * sh * (1 - k), ua); float a = o.a + ua * (1 - o.a); if (a < .002f) { c[i] = new Color(1, 1, 1, 0); continue; } c[i] = new Color((o.r + u.r * (1 - o.a)) / a, (o.g + u.g * (1 - o.a)) / a, (o.b + u.b * (1 - o.a)) / a, a); }
    }
}
