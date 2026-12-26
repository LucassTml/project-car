using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// One step of a conversation: a spoken line, a command, or a set of answers.
public class Line { public string who, emo, text, cmd, need; public bool voiced; public List<Choice> choices; }
public class Choice { public string text, need, cmd; public readonly List<Line> then = new List<Line>(); }
public class Convo { public string id, npc, need = ""; public readonly List<Line> lines = new List<Line>(); public bool auto = true; }

/// Conversations live in Resources/Voice/_talk/*.txt.  Format:
///   @akemi_03 [h>=1, day>2]      start of a conversation and when it is available ("!" after the id = only started by quests)
///   happy*: text                 the npc says it with that emotion; * = has a recorded voice
///   hana: text   nar: text       Hana answers by herself / narration
///   kenji.angry: text            somebody else speaks
///   ? answer {+1, set:flag}      an answer (?? = nested answers), followed by what happens;   - ends the group (-- the nested one)
///   = pay:50, set:x              commands     [cond] at the end of a line = only then
///   %hi happy*: text             pool of greetings (hi, bye, idle, gift3, gift2, gift1)
public static class Talk
{
    public static readonly Dictionary<string, Convo> All = new Dictionary<string, Convo>(); public static readonly Dictionary<string, List<Convo>> Of = new Dictionary<string, List<Convo>>();
    static readonly Dictionary<string, List<Line>> pools = new Dictionary<string, List<Line>>(); static bool loaded; public static readonly List<string> Problems = new List<string>();

    public static void Load()
    {
        if (loaded) return; loaded = true; foreach (var t in Resources.LoadAll<TextAsset>("Voice/_talk")) Parse(t.text, t.name);
    }
    public static Convo Get(string id) { Load(); Convo c; return All.TryGetValue(id, out c) ? c : null; }
    public static Line Pool(string npc, string kind) { Load(); List<Line> l; if (!pools.TryGetValue(npc + "/" + kind, out l)) return null; var ok = l.Where(x => Story.Ok(x.need, npc)).ToList(); return ok.Count == 0 ? null : ok[UnityEngine.Random.Range(0, ok.Count)]; }

    class Frame { public List<Line> list; public Line group; }
    public static Convo Parse(string src, string file, bool register = true)
    {
        Convo c = null; string npc = file; var st = new List<Frame>(); int ln = 0;
        foreach (var raw in src.Split('\n'))
        {
            ln++; var s = raw.Trim().TrimStart('\ufeff'); if (s == "" || s[0] == '#') continue;
            if (s[0] == '@')
            {
                string need = Tail(ref s, '[', ']'); var id = s.Substring(1).Trim(); bool auto = !id.EndsWith("!"); id = id.TrimEnd('!').Trim(); npc = id.Contains("_") ? id.Substring(0, id.IndexOf('_')) : file; c = new Convo { id = id, npc = npc, need = need, auto = auto };
                if (register) { if (All.ContainsKey(id)) Problems.Add("duplicate " + id); All[id] = c; List<Convo> l; if (!Of.TryGetValue(npc, out l)) Of[npc] = l = new List<Convo>(); l.Add(c); }
                st.Clear(); st.Add(new Frame { list = c.lines }); continue;
            }
            if (s[0] == '%')
            {
                int sp = s.IndexOf(' '); string who = Cast.All.ContainsKey(file) ? file : npc, k = who + "/" + s.Substring(1, sp - 1); /* files with several people: the pool belongs to the person above */ List<Line> l; if (!pools.TryGetValue(k, out l)) pools[k] = l = new List<Line>(); l.Add(Say(s.Substring(sp + 1).Trim(), who, file + " line " + ln)); continue;
            }
            if (c == null) { Problems.Add(file + ":" + ln + " text outside a conversation"); continue; }
            if (s[0] == '?')
            {
                int d = 0; while (d < s.Length && s[d] == '?') d++; while (st.Count > d) st.RemoveAt(st.Count - 1); var top = st[st.Count - 1]; if (top.group == null) { top.group = new Line { choices = new List<Choice>() }; top.list.Add(top.group); }
                string need = Tail(ref s, '[', ']'), cmd = Tail(ref s, '{', '}'); var ch = new Choice { text = s.Substring(d).Trim(), cmd = cmd, need = need }; top.group.choices.Add(ch); st.Add(new Frame { list = ch.then }); continue;
            }
            if (s[0] == '-') { int d = 0; while (d < s.Length && s[d] == '-') d++; while (st.Count > d) st.RemoveAt(st.Count - 1); st[st.Count - 1].group = null; continue; }
            if (s[0] == '=') { string need = Tail(ref s, '[', ']'); st[st.Count - 1].list.Add(new Line { cmd = s.Substring(1).Trim(), need = need }); continue; }
            st[st.Count - 1].list.Add(Say(s, npc, file + " line " + ln));
        }
        return c;
    }
    static string Tail(ref string s, char a, char b) { if (s.Length == 0 || s[s.Length - 1] != b) return ""; int i = s.LastIndexOf(a); if (i < 0) return ""; var r = s.Substring(i + 1, s.Length - i - 2); s = s.Substring(0, i).Trim(); return r.Trim(); }
    static Line Say(string s, string npc, string where)
    {
        string need = Tail(ref s, '[', ']'); int k = s.IndexOf(':'); if (k < 0 || k > 24) { Problems.Add(where + ": no speaker"); return new Line { who = npc, emo = "n", text = s, need = need }; }
        string h = s.Substring(0, k).Trim(), who = npc, emo = h; bool v = h.EndsWith("*"); h = h.TrimEnd('*'); emo = h; if (h == "hana" || h == "nar") { who = h; emo = "n"; } else if (h.Contains(".")) { who = h.Substring(0, h.IndexOf('.')); emo = h.Substring(h.IndexOf('.') + 1); }
        return new Line { who = who, emo = emo, text = s.Substring(k + 1).Trim(), voiced = v, need = need };
    }
}

