using System;
using System.Collections.Generic;
using UnityEngine;

/// The tall one. Seen once, for a few seconds, by whoever lights the third lamp. It does nothing. It only looks. The flag "mt_visto" makes sure that it never comes back in this save.
public class Vulto : MonoBehaviour
{
    /// 0..1: how silent the forest is. The background noise asks for it.
    public static float Quiet { get { return Soundscape.Hush; } set { Soundscape.Hush = Mathf.Clamp01(value); } }
    public static bool Seen { get { return Story.Has("mt_visto"); } }
    static float fog; public static float FogNow { get { return fog; } } static Vulto keeper;
    /// Fog on top of the weather's own, kept while asked for.
    static float want; public static void Fog(float d) { want = d; if (!keeper) keeper = new GameObject("neblina").AddComponent<Vulto>(); }
    void LateUpdate()
    {
        if (this != keeper) return; fog = Mathf.MoveTowards(fog, want, Time.deltaTime * (want > fog ? .022f : .03f) * (want > .08f ? 5 : 1)); if (fog <= 0 && want <= 0) { Destroy(gameObject); return; } RenderSettings.fogDensity = Mathf.Max(RenderSettings.fogDensity, fog); float k = Mathf.Clamp01(fog / .05f); RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(.085f, .103f, .128f), k * .9f); RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.10f, .12f, .15f), k * .6f); var sky = RenderSettings.skybox; if (sky) { sky.SetColor("_Hor", Color.Lerp(sky.GetColor("_Hor"), RenderSettings.fogColor, k)); sky.SetColor("_Top", Color.Lerp(sky.GetColor("_Top"), RenderSettings.fogColor * .8f, k * .94f)); sky.SetFloat("_Night", Mathf.Lerp(sky.GetFloat("_Night"), 0, k)); sky.SetFloat("_Cloud", Mathf.Lerp(sky.GetFloat("_Cloud"), .05f, k)); }
    }

    /// Is this point really in the picture, with nothing solid before it?
    public static bool InView(Camera c, Vector3 p, float edge = .1f) { var v = c.WorldToViewportPoint(p); return v.z > 0 && v.x > edge && v.x < 1 - edge && v.y > .04f && v.y < .97f && !Physics.Linecast(c.transform.position, p, 1, QueryTriggerInteraction.Ignore); }

    public class Body
    {
        public GameObject g; Transform head, l, r; readonly List<Renderer> eyes = new List<Renderer>(); Material m, eye; public float yaw, turn, tilt, open, fade; GameObject back; Material mist;
        public Body(Vector3 at, float face)
        {
            yaw = face; g = Kit.Node(null, at, "vulto", new Vector3(0, face, 0)); var b = Kit.Model("Models/world/comprido", g.transform, Vector3.zero, 180); head = Kit.Part(b, "head"); l = Kit.Part(b, "armL"); r = Kit.Part(b, "armR"); m = new Material(Kit.Sh("Vulto")); m.SetFloat("_Foot", at.y); eye = new Material(Kit.Sh("Particle")) { mainTexture = Kit.Tex("vulto_olho", 32, 32, (u, v) => { float d = new Vector2(u - .5f, v - .5f).magnitude * 2; return new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d) + Mathf.Clamp01((.34f - d) * 9)); }, false) }; eye.SetFloat("_Dst", 1);
            foreach (var x in b.GetComponentsInChildren<Renderer>()) { x.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (!x.name.StartsWith("eye")) { x.sharedMaterial = m; continue; } x.enabled = false; }
            hq = head.localRotation; lq = l.localRotation; rq = r.localRotation; foreach (int s in new[] { -1, 1 }) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g.transform, false); q.transform.localScale = new Vector3(.062f, .10f, 1); var e = q.GetComponent<Renderer>(); e.sharedMaterial = eye; e.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; eyes.Add(e); }
            // pale air behind it, so that the shape is always darker than the night
            back = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(back.GetComponent<Collider>()); back.transform.SetParent(g.transform, false); mist = new Material(Kit.Sh("Particle")) { mainTexture = Kit.Tex("vulto_ar", 64, 64, (u, v) => { float d = new Vector2(u - .5f, (v - .42f) * .9f).magnitude * 2; float k = Mathf.Clamp01(1 - d); return new Color(1, 1, 1, k * k * (3 - 2 * k)); }, false) }; mist.SetFloat("_Dst", 1); back.GetComponent<Renderer>().sharedMaterial = mist; back.transform.localScale = new Vector3(11, 9, 1); Set();
        }
        readonly Quaternion hq, lq, rq; Vector3 Head { get { return g.transform.TransformPoint(new Vector3(0, 3.28f, .11f)); } }
        public Vector3[] Points { get { var p = g.transform.position; return new[] { p + Vector3.up * 3.25f, p + Vector3.up * 2.3f, p + Vector3.up * 1.2f }; } }
        public void Set()
        {
            var cam = Game.I.player.cam.transform; m.SetFloat("_Fade", fade); g.transform.rotation = Quaternion.Euler(0, yaw, 0); float sway = Mathf.Sin(Time.time * .7f); head.localRotation = hq; head.Rotate(Vector3.up, turn, Space.World); head.Rotate(Quaternion.AngleAxis(turn, Vector3.up) * g.transform.forward, tilt + sway * .8f, Space.World); l.localRotation = lq; l.Rotate(g.transform.forward, sway * 1.2f, Space.World); r.localRotation = rq; r.Rotate(g.transform.forward, -sway * .9f, Space.World);
            var f = Quaternion.AngleAxis(turn, Vector3.up) * g.transform.forward; var side = Quaternion.AngleAxis(tilt, f) * Vector3.Cross(Vector3.up, f).normalized; var up = Vector3.Cross(f, side); for (int i = 0; i < 2; i++) { var e = eyes[i].transform; e.position = head.position + up * .15f + f * .115f + side * (i == 0 ? -.045f : .045f); e.rotation = Quaternion.LookRotation(e.position - cam.position); } var c = new Color(.80f, .86f, .72f, open * fade); Tint(eye, eyes[0], c); Tint(eye, eyes[1], c);
            var d = g.transform.position - cam.position; d.y = 0; back.transform.position = g.transform.position + d.normalized * 2.2f + Vector3.up * 2.6f; back.transform.rotation = Quaternion.LookRotation(d); Tint(mist, back.GetComponent<Renderer>(), new Color(.05f, .06f, .075f, .5f * Mathf.Clamp01(fade * 1.4f)));
        }
        /// The particle shader reads vertex colours.
        static readonly List<Color> cs = new List<Color>(); static void Tint(Material _, Renderer r, Color c) { var me = r.GetComponent<MeshFilter>().mesh; cs.Clear(); for (int i = 0; i < 4; i++) cs.Add(c); me.SetColors(cs); }
        /// Turns the face towards the eyes of whoever looks, up to 80 degrees from the body.
        public float Want { get { var d = Game.I.player.cam.transform.position - g.transform.position; return Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -82, 82); } }
        public void Gone() { if (g) Destroy(g); }
    }
}

