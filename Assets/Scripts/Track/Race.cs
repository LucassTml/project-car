using System;
using System.Collections.Generic;
using UnityEngine;

/// One entry in the race office.
public class RaceEv { public string id, name, desc, need; public int kind /* 0 circuit 1 time trial 2 drag 3 drift */, laps, entry; public int[] prize; public string[] cars, cols, who; public float grip, vmax, acc; public float[] goal; }

/// Free practice with ghost, circuit races against rivals, time trials, drag races and drift. Works with whatever the player drives.
public class Race : MonoBehaviour
{
    public static Race I; public Near near; float begun; public static bool Bot;
    static string[] A(params string[] s) { return s; } static int[] P(params int[] v) { return v; }
    public static readonly string[] Cls = { "Popular", "Esportivo", "Importado" };
    public static readonly List<RaceEv> Events = new List<RaceEv> {
        new RaceEv { id = "copa_popular", name = "Copa Popular", desc = "Carro de rua, coração de campeão. Chegue ao pódio para abrir a próxima etapa.", laps = 2, entry = 50, prize = P(320, 180, 90), cars = A("fusca", "uno", "brasilia"), cols = A("e8c040", "3a9a5a", "c86a2a"), who = A("Seu Tião", "Yumi", "Duda"), grip = .52f, vmax = 27, acc = 2.6f },
        new RaceEv { id = "copa_quadrados", name = "Copa dos Quadrados", desc = "Gol, Uno e Chevette porta com porta.", need = "copa_popular", laps = 3, entry = 90, prize = P(560, 320, 160), cars = A("gol", "chevette", "uno", "gol"), cols = A("2456b0", "f0f0ec", "d8402e", "202026"), who = A("Rafa", "Bia", "Cris", "Nina"), grip = .60f, vmax = 31, acc = 3f },
        new RaceEv { id = "desafio_opala", name = "Desafio dos Seis Canecos", desc = "Os Opalas não fazem curva, mas chegam nela primeiro.", need = "copa_quadrados", laps = 3, entry = 160, prize = P(980, 560, 280), cars = A("opala", "opala", "chevette", "opala"), cols = A("f0a818", "1a1a1e", "e8e2cf", "8a1a22"), who = A("Seu Tião", "Lara", "Rafa", "Cris"), grip = .68f, vmax = 36, acc = 3.7f },
        new RaceEv { id = "noite_jdm", name = "Noite JDM", desc = "Importados, neon e muita opinião.", need = "desafio_opala", laps = 3, entry = 300, prize = P(2100, 1200, 600), cars = A("miata", "m3", "miata", "supra"), cols = A("d11f2a", "3c4db0", "f4f4f0", "f07818"), who = A("Iris", "Kenji", "Nina", "Duda"), grip = .80f, vmax = 42, acc = 4.8f },
        new RaceEv { id = "duelo_kenji", name = "Duelo: Kenji", desc = "Um contra um. Ele já escreveu o discurso da vitória.", need = "noite_jdm", laps = 3, entry = 400, prize = P(2600, 0, 0), cars = A("m3"), cols = A("3c4db0"), who = A("Kenji"), grip = .87f, vmax = 46, acc = 5.4f },
        new RaceEv { id = "duelo_aya", name = "Duelo: Aya", desc = "O Supra branco. Ela só acena com a cabeça.", need = "duelo_kenji", laps = 4, entry = 600, prize = P(4200, 0, 0), cars = A("supra"), cols = A("f4f4f8"), who = A("Aya"), grip = .95f, vmax = 52, acc = 6.2f },
        new RaceEv { id = "gp_tanaka", name = "Grande Prêmio Vovô Tanaka", desc = "Cinco rivais, cinco voltas, um troféu que era do seu avô.", need = "duelo_aya", laps = 5, entry = 900, prize = P(9000, 4500, 2200), cars = A("supra", "m3", "supra", "miata", "m3"), cols = A("f4f4f8", "3c4db0", "8a2ae0", "d11f2a", "202026"), who = A("Aya", "Kenji", "Iris", "Nina", "Rafa"), grip = .97f, vmax = 54, acc = 6.4f },
        new RaceEv { id = "contra_relogio", name = "Contra o Relógio", desc = "Três voltas, vale a melhor. Medalhas por categoria do carro.", kind = 1, laps = 3, entry = 40, prize = P(400, 220, 110) },
        new RaceEv { id = "arrancada_1", name = "Arrancada: Domingueira", desc = "201 metros contra a Yumi de Uno. Troque a marcha na hora certa.", kind = 2, entry = 30, prize = P(150, 0, 0), cars = A("uno"), cols = A("f4f4f0"), who = A("Yumi"), goal = new[] { 14.0f } },
        new RaceEv { id = "arrancada_2", name = "Arrancada: Seis Canecos", desc = "O Opala da Lara acorda o bairro inteiro.", kind = 2, need = "arrancada_1", entry = 80, prize = P(420, 0, 0), cars = A("opala"), cols = A("1a1a1e"), who = A("Lara"), goal = new[] { 11.2f } },
        new RaceEv { id = "arrancada_3", name = "Arrancada: Turbo de Respeito", desc = "Kenji jura que é original de fábrica.", kind = 2, need = "arrancada_2", entry = 200, prize = P(1100, 0, 0), cars = A("m3"), cols = A("3c4db0"), who = A("Kenji"), goal = new[] { 9.7f } },
        new RaceEv { id = "arrancada_4", name = "Arrancada: Rainha dos 201", desc = "Aya, Supra, silêncio. Depois, barulho.", kind = 2, need = "arrancada_3", entry = 400, prize = P(2600, 0, 0), cars = A("supra"), cols = A("f4f4f8"), who = A("Aya"), goal = new[] { 8.6f } },
        new RaceEv { id = "drift", name = "Praça do Drift", desc = "60 segundos de fumaça. Ângulo, velocidade e nada de rodar.", kind = 3, entry = 40, prize = P(500, 260, 120), goal = new[] { 9000f, 4000, 1200 } } };
    // gold / silver / bronze lap times per class
    public static readonly float[][] Medal = { new[] { 71f, 77, 86 }, new[] { 62f, 67, 75 }, new[] { 55f, 60, 68 } };

