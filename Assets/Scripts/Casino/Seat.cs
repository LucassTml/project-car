using System;
using System.Collections.Generic;
using UnityEngine;

/// Base for everything you "sit down" at (casino tables, slot machines, arcade cabinets).
/// It is an IPanel only so that walking is blocked; there is no window: the camera eases to the seat and you play on the real objects.
public abstract class Seat : MonoBehaviour, IPanel
{
    static float leftAt = -9; public static void TestReset() { leftAt = -9; }
    protected Vector3 eye, look; protected float fov = 50, sway = 5; float k, curFov = 50; Vector3 e, l; bool on, live; int openFrame; GameObject cover;
    readonly List<Pill> hints = new List<Pill>(); struct Pill { public string t; public Action a; public bool main; }
    /// True while the player sits here.
    public bool Seated { get { return on; } }
    public virtual void Sit()
    {
        if (on || Time.unscaledTime - leftAt < .25f) return; var p = Game.I.player; if (p.held) { Game.I.Say("Coloque no chão o que está segurando primeiro [G]."); return; }
        View(); e = eye; l = look; curFov = fov; k = 0; on = live = true; openFrame = Time.frameCount; if (p.third && p.body) p.body.SetHidden(true); Game.I.Open(this); Hud.Hide = true; Clear(); OnSit();
    }
    protected virtual void OnSit() { }
    protected virtual void OnLeave() { }
    /// Set eye / look (world) and fov for the current moment. Called every frame.
    protected abstract void View();
    /// Labels, hints and other small overlays.
    protected abstract void Overlay();
    readonly List<Renderer> hid = new List<Renderer>(); /// Nobody may sit inside the camera: hide people standing where the player now is.
    void Clear() { hid.Clear(); foreach (var g in FindObjectsByType<Girl>(FindObjectsSortMode.None)) { var d = g.transform.position - eye; d.y = 0; if (g.isPlayer || d.magnitude > .85f) continue; foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hid.Add(r); } } }
    public void OnClose() { foreach (var r in hid) if (r) r.enabled = true; hid.Clear(); on = false; Hud.Hide = false; leftAt = Time.unscaledTime; if (Game.I.player) Game.I.player.ForceView(); OnLeave(); }
    public void Leave() { if (on && Game.I.panel == (IPanel)this) Game.I.Close(); }
    protected virtual bool LeaveKey { get { return Input.GetKeyDown(KeyCode.E); } }

    /// Call from the subclass' LateUpdate (it needs [DefaultExecutionOrder(200)] to run after the player's camera).
    protected void SeatCam()
    {
        if (!live) return; var cam = Game.I.player.cam; float dt = Time.unscaledDeltaTime; k = Mathf.MoveTowards(k, on ? 1 : 0, dt * (on ? 2.2f : 3.2f)); if (k <= 0 && !on) { live = false; return; }
        if (on && Time.frameCount > openFrame + 1 && !Game.I.paused && LeaveKey) { Leave(); return; }
        if (on) View(); float f = 1 - Mathf.Exp(-dt * 5); e = Vector3.Lerp(e, eye, f); l = Vector3.Lerp(l, look, f); curFov = Mathf.Lerp(curFov, fov, f); var q = Quaternion.LookRotation(l - e);
        if (on && sway > 0) { float mx = Mathf.Clamp(Mouse.x / Screen.width * 2 - 1, -1, 1), my = Mathf.Clamp(Mouse.y / Screen.height * 2 - 1, -1, 1); mx *= mx * mx; my *= my * my; swx = Mathf.Lerp(swx, mx, f); swy = Mathf.Lerp(swy, my, f); q = q * Quaternion.Euler(-swy * sway * .6f, swx * sway, 0); q = Quaternion.Euler(q.eulerAngles.x, q.eulerAngles.y, 0); }
        float s = k * k * (3 - 2 * k); cam.transform.position = Vector3.Lerp(cam.transform.position, e, s); cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, q, s); cam.fieldOfView = Mathf.Lerp(68, curFov, s);
    }
    float swx, swy; public static Vector3? FakeMouse; public static Vector3 Mouse { get { return FakeMouse ?? Input.mousePosition; } }

    // ---------- mouse on the real table ----------
    protected static Ray MouseRay { get { return Game.I.player.cam.ScreenPointToRay(Mouse); } }
    /// Point under the mouse on the horizontal plane at local height y of t.
    protected static bool MouseOn(Transform t, float y, out Vector3 local) { var r = MouseRay; var p = new Plane(t.up, t.TransformPoint(new Vector3(0, y, 0))); float d; if (p.Raycast(r, out d)) { local = t.InverseTransformPoint(r.GetPoint(d)); return true; } local = Vector3.zero; return false; }
    protected bool Click(int b = 0) { return on && !Game.I.paused && k > .5f && Input.GetMouseButtonDown(b) && !overHint; }
    bool overHint;

    // ---------- overlay in the virtual 1920x1080 space ----------
    public void Draw() { if (k < .6f) return; hints.Clear(); Overlay(); if (Money) { string m = Game.Brl(Game.I.money); float w = TextW(m, 30) + 54; PillAt(new Rect(1892 - w, 24, w, 54), m, 30, Ink, UI.Green); } DrawHints(); }
    protected virtual bool Money { get { return true; } }
    protected void Hint(string text, Action act = null, bool main = false) { hints.Add(new Pill { t = text, a = act, main = main }); }
    protected static Vector2 ToUi(Vector3 world, out bool front) { var s = Gfx.ToScreen(Game.I.player.cam, world); front = s.z > 0; float u = Screen.height / 1080f; return new Vector2((s.x - (Screen.width - 1920 * u) / 2) / u, (Screen.height - s.y) / u); }
    static GUIStyle pill; static readonly Dictionary<int, Texture2D> pillTex = new Dictionary<int, Texture2D>();
    public static readonly Color Ink = new Color(.10f, .04f, .12f, .80f);
    /// Small rounded label. Returns true when clicked.
    public static bool PillAt(Rect r, string text, int size, Color bg, Color fg, bool click = false)
    {
        if (pill == null) { var t = Kit.Tex("fun_pill", 64, 64, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), Vector2.one * .5f) * 64; return new Color(1, 1, 1, Mathf.Clamp01(32 - d)); }, false); pill = new GUIStyle { border = new RectOffset(31, 31, 31, 31) }; pill.normal.background = t; }
        bool hot = click && r.Contains(Event.current.mousePosition); var o = GUI.color; GUI.color = hot ? Color.Lerp(bg, Color.white, .25f) : bg; if (Event.current.type == EventType.Repaint) { float h = r.height; var m = GUI.matrix; float s = h / 64; GUI.matrix = m * Matrix4x4.TRS(new Vector3(r.x, r.y, 0), Quaternion.identity, new Vector3(s, s, 1)); pill.Draw(new Rect(0, 0, Mathf.Max(64, r.width / s), 64), false, false, false, false); GUI.matrix = m; }
        GUI.color = o; UI.Text(r, text, Art.St(size), fg); return click && GUI.Button(r, GUIContent.none, GUIStyle.none);
    }
    public static float TextW(string t, int size) { return Art.St(size).CalcSize(new GUIContent(Lang.T(t))).x; }
    /// Floating tag at a place in the world.
    protected void Tag(Vector3 world, string text, int size = 24, Color? fg = null, Color? bg = null, float dy = 0) { bool f; var p = ToUi(world, out f); if (!f) return; float w = TextW(text, size) + size * 1.1f, h = size * 1.6f; PillAt(new Rect(p.x - w / 2, p.y - h / 2 + dy, w, h), text, size, bg ?? Ink, fg ?? UI.Cream); }
    static GUIStyle bub; /// Speech bubble above somebody's head.
    protected void Bubble(Vector3 world, string who, string line)
    {
        bool f; var p = ToUi(world, out f); if (!f || string.IsNullOrEmpty(line)) return; if (bub == null) bub = new GUIStyle(UI.Label) { fontSize = 23, alignment = TextAnchor.MiddleCenter, wordWrap = true }; line = Lang.T(line); var c = new GUIContent(line); float w = Mathf.Min(520, bub.CalcSize(c).x + 4), h = bub.CalcHeight(c, w); p.x = Mathf.Clamp(p.x, 320, 1340); p.y = Mathf.Max(p.y, h + 60);
        var r = new Rect(p.x - w / 2 - 24, p.y - h - 22, w + 48, h + 26); Round(r, new Color(1, .97f, .98f, .94f)); Round(new Rect(r.x + 20, r.y - 17, TextW(who, 19) + 26, 30), Art.Pink); UI.Text(new Rect(r.x + 20, r.y - 17, TextW(who, 19) + 26, 30), who, Art.St(19), Color.white); var o = bub.normal.textColor; bub.normal.textColor = Kit.Hex("3a1c3c"); UI.L(new Rect(r.x + 24, r.y + 14, w, h), line, bub); bub.normal.textColor = o;
    }
    static GUIStyle round; public static void Round(Rect r, Color c) { if (round == null) { var t = Kit.Tex("fun_round", 48, 48, (u, v) => { float x = Mathf.Abs(u - .5f) * 48, y = Mathf.Abs(v - .5f) * 48, dx = Mathf.Max(0, x - 8), dy = Mathf.Max(0, y - 8); return new Color(1, 1, 1, Mathf.Clamp01(16.5f - Mathf.Sqrt(dx * dx + dy * dy))); }, false); round = new GUIStyle { border = new RectOffset(16, 16, 16, 16) }; round.normal.background = t; } var o = GUI.color; GUI.color = c; GUI.Label(r, GUIContent.none, round); GUI.color = o; }
    void DrawHints()
    {
        const int S = 22; float tot = -14; foreach (var h in hints) tot += TextW(h.t, S) + 40 + 14; float x = 960 - tot / 2, y = 1012; bool hov = false; var m = Event.current.mousePosition;
        for (int i = 0; i < hints.Count; i++) { var h = hints[i]; float w = TextW(h.t, S) + 40; var r = new Rect(x, y, w, 44); if (h.a != null && r.Contains(m)) hov = true; if (PillAt(r, h.t, S, h.main ? new Color(.88f, .30f, .58f, .95f) : Ink, h.a == null && !h.main ? new Color(1, .95f, .9f, .75f) : UI.Cream, h.a != null)) { Sfx.Play("click", .5f); h.a(); break; } x += w + 14; } if (Event.current.type == EventType.Repaint) overHint = hov;
    }
}

