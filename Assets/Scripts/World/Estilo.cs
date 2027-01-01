using System;
using System.Collections.Generic;
using UnityEngine;

/// The five looks of the workshop (see Core/Look.cs): sign over the door, wall paint, floor, office furniture, decoration and lamps. Walls and floor keep their meshes and only change paint; everything else is built anew when `Look.Changed` fires.
public static class Estilo
{
    public static Material Wall, Low, Trim, Back, Skirt, Floor; public static readonly List<Vector3> Fern = new List<Vector3>(), Tubes = new List<Vector3>(); public static Transform Pc, Chair;
    static Transform st, dyn, sk, live; static bool hooked; static string built = "";
    static Material M(string h, float s = .3f, float m = 0) { return Kit.Mat(Kit.Hex(h), s, m); }
    static Material P(string tex, float scale, string tint, float k = 1, float smooth = 1, float bump = 1, float sat = 1) { return Kit.Pbr(tex, scale, Kit.Hex(tint) * k, smooth, bump, sat); }

    // ---------- paint ----------
    /// Called before the walls are made: gives them materials of their own.
    public static void Mats() { EstiloCasa.Prune(); Fern.Clear(); Tubes.Clear(); Wall = Copy("wall"); Low = Copy("low"); Back = Copy("back"); Trim = Copy("trim"); Skirt = Copy("skirt"); Floor = Deco.FloorMat("concrete_floor_worn_001", "w_mec", 2.6f, Color.white); Paint(); }
    static Material Copy(string n) { return new Material(P("painted_plaster_wall", 3, "ffffff")) { name = "estilo_" + n }; }
    static void Put(Material m, Material from) { string n = m.name; m.shader = from.shader; m.CopyPropertiesFromMaterial(from); m.name = n; }
    static readonly Dictionary<string, Material> floors = new Dictionary<string, Material>();
    static void Ground(string surface, string over, float metres, Color tint, float smooth, float bump, float sat)
    {
        // only the overlay in use stays in memory
        foreach (var f in floors.Values) if (f) { foreach (var t in new[] { "_Over", "_Mask" }) UnityEngine.Object.Destroy(f.GetTexture(t)); UnityEngine.Object.Destroy(f); } floors.Clear(); var m = floors[over] = Deco.FloorMat(surface, over, metres, tint, smooth, bump, sat); Put(Floor, m);
    }
    static void Paint()
    {
        switch (Look.Id)
        {
            case "corrida": Put(Wall, P("painted_plaster_wall", 3, "f7f1e0", 1.6f, .7f, 1.2f, .1f)); Put(Low, P("painted_plaster_wall", 2.4f, "7cc0dc", 1.35f, 1.6f, .8f, 0)); Put(Back, P("painted_brick", 2.2f, "f4eedd", 1.55f, .8f, 1.2f, .1f)); Put(Trim, M("ef7a26", .45f)); Put(Skirt, M("1d3b52", .4f)); Ground("concrete_floor_worn_001", "w_corrida", 2.6f, Kit.Hex("dfe4e4") * 1.55f, 1.6f, .6f, .15f); break;
            case "rua": Put(Wall, P("concrete_wall_006", 3.2f, "8d92a2", 1.25f, .8f, 1.1f, .25f)); Put(Low, P("painted_plaster_wall", 2.4f, "23262f", 1.2f, 1.5f, 1, 0)); Put(Back, P("painted_brick", 2.2f, "5a5e6b", 1.1f, .9f, 1.3f, .1f)); Put(Trim, M("d8322a", .5f)); Put(Skirt, M("101216", .3f)); Ground("concrete_floor_worn_001", "w_rua", 2.6f, Kit.Hex("8a8d96") * 1.25f, 1.7f, .8f, .3f); break;
            case "limpa": Put(Wall, P("painted_plaster_wall", 3, "f6f8f9", 1.7f, .8f, .5f, 0)); Put(Low, P("painted_plaster_wall", 2.4f, "b9c3c9", 1.45f, 1.9f, .4f, 0)); Put(Back, P("painted_brick", 2.2f, "f8fafb", 1.65f, .9f, .8f, 0)); Put(Trim, M("35a0b0", .6f)); Put(Skirt, M("4a555c", .5f)); Ground("white_plaster_rough_01", "w_limpa", 5f, Color.white, 1, 0, 1); Floor.mainTexture = Kit.Tex("epoxi_d", 64, 64, (u, v) => Kit.Hex("a9b2b7") * (.97f + .06f * Kit.Hex("808080").r * Kit.Noise(u * 5, v * 5))); Floor.SetTexture("_BumpMap", null); Floor.SetTexture("_Arm", Kit.Tex("epoxi_arm", 8, 8, (u, v) => new Color(1, .16f, 0))); break;
            case "kawaii": Put(Wall, P("painted_plaster_wall", 3, "fff3df", 1.6f, .7f, 1.2f, .1f)); Put(Low, P("painted_plaster_wall", 2.4f, "4fb0bc", 1.15f, 1.5f, 1, 0)); Put(Back, P("painted_brick", 2.2f, "fff0da", 1.5f, .8f, 1.2f, .12f)); Put(Trim, M("ffd84d", .35f)); Put(Skirt, M("1f4c55", .3f)); Ground("concrete_floor_worn_001", "w_shop", 2.6f, Kit.Hex("e2dcd2") * 1.4f, 1.3f, .8f, .4f); break;
            default: Put(Wall, P("painted_plaster_wall", 3, "efe4c4", 1.45f, .7f, 1.3f, .25f)); Put(Low, P("long_white_tiles", 1.6f, "8fbaa4", 1.2f, 1.2f, 1, .15f)); Put(Back, P("painted_brick", 2.2f, "ece2c6", 1.4f, .8f, 1.3f, .2f)); Put(Trim, M("6b3f22", .45f)); Put(Skirt, M("33443d", .35f)); Ground("concrete_floor_worn_001", "w_mec", 2.6f, Kit.Hex("d8d0c2") * 1.3f, 1.4f, .9f, .45f); break;
        }
    }

