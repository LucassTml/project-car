using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Keys chosen by the player. The game keeps asking for its own keys (E, Tab, ...); here each of them is turned into the key the player wants, separately on foot and at the wheel. Hints on the screen follow.
public static class Binds
{
    public class Row { public char ctx; /* a always, p on foot, c at the wheel */ public KeyCode key; public string text; } public static readonly List<Row> Rows = new List<Row>();
    static readonly Dictionary<KeyCode, KeyCode> foot = new Dictionary<KeyCode, KeyCode>(), car = new Dictionary<KeyCode, KeyCode>(); static readonly HashSet<KeyCode> takenF = new HashSet<KeyCode>(), takenC = new HashSet<KeyCode>(); public static bool Any { get; private set; } static bool loaded;
    static void R(char c, KeyCode k, string t) { Rows.Add(new Row { ctx = c, key = k, text = t }); }
    static Binds()
    {
        R('a', KeyCode.W, "Para a frente / acelerar"); R('a', KeyCode.S, "Para trás / frear"); R('a', KeyCode.A, "Para a esquerda"); R('a', KeyCode.D, "Para a direita"); R('a', KeyCode.E, "Usar, conversar, entrar e sair"); R('a', KeyCode.Tab, "Mapa"); R('a', KeyCode.B, "Manual do Vovô"); R('a', KeyCode.J, "Caderno"); R('a', KeyCode.P, "Modo foto"); R('a', KeyCode.V, "Câmera em terceira pessoa"); R('a', KeyCode.U, "Segure: mouse no mapa pequeno");
        R('p', KeyCode.LeftShift, "Correr"); R('p', KeyCode.LeftControl, "Agachar"); R('p', KeyCode.Space, "Pular"); R('p', KeyCode.X, "Segure: achar peças soltas"); R('p', KeyCode.G, "Soltar com cuidado"); R('p', KeyCode.Q, "Abrir caixa"); R('p', KeyCode.F, "Lanterna"); R('p', KeyCode.N, "Bloco de anotações"); R('p', KeyCode.T, "Pedir dica"); R('p', KeyCode.C, "Atender o telefone");
        R('c', KeyCode.I, "Chave: liga e desliga"); R('c', KeyCode.K, "Segure: partida"); R('c', KeyCode.R, "Marcha para cima"); R('c', KeyCode.F, "Marcha para baixo"); R('c', KeyCode.T, "Câmbio automático"); R('c', KeyCode.C, "Freio de mão"); R('c', KeyCode.Space, "Freio de mão rápido"); R('c', KeyCode.L, "Faróis (segure: neblina)"); R('c', KeyCode.Q, "Farol alto"); R('c', KeyCode.H, "Buzina"); R('c', KeyCode.M, "Rádio (segure: desliga)"); R('c', KeyCode.Z, "Seta para a esquerda"); R('c', KeyCode.X, "Seta para a direita"); R('c', KeyCode.N, "Limpador"); R('c', KeyCode.LeftAlt, "Segure: olhar em volta"); R('c', KeyCode.LeftShift, "Nitro"); R('c', KeyCode.G, "Duas vezes: guincho"); R('c', KeyCode.Backspace, "Desvirar o carro");
    }
    static Dictionary<KeyCode, KeyCode> Of(char c) { return c == 'c' ? car : foot; }
    static bool AtWheel { get { var g = Game.I; return g && g.player && g.player.Driving; } }
    /// The real key for a key of the game, None when that key now does something else.
    public static KeyCode Real(KeyCode k) { if (!loaded) Load(); if (!Any || UI.Typing) return k; bool c = AtWheel; KeyCode v; if ((c ? car : foot).TryGetValue(k, out v)) return v; return (c ? takenC : takenF).Contains(k) ? KeyCode.None : k; }
    public static KeyCode Get(Row r) { if (!loaded) Load(); KeyCode v; return Of(r.ctx).TryGetValue(r.key, out v) ? v : r.key; }
    static bool Meets(Row a, Row b) { return a.ctx == 'a' || b.ctx == 'a' || a.ctx == b.ctx; }
    /// Gives a row a new key. Whoever had that key gets the old one, so nothing is ever without a key.
    public static string Set(Row r, KeyCode k)
    {
        if (k == KeyCode.Escape || k == KeyCode.None || k >= KeyCode.Mouse0 && k <= KeyCode.Mouse1 || k >= KeyCode.F1 && k <= KeyCode.F15 || k >= KeyCode.Alpha1 && k <= KeyCode.Alpha9 || k >= KeyCode.JoystickButton0) return "Essa tecla não pode ser usada aqui."; var old = Get(r); if (old == k) return null; string moved = null; foreach (var o in Rows) if (o != r && Meets(o, r) && Get(o) == k) { Put(o, old); moved = o.text; } Put(r, k); Save(); return moved != null ? "\"" + Lang.T(moved) + "\" agora usa " + Name(old) + "." : "";
    }
    static void Put(Row r, KeyCode k) { if (r.ctx != 'c') { if (k == r.key) foot.Remove(r.key); else foot[r.key] = k; } if (r.ctx != 'p') { if (k == r.key) car.Remove(r.key); else car[r.key] = k; } Taken(); }
    static void Taken() { takenF.Clear(); takenC.Clear(); foreach (var v in foot.Values) if (!foot.ContainsKey(v)) takenF.Add(v); foreach (var v in car.Values) if (!car.ContainsKey(v)) takenC.Add(v); Any = foot.Count + car.Count > 0; UI.ForgetPrompts(); }
    public static void Reset() { foot.Clear(); car.Clear(); Taken(); Save(); }
    static void Save() { PlayerPrefs.SetString("teclas", string.Join(";", foot.Select(x => "p" + (int)x.Key + "=" + (int)x.Value).Concat(car.Select(x => "c" + (int)x.Key + "=" + (int)x.Value)))); }
    static void Load() { loaded = true; if (Settings.Testing) return; foreach (var t in PlayerPrefs.GetString("teclas", "").Split(';')) { var q = t.Split('='); int a, b; if (t.Length > 3 && q.Length == 2 && int.TryParse(q[0].Substring(1), out a) && int.TryParse(q[1], out b)) Of(t[0])[(KeyCode)a] = (KeyCode)b; } Taken(); }

