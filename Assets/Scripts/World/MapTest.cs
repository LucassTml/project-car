using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

/// Self-test "mapcost": what the street scenery costs at three fixed places, without people and cars, at quality 2 and 0. Numbers for before / after comparisons.
public partial class SelfTest
{
    IEnumerator MapCost()
    {
        var g = Game.I; var p = g.player; g.hour = 11; Hud.Hide = true; Gfx.VSync = false; var names = new[] { "Batches Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" }; var rec = names.Select(n => ProfilerRecorder.StartNew(ProfilerCategory.Render, n)).ToArray();
        foreach (int q in new[] { 2, 0 }) foreach (var v in new[] { new KeyValuePair<string, Vector4>("rua", new Vector4(-62, .1f, 5.6f, 90)), new KeyValuePair<string, Vector4>("oficina", new Vector4(8, .1f, -4.8f, -60)), new KeyValuePair<string, Vector4>("centro", new Vector4(-115, .1f, 236, 0)) })
        {
            Gfx.SetQuality(q); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; p.Teleport(v.Value, v.Value.w); yield return new WaitForSeconds(3.5f); foreach (var x in FindObjectsByType<Girl>(FindObjectsSortMode.None)) if (!x.isPlayer) x.gameObject.SetActive(false); foreach (var c in Car.All.ToList()) if (c) c.gameObject.SetActive(false); yield return null; yield return null;
            var sum = new double[4]; float t = 0; int n = 0; var fr = new List<float>(); while (n < 150) { yield return null; n++; fr.Add(Time.unscaledDeltaTime * 1000); for (int i = 0; i < 4; i++) sum[i] += rec[i].LastValue; } fr.Sort(); t = fr[n / 2]; P("COST q" + q + " " + v.Key + "  batches " + (sum[0] / n).ToString("F0") + "  setpass " + (sum[1] / n).ToString("F0") + "  tris " + (sum[2] / n / 1000).ToString("F0") + "k  casters " + (sum[3] / n).ToString("F0") + "  median " + t.ToString("F2") + " ms");
            if (q == 2) foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(x => x.isVisible && x.GetComponent<MeshFilter>() && x.GetComponent<MeshFilter>().sharedMesh).OrderByDescending(x => x.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)).Take(12)) P("  big " + (r.transform.parent ? r.transform.parent.name : "") + "/" + r.name + " " + r.sharedMaterial.name + " at " + r.bounds.center.ToString("F0") + " size " + r.bounds.size.ToString("F0") + "  tris " + r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3000 + "k layer " + r.gameObject.layer);
            if (q == 2) foreach (var gr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(x => x.isVisible).GroupBy(x => { var t = x.transform; string a = x.name; while (t.parent && t.parent.parent) t = t.parent; return (t.parent ? t.parent.name : "") + "/" + t.name + " L" + x.gameObject.layer + " " + (x.sharedMaterial ? x.sharedMaterial.shader.name : ""); }).OrderByDescending(x => x.Count()).Take(22)) P("  who " + gr.Key + "  " + gr.Count() + "  casting " + gr.Count(x => x.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off));
            var d = new Dictionary<string, Vector3Int>(); foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var mf = r.GetComponent<MeshFilter>(); if (!r.isVisible || !mf || !mf.sharedMesh || !r.sharedMaterial) continue; string k = r.gameObject.layer + " " + r.sharedMaterial.name + " " + (mf.name == "merged" ? "M" : mf.sharedMesh.name); int tr = 0; for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) tr += (int)mf.sharedMesh.GetIndexCount(s) / 3; Vector3Int o; d.TryGetValue(k, out o); d[k] = o + new Vector3Int(1, tr, r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off ? 0 : tr); } if (q == 2) foreach (var kv in d.OrderByDescending(x => x.Value.y).Take(16).Concat(d.OrderByDescending(x => x.Value.x).Take(8))) P("  top " + kv.Key + "  objects " + kv.Value.x + "  tris " + kv.Value.y / 1000 + "k  casting " + kv.Value.z / 1000 + "k");
        }
        foreach (var kv in Town.Heavy.OrderByDescending(x => x.Value.y).Take(45)) P("  heavy " + kv.Key + "  n " + kv.Value.x + "  tris " + kv.Value.y / 1000 + "k"); long all = 0; int cnt = 0; foreach (var f in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (f.name == "merged" && f.sharedMesh) { cnt++; all += f.sharedMesh.GetIndexCount(0) / 3; } P("COST merged meshes " + cnt + "  tris " + all / 1000 + "k"); foreach (var r in rec) r.Dispose();
    }
}
