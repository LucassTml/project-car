using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Opening hours: every shop of the Vila and the Centro pulls its roller shutter down when its day is over.
/// A shop that a mission needs right now stays open, and nobody is ever locked in.
public class ShopHours : MonoBehaviour
{
    class H { public string word; public float a, b; public string late; }
    // word in the sign, opens, closes (past midnight = more than 24)
    static readonly H[] Table = {
        new H { word = "Padaria", a = 5, b = 20.5f, late = "A Yuki dorme cedo: o forno acorda às quatro." }, new H { word = "Bar do", a = 10, b = 26, late = "O Zé foi dormir. A sinuca também." }, new H { word = "Akemi", a = 8, b = 19, late = "A Akemi fecha às sete em ponto. O computador vende a noite toda." }, new H { word = "Borracharia", a = 7, b = 22, late = "Pneu furado de madrugada só na segunda-feira que vem. Brincadeira. Às sete." },
        new H { word = "Pet Shop", a = 8, b = 18.5f, late = "Os cachorros já jantaram e pediram silêncio." }, new H { word = "Mercadinho", a = 7, b = 21, late = "Os dois irmãos foram para casa. Separados. Brigaram pelo tomate." }, new H { word = "Lotérica", a = 8, b = 18, late = "A sorte só trabalha em horário comercial." }, new H { word = "Açaí", a = 10, b = 23, late = "Acabou o açaí. Acabou a noite também." }, new H { word = "Barbearia", a = 9, b = 19, late = "O Nelson não corta cabelo no escuro. De novo, não." }, new H { word = "Construtor", a = 7, b = 17.5f, late = "Quem acorda às cinco fecha às cinco e meia." }, new H { word = "Conveniência", a = 6, b = 24, late = "Até o mar está dormindo." },
        new H { word = "Farmácia", a = 7, b = 23, late = "Para dor de cabeça de madrugada: água e travesseiro." }, new H { word = "Turbo", a = 9, b = 19, late = "O Caio foi testar a mercadoria na serra." }, new H { word = "Cantina", a = 11, b = 23.5f, late = "A Nonna só abre quando o molho está pronto." }, new H { word = "Motors", a = 9, b = 19, late = "" }, new H { word = "Móveis", a = 9, b = 18, late = "Os sofás estão dormindo em cima deles mesmos." }, new H { word = "Flori", a = 8, b = 19, late = "Pedido de desculpas urgente? Às oito da manhã ela abre." }, new H { word = "Eletr", a = 9, b = 18, late = "O Seu Faísca desligou tudo na tomada. Tudo mesmo." }, new H { word = "Karao", a = 18, b = 27, late = "Ninguém canta bem antes das seis da tarde. Nem depois." }, new H { word = "Academia", a = 5.5f, b = 23, late = "O ferro também descansa." }, new H { word = "Surf", a = 8, b = 19, late = "O Lucas foi ver se o mar ainda está lá." }, new H { word = "Sorvet", a = 10, b = 23, late = "Os sabores também precisam dormir. No freezer." }, new H { word = "Peixaria", a = 7, b = 22, late = "O peixe acabou. O pirão também." }, new H { word = "Livraria", a = 9, b = 20, late = "As histórias estão dormindo de orelha dobrada." } };
    static H Of(string sign) { foreach (var h in Table) if (sign.Contains(h.word)) return h; return null; }
    static bool In_(H h) { float t = Game.I.hour; return t >= h.a && t < h.b || t + 24 < h.b; }
    public static string T_(float t) { t = Mathf.Repeat(t, 24); int m = Mathf.RoundToInt((t - Mathf.Floor(t)) * 60); return t == 0 ? "meia-noite" : Mathf.FloorToInt(t) + "h" + (m > 0 ? m.ToString("00") : ""); }
    /// "8h às 19h" for the map, with "fechado" when it is. Empty for anything without hours.
    public static string Text(string name) { var h = Of(name); return h == null ? "" : T_(h.a) + " às " + T_(h.b) + (In_(h) ? "" : "  •  fechado"); }
    public static bool Open(string name) { var h = Of(name); return h == null || Always || In_(h); }
    public static bool Always;   // tests, creative mode

