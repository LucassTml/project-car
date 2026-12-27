using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// People with a daily routine: shopkeepers, customers, the crowd of the car meet, and the known neighbours who go out for lunch or to church.
/// Named people are real Npcs (talk, missions). Nameless ones exist only near the player, a few at a time. Whoever a mission needs is always there, at any hour. Who does what: FolkData.cs.
public class Folk : MonoBehaviour
{
    public class Shift { public float a, b; public string at; public Vector3 pos; public float yaw; public Pose pose; public bool seat, sunday; public bool Now { get { if (sunday && Game.I.day % 7 != 0) return false; float h = Game.I.hour; return a <= b ? h >= a && h < b : h >= a || h < b; } } }
    public class Who { public string id, model, name; public int dye; public readonly List<Shift> shifts = new List<Shift>(); public string[] lines; public Shift cur; public Npc n; public Girl g; public GameObject go; public bool made; public Vector3 home; public Quaternion homeQ; public Transform homeP; public Pose homePose; public float t; public bool dance; }
    public static readonly List<Who> All = new List<Who>(); public static Folk I; public static string Test; static readonly Dictionary<string, Who> named = new Dictionary<string, Who>(); public static int MaxExtras { get { return Gfx.Guests; } }
    public static readonly Color[] Dyes = { Color.white, new Color(.86f, .62f, .95f), new Color(.70f, .86f, .72f), new Color(1.05f, .74f, .62f), new Color(.66f, .84f, 1.06f), new Color(1.04f, .92f, .60f), new Color(.62f, .60f, .70f) };

    // ---------- data helpers (FolkData) ----------
    /// Somebody new with a name and talks. Kept near the player, or wherever a mission needs them.
    public static Who P(string id) { var w = new Who { id = id, model = Cast.Models.ContainsKey(id) ? Cast.Models[id] : id, made = true }; All.Add(w); named[id] = w; return w; }
    /// Somebody the world already places: only moves during the shifts.
    public static Who R(string id) { var w = new Who { id = id, model = id }; All.Add(w); named[id] = w; return w; }
    /// Nameless customer: "model:dye".
    public static Who X(string model, params string[] lines) { var q = model.Split(':'); var w = new Who { model = q[0], dye = q.Length > 1 ? int.Parse(q[1]) : 0, lines = lines, made = true }; All.Add(w); return w; }

