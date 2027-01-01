using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// The new parts of the world: names of places, building them bit by bit while you play, hiding them when far away.
public class Region : MonoBehaviour
{
    // ---------- names ----------
    public class Place { public string id, name, sub; public Vector3 c; public float r; }
    /// Small places first: the first one that contains the point wins.
    public static readonly List<Place> Places = new List<Place>(); static readonly Place none = new Place { id = "", name = "", sub = "" };
    static void Pl(string id, string name, string sub, float x, float z, float r) { Places.Add(new Place { id = id, name = name, sub = sub, c = new Vector3(x, 0, z), r = r }); }
    static void Names()
    {
        Places.Clear(); Vale.Names(Pl); AguaMapa.Names(Pl); Pl("mirante", "Mirante da Capivara", "dá para ver o mar, a vila e o preço da gasolina", -552, 240, 34); Pl("cachoeira", "Cachoeira do Véu", "água gelada, coragem opcional", -588, 93, 32); Pl("sitio", "Sítio da Lara", "ovos, mangas e uma galinha com opinião", -206, 214, 32); Pl("pier", "Píer da Praia", "quem não pesca, observa", -300, -332, 42); Pl("casavo", "Casinha Azul", "tem um chinelo na porta", -430, -236, 18); Pl("leilao", "Pátio de Leilões", "dou-lhe uma, dou-lhe duas...", -150, 372, 26); Pl("encontro", "Estacionamento do Encontro", "à noite vira festa", -202, 316, 24); Pl("deposito", "Depósito Entrega Já", "caixa por todo lado", -20, 300, 24); Pl("oficina", "Oficina do Vovô", "lar, doce graxa", 0, 14, 13);
    }
    public static Place At(Vector3 p)
    {
        foreach (var q in Places) if ((p.x - q.c.x) * (p.x - q.c.x) + (p.z - q.c.z) * (p.z - q.c.z) < q.r * q.r) return q; if (p.z < -1500) return Find("retao", "Retão de Teste", "quatro quilômetros sem desculpa"); var T = Layout.Track; if (p.x > 200) return Find("autodromo", "Autódromo", "capacete é obrigatório, juízo também"); if (p.z > 205 && p.x > -224) return Find("centro", "Centro", "banco, buzina e bilhete de estacionamento"); if (p.x > -200 && p.z > -82) return Find("vila", "Vila Ipê", "aqui todo mundo sabe do seu carburador");
        if (p.z < -372) return Find("mar", "Mar aberto", "aqui o acostamento é molhado"); if (p.z < -190) return p.x < -490 ? Find("serra", "Estrada da Serra", "curva sim, curva também") : Find("praia", "Praia do Sossego", "sombra, água fresca e areia no carpete"); if (p.x > -200) return Find("estpraia", "Estrada da Praia", "abra o vidro, já dá para sentir o sal"); return Find("serra", "Estrada da Serra", "curva sim, curva também");
    }
    static readonly Dictionary<string, Place> wide = new Dictionary<string, Place>(); static Place Find(string id, string n, string s) { Place p; if (!wide.TryGetValue(id, out p)) wide[id] = p = new Place { id = id, name = n, sub = s }; return p; }
    public static string Name(Vector3 p) { return At(p).name; }

