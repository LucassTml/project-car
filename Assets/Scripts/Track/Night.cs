using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// One rival of the ladder. grip: sideways and braking limit in g; nerve: how rarely she misses a braking point (0..1); tune: engine power against stock.
public class NightRival { public string id, name, model, car, col, col2, course, limitText, job, bio, invite, before, win, lose, again, prize, prizeText; public int dye; public float limit, tune = 1, grip, nerve, stake; public Pose pose = Pose.Idle; public string[] gang; }

/// Night races on the mountain road, 21h to 3h: a ladder of eight duels. The rival's car is moved along the road by its own power, weight, gearing and grip. No help from distance.
public static class Night
{
    public const float Open = 21, Close = 3; [Serializable] class Rec { public string id; public int wins, losses; public float best, rival; } [Serializable] class S { public List<Rec> rec = new List<Rec>(); public float fame; public int invited = -1, seen, day; public bool crown, met; public List<string> chat = new List<string>(); }
    static S s = new S(); public static float Fame { get { return s.fame; } } public static int Unread { get { return Mathf.Max(0, s.chat.Count - s.seen); } } public static bool Crown { get { return s.crown; } }
    static Rec R(string id) { var r = s.rec.Find(x => x.id == id); if (r == null) s.rec.Add(r = new Rec { id = id }); return r; } public static bool Beaten(string id) { return s.rec.Any(x => x.id == id && x.wins > 0); } public static float Best(string id) { var r = s.rec.Find(x => x.id == id); return r == null ? 0 : r.best; }
    public static List<NightRival> Ladder { get { return RoadTalk.Rivals; } } public static int Rank { get { int n = 0; while (n < Ladder.Count && Beaten(Ladder[n].id)) n++; return n; } }
    public static bool Hours { get { float h = Game.I.hour; return h >= Open || h < Close; } }
    static Transform root; static NightMeet meet;
    /// The road of a running race: other traffic must stay off it (null = no race).
    public static RoadPath Closed { get { return D != null ? D.road : null; } }

    public static void Build(Transform host)
    {
        root = Kit.Node(host, Vector3.zero, "noite").transform; meet = root.gameObject.AddComponent<NightMeet>(); s = new S(); D = null; SaveGame.Register("noite", () => JsonUtility.ToJson(s), j => { Stop(); s = string.IsNullOrEmpty(j) ? new S() : JsonUtility.FromJson<S>(j) ?? new S(); }); foreach (var r in Ladder) RoadLife.Cast_(r.id, r.name, r.model, r.dye, r.job, r.col2 ?? "c9a0ff", r.bio);
    }

    // ---------- courses on the Estrada da Serra
    public class Course { public string id, name; public float s0, s1; public int dir { get { return s1 > s0 ? 1 : -1; } } public float Len { get { return Mathf.Abs(s1 - s0); } } }
    static float mir = -1; static RoadPath Serra_ { get { return Roads.Get("serra"); } } public static float Mir { get { if (mir < 0) mir = Serra_.Nearest(Serra.Mirante, out _); return mir; } }
    public static Course Get(string id) { float L = Serra_.Length; switch (id) { case "descida": return new Course { id = id, name = "Descida: Mirante até o pé da serra", s0 = Mir - 34, s1 = 112 }; case "subida": return new Course { id = id, name = "Subida: pé da serra até o Mirante", s0 = 72, s1 = Mir - 30 }; case "praia": return new Course { id = id, name = "Descida: Mirante até a praia", s0 = Mir + 34, s1 = L - 74 }; default: return new Course { id = "toda", name = "A Serra inteira, da Vila até a praia", s0 = 72, s1 = L - 74 }; } }

