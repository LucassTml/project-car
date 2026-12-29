using System.Collections.Generic;
using UnityEngine;

/// Rear-engined bodies are open between the cabin wall and the tail: through the rear window one looked straight onto the engine. This is the carpeted cover over it.
/// It swings up against the cabin wall together with the engine lid, so everything stays in reach.
public static class CarDeck
{
    struct D { public float a, b, y, w; public D(float a, float b, float y, float w) { this.a = a; this.b = b; this.y = y; this.w = w; } }
    /// a = front edge (cabin wall), b = rear edge, y = height, w = half width. Metres, local to the car.
    static readonly Dictionary<string, D> Table = new Dictionary<string, D> {
        { "fusca", new D(-.96f, -1.17f, .89f, .56f) }, { "brasilia", new D(-1.31f, -1.84f, .85f, .66f) }, { "puma", new D(-.93f, -1.62f, .765f, .64f) }, { "p911", new D(-1.03f, -1.62f, .80f, .56f) }, { "gt3", new D(-1.07f, -1.86f, .80f, .62f) },
        { "kombi", new D(-1.25f, -2.10f, .82f, .72f) }, { "furgao", new D(-1.25f, -2.10f, .82f, .72f) }, { "kombipk", new D(-1.25f, -2.10f, .82f, .72f) }, { "besta", new D(-1.25f, -2.16f, .84f, .72f) }, { "sprinter", new D(-1.25f, -2.56f, .84f, .80f) } };
    /// Front and rear edge of the opening (z), or false when this body has no such cover.
    public static bool Range(string id, out float front, out float rear) { D q; bool ok = Table.TryGetValue(id, out q); front = q.a; rear = q.b; return ok; }
    static Material mat, rib;

    public static Transform Make(CarDef d, Transform root, List<Renderer> list)
    {
        D q; if (!Table.TryGetValue(d.id, out q)) return null; if (!mat) { mat = Kit.Mat(Kit.Hex("2f2a2b"), .08f); rib = Kit.Mat(Kit.Hex("1b181a"), .2f); }
        float len = q.a - q.b; var g = Kit.Node(root, new Vector3(0, q.y, q.a), "deck").transform; Kit.Box(g, new Vector3(0, -.008f, -len / 2), new Vector3(q.w * 2, .016f, len), mat, false); for (int i = 0; i < 5; i++) Kit.Box(g, new Vector3((i - 2) * q.w * .42f, .002f, -len / 2), new Vector3(.03f, .010f, len - .06f), rib, false);
        Town.Merge(g, 0); foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; list.Add(r); } return g;
    }
    public static void Swing(Transform deck, float open) { if (deck) deck.localEulerAngles = new Vector3(84 * open, 0, 0); }
}
