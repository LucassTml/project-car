using System.Collections.Generic;
using UnityEngine;

/// Cosmetics for the player's own cars: rims, steering wheels, seat covers, dice, plush, neon, tips, tinted glass, door stickers, stripes. One of each group; worn by every owned vehicle.
public partial class Car
{
    /// group -> value ("part:colour" for things from extras.fbx). Changing it re-dresses all owned cars.
    static readonly Dictionary<string, string> worn = new Dictionary<string, string>(); static int looksVer; int looksSeen; bool looksOwn; static readonly Dictionary<string, string> none = new Dictionary<string, string>();
    Dictionary<string, string> looks { get { return owned && !Moto ? worn : none; } }
    public string Look(string group) { string v; if (style.Has(group)) return style.Look(group); return looks.TryGetValue(group, out v) ? v : null; }
    readonly List<GameObject> lookVis = new List<GameObject>(); Transform neonT; Vector3 diceV; Transform diceT; float diceA, diceS;
    public static void Wear(string group, string value) { if (value == null) worn.Remove(group); else worn[group] = value; looksVer++; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterLooks()
    {
        System.Action<string, string, string, float, string, string> A = (group, id, name, price, value, note) => Cosmetics.Add(new Cosmetic { id = "carro_" + group + "_" + id, cat = "Carro", group = "carro_" + group, name = name, note = note, price = price, pic = () => LookPic(value), apply = on => { if (on) Wear(group, value); else if (worn.ContainsKey(group) && worn[group] == value) Wear(group, null); } });
        A("rodas", "estrela", "Rodas Estrela", 1800, "rimstar:e6e9ee", "Cinco pontas duplas, prata. Clássica de encontro."); A("rodas", "tela", "Rodas Tela Douradas", 2600, "rimmesh:d8a83a", "Dezesseis raios cruzados e parafusinhos dourados."); A("rodas", "coracao", "Rodas de Coração", 2200, "rimheart:ff6fae", "Cinco corações girando a 100 por hora."); A("rodas", "panela", "Rodas Fundo de Panela", 1900, "rimdeep:34363e", "Fundas, escuras e com cara de brava.");
        A("volante", "esportivo", "Volante esportivo", 690, "steersport:e8387c", "Camurça, três raios e marcação no meio-dia."); A("volante", "coracao", "Volante de coração", 540, "steerheart:ff7fb5", "Faz curva com amor. Aprovado pela vistoria do coração.");
        A("capa", "pelucia", "Capas de pelúcia rosa", 280, "0:ff8fc0", "Quentinhas. No verão, quentinhas demais."); A("capa", "oncinha", "Capas de oncinha", 320, "1:d89a4a", "Seu banco, sua selva."); A("capa", "xadrez", "Capas xadrez", 300, "2:e8e4da", "Xadrez preto e branco, estilo box de corrida.");
        A("espelho", "dados", "Dadinhos no retrovisor", 120, "dice:ff7fb5", "Balançam na curva. Dão sorte e zero visibilidade extra."); A("painel", "gato", "Gatinho de painel", 150, "plushcat:ffffff", "Fica olhando você dirigir. Sem julgar. Quase."); A("painel", "capivara", "Capivara de painel", 190, "plushcapi:ffffff", "Com uma laranja na cabeça e paz no coração.");
        A("neon", "rosa", "Neon rosa", 900, "ff4fa8", "Luz embaixo do carro. O asfalto agradece."); A("neon", "azul", "Neon azul-bebê", 900, "38d0ff", "Para chegar no encontro antes do carro chegar."); A("neon", "roxo", "Neon roxo", 900, "9a4aff", "Clima de fliperama em movimento.");
        A("tip", "canhao", "Ponteira canhão", 350, "tipbig:ffffff", "Cabe uma laranja. Não coloque uma laranja."); A("tip", "coracao", "Ponteira de coração", 420, "tipheart:ff7fb5", "Fumaça com sentimento."); A("vidro", "escuro", "Insulfilm escuro", 480, ".012,.014,.018,.80", "Vidros escurecidos. Mistério incluso."); A("vidro", "rosa", "Insulfilm rosé", 520, ".55,.10,.30,.42", "O mundo lá fora fica mais bonito.");
        A("adesivo", "akemi", "Adesivo de porta: Akemi", 450, "akemi", "Itasha nas duas portas."); A("adesivo", "aya", "Adesivo de porta: Aya", 450, "aya", "Itasha nas duas portas."); A("faixa", "branca", "Faixas de corrida brancas", 260, "f6f4ee", "Duas faixas, da ponta do capô até a tampa de trás."); A("faixa", "rosa", "Faixas de corrida rosa", 260, "ff6fae", "Dois cavalos a mais, segundo quem colou.");
    }
    static readonly Dictionary<string, Texture2D> lookPics = new Dictionary<string, Texture2D>();
    static Texture LookPic(string v)
    {
        Texture2D t; if (lookPics.TryGetValue(v, out t) && t) return t; if (Event.current != null && Event.current.type != EventType.Repaint) return null; var q = v.Split(':'); if (q.Length == 1 && !v.Contains(",") && v.Length != 6) return Girl.Poster(v, 2);
        if (CarModel.Get("extras").pieces.Exists(x => x.part == q[0])) { bool rim = q[0].StartsWith("rim"), tip = q[0].StartsWith("tip"); var g = Extra(q[0], null, new Vector3(0, -320, 0), null, KitPaint(q[1])); Kit.SetLayer(g, 20); var b = Kit.LocalBounds(g); t = PartIcon.Snap(g.transform.position + b.center, rim ? Quaternion.Euler(8, -62, 0) : tip ? Quaternion.Euler(14, 28, 0) : Quaternion.Euler(10, 20, 0), Mathf.Max(.03f, b.extents.magnitude) * 3f, 26, 384, 320); g.SetActive(false); Destroy(g); return lookPics[v] = t; }
        string hex = q[q.Length - 1]; Color c = Color.gray; if (v.Contains(",")) { var f = v.Split(','); var I = System.Globalization.CultureInfo.InvariantCulture; c = new Color(Mathf.Sqrt(float.Parse(f[0], I)), Mathf.Sqrt(float.Parse(f[1], I)), Mathf.Sqrt(float.Parse(f[2], I))); } else c = Kit.Hex(hex); bool onca = q[0] == "1", xad = q[0] == "2"; t = Kit.Tex("look" + v, 96, 80, (x, y) => { float d = new Vector2((x - .5f) * 1.2f, y - .5f).magnitude; float k = xad && (Mathf.FloorToInt(x * 6) + Mathf.FloorToInt(y * 5)) % 2 == 0 ? .12f : onca && Mathf.PerlinNoise(x * 14, y * 12) > .56f ? .25f : 1; return new Color(c.r * k, c.g * k, c.b * k, Mathf.Clamp01((.46f - d) * 24)); }) as Texture2D; return lookPics[v] = t;
    }
    /// Called every physics step from ModTick: cheap check, work only after a change.
    void LooksTick() { StyleTick(); bool o = owned && !Moto; if (looksSeen == looksVer && looksOwn == o) return; if (!o && !looksOwn) { looksSeen = looksVer; return; } looksSeen = looksVer; looksOwn = o; modsDirty = true; Dress(); Neons(); }
    void Dress()
    {
        foreach (var g in lookVis) if (g) Destroy(g); lookVis.Clear(); diceT = null; System.Func<string, string[]> V = k => { var v = Look(k); return v == null ? null : v.Split(':'); };
        var st = V("volante"); if (body.steering) { foreach (var r in body.steering.GetComponentsInChildren<MeshRenderer>(true)) if (r.transform.parent == body.steering) r.enabled = st == null; if (st != null) { var g = st[0] == "x" ? Small(st[1], st[2], body.steering, Vector3.zero) : Extra(st[0], body.steering, Vector3.zero, null, KitPaint(st[1])); lookVis.Add(g); } }
        var cp = V("capa"); body.trim.SetFloat("_CoverPat", cp == null ? -1 : float.Parse(cp[0])); if (cp != null) body.trim.SetColor("_Cover", Kit.Hex(cp[1]));
        var dc = V("espelho"); var mi = body.Part("mirIn"); if (dc != null && mi) { var dp = transform.InverseTransformPoint(mi.position) + new Vector3(0, -.045f, .012f); var g = dc[0] == "x" ? Small(dc[1], "", transform, dp) : Extra(dc[0], transform, dp, null, KitPaint(dc[1])); diceT = g.transform; lookVis.Add(g); }
        var pl = V("painel"); if (pl != null) { var sp = body.steering ? transform.InverseTransformPoint(body.steering.position) : new Vector3(-.36f, 1, .5f); var pp = new Vector3(.12f, sp.y + (def.kind == Kind.Van ? .025f : .055f), sp.z + (def.kind == Kind.Van ? .24f : .30f)); var g = pl[0] == "x" ? Small(pl[1], "", transform, pp, new Vector3(0, 14, 0)) : Extra(pl[0], transform, pp, new Vector3(0, 14, 0)); lookVis.Add(g); }
        var tp = V("tip"); if (tp != null && tp[0] != "x") lookVis.Add(Extra(tp[0], transform, new Vector3(def.rear ? 0 : def.wid * .26f, .245f + (WheelR - .29f), -def.len / 2 - .012f), null, KitPaint(tp[1])));
        var gl = Look("vidro"); if (gl != null) { var f = gl.Split(','); var I = System.Globalization.CultureInfo.InvariantCulture; body.glass.SetColor("_Color", new Color(float.Parse(f[0], I), float.Parse(f[1], I), float.Parse(f[2], I), float.Parse(f[3], I))); } else body.glass.SetColor("_Color", new Color(.055f, .085f, .08f, .30f));
        body.Stickers(style["itlay"] != "" ? null : Look("adesivo"), style["fx"] != "" ? null : Look("faixa"));
        var ne = Look("neon"); if (ne != null) { var g = Kit.Node(transform, new Vector3(0, .16f + (WheelR - .29f), def.ax), "neon"); var c = Kit.Hex(ne); var m = Kit.Glow(c, 3.2f); float x = def.wid / 2 - .13f, z = def.wb / 2 - WheelR - .12f; foreach (float s in new[] { -1f, 1f }) { Kit.Cyl(g.transform, new Vector3(s * x, 0, 0), .011f, z * 2, m, new Vector3(90, 0, 0), false, 8); Kit.Cyl(g.transform, new Vector3(0, .01f, s * (def.len / 2 - .28f)), .011f, def.wid * .6f, m, new Vector3(0, 0, 90), false, 8); var l = Kit.Lamp(g.transform, new Vector3(0, .12f, s * def.wb * .34f), c, 2.4f, 5f); l.type = LightType.Spot; l.spotAngle = 168; l.innerSpotAngle = 120; l.transform.localEulerAngles = new Vector3(90, 0, 0); l.renderMode = LightRenderMode.ForcePixel; } foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lookVis.Add(g); }
    }
    /// The dice swing with the car.
    void Swing(float dt) { if (!diceT || !driver) return; var lv = transform.InverseTransformDirection(rb.isKinematic ? Vector3.zero : rb.linearVelocity); var a = Vector3.ClampMagnitude((lv - diceV) / Mathf.Max(dt, .001f), 9); diceV = lv; float side = rb.isKinematic ? 0 : rb.angularVelocity.y * speed; diceS += (-diceA * 60 - diceS * 1.6f + side * 26 + (motor && motor.running ? Mathf.Sin(Time.time * 37) * 6 : 0)) * dt; diceA = Mathf.Clamp(diceA + diceS * dt, -50, 50); diceT.localRotation = Quaternion.Euler(Mathf.Clamp(a.z * 3, -30, 30), 0, diceA); }
}
