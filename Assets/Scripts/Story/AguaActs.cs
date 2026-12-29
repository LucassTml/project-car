using System;
using System.Collections.Generic;
using UnityEngine;

/// What there is to do on the water, one class per mission. All of them are played from the boat itself, with a few bars on the screen.
public abstract class MarAct : Act
{
    protected string kind = "lancha", col, plate, where = "amarrada no trapiche da Dalva"; protected Vector3 home = new Vector3(-195, 0, -340); protected float homeYaw = 180; protected Boat b;
    protected static Player P { get { return Game.I.player; } } protected bool On { get { return b && Boats.Ridden == b; } } protected Vector3 Pos { get { return b ? b.transform.position : home; } }
    protected string Aboard { get { return "Suba " + (kind == "lancha" ? "na lancha " : kind == "jet" ? "no jet ski " : "no caiaque ") + where + "."; } }
    /// The mission on the screen owns the clock and the rivals.
    protected bool Mine { get { var f = Quests.Focus; return Trip.Forced || f == null || f.def.id == quest; } }
    public override void Start() { b = Boats.Lend(quest, kind, home, homeYaw, col, plate); }
    public override void Stop() { Boats.HoldE = false; Boats.Return(quest); } protected bool Seat() { if (On) return true; if (P.Driving) P.Leave(); if (Boats.Riding) P.Unboard(true); P.Board(b); return false; }
    protected static float D(Vector3 a, Vector3 c) { a.y = c.y = 0; return (a - c).magnitude; }
    protected static LineRenderer Rope(string c = "d9c08a", float w = .035f) { var g = Kit.Node(null, Vector3.zero, "corda"); var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = Kit.Mat(Kit.Hex(c), .1f); l.startWidth = l.endWidth = w; l.positionCount = 12; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return l; }
    protected static void Hang(LineRenderer l, Vector3 a, Vector3 c, float sag) { for (int i = 0; i < 12; i++) { float t = i / 11f; var p = Vector3.Lerp(a, c, t); p.y -= sag * 4 * t * (1 - t); l.SetPosition(i, p); } }
    /// Small round buoy, optionally with a flag.
    public static GameObject Buoy(Vector3 p, string c, string flag = null) { p.y = Land.Sea; var g = Kit.Node(null, p, "boia"); Kit.Ball(g.transform, new Vector3(0, .1f, 0), new Vector3(.95f, .8f, .95f), Kit.Mat(Kit.Hex(c), .5f)); Kit.Cyl(g.transform, new Vector3(0, .15f, 0), .49f, .12f, Kit.Mat(Color.white, .4f), null, false, 18); Kit.Cyl(g.transform, new Vector3(0, .9f, 0), .03f, 1.2f, Kit.Mat(Kit.Hex("2b2f36"), .4f)); if (flag != null) { Kit.Box(g.transform, new Vector3(.26f, 1.3f, 0), new Vector3(.52f, .34f, .02f), Kit.Mat(Kit.Hex(c), .2f), false); foreach (float z in new[] { -.013f, .013f }) Kit.Text(g.transform, new Vector3(.26f, 1.3f, z), flag, .24f, Color.white, new Vector3(0, z > 0 ? 180 : 0, 0)); } g.AddComponent<BoatFloat>().Set(.1f, .45f); return g; }
    protected static void Del(GameObject g) { if (g) UnityEngine.Object.Destroy(g); }
}

