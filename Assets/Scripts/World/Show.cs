using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The car show on the square in the Centro, every Saturday from 9 to 17. Drive in from the Rua do Comércio, park in the marked place, sign up, call the judges.
/// Kept in the story variables: show_in (day signed up), show_cat, show_done (day judged), show_wins, show_pod, trn/tr<n> (trophies). A round that is interrupted starts again from "signed up".
public class ShowVenue : Venue
{
    public static readonly Vector3 Slot = new Vector3(-99, .16f, 262); public const float SlotYaw = 90;
    static readonly Vector3[] places = { new Vector3(-91.4f, 90, 272.6f), new Vector3(-76.6f, -90, 272.6f), new Vector3(-67, -90, 262), new Vector3(-91.4f, 90, 250), new Vector3(-76.6f, -90, 250), new Vector3(-67, -90, 257.9f), new Vector3(-67, -90, 266.1f), new Vector3(-91.4f, 90, 278.2f) };
    public class Entry { public string name, car, id; public float mark; public ShowTalk.Rival r; public Vector3 pos; public float yaw, len; public bool me, seen; }
    public readonly List<Entry> field = new List<Entry>(); public readonly List<Entry> list = new List<Entry>(); readonly List<Girl> crowdG = new List<Girl>(), judges = new List<Girl>(); readonly Dictionary<string, Npc> owners = new Dictionary<string, Npc>(); Transform cars, podium; AudioSource cheer; float cheerV; Coroutine round; public static bool Fast; public static ShowSheet Last; bool revving; float rev;
    public static float Level { get { return Story.V("show_wins") + .4f * Story.V("show_pod"); } } static int Day { get { return Game.I.day; } }
    public static bool Entered { get { return Story.V("show_in") == Day; } } public static bool Judged { get { return Story.V("show_done") == Day; } } public bool Judging { get { return Busy; } }
    static Material M(string h, float s = .25f, float m = 0) { return Buildings.M(h, s, m); }
    /// The player's car in the marked place.
    public static Car Mine(float r = 5) { Car b = null; foreach (var c in Car.All) if (c && c.owned) { var d = c.transform.position - Slot; d.y = 0; if (d.magnitude < r) { r = d.magnitude; b = c; } } return b; }

