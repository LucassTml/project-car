using System.Collections.Generic;
using UnityEngine;

/// Title menu, profiles, save slots, options, credits. The same screens are used from the pause menu.
public static class Menu
{
    enum S { Main, Profiles, NewProfile, Slots, Options, Credits } static S scr = S.Main; static float since; static bool saving, inGame; static string newName = ""; static int newAt, avatar, tab; static string ask; static System.Action yes; static Vector2 scroll; static string devTry = "", note = ""; static float noteT;
    static readonly string[] Avatars = { "hana", "akemi", "mika", "sakura", "luna", "yuki", "bia", "nina", "duda", "rafa", "aya", "malu", "iris", "jo" };
    static SaveGame.Profile[] profs; static SaveGame.SlotInfo[] slots; static Texture2D[] shots; static int slotsOf = -1;
    static void Go(S s) { scr = s; since = Time.unscaledTime; profs = null; slotsOf = -1; note = ""; }
    static void Ask(string q, System.Action a) { ask = q; yes = a; since = Time.unscaledTime; }
    static void Load() { if (profs == null) { profs = new SaveGame.Profile[SaveGame.Profiles]; for (int i = 0; i < profs.Length; i++) profs[i] = SaveGame.GetProfile(i); } }
    static void LoadSlots() { if (slotsOf == SaveGame.Cur && slots != null) return; slotsOf = SaveGame.Cur; slots = new SaveGame.SlotInfo[SaveGame.MaxSlot + 1]; shots = new Texture2D[SaveGame.MaxSlot + 1]; for (int k = 0; k <= SaveGame.MaxSlot; k++) { slots[k] = SaveGame.Info(SaveGame.Cur, k); if (slots[k] != null) shots[k] = SaveGame.Shot(SaveGame.Cur, k); } }
    static bool first = true;