/// The few seconds. Waits until the player really looks at it.
public class MeetAct : Act
{
    enum St { Wait, Stand, Look, Close, After } St st; float t, looked, dark, torch0 = -1, lamp; Vulto.Body b; AudioSource hum; int gap = -1; bool said, breath; public static string Info = "";
    static Player P { get { return Game.I.player; } } bool In { get { return !P.Driving && new Vector2(P.transform.position.x - Mato.Clear2.x, P.transform.position.z - Mato.Clear2.y).magnitude < 12; } } static bool Night { get { return Game.I.hour >= 21 || Game.I.hour < 4.5f; } }
    public override string Text { get { return !Night ? "Os três lampiões precisam estar acesos à noite. Volte à clareira depois das 21h." : st == St.After ? "" : In ? "..." : "Volte para a clareira. O lampião de lá está aceso."; } } public override Vector3? At { get { return ValeVila.Praca; } }
    public override void Start() { if (Vulto.Seen) Done = true; }
    /// A gap that is in the picture, not in the middle of it, with free sight to head, chest and knees.
    int Find() { var c = P.cam; int best = -1; float bd = 1e9f; for (int i = 0; i < Mato.Gaps; i++) { var p = Mato.Gap(i); float d = Vector3.Distance(p, c.transform.position); if (d < 7.5f || d > 26) continue; bool ok = true; foreach (float h in new[] { 3.2f, 2.2f, 1.2f }) ok &= Vulto.InView(c, p + Vector3.up * h, .14f); if (!ok) continue; float off = Mathf.Abs(c.WorldToViewportPoint(p + Vector3.up * 2).x - .5f), q = Mathf.Abs(d - 14) * .03f + Mathf.Abs(off - .2f); if (q < bd) { bd = q; best = i; } } return best; }
    bool Watched { get { int n = 0; foreach (var p in b.Points) if (Vulto.InView(P.cam, p, .05f)) n++; return n >= 2; } }
    void Torch(float k) { var l = P.Torch; if (!l) return; if (torch0 < 0) torch0 = l.intensity; l.intensity = torch0 * k; } void TorchBack() { if (torch0 >= 0 && P && P.Torch) P.Torch.intensity = torch0; torch0 = -1; }
    public override void Tick(float dt)
    {
        if (Done || Game.I.panel != null) return; t += dt; if (!Night || !In && st < St.Look) { if (st == St.Stand && b != null) { b.fade = Mathf.MoveTowards(b.fade, 0, dt); b.Set(); if (b.fade <= 0) { b.Gone(); b = null; st = St.Wait; } } else t = 0; Calm(dt); return; }
        if (st < St.Close) { lamp = Mathf.MoveTowards(lamp, 1, dt / 6); Vulto.Quiet = lamp; Vulto.Fog(.05f * lamp); if (!hum) hum = MatoSound.Hum(Mato.Clareira + Vector3.up * 3, 0); hum.volume = lamp * (st == St.Look ? .25f : .75f) * Settings.SfxVol; float f = Mathf.PerlinNoise(Time.time * 9, 3); if (st != St.Look) Torch(lamp > .5f && f > .62f ? .25f + UnityEngine.Random.value * .5f : 1); if (lamp >= .7f && !said) { said = true; Game.I.Say("Silêncio. Nem grilo, nem sapo, nem vento.", UI.Cream); } }
        switch (st)
        {
            case St.Wait: if (t < 6.5f) return; gap = Find(); if (gap < 0) return; { var p = Mato.Gap(gap); var d = P.cam.transform.position - p; b = new Vulto.Body(p, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + (gap % 2 == 0 ? 62 : -62)); st = St.Stand; looked = 0; t = 0; } return;
            case St.Stand: // it stands there sideways like a trunk, until somebody has really looked at it
                b.fade = Mathf.MoveTowards(b.fade, 1, dt / 1.8f); b.Set(); if (Vector3.Distance(P.transform.position, b.g.transform.position) < 5.5f) looked += 1; if (Watched && b.fade > .55f) looked += dt; else looked = Mathf.Max(0, looked - dt * .3f);
                if (looked > 1.1f) { st = St.Look; t = 0; Story.Set("mt_visto"); Story.Set("mt_x", b.g.transform.position.x); Story.Set("mt_z", b.g.transform.position.z); Info = "gap " + gap + ", " + Vector3.Distance(P.transform.position, b.g.transform.position).ToString("F1") + " m"; StoryBus.Fire("vale_visto"); }
                return;
            case St.Look: // the face comes round, two pale points, the head leans over, slowly
                Torch(Mathf.PerlinNoise(Time.time * 14, 7) > .5f ? .55f : .22f); { float k = Mathf.SmoothStep(0, 1, (t - .3f) / 2.2f), q = Mathf.SmoothStep(0, 1, (t - 2.6f) / 2.4f); b.turn = b.Want * k; b.open = Mathf.Clamp01((t - .9f) / 1.4f) * (t > 5.6f && t < 5.75f ? 0 : 1); b.tilt = 27 * q; b.Set(); } if (t > 2.2f && !breath) { breath = true; MatoSound.Breath(b.g.transform.position + Vector3.up * 3); }
                if (t > 6.6f || t > 3 && Vector3.Distance(P.transform.position, b.g.transform.position) < 6) { st = St.Close; t = 0; } return;
            case St.Close: // the fog closes, the torch dies, and there is nothing
                Vulto.Fog(.24f); Torch(Mathf.Clamp01(1 - t * 3) * .3f); if (hum) hum.volume = Mathf.Max(0, hum.volume - dt); b.open = Mathf.Clamp01(1 - (t - .5f) / 1.2f); b.fade = Mathf.Clamp01(1 - (t - 1) / 1.6f); b.Set(); if (t > 2.8f) { b.Gone(); b = null; st = St.After; t = 0; Vulto.Fog(0); if (hum) UnityEngine.Object.Destroy(hum.gameObject); } return;
            case St.After: Torch(Mathf.Clamp01((t - .6f) / .8f)); Vulto.Quiet = Mathf.Clamp01(1 - (t - 3) / 5); if (t > 3.4f && t - dt <= 3.4f) Game.I.Say("Um grilo. Depois outro. Depois todos.", UI.Cream); if (t > 7) { Calm(99); Done = true; } return;
        }
    }
    void Calm(float dt) { lamp = Mathf.MoveTowards(lamp, 0, dt / 3); Vulto.Quiet = lamp; Vulto.Fog(0); TorchBack(); if (hum) { hum.volume = Mathf.Max(0, hum.volume - dt); if (hum.volume <= 0) UnityEngine.Object.Destroy(hum.gameObject); } }
    public override void Stop() { Vulto.Quiet = 0; Vulto.Fog(0); TorchBack(); if (hum) UnityEngine.Object.Destroy(hum.gameObject); if (b != null) b.Gone(); b = null; }
    public override void Test() { if (!Night) Game.I.hour = 22.4f; if (P.Driving) P.Leave(); if (!In) P.Teleport(Mato.Clareira + new Vector3(-1, .2f, -1), 0); }
    public string State { get { return st + " t " + t.ToString("F1") + " looked " + looked.ToString("F1"); } } public Vulto.Body It { get { return b; } }
}