    // ---------- places ----------
    static readonly Dictionary<string, Vector3> doors = new Dictionary<string, Vector3> { { "farmacia", new Vector3(-121.5f, 90, 244.5f) }, { "turbo", new Vector3(-121.5f, 90, 257.5f) }, { "cantina", new Vector3(-121.5f, 90, 270.5f) }, { "banco", new Vector3(-121.5f, 90, 284) }, { "moveis", new Vector3(-121.5f, 90, 298) }, { "floricultura", new Vector3(-121.5f, 90, 310) }, { "eletronica", new Vector3(-121.5f, 90, 322) }, { "karaoke", new Vector3(-108.5f, 270, 297) }, { "academia", new Vector3(-108.5f, 270, 310) }, { "livraria", new Vector3(-108.5f, 270, 322.5f) }, { "igreja", new Vector3(-97, 180, 26.6f) }, { "posto", new Vector3(93, 0, -9.5f) }, { "banca", new Vector3(-82, 180, 7) }, { "padaria", new Vector3(-62, 180, 6.9f) }, { "boteco", new Vector3(-34, 0, -6.9f) }, { "akemi", new Vector3(12, 180, 6.9f) }, { "borracharia", new Vector3(-19.5f, 180, 6.9f) } };
    /// A place by name, also before its shop is built. Side = metres to the right when the door has to stand in for the inside.
    public static Vector3 At(string name, out float yaw)
    {
        Spots.S s; if (Spots.Get(name, out s)) { yaw = s.yaw; return s.pos; } if (name.Contains(".mesa") && Spots.Get(name.Replace("mesa", "cliente"), out s)) { yaw = s.yaw; return s.pos; } int d = name.IndexOf('.'); string shop = name.Substring(0, d), k = name.Substring(d + 1); Vector3 q; if (!doors.TryGetValue(shop, out q)) { yaw = 0; return Vector3.zero; } yaw = q.y; var r = Quaternion.Euler(0, q.y, 0); var p = new Vector3(q.x, .15f, q.z);
        if (k == "vaga") { yaw += 90; p = shop == "igreja" ? new Vector3(-97, .05f, 3.2f) : p + r * Vector3.forward * 4; p.y = .05f; return p; } float side = k == "balcao" ? 1.4f : k == "cliente1" ? -1.6f : k == "cliente2" ? 2.6f : k == "cliente3" ? -2.8f : k == "mesa1" ? 3.4f : k == "mesa2" ? -3.6f : 0; return p + r * new Vector3(side, 0, .1f);
    }
    public static Vector3 At(string name) { float y; return At(name, out y); } public static bool Known(string id) { return named.ContainsKey(id); }
    static Vector3 Pos(Shift s, out float yaw) { if (s.at == null) { yaw = s.yaw; return s.pos; } return At(s.at, out yaw); }
    static bool Sits(Shift s) { return s != null && s.seat && s.at != null && Spots.Has(s.at); }
    static Shift Turn(Who w) { foreach (var s in w.shifts) if (s.Now) return s; return null; }
    /// Where to look for somebody of ours who is not standing anywhere right now.
    public static Vector3? Where(string id) { Who w; float y; if (!named.TryGetValue(id, out w) || w.shifts.Count == 0 || !w.made) return null; return Pos(w.cur ?? Turn(w) ?? w.shifts[0], out y); }
    static readonly Dictionary<string, string> shopName = new Dictionary<string, string> { { "farmacia", "na Farmácia Vida Longa" }, { "turbo", "na Turbo & Cia" }, { "cantina", "na Cantina da Nonna Ivete" }, { "banco", "no Banco da Vila" }, { "moveis", "na Móveis Bom Gosto" }, { "floricultura", "na Floricultura Bem-me-quer" }, { "eletronica", "na Eletrônica Faísca" }, { "karaoke", "no Karaokê Desafinados" }, { "academia", "na Academia Ferro Velho" }, { "livraria", "na Livraria & Sebo Traça" }, { "igreja", "na igreja da praça" }, { "posto", "no Posto Ipê" }, { "banca", "na banca de jornal" }, { "padaria", "na Padaria Estrela" }, { "boteco", "no Bar do Zé" }, { "akemi", "na AutoPeças Akemi" }, { "borracharia", "na Borracharia da Rafa" } };
    public static string ShopName(string shop) { string s; return shopName.TryGetValue(shop, out s) ? s : shop; }
    /// "agora na Cantina" while a neighbour is out, otherwise the usual text.
    public static string Text(string id, string usual) { Who w; if (id == null || !named.TryGetValue(id, out w) || w.made || w.cur == null) return usual; return "agora " + (w.cur.at != null ? ShopName(w.cur.at.Split('.')[0]) : "no Encontro, no Centro"); }
    /// A mission, a customer or a test wants this person where everybody expects them.
    static bool Needed(string id) { if (id == Test) return true; foreach (var r in Quests.Active) if (r.S != null && r.S.npc == id) return true; return Jobs.I && Jobs.I.cur != null && Jobs.I.cur.girl == id; }

