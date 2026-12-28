using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A child's drawing, held up to the light.
public class DrawPanel : IPanel
{
    readonly Texture2D t; readonly string cap; readonly float t0 = Time.unscaledTime; public DrawPanel(int n, string caption) { t = Resources.Load<Texture2D>("Tex/mato_d" + n); cap = caption; Sfx.Play("paper"); } public void OnClose() { }
    public void Draw() { UI.Rect(new Rect(-400, 0, 2720, 1080), new Color(0, 0, 0, .72f)); var m = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Lerp(7, -1.6f, Mathf.SmoothStep(0, 1, (Time.unscaledTime - t0) * 2.5f)), GUI.matrix.MultiplyPoint(new Vector3(960, 470, 0))); UI.Rect(new Rect(486, 130, 960, 684), new Color(0, 0, 0, .35f)); if (t) GUI.DrawTexture(new Rect(474, 118, 960, 676), t); GUI.matrix = m; UI.T(new Rect(260, 836, 1400, 80), cap, UI.Bold, 26, TextAnchor.MiddleCenter, Kit.Hex("f3ead2")); if (UI.Button(new Rect(820, 930, 280, 62), "Guardar no caderno", true)) Game.I.Close(); }
}

/// The newsagent's old camera. On the third picture there is one tree more than in the forest.
public static class MatoPhoto
{
    /// The picture is taken by the player's own camera, lifted to the horizon (nobody photographs his own shoes), with a flash and without anything of the screen on it. What is only on the picture never stood in the forest.
    public static void Take(int before, string say, Vector3? at = null)
    {
        var c = Game.I.player.cam; var t = c.transform; var q = t.rotation; var f = t.forward; f.y = 0; t.rotation = Quaternion.LookRotation((at ?? t.position + f.normalized * 10) - t.position); var g = before == 2 ? Extra() : null; var l = Kit.Lamp(t, new Vector3(.12f, .15f, 0), Kit.Hex("e8efff"), 30, .8f); var old = c.targetTexture; var act = RenderTexture.active; var rt = RenderTexture.GetTemporary(1280, 720, 24); var x = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        c.targetTexture = rt; c.Render(); RenderTexture.active = rt; x.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); x.Apply(); c.targetTexture = old; RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt); t.rotation = q; l.gameObject.SetActive(false); UnityEngine.Object.Destroy(l.gameObject); if (g) { g.SetActive(false); UnityEngine.Object.Destroy(g); } Sfx.Play("click"); Game.I.fade = .9f; Game.I.Open(new PhotoPanel(x, say, null));
    }
    static GameObject Extra()
    {
        var c = Game.I.player.cam.transform; var root = Kit.Node(null, Vector3.zero, "arvore_a_mais"); Vector3 best = c.position + c.forward * 13; float most = -1; foreach (float a in new[] { 12f, -12, 17, -17, 7, -7 }) foreach (float d in new[] { 10f, 8.5f, 12 }) { var f = c.forward; f.y = 0; var p = c.position + Quaternion.Euler(0, a, 0) * f.normalized * d; p.y = Land.Y(p.x, p.z); float free = 0; foreach (float h in new[] { .8f, 2, 3 }) if (!Physics.Linecast(c.position, p + Vector3.up * h, 1, QueryTriggerInteraction.Ignore)) free++; if (free > most) { most = free; best = p; } }
        root.transform.position = best; var m = Kit.Mat(Kit.Hex("060608"), .02f); var g = Kit.Model("Models/world/comprido", root.transform, Vector3.zero, 180 + c.eulerAngles.y + 150); foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("eye")) r.enabled = false; else r.sharedMaterial = m; Physics.SyncTransforms(); return root;
    }
}

