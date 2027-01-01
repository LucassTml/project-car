using System.Collections.Generic;
using UnityEngine;

/// The way to a place: right click on a map. Shortest path over the roads (and the track), drawn on both maps.
public class Route : MonoBehaviour
{
    public static Route I; public static bool On; public static Vector3 Goal; public static float Left; public static readonly List<Vector3> Path = new List<Vector3>();
    struct Node { public Vector3 p; public List<int> to; } static readonly List<Node> net = new List<Node>(); static Texture2D sheet; static Color32[] px; const int W = 1024; static readonly int H = Mathf.RoundToInt(W * WorldMap.World.height / WorldMap.World.width); /* the sheet always has the shape of the map: with a fixed height the line was drawn beside the roads after the map had grown */
    float think, drawnAt = 1e9f; int at;

    static Vector3 Me { get { var p = Game.I.player; return p.Driving ? p.car.transform.position : p.transform.position; } }
    public static void To(Vector3 w) { if (!I) I = new GameObject("Route").AddComponent<Route>(); Goal = w; Goal.y = 0; On = true; I.Find(); Sfx.Play("tick"); }
    public static void Clear() { On = false; Path.Clear(); }
    void OnDestroy() { if (I == this) { I = null; On = false; Path.Clear(); net.Clear(); } }