    // ---------- running ----------
    public static void Init()
    {
        All.Clear(); named.Clear(); if (!I) I = new GameObject("Folk").AddComponent<Folk>(); I.StopAllCoroutines(); if (!Spots.Has("banco.balcao")) { var q = Quaternion.Euler(0, -90, 0); foreach (var l in "porta:0:-.6:0 balcao:-2:4.5:180 cliente1:-2.6:2.5:0 cliente2:.7:2.4:20 cliente3:3.4:2.3:-20 vaga:0:-5:90".Split(' ')) { var v = l.Split(':'); var c = System.Globalization.CultureInfo.InvariantCulture; Spots.Set("banco." + v[0], new Vector3(-122.6f, v[0] == "vaga" ? .05f : .16f, 284) + q * new Vector3(float.Parse(v[1], c), 0, float.Parse(v[2], c)), -90 + float.Parse(v[3], c)); } } FolkData.Make(); ShopWork.Make(); MeetSign();
        SelfTest.Do["folk"] = () => { var l = All.Where(w => w.go || w.n).Select(w => (w.id ?? w.model) + (w.cur != null ? "@" + (w.cur.at ?? "enc") : "@home") + (w.go ? w.go.transform.position : w.n.transform.position).ToString("F1")); Debug.Log("[folk] " + string.Join(" | ", l)); };
    }
    float t; int turn;
    void Update()
    {
        var g = Game.I; if (!g || !g.player || g.title || Story.Plain && Story.Has("plain")) return; float dt = Time.deltaTime; foreach (var w in All) if (w.go && w.g) Live(w, dt); ShopWork.Tick(dt); t -= dt; if (t > 0) return; t = .12f; Step(g.player.transform.position);
    }
    /// One change per call, so nobody appears with a hitch.
    void Step(Vector3 p)
    {
        if (music) { bool on = MeetNight.Open && (p - music.transform.position).sqrMagnitude < 3600; if (on != music.isPlaying) if (on) music.Play(); else music.Stop(); music.volume = .22f * Settings.SfxVol; }
        int extras = 0; foreach (var w in All) if (w.go && w.id == null) extras++; Who best = null; float bd = 1e9f; Shift bs = null;
        for (int k = 0; k < All.Count; k++)
        {
            var w = All[k]; if (!w.made) { if ((k + turn) % 6 == 0) Move(w, p); continue; } bool need = w.id != null && Needed(w.id); var s = Turn(w) ?? (need ? w.shifts[0] : null); float y;
            if (w.go) { float d = (w.go.transform.position - p).magnitude; bool seen = w.g && w.g.Visible && d < 60; if (d > (w.id == null ? 70 : 105) || s != w.cur && (!seen || d > 30) && !(Game.I.panel is TalkPanel)) Remove(w); continue; }
            if (s == null) continue; float q = (Pos(s, out y) - p).magnitude; if (q > (w.id == null ? 48 : 85) || w.id == null && extras >= MaxExtras) continue; if (w.id == null) q += 12; if (q < bd) { bd = q; best = w; bs = s; }
        }
        turn++; if (best != null) Put(best, bs);
    }
    static readonly Collider[] hit = new Collider[8];
    /// The nearest free standing place, and the real floor under it.
    static Vector3 Free(Vector3 p, bool seat)
    {
        const int mask = 1; RaycastHit h; for (int k = 0; k < 50; k++) { int i = k % 25; float a = i * 45 * Mathf.Deg2Rad, r = i == 0 ? 0 : i < 9 ? .4f : i < 17 ? .8f : 1.25f; var q = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); if (seat) return q; if (Physics.Raycast(q + Vector3.up * 1.2f, Vector3.down, out h, 1.9f, mask, QueryTriggerInteraction.Ignore)) { if (h.point.y > p.y + (k < 25 ? .16f : .62f)) continue; q.y = Mathf.Max(h.point.y, p.y - .06f); /* a shop that is switched off far away has no floor yet: never sink below the place itself */ } if (Physics.OverlapCapsuleNonAlloc(q + Vector3.up * .5f, q + Vector3.up * 1.4f, .2f, hit, mask, QueryTriggerInteraction.Ignore) == 0) return q; } return p;
    }
    static void Put(Who w, Shift s)
    {
        float yaw; var p = Free(Pos(s, out yaw), Sits(s)); w.cur = s; if (w.id != null) { w.n = Npc.Place(w.model, Story.Root, p, yaw, s.pose, w.id); w.go = w.n.gameObject; w.g = w.n.girl; }
        else { w.go = Kit.Node(Story.Root, p, "folk_" + w.model, new Vector3(0, yaw, 0)); w.g = Girl.Spawn(w.model, w.go.transform, Vector3.zero, 0, s.pose); if (w.g) { if (w.dye > 0) w.g.Tint(Dyes[w.dye]); w.g.lookAtPlayer = false; var c = w.go.AddComponent<CapsuleCollider>(); c.height = 1.6f; c.radius = .22f; c.center = Vector3.up * .8f; string nm = w.g.displayName; Simple.On(w.go, () => "[E] Falar", pl => Chat(w), 2.8f); } }
        if (w.g) w.g.seated = Sits(s); w.t = UnityEngine.Random.Range(1f, 5f);
    }
    static void Remove(Who w) { if (w.go) { w.go.SetActive(false); Destroy(w.go); } w.go = null; w.g = null; w.n = null; w.cur = null; }
    /// Brings somebody here at once (checks, scenes).
    public static Npc Bring(string id) { Who w; if (!named.TryGetValue(id, out w) || !w.made) return Npc.Find(id); if (!w.go) Put(w, Turn(w) ?? w.shifts[0]); return w.n; }
    /// Everybody whose shift is on within this distance, at once.
    public static void Now(Vector3 p, float r) { foreach (var w in All) if (w.made && !w.go) { var s = Turn(w); float y; if (s != null && (Pos(s, out y) - p).magnitude < r) Put(w, s); } else if (!w.made) Move(w, Vector3.one * 9999); }
    static void Chat(Who w) { if (!w.g || w.lines == null || w.lines.Length == 0) return; w.g.Say(w.lines[UnityEngine.Random.Range(0, w.lines.Length)]); w.g.Emote("Joy", 2.5f); Voice.Play(w.model, "hi1", w.g, .8f); w.t = 5; }
    /// Little life for the nameless: a word, a laugh.
    static void Live(Who w, float dt) { if ((w.t -= dt) > 0 || !w.g.Visible) return; w.t = UnityEngine.Random.Range(4f, 11f); if (w.g.pose == Pose.Laugh) { w.g.pose = w.cur.pose; return; } if (w.id != null || w.cur.pose == Pose.Dance || w.cur.pose == Pose.Phone) return; if (UnityEngine.Random.value < .25f && w.cur.pose == Pose.Idle) { w.g.pose = Pose.Laugh; w.g.Emote("Joy", 1.8f); w.t = 1.8f; } else { w.g.Talk(UnityEngine.Random.Range(1.5f, 3f)); } }
    /// Neighbours go out and come home while nobody is looking.
    static void Move(Who w, Vector3 p)
    {
        if (!w.n) { w.n = Npc.Find(w.id); if (!w.n) return; w.home = w.n.transform.localPosition; w.homeQ = w.n.transform.localRotation; w.homeP = w.n.transform.parent; w.homePose = w.n.girl ? w.n.girl.pose : Pose.Idle; w.cur = null; } if (w.n.Hidden || Game.I.panel is TalkPanel) return;
        var s = Needed(w.id) ? null : Turn(w); if (s == w.cur) return; var tr = w.n.transform; float yaw = 0; Vector3 to = s != null ? Pos(s, out yaw) : w.homeP ? w.homeP.TransformPoint(w.home) : w.home; if ((tr.position - p).magnitude < 16 || (to - p).magnitude < 16 || w.n.girl && w.n.girl.Visible && (tr.position - p).magnitude < 45) { if (!Needed(w.id)) return; if ((tr.position - p).magnitude < 16) return; }
        w.cur = s; if (s == null) { tr.SetParent(w.homeP, false); tr.localPosition = w.home; tr.localRotation = w.homeQ; } else { tr.SetParent(Story.Root, true); tr.SetPositionAndRotation(Free(to, Sits(s)), Quaternion.Euler(0, yaw, 0)); } if (w.n.girl) { w.n.girl.pose = s != null ? s.pose : w.homePose; w.n.girl.seated = Sits(s); }
    }

    // ---------- the meet ----------
    static AudioSource music;
    static void MeetSign()
    {
        var clip = Resources.Load<AudioClip>("Audio/music/forro_radio"); if (clip) { music = Kit.Node(Story.Root, new Vector3(-203.4f, 1, 323.4f), "som_encontro").AddComponent<AudioSource>(); music.clip = clip; music.loop = true; music.playOnAwake = false; music.spatialBlend = 1; music.rolloffMode = AudioRolloffMode.Linear; music.minDistance = 3; music.maxDistance = 34; music.dopplerLevel = 0; }
        var b = Kit.Node(Story.Root, new Vector3(-188.6f, .05f, 306.5f), "placa_encontro", new Vector3(0, 78, 0)).transform; var wood = Kit.Mat(Kit.Hex("3a1f4f"), .3f); foreach (int s in new[] { -1, 1 }) Kit.Box(b, new Vector3(s * .5f, .7f, 0), new Vector3(.06f, 1.4f, .06f), wood, false); Kit.Box(b, new Vector3(0, 1.1f, 0), new Vector3(1.2f, 1, .05f), wood); foreach (int s in new[] { -1, 1 }) { var r = new Vector3(0, s > 0 ? 180 : 0, 0); float z = s * .032f; Kit.Text(b, new Vector3(0, 1.45f, z), "ENCONTRO DE CARROS", .1f, Kit.Hex("ff7fb5"), r); Kit.Text(b, new Vector3(0, 1.2f, z), "TODO DIA", .13f, Color.white, r); Kit.Text(b, new Vector3(0, .95f, z), "19h às 4h", .2f, Kit.Hex("ffd84d"), r); Kit.Text(b, new Vector3(0, .73f, z), "traga o carro e a história dele", .055f, Color.white, r); }
        Simple.On(b.gameObject, () => MeetNight.Open ? "O Encontro está rolando!\nConverse com os donos dos carros" : "Encontro de carros: todo dia, das 19h às 4h\n[E] Esperar até as 19h", p => Wait(), 3);
    }
    public static void Wait() { if (MeetNight.Open) return; Game.I.hour = 19.02f; Game.I.fatigue = Mathf.Min(100, Game.I.fatigue + 6); Game.I.Say("As luzes acenderam. Os motores estão chegando!", UI.Pink); Sfx.Play("win", .6f); }
}

