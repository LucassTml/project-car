using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Dona Tereza's Fusca: one dead ignition coil. The guidance looks at the state of the car, not at a script, so any order works.
public static class Tutorial
{
    static readonly HashSet<string> said = new HashSet<string>(); static float lost; static bool turned; static Vector3 mark; static bool hasMark;
    public static Car C { get { return Jobs.I.cur != null && Jobs.I.cur.story == "tutorial" ? Jobs.I.car : null; } }
    public static void Reset() { said.Clear(); lost = 0; turned = false; }
    static void Bus(string e, float v) { if (e.StartsWith("fluids_seen") && C) Story.Set("tut_fluids"); }
    public static void Begin()
    {
        StoryBus.OnEvent -= Bus; StoryBus.OnEvent += Bus;
        var s = Campaign.Job("tutorial"); var j = Campaign.Offer(s); j.state = JobState.Waiting; j.colorH = .66f; j.tow = false; Jobs.I.offers.Clear(); Jobs.I.cur = j; Jobs.I.car = Jobs.I.Build(j); Jobs.I.car.Paint = Kit.Hex("7fc6d6"); Jobs.I.car.fuel = 22; Jobs.I.SpawnNpc(); Jobs.I.BodyRoot.transform.SetPositionAndRotation(new Vector3(3.1f, 0, 10.6f), Quaternion.Euler(0, 200, 0));
        BoxItem.Make(new List<string> { NewCoil.id }, new Vector3(4.7f, .05f, 10.2f)); Quests.Begin("tutorial");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Hook() { StoryBus.OnEvent -= Bus; StoryBus.OnEvent += Bus; }
    static Slot Coil { get { var c = C; return c ? c["coil"] ?? (c.motor ? c.motor["coil"] : null) : null; } }
    static PartDef NewCoil { get { var s = Coil; return PartDB.Right(s.def); } }
    static bool Fixed(Slot s) { return s.part && s.part.cond > .5f; }

    /// The counter talk of the tutorial. Returns false when the normal talk should run.
    public static bool Talk(Job j, GameObject root, Girl g)
    {
        if (j.story != "tutorial") return false; if (j.state == JobState.Waiting) { TalkPanel.Start("tereza_tut1", null, g, () => { j.state = JobState.Working; Story.Set("tut_talk"); }); return true; }
        var c = C; if (c && c.Faults().Count == 0 && Story.Has("tut_ran")) { TalkPanel.Start("tereza_tut2", null, g, () => Jobs.I.Finish()); return true; } TalkPanel.Start("tereza_tuthelp", null, g); return true;
    }
    static void Bark(string key) { if (!said.Add(key)) return; var l = global::Talk.Pool("tereza", key); if (l == null) return; var g = Jobs.I.Body; if (g) g.Emote(Cast.Expr(l.emo), 3); Voice.Play("tereza", Voice.Key(l.text), g); Game.I.Speak("Dona Tereza", l.text, Cast.Face("tereza", l.emo)); }
    static string At(string text, Vector3 p) { mark = p; hasMark = true; return text; }
    public static Vector3? Target() { Text(); return hasMark ? mark : (Vector3?)null; }
    static Transform Hood(Car c) { foreach (var z in c.GetComponentsInChildren<Zone>()) if (z.name == "hood") return z.transform; return c.transform; }

    /// What to do now.
    public static string Text()
    {
        hasMark = false; var c = C; var p = Game.I.player; if (!c) return "Leve o Fusca de volta para a oficina."; var s = Coil; var who = Jobs.I.BodyRoot; Vector3 lady = who ? who.transform.position + Vector3.up * 1.7f : Jobs.Counter + Vector3.up * 1.7f;
        if (!Story.Has("tut_talk")) return At("Converse com a Dona Tereza: olhe para ela e aperte [E].", lady);
        if (Game.I.panel is BookPanel) Story.Set("tut_book"); bool fix = Fixed(s); Vector3 at = s.anchor.position;
        if (c.motor && c.motor.running && fix) Story.Set("tut_ran");
        if (Story.Has("tut_ran") && fix && s.Tight) { Bark("tut_ran"); if (p.Driving) return "Ele pegou! Desça do carro com [E]."; return At(c.Faults().Count == 0 ? "Pronto! Devolva as chaves para a Dona Tereza." : "Quase! Ainda tem algo errado: " + c.Faults()[0] + ".", lady); }
        if (fix)
        {
            if (s.stripped) return At("A rosca espanou! Tire a bobina e encaixe de novo.", at); if (!s.Tight) { Bark("tut_fit"); return At(p.tool != Tool.Wrench ? "Pegue a chave de boca: tecla [2]." : "Mire na bobina e segure o botão ESQUERDO até " + s.def.nm.ToString("F0") + " N·m. Pare aí, sem exagero!", at); }
            if (!Story.Has("tut_fluids") && !p.Driving && !(c.motor && c.motor.running)) { Bark("tut_fluid"); if (!c.BayOpen || !c.pots || !c.pots.Brake) return At("Antes da partida, olhe os líquidos: mire na tampa do tanque, na lateral do Fusca.", c.TankMouth); return At("Antes da partida, olhe os líquidos: mire no potinho transparente do freio, ao lado do motor. Ele mostra tudo que o carro tem.", c.pots.Brake.transform.position + Vector3.up * .05f); }
            Bark("tut_tight"); if (!p.Driving) return At("Agora a hora da verdade: entre no Fusca pela porta [E].", c.transform.TransformPoint(new Vector3(-c.def.wid / 2, 1, c.SeatPos(0).z + .2f))); return !c.ignitionOn ? "Ligue a ignição com [I]." : "Segure [K] para dar a partida.";
        }
        if (s.part)
        {
            if (!c.BayOpen) return At("Abra a tampa do motor do Fusca. Fica atrás! [E]", Hood(c).position); Bark("tut_lid");
            if (!Story.Has("tut_book") && s.torque >= 1) { if (!turned) { turned = true; BookPanel.GoTo("coil"); } return "Ele gira e não pega: falta faísca. Leia sobre a BOBINA no manual do Vovô: [B]."; } if (s.torque >= 1) { Bark("tut_book"); return At(p.tool != Tool.Wrench ? "Pegue a chave de boca: tecla [2]." : "Mire na bobina e segure o botão DIREITO para soltar os parafusos.", at); }
            return At(p.held ? "Largue o que está na mão com [G]." : "Solta! Agora tire a bobina com [E].", at);
        }
        var h = p.held as PartItem; if (h && h.def.fam == "coil") { if (h.cond > .5f) { Bark("tut_new"); return At("Encaixe a bobina nova: mire no lugar que brilha e clique com o ESQUERDO.", at); } Bark("tut_old"); return "Essa está queimada. Largue no chão com [G]."; }
        var it = Loose<PartItem>(x => x.slot == null && !x.held && x.def.fam == "coil" && x.cond > .95f); if (it) { lost = 0; return At("Pegue a bobina nova com [E].", it.transform.position + Vector3.up * .15f); }
        var bx = p.held as BoxItem ?? Loose<BoxItem>(x => x.parts.Contains(NewCoil.id)); if (bx) { lost = 0; return bx.held ? "Abra a caixa com [Q]." : At("A bobina nova está nessa caixa. Mire nela e abra com [Q].", bx.transform.position + Vector3.up * .4f); }
        lost += .4f; if (lost > 25) { lost = 0; Deliveries.I.Add(new List<string> { NewCoil.id }, true); } return "A Duda está trazendo uma bobina nova. Já, já chega.";
    }
    static readonly Dictionary<System.Type, KeyValuePair<Component, float>> cache = new Dictionary<System.Type, KeyValuePair<Component, float>>();
    /// First loose thing of a kind that passes the test; looks again at most three times a second.
    static T Loose<T>(System.Func<T, bool> f) where T : Component
    {
        KeyValuePair<Component, float> c; if (cache.TryGetValue(typeof(T), out c) && Time.time - c.Value < .35f && (!c.Key || f((T)c.Key))) return (T)c.Key;
        var r = Object.FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault(f); cache[typeof(T)] = new KeyValuePair<Component, float>(r, Time.time); return r;
    }
}
