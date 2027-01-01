using System;
using System.Collections.Generic;
using UnityEngine;

/// A full-screen or windowed UI. Drawn in a virtual 1920x1080 space.
public interface IPanel { void Draw(); void OnClose(); }
/// Optional: a panel that wants to handle Esc itself (return true = handled, stay open).
public interface IEscape { bool OnEscape(); }

/// Fixed positions in the world (metres). Main street runs along X at z=0.
public static class Layout
{
    public const float RoadHalf = 4.5f, SidewalkOuter = 7.5f;
    public const float LoopX = 150, LoopZ = 140;               // road loop: z=0 street, z=140 avenue, x=+-150 links
    public static readonly Vector3 Workshop = new Vector3(0, 0, 8);   // front-centre of the workshop, building extends to +Z, x -9..9, z 8..22
    public static readonly Vector3 House = new Vector3(-30, 0, 9);    // front-centre of the house, x -36..-24, z 9..20
    public static readonly Vector3 Casino = new Vector3(48, 0, -8);   // front-centre of casino, building extends to -Z, x 34..62, z -8..-30
    public static readonly Vector3 GasStation = new Vector3(100, 0, -8); // forecourt to -Z, x 86..114
    public static readonly Vector3 Bakery = new Vector3(-62, 0, 8);   // x -68..-56, extends +Z
    public static readonly Vector3 Boteco = new Vector3(-34, 0, -8);  // extends -Z, x -40..-28
    public static readonly Vector3 Delivery = new Vector3(6.6f, 0, 6.2f);
    public static readonly Vector3 Arcade = new Vector3(20, 0, 8);    // "Fliperama Akihabara do Bairro": front-centre, building extends to +Z, x 13..27, z 8..20
    public static readonly Vector3 TrackGate = new Vector3(200, 0, 70);   // Autodromo: access road leaves the east link road (x=150, z=70) and goes +X through this gate
    public static readonly Rect Track = new Rect(205, -70, 330, 270);     // flat land for the race track: x 205..535, z -70..200
    public static readonly Vector3 Junkyard = new Vector3(40, 0, 132); // on the back avenue, extends to -Z
}

/// Global game state, clock, money, panels and messages.
public class Game : MonoBehaviour
{
    public static Game I;
    public float money = 3200; public int day = 1; public float hour = 8f;     // 0..24
    float ateAt; public float hunger = 10, fatigue = 5, dirt = 0;                          // 0 good .. 100 bad
    float rep_; /// Fame 0..100. The more one has, the slower it grows: the first good jobs make a name, the last points take real work.
    public float rep { get { return rep_; } set { rep_ = Mathf.Clamp(value > rep_ && Boot.Ready && !Raw ? rep_ + (value - rep_) * Mathf.Lerp(1, .32f, rep_ / 100) : value, 0, 100); } } public static bool Raw; /* set while a save is loaded */                                                    // reputation 0..100
    public int jobsDone;
    public Player player; public IPanel panel;
    public readonly List<string> ledger = new List<string>();
    public HashSet<string> collected = new HashSet<string>();                 // figurines etc.
    public float minutesPerSecond = 0.8f; public bool paused, title = true;
    public float ToastBottom; struct Toast { public string t; public float until, born; public Color c; }
    readonly List<Toast> toasts = new List<Toast>();
    public event Action OnNewDay;
    public string subtitle; float subtitleUntil; public string speaker; public Texture speakerFace;
    public float fade;

    public static float TestSpeed = 1; void Awake() { I = this; }
    public bool Busy { get { return panel != null || paused || title; } }

    public static string Brl(float v) { return "R$ " + v.ToString("N2", new System.Globalization.CultureInfo("pt-BR")); }
    public bool Pay(float v, string why) { if (Creative.On) return true; if (money < v) { Say("Sem dinheiro... faltam " + Brl(v - money) + ".", Kit.Hex("ff8080")); Sfx.Play("error"); return false; } money -= v; Log(-v, why); Quem.Paid(v, why); return true; }
    public void Earn(float v, string why) { money += v; Log(v, why); Quem.Earned(v, why); Sfx.Play("cash"); }
    public void Log(float v, string why) { ledger.Insert(0, "Dia " + day + "  " + (v < 0 ? "-" : "+") + Brl(Mathf.Abs(v)) + "   " + why); if (ledger.Count > 60) ledger.RemoveAt(60); }

    /// Small message top-left.
    public void Say(string t, Color? c = null) { toasts.RemoveAll(x => x.t == t); toasts.Add(new Toast { born = Time.unscaledTime, t = t, until = Time.unscaledTime + 3.5f + t.Length * .05f, c = c ?? Color.white }); if (toasts.Count > 4) toasts.RemoveAt(0); }
    /// Character speech at the bottom of the screen.
    public void Speak(string who, string line, Texture face = null) { speaker = who; subtitle = line; speakerFace = Quem.Face(who, line) ?? face; subtitleUntil = Time.unscaledTime + 3 + line.Length * .055f; Sfx.Play("talk"); }

    public void Open(IPanel p) { if (panel != null) panel.OnClose(); panel = p; Sfx.Play("click"); }
    public void Close() { if (panel != null) { var p = panel; panel = null; p.OnClose(); Sfx.Play("click"); } }