    // ---------- areas that are built later ----------
    public class Area
    {
        public string id; public Vector3 c; public float sea = 230; /* drawing distance seen from out at sea, 0 = as usual */ public float r, show = 330, low; /* drawing distance at the lowest quality: 0 = the same, below 0 = not there at all */ public bool plain; /* throws no shadows: grass and small things of a verge */ public Transform st, dyn; readonly List<Action> jobs = new List<Action>(); public bool Built, soon; public string step = ""; public Renderer[] rs; bool on = true; public readonly List<Light> lamps = new List<Light>(); IEnumerator run; public float cell = 64; public readonly List<Light> inner = new List<Light>(); readonly List<float> pow = new List<float>(); public readonly List<Transform> rooms = new List<Transform>();
        /// Adds a small piece of work. Keep each one under a few milliseconds.
        public Area Do(Action a) { jobs.Add(a); return this; }
        public float Dist(Vector3 p) { return Mathf.Max(0, new Vector2(p.x - c.x, p.z - c.z).magnitude - r); }
        public IEnumerator Run() { return run ?? (run = Work()); }
        IEnumerator Work()
        {
            int seed = 17; foreach (var ch in id) seed = seed * 31 + ch; for (int i = 0; i < jobs.Count; i++) { Town.Seed(seed + i * 7); step = "job " + i; try { jobs[i](); } catch (Exception e) { Debug.LogException(e); } yield return null; }
            step = "merge"; foreach (var x in Town.MergeSteps(st, cell)) yield return null; step = "rooms"; foreach (var q in rooms) { bool act = q.gameObject.activeSelf; q.gameObject.SetActive(true); foreach (var x in Town.MergeSteps(q, 0)) yield return null; foreach (var e in q.GetComponentsInChildren<Renderer>(true)) e.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.gameObject.SetActive(act); } step = "end"; Lean.Small(st); Lean.Small(dyn); ShopSight.Area(st, dyn, rooms); rs = st.GetComponentsInChildren<Renderer>(); foreach (var q in rs) if (plain || q.bounds.size.magnitude < .9f) q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; foreach (var f in st.GetComponentsInChildren<MeshFilter>()) if (f && f.name == "merged" && f.sharedMesh && !MapCheck.Read) { f.sharedMesh.UploadMeshData(true); yield return null; } Built = true; jobs.Clear();
        }
        Renderer[] tall; bool tallOn = true; static readonly float TallFar = Environment.CommandLine.Contains("-nofar") ? 1 : 175; /* -nofar: as before, to compare the speed */
        /// Trees and buildings of areas that are only drawn from close by (verges, yards): they used to jump up 60 m in front of the car. They come earlier than the small things around them.
        void Tall(Vector3 p, float far) { if (rs == null || far >= TallFar || far <= 0) return; if (tall == null) { tall = Array.FindAll(rs, r => r && r.bounds.size.y > 2.5f); } if (tall.Length == 0) return; bool w = Dist(p) < (Gfx.Quality < 2 ? Mathf.Max(far, 110) : TallFar) + (tallOn ? 12 : 0); if (w != tallOn || w != on) { tallOn = w; foreach (var r in tall) if (r) r.forceRenderingOff = !w; } }
        int at = -1; /// Far away places appear and vanish in small portions over several frames: all at once was a visible stutter while driving.
        public bool Portion() { if (at < 0 || rs == null) return false; int n = 0; while (at < rs.Length && n++ < 160) { var q = rs[at++]; if (q) q.forceRenderingOff = !on && !(tallOn && tall != null && tall.Length > 0 && Array.IndexOf(tall, q) >= 0); } if (at < rs.Length || n > 0) return true; at = -1; if (dyn.gameObject.activeSelf != on) { float t0 = Time.realtimeSinceStartup; dyn.gameObject.SetActive(on); float ms = (Time.realtimeSinceStartup - t0) * 1000; if (ms > 6) Debug.Log("[slow] " + id + (on ? " on " : " off ") + ms.ToString("F0") + " ms, " + dyn.childCount + " children"); } return true; }
        Renderer[] leaf; int leafQ = -1;
        /// The leaf cards of the woods are most of what a weak PC draws out there: at the lowest quality only the nearer trees keep them.
        void Leaves(Vector3 p) { if (rs == null || !id.StartsWith("mata")) return; if (leaf == null) leaf = Array.FindAll(rs, r => r && r.sharedMaterial && r.sharedMaterial.HasProperty("_MainTex") && r.sharedMaterial.mainTexture && r.sharedMaterial.mainTexture.name.StartsWith("w_leaf")); int q = Gfx.Quality == 0 ? 0 : 1; if (q == 1 && leafQ == 1) return; leafQ = q; foreach (var r in leaf) if (r) { bool w = q == 1 || r.bounds.SqrDistance(p) < 60 * 60; if (r.enabled != w) r.enabled = w; } }
        public void See(Vector3 p, bool night) { Leaves(p); float far = low != 0 && Gfx.Quality == 0 ? low : show; if (low < 0 && rs != null && st.gameObject.activeSelf == (far < 0)) st.gameObject.SetActive(far > 0); if (p.z < -362 && sea > 0) far = Mathf.Min(far, sea); bool s = Dist(p) < far + (on ? 12 : 0); if (s != on) { on = s; at = 0; if (rs == null) dyn.gameObject.SetActive(s); } Tall(p, far); for (int i = 0; i < inner.Count; i++) { var l = inner[i]; if (!l) continue; if (pow.Count <= i) pow.Add(l.intensity); /* fades in long before one can look in: a shop that lights up beside the car is a flash */ float far2 = night ? 84 : 66, k2 = Mathf.Clamp01((far2 - (l.transform.position - p).magnitude) / 16); bool on2 = k2 > 0; if (l.enabled != on2) l.enabled = on2; if (on2) l.intensity = pow[i] * k2; } bool lit = night && Dist(p) < 130; foreach (var l in lamps) if (l && l.enabled != lit) l.enabled = lit; }
    }
    public static bool AllIn { get { return I && I.allIn && Areas.TrueForAll(a => a.Built); } }
    public static readonly List<Area> Areas = new List<Area>(); public static Region I; static Transform host;
    public static Area New(string id, float x, float z, float r, float show = 330) { var a = new Area { id = id, c = new Vector3(x, 0, z), r = r, show = show, st = Kit.Node(host, Vector3.zero, id + "_st").transform, dyn = Kit.Node(host, Vector3.zero, id + "_dyn").transform }; Areas.Add(a); return a; }
    public static Area Get(string id) { return Areas.Find(a => a.id == id); }
    /// A street lamp's light that belongs to an area (on at night when you are near).
    public static Light Lamp(Area a, Vector3 p, string col, float range, float power) { var l = Kit.Lamp(a.dyn, p, Kit.Hex(col), range, power); l.enabled = false; a.lamps.Add(l); return l; }
    /// Lamp inside a shop: also on by day when you are close.
    public static Light Inner(Area a, Vector3 p, string col, float range, float power) { var l = Kit.Lamp(a.dyn, p, Kit.Hex(col), range, power); l.enabled = false; a.inner.Add(l); return l; }
    public static void Reset() { Areas.Clear(); Names(); }
    public static void Build(Transform root, Transform ground, Transform st)
    {
        host = Kit.Node(root, Vector3.zero, "Regions").transform; I = host.gameObject.AddComponent<Region>(); ValeVila.Plan(); ValePark.Plan(); ValeCare.Make(); Serra.Plan(); Beach.Plan(); Centro.Plan(); VilaShops.Plan(); Fill.Plan();
        WorldTests.Register(); ShopTest.Register(); SelfTest.Do["regions"] = Now; SelfTest.Do["where"] = () => Debug.Log("[region] " + Name(Game.I.player.transform.position));
    }
    /// Builds everything at once (tests, or when a saved game starts out there).
    public static void Now() { var w = Stopwatch.StartNew(); foreach (var a in Areas) { var r = a.Run(); while (r.MoveNext()) { } } Debug.Log("[region] all built in " + w.ElapsedMilliseconds + " ms"); }

