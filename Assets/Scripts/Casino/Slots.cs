using System.Collections.Generic;
using UnityEngine;

/// Progressive jackpot shared by every slot machine and shown on the big sign.
public static class Jackpot
{
    public const float Seed = 5000; static float pot = Seed + 2480; static TextMesh sign; static int shown = -1;
    public static float Pot { get { return pot; } }
    public static void Bind(TextMesh t) { sign = t; shown = -1; Show(); }
    public static void Feed(float v) { pot += v; Show(); }
    /// Bets of R$ 100 or more take the whole pot; smaller ones a proportional share (so every bet size has the same odds).
    public static float Take(int bet) { float v = Mathf.Round(pot * Mathf.Min(1, bet / 100f)); pot = Mathf.Max(Seed, pot - v); Show(); return v; }
    static void Show() { int v = Mathf.FloorToInt(pot); if (v == shown || !sign) return; shown = v; sign.text = Game.Brl(v); }
}

/// Three-reel "caça-níquel".
///
/// Each reel stops on symbol i with probability W[i]/40, so there are 40^3 = 64000 equally likely results.
///   three of a kind: 8*150 + 27*100 + 64*60 + 125*35 + 216*25 + 216*18 + 216*14 + 512*10          = 29547
///   exactly two of the last symbol (pays 2x):      3*8*8*32 = 6144 results  * 2                    = 12288
///   exactly two of any other symbol (bet back 1x): sum of 3*w*w*(40-w)                             = 16824
///   fixed return = 58659 / 64000 = 91.65 %
/// Progressive: 1.5 % of every bet goes into the pot (all of it is eventually paid out) and the R$ 5000 re-seed adds at most
/// (1/8000)*5000/100 = 0.6 %.  Total RTP = 93.2 % to 93.8 %.  About 38 % of the spins pay something.
[DefaultExecutionOrder(200)]
public class SlotMachine : Seat
{
    static readonly int[] W = { 2, 3, 4, 5, 6, 6, 6, 8 }, Triple = { 150, 100, 60, 35, 25, 18, 14, 10 }, Bets = { 5, 10, 25, 50, 100, 250, 500, 1000 };
    static readonly string[] girls = { "", "sakura", "luna", "mika", "yuki", "hana", "bia", "" };
    // themes: 0 car parts, 1 girls, 2 animals, 3 fruit. Themes 2 and 3 are repainted cabinets.
    static readonly string[] names = { "TURBO SETE", "GAROTAS DA SORTE", "BICHO DA SORTE", "SALADA MISTA" }, nice = { "Turbo Sete", "Garotas da Sorte", "Bicho da Sorte", "Salada Mista" }, glows = { "ffb02e", "ff5fc0", "7dff9a", "5fd8ff" }, paint = { "", "", "1f7a4a", "1c5fa8" }; static readonly int[] beasts = { 15, 21, 13, 9, 16, 17, 22, 4 };
    static readonly string[] payText = { "150x + JACKPOT", "100x", "60x", "35x", "25x", "18x", "14x", "10x" };
    static readonly Texture2D[] strips = new Texture2D[4]; static readonly bool[] complete = new bool[4]; static Mesh reelMesh;
    int theme, betIx = 1, stake, stopped, winLine; string msg = "BOA SORTE!"; float t = -1, flash, lever, idle, leverT = -1; bool demo, info; Transform arm, tr; TextMesh screen, betText; Renderer line; Material lineM; readonly Transform[] btn = new Transform[3]; readonly float[] push = new float[3]; public static readonly List<SlotMachine> All = new List<SlotMachine>(); public static bool Bot; static Near near; static readonly Queue<Transform> coins = new Queue<Transform>(); readonly Material[] mat = new Material[3];
    readonly float[] pos = new float[3], from = new float[3], to = new float[3]; readonly int[] res = new int[3];

