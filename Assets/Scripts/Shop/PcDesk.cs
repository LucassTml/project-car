using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Sitting down at the shop PC: the chair turns, Hana sits, the screen fills the view; and back again. The panel itself is ComputerPanel.
[DefaultExecutionOrder(210)]
public class DeskSeat : MonoBehaviour, IPanel, IEscape
{
    public static DeskSeat I; public Transform chair; public Vector3 screen; Vector3 home; float homeYaw, k, chairK, turnT; bool sitting, up; float squeak;
    public static void Make(Transform chair, Vector3 screen) { var d = I = chair.gameObject.AddComponent<DeskSeat>(); d.chair = chair; d.screen = screen; d.home = chair.localPosition; d.homeYaw = chair.localEulerAngles.y; }
    public void Sit() { var p = Game.I.player; if (p.held) { Game.I.Say("Largue isso primeiro [G]."); return; } if (sitting) return; sitting = true; up = false; k = 0; Game.I.Open(this); Hud.Hide = true; Sfx.At("spring", chair.position, .25f, .8f); if (p.body) p.body.SetHidden(true); }
    public void Draw() { if (k >= 1 && sitting) { sitting = false; up = true; Hud.Hide = false; Game.I.Open(new ComputerPanel()); } }
    public bool OnEscape() { return false; } public void OnClose() { if (sitting) { sitting = false; Hud.Hide = false; } }
    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime; bool at = sitting || up && Game.I.panel is ComputerPanel; if (up && !at) up = false; float o = k; k = Mathf.MoveTowards(k, at ? 1 : 0, dt / (at ? 1.15f : .7f)); if (o > .98f && k <= .98f) Sfx.At("spring", chair.position, .2f, .9f);
        // the chair rolls back and turns to her, then slides to the desk with her on it
        float s = Mathf.SmoothStep(0, 1, k), open = Mathf.Sin(Mathf.Clamp01(k * 1.25f) * Mathf.PI); chair.localPosition = home + new Vector3(-.10f * open, 0, -.34f * open - .06f * s); chair.localRotation = Quaternion.Euler(0, homeYaw + Mathf.Lerp(0, 180 - homeYaw, s) - 66 * open, 0);
        if (k <= 0 || !Game.I || !Game.I.player || Game.I.player.Driving) return; var cam = Game.I.player.cam; Vector3 a = cam.transform.position, seat = new Vector3(screen.x - .01f, screen.y + .07f, screen.z - .62f); var look = Quaternion.LookRotation(screen - seat); float dip = Mathf.Sin(s * Mathf.PI) * .07f, turn = Mathf.Sin(s * Mathf.PI) * 9;
        // round the left side of the chair, never through its back
        Vector3 side = new Vector3(screen.x - .78f, screen.y + .36f, screen.z - .74f), m1 = Vector3.Lerp(a, side, s), m2 = Vector3.Lerp(side, seat, s); cam.transform.position = Vector3.Lerp(m1, m2, s) + Vector3.down * dip; cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, Mathf.SmoothStep(0, 1, Mathf.Clamp01(k * 1.15f))) * Quaternion.Euler(0, 0, -turn * .35f); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 25, Mathf.SmoothStep(0, 1, Mathf.Clamp01(k * 1.3f - .3f)));
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reg() { SelfTest.Do["desk"] = () => { Game.I.player.Teleport(new Vector3(6.6f, .1f, 19.4f), 40); I.Sit(); }; }
}

/// The small programs of the PC: to-do list, music, calculator, wallpaper, waste basket. What the player sets here is saved with the game.
public static partial class PcDesk
{
    [Serializable] class Item { public string t = ""; public bool done; } [Serializable] class S { public List<Item> list = new List<Item>(); public int wall; public string song = ""; public bool saver = true, pin; public List<string> bin; }
    static S s = new S(); static Vector2 sc; static readonly Color Ink = Kit.Hex("1b1b1b"), Grey = Kit.Hex("5e5b50");
    public static void Persist() { SaveGame.Register("pc", () => JsonUtility.ToJson(s), js => { s = js != null ? JsonUtility.FromJson<S>(js) : new S(); Jukebox.Pc(string.IsNullOrEmpty(s.song) ? null : s.song); }); }