/// Runs a conversation: camera on the person, portrait card, typewriter text, answers with 1-4 or the mouse.
public class TalkPanel : IPanel
{
    public static TalkPanel Cur; readonly Convo c; public readonly Npc npc; readonly Girl body; readonly Stack<KeyValuePair<List<Line>, int>> stack = new Stack<KeyValuePair<List<Line>, int>>(); public Line line; public List<Choice> opts; readonly string main; public bool phone; Action done; bool committed, ended;
    float shown, cps = 48, t0; string text = ""; string heartNote; float heartT; public float opened;
    TalkPanel(Convo co, string who, Npc n, Girl g, Action onDone) { c = co; main = who; npc = n; body = g; done = onDone; opened = Time.unscaledTime; stack.Push(new KeyValuePair<List<Line>, int>(co.lines, 0)); }

    /// Start a conversation with somebody in the world (npc or a customer's body) or, when both are null, on the phone.
    public static void Start(Convo c, string who, Npc n = null, Girl g = null, Action done = null)
    {
        if (c == null) return; if (g == null && n) g = n.girl; var p = new TalkPanel(c, who, n, g, done) { phone = g == null }; Cur = null; Game.I.Open(p); Cur = p; Hud.Hide = true; if (g) StoryMind.I.LookAt(g); p.Next();
    }
    public static void Start(string id, Npc n = null, Girl g = null, Action done = null) { var c = Talk.Get(id); if (c == null) { Debug.LogWarning("no conversation " + id); return; } Start(c, c.npc, n, g, done); }
    void Commit() { if (committed) return; committed = true; Story.Seen(c.id); }
    void Run(string cmd) { if (string.IsNullOrEmpty(cmd)) return; Commit(); var note = Story.Run(cmd, main); if (note != 0) { heartNote = note > 0 ? "+" + note + " ♥" : note + " ♥"; heartT = Time.unscaledTime; Sfx.Play(note > 0 ? "coin" : "error", .6f); } }
    public void Next()
    {
        opts = null; int guard = 0;
        while (guard++ < 500)
        {
            if (stack.Count == 0) { Finish(); return; }
            var f = stack.Pop(); if (f.Value >= f.Key.Count) continue; var l = f.Key[f.Value]; stack.Push(new KeyValuePair<List<Line>, int>(f.Key, f.Value + 1)); if (!Story.Ok(l.need, main)) continue;
            if (l.cmd != null) { Run(l.cmd); if (Game.I.panel != this) return; continue; }
            if (l.choices != null) { opts = l.choices.Where(x => Story.Ok(x.need, main)).ToList(); if (opts.Count == 0) { opts = null; continue; } return; }
            Show(l); return;
        }
    }
    void Show(Line l)
    {
        line = l; text = Story.Fill(l.text); shown = 0; t0 = Time.unscaledTime; cps = 48; var g = l.who == main ? body : Npc.Body(l.who); if (l.who != "nar" && l.who != "hana" && g) { g.Emote(Cast.Expr(l.emo), 6); }
        float len = Voice.Say(l.who, l, g); if (len > .5f) cps = Mathf.Max(18, text.Length / len); 
    }
    public void Pick(int i) { if (opts == null || i < 0 || i >= opts.Count || shown < text.Length) return; var o = opts[i]; opts = null; Commit(); Sfx.Play("click"); Run(o.cmd); if (Game.I.panel != this) return; stack.Push(new KeyValuePair<List<Line>, int>(o.then, 0)); Next(); }
    public void Advance() { if (shown < text.Length) { shown = text.Length; return; } if (opts != null) return; if (Peek()) { Next(); return; } Next(); }
    bool Peek() { return true; }
    void Finish() { if (ended) return; ended = true; Commit(); if (Game.I.panel == this) Game.I.Close(); var d = done; done = null; if (d != null) d(); }
    public void OnClose() { if (Cur == this) Cur = null; Hud.Hide = false; Voice.Stop(); StoryMind.I.LookAt(null); }

