using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A boat that can be driven, by the player or by somebody else: swell, planing, leaning into the turn, wake, engine sound, sand and posts.
public class Boat : MonoBehaviour
{
    public class Spec { public string kind, name, clip; public float L, W, draft, top, acc, turn, lean, grip, price; public Vector3 seat, eye; public Pose pose; }
    public static readonly Spec[] Specs = {
        new Spec { kind = "lancha", name = "Lancha", clip = "s2", L = 4.9f, W = 1.7f, draft = .42f, top = 13.5f, acc = 4.2f, turn = 58, lean = 11, grip = 2.0f, price = 140, seat = new Vector3(0, .20f, -.50f), eye = new Vector3(0, 1.02f, -.44f), pose = Pose.Drive },
        new Spec { kind = "jet", name = "Jet ski", clip = "s4", L = 3.1f, W = 1.1f, draft = .34f, top = 19, acc = 7.5f, turn = 88, lean = 24, grip = 1.5f, price = 180, seat = new Vector3(0, .60f, -.36f), eye = new Vector3(0, 1.42f, -.26f), pose = Pose.Ride },
        new Spec { kind = "caiaque", name = "Caiaque a motor", clip = "s1", L = 3.7f, W = .82f, draft = .22f, top = 5.2f, acc = 1.9f, turn = 62, lean = 5, grip = 2.6f, price = 60, seat = new Vector3(0, .04f, -.40f), eye = new Vector3(0, .84f, -.34f), pose = Pose.Drive } };
    public static Spec Get(string k) { return Array.Find(Specs, s => s.kind == k) ?? Specs[0]; }
    public Spec spec; public float yaw, v, hint, throttle, steer, revs; public bool boost, manned, hired; public string owner = "dalva"; public Func<Player, bool> may; public string who; public int hits; public float drag = 1; public Action<float> onHit; Vector3 vel; float yv, yawV, roll, pitch, foamT, side, hitT, beachT, edgeT, outY; Transform[] move; Transform prop; AudioSource lo, hi; BoxCollider box; Rigidbody rb; Girl crew;
    public string Name { get { return spec.name; } } public Vector3 Vel { get { return vel; } set { vel = value; } }

