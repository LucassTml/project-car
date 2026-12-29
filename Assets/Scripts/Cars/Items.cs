using System.Collections.Generic;
using UnityEngine;

/// Anything the player can pick up.
public abstract class Carryable : Interactable
{
    public Rigidbody rb; public Vector3 holdOffset; public bool held; /* rides in a car */ [System.NonSerialized] public bool stowed;
    public abstract string Title { get; }
    protected void MakePhysical(float mass)
    {
        var b = Kit.LocalBounds(gameObject); var c = gameObject.GetComponent<BoxCollider>(); if (!c) c = gameObject.AddComponent<BoxCollider>();
        c.center = b.center; c.size = Vector3.Max(b.size, Vector3.one * .06f); c.isTrigger = false;
        if (!rb) { rb = gameObject.AddComponent<Rigidbody>(); rb.mass = Mathf.Clamp(mass, .5f, 40); rb.linearDamping = .3f; rb.angularDamping = 2f; rb.maxDepenetrationVelocity = 2; } rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.linearDamping = .05f; rb.angularDamping = .6f; c.sharedMaterial = Phys;
    }
    static PhysicsMaterial phys; static PhysicsMaterial Phys { get { if (!phys) phys = new PhysicsMaterial("part") { dynamicFriction = .55f, staticFriction = .65f, bounciness = .12f }; return phys; } }
    public override string Prompt(Player p) { return p.held || stowed ? null : "[E] Pegar  " + Title; }
    public override void Use(Player p) { if (!p.held && !stowed) p.Pick(this); }
    protected virtual void Awake() { PartWatch.All.Add(this); }
    void OnCollisionEnter(Collision c) { float v = c.relativeVelocity.magnitude; if (Time.timeSinceLevelLoad < 4 || v < 1.1f) return; bool metal = this is PartItem && ((PartItem)this).def.fam != "wheel" && ((PartItem)this).def.fam != "wires" && ((PartItem)this).def.fam != "hoses"; Sfx.At(metal ? "drop" : "dropsoft", transform.position, Mathf.Clamp01(v / 7) * .8f + .08f, rb && rb.mass > 8 ? .75f : 1.1f); }
}

public class PartItem : Carryable
{
    public PartDef def; public float cond = 1; public Slot slot; GameObject vis; public bool forSale;
    public float Eff { get { return Mathf.Clamp01(cond * 1.15f) * def.quality; } }
    public static PartItem Make(PartDef d, float cond, Vector3 pos, Transform parent = null, float yaw = 0)
    {
        var g = Kit.Node(parent, Vector3.zero, d.id); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0); var it = g.AddComponent<PartItem>(); it.def = d; it.cond = cond; it.BuildVisual(null); it.MakePhysical(d.mass); return it;
    }
    void BuildVisual(Slot s)
    {
        if (vis) { vis.SetActive(false); Destroy(vis); } vis = Kit.Node(transform, Vector3.zero, "vis"); PartShapes.Build(def, vis.transform, s, cond); foreach (var k in vis.GetComponentsInChildren<Collider>()) DestroyImmediate(k);
    }
    public void Attach(Slot s)
    {
        slot = s; held = false; if (rb) { DestroyImmediate(rb); rb = null; } transform.SetParent(s.anchor, false); transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; transform.localScale = Vector3.one;
        BuildVisual(s); var b = Kit.LocalBounds(gameObject); var c = GetComponent<BoxCollider>(); c.center = b.center; c.size = Vector3.Max(b.size, Vector3.one * .05f); c.isTrigger = true; c.enabled = true; gameObject.layer = 9; vis.SetActive(true);
    }
    /// The player has had it in the hand and seen its condition.
    public bool seen; public void Detach() { slot = null; seen = true; transform.SetParent(null, true); BuildVisual(null); gameObject.layer = 0; MakePhysical(def.mass); }
    public void Refresh() { BuildVisual(slot); } public Transform Vis { get { return vis.transform; } }
    public static string Word(float c) { return c > .9f ? "como nova" : c > .7f ? "boa" : c > .5f ? "usada" : c > .3f ? "gasta" : c > .08f ? "muito gasta" : "destruída"; }
    public override string Title { get { return def.name + "  <color=#e5daed>(" + Word(cond) + ")</color>"; } }
    public override string Prompt(Player p)
    {
        if (slot == null) return p.tool == Tool.Scan && Scanner.Owned && !p.held && !stowed ? Scanner.Prompt(this, p) : base.Prompt(p);
        return slot.asm.PromptFor(slot, p);
    }
    public override void Use(Player p) { if (slot == null) base.Use(p); else slot.asm.UseSlot(slot, p); }
}

