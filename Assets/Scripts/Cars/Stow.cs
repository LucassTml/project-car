using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Loose things ride in cars: put them in by hand at the passenger door, the boot or the bed, take them out from a list.
/// Also the end of vanishing things: whatever comes to rest inside the bodywork is put on the seat (own car) or beside the car (any other).
public class Stow : MonoBehaviour
{
    class In { public Carryable it; public Car car; public Vector3 a, b, last; public Quaternion qa, qb; public float k; public int n; public string copy; }
    static readonly List<In> all = new List<In>(); readonly List<Door> doors = new List<Door>(); float t, watch; readonly Dictionary<Carryable, float> rest = new Dictionary<Carryable, float>(); static readonly List<Carryable> gone = new List<Carryable>();
    public static bool Is(Carryable c) { return c && c.stowed; }
    public static List<Carryable> Of(Car c) { return all.Where(x => x.car == c && x.it).Select(x => x.it).ToList(); }
    static bool Open(Car c) { return c.def.body == "pickup" || c.def.id == "c20" || c.def.id == "kombipk"; } static bool Van(Car c) { return c.def.kind == Kind.Van && !Open(c); }
    public static int Room(Car c) { return c.Moto ? c.def.mass < 80 ? 1 : 2 : Open(c) ? 14 : Van(c) ? 18 : 9; }
    static int Count(Car c) { int n = 0; foreach (var x in all) if (x.car == c && x.it) n++; return n; }
    /// null = fits, "" = not a place for things, otherwise why not.
    public static string Why(Car c, Carryable it)
    {
        if (!c || !it || it is CargoItem || !c.owned || c.def.id == TowRig.Id || TowRig.Carrying(c)) return ""; if (c.driver || Mathf.Abs(c.speed) > .5f || c.Flipped || c.lifted) return ""; float m = it.rb ? it.rb.mass : 1; if (c.Moto && m > 12) return "Pesado demais para a moto"; if (Count(c) >= Room(c)) return "Não cabe mais nada " + Haul.In(c); return null;
    }

    // ---------- where things lie (car space)
    static Vector3 Place(Car c, int n)
    {
        var s = c.SeatPos(1); if (c.Moto) return new Vector3(0, s.y + .05f + n * .2f, s.z - .40f); if (Open(c)) { float z0 = c.def.prof[8] - .35f, z1 = -c.def.len / 2 + .35f; int r = n % 6 / 2, l = n / 6; return new Vector3(n % 2 == 0 ? -.34f : .34f, .66f + (c.def.wr - .29f) + (c.def.id == "kombipk" ? .32f : 0) + l * .26f, Mathf.Lerp(z0, z1, r / 2f)); }
        if (Van(c)) { if (n == 0) return s + new Vector3(0, .05f, .04f); n--; int r = n % 6 / 2, l = n / 6; float zb = c.def.rear ? -c.def.wb / 2 + .25f : -c.def.len / 2 + .45f; return new Vector3(n % 2 == 0 ? .36f : -.36f, s.y - .10f + l * .30f, Mathf.Lerp(s.z - .95f, zb, r / 2f)); }
        if (n == 0) return s + new Vector3(0, .05f, .04f); if (n < 4) return new Vector3((n - 2) * .36f, s.y + .06f, s.z - .80f); n -= 4; float bz = c.def.rear ? c.def.len / 2 - .62f : -c.def.len / 2 + .48f; if (c.def.body == "roadster" || c.def.body == "sport" || c.def.body == "gt") bz += c.def.rear ? -.05f : .06f; return new Vector3((n % 3 - 1) * .34f, .52f + (c.def.wr - .29f) + n / 3 * .14f, bz);
    }
    static int Free(Car c) { for (int n = 0; ; n++) if (!all.Any(x => x.car == c && x.it && x.n == n)) return n; }
    static void Fix(Carryable it, bool on) { it.stowed = on; foreach (var k in it.GetComponentsInChildren<Collider>()) k.enabled = !on; if (it.rb) { if (on && !it.rb.isKinematic) it.rb.linearVelocity = it.rb.angularVelocity = Vector3.zero; it.rb.isKinematic = on; it.rb.interpolation = RigidbodyInterpolation.None; } }
    public static void Put(Carryable it, Car c, bool quick = false, bool quiet = false)
    {
        if (!it || !c || it.stowed) return; it.held = false; Fix(it, true); it.transform.SetParent(c.transform, true); var x = new In { it = it, car = c, n = Free(c), a = it.transform.localPosition, qa = it.transform.localRotation, k = quick ? 1 : 0, copy = SaveGame.ItemText(it), last = c.transform.position }; x.b = Place(c, x.n); var bc = it.GetComponent<BoxCollider>(); if (bc) x.b.y -= bc.center.y - bc.size.y / 2; x.qb = Quaternion.Euler(0, (x.n * 37) % 50 - 25, 0); all.Add(x); if (quick) { it.transform.localPosition = x.b; it.transform.localRotation = x.qb; } else Sfx.At("pickup", c.transform.position, .8f, .9f); if (!quiet) StoryBus.Fire("stow:" + c.def.id, Count(c));
    }
    /// Out of the car, still loose in the air: the caller puts it in the hand or on the ground.
    public static void Take(Carryable it) { var x = all.Find(q => q.it == it); if (x == null) return; all.Remove(x); it.transform.SetParent(null, true); it.transform.localScale = Vector3.one; Fix(it, false); }
    public static void Hand(Carryable it) { var p = Game.I.player; if (p.held || !it) return; Take(it); p.Pick(it); }
    /// Everything out and beside the car (sold, traded in).
    public static void Empty(Car c) { int i = 0; foreach (var it in Of(c)) { Take(it); it.transform.position = PartWatch.Bench + new Vector3(i % 5 * .3f, .1f + i / 5 * .25f, 0); i++; } if (i > 0) Game.I.Say(i == 1 ? "O que estava no carro ficou na bancada da oficina." : "As " + i + " coisas que estavam no carro ficaram na bancada da oficina.", UI.Yellow); }