    // ---------- wallpaper
    static readonly string[] Walls = { "Colina|", "Mika|mika", "Akemi|akemi", "Hana|hana", "Sakura|sakura", "Luna|luna", "Yuki|yuki", "Nina|nina", "Grafite|#33363c", "Rosa|#f0a8c6", "Azul|#3a6ea5" };
    public static void Wall(Rect S_)
    {
        var w = Walls[Mathf.Clamp(s.wall, 0, Walls.Length - 1)].Split('|')[1]; if (w == "") { UI.Img(S_, "xp_wall"); return; } if (w[0] == '#') { UI.Rect(S_, Kit.Hex(w.Substring(1))); return; } var t = Girl.Poster(w, 0); if (!t) { UI.Img(S_, "xp_wall"); return; }
        UI.Rect(S_, Kit.Hex("2a1f33")); GUI.BeginGroup(S_); float h = S_.height, pw = h * t.width / t.height; for (float x = S_.width - pw; x > -pw; x -= pw) UI.Img(new Rect(x, 0, pw, h), t, x > S_.width - pw - 1 ? Color.white : new Color(.45f, .4f, .5f)); GUI.EndGroup();
    }
    public static void Look(Rect W)
    {
        ComputerPanel.T(new Rect(W.x + 18, W.y + 12, 600, 30), "Escolha o papel de parede", 19, Ink, TextAnchor.UpperLeft, true); for (int i = 0; i < Walls.Length; i++)
        {
            var q = Walls[i].Split('|'); var r = new Rect(W.x + 18 + i % 4 * 178, W.y + 50 + i / 4 * 154, 168, 144); ComputerPanel.P(r, UI.Hover(r) > .3f ? "card_h" : "card"); if (i == s.wall) UI.Rect(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Kit.Hex("bcd4f6")); var im = new Rect(r.x + 9, r.y + 9, 150, 96); if (q[1] == "") UI.Img(im, "xp_wall"); else if (q[1][0] == '#') UI.Rect(im, Kit.Hex(q[1].Substring(1))); else { var t = Girl.Poster(q[1], 0); if (t) UI.Img(im, t, null, ScaleMode.ScaleAndCrop); }
            ComputerPanel.T(new Rect(r.x, r.y + 108, r.width, 30), q[0], 17, Ink, TextAnchor.MiddleCenter); if (UI.Hit(r)) { s.wall = i; Sfx.Play("xp_ding", .5f); }
        }
        s.saver = ComputerPanel.Check(new Rect(W.x + 18, W.yMax - 46, 420, 32), s.saver, "Proteção de tela depois de 1 minuto parado");
    }

