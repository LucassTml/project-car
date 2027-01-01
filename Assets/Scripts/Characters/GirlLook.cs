using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What Hana wears: outfit (another baked model), hair dye, gloves, and things worn on bones. Every picture and every Hana in the world follows it.
public partial class Girl
{
    class Outfit { public string model = "hana", glove = "", dyeA = "", dyeB = ""; public readonly Dictionary<string, string> on = new Dictionary<string, string>(); public Outfit Copy() { var o = (Outfit)MemberwiseClone(); return o; } }
    static readonly Outfit Look = new Outfit(); readonly List<GameObject> worn = new List<GameObject>(); static GameObject wearPf;
    static readonly Dictionary<string, string> Bones_ = new Dictionary<string, string> { { "hat", "head" }, { "eyes", "head" }, { "ears", "head" }, { "back", "upperChest" }, { "neck", "neck" } };
    /// One of the baked wearables (goggles, cap, beret, strawhat, catears, crown, helmet, glasses_round, glasses_heart, sunglasses, headphones, djphones, backpack, capybag, scarf).
    public static GameObject WearItem(string name, Transform parent) { if (!wearPf) wearPf = Resources.Load<GameObject>("Girls/wear"); var t = wearPf ? wearPf.transform.Find(name) : null; if (!t) return null; var g = Instantiate(t.gameObject, parent, false); g.name = name; return g; }
    /// Counts every change of clothes, so that mirrors know when to look again.
    public static int Dressed;
    void Dress()
    {
        Dressed++; foreach (var w in worn) if (w) { w.SetActive(false); Destroy(w); } worn.Clear(); var items = new Dictionary<string, string>(Look.on); if (!items.ContainsKey("hat") && Quem.Now.hat != "") items["hat"] = Quem.Now.hat; bool off = rends[0] && rends[0].shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        foreach (var kv in items) { var b = Bone(Bones_[kv.Key]); var g = b ? WearItem(kv.Value, b) : null; if (!g) continue; Kit.SetLayer(g, gameObject.layer); if (off) g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; worn.Add(g); }
        rends = GetComponentsInChildren<SkinnedMeshRenderer>(true).Cast<Renderer>().Concat(worn.Select(w => (Renderer)w.GetComponent<MeshRenderer>())).ToArray();
        Color a = Color.clear, h = Color.white, gl = Color.clear; if (Look.dyeA != "") { a = Kit.Hex(Look.dyeA); a.a = 1; h = Kit.Hex(Look.dyeB); } if (Look.glove != "") { gl = Kit.Hex(Look.glove); gl.a = 1; } mpb.SetColor("_HairA", a); mpb.SetColor("_HairB", h); mpb.SetColor("_Glove", gl); foreach (var r in rends) if (r) r.SetPropertyBlock(mpb); lightDirty = true;
    }
    // what a second person with the same model may wear, so that two of them never look like copies: slot:item
    static readonly Dictionary<string, string> Extra = new Dictionary<string, string> {
        { "ped01", "eyes:glasses_round,neck:scarf,hat:beret" }, { "ped02", "ears:headphones,hat:cap,eyes:glasses_round" }, { "ped03", "eyes:sunglasses,eyes:glasses_round" }, { "ped04", "hat:cap,ears:headphones,eyes:sunglasses" },
        { "ped05", "hat:strawhat,eyes:sunglasses,hat:cap" }, { "ped06", "neck:scarf" }, { "ped07", "hat:cap,ears:headphones,back:backpack" }, { "ped08", "ears:headphones,eyes:sunglasses" }, { "ped09", "eyes:sunglasses,back:backpack" },
        { "ped10", "eyes:glasses_round,neck:scarf,back:backpack" }, { "ped11", "eyes:sunglasses,ears:headphones" }, { "ped12", "hat:cap,eyes:sunglasses,back:backpack" } };
    bool accent;
    void Accent(Color c)
    {
        string l; if (accent || c == Color.white || !Extra.TryGetValue(id, out l)) return; accent = true; int h = Mathf.Abs(Mathf.RoundToInt(c.r * 97 + c.g * 53 + c.b * 31)); transform.localScale *= .965f + h % 8 * .01f; if (Gfx.Quality == 0) return;
        var a = l.Split(','); var q = a[h % a.Length].Split(':'); var b = Bone(Bones_[q[0]]); var g = b ? WearItem(q[1], b) : null; if (!g) return; if (q[0] == "back") g.transform.localPosition += Vector3.back * .012f; Kit.SetLayer(g, gameObject.layer); worn.Add(g);
        rends = rends.Concat(new[] { (Renderer)g.GetComponent<MeshRenderer>() }).ToArray(); if (far) { Far(false); Far(true); }
    }
    string bodyIs = "hana";
    /// The model behind the id "hana": the outfit for Hana herself, the only model for the others.
    static string Body { get { return Quem.Hana ? Look.model : Quem.Now.model; } } static string Model(string id) { return id == "hana" ? Body : id == "hana_base" ? "hana" : id; }
    /// Another player: every body and picture of them changes.
    public static void NewBody() { shots.Clear(); Restyle(); }
    /// Hana's outfits only fit Hana.
    public static void Wardrobe() { var suits = Cosmetics.All.Where(c => c.id.StartsWith("hana_roupa_")).ToList(); if (Quem.Hana && suits.Count == 0) Suits(); else if (!Quem.Hana) Cosmetics.All.RemoveAll(c => c.id.StartsWith("hana_roupa_")); if (Quem.Hana) foreach (var c in Cosmetics.All.Where(c => c.id.StartsWith("hana_roupa_") && Cosmetics.Worn.Contains(c.id)).ToList()) c.apply(true); }
    /// Same person, other clothes: takes the skeleton and meshes of another prefab into this object.
    void Remodel()
    {
        if (bodyIs == Body) { Dress(); return; } var pf = Resources.Load<GameObject>("Girls/" + Body); if (!pf) return; bodyIs = Body; bool off = rends[0] && rends[0].shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; for (int i = transform.childCount - 1; i >= 0; i--) { var c = transform.GetChild(i).gameObject; c.SetActive(false); c.transform.SetParent(null); Destroy(c); }
        var n = Instantiate(pf); var r = n.GetComponent<GirlRig>(); rig.boneNames = r.boneNames; rig.bones = r.bones; rig.springs = r.springs; rig.colliders = r.colliders; rig.exprs = r.exprs; rig.height = r.height; rig.age = r.age; rig.male = r.male; rig.sleepy = r.sleepy; while (n.transform.childCount > 0) n.transform.GetChild(0).SetParent(transform, false); Destroy(n); Kit.SetLayer(gameObject, gameObject.layer);
        wrench = phone = broom = brolly = glass = null; worn.Clear(); face = null; legMode = -1; feetOk = false; lod = 0; Bones(); FaceSetup(); SpringSetup(); LightSetup(); if (off) foreach (var q in rends) q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; Dress(); Fit(); Solve(1); Solve(1); Write(1, 0); SpringReset();
    }
    static void Restyle()
    {
        foreach (var k in pics.Keys.Where(k => k.Contains("hana")).ToList()) { if (pics[k]) Destroy(pics[k]); pics.Remove(k); }
        foreach (var g in FindObjectsByType<Girl>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.id == "hana" && g.rig) g.Remodel();
    }
    // ---------------------------------------------------------------- the shop's list
    static readonly Dictionary<string, Texture> shots = new Dictionary<string, Texture>();
    static Texture Trial(string key, System.Action<Outfit> put, bool full, float yaw = -16)
    {
        Texture t; if (shots.TryGetValue(key, out t) && t) return t; if (Event.current != null && Event.current.type != EventType.Repaint) return null; var was = Look.Copy(); var on = new Dictionary<string, string>(Look.on); put(Look); float hy = HeightOf("hana");
        t = full ? Shoot("hana", Pose.HandsOnHips, yaw, .53f, 4.6f, 320, 512, "Fun", 0) : Shoot("hana", key.Contains("luva") ? Pose.Shock : Pose.Idle, yaw, 1 - (key.Contains("mochila") || key.Contains("luva") ? .30f : .15f) / hy, key.Contains("mochila") ? 2 : key.Contains("luva") ? 1.9f : 1.15f, 384, 384, "Joy", 0, 24, yaw > -90); Look.model = was.model; Look.glove = was.glove; Look.dyeA = was.dyeA; Look.dyeB = was.dyeB; Look.on.Clear(); foreach (var k in on) Look.on[k.Key] = k.Value; return shots[key] = t;
    }
    static void Sell(string id, string name, string note, float price, string group, System.Action<Outfit> put, System.Action<Outfit> undo, bool full = false, float yaw = -16)
    { Cosmetics.Add(new Cosmetic { id = "hana_" + id, cat = "Hana", name = name, note = note, price = price, group = group, pic = () => Trial(id, put, full, yaw), apply = on => { if (on) put(Look); else undo(Look); Restyle(); } }); }
    static void Dyed(string id, string name, string note, string a, string b) { Sell("cabelo_" + id, name, note, 60, "hana_hair", o => { o.dyeA = a; o.dyeB = b; }, o => { o.dyeA = o.dyeB = ""; }); }
    static void Thing(string id, string name, string note, float price, string slot, string item, float yaw = -16) { Sell(id, name, note, price, "hana_" + slot, o => o.on[slot] = item, o => o.on.Remove(slot), false, yaw); }
    static void Suit(string id, string name, string note, float price) { Sell("roupa_" + id, name, note, price, "hana_outfit", o => o.model = "hana_" + id, o => o.model = "hana", true); }
    static void Suits()
    {
        Suit("classica", "Hana dos velhos tempos", "Cabelo rosa, macacão azul e uma margarida atrás da orelha. Como nas primeiras fotos.", 60); Suit("corrida", "Macacão de corrida rosa", "Número 08. Deixa você 0,3 segundo mais rápida, na sua cabeça.", 480); Suit("rosa", "Uniforme rosa da oficina", "Com o nome bordado nas costas e dois bolsos para parafuso perdido.", 260); Suit("jaqueta", "Jaqueta de colegial VRUM", "Couro nas mangas, estrela nas costas, atitude no meio.", 320); Suit("verao", "Vestido de girassol", "Para o dia em que o carro quebrado é problema de outra pessoa.", 190); Suit("moletom", "Moletom MIAU", "Tão macio que o Caramelo vai querer dormir nele.", 170);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Shop()
    {
        shots.Clear(); Look.model = "hana"; Look.glove = Look.dyeA = Look.dyeB = ""; Look.on.Clear();
        Suits();
        Dyed("rosa", "Tinta de cabelo: rosa-chiclete", "A cor de quem não tem medo de graxa.", "a83262", "ffdbe8"); Dyed("azul", "Tinta de cabelo: azul-piscina", "Sai com a chuva. Mentira, não sai.", "1a3a8a", "8ad8ff"); Dyed("menta", "Tinta de cabelo: menta", "Refresca só de olhar.", "1a6a5a", "b0ffe0"); Dyed("preto", "Tinta de cabelo: preto-asfalto", "Combina com qualquer mancha de graxa.", "14121c", "5a566e"); Dyed("loiro", "Tinta de cabelo: loiro-farol", "Visível a duzentos metros.", "9a6420", "fff0b0"); Dyed("lilas", "Tinta de cabelo: lilás", "A cor do céu depois do expediente.", "4a2a8a", "e0c0ff");
        Thing("bone", "Boné da oficina", "A aba esconde a cara de quem esqueceu de apertar o bujão.", 45, "hat", "cap"); Thing("boina", "Boina rosa", "Très chic, très graxa.", 70, "hat", "beret"); Thing("palha", "Chapéu de palha", "Homologado para praia e festa junina.", 38, "hat", "strawhat"); Thing("orelhas", "Tiara de gatinha", "Ouve barulho de rolamento a três quarteirões.", 55, "hat", "catears"); Thing("coroa", "Coroa da pista", "Para quem ganhou a Liga ou pelo menos o bolão.", 350, "hat", "crown");
        Thing("oculos", "Óculos redondos", "Aumenta a inteligência aparente em 40%.", 60, "eyes", "glasses_round"); Thing("coracao", "Óculos de coração", "Tudo fica cor-de-rosa. Até o orçamento.", 65, "eyes", "glasses_heart"); Thing("escuros", "Óculos escuros", "Ninguém vê você dormindo na recepção.", 80, "eyes", "sunglasses"); Thing("fone", "Fone Station", "J-pop sem parar, chefe sem ouvir.", 120, "ears", "headphones");
        Thing("mochila", "Mochila rosa", "Cabe um alternador e um lanche. Já testamos.", 90, "back", "backpack", 150); Thing("mochila_capi", "Mochila de capivara", "Ela carrega suas coisas e está em paz com isso.", 160, "back", "capybag", 150);
        Sell("luva_rosa", "Luvas cor-de-rosa", "Protegem a mão e o esmalte.", 28, "hana_gloves", o => o.glove = "ff8fc0", o => o.glove = ""); Sell("luva_preta", "Luvas de piloto", "Aderência total no volante e no pastel.", 48, "hana_gloves", o => o.glove = "26262e", o => o.glove = "");
    }
}
