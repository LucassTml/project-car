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
        Places.Clear(); Pl("mirante", "Mirante da Capivara", "dá para ver o mar, a vila e o preço da gasolina", -552, 240, 34); Pl("cachoeira", "Cachoeira do Véu", "água gelada, coragem opcional", -588, 93, 32); Pl("sitio", "Sítio da Lara", "ovos, mangas e uma galinha com opinião", -206, 214, 32); Pl("pier", "Píer da Praia", "quem não pesca, observa", -300, -332, 42); Pl("casavo", "Casinha Azul", "tem um chinelo na porta", -430, -236, 18); Pl("leilao", "Pátio de Leilões", "dou-lhe uma, dou-lhe duas...", -150, 372, 26); Pl("encontro", "Estacionamento do Encontro", "à noite vira festa", -202, 316, 24); Pl("deposito", "Depósito Entrega Já", "caixa por todo lado", -20, 300, 24); Pl("oficina", "Oficina Kawaii", "lar, doce graxa", 0, 14, 13);
    }
    public static Place At(Vector3 p)
    {
        foreach (var q in Places) if ((p.x - q.c.x) * (p.x - q.c.x) + (p.z - q.c.z) * (p.z - q.c.z) < q.r * q.r) return q; var T = Layout.Track; if (p.x > 200) return Find("autodromo", "Autódromo", "capacete é obrigatório, juízo também"); if (p.z > 205 && p.x > -224) return Find("centro", "Centro", "banco, buzina e bilhete de estacionamento"); if (p.x > -200 && p.z > -82) return Find("vila", "Vila Kawaii", "aqui todo mundo sabe do seu carburador");
        if (p.z < -1500) return Find("retao", "Retão de Teste", "quatro quilômetros sem desculpa");
        if (p.z < -190) return p.x < -490 ? Find("serra", "Estrada da Serra", "curva sim, curva também") : Find("praia", "Praia do Sossego", "sombra, água fresca e areia no carpete"); if (p.x > -200) return Find("estpraia", "Estrada da Praia", "abra o vidro, já dá para sentir o sal"); return Find("serra", "Estrada da Serra", "curva sim, curva também");
    }
    static readonly Dictionary<string, Place> wide = new Dictionary<string, Place>(); static Place Find(string id, string n, string s) { Place p; if (!wide.TryGetValue(id, out p)) wide[id] = p = new Place { id = id, name = n, sub = s }; return p; }
    public static string Name(Vector3 p) { return At(p).name; }

    // ---------- areas that are built later ----------
    public class Area
    {
        public string id; public Vector3 c; public float r, show = 330; public Transform st, dyn; readonly List<Action> jobs = new List<Action>(); public bool Built; public Renderer[] rs; bool on = true; public readonly List<Light> lamps = new List<Light>(); IEnumerator run; public float cell = 64;
        /// Adds a small piece of work. Keep each one under a few milliseconds.
        public Area Do(Action a) { jobs.Add(a); return this; }
        public float Dist(Vector3 p) { return Mathf.Max(0, new Vector2(p.x - c.x, p.z - c.z).magnitude - r); }
        public IEnumerator Run() { return run ?? (run = Work()); }
        IEnumerator Work()
        {
            int seed = 17; foreach (var ch in id) seed = seed * 31 + ch; for (int i = 0; i < jobs.Count; i++) { Town.Seed(seed + i * 7); try { jobs[i](); } catch (Exception e) { Debug.LogException(e); } yield return null; }
            foreach (var x in Town.MergeSteps(st, cell)) yield return null; rs = st.GetComponentsInChildren<Renderer>(); foreach (var q in rs) if (q.bounds.size.magnitude < .9f) q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; foreach (var f in st.GetComponentsInChildren<MeshFilter>()) if (f.name == "merged" && f.sharedMesh) { f.sharedMesh.UploadMeshData(true); yield return null; } Built = true; jobs.Clear();
        }
        public void See(Vector3 p, bool night) { bool s = Dist(p) < show; if (s != on) { on = s; dyn.gameObject.SetActive(s); if (rs != null) foreach (var q in rs) if (q) q.forceRenderingOff = !s; } bool lit = night && Dist(p) < 130; foreach (var l in lamps) if (l && l.enabled != lit) l.enabled = lit; }
    }
    public static readonly List<Area> Areas = new List<Area>(); public static Region I; static Transform host;
    public static Area New(string id, float x, float z, float r, float show = 330) { var a = new Area { id = id, c = new Vector3(x, 0, z), r = r, show = show, st = Kit.Node(host, Vector3.zero, id + "_st").transform, dyn = Kit.Node(host, Vector3.zero, id + "_dyn").transform }; Areas.Add(a); return a; }
    public static Area Get(string id) { return Areas.Find(a => a.id == id); }
    /// A street lamp's light that belongs to an area (on at night when you are near).
    public static Light Lamp(Area a, Vector3 p, string col, float range, float power) { var l = Kit.Lamp(a.dyn, p, Kit.Hex(col), range, power); l.enabled = false; a.lamps.Add(l); return l; }
    public static void Reset() { Areas.Clear(); Names(); }
    public static void Build(Transform root, Transform ground, Transform st)
    {
        host = Kit.Node(root, Vector3.zero, "Regions").transform; I = host.gameObject.AddComponent<Region>(); Serra.Plan(); Beach.Plan(); Centro.Plan();
        WorldTests.Register(); SelfTest.Do["regions"] = Now; SelfTest.Do["where"] = () => Debug.Log("[region] " + Name(Game.I.player.transform.position));
    }
    /// Builds everything at once (tests, or when a saved game starts out there).
    public static void Now() { var w = Stopwatch.StartNew(); foreach (var a in Areas) { var r = a.Run(); while (r.MoveNext()) { } } Debug.Log("[region] all built in " + w.ElapsedMilliseconds + " ms"); }

    readonly Stopwatch watch = new Stopwatch(); float t, stay; string cur = "", next = ""; Place show; float shownAt = -99, towAsk; bool first = true; public static float Worst; float total;
    void Update()
    {
        var g = Game.I; if (!g || g.title || !g.player || !Boot.Ready) return; Vector3 p = g.player.Driving ? g.player.car.transform.position : g.player.transform.position;
        if (first) { first = false; foreach (var a in Areas) if (a.Dist(p) < 40) { var r = a.Run(); while (r.MoveNext()) { } } }
        Area best = null; float bd = 1e9f; for (int i = 0; i < Areas.Count; i++) { var a = Areas[i]; if (a.Built) continue; float q = a.Dist(p); if (q < bd) { bd = q; best = a; } }
        if (best != null) { double budget = bd < 90 ? 8 : 4.5; watch.Restart(); var r = best.Run(); while (watch.Elapsed.TotalMilliseconds < budget && r.MoveNext()) { } float ms = (float)watch.Elapsed.TotalMilliseconds; total += ms; if (ms > Worst) { Worst = ms; } if (best.Built) Debug.Log("[region] " + best.id + " ready, worst step " + Worst.ToString("F1") + " ms, total " + total.ToString("F0") + " ms"); }
        if (g.panel == null && !g.paused && !Hud.Hide) { if (In.GetKeyDown(KeyCode.Tab)) g.Open(new WorldMap()); if (g.player.Driving && In.GetKeyDown(KeyCode.G)) { if (Time.time < towAsk) { towAsk = 0; Tow.Call(); } else { towAsk = Time.time + 4; g.Say("Chamar o guincho até a oficina por " + Game.Brl(Tow.Price()) + "? Aperte [G] de novo.", UI.Yellow); } } } else if (g.panel is WorldMap && In.GetKeyDown(KeyCode.Tab)) g.Close();
        t -= Time.deltaTime; if (t > 0) return; t = .3f; bool night = g.hour > 18.1f || g.hour < 5.9f; foreach (var a in Areas) a.See(p, night);
        var now = At(p); if (now.id != next) { next = now.id; stay = 0; } else stay += .3f; if (next != cur && stay > .7f) { bool start = cur == ""; cur = next; if (!start || cur != "oficina") { show = now; shownAt = Time.unscaledTime; } StoryBus.Fire("place:" + cur); }
    }
    static GUIStyle big, small;
    void OnGUI()
    {
        var g = Game.I; if (WorldMap.Mini && !g.title && g.panel == null && !g.paused && !Hud.Hide && g.player) { UI.Begin(); WorldMap.DrawMini(); } float u = Time.unscaledTime - shownAt; if (show == null || u > 4.2f || g.title || g.panel != null || g.paused || Hud.Hide) return; UI.Begin(); GUI.depth = 2; if (big == null) { big = new GUIStyle(UI.H1) { fontSize = 58, alignment = TextAnchor.MiddleCenter }; small = new GUIStyle(UI.Small) { fontSize = 23, alignment = TextAnchor.MiddleCenter }; }
        if (Creative.On && Vector3.Distance(Game.I.player.transform.position, Creative.Home) < 60) return; float k = Mathf.Clamp01(u * 2.5f) * Mathf.Clamp01((4.2f - u) * 1.6f), y = 178 - (1 - k) * 16; UI.Outline(new Rect(360, y, 1200, 74), show.name, big, new Color(1, .97f, .9f, k), new Color(.23f, .09f, .25f, k * .85f)); UI.T(new Rect(362, y + 76, 1200, 36), show.sub, UI.Bold, 25, TextAnchor.MiddleCenter, new Color(.12f, .04f, .14f, k * .85f)); UI.T(new Rect(360, y + 74, 1200, 36), show.sub, UI.Bold, 25, TextAnchor.MiddleCenter, new Color(1, .93f, .8f, k));
    }
}
