using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A person you can talk to. Conversations come from Resources/Voice/_talk/<id>.txt, quests can add their own.
public class Npc : MonoBehaviour
{
    public string id, model; public Girl girl; Simple simple; static readonly List<Npc> all = new List<Npc>(); int away; float waveT;
    public static readonly HashSet<string> Travelling = new HashSet<string>();
    /// Put a character somewhere. id = character model id (also the key of their dialogue). role = which dialogue they start (defaults to id).
    public static Npc Place(string id, Transform parent, Vector3 pos, float yaw, Pose pose = Pose.Idle, string role = null)
    {
        var go = Kit.Node(parent, pos, "npc_" + (role ?? id), new Vector3(0, yaw, 0)); var n = go.AddComponent<Npc>(); n.id = role ?? id; n.model = id; var c = go.AddComponent<CapsuleCollider>(); c.height = 1.6f; c.radius = .27f; c.center = Vector3.up * .8f;
        n.girl = Girl.Spawn(id, go.transform, Vector3.zero, 0, pose) ?? Girl.Spawn(Stand(id), go.transform, Vector3.zero, 0, pose); if (n.girl) { n.girl.displayName = Cast.Name(n.id); int dye; if (Cast.Dye.TryGetValue(n.id, out dye) && n.girl.id == id && id.StartsWith("ped")) n.girl.Tint(Folk.Dyes[dye]); } n.simple = Simple.On(go, () => n.Hidden ? null : "[E] Conversar com " + Cast.Name(n.id) + (n.News ? "  <color=#ffd84d>!</color>" : ""), p => n.Speak(), 3); all.RemoveAll(x => !x); all.Add(n); return n;
    }
    /// Somebody to stand in while a model does not exist yet.
    static string Stand(string id) { return id == "tereza" || id == "carol" ? "akemi" : id == "kenji" || id == "tiao" || id == "vo" || id == "jo" ? "rafa" : id == "aya" ? "sakura" : id == "malu" || id == "iris" ? "luna" : id == "yumi" ? "yuki" : "bia"; }
    public static string ModelOf(string id) { string m; if (Cast.Models.TryGetValue(id, out m)) return m; return Resources.Load<GameObject>("Girls/" + id) ? id : Stand(id); }
    public static Npc Find(string id) { Npc far = null; float best = 1e9f; var p = Game.I && Game.I.player ? Game.I.player.transform.position : Vector3.zero; foreach (var n in all) if (n && n.id == id && !n.Hidden) { float d = (n.transform.position - p).sqrMagnitude; if (d < best) { best = d; far = n; } } return far; }
    public static Girl Body(string id) { if (Jobs.I && Jobs.I.cur != null && Jobs.I.cur.girl == id && Jobs.I.Body) return Jobs.I.Body; var n = Find(id); return n ? n.girl : null; }
    public bool Hidden { get { return away > 0; } }
    /// While somebody is on the road with their car they are not at their usual place.
    public static void Away(string id, bool on) { foreach (var n in all) if (n && n.id == id) { n.away = Mathf.Max(0, n.away + (on ? 1 : -1)); n.Show(); } }
    void Show() { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = !Hidden; var c = GetComponent<Collider>(); if (c) c.enabled = !Hidden; }
    public static void ResetAll() { all.RemoveAll(x => !x); foreach (var n in all) { n.away = 0; n.Show(); } }
    public bool News { get { return Quests.TalkFor(id) != null || Quests.HasOffer(id) || Fresh() != null; } }

