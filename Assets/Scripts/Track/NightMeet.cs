using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The meeting at the viewpoint, 21h to 3h: the rivals and their cars along the road, a crowd, coloured lights and music. Built the first time she comes near at night, one piece per frame, then only switched on and off.
public class NightMeet : MonoBehaviour
{
    Transform all; readonly Dictionary<string, GameObject> stand = new Dictionary<string, GameObject>(); readonly List<Girl> crowd = new List<Girl>(); int step; float t, sayT; AudioSource music; bool on; readonly List<System.Action> jobs = new List<System.Action>(); public bool Ready { get { return step > 0 && step >= jobs.Count; } } readonly List<Light> lamps = new List<Light>(); readonly HashSet<string> away = new HashSet<string>();
    public static NightMeet I; void Awake() { I = this; }
    /// The rival is out racing: her car and herself are not at the meeting.
    public void Hide(string id, bool hide) { if (hide) away.Add(id); else away.Remove(id); GameObject g; if (stand.TryGetValue(id, out g) && g) g.SetActive(!hide); }
    void Plan()
    {
        var r = Roads.Get("serra"); all = Kit.Node(transform, Vector3.zero, "corujas").transform; float mid = Night.Mir; var W = Night.Ladder; var o = Serra.Mirante;
        // cars on the shoulder, noses towards the road, away from the entrance of the terrace
        float tside = Mathf.Sign(Vector3.Dot(o - r.At(mid, out _), r.Beside(mid, 1) - r.At(mid, out _))); for (int i = 0; i < W.Count; i++) { int k = i; jobs.Add(() => One(W[k], r, mid + (k < 4 ? -44 + k * 7.5f : 20 + (k - 4) * 7.5f), tside)); }
        jobs.Add(() => { // lights and sound
            var n = Kit.Node(all, o + new Vector3(3.2f, .06f, 6.4f), "som", new Vector3(0, 205, 0)).transform; var k = Kit.Mat(Kit.Hex("17171b"), .3f); var g1 = Kit.Glow(Kit.Hex("ff4fa0"), 3); foreach (int s in new[] { -1, 1 }) { Kit.Box(n, new Vector3(s * 1.5f, .85f, 0), new Vector3(.75f, 1.7f, .6f), k); foreach (float y in new[] { .45f, 1.1f }) { Kit.Cyl(n, new Vector3(s * 1.5f, y, .305f), .24f, .02f, Kit.Mat(Kit.Hex("3a3a42"), .4f), new Vector3(90, 0, 0), false, 20); Kit.Torus(n, new Vector3(s * 1.5f, y, .318f), .25f, .012f, g1, new Vector3(90, 0, 0)); } } Kit.Box(n, new Vector3(0, .5f, .05f), new Vector3(1.7f, 1, .7f), Kit.Mat(Kit.Hex("3a2150"), .3f)); Kit.Box(n, new Vector3(0, 1.03f, .05f), new Vector3(1.8f, .05f, .8f), k, false); foreach (int s in new[] { -1, 1 }) Kit.Cyl(n, new Vector3(s * .42f, 1.075f, .05f), .2f, .03f, Kit.Mat(Kit.Hex("0c0c0e"), .7f), null, false, 24); Kit.Text(n, new Vector3(0, .55f, .415f), "CORUJAS", .3f, Kit.Hex("ff9fd0"), new Vector3(0, 180, 0)); Deco.Prop("boombox", n, new Vector3(.75f, 1.055f, .0f), 160, .8f);
            music = Sfx.Loop("phonk_corrida", n, Vector3.up, 0, 75); for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad, b = (i + 1) * 60 * Mathf.Deg2Rad; Deco.Fairy(all, o + new Vector3(Mathf.Cos(a) * 12.4f, 3.6f, Mathf.Sin(a) * 12.4f), o + new Vector3(Mathf.Cos(b) * 12.4f, 3.6f, Mathf.Sin(b) * 12.4f), .7f, 11, "ff7fb5", "ffd84d", "7fd6ff"); Kit.Cyl(all, o + new Vector3(Mathf.Cos(a) * 12.4f, 1.85f, Mathf.Sin(a) * 12.4f), .035f, 3.7f, k, null, false, 8); }
        });
        jobs.Add(() => { Lamp(o + new Vector3(1, 4.6f, 4), "ff7fb5", 17, 1.9f); Lamp(o + new Vector3(-5, 4.2f, -4), "7fb8ff", 16, 1.5f); foreach (float d in new[] { -33f, 32f }) { var p = r.Beside(mid + d, tside * (r.half + 1)); p.y = RoadLife.Ground(p); var h = Kit.Node(all, p, "poste").transform; Kit.Cyl(h, new Vector3(0, 2.3f, 0), .05f, 4.6f, Kit.Mat(Kit.Hex("3a3d42"), .4f, .5f), null, false, 8); Kit.Box(h, new Vector3(0, 4.6f, 0), new Vector3(.5f, .08f, .2f), Kit.Glow(Kit.Hex("ffe0b0"), 3), false); Lamp(p + Vector3.up * 4.2f, "ffd9a0", 19, 2.1f); } });
        var pp = new[] { new Vector4(.4f, 3.2f, 200, 5), new Vector4(-.9f, 1.4f, 20, 5), new Vector4(4.4f, 2.6f, 260, 9), new Vector4(-4.6f, -6.4f, 60, 10), new Vector4(6.4f, -2.8f, 280, 4) }; string[] pm = { "ped02", "ped07", "ped09", "ped06", "ped10" }; for (int i = 0; i < pp.Length; i++) { int k = i; jobs.Add(() => { var q = o + new Vector3(pp[k].x, .06f, pp[k].y); var g = Girl.Spawn(pm[k], all, Vector3.zero, 0, (Pose)(int)pp[k].w); if (!g) return; g.transform.position = q; g.transform.rotation = Quaternion.Euler(0, pp[k].z, 0); g.Tint(Folk.Dyes[(k * 2 + 1) % 7]); crowd.Add(g); }); }
    }
    void Lamp(Vector3 p, string c, float range, float power) { lamps.Add(Kit.Lamp(all, p, Kit.Hex(c), range, power)); }
    void One(NightRival w, RoadPath r, float s, float side)
    {
        var p = r.Beside(s, side * (r.half + 2.15f)); p.y = RoadLife.Ground(p); var n = Kit.Node(all, p, "rival_" + w.id); stand[w.id] = n; float yaw = r.Yaw(s) + (side > 0 ? -68 : 68); var road = r.At(s, out _); var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var d = PartDB.Car(w.car); float yf = RoadLife.Ground(p + fwd * 1.2f), yb = RoadLife.Ground(p - fwd * 1.2f); var car = Bits.ParkedCar(n.transform, w.car, w.col, p + Vector3.up * .02f, yaw, .08f); car.position = new Vector3(p.x, (yf + yb) / 2 + .02f, p.z); car.rotation = Quaternion.Euler(-Mathf.Atan2(yf - yb, 2.4f) * Mathf.Rad2Deg, yaw, 0); if (!n.GetComponentInChildren<Collider>()) { var bc = car.gameObject.AddComponent<BoxCollider>(); bc.center = Vector3.up * .7f; bc.size = new Vector3(d.wid, 1.2f, d.len); }
        var neon = Kit.Box(car, new Vector3(0, .13f, 0), new Vector3(d.wid * .72f, .02f, d.len * .66f), Kit.Glow(Kit.Hex(w.col2 ?? "ff7fb5"), 2.6f), false); neon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var at = car.TransformPoint(new Vector3((side > 0 ? 1 : -1) * (d.wid / 2 + .55f), 0, d.len * .32f)); at.y = RoadLife.Ground(at); RoadLife.Person(w.id, w.name, w.model, w.dye, at, yaw, w.pose, () => Night.Cur != null ? null : "[E] Falar com " + w.name + (Night.Beaten(w.id) ? "" : Night.Ladder.IndexOf(w) == Night.Rank ? "  <color=#ffd84d>!</color>" : ""), () => { var g = n.GetComponentInChildren<Girl>(); TalkPanel.Start(RoadTalk.Challenge(w), w.id, null, g); }, n.transform); n.SetActive(!away.Contains(w.id)); if (step <= jobs.Count) n.SetActive(!away.Contains(w.id));
    }
    /// Called every frame by Night.
    public void See(float dt)
    {
        if (all && on && step < jobs.Count) { jobs[step++](); return; } if (music) music.volume = Mathf.MoveTowards(music.volume, on ? .5f * Settings.Music : 0, dt * .3f);
        t -= dt; if (t > 0) return; t = .5f; var p = Game.I.player.transform.position; if (Game.I.player.Driving) p = Game.I.player.car.transform.position; float d = Vector3.Distance(p, Serra.Mirante); bool want = Night.Hours && !Creative.On && d < (on ? 210 : 170) && (!Story.Plain || Night.Bot || Force); if (want != on) { on = want; if (on && !all) Plan(); if (all) all.gameObject.SetActive(on); } if (!on) return;
        foreach (var l in lamps) if (l.enabled != d < 120) l.enabled = d < 120; sayT -= .5f; if (sayT < 0 && d < 14 && !Game.I.Busy && Night.Cur == null) { sayT = Random.Range(25, 50); var g = crowd.OrderBy(x => (x.transform.position - p).sqrMagnitude).FirstOrDefault(); if (g) g.Say(RoadTalk.Crowd[Random.Range(0, RoadTalk.Crowd.Length)]); }
    }
    public static bool Force;
}
