using System.Collections.Generic;
using UnityEngine;

/// The small things of the world (cans, bottles, food, books, tools) and the shop furniture: one mesh each, all on the printed atlas w_goods, so that a full shelf is one draw call after merging. Made by Tools/goods.py and Tools/goods_art.py.
public static class Goods
{
    static readonly Dictionary<string, Mesh> mesh = new Dictionary<string, Mesh>(); static Material mat; static bool cells;
    public static Material Mat { get { Load(); return mat; } }
    static void Load()
    {
        if (mat && mesh.Count > 0) return; mat = Kit.ModelMat("T=w_goods"); foreach (var f in new[] { "goods", "shopfit" }) { var pf = Resources.Load<GameObject>("Models/world/" + f); if (!pf) { Debug.LogError("no goods " + f); continue; } foreach (var m in pf.GetComponentsInChildren<MeshFilter>(true)) mesh[m.name] = m.sharedMesh; }
        if (cells) return; cells = true; foreach (var l in Resources.Load<TextAsset>("Text/goods").text.Split('\n')) { var q = l.Trim().Split(' '); if (q.Length == 5) { var c = System.Globalization.CultureInfo.InvariantCulture; DecorCells.Uv["w_goods/" + q[0]] = new Vector4(float.Parse(q[1], c), float.Parse(q[2], c), float.Parse(q[3], c), float.Parse(q[4], c)); } }
    }
    public static bool Has(string n) { Load(); return mesh.ContainsKey(n); }
    /// Bottom centre at pos, front to local -Z.
    public static GameObject Put(string name, Transform p, Vector3 pos, float yaw = 0, float scale = 1, bool solid = false, Vector3? euler = null)
    {
        Load(); Mesh m; if (!mesh.TryGetValue(name, out m)) { Debug.LogError("no goods item " + name); return Kit.Node(p, pos, name); }
        var g = Kit.MeshObj(p, m, mat, pos, euler ?? new Vector3(0, yaw, 0), Vector3.one * scale, name); if (solid) { var b = g.AddComponent<BoxCollider>(); b.center = m.bounds.center; b.size = m.bounds.size; } return g;
    }
    public static GameObject Put(string name, Transform p, float x, float y, float z, float yaw = 0, float scale = 1, bool solid = false) { return Put(name, p, new Vector3(x, y, z), yaw, scale, solid); }
    /// Printed board or picture from the goods atlas (quadro_*, jornal_...).
    public static GameObject Board(string cell, Transform p, Vector3 pos, float w, float h, float yaw = 0) { Load(); var n = Kit.Node(p, pos, "quadro", new Vector3(0, yaw, 0)).transform; Kit.Box(n, new Vector3(0, 0, .015f), new Vector3(w + .08f, h + .08f, .03f), Buildings.M("5b3a22", .35f), false); Deco.Pic("w_goods/" + cell, n, new Vector3(0, 0, -.006f), w, h); return n.gameObject; }

