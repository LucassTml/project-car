using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Host of the three v8 road systems: tow truck (World/Tow*.cs), barn finds (World/Barn*.cs) and night races (Track/Night*.cs). Shared helpers, message card, objective text and the PC program "Estrada".
public class RoadLife : MonoBehaviour
{
    public static RoadLife I;
    public static void Build(Transform root) { I = new GameObject("RoadLife").AddComponent<RoadLife>(); I.transform.SetParent(root, false); TowService.Persist(); Barn.Persist(); Night.Build(I.transform); }

    // ---------- a car as text: everything a vehicle needs that the normal save does not keep (it is not Hana's yet)
    [Serializable] public class CarS { public string def = "", swap = "", parts = "", motor = "", type = ""; public Color col; public Vector3 pos; public Quaternion rot; public float fuel, charge, brake, dirt, rust, odo; public List<string> mods = new List<string>(); }
    public static CarS Store(Car c) { return new CarS { def = c.def.id, swap = c.Swapped ? c.def.engine : "", parts = SaveGame.PartsText(c), motor = c.motor ? SaveGame.MotorText(c.motor) : "", type = c.fuelType, col = c.Paint, pos = c.transform.position, rot = c.transform.rotation, fuel = c.fuel, charge = c.charge, brake = c.brakeFluid, dirt = c.dirt, rust = c.rust, odo = c.odo, mods = c.mods.ToList() }; }
    public static Car Restore(CarS s) { var c = Car.Create(Swap.Def(PartDB.Car(s.def), s.swap), s.pos, s.rot.eulerAngles.y, s.col); foreach (var m in s.mods) c.mods.Add(m); SaveGame.PartsFrom(c, s.parts); if (!string.IsNullOrEmpty(s.motor)) c.MountMotor(SaveGame.MotorFrom(s.motor, c.bay)); c.fuel = s.fuel; c.fuelType = s.type; c.charge = s.charge; c.brakeFluid = s.brake; c.dirt = s.dirt; c.rust = s.rust; c.odo = s.odo; c.transform.rotation = s.rot; c.rb.rotation = s.rot; return c; }
    public static void Scrap(Car c) { if (!c) return; var p = Game.I.player; if (p && p.car == c) p.Leave(); if (c.motor) Destroy(c.motor.gameObject); Destroy(c.gameObject); }
    /// Height of the ground (roads included) at a place.
    public static float Ground(Vector3 p) { return Ground(p, Land.Y(p.x, p.z) + 1.7f); }
    /// Ground below a height; people and vehicles do not count.
    public static float Ground(Vector3 p, float from) { float b = -1e9f; int n = Physics.RaycastNonAlloc(new Vector3(p.x, from, p.z), Vector3.down, hits, 9, 1, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!hits[i].collider.attachedRigidbody && hits[i].normal.y > .3f && hits[i].point.y > b && !hits[i].collider.GetComponentInParent<Interactable>()) b = hits[i].point.y; return b > -1e8f ? b : Land.Y(p.x, p.z); } static readonly RaycastHit[] hits = new RaycastHit[24];
    public static void Cast_(string id, string name, string model, int dye, string job, string col = "ffc27a", string bio = "") { if (Cast.All.ContainsKey(id) && Cast.Get(id).name == name) return; Cast.All[id] = new CastInfo { id = id, name = name, job = job, color = Kit.Hex(col), where = "", bio = bio, love = "cafe", like = "bombom flores bolo" }; Cast.Models[id] = model; Cast.Dye[id] = dye; }
    /// Somebody standing in the world with something to say.
    public static GameObject Person(string who, string name, string model, int dye, Vector3 pos, float yaw, Pose pose, Func<string> prompt, Action use, Transform parent = null)
    { Cast_(who, name, model, dye, ""); var g = Kit.Node(parent, pos, "pessoa_" + who, new Vector3(0, yaw, 0)); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); var c = g.AddComponent<CapsuleCollider>(); c.height = 1.6f; c.radius = .27f; c.center = Vector3.up * .8f; var b = Girl.Spawn(Girl.Exists(model) ? model : "ped01", g.transform, Vector3.zero, 0, pose); if (b) { b.displayName = name; if (dye > 0) b.Tint(Folk.Dyes[dye % Folk.Dyes.Length]); } if (prompt != null) Simple.On(g, prompt, p => use(), 3.2f); return g; }

    void Update()
    {
        var g = Game.I; if (!g || g.title || g.paused || !g.player || !Boot.Ready) return; float dt = Time.deltaTime; if ((find -= dt) < 0) { find = .7f; foreach (var c in Car.All) if (c && c.def.id == TowRig.Id) TowRig.Of(c); } TowService.Tick(dt); Barn.Tick(dt); Night.Tick(dt);
        if (cards.Count > 0 && !g.Busy) { cardT += dt; if (cardT > 9) { cards.RemoveAt(0); cardT = 0; } }
    }
    void FixedUpdate() { var g = Game.I; if (g && !g.title && !g.paused && g.player) Night.FixedStep(Time.fixedDeltaTime); }
    float find;
    /// Objective of the three systems for the tracker, before customers and after missions.
    public static string Hint(out string head, out Vector3? at) { return Night.Hint(out head, out at) ?? TowService.Hint(out head, out at) ?? Barn.Hint(out head, out at); }

    // ---------- message card with a chibi face
    class Card { public string who, name, model, mood, text, sub; } readonly List<Card> cards = new List<Card>(); float cardT;
    public static void Chat(string who, string name, string model, string mood, string text, string sub = null) { if (!I) return; I.cards.RemoveAll(c => c.text == text); if (I.cards.Count == 0) I.cardT = 0; I.cards.Add(new Card { who = who, name = name, model = model, mood = mood, text = text, sub = sub }); if (I.cards.Count > 3) I.cards.RemoveAt(1); }
    public static void Read(string who) { if (I) I.cards.RemoveAll(c => c.who == who); }
    public static Texture Face(string who, string model, string mood) { return Cast.Chibi(Girl.Exists(who) ? who : model, mood); }
    void OnGUI()
    {
        var g = Game.I; if (!g || g.title || g.paused || !g.player) return; Night.Gui(); if (cards.Count == 0 || g.panel != null || Hud.Hide || Event.current.type != EventType.Repaint) return; UI.Begin(); var c = cards[0]; float k = Mathf.Clamp01(cardT * 4) * Mathf.Clamp01((9 - cardT) * 3), h = UI.Height(c.text, UI.Label, 330) + (c.sub != null ? 78 : 52); k = 1 - (1 - k) * (1 - k); var r = new Rect(1430 + (1 - k) * 520, 250, 466, Mathf.Max(126, h)); UI.Soft(r); var f = Face(c.who, c.model, c.mood); if (f) UI.Img(new Rect(r.x + 8, r.y + 8, 104, 104), f, null, ScaleMode.ScaleToFit); UI.T(new Rect(r.x + 120, r.y + 10, 330, 30), c.name, UI.Bold, 21, null, UI.Pink); GUI.Label(new Rect(r.x + 120, r.y + 40, 330, 400), c.text, UI.Label); if (c.sub != null) UI.T(new Rect(r.x + 120, r.yMax - 34, 330, 26), c.sub, UI.Small, 16, null, UI.Yellow);
    }

    // ---------- the program on the PC
    static int tab; static Vector2 sc; public static int Unread { get { return TowService.Offers.Count + Night.Unread; } } public static void Tab(int t) { tab = t; }
    static readonly string[] Tabs_ = { "Chamados", "O guincho", "Pedir um guincho", "Corujas da Serra", "Achados" }, Icons = { "call", "local_shipping", "support_agent", "nightlight", "search" };
    static void T(Rect r, string t, int s = 18, string c = null, TextAnchor a = TextAnchor.UpperLeft, bool b = false) { ComputerPanel.T(r, t, s, c == null ? (Color?)null : Kit.Hex(c), a, b); }
    public static void Page(Rect W)
    {
        var L = new Rect(W.x + 8, W.y + 8, 250, W.height - 16); ComputerPanel.P(L, "field"); UI.Rect(new Rect(L.x + 2, L.y + 2, L.width - 4, 64), Kit.Hex("e8641c")); T(new Rect(L.x + 14, L.y + 2, 230, 64), "Estrada Kawaii", 24, "ffffff", TextAnchor.MiddleLeft, true); for (int i = 0; i < Tabs_.Length; i++) { var r = new Rect(L.x + 8, L.y + 78 + i * 58, L.width - 16, 50); int n = i == 0 ? TowService.Offers.Count : i == 3 ? Night.Unread : 0; if (ComputerPanel.Btn(r, Tabs_[i] + (n > 0 ? "  (" + n + ")" : ""), tab == i, true, 18, Icons[i])) { tab = i; sc = Vector2.zero; } }
        var R = new Rect(L.xMax + 10, W.y + 8, W.width - 276, W.height - 16); ComputerPanel.P(R, "field"); var q = new Rect(R.x + 22, R.y + 16, R.width - 44, R.height - 32); switch (tab) { case 0: Calls(q); break; case 1: Truck(q); break; case 2: Others(q); break; case 3: Night.Page(q); break; default: Barn.Page(q); break; }
    }
    static void Calls(Rect q)
    {
        T(new Rect(q.x, q.y, q.width, 40), "Gente parada por aí", 28, null, TextAnchor.UpperLeft, true); float y = q.y + 50; var c = TowService.Cur; if (c != null) { UI.Rect(new Rect(q.x, y, q.width, 96), Kit.Hex("fff0c8")); T(new Rect(q.x + 16, y + 10, q.width - 260, 30), "Em andamento: " + c.name + ", " + PartDB.Car(c.car).name, 21, null, TextAnchor.UpperLeft, true); string h; Vector3? at; T(new Rect(q.x + 16, y + 42, q.width - 260, 50), TowService.Hint(out h, out at) ?? "", 18); if (ComputerPanel.Btn(new Rect(q.xMax - 220, y + 24, 200, 48), "Desistir", false, true, 18)) TowService.GiveUp(); y += 110; }
        if (TowService.Offers.Count == 0) { T(new Rect(q.x, y + 40, q.width, 70), TowService.Truck == null ? "O serviço de guincho ainda não começou. Continue consertando: quando a oficina ficar conhecida, alguém vai ligar." : "Ninguém pediu socorro agora. Quando alguém ficar na estrada, o recado chega aqui e o telefone avisa.", 20, "5e5b50", TextAnchor.UpperCenter); return; }
        foreach (var o in TowService.Offers.ToList()) { float th = ComputerPanel.H(o.text, 18, q.width - 360); var r = new Rect(q.x, y, q.width, Mathf.Max(162, th + 76)); if (r.yMax > q.yMax + 4) break; UI.Rect(r, Kit.Hex("f3f6ff")); var f = Face(o.who, o.model, "surprised"); if (f) UI.Img(new Rect(r.x + 8, r.y + 10, 104, 104), f, null, ScaleMode.ScaleToFit); T(new Rect(r.x + 122, r.y + 10, 560, 28), o.name + "   •   " + PartDB.Car(o.car).name, 21, null, TextAnchor.UpperLeft, true); T(new Rect(r.x + 122, r.y + 40, q.width - 360, th + 10), o.text, 18); T(new Rect(r.x + 122, r.yMax - 32, 640, 26), "Levar até " + TowService.DestName(o.dest) + "   •   " + ((o.d1 + o.d2) * 1.35f / 1000).ToString("0.0") + " km", 17, "3f5f9f"); T(new Rect(r.xMax - 230, r.y + 12, 214, 34), Game.Brl(TowService.Quote(o)), 24, "1f7a34", TextAnchor.UpperRight, true); if (ComputerPanel.Btn(new Rect(r.xMax - 216, r.y + 58, 200, 50), "Atender", true, TowService.Cur == null, 19, "local_shipping")) { if (TowService.Accept(o)) Game.I.Close(); return; } if (r.height > 128 && ComputerPanel.Btn(new Rect(r.xMax - 216, r.y + 114, 200, 40), "Agora não posso", false, true, 16)) { TowService.Refuse(o); return; } y += r.height + 10; }
    }
    static void Truck(Rect q)
    {
        T(new Rect(q.x, q.y, q.width, 40), "Chevrolet C-40 Plataforma, 1992", 28, null, TextAnchor.UpperLeft, true); var pic = CarModelPic(); if (pic) UI.Img(new Rect(q.x, q.y + 52, 560, 315), pic, null, ScaleMode.ScaleAndCrop); float x = q.x + 590, w = q.width - 590; T(new Rect(x, q.y + 54, w, 200), "Motor 4.1 de seis cilindros, plataforma que desliza e desce até o chão, cabo de 16 metros e um armário com galão de emergência.\n\nServe para os chamados, para buscar carro seu que quebrou longe e para trazer o que você achar por aí.", 19); bool own = TowService.OwnTruck, have = TowService.Truck; float y = q.y + 262;
        T(new Rect(x, y, w, 30), own ? "É seu." : TowService.Today ? "Alugado até o fim do dia." : "Fica ao lado do Pet Shop. Destrava com um chamado (" + Game.Brl(TowService.RentJob) + " de diesel, sai do pagamento).", 19, "1f7a34", TextAnchor.UpperLeft, true); y += own || TowService.Today ? 42 : 62; if (!own && !have && !Creative.On) T(new Rect(x, y, w, 80), "O Seu Tião ainda dirige ele. Continue consertando carros.", 18, "5e5b50"); else if (!own) { if (!TowService.Today && TowService.Cur == null) { if (ComputerPanel.Btn(new Rect(x, y, 340, 52), "Buscar um carro meu hoje: " + Game.Brl(TowService.RentDay), false, true, 18)) TowService.Rent(false); y += 60; } else if (TowService.Today && TowService.Cur == null) { if (ComputerPanel.Btn(new Rect(x, y, 340, 52), "Devolver agora", false, true, 18)) TowService.GiveBack(); y += 60; } if (ComputerPanel.Btn(new Rect(x, y, 340, 58), "Comprar: " + Game.Brl(TowService.Price), true, Game.I.money >= TowService.Price || Creative.On, 20)) TowService.Buy(); }
        T(new Rect(q.x, q.y + 392, q.width, 34), "Como se usa", 23, null, TextAnchor.UpperLeft, true); T(new Rect(q.x, q.y + 430, q.width, 300), "1.  Pare o guincho na frente do carro, de costas para ele, até uns doze metros.\n2.  Do lado esquerdo, atrás da cabine: segure [E] na alavanca amarela para descer a plataforma.\n3.  Pegue o gancho na ponta da plataforma, caminhe até o para-choque e prenda com [E].\n4.  Segure a alavanca vermelha: o cabo puxa o carro para cima.\n5.  Suba e prenda uma cinta em cada roda. Moto leva duas.\n6.  Alavanca amarela de novo, para recolher. Para descer o carro, é o caminho de volta.", 19); T(new Rect(q.x, q.yMax - 34, q.width, 30), "Socorros feitos: " + TowService.Jobs_ + "   •   Recebido: " + Game.Brl(TowService.Earned), 18, "3f5f9f");
    }
    static Texture truckPic; static Texture CarModelPic() { if (!truckPic) truckPic = Snap(TowRig.Def, TowRig.Def.color); return truckPic; }
    static void Others(Rect q)
    {
        T(new Rect(q.x, q.y, q.width, 40), "Guincho do Tião", 28, null, TextAnchor.UpperLeft, true); T(new Rect(q.x, q.y + 42, q.width, 56), "\"Você liga, eu busco. Qualquer carro seu, em qualquer buraco, na porta da sua oficina. Só não pergunte da demora.\"", 19, "5e5b50"); float y = q.y + 108; int n = 0; foreach (var c in TowService.Far.Take(9)) { n++; var r = new Rect(q.x, y, q.width, 58); UI.Rect(r, Kit.Hex(n % 2 == 0 ? "f3f6ff" : "fbfcff")); T(new Rect(r.x + 16, r.y, 420, 58), c.def.name, 20, null, TextAnchor.MiddleLeft, true); T(new Rect(r.x + 440, r.y, 330, 58), Region.Name(c.transform.position), 18, "5e5b50", TextAnchor.MiddleLeft); var z = c; if (ComputerPanel.Btn(new Rect(r.xMax - 266, r.y + 7, 250, 44), "Buscar: " + Game.Brl(TowService.OtherPrice(c)), true, true, 18)) { TowService.Other(z); return; } y += 64; } if (n == 0) T(new Rect(q.x, y + 40, q.width, 60), "Todos os seus carros já estão perto da oficina.", 20, "5e5b50", TextAnchor.UpperCenter);
    }

    // ---------- photographs of cars
    static Camera shot;
    /// Photo of a car where it stands (barn finds before and after). dir: from where, in the car's own directions.
    public static Texture2D Photo(Car c, Vector3 dir, int w = 400, int h = 250, bool flash = true)
    {
        if (!shot) { shot = new GameObject("RoadCam").AddComponent<Camera>(); shot.enabled = false; shot.fieldOfView = 34; shot.nearClipPlane = .1f; shot.farClipPlane = 400; shot.allowHDR = true; } float d = c.def.len * 1.75f + 1.2f; var a = c.transform.position + Vector3.up * c.def.hgt * .45f; var o = c.transform.rotation * dir.normalized * d; RaycastHit rh; if (Physics.SphereCast(a, .2f, o.normalized, out rh, d, 1, QueryTriggerInteraction.Ignore)) o = o.normalized * Mathf.Max(c.def.len * .75f, rh.distance - .1f); shot.transform.position = a + o + Vector3.up * .25f; shot.transform.LookAt(a); shot.fieldOfView = Mathf.Clamp(2 * Mathf.Atan(c.def.len * .62f / o.magnitude) * Mathf.Rad2Deg * h / w * 1.25f, 24, 75);
        Light l = null; if (flash) { l = Kit.Lamp(shot.transform, new Vector3(.3f, .4f, 0), Kit.Hex("fff4e0"), 14, 1.5f); } var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); shot.targetTexture = rt; shot.Render(); shot.targetTexture = null; var act = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt); if (l) DestroyImmediate(l.gameObject); return t;
    }
    /// Catalogue picture of a vehicle, taken far away from everything.
    public static Texture2D Snap(CarDef d, Color col) { var c = Car.Create(d, new Vector3(-300, .05f, -420), 0, col); c.Complete(1, 0); var g = Kit.Box(null, new Vector3(-300, -.1f, -420), new Vector3(60, .2f, 60), Kit.Mat(Kit.Hex("cfc6d8"), .3f), false); var t = Photo(c, new Vector3(.75f, .16f, 1), 640, 360, false); DestroyImmediate(g); Scrap(c); return t; }
}