/// A net, a tyre and somebody's washing machine: throw the hook, pull it in, do not tear the rope.
public class GanchoAct : MarAct
{
    class It { public Vector3 p; public string name, say; public float weight; public GameObject g; } readonly List<It> all = new List<It>(); string K(int i) { return "mf_" + quest + "_g" + i; } int Got { get { int n = 0; for (int i = 0; i < all.Count; i++) if (Story.Has(K(i))) n++; return n; } }
    LineRenderer rope; GameObject hook, ring; float charge, fly, strain, slack; bool loading, flying, inWater; Vector3 hp, hv; It on; static readonly Vector3 Pier = new Vector3(-198, 0, -354);
    public GanchoAct() { plate = "FAXINA"; col = "2f8f83"; Add(-226, -392, "rede perdida", "Rede fantasma: pesca sozinha e não divide com ninguém.", 1); Add(-262, -424, "pneu", "Aro 13, meia-vida. Já vi pior rodando.", .8f); Add(-318, -402, "galão de óleo", "Vazio. Alguém vai ouvir da Mirela.", .5f); Add(-352, -432, "cone de trânsito", "Um cone. A noventa metros da praia. Obra dos peixes?", .4f); Add(-300, -452, "isopor", "Dentro: três latinhas e um caranguejo ofendido.", .4f); Add(-222, -436, "máquina de lavar", "Uma máquina de lavar! Boiando! E a tampa ainda fecha.", 1.9f); }
    void Add(float x, float z, string n, string s, float w) { all.Add(new It { p = new Vector3(x, 0, z), name = n, say = s, weight = w }); }
    public override void Start() { base.Start(); for (int i = 0; i < all.Count; i++) if (!Story.Has(K(i))) { var t = all[i]; t.p.y = Land.Sea; t.g = Kit.Node(null, t.p, "lixo"); Look(t.g.transform, i); t.g.AddComponent<BoatFloat>().Set(.05f, .6f); } rope = Rope(); rope.enabled = false; hook = Kit.Node(null, Vector3.zero, "gancho"); var m = Kit.Mat(Kit.Hex("c9d0d4"), .6f, .7f); Kit.Cyl(hook.transform, Vector3.up * .12f, .02f, .3f, m); for (int i = 0; i < 3; i++) Kit.Torus(hook.transform, Quaternion.Euler(0, i * 120, 0) * new Vector3(.07f, 0, 0), .07f, .014f, m, new Vector3(90, i * 120, 0)); hook.SetActive(false); ring = Kit.Node(null, Vector3.zero, "alvo"); Marks.Ground(ring.transform, 1.3f); ring.SetActive(false); }
    static void Look(Transform t, int i)
    {
        Func<string, float, Material> M = (h, s) => Kit.Mat(Kit.Hex(h), s); if (i == 0) { for (int k = 0; k < 9; k++) Kit.Ball(t, new Vector3(Mathf.Sin(k * 2.4f) * .9f, .05f, Mathf.Cos(k * 2.4f) * .9f), Vector3.one * .2f, M("ff8a3a", .4f)); Kit.Ball(t, Vector3.zero, new Vector3(1.9f, .26f, 1.7f), M("3f7f6f", .05f)); }
        else if (i == 1) Kit.Torus(t, new Vector3(0, .05f, 0), .32f, .12f, M("1d1c20", .2f)); else if (i == 2) { Kit.Cyl(t, new Vector3(0, .1f, 0), .22f, .6f, M("d23c2e", .4f), new Vector3(80, 0, 0), false, 16); Kit.Cyl(t, new Vector3(0, .24f, .3f), .05f, .1f, M("17151a", .3f), new Vector3(80, 0, 0)); } else if (i == 3) { Kit.Cone(t, new Vector3(0, .12f, .1f), .2f, .03f, .7f, M("ff6a2a", .3f), new Vector3(70, 0, 0)); Kit.Cone(t, new Vector3(0, .13f, .1f), .15f, .1f, .16f, M("f4f4f0", .3f), new Vector3(70, 0, 0)); Kit.Box(t, new Vector3(0, .02f, -.22f), new Vector3(.5f, .5f, .04f), M("ff6a2a", .3f), false, new Vector3(-20, 0, 0)); }
        else if (i == 4) { Kit.Box(t, new Vector3(0, .12f, 0), new Vector3(.75f, .4f, .48f), M("f4f4f0", .1f), false, new Vector3(4, 0, 7)); Kit.Box(t, new Vector3(0, .35f, 0), new Vector3(.8f, .08f, .52f), M("4aa3d8", .3f), false, new Vector3(4, 0, 7)); } else { Kit.Box(t, new Vector3(0, .12f, 0), new Vector3(.68f, .8f, .68f), M("f4f4f0", .5f), false, new Vector3(18, 0, 14)); Kit.Cyl(t, new Vector3(.06f, .22f, -.36f), .2f, .05f, M("27343c", .85f), new Vector3(108, 0, 14), false, 20); }
    }
    public override string Text { get { if (!On) return Aboard; if (Got >= all.Count) return "Mar limpo! Leve tudo de volta para o trapiche, devagar."; if (on != null) return "Segure o botão esquerdo para puxar. Solte quando a corda esticar demais."; return "Chegue perto do lixo, pare, e segure o botão esquerdo para jogar o gancho.  (" + Got + "/" + all.Count + ")"; } }
    public override Vector3? At { get { if (!On) return Pos + Vector3.up * 1.5f; if (Got >= all.Count) return Pier + Vector3.up; Vector3? r = null; float d = 1e9f; for (int i = 0; i < all.Count; i++) if (!Story.Has(K(i))) { float q = D(all[i].p, Pos); if (q < d) { d = q; r = all[i].p + Vector3.up * 1.2f; } } return r; } }
    Vector3 From { get { return b.transform.TransformPoint(new Vector3(0, .9f, .6f)); } }
    public override void Tick(float dt)
    {
        if (!On) { Reset(); return; } if (Got >= all.Count) { if (D(Pos, Pier) < 9 && Mathf.Abs(b.v) < 1.8f) Done = true; return; } bool press = !Game.I.Busy && In.GetMouseButton(0);
        if (on != null)
        {
            var to = From; var q = on.g.transform.position; float d = D(q, to); bool pull = press; strain += (pull ? .30f + on.weight * .17f + Mathf.Abs(b.v) * .1f : -.62f) * dt; strain = Mathf.Max(0, strain); if (strain > 1) { Game.I.Say("O gancho escapou. Puxe um pouco, espere um pouco.", UI.Yellow); Sfx.Play("throw", .7f); on.g.GetComponent<BoatFloat>().Set(.05f, .6f); on.p = q; Reset(); return; }
            if (pull) { var dir = to - q; dir.y = 0; q += dir.normalized * Mathf.Min(d, (2.6f - on.weight * .75f) * dt); q.y = Land.Sea; on.g.GetComponent<BoatFloat>().Moor(q, on.g.transform.eulerAngles.y); if (UnityEngine.Random.value < dt * 8) { Agua.Foam(q, Vector3.zero, 1, 1.4f); Sfx.At("slosh", q, .3f); } } hook.transform.position = on.g.transform.position + Vector3.up * .2f; Hang(rope, From, hook.transform.position, Mathf.Lerp(.5f, .02f, strain)); if (d < 1.9f) Take(all.IndexOf(on)); return;
        }
        if (flying) { hv += Vector3.down * 9.8f * dt; hp += hv * dt; hook.transform.position = hp; Hang(rope, From, hp, .3f); if (hp.y < Land.Sea) { flying = false; Agua.Splash(hp, .3f); It best = null; float bd = 1.9f; for (int i = 0; i < all.Count; i++) if (!Story.Has(K(i))) { float q = D(all[i].g.transform.position, hp); if (q < bd) { bd = q; best = all[i]; } } if (best != null) { on = best; strain = .1f; Sfx.Play("snap", .7f); } else { inWater = true; slack = .8f; } } return; }
        if (inWater) { slack -= dt; hp = Vector3.MoveTowards(hp, From, dt * 14); hook.transform.position = hp; Hang(rope, From, hp, .2f); if (slack < 0) Reset(); return; }
        var f = P.cam.transform.forward; f.y = 0; f.Normalize(); if (press && Mathf.Abs(b.v) < 3) { loading = true; charge = Mathf.PingPong(fly += dt * .75f, 1); var t = From + f * Range; t.y = Agua.Level(t) + .06f; ring.SetActive(true); ring.transform.position = t; } else if (loading) { loading = false; ring.SetActive(false); fly = 0; flying = true; hp = From; float T = .35f + Range * .055f; hv = f * (Range / T) + Vector3.up * ((Land.Sea - hp.y) / T + 4.9f * T); hook.SetActive(true); rope.enabled = true; Sfx.Play("throw"); } else if (press) Game.I.Say("Pare o barco antes de jogar o gancho."); else fly = 0;
    }
    float Range { get { return 3 + charge * 15; } }
    void Take(int i) { var t = all[i]; Story.Set(K(i)); Sfx.Play("coin"); Game.I.Say(t.say, UI.Cream); t.g.GetComponent<BoatFloat>().enabled = false; t.g.transform.SetParent(b.transform, false); t.g.transform.localPosition = new Vector3((i % 2 - .5f) * .5f, .1f + i / 2 * .22f, 1.25f - i % 3 * .3f); t.g.transform.localRotation = Quaternion.Euler(0, i * 70, 0); t.g.transform.localScale = Vector3.one * (i == 0 ? .45f : i == 5 ? .8f : .75f); Reset(); }
    void Reset() { on = null; flying = inWater = loading = false; charge = fly = strain = 0; if (hook) hook.SetActive(false); if (rope) rope.enabled = false; if (ring) ring.SetActive(false); }
    public override void Gui() { float y = 34; if (loading) Trip.Box(ref y, "Força: " + Range.ToString("F0") + " m", charge, UI.Yellow); if (on != null) Trip.Box(ref y, "Corda", strain, strain > .75f ? UI.Red : UI.Green); }
    public override void Stop() { foreach (var t in all) if (t.g) Del(t.g); if (rope) Del(rope.gameObject); Del(hook); Del(ring); base.Stop(); }
    public override void Test() { if (!Seat()) return; for (int i = 0; i < all.Count; i++) if (!Story.Has(K(i))) { b.Put(all[i].p + new Vector3(4, 0, 0), 0); Take(i); return; } b.Put(Pier, 90); }
}