    static readonly Dictionary<string, string[]> themes = new Dictionary<string, string[]>
    {
        { "mercado", "arroz feijao acucar farinha cafe_pacote massa conserva_tomate conserva_milho sardinha oleo_soja cookie cereal leite suco pote_achoc pote_geleia pote_azeitona cookie_saco chips trovao choco".Split(' ') },
        { "farmacia", "dor vitc azia curativo xarope creme shampoo pasta_dente dor_g papel".Split(' ') }, { "bebida", "pet_guarana pet_cola garrafa_600 garrafa_cerveja cachaca vinho agua suco lata_guarana lata_cola lata_laranja".Split(' ') },
        { "bar", "cachaca garrafa_600 vinho cachaca garrafa_cerveja lata_cerveja".Split(' ') }, { "limpeza", "sabao detergente shampoo papel pasta_dente creme".Split(' ') }, { "doce", "choco balas cookie chips trovao pipoca panetone cereal".Split(' ') },
        { "oficina", "motor_1l galao spray conserva_graxa cola_tubo fusivel filtro_caixa motor_1l spray".Split(' ') }, { "turbo", "turbo_caixa filtro_caixa motor_1l spray galao turbo_caixa".Split(' ') }, { "cantina", "massa conserva_tomate vinho pote_azeitona farinha queijo oleo_soja vinho".Split(' ') },
        { "som", "radio_caixa pilha fusivel radio_caixa radio".Split(' ') }, { "igreja", "vela7 incenso biblia vela7".Split(' ') }, { "banca", "choco balas pilha caneta palito".Split(' ') }, { "flor", "adubo_saco vaso_flor vaso_flor".Split(' ') }, { "livro", "livros0 livros1 livros2 livros3 livros4 livros5 pilha0 pilha1".Split(' ') }
    };
    /// Fills one board of a shelf from x0 to x1 with groups of the same product. h = free height.
    public static void Row(Transform p, float x0, float x1, float y, float z, float h, string theme, float depth = .3f)
    {
        Load(); var s = themes[theme]; float x = x0; int guard = 0; while (x < x1 - .03f && guard++ < 60)
        {
            var id = s[Mathf.Min(s.Length - 1, (int)Town.R(0, s.Length))]; var b = mesh[id].bounds; float k = b.size.y > h ? h / b.size.y : 1; if (k < .7f || b.size.x * k > x1 - x) { if (guard > 40) break; continue; }
            int n = theme == "livro" ? 1 : b.size.x > .16f ? 2 : Town.Pick(3, 4, 5); for (int i = 0; i < n && x + b.size.x * k <= x1; i++) { Put(id, p, new Vector3(x + b.size.x * k / 2 - b.center.x * k, y, z - depth / 2 + b.size.z * k / 2 + .02f), Town.R(-4, 4), k); x += b.size.x * k + .007f; } x += .02f;
        }
    }
    /// Shop shelf with real goods. Same place and size as before: x, z centre, 14 cm floor height.
    public static Transform Shelf(Transform p, float x, float z, float yaw, float w, float h, string theme, string frame = "e6e2d8", float y0 = .14f, bool solid = true, float depth = .38f)
    {
        var n = Kit.Node(p, new Vector3(x, y0, z), "prateleira", new Vector3(0, yaw, 0)).transform; var m = Buildings.M(frame, .3f); float d = depth / 2; Buildings.Bx(n, -w / 2, w / 2, 0, h, d - .025f, d, m); foreach (float s in new[] { -w / 2, w / 2 - .035f }) Buildings.Bx(n, s, s + .035f, 0, h, -d, d - .025f, m); int L = Mathf.Max(2, Mathf.RoundToInt(h / .42f)); float st = (h - .1f) / L; Buildings.Bx(n, -w / 2 + .035f, w / 2 - .035f, 0, .08f, -d + .02f, d - .025f, m);
        for (int l = 0; l < L; l++) { float y = .08f + l * st; Buildings.Bx(n, -w / 2 + .035f, w / 2 - .035f, y, y + .022f, -d, d - .025f, m); Buildings.Bx(n, -w / 2 + .035f, w / 2 - .035f, y - .012f, y + .03f, -d - .012f, -d, Buildings.M("f7d24a", .3f)); Row(n, -w / 2 + .06f, w / 2 - .06f, y + .024f, -.02f, st - .06f, theme, depth - .05f); }
        Buildings.Bx(n, -w / 2, w / 2, h, h + .03f, -d, d, m); if (solid) { var c = n.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, h / 2, 0); c.size = new Vector3(w, h, depth); } return n;
    }
    static readonly Dictionary<string, string> kinds = new Dictionary<string, string> { { "pastel", "pastel" }, { "pao de queijo", "pdq" }, { "coxinha", "coxinha" }, { "sonho", "sonho" }, { "brigadeiro", "brigadeiro" }, { "pao", "pao" }, { "rosquinha", "rosquinha" }, { "espetinho", "espetinho" }, { "pamonha", "milho" } };
    /// Serving plate with a pile of one snack.
    public static GameObject Plate(Transform p, Vector3 pos, string kind)
    {
        Load(); string id; if (!kinds.TryGetValue(kind, out id)) id = Has(kind) ? kind : "pdq"; var g = Kit.Node(p, pos, kind); var t = g.transform; var big = mesh[id].bounds.size; Put("prato", t, Vector3.zero, 0, 2); if (big.y > .11f) { for (int i = 0; i < 4; i++) Put(id, t, new Vector3(Mathf.Cos(i * 1.57f) * .12f, .014f, Mathf.Sin(i * 1.57f) * .12f), i * 25, 1); return g; } int n = big.x > .14f ? 5 : 11; float R0 = big.x > .14f ? .09f : .15f, k = id == "pdq" ? 1.35f : id == "coxinha" ? 1.25f : 1;
        for (int i = 0; i < n; i++) { bool up = i >= (n > 5 ? 7 : 3); float a = i * (up ? 2.1f : 6.283f / (n > 5 ? 7 : 3)), r = up ? R0 * .42f : R0; Put(id, t, new Vector3(Mathf.Cos(a) * r, .018f + (up ? big.y * k * .82f : 0), Mathf.Sin(a) * r), a * 57 + 90, k); } return g;
    }
    /// Table that is laid: plates, glasses, cutlery around the centre.
    public static void Lay(Transform p, Vector3 c, int places, float r, string dish, string drink)
    {
        for (int i = 0; i < places; i++) { float a = i * 6.283f / places; var q = Kit.Node(p, c, "lugar", new Vector3(0, a * 57.3f, 0)).transform; if (dish != null) Put(dish, q, 0, 0, -r); else Put("prato", q, 0, 0, -r); Put("talheres", q, .19f, 0, -r); if (drink != null) Put(drink, q, .13f, 0, -r + .17f); } Put("guardanapo", p, c + new Vector3(.02f, 0, .04f), 20); Put("saleiro", p, c + new Vector3(-.1f, 0, .02f));
    }
}
