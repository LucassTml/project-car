using UnityEngine;

/// Caramelo, the unofficial mascot of Brazil. Tap [E] to pet him, hold [E] for commands. He keeps sitting or lying until told otherwise, and remembers it.
public class Dog : Interactable
{
    public enum Mode { Free, Sit, Lie, Follow }
    enum Act { None, Walk, Rest, Happy, Paw, Scratch, Sleep }
    public static Dog I; public Mode mode = Mode.Free; Act act = Act.Rest; bool restLie; float timer = 3, speed, phase, happy, press = -1; Vector3 target; static readonly Vector3 Bed = new Vector3(-10.9f, 0, 9.3f);
    // rig
    Transform body, head, jaw, tongue, earL, earR, eyeL, eyeR; readonly Transform[] tail = new Transform[4]; readonly Leg[] legs = new Leg[4]; Vector3 headRest; float blink = 2, eyeOpen = 1, headTilt, tiltWant, tiltT, roll; Vector3 bodyP = new Vector3(0, .42f, 0); float pitch; Car ride; float barkT = 20;
    class Leg { public Transform a, b, c; public Vector3 hip, r1, r2, r3, foot, from; public float l1, l2, l3; public bool hind; public float side; }

    public static Dog Spawn(Transform root, Vector3 pos)
    {
        var g = Kit.Node(root, pos, "Caramelo", new Vector3(0, 200, 0)); var d = g.AddComponent<Dog>(); I = d; d.Rig(); d.target = pos; var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, .36f, .06f); c.size = new Vector3(.34f, .72f, .95f); c.isTrigger = true; /* [E] finds him, but no vehicle is ever stopped or lifted by him */
        SaveGame.Register("dog", () => JsonUtility.ToJson(new Sv { mode = (int)d.mode, p = d.transform.position, y = d.transform.eulerAngles.y }), s => { var v = s == null ? new Sv { p = pos, y = 200 } : JsonUtility.FromJson<Sv>(s); d.mode = (Mode)v.mode; d.transform.SetPositionAndRotation(v.p, Quaternion.Euler(0, v.y, 0)); d.act = d.mode == Mode.Sit || d.mode == Mode.Lie ? Act.Rest : Act.None; d.restLie = d.mode == Mode.Lie; d.timer = 2; d.ride = null; }); return d;
    }
    [System.Serializable] class Sv { public int mode; public Vector3 p; public float y; }

    // ---------- talking to him ----------
    public override string Prompt(Player p) { return "[E] Fazer carinho no Caramelo\nsegure [E]: comandos" + (mode == Mode.Sit ? "  (sentado, esperando)" : mode == Mode.Lie ? "  (deitado, esperando)" : mode == Mode.Follow ? "  (seguindo você)" : ""); }
    public override float Range { get { return 2.8f; } }
    public override void Use(Player p) { press = 0; }
    public override void Hold(Player p, float dt) { if (press < 0) return; press += dt; if (press > .33f) { press = -1; Game.I.Open(new DogPanel()); } }
    void Pet()
    {
        act = Act.Happy; timer = 2.6f; happy = 1; Bark(1, Random.Range(1.1f, 1.4f)); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 3); StoryBus.Fire("dog_pet"); string[] q = { "Au au! O Caramelo aprova você.", "O Caramelo encosta na sua perna. Agora você é dele.", "Quem é o bom menino? Exatamente: o Caramelo.", "O Caramelo cheira sua bota: 5W-30, coxinha e arrependimento." }; Game.I.Say(q[Random.Range(0, q.Length)], Kit.Hex("ffcf8a"));
    }
    void Bark(float v, float pitch_) { Sfx.At("bark", transform.position + Vector3.up * .5f, v, pitch_); barkT = Random.Range(25, 70); jawT = .35f; } float jawT;
    /// senta, deita, pata, vem, livre, carinho
    public void Command(string c)
    {
        switch (c)
        {
            case "senta": mode = Mode.Sit; act = Act.Rest; restLie = false; StoryBus.Fire("dog_sit"); Game.I.Say("Senta! Ele senta, todo orgulhoso, e fica ali até você chamar.", Kit.Hex("ffcf8a")); break;
            case "deita": mode = Mode.Lie; act = Act.Rest; restLie = true; StoryBus.Fire("dog_lie"); Game.I.Say("Deita! Ele se esparrama feito pão na chapa.", Kit.Hex("ffcf8a")); break;
            case "pata": if (mode != Mode.Sit) { mode = Mode.Sit; restLie = false; } act = Act.Paw; timer = 3.4f; StoryBus.Fire("dog_paw"); Game.I.Say("Dá a pata! Patinha com cheiro de óleo de motor.", Kit.Hex("ffcf8a")); break;
            case "vem": mode = Mode.Follow; act = Act.Walk; Bark(.8f, 1.3f); StoryBus.Fire("dog_come"); Game.I.Say("Vem, Caramelo! Ele vai com você até a pé pra praia.", Kit.Hex("ffcf8a")); break;
            case "livre": mode = Mode.Free; act = Act.None; timer = 0; Game.I.Say("Livre! Ele sai fiscalizar o quarteirão.", Kit.Hex("ffcf8a")); break;
            case "carinho": Pet(); break;
        }
    }

    // ---------- behaviour ----------
    public string Trace { get { return mode + " " + act + " to " + target.ToString("F1") + " v " + speed.ToString("F1") + (way.wait ? " wait" : "") + (way.noway ? " noway" : "") + (way.inside ? " inside" : "") + (way.rush ? " rush" : ""); } }
    public bool Wants { get { return !ride && act == Act.Walk && Flat(target, transform.position) > (mode == Mode.Follow ? 2.2f : .4f); } }
    readonly CarWay way = new CarWay(); float floorT, floorY;
    static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }
    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0 || !Game.I || body == null) return; if (press >= 0 && !In.GetKey(KeyCode.E)) { press = -1; Pet(); }
        var pl = Game.I.player; Vector3 me = transform.position; Vector3 pp = pl ? pl.transform.position : me; float pd = pl && !Game.I.title ? Flat(pp, me) : 99; bool driving = pl && pl.Driving; timer -= dt; barkT -= dt; float want = 0; bool night = Game.I.hour > 21.5f || Game.I.hour < 5.8f;
        // in the car: he takes the passenger seat when he is following
        if (ride) { if (!driving || pl.car != ride) { transform.SetParent(null, true); transform.position = ride.transform.position + ride.transform.right * 1.7f; transform.rotation = Quaternion.Euler(0, ride.transform.eulerAngles.y, 0); ride = null; act = Act.Walk; } else { speed = 0; Animate(dt, true, false, pd, pp); return; } }
        else if (driving && mode == Mode.Follow && Flat(pl.car.transform.position, me) < 9 && Mathf.Abs(pl.car.speed) < 3 && pl.car.def.kind != Kind.Moto) { ride = pl.car; transform.SetParent(ride.transform, false); transform.localPosition = ride.SeatPos(1); transform.localRotation = Quaternion.identity; Bark(.8f, 1.2f); return; }

        if (act == Act.Happy || act == Act.Paw || act == Act.Scratch) { if (timer <= 0) { act = mode == Mode.Sit || mode == Mode.Lie ? Act.Rest : Act.None; restLie = mode == Mode.Lie; timer = 0; } }
        else if (mode == Mode.Sit || mode == Mode.Lie) { act = Act.Rest; restLie = mode == Mode.Lie; }
        else if (mode == Mode.Follow) { target = driving ? pl.car.transform.position : pp; int bt = CarBoxes.In(target, .45f); if (bt >= 0) target = CarBoxes.Exit(bt, target, .55f); float d = Flat(target, me); if (d > 60) { me = pp - pl.transform.forward * 3; transform.position = me; } want = d > 6 ? 5.2f : d > 3.6f ? 3 : d > 1.9f ? 1.5f : 0; act = want > 0 ? Act.Walk : Act.Rest; restLie = false; }
        else
        {
            if (timer <= 0)
            {
                float r = Random.value; if (night) { act = Flat(me, Bed) < .7f ? Act.Sleep : Act.Walk; target = Bed; timer = 12; } else if (act == Act.Sleep) { act = Act.Rest; timer = 3; }
                else if (r < .16f && act == Act.Rest && !restLie) { act = Act.Scratch; timer = Random.Range(2f, 3.5f); } else if (r < .55f && act != Act.Rest) { act = Act.Rest; restLie = Random.value < .4f; timer = Random.Range(6, 16); if (Random.value < .2f) Bark(.6f, 1.1f); } else if (r < .72f && pd < 9 && pd > 2.4f && !driving) { act = Act.Walk; target = pp + (me - pp).normalized * 1.8f; timer = 6; } else { act = Act.Walk; target = new Vector3(Random.Range(-11.8f, 11.5f), 0, Random.Range(4.9f, 7.1f)); timer = Random.Range(7, 14); }
            }
            if (act == Act.Walk) { float d = Flat(target, me); want = d > .35f ? d > 9 ? 2.8f : 1.05f : 0; if (d <= .35f) { act = Act.Rest; timer = Mathf.Min(timer, 1.2f); } }
        }
        // vehicles: round them, out from under them, and a leap aside when one comes. Cars pass through him if he is too slow; nobody is hurt.
        var aim = way.Aim(me, want > 0 ? target : me, .42f); bool flee = way.rush || way.inside; if (flee) { want = way.rush ? 5.4f : 2.4f; if (way.rush && barkT < 60 && pd < 30) { Bark(.8f, 1.35f); barkT = 64; } } else if (want > 0 && (way.wait || way.noway)) { want = 0; if (way.noway && mode == Mode.Free) timer = 0; } else if (want > 0 && mode == Mode.Free && Flat(way.Goal, me) < .45f) { want = 0; act = Act.Rest; timer = Mathf.Min(timer, 1.2f); } // the spot itself is under a car: beside it is good enough
        Vector3 to = (flee || want > 0 ? aim : target) - me; to.y = 0; bool face = want > 0; if (!flee && (act == Act.Happy || act == Act.Paw) && pd < 5) { to = pp - me; to.y = 0; face = true; } if (face && to.sqrMagnitude > .0004f) { float an = Vector3.Angle(transform.forward, to); transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), (flee ? 620 : want > 2 ? 320 : 210) * dt); if (!flee) want *= Mathf.Clamp(1.25f - an / 80, .08f, 1); }
        RaycastHit h; if (!flee && want > 0 && Physics.Raycast(me + Vector3.up * .3f + transform.forward * .3f, transform.forward, out h, .5f, ~((1 << 2) | (1 << 9) | (1 << 11)), QueryTriggerInteraction.Ignore) && !(h.rigidbody && h.rigidbody.mass > 100)) { var side = Vector3.Cross(Vector3.up, h.normal); if (Vector3.Dot(side, to) < 0) side = -side; transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(side), 420 * dt); want *= .4f; if (mode == Mode.Free) timer -= dt * 3; }
        speed = Mathf.MoveTowards(speed, want, (flee ? 26 : 7) * dt); var step = me + (flee && to.sqrMagnitude > 1e-6f ? to.normalized * Mathf.Min(speed * dt, to.magnitude) : transform.forward * (speed * dt)); me = way.Step(me, step); if ((floorT -= dt) < 0) { floorT = speed > .05f ? .06f : .5f; floorY = CarBoxes.Floor(me); } me.y = Mathf.MoveTowards(me.y, floorY, 1.8f * dt); transform.position = me;
        if (pd < 55 || Time.frameCount % 6 == 0) Animate(dt, act == Act.Rest && !restLie || act == Act.Paw || act == Act.Scratch, act == Act.Rest && restLie || act == Act.Sleep, pd, pp);
    }

    // ---------- wardrobe (cosmetics, cat "Caramelo") ----------
    static readonly System.Collections.Generic.HashSet<string> look = new System.Collections.Generic.HashSet<string>(); readonly System.Collections.Generic.List<GameObject> worn = new System.Collections.Generic.List<GameObject>(); Material scarf0;
    void Dress()
    {
        foreach (var w in worn) if (w) { w.SetActive(false); Destroy(w); } worn.Clear(); Vector3 e = (eyeL.localPosition + eyeR.localPosition) * .5f; float k = Mathf.Abs(eyeL.localPosition.x - eyeR.localPosition.x) * .5f / .036f;
        foreach (var n in look) { if (n == "bandana") continue; bool eyes = n == "sunglasses"; var g = Girl.WearItem(n, head); if (!g) continue; float s = k * (eyes ? 1.12f : n == "crown" ? .78f : .66f); g.transform.localScale = Vector3.one * s; g.transform.localRotation = Quaternion.Euler(eyes ? 0 : -8, 0, 0); g.transform.localPosition = eyes ? e + new Vector3(0, -.066f * s, -.112f * s) : e + new Vector3(0, n == "crown" ? .040f * k - .176f * s : .034f * k - .130f * s, n == "crown" ? -.050f * k : -.062f * k); worn.Add(g); }
        var b = Kit.Part(gameObject, "bandana"); var r = b ? b.GetComponentInChildren<Renderer>() : null; if (r) { if (!scarf0) scarf0 = r.sharedMaterial; if (look.Contains("bandana")) { r.material = new Material(scarf0) { color = Kit.Hex("3aa8ff") }; r.material.mainTexture = null; } else r.sharedMaterial = scarf0; }
    }
    static Texture Photo(string n)
    {
        if (!I) return null; var was = new System.Collections.Generic.List<string>(look); look.Clear(); look.Add(n); I.Dress(); var rs = I.GetComponentsInChildren<Renderer>(); var ly = new int[rs.Length]; for (int i = 0; i < rs.Length; i++) { ly[i] = rs[i].gameObject.layer; rs[i].gameObject.layer = 20; } var t = PartIcon.Snap(I.head.position + I.transform.forward * .06f, Quaternion.LookRotation(-I.transform.forward) * Quaternion.Euler(6, 24, 0), 1.9f, 20, 384, 384, new Color(0, 0, 0, 0)); for (int i = 0; i < rs.Length; i++) if (rs[i]) rs[i].gameObject.layer = ly[i]; look.Clear(); foreach (var w in was) look.Add(w); I.Dress(); return t;
    }
    static void Sell(string item, string name, string note, float price, string group) { Texture pic = null; Cosmetics.Add(new Cosmetic { id = "caramelo_" + item, cat = "Caramelo", name = name, note = note, price = price, group = group, pic = () => pic ? pic : pic = Photo(item), apply = on => { if (on) look.Add(item); else look.Remove(item); if (I) I.Dress(); } }); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Shop()
    {
        look.Clear(); Sell("bandana", "Bandana azul-céu", "Uniforme oficial do gerente de latidos.", 22, "dog_neck"); Sell("sunglasses", "Óculos de sol canino", "Ele já era o mais descolado da rua. Agora tem prova.", 45, "dog_eyes"); Sell("cap", "Boné do Caramelo", "Aba boa para cochilar no sol.", 35, "dog_hat"); Sell("crown", "Coroa de vira-lata", "Rei do quarteirão, duque do pastel caído.", 90, "dog_hat"); Sell("beret", "Boina de artista", "Late em francês às quintas.", 48, "dog_hat");
    }

    // ---------- animation ----------
    void Rig()
    {
        var m = Kit.Model("Models/world/caramelo", transform, Vector3.zero); EstiloCasa.Repaint(m.transform, "ff5f9a"); System.Func<string, Transform> P = n => { var t = Kit.Part(m, n); if (!t) { Debug.LogError("dog part " + n); t = new GameObject(n).transform; } return t; }; System.Func<string, Transform, Transform> Pivot = (n, parent) => { var t = P(n); var o = new GameObject("p_" + n).transform; o.SetParent(transform, false); o.position = t.position; o.SetParent(parent, true); t.SetParent(o, true); return o; };
        body = Pivot("body", transform); P("bandana").SetParent(body, true); head = Pivot("head", body); headRest = head.localPosition; jaw = Pivot("jaw", head); tongue = Pivot("tongue", jaw); P("nose").SetParent(head, true); P("mouth").SetParent(head, true); foreach (var k in new[] { "L", "R" }) P("brow" + k).SetParent(head, true); eyeL = Pivot("eyeL", head); eyeR = Pivot("eyeR", head); earL = Pivot("earL", head); earR = Pivot("earR", head); for (int i = 0; i < 4; i++) tail[i] = Pivot("tail" + i, i == 0 ? body : tail[i - 1]);
        for (int i = 0; i < 4; i++) { bool hind = i > 1; string k = i % 2 == 0 ? "L" : "R"; var g = legs[i] = new Leg { hind = hind, side = i % 2 == 0 ? -1 : 1 }; g.a = Pivot((hind ? "hu" : "fu") + k, transform); g.b = Pivot((hind ? "hl" : "fl") + k, transform); if (hind) g.c = Pivot("hf" + k, transform); Vector3 A = g.a.localPosition, B = g.b.localPosition, C = hind ? g.c.localPosition : new Vector3(A.x, 0, .15f), F = hind ? new Vector3(C.x, 0, -.235f) : C; g.hip = A - body.localPosition; g.r1 = B - A; g.r2 = C - B; g.r3 = F - C; g.l1 = g.r1.magnitude; g.l2 = g.r2.magnitude; g.l3 = g.r3.magnitude; g.foot = g.from = F; }
    }
    static float To(float a, float b, float k) { return Mathf.Lerp(a, b, k); }
    void Animate(float dt, bool sit, bool lie, float pd, Vector3 pp)
    {
        float t = Time.time, e = 1 - Mathf.Exp(-dt * 7), run = Mathf.InverseLerp(1.5f, 4.5f, speed), mv = Mathf.Clamp01(speed * 1.3f); bool asleep = act == Act.Sleep && speed < .05f; if (speed > .05f) sit = lie = false; happy = Mathf.MoveTowards(happy, act == Act.Happy ? 1 : 0, dt * 1.6f); float stride = Mathf.Lerp(.17f, .34f, run); phase += speed * dt / (stride * 2) * Mathf.PI; jawT -= dt;
        // body
        Vector3 bp = lie ? new Vector3(0, .165f, 0) : sit ? new Vector3(0, .325f, -.03f) : new Vector3(0, .42f - run * .015f, 0); float pt = lie ? 0 : sit ? -39 : 0; bodyP = Vector3.Lerp(bodyP, bp, e); pitch = To(pitch, pt, e); roll = To(roll, asleep ? 16 : 0, e * .5f); float breathe = Mathf.Sin(t * (asleep ? 1.6f : speed > 1 || happy > .3f ? 9 : 3)) * .004f, bounce = Mathf.Abs(Mathf.Sin(phase)) * .018f * mv * (1 + run) + happy * Mathf.Abs(Mathf.Sin(t * 10)) * .03f; body.localPosition = bodyP + Vector3.up * (breathe + bounce); body.localRotation = Quaternion.Euler(pitch + Mathf.Sin(phase * 2) * 1.6f * mv, happy * Mathf.Sin(t * 17) * 7, roll + Mathf.Sin(phase) * 2.2f * mv);
        // legs: where each paw wants to be, then two-bone reach
        for (int i = 0; i < 4; i++)
        {
            var g = legs[i]; float s = g.side; Vector3 f; float heel = 0; if (lie) { f = g.hind ? new Vector3(s * .125f, 0, .0f) : new Vector3(s * .07f, 0, .36f + (i == 0 ? .02f : -.02f)); heel = g.hind ? 88 : 0; } else if (sit) { f = g.hind ? new Vector3(s * .115f, 0, -.02f) : new Vector3(s * .06f, 0, .155f); heel = g.hind ? 84 : 0; }
            else { float ph = phase + (i == 0 || i == 3 ? 0 : Mathf.PI); f = new Vector3(s * .072f, Mathf.Max(0, Mathf.Sin(ph)) * (.055f + .05f * run) * mv, (g.hind ? -.235f : .16f) + Mathf.Cos(ph) * -stride * .5f * mv); heel = g.hind ? Mathf.Max(0, Mathf.Sin(ph)) * 38 * mv : 0; }
            if (act == Act.Paw && i == 1 && sit) f = new Vector3(.05f, .3f + Mathf.Sin(t * 7) * .035f, .4f); if (act == Act.Scratch && i == 3 && sit) { f = new Vector3(.14f, .3f + Mathf.Sin(t * 26) * .05f, .13f + Mathf.Cos(t * 26) * .03f); heel = 40; }
            g.foot = speed > .05f ? Vector3.Lerp(g.foot, f, 1 - Mathf.Exp(-dt * 26)) : Vector3.Lerp(g.foot, f, 1 - Mathf.Exp(-dt * (act == Act.Scratch || act == Act.Paw ? 22 : 9))); g.from.x = To(g.from.x, heel, e * 1.6f);
            Vector3 hip = transform.InverseTransformPoint(body.TransformPoint(g.hip)), end = g.foot; if (g.hind) end = g.foot + Quaternion.Euler(g.from.x, 0, 0) * -g.r3; Vector3 d = end - hip; float L = Mathf.Clamp(d.magnitude, .05f, (g.l1 + g.l2) * .999f); d = d.normalized; float ca = (g.l1 * g.l1 + L * L - g.l2 * g.l2) / (2 * g.l1 * L), an = Mathf.Acos(Mathf.Clamp(ca, -1, 1)); Vector3 bend = g.hind ? Vector3.forward + Vector3.right * s * (sit || lie ? .35f : 0) + Vector3.up * (sit || lie ? .9f : 0) : -Vector3.forward + Vector3.right * s * .1f; bend = (bend - d * Vector3.Dot(bend, d)).normalized; Vector3 knee = hip + (d * Mathf.Cos(an) + bend * Mathf.Sin(an)) * g.l1, foot2 = hip + d * L;
            g.a.localPosition = hip; g.a.localRotation = Quaternion.FromToRotation(g.r1, knee - hip); g.b.localPosition = knee; g.b.localRotation = Quaternion.FromToRotation(g.r2, foot2 - knee) * Quaternion.identity; if (g.hind) { g.c.localPosition = foot2; g.c.localRotation = Quaternion.Euler(g.from.x, 0, 0); }
        }
        // head: looks at the player when near, tilts now and then, pants, blinks
        var lp = transform.InverseTransformPoint(pp + Vector3.up * 1.35f); float yaw = Mathf.Sin(t * .6f) * 24, hp = -pitch * .85f + Mathf.Sin(phase * 2) * 2.5f * mv; if (asleep) { hp = 26; yaw = 32; } else if (pd < 5.5f && speed < 2) { yaw = Mathf.Clamp(Mathf.Atan2(lp.x, lp.z) * Mathf.Rad2Deg, -62, 62); hp -= Mathf.Clamp(Mathf.Atan2(lp.y - .6f, Mathf.Max(.7f, new Vector2(lp.x, lp.z).magnitude)) * Mathf.Rad2Deg, -10, 32) * .8f; } if (act == Act.Scratch) { yaw = 26; hp += 14; }
        tiltT -= dt; if (tiltT < 0) { tiltT = Random.Range(2.5f, 6); tiltWant = pd < 4 && !asleep && Random.value < .55f ? (Random.value < .5f ? -19 : 19) : 0; } headTilt = To(headTilt, tiltWant + happy * Mathf.Sin(t * 5) * 10, e * .8f); head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(hp, yaw, headTilt), 1 - Mathf.Exp(-dt * 6)); head.localPosition = headRest + (asleep ? new Vector3(0, -.13f, .03f) : Vector3.zero);
        bool pant = !asleep && (happy > .2f || speed > 1.6f || Mathf.Sin(t * .23f) > .1f); float open = jawT > 0 ? 24 : pant ? 9 + Mathf.Sin(t * 13) * 3.5f : 0; jaw.localRotation = Quaternion.Slerp(jaw.localRotation, Quaternion.Euler(open, 0, 0), dt * 16); tongue.localScale = Vector3.Lerp(tongue.localScale, pant ? new Vector3(1, 1, 1.1f + .15f * Mathf.Sin(t * 13)) : new Vector3(.6f, .6f, .35f), dt * 8);
        blink -= dt; if (blink < 0) blink = Random.Range(1.6f, 5); eyeOpen = Mathf.MoveTowards(eyeOpen, asleep || blink < .12f ? .08f : happy > .5f ? .55f : 1, dt * 12); eyeL.localScale = eyeR.localScale = new Vector3(1, eyeOpen, 1);
        float wag = act == Act.Sleep ? 0 : Mathf.Lerp(speed > .1f ? 7 : pd < 5 ? 9 : 3, 19, happy), amp = asleep ? 0 : Mathf.Lerp(pd < 5 ? 17 : 9, 27, happy); for (int i = 0; i < 4; i++) tail[i].localRotation = Quaternion.Euler(i == 0 ? (sit ? -14 : lie ? -52 : run * -26) : -5 - run * 6, 0, Mathf.Sin(t * wag - i * .55f) * amp * (i == 0 ? 1 : .55f)); float ear = Mathf.Sin(t * 1.3f) * 3 + Mathf.Sin(phase * 2) * 11 * mv; earL.localRotation = Quaternion.Euler(asleep ? 18 : run * -30, 0, ear + happy * 16); earR.localRotation = Quaternion.Euler(asleep ? 18 : run * -30, 0, -ear - happy * 16);
    }
}

/// Little command menu (hold [E] on Caramelo). Keys 1-6 work too.
public class DogPanel : IPanel
{
    static readonly string[] id = { "senta", "deita", "pata", "vem", "livre", "carinho" }, name = { "Senta!", "Deita!", "Dá a pata!", "Vem comigo!", "Livre, vai brincar!", "Carinho" }; readonly float born = Time.unscaledTime;
    public void Draw()
    {
        float k = UI.Pop(born), h = 508; var r = new Rect(960 - 230, 540 - h / 2 + (1 - k) * 30, 460, h); UI.Panel(r); UI.T(new Rect(r.x, r.y + 26, r.width, 50), "Caramelo", UI.H1, 40, TextAnchor.MiddleCenter, UI.Yellow); if (UI.Close(r)) { Game.I.Close(); return; }
        for (int i = 0; i < 6; i++) if (UI.Button(new Rect(r.x + 40, r.y + 92 + i * 64, r.width - 80, 54), (i + 1) + "   " + name[i], i == 0) || Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Alpha1 + i) { Game.I.Close(); if (Dog.I) Dog.I.Command(id[i]); return; }
    }
    public void OnClose() { }
}