/// What it left: a figure of black wood with two pale stones. Rides on the bonnet and never takes its eyes off you.
public class Vigia : MonoBehaviour
{
    public const string Id = "vale_vigia"; Transform head; Quaternion q0; Material eye; Transform body;
    public static GameObject Make(Transform p, Vector3 at, float scale, float yaw = 0) { var g = Kit.Node(p, at, "vigia", new Vector3(0, yaw, 0)); var b = Kit.Model("Models/world/vigia", g.transform, Vector3.zero, 180, scale); var v = g.AddComponent<Vigia>(); v.head = Kit.Part(b, "head"); v.q0 = v.head.localRotation; v.body = g.transform; return g; }
    void LateUpdate()
    { // the head follows whoever walks by: slowly, and only while nobody could swear that it moved
        if (!Game.I || !Game.I.player || !head) return; var c = Game.I.player.cam.transform.position; var d = c - transform.position; if (d.sqrMagnitude > 400) return; float a = Mathf.Clamp(Mathf.DeltaAngle(body.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -150, 150); now = Mathf.MoveTowardsAngle(now, a, Time.deltaTime * 26); head.localRotation = q0; head.Rotate(body.up, now, Space.World);
    }
    float now;
    public static bool Owned { get { return Story.Has("mt_vigia"); } } static bool on;
    /// The PC's shop must not know it before the player has it: it is registered when it is found (or when a save has it).
    public static void Keep()
    {
        if (!Owned) { if (Cosmetics.Get(Id) != null) { Cosmetics.All.RemoveAll(c => c.id == Id); Cosmetics.Owned.Remove(Id); Cosmetics.Worn.Remove(Id); on = false; foreach (var c in Car.All) { var o = c ? c.transform.Find("vigia_capo") : null; if (o) Destroy(o.gameObject); } Shelf(); } return; }
        if (Cosmetics.Get(Id) == null) { bool worn = !Story.Has("mt_vigia_off"); Cosmetics.Add(new Cosmetic { id = Id, cat = "Carro", group = "carro_capo", name = "O Vigia", note = "Madeira preta, duas pedras claras. Vai no capô. Peça única: ninguém fez, ninguém vende.", price = 0, pic = Pic, apply = w => { on = w; if (Owned) Story.Set("mt_vigia_off", w ? 0 : 1); } }); Cosmetics.Owned.Add(Id); if (worn) Cosmetics.Wear(Id, true); }
        foreach (var c in Car.All) if (c && !c.Moto) { var o = c.transform.Find("vigia_capo"); bool want = on && c.owned; if (want && !o) Fit(c); else if (!want && o) Destroy(o.gameObject); else if (o) { bool up = c.hoodOpen && !c.def.rear; if (o.gameObject.activeSelf == up) o.gameObject.SetActive(!up); /* an open bonnet would leave it in the air */ } }
        Shelf();
    }
    static Texture2D pic; static Texture Pic() { if (pic) return pic; if (Event.current != null && Event.current.type != EventType.Repaint) return null; var g = Make(null, new Vector3(0, -330, 0), 1, 0); Kit.SetLayer(g, 20); var b = Kit.LocalBounds(g); pic = PartIcon.Snap(g.transform.position + b.center, Quaternion.Euler(8, 200, 0), Mathf.Max(.03f, b.extents.magnitude) * 3f, 26, 384, 320); g.SetActive(false); Destroy(g); return pic; }
    /// On the nose of the bonnet, wherever this car has its nose.
    static void Fit(Car c)
    {
        var root = Kit.Node(c.transform, Vector3.zero, "vigia_capo"); float z = c.def.len / 2 - .22f, y = -1; foreach (var f in c.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh || !f.sharedMesh.isReadable || !f.GetComponent<Renderer>().enabled || f.transform.IsChildOf(root.transform)) continue; var bb = f.GetComponent<Renderer>().bounds; if (bb.size.sqrMagnitude < .3f) continue; var m = f.transform; foreach (var v in f.sharedMesh.vertices) { var q = c.transform.InverseTransformPoint(m.TransformPoint(v)); if (Mathf.Abs(q.x) < .16f && q.z > z - .16f && q.z < z + .12f && q.y > y && q.y < c.def.hgt * .86f) y = q.y; } }
        if (y < 0) { var p = c.def.prof; y = p[1]; } Make(root.transform, new Vector3(0, y - .003f, z - .04f), 1.5f, 0);
    }
    /// In the workshop it stands on the trophy shelf while it is not on a car.
    static GameObject shelf; static void Shelf() { bool want = Owned && !on; if (want && !shelf) { shelf = Kit.Node(Story.Root, new Vector3(-1.5f, 2.96f, 21.72f), "prateleira_vigia"); Kit.Box(shelf.transform, Vector3.zero, new Vector3(.36f, .04f, .24f), FestKit.Wood); Make(shelf.transform, new Vector3(0, .02f, 0), 1.9f, 180); } if (shelf && shelf.activeSelf != want) shelf.SetActive(want); }
    public static void Get() { if (Owned) return; Story.Set("mt_vigia"); Keep(); Sfx.Play("win", .7f); StoryBus.Fire("vale_vigia"); }
    /// Lying where it stood.
    public static void Lying(Transform t) { Make(t, Vector3.zero, 1.6f, 200); }
}
