using System;
using System.Collections.Generic;
using UnityEngine;

/// "O apito das cinco e dez": the acts of the mission in the ghost village. The words are in Story/ValeTalk.cs.
public static class ValeMist
{
    /// Step of the running mission, -1 when it is not running.
    public static int StepNow { get { foreach (var r in Quests.Active) if (r.def.id == "vale") return r.step; return -1; } }
    static Vector3 Ch(float x, float z) { return ValeVila.Na(ValeVila.Capela, x, z, .02f); }
    /// Way of the footprints, chapel door to shed.
    public static readonly Vector3[] Steps = { Ch(1.1f, -1.4f), Ch(3.6f, .4f), Ch(4.1f, 5.5f), Ch(3.2f, 10.2f), Ch(-1.5f, 11.4f), Ch(-5.6f, 8.4f), Ch(-10.3f, 6.8f), Ch(-11, 9.6f) };
    public static Vector3 ShedDoor { get { return ValeVila.Na(ValeVila.Galpao, 0, -.4f, .1f); } }
    public static Vector3 Hook = new Vector3(-7.35f, .1f, 8.95f);
    public static Vector3 Pad(int i) { return ValeVila.Na(ValeVila.Usina, i == 0 ? 4.3f : 6.2f, 1.5f, .13f); }

    public static Act Letters() { return new Seek { text = "Procure as cartas que o correio nunca levou, na vila da usina.\nOnde ele comia, onde ele comprava fiado e onde ele batia o ponto.", hintAfter = 240, hint = "A mesa dele ainda está posta. O balcão ainda está lá. E o ponto se bate perto do patrão." }.Add(ValeVila.Casa(0, 1.7f, 2.2f, .66f), "Pegar a carta da mesa", "\"Neide, minha filha...\" É a letra do Zeferino.", Paper, () => Story.Note("vale_c1")).Add(ValeVila.Na(ValeVila.Loja, 0, -3.5f, 1.39f), "Pegar a carta do balcão", "\"Ao pessoal da vila...\" Tem quarenta e três assinaturas.", Paper, () => Story.Note("vale_c2")).Add(ValeVila.Na(ValeVila.Usina, 10.7f, 11.7f, .95f), "Pegar o livro de ponto", "\"Se perguntarem, eu nunca escrevi isto.\" Guardado no caderno.", Paper, () => Story.Note("vale_c3")); }
    public static Act Radio() { return new Seek { text = "Tem música tocando em alguma casa. Siga o ouvido.", hintAfter = 150, hint = "A música vem da fileira de casas, do lado de lá da rua." }.Add(ValeVila.Casa(2, 1.9f, 2.5f, .7f), "Virar o rádio", "Etiqueta: \"Consertado 11 vezes. Eletrônica Faísca. Cliente: S.T.\" E um grão de milho.", null, null, new Vector3(.7f, .5f, .5f)); }
    public static Act Prints() { var s = new Seek { text = "Siga as pegadas atrás da capela.", ordered = true }; var say = new[] { "Uma bota 42, salto gasto do lado direito. E três dedinhos.", "Três dedinhos? Isso é uma galinha. Andando ao lado, como quem conversa.", "Milho no chão. A Clotilde tem serviço de quarto.", "As duas param na porta do galpão. E as duas entram." }; int[] at = { 1, 3, 5, 7 }; for (int i = 0; i < 4; i++) s.Add(Steps[at[i]], "Olhar as pegadas", say[i], null, null, new Vector3(1.4f, .8f, 1.4f)); return s; }
    public static Act Door() { return new Shut(); }
    public static Act Whistle() { return new Seek { text = "Puxe a cordinha do apito, na usina." }.Add(ValeVila.Na(ValeVila.Usina, 5.2f, 1.1f, 1.1f), "Puxar a cordinha. Comprido, como ele fazia", "O apito encheu o vale inteiro. Dez minutos atrasado, como sempre.", _ => { }, () => { ValeSound.Whistle(ValeVila.Na(ValeVila.Usina, 5.2f, 9.4f, 6)); Fx.PS(null, ValeVila.Na(ValeVila.Usina, 5.2f, 1.1f, 2.5f), false, new Color(.95f, .95f, .95f, .5f), .35f, 2.4f, 1.8f, 3.4f, -.05f, 26, 9).gameObject.AddComponent<Dies>(); }, new Vector3(.8f, 1.2f, .8f)); }
    static void Paper(Transform t) { var m = Kit.Mat(Kit.Hex("efe2bd"), .05f); Kit.Box(t, new Vector3(0, .01f, 0), new Vector3(.24f, .008f, .17f), m, false, new Vector3(0, 14, 0)); Kit.Box(t, new Vector3(.03f, .018f, .01f), new Vector3(.24f, .008f, .17f), m, false, new Vector3(0, -9, 0)); Kit.Ball(t, new Vector3(.03f, .026f, .01f), new Vector3(.035f, .01f, .035f), Kit.Mat(Kit.Hex("a8352c"), .4f)); }
    /// The padlock was touched.
    public static void Lock() { if (Story.Has("vl_open")) return; Game.I.Open(new ValeLock()); }

