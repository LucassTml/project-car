using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// "Estrela Motors", the luxury car house on the square of the centre: glass on three sides, four turntables with modern cars and Helena's corner with vintage ones.
/// Every CarDef above 35.000 in PartDB is for sale; which ones stand here changes every day. Buying goes through Dealer.Buy.
public static class Showroom
{
    const float g = .14f, H = 5.6f; static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); } static GameObject Bx(Transform p, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool c = false) { return Buildings.Bx(p, x0, x1, y0, y1, z0, z1, m, c); }
    public static Transform N; public static readonly List<Stand> Stands = new List<Stand>();
    /// local x, z, start angle; the last two are the vintage corner
    static readonly Vector3[] spots = { new Vector3(-1.2f, 5.2f, 150), new Vector3(6.7f, 5.2f, 210), new Vector3(14.2f, 5.2f, 160), new Vector3(10.6f, 12.6f, 200), new Vector3(-13.6f, 5.2f, 200), new Vector3(-13.6f, 12.4f, 150) };

    public static float Price(CarDef d) { return Mathf.Clamp(d.price >= 60000 ? d.price : Mathf.Round((60000 + (d.price - 35000) * 1.6f) / 500) * 500, 60000, 900000); }
    static int Year(CarDef d) { int y; return d.year != null && d.year.Length >= 4 && int.TryParse(d.year.Substring(0, 4), out y) ? y : 1990; }
    public static bool Old(CarDef d) { return Year(d) < 1980; }
    public static List<CarDef> Range(bool old) { return PartDB.Cars.Where(d => d.price > 35000 && Old(d) == old).OrderBy(d => d.price).ToList(); }
    /// The car on place k (0..3 modern, 4..5 vintage) on a day. null = empty place.
    static CarDef Today(int k, int day) { bool old = k >= 4; var l = Range(old); int slots = old ? 2 : 4, i = old ? k - 4 : k; if (l.Count <= slots) return i < l.Count ? l[i] : null; int step = slots >= l.Count - 1 ? 1 : slots - 1; return l[(day * step + i) % l.Count]; }

    public static CarDef TodayOf(int k) { return Today(k, Game.I.day); }
    public static void Plan()
    {
        var a = Region.New("concessionaria", -108, 214, 22, 230); Stands.Clear();
        a.Do(() => Shell(a)); Inside(a); a.Do(() => Vintage(a)); a.Do(() => Outside(a));
        a.Do(() => { var mind = a.dyn.gameObject.AddComponent<ShowroomMind>(); for (int k = 0; k < spots.Length; k++) { var s = Kit.Node(a.dyn, N.TransformPoint(new Vector3(spots[k].x, g + .16f, spots[k].y)), "praticavel" + k, new Vector3(0, N.eulerAngles.y + spots[k].z, 0)).AddComponent<Stand>(); s.k = k; Stands.Add(s); } mind.day = -1; });
        a.Do(() => { Npc.Place("valentina", a.dyn, N.TransformPoint(new Vector3(3.1f, g, 9.6f)), N.eulerAngles.y + 166, Pose.Idle); Npc.Place("helena", a.dyn, N.TransformPoint(new Vector3(-9.4f, g, 9.2f)), N.eulerAngles.y + 200, Pose.Idle); });
        SelfTest.Do["at_loja"] = () => Game.I.player.Teleport(new Vector3(-110, .3f, 229), 180); SelfTest.Do["loja_buy"] = () => Game.I.Open(new BuyPanel(Stands.First(s => s.def != null)));
        SelfTest.Do["loja_check"] = Check;
    }
    static void Shell(Region.Area a)
    {
        var n = N = Buildings.At(a.st, -108, 222.8f, 180, "EstrelaMotors"); var white = Kit.Pbr("painted_plaster_wall", 3.3f, Kit.Hex("fbf6ee") * 1.6f, 1, .5f, 0); var dark = M("23212b", .45f, .2f); var gold = M("d9b25a", .75f, .85f); var glass = Kit.Glass(new Color(.55f, .66f, .72f, .16f));
        Bx(n, -18.4f, 18.4f, -.2f, g - .02f, -.35f, 18.2f, M("cfcac2", .3f), true); Bx(n, -8.5f, 17.9f, g - .02f, g, .1f, 17.9f, Kit.Pbr("marble_01", 3.4f, Kit.Hex("fbf7f2") * 1.35f, 1.8f, .3f, .3f)); Bx(n, -17.9f, -8.5f, g - .02f, g, .1f, 17.9f, Kit.Pbr("herringbone_parquet", 1.8f, Kit.Hex("e8c49a"), 1.4f)); Bx(n, -8.55f, -8.45f, g, g + .006f, .1f, 17.9f, gold);
        // back and rear side walls, roof, thin columns
        Bx(n, -18, 18, g, H, 17.7f, 18, white, true); foreach (int s in new[] { -1, 1 }) Bx(n, s * 18 - (s > 0 ? .3f : 0), s * 18 + (s > 0 ? 0 : .3f), g, H, 11, 17.7f, white, true); Bx(n, -19, 19, H, H + .35f, -1.6f, 18.6f, white, true); Bx(n, -19.05f, 19.05f, H + .08f, H + .2f, -1.65f, 18.65f, gold); Bx(n, -17.9f, 17.9f, H - .06f, H, .1f, 17.7f, M("fbf9f5", .3f));
        // glass front and sides in steel frames, sliding doors in the middle (local x 1.2..4.2)
        Action<float, float, float, float> Pane = (x0, x1, z0, z1) => Bx(n, x0, x1, g, H, z0, z1, glass, true); float[] xs = { -18, -14.2f, -10.4f, -6.6f, -2.7f, 1.2f, 4.2f, 7.65f, 11.1f, 14.55f, 18 }; for (int i = 0; i < xs.Length; i++) { if (i > 0 && i != 6) Pane(xs[i - 1] + .04f, xs[i] - .04f, .06f, .08f); Bx(n, xs[i] - .045f, xs[i] + .045f, g, H, 0, .16f, dark, true); } Bx(n, 1.24f, 4.16f, 3.1f, H, .062f, .078f, glass, true); /* only above the doors: a full pane here blocked the way in */ foreach (float y in new[] { g, 3.02f, H - .1f }) { if (y > 1) Bx(n, -18, 18, y, y + .08f, .01f, .15f, dark); else { Bx(n, -18, 1.2f, y, y + .08f, .01f, .15f, dark); Bx(n, 4.2f, 18, y, y + .08f, .01f, .15f, dark); } }
        foreach (int s in new[] { -1, 1 }) { float x = s * 17.93f; for (int i = 0; i < 3; i++) { Bx(n, x - .01f, x + .01f, g, H, .14f + i * 3.6f, 3.7f + i * 3.6f, glass, true); Bx(n, x - .06f, x + .06f, g, H, 3.7f + i * 3.6f - .04f, 3.7f + i * 3.6f + .04f, dark); } Bx(n, x - .05f, x + .05f, 3.02f, 3.1f, .1f, 11, dark); }
        // the sign on the edge of the roof
        Bx(n, -9, 9, H + .35f, H + 1.75f, -1.45f, -1.25f, dark); Bx(n, -9.1f, 9.1f, H + .33f, H + .4f, -1.5f, -1.2f, gold); Bx(n, -9.1f, 9.1f, H + 1.72f, H + 1.79f, -1.5f, -1.2f, gold); Kit.Text(n, new Vector3(0, H + 1.24f, -1.48f), "★  ESTRELA MOTORS  ★", .66f, Kit.Hex("ffe9b8")); Kit.Text(n, new Vector3(0, H + .63f, -1.48f), "automóveis que mudam a sua vida (e o seu extrato)", .23f, Kit.Hex("f4d9e6"));
    }
    static void Inside(Region.Area a)
    {
        var gold = M("d9b25a", .75f, .85f); var dark = M("2b2833", .5f, .1f); var ring = Kit.Glow(Kit.Hex("fff4e0"), 1.7f);
        // light rings under the ceiling and lamps for the evening
        a.Do(() => { var n = N; foreach (var s in spots) { Kit.Torus(n, new Vector3(s.x, H - .5f, s.y), 1.7f, .035f, ring); foreach (int q in new[] { 0, 1, 2 }) { float w = q * 2.094f; Bx(n, s.x + Mathf.Cos(w) * 1.7f - .006f, s.x + Mathf.Cos(w) * 1.7f + .006f, H - .5f, H - .05f, s.y + Mathf.Sin(w) * 1.7f - .006f, s.y + Mathf.Sin(w) * 1.7f + .006f, dark); } } foreach (var q in new[] { new Vector3(-13, 4.4f, 9), new Vector3(1, 4.4f, 6), new Vector3(11, 4.4f, 5.5f), new Vector3(9, 4.4f, 13) }) Region.Lamp(a, n.TransformPoint(q), q.x < -5 ? "ffd9a0" : "fff2e2", 12, 1.9f); });
        // dark feature wall with a glowing star, desk, lounge
        a.Do(() => { var n = N; Bx(n, -6, 17.6f, g, H - .06f, 17.55f, 17.69f, Kit.Pbr("wooden_planks", 2.2f, Kit.Hex("4a4252") * .9f, 1.1f, .8f, .3f)); for (float x = -5.4f; x < 17.5f; x += 1.15f) Bx(n, x - .02f, x + .02f, g, H - .06f, 17.52f, 17.56f, gold); Kit.Text(n, new Vector3(3.4f, 3.7f, 17.48f), "★", 1.8f, Kit.Hex("ffe2a0")); Kit.Text(n, new Vector3(3.4f, 2.55f, 17.48f), "sonhe. pechinche. acelere.", .3f, Kit.Hex("fff0e0")); });
        a.Do(() => { var n = N; Bx(n, 1.6f, 5.2f, g, 1.02f, 13.6f, 14.3f, dark, true); Bx(n, 1.5f, 5.3f, 1.02f, 1.07f, 13.5f, 14.4f, Kit.Pbr("marble_01", 1.2f, null, 1.6f)); Bx(n, 1.6f, 5.2f, .3f, .34f, 13.57f, 13.6f, Kit.Glow(Kit.Hex("ffc9dd"), 1.5f)); Deco.Put("pc", n, new Vector3(4.5f, 1.07f, 14.0f), 180, .8f); Deco.Prop("potted_plant_04", n, 2.0f, 1.07f, 13.95f, 0, 1.1f); Deco.Prop("clipboard", n, 3.2f, 1.075f, 13.85f, 170); });
        a.Do(() => { var n = N; Deco.Prop("sofa_02", n, new Vector3(-3.6f, g, 14.6f), 200, 1, true); Deco.Prop("mid_century_lounge_chair", n, new Vector3(-1.0f, g, 14.9f), 160, 1, true); Deco.Prop("coffee_table_round_01", n, new Vector3(-2.6f, g, 12.9f), 0, .8f, true); Deco.Prop("tea_set_01", n, -2.6f, g + .42f, 12.9f, 40, .55f); foreach (var q in new[] { new Vector2(16.9f, 16.7f), new Vector2(-6.2f, 16.6f), new Vector2(16.9f, .9f), new Vector2(-7.6f, .9f) }) Deco.Prop("potted_plant_01", n, q.x, g, q.y, q.x * 40, 1.3f); });
        a.Do(() => { var n = N; Fit.Poster(n, "art_rainha", new Vector3(15.2f, 2.5f, 17.5f), 1.7f, 0, "d9b25a"); });
        // free coffee of the rich
        a.Do(() => { var n = N; var cf = Kit.Node(a.dyn, n.TransformPoint(new Vector3(5.9f, g, 17.0f)), "cafezinho", new Vector3(0, n.eulerAngles.y, 0)); Kit.Box(cf.transform, new Vector3(0, .42f, 0), new Vector3(.7f, .84f, .5f), dark); Deco.Put("coffee", cf.transform, new Vector3(0, .84f, 0), 0, 1); float last = -99; Simple.On(cf, () => "[E] Café espresso (cortesia)", p => { float t = Game.I.day * 24 + Game.I.hour; if (t - last < 3 && t >= last) { Game.I.Speak("Valentina", "Mais um? Assim o café sai mais caro que o carro."); return; } last = t; Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 12); Sfx.Play("eat", .5f); Game.I.Say("Café de grão que passou por três países e um gato. Cortesia da casa.", Kit.Hex("ffe08a")); }, 2.4f); });
        // sliding doors
        a.Do(() => { var n = N; var dr = a.dyn.gameObject.AddComponent<SlideDoor>(); foreach (int s in new[] { -1, 1 }) { var w = Kit.Node(a.dyn, n.TransformPoint(new Vector3(2.7f + s * .74f, g, -.03f)), "porta", new Vector3(0, n.eulerAngles.y, 0)); Kit.Box(w.transform, new Vector3(0, 1.45f, 0), new Vector3(1.46f, 2.86f, .025f), Kit.Glass(new Color(.55f, .66f, .72f, .22f))); foreach (float q in new[] { -.71f, .71f }) Kit.Box(w.transform, new Vector3(q, 1.45f, 0), new Vector3(.05f, 2.86f, .05f), dark, false); Kit.Box(w.transform, new Vector3(-s * .6f, 1.2f, -.05f), new Vector3(.03f, .7f, .03f), gold, false); dr.Add(w.transform, n.TransformDirection(Vector3.right) * s * 1.36f); } dr.at = n.TransformPoint(new Vector3(2.7f, g, 0)); });
    }
    static void Vintage(Region.Area a)
    {
        var n = N; var gold = M("d9b25a", .75f, .85f); Bx(n, -17.7f, -8.6f, g, H - .06f, 17.6f, 17.69f, Kit.Pbr("painted_brick", 2.2f, Kit.Hex("d08a6a") * 1.2f, .8f, 1.2f, .4f)); Bx(n, -17.69f, -17.6f, g, H - .06f, 11.05f, 17.6f, Kit.Pbr("painted_brick", 2.2f, Kit.Hex("d08a6a") * 1.2f, .8f, 1.2f, .4f)); Bx(n, -8.7f, -8.4f, g, 3.0f, 12.2f, 17.6f, Kit.Pbr("wooden_planks", 1.6f, Kit.Hex("8a5a3c"), 1), true);
        Kit.Text(n, new Vector3(-13.2f, 4.5f, 17.52f), "Coleção Helena", .55f, Kit.Hex("ffe9c8")); Kit.Text(n, new Vector3(-13.2f, 3.95f, 17.52f), "clássicos com alma, restaurados à mão", .22f, Kit.Hex("ffd9b0")); foreach (float x in new[] { -16, -14.6f, -11.6f, -10.2f }) { int k = (int)(-x) % 3; Kit.Box(n, new Vector3(x, 2.5f, 17.55f), new Vector3(1.12f, .92f, .04f), M("5a3a22", .4f), false); Deco.Pic("w_signs/foto" + k, n, new Vector3(x, 2.5f, 17.52f), 1, .8f); }
        Deco.Prop("wooden_bookshelf_worn", n, new Vector3(-9.2f, g, 15.6f), 90, 1, true); Deco.Prop("Sofa_01", n, new Vector3(-13.2f, g, 16.8f), 0, .95f, true); Deco.Prop("side_table_01", n, new Vector3(-11.6f, g, 16.9f), 0, .9f, true); Deco.Prop("vintage_flashlight", n, -11.6f, g + .5f, 16.9f, 40); Deco.Prop("potted_plant_02", n, -17, g, 16.9f, 0, 1.2f); Deco.Prop("modified_thermos", n, -11.45f, g + .5f, 16.75f);
        // velvet rope between brass posts
        var rope = M("8c1f3a", .3f); Vector3[] ps = { new Vector3(-8.9f, 0, 1.2f), new Vector3(-8.9f, 0, 3.6f), new Vector3(-8.9f, 0, 6) }; for (int i = 0; i < ps.Length; i++) { Kit.Cyl(n, ps[i] + Vector3.up * (g + .48f), .025f, .96f, gold, null, true, 10); Kit.Cyl(n, ps[i] + Vector3.up * (g + .02f), .15f, .035f, gold, null, false, 18); Kit.Ball(n, ps[i] + Vector3.up * (g + .99f), Vector3.one * .08f, gold); if (i > 0) { var q = new Vector3[8]; for (int k = 0; k < 8; k++) { float t = k / 7f; q[k] = Vector3.Lerp(ps[i - 1], ps[i], t) + Vector3.up * (g + .88f - .26f * 4 * t * (1 - t)); } Kit.Pipe(n, q, .024f, rope, 8); } }
        // gramophone corner
        var rd = Kit.Node(a.dyn, n.TransformPoint(new Vector3(-16.9f, g, 14.6f)), "vitrola", new Vector3(0, n.eulerAngles.y - 90, 0)); Kit.Box(rd.transform, new Vector3(0, .4f, 0), new Vector3(.62f, .8f, .5f), M("6b3f22", .5f)); Kit.Cyl(rd.transform, new Vector3(0, .83f, 0), .2f, .03f, M("17171a", .7f), null, false, 24); Kit.Pipe(rd.transform, new[] { new Vector3(.2f, .82f, .15f), new Vector3(.2f, 1.2f, .18f), new Vector3(.1f, 1.38f, .05f) }, .02f, gold, 8); Kit.MeshObj(rd.transform, Kit.Lathe("corneta", new[] { new Vector2(.02f, 0), new Vector2(.05f, .12f), new Vector2(.12f, .26f), new Vector2(.27f, .36f), new Vector2(.265f, .365f), new Vector2(.11f, .275f), new Vector2(.01f, .02f) }, 20, true), gold, new Vector3(.1f, 1.38f, .05f), new Vector3(-55, 0, 0)); AudioSource au = null; Simple.On(rd, () => au && au.isPlaying ? "[E] Parar a vitrola" : "[E] Tocar a vitrola da Helena", p => { if (!au) au = Sfx.Loop("bossa", rd.transform, Vector3.up, .3f, 18); else if (au.isPlaying) au.Pause(); else au.Play(); Sfx.Play("click"); }, 2.6f);
    }
    static void Outside(Region.Area a)
    {
        var n = N; var st = a.st; var gold = M("d9b25a", .75f, .85f); foreach (float x in new[] { -16f, -11.5f, -6.4f, 8.6f, 12.4f, 16.2f }) { Bx(n, x - 1.4f, x + 1.4f, g - .02f, .5f, -1.05f, -.45f, M("efebe4", .3f), true); for (int i = 0; i < 4; i++) Deco.Put(i % 2 == 0 ? "bush" : "bush_flor", n, new Vector3(x - 1.05f + i * .7f, .46f, -.75f), i * 70, .62f); } Bx(n, 1, 4.4f, g - .02f, g + .012f, -1.7f, -.05f, Kit.Pbr("curly_teddy_natural", .8f, Kit.Hex("a8243f"), .2f, 1.4f, 0)); foreach (float x in new[] { .7f, 4.7f }) { Kit.Cone(n, new Vector3(x, .5f, -1.2f), .24f, .32f, .8f, gold, null, 20); Deco.Put("bush", n, new Vector3(x, .85f, -1.2f), 0, .8f); }
        foreach (float x in new[] { -19.6f, 19.6f }) for (float z = 2; z < 18; z += 5) Town.Tree(st, n.TransformPoint(new Vector3(x + (x > 0 ? 1.4f : -1.4f), 0, z)), z < 5 ? 2 : 1, .8f);
    }
    static void Check()
    {
        Action<string, bool, string> Ok = (w, ok, i) => { if (ok) Debug.Log("[world] PASS " + w + " " + i); else Debug.LogError("[world] FAIL " + w + " " + i); }; var seen = new HashSet<string>(); for (int d = 1; d < 40; d++) for (int k = 0; k < 6; k++) { var c = Today(k, d); if (c != null) seen.Add(c.id); }
        var all = Range(true).Concat(Range(false)).ToList(); Ok("every car above 35.000 is shown", all.All(c => seen.Contains(c.id)), string.Join(", ", all.Select(c => c.id + " " + Price(c)))); for (int d = 1; d < 20; d++) for (int k = 0; k < 6; k++) for (int j = 0; j < k; j++) if (Today(k, d) != null && Today(k, d) == Today(j, d)) Ok("no car twice on day " + d, false, Today(k, d).id);
        float m0 = Game.I.money; Game.I.money = 2000000; var s = Stands.First(x => x.def != null); int o = Dealer.Orders.Count; var pn = new BuyPanel(s); pn.Order(); Ok("buying", Dealer.Orders.Count == o + 1 && Mathf.Abs(2000000 - Game.I.money - pn.Total) < 1, s.def.id + " " + pn.Total); int cars = Car.All.Count(c => c && c.owned), dd = Dealer.Orders.Last().day; while (Game.I.day < dd) { Game.I.hour = 23; Game.I.Sleep(); } Ok("delivery to the garage", Car.All.Count(c => c && c.owned) == cars + 1 && Buildings.Parked().Count > 0, "in the garage: " + Buildings.Parked().Count + " day " + Game.I.day); Game.I.money = m0;
    }
}

