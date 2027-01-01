using System;
using System.Collections.Generic;
using UnityEngine;

/// The player's own marks on the map (kept in the save) and the small drawings that only decorate it.
public static class MapPins
{
    [Serializable] public class P { public float x, z; public int icon, col; public string t = ""; } [Serializable] class S { public List<P> l = new List<P>(); }
    static S s = new S(); public static List<P> All { get { return s.l; } } public const int Max = 40;
    public static readonly string[] Icons = { "push_pin", "star", "favorite", "build", "directions_car", "attach_money", "help", "warning" }; public static readonly string[] Cols = { "ff7a3c", "ffd84d", "8dffb0", "8fc7f2", "ffa05a", "d5b8ff" };
    public static void Persist() { SaveGame.Register("marcacoes", () => JsonUtility.ToJson(s), js => { s = js != null ? JsonUtility.FromJson<S>(js) ?? new S() : new S(); edit = null; }); }
    public static P Add(float x, float z) { if (s.l.Count >= Max) { Game.I.Say("O mapa está cheio de marcações. Apague alguma antes.", UI.Yellow); return null; } var p = new P { x = x, z = z }; s.l.Add(p); Sfx.Play("drop", .5f, 1.4f); return p; }
    public static Color Col(P p) { return Kit.Hex(Cols[Mathf.Clamp(p.col, 0, Cols.Length - 1)]); } public static string Icon(P p) { return Icons[Mathf.Clamp(p.icon, 0, Icons.Length - 1)]; } public static string Name(P p) { return string.IsNullOrWhiteSpace(p.t) ? "Minha marcação" : p.t; }

    // ---------- the small card to name it
    public static P edit; static Vector2 at;
    public static void Edit(P p, Vector2 where) { edit = p; at = where; TextBox.Blur(); }
    /// Drawn by the map after everything else. true = the mouse belongs to the card.
    public static bool Card(Rect frame)
    {
        if (edit == null) return false; var r = new Rect(Mathf.Clamp(at.x + 24, frame.x + 8, frame.xMax - 428), Mathf.Clamp(at.y - 130, frame.y + 8, frame.yMax - 288), 420, 284); UI.Panel(r); UI.T(new Rect(r.x + 20, r.y + 12, 300, 34), "Marcação", UI.H3, 24); var st = new GUIStyle(UI.Label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, fontSize = 21, padding = new RectOffset(10, 10, 0, 0) }; var f = new Rect(r.x + 20, r.y + 52, 380, 46); UI.Rect(f, new Color(1, 1, 1, .1f)); edit.t = TextBox.Do("marca", f, edit.t, 28, st, false); if (edit.t == "") UI.T(new Rect(f.x + 10, f.y, 360, 46), "Escreva um nome", st, 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, .4f));
        for (int i = 0; i < Icons.Length; i++) { var q = new Rect(r.x + 20 + i * 47.5f, r.y + 110, 42, 42); UI.Rect(q, i == edit.icon ? new Color(1, 1, 1, .26f) : new Color(1, 1, 1, .06f + .1f * UI.Hover(q))); UI.Icon(q, Icons[i], i == edit.icon ? Col(edit) : UI.Cream, 27); if (UI.Hit(q)) edit.icon = i; }
        for (int i = 0; i < Cols.Length; i++) { var q = new Rect(r.x + 20 + i * 47.5f, r.y + 162, 42, 34); UI.Rect(q, Kit.Hex(Cols[i])); if (i == edit.col) UI.Rect(new Rect(q.x, q.yMax + 3, 42, 4), Color.white); if (UI.Hit(q)) edit.col = i; }
        if (UI.Button(new Rect(r.x + 20, r.y + 214, 120, 48), "Pronto", true, true, null, 20) || TextBox.Active && Input.GetKeyDown(KeyCode.Return)) { edit = null; TextBox.Blur(); return true; } if (UI.Button(new Rect(r.x + 150, r.y + 214, 120, 48), "Ir até lá", false, true, null, 19)) { Route.To(new Vector3(edit.x, 0, edit.z)); edit = null; TextBox.Blur(); return true; } if (UI.Button(new Rect(r.x + 280, r.y + 214, 120, 48), "Apagar", false, true, null, 19)) { s.l.Remove(edit); edit = null; TextBox.Blur(); Sfx.Play("paper", .6f); return true; }
        var e = Event.current; if (e.type == EventType.MouseDown) { if (!r.Contains(e.mousePosition)) { edit = null; TextBox.Blur(); } e.Use(); } return r.Contains(e.mousePosition);
    }

    // ---------- decoration
    static readonly Dictionary<string, KeyValuePair<string, string>> kinds = new Dictionary<string, KeyValuePair<string, string>> { { "tree", K("park", "3f7a3a") }, { "palm", K("beach_access", "3f8a5a") }, { "bench", K("chair_alt", "7a5a3a") }, { "house", K("cottage", "a8573a") }, { "boat", K("sailing", "3a6a9a") }, { "church", K("church", "7a5a8a") }, { "tent", K("festival", "b0603a") }, { "rock", K("landscape", "6a6258") }, { "fountain", K("water_drop", "3a86a8") }, { "field", K("sports_soccer", "2f7a3f") }, { "cross", K("church", "6a5a5a") }, { "barn", K("warehouse", "8a4a3a") }, { "crane", K("precision_manufacturing", "8a6a2a") }, { "flag", K("flag", "a83a4a") }, { "lighthouse", K("lightbulb", "a88a2a") }, { "buoy", K("trip_origin", "c05a3a") }, { "pier", K("deck", "7a5a3a") } };
    static KeyValuePair<string, string> K(string i, string c) { return new KeyValuePair<string, string>(i, c); }
    public struct Dot { public float x, z; public string icon; public Color c; } static List<Dot> dots; static readonly List<IEnumerable<(string kind, float x, float z)>> lists = new List<IEnumerable<(string, float, float)>> { MapaDots.Dots, AguaMapa.AguaDots };
    public static void Decorate(IEnumerable<(string kind, float x, float z)> l) { lists.Add(l); dots = null; }
    public static List<Dot> Dots { get { if (dots != null) return dots; dots = new List<Dot>(); foreach (var l in lists) foreach (var d in l) { KeyValuePair<string, string> k; if (kinds.TryGetValue(d.kind, out k)) { var c = Kit.Hex(k.Value); c.a = .85f; dots.Add(new Dot { x = d.x, z = d.z, icon = k.Key, c = c }); } } return dots; } }
}