/// Bottles and cans: oil, coolant, fuel.
public class FluidItem : Carryable
{
    public string type; public float litres, cap; /* where it runs out, and the cap */ public Vector3 Spout; public GameObject Cap; public bool Big;   // type: oil:20W50, coolant, etanol, gasolina, brake
    public static FluidItem Make(string type, float litres, float cap, Vector3 pos)
    {
        if (type == WashKit.Id) return WashKit.New(litres, pos);
        var g = new GameObject("fluid_" + type); g.transform.position = pos; var f = g.AddComponent<FluidItem>(); f.type = type; f.litres = litres; f.cap = cap; var t = g.transform;
        // models from Tools/liquid_models.py, front (label and spout) towards -Z; the cap is separate because it comes off
        bool fuel = type == "etanol" || type == "gasolina", oil = type.StartsWith("oil"), brake = type == "brake"; float k = fuel ? cap < 8 ? .66f : 1 : oil ? cap < 1.6f ? .74f : 1 : 1; f.Big = fuel; Kit.Model("Models/world/" + (fuel ? "galao_" + type : oil ? "frasco_oleo" : brake ? "frasco_freio" : "frasco_agua"), t, Vector3.zero, 0, k);
        f.Spout = (fuel ? new Vector3(0, .445f, -.134f) : oil ? new Vector3(0, .221f, -.026f) : brake ? new Vector3(0, .138f, 0) : new Vector3(0, .244f, -.030f)) * k; var cp = Kit.Node(t, f.Spout, "tampa", fuel ? new Vector3(-24, 0, 0) : Vector3.zero); f.Cap = cp; if (fuel) { var st = Kit.Mat(Kit.Hex("d9dcdf"), .6f, .8f); Kit.Cyl(cp.transform, new Vector3(0, .008f, 0), .038f * k, .020f * k, st, null, false, 24); Kit.Box(cp.transform, new Vector3(0, .014f, .036f) * k, new Vector3(.022f, .010f, .05f) * k, st, false); } else { var cm = Kit.Mat(Kit.Hex(oil ? "1c1c20" : brake ? "f0c22c" : "f4f4f0"), .5f); float r = brake ? .018f : .0235f; Kit.Cyl(cp.transform, new Vector3(0, .004f, 0) * k, r * k, .021f * k, cm, null, false, 20); Kit.Cyl(cp.transform, new Vector3(0, .0155f, 0) * k, r * .88f * k, .004f * k, cm, null, false, 20); }
        if (fuel) foreach (var sd in new[] { 90f, -90f }) Kit.Text(t, new Vector3(sd > 0 ? -.0935f : .0935f, .20f, 0) * k, type.ToUpper(), .046f * k, Color.white, new Vector3(0, sd, 0)); else if (oil) { Kit.Text(t, new Vector3(0, .058f, -.0805f) * k, "ÓLEO", .024f * k, Kit.Hex("b3261e")); Kit.Text(t, new Vector3(0, .092f, -.0805f) * k, type.Substring(4), type.Length > 10 ? .017f * k : .025f * k, Kit.Hex("1c1c20")); foreach (var sd in new[] { 90f, -90f }) Kit.Text(t, new Vector3(sd > 0 ? -.0555f : .0555f, .075f, -.004f) * k, type.Substring(4), .030f * k, Kit.Hex("1c1c20"), new Vector3(0, sd, 0)); }
        else if (brake) Kit.Text(t, new Vector3(0, .052f, -.0365f), "DOT 4", .017f, Kit.Hex("1c1c20")); else { Kit.Text(t, new Vector3(0, .098f, -.0905f), "ADITIVO", .020f, Kit.Hex("2f6fb0")); Kit.Text(t, new Vector3(0, .066f, -.0905f), "radiador", .015f, Kit.Hex("1c1c20")); foreach (var sd in new[] { 90f, -90f }) Kit.Text(t, new Vector3(sd > 0 ? -.063f : .063f, .085f, -.004f), "ADITIVO", .026f, Kit.Hex("2f6fb0"), new Vector3(0, sd, 0)); }
        f.MakePhysical(3); return f;
    }
    public string Label { get { return type.StartsWith("oil") ? "ÓLEO\n" + type.Substring(4) : type == "coolant" ? "ADITIVO" : type == "brake" ? "DOT 4" : type; } }
    public override string Title { get { string n = type.StartsWith("oil") ? "Óleo de motor " + type.Substring(4) : type == "coolant" ? "Aditivo do radiador" : type == "brake" ? "Fluido de freio" : "Galão: " + type; return n + "  " + litres.ToString("F1") + "/" + cap.ToString("F0") + " L"; } }
}