    /// For automated screenshots.
    public static void TestScreen(int i, int t = 0) { Go((S)i); tab = t; }
    // ---------- title ----------
    public static void Title()
    {
        if (!Boot.Ready) return; inGame = false; if (first) { first = false; int last = PlayerPrefs.GetInt("perfil", -1); if (SaveGame.P == null && last >= 0) { SaveGame.Use(last); if (SaveGame.P == null) SaveGame.Cur = -1; } since = Time.unscaledTime; }
        UI.Img(new Rect(-400, 0, 1500, 1080), "fade", new Color(.13f, .04f, .16f, .86f)); if (scr != S.Main) UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.12f, .05f, .15f, .55f)); Petals();
        if (Boot.Trouble != null) { note = Boot.Trouble; noteT = Time.unscaledTime + 8; Boot.Trouble = null; }
        if (scr == S.Main) Main(); else Sub(); Dialog(); if (note != "" && Time.unscaledTime < noteT) { float w = UI.Width(note, UI.Bold) + 60; UI.Panel(new Rect(960 - w / 2, 984, w, 60)); UI.T(new Rect(960 - w / 2, 984, w, 58), note, UI.Bold, 22, TextAnchor.MiddleCenter, UI.Yellow); }
    }
    static void Main()
    {
        float t = Time.unscaledTime, k = UI.Pop(since, .5f); var L = UI.Pic("logo"); float w = 690, h = w * L.height / L.width; var m = GUI.matrix; UI.Img(new Rect(70 - (1 - k) * 200, 34 + Mathf.Sin(t * 1.4f) * 7, w, h), L); UI.T(new Rect(128, 366, 620, 36), "Meu verão com graxa até o cotovelo", UI.Hand, 31, TextAnchor.MiddleLeft, Kit.Hex("ffe3b8"));
        bool has = SaveGame.P != null; int last = has ? SaveGame.P.last : -1; bool can = has && last >= 0 && SaveGame.Info(SaveGame.Cur, last) != null; float y = 410; int n = 0;
        System.Func<string, string, bool, float, bool> B = (txt, ic, prim, hh) => { float kk = Mathf.Clamp01(UI.Pop(since + n * .05f, .4f)); float hv = UI.Hover(new Rect(120, y, 440, hh)); bool r = UI.Button(new Rect(120 - (1 - kk) * 320 + hv * 14, y, 440, hh), txt, prim, true, ic, prim ? 30 : 25); y += hh + 11; n++; return r; };
        if (ask != null) GUI.enabled = false;
        if (can && B("Continuar", "play_arrow", true, 78)) { SaveGame.Slot = last; Boot.I.Begin(true); return; }
        if (B(has ? "Novo jogo" : "Jogar", has ? "auto_awesome" : "play_arrow", !can, can ? 60 : 78)) { if (!has) Go(S.Profiles); else if (SaveGame.Info(SaveGame.Cur, 0) != null) Ask("Começar do zero? O salvamento automático deste perfil será trocado pelo jogo novo. Os outros espaços ficam como estão.", Fresh); else Fresh(); }
        if (has && B("Carregar", "folder_open", false, 60)) { saving = false; Go(S.Slots); }
        if (B("Modo criativo", "auto_fix_high", false, 60)) { Creative.Start_(); return; } if (B("Perfis", "people", false, 60)) Go(S.Profiles); if (B("Opções", "tune", false, 60)) Go(S.Options); if (B("Créditos", "favorite", false, 60)) Go(S.Credits); if (B("Sair", "logout", false, 60)) Application.Quit(); GUI.enabled = true;
        if (has) { var r = new Rect(1470, 40, 400, 112); UI.Soft(r); var f = Girl.Portrait(SaveGame.P.avatar); UI.Img(new Rect(r.x + 10, r.y - 14, 124, 124), f); UI.T(new Rect(r.x + 146, r.y + 14, 240, 40), SaveGame.P.name, UI.H3, 27, null, UI.Cream); UI.T(new Rect(r.x + 146, r.y + 54, 240, 30), Played(SaveGame.P.played) + " de jogo", UI.Small); if (UI.Hit(r)) Go(S.Profiles); }
        UI.T(new Rect(1500, 1040, 390, 26), "versão 3.0  ·  feito com graxa e carinho", UI.Tiny, 16, TextAnchor.MiddleRight);
    }
    static void Fresh() { SaveGame.Slot = 0; Boot.I.Begin(false); }
    static string Played(float s) { int m = (int)(s / 60); return m < 60 ? m + " min" : m / 60 + " h " + (m % 60).ToString("00"); }

    struct Petal { public float x, y, s, r, v, p; } static Petal[] pet;
    static void Petals()
    {
        if (Event.current.type != EventType.Repaint) return; if (pet == null) { pet = new Petal[34]; for (int i = 0; i < pet.Length; i++) pet[i] = new Petal { x = Random.Range(-200f, 2100), y = Random.Range(0f, 1080), s = Random.Range(10f, 26), r = Random.Range(0, 360), v = Random.Range(24f, 60), p = Random.Range(0, 9f) }; }
        float dt = Time.unscaledDeltaTime, t = Time.unscaledTime; for (int i = 0; i < pet.Length; i++) { var q = pet[i]; q.y += q.v * dt; q.x += (18 + Mathf.Sin(t + q.p) * 34) * dt; q.r += (30 + q.s) * dt; if (q.y > 1100) { q.y = -30; q.x = Random.Range(-300f, 1900); } pet[i] = q; var m = GUI.matrix; GUIUtility.RotateAroundPivot(q.r, GUI.matrix.MultiplyPoint(new Vector3(q.x, q.y))); float sq = .45f + .55f * Mathf.Abs(Mathf.Sin(t * .9f + q.p)); UI.Img(new Rect(q.x - q.s / 2, q.y - q.s * sq / 2, q.s, q.s * sq), "petal", i % 3 == 0 ? new Color(1, .84f, .3f, .85f) : new Color(1, .68f, .82f, .8f)); GUI.matrix = m; }
    }

    // ---------- sub screens ----------
    static Rect W(float w, float h) { float k = UI.Pop(since); GUI.color = new Color(1, 1, 1, k); return new Rect(960 - w / 2, 540 - h / 2 + (1 - k) * 50, w, h); }
    static void Head(Rect r, string title, string icon) { UI.Panel(r); UI.Chip(new Rect(r.x + 28, r.y + 22, 62, 62), UI.Pink, 20); UI.Icon(new Rect(r.x + 28, r.y + 22, 62, 62), icon, Color.white, 40); UI.T(new Rect(r.x + 106, r.y + 22, 900, 62), title, UI.H2, 38, TextAnchor.MiddleLeft); }
    static bool Back(Rect r) { bool b = UI.Button(new Rect(r.xMax - 210, r.y + 26, 180, 54), "Voltar", false, true, "arrow_back"); if (Input.GetKeyDown(KeyCode.Escape) && !inGame && ask == null) b = true; return b; }
    static void Sub() { if (ask != null) GUI.enabled = false; switch (scr) { case S.Profiles: ProfilesS(); break; case S.NewProfile: NewP(); break; case S.Slots: SlotsS(); break; case S.Options: Options(); break; case S.Credits: Credits(); break; } GUI.enabled = true; GUI.color = Color.white; }
    static void Dialog()
    {
        if (ask == null) return; UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.08f, .02f, .1f, .6f)); var r = new Rect(560, 380, 800, 320); UI.CreamPanel(r); UI.Img(new Rect(r.x + 36, r.y + 40, 60, 60), "heart", UI.Pink); UI.T(new Rect(r.x + 120, r.y + 34, 640, 180), ask, UI.Paper, 25, TextAnchor.MiddleLeft); if (UI.Button(new Rect(r.x + 130, r.yMax - 92, 260, 62), "Sim", true, true, "check")) { var a = yes; ask = null; a(); return; } if (UI.Button(new Rect(r.x + 410, r.yMax - 92, 260, 62), "Não", false, true, "close") || Input.GetKeyDown(KeyCode.Escape)) ask = null;
    }
    static void ProfilesS()
    {
        Load(); var r = W(1500, 820); Head(r, "Quem vai jogar?", "people"); if (Back(r)) { Go(S.Main); return; }
        for (int i = 0; i < profs.Length; i++)
        {
            var c = new Rect(r.x + 40 + i % 3 * 478, r.y + 118 + i / 3 * 340, 460, 316); var p = profs[i]; float h = UI.Hover(c); UI.Slot(c, h > .4f || i == SaveGame.Cur); if (p == null) { UI.Icon(new Rect(c.x, c.y + 70, c.width, 110), "add_circle", new Color(1, .5f, .71f, .55f + h * .45f), 84); UI.T(new Rect(c.x, c.y + 184, c.width, 40), "Novo perfil", UI.Bold, 24, TextAnchor.MiddleCenter); if (UI.Hit(c)) { newAt = i; newName = ""; avatar = i % Avatars.Length; Go(S.NewProfile); return; } continue; }
            GUI.BeginGroup(new Rect(c.x, c.y, 220, c.height)); UI.Img(new Rect(-20, 40 - h * 8, 250, 250), Girl.Portrait(p.avatar)); GUI.EndGroup(); UI.T(new Rect(c.x + 220, c.y + 30, 230, 44), p.name, UI.H3, 29, null, UI.Cream); UI.T(new Rect(c.x + 220, c.y + 76, 230, 90), Played(p.played) + " de jogo\nDesde " + p.created, UI.Small); var inf = p.last >= 0 ? SaveGame.Info(i, p.last) : null; if (inf != null) UI.T(new Rect(c.x + 220, c.y + 138, 230, 60), "Dia " + inf.day + "  ·  " + inf.jobs + " consertos", UI.Small, 18, null, UI.Yellow);
            if (UI.Button(new Rect(c.x + 220, c.yMax - 76, 156, 54), i == SaveGame.Cur ? "Em uso" : "Usar", true, true, "check")) { SaveGame.Use(i); Go(S.Main); return; } if (UI.Button(new Rect(c.x + 386, c.yMax - 76, 54, 54), "", false, true, "delete")) { int q = i; Ask("Apagar o perfil \"" + p.name + "\" e todos os jogos salvos dele?", () => { SaveGame.DeleteProfile(q); Go(S.Profiles); }); }
        }
    }
    static void NewP()
    {
        var r = W(1240, 760); Head(r, "Novo perfil", "face"); if (Back(r)) { Go(S.Profiles); return; } var big = Girl.Portrait(Avatars[avatar]); UI.Img(new Rect(r.x + 20, r.y + 230, 480, 480), "soft", new Color(1, .5f, .72f, .5f)); UI.Img(new Rect(r.x + 40, r.y + 250, 440, 440), big); UI.T(new Rect(r.x + 60, r.y + 110, 1100, 34), "Seu nome", UI.Bold); newName = UI.Field(new Rect(r.x + 60, r.y + 150, 1120, 60), newName, 18, "Digite aqui..."); UI.T(new Rect(r.x + 520, r.y + 236, 600, 34), "Seu retrato", UI.Bold);
        for (int i = 0; i < Avatars.Length; i++) { var q = new Rect(r.x + 520 + i % 5 * 134, r.y + 278 + i / 5 * 128, 122, 118); UI.Slot(q, i == avatar || UI.Hover(q) > .3f); UI.Img(new Rect(q.x + 4, q.y + 2, 114, 114), Girl.Portrait(Avatars[i])); if (UI.Hit(q)) avatar = i; }
        if (UI.Button(new Rect(r.x + 520, r.yMax - 94, 660, 68), "Criar perfil", true, newName.Trim().Length > 0, "check")) { SaveGame.Create(newAt, newName.Trim(), Avatars[avatar]); Go(S.Main); }
    }
    static void SlotsS()
    {
        LoadSlots(); var r = W(1680, 860); Head(r, saving ? "Salvar jogo" : "Carregar jogo", saving ? "save" : "folder_open"); if (Back(r)) { Go(S.Main); return; }
        for (int k = 0; k <= SaveGame.MaxSlot; k++)
        {
            var c = new Rect(r.x + 36 + k % 5 * 324, r.y + 116 + k / 5 * 362, 308, 344); var s = slots[k]; bool dis = saving && k == 0; float h = dis ? 0 : UI.Hover(c); UI.Slot(c, h > .4f); var im = new Rect(c.x + 12, c.y + 12, 284, 160); if (s != null && shots[k]) UI.Img(im, shots[k], null, ScaleMode.ScaleAndCrop); else { UI.Chip(im, new Color(1, 1, 1, .05f), 14); UI.Icon(im, k == 0 ? "autorenew" : "add_photo_alternate", new Color(1, .5f, .71f, .5f), 60); }
            UI.Chip(new Rect(im.x + 8, im.y + 8, k == 0 ? 126 : 44, 32), k == 0 ? UI.Blue : UI.Pink, 12); UI.T(new Rect(im.x + 8, im.y + 7, k == 0 ? 126 : 44, 32), k == 0 ? "Automático" : k.ToString(), UI.Bold, 18, TextAnchor.MiddleCenter, k == 0 ? UI.Dark : Color.white);
            if (s != null) { UI.T(new Rect(c.x + 18, c.y + 180, 274, 30), s.title, UI.Bold, 20, null, UI.Cream); UI.T(new Rect(c.x + 18, c.y + 210, 274, 60), "Dia " + s.day + "  ·  " + Game.Brl(s.money) + "\n" + s.when, UI.Small, 17); } else UI.T(new Rect(c.x + 18, c.y + 196, 274, 40), "Vazio", UI.Small, 20, TextAnchor.UpperCenter);
            int q = k; var b = new Rect(c.x + 14, c.yMax - 62, s != null && k > 0 ? 216 : 280, 48);
            if (saving) { if (!dis && UI.Button(b, s == null ? "Salvar aqui" : "Substituir", s == null, true, "save", 19)) { System.Action a = () => { bool ok = SaveGame.SaveTo(q); slotsOf = -1; note = ok ? "Jogo salvo!" : "Não foi possível salvar."; noteT = Time.unscaledTime + 3; if (ok) Sfx.Play("cash", .5f); }; if (s == null) a(); else Ask("Substituir o jogo salvo no espaço " + q + "?", a); } }
            else if (s != null && UI.Button(b, "Carregar", true, true, "play_arrow", 19)) { System.Action a = () => { SaveGame.Slot = q; if (inGame) Boot.Restart(Boot.Go.Load); else Boot.I.Begin(true); scr = S.Main; }; if (inGame) Ask("Carregar este jogo? O que não foi salvo agora se perde.", a); else { a(); return; } }
            if (s != null && k > 0 && UI.Button(new Rect(c.xMax - 62, c.yMax - 62, 48, 48), "", false, true, "delete")) Ask("Apagar o jogo salvo no espaço " + q + "?", () => { SaveGame.DeleteSlot(SaveGame.Cur, q); slotsOf = -1; });
        }
        if (inGame && note != "" && Time.unscaledTime < noteT) UI.T(new Rect(r.x + 600, r.y + 24, 760, 60), note, UI.Bold, 26, TextAnchor.MiddleRight, UI.Green);
    }
    static float oy; static Rect or;
    static Rect Row(string name, string icon, string help = null) { var q = new Rect(or.x + 40, oy, or.width - 80, 62); UI.Slot(q, UI.Hover(q) > .3f); UI.Icon(new Rect(q.x + 14, q.y, 44, q.height), icon, UI.Pink, 30); UI.T(new Rect(q.x + 70, q.y, 480, q.height - 2), help == null ? name : name + "   <size=16><color=#b9a6c6>" + help + "</color></size>", UI.Bold, 22, TextAnchor.MiddleLeft); oy += 70; return new Rect(q.x + 600, q.y, q.width - 624, q.height); }
    static float SliderRow(string n, string ic, float v, float a, float b, System.Func<float, string> f) { var q = Row(n, ic); v = UI.Slider(new Rect(q.x + 20, q.y, q.width - 140, q.height), v, a, b); UI.T(new Rect(q.xMax - 96, q.y, 96, q.height), f(v), UI.Bold, 20, TextAnchor.MiddleRight, UI.Yellow); return v; }
    static bool ToggleRow(string n, string ic, bool v, string help = null) { var q = Row(n, ic, help); return UI.Toggle(new Rect(q.xMax - 70, q.y, 70, q.height), v); }
    static int PickRow(string n, string ic, string[] o, int v) { var q = Row(n, ic); float w = q.width / o.Length; for (int i = 0; i < o.Length; i++) if (UI.Button(new Rect(q.x + i * w + 4, q.y + 9, w - 8, 44), o[i], i == v, true, null, 18)) v = i; return v; }
    static Resolution[] ress; static int resI = -1; static readonly int[] Caps = { 0, 60, 120, 144, 240 };
    static string Pct(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
    static void Options()
    {
        var r = W(1360, 880); Head(r, "Opções", "tune"); if (Back(r)) { Settings.Save(); Go(S.Main); return; } or = r; tab = UI.Tabs(new Rect(r.x + 40, r.y + 104, r.width - 80, 62), new[] { "Imagem", "Som", "Jogo", "Controles", "Dev" }, tab, new[] { "wb_sunny", "volume_up", "sports_esports", "keyboard", "code" }); oy = r.y + 186;
        if (tab == 0)
        {
            int q = PickRow("Qualidade", "auto_awesome", new[] { "Baixa", "Média", "Alta", "Ultra" }, Settings.Quality); if (q != Settings.Quality) Settings.Quality = q; int fs = PickRow("Tela", "fullscreen", new[] { "Janela", "Tela cheia" }, Settings.Fullscreen); if (fs != Settings.Fullscreen) Settings.Fullscreen = fs;
            { if (ress == null) { var l = new List<Resolution>(); foreach (var x in Screen.resolutions) if (l.FindIndex(z => z.width == x.width && z.height == x.height) < 0 && x.width >= 1024) l.Add(x); ress = l.ToArray(); } var c = Row("Resolução", "aspect_ratio"); UI.T(new Rect(c.x + 60, c.y, c.width - 120, c.height), Settings.ResText, UI.Bold, 21, TextAnchor.MiddleCenter, UI.Yellow); int d = UI.Button(new Rect(c.x + 4, c.y + 9, 50, 44), "", false, ress.Length > 0, "chevron_left") ? -1 : UI.Button(new Rect(c.xMax - 54, c.y + 9, 50, 44), "", false, ress.Length > 0, "chevron_right") ? 1 : 0; if (d != 0) { resI = Mathf.Clamp(resI + d, -1, ress.Length - 1); if (resI < 0) Settings.Resolution(0, 0); else Settings.Resolution(ress[resI].width, ress[resI].height); } }
            bool vs = ToggleRow("Sincronizar com o monitor", "sync", Settings.VSync, "imagem sem cortes"); if (vs != Settings.VSync) Settings.VSync = vs; if (!Settings.VSync) { int c = PickRow("Limite de quadros", "speed", new[] { "Livre", "60", "120", "144", "240" }, Mathf.Max(0, System.Array.IndexOf(Caps, Settings.FpsCap))); if (Caps[c] != Settings.FpsCap) Settings.FpsCap = Caps[c]; } bool mi = ToggleRow("Reflexo nos retrovisores", "flip", Settings.Mirrors); if (mi != Settings.Mirrors) Settings.Mirrors = mi; bool bl = ToggleRow("Desfoque de movimento", "blur_on", Settings.Blur); if (bl != Settings.Blur) Settings.Blur = bl;
            Settings.Bright = SliderRow("Brilho", "brightness_6", Settings.Bright, .5f, 1.5f, Pct); Settings.ShowFps = ToggleRow("Mostrar FPS", "timer", Settings.ShowFps);
        }
        else if (tab == 1) { float m = SliderRow("Volume geral", "volume_up", Settings.Master, 0, 1, Pct); if (Mathf.Abs(m - Settings.Master) > .001f) Settings.Master = m; Settings.Music = SliderRow("Música", "music_note", Settings.Music, 0, 1, Pct); Settings.SfxVol = SliderRow("Efeitos", "build", Settings.SfxVol, 0, 1, Pct); Settings.Voice = SliderRow("Vozes", "record_voice_over", Settings.Voice, 0, 1, Pct); Settings.Subtitles = ToggleRow("Legendas", "subtitles", Settings.Subtitles); }
        else if (tab == 2) { Settings.Sens = SliderRow("Sensibilidade do mouse", "mouse", Settings.Sens, .2f, 3, v => v.ToString("F1")); Settings.InvertY = ToggleRow("Inverter mouse na vertical", "swap_vert", Settings.InvertY); Settings.Fov = SliderRow("Campo de visão", "visibility", Settings.Fov, 55, 95, v => v.ToString("F0") + "°"); Settings.HeadBob = ToggleRow("Balanço ao andar", "directions_walk", Settings.HeadBob); Settings.TorqueHelp = ToggleRow("Mostrar o torque certo", "build", Settings.TorqueHelp, "faixa verde no mostrador"); Settings.Hints = ToggleRow("Dicas na tela", "lightbulb", Settings.Hints, "teclas e lembretes"); oy += 16; if (UI.Button(new Rect(r.x + 40, oy, 420, 56), "Restaurar padrões", false, true, "restart_alt")) Ask("Voltar todas as opções para o padrão?", Settings.Reset); }
        else if (tab == 3) Controls(new Rect(r.x + 50, r.y + 190, r.width - 100, 660));
        else { UI.T(new Rect(r.x + 50, oy, 1200, 70), Dev.On ? "Modo desenvolvedor ligado. No jogo, aperte F1 para abrir as ferramentas." : "Área de testes: criar carros, peças e pessoas, mudar dinheiro, hora e muito mais. Precisa da senha.", UI.Label); oy += 80; if (!Dev.On) { devTry = UI.Field(new Rect(r.x + 50, oy, 520, 60), devTry, 24, "Senha", true); if (UI.Button(new Rect(r.x + 590, oy, 240, 60), "Entrar", true, true, "lock_open") || Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return) { if (!Dev.Unlock(devTry)) { Sfx.Play("error"); note = "Senha errada."; noteT = Time.unscaledTime + 3; } devTry = ""; } } else if (UI.Button(new Rect(r.x + 50, oy, 360, 60), "Desligar", false, true, "lock")) Dev.On = false; }
    }
    static readonly string[] Keys = { "W A S D|Andar", "Shift|Correr", "Ctrl|Agachar", "Espaço|Pular", "E|Usar, conversar, entrar no carro", "LMB|Encaixar a peça / apertar com a chave", "RMB|Zoom / segure para jogar longe / afrouxar", "X|Segure para achar peças soltas", "Tab|Mapa da região", "G|Soltar com cuidado", "Q|Abrir caixa", "1|Mãos", "2|Chave de torque", "3|Chave de fenda (roda do mouse regula)", "4|Lanterna (ou F)", "B|Manual do Vovô", "J|Caderno: objetivos e amizades", "V|Câmera em primeira / terceira pessoa", "P|Modo foto", "Esc|Pausa", "I|Ignição (no carro)", "K|Segure para dar partida (no carro)", "R|Marcha para cima (no carro)", "F|Marcha para baixo (no carro)", "T|Câmbio automático liga/desliga", "Espaço|Freio de mão (no carro)", "L|Faróis", "H|Buzina", "M|Rádio", "Z|Seta (X: direita)", "N|Limpador", "G|Duas vezes: chamar o guincho (no carro)", "Shift|Nitro, se tiver (no carro)", "Y|Painel (modo criativo)" };
    static void Controls(Rect r) { for (int i = 0; i < Keys.Length; i++) { var k = Keys[i].Split('|'); float x = r.x + i / 17 * (r.width / 2 + 10), y = r.y + i % 17 * 38.5f; float w = 0; if (k[0] == "W A S D") foreach (var c in k[0].Split(' ')) w += UI.Key(x + w, y, c, 34) + 4; else w = UI.Key(x, y, k[0], 34); UI.T(new Rect(x + Mathf.Max(w + 12, 100), y, 520, 34), k[1], UI.Label, 20, TextAnchor.MiddleLeft); } }
    static void Credits()
    {
        var r = W(1200, 800); Head(r, "Créditos", "favorite"); if (Back(r)) { Go(S.Main); return; } var ta = Resources.Load<TextAsset>("Text/creditos"); string t = ta ? ta.text : ""; float h = UI.Height(t, UI.Label, 1070); scroll = GUI.BeginScrollView(new Rect(r.x + 50, r.y + 110, 1110, 650), scroll, new Rect(0, 0, 1070, h + 20)); GUI.Label(new Rect(0, 0, 1070, h), t, UI.Label); GUI.EndScrollView();
    }

    // ---------- pause ----------
    static bool wasPaused; public static void ResetPause() { scr = S.Main; ask = null; }
    public static void Pause()
    {
        inGame = true; if (scr == S.Profiles || scr == S.NewProfile) scr = S.Main; UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.1f, .03f, .13f, .62f)); if (scr != S.Main) { Sub(); Dialog(); return; }
        var r = W(620, 760); UI.Panel(r); UI.T(new Rect(r.x, r.y + 30, r.width, 60), "Pausa pro cafezinho", UI.H2, 38, TextAnchor.MiddleCenter); UI.Icon(new Rect(r.center.x - 40, r.y + 92, 80, 70), "local_cafe", UI.Pink, 58); if (ask != null) GUI.enabled = false; float y = r.y + 176; System.Func<string, string, bool, bool> B = (t, ic, p) => { bool b = UI.Button(new Rect(r.x + 70, y, r.width - 140, 72), t, p, true, ic, 25); y += 86; return b; };
        if (B("Voltar ao jogo", "play_arrow", true)) Game.I.paused = false; if (B("Salvar", "save", false)) { saving = true; Go(S.Slots); } if (B("Carregar", "folder_open", false)) { saving = false; Go(S.Slots); } if (B("Opções", "tune", false)) Go(S.Options); if (B("Menu principal", "home", false)) Ask("Voltar ao menu? O jogo será salvo no espaço automático antes.", () => { SaveGame.SaveTo(0); Game.I.paused = false; first = true; Go(S.Main); Boot.Restart(Boot.Go.Menu); }); if (B("Salvar e sair", "logout", false)) Ask("Salvar no espaço automático e fechar o jogo?", () => { SaveGame.SaveTo(0); Settings.Save(); Application.Quit(); }); GUI.enabled = true; GUI.color = Color.white; Dialog();
    }
    /// Esc inside a pause sub-screen goes back one step instead of closing everything.
    public static bool EscBack() { if (ask != null) { ask = null; return true; } if (scr != S.Main) { Settings.Save(); Go(S.Main); return true; } return false; }
}
