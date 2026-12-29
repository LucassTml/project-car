using System;
using System.Collections.Generic;
using UnityEngine;

/// The water itself: how high the swell is, the look from below, splashes, cars that end up in the sea, and the boat that fetches tired swimmers.
[DefaultExecutionOrder(90)] public class Agua : MonoBehaviour
{
    public static Agua I; GameObject below, rays; Material rayMat, belowMat; bool under; float drips, checkT, farT, bubbleT; AudioLowPassFilter dull; public static bool Under { get { return I && I.under; } }
    public static void Build(Transform g, Mesh sea)
    {
        I = Kit.Node(g, Vector3.zero, "agua").AddComponent<Agua>(); I.belowMat = new Material(Kit.Sh("AguaBaixo")); I.below = Kit.MeshObj(I.transform, sea, I.belowMat, Vector3.zero, null, null, "mar_baixo"); var r = I.below.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; I.below.SetActive(false);
        // light shafts: crossed cards, top edge at the surface
        var b = new MB(); var rn = new System.Random(3); for (int i = 0; i < 9; i++) { float a = i * 40 * Mathf.Deg2Rad, d = 2.5f + (float)rn.NextDouble() * 7, w = .5f + (float)rn.NextDouble() * .9f; var o = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); var s = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * w; var k = new Vector3(1.6f, -7, .9f); b.Quad(o - s, o + s, o + s * 1.7f + k, o - s * 1.7f + k, Vector3.up, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0)); var c = new Color32((byte)(i * 27), 0, 0, 255); for (int q = 0; q < 4; q++) b.c.Add(c); }
        I.rayMat = new Material(Kit.Sh("AguaRaio")); I.rays = Kit.MeshObj(I.transform, b.Mesh(), I.rayMat, Vector3.zero, null, null, "raios"); I.rays.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; I.rays.SetActive(false); SaveGame.Register("agua", () => Player.SwumText, Player.SwumLoad);
    }

    /// Night fog on the open sea, 0..1 (mission of the lighthouse).
    public static float Haze;
    // ---------- the swell (the same sum as in the shaders) ----------
    /// Height of the swell above the middle water line. _Time.y in shaders is the time since the level was loaded.
    public static float Swell(float x, float z) { float t = Time.timeSinceLevelLoad; return (Mathf.Sin(x * .11f + t * .9f) + Mathf.Sin(z * .17f - x * .05f + t * 1.25f)) * .09f + Mathf.Sin(x * .21f + z * .27f + t * 1.9f) * .05f; }
    public static float Wave(Vector3 p) { return Swell(p.x, p.z); }
    public static bool SeaAt(float x, float z) { return z < -262 && z > -700 && x > -700 && x < 60; }
    /// Is there open water here? level = height of its surface, depth = water under it.
    public static bool At(Vector3 p, out float level, out float depth)
    {
        level = depth = 0; if (SeaAt(p.x, p.z)) { depth = Land.Sea - Land.Y(p.x, p.z); if (depth <= .02f) return false; float w = Swell(p.x, p.z) * Mathf.Clamp01(depth * .6f); level = Land.Sea + w; depth += w; return p.y < level + 6 && p.y > -40; }
        float ex = (p.x - Falls.Pool.x) / Falls.Rx, ez = (p.z - Falls.Pool.z) / Falls.Rz; if (ex * ex + ez * ez < 1 && Mathf.Abs(p.y - Falls.Pool.y) < 4) { level = Falls.Pool.y; depth = level - Land.Y(p.x, p.z); return depth > .02f; } return false;
    }
    public static float Level(Vector3 p) { return Land.Sea + Swell(p.x, p.z) * Mathf.Clamp01((Land.Sea - Land.Y(p.x, p.z)) * .6f); } public static float Depth(Vector3 p) { return Land.Sea - Land.Y(p.x, p.z); }

    // ---------- foam and drops: two particle systems for everything ----------
    static ParticleSystem foam, spray, bubbles; static ParticleSystem.EmitParams ep;
    static void Make() { foam = Fx.PS(I.transform, Vector3.zero, false, new Color(1, 1, 1, .5f), 1, 2.2f, 2.6f, 0, 0, 0); foam.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard; var m = foam.main; m.maxParticles = 420; spray = Fx.PS(I.transform, Vector3.zero, false, new Color(.93f, .98f, 1, .75f), .2f, 2, .8f, 3, 1.1f, 0); m = spray.main; m.maxParticles = 260; bubbles = Fx.PS(I.transform, Vector3.zero, false, new Color(.85f, .97f, 1, .55f), .06f, 1.3f, 1.8f, .5f, -.12f, 0, 30); m = bubbles.main; m.maxParticles = 120; }
    static bool Near(Vector3 p, float d) { var g = Game.I; return I && g && g.player && g.player.cam && (g.player.cam.transform.position - p).sqrMagnitude < d * d; }
    /// Flat foam on the surface.
    public static void Foam(Vector3 p, Vector3 v, float size, float life, float a = .5f) { if (!Near(p, Gfx.Quality == 0 ? 35 : 80)) return; if (!foam) Make(); p.y = Level(p) + .07f; ep = new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = life, startColor = new Color(1, 1, 1, a), rotation = UnityEngine.Random.value * 360 }; foam.Emit(ep, 1); }
    /// Drops in the air.
    public static void Spray(Vector3 p, Vector3 v, float wild, float size, int n) { if (!Near(p, Gfx.Quality == 0 ? 25 : 60)) return; if (!spray) Make(); if (Gfx.Quality == 0) n = (n + 1) / 2; for (int i = 0; i < n; i++) { ep = new ParticleSystem.EmitParams { position = p, velocity = v + UnityEngine.Random.insideUnitSphere * wild, startSize = size * UnityEngine.Random.Range(.5f, 1.3f), startLifetime = UnityEngine.Random.Range(.4f, .9f) }; spray.Emit(ep, 1); } }
    public static void Bubble(Vector3 p, int n, float wild = .3f) { if (!Near(p, 30)) return; if (!bubbles) Make(); for (int i = 0; i < n; i++) { ep = new ParticleSystem.EmitParams { position = p + UnityEngine.Random.insideUnitSphere * wild, velocity = Vector3.up * UnityEngine.Random.Range(.3f, .9f), startSize = UnityEngine.Random.Range(.02f, .09f) }; bubbles.Emit(ep, 1); } }
    public static void Splash(Vector3 p, float power) { p.y = Level(p) + .05f; for (int i = 0; i < 5; i++) Foam(p + UnityEngine.Random.insideUnitSphere * power * .4f, Vector3.zero, power * UnityEngine.Random.Range(.9f, 1.7f), 1.8f); Spray(p, Vector3.up * (2 + power * 1.6f), 1.2f + power, .1f + power * .07f, Mathf.RoundToInt(12 + power * 14)); Sfx.At("splash", p, Mathf.Clamp01(.45f + power * .3f), Mathf.Lerp(1.2f, .7f, power * .5f)); }

    static readonly int seaT = Shader.PropertyToID("_SeaT");
    void LateUpdate()
    {
        Shader.SetGlobalFloat(seaT, Time.timeSinceLevelLoad); var g = Game.I; if (!g || g.title || !g.player || !g.player.cam || !g.player.cam.enabled) { if (under) See(null, false); return; } var p = g.player; var cam = p.cam; var c = cam.transform.position; float lv = 0, dp = 0; bool near = c.y < Land.Sea + .7f && SeaAt(c.x, c.z) && At(c, out lv, out dp) && c.y < lv + .3f, wet = near && c.y < (under ? lv + .06f : lv - .06f); if (near) { /* the lens never cuts the surface: a hand above it or a hand below */ if (wet && c.y > lv - .10f) c.y = lv - .10f; else if (!wet && c.y < lv + .13f) c.y = lv + .13f; if (c.y != cam.transform.position.y) cam.transform.position = c; } if (below.activeSelf != near) below.SetActive(near); /* right at the surface both sides are drawn: the sea never vanishes */ if (wet != under) See(cam, wet);
        if (under)
        {
            float d = lv - c.y, day = Mathf.Clamp01(1 - Soundscape.Night(g.hour)), k = Mathf.Exp(-d * .16f) * Mathf.Lerp(.12f, 1, day) * (1 - .4f * Weather.Rain); var fog = Color.Lerp(new Color(.010f, .055f, .085f), new Color(.10f, .47f, .55f), k); RenderSettings.fogColor = fog; RenderSettings.fogDensity = Mathf.Lerp(.052f, .075f, d / 7); cam.backgroundColor = fog; RenderSettings.ambientSkyColor *= new Color(.55f, .95f, 1.05f); RenderSettings.ambientEquatorColor *= new Color(.4f, .8f, .9f);
            belowMat.SetColor("_Sky", Color.Lerp(new Color(.05f, .09f, .16f), new Color(.78f, .97f, 1), day)); belowMat.SetColor("_Deep", fog); bool ray = day > .3f && d < 6 && Gfx.Quality > 0; if (rays.activeSelf != ray) rays.SetActive(ray); if (ray) { rays.transform.position = new Vector3(Mathf.Round(c.x / 3) * 3, lv - .1f, Mathf.Round(c.z / 3) * 3); rayMat.SetColor("_Color", new Color(.45f, .85f, .9f) * day * Mathf.Exp(-d * .2f)); }
            if ((bubbleT -= Time.deltaTime) < 0) { bubbleT = UnityEngine.Random.Range(1.2f, 3); Bubble(c + cam.transform.forward * .8f - Vector3.up * .3f, 5, .15f); }
        }
        else if (Haze > 0) { RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, .0125f, Haze); RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(.035f, .045f, .075f), Haze * .7f); }
        if (g.paused) return; float pz = p.transform.position.z; if (pz < -372) Inland(true); else if (pz > -364) Inland(false); Swimmer(p); Cars();
    }
    /// Out at sea the old town lies behind the hills, half a kilometre away: a thousand meshes that nobody sees are not drawn.
    static readonly HashSet<string> inland = new HashSet<string> { "TownStatic", "TownSmall", "Casino", "Arcade", "HomeStatic", "BoothStatic", "GarageStatic", "workshop_static", "Autodromo", "Latinhas", "achados" }; Renderer[] town; bool away;
    void Inland(bool hide)
    {
        if (hide == away) return; away = hide; if (town == null) { var l = new List<Renderer>(); foreach (var t in transform.root.GetComponentsInChildren<Transform>(true)) if (inland.Contains(t.name)) l.AddRange(t.GetComponentsInChildren<Renderer>(true)); town = l.ToArray(); } foreach (var r in town) if (r) r.forceRenderingOff = hide;
    }
    void See(Camera cam, bool on)
    {
        under = on; if (!on && rays) rays.SetActive(false); if (!cam) cam = Game.I && Game.I.player ? Game.I.player.cam : null; if (!cam) return; cam.clearFlags = on ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox; if (!dull) { dull = cam.GetComponent<AudioLowPassFilter>(); if (!dull) dull = cam.gameObject.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 620; } dull.enabled = on; if (on) { Sfx.Play("splash", .35f, .7f); drips = 0; } else drips = 3.2f;
    }
    /// Water runs down the picture for a moment after coming up.
    void OnGUI()
    {
        if (drips <= 0 && !Breath) return; var g = Game.I; if (!g || g.title || g.paused || g.panel != null || Event.current.type != EventType.Repaint) return; UI.Begin(); GUI.depth = 3; if (drips > 0) { drips -= Time.unscaledDeltaTime; float a = Mathf.Clamp01(drips / 2.2f); for (int i = 0; i < 16; i++) { float x = 960 + Mathf.Sin(i * 12.9f) * 900, y = 90 + Mathf.Repeat(i * 173.3f, 820) + (3.2f - drips) * (60 + i % 5 * 55), s = 24 + i % 4 * 16; UI.Img(new Rect(x, y, s, s * 1.5f), "soft", new Color(.85f, .96f, 1, .30f * a)); } }
        if (Breath) { float k = Game.I.player.Air01; var r = new Rect(830, 930, 260, 12); UI.T(new Rect(r.x, r.y - 34, 260, 30), "Fôlego", UI.Small, 19, TextAnchor.MiddleCenter, Color.white); UI.Bar(r, k, k > .3f ? UI.Blue : UI.Red); }
    }
    static bool Breath { get { var p = Game.I ? Game.I.player : null; return p && p.Swimming && p.Air01 < .985f; } }

    // ---------- too far out or too tired ----------
    static readonly string[] fetched = {
        "Seu Batista|Eu vim buscar peixe e volto com uma mecânica. Pelo menos você não precisa de gelo.", "Seu Batista|Moça, o Uruguai é para o outro lado. E de carro é mais rápido.", "Mirela, salva-vidas|Bonito nado! Só faltou a parte de voltar.", "Mirela, salva-vidas|Eu apitei onze vezes. Você acenou em todas. Obrigada pela simpatia." }; static int fetchN; public static int Rescues;
    void Swimmer(Player p)
    {
        if (!p.Swimming) { farT = 0; return; } var q = p.transform.position; if (Game.I.fatigue > 97 && Game.I.panel == null) { Fetch("cansada"); return; } if ((checkT -= Time.deltaTime) > 0) return; checkT = .5f; bool far = q.z < -400 && !Boats.Close(q, 70) && AguaMapa.Isle(q.x, q.z) < -8; if (!far) { farT = 0; return; } float o = farT; farT += .5f; if (o < 12 && farT >= 12) Game.I.Say("A praia já está do tamanho de um grão de arroz. Melhor voltar.", UI.Yellow); if (farT > 34 && Game.I.panel == null) Fetch("longe");
    }
    /// Somebody kind with a boat: back on the sand, tired but whole.
    public static void Fetch(string why)
    {
        var g = Game.I; var p = g.player; Rescues++; g.fade = 1; Sfx.Play("splash", .6f); p.Teleport(Land.P(-314, -283, .15f), 20); g.fatigue = Mathf.Min(g.fatigue, 88); g.hour = Mathf.Min(23.9f, g.hour + .25f); var l = fetched[fetchN++ % fetched.Length].Split('|'); g.Speak(l[0], l[1], Cast.Face(l[0].StartsWith("Seu") ? "batista" : "mirela", "laugh")); StoryBus.Fire("sea_rescue:" + why);
    }

    // ---------- cars in the sea ----------
    class Sink { public Car c; public float t, y, yaw, roll; public Vector3 p; public GameObject lid; } readonly List<Sink> sinks = new List<Sink>(); float carT; public static bool Sinking(Car c) { if (I) foreach (var s in I.sinks) if (s.c == c) return true; return false; }
    public const float TowFee = 180; public static int Drowned;
    static float Front(Car c) { return c.def.rear ? -1 : 1; }
    void Cars()
    {
        float dt = Time.deltaTime; if ((carT -= dt) < 0)
        {
            carT = .12f; for (int i = 0; i < Car.All.Count; i++) { var c = Car.All[i]; if (!c || c.lifted || !c.rb) continue; var p = c.transform.position; if (p.z > -262 || p.y > Land.Sea - .30f || !SeaAt(p.x, p.z) || Land.Sea - Land.Y(p.x, p.z) < (c.Moto ? .75f : .95f) || Sinking(c)) continue; Begin(c); }
            var b = Bikes.Ridden; if (b != null) { var q = Game.I.player.transform.position; if (SeaAt(q.x, q.z) && q.y < Land.Sea - .5f && Depth(q) > .9f) { Game.I.player.DropBike(); float bs, bo; var br = Roads.Nearest(new Vector3(q.x, 0, -262), out bs, out bo); var bp = br.Beside(bs, -br.half - 1.4f, .1f); bp.y = CarBoxes.Floor(bp + Vector3.up); Bikes.Put(b, bp, br.Yaw(bs), 0); Game.I.Say("A bicicleta boiou melhor que você. A maré levou ela de volta para a calçada.", UI.Cream); } }
        }
        for (int i = sinks.Count - 1; i >= 0; i--)
        {
            var s = sinks[i]; var c = s.c; if (!c) { sinks.RemoveAt(i); continue; } s.t += dt; float lv = Level(s.p), dep = Mathf.Max(1.2f, Depth(s.p)), f = c.Moto ? 1.2f : 5.2f; float down = Mathf.Clamp01((s.t - f) / 4.5f), want = lv - (c.Moto ? .35f : .62f) - down * down * Mathf.Min(dep + .2f, 4.5f); s.y = Mathf.Lerp(s.y, want, 1 - Mathf.Exp(-dt * (s.t < 1 ? 5 : 3))); float nose = Front(c) * (5 + 13 * down) * Mathf.Clamp01(s.t); var q = Quaternion.Euler(nose + Mathf.Sin(s.t * 1.7f) * 2, s.yaw + s.t * 1.5f, Mathf.Sin(s.t * 1.2f) * 3 + s.roll * down * 9); c.transform.SetPositionAndRotation(new Vector3(s.p.x, s.y, s.p.z), q); c.rb.position = c.transform.position; c.rb.rotation = q;
            if (c.driver && s.t > f - .1f) { var p = c.driver; p.Leave(); var w = s.p + c.transform.right * -(c.def.wid / 2 + .8f); w.y = Level(w) - 1.2f; p.Teleport(w, s.yaw); p.StartSwim(); Game.I.Say("Pela janela! Nade até a praia, que o carro tem quem busque.", UI.Yellow); }
            if (UnityEngine.Random.value < dt * 9) { var o = s.p + new Vector3(UnityEngine.Random.Range(-1f, 1), 0, UnityEngine.Random.Range(-1.6f, 1.6f)); Foam(o, Vector3.zero, .9f, 1.6f, .6f); if (down > .3f) Bubble(new Vector3(o.x, s.y + .8f, o.z), 3, .5f); }
            if (s.t > f + 6) { sinks.RemoveAt(i); if (s.lid) Destroy(s.lid); Ashore(c); }
        }
    }
    void Begin(Car c)
    {
        var s = new Sink { c = c, p = c.transform.position, y = c.transform.position.y, yaw = c.transform.eulerAngles.y, roll = UnityEngine.Random.value < .5f ? -1 : 1 }; if (!c.rb.isKinematic) { var v = c.rb.linearVelocity; v.y = 0; var t = s.p + Vector3.ClampMagnitude(v, 9) * .35f; if (Depth(t) > Depth(s.p) - .5f) s.p = t; c.rb.linearVelocity = Vector3.zero; c.rb.angularVelocity = Vector3.zero; } if (c.motor && c.motor.running) { c.motor.running = false; c.motor.rpm = 0; Sfx.At("engine_off", s.p, 1, .8f); } c.ignitionOn = false; c.starterHeld = false; c.rb.isKinematic = true; sinks.Add(s); if (!c.Moto) s.lid = BoatShapes.CarLid(c); Splash(s.p, 2.6f); Drowned++;
        if (c.driver) Game.I.player.Shake(.6f); Game.I.Say(c.Moto ? "A moto bebeu água salgada e apagou." : "O motor bebeu água salgada e apagou. O carro está boiando... por enquanto.", UI.Yellow); StoryBus.Fire("car_sea:" + c.def.id, 1); StoryBus.Fire("feat:agua_carro", 1);
    }
    static readonly Collider[] hit = new Collider[8];
    /// The nearest free place at the edge of the beach avenue.
    public static bool Dry(Vector3 from, float len, float wid, out Vector3 at, out float yaw)
    {
        float s, off; var r = Roads.Nearest(new Vector3(Mathf.Clamp(from.x, -400, -165), 0, -262), out s, out off); for (int i = 0; i < 40; i++) { float q = s + (i % 2 == 0 ? 1 : -1) * (i / 2) * 6.5f; if (q < 8 || q > r.Length - 8) continue; foreach (int side in new[] { 1, -1 }) { at = r.Beside(q, side * (r.half - 1.15f), .3f); yaw = r.Yaw(q) + (side > 0 ? 0 : 180); if (Physics.OverlapBoxNonAlloc(at + Vector3.up * .9f, new Vector3(wid / 2 + .25f, .55f, len / 2 + .5f), hit, Quaternion.Euler(0, yaw, 0), 1, QueryTriggerInteraction.Ignore) == 0) return true; } } at = r.Beside(s, r.half - 1.15f, .3f); yaw = r.Yaw(s); return false;
    }
    void Ashore(Car c)
    {
        var g = Game.I; if (c.driver) c.driver.Leave(); Vector3 at; float yaw; Dry(c.transform.position, c.def.len, c.def.wid, out at, out yaw); c.Place(at, yaw); c.rb.linearVelocity = Vector3.zero; c.rb.isKinematic = false; c.fallen = false; if (c.dirt > 0) c.Wash(); Physics.SyncTransforms();
        if (!c.owned) { g.Say("A corda do Seu Batista trouxe o " + c.def.name + " de volta para a avenida da praia. Inteiro, salgado e sem perguntas.", UI.Yellow); return; } float fee = Mathf.Min(Mathf.Floor(Mathf.Max(0, g.money)), TowFee); if (fee > 0 && !Creative.On) g.Pay(fee, "Guincho do mar: " + c.def.name); g.Say(fee >= TowFee ? "O guincho do mar deixou o " + c.def.name + " na avenida da praia por " + Game.Brl(fee) + ". Nada dentro dele se perdeu, e ele nunca esteve tão limpo." : "O guincho do mar deixou o " + c.def.name + " na avenida da praia. Levou o que você tinha e um abraço.", UI.Yellow); StoryBus.Fire("car_sea_back:" + c.def.id, 1);
    }
}