    // ---------- to-do list
    static float noteH = 60; static GUIStyle noteSt; static GUIStyle NoteSt { get { return noteSt ?? (noteSt = new GUIStyle(UI.Label) { fontSize = 18, wordWrap = true, alignment = TextAnchor.UpperLeft, padding = new RectOffset(8, 8, 7, 5), normal = { textColor = Ink }, hover = { textColor = Ink } }); } }
    public static void Notes(Rect W)
    {
        ComputerPanel.T(new Rect(W.x + 12, W.y + 4, 700, 30), "Arquivo   Editar   Formatar   Exibir   Ajuda", 17, Ink, TextAnchor.MiddleLeft); var p = new Rect(W.x + 8, W.y + 38, W.width - 16, W.height - 104); ComputerPanel.P(p, "field"); sc = GUI.BeginScrollView(new Rect(p.x + 4, p.y + 4, p.width - 8, p.height - 8), sc, new Rect(0, 0, p.width - 30, noteH)); float y = 4;
        for (int i = 0; i < s.list.Count; i++) { var it = s.list[i]; float ih = Mathf.Max(36, TextBox.Tall(it.t, p.width - 122, NoteSt) + 4); it.done = ComputerPanel.Check(new Rect(8, y + 4, 30, 30), it.done, ""); var nr = new Rect(44, y, p.width - 122, ih); ComputerPanel.P(nr, "field"); it.t = TextBox.Do("nota" + i, nr, it.t, 400, NoteSt, false); if (it.t == "") ComputerPanel.T(new Rect(52, y, 400, 36), "Escreva um lembrete...", 17, Kit.Hex("9a9a9a"), TextAnchor.MiddleLeft); if (it.done) UI.Rect(new Rect(54, y + 18, Mathf.Min(p.width - 140, ComputerPanel.Wide(it.t, 18)), 2), Grey); if (ComputerPanel.Btn(new Rect(p.width - 70, y + 1, 36, 34), "", false, true, 16, "close")) { s.list.RemoveAt(i); TextBox.Blur(); break; } y += ih + 4; }
        if (Event.current.type == EventType.Repaint) noteH = y + 10;
        if (s.list.Count == 0) ComputerPanel.T(new Rect(0, 90, p.width - 30, 60), "Nada para lembrar.\nQue vida boa.", 19, Grey, TextAnchor.UpperCenter); GUI.EndScrollView(); if (ComputerPanel.Btn(new Rect(W.x + 8, W.yMax - 54, 220, 42), "Novo lembrete", true, s.list.Count < 30, 18, "add")) { s.list.Add(new Item()); sc.y = 9999; } if (ComputerPanel.Btn(new Rect(W.x + 240, W.yMax - 54, 230, 42), "Apagar os feitos", false, s.list.Any(x => x.done), 18, "delete")) s.list.RemoveAll(x => x.done);
    }

    // ---------- music
    static string[] songs_; static string[] Songs { get { return songs_ ?? (songs_ = Radio.Songs.GroupBy(x => x.file).Select(g => g.First()).Select(x => x.file + "|" + x.title + (x.by != "" ? "  (" + x.by + ")" : "")).ToArray()); } }
    static void Play(int i) { i = (i + Songs.Length) % Songs.Length; s.song = Songs[i].Split('|')[0]; Jukebox.Pc(s.song); }
    public static void Player(Rect W)
    {
        int at = Array.FindIndex(Songs, x => x.StartsWith(s.song + "|")); if (s.song == "") at = -1; float t = Jukebox.I ? Jukebox.I.PcTime : -1; UI.Rect(new Rect(W.x, W.y, W.width, W.height), Kit.Hex("2b2b38")); var d = new Rect(W.x + 12, W.y + 12, W.width - 24, 120); UI.Rect(d, Kit.Hex("0c120c")); var g = Kit.Hex("5dff7a"); ComputerPanel.T(new Rect(d.x + 14, d.y + 8, d.width - 180, 30), at < 0 ? "KAWAIIAMP  -  pronto" : Songs[at].Split('|')[1], 21, g, TextAnchor.UpperLeft, true); ComputerPanel.T(new Rect(d.xMax - 160, d.y + 8, 146, 30), t < 0 ? "--:--" : ((int)t / 60).ToString("00") + ":" + ((int)t % 60).ToString("00"), 21, g, TextAnchor.UpperRight, true);
        for (int i = 0; i < 34; i++) { float h = t < 0 ? 3 : 6 + 52 * Mathf.PerlinNoise(i * .37f, t * 2.6f) * (1 - i * .016f); for (float y = 0; y < h; y += 7) UI.Rect(new Rect(d.x + 14 + i * 13, d.yMax - 14 - y, 10, 5), Color.Lerp(g, Kit.Hex("ffd84d"), y / 60)); } if (at >= 0 && t >= 0) UI.Rect(new Rect(d.x, d.yMax - 4, d.width * Mathf.Clamp01(t / Jukebox.I.PcLen), 4), Kit.Hex("ff7fb8"));
        float bx = W.x + 12, by = d.yMax + 10; if (ComputerPanel.Btn(new Rect(bx, by, 60, 40), "", false, true, 16, "skip_previous")) Play(at - 1); if (ComputerPanel.Btn(new Rect(bx + 66, by, 130, 40), at < 0 ? "Tocar" : "Parar", true, true, 18, at < 0 ? "play_arrow" : "stop")) { if (at < 0) Play(0); else { s.song = ""; Jukebox.Pc(null); } } if (ComputerPanel.Btn(new Rect(bx + 202, by, 60, 40), "", false, true, 16, "skip_next")) Play(at + 1); ComputerPanel.T(new Rect(bx + 280, by, W.width - 300, 40), "Toca dentro da oficina.", 16, Kit.Hex("b9b9c9"), TextAnchor.MiddleLeft);
        var L = new Rect(W.x + 12, by + 52, W.width - 24, W.yMax - by - 64); UI.Rect(L, Kit.Hex("0c120c")); sm = GUI.BeginScrollView(L, sm, new Rect(0, 0, L.width - 22, Songs.Length * 32)); for (int i = 0; i < Songs.Length; i++) { var r = new Rect(0, i * 32, L.width - 22, 32); if (i == at) UI.Rect(r, Kit.Hex("1e3f8a")); else if (UI.Hover(r) > .3f) UI.Rect(r, new Color(1, 1, 1, .08f)); ComputerPanel.T(new Rect(12, r.y, r.width, 32), (i + 1) + ". " + Songs[i].Split('|')[1], 18, i == at ? Color.white : g, TextAnchor.MiddleLeft); if (UI.Hit(r, false)) Play(i); } GUI.EndScrollView();
    }
    static Vector2 sm;