    public override void Decor()
    {
        song = "city_pop"; songAt = new Vector3(-84, 2, 281); int n = 5 + Mathf.Min(3, (int)(Level / 1.5f)); var pick = ShowTalk.Rivals.Select((r, i) => new { r, k = Town.Hash(ev.From(Day) * .73f + i * 3.1f, i + 2.2f) }).OrderBy(x => x.k).Take(n).Select(x => x.r).ToList();
        for (int i = 0; i < pick.Count; i++) { var r = pick[i]; var p = places[i]; var d = PartDB.Car(r.car); var e = new Entry { id = r.id, name = Cast.Name(r.id), car = r.what, r = r, pos = new Vector3(p.x, .16f, p.z), yaw = p.y, len = d.len }; field.Add(e); }
        steps.Add(() => { cars = Kit.Node(root, Vector3.zero, "carros").transform; FestKit.Arch(st, new Vector3(-106.6f, .15f, 262), 90, 8, "EXPOSIÇÃO DE CARROS", "todo sábado • das 9 às 17h", "b83a2a", "fff2c8", "ffb52e", "fff2c8"); });
        steps.Add(() => { var w = M("fff6e0", .1f); foreach (int s in new[] { -1, 1 }) { Kit.Box(st, Slot + new Vector3(0, .008f, s * 1.45f), new Vector3(5.6f, .012f, .1f), w, false); Kit.Box(st, Slot + new Vector3(s * 2.75f, .008f, 0), new Vector3(.1f, .012f, 3), w, false); } Kit.Text(st, Slot + new Vector3(0, .017f, 0), "SUA VAGA", .7f, Kit.Hex("fff6e0"), new Vector3(90, 90, 0)); });
        foreach (var e0 in field) { var e = e0; int i = field.IndexOf(e); steps.Add(() => { if (e.r.open) MeetCar.Put(e.r.car + ":" + e.r.col + ":" + e.r.mods, cars, e.pos, e.yaw); else Bits.ParkedCar(cars, e.r.car, e.r.col, e.pos, e.yaw, .02f); }); steps.Add(() => { var q = Quaternion.Euler(0, e.yaw, 0); var b = Kit.Node(st, e.pos + q * new Vector3(1.25f, 0, e.len / 2 + .35f), "placa", new Vector3(0, e.yaw + 180, 0)).transform; Kit.Box(b, new Vector3(0, .42f, 0), new Vector3(.62f, .42f, .03f), M("fff6e4"), false, new Vector3(18, 0, 0)); Kit.Box(b, new Vector3(0, .2f, .08f), new Vector3(.04f, .42f, .04f), M("3a2a22"), false); Kit.Text(b, new Vector3(0, .48f, -.045f), (i + 1).ToString("00"), .17f, Kit.Hex("b83a2a"), new Vector3(18, 0, 0)); Kit.Text(b, new Vector3(0, .33f, -.09f), e.r.what, Mathf.Min(.055f, .56f / (e.r.what.Length * .55f)), Kit.Hex("3a2a22"), new Vector3(18, 0, 0)); }); }
        steps.Add(() => { var s = FestKit.Stall(st, new Vector3(-91.6f, .16f, 257.6f), 90, "INSCRIÇÕES", "um carro, uma categoria, um sonho", "ffb52e", "fff2c8"); for (int i = 0; i < 3; i++) Cup(Kit.Node(st, s.TransformPoint(new Vector3(-.9f + i * .35f, 1, -.5f)), "taca").transform, "geral", i + 1, .8f); var g = Kit.Trigger(root, s.TransformPoint(new Vector3(.3f, .9f, -.75f)), new Vector3(.6f, 1.1f, 1.6f), "inscricao").gameObject; Simple.On(g, Prompt, p => Use(), 3.2f); });
        steps.Add(() => { podium = Kit.Node(root, new Vector3(-84, .16f, 280.6f), "podio", new Vector3(0, 180, 0)).transform; Func<float, float, string, string, bool> B = (x, h, t, c) => { Kit.Box(podium, new Vector3(x, h / 2, 0), new Vector3(1.1f, h, 1), M(c, .3f)); Kit.Text(podium, new Vector3(x, h * .55f, .51f), t, .34f, Color.white, new Vector3(0, 180, 0)); return true; }; B(0, .8f, "1", "d8a62a"); B(1.15f, .55f, "2", "9aa3ad"); B(-1.15f, .38f, "3", "b0703a"); foreach (int s in new[] { -1, 1 }) Kit.Cyl(podium, new Vector3(s * 2.3f, 1.6f, -.8f), .05f, 3.2f, M("fff2c8"), null, true, 8); Kit.Box(podium, new Vector3(0, 2.6f, -.8f), new Vector3(4.6f, 1.1f, .05f), M("b83a2a", .2f), false); Kit.Text(podium, new Vector3(0, 2.75f, -.77f), "EXPOSIÇÃO DA VILA", .34f, Kit.Hex("fff2c8"), new Vector3(0, 180, 0)); Kit.Text(podium, new Vector3(0, 2.3f, -.77f), "bonito é o carro que anda", .17f, Kit.Hex("ffd98a"), new Vector3(0, 180, 0)); });
        steps.Add(() => { string[] f = { "ffb52e", "fff2c8", "d8402a", "3aa6e0" }; var P = new[] { new Vector3(-94.4f, 4.6f, 267.4f), new Vector3(-73.6f, 4.6f, 267.4f), new Vector3(-73.6f, 4.6f, 256.6f), new Vector3(-94.4f, 4.6f, 256.6f) }; foreach (var q in P) FestKit.Pole(st, new Vector3(q.x, .3f, q.z), 4.4f, "fff2c8"); for (int i = 0; i < 4; i++) Deco.Bunting(st, P[i], P[(i + 1) % 4], .5f, .32f, f); });
        steps.Add(() => { cheer = Kit.Node(root, new Vector3(-84, 1.5f, 262), "plateia").AddComponent<AudioSource>(); cheer.clip = Resources.Load<AudioClip>("Audio/amb/torcida"); cheer.loop = true; cheer.playOnAwake = false; cheer.spatialBlend = .7f; cheer.minDistance = 12; cheer.maxDistance = 90; cheer.volume = 0; });
    }
    /// A cup, a plate or a rosette. place 1..3, other = ribbon for taking part. About 30 cm high.
    public static void Cup(Transform t, string cat, int place, float k = 1)
    {
        var m = place == 1 ? M("f0b83a", .85f, .9f) : place == 2 ? M("c9d0d8", .85f, .9f) : M("c07a3a", .8f, .85f); var wood = M("3a2218", .5f); t.localScale = Vector3.one * k; if (place > 3) { var c = M(place % 2 == 0 ? "e8447c" : "3aa6e0", .3f); for (int i = 0; i < 9; i++) Kit.Ball(t, new Vector3(Mathf.Cos(i * .698f) * .05f, .17f + Mathf.Sin(i * .698f) * .05f, 0), new Vector3(.04f, .04f, .012f), c); Kit.Cyl(t, new Vector3(0, .17f, -.004f), .036f, .012f, M("fff6e0", .3f), new Vector3(90, 0, 0), false, 16); foreach (int s in new[] { -1, 1 }) Kit.Box(t, new Vector3(s * .02f, .07f, .003f), new Vector3(.026f, .15f, .005f), c, false, new Vector3(0, 0, s * 9)); return; }
        Kit.Box(t, new Vector3(0, .03f, 0), new Vector3(.12f, .06f, .1f), wood, false); Kit.Box(t, new Vector3(0, .03f, -.052f), new Vector3(.08f, .028f, .004f), m, false); Kit.Cyl(t, new Vector3(0, .085f, 0), .012f, .05f, m, null, false, 10);
        if (cat == "som") { Kit.Cone(t, new Vector3(0, .19f, 0), .02f, .075f, .16f, m, new Vector3(18, 0, 0), 18); Kit.Cyl(t, new Vector3(0, .265f, .025f), .07f, .006f, M("2a1d18"), new Vector3(18, 0, 0), false, 18); } else if (cat == "prep") { Kit.Cyl(t, new Vector3(0, .19f, 0), .055f, .1f, m, null, false, 20); foreach (float y in new[] { .205f, .222f }) Kit.Cyl(t, new Vector3(0, y, 0), .057f, .006f, M("2a2a30", .5f), null, false, 20); Kit.Cyl(t, new Vector3(0, .125f, 0), .014f, .09f, m, new Vector3(90, 0, 0), false, 10); Kit.Ball(t, new Vector3(0, .25f, 0), new Vector3(.1f, .03f, .1f), m); } else if (cat == "visual") { Kit.Torus(t, new Vector3(0, .2f, 0), .075f, .018f, M("22222a", .3f), new Vector3(90, 0, 0)); for (int i = 0; i < 5; i++) Kit.Box(t, new Vector3(0, .2f, 0) + Quaternion.Euler(0, 0, i * 72) * new Vector3(0, .034f, 0), new Vector3(.02f, .066f, .016f), m, false, new Vector3(0, 0, i * 72)); Kit.Ball(t, new Vector3(0, .2f, 0), Vector3.one * .032f, m); }
        else { Kit.MeshObj(t, Kit.Lathe("taca_show", new[] { new Vector2(.012f, 0), new Vector2(.03f, .015f), new Vector2(.062f, .06f), new Vector2(.074f, .13f), new Vector2(.078f, .15f), new Vector2(.066f, .148f), new Vector2(.05f, .06f), new Vector2(0, .04f) }, 22, true), m, new Vector3(0, .105f, 0)); foreach (int s in new[] { -1, 1 }) Kit.Torus(t, new Vector3(s * .078f, .195f, 0), .03f, .006f, m, new Vector3(90, 0, 0)); if (cat == "geral") for (int i = 0; i < 5; i++) Kit.Cone(t, new Vector3(0, .3f, 0) + Quaternion.Euler(0, 0, i * 72) * new Vector3(0, .026f, 0), .015f, .001f, .04f, m, new Vector3(0, 0, i * 72), 5); }
    }
    static Vector3 P(float x, float z) { return new Vector3(x, .165f, z); }
    Vector3 Front(Vector3 pos, float yaw, float len, int k) { return pos + Quaternion.Euler(0, yaw, 0) * new Vector3((k - 1) * 1.15f, 0, len / 2 + 1.7f + (k == 1 ? .25f : 0)); }
    public override void People()
    {
        folk.Add(() => Person("cida", new Vector3(-91.2f, .165f, 257.4f), -90, Pose.Phone, "glasses_round")); for (int k = 0; k < 3; k++) { int i = k; folk.Add(() => { var n = Person(ShowTalk.Judges[i], P(-86 + i * 2, 277.6f), 180, i == 0 ? Pose.ArmsCrossed : i == 1 ? Pose.HandsOnHips : Pose.Phone, new[] { "glasses_round", "cap", "sunglasses" }[i]); if (n.girl) judges.Add(n.girl); }); }
        foreach (var e0 in field) { var e = e0; folk.Add(() => { var q = Quaternion.Euler(0, e.yaw, 0); var n = Person(e.id, e.pos + q * new Vector3(-1.55f, .005f, e.len / 2 - .4f), e.yaw - 20, (Pose)new[] { (int)Pose.Idle, (int)Pose.ArmsCrossed, (int)Pose.HandsOnHips, (int)Pose.Lean, (int)Pose.HandsBehind }[Mathf.Abs(e.id.GetHashCode()) % 5]); if (n.girl && n.girl.pose == Pose.Lean) n.girl.pose = Pose.Idle; owners[e.id] = n; }); }
        string[] c = { "ped01:5:-88.4:268.6:-60", "ped02:2:-79.8:269.8:60", "ped05:6:-71.6:259.8:100", "ped11:4:-80:254.4:120", "ped07:3:-88:254.6:-110", "ped08:6:-94.2:264.7:-120", "ped09:2:-93.2:266:-135" }; string[] say = { "Eu vim pelo Opala. Mentira, vim pela pipoca. Mas o Opala é lindo.", "Qual é o seu? Vou torcer. Discretamente. Aos berros.", "Meu marido disse que ia só dar uma olhadinha. Foi às nove.", "Tirei foto de todas as rodas. Todas. Umas duas vezes.", "O segredo é encerar em círculos, sabia? Ou em linhas. Brigam por isso.", "O Seu Ataíde nunca deu dez. Dizem que nem para o próprio casamento.", "Se ligarem o V8 de novo eu choro. De alegria, tá?" };
        for (int k = 0; k < c.Length; k++) { int i = k; folk.Add(() => { var q = c[i].Split(':'); var I = System.Globalization.CultureInfo.InvariantCulture; var g = Guest(q[0] + ":" + q[1], P(float.Parse(q[2], I), float.Parse(q[3], I)), float.Parse(q[4], I), i % 3 == 0 ? Pose.Point : i % 3 == 1 ? Pose.Idle : Pose.Think, i == 4 ? "cap" : i == 5 ? "strawhat" : null, say[i]); if (g) crowdG.Add(g); }); }
    }