    // ---------- the rival's car
    public class Runner
    {
        public NightRival who; public RoadPath road; public Course c; public GameObject go; public CarBody body; public Transform lean; public readonly List<Transform> wheels = new List<Transform>(); public Rigidbody rb; public Girl girl; public CarDef def; public float d, v, off, fin, pace = 1, push, wob, slip, brakeLit, shift, blockedT; public int gear = 1; AudioSource snd, skid; float[] vmax, line; float mu, power, mass, errT, errSide, nextErr = 60; bool blocked; int tick; const float Ds = 2; static readonly Collider[] hits = new Collider[16]; Light beam; public float top;
        public Runner(NightRival w, Course co, Transform parent, bool visible = true)
        {
            who = w; road = Serra_; c = co; def = PartDB.Car(w.car); mass = def.mass + 75; power = PartDB.Engines[def.engine].hp * 735.5f * .84f * w.tune; mu = w.grip * (1 - .15f * Weather.Wet); pace = Random.Range(.985f, 1.012f); Plan(); if (!visible) return;
            go = Kit.Node(parent, Vector3.zero, "rival_" + w.id); lean = Kit.Node(go.transform, Vector3.zero, "lean").transform; body = new CarBody(def, def.wr); body.Build(lean, Kit.Hex(w.col)); if (w.col2 != null) body.paint.SetColor("_Color2", Kit.Hex(w.col2)); body.Wear(.08f, 0); var m = body.model;
            for (int i = 0; i < 4; i++) { bool left = i % 2 == 0; var n = Kit.Node(lean, new Vector3((left ? -1 : 1) * (def.wid / 2 - .115f), def.wr, (i < 2 ? 1 : -1) * def.wb / 2 + def.ax), "roda").transform; Kit.MeshObj(n, m.Find("wheel", "trim"), body.trim, Vector3.zero, new Vector3(0, left ? 180 : 0, 0)); wheels.Add(n); }
            var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(0, def.hgt / 2 + .1f, 0); b.size = new Vector3(def.wid, def.hgt - .2f, def.len); rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.mass = mass; go.AddComponent<NightHit>().r = this; girl = Girl.Spawn(Girl.Exists(w.model) ? w.model : "ped10", lean, body.seat, 0, Pose.Drive); if (girl) { girl.lookAtPlayer = false; girl.cheap = true; if (w.dye > 0) girl.Tint(Folk.Dyes[w.dye]); girl.Ride(body, lean, def); }
            snd = Sfx.Loop("idle", go.transform, Vector3.up * .5f, .6f, 85); snd.clip = EngineTone.Get(PartDB.Engines[def.engine], false); snd.Play(); skid = Sfx.Loop("skid", go.transform, Vector3.zero, 0, 60); beam = Kit.Lamp(go.transform, new Vector3(0, .75f, def.len / 2 + .1f), Kit.Hex("fff0cf"), 44, 2.4f); beam.type = LightType.Spot; beam.spotAngle = 74; beam.transform.localEulerAngles = new Vector3(5, 0, 0); body.Lamps(1.3f, .4f, 0, 0, 0, 0, 1); off = -2.1f; Put(true);
        }
        float SAt(float x) { return c.s0 + c.dir * x; }
        /// How fast every metre can be taken: curves by grip, then braking distances backwards.
        void Plan()
        {
            int n = Mathf.CeilToInt((c.Len + 160) / Ds) + 1; vmax = new float[n]; line = new float[n]; var k = new float[n]; for (int i = 0; i < n; i++) { float q = SAt(i * Ds); k[i] = Mathf.DeltaAngle(road.Yaw(q - 5), road.Yaw(q + 5)) * Mathf.Deg2Rad / 10 * c.dir; } for (int i = 0; i < n; i++) { float a = 0; for (int j = -4; j <= 4; j++) a += k[Mathf.Clamp(i + j, 0, n - 1)]; line[i] = Mathf.Clamp(a / 9 * 62, -2.3f, 2.3f); }
            for (int i = 0; i < n; i++) { float R = 1 / Mathf.Max(.002f, Mathf.Abs(k[i])) + (Mathf.Abs(line[i]) > .4f ? 3.2f : 0); vmax[i] = Mathf.Min(62, Mathf.Sqrt(mu * 9.81f * R)) * pace; } for (int i = n - 2; i >= 0; i--) { float g = Slope(i * Ds) * 9.81f, b = Mathf.Max(1.5f, mu * 9.81f * .74f + g); vmax[i] = Mathf.Min(vmax[i], Mathf.Sqrt(vmax[i + 1] * vmax[i + 1] + 2 * b * Ds)); }
        }
        float Slope(float x) { var a = road.At(SAt(x), out _); var b = road.At(SAt(x + 4), out _); return (b.y - a.y) / 4; }
        static float I(float[] a, float x) { x = Mathf.Clamp(x / Ds, 0, a.Length - 1.001f); int i = (int)x; return Mathf.Lerp(a[i], a[i + 1], x - i); }
        /// One step of its own physics: engine power at this speed and gear, tyres, air, slope, brakes.
        public void Step(float dt, float pd, float poff, float pv, bool player)
        {
            float want = I(vmax, d), tgt = I(line, d + v * .25f); errT -= dt; if (d > nextErr) { nextErr = d + Random.Range(90f, 170f); if (Random.value > who.nerve && Mathf.Abs(I(line, d + 20)) > 1) { errT = 1.5f; errSide = -Mathf.Sign(I(line, d + 20)); } } if (errT > 0) { tgt += errSide * 3.1f * Mathf.Sin(Mathf.Clamp01(errT / 1.5f) * Mathf.PI); want *= .84f; }
            if (player && fin == 0) { float a = pd - d, lat = poff - off; if (a > -4.6f && a < 5 + v * .8f && Mathf.Abs(lat) < 2.5f) { float free = poff > 0 ? poff - 2.5f : poff + 2.5f; if (Mathf.Abs(a) < 4.7f) free = off + (off > poff ? 1.4f : -1.4f); tgt = Mathf.Clamp(free, -3.4f, 3.4f); if (a > 0 && a < 4.8f + Mathf.Max(0, v - pv) * .7f && Mathf.Abs(lat) < 1.75f) want = Mathf.Min(want, Mathf.Max(1.5f, pv * .97f)); } }
            if (go && (++tick & 3) == 0) blocked = Ahead(); if (blocked) { blockedT += dt; want = Mathf.Min(want, 0); if (blockedT > 1.2f && blockedT < 6) { want = 3.5f; tgt = off > 0 ? -3.3f : 3.3f; } } else blockedT = Mathf.Max(0, blockedT - dt);
            var Rt = def.Ratios; float redl = PartDB.Engines[def.engine].redline, rpm = v / def.wr * 9.549f * Rt[gear - 1] * def.gr; if (shift > 0) shift -= dt; if (rpm > redl * .96f && gear < Rt.Length) { gear++; shift = .24f; } else if (gear > 1 && v / def.wr * 9.549f * Rt[gear - 2] * def.gr < redl * .78f) { gear--; shift = .12f; } float x = Mathf.Clamp(rpm / redl, .22f, 1), pw = power * (x < .84f ? Mathf.Pow(x / .84f, .8f) : 1 - (x - .84f) * .5f); if (shift > 0) pw = 0; if (rpm > redl) pw = 0;
            float acc = Mathf.Min(pw / (mass * Mathf.Max(3, v)), mu * 9.81f * (def.drive == "FWD" ? .5f : .56f)) - .42f * v * v / mass - .16f - Slope(d) * 9.81f; float o = v; if (v > want + .1f) { v = Mathf.Max(want, v - (mu * 9.81f * .92f) * dt); brakeLit = .15f; } else v = Mathf.Min(want, v + acc * dt); v = Mathf.Max(0, v); if (fin > 0) { v = Mathf.MoveTowards(v, 0, dt * 7.5f); want = v; } top = Mathf.Max(top, v); brakeLit -= dt; push = Mathf.MoveTowards(push, 0, dt * 2.2f);
            off = Mathf.MoveTowards(off, Mathf.Clamp(tgt + push, -3.7f, 3.7f), dt * Mathf.Min(3.6f, .5f + v * .17f)); d += v * dt; slip = Mathf.Lerp(slip, Mathf.Clamp01(Mathf.Abs(I(line, d)) / 2.3f) * Mathf.Clamp01(v / Mathf.Max(1, want) - .9f) * 10, dt * 5); if (go) Put(false);
        }
        bool Ahead() { Vector3 dir, q = road.At(SAt(d + def.len / 2 + 2 + v * .5f), out dir); float look = 2 + v * .5f; q = road.Beside(SAt(d + def.len / 2 + look / 2 + .3f), off * c.dir, .9f); int n = Physics.OverlapBoxNonAlloc(q, new Vector3(def.wid / 2 + .1f, .6f, look / 2), hits, Quaternion.LookRotation(dir), ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var r = hits[i].attachedRigidbody; if (r == rb || r && D != null && D.car && r == D.car.rb) continue; if (r && r.mass >= 5 || hits[i].GetComponentInParent<Player>() || hits[i].GetComponentInParent<Girl>()) return true; } return false; }
        void Put(bool snap) { float a = def.len * .34f, o = off * c.dir; Vector3 f = road.Beside(SAt(d + a), o), b = road.Beside(SAt(d - a), o), p = (f + b) / 2 + Vector3.up * .025f; float drift = Mathf.Clamp(-I(line, d) * slip * 2.2f, -9, 9); var rot = Quaternion.LookRotation(f - b) * Quaternion.Euler(0, wob - drift, 0); wob = Mathf.MoveTowards(wob, 0, Time.fixedDeltaTime * 30); if (snap) { go.transform.SetPositionAndRotation(p, rot); rb.position = p; rb.rotation = rot; } else { rb.MovePosition(p); rb.MoveRotation(rot); } }
        public void Look(float dt)
        {
            foreach (var w in wheels) w.Rotate(v / def.wr * Mathf.Rad2Deg * dt, 0, 0, Space.Self); float redl = PartDB.Engines[def.engine].redline, rpm = v / def.wr * 9.549f * def.Ratios[gear - 1] * def.gr; snd.pitch = Mathf.Lerp(snd.pitch, .55f + Mathf.Clamp01(rpm / redl) * 1.25f, dt * 9); snd.volume = (.4f + Mathf.Clamp01(rpm / redl) * .45f) * Settings.SfxVol; skid.volume = Mathf.Lerp(skid.volume, Mathf.Clamp01(slip) * .4f * Settings.SfxVol, dt * 6); lean.localRotation = Quaternion.Slerp(lean.localRotation, Quaternion.Euler(brakeLit > 0 ? 1.3f : -.4f, 0, Mathf.Clamp(I(line, d) * v * .035f, -3, 3)), dt * 5); body.Animate(dt, 0, Mathf.Clamp(I(line, d + 6) * .14f, -.5f, .5f)); int k = brakeLit > 0 ? 1 : 0; if (k != lit) { lit = k; body.Lamps(1.3f, k == 1 ? 1.6f : .4f, 0, 0, 0, 0, 1); }
        }
        int lit; public void Free() { if (body != null) body.Free(); if (go) UnityEngine.Object.Destroy(go); }
        /// The whole course on its own, as fast as the computer can (balance checks).
        public float Solo(out float topKmh) { float t = 0; while (d < c.Len && t < 600) { Step(.02f, -999, 0, 0, false); t += .02f; } topKmh = top * 3.6f; return t; }
    }