/// A fishing boat sits on the sand. Only the swell can lift it: pull when it does, ease off when it does not.
public class ReboqueAct : MarAct
{
    GameObject boat; LineRenderer rope; bool tied; float tension, gone, wave, over; int ropes = 3; static readonly Vector3 Stuck = new Vector3(-296, 0, -487), Dir = new Vector3(-.35f, 0, 1).normalized; const float Need = 17, Period = 6.5f;
    public ReboqueAct() { plate = "MULA"; col = "2f6fb0"; }
    public override void Start() { base.Start(); boat = Kit.Node(null, Stuck, "encalhado", new Vector3(0, Mathf.Atan2(Dir.x, Dir.z) * Mathf.Rad2Deg, 0)); BoatShapes.Trawler(boat.transform, "e0701f", "f4f4f0", "BOA VONTADE"); Town.Merge(boat.transform, 0); var c = boat.AddComponent<BoxCollider>(); c.center = new Vector3(0, .5f, 0); c.size = new Vector3(2.4f, 1.9f, 7.8f); rope = Rope("e8d9b0", .05f); rope.enabled = false; Place(0); }
    Vector3 Bow { get { return boat.transform.TransformPoint(new Vector3(0, 1.3f, 3.9f)); } } float Lift { get { float t = Mathf.Repeat(wave, Period) / Period; return Mathf.Pow(Mathf.Clamp01(Mathf.Sin((t - .55f) / .45f * Mathf.PI)), .7f) * (t > .55f ? 1 : 0); } }
    void Place(float lift) { var p = Stuck + Dir * gone; float free = Mathf.Clamp01(gone / Need); p.y = Mathf.Lerp(Land.Y(p.x, p.z) + .72f + lift * .28f, Agua.Level(p) + .1f, Mathf.Max(free * free, Agua.Depth(p) > .95f ? 1 : 0)); boat.transform.SetPositionAndRotation(p, Quaternion.Euler(-2 - lift * 3, Mathf.Atan2(Dir.x, Dir.z) * Mathf.Rad2Deg, (1 - free) * (9 - lift * 7))); }
    public override string Text { get { return !On ? Aboard : !tied ? D(Pos, Bow) < 13 ? "Pare aqui e aperte [E] para jogar o cabo." : "Vá até a traineira encalhada, no lado do Bar do Meio que olha para a praia." : "Acelere para longe da areia quando a onda levantar a traineira.\nQuando ela baixar, alivie: o cabo não é eterno.  (cabos: " + ropes + ")"; } } public override Vector3? At { get { return !On ? Pos + Vector3.up * 1.5f : !tied ? Bow + Vector3.up * 2 : Stuck + Dir * (Need + 22) + Vector3.up; } }
    public override void Tick(float dt)
    {
        wave += dt; float l = Lift; Place(l); if (l > .1f && UnityEngine.Random.value < dt * 14) { var q = boat.transform.TransformPoint(new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), 0, UnityEngine.Random.Range(-4f, 4))); Agua.Foam(q, Dir * -.6f, 1.6f, 1.6f, .6f); } if (Mathf.Repeat(wave, Period) < Period * .55f && Mathf.Repeat(wave + dt, Period) >= Period * .55f) Sfx.At("splash", boat.transform.position, .8f, .55f);
        Boats.HoldE = On && (tied || D(Pos, Bow) < 13); if (!On) { if (tied) Loose(); return; } var stern = b.transform.TransformPoint(new Vector3(0, .5f, -2.2f)); if (!tied) { if (D(Pos, Bow) < 13 && Mathf.Abs(b.v) < 2 && !Game.I.Busy && In.GetKeyDown(KeyCode.E)) { tied = true; rope.enabled = true; tension = 0; Sfx.Play("throw"); Game.I.Say("Cabo preso! Fique de costas para a traineira e espere a onda.", UI.Cream); } return; }
        var d = stern - Bow; d.y = 0; float len = d.magnitude; const float L = 9; Hang(rope, Bow, stern, Mathf.Lerp(1.1f, .02f, Mathf.Clamp01((len - L + 2) / 2))); if (len < L) { tension = Mathf.MoveTowards(tension, 0, dt * 1.4f); return; }
        d /= len; float pull = Mathf.Max(0, Vector3.Dot(b.transform.forward, d)) * Mathf.Max(0, b.throttle), away = Vector3.Dot(b.Vel, d); if (away > 0) b.Vel -= d * away * Mathf.Clamp01(dt * 14); if (len > L + .3f) b.Vel -= d * (len - L) * dt * 6; float good = Vector3.Dot(d, Dir); if (l > .25f && good > .2f) { float m = pull * l * 2.6f * dt * good; gone += m; tension = Mathf.MoveTowards(tension, .35f * pull, dt); } else tension += (pull * .62f - .5f * (1 - pull)) * dt; tension = Mathf.Max(0, tension);
        if (tension > 1) { ropes--; Loose(); Sfx.Play("snap"); P.Shake(.4f); if (ropes <= 0) { Fail("O último cabo arrebentou."); return; } Game.I.Say("O cabo estourou! Sobraram " + ropes + ". Puxe só na onda.", UI.Yellow); } if (gone >= Need) { Loose(); Done = true; gone = Need + 2; Game.I.Say("Flutuou! A traineira buzinou de alegria.", UI.Green); Sfx.At("horn", boat.transform.position, 1, .6f); }
    }
    void Loose() { tied = false; rope.enabled = false; tension = 0; }
    public override void Gui() { if (!tied) return; float y = 34, l = Lift, t = Mathf.Repeat(wave, Period) / Period; Trip.Box(ref y, l > .2f ? "ONDA! Acelere!" : "Próxima onda", l > .2f ? l : t / .55f, l > .2f ? UI.Green : UI.Blue); Trip.Box(ref y, "Cabo", tension, tension > .7f ? UI.Red : UI.Yellow); Trip.Box(ref y, "Fora da areia", gone / Need, UI.Pink); }
    public override void Stop() { if (boat) { if (Done) { boat.AddComponent<BoatFloat>().Set(.15f, 1.6f); UnityEngine.Object.Destroy(boat, 240); } else Del(boat); } if (rope) Del(rope.gameObject); base.Stop(); }
    public override void Test() { if (!Seat()) return; if (!tied) { b.Put(Stuck + Dir * 13, Mathf.Atan2(Dir.x, Dir.z) * Mathf.Rad2Deg); tied = true; rope.enabled = true; return; } b.Put(Stuck + Dir * (13 + gone), b.yaw); gone += 5; }
}