    // ---------- names for hints
    static readonly Dictionary<string, KeyCode> words = new Dictionary<string, KeyCode> { { "Shift", KeyCode.LeftShift }, { "Ctrl", KeyCode.LeftControl }, { "Alt", KeyCode.LeftAlt }, { "Espaço", KeyCode.Space }, { "Space", KeyCode.Space }, { "Tab", KeyCode.Tab }, { "Backspace", KeyCode.Backspace } };
    /// What is written on a key cap: the player's own key for the game's key.
    public static string Cap(string s) { if (!Any || s == null) return s; KeyCode k; if (!words.TryGetValue(s, out k)) { if (s.Length != 1 || s[0] < 'A' || s[0] > 'Z') return s; k = KeyCode.A + (s[0] - 'A'); } var v = Real(k); return v == k || v == KeyCode.None ? s : Name(v); }
    public static string Name(KeyCode k)
    {
        if (k >= KeyCode.A && k <= KeyCode.Z) return ((char)('A' + (k - KeyCode.A))).ToString(); switch (k) { case KeyCode.Space: return "Espaço"; case KeyCode.LeftShift: return "Shift"; case KeyCode.RightShift: return "Shift dir."; case KeyCode.LeftControl: return "Ctrl"; case KeyCode.RightControl: return "Ctrl dir."; case KeyCode.LeftAlt: return "Alt"; case KeyCode.RightAlt: case KeyCode.AltGr: return "AltGr"; case KeyCode.Return: return "Enter"; case KeyCode.KeypadEnter: return "Enter num."; case KeyCode.UpArrow: return "↑"; case KeyCode.DownArrow: return "↓"; case KeyCode.LeftArrow: return "←"; case KeyCode.RightArrow: return "→"; case KeyCode.CapsLock: return "Caps"; case KeyCode.Mouse2: return "Roda"; case KeyCode.Mouse3: return "Mouse 4"; case KeyCode.Mouse4: return "Mouse 5"; case KeyCode.Comma: return ","; case KeyCode.Period: return "."; case KeyCode.Slash: return "/"; case KeyCode.Semicolon: return ";"; case KeyCode.Quote: return "'"; case KeyCode.Minus: return "-"; case KeyCode.Equals: return "="; case KeyCode.LeftBracket: return "["; case KeyCode.RightBracket: return "]"; case KeyCode.Backslash: return "\\"; case KeyCode.BackQuote: return "`"; case KeyCode.Alpha0: return "0"; }
        if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9) return "Num " + (k - KeyCode.Keypad0); return k.ToString();
    }

    // ---------- the page in the options
    static Row wait; static string note = ""; static float noteT; static int waitF; public static bool Waiting { get { return wait != null; } }
    static readonly KeyCode[] all = ((KeyCode[])Enum.GetValues(typeof(KeyCode))).Where(k => k > 0 && k < KeyCode.JoystickButton0).Distinct().ToArray();
    public static void Page(Rect r)
    {
        if (wait != null && Time.frameCount > waitF && Event.current.type == EventType.Repaint) foreach (var k in all) if (UnityEngine.Input.GetKeyDown(k)) { if (k != KeyCode.Escape && k != KeyCode.Mouse0) { var s = Set(wait, k); note = s ?? ""; noteT = Time.unscaledTime + 5; Sfx.Play(s != null && s.StartsWith("Essa") ? "error" : "tick"); } wait = null; closed = Time.frameCount; break; }
        float w = r.width / 3; char[] c = { 'a', 'p', 'c' }; string[] h = { "Sempre", "A pé", "Ao volante" }; for (int j = 0; j < 3; j++)
        {
            float x = r.x + j * w, y = r.y; UI.T(new Rect(x, y, w, 30), h[j].ToUpper(), UI.H3, 22, TextAnchor.MiddleLeft, UI.Pink); y += 36; foreach (var q in Rows) { if (q.ctx != c[j]) continue; var b = new Rect(x, y, w - 18, 29); bool me = wait == q, own = Get(q) != q.key; float hv = UI.Hover(b); UI.Rect(b, new Color(1, 1, 1, me ? .16f : .03f + .07f * hv)); var kr = new Rect(x + 3, y + 2, 96, 25); UI.Rect(kr, me ? UI.Pink : new Color(.14f, .12f, .17f, 1)); UI.T(kr, me ? "..." : Name(Get(q)), UI.Bold, 16, TextAnchor.MiddleCenter, me ? UI.Dark : own ? UI.Yellow : UI.Cream); UI.T(new Rect(x + 108, y, w - 130, 28), q.text, UI.Label, 17, TextAnchor.MiddleLeft); if (wait == null && UI.Hit(b)) { wait = q; waitF = Time.frameCount + 1; note = ""; } y += 31; }
        }
        UI.T(new Rect(r.x, r.yMax - 46, r.width - 330, 40), wait != null ? "Aperte a tecla nova para \"" + Lang.T(wait.text) + "\" (Esc cancela)" : Time.unscaledTime < noteT && note != "" ? note : "Clique numa linha para trocar a tecla. Mouse, números e F1 a F12 são fixos.", UI.Label, 19, TextAnchor.MiddleLeft, wait != null ? UI.Yellow : UI.Cream); if (UI.Button(new Rect(r.xMax - 310, r.yMax - 52, 300, 48), "Voltar ao padrão", false, Any, "restart_alt", 20)) { Reset(); wait = null; note = "Teclas como antes."; noteT = Time.unscaledTime + 4; }
    }
    static int closed = -9; /// Esc that only ended the waiting must not close the menu too.
    public static bool Busy { get { return wait != null || Time.frameCount - closed < 3; } }
}
