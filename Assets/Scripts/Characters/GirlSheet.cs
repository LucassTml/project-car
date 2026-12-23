using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Contact sheets for ./cam.sh, everything in one JPG:  XARGS="-sheet drive -ids gol,cg -who hana" ./cam.sh out "do:sheet;wait:9;x,0,1,0,0,0,10"
/// drive = cut through the car from the side, step = getting out, faces / full = studio line-up, chibi = moods, art = posters.
public static class GirlSheet
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Init() { SelfTest.Do["sheet"] = () => new GameObject("sheet").AddComponent<Run>(); }
    static string Arg(string k, string d) { var a = System.Environment.GetCommandLineArgs().ToList(); int i = a.IndexOf(k); return i < 0 || i + 1 >= a.Count ? d : a[i + 1]; }
    class Run : MonoBehaviour
    {
        Camera cam; Texture2D sheet; int W, H, cols, n; string dir;
        void Begin(int w, int h, int c, int count) { W = w; H = h; cols = c; n = 0; sheet = new Texture2D(w * c, h * ((count + c - 1) / c), TextureFormat.RGB24, false); }
        void Snap() { var rt = RenderTexture.GetTemporary(W * 2, H * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; cam.aspect = W / (float)H; cam.Render(); var sm = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, sm); RenderTexture.active = sm; sheet.ReadPixels(new Rect(0, 0, W, H), n % cols * W, sheet.height - (n / cols + 1) * H); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(sm); n++; }
        void Put(Texture t, Color bg) { var sm = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); RenderTexture.active = sm; GL.Clear(true, true, bg); GL.PushMatrix(); GL.LoadPixelMatrix(0, W, H, 0); float a = t.width / (float)t.height, w = W, h = W / a; if (h > H) { h = H; w = H * a; } Graphics.DrawTexture(new Rect((W - w) / 2, (H - h) / 2, w, h), t); GL.PopMatrix(); sheet.ReadPixels(new Rect(0, 0, W, H), n % cols * W, sheet.height - (n / cols + 1) * H); RenderTexture.active = null; RenderTexture.ReleaseTemporary(sm); n++; }
        void End(string name) { sheet.Apply(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".jpg"), sheet.EncodeToJPG(90)); Debug.Log("[sheet] " + name); }
        IEnumerator Start()
        {
            dir = Arg("-selftest", "."); var g = new GameObject("cam"); cam = g.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Kit.Hex("b8cede"); cam.renderingPath = RenderingPath.DeferredShading; string kind = Arg("-sheet", "drive"), who = Arg("-who", "hana"); var ids = Arg("-ids", "gol").Split(','); Vector3 o = new Vector3(0, 60, 0); Time.captureDeltaTime = 1 / 60f; Girl.AllVisible = true; Kit.Box(null, o + Vector3.down * .5f, new Vector3(90, 1, 60), Kit.Mat(Kit.Hex("9aa4ae"), .1f));
            if (kind == "drive")
            {
                Begin(420, 300, 4, ids.Length * 2); int i = 0; foreach (var id in ids)
                {
                    var c = Car.Create(PartDB.Car(id), o + Vector3.right * 8 * i, 0); c.Complete(.95f); c.rb.isKinematic = true; c.enabled = false; bool m = c.Moto; var w = who.Split(','); var q = Girl.Spawn(w[i % w.Length], m ? c.lean : c.transform, c.body.seat + (m ? new Vector3(0, .02f, -.02f) : new Vector3(0, -.02f, 0)), 0, m ? Pose.Ride : Pose.Drive); q.lookAtPlayer = false; foreach (var l in c.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0); for (int f = 0; f < 25; f++) yield return null;
                    Vector3 t = c.transform.position + new Vector3(0, m ? .8f : Mathf.Max(.72f, c.body.seat.y + .42f), c.body.seat.z + .3f); cam.orthographic = true; cam.orthographicSize = m ? .95f : .75f; cam.transform.SetPositionAndRotation(t + Vector3.left * 5, Quaternion.Euler(0, 90, 0)); cam.nearClipPlane = m ? .3f : 5 - c.def.wid / 2 + .20f; Snap();
                    cam.orthographic = false; cam.nearClipPlane = .1f; cam.fieldOfView = 24; if (m) { cam.transform.position = t + new Vector3(-2.2f, .9f, 4); cam.transform.LookAt(t); } else { cam.nearClipPlane = .3f; cam.fieldOfView = 42; cam.transform.position = c.transform.position + new Vector3(-.12f, c.body.seat.y + 1.1f, c.body.seat.z + 2.2f); cam.nearClipPlane = 1.05f; cam.transform.LookAt(c.transform.position + c.body.seat + new Vector3(.05f, .35f, .2f)); } Snap(); i++;
                }
                End("drive"); Debug.Log(Girl.CabReport());
            }
            else if (kind == "step")
            {
                Begin(300, 330, 7, 14); foreach (var id in ids.Take(2)) { var c = Car.Create(PartDB.Car(id), o, 0); c.Complete(.95f); c.rb.isKinematic = true; c.enabled = false; c.body.Door(-1, true); for (int f = 0; f < 60; f++) { c.body.Animate(.05f, 0, 0); } var q = Girl.Spawn(who, c.transform, c.body.seat, 0, Pose.Drive); q.lookAtPlayer = false; Vector3 a = c.SeatPos(0) + new Vector3(0, -.02f, 0), b = new Vector3(-c.def.wid / 2 - .32f, 0, a.z + .15f); foreach (var l in c.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0); for (int f = 0; f < 10; f++) yield return null;
                    for (int s = 0; s < 7; s++) { for (int f = 0; f < 10; f++) { float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((s - 1 + f / 9f) / 6f)); q.pose = k > .72f ? Pose.Idle : k < .22f ? Pose.Drive : Pose.GetOut; q.transform.localPosition = Vector3.Lerp(a, b, k); q.transform.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0, -80, 0), k * 1.7f); yield return null; } cam.fieldOfView = 24; cam.nearClipPlane = .1f; cam.transform.position = o + new Vector3(-3.6f, 1.7f, -3.4f); cam.transform.LookAt(o + new Vector3(-.75f, .75f, a.z + .15f)); Snap(); } c.transform.position += Vector3.down * 20; }
                End("step");
            }
            else if (kind == "faces" || kind == "full")
            {
                bool full = kind == "full"; Begin(full ? 230 : 300, full ? 520 : 340, full ? 8 : 6, ids.Length); int i = 0; string emo = Arg("-emo", "Fun"); foreach (var id in ids) { var q = Girl.Spawn(id, null, o + Vector3.right * 3 * i, 180 + float.Parse(Arg("-yaw", "12"), System.Globalization.CultureInfo.InvariantCulture)); i++; if (!q) { n++; continue; } q.lookAtPlayer = false; q.lookAt = cam.transform; if (emo != "") q.Emote(emo, 9); cam.nearClipPlane = .05f; cam.fieldOfView = 20; var hd = q.transform.position + Vector3.up * (full ? q.Height * .5f : q.Height - .13f); cam.transform.SetPositionAndRotation(hd + new Vector3(0, .02f, full ? -5.3f : -1.15f), Quaternion.identity); for (int f = 0; f < 30; f++) yield return null; if (!full) { cam.transform.position = q.Bone("head").position + new Vector3(0, .065f, -1.15f); } Snap(); Destroy(q.gameObject); }
                End(kind);
            }
            else if (kind == "chibi") { Begin(230, 230, 8, ids.Length * Girl.Moods.Length); foreach (var id in ids) foreach (var m in Girl.Moods) { float t0 = Time.realtimeSinceStartup; Put(Girl.Chibi(id, m), Kit.Hex("7a9ac0")); if (m == "sad") Debug.Log("[chibi] " + (Time.realtimeSinceStartup - t0) * 1000 + " ms"); yield return null; } End("chibi"); }
            else if (kind == "shop") { var l = Cosmetics.All.Where(c => c.cat == who || who == "all").ToList(); Begin(200, 230, 9, l.Count); foreach (var c in l) { Put(c.pic(), Kit.Hex("dfe6f2")); yield return null; } End("shop"); }
            else if (kind == "wear") { Begin(300, 420, 6, ids.Length); foreach (var id in ids) { foreach (var w in id.Split('+')) Cosmetics.Wear("hana_" + w, true); yield return null; Put(Girl.Bust("hana", "Joy"), Kit.Hex("8fa8c8")); foreach (var w in id.Split('+')) Cosmetics.Wear("hana_" + w, false); } End("wear"); }
            else if (kind == "art") { Begin(256, 384, 8, GirlArt.All.Length); for (int i = 0; i < GirlArt.All.Length; i++) Put(Girl.Art(i), Color.gray); End("art"); }
            else if (kind == "cut")
            {
                // -ids name;girl;Pose;yaw;emo;cx;cy;size;car;pitch   cutouts for Tools/girl_art.py
                foreach (var q in System.IO.File.ReadAllLines(Arg("-cuts", "")).Where(l => l.Contains(";") && l[0] != '#').Select(l => l.Split(';'))) { Girl.Cut(System.IO.Path.Combine(dir, q[0] + ".png"), q); yield return null; } Debug.Log("[sheet] cut");
            }
            else if (kind == "bust") { Begin(270, 360, 6, ids.Length); foreach (var id in ids) { var z = id.Split(':'); Put(Girl.Bust(z[0], z.Length > 1 ? z[1] : "Fun"), Kit.Hex("8fa8c8")); yield return null; } End("bust"); }
        }
    }
}