    [Serializable] class Rec { public string id; public int pos; public float val; } [Serializable] class Gh { public int cls; public string car; public float time; public List<float> d = new List<float>(); } [Serializable] class Data { public List<Rec> rec = new List<Rec>(); public float[] best = new float[3]; public List<Gh> ghost = new List<Gh>(); } Data data = new Data();
    class Riv { public Shells.Shell sh; public Rigidbody rb; public AudioSource snd; public string who; public BoxCollider box; public float s, v, off, pace, react, dist, fin, bump, stuck; public float[] prof; }
    readonly List<Riv> riv = new List<Riv>(); RaceEv ev; int phase; float t, lapT, bestRun, wrong, offT, msgT, goT, stallT, react, et, x0, trap; Car car; int idx = -1, lap, place, medal, treeN; float dist, lastS; bool valid, foul, moved; string msg, sub; readonly List<float> rec = new List<float>(); float recT; Shells.Shell ghost; Gh gplay; float ghostT; float driftS, driftC, driftM, driftHold; readonly List<string> table = new List<string>(); Rigidbody held; Texture2D map; bool lapOn; int freeCls;
    void Awake() { I = this; SaveGame.Register("race", () => JsonUtility.ToJson(data), j => { data = string.IsNullOrEmpty(j) ? new Data() : JsonUtility.FromJson<Data>(j) ?? new Data(); if (data.best == null || data.best.Length != 3) data.best = new float[3]; ShowBoard(); }); }
    public static int Class(Car c) { return c.def.price < 20000 ? 0 : c.def.price < 100000 ? 1 : 2; }
    public static string Time_(float v) { if (v <= 0) return "--:--.---"; int m = (int)(v / 60); return m + ":" + (v - m * 60).ToString("00.000", System.Globalization.CultureInfo.InvariantCulture); }
    public int Best(string id) { var r = data.rec.Find(x => x.id == id); return r == null ? 0 : r.pos; } public float BestVal(string id) { var r = data.rec.Find(x => x.id == id); return r == null ? 0 : r.val; } public float BestLap(int cls) { return data.best[cls]; }
    public bool Open_(RaceEv e) { return e.need == null || Best(e.need) > 0 && Best(e.need) <= 3 && (Events.Find(q => q.id == e.need).cars.Length > 1 || Best(e.need) == 1); } public bool Busy { get { return phase > 0; } }
    void Store(string id, int pos, float val, bool lowVal = false) { var r = data.rec.Find(x => x.id == id); if (r == null) { data.rec.Add(new Rec { id = id, pos = pos, val = val }); return; } if (pos > 0 && (r.pos == 0 || pos < r.pos)) r.pos = pos; if (lowVal ? r.val == 0 || val < r.val : val > r.val) r.val = val; }
    void ShowBoard() { float b = 0; foreach (float x in data.best) if (x > 0 && (b == 0 || x < b)) b = x; if (Track.Board) Track.Board.text = "RECORDE DA PISTA  " + Time_(b); }
    /// The car to race with: the one being driven, else the nearest finished car of the player around the track.
    public Car Mine() { var p = Game.I.player; if (p.Driving) return p.car; Car b = null; float bd = 190; foreach (var c in Car.All) if (c && c.owned && c.motor && !c.lifted && c.AllWheels) { float q = Vector3.Distance(c.transform.position, Track.Office); if (q < bd) { bd = q; b = c; } } return b; }

