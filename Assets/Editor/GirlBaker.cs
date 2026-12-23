using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// Turns the characters built by Assets/Models/Source~/cast.py (<id>.bin + two PNG atlases) into game prefabs.
/// -executeMethod GirlBaker.Preview -ids a,b -shot out.png renders line-ups without building the game.
public static class GirlBaker
{
    const string Out = "GirlOut/", Tex = "Assets/Models/Tex/", Baked = "Assets/Models/Baked/", Pre = "Assets/Resources/Girls/";
    [Serializable] class Head { public string id; public float height; public List<object> bones; }

    [MenuItem("Oficina/Bake characters")] public static void Bake()
    {
        if (!Directory.Exists(Out)) return; if (File.Exists(Out + "wear.wear") && (!File.Exists(Pre + "wear.prefab") || File.GetLastWriteTimeUtc(Out + "wear.wear") > File.GetLastWriteTimeUtc(Pre + "wear.prefab"))) Wear(); foreach (var d in new[] { Tex, Baked, Pre }) Directory.CreateDirectory(d); bool all = Environment.GetCommandLineArgs().Contains("-rebake");
        var todo = Directory.GetFiles(Out, "*.bin").Select(Path.GetFileNameWithoutExtension).Where(i => all || !File.Exists(Pre + i + ".prefab") || File.GetLastWriteTimeUtc(Out + i + ".bin") > File.GetLastWriteTimeUtc(Pre + i + ".prefab")).ToList(); if (todo.Count == 0) return;
        foreach (var i in todo) foreach (var s in new[] { "_body.png", "_face.png" }) File.Copy(Out + i + s, Tex + i + s, true); AssetDatabase.Refresh();
        foreach (var i in todo) { try { One(i); } catch (Exception e) { Debug.LogError("[bake] " + i + " Exception " + e); } } AssetDatabase.SaveAssets();
    }

