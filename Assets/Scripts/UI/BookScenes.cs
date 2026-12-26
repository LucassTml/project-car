using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// More sets for the manual's little stage: whole cars, tours of what to look at, parts on a table, smoke, lamps and gauges.
public partial class BookStage
{
    public static bool Hood, XRay; Car car; readonly List<Renderer> shell = new List<Renderer>(); readonly List<Material[]> shellMat = new List<Material[]>(); readonly List<Piece> shellPc = new List<Piece>(); bool xrayOn; float lid; readonly List<Mesh> ownMesh = new List<Mesh>();
    void CarClear() { if (car && car.motor && !car.motor.transform.IsChildOf(car.transform)) Destroy(car.motor.gameObject); car = null; shell.Clear(); shellMat.Clear(); shellPc.Clear(); xrayOn = false; foreach (var m in ownMesh) Destroy(m); ownMesh.Clear(); }
    /// A complete car that only stands there: no physics, sound, lights or scripts.
    Car NewCar(CarDef def, bool full, params string[] mods)
    {
        var c = car = Car.Create(def, root.position, 0); Car.All.Remove(c); if (full) c.Complete(1, 0); foreach (var m in mods) c.AddModQuiet(m); if (mods.Length > 0) c.LookNow(); c.transform.SetParent(root, true); foreach (var b in c.GetComponentsInChildren<MonoBehaviour>()) b.enabled = false; foreach (var b in c.GetComponentsInChildren<AudioSource>()) b.enabled = false; foreach (var b in c.GetComponentsInChildren<ParticleSystem>()) b.gameObject.SetActive(false); foreach (var l in c.GetComponentsInChildren<Light>()) l.enabled = false; c.rb.isKinematic = true;
        foreach (var lg in c.GetComponentsInChildren<LODGroup>()) { var ls = lg.GetLODs(); for (int i = 1; i < ls.Length; i++) foreach (var q in ls[i].renderers) if (q) q.enabled = false; Destroy(lg); } return c;
    }
    const string Skin = "A casca do carro";
    void CarPieces(Car c, bool body)
    {
        if (c.motor) AddSlots(c.motor); AddSlots(c); if (!body) return; var d = c.def; bool mo = d.kind == Kind.Moto; System.Action hood = () => { Hood = !Hood; Sfx.Play("card"); }; int n0 = pieces.Count;
        foreach (var g in c.ModObjects) if (g) Add(g, "Kit de preparação", "Preparar é para depois");
        if (!mo && c.body.lid) Add(c.body.lid.gameObject, d.rear ? "Tampa do motor" : "Capô", null, hood); if (c.body.boot) Add(c.body.boot.gameObject, d.rear ? "Tampa da frente" : "Porta-malas", Skin); foreach (var s in new[] { "L", "R" }) { var t = c.body.Part("door" + s); if (t) Add(t.gameObject, s == "L" ? "Porta do motorista" : "Porta do passageiro", Skin); }
        if (c.body.steering) Add(c.body.steering.gameObject, mo ? "Guidão" : "Volante", "O que as mãos sentem"); foreach (var r in c.GetComponentsInChildren<MeshRenderer>()) { if (!r.enabled || taken.Contains(r)) continue; var f = r.GetComponent<MeshFilter>(); string q = f && f.sharedMesh ? f.sharedMesh.name : ""; if (q.EndsWith(".light")) Add(r.gameObject, "Faróis e lanternas", Skin); else if (q.EndsWith(".glass")) Add(r.gameObject, "Vidros", Skin); }
        Add(c.gameObject, mo ? "Quadro e carenagem" : "Carroceria", Skin); for (int i = n0; i < pieces.Count; i++) { shellPc.Add(pieces[i]); foreach (var r in pieces[i].rs) { shell.Add(r); shellMat.Add(r.sharedMaterials); } }
    }
    void SetXRay(bool on) { if (xrayOn == on) return; xrayOn = on; hover = -1; var g = own.Count > 0 && on ? Own("8fa3c8", .09f) : null; for (int i = 0; i < shell.Count; i++) if (shell[i]) shell[i].sharedMaterials = on ? Enumerable.Repeat(g ? g : Own("8fa3c8", .09f), shellMat[i].Length).ToArray() : shellMat[i]; foreach (var p in shellPc) p.off = on; }
    void Floor(float r) { Kit.Cyl(root, new Vector3(0, -.012f, 0), r, .02f, M("efdcbb", .1f), null, false, 48); }
    void CarShow(string id)
    {
        var def = PartDB.Car(id); var c = NewCar(def, true); CarPieces(c, true); Own("ffffff"); Floor(def.len * .62f); look = new Vector3(0, def.hgt * .44f, 0); dist = def.len * (def.kind == Kind.Moto ? 2.3f : 1.78f); yaw = 212; pitch = 13; spin = 16; lid = 0; Caption = "";
        anim = t => { SetXRay(XRay); float want = Hood && def.kind != Kind.Moto ? 1 : 0; if (lid != want) { lid = Mathf.MoveTowards(lid, want, Time.unscaledDeltaTime * 1.6f); c.body.Animate(Time.unscaledDeltaTime, E(lid), 0); } };
    }
    void ModCar()
    {
        var c = NewCar(PartDB.Car("gol"), true, "turbo", "intercooler", "escape", "weber", "suspensao", "aerofolio", "freios"); CarPieces(c, true); Floor(2.5f); lid = 0; look = new Vector3(0, .62f, .2f); dist = 7.6f; yaw = 205; pitch = 22; spin = 26; string[] cap = { "Turbo ao lado do coletor", "Intercooler atrás da grade", "Escape que respira", "E freio para parar tudo isso" }; anim = t => { if (lid < 1) { lid = Mathf.MoveTowards(lid, 1, Time.unscaledDeltaTime); c.body.Animate(Time.unscaledDeltaTime, E(lid), 0); } Caption = cap[(int)(t / 3) % cap.Length]; };
    }

