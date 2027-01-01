using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// The style of the workshop, and with it the colours and plates of the interface. "mecanica" is what everybody starts with; the others are bought on the PC (cosmetics of the group "visual").
public static class Look
{
    public class Skin { public string id, name, note, pics = ""; public float price; public Color accent, hot, dark, cream, yellow, green, blue, plum, red, ink, paperHead, muted, primary; }
    static Color C(string h) { return Kit.Hex(h); }
    public static readonly List<Skin> All = new List<Skin> {
        new Skin { id = "mecanica", name = "Oficina do Vovô", note = "Chapa pintada, azulejo gasto e cheiro de graxa. Do jeito que ele deixou.", price = 0, accent = C("ee8a2f"), hot = C("ffb25a"), dark = C("1c1e1c"), cream = C("f1e9d6"), yellow = C("f4c64c"), green = C("93c968"), blue = C("93c3d2"), plum = C("3a4238"), red = C("e8624a"), ink = C("2f332c"), paperHead = C("8c3c1a"), muted = C("aaa593"), primary = C("c4621a") },
        new Skin { id = "corrida", name = "Corrida clássica", note = "Azul-claro e laranja, faixas, números de porta e placas esmaltadas.", price = 2600, accent = C("ff8a3a"), hot = C("ffb27a"), dark = C("16222b"), cream = C("f3efe2"), yellow = C("ffd257"), green = C("8fd08a"), blue = C("8fd0ee"), plum = C("234255"), red = C("ea5a45"), ink = C("23343f"), paperHead = C("1f5f86"), muted = C("9fb0b8"), primary = C("c4621a") },
        new Skin { id = "rua", name = "Noite de rua", note = "Grafite, asfalto escuro e neon vermelho e azul.", price = 3200, accent = C("ff4d42"), hot = C("ff8a80"), dark = C("14161b"), cream = C("eceef2"), yellow = C("ffd04a"), green = C("7fd68a"), blue = C("5fb4ff"), plum = C("2a2f3d"), red = C("ff5a50"), ink = C("262a34"), paperHead = C("a82a22"), muted = C("9aa1b0"), primary = C("c4621a") },
        new Skin { id = "limpa", name = "Limpa e moderna", note = "Cinza, branco, luz boa e tudo no lugar. Dura até o primeiro vazamento.", price = 2900, accent = C("35b6c8"), hot = C("8adfe9"), dark = C("1e2226"), cream = C("f3f5f6"), yellow = C("f2c84f"), green = C("86cf86"), blue = C("8cc8e8"), plum = C("38424a"), red = C("e8604f"), ink = C("2c343a"), paperHead = C("22616c"), muted = C("a3adb4"), primary = C("c4621a") },
        new Skin { id = "kawaii", name = "Oficina Kawaii", note = "Rosa, neon, gatinho na placa e sofá de coração. O motor não liga para isso.", pics = "k_", price = 2400, accent = C("ff6fa8"), hot = C("ff9fc4"), dark = C("17141c"), cream = C("f6f1e7"), yellow = C("ffd84d"), green = C("52d681"), blue = C("7fd6ff"), plum = C("5b2a5e"), red = C("ff6b6b"), ink = C("4a2f3d"), paperHead = C("a8324f"), muted = C("b5adbd"), primary = C("d63f7c") } };
    public static Skin Now = All[0]; public static string Id { get { return Now.id; } } public static bool Kawaii { get { return Now.id == "kawaii"; } }
    /// Called after the style changed: the workshop rebuilds its decoration, the interface its colours.
    public static event Action Changed;
    public static Skin Get(string id) { return All.Find(s => s.id == id) ?? All[0]; }
    public static void Set(string id) { var s = Get(id); if (s == Now) return; Now = s; UI.Restyle(); if (Changed != null) Changed(); }
    /// The name over the door.
    public static string Shop { get { return Kawaii ? "Oficina Kawaii" : "Oficina do Vovô"; } }
    /// Rich text colour of the accent, for "<color=" + Look.Tag + ">".
    public static string Tag { get { return "#" + ColorUtility.ToHtmlStringRGB(Now.accent.gamma); } }

    // ---------- where the saves live
    static string home; /// Copies that were played before the game was renamed keep their old folder; nothing is moved or copied.
    public static string Home { get { if (home != null) return home; string now = Application.persistentDataPath; try { var low = Path.GetDirectoryName(Path.GetDirectoryName(now)); var old = Path.Combine(low, "Oficina Kawaii", "Oficina Kawaii"); if (Directory.Exists(Path.Combine(old, "perfis")) && !Directory.Exists(Path.Combine(now, "perfis"))) now = old; } catch (Exception e) { Debug.LogWarning(e.Message); } return home = now; } }
    [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int RegOpenKeyEx(IntPtr k, string sub, int o, int access, out IntPtr h);
    [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int RegEnumValue(IntPtr h, int i, System.Text.StringBuilder name, ref int len, IntPtr r, out int type, byte[] data, ref int size);
    [System.Runtime.InteropServices.DllImport("advapi32.dll")] static extern int RegCloseKey(IntPtr h);
    /// The changed keys and the last profile were kept in the registry under the old name: read them once.
    public static void OldPrefs()
    {
        if (PlayerPrefs.HasKey("nome13")) return; PlayerPrefs.SetInt("nome13", 1); try { IntPtr h; if (RegOpenKeyEx(new IntPtr(unchecked((int)0x80000001)), "Software\\Oficina Kawaii\\Oficina Kawaii", 0, 0x20019, out h) != 0) return; for (int i = 0; i < 200; i++) { var n = new System.Text.StringBuilder(260); int l = 260, t, z = 8192; var b = new byte[z]; int e = RegEnumValue(h, i, n, ref l, IntPtr.Zero, out t, b, ref z); if (e == 259) break; if (e != 0) continue; var s = n.ToString(); int u = s.LastIndexOf("_h"); if (u < 0) continue; s = s.Substring(0, u); if (s == "teclas" && t == 3) PlayerPrefs.SetString(s, System.Text.Encoding.UTF8.GetString(b, 0, z).TrimEnd('\0')); else if ((s == "perfil" || s == "minimapa") && t == 4) PlayerPrefs.SetInt(s, BitConverter.ToInt32(b, 0)); } RegCloseKey(h); } catch (Exception e) { Debug.LogWarning(e.Message); }
    }
}