/// Motor kayaks round the sandbank, four boats, one trophy made of a hub cap.
public class RegataAct : MarAct
{
    static readonly Vector3[] Way = { new Vector3(-262, 0, -469), new Vector3(-216, 0, -463), new Vector3(-176, 0, -487), new Vector3(-178, 0, -524), new Vector3(-222, 0, -544), new Vector3(-275, 0, -545), new Vector3(-328, 0, -536), new Vector3(-352, 0, -505), new Vector3(-326, 0, -470), new Vector3(-262, 0, -466) };
    class Riv { public Boat b; public string id; public float speed, off; public int i = 1; public bool done; } readonly List<Riv> riv = new List<Riv>(); readonly List<GameObject> marks = new List<GameObject>(); GameObject ring; int at; float count = -1, arm = 1, wait, race; bool go, draft; int place = 1; static readonly Quaternion Side = Quaternion.Euler(0, 90, 0);
    public RegataAct() { kind = "caiaque"; plate = "13"; col = "ff6fa8"; home = new Vector3(-258, 0, -473); homeYaw = 80; where = "na areia, na frente do Bar do Meio"; }
    static Vector3 Dir(int i) { var d = Way[Mathf.Min(i + 1, Way.Length - 1)] - Way[Mathf.Max(0, i - 1)]; d.y = 0; return d.normalized; }
    public override void Start()
    {
        base.Start(); for (int i = 1; i < Way.Length; i++) { var s = Side * Dir(i); bool end = i == Way.Length - 1; marks.Add(Buoy(Way[i] + s * 5.5f, end ? "2b2f36" : "ff8a3a", end ? "FIM" : i.ToString())); marks.Add(Buoy(Way[i] - s * 5.5f, end ? "2b2f36" : "ffd84d")); } ring = Kit.Node(null, Way[1], "alvo"); Marks.Ground(ring.transform, 4.5f);
        float f = Mathf.Lerp(1, 1.045f, Mathf.InverseLerp(1, .65f, Dif.Now.time)) * (Dif.Now.time > 1 ? .94f : 1); foreach (var q in new[] { ("duarte", "4", "2f6fb0", 5.36f, -3.6f), ("bebel", "2", "2f8f83", 5.02f, 3.4f), ("lia", "9", "f4f4f0", 4.80f, 7) }) { var r = new Riv { id = q.Item1, speed = q.Item4 * f, off = q.Item5 }; r.b = Boat.Make("caiaque", Way[0] + new Vector3(-2, 0, q.Item5), 80, q.Item3, q.Item2); r.b.Crew(q.Item1); r.b.may = null; r.b.manned = false; riv.Add(r); } Npc.Away("duarte", true); Npc.Away("bebel", true); Npc.Away("lia", true);
    }
    public override string Text { get { return !On ? Aboard : !go ? count > 0 ? "Segure firme..." : "Alinhe na largada, ao lado dos outros, e pare." : "Passe entre as boias, na ordem.  " + Mathf.Min(at, Way.Length - 1) + "/" + (Way.Length - 1) + "\n[Shift] remar junto com o motor. Atrás de outro caiaque, a água ajuda."; } } public override Vector3? At { get { return !On ? Pos + Vector3.up * 1.4f : (go ? Way[Mathf.Min(at, Way.Length - 1)] : Way[0]) + Vector3.up * 1.4f; } }
    public override void Tick(float dt)
    {
        if (!Mine || !On) { if (go) { Fail("Você saiu da regata."); } return; } if (!go) { if (count < 0) { if (D(Pos, Way[0]) < 7 && Mathf.Abs(b.v) < 1) { if ((wait += dt) > .8f) { count = 3.4f; b.yaw = 80; } } else wait = 0; return; } float o = count; count -= dt; if (Mathf.CeilToInt(o - .4f) != Mathf.CeilToInt(count - .4f)) Sfx.Play(count <= .4f ? "win" : "tick"); b.Vel *= .9f; if (count <= .4f) { go = true; at = 1; count = 0; race = 0; } return; }
        race += dt; int ahead = 0; float me = Progress(at, Pos); draft = false; foreach (var r in riv)
        {
            if (!r.done) { var s = Side * Dir(r.i); var t = Way[r.i] + s * Mathf.Clamp(r.off, -3.2f, 3.2f); float lead = Progress(r.i, r.b.transform.position) - me, sp = r.speed * (lead > 26 ? .90f : lead < -22 ? 1.05f : 1); if (r.id == "duarte" && r.i == 5 && lead > 4) sp *= .72f; /* waves at the bar, every year */ r.b.drag = sp / r.b.spec.top; if (r.b.Aim(t, 99) < 4.5f) { r.i++; if (r.i >= Way.Length) { r.done = true; r.b.Input(0, 0, false); } } } else r.b.Input(0, .3f, false); if (r.done || Progress(r.i, r.b.transform.position) > me) ahead++; var l = r.b.transform.InverseTransformPoint(Pos); if (l.z < -2.2f && l.z > -8 && Mathf.Abs(l.x) < 1.6f) draft = true;
        }
        place = ahead + 1; bool row = !Game.I.Busy && In.GetKey(KeyCode.LeftShift) && arm > .02f && b.throttle > 0; arm = Mathf.Clamp01(arm + (row ? -.13f : .055f) * dt); b.drag = 1 * (row ? 1.17f : 1) * (draft ? 1.07f : 1); if (row && UnityEngine.Random.value < dt * 2.4f) { Sfx.Play("slosh", .4f); Agua.Spray(Pos + b.transform.right * (UnityEngine.Random.value < .5f ? -.7f : .7f), Vector3.up * 1.6f, .7f, .08f, 5); }
        if (ring.transform.position != Way[at]) { ring.transform.position = Way[at] + Vector3.up * (Land.Sea + .05f); } if (D(Pos, Way[at]) < 6.4f) { at++; Sfx.Play("coin"); if (at >= Way.Length) { if (place == 1) { Done = true; Story.Set("ag_regata_t", race); Game.I.Say("PRIMEIRA! " + race.ToString("F1") + " segundos.", UI.Green); } else Fail("Você chegou em " + place + "º. O Duarte já está dando entrevista."); at = Way.Length - 1; } }
    }
    static float Progress(int i, Vector3 p) { float s = 0; i = Mathf.Min(i, Way.Length - 1); for (int k = 1; k <= i; k++) s += D(Way[k], Way[k - 1]); return s - D(p, Way[i]); }
    public override void Gui() { if (count > .4f) { UI.Outline(new Rect(760, 380, 400, 160), Mathf.CeilToInt(count - .4f).ToString(), UI.H1, Color.white, UI.Plum, 130, TextAnchor.MiddleCenter, 5); return; } if (!go) return; float y = 34; Trip.Box(ref y, place + "º de 4" + (draft ? "   (no vácuo)" : ""), 1 - (place - 1) / 4f, place == 1 ? UI.Green : UI.Yellow); Trip.Box(ref y, "Braços", arm, arm > .25f ? UI.Pink : UI.Red); }
    public override void Stop() { foreach (var r in riv) if (r.b) Del(r.b.gameObject); foreach (var m in marks) Del(m); Del(ring); if (b) b.drag = 1; if (riv.Count > 0) { Npc.Away("duarte", false); Npc.Away("bebel", false); Npc.Away("lia", false); } riv.Clear(); marks.Clear(); base.Stop(); }
    public override void Test() { if (!Seat()) return; if (!go) { if (count < 0) { b.Put(Way[0], 80); } else count = Mathf.Min(count, .5f); return; } b.Put(Way[at] + Vector3.right * .5f, 0); }
    /// Fairness check: the boat drives itself like a decent player.
    public bool Bot() { if (!go || !On) return false; In.fake = true; if (arm > .9f) In.held.Add(KeyCode.LeftShift); else if (arm < .1f) In.held.Remove(KeyCode.LeftShift); var t = Way[at]; var d = t - Pos; float a = Mathf.DeltaAngle(b.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); P.TestInput(1, 0, Mathf.Clamp(a / 20, -1, 1), false); return true; } public int Place { get { return place; } } public float Race { get { return race; } } public bool Going { get { return go; } }
}

