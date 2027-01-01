using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Hunger and sleep as the player feels them: a word in time, dark edges, eyes that fall shut, and in the end Hana faints and wakes up at home.
[DefaultExecutionOrder(600)]
public class Tired : MonoBehaviour
{
    static Tired I; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (I) return; var g = new GameObject("Tired"); DontDestroyOnLoad(g); I = g.AddComponent<Tired>(); I.useGUILayout = false; }
    /// Too hungry to run.
    public static bool Weak { get { return Game.I && Game.I.hunger > 95; } }
    static int sleepy, hungry; float t, blink, blinkT = 6, lid, atWheel; static bool faint; public static bool Fainting { get { return faint; } } static float roll, sink;
    static int Step(float v, float a, float b, float c, int now) { int n = v >= c ? 3 : v >= b ? 2 : v >= a ? 1 : 0; return n < now && v > new[] { 0, a, b, c }[now] - 6 ? now : n; }
    void Update()
    {
        var g = Game.I; if (!g || g.title || !g.player || g.paused || !Boot.Ready || Creative.On) { if (!g || g.title) { sleepy = hungry = 0; faint = false; } return; } float dt = Time.deltaTime, f = g.fatigue; if ((t -= dt) < 0)
        {
            t = 1; int s = Step(f, 70, 85, 94, sleepy), h = Step(g.hunger, 60, 80, 95, hungry); if (s > sleepy) { g.Say(s == 1 ? "Hana boceja. O sono está chegando." : s == 2 ? "Os olhos pesam. Durma em casa logo, ou passe na farmácia e tome um energético." : "Você está quase desmaiando de sono!", s == 3 ? UI.Red : UI.Yellow); Sfx.Play(s == 3 ? "error" : "talk", .5f, .7f); if (s < 3) Voice.React("hana", "tired", null, .8f, 20); }
            if (h > hungry) { g.Say(h == 1 ? "A barriga roncou. Tem padaria, boteco e cantina no mapa." : h == 2 ? "Com muita fome, você anda mais devagar. Coma alguma coisa." : "Fome demais: não dá nem para correr.", h == 3 ? UI.Red : UI.Yellow); Sfx.Play("talk", .4f, .5f); } sleepy = s; hungry = h;
        }
        // eyes: rare and short blinks at first, long and heavy ones near the end
        float k = Mathf.InverseLerp(86, 100, f); if (!faint) { if (k > 0) { blinkT -= dt; if (blinkT < 0) { blinkT = Mathf.Lerp(8, 2.1f, k) * Random.Range(.75f, 1.25f); blink = 1; } } else blink = 0; if (blink > 0) blink = Mathf.Max(0, blink - dt / Mathf.Lerp(.45f, 1.5f, k)); float want = blink > 0 ? Mathf.Sin(blink * Mathf.PI) * Mathf.Lerp(.7f, 1, k) : 0; lid = Mathf.MoveTowards(lid, want, dt * 5); }
        if (faint || f < 99.5f) { atWheel = 0; return; } if (g.panel != null || Bikes.Riding || Boats.Riding || g.player.Swimming) return; /* at sea a boat fetches her: World/Agua.cs */ if (g.player.Driving) { atWheel += dt; if (atWheel < 12) return; } StartCoroutine(Fall());
    }
    IEnumerator Fall()
    {
        faint = true; var g = Game.I; var p = g.player; bool wheel = p.Driving; var pn = new Still(); g.Open(pn); Hud.Hide = true; g.Say(wheel ? "Hana encosta o carro..." : "Está tudo rodando...", UI.Yellow); if (wheel) for (float w = 0; w < 6 && p.Driving && Mathf.Abs(p.car.speed) > .6f; w += Time.deltaTime) yield return null;
        foreach (float shut in new[] { .72f, .22f, .9f, .45f }) { float a = lid; for (float q = 0; q < 1; q += Time.deltaTime / .42f) { lid = Mathf.Lerp(a, shut, Mathf.SmoothStep(0, 1, q)); roll = Mathf.Sin(Time.time * 2.2f) * 3.5f; sink = Mathf.MoveTowards(sink, .12f, Time.deltaTime * .1f); yield return null; } }
        if (!wheel) { Voice.React("hana", "drop", null, 1, 0); for (float q = 0; q < 1; q += Time.deltaTime / .85f) { float e = q * q; roll = Mathf.Lerp(3, 74, e); sink = Mathf.Lerp(.12f, 1.28f, e); lid = Mathf.Lerp(.45f, .8f, q); yield return null; } Sfx.Play("dropsoft", 1, .6f); if (p.body) p.Shake(.5f); }
        for (float q = 0, a = lid; q < 1; q += Time.deltaTime / .7f) { lid = Mathf.Lerp(a, 1, q); yield return null; } yield return new WaitForSeconds(.9f);
        if (p.Driving) { var c = p.car; c.Hand(true); c.Key(false); p.Leave(); } Vector3 bed = Layout.House + new Vector3(0, .25f, 5); p.Teleport(bed, 0); roll = sink = 0; g.panel = null; Hud.Hide = false; g.fatigue = 0; float lost = Mathf.Min(40, Mathf.Floor(g.money * .03f)); if (lost > 0 && !Creative.On) g.Pay(lost, "Táxi: alguém te levou para casa"); g.Sleep("Você desmaiou de sono" + (wheel ? " ao volante. O carro ficou onde parou." : ". Alguém te levou para casa.")); StoryBus.Fire("faint"); for (float q = 0; q < 1; q += Time.deltaTime / 1.6f) { lid = Mathf.Lerp(1, 0, Mathf.SmoothStep(0, 1, q)); yield return null; } lid = 0; faint = false;
    }
    /// Nothing can be pressed while falling.
    class Still : IPanel, IEscape { public void Draw() { } public void OnClose() { } public bool OnEscape() { return true; } }
    void LateUpdate() { if (roll == 0 && sink == 0) return; var p = Game.I ? Game.I.player : null; if (!p || !p.cam || p.third) return; p.cam.transform.position += Vector3.down * sink; p.cam.transform.rotation *= Quaternion.Euler(sink * 16, 0, roll); }

    // ---------- eyelids and dark edges
    static Texture2D lidT, edge; static void Make()
    {
        const int N = 128; lidT = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; edge = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; var a = new Color32[N * N]; var b = new Color32[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N, c = .06f + .20f * u * u; a[y * N + x] = new Color(.05f, .01f, .02f, Mathf.SmoothStep(0, 1, (v - (.26f - c)) * 9)); float w = v * 2 - 1, r = Mathf.Sqrt(u * u * .85f + w * w); b[y * N + x] = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, (r - .52f) / .72f)); }
        lidT.SetPixels32(a); lidT.Apply(); edge.SetPixels32(b); edge.Apply();
    }
    void OnGUI()
    {
        var g = Game.I; if (!g || g.title || Event.current.type != EventType.Repaint) return; float k = Mathf.InverseLerp(82, 100, g.fatigue); if (faint) k = 1; if (k <= 0 && lid <= .001f || g.paused) return; UI.Begin(); GUI.depth = 4; if (!edge) Make(); float half = Screen.width / (Screen.height / 1080f) / 2 + 4; var o = GUI.color; if (k > 0) { GUI.color = new Color(1, 1, 1, k * (.62f + .1f * Mathf.Sin(Time.time * 1.7f))); GUI.DrawTexture(new Rect(960 - half, 0, half * 2, 1080), edge); }
        if (lid > .001f) { GUI.depth = -3; GUI.color = Color.white; float h = 760, off = Mathf.Lerp(-h, -h + 700, lid); GUI.DrawTexture(new Rect(960 - half, off, half * 2, h), lidT); GUI.DrawTextureWithTexCoords(new Rect(960 - half, 1080 - h - off, half * 2, h), lidT, new Rect(0, 1, 1, -1)); } GUI.color = o;
    }
    public static void Test(float v) { I.lid = v; I.blink = 0; } public static void Reset() { faint = false; roll = sink = 0; if (I) I.lid = 0; }
}

