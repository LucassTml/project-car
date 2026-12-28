using UnityEngine;

/// The quiet way to show a place: four thin arcs on the ground, nothing glowing, no beam. The small arrow on the screen does the rest.
public static class Marks
{
    static Material line; static Mesh quad;
    static Material Line { get { if (line) return line; const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 }; var px = new Color32[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Repeat(Mathf.Atan2(v, u) * Mathf.Rad2Deg + 45, 90) - 45; float ring = Mathf.Clamp01(1 - (Mathf.Abs(r - .95f) - .012f) * 90) * Mathf.Clamp01((27 - Mathf.Abs(a)) * .5f); px[y * N + x] = new Color(1, 1, 1, ring); } t.SetPixels32(px); t.Apply(true, true); line = new Material(Kit.Sh("Particle")) { mainTexture = t, color = new Color(1, .96f, .88f, .62f) }; return line; } }
    /// Four arcs of radius r, a hand above the ground.
    public static Transform Ground(Transform parent, float r)
    {
        if (!quad) { quad = new Mesh { name = "marca", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, colors = new[] { Color.white, Color.white, Color.white, Color.white } }; quad.RecalculateNormals(); quad.RecalculateBounds(); }
        var g = new GameObject("marca"); g.transform.SetParent(parent, false); g.transform.localPosition = Vector3.up * .035f; g.transform.localScale = new Vector3(r, 1, r); g.AddComponent<MeshFilter>().sharedMesh = quad; var m = g.AddComponent<MeshRenderer>(); m.sharedMaterial = Line; m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; m.receiveShadows = false; RaycastHit h; if (Physics.Raycast(parent.position + Vector3.up * 2.5f, Vector3.down, out h, 8, 1, QueryTriggerInteraction.Ignore) && h.normal.y > .5f) g.transform.rotation = Quaternion.FromToRotation(Vector3.up, h.normal); return g.transform;
    }
    static Texture2D tip; /// Small arrow for the screen: white with a soft dark edge.
    public static Texture2D Tip { get { if (tip) return tip; const int n = 64; tip = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = Mathf.Abs((x + .5f) / n * 2 - 1), v = (y + .5f) / n * 2 - 1, d = Mathf.Abs(v + .42f - u * .92f) * .74f; if (u > .72f) d = new Vector2(u - .72f, v + .42f - .72f * .92f).magnitude; float a = Mathf.Clamp01((.115f - d) * 22), s = Mathf.Clamp01((.30f - d) * 4) * .45f; float o = a + s * (1 - a); var c = Color.Lerp(new Color(.08f, .06f, .1f), new Color(1, .97f, .9f), o > 0 ? a / o : 0); c.a = o; tip.SetPixel(x, y, c); } tip.Apply(); return tip; } }
}
