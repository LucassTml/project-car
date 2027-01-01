using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// English version. The game is written in Portuguese; the drawing functions pass every text through Lang.T, which looks it up in Resources/Text/en*.txt
/// (one entry per line: portuguese TAB english; "{0}" = a part filled in at run time). In Portuguese T returns its argument at once.
/// Composed texts are matched by their literal pieces; whatever is not found stays Portuguese. Tools/lang keeps the table up to date.
public static class Lang
{
    public static bool En { get { return en; } }
    static bool en, loaded;
    public static void Set(bool english)
    {
        if (english == en) return; en = english; if (en) Load(); UI.ForgetPrompts(); Again();
    }
    /// Writes all world signs once more (other language, other player).
    public static void Again()
    {
        for (int i = signs.Count - 1; i >= 0; i--)
        {
            var s = signs[i]; if (!s.mesh) { signs.RemoveAt(i); continue; }
            if (s.mesh.text == s.shown) { s.shown = T(s.pt); s.mesh.text = s.shown; signs[i] = s; }
        }
    }

    // ---------- world signs ----------
    struct Sg { public TextMesh mesh; public string pt, shown; }
    static readonly List<Sg> signs = new List<Sg>(); static int prune = 512;
    /// Text of a 3D sign, remembered so that it follows the language.
    public static string Sign(TextMesh m, string pt)
    {
        var s = T(pt); if (signs.Count >= prune) { signs.RemoveAll(x => !x.mesh); prune = signs.Count * 2 + 512; }
        signs.Add(new Sg { mesh = m, pt = pt, shown = s }); return s;
    }

    // ---------- table ----------
    class Pat { public string[] lit; public string en; public int weight, letters; }
    static readonly Dictionary<string, string> exact = new Dictionary<string, string>(), lower = new Dictionary<string, string>(), cache = new Dictionary<string, string>();
    static readonly Dictionary<int, List<Pat>> heads = new Dictionary<int, List<Pat>>(), tails = new Dictionary<int, List<Pat>>(); static readonly List<Pat> loose = new List<Pat>();
    static readonly HashSet<string> english = new HashSet<string>();
    /// Test hooks: texts that could not be translated while collecting.
    public static HashSet<string> Missed;
    /// Test hook: every text that goes on screen in English (original, shown).
    public static Action<string, string> Seen;
    public static int Count { get { Load(); return exact.Count; } }

