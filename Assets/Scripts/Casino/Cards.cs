using System.Collections.Generic;
using UnityEngine;

/// Real playing cards and casino chips lying on tables. Local axes of a card: face up = +Y, top of the card = -Z (players sit on the +Z side).
public static class Cards
{
    public const float W = .112f, H = .157f; static readonly Mesh[] mesh = new Mesh[52]; static Material mat, chipMat; static readonly Mesh[] chip = new Mesh[6];
    public static readonly Quaternion Up = Quaternion.identity, Down = Quaternion.Euler(0, 0, 180);
    public static Texture2D Tex(string n) { var t = Resources.Load<Texture2D>("fun/" + n); if (t) { t.anisoLevel = 9; t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; } else Debug.LogError("no fun/" + n); return t; }
    public static Material Mat { get { if (!mat) mat = Kit.TexMat(Tex("cards"), .3f, null, new Color(.76f, .76f, .76f)); return mat; } }
    static Vector2 Uv(int cell, float u, float v) { const float e = .012f; u = e + u * (1 - 2 * e); v = e + v * (1 - 2 * e); return new Vector2((cell % 10 + u) / 10, 1 - (cell / 10 + 1 - v) / 6); }
    public static Mesh Mesh(int c)
    {
        if (mesh[c]) return mesh[c]; var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>(); var ring = new List<Vector2>(); const float r = .009f;
        for (int q = 0; q < 4; q++) for (int i = 0; i < 4; i++) { float a = (q * 90 + i * 30) * Mathf.Deg2Rad; ring.Add(new Vector2((q == 0 || q == 3 ? 1 : -1) * (W / 2 - r) + Mathf.Cos(a) * r, (q < 2 ? 1 : -1) * (H / 2 - r) + Mathf.Sin(a) * r)); }
        for (int s = 0; s < 2; s++) { int b = v.Count; float y = s == 0 ? .0005f : -.0005f; foreach (var p in ring) { v.Add(new Vector3(p.x, y, p.y)); n.Add(s == 0 ? Vector3.up : Vector3.down); float u = .5f - p.x / W; uv.Add(Uv(s == 0 ? c : 52, s == 0 ? u : 1 - u, .5f - p.y / H)); } for (int i = 2; i < ring.Count; i++) { if (s == 0) { t.Add(b); t.Add(b + i); t.Add(b + i - 1); } else { t.Add(b); t.Add(b + i - 1); t.Add(b + i); } } }
        return mesh[c] = Kit.Make(v, t, uv, n);
    }
    public static Transform Make(int c, Transform parent, Vector3 pos, Quaternion rot) { var g = Kit.MeshObj(parent, Mesh(c), Mat, pos, null, null, "card"); g.transform.localRotation = rot; return g.transform; }

