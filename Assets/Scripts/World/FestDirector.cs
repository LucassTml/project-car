using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// One party or show standing in the world. Decor() and People() only write down small pieces of work; the director does one per frame.
public abstract class Venue
{
    public Fest.Ev ev; public Transform root, st, crowd; public readonly List<Action> steps = new List<Action>(), folk = new List<Action>(); public readonly List<Light> lamps = new List<Light>(); public bool built, peopled; public string song; public Vector3 songAt; public AudioSource music;
    public readonly List<Girl> dancers = new List<Girl>();
    /// Corner of the party ground: everything is placed relative to it.
    public Vector3 O { get { return ev.at; } }
    public abstract void Decor(); public abstract void People();
    public virtual void Tick(float dt) { } public virtual void Gui() { }
    /// The last thing before everything is taken away.
    public virtual void End() { }
    public bool Busy; /* something is going on that must not be cleared away */

    // ---------- helpers for the parties ----------
    /// Named person with talks and missions (festas.txt).
    public Npc Person(string id, Vector3 p, float yaw, Pose pose = Pose.Idle, string hat = null) { var n = Npc.Place(Npc.ModelOf(id), crowd, p, yaw, pose, id); if (n.girl && hat != null) FestKit.Hat(n.girl, hat); return n; }
    readonly List<string> away = new List<string>();
    /// A neighbour comes to the party: the usual place stays empty meanwhile.
    public Npc Neighbour(string id, Vector3 p, float yaw, Pose pose = Pose.Idle, string hat = null) { Npc.Away(id, true); away.Add(id); return Person(id, p, yaw, pose, hat); }
    /// Everybody goes home.
    public void Leave() { dancers.Clear(); foreach (Transform c in crowd) { c.gameObject.SetActive(false); UnityEngine.Object.Destroy(c.gameObject); } foreach (var id in away) Npc.Away(id, false); away.Clear(); peopled = false; }
    /// Somebody of the crowd: "model:dye", one line when you talk to them.
    public Girl Guest(string model, Vector3 p, float yaw, Pose pose, string hat, params string[] lines)
    {
        var q = model.Split(':'); var go = Kit.Node(crowd, p, "festa_" + q[0], new Vector3(0, yaw, 0)); var g = Girl.Spawn(q[0], go.transform, Vector3.zero, 0, pose); if (!g) return null; if (q.Length > 1) g.Tint(Folk.Dyes[int.Parse(q[1])]); g.lookAtPlayer = pose == Pose.Idle; if (hat != null) FestKit.Hat(g, hat); var c = go.AddComponent<CapsuleCollider>(); c.height = 1.6f; c.radius = .22f; c.center = Vector3.up * .8f;
        Simple.On(go, () => GuestPrompt(g) ?? "[E] Falar", pl => { if (GuestUse(g)) return; if (lines.Length == 0) return; g.Say(lines[UnityEngine.Random.Range(0, lines.Length)]); g.Emote("Joy", 2.5f); Voice.Play(q[0], "hi1", g, .8f); }, 2.8f); return g;
    }
    protected virtual string GuestPrompt(Girl g) { return null; } protected virtual bool GuestUse(Girl g) { return false; }
    public Light Lamp(Vector3 p, string col, float range, float power) { var l = Kit.Lamp(root, p, Kit.Hex(col), range, power); l.enabled = false; lamps.Add(l); return l; }
}

