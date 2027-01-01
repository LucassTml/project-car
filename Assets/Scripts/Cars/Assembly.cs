using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Slot
{
    public SlotDef def; public Assembly asm; public Transform anchor; public PartItem part; public float torque; public bool stripped; public GameObject ghost;
    public bool Has { get { return part; } }
    public float Cond { get { return part ? part.cond : 0; } }
    public float Eff { get { return part ? part.Eff : 0; } }
    public bool RightTag { get { return part && (def.want == null || part.def.tag == def.want); } }
    public bool Tight { get { return part && !stripped && (def.nm <= 0 || torque >= def.nm * .8f); } }
    /// 0 fully tight .. 1 finger loose
    public float Loose { get { if (!part) return 1; if (def.nm <= 0) return 0; if (stripped) return .85f; return Mathf.Clamp01(1 - torque / (def.nm * .8f)); } }
    public void Hurt(float v) { if (part) part.cond = Mathf.Max(0, part.cond - v); }
}

/// A thing made of slots. Knows what can physically go where; it does NOT know whether you are doing it right.
public abstract class Assembly : MonoBehaviour
{
    /// Every engine and car that is switched on (the player looks for the near ones a few times a second).
    public static readonly List<Assembly> On = new List<Assembly>(); void OnEnable() { On.Add(this); } protected virtual void OnDisable() { On.Remove(this); }
    public readonly List<Slot> slots = new List<Slot>(); readonly Dictionary<string, Slot> map = new Dictionary<string, Slot>();
    public Slot this[string id] { get { Slot s; return map.TryGetValue(id, out s) ? s : null; } }
    public bool Has(string id) { var s = this[id]; return s != null && s.part; }
    protected void AddSlots(IEnumerable<SlotDef> defs) { foreach (var d in defs) { var s = new Slot { def = d, asm = this, anchor = Kit.Node(transform, d.pos, "slot_" + d.id, d.euler).transform }; slots.Add(s); map[d.id] = s; } }
    /// Take a slot away again (engine swaps). It must be empty.
    protected void Unslot(Slot s) { slots.Remove(s); map.Remove(s.def.id); if (s.anchor) Destroy(s.anchor.gameObject); }
    public virtual string Label(Slot s) { var f = PartDB.Fam[s.def.fam]; string t = f.title; if (s.def.fam == "piston" || s.def.fam == "plug") t += " nº " + (s.def.idx + 1); return t; }
    /// Can parts be reached at all right now?
    public abstract bool Reachable { get; }
    public virtual bool Reach(Slot s) { return Reachable; }

    public bool Fits(PartItem p, Slot s) { return !s.part && p.def.fam == s.def.fam && p.def.cls == s.def.cls; }
    /// null = ok, otherwise why it physically doesn't go in (vague on purpose).
    public string BlockedInstall(Slot s)
    {
        foreach (var n in s.def.needs) if (this[n] != null && !this[n].part) return "Ainda não tem onde prender. Antes coloque: " + Label(this[n]).ToLower() + ".";
        foreach (var c in s.def.cover) if (Has(c)) return "Sem espaço: tem peça na frente: " + Label(this[c]).ToLower() + ".";
        return null;
    }
    public string BlockedRemove(Slot s)
    {
        foreach (var o in slots) if (o.part && o.def.needs.Contains(s.def.id)) return "Ainda está presa aqui: " + Label(o).ToLower() + ".";
        foreach (var c in s.def.cover) if (Has(c)) return "Tem peça na frente: " + Label(this[c]).ToLower() + ".";
        if (s.def.nm > 0 && s.torque > 1) return "Ainda está parafusada. Afrouxe com a catraca primeiro. [2]";
        return null;
    }
    public bool Install(PartItem p, Slot s, float torque = 0) { p.Attach(s); s.part = p; s.torque = torque; s.stripped = false; OnChanged(s, true); return true; }
    /// Quick fill used for customer cars and saves.
    public void Fill(Slot s, PartDef d, float cond, float torque) { var it = PartItem.Make(d, cond, s.anchor.position); Install(it, s, torque); }
    public PartItem Remove(Slot s) { var p = s.part; s.part = null; s.torque = 0; s.stripped = false; p.Detach(); OnChanged(s, false); return p; }
    protected virtual void OnChanged(Slot s, bool added) { }

