using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Car
{
    /// Set while this vehicle is tied down on the rollers: the rig decides throttle and load, everything else is the engine that also drives on the road.
    [NonSerialized] public DynoRig dyno; public float DynoTq, DynoSlip;
    /// Same clutch, gearbox and engine as FixedUpdate, with the rollers in place of the road.
    void DynoStep(float dt)
    {
        throttle = dyno.throttle; steer = Mathf.MoveTowards(steer, 0, dt); hand01 = Mathf.MoveTowards(hand01, 0, dt * 6); speed = dyno.wheelRpm * Mathf.PI / 30 * WheelR; float gr = gear <= 0 ? 0 : def.Ratios[Mathf.Min(gear, def.Ratios.Length) - 1] * def.gr, tq = 0; DynoSlip = 0; if (!motor) return;
        if (gr != 0 && Drives) { float target = dyno.wheelRpm * gr, slip = motor.rpm - target, engage = Mathf.Clamp01((motor.rpm - 850) / 900f) * (throttle > .05f || target > 900 ? 1 : .35f); if (target > 1000 && motor.running) engage = 1; if (!motor.running) engage = 0; float cap = motor.spec.torque * 1.7f * motor["clutch"].Eff * (1 - .7f * motor["clutch"].Loose) * engage; if (Moto) cap = Mathf.Min(cap, def.mass * 6.2f * WheelR / (gr * .9f)); tq = Mathf.Clamp(slip * (motor.Small ? .035f + motor.spec.disp * .12f : .9f), -cap, cap); DynoSlip = tq >= cap * .995f && cap > 0 ? slip : 0; if (Mathf.Abs(slip) > 500 && engage > .3f) motor["clutch"].Hurt(dt * .0006f * Mathf.Abs(tq) / 100); }
        motor.Step(dt, throttle, starterHeld && ignitionOn, tq); Started(); if (motor.running) fuel = Mathf.Max(0, fuel - dt * motor.rpm * motor.spec.disp * (.25f + throttle) * .0000016f * (fuelType == "etanol" ? 1.3f : 1)); DynoTq = tq;
        if (boost > .5f && Mod("turbo")) { float cost = Mod("intercooler") ? .25f : 1; motor.temp += dt * .55f * boost * cost; foreach (var id in Hot) if (motor[id] != null) motor[id].Hurt(dt * .00012f * cost * boost); }
        float turn = dyno.wheelRpm * 6 * dt; bool front = def.drive == "FWD"; if (turn > .01f && !Moto) for (int i = front ? 0 : 2; i < (front ? 2 : 4); i++) { var w = this[W(i)]; if (w != null && w.part) w.part.Vis.Rotate(turn, 0, 0, Space.Self); }
    }
    static readonly string[] Hot = { "headgasket", "rodbearing", "piston2" };
    /// How much of the crank torque arrives at the wheels (as in FixedUpdate).
    public float DynoLoss { get { return .9f * DriveK; } }
    public int DynoGear { get { int b = 1; for (int i = 0; i < def.Ratios.Length; i++) if (Mathf.Abs(def.Ratios[i] - 1.03f) < Mathf.Abs(def.Ratios[b - 1] - 1.03f)) b = i + 1; return b; } } public float DynoRatio(int g) { return def.Ratios[g - 1] * def.gr; }
}

/// One finished pull on the rollers.
[Serializable] public class DynoRun
{
    public string car, id, engine, tag, seen = ""; public int day, step; public float r0; public List<float> nm = new List<float>(); public float cv, cvAt, kg, kgAt, temp, loss, ign, mix; public bool broken, owned;
    public float Nm(float rpm) { float f = (rpm - r0) / Mathf.Max(1, step); int i = Mathf.FloorToInt(f); if (i < 0 || i >= nm.Count - 1) return i == nm.Count - 1 && nm.Count > 0 ? nm[i] : -1; return Mathf.Lerp(nm[i], nm[i + 1], f - i); } public float Last { get { return r0 + step * (nm.Count - 1); } }
    public static float Cv(float nm, float rpm) { return nm * rpm * Mathf.PI / 30 / 735.5f; } public static float Kg(float nm) { return nm / 9.80665f; }
    public string Title { get { return car + (string.IsNullOrEmpty(tag) ? "" : " (" + tag + ")"); } }
}