    static void Line(System.Func<int, Vector3> P, int n, bool closed)
    { int first = net.Count; for (int i = 0; i < n; i++) { net.Add(new Node { p = P(i), to = new List<int>(4) }); if (i > 0) Link(first + i - 1, first + i); } if (closed && n > 2) Link(first + n - 1, first); }
    static void Link(int a, int b) { net[a].to.Add(b); net[b].to.Add(a); }
    static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
    static void Net()
    {
        if (net.Count > 0) return; var ends = new List<Vector2Int>();
        foreach (var r in Roads.All) { int n = Mathf.Max(2, Mathf.RoundToInt(r.Length / 6)), f = net.Count; var q = r; Line(i => q.At(q.Length * i / (q.closed ? n : n - 1f), out _), n, r.closed); ends.Add(new Vector2Int(f, f + n)); }
        if (TrackMap.p != null && TrackMap.p.Length > 8) { int st = Mathf.Max(1, Mathf.RoundToInt(6 / Mathf.Max(.5f, Flat(TrackMap.p[0], TrackMap.p[1])))), n = TrackMap.p.Length / st, f = net.Count; Line(i => TrackMap.p[i * st], n, true); ends.Add(new Vector2Int(f, f + n)); }
        // where two roads meet: every pair of roads is joined at its closest point (or points, for roads that cross twice)
        for (int a = 0; a < ends.Count; a++) for (int b = a + 1; b < ends.Count; b++) { bool track = b == ends.Count - 1 && TrackMap.p != null; float lim = !track && Roads.All[b].id == "parque" ? 21 : 13;  if (track) { if (Roads.All[a].id == "autodromo") { int e = ends[a].y - 1, to = ends[b].x; for (int j = ends[b].x; j < ends[b].y; j++) if (Flat(net[e].p, net[j].p) < Flat(net[e].p, net[to].p)) to = j; Link(e, to); } continue; } int last = -99; for (int i = ends[a].x; i < ends[a].y; i++) { float best = lim; int to = -1; for (int j = ends[b].x; j < ends[b].y; j++) { float d = Flat(net[i].p, net[j].p); if (d < best) { best = d; to = j; } } if (to < 0) continue; bool local = true; for (int k = Mathf.Max(ends[a].x, i - 2); k < Mathf.Min(ends[a].y, i + 3); k++) if (k != i && Flat(net[k].p, net[to].p) < best) local = false; if (local && i - last > 2) { Link(i, to); last = i; } } }
    }
    static int Near(Vector3 p) { int b = 0; float d = 1e9f; for (int i = 0; i < net.Count; i++) { float q = Flat(net[i].p, p); if (q < d) { d = q; b = i; } } return b; }
    void Find()
    {
        Net(); Path.Clear(); at = 0; var me = Me; int s = Near(me), g = Near(Goal), n = net.Count; var dist = new float[n]; var prev = new int[n]; var done = new bool[n]; for (int i = 0; i < n; i++) { dist[i] = 1e9f; prev[i] = -1; } dist[s] = 0;
        var open = new List<int> { s }; while (open.Count > 0) { int bi = 0; for (int i = 1; i < open.Count; i++) if (dist[open[i]] < dist[open[bi]]) bi = i; int u = open[bi]; open[bi] = open[open.Count - 1]; open.RemoveAt(open.Count - 1); if (done[u]) continue; done[u] = true; if (u == g) break; foreach (int v in net[u].to) { float d = dist[u] + Flat(net[u].p, net[v].p); if (d < dist[v]) { dist[v] = d; prev[v] = u; open.Add(v); } } }
        if (Flat(me, Goal) < Flat(me, net[s].p) + Flat(net[g].p, Goal) || dist[g] > 1e8f) { Path.Add(me); } else { for (int u = g; u >= 0; u = prev[u]) Path.Add(net[u].p); Path.Reverse(); while (Path.Count > 1 && Flat(me, Path[1]) < Flat(Path[0], Path[1])) Path.RemoveAt(0); if (Flat(me, Path[0]) > 4) Path.Insert(0, me); }
        var e = Goal; e.y = Land.Y(e.x, e.z); if (Path.Count > 1 && Flat(Path[Path.Count - 1], Path[Path.Count - 2]) + Flat(Path[Path.Count - 2], e) - Flat(Path[Path.Count - 1], e) < .8f) Path.RemoveAt(Path.Count - 1); Path.Add(e); Measure(me); Paint();
    }
    void Measure(Vector3 me)
    {
        // the closest stretch of the path near the one we were on
        float best = 1e9f; int b = at; for (int i = Mathf.Max(0, at - 3); i < Mathf.Min(Path.Count - 1, at + 30); i++) { float d = Off(me, Path[i], Path[i + 1]); if (d < best - .01f) { best = d; b = i; } } at = b; off = best; Left = 0; if (Path.Count < 2) return; Left = Flat(me, Path[at + 1]); for (int i = at + 1; i < Path.Count - 1; i++) Left += Flat(Path[i], Path[i + 1]);
    }
    float off; static float Off(Vector3 q, Vector3 a, Vector3 b) { a.y = b.y = q.y = 0; var d = b - a; float t = Mathf.Clamp01(Vector3.Dot(q - a, d) / Mathf.Max(.01f, d.sqrMagnitude)); return (a + d * t - q).magnitude; }
    void Update()
    {
        if (!On || !Game.I || Game.I.title || !Game.I.player) { return; } if ((think -= Time.deltaTime) > 0) return; think = .15f; var me = Me; if (Flat(me, Goal) < 13) { Clear(); Sfx.Play("coin"); Game.I.Say("Você chegou.", UI.Green); return; }
        Measure(me); if (off > 26 && Path.Count > 2) { Find(); } else if (drawnAt - Left > 40) Paint();
    }
    /// The line as a see-through sheet of the same size as the map's paper.
    void Paint()
    {
        drawnAt = Left; if (!sheet) { sheet = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; px = new Color32[W * H]; } System.Array.Clear(px, 0, px.Length); var R = WorldMap.World; float k = W / R.width; Color32 dark = new Color32(70, 8, 8, 255), pink = Look.Kawaii ? new Color32(255, 80, 150, 255) : new Color32(226, 38, 30, 255); /* red: nothing else on the map is */
        for (int pass = 0; pass < 2; pass++) for (int i = at; i < Path.Count - 1; i++) { var a = i == at ? Me : Path[i]; var b = Path[i + 1]; float d = Flat(a, b); for (float s = 0; s <= d; s += 1) { var p = Vector3.Lerp(a, b, s / Mathf.Max(.01f, d)); int cx = (int)((p.x - R.xMin) * k), cy = (int)((p.z - R.yMin) * k), r = pass == 0 ? 4 : 2; for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r + 1 && cx + x >= 0 && cx + x < W && cy + y >= 0 && cy + y < H) px[(cy + y) * W + cx + x] = pass == 0 ? dark : pink; } }
        sheet.SetPixels32(px); sheet.Apply(false);
    }
    public static bool Shape() { return sheet && Mathf.Abs(sheet.height / (float)sheet.width - WorldMap.World.height / WorldMap.World.width) < .002f; }
    public static void Draw(Rect r) { if (On && sheet) GUI.DrawTexture(r, sheet); }
}
