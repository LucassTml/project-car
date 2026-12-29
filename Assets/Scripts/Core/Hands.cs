using UnityEngine;

/// First person tools: the selected tool floats at the lower right, the torch at the lower left. No hands, just the thing itself, moved by soft springs.
public class Hands : MonoBehaviour
{
    struct Spring { public Vector3 x, v; public void Step(Vector3 to, float k, float d, float dt) { v += ((to - x) * k - v * d) * dt; x += v * dt; } }
    Player p; Transform right, left, wrench, driver, scan; Tool shown = Tool.Hands; float eq, eqL, spin, spinV, act, bob, land; Spring pos, rot, posL; Vector3 lastPos; readonly Vector3 rp = new Vector3(.235f, -.20f, .46f), lp = new Vector3(-.25f, -.19f, .44f);
    public static Hands Create(Player pl)
    {
        var g = Kit.Node(pl.cam.transform, Vector3.zero, "hands"); var h = g.AddComponent<Hands>(); h.p = pl; h.right = Kit.Node(g.transform, h.rp, "right").transform; h.left = Kit.Node(g.transform, h.lp, "left").transform;
        h.wrench = Kit.Node(h.right, Vector3.zero, "wrench").transform; Kit.Prop("ratchet_wrench", h.wrench, new Vector3(0, -.12f, 0), 90, 1.15f); h.driver = Kit.Node(h.right, Vector3.zero, "driver").transform; Kit.Prop("flathead_screwdriver", h.driver, new Vector3(0, -.13f, 0), 0, 1.1f);
        h.scan = Scanner.Model(h.right); h.scan.localScale = Vector3.one * 1.12f; h.scan.localPosition = new Vector3(-.03f, .045f, 0);
        var t = Kit.Prop("vintage_flashlight", h.left, new Vector3(0, .02f, .043f), 0, .62f); t.transform.localRotation = Quaternion.Euler(90, 180, 0);
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.gameObject.layer = 2; } h.right.gameObject.SetActive(false); h.left.gameObject.SetActive(false); return h;
    }
    /// Small push, e.g. when a part clicks into place or the player lands.
    public void Kick(Vector3 move, Vector3 turn) { pos.v += move; rot.v += turn; posL.v += move; }
    static float Ease(float k) { k = Mathf.Clamp01(k); float c = 1.4f; k -= 1; return 1 + (c + 1) * k * k * k + c * k * k; } // slight overshoot
    void LateUpdate()
    {
        var gm = Game.I; if (!gm || gm.title || !p.cam) return; float dt = Mathf.Min(Time.deltaTime, .033f); if (dt <= 0) return; bool show = !p.third && !p.Driving && !Hud.Hide && gm.panel == null; Tool want = show && !p.held && (p.tool == Tool.Wrench || p.tool == Tool.Driver || p.tool == Tool.Scan) ? p.tool : Tool.Hands;
        if (want != shown) { eq = Mathf.MoveTowards(eq, 0, dt * 7); if (eq <= 0) { shown = want; if (shown != Tool.Hands) Sfx.Play("tool", .5f); } } else eq = Mathf.MoveTowards(eq, shown == Tool.Hands ? 0 : 1, dt * 3.6f); bool torch = show && p.TorchOn; eqL = Mathf.MoveTowards(eqL, torch ? 1 : 0, dt * 3.6f);
        if (right.gameObject.activeSelf != eq > 0) right.gameObject.SetActive(eq > 0); if (left.gameObject.activeSelf != eqL > 0) left.gameObject.SetActive(eqL > 0); if (eq <= 0 && eqL <= 0) { p.Torch.transform.localPosition = new Vector3(.1f, -.1f, .1f); p.Torch.transform.localRotation = Quaternion.identity; lastPos = p.transform.position; return; }
        wrench.gameObject.SetActive(shown == Tool.Wrench); driver.gameObject.SetActive(shown == Tool.Driver); scan.gameObject.SetActive(shown == Tool.Scan);
        float mx = gm.Busy ? 0 : In.GetAxisRaw("Mouse X"), my = gm.Busy ? 0 : In.GetAxisRaw("Mouse Y"); var v = (p.transform.position - lastPos) / dt; lastPos = p.transform.position; var lv = p.cam.transform.InverseTransformDirection(v); v.y = 0; float sp = Mathf.Min(v.magnitude, 6); bob += sp * dt; float w = Mathf.Clamp01(sp / 2.5f);
        act = Mathf.MoveTowards(act, p.ratchDir != 0 ? 1 : 0, dt * 5); bool aim = p.targetSlot != null && eq >= 1 && shown != Tool.Scan; float ck = Mathf.SmoothStep(0, 1, act) + (aim ? .3f * (1 - act) : 0); float zoom = p.Zoom;
        // where it wants to be: sway against the mouse, lean into the walk, breathe
        Vector3 bobV = new Vector3(Mathf.Sin(bob * 2.1f) * .010f, -Mathf.Abs(Mathf.Cos(bob * 2.1f)) * .012f, 0) * w + new Vector3(0, Mathf.Sin(Time.time * 1.5f) * .0022f, 0); Vector3 sway = new Vector3(-mx * .010f - lv.x * .006f, -my * .010f - Mathf.Clamp(lv.y, -4, 4) * .010f, -lv.z * .005f);
        pos.Step(sway + bobV, 130, 17, dt); rot.Step(new Vector3(my * 2.6f, mx * 3.2f, -mx * 2.2f - lv.x * 1.6f), 110, 15, dt); posL.Step(sway * .8f + new Vector3(-bobV.x, bobV.y, 0), 110, 16, dt);
        if (shown == Tool.Driver && p.targetSlot != null) { float ws = In.GetAxis("Mouse ScrollWheel"); if (Mathf.Abs(ws) > .01f) spinV += Mathf.Sign(ws) * 380; } spinV = Mathf.Lerp(spinV, 0, 1 - Mathf.Exp(-dt * 6)); spin += spinV * dt;
        // ratchet: a slow push, a quick return
        float ph = Mathf.Repeat(Time.time * 1.7f, 1), stroke = act * (ph < .7f ? Mathf.SmoothStep(-1, 1, ph / .7f) : Mathf.SmoothStep(1, -1, (ph - .7f) / .3f)) * 24 * (p.ratchDir < 0 ? -1 : 1); float e = Ease(eq), el = Ease(eqL);
        right.localPosition = Vector3.Lerp(rp, new Vector3(.10f, -.115f, .47f), ck) + pos.x + Vector3.down * ((1 - e) * .34f + zoom * .05f); Quaternion q = shown == Tool.Scan ? Quaternion.Euler(14, 16, -4) : shown == Tool.Driver ? Quaternion.Euler(56, -26, 6) : Quaternion.Euler(38 + act * 10, -24, 14 + stroke); right.localRotation = q * Quaternion.Euler(rot.x) * Quaternion.Euler((1 - e) * 50, 0, (1 - e) * -30); driver.localRotation = Quaternion.Euler(0, spin, 0);
        left.localPosition = lp + posL.x + Vector3.down * (1 - el) * .34f; left.localRotation = Quaternion.Euler(6, 9, 0) * Quaternion.Euler(rot.x * .8f) * Quaternion.Euler(90, 0, 0) * Quaternion.Euler((1 - el) * -45, 0, 0); if (eqL > 0) { p.Torch.transform.position = left.TransformPoint(new Vector3(0, .16f, 0)); p.Torch.transform.localRotation = Quaternion.Euler(-2 + rot.x.x * .6f, 4 + rot.x.y * .6f, 0); }
    }
}