    public void Tick()
    {
        if (shown < text.Length) shown += Time.unscaledDeltaTime * cps; else if (opts == null && stack.Count > 0) { var f = stack.Peek(); if (f.Value < f.Key.Count && f.Key[f.Value].choices != null) Next(); }
        if (Time.unscaledTime - opened < .15f) return; for (int i = 0; i < 4; i++) if (In.GetKeyDown(KeyCode.Alpha1 + i) || In.GetKeyDown(KeyCode.Keypad1 + i)) { Pick(i); return; }
        if (In.GetKeyDown(KeyCode.E) || In.GetKeyDown(KeyCode.Space) || In.GetKeyDown(KeyCode.Return)) Advance();
    }
    static GUIStyle txt, num, nm;
    public void Draw()
    {
        if (line == null) return; if (txt == null) { txt = new GUIStyle(UI.Label) { fontSize = 29 }; nm = new GUIStyle(UI.H3) { alignment = TextAnchor.MiddleCenter, fontSize = 28 }; num = new GUIStyle(UI.Center) { fontSize = 24, fontStyle = FontStyle.Bold }; }
        float a = Mathf.Clamp01((Time.unscaledTime - opened) * 5), dy = (1 - a) * 60; string who = line.who == "nar" ? main : line.who; var ci = Cast.Get(who); var col = ci.color;
        Skin.Fade(new Rect(-700, 660 + dy, 3320, 420), new Color(.05f, .02f, .07f, .85f));
        // portrait card
        var card = new Rect(236, 640 + dy, 330, 390); Skin.Box(card, col, 22); Skin.Box(new Rect(card.x + 6, card.y + 6, card.width - 12, card.height - 12), Color.Lerp(col, Color.white, .55f), 18); var face = Cast.Face(who, line.emo); if (face) { float k = Mathf.Sin(Time.unscaledTime * 1.6f) * 3; GUI.BeginGroup(new Rect(card.x + 6, card.y + 6, card.width - 12, card.height - 12)); GUI.DrawTexture(new Rect(-24, 6 + k, 366, 384), face, ScaleMode.ScaleAndCrop); GUI.EndGroup(); }
        // text
        var r = new Rect(590, 800 + dy, 1100, 230); Skin.Box(r, new Color(.10f, .065f, .14f, .96f), 24); Skin.Box(new Rect(r.x + 24, r.y - 22, 260, 44), col, 24); UI.Text(new Rect(r.x + 24, r.y - 24, 260, 44), ci.name, nm, Kit.Hex("20122a")); if (who != "hana") Hearts(new Rect(r.x + 300, r.y + 8, 200, 24), Story.HeartLevel(who)); if (phone) GUI.Label(new Rect(r.xMax - 210, r.y + 8, 190, 30), "ao telefone", UI.Tiny);
        int n = Mathf.Clamp((int)shown, 0, text.Length); GUI.Label(new Rect(r.x + 34, r.y + 40, r.width - 68, 170), n >= text.Length ? text : text.Substring(0, n) + "<color=#00000000>" + text.Substring(n) + "</color>", txt);
        if (n >= text.Length && opts == null) UI.Text(new Rect(r.xMax - 150, r.yMax - 42 + Mathf.Sin(Time.unscaledTime * 5) * 3, 130, 34), "[E]  ▼", UI.Small, col);
        if (heartNote != null && Time.unscaledTime - heartT < 1.8f) { float u = Time.unscaledTime - heartT; UI.Shadow(new Rect(card.x + 90, card.y - 40 - u * 40, 200, 50), heartNote, UI.H2, heartNote[0] == '+' ? UI.Pink : Kit.Hex("8a9ac0")); }
        if (opts != null && n >= text.Length) { float y = r.y - 50 - opts.Count * 68; for (int i = 0; i < opts.Count; i++) { var q = new Rect(1030, y + i * 68, 660, 60); bool hot = q.Contains(Event.current.mousePosition); Skin.Box(q, hot ? Kit.Hex("ff7fb5") : new Color(.16f, .10f, .22f, .97f), 20); Skin.Box(new Rect(q.x + 10, q.y + 10, 40, 40), hot ? Color.white : col, 20); UI.Text(new Rect(q.x + 10, q.y + 10, 40, 40), (i + 1).ToString(), num, Kit.Hex("20122a")); UI.Text(new Rect(q.x + 64, q.y, q.width - 76, 60), Story.Fill(opts[i].text), Skin.Opt, hot ? Kit.Hex("20122a") : UI.Cream); if (GUI.Button(q, GUIContent.none, GUIStyle.none)) { Pick(i); return; } } }
        else if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && Time.unscaledTime - opened > .3f) { Event.current.Use(); Advance(); }
    }
    public static void Hearts(Rect r, int level) { for (int i = 0; i < 5; i++) UI.Text(new Rect(r.x + i * 30, r.y - 6, 34, 36), "♥", UI.H3, i < level ? UI.Pink : new Color(1, 1, 1, .18f)); }
}