/// By night to the lighthouse: the rocks can only be seen while the beam passes over them.
public class FarolAct : MarAct
{
    static readonly Vector2[] Rocks = { new Vector2(-404, -503), new Vector2(-433, -497), new Vector2(-414, -517), new Vector2(-452, -512), new Vector2(-440, -521), new Vector2(-392, -488), new Vector2(-378, -468), new Vector2(-398, -470), new Vector2(-418, -481), new Vector2(-362, -452), new Vector2(-385, -447), new Vector2(-446, -484), new Vector2(-410, -455), new Vector2(-350, -474), new Vector2(-372, -497), new Vector2(-469, -527) };
    readonly List<GameObject> rocks = new List<GameObject>(); readonly List<Renderer> foam = new List<Renderer>(); GameObject crate; float health = 100, seen; static readonly Vector3 Goal = new Vector3(-427.6f, 0, -536); Material white; bool Night { get { return Game.I.hour >= 18.6f || Game.I.hour < 5; } }
    public FarolAct() { plate = "CORUJA"; col = "2b2f36"; }
    public override void Start()
    {
        base.Start(); crate = Kit.Node(b.transform, new Vector3(0, .1f, 1.2f), "lampada"); Deco.Prop("wooden_crate_01", crate.transform, Vector3.zero, 8, .8f); Kit.Text(crate.transform, new Vector3(0, .32f, -.42f), "FRÁGIL", .1f, Kit.Hex("b3202c")); white = Fx_(); foreach (var q in Rocks) { var p = new Vector3(q.x, -1.25f, q.y); var g = Kit.Node(null, Vector3.zero, "pedra"); Bits.Rock(g.transform, p, 3.4f); var f = Kit.MeshObj(g.transform, Kit.TorusMesh(1.9f, .16f), white, new Vector3(p.x, Land.Sea + .06f, p.z), null, new Vector3(1, .3f, 1), "espuma"); f.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; foam.Add(f.GetComponent<Renderer>()); rocks.Add(g); }
        b.onHit = v => { if (v < 1.2f) return; health -= 16 + v * 6; Game.I.Say(health > 0 ? "Pedra! A caixa da lâmpada gemeu." : "", UI.Yellow); };
    }
    static Material Fx_() { return Kit.Glow(Kit.Hex("dff4ff"), 1.1f); }
    public override string Text { get { return !Night ? "O farol só serve de guia no escuro. Volte depois das 19h." : !On ? Aboard : D(Pos, Goal) < 14 ? "Encoste no cais do farol e pare." : "Leve a lâmpada até a Ilha do Farol.\nO facho mostra as pedras quando passa. Ande devagar no escuro."; } } public override Vector3? At { get { return !On ? Pos + Vector3.up * 1.5f : Goal + Vector3.up * 2; } }
    public override void Tick(float dt)
    {
        bool mine = Mine && Night && On; Agua.Haze = Mathf.MoveTowards(Agua.Haze, mine && Pos.z < -390 ? 1 : 0, dt * .25f); for (int i = 0; i < foam.Count; i++) { var p = rocks[i].transform.GetChild(0).position; bool lit = !Night || FarolBeam.Lit(p, 9) || On && D(p, Pos) < 8; if (foam[i].enabled != lit) foam[i].enabled = lit; } if (!mine) return; if (health <= 0) { Fail("A lâmpada virou purpurina."); return; } if (Pos.z < -440 && !Story.Has("mf_" + quest + "_dica")) { Story.Set("mf_" + quest + "_dica"); Game.I.Speak("Dalva", "No rádio, câmbio! Conta o facho: ele volta a cada sete segundos. Decora as pedras e anda no escuro.", Cast.Face("dalva")); } if (D(Pos, Goal) < 8 && Mathf.Abs(b.v) < 1.5f) { Done = true; Game.I.Say("Entregue. Suba a escada e procure o faroleiro.", UI.Green); }
    }
    public override void Gui() { if (!On || !Night) return; float y = 34; Trip.Box(ref y, "Lâmpada do farol", health / 100, health > 45 ? UI.Pink : UI.Red); }
    public override void Stop() { Agua.Haze = 0; foreach (var g in rocks) Del(g); rocks.Clear(); foam.Clear(); Del(crate); if (b) b.onHit = null; base.Stop(); }
    public override void Test() { if (!Night) Game.I.hour = 21; if (!Seat()) return; b.Put(Goal, 180); }
}