    // ---------- starting ----------
    public void StartEvent(RaceEv e)
    {
        var c = Mine(); if (!c) { Game.I.Say("Traga um carro seu, com motor e rodas, até o autódromo.", UI.Yellow); return; } if (Game.I.player.held) { Game.I.Say("Largue o que está segurando primeiro [G]."); return; } if (!Game.I.Pay(e.entry, "Inscrição: " + e.name)) return; Stop(); Game.I.fade = 1; ev = e; car = c; var p = Game.I.player; if (!p.Driving) p.Enter(c); if (!p.Driving) { Game.I.Earn(e.entry, "Inscrição devolvida"); ev = null; return; }
        int n = e.kind == 0 ? e.cars.Length : 0; if (e.kind == 2) { c.Place(new Vector3(262 - c.def.len / 2 - .1f, .08f, -22.6f), 90); Rival(e, 0); riv[0].sh.go.transform.SetPositionAndRotation(new Vector3(262 - riv[0].sh.len / 2 - .1f, 0, -17.4f), Quaternion.Euler(0, 90, 0)); } else if (e.kind == 3) c.Place(new Vector3(217, .08f, 104), 0); else { float s = -(8 + n * 8); Vector3 d, q = TrackMap.At(s, n % 2 == 0 ? 2.4f : -2.4f, out d); q.y = .08f; c.Place(q, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); for (int i = 0; i < n; i++) Rival(e, i); dist = s; }
        begun = Time.time; phase = 1; t = 0; lap = 0; lapT = 0; bestRun = 0; valid = true; idx = e.kind < 2 ? TrackMap.Nearest(c.transform.position, -1) : -1; rec.Clear(); wrong = offT = 0; driftS = driftC = 0; driftM = 1; foul = moved = false; react = et = trap = 0; goT = 0; treeN = -1; place = 0; medal = 0; table.Clear(); Hold(c, true); Say(e.name, e.kind == 0 ? e.laps + " voltas  •  " + (n + 1) + " carros" : e.desc, 5); LightsOff();
    }
    void Hold(Car c, bool on) { if (!c) return; if (on && ev.kind != 2) { c.rb.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationY; held = c.rb; } else if (held) { held.constraints = RigidbodyConstraints.None; held = null; } }
    void Rival(RaceEv e, int i)
    {
        var r = new Riv { who = e.who[i], pace = 1 - i * .012f + UnityEngine.Random.Range(-.008f, .008f), react = UnityEngine.Random.Range(.12f, .5f) }; r.sh = Shells.Make(e.cars[i], Kit.Hex(e.cols[i]), transform, Vector3.zero, 0); var g = r.sh.go; var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0, .62f, 0); b.size = new Vector3(r.sh.wid - .05f, 1, r.sh.len - .05f); r.box = b; r.rb = g.AddComponent<Rigidbody>(); r.rb.isKinematic = true; r.rb.interpolation = RigidbodyInterpolation.Interpolate; r.snd = Sfx.Loop("idle", g.transform, Vector3.up, .35f, 45);
        if (e.kind == 0) { r.s = r.dist = -(8 + i * 8); r.off = i % 2 == 0 ? 2.4f : -2.4f; r.prof = TrackMap.Profile(e.grip, e.vmax, e.acc, 6.5f + e.grip * 3); Put(r, true); } riv.Add(r);
    }
    public void Stop() { Hold(car, false); foreach (var r in riv) if (r.sh.go) Destroy(r.sh.go); riv.Clear(); phase = 0; ev = null; lapOn = false; idx = -1; if (car && car.driver && Bot) car.driver.TestInput(0, 0, 0, false); LightsOff(); KillGhost(); }
    void LightsOff() { for (int i = 0; i < 5; i++) Track.Lamp(Track.Lights[i], "ff2020", false); for (int i = 0; i < 7; i++) Track.Lamp(Track.Tree[i], "ffffff", false); }
    void Say(string a, string b, float s) { msg = a; sub = b; msgT = Time.time + s; }

    // ---------- rivals ----------
    void Put(Riv r, bool snap) { Vector3 d, q = TrackMap.At(r.s, r.off, out d); Vector3 dd, f = TrackMap.At(r.s + 1.6f, Mathf.Lerp(r.off, TrackMap.LineAt(r.s + 1.6f), .1f), out dd), b = TrackMap.At(r.s - 1.6f, r.off, out dd); var rot = Quaternion.LookRotation(f - b) * Quaternion.Euler(0, 0, Mathf.Clamp(-TrackMap.k[TrackMap.W((int)(r.s / TrackMap.ds))] * r.v * r.v * .16f, -3, 3)); q.y = .02f; if (snap) { r.sh.go.transform.SetPositionAndRotation(q, rot); r.rb.position = q; r.rb.rotation = rot; } else { r.rb.MovePosition(q); r.rb.MoveRotation(rot); } }
    void Tick(Riv r, float dt)
    {
        int i = TrackMap.W((int)(r.s / TrackMap.ds)); float gap = dist - r.dist, rub = r.fin > 0 ? .6f : Mathf.Clamp(gap / 160, -.07f, .06f), want = r.prof[i] * r.pace * (1 + rub), tgt = TrackMap.line[TrackMap.W(i + 3)]; r.bump -= dt;
        System.Action<float, float, float> Avoid = (od, oo, ov) => { float a = od - r.dist; if (a > -3.5f && a < 5 + r.v * .75f && Mathf.Abs(oo - r.off) < 2.5f) { float side = oo > 0 ? oo - 2.7f : oo + 2.7f; if (a < 4.6f) side = r.off + (r.off > oo ? 1.6f : -1.6f); tgt = side; if (a > 0 && a < 4.5f + Mathf.Max(0, r.v - ov) * .55f && Mathf.Abs(oo - r.off) < 1.8f) want = Mathf.Min(want, ov * .97f); } }; if (r.bump > 0) r.box.isTrigger = true; else if (r.box.isTrigger && (!car || (car.transform.position - r.sh.go.transform.position).magnitude > 5.2f)) r.box.isTrigger = false; if (r.bump <= 0) foreach (var o in riv) if (o != r) Avoid(o.dist, o.off, o.v); if (r.bump <= 0 && car && idx >= 0) Avoid(dist, TrackMap.Off(car.transform.position, idx), Mathf.Max(0, car.speed));
        r.off = Mathf.MoveTowards(r.off, Mathf.Clamp(tgt, -TrackMap.HW + 1.2f, TrackMap.HW - 1.2f), dt * Mathf.Min(3.2f, .4f + r.v * .16f)); r.v = Mathf.MoveTowards(r.v, want, dt * (want < r.v ? 11 : ev.acc * Mathf.Clamp(1.25f - r.v / ev.vmax, .25f, 1.1f))); r.stuck = r.v < 3 && r.fin == 0 ? r.stuck + dt : 0; if (r.stuck > 1.6f) { r.stuck = 0; r.bump = 3.5f; } r.s += r.v * dt; r.dist += r.v * dt; Put(r, false);
    }

    // ---------- loop ----------
    void FixedUpdate()
    {
        if (!near || !near.Is) { if (phase > 0 && Time.time - begun > 3) Stop(); if (phase == 0) return; } var p = Game.I.player; float dt = Time.fixedDeltaTime; if (dt <= 0) return; if (!p.Driving) { if (phase > 0 && phase < 4) { Game.I.Say("Você abandonou a prova."); Stop(); } else if (phase == 0) { lapOn = false; idx = -1; if (ghost != null) KillGhost(); } if (phase != 4) return; }
        if (phase == 0) car = p.car; if (!car) { if (phase > 0) Stop(); return; } var pos = car.transform.position; int o = idx; if (Bot) Drive(p, dt);
        if (ev == null || ev.kind < 2) { if (idx < 0) { idx = TrackMap.Nearest(pos, -1); if ((TrackMap.p[idx] - pos).magnitude > 16) { idx = -1; if (phase == 0) { lapOn = false; return; } } } else idx = TrackMap.Nearest(pos, idx); }
        if (idx >= 0) Surface(pos, dt); if (phase == 0) { if (idx >= 0 && o >= 0) Lap(o, dt); return; } Phase(p, pos, o, dt);
    }
    /// Grass and gravel slow the car down.
    void Surface(Vector3 pos, float dt)
    {
        float off = Mathf.Abs(TrackMap.Off(pos, idx)); bool pit = pos.z < -24 && pos.x > 236 && pos.x < 508; if (off > TrackMap.HW + 1.2f && !pit) { offT += dt; var v = car.rb.linearVelocity; float drag = off > TrackMap.HW + 1.5f ? .30f : .12f; car.rb.AddForce(-v * drag, ForceMode.Acceleration); car.rb.AddForce(car.transform.right * Mathf.PerlinNoise(Time.time * 7, 3) * v.magnitude * .05f - car.transform.right * v.magnitude * .025f, ForceMode.Acceleration); if (v.magnitude > 6 && car.driver) car.driver.Shake(.05f); if (off > TrackMap.HW + 3) valid = false; if (dustT < Time.time && v.magnitude > 5) { dustT = Time.time + .07f; Dust(pos - car.transform.forward * 1.4f); } } else offT = 0;
        if (off > 24 || Mathf.Abs(TrackMap.W(idx) - TrackMap.Nearest(pos, -1)) > 40 && off > 14) { wrong += dt; if (wrong > 4 && phase == 3) Tow(); } else wrong = 0;
    }
    float dustT; ParticleSystem dust; void Dust(Vector3 q) { if (!dust) dust = Fx.PS(transform, q, false, new Color(.72f, .6f, .42f, .4f), .5f, 3, 1.2f, 1.2f, -.02f, 0, 40); dust.transform.position = q + Vector3.up * .15f; dust.Emit(2); }
    void Tow() { wrong = 0; var q = TrackMap.p[idx]; q.y = .1f; car.rb.linearVelocity = Vector3.zero; car.Place(q, Mathf.Atan2(TrackMap.d[idx].x, TrackMap.d[idx].z) * Mathf.Rad2Deg); Game.I.fade = .7f; Say("Resgate!", "O guincho te devolveu à pista", 2.5f); }
    bool Crossed(int o, int n) { return o > TrackMap.n * 3 / 4 && n < TrackMap.n / 4; }
    void Lap(int o, float dt)
    {
        int cl = Class(car); if (lapOn) { lapT += dt; Record(dt); if (idx > TrackMap.n / 2) half = true; } if (Crossed(o, idx) && Mathf.Abs(TrackMap.Off(car.transform.position, idx)) < TrackMap.HW + 2) { if (lapOn && half) Done(cl); lapOn = true; half = false; lapT = 0; valid = true; rec.Clear(); recT = 0; Ghost(cl); } if (Crossed(idx, o)) { lapOn = false; KillGhost(); }
    }
    bool half; void Done(int cl)
    {
        if (!valid) { Say("Volta anulada", Time_(lapT) + "  •  saiu demais da pista", 4); return; } bool b = data.best[cl] == 0 || lapT < data.best[cl]; string s = data.best[cl] > 0 ? (lapT < data.best[cl] ? "-" : "+") + Mathf.Abs(lapT - data.best[cl]).ToString("0.000") : "primeira volta"; Say(b ? "MELHOR VOLTA  " + Time_(lapT) : "Volta  " + Time_(lapT), s + "  •  " + Cls[cl], 4.5f);
        if (b) { data.best[cl] = lapT; ShowBoard(); Sfx.Play("win"); StoryBus.Fire("race_best:tanaka", lapT); StoryBus.Fire("race_best:tanaka_" + cl, lapT); data.ghost.RemoveAll(g => g.cls == cl); data.ghost.Add(new Gh { cls = cl, car = car.def.id, time = lapT, d = new List<float>(rec) }); } else Sfx.Play("coin");
    }
    void Record(float dt) { recT -= dt; if (recT > 0) return; recT += .2f; var q = car.transform.position; rec.Add(Mathf.Round(q.x * 100) / 100); rec.Add(Mathf.Round(q.z * 100) / 100); rec.Add(Mathf.Round(car.transform.eulerAngles.y)); }
    void KillGhost() { if (ghost != null && ghost.go) Destroy(ghost.go); ghost = null; gplay = null; }
    static Material ghM; void Ghost(int cl) { KillGhost(); gplay = data.ghost.Find(g => g.cls == cl); if (gplay == null || gplay.d.Count < 12) return; ghost = Shells.Make(gplay.car, Kit.Hex("a0e0ff"), transform, Vector3.down * 50, 0); if (!ghM) ghM = new Material(Kit.Sh("Glass")) { color = new Color(.5f, .85f, 1, .22f) }; foreach (var r in ghost.go.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = ghM; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } }
    void Phase(Player p, Vector3 pos, int o, float dt)
    {
        t += dt; if (idx >= 0 && o >= 0) { float ds = (idx - o) * TrackMap.ds; if (ds > TrackMap.L / 2) ds -= TrackMap.L; if (ds < -TrackMap.L / 2) ds += TrackMap.L; if (Mathf.Abs(ds) < 32) dist += ds; }
        if (phase == 1) { bool on = car.motor && car.motor.running; if (!on && t > 1 && Mathf.Repeat(t, 6) < dt) Say("Ligue o motor!", "[I] ignição e segure [K]", 4); if (on && t > 1.5f) { phase = 2; t = 0; } return; }
        if (phase == 2)
        {
            if (ev.kind == 2) { Stage(pos); return; } int k = (int)(t / .8f); for (int i = 0; i < 5; i++) Track.Lamp(Track.Lights[i], "ff2020", i < k); if (k != treeN && k < 6) { treeN = k; if (k > 0) Sfx.Play("tick"); } if (t > 4 + goT) { if (goT == 0) goT = UnityEngine.Random.Range(.5f, 1.5f); else Go(); } return;
        }
        foreach (var r in riv) if (ev.kind == 0) { if (t > r.react) Tick(r, dt); if (r.fin == 0 && r.dist >= ev.laps * TrackMap.L) r.fin = t; } else Launch(r); if (phase == 4) return;
        if (ev.kind == 3) { Drift(dt); return; } if (ev.kind == 2) { Strip(pos); return; }
        lapT += dt; int nl = Mathf.FloorToInt(dist / TrackMap.L + .0001f); if (nl > lap || nl == 0 && lap == 0 && dist > 0 && lapT == t && false) { lap = nl; if (lapT > 20) { bool ok = valid; if (ok && (bestRun == 0 || lapT < bestRun)) bestRun = lapT; int cl = Class(car); if (ok && (data.best[cl] == 0 || lapT < data.best[cl])) { data.best[cl] = lapT; ShowBoard(); StoryBus.Fire("race_best:tanaka", lapT); StoryBus.Fire("race_best:tanaka_" + cl, lapT); } if (lap < ev.laps) { Say(lap == ev.laps - 1 ? "ÚLTIMA VOLTA!" : "Volta " + (lap + 1) + " de " + ev.laps, Time_(lapT) + (ok ? "" : "  •  anulada"), 3); Sfx.Play("coin"); } } lapT = 0; valid = true; if (lap >= ev.laps) Finish(); }
    }
    void Go() { Hold(car, false); for (int i = 0; i < 5; i++) Track.Lamp(Track.Lights[i], "ff2020", false); phase = 3; t = 0; lapT = 0; Say("VAI!", "", 1.4f); Sfx.Play("horn"); }
    public int Position { get { int q = 1; foreach (var r in riv) if (r.dist > dist || r.fin > 0) q++; return q; } }

    // ---------- drag strip ----------
    void Stage(Vector3 pos) { float nose = pos.x + car.def.len / 2; Track.Lamp(Track.Tree[0], "ffe9c0", true); Track.Lamp(Track.Tree[1], "ffe9c0", nose > 261); if (goT == 0) { goT = 1.2f + UnityEngine.Random.Range(.2f, 1.2f); x0 = nose; } int k = Mathf.FloorToInt((t - goT) / .5f); for (int i = 0; i < 3; i++) Track.Lamp(Track.Tree[2 + i], "ffb020", k == i); if (k != treeN && k >= 0) { treeN = k; if (k < 3) Sfx.Play("tick"); } if (nose > x0 + .45f && k < 3) { foul = true; Track.Lamp(Track.Tree[6], "ff3030", true); Sfx.Play("error"); phase = 3; t = 0; Say("QUEIMOU A LARGADA!", "Vermelho na árvore", 4); FinishDrag(); return; } if (k >= 3) { Track.Lamp(Track.Tree[5], "30ff60", true); phase = 3; t = 0; Say("VERDE!", "", 1); } }
    void Launch(Riv r) { if (ev.kind != 2) return; float q = Mathf.Max(0, t - r.react), T = ev.goal[0], tau = 3.4f, vm = 201 / (T - tau * (1 - Mathf.Exp(-T / tau))); float x = vm * (q - tau * (1 - Mathf.Exp(-q / tau))); r.v = vm * (1 - Mathf.Exp(-q / tau)); if (x > 201) { if (r.fin == 0) { r.fin = t; r.bump = 0; } float e = q - T, vf = vm * (1 - Mathf.Exp(-T / tau)); float br = 8.5f, te = Mathf.Min(e, vf / br); x = 201 + vf * te - .5f * br * te * te; x = Mathf.Min(x, 238); r.v = Mathf.Max(0, vf - br * te); } r.rb.MovePosition(new Vector3(262 - r.sh.len / 2 - .1f + x, .02f, -17.4f)); }
    void Strip(Vector3 pos) { float x = pos.x + car.def.len / 2 - x0; if (!moved && x > .3f) { moved = true; react = t; } if (moved && et == 0 && pos.x + car.def.len / 2 >= 463) { et = t - react; trap = car.speed * 3.6f; FinishDrag(); } if (t > 40 && et == 0) { et = 99; FinishDrag(); } }
    void FinishDrag() { bool win = !foul && et < 90 && (riv[0].fin == 0 || t < riv[0].fin); place = win ? 1 : 2; if (!foul) Store(ev.id, win ? 1 : 2, et, true); End(win, foul ? "Paciência ganha corrida" : "Tempo " + et.ToString("0.000") + " s   •   reação " + react.ToString("0.000") + "   •   " + trap.ToString("0") + " km/h", win ? ev.prize[0] : 0); }

    // ---------- drift ----------
    void Drift(float dt)
    {
        var v = car.rb.linearVelocity; v.y = 0; float sp = v.magnitude, an = sp > 4 ? Vector3.Angle(car.transform.forward, v) : 0; if (an > 90 && car.speed < 0) an = 180 - an; bool on = an > 14 && an < 95 && sp > 5; if (on) { driftHold = .9f; driftC += an * sp * dt * .42f * driftM; driftM = Mathf.Min(5, driftM + dt * .45f); } else { driftHold -= dt; if (an >= 95 && sp > 5 && driftC > 0) { driftC = 0; driftM = 1; Say("RODOU!", "Pontos da manobra perdidos", 1.6f); Sfx.Play("lose"); } if (driftHold <= 0 && driftC > 0) { driftS += driftC; if (driftC > 400) Say("+" + driftC.ToString("0"), driftC > 2500 ? "INSANO!" : driftC > 1200 ? "Que lateral!" : "Boa!", 1.6f); driftC = 0; driftM = 1; Sfx.Play("coin"); } }
        if (t > 60) { driftS += driftC; driftC = 0; medal = driftS >= ev.goal[0] ? 1 : driftS >= ev.goal[1] ? 2 : driftS >= ev.goal[2] ? 3 : 0; place = medal == 0 ? 4 : medal; Store(ev.id, place, driftS); End(medal > 0, driftS.ToString("N0", new System.Globalization.CultureInfo("pt-BR")) + " pontos" + (medal > 0 ? "  •  medalha de " + Med(medal) : "  •  bronze a partir de " + ev.goal[2]), medal > 0 ? ev.prize[medal - 1] : 0); }
    }
    public static string Med(int m) { return m == 1 ? "ouro" : m == 2 ? "prata" : "bronze"; }

    void Finish()
    {
        if (ev.kind == 1) { var g = Medal[Class(car)]; medal = bestRun <= 0 ? 0 : bestRun <= g[0] ? 1 : bestRun <= g[1] ? 2 : bestRun <= g[2] ? 3 : 0; place = medal == 0 ? 4 : medal; Store(ev.id, place, bestRun, true); End(medal > 0, "Melhor volta " + Time_(bestRun) + (medal > 0 ? "  •  medalha de " + Med(medal) : "  •  bronze: " + Time_(g[2])), medal > 0 ? ev.prize[medal - 1] : 0); return; }
        place = 1; foreach (var r in riv) if (r.fin > 0 && r.fin < t) place++; Store(ev.id, place, bestRun, true); var l = new List<KeyValuePair<float, string>>(); l.Add(new KeyValuePair<float, string>(t, "Hana")); foreach (var r in riv) l.Add(new KeyValuePair<float, string>(r.fin > 0 ? r.fin : t + (ev.laps * TrackMap.L - r.dist) / 22, r.who)); l.Sort((a, b) => a.Key.CompareTo(b.Key)); for (int i = 0; i < l.Count; i++) table.Add((i + 1) + "º  " + l[i].Value + "|" + (i == 0 ? Time_(l[0].Key) : "+" + (l[i].Key - l[0].Key).ToString("0.0") + "s")); End(place <= 3 && (riv.Count > 1 || place == 1), "Melhor volta " + Time_(bestRun), place <= ev.prize.Length ? ev.prize[place - 1] : 0);
    }
    void End(bool good, string info, int prize)
    {
        phase = 4; t = Mathf.Max(t, .01f); if (prize > 0) Game.I.Earn(prize, ev.name); if (good && place == 1) Game.I.rep = Mathf.Min(100, Game.I.rep + 1); Sfx.Play(good ? "win" : "lose"); StoryBus.Fire("race_finish:" + ev.id, place); Say(ev.kind == 0 ? (place == 1 ? "VITÓRIA!" : place + "º LUGAR") : ev.kind == 2 ? (place == 1 ? "VITÓRIA!" : foul ? "DESCLASSIFICADA" : "DERROTA") : good ? "MEDALHA DE " + Med(medal).ToUpper() + "!" : "NÃO FOI DESSA VEZ", info + (prize > 0 ? "   •   " + Game.Brl(prize) : ""), 9); endAt = Time.time + 11;
    }
    float endAt; public string Info() { return " phase=" + phase + " lap=" + lap + " lapT=" + lapT.ToString("F1") + " best=" + bestRun.ToString("F1") + " dist=" + dist.ToString("F0") + " idx=" + idx + " v=" + (car ? (car.speed * 3.6f).ToString("F0") : "-") + " pos=" + Position + " et=" + et.ToString("F2") + " drift=" + driftS.ToString("F0") + (riv.Count > 0 ? " r0=" + riv[0].dist.ToString("F0") + "/" + riv[0].fin.ToString("F1") : ""); }

    // ---------- automatic driver for the self-test ----------
    float[] bp; void Drive(Player p, float dt)
    {
        if (car.motor && !car.motor.running) { car.ignitionOn = true; car.autoBox = p.auto = true; p.TestInput(0, 0, 0, true); return; } if (car.gear < 1) car.gear = 1; if (phase == 1 || phase == 2 || phase == 4) { p.TestInput(0, phase == 4 ? .6f : ev.kind == 2 ? .8f : 0, 0, false); return; } if (ev != null && ev.kind == 2) { p.TestInput(t > .2f ? 1 : 0, 0, Mathf.Clamp(Mathf.DeltaAngle(car.transform.eulerAngles.y, 90) * .04f + (car.transform.position.z + 22.6f) * .05f, -1, 1), false); return; }
        if (ev != null && ev.kind == 3) { p.TestInput(.9f, 0, 1, false, Mathf.Repeat(t, 3) < .4f); return; } if (idx < 0) return; if (bp == null) bp = TrackMap.Profile(.50f, 45, 4, 3.6f); float v = Mathf.Max(3, car.speed); var tg = TrackMap.Line(idx + 3 + (int)(v * .28f)); var l = car.transform.InverseTransformPoint(tg); float a = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, want = bp[TrackMap.W(idx + 2)]; p.TestInput(v < want ? Mathf.Clamp01((want - v) * .5f + .1f) : 0, v > want + .2f ? Mathf.Clamp01((v - want) * .5f) : 0, Mathf.Clamp(a / 20, -1, 1), false);
    }

    // ---------- picture ----------
    void Update()
    {
        foreach (var r in riv) if (r.sh.go) { for (int i = 0; i < 4; i++) if (r.sh.wheel[i]) r.sh.wheel[i].Rotate(r.v / r.sh.r * Mathf.Rad2Deg * Time.deltaTime, 0, 0, Space.Self); r.snd.pitch = .8f + Mathf.Repeat(r.v / 11, 1) * .7f + r.v * .02f; r.snd.volume = .25f + r.v * .008f; }
        if (ghost != null && gplay != null && lapOn) { float f = lapT / .2f; int i = Mathf.Min((int)f, gplay.d.Count / 3 - 2); if (i >= 0) { float u = Mathf.Clamp01(f - i); var a = new Vector3(gplay.d[i * 3], .02f, gplay.d[i * 3 + 1]); var b = new Vector3(gplay.d[i * 3 + 3], .02f, gplay.d[i * 3 + 4]); ghost.go.transform.position = Vector3.Lerp(a, b, u); ghost.go.transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(gplay.d[i * 3 + 2], gplay.d[i * 3 + 5], u), 0); } }
        if (phase == 4 && Time.time > endAt) Stop(); if (Game.I.Busy) return; if (phase > 0 && Input.GetKeyDown(KeyCode.O)) { Game.I.Say("Você saiu da prova."); Stop(); } if (PitCost > 0 && Input.GetKeyDown(KeyCode.U)) Pit();
    }
    bool InPit { get { if (!near || !near.Is || !Game.I.player.Driving || phase > 0) return false; var c = Game.I.player.car; var q = c.transform.position; return q.z < -36.5f && q.z > -43 && q.x > 298 && q.x < 368 && Mathf.Abs(c.speed) < 1; } }
    static readonly string[] pitF = { "wheel", "brakesF", "brakesR", "shocksF", "shocksR", "plugs", "airfilter" }; bool Fixable(Slot s) { return s.part && s.part.cond < .85f && Array.IndexOf(pitF, s.def.fam) >= 0; }
    float PitCost { get { if (!InPit) return 0; var c = Game.I.player.car; float v = (c.tankCap - c.fuel) * 5; foreach (var s in c.slots) if (Fixable(s)) v += s.part.def.price * (1 - s.part.cond) * .8f + 10; return Mathf.Ceil(v); } }
    void Pit() { float v = PitCost; if (!Game.I.Pay(v, "Box do autódromo")) return; var c = Game.I.player.car; c.AddFuel(c.fuelType, c.tankCap - c.fuel); foreach (var s in c.slots) if (Fixable(s)) { s.part.cond = .95f; s.torque = s.def.nm; } c.brakeFluid = 1; c.charge = Mathf.Max(c.charge, .9f); Sfx.Play("bolt"); Sfx.Play("splash"); Game.I.Say("Tanque cheio, freios, pneus e amortecedores revisados. Bora!", UI.Green); StoryBus.Fire("pit_service", v); }

    static readonly Color Bg = new Color(.09f, .04f, .13f, .78f);
    void OnGUI()
    {
        var g = Game.I; if (Event.current.type != EventType.Repaint || !g || g.title || g.paused || !near || !near.Is || g.panel != null) return; UI.Begin(); var p = g.player;
        if (Time.time < msgT && msg != null) { float w = Mathf.Max(Seat.TextW(msg, 56) + 100, sub == null ? 0 : Seat.TextW(sub, 27) + 90); Seat.Round(new Rect(960 - w / 2, 170, w, string.IsNullOrEmpty(sub) ? 92 : 134), Bg); UI.Text(new Rect(960 - w / 2, 176, w, 80), msg, Art.St(56), UI.Yellow); if (!string.IsNullOrEmpty(sub)) UI.Text(new Rect(960 - w / 2, 248, w, 44), sub, Art.St(27, false), UI.Cream); }
        if (phase == 4 && table.Count > 0) { Seat.Round(new Rect(700, 330, 520, 24 + table.Count * 44), Bg); for (int i = 0; i < table.Count; i++) { var q = table[i].Split('|'); bool me = q[0].EndsWith("Hana"); UI.Text(new Rect(730, 342 + i * 44, 300, 44), q[0], Art.St(28, me, TextAnchor.MiddleLeft), me ? UI.Yellow : UI.Cream); UI.Text(new Rect(960, 342 + i * 44, 230, 44), q[1], Art.St(26, me, TextAnchor.MiddleRight), me ? UI.Yellow : UI.Cream); } }
        if (!p.Driving) return; if (PitCost > 0) Seat.PillAt(new Rect(660, 700, 600, 56), "[U] Abastecer e revisar no box  •  " + Game.Brl(PitCost), 26, Bg, UI.Cream); if (idx < 0 && phase == 0) return; int cl = Class(car);
        if (phase == 0) { Pill(40, "Volta", lapOn ? Time_(lapT) : "cruze a linha", valid || !lapOn ? UI.Cream : Kit.Hex("ff8a8a")); Pill(100, "Recorde " + Cls[cl], Time_(data.best[cl]), UI.Yellow); if (ghost != null) Pill(160, "Fantasma", Time_(gplay.time), Kit.Hex("9fe8ff")); }
        else if (ev.kind == 0) { Pill(40, "Volta", Mathf.Clamp(lap + 1, 1, ev.laps) + " / " + ev.laps, UI.Cream); Pill(100, "Posição", (phase == 4 ? place : Position) + "º de " + (riv.Count + 1), UI.Yellow); Pill(160, "Tempo", Time_(lapT), valid ? UI.Cream : Kit.Hex("ff8a8a")); if (bestRun > 0) Pill(220, "Melhor", Time_(bestRun), UI.Green); }
        else if (ev.kind == 1) { Pill(40, "Volta", Mathf.Clamp(lap + 1, 1, ev.laps) + " / " + ev.laps, UI.Cream); Pill(100, "Tempo", Time_(lapT), valid ? UI.Cream : Kit.Hex("ff8a8a")); Pill(160, "Melhor", Time_(bestRun), UI.Green); Pill(220, "Ouro", Time_(Medal[cl][0]), UI.Yellow); }
        else if (ev.kind == 2) { Pill(40, "Tempo", phase == 3 ? t.ToString("0.00") : "0.00", UI.Cream); Pill(100, riv.Count > 0 ? riv[0].who : "", ev.goal[0].ToString("0.0") + " s", UI.Yellow); if (car.motor && phase == 3) { float q = car.motor.rpm / car.motor.spec.redline; bool go = q > .86f; Seat.Round(new Rect(760, 770, 400, 46), Bg); UI.Rect(new Rect(772, 782, 376 * Mathf.Clamp01(q), 22), q > .97f ? Kit.Hex("ff4a4a") : go ? UI.Green : UI.Cream); if (go && !car.autoBox) UI.Text(new Rect(760, 716, 400, 50), "TROQUE!  [R]", Art.St(38), UI.Green); } }
        else { Pill(40, "Tempo", Mathf.Max(0, 60 - (phase == 3 ? t : 0)).ToString("0.0") + " s", UI.Cream); Pill(100, "Pontos", driftS.ToString("N0"), UI.Yellow); if (driftC > 0) { Seat.PillAt(new Rect(780, 330, 360, 64), driftC.ToString("0") + "   x" + driftM.ToString("0.0"), 36, new Color(.85f, .3f, .1f, .85f), Color.white); } }
        if (phase == 2 && ev.kind != 2) for (int i = 0; i < 5; i++) Seat.PillAt(new Rect(790 + i * 70, 340, 60, 60), "", 10, t / .8f >= i + 1 ? Kit.Hex("ff2a2a") : new Color(.2f, .05f, .08f, .8f), Color.white); if (phase > 0) UI.Text(new Rect(48, 532, 326, 30), "[O] Desistir", Art.St(19, false, TextAnchor.MiddleLeft), new Color(1, 1, 1, .6f)); if (wrong > .6f) Seat.PillAt(new Rect(720, 420, 480, 60), "VOLTE PARA A PISTA!", 32, Kit.Hex("c02030"), Color.white); if (ev == null || ev.kind < 2) Map();
    }
    void Pill(float y, string a, string b, Color c) { y += 250; Seat.Round(new Rect(30, y, 330, 52), Bg); UI.Text(new Rect(48, y, 180, 52), a, Art.St(22, false, TextAnchor.MiddleLeft), new Color(1, .88f, .95f, .85f)); UI.Text(new Rect(144, y, 200, 52), b, Art.St(28, true, TextAnchor.MiddleRight), c); }
    const int MW = 260, MH = 200; Vector2 M(Vector3 q) { return new Vector2(40 + (q.x - 222) / 312 * (MW - 20) + 10, 800 + (1 - (q.z + 32) / 224) * (MH - 20) + 10); }
    void Map()
    {
        if (!map) { map = new Texture2D(MW, MH, TextureFormat.RGBA32, false); var px = new Color32[MW * MH]; for (int i = 0; i < TrackMap.n; i++) { var q = M(TrackMap.p[i]); int cx = (int)(q.x - 40), cy = MH - 1 - (int)(q.y - 800); for (int x = -3; x <= 3; x++) for (int y = -3; y <= 3; y++) if (x * x + y * y < 10 && cx + x >= 0 && cx + x < MW && cy + y >= 0 && cy + y < MH) px[(cy + y) * MW + cx + x] = i < 3 ? new Color32(255, 90, 160, 255) : new Color32(255, 245, 250, 220); } map.SetPixels32(px); map.Apply(); }
        GUI.DrawTexture(new Rect(40, 800, MW, MH), map); foreach (var r in riv) Dot(r.sh.go.transform.position, 12, Kit.Hex("ffb03a")); if (ghost != null) Dot(ghost.go.transform.position, 10, Kit.Hex("8fe8ff")); Dot(car.transform.position, 15, UI.Pink);
    }
    void Dot(Vector3 q, float s, Color c) { var m = M(q); Seat.PillAt(new Rect(m.x - s / 2, m.y - s / 2, s, s), "", 10, c, c); }
}