/// Rounded boxes and soft gradients for the story screens.
public static class Skin
{
    static readonly Dictionary<int, GUIStyle> st = new Dictionary<int, GUIStyle>(); static Texture2D grad; static GUIStyle opt;
    public static GUIStyle Opt { get { if (opt == null) opt = new GUIStyle(UI.Label) { alignment = TextAnchor.MiddleLeft, fontSize = 23 }; return opt; } }
    public static void Box(Rect r, Color c, int rad = 16)
    {
        rad = Mathf.Min(rad, 5); // the v4 look: precise corners everywhere
        GUIStyle s; if (!st.TryGetValue(rad, out s) || !s.normal.background) { int n = rad * 2 + 4; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(0, Mathf.Max(rad - x - .5f, x + .5f - (n - rad))), dy = Mathf.Max(0, Mathf.Max(rad - y - .5f, y + .5f - (n - rad))); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy)))); } t.Apply(); s = new GUIStyle { border = new RectOffset(rad, rad, rad, rad) }; s.normal.background = t; st[rad] = s; }
        if (Event.current.type != EventType.Repaint) return; var o = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * o.a); s.Draw(r, false, false, false, false); GUI.color = o;
    }
    public static void Fade(Rect r, Color c)
    {
        if (!grad) { grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 64; y++) grad.SetPixel(0, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, y / 63f))); grad.Apply(); }
        var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, grad); GUI.color = o;
    }
}
