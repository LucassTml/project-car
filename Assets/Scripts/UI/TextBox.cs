using System.Runtime.CompilerServices;
using UnityEngine;

/// The game's own text box. Unity's TextField ties the keyboard to a number that depends on what else is on the screen, so a list that changes while you type could take the focus away.
/// Here the box is known by the place in the code that draws it: it keeps the keyboard until the player clicks somewhere else, closes the screen or opens another box.
public static class TextBox
{
    static string focus; static int caret, mark, drawn, polled; static float blinkT, rep, scroll; static bool drag; static readonly GUIContent gc = new GUIContent();
    /// Letters typed by the self-test.
    public static string test = "";
    public static bool Active { get { return focus != null && Time.frameCount - drawn < 4; } }
    public static void Focus(string key) { focus = key; caret = mark = 999; drawn = Time.frameCount; blinkT = Time.unscaledTime; } public static void Blur() { focus = null; }
    public static string Key(string file, int line, int max) { return file + ":" + line + "#" + max; }

    public static string Do(string key, Rect r, string v, int max, GUIStyle st, bool secret)
    {
        v = v ?? ""; var e = Event.current; if (focus == key && Time.frameCount - drawn > 6) focus = null; bool on = focus == key; if (on) drawn = Time.frameCount; caret = on ? Mathf.Clamp(caret, 0, v.Length) : caret; mark = on ? Mathf.Clamp(mark, 0, v.Length) : mark;
        bool rich = st.richText; var clip = st.clipping; var off = st.contentOffset; st.richText = false; st.clipping = TextClipping.Clip; gc.text = secret ? new string('●', v.Length) : v; float sc = on ? scroll : 0;
        if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled && r.Contains(e.mousePosition))
        {
            if (!on) { focus = key; on = true; scroll = sc = 0; drawn = Time.frameCount; } caret = st.GetCursorStringIndex(r, gc, e.mousePosition + new Vector2(sc, 0)); if (!Shift) mark = caret; if (e.clickCount >= 2) { mark = 0; caret = v.Length; } drag = e.clickCount < 2; blinkT = Time.unscaledTime; GUIUtility.keyboardControl = 0; e.Use();
        }
        else if (on && drag && e.type == EventType.MouseDrag) { caret = st.GetCursorStringIndex(r, gc, e.mousePosition + new Vector2(sc, 0)); e.Use(); }
        if (e.type == EventType.Repaint)
        {
            if (on && !Input.GetMouseButton(0)) drag = false; if (on && Input.GetMouseButtonDown(0) && !drag && !r.Contains(e.mousePosition) && !Pad.KeysShown) { focus = null; on = false; }
            if (on && GUI.enabled && polled != Time.frameCount) { polled = Time.frameCount; v = Type(v, max); gc.text = secret ? new string('●', v.Length) : v; }
            if (on)
            {
                float cx = st.GetCursorPixelPosition(r, gc, caret).x, L = r.x + st.padding.left, R = r.xMax - st.padding.right - 3; if (cx - scroll > R) scroll = cx - R; if (cx - scroll < L) scroll = cx - L; if (v.Length == 0) scroll = 0; scroll = Mathf.Max(0, scroll); sc = scroll;
                float h = Mathf.Min(r.height - 10, st.fontSize * 1.5f), y = r.center.y - h / 2; if (caret != mark) { float a = st.GetCursorPixelPosition(r, gc, Mathf.Min(caret, mark)).x - sc, b = st.GetCursorPixelPosition(r, gc, Mathf.Max(caret, mark)).x - sc; a = Mathf.Max(a, r.x + 4); b = Mathf.Min(b, r.xMax - 4); UI.Rect(new Rect(a, y, b - a, h), new Color(1, .43f, .66f, .4f)); }
                st.contentOffset = new Vector2(-sc, 0); st.Draw(r, gc, false, false, false, false); if (Mathf.Repeat(Time.unscaledTime - blinkT, 1.06f) < .6f) UI.Rect(new Rect(cx - sc, y, 2.5f, h), UI.Pink);
            }
            else st.Draw(r, gc, false, false, false, false);
        }
        st.richText = rich; st.clipping = clip; st.contentOffset = off; return v;
    }
    static bool Shift { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }
    static bool Rep(KeyCode k) { if (Input.GetKeyDown(k)) { rep = Time.unscaledTime + .42f; return true; } if (Input.GetKey(k) && Time.unscaledTime > rep) { rep = Time.unscaledTime + .035f; return true; } return false; }
    static string Cut(string v) { if (caret == mark) return v; int a = Mathf.Min(caret, mark), b = Mathf.Max(caret, mark); caret = mark = a; return v.Remove(a, b - a); }
    static string Put(string v, string s, int max) { v = Cut(v); s = s.Replace("\r", "").Replace("\n", " "); if (v.Length + s.Length > max) s = s.Substring(0, Mathf.Max(0, max - v.Length)); v = v.Insert(caret, s); caret += s.Length; mark = caret; return v; }
    static string Type(string v, int max)
    {
        string o = v; int c0 = caret; string s = Input.inputString + test; test = "";
        bool ctrl = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && !Input.GetKey(KeyCode.RightAlt) && !Input.GetKey(KeyCode.AltGr);
        if (ctrl)
        {
            int a = Mathf.Min(caret, mark), n = Mathf.Abs(caret - mark); if (Input.GetKeyDown(KeyCode.A)) { mark = 0; caret = v.Length; } if (Input.GetKeyDown(KeyCode.C) && n > 0) GUIUtility.systemCopyBuffer = v.Substring(a, n); if (Input.GetKeyDown(KeyCode.X) && n > 0) { GUIUtility.systemCopyBuffer = v.Substring(a, n); v = Cut(v); }
            if (Input.GetKeyDown(KeyCode.V)) v = Put(v, GUIUtility.systemCopyBuffer ?? "", max); if (Input.GetKeyDown(KeyCode.Backspace)) { if (caret == mark) { int i = caret; while (i > 0 && v[i - 1] == ' ') i--; while (i > 0 && v[i - 1] != ' ') i--; mark = i; } v = Cut(v); }
        }
        else foreach (char ch in s) { if (ch == '\b') { if (caret == mark && caret > 0) mark = caret - 1; v = Cut(v); } else if (ch >= ' ' && ch != 127) v = Put(v, ch.ToString(), max); }
        if (Rep(KeyCode.LeftArrow)) { caret = Mathf.Max(0, caret - 1); if (!Shift) mark = caret; } if (Rep(KeyCode.RightArrow)) { caret = Mathf.Min(v.Length, caret + 1); if (!Shift) mark = caret; }
        if (Input.GetKeyDown(KeyCode.Home)) { caret = 0; if (!Shift) mark = caret; } if (Input.GetKeyDown(KeyCode.End)) { caret = v.Length; if (!Shift) mark = caret; } if (Rep(KeyCode.Delete)) { if (caret == mark && caret < v.Length) mark = caret + 1; v = Cut(v); }
        if (v != o || caret != c0) blinkT = Time.unscaledTime; return v;
    }
}