    public static Boat Make(string kind, Vector3 pos, float yaw, string col = null, string name = null)
    {
        var s = Get(kind); var g = Kit.Node(null, pos, "barco_" + kind); var b = g.AddComponent<Boat>(); b.spec = s; b.yaw = yaw; var m = Kit.Node(g.transform, Vector3.zero, "forma").transform; b.move = kind == "jet" ? BoatShapes.Jet(m, col ?? "ff8a3a") : kind == "caiaque" ? BoatShapes.Caiaque(m, col ?? "ffd23a", "e0502a", name ?? "7") : BoatShapes.Lancha(m, col ?? "e8447c", name ?? "PATINETE"); foreach (var t in b.move) if (t) foreach (var q in t.GetComponentsInChildren<Transform>()) if (q.name == "helice") b.prop = q;
        Town.Merge(m, 0); foreach (var r in m.GetComponentsInChildren<Renderer>()) if (r.bounds.size.magnitude < .7f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.rb = g.AddComponent<Rigidbody>(); b.rb.isKinematic = true; b.box = g.AddComponent<BoxCollider>(); b.box.center = new Vector3(0, .12f, 0); b.box.size = new Vector3(s.W * .86f, .62f, s.L * .94f); Simple.On(g, b.Prompt, b.Use, 3.4f); Boats.All.Add(b); b.Settle(); return b;
    }
    string Prompt() { if (manned || crew) return null; return Ok(Game.I.player) ? "[E] Subir: " + spec.name.ToLower() : spec.name + "\n" + (hired ? "" : "É da Dalva. Fale com ela no trapiche."); }
    bool Ok(Player p) { return hired || may != null && may(p); }
    void Use(Player p) { if (Ok(p)) p.Board(this); else Sfx.Play("error"); }
    public void Crewed(bool on) { manned = on; hint = on ? 9 : 0; throttle = steer = 0; if (on) Sfx.At("start_release", transform.position, .5f, spec.kind == "caiaque" ? 1.5f : 1.1f); }
    /// Somebody of the village at the controls.
    public Girl Crew(string id) { if (crew) Destroy(crew.gameObject); if (id == null) { crew = null; return null; } crew = Girl.Spawn(Npc.ModelOf(id), transform, spec.seat, 0, spec.pose); int dye; if (crew && Cast.Dye.TryGetValue(id, out dye)) crew.Tint(Folk.Dyes[dye]); if (crew) crew.lookAtPlayer = false; who = id; return crew; }
    public void Input(float t, float s, bool b) { throttle = t; steer = s; boost = b; }
    /// Puts the boat somewhere, at rest.
    public void Put(Vector3 p, float y) { transform.position = p; yaw = y; vel = Vector3.zero; v = yv = yawV = 0; Settle(); }
    void Settle() { var p = transform.position; p.y = Agua.Level(p); transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); if (rb) { rb.position = p; rb.rotation = transform.rotation; } }
    /// Steers towards a point (rivals, friends, tests). Returns the distance.
    public float Aim(Vector3 to, float speed) { var d = to - transform.position; d.y = 0; float a = Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); Input(v < speed ? Mathf.Lerp(1, .45f, Mathf.Abs(a) / 90) : 0, Mathf.Clamp(a / 22, -1, 1), false); return d.magnitude; }

    static readonly Collider[] near = new Collider[12]; float Wet(Vector3 p) { return Land.Sea - Land.Y(p.x, p.z); }
    void Update()
    {
        var g = Game.I; if (!g || g.title || g.paused || !g.player) return; float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; var p = transform.position; var cam = g.player.cam ? g.player.cam.transform.position : p; float far = (cam - p).sqrMagnitude; bool idle = !manned && !crew && v == 0 && vel.sqrMagnitude < .01f; if (idle && far > 160 * 160) { Sound(false, dt); return; }
        var q = Quaternion.Euler(0, yaw, 0); Vector3 f = q * Vector3.forward, r = q * Vector3.right; float fv = Vector3.Dot(vel, f), sv = Vector3.Dot(vel, r), top = spec.top * drag, k = Mathf.Abs(fv) / spec.top;
        // engine: pulls hard, stumbles while climbing onto the plane, then runs free
        revs = Mathf.MoveTowards(revs, manned || crew ? Mathf.Abs(throttle) * .8f + k * .2f : 0, dt * (Mathf.Abs(throttle) > revs ? 1.6f : 1.1f)); float want = throttle >= 0 ? throttle * top : throttle * top * .22f, hump = spec.kind == "caiaque" ? 1 : 1 - .42f * Mathf.Exp(-Mathf.Pow((k - .34f) / .11f, 2)); if (Mathf.Abs(throttle) > .05f && (want > fv ? throttle > 0 : throttle < 0 || fv > want)) fv = Mathf.MoveTowards(fv, want, (throttle * fv < -.1f ? spec.acc * 1.1f : spec.acc * hump * Mathf.Clamp(1.25f - k, .25f, 1.1f)) * dt); else fv = Mathf.MoveTowards(fv, 0, (.25f + Mathf.Abs(fv) * .42f) * dt);
        float bite = spec.kind == "jet" ? Mathf.Lerp(.30f, 1, Mathf.Abs(throttle)) : Mathf.Lerp(.75f, 1, Mathf.Abs(throttle)), yw = steer * spec.turn * bite * Mathf.Clamp(fv / 2.6f, -1, 1) * Mathf.Lerp(1, .58f, k); yawV = Mathf.Lerp(yawV, yw, 1 - Mathf.Exp(-dt * 4)); yaw += yawV * dt; sv *= Mathf.Exp(-dt * spec.grip); side = sv; vel = f * fv + r * sv; v = fv;
        // sand and rocks under the keel
        var np = p + vel * dt; float L = spec.L * .42f, dn = Mathf.Min(Wet(np + f * L), Wet(np - f * L)), dc = Mathf.Min(Wet(p + f * L), Wet(p - f * L)); if (dn < spec.draft && dn < dc - 1e-5f) { float hard = vel.magnitude; if (hard > 3.5f && Time.time > beachT) { beachT = Time.time + 2; Sfx.At("clunk", p, .7f, .6f); if (manned) { g.player.Shake(.35f); if (hits < 1000) g.Say("Areia! Devagar aqui.", UI.Cream); } } vel = Vector3.zero; v = 0; np = p; } else if (dn < spec.draft + .35f) vel *= Mathf.Exp(-dt * 1.8f);
        if (np.x < -664 || np.x > -63 || np.z < -640) { if (manned && Time.time > edgeT) { edgeT = Time.time + 9; g.Say("Daqui para a frente é mar de navio. A Dalva pediu para não passar.", UI.Yellow); } np.x = Mathf.Clamp(np.x, -664, -63); np.z = Mathf.Max(np.z, -640); vel *= .9f; }
        // the swell carries it; at speed it leaves the crest for a moment
        float lv = Agua.Level(np), hl = spec.L * .4f, hw = spec.W * .5f; float a = lv, b = lv, c = lv, d = lv; bool fine = far < 120 * 120; if (fine) { a = Agua.Level(np + f * hl); b = Agua.Level(np - f * hl); c = Agua.Level(np + r * hw); d = Agua.Level(np - r * hw); lv = (a + b + c + d) * .25f; } float plane = spec.kind == "caiaque" ? 0 : Mathf.SmoothStep(0, 1, (k - .25f) / .35f); lv += plane * .10f; float inw = lv - p.y; yv += (inw > -.05f ? inw * 70 - yv * 11 : -9.8f) * dt; np.y = Mathf.Clamp(p.y + yv * dt, lv - .4f, lv + 2.2f); if (p.y > lv + .12f && np.y <= lv + .06f && yv < -1) { Agua.Spray(np + f * hl * .6f, vel * .4f + Vector3.up * 1.5f, 1.6f, .16f, 14); Sfx.At("splash", np, .35f, 1.3f); if (manned) g.player.Shake(.12f); }
        float chop = fine ? Mathf.Sin(Time.time * 7.3f + p.x) * k * k * 1.1f : 0, pt = -Mathf.Atan2(a - b, hl * 2) * 57 - (spec.kind == "caiaque" ? 1.5f * k : 8.5f * Mathf.Exp(-Mathf.Pow((k - .34f) / .17f, 2)) + 3.2f * plane) * Mathf.Sign(fv + .01f) - Mathf.Clamp(yv * 3, -9, 9) * plane + chop, rl = Mathf.Atan2(c - d, hw * 2) * 57 * .8f - yawV / spec.turn * spec.lean * Mathf.Clamp01(k * 2.2f); pitch = Mathf.Lerp(pitch, pt, 1 - Mathf.Exp(-dt * 5)); roll = Mathf.Lerp(roll, rl, 1 - Mathf.Exp(-dt * 4.5f));
        np = Solid(np, q, g); transform.SetPositionAndRotation(np, Quaternion.Euler(pitch, yaw, roll));
        if (move != null) { if (spec.kind == "jet") move[0].localRotation = Quaternion.Euler(-24, steer * 22, 0); else { move[0].localRotation = Quaternion.Euler(0, steer * -26, 0); if (move.Length > 1) move[1].localRotation = Quaternion.Euler(-28, 0, 0) * Quaternion.Euler(0, 0, steer * -95); } if (prop && revs > .02f) prop.Rotate(0, 0, revs * 1500 * dt, Space.Self); }
        Sound(manned || crew, dt); if (far > 90 * 90) return; float av = Mathf.Abs(fv); if (av > .8f && (foamT -= dt) < 0)
        { // wake: the churned middle, two arms that spread, spray from the bow
            foamT = Mathf.Lerp(.16f, .045f, k) * (Gfx.Quality == 0 ? 2 : 1); var st = np - f * (spec.L * .5f) * Mathf.Sign(fv); Agua.Foam(st + r * UnityEngine.Random.Range(-.2f, .2f), Vector3.zero, 1.5f + k * 1.7f * spec.W, 2.2f + 2.6f * k, .22f + .30f * k); if (k > .15f) foreach (int s in new2) Agua.Foam(np + f * hl * .3f + r * s * hw, r * s * (.7f + k * 1.6f), 1.1f + k * 1.6f, 2.4f, .24f + .2f * k); if (k > .3f && fine) { float o = yawV * .02f; foreach (int s in new2) Agua.Spray(np + f * hl * (.55f - plane * .5f) + r * s * hw * .9f, vel * .45f + r * s * (1.6f + k * 2.2f) + Vector3.up * (1.0f + k * 1.4f + Mathf.Max(0, o * s)), .6f, .13f + k * .05f, 2); if (spec.kind == "jet" && k > .4f) Agua.Spray(st, -f * 3 + Vector3.up * (4.4f * k), .5f, .14f, 2); }
        }
    }
    static readonly int[] new2 = { -1, 1 };
    Vector3 Solid(Vector3 np, Quaternion q, Game g)
    {
        if (vel.sqrMagnitude < .0004f && !manned) return np; int n = Physics.OverlapBoxNonAlloc(np + Vector3.up * .3f, new Vector3(spec.W * .43f, .28f, spec.L * .47f), near, q, 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++)
        {
            var o = near[i]; if (o == box || o.transform.IsChildOf(transform) || o.name == "terra" || o.name == "far" || o is CharacterController) continue; Vector3 dir; float dist; if (!Physics.ComputePenetration(box, np + Vector3.up * .2f, q, o, o.transform.position, o.transform.rotation, out dir, out dist)) continue; dir.y = 0; if (dir.sqrMagnitude < .05f) { dir = np - o.bounds.center; dir.y = 0; } dir.Normalize(); np += dir * Mathf.Min(dist + .01f, .6f); float into = -Vector3.Dot(vel, dir); if (into <= 0) continue; vel += dir * into * 1.35f; var ob = o.GetComponentInParent<Boat>(); if (ob && !ob.manned) ob.vel -= dir * into * .5f; if (into > 1.2f && Time.time > hitT) { hitT = Time.time + .5f; hits++; Sfx.At("clunk", np, Mathf.Clamp01(into * .15f), .7f); Agua.Splash(np + q * Vector3.forward * spec.L * .3f, .5f); if (manned) g.player.Shake(Mathf.Clamp(into * .07f, .1f, .6f)); if (onHit != null) onHit(into); }
        }
        return np;
    }
    void Sound(bool on, float dt)
    {
        bool want = on && (Game.I.player.transform.position - transform.position).sqrMagnitude < 130 * 130; if (!want) { if (lo && lo.isPlaying) { lo.volume = Mathf.MoveTowards(lo.volume, 0, dt * 2); hi.volume = Mathf.MoveTowards(hi.volume, 0, dt * 2); if (lo.volume <= 0) { lo.Pause(); hi.Pause(); } } return; } if (!lo) { lo = Src("_low"); hi = Src("_high"); } if (!lo.isPlaying) { lo.Play(); hi.Play(); }
        float x = revs, vol = (spec.kind == "caiaque" ? .30f : .46f) * (manned ? 1 : .8f) * Settings.SfxVol; lo.pitch = Mathf.Lerp(.72f, 1.9f, x) * (spec.kind == "caiaque" ? 1.25f : 1); hi.pitch = Mathf.Lerp(.42f, 1.12f, x) * (spec.kind == "caiaque" ? 1.15f : 1) + Mathf.Sin(Time.time * 23) * .006f; float m = Mathf.SmoothStep(0, 1, (x - .3f) / .4f); lo.volume = vol * (.55f + .45f * x) * (1 - m); hi.volume = vol * (.6f + .4f * x) * m;
    }
    AudioSource Src(string s) { var a = Sfx.Loop("road", transform, new Vector3(0, .3f, -1), 0, 120); a.clip = Resources.Load<AudioClip>("Audio/engine/" + spec.clip + s); a.minDistance = 4; a.Play(); return a; }
    void OnDestroy() { Boats.All.Remove(this); if (Boats.Ridden == this) { Boats.Ridden = null; if (Game.I && Game.I.player) Game.I.player.Unboard(true); } }
}

