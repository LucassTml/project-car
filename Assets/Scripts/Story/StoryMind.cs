using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The story's heartbeat: keys, dialogue camera, objective tracker, world marker, phone.
[DefaultExecutionOrder(500)]
public class StoryMind : MonoBehaviour
{
    static bool Truck_() { var c = Game.I.player.car; return TowService.Truck && (c == TowService.Truck || !c && (TowService.Truck.transform.position - Game.I.player.transform.position).magnitude < 45); }
    public static StoryMind I; Girl look; float lookW, tick, turnBack; Vector3 fromPos; Quaternion fromRot; float fromFov; Transform turned; Quaternion turnedRot; Vector3 turnedAt; /// This person is in a conversation with the player right now.
    public static bool Talks(Transform t) { return I && I.look && I.turned && (I.turned == t || I.turned.IsChildOf(t) || t.IsChildOf(I.turned)); } bool hadBody; float trackerA; string lastObj; float objT; readonly Dictionary<Car, PartItem> batt = new Dictionary<Car, PartItem>(); public static bool ShowTracker = true;
    void Awake() { I = this; }
    public void ResetAll() { batt.Clear(); look = null; seenAt = 0; lookW = 0; Jobs.I.ResetScene(); Tutorial.Reset(); Minis.Reset(); }
    public void NewGame() { Story.Set("chapter", 0); Tutorial.Begin(); }

    void Update()
    {
        var g = Game.I; if (g.title || !g.player) return; var tp = TalkPanel.Cur; if (tp != null && g.panel == tp) tp.Tick();
        if (!Creative.On && !Story.Plain && !Story.Has("motinha") && g.player && !g.Busy && Time.timeSinceLevelLoad > 5) { Workshop.GiveMoped(); if (Game.I.jobsDone > 0) g.Say("A motinha velha do Vovô está na oficina, com gasolina. É sua.", UI.Pink); } if (In.GetKeyDown(KeyCode.J) && !g.paused && !(g.panel is TalkPanel) && !UI.Typing) { if (g.panel is Notebook) g.Close(); else if (g.panel == null) g.Open(new Notebook()); } if (In.GetKeyDown(KeyCode.N) && !g.paused && g.panel == null && !UI.Typing && g.player && !g.player.Driving && !g.title) PcDesk.Pocket();
        if (g.panel == null && !g.paused) { Phone.Update(); if (In.GetKeyDown(KeyCode.C)) Phone.Answer(); }
        if (g.player.Driving) Story.LastCar = g.player.car.def.id;
        tick -= Time.deltaTime; if (tick < 0) { tick = .4f; Quests.Tick(); Batteries(); FirstStart(); }
    }
    /// A fresh battery comes charged from the shop.
    void Batteries()
    {
        foreach (var c in Car.All) { if (!c) continue; var s = c["battery"]; if (s == null) continue; PartItem old; bool known = batt.TryGetValue(c, out old); if (known && s.part && s.part != old && s.part.cond > .1f) c.charge = Mathf.Max(c.charge, Mathf.Clamp01(s.part.cond * .95f)); if (!known || s.part) batt[c] = s.part; }
    }
    void FirstStart() { foreach (var c in Car.All) if (c && c.owned && c.motor && c.motor.running && c.motor.rpm > 600 && !Story.Has("ran_" + c.def.id)) { Story.Set("ran_" + c.def.id); StoryBus.Fire("first_start:" + c.def.id); } }