    public class Dies : MonoBehaviour { float t = 5; void Update() { if ((t -= Time.deltaTime) < 0) Destroy(gameObject); else if (t < 2) { var e = GetComponent<ParticleSystem>().emission; e.enabled = false; } } }

    /// Things to find, in any order or one after the other. Kept in the save. Nothing marks them: no arrow, no ring, no glow, only a small prompt when the player looks at one from close by. After a long search the text helps with a riddle (hint), never with a place on the map.
    public class Seek : Act
    {
        class Spot { public Vector3 p, size; public string prompt, say; public Action then; public Action<Transform> look; public GameObject g; public Vector3? view; } readonly List<Spot> l = new List<Spot>(); public string text, hint, notNow; public bool ordered, photo; public Func<bool> when; public float hintAfter, range = 2.2f; float t;
        public Seek Add(Vector3 p, string prompt, string say, Action<Transform> look = null, Action then = null, Vector3? size = null, Vector3? view = null) { l.Add(new Spot { view = view, p = p, prompt = prompt, say = say, look = look, then = then, size = size ?? new Vector3(.6f, .4f, .5f) }); return this; }
        string K(int i) { return "mf_" + quest + "_k" + Quests.Active.Find(r => r.def.id == quest).step + "_" + i; } public int Got { get { int n = 0; for (int i = 0; i < l.Count; i++) if (Story.Has(K(i))) n++; return n; } }
        bool Late { get { return hintAfter > 0 && t > hintAfter; } } int Next { get { for (int i = 0; i < l.Count; i++) if (!Story.Has(K(i))) return i; return -1; } } bool Can { get { return when == null || when(); } }
        public override string Text { get { return !Can && notNow != null ? notNow : text + (l.Count > 1 ? "  (" + Got + "/" + l.Count + ")" : "") + (Late && hint != null ? "\n" + hint : ""); } }
        public override Vector3? At { get { return ValeVila.Praca; } }
        public override void Start() { for (int k = 0; k < l.Count; k++) { int i = k; if (Story.Has(K(i))) continue; var s = l[i]; s.g = Kit.Node(null, s.p, "vale_pista"); if (s.look != null) s.look(s.g.transform); var b = s.g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = s.size; Simple.On(s.g, () => Can ? "[E] " + s.prompt : null, _ => Take(i), range); } Show(); }
        void Take(int i) { var s = l[i]; if (!Can || Story.Has(K(i)) || Game.I.panel != null) return; if (photo) MatoPhoto.Take(Got, s.say, s.view); else { Game.I.Say(s.say, UI.Cream); Sfx.Play("paper"); } Story.Set(K(i)); if (s.g) UnityEngine.Object.Destroy(s.g); if (s.then != null) s.then(); Show(); }
        void Show() { int n = Next; for (int i = 0; i < l.Count; i++) if (l[i].g) l[i].g.SetActive(!ordered || i == n); }
        public override void Tick(float dt) { if (Mato.Here && Can) t += dt; if (Next < 0 && !(Game.I.panel is PhotoPanel)) Done = true; }
        public override void Stop() { foreach (var s in l) if (s.g) UnityEngine.Object.Destroy(s.g); }
        public override void Test() { if (!Can) Game.I.hour = 22.5f; if (Game.I.panel is PhotoPanel || Game.I.panel is DrawPanel) { Game.I.Close(); return; } int i = Next; if (i < 0) return; var p = Game.I.player; if (p.Driving) p.Leave(); p.Teleport(l[i].p + new Vector3(0, .1f, -.9f), 0); Take(i); }
    }
    /// Be there when the light goes on.
    public class Late : Act
    {
        public override string Text { get { return Game.I.hour >= 22 || Game.I.hour < 4 ? "A luz da capela acendeu. Chegue perto." : "Espere anoitecer: a luz acende depois das 22h.\nO banco da praça da vila é bom para cochilar."; } } public override Vector3? At { get { return Game.I.hour >= 22 || Game.I.hour < 4 ? Ch(0, 1) + Vector3.up * 1.8f : ValeVila.Banco + Vector3.up * 1.4f; } }
        public override void Tick(float dt) { if (ValeLife.Night && Quests.Near(ValeVila.Na(ValeVila.Capela, 0, 0, 0), 9)) { Done = true; Game.I.Say("Nove velas acesas. Nenhuma alma. E, lá de baixo, uma sanfona.", UI.Cream); Sfx.Play("card"); } }
        public override void Test() { Game.I.hour = 22.3f; var p = Game.I.player; if (p.Driving) p.Leave(); p.Teleport(Ch(0, -1.6f) + Vector3.up * .1f, 0); }
    }
    class Shut : Act
    {
        float t; public static int wrong; public override string Text { get { return "Abra o cadeado do galpão, atrás da capela. São quatro números." + (t > 70 || wrong > 2 ? "\nQue horas o apito tocava de verdade? O Zeferino escreveu, está no caderno [J]." : ""); } } public override Vector3? At { get { return ShedDoor + Vector3.up * 1.3f; } }
        public override void Start() { wrong = 0; } public override void Tick(float dt) { t += dt; if (Story.Has("vl_open")) Done = true; }
        public override void Test() { var p = Game.I.player; p.Teleport(ShedDoor + new Vector3(0, .1f, -1.4f), 0); var q = Game.I.panel as ValeLock; if (q == null) Lock(); else q.Auto(); }
    }
    /// Four brass wheels.
    public class ValeLock : IPanel, IAuto
    {
        readonly int[] n = { 1, 9, 8, 7 }; float shake; public void OnClose() { }
        public void Auto() { n[0] = 0; n[1] = 5; n[2] = 1; n[3] = 0; Try(); }
        void Try() { if (n[0] == 0 && n[1] == 5 && n[2] == 1 && n[3] == 0) { Story.Set("vl_open"); Game.I.Close(); Sfx.Play("open"); Sfx.At("dooropen", ShedDoor, 1, .8f); Game.I.Say("Cinco e dez. O cadeado abriu com cara de quem estava esperando.", UI.Green); StoryBus.Fire("vale_open"); } else { Shut.wrong++; shake = 1; Sfx.Play("error"); } }
        public void Draw()
        {
            shake = Mathf.Max(0, shake - Time.unscaledDeltaTime * 2.5f); var r = new Rect(660 + Mathf.Sin(shake * 40) * 14 * shake, 300, 600, 440); UI.CreamPanel(r); UI.T(new Rect(r.x, r.y + 30, 600, 50), "Cadeado de latão", UI.PaperH, 36, TextAnchor.MiddleCenter); UI.T(new Rect(r.x + 60, r.y + 82, 480, 60), "Quatro números. Alguém escolheu um que não esquece.", UI.PaperS, 21, TextAnchor.MiddleCenter);
            for (int i = 0; i < 4; i++) { float x = r.x + 92 + i * 108; if (UI.Button(new Rect(x, r.y + 150, 92, 44), "▲")) { n[i] = (n[i] + 1) % 10; Sfx.Play("tick"); } UI.Chip(new Rect(x, r.y + 202, 92, 92), Kit.Hex("c79a3c"), 14); UI.Chip(new Rect(x + 8, r.y + 210, 76, 76), Kit.Hex("f6ead0"), 10); UI.T(new Rect(x, r.y + 200, 92, 92), n[i].ToString(), UI.PaperH, 54, TextAnchor.MiddleCenter); if (UI.Button(new Rect(x, r.y + 302, 92, 44), "▼")) { n[i] = (n[i] + 9) % 10; Sfx.Play("tick"); } }
            if (UI.Button(new Rect(r.x + 170, r.y + 362, 260, 54), "Puxar", true)) Try(); if (UI.Close(r)) Game.I.Close();
        }
    }
}