    /// Next conversation we have not had yet. At most two new ones per day, so that friendships take time.
    public Convo Fresh() { return Fresh(id); }
    public static Convo Fresh(string id)
    {
        List<Convo> l; Talk.Load(); if (!Talk.Of.TryGetValue(id, out l) || Story.V("td_" + id) == Game.I.day && Story.V("tn_" + id) >= (Cast.Dye.ContainsKey(id) || id == "vick" ? 6 : 2)) return null; foreach (var c in l) if (c.auto && !Story.WasSeen(c.id) && Story.Ok(c.need, id)) return c; return null;
    }
    public static void Chat(string id, Npc n, Girl g)
    {
        var c = Fresh(id); if (c == null) { var l = Talk.Pool(id, "idle") ?? new Line { who = id, emo = "fun", text = "Aqui nada pegou fogo hoje. E na oficina?" }; var k = new Convo { id = "_idle", npc = id }; k.lines.Add(l); TalkPanel.Start(k, id, n, g); return; }
        if (Story.V("td_" + id) != Game.I.day) { Story.Set("td_" + id, Game.I.day); Story.Set("tn_" + id, 0); } Story.Add("tn_" + id, 1); TalkPanel.Start(c, id, n, g, () => Story.Love(id, 1));
    }
    public void Speak()
    {
        if (Hidden) return; Story.Set("met_" + id); var q = Quests.Mission(id); if (q != null) { TalkPanel.Start(q, id, this); return; }
        Hub(id, this, girl);
    }
    /// Greeting plus what you can do with this person.
    public static void Hub(string id, Npc n, Girl g)
    {
        var c = new Convo { id = "_hub", npc = id }; c.lines.Add(Talk.Pool(id, "hi") ?? new Line { who = id, emo = "happy", text = "Oi, Hana!" }); var o = new Line { choices = new List<Choice>() }; c.lines.Add(o);
        Story.Acts["_chat"] = () => { Game.I.Close(); Chat(id, n, g); }; Story.Acts["_gift"] = () => { Game.I.Close(); Game.I.Open(new GiftPanel(id, n, g)); };
        o.choices.Add(new Choice { text = Fresh(id) != null ? "Bater um papo  ✦" : "Conta: o que você quebrou hoje?", cmd = "act:_chat" }); foreach (var s in Services.For(id)) if (o.choices.Count < 3) { var f = s; Story.Acts["_srv" + o.choices.Count] = () => { Game.I.Close(); f.go(); }; o.choices.Add(new Choice { text = f.label, cmd = "act:_srv" + o.choices.Count }); }
        if (o.choices.Count < 3 && Gifts.All.Any(x => Story.V("g_" + x.id) > 0)) o.choices.Add(new Choice { text = "Trouxe um presente", cmd = "act:_gift" }); var bye = new Choice { text = "Só passei pra dar oi" }; var bl = Talk.Pool(id, "bye"); if (bl != null) bye.then.Add(bl); o.choices.Add(bye); TalkPanel.Start(c, id, n, g);
    }
    void Update()
    {
        waveT -= Time.deltaTime; if (waveT > 0 || Hidden || !girl) return; waveT = 1.5f; var p = Game.I.player; if (!p || Game.I.title) return; float d = Vector3.Distance(p.transform.position, transform.position);
        if (d < 5 && girl.pose == Pose.Idle && Story.Has("met_" + id) && Story.V("wave_" + id) != Game.I.day && !Game.I.Busy) { Story.Set("wave_" + id, Game.I.day); girl.pose = Pose.Wave; Voice.Play(id, "hi1", girl, .8f); waveT = 2.6f; Invoke("Unwave", 2.4f); }
    }
    void Unwave() { if (girl && girl.pose == Pose.Wave) girl.pose = Pose.Idle; }

    /// Whoever the world does not place gets a spot here.
    public static void EnsureCast(Transform root)
    {
        all.RemoveAll(x => !x); var spots = new Dictionary<string, Vector4> { { "tereza", new Vector4(-10.6f, .12f, 6.4f, 160) }, { "akemi", new Vector4(11.2f, .12f, 7f, 180) }, { "kenji", new Vector4(29.5f, .12f, 6.6f, 200) }, { "malu", new Vector4(22.8f, .12f, 7.2f, 180) }, { "rafa", new Vector4(-19.5f, .12f, 6.6f, 170) }, { "cris", new Vector4(-46, .12f, 6.4f, 160) }, { "lara", new Vector4(-52, .12f, 6.8f, 180) }, { "iris", new Vector4(8.3f, .12f, 6.9f, 200) }, { "carol", new Vector4(-22.5f, .12f, -6.4f, 0) }, { "nina", new Vector4(31.5f, .12f, -6.4f, 10) }, { "duda", new Vector4(9.0f, .12f, 6.6f, 215) }, { "tiao", new Vector4(Layout.Junkyard.x + 3, .1f, Layout.Junkyard.z + 1, 0) }, { "aya", new Vector4(Layout.TrackGate.x - 3, .1f, Layout.TrackGate.z + 4.5f, 230) }, { "jo", new Vector4(Layout.TrackGate.x - 5, .1f, Layout.TrackGate.z + 5, 200) }, { "yuki", new Vector4(-60.5f, .12f, 7f, 180) }, { "yumi", new Vector4(93, .12f, -8.5f, 10) }, { "bia", new Vector4(66, .12f, 6.6f, 190) }, { "luna", new Vector4(37, .12f, -6.6f, 10) }, { "sakura", new Vector4(44.5f, .12f, -6.8f, 5) }, { "mika", new Vector4(51.6f, .12f, -6.8f, 350) },
            { "zoe", new Vector4(-55.4f, .12f, 6.6f, 170) }, { "mel", new Vector4(13.4f, .12f, 6.4f, 190) }, { "jade", new Vector4(31.8f, .12f, 6.9f, 185) }, { "rin", new Vector4(Layout.TrackGate.x - 8.5f, .1f, Layout.TrackGate.z + 5.5f, 160) }, { "kaori", new Vector4(Layout.TrackGate.x - 1, .1f, Layout.TrackGate.z + 6.2f, 215) }, { "clara", new Vector4(-262, Land.Y(-262, -262) + .02f, -262, 0) }, { "helena", new Vector4(-118, Land.Y(-118, 268) + .02f, 268, 180) }, { "valentina", new Vector4(-115, Land.Y(-115, 268) + .02f, 268, 180) } };
        foreach (var s in spots) if (!all.Any(n => n.id == s.Key) && Cast.All.ContainsKey(s.Key)) Place(s.Key, root, new Vector3(s.Value.x, s.Value.y, s.Value.z), s.Value.w);
    }
}