    // ---------------- dialogue camera
    public void LookAt(Girl g)
    {
        var p = Game.I.player; if (g == null) { if (look) { turnBack = 1.2f; } look = null; Gfx.Focus(0); if (p) p.ForceView(); return; }
        look = g; var root = g.GetComponentInParent<Npc>() ? g.GetComponentInParent<Npc>().transform : g.transform; if ((g.pose == Pose.Idle || g.pose == Pose.Wave) && !g.GetComponentInParent<Car>()) { if (turned != root) { turned = root; turnedRot = root.rotation; } turnedAt = root.position; } else turned = null; if (lookW < .01f) { fromPos = p.cam.transform.position; fromRot = p.cam.transform.rotation; fromFov = p.cam.fieldOfView; }
        if (p.body && !p.Driving) p.body.SetHidden(true);
    }
    static Transform Head(Girl g) { var r = g.GetComponent<GirlRig>(); if (r && r.boneNames != null) { int i = Array.IndexOf(r.boneNames, "head"); if (i >= 0 && r.bones[i]) return r.bones[i]; } return g.transform; }
    Transform head; Girl headOf; Vector3 aim;
    void LateUpdate()
    {
        var g = Game.I; if (g.title || !g.player || !g.player.cam) return; float dt = Time.unscaledDeltaTime; lookW = Mathf.MoveTowards(lookW, look ? 1 : 0, dt * (look ? 1.9f : 3.2f));
        if (turned && !look) { var wk = turned.GetComponentInParent<Walker>(); if (!wk) wk = turned.GetComponentInChildren<Walker>(); if (wk && wk.enabled || (turned.position - turnedAt).sqrMagnitude > .01f) turned = null; } /* somebody who walks off after the talk looks where they go, not where they stood before */
        if (turned) { if (look) { var d = g.player.transform.position - turned.position; d.y = 0; if (d.sqrMagnitude > .1f) turned.rotation = Quaternion.RotateTowards(turned.rotation, Quaternion.LookRotation(d), 220 * dt); } else { turnBack -= dt; turned.rotation = Quaternion.RotateTowards(turned.rotation, turnedRot, 160 * dt); if (turnBack < 0) { turned.rotation = turnedRot; turned = null; } } }
        if (lookW <= 0) return; var cam = g.player.cam; if (look) { if (headOf != look) { headOf = look; head = Head(look); } aim = head.position + Vector3.up * .06f; }
        var from = g.player.transform.position; from.y = aim.y; var dir = aim - from; dir.y = 0; if (dir.sqrMagnitude < .04f) dir = cam.transform.forward; dir.Normalize(); var right = Vector3.Cross(Vector3.up, dir); Vector3 pos = aim - dir * 1.45f + right * .16f + Vector3.up * .05f; RaycastHit h; if (Physics.Linecast(aim - dir * .3f, pos, out h, 1, QueryTriggerInteraction.Ignore) && (!look || !h.collider.transform.IsChildOf(look.transform.root) && !look.transform.IsChildOf(h.collider.transform))) pos = h.point + dir * .1f;
        var rot = Quaternion.LookRotation(aim + right * .10f + Vector3.down * .27f - pos); float w = Mathf.SmoothStep(0, 1, lookW); cam.transform.position = Vector3.Lerp(cam.transform.position, pos, w); cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, rot, w); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 40, w); if (look) Gfx.Focus(Vector3.Distance(pos, aim), 2.6f);
    }

    // ---------------- on-screen
    static GUIStyle small, dist; float seenAt; string qTitle, obj; Vector3? at;
    void OnGUI()
    {
        var g = Game.I; if (g.title || !g.player || g.paused) return; UI.Begin(); GUI.depth = 1; if (Phone.Ringing != null && !(g.panel is TalkPanel)) Phone.Draw(); if (g.panel != null) return;
        if (small == null) { small = new GUIStyle(UI.Small) { fontSize = 20 }; dist = new GUIStyle(UI.Center) { fontSize = 17, fontStyle = FontStyle.Bold }; }
        var q = Quests.Focus; if (Time.unscaledTime > seenAt) { seenAt = Time.unscaledTime + .1f; qTitle = q != null ? q.def.title : null; obj = q != null ? q.Text : null; at = q != null ? q.Target : null; if (Night.Cur != null || q == null || TowService.Cur != null && Truck_()) { string rh; Vector3? ra; var ro = RoadLife.Hint(out rh, out ra); if (ro != null) { obj = ro; qTitle = rh; at = ra; } } if (obj == null) obj = Jobs.I.Hint(out qTitle, out at); } if (obj == null) return; if (obj != lastObj) { lastObj = obj; objT = Time.unscaledTime; }
        if (ShowTracker)
        {
            float w = 400, h = small.CalcHeight(new GUIContent(obj), w - 60) + 46; float pop = Mathf.Clamp01((Time.unscaledTime - objT) * 3); var r = new Rect(24 - (1 - pop) * 60, Mathf.Max(170, g.ToastBottom + 14), w, h); Skin.Box(r, UI.Dk(.04f, .80f * pop), 14); Skin.Box(new Rect(r.x, r.y, 8, h), UI.Acc(pop), 4); if (q != null && qTitle == q.def.title && q.def.giver != null && Cast.All.ContainsKey(q.def.giver)) UI.Img(new Rect(r.xMax - 50, r.y - 14, 78, 78), Cast.ChibiFace(q.def.giver, "happy"), new Color(1, 1, 1, pop)); UI.Text(new Rect(r.x + 24, r.y + 8, w - 40, 28), qTitle, UI.Tiny, UI.Pink); UI.L(new Rect(r.x + 24, r.y + 34, w - 44, h), obj, small);
        }
        if (at != null && Settings.Hints) Mark(at.Value);
    }
    void Mark(Vector3 w)
    {
        if (Event.current.type != EventType.Repaint) return; var cam = Game.I.player.cam; float d = Vector3.Distance(cam.transform.position, w); if (d < 1.1f) return; float k = Screen.height / 1080f; var s = Gfx.ToScreen(cam, w + Vector3.up * (.25f + Mathf.Sin(Time.unscaledTime * 3) * .04f)); float half = (Screen.width / k) / 2; Vector2 p = new Vector2(s.x / k + 960 - half, 1080 - s.y / k); if (s.z < 0) { p = new Vector2(1920 - p.x, 1080); } float x0 = 960 - half + 40, x1 = 960 + half - 40; bool off = s.z < 0 || p.x < x0 || p.x > x1 || p.y < 60 || p.y > 980; p.x = Mathf.Clamp(p.x, x0, x1); p.y = Mathf.Clamp(p.y, 90, 960);
        float z = off ? 26 : Mathf.Lerp(30, 24, Mathf.Clamp01(d / 60)); var o = GUI.color; var mt = GUI.matrix; GUI.color = new Color(1, 1, 1, Mathf.Clamp01((d - 1.1f) * 2) * .9f); if (off) { float ang = s.z < 0 ? p.x < 960 ? 90 : -90 : p.x <= x0 ? 90 : p.x >= x1 ? -90 : p.y < 100 ? 180 : 0; GUIUtility.RotateAroundPivot(ang, GUI.matrix.MultiplyPoint(new Vector3(p.x, p.y - z / 2, 0))); } GUI.DrawTexture(new Rect(p.x - z / 2, p.y - z, z, z), Marks.Tip); GUI.matrix = mt; GUI.color = o; if (d > 6) UI.Shadow(new Rect(p.x - 50, p.y - 2, 100, 22), d.ToString("F0") + " m", dist, Color.white);
    }
}

