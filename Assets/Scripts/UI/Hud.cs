using UnityEngine;

/// What is on screen while playing: hints, tools, status and the instruments in third person.
public static class Hud
{
    static readonly string[] TN = { "Mãos", "Chave", "Fenda", "Lanterna" }, TI = { "back_hand", "build", "hardware", "flashlight_on" }; static readonly float[] sel = new float[4]; static float money, moneyT; static readonly string[] num = new string[9001]; static float fps, fpsT; static int frames; static string fpsS = "";
    /// Hide everything for cutscenes and close-up games.
    public static bool Hide;
    static string N(float v) { int i = Mathf.Clamp(Mathf.RoundToInt(v), 0, 9000); return num[i] ?? (num[i] = i.ToString()); }
    public static void Draw(Game g)
    {
        if (Settings.ShowFps || Dev.On) { if (Event.current.type == EventType.Repaint) { frames++; if (Time.unscaledTime > fpsT) { fps = frames / (Time.unscaledTime - fpsT + .5f); fpsT = Time.unscaledTime + .5f; frames = 0; fpsS = Mathf.RoundToInt(fps) + " FPS"; } } UI.T(new Rect(1500, 1046, 396, 28), fpsS, UI.Bold, 19, TextAnchor.MiddleRight, UI.Green); }
        if (Hide) return; var p = g.player; bool rep = Event.current.type == EventType.Repaint; if (!rep) return;
        if (g.panel == null && !g.paused)
        {
            bool hot = p.target || p.ghostSlot != null; if (!p.Driving) { float cs = hot ? 13 : 7; UI.Img(new Rect(960 - cs / 2 - 1.5f, 540 - cs / 2 - 1.5f, cs + 3, cs + 3), "dot", new Color(.15f, .05f, .15f, .55f)); UI.Img(new Rect(960 - cs / 2, 540 - cs / 2, cs, cs), "dot", hot ? UI.Pink : Color.white); }
            if (!string.IsNullOrEmpty(p.prompt) && (Settings.Hints || !p.Driving)) UI.Prompt(960, p.Driving ? 800 : 604, p.prompt);
            if (!p.Driving) { ToolBar(p); PartWatch.Draw(p); FitBox(p); if (p.charging) Throw(p); }
            if (p.wrenchNm >= 0) Dial(p.wrenchNm, p.targetSlot);
        }
        // status card
        if (Mathf.Abs(money - g.money) > .5f) { moneyT = Time.unscaledTime + 1.2f; money = Mathf.Lerp(money, g.money, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 7)); if (Mathf.Abs(money - g.money) < 1) money = g.money; }
        var c = new Rect(1600, 22, 296, 132); UI.Soft(c, .92f); UI.Chip(new Rect(c.x + 14, c.y + 14, 38, 38), UI.Green, 14); UI.Icon(new Rect(c.x + 14, c.y + 14, 38, 38), "payments", Color.white, 25); float pop = Mathf.Clamp01(moneyT - Time.unscaledTime); UI.T(new Rect(c.x + 62, c.y + 12, 230, 42), Money(money), UI.H3, 27 + Mathf.RoundToInt(pop * 3), TextAnchor.MiddleLeft, Color.Lerp(UI.Cream, UI.Green, pop));
        int hh = (int)g.hour, mm = (int)((g.hour - hh) * 60) / 10 * 10; bool night = g.hour > 18.2f || g.hour < 5.8f; UI.Icon(new Rect(c.x + 14, c.y + 56, 38, 30), night ? "nightlight" : "wb_sunny", night ? UI.Blue : UI.Yellow, 24); UI.T(new Rect(c.x + 62, c.y + 56, 220, 30), Clock(g.day, hh, mm), UI.Bold, 19, TextAnchor.MiddleLeft);
        Need(c.x + 14, c.y + 92, "restaurant", g.hunger / 100, Kit.Hex("ff9f43"), g.hunger > 80); Need(c.x + 108, c.y + 92, "bedtime", g.fatigue / 100, Kit.Hex("7d8bff"), g.fatigue > 80); Need(c.x + 202, c.y + 92, "star", g.rep / 100, UI.Pink, false);
        if (p.Driving && p.car && p.car.Mod("nitro")) { var nr = new Rect(1400, 1010, 220, 40); UI.Soft(nr, .9f); UI.Icon(new Rect(nr.x + 8, nr.y, 34, 40), "bolt", p.car.nitroOn ? UI.Yellow : UI.Blue, 28); UI.Bar(new Rect(nr.x + 46, nr.y + 13, 160, 14), p.car.nitro / 5, p.car.nitroOn ? UI.Yellow : UI.Blue); }
        if (p.Driving && p.car && (p.third || p.car.def.kind == Kind.Moto)) Dash(p.car); // cars have real gauges in first person
    }
    static float mV = -1; static string mS; static string Money(float v) { if (v != mV) { mV = v; mS = Game.Brl(v); } return mS; } static int cK = -1; static string cS; static string Clock(int d, int h, int m) { int k = d * 10000 + h * 100 + m; if (k != cK) { cK = k; cS = "Dia " + d + "   " + h.ToString("00") + ":" + m.ToString("00"); } return cS; }
    static void Need(float x, float y, string ic, float v, Color c, bool warn) { if (warn) c = Color.Lerp(c, Color.red, Mathf.PingPong(Time.unscaledTime * 2, 1)); UI.Icon(new Rect(x, y, 26, 26), ic, c, 22); UI.Bar(new Rect(x + 28, y + 7, 54, 12), v, c); }
    static void Needle(Vector2 c, float ang, float len, float w, Color col) { var m = GUI.matrix; GUIUtility.RotateAroundPivot(ang, GUI.matrix.MultiplyPoint(c)); UI.Chip(new Rect(c.x - w / 2, c.y - len, w, len + 10), col, w / 2); GUI.matrix = m; }
    static void Gauge(Rect r, float v, string big, string small, int ticks, float red = 1.1f, string[] lab = null)
    {
        UI.Img(new Rect(r.x - 14, r.y - 8, r.width + 28, r.height + 28), "soft", new Color(.1f, .02f, .12f, .6f)); UI.Img(r, "dot", UI.Pink); var q = new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10); UI.Img(q, "dot", Kit.Hex("20142b")); var c = r.center;
        for (int i = 0; i <= ticks; i++) { float a = (-130 + 260f * i / ticks) * Mathf.Deg2Rad; Vector2 d = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); var z = c + d * r.width * .425f; bool rd = i / (float)ticks >= red; UI.Img(new Rect(z.x - 3, z.y - 3, 6, 6), "dot", rd ? UI.Red : UI.Cream); if (lab != null && lab[i] != "") { z = c + d * r.width * .335f; UI.T(new Rect(z.x - 25, z.y - 14, 50, 28), lab[i], UI.Bold, Mathf.RoundToInt(r.width * .075f), TextAnchor.MiddleCenter, rd ? UI.Red : UI.Cream); } }
        Needle(c, -130 + 260 * Mathf.Clamp01(v), r.width * .37f, 5, UI.Pink); UI.Img(new Rect(c.x - 9, c.y - 9, 18, 18), "dot", UI.Cream); UI.T(new Rect(r.x, c.y + r.height * .14f, r.width, 44), big, UI.H3, Mathf.RoundToInt(r.width * .14f), TextAnchor.MiddleCenter, Color.white); UI.T(new Rect(r.x, c.y + r.height * .29f, r.width, 28), small, UI.Small, Mathf.RoundToInt(r.width * .07f), TextAnchor.MiddleCenter);
    }
    static void Dial(float nm, Slot s)
    {
        float want = s != null ? s.def.nm : 0, max = want > 0 ? want * 1.6f : 40; var r = new Rect(1196, 430, 200, 200); bool help = Settings.TorqueHelp && want > 0; Gauge(r, nm / max, N(nm), "N·m", 8);
        if (help) { var c = r.center; for (int i = 0; i <= 14; i++) { float a = (-130 + 260 * Mathf.Lerp(want * .85f, want * 1.2f, i / 14f) / max) * Mathf.Deg2Rad; var z = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 94; UI.Img(new Rect(z.x - 6, z.y - 6, 12, 12), "dot", UI.Green); } bool ok = nm >= want * .85f && nm <= want * 1.2f; UI.Soft(new Rect(r.x + 4, r.yMax + 10, r.width - 8, 40), .95f); UI.T(new Rect(r.x + 4, r.yMax + 9, r.width - 8, 40), s.stripped ? "rosca espanada" : ok ? "no torque!" : nm > want ? "passou do ponto!" : "alvo: " + N(want) + " N·m", UI.Bold, 19, TextAnchor.MiddleCenter, s.stripped || nm > want * 1.2f ? UI.Red : ok ? UI.Green : UI.Cream); }
    }
    // ---------- the tools: one slim capsule with a sliding highlight; it fades back when it is not needed
    static float barX = -1, barA, barT = -9; static int barSel; static bool barTorch;
    static void ToolBar(Player p)
    {
        float dt = Time.unscaledDeltaTime; int cur = (int)p.tool; if (cur != barSel || p.TorchOn != barTorch) { barSel = cur; barTorch = p.TorchOn; barT = Time.unscaledTime; } bool busy = p.targetSlot != null || Time.unscaledTime - barT < 2.4f; barA = Mathf.MoveTowards(barA, busy ? 1 : .42f, dt * 3); GUI.color = new Color(1, 1, 1, barA);
        const float W = 74, H = 58; var r = new Rect(960 - W * 2 - 8, 1004, W * 4 + 16, H); UI.Chip(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, .28f), 29); UI.Chip(r, new Color(.13f, .08f, .17f, .86f), 29); float tx = r.x + 8 + cur * W; barX = barX < 0 ? tx : Mathf.Lerp(barX, tx, 1 - Mathf.Exp(-dt * 16)); UI.Chip(new Rect(barX, r.y + 6, W, H - 12), UI.Pink, 23);
        for (int i = 0; i < 4; i++) { bool on = i == 3 ? p.TorchOn : cur == i; var q = new Rect(r.x + 8 + i * W, r.y, W, H); if (i == 3 && on) UI.Img(new Rect(q.center.x - 34, q.center.y - 34, 68, 68), "soft", new Color(1, .85f, .3f, .7f)); UI.Icon(q, TI[i], on ? Color.white : new Color(1, .95f, .9f, .62f), on ? 33 : 28); UI.T(new Rect(q.xMax - 24, q.yMax - 21, 16, 16), N(i + 1), UI.Bold, 12, TextAnchor.MiddleCenter, on ? new Color(1, 1, 1, .9f) : new Color(1, 1, 1, .4f)); }
        float k = Mathf.Clamp01(2.4f - (Time.unscaledTime - barT)); if (k > 0) { GUI.color = new Color(1, 1, 1, k); UI.Outline(new Rect(760, 964, 400, 32), TN[cur], UI.Bold, Color.white, new Color(.2f, .05f, .2f, .8f), 21, TextAnchor.MiddleCenter, 2); } GUI.color = Color.white;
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
        var c = p.held; if (!c) return; var pos = c.transform.position; var v = p.ThrowVelocity(c); float u = Screen.height / 1080f; for (int i = 0; i < 26; i++) { var a = pos; pos += v * .045f; v += Physics.gravity * .045f; RaycastHit h; bool hit = Physics.Linecast(a, pos, out h, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(c.transform); if (hit) pos = h.point; var s = p.cam.WorldToScreenPoint(pos); if (s.z > .2f) { float z = Mathf.Clamp(26 / s.z, 4, 11) * (hit ? 2.2f : 1); UI.Img(new Rect((s.x - (Screen.width - 1920 * u) / 2) / u - z / 2, (Screen.height - s.y) / u - z / 2, z, z), "dot", hit ? UI.Pink : new Color(1, 1, 1, .8f - i * .02f)); } if (hit) break; }
    }
    static string[] rl; static int rk; static string[] sl; static int st;
    static void Dash(Car c)
    {
        var m = c.motor; float red = m ? m.spec.redline : 6000; int k = Mathf.CeilToInt(red / 1000) + 1; if (rk != k) { rk = k; rl = new string[k + 1]; for (int i = 0; i <= k; i++) rl[i] = i.ToString(); } int top = c.def.price > 50000 ? 280 : 180; if (st != top) { st = top; sl = new string[top / 20 + 1]; for (int i = 0; i < sl.Length; i++) sl[i] = i % 2 == 0 ? (i * 20).ToString() : ""; }
        Gauge(new Rect(570, 846, 214, 214), m ? m.rpm / (k * 1000) : 0, m ? N(Mathf.Round(m.rpm / 50) * 50) : "--", "rpm", k, red / (k * 1000), rl); float kmh = Mathf.Abs(c.speed) * 3.6f; Gauge(new Rect(1136, 846, 214, 214), kmh / top, N(kmh), "km/h", sl.Length - 1, 2, sl);
        var r = new Rect(802, 904, 316, 150); UI.Soft(r, .95f); UI.T(new Rect(r.x + 4, r.y + 6, 92, 84), c.gear == 0 ? "N" : c.gear < 0 ? "R" : N(c.gear), UI.H1, 62, TextAnchor.MiddleCenter, UI.Yellow); bool on = c.ignitionOn && c.charge > .05f; float t = m ? m.temp : 0; Bar2(r.x + 98, r.y + 16, "device_thermostat", on ? Mathf.InverseLerp(40, 130, t) : 0, t > 108 ? UI.Red : t < 60 ? UI.Blue : UI.Green); Bar2(r.x + 98, r.y + 50, "local_gas_station", on ? c.fuel / c.tankCap : 0, c.fuel < 5 ? UI.Red : UI.Yellow);
        Lamp(r.x + 14, r.y + 100, "opacity", on && (!m || m.oilP < .5f), UI.Red); Lamp(r.x + 62, r.y + 100, "battery_alert", on && (!m || !m.running || m.Belt < .3f || !m.Has("alternator") || c.charge < .2f), UI.Red); Lamp(r.x + 110, r.y + 100, "error", on && c.brakeFluid < .4f, UI.Red); Lamp(r.x + 158, r.y + 100, "whatshot", on && t > 108, UI.Red); Lamp(r.x + 206, r.y + 100, "highlight", c.lights, UI.Blue); UI.T(new Rect(r.x + 250, r.y + 98, 58, 40), c.autoBox ? "AUTO" : "MAN", UI.Bold, 16, TextAnchor.MiddleCenter, UI.Pink);
    }
    static void Bar2(float x, float y, string ic, float v, Color c) { UI.Icon(new Rect(x, y, 30, 28), ic, c, 24); UI.Bar(new Rect(x + 36, y + 7, 166, 14), v, c); }
    static void Lamp(float x, float y, string ic, bool on, Color c) { UI.Chip(new Rect(x, y, 42, 36), on ? c : new Color(1, 1, 1, .07f), 12); UI.Icon(new Rect(x, y, 42, 36), ic, on ? Color.white : new Color(1, 1, 1, .25f), 24); }
}
