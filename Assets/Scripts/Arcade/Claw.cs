using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Claw machine with real rigid bodies. Aim with WASD, drop with space; how centred the grab is decides how firmly the claw holds.
[DefaultExecutionOrder(200)]
public class Claw : Seat
{
    class Item { public Transform t; public Rigidbody rb; public string id; public float r; } readonly List<Item> items = new List<Item>(); Transform tr, head, cable; readonly Transform[] prong = new Transform[3]; readonly Quaternion[] prong0 = new Quaternion[3]; Vector3 pos; float open = 1, down, clock; int st; Item grab; float slip; bool plush, side, solid; AudioSource motor; int day = -1; string note; float noteT; public static readonly List<Claw> All = new List<Claw>(); public static bool Bot; Vector3 botAt; Near near;
    const float Floor = .868f, Top = 1.70f; static readonly Vector3 Chute = new Vector3(.365f, 0, .33f); public const int Price = 3; public static readonly string[] Chibis = { "chibi_hana", "chibi_mika", "chibi_sakura", "chibi_luna", "chibi_yuki", "chibi_bia" };
    public static Claw Build(Transform stat, Transform dyn, Vector3 at, float yaw, bool plush, Near near)
    {
        Kit.Model("Models/fun/claw", stat, at, yaw); var d = Kit.Node(dyn, at, "claw", new Vector3(0, yaw, 0)); var c = d.AddComponent<Claw>(); All.Add(c); c.tr = d.transform; c.plush = plush; c.near = near; var h = Kit.Model("Models/fun/clawhead", d.transform, Vector3.zero); c.head = h.transform; for (int i = 0; i < 3; i++) { c.prong[i] = Kit.Part(h, "prong" + i); if (c.prong[i]) c.prong0[i] = c.prong[i].localRotation; } c.cable = Kit.Cyl(d.transform, Vector3.zero, .008f, 1, Kit.Mat(Kit.Hex("2a2830"), .4f), null, false, 8).transform; Kit.Box(c.head, new Vector3(0, .03f, 0), new Vector3(.02f, .06f, .02f), Kit.Mat(Kit.Hex("c8ccd6"), .7f, .8f), false);
        // walls for the prizes; the hole is the chute
        System.Action<Vector3, Vector3> W = (p, s) => { var b = Kit.Node(d.transform, p, "wall").AddComponent<BoxCollider>(); b.size = s; }; W(new Vector3(-.135f, Floor - .1f, 0), new Vector3(.75f, .2f, .92f)); W(new Vector3(.37f, Floor - .1f, -.125f), new Vector3(.28f, .2f, .67f)); W(new Vector3(0, .35f, 0), new Vector3(1.1f, .55f, 1)); foreach (int q in new[] { -1, 1 }) { W(new Vector3(q * .56f, 1.4f, 0), new Vector3(.1f, 1.2f, 1)); W(new Vector3(0, 1.4f, q * .52f), new Vector3(1.1f, 1.2f, .1f)); } W(new Vector3(.23f, .92f, .33f), new Vector3(.014f, .14f, .26f)); W(new Vector3(.365f, .92f, .21f), new Vector3(.28f, .14f, .014f)); W(new Vector3(0, .8f, .6f), new Vector3(1, .08f, .24f));
        var hit = Kit.Trigger(d.transform, new Vector3(0, 1.05f, .15f), new Vector3(1.15f, 2, 1.2f), "hit").gameObject; Simple.On(hit, () => "[E] Jogar na garra: " + (plush ? "pelúcias" : "bonequinhas") + "  (R$ " + Price + ")", _ => c.Sit()); c.motor = Sfx.Loop("hiss", d.transform, new Vector3(0, 1.8f, 0), 0, 9); c.motor.pitch = .28f; c.pos = new Vector3(0, Top, 0); c.Fill(); return c;
    }
    void Fill()
    {
        foreach (var i in items) if (i.t) Destroy(i.t.gameObject); items.Clear(); day = Game.I.day; int n = plush ? 9 : 15; for (int i = 0; i < n; i++)
        {
            var o = Kit.Node(tr, new Vector3(-.32f + i % 4 * .19f, Floor + .12f + i / 4 * .17f, -.3f + i % 3 * .2f), "prize"); var it = new Item { t = o.transform }; if (plush) { bool dog = i % 2 == 1; it.id = dog ? "dogplush" : "plush"; Kit.Model("Models/fun/" + it.id, o.transform, new Vector3(0, -.095f, 0), Random.Range(0, 360), .205f); var c = o.AddComponent<CapsuleCollider>(); c.radius = .062f; c.height = .19f; it.r = .07f; } else { it.id = Chibis[i % 6]; Chibi.Make(it.id, o.transform, new Vector3(0, -.066f, 0), .60f, Random.Range(0, 360)); Kit.MeshObj(o.transform, Kit.Lathe("caps_b", new[] { new Vector2(0, -.082f), new Vector2(.045f, -.068f), new Vector2(.072f, -.04f), new Vector2(.082f, 0), new Vector2(.079f, 0) }, 20, true), Kit.Mat(Kit.Hex(new[] { "ff6fae", "40b8ff", "ffd040", "50d880", "b070ff" }[i % 5]), .8f), Vector3.zero); Kit.MeshObj(o.transform, Kit.Lathe("caps_t", new[] { new Vector2(.082f, 0), new Vector2(.072f, .04f), new Vector2(.045f, .068f), new Vector2(0, .082f) }, 20, true), Kit.Glass(new Color(.9f, .95f, 1, .22f)), Vector3.zero); o.AddComponent<SphereCollider>().radius = .082f; it.r = .08f; }
            foreach (var r in o.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; it.rb = o.AddComponent<Rigidbody>(); it.rb.mass = .15f; it.rb.angularDamping = .8f; it.rb.linearDamping = .2f; it.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; items.Add(it);
        }
    }
    void Freeze(bool f) { foreach (var i in items) if (i.t && i != grab) i.rb.isKinematic = f; }
    protected override void OnSit() { sway = 9; st = 0; if (day != Game.I.day || items.Count < (plush ? 4 : 7)) Fill(); Freeze(false); }
    protected override void OnLeave() { if (st > 0) { StopAllCoroutines(); if (grab != null) { grab.rb.isKinematic = false; grab = null; } st = 0; } pos = new Vector3(0, Top, 0); down = 0; motor.volume = 0; }
    float freezeT = 3; protected override void View() { eye = tr.TransformPoint(side ? new Vector3(-1.45f, 1.62f, .35f) : new Vector3(0, 1.66f, 1.62f)); look = tr.TransformPoint(side ? new Vector3(0, 1.22f, 0) : new Vector3(0, 1.24f, 0)); fov = side ? 46 : 46; }
    void Update()
    {
        if (!Seated) { if (freezeT > 0 && near.Is) { freezeT -= Time.deltaTime; if (freezeT <= 0) Freeze(true); } if (!near.Is) return; } else freezeT = 2; float dt = Time.deltaTime;
        if (st == 1) { var v = new Vector2((Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0), (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0)); if (Bot) { var d = botAt - pos; v = new Vector2(Mathf.Clamp(-d.x * 12, -1, 1), Mathf.Clamp(-d.z * 12, -1, 1)); } var mv = side ? new Vector3(v.y, 0, -v.x) : new Vector3(-v.x, 0, -v.y); pos += mv * dt * .33f; pos.x = Mathf.Clamp(pos.x, -.42f, .42f); pos.z = Mathf.Clamp(pos.z, -.36f, .36f); motor.volume = Mathf.Lerp(motor.volume, mv.sqrMagnitude > .01f ? .25f : 0, dt * 9); clock -= dt; if (clock <= 0 || Input.GetKeyDown(KeyCode.Space) || Bot && (botAt - pos).magnitude < .02f || Bot && clock < 6) StartCoroutine(Drop()); }
        else if (st == 0 && Seated && (Input.GetKeyDown(KeyCode.Space) || Bot && (botT += dt) > 1)) { botT = 0; Coin(); } if (Seated && Input.GetKeyDown(KeyCode.Q)) side = !side;
        float sw = Mathf.Sin(Time.time * 3) * .4f; head.localPosition = pos + Vector3.down * down; head.localRotation = Quaternion.Euler(sw, 0, sw * .7f); cable.localPosition = new Vector3(pos.x, (1.84f + head.localPosition.y) / 2, pos.z); cable.localScale = new Vector3(.006f, 1.84f - head.localPosition.y, .006f); for (int i = 0; i < 3; i++) if (prong[i]) prong[i].localRotation = prong0[i] * Quaternion.Euler(0, 0, 0) * Quaternion.AngleAxis(open * 34 - 6, Vector3.forward);
        if (grab != null) { grab.t.position = Vector3.Lerp(grab.t.position, head.TransformPoint(new Vector3(0, -.19f, 0)), dt * 18); }
        if (Seated) for (int i = 0; i < items.Count; i++) if (items[i].t && items[i].t.localPosition.y < .74f && items[i] != grab) { var it = items[i]; items.RemoveAt(i--); if (it.t.localPosition.x > .2f) Win(it); else Destroy(it.t.gameObject); }
    }
    float botT; void Coin() { if (!Game.I.Pay(Price, "Máquina da garra")) return; Sfx.Play("coin"); st = 1; clock = 18; open = 1; if (items.Count > 0) { var it = items[Random.Range(0, items.Count)]; botAt = it.t.localPosition; foreach (var q in items) if (q.t.localPosition.y > botAt.y) botAt = q.t.localPosition; botAt.y = pos.y; } }
    IEnumerator Drop()
    {
        st = 2; motor.volume = .3f; Sfx.Play("tick"); float max = Top - Floor - .20f; while (down < max) { down += Time.deltaTime * .42f; var tip = pos + Vector3.down * (down + .15f); bool touch = false; foreach (var i in items) { var d = i.t.localPosition - tip; if (d.y > -.015f && new Vector2(d.x, d.z).magnitude < .06f) touch = true; } if (touch) break; yield return null; }
        motor.volume = 0; yield return new WaitForSeconds(.25f); Item best = null; float bd = .115f; var c = pos + Vector3.down * (down + .16f); foreach (var i in items) { var d = i.t.localPosition - c; float q = new Vector2(d.x, d.z).magnitude; if (q < bd && Mathf.Abs(d.y) < .12f) { bd = q; best = i; } } for (float t = 0; t < 1; t += Time.deltaTime * 3) { open = 1 - t * (best != null ? .62f : .9f); yield return null; } Sfx.Play("clunk", .4f);
        slip = 99; if (best != null) { float hold = Mathf.Lerp(.95f, .12f, bd / .115f); grab = best; best.rb.isKinematic = true; if (Random.value > hold) slip = Random.Range(.35f, 2.6f); } motor.volume = .3f; float el = 0; System.Func<bool> Slip = () => { el += Time.deltaTime; if (grab != null && el > slip) { Release(); Note("Escapou! Quase..."); Sfx.Play("lose", .5f); return true; } return false; };
        while (down > 0) { down = Mathf.Max(0, down - Time.deltaTime * .36f); Slip(); yield return null; } var to = new Vector3(Chute.x, Top, Chute.z); while ((pos - to).magnitude > .01f) { pos = Vector3.MoveTowards(pos, to, Time.deltaTime * .36f); Slip(); yield return null; } motor.volume = 0; yield return new WaitForSeconds(.3f); bool had = grab != null; Release(); for (float t = 0; t < 1; t += Time.deltaTime * 4) { open = Mathf.Max(open, t); yield return null; } open = 1; Sfx.Play("clunk", .3f); yield return new WaitForSeconds(had ? 1 : .3f); if (!had && slip > 90) Note("Não pegou nada. Tenta mirar bem no meio!");
        to = new Vector3(0, Top, 0); while ((pos - to).magnitude > .01f) { pos = Vector3.MoveTowards(pos, to, Time.deltaTime * .5f); yield return null; } st = 0;
    }
    void Release() { if (grab == null) return; grab.rb.isKinematic = false; grab.rb.linearVelocity = Vector3.down * .2f; grab = null; open = 1; }
    void Note(string s) { note = s; noteT = Time.time + 3.5f; }
    void Win(Item it)
    {
        Destroy(it.t.gameObject, .4f); Sfx.Play("win"); StoryBus.Fire("claw_win:" + it.id, 1); if (plush) { Toy.Spawn(it.id, transform.TransformPoint(new Vector3(.3f, .25f, .95f))); Note("Você ganhou uma pelúcia! Ela está na portinha."); } else if (Game.I.collected.Add(it.id)) Note("Bonequinha nova para a coleção: " + it.id.Substring(6, 1).ToUpper() + it.id.Substring(7) + "!"); else { ArcadeSave.AddTickets(20); Note("Repetida! Trocada por 20 tíquetes."); }
    }
    void LateUpdate() { SeatCam(); }
    protected override void Overlay() { if (note != null && Time.time < noteT) { float w = TextW(note, 32) + 64; PillAt(new Rect(960 - w / 2, 906, w, 62), note, 32, Ink, UI.Yellow); } if (st == 1) { Hint("[WASD] Mirar"); Hint("[Espaço] Descer a garra  •  " + Mathf.CeilToInt(clock) + "s", () => StartCoroutine(Drop()), true); } else if (st == 0) Hint("[Espaço] Jogar  •  R$ " + Price, Coin, true); Hint(side ? "[Q] Ver de frente" : "[Q] Ver de lado", () => side = !side); Hint("[E] Sair", Leave); }
}

/// A decoration the player owns: pick it up with [E], put it down anywhere with [G]. Positions are saved.
public class Toy : MonoBehaviour
{
    [System.Serializable] class ST { public string id; public Vector3 p, r; } [System.Serializable] class Data { public List<ST> l = new List<ST>(); } static readonly List<Toy> all = new List<Toy>(); public string id; Rigidbody rb; static Toy held; int at;
    public static readonly Dictionary<string, string> Names = new Dictionary<string, string> { { "plush", "Capi de pelúcia" }, { "dogplush", "Caramelo de pelúcia" }, { "goldcapy", "Mini Capi dourada" }, { "lava", "Luminária de lava" }, { "neonheart", "Coração de neon" }, { "minicab", "Mini fliperama" }, { "cone", "Cone de estimação" } };
    public static void Reg() { SaveGame.Register("toys", () => { var d = new Data(); foreach (var t in all) if (t) d.l.Add(new ST { id = t.id, p = t.transform.position, r = t.transform.eulerAngles }); return JsonUtility.ToJson(d); }, j => { foreach (var t in all.ToArray()) if (t) Destroy(t.gameObject); all.Clear(); held = null; if (!string.IsNullOrEmpty(j)) foreach (var s in JsonUtility.FromJson<Data>(j).l) { var t = Spawn(s.id, s.p); t.transform.eulerAngles = s.r; } }); }
    public static Toy Spawn(string id, Vector3 p)
    {
        var g = new GameObject("toy_" + id); g.transform.position = p; var o = g.transform; Vector3 s = new Vector3(.17f, .24f, .17f); switch (id)
        {
            case "plush": case "dogplush": Kit.Model("Models/fun/" + id, o, new Vector3(0, -.13f, 0), 0, .27f); break; case "goldcapy": Kit.Model("Models/fun/capy", o, new Vector3(0, -.09f, 0), 0, .17f); s = new Vector3(.12f, .19f, .13f); break;
            case "lava": Kit.Cone(o, new Vector3(0, -.09f, 0), .055f, .04f, .08f, Art.Gold); Kit.Cone(o, new Vector3(0, .03f, 0), .042f, .03f, .17f, Kit.Glow(Kit.Hex("ff5fa8"), 1.5f)); Kit.Cone(o, new Vector3(0, .13f, 0), .032f, .02f, .03f, Art.Gold); Kit.Lamp(o, Vector3.zero, Kit.Hex("ff6fae"), 2.2f, .9f); s = new Vector3(.11f, .28f, .11f); break;
            case "neonheart": Art.Text(o, Vector3.zero, "\u2665", .34f, Kit.Hex("ff6fb0")); Kit.Box(o, new Vector3(0, 0, -.02f), new Vector3(.3f, .28f, .02f), Kit.Mat(Art.Black, .5f), false); Kit.Lamp(o, new Vector3(0, 0, .1f), Kit.Hex("ff5fa8"), 2.4f, 1); s = new Vector3(.3f, .28f, .05f); break;
            case "minicab": Kit.Model("Models/fun/cab0", o, new Vector3(0, -.17f, 0), 0, .19f); Kit.Card(o, new Vector3(0, .07f, .015f), new Vector2(.1f, .075f), Kit.Glow(Kit.Hex("6fe8ff"), 1.1f), new Vector3(14, 180, 0)); s = new Vector3(.14f, .35f, .14f); break;
            default: Kit.Cone(o, new Vector3(0, .01f, 0), .07f, .015f, .22f, Kit.Mat(Kit.Hex("ff7a2a"), .4f)); Kit.Box(o, new Vector3(0, -.105f, 0), new Vector3(.18f, .015f, .18f), Kit.Mat(Kit.Hex("d8501e"), .4f), false); s = new Vector3(.17f, .23f, .17f); break;
        }
        var t = g.AddComponent<Toy>(); t.id = id; g.AddComponent<BoxCollider>().size = s; t.rb = g.AddComponent<Rigidbody>(); t.rb.mass = .4f; t.rb.angularDamping = 2; string n; Names.TryGetValue(id, out n); Simple.On(g, () => held ? null : "[E] Pegar " + (n ?? id), pl => { if (pl.held || held) return; held = t; t.at = Time.frameCount; t.rb.isKinematic = true; g.GetComponent<Collider>().enabled = false; Sfx.Play("pickup"); Game.I.Say("[G] colocar no lugar para onde você olha."); }); all.Add(t); return t;
    }
    void LateUpdate()
    {
        if (held != this || Game.I.Busy) return; var c = Game.I.player.cam.transform; transform.position = Vector3.Lerp(transform.position, c.position + c.forward * .75f + c.right * .22f - c.up * .24f, 1 - Mathf.Exp(-Time.deltaTime * 20)); transform.rotation = Quaternion.Euler(0, c.eulerAngles.y + 180, 0);
        if (Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.E) && Time.frameCount > at + 2) { held = null; RaycastHit h; float half = GetComponent<BoxCollider>().size.y / 2; if (Physics.Raycast(c.position, c.forward, out h, 2.6f, ~(1 << 2 | 1 << 9 | 1 << 11), QueryTriggerInteraction.Ignore) && h.normal.y > .5f) transform.position = h.point + Vector3.up * (half + .01f); GetComponent<Collider>().enabled = true; rb.isKinematic = false; rb.linearVelocity = Vector3.zero; Sfx.Play("drop", .6f); }
    }
    void Update() { if (transform.position.y < -8) transform.position = Layout.Arcade + new Vector3(0, .4f, -1); }
}
