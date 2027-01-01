using System.Collections.Generic;
using UnityEngine;

/// The pink pedal bin of the workshop. Things you hold or throw in disappear; the last ones can be fished out again. Worn metal earns a few coins when Seu Tião empties it at night.
public class Bin : MonoBehaviour
{
    readonly List<Carryable> inside = new List<Carryable>(); Transform lid; float open, eat; const int Keep = 6; float scrap;
    public static Bin Make(Transform root, Vector3 at, float yaw)
    {
        var g = Kit.Node(root, at, "lixinho", new Vector3(0, yaw, 0)); var b = g.AddComponent<Bin>(); var t = g.transform; var pink = Kit.Mat(Kit.Hex("ff8fbd"), .55f); var dark = Kit.Mat(Kit.Hex("3a1f3f"), .4f); var steel = Kit.Mat(Kit.Hex("c9ced6"), .7f, .8f); var white = Kit.Mat(Kit.Hex("fff4ea"), .4f);
        Kit.Cone(t, new Vector3(0, .30f, 0), .19f, .22f, .58f, pink, null, 28); Kit.Cyl(t, new Vector3(0, .02f, 0), .205f, .04f, dark, null, false, 28); Kit.Cyl(t, new Vector3(0, .585f, 0), .228f, .03f, steel, null, false, 28); Kit.Cyl(t, new Vector3(0, .592f, 0), .20f, .02f, dark, null, false, 28); Kit.Box(t, new Vector3(0, .03f, -.24f), new Vector3(.11f, .02f, .09f), steel, false);
        foreach (int s in new[] { -1, 1 }) { Kit.Ball(t, new Vector3(s * .07f, .40f, -.196f), new Vector3(.032f, .045f, .015f), dark); Kit.Ball(t, new Vector3(s * .12f, .345f, -.186f), new Vector3(.045f, .024f, .015f), Kit.Mat(Kit.Hex("ff5f9a"), .3f)); } Kit.Ball(t, new Vector3(0, .36f, -.199f), new Vector3(.018f, .013f, .012f), dark); Kit.Text(t, new Vector3(0, .20f, -.208f), "LIXINHO", .034f, Kit.Hex("fff4ea"));
        b.lid = Kit.Node(t, new Vector3(0, .60f, .20f), "tampa").transform; var l = b.lid; Kit.Cone(l, new Vector3(0, .035f, -.20f), .232f, .17f, .07f, pink, null, 28); foreach (int s in new[] { -1, 1 }) Kit.Cone(l, new Vector3(s * .115f, .105f, -.21f), .05f, .004f, .10f, pink, new Vector3(0, 0, -s * 14), 4); Kit.Ball(l, new Vector3(0, .078f, -.2f), new Vector3(.05f, .03f, .05f), white);
        var c = g.AddComponent<CapsuleCollider>(); c.radius = .2f; c.height = .62f; c.center = new Vector3(0, .3f, 0); var mouth = Kit.Trigger(t, new Vector3(0, .72f, 0), new Vector3(.42f, .26f, .42f), "boca"); mouth.gameObject.AddComponent<BinMouth>().bin = b; Simple.On(g, b.Text, b.Use, 2.6f); EstiloCasa.Plain(t, b.lid); EstiloCasa.Refresh(); return b;
    }
    static bool Safe(Carryable c, out string why) { why = null; if (c is PartItem && ((PartItem)c).slot != null) { why = "Está presa."; return false; } if (!(c is PartItem || c is FluidItem || c is BoxItem || c is ModItem)) { why = "Isso não é lixo!"; return false; } return true; }
    static bool Good(Carryable c) { var p = c as PartItem; return p && p.cond > .55f && p.def.price > 60 || c is ModItem || c is BoxItem; }
    float sureT;
    string Text() { var h = Game.I.player.held; if (h) { string w; if (!Safe(h, out w)) return w; return Good(h) ? Time.time < sureT ? "[E] De novo: jogar fora mesmo?" : "[E] Jogar fora  " + h.Title + "   (ainda está boa!)" : "[E] Jogar fora  " + h.Title; } return inside.Count > 0 ? "[E] Pegar de volta: " + inside[inside.Count - 1].Title + "   (" + inside.Count + " no lixinho)" : "Lixinho: segure algo e aperte [E], ou acerte de longe"; }
    void Use(Player p)
    {
        if (p.held) { string w; var h = p.held; if (!Safe(h, out w)) { Game.I.Say(w); return; } if (Good(h) && Time.time > sureT) { sureT = Time.time + 3; Sfx.Play("tick"); return; } p.Drop(); Eat(h, false); return; }
        if (inside.Count == 0) { open = 1; Game.I.Say("Vazio. Cheira a chiclete de melancia e graxa."); return; } var c = inside[inside.Count - 1]; inside.RemoveAt(inside.Count - 1); if (!c) return; c.gameObject.SetActive(true); c.transform.position = transform.position + Vector3.up * 1; var i = c as PartItem; if (i) scrap = Mathf.Max(0, scrap - Worth(i)); open = 1; p.Pick(c); Sfx.At("box", transform.position, .6f);
    }
    static float Worth(PartItem i) { return Mathf.Max(1, Mathf.Round(i.def.price * .12f * i.cond + i.def.mass)); }
    public void Eat(Carryable c, bool thrown)
    {
        string w; if (!c || c.held || inside.Contains(c) || !Safe(c, out w) || thrown && Good(c)) return; inside.Add(c); c.gameObject.SetActive(false); open = 1; eat = .3f; var i = c as PartItem; if (i) scrap += Worth(i); Sfx.At("drop", transform.position, .7f, 1.2f); StoryBus.Fire("bin", 1); if (thrown) { Game.I.Say("Cesta! Dois pontos.", UI.Green); Sfx.Play("coin", .6f); StoryBus.Fire("bin_throw", 1); } if (inside.Count > Keep) { if (inside[0]) Destroy(inside[0].gameObject); inside.RemoveAt(0); }
    }
    int day = -1; Game host;
    void Empty() { foreach (var c in inside) if (c) Destroy(c.gameObject); inside.Clear(); if (scrap >= 1) { Game.I.Earn(scrap, "Sucata do lixinho"); Game.I.Say("Seu Tião passou e levou a sucata do lixinho: " + Game.Brl(scrap) + ".", Kit.Hex("9fe0ff")); } scrap = 0; }
    void Update() { var p = Game.I ? Game.I.player : null; if (!p) return; if (host != Game.I) { host = Game.I; day = Game.I.day; } else if (Game.I.day != day) { bool later = Game.I.day > day; day = Game.I.day; if (later) Empty(); } eat -= Time.deltaTime; bool near = p.held && (p.transform.position - transform.position).sqrMagnitude < 5; open = Mathf.MoveTowards(open, near || eat > 0 ? 1 : 0, Time.deltaTime * (near ? 4 : 1.6f)); if (lid) lid.localRotation = Quaternion.Euler(Mathf.SmoothStep(0, 1, open) * 88, 0, 0); }
}
public class BinMouth : MonoBehaviour { public Bin bin; void OnTriggerEnter(Collider c) { var i = c.GetComponentInParent<Carryable>(); if (i && !i.held) bin.Eat(i, true); } }