    // ---------- signing up ----------
    string Prompt()
    {
        if (!Fest.Open(ev)) return Game.I.hour < ev.open ? "Inscrições a partir das 9h\n[E] Esperar até as 9h" : "A exposição acabou por hoje\nVolte no próximo sábado"; if (Busy) return "Os jurados estão passando"; if (Judged) return "Já julgaram o seu carro hoje\nVolte no próximo sábado"; if (Entered) return Mine() ? "[E] Chamar os jurados  (" + ShowTalk.Cats[(int)Story.V("show_cat")].name + ")" : "Traga o seu carro de volta para a vaga marcada";
        return Mine() ? "[E] Inscrever o carro" : "Inscrições abertas\nEstacione um carro ou moto seus na vaga marcada, na entrada da praça";
    }
    public void Use()
    {
        if (!Fest.Open(ev)) { if (Game.I.hour < ev.open) { Game.I.hour = ev.open + .02f; Game.I.fade = .8f; } return; } if (Busy || Judged) { Sfx.Play("error"); return; } var c = Mine(); if (!c) { Game.I.Say("Estacione primeiro na vaga marcada \"SUA VAGA\", logo depois do portal.", UI.Yellow); Sfx.Play("error"); return; } if (!Entered) Game.I.Open(new SignUp(this, c)); else Call();
    }
    public bool Enter(Car c, int cat)
    {
        if (!c || Entered || !Fest.Open(ev) || !Game.I.Pay(ShowTalk.Cats[cat].fee, "Exposição: " + ShowTalk.Cats[cat].name)) return false; if (c.driver) Game.I.player.Leave(); c.Place(Slot, SlotYaw); foreach (var w in c.GetComponentsInChildren<Rigidbody>()) if (!w.isKinematic) w.linearVelocity = Vector3.zero; Physics.SyncTransforms(); Story.Set("show_in", Day); Story.Set("show_cat", cat); Story.Add("show_n", 1); Sfx.Play("paper"); Game.I.fade = .5f; Game.I.Say("Inscrito: " + c.def.name + " em " + ShowTalk.Cats[cat].name + ". Dê o último retoque e chame os jurados no balcão.", UI.Green); StoryBus.Fire("show_enter:" + ShowTalk.Cats[cat].id, cat); return true;
    }
    class SignUp : IPanel
    {
        readonly ShowVenue v; readonly Car c; static int cat; readonly float t0 = Time.unscaledTime; public SignUp(ShowVenue sv, Car car) { v = sv; c = car; } public void OnClose() { }
        public void Draw()
        {
            var r = new Rect(410, 150 + (1 - UI.Pop(t0)) * 40, 1100, 780); UI.CreamPanel(r); if (UI.Close(r)) { Game.I.Close(); return; } UI.T(new Rect(r.x + 60, r.y + 40, 800, 56), "Ficha de inscrição", UI.PaperH, 40); UI.T(new Rect(r.x + 60, r.y + 98, 960, 34), c.def.name + " " + c.def.year + "  •  " + v.field.Count + " concorrentes na praça  •  vitórias: " + Story.V("show_wins").ToString("0"), UI.PaperS, 22); float y = r.y + 150;
            for (int i = 0; i < ShowTalk.Cats.Length; i++) { var k = ShowTalk.Cats[i]; var q = new Rect(r.x + 56, y, 970, 88); UI.Chip(q, i == cat ? new Color(1, .5f, .71f, .5f) : new Color(1, 1, 1, .55f), 8); UI.Icon(new Rect(q.x + 14, q.y + 16, 56, 56), k.icon, UI.Plum, 46); UI.T(new Rect(q.x + 88, q.y + 8, 500, 34), k.name, UI.PaperH, 26); GUI.Label(new Rect(q.x + 88, q.y + 42, 720, 46), k.look, UI.PaperS); UI.T(new Rect(q.xMax - 150, q.y, 136, 88), Game.Brl(k.fee), UI.PaperH, 22, TextAnchor.MiddleRight); if (UI.Hit(q)) cat = i; y += 96; }
            if (UI.Button(new Rect(r.x + 56, r.yMax - 116, 380, 64), "Inscrever em " + ShowTalk.Cats[cat].name, true, Game.I.money >= ShowTalk.Cats[cat].fee, "how_to_reg", 21)) { Game.I.Close(); v.Enter(c, cat); return; } UI.T(new Rect(r.x + 460, r.yMax - 116, 570, 64), "Primeiro lugar: " + Game.Brl(Prize(ShowTalk.Cats[cat].id, 1)) + " e taça. Um carro por sábado.", UI.PaperS, 20, TextAnchor.MiddleLeft);
        }
    }
    public static float Prize(string cat, int place) { float b = Mathf.Min(2200, 400 + 120 * Mathf.Floor(Level)) * (cat == "geral" ? 2 : 1); return Mathf.Round(b * (place == 1 ? 1 : place == 2 ? .5f : place == 3 ? .25f : 0) / 10) * 10; }

