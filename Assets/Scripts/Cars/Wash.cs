using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

/// Bucket, soap and sponge. In the hand: left button rubs soap over the body, right button throws water. One bucket is good for six cars.
public class WashKit : FluidItem
{
    public const string Id = "sabao"; public const int Uses = 6; Transform sponge; ParticleSystem water, bub; AudioSource rub, pour; Vector3 last; Suds on; float near, sayT, vol, volW; bool hasLast; Vector3 spV; public Suds Now { get { return on; } }
    public static WashKit New(float uses, Vector3 pos)
    {
        var g = new GameObject("fluid_" + Id); g.transform.position = pos; var k = g.AddComponent<WashKit>(); k.type = Id; k.litres = uses; k.cap = Uses; var t = g.transform; var red = Kit.Mat(Kit.Hex("3a86d8"), .45f); var steel = Kit.Mat(Kit.Hex("c4c9d0"), .7f, .85f); var foam = Kit.Mat(Kit.Hex("fbfdff"), .25f, 0, null, 0);
        Kit.Cone(t, new Vector3(0, .13f, 0), .105f, .140f, .26f, red, null, 28); Kit.Torus(t, new Vector3(0, .26f, 0), .141f, .008f, red); Kit.Cyl(t, new Vector3(0, .262f, 0), .132f, .006f, foam, null, false, 28); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .02f + .011f * i; Kit.Ball(t, new Vector3(Mathf.Cos(a) * r, .268f, Mathf.Sin(a) * r), new Vector3(.062f, .040f, .058f) * (1.15f - i * .035f), foam); }
        var arc = new Vector3[9]; for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 8; arc[i] = new Vector3(Mathf.Cos(a) * .143f, .25f - Mathf.Sin(a) * .03f, -Mathf.Sin(a) * .13f); } Kit.Pipe(t, arc, .0035f, steel, 6);
        var b = Kit.Node(t, new Vector3(.155f, 0, .06f), "frasco").transform; Kit.Cyl(b, new Vector3(0, .07f, 0), .028f, .14f, Kit.Mat(Kit.Hex("f2c21e"), .5f), null, false, 18); Kit.Cyl(b, new Vector3(0, .152f, 0), .012f, .026f, Kit.Mat(Kit.Hex("f4f4f0"), .5f), null, false, 14); Kit.Text(b, new Vector3(0, .08f, -.0295f), "BRILHA", .017f, Kit.Hex("1c1c20"));
        k.sponge = Kit.Node(t, new Vector3(-.05f, .30f, .02f), "esponja", new Vector3(8, 20, 0)).transform; Kit.Box(k.sponge, Vector3.zero, new Vector3(.125f, .040f, .080f), Kit.Mat(Kit.Hex("ffd23a"), .05f, 0, null, .3f), false); Kit.Box(k.sponge, new Vector3(0, .025f, 0), new Vector3(.124f, .010f, .079f), Kit.Mat(Kit.Hex("2f9f5a"), .05f), false);
        k.Spout = new Vector3(0, .26f, -.13f); t.localScale = Vector3.one * .82f; k.MakePhysical(3); return k;
    }
    public override string Title { get { int n = Mathf.CeilToInt(litres - .001f); return "Balde, sabão e esponja  (" + (n <= 0 ? "acabou o sabão" : n == 1 ? "dá para 1 lavagem" : "dá para " + n + " lavagens") + ")"; } }
    static readonly Vector3 home = new Vector3(-.05f, .30f, .02f);
    void Rest() { if (sponge.parent != transform) { sponge.SetParent(transform, false); sponge.localPosition = home; sponge.localRotation = Quaternion.Euler(8, 20, 0); sponge.localScale = Vector3.one; } hasLast = false; }
    /// The nearest car under the crosshair, touched with an arm's length.
    static Car Aim(Ray r, out BodyRay.Hit hit, out Transform T)
    {
        Car best = null; float bd = 2.75f; hit = new BodyRay.Hit(); T = null; foreach (var c in Car.All) { if (!c || c.driver) continue; var t = c.Moto ? c.lean : c.transform; if ((c.transform.position - r.origin).sqrMagnitude > 36) continue; var o = t.InverseTransformPoint(r.origin); var d = t.InverseTransformDirection(r.direction); var h = BodyRay.Of(c.def).Cast(o, d, 3); if (!h.ok) continue; float q = (h.p - o).magnitude; if (q < bd) { bd = q; best = c; hit = h; T = t; } } return best;
    }
    /// Called every frame by the player while the bucket is in the hand. Returns the text for the crosshair.
    public string Tick(Player p) { var t = Tick(new Ray(p.cam.transform.position, p.cam.transform.forward), In.GetMouseButton(0), In.GetMouseButton(1), Time.deltaTime); return t ?? (p.target ? null : "Na mão:  " + Title + "\n<color=#e5daed>Chegue perto de um carro sujo. [G] soltar</color>"); }
    public string Tick(Ray ray, bool soap, bool rinse, float dt)
    {
        BodyRay.Hit h; Transform T; near = .12f; var c = Aim(ray, out h, out T); string text = null; float move = 0; bool wet = false;
        if (!c) Rest();
        else
        {
            var s = c.GetComponent<Suds>(); bool dirty = c.dirt > .04f; if (!dirty && !s) { Rest(); text = c.def.name + "\n<color=#a8ffb0>Já está limpinho</color>"; }
            else if (!s && litres <= 0) { Rest(); text = "Acabou o sabão\n<color=#e5daed>Na Akemi, no posto ou no computador tem outro</color>"; }
            else
            {
                var at = T.TransformPoint(h.p); var n = T.TransformDirection(h.n); if (soap && !rinse) { if (!s) { s = Suds.On(c); litres = Mathf.Max(0, Mathf.Round(litres - 1)); } move = hasLast ? Mathf.Min(.25f, (h.p - last).magnitude) : 0; if (hasLast && move > .001f) { int st = Mathf.CeilToInt(move / .09f); for (int i = 1; i <= st; i++) s.Rub(Vector3.Lerp(last, h.p, i / (float)st), h.n, .29f, dt * 1.3f / st + move * 3.6f / st, dt * 2.5f / st + move * 6 / st); } else s.Rub(h.p, h.n, .29f, dt * .5f, dt * 2); if (sponge.parent) { sponge.SetParent(null, true); } var want = at + n * .028f + p_(ray) * Mathf.Sin(Time.time * 17) * .012f; sponge.position = Vector3.Lerp(sponge.position, want, 1 - Mathf.Exp(-dt * 26)); sponge.rotation = Quaternion.Slerp(sponge.rotation, Quaternion.LookRotation(Vector3.Cross(n, p_(ray)), n) * Quaternion.Euler(180, 0, 0), 1 - Mathf.Exp(-dt * 18)); last = h.p; hasLast = true; if (bub == null) { bub = Fx.PS(null, at, false, new Color(1, 1, 1, .8f), .035f, 1.2f, .7f, .35f, .25f, 0, 60); } bub.transform.position = at; bub.transform.rotation = Quaternion.LookRotation(n); }
                else { if (!(soap && rinse)) Rest(); if (rinse && s) { wet = true; s.Rinse(h.p, h.n, .46f, dt * 2.6f); if (water == null) { water = Fx.PS(null, at, false, new Color(.86f, .95f, 1, .55f), .05f, 2.2f, .42f, 5.5f, 1.1f, 0, 5); } var o = ray.origin + Vector3.Cross(Vector3.up, ray.direction).normalized * .22f - Vector3.up * .28f; water.transform.position = o; water.transform.rotation = Quaternion.LookRotation(at + Vector3.up * .10f - o); } }
                if (s && s.Done) { s.Finish(); litres = Mathf.Max(0, litres); } on = s; int cl = s ? Mathf.RoundToInt(s.Clean * 100) : 0; text = "Lavando: " + c.def.name + (s ? "   " + Mathf.Min(100, Mathf.RoundToInt(s.Clean / Suds.Enough * 100)) + "%" : "") + "\n" + (s && s.Clean >= Suds.Enough ? "<color=#a8ffb0>Tudo ensaboado!</color> Segure o botão direito e tire a espuma" + (s.Foamy > .05f ? "  (" + Mathf.RoundToInt(s.Foamy * 100) + "%)" : "") : "<color=#e5daed>Segure o botão esquerdo e esfregue   [botão direito] jogar água</color>");
            }
        }
        if (bub) { var e = bub.emission; e.rateOverTime = move > .004f ? 26 : 0; } if (water) { var e = water.emission; e.rateOverTime = wet ? 130 : 0; }
        Sounds(Mathf.Clamp01(move / Mathf.Max(.001f, dt) * .9f), wet ? 1 : 0, dt); return text;
    }
    static Vector3 p_(Ray r) { return Vector3.Cross(Vector3.up, r.direction).normalized; }
    void Sounds(float v, float w, float dt)
    {
        vol = Mathf.MoveTowards(vol, v, dt * 7); volW = Mathf.MoveTowards(volW, w, dt * 6); if (vol > 0 && !rub) rub = Sfx.Loop("scrub", transform, Vector3.zero, 0, 12); if (volW > 0 && !pour) pour = Sfx.Loop("pour_water", transform, Vector3.zero, 0, 14);
        if (rub) { rub.volume = vol * .42f * Settings.SfxVol; rub.pitch = .85f + vol * .35f; if (vol <= 0 && rub.isPlaying) rub.Pause(); else if (vol > 0 && !rub.isPlaying) rub.Play(); } if (pour) { pour.volume = volW * .8f * Settings.SfxVol; pour.pitch = .8f; if (volW <= 0 && pour.isPlaying) pour.Pause(); else if (volW > 0 && !pour.isPlaying) pour.Play(); }
    }
    void Update() { if (near <= 0) return; near -= Time.deltaTime; if (near <= 0) { Rest(); if (bub) { var e = bub.emission; e.rateOverTime = 0; } if (water) { var e = water.emission; e.rateOverTime = 0; } vol = volW = 0; Sounds(0, 0, 1); } }
    void OnDestroy() { if (sponge && sponge.parent == null) Destroy(sponge.gameObject); if (bub) Destroy(bub.gameObject); if (water) Destroy(water.gameObject); }
}