    // ---------- the places to press E at
    public class Door : Zone { public Car car; public bool back; }
    public static bool Any(Car c) { return Count(c) > 0; }
    /// The list of what is inside; a single thing goes straight into the hand.
    public static void Show(Car c) { var l = Of(c); if (l.Count == 1) Hand(l[0]); else if (l.Count > 1) Game.I.Open(new StowPanel(c)); }
    public static string List(Car c) { int n = Count(c); return n == 0 ? null : "[E] Ver o que está " + Haul.In(c) + "  (" + n + ")"; }
    void Doors()
    {
        var p = Game.I.player; doors.RemoveAll(d => !d || !d.car); foreach (var c in Car.All)
        {
            bool want = c && c.owned && c.isActiveAndEnabled && !c.driver && c.def.id != TowRig.Id && (c.transform.position - p.transform.position).sqrMagnitude < 81; bool has = doors.Any(d => d.car == c); if (want == has) continue; if (!want) { foreach (var d in doors) if (d.car == c) Destroy(d.gameObject); doors.RemoveAll(d => d.car == c); continue; }
            float up = (c.def.wr - .29f) * 2; if (c.Moto) { Make(c, new Vector3(0, c.SeatPos(0).y + .05f, c.SeatPos(0).z - .46f), new Vector3(.32f, .28f, .32f), true); continue; }
            Make(c, new Vector3(c.def.wid / 2 + .06f, .95f + up, c.SeatPos(1).z), new Vector3(.24f, .55f, .62f), false); if (Van(c)) { Make(c, new Vector3(c.def.wid / 2 + .16f, 1.05f + up, c.SeatPos(1).z - 1.25f), new Vector3(.36f, .9f, 1), true); if (c.def.rear) continue; } float s = c.def.rear && !Open(c) ? 1 : -1; Make(c, new Vector3(0, (c.def.id == "kombipk" ? 1.32f : Open(c) ? 1.02f : .72f) + up, s * (c.def.len / 2 + (c.def.id == "kombipk" ? .12f : .05f))), new Vector3(Mathf.Min(c.def.wid * .8f, 1.3f), Open(c) ? .5f : .3f, .3f), true);
        }
    }
    void Make(Car c, Vector3 at, Vector3 size, bool back)
    {
        var g = Kit.Trigger(c.transform, at, size, "stow").gameObject; g.layer = 11; var z = g.AddComponent<Door>(); z.car = c; z.back = back; z.prompt = () => { var h = Game.I.player.held; if (h) { var w = Why(c, h); return w == "" ? null : w ?? "[E] Guardar " + Haul.In(c) + ":  " + h.Title; } return back || c.Moto ? List(c) : null; };
        z.use = p => { if (p.held) { var h = p.held; if (Why(c, h) != null) { Sfx.Play("error", .5f); return; } p.Release(); Put(h, c); return; } Show(c); }; doors.Add(z);
    }

