using System.Collections.Generic;
using UnityEngine;

/// The visible body of a vehicle: loads the Blender model, gives every part its material, and moves doors, lids, wheel, needles, wipers and lamps.
/// Root at ground level, +Z forward.
public class CarBody
{
    readonly CarDef d; readonly float[] p; Transform root, deck; public Transform lid, steering, boot; public Material paint, trim, light, glass, mirror; public Renderer decal; public bool endLid, van, moto; public Vector3 seat; public CarModel model;
    readonly Dictionary<string, Transform> node = new Dictionary<string, Transform>(); public LODGroup lod; readonly List<Renderer> near = new List<Renderer>(), far = new List<Renderer>();
    public static readonly string[] MirrorNames = { "mirL", "mirIn", "mirR" }; public readonly Renderer[] mirrors = new Renderer[3];
    float doorL, doorR, wantL, wantR, bootA; public bool bootOpen; float dirt = -1, rust = -1; static Material mirMat; static readonly Dictionary<string, Mesh> decals = new Dictionary<string, Mesh>();
    public CarBody(CarDef def, float wheelR) { d = def; p = d.prof; van = d.body == "van"; moto = d.kind == Kind.Moto; endLid = d.id == "brasilia" || van && d.rear; }

    public Transform Part(string n) { Transform t; return node.TryGetValue(n, out t) ? t : null; }
    public void Build(Transform car, Color color)
    {
        root = Kit.Node(car, Vector3.zero, "body").transform; model = CarModel.Get(d.id);
        paint = new Material(Kit.Sh("Paint")) { color = color }; paint.SetColor("_Color2", d.color2); paint.SetFloat("_Flake", d.flake); trim = new Material(CarModel.Sh("CarTrim")); light = new Material(CarModel.Sh("CarLight")); glass = new Material(CarModel.Sh("CarGlass")); foreach (var m in new[] { paint, trim, light, glass }) m.SetFloat("_Wb", d.wb / 2); if (!mirMat) mirMat = new Material(CarModel.Sh("CarMirror")); mirror = mirMat;
        foreach (var q in model.pieces)
        {
            if (q.part.StartsWith("wheel") || q.part.StartsWith("lodw") || q.part == "tank") continue; var r = Kit.MeshObj(Node(q.part), q.mesh, Mat(q.mat), Vector3.zero, null, null, q.mat).GetComponent<MeshRenderer>(); (q.part == "lod" ? far : near).Add(r); int mi = System.Array.IndexOf(MirrorNames, q.part); if (mi >= 0) mirrors[mi] = r;
            bool small = q.mat == "glass" || q.mat == "light" || q.mat == "mirror" || q.part.StartsWith("needle") || q.part.StartsWith("wiper") || q.part == "lever" || q.part == "gear" || q.part == "key" || q.part == "hbrake"; r.shadowCastingMode = small ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        }
        if (!moto) MirrorFix.Place(model, d.id, mirrors); foreach (var s in new[] { "L", "R" }) { var m = Part("mir" + s); var dr = Part("door" + s); if (m && dr) m.SetParent(dr, true); } if (moto) foreach (var kv in node) if (kv.Key.StartsWith("mir") || kv.Key.StartsWith("needle") || kv.Key == "gear") kv.Value.SetParent(Part("steer"), true);
        lid = Part(d.rear && !moto ? "boot" : "hood"); if (!lid) lid = Kit.Node(root, Vector3.zero, "lid").transform; boot = Part(d.rear ? "hood" : "boot"); steering = Part("steer"); Decal();
        deck = CarDeck.Make(d, root, near); lod = root.gameObject.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.17f, near.ToArray()), new LOD(.006f, far.ToArray()) }); lod.size = Mathf.Max(2, d.len); lod.localReferencePoint = new Vector3(0, d.hgt / 2, 0);
        seat = moto ? new Vector3(0, p[2], p[5]) : new Vector3(-.36f, van ? .72f : (d.top > 0 ? d.top : d.hgt) - 1.06f, p[5] - (van ? 1.0f : d.body == "beetle" ? .92f : d.body == "roadster" || d.body == "pickup" || d.body == "gt" ? .82f : .98f)); Eye = FindEye();
    }
    /// The driver's eyes, local to the car: as low as the roof demands, as high as the dashboard and bonnet demand. Measured once per vehicle on its own meshes.
    public Vector3 Eye; public string eyeNote = ""; static readonly Dictionary<string, Vector3> eyes = new Dictionary<string, Vector3>(); static readonly Dictionary<string, string> notes = new Dictionary<string, string>();
    Vector3 FindEye()
    {
        if (moto) return seat + new Vector3(0, .74f, .10f); Vector3 e; if (eyes.TryGetValue(d.id, out e)) { eyeNote = notes[d.id]; return e; } e = seat + new Vector3(0, van ? .82f : .70f, van ? .05f : -.02f); float roof = 9, dash = -9, y0 = e.y;
        var low = new List<Vector2>(); var high = new List<Vector2>(); foreach (var q in model.pieces) { bool body = q.part == "shell" && q.mat != "glass" && q.mat != "light", hood = q.part == "hood" && q.mat == "paint"; if (!body && !hood) continue; var pv = model.pivot[q.part]; foreach (var v in q.mesh.vertices) { var w = v + pv; if (w.x < -.46f || w.x > -.26f || w.z < e.z + .22f) continue; var k = new Vector2(w.z - e.z, w.y); if (w.y > d.hgt - .23f && w.z < p[5]) high.Add(k); else if (w.y < Mathf.Min(y0 + .12f, d.hgt - .23f)) low.Add(k); } }
        System.Func<float, float> up = y => { float m = 90; foreach (var k in high) m = Mathf.Min(m, Mathf.Atan2(k.y - y, k.x) * Mathf.Rad2Deg); return m; }, down = y => { float m = 90; foreach (var k in low) m = Mathf.Min(m, Mathf.Atan2(y - k.y, k.x) * Mathf.Rad2Deg); return m; };
        float best = -99, by = y0, top = d.body == "roadster" ? d.hgt - .10f : d.hgt - .17f; for (float y = y0 - .06f; y <= Mathf.Max(top, y0); y += .01f) { float s = Mathf.Min(up(y) - 13, 0) * 1.2f + Mathf.Min(down(y) - 9, 0) - Mathf.Abs(y - y0) * 3; if (s > best) { best = s; by = y; roof = up(y); dash = down(y); } }
        if (d.eyeY > 0) by = d.eyeY; e.y = by; eyeNote = " up " + roof.ToString("F0") + " down " + dash.ToString("F0") + " moved " + (by - y0).ToString("F2"); notes[d.id] = eyeNote; return eyes[d.id] = e;
    }
    Transform Node(string part) { Transform t; if (node.TryGetValue(part, out t)) return t; return node[part] = Kit.Node(root, model.pivot[part], part).transform; }
    Material Mat(string m) { return m == "paint" ? paint : m == "glass" ? glass : m == "light" ? light : m == "mirror" ? mirror : trim; }
    /// Itasha picture (hidden until bought): the bonnet, or the back door of a van, once more with flat texture coordinates.
    void Decal()
    {
        string part = model.Has("hood") ? "hood" : "boot"; bool top = part == "hood"; var me = model.Find(part, "paint"); var n = Part(part); if (!me || !n) { decal = Kit.MeshObj(root, Kit.QuadMesh(), Kit.Glass(), Vector3.zero).GetComponent<Renderer>(); decal.enabled = false; return; }
        Mesh dm; string key = d.id + part; if (!decals.TryGetValue(key, out dm))
        {
            var v = me.vertices; var nr = me.normals; var t = me.triangles; var uv = new List<Vector2>(); var pos = new List<Vector3>(); var tt = new List<int>(); var b = me.bounds; float s = Mathf.Min(1.1f, b.size.x * .95f); for (int i = 0; i < v.Length; i++) { pos.Add(v[i] + nr[i] * .004f); uv.Add(top ? new Vector2(.5f - (v[i].x - b.center.x) / s, .5f - (v[i].z - b.center.z) / s) : new Vector2(.5f - (v[i].x - b.center.x) / s, .5f + (v[i].y - b.center.y + .1f) / s)); }
            for (int i = 0; i < t.Length; i += 3) { var q = nr[t[i]]; if (top ? q.y > .55f : q.z < -.55f) { tt.Add(t[i]); tt.Add(t[i + 1]); tt.Add(t[i + 2]); } } decals[key] = dm = Kit.Make(pos, tt, uv, new List<Vector3>(nr));
        }
        decal = Kit.MeshObj(n, dm, Kit.Glass(), Vector3.zero, null, null, "decal").GetComponent<Renderer>(); decal.enabled = false; decal.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; near.Add(decal);
    }

    // ---- door stickers and racing stripes: the painted mesh once more, a few millimetres higher
    readonly List<Renderer> stick = new List<Renderer>();
    void Overlay(string part, Material m, bool door)
    {
        var me = model.Find(part, "paint"); var n = Part(part); if (!me || !n) return; string key = d.id + part + (door ? "|side" : "|stripe"); Mesh dm; if (!decals.TryGetValue(key, out dm))
        {
            var v = me.vertices; var nr = me.normals; var t = me.triangles; var pv = model.pivot[part]; var uv = new List<Vector2>(); var pos = new List<Vector3>(); var tt = new List<int>(); var b = me.bounds; float s = b.size.y * .82f, sg = part.EndsWith("L") ? -1 : 1, cz = b.center.z, cy = b.center.y - b.size.y * .02f; for (int i = 0; i < v.Length; i++) { pos.Add(v[i] + nr[i] * (door ? .005f : .0055f)); uv.Add(door ? new Vector2(.5f + (v[i].z - cz) * sg / (s * .72f), .5f + (v[i].y - cy) / s) : new Vector2((v[i].x + pv.x) / .56f + .5f, .5f)); }
            for (int i = 0; i < t.Length; i += 3) { var q = nr[t[i]]; if (door ? Mathf.Abs(q.x) > .6f : q.y > .5f) { tt.Add(t[i]); tt.Add(t[i + 1]); tt.Add(t[i + 2]); } } if (tt.Count == 0) return; decals[key] = dm = Kit.Make(pos, tt, uv, new List<Vector3>(nr));
        }
        var r = Kit.MeshObj(n, dm, m, Vector3.zero, null, null, "sticker").GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; stick.Add(r);
    }
    static Material Film(Texture t, Color c) { var m = new Material(Kit.Sh("Glass")); if (t) { t.wrapMode = TextureWrapMode.Clamp; m.mainTexture = t; } m.color = c; m.SetFloat("_Glossiness", .8f); return m; }
    static readonly Dictionary<string, Material> films = new Dictionary<string, Material>();
    public void Stickers(string girl, string stripe)
    {
        foreach (var r in stick) if (r) Object.Destroy(r.gameObject); stick.Clear(); Material m; if (girl != null) { if (!films.TryGetValue(girl, out m) || !m) { var t = Girl.Poster(girl, 2); films[girl] = m = t ? Film(t, Color.white) : null; } if (m) { Overlay("doorL", m, true); Overlay("doorR", m, true); } }
        if (stripe != null) { if (!films.TryGetValue(stripe, out m) || !m) films[stripe] = m = Film(Kit.Tex("stripe", 128, 4, (u, w) => { float x = Mathf.Abs(u - .5f) * .56f; return new Color(1, 1, 1, Mathf.Clamp01((.075f - Mathf.Abs(x - .125f)) * 160 )); }), Kit.Hex(stripe)); foreach (var q in new[] { "hood", "shell", "boot" }) Overlay(q, m, false); }
    }

    public float DoorWant { get { return Mathf.Max(wantL, wantR); } } public void Door(int side, bool open) { if (side < 0) wantL = open ? 1 : 0; else wantR = open ? 1 : 0; }
    /// Everything that moves. lidOpen 0..1.
    public void Animate(float dt, float lidOpen, float steer)
    {
        if (!moto) lid.localEulerAngles = new Vector3((endLid ? 100 : d.rear ? 62 : -62) * lidOpen, 0, 0); CarDeck.Swing(deck, lidOpen); if (steering) steering.localRotation = moto ? Quaternion.AngleAxis(steer * 34, Quaternion.Euler(-d.rake, 0, 0) * Vector3.up) : Quaternion.Euler(van ? 48 : 22, 0, -steer * 320);
        if (doorL != wantL || doorR != wantR) { doorL = Mathf.MoveTowards(doorL, wantL, dt * 2.6f); doorR = Mathf.MoveTowards(doorR, wantR, dt * 2.6f); Swing("doorL", doorL, 1); Swing("doorR", doorR, -1); }
        float b = Mathf.MoveTowards(bootA, bootOpen ? 1 : 0, dt * 1.6f); if (b != bootA) { bootA = b; if (boot) boot.localEulerAngles = new Vector3(Mathf.SmoothStep(0, 1, b) * (d.rear ? -58 : 74), 0, 0); }
    }
    void Swing(string n, float a, int sg) { var t = Part(n); if (t) t.localEulerAngles = new Vector3(0, Mathf.SmoothStep(0, 1, a) * 64 * sg, 0); }
    /// Gauge pointer: t 0..1 between two dial angles.
    public void Needle(string n, float t, float a0, float a1) { var q = Part("needle" + n); if (q) q.localRotation = Quaternion.Euler(moto ? 40 : 4, 0, Mathf.Lerp(a0, a1, t)); }
    static readonly Vector3 wipeAx = new Vector3(0, .62f, .78f);
    public void Wipe(float a) { for (int i = 0; i < 2; i++) { var w = Part(i == 0 ? "wiper0" : "wiper1"); if (w) w.localRotation = Quaternion.AngleAxis(a * 78, wipeAx); } }
    public void Lamps(float head, float tail, float right, float left, float rev, float fog, float dash) { light.SetVector("_L0", new Vector4(head, right, left, tail)); light.SetVector("_L1", new Vector4(rev, fog, 0, 0)); trim.SetFloat("_Dash", dash); }
    // ---- instrument panel: warning lamps, gear drum, gear lever, handbrake lever, ignition key
    public static readonly string[] LampIds = { "oil", "battery", "temp", "engine", "brake", "handbrake", "fuel", "lights", "abs", "left", "right" }; readonly float[] lampAuto = new float[12], lampAsk = new float[12], lampNow = new float[12]; bool lampDirty;
    /// Lights a warning lamp (0..1) until it is set to 0 again. The car lights the obvious ones by itself (AutoLamp); the brighter of the two is shown.
    public void Lamp(string id, float on) { SetLamp(lampAsk, id, on); } public void AutoLamp(string id, float on) { SetLamp(lampAuto, id, on); }
    void SetLamp(float[] a, string id, float on) { for (int i = 0; i < LampIds.Length; i++) if (LampIds[i] == id) { if (a[i] != on) { a[i] = on; lampDirty = true; } return; } }
    float gX, gY, gDrum, handA = -1, keyA = -1; int gearWas = -9;
    /// Gear lever through its gate (left-right only in neutral), drum on the panel, handbrake and key. six: reverse lies to the far left, otherwise opposite fifth.
    public void Levers(int gear, float hand, int key, bool six, float dt)
    {
        if (lampDirty) { lampDirty = false; for (int i = 0; i < 12; i++) lampNow[i] = Mathf.Max(lampAuto[i], lampAsk[i]); trim.SetFloatArray("_Lamp", lampNow); }
        float tx = gear == 0 ? 0 : gear < 0 ? six ? 2 : -1 : 1 - (gear - 1) / 2, ty = gear == 0 ? 0 : gear < 0 ? six ? 1 : -1 : gear % 2 == 1 ? 1 : -1; if (gX != tx || gY != ty || gearWas == -9) { if (gearWas == -9) { gX = tx; gY = ty; } else if (gX != tx) { if (gY != 0) gY = Mathf.MoveTowards(gY, 0, dt * 14); else gX = Mathf.MoveTowards(gX, tx, dt * 14); } else gY = Mathf.MoveTowards(gY, ty, dt * 14); var l = Part("lever"); if (l) l.localRotation = Quaternion.Euler(gY * 11, 0, gX * 8); }
        float want = (gear < 0 ? 0 : gear + 1) * 45; if (gDrum != want || gearWas == -9) { gDrum = gearWas == -9 ? want : Mathf.MoveTowards(gDrum, want, dt * 420); var g = Part("gear"); if (g) g.localRotation = Quaternion.Euler(-gDrum, 0, 0); } gearWas = gear;
        if (Mathf.Abs(hand - handA) > .002f) { handA = hand; var h = Part("hbrake"); if (h) h.localRotation = Quaternion.Euler(-34 * hand, 0, 0); }
        float k = key * 48; if (keyA != k) { keyA = keyA < 0 ? k : Mathf.MoveTowards(keyA, k, dt * 420); var q = Part("key"); if (q) q.localRotation = Quaternion.AngleAxis(-keyA, keyAxis); }
    }
    static readonly Vector3 keyAxis = Quaternion.Euler(-4, 0, 0) * Vector3.forward;
    public void Wear(float di, float ru) { if (Mathf.Abs(di - dirt) > .004f) { dirt = di; paint.SetFloat("_Dirt", di); trim.SetFloat("_Dirt", di * .8f); light.SetFloat("_Dirt", di * .7f); glass.SetFloat("_Dirt", di * .6f); } if (Mathf.Abs(ru - rust) > .01f) { rust = ru; paint.SetFloat("_Rust", ru); trim.SetFloat("_Rust", ru * .5f); paint.SetFloat("_Fade", Mathf.Clamp01(ru * 1.4f)); } }
    public void Free() { foreach (var m in new[] { paint, trim, light, glass }) if (m) Object.Destroy(m); }
}