/// All boats there are, and Dalva's hire.
public static class Boats
{
    public static readonly List<Boat> All = new List<Boat>(); public static Boat Ridden; public static bool Riding { get { return Ridden; } } public static bool HoldE; /* a mission uses [E] on board for something else */
    static readonly List<Boat> mine = new List<Boat>(); public static List<Boat> Mine { get { mine.Clear(); foreach (var b in All) if (b && b.hired) mine.Add(b); return mine; } } public static Boat Hired { get { foreach (var b in All) if (b && b.hired) return b; return null; } }
    public static bool Close(Vector3 p, float d) { foreach (var b in All) if (b && (b.transform.position - p).sqrMagnitude < d * d) return true; return false; }
    public const int Hours = 4; static float until; static bool warned; static float Now { get { return Game.I.day * 24f + Game.I.hour; } } public static float Left { get { return until - Now; } }
    /// Moorings at the jetty: position and heading.
    public static readonly Dictionary<string, Vector4> Moor = new Dictionary<string, Vector4> { { "lancha", new Vector4(-201.0f, 0, -334, 178) }, { "jet", new Vector4(-195.4f, 0, -333, 180) }, { "caiaque", new Vector4(-200.5f, 0, -341.5f, 182) } };
    static readonly Dictionary<string, Boat> fleet = new Dictionary<string, Boat>();
    public static Boat Fleet(string k) { Boat b; return fleet.TryGetValue(k, out b) && b ? b : null; }
    /// Dalva's three boats lie at the jetty whenever nobody has them.
    public static void Home(string k) { var m = Moor[k]; var b = Fleet(k); var at = new Vector3(m.x, 0, m.z); if (!b) { b = Boat.Make(k, at, m.w); fleet[k] = b; } else { if (Ridden == b) Game.I.player.Unboard(); b.Put(at, m.w); } b.hired = false; b.may = null; b.drag = 1; b.hits = 0; b.onHit = null; }
    public static void Register()
    {
        SaveGame.Register("barcos", Save, Load); Region.Get("trapiche").Do(() => { foreach (var k in Moor.Keys.ToArray()) if (!Fleet(k)) Home(k); }); new GameObject("Boats").AddComponent<BoatClock>(); Services.Add("dalva", "Quero alugar um barco", () => Game.I.Open(new HirePanel()));
    }
    public static bool Hire(string k)
    {
        var s = Boat.Get(k); if (Hired) { Game.I.Say("Você já está com um barco meu. Um de cada vez, capitã.", UI.Yellow); return false; } var b = Fleet(k); if (!b) { Home(k); b = Fleet(k); } if (b.may != null) { Game.I.Say("Esse está em serviço agora.", UI.Yellow); return false; } if (!Game.I.Pay(s.price, "Aluguel: " + s.name)) return false; b.hired = true; until = Now + Hours; warned = false; StoryBus.Fire("boat_hire:" + k, s.price); Game.I.Say(s.name + " por " + Hours + " horas. Está amarrado no trapiche, com o tanque cheio.", UI.Green); return true;
    }
    public static void GiveBack() { var b = Hired; if (!b) return; string k = b.spec.kind; Home(k); StoryBus.Fire("boat_back:" + k); }
    public static void Clock()
    {
        Tidy();
        if (!Hired) return; float l = Left; if (l < .7f && !warned) { warned = true; Game.I.Say("O aluguel do barco acaba em " + Mathf.CeilToInt(l * 60) + " minutos do jogo. Se passar, a Dalva cobra mais uma rodada.", UI.Yellow); } if (l > 0) return;
        var b = Hired; float price = b.spec.price; if (!Creative.On && Game.I.money < price) { var p = Game.I.player; bool on = Ridden == b; GiveBack(); if (on || p.Swimming) { Game.I.fade = 1; p.Teleport(new Vector3(AguaMapa.JX, AguaMapa.Deck + .1f, -316), 180); } Game.I.Speak("Dalva", "Acabou o tempo e acabou o dinheiro. Eu reboquei vocês dois. O barco reclamou menos.", Cast.Face("dalva")); return; }
        Game.I.Pay(price, "Aluguel: " + b.Name + " (mais " + Hours + " horas)"); until = Now + Hours; warned = false; Game.I.Say("Mais " + Hours + " horas de barco na conta. Devolva para a Dalva quando quiser.", UI.Yellow);
    }
    // ---- boats that belong to a mission: they stay as long as she might still need them
    static readonly Dictionary<string, Boat> lent = new Dictionary<string, Boat>(); static readonly HashSet<string> done = new HashSet<string>();
    public static Boat Lend(string key, string kind, Vector3 at, float yaw, string col = null, string name = null)
    {
        Boat b; done.Remove(key); if (lent.TryGetValue(key, out b) && b) { if (Ridden != b && (b.transform.position - Game.I.player.transform.position).sqrMagnitude > 900) b.Put(at, yaw); return b; }
        var p = Game.I.player; if (p && !p.Driving && p.transform.position.z < -360) { var q = p.transform.position; for (int i = 0; i < 16; i++) { var o = q + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * (4 + i / 4 * 5); if (Agua.Depth(o) > 1 && !Physics.CheckSphere(new Vector3(o.x, Land.Sea + .4f, o.z), 2.4f, 1, QueryTriggerInteraction.Ignore)) { at = o; break; } } } /* loaded far out at sea: the boat is with her */
        b = Boat.Make(kind, at, yaw, col, name); b.may = _ => true; lent[key] = b; return b;
    }
    public static Boat Lent(string key) { Boat b; return lent.TryGetValue(key, out b) && b ? b : null; } public static void Return(string key) { if (lent.ContainsKey(key)) done.Add(key); }
    static void Tidy() { if (done.Count == 0) return; string gone = null; var p = Game.I.player.transform.position; foreach (var k in done) { Boat b; if (!lent.TryGetValue(k, out b) || !b) { gone = k; break; } if (b.manned || AguaMapa.Isle(p.x, p.z) > -2 || Game.I.player.Swimming || (b.transform.position - p).sqrMagnitude < 110 * 110) continue; UnityEngine.Object.Destroy(b.gameObject); gone = k; break; } if (gone != null) { done.Remove(gone); lent.Remove(gone); } }
    /// No boat at hand on an island: somebody comes for her.
    public static void Lift() { var p = Game.I.player; float fee = Mathf.Min(40, Mathf.Floor(Game.I.money)); if (fee > 0 && !Creative.On) Game.I.Pay(fee, "Carona de barco"); Game.I.fade = 1; p.Teleport(new Vector3(AguaMapa.JX, AguaMapa.Deck + .1f, -316), 0); if (Hired) { string k = Hired.spec.kind; var m = Moor[k]; Hired.Put(new Vector3(m.x, 0, m.z), m.w); } Game.I.Speak("Dalva", "Carona saindo! Barco se amarra com nó, viu? Nó. Não com esperança.", Cast.Face("dalva")); }