    // ---------- a walk from suspect to suspect ----------
    static readonly Dictionary<string, string[]> Tours = new Dictionary<string, string[]> {
        { "pega", new[] { "car:gol", "battery|Clique e silêncio? A bateria primeiro", "starter|O arranque: gira ou só zune?", "coil|A bobina faz a faísca", "distributor|O distribuidor reparte", "plug|A vela acende a mistura", "fueltank|Tem combustível?", "fuelpump|E ele chega lá em cima?" } },
        { "barulho", new[] { "engine:ap", "vbelt|Grito fino: correia", "waterpump|Ronco de rolamento: bomba d'água", "intake|Chiado na lenta: ar falso", "camshaft|Tec-tec em cima: comando", "rodbearing|Toc-toc grave: bronzina. Desligue!", "piston|Moedinhas na subida: detonação" } },
        { "estrada", new[] { "car:gol", "gearbox|Uivo com o velocímetro: câmbio", "wheel|Zumbido de avião: pneu no fim", "brakesF|Grito ao frear: pastilha", "shocksF|Pancada no buraco: amortecedor", "clutch|Arranhão na troca: embreagem", "exhaust|Trator na traseira: escapamento" } },
        { "vezes", new[] { "car:gol", "coil|Apaga quente, volta frio", "wires|Falha na chuva", "distributor|Falha em giro alto", "fuelpump|Fraca no fim da reta", "carb|Lenta que sobe e desce", "battery|Falha em buraco: terminal", "fan|Ferve só no trânsito" } },
        { "maos", new[] { "car:gol", "wheel|Puxa ou treme: pneu e roda", "shocksF|Balança: amortecedor", "brakesF|Pedal comprido: pastilha ou fluido", "brakesR|Freio de mão: lonas de trás", "clutch|Giro sobe, carro não: embreagem", "gearbox|Marcha que pula: câmbio" } },
        { "acaba", new[] { "engine:ap", "headgasket|Calor: junta do cabeçote", "mainbearing|Óleo velho: bronzinas", "camshaft|Óleo baixo: comando", "timingbelt|Giro no vermelho: correia dentada", "piston|Sem filtro: a terra lixa tudo", "airfilter|Por isso ele existe" } },
        { "trocaoleo", new[] { "car:gol", "oilpan|O bujão dourado fica no fundo do cárter", "oilfilter|O filtro sai junto com o óleo velho", "valvecover|O óleo novo entra por cima" } }, { "luzes", new[] { "car:gol", "battery|Motor parado, a luz come a bateria", "vbelt|Com a correia no lugar...", "alternator|...é ele quem paga a luz" } },
        { "tranco", new[] { "car:gol", "gearbox|Segunda marcha e alguém empurrando", "clutch|Solte a embreagem de uma vez", "battery|Precisa de um restinho de carga", "vbelt|Sem ela, só até a bateria acabar", "alternator|Girando, ele mantém o carro vivo" } },
        { "ar", new[] { "car:fusca", "fanshroud|A ventoinha sopra", "oilcooler|O óleo esfria aqui dentro", "head|As aletas soltam o calor", "oilpump|E a bomba faz o óleo andar" } } };
    void Tour(string id)
    {
        var T = Tours[id]; var a = T[0].Split(':'); Assembly m1, m2 = null; float R; if (a[0] == "car") { var c = NewCar(PartDB.Car(a[1]), true); m1 = c.motor; m2 = c; R = c.def.len; } else { m1 = Asm(PartDB.Engines[a[1]].slots); R = 0; }
        var ghost = Own("8fa3c8", R > 0 ? .07f : .11f); var hot = Own("ff5a9a"); hot.SetColor("_Emission", Kit.Hex("ff5a9a") * .4f); var red = Own("e0304a"); red.SetColor("_Emission", Kit.Hex("e0304a") * .7f); foreach (var r in root.GetComponentsInChildren<Renderer>()) if (r.enabled) r.sharedMaterials = Enumerable.Repeat(ghost, r.sharedMaterials.Length).ToArray();
        AddSlots(m1); if (m2) AddSlots(m2); var all = m1.slots.Concat(m2 ? m2.slots : new List<Slot>()).ToList(); int n = T.Length - 1; var cap = new string[n]; var pcs = new List<Piece>[n]; var at = new Vector3[n]; var ex = new float[n]; var rend = new List<Renderer>[n];
        for (int i = 0; i < n; i++) { var q = T[i + 1].Split('|'); cap[i] = q[1]; var fs = all.Where(s => s.def.fam == q[0]).ToList(); rend[i] = fs.SelectMany(s => s.anchor.GetComponentsInChildren<Renderer>()).Where(r => r.enabled && !r.GetComponent<TextMesh>()).ToList(); pcs[i] = pieces.Where(p => p.page == q[0]).ToList(); if (fs.Count == 0) { Debug.LogError("tour " + id + ": no " + q[0]); continue; } var b = B(fs[0].anchor.gameObject); at[i] = root.InverseTransformPoint(b.center); ex[i] = b.extents.magnitude; }
        var B0 = B(root.gameObject); Vector3 mid = B0.center - root.position; float far = B0.extents.magnitude * (R > 0 ? 2.6f : 3.6f); var ring = Kit.Torus(root, at[0], 1, .035f, red).transform; var ring2 = Kit.Torus(root, at[0], 1, .02f, red).transform; yaw = R > 0 ? 220 : 215; pitch = 16; spin = 8; look = mid; dist = far; int cur = -1; const float S = 3.4f;
        anim = t => { int i = (int)(t / S) % n; float f = Mathf.Repeat(t, S) / S; if (i != cur) { if (cur >= 0) { foreach (var r in rend[cur]) r.sharedMaterial = ghost; foreach (var p in pcs[cur]) p.top = false; } cur = i; foreach (var r in rend[i]) r.sharedMaterial = hot; foreach (var p in pcs[i]) p.top = true; Caption = cap[i]; } float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 2.6f); look = Vector3.Lerp(look, Vector3.Lerp(mid, at[i], .7f), k); dist = Mathf.Lerp(dist, Mathf.Clamp(ex[i] * 8, far * .55f, far * .85f), k); float s = Mathf.Max(.05f, ex[i]); for (int j = 0; j < 2; j++) { var r = j == 0 ? ring : ring2; r.localPosition = at[i]; r.localScale = Vector3.one * s * (1 + Mathf.Repeat(f * 2 + j * .5f, 1) * .55f); r.rotation = cam.transform.rotation * Quaternion.Euler(90, 0, 0); } };
    }

    // ---------- parts on a table ----------
    public static PartDef DefOf(string fam, string eng = "ap") { PartDef r; var s = PartDB.Engines[eng].slots.FirstOrDefault(q => q.fam == fam); if (s == null) { var c = PartDB.Cars.FirstOrDefault(x => x.engine == eng); if (c != null) s = PartDB.CarSlots(c).FirstOrDefault(q => q.fam == fam); } if (s != null && PartDB.Parts.TryGetValue(s.fam + "." + s.cls + (s.want != null ? "." + s.want : ""), out r)) return r; return PartDB.Parts.Values.FirstOrDefault(p => p.fam == fam && p.tag != "eco") ?? PartDB.Parts.Values.First(p => p.fam == fam); }
    Transform Lay(string fam, Vector3 at, float size, float cond)
    {
        var h = Kit.Node(root, at, "table").transform; var it = PartItem.Make(DefOf(fam), cond, h.position, h); PartWatch.All.Remove(it); it.enabled = false; var rb = it.GetComponent<Rigidbody>(); if (rb) { rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; } foreach (var tm in it.GetComponentsInChildren<TextMesh>()) tm.gameObject.SetActive(false); foreach (var lg in it.GetComponentsInChildren<LODGroup>()) { var ls = lg.GetLODs(); for (int i = 1; i < ls.Length; i++) foreach (var q in ls[i].renderers) if (q) q.enabled = false; Destroy(lg); }
        var b = B(it.gameObject); float k = size / Mathf.Max(.01f, b.extents.magnitude); it.transform.localScale = Vector3.one * k; it.transform.localPosition = -(b.center - h.position) * k; h.localRotation = Quaternion.Euler(0, 35, 0); Tag(it.gameObject, fam, PartDB.Fam[fam].title + (cond < .6f ? " no fim da vida" : "")); return h;
    }
    void Parts(string list, bool worn)
    {
        var f = list.Split(','); int n = f.Length, cols = worn || n < 4 ? n : (n + 1) / 2, rows = worn || n > 3 ? 2 : 1; const float W = 1.15f, H = 1.12f; var l = new List<Transform>(); for (int i = 0; i < n * (worn ? 2 : 1); i++) { int k = worn ? i % n : i, r = worn ? i / n : i / cols, inRow = worn ? n : Mathf.Min(cols, n - r * cols); var p = new Vector3(((worn ? k : i % cols) - (inRow - 1) / 2f) * W, ((rows - 1) / 2f - r) * H + .07f, 0); l.Add(Lay(f[k], p, .5f, worn && r == 1 ? .06f : 1)); Kit.Text(root, p + new Vector3(0, -.56f, 0), worn ? r == 0 ? "nova" : "gasta" : PartDB.Fam[f[k]].title, worn ? .1f : .072f, worn ? r == 0 ? Kit.Hex("2f7d5b") : Kit.Hex("b0304f") : Kit.Hex("5a3a4a")); }
        yaw = 0; pitch = 6; spin = 4; look = Vector3.zero; float asp = rt.width / (float)rt.height, tan = Mathf.Tan(13 * Mathf.Deg2Rad); dist = Mathf.Max(rows * H * .54f / tan, cols * W * .53f / (tan * asp)) + .5f; Caption = worn ? "Peça gasta tem cara de gasta" : "Clique numa peça para ler sobre ela"; anim = t => { for (int i = 0; i < l.Count; i++) l[i].localRotation = Quaternion.Euler(0, 35 + t * 24, 0); };
    }

    // ---------- smoke and puddles ----------
    class Puffs { public Mesh m; public Vector3[] v; public Color[] c; public float[] seed; public Transform t; }
    static Mesh QuadGrid(int n) { var m = new Mesh { name = "bookpuff" }; m.vertices = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var tr = new int[n * 6]; for (int i = 0; i < n; i++) { uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(0, 1); int a = i * 4, b = i * 6; tr[b] = a; tr[b + 1] = a + 2; tr[b + 2] = a + 1; tr[b + 3] = a; tr[b + 4] = a + 3; tr[b + 5] = a + 2; } m.uv = uv; m.triangles = tr; m.bounds = new Bounds(Vector3.zero, Vector3.one * 20); m.MarkDynamic(); return m; }
    Puffs Puff(Vector3 at, int n) { var p = new Puffs { m = QuadGrid(n), v = new Vector3[n * 4], c = new Color[n * 4], seed = new float[n] }; ownMesh.Add(p.m); for (int i = 0; i < n; i++) p.seed[i] = Mathf.Repeat(i * .618f, 1); var mat = new Material(Kit.Sh("Particle")); mat.mainTexture = Kit.Tex("bookpuff", 64, 64, (u, v) => new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .5f)) * 2), 1.4f))); mat.SetFloat("_Dst", 10); own.Add(mat); var g = Kit.MeshObj(root, p.m, mat, at); p.t = g.transform; return p; }
    void Blow(Puffs p, float t, Color col, Vector3 dir, float len, float size) { var rx = Quaternion.Inverse(p.t.rotation) * cam.transform.right; var up = Quaternion.Inverse(p.t.rotation) * cam.transform.up; for (int i = 0; i < p.seed.Length; i++) { float s = p.seed[i], k = Mathf.Repeat(t * .45f + s, 1), w = size * (.3f + k * 1.1f), g = Mathf.Sin(s * 40 + t) * .12f * k; var q = dir * len * k + new Vector3(g, k * k * len * .38f, 0); p.v[i * 4] = q - rx * w - up * w; p.v[i * 4 + 1] = q + rx * w - up * w; p.v[i * 4 + 2] = q + rx * w + up * w; p.v[i * 4 + 3] = q - rx * w + up * w; var c = col; c.a *= Mathf.Clamp01(k * 8) * (1 - k); for (int j = 0; j < 4; j++) p.c[i * 4 + j] = c; } p.m.vertices = p.v; p.m.colors = p.c; }
    void Smoke()
    {
        var def = PartDB.Car("gol"); var c = NewCar(def, true); CarPieces(c, true); Floor(3.4f); float L = def.len / 2; var p = Puff(new Vector3(.38f, .24f, -L - .05f), 30); var pud = Own("17120f"); var poc = Kit.Cyl(root, new Vector3(.15f, .004f, .95f), .55f, .012f, pud, null, false, 40).transform; var poc2 = Kit.Cyl(root, new Vector3(-.25f, .004f, 1.3f), .3f, .012f, pud, null, false, 32).transform; Tag(poc.gameObject, "oilpan", "Poça"); Tag(poc2.gameObject, "oilpan", "Poça"); yaw = 28; pitch = 9; spin = 5; look = new Vector3(0, .62f, -1.5f); dist = 5.6f; Vector3 l1 = look, l2 = new Vector3(0, .25f, .9f);
        string[] cap = { "PRETA: combustível demais", "AZUL: está queimando óleo", "BRANCA e doce: água no cilindro", "Poça PRETA: óleo", "Poça ROSA: água do radiador" }; Color[] col = { new Color(.07f, .06f, .07f, .85f), new Color(.40f, .52f, .92f, .7f), new Color(1.5f, 1.5f, 1.55f, .85f) };
        anim = t => { int i = (int)(t / 3.6f) % 5; bool sm = i < 3; float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 3); look = Vector3.Lerp(look, sm ? l1 : l2, k); yaw = Mathf.Lerp(yaw, sm ? 28 : 128, k); pitch = Mathf.Lerp(pitch, sm ? 9 : 17, k); p.t.gameObject.SetActive(sm); if (sm) Blow(p, t, col[i], Vector3.back, 1.5f, .3f); pud.color = i == 4 ? Kit.Hex("ff6fae") : Kit.Hex("17120f"); float g = sm ? 0 : .5f + .5f * E(Mathf.Repeat(t, 3.6f) / 2); poc.localScale = new Vector3(g, 1, g); poc2.localScale = new Vector3(g, 1, g); poc.gameObject.SetActive(!sm); poc2.gameObject.SetActive(!sm); Caption = cap[i]; };
    }

    // ---------- the dash speaks ----------
    void Lamps()
    {
        yaw = 0; pitch = 4; spin = 6; look = Vector3.zero; dist = 4.7f; Tag(Kit.Box(root, new Vector3(0, 0, .12f), new Vector3(2.5f, 1.55f, .14f), M("2a2430", .35f), false), "ecu", "Painel").name = "panel"; pieces[pieces.Count - 1].page = null; Kit.Box(root, new Vector3(0, 0, .16f), new Vector3(2.62f, 1.67f, .12f), M("6d4a3a", .4f), false);
        string[] n = { "ÓLEO", "BATERIA", "TEMP.", "FREIO", "P", "MOTOR" }, pg = { "oilpump", "alternator", "waterpump", "brakesF", "brakesR", "sensor" }, cap = { "ÓLEO: desligue já", "BATERIA: o alternador não carrega", "TEMPERATURA: pare e espere esfriar", "FREIO: fluido baixo ou pastilha no fim", "P: o freio de mão está puxado", "MOTOR: um sensor, bico ou bobina reclamou" }, hx = { "ff3b30", "ff3b30", "ff3b30", "ff3b30", "ff3b30", "ffb020" }; var ms = new Material[6];
        for (int i = 0; i < 6; i++) { var p = new Vector3((i % 3 - 1) * .78f, .36f - i / 3 * .72f, 0); ms[i] = Own("3a2f38"); Kit.Cyl(root, p + new Vector3(0, 0, .02f), .29f, .06f, M("16121a", .5f), new Vector3(90, 0, 0), false, 40); var d = Kit.Cyl(root, p, .25f, .08f, ms[i], new Vector3(90, 0, 0), false, 40); Add(d, "Luz: " + n[i].ToLower(), pg[i]); Kit.Text(root, p + new Vector3(0, 0, -.05f), n[i], i == 4 ? .2f : .085f, Color.white); }
        anim = t => { int i = (int)(t / 2.6f) % 6; for (int k = 0; k < 6; k++) { bool on = k == i && Mathf.Repeat(t, 2.6f) > .15f; var c = Kit.Hex(hx[k]); ms[k].color = on ? c : Kit.Hex("3a2f38"); ms[k].SetColor("_Emission", on ? c * 1.1f : Color.black); } Caption = cap[i]; };
    }
    void Gauge()
    {
        yaw = 0; pitch = 4; spin = 5; look = new Vector3(.1f, .02f, 0); dist = 5.4f; var g = Kit.Node(root, new Vector3(-.72f, 0, 0), "dial").transform; Kit.Cyl(g, new Vector3(0, 0, .06f), .78f, .1f, M("3a2f38", .5f), new Vector3(90, 0, 0), false, 48); Kit.Cyl(g, new Vector3(0, 0, .02f), .70f, .08f, M("fbf6ea", .2f), new Vector3(90, 0, 0), false, 48);
        for (int i = 0; i <= 10; i++) { float a = (-60 + i * 12) * Mathf.Deg2Rad; Kit.Box(g, new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * .56f + new Vector3(0, -.16f, -.03f), new Vector3(i % 5 == 0 ? .035f : .02f, .12f, .012f), i > 7 ? M("e0304a", .4f) : i < 2 ? M("5aa9e6", .4f) : M("3a2f38", .4f), false, new Vector3(0, 0, -(-60 + i * 12))); } Kit.Text(g, new Vector3(-.42f, -.02f, -.03f), "C", .13f, Kit.Hex("3f7fc4")); Kit.Text(g, new Vector3(.42f, -.02f, -.03f), "H", .13f, Kit.Hex("c0283c")); Kit.Text(g, new Vector3(0, -.42f, -.03f), "ÁGUA", .085f, Kit.Hex("5a3a4a"));
        var nd = Kit.Node(g, new Vector3(0, -.16f, -.05f), "needle").transform; Kit.Box(nd, new Vector3(0, .26f, 0), new Vector3(.03f, .56f, .015f), M("e0304a", .4f), false); Kit.Cyl(nd, Vector3.zero, .06f, .04f, M("3a2f38", .5f), new Vector3(90, 0, 0)); Add(nd.gameObject, "Ponteiro da temperatura", "Água do radiador"); Add(g.gameObject, "Marcador de temperatura", "Água do radiador");
        string[] f = { "radiator", "fan", "waterpump", "thermostat", "brakesF", "alternator" }; var l = new List<Transform>(); for (int i = 0; i < 6; i++) l.Add(Lay(f[i], new Vector3(.45f + i % 2 * .72f, .62f - i / 2 * .62f, 0), .25f, 1)); var st = Puff(new Vector3(-.72f, .62f, -.1f), 12);
        anim = t => { float c = Mathf.Repeat(t, 12), k = c < 3 ? .5f * E(c / 3) : c < 6 ? .5f : c < 9 ? .5f + .5f * E((c - 6) / 2.5f) : 1 - E((c - 10.5f) / 1.5f); nd.localRotation = Quaternion.Euler(0, 0, 60 - 120 * k); st.t.gameObject.SetActive(k > .85f); if (k > .85f) Blow(st, t, new Color(1.4f, 1.4f, 1.45f, .7f), Vector3.up * .5f, .8f, .2f); for (int i = 0; i < l.Count; i++) l[i].localRotation = Quaternion.Euler(0, 35 + t * 20, 0); Caption = c < 3 ? "Frio: ainda não acelere fundo" : c < 6.6f ? "No meio: tudo bem" : c < 10.5f ? "No vermelho: pare e deixe esfriar" : "Depois procure o culpado"; };
    }
}
/// What the manual needs from a car that never drives.
public partial class Car
{
    public void AddModQuiet(string id) { if (mods.Add(id)) modsDirty = true; } public void LookNow() { modsDirty = false; modsSeen = mods.Count; modMotor = motor; ModLook(); } public List<GameObject> ModObjects { get { return modVis; } }
}
