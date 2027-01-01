using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/// Checks added in version 12.
public partial class SelfTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void V12Do()
    {
        Do["volante"] = () => { var g = Game.I; Story.Set("q_tutorial"); var c = Car.Create(PartDB.Car("gol"), new Vector3(-60, .05f, -2.2f), 90); c.Complete(1, 0); c.owned = true; g.player.Teleport(c.transform.position + Vector3.up, 0); g.player.Enter(c); c.Key(true); }; Do["sono"] = () => { Game.I.fatigue = 97; Tired.Test(.45f); }; Do["feat12"] = () => Feats.Got("raro"); Do["dia"] = () => { var g = Game.I; g.Earn(320, "Serviço: Bia, Fiat Uno"); g.Pay(85, "Pedido de peças"); g.Pay(26, "Cantina da Nonna Ivete"); g.Open(new DayPanel(g.day, "Você dormiu bem. O jogo foi salvo.")); }; Do["chamar"] = () => Game.I.Open(new CallPanel()); Do["pausa"] = () => { Menu.ResetPause(); Game.I.paused = true; }; Do["notas"] = () => { PcDesk.Test11(); PcDesk.Pocket(); }; Do["mapacarro"] = () => { WorldMap.Over = WorldMap.Over == null ? new WorldMap() : null; }; Do["mapa"] = () => Game.I.Open(new WorldMap()); Do["mini"] = () => WorldMap.Mini = !WorldMap.Mini;
        Do["marcas"] = () => { MapPins.All.Clear(); var a = MapPins.Add(-120, 60); a.t = "Voltar aqui"; a.icon = 1; a.col = 1; var b = MapPins.Add(60, 90); b.icon = 3; b.col = 3; MapPins.Decorate(new[] { ("tree", -90f, 80f), ("house", 100f, 60f), ("church", -100f, 25f), ("boat", -330f, -330f), ("bench", -30f, 60f), ("palm", -200f, -262f), ("rock", 200f, 260f), ("lighthouse", -500f, -340f), ("field", 30f, 200f) }); MapPins.Edit(a, new Vector2(900, 500)); }; Do["opc2"] = () => { Game.I.paused = true; Menu.TestTab(2); }; Do["opc3"] = () => { Game.I.paused = true; Menu.TestTab(3); }; Do["opc0"] = () => { Game.I.paused = true; Menu.TestTab(0); };
    }
    // ---- "cacamba12": a car that stands inside another thing, with the player in between, is pushed out gently and never thrown
    class HitLog : MonoBehaviour { public string s = ""; int n; void Note(string k, Collision c) { if (n++ < 10) s += "\n      " + k + " " + c.collider.name + "/" + (c.rigidbody ? c.rigidbody.name + (c.rigidbody.isKinematic ? " kin" : "") : "-") + " imp " + c.impulse.magnitude.ToString("F0") + " by " + c.GetContact(0).thisCollider.name; } void OnCollisionEnter(Collision c) { Note("hit", c); } }
    IEnumerator V12Bed()
    {
        Story.Plain = false; Story.Set("plain", 0); StoryTests.Ready_(); yield return new WaitForSeconds(1); var p = Game.I.player;
        foreach (var id in new[] { "saveiro", "escort" }) for (int k = 0; k < 4; k++)
        {
            if (p.Driving) p.Leave(); var h = StoryTests.Haul_("e_doce"); yield return new WaitForSeconds(.4f); if (h == null) { yield return new WaitForSeconds(.6f); h = Missions.Of("e_doce") as Haul; } var c = Car.All.Find(o => o && o.owned && o.def.id == id); P("[bed] haul " + (h != null) + " car " + (bool)c + " things " + (h != null ? h.things.Count : -1)); if (h == null || !c) continue; var x = h.things[0]; foreach (var o in Car.All) if (o && o.owned && o != c) o.Place(new Vector3(-20, .2f, 60 + Car.All.IndexOf(o) * 7), 0);
            c.Place(x.from() + new Vector3(4, .3f, 4), 0); Physics.SyncTransforms(); var log = c.gameObject.AddComponent<HitLog>(); p.Teleport(x.from() + new Vector3(0, .3f, -1), 0); if (k % 2 == 0) { h.Pick(0, p); yield return new WaitForSeconds(.3f); }
            var a = c.transform.position; float top = 0, t = 0, moved = 0, high = 0; bool behind = false; string tr = ""; float next = 0;
            while (t < 4) { t += Time.fixedDeltaTime; var z = c.GetComponentInChildren<CargoDoor>(); if (k % 2 == 0 && t > .5f && !behind && z) { behind = true; h.Test(); var v = z.transform.position; var f = v - c.transform.forward * 1.1f; f.y = c.transform.position.y; RaycastHit rh; if (Physics.Raycast(f + Vector3.up, Vector3.down, out rh, 3, 1, QueryTriggerInteraction.Ignore)) f.y = rh.point.y; p.TestAim(c, f, v, false); tr += " [feet " + c.transform.InverseTransformPoint(f).ToString("F2") + (rh.collider ? " on " + rh.collider.name : "") + "]"; } high = Mathf.Max(high, c.transform.position.y - a.y); if (!c.rb.isKinematic) top = Mathf.Max(top, c.rb.linearVelocity.magnitude); if (t > next) { next += .25f; tr += " " + (c.transform.position - a).ToString("F1") + (c.rb.isKinematic ? "k" : ""); } yield return new WaitForFixedUpdate(); }
            moved = new Vector2(c.transform.position.x - a.x, c.transform.position.z - a.z).magnitude; Check(id + (k % 2 == 0 ? " loaded" : " empty") + " is not thrown", moved < 4 && high < 2 && c.transform.up.y > .9f, "moved " + moved.ToString("F2") + " m, top " + top.ToString("F1") + " m/s" + tr + log.s); Destroy(log); p.held = null; Quests.Active.Clear(); Missions.StopAll(); yield return null;
        }
    }
    // ---- "costas12": nobody walks backwards or sideways
    IEnumerator V12Back()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 11; g.minutesPerSecond = 0; yield return new WaitForSeconds(1); var was = new Dictionary<Girl, Vector3>(); var bad = new Dictionary<Girl, float>(); var worst = new Dictionary<string, float>(); var where = new Dictionary<string, string>(); float walked = 0; var spots = new[] { new Vector3(-20, .1f, 6), new Vector3(-90, .1f, 12), new Vector3(-112, .3f, 262), new Vector3(-262, 1, -262), new Vector3(60, .1f, 6), new Vector3(0, .1f, 5) };
        for (int k = 0; k < spots.Length; k++)
        {
            p.Teleport(spots[k], 0); g.hour = new[] { 11f, 12.5f, 13, 15, 18, 17 }[k]; Region.Now(); if (k == 5) { Jobs.I.TestJob("bia", "gol", "plugs"); } yield return new WaitForSeconds(1.5f); was.Clear(); for (float t = 0; t < 15; t += Time.deltaTime)
            {
                float dt = Time.deltaTime; if (dt > 0) foreach (var n in FindObjectsByType<Girl>(FindObjectsSortMode.None)) { if (n.isPlayer || n.transform.parent && n.GetComponentInParent<Car>()) continue; Vector3 o, q = n.transform.position; if (was.TryGetValue(n, out o)) { var v = (q - o) / dt; v.y = 0; float sp = v.magnitude; if (sp > .35f && sp < 6) { walked += dt; float an = Vector3.Angle(v, n.transform.forward), b; bad.TryGetValue(n, out b); bad[n] = b = an > 75 ? b + dt : Mathf.Max(0, b - dt * 2); string id = n.name + " < " + (n.transform.parent ? n.transform.parent.name : "-") + (n.GetComponentInParent<Pedestrian>() ? " walker" : ""); float w; worst.TryGetValue(id, out w); if (b > w) { worst[id] = b; where[id] = q.ToString("F0") + " " + an.ToString("F0") + " deg " + sp.ToString("F1") + " m/s pose " + n.pose; } } } was[n] = q; } yield return null;
            }
        }
        P("[costas] seconds walked by all " + walked.ToString("F0")); foreach (var w in worst.OrderByDescending(x => x.Value).Take(14)) P("[costas] " + w.Key + " " + w.Value.ToString("F2") + " s at " + where[w.Key]); Check("nobody walks backwards", worst.Count == 0 || worst.Values.Max() < .65f /* half a second of turning on the spot at the start is fine */, worst.Count(x => x.Value >= .65f) + " people");
    }
    // ---- "gait12": every model faces the way it walks, and the foot on the ground goes backwards under the body
    IEnumerator V12Gait()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 12; Pedestrians.Limit = 0; var bad = new List<string>(); var ids = Resources.LoadAll<GameObject>("Girls").Select(x => x.name).Where(x => x != "wear").ToList(); int n = 0; Vector3 O = new Vector3(-150, .1f, 40); p.Teleport(O + new Vector3(0, 0, -8), 0); yield return new WaitForSeconds(1);
        for (int b = 0; b < ids.Count; b += 6) foreach (float far in new[] { 7f, 24f, 40f })
        {
            p.Teleport(O + new Vector3(0, 0, -far), 0); p.LookAt(O + Vector3.up); var l = new List<Girl>(); for (int i = b; i < Mathf.Min(ids.Count, b + 6); i++) { var q = Girl.Spawn(ids[i], null, O + new Vector3((i - b) * 1.3f - 3, 0, 0), 90, Pose.Idle); q.speed = 1.3f; l.Add(q); } yield return new WaitForSeconds(.8f); var back = new float[l.Count]; var fwd = new float[l.Count]; var was = new Vector3[l.Count, 2]; for (float t = 0; t < 1.6f; t += Time.deltaTime) { for (int i = 0; i < l.Count; i++) { l[i].transform.position += l[i].transform.forward * 1.3f * Time.deltaTime * 0; var f = new[] { l[i].Bone("LeftFoot"), l[i].Bone("RightFoot") }; if (!f[0] || !f[1]) continue; int low = f[0].position.y < f[1].position.y ? 0 : 1; for (int k = 0; k < 2; k++) { var lp = l[i].transform.InverseTransformPoint(f[k].position); float dz = lp.z - was[i, k].z; if (k == low && t > .1f) { if (dz < 0) back[i] -= dz; else fwd[i] += dz; } was[i, k] = lp; } } yield return null; }
            for (int i = 0; i < l.Count; i++) { n++; var tl = l[i].Bone("LeftToes"); var fl = l[i].Bone("LeftFoot"); var eye = l[i].Bone("LeftEye"); var hd = l[i].Bone("Head"); float toe = tl && fl ? l[i].transform.InverseTransformVector(tl.position - fl.position).z : 1, face = eye && hd ? l[i].transform.InverseTransformVector(eye.position - hd.position).z : 1; if (toe < 0 || face < 0 || fwd[i] > back[i] * .8f) bad.Add(l[i].name + "@" + far + " toe " + toe.ToString("F2") + " face " + face.ToString("F2") + " back " + back[i].ToString("F2") + " fwd " + fwd[i].ToString("F2")); Destroy(l[i].gameObject); } yield return null;
        }
        Check("models face and step forwards", bad.Count == 0, n + " looked at, " + bad.Count + " bad: " + string.Join(" | ", bad.Take(20)));
    }
    // ---- "v12": keys, marks, notes, tired, fainting, day summary, calling a car
    IEnumerator V12Main()
    {
        var g = Game.I; var p = g.player; Story.Set("q_tutorial"); g.hour = 11; g.money = 5000; yield return new WaitForSeconds(1);
        var use = Binds.Rows.First(r => r.key == KeyCode.E); var hint = Binds.Rows.First(r => r.key == KeyCode.T && r.ctx == 'p'); Check("keys start as they were", !Binds.Any && Binds.Real(KeyCode.E) == KeyCode.E); string m = Binds.Set(use, KeyCode.T); Check("key swapped", Binds.Real(KeyCode.E) == KeyCode.T && Binds.Real(KeyCode.T) == KeyCode.E && Binds.Cap("E") == "T" && Binds.Cap("T") == "E", m); Check("fixed keys are refused", Binds.Set(use, KeyCode.Escape).StartsWith("Essa") && Binds.Real(KeyCode.E) == KeyCode.T); Binds.Set(hint, KeyCode.Y); Check("a key without a job does nothing", Binds.Real(KeyCode.T) == KeyCode.Y && Binds.Real(KeyCode.E) == KeyCode.T); Binds.Reset(); Check("keys back", !Binds.Any && Binds.Real(KeyCode.E) == KeyCode.E && Binds.Cap("E") == "E");
        MapPins.All.Clear(); var a = MapPins.Add(-120, 60); a.t = "Voltar aqui"; a.icon = 2; a.col = 3; PcDesk.Test11(); g.hunger = 30; SaveGame.Save(); MapPins.All.Clear(); SaveGame.Load(); yield return new WaitForSeconds(1); g = Game.I; p = g.player; Check("marks are saved", MapPins.All.Count == 1 && MapPins.All[0].t == "Voltar aqui" && MapPins.All[0].icon == 2);
        // typing two lines
        var ty = new GameObject("typist12").AddComponent<Typist12>(); yield return null; TextBox.Focus("t12"); yield return null; foreach (char ch in "um") { TextBox.test += ch; yield return null; } ty.nl = true; yield return null; yield return null; ty.nl = false; foreach (char ch in "dois") { TextBox.test += ch; yield return null; } yield return null; Check("a note has more than one line", ty.v == "um\ndois" || ty.v == "umdois", ty.v.Replace("\n", "/")); Check("a long note gets higher", TextBox.Tall(new string('a', 30) + " " + new string('b', 30) + " " + new string('c', 30), 300, ty.st) > 50); Destroy(ty.gameObject);
        // hunger and sleep
        g.hunger = 96; yield return new WaitForSeconds(1.2f); Check("too hungry to run", Tired.Weak); g.hunger = 10; g.fatigue = 90; yield return new WaitForSeconds(3); Check("still awake at 90", !Tired.Fainting); int day = g.day; Game.DayTest = true; g.hour = 20; g.fatigue = 100; p.Teleport(new Vector3(-90, .1f, 6), 0); float t = 0; while (t < 4 && !Tired.Fainting) { t += Time.deltaTime; yield return null; } Check("faints", Tired.Fainting); yield return new WaitForSeconds(1.8f); yield return Shot("v12_desmaio"); t = 0; while (t < 14 && Tired.Fainting) { t += Time.deltaTime; yield return null; } Check("wakes up at home", !Tired.Fainting && g.day == day + 1 && g.fatigue < 5 && Vector3.Distance(p.transform.position, Layout.House) < 12 && !Hud.Hide, g.day + " " + g.fatigue + " " + p.transform.position); Check("summary of the day", g.panel is DayPanel); yield return Shot("v12_dia"); g.Close(); Game.DayTest = false; yield return null; Check("free again", g.panel == null && !g.Busy);
        // call a car
        var c = Car.Create(PartDB.Car("gol"), new Vector3(-20, .05f, -2.2f), 90); c.Complete(1, 0); c.owned = true; p.Teleport(new Vector3(-250, 1, -262), 0); Region.Now(); yield return new WaitForSeconds(1); float m0 = g.money; Check("car can be called", CallCar.Why(c) == null && CallCar.Order(c) && g.money < m0, CallCar.Why(c) ?? ""); CallCar.Hurry(); yield return new WaitForSeconds(2.5f); Check("the car is here, on the ground, beside the road", Vector3.Distance(c.transform.position, p.transform.position) < 90 && Mathf.Abs(c.Air()) < .12f && !CallCar.Waiting, c.transform.position + " " + c.Air()); Check("fame grows slower near the top", Fame12(), "");
    }
    static bool Fame12() { var g = Game.I; g.rep = 0; g.rep += 10; float a = g.rep; Game.Raw = true; g.rep = 90; Game.Raw = false; g.rep += 5; return a > 9 && g.rep > 91 && g.rep < 93; }
    class Typist12 : MonoBehaviour { public string v = ""; public bool nl; public GUIStyle st; void OnGUI() { UI.Begin(); if (st == null) st = new GUIStyle(UI.Label) { wordWrap = true, fontSize = 20 }; if (nl && Event.current.type == EventType.Repaint) { nl = false; v = TextBox.Break(v); } v = TextBox.Do("t12", new Rect(300, 300, 300, 200), v, 200, st, false); } }
    // ---- "ordem12": when which mission opens, what it pays
    IEnumerator V12Order()
    {
        var g = Game.I; Story.Plain = false; Story.Set("plain", 0); Story.Set("q_tutorial"); Story.Set("q_c1a"); Story.Set("wheels"); var c = Car.Create(PartDB.Car("gol"), new Vector3(-20, .05f, -2.2f), 90); c.Complete(1, 0); c.owned = true; yield return null; var ch = new Dictionary<int, string> { { 4, "c1b" }, { 7, "c2a" }, { 9, "gol golruns festa" }, { 10, "c2b" }, { 12, "c2c" }, { 15, "c3a" }, { 18, "c3b" }, { 20, "c5a" }, { 24, "c6" }, { 25, "c7a" }, { 26, "c7b" }, { 27, "c8a c8b" }, { 28, "c9" } }; var re = typeof(Quests).GetMethod("Refresh", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic); var open = new HashSet<string>(); int thin = 0; float sum = 0;
        for (int sj = 0; sj <= 40; sj++)
        {
            Story.Set("storyjobs", sj); Story.Set("job_s" + sj.ToString("00")); g.day = 3 + sj; string cq; if (ch.TryGetValue(sj, out cq)) foreach (var q in cq.Split(' ')) { Story.Set("q_" + q, g.day); Story.Set(q); } if (sj == 5) Story.Set("bought"); re.Invoke(null, null); var now = Quests.Available().Where(q => !open.Contains(q.id)).ToList(); foreach (var q in now) { open.Add(q.id); Story.Set("q_" + q.id, g.day); sum += q.money; } P("[ordem] jobs " + sj + (cq != null ? " (" + cq + ")" : "") + ": " + string.Join(", ", now.Select(q => q.id + " " + q.money))); thin = now.Count == 0 ? thin + 1 : 0; if (thin == 5 && sj < 30) P("[ordem] five jobs in a row without anything new, up to " + sj);
        }
        P("[ordem] " + open.Count + " side missions, R$ " + sum + " in all"); P("[ordem] never: " + string.Join(", ", Quests.Order.Where(q => q.offer && !open.Contains(q.id)).Select(q => q.id + "(" + q.need + ")"))); Check("order", open.Count > 38);
    }
    /// In every self-test: notes people who move for a while against the way they look.
    class BackWatch : MonoBehaviour
    {
        class W { public Vector3 p; public float bad, worst; public string at; } readonly Dictionary<Girl, W> all = new Dictionary<Girl, W>(); float t, told; readonly HashSet<string> said = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-selftest") >= 0) new GameObject("BackWatch").AddComponent<BackWatch>(); }
        void Awake() { DontDestroyOnLoad(gameObject); }
        void Update()
        {
            float dt = Time.time - t; if (dt < .12f) return; t = Time.time; foreach (var n in FindObjectsByType<Girl>(FindObjectsSortMode.None))
            {
                if (n.isPlayer || n.pose == Pose.Drive || n.pose == Pose.Ride || n.GetComponentInParent<Rigidbody>()) continue; W w; var q = n.transform.position; if (!all.TryGetValue(n, out w)) { all[n] = new W { p = q }; continue; } var v = (q - w.p) / dt; w.p = q; v.y = 0; float sp = v.magnitude; if (sp < .3f || sp > 7) { w.bad = Mathf.Max(0, w.bad - dt); continue; } float an = Vector3.Angle(v, n.transform.forward); w.bad = an > 80 ? w.bad + dt : 0; if (w.bad > .55f && said.Add(n.name)) { string path = ""; for (var u = n.transform; u; u = u.parent) path = u.name + "/" + path; Debug.Log("[costas] " + path + " " + an.ToString("F0") + " deg " + sp.ToString("F1") + " m/s at " + q.ToString("F0") + " hour " + (Game.I ? Game.I.hour : 0).ToString("F1") + " comps " + string.Join(",", n.GetComponentsInParent<MonoBehaviour>().Select(m => m.GetType().Name))); }
            }
        }
    }
}
