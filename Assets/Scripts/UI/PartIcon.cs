using System.Collections.Generic;
using UnityEngine;

/// Rendered pictures of parts for the manual and the shop.
public static class PartIcon
{
    static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
    public static Texture2D Get(PartDef d)
    {
        Texture2D t; if (cache.TryGetValue(d.id, out t)) return t; if (Event.current != null && Event.current.type != EventType.Repaint) return null; var g = Kit.Node(null, new Vector3(0, -300, 0), "icon"); PartShapes.Build(d, g.transform, null, 1); Kit.SetLayer(g, 20); foreach (var x in g.GetComponentsInChildren<TextMesh>()) x.gameObject.SetActive(false); var b = Kit.LocalBounds(g); t = Snap(g.transform.position + b.center, Quaternion.Euler(24, 215, 0), Mathf.Max(.03f, b.extents.magnitude) * 3.1f, 26, 384, 320); g.SetActive(false); Object.Destroy(g); cache[d.id] = t; return t;
    }
    public static Texture2D Snap(Vector3 target, Quaternion rot, float dist, float fov, int w, int h, Color? bg = null)
    {
        var cg = new GameObject("snapcam"); var c = cg.AddComponent<Camera>(); c.enabled = false; c.cullingMask = 1 << 20; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = bg ?? new Color(0, 0, 0, 0); c.fieldOfView = fov; c.nearClipPlane = .01f; c.farClipPlane = dist * 3 + 5; c.transform.rotation = rot; c.transform.position = target - rot * Vector3.forward * dist; var l = Kit.Lamp(cg.transform, new Vector3(-.3f, .5f, 0), Color.white, dist * 4, 1.1f); l.cullingMask = 1 << 20; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); c.targetTexture = rt; c.Render(); var o = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(true); t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 6; RenderTexture.active = o; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); cg.SetActive(false); Object.Destroy(cg); return t;
    }
}
