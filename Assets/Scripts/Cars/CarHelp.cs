using System.Collections;
using UnityEngine;

/// Small comforts around a car: closing a lid by its raised edge, a work light in the open bay, and putting a car back on its wheels.
public partial class Car
{
    /// Slip of the four wheels, load and skid loudness (tests).
    public string SlipText() { string s = "skid " + skid.volume.ToString("F2"); for (int i = 0; i < 4; i++) { WheelHit h; if (wc[i].enabled && wc[i].GetGroundHit(out h)) s += "  " + WN[i].Substring(5) + " f" + h.forwardSlip.ToString("F2") + " s" + h.sidewaysSlip.ToString("F2") + " N" + (h.force / 1000).ToString("F1"); else s += "  " + WN[i].Substring(5) + " air"; } return s; }
    // ---------- lids: the usual place at the edge of the body, and the raised lid itself
    void LidHandles(string lidName)
    {
        if (Moto || body == null) return; OnLid(body.lid, def.rear ? "boot" : "hood", () => hoodOpen ? "[E] Fechar " + lidName : null, () => hoodOpen = !hoodOpen);
        if (!body.boot || def.body == "pickup" || def.id == "c20" || def.kind == Kind.Van) return; string n = def.rear ? "o porta-malas da frente" : "o porta-malas"; float z = def.rear ? def.len / 2 + .02f : -def.len / 2 - .02f;
        Handle("boot", new Vector3(0, .84f + (def.wr - .29f) * 2, z), new Vector3(def.wid * .5f, .22f, .24f), () => Game.I.player.held && (Game.I.player.held is CargoItem || owned) ? null : body.bootOpen ? Stow.List(this) ?? "[E] Fechar " + n : "[E] Abrir " + n + (Stow.Any(this) ? "\n<color=#e5daed>tem coisa guardada dentro</color>" : ""), p => { if (body.bootOpen && Stow.Any(this)) Stow.Show(this); else Boot(); }); OnLid(body.boot, def.rear ? "hood" : "boot", () => body.bootOpen ? "[E] Fechar " + n : null, Boot);
    }
    public void Boot() { body.bootOpen = !body.bootOpen; Sfx.At("clunk", transform.position, .6f, .9f); }
    void OnLid(Transform t, string part, System.Func<string> prompt, System.Action go)
    {
        if (!t) return; Bounds b = new Bounds(); bool any = false; foreach (var q in body.model.pieces) if (q.part == part && q.mat != "glass") { if (any) b.Encapsulate(q.mesh.bounds); else { b = q.mesh.bounds; any = true; } } if (!any) return;
        var g = Kit.Trigger(t, b.center, new Vector3(b.size.x * .94f, Mathf.Max(.12f, b.size.y + .04f), Mathf.Max(.12f, b.size.z + .04f)), "lid_" + part).gameObject; g.layer = 11; var z = g.AddComponent<Zone>(); z.prompt = () => Flipped ? null : prompt(); z.use = p => { if (prompt() == null) return; go(); Sfx.At("clunk", transform.position, .6f); };
    }

    // ---------- a work light in the open engine bay
    static Light lamp; static Car lampCar; static float lampT;
    void BayLight()
    {
        if (Moto) return; var p = Game.I.player; if (!p || !p.cam) return; bool want = hoodOpen && lidA > .5f && (p.cam.transform.position - bay.position).sqrMagnitude < 12; if (lampCar == this) { if (!want) { lampCar = null; if (lamp) lamp.enabled = false; } else lamp.intensity = Mathf.MoveTowards(lamp.intensity, 1.35f, Time.deltaTime * 3); return; } if (!want || lampCar && lampCar.hoodOpen) return;
        if (!lamp) { lamp = Kit.Lamp(null, Vector3.zero, Kit.Hex("fff1dc"), 1.9f, 0); lamp.name = "worklight"; lamp.shadows = LightShadows.None; } lampCar = this; lamp.intensity = 0; lamp.enabled = true; lamp.transform.SetParent(transform, false); lamp.transform.localPosition = transform.InverseTransformPoint(bay.position) + new Vector3(0, def.kind == Kind.Van ? .72f : .95f, def.rear ? -.38f : .30f);
    }

    // ---------- back on the wheels
    float flipT; bool turning; public bool Flipped { get { return !turning && !lifted && curLift < .01f && transform.up.y < (Moto ? .30f : .62f); } } public const string FlipSeat = "[Backspace] Desvirar o carro";
    string FlipText { get { return driver ? null : flipT > .02f ? "Desvirando...  " + Mathf.RoundToInt(flipT * 100) + "%" : "[segure E] Desvirar " + (Haul.Fem(this) ? "a " : "o ") + def.name; } }
    void FlipHold(float dt) { flipT += dt / .9f + (Time.time - flipSeen > .3f ? -flipT : 0); flipSeen = Time.time; if (flipT >= 1) { flipT = 0; Upright(); } } float flipSeen = -9;
    void FlipZone() { Handle("flip", new Vector3(0, def.hgt * .5f, 0), new Vector3(def.wid + .5f, def.hgt + .5f, def.len + .5f), () => null, p => { }); }
    public void Upright() { if (!turning) StoryBus.Fire("upright"); if (!turning) StartCoroutine(TurnUp()); }
    IEnumerator TurnUp()
    {
        turning = true; Sfx.At("clunk", transform.position, .8f, .7f); rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; Vector3 a = transform.position, f = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (f.sqrMagnitude < .05f) f = Vector3.ProjectOnPlane(transform.up, Vector3.up); var qa = transform.rotation; var qb = Quaternion.LookRotation(f.normalized); RaycastHit h; Vector3 b = a; float y = a.y; foreach (var o in new[] { Vector3.zero, qb * Vector3.forward * def.wb / 2, qb * Vector3.back * def.wb / 2 }) if (Physics.Raycast(a + o + Vector3.up * 2.5f, Vector3.down, out h, 8, 1, QueryTriggerInteraction.Ignore)) y = o == Vector3.zero ? h.point.y : Mathf.Max(y, h.point.y); b.y = y + .06f;
        for (float t = 0; t < 1; t += Time.deltaTime / 1.15f) { float k = Mathf.SmoothStep(0, 1, t); transform.SetPositionAndRotation(Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * def.wid * .55f, Quaternion.Slerp(qa, qb, k)); rb.position = transform.position; rb.rotation = transform.rotation; yield return null; }
        transform.SetPositionAndRotation(b, qb); rb.position = b; rb.rotation = qb; rb.interpolation = RigidbodyInterpolation.Interpolate; if (Moto) fallen = false; turning = false; Sfx.At("dropsoft", b, 1, .7f); if (driver) { rb.isKinematic = false; rb.WakeUp(); driver.Shake(.4f); } Shoo();
    }
}
