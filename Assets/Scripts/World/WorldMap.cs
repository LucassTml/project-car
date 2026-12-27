using System;
using System.Collections.Generic;
using UnityEngine;

/// The illustrated map on [Tab], the small round map (off by default) and the tow truck.
public class WorldMap : IPanel
{
    public static readonly Rect World = Rect.MinMaxRect(-672, -400, 560, 460); const int W = 1024, H = 715; static Texture2D paper; readonly float t0 = Time.unscaledTime; static bool shops = true, people = true, cars = true, jobs = true; Vector2 pan; float zoom = 1; string tip; Vector2 tipAt;
    public static bool Mini { get { return PlayerPrefs.GetInt("minimapa", 0) == 1; } set { PlayerPrefs.SetInt("minimapa", value ? 1 : 0); } }
    public void OnClose() { }
    /// Open map while driving: the car keeps going. Smaller, at the top right, the mouse belongs to the map.
    public static WorldMap Over; static bool Small { get { return Over != null; } }
    /// Mouse free for the small map (hold [Y]... see Region).
    public static bool Point;
    Vector3 World_(Vector2 m) { return new Vector3(World.xMin + (m.x - view.x) / view.width * World.width, 0, World.yMin + (1 - (m.y - view.y) / view.height) * World.height); }

    // ---------- the drawing ----------
    static Color Tone(float x, float z)
    {
        float y = Land.Y(x, z); bool track = x > 205 && z > -70 && z < 200; if (y < Land.Sea && z < -200) { float d = Mathf.Clamp01((Land.Sea - y) / 6); var s = Color.Lerp(Kit.Hex("9fdccf"), Kit.Hex("5fb3c4"), d); return Mathf.Repeat(z * .055f + Mathf.Sin(x * .06f) * .35f, 1) < .1f ? Color.Lerp(s, Color.white, .35f) : s; }
        if (z < -266 && y < 1.4f && x < -60) return Kit.Hex("f6e2b0"); if (track) return Kit.Hex("cfe0a0"); var c = Color.Lerp(Kit.Hex("cfe6a4"), Kit.Hex("8fb878"), Mathf.Clamp01(y / 45)); c = Color.Lerp(c, Kit.Hex("c9b48c"), Mathf.Clamp01((y - 55) / 45)); float sh = Land.Y(x - 4, z + 4) - Land.Y(x + 4, z - 4); return c * Mathf.Clamp(1 - sh * .045f, .72f, 1.16f);
    }
    public static Texture2D Paper()
    {
        if (paper) return paper; var px = new Color[W * H]; for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { float x = Mathf.Lerp(World.xMin, World.xMax, i / (W - 1f)), z = Mathf.Lerp(World.yMin, World.yMax, j / (H - 1f)); var c = Tone(x, z); c *= .97f + .05f * Kit.Noise(i * .11f, j * .11f); float e = Mathf.Min(Mathf.Min(i, W - 1 - i), Mathf.Min(j, H - 1 - j)); c = Color.Lerp(Kit.Hex("fbf3df"), c, Mathf.Clamp01((e - 6 - 6 * Kit.Noise(i * .04f, j * .04f)) / 5)); c.a = 1; px[j * W + i] = c; }
        float k = W / World.width; Action<float, float, float, Color> Dot = (x, z, r, c) => { float cx = (x - World.xMin) * k, cy = (z - World.yMin) * k; r *= k; for (int j = Mathf.Max(0, (int)(cy - r - 1)); j <= Mathf.Min(H - 1, cy + r + 1); j++) for (int i = Mathf.Max(0, (int)(cx - r - 1)); i <= Mathf.Min(W - 1, cx + r + 1); i++) { float a = Mathf.Clamp01(r - Mathf.Sqrt((i - cx) * (i - cx) + (j - cy) * (j - cy)) + .5f); if (a > 0) { int q = j * W + i; px[q] = Color.Lerp(px[q], c, a); } } };
        // little houses, woods and hills
        var rn = new System.Random(5); foreach (var r in new[] { new Vector4(-190, 190, -38, 38), new Vector4(-190, 190, 118, 170), new Vector4(-400, -160, -250, -205), new Vector4(-190, -40, 165, 360) }) for (int i = 0; i < 90; i++) { float x = Mathf.Lerp(r.x, r.y, (float)rn.NextDouble()), z = Mathf.Lerp(r.z, r.w, (float)rn.NextDouble()); if (Land.RoadDist(x, z) < 11) continue; Dot(x, z - 1.2f, 4.2f, Kit.Hex("fff3dc")); Dot(x, z + 1.6f, 4, Kit.Hex(i % 3 == 0 ? "e58a5c" : i % 3 == 1 ? "d9705a" : "c98a9a")); }
        for (int i = 0; i < 1500; i++) { float x = Mathf.Lerp(-660, 540, (float)rn.NextDouble()), z = Mathf.Lerp(-390, 450, (float)rn.NextDouble()), y = Land.Y(x, z); if (Land.RoadDist(x, z) < 13 || y < 1.5f || x > 195 && z > -76 && z < 206) continue; Dot(x, z, 4.4f, Kit.Hex("5f9152")); Dot(x - .9f, z + 1.4f, 3, Kit.Hex("83b56a")); }
        foreach (int pass in new[] { 0, 1 }) { foreach (var r in Roads.All) for (float s = 0; s <= r.Length; s += 2) { var p = r.At(s, out _); Dot(p.x, p.z, pass == 0 ? 7.2f : 5.2f, Kit.Hex(pass == 0 ? "a88a68" : r.dirt ? "e6c493" : "fffaf0")); } if (TrackMap.p != null) foreach (var p in TrackMap.p) Dot(p.x, p.z, pass == 0 ? 7 : 4.8f, Kit.Hex(pass == 0 ? "8a5a5a" : "e9e4ec")); }
        for (float z = -276; z > -348; z -= 2) Dot(-300, z, 2.4f, Kit.Hex("a8784a")); paper = new Texture2D(W, H, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; paper.SetPixels(px); paper.Apply(true, true); return paper;
    }

    // ---------- things on it ----------
    public class Mark { public string name, icon, sub; public Vector3 p; public Color c; }
    static readonly List<Mark> spots = new List<Mark>(); static void S(string n, string icon, float x, float z, string col, string sub = null) { spots.Add(new Mark { name = n, icon = icon, p = new Vector3(x, 0, z), c = Kit.Hex(col), sub = sub }); }
    static List<Mark> Spots()
    {
        if (spots.Count > 0) return spots; S("Oficina Kawaii", "build", 0, 12, "ff7fb5"); S("Sua casa", "home", -30, 14, "ff9f6b", "cama e garagem"); S("AutoPeças Akemi", "settings", -17, 12, "9fd0ff"); S("Fliperama", "sports_esports", 20, 14, "8dffd0"); S("Cassino", "casino", 48, -18, "ff8fa8"); S("Posto Ipê", "local_gas_station", 100, -16, "ffd84d"); S("Padaria Estrela", "bakery_dining", -62, 14, "ffe3a3"); S("Borracharia", "trip_origin", 109, 14, "7fe39a"); S("Ferro-velho", "delete", 40, 128, "d9a066"); S("Autódromo", "flag", 340, -20, "f2f4ff");
        S("Banco da Vila", "savings", -130, 284, "ffd84d"); S("Turbo & Cia", "bolt", -130, 258, "ff7fb5"); S("Farmácia", "local_hospital", -130, 244, "7fe39a"); S("Karaokê", "mic", -100, 297, "c9a0ff"); S("Pátio de Leilões", "gavel", -150, 372, "9fd0ff"); S("Depósito Entrega Já", "local_shipping", -26, 301, "ff9f6b"); S("Encontro de carros", "directions_car", -203, 316, "c9a0ff", "19h às 4h"); S("Estrela Motors", "directions_car", -108, 214, "ffe08a", "carros de luxo e clássicos"); S("Praça", "park", -84, 262, "9be8c8");
        S("Mirante da Capivara", "landscape", -530, 222, "9be8c8"); S("Cachoeira do Véu", "water_drop", -592, 93, "7fd6ff"); S("Sítio da Lara", "agriculture", -206, 214, "ffa07a"); S("Quiosque da Marina", "restaurant", -255, -280, "ff9f6b"); S("Píer", "phishing", -300, -343, "7fd6ff", "pescaria"); S("Posto Maré Alta", "local_gas_station", -392, -246, "7fd6ff"); S("Casinha Azul", "cottage", -424, -240, "9fd0ff"); return spots;
    }
    Rect view; Vector2 At(Vector3 p) { float u = (p.x - World.xMin) / World.width, v = 1 - (p.z - World.yMin) / World.height; return new Vector2(view.x + u * view.width, view.y + v * view.height); }
    void Pin(Vector3 w, string icon, Color c, string name, string sub, float size)
    { var q = At(w); if (q.x < 330 || q.x > 1770 || q.y < 130 || q.y > 1020) return; var r = new Rect(q.x - size / 2, q.y - size / 2, size, size); UI.Chip(new Rect(r.x - 2, r.y - 1, size + 4, size + 5), new Color(.2f, .1f, .2f, .5f), size / 2); UI.Chip(r, c, size / 2); UI.Icon(r, icon, Kit.Hex("3a1f3f"), size * .62f); if (r.Contains(Event.current.mousePosition)) { tip = name + (sub != null ? "\n<size=18>" + sub + "</size>" : ""); tipAt = q; } }
    static Vector2 last; public void Draw()
    {
        float k = UI.Pop(t0); if (!Small) UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.05f, .02f, .07f, .6f * k)); var o = GUI.color; var mt0 = GUI.matrix; if (Small) GUI.matrix = mt0 * Matrix4x4.TRS(new Vector3(842, 92, 0), Quaternion.identity, new Vector3(.585f, .585f, 1)); GUI.color = new Color(1, 1, 1, k); var p = new Rect(90, 40 + (1 - k) * 30, 1740, 1000); UI.CreamPanel(p); var e = Event.current; var frame = new Rect(330, 130, 1440, 890);
        if (e.type == EventType.ScrollWheel && frame.Contains(e.mousePosition)) { float z0 = zoom; zoom = Mathf.Clamp(zoom * (e.delta.y > 0 ? .87f : 1.15f), 1, 3.6f); var m = e.mousePosition - frame.center - pan; pan -= m * (zoom / z0 - 1); e.Use(); } if (e.type == EventType.MouseDrag && e.button == 0 && frame.Contains(e.mousePosition)) { pan += e.delta; e.Use(); } float fw = Mathf.Min(frame.width, frame.height * World.width / World.height) * zoom, fh = fw * World.height / World.width; pan.x = Mathf.Clamp(pan.x, -Mathf.Max(0, (fw - frame.width) / 2), Mathf.Max(0, (fw - frame.width) / 2)); pan.y = Mathf.Clamp(pan.y, -Mathf.Max(0, (fh - frame.height) / 2), Mathf.Max(0, (fh - frame.height) / 2)); view = new Rect(frame.center.x + pan.x - fw / 2, frame.center.y + pan.y - fh / 2, fw, fh);
        UI.T(new Rect(p.x + 46, p.y + 22, 700, 56), "Mapa da região", UI.PaperH, 40); UI.T(new Rect(p.x + 420, p.y + 34, 900, 34), "arraste, use a roda para aproximar e o botão direito para traçar um caminho", UI.PaperS, 19); if (UI.Close(p)) { Shut(); GUI.matrix = mt0; GUI.color = o; return; } if (e.type == EventType.MouseDown && e.button == 1 && frame.Contains(e.mousePosition)) { Route.To(World_(e.mousePosition)); e.Use(); }
        GUI.BeginGroup(frame); GUI.DrawTexture(new Rect(view.x - frame.x, view.y - frame.y, view.width, view.height), Paper()); Route.Draw(new Rect(view.x - frame.x, view.y - frame.y, view.width, view.height)); GUI.EndGroup(); tip = null; if (Route.On) Pin(Route.Goal, "place", UI.Pink, "Destino", (Route.Left / 1000).ToString("0.0") + " km pelo caminho marcado", 44); foreach (var q in new[] { new KeyValuePair<string, Vector3>("Serra da Capivara", new Vector3(-420, 0, 330)), new KeyValuePair<string, Vector3>("Praia do Sossego", new Vector3(-270, 0, -372)), new KeyValuePair<string, Vector3>("Centro", new Vector3(-112, 0, 420)), new KeyValuePair<string, Vector3>("Vila Kawaii", new Vector3(0, 0, 70)), new KeyValuePair<string, Vector3>("Autódromo", new Vector3(370, 0, 215)) }) { var a = At(q.Value); if (frame.Contains(a)) UI.Outline(new Rect(a.x - 200, a.y - 24, 400, 48), q.Key, UI.H2, Kit.Hex("fff6df"), new Color(.36f, .17f, .2f, .9f), 30, TextAnchor.MiddleCenter); }
        if (shops) foreach (var m in Spots()) { string hs = ShopHours.Text(m.name); Pin(m.p, m.icon, m.c, m.name, hs == "" ? m.sub : m.sub != null ? m.sub + "\n" + hs : hs, 34); } var fe = Fest.Pin; if (fe != null) Pin(fe.p, fe.icon, fe.c, fe.name, fe.sub, 40); if (cars) foreach (var c in Car.All) if (c && c.owned) Pin(c.transform.position, c.Moto ? "two_wheeler" : "directions_car", Kit.Hex("ffffff"), c.def.name, "seu", 30);
        if (jobs) { foreach (var q in Quests.Available()) { var a = Quests.GiverAt(q); if (a != null) Pin(a.Value, "priority_high", UI.Yellow, q.title, "missão disponível • " + Quests.KindName(q), 36); } foreach (var r in Quests.Active) { var t = r.Target; if (t != null) Pin(t.Value, "star", r == Quests.Focus ? UI.Pink : Kit.Hex("ffc2dc"), r.def.title, r.Text, r == Quests.Focus ? 42 : 34); } }
        var g = Game.I.player; var pos = g.Driving ? g.car.transform.position : g.transform.position; var h = At(pos); if (frame.Contains(h)) { var mt = GUI.matrix; GUIUtility.RotateAroundPivot(g.Driving ? g.car.transform.eulerAngles.y : g.Yaw, GUI.matrix.MultiplyPoint(new Vector3(h.x, h.y, 0))); float s = 40 + Mathf.Sin(Time.unscaledTime * 4) * 3; UI.Icon(new Rect(h.x - s / 2 - 2, h.y - s / 2 - 2, s + 4, s + 4), "navigation", new Color(.25f, .05f, .2f, .8f), s + 6); UI.Icon(new Rect(h.x - s / 2, h.y - s / 2, s, s), "navigation", UI.Pink, s); GUI.matrix = mt; }
        // left column
        float y = 150; shops = Tick(ref y, "Lugares", shops); jobs = Tick(ref y, "Missões", jobs); cars = Tick(ref y, "Meus carros", cars); bool mi = Tick(ref y, "Mapa pequeno", Mini); if (mi != Mini) Mini = mi; y += 10; UI.T(new Rect(120, y, 200, 60), "Você está em\n<b>" + Region.Name(pos) + "</b>", UI.PaperS, 18); y += 74; if (Route.On) { if (UI.Button(new Rect(116, y, 200, 54), "Apagar caminho", false, true, "close", 18)) Route.Clear(); y += 60; } else { var fq = Quests.Focus; var ft = fq != null ? fq.Target : null; if (ft != null) { if (UI.Button(new Rect(116, y, 200, 54), "Ir à missão", false, true, "route", 19)) Route.To(ft.Value); y += 60; } } if (UI.Button(new Rect(116, y, 200, 62), "Guincho", true, Tow.Ready, "local_shipping")) { Shut(); GUI.matrix = mt0; GUI.color = o; Tow.Call(); return; } y += 68; UI.T(new Rect(118, y, 204, 90), "Leva você e o carro até a oficina por " + Game.Brl(Tow.Price()) + ".", UI.PaperS, 16);
        if (tip != null) { float w = Mathf.Min(420, UI.Width(tip, UI.Label) + 40), th = UI.Height(tip, UI.Label, w - 30) + 20; var r = new Rect(Mathf.Clamp(tipAt.x - w / 2, 330, 1770 - w), tipAt.y - th - 26, w, th); UI.Soft(r); GUI.Label(new Rect(r.x + 16, r.y + 9, w - 26, th), tip, UI.Label); } GUI.color = o; GUI.matrix = mt0;
    }
    public static void Shut() { if (Over != null) Over = null; else Game.I.Close(); }
    static bool Tick(ref float y, string t, bool v) { bool r = UI.Toggle(new Rect(118, y, 66, 34), v); UI.T(new Rect(194, y - 1, 150, 36), t, UI.PaperS, 19, TextAnchor.MiddleLeft); y += 46; return r; }

    // ---------- small map ----------
    public static void DrawMini()
    {
        var g = Game.I; var pl = g.player; var p = pl.Driving ? pl.car.transform.position : pl.transform.position; float yaw = pl.Driving ? pl.car.transform.eulerAngles.y : pl.Yaw; var r = new Rect(1660, 800, 230, 230); const float M = 130; UI.Chip(new Rect(r.x - 6, r.y - 6, 242, 242), new Color(.17f, .09f, .22f, .9f), 26); GUI.BeginGroup(r); float s = 230 / (2 * M); var t = new Rect(115 - (p.x - World.xMin) * s, 115 - (World.yMax - p.z) * s, World.width * s, World.height * s); GUI.DrawTexture(t, Paper()); Route.Draw(t);
        Action<Vector3, Color, float> D = (w, c, z) => { float x = 115 + Mathf.Clamp((w.x - p.x) * s, -104, 104), y = 115 - Mathf.Clamp((w.z - p.z) * s, -104, 104); UI.Chip(new Rect(x - z / 2, y - z / 2, z, z), c, z / 2); }; foreach (var c in Car.All) if (c && c.owned && c != pl.car) D(c.transform.position, Color.white, 11); var q = Quests.Focus; var at = q != null ? q.Target : null; if (at != null) D(at.Value, UI.Pink, 17); var m = GUI.matrix; GUIUtility.RotateAroundPivot(yaw, GUI.matrix.MultiplyPoint(new Vector3(115, 115, 0))); UI.Icon(new Rect(98, 98, 34, 34), "navigation", UI.Plum, 34); GUI.matrix = m; if (Route.On) D(Route.Goal, Kit.Hex("ff5096"), 15); GUI.EndGroup(); var ev = Event.current; if (Point && ev.type == EventType.MouseDown && ev.button == 1 && r.Contains(ev.mousePosition)) { var q2 = (ev.mousePosition - r.center) / s; Route.To(new Vector3(p.x + q2.x, 0, p.z - q2.y)); ev.Use(); }
        if (Route.On) UI.T(new Rect(r.x, r.y - 40, 230, 30), (Route.Left > 950 ? (Route.Left / 1000).ToString("0.0") + " km" : Mathf.Round(Route.Left / 10) * 10 + " m"), UI.H3, 22, TextAnchor.MiddleCenter, UI.Pink); if (Settings.Hints) UI.T(new Rect(r.x - 40, r.yMax + 8, 310, 24), Point ? "botão direito: traçar caminho" : "segure [U] para usar o mouse aqui", UI.Small, 15, TextAnchor.MiddleCenter);
    }
}

