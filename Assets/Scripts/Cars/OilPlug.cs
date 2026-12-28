using UnityEngine;

/// The drain plug: a golden bolt under the sump that can be opened with bare hands once the car is up. The old oil runs into a tray; forget to close it and the new oil runs out too.
public partial class Motor
{
    public bool plugOut; [System.NonSerialized] public OilPlug plug;
    /// Where the oil lives: the sump, or the crankcase itself on small motorcycle engines.
    public Slot Sump { get { return this["oilpan"] ?? (Small ? this["block"] : null); } } public bool HasSump { get { var s = Sump; return s != null && s.part; } }
    public string OilWord { get { return oil < .1f ? "seco" : oilDirt > .6f ? "uma borra preta" : oilDirt > .3f ? "escuro" : "limpo, cor de mel"; } }
    public string OilLevel { get { return oil < .1f ? "vareta seca" : oil < spec.oilCap * .7f ? "abaixo do mínimo" : oil > spec.oilCap * 1.15f ? "passou do máximo" : "entre as marcas"; } }
}
public class OilPlug : Interactable
{
    Motor m; float held, posT, said; bool loud; Transform bolt, stream, tray, pool; Material glow; float level; AudioSource snd;
    public static void On(Motor m)
    {
        var g = Kit.Node(m.transform, Vector3.zero, "bujao"); g.layer = 11; var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(.2f, .18f, .2f); var o = g.AddComponent<OilPlug>(); o.m = m; m.plug = o; var t = o.bolt = Kit.Node(g.transform, Vector3.zero, "parafuso").transform;
        o.glow = new Material(Kit.Mat(Kit.Hex("e8b32c"), .8f, .9f)); Kit.Cyl(t, new Vector3(0, .006f, 0), .044f, .012f, Kit.Mat(Kit.Hex("c03028"), .4f), null, false, 24); Kit.Cyl(t, new Vector3(0, -.012f, 0), .032f, .028f, o.glow, null, false, 6); Kit.Cyl(t, new Vector3(0, -.028f, 0), .016f, .008f, o.glow, null, false, 12); if (m.Small) t.localScale = Vector3.one * .62f; foreach (var r in t.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 11; o.Sit();
    }
    /// Under the lowest point of the sump, and just below the belly of the car so that it is never hidden.
    void Sit()
    {
        var s = m.Sump; bool on = s != null && s.part && s.part.Vis; bolt.gameObject.SetActive(on && !m.plugOut); if (!on) return; var b = Kit.LocalBounds(s.part.gameObject); var at = m.transform.InverseTransformPoint(s.part.transform.TransformPoint(new Vector3(b.center.x, b.min.y, b.center.z))); at.y -= m.car && m.car.def.id == "ninja" ? .075f : .004f;
        if (m.car && !m.car.Moto) { float belly = m.transform.InverseTransformPoint(m.car.transform.TransformPoint(new Vector3(0, m.car.Belly, 0))).y; at.y = Mathf.Min(at.y, belly - .012f); } transform.localPosition = at;
    }
    public bool Near { get { return !m.car || m.car.Moto || m.car.LiftNow > .9f; } }
    bool Pan { get { return m.HasSump; } }
    public override float Range { get { return 2.9f; } }
    public override string Prompt(Player p)
    {
        if (!Pan || !Near || !m.car && m.oil < .05f && !m.plugOut) return null; if (m.plugOut) return m.oil > .05f ? "Escorrendo o óleo velho...  " + m.oil.ToString("F1") + " L" : "[E] Recolocar o bujão do óleo"; if (m.oil < .05f) return "Bujão do óleo fechado. Cárter vazio:\ncomplete por cima, na tampa do motor";
        return "[segure E] Soltar o bujão e escorrer o óleo\n<color=#e5daed>" + m.oil.ToString("F1") + " L, " + m.OilWord + "</color>";
    }
    public override void Use(Player p) { held = 0; if (Prompt(p) != null && m.plugOut && m.oil <= .05f) Shut(); }
    public override void Hold(Player p, float dt) { if (m.plugOut || m.oil < .05f || !Pan || !Near) return; float o = held; held += dt; if ((int)(o * 7) != (int)(held * 7)) Sfx.At("bolt", transform.position, .6f, 1.1f); if (held > .8f) Open(); }
    public void Open() { if (m.plugOut || !Pan) return; m.plugOut = true; held = 0; loud = true; Sfx.At("clunk", transform.position, .5f, 1.5f); Tray(); }
    public void Shut()
    {
        if (!m.plugOut) return; m.plugOut = false; held = 0; Sfx.At("bolt", transform.position, .8f, .9f); posT = 0; if (stream) stream.gameObject.SetActive(false); if (tray) { Destroy(tray.gameObject, .6f); tray = null; }
        if (loud) Game.I.Say(m.oil < .1f ? "Bujão no lugar. Agora o filtro, e óleo novo pela tampa em cima do motor." : "Bujão no lugar.", UI.Green); loud = false; StoryBus.Fire("oil_plug", 1);
    }
    void Tray()
    {
        RaycastHit h; if (!Physics.Raycast(transform.position + Vector3.down * .05f, Vector3.down, out h, 4, 1, QueryTriggerInteraction.Ignore)) return; if (tray) Destroy(tray.gameObject); tray = Kit.Node(null, h.point, "bacia_oleo").transform; var k = Kit.Mat(Kit.Hex("23262b"), .35f); level = 0;
        Kit.Cyl(tray, new Vector3(0, .012f, 0), .26f, .02f, k, null, false, 28); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; var w = Kit.Box(tray, new Vector3(Mathf.Cos(a) * .26f, .06f, Mathf.Sin(a) * .26f), new Vector3(.02f, .11f, .086f), k, false); w.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); }
        pool = Kit.Cyl(tray, new Vector3(0, .026f, 0), .245f, .004f, Kit.Mat(m.oilDirt > .3f ? Kit.Hex("120c07") : Kit.Hex("7a4a10"), .95f), null, false, 28).transform; if (!stream) { stream = Kit.Cyl(null, Vector3.zero, .009f, 1, Kit.Mat(Kit.Hex("1a1008"), .95f), null, false, 8).transform; stream.name = "fio_oleo"; }
    }
    void OnDestroy() { if (tray) Destroy(tray.gameObject); if (stream) Destroy(stream.gameObject); if (glow) Destroy(glow); }
    void Update()
    {
        float dt = Time.deltaTime; if ((posT -= dt) < 0) { posT = .4f; Sit(); } var p = Game.I ? Game.I.player : null; bool look = Pan && !m.plugOut && Near && p && (p.transform.position - transform.position).sqrMagnitude < 12; glow.SetColor("_Emission", Kit.Hex("ffb030") * (look ? .55f + .45f * Mathf.Sin(Time.time * 4) : 0));
        if (!m.plugOut) return; if (!Pan) { m.plugOut = false; posT = 0; return; }
        if (m.oil > 0)
        {
            m.oil = Mathf.Max(0, m.oil - dt * Mathf.Lerp(.35f, 1.1f, Mathf.Clamp01(m.oil / 2))); if (m.oil <= .02f) { m.oil = 0; m.oilDirt = 0; if (loud) Game.I.Say("Escorreu tudo. Recoloque o bujão embaixo do motor."); }
            if (tray && stream) { stream.gameObject.SetActive(true); var a = transform.position; float y = tray.position.y + .03f; stream.position = new Vector3(a.x, (a.y + y) / 2, a.z); float w = 1 + .25f * Mathf.Sin(Time.time * 31) * Mathf.Sin(Time.time * 17), th = Mathf.Lerp(.004f, .010f, m.oil); Fit(stream, th * w, a.y - y); level = Mathf.Min(.062f, level + dt * .014f); pool.localPosition = new Vector3(0, .026f + level, 0); }
            if ((said -= dt) < 0) { said = .55f; Sfx.At("splash", transform.position, .12f, 1.5f); }
        }
        else if (stream && stream.gameObject.activeSelf) stream.gameObject.SetActive(false);
    }
    static float unitR, unitH; static void Fit(Transform t, float r, float h) { var mf = t.GetComponentInChildren<MeshFilter>(); if (unitR == 0) { unitR = mf.sharedMesh.bounds.extents.x; unitH = mf.sharedMesh.bounds.size.y; } t.localScale = new Vector3(r / unitR, Mathf.Max(.01f, h) / unitH, r / unitR); }
}