/// Cardboard delivery box. Open it on the ground to get the parts out.
public class BoxItem : Carryable
{
    public List<string> parts = new List<string>(); public string label = "";
    public static BoxItem Make(List<string> ids, Vector3 pos)
    {
        var g = new GameObject("box"); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, Random.Range(-25, 25), 0); var b = g.AddComponent<BoxItem>(); b.parts = ids; float m = 0; foreach (var i in ids) m += ShopStock.Mass(i);
        float s = Mathf.Clamp(.3f + m * .015f, .3f, .75f); var mat = Kit.TexMat(Kit.Tex("cardboard", 64, 64, (u, v) => Color.Lerp(Kit.Hex("b98a55"), Kit.Hex("caa06b"), Kit.Noise(u * 30, v * 4))), .05f); Kit.Box(g.transform, new Vector3(0, s * .4f, 0), new Vector3(s, s * .8f, s), mat, false);
        Kit.Box(g.transform, new Vector3(0, s * .4f, 0), new Vector3(s * .16f, s * .805f, s * 1.005f), Kit.Mat(Kit.Hex("e8d3a0"), .5f), false); Kit.Text(g.transform, new Vector3(0, s * .55f, -s * .506f), "PEÇAS  ♥\nFRÁGIL", s * .1f, Kit.Hex("a02040")); b.MakePhysical(Mathf.Min(m, 30)); return b;
    }
    public override string Title { get { return "Caixa de entrega (" + parts.Count + (parts.Count == 1 ? " item)" : " itens)"); } }
    public override string Prompt(Player p) { return p.held ? null : "[E] Pegar a caixa    [Q] Abrir"; }
    public void OpenBox()
    {
        Sfx.At("box", transform.position); int i = 0; foreach (var id in parts) { ShopStock.Spawn(id, transform.position + new Vector3((i % 3 - 1) * .32f, .35f + i / 6 * .3f, (i / 3 % 2) * .34f - .17f)); i++; }
        Game.I.Say("Desembalou " + parts.Count + (parts.Count == 1 ? " item." : " itens.")); Destroy(gameObject);
    }
}
public class ToolItem : Carryable
{
    public string kind; public static ToolItem Extinguisher(Vector3 pos)
    {
        var g = new GameObject("extinguisher"); g.transform.position = pos; var t = g.AddComponent<ToolItem>(); t.kind = "extinguisher"; var r = Kit.Mat(Kit.Hex("d0202a"), .7f); Kit.Cyl(g.transform, new Vector3(0, .2f, 0), .07f, .36f, r); Kit.Ball(g.transform, new Vector3(0, .38f, 0), Vector3.one * .14f, r); Kit.Cyl(g.transform, new Vector3(0, .46f, 0), .02f, .06f, Kit.Mat(Kit.Hex("333333"))); Kit.Box(g.transform, new Vector3(0, .49f, .03f), new Vector3(.03f, .02f, .12f), Kit.Mat(Kit.Hex("222222")), false); Kit.Pipe(g.transform, new[] { new Vector3(0, .47f, -.02f), new Vector3(.08f, .42f, -.04f), new Vector3(.1f, .25f, -.02f), new Vector3(.09f, .12f, 0) }, .012f, Kit.Mat(Kit.Hex("222222"))); t.MakePhysical(4); return t;
    }
    public override string Title { get { return "Extintor  (segure o botão esquerdo)"; } }
}
