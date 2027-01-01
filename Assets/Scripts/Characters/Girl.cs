using System.Collections.Generic;
using UnityEngine;

/// New poses go to the END (others store the numbers).
public enum Pose
{
    Idle, Sit, Wave, Lean, Deal, Dance, Carry, Drive, Work, Cheer,
    Phone, Call, ArmsCrossed, HandsOnHips, Think, Shy, HandsBehind, Talk, Laugh, Clap, Point, Shock, Bow, Stretch, Sweep, Umbrella, OpenDoor, GetOut, Type, Drink, Ride, SitGround, PickUp, Swim
}

/// A character's body: loading, talking, expressions, pictures. Movement lives in GirlAnim.cs, light in GirlLight.cs.
/// Set pose / speed / seated / working from outside; everything blends by itself.
[DefaultExecutionOrder(60)] public partial class Girl : MonoBehaviour
{
    public string id, displayName; public Pose pose = Pose.Idle;
    public bool lookAtPlayer = true, isPlayer, crouch, working;
    /// Drawn and moved the cheap way even close by (people inside traffic): no springs, no face, few updates.
    public bool cheap; public bool seated;                      // legs sit while the arms do `pose` (Phone, Talk, Laugh...)
    public Transform lookAt;                 // look at this instead of the player
    public float speed; public Tool toolInHand;
    public AudioSource voice;                // when it plays, the mouth follows its loudness
    GirlRig rig; float seed; string emo = ""; float emoT, emoW, talkT;

    public static readonly Dictionary<string, string> Names = new Dictionary<string, string> {
        { "hana", "Hana" }, { "mika", "Mika" }, { "sakura", "Sakura" }, { "luna", "Luna" }, { "yuki", "Yuki" }, { "bia", "Bia" }, { "nina", "Nina" }, { "akemi", "Akemi" }, { "duda", "Duda" }, { "rafa", "Rafa" },
        { "yumi", "Yumi" }, { "aya", "Aya" }, { "malu", "Malu" }, { "tereza", "Dona Tereza" }, { "tiao", "Seu Tião" }, { "kenji", "Kenji" }, { "cris", "Cris" }, { "lara", "Lara" }, { "iris", "Iris" }, { "jo", "Jô" }, { "carol", "Carol" }, { "vo", "Vovô Tanaka" },
        { "helena", "Helena" }, { "rin", "Rin" }, { "mel", "Mel" }, { "valentina", "Valentina" }, { "kaori", "Kaori" }, { "jade", "Jade" }, { "zoe", "Zoe" }, { "clara", "Clara" },
        { "ped01", "Renata" }, { "ped02", "Lucas" }, { "ped03", "Dona Neide" }, { "ped04", "Jorge" }, { "ped05", "Marina" }, { "ped06", "Seu Osvaldo" }, { "ped07", "Felipe" }, { "ped08", "Tainá" }, { "ped09", "Caio" }, { "ped10", "Paula" }, { "ped11", "Vick" }, { "ped12", "Marcelo" } };
    /// People without recordings of their own borrow the voice that fits best (used by Voice.Clip).
    public static readonly Dictionary<string, string> VoiceOf = new Dictionary<string, string> { { "helena", "sakura" }, { "rin", "duda" }, { "mel", "mika" }, { "valentina", "akemi" }, { "kaori", "aya" }, { "jade", "nina" }, { "zoe", "malu" }, { "clara", "bia" }, { "ivete", "tereza" }, { "flora", "yuki" }, { "brigite", "rafa" }, { "ligia", "luna" }, { "dani", "aya" }, { "bel", "nina" }, { "nanda", "bia" }, { "faisca", "tiao" }, { "padre", "tiao" }, { "ze", "tiao" }, { "rogerio", "kenji" }, { "otavio", "kenji" }, { "nelson", "kenji" }, { "theo", "kenji" }, { "guga", "kenji" }, { "kiko", "kenji" } };
    public static bool Exists(string id) { return Resources.Load<GameObject>("Girls/" + id); }

    public static Girl Spawn(string id, Transform parent, Vector3 pos, float yaw, Pose pose = Pose.Idle)
    {
        var pf = Resources.Load<GameObject>("Girls/" + Model(id)); if (!pf) return null;
        var g = Instantiate(pf, parent, false); g.name = "girl_" + id; g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var c = g.AddComponent<Girl>(); c.id = id; string n; c.displayName = Names.TryGetValue(id, out n) ? n : id; c.pose = pose; c.Setup(); return c;
    }
    void Setup()
    {
        rig = GetComponent<GirlRig>(); seed = Random.value * 50; Style(); Bones(); FaceSetup(); SpringSetup(); LightSetup(); if (id == "hana") Dress(); else if (id == "hana_base" || id.StartsWith("p_")) { var h = Quem.HatOf(id); var hb = Bone("head"); var hg = h != "" && hb ? WearItem(h, hb) : null; if (hg) { worn.Add(hg); rends = new List<Renderer>(rends) { hg.GetComponent<MeshRenderer>() }.ToArray(); } }
        Solve(1); Solve(1); Write(1, 0); SpringReset();
    }
    public bool Visible { get { return vis; } }
    /// Dye the clothes (passers-by variants).
    public void Tint(Color cloth) { mpb.SetColor("_Dye", cloth); lightDirty = true; Accent(cloth); foreach (var r in rends) if (r) r.SetPropertyBlock(mpb); }
    public float Height { get { return rig.height; } }
    public Transform Bone(string humanName) { int i = System.Array.IndexOf(rig.boneNames, humanName); return i < 0 ? null : rig.bones[i]; }
    public void SetHidden(bool hide) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : r.name == "face" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; }   // the hair already draws the shadow of the head

    /// One-off line with mouth movement (no dialogue screen).
    public void Say(string line) { Talk(.5f + line.Length * .055f); if (Game.I) Game.I.Speak(displayName, line, Portrait(id)); }
    /// Move the mouth and gesture for some seconds without a voice.
    public void Talk(float seconds) { talkT = seconds; }
    /// Joy, Fun, Angry, Sorrow, Surprised (also Wink, Shy, Smug, Sleepy)
    public void Emote(string expr, float seconds = 2.5f) { emo = expr; emoT = seconds; }

    // ---------------------------------------------------------------- pictures
    static readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>();
    static Texture2D Shoot(string id, Pose pose, float yaw, float targetY, float dist, int w, int h, string emo, float tilt, float fov = 24, bool look = true)
    {
        var g = Spawn(id, null, new Vector3(0, -200, 0), yaw, pose); if (!g) return null; g.lookAtPlayer = false; g.seed = 3; g.idle = g.home; g.emo = emo; g.emoW = 1; g.emoT = 9; g.studio = true; for (int i = 0; i < 2; i++) g.Solve(1); g.camLook = look ? Quaternion.Euler(3, 180, 0) * Vector3.back * 3 + g.transform.position + Vector3.up * g.rig.height * targetY : (Vector3?)null;
        for (int i = 0; i < 3; i++) g.Write(1, 0); g.FaceNow(); g.SpringReset(); for (int i = 0; i < 40; i++) g.Springs(1 / 60f); g.StudioLight(); Kit.SetLayer(g.gameObject, 20);
        var t = PartIcon.Snap(g.transform.position + Vector3.up * g.rig.height * targetY, Quaternion.Euler(3, 180, tilt), dist, fov, w, h, new Color(0, 0, 0, 0)); g.gameObject.SetActive(false); Destroy(g.gameObject); return t;
    }
    public static Texture Portrait(string id) { Texture2D t; string k = "p_" + id; if (pics.TryGetValue(k, out t) && t) return t; float hy = HeightOf(id); t = Shoot(id, Pose.Idle, -14, 1 - .165f / hy, 1.02f, 384, 384, "Fun", 3); if (t) pics[k] = t; return t; }
    /// Whole person on a transparent ground for the choice of the player.
    public static Texture Standing(string model) { if (model == "hana") model = "hana_base"; return Shoot(model, model != "p_joca" ? Pose.HandsOnHips : Pose.Idle, -14, 1.04f / HeightOf(model), 4.75f, 420, 860, "Fun", 0); }
    static float HeightOf(string id) { var p = Resources.Load<GameObject>("Girls/" + Model(id)); var r = p ? p.GetComponent<GirlRig>() : null; return r ? r.height : 1.6f; }

    /// Large transparent half-body picture (768x1024) for the dialogue screen. emotion: "", Fun, Joy, Angry, Sorrow, Surprised, Wink, Shy, Smug. Cached (the last 24).
    public static Texture Bust(string id, string emotion = "Fun")
    {
        Texture2D t; string k = "b_" + id + "_" + emotion; if (pics.TryGetValue(k, out t) && t) return t; float hy = HeightOf(id);
        Pose p = emotion == "Joy" ? Pose.Clap : emotion == "Angry" ? Pose.ArmsCrossed : emotion == "Sorrow" ? Pose.Shy : emotion == "Surprised" ? Pose.Shock : emotion == "Shy" ? Pose.Shy : emotion == "Smug" ? Pose.HandsOnHips : emotion == "Wink" ? Pose.Point : Pose.Idle;
        t = Shoot(id, p, -13, 1 - .36f / hy, 2.25f, 768, 1024, emotion, 0); if (!t) return null; pics[k] = t; busts.Enqueue(k); if (busts.Count > 24) { var o = busts.Dequeue(); if (pics.TryGetValue(o, out t) && t) Destroy(t); pics.Remove(o); return pics[k]; } return pics[k];
    }
    static readonly Queue<string> busts = new Queue<string>();

    /// variant 0 = half body poster with graphic background, 1 = full body, 2 = square transparent-background decal
    public static Texture Poster(string id, int variant = 0)
    {
        Texture2D t; string k = "o_" + id + variant; if (pics.TryGetValue(k, out t) && t) return t; int w = variant == 2 ? 768 : 512, h = 768;
        t = Shoot(id, variant == 1 ? Pose.Cheer : Pose.Wave, variant == 2 ? 14 : -16, variant == 1 ? .56f : .76f, variant == 1 ? 5.2f : 2.35f, w, h, "Joy", variant == 2 ? 6 : -5); if (!t) return null;
        int seed = Mathf.Abs(id.GetHashCode() + variant * 7); string[][] pal = { new[] { "ff8fc0", "ffe08a" }, new[] { "7fd6ff", "fff2c0" }, new[] { "ffcf4a", "ff7a8a" }, new[] { "9be8b0", "ffe9f3" }, new[] { "b9a0ff", "ffd0e8" } }; var a = Kit.Hex(pal[seed % 5][0]); var b2 = Kit.Hex(pal[seed % 5][1]); var px = t.GetPixels(); Vector2 c = new Vector2(w * .5f, h * .52f);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                var p = px[y * w + x]; float al = Mathf.Clamp01(p.a); Vector2 d = new Vector2(x, y) - c; Color bg; float ang = Mathf.Atan2(d.y, d.x) / Mathf.PI * 12; bool ray = Mathf.Repeat(ang, 2) < 1; bg = ray ? a : Color.Lerp(a, b2, .55f); float ht = Mathf.Repeat(x + (y / 18 % 2) * 9, 18) - 9, hv = Mathf.Repeat(y, 18) - 9; if (ht * ht + hv * hv < 20 * (1 - y / (float)h)) bg = Color.Lerp(bg, Color.white, .55f);
                bool edge = x < 14 || y < 14 || x > w - 15 || y > h - 15; if (edge) bg = Color.white; if (variant == 2) { float r = d.magnitude / (w * .47f); bg.a = r < 1 ? (r > .95f ? 1 : .92f) : 0; if (r > .95f && r < 1) bg = Color.white; al = r < 1 ? al : 0; } else bg.a = 1;
                var o = Color.Lerp(bg, p, al); o.a = Mathf.Max(bg.a, 0) * (1 - al) + al; if (variant != 2 && edge) o = Color.white; px[y * w + x] = o;
            }
        t.SetPixels(px); t.Apply(true); pics[k] = t; return t;
    }
}