    // ---------- the changing things ----------
    public static void Build(Transform st_, Transform dyn_) { st = st_; dyn = dyn_; sk = live = null; built = ""; Estilos.Persist(); Quem.Persist(); if (!hooked) { hooked = true; Look.Changed += () => { if (dyn) Apply(); }; } Apply(); }
    static void Apply()
    {
        if (built == Look.Id) return; if (built != "" || Look.Id != "mecanica") Paint(); built = Look.Id; foreach (var o in new[] { sk, live }) if (o) { o.gameObject.SetActive(false); UnityEngine.Object.Destroy(o.gameObject); }
        sk = Kit.Node(st.parent, Vector3.zero, "workshop_style").transform; live = Kit.Node(dyn, Vector3.zero, "style").transform; foreach (var t in new[] { Pc, Chair }) for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.SetActive(false); c.transform.SetParent(null); UnityEngine.Object.Destroy(c); }
        Common(); switch (Look.Id) { case "corrida": Corrida(); break; case "rua": Rua(); break; case "limpa": Limpa(); break; case "kawaii": Kawaii(); break; default: Mecanica(); break; }
        Town.Merge(sk, 0); OwnMesh.Adopt(sk); Lamps(); if (Boot.Ready) Gfx.RefreshProbes(true); EstiloCasa.Refresh();
    }
    /// Other places that follow the style (house, garage).
    public static event Action Again;

    /// Replaces the pinks and lilacs of a model by three colours of the style: strong, pale, lilac. Lit parts get the colour `lit`.
    public static GameObject Tone(GameObject g, string strong, string pale, string lilac, string lit = null)
    {
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
        {
            var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i]) continue; string n = ms[i].name; if (!n.StartsWith("mmC=") || n.Length < 10) continue; float h, s, v; Color.RGBToHSV(Kit.Hex(n.Substring(4, 6)), out h, out s, out v); h *= 360; bool glow = n.Contains(";e="); if (glow && lit != null) { ms[i] = Kit.Glow(Kit.Hex(lit), 1.6f); continue; } if (glow || s < .035f || v < .3f || h < 250 || h > 352) continue;
                string to = h < 290 ? lilac : s > .3f ? strong : pale; ms[i] = Kit.ModelMat("C=" + to + n.Substring(10).Replace("mm", ""));
            }
            r.sharedMaterials = ms;
        }
        return g;
    }
    static GameObject V(string name, float x, float y, float z, float yaw = 0, float scale = 1) { return Kit.Model("Models/" + name, sk, new Vector3(x, y, z), yaw, scale); }
    static void Pic(string cell, float x, float y, float z, float w, float h, float yaw = 0, float tilt = 0) { Deco.Pic(cell, sk, new Vector3(x, y, z), w, h, new Vector3(0, yaw, tilt)); }
    /// Framed print.
    static void Print(string cell, float x, float y, float z, float w, float h, float yaw, string frame) { var n = Kit.Node(sk, new Vector3(x, y, z), "quadro", new Vector3(0, yaw, 0)).transform; Kit.Box(n, new Vector3(0, 0, .002f), new Vector3(w + .05f, h + .05f, .018f), M(frame, .4f), false); Deco.Pic(cell, n, new Vector3(0, 0, -.0125f), w, h); }
    static void Board(string cell) { Deco.Slab(sk, new Vector3(-7.1f, 3.66f, 7.8f), new Vector3(3.0f, 4.86f, 7.92f), M("1d2024", .3f), false); Pic(cell, -2.05f, 4.26f, 7.794f, 10.06f, 1.17f); }
    static void Side(string cell, string frame) { Kit.Box(sk, new Vector3(6.2f, 3.42f, 7.875f), new Vector3(1.98f, .96f, .03f), M(frame, .4f, .3f), false); Pic(cell, 6.2f, 3.42f, 7.856f, 1.90f, .886f); }

    static void Common()
    {
        string id = Look.Id; bool cute = id == "kawaii";
        foreach (var p in Tubes) if (id == "limpa") { V("v_ledbar", p.x, 3.72f, p.z, p.x > 5 ? 90 : 0); if (p.x < 5) V("v_ledbar", p.x + 1.7f, 3.72f, p.z); } else Deco.Put("tubelight", sk, p, p.x > 5 ? 90 : 0);
        if (id != "rua") foreach (var q in Fern) Deco.Put("samambaia", sk, q, q.x * 60);
        string[] c = id == "corrida" ? new[] { "ef7a26", "7fc3dd", "f4f0e2" } : null; if (id == "mecanica" || cute) c = new[] { "119a4c", "f7d21e", "1c4fb0", "f4f4ee" };
        if (c != null) { Deco.Bunting(sk, new Vector3(-8.9f, 4.4f, 9.2f), new Vector3(0, 4.45f, 12), .35f, .3f, c); Deco.Bunting(sk, new Vector3(0, 4.45f, 12), new Vector3(8.9f, 4.4f, 9.2f), .35f, .3f, c); Deco.Bunting(sk, new Vector3(-8.9f, 4.4f, 18), new Vector3(8.9f, 4.4f, 15), .5f, .3f, c); }
        // tools that were pink: painted steel of the style
        string st1 = id == "corrida" ? "ef7a26" : id == "rua" ? "2a5fc4" : id == "limpa" ? "7d8a92" : "a03a26", st2 = id == "corrida" ? "f4ecd8" : id == "limpa" ? "dfe4e6" : "c9bfa6";
        var es = Deco.Put("engine_stand", sk, new Vector3(5.2f, 0, 15.2f)); var cr = Deco.Put("creeper", sk, new Vector3(-2.0f, .01f, 14.9f), 12); if (!cute) { Tone(es, st1, st2, "6d737a"); Tone(cr, id == "limpa" ? "35a0b0" : id == "corrida" ? "1d3b52" : "3a3230", "2b2b2d", "6d737a"); }
        // counter: the clipboard of the model looked exactly like Vovô's letter, which lies right beside it, so it is taken off
        var ct = Deco.Put("counter", sk, new Vector3(6.1f, .01f, 10.8f)); foreach (var r in ct.GetComponentsInChildren<MeshRenderer>()) { var mn = r.sharedMaterial ? r.sharedMaterial.name : ""; if (mn.Contains("d8a878") || mn.Contains("fdfdf6") || mn.Contains("2456b8")) UnityEngine.Object.DestroyImmediate(r.gameObject); }
        var pg = Deco.Put("pegboard", sk, new Vector3(-4.3f, 1.88f, 21.89f)); if (!cute) { Tone(pg, "d8a02c", "e8dcc0", "6d737a"); Tone(ct, "c8862a", "e8dcc0", "3a4a50"); string cb = id == "corrida" ? "4f9dbd" : id == "rua" ? "2a2d34" : id == "limpa" ? "dfe4e6" : "4f6b5c"; foreach (var h in new[] { "2a8a92", "3aa6ac" }) Recolor(ct, h, cb); }
        // workplace: computer, chair, desk, fridge
        var pc = Deco.Put("pc", Pc, Vector3.zero); var fr = Deco.Put("minifridge", sk, new Vector3(5.0f, .02f, 21.6f)); var no = Deco.Put("notice", sk, new Vector3(7.85f, 2.2f, 21.86f), 0, 1.05f);
        if (cute) { var wall = Girl.Poster("mika", 0); Screen(wall ? wall : null, .55f, .4f); return; }
        Screen(Resources.Load<Texture2D>("Pic/xp_wall"), 1, 0);
        switch (id)
        {
            case "corrida": Tone(pc, "1d3b52", "d9d3c2", "7fc3dd", "ff9a4a"); Tone(fr, "ef7a26", "f4ecd8", "1d3b52"); Tone(no, "8a5a33", "f4ecd8", "7fc3dd"); break;
            case "rua": Tone(pc, "26282e", "3a3e48", "4a5060", "ff4a3a"); Tone(fr, "1c1e24", "2a2d36", "3a3e48"); Tone(no, "3a3e48", "d8dade", "5a6272"); break;
            case "limpa": Tone(pc, "c3cacf", "e4e9eb", "9aa4aa", "57d8ea"); Tone(fr, "dfe4e6", "eef1f2", "9aa4aa"); Tone(no, "9aa4aa", "f4f6f7", "35a0b0"); break;
            default: Tone(pc, "b3aa90", "d2c8ac", "8a8272", "8fd08a"); Tone(fr, "d8cfb4", "e6dec6", "8a8272"); Tone(no, "7d5638", "f3efe2", "9cc3bd"); break;
        }
    }
    static void Screen(Texture t, float tile, float off) { var m = t ? Kit.TexMat(t, .7f, new Vector2(1, tile), Color.black, Color.white * .9f) : Kit.Glow(Kit.Hex("7fd6ff"), 1); m.mainTextureOffset = new Vector2(0, off); Kit.Card(Pc, new Vector3(0, .335f, -.1885f), new Vector2(.345f, .262f), m); }
    /// Floor of the office corner with a border, and the wall behind the desk.
    static void Corner(Material floor, string border, Material wall, string ledge)
    {
        Kit.Box(sk, new Vector3(6.98f, .016f, 19.55f), new Vector3(3.95f, .014f, 4.75f), floor, false); Kit.Box(sk, new Vector3(5, .018f, 19.55f), new Vector3(.05f, .02f, 4.75f), M(border, .4f), false); Kit.Box(sk, new Vector3(6.98f, .018f, 17.18f), new Vector3(3.95f, .02f, .05f), M(border, .4f), false);
        var room = new Bounds(); room.SetMinMax(new Vector3(-9, .01f, 8.1f), new Vector3(9, 4.58f, 21.9f)); if (wall) { Deco.Slab(sk, new Vector3(4.55f, 1.2f, 21.875f), new Vector3(8.99f, 2.9f, 21.9f), wall, false, room); Kit.Box(sk, new Vector3(6.77f, 2.91f, 21.87f), new Vector3(4.44f, .04f, .05f), M(ledge, .4f), false); }
    }
    static void Drums()
    {
        Deco.Prop("Barrel_01", sk, new Vector3(2.15f, .01f, 21.45f), 20, 1, true); Deco.Prop("barrel_03", sk, new Vector3(2.85f, .01f, 21.4f), 130, .95f, true); Deco.Prop("oil_tin", sk, 2.15f, .89f, 21.45f, 30); Deco.Prop("can_rusted", sk, 2.95f, .9f, 21.4f); Deco.Prop("plastic_jerrycan", sk, 2.55f, .01f, 20.85f, 30); Deco.Prop("ladder_sectioned_01", sk, 3.6f, .01f, 21.72f).transform.localEulerAngles = new Vector3(5, 0, 0); Extinguisher(4.0f);
    }
    static void Extinguisher(float x) { Deco.Prop("korean_fire_extinguisher_01", sk, x, .9f, 21.8f, 0, .8f); }

    // ---------- what Vovô left ----------
    static void Mecanica()
    {
        V("v_frame", -2.05f, 4.30f, 7.822f, 0, 1.1f); Pic("v_sign/mec", -2.05f, 4.30f, 7.816f, 10.1f, 1.2f); Side("v_sign/mec2", "3f4648");
        Corner(P("herringbone_parquet", 1.6f, "c9a883", 1.05f, .8f), "5a3a22", P("wooden_planks", 1.9f, "8a6a4a", .95f, .7f, 1, .7f), "5a3a22");
        V("v_mesa", 7.6f, .02f, 21.42f); Kit.Model("Models/v_cadeira", Chair, Vector3.zero); Deco.Prop("sofa_02", sk, new Vector3(8.48f, .025f, 18.6f), 90, 1.02f); V("v_arquivo", 8.64f, .02f, 20.35f, 90); V("v_armario", 8.66f, .01f, 9.45f, 90); V("v_ventilador", 5.35f, .025f, 20.6f, 35);
        Kit.Box(sk, new Vector3(7.0f, .027f, 18.7f), new Vector3(1.9f, .008f, 2.3f), Rug(), false);
        Deco.Prop("coffee_table_round_01", sk, 7.05f, .03f, 18.6f, 0, .55f); V("v_quadrado", 7.1f, .318f, 18.62f, 20); Pic2("w_signs/jornal", 6.92f, .318f, 18.42f, 40); Drums();
        Deco.Prop("modified_thermos", sk, 5.72f, 1.057f, 10.95f, 30); V("v_quadrado", 5.45f, 1.058f, 10.75f, 80, .8f);
        // prints and enamel plates, the way they pile up in forty years
        Print("v_deco/ad_fusca", 2.12f, 2.15f, 21.875f, .84f, 1.18f, 0, "5a3a22"); Print("v_deco/ad_opala", 3.12f, 2.15f, 21.875f, .84f, 1.18f, 0, "5a3a22"); Pic("w_signs/hexa", 1.15f, 2.72f, 21.88f, .9f, .3f);
        Print("v_deco/ad_kombi", -8.98f, 2.05f, 18.62f, .76f, 1.07f, -90, "3a3f38"); Pic("v_deco/calend", -8.985f, 2.05f, 19.62f, .56f, .8f, -90, 1.5f);
        Pic("v_deco/pl_nao", 8.985f, 2.25f, 20.35f, .72f, .34f, 90, -1); Pic("v_deco/pl_ferv", 8.985f, 1.82f, 20.35f, .72f, .34f, 90, 1); Pic("v_deco/calend", 8.985f, 2.05f, 21.25f, .5f, .714f, 90);
        Pic("v_deco/pl_oleo", 8.985f, 2.85f, 11.4f, .95f, .68f, 90, 1); Pic("v_deco/pl_gas", 8.985f, 2.9f, 12.6f, .58f, .81f, 90, -1); Pic("v_deco/pl_pneu", 8.985f, 2.85f, 13.75f, .95f, .68f, 90); Pic("w_signs/jp", 8.985f, 2.85f, 14.85f, .55f, .73f, 90, -1); Pic("v_deco/pl_bat", 8.985f, 2.85f, 15.95f, .98f, .56f, 90, 1);
        Pic("v_deco/pl_guar", 8.985f, 2.55f, 9.45f, .5f, .5f, 90); Print("v_deco/ad_cg", 4.3f, 2.2f, 8.12f, .6f, .84f, 180, "5a3a22"); Pic("w_signs/mapa", -8.985f, 2.05f, 16.3f, 1.0f, .54f, -90);
    }
    static Material Rug() { return Kit.Pbr("curly_teddy_natural", .8f, Kit.Hex("7a4636") * .9f, .2f, 1.4f, .2f); }
    static void Pic2(string cell, float x, float y, float z, float yaw) { Deco.Pic(cell, sk, new Vector3(x, y, z), .3f, .15f, new Vector3(90, yaw, 0)); }

    // ---------- racing ----------
    static void Corrida()
    {
        V("v_frame", -2.05f, 4.30f, 7.822f, 0, 1.1f); Pic("v_sign/corrida", -2.05f, 4.30f, 7.816f, 10.1f, 1.2f); Side("v_sign/corrida2", "1d3b52");
        // stripes round the room, over the lower paint
        foreach (var q in new[] { new Vector3(1.5f, .13f, 0), new Vector3(1.68f, .05f, 1) }) { var m = M(q.z < 1 ? "ef7a26" : "1d3b52", .45f); foreach (float s in new[] { -1f, 1f }) Kit.Box(sk, new Vector3(s * 8.992f, q.x, 15), new Vector3(.012f, q.y, 13.7f), m, false); }
        Corner(Checks(), "ef7a26", P("painted_plaster_wall", 2.2f, "8fc8df", 1.3f, 1, 1, 0), "f4ecd8"); foreach (var q in new[] { new Vector3(1.55f, .16f, 0), new Vector3(1.40f, .05f, 1) }) Kit.Box(sk, new Vector3(6.77f, q.x, 21.872f), new Vector3(4.42f, q.y, .008f), M(q.z < 1 ? "ef7a26" : "1d3b52", .45f), false);
        V("v_mesa", 7.6f, .02f, 21.42f); Tint(Chair, "v_cadeira", "6b3d24", "1d3b52"); V("v_bancos", 8.5f, .025f, 18.6f, 90); V("v_mesapneu", 7.1f, .026f, 18.6f); V("v_quadrado", 7.12f, .426f, 18.72f, 30); V("v_arquivo", 8.64f, .02f, 20.35f, 90); V("v_armario", 8.66f, .01f, 9.45f, 90); V("v_capacete", 8.66f, 1.972f, 9.25f, 70);
        Deco.Put("shelfaltar", sk, new Vector3(2.65f, 1.62f, 21.87f), 0, 1.7f); Deco.Put("trophies", sk, new Vector3(2.5f, 1.65f, 21.74f), 0, 1.15f); V("v_capacete", 3.25f, 1.65f, 21.72f, -15, .95f); Deco.Put("tyrestack", sk, new Vector3(2.15f, .01f, 21.4f)); Deco.Col(sk, new Vector3(2.15f, .4f, 21.4f), new Vector3(.6f, .8f, .6f)); Deco.Put("tyrestack", sk, new Vector3(2.9f, .01f, 21.45f), 40); Deco.Col(sk, new Vector3(2.9f, .4f, 21.45f), new Vector3(.6f, .8f, .6f)); Extinguisher(4.0f); Deco.Prop("ladder_sectioned_01", sk, 3.62f, .01f, 21.72f).transform.localEulerAngles = new Vector3(5, 0, 0);
        Print("v_deco/ad_gp", 2.15f, 2.62f, 21.875f, .6f, .84f, 0, "1d3b52"); Print("v_deco/ad_opala", 3.05f, 2.62f, 21.875f, .6f, .84f, 0, "1d3b52"); Print("v_deco/ad_puma", -8.98f, 2.25f, 18.62f, .72f, 1.01f, -90, "f4ecd8"); Print("v_deco/ad_gp", -8.98f, 2.25f, 19.6f, .72f, 1.01f, -90, "f4ecd8");
        for (int i = 0; i < 4; i++) Pic("v_deco/num" + i, 8.985f, 2.85f, 11.3f + i * 1.25f, .72f, .72f, 90, i % 2 * 2 - 1); Pic("v_deco/pl_pneu", 8.985f, 2.85f, 16.3f, .92f, .66f, 90); Pic("v_deco/pl_oleo", 8.985f, 2.1f, 20.55f, .8f, .57f, 90, 1); Print("v_deco/ad_fusca", 4.3f, 2.2f, 8.12f, .6f, .84f, 180, "1d3b52"); Pic("w_signs/mapa", -8.985f, 2.25f, 16.3f, 1.0f, .54f, -90); Pic("v_deco/calend", 8.985f, 2.05f, 21.25f, .5f, .714f, 90);
        Deco.Prop("modified_thermos", sk, 5.72f, 1.057f, 10.95f, 30);
    }
    static Material Checks() { Color a = Kit.Hex("f0ece0"), b = Kit.Hex("24303a"); return Kit.TexMat(Kit.Tex("xadrez_estilo", 128, 128, (u, v) => { bool x = u < .5f != v < .5f; float e = Mathf.Min(Mathf.Abs(u - .5f), Mathf.Abs(v - .5f), Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)); return (x ? a : b) * (e < .012f ? .7f : .95f + .05f * Kit.Noise(u * 9, v * 9)); }), .6f, new Vector2(5, 6)); }
    /// Model with one of its colours exchanged.
    static GameObject Tint(Transform p, string model, string from, string to) { var g = Kit.Model("Models/" + model, p, Vector3.zero); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.StartsWith("mmC=" + from)) ms[i] = Kit.ModelMat("C=" + to + ms[i].name.Substring(10)); r.sharedMaterials = ms; } return g; }

    // ---------- street at night ----------
    static void Rua()
    {
        Board("v_sign/rua"); V("v_neon", -2.05f, 4.24f, 7.788f); Side("v_sign/rua2", "101216"); Kit.Box(sk, new Vector3(-2.05f, 3.63f, 7.85f), new Vector3(10.2f, .04f, .12f), M("101216", .4f), false);
        Corner(P("garage_floor", 2, "4a4e58", 1, 1.2f, .8f, .2f), "d8322a", null, null); Pic("v_deco/graf_graxa", 6.72f, 2.05f, 21.872f, 4.32f, 1.66f);
        V("v_mesapneu", 7.1f, .026f, 18.6f); V("v_pallet", 8.48f, .025f, 18.6f, 90); var d = V("v_mesa", 7.6f, .02f, 21.42f); Recolor(d, "4f6b5c", "2a2d34"); Recolor(d, "587766", "343842"); Tint(Chair, "v_cadeira", "6b3d24", "26282e"); V("v_arquivo", 8.64f, .02f, 20.35f, 90); var ar = V("v_armario", 8.66f, .01f, 9.45f, 90); Recolor(ar, "5e7a6b", "3a3f4a"); Recolor(ar, "68806f", "434956");
        V("v_som", 2.15f, .01f, 21.5f); V("v_som", 3.7f, .01f, 21.5f); V("v_semaforo", 2.92f, .01f, 21.55f); Deco.Col(sk, new Vector3(2.92f, .65f, 21.5f), new Vector3(2.2f, 1.3f, .5f)); Extinguisher(4.35f);
        Pic("v_deco/graf_torque", 2.65f, 2.55f, 21.88f, 3.2f, 1.23f); Pic("v_deco/graf_v8", -8.985f, 2.1f, 19.15f, 1.7f, 1.4f, -90); Pic("v_deco/graf_graxa", -8.985f, 2.1f, 16.3f, 2.3f, .88f, -90); Print("v_deco/ad_puma", 8.98f, 2.1f, 20.4f, .74f, 1.04f, 90, "101216"); Pic("v_deco/graf_torque", 8.985f, 3.0f, 13.6f, 4.2f, 1.2f, 90); Print("v_deco/ad_opala", 4.3f, 2.2f, 8.12f, .6f, .84f, 180, "101216"); Pic("w_signs/mapa", 8.985f, 2.05f, 21.3f, .8f, .43f, 90);
        Deco.Prop("spray_paint_bottles", sk, 6.75f, .424f, 18.45f, 30, .8f); Deco.Prop("spray_paint_bottles_02", sk, 5.75f, 1.057f, 10.95f, 160, .9f); Deco.Prop("metal_trash_can", sk, new Vector3(5.35f, .025f, 20.6f), 40, .9f, true);
        // blue and red light lines along the walls
        foreach (float s in new[] { -1f, 1f }) Kit.Box(sk, new Vector3(s * 8.96f, 4.42f, 15), new Vector3(.03f, .03f, 13.6f), Kit.Glow(Kit.Hex(s < 0 ? "ff3a2e" : "2f7bff"), 2.4f), false); Kit.Box(sk, new Vector3(6.75f, 2.93f, 21.86f), new Vector3(4.4f, .03f, .03f), Kit.Glow(Kit.Hex("2f7bff"), 2.4f), false); Kit.Box(sk, new Vector3(6.75f, 1.21f, 21.86f), new Vector3(4.4f, .02f, .03f), Kit.Glow(Kit.Hex("ff3a2e"), 2.2f), false);
    }
    static void Recolor(GameObject g, string from, string to) { foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.StartsWith("mmC=" + from)) ms[i] = Kit.ModelMat("C=" + to + ms[i].name.Substring(10)); r.sharedMaterials = ms; } }

    // ---------- clean ----------
    static void Limpa()
    {
        Board("v_sign/limpa"); V("v_letras", -2.05f, 4.24f, 7.79f); Side("v_sign/limpa2", "9aa4aa");
        Corner(P("laminate_floor_02", 2.2f, "dcd8d0", 1.15f, 1.2f, .5f, .35f), "9aa4aa", P("painted_plaster_wall", 2.2f, "35a0b0", 1.15f, 1.2f, .4f, 0), "eef1f2");
        V("v_mesalimpa", 7.6f, .02f, 21.42f); Kit.Model("Models/v_cadeiralimpa", Chair, Vector3.zero); V("v_sofalimpo", 8.5f, .025f, 18.6f, 90); Kit.Box(sk, new Vector3(7.0f, .027f, 18.6f), new Vector3(1.9f, .01f, 2.3f), Kit.Pbr("curly_teddy_natural", .8f, Kit.Hex("c9d1d6"), .2f, 1.2f, 0), false); Kit.Cyl(sk, new Vector3(7.05f, .36f, 18.6f), .42f, .025f, M("eef1f2", .6f), null, false, 40); Kit.Cyl(sk, new Vector3(7.05f, .19f, 18.6f), .03f, .32f, M("b9c1c6", .75f, .85f), null, false, 16); Kit.Cyl(sk, new Vector3(7.05f, .04f, 18.6f), .24f, .02f, M("b9c1c6", .75f, .85f), null, false, 32);
        V("v_gabinetes", 3.02f, .01f, 21.62f, 0, .8f); Deco.Col(sk, new Vector3(3.02f, .37f, 21.62f), new Vector3(2.74f, .74f, .46f)); Extinguisher(4.55f); Deco.Prop("potted_plant_04", sk, 2.4f, .75f, 21.7f, 0, .9f); Deco.Prop("potted_plant_01", sk, 8.62f, .02f, 20.2f, 10, .95f); Deco.Prop("potted_plant_04", sk, 7.0f, .373f, 18.55f, 0, .8f);
        Print("v_deco/info_torque", -8.98f, 2.1f, 18.75f, 1.2f, .84f, -90, "9aa4aa"); Print("v_deco/info_5s", -8.98f, 2.1f, 20.05f, .95f, .68f, -90, "9aa4aa"); Print("v_deco/info_carro", 8.98f, 2.1f, 20.45f, 1.1f, .77f, 90, "9aa4aa"); Print("v_deco/info_5s", 8.98f, 2.9f, 12.2f, 1.1f, .79f, 90, "9aa4aa"); Print("v_deco/info_torque", 8.98f, 2.95f, 15.2f, 1.2f, .84f, 90, "9aa4aa"); Print("v_deco/info_carro", -8.98f, 2.1f, 16.3f, .9f, .63f, -90, "9aa4aa");
        // steel cabinets at the counter wall
        var ar = V("v_armario", 8.66f, .01f, 9.45f, 90); Recolor(ar, "5e7a6b", "dfe4e6"); Recolor(ar, "68806f", "eef1f2"); Recolor(ar, "43574c", "b9c1c6"); Deco.Prop("potted_plant_04", sk, 5.75f, 1.057f, 10.95f, 60);
    }

    // ---------- the pink one ----------
    static void Kawaii()
    {
        Deco.Slab(sk, new Vector3(-7.1f, 3.66f, 7.8f), new Vector3(3.0f, 4.86f, 7.92f), P("wooden_planks", 1.8f, "4a3a52", .9f, 1, 1, .3f), false); foreach (float y in new[] { 3.64f, 4.88f }) Kit.Box(sk, new Vector3(-2.05f, y, 7.84f), new Vector3(10.2f, .06f, .14f), M("ff86b8", .5f), false); Deco.Put("neon", sk, new Vector3(-2.35f, 3.98f, 7.8f));
        Kit.Text(live, new Vector3(6.2f, 3.72f, 7.87f), "MECÂNICA EM GERAL", .2f, Kit.Hex("d8347c")); Kit.Text(live, new Vector3(6.2f, 3.36f, 7.87f), "Fusca • Gol • Opala • Kombi\ndesde 1978  ♥  fiado só amanhã", .13f, Kit.Hex("20505c"));
        Corner(P("herringbone_parquet", 1.6f, "ffe9d2", 1, 1.1f), "ff9cc8", P("painted_plaster_wall", 2.2f, "ffc4dc", 1, 1, 1, 0), "fff4f8"); foreach (var q in new[] { new Vector2(1.05f, .03f), new Vector2(.8f, .034f) }) Kit.Cyl(sk, new Vector3(7.0f, q.y, 18.9f), q.x, .014f, Kit.Pbr("curly_teddy_natural", .7f, Kit.Hex(q.x > 1 ? "ffc2dc" : "fff4f8"), .3f, 1.5f, 0), null, false, 40);
        Deco.Put("desk", sk, new Vector3(7.6f, .02f, 21.42f)); Deco.Put("chair", Chair, Vector3.zero); Chibi.Make("chibi_hana", sk, new Vector3(8.15f, .785f, 21.55f), 1.1f, 190); Chibi.Make("chibi_mika", sk, new Vector3(8.35f, .785f, 21.62f), 1.0f, 200); Deco.Prop("rubber_duck_toy", sk, 6.75f, .785f, 21.3f, 200, .3f);
        var f = new[] { "ffd27a", "ff9cc8", "9fe0ff" }; Deco.Fairy(sk, new Vector3(4.6f, 2.85f, 21.84f), new Vector3(6.75f, 2.88f, 21.84f), .16f, 14, f); Deco.Fairy(sk, new Vector3(6.75f, 2.88f, 21.84f), new Vector3(8.95f, 2.85f, 21.8f), .1f, 14, f); Deco.Fairy(sk, new Vector3(8.95f, 2.85f, 21.8f), new Vector3(8.95f, 2.85f, 17.2f), .22f, 24, f);
        Deco.Put("sofa", sk, new Vector3(8.5f, .025f, 18.6f), 90); Deco.Put("plushcat", sk, new Vector3(8.45f, .5f, 18.65f), 80, .8f); Deco.Prop("coffee_table_round_01", sk, 7.05f, .03f, 18.6f, 0, .55f); Deco.Prop("gamepad", sk, 7.0f, .3f, 18.6f, 30, .5f); Pic2("w_signs/jornal", 7.18f, .305f, 18.75f, 40); Deco.Prop("potted_plant_01", sk, 8.65f, .02f, 19.95f, 10, .85f); Drums(); Deco.Put("maneki", sk, new Vector3(5.75f, 1.055f, 10.95f), 0, .8f);
        Deco.Poster(sk, "akemi", 0, new Vector3(8.985f, 2.05f, 20.1f), 1.1f, 90, 1.5f, "fff4f8"); Deco.Poster(sk, "hana", 1, new Vector3(8.985f, 2.05f, 21.05f), 1.1f, 90, -1.5f, "fff4f8"); Deco.Poster(sk, "bia", 1, new Vector3(2.15f, 2.1f, 21.89f), 1.25f, 0, 2); Deco.Poster(sk, "luna", 0, new Vector3(3.05f, 2.15f, 21.89f), 1.2f, 0, -2); Deco.Poster(sk, "hana", 0, new Vector3(-8.99f, 2.05f, 18.75f), 1.15f, -90, 1.5f); Deco.Poster(sk, "sakura", 1, new Vector3(-8.99f, 2.05f, 19.7f), 1.15f, -90, -2); Deco.Poster(sk, "yuki", 0, new Vector3(8.98f, 2.2f, 9.3f), 1.15f, 90, -1.5f);
        Pic("w_signs/hexa", 1.15f, 2.72f, 21.88f, .9f, .3f); Pic("w_signs/mapa", 8.985f, 2.85f, 11.8f, 1.1f, .6f, 90); Pic("w_signs/jp", 8.985f, 2.85f, 14.6f, .55f, .73f, 90);
    }

    // ---------- light ----------
    /// Colour and strength of the lamps by name: bay, fill, office, pcglow, neon (spill of the sign), front, bench.
    static void Lamps()
    {
        System.Action<string, string, float> L = (n, c, k) => { foreach (var l in dyn.GetComponentsInChildren<Light>(true)) if (l.name == n) { l.color = Kit.Hex(c); WorkshopFx.Power(l, k); } };
        switch (Look.Id)
        {
            case "corrida": L("bay", "fff4e2", 2.7f); L("fill", "fff0dc", 1.25f); L("office", "ffeacc", 1.5f); L("pcglow", "9fd8ff", .8f); L("neon", "ffdca8", 1.6f); L("front", "ffca86", 1.2f); L("bench", "ffd2a0", 1.4f); break;
            case "rua": L("bay", "dfe8ff", 2.0f); L("fill", "9fb4ff", 1.15f); L("office", "ff6a55", 1.5f); L("pcglow", "4a8cff", 1.6f); L("neon", "ff4a38", 1.9f); L("front", "5f8cff", 1.4f); L("bench", "ffb27a", 1.4f); break;
            case "limpa": L("bay", "f2f8ff", 3.1f); L("fill", "f0f6ff", 1.55f); L("office", "f4f8ff", 1.8f); L("pcglow", "bff0ff", .7f); L("neon", "e6f6ff", 1.5f); L("front", "f4f8ff", 1.2f); L("bench", "f4f0e6", 1.3f); break;
            case "kawaii": L("bay", "fff0d6", 2.6f); L("fill", "ffeccf", 1.25f); L("office", "ffd9c8", 1.5f); L("pcglow", "c58aff", .9f); L("neon", "ff6fb8", 1.5f); L("front", "ffca86", 1.2f); L("bench", "ffc98a", 1.5f); break;
            default: L("bay", "ffeccb", 2.6f); L("fill", "ffe4bd", 1.2f); L("office", "ffd9a0", 1.5f); L("pcglow", "ffe0b0", .6f); L("neon", "ffd08a", 1.5f); L("front", "ffca86", 1.2f); L("bench", "ffc98a", 1.5f); break;
        }
    }
    // ---------- checks ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Tests() { SelfTest.Do["semhud"] = () => Hud.Hide = true; foreach (var s in Look.All) { var id = s.id; SelfTest.Do["estilo_" + id] = () => Look.Set(id); } }
}