/// One turntable with today's car. The car turns slowly and wears the colour chosen in the panel.
public class Stand : MonoBehaviour
{
    public int k, shownDay = -1; public CarDef def; public Color color; Transform table, car; Material paint; TextMesh title, price; static readonly string[] nice = { "c8102e", "f4f4f0", "16161a", "1f4fa8", "e8b321", "2f7a4f", "8a8f98", "f07818" };
    void Awake()
    {
        table = Kit.Node(transform, Vector3.zero, "mesa").transform; var plate = Kit.Cyl(table, new Vector3(0, -.07f, 0), 2.65f, .12f, Kit.Mat(Kit.Hex("f2eee8"), .75f), null, false, 48); Kit.Torus(table, new Vector3(0, -.075f, 0), 2.66f, .025f, Kit.Glow(Kit.Hex("ffd9a0"), 1.4f)); plate.name = "prato"; var c = gameObject.AddComponent<CapsuleCollider>(); c.direction = 1; c.radius = .01f; c.height = .02f; c.isTrigger = true; Deco.Col(transform, new Vector3(0, -.09f, 0), new Vector3(3.6f, .14f, 3.6f));
        // the little desk with name and price, always facing the entrance side
        var n = Kit.Node(transform.parent, transform.position + Showroom.N.TransformDirection(new Vector3(2.15f, -.16f, -2.35f)), "placa", new Vector3(0, Showroom.N.eulerAngles.y - 14, 0)).transform; Kit.Cyl(n, new Vector3(0, .5f, .05f), .02f, 1, Kit.Mat(Kit.Hex("d9b25a"), .75f, .85f), null, false, 10); Kit.Cyl(n, new Vector3(0, .015f, .05f), .16f, .03f, Kit.Mat(Kit.Hex("d9b25a"), .75f, .85f), null, false, 20); var b = Kit.Box(n, new Vector3(0, 1.06f, 0), new Vector3(.66f, .4f, .025f), Kit.Mat(Kit.Hex("23212b"), .5f), true, new Vector3(32, 0, 0)).transform; var f = Kit.Node(n, new Vector3(0, 1.06f, 0), "t", new Vector3(32, 0, 0)).transform; title = Kit.Text(f, new Vector3(0, .07f, -.02f), "", .07f, Kit.Hex("fff0dc")); price = Kit.Text(f, new Vector3(0, -.07f, -.02f), "", .085f, Kit.Hex("ffd878")); Simple.On(b.gameObject, Prompt, Use, 3); }
    public string Prompt() { return def == null ? null : def.name + "  •  " + def.year + "  •  " + Game.Brl(Showroom.Price(def)) + "\n" + def.blurb + "\n[E] Conhecer e comprar"; }
    void Use(Player p) { if (def != null) Game.I.Open(new BuyPanel(this)); }
    public void Show(CarDef d, int day)
    {
        if (car) Destroy(car.gameObject); car = null; def = d; title.transform.parent.parent.gameObject.SetActive(d != null); if (d == null) return; title.text = d.name.Length > 21 ? d.name.Substring(0, 20) + "…" : d.name; price.text = "R$ " + Showroom.Price(d).ToString("N0", new System.Globalization.CultureInfo("pt-BR")); int h = (d.id.Length * 7 + day * 3 + k) % nice.Length; string hex = k >= 4 || day % 2 == 0 ? ColorUtility.ToHtmlStringRGB(d.color) : nice[h];
        car = Kit.Node(table, Vector3.zero, "carro").transform; Bits.ParkedCar(car, d.id, hex, transform.position, transform.eulerAngles.y, 0, 0).SetParent(car, true); foreach (Transform t in car) { t.localPosition = new Vector3(0, -.008f, 0); t.localRotation = Quaternion.identity; } Town.Merge(car, 0); paint = null; foreach (var r in car.GetComponentsInChildren<MeshRenderer>()) if (r.enabled && r.sharedMaterial && r.sharedMaterial.shader.name.EndsWith("Paint")) paint = r.sharedMaterial; color = Kit.Hex(hex); Simple.On(car.gameObject, Prompt, Use, 3.6f);
    }
    public void Paint(Color c) { color = c; if (paint) paint.color = c; }
    void Update() { table.Rotate(0, 6 * Time.deltaTime, 0, Space.Self); }
}

