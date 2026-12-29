using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// "Olho Vivo": the diagnostic scanner for a workshop that has made its name. Expensive, tool [5]. Pointed at a part, fitted or loose, it tells exactly what it is, how good it still is and whether it is bolted down as it should be; pointed at an engine it also lists the parts inside that nobody can see.
public static class Scanner
{
    public const string Id = "scanner"; public const int Price = 7800, NeedJobs = 14; public const float NeedFame = 40; public static bool Owned; static bool told;
    /// On sale: enough finished jobs and a good name in town.
    public static bool Offered { get { return Owned || Creative.On || Game.I && Game.I.jobsDone >= NeedJobs && Game.I.rep >= NeedFame; } }
    [Serializable] class S { public bool own, told; }
    public static void Persist()
    {
        SaveGame.Register("scanner12", () => JsonUtility.ToJson(new S { own = Owned, told = told }), js => { var s = string.IsNullOrEmpty(js) ? new S() : JsonUtility.FromJson<S>(js) ?? new S(); Owned = s.own; told = s.told; if (!Owned && Game.I && Game.I.player && Game.I.player.tool == Tool.Scan) Game.I.player.tool = Tool.Hands; }); StoryBus.OnEvent -= Bus; StoryBus.OnEvent += Bus;
    }
    static void Bus(string e, float v) { if (told || Owned || Creative.On || !e.StartsWith("job_done") || !Offered) return; told = true; Game.I.Say("A Turbo & Cia recebeu um scanner que lê a peça sem desmontar nada. Também tem no computador, em Fluidos e segurança.", UI.Yellow); }
    public static void Give() { if (Owned) return; Owned = true; Sfx.Play("coin", .8f); Game.I.Say("Scanner Olho Vivo no cinto! Tecla [5]: aponte para uma peça e leia.", UI.Green); StoryBus.Fire("feat:scanner12", 1); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Feat() { Feats.Extra.Add(() => { Feats.Add("Oficina", "lavou1", "soap", "Na mão é mais gostoso", "Lave um carro inteiro com balde e esponja."); Feats.Add("Oficina", "lavou10", "bubble_chart", "Mão enrugada", "Lave dez carros na mão."); Feats.Add("Oficina", "adesivo5", "auto_awesome", "Designer de lataria", "Crie um visual com cinco adesivos ou mais na cabine."); Feats.Add("Oficina", "scanner12", "troubleshoot", "Raio X de graxa", "Compre o scanner Olho Vivo."); }); }

    // ---------------- reading a part
    static string Hx(float c) { return c > .7f ? "a8ffb0" : c > .5f ? "e6f0a0" : c > .3f ? "ffc27a" : "ff8080"; }
    public static string Make(PartDef d) { return d.rare ? "peça rara" : d.quality < .9f ? "paralela" : d.quality > 1.05f ? "de preparação" : "original"; }
    /// For which engine or vehicle it was made.
    public static string For(PartDef d) { EngineSpec e; if (d.cls != null && PartDB.Engines.TryGetValue(d.cls, out e)) return e.title; foreach (var c in PartDB.Cars) if (c.id == d.cls) return c.name.Split('"')[0].Trim(); return "serve em vários carros"; }
    static string Wrong(Slot s) { if (s == null || !s.part || s.RightTag) return null; PartDef r; try { r = PartDB.Right(s.def); } catch (KeyNotFoundException) { return "PEÇA ERRADA neste lugar"; } return "PEÇA ERRADA aqui. O certo: " + r.name; }
    public static string Torque(Slot s) { if (s == null) return "solta, fora do carro"; float w = s.def.nm; if (w <= 0) return "encaixe, sem parafuso"; if (s.stripped) return "rosca espanada: troque a peça"; string n = s.torque.ToString("F0") + " de " + w.ToString("F0") + " N·m"; return s.torque < 1 ? "só encostada (" + n + ")" : !s.Tight ? "frouxa (" + n + ")" : s.torque > w * 1.2f ? "apertada demais (" + n + ")" : "no torque (" + n + ")"; }
    static bool TorqueOk(Slot s) { return s == null || s.def.nm <= 0 || s.Tight && s.torque <= s.def.nm * 1.2f; }
    public static string Bar(float c) { int n = Mathf.Clamp(Mathf.RoundToInt(c * 10), c > .01f ? 1 : 0, 10); return "<color=#" + Hx(c) + ">" + new string('▮', n) + "</color><color=#6a5f74>" + new string('▯', 10 - n) + "</color>"; }
    /// The whole reading as text (crosshair, tests).
    public static string Read(PartItem p)
    {
        if (!p) return ""; var s = p.slot; var b = new StringBuilder("<b>").Append(p.def.name).Append("</b>   ").Append(Make(p.def)).Append("\n<color=#e5daed>").Append(For(p.def)).Append("</color>\n").Append(Bar(p.cond)).Append("  <color=#").Append(Hx(p.cond)).Append(">").Append(PartItem.Word(p.cond)).Append("</color>  ").Append(Mathf.RoundToInt(p.cond * 100)).Append("%\n<color=#").Append(TorqueOk(s) ? "e5daed" : "ffc27a").Append(">").Append(Torque(s)).Append("</color>"); var w = Wrong(s); if (w != null) b.Append("\n<color=#ff8080>").Append(w).Append("</color>"); return b.ToString();
    }
    public class Row { public string name, word; public Color col; public float bad; }
    static readonly Color Ok = Kit.Hex("a8ffb0"), Meh = Kit.Hex("ffc27a"), Bad = Kit.Hex("ff8080");
    static bool Covered(Slot s) { foreach (var c in s.def.cover) if (s.asm.Has(c)) return true; return false; }
    /// Parts of this engine or car that are hidden behind others, the worst first. Holes in plain sight are not listed.
    public static List<Row> Hidden(Assembly a)
    {
        var l = new List<Row>(); foreach (var s in a.slots) { if (!Covered(s)) continue; var r = new Row { name = a.Label(s) }; if (!s.part) { r.word = "falta"; r.col = Bad; r.bad = 3; } else { bool w = !s.RightTag, t = !TorqueOk(s); r.word = PartItem.Word(s.part.cond) + (w ? ", peça errada" : "") + (t ? s.stripped ? ", rosca espanada" : !s.Tight ? ", frouxa" : ", apertada demais" : ""); r.col = s.part.cond < .3f || w ? Bad : s.part.cond < .5f || t ? Meh : Ok; r.bad = 1 - s.part.cond + (w ? 2 : 0) + (t ? 1 : 0); } l.Add(r); } l.Sort((x, y) => y.bad.CompareTo(x.bad)); return l;
    }

    // ---------------- on the screen of the player
    static PartItem seen; static float readT, openK; static string text = "", head = ""; static List<Row> rows = new List<Row>(); static string rowsOf = "";
    static PartItem Aimed(Player p) { return p.held ? p.held as PartItem : p.target as PartItem; }
    /// What the tool prompt says; the panel at the right has the details.
    public static string Prompt(PartItem p, Player pl) { Sync(p); return text + (p.slot != null && !pl.held ? "\n[E] tirar" : p.slot == null && !pl.held ? "\n[E] pegar" : ""); }
    static void Sync(PartItem p)
    {
        if (p == seen && Time.unscaledTime < readT) return; if (p != seen && p) Sfx.Play("tick", .35f, 1.4f); seen = p; readT = Time.unscaledTime + .25f; text = Read(p); rows.Clear(); rowsOf = ""; if (!p) return; head = p.def.name; var a = p.slot != null ? p.slot.asm : null; if (a) { rows = Hidden(a); var m = a as Motor; rowsOf = m ? "Escondidas no motor " + m.spec.title.Split('(')[0].Trim() : "Escondidas no " + ((Car)a).def.name.Split('"')[0].Trim(); }
    }
    /// The panel: hidden parts of what is being pointed at. Called by the HUD.
    public static void Draw(Player p)
    {
        if (p.tool != Tool.Scan || !Owned) { openK = 0; return; } var it = Aimed(p); if (it) Sync(it); else if (seen) Sync(null); if (p.held && it) UI.Prompt(960, 604, text); bool on = it && rows.Count > 0; openK = Mathf.MoveTowards(openK, on ? 1 : 0, Time.unscaledDeltaTime * 6); if (openK <= 0) return; int n = Mathf.Min(rows.Count, 15); float h = 60 + n * 27 + (rows.Count > n ? 26 : 0), w = 452; var o = GUI.color; GUI.color = new Color(1, 1, 1, openK); var r = new Rect(1892 - w + (1 - openK) * 40, 190, w, h); UI.Soft(r, .95f);
        UI.Icon(new Rect(r.x + 12, r.y + 8, 34, 34), "troubleshoot", UI.Pink, 27); UI.T(new Rect(r.x + 52, r.y + 8, w - 64, 34), rowsOf, UI.Bold, 18, TextAnchor.MiddleLeft, UI.Cream); for (int i = 0; i < n; i++) { float y = r.y + 48 + i * 27; UI.Img(new Rect(r.x + 18, y + 8, 11, 11), "dot", rows[i].col); UI.T(new Rect(r.x + 38, y, 220, 26), rows[i].name, UI.Small, 16, TextAnchor.MiddleLeft); UI.T(new Rect(r.x + 200, y, w - 216, 26), rows[i].word, UI.Small, 16, TextAnchor.MiddleRight, rows[i].col); } if (rows.Count > n) UI.T(new Rect(r.x + 38, r.y + 48 + n * 27, w - 50, 24), "e mais " + (rows.Count - n) + " em bom estado", UI.Small, 15, TextAnchor.MiddleLeft, new Color(1, 1, 1, .6f)); GUI.color = o;
    }

    // ---------------- the thing in the hand
    class Screen_ : MonoBehaviour
    {
        public TextMesh a, b, c; public Transform bar; public Material led, barM; PartItem last; float t; bool any = true;
        static string Cut(string s, int n) { return s.Length <= n ? s : s.Substring(0, n - 1) + "."; }
        /// Two short lines out of a long name.
        static string Wrap2(string s) { if (s.Length <= 17) return s; int k = s.LastIndexOf(' ', 17); if (k < 5) k = 17; return s.Substring(0, k).Trim() + "\n" + Cut(s.Substring(k).Trim(), 17); }
        void Update()
        {
            var p = Game.I.player; var it = Aimed(p); led.SetColor("_Emission", (it ? Kit.Hex("ff3a2a") : Kit.Hex("38ff7a")) * (it ? 2.4f : .8f + .5f * Mathf.Sin(Time.time * 3))); if ((t -= Time.deltaTime) > 0 && it == last) return; t = .3f; last = it; bool on = it; if (on != any) { any = on; bar.parent.gameObject.SetActive(on); }
            if (!on) { a.text = "OLHO VIVO"; b.text = "aponte para\numa peça"; c.text = ""; b.color = Kit.Hex("9fe0c0"); return; } var s = it.slot; a.text = Wrap2(it.def.name); bool w = s != null && !s.RightTag, tq = !TorqueOk(s); b.text = PartItem.Word(it.cond).ToUpper(); b.color = Kit.Hex(Hx(it.cond)); c.text = w ? "PEÇA ERRADA" : s == null ? Make(it.def) : tq ? s.stripped ? "rosca espanada" : !s.Tight ? "FROUXA" : "aperto demais" : "aperto ok"; c.color = w ? Bad : tq ? Meh : Ok; bar.localScale = new Vector3(Mathf.Max(.02f, it.cond), 1, 1); barM.SetColor("_Emission", Kit.Hex(Hx(it.cond)) * 1.3f);
        }
    }
    /// A chunky handheld: orange bumper, black body, green screen, keys and a sensor nose. The screen looks towards -Z.
    public static Transform Model(Transform parent)
    {
        var t = Kit.Node(parent, Vector3.zero, "scanner").transform; var or = Kit.Mat(Kit.Hex("f07818"), .35f); var bl = Kit.Mat(Kit.Hex("202226"), .4f); var dk = Kit.Mat(Kit.Hex("101113"), .6f); foreach (float y in new[] { -.095f, .085f }) Kit.Box(t, new Vector3(0, y, 0), new Vector3(.104f, .030f, .036f), or, false); Kit.Box(t, new Vector3(0, -.005f, 0), new Vector3(.096f, .190f, .030f), bl, false); foreach (float x in new[] { -.048f, .048f }) Kit.Box(t, new Vector3(x, -.005f, 0), new Vector3(.008f, .176f, .033f), or, false);
        Kit.Box(t, new Vector3(0, .030f, -.0155f), new Vector3(.084f, .086f, .003f), dk, false); Kit.Box(t, new Vector3(0, .030f, -.0172f), new Vector3(.077f, .079f, .001f), Kit.NewMat(Kit.Hex("0d2a22"), .7f, 0, Kit.Hex("0f4030") * .8f, 0), false); for (int i = 0; i < 6; i++) Kit.Box(t, new Vector3(-.026f + i % 3 * .026f, -.040f - i / 3 * .021f, -.017f), new Vector3(.019f, .014f, .005f), i == 1 ? or : Kit.Mat(Kit.Hex("3a3d44"), .3f), false);
        Kit.Cyl(t, new Vector3(0, .112f, .004f), .013f, .030f, bl, null, false, 18); Kit.Cyl(t, new Vector3(0, .130f, .004f), .009f, .012f, dk, null, false, 18); var led = Kit.NewMat(Kit.Hex("301010"), .5f, 0, Color.green, 0); Kit.Ball(t, new Vector3(.034f, .086f, -.019f), Vector3.one * .008f, led);
        var s = t.gameObject.AddComponent<Screen_>(); s.led = led; s.a = Kit.Text(t, new Vector3(0, .052f, -.0185f), "", .0070f, Kit.Hex("e8fff2")); s.b = Kit.Text(t, new Vector3(0, .024f, -.0185f), "", .0088f, Kit.Hex("9fe0c0")); s.c = Kit.Text(t, new Vector3(0, .000f, -.0185f), "", .0075f, Color.white); var bn = Kit.Node(t, new Vector3(-.032f, .012f, -.0182f), "barra").transform; Kit.Box(bn, new Vector3(.032f, 0, .0002f), new Vector3(.064f, .006f, .0006f), Kit.Mat(Kit.Hex("20443a"), .3f), false); s.bar = Kit.Node(bn, Vector3.zero, "nivel").transform; s.barM = Kit.NewMat(Color.black, .3f, 0, Color.green, 0); Kit.Box(s.bar, new Vector3(.032f, 0, -.0004f), new Vector3(.064f, .006f, .0006f), s.barM, false); return t;
    }
}