/// The dynamometer: ties a vehicle to the rollers, pulls it through its revs in one gear and writes down what really arrives at the clutch.
public class DynoRig : MonoBehaviour
{
    public enum S { Empty, Tied, Start, Idle, Pull, Down }
    public static DynoRig I; public static readonly Vector3 Axle = new Vector3(4.6f, .045f, 39.8f); public static readonly List<DynoRun> Runs = new List<DynoRun>(); public static readonly List<DynoRun> Shown = new List<DynoRun>();
    public Car car; public S st; public float throttle, wheelRpm, t, live, liveCv; public DynoRun run; float[] sum; int[] cnt; float accel, rpmWas, temp0, slipT, missSum, leanSum, richSum, detSum, starve, oilLow = 9, blue, white, n; float maxT, retry; bool auto; public Transform[] drums; public Transform fan; Transform straps; AudioSource hum, wind; float fanW, plotT; public Action<DynoRun> done; public static Color[] Pens = { Kit.Hex("ff6fa8"), Kit.Hex("ffd84d"), Kit.Hex("7fd6ff"), Kit.Hex("8ee89a"), Kit.Hex("c9a2ff") };
    void Awake() { I = this; hum = Sfx.Loop("wheel_hum", transform, Vector3.zero, 0, 24); wind = Sfx.Loop("vacuum_hiss", transform, new Vector3(0, 1, 4.6f), 0, 20); }
    public static void Persist() { SaveGame.Register("dyno", () => JsonUtility.ToJson(new Box { l = Runs }), js => { Runs.Clear(); Shown.Clear(); if (I) I.Untie(false); if (string.IsNullOrEmpty(js)) return; var b = JsonUtility.FromJson<Box>(js); if (b != null && b.l != null) Runs.AddRange(b.l.Where(r => r != null && r.nm != null)); }); } [Serializable] class Box { public List<DynoRun> l = new List<DynoRun>(); }
    /// The vehicle standing in the room, tied or not.
    public Car Here { get { if (car) return car; Car b = null; float d = 1e9f; foreach (var c in Car.All) if (c && Booth.InDyno(c.transform.position)) { float q = (c.transform.position - Axle).sqrMagnitude; if (q < d) { d = q; b = c; } } return b; } }