    // ---------- nothing disappears inside a car any more
    /// Height of the outside at this place of the car (car space): anything lower is hidden inside.
    static float Top(Car c, float z) { var q = c.def.prof; if (c.Moto) return .3f; if (z > q[5]) return Mathf.Lerp(q[1], q[0], Mathf.InverseLerp(q[5], c.def.len / 2, z)); if (z < q[8]) return Open(c) ? q[4] + .25f : Mathf.Lerp(q[3], q[4], Mathf.InverseLerp(q[8], -c.def.len / 2, z)); return c.def.hgt; }
    static Car Swallowed(Vector3 p) { foreach (var c in Car.All) { if (!c || !c.isActiveAndEnabled || c.Moto || c.lifted) continue; var q = c.transform.InverseTransformPoint(p); if (Mathf.Abs(q.x) > c.def.wid / 2 - .04f || Mathf.Abs(q.z) > c.def.len / 2 - .04f || q.y < .26f || q.y > Top(c, q.z) + .05f) continue; if (c.hoodOpen && (c.def.rear ? q.z < c.def.prof[8] : q.z > c.def.prof[5]) && q.y > .5f) continue; return c; } return null; }
    /// Lying on the ground right under a car that stands on its wheels: nobody finds that again.
    static Car Under(Vector3 p) { foreach (var c in Car.All) { if (!c || !c.isActiveAndEnabled || c.Moto || c.lifted || c.LiftNow > .01f || !c.AllWheels) continue; var q = c.transform.InverseTransformPoint(p); if (Mathf.Abs(q.x) < c.def.wid / 2 - .1f && Mathf.Abs(q.z) < c.def.len / 2 - .1f && q.y > -.3f && q.y <= .26f) return c; } return null; }
    void Watch()
    {
        foreach (var it in PartWatch.All)
        {
            if (!it || it.held || it.stowed || it is CargoItem || !it.rb || !it.gameObject.activeInHierarchy) { continue; } if (it is PartItem && ((PartItem)it).slot != null || it.transform.parent && it.GetComponentInParent<Car>()) continue; if (it.rb.linearVelocity.sqrMagnitude > .5f) { rest.Remove(it); continue; }
            var bc = it.GetComponent<BoxCollider>(); var mid = bc ? it.transform.TransformPoint(bc.center) : it.transform.position; var c = Swallowed(mid); bool under = false; if (!c) { c = Under(mid); under = c; } if (!c) { rest.Remove(it); continue; } float w; rest.TryGetValue(it, out w); rest[it] = w += .5f; if (w < (under ? 2.5f : 1)) continue; rest.Remove(it); string n = it is PartItem ? ((PartItem)it).def.name : it.Title;
            if (!under && Why(c, it) == null) { Put(it, c); Game.I.Say(n + " caiu dentro do carro. Está guardado " + Haul.In(c) + ".", UI.Yellow); }
            else { Vector3 e; Girl.InCar(c.transform.TransformPoint(new Vector3(c.transform.InverseTransformPoint(mid).x, .1f, c.transform.InverseTransformPoint(mid).z)), .45f, out e); RaycastHit h; e.y = Physics.Raycast(new Vector3(e.x, c.transform.position.y + 1.5f, e.z), Vector3.down, out h, 4, 1, QueryTriggerInteraction.Ignore) ? h.point.y + .15f : c.transform.position.y + .2f; it.rb.linearVelocity = it.rb.angularVelocity = Vector3.zero; it.transform.position = e; Game.I.Say(n + (under ? " rolou para baixo do carro. Puxei para o lado." : " escorregou para o lado do carro."), UI.Yellow); PartWatch.Dropped(it); }
            return;
        }
    }
    void Update()
    {
        var g = Game.I; if (!g || g.title || !g.player) return; float dt = Time.deltaTime; for (int i = all.Count - 1; i >= 0; i--)
        {
            var x = all[i]; if (!x.car) { all.RemoveAt(i); if (!x.it && !Boot.Ready) continue; if (!x.it) { var n = SaveGame.ItemFrom(x.copy, x.last + Vector3.up * .3f); if (n) PartWatch.Dropped(n); } else Fix(x.it, false); continue; } if (!x.it) { all.RemoveAt(i); continue; } x.last = x.car.transform.position; if (x.k >= 1) continue;
            x.k = Mathf.Min(1, x.k + dt / .4f); float u = Mathf.SmoothStep(0, 1, x.k); x.it.transform.localPosition = Vector3.Lerp(x.a, x.b, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * .22f; x.it.transform.localRotation = Quaternion.Slerp(x.qa, x.qb, u); if (x.k >= 1) Sfx.At("dropsoft", x.it.transform.position, .5f);
        }
        if ((t -= dt) < 0) { t = .35f; Doors(); } if ((watch -= dt) < 0) { watch = .5f; if (Time.timeSinceLevelLoad > 4) Watch(); }
    }
    void OnDestroy() { all.Clear(); }
}

/// What is in the car, to take out one by one.
public class StowPanel : IPanel
{
    readonly Car c; Vector2 sc; public StowPanel(Car car) { c = car; } public void OnClose() { }
    public void Draw()
    {
        var l = c ? Stow.Of(c) : null; if (l == null || l.Count == 0) { Game.I.Close(); return; } var r = new Rect(560, 180, 800, 700); UI.CreamPanel(r); UI.T(new Rect(r.x + 50, r.y + 28, 620, 56), "Dentro " + Haul.Of(c), UI.PaperH, 36); UI.T(new Rect(r.x + 50, r.y + 80, 700, 34), l.Count + " de " + Stow.Room(c) + " lugares ocupados", UI.PaperS, 20); if (UI.Close(r)) { Game.I.Close(); return; }
        var v = new Rect(r.x + 40, r.y + 124, 720, r.height - 160); sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, 690, l.Count * 74)); for (int i = 0; i < l.Count; i++) { var q = new Rect(0, i * 74, 690, 66); UI.Chip(q, new Color(1, 1, 1, .65f), 16); UI.L(new Rect(q.x + 20, q.y + 18, 460, 40), l[i].Title.Replace("e5daed", "8a6a80"), UI.PaperS); if (UI.Button(new Rect(q.xMax - 186, q.y + 9, 172, 48), "Pegar", true, true)) { var it = l[i]; Game.I.Close(); Stow.Hand(it); break; } } GUI.EndScrollView();
    }
}
