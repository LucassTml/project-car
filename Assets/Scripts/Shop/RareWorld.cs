using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Piles to turn over (junkyard, barn, an old shed in the Serra, the fishermen's hut), the weekend antiques table and the sealed lots of the auction yard.
public class RareWorld : MonoBehaviour
{
    class Pile { public string place, what; public int i, n; public Transform t; public float p; } static readonly List<Pile> piles = new List<Pile>(); static GameObject table; float t;
    static readonly string[] Nothing = { "Só ferrugem e uma aranha que não gostou da visita.", "Uma calota, meio jornal de 1994 e nada.", "Parafuso, parafuso, parafuso. Nenhum do mesmo tamanho.", "Uma foto três por quatro de um senhor de bigode. Volta para o lugar.", "Nada. Mas agora a sua mão está preta até o cotovelo.", "Um pé de sapato. Só um.", "Mangueira ressecada, tampa de tanque, saudade." };
    static Vector3 G(float x, float z, float up = 0) { return new Vector3(x, Land.Y(x, z) + up, z); }
    static Vector3 J(float x, float z) { return new Vector3(Layout.Junkyard.x - x, .03f, Layout.Junkyard.z - z); }

    public static void Build(Transform root)
    {
        piles.Clear(); new GameObject("RareWorld").AddComponent<RareWorld>(); Rare.Init(); Services.Add("helena", "Mostrar uma peça rara", () => Game.I.Open(new CollectorPanel()));
    }
    static readonly Dictionary<string, Vector3> fronts = new Dictionary<string, Vector3>(); public static Vector3 Front(string place) { return fronts[place]; }
    static bool built;
    /// The land has to be there first, so the places are made on the first frame of the game.
    static void Make()
    {
        var root = Kit.Node(null, Vector3.zero, "raridades").transform; System.Action<string, string, Vector3[], string> P = (place, what, at, look) => { for (int i = 0; i < at.Length; i++) Add(root, place, what, at[i], i, at.Length, look); };
        P("patio", "o monte de tralha", new[] { J(6.2f, 7.6f), J(-3.2f, 12.5f), J(4.6f, 20.5f) }, "junk"); P("celeiro", "o canto do celeiro", new[] { G(-214.8f, 210.2f), G(-218.2f, 209.4f) }, "hay");
        var serra = Roads.Get("serra"); if (serra != null) { float s = Flat(serra); var a = serra.Beside(s, serra.half + 11); a.y = Land.Y(a.x, a.z); var d = serra.At(s, out _) - a; d.y = 0; var sh = Shed(root, a, Quaternion.LookRotation(d).eulerAngles.y, "8a6a4a"); P("paiol", "a tralha do paiol", new[] { sh.TransformPoint(new Vector3(-1, .02f, -.6f)), sh.TransformPoint(new Vector3(1, .02f, -.7f)) }, "junk"); fronts["paiol"] = sh.forward; }
        { var a = G(-376, -283); var sh = Shed(root, a, 0, "5f8a96"); P("rancho", "as caixas do rancho", new[] { sh.TransformPoint(new Vector3(-1, .02f, -.6f)), sh.TransformPoint(new Vector3(1, .02f, -.7f)) }, "fish"); fronts["rancho"] = sh.forward; }
        // antiques at the weekend, beside the market stall
        table = Kit.Node(root, new Vector3(-88.4f, .12f, 10.6f), "antiguidades"); var tb = table.transform; var cloth = Kit.Pbr("curly_teddy_natural", .7f, Kit.Hex("7a2f3f"), .2f, 1, 0); Kit.Box(tb, new Vector3(0, .74f, 0), new Vector3(2, .05f, .8f), cloth); foreach (float x in new[] { -.92f, .92f }) foreach (float z in new[] { -.34f, .34f }) Kit.Box(tb, new Vector3(x, .36f, z), new Vector3(.05f, .72f, .05f), Kit.Mat(Kit.Hex("5b3a22"), .3f), false); Kit.Box(tb, new Vector3(0, .52f, -.405f), new Vector3(2, .42f, .012f), cloth, false);
        Deco.Prop("alarm_clock_01", tb, -.75f, .765f, -.1f, 190); Deco.Prop("metal_toolbox", tb, .1f, .765f, .05f, 170, .8f); Deco.Prop("rubber_duck_toy", tb, -.35f, .765f, -.2f, 160, .5f); Deco.Prop("gamepad", tb, .62f, .765f, -.2f, 20, .8f); Deco.Prop("cardboard_box_01", tb, .75f, 0, .1f, 12); Kit.Text(tb, new Vector3(0, .55f, -.415f), "ANTIGUIDADES\nsábado e domingo", .09f, Kit.Hex("ffe9c4")); Add(tb, "feira", "a banca de antiguidades", tb.position + new Vector3(0, .8f, -.25f), 0, 1, null); table.SetActive(false);
        // sealed lots
        var lt = Kit.Node(root, Centro.Leilao + new Vector3(6.5f, 0, 21.5f), "lote").transform; Deco.Prop("wooden_crate_02", lt, 0, 0, 0, 8); Deco.Prop("wooden_crate_02", lt, 1.1f, 0, .1f, -14); Deco.Prop("cardboard_box_01", lt, .5f, .0f, -.75f, 25); Kit.Box(lt, new Vector3(.5f, 1.22f, .62f), new Vector3(1.5f, .36f, .04f), Kit.Mat(Kit.Hex("7a2f3f"), .3f), false); foreach (float x in new[] { -.15f, 1.15f }) Kit.Box(lt, new Vector3(x, .6f, .65f), new Vector3(.05f, 1.2f, .05f), Kit.Mat(Kit.Hex("5b3a22"), .3f), false); Kit.Text(lt, new Vector3(.5f, 1.22f, .592f), "LOTE FECHADO", .15f, Kit.Hex("ffe27a")); var tr = Kit.Trigger(lt, new Vector3(.5f, .5f, 0), new Vector3(2.3f, 1.1f, 1.4f), "lote_uso");
        Simple.On(tr.gameObject, () => Rare.LotSold ? "Lote fechado: vendido\n<color=#e5daed>outro chega em poucos dias</color>" : "[E] Arrematar o lote fechado nº " + (400 + Rare.Lot) + "   " + Game.Brl(420) + "\n<color=#e5daed>sem lista, sem garantia, sem troca</color>", p => { if (Rare.LotSold) { Sfx.Play("error", .5f); return; } if (!Game.I.Pay(420, "Lote fechado no leilão")) return; Sfx.At("snap", lt.position); if (!Rare.OpenLot(lt.position + new Vector3(.5f, .2f, -1.6f))) Game.I.Say("Peça usada, peça gasta, peça de outra coisa. É leilão.", UI.Cream); }, 3.2f);
    }
    /// A level bit of roadside about half way up.
    static float Flat(RoadPath r) { float b = r.Length * .45f, bv = 1e9f; for (float s = r.Length * .3f; s < r.Length * .7f; s += 12) { var a = r.Beside(s, r.half + 8.5f); if (r.OnBridge(s) || Land.StreamDist(a.x, a.z) < 14 || Roads.NearJoint(a, 40)) continue; float v = Land.Slope(a.x, a.z) + Mathf.Abs(Land.Y(a.x, a.z) - r.At(s, out _).y) * .1f + Mathf.Abs(r.Turn(s, 20)) * .004f; if (v < bv) { bv = v; b = s; } } return b; }
    static Transform Shed(Transform root, Vector3 at, float yaw, string col)
    {
        var n = Kit.Node(root, at, "barraco", new Vector3(0, yaw, 0)).transform; var st = Kit.Node(n, Vector3.zero, "st").transform; var w = Kit.Pbr("wooden_planks", 1.6f, Kit.Hex(col), .5f); var z = Kit.Pbr("corrugated_iron", 2.2f, Kit.Hex("b9a08a"), 1, .4f, .5f); Kit.Box(st, new Vector3(0, -.35f, 0), new Vector3(4.2f, .72f, 3.2f), w); foreach (float x in new[] { -2, 2f }) Kit.Box(st, new Vector3(x, 1.15f, 0), new Vector3(.08f, 2.3f, 3), w); Kit.Box(st, new Vector3(0, 1.15f, -1.46f), new Vector3(3.9f, 2.3f, .08f), w); Kit.Box(st, new Vector3(-1.3f, 1.15f, 1.46f), new Vector3(1.32f, 2.3f, .08f), w);
        Kit.Box(st, new Vector3(0, 2.42f, .1f), new Vector3(4.7f, .06f, 3.7f), z, true, new Vector3(5, 0, 0)); Kit.Box(st, new Vector3(1.2f, 1.02f, 1.7f), new Vector3(1.25f, 2.1f, .06f), w, false, new Vector3(0, 28, 7)); Town.Merge(st, 0); return n;
    }
    static void Add(Transform root, string place, string what, Vector3 at, int i, int n, string look)
    {
        var g = Kit.Node(root, Vector3.zero, "monte_" + place).transform; g.position = at; g.rotation = Quaternion.Euler(0, i * 70 + at.x * 13 % 90, 0); if (look != null)
        {
            if (look == "hay") { Deco.Prop("wicker_basket_01", g, .3f, 0, .2f, 40, 1.2f); Deco.Prop("cardboard_box_01", g, -.35f, 0, 0, 20); Deco.Prop("metal_jerrycan", g, .1f, 0, -.4f, 70); } else if (look == "fish") { Deco.Prop("plastic_crate_01", g, 0, 0, 0, 10); Deco.Rest(Deco.Prop("plastic_crate_01", g, .1f, .3f, .05f, 35), g); Deco.Prop("wicker_basket_01", g, .55f, 0, .3f, 0); } else { Deco.Prop("wooden_crate_02", g, 0, 0, 0, 0, .8f); Deco.Prop("cardboard_box_01", g, .62f, 0, .2f, 30); Deco.Put("tyrestack", g, new Vector3(-.65f, 0, .3f), 0, .75f); Deco.Prop("metal_toolbox", g, .3f, 0, -.55f, 60); }
        }
        var tr = Kit.Trigger(g, new Vector3(0, .4f, 0), look == null ? new Vector3(1.6f, .5f, .7f) : new Vector3(1.5f, .9f, 1.3f), "fucar"); tr.gameObject.layer = 11; var pl = new Pile { place = place, what = what, i = i, n = n, t = g }; piles.Add(pl); var z = tr.gameObject.AddComponent<Zone>(); z.prompt = () => Rare.Dug(place + i) ? "Já revirei " + what + " hoje" : "[segure E] Revirar " + what + (pl.p > .02f ? "   " + Mathf.RoundToInt(pl.p * 100) + "%" : ""); z.use = p => { };
        z.hold = (p, dt) => { if (Rare.Dug(place + i)) return; if (p.held) { if (pl.p <= 0) Game.I.Say("Com a mão ocupada não dá."); pl.p = .001f; return; } float o = pl.p; pl.p += dt / 2.6f; if (Mathf.FloorToInt(o * 6) != Mathf.FloorToInt(pl.p * 6)) Sfx.At(Random.value < .5f ? "drop" : "dropsoft", g.position, .5f, Random.Range(.8f, 1.2f)); if (pl.p >= 1) { pl.p = 0; Search(pl); } };
    }
    static void Search(Pile p)
    {
        var at = Game.I.player.transform.position + (p.t.position - Game.I.player.transform.position).normalized * .45f + Vector3.up * .9f; if (Rare.Dig(p.place, p.i, p.n, at) != null) return; float r = Random.value; Game.I.fatigue = Mathf.Min(100, Game.I.fatigue + 1);
        if (r < .07f) { var pool = PartDB.Parts.Values.Where(x => !x.rare && x.price > 30 && x.price < 400 && x.mass < 9).ToList(); var it = PartItem.Make(pool[Random.Range(0, pool.Count)], Random.Range(.2f, .6f), at); Game.I.Say("Não é tesouro, mas serve: " + it.def.name + "."); } else if (r < .13f) { float v = Random.Range(2, 9) * 5; Game.I.Earn(v, "Achado no meio da tralha"); Game.I.Say("Uma nota de alguém distraído. " + Game.Brl(v) + "."); } else Game.I.Say(Nothing[Random.Range(0, Nothing.Length)]);
    }
    public static bool TestDig(string place) { bool any = false; foreach (var p in piles.Where(x => x.place == place).ToList()) if (!Rare.Dug(place + p.i)) { int n = Rare.Count; Search(p); any |= Rare.Count > n; } return any; }
    public static Vector3 PileAt(string place) { return piles.First(p => p.place == place).t.position; }
    void Start() { built = false; }
    void Update()
    {
        if (!Game.I || Game.I.title || Game.I.paused) return; if (!built) { built = true; Make(); } Rare.Tick(Time.deltaTime); t -= Time.deltaTime; if (t > 0) return; t = 2; Rare.Morning(Game.I.day); bool on = Rare.Weekend && Game.I.hour > 7 && Game.I.hour < 17; if (table && table.activeSelf != on) table.SetActive(on);
    }
}
