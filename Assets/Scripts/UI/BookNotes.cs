using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Photos and little maps glued into Hana's notebook and the manual.
public partial class BookPanel
{
    static void Open(string go) { if (Game.I.panel is BookPanel) Follow(go); else { GoTo(go); Game.I.Open(new BookPanel()); } }
    /// A live 3D picture for other panels; clicking a piece opens the manual there.
    public static void Live(Rect r, string stage, string cap = null, float tilt = 1.2f) { Photo(r, stage, cap, tilt); }
    /// A glued photo of anything that already is a texture, or of an icon when there is none.
    public static void Glue(Rect r, Texture t, Color bg, string cap, float tilt, string icon = null, bool fit = false, Color? tint = null)
    {
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(tilt, GUI.matrix.MultiplyPoint(r.center)); UI.Slice(r, "polaroid", 14, 26); var q = new Rect(r.x + 12, r.y + 12, r.width - 24, r.height - (cap != null ? 50 : 24)); UI.Rect(q, bg); if (t) UI.Img(q, t, tint, fit ? ScaleMode.ScaleToFit : ScaleMode.ScaleAndCrop); else UI.Icon(q, icon ?? "photo", new Color(1, 1, 1, .92f), q.height * .6f); if (cap != null) UI.T(new Rect(r.x + 8, r.yMax - 41, r.width - 16, 34), cap, UI.Hand, UI.Width(cap, UI.Hand) * 22 / Mathf.Max(1, UI.Hand.fontSize) > r.width - 20 ? 16 : 22, TextAnchor.MiddleCenter, Kit.Hex("5a3a4a")); UI.Img(new Rect(r.center.x - 50, r.y - 16, 100, 32), "tape"); GUI.matrix = m;
    }
    /// A piece of the Vila's map with a pin on the place.
    public static void Place(Rect r, Vector3 at, string cap, float tilt)
    {
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(tilt, GUI.matrix.MultiplyPoint(r.center)); UI.Slice(r, "polaroid", 14, 26); var q = new Rect(r.x + 12, r.y + 12, r.width - 24, r.height - 50); var W = WorldMap.World; const float M = 240; float w = M / W.width, h = M * q.height / q.width / W.height, u = (at.x - W.xMin) / W.width, v = (at.z - W.yMin) / W.height, x = Mathf.Clamp(u - w / 2, 0, 1 - w), y = Mathf.Clamp(v - h / 2, 0, 1 - h); GUI.DrawTextureWithTexCoords(q, WorldMap.Paper(), new Rect(x, y, w, h)); var p = new Vector2(q.x + Mathf.Clamp01((u - x) / w) * q.width, q.yMax - Mathf.Clamp01((v - y) / h) * q.height); UI.Icon(new Rect(p.x - 20, p.y - 38, 42, 42), "place", new Color(.3f, .05f, .15f, .5f), 42); UI.Icon(new Rect(p.x - 21, p.y - 40, 42, 42), "place", UI.Pink, 40); UI.T(new Rect(r.x + 8, r.yMax - 41, r.width - 16, 34), cap, UI.Hand, 20, TextAnchor.MiddleCenter, Kit.Hex("5a3a4a")); GUI.matrix = m;
    }
}
public partial class Notebook
{
    // ---------- what is glued on each page ----------
    static readonly Dictionary<string, string> LessonPic = new Dictionary<string, string> { { "spark", "spark" }, { "tuning", "mods" }, { "turbo", "mods" }, { "plugs", "worn:plug,wires" }, { "order", "spark" }, { "oil", "oil" }, { "belts", "beltlive" }, { "air", "show:airfilter,carb,intake" }, { "brakes", "worn:brakesF,brakesR" }, { "chassis", "show:wheel,shocksF" }, { "cooling", "water" }, { "fuel", "mixlive" }, { "electric", "show:battery,alternator,vbelt" }, { "timing", "cam" }, { "clutch", "part:clutch:ap" }, { "head", "part:headgasket:ap" }, { "bottom", "part:crank:ap" }, { "exhaust", "part:exhaust:ap" }, { "listen", "tour:barulho" }, { "combo", "tour:pega" } };
    static string StageOf(LessonInfo l) { string s; if (LessonPic.TryGetValue(l.id, out s)) return s; return l.fams != null && l.fams.Length > 0 && PartDB.Fam.ContainsKey(l.fams[0]) ? "part:" + l.fams[0] + ":ap" : "engine:ap"; }
    static readonly Dictionary<string, string> PaperPic = new Dictionary<string, string> { { "carta1", "girl:vo" }, { "iniciais", "girl:vo" }, { "capivara", "girl:sakura" }, { "bilhete_mar", "girl:vo" }, { "recorde_serra", "car:fusca" }, { "m3", "car:m3" }, { "filhotes", "icon:pets" }, { "porta27", "car:opala" }, { "fita2", "car:opala" }, { "foto89", "car:opala" }, { "fita4", "car:opala" }, { "primeira_partida", "car:gol" }, { "fone1", "girl:vo" }, { "recibo", "icon:home" }, { "taca", "icon:emoji_events" }, { "foto_fusca", "car:fusca" }, { "tnk", "icon:sports_esports" }, { "ladob", "girl:vo" }, { "quermesse", "icon:restaurant" }, { "fita1", "engine:ap" }, { "fita3", "girl:vo" }, { "fim", "girl:vo" } };
    static readonly Dictionary<string, string> paperGuess = new Dictionary<string, string>();
    /// Papers nobody chose a picture for show whoever they talk about.
    static string PicOf(Paper p)
    {
        string s; if (PaperPic.TryGetValue(p.id, out s) || paperGuess.TryGetValue(p.id, out s)) return s; s = null; foreach (var t in new[] { p.title, p.text }) if (s == null) { int best = int.MaxValue; foreach (var id in Cast.Order) { if (id == "hana") continue; var n = Cast.Name(id).Split(' ').Last(); int i = n.Length > 2 ? t.IndexOf(n, System.StringComparison.Ordinal) : -1; if (i >= 0 && i < best) { best = i; s = "girl:" + id; } } } return paperGuess[p.id] = s ?? "girl:vo";
    }
    static void PaperPhoto(Rect r, string k)
    {
        int i = k.IndexOf(':'); string a = k.Substring(0, i), b = k.Substring(i + 1); if (a == "girl") BookPanel.Glue(r, Cast.Face(b), Cast.Get(b).color, Cast.Name(b), 1.5f); else if (a == "icon") BookPanel.Glue(r, null, Kit.Hex("e79ab8"), null, 1.5f, b); else BookPanel.Live(new Rect(r.x, r.y, r.width, r.height - 54), k, a == "car" ? PartDB.Car(b).name.Split('"')[0] : null, 1.5f);
    }
    /// Who and where of a mission, glued to the right of its text.
    static void GoalPhotos(Quest d, Quests.Run a, float x, float y)
    {
        string who = a != null && a.S != null && a.S.npc != null && Cast.All.ContainsKey(a.S.npc) ? a.S.npc : d.giver != null && Cast.All.ContainsKey(d.giver) ? d.giver : d.who != null && Cast.All.ContainsKey(d.who) ? d.who : "vo"; if (Event.current.type == EventType.Repaint && (atId != d.id || Time.unscaledTime > atT)) { atId = d.id; atT = Time.unscaledTime + 1; at = a != null ? a.Target : Quests.Done(d.id) ? null : Missions.Where(who); }
        BookPanel.Glue(new Rect(x, y, 226, 246), Cast.Face(who), Cast.Get(who).color, Cast.Name(who), 1.6f); if (at != null) BookPanel.Place(new Rect(x - 4, y + 266, 226, 196), at.Value, "é por aqui", -1.4f); else BookPanel.Glue(new Rect(x - 4, y + 266, 226, 176), Creative.Pic(PartDB.Car("gol")), Kit.Hex("fbeed8"), "o Gol do Vovô", -1.4f, "directions_car", true);
    }
    static string atId; static float atT; static Vector3? at;
    /// Every page of the notebook must have something to look at.
    public static void TestPics(System.Action<string, bool, string> check)
    {
        var bad = new List<string>(); foreach (var q in Quests.Order) foreach (var w in new[] { q.giver ?? "vo" }) if (Cast.All.ContainsKey(w) && !Cast.Face(w)) bad.Add("mission " + q.id); foreach (var l in Campaign.Lessons) { bool own = LessonPic.ContainsKey(l.id); BookStage.Show(StageOf(l)); int seen; string wrong; if (BookStage.Audit(out seen, out wrong) < .03f) bad.Add("lesson " + l.id); if (!own) bad.Add("lesson without its own picture " + l.id); }
        foreach (var id in Cast.Order) if (id != "hana" && !Cast.Face(id)) bad.Add("person " + id); int n = 0; foreach (var id in Papers_.Ids) { n++; var k = PicOf(Papers_.Get(id)); if (k.StartsWith("girl:") && !Cast.Face(k.Substring(5)) || k.StartsWith("car:") && PartDB.Cars.All(c => c.id != k.Substring(4))) bad.Add("paper " + id); } BookStage.Hide(); check("every page of the notebook has a picture", bad.Count == 0, Quests.Order.Count + " missions, " + Campaign.Lessons.Count + " lessons, " + n + " papers. " + string.Join("; ", bad));
    }
}
