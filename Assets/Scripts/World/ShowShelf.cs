using System.Collections.Generic;
using UnityEngine;

/// Shelf in the workshop with the cups of the car show and the keepsakes of the festivals. It hangs there from the first one on.
public static class ShowShelf
{
    static Transform shelf; const int Max = 9;
    public static void Init() { SaveGame.Register("prateleira_festa", () => "", j => Refresh()); }
    /// place 1..3 = gold, silver, bronze; 4 = rosette for taking part.
    public static void Give(string cat, int place) { int n = (int)Story.V("trn"); Story.Set("tr" + n, System.Array.FindIndex(ShowTalk.Cats, c => c.id == cat) * 10 + place); Story.Set("trd" + n, Game.I.day); Story.Set("trn", n + 1); Refresh(); }
    public static int Shown { get { return shelf ? shelf.childCount : 0; } }
    public static void Refresh()
    {
        if (shelf) { shelf.gameObject.SetActive(false); Object.Destroy(shelf.gameObject); shelf = null; } int n = (int)Story.V("trn"); var keep = new List<string>(); foreach (var p in Fest.Parties) if (Story.Has("sv_" + p.id)) keep.Add(p.id); if (n == 0 && keep.Count == 0) return;
        shelf = Kit.Node(Story.Root, new Vector3(.25f, 2.96f, 21.72f), "prateleira_trofeus").transform; var plank = Kit.Node(shelf, Vector3.zero, "tabua").transform; Kit.Box(plank, new Vector3(0, 0, 0), new Vector3(2.7f, .04f, .26f), FestKit.Wood); foreach (int s in new[] { -1, 1 }) Kit.Box(plank, new Vector3(s * 1.1f, -.1f, .06f), new Vector3(.03f, .18f, .12f), Kit.Mat(Kit.Hex("3a3a40"), .4f, .6f), false);
        // the best ones when there are more than fit
        var l = new List<int>(); for (int i = 0; i < n; i++) l.Add(i); l.Sort((a, b) => { int pa = (int)Story.V("tr" + a) % 10, pb = (int)Story.V("tr" + b) % 10; return pa != pb ? pa.CompareTo(pb) : b.CompareTo(a); }); float x = -1.24f; string text = ""; for (int i = 0; i < l.Count && i < Max; i++) { int v = (int)Story.V("tr" + l[i]), place = v % 10; var c = ShowTalk.Cats[Mathf.Clamp(v / 10, 0, 4)]; ShowVenue.Cup(Kit.Node(shelf, new Vector3(x, .02f, 0), "taca").transform, c.id, place); x += .185f; if (i < 3) text += "\n" + (place > 3 ? "Participação" : place + "º") + " em " + c.name + ", dia " + Story.V("trd" + l[i]); }
        for (int i = 0; i < keep.Count; i++) FestKit.Keepsake(Kit.Node(shelf, new Vector3(1.2f - i * .24f, .02f, 0), "lembranca").transform, keep[i]); var b = shelf.gameObject.AddComponent<BoxCollider>(); b.size = new Vector3(2.7f, .4f, .28f); b.center = Vector3.up * .18f; string t = "Prateleira de taças" + (n > 0 ? "  (" + n + ")" : "") + text + (keep.Count > 0 ? "\nLembranças das festas: " + keep.Count + " de 4" : ""); Simple.On(shelf.gameObject, () => t, p => Sfx.Play("click"), 4.2f);
    }
}
