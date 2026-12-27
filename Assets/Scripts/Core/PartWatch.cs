using System.Collections.Generic;
using UnityEngine;

/// Makes sure nothing gets lost: things that fall out of the world come back to the workbench, and loose parts can be found with [X].
public class PartWatch : MonoBehaviour
{
    public static PartWatch I; public static readonly List<Carryable> All = new List<Carryable>(); readonly List<KeyValuePair<Carryable, float>> fresh = new List<KeyValuePair<Carryable, float>>(); readonly HashSet<Carryable> suspects = new HashSet<Carryable>(); float t; public static float Finder;
    public static readonly Vector3 Bench = new Vector3(-3.6f, 1.25f, 21.2f);
    /// A part just left a car or the hand: point at it for a while.
    public static void Dropped(Carryable c) { if (!I || !c) return; I.fresh.RemoveAll(x => !x.Key || x.Key == c); I.fresh.Add(new KeyValuePair<Carryable, float>(c, Time.time + 25)); if (I.fresh.Count > 6) I.fresh.RemoveAt(0); }
    void Awake() { I = this; All.Clear(); Finder = 0; gameObject.AddComponent<Stow>(); }
    void Update()
    {
        var g = Game.I; if (g.title || !g.player) return; Finder = Mathf.MoveTowards(Finder, !g.Busy && !g.player.Driving && In.GetKey(KeyCode.X) ? 1 : 0, Time.deltaTime * 5); t -= Time.deltaTime; if (t > 0) return; t = .8f; int n = 0;
        for (int i = All.Count - 1; i >= 0; i--)
        {
            var c = All[i]; if (!c) { All.RemoveAt(i); continue; } if (c.held || c.stowed || !c.gameObject.activeInHierarchy) continue; var pi = c as PartItem; if (pi && pi.slot != null) continue; var p = c.transform.position; bool bad = float.IsNaN(p.x) || p.y < -1.5f && p.y > -60 || p.y > 200 || p.y < -400 || Mathf.Abs(p.x) > 3000 || c.rb && !c.rb.isKinematic && c.rb.linearVelocity.y < -28; if (!bad || g.player.Yaw == float.MinValue || Time.timeSinceLevelLoad < 3) { suspects.Remove(c); continue; } if (suspects.Add(c)) continue;
            if (c.rb) { c.rb.linearVelocity = Vector3.zero; c.rb.angularVelocity = Vector3.zero; } c.transform.position = Bench + new Vector3(n++ * .3f, 0, 0); c.transform.rotation = Quaternion.identity; g.Say("Achei uma peça perdida: " + c.Title + ". Deixei na bancada da oficina.", UI.Yellow);
        }
    }
    static Vector2 Ui(Vector3 w, out bool front) { var s = Gfx.ToScreen(Game.I.player.cam, w); front = s.z > 0; float u = Screen.height / 1080f; return new Vector2((s.x - (Screen.width - 1920 * u) / 2) / u, (Screen.height - s.y) / u); }
    static void Mark(Vector3 w, string label, Color c, float a, bool big)
    {
        bool f; var p = Ui(w, out f); float half = Screen.width / (Screen.height / 1080f) / 2; bool off = !f || p.x < 960 - half + 40 || p.x > 960 + half - 40 || p.y < 60 || p.y > 980; if (off) { if (!big) return; var d = f ? p - new Vector2(960, 540) : new Vector2(960, 540) - p; if (!f) d.y = Mathf.Abs(d.y) + 200; d.Normalize(); p = new Vector2(960 + d.x * 560, 520 + d.y * 330); }
        float s = big ? 20 + Mathf.Sin(Time.unscaledTime * 5) * 4 : 13; GUI.color = new Color(1, 1, 1, a); UI.Img(new Rect(p.x - s, p.y - s, s * 2, s * 2), "soft", c); UI.Img(new Rect(p.x - s * .34f, p.y - s * .34f, s * .68f, s * .68f), "dot", Color.white); if (label != null) { float w2 = UI.Width(label, UI.Bold) * .8f + 26; UI.Soft(new Rect(p.x - w2 / 2, p.y - s - 36, w2, 32), .95f); UI.T(new Rect(p.x - w2 / 2, p.y - s - 37, w2, 32), label, UI.Bold, 18, TextAnchor.MiddleCenter, Color.white); } GUI.color = Color.white;
    }
    /// Called by the HUD.
    public static void Draw(Player p)
    {
        if (!I) return; var e = p.transform.position; if (p.held is PartItem) { foreach (var s in p.fitSlots) if (s != p.ghostSlot && s.anchor) Mark(s.ghost ? Player.GhostPos(s) : s.anchor.position, s.asm.Label(s), UI.Green, 1, true); return; }
        for (int i = I.fresh.Count - 1; i >= 0; i--) { var c = I.fresh[i].Key; float left = I.fresh[i].Value - Time.time; if (!c || c.held || c.stowed || left <= 0 || c is PartItem && ((PartItem)c).slot != null) { I.fresh.RemoveAt(i); continue; } float d = Vector3.Distance(c.transform.position, e); if (d > 14 || Finder > 0) continue; Mark(c.transform.position + Vector3.up * .12f, d < 5 ? Name(c) : null, UI.Pink, Mathf.Clamp01(left / 2) * .9f, false); }
        if (Finder > 0) { int n = 0; Carryable best = null; float ba = 16; foreach (var c in All) { if (!c || c.held || c.stowed || !c.gameObject.activeInHierarchy || c is PartItem && ((PartItem)c).slot != null || (c.transform.position - e).sqrMagnitude > 196) continue; float an = Vector3.Angle(p.cam.transform.forward, c.transform.position - p.cam.transform.position); if (an < ba) { ba = an; best = c; } } foreach (var c in All) { if (!c || c.held || c.stowed || !c.gameObject.activeInHierarchy || c is PartItem && ((PartItem)c).slot != null) continue; if ((c.transform.position - e).sqrMagnitude > 14 * 14) continue; if (n++ > 40) break; bool near = c == best; Mark(c.transform.position + Vector3.up * .1f, near ? Name(c) : null, c is PartItem ? UI.Yellow : UI.Blue, Finder, false); } }
    }
    static string Name(Carryable c) { var p = c as PartItem; return p ? p.def.name : c.Title; }
}