/// Puts up what the calendar says when the player comes near, takes it down unseen, and keeps the flags the talks and missions ask for (on_<id>).
public class FestDirector : MonoBehaviour
{
    public static FestDirector I; public static Venue Cur; public const float Near = 240, Far = 320, PeopleIn = 80, PeopleOut = 125;
    static readonly Dictionary<string, Func<Venue>> make = new Dictionary<string, Func<Venue>> { { "expo", () => new ShowVenue() }, { "fusca", () => new PartyFusca() }, { "carnaval", () => new PartyCarnaval() }, { "junina", () => new PartyJunina() }, { "natal", () => new PartyNatal() } };
    /// One call from Story.Build.
    public static void Init()
    {
        Cur = null; I = new GameObject("FestDirector").AddComponent<FestDirector>(); FestTalk.Register(); ShowShelf.Init(); WallCalendar();
        Dev.Extra["Festa: Exposição de Carros"] = () => Fest.Jump("expo"); foreach (var p in Fest.Parties) { var e = p; Dev.Extra["Festa: " + e.name] = () => Fest.Jump(e.id); } Dev.Extra["Festa: troféu de teste"] = () => { Story.Add("show_wins", 1); ShowShelf.Give("geral", 1); };
        foreach (var e in Fest.All) { var q = e; SelfTest.Do["fest_" + e.id] = () => { Story.Set("q_tutorial"); Fest.Jump(q.id); }; } SelfTest.Do["fest_taca"] = () => { ShowShelf.Give("geral", 1); ShowShelf.Give("orig", 1); ShowShelf.Give("som", 2); ShowShelf.Give("prep", 1); ShowShelf.Give("visual", 3); ShowShelf.Give("som", 4); foreach (var p in Fest.Parties) Story.Set("sv_" + p.id); ShowShelf.Refresh(); }; SelfTest.Do["fest_rodada"] = () => { var c = Car.Create(PartDB.Car("fusca"), ShowVenue.Slot, 90); c.Complete(.8f, .1f); c.owned = true; c.dirt = .4f; var s = (ShowVenue)Cur; s.Enter(c, 3); s.Call(); }; SelfTest.Do["fest_corre"] = () => ShowVenue.Fast = true; SelfTest.Do["fest_devagar"] = () => ShowVenue.Fast = false; SelfTest.Do["fest_caderno"] = () => Game.I.Open(new Notebook(5)); SelfTest.Do["fest_dia"] = () => Game.I.hour = 15.2f; SelfTest.Do["fest_noite"] = () => Game.I.hour = 20.4f;
    }
    /// Is the party music playing close to the player? The background songs stay silent then.
    public static bool Loud { get { var g = Game.I; return Cur != null && Cur.music && Cur.music.isPlaying && g && g.player && (g.player.transform.position - Cur.music.transform.position).sqrMagnitude < 2500; } }
    static void WallCalendar()
    {
        var n = Kit.Node(Story.Root, new Vector3(.75f, 1.75f, 21.8f), "calendario").transform; Kit.Box(n, Vector3.zero, new Vector3(.5f, .72f, .02f), Kit.Mat(Kit.Hex("fff8ee"), .2f)); Kit.Box(n, new Vector3(0, .24f, -.013f), new Vector3(.46f, .2f, .006f), Kit.Mat(Kit.Hex("e8447c"), .3f), false); Kit.Text(n, new Vector3(0, .24f, -.02f), "VILA", .13f, Color.white); for (int i = 0; i < 28; i++) Kit.Box(n, new Vector3((i % 7 - 3) * .062f, .08f - i / 7 * .085f, -.013f), new Vector3(.046f, .06f, .005f), Kit.Mat(Kit.Hex(i % 7 == 5 ? "ffb52e" : i == 2 || i == 3 ? "6fc3df" : i == 9 || i == 10 ? "e86ad0" : i == 16 || i == 17 ? "ff8a3a" : i == 23 || i == 24 ? "3fb56a" : "d8cfc4"), .1f), false); EstiloCasa.Repaint(n); EstiloCasa.Refresh();
        Simple.On(n.gameObject, () => { var e = Fest.All.OrderBy(Fest.Until).First(); return "[E] Ver o calendário da Vila\n" + e.name + ": " + Fest.When(e); }, p => Game.I.Open(new Fest.Panel()), 3);
    }