/// Back to the workshop when nothing else works. [G] while driving, or the button on the map.
public static class Tow
{
    static float busy; public static bool Ready { get { return Time.unscaledTime > busy; } }
    static Vector3 Here { get { var p = Game.I.player; return p.Driving ? p.car.transform.position : p.transform.position; } }
    public static float Price() { return Mathf.Round((40 + Vector3.Distance(Here, Layout.Workshop) * .18f) / 5) * 5; }
    static Car Target() { var p = Game.I.player; if (p.Driving) return p.car; Car b = null; float d = 14; foreach (var c in Car.All) if (c && (c.owned || Minis.IsLoan(c))) { float q = Vector3.Distance(c.transform.position, p.transform.position); if (q < d) { d = q; b = c; } } return b; }
    public static void Call()
    {
        if (!Ready) return; busy = Time.unscaledTime + 4; var g = Game.I; var p = g.player; float cost = Price(); var c = Target(); bool poor = g.money < cost; if (poor) { if (g.money > 0) g.Pay(Mathf.Floor(g.money), "Guincho (o que deu)"); g.Say("O moço do guincho olhou para a sua carteira e suspirou. \"Vai assim mesmo.\"", UI.Yellow); } else g.Pay(cost, "Guincho"); g.fade = 1; Sfx.Play("clunk", .6f);
        Vector3 at = new Vector3(-6.4f, .25f, 5.9f); for (int i = 0; i < 7 && Occupied(at, c); i++) at += Vector3.left * 5.4f; if (c) { if (p.Driving) p.Leave(); c.Place(at, 90); foreach (var r in c.GetComponentsInChildren<Rigidbody>()) if (!r.isKinematic) r.linearVelocity = Vector3.zero; Physics.SyncTransforms(); p.Teleport(at + new Vector3(0, .1f, 2.6f), 0); } else p.Teleport(new Vector3(-1.5f, .15f, 4.4f), 0); g.hour = Mathf.Min(23.9f, g.hour + .4f); StoryBus.Fire("tow"); if (!poor) g.Say(c ? "Guincho: entregue na porta. O moço elogiou o seu gosto para problema." : "O guincho te deu carona. Você foi na janela.", UI.Yellow);
    }
    static bool Occupied(Vector3 at, Car me) { foreach (var c in Car.All) if (c && c != me && (c.transform.position - at).magnitude < 4.6f) return true; return false; }
}