/// Changes the cars at night and pauses the turntables when nobody is near.
public class ShowroomMind : MonoBehaviour
{
    public int day = -1; float t; bool near = true;
    void Update()
    {
        t -= Time.deltaTime; if (t > 0 || !Game.I || !Game.I.player) return; t = .3f; float d = (Game.I.player.transform.position - Showroom.N.position).magnitude; bool n = d < 70; if (n != near) { near = n; foreach (var s in Showroom.Stands) if (s) s.enabled = n; } if (day == Game.I.day || Game.I.panel is BuyPanel) return; if (d > 200 && day >= 0) return; // one car per tick so that nothing stutters
        foreach (var s in Showroom.Stands) { if (s && s.shownDay != Game.I.day) { s.shownDay = Game.I.day; var c = Showroom.TodayOf(s.k); if (c != s.def || s.def == null) s.Show(c, Game.I.day); t = .05f; return; } } day = Game.I.day;
    }
}

/// Glass doors that slide away when the player comes close.
public class SlideDoor : MonoBehaviour
{
    readonly List<Transform> leaf = new List<Transform>(); readonly List<Vector3> home = new List<Vector3>(), way = new List<Vector3>(); public Vector3 at; float k, told;
    public void Add(Transform t, Vector3 w) { leaf.Add(t); home.Add(t.position); way.Add(w); }
    void Update() { if (!Game.I || !Game.I.player) return; float d = (Game.I.player.transform.position - at).sqrMagnitude; if (d > 900) return; bool open = Creative.On || ShopHours.Open("Estrela Motors") || Showroom.N.InverseTransformPoint(Game.I.player.transform.position).z > .1f; float to = d < 13 && open ? 1 : 0; if (d < 13 && !open) { if (Time.time > told) { told = Time.time + 20; Game.I.Say("Estrela Motors: aberta das 9h às 19h. Dá para olhar pela vitrine.", UI.Yellow); } } if (to == k) return; if (k == 0 || k == 1) Sfx.At("switch", at, .3f); k = Mathf.MoveTowards(k, to, Time.deltaTime * 1.8f); float s = k * k * (3 - 2 * k); for (int i = 0; i < leaf.Count; i++) leaf[i].position = home[i] + way[i] * s; }
}