    class Shutter { public ShopTest.Shop s; public H h; public Transform t; public MeshRenderer r; public BoxCollider c; public GameObject word; public float k = -1; public int told = -1; public bool need; }
    readonly List<Shutter> all = new List<Shutter>(); static readonly Dictionary<Transform, Shutter> of = new Dictionary<Transform, Shutter>(); float t; int turn; MaterialPropertyBlock pb; static Material mat; const float Top = 2.74f, Low = .15f; static readonly int ST = Shader.PropertyToID("_MainTex_ST");
    public static void Build() { new GameObject("ShopHours").AddComponent<ShopHours>(); }
    void OnDestroy() { of.Clear(); }
    static Material Mat { get { if (!mat) { mat = Kit.TexMat(Kit.Tex("shutter", 8, 512, (u, v) => { float s = Mathf.Repeat(v * 26, 1), l = s < .12f ? .42f : .74f + .22f * Mathf.Sin(s * Mathf.PI) - .12f * s; return new Color(l * .93f, l * .97f, l); }), .45f); mat.name = "shutter"; } return mat; } }
    Shutter Make(ShopTest.Shop s)
    {
        var h = Of(s.name); if (h == null || !s.n) return null; float w = s.w - 1.3f; var g = Kit.Node(s.n, new Vector3(0, 0, .15f), "cortina"); g.AddComponent<Apart>(); /* the areas are merged while you play: without this the curtain became part of the house, closed for ever, and its lost parts stopped all the others */ var x = new Shutter { s = s, h = h, t = g.transform }; var m = Kit.Box(g.transform, new Vector3(0, 0, 0), Vector3.one, Mat, false); x.r = m.GetComponent<MeshRenderer>(); x.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; x.t = m.transform; x.t.localScale = new Vector3(w, .01f, .03f);
        x.c = g.AddComponent<BoxCollider>(); x.c.center = new Vector3(0, (Top + Low) / 2, 0); x.c.size = new Vector3(w, Top - Low, .08f); x.c.enabled = false; x.word = Kit.Node(g.transform, new Vector3(0, 1.62f, -.022f), "aviso"); Kit.Box(x.word.transform, new Vector3(0, -.12f, 0), new Vector3(1.9f, .92f, .012f), Kit.Mat(Kit.Hex("fff4e2"), .2f), false); Kit.Text(x.word.transform, new Vector3(0, .12f, -.012f), "FECHADO", .30f, Kit.Hex("b3261c")); Kit.Text(x.word.transform, new Vector3(0, -.14f, -.012f), "aberto das " + T_(h.a), .13f, Kit.Hex("5a3a52")); Kit.Text(x.word.transform, new Vector3(0, -.36f, -.012f), "às " + T_(h.b), .13f, Kit.Hex("5a3a52"));
        Simple.On(g, () => x.k > .9f ? s.name + "  •  fechado\n" + Until(h) : null, p => Knock(x), 2.6f); of[s.n] = x; return x;
    }
    /// Is the curtain of this shop right down (nobody can look in)?
    public static bool Shut(Transform n) { Shutter x; return n && of.TryGetValue(n, out x) && x.k >= .999f; }
    /// Opening and closing hour of a shop, zero for anything without hours. State of its curtain (0 up, 1 down).
    public static Vector2 Hours(string name) { var h = Of(name); return h == null ? Vector2.zero : new Vector2(h.a, h.b); }
    public static float StateOf(Transform n) { Shutter x; return n && of.TryGetValue(n, out x) ? x.k : -1; }
    static float Wait(H h) { return Mathf.Repeat(h.a - Game.I.hour, 24); }
    static string Until(H h) { float w = Wait(h); return w < 3 && Game.I.hour + w < 24 && Game.I.hour > 4 ? "[E] Esperar abrir (" + T_(h.a) + ")" : "<color=#e2dcc8>Abre às " + T_(h.a) + "</color>   [E] Bater"; }
    static void Knock(Shutter x) { var g = Game.I; float w = Wait(x.h); if (w < 3 && g.hour + w < 24 && g.hour > 4) { g.hour = x.h.a + .02f; g.fatigue = Mathf.Min(100, g.fatigue + w * 3); g.fade = 1; g.Say("O tempo passou, e a cortina subiu.", UI.Pink); return; } Sfx.At("shutter", x.t.position, .35f, 1.3f); g.Say(x.h.late); }
    /// Does a running mission need this place now?
    static bool Needed(ShopTest.Shop s) { foreach (var r in Quests.Active) { var a = r.Target; if (a == null) continue; var q = s.n.InverseTransformPoint(a.Value); if (Mathf.Abs(q.x) < s.w / 2 + .5f && q.z > -.2f && q.z < s.od + 1.5f && q.y < 4 && q.y > -1.5f) return true; } if (Jobs.I && Jobs.I.cur != null) { var n = Npc.Find(Jobs.I.cur.girl); if (n && !n.Hidden) { var q = s.n.InverseTransformPoint(n.transform.position); if (Mathf.Abs(q.x) < s.w / 2 && q.z > 0 && q.z < s.od) return true; } } return false; }
    void Update()
    {
        var g = Game.I; if (!g || !g.player || g.title) return; float dt = Time.deltaTime; var p = g.player.transform.position; if ((t -= dt) < 0)
        {
            t = .25f; if (all.Count != ShopTest.All.Count) { for (int i = all.Count; i < ShopTest.All.Count; i++) all.Add(Make(ShopTest.All[i])); } if (all.Count > 0) { var x = all[turn++ % all.Count]; if (x != null && x.s.n) x.need = (x.s.n.position - p).sqrMagnitude < 22500 && Needed(x.s); }
        }
        foreach (var x in all)
        {
            if (x == null || !x.s.n || !x.t) continue; float d2 = (x.s.n.position - p).sqrMagnitude; if (d2 > 40000 && x.k >= 0) continue; bool open = Always || Creative.On || x.need && x.k < 1 || In_(x.h); float to = open ? 0 : 1; if (to == 1 && x.k >= 0) { /* only somebody who is really inside is let out; standing at the door changes nothing, a closed shop stays closed */ var q = x.s.n.InverseTransformPoint(p); bool near = Mathf.Abs(q.x) < x.s.w / 2 && q.y > -1 && q.y < 4; if (near && q.z > .45f && q.z < x.s.od + .3f) { to = .32f; if (x.told != g.day) { x.told = g.day; g.Say(x.s.name + " está fechando. Hora de ir.", UI.Yellow); } } else if (near && q.z > -.35f && q.z <= .45f && x.k < 1) to = Mathf.Min(x.k, .32f); } if (x.k == to) continue;
            bool first = x.k < 0 || d2 > 6400; if (first) x.k = to; else { if (x.k == 0 || x.k == 1) { Sfx.At("shutter", x.t.position, .5f, .9f); x.need = Needed(x.s); } x.k = Mathf.MoveTowards(x.k, to, dt / 2.6f); } float len = Mathf.Max(.012f, (Top - Low) * x.k); x.t.localScale = new Vector3(x.t.localScale.x, len, .03f); x.t.localPosition = new Vector3(0, Top - len / 2, 0); x.r.enabled = x.k > .01f; if (pb == null) pb = new MaterialPropertyBlock(); pb.SetVector(ST, new Vector4(1, x.k, 0, 0)); x.r.SetPropertyBlock(pb); x.c.enabled = x.k > .6f; if (x.word.activeSelf != x.k > .97f) x.word.SetActive(x.k > .97f);
        }
    }
    /// Test: state of the shutter in front of a shop (0 up, 1 down).
    public static float State(string word) { foreach (var x in of.Values) if (x.s.n && x.s.name.Contains(word)) return x.k; return -1; }
    public static Vector3 Front(string word) { foreach (var x in of.Values) if (x.s.n && x.s.name.Contains(word)) return x.s.n.TransformPoint(new Vector3(0, 0, -1.6f)); return Vector3.zero; }
}