    // ---------- reel art: 8 cells stacked bottom to top ----------
    static Texture2D Strip(int th)
    {
        if (strips[th] && complete[th]) return strips[th]; const int N = 128; var px = new Color[N * N * 8]; complete[th] = true;
        for (int s = 0; s < 8; s++)
        {
            Color bg = Color.Lerp(Kit.Hex("fff7ee"), Color.HSVToRGB((s * .13f + th * .4f) % 1, .35f, 1), .45f); Color[] face = null; string id = th == 1 ? girls[s] : "";
            if (id != "") { var tx = Girl.Portrait(id); if (tx) face = Grab(tx, N); else complete[th] = false; }
            int icon = th == 0 ? s : s == 0 ? 8 : 9;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1; Color c = Color.Lerp(bg, Color.white, .35f * (1 - u * u - v * v)); if (id == "" || face == null) c = th == 2 ? Art.Animal(beasts[s], u * 1.12f, v * 1.12f, c) : th == 3 ? Art.Fruit(s, u * 1.12f, v * 1.12f, c) : Art.Icon(icon, u * 1.12f, v * 1.12f, c); else { var f = face[y * N + x]; c = Color.Lerp(c, new Color(f.r, f.g, f.b), f.a); }
                    if (y < 2 || y > N - 3) c = Color.Lerp(c, Art.GoldC, .8f); c.a = 1; px[(s * N + y) * N + x] = c;
                }
        }
        if (!strips[th]) strips[th] = new Texture2D(N, N * 8, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 }; strips[th].SetPixels(px); strips[th].Apply(true); return strips[th];
    }
    static Color[] Grab(Texture tx, int n)
    {
        var rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = RenderTexture.active; Graphics.Blit(tx, rt); RenderTexture.active = rt; var t2 = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t2.ReadPixels(new Rect(0, 0, n, n), 0, 0); t2.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); var p = t2.GetPixels(); Object.Destroy(t2); return p;
    }

    // ---------- cabinet ----------
    public static void Build(Transform stat, Transform dyn, Vector3 at, float yaw, int theme, int number)
    {
        Transform s = Kit.Node(stat, at, "slot", new Vector3(0, yaw, 0)).transform, d = Kit.Node(dyn, at, "slot", new Vector3(0, yaw, 0)).transform; var m = d.gameObject.AddComponent<SlotMachine>(); m.theme = theme;
        m.tr = d; All.Add(m); Color glow = Kit.Hex(glows[theme]); var cab = Kit.Model("Models/fun/slot" + (theme == 1 ? 1 : 0), s, Vector3.zero); if (theme > 1) foreach (var r in cab.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i].name.Contains("b3202f")) ms[i] = Kit.Mat(Kit.Hex(paint[theme]), .78f, .25f, null, .03f); else if (ms[i].name.Contains("C=ffb02e")) ms[i] = Kit.Glow(glow, 1.6f); r.sharedMaterials = ms; } m.arm = Kit.Model("Models/fun/lever", d, new Vector3(-.43f, .99f, .17f)).transform; Kit.Model("Models/fun/stool", s, new Vector3(0, 0, .82f));
        Art.Text(s, new Vector3(0, 2.17f, .118f), names[theme], theme == 0 ? .1f : theme == 1 ? .062f : .072f, Kit.Hex("ffe9a8")); Art.Text(s, new Vector3(.3f, .16f, .335f), "Nº " + number, .03f, Art.GoldC); m.screen = Art.Text(d, new Vector3(0, 1.8f, .147f), "", .034f, Kit.Hex("ffe27a")); m.screen.transform.localEulerAngles = new Vector3(-7, 180, 0);
        for (int i = 0; i < 8; i++) Art.Text(s, new Vector3(-.03f, .585f - i * .042f, .2935f + i * .0004f), payText[i], .023f, i == 0 ? Kit.Hex("ffd84d") : Color.white).anchor = TextAnchor.MiddleLeft; Art.Text(s, new Vector3(0, .252f, .297f), "par de baixo 2x  •  outros pares 1x", .017f, Kit.Hex("ffc4de"));
        for (int i = 0; i < 3; i++) { var bt = Kit.Node(d, new Vector3(.2f - i * (i == 2 ? .185f : .14f), .905f, .262f), "btn" + i, new Vector3(23, 0, 0)).transform; float w = i == 2 ? .19f : .1f; Kit.Box(bt, Vector3.zero, new Vector3(w, .026f, .085f), Kit.Mat(i == 2 ? Kit.Hex("ff3b6b") : Kit.Hex("ffd35a"), .7f, 0, (i == 2 ? Kit.Hex("ff3b6b") : Kit.Hex("ffb52e")) * .55f, 0), false); Kit.Text(bt, new Vector3(0, .0145f, 0), i == 0 ? "-" : i == 1 ? "+" : "GIRAR", i == 2 ? .042f : .06f, i == 2 ? Color.white : Kit.Hex("5a2a10"), new Vector3(90, 180, 0)); m.btn[i] = bt; }
        m.lineM = Kit.NewMat(Color.black, .3f, 0, glow * 1.6f, 0); foreach (float y in new[] { 1.19f, 1.37f }) Kit.Box(d, new Vector3(0, y, .139f), new Vector3(.58f, .006f, .004f), m.lineM, false);
        // reels: gently curved, showing 3 of the 8 cells
        if (!reelMesh) { var b = new Art.MB(); for (int i = 0; i < 8; i++) { float a0 = (i / 8f - .5f), a1 = ((i + 1) / 8f - .5f); Vector3 l0 = new Vector3(.09f, a0 * .48f, -a0 * a0 * .06f), l1 = new Vector3(.09f, a1 * .48f, -a1 * a1 * .06f), rr = new Vector3(-.18f, 0, 0); float v0 = i / 8f * .375f, v1 = (i + 1) / 8f * .375f; b.Tri(l0, new Vector2(0, v0), l1, new Vector2(0, v1), l1 + rr, new Vector2(1, v1)); b.Tri(l0, new Vector2(0, v0), l1 + rr, new Vector2(1, v1), l0 + rr, new Vector2(1, v0)); } reelMesh = b.Build(); reelMesh.RecalculateNormals(); }
        var tex = Strip(theme); var pi = new Art.MB(); for (int i = 0; i < 8; i++) { float y = .585f - i * .042f, z = .2925f; for (int k = 0; k < 3; k++) { float x0 = .235f - k * .042f, x1 = x0 - .038f; Vector2 a = new Vector2(0, i / 8f), c2 = new Vector2(1, (i + 1) / 8f); pi.Tri(new Vector3(x0, y - .019f, z), a, new Vector3(x0, y + .019f, z), new Vector2(0, c2.y), new Vector3(x1, y + .019f, z), c2); pi.Tri(new Vector3(x0, y - .019f, z), a, new Vector3(x1, y + .019f, z), c2, new Vector3(x1, y - .019f, z), new Vector2(1, a.y)); } } var pm = pi.Build(); pm.RecalculateNormals(); Kit.MeshObj(s, pm, Kit.TexMat(tex, .3f, null, new Color(.7f, .7f, .7f), Color.white * .45f), Vector3.zero); for (int i = 0; i < 3; i++) { m.pos[i] = (number * 3 + i * 5) % 8; m.mat[i] = Kit.TexMat(tex, .4f, new Vector2(1, 1), new Color(.6f, .6f, .6f), Color.white * .62f); Kit.MeshObj(d, reelMesh, m.mat[i], new Vector3(.19f - i * .19f, 1.28f, .134f)); m.Apply(i); }
        Art.Hit(d, new Vector3(0, 1.1f, 0), new Vector3(.8f, 2.2f, .68f), () => "[E] Jogar no caça-níquel " + nice[theme], _ => { Strip(theme); m.Sit(); }); m.Show();
    }
    void Apply(int i) { mat[i].mainTextureOffset = new Vector2(0, Mathf.Repeat((pos[i] - 1) / 8, 1)); }

    // ---------- play ----------
    static int Roll() { int r = Random.Range(0, 40); for (int i = 0; i < 8; i++) { r -= W[i]; if (r < 0) return i; } return 7; }
    void Spin()
    {
        if (t >= 0) { if (!demo) return; t = -1; } demo = false; int b = Bets[betIx]; if (!Casino.Take(b, "Caça-níquel")) return; stake = b; Jackpot.Feed(b * .015f); stopped = 0; winLine = 0; msg = "Girando..."; Sfx.At("coin", tr.position + Vector3.up); Sfx.At("spin", tr.position + Vector3.up, .5f); Roll3(); Show();
    }
    void Roll3()
    {
        for (int i = 0; i < 3; i++) { res[i] = Roll(); from[i] = pos[i]; float b0 = Mathf.Floor(pos[i]) + 16 + i * 8; to[i] = b0 + Mathf.Repeat(res[i] - b0, 8); } t = 0;
    }
    void Update()
    {
        Anim(); if (t < 0) { idle -= Time.deltaTime; if (idle < 0 && !Seated && near.Is) { idle = Random.Range(9f, 30f); demo = true; winLine = 0; flash = 0; msg = "JOGUE AQUI!"; Roll3(); Show(); } return; }
        t += Time.deltaTime;
        for (int i = 0; i < 3; i++)
        {
            float T = 1.1f + i * .55f, x = t / T; if (x < 1) pos[i] = Mathf.Lerp(from[i], to[i], 1 - Mathf.Pow(1 - x, 1.5f)); else { float k = Mathf.Clamp01((t - T) / .22f); pos[i] = to[i] + .14f * Mathf.Sin(k * Mathf.PI) * (1 - k); if (stopped == i) { stopped++; Sfx.At("reel", tr.position + Vector3.up, demo ? .25f : 1); } }
            Apply(i);
        }
        if (t > 2.45f) { t = -1; if (demo) { demo = false; for (int i = 0; i < 3; i++) { pos[i] = res[i]; Apply(i); } } else Settle(); Show(); }
    }
    // runs exactly once per paid spin, also when the player has already walked away
    void Settle()
    {
        for (int i = 0; i < 3; i++) { pos[i] = res[i]; Apply(i); } int a = res[0], b = res[1], c = res[2]; float win = 0;
        if (a == b && b == c)
        {
            win = Triple[a] * stake; winLine = 3; flash = 3; msg = "TRÊS IGUAIS!  +" + Game.Brl(win);
            if (a == 0) { float j = Jackpot.Take(stake); win += j; msg = "JACKPOT!!!  +" + Game.Brl(win); Game.I.Say("JACKPOT! " + Game.Brl(win) + " — parabéns!", Art.GoldC); Casino.Bar.Say("JACKPOT! Guaraná pra todo mundo! ...você paga, né?", "Surprised", !Seated); StoryBus.Fire("slot_jackpot", win); }
            Sfx.Play("win");
        }
        else if (a == b || b == c || a == c) { int s = a == b || a == c ? a : b; win = (s == 7 ? 2 : 1) * stake; winLine = 2; flash = 1.2f; msg = s == 7 ? "Par da sorte!  +" + Game.Brl(win) : "Um par: aposta devolvida."; }
        else msg = "Quase! Tenta de novo?";
        if (win > 0) { Casino.Give(win, "Caça-níquel"); StartCoroutine(Pour(Mathf.Clamp((int)(win / stake) * 3, 3, 40))); } if (!Seated) Game.I.Say("Caça-níquel: " + msg);
    }
    /// Coins tumble into the tray (visual only).
    System.Collections.IEnumerator Pour(int n)
    {
        for (int i = 0; i < n; i++) { Transform c; if (coins.Count > 40) c = coins.Dequeue(); else c = Kit.Cyl(null, Vector3.zero, .017f, .004f, Art.Gold, null, false, 14, "coin").transform; if (!c) continue; coins.Enqueue(c); c.SetParent(tr, false); c.localPosition = new Vector3(Random.Range(-.03f, .03f), .27f, .30f); c.localRotation = Random.rotation; Tw.Move(c, new Vector3(Random.Range(-.17f, .17f), .186f + i % 6 * .0025f, Random.Range(.325f, .385f)), Quaternion.Euler(Random.Range(-12, 12), Random.Range(0, 360), Random.Range(-12, 12)), .28f, .03f); Sfx.At("chips", tr.position + Vector3.up * .3f, .5f, Random.Range(1.1f, 1.5f)); yield return new WaitForSeconds(.045f); }
    }
    void Show() { if (screen) screen.text = Lang.T(msg + "\n<size=52>APOSTA R$ " + Bets[betIx] + (Seated ? "   •   JACKPOT " + Game.Brl(Mathf.Floor(Jackpot.Pot)) : "") + "</size>"); }
    void Anim()
    {
        if (!near) near = Near.On(gameObject, tr.position, 16); if (leverT >= 0) { leverT += Time.deltaTime; float k = leverT < .18f ? leverT / .18f : 1 - (leverT - .18f) / .45f; if (leverT > .63f) { leverT = -1; k = 0; } arm.localEulerAngles = new Vector3(Mathf.SmoothStep(0, 1, k) * 72, 0, 0); }
        for (int i = 0; i < 3; i++) if (push[i] > 0) { push[i] = Mathf.Max(0, push[i] - Time.deltaTime * 5); var p = btn[i].localPosition; p.y = .905f - push[i] * .012f; btn[i].localPosition = p; }
        if (flash > 0) { flash -= Time.deltaTime; lineM.SetColor("_Emission", Mathf.Repeat(flash * 6, 1) < .5f ? Color.white * 2.5f : Kit.Hex("ffd84d") * 1.5f); if (flash <= 0) lineM.SetColor("_Emission", Kit.Hex(glows[theme]) * 1.6f); }
    }
    void Bet(int d) { if (t >= 0 && !demo) return; push[d < 0 ? 0 : 1] = 1; betIx = Mathf.Clamp(betIx + d, 0, 7); Sfx.Play("tick"); msg = "Boa sorte!"; Show(); }
    void Pull(bool l) { if (t >= 0 && !demo) return; if (l) { leverT = 0; Sfx.Play("clunk", .5f); } else push[2] = 1; Spin(); }
    protected override void OnSit() { sway = 7; info = false; idle = 12; msg = "BOA SORTE!"; Show(); }
    protected override void OnLeave() { idle = 14; Show(); } // the reels keep turning in the room and Update settles the bet
    protected override void View() { eye = tr.TransformPoint(info ? new Vector3(0, .78f, 1.0f) : new Vector3(-.05f, 1.50f, 1.06f)); look = tr.TransformPoint(info ? new Vector3(0, .44f, .28f) : new Vector3(0, 1.41f, .1f)); fov = info ? 42 : 56; }
    float botT; void LateUpdate()
    {
        SeatCam(); if (!Seated || Game.I.paused) return; if (Bot && t < 0 && (botT += Time.deltaTime) > .5f) { botT = 0; Pull(Random.value < .5f); } if (Input.GetKeyDown(KeyCode.Space)) Pull(false); if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Bet(-1); if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Bet(1); if (Input.GetKeyDown(KeyCode.P)) info = !info;
        if (Click()) { var r = MouseRay; float best = .07f; int hit = -1; for (int i = 0; i < 3; i++) { var c = btn[i].position; float d = Vector3.Cross(r.direction, c - r.origin).magnitude; if (d < (i == 2 ? .1f : best)) { hit = i; if (i < 2) best = d; } } var k = arm.TransformPoint(new Vector3(.05f, .37f, 0)); var k2 = arm.TransformPoint(new Vector3(-.05f, .37f, 0)); if (Mathf.Min(Vector3.Cross(r.direction, k - r.origin).magnitude, Vector3.Cross(r.direction, k2 - r.origin).magnitude) < .1f) hit = 3; if (hit == 0) Bet(-1); else if (hit == 1) Bet(1); else if (hit >= 2) Pull(hit == 3); }
    }
    protected override void Overlay() { if (winLine > 0 && flash > 0 && t < 0) { float w = TextW(msg, 38) + 80; PillAt(new Rect(960 - w / 2, 890, w, 70), msg, 38, Ink, UI.Yellow); } Hint("[A] [D] Aposta: R$ " + Bets[betIx]); Hint(info ? "[P] Voltar aos rolos" : "[P] Ver prêmios", () => info = !info); Hint(t >= 0 && !demo ? "..." : "[Espaço] Girar", () => Pull(false), true); Hint("[E] Sair", Leave); }
}