/// The wind takes four people on inflatable animals out to sea. One seat, one clock.
public class ResgateAct : MarAct
{
    class T { public Vector3 p, v; public GameObject g; public Girl girl; public string say; public bool safe; } readonly List<T> ts = new List<T>(); T on; float left, full = 158; bool go; GameObject rider, ring; static readonly Vector3 Safe = new Vector3(-322, 0, -311);
    public ResgateAct() { kind = "jet"; plate = null; col = "d8342c"; home = new Vector3(-318, 0, -313); homeYaw = 180; where = "vermelho da Mirela, na água em frente à torre"; }
    public override void Start()
    {
        base.Start(); left = full = Dif.Time_(158); var q = new[] { (-296f, -372f, "ped03", "flamingo", "Eu só fechei o olho cinco minutos!"), (-352, -384, "ped07", "rosquinha", "A rosquinha é alugada. Salva ela também!"), (-270, -402, "ped02", "jacaré", "O jacaré tem nome. É Roberto."), (-330, -420, "ped11", "melancia", "Eu acenei para um navio. Ele acenou de volta.") };
        foreach (var a in q) { var t = new T { p = new Vector3(a.Item1, Land.Sea, a.Item2), v = new Vector3((a.Item1 + 312) * .003f, 0, -.32f), say = a.Item5 }; t.g = Kit.Node(null, t.p, "boia_" + a.Item4, new Vector3(0, a.Item1 * 7, 0)); Float(t.g.transform, a.Item4); t.girl = Girl.Spawn(a.Item3, t.g.transform, new Vector3(0, .02f, -.05f), 0, Pose.SitGround); if (t.girl) t.girl.Tint(Folk.Dyes[ts.Count + 1]); t.g.AddComponent<BoatFloat>().Set(.12f, .8f); ts.Add(t); } ring = Kit.Node(null, Safe, "alvo"); Marks.Ground(ring.transform, 5); ring.SetActive(false);
    }
    static void Float(Transform t, string k)
    {
        Func<string, Material> M = h => Kit.Mat(Kit.Hex(h), .7f); string c = k == "flamingo" ? "ff7fb5" : k == "rosquinha" ? "e8a45a" : k == "jacaré" ? "4f9f4a" : "e8445a"; Kit.Torus(t, new Vector3(0, .08f, 0), .62f, .2f, M(c)); if (k == "flamingo") { Kit.Pipe(t, new[] { new Vector3(0, .1f, .7f), new Vector3(0, .7f, .95f), new Vector3(0, 1.15f, .8f), new Vector3(0, 1.25f, 1.05f) }, .09f, M(c), 10); Kit.Ball(t, new Vector3(0, 1.25f, 1.05f), new Vector3(.24f, .22f, .3f), M(c)); Kit.Cone(t, new Vector3(0, 1.19f, 1.25f), .08f, .02f, .22f, M("2b2a30"), new Vector3(100, 0, 0)); }
        else if (k == "rosquinha") { Kit.Torus(t, new Vector3(0, .13f, 0), .62f, .185f, M("ff9cc4")); for (int i = 0; i < 18; i++) Kit.Box(t, new Vector3(Mathf.Cos(i * 1.7f) * (.55f + i % 3 * .08f), .315f, Mathf.Sin(i * 1.7f) * (.55f + i % 3 * .08f)), new Vector3(.08f, .02f, .025f), M(new[] { "ffd84d", "7fd6ff", "f4f4f0" }[i % 3]), false, new Vector3(0, i * 50, 0)); }
        else if (k == "jacaré") { Kit.Ball(t, new Vector3(0, .2f, 1.05f), new Vector3(.4f, .24f, .8f), M(c)); foreach (int s in new[] { -1, 1 }) { Kit.Ball(t, new Vector3(s * .12f, .36f, .85f), Vector3.one * .14f, M("f4f4f0")); Kit.Ball(t, new Vector3(s * .12f, .38f, .91f), Vector3.one * .07f, M("17151a")); } Kit.Cone(t, new Vector3(0, .1f, -1.05f), .2f, .03f, .7f, M(c), new Vector3(-90, 0, 0)); }
        else { Kit.Torus(t, new Vector3(0, .07f, 0), .70f, .17f, M("3f9f4a")); for (int i = 0; i < 12; i++) Kit.Ball(t, new Vector3(Mathf.Cos(i * .52f) * .6f, .275f, Mathf.Sin(i * .52f) * .6f), new Vector3(.05f, .03f, .09f), M("17151a"), new Vector3(0, -i * 30, 0)); }
    }
    int Saved { get { int n = 0; foreach (var t in ts) if (t.safe) n++; return n; } }
    public override string Text { get { return !On ? Aboard : on != null ? "Leve para o raso, em frente à torre. Devagar na chegada.  " + Saved + "/4" : "Chegue DEVAGAR perto de quem está à deriva.  " + Saved + "/4"; } } public override Vector3? At { get { if (!On) return Pos + Vector3.up * 1.6f; if (on != null) return Safe + Vector3.up; Vector3? r = null; float d = 1e9f; foreach (var t in ts) if (!t.safe) { float q = D(t.p, Pos); if (q < d) { d = q; r = t.p + Vector3.up * 1.8f; } } return r; } }
    public override void Tick(float dt)
    {
        if (!Mine) return; if (!On) { if (go) { left -= dt; if (left <= 0) Fail("O tempo acabou. A Mirela foi buscar no bote."); } return; } go = true; left -= dt; if (left <= 0) { Fail("O tempo acabou. A Mirela foi buscar no bote."); return; } foreach (var t in ts) if (!t.safe && t != on) { t.p += t.v * dt; t.g.GetComponent<BoatFloat>().Moor(t.p, t.g.transform.eulerAngles.y + dt * 6); float d = D(t.p, Pos); if (d < 5 && Mathf.Abs(b.v) > 9 && !Game.I.Busy) { left -= 8; t.p += (t.p - Pos).normalized * 5; Agua.Splash(t.p, 1.4f); Game.I.Say("Onda na cara! Menos 8 segundos. Chegue devagar.", UI.Yellow); if (t.girl) t.girl.Emote("Surprised", 4); } if (on == null && d < 3.4f && Mathf.Abs(b.v) < 3) Take(t); }
        bool show = on != null; if (ring.activeSelf != show) ring.SetActive(show); if (show) { ring.transform.position = new Vector3(Safe.x, Agua.Level(Safe) + .03f, Safe.z); if (D(Pos, Safe) < 8 && Mathf.Abs(b.v) < 4) Drop(); }
    }
    void Take(T t) { on = t; t.g.SetActive(false); b.Vel *= .3f; Sfx.Play("splash", .5f); string m = t.girl ? t.girl.id : "ped03"; Game.I.Speak("Banhista", t.say, Girl.Portrait(m)); var r = Girl.Spawn(m, b.transform, new Vector3(0, .62f, -.92f), 0, Pose.Ride); if (r) { r.Tint(Folk.Dyes[ts.IndexOf(t) + 1]); r.lookAtPlayer = false; rider = r.gameObject; } }
    void Drop() { on.safe = true; on = null; Del(rider); Sfx.Play("coin"); int n = Saved; if (n >= 4) { Done = true; Story.Set("ag_resgate_t", left); Game.I.Say("Todo mundo na areia, sobrando " + Mathf.CeilToInt(left) + " segundos!", UI.Green); } else Game.I.Say(n + " de 4 na areia!", UI.Green); }
    public override void Gui() { if (!go) return; float y = 34; Trip.Box(ref y, "Correnteza   " + Mathf.CeilToInt(left) + " s", left / full, left < full * .2f ? UI.Red : UI.Yellow); }
    public override void Stop() { foreach (var t in ts) Del(t.g); ts.Clear(); Del(rider); Del(ring); base.Stop(); }
    public override void Test() { if (!Seat()) return; if (on != null) { b.Put(Safe, 0); return; } foreach (var t in ts) if (!t.safe) { b.Put(t.p + Vector3.right * 2.4f, 0); return; } } public float Left { get { return left; } }
    public bool Bot() { if (!On || At == null) return false; var to = At.Value; var d = to - Pos; float dist = D(to, Pos), a = Mathf.DeltaAngle(b.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), want = dist < 9 ? 2.4f : dist < 22 ? 6 : Mathf.Abs(a) > 45 ? 5 : 15; P.TestInput(b.v < want ? 1 : 0, b.v > want + 1.5f ? 1 : 0, Mathf.Clamp(a / 18, -1, 1), false); return true; }
}