    // ---------- loading ahead: files come in on the loading thread, so that no building step has to wait for the disk ----------
    bool ahead, goodsIn, allIn; static readonly List<UnityEngine.Object> kept = new List<UnityEngine.Object>();
    IEnumerator Ahead()
    {
        Application.backgroundLoadingPriority = ThreadPriority.Low; /* at most 2 ms per frame on the main thread */ foreach (var n in new[] { "Models/world/goods", "Models/world/shopfit", "Models/world/shopkit13", "Props/w_loja13_d", "Props/w_loja13_arm", "Props/w_goods_d", "Props/w_goods_arm" }) { var r = Resources.LoadAsync(n); yield return r; if (r.asset) kept.Add(r.asset); } goodsIn = true;
        var t = Resources.Load<TextAsset>("Text/preload"); var wait = new Queue<ResourceRequest>(); if (t) foreach (var l in t.text.Split('\n')) { var n = l.Trim(); if (n == "") continue; if (n.StartsWith("tex ")) foreach (var e in new[] { "_d", "_n", "_arm" }) wait.Enqueue(Resources.LoadAsync<Texture2D>(n.Substring(4) + e)); else wait.Enqueue(Resources.LoadAsync(n)); while (wait.Count > 3) { var r = wait.Dequeue(); yield return r; if (r.asset) kept.Add(r.asset); } }
        while (wait.Count > 0) { var r = wait.Dequeue(); yield return r; if (r.asset) kept.Add(r.asset); } if (t) foreach (var l in t.text.Split('\n')) if (l.StartsWith("Models/cars/")) { var c = CarModel.Warm(l.Trim().Substring(12)); while (c.MoveNext()) yield return null; } allIn = true; Debug.Log("[region] " + kept.Count + " files loaded ahead");
    }
    readonly Stopwatch watch = new Stopwatch(); float t, stay; string cur = "", next = ""; Place show; float shownAt = -99, towAsk; bool first = true; public static float Worst; float total;
    void Update()
    {
        var g = Game.I; if (!g || g.title || !g.player || !Boot.Ready) return; Vector3 p = g.player.Driving ? g.player.car.transform.position : g.player.transform.position;
        if (first) { first = false; foreach (var a in Areas) if (!a.soon && a.Dist(p) < 40) { var r = a.Run(); while (r.MoveNext()) { } } }
        if (!ahead) { ahead = true; StartCoroutine(Ahead()); } if (!goodsIn) return;
        Area best = null; float bd = 1e9f; for (int i = 0; i < Areas.Count; i++) { var a = Areas[i]; if (a.Built || !allIn && !a.soon) continue; float q = a.Dist(p); if (q < bd) { bd = q; best = a; } }
        if (best != null) { double budget = bd < 90 ? 8 : 4.5; watch.Restart(); var r = best.Run(); bool more = true; while (more && watch.Elapsed.TotalMilliseconds < budget) { double t0 = watch.Elapsed.TotalMilliseconds; more = r.MoveNext(); double q = watch.Elapsed.TotalMilliseconds - t0; if (q > 16) Debug.Log("[region] slow step " + q.ToString("F0") + " ms: " + best.id + " " + best.step); } float ms = (float)watch.Elapsed.TotalMilliseconds; total += ms; if (ms > Worst) { Worst = ms; } if (!more && !best.Built) { best.Built = true; Debug.LogWarning("[region] " + best.id + " stopped at " + best.step + " by an error; the others go on"); } /* it used to hold up every area after it */ if (best.Built) Debug.Log("[region] " + best.id + " ready, worst step " + Worst.ToString("F1") + " ms, total " + total.ToString("F0") + " ms"); }
        if (g.panel == null && !g.paused && !Hud.Hide) { if (In.GetKeyDown(KeyCode.Tab)) { if (WorldMap.Over != null) WorldMap.Over = null; else if (g.player.Driving) WorldMap.Over = new WorldMap(); else g.Open(new WorldMap()); } if (g.player.Driving && In.GetKeyDown(KeyCode.G)) { if (Time.time < towAsk) { towAsk = 0; Tow.Call(); } else { towAsk = Time.time + 4; g.Say("Chamar o guincho até a oficina por " + Game.Brl(Tow.Price()) + "? Aperte [G] de novo.", UI.Yellow); } } } else if (g.panel is WorldMap && In.GetKeyDown(KeyCode.Tab)) g.Close();
        for (int i = 0; i < Areas.Count; i++) if (Areas[i].Portion()) break; if (WorldMap.Over != null && (!g.player.Driving || g.panel != null)) WorldMap.Over = null; WorldMap.Point = WorldMap.Mini && g.panel == null && !g.paused && In.GetKey(KeyCode.U);
        t -= Time.deltaTime; if (t > 0) return; t = .3f; bool night = g.hour > 18.1f || g.hour < 5.9f; foreach (var a in Areas) a.See(p, night);
        var now = At(p); if (now.id != next) { next = now.id; stay = 0; } else stay += .3f; if (next != cur && stay > .7f) { bool start = cur == ""; cur = next; if (!start || cur != "oficina") { show = now; shownAt = Time.unscaledTime; } StoryBus.Fire("place:" + cur); }
    }
    static GUIStyle big, small;
    void OnGUI()
    {
        var g = Game.I; if (WorldMap.Mini && !g.title && g.panel == null && !g.paused && !Hud.Hide && g.player) { UI.Begin(); if (WorldMap.Over == null) WorldMap.DrawMini(); } if (WorldMap.Over != null && !g.paused && g.player) { UI.Begin(); WorldMap.Over.Draw(); } float u = Time.unscaledTime - shownAt; if (show == null || u > 4.2f || WorldMap.Over != null || g.title || g.panel != null || g.paused || Hud.Hide) return; UI.Begin(); GUI.depth = 2; if (big == null) { big = new GUIStyle(UI.H1) { fontSize = 58, alignment = TextAnchor.MiddleCenter }; small = new GUIStyle(UI.Small) { fontSize = 23, alignment = TextAnchor.MiddleCenter }; }
        if (Creative.On && Vector3.Distance(Game.I.player.transform.position, Creative.Home) < 60) return; float k = Mathf.Clamp01(u * 2.5f) * Mathf.Clamp01((4.2f - u) * 1.6f), y = 178 - (1 - k) * 16; UI.Outline(new Rect(360, y, 1200, 74), show.name, big, new Color(1, .97f, .9f, k), new Color(.23f, .09f, .25f, k * .85f)); UI.T(new Rect(362, y + 76, 1200, 36), show.sub, UI.Bold, 25, TextAnchor.MiddleCenter, new Color(.12f, .04f, .14f, k * .85f)); UI.T(new Rect(360, y + 74, 1200, 36), show.sub, UI.Bold, 25, TextAnchor.MiddleCenter, new Color(1, .93f, .8f, k));
    }
}
