using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

/// Entry point. The scene is empty on purpose: the whole world is built here, step by step behind a loading screen.
public class Boot : MonoBehaviour
{
    public enum Go { Menu, New, Load }
    public static Boot I; public static Go Pending = Go.Menu; public static bool Ready; public static string Trouble;
    Light sun; Material sky; float camA; [NonSerialized] public Camera titleCam; Transform world; int lampState = -1; readonly List<GameObject> figs = new List<GameObject>(); int figCount = -1; AudioSource birds, crickets, menuMusic; float progress, probeT, readyAt; string doing = ""; int tip;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void First() { if (!I) { Application.quitting += () => { PlayerPrefs.Save(); if (!Application.isEditor) System.Diagnostics.Process.GetCurrentProcess().Kill(); }; /* leave at once: engine teardown sometimes crashed after a long session */ TakeSnapshot(); SceneManager.sceneLoaded += (s, m) => { if (!I) { ResetStatics(); new GameObject("Boot").AddComponent<Boot>(); } }; new GameObject("Boot").AddComponent<Boot>(); } }

    // ---------- start over (back to the menu, or into another save) ----------
    public static void Restart(Go what) { Pending = what; if (what == Go.Menu) Creative.Leave(); Ready = false; Time.timeScale = 1; AudioListener.pause = false; if (I) I.StartCoroutine(I.Leave()); }
    IEnumerator Leave()
    {
        progress = 0; doing = "Guardando as ferramentas..."; tip = Random.Range(0, Tips.Length); if (Game.I) Game.I.title = true; yield return null; yield return null; I = null; SceneManager.LoadScene(0);
    }
    static readonly HashSet<string> Keep = new HashSet<string> { "Boot", "Kit", "Gfx", "UI", "Settings", "SaveGame", "PartDB", "PartIcon", "In", "SelfTest", "Dev", "Creative" };
    class Snap { public FieldInfo f; public object val; public object[] items; public object[] vals; public Array arr; } static List<Snap> snaps;
    /// Every other class gets its static fields back to what they were at start-up, so a new world starts clean.
    /// (Contents are restored in place: static readonly references must never be replaced, compiled code keeps the old ones.)
    static IEnumerable<FieldInfo> Statics()
    {
        const BindingFlags F = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var t in typeof(Boot).Assembly.GetTypes()) { if (t.IsEnum || t.IsInterface || t.ContainsGenericParameters || t.Name.Contains("<") || Keep.Contains(t.Name) || t.DeclaringType != null && Keep.Contains(t.DeclaringType.Name) || t.Namespace != null && t.Namespace.StartsWith("Unity")) continue; foreach (var f in t.GetFields(F)) if (!f.IsLiteral && !f.FieldType.IsPointer) yield return f; }
    }
    static bool Cache(Type ft) { return ft.IsGenericType && ft.GetGenericTypeDefinition() == typeof(Dictionary<,>) && typeof(UnityEngine.Object).IsAssignableFrom(ft.GetGenericArguments()[1]); }
    static void TakeSnapshot()
    {
        snaps = new List<Snap>(); foreach (var f in Statics())
        {
            object v; try { v = f.GetValue(null); } catch (Exception e) { Debug.LogWarning("snapshot " + f.DeclaringType.Name + "." + f.Name + ": " + e.Message); continue; } if (Cache(f.FieldType)) continue; var s = new Snap { f = f, val = v }; if (v is Array) s.arr = (Array)((Array)v).Clone(); else if (v is IDictionary) { var d = (IDictionary)v; s.items = d.Keys.Cast<object>().ToArray(); s.vals = d.Values.Cast<object>().ToArray(); } else if (v is IEnumerable && !(v is string) && v.GetType().IsGenericType && v.GetType().GetMethod("Clear", Type.EmptyTypes) != null) s.items = ((IEnumerable)v).Cast<object>().ToArray(); if (f.IsInitOnly && s.arr == null && s.items == null) continue; snaps.Add(s);
        }
    }
    static void ResetStatics()
    {
        SaveGame.ClearMods(); foreach (var s in snaps) try
        {
            if (!s.f.IsInitOnly) s.f.SetValue(null, s.val); if (s.arr != null) { var a = (Array)s.val; if (a.Rank == 1) Array.Copy(s.arr, a, a.Length); } else if (s.items != null) { if (s.val is IDictionary) { var d = (IDictionary)s.val; d.Clear(); for (int i = 0; i < s.items.Length; i++) d[s.items[i]] = s.vals[i]; } else { var t = s.val.GetType(); t.GetMethod("Clear", Type.EmptyTypes).Invoke(s.val, null); var add = t.GetMethod("Add") ?? t.GetMethod("Enqueue") ?? t.GetMethod("Push"); foreach (var x in s.items) add.Invoke(s.val, new[] { x }); } }
        } catch (Exception e) { Debug.LogWarning("reset " + s.f.DeclaringType.Name + "." + s.f.Name + ": " + e.Message); }
    }

    // ---------- building the world ----------
    IEnumerator Start()
    {
        I = this; Ready = false; Look.OldPrefs(); Settings.Load(); tip = Random.Range(0, Tips.Length); Cursor.visible = true; Cursor.lockState = CursorLockMode.None; var lc = new GameObject("LoadCam").AddComponent<Camera>(); lc.clearFlags = CameraClearFlags.SolidColor; lc.backgroundColor = UI.Dk(.06f, 1); lc.cullingMask = 0; Game gm = null; yield return null; yield return null;
        var steps = new List<KeyValuePair<string, Action>>(); Action<string, Action> S = (n, a) => steps.Add(new KeyValuePair<string, Action>(n, a));
        S("Procurando a chave 13...", () => { Time.fixedDeltaTime = .01f; Time.maximumDeltaTime = .06f; Physics.defaultSolverIterations = 10; Physics.defaultSolverVelocityIterations = 4; Physics.queriesHitBackfaces = false; Physics.IgnoreLayerCollision(9, 0); Physics.IgnoreLayerCollision(11, 0); PartDB.Init(); var g = new GameObject("Game"); gm = g.AddComponent<Game>(); Sfx.Init(g); g.AddComponent<Deliveries>(); g.AddComponent<Jobs>(); g.AddComponent<PartWatch>(); Sun(); world = new GameObject("World").transform; });
        S("Acordando a Hana...", () => { gm.player = Player.Create(new Vector3(-1.5f, .1f, 4), 0); gm.player.cam.enabled = false; gm.player.cam.GetComponent<AudioListener>().enabled = false; });
        S("Asfaltando a rua (com buracos)...", () => Town.Build(world)); S("Acendendo os neons do cassino...", () => Casino.Build(world)); S("Varrendo a oficina...", () => Workshop.Build(world)); S("Misturando a tinta da cabine...", () => Booth.Build(world)); S("Ligando os fliperamas...", () => Arcade.Build(world)); S("Pintando as zebras do autódromo...", () => Track.Build(world)); S("Chamando a vizinhança...", () => { Pedestrians.Build(world); Bikes.Build(world); Weather.Build(world); }); S("Passando o café...", () => { Story.Build(world); RoadLife.Build(world); ShopHours.Build(); }); S("Polindo os para-choques...", () => { Junkyard(); FuelPump.OnUse = Pump; Buildings.OnWash = c => c.Wash(); TitleScene(); Gfx.Optimise(world, sun); Probe(); });
        for (int i = 0; i < steps.Count; i++) { doing = steps[i].Key; progress = i / (float)steps.Count; yield return null; float t0 = Time.realtimeSinceStartup; try { steps[i].Value(); } catch (Exception e) { Debug.LogException(e); } Debug.Log("[boot] " + steps[i].Key + " " + (Time.realtimeSinceStartup - t0).ToString("F2") + "s"); }
        progress = 1; yield return null; titleCam.enabled = true; Destroy(lc.gameObject); yield return null; yield return null; NoLayout(); Ready = true; Updater.Init(); readyAt = Time.unscaledTime; var go = Pending; Pending = Go.Menu; if (go != Go.Menu) { if (Creative.On) Creative.Start_(); else Begin(go == Go.Load); }
    }
    void Sun() { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowBias = .03f; sun.shadowNormalBias = .3f; sky = new Material(Kit.Sh("Sky")); RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; DayLight(10); Gfx.ClearRooms(); Gfx.ClearProbes(); Gfx.Apply(); }
    Girl titleGirl; Car titleCar;
    void TitleScene()
    {
        var tc = new GameObject("TitleCam"); titleCam = tc.AddComponent<Camera>(); titleCam.enabled = false; titleCam.fieldOfView = 40; titleCam.nearClipPlane = .1f; titleCam.farClipPlane = 900; tc.AddComponent<AudioListener>(); Gfx.Setup(titleCam); Quem.Title(); titleGirl = Girl.Spawn("hana", world, new Vector3(1.9f, .04f, 6.4f), 170, Pose.Wave); titleCar = Car.Create(PartDB.Car("fusca"), new Vector3(4.4f, .05f, 5.9f), 212); if (titleCar) titleCar.Complete(.95f);
        birds = Sfx.Loop("birds", tc.transform, Vector3.zero, .3f); birds.spatialBlend = 0; crickets = Sfx.Loop("crickets", tc.transform, Vector3.zero, 0); crickets.spatialBlend = 0; var mc = Resources.Load<AudioClip>("Audio/menu"); if (mc) { menuMusic = tc.AddComponent<AudioSource>(); menuMusic.clip = mc; menuMusic.loop = true; menuMusic.volume = 0; menuMusic.Play(); } DayLight(16.4f);
    }
    void Probe() { Gfx.Probe(new Vector3(0, 6, -1), new Vector3(1400, 160, 1400), 128, false, 0); Gfx.RefreshProbes(true); }
    public static void SetQuality(int q) { Gfx.SetQuality(q); } public static int Quality { get { return Gfx.Quality; } }
    /// Leave the title picture and start playing.
    public void Begin(bool load)
    {
        var g = Game.I; g.title = false; g.fade = 1; Sfx.FadeIn(); Gfx.Focus(0); if (titleGirl) Destroy(titleGirl.gameObject); if (titleCar) { titleCar.gameObject.SetActive(false); Destroy(titleCar.gameObject); } birds.transform.SetParent(g.player.cam.transform, false); crickets.transform.SetParent(g.player.cam.transform, false); titleCam.gameObject.SetActive(false); g.player.cam.enabled = true; g.player.cam.GetComponent<AudioListener>().enabled = true;
        if (load) { if (!SaveGame.Load()) { Trouble = "Não consegui abrir este jogo salvo. Ele não foi alterado."; Restart(Go.Menu); } return; }
        SaveGame.ResetMods(); Workshop.NewGame(); Dif.Begin(); g.player.Teleport(new Vector3(-1.5f, .1f, 4.2f), 0); g.Say("Bem-vinda, Hana! O manual do Vovô está na bancada, ou aperte [B].", UI.Yellow);
    }
    static readonly string[] Tips = { "Peça só encostada não está instalada. Use a chave [2].", "Torque demais espana a rosca. A tabela fica no fim do manual.", "Antes de dar a partida: óleo, água, combustível e faísca.", "Etanol abaixo de 70% do preço da gasolina? Vai de etanol.", "Luz do óleo acesa com o motor ligado? Desligue AGORA.", "O Caramelo sabe sentar. Peça com jeitinho.", "Cliente conta o sintoma. O defeito é você quem descobre.", "Peça paralela é barata por um motivo.", "Fumaça branca e doce: olhe a junta do cabeçote.", "A Dona Tereza faz o melhor bolo de fubá da rua. Consertar o Fusca dela ajuda.", "No cassino, a casa sempre ganha. O dinheiro é de mentira, a lição não.", "Dormir salva o jogo automaticamente." };
    /// The interface is drawn with fixed rectangles only, so Unity can skip its extra layout pass every frame.
    static void NoLayout() { var has = new System.Collections.Generic.Dictionary<System.Type, bool>(); foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var t = m.GetType(); bool b; if (!has.TryGetValue(t, out b)) has[t] = b = t.Namespace == null && t.GetMethod("OnGUI", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) != null; if (b) m.useGUILayout = false; } }
    void OnGUI()
    {
        if (Ready && Time.unscaledTime - readyAt > .8f) return; UI.Begin(); GUI.depth = -50; float a = Ready ? 1 - (Time.unscaledTime - readyAt) / .8f : 1; GUI.color = new Color(1, 1, 1, a); UI.Rect(new Rect(-700, 0, 3320, 1080), UI.Dk(.00f, 1)); UI.Img(new Rect(-300, -300, 2500, 1700), "soft", new Color(.55f, .16f, .34f, .34f));
        var L = UI.Pic("logo"); float w = 760, h = w * L.height / L.width; UI.Img(new Rect(960 - w / 2, 290, w, h), L); float pr = Mathf.Max(.02f, progress);
        // the bar fills like a rev counter
        for (int i = 0; i < 60; i++) { float f = i / 59f; UI.Rect(new Rect(610 + i * 11.8f, 792 - (i % 10 == 0 ? 10 : 0), 5, i % 10 == 0 ? 28 : 18), f <= pr ? (f > .84f ? UI.Red : UI.Pink) : new Color(1, 1, 1, .13f)); } UI.T(new Rect(460, 736, 1000, 40), doing, UI.H3, 25, TextAnchor.MiddleCenter, UI.Cream); UI.Prompt(960, 890, Tips[tip % Tips.Length], 22, false); GUI.color = Color.white;
    }
    void Update()
    {
        var g = Game.I; if (!Ready || !g) return; if (g.title) { camA += Time.unscaledDeltaTime * .12f; titleCam.transform.position = new Vector3(-.9f + Mathf.Sin(camA) * .35f, 1.38f + Mathf.Sin(camA * .7f) * .05f, 1.5f + Mathf.Cos(camA) * .15f); titleCam.transform.LookAt(new Vector3(.75f, 1.12f, 7)); DayLight(16.4f); Gfx.Focus(5.4f, 5); if (menuMusic) menuMusic.volume = Mathf.MoveTowards(menuMusic.volume, Settings.Music * .7f, Time.unscaledDeltaTime * .4f); return; }
        if (g.player && g.player.cam) Gfx.RoomShadows(g.player.cam.transform.position); DayLight(g.hour); probeT -= Time.deltaTime; if (probeT < 0) { probeT = 12; Gfx.RefreshProbes(); } bool night = g.hour > 18.2f || g.hour < 5.8f; birds.volume = (night ? 0 : .22f) * Mathf.Lerp(.12f, 1, Sfx.Street) * Settings.SfxVol; crickets.volume = (night ? .22f : 0) * Mathf.Lerp(.12f, 1, Sfx.Street) * Settings.SfxVol; if (lampState != (night ? 1 : 0)) { lampState = night ? 1 : 0; foreach (var l in Town.StreetLights) if (l) l.enabled = night; if (Town.LampMat) Town.LampMat.SetColor("_Emission", night ? Kit.Hex("ffdf9a") * 2 : Color.black); }
        if (figCount != g.collected.Count) { figCount = g.collected.Count; foreach (var f in figs) Destroy(f); figs.Clear(); var sh = GameObject.Find("FigurineShelf"); if (sh) { int i = 0; foreach (var id in g.collected) { figs.Add(Chibi.Make(id, sh.transform, new Vector3(-.66f + i * .26f, 0, 0), 1.15f, 180)); i++; } } }
    }
    void DayLight(float h)
    {
        float a = (h - 6) / 12 * 180; float el = Mathf.Sin(a * Mathf.Deg2Rad); bool day = h > 5.7f && h < 18.3f; float d = Mathf.Clamp01(el * 3.2f), dusk = Mathf.Clamp01(1 - Mathf.Abs(el) * 3.4f); var dir = Quaternion.Euler(day ? Mathf.Max(7, el * 68) : 48, day ? -62 + a * .72f : 40, 0); sun.transform.rotation = dir; sun.color = day ? Color.Lerp(Kit.Hex("fff3de"), Kit.Hex("ff9a58"), dusk) : Kit.Hex("8fa8ff"); sun.intensity = day ? Mathf.Lerp(.35f, 1.12f, d) : .2f; sun.shadowStrength = day ? .82f : .5f;
        float n = 1 - Mathf.Clamp01((el + .12f) * 5); RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(Kit.Hex("a9c3e4"), UI.Muted, dusk * .7f), Kit.Hex("262d4a"), n); RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(Kit.Hex("b3ab9c"), Kit.Hex("b07a60"), dusk * .7f), Kit.Hex("1f2338"), n); RenderSettings.ambientGroundColor = Color.Lerp(Kit.Hex("6f6858"), Kit.Hex("14141f"), n); var hor = Color.Lerp(Color.Lerp(Kit.Hex("cfe3f2"), Kit.Hex("ffb07a"), dusk), Kit.Hex("181d38"), n); sky.SetColor("_Hor", hor); sky.SetColor("_Top", Color.Lerp(Color.Lerp(Kit.Hex("2f78cf"), Kit.Hex("5a5fa8"), dusk), Kit.Hex("060818"), n)); sky.SetColor("_Sun", sun.color); sky.SetVector("_SunDir", -sun.transform.forward); sky.SetFloat("_Night", n); RenderSettings.fogColor = Color.Lerp(hor, Kit.Hex("b8cfe0"), .25f * (1 - n)); float rn = Weather.Rain; sun.intensity *= 1 - rn * .82f; var gray = Color.Lerp(Kit.Hex("8d98a3"), Kit.Hex("10131f"), n); sky.SetColor("_Hor", Color.Lerp(hor, gray, rn * .85f)); sky.SetColor("_Top", Color.Lerp(sky.GetColor("_Top"), gray * .75f, rn * .9f)); sky.SetFloat("_Cloud", Mathf.Lerp(.45f, .98f, rn)); RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, gray, rn); var am = 1 - rn * .3f + Weather.Flash * 2.2f; RenderSettings.ambientSkyColor *= am; RenderSettings.ambientEquatorColor *= am; RenderSettings.ambientGroundColor *= am; Gfx.Mood(Mathf.Lerp(3, 14, dusk * (1 - n)) - rn * 12 - n * 6, Mathf.Lerp(13, 18, dusk * (1 - n)) - rn * 10, .18f); RenderSettings.fogDensity = .0020f + rn * .006f; RenderSettings.reflectionIntensity = Mathf.Lerp(.8f, .3f, n);
    }
    void Pump(FuelPump p, Player pl)
    {
        if (Refuel.At(p)) { Refuel.I.End(null); return; } var f = pl.held as FluidItem; if (f && f.Big) { if (f.type != p.fuel && f.litres > .5f) { Game.I.Say("Ainda tem " + f.type + " nesse galão."); return; } if (f.cap - f.litres < .1f) { Game.I.Say("Está cheio."); return; } if (Game.I.money < p.price) { Game.I.Say("Sem dinheiro nem para um litro."); return; } Refuel.Begin(p, null, f); return; }
        var c = Car.All.Where(x => x && !x.driver && Vector3.Distance(x.transform.position, p.transform.position) < 5.5f).OrderBy(x => Vector3.Distance(x.transform.position, p.transform.position)).FirstOrDefault(); if (!c) { Game.I.Say("Traga um carro ou um galão."); return; } if (!c.Has("fueltank")) { Game.I.Say("Sem tanque, isso é só regar o chão."); return; } if (c.motor && c.motor.running) { Game.I.Say("Desligue o motor primeiro."); return; } if (c.tankCap - c.fuel < .5f) { Game.I.Say("O tanque está cheio."); return; } if (Game.I.money < p.price) { Game.I.Say("Sem dinheiro nem para um litro."); return; } Refuel.Begin(p, c, null);
    }
    void Junkyard() { var b = Kit.Trigger(world, Town.JunkyardCounter + Vector3.up * .2f, new Vector3(1.6f, .8f, 1), "junk"); var s = b.gameObject.AddComponent<Simple>(); s.prompt = () => Game.I.player.held is PartItem ? "[E] Vender como sucata: " + Game.Brl(Scrap((PartItem)Game.I.player.held)) : "Ferro-velho do Tião\n[E] Peça usada surpresa, R$ 60"; s.use = p => { var it = p.held as PartItem; if (it) { float v = Scrap(it); p.held = null; Destroy(it.gameObject); Game.I.Earn(v, "Sucata: " + it.def.name); return; } if (p.held || !Game.I.Pay(60, "Peça surpresa do ferro-velho")) return; var pool = PartDB.Parts.Values.Where(x => !x.rare && x.price > 40 && (x.cls == "ap" || x.cls == "uni" || x.cls == "carb") && x.mass < 15).ToList(); p.Pick(PartItem.Make(pool[Random.Range(0, pool.Count)], Random.Range(.15f, .85f), Town.JunkyardCounter + Vector3.up * .5f)); }; s.range = 3; }
    static float Scrap(PartItem i) { return Mathf.Max(3, Mathf.Round(i.def.price * .3f * i.cond + i.def.mass * 1.5f)); }
}