    /// null = can be tied down, else why not.
    public string Block(Car c) { if (!c) return "Traga um carro ou uma moto para dentro da sala."; if (car) return null; if (!c.owned && c.job == null && !Minis.IsLoan(c)) return "Este carro não é seu."; if (c.job != null && c.job.state == JobState.Waiting) return "Fale com a dona do carro primeiro."; if (!c.AllWheels) return "Sem as rodas no lugar ele não roda no rolo."; if (!c.motor) return "Sem motor não há o que medir."; return null; }
    public void Tie(Car c)
    {
        if (Block(c) != null) return; if (Game.I.player.car == c) Game.I.player.Leave(); foreach (var o in Car.All) if (o && o != c && Booth.InDyno(o.transform.position)) o.Place(new Vector3(9.8f - Car.All.IndexOf(o) % 3 * 3, .08f, 30), 90); car = c; float az = (c.def.drive == "FWD" ? c.def.wb / 2 : -c.def.wb / 2) + c.def.ax; c.handOn = false; c.gear = 0; c.Place(new Vector3(Axle.x, Axle.y, Axle.z - az), 0); c.fallen = false; c.rb.interpolation = RigidbodyInterpolation.None; c.dyno = this; st = S.Tied; wheelRpm = throttle = 0; Straps(); Sfx.At("hand_up", Axle, .9f); StoryBus.Fire("dyno_tie:" + c.def.id);
    }
    public void Untie(bool talk = true) { if (straps) { Destroy(straps.gameObject); straps = null; } if (car) { car.dyno = null; car.starterHeld = false; car.throttle = 0; car.gear = 0; car.speed = 0; car.rb.interpolation = RigidbodyInterpolation.Interpolate; if (talk) { car.Key(false); Sfx.At("hand_down", Axle, .9f); } } car = null; st = S.Empty; wheelRpm = throttle = 0; run = null; }
    void Straps()
    {
        if (straps) Destroy(straps.gameObject); straps = Kit.Node(null, Vector3.zero, "cintas").transform; var s = new Shape(); var d = car.def; float E = d.len / 2, z = car.transform.position.z, x = Axle.x; foreach (int g in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { Vector3 a = new Vector3(x + g * (car.Moto ? .12f : d.wid * .30f), car.Moto ? .62f : .30f, z + f * (E - (car.Moto ? .55f : .16f))), b = new Vector3(x + g * (car.Moto ? .75f : d.wid * .5f + .45f), .055f, z + f * (E + (car.Moto ? -.1f : .30f))); var o = (b - a).normalized; var w = Vector3.Cross(o, Vector3.up).normalized; s.K("f07818", .3f, 0, .3f).Sweep(new[] { a, Vector3.Lerp(a, b, .5f) - Vector3.up * .012f, b }, new[] { w, w, w }, new[] { Vector3.up, Vector3.up, Vector3.up }, new Vector2(-.022f, 0), new Vector2(.022f, 0), new Vector2(.022f, .003f), new Vector2(-.022f, .003f)); s.K("c9ced6", .7f, .9f).Box(Vector3.Lerp(a, b, .72f) + Vector3.up * .012f, new Vector3(.055f, .035f, .11f), Quaternion.LookRotation(o).eulerAngles); s.Ring(b, Vector3.right, .03f, .007f, 16, 6); }
        // exhaust hose to the duct at the wall
        float xt = d.rear || car.Moto ? .1f : d.wid * .26f, ye = car.Moto ? .34f : .245f + (car.WheelR - .29f); var e = new Vector3(x + xt, ye, z - E - .02f); s.K("4a4e58", .35f, .1f, .3f); var pts = Shape.Curve(7, e + Vector3.forward * .05f, e - Vector3.forward * .16f, new Vector3(x + 1.5f, .16f, Mathf.Max(35.9f, z - E - .35f)), new Vector3(x + 3.3f, .22f, 36.6f), new Vector3(8.72f, .75f, 36.75f)); s.Tube(.075f, .075f, 14, pts); s.K("2c2f36", .35f, .1f); for (int i = 1; i < pts.Length - 1; i += 1) s.Ring(pts[i], pts[i + 1] - pts[i - 1], .078f, .006f, 16, 5); s.Make(straps, Vector3.zero, CarModel.Trim(), null, "cintas");
    }
    public void StartEngine(bool thenPull = false) { if (!car || st == S.Pull || st == S.Start) return; auto = thenPull; car.gear = 0; car.Key(true); if (car.motor.running) { st = S.Idle; if (auto) Pull(); return; } st = S.Start; t = 0; }
    public void StopEngine() { if (!car) return; throttle = 0; car.starterHeld = false; car.Key(false); st = S.Tied; }
    public void Pull()
    {
        if (!car || !car.motor) return; if (!car.motor.running) { StartEngine(true); return; } var m = car.motor; run = new DynoRun { car = car.def.name, id = car.def.id, engine = m.spec.id, day = Game.I.day, owned = car.owned, tag = Tag(car), step = m.Small ? 200 : 100, r0 = m.Small ? 2000 : 1500, ign = m.ign, mix = m.mix, loss = car.DynoLoss }; int k = Mathf.CeilToInt((m.spec.redline * 1.02f - run.r0) / run.step) + 1; sum = new float[k]; cnt = new int[k]; car.gear = car.DynoGear; st = S.Pull; t = 0; temp0 = maxT = m.temp; slipT = missSum = leanSum = richSum = detSum = starve = blue = white = n = 0; oilLow = 9; accel = 0; rpmWas = m.rpm; throttle = .3f; wheelRpm = Mathf.Min(wheelRpm, 200);
    }
    static string Tag(Car c) { var l = new List<string>(); if (c.Swapped) l.Add("motor " + Swap.Name(c.motor.spec)); foreach (var m in new[] { "turbo", "blower", "weber", "escape" }) if (c.Mod(m)) l.Add(m == "weber" ? "admissão" : m); return string.Join(", ", l); }
    public const float Sweep_ = 13; public float Progress { get { return st == S.Pull ? Mathf.Clamp01(t / Sweep_) : st == S.Down ? 1 : 0; } }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; if (!car) { if (st != S.Empty) Untie(false); wheelRpm = 0; return; } var m = car.motor; if (!m) { Untie(); return; } t += dt; float drag = 220;
        switch (st)
        {
            case S.Start: car.starterHeld = t < 9; throttle = t > 2 && t % 1.2f < .5f ? .2f : .04f; if (m.running) { car.starterHeld = false; st = S.Idle; t = 0; throttle = .05f; } else if (t > 9.5f) { car.starterHeld = false; st = S.Tied; Game.I.Say("O motor não pegou. No rolo ou na rua, a regra é a mesma.", UI.Yellow); auto = false; } break;
            case S.Idle: throttle = m.temp < 40 && !m.Small ? .06f : .03f; if (!m.running) st = S.Tied; else if (auto && t > 1.6f) { auto = false; Pull(); } break;
            case S.Pull:
                float gr = car.DynoRatio(car.gear), a = run.r0 - 250, b = m.spec.redline * 1.01f; throttle = Mathf.MoveTowards(throttle, 1, dt * 1.6f); float want = Mathf.Lerp(a, b, Mathf.Clamp01((t - 1) / (Sweep_ - 1))) / gr; wheelRpm = Mathf.MoveTowards(wheelRpm, want, dt * 900); drag = 0; Measure(m, dt);
                if (!m.running) { run.broken = true; Finish(); } else if (m.rpm > m.spec.redline * 1.005f && t > 2.5f || t > Sweep_ + .6f) Finish(); break;
            case S.Down: throttle = 0; if (wheelRpm < 60) { car.gear = 0; st = m.running ? S.Idle : S.Tied; t = 0; } break;
        }
        if (drag > 0) wheelRpm = Mathf.MoveTowards(wheelRpm, 0, dt * drag);
    }
    void Measure(Motor m, float dt)
    {
        accel = Mathf.Lerp(accel, (m.rpm - rpmWas) * Mathf.PI / 30 / dt, dt * 6); rpmWas = m.rpm; float tq = car.DynoTq + m.Inertia * accel; /* what the crank needs to speed itself up is torque too */ if (t < 1.8f) return; int i = Mathf.RoundToInt((m.rpm - run.r0) / run.step); if (i >= 0 && i < sum.Length) { sum[i] += tq; cnt[i]++; } live = Mathf.Lerp(live, tq, dt * 8); liveCv = DynoRun.Cv(live, m.rpm); n += dt; missSum += m.missLevel * dt; leanSum += m.Lean * dt; richSum += m.Rich * dt; detSum += m.Det * dt; if (m.rpm > m.spec.redline * .45f) { starve = Mathf.Max(starve, 1 - m.fuelOK); oilLow = Mathf.Min(oilLow, m.oilP); } blue = Mathf.Max(blue, m.smokeBlue); white = Mathf.Max(white, m.smokeWhite); maxT = Mathf.Max(maxT, m.temp); if (t > 2.6f && car.DynoSlip > 250) slipT += dt; Collect();
    }
    /// The curve so far, gaps filled, lightly smoothed (a torque cell does the same).
    void Collect()
    {
        var l = run.nm; l.Clear(); int last = -1; for (int i = 0; i < cnt.Length; i++) if (cnt[i] > 0) last = i; if (last < 0) return; int first = 0; while (cnt[first] == 0) first++; for (int i = 0; i <= last; i++) { if (cnt[i] > 0) { l.Add(sum[i] / cnt[i]); continue; } int a = i, b = i; while (a >= 0 && cnt[a] == 0) a--; while (b <= last && cnt[b] == 0) b++; l.Add(a < 0 ? sum[b] / cnt[b] : Mathf.Lerp(sum[a] / cnt[a], sum[b] / cnt[b], (i - a) / (float)(b - a))); }
        run.cv = run.kg = 0; for (int i = Mathf.Max(first, 1); i < l.Count - 1; i++) { float v = (l[i - 1] + l[i] * 2 + l[i + 1]) / 4, r = run.r0 + i * run.step, cv = DynoRun.Cv(v, r); if (cv > run.cv) { run.cv = cv; run.cvAt = r; } if (DynoRun.Kg(v) > run.kg) { run.kg = DynoRun.Kg(v); run.kgAt = r; } }
    }
    void Finish()
    {
        st = S.Down; t = 0; throttle = 0; run.temp = maxT; run.loss = car.DynoLoss; if (run.nm.Count < 4) { Game.I.Say("A puxada foi curta demais para medir.", UI.Yellow); return; } run.seen = string.Join("\n", Observe()); Runs.Insert(0, run); while (Runs.Count > 30) { Shown.Remove(Runs[Runs.Count - 1]); Runs.RemoveAt(Runs.Count - 1); } Sfx.Play(run.broken ? "error" : "coin", .7f); Plot(true); StoryBus.Fire("dyno_run:" + run.id, run.cv); if (done != null) done(run);
    }
    /// What the assistant notices. Symptoms, never the name of the broken part.
    List<string> Observe()
    {
        var l = new List<string>(); var m = car.motor; float k = Mathf.Max(.1f, n), miss = missSum / k, lean = leanSum / k, rich = richSum / k, det = detSum / k; var s = m.spec; if (run.broken) l.Add("O motor parou no meio da puxada. O gráfico acaba onde ele acabou."); if (slipT > .3f) l.Add("O giro do motor sobe e o rolo não acompanha. Cheiro de lona quente."); if (miss > .10f) l.Add("O ronco picota sob carga, e a curva fica serrilhada."); if (starve > .25f) l.Add("Acima da metade do giro, a força vai embora como quem está com sede."); if (rich > .55f) l.Add("O escape cospe fuligem e o ar arde nos olhos."); if (lean > .55f) l.Add("Os gases saem limpos demais e muito quentes."); if (det > .16f) l.Add("Uma batidinha metálica aparece quando o rolo pesa.");
        float di = s.efi ? 0 : m.ign - s.ign; if (di < -4) l.Add("A força chega atrasada: o escape esquenta mais do que devia."); else if (di > 4 && det <= .16f) l.Add("O torque aparece cedo e cansa cedo."); if (maxT > 108) l.Add("O ponteiro da temperatura passou de " + maxT.ToString("F0") + "° antes do fim."); else if (maxT - temp0 > 28 && maxT > 98) l.Add("Subiu " + (maxT - temp0).ToString("F0") + "° em treze segundos."); if (blue > .25f) l.Add("Fumaça azulada quando o giro passa do meio."); if (white > .35f && maxT > 60) l.Add("Fumaça branca, mesmo com o motor quente."); if (oilLow < 1.4f) l.Add("A pressão do óleo balança no fim da puxada.");
        float f = 0, g = 0; for (float r = run.r0 + 500; r < run.Last - 200; r += 200) { f += Factory(s, r); g += run.Nm(r); } float q = f > 0 ? g / f : 1; if (car.Mod("turbo") && l.Count < 4) l.Add("Até umas duas mil e quinhentas ele dorme. Depois acorda de uma vez."); if (l.Count == 0) { if (q > 1.25f) l.Add("Respira muito melhor que o original em todo o giro. O resto do carro que se prepare."); else if (q > .97f) l.Add("Curva lisa, temperatura quieta. É isso que ele tem para dar."); else if (q > .85f) l.Add("Tudo gira redondo, só um pouco abaixo do que saiu da fábrica. Idade."); else l.Add("Não falha, não fuma, não reclama. E mesmo assim falta fôlego em todo o giro."); } if (car.DynoLoss < .8f) l.Add("Um pedaço da força some entre o motor e a roda."); return l.Take(4).ToList();
    }
    /// Torque of this engine as it left the factory (the same formula as Motor.Step with everything in order), in Nm.
    public static float Factory(EngineSpec s, float rpm) { float x = rpm / s.redline; return s.torque * Mathf.Clamp01(.55f + 1.1f * x - .85f * x * x) - s.disp * (3.2f + rpm * .0016f); }
    public static void Peak(EngineSpec s, out float cv, out float kg) { cv = kg = 0; for (float r = 1500; r <= s.redline; r += 50) { float q = Factory(s, r); cv = Mathf.Max(cv, DynoRun.Cv(q, r)); kg = Mathf.Max(kg, DynoRun.Kg(q)); } }