/// Dolphins do not like noise. Stay near, stay slow, and they come by themselves.
public class GolfinhoAct : MarAct
{
    readonly List<Dolphin> all = new List<Dolphin>(); float trust, s, warn; int photos; bool friends; Vector3 lead; static readonly Vector3[] Loop = { new Vector3(-300, 0, -400), new Vector3(-360, 0, -430), new Vector3(-400, 0, -480), new Vector3(-350, 0, -520), new Vector3(-300, 0, -560), new Vector3(-215, 0, -565), new Vector3(-160, 0, -520), new Vector3(-150, 0, -450), new Vector3(-215, 0, -410) };
    public GolfinhoAct() { plate = "SILÊNCIO"; col = "7fd6ff"; } static Vector3 At_(float u) { int n = Loop.Length; u = Mathf.Repeat(u, n); int i = (int)u; float t = u - i; Vector3 a = Loop[(i + n - 1) % n], b = Loop[i], c = Loop[(i + 1) % n], d = Loop[(i + 2) % n]; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); }
    public override void Start() { base.Start(); for (int i = 0; i < 5; i++) { var g = Kit.Node(null, At_(0), "golfinho"); var d = g.AddComponent<Dolphin>(); d.Make(i); all.Add(d); } lead = At_(0); }
    public override string Text { get { return !On ? Aboard : friends ? "Eles vieram! Clique com o botão esquerdo quando um golfinho estiver no ar.  (" + photos + "/3)" : trust <= 0 && D(Pos, lead) > 60 ? "Procure os golfinhos. As gaivotas costumam saber onde." : "Acompanhe de longe, sem barulho: entre 10 e 30 metros, devagar.\nDistância: " + D(Pos, lead).ToString("F0") + " m"; } } public override Vector3? At { get { return !On ? Pos + Vector3.up * 1.5f : lead + Vector3.up * (Land.Sea + 2); } }
    public override void Tick(float dt)
    {
        float d = D(Pos, lead), v = b ? Mathf.Abs(b.v) : 0; bool near = On && d < 30, loud = On && (d < 10 && v > 3.5f || d < 24 && v > 7.5f); if (On) { if (friends) { } else if (loud) { trust = Mathf.Max(0, trust - .16f * dt); if ((warn -= dt) < 0) { warn = 7; Game.I.Say(d < 10 ? "Perto demais! Eles mergulharam." : "Muito barulho. Tire a mão do acelerador.", UI.Yellow); } } else if (near && d > 8) { trust += dt / 30; if (trust >= 1) { friends = true; Game.I.Say("Ficou tudo quieto. E aí eles vieram.", UI.Cream); Sfx.Play("win", .5f); } } else trust = Mathf.Max(0, trust - dt * .015f); }
        s += dt * (loud ? .11f : friends ? 0 : near ? .044f : .030f); if (friends && On) lead = Vector3.Lerp(lead, Pos + b.transform.forward * (5 + v * .6f), 1 - Mathf.Exp(-dt * .9f)); else lead = At_(s); var f = friends && On ? b.transform.forward : (At_(s + .05f) - At_(s)).normalized; for (int i = 0; i < all.Count; i++) all[i].Go(lead, f, i, friends, loud, dt);
        if (friends && On && !Game.I.Busy && In.GetMouseButtonDown(0)) { Dolphin best = null; float ba = 24; foreach (var q in all) if (q.Air > .35f) { float a = Vector3.Angle(P.cam.transform.forward, q.transform.position - P.cam.transform.position); if (a < ba) { ba = a; best = q; } } if (best == null) { Sfx.Play("click"); Game.I.Say("Só água na foto. Espere o salto e aponte para ele."); } else Snap(best); }
        if (photos >= 3 && Game.I.panel == null) Done = true;
    }
    void Snap(Dolphin d) { photos++; Minis.Photo(d.nome + ": " + new[] { "dez no salto, zero na discrição.", "ele sabia que era foto.", "olhou para a câmera. Profissional." }[(photos - 1) % 3], () => { }); }
    public override void Gui() { if (!On || friends) return; float y = 34; Trip.Box(ref y, "Confiança dos golfinhos", trust, UI.Blue); }
    public override void Stop() { foreach (var d in all) if (d) Del(d.gameObject); all.Clear(); base.Stop(); }
    public override void Test() { if (!Seat()) return; if (Game.I.panel is PhotoPanel) { Game.I.Close(); return; } if (!friends) { b.Put(lead + new Vector3(16, 0, 0), 0); trust += .35f; return; } if (photos < 3) Snap(all[photos]); }
    public bool Bot() { if (!On) return false; var d = lead - Pos; float dist = D(lead, Pos), a = Mathf.DeltaAngle(b.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), want = dist > 45 ? 11 : dist > 25 ? 7 : dist > 13 ? 3.6f : 0; P.TestInput(b.v < want ? 1 : 0, 0, Mathf.Clamp(a / 20, -1, 1), false); return friends; } public float Trust { get { return trust; } }
}