    // kind|x|z|yaw|until
    static string Save() { var b = Hired; if (!b) return ""; var p = b.transform.position; return string.Join("|", new[] { b.spec.kind, p.x.ToString("F1", Inv), p.z.ToString("F1", Inv), b.yaw.ToString("F0", Inv), until.ToString("F2", Inv) }); } static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    static void Load(string s)
    {
        if (Ridden) Game.I.player.Unboard(true); foreach (var k in fleet.Keys.ToArray()) if (Fleet(k)) Home(k); until = 0; if (string.IsNullOrEmpty(s)) return; var q = s.Split('|'); if (q.Length < 5) return; if (!Fleet(q[0])) Home(q[0]); var b = Fleet(q[0]); b.Put(new Vector3(float.Parse(q[1], Inv), 0, float.Parse(q[2], Inv)), float.Parse(q[3], Inv)); b.hired = true; until = float.Parse(q[4], Inv); warned = false;
    }
}
public class BoatClock : MonoBehaviour { float t; void Update() { if ((t -= Time.deltaTime) > 0 || !Game.I || Game.I.title || Game.I.paused || Game.I.panel != null) return; t = .5f; Boats.Clock(); } }

/// Dalva's price list: three boats on a chalk board.
public class HirePanel : IPanel
{
    readonly float t0 = Time.unscaledTime; public void OnClose() { } static readonly string[] say = { "Banco macio, volante e motor de 40. Anda muito e bebe do meu tanque.", "Rápido e molhado. Sem acelerar, ele não vira.", "Motorzinho de 5. Devagar e sempre, até no mangue." }, ic = { "directions_boat", "bolt", "kayaking" };
    public void Draw()
    {
        var r = new Rect(460, 210, 1000, 640); UI.Panel(r); UI.T(new Rect(r.x + 44, r.y + 28, 700, 56), "Barcos da Dalva", UI.H2, 40); UI.T(new Rect(r.x + 44, r.y + 84, 860, 36), "Preço por " + Boats.Hours + " horas do jogo, combustível incluído. Se passar da hora, começa outra rodada.", UI.Small, 21); if (UI.Close(r)) { Game.I.Close(); return; } var h = Boats.Hired;
        for (int i = 0; i < 3; i++) { var s = Boat.Specs[i]; var q = new Rect(r.x + 40, r.y + 140 + i * 138, 920, 122); UI.Slot(q); UI.Icon(new Rect(q.x + 22, q.y + 28, 64, 64), ic[i], UI.Yellow, 58); UI.T(new Rect(q.x + 108, q.y + 14, 460, 40), s.name, UI.H3, 28); UI.T(new Rect(q.x + 108, q.y + 54, 500, 60), say[i], UI.Small, 20); UI.T(new Rect(q.x + 600, q.y + 10, 290, 40), Game.Brl(s.price), UI.Bold, 26, TextAnchor.MiddleCenter, UI.Green); if (h && h.spec == s) { if (UI.Button(new Rect(q.x + 620, q.y + 54, 260, 54), "Devolver", false, true, "check")) { Boats.GiveBack(); Game.I.Close(); Game.I.Say("Devolvido. A Dalva conferiu tudo, até embaixo do banco.", UI.Green); return; } } else if (UI.Button(new Rect(q.x + 620, q.y + 54, 260, 54), "Alugar", true, !h, "key")) { if (Boats.Hire(s.kind)) Game.I.Close(); return; } }
        UI.T(new Rect(r.x + 44, r.y + 566, 900, 40), h ? "Com você: " + h.Name.ToLower() + ", faltam " + Mathf.Max(0, Boats.Left).ToString("F1") + " h" : "Colete no corpo, chave na mão, juízo por sua conta.", UI.Small, 21);
    }
}
