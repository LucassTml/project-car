using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

/// The game reads keys, mouse and axes through this class (it hides UnityEngine.Input), so a game controller can press the same keys. See Pad.
public static class Input
{
    public static bool GetKey(KeyCode k) { return UnityEngine.Input.GetKey(Binds.Real(k)) || Pad.Held(k); }
    public static bool GetKeyDown(KeyCode k) { return UnityEngine.Input.GetKeyDown(Binds.Real(k)) || Pad.Down(k); }
    public static bool GetKeyUp(KeyCode k) { return UnityEngine.Input.GetKeyUp(Binds.Real(k)) || Pad.Up(k); }
    public static bool GetMouseButton(int b) { return UnityEngine.Input.GetMouseButton(b) || Pad.Held(KeyCode.Mouse0 + b); }
    public static bool GetMouseButtonDown(int b) { return UnityEngine.Input.GetMouseButtonDown(b) || Pad.Down(KeyCode.Mouse0 + b); }
    public static bool GetMouseButtonUp(int b) { return UnityEngine.Input.GetMouseButtonUp(b) || Pad.Up(KeyCode.Mouse0 + b); }
    public static float GetAxis(string a) { return UnityEngine.Input.GetAxis(a) + Pad.Axis(a); }
    static float Two(KeyCode p, KeyCode n, KeyCode p2, KeyCode n2) { return (UnityEngine.Input.GetKey(Binds.Real(p)) || UnityEngine.Input.GetKey(p2) ? 1 : 0) - (UnityEngine.Input.GetKey(Binds.Real(n)) || UnityEngine.Input.GetKey(n2) ? 1 : 0); }
    public static float GetAxisRaw(string a) { float v = (Binds.Any && a == "Vertical" ? Two(KeyCode.W, KeyCode.S, KeyCode.UpArrow, KeyCode.DownArrow) : Binds.Any && a == "Horizontal" ? Two(KeyCode.D, KeyCode.A, KeyCode.RightArrow, KeyCode.LeftArrow) : UnityEngine.Input.GetAxisRaw(a)) + Pad.Axis(a); return a[0] == 'M' ? v : Mathf.Clamp(v, -1, 1); }
    public static Vector3? testMouse; public static Vector3 mousePosition { get { return testMouse ?? UnityEngine.Input.mousePosition; } } public static Vector2 mouseScrollDelta { get { return UnityEngine.Input.mouseScrollDelta; } } public static string inputString { get { return UnityEngine.Input.inputString; } }
    public static bool anyKey { get { return UnityEngine.Input.anyKey || Pad.Any; } } public static bool anyKeyDown { get { return UnityEngine.Input.anyKeyDown || Pad.AnyDown; } }
}

