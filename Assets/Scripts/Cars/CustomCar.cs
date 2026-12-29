using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Shows a Style on the car: paint, livery, chrome, interior, wheels, ride height and everything that is screwed on. Only what changed is rebuilt.
public partial class Car
{
    public Style style = new Style(); bool styled, styleNew, settle; string geoSeen = "", wheelSeen = "", dressSeen = "", wrapSeen = ""; Wrap wrap; readonly List<GameObject> styleVis = new List<GameObject>(); GameObject bannerG, plateG0, plateG1; Material bannerM, plateM; readonly List<Light> neonL = new List<Light>(); Material neonM; Light cabL; Transform bob; float bobA, bobV, cabT; public Material Caliper; readonly float[] camb = new float[4], sDrop = new float[4];
    static readonly string[] Geo = { "aero", "lip", "saia", "alarg", "tomada", "c.alarg", "bag", "visor", "persiana", "lama", "tip", "gancho", "c.gan", "antena", "milha", "bau", "bolha", "manopla", "pelu", "c.cab", "c.two" }, Whe = { "rodas", "c.roda", "c.aba", "aro", "tala", "banda", "c.banda", "altf", "altr", "bitf", "bitr", "camf", "camr", "c.pin" }, Drs = { "volante", "c.vol", "capa", "c.capa", "espelho", "painel", "neon", "neonm", "vidro", "tip", "adesivo", "itlay", "faixa", "fx" };
    string Sig(string[] keys) { var b = new System.Text.StringBuilder(); foreach (var k in keys) b.Append(style[k]).Append(';'); return b.ToString(); }
    /// The whole look, with the body colour and the bonnet picture that the car keeps by itself.
    public Style FullLook() { var s = style.Clone(); s["col"] = ColorUtility.ToHtmlStringRGB(color).ToLower(); s["itacapo"] = livery; return s; }
    /// Shows a look at once.
    public void SetLook(Style s) { style = s.Clone(); if (style["col"] != "") Paint = style.C("col", "ffffff"); if (style["itacapo"] != (livery ?? "")) SetLivery(style["itacapo"]); style["col"] = ""; style["itacapo"] = ""; ApplyStyle(); }
    /// Is something of this kind worn on every car of the player (bought on the PC)?
    public bool LookGlobal(string g) { return looks.ContainsKey(g); }
    /// Saved text -> look (applied at the next physics step).
    public string StyleText { get { return style.Text; } set { style.Text = value ?? ""; styleNew = true; } }
    /// What the judges of the car show add for work from the booth (0..5).
    public int StylePoints { get { return Mathf.RoundToInt(style.Work(this) * 5); } }
    public void StyleSettle() { if (styled) settle = true; }
    /// Called with LooksTick.
    void StyleTick() { if (styleNew) { styleNew = false; if (!style.Empty || styled) ApplyStyle(); } if (settle) { settle = false; Settle(); } if (wrap != null && wrap.Lost) { wrap.Free(); wrapSeen = "?"; ApplyStyle(); } }
    static readonly HashSet<string> baked = new HashSet<string>();
    /// Tells the paint shader which part it is painting (blue channel of the vertex colours; the standard paint does not look at it).
    static void Mark(CarDef d) { if (!baked.Add(d.id)) return; foreach (var q in CarModel.Get(d.id).pieces) { if (q.mat != "paint") continue; byte b = (byte)(q.part == "hood" ? 51 : q.part == "boot" ? 102 : q.part.StartsWith("door") ? 153 : q.part.StartsWith("mir") ? 204 : 0); var c = q.mesh.colors32; for (int i = 0; i < c.Length; i++) c[i].b = b; q.mesh.colors32 = c; } }
    static Color Lin(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

    public void ApplyStyle()
    {
        var s = style; bool on = !s.Empty; if (!on && !styled) return; styled = on; if (on) { Mark(def); if (ray == null) ray = BodyRay.Of(def); } var p = body.paint; var tr = body.trim; float up = WheelR - .29f;
        // ---- paint
        if (on) { p.EnableKeyword("_CUSTOM"); tr.EnableKeyword("_CUSTOM"); } else { p.DisableKeyword("_CUSTOM"); tr.DisableKeyword("_CUSTOM"); }
        string f = s["fin"]; float fl = def.flake, sm = .93f; var fin = new Vector4(0, 0, 0, 1); switch (f) { case "brilho": fl = 0; sm = .97f; fin.w = 1.25f; break; case "acet": fl = .08f; sm = .60f; break; case "fosco": fl = 0; sm = .20f; fin.w = .5f; break; case "metal": fl = .8f; break; case "perola": fl = .35f; fin.x = .9f; break; case "camaleao": fl = .3f; fin.y = 1; break; case "cromo": fl = 0; sm = .97f; fin.z = 1; break; }
        p.SetFloat("_Flake", fl); p.SetFloat("_Glossiness", sm); p.SetVector("_Fin", fin); p.SetColor("_Flip", s.C("flip", "8a4aff")); p.SetColor("_Color2", s.Has("c.seg") ? s.C("c.seg", "ffffff") : def.color2);
        foreach (var z in new[] { "_ZRoof|c.teto", "_ZHood|c.capo", "_ZBoot|c.tampa", "_ZDoor|c.portas", "_ZMir|c.esp", "_ZLine|c.fil" }) { var q = z.Split('|'); p.SetColor(q[0], s.Z(q[1])); } int two; int.TryParse(s["two"], out two); p.SetColor("_ZTwo", two > 0 ? s.C("c.two", "f4f2ea") : Color.clear); p.SetVector("_TwoP", new Vector4(s.F("twoh", def.Moto ? .6f : def.kind == Kind.Van ? 1.0f : .66f) + (def.Moto ? 0 : up), two, 0, 0)); p.SetVector("_Zn", new Vector4(def.len / 2, def.wid / 2, def.hgt - (def.body == "roadster" ? -1 : .135f), 0));
        string ws = ""; foreach (var k in s.Keys) if (k == "fx" || k == "fxw" || k == "chama" || k == "xad" || k.StartsWith("nom") || k.StartsWith("num") || k == "itlay" || k == "adesivo" || k == "itacapo" || k == "placa" || k == "banner" || k.StartsWith("c.") && Style.Of(k) != null && Style.Of(k).cat == "Faixas") ws += k + s[k] + ";"; foreach (var t in s.stamps) ws += string.Join(",", t.kind, t.c1, t.c2, t.text, t.face, t.x, t.y, t.size, t.rot, t.flip, t.mirror, t.edge, t.alpha) + ";"; ws += Wrap.Select + "|" + livery;
        if (ws != wrapSeen) { wrapSeen = ws; bool pic = on && Wrap.Needed(s), gl = on && (s["banner"] != "" || s["placa"] != ""); if (pic || gl) { if (wrap == null) wrap = new Wrap(def); wrap.Draw(s); } else if (wrap != null) { wrap.Free(); wrap = null; } if (pic) { p.SetTexture("_Wrap", wrap.rt); p.SetVector("_WrapA", wrap.A); p.SetVector("_WrapB", wrap.B); } p.SetFloat("_WrapOn", pic ? 1 : 0); Glued(); }
        // ---- trim, lamps
        tr.SetColor("_Chr", s.Z("c.crom")); tr.SetFloat("_ChrS", s.F("cromb", .85f)); tr.SetColor("_Int", s.Z("c.int")); tr.SetColor("_Bump", s.Z("c.para")); float hw = def.wid / 2, E = def.len / 2; if (on && !Moto) { tr.SetVector("_CabA", new Vector4(-hw + .07f, .22f + up, def.prof[8] - .02f, def.prof[2] + .01f)); tr.SetVector("_CabB", new Vector4(hw - .07f, def.hgt - .015f, def.prof[5] + .03f, ray.plateR)); tr.SetVector("_BumpZ", new Vector4(E - .36f, .24f + up, .60f + up, ray.plateF)); }
        body.light.SetColor("_HeadC", s.C("c.farol", "ffffff")); body.light.SetColor("_TailC", s.C("c.lant", "ffffff")); if (beams != null) foreach (var l in beams) if (l) l.color = s.C("c.luz", "fff0cf"); Caliper = s["c.pin"] == "" ? null : Kit.Mat(s.C("c.pin", "e8322c"), .75f, .1f);
        string g = Sig(Drs); if (g != dressSeen) { dressSeen = g; if (!Moto) { looksOwn = true; Dress(); } else BikeNeon(); Neons(); }
        g = Sig(Geo) + Mod("leve") + Mod("gaiola"); if (g != geoSeen) { geoSeen = g; Fit(); } g = Sig(Whe); if (g != wheelSeen) { wheelSeen = g; WheelsOn(); }
    }
    static readonly HashSet<string> insideKeys = new HashSet<string>();
    /// The meshes from CustomParts, hung on the part of the body they belong to.
    void Fit()
    {
        foreach (var g in styleVis) if (g) { g.transform.SetParent(null); Destroy(g); } styleVis.Clear(); cabL = null; if (style.Empty) return; foreach (int side in new[] { 0, 1 })
        {
            var k = new Kitbox(); if (side == 0) Outside(k); else Inside(k); foreach (var e in k.on) { if (!e.Value.Any) continue; var pt = e.Key == "" ? null : body.Part(e.Key); Vector3 pv; if (pt && body.model.pivot.TryGetValue(e.Key, out pv)) pv = -pv; else { pv = Vector3.zero; pt = Moto ? lean : transform; } var g = e.Value.Make(pt, pv, side == 0 ? body.trim : CarModel.Trim(), body.paint, "estilo_" + side + e.Key, side == 0); var lg = g.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(side == 0 ? .012f : .12f, new Renderer[] { g.GetComponent<MeshRenderer>() }) }); lg.size = Mathf.Max(2, def.len); lg.localReferencePoint = -pv * 0; styleVis.Add(g); }
        }
        if (style["lama"] == "frase" && !Moto) foreach (int s in new[] { -1, 1 }) { var t = Kit.Text(transform, new Vector3(s * (def.wid / 2 - .13f), .24f + WheelR - .29f, -def.wb / 2 + def.ax - WheelR - .090f), s < 0 ? "NÃO ME\nSIGA" : "ESTOU\nPERDIDA", .058f, Kit.Hex("ffe27a"), new Vector3(6, 0, 0)); styleVis.Add(t.gameObject); }
        if (style["c.cab"] != "" && !Moto) { cabL = Kit.Lamp(transform, new Vector3(0, def.hgt - .22f, (def.prof[6] + def.prof[7]) / 2), style.C("c.cab", "ff8fc0"), 1.7f, 1.1f); styleVis.Add(cabL.gameObject); }
        foreach (var g in styleVis) Kit.SetLayer(g, gameObject.layer);
    }
    /// Letters on the windscreen and the plates.
    void Glued()
    {
        foreach (var g in new[] { bannerG, plateG0, plateG1 }) if (g) Destroy(g); foreach (var m in new[] { bannerM, plateM }) if (m) Destroy(m); bannerG = plateG0 = plateG1 = null; bannerM = plateM = null; if (wrap == null) return; var root = Moto ? lean : transform;
        if (wrap.plate && style["placa"] != "") { plateM = Kit.NewMat(Color.white, .55f, 0, null, 0); plateM.mainTexture = wrap.plate; var sz = new Vector2(.40f, .13f); if (ray.plateF > 0 && !Moto) plateG0 = Kit.Card(root, new Vector3(0, ray.plateF, ray.plateFz + .004f), sz, plateM, new Vector3(0, 180, 0), "placa"); if (ray.plateR > 0) plateG1 = Kit.Card(root, new Vector3(0, ray.plateR, ray.plateRz - .004f), sz, plateM, null, "placa"); foreach (var g in new[] { plateG0, plateG1 }) if (g) g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        if (wrap.banner && style["banner"] != "" && !Moto)
        {
            var me = body.model.Find("shell", "glass"); if (!me) return; var v = me.vertices; var n = me.normals; var t = me.triangles; float top = ray.glassTop + .004f, h = .15f, hw = 0; for (int i = 0; i < v.Length; i++) if (n[i].z > .2f && v[i].y > top - .12f) hw = Mathf.Max(hw, Mathf.Abs(v[i].x)); hw = Mathf.Max(.4f, hw - .03f); var P = new List<Vector3>(); var U = new List<Vector2>(); var N = new List<Vector3>(); var T = new List<int>();
            for (int i = 0; i < t.Length; i += 3) { if (n[t[i]].z < .2f || Mathf.Max(v[t[i]].y, Mathf.Max(v[t[i + 1]].y, v[t[i + 2]].y)) < top - h) continue; for (int k = 0; k < 3; k++) { int j = t[i + k]; T.Add(P.Count); P.Add(v[j] + n[j] * .003f); N.Add(n[j]); float ny = Mathf.Max(.35f, n[j].z); U.Add(new Vector2(.5f - v[j].x / (hw * 2), 1 - (top - v[j].y) / h)); } } if (T.Count == 0) return;
            bannerM = new Material(Kit.Sh("Glass")) { color = Color.white, mainTexture = wrap.banner }; bannerM.SetFloat("_Glossiness", .85f); bannerM.renderQueue = 3001; bannerG = Kit.MeshObj(body.Part("shell"), Kit.Make(P, T, U, N), bannerM, Vector3.zero, null, null, "faixa_vidro"); OwnMesh.On(bannerG, bannerG.GetComponent<MeshFilter>().sharedMesh); bannerG.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    /// Wheels, track, camber and height.
    void WheelsOn()
    {
        foreach (var w in slots) if (w.part && (w.def.fam == "wheel" || w.def.fam.StartsWith("brakes"))) w.part.Refresh(); if (Moto) return; for (int i = 0; i < 4; i++) { bool fr = i < 2; float sg = i % 2 == 0 ? -1 : 1, x = sg * (def.wid / 2 - .115f + style.F(fr ? "bitf" : "bitr", 0)); var l = hub[i].localPosition; l.x = x; hub[i].localPosition = l; l = wc[i].transform.localPosition; l.x = x; wc[i].transform.localPosition = l; camb[i] = -sg * style.F(fr ? "camf" : "camr", 0); sDrop[i] = -style.F(fr ? "altf" : "altr", 0); var pt = this[WN[i]].part; if (pt && rb.isKinematic) pt.Vis.localRotation = Quaternion.Euler(0, 0, camb[i]); } modsDirty = true; Settle();
    }
    /// How far this axle sits lower than the factory made it (metres).
    public float StyleDrop(int i) { return sDrop[i]; }
    Quaternion Tilt(int i) { return camb[i] == 0 ? Quaternion.identity : Quaternion.AngleAxis(camb[i], transform.forward); }
    /// A parked car stands on its wheels, also when the front is lower than the back.
    void Settle()
    {
        if (Moto || !rb.isKinematic || lifted || curLift > .01f || dyno) return; float zF = def.wb / 2 + def.ax, zR = zF - def.wb; Func<float, float> G = z => { RaycastHit h; var o = transform.TransformPoint(new Vector3(0, 1.2f, z)); return Physics.Raycast(o, Vector3.down, out h, 4, 1, QueryTriggerInteraction.Ignore) ? h.point.y : transform.position.y; };
        float yF = G(zF) - dropped - sDrop[0], yR = G(zR) - dropped - sDrop[2]; var e = transform.eulerAngles; var pos = transform.position; pos.y = Mathf.Lerp(yR, yF, -zR / def.wb) + .002f; var q = Quaternion.Euler(-Mathf.Atan2(yF - yR, def.wb) * Mathf.Rad2Deg, e.y, 0); transform.SetPositionAndRotation(pos, q); rb.position = pos; rb.rotation = q; for (int i = 0; i < 4; i++) { var l = hub[i].localPosition; l.y = WheelR + dropped + sDrop[i]; hub[i].localPosition = l; }
    }

    // ---- neon with a mind of its own, cabin light, the dog that agrees
    void BikeNeon() { foreach (var g in lookVis) if (g) Destroy(g); lookVis.Clear(); if (style["neon"] == "" || !Moto) return; var c = style.Neon; var n = Kit.Node(lean, new Vector3(0, .22f, 0), "neon"); var m = Kit.Glow(c, 3.2f); Kit.Cyl(n.transform, Vector3.zero, .010f, .5f, m, new Vector3(90, 0, 0), false, 8); var l = Kit.Lamp(n.transform, new Vector3(0, .1f, 0), c, 2f, 4f); l.type = LightType.Spot; l.spotAngle = 160; l.transform.localEulerAngles = new Vector3(90, 0, 0); lookVis.Add(n); }
    void Neons()
    {
        neonL.Clear(); if (neonM) Destroy(neonM); neonM = null; bob = null; foreach (var g in lookVis) if (g) { if (g.name == "neon") { neonL.AddRange(g.GetComponentsInChildren<Light>()); if (style["neonm"] != "") { var rs = g.GetComponentsInChildren<MeshRenderer>(); if (rs.Length > 0) { neonM = new Material(rs[0].sharedMaterial); foreach (var r in rs) r.sharedMaterial = neonM; } } } var b = g.transform.Find("bob"); if (b) bob = b; }
    }
    /// Once per frame, cheap.
    void StyleLate()
    {
        if (!styled) return; if (neonM) { float t = Time.time; Color c = style["neonm"] == "arco" ? Color.HSVToRGB(Mathf.Repeat(t * .12f, 1), .8f, 1) : style.Neon; float k = style["neonm"] == "pulsa" ? .35f + .65f * (.5f + .5f * Mathf.Sin(t * 2.2f)) : 1; neonM.SetColor("_Emission", c.linear * 3.2f * k); for (int i = 0; i < neonL.Count; i++) if (neonL[i]) { neonL[i].color = c; neonL[i].intensity = (Moto ? 4 : 5) * k; } }
        if (cabL && (cabT -= Time.deltaTime) < 0) { cabT = .4f; var cam = Game.I && Game.I.player ? Game.I.player.transform.position : Vector3.zero; bool near = (cam - transform.position).sqrMagnitude < 500; if (cabL.enabled != near) cabL.enabled = near; }
        if (bob) { float acc = rb.isKinematic ? 0 : (speed - bobS) / Mathf.Max(.002f, Time.deltaTime); bobS = speed; bobV += (-bobA * 90 - bobV * 1.5f - Mathf.Clamp(acc, -9, 9) * 40 + (motor && motor.running ? Mathf.Sin(Time.time * 31) * 45 : 0)) * Time.deltaTime; bobA = Mathf.Clamp(bobA + bobV * Time.deltaTime, -22, 22); bob.localRotation = Quaternion.Euler(bobA, bobA * .3f, 0); }
    }
    float bobS;
    void StyleFree() { if (wrap != null) wrap.Free(); foreach (var m in new[] { bannerM, plateM, neonM }) if (m) Destroy(m); }

    // ---- called from PartShapes.Wheel
    static readonly Dictionary<string, Mesh> tinted = new Dictionary<string, Mesh>();
    /// A wheel from the booth, or null when this car keeps the ones it has.
    public GameObject StyleWheel(Transform P, bool left, float cond)
    {
        string v = Look("rodas"); if (v == null || !v.StartsWith("x:")) return null; var q = v.Split(':'); float w = (def.wid > 1.68f || def.mass > 1300 ? .215f : .185f) * style.F("tala", 1) * (Mod("pneus") ? 1.12f : 1); var g = Kit.MeshObj(P, Rims.Get(q[1], q[2], style["c.aba"], WheelR, w, style.F("aro", .67f), style["banda"], style["c.banda"]), CarModel.Trim(cond), Vector3.zero, new Vector3(0, left ? 180 : 0, 0), null, "roda"); var l = g.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(.004f, new Renderer[] { g.GetComponent<MeshRenderer>() }) }); l.size = WheelR * 2; return g;
    }
    /// The factory wheel in another colour (the bright parts of its mesh).
    public Mesh StyleTint(Mesh me) { string c = style["c.roda"]; if (c == "") return me; string k = me.name + c; Mesh m; if (tinted.TryGetValue(k, out m) && m) return m; m = Instantiate(me); m.name = k; var l = m.colors32; Color32 n = Kit.Hex(c); for (int i = 0; i < l.Length; i++) if (l[i].r + l[i].g + l[i].b > 270) l[i] = new Color32(n.r, n.g, n.b, l[i].a); m.colors32 = l; return tinted[k] = m; }
    /// White walls and letters on wheels that are not from the booth.
    public void StyleWall(Transform P, bool left, Mesh me, float h = 0)
    {
        string b = style["banda"]; if (b == "") return; float r = WheelR; if (me) foreach (var v in me.vertices) { float q = Mathf.Sqrt(v.y * v.y + v.z * v.z); if (q > r * .78f && q < r * .95f) h = Mathf.Max(h, v.x); } if (h < .01f) return; string k = "wall" + def.id + b + style["c.banda"] + h.ToString("F3"); Mesh m; if (!tinted.TryGetValue(k, out m) || !m) { var s = new Shape(); Rims.Wall(s, b, style["c.banda"], r * (Moto ? .80f : .66f), r, h, .0025f); tinted[k] = m = s.Mesh(); }
        foreach (int s in Moto ? new[] { 0, 180 } : new[] { left ? 180 : 0 }) Kit.MeshObj(P, m, CarModel.Trim(), Vector3.zero, new Vector3(0, s, 0), null, "lateral").GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
