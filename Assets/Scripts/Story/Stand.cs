using UnityEngine;

/// Somebody a mission puts down for a moment must not stare at a wall: when the player comes near (the place is built by then) the feet go to the ground and the face to where there is room.
public class FaceFree : MonoBehaviour
{
    float t; int n; void Update() { if ((t -= Time.deltaTime) > 0) return; t = .5f; if (!Quests.Near(transform.position, 40) || ++n < 3) return; Fix(transform); if (n > 5) Destroy(this); }
    /// Metres of free air in front of the eyes, at most 6.
    public static float Room(Vector3 feet, float yaw) { float best = 6; foreach (float y in new[] { 1.05f, 1.42f }) foreach (float a in new[] { -14f, 0, 14 }) { RaycastHit h; var d = Quaternion.Euler(0, yaw + a, 0) * Vector3.forward; if (Physics.Raycast(feet + Vector3.up * y + d * .3f, d, out h, 6, 1, QueryTriggerInteraction.Ignore)) best = Mathf.Min(best, h.distance + .3f); } return best; }
    public static float Ground(Vector3 p) { RaycastHit h; return Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 5, 1, QueryTriggerInteraction.Ignore) ? h.point.y : p.y; }
    public static bool Fix(Transform t)
    {
        var p = t.position; float g = Ground(p); if (Mathf.Abs(g - p.y) > .04f && Mathf.Abs(g - p.y) < 3) { p.y = g; t.position = p; } float yaw = t.eulerAngles.y; if (Room(p, yaw) > 1.5f) return false;
        float best = 0, to = yaw; for (int i = 1; i < 16; i++) { float a = yaw + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 22.5f, r = Room(p, a); if (r > best + 1) { best = r; to = a; } } t.rotation = Quaternion.Euler(0, to, 0); return true;
    }
}