/// Game controllers (Xbox and compatible through XInput, PlayStation through Unity). The buttons press the game's own keys, depending on what the player is doing: walking, driving, sitting at a game, or using a menu.
/// In menus the left stick moves the real mouse pointer, the cross jumps from button to button.
[DefaultExecutionOrder(-900)]
public class Pad : MonoBehaviour
{
    [Flags] public enum B { Up = 1, Down = 2, Left = 4, Right = 8, Start = 16, Back = 32, L3 = 64, R3 = 128, LB = 256, RB = 512, A = 0x1000, B_ = 0x2000, X = 0x4000, Y = 0x8000, LT = 0x10000, RT = 0x20000 }
    [StructLayout(LayoutKind.Sequential)] struct XState { public uint packet; public ushort buttons; public byte lt, rt; public short lx, ly, rx, ry; } [StructLayout(LayoutKind.Sequential)] struct XVib { public ushort l, r; } [StructLayout(LayoutKind.Sequential)] struct P { public int x, y; } [StructLayout(LayoutKind.Sequential)] struct R { public int l, t, r, b; }
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint i, out XState s); [DllImport("xinput1_4.dll")] static extern uint XInputSetState(uint i, ref XVib v); [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y); [DllImport("user32.dll")] static extern bool GetCursorPos(out P p); [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, int d, IntPtr e); [DllImport("user32.dll")] static extern IntPtr GetActiveWindow(); [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w, out R r);

    public enum Mode { Walk, Drive, Menu, Table, Arcade } public static Mode mode;
    /// The player used the controller last: hints show its buttons.
    public static bool Active; public static bool Connected { get { return slot >= 0 || sony; } } static int slot = -1; static bool sony; static float scan; static B now, before; static Vector2 ls, rs; static float lt, rt; static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(), last = new HashSet<KeyCode>(); static float wheel, turnX, turnY; static bool run, crouch; static bool click, rclick; static float fx, fy, wheelAcc, stepT; static float vib; static bool broken;
    /// For the self-test: a controller that is not there.
    public static bool fake; public static B fakeB; public static Vector2 fakeL, fakeR; public static float fakeLT, fakeRT;
    public static bool Held(KeyCode k) { return held.Contains(k); } public static bool Down(KeyCode k) { return held.Contains(k) && !last.Contains(k); } public static bool Up(KeyCode k) { return !held.Contains(k) && last.Contains(k); } public static bool Any { get { return now != 0; } } public static bool AnyDown { get { return (now & ~before) != 0; } }
    public static float Axis(string a) { if (!Active) return 0; switch (a) { case "Horizontal": return mode == Mode.Walk || mode == Mode.Drive ? Curve(ls.x, mode == Mode.Drive ? 1.5f : 1.2f) : 0; case "Vertical": return mode == Mode.Drive ? rt - lt : mode == Mode.Walk ? Curve(ls.y, 1.2f) : 0; case "Mouse X": return turnX; case "Mouse Y": return turnY; case "Mouse ScrollWheel": return wheel; } return 0; }
    static float Curve(float v, float p) { return Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), p); } static Vector2 Dead(float x, float y) { var v = new Vector2(x, y); float m = v.magnitude; return m < .17f ? Vector2.zero : v / m * Mathf.Clamp01((m - .17f) / .8f); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { var g = new GameObject("Pad"); DontDestroyOnLoad(g); g.AddComponent<Pad>(); }
    static bool Hit(B b) { return (now & b) != 0; } static bool New(B b) { return (now & b) != 0 && (before & b) == 0; }

    void Read()
    {
        before = now; now = 0; ls = rs = Vector2.zero; lt = rt = 0; if (fake) { now = fakeB; ls = fakeL; rs = fakeR; lt = fakeLT; rt = fakeRT; } else if (!Application.isFocused || broken) return;
        else if (slot >= 0) { XState s; if (XInputGetState((uint)slot, out s) != 0) { slot = -1; scan = 0; return; } now = (B)s.buttons; ls = Dead(s.lx / 32767f, s.ly / 32767f); rs = Dead(s.rx / 32767f, s.ry / 32767f); lt = Mathf.InverseLerp(.08f, 1, s.lt / 255f); rt = Mathf.InverseLerp(.08f, 1, s.rt / 255f); }
        else if (sony) { var I = typeof(UnityEngine.Input); Func<string, float> A = n => UnityEngine.Input.GetAxisRaw(n); Func<int, bool> K = n => UnityEngine.Input.GetKey(KeyCode.JoystickButton0 + n); ls = Dead(A("Pad1"), -A("Pad2")); rs = Dead(A("Pad3"), -A("Pad6")); lt = K(6) ? Mathf.Max(.1f, (A("Pad4") + 1) / 2) : 0; rt = K(7) ? Mathf.Max(.1f, (A("Pad5") + 1) / 2) : 0; float dx = A("Pad7"), dy = A("Pad8"); now = (K(1) ? B.A : 0) | (K(2) ? B.B_ : 0) | (K(0) ? B.X : 0) | (K(3) ? B.Y : 0) | (K(4) ? B.LB : 0) | (K(5) ? B.RB : 0) | (K(8) ? B.Back : 0) | (K(9) ? B.Start : 0) | (K(10) ? B.L3 : 0) | (K(11) ? B.R3 : 0) | (dx < -.5f ? B.Left : 0) | (dx > .5f ? B.Right : 0) | (dy > .5f ? B.Up : 0) | (dy < -.5f ? B.Down : 0); }
        else if ((scan -= Time.unscaledDeltaTime) < 0) { scan = 2; try { XState s; for (uint i = 0; i < 4 && slot < 0; i++) if (XInputGetState(i, out s) == 0) slot = (int)i; } catch (Exception e) { broken = true; Debug.LogWarning("[pad] " + e.Message); } if (slot < 0) foreach (var n in UnityEngine.Input.GetJoystickNames()) if (n.Contains("Wireless Controller") || n.Contains("DualSense") || n.Contains("DUALSHOCK")) sony = true; return; }
        if (lt > .3f) now |= B.LT; if (rt > .3f) now |= B.RT;
    }
    static Mode Where()
    {
        var g = Game.I; if (!g || g.title || g.paused || Dev.Open) return Mode.Menu; if (g.panel is Cabinet || g.panel is Pinball || g.panel is Claw || g.panel is PraiaJogo) return Mode.Arcade; if (g.panel is Seat) return Mode.Table; if (g.panel != null || WorldMap.Point) return Mode.Menu; if (WorldMap.Over != null && !g.player.Driving) return Mode.Menu; return g.player && g.player.Driving ? Mode.Drive : Mode.Walk;
    }
    void Update()
    {
        Read(); last.Clear(); foreach (var k in held) last.Add(k); held.Clear(); wheel = turnX = turnY = 0; float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); bool any = now != 0 || ls != Vector2.zero || rs != Vector2.zero; if (any != Active || any) { if (any) Set(true); else if (Active && !fake && (UnityEngine.Input.anyKeyDown && !click && !rclick || Mathf.Abs(UnityEngine.Input.GetAxisRaw("Mouse X")) > 1.5f && mode != Mode.Menu)) Set(false); }
        var m = Where(); if (m != mode) { mode = m; run = crouch = false; Release(); if (Active && (m == Mode.Menu || m == Mode.Table) && !fake) Centre(); before = now; } Shake(dt); if (!Active) return; if (!any && !run && !crouch && !click) return; var p = Game.I ? Game.I.player : null; float look = Settings.PadSens * dt * 95;
        if (mode == Mode.Walk || mode == Mode.Drive) { turnX = Curve(rs.x, 1.7f) * look; turnY = Curve(rs.y, 1.7f) * look * .75f; if (New(B.Start)) Key(KeyCode.Escape); K(B.Back, KeyCode.Tab); }
        switch (mode)
        {
            case Mode.Walk:
                K(B.A, KeyCode.E); K(B.B_, KeyCode.G); K(B.X, KeyCode.Q); K(B.Y, KeyCode.Space); K(B.RT, KeyCode.Mouse0); K(B.LT, KeyCode.Mouse1); K(B.Up, KeyCode.F); K(B.Left, KeyCode.B); K(B.Right, KeyCode.J); K(B.Down, KeyCode.X); if (New(B.L3)) run = !run; if (ls.magnitude < .3f) run = false; if (run) Key(KeyCode.LeftShift); if (New(B.R3)) crouch = !crouch; if (crouch) Key(KeyCode.LeftControl);
                if (p && p.tool == Tool.Driver && p.targetSlot != null && !p.held) wheel = New(B.RB) ? .1f : New(B.LB) ? -.1f : 0; else if (p && (New(B.RB) || New(B.LB))) Key(NextTool(p.tool, New(B.RB) ? 1 : -1)); if (p && Hit(B.Left | B.Right) && p.held == null && p.prompt.Contains("[A] [D]")) { } break;
            case Mode.Drive:
                var c = p.car; bool on = c && c.motor && c.motor.running; K(B.RB, KeyCode.R); K(B.LB, KeyCode.F); K(B.B_, KeyCode.C); K(B.Y, KeyCode.E); K(B.R3, KeyCode.V); K(B.Up, KeyCode.L); K(B.Left, KeyCode.Z); K(B.Right, KeyCode.X); K(B.Down, KeyCode.Q); K(B.L3, c && c.Mod("nitro") ? KeyCode.LeftShift : KeyCode.H);
                if (c && c.Flipped) K(B.A, KeyCode.Backspace); else K(B.A, KeyCode.Space); if (on || off) { if (New(B.X)) { Key(KeyCode.I); off = true; } if (!Hit(B.X)) off = false; } else K(B.X, KeyCode.K); break;
            case Mode.Arcade: Dir(); K(B.A, KeyCode.Space); K(B.B_, KeyCode.E); K(B.X, KeyCode.LeftShift); K(B.Y, KeyCode.Return); K(B.LB, KeyCode.A); K(B.LB, KeyCode.LeftArrow); K(B.RB, KeyCode.D); K(B.RB, KeyCode.RightArrow); if (New(B.Start)) Key(KeyCode.Escape); break;
            case Mode.Table: Pointer(dt); if (Hit(B.Up)) Two(KeyCode.W, KeyCode.UpArrow); if (Hit(B.Down)) Two(KeyCode.S, KeyCode.DownArrow); if (Hit(B.Left)) Two(KeyCode.A, KeyCode.LeftArrow); if (Hit(B.Right)) Two(KeyCode.D, KeyCode.RightArrow); K(B.Y, KeyCode.Space); K(B.B_, KeyCode.E); K(B.LB, KeyCode.R); K(B.RB, KeyCode.H); K(B.Back, KeyCode.P); if (New(B.Start)) Key(KeyCode.Escape); break;
            case Mode.Menu: Pointer(dt); if (New(B.B_) || New(B.Start)) Key(KeyCode.Escape); if (New(B.Back)) Key(KeyCode.Tab); stepT -= dt; var d = new Vector2((Hit(B.Right) ? 1 : 0) - (Hit(B.Left) ? 1 : 0), (Hit(B.Down) ? 1 : 0) - (Hit(B.Up) ? 1 : 0)); if (d == Vector2.zero) stepT = 0; else if (stepT <= 0) { stepT = New(B.Up | B.Down | B.Left | B.Right) ? .32f : .13f; Jump(d); } break;
        }
    }
    /// Hands, torque wrench, screwdriver and, when bought, the scanner (the torch has its own button).
    static KeyCode NextTool(Tool t, int d) { int n = Scanner.Owned ? 4 : 3, i = t == Tool.Scan ? 3 : t == Tool.Light ? 0 : (int)t; i = (i + d + n) % n; return i == 3 ? KeyCode.Alpha5 : KeyCode.Alpha1 + i; }
    static bool off; static void Key(KeyCode k) { held.Add(k); } static void Two(KeyCode a, KeyCode b) { held.Add(a); held.Add(b); } static void K(B b, KeyCode k) { if (Hit(b)) held.Add(k); }
    static void Dir() { if (Hit(B.Up) || ls.y > .45f) Two(KeyCode.W, KeyCode.UpArrow); if (Hit(B.Down) || ls.y < -.45f) Two(KeyCode.S, KeyCode.DownArrow); if (Hit(B.Left) || ls.x < -.45f) Two(KeyCode.A, KeyCode.LeftArrow); if (Hit(B.Right) || ls.x > .45f) Two(KeyCode.D, KeyCode.RightArrow); }
    static void Set(bool on) { if (Active == on) return; Active = on; UI.ForgetPrompts(); if (!on) { run = crouch = false; Release(); } }

    // ---------- menus: the real pointer
    static float Ratio { get { R r; var w = GetActiveWindow(); return w != IntPtr.Zero && GetClientRect(w, out r) && Screen.width > 0 ? (r.r - r.l) / (float)Screen.width : 1; } }
    static void Move(Vector2 px) { if (fake) { FakeMoved += px; return; } P p; if (!GetCursorPos(out p)) return; fx += px.x * Ratio; fy += px.y * Ratio; int x = (int)fx, y = (int)fy; if (x == 0 && y == 0) return; fx -= x; fy -= y; SetCursorPos(p.x + x, p.y + y); } public static Vector2 FakeMoved;
    static void Centre() { var m = UnityEngine.Input.mousePosition; if (m.x < 4 || m.y < 4 || m.x > Screen.width - 4 || m.y > Screen.height - 4) Move(new Vector2(Screen.width / 2f - m.x, m.y - Screen.height / 2f)); }
    static void Pointer(float dt)
    {
        float s = Screen.height * 1.25f * (Hit(B.LT) ? .3f : 1); if (ls != Vector2.zero) Move(new Vector2(Curve(ls.x, 1.9f), -Curve(ls.y, 1.9f)) * s * dt); if (Mathf.Abs(rs.y) > .1f && !fake) { wheelAcc += rs.y * dt * 900; int w = (int)wheelAcc; if (w != 0) { wheelAcc -= w; mouse_event(0x0800, 0, 0, w, IntPtr.Zero); } }
        if (fake && Hit(B.A)) held.Add(KeyCode.Mouse0); if (Hit(B.A) != click) { click = Hit(B.A); if (!fake) mouse_event(click ? 2u : 4u, 0, 0, 0, IntPtr.Zero); } if (Hit(B.X) != rclick) { rclick = Hit(B.X); if (!fake) mouse_event(rclick ? 8u : 16u, 0, 0, 0, IntPtr.Zero); }
    }
    static void Release() { if (click) { click = false; if (!fake) mouse_event(4, 0, 0, 0, IntPtr.Zero); } if (rclick) { rclick = false; if (!fake) mouse_event(16, 0, 0, 0, IntPtr.Zero); } }
    /// Buttons drawn in the last frame, in screen pixels from the top left. UI adds them while a controller is used.
    static readonly List<Vector2> spots = new List<Vector2>(), fresh = new List<Vector2>(); static int frame; public static void Spot(Rect r) { if (Event.current.type != EventType.Repaint || !GUI.enabled) return; if (frame != Time.frameCount) { frame = Time.frameCount; spots.Clear(); spots.AddRange(fresh); fresh.Clear(); } if (r.width > 1500 || r.height > 700) return; var c = GUIUtility.GUIToScreenPoint(r.center); if (c.x > 0 && c.y > 0 && c.x < Screen.width && c.y < Screen.height) fresh.Add(c); }
    static void Jump(Vector2 d) { var m = UnityEngine.Input.mousePosition; var at = fake ? FakeMoved : new Vector2(m.x, Screen.height - m.y); float best = 1e9f; Vector2 to = at; foreach (var q in fresh.Count > spots.Count ? fresh : spots) { var v = q - at; float a = Vector2.Dot(v, d), b = Mathf.Abs(v.x * d.y - v.y * d.x); if (a < 6) continue; float c = a + b * 2.4f; if (b > a * 3) c += 2000; if (c < best) { best = c; to = q; } } if (best < 1e8f) { fx = fy = 0; Move(to - at); Sfx.Play("tick", .25f); } }

    // ---------- rumble: engine start, crashes, kerbs
    public static void Kick(float v) { if (Active) vib = Mathf.Max(vib, Mathf.Clamp01(v)); }
    static float sentV; void Shake(float dt) { vib = Mathf.MoveTowards(vib, 0, dt * 2.2f); if (slot < 0 || fake) return; float v = Settings.PadRumble && Active && Application.isFocused && !(Game.I && Game.I.paused) ? vib : 0; if (Mathf.Abs(v - sentV) < .02f && !(v == 0 && sentV != 0)) return; sentV = v; var x = new XVib { l = (ushort)(v * 52000), r = (ushort)(v * v * 40000) }; XInputSetState((uint)slot, ref x); }
    void OnDisable() { if (slot >= 0) { var x = new XVib(); XInputSetState((uint)slot, ref x); } } void OnApplicationFocus(bool f) { if (!f) Release(); }

    // ---------- names on the screen
    static readonly Dictionary<string, string> walk = new Dictionary<string, string> { { "E", "A" }, { "segure E", "segure A" }, { "G", "B" }, { "Q", "X" }, { "LMB", "RT" }, { "RMB", "LT" }, { "F", "↑" }, { "B", "←" }, { "J", "→" }, { "X", "↓" }, { "Tab", "Back" }, { "Espaço", "Y" }, { "Esc", "Start" }, { "1", "LB" }, { "2", "RB" }, { "3", "RB" }, { "A", "LS" }, { "D", "LS" } };
    static readonly Dictionary<string, string> drive = new Dictionary<string, string> { { "E", "Y" }, { "K", "X" }, { "I", "X" }, { "C", "B" }, { "R", "RB" }, { "F", "LB" }, { "L", "↑" }, { "Q", "↓" }, { "Z", "←" }, { "X", "→" }, { "H", "L3" }, { "V", "R3" }, { "Tab", "Back" }, { "Espaço", "A" }, { "Backspace", "A" }, { "Esc", "Start" }, { "Shift", "L3" } };
    static readonly Dictionary<string, string> table = new Dictionary<string, string> { { "E", "B" }, { "Espaço", "Y" }, { "R", "LB" }, { "H", "RB" }, { "P", "Back" }, { "A", "←" }, { "D", "→" }, { "W", "↑" }, { "S", "↓" }, { "clique", "A" }, { "Botão direito", "X" }, { "Esc", "Start" } };
    /// What a key is called right now: the key itself, or the controller button that presses it.
    public static string Cap(string k) { if (!Active) return k; string v; var d = mode == Mode.Drive ? drive : mode == Mode.Walk ? walk : mode == Mode.Table || mode == Mode.Arcade ? table : null; return d != null && d.TryGetValue(k, out v) ? v : k; }
    public static Color? Tint(string t) { if (!Active) return null; switch (t) { case "A": return Kit.Hex("5fbf4f"); case "B": return Kit.Hex("d8483c"); case "X": return Kit.Hex("3f7fd6"); case "Y": return Kit.Hex("e0b02c"); } return null; }

    // ---------- letters without a keyboard
    static readonly string Abc = "1234567890qwertyuiopasdfghjklçzxcvbnm-_ "; static bool caps = true; public static bool KeysShown { get { return Active && UI.Typing; } } public static readonly Rect KeysR = new Rect(560, 700, 800, 340);
    public static void Keyboard()
    {
        if (!KeysShown) return; UI.Panel(KeysR); for (int i = 0; i < Abc.Length; i++) { var r = new Rect(KeysR.x + 20 + i % 10 * 76, KeysR.y + 18 + i / 10 * 60, 72, 56); string c = Abc[i] == ' ' ? "␣" : (caps ? char.ToUpper(Abc[i]) : Abc[i]).ToString(); if (UI.Button(r, c == "␣" ? "esp" : c, false, true, null, 24)) { TextBox.test += Abc[i] == ' ' ? " " : c; caps = false; } }
        if (UI.Button(new Rect(KeysR.x + 20, KeysR.yMax - 78, 240, 58), "Maiúsculas", caps, true, null, 22)) caps = !caps; if (UI.Button(new Rect(KeysR.x + 272, KeysR.yMax - 78, 240, 58), "Apagar", false, true, "backspace", 22)) TextBox.test += "\b"; if (UI.Button(new Rect(KeysR.x + 524, KeysR.yMax - 78, 252, 58), "Pronto", true, true, "check", 22)) { TextBox.Blur(); caps = true; }
    }
    public static readonly string[] Help = { "LS|Andar  /  virar o volante", "RS|Olhar em volta", "A|Usar, segurar  ·  no carro: freio de mão rápido", "B|Soltar o que está na mão  ·  no carro: freio de mão", "X|Abrir caixa  ·  no carro: partida (segure) e desligar", "Y|Pular  ·  no carro: sair", "RT|Encaixar e apertar  ·  no carro: acelerar", "LT|Zoom, afrouxar, jogar  ·  no carro: frear e dar ré", "LB|Ferramenta anterior  ·  no carro: marcha para baixo", "RB|Próxima ferramenta  ·  no carro: marcha para cima", "L3|Correr  ·  no carro: buzina ou nitro", "R3|Agachar  ·  no carro: trocar a câmera", "↑|Lanterna  ·  no carro: luzes", "↓|Achar peças  ·  no carro: farol alto", "←|Manual  ·  no carro: seta", "→|Caderno  ·  no carro: seta", "Back|Mapa", "Start|Pausa", "A|Nos menus: clicar (LS move, cruz pula entre botões)", "B|Nos menus: voltar" };
}
