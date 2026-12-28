using UnityEngine;

/// The dipstick: a yellow ring beside the engine. Looking at it tells the amount of oil, [E] pulls it out so that the oil on it can be seen between the two marks.
public class Dipstick : Interactable
{
    Motor m; Transform rod, wet; Material film; float t = -1, posT, len = .34f, up; Material ring;
    public static void On(Motor m)
    {
        var g = Kit.Node(m.transform, Vector3.zero, "vareta"); g.layer = 11; var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(.10f, .12f, .10f); var d = g.AddComponent<Dipstick>(); d.m = m; var r = d.rod = Kit.Node(g.transform, Vector3.zero, "haste").transform; d.ring = new Material(Kit.Mat(Kit.Hex("f2c21c"), .45f)); var steel = Kit.Mat(Kit.Hex("c4c9d0"), .7f, .85f);
        Kit.Torus(r, new Vector3(0, .026f, 0), .017f, .0042f, d.ring, new Vector3(90, 0, 0)); Kit.Cyl(r, new Vector3(0, .003f, 0), .0055f, .012f, d.ring, null, false, 10); Kit.Box(r, new Vector3(0, -.17f, 0), new Vector3(.0055f, .34f, .0014f), steel, false); foreach (float y in new[] { -.268f, -.312f }) Kit.Box(r, new Vector3(0, y, 0), new Vector3(.0092f, .0022f, .0024f), Kit.Mat(Kit.Hex("1c1c20"), .3f), false);
        d.film = Kit.NewMat(Kit.Hex("b9811c"), .95f); d.wet = Kit.Box(r, new Vector3(0, -.32f, 0), new Vector3(.0066f, .04f, .0026f), d.film, false).transform; Kit.Cyl(g.transform, new Vector3(0, -.012f, 0), .0075f, .03f, Kit.Mat(Kit.Hex("3a3d44"), .5f, .6f), null, false, 12); foreach (var q in g.GetComponentsInChildren<Renderer>()) { q.gameObject.layer = 11; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } d.Sit();
    }
    /// Beside the top of the block, on the side the bonnet leaves free.
    void Sit()
    {
        var b = m["block"]; bool on = b != null && b.part && b.part.Vis && m.Has("oilpan"); if (rod.gameObject.activeSelf != on) rod.gameObject.SetActive(on); if (!on) return; var lb = Kit.LocalBounds(b.part.gameObject); var top = m.transform.InverseTransformPoint(b.part.transform.TransformPoint(lb.max)); var bot = m.transform.InverseTransformPoint(b.part.transform.TransformPoint(lb.min)); float hx = Mathf.Max(Mathf.Abs(top.x), Mathf.Abs(bot.x)), y = Mathf.Max(top.y, bot.y), z = Mathf.Lerp(Mathf.Min(top.z, bot.z), Mathf.Max(top.z, bot.z), .32f); bool small = m.Small; transform.localPosition = new Vector3((small ? 1 : -1) * (hx + .018f), y + (small ? -.03f : .015f), z); transform.localScale = Vector3.one * (small ? .75f : 1);
    }
    bool Near { get { return !m.car || m.car.Moto || m.car.hoodOpen; } } public override float Range { get { return 2.6f; } }
    static string Bar(float v) { int n = Mathf.Clamp(Mathf.RoundToInt(v * 10), 0, 13); return "<color=#e0a93a>" + new string('▮', Mathf.Min(n, 10)) + "</color><color=#7a6a80>" + new string('▯', Mathf.Max(0, 10 - n)) + "</color>" + (n > 11 ? "<color=#ff8080>▮</color>" : ""); }
    public override string Prompt(Player p)
    {
        if (!Near || !m.Has("oilpan") || !m.Has("block") || p.held && !(p.held is FluidItem)) return null; if (m.running) return "Vareta do óleo: desligue o motor para medir";
        return "Vareta do óleo   " + m.oil.ToString("F1") + " L de " + m.spec.oilCap.ToString("F1") + " L\n" + Bar(m.oil / Mathf.Max(.1f, m.spec.oilCap)) + "   " + m.OilLevel + (m.oil > .1f ? ", " + m.OilWord : "") + (m.plugOut ? "\n<color=#ffc27a>O bujão embaixo do motor está aberto</color>" : m.oilType != "" && m.oilType != m.spec.oil && m.oil > .1f ? "\n<color=#e5daed>óleo " + m.oilType + "</color>" : "") + (t < 0 ? "\n[E] Puxar e olhar" : "");
    }
    public override void Use(Player p) { if (m.running || t >= 0) return; t = 0; Sfx.At("tool", transform.position, .4f, 1.4f); }
    void Update()
    {
        float dt = Time.deltaTime; if ((posT -= dt) < 0) { posT = .5f; if (t < 0) Sit(); } var pl = Game.I ? Game.I.player : null; bool look = pl && pl.target == this; ring.SetColor("_Emission", Kit.Hex("ffc030") * (look ? .5f : 0)); if (t < 0) return; t += dt; float to = t < 3.4f ? 1 : 0; up = Mathf.MoveTowards(up, to, dt * 2.2f); float k = Mathf.SmoothStep(0, 1, up); rod.localPosition = new Vector3(0, len * k, 0); if (pl && pl.cam) { var d = pl.cam.transform.position - rod.position; d.y = 0; if (d.sqrMagnitude > .01f) rod.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-d), k); }
        // the film reaches from the tip up to the level: lower mark = 70 %, upper mark = 100 %
        float lv = m.oil / Mathf.Max(.1f, m.spec.oilCap), h = lv < .03f ? .0f : Mathf.Clamp(.028f + (lv - .7f) / .3f * .044f, .008f, .15f); wet.localScale = new Vector3(1, h / .04f, 1); wet.localPosition = new Vector3(0, -.34f + h / 2, 0); wet.gameObject.SetActive(h > 0); film.color = m.oilDirt > .6f ? Kit.Hex("120d08") : Color.Lerp(Kit.Hex("c98f22"), Kit.Hex("3a2408"), m.oilDirt / .6f); if (t > 3.4f && up <= 0) { t = -1; rod.localRotation = Quaternion.identity; Sfx.At("clunk", transform.position, .25f, 1.6f); }
    }
    void OnDestroy() { if (film) Destroy(film); if (ring) Destroy(ring); }
}
