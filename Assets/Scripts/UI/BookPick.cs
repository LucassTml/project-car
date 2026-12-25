using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// Mouse on the manual's 3D pictures: turn, zoom, and point at a piece. Every piece is drawn once more with its number as colour into a small hidden picture;
/// the pixel under the mouse says which piece it is, exact even for thin or moving ones and without cooking any colliders.
public partial class BookStage
{
    public class Piece { public string name, page; public System.Action act; public Renderer[] rs; public int[] subs; public bool top, off; }
    readonly List<Piece> pieces = new List<Piece>(); readonly HashSet<Renderer> taken = new HashSet<Renderer>(); int hover = -1; float uYaw, uPitch, uZoom = 1, frozen, askT, moved; bool held; Vector2 mouse = new Vector2(-1, -1); int mouseFrame = -9;
    RenderTexture idRt; CommandBuffer cbId, cbHi; Material pick; static readonly int IdProp = Shader.PropertyToID("_BookId"); System.Action<AsyncGPUReadbackRequest> got; int asked; const int IW = 500;
    /// Tests: pretend the mouse is here in the picture (0..1, from the bottom left).
    public static string Key { get { return I ? I.cur : ""; } } public static Vector2? Fake; public static string HoverName { get { return I && I.hover >= 0 && I.hover < I.pieces.Count ? I.pieces[I.hover].name : null; } } public static int PieceCount { get { return I ? I.pieces.Count : 0; } }