    // ---------- chips ----------
    public static readonly int[] Val = { 5, 10, 25, 50, 100, 500 }; public const float ChipR = .031f, ChipH = .0085f;
    public static Mesh ChipMesh(int i)
    {
        if (chip[i]) return chip[i]; var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>(); const int S = 24; const float bev = .0014f; Vector2 c = new Vector2((i % 3 + .5f) * 341 / 1024f, 1 - (i / 3 + .5f) * 341 / 1024f); float cr = 166 / 1024f, vs = 1 - (690 + i * 55 + 25) / 1024f, vh = 20 / 1024f;
        v.Add(new Vector3(0, ChipH, 0)); uv.Add(c); n.Add(Vector3.up); for (int k = 0; k <= S; k++) { float a = k * 2 * Mathf.PI / S; v.Add(new Vector3(Mathf.Cos(a) * (ChipR - bev), ChipH, Mathf.Sin(a) * (ChipR - bev))); uv.Add(c + new Vector2(-Mathf.Cos(a), -Mathf.Sin(a)) * cr); n.Add(Vector3.up); if (k > 0) { t.Add(0); t.Add(k + 1); t.Add(k); } }
        for (int row = 0; row < 3; row++) { int b = v.Count; float y0 = row == 0 ? 0 : row == 1 ? 0 : ChipH - bev, y1 = row == 0 ? 0 : row == 1 ? ChipH - bev : ChipH, r1 = row == 2 ? ChipR - bev : ChipR; if (row == 0) continue; for (int k = 0; k <= S; k++) { float a = k * 2 * Mathf.PI / S; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * ChipR + Vector3.up * y0); v.Add(d * r1 + Vector3.up * y1); uv.Add(new Vector2((float)k / S, vs - vh + 2 * vh * y0 / ChipH)); uv.Add(new Vector2((float)k / S, vs - vh + 2 * vh * y1 / ChipH)); n.Add(row == 2 ? (d + Vector3.up).normalized : d); n.Add(row == 2 ? (d + Vector3.up).normalized : d); if (k > 0) { int q = b + k * 2; t.AddRange(new[] { q - 2, q - 1, q + 1, q - 2, q + 1, q }); } } }
        return chip[i] = Kit.Make(v, t, uv, n);
    }
    public static Material ChipMat { get { if (!chipMat) chipMat = Kit.TexMat(Tex("chips"), .55f, null, new Color(.85f, .85f, .85f)); return chipMat; } }
    public static Transform Chip(int den, Transform parent, Vector3 pos) { var g = Kit.MeshObj(parent, ChipMesh(den), ChipMat, pos, new Vector3(0, Random.Range(0, 360), 0), null, "chip"); return g.transform; }
    /// Greedy change: chip indices for an amount (rounded down to 5).
    public static List<int> Change(int v) { var l = new List<int>(); for (int i = 5; i >= 0; i--) while (v >= Val[i] && l.Count < 40) { l.Add(i); v -= Val[i]; } return l; }
    public static int Den(int value) { int i = 0; while (i < 5 && value >= Val[i + 1]) i++; return i; }
    /// Merge a decorative pile into one object.
    public static GameObject Pile(Transform parent, Vector3 pos, int den, int n) { var g = Kit.Node(parent, pos, "pile" + Val[den]); for (int i = 0; i < n; i++) Chip(den, g.transform, new Vector3(Random.Range(-.0012f, .0012f), i * ChipH, Random.Range(-.0012f, .0012f))); Art.Merge(g); return g; }
}

/// A stack of chips on a table spot. Grows chip by chip with a small flight from wherever the chips come from.
public class ChipStack
{
    public readonly Transform root; public readonly List<int> den = new List<int>(); readonly List<Transform> obj = new List<Transform>(); public Vector3 pos; public int Value { get { int v = 0; foreach (int d in den) v += Cards.Val[d]; return v; } }
    public ChipStack(Transform root, Vector3 pos) { this.root = root; this.pos = pos; }
    Vector3 At(int i) { int col = i / 10; return pos + new Vector3(col % 2 == 1 ? -.066f * (col + 1) / 2 : .066f * col / 2, i % 10 * Cards.ChipH, 0); }
    public void Add(int d, Vector3 from, float delay = 0) { var t = Cards.Chip(d, root, from); den.Add(d); obj.Add(t); Tw.Move(t, At(den.Count - 1) + new Vector3(Random.Range(-.0015f, .0015f), 0, Random.Range(-.0015f, .0015f)), Quaternion.Euler(0, Random.Range(0, 360), 0), .24f, .09f, delay, () => Sfx.At("chips", root.TransformPoint(pos), .55f, Random.Range(.95f, 1.1f))); }
    public void Add(int amount, Vector3 from, bool change) { int k = 0; foreach (int d in Cards.Change(amount)) Add(d, from, k++ * .05f); }
    public int Pop(Vector3 to) { if (den.Count == 0) return 0; int i = den.Count - 1, v = Cards.Val[den[i]]; var t = obj[i]; den.RemoveAt(i); obj.RemoveAt(i); Tw.Move(t, to, t.localRotation, .22f, .08f, 0, () => { if (t) Object.Destroy(t.gameObject); }); Sfx.At("chips", root.TransformPoint(pos), .5f); return v; }
    /// Slide everything away and forget it.
    public void Clear(Vector3 to, float delay = 0) { for (int i = 0; i < obj.Count; i++) { var t = obj[i]; Tw.Move(t, to + Vector3.up * (i % 8) * Cards.ChipH, t.localRotation, .45f, .03f, delay + i * .012f, () => { if (t) Object.Destroy(t.gameObject); }); } if (obj.Count > 0) Sfx.At("chips", root.TransformPoint(pos), .6f, .9f); obj.Clear(); den.Clear(); }
    public void Drop() { foreach (var t in obj) if (t) Object.Destroy(t.gameObject); obj.Clear(); den.Clear(); }
}