    void Update()
    {
        float dt = Time.deltaTime; float w = wheelRpm; if (drums != null) foreach (var d in drums) if (d) d.Rotate(0, -w * 6 * dt * (car ? car.WheelR / .16f : 1), 0, Space.Self); bool blow = st == S.Pull || st == S.Down && t < 6; fanW = Mathf.MoveTowards(fanW, blow ? 1 : 0, dt * .5f); if (fan) fan.Rotate(0, 0, fanW * 900 * dt, Space.Self); bool near = Game.I && Game.I.player && Vector3.Distance(Game.I.player.transform.position, Axle) < 26; hum.volume = near ? Mathf.Clamp01(w / 1200) * .35f * Settings.SfxVol : 0; hum.pitch = .6f + w / 1500; wind.volume = near ? fanW * .10f * Settings.SfxVol : 0; wind.pitch = .5f + fanW * .3f;
        if (car && straps) { var v = car.transform.Find("body"); if (v) { float k = st == S.Pull ? .0016f : car.motor && car.motor.running ? .0005f : 0; v.localPosition = new Vector3(Mathf.Sin(Time.time * 61) * k, Mathf.Sin(Time.time * 73) * k, 0); } }
        if (near && (plotT -= dt) < 0) { plotT = st == S.Pull ? .10f : 2f; Plot(false); }
    }

