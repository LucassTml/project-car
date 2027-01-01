using System;
using System.Collections.Generic;
using UnityEngine;

/// Free public bicycles: stations round the map, bicycles that may be left anywhere and find their way home. Riding is in BikesRide.cs, the rider's body in GirlBike.cs.
/// A bicycle left behind goes home after one game day, or at once when the player is more than 300 m away. Nothing here costs anything while the player is far.
public class Bikes : MonoBehaviour
{
    public class Station { public string id, name; public Vector3 pos; public float yaw; public int n; public GameObject go; public bool used; }
    public class Bike { public int id, slot; public Station home; public Transform t; public GameObject go; public Vector3 pos; public float yaw, left, pitch; public bool away, warned; }
    public static readonly List<Station> Stations = new List<Station>(); public static readonly List<Bike> All = new List<Bike>(); public static Bikes I; public static Bike Ridden; public static bool Riding { get { return Ridden != null; } }
    public static float km, top; public static int rides; public static readonly string[] Feats = { "bike_first", "bike_stations", "bike_10km", "bike_fast" };
    const float Day = 24, Far = 300; static readonly string[] Paint = { "e8542c", "2f7fc4", "f2b822", "3f9a5c" };

    // id, sign, x, z, heading of the front wheels, bicycles. Free spots found with SelfTest.Do["bikefind"], checked by the test "bike11".
    public static readonly string[] Plan = { "oficina:Oficina:12.9:-11.9:180:4", "igreja:Igreja:-88.4:10:0:4", "posto:Posto Ipê:112.5:-9.6:180:4", "cassino:Cassino:67:-10:180:4", "praca:Praça:-144:300:0:4", "avenida:Beira-mar:-248.2:-253.5:0:4", "praia:Praia:-309:-254.7:0:4",
        "apito:Vila do Apito:-281.7:-37.1:45:3", "mirante:Mirante:-551.6:242.2:45:3", "autodromo:Autódromo:204:30:0:4", "sitio:Sítio da Lara:-209:203:0:3", "cachoeira:Cachoeira:-582.5:114.2:0:3" };
    static float Now { get { return Game.I.day * 24f + Game.I.hour; } }

    public static void Build(Transform root)
    {
        Stations.Clear(); All.Clear(); Ridden = null; km = top = 0; rides = 0; I = Kit.Node(root, Vector3.zero, "Bikes").AddComponent<Bikes>(); int id = 0;
        foreach (var l in Plan) { var q = l.Split(':'); var s = new Station { id = q[0], name = q[1], pos = new Vector3(F(q[2]), 0, F(q[3])), yaw = F(q[4]), n = int.Parse(q[5]) }; Stations.Add(s); for (int i = 0; i < s.n; i++) All.Add(new Bike { id = id++, slot = i, home = s }); }
        SaveGame.Register("bikes", Save, Load);
    }
    static float F(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }

    // ---------- save ----------
    [Serializable] class One { public int i; public Vector3 p; public float y, t; public bool w; } [Serializable] class Sv { public float km, top; public int rides; public string used = ""; public List<One> away = new List<One>(); }
    public static string Save()
    {
        var v = new Sv { km = km, top = top, rides = rides }; foreach (var s in Stations) if (s.used) v.used += s.id + ","; foreach (var b in All) if (b.away) { bool r = b == Ridden; var p = r ? Game.I.player.transform.position : b.pos; v.away.Add(new One { i = b.id, p = p, y = r ? Game.I.player.Yaw : b.yaw, t = r ? Now : b.left, w = b.warned && !r }); } return JsonUtility.ToJson(v);
    }
    public static void Load(string js)
    {
        if (Riding && Game.I.player) Game.I.player.DropBike(); foreach (var b in All) Home(b); var v = string.IsNullOrEmpty(js) ? new Sv() : JsonUtility.FromJson<Sv>(js) ?? new Sv(); km = v.km; top = v.top; rides = v.rides; foreach (var s in Stations) s.used = ("," + v.used).Contains("," + s.id + ",");
        foreach (var o in v.away) if (o.i >= 0 && o.i < All.Count) { var b = All[o.i]; Put(b, o.p, o.y, 0); b.left = o.t; b.warned = o.w; }
    }

