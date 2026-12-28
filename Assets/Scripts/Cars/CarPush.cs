using UnityEngine;

/// Pushing a car by hand from the front or the back: handbrake off, out of gear, hold E and walk. A and D turn its wheels. A fast walk is enough for a bump start: jump in, key on, second gear.
public partial class Car
{
    float rollT, pushT, pushSteer; int pushDir; public bool Rolling { get { return rollT > 0; } } public bool BeingPushed { get { return pushT > 0; } }
    /// null = can be pushed, otherwise what is in the way.
    string PushBlock() { if (lifted || curLift > .01f) return "Está no elevador."; if (fallen) return "Levante a moto primeiro."; if (!AllWheels) return "Sem as quatro rodas não rola."; if (job != null && job.state == JobState.Waiting) return "Fale com a dona do carro primeiro."; return null; }
    void PushHandles()
    {
        for (int k = 0; k < 2; k++)
        {
            int dir = k == 0 ? 1 : -1; Handle("empurrar", new Vector3(0, .46f + (def.wr - .29f), -dir * (def.len / 2 + .1f)), new Vector3(Moto ? .3f : def.wid * .82f, .26f, .26f), () =>
            {
                if (driver || GetComponent<Pushable>() || !owned && job == null && !Minis.IsLoan(this) || Game.I.player.held) return null; var b = PushBlock(); if (b != null) return b == "Está no elevador." ? null : "Empurrar: " + b; if (handOn && !Moto) return "[E] Soltar o freio de mão pela janela"; if (gear != 0) return "[E] Pôr em ponto morto"; return "[segure E] Empurrar" + (BeingPushed ? "   [A] [D] viram as rodas" : "");
            }, p => { if (PushBlock() != null || driver) return; if (handOn && !Moto) Hand(false); else if (gear != 0) { gear = 0; Sfx.Play("gear", .7f); } }, (p, dt) => { if (PushBlock() != null || driver || handOn && !Moto || gear != 0 || p.held) return; Push(p, dir, dt); });
        }
    }
    void Push(Player p, int dir, float dt)
    {
        pushDir = dir; pushT = .2f; rollT = 3.5f; pushSteer = Mathf.MoveTowards(pushSteer, In.GetAxisRaw("Horizontal") * .8f * dir, dt * 1.6f); Game.I.fatigue = Mathf.Min(98, Game.I.fatigue + dt * .12f); if (p.body) p.body.working = true;
        // the player stays at the bumper
        var at = transform.TransformPoint(new Vector3(0, 0, -dir * (def.len / 2 + .52f))); var d = at - p.transform.position; d.y = 0; if (d.magnitude < 1.6f && p.cc.enabled) p.cc.Move(Vector3.ClampMagnitude(d, dt * 4.5f));
    }
    // ---------- a motorcycle has no reverse: feet on the ground, look down and hold S, and it goes back step by step
    float walkT, walkD, sway; public bool Walking { get { return walkT > 0; } } public void Paddle() { if (Moto) walkT = .12f; }
    void WalkBack(float dt)
    {
        walkT -= dt; float to = -.85f * (.75f + .25f * Mathf.Sin(walkD * 9)); rb.AddForce(transform.forward * Mathf.Clamp((to - speed) * 9, -4, 4), ForceMode.Acceleration); float o = walkD; walkD += Mathf.Abs(speed) * dt; if ((int)(o / .34f) != (int)(walkD / .34f)) { Sfx.At("step", transform.position, .5f, Random.Range(.9f, 1.05f)); sway = (int)(walkD / .34f) % 2 == 0 ? 1 : -1; }
    }
    /// The bike rocks a little from foot to foot.
    public float Sway { get { return walkT > 0 ? sway * 1.6f : 0; } }
    /// Called in FixedUpdate while nobody drives.
    void PushTick(float dt)
    {
        if (rollT <= 0) return; rollT -= dt; if (rb.isKinematic && PushBlock() == null) { rb.isKinematic = false; rb.WakeUp(); } if (pushT <= 0) { pushSteer = Mathf.MoveTowards(pushSteer, 0, dt * .5f); return; } pushT -= dt; float top = Mathf.Lerp(2.7f, 1.5f, Mathf.InverseLerp(500, 1800, def.mass)), v = speed * pushDir; if (v < top) rb.AddForce(transform.forward * pushDir * Mathf.Min(1.15f, (top - v) * 2.2f + .25f), ForceMode.Acceleration);
    }
}