    static string Unesc(string s)
    {
        if (s.IndexOf('\\') < 0) return s; var b = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++) { char c = s[i]; if (c == '\\' && i + 1 < s.Length) { char d = s[++i]; b.Append(d == 'n' ? '\n' : d == 't' ? '\t' : d); } else b.Append(c); }
        return b.ToString();
    }
    static void Load()
    {
        if (loaded) return; loaded = true;
        foreach (var a in Resources.LoadAll<TextAsset>("Text"))
        {
            if (!a.name.StartsWith("en")) continue;
            foreach (var line in a.text.Split('\n'))
            {
                var l = line.TrimEnd('\r'); int k = l.IndexOf('\t'); if (k <= 0) continue;
                Add(Unesc(l.Substring(0, k)), Unesc(l.Substring(k + 1)));
            }
        }
    }
    static int Key2(char a, char b) { return a << 16 | b; }
    static void Add(string pt, string tr)
    {
        english.Add(tr); exact[pt] = tr; var lk = pt.ToLowerInvariant(); if (!lower.ContainsKey(lk)) lower[lk] = tr;
        if (pt.IndexOf("{0}", StringComparison.Ordinal) < 0) return;
        var lit = new List<string>(); int from = 0;
        for (int n = 0; ; n++) { var h = "{" + n + "}"; int i = pt.IndexOf(h, from, StringComparison.Ordinal); if (i < 0) break; lit.Add(pt.Substring(from, i - from)); from = i + h.Length; }
        lit.Add(pt.Substring(from));
        var p = new Pat { lit = lit.ToArray(), en = tr };
        foreach (var s in p.lit) { p.weight += s.Length; foreach (var c in s) if (char.IsLetter(c)) p.letters++; }
        if (p.letters == 0) return;
        var first = p.lit[0]; var last = p.lit[p.lit.Length - 1]; List<Pat> list;
        if (first.Length >= 2) { int key = Key2(first[0], first[1]); if (!heads.TryGetValue(key, out list)) heads[key] = list = new List<Pat>(); }
        else if (last.Length >= 2) { int key = Key2(last[last.Length - 2], last[last.Length - 1]); if (!tails.TryGetValue(key, out list)) tails[key] = list = new List<Pat>(); }
        else list = loose;
        list.Add(p);
    }

    // ---------- lookup ----------
    public static string T(string pt)
    {
        if (string.IsNullOrEmpty(pt)) return pt; if (!en) return Quem.Fix(pt);
        string r; if (cache.TryGetValue(pt, out r)) { if (Seen != null) Seen(pt, r); return Quem.Fix(r); }
        if (!Find(pt, 0, out r)) { r = pt; if (Missed != null && !english.Contains(pt)) Missed.Add(pt); }
        if (cache.Count > 12000) cache.Clear(); cache[pt] = r; if (Seen != null) Seen(pt, r); return Quem.Fix(r);
    }
    static bool Find(string s, int depth, out string r)
    {
        if (exact.TryGetValue(s, out r)) return true;
        if (english.Contains(s)) { r = s; return true; }
        if (depth > 4 || !Letters(s) || s.Length == 1 && char.IsUpper(s[0])) { r = s; return depth > 0 ? false : true; } // a lone capital (letters stacked on a sign) stays
        if (s.Length == 1) return Cased(s, out r);
        // outer spaces
        var t = s.Trim();
        if (t.Length != s.Length) { string m; if (Find(t, depth + 1, out m)) { int i = s.IndexOf(t, StringComparison.Ordinal); r = s.Substring(0, i) + m + s.Substring(i + t.Length); return true; } r = s; return false; }
        if (Cased(s, out r)) return true;
        if (Numbered(s, depth, out r) || Tagged(s, depth, out r)) return true;
        if (Pattern(s, depth, out r)) return true;
        // [E] in front
        if (s[0] == '[') { int k = s.IndexOf("] ", StringComparison.Ordinal); string m; if (k > 0 && Find(s.Substring(k + 2), depth + 1, out m)) { r = s.Substring(0, k + 2) + m; return true; } }
        // pieces: lines and bullets first, then whole sentences, then the smaller marks
        foreach (var sep in seps) if (s.IndexOf(sep, StringComparison.Ordinal) >= 0 && Parts(s, sep, depth, out r)) return true;
        if (Sentences(s, depth, out r)) return true;
        foreach (var sep in small) if (s.IndexOf(sep, StringComparison.Ordinal) >= 0 && Parts(s, sep, depth, out r)) return true;
        if (Tail(s, depth, out r)) return true;
        // a final mark more or less
        char end = s[s.Length - 1];
        if (end == ':' || end == '.' || end == '!' || end == '?' || end == '…') { string m; if (Cased(s.Substring(0, s.Length - 1), out m)) { r = m + end; return true; } }
        r = s; return false;
    }
    static readonly string[] seps = { "\n", "  •  ", "   ", "  ", " • ", " · ", " | ", " / " }, small = { " - ", ": ", ", " };
    /// Rich text tags around the whole text: <size=16><color=..>text</color></size>.
    static bool Tagged(string s, int depth, out string r)
    {
        r = s; int a = 0, b = s.Length;
        while (a < b && s[a] == '<') { int k = s.IndexOf('>', a); if (k < 0) return false; a = k + 1; }
        while (b > a && s[b - 1] == '>') { int k = s.LastIndexOf('<', b - 1); if (k < a) break; b = k; }
        if (a == 0 || b == s.Length || b <= a) return false; var inner = s.Substring(a, b - a); if (inner.IndexOf('<') >= 0) return false;
        string m; if (!Find(inner, depth + 1, out m)) return false; r = s.Substring(0, a) + m + s.Substring(b); return true;
    }
    /// "8. Chá das Cinco", "19 Pavão": a number in front.
    static bool Numbered(string s, int depth, out string r)
    {
        int i = 0; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == ')')) i++; string m;
        if (i > 0 && i < s.Length - 2 && s[i] == ' ' && Find(s.Substring(i + 1), depth + 1, out m)) { r = s.Substring(0, i + 1) + m; return true; }
        r = s; return false;
    }
    /// "Cárter AP", "Junta do cabeçote GM 1.6": a known text followed by a code or a model.
    static bool Tail(string s, int depth, out string r)
    {
        for (int i = s.LastIndexOf(' '); i > 2; i = s.LastIndexOf(' ', i - 1))
        {
            if (!(char.IsUpper(s[i + 1]) || char.IsDigit(s[i + 1]))) continue; string a;
            if (Cased(s.Substring(0, i), out a)) { var rest = s.Substring(i + 1); string b; if (Find(rest, depth + 1, out b)) rest = b; r = a + " " + rest; return true; }
        }
        r = s; return false;
    }
    static bool Letters(string s) { foreach (var c in s) if (char.IsLetter(c)) return true; return false; }
    /// The same text in other capitals (ToUpper / ToLower in the code).
    static bool Cased(string s, out string r)
    {
        if (exact.TryGetValue(s, out r)) return true;
        string m; if (!lower.TryGetValue(s.ToLowerInvariant(), out m) || m.Length == 0) { r = s; return false; }
        bool up = true, low = true; foreach (var c in s) { if (char.IsLower(c)) up = false; if (char.IsUpper(c)) low = false; }
        r = up && s.Length > 1 ? m.ToUpperInvariant() : low ? m.ToLowerInvariant() : char.IsUpper(s[0]) ? char.ToUpperInvariant(m[0]) + m.Substring(1) : m; return true;
    }
    static bool Parts(string s, string sep, int depth, out string r)
    {
        var p = s.Split(new[] { sep }, StringSplitOptions.None); bool any = false;
        for (int i = 0; i < p.Length; i++) { string m; if (p[i].Length > 0 && Find(p[i], depth + 1, out m) && m != p[i]) { p[i] = m; any = true; } }
        r = any ? string.Join(sep, p) : s; return any;
    }
    static bool Sentences(string s, int depth, out string r)
    {
        // longest known beginning that ends a sentence, then the rest
        for (int i = s.Length - 3; i > 1; i--)
        {
            char c = s[i]; if (s[i + 1] != ' ' || !(c == '.' || c == '!' || c == '?' || c == ':' || c == ';' || c == ',' && i > 12)) continue;
            string a, b; var first = s.Substring(0, i + 1); var rest = s.Substring(i + 2);
            bool fa = Cased(first, out a) || Cased(s.Substring(0, i), out a) && (a = a + c) != null || Pattern(first, depth + 1, out a);
            if (!fa) continue;
            if (!Find(rest, depth + 1, out b)) b = rest; r = a + " " + b; return true;
        }
        r = s; return false;
    }
    static bool Pattern(string s, int depth, out string r)
    {
        r = s; if (s.Length < 2 || depth > 4) return false; Pat best = null; string[] got = null; List<Pat> l;
        if (heads.TryGetValue(Key2(s[0], s[1]), out l)) Try(l, s, ref best, ref got);
        if (tails.TryGetValue(Key2(s[s.Length - 2], s[s.Length - 1]), out l)) Try(l, s, ref best, ref got);
        Try(loose, s, ref best, ref got);
        if (best == null) return false;
        for (int i = 0; i < got.Length; i++) { string m; if (got[i].Length > 0 && Find(got[i], depth + 1, out m)) got[i] = m; }
        var b = new StringBuilder(best.en.Length + 32); var e = best.en;
        for (int i = 0; i < e.Length; i++)
        {
            if (e[i] == '{' && i + 2 < e.Length && char.IsDigit(e[i + 1])) { int j = e.IndexOf('}', i); int n; if (j > 0 && int.TryParse(e.Substring(i + 1, j - i - 1), out n) && n < got.Length) { b.Append(got[n]); i = j; continue; } }
            b.Append(e[i]);
        }
        r = b.ToString(); return true;
    }
    static void Try(List<Pat> list, string s, ref Pat best, ref string[] got)
    {
        foreach (var p in list)
        {
            if (best != null && p.weight <= best.weight || p.weight > s.Length) continue;
            var lit = p.lit; int n = lit.Length - 1; var head = lit[0]; var tail = lit[n];
            if (!s.StartsWith(head, StringComparison.Ordinal) || !s.EndsWith(tail, StringComparison.Ordinal) || s.Length < head.Length + tail.Length) continue;
            var c = new string[n]; int pos = head.Length, stop = s.Length - tail.Length; bool ok = true;
            for (int i = 1; i < n && ok; i++) { int at = lit[i].Length == 0 ? pos : s.IndexOf(lit[i], pos, stop - pos, StringComparison.Ordinal); if (at < 0) ok = false; else { c[i - 1] = s.Substring(pos, at - pos); pos = at + lit[i].Length; } }
            if (!ok) continue; c[n - 1] = s.Substring(pos, stop - pos);
            // patterns with hardly any words ("{0} de {1}") only take simple parts
            if (p.letters < 6) foreach (var x in c) if (x.Trim().IndexOf(' ') >= 0 && Letters(x) && !(char.IsDigit(x.Trim()[0]) && x.Trim().IndexOf(' ') == x.Trim().LastIndexOf(' ')) && !lower.ContainsKey(x.Trim().ToLowerInvariant())) { ok = false; break; }
            if (ok) { best = p; got = c; }
        }
    }
}
