using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What the shops next door really have on the shelf: a limited number of each thing, different every time, filled up on Monday and Thursday. What is missing can be put aside for the next restock (or ordered on the computer, which has everything).
public static class Shelf
{
    [Serializable] class S { public int era = -1; public List<string> k = new List<string>(); public List<int> n = new List<int>(); public List<string> ask = new List<string>(), kept = new List<string>(); }
    static S s = new S(); static readonly string[] Days = { "segunda-feira", "terça-feira", "quarta-feira", "quinta-feira", "sexta-feira", "sábado", "domingo" };
    public static void Persist() { SaveGame.Register("prateleiras", () => JsonUtility.ToJson(s), j => s = string.IsNullOrEmpty(j) ? new S() : JsonUtility.FromJson<S>(j) ?? new S()); }
    /// 0 = Monday (day 1).
    public static int Weekday(int day) { return ((day - 1) % 7 + 7) % 7; } public static string DayName(int day) { return Days[Weekday(day)]; }
    static int Era(int day) { return (day - 1) / 7 * 2 + (Weekday(day) >= 3 ? 1 : 0); } public static int NextDay { get { int d = Game.I.day, w = Weekday(d); return w < 3 ? d + 3 - w : d + 7 - w; } }
    public static string NextText { get { int k = NextDay - Game.I.day; return k == 1 ? "amanhã" : DayName(NextDay); } }
    static void Sync() { int e = Era(Game.I.day); if (s.era == e) return; bool first = s.era < 0; s.era = e; s.k.Clear(); s.n.Clear(); s.kept = first ? new List<string>() : s.ask; s.ask = new List<string>(); }
    static uint Hash(string t) { uint h = 2166136261; foreach (char c in t) h = (h ^ c) * 16777619; h ^= h >> 15; h *= 2246822519; h ^= h >> 13; h *= 3266489917; return h ^ h >> 16; }
    static readonly HashSet<string> Often = new HashSet<string> { "plug", "airfilter", "oilfilter", "vbelt", "hoses", "thermostat", "wires", "battery", "brakesF", "brakesR", "wheel", "headgasket", "coil" };
    /// How many the shelf got at the last restock.
    static int Full(string shop, string id)
    {
        uint h = Hash(shop + "/" + id + "/" + s.era); float a = (h & 0xffff) / 65536f, b = (h >> 16) / 65536f; if (ShopStock.X(id) != null && !id.StartsWith("mod:")) return 2 + (int)(b * 5); if (id.StartsWith("mod:")) return a < .55f ? 1 : 0; PartDef d; if (!PartDB.Parts.TryGetValue(id, out d) || d.rare) return 0;
        bool often = Often.Contains(d.fam) || shop == "borracharia"; float p = (often ? .88f : d.price < 150 ? .70f : d.price < 400 ? .52f : d.price < 900 ? .32f : .16f) * (d.quality > 1.1f ? .6f : 1); if (a > p) return 0; int max = d.fam == "plug" ? 8 : d.fam == "wheel" || d.fam == "piston" ? 4 : often ? 4 : d.price < 150 ? 3 : d.price < 400 ? 2 : 1; int n = 1 + (int)(b * max); return Mathf.Min(max, d.fam == "plug" || d.fam == "wheel" || d.fam == "piston" ? Mathf.Max(n, max / 2) : n);
    }
    public static bool Endless { get { return Creative.On; } }
    public static int Left(string shop, string id) { if (Endless) return 99; Sync(); int i = s.k.IndexOf(shop + "/" + id), kept = s.kept.Count(x => x == shop + "/" + id); return Mathf.Max(0, Full(shop, id) + kept - (i < 0 ? 0 : s.n[i])); }
    public static void Take(string shop, string id) { if (Endless) return; Sync(); string k = shop + "/" + id; int i = s.k.IndexOf(k); if (i < 0) { s.k.Add(k); s.n.Add(1); } else s.n[i]++; }
    public static bool Asked(string shop, string id) { Sync(); return s.ask.Contains(shop + "/" + id); }
    /// Put one aside at the next restock.
    public static void Ask(string shop, string id) { Sync(); if (!Asked(shop, id)) s.ask.Add(shop + "/" + id); Game.I.Say("Anotado. " + ShopStock.Name(id) + " chega na loja " + NextText + ".", UI.Green); }
}