/// The cars of the meet that show a real engine: built like any car, fitted with the real kits, then frozen into a few plain meshes.
public class MeetCar : MonoBehaviour
{
    static readonly string[] Show = { "0:supra:f4f4f0:turbo,intercooler,escape,freios", "3:maverick:1a1a1e:blower,escape,pneus", "5:gol:2f6fb0:leve,gaiola,bancos,weber,suspensao" };
    public static bool Is(int i) { return Show.Any(s => s.StartsWith(i + ":")); }
    public static void Make(int i, Transform parent, Vector3 p, float yaw) { var q = Show.First(s => s.StartsWith(i + ":")).Split(':'); var n = Kit.Node(parent, Vector3.zero, "c"); var m = n.AddComponent<MeetCar>(); m.Begin(q, p, yaw); }
    /// Any car with its kits shown, hood open: "maverick:e05a1e:blower,escape" (car show).
    public static void Put(string spec, Transform parent, Vector3 p, float yaw) { Kit.Node(parent, Vector3.zero, "c").AddComponent<MeetCar>().Begin(("0:" + spec).Split(':'), p, yaw); }
    void OnDestroy() { if (!c) return; if (c.motor) Destroy(c.motor.gameObject); Destroy(c.gameObject); }
    Car c; void Begin(string[] q, Vector3 p, float yaw) { c = Car.Create(PartDB.Car(q[1]), p, yaw, Kit.Hex(q[2])); c.Complete(.95f, .02f); c.rb.isKinematic = true; foreach (var m in q[3].Split(',')) c.mods.Add(m); c.hoodOpen = true; Folk.I.StartCoroutine(Freeze()); }
    IEnumerator Freeze()
    {
        for (float t = 0; t < 1.6f; t += Time.deltaTime) { if (!c) yield break; yield return null; } if (!this) yield break; var root = Kit.Node(transform, Vector3.zero, "frozen").transform; var trs = new List<Transform> { c.transform }; if (c.motor && !c.motor.transform.IsChildOf(c.transform)) trs.Add(c.motor.transform);
        foreach (var l in c.GetComponentsInChildren<LODGroup>(true)) { var ls = l.GetLODs(); for (int i = 1; i < ls.Length; i++) foreach (var r in ls[i].renderers) if (r && !ls[0].renderers.Contains(r)) r.enabled = false; }
        foreach (var tr in trs) foreach (var r in tr.GetComponentsInChildren<MeshRenderer>()) { var f = r.GetComponent<MeshFilter>(); if (!r.enabled || !f || !f.sharedMesh || r.GetComponent<TextMesh>()) continue; var g = new GameObject(r.name); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; var n = g.AddComponent<MeshRenderer>(); n.sharedMaterials = r.sharedMaterials; n.shadowCastingMode = r.shadowCastingMode; var pb = new MaterialPropertyBlock(); r.GetPropertyBlock(pb); if (!pb.isEmpty) n.SetPropertyBlock(pb); }
        var bx = root.gameObject.AddComponent<BoxCollider>(); var d = c.def; root.gameObject.name = "carro_" + d.id; var h = Kit.Node(transform, c.transform.position, "bloco", c.transform.eulerAngles); var hb = h.AddComponent<BoxCollider>(); hb.center = new Vector3(0, d.hgt / 2, 0); hb.size = new Vector3(d.wid, d.hgt - .2f, d.len); Destroy(bx); Town.Merge(root, 0); if (c.motor) c.motor.gameObject.SetActive(false); c.gameObject.SetActive(false); Car.All.Remove(c);
    }
}