/// Swims under the surface, comes up to breathe, jumps now and then.
public class Dolphin : MonoBehaviour
{
    static readonly string[] names = { "Pingo", "Dona Flor", "Freio de Mão", "Bolota", "Vírgula" }; static Mesh body; Transform tail; public string nome; public float Air; float jump = -1, next, ph; Vector3 vel; int k;
    public void Make(int i)
    {
        k = i; nome = names[i]; ph = i * 1.3f; next = 3 + i * 2.1f; float s = i == 4 ? .62f : 1 - i * .04f; var skin = Kit.Mat(Kit.Hex("5f7488"), .75f); var belly = Kit.Mat(Kit.Hex("c9d3d8"), .7f); var n = Kit.Node(transform, Vector3.zero, "corpo").transform; n.localScale = Vector3.one * s; if (!body) body = Kit.Lathe("golfinho", new[] { new Vector2(0, -1.05f), new Vector2(.07f, -1), new Vector2(.16f, -.62f), new Vector2(.255f, -.15f), new Vector2(.28f, .2f), new Vector2(.23f, .56f), new Vector2(.15f, .78f), new Vector2(.055f, .86f), new Vector2(.04f, 1.03f), new Vector2(0, 1.06f) }, 16, true); Kit.MeshObj(n, body, skin, Vector3.zero, new Vector3(90, 0, 0), new Vector3(.95f, 1, 1.05f)); Kit.MeshObj(n, body, belly, new Vector3(0, -.05f, .02f), new Vector3(90, 0, 0), new Vector3(.86f, .93f, .92f));
        Kit.Box(n, new Vector3(0, .36f, -.08f), new Vector3(.03f, .26f, .2f), skin, false, new Vector3(-38, 0, 0)); foreach (int q in new[] { -1, 1 }) { Kit.Box(n, new Vector3(q * .3f, -.1f, .3f), new Vector3(.34f, .025f, .15f), skin, false, new Vector3(0, q * 32, q * -24)); Kit.Ball(n, new Vector3(q * .15f, .05f, .72f), Vector3.one * .035f, Kit.Mat(Kit.Hex("17151a"), .8f)); } tail = Kit.Node(n, new Vector3(0, 0, -1), "cauda").transform; foreach (int q in new[] { -1, 1 }) Kit.Box(tail, new Vector3(q * .16f, 0, -.08f), new Vector3(.34f, .03f, .17f), skin, false, new Vector3(0, q * 26, 0));
    }
    public void Go(Vector3 lead, Vector3 f, int i, bool friends, bool scared, float dt)
    {
        var r = new Vector3(f.z, 0, -f.x); var want = lead + r * ((i - 2) * (friends ? 2.6f : 2.1f)) - f * (Mathf.Abs(i - 2) * 1.6f) + r * Mathf.Sin(Time.time * .4f + ph) * 1.2f; var p = transform.position; var o = p; p.x = Mathf.SmoothDamp(p.x, want.x, ref vel.x, .7f, 30, dt); p.z = Mathf.SmoothDamp(p.z, want.z, ref vel.z, .7f, 30, dt); float lv = Agua.Level(p), y = lv - .34f + Mathf.Max(0, Mathf.Sin(Time.time * 1.15f + ph)) * .34f - (scared ? 1.6f : 0); Air = 0; next -= dt * (friends ? 1.7f : 1);
        if (jump < 0 && next < 0 && !scared) { jump = 0; Agua.Splash(p, .6f); } if (jump >= 0) { float was = jump; jump += dt / 1.25f; y = lv - .4f + Mathf.Sin(jump * Mathf.PI) * (friends ? 2.5f : 1.7f); Air = Mathf.Sin(jump * Mathf.PI); if (jump >= 1) { jump = -1; next = UnityEngine.Random.Range(3.5f, 8); Agua.Splash(p, 1); } } p.y = jump >= 0 ? y : Mathf.Lerp(o.y, y, 1 - Mathf.Exp(-dt * 4)); transform.position = p; var d = p - o; if (d.sqrMagnitude > 1e-6f) { if (jump >= 0) d = new Vector3(f.x, Mathf.Cos(jump * Mathf.PI) * 1.4f, f.z); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-dt * 7)); } if (tail) tail.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 9 + ph) * 24, 0, 0);
    }
}