/// Calls on Hana's mobile phone. [C] answers.
public static class Phone
{
    class C { public string npc, convo; public float wait; } static readonly List<C> queue = new List<C>(); static C ring; static float t, bell; public static string Ringing { get { return ring != null ? ring.npc : null; } }
    public static void Call(string npc, string convo, float delay = 4) { if (Story.WasSeen(convo) || queue.Any(c => c.convo == convo) || ring != null && ring.convo == convo) return; queue.Add(new C { npc = npc, convo = convo, wait = delay }); }
    public static void Clear() { queue.Clear(); ring = null; }
    /// Calls that make no sense any more.
    public static void Forget(string part) { queue.RemoveAll(c => c.convo.Contains(part)); if (ring != null && ring.convo.Contains(part)) ring = null; }
    public static List<string> Waiting() { var l = queue.Select(c => c.npc + "|" + c.convo).ToList(); if (ring != null) l.Insert(0, ring.npc + "|" + ring.convo); return l; }
    public static void Update()
    {
        if (ring != null) { t += Time.deltaTime; bell -= Time.deltaTime; if (bell < 0) { bell = 1.6f; Sfx.Play("spin", .4f); Sfx.Play("coin", .35f); } if (t > 28) { ring.wait = 75; queue.Add(ring); ring = null; Game.I.Say("Chamada perdida. Vão ligar de novo."); } return; }
        for (int i = 0; i < queue.Count; i++) { queue[i].wait -= Time.deltaTime; if (queue[i].wait <= 0) { ring = queue[i]; queue.RemoveAt(i); t = 0; bell = 0; return; } }
    }
    public static bool Answer() { if (ring == null) return false; var c = ring; ring = null; if (Game.I.player.Driving && Mathf.Abs(Game.I.player.car.speed) > 2) { Game.I.Say("Dirigindo não! Pare o carro primeiro."); c.wait = 6; queue.Add(c); return false; } TalkPanel.Start(Talk.Get(c.convo), c.npc); return true; }
    public static void Draw() { float sh = Mathf.Sin(Time.unscaledTime * 40) * (Mathf.Repeat(t, 1.6f) < .8f ? 3 : 0); var r = new Rect(1500 + sh, 760, 380, 130); var col = Cast.Get(ring.npc).color; Skin.Box(r, UI.Dk(.04f, .95f), 24); Skin.Box(new Rect(r.x + 12, r.y + 12, 106, 106), col, 20); var f = Cast.ChibiFace(ring.npc, "happy"); if (f) GUI.DrawTexture(new Rect(r.x + 14, r.y + 14, 102, 102), f, ScaleMode.ScaleAndCrop); UI.Text(new Rect(r.x + 132, r.y + 14, 240, 36), Cast.Name(ring.npc), UI.H3, col); UI.L(new Rect(r.x + 132, r.y + 48, 240, 30), "está ligando...", UI.Small); UI.Text(new Rect(r.x + 132, r.y + 82, 240, 34), "[C] atender", UI.Label, UI.Yellow); }
}