/// The small elegant contract: colour, delivery, price. The car on the turntable shows the colour at once.
public class BuyPanel : IPanel
{
    readonly Stand s; readonly CarDef d; readonly Color c0; readonly float t0 = Time.unscaledTime; int col = -1, days = 5; bool sure, done; static readonly string[] cols = { "c8102e", "f07818", "e8b321", "2f7a4f", "1f4fa8", "7fc6d6", "7a4fc0", "ff8fbe", "f4f4f0", "8a8f98", "3a3f4a", "121216" };
    public BuyPanel(Stand st) { s = st; d = st.def; c0 = st.color; }
    float Extra { get { return days == 2 ? Mathf.Round(Showroom.Price(d) * .015f / 100) * 100 : days == 3 ? Mathf.Round(Showroom.Price(d) * .007f / 100) * 100 : 0; } }
    public float Total { get { return Showroom.Price(d) + Extra; } }
    public void OnClose() { if (!done) s.Paint(c0); }
    public void Order() { if (!Dealer.Buy(d, s.color, Total, days)) return; done = true; Sfx.Play("cash"); bool old = Showroom.Old(d); string who = old ? "helena" : "valentina"; Game.I.Speak(old ? "Helena" : "Valentina", old ? "Cuide bem dele. Carros assim não se compram, se adotam." : "Parabéns, querida! Já mandei encerar duas vezes. Uma pelo brilho, outra pela emoção.", Resources.Load<GameObject>("Girls/" + who) ? Girl.Portrait(who) : null); if (Game.I.panel == (IPanel)this) Game.I.Close(); }
    public void Draw()
    {
        float k = UI.Pop(t0); var o = GUI.color; GUI.color = new Color(1, 1, 1, k); var p = new Rect(1240 + (1 - k) * 60, 130, 600, 820); UI.CreamPanel(p); float x = p.x + 44, w = p.width - 88, y = p.y + 34; var e = PartDB.Engines[d.engine]; var ink = Kit.Hex("8a6a5a");
        UI.T(new Rect(x, y, w - 60, 30), Showroom.Old(d) ? "COLEÇÃO HELENA" : "ESTRELA MOTORS", UI.PaperS, 17, TextAnchor.MiddleLeft, Kit.Hex("b98a3a")); y += 30; float nh = UI.Height(d.name, UI.PaperH, w - 40); UI.T(new Rect(x, y, w - 40, Mathf.Max(48, nh)), d.name, UI.PaperH, d.name.Length > 20 ? 31 : 38); y += d.name.Length > 24 ? 84 : 54;
        UI.T(new Rect(x, y, w, 28), d.year + "   •   " + Mathf.RoundToInt(e.hp) + " cv   •   " + (d.drive == "RWD" ? "tração traseira" : d.drive == "FWD" ? "tração dianteira" : "tração integral") + "   •   " + d.mass.ToString("F0") + " kg", UI.PaperS, 18, TextAnchor.MiddleLeft, ink); y += 40; float bh = UI.Height(d.blurb, UI.Paper, w); UI.T(new Rect(x, y, w, bh + 12), d.blurb, UI.Paper, 21); y += Mathf.Max(56, bh + 18);
        UI.T(new Rect(x, y, w, 28), "Cor", UI.Paper, 21); y += 34; for (int i = 0; i < cols.Length; i++) { var r = new Rect(x + i % 6 * 84, y + i / 6 * 62, 70, 50); bool on = i == col; if (on) UI.Chip(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), UI.Pink, 20); UI.Chip(r, Kit.Hex(cols[i]), 16); if (UI.Hit(r)) { col = i; s.Paint(Kit.Hex(cols[i])); sure = false; } } y += 136;
        UI.T(new Rect(x, y, w, 28), "Entrega na garagem da sua casa", UI.Paper, 21); y += 34; int[] dd = { 5, 3, 2 }; string[] dn = { "5 dias\ngrátis", "3 dias\nexpressa", "2 dias\nde guincho VIP" }; for (int i = 0; i < 3; i++) { var r = new Rect(x + i * 172, y, 162, 66); if (UI.Button(r, dn[i], days == dd[i], true, null, 17)) { days = dd[i]; sure = false; } } y += 84;
        int free = Mathf.Max(0, 8 - Buildings.Parked().Count - Dealer.Orders.Count); UI.T(new Rect(x, y, w, 26), free > 0 ? "Vagas livres na garagem: " + free : "Garagem lotada: ele vai esperar na calçada de casa.", UI.PaperS, 17, TextAnchor.MiddleLeft, ink); y += 34;
        UI.T(new Rect(x, y, w, 52), Game.Brl(Total), UI.PaperH, 42, TextAnchor.MiddleLeft, Kit.Hex("b0306a")); y += 54; bool can = Creative.On || Game.I.money >= Total; UI.T(new Rect(x, y, w, 26), can ? "Seu saldo: " + Game.Brl(Game.I.money) : "Faltam " + Game.Brl(Total - Game.I.money) + ". Sonho também se paga aos poucos.", UI.PaperS, 17, TextAnchor.MiddleLeft, ink);
        if (UI.Button(new Rect(x, p.yMax - 96, w, 62), !can ? "Ainda não dá" : sure ? "Assinar e pagar" : "Comprar", true, can, can ? "directions_car" : "lock")) { if (!sure) sure = true; else Order(); } if (UI.Close(p)) Game.I.Close(); GUI.color = o;
    }
}