    static Dictionary<string, object> O(object o) { return (Dictionary<string, object>)o; } static List<object> A(object o) { return (List<object>)o; } static int I(object o) { return Convert.ToInt32(o); } static float Fl(object o) { return Convert.ToSingle(o); }
    static float[] Fs(byte[] b, int o, int n) { var r = new float[n]; Buffer.BlockCopy(b, o, r, 0, n * 4); return r; } static int[] Is(byte[] b, int o, int n) { var r = new int[n]; Buffer.BlockCopy(b, o, r, 0, n * 4); return r; }
    static Vector3[] V3(byte[] b, int o, int n) { var f = Fs(b, o, n * 3); var r = new Vector3[n]; for (int i = 0; i < n; i++) r[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return r; }
    static Vector2[] V2(byte[] b, int o, int n) { var f = Fs(b, o, n * 2); var r = new Vector2[n]; for (int i = 0; i < n; i++) r[i] = new Vector2(f[i * 2], f[i * 2 + 1]); return r; }

    static Texture2D Atlas(string p, bool small)
    {
        var im = (TextureImporter)AssetImporter.GetAtPath(p); if (im.anisoLevel != 8 || im.textureCompression != TextureImporterCompression.CompressedHQ || im.filterMode != FilterMode.Trilinear) { im.maxTextureSize = 4096; im.anisoLevel = 8; im.filterMode = FilterMode.Trilinear; im.mipmapEnabled = true; im.mipMapBias = -.35f; im.mipMapsPreserveCoverage = false; im.wrapMode = TextureWrapMode.Clamp; im.textureCompression = TextureImporterCompression.CompressedHQ; im.alphaIsTransparency = false; im.sRGBTexture = true; im.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    /// Hats, glasses and bags of the shop (cast.py wear): one prefab with a child per item, all on one palette material.
    static void Wear()
    {
        var raw = File.ReadAllBytes(Out + "wear.wear"); int hl = BitConverter.ToInt32(raw, 0); var h = O(Json.Parse(Encoding.UTF8.GetString(raw, 4, hl))); var b = new byte[raw.Length - 4 - hl]; Buffer.BlockCopy(raw, 4 + hl, b, 0, b.Length); string ap = Baked + "wear.asset"; AssetDatabase.DeleteAsset(ap); AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<BakedHolder>(), ap);
        var pal = A(h["pal"]); var t = new Texture2D(pal.Count, 1, TextureFormat.RGBA32, false) { name = "pal", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < pal.Count; i++) { var q = A(pal[i]); t.SetPixel(i, 0, new Color(Fl(q[0]), Fl(q[1]), Fl(q[2]), 1)); } t.Apply(); AssetDatabase.AddObjectToAsset(t, ap);
        var m = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/Toon.shader")) { name = "wear", mainTexture = t }; m.SetFloat("_Char", 1); m.SetFloat("_Cull", 0); m.SetFloat("_Cutoff", 0); m.SetFloat("_Outline", .00085f); m.SetFloat("_Rim", .5f); m.SetFloat("_Glow", .8f); AssetDatabase.AddObjectToAsset(m, ap); var root = new GameObject("wear");
        foreach (var io in A(h["items"])) { var q = O(io); int n = I(q["n"]); var me = new Mesh { name = (string)q["name"] }; if (n > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; me.vertices = V3(b, I(q["P"]), n); me.normals = V3(b, I(q["N"]), n); me.tangents = V3(b, I(q["S"]), n).Select(v => new Vector4(v.x, v.y, v.z, 1)).ToArray(); var c = Fs(b, I(q["C"]), n * 4); me.colors = Enumerable.Range(0, n).Select(i => new Color(c[i * 4], c[i * 4 + 1], c[i * 4 + 2], c[i * 4 + 3])).ToArray(); me.uv = Fs(b, I(q["U"]), n).Select(u => new Vector2((u + .5f) / pal.Count, .5f)).ToArray(); me.triangles = Is(b, I(q["T"]), I(q["t"])); me.RecalculateBounds(); MeshUtility.Optimize(me); AssetDatabase.AddObjectToAsset(me, ap); var g = new GameObject(me.name); g.transform.SetParent(root.transform, false); g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterial = m; }
        PrefabUtility.SaveAsPrefabAsset(root, Pre + "wear.prefab"); UnityEngine.Object.DestroyImmediate(root); Debug.Log("[bake] wear ok");
    }
    static void One(string id)
    {
        var raw = File.ReadAllBytes(Out + id + ".bin"); int hl = BitConverter.ToInt32(raw, 0); var h = O(Json.Parse(Encoding.UTF8.GetString(raw, 4, hl))); var b = new byte[raw.Length - 4 - hl]; Buffer.BlockCopy(raw, 4 + hl, b, 0, b.Length);
        string ap = Baked + id + ".asset"; AssetDatabase.DeleteAsset(ap); var holder = ScriptableObject.CreateInstance<BakedHolder>(); AssetDatabase.CreateAsset(holder, ap); var meta = O(h["meta"]); Func<string, float, float> M = (k, d) => meta.ContainsKey(k) ? Fl(meta[k]) : d;
        var root = new GameObject(id); var bl = A(h["bones"]); var tr = new Transform[bl.Count]; var wp = new Vector3[bl.Count]; for (int i = 0; i < bl.Count; i++) { var q = A(bl[i]); tr[i] = new GameObject((string)q[0]).transform; int p = I(q[1]); wp[i] = new Vector3(Fl(q[2]), Fl(q[3]), Fl(q[4])); tr[i].SetParent(p < 0 ? root.transform : tr[p], false); tr[i].localPosition = p < 0 ? wp[i] : wp[i] - wp[p]; }
        var sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/Toon.shader"); Material body = new Material(sh) { name = "body" }, face = new Material(sh) { name = "face" }, over = new Material(sh) { name = "over" };
        body.mainTexture = Atlas(Tex + id + "_body.png", false); face.mainTexture = over.mainTexture = Atlas(Tex + id + "_face.png", true);
        foreach (var m in new[] { body, face, over }) { m.SetFloat("_Char", 1); m.SetFloat("_Cull", 0); m.SetFloat("_Outline", M("outline", .00085f)); m.SetFloat("_Rim", M("rim", .5f)); m.SetFloat("_Ring", M("ring", .5f)); m.SetFloat("_Glow", M("glow", .8f)); }
        body.SetFloat("_Cutoff", .5f); body.renderQueue = 2450; face.SetFloat("_Cutoff", .4f); face.SetFloat("_Face", 1); face.SetFloat("_Cull", 2); face.renderQueue = 2449; over.SetFloat("_Cutoff", .01f); over.SetFloat("_Face", 1); over.SetFloat("_Outline", 0); over.SetFloat("_Src", 5); over.SetFloat("_Dst", 10); over.SetFloat("_ZW", 0); over.renderQueue = 3000; over.SetShaderPassEnabled("Always", false); over.SetShaderPassEnabled("ShadowCaster", false);
        foreach (var m in new[] { body, face, over }) AssetDatabase.AddObjectToAsset(m, ap);
        var rig = root.AddComponent<GirlRig>(); var ex = new List<ExprBind>();
        foreach (var mo in A(h["meshes"]))
        {
            var m = O(mo); int n = I(m["n"]); string nm = (string)m["name"]; var me = new Mesh { name = nm }; if (n > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; me.vertices = V3(b, I(m["P"]), n); me.normals = V3(b, I(m["N"]), n); me.tangents = V3(b, I(m["S"]), n).Select(q => new Vector4(q.x, q.y, q.z, 1)).ToArray(); var cf = Fs(b, I(m["C"]), n * 4); var cs = new Color32[n]; for (int i = 0; i < n; i++) cs[i] = new Color(cf[i * 4], cf[i * 4 + 1], cf[i * 4 + 2], cf[i * 4 + 3]); me.colors32 = cs; me.uv = V2(b, I(m["UV"]), n); if (nm == "body") me.uv2 = V2(b, I(m["UV2"]), n);
            var js = Is(b, I(m["J"]), n * 4); var ws = Fs(b, I(m["W"]), n * 4); var used = js.Where((_, i) => ws[i] > 0).Distinct().OrderBy(x => x).ToList(); var map = new int[bl.Count]; for (int i = 0; i < used.Count; i++) map[used[i]] = i;
            me.boneWeights = Enumerable.Range(0, n).Select(i => new BoneWeight { boneIndex0 = map[js[i * 4]], boneIndex1 = map[js[i * 4 + 1]], boneIndex2 = map[js[i * 4 + 2]], boneIndex3 = map[js[i * 4 + 3]], weight0 = ws[i * 4], weight1 = ws[i * 4 + 1], weight2 = ws[i * 4 + 2], weight3 = ws[i * 4 + 3] }).ToArray(); me.bindposes = used.Select(i => Matrix4x4.Translate(-wp[i])).ToArray();
            var sb = A(m["subs"]); me.subMeshCount = sb.Count; for (int i = 0; i < sb.Count; i++) me.SetTriangles(Is(b, I(A(sb[i])[0]), I(A(sb[i])[1])), i, false); var mb = A(m["morphs"]); var zero = new Vector3[n];
            for (int i = 0; i < mb.Count; i++) { var q = A(mb[i]); me.AddBlendShapeFrame((string)q[0], 100, V3(b, I(q[1]), n), zero, null); }
            me.RecalculateBounds(); var go = new GameObject(nm); go.transform.SetParent(root.transform, false); var sm = go.AddComponent<SkinnedMeshRenderer>(); sm.bones = used.Select(i => tr[i]).ToArray(); sm.rootBone = tr[nm == "face" ? bl.FindIndex(x => (string)A(x)[0] == "J_Bip_C_Head") : 0]; 
            MeshUtility.Optimize(me); if (nm == "body") { try { MeshLodUtility.GenerateMeshLods(me, 4); } catch (Exception e) { Debug.LogWarning("[bake] lod " + e.Message); } }
            sm.sharedMesh = me; sm.sharedMaterials = nm == "body" ? new[] { body } : new[] { face, over }; sm.localBounds = nm == "face" ? new Bounds(new Vector3(0, .09f, 0), Vector3.one * .5f) : new Bounds(Vector3.zero, new Vector3(1.9f, 2.6f, 1.9f)); sm.quality = SkinQuality.Bone4; sm.skinnedMotionVectors = false; sm.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; sm.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; me.UploadMeshData(false); AssetDatabase.AddObjectToAsset(me, ap);
            for (int i = 0; i < mb.Count; i++) ex.Add(new ExprBind { name = (string)A(mb[i])[0], smr = sm, index = i, weight = 100 });
        }
        var hb = new List<string>(); var ht = new List<Transform>(); Action<string, string> Hb = (u, v) => { int i = bl.FindIndex(x => (string)A(x)[0] == v); if (i >= 0) { hb.Add(u); ht.Add(tr[i]); } };
        foreach (var q in new[] { "hips:Hips", "spine:Spine", "chest:Chest", "upperChest:UpperChest", "neck:Neck", "head:Head" }) { var s = q.Split(':'); Hb(s[0], "J_Bip_C_" + s[1]); }
        foreach (var s in new[] { "left:L", "right:R" }) { string u = s.Split(':')[0], v = "J_Bip_" + s.Split(':')[1] + "_"; foreach (var q in new[] { "Shoulder", "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot" }) Hb(u + q, v + q); Hb(u + "Toes", v + "ToeBase"); Hb(u + "Eye", "J_Adj_" + s.Split(':')[1] + "_FaceEye"); foreach (var f in new[] { "Thumb", "Index", "Middle", "Ring", "Little" }) { Hb(u + f + "Proximal", v + f + "1"); Hb(u + f + "Intermediate", v + f + "2"); Hb(u + f + "Distal", v + f + "3"); } }
        rig.boneNames = hb.ToArray(); rig.bones = ht.ToArray(); rig.exprs = ex.ToArray(); rig.height = Fl(h["height"]); rig.male = M("male", 0) > 0; rig.age = M("age", 25); float sc = rig.height / 1.6f;
        Func<string, Vector3, float, SpringCollider> C = (bn, of, r) => new SpringCollider { bone = ht[hb.IndexOf(bn)], offset = of * sc, radius = r * sc };
        rig.colliders = new[] { C("head", new Vector3(0, .1f, .005f), .092f), C("neck", new Vector3(0, .02f, -.004f), .048f), C("upperChest", new Vector3(0, .03f, -.005f), .1f), C("chest", new Vector3(0, .02f, 0), .092f), C("leftUpperArm", new Vector3(-.03f, 0, 0), .045f), C("rightUpperArm", new Vector3(.03f, 0, 0), .045f), C("hips", new Vector3(0, -.02f, 0), .115f), C("leftUpperLeg", new Vector3(0, -.09f, 0), .078f), C("rightUpperLeg", new Vector3(0, -.09f, 0), .078f), C("leftUpperLeg", new Vector3(0, -.25f, 0), .066f), C("rightUpperLeg", new Vector3(0, -.25f, 0), .066f) };
        rig.springs = A(h["springs"]).Select(x => { var q = O(x); bool cl = (string)q["kind"] == "cloth"; return new SpringGroup { stiff = Fl(q["stiff"]), gravity = Fl(q["grav"]), drag = Fl(q["drag"]), radius = Mathf.Min(Fl(q["rad"]), .02f), roots = A(q["roots"]).Select(z => tr[I(z)]).ToArray(), colliders = cl ? new[] { 6, 7, 8, 9, 10 } : new[] { 0, 1, 2, 3, 4, 5 } }; }).ToArray();
        PrefabUtility.SaveAsPrefabAsset(root, Pre + id + ".prefab"); UnityEngine.Object.DestroyImmediate(root); Debug.Log("[bake] " + id + " ok");
    }

    /// Pictures without the game: every person in A-pose under daylight, full body on top and face close-ups below.
    public static void Preview()
    {
        Bake(); var ar = Environment.GetCommandLineArgs(); Func<string, string, string> Arg = (k, d) => { int i = Array.IndexOf(ar, k); return i >= 0 ? ar[i + 1] : d; }; var ids = Arg("-ids", "hana").Split(','); string shot = Arg("-shot", "preview.png"); float yaw = float.Parse(Arg("-yaw", "0")), light = float.Parse(Arg("-light", "35"));
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .6f, .72f); var lg = new GameObject("sun").AddComponent<Light>(); lg.type = LightType.Directional; lg.color = new Color(1, .95f, .85f); lg.intensity = 1.15f; lg.shadows = LightShadows.Soft; lg.transform.rotation = Quaternion.Euler(38, 180 + light, 0); QualitySettings.shadowDistance = 20;
        var cam = new GameObject("cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.62f, .7f, .78f); cam.allowHDR = false; cam.nearClipPlane = .05f; int W = 340, F = 340, H = 640; int n = ids.Length; bool faces = Arg("-faces", "1") == "1"; var sheet = new Texture2D(W * n, H + (faces ? F : 0), TextureFormat.RGB24, false);
        for (int i = 0; i < n; i++)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Pre + ids[i] + ".prefab"); if (!pf) { Debug.Log("[bake] no prefab " + ids[i]); continue; } var g = (GameObject)UnityEngine.Object.Instantiate(pf); var r = g.GetComponent<GirlRig>(); g.transform.rotation = Quaternion.Euler(0, 180 + yaw, 0); Action<string, Vector3> R = (bn, e) => { int k = Array.IndexOf(r.boneNames, bn); if (k >= 0) r.bones[k].localRotation = Quaternion.Euler(e); }; R("leftUpperArm", new Vector3(0, 0, 70)); R("rightUpperArm", new Vector3(0, 0, -70)); R("leftLowerArm", new Vector3(0, 12, 0)); R("rightLowerArm", new Vector3(0, -12, 0));
            foreach (var e in r.exprs) if (e.name == Arg("-expr", "Fun")) e.smr.SetBlendShapeWeight(e.index, float.Parse(Arg("-exprw", "35")));
            for (int p = 0; p < (faces ? 2 : 1); p++)
            {
                int w = W, hh = p == 0 ? H : F; var rt = RenderTexture.GetTemporary(w * 2, hh * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; var hd = r.bones[Array.IndexOf(r.boneNames, "head")].position; if (p == 0) { cam.fieldOfView = 24; cam.transform.position = new Vector3(0, .92f, -4.6f); cam.transform.rotation = Quaternion.Euler(1, 0, 0); } else { cam.fieldOfView = 18; cam.transform.position = hd + new Vector3(0, .07f, -1.15f); cam.transform.rotation = Quaternion.identity; }
                cam.Render(); var sm = RenderTexture.GetTemporary(w, hh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, sm); RenderTexture.active = sm; sheet.ReadPixels(new Rect(0, 0, w, hh), i * W, p == 0 ? (faces ? F : 0) : 0); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(sm);
            }
            UnityEngine.Object.DestroyImmediate(g);
        }
        sheet.Apply(); File.WriteAllBytes(shot, sheet.EncodeToPNG()); Debug.Log("[bake] shot " + shot); EditorApplication.Exit(0);
    }
}
public static class Json
{
    static string s; static int p; public static object Parse(string t) { s = t; p = 0; return Val(); } static void Ws() { while (p < s.Length && s[p] <= ' ') p++; }
    static object Val() { Ws(); char c = s[p]; if (c == '{') { var d = new Dictionary<string, object>(); p++; Ws(); if (s[p] == '}') { p++; return d; } while (true) { Ws(); string k = Str(); Ws(); p++; d[k] = Val(); Ws(); if (s[p++] == '}') return d; } } if (c == '[') { var l = new List<object>(); p++; Ws(); if (s[p] == ']') { p++; return l; } while (true) { l.Add(Val()); Ws(); if (s[p++] == ']') return l; } } if (c == '"') return Str(); if (c == 't') { p += 4; return true; } if (c == 'f') { p += 5; return false; } if (c == 'n') { p += 4; return null; } int b = p; while (p < s.Length && "+-0123456789.eE".IndexOf(s[p]) >= 0) p++; return double.Parse(s.Substring(b, p - b), System.Globalization.CultureInfo.InvariantCulture); }
    static string Str() { var sb = new StringBuilder(); p++; while (s[p] != '"') { if (s[p] == '\\') { p++; char c = s[p]; if (c == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(p + 1, 4), 16)); p += 4; } else sb.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c); p++; } else sb.Append(s[p++]); } p++; return sb.ToString(); }
}