    float t; Coroutine work, folkWork; bool rush;
    static Vector3 Me { get { var p = Game.I.player; return p.Driving ? p.car.transform.position : p.transform.position; } }
    static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }
    void Update()
    {
        var g = Game.I; if (!g || g.title || !g.player || !Boot.Ready || g.paused || Creative.On || Story.Plain && Story.Has("plain")) return; Fest.Tick(Time.deltaTime); if (Cur != null && Cur.built) Cur.Tick(Time.deltaTime);
        if ((t -= Time.deltaTime) > 0) return; t = .25f; Think();
    }
    void Think()
    {
        var g = Game.I; var up = Fest.Up; foreach (var e in Fest.All) { bool on = Fest.Open(e); if (Story.Has("on_" + e.id) != on) { Story.Set("on_" + e.id, on ? 1 : 0); if (on && Story.V("fest_from") != e.From(g.day)) { Story.Set("fest_from", e.From(g.day)); FestTalk.Fresh(e.id); } if (!on && !Goes(e)) FestTalk.Over(e.id); if (on) StoryBus.Fire("fest_open:" + e.id, g.day); } }
        if (Cur != null && Cur.ev != up) { if (Clear()) Drop(); return; } float d = up == null ? 1e9f : Flat(Me, up.at); if (Cur == null) { if (up != null && d < Near) Raise(up); return; } if (d > Far && !Cur.Busy) { Drop(); return; }
        if (!Cur.built) return; bool night = g.hour > 17.6f || g.hour < 6; foreach (var l in Cur.lamps) if (l && l.enabled != (night && d < 140)) l.enabled = night && d < 140; bool open = Fest.Open(Cur.ev);
        if (open && !Cur.peopled && folkWork == null && d < PeopleIn) folkWork = StartCoroutine(Do(Cur.folk, () => { Cur.peopled = true; folkWork = null; })); else if (Cur.peopled && (!open && Clear() || d > PeopleOut) && !Cur.Busy) Home();
        if (Cur.music) { bool on = open && d < 90; if (on != Cur.music.isPlaying) if (on) Cur.music.Play(); else Cur.music.Stop(); Cur.music.volume = .5f * Settings.Music * (WorldMap.Over == null ? 1 : .8f); }
    }
    /// The same festival goes on tomorrow: missions stay open over night.
    static bool Goes(Fest.Ev e) { return Fest.On(Game.I.day) == e && (Game.I.hour < e.close || Fest.On(Game.I.day + 1) == e); }
    /// Nobody sees it when things vanish: the player is far away or looks elsewhere; on the spot the screen goes dark for a moment.
    bool Clear()
    {
        if (Cur.Busy || Game.I.panel is TalkPanel) return false; if (rush) return true; var g = Game.I; float d = Flat(Me, Cur.O); if (d > 130) return true; if (d > 45) { var v = Cur.O - g.player.cam.transform.position; v.y = 0; return Vector3.Angle(g.player.cam.transform.forward, v) > 75; }
        if (g.player.Driving && Mathf.Abs(g.player.car.speed) > 1 || g.Busy) return false; g.fade = 1; g.Say(Cur.ev == Fest.Show ? "A praça voltou a ser só praça. Até sábado que vem!" : Cur.ev.name + ": o pessoal recolheu tudo num piscar de olhos. Até o mês que vem!", UI.Cream); return true;
    }
    void Raise(Fest.Ev e)
    {
        Cur = make[e.id](); Cur.ev = e; Cur.root = Kit.Node(Story.Root, Vector3.zero, "festa_" + e.id).transform; Cur.st = Kit.Node(Cur.root, Vector3.zero, "fixo").transform; Cur.crowd = Kit.Node(Cur.root, Vector3.zero, "gente").transform; Cur.Decor(); Cur.People(); work = StartCoroutine(Work(Cur));
    }
    IEnumerator Work(Venue v)
    {
        yield return Do(v.steps, null); foreach (var f in v.st.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh && f.sharedMesh.name == "" && !f.GetComponentInParent<Apart>()) OwnMesh.On(f.gameObject, f.sharedMesh); int n = 0; foreach (var _ in Town.MergeSteps(v.st, 0)) if (++n % 25 == 0 && !rush) yield return null;
        if (v.song != null) { var r = Resources.LoadAsync<AudioClip>("Audio/music/" + v.song); yield return r; var c = r.asset as AudioClip; if (c) { var a = Kit.Node(v.root, v.songAt, "musica").AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.playOnAwake = false; a.spatialBlend = 1; a.dopplerLevel = 0; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 5; a.maxDistance = 75; v.music = a; } else Debug.LogError("no song " + v.song); } v.built = true; work = null;
    }
    IEnumerator Do(List<Action> l, Action done) { int i = 0; foreach (var a in l) { Town.Seed(31 + i++ * 7); try { a(); } catch (Exception e) { Debug.LogException(e); } if (!rush) { yield return null; yield return null; } } if (done != null) done(); }
    void Home() { if (folkWork != null) StopCoroutine(folkWork); folkWork = null; Cur.Leave(); }
    public void Drop() { if (Cur == null) return; if (work != null) StopCoroutine(work); if (folkWork != null) StopCoroutine(folkWork); work = folkWork = null; try { Cur.End(); Cur.Leave(); } catch (Exception e) { Debug.LogException(e); } Cur.root.gameObject.SetActive(false); Destroy(Cur.root.gameObject); Cur = null; }
    /// Everything at once (tests, developer, pictures).
    public void Rush()
    {
        StopAllCoroutines(); work = folkWork = null; if (Cur != null) Drop(); rush = true; var up = Fest.Up; if (up != null) { Raise(up); StartCoroutine(Quick()); } else rush = false;
    }
    IEnumerator Quick() { while (Cur != null && !Cur.built) yield return null; if (Cur != null && Fest.Open(Cur.ev)) { foreach (var a in Cur.folk) try { a(); } catch (Exception e) { Debug.LogException(e); } Cur.peopled = true; } rush = false; t = 0; }
    void OnGUI() { var g = Game.I; if (Cur == null || !Cur.built || !g || g.title || g.panel != null || g.paused || Hud.Hide) return; UI.Begin(); GUI.depth = 1; Cur.Gui(); }
}