/// Clotilde calls. Go after the sound: whenever somebody comes close she walks on, until she stops in the clearing and looks at the trees.
public class CallAct : Act
{
    static readonly Vector2[] way = { new Vector2(-333.5f, -9), new Vector2(-349, -5), new Vector2(-361.5f, 3), Mato.Clear2 + new Vector2(-2, -1) }; public const int Stops = 4; /// Asked when needed: the ground is not there yet when the game starts.
    public static Vector3 Way(int i) { return Mato.G(way[i].x, way[i].y); } public static float Yaw = 292;
    Transform hen; int at; float t = 2, move = 1, hop; Vector3 from; bool said; bool Late { get { return Game.I.hour >= 18 || Game.I.hour < 5; } } string K { get { return "mf_" + quest + "_hen"; } }
    public override string Text { get { return Late ? "Escute. A Clotilde está cacarejando em algum lugar perto da vila. Vá atrás do som." : "A Clotilde só cacareja quando escurece. Esteja na vila depois das 18h.\nO banco da praça é bom para esperar."; } }
    public override Vector3? At { get { return ValeVila.Praca; } }
    public override void Start() { at = (int)Story.V(K); hen = Kit.Node(null, Way(at), "clotilde", new Vector3(0, Yaw, 0)).transform; ValeCare.Hen(hen); if (hen) hen.gameObject.SetActive(Late); }
    public override void Tick(float dt)
    {
        if (!hen) return; if (hen.gameObject.activeSelf != Late) hen.gameObject.SetActive(Late); if (!Late) { Vulto.Quiet = 0; return; } var me = Game.I.player.transform.position; float d = Vector3.Distance(me, hen.position); bool end = at == Stops - 1 && move >= 1;
        if (move < 1) { var to = Way(at); float len = Vector3.Distance(from, to); move = Mathf.Min(1, move + dt * 3.1f / len); var p = Vector3.Lerp(from, to, move); p.y = Land.Y(p.x, p.z) + Mathf.Abs(Mathf.Sin(hop += dt * 13)) * .06f; hen.position = p; var f = to - from; hen.rotation = Quaternion.Euler(0, move < 1 ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg + Mathf.Sin(hop * .5f) * 8 : Yaw, 0); }
        else if (!end && d < 8) { from = hen.position; at++; Story.Set(K, at); move = 0; MatoSound.Cluck(hen.position); t = 3; }
        if (end && d < 20) { Vulto.Quiet = Mathf.InverseLerp(20, 9, d); if (d < 9 && !said) { said = true; Game.I.Say("Os grilos pararam. Todos ao mesmo tempo.", UI.Cream); } } else { Vulto.Quiet = 0; if ((t -= dt) < 0 && d < 90) { t = UnityEngine.Random.Range(3.2f, 5.5f); MatoSound.Cluck(hen.position); } }
        if (end && d < 2.6f) { Done = true; Story.Set("mt_pes"); Game.I.Say("Ela não foge. Ela nem olha para você. Está olhando para as árvores.", UI.Cream); }
    }
    public override void Stop() { Vulto.Quiet = 0; if (hen) UnityEngine.Object.Destroy(hen.gameObject); }
    public override void Test() { if (!Late) Game.I.hour = 20; var p = Game.I.player; if (p.Driving) p.Leave(); if (hen && move >= 1) p.Teleport(hen.position + new Vector3(1.4f, .2f, 1), 0); }
}