/// Light tweening for cards, chips and other small things: position (with a hop) and rotation.
public class Tw : MonoBehaviour
{
    class T { public Transform t; public Vector3 a, b; public Quaternion qa, qb; public float s, d, arc, spin; public Action done; public bool started; } static Tw I; readonly List<T> l = new List<T>();
    static Tw Get() { if (!I) I = new GameObject("Tweens").AddComponent<Tw>(); return I; }
    /// Local-space move. arc = extra height in the middle of the way. delay in seconds.
    public static void Move(Transform t, Vector3 to, Quaternion rot, float dur, float arc = 0, float delay = 0, Action done = null) { var m = Get(); m.l.RemoveAll(x => x.t == t); m.l.Add(new T { t = t, b = to, qb = rot, s = Time.time + delay, d = Mathf.Max(.01f, dur), arc = arc, done = done }); }
    public static bool Busy(Transform t) { return I && I.l.Exists(x => x.t == t); }
    void Update()
    {
        for (int i = 0; i < l.Count; i++)
        {
            var w = l[i]; if (!w.t) { l.RemoveAt(i--); continue; } float x = (Time.time - w.s) / w.d; if (x < 0) continue; if (!w.started) { w.started = true; w.a = w.t.localPosition; w.qa = w.t.localRotation; }
            float k = Mathf.Clamp01(x); k = 1 - (1 - k) * (1 - k) * (1 - k * .4f); w.t.localPosition = Vector3.Lerp(w.a, w.b, k) + Vector3.up * (w.arc * 4 * k * (1 - k)); w.t.localRotation = Quaternion.Slerp(w.qa, w.qb, k); if (x >= 1) { l.RemoveAt(i--); if (w.done != null) w.done(); }
        }
    }
}

/// Switches things on and off by distance, so far-away places cost nothing.
public class Near : MonoBehaviour
{
    public Vector3 centre; public float dist = 60; public GameObject[] objs = new GameObject[0]; public Behaviour[] comps = new Behaviour[0]; public Action<bool> changed; public bool Is { get; private set; } float t; bool first = true;
    public static Near On(GameObject host, Vector3 centre, float dist, params GameObject[] objs) { var n = host.AddComponent<Near>(); n.centre = centre; n.dist = dist; n.objs = objs; return n; }
    /// Apply the state again (after somebody else switched the objects).
    public void Again() { first = true; }
    void Update() { t -= Time.unscaledDeltaTime; if (t > 0 && !first) return; t = .3f; var p = Game.I && Game.I.player ? Game.I.player.cam.transform.position : Vector3.zero; float d = new Vector2(p.x - centre.x, p.z - centre.z).magnitude; bool n = d < dist + (Is ? 4 : 0); if (n == Is && !first) return; first = false; Is = n; foreach (var o in objs) if (o && o != gameObject) o.SetActive(n); foreach (var c in comps) if (c) c.enabled = n; if (changed != null) changed(n); }
}
