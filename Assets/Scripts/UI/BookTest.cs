using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// "bookpics": every page of the manual and of the notebook has a picture that really shows something, and every 3D picture has pieces to click.
public partial class SelfTest
{
    IEnumerator BookPics()
    {
        var g = Game.I; Story.Set("q_tutorial"); yield return new WaitForSeconds(2); int empty = 0, still = 0, off = 0, n = BookPanel.PageCount; float worst = 0; string slow = "", least = ""; float low = 9;
        foreach (var d in PartDB.Cars) { var t = BookPanel.TestText(d.id); if (t != null) Check("sheet text " + d.id, false, t); var c = Car.Create(d, new Vector3(-120, .2f, -2.2f), 90); c.Complete(1, 0); foreach (var m in Car.Mods) { if (m.need != null) c.AddModQuiet(m.need); bool a = c.ModBlocked(m.id) == null, b = BookPanel.ModNo(d, m) == null; if (a != b && !(m.need != null && d.kind == Kind.Moto)) Check("upgrade rule " + d.id + " " + m.id, false, "car " + a + " sheet " + b); if (m.need != null) c.RemoveMod(m.need); } Creative.Remove(c); if (d.price % 3 == 0) yield return null; }
        g.Open(new BookPanel()); for (int i = 0; i < n; i++)
        {
            string id = BookPanel.TestPage(i); BookStage.Hide(); float t0 = Time.realtimeSinceStartup; yield return new WaitForEndOfFrame(); float ms = (Time.realtimeSinceStartup - t0) * 1000; if (ms > worst) { worst = ms; slow = id; } for (int k = 0; k < 6; k++) yield return new WaitForEndOfFrame(); int seen; string wrong; float full = BookStage.Audit(out seen, out wrong);
            if (full < low) { low = full; least = id; } if (full < .03f) { empty++; P("  EMPTY " + id + " " + BookStage.Key + " " + full.ToString("F3")); } if (seen == 0) { still++; P("  nothing to click: " + id + " " + BookStage.Key); } if (wrong != "") { off++; P("  out of place in " + id + ":" + wrong); }
        }
        Check("every page of the manual has a picture", empty == 0, n + " pages, least filled " + least + " " + low.ToString("F2")); Check("every picture has pieces to click", still == 0, still + " without"); Check("pieces are where the mouse finds them", off == 0, off + " pages off"); P("slowest page to open: " + slow + " " + worst.ToString("F0") + " ms");
        for (int t = 0; t < 6; t++) { BookPanel.TestIndex(t); BookStage.Hide(); for (int k = 0; k < 8; k++) yield return new WaitForEndOfFrame(); int seen; string wrong; float full = BookStage.Audit(out seen, out wrong); bool list = t > 3; Check("index " + t + " has pictures", list || full > .03f, list ? "a wall of small ones" : full.ToString("F2")); } BookPanel.TestIndex(0);
        // point at things like a player would
        BookPanel.GoTo("@gol"); yield return new WaitForSeconds(.4f); var names = new HashSet<string>(); for (int i = 0; i < 40; i++) { BookStage.Fake = new Vector2(.2f + i % 8 * .085f, .25f + i / 8 * .11f); for (int k = 0; k < 5; k++) yield return null; yield return new WaitForSeconds(.06f); if (BookStage.HoverName != null) names.Add(BookStage.HoverName); } BookStage.Fake = null; Check("the mouse finds the pieces of the car", names.Count >= 5, string.Join(", ", names)); g.Close(); yield return null; Notebook.TestPics(Check); yield break;
    }
    IEnumerator BookShots()
    {
        var g = Game.I; Story.Set("q_tutorial"); yield return new WaitForSeconds(2); var c = Car.Create(PartDB.Car("maverick"), new Vector3(-120, .2f, -2.2f), 90); c.Complete(.9f); c.owned = true; foreach (var m in new[] { "blower", "escape", "pneus" }) c.AddMod(m, false); g.Open(new BookPanel()); int n = 0; foreach (var l in Campaign.Lessons.Take(12)) Story.Learn(l.id); foreach (var q in Papers_.Ids) if (!Story.Diary.Contains(q)) Story.Diary.Add(q); foreach (var a in Arg("bk", "@gol,@maverick,@cg,@kombi").Split(','))
        {
            BookStage.Fake = null; string q = a; var f = q.Split('!'); if (f.Length > 2) BookStage.Fake = new Vector2(float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture)); q = f[0]; if (q.StartsWith("i:")) BookPanel.TestIndex(int.Parse(q.Substring(2, 1)), q.Length > 3 ? q.Substring(4) : ""); else if (q.StartsWith("n:")) { g.Open(new Notebook(int.Parse(q.Substring(2, 1)), q.Length > 3 ? q.Substring(4) : null)); } else { if (!(g.panel is BookPanel)) g.Open(new BookPanel()); BookPanel.TestIndex(0); BookPanel.GoTo(q.Replace('_', ' ').Replace('~', ',')); if (q[0] == '@' && f.Length == 2) { yield return new WaitForEndOfFrame(); yield return new WaitForEndOfFrame(); BookStage.Hood = f[1].Contains("h"); BookStage.XRay = f[1].Contains("x"); } } yield return new WaitForSeconds(q.StartsWith("i:") ? 2.2f : 1.7f); yield return Shot("bk" + (n++).ToString("00"));
        }
        BookStage.Fake = null; g.Close();
    }
    static string Arg(string k, string d) { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-" + k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
}
