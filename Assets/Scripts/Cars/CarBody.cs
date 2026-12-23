using System.Collections.Generic;
using UnityEngine;

/// The visible body of a vehicle: loads the Blender model, gives every part its material, and moves doors, lids, wheel, needles, wipers and lamps.
/// Root at ground level, +Z forward.
public class CarBody
{
    readonly CarDef d; readonly float[] p; Transform root; public Transform lid, steering, boot; public Material paint, trim, light, glass, mirror; public Renderer decal; public bool endLid, van, moto; public Vector3 seat; public CarModel model;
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
            bool small = q.mat == "glass" || q.mat == "light" || q.mat == "mirror" || q.part.StartsWith("needle") || q.part.StartsWith("wiper") || q.part == "lever"; r.shadowCastingMode = small ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        }
        foreach (var s in new[] { "L", "R" }) { var m = Part("mir" + s); var dr = Part("door" + s); if (m && dr) m.SetParent(dr, true); } if (moto) foreach (var kv in node) if (kv.Key.StartsWith("mir") || kv.Key.StartsWith("needle")) kv.Value.SetParent(Part("steer"), true);
        lid = Part(d.rear && !moto ? "boot" : "hood"); if (!lid) lid = Kit.Node(root, Vector3.zero, "lid").transform; boot = Part(d.rear ? "hood" : "boot"); steering = Part("steer"); Decal();
        lod = root.gameObject.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.17f, near.ToArray()), new LOD(.006f, far.ToArray()) }); lod.size = Mathf.Max(2, d.len); lod.localReferencePoint = new Vector3(0, d.hgt / 2, 0);
        seat = moto ? new Vector3(0, p[2], p[5]) : new Vector3(-.36f, van ? .72f : (d.top > 0 ? d.top : d.hgt) - 1.06f, p[5] - (van ? 1.0f : d.body == "beetle" ? .92f : d.body == "roadster" || d.body == "pickup" ? .82f : .98f));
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

    public float DoorWant { get { return Mathf.Max(wantL, wantR); } } public void Door(int side, bool open) { if (side < 0) wantL = open ? 1 : 0; else wantR = open ? 1 : 0; }
    /// Everything that moves. lidOpen 0..1.
    public void Animate(float dt, float lidOpen, float steer)
    {
        if (!moto) lid.localEulerAngles = new Vector3((endLid ? 100 : d.rear ? 62 : -62) * lidOpen, 0, 0); if (steering) steering.localRotation = moto ? Quaternion.AngleAxis(steer * 34, Quaternion.Euler(-d.rake, 0, 0) * Vector3.up) : Quaternion.Euler(van ? 48 : 22, 0, -steer * 320);
        if (doorL != wantL || doorR != wantR) { doorL = Mathf.MoveTowards(doorL, wantL, dt * 2.6f); doorR = Mathf.MoveTowards(doorR, wantR, dt * 2.6f); Swing("doorL", doorL, 1); Swing("doorR", doorR, -1); }
        float b = Mathf.MoveTowards(bootA, bootOpen ? 1 : 0, dt * 1.6f); if (b != bootA) { bootA = b; if (boot) boot.localEulerAngles = new Vector3(Mathf.SmoothStep(0, 1, b) * (d.rear ? -58 : 74), 0, 0); }
    }
    void Swing(string n, float a, int sg) { var t = Part(n); if (t) t.localEulerAngles = new Vector3(0, Mathf.SmoothStep(0, 1, a) * 64 * sg, 0); }
    /// Gauge pointer: t 0..1 between two dial angles.
    public void Needle(string n, float t, float a0, float a1) { var q = Part("needle" + n); if (q) q.localRotation = Quaternion.Euler(moto ? 40 : 4, 0, Mathf.Lerp(a0, a1, t)); }
    static readonly Vector3 wipeAx = new Vector3(0, .62f, .78f);
    public void Wipe(float a) { for (int i = 0; i < 2; i++) { var w = Part(i == 0 ? "wiper0" : "wiper1"); if (w) w.localRotation = Quaternion.AngleAxis(a * 78, wipeAx); } }
    public void Lamps(float head, float tail, float right, float left, float rev, float fog, float dash) { light.SetVector("_L0", new Vector4(head, right, left, tail)); light.SetVector("_L1", new Vector4(rev, fog, 0, 0)); trim.SetFloat("_Dash", dash); }
    public void Warn(Vector4 w) { trim.SetVector("_Warn", w); }
    public void Wear(float di, float ru) { if (Mathf.Abs(di - dirt) > .004f) { dirt = di; paint.SetFloat("_Dirt", di); trim.SetFloat("_Dirt", di * .8f); light.SetFloat("_Dirt", di * .7f); glass.SetFloat("_Dirt", di * .6f); } if (Mathf.Abs(ru - rust) > .01f) { rust = ru; paint.SetFloat("_Rust", ru); trim.SetFloat("_Rust", ru * .5f); paint.SetFloat("_Fade", Mathf.Clamp01(ru * 1.4f)); } }
    public void Free() { foreach (var m in new[] { paint, trim, light, glass }) if (m) Object.Destroy(m); }
}