/// The race office.
public class RacePanel : IPanel
{
    int tab; static readonly string[] tabs = { "Copa", "Contra o relógio", "Arrancada", "Drift" }; Vector2 sc; public void OnClose() { }
    public void Draw()
    {
        var R = Race.I; UI.Rect(new Rect(-800, 0, 3520, 1080), new Color(.04f, .01f, .09f, .6f)); UI.Panel(new Rect(220, 60, 1480, 960)); UI.Shadow(new Rect(260, 80, 900, 60), "Secretaria de Prova", Art.St(42, true, TextAnchor.MiddleLeft), UI.Pink); if (UI.Button(new Rect(1620, 84, 52, 52), "X")) { Game.I.Close(); return; } var c = R.Mine(); UI.Text(new Rect(860, 84, 740, 52), c ? "Seu carro: " + c.def.name + "  •  " + Race.Cls[Race.Class(c)] : "Nenhum carro seu por aqui", Art.St(24, false, TextAnchor.MiddleRight), c ? UI.Cream : Kit.Hex("ff9aa8")); for (int i = 0; i < 4; i++) if (UI.Button(new Rect(260 + i * 270, 152, 256, 54), tabs[i], tab == i)) tab = i; int y = 0;
        var l = Race.Events.FindAll(e => e.kind == tab); foreach (var e in l)
        {
            float h = l.Count > 4 ? 99 : 176; var r = new Rect(260, 220 + y * (h + 6), 1400, h); y++; bool open = R.Open_(e); int b = R.Best(e.id); Seat.Round(r, open ? new Color(.2f, .11f, .29f, .95f) : new Color(.12f, .08f, .17f, .95f)); UI.Text(new Rect(r.x + 24, r.y + 8, 700, 42), open ? e.name : e.name + "  (bloqueada)", Art.St(29, true, TextAnchor.MiddleLeft), open ? UI.Pink : new Color(.7f, .6f, .75f)); UI.Text(new Rect(r.x + 24, r.y + 48, 850, h - 56), open ? e.desc : "Suba ao pódio em \"" + Race.Events.Find(q => q.id == e.need).name + "\" para liberar" + (Race.Events.Find(q => q.id == e.need).cars.Length == 1 ? " (só vale vencer)" : "") + ".", Art.St(21, false, TextAnchor.UpperLeft), UI.Cream);
            string best = b == 0 ? "nunca correu" : e.kind == 0 ? "melhor: " + b + "º" : e.kind == 1 ? Race.Time_(R.BestVal(e.id)) + (b < 4 ? " (" + Race.Med(b) + ")" : "") : e.kind == 2 ? R.BestVal(e.id).ToString("0.00") + " s" + (b == 1 ? " (venceu)" : "") : R.BestVal(e.id).ToString("0") + " pts" + (b < 4 ? " (" + Race.Med(b) + ")" : ""); UI.Text(new Rect(r.x + 860, r.y + 8, 270, 44), "Prêmio " + Game.Brl(e.prize[0]), Art.St(23, true, TextAnchor.MiddleRight), UI.Yellow); UI.Text(new Rect(r.x + 860, r.y + 50, 270, 40), best, Art.St(20, false, TextAnchor.MiddleRight), b > 0 && b < 4 ? UI.Green : UI.Cream); if (UI.Button(new Rect(r.xMax - 240, r.y + h / 2 - 32, 216, 64), "Correr  R$ " + e.entry, true, open && c)) { Game.I.Close(); R.StartEvent(e); return; }
        }
        if (tab == 1 && c) { var g = Race.Medal[Race.Class(c)]; UI.Text(new Rect(260, 420, 1400, 50), Race.Cls[Race.Class(c)] + ":   ouro " + Race.Time_(g[0]) + "   •   prata " + Race.Time_(g[1]) + "   •   bronze " + Race.Time_(g[2]), Art.St(27), UI.Yellow); for (int i = 0; i < 3; i++) UI.Text(new Rect(260, 490 + i * 46, 1400, 44), "Recorde " + Race.Cls[i] + ":  " + Race.Time_(R.BestLap(i)), Art.St(25, false), UI.Cream); }
        UI.Text(new Rect(260, 966, 1400, 40), "Treino livre é de graça: entre na pista pelos boxes. Seu melhor tempo vira um fantasma para você perseguir.", Art.St(20, false), new Color(1, 1, 1, .65f));
    }
}