    // ---------- the round ----------
    public void Call() { if (Busy || !Entered || Judged || !Mine() || !peopled || judges.Count < 3) { if (!Busy && Entered && !peopled) Game.I.Say("Os jurados estão tomando café. Um minutinho.", UI.Yellow); return; } round = FestDirector.I.StartCoroutine(Round()); }
    static bool Skip { get { return Fast || Game.I.panel == null && In.GetKey(KeyCode.Return); } }
    IEnumerator W(float s) { for (float t = 0; t < s; t += Time.deltaTime * (Skip ? 12 : 1)) yield return null; }
    void React(float mark) { cheerV = Mathf.InverseLerp(4.5f, 9.5f, mark); foreach (var g in crowdG) if (g) { g.pose = mark > 8 ? Pose.Cheer : mark > 6.2f ? Pose.Clap : Pose.Think; if (mark > 7) g.Emote("Joy", 3); } if (mark > 8) Sfx.Play("win", .5f); }
    IEnumerator Go(Entry e)
    {
        int left = 3; for (int k = 0; k < 3; k++) { var j = judges[k].transform.parent; var to = Front(e.pos, e.yaw, e.len, k); var way = new List<Vector3>(); Vector3 a = j.position, c = new Vector3(-84, .165f, 262), d = to - a; d.y = 0; float u = Mathf.Clamp01(Vector3.Dot(c - a, d) / Mathf.Max(.01f, d.sqrMagnitude)); var near = a + d * u; near.y = c.y; if ((near - c).magnitude < 5.6f && d.magnitude > 4) { var o = near - c; if (o.sqrMagnitude < .1f) o = Vector3.Cross(Vector3.up, d); way.Add(c + o.normalized * (6 + k * .5f)); } way.Add(to); judges[k].pose = Pose.Idle; judges[k].lookAtPlayer = false; Walker.Go(j.gameObject, way, 1.9f + k * .06f, () => left--); }
        for (float t = 0; left > 0 && t < 22; t += Time.deltaTime) { if (Skip) break; yield return null; }
        for (int k = 0; k < 3; k++) { var j = judges[k].transform.parent; if (left > 0) { var w = j.GetComponent<Walker>(); if (w) w.Stop(); j.position = Front(e.pos, e.yaw, e.len, k); } j.rotation = Quaternion.Euler(0, e.yaw + 180, 0); judges[k].pose = k == 0 ? Pose.Think : k == 1 ? Pose.HandsBehind : Pose.Phone; }
    }
    void Say(int k, string line) { if (line != "") Game.I.Speak(Cast.Name(ShowTalk.Judges[k]), line, Girl.Portrait(Npc.ModelOf(ShowTalk.Judges[k]))); judges[k].Talk(2); }
    readonly List<GameObject> cards = new List<GameObject>();
    void Cards(float mark, int seed)
    {
        Down(); for (int k = 0; k < 3; k++) { float m = Mathf.Clamp(mark + (k - 1) * .25f * (seed % 2 == 0 ? 1 : -1), 0, 10); var n = Kit.Node(judges[k].transform.parent, new Vector3(0, 2.02f, .1f), "nota").transform; cards.Add(n.gameObject); Kit.Box(n, Vector3.zero, new Vector3(.4f, .3f, .015f), M("fffaf0", .2f), false); Kit.Box(n, new Vector3(0, -.24f, 0), new Vector3(.025f, .2f, .02f), M("a8703c"), false); foreach (int s in new[] { -1, 1 }) Kit.Text(n, new Vector3(0, 0, s * .012f), m >= 9.95f ? "10" : m.ToString("0.0").Replace('.', ','), .2f, Kit.Hex(k == 0 ? "3a1c04" : k == 1 ? "0a2a4a" : "560a34"), new Vector3(0, s < 0 ? 0 : 180, 0)); judges[k].pose = Pose.Wave; }
        Sfx.Play("card");
    }
    void Down() { foreach (var g in cards) if (g) UnityEngine.Object.Destroy(g); cards.Clear(); }
    IEnumerator Round()
    {
        Busy = true; int ci = (int)Story.V("show_cat"); var cat = ShowTalk.Cats[ci]; list.Clear(); int day = Day; foreach (var e in field.OrderByDescending(e => e.r.Of(cat.id)).Take(4 + Mathf.Min(2, (int)(Level / 3)))) { e.seen = false; e.mark = ShowSheet.Rival(e.r, cat.id, Level, day); list.Add(e); } list.Reverse(); var c = Mine(); var me = new Entry { id = "hana", name = "Hana", car = c.def.name, pos = Slot, yaw = SlotYaw, len = c.def.len, me = true }; list.Add(me);
        Game.I.Speak("Dona Cida", "Atenção, praça! Vamos julgar " + cat.name + ". Donos ao lado dos carros, por favor, e mão longe da buzina!", Girl.Portrait(Npc.ModelOf("cida"))); yield return W(2.5f); int n = 0;
        foreach (var e in list.ToList())
        {
            yield return Go(e); if (!e.me) { Npc o; owners.TryGetValue(e.id, out o); yield return W(.7f); Say(n % 3, ShowTalk.Other(day * 3 + n)); yield return W(2.6f); Cards(e.mark, n); e.seen = true; React(e.mark); if (o && o.girl) { o.girl.Emote(e.mark > 6.5f ? "Joy" : "Sorrow", 3); } yield return W(2.4f); Down(); n++; continue; }
            c = Mine(6); if (!c) { Say(0, "Cadê o carro? Estava aqui agorinha! Zero para o desaparecido."); e.mark = 0; e.seen = true; Last = null; yield return W(2.5f); continue; }
            float r = -1; if (cat.id == "som") { r = 0; rev = 0; revving = true; Say(1, "Agora é com você. Ligado e com gosto: acelera!"); for (float t = 0; t < 9 && rev < .8f; t += Time.deltaTime * (Fast ? 6 : 1)) { c = Mine(6); if (c && c.motor && c.motor.running) rev = Mathf.Max(rev, c.motor.rpm / c.motor.spec.redline); yield return null; } revving = false; r = rev; if (!c) { e.mark = 0; e.seen = true; continue; } }
            var s = Last = ShowSheet.Rate(c, cat.id, r); int g = 0, b = 0; for (int k = 0; k < 3; k++) { string t = k == 0 && s.good.Count > 0 || s.bad.Count <= b && s.good.Count > g ? ShowTalk.Praise(s.good[g++]) : b < s.bad.Count ? ShowTalk.Hint(s.bad[b].Key, s.bad[b++].Value) : ""; if (t == "") continue; yield return W(.5f); judges[k].pose = Pose.Talk; Say(k, t); yield return W(1.6f + t.Length * .04f); }
            e.mark = s.Of(cat.id); Cards(e.mark, 1); e.seen = true; React(e.mark); yield return W(3); Down();
        }
        list.Sort((a, b) => b.mark.CompareTo(a.mark)); int place = list.IndexOf(me) + 1; if (me.mark <= 0) place = list.Count; Finish(cat, place, me); foreach (var j in judges) if (j) { j.pose = Pose.Clap; } yield return W(1); if (place <= 3) { FestKit.Confetti(podium.position + Vector3.up * 2.4f, 90); var t = Kit.Node(podium, new Vector3(place == 1 ? 0 : place == 2 ? 1.15f : -1.15f, place == 1 ? .8f : place == 2 ? .55f : .38f, 0), "taca", new Vector3(0, 180, 0)); Cup(t.transform, cat.id, place, 2); }
        while (Game.I.panel != null && !Fast) yield return null; Game.I.Open(new Result(cat, place, list.ToList(), Last)); Back(); Busy = false; round = null;
    }
    void Back() { for (int k = 0; k < judges.Count; k++) if (judges[k]) { judges[k].lookAtPlayer = true; judges[k].pose = Pose.Idle; int i = k; var j = judges[k].transform.parent; Walker.Go(j.gameObject, new[] { P(-86 + i * 2, 277.6f) }, 1.5f, () => { if (j) j.rotation = Quaternion.Euler(0, 180, 0); }); } foreach (var g in crowdG) if (g) g.pose = Pose.Clap; }
    void Finish(ShowTalk.Cat cat, int place, Entry me)
    {
        Story.Set("show_done", Day); Story.Set("show_last", place); if (me.mark > Story.V("show_best_" + cat.id)) Story.Set("show_best_" + cat.id, me.mark); float money = Result.Paid = Prize(cat.id, place); if (place == 1) { Story.Add("show_wins", 1); Story.Set("show_won_" + cat.id); } else if (place <= 3) Story.Add("show_pod", 1); if (money > 0) Game.I.Earn(money, "Exposição: " + place + "º em " + cat.name); Game.I.rep = Mathf.Min(100, Game.I.rep + (place == 1 ? 4 : place <= 3 ? 2 : 1)); if (place <= 3 || Story.V("trn") < 1) ShowShelf.Give(cat.id, place <= 3 ? place : 4); Sfx.Play(place <= 3 ? "win" : "coin"); cheerV = place <= 3 ? 1 : .4f; StoryBus.Fire("show_end:" + cat.id, place);
    }
    public class Result : IPanel
    {
        readonly ShowTalk.Cat cat; readonly int place; readonly List<Entry> l; readonly ShowSheet s; readonly float t0 = Time.unscaledTime; public Result(ShowTalk.Cat c, int p, List<Entry> li, ShowSheet sh) { cat = c; place = p; l = li; s = sh; } public void OnClose() { }
        public void Draw()
        {
            float u = Time.unscaledTime - t0; var r = new Rect(360, 120 + (1 - UI.Pop(t0)) * 40, 1200, 830); UI.Panel(r); if (UI.Close(r)) { Game.I.Close(); return; } UI.T(new Rect(r.x + 40, r.y + 24, 900, 56), place + "º lugar em " + cat.name, UI.H1, 42, null, place == 1 ? UI.Yellow : UI.Cream); float m = paid; UI.T(new Rect(r.x + 42, r.y + 84, 900, 34), place <= 3 ? "Taça para a prateleira da oficina" + (m > 0 ? "  •  " + Game.Brl(m) : "") : "Obrigada por participar. Sábado que vem tem de novo.", UI.Label, 23);
            for (int i = 0; i < l.Count; i++) { var e = l[i]; var q = new Rect(r.x + 40, r.y + 140 + i * 62, 600, 54); float k = Mathf.Clamp01(u * 1.6f - i * .15f); UI.Chip(q, e.me ? new Color(1, .44f, .66f, .4f) : new Color(1, 1, 1, .08f), 8); UI.T(new Rect(q.x + 12, q.y, 50, 54), (i + 1) + "º", UI.Bold, 24, TextAnchor.MiddleLeft, i == 0 ? UI.Yellow : Color.white); UI.T(new Rect(q.x + 66, q.y + 3, 420, 28), e.name, UI.Bold, 21, TextAnchor.MiddleLeft); UI.T(new Rect(q.x + 66, q.y + 27, 420, 24), e.car, UI.Small, 17, TextAnchor.MiddleLeft); UI.Bar(new Rect(q.x + 350, q.y + 22, 160, 10), k * e.mark / 10, e.me ? UI.Pink : UI.Blue); UI.T(new Rect(q.xMax - 84, q.y, 72, 54), e.mark.ToString("0.0").Replace('.', ','), UI.Bold, 24, TextAnchor.MiddleRight); }
            float x = r.x + 680, y = r.y + 140; if (s != null) { UI.T(new Rect(x, y, 480, 34), "O que os jurados anotaram", UI.H3, 24); y += 42; foreach (var g in s.good.Take(2)) y = Note(x, y, "check_circle", UI.Green, ShowTalk.Praise(g)); foreach (var b in s.bad.Take(4)) y = Note(x, y, "build", UI.Yellow, ShowTalk.Hint(b.Key, b.Value)); if (s.bad.Count == 0) y = Note(x, y, "star", UI.Pink, "Nada a corrigir. Anote a data."); y += 8; string[] n = { "Originalidade", "Preparação", "Ronco", "Visual", "Conjunto" }; float[] v = { s.orig, s.prep, s.som, s.visual, s.geral }; for (int i = 0; i < 5 && y < r.yMax - 100; i++) { UI.T(new Rect(x, y, 160, 26), n[i], UI.Small, 18); UI.Bar(new Rect(x + 170, y + 9, 220, 10), v[i] / 10, n[i] == cat.name ? UI.Pink : UI.Blue); UI.T(new Rect(x + 400, y, 70, 26), v[i].ToString("0.0").Replace('.', ','), UI.Small, 18, TextAnchor.MiddleRight); y += 28; } }
            if (UI.Button(new Rect(r.center.x - 120, r.yMax - 84, 240, 58), "Até sábado!", true)) Game.I.Close();
        }
        readonly float paid = Paid; public static float Paid;
        static float Note(float x, float y, string ic, Color c, string t) { float h = UI.Height(t, UI.Small, 440); UI.Icon(new Rect(x, y, 30, 30), ic, c, 26); GUI.Label(new Rect(x + 40, y + 2, 440, h), t, UI.Small); return y + Mathf.Max(34, h + 10); }
    }
    /// The cards sit in the raised hand.
    void Hold() { for (int k = 0; k < cards.Count && k < judges.Count; k++) { if (!cards[k] || !judges[k]) continue; var a = judges[k].Bone("leftHand"); var b = judges[k].Bone("rightHand"); if (!a || !b) continue; var h = a.position.y > b.position.y ? a : b; cards[k].transform.position = h.position + Vector3.up * .4f + judges[k].transform.forward * .04f; } }
    public override void Tick(float dt) { if (cards.Count > 0) Hold(); if (cheer) { cheerV = Mathf.MoveTowards(cheerV, Busy ? .06f : 0, dt * .28f); float v = cheerV * .55f * Settings.SfxVol; if (v > .01f && !cheer.isPlaying && cheer.clip) cheer.Play(); else if (v <= .01f && cheer.isPlaying) cheer.Stop(); cheer.volume = v; } }
    public override void Gui()
    {
        if (!Busy) return; var r = new Rect(1500, 210, 390, 70 + list.Count * 44); UI.Soft(r); UI.T(new Rect(r.x + 20, r.y + 10, 350, 36), ShowTalk.Cats[(int)Story.V("show_cat")].name, UI.H3, 23); for (int i = 0; i < list.Count; i++) { var e = list[i]; UI.T(new Rect(r.x + 20, r.y + 50 + i * 44, 270, 40), e.name + "  <size=16>" + e.car + "</size>", UI.Bold, 19, TextAnchor.MiddleLeft, e.me ? UI.Pink : Color.white); UI.T(new Rect(r.xMax - 90, r.y + 50 + i * 44, 70, 40), e.seen ? e.mark.ToString("0.0").Replace('.', ',') : "...", UI.Bold, 21, TextAnchor.MiddleRight, e.seen ? UI.Yellow : Color.gray); }
        if (revving) { UI.Outline(new Rect(460, 300, 1000, 80), "ACELERA!", UI.H1, UI.Yellow, UI.Plum, 64, TextAnchor.MiddleCenter, 4); UI.Bar(new Rect(760, 390, 400, 16), rev / .8f, UI.Pink); UI.T(new Rect(560, 412, 800, 34), Mine(6) && Mine(6).motor && Mine(6).motor.running ? "Entre no carro e pise fundo, em ponto morto" : "Entre no carro e ligue o motor", UI.Label, 22, TextAnchor.MiddleCenter); } else UI.T(new Rect(r.x, r.yMax + 6, 390, 28), "segure [Enter] para acelerar a rodada", UI.Small, 17, TextAnchor.MiddleCenter);
    }
    public override void End() { if (round != null) FestDirector.I.StopCoroutine(round); round = null; Busy = false; Down(); }
}