    // ---------- calculator
    static string num = "0"; static double acc; static char op = ' '; static bool fresh = true;
    public static void Calc(Rect W)
    {
        var d = new Rect(W.x + 14, W.y + 14, W.width - 28, 56); ComputerPanel.P(d, "field"); ComputerPanel.T(new Rect(d.x, d.y, d.width - 12, d.height), num.Replace('.', ','), 30, Ink, TextAnchor.MiddleRight, true); string k = "789/456*123-0.=+"; float w = (W.width - 28 - 18) / 4, h = 58; for (int i = 0; i < 16; i++) { char c = k[i]; if (ComputerPanel.Btn(new Rect(W.x + 14 + i % 4 * (w + 6), W.y + 84 + i / 4 * (h + 6), w, h), c == '*' ? "×" : c == '/' ? "÷" : c == '.' ? "," : c.ToString(), c == '=', true, 24)) Press(c); } if (ComputerPanel.Btn(new Rect(W.x + 14, W.y + 84 + 4 * (h + 6), W.width - 28, 44), "Limpar", false, true, 18)) { num = "0"; acc = 0; op = ' '; fresh = true; }
        if (ComputerPanel.Btn(new Rect(W.x + 14, W.y + 134 + 4 * (h + 6), W.width - 28, 44), "Quanto eu tenho?", false, true, 18)) { num = Game.I.money.ToString("F2", System.Globalization.CultureInfo.InvariantCulture); fresh = true; }
    }
    static void Press(char c)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture; if (char.IsDigit(c) || c == '.') { if (fresh) { num = c == '.' ? "0." : c.ToString(); fresh = false; } else if (num.Length < 14 && !(c == '.' && num.Contains("."))) num = num == "0" && c != '.' ? c.ToString() : num + c; return; }
        double v; double.TryParse(num, System.Globalization.NumberStyles.Any, ci, out v); if (!fresh || op == ' ') { acc = op == '+' ? acc + v : op == '-' ? acc - v : op == '*' ? acc * v : op == '/' ? v == 0 ? 0 : acc / v : v; } if (op == '/' && v == 0) { num = "0"; Sfx.Play("xp_error"); Game.I.Say("Dividir por zero dá prejuízo."); } else num = Math.Round(acc, 4).ToString(ci); op = c == '=' ? ' ' : c; fresh = true;
    }
    public static string CalcText { get { return num; } } public static int TestCount { get { return s.list.Count; } } public static string TestCalc(string keys) { num = "0"; acc = 0; op = ' '; fresh = true; foreach (char c in keys) Press(c); return num; }

    // ---------- waste basket
    static readonly string[] Junk = { "manual_do_som_NAO_LER.txt|Era o manual. Você leu mesmo assim.", "foto_borrada_do_dedo.jpg|É o dedo do vovô. De novo. Ele nunca achou a câmera certa.", "dieta_segunda_feira.doc|Começa na próxima segunda. Todas elas.", "orcamento_final_v7_AGORA_VAI.xls|A soma está errada desde a versão 2.", "toque_celular_sapo.mp3|Croac. Ainda dá saudade.", "caramelo_no_sofa.bmp|Prova do crime. Restaurada.", "senha_do_wifi.txt|vovo1978. Não conte para a vizinha. Ela já sabe." };
    public static void Bin(Rect W)
    {
        if (s.bin == null || s.bin.Count == 0 && !emptied) s.bin = Junk.Select(x => x.Split('|')[0]).ToList(); if (s.bin.Count == 0) { ComputerPanel.T(new Rect(W.x, W.y + 150, W.width, 40), "A lixeira está limpa. Que orgulho.", 20, Grey, TextAnchor.MiddleCenter); return; }
        for (int i = 0; i < s.bin.Count; i++) { var r = new Rect(W.x + 12, W.y + 12 + i * 46, W.width - 24, 42); if (UI.Hover(r) > .3f) UI.Rect(r, Kit.Hex("dbe7fb")); UI.Icon(new Rect(r.x + 4, r.y, 36, 42), "insert_drive_file", Kit.Hex("7a8aa8"), 26); ComputerPanel.T(new Rect(r.x + 46, r.y, r.width - 180, 42), s.bin[i], 18, Ink, TextAnchor.MiddleLeft); if (ComputerPanel.Btn(new Rect(r.xMax - 126, r.y + 4, 122, 34), "Abrir", false, true, 16)) { var j = Junk.FirstOrDefault(x => x.StartsWith(s.bin[i])); if (j != null) { said = j.Split('|')[1]; Sfx.Play("xp_ding", .5f); } } }
        if (said != null) ComputerPanel.T(new Rect(W.x + 16, W.yMax - 104, W.width - 32, 44), said, 18, Kit.Hex("0a246a"), TextAnchor.MiddleLeft); if (ComputerPanel.Btn(new Rect(W.x + 12, W.yMax - 54, 220, 42), "Esvaziar a lixeira", true, true, 18, "delete")) { s.bin.Clear(); emptied = true; said = null; Sfx.Play("paper"); }
    }
    static bool emptied; static string said;

    // ---------- screen saver: hearts and spanners bounce over a black screen
    static float still; static Vector2 lastM; public static bool Saver(Rect S_)
    {
        var m = (Vector2)Input.mousePosition; if (Event.current.type == EventType.Repaint) { if ((m - lastM).sqrMagnitude > 4 || Input.anyKey) still = 0; else still += Time.unscaledDeltaTime; lastM = m; } if (!s.saver || still < 60) return false; UI.Rect(S_, Color.black); float t = Time.unscaledTime; string[] ic = { "favorite", "build", "directions_car", "pets", "star" }; for (int i = 0; i < 10; i++) { float x = Mathf.PingPong(t * (60 + i * 13) + i * 210, S_.width - 90), y = Mathf.PingPong(t * (48 + i * 9) + i * 130, S_.height - 90); UI.Icon(new Rect(S_.x + x, S_.y + y, 90, 90), ic[i % 5], Color.HSVToRGB(Mathf.Repeat(t * .05f + i * .1f, 1), .55f, 1), 60); } return true;
    }
}