    // ---------- where the bicycles are ----------
    static Vector3 Slot(Bike b) { return b.home.pos + Quaternion.Euler(0, b.home.yaw, 0) * new Vector3((b.slot - (b.home.n - 1) / 2f) * Gap, .07f, -.18f); } const float Gap = .66f;
    static void Home(Bike b) { b.away = b.warned = false; b.pitch = 0; b.pos = Slot(b); b.yaw = b.home.yaw; Show(b); }
    /// Leaves a bicycle on its stand at this place.
    public static void Put(Bike b, Vector3 p, float yaw, float pitch) { b.away = true; b.warned = false; b.left = Now; b.pos = p; b.yaw = yaw; b.pitch = pitch; Show(b); }
    static void Show(Bike b) { if (b.t) { b.t.SetPositionAndRotation(b.pos, Quaternion.Euler(b.pitch, b.yaw, b.away ? 7 : 1.5f)); } }

    int turn; float slow;
    void Update()
    {
        if (!Game.I || !Game.I.player || Stations.Count == 0) return; var pl = Game.I.player; Vector3 me = pl.Driving ? pl.car.transform.position : pl.transform.position; if (Riding && pl.Driving) pl.DropBike();
        // one station and one bicycle per frame
        var s = Stations[turn % Stations.Count]; float d = Dist(s.pos, me); if (!s.go && d < 210) Rack(s); if (s.go) { bool on = d < 190 || Riding && d < 230; if (s.go.activeSelf != on) s.go.SetActive(on); }
        var b = All[turn % All.Count]; turn++; if (b == Ridden) return; d = Dist(b.pos, me); bool near = d < 175; if (near && !b.go) Make(b); if (b.go && b.go.activeSelf != near) b.go.SetActive(near); if (Game.I.title || !b.away) return;
        if (near && d > 2 && CarBoxes.In(b.pos, .05f) >= 0) { int k = CarBoxes.In(b.pos, .05f); b.pos = CarBoxes.Exit(k, b.pos, .4f); b.pos.y = CarBoxes.Floor(b.pos); Show(b); } // a vehicle drove over it: found lying beside, still whole
        float left = b.left + Day - Now; if (left < 1 && left > 0 && !b.warned && d < 40) { b.warned = true; Game.I.Say("A bicicleta que você deixou aqui volta para o ponto \"" + b.home.name + "\" em menos de uma hora. Se ainda for usar, monte nela.", UI.Yellow); }
        if ((left <= 0 || d > Far) && !Seen(b.pos, .6f, 90) && !Seen(Slot(b), .6f, 90)) Home(b);
    }
    static float Dist(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
    /// Would the player see it come or go?
    static bool Seen(Vector3 p, float up, float far) { var c = Game.I.player.cam; if (!c || !c.isActiveAndEnabled) return false; p.y += up; if ((p - c.transform.position).magnitude > far) return false; var v = c.WorldToViewportPoint(p); return v.z > 0 && v.x > -.12f && v.x < 1.12f && v.y > -.2f && v.y < 1.2f; }

    // ---------- looks ----------
    static GameObject src; static Mesh paint, dark, steel, lowP, lowD, glass, tail; static readonly Material[] col = new Material[4]; static Material mD, mS, mL, mT; public static Material LampOn;
    public static readonly Vector3 HubR = new Vector3(0, .335f, -.47f), HubF = new Vector3(0, .335f, .61f), Steer = new Vector3(0, .835f, .495f), Crank = new Vector3(0, .30f, 0), SteerAxis = new Vector3(0, .19f, -.04f).normalized;
    static Mesh Of(string n) { var t = Kit.Part(src, n); return t.GetComponent<MeshFilter>().sharedMesh; }
    static Mesh Join(params object[] q) { var c = new CombineInstance[q.Length / 2]; for (int i = 0; i < c.Length; i++) { c[i].mesh = Of((string)q[i * 2]); c[i].transform = (Matrix4x4)q[i * 2 + 1]; } var m = new Mesh { name = "bike" }; m.CombineMeshes(c, true, true); m.RecalculateBounds(); return m; }
    static Matrix4x4 M(Vector3 p, float x = 0) { return Matrix4x4.TRS(p, Quaternion.Euler(x, 0, 0), Vector3.one); }
    static void Prepare()
    {
        if (paint) return; src = Kit.Model("Models/world/bike", null, Vector3.zero); src.SetActive(false); DontDestroyOnLoad(src); for (int i = 0; i < 4; i++) { col[i] = Kit.ModelMat("C=" + Paint[i] + ";s=.6"); col[i].enableInstancing = true; } mD = Kit.ModelMat("C=1d2023;s=.3"); mS = Kit.ModelMat("C=c9ced4;s=.7;m=.85"); mL = Kit.ModelMat("C=fff4d0;s=.9"); mT = Kit.ModelMat("C=c01818;s=.8"); LampOn = Kit.Glow(Kit.Hex("fff0c8"), 2.4f); foreach (var m in new[] { mD, mS, mL, mT }) m.enableInstancing = true;
        var o = M(Vector3.zero); Vector3 pd = Vector3.up * .165f; paint = Join("frame_p", o, "steer_p", M(Steer)); steel = Join("frame_s", o, "steer_s", M(Steer), "wheel_s", M(HubR), "wheel_s", M(HubF, 9), "crank_s", M(Crank)); dark = Join("frame_d", o, "steer_d", M(Steer), "wheel_d", M(HubR), "wheel_d", M(HubF, 9), "pedal_d", M(Crank + pd + Vector3.right * .118f), "pedal_d", M(Crank - pd - Vector3.right * .118f)); lowP = Of("low_p"); lowD = Of("low_d"); glass = Join("lens", M(Steer)); tail = Of("tail");
    }
    static Renderer R(Transform p, Mesh m, Material a, bool shadow) { var r = Kit.MeshObj(p, m, a, Vector3.zero).GetComponent<Renderer>(); r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; return r; }
    static Material Tone(Bike b) { return col[(b.slot + Stations.IndexOf(b.home)) % 4]; }
    void Make(Bike b)
    {
        Prepare(); b.go = Kit.Node(transform, b.pos, "bicicleta"); b.t = b.go.transform; var p = Tone(b); var g = b.go.AddComponent<LODGroup>();
        var near = new[] { R(b.t, paint, p, true), R(b.t, dark, mD, true), R(b.t, steel, mS, false), R(b.t, glass, mL, false), R(b.t, tail, mT, false) }; var low = new[] { R(b.t, lowP, p, false), R(b.t, lowD, mD, false) }; g.SetLODs(new[] { new LOD(.085f, near), new LOD(.010f, low) }); g.RecalculateBounds();
        var c = b.go.AddComponent<BoxCollider>(); c.center = new Vector3(0, .55f, .02f); c.size = new Vector3(.5f, 1.05f, 1.75f); c.isTrigger = true; if (!b.away) { b.pos = Slot(b); b.yaw = b.home.yaw; } Show(b);
        Simple.On(b.go, () => b == Ridden || Riding ? null : b.away ? "[E] Pedalar\n<color=#e2dcc8>volta sozinha para o ponto \"" + b.home.name + "\"</color>" : "[E] Pegar a bicicleta\n<color=#e2dcc8>grátis; deixe onde quiser</color>", x => x.Mount(b), 2.6f); CarBoxes.Extras.Add(new CarBoxes.Extra { t = b.t, hx = .16f, hz = .85f });
    }
    /// Concrete pad, hoops and the sign.
    void Rack(Station s)
    {
        float hi = -99, lo = 99; var q = Quaternion.Euler(0, s.yaw, 0); float w = s.n * Gap + .3f; for (int i = 0; i < 6; i++) { float y = CarBoxes.Floor(new Vector3(s.pos.x, Guess(s.pos), s.pos.z) + q * new Vector3((i % 3 - 1) * w * .5f, 0, i < 3 ? -1 : 1)); hi = Mathf.Max(hi, y); lo = Mathf.Min(lo, y); } s.pos.y = hi;
        s.go = Kit.Node(transform, s.pos, "ponto_" + s.id, new Vector3(0, s.yaw, 0)); var t = s.go.transform; var conc = Buildings.M("a9a59b", .1f); var st = Buildings.M("2f7fc4", .5f); var wh = Buildings.M("f4f1e6", .4f); float deep = hi - lo + .12f;
        Kit.Box(t, new Vector3(0, .06f - deep / 2, 0), new Vector3(w, deep, 2.05f), conc); for (int i = 0; i < s.n; i++) { float x = (i - (s.n - 1) / 2f) * Gap + .14f; Kit.Pipe(t, new[] { new Vector3(x, .05f, .18f), new Vector3(x, .60f, .18f), new Vector3(x, .74f, .30f), new Vector3(x, .74f, .56f), new Vector3(x, .60f, .68f), new Vector3(x, .05f, .68f) }, .021f, Buildings.M("c9ced4", .7f, .85f), 8); Kit.Box(t, new Vector3(x - .14f, .068f, .43f), new Vector3(.07f, .012f, .62f), Buildings.M("e9e2c8", .2f), false); }
        float sx = -w / 2 + .10f; Kit.Cyl(t, new Vector3(sx, 1.12f, .86f), .032f, 2.2f, Buildings.M("3a4046", .5f, .4f), null, true, 10); var sg = Kit.Node(t, new Vector3(sx + .34f, 1.86f, .86f), "placa").transform; Kit.Box(sg, Vector3.zero, new Vector3(.86f, .62f, .035f), st, false); Kit.Box(sg, new Vector3(0, -.215f, 0), new Vector3(.86f, .19f, .045f), wh, false);
        foreach (int f in new[] { 0, 180 }) { var e = Kit.Node(sg, Vector3.zero, "f", new Vector3(0, f, 0)).transform; const float z = -.026f; foreach (float x in new[] { -.13f, .13f }) Kit.Torus(e, new Vector3(x, .06f, z), .085f, .011f, wh, new Vector3(90, 0, 0)); Kit.Pipe(e, new[] { new Vector3(-.13f, .06f, z), new Vector3(-.06f, .16f, z), new Vector3(.08f, .16f, z), new Vector3(.0f, .06f, z), new Vector3(-.13f, .06f, z) }, .009f, wh, 5); Kit.Pipe(e, new[] { new Vector3(.13f, .06f, z), new Vector3(.075f, .20f, z), new Vector3(.03f, .21f, z) }, .009f, wh, 5); Kit.Pipe(e, new[] { new Vector3(0, .06f, z), new Vector3(-.07f, .19f, z), new Vector3(-.10f, .19f, z) }, .009f, wh, 5); Kit.Text(e, new Vector3(0, -.215f, -.031f), s.name, s.name.Length > 11 ? .082f : .105f, Kit.Hex("08131f"), Vector3.zero); }
        Town.Merge(t, 0); foreach (var r in s.go.GetComponentsInChildren<Renderer>()) if (r.bounds.size.y < .5f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; foreach (var b in All) if (b.home == s && !b.away) { b.pos = Slot(b); Show(b); }
    }
    /// A height near the ground of a place, before looking exactly.
    static float Guess(Vector3 p) { float y = Land.Y(p.x, p.z); return Mathf.Max(y, -2) + .4f; }

    /// The moving bicycle under the rider: one for the whole game.
    public class Rig { public Transform root, lean, steer, wf, wr, crank, pl, pr; public Renderer paint, paint2, lens; public Light lamp; public int bike = -1; public float crankA; }
    static Rig rig; public static Rig Wheels(Bike b)
    {
        Prepare(); if (rig == null || !rig.root) { var g = new Rig { root = Kit.Node(I.transform, Vector3.zero, "bicicleta_viva").transform }; g.lean = Kit.Node(g.root, Vector3.zero, "lean").transform; g.paint = R(g.lean, Of("frame_p"), col[0], true); R(g.lean, Of("frame_d"), mD, true); R(g.lean, Of("frame_s"), mS, false); R(g.lean, tail, mT, false); g.wr = W(g.lean, HubR); g.steer = Kit.Node(g.lean, Steer, "steer").transform; g.paint2 = R(g.steer, Of("steer_p"), col[0], true); R(g.steer, Of("steer_s"), mS, false); R(g.steer, Of("steer_d"), mD, false); g.lens = R(g.steer, Of("lens"), mL, false); g.wf = W(g.steer, HubF - Steer); g.crank = Kit.Node(g.lean, Crank, "crank").transform; R(g.crank, Of("crank_s"), mS, false); g.pr = P(g.lean); g.pl = P(g.lean); g.lamp = Kit.Lamp(g.steer, new Vector3(0, -.05f, .15f), Kit.Hex("fff0cc"), 17, 1.7f); g.lamp.type = LightType.Spot; g.lamp.spotAngle = 62; g.lamp.transform.localRotation = Quaternion.Euler(12, 0, 0); g.lamp.enabled = false; rig = g; CarBoxes.Extras.Add(new CarBoxes.Extra { t = g.root, hx = .26f, hz = .9f }); /* people step out of its way like from a car */ }
        if (b != null) { rig.bike = b.id; rig.paint.sharedMaterial = rig.paint2.sharedMaterial = Tone(b); } rig.root.gameObject.SetActive(b != null); return rig;
    }
    static Transform W(Transform p, Vector3 at) { var t = Kit.Node(p, at, "roda").transform; R(t, Of("wheel_d"), mD, true); R(t, Of("wheel_s"), mS, false); return t; }
    static Transform P(Transform p) { var t = Kit.Node(p, Vector3.zero, "pedal").transform; R(t, Of("pedal_d"), mD, false); return t; }
    public static void Lit(Rig g, bool on) { if (g.lamp.enabled == on) return; g.lamp.enabled = on; g.lens.sharedMaterial = on ? LampOn : mL; }

    // ---------- counting ----------
    public static void Took(Bike b)
    {
        rides++; StoryBus.Fire("bike_ride", 1); Feat("bike_first"); if (!b.away && !b.home.used) { b.home.used = true; int n = 0; foreach (var s in Stations) if (s.used) n++; if (n == Stations.Count) Feat("bike_stations"); else if (n > 1) Game.I.Say("Pontos de bicicleta usados: " + n + " de " + Stations.Count + ".", UI.Yellow); }
    }
    static void Feat(string id) { StoryBus.Fire("feat:" + id, 1); }
    public static void Rode(float m, float v) { float a = km; km += m / 1000; if (a < 10 && km >= 10) Feat("bike_10km"); if (v > top) { if (top < 10.55f && v >= 10.55f) Feat("bike_fast"); top = v; } }
    static AudioClip ding; public static void Bell(Vector3 p)
    {
        if (!ding) { const int R0 = 32000, L = R0 * 9 / 10; var d = new float[L]; for (int i = 0; i < L; i++) { float t = i / (float)R0, u = t - .13f; float s = Mathf.Sin(t * 2 * Mathf.PI * 2350) * Mathf.Exp(-t * 9) + .5f * Mathf.Sin(t * 2 * Mathf.PI * 3790) * Mathf.Exp(-t * 13); if (u > 0) s += Mathf.Sin(u * 2 * Mathf.PI * 2350) * Mathf.Exp(-u * 6) + .5f * Mathf.Sin(u * 2 * Mathf.PI * 3790) * Mathf.Exp(-u * 10); d[i] = s * .3f; } ding = AudioClip.Create("ding", L, 1, R0, false); ding.SetData(d, 0); } AudioSource.PlayClipAtPoint(ding, p, .8f * Settings.SfxVol);
    }
}
