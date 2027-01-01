using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// Furniture, prints and signs of the shops of version 13: one mesh per thing, all on the atlas w_loja13, so that a whole shop is one or two meshes after merging. Made by Tools/loja13_art.py, loja13_models.py and loja13_signs.py.
public static class Kit13
{
    static readonly Dictionary<string, Mesh> mesh = new Dictionary<string, Mesh>(); static readonly HashSet<string> files = new HashSet<string>(); static readonly Dictionary<string, Vector4> uv = new Dictionary<string, Vector4>(); static readonly Dictionary<string, Mesh> card = new Dictionary<string, Mesh>(); static Material mat; const float g = .14f;
    public static Material Mat { get { if (!mat) { mat = Kit.ModelMat("T=w_loja13"); if (uv.Count == 0) foreach (var l in Resources.Load<TextAsset>("Text/loja13").text.Split('\n')) { var q = l.Trim().Split(' '); if (q.Length == 5) uv[q[0]] = new Vector4(F(q[1]), F(q[2]), F(q[3]), F(q[4])); } } return mat; } }
    static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    static Mesh Get(string n) { string f = n.StartsWith("placa_") ? "signs13" : "shopkit13"; if (files.Add(f) || mesh.TryGetValue(n, out var was) && !was) { var pf = Resources.Load<GameObject>("Models/world/" + f); if (!pf) { Debug.LogError("no model file " + f); return null; } foreach (var m in pf.GetComponentsInChildren<MeshFilter>(true)) mesh[m.name] = m.sharedMesh; } Mesh r; return mesh.TryGetValue(n, out r) ? r : null; }
    public static bool Has(string n) { return Get(n) != null; }
    static Material lamp, glass; static Material LampM { get { return lamp ? lamp : lamp = Kit.Glow(Kit.Hex("ffe9c4"), 1.25f); } } static Material GlassM { get { return glass ? glass : glass = Kit.Glass(new Color(.55f, .66f, .72f, .13f)); } }
    /// The boards hang in the shade of the eaves all day: a little light of their own keeps the paint readable, and the names can be read at night.
    static Material sign; static Material SignM { get { if (!sign) { sign = new Material(Mat) { name = "letreiros13" }; sign.SetColor("_Emission", new Color(.42f, .41f, .39f)); } return sign; } }
    /// Bottom centre at pos, front to local -Z. Parts that shine or are glass come along as own meshes.
    public static GameObject Put(string n, Transform p, Vector3 pos, float yaw = 0, float scale = 1, bool solid = false, Material glow = null)
    {
        var m = Get(n); if (!m) { Debug.LogError("no shop thing " + n); return Kit.Node(p, pos, n); } var o = Kit.MeshObj(p, m, n.StartsWith("placa_") ? SignM : Mat, pos, new Vector3(0, yaw, 0), Vector3.one * scale, n);
        var e = Get(n + "_e"); if (e) Kit.MeshObj(o.transform, e, glow ? glow : LampM, Vector3.zero, null, null, n + "_e"); e = Get(n + "_g"); if (e) Kit.MeshObj(o.transform, e, GlassM, Vector3.zero, null, null, n + "_g");
        if (solid) { var b = o.AddComponent<BoxCollider>(); b.center = m.bounds.center; b.size = m.bounds.size; } return o;
    }
    /// A list of things: "name x z yaw height scale; ...". Height above the floor. @name = small goods (Goods), #cell = printed poster of the given height at a wall (#cell x z yaw y size), ~name = no collider. Everything big that stands on the floor is solid.
    public static void Set(Transform r, string list)
    {
        foreach (var l in list.Split(';'))
        {
            var q = l.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (q.Length < 3) continue; string n = q[0]; float x = F(q[1]), z = F(q[2]), yaw = q.Length > 3 ? F(q[3]) : 0, y = q.Length > 4 ? F(q[4]) : 0, s = q.Length > 5 ? F(q[5]) : 1; var at = new Vector3(x, g + y, z);
            if (n[0] == '#') { Pic(n.Substring(1), r, at, yaw, s); continue; } bool soft = n[0] == '~'; if (soft) n = n.Substring(1); if (n[0] == '@') { Goods.Put(n.Substring(1), r, at, yaw, s); continue; }
            var m = Get(n); Put(n, r, at, yaw, s, !soft && y < .3f && m && m.bounds.size.y * s > .42f && m.bounds.min.y * s + y < .5f);
        }
    }
    /// Printed card with a frame; h = height.
    public static void Pic(string cell, Transform p, Vector3 pos, float yaw, float h, string frame = "4a2c1a")
    {
        var mt = Mat; Vector4 u; if (!uv.TryGetValue(cell, out u)) { Debug.LogError("no print " + cell); return; } Mesh m; if (!card.TryGetValue(cell, out m) || !m) { var b = new MB(); b.Quad(new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0), Vector3.back, new Vector2(u.x, u.y), new Vector2(u.z, u.y), new Vector2(u.z, u.w), new Vector2(u.x, u.w)); for (int i = 0; i < 4; i++) b.c.Add(new Color32(255, 255, 255, 255)); card[cell] = m = b.Mesh(); }
        float w = h * (u.z - u.x) / (u.w - u.y); var n = Kit.Node(p, pos, "cartaz", new Vector3(0, yaw, 0)).transform; if (frame != null) Kit.Box(n, new Vector3(0, 0, .014f), new Vector3(w + .06f, h + .06f, .026f), Buildings.M(frame, .35f), false); Kit.MeshObj(n, m, mt, new Vector3(0, 0, -.005f), null, new Vector3(w, h, 1), "impresso");
    }
    /// Bare print of a given size (painted shutter).
    public static void Print(string cell, Transform p, Vector3 pos, float w, float h, float yaw = 0) { Pic(cell, p, pos, yaw, h, null); var t = p.GetChild(p.childCount - 1).GetChild(0); t.localScale = new Vector3(w, h, 1); }

    // ---------- shelves that carry goods ----------
    /// Shelf island seen from both sides.
    public static void Island(Transform r, string kind, float x, float z, float yaw, string a, string b)
    {
        var n = Put(kind, r, new Vector3(x, g, z), yaw, 1, true).transform; for (int s = 0; s < 2; s++) { var t = Kit.Node(n, Vector3.zero, "lado", new Vector3(0, s * 180, 0)).transform; for (int i = 0; i < 4; i++) { float d = i == 0 ? .36f : .30f; Goods.Row(t, -.95f, .95f, .146f + i * .3f, -(d / 2 + .02f), .25f, s == 0 ? a : b, d - .05f); } }
    }
    /// High shelf at a wall. th: up to five themes from the bottom, a word with + is a printed pack (fardo_a ...).
    public static void Wall(Transform r, float x, float z, float yaw, params string[] th)
    {
        var n = Put("estante_parede", r, new Vector3(x, g, z), yaw, 1, true).transform; for (int i = 0; i < 5; i++) { string t = th[i % th.Length]; float d = i == 0 ? .36f : .30f, y = .146f + i * .38f, c = .2f - d / 2; if (t[0] == '+') { foreach (float q in new[] { -.6f, .3f }) Put(t.Substring(1), n, new Vector3(q + .05f, y, c), 0, 1); } else Goods.Row(n, -1.04f, 1.04f, y, c, .33f, t, d - .05f); }
    }
    static readonly Dictionary<string, Material> floors = new Dictionary<string, Material>();
    /// Chequered tiles, m metres for four tiles in a row.
    public static Material Tiles(string a, string b, float m = 1.2f) { Material r; string k = a + b; if (floors.TryGetValue(k, out r) && r) return r; Color A = Kit.Hex(a), B = Kit.Hex(b); r = Kit.TexMat(Kit.Tex("lad" + k, 128, 128, (u, v) => { float x = Mathf.Repeat(u * 4, 1), y = Mathf.Repeat(v * 4, 1); if (Mathf.Min(x, y) < .035f) return new Color(.42f, .40f, .37f); float n = .94f + .10f * Town.TN(u, v, 9, 0); return ((int)(u * 4) + (int)(v * 4)) % 2 == 0 ? A * n : B * n; }), .6f); Town.Planar[r] = m; return floors[k] = r; }

    // ---------- fronts ----------
    /// Fixed glazing beside the door: steel or wooden bars, low wall of tiles. Thin, it takes no room inside.
    public static void Glazing(Transform n, float x0, float x1, string bar, Material low, float sill = .55f)
    {
        var f = Buildings.M(bar, .4f, .2f); float w = x1 - x0; Buildings.Bx(n, x0, x1, g, g + sill, .03f, .125f, low); Buildings.Bx(n, x0 - .02f, x1 + .02f, g + sill, g + sill + .05f, .0f, .128f, f); Buildings.Bx(n, x0, x1, 2.62f, 2.7f, .04f, .125f, f); Buildings.Bx(n, x0, x1, 2.1f, 2.15f, .045f, .12f, f); int k = Mathf.Max(1, Mathf.RoundToInt(w / 1.25f)); for (int i = 0; i <= k; i++) { float x = Mathf.Lerp(x0 + .03f, x1 - .03f, i / (float)k); Buildings.Bx(n, x - .03f, x + .03f, g + sill + .05f, 2.62f, .04f, .125f, f); }
        Buildings.Bx(n, x0 + .05f, x1 - .05f, g + sill + .05f, 2.62f, .078f, .086f, GlassM); Deco.Col(n, new Vector3((x0 + x1) / 2, 1.38f, .08f), new Vector3(w, 2.5f, .1f));
    }
    /// Rails of the curtain, folded gates, a worn metal strip on the threshold, open door leaves.
    public static void Doorway(Transform n, float w, string leaf = null, float gap = 1.1f, bool gates = false)
    {
        float e = w / 2 - .66f; foreach (int s in new[] { -1, 1 }) { Put("trilho", n, new Vector3(s * (e - .04f), g, .2f), 0, 1); if (gates) Put("grade_dobrada", n, new Vector3(s * (e - .12f), g, .27f), s > 0 ? 180 : 0, 1); if (leaf != null) { var h = Kit.Node(n, new Vector3(s * gap, g, .2f), "folha", new Vector3(0, s > 0 ? -98 : 98 + 180, 0)).transform; Put(leaf, h, new Vector3(s > 0 ? .45f : -.45f, 0, 0), 0, 1); } }
        Buildings.Bx(n, -e, e, g, g + .016f, .0f, .3f, Buildings.M("8b9196", .45f, .7f));
    }

    // ---------- signs ----------
    static readonly string[] signs = { "Padaria:padaria:ffe6a8:75", "Bar do:bar:7c2420:68", "Ipê:ipe:1f5a56:215", "Akemi:akemi:f0b830:52", "Borracharia:borracharia:f0b830:68", "Barbearia:barbearia:28548c:68", "Dois Irmãos:irmaos:efe3c4:75", "Boa Sorte:loterica:f2d23a:215", "Açaí:acai:b8d84a:52", "Pet Shop:pet:ffe6a8:75", "Construtor:construtor:efe3c4:68", "do Mar:convmar:efe3c4:215", "Surf:surf:1f5a56:75", "Sorvet:sorveteria:2f8f83:52", "Peixaria:peixaria:efe3c4:75", "Maré:mare:efe3c4:68", "Farmácia:farmacia:2f6f4f:215", "Turbo:turbo:ffb070:90", "Cantina:cantina:ffe6a8:75", "Móveis:moveis:dcc48a:52", "Flori:flori:efe3c4:75", "Eletr:eletronica:f0b830:90", "Karao:karaoke:ffd84d:90", "Academia:academia:f0b830:52", "Livraria:livraria:ffe6a8:75",
        "Mão Fria:maofria:efe3c4:215", "Tesoura:tesoura:7c2420:52", "Cacá:caca:f0b830:75", "Chan:chan:f0b830:68", "Ótica:otica:28548c:52", "Zuzu:zuzu:efe3c4:75", "Xerox:xerox:efe3c4:68", "Papelaria:papelaria:e2702a:90" };
    static readonly Dictionary<string, string> tube = new Dictionary<string, string> { { "turbo", "ff7a1f" }, { "eletronica", "ffd23a" }, { "karaoke", "5fd0ff" }, { "papelaria", "ff8a3a" } };
    /// The built sign of a shop; false if there is none (then the old board is used).
    public static bool Sign(Transform n, string name, string sub, float w, float y = 2.98f, float z = 0, float k = 1)
    {
        foreach (var l in signs) { var q = l.Split(':'); if (!name.Contains(q[0])) continue; string id = "placa_" + q[1]; if (!Has(id)) return false; string gl; Put(id, n, new Vector3(0, y, z), 0, k, false, tube.TryGetValue(q[1], out gl) ? Kit.Glow(Kit.Hex(gl), 1.9f) : null); if (sub != null) ValeLife.Fit(Kit.Text(n, new Vector3(0, y + .235f * k, z - F(q[3]) / 1000 * k - .006f), sub, Mathf.Min(.2f, (w - 1.4f) * .9f / (Mathf.Max(sub.Length, Lang.T(sub).Length) * .56f)), Kit.Hex(q[2]), null, TextAnchor.MiddleCenter, FontStyle.Normal), (w - 1.4f) * k).characterSize *= k; return true; }
        return false;
    }
}
