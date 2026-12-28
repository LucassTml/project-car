using UnityEngine;

/// The metal detector in Hana's hands: she sweeps the coil over the sand, the box shows how strong the signal is. What counts is where the coil is, not where the feet are.
public class DetectorTool : MonoBehaviour
{
    Player p; Transform coil, box; Material led, ring; Transform[] bars = new Transform[8]; float sweep, bob, show; Vector3 at; public Vector3 Coil { get { return at; } } public float signal; float flash;
    public static DetectorTool Take()
    {
        var pl = Game.I.player; var g = new GameObject("detector"); var d = g.AddComponent<DetectorTool>(); d.p = pl; var dark = Kit.Mat(Kit.Hex("23262d"), .45f); var grey = Kit.Mat(Kit.Hex("b9bec7"), .6f, .7f); var or = Kit.Mat(Kit.Hex("e8641c"), .5f); d.led = Kit.NewMat(Kit.Hex("1c3a22"), .6f); d.ring = Kit.NewMat(Kit.Hex("e8641c"), .5f);
        // everything hangs on the coil: +Z runs up the shaft to the hand
        d.coil = Kit.Node(g.transform, Vector3.zero, "prato").transform; Kit.Torus(d.coil, Vector3.zero, .125f, .017f, d.ring); Kit.Torus(d.coil, Vector3.zero, .062f, .010f, dark); Kit.Box(d.coil, Vector3.zero, new Vector3(.24f, .012f, .035f), dark, false); Kit.Box(d.coil, Vector3.zero, new Vector3(.035f, .012f, .24f), dark, false); Kit.Cyl(d.coil, new Vector3(0, .02f, 0), .026f, .035f, dark, null, false, 14);
        d.box = Kit.Node(g.transform, Vector3.zero, "haste").transform; Kit.Cyl(d.box, new Vector3(0, 0, .42f), .011f, .84f, grey, new Vector3(90, 0, 0), false, 12); Kit.Cyl(d.box, new Vector3(0, 0, .92f), .014f, .34f, dark, new Vector3(90, 0, 0), false, 12); Kit.Pipe(d.box, new[] { new Vector3(.012f, 0, .05f), new Vector3(-.014f, .012f, .2f), new Vector3(.014f, .010f, .38f), new Vector3(-.013f, .012f, .56f), new Vector3(0, .02f, .74f) }, .0035f, dark, 6);
        Kit.Box(d.box, new Vector3(0, .05f, .83f), new Vector3(.085f, .055f, .12f), or, false); Kit.Box(d.box, new Vector3(0, .079f, .83f), new Vector3(.070f, .004f, .090f), dark, false); for (int i = 0; i < 8; i++) d.bars[i] = Kit.Box(d.box, new Vector3(-.028f + i * .008f, .0825f, .815f + i * .002f), new Vector3(.0055f, .003f, .014f + i * .005f), d.led, false).transform; Kit.Pipe(d.box, new[] { new Vector3(0, 0, .97f), new Vector3(0, .055f, .985f), new Vector3(0, .10f, 1.0f) }, .015f, dark, 10); Kit.Pipe(d.box, new[] { new Vector3(-.05f, .055f, 1.17f), new Vector3(-.045f, .01f, 1.17f), new Vector3(.045f, .01f, 1.17f), new Vector3(.05f, .055f, 1.17f) }, .010f, or, 8);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.gameObject.layer = 2; } d.at = pl.transform.position + pl.transform.forward; return d;
    }
    public void Beep() { flash = 1; }
    void LateUpdate()
    {
        bool use = p && p.cam && !p.Driving && !p.held && !p.third && Game.I.panel == null; show = Mathf.MoveTowards(show, use ? 1 : 0, Time.deltaTime * 4); bool vis = show > .02f; if (coil.gameObject.activeSelf != vis) { coil.gameObject.SetActive(vis); box.gameObject.SetActive(vis); } if (!vis) return; float dt = Time.deltaTime; bob += dt; sweep = Mathf.Sin(bob * 1.9f) * .42f; Vector3 f = p.transform.forward, r = p.transform.right, o = p.transform.position + f * 1.18f + r * (.10f + sweep); RaycastHit h; float y = Physics.Raycast(o + Vector3.up * 1.2f, Vector3.down, out h, 3, 1, QueryTriggerInteraction.Ignore) ? h.point.y : o.y; o.y = y + .07f + Mathf.Abs(Mathf.Cos(bob * 1.9f)) * .012f; at = Vector3.Lerp(at, o, 1 - Mathf.Exp(-dt * 11)); if ((at - o).magnitude > 1.5f) at = o;
        var hand = p.cam.transform.position + p.cam.transform.rotation * new Vector3(.24f, -.34f - (1 - show) * .5f, .30f); coil.position = at - Vector3.up * (1 - show) * .4f; coil.rotation = Quaternion.LookRotation(f, h.collider ? h.normal : Vector3.up); var d = hand - coil.position; box.position = coil.position + Vector3.up * .03f; box.rotation = Quaternion.LookRotation(d, Vector3.up); box.localScale = new Vector3(1, 1, Mathf.Clamp(d.magnitude / .98f, .8f, 1.7f));
        flash = Mathf.MoveTowards(flash, 0, dt * 5); var c = Color.Lerp(Kit.Hex("3fd86a"), Kit.Hex("ff4a2a"), signal); led.color = c * .5f; led.SetColor("_Emission", c * (.7f + flash * 1.6f)); ring.SetColor("_Emission", Kit.Hex("ff7a2a") * flash * signal * 1.4f); int n = Mathf.RoundToInt(signal * 8); for (int i = 0; i < 8; i++) if (bars[i].gameObject.activeSelf != i < n) bars[i].gameObject.SetActive(i < n);
    }
    void OnDestroy() { if (led) Destroy(led); if (ring) Destroy(ring); }
}