    // ---------------------------------------------------------------- the picture, for the wall and for the panel
    public RenderTexture screen; static Material pen; const float SW = 1280, SH = 720; int plotted = -1;
    void Pass(Texture tx, int mode) { if (!pen) pen = new Material(Kit.Sh("Stamp")); pen.mainTexture = tx ? tx : Texture2D.whiteTexture; pen.SetFloat("_Mode", mode); pen.SetVector("_Clip", new Vector4(-9, -9, 9999, 9999)); pen.SetPass(0); }
    void Bx(float x, float y, float w, float h, Color c) { Pass(null, 0); GL.Begin(GL.QUADS); GL.Color(c); GL.TexCoord2(0, 0); GL.Vertex3(x, y, 0); GL.Vertex3(x + w, y, 0); GL.Vertex3(x + w, y + h, 0); GL.Vertex3(x, y + h, 0); GL.End(); }
    void Tx(Font f, string s, float x, float y, float size, Color c, int align = 0) { const int Z = 90; f.RequestCharactersInTexture(s, Z); CharacterInfo i; float k = size / Z, w = 0; foreach (char q in s) if (f.GetCharacterInfo(q, out i, Z)) w += i.advance * k; x -= align * w / 2; Pass(f.material.mainTexture, 1); GL.Begin(GL.QUADS); GL.Color(c); foreach (char q in s) { if (!f.GetCharacterInfo(q, out i, Z)) continue; float x0 = x + i.minX * k, x1 = x + i.maxX * k, y0 = y + i.minY * k, y1 = y + i.maxY * k; GL.TexCoord(i.uvBottomLeft); GL.Vertex3(x0, y0, 0); GL.TexCoord(i.uvBottomRight); GL.Vertex3(x1, y0, 0); GL.TexCoord(i.uvTopRight); GL.Vertex3(x1, y1, 0); GL.TexCoord(i.uvTopLeft); GL.Vertex3(x0, y1, 0); x += i.advance * k; } GL.End(); }
    void Ln(Func<float, float> f, float r0, float r1, Func<float, float> X, Func<float, float> Y, Color c, float w, bool dash = false) { Pass(null, 0); GL.Begin(GL.QUADS); GL.Color(c); GL.TexCoord2(0, 0); const int N = 90; Vector2 p0 = Vector2.zero; bool had = false; for (int i = 0; i <= N; i++) { float r = Mathf.Lerp(r0, r1, i / (float)N), v = f(r); if (v < 0) { had = false; continue; } var p = new Vector2(X(r), Y(v)); if (had && !(dash && i % 4 >= 2)) { var d = (p - p0).normalized; var n = new Vector2(-d.y, d.x) * w; var e = d * w * .4f; GL.Vertex3(p0.x - n.x - e.x, p0.y - n.y - e.y, 0); GL.Vertex3(p.x - n.x + e.x, p.y - n.y + e.y, 0); GL.Vertex3(p.x + n.x + e.x, p.y + n.y + e.y, 0); GL.Vertex3(p0.x + n.x - e.x, p0.y + n.y - e.y, 0); } p0 = p; had = true; } GL.End(); }
    /// Which run the picture is about: the one being measured, or the one picked in the panel, or the newest.
    public DynoRun Main { get { return run != null && run.nm.Count > 0 ? run : Shown.Count > 0 ? Shown[0] : Runs.Count > 0 ? Runs[0] : null; } }
    public void Plot(bool force)
    {
        if (!screen) { screen = new RenderTexture((int)SW, (int)SH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, anisoLevel = 6, filterMode = FilterMode.Trilinear, name = "dyno" }; screen.Create(); Booth.Screen(screen); force = true; } else if (!screen.IsCreated()) { screen.Create(); force = true; }
        int key = Runs.Count * 31 + Shown.Count * 7 + (run != null ? run.nm.Count * 1009 : 0) + (int)st * 101; foreach (var q in Shown) key = key * 17 + q.nm.Count + (int)(q.cv * 10); if (!force && key == plotted && st != S.Pull) return; plotted = key;
        var o = RenderTexture.active; RenderTexture.active = screen; GL.PushMatrix(); GL.LoadPixelMatrix(0, SW, 0, SH); GL.Viewport(new Rect(0, 0, SW, SH)); GL.Clear(false, true, Kit.Hex("171420").linear); try { Paint(); } finally { GL.PopMatrix(); RenderTexture.active = o; } screen.GenerateMips();
    }
    void Paint()
    {
        var a = Main; Color dim = new Color(1, 1, 1, .55f), grid = new Color(1, 1, 1, .09f); EngineSpec s = a != null && PartDB.Engines.ContainsKey(a.engine) ? PartDB.Engines[a.engine] : car && car.motor ? car.motor.spec : null; Tx(UI.Cond, "DINAMÔMETRO", 40, 664, 34, Pens[0]); if (s == null) { Tx(UI.Cond, "Nenhuma puxada ainda", SW / 2, 360, 46, dim, 1); return; }
        var L = new List<DynoRun>(); if (a != null) L.Add(a); foreach (var q in Shown) if (q != a && L.Count < 5) L.Add(q); float rmax = s.redline, vmax = 0, kmax = 0; foreach (var q in L) { rmax = Mathf.Max(rmax, q.Last); vmax = Mathf.Max(vmax, q.cv); kmax = Mathf.Max(kmax, q.kg); } float fc, fk; Peak(s, out fc, out fk); vmax = Nice(Mathf.Max(vmax, fc) * 1.08f); kmax = Nice(Mathf.Max(kmax, fk) * 1.08f); rmax = Mathf.Ceil(rmax / 1000) * 1000;
        float x0 = 92, x1 = SW - 92, y0 = 78, y1 = 540; Func<float, float> X = r => Mathf.Lerp(x0, x1, r / rmax), Yc = v => Mathf.Lerp(y0, y1, v / vmax), Yk = v => Mathf.Lerp(y0, y1, v / kmax); for (int i = 0; i <= 5; i++) { float y = Mathf.Lerp(y0, y1, i / 5f); Bx(x0, y - 1, x1 - x0, 2, grid); Tx(UI.Cond, Num(vmax * i / 5), x0 - 14, y - 9, 27, Pens[0], 2); Tx(UI.Cond, Num(kmax * i / 5), x1 + 14, y - 9, 27, Pens[2]); } for (float r = 0; r <= rmax; r += rmax > 9000 ? 2000 : 1000) { Bx(X(r) - 1, y0, 2, y1 - y0, grid); if (r > 0) Tx(UI.Cond, r.ToString("F0"), X(r), 40, 27, dim, 1); } Tx(UI.Cond, "cv", x0 - 14, y1 + 18, 26, Pens[0], 2); Tx(UI.Cond, "kgfm", x1 + 6, y1 + 18, 26, Pens[2]); Tx(UI.Cond, "rpm", x0 - 14, 40, 27, dim, 2); Bx(X(s.redline) - 1, y0, 3, y1 - y0, new Color(1, .3f, .3f, .4f));
        Ln(r => r < 1200 ? -1 : DynoRun.Cv(Factory(s, r), r), 0, s.redline, X, Yc, new Color(1, .72f, .83f, .55f), 1.6f, true); Ln(r => r < 1200 ? -1 : DynoRun.Kg(Factory(s, r)), 0, s.redline, X, Yk, new Color(.6f, .87f, 1, .5f), 1.6f, true);
        for (int i = L.Count - 1; i >= 0; i--) { var q = L[i]; bool main = i == 0; Color c = main ? Pens[0] : Pens[i == 1 ? 1 : i == 2 ? 3 : i == 3 ? 4 : 0] * (i == 4 ? .8f : 1); c.a = 1; Ln(r => { float v = q.Nm(r); return v <= 0 ? -1 : DynoRun.Cv(v, r); }, q.r0, q.Last, X, Yc, c, main ? 4 : 2.6f); Ln(r => { float v = q.Nm(r); return v <= 0 ? -1 : DynoRun.Kg(v); }, q.r0, q.Last, X, Yk, main ? Pens[2] : new Color(c.r, c.g, c.b, .55f), main ? 4 : 1.8f); }
        if (a != null) { Tx(UI.Cond, Fit(a.Title, 32), 330, 664, 34, Color.white); Tx(UI.Cond, a.cv.ToString("F1") + " cv", 40, 606, 46, Pens[0]); Tx(UI.Cond, "a " + a.cvAt.ToString("F0") + " rpm", 232, 608, 28, dim); Tx(UI.Cond, a.kg.ToString("F1") + " kgfm", 420, 606, 46, Pens[2]); Tx(UI.Cond, "a " + a.kgAt.ToString("F0") + " rpm", 650, 608, 28, dim); Tx(UI.Cond, "fábrica " + fc.ToString("F0") + " cv / " + fk.ToString("F1") + " kgfm", SW - 40, 612, 28, dim, 2); }
        if (st == S.Pull && car) { Tx(UI.Cond, car.motor.rpm.ToString("F0") + " rpm   " + car.motor.temp.ToString("F0") + "°", SW - 40, 664, 40, Pens[1], 2); Bx(0, 0, SW * Progress, 8, Pens[0]); }
    }
    static string Fit(string s, int n) { return s.Length <= n ? s : s.Substring(0, n - 1) + "…"; } static string Num(float v) { return v % 1 < .05f || v > 20 ? v.ToString("F0") : v.ToString("F1"); } static float Nice(float v) { foreach (float s in new[] { 5f, 10, 15, 20, 25, 30, 40, 50, 60, 75, 100, 125, 150, 200, 250, 300, 400, 500, 600, 750, 1000 }) if (v <= s) return s; return v; }
}