/// What the day brought, shown after sleeping: money in and out, what arrives, what is due.
public class DayPanel : IPanel
{
    readonly int day; readonly float a, b; readonly List<KeyValuePair<string, float>> top; readonly List<string> next = new List<string>(); readonly string head; readonly float t0 = Time.unscaledTime; public void OnClose() { }
    static bool Read(string l, int day, out float v, out string why) { v = 0; why = ""; string h = "Dia " + day + "  "; if (!l.StartsWith(h)) return false; l = l.Substring(h.Length); int sg = l[0] == '-' ? -1 : 1, i = l.IndexOf("R$"), j = l.IndexOf("   "); if (i < 0 || j < 0) return false; why = l.Substring(j).Trim(); if (!float.TryParse(l.Substring(i + 2, j - i - 2).Replace(".", "").Replace(",", ".").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return false; v *= sg; return true; }
    public DayPanel(int d, string how)
    {
        day = d; head = how; var l = new List<KeyValuePair<string, float>>(); foreach (var s in Game.I.ledger) { float v; string w; if (!Read(s, d, out v, out w)) continue; if (v > 0) a += v; else b -= v; l.Add(new KeyValuePair<string, float>(w, v)); } top = l.OrderByDescending(x => Mathf.Abs(x.Value)).Take(6).ToList(); var g = Game.I;
        if (Loans.Cur != null) next.Add(Loans.Left <= 0 ? "O empréstimo vence hoje: " + Game.Brl(Loans.Cur.left) : "Empréstimo: " + Game.Brl(Loans.Cur.left) + ", faltam " + Loans.Left + (Loans.Left == 1 ? " dia" : " dias")); int bx = Deliveries.I ? Deliveries.I.orders.Count : 0; if (bx > 0) next.Add(bx == 1 ? "1 caixa de peças a caminho" : bx + " caixas de peças a caminho"); foreach (var o in Dealer.Orders.Take(2)) next.Add(PartDB.Car(o.car).name + (o.day <= g.day ? " chega hoje" : " chega no dia " + o.day));
        if (Jobs.I.cur != null) next.Add("Serviço aberto: " + Jobs.I.cur.who); if (Jobs.I.offers.Count > 0) next.Add(Jobs.I.offers.Count == 1 ? "1 cliente esperando resposta no correio" : Jobs.I.offers.Count + " clientes esperando resposta no correio"); int wd = (g.day - 1) % 7; if (wd == 0 || wd == 3) next.Add("Hoje chega mercadoria nas lojas"); if (wd == 5) next.Add("Hoje tem exposição de carros na praça do Centro"); if (g.hunger > 60) next.Add("Você acordou com fome: tome café antes de sair"); if (next.Count == 0) next.Add("Nada marcado. O dia é seu.");
    }
    public void Draw()
    {
        float k = UI.Pop(t0, .5f); UI.Rect(new Rect(-700, 0, 3320, 1080), UI.Dk(.00f, .72f * k)); var r = new Rect(460, 150 + (1 - k) * 40, 1000, 780); UI.CreamPanel(r); UI.T(new Rect(r.x + 60, r.y + 36, 700, 56), "Resumo do dia " + day, UI.PaperH, 42); UI.T(new Rect(r.x + 60, r.y + 96, 880, 34), head, UI.PaperS, 21); UI.Img(new Rect(r.xMax - 250, r.y - 46, 200, 200), Girl.Chibi("hana", a - b > 0 ? "thumbs" : a - b < 0 ? "sad" : "sleepy"));
        string[] n = { "Entrou", "Saiu", "Sobrou" }; float[] v = { a, b, a - b }; for (int i = 0; i < 3; i++) { var q = new Rect(r.x + 60 + i * 296, r.y + 150, 282, 96); UI.Rect(q, UI.Dk(.25f, .08f)); UI.T(new Rect(q.x + 18, q.y + 10, 240, 28), n[i], UI.PaperS, 19); UI.T(new Rect(q.x + 18, q.y + 38, 250, 50), Game.Brl(v[i]), UI.PaperH, 32, TextAnchor.UpperLeft, i == 1 || v[i] < 0 ? Kit.Hex("a8322a") : Kit.Hex("2f7a3a")); }
        UI.T(new Rect(r.x + 60, r.y + 274, 420, 36), "O que mais pesou", UI.PaperH, 25); if (top.Count == 0) UI.T(new Rect(r.x + 60, r.y + 316, 420, 60), "Nem um centavo mudou de dono.", UI.PaperS, 20); for (int i = 0; i < top.Count; i++) { float y = r.y + 318 + i * 46; UI.T(new Rect(r.x + 60, y, 300, 40), top[i].Key, UI.PaperS, UI.Width(top[i].Key, UI.PaperS) > 300 ? 16 : 19, TextAnchor.MiddleLeft); UI.T(new Rect(r.x + 340, y, 140, 40), (top[i].Value > 0 ? "+" : "-") + Game.Brl(Mathf.Abs(top[i].Value)), UI.PaperS, 19, TextAnchor.MiddleRight, top[i].Value > 0 ? Kit.Hex("2f7a3a") : Kit.Hex("a8322a")); }
        UI.T(new Rect(r.x + 530, r.y + 274, 420, 36), "Para hoje", UI.PaperH, 25); for (int i = 0; i < next.Count && i < 7; i++) UI.T(new Rect(r.x + 530, r.y + 318 + i * 46, 420, 44), "•  " + next[i], UI.PaperS, 19, TextAnchor.MiddleLeft); if (UI.Button(new Rect(r.center.x - 160, r.yMax - 104, 320, 64), "Começar o dia", true, true, "wb_sunny", 24) || Input.GetKeyDown(KeyCode.Return) && Time.unscaledTime - t0 > .5f) Game.I.Close();
    }
}