/// Runs all the time, cheaply: who has to stand in the village for the mission, and the badges of the two cars.
public class ValeCare : MonoBehaviour
{
    float t; bool told; string away; Npc here; Region.Area area;
    public static void Make() { var c = Region.I.gameObject.AddComponent<ValeCare>(); c.area = Region.Get("usina"); SaveGame.Register("vale", () => "1", s => { c.away = null; c.told = false; if (c.here) Destroy(c.here.gameObject); c.here = null; }); }
    void Update()
    {
        t -= Time.deltaTime; if (t > 0 || !Game.I || Game.I.title) return; t = .5f; Vigia.Keep(); if (!told) { told = true; MatoTalk.Again(); } foreach (var c in Car.All) if (c && c.mods.Count > 0) foreach (var m in c.mods) if (m.StartsWith(ValeCars.Mark)) { ValeCars.Dress(c); break; }
        var pl = Region.Places.Find(x => x.id == "vapito"); if (pl != null) pl.sub = ValeLife.Alive ? "população: três, uma galinha e café" : "população: 0, uma galinha e uma dúvida";
        int st = ValeMist.StepNow; string want = st == 6 ? "tiao" : st == 9 ? "neide" : null; if (want == away) { if (want != null && !here && area.Built) Put(want); return; }
        if (away != null) { if (here) { if (want == null && Quests.Near(here.transform.position, 26)) return; /* not before your eyes */ Destroy(here.gameObject); here = null; } Npc.Away(away, false); away = null; } if (want != null) { away = want; Npc.Away(want, true); if (area.Built) Put(want); }
    }
    void Put(string id)
    {
        if (id == "tiao") here = Npc.Place("tiao", area.dyn, ValeVila.Na(ValeVila.Galpao, -1.2f, 1.7f, .13f), 180, Pose.Idle); else { here = Npc.Place("ped03", area.dyn, ValeVila.Praca + new Vector3(1.4f, .05f, -4.4f), 180, Pose.Idle, "neide"); var g = Girl.Spawn(Npc.ModelOf("tiao"), here.transform, new Vector3(-1.1f, 0, .5f), 20, Pose.Shy); if (g) g.displayName = "Seu Tião"; }
        if (id == "tiao") { var hen = Kit.Node(here.transform, new Vector3(-.75f, 0, -.5f), "clotilde").transform; Hen(hen); }
    }
    /// Clotilde.
    public static void Hen(Transform t)
    {
        var w = Kit.Mat(Kit.Hex("c98a4a"), .1f); var d = Kit.Mat(Kit.Hex("8a5528"), .1f); var red = Kit.Mat(Kit.Hex("c8302a"), .3f); var y = Kit.Mat(Kit.Hex("e0a93a"), .3f); Kit.Ball(t, new Vector3(0, .21f, 0), new Vector3(.2f, .2f, .3f), w); Kit.Ball(t, new Vector3(0, .31f, .13f), new Vector3(.11f, .2f, .12f), w, new Vector3(18, 0, 0)); Kit.Ball(t, new Vector3(0, .41f, .17f), new Vector3(.1f, .1f, .11f), w); Kit.Cone(t, new Vector3(0, .405f, .25f), .02f, .001f, .05f, y, new Vector3(90, 0, 0), 8); foreach (float z in new[] { .13f, .165f, .2f }) Kit.Ball(t, new Vector3(0, .47f, z), new Vector3(.018f, .045f, .03f), red); Kit.Ball(t, new Vector3(0, .355f, .225f), new Vector3(.02f, .05f, .02f), red); for (int i = 0; i < 4; i++) Kit.Ball(t, new Vector3((i - 1.5f) * .025f, .3f, -.17f), new Vector3(.03f, .17f, .07f), d, new Vector3(-34, (i - 1.5f) * 9, 0));
        foreach (int s in new[] { -1, 1 }) { Kit.Ball(t, new Vector3(s * .095f, .22f, -.01f), new Vector3(.04f, .13f, .2f), d); Kit.Cyl(t, new Vector3(s * .05f, .07f, .01f), .008f, .13f, y, null, false, 6); foreach (float a in new[] { -30f, 0, 30 }) Kit.Box(t, new Vector3(s * .05f + Mathf.Sin(a * Mathf.Deg2Rad) * .025f, .006f, .03f), new Vector3(.009f, .008f, .055f), y, false, new Vector3(0, a, 0)); Kit.Ball(t, new Vector3(s * .045f, .425f, .195f), Vector3.one * .016f, Kit.Mat(Color.black, .8f)); }
    }
}