/// Things people do for you, shown as an answer when you talk to them.
public static class Services
{
    public class S { public string who, label; public System.Func<bool> when; public System.Action go; }
    static readonly List<S> list = new List<S>(); public static void Add(string who, string label, System.Action go, System.Func<bool> when = null) { list.RemoveAll(s => s.who == who && s.label == label); list.Add(new S { who = who, label = label, go = go, when = when }); }
    public static IEnumerable<S> For(string who) { return list.Where(s => s.who == who && (s.when == null || s.when())); }
}

/// Choosing a present from the backpack.
public class GiftPanel : IPanel
{
    readonly string who; readonly Npc n; readonly Girl g; public GiftPanel(string w, Npc np, Girl gi) { who = w; n = np; g = gi; if (g) StoryMind.I.LookAt(g); }
    public void OnClose() { StoryMind.I.LookAt(null); }
    public void Draw()
    {
        var l = Gifts.All.Where(x => Story.V("g_" + x.id) > 0).ToList(); UI.Panel(new Rect(560, 300, 800, 130 + Mathf.Max(1, (l.Count + 1) / 2) * 92)); UI.L(new Rect(600, 318, 700, 50), "Um presente para " + Cast.Name(who), UI.H2);
        for (int i = 0; i < l.Count; i++) if (UI.Button(new Rect(600 + i % 2 * 370, 382 + i / 2 * 92, 354, 82), "<b>" + l[i].name + "</b>  x" + Story.V("g_" + l[i].id) + "\n<size=17>" + l[i].note + "</size>")) { Game.I.Close(); Give(who, l[i].id, n, g); return; }
    }
    public static void Give(string who, string gift, Npc n, Girl g)
    {
        var c = Cast.Get(who); if (Story.V("gd_" + who) == Game.I.day) { var k0 = new Convo { id = "_gift", npc = who }; k0.lines.Add(new Line { who = who, emo = "shy", text = "Outro? Calma, ainda estou namorando o primeiro. Traz amanhã." }); TalkPanel.Start(k0, who, n, g); return; }
        Story.Set("gd_" + who, Game.I.day); Story.Add("g_" + gift, -1); int lvl = c.love.Split(' ').Contains(gift) ? 3 : c.like.Split(' ').Contains(gift) ? 2 : 1; var k = new Convo { id = "_gift", npc = who }; k.lines.Add(new Line { cmd = "+" + (lvl == 3 ? 4 : lvl) }); k.lines.Add(Talk.Pool(who, "gift" + lvl) ?? new Line { who = who, emo = lvl == 3 ? "surprised" : "happy", text = lvl == 3 ? "Para! Quem te contou?! Eu AMO isso!" : lvl == 2 ? "Ó, que coisa boa. Ganhei o dia." : "Lembrou de mim? Vou fingir que não fiquei boba." }); if (lvl == 3) Story.Set("loved_" + who); StoryBus.Fire("gift:" + who, lvl); TalkPanel.Start(k, who, n, g);
    }
}