/// Foam and clean patches on one car: a small picture (red = how much dirt is left, green = foam) that the car shaders lay over the body from five sides, like the stickers. It lives only while somebody washes.
public class Suds : MonoBehaviour
{
    public const int N = 256; public const float Enough = .80f; Car car; Texture2D tex; byte[] px; bool changed; float L, W, H, away, checkT; Vector3[] sp, sn; int[] at; public float Clean, Foamy; float start; static readonly Dictionary<string, KeyValuePair<Vector3[], Vector3[]>> probes = new Dictionary<string, KeyValuePair<Vector3[], Vector3[]>>();
    static readonly int WT = Shader.PropertyToID("_WashTex"), WO = Shader.PropertyToID("_WashOn"), WA = Shader.PropertyToID("_WashA"), WB = Shader.PropertyToID("_WashB");
    public static Suds On(Car c)
    {
        var s = c.GetComponent<Suds>(); if (s) return s; s = c.gameObject.AddComponent<Suds>(); s.car = c; var d = c.def; s.L = d.len + .24f; s.W = d.wid + .2f; s.H = d.hgt + .12f; s.start = c.dirt; s.tex = new Texture2D(N, N, TextureFormat.RG16, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "espuma" }; s.px = new byte[N * N * 2]; for (int i = 0; i < N * N; i++) s.px[i * 2] = 255; s.Send();
        KeyValuePair<Vector3[], Vector3[]> k; if (!probes.TryGetValue(d.id, out k)) { List<Vector3> P, Q; BodyRay.Of(d).Probe(240, out P, out Q); probes[d.id] = k = new KeyValuePair<Vector3[], Vector3[]>(P.ToArray(), Q.ToArray()); } s.sp = k.Key; s.sn = k.Value; s.at = new int[s.sp.Length]; for (int i = 0; i < s.at.Length; i++) { int f = Wrap.FaceOf(s.sn[i]); float a, b; Wrap.Local(f, s.sp[i], out a, out b); var t = s.Texel(f, a, b); s.at[i] = Mathf.Clamp((int)t.y, 0, N - 1) * N + Mathf.Clamp((int)t.x, 0, N - 1); }
        foreach (var m in new[] { c.body.paint, c.body.trim, c.body.light, c.body.glass }) { m.SetTexture(WT, s.tex); m.SetVector(WA, new Vector4(s.L / 2, s.H, s.W / 2, 0)); m.SetVector(WB, new Vector4(1 / (s.L + s.W), 1 / (2 * s.H + s.W), 0, 0)); m.SetFloat(WO, 1); } return s;
    }
    Vector2 Texel(int f, float a, float b) { var q = f < 2 ? new Vector2(L / 2 + a, b + (f == 0 ? H : 0)) : f == 2 ? new Vector2(L / 2 - b, 2 * H + W / 2 + a) : new Vector2(L + W / 2 + a, b + (f == 4 ? H : 0)); return new Vector2(q.x / (L + W) * N, q.y / (2 * H + W) * N); }
    static readonly Vector3[] Nm = { Vector3.left, Vector3.right, Vector3.up, Vector3.forward, Vector3.back };
    void Brush(Vector3 p, Vector3 n, float R, System.Action<int, float> dot)
    {
        for (int f = 0; f < 5; f++)
        {
            if (Vector3.Dot(n, Nm[f]) < .22f) continue; float a, b; Wrap.Local(f, p, out a, out b); var c = Texel(f, a, b); var lo = Texel(f, f == 2 ? -W / 2 : f < 2 ? -L / 2 : -W / 2, f == 2 ? L / 2 : 0); var hi = Texel(f, f == 2 ? W / 2 : f < 2 ? L / 2 : W / 2, f == 2 ? -L / 2 : H); float rx = R / (L + W) * N, ry = R / (2 * H + W) * N; int x0 = Mathf.Max(Mathf.CeilToInt(lo.x), Mathf.FloorToInt(c.x - rx)), x1 = Mathf.Min(Mathf.FloorToInt(hi.x) - 1, Mathf.CeilToInt(c.x + rx)), y0 = Mathf.Max(Mathf.CeilToInt(lo.y), Mathf.FloorToInt(c.y - ry)), y1 = Mathf.Min(Mathf.FloorToInt(hi.y) - 1, Mathf.CeilToInt(c.y + ry));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float dx = (x + .5f - c.x) / rx, dy = (y + .5f - c.y) / ry, q = 1 - (dx * dx + dy * dy); if (q > 0) dot((y * N + x) * 2, Mathf.Min(1, q * 1.8f)); }
        }
        changed = true;
    }
    float ka, kb; System.Action<int, float> rubA, rinseA;
    public void Rub(Vector3 p, Vector3 n, float R, float dirt, float foam) { ka = dirt * 255; kb = foam * 255; if (rubA == null) rubA = (i, k) => { px[i] = (byte)Mathf.Max(0, px[i] - ka * k); px[i + 1] = (byte)Mathf.Min(255, px[i + 1] + kb * k); }; Brush(p, n, R, rubA); away = 0; }
    public void Rinse(Vector3 p, Vector3 n, float R, float v) { ka = v * 255; if (rinseA == null) rinseA = (i, k) => { px[i + 1] = (byte)Mathf.Max(0, px[i + 1] - ka * k); }; Brush(p, n, R, rinseA); away = 0; }
    void Send() { tex.SetPixelData(px, 0); tex.Apply(false); changed = false; }
    /// Enough soaped and (nearly) all foam washed off.
    public bool Done { get { return Clean >= Enough && Foamy < .05f; } }
    public void Count() { int c = 0, f = 0; for (int i = 0; i < at.Length; i++) { if (px[at[i] * 2] < 110) c++; if (px[at[i] * 2 + 1] > 70) f++; } Clean = c / (float)Mathf.Max(1, at.Length); Foamy = f / (float)Mathf.Max(1, at.Length); }
    void LateUpdate()
    {
        if (changed) Send(); float dt = Time.deltaTime; if ((checkT -= dt) < 0) { checkT = .15f; Count(); } var p = Game.I.player; bool far = car.driver || (p.transform.position - transform.position).sqrMagnitude > 200; away = far ? away + dt : 0; if (away > (car.driver ? 0 : 6)) Leave();
    }
    /// Walked off in the middle: what was rubbed stays a little cleaner.
    void Leave() { Count(); car.dirt = Mathf.Max(0, car.dirt * (1 - Clean * .9f)); if (Clean > .15f) Game.I.Say("A lavagem do " + car.def.name + " ficou pela metade. A espuma secou.", UI.Yellow); DestroyImmediate(this); }
    /// Clean: a sparkle, a good feeling and a car that is worth a little more.
    public void Finish()
    {
        var c = car; float was = start; var j = Jobs.I ? Jobs.I.cur : null; DestroyImmediate(this); c.Wash(); if (j != null && Jobs.I.car == c) j.washed = true; Sparkle.On(c); Sfx.Play("coin", .8f, 1.2f); StoryBus.Fire("hand_wash:" + c.def.id, was); StoryBus.Fire("feat:lavou1", 1); Story.Add("lavagens", 1); if (Story.V("lavagens") >= 10) StoryBus.Fire("feat:lavou10", 1); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 2);
        Game.I.Say(c.job != null ? "Brilhando! " + (j != null ? j.who : "A dona") + " vai notar, e a gorjeta também." : "Brilhando! Carro limpo vale mais e impressiona os jurados.", UI.Green);
    }
    void OnDestroy() { if (car && car.body != null && car.body.paint) foreach (var m in new[] { car.body.paint, car.body.trim, car.body.light, car.body.glass }) if (m) { m.SetFloat(WO, 0); m.SetTexture(WT, null); } if (tex) Destroy(tex); }
}

/// Little stars that run over a freshly washed body.
public class Sparkle : MonoBehaviour
{
    Car c; float t, next; ParticleSystem ps; List<Vector3> P, Q; public static void On(Car c) { var s = c.gameObject.AddComponent<Sparkle>(); s.c = c; BodyRay.Of(c.def).Probe(240, out s.P, out s.Q); s.ps = Fx.PS(null, c.transform.position, true, new Color(1, .97f, .8f, 1), .09f, 1.4f, .55f, .05f, 0, 0, 20); }
    void Update() { t += Time.deltaTime; if (t > 2.6f || P.Count == 0) { Destroy(ps.gameObject, 1); Destroy(this); return; } next -= Time.deltaTime; while (next < 0) { next += .035f; int i = Random.Range(0, P.Count); ps.transform.position = (c.Moto ? c.lean : c.transform).TransformPoint(P[i] + Q[i] * .03f); ps.Emit(1); } }
}