    /// Makes a part of the scene clickable. Whoever comes first owns the meshes, so add small things before the big ones around them.
    Piece Add(GameObject g, string name, string page, System.Action act = null)
    {
        var l = new List<Renderer>(); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) if (r.enabled && !r.GetComponent<TextMesh>() && taken.Add(r)) l.Add(r); if (l.Count == 0 || pieces.Count > 250) return null; var p = new Piece { name = name, page = page, act = act, rs = l.ToArray(), subs = l.Select(r => { var f = r.GetComponent<MeshFilter>(); return f && f.sharedMesh ? f.sharedMesh.subMeshCount : 0; }).ToArray() }; pieces.Add(p); return p;
    }
    GameObject Tag(GameObject g, string fam, string name = null) { Add(g, name ?? PartDB.Fam[fam].title, fam); return g; }
    void AddSlots(Assembly a, System.Func<Slot, bool> top = null) { foreach (var s in a.slots) { var p = Add(s.anchor.gameObject, a.Label(s), s.def.fam); if (p != null && top != null) p.top = top(s); } }

    void PickSetup()
    {
        pick = new Material(Kit.Sh("BookPick")); cbId = new CommandBuffer { name = "book id" }; cbHi = new CommandBuffer { name = "book glow" }; cam.AddCommandBuffer(CameraEvent.AfterForwardAlpha, cbHi); cam.AddCommandBuffer(CameraEvent.AfterEverything, cbId); got = Got;
    }
    void PickClear() { pieces.Clear(); taken.Clear(); hover = -1; asked++; Reset(); }
    void Reset() { uYaw = uPitch = 0; uZoom = 1; held = false; }
    static void Draw(CommandBuffer cb, Material m, Piece p, int pass) { for (int i = 0; i < p.rs.Length; i++) { var r = p.rs[i]; if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue; for (int s = 0; s < p.subs[i]; s++) cb.DrawRenderer(r, m, s, pass); } }
    void DrawIds()
    {
        int h = Mathf.Max(8, IW * rt.height / rt.width); if (!idRt || idRt.height != h) { DropId(); idRt = new RenderTexture(IW, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point }; }
        cbId.SetRenderTarget(idRt); cbId.ClearRenderTarget(true, true, Color.clear); for (int k = 0; k < 2; k++) for (int i = 0; i < pieces.Count; i++) { var p = pieces[i]; if (p.off || p.top != (k == 1)) continue; cbId.SetGlobalVector(IdProp, new Vector4((i + 1) / 255f, 0, 0, 1)); Draw(cbId, pick, p, k); }
    }
    void DropId() { if (idRt) { idRt.Release(); Destroy(idRt); idRt = null; } }
    /// Before the picture is taken: what glows, and whether we need to know what is under the mouse.
    bool PickBefore()
    {
        cbHi.Clear(); cbId.Clear(); if (Fake != null) { mouse = Fake.Value; mouseFrame = Time.frameCount; } bool on = mouseFrame >= Time.frameCount - 2 && pieces.Count > 0 && GUIUtility.hotControl != dragId; if (!on && GUIUtility.hotControl != dragId) hover = -1; if (hover >= 0 && hover < pieces.Count) Draw(cbHi, pick, pieces[hover], 2);
        if (!on || Time.unscaledTime < askT) return false; askT = Time.unscaledTime + .05f; DrawIds(); return true;
    }
    void PickAfter() { int x = Mathf.Clamp((int)(mouse.x * idRt.width), 0, idRt.width - 1), y = Mathf.Clamp((int)(mouse.y * idRt.height), 0, idRt.height - 1); serial = asked; AsyncGPUReadback.Request(idRt, 0, x, 1, y, 1, 0, 1, TextureFormat.RGBA32, got); }
    int serial; void Got(AsyncGPUReadbackRequest q) { if (!this || q.hasError || serial != asked) return; int n = q.GetData<Color32>()[0].r - 1; if (mouseFrame >= Time.frameCount - 4) hover = n < pieces.Count ? n : -1; }

    int dragId = -1; static readonly int DragHash = "bookstage".GetHashCode();
    /// Call right after drawing the picture into r. Returns the page to open when a piece was clicked.
    public static string Interact(Rect r) { return I && I.root ? I.Use(r) : null; }
    string Use(Rect r)
    {
        var e = Event.current; int id = GUIUtility.GetControlID(DragHash, FocusType.Passive, r); dragId = id; bool inside = r.Contains(e.mousePosition) && !((held || uZoom != 1) && new Rect(r.xMax - 50, r.y + 8, 42, 42).Contains(e.mousePosition)); if (inside && GUI.enabled) { mouse = new Vector2((e.mousePosition.x - r.x) / r.width, 1 - (e.mousePosition.y - r.y) / r.height); mouseFrame = Time.frameCount; } string go = null;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown: if (inside && e.button < 2) { if (e.clickCount == 2 && hover < 0) Reset(); GUIUtility.hotControl = id; moved = 0; e.Use(); } break;
            case EventType.MouseDrag: if (GUIUtility.hotControl == id) { moved += e.delta.magnitude; if (moved > 5) { if (!held) { held = true; frozen = Sway; } uYaw += e.delta.x * .4f; uPitch = Mathf.Clamp(uPitch + e.delta.y * .3f, -85 - pitch, 85 - pitch); } e.Use(); } break;
            case EventType.MouseUp: if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); if (moved <= 5 && inside && hover >= 0 && hover < pieces.Count) { var p = pieces[hover]; if (p.act != null) { Sfx.Play("click"); p.act(); } else go = p.page; } } break;
            case EventType.ScrollWheel: if (inside) { uZoom = Mathf.Clamp(uZoom * Mathf.Exp(e.delta.y * .06f), .3f, 2.2f); e.Use(); } break;
        }
        if (e.type == EventType.Repaint && (inside || Fake != null))
        {
            if (hover >= 0 && hover < pieces.Count) { var p = pieces[hover]; float px = r.x + mouse.x * r.width, py = r.yMax - mouse.y * r.height, w = Mathf.Max(UI.Width(p.name, UI.Bold) * 21 / 22f + 36, p.page != null || p.act != null ? 150 : 60); var c = new Rect(Mathf.Clamp(px - w / 2, r.x + 4, r.xMax - w - 4), py - 74 < r.y + 4 ? py + 28 : py - 74, w, p.page != null || p.act != null ? 54 : 34); UI.Chip(new Rect(c.x + 3, c.y + 4, c.width, c.height), new Color(.2f, .05f, .1f, .3f), 12); UI.Chip(c, Kit.Hex("5a2140"), 12); UI.T(new Rect(c.x, c.y + 1, w, 32), p.name, UI.Bold, 20, TextAnchor.MiddleCenter, Color.white); if (c.height > 40) UI.T(new Rect(c.x, c.y + 28, w, 22), p.act != null ? "clique para mexer" : "clique para abrir", UI.Bold, 14, TextAnchor.MiddleCenter, Kit.Hex("ffc2dc")); }
            else if (!held && GUIUtility.hotControl == 0) UI.T(new Rect(r.x + 14, r.yMax - 34, r.width - 28, 28), "arraste para girar, use a roda para aproximar", UI.Hand, 19, TextAnchor.MiddleLeft, new Color(.45f, .28f, .36f, .8f));
        }
        if ((held || uZoom != 1) && UI.Button(new Rect(r.xMax - 50, r.y + 8, 42, 42), "", false, true, "360")) Reset(); return go;
    }
    float Sway { get { return spin > 0 ? Mathf.Sin(clock * .35f) * spin * 2 : 0; } }

    // ---------- tests ----------
    /// How much of the picture is not background (0..1), which pieces can be seen, and whether the number picture lines up with the real camera.
    public static float Audit(out int seen, out string wrong)
    {
        seen = 0; wrong = ""; if (!I || !I.root) return 0; var s = I; s.DrawIds(); s.cam.Render(); s.cbId.Clear(); var o = RenderTexture.active; var t = new Texture2D(s.rt.width, s.rt.height, TextureFormat.RGBA32, false); RenderTexture.active = s.rt; t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); var px = t.GetPixels32(); var bg = px[0]; int n = 0, all = 0; for (int i = 0; i < px.Length; i += 7) { all++; if (Mathf.Abs(px[i].r - bg.r) + Mathf.Abs(px[i].g - bg.g) + Mathf.Abs(px[i].b - bg.b) > 24) n++; }
        t.Reinitialize(s.idRt.width, s.idRt.height); RenderTexture.active = s.idRt; t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); px = t.GetPixels32(); RenderTexture.active = o; var box = new Dictionary<int, Vector4>(); for (int y = 0; y < t.height; y++) for (int x = 0; x < t.width; x++) { int k = px[y * t.width + x].r; if (k == 0) continue; Vector4 b; if (!box.TryGetValue(k, out b)) b = new Vector4(x, y, x, y); box[k] = new Vector4(Mathf.Min(b.x, x), Mathf.Min(b.y, y), Mathf.Max(b.z, x), Mathf.Max(b.w, y)); }
        seen = box.Count; foreach (var kv in box) { if (kv.Key > s.pieces.Count) { wrong += " number " + kv.Key; continue; } var p = s.pieces[kv.Key - 1]; Vector2 lo = new Vector2(9, 9), hi = new Vector2(-9, -9); foreach (var r in p.rs) { if (!r) continue; var b = r.bounds; for (int i = 0; i < 8; i++) { var v = s.cam.WorldToViewportPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } } var q = kv.Value; float e = .02f; if (q.x / t.width < lo.x - e || q.z / t.width > hi.x + e || q.y / t.height < lo.y - e || q.w / t.height > hi.y + e) wrong += " " + p.name; }
        Destroy(t); return n / (float)all;
    }
}
