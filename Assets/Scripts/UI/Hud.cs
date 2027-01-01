using UnityEngine;

/// What is on screen while playing: hints, tools, status and the instruments in third person.
public static class Hud
{
    static readonly string[] TN = { "Mãos", "Chave", "Fenda", "Lanterna", "Scanner" }, TI = { "back_hand", "build", "hardware", "flashlight_on", "troubleshoot" }; static readonly float[] sel = new float[4]; static float money, moneyT; static readonly string[] num = new string[9001]; static float fps, fpsT; static int frames; static string fpsS = "";
    /// Hide everything for cutscenes and close-up games.
    public static bool Hide;
    static string N(float v) { int i = Mathf.Clamp(Mathf.RoundToInt(v), 0, 9000); return num[i] ?? (num[i] = i.ToString()); }
    public static void Draw(Game g)
    {
        if (Settings.ShowFps || Dev.On) { if (Event.current.type == EventType.Repaint) { frames++; if (Time.unscaledTime > fpsT) { fps = frames / (Time.unscaledTime - fpsT + .5f); fpsT = Time.unscaledTime + .5f; frames = 0; fpsS = Mathf.RoundToInt(fps) + " FPS"; } } UI.T(new Rect(1500, 1046, 396, 28), fpsS, UI.Bold, 19, TextAnchor.MiddleRight, UI.Green); }
        if (Hide) return; var p = g.player; bool rep = Event.current.type == EventType.Repaint; if (!rep) return;
        if (g.panel == null && !g.paused)
        {
            bool hot = p.target || p.ghostSlot != null; if (!p.Driving) { float cs = hot ? 13 : 7; UI.Img(new Rect(960 - cs / 2 - 1.5f, 540 - cs / 2 - 1.5f, cs + 3, cs + 3), "dot", UI.Dk(.05f, .55f)); UI.Img(new Rect(960 - cs / 2, 540 - cs / 2, cs, cs), "dot", hot ? UI.Pink : Color.white); }
            if (!string.IsNullOrEmpty(p.prompt)) UI.Prompt(960, p.Driving || Boats.Riding ? 800 : 604, p.prompt); if (p.Driving && p.aimMirror >= 0 && !p.third) UI.Prompt(960, 700, p.MirrorHeld ? "Mova o mouse para ajustar o espelho" : "Segure o clique para ajustar o espelho   (botão do meio: volta ao normal)"); if (p.Driving && p.car && Settings.DriveHints && Settings.Hints) DriveKeys(p, p.car);
            if (!p.Driving) { Plate(p); ToolBar(p); PartWatch.Draw(p); Scanner.Draw(p); FitBox(p); if (p.charging) Throw(p); }
            if (p.wrenchNm >= 0) Dial(p.wrenchNm, p.targetSlot);
        }
        // status card
        if (Mathf.Abs(money - g.money) > .5f) { moneyT = Time.unscaledTime + 1.2f; money = Mathf.Lerp(money, g.money, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 7)); if (Mathf.Abs(money - g.money) < 1) money = g.money; }
        // status: no box, just type and hairlines
        float pop = Mathf.Clamp01(moneyT - Time.unscaledTime); int hh = (int)g.hour, mm = (int)((g.hour - hh) * 60) / 10 * 10; bool night = g.hour > 18.2f || g.hour < 5.8f; UI.Img(new Rect(1500, -60, 560, 260), "soft", new Color(0, 0, 0, .42f));
        if (Look.Kawaii) UI.T(new Rect(1500, 20, 392, 44), Money(money), UI.H2, 38, TextAnchor.MiddleRight, Color.Lerp(UI.Cream, UI.Green, pop)); else Drums(1890, 18, Money(money), Color.Lerp(UI.Cream, UI.Green, pop)); UI.T(new Rect(1500, 60, 392, 28), Clock(g.day, hh, mm), UI.H3, 22, TextAnchor.MiddleRight, night ? UI.Blue : Kit.Hex("d9d0c2")); UI.Rect(new Rect(1892 + 8, 28, 3, 58), UI.Pink);
        if (!Look.Kawaii) { Meter(1722, 122, "restaurant", g.hunger / 100, false); Meter(1790, 122, "bedtime", g.fatigue / 100, false); Meter(1858, 122, "star", g.rep / 100, true); } else { Need(1716, 98, "restaurant", g.hunger / 100, Kit.Hex("ff9f43"), g.hunger > 80); Need(1778, 98, "bedtime", g.fatigue / 100, Kit.Hex("7d8bff"), g.fatigue > 80); Need(1840, 98, "star", g.rep / 100, UI.Pink, false); string[] nn = { "fome", "sono", "fama" }; for (int i = 0; i < 3; i++) UI.T(new Rect(1706 + i * 62, 112, 72, 18), nn[i], UI.Tiny, 14, TextAnchor.MiddleCenter, new Color(1, .97f, .9f, .62f)); }
        if (p.Driving && p.car && p.car.Mod("nitro")) { var nr = new Rect(1400, 1010, 220, 40); UI.Icon(new Rect(nr.x + 8, nr.y, 34, 40), "bolt", p.car.nitroOn ? UI.Yellow : UI.Blue, 28); UI.Bar(new Rect(nr.x + 46, nr.y + 13, 160, 14), p.car.nitro / 5, p.car.nitroOn ? UI.Yellow : UI.Blue); }
        if (p.Driving && p.car && (p.third || p.car.def.kind == Kind.Moto)) Dash(p.car); // cars have real gauges in first person
    }
    static Car plate; static Texture plateFace; static float plateK, plateT; static string plateSub = "", plateName = "";
    /// A number plate at the lower left: which car is this, and whose.
    static void Plate(Player p)
    {
        if (Time.unscaledTime > plateT)
        {
            plateT = Time.unscaledTime + .25f; var at = p.transform.position; Car b = null; float bd = 1; if (Mathf.Abs(at.x) < 10 && at.z > 6.5f && at.z < 23) foreach (var c in Car.All) { if (!c || !c.owned && c.job == null) continue; var q = c.transform.InverseTransformPoint(at); q.y = 0; float dx = Mathf.Max(0, Mathf.Abs(q.x) - c.def.wid / 2), dz = Mathf.Max(0, Mathf.Abs(q.z) - c.def.len / 2), d = Mathf.Sqrt(dx * dx + dz * dz) / 1.9f; if (d < bd) { bd = d; b = c; } } var ts = p.targetSlot; var tc = ts == null ? null : ts.asm as Car ?? (ts.asm is Motor ? ((Motor)ts.asm).car : null); if (tc) b = tc; plate = b;
            if (b) { plateName = b.def.name; var j = b.job; plateFace = j != null ? Quem.Face(j.who, "") : null; plateSub = j != null ? "serviço de " + j.who : b.def.id == "gol" ? "o Gol do Vovô" : (Haul.Fem(b) ? "sua" : "seu") + (b.lifted ? ", no elevador" : ""); }
        }
        plateK = Mathf.MoveTowards(plateK, plate ? 1 : 0, Time.unscaledDeltaTime * 4); if (plateK <= 0) return; float w = Mathf.Max(230, UI.Width(plateName, UI.H3) * 24 / Mathf.Max(1, UI.H3.fontSize) + 44), a = 1 - (1 - plateK) * (1 - plateK); var r = new Rect(28 - (1 - a) * 60, 968, w, 84); var o = GUI.color; GUI.color = new Color(1, 1, 1, a); UI.Chip(new Rect(r.x + 2, r.y + 4, r.width, r.height), new Color(0, 0, 0, .35f), 12); UI.Chip(r, Kit.Hex("f6f4ee"), 12); UI.Chip(new Rect(r.x, r.y, r.width, 22), Kit.Hex("2a4fa8"), 11); UI.Rect(new Rect(r.x, r.y + 11, r.width, 11), Kit.Hex("2a4fa8")); if (plateFace) UI.Img(new Rect(r.xMax - 22, r.y - 14, 104, 104), plateFace); UI.T(new Rect(r.x, r.y - 1, r.width, 23), "OFICINA DO VOVÔ", UI.Bold, 14, TextAnchor.MiddleCenter, Color.white); UI.T(new Rect(r.x + 8, r.y + 22, r.width - 16, 36), plateName, UI.H3, 24, TextAnchor.MiddleCenter, Kit.Hex("1c1a20")); UI.T(new Rect(r.x + 8, r.y + 55, r.width - 16, 24), plateSub, UI.Bold, 15, TextAnchor.MiddleCenter, UI.Plum); GUI.color = o;
    }
    static float mV = -1; static string mS; static string Money(float v) { if (v != mV) { mV = v; mS = Game.Brl(v); } return mS; } static int cK = -1; static string cS; static string Clock(int d, int h, int m) { int k = d * 10000 + h * 100 + m; if (k != cK) { cK = k; cS = "Dia " + d + "   " + h.ToString("00") + ":" + m.ToString("00"); } return cS; }
    /// The money on little number drums, like the trip counter of an old dashboard.
    static void Drums(float right, float y, string s, Color c)
    {
        const float w = 23, h = 38; float x = right; for (int i = s.Length - 1; i >= 0; i--) { char ch = s[i]; bool dg = ch >= '0' && ch <= '9'; if (dg) { x -= w; bool cent = i >= s.Length - 2; UI.Rect(new Rect(x, y, w - 2, h), cent ? new Color(.91f, .87f, .77f, .96f) : new Color(.05f, .055f, .05f, .94f)); UI.Rect(new Rect(x, y, w - 2, 9), new Color(0, 0, 0, cent ? .22f : .5f)); UI.Rect(new Rect(x, y + h - 9, w - 2, 9), new Color(0, 0, 0, cent ? .22f : .5f)); UI.T(new Rect(x - 6, y - 1, w + 10, h), D1[ch - '0'], UI.H3, 31, TextAnchor.MiddleCenter, cent ? new Color(.12f, .12f, .1f) : c); } else if (ch == ',' || ch == '.') { x -= 8; UI.T(new Rect(x - 4, y + 2, 14, h), ch == ',' ? "," : ".", UI.H3, 28, TextAnchor.MiddleCenter, UI.Cream); } else if (ch == '-') { x -= 16; UI.T(new Rect(x, y, 16, h), "-", UI.H3, 30, TextAnchor.MiddleCenter, UI.Red); } else if (ch == '$') { x -= 38; UI.T(new Rect(x, y, 34, h), "R$", UI.H3, 24, TextAnchor.MiddleCenter, UI.Muted); } }
    }
    static readonly string[] D1 = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
    /// A small round instrument. Hunger and tiredness have their red field at the full end; fame has none.
    static void Meter(float cx, float cy, string ic, float v, bool good)
    {
        const float R = 27; var c = new Vector2(cx, cy); bool warn = !good && v > .8f; float bl = warn ? .55f + .45f * Mathf.PingPong(Time.unscaledTime * 2, 1) : 1; UI.Img(new Rect(cx - R - 2, cy - R - 2, R * 2 + 4, R * 2 + 4), "dot", new Color(.62f, .60f, .53f, .95f)); UI.Img(new Rect(cx - R, cy - R, R * 2, R * 2), "dot", new Color(.06f, .065f, .06f, 1)); for (int i = 0; i <= 8; i++) { float f = i / 8f; Tick(c, -120 + 240 * f, R - 3, i % 4 == 0 ? 7 : 4, 1.6f, !good && f >= .8f ? UI.Red : new Color(.93f, .9f, .8f, .85f)); }
        UI.Icon(new Rect(cx - 9, cy + 5, 18, 18), ic, warn ? new Color(UI.Red.r, UI.Red.g, UI.Red.b, bl) : UI.Muted, 16); Needle(c, -120 + 240 * Mathf.Clamp01(v), R - 7, 2.6f, UI.Pink); UI.Img(new Rect(cx - 3.5f, cy - 3.5f, 7, 7), "dot", new Color(.75f, .72f, .64f));
    }
    static void Need(float x, float y, string ic, float v, Color c, bool warn) { float a = warn ? .6f + .4f * Mathf.PingPong(Time.unscaledTime * 2, 1) : .8f; UI.Icon(new Rect(x, y - 3, 18, 18), ic, new Color(c.r, c.g, c.b, a), 17); UI.Bar(new Rect(x + 21, y + 4, 31, 4), v, warn ? UI.Red : c); }
    /// The shortcuts of the wheel, small and quiet at the left edge.
    static readonly string[] DK = { "K|partida", "I|chave", "C|freio de mão", "R|marcha +", "F|marcha -", "T|automático", "L|luzes (segure: neblina)", "Q|farol alto", "Z|setas (X)", "N|limpador", "H|buzina", "M|rádio (segure: desliga)", "Tab|mapa", "V|câmera", "Alt|olhar livre", "Roda|zoom", "E|sair" };
    static void DriveKeys(Player p, Car c)
    {
        bool run = c.motor && c.motor.running, park = c.handOn && c.gear != 0 && p.throttleIn > .1f; float y = 1052 - DK.Length * 27; UI.Img(new Rect(-90, y - 40, 330, DK.Length * 27 + 90), "soft", new Color(0, 0, 0, .5f)); for (int i = 0; i < DK.Length; i++) { var k = DK[i]; int b = k.IndexOf('|'); bool hot = i == 0 && !run || i == 1 && !c.ignitionOn || i == 2 && park; if (c.Moto && i == 2) continue; GUI.color = new Color(1, 1, 1, hot ? 1 : .7f); float w = UI.Key(26, y + i * 27, dk[i] ?? (dk[i] = k.Substring(0, b)), 22); UI.T(new Rect(26 + Mathf.Max(w, 30) + 10, y + i * 27 - 1, 220, 24), dt[i] ?? (dt[i] = k.Substring(b + 1)), UI.H3, 20, TextAnchor.MiddleLeft, hot ? UI.Yellow : UI.Cream); } GUI.color = Color.white;
    }
    static readonly string[] dk = new string[20], dt = new string[20];
    static void Needle(Vector2 c, float ang, float len, float w, Color col) { var m = GUI.matrix; GUIUtility.RotateAroundPivot(ang, GUI.matrix.MultiplyPoint(c)); UI.Chip(new Rect(c.x - w / 2, c.y - len, w, len + 10), col, w / 2); GUI.matrix = m; }
    static void Gauge(Rect r, float v, string big, string small, int ticks, float red = 1.1f, string[] lab = null)
    {
        var c = r.center; UI.Img(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), "dot", UI.Dk(.00f, .62f)); UI.Img(r, "dot", UI.Dk(.01f, .94f)); float R = r.width / 2;
        for (int i = 0; i <= ticks * 4; i++) { float f = i / (ticks * 4f); bool rd = f >= red - .001f, big_ = i % 4 == 0; Tick(c, -130 + 260 * f, R - 7, big_ ? 13 : 7, big_ ? 3 : 1.6f, rd ? UI.Red : new Color(.96f, .94f, .9f, big_ ? 1 : .5f)); if (big_ && lab != null && lab[i / 4] != "") { float a = (-130 + 260 * f) * Mathf.Deg2Rad; var z = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * R * .68f; UI.T(new Rect(z.x - 25, z.y - 14, 50, 28), lab[i / 4], UI.H3, Mathf.RoundToInt(R * .2f), TextAnchor.MiddleCenter, rd ? UI.Red : UI.Cream); } }
        UI.T(new Rect(r.x, c.y + R * .24f, r.width, 44), big, UI.H2, Mathf.RoundToInt(R * .3f), TextAnchor.MiddleCenter, UI.Cream); UI.T(new Rect(r.x, c.y + R * .56f, r.width, 28), small, UI.H3, Mathf.RoundToInt(R * .16f), TextAnchor.MiddleCenter, UI.Muted); Needle(c, -130 + 260 * Mathf.Clamp01(v), R * .80f, 3.5f, Kit.Hex("ff8a3c")); UI.Img(new Rect(c.x - 10, c.y - 10, 20, 20), "dot", UI.Dk(.09f, 1)); UI.Img(new Rect(c.x - 4, c.y - 4, 8, 8), "dot", UI.Muted);
    }
    static void Tick(Vector2 c, float ang, float rad, float len, float w, Color col) { var m = GUI.matrix; GUIUtility.RotateAroundPivot(ang, GUI.matrix.MultiplyPoint(c)); UI.Rect(new Rect(c.x - w / 2, c.y - rad, w, len), col); GUI.matrix = m; }
    static void Dial(float nm, Slot s)
    {
        float want = s != null ? s.def.nm : 0, max = want > 0 ? want * 1.6f : 40; var r = new Rect(1196, 430, 200, 200); bool help = Settings.TorqueHelp && want > 0 && Dif.Now.id != 3; Gauge(r, nm / max, N(nm), "N·m", 8);
        if (help) { var c = r.center; for (int i = 0; i <= 14; i++) { float a = (-130 + 260 * Mathf.Lerp(want * .85f, want * 1.2f, i / 14f) / max) * Mathf.Deg2Rad; var z = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 94; UI.Img(new Rect(z.x - 6, z.y - 6, 12, 12), "dot", UI.Green); } bool ok = nm >= want * .85f && nm <= want * 1.2f; UI.Soft(new Rect(r.x + 4, r.yMax + 10, r.width - 8, 40), .95f); UI.T(new Rect(r.x + 4, r.yMax + 9, r.width - 8, 40), s.stripped ? "rosca espanada" : ok ? "no torque!" : nm > want ? "passou do ponto!" : "alvo: " + N(want) + " N·m", UI.Bold, 19, TextAnchor.MiddleCenter, s.stripped || nm > want * 1.2f ? UI.Red : ok ? UI.Green : UI.Cream); }
    }
    // ---------- the tools: one slim capsule with a sliding highlight; it fades back when it is not needed
    static float barX = -1, barA, barT = -9; static int barSel; static bool barTorch;
    static void ToolBar(Player p)
    {
        float dt = Time.unscaledDeltaTime; int cur = (int)p.tool; if (cur != barSel || p.TorchOn != barTorch) { barSel = cur; barTorch = p.TorchOn; barT = Time.unscaledTime; } bool busy = p.targetSlot != null || Time.unscaledTime - barT < 2.4f; barA = Mathf.MoveTowards(barA, busy ? 1 : .42f, dt * 3); GUI.color = new Color(1, 1, 1, barA);
        const float W = 62, H = 46; int nt = Scanner.Owned ? 5 : 4; /* 5 = the scanner */ var r = new Rect(960 - W * nt / 2, 1016, W * nt, H); if (!Look.Kawaii) UI.Slot(r); else UI.Rect(r, UI.Dk(.00f, .72f)); float tx = r.x + cur * W; barX = barX < 0 ? tx : Mathf.Lerp(barX, tx, 1 - Mathf.Exp(-dt * 16)); UI.Rect(new Rect(barX, r.yMax - 3, W, 3), UI.Pink); UI.Rect(new Rect(barX, r.y, W, H - 3), new Color(1, 1, 1, .07f));
        for (int i = 0; i < nt; i++) { bool on = i == 3 ? p.TorchOn : cur == i; var q = new Rect(r.x + i * W, r.y, W, H - 2); if (i > 0) UI.Rect(new Rect(q.x, q.y + 12, 1, H - 24), new Color(1, 1, 1, .12f)); UI.Icon(q, TI[i], i == 3 && on ? UI.Yellow : on ? UI.Cream : new Color(1, .97f, .93f, .5f), 25); UI.T(new Rect(q.x + 5, q.y + 1, 16, 16), N(i + 1), UI.H3, 14, TextAnchor.MiddleLeft, new Color(1, 1, 1, on ? .9f : .4f)); }
        float k = Mathf.Clamp01(2.4f - (Time.unscaledTime - barT)); if (k > 0) { GUI.color = new Color(1, 1, 1, k); UI.Outline(new Rect(760, 964, 400, 32), TN[cur], UI.Bold, Color.white, UI.Dk(.10f, .8f), 21, TextAnchor.MiddleCenter, 2); } GUI.color = Color.white;
    }
    /// Where the part in the hand goes, and what is still in the way.
    static void FitBox(Player p)
    {
        if (!(p.held is PartItem) || p.fitHelp.Count == 0) return; var it = (PartItem)p.held; int n = Mathf.Min(4, p.fitHelp.Count); float w = 470, h = 62 + n * 32; var r = new Rect(1410, 640, w, h); UI.Soft(r, .95f); UI.Icon(new Rect(r.x + 14, r.y + 10, 36, 36), "place", UI.Pink, 30); UI.T(new Rect(r.x + 56, r.y + 10, w - 70, 36), it.def.name, UI.Bold, 21, TextAnchor.MiddleLeft, UI.Pink); for (int i = 0; i < n; i++) { bool ok = p.fitSlots.Count > 0 && i == 0; UI.Icon(new Rect(r.x + 16, r.y + 50 + i * 32, 30, 30), ok ? "check_circle" : "info", ok ? UI.Green : UI.Yellow, 22); UI.T(new Rect(r.x + 54, r.y + 49 + i * 32, w - 64, 30), p.fitHelp[i], UI.Small, 17, TextAnchor.MiddleLeft); }
    }
    /// Charge ring around the crosshair and the path the thing will fly.
    static void Throw(Player p)
    {
        for (int i = 0; i < 30; i++) { float a = i / 30f * Mathf.PI * 2; bool on = i / 30f <= p.charge; UI.Img(new Rect(960 + Mathf.Sin(a) * 34 - 4, 540 - Mathf.Cos(a) * 34 - 4, 8, 8), "dot", on ? Color.Lerp(UI.Yellow, UI.Pink, p.charge) : new Color(1, 1, 1, .22f)); }
        var c = p.held; if (!c) return; var pos = c.transform.position; var v = p.ThrowVelocity(c); float u = Screen.height / 1080f; for (int i = 0; i < 26; i++) { var a = pos; pos += v * .045f; v += Physics.gravity * .045f; RaycastHit h; bool hit = Physics.Linecast(a, pos, out h, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(c.transform); if (hit) pos = h.point; var s = Gfx.ToScreen(p.cam, pos); if (s.z > .2f) { float z = Mathf.Clamp(26 / s.z, 4, 11) * (hit ? 2.2f : 1); UI.Img(new Rect((s.x - (Screen.width - 1920 * u) / 2) / u - z / 2, (Screen.height - s.y) / u - z / 2, z, z), "dot", hit ? UI.Pink : new Color(1, 1, 1, .8f - i * .02f)); } if (hit) break; }
    }
    static int shWant; static float shT; static string[] rl; static int rk; static string[] sl; static int st;
    static void Dash(Car c)
    {
        var m = c.motor; float red = m ? m.spec.redline : 6000; int k = Mathf.CeilToInt(red / 1000) + 1; if (rk != k) { rk = k; rl = new string[k + 1]; for (int i = 0; i <= k; i++) rl[i] = i.ToString(); } int top = c.def.price > 50000 ? 280 : 180; if (st != top) { st = top; sl = new string[top / 20 + 1]; for (int i = 0; i < sl.Length; i++) sl[i] = i % 2 == 0 ? (i * 20).ToString() : ""; }
        Gauge(new Rect(570, 846, 214, 214), m ? m.rpm / (k * 1000) : 0, m ? N(Mathf.Round(m.rpm / 50) * 50) : "--", "rpm", k, red / (k * 1000), rl); float kmh = Mathf.Abs(c.speed) * 3.6f; Gauge(new Rect(1136, 846, 214, 214), kmh / top, N(kmh), "km/h", sl.Length - 1, 2, sl);
        var r = new Rect(802, 904, 316, 150); UI.Img(new Rect(r.x - 60, r.y - 30, r.width + 120, r.height + 90), "soft", new Color(0, 0, 0, .5f)); UI.T(new Rect(r.x + 4, r.y + 6, 92, 84), c.gear == 0 ? "N" : c.gear < 0 ? "R" : N(c.gear), UI.H1, 62, TextAnchor.MiddleCenter, UI.Yellow); bool on = c.ignitionOn && c.charge > .05f; float t = m ? m.temp : 0; Bar2(r.x + 98, r.y + 32, "device_thermostat", on ? Mathf.InverseLerp(40, 130, t) : 0, t > 106 ? UI.Red : t < 60 ? UI.Blue : UI.Green); /* no fuel gauge here: look at the tank, or at the needle in the car */
        if (!c.autoBox && Settings.ShiftHint) { int w = c.WantShift(); if (w != shWant) { shWant = w; shT = Time.time; } if (w != 0 && Time.time - shT > .22f) { bool up = w > 0; float pk = .78f + .22f * Mathf.PingPong(Time.time * 3, 1); var q = new Rect(r.x + 58, r.y - 84, 200, 44); UI.Chip(q, UI.Dk(.00f, .88f), 8); UI.Icon(new Rect(q.x + 10, q.y + 4, 34, 36), up ? "arrow_upward" : "arrow_downward", (up ? UI.Green : UI.Yellow) * new Color(1, 1, 1, pk), 28); UI.T(new Rect(q.x + 46, q.y, 150, 44), up ? "suba  [R]" : "reduza  [F]", UI.H3, 23, TextAnchor.MiddleLeft, up ? UI.Green : UI.Yellow); } }
        L_(c, "oil", r.x + 6, "opacity", UI.Red); L_(c, "battery", r.x + 48, "battery_alert", UI.Red); L_(c, "brake", r.x + 90, "error", UI.Red); L_(c, "temp", r.x + 132, "whatshot", UI.Red); L_(c, "engine", r.x + 174, "build", UI.Yellow); L_(c, "fuel", r.x + 214, "local_gas_station", UI.Yellow); UI.T(new Rect(r.x + 4, r.y + 72, 92, 24), c.autoBox ? "AUTO" : "MANUAL", UI.H3, 16, TextAnchor.MiddleCenter, UI.Pink); if (!c.Moto) { bool hb = c.hand01 > .5f; float bl = hb && Mathf.Abs(c.speed) > 1 ? Mathf.PingPong(Time.unscaledTime * 5, 1) : 1; Lamp(r.x + 254, r.y + 100, "local_parking", hb, new Color(UI.Red.r, UI.Red.g, UI.Red.b, .35f + .65f * bl)); if (hb) UI.T(new Rect(r.x, r.y - 34, r.width, 30), Mathf.Abs(c.speed) > 1 ? "FREIO DE MÃO PUXADO!" : "freio de mão puxado  [C]", UI.H3, 21, TextAnchor.MiddleCenter, Color.Lerp(UI.Red, UI.Yellow, bl)); }
    }
    static void L_(Car c, string id, float x, string ic, Color col) { float v = c.LampState(id); Lamp(x, 1004, ic, v > .05f, new Color(col.r, col.g, col.b, Mathf.Max(.35f, v))); }
    static void Bar2(float x, float y, string ic, float v, Color c) { UI.Icon(new Rect(x, y, 30, 28), ic, c, 24); UI.Bar(new Rect(x + 36, y + 7, 166, 14), v, c); }
    static void Lamp(float x, float y, string ic, bool on, Color c) { if (on) UI.Img(new Rect(x - 12, y - 14, 66, 64), "soft", new Color(c.r, c.g, c.b, .45f * c.a)); UI.Icon(new Rect(x, y, 42, 36), ic, on ? c : new Color(1, 1, 1, .2f), 25); }
}