    public string PromptFor(Slot s, Player p)
    {
        if (!Reach(s)) return null; if (p.tool == Tool.Scan && Scanner.Owned) return Scanner.Prompt(s.part, p); string t = "<b>" + Label(s) + "</b>  " + (s.part.seen || s.part.cond < .06f || Coach.Early ? "<color=#b5adbd>(" + PartItem.Word(s.part.cond) + (s.stripped ? ", rosca espanada" : "") + ")</color>" : s.stripped ? "<color=#b5adbd>(rosca espanada)</color>" : ""); // a fitted part does not say how worn it is: take it out and look, or read the symptoms
        if (p.tool == Tool.Wrench) return t + (s.def.nm > 0 ? "\n[Botão esq.] apertar   [Botão dir.] afrouxar   " + s.def.bolts + (s.def.bolts > 1 ? " parafusos" : " parafuso") : "\nNada para apertar aqui");
        if (p.tool == Tool.Driver) { var a = AdjustText(s); return t + "\n" + (a ?? "Nada para regular aqui"); }
        return t + (p.held ? "" : "\n[E] tirar");
    }
    public void UseSlot(Slot s, Player p)
    {
        if (!Reach(s) || p.held) return; if (p.tool == Tool.Driver) { Adjust(s, 0); return; }
        var why = BlockedRemove(s); if (why != null) { Game.I.Say(why, Kit.Hex("ffc27a")); Sfx.Play("clunk", .5f); return; }
        var it = Remove(s); Sfx.At("pickup", s.anchor.position); p.Pick(it);
    }
    public void Wrench(Slot s, float dir, float dt)
    {
        if (!s.part || s.def.nm <= 0) return; float before = s.torque;
        float sp = Mathf.Max(6, s.def.nm * .55f); bool was = s.Tight; if (dir > 0) { if (s.stripped) { s.torque = Mathf.Min(s.def.nm * .3f, s.torque + sp * dt); return; } s.torque += sp * dt * (s.torque < s.def.nm * .7f ? 1.3f : .55f); }
        else s.torque = Mathf.Max(0, s.torque - sp * dt * 2.2f);
        if (Mathf.FloorToInt(before / (s.def.nm / 9)) != Mathf.FloorToInt(s.torque / (s.def.nm / 9))) Sfx.At("bolt", s.anchor.position, .7f, 1.3f - s.torque / s.def.nm * .4f);
        if (!was && s.Tight) Voice.React("hana", "tight", null, .35f, 14);
        if (s.torque > s.def.nm * 1.45f * Quem.Now.strip) { Voice.React("hana", "drop"); s.stripped = true; StoryBus.Fire("strip"); s.torque = s.def.nm * .2f; s.Hurt(.3f); Sfx.At("strip", s.anchor.position); Sfx.At("snap", s.anchor.position); Game.I.Say("CREC. Um parafuso desistiu. Essa peça nunca mais segura o torque.", Kit.Hex("ff8080")); }
        else if (before >= 1 && s.torque < 1) OnChanged(s, true);
    }
    public virtual string AdjustText(Slot s) { return null; }
    /// dir -1/+1 from the mouse wheel, 0 = E pressed.
    public virtual void Adjust(Slot s, int dir) { }

    // ghosts show where the held part COULD go
    public void ShowGhosts(PartItem p)
    {
        foreach (var s in slots)
        {
            bool on = p && Reach(s) && Fits(p, s) && BlockedInstallHard(s) == null;
            if (on && !s.ghost) { s.ghost = Kit.Node(s.anchor, Vector3.zero, "ghost"); PartShapes.Build(p.def, s.ghost.transform, s, 1); var gm = GhostMat; foreach (var r in s.ghost.GetComponentsInChildren<MeshRenderer>()) { if (r.GetComponent<TextMesh>()) { r.enabled = false; continue; } r.sharedMaterial = gm; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } }
            else if (!on && s.ghost) { Destroy(s.ghost); s.ghost = null; }
        }
    }
    /// First thing this slot still needs, or null.
    public Slot Missing(Slot s) { foreach (var n in s.def.needs) if (this[n] != null && !this[n].part) return this[n]; return null; }
    public Slot CoveredBy(Slot s) { foreach (var c in s.def.cover) if (Has(c)) return this[c]; return null; }
    string BlockedInstallHard(Slot s) { foreach (var n in s.def.needs) if (this[n] != null && !this[n].part) return n; return null; }
    static Material gmat; static Material GhostMat { get { if (!gmat) gmat = new Material(Kit.Sh("Ghost")); return gmat; } }
}
