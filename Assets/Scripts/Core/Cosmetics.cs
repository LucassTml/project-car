using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// One thing to spend money on that is only for looks (or a toy). Any module registers its own; the shop on the PC sells them all.
public class Cosmetic
{
    public string id, cat, name, note; public float price;
    /// Group: only one item of the same non-empty group can be worn at once (e.g. "hana_hair", "garage_floor").
    public string group = "";
    public Func<Texture> pic; public Action<bool> apply;
}

/// Registry, ownership and saving of cosmetics. Register in your Build(): Cosmetics.Add(new Cosmetic { ... }).
/// apply(true/false) is called when the player equips/removes it, after loading a save, and with false for everything on a new game.
public static class Cosmetics
{
    public static readonly List<Cosmetic> All = new List<Cosmetic>(); public static readonly HashSet<string> Owned = new HashSet<string>(), Worn = new HashSet<string>();
    public static void Add(Cosmetic c) { All.RemoveAll(x => x.id == c.id); All.Add(c); }
    public static Cosmetic Get(string id) { return All.Find(c => c.id == id); }
    public static bool Buy(string id) { var c = Get(id); if (c == null || Owned.Contains(id) || !Game.I.Pay(c.price, c.name)) return false; Owned.Add(id); Wear(id, true); StoryBus.Fire("cosmetic:" + id, c.price); return true; }
    public static void Wear(string id, bool on)
    {
        var c = Get(id); if (c == null) return; if (on && c.group != "") foreach (var o in All.Where(x => x.group == c.group && x.id != id && Worn.Contains(x.id)).ToList()) { Worn.Remove(o.id); Do(o, false); }
        if (on) Worn.Add(id); else Worn.Remove(id); Do(c, on);
    }
    static void Do(Cosmetic c, bool on) { try { if (c.apply != null) c.apply(on); } catch (Exception e) { Debug.LogException(e); } }
    [Serializable] class S { public List<string> own = new List<string>(), worn = new List<string>(); }
    public static void Persist()
    {
        SaveGame.Register("cosmetics", () => JsonUtility.ToJson(new S { own = Owned.ToList(), worn = Worn.ToList() }), t =>
        {
            foreach (var id in Worn.ToList()) { var c = Get(id); if (c != null) Do(c, false); } Owned.Clear(); Worn.Clear(); if (string.IsNullOrEmpty(t)) return; var s = JsonUtility.FromJson<S>(t); foreach (var i in s.own) Owned.Add(i); foreach (var i in s.worn) { var c = Get(i); if (c != null) { Worn.Add(i); Do(c, true); } }
        });
    }
}