    // ---------- a duel
    public class Duel { public NightRival who; public Course c; public RoadPath road; public Car car; public Runner r; public int phase /* 1 staging 2 countdown 3 race 4 over */, mult; public float t, d, off, best, off2, roll, still, tFin, goAt, gap, endAt; public bool win; public string why = ""; public int say = -1; public GameObject props; public GameObject flag; public Girl flagGirl; public bool talked; }
    static Duel D; public static Duel Cur { get { return D; } } public static bool Bot; static float[] bv; static float msgT; static string msg, sub;
    static void Say(string a, string b, float t) { msg = a; sub = b; msgT = Time.time + t; }
    /// The car she would race with: the one she sits in, else the nearest own one that runs.
    public static Car Mine() { var p = Game.I.player; if (p.Driving) return p.car.owned ? p.car : null; Car b = null; float bd = 130; foreach (var c in Car.All) if (c && c.owned && c.motor && c.AllWheels && !c.Moto && TowRig.Carrying(c) == null) { float q = Vector3.Distance(c.transform.position, p.transform.position); if (q < bd) { bd = q; b = c; } } return b; }
    /// null = may race this rival with this car, otherwise the reason in plain words.
    public static string Why(NightRival w, Car c)
    {
        int i = Ladder.IndexOf(w); if (i > Rank) return "Ela só corre com quem já ganhou de " + Ladder[i - 1].name + "."; if (!Hours) return "As corridas são das 21h às 3h."; if (!c) return "Traga um carro seu, andando, até o Mirante."; if (c.Moto) return "Aqui é duelo de carro. Moto fica para assistir."; if (!c.owned) return "Só vale carro seu. Emprestado, não."; if (!c.motor || c.motor.seized) return "Esse carro não está em condição de correr."; if (!c.AllWheels) return "Faltam rodas."; float cv = c.CvNow; if (w.limit > 0 && cv > w.limit) return "Limite desta corrida: " + w.limit.ToString("F0") + " cv. O seu " + c.def.name + " tem " + cv.ToString("F0") + "."; if (c.fuel < 2) return "Tanque quase vazio. Abasteça antes."; return null;
    }
    public static float Stake(NightRival w, int mult) { return w.stake * mult; }
    public static bool Start(NightRival w, int mult)
    {
        var c = Mine(); var why = Why(w, c); if (why != null) { Game.I.Say(why, UI.Yellow); Sfx.Play("error", .5f); return false; } var p = Game.I.player; if (p.held) { Game.I.Say("Largue o que está segurando primeiro [G]."); return false; } if (!Game.I.Pay(Stake(w, mult), "Aposta contra " + w.name)) return false; Stop(); Game.I.fade = 1; if (!p.Driving) p.Enter(c); if (p.car != c) { Game.I.Earn(Stake(w, mult), "Aposta devolvida"); return false; }
        var co = Get(w.course); D = new Duel { who = w, c = co, road = Serra_, car = c, mult = mult, phase = 1 }; var at = D.road.Beside(co.s0, 2.1f * co.dir, .06f); float yaw = D.road.Yaw(co.s0) + (co.dir > 0 ? 0 : 180); c.Place(at, yaw); c.lights = true; Hold(true); D.r = new Runner(w, co, root); D.off = 2.1f; Props(); D.goAt = Random.Range(3.9f, 4.7f); Say(w.name, co.name + "  •  " + (co.Len / 1000).ToString("0.0") + " km", 5); meet.Hide(w.id, true); if (Route.On) Route.Clear(); StoryBus.Fire("night_start:" + w.id); return true;
    }
    static void Hold(bool on) { if (D == null || !D.car) return; D.car.rb.constraints = on ? RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationY : RigidbodyConstraints.None; }
    static void Props()
    {
        D.props = Kit.Node(root, Vector3.zero, "largada"); var t = D.props.transform; Gate(t, D.c.s0 + D.c.dir * 3.4f, false); Gate(t, D.c.s1, true); var fp = D.road.At(D.c.s0 + D.c.dir * 9.5f, out _); D.flag = Kit.Node(t, fp, "bandeirada", new Vector3(0, D.road.Yaw(D.c.s0) + (D.c.dir > 0 ? 180 : 0), 0)); D.flagGirl = Girl.Spawn("ped11", D.flag.transform, Vector3.zero, 0, Pose.HandsOnHips); if (D.flagGirl) D.flagGirl.Tint(Folk.Dyes[1]); var hand = D.flagGirl ? D.flagGirl.Bone("RightHand") : null; if (hand) { var m = Kit.Node(hand, Vector3.zero, "bandeira").transform; Kit.Cyl(m, new Vector3(0, .25f, 0), .010f, .6f, Kit.Mat(Color.white, .3f), null, false, 6); foreach (float k in new[] { 0, 180f }) Kit.Card(m, new Vector3(.22f, .42f, k > 0 ? .003f : -.003f), new Vector2(.42f, .28f), Checker, new Vector3(0, k, 0)); }
        for (int i = 0; i < 4; i++) { float q = D.c.s1 + D.c.dir * (6 + i * 1.4f), sd = i % 2 == 0 ? 1 : -1; var p = D.road.Beside(q, sd * (D.road.half + 1.1f)); p.y = RoadLife.Ground(p); var g = Girl.Spawn("ped" + (2 + i * 3).ToString("00"), t, Vector3.zero, 0, Pose.Cheer); if (!g) continue; g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, D.road.Yaw(q) + (sd > 0 ? -90 : 90), 0); g.Tint(Folk.Dyes[i + 1]); }
    }
    static Material checker; static Material Checker { get { if (!checker) checker = Kit.TexMat(Kit.Tex("quadriculada", 64, 32, (u, v) => ((int)(u * 8) + (int)(v * 4)) % 2 == 0 ? Color.white : new Color(.05f, .05f, .06f)), .15f); return checker; } }
    /// Two poles with lamps and a banner across the road.
    static void Gate(Transform p, float at, bool finish)
    {
        var n = Kit.Node(p, D.road.At(at, out _), finish ? "chegada" : "linha", new Vector3(0, D.road.Yaw(at) + (D.c.dir > 0 ? 0 : 180), 0)).transform; var pole = Kit.Mat(Kit.Hex("2a2a30"), .5f, .6f); var gl = Kit.Glow(Kit.Hex(finish ? "ffe9c0" : "ff5fa8"), 3); foreach (int k in new[] { -1, 1 }) { float x = k * (D.road.half + .55f); Kit.Box(n, new Vector3(x, 2.1f, 0), new Vector3(.12f, 4.6f, .12f), pole, false); Kit.Box(n, new Vector3(x - k * .07f, 2.2f, 0), new Vector3(.025f, 4, .05f), gl, false); } float w = D.road.half * 2 + 1; Kit.Box(n, new Vector3(0, 4.3f, 0), new Vector3(w, .62f, .05f), Kit.Mat(Kit.Hex(finish ? "f4f0e6" : "2a1530"), .3f), false); foreach (float q in new[] { 0, 180f }) Kit.Text(n, new Vector3(0, 4.3f, q > 0 ? .035f : -.035f), finish ? "CHEGADA" : "CORUJAS DA SERRA", .42f, Kit.Hex(finish ? "1a1a1e" : "ff9fd0"), new Vector3(0, q, 0)); foreach (float y in new[] { 4.66f, 3.94f }) Kit.Box(n, new Vector3(0, y, 0), new Vector3(w, .1f, .055f), finish ? Checker : gl, false); for (int i = 0; i < 9; i++) for (int j = 0; j < 2; j++) Kit.Box(n, new Vector3(-4 + i, .034f, (i + j) % 2 * .5f + (j - .5f) * 1f - .25f), new Vector3(1, .012f, .5f), Kit.Mat(i % 2 == 0 ? Color.white : Kit.Hex("17171a"), .2f), false); Kit.Lamp(n, new Vector3(0, 3.7f, -.6f), Kit.Hex(finish ? "fff0d0" : "ff9fd0"), 13, 1.8f);
    }
    public static void Stop() { if (D == null) return; Hold(false); if (D.car && D.car.driver && Bot) D.car.driver.TestInput(0, .4f, 0, false); if (D.r != null) D.r.Free(); if (D.props) UnityEngine.Object.Destroy(D.props); if (meet) meet.Hide(D.who.id, false); D = null; }

    /// Progress of the player along the course, looked up close to where she was.
    static void Follow(float dt)
    {
        var q = D.car.transform.position; var r = D.road; float s0 = D.c.s0 + D.c.dir * D.d, best = 1e9f, bs = s0; for (float a = -36; a <= 36; a += 2) { var p = r.At(s0 + a, out _); float e = (p.x - q.x) * (p.x - q.x) + (p.z - q.z) * (p.z - q.z); if (e < best) { best = e; bs = s0 + a; } } for (float a = -1.6f; a <= 1.6f; a += .4f) { var p = r.At(bs + a, out _); float e = (p.x - q.x) * (p.x - q.x) + (p.z - q.z) * (p.z - q.z); if (e < best) { best = e; bs += a; } } float nd = (bs - D.c.s0) * D.c.dir, lim = Mathf.Abs(D.car.speed) * dt * 2 + .8f; Vector3 dir; var c0 = r.At(bs, out dir); D.off = Vector3.Dot(q - c0, Vector3.Cross(Vector3.up, dir)) * D.c.dir; float dist = Mathf.Sqrt(best); if (dist < 11) D.d = Mathf.MoveTowards(D.d, nd, lim); D.off2 = dist > 15 ? D.off2 + dt : 0;
        if (D.off2 > 2.5f) Rescue("Fora da estrada!");
    }
    static void Rescue(string why) { D.off2 = 0; float q = D.c.s0 + D.c.dir * Mathf.Max(0, D.d - 4); var p = D.road.Beside(q, 1.6f * D.c.dir, .1f); if (D.r != null && Mathf.Abs(D.r.d - D.d) < 9) p = D.road.Beside(q - D.c.dir * 8, 1.6f * D.c.dir, .1f); D.car.rb.linearVelocity = Vector3.zero; D.car.rb.angularVelocity = Vector3.zero; D.car.Place(p, D.road.Yaw(q) + (D.c.dir > 0 ? 0 : 180)); Game.I.fade = .8f; Say(why, "De volta ao asfalto, do zero", 2.2f); }

    static void Fixed(float dt)
    {
        var g = Game.I; var p = g.player; if (D == null) return; if (!D.car) { Stop(); return; } D.t += dt; var car = D.car;
        if (p.car != car && D.phase < 4) { Over(false, "Você abandonou o carro."); return; } if (Bot && p.car == car) Drive(p, dt);
        if (D.phase == 1) { bool on = car.motor && car.motor.running; if (!on && D.t > 1.5f && Mathf.Repeat(D.t, 6) < dt) Say("Ligue o motor!", "[I] ignição e segure [K]", 4); if (on && D.t > 2.2f) { D.phase = 2; D.t = 0; } return; }
        if (D.phase == 2) { int k = (int)(D.t / 1.05f); if (k != D.say && k < 4) { D.say = k; if (k > 0) { Say((4 - k).ToString(), "", 1); Sfx.Play("tick", 1, .8f); } if (D.flagGirl) D.flagGirl.pose = k == 0 ? Pose.HandsOnHips : k == 1 ? Pose.Point : Pose.Cheer; } if (D.t > D.goAt) { Hold(false); D.phase = 3; D.t = 0; Say("VAI!", "", 1.3f); Sfx.Play("horn"); Sfx.Play("win", .5f); if (D.flagGirl) D.flagGirl.pose = Pose.Cheer; } return; }
        if (D.flag && D.t < 3) { D.flag.transform.position += D.flag.transform.right * dt * 3.4f * D.c.dir; if (D.flagGirl) D.flagGirl.speed = D.t < 1.8f ? 2 : 0; if (D.t > 1.8f) D.flag.transform.position -= D.flag.transform.right * dt * 3.4f * D.c.dir; }
        if (D.phase == 3 || D.r.fin > 0 || D.r.v > .1f) { D.r.Step(dt, D.d, D.off, Mathf.Max(0, car.speed), true); if (D.r.fin == 0 && D.r.d >= D.c.Len) { D.r.fin = D.t; Sfx.At("horn", D.r.go.transform.position, 1, 1.1f); } } if (D.phase != 3) return;
        Follow(dt); D.gap = (D.d - D.r.d) / Mathf.Max(9, (Mathf.Max(0, car.speed) + D.r.v) / 2); if (Vector3.Dot(car.transform.up, Vector3.up) < .25f) { D.roll += dt; if (D.roll > 1.6f) { Over(false, "O carro capotou."); return; } } else D.roll = 0;
        if (!car.motor || car.motor.seized) { Over(false, "O motor quebrou."); return; } if (!car.AllWheels) { Over(false, "Perdeu uma roda."); return; } D.still = !car.motor.running || Mathf.Abs(car.speed) < .6f ? D.still + dt : 0; if (D.still > 22) { Over(false, "Você ficou pelo caminho."); return; } if (D.d >= D.c.Len) { D.tFin = D.t; Over(D.r.fin == 0 || D.t < D.r.fin, ""); return; } if (D.r.fin > 0 && D.t > D.r.fin + 35) Over(false, "Ela já chegou e tomou um café.");
    }
    static void Over(bool win, string why)
    {
        var w = D.who; var r = R(w.id); D.phase = 4; D.win = win; D.why = why; D.endAt = Time.time + 6.5f; float stake = Stake(w, D.mult); bool first = win && r.wins == 0; if (D.tFin > 0 && (r.best == 0 || D.tFin < r.best)) r.best = D.tFin; if (D.r.fin > 0) r.rival = D.r.fin;
        if (win) { r.wins++; Game.I.Earn(stake * 2, "Aposta ganha de " + w.name); s.fame = Mathf.Min(100, s.fame + (first ? 9 : 1.5f)); Game.I.rep = Mathf.Min(100, Game.I.rep + (first ? 2.5f : .4f)); Say("VITÓRIA!", T(D.tFin) + (D.r.fin > 0 ? "" : "  •  " + Mathf.Abs(D.gap).ToString("0.0") + " s na frente") + "  •  " + Game.Brl(stake * 2), 6.5f); Sfx.Play("win"); if (first) Prize(w); } else { r.losses++; s.fame = Mathf.Max(0, s.fame - 1); Say(why != "" ? "DERROTA" : "FOI POR POUCO", why != "" ? why : T(D.tFin) + "  •  " + w.name + ": " + T(D.r.fin), 6.5f); Sfx.Play("lose"); }
        StoryBus.Fire((win ? "night_win:" : "night_lose:") + w.id, D.tFin); StoryBus.Fire("race_finish:noite_" + w.id, win ? 1 : 2); if (first && Rank < Ladder.Count) s.invited = -1;
    }
    public static string T(float v) { int m = (int)(v / 60); return m + ":" + (v - m * 60).ToString("00.0", System.Globalization.CultureInfo.InvariantCulture); }
    static void Prize(NightRival w)
    {
        var q = (w.prize ?? "").Split(':'); if (q[0] == "mod") Deliveries.I.Add(new List<string> { w.prize }, true); else if (q[0] == "rare") { if (!Rare.Found(q[1])) Rare.Give(q[1], Game.I.player.transform.position + Vector3.up * .4f + Game.I.player.car.transform.right * -2.2f); else Game.I.Earn(2500, "Prêmio de " + w.name); } else if (q[0] == "money") Game.I.Earn(float.Parse(q[1]), "Prêmio de " + w.name);
        else if (q[0] == "car") { var sp = Dealer.Spot(); var c = Car.Create(PartDB.Car(q[1]), new Vector3(sp.x, sp.y, sp.z), sp.w, Kit.Hex("5a1030")); c.Complete(.96f, .03f); foreach (var m in new[] { "turbo", "intercooler", "suspensao", "pneus", "freios" }) c.mods.Add(m); c.mods.Add("rainha"); c.fuel = 30; c.owned = true; s.crown = true; StoryBus.Fire("car_bought:" + q[1]); StoryBus.Fire("night_queen"); }
        if (!string.IsNullOrEmpty(w.prizeText)) Game.I.Say("Prêmio: " + w.prizeText, UI.Green);
    }
    /// After the result the rival has the last word, then the choice: again, back to the meeting, or stay.
    static void After()
    {
        var w = D.who; bool win = D.win; var girl = D.r.girl && Vector3.Distance(D.r.go.transform.position, Game.I.player.transform.position) < 40 ? D.r.girl : null; D.talked = true; var c = RoadTalk.C(w.id + "_depois", (win ? w.lose : w.win) + "\n? Revanche, agora {act:_nrev}\n? Voltar ao Mirante {act:_nvolta}\n? Vou ficar por aqui"); int mult = D.mult; Story.Acts["_nrev"] = () => { Game.I.Close(); Stop(); Start(w, mult); }; Story.Acts["_nvolta"] = () => { Game.I.Close(); Stop(); Back(); }; TalkPanel.Start(c, w.id, null, girl, () => { if (D != null && D.phase == 4) Stop(); });
    }
    /// Back to the viewpoint without driving the whole mountain again.
    static void Back() { var p = Game.I.player; Game.I.fade = 1; var at = Serra_.Beside(Mir - 12, 2.2f, .08f); if (p.Driving) { p.car.rb.linearVelocity = Vector3.zero; p.car.Place(at, Serra_.Yaw(Mir - 12)); } else p.Teleport(at, 0); }

    public static void Tick(float dt)
    {
        if (meet) meet.See(dt); if (D != null) { D.r.Look(dt); if (D.phase == 4 && Time.time > D.endAt && !D.talked && Game.I.panel == null) { if (Story.Plain) { Stop(); return; } var v = Game.I.player.car ? Mathf.Abs(Game.I.player.car.speed) : 0; if (v < 2 || Time.time > D.endAt + 9) After(); } }
        if (Story.Plain || Creative.On || !Quests.Done("tutorial") || D != null || Rank >= Ladder.Count) return; float h = Game.I.hour; if (s.invited < 0 && h > 20 && h < 23.5f && Game.I.day > s.day && (Rank > 0 || Game.I.day >= 3 && Car.All.Any(c => c && c.owned && !c.Moto && c.motor && c.motor.running))) { var w = Ladder[Rank]; s.invited = Rank; s.day = Game.I.day; s.chat.Add(w.id + "|" + w.invite + "|" + Game.I.day); RoadLife.Chat(w.id, w.name, w.model, "happy", w.invite, "Mirante da Serra, das 21h às 3h"); Sfx.Play("mail", .7f); }
    }
    public static void FixedStep(float dt) { if (D != null) Fixed(dt); }
    public static string Hint(out string head, out Vector3? at) { head = null; at = null; if (D == null) return null; head = "Duelo: " + D.who.name; if (D.phase == 4) return D.win ? "Você ganhou!" : "Não foi dessa vez."; at = D.road.At(D.c.s1, out _) + Vector3.up * 3; return D.phase < 3 ? "Espere a bandeirada." : "Chegue primeiro ao fim do percurso."; }

    // ---------- automatic driver (tests): same plan as the rivals, but through pedals and wheel of a real car
    static void Drive(Player p, float dt)
    {
        var c = D.car; if (c.motor && !c.motor.running) { c.ignitionOn = true; c.autoBox = p.auto = true; p.TestInput(.1f, 0, 0, true); return; } if (c.gear < 1) c.gear = 1; if (D.phase < 3) { p.TestInput(0, 0, 0, false); return; } if (D.phase == 4) { p.TestInput(0, .7f, 0, false); return; }
        if (bv == null) bv = new float[1]; float v = Mathf.Max(3, c.speed), s0 = D.c.s0 + D.c.dir * D.d, look = 5 + v * .42f; float want = 60; for (float a = 0; a < 70; a += 5) { float k = Mathf.Abs(Mathf.DeltaAngle(D.road.Yaw(s0 + D.c.dir * a - 5), D.road.Yaw(s0 + D.c.dir * a + 5))) * Mathf.Deg2Rad / 10; float vc = Mathf.Sqrt(BotGrip * 9.81f / Mathf.Max(.003f, k)); want = Mathf.Min(want, Mathf.Sqrt(vc * vc + 2 * 4.2f * Mathf.Max(0, a - 4))); } var tg = D.road.Beside(s0 + D.c.dir * look, 1.1f * D.c.dir); var l = c.transform.InverseTransformPoint(tg); float an = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg; p.TestInput(v < want ? Mathf.Clamp01((want - v) * .6f + .15f) : 0, v > want + .3f ? Mathf.Clamp01((v - want) * .35f) : 0, Mathf.Clamp(an / 17, -1, 1), false);
    }
    public static float BotGrip = .62f;

    // ---------- screen
    static readonly Color Bg = new Color(.07f, .03f, .11f, .8f);
    public static void Gui()
    {
        if (D == null && Time.time > msgT || Game.I.panel != null || Event.current.type != EventType.Repaint) return; UI.Begin(); if (D != null && D.phase >= 2 && D.phase < 5) { var r = new Rect(660, 24, 600, 92); UI.Chip(r, Bg, 14); var f = RoadLife.Face(D.who.id, D.who.model, D.gap > .4f ? "surprised" : "happy"); if (f) UI.Img(new Rect(r.x + 8, r.y + 6, 80, 80), f, null, ScaleMode.ScaleToFit); var h = Cast.Chibi("hana", D.gap > 0 ? "happy" : "think"); if (h) UI.Img(new Rect(r.xMax - 88, r.y + 6, 80, 80), h, null, ScaleMode.ScaleToFit); UI.T(new Rect(r.x + 96, r.y + 6, 200, 28), D.who.name, UI.Bold, 18, null, Kit.Hex("ffb0d8")); string gp = D.phase == 2 ? "" : (D.gap >= 0 ? "+" : "-") + Mathf.Abs(D.gap).ToString("0.0") + " s"; UI.T(new Rect(r.x + 200, r.y + 2, 200, 40), gp, UI.H2, 30, TextAnchor.MiddleCenter, D.gap >= 0 ? UI.Green : Kit.Hex("ff8a8a")); UI.T(new Rect(r.xMax - 296, r.y + 6, 200, 28), T(D.phase == 4 && D.tFin > 0 ? D.tFin : D.phase == 2 ? 0 : D.t), UI.Bold, 18, TextAnchor.UpperRight, Color.white); var b = new Rect(r.x + 100, r.y + 56, r.width - 200, 8); UI.Rect(b, new Color(1, 1, 1, .2f)); float a = Mathf.Clamp01(D.r.d / D.c.Len), q = Mathf.Clamp01(D.d / D.c.Len); UI.Chip(new Rect(b.x + a * b.width - 8, b.y - 4, 16, 16), Kit.Hex("ff7fb5"), 8); UI.Chip(new Rect(b.x + q * b.width - 8, b.y - 4, 16, 16), UI.Yellow, 8); UI.T(new Rect(b.x, b.y + 11, b.width, 22), Mathf.Max(0, D.c.Len - D.d).ToString("F0") + " m até a chegada", UI.Small, 15, TextAnchor.MiddleCenter, new Color(1, 1, 1, .8f)); }
        if (Time.time < msgT && msg != null) { float w = Mathf.Max(UI.Width(msg, UI.H1) * 1.3f + 110, string.IsNullOrEmpty(sub) ? 0 : UI.Width(sub, UI.Label) + 90); var r = new Rect(960 - w / 2, 170, w, string.IsNullOrEmpty(sub) ? 96 : 138); UI.Chip(r, Bg, 14); UI.T(new Rect(r.x, r.y + 6, w, 82), msg, UI.H1, 58, TextAnchor.MiddleCenter, UI.Yellow); if (!string.IsNullOrEmpty(sub)) UI.T(new Rect(r.x, r.y + 86, w, 40), sub, UI.Label, 24, TextAnchor.MiddleCenter, Color.white); }
    }

    // ---------- the group chat on the PC
    static Vector2 sc; static void P(Rect r, string t, int z = 18, string c = null, TextAnchor a = TextAnchor.UpperLeft, bool b = false) { ComputerPanel.T(r, t, z, c == null ? (Color?)null : Kit.Hex(c), a, b); }
    public static void Page(Rect q)
    {
        s.seen = s.chat.Count; P(new Rect(q.x, q.y, 600, 40), "Corujas da Serra", 28, null, TextAnchor.UpperLeft, true); P(new Rect(q.x, q.y + 40, q.width, 30), "Mirante da Capivara, das 21h às 3h. Uma escada de oito duelos. Fama: " + s.fame.ToString("F0") + "%" + (s.crown ? "   •   Você é a Rainha da Serra." : ""), 18, "5e5b50"); float y = q.y + 80, rw = 560; var v = new Rect(q.x, y, rw + 20, q.yMax - y); sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, rw, Ladder.Count * 84)); int rank = Rank;
        for (int i = 0; i < Ladder.Count; i++) { var w = Ladder[i]; var r = new Rect(0, i * 84, rw - 6, 78); bool open = i <= rank, b = Beaten(w.id); UI.Rect(r, Kit.Hex(b ? "e2f6e4" : open ? "fff0c8" : "ececec")); if (open) { var f = RoadLife.Face(w.id, w.model, b ? "happy" : "thumbs"); if (f) UI.Img(new Rect(r.x + 4, r.y + 3, 72, 72), f, null, ScaleMode.ScaleToFit); } else UI.Icon(new Rect(r.x + 14, r.y + 14, 50, 50), "lock", Kit.Hex("9a9a9a"), 36); P(new Rect(r.x + 86, r.y + 8, 330, 28), (i + 1) + ".  " + (open ? w.name : "???"), 20, null, TextAnchor.UpperLeft, true); P(new Rect(r.x + 86, r.y + 36, 340, 40), open ? PartDB.Car(w.car).name + (w.limit > 0 ? ", até " + w.limit.ToString("F0") + " cv" : ", potência livre") : "ganhe da anterior para conhecer", 17, "5e5b50"); if (open) { var rc = R(w.id); P(new Rect(r.xMax - 190, r.y + 8, 180, 60), (rc.wins > 0 || rc.losses > 0 ? rc.wins + " V   " + rc.losses + " D\n" : "aposta\n" + Game.Brl(w.stake)) + (rc.best > 0 ? T(rc.best) : ""), 17, "3f5f9f", TextAnchor.UpperRight); } } GUI.EndScrollView();
        float x = q.x + rw + 40, cw = q.width - rw - 40; UI.Rect(new Rect(x - 14, y, cw + 14, q.yMax - y), Kit.Hex("eef8ef")); P(new Rect(x, y + 8, cw, 28), "Grupo da turma", 19, "1f6a35", TextAnchor.UpperLeft, true); float cy = y + 44; if (s.chat.Count == 0) P(new Rect(x, cy + 20, cw, 90), "Silêncio por enquanto. Quando a noite cair, alguém chama.", 18, "5e5b50"); foreach (var l in s.chat.AsEnumerable().Reverse().Take(4)) { var k = l.Split('|'); var w = Ladder.Find(z => z.id == k[0]); if (w == null) continue; float h = ComputerPanel.H(k[1], 17, cw - 96) + 40; if (cy + h > q.yMax) break; var f = RoadLife.Face(w.id, w.model, "happy"); if (f) UI.Img(new Rect(x, cy, 64, 64), f, null, ScaleMode.ScaleToFit); UI.Chip(new Rect(x + 70, cy, cw - 78, h), Kit.Hex("ffe3ef"), 10); P(new Rect(x + 82, cy + 5, cw - 96, 24), w.name + "  •  dia " + k[2], 15, "a03a68", TextAnchor.UpperLeft, true); P(new Rect(x + 82, cy + 27, cw - 96, h), k[1], 17); cy += Mathf.Max(h, 66) + 10; }
    }
    // ---------- tests
    public static void TestBeat(int n) { for (int i = 0; i < n; i++) R(Ladder[i].id).wins = 1; }
}
/// Contact with the rival's car: she wobbles, loses a little speed and moves over.
public class NightHit : MonoBehaviour { public Night.Runner r; float t; void OnCollisionEnter(Collision c) { var k = c.rigidbody ? c.rigidbody.GetComponent<Car>() : null; if (!k || Time.time < t) return; t = Time.time + .5f; float v = c.relativeVelocity.magnitude; r.v *= Mathf.Lerp(.97f, .8f, Mathf.Clamp01(v / 10)); var l = transform.InverseTransformPoint(k.transform.position); r.push = -Mathf.Sign(l.x) * Mathf.Clamp(v * .35f, .5f, 2.2f); r.wob = -Mathf.Sign(l.x) * Mathf.Clamp(v * 1.6f, 1, 12); Sfx.At("clunk", transform.position, .8f, .8f); } }