    void Update()
    {
        useGUILayout = panel != null || paused || title || Dev.Open; /* while playing nothing on the screen can be clicked: skip the second pass over the interface */ Dev.Tick(); if (!Boot.Ready && !title) return; if (!title && SaveGame.P != null) SaveGame.P.played += Time.unscaledDeltaTime;
        if (!paused && !title)
        {
            hour += Time.deltaTime * minutesPerSecond / 60f;
            if (hunger < ateAt - 6) Voice.React("hana", "eat"); ateAt = hunger = Mathf.Min(100, hunger + Time.deltaTime * .0125f * Dif.Now.hunger * Quem.Now.hunger); fatigue = Mathf.Min(100, fatigue + Time.deltaTime * .03f * Quem.Now.sleep);
            if (hour >= 24) { hour -= 24; NextDay(); }
        }
        if (Input.GetKeyDown(KeyCode.Escape) && !title && !Binds.Busy) { if (WorldMap.Over != null && !paused) WorldMap.Over = null; else if (panel != null) { var ep = panel as IEscape; if (ep == null || !ep.OnEscape()) Close(); } else if (paused) { if (!Menu.EscBack()) paused = false; } else { Menu.ResetPause(); paused = true; } }
        bool free = Busy || WorldMap.Over != null || WorldMap.Point; Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free;
        Time.timeScale = paused ? 0 : TestSpeed; AudioListener.pause = paused; /* engines, rain and voices used to hang on their last note */
        if (fade > 0) fade = Mathf.Max(0, fade - Time.unscaledDeltaTime * .8f);
    }
    void NextDay() { day++; if (OnNewDay != null) OnNewDay(); Say("Dia " + day + " — bom dia!", Kit.Hex("ffe08a")); }
    public void Sleep(string how = null)
    {
        int was = day;
        float target = 7; if (hour < target && hour > 3) hour = target; else { if (hour >= target) { hour = target; NextDay(); } else hour = target; }
        fatigue = 0; hunger = Mathf.Min(100, hunger + 12); fade = 1; SaveGame.SaveTo(0); Resources.UnloadUnusedAssets(); Say(how != null ? "Jogo salvo." : "Dormiu bem! Jogo salvo.", Kit.Hex("a8ffb0")); if (!Settings.Testing || DayTest) Open(new DayPanel(was, how ?? "Você dormiu bem. O jogo foi salvo."));
    }

    public static bool DayTest;
    void OnGUI()
    {
        UI.Begin(); GUI.depth = 0; if (fade > 0 && !title) UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(0, 0, 0, fade));
        if (title) { if (Boot.Ready) { Menu.Title(); Pad.Keyboard(); } return; }
        if (player) Hud.Draw(this);
        float y = 28;
        for (int i = 0; i < toasts.Count; i++)
        {
            var to = toasts[i]; if (Time.unscaledTime > to.until) { toasts.RemoveAt(i--); continue; } float w = Mathf.Min(UI.Width(to.t, UI.Label), 760), h = UI.Height(to.t, UI.Label, w + 2), k = Mathf.Clamp01((Time.unscaledTime - to.born) * 5) * Mathf.Clamp01((to.until - Time.unscaledTime) * 3); k = 1 - (1 - k) * (1 - k); GUI.color = new Color(1, 1, 1, k); var tr = new Rect(24 - (1 - k) * 70, y, w + 66, h + 18); UI.Soft(tr); if (Look.Kawaii) UI.Img(new Rect(tr.x + 14, tr.center.y - 11, 22, 22), to.c == Color.white ? "heart" : "star", to.c == Color.white ? UI.Pink : to.c); else { UI.Rect(new Rect(tr.x + 1, tr.y + 5, 4, tr.height - 10), to.c == Color.white ? UI.Pink : to.c); UI.Icon(new Rect(tr.x + 12, tr.center.y - 13, 26, 26), "settings", to.c == Color.white ? UI.Muted : to.c, 22); } UI.L(new Rect(tr.x + 46, y + 8, w + 4, h), to.t, UI.Label); GUI.color = Color.white; y += (h + 28) * k;
        }
        ToastBottom = y;
        if (Time.unscaledTime < subtitleUntil && panel == null && Settings.Subtitles)
        {
            float sw = Mathf.Min(900, UI.Width(subtitle, UI.Label) + 10), sh = UI.Height(subtitle, UI.Label, sw); var r = new Rect(960 - (sw + 240) / 2, 962 - sh - 60, sw + 240, sh + 66); UI.Panel(r); if (speakerFace) UI.Img(new Rect(r.x - 10, r.yMax - 188, 190, 190), speakerFace);
            float x = r.x + 190; UI.Chip(new Rect(x - 6, r.y - 18, UI.Width(speaker, UI.Bold) + 36, 38), UI.Pink, 16); UI.T(new Rect(x + 12, r.y - 19, 400, 38), speaker, UI.Bold, 22, TextAnchor.MiddleLeft, Color.white); UI.L(new Rect(x, r.y + 30, sw, sh), subtitle, UI.Label);
        }
        if (panel != null) panel.Draw();
        if (paused) Menu.Pause(); Dev.Draw(); Pad.Keyboard();
    }
}

public abstract class Interactable : MonoBehaviour
{
    /// Text under the crosshair, e.g. "[E] Open door". Null/empty = not usable now.
    public abstract string Prompt(Player p);
    public abstract void Use(Player p);
    public virtual void Hold(Player p, float dt) { }
    public virtual float Range { get { return 2.6f; } }
}
/// Quick lambda interactable. Needs a collider on the object (or a child).
public class Simple : Interactable
{
    public Func<string> prompt; public Action<Player> use; public float range = 2.6f;
    public override string Prompt(Player p) { return prompt(); }
    public override void Use(Player p) { use(p); }
    public override float Range { get { return range; } }
    public static Simple On(GameObject g, Func<string> prompt, Action<Player> use, float range = 2.6f)
    { if (!g.GetComponentInChildren<Collider>()) { var b = g.AddComponent<BoxCollider>(); var lb = Kit.LocalBounds(g); b.center = lb.center; b.size = lb.size; } var s = g.AddComponent<Simple>(); s.prompt = prompt; s.use = use; s.range = range; return s; }
}
