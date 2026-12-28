using UnityEngine;

/// What somebody on the passenger seat (or a cake) really feels. The car's speed is compared with the same speed smoothed over 0.3 s: wheels, engine, potholes and the frame rate average out,
/// so only hard braking, fast corners, real hits and flying over bumps are left. A short moment above the limit is forgiven.
public class RideFeel
{
    public const float Tau = .3f, Grace = .5f, Hit = 12; Vector3 slow; bool has; float over; int wheels;
    /// The strongest thing felt right now, in m/s². The brake pedal to the floor is 9 to 11, a calm drive stays under 7.
    public float G { get; private set; } /// Sideways, forwards, up: for the checks.
    public Vector3 Part { get; private set; }
    public void Reset() { has = false; over = 0; G = 0; }
    /// Once per physics step. Returns by how much the ride is too rough now, 0 when all is well.
    public float Step(Car c, float dt, float limit)
    {
        if (!c || !c.rb || c.rb.isKinematic) { Reset(); return 0; } var v = c.rb.linearVelocity; if (!has || (v - slow).sqrMagnitude > 900) { has = true; slow = v; G = 0; return 0; }
        slow += (v - slow) * (1 - Mathf.Exp(-dt / Tau)); var a = (v - slow) / Tau; Part = new Vector3(Vector3.Dot(a, c.transform.right), a.y, Vector3.Dot(a, c.transform.forward)); G = Mathf.Max(new Vector2(a.x, a.z).magnitude, Mathf.Abs(a.y) * .62f);
        if (G <= limit) { over = Mathf.Max(0, over - dt * 2); return 0; } over += dt; return over < Grace && G < Hit ? 0 : Mathf.Min(G - limit, 12);
    }
}
