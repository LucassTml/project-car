using System.Collections.Generic;
using UnityEngine;

/// Title menu, profiles, save slots, options, credits. The same screens are used from the pause menu.
public static class Menu
{
    enum S { Main, Profiles, NewProfile, Slots, Options, Credits, CreativeP, Update, News, Level, Feats } static S scr = S.Main; static float since; static bool saving, inGame; static string newName = ""; static int newAt, avatar, tab; static string ask; static System.Action yes; static Vector2 scroll; static string devTry = "", note = ""; static float noteT;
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
        UI.Img(new Rect(-500, 0, 1500, 1080), "fade", new Color(.05f, .03f, .07f, .94f)); if (scr != S.Main) UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.05f, .035f, .07f, .6f)); Petals();
        if (Boot.Trouble != null) { note = Boot.Trouble; noteT = Time.unscaledTime + 8; Boot.Trouble = null; }
        if (scr == S.Main) Main(); else Sub(); Dialog(); if (note != "" && Time.unscaledTime < noteT) { float w = UI.Width(note, UI.Bold) + 60; UI.Panel(new Rect(960 - w / 2, 984, w, 60)); UI.T(new Rect(960 - w / 2, 984, w, 58), note, UI.Bold, 22, TextAnchor.MiddleCenter, UI.Yellow); }
    }
    static void Main()
    {
        float k = UI.Pop(since, .5f); var L = UI.Pic("logo"); float w = 640, h = w * L.height / L.width; UI.Img(new Rect(92 - (1 - k) * 60, 58, w, h), L, new Color(1, 1, 1, k));
        bool has = SaveGame.P != null; int last = has ? SaveGame.P.last : -1; bool can = has && last >= 0 && SaveGame.Info(SaveGame.Cur, last) != null; float y = 392; int n = 0; UI.Rect(new Rect(128, y - 6, 1.5f, 10 * 58), new Color(1, 1, 1, .16f));
        // a plain list with an index mark, like the menu of an old car stereo
        System.Func<string, string, bool, float, bool> B = (txt, ic, prim, hh) => { float kk = Mathf.Clamp01(UI.Pop(since + n * .045f, .35f)); var q = new Rect(128, y, 520, 58); float hv = UI.Hover(q, ask == null); if (hv > 0) UI.Rect(new Rect(q.x, q.y, q.width * hv, q.height), new Color(1, 1, 1, .055f)); UI.Rect(new Rect(q.x, q.y + 8, prim ? 4 : 1.5f + 2.5f * hv, q.height - 16), prim || hv > .1f ? UI.Pink : new Color(1, 1, 1, .2f)); UI.T(new Rect(q.x + 26 + hv * 10 - (1 - kk) * 40, q.y - 2, 460, q.height), txt.ToUpper(), UI.H2, prim ? 42 : 36, TextAnchor.MiddleLeft, new Color(1, 1, 1, kk) * Color.Lerp(prim ? Color.white : UI.Cream * .93f, Color.white, hv)); if (hv > .02f) UI.Icon(new Rect(q.xMax - 58, q.y, 40, q.height), ic, new Color(1, .43f, .66f, hv), 26); y += 58; n++; return ask == null && UI.Hit(q); };
        if (ask != null) GUI.enabled = false;
        if (can && B("Continuar", "play_arrow", true, 78)) { SaveGame.Slot = last; Boot.I.Begin(true); return; }
        if (B(has ? "Novo jogo" : "Jogar", has ? "auto_awesome" : "play_arrow", !can, can ? 60 : 78)) { if (!has) Go(S.Profiles); else if (SaveGame.Info(SaveGame.Cur, 0) != null) Ask("Começar do zero? O salvamento automático deste perfil será trocado pelo jogo novo. Os outros espaços ficam como estão.", Fresh); else Fresh(); }
        if (has && B("Carregar", "folder_open", false, 60)) { saving = false; Go(S.Slots); }
        if (B("Modo criativo", "auto_fix_high", false, 60)) { Go(S.CreativeP); return; } if (B("Perfis", "people", false, 60)) Go(S.Profiles); if (B("Opções", "tune", false, 60)) Go(S.Options); if (B(Updater.News ? "Atualizar para a " + Updater.I.next.version : "Atualizar", "sync", false, 60)) { Go(S.Update); if (Updater.I && !Updater.News) Updater.I.Ask(); } if (B("Novidades", "new_releases", false, 60)) Go(S.News); if (has && B("Conquistas", "emoji_events", false, 60)) Go(S.Feats); if (B("Créditos", "favorite", false, 60)) Go(S.Credits); if (B("Sair", "logout", false, 60)) Application.Quit(); if (UI.Button(new Rect(128, 1014, 250, 46), Lang.En ? "Português" : "English", false, true, "translate")) { Settings.Language = Lang.En ? 0 : 1; Settings.Save(); } GUI.enabled = true;
        if (has) { var r = new Rect(1470, 40, 400, 112); UI.Soft(r); var f = Girl.Portrait(SaveGame.P.avatar); UI.Img(new Rect(r.x + 10, r.y - 14, 124, 124), f); UI.T(new Rect(r.x + 146, r.y + 14, 240, 40), SaveGame.P.name, UI.H3, 27, null, UI.Cream); UI.T(new Rect(r.x + 146, r.y + 54, 240, 30), Played(SaveGame.P.played) + " de jogo", UI.Small); if (UI.Hit(r)) Go(S.Profiles); }
        UI.T(new Rect(1500, 1040, 390, 26), "versão " + Updater.Version + "  ·  feito com graxa e carinho", UI.Tiny, 16, TextAnchor.MiddleRight);
    }
    static void Fresh() { Go(S.Level); }
    /// Four ways to play, one click starts the game.
    static void LevelS()
    {
        var r = W(1240, 760); Head(r, "Dificuldade", "tune"); if (Back(r)) { Go(S.Main); return; } for (int i = 0; i < Dif.All.Length; i++) { var d = Dif.All[i]; var q = new Rect(r.x + 40, r.y + 116 + i * 138, r.width - 80, 124); float h = UI.Hover(q, ask == null); UI.Slot(q, h > .5f); UI.Rect(new Rect(q.x, q.y + 10, 4 + 3 * h, q.height - 20), d.id == 0 ? UI.Pink : new Color(1, 1, 1, .25f + .5f * h)); UI.Icon(new Rect(q.x + 28, q.y + 30, 64, 64), d.icon, Color.Lerp(UI.Cream, UI.Yellow, h), 44); UI.T(new Rect(q.x + 116, q.y + 14, 460, 44), d.name, UI.H2, 32, TextAnchor.MiddleLeft); UI.T(new Rect(q.x + 116, q.y + 58, 760, 54), d.text, UI.Label, 20, TextAnchor.UpperLeft, UI.Cream); UI.T(new Rect(q.xMax - 300, q.y + 16, 276, 92), "começa com " + Game.Brl(d.start).Replace(",00", "") + "\npagamento " + Pct(d.pay) + "\ntempo " + Pct(d.time), UI.Small, 18, TextAnchor.MiddleRight); if (ask == null && UI.Hit(q)) { Dif.Pending = d.id; SaveGame.Slot = 0; Boot.I.Begin(false); return; } }
        UI.T(new Rect(r.x + 44, r.yMax - 66, r.width - 80, 34), "Dá para mudar depois, em Opções > Jogo.", UI.Small, 18, TextAnchor.MiddleLeft);
    }
    static string Played(float s) { int m = (int)(s / 60); return m < 60 ? m + " min" : m / 60 + " h " + (m % 60).ToString("00"); }

    struct Petal { public float x, y, s, r, v, p; } static Petal[] pet;
    static void Petals()
    {
        if (Event.current.type != EventType.Repaint) return; if (pet == null) { pet = new Petal[16]; for (int i = 0; i < pet.Length; i++) pet[i] = new Petal { x = Random.Range(-200f, 2100), y = Random.Range(0f, 1080), s = Random.Range(10f, 26), r = Random.Range(0, 360), v = Random.Range(24f, 60), p = Random.Range(0, 9f) }; }
        float dt = Time.unscaledDeltaTime, t = Time.unscaledTime; for (int i = 0; i < pet.Length; i++) { var q = pet[i]; q.y += q.v * dt; q.x += (18 + Mathf.Sin(t + q.p) * 34) * dt; q.r += (30 + q.s) * dt; if (q.y > 1100) { q.y = -30; q.x = Random.Range(-300f, 1900); } pet[i] = q; var m = GUI.matrix; GUIUtility.RotateAroundPivot(q.r, GUI.matrix.MultiplyPoint(new Vector3(q.x, q.y))); float sq = .45f + .55f * Mathf.Abs(Mathf.Sin(t * .9f + q.p)); UI.Img(new Rect(q.x - q.s / 2, q.y - q.s * sq / 2, q.s, q.s * sq), "petal", i % 3 == 0 ? new Color(1, .84f, .3f, .85f) : new Color(1, .68f, .82f, .8f)); GUI.matrix = m; }
    }

    // ---------- sub screens ----------
    static Rect W(float w, float h) { float k = UI.Pop(since); GUI.color = new Color(1, 1, 1, k); return new Rect(960 - w / 2, 540 - h / 2 + (1 - k) * 50, w, h); }
    static void Head(Rect r, string title, string icon) { UI.Panel(r); UI.Icon(new Rect(r.x + 36, r.y + 28, 46, 50), icon, UI.Pink, 34); UI.T(new Rect(r.x + 92, r.y + 24, 900, 56), title.ToUpper(), UI.H2, 42, TextAnchor.MiddleLeft); UI.Rect(new Rect(r.x + 40, r.y + 90, r.width - 80, 1.5f), new Color(1, 1, 1, .14f)); }
    static bool Back(Rect r) { bool b = UI.Button(new Rect(r.xMax - 210, r.y + 26, 180, 54), "Voltar", false, true, "arrow_back"); if (Input.GetKeyDown(KeyCode.Escape) && !inGame && ask == null) b = true; return b; }
    static void Sub() { if (ask != null) GUI.enabled = false; switch (scr) { case S.Profiles: ProfilesS(); break; case S.NewProfile: NewP(); break; case S.Slots: SlotsS(); break; case S.Options: Options(); break; case S.Credits: Credits(); break; case S.Feats: FeatsPage(); break; case S.CreativeP: CreativeS(); break; case S.News: News(); break; case S.Level: LevelS(); break; case S.Update: { var r = W(1100, 620); Head(r, "Atualizar o jogo", "sync"); if (Back(r)) Go(S.Main); else if (Updater.I) Updater.I.Draw(r); } break; } GUI.enabled = true; GUI.color = Color.white; }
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
    /// Creative mode has its own five saves: garage, vehicles and money never mix with the story.
    static void CreativeS()
    {
        var r = W(1500, 560); Head(r, "Modo criativo", "auto_fix_high"); if (Back(r)) { Go(S.Main); return; } UI.T(new Rect(r.x + 40, r.y + 104, 1300, 34), "Tudo liberado, sem dinheiro e sem história. Cada garagem tem o seu próprio jogo salvo.", UI.Small, 21);
        for (int i = 0; i < Creative.Garages; i++)
        {
            var c = new Rect(r.x + 40 + i * 286, r.y + 156, 270, 364); var p = SaveGame.GetProfile(Creative.Base + i); var inf = p != null ? SaveGame.Info(Creative.Base + i, 0) : null; float h = UI.Hover(c); UI.Slot(c, h > .4f); var im = new Rect(c.x + 10, c.y + 10, 250, 150); Texture2D sh = null; if (inf != null && !cshots.TryGetValue(i, out sh)) cshots[i] = sh = SaveGame.Shot(Creative.Base + i, 0); if (sh) UI.Img(im, sh, null, ScaleMode.ScaleAndCrop); else { UI.Rect(im, new Color(1, 1, 1, .04f)); UI.Icon(im, "directions_car", new Color(1, .43f, .66f, .5f), 60); }
            UI.T(new Rect(c.x + 16, c.y + 172, 240, 38), "Garagem " + (i + 1), UI.H3, 30, null, UI.Cream); UI.T(new Rect(c.x + 16, c.y + 212, 240, 60), inf == null ? "Vazia" : Played(p.played) + " de jogo\n" + inf.when, UI.Small, 18); int q = i;
            if (UI.Button(new Rect(c.x + 12, c.yMax - 62, inf == null ? 246 : 186, 50), inf == null ? "Começar" : "Entrar", true, true, "play_arrow")) { cshots.Clear(); Creative.Start_(q); return; } if (inf != null && UI.Button(new Rect(c.xMax - 62, c.yMax - 62, 50, 50), "", false, true, "delete")) Ask("Esvaziar a garagem " + (q + 1) + "? Os veículos dela serão apagados.", () => { SaveGame.DeleteProfile(Creative.Base + q); cshots.Clear(); });
        }
    }
    static readonly Dictionary<int, Texture2D> cshots = new Dictionary<int, Texture2D>();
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
    static readonly float[] Scales = { .7f, .85f, 1, 1.3f, 1.5f, 2 }; static readonly Vector2[] optScroll = new Vector2[5]; static readonly float[] optH = { 1500, 0, 900, 0, 0 };
    static void Sec(string t) { oy += oy < 10 ? 0 : 14; UI.T(new Rect(or.x + 42, oy, 600, 34), t.ToUpper(), UI.H3, 24, TextAnchor.MiddleLeft, UI.Pink); oy += 38; }
    static int Auto(string n, string ic, string[] o, int v) { var a = new string[o.Length + 1]; a[0] = "Auto"; o.CopyTo(a, 1); return PickRow(n, ic, a, v + 1) - 1; }
    static float oy; static Rect or;
    static Rect Row(string name, string icon, string help = null) { var q = new Rect(or.x + 40, oy, or.width - 80, 56); float hv = UI.Hover(q); if (hv > 0) UI.Rect(q, new Color(1, 1, 1, .045f * hv)); UI.Rect(new Rect(q.x, q.yMax, q.width, 1), new Color(1, 1, 1, .09f)); UI.Icon(new Rect(q.x + 8, q.y, 40, q.height), icon, Color.Lerp(new Color(1, 1, 1, .5f), UI.Pink, hv), 25); UI.T(new Rect(q.x + 58, q.y, 520, q.height - 2), help == null ? name : name + "   <size=16><color=#b9a6c6>" + help + "</color></size>", UI.Bold, 22, TextAnchor.MiddleLeft); oy += 58; return new Rect(q.x + 600, q.y, q.width - 624, q.height); }
    static float SliderRow(string n, string ic, float v, float a, float b, System.Func<float, string> f) { var q = Row(n, ic); v = UI.Slider(new Rect(q.x + 20, q.y, q.width - 140, q.height), v, a, b); UI.T(new Rect(q.xMax - 96, q.y, 96, q.height), f(v), UI.Bold, 20, TextAnchor.MiddleRight, UI.Yellow); return v; }
    static bool ToggleRow(string n, string ic, bool v, string help = null) { var q = Row(n, ic, help); return UI.Toggle(new Rect(q.xMax - 70, q.y, 70, q.height), v); }
    static int PickRow(string n, string ic, string[] o, int v, string help = null) { var q = Row(n, ic, help); float w = q.width / o.Length; UI.Slot(new Rect(q.x, q.y + 8, q.width, 40)); for (int i = 0; i < o.Length; i++) { var b = new Rect(q.x + i * w, q.y + 8, w, 40); float h = UI.Hover(b); if (i == v) { UI.Rect(new Rect(b.x + 3, b.y + 3, b.width - 6, b.height - 6), new Color(1, .43f, .66f, .9f)); } else if (h > 0) UI.Rect(new Rect(b.x + 3, b.y + 3, b.width - 6, b.height - 6), new Color(1, 1, 1, .08f * h)); UI.T(b, o[i], UI.Btn, 20, TextAnchor.MiddleCenter, i == v ? UI.Dark : UI.Cream); if (UI.Hit(b)) v = i; } return v; }
    static Resolution[] ress; static int resI = -1; static readonly int[] Caps = { 0, 60, 120, 144, 240 };
    static string Pct(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
    static void Options()
    {
        var r = W(1360, 880); Head(r, "Opções", "tune"); if (Back(r)) { Settings.Save(); Go(S.Main); return; } or = r; tab = UI.Tabs(new Rect(r.x + 40, r.y + 104, r.width - 80, 62), new[] { "Imagem", "Som", "Jogo", "Controles", "Dev" }, tab, new[] { "wb_sunny", "volume_up", "sports_esports", "keyboard", "code" }); oy = r.y + 186;
        bool sc = tab == 0 || tab == 2; Rect full = or; if (sc) { var vw = new Rect(r.x, r.y + 180, r.width - 22, r.height - 206); optScroll[tab] = GUI.BeginScrollView(vw, optScroll[tab], new Rect(0, 0, vw.width - 24, optH[tab])); or = new Rect(0, 0, r.width - 30, r.height); oy = 4; }
        if (tab == 0)
        {
            Sec("Tela"); int fs = PickRow("Modo de tela", "fullscreen", new[] { "Janela", "Tela cheia" }, Settings.Fullscreen); if (fs != Settings.Fullscreen) Settings.Fullscreen = fs;
            { if (ress == null) { var l = new List<Resolution>(); foreach (var x in Screen.resolutions) if (l.FindIndex(z => z.width == x.width && z.height == x.height) < 0 && x.width >= 1024) l.Add(x); ress = l.ToArray(); } var c = Row("Resolução", "aspect_ratio"); UI.T(new Rect(c.x + 60, c.y, c.width - 120, c.height), Settings.ResText, UI.Bold, 21, TextAnchor.MiddleCenter, UI.Yellow); int d = UI.Button(new Rect(c.x + 4, c.y + 7, 50, 42), "", false, ress.Length > 0, "chevron_left") ? -1 : UI.Button(new Rect(c.xMax - 54, c.y + 7, 50, 42), "", false, ress.Length > 0, "chevron_right") ? 1 : 0; if (d != 0) { resI = Mathf.Clamp(resI + d, -1, ress.Length - 1); if (resI < 0) Settings.Resolution(0, 0); else Settings.Resolution(ress[resI].width, ress[resI].height); } }
            bool vs = ToggleRow("Sincronizar com o monitor", "sync", Settings.VSync, "imagem sem cortes"); if (vs != Settings.VSync) Settings.VSync = vs; if (!Settings.VSync) { int c = PickRow("Limite de quadros", "speed", new[] { "Livre", "60", "120", "144", "240" }, Mathf.Max(0, System.Array.IndexOf(Caps, Settings.FpsCap))); if (Caps[c] != Settings.FpsCap) Settings.FpsCap = Caps[c]; } Settings.Bright = SliderRow("Brilho", "brightness_6", Settings.Bright, .5f, 1.5f, Pct); Settings.ShowFps = ToggleRow("Mostrar FPS", "timer", Settings.ShowFps);
            Sec("Qualidade"); int q = PickRow("Qualidade geral", "auto_awesome", new[] { "Mínima", "Baixa", "Média", "Alta", "Ultra" }, Settings.Quality + 1, "Mínima é para PC fraco ou sem placa de vídeo") - 1; if (q != Settings.Quality) Settings.Quality = q;
            Settings.AA = PickRow("Suavizar serrilhado", "gradient", new[] { "Não", "FXAA", "SMAA", "TAA" }, Settings.AA, "TAA é o mais liso"); int si = 2; float bd = 9; for (int i = 0; i < Scales.Length; i++) if (Mathf.Abs(Scales[i] - Settings.Scale) < bd) { bd = Mathf.Abs(Scales[i] - Settings.Scale); si = i; } int sn = PickRow("Escala da imagem", "hd", new[] { "70%", "85%", "100%", "130%", "150%", "200%" }, si, "acima de 100% = mais nítido"); if (sn != si) Settings.Scale = Scales[sn]; Settings.Smooth = ToggleRow("Manter fluidez", "speed", Settings.Smooth, "diminui um pouco a imagem quando o PC não acompanha");
            { int s0 = Settings.Shadows, s1 = PickRow("Sombras", "contrast", new[] { "Auto", "Não", "Baixa", "Média", "Alta", "Ultra" }, s0 < 0 ? 0 : s0 == 4 ? 1 : s0 + 2); Settings.Shadows = s1 == 0 ? -1 : s1 == 1 ? 4 : s1 - 2; } Settings.Textures = Auto("Texturas", "texture", new[] { "Baixa", "Média", "Alta" }, Settings.Textures); Settings.View = Auto("Detalhe à distância", "landscape", new[] { "Perto", "Médio", "Longe" }, Settings.View); Settings.AO = Auto("Sombra de contato", "blur_circular", new[] { "Não", "Sim" }, Settings.AO); Settings.SSR = Auto("Reflexos no chão", "water", new[] { "Não", "Sim" }, Settings.SSR); Settings.MirrorQ = PickRow("Retrovisores", "flip", new[] { "Não", "Normal", "Alta" }, Settings.MirrorQ);
            Sec("Efeitos"); Settings.Bloom = ToggleRow("Brilho das luzes", "flare", Settings.Bloom); Settings.Vignette = ToggleRow("Bordas escuras", "vignette", Settings.Vignette); bool bl = ToggleRow("Desfoque de movimento", "blur_on", Settings.Blur); if (bl != Settings.Blur) Settings.Blur = bl;
        }
        else if (tab == 1) { float m = SliderRow("Volume geral", "volume_up", Settings.Master, 0, 1, Pct); if (Mathf.Abs(m - Settings.Master) > .001f) Settings.Master = m; Settings.Music = SliderRow("Música", "music_note", Settings.Music, 0, 1, Pct); Settings.RadioVol = SliderRow("Rádio", "radio", Settings.RadioVol, 0, 1.5f, Pct); Settings.SfxVol = SliderRow("Efeitos", "build", Settings.SfxVol, 0, 1, Pct); Settings.Ambient = SliderRow("Ambiente", "park", Settings.Ambient, 0, 1, Pct); Settings.Voice = SliderRow("Vozes", "record_voice_over", Settings.Voice, 0, 1, Pct); Settings.Subtitles = ToggleRow("Legendas", "subtitles", Settings.Subtitles); }
        else if (tab == 2) { int lg = PickRow("Idioma / Language", "translate", new[] { "Português", "English" }, Settings.Language); if (lg != Settings.Language) { Settings.Language = lg; Settings.Save(); } if (inGame && !Creative.On) { int di = System.Array.FindIndex(Dif.All, x => x.id == Dif.Now.id), dn = PickRow("Dificuldade deste jogo", "tune", System.Array.ConvertAll(Dif.All, x => x.name), di, "vale na hora"); if (dn != di) Dif.Set(Dif.All[dn].id); } Settings.Sens = SliderRow("Sensibilidade do mouse", "mouse", Settings.Sens, .2f, 3, v => v.ToString("F1")); Settings.InvertY = ToggleRow("Inverter mouse na vertical", "swap_vert", Settings.InvertY); Settings.Fov = SliderRow("Campo de visão", "visibility", Settings.Fov, 55, 95, v => v.ToString("F0") + "°"); Settings.SeatFov = SliderRow("Campo de visão ao volante", "directions_car", Settings.SeatFov, 45, 100, v => v.ToString("F0") + "°"); Settings.AutoGear = ToggleRow("Câmbio automático", "autorenew", Settings.AutoGear, "troca sozinho; segurar S freia e depois dá ré"); Settings.ShiftHint = ToggleRow("Dica de troca de marcha", "moving", Settings.ShiftHint, "no câmbio manual, avisa a hora de subir ou reduzir"); Settings.HeadBob = ToggleRow("Balanço ao andar", "directions_walk", Settings.HeadBob); Settings.Shake = SliderRow("Tremor do motor", "vibration", Settings.Shake, 0, 1.5f, Pct); Settings.TorqueHelp = ToggleRow("Mostrar o torque certo", "build", Settings.TorqueHelp, "faixa verde no mostrador"); Settings.Hints = ToggleRow("Dicas na tela", "lightbulb", Settings.Hints, "teclas e lembretes"); Settings.DriveHints = ToggleRow("Teclas ao dirigir", "keyboard", Settings.DriveHints, "lista discreta no canto"); oy += 16; if (UI.Button(new Rect(or.x + 40, oy, 420, 56), "Restaurar padrões", false, true, "restart_alt")) Ask("Voltar todas as opções para o padrão?", Settings.Reset); }
        else if (tab == 3)
        {
            padTab = PickRow("Mostrar", "sports_esports", new[] { "Teclado e mouse", "Controle" }, padTab); if (padTab == 0) Controls(new Rect(r.x + 50, oy + 14, r.width - 100, 600)); else
            {
                Row(Pad.Connected ? "Controle conectado" : "Nenhum controle encontrado", Pad.Connected ? "check_circle" : "info", Pad.Connected ? "é só começar a usar: as dicas da tela mudam sozinhas" : "ligue um controle de Xbox ou PlayStation, no cabo ou no Bluetooth"); Settings.PadSens = SliderRow("Velocidade do olhar", "open_with", Settings.PadSens, .3f, 2.5f, v => v.ToString("F1")); Settings.PadRumble = ToggleRow("Vibração", "vibration", Settings.PadRumble);
                for (int i = 0; i < Pad.Help.Length; i++) { var k = Pad.Help[i].Split('|'); float x = r.x + 50 + i / 10 * 640, y = oy + 18 + i % 10 * 40; UI.PadCap(new Rect(x, y, 62, 32), k[0]); UI.T(new Rect(x + 74, y, 560, 32), k[1], UI.Label, 19, TextAnchor.MiddleLeft); }
            }
        }
        else { UI.T(new Rect(r.x + 50, oy, 1200, 70), Dev.On ? "Modo desenvolvedor ligado. No jogo, aperte F1 para abrir as ferramentas." : "Área de testes: criar carros, peças e pessoas, mudar dinheiro, hora e muito mais. Precisa da senha.", UI.Label); oy += 80; if (!Dev.On) { devTry = UI.Field(new Rect(r.x + 50, oy, 520, 60), devTry, 24, "Senha", true); if (UI.Button(new Rect(r.x + 590, oy, 240, 60), "Entrar", true, true, "lock_open") || Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return) { if (!Dev.Unlock(devTry)) { Sfx.Play("error"); note = "Senha errada."; noteT = Time.unscaledTime + 3; } devTry = ""; } } else if (UI.Button(new Rect(r.x + 50, oy, 360, 60), "Desligar", false, true, "lock")) Dev.On = false; }
        if (sc) { optH[tab] = oy + 80; GUI.EndScrollView(); or = full; }
    }
    static readonly string[] Keys = { "W A S D|Andar", "Shift|Correr", "Ctrl|Agachar", "Espaço|Pular", "E|Usar, conversar, entrar no carro", "LMB|Encaixar a peça / apertar com a chave", "RMB|Zoom / segure para jogar longe / afrouxar", "X|Segure para achar peças soltas", "Tab|Mapa (funciona dirigindo; botão direito traça o caminho)", "G|Soltar com cuidado", "Q|Abrir caixa", "1|Mãos", "2|Chave de torque", "3|Chave de fenda (roda do mouse regula)", "4|Lanterna (ou F)", "B|Manual do Vovô", "J|Caderno: objetivos e amizades", "N|Bloco de anotações (a pé)", "V|Câmera em terceira pessoa (no carro)", "P|Modo foto", "Esc|Pausa", "I|Chave: liga e desliga (no carro)", "K|Segure para dar partida (no carro)", "R|Marcha para cima (no carro)", "F|Marcha para baixo (no carro)", "T|Câmbio automático liga/desliga", "C|Freio de mão: puxa e solta (no carro)", "Espaço|Freio de mão rápido (no carro)", "L|Lanterna, farol baixo, desliga (segure: neblina)", "Q|Farol alto / lampejar (no carro)", "H|Buzina", "Backspace|Desvirar o carro (de fora: segure E)", "M|Rádio (segure: desliga)", "Alt|Segure: olhar em volta ao volante", "U|Segure: mouse no mapa pequeno", "Z|Seta (X: direita)", "N|Limpador", "Roda|Aproxima a visão ao volante", "G|Duas vezes: chamar o guincho (no carro)", "Shift|Nitro, se tiver (no carro)", "Y|Painel (modo criativo)" };
    static void Controls(Rect r) { for (int i = 0; i < Keys.Length; i++) { var k = Keys[i].Split('|'); float x = r.x + i / 20 * (r.width / 2 + 10), y = r.y + i % 20 * 29.5f; float w = 0; if (k[0] == "W A S D") foreach (var c in k[0].Split(' ')) w += UI.RealKey(x + w, y, c, 28) + 4; else w = UI.RealKey(x, y, k[0], 28); UI.T(new Rect(x + Mathf.Max(w + 12, 100), y, 520, 28), k[1], UI.Label, 19, TextAnchor.MiddleLeft); } }
    static int padTab; public static void TestPad(int t) { padTab = t; }
    // ---------- what is new, version by version: the newest on top, scroll down for the older ones
    class Ver { public string v, date, title; public List<string> l = new List<string>(); } static List<Ver> vers; static Vector2 newsSc; static int newsAt;
    static void LoadNews()
    {
        if (vers != null) return; vers = new List<Ver>(); var ta = Resources.Load<TextAsset>("Text/novidades"); if (ta) foreach (var raw in ta.text.Split('\n')) { var t = raw.Trim(); if (t == "") continue; if (t[0] == '#') { var q = t.Substring(1).Split('|'); vers.Add(new Ver { v = q[0].Trim(), date = q.Length > 1 ? q[1].Trim() : "", title = q.Length > 2 ? q[2].Trim() : "" }); } else if (vers.Count > 0) vers[vers.Count - 1].l.Add(t.TrimStart('-', ' ')); }
        if (Updater.News && Updater.I.next != null && vers.FindIndex(x => x.v == Updater.I.next.version) < 0) { var x = new Ver { v = Updater.I.next.version, date = Updater.I.next.date, title = "Disponível para baixar" }; foreach (var t in (Updater.I.next.notes ?? "").Split('\n')) if (t.Trim() != "") x.l.Add(t.Trim().TrimStart('-', ' ')); vers.Insert(0, x); }
    }
    static void News()
    {
        LoadNews(); var r = W(1400, 880); Head(r, "Novidades", "new_releases"); if (Back(r)) { vers = null; Go(S.Main); return; } var hs = new float[vers.Count]; float tot = 0; for (int i = 0; i < vers.Count; i++) { float h = 74; foreach (var t in vers[i].l) h += UI.Height(t, UI.Label, 960) + 8; hs[i] = h + 26; tot += hs[i]; }
        // versions at the left: click to jump
        float top = 0; for (int i = 0; i < vers.Count; i++) { var q = new Rect(r.x + 40, r.y + 116 + i * 62, 200, 54); bool on = newsSc.y >= top - 4 && newsSc.y < top + hs[i] - 4; float hv = UI.Hover(q); UI.Slot(q, on || hv > .4f); UI.T(new Rect(q.x + 18, q.y, 100, 54), vers[i].v, UI.H3, 28, TextAnchor.MiddleLeft, on ? UI.Pink : UI.Cream); if (vers[i].v == Updater.Version) UI.T(new Rect(q.x + 80, q.y, 108, 54), "a sua", UI.Small, 17, TextAnchor.MiddleRight, UI.Yellow); if (UI.Hit(q)) newsSc.y = top; top += hs[i]; }
        var vw = new Rect(r.x + 270, r.y + 108, r.width - 300, r.height - 136); newsSc = GUI.BeginScrollView(vw, newsSc, new Rect(0, 0, vw.width - 24, tot + vw.height * .5f)); float y = 0; for (int i = 0; i < vers.Count; i++)
        {
            var v = vers[i]; if (y + hs[i] > newsSc.y && y < newsSc.y + vw.height) { UI.T(new Rect(0, y, 200, 56), v.v, UI.H1, 46, TextAnchor.MiddleLeft, UI.Pink); UI.T(new Rect(104, y + 4, 760, 50), v.title, UI.H3, 28, TextAnchor.MiddleLeft, UI.Cream); UI.T(new Rect(0, y + 6, 1060, 50), v.date, UI.Small, 18, TextAnchor.MiddleRight); UI.Rect(new Rect(0, y + 60, 1060, 1.5f), new Color(1, 1, 1, .16f)); float yy = y + 74; foreach (var t in v.l) { float h = UI.Height(t, UI.Label, 960); UI.Img(new Rect(8, yy + 9, 14, 14), "heart", UI.Pink); UI.L(new Rect(38, yy, 960, h), t, UI.Label); yy += h + 8; } } y += hs[i];
        }
        GUI.EndScrollView();
    }
    static void FeatsPage() { var r = W(1500, 900); Head(r, "Conquistas", "emoji_events"); if (Back(r)) { Go(S.Main); return; } Feats.Page(new Rect(r.x + 40, r.y + 104, r.width - 80, r.height - 134)); }
    static void Credits()
    {
        var r = W(1200, 800); Head(r, "Créditos", "favorite"); if (Back(r)) { Go(S.Main); return; } var ta = Resources.Load<TextAsset>("Text/creditos"); string t = ta ? ta.text : ""; float h = UI.Height(t, UI.Label, 1070); scroll = GUI.BeginScrollView(new Rect(r.x + 50, r.y + 110, 1110, 650), scroll, new Rect(0, 0, 1070, h + 20)); UI.L(new Rect(0, 0, 1070, h), t, UI.Label); GUI.EndScrollView();
    }

    // ---------- pause ----------
    static bool wasPaused; public static void ResetPause() { scr = S.Main; ask = null; }
    public static void Pause()
    {
        inGame = true; if (scr == S.Profiles || scr == S.NewProfile) scr = S.Main; UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.1f, .03f, .13f, .62f)); if (scr != S.Main) { Sub(); Dialog(); return; }
        var r = W(620, 820); UI.Panel(r); UI.T(new Rect(r.x, r.y + 30, r.width, 60), "PAUSA PRO CAFEZINHO", UI.H2, 42, TextAnchor.MiddleCenter); UI.Icon(new Rect(r.center.x - 40, r.y + 92, 80, 70), "local_cafe", UI.Pink, 46); if (ask != null) GUI.enabled = false; float y = r.y + 176; System.Func<string, string, bool, bool> B = (t, ic, p) => { bool b = UI.Button(new Rect(r.x + 70, y, r.width - 140, 66), t, p, true, ic, 25); y += 79; return b; };
        if (B("Voltar ao jogo", "play_arrow", true)) Game.I.paused = false; if (B("Salvar", "save", false)) { saving = true; Go(S.Slots); } if (B("Carregar", "folder_open", false)) { saving = false; Go(S.Slots); } if (B("Conquistas", "emoji_events", false)) Go(S.Feats); if (B("Opções", "tune", false)) Go(S.Options); if (B("Menu principal", "home", false)) Ask("Voltar ao menu? O jogo será salvo no espaço automático antes.", () => { SaveGame.SaveTo(0); Game.I.paused = false; first = true; Go(S.Main); Boot.Restart(Boot.Go.Menu); }); if (B("Salvar e sair", "logout", false)) Ask("Salvar no espaço automático e fechar o jogo?", () => { SaveGame.SaveTo(0); Settings.Save(); Application.Quit(); }); GUI.enabled = true; GUI.color = Color.white; Dialog();
    }
    /// Esc inside a pause sub-screen goes back one step instead of closing everything.
    public static bool EscBack() { if (ask != null) { ask = null; return true; } if (scr != S.Main) { Settings.Save(); Go(S.Main); return true; } return false; }
}