/// The pump beside the stream wants a battery, a belt and a litre of oil: real ones, out of the player's hands. Then it runs. Then it is switched off, and the hum goes on.
public class PumpAct : Act
{
    readonly List<GameObject> spots = new List<GameObject>(); AudioSource run, hum; ParticleSystem water; float t; int phase; Transform root;
    string K(string k) { return "mf_" + quest + "_p" + k; } bool Has(string k) { return Story.Has(K(k)); } bool Full { get { return Has("b") && Has("v") && Has("o"); } }
    string Miss { get { var l = new List<string>(); if (!Has("b")) l.Add("uma bateria que preste"); if (!Has("v")) l.Add("uma correia do alternador"); if (!Has("o")) l.Add("1 L de óleo de motor"); return string.Join(", ", l); } }
    public override string Text { get { return !Full ? "Conserte a bomba do riacho, ao lado da ponte de madeira.\nFalta: " + Miss + "." : phase == 0 ? "Dê a partida na bomba." : phase == 1 ? "Deixe a água correr um pouco e desligue a bomba." : "A bomba está desligada."; } }
    public override Vector3? At { get { return Mato.Pump + Vector3.up; } }
    Vector3 L(float x, float y, float z) { return root.TransformPoint(new Vector3(x, y, z)); }
    void Spot(Vector3 at, Vector3 size, Func<string> prompt, Action<Player> use) { var g = Kit.Node(null, at, "bomba_ponto"); var b = g.AddComponent<BoxCollider>(); b.size = size; b.isTrigger = true; Simple.On(g, prompt, use, 2.4f); spots.Add(g); }
    public override void Start()
    {
        root = Kit.Node(null, Mato.Pump, "bomba_pecas", new Vector3(0, Mato.PumpYaw, 0)).transform; Look();
        Spot(L(-.42f, .26f, -.27f), new Vector3(.4f, .3f, .3f), () => Has("b") ? null : Part("battery") is PartItem i ? i.cond < .3f ? "Esta bateria já morreu. A bomba merece coisa melhor" : "[E] Ligar a bateria na bomba" : "Falta uma bateria", p => Put("battery", "b", "Bateria no lugar. O fio vermelho no vermelho, por milagre."));
        Spot(L(0, .36f, 0), new Vector3(.36f, .3f, .4f), () => Has("v") ? null : Part("vbelt") is PartItem i ? i.cond < .3f ? "Esta correia está mais careca que o Seu Jurandir" : "[E] Passar a correia nas duas polias" : "Falta uma correia do alternador", p => Put("vbelt", "v", "Correia esticada. Serve direitinho. Serve até demais."));
        Spot(L(-.22f, .74f, -.08f), new Vector3(.28f, .3f, .28f), () => Has("o") ? null : Oil != null ? "[E] Pôr um litro de óleo" : "Falta 1 L de óleo de motor", p => { var f = Oil; if (f == null || Has("o")) return; f.litres -= 1; if (f.litres < .05f) { p.held = null; UnityEngine.Object.Destroy(f.gameObject); } Story.Set(K("o")); Sfx.Play("clunk", .6f); Game.I.Say("Um litro. O motor bebeu com barulho e tudo.", UI.Green); });
        Spot(L(-.08f, .5f, .26f), new Vector3(.26f, .3f, .2f), () => !Full ? null : phase == 0 ? "[E] Dar a partida" : phase == 1 && t > 7 ? "[E] Desligar a bomba" : null, p => Key());
    }
    static PartDef Any(string fam) { foreach (var d in PartDB.Parts.Values) if (d.fam == fam) return d; return null; }
    static PartItem Part(string fam) { var i = Game.I.player.held as PartItem; return i && (i.def.fam == fam || i.def.id == fam || i.def.id.StartsWith(fam + ".")) ? i : null; } static FluidItem Oil { get { var f = Game.I.player.held as FluidItem; return f && f.type.StartsWith("oil") && f.litres >= .95f ? f : null; } }
    void Put(string fam, string k, string say) { var i = Part(fam); if (!i || Has(k)) return; if (i.cond < .3f) { Sfx.Play("error"); return; } Game.I.player.held = null; Story.Set(K(k)); UnityEngine.Object.Destroy(i.gameObject); Sfx.Play("clunk"); Game.I.Say(say, UI.Green); Look(); }
    void Look()
    {
        foreach (Transform c in root) UnityEngine.Object.Destroy(c.gameObject); if (Has("b")) { var g = Kit.Node(root, new Vector3(-.42f, .165f, -.27f), "bat"); PartShapes.Build(Any("battery"), g.transform, null, .9f); var lb = Kit.LocalBounds(g); g.transform.localPosition += Vector3.up * -lb.min.y; }
        if (Has("v")) { var m = Kit.Mat(Kit.Hex("151515"), .25f); Vector3 a = new Vector3(.10f, .33f, .02f), b = new Vector3(-.08f, .33f, -.02f); foreach (int s in new[] { -1, 1 }) Kit.Cyl(root, new Vector3(-.01f, .33f + s * .1f, 0), .009f, .2f, m, new Vector3(0, 0, 90 + s * 9), false, 8); Kit.Torus(root, a, .122f, .010f, m, new Vector3(0, 0, 90)); Kit.Torus(root, b, .087f, .010f, m, new Vector3(0, 0, 90)); }
    }
    void Key()
    {
        if (phase == 0) { phase = 1; t = 0; Sfx.At("crank", root.position, .9f); run = Sfx.Loop("idle", root, new Vector3(-.36f, .5f, 0), .75f, 55); run.pitch = 1.25f; water = Fx.PS(root, new Vector3(.42f, 1, .58f), false, new Color(.75f, .86f, .92f, .55f), .10f, 1.8f, .8f, 2.2f, 1.1f, 70, 5); water.transform.localEulerAngles = new Vector3(8, 0, 0); Game.I.Say("Pegou! A água veio marrom, depois veio limpa. O Seu Jurandir vai ter campinho.", UI.Green); }
        else { phase = 2; t = 0; if (run) UnityEngine.Object.Destroy(run.gameObject); if (water) { var e = water.emission; e.enabled = false; } Sfx.At("switch", root.position); hum = MatoSound.Hum(Mato.Clareira + Vector3.up * 2, 0); }
    }
    public override void Tick(float dt)
    {
        if (phase == 0) return; t += dt; if (phase == 1) return; var g = Game.I; float k = Mathf.Clamp01((t - 1) / 2) * Mathf.Clamp01((13.5f - t) / 1.2f); if (hum) hum.volume = .9f * k * Settings.SfxVol; Vulto.Quiet = Mathf.Clamp01(t / 2) * Mathf.Clamp01((16 - t) / 2);
        if (t > 3 && t - dt <= 3) g.Say("O zumbido continuou. A bomba está desligada.", UI.Cream); if (t > 8 && t - dt <= 8) g.Say("Vem do mato, do lado de lá da estrada. Grave. Dá para sentir no dente.", UI.Cream); if (t > 14 && t - dt <= 14) g.Say("Parou. Como quem percebe que foi ouvido.", UI.Cream); if (t > 16.5f) Done = true;
    }
    public override void Stop() { Vulto.Quiet = 0; foreach (var s in spots) if (s) UnityEngine.Object.Destroy(s); spots.Clear(); if (hum) UnityEngine.Object.Destroy(hum.gameObject); if (root) UnityEngine.Object.Destroy(root.gameObject); }
    public override void Test()
    {
        var p = Game.I.player; if (p.Driving) p.Leave(); p.Teleport(L(-.2f, .3f, 1.5f), 0); if (!Full) { int i = !Has("b") ? 0 : !Has("v") ? 1 : 2; if (p.held) p.held = null; p.held = i == 2 ? (Carryable)FluidItem.Make("oil:20w50", 1, 1, p.transform.position) : PartItem.Make(Any(i == 0 ? "battery" : "vbelt"), .8f, p.transform.position); spots[i].GetComponent<Simple>().use(p); return; } if (phase == 0 || phase == 1 && t > 7) Key(); else if (phase == 1) t += 1; else t += .8f;
    }
}

/// Stand in a place at a certain hour.
public class WaitNight : Act
{
    public string day, night; public Func<Vector3> where; public float r = 14, from = 22, to = 4; bool Now { get { return Game.I.hour >= from || Game.I.hour < to; } }
    public override string Text { get { return Now ? night : day; } } public override Vector3? At { get { return where(); } }
    public override void Tick(float dt) { if (Now && !Game.I.player.Driving && Quests.Near(where(), r)) Done = true; } public override void Test() { Game.I.hour = from + .1f; var p = Game.I.player; if (p.Driving) p.Leave(); p.Teleport(where() + Vector3.up * .3f, 0); }
}
