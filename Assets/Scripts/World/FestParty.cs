using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The four festivals on the bare ground beside the church. Local places: x east, z north, zero = middle of the ground.
public abstract class Party : Venue
{
    protected Vector3 L(float x, float z, float y = .02f) { return O + new Vector3(x, y, z); }
    protected static Material M(string h, float s = .25f, float m = 0) { return Buildings.M(h, s, m); }
    protected void Do(Action a) { steps.Add(a); } protected void Folks(Action a) { folk.Add(a); }
    protected Transform cars; readonly Dictionary<string, Transform> stall = new Dictionary<string, Transform>();
    protected Transform Car_(string id, string col, Vector3 p, float yaw, float dirt = .02f) { if (!cars) { cars = Kit.Node(root, Vector3.zero, "carros").transform; } return Bits.ParkedCar(cars, id, col, p, yaw, dirt); }
    /// West side stalls 0..2, north side 3..4.
    protected Transform Stall(int k, string name, string sub, string a, string b) { var p = k < 3 ? L(-8.7f, -9.6f + k * 5.4f) : L(k == 3 ? -4.4f : 3.6f, 12.1f); return stall[k.ToString()] = FestKit.Stall(st, p, k < 3 ? -90 : 0, name, sub, a, b); }
    protected Transform At(int k) { return stall[k.ToString()]; }
    /// Behind the counter of a stall.
    protected Vector3 Behind(int k, float x = 0) { return At(k).TransformPoint(new Vector3(x, 0, .25f)); } protected float Face(int k) { return k < 3 ? 90 : 180; }
    /// Something usable at a counter.
    protected void Game_(int k, float x, Func<string> prompt, Action use) { var g = Kit.Trigger(root, At(k).TransformPoint(new Vector3(x, .9f, -.72f)), k < 3 ? new Vector3(.5f, 1, 1.2f) : new Vector3(1.2f, 1, .5f), "jogo").gameObject; Simple.On(g, () => Fest.Open(ev) ? prompt() : null, p => { if (Fest.Open(ev)) use(); }, 3); }
    protected void Frame(string title, string sub, string bg, string fg, string c1, string c2, string pole, string[] flags, string[] bulbs)
    {
        Do(() => FestKit.Arch(st, L(10.3f, -8), -90, 5, title, sub, bg, fg, c1, c2)); FestKit.Strings(this, pole, flags, bulbs); songAt = L(-1, 9, 1.4f);
        Do(() => { var b = Kit.Node(root, new Vector3(-106.4f, .12f, 9.3f), "cartaz", new Vector3(0, 158, 0)).transform; foreach (int s in new[] { -1, 1 }) Kit.Box(b, new Vector3(s * .42f, .7f, .03f), new Vector3(.05f, 1.4f, .05f), FestKit.Wood, false); Kit.Box(b, new Vector3(0, 1.05f, 0), new Vector3(1, .9f, .04f), M(bg, .3f)); foreach (int s in new[] { -1, 1 }) { var e = new Vector3(0, s < 0 ? 0 : 180, 0); Kit.Text(b, new Vector3(0, 1.28f, s * .026f), title, Mathf.Min(.15f, .9f / (title.Length * .6f)), Kit.Hex(fg), e); Kit.Text(b, new Vector3(0, 1.02f, s * .026f), "Largo da Igreja\ndas " + ev.open.ToString("0") + "h à meia-noite", .085f, Kit.Hex(fg), e); } Simple.On(b.gameObject, () => "[E] Ver o calendário da Vila", p => Game.I.Open(new Fest.Panel()), 3); });
    }
    protected void Tables(params Vector2[] at) { string[] c = { "f6c915", "e8447c", "3aa6e0" }; for (int i = 0; i < at.Length; i++) { int k = i; Do(() => FestKit.Table(st, L(at[k].x, at[k].y, 0), k * 25, c[k % 3])); } }
}

/// Beetles in every colour, a pushing match, a quiz and pastel.
public class PartyFusca : Party
{
    Transform push; Vector3 a, b;
    public override void Decor()
    {
        song = "forro_radio"; Frame("FESTA DO FUSCA", "motor atrás, alegria na frente", "2f7fa8", "fff2c0", "6fc3df", "f4f0e4", "f4f0e4", new[] { "6fc3df", "ffd23a", "f4f0e4", "e8604a" }, new[] { "ffe2a0", "bfe8ff" });
        Do(() => { Stall(0, "PASTEL DA ZEFA", "carne, queijo e vento", "e8604a", "f4f0e4"); FestKit.Food(this, At(0), -.7f, "Pastel de feira", 8, 26, 2, "zefa", t => FestKit.Goods_(t, "pastel", 3, 1.1f), "Cuidado que o recheio é da temperatura do motor!", "O segredo é o tacho. O tacho é de 1983."); FestKit.Food(this, At(0), .6f, "Caldo de cana", 6, 8, 8, "zefa", t => FestKit.Goods_(t, "copo_suco", 3), "Isso levanta até Fusca sem bateria."); });
        Do(() => { Stall(1, "CLUBE DO FUSCA", "quiz, chaveiros e histórias", "2f7fa8", "f4f0e4"); FestKit.Goods_(Kit.Node(st, At(1).TransformPoint(new Vector3(-.8f, 1, -.5f)), "x").transform, "livro_aberto", 1); Game_(1, .3f, () => "[E] Quiz do Fusca  " + Game.Brl(3), () => FestGames.Play(3, "Quiz do Fusca", () => new Quiz())); });
        Do(() => { Stall(2, "PEÇAS & SAUDADES", "tudo usado, tudo verdadeiro", "ffd23a", "f4f0e4"); var t = Kit.Node(st, At(2).TransformPoint(new Vector3(0, 1, -.55f)), "x", new Vector3(0, -90, 0)).transform; Goods.Put("filtro_ar", t, new Vector3(-1, 0, 0)); Goods.Put("pistao", t, new Vector3(-.5f, 0, 0), 20); Goods.Put("pistao", t, new Vector3(-.3f, 0, .1f), 80); Goods.Put("motor_1l", t, new Vector3(.2f, 0, 0)); Goods.Put("radio", t, new Vector3(.8f, 0, .05f), 10); });
        string[] c = { "fusca:e8d9a0:-5.4:8.6:165", "fusca:c0303a:-1.9:9.6:175", "fusca:f4f4f0:1.6:9.8:180", "fusca:2f8a5a:5.1:9.2:190", "brasilia:e0a02c:7.9:5.2:232", "puma:8a3fa0:-6.6:4.6:120" }; for (int k = 0; k < c.Length; k++) { var q = c[k].Split(':'); Func<int, float> F = i => float.Parse(q[i], System.Globalization.CultureInfo.InvariantCulture); Do(() => Car_(q[0], q[1], L(F(2), F(3), 0), F(4))); }
        Do(() => { a = L(-3.2f, 1.6f, 0); b = L(3.6f, 1.6f, 0); push = Car_("fusca", "ff8fb8", (a + b) / 2, 90); foreach (float x in new[] { -5.6f, 6f }) Kit.Box(st, L(x, 1.6f, .012f), new Vector3(.14f, .012f, 3.4f), M("f4f0e4", .1f), false); });
        Do(() => { var g = Kit.Trigger(root, L(.2f, -.2f, .9f), new Vector3(2.6f, 1.6f, .7f), "empurra").gameObject; Simple.On(g, () => Fest.Open(ev) ? "[E] Empurra-empurra de Fusca  " + Game.Brl(5) + "\nVila contra o Clube" : null, p => { if (Fest.Open(ev)) FestGames.Play(5, "Empurra-empurra", () => new Empurra { car = push, a = a, b = b }); }, 3.2f); });
        Tables(new Vector2(3.2f, -12), new Vector2(7, -12.2f), new Vector2(-2.4f, -11.8f));
    }
    public override void People()
    {
        Folks(() => Person("zefa", Behind(0), Face(0), Pose.Work, "flor:ffd23a")); Folks(() => Person("valdemar", Behind(1), Face(1), Pose.HandsOnHips, "cap")); Folks(() => Neighbour("tereza", L(3.7f, 6.9f), 200, Pose.HandsBehind, "strawhat"));
        Folks(() => Guest("ped07:4", L(-3.3f, .5f), 60, Pose.Stretch, "cap", "Eu empurro Fusca desde os quinze. Nunca por esporte, sempre por necessidade.", "O segredo é a perna. E o Fusca estar em ponto morto.")); Folks(() => Guest("ped12:2", L(-4.1f, 2.5f), 90, Pose.ArmsCrossed, null, "O Clube nunca perdeu! Quer dizer, perdeu em 2009, 2011 e no mês passado."));
        Folks(() => Guest("ped05:3", L(-1, 6.8f), 0, Pose.Point, "sunglasses", "Vermelho original de fábrica, viu? Olha a plaquinha!", "O meu pega de primeira. Hoje.")); Folks(() => Guest("ped02", L(1.2f, 7), 20, Pose.Think, null, "Meu avô teve um. Meu pai teve um. Eu tenho uma bicicleta, mas é azul.")); Folks(() => Guest("ped01:6", L(3.6f, -10.9f), 200, Pose.Laugh, null, "Doze pessoas num Fusca! Eu vi! Eu era a décima terceira."));
        Folks(() => Guest("ped09:1", L(6.2f, -11.2f), 150, Pose.Drink, null, "Vim pelo pastel, fiquei pelo pastel.")); Folks(() => Guest("ped04:3", Behind(2), Face(2), Pose.Idle, "beret", "Tudo peça original. Não funciona, mas é original.", "Esse filtro já respirou o ar de 1972."));
    }
}

/// Block party around a decorated Kombi with loudspeakers.
public class PartyCarnaval : Party
{
    readonly List<ParticleSystem> cannon = new List<ParticleSystem>(); readonly List<Light> disco = new List<Light>(); readonly HashSet<Girl> thrown = new HashSet<Girl>(); int paper; float t;
    public override void Decor()
    {
        song = "marchinha"; Frame("CARNAVAL DA VILA", "Unidos do Escapamento", "6a2a9a", "ffe27a", "e86ad0", "ffd23a", "e86ad0", new[] { "e86ad0", "ffd23a", "3aa6e0", "58cf7a", "ff7a4a" }, new[] { "ff8fe0", "8fe0ff", "ffe27a", "9affa8" });
        Do(() => Car_("kombi", "e86ad0", L(0, 8.4f, 0), 90)); Do(() =>
        {
            var n = Kit.Node(st, L(0, 8.4f, 0), "trio").transform; float y = PartDB.Car("kombi").hgt + .06f; Buildings.Bx(n, -2.1f, 2.1f, y, y + .08f, -.95f, .95f, FestKit.Wood, true); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { Kit.Cyl(n, new Vector3(x * 2.05f, y + .5f, z * .9f), .025f, .95f, M("ffd23a", .6f, .5f), null, false, 8); Kit.Cyl(n, new Vector3(x * 2.05f, y / 2, z * .9f), .03f, y, M("8b9196", .4f, .6f), null, false, 8); } foreach (int z in new[] { -1, 1 }) foreach (float h in new[] { .5f, .95f }) Kit.Cyl(n, new Vector3(0, y + h, z * .9f), .02f, 4.1f, M("ffd23a", .6f, .5f), new Vector3(0, 0, 90), false, 6);
            Buildings.Sign(n, -1.9f, 1.9f, y - .5f, y + .02f, -.98f, " ", "6a2a9a", "ffe27a"); Kit.Text(n, new Vector3(0, y - .24f, -1.09f), "UNIDOS DO ESCAPAMENTO", .235f, Kit.Hex("ffe27a")); foreach (int s in new[] { -1, 1 }) FestKit.Speakers(n, new Vector3(s * 1.65f, y + .08f, 0), 0, 1); for (int i = 0; i < 9; i++) Kit.Ball(n, new Vector3((i - 4) * .5f, y + .98f, -.93f), Vector3.one * .1f, Kit.Glow(Kit.Hex(new[] { "ff5fc0", "5fd0ff", "ffd23a", "6aff8a" }[i % 4]), 2)); foreach (int s in new[] { -1, 1 }) FestKit.Speakers(st, L(s * 3.6f, 7.6f), s * -18, 3); Goods.Put("caixa_som", n, new Vector3(0, y + .08f, .5f));
        });
        Do(() => { cannon.AddRange(FestKit.Cannon(root, L(-2.4f, 8, 3), 22)); cannon.AddRange(FestKit.Cannon(root, L(2.4f, 8, 3), 22)); foreach (var q in new[] { "ff5fc0", "5fd0ff" }) disco.Add(Lamp(L(disco.Count * 5 - 2.5f, 5.4f, 3.2f), q, 10, 1.8f)); });
        Do(() => { Stall(0, "AÇAÍ & COCO", "gelado, como o bloco não é", "7a3fa0", "f4f0e4"); FestKit.Food(this, At(0), -.6f, "Açaí na tigela", 14, 26, 6, "zefa", t => FestKit.Bowls(t, "3a1440", "e86ad0"), "Com granola! E com pressa, que derrete.", "A língua fica roxa. Combina com o bloco."); FestKit.Food(this, At(0), .7f, "Água de coco", 7, 6, 10, "zefa", t => { for (int i = 0; i < 3; i++) { Kit.Ball(t, new Vector3((i - 1) * .2f, .09f, 0), Vector3.one * .19f, M("6fae4a", .3f)); Kit.Cyl(t, new Vector3((i - 1) * .2f + .02f, .22f, 0), .006f, .14f, M("e8447c", .4f), new Vector3(0, 0, -15), false, 6); } }, "Carnaval é na água de coco, minha filha!"); });
        Do(() => { Stall(1, "CONFETE", "de graça: o papel é jornal", "ffd23a", "e86ad0"); var t = Kit.Node(st, At(1).TransformPoint(new Vector3(0, 1, -.55f)), "x").transform; string[] c = { "ff5fa2", "ffd23a", "43b7ea", "58cf7a" }; for (int i = 0; i < 4; i++) { Kit.Cone(t, new Vector3(0, .07f, (i - 1.5f) * .55f), .12f, .17f, .14f, M("a8703c", .1f), null, 14); Kit.Ball(t, new Vector3(0, .13f, (i - 1.5f) * .55f), new Vector3(.3f, .1f, .3f), M(c[i], .1f)); } Game_(1, 0, () => paper > 0 ? "Você ainda tem " + paper + " punhados de confete\nAponte para alguém e jogue" : "[E] Encher os bolsos de confete", () => { if (paper > 0) return; paper = 8; thrown.Clear(); Sfx.Play("paper"); Game.I.Say("Bolsos cheios! Acerte 6 foliões com confete.", UI.Yellow); }); });
        Do(() => { Stall(2, "MARCHINHA", "dance com o bloco e ganhe", "3aa6e0", "ffd23a"); Game_(2, 0, () => "[E] Dançar a marchinha com o bloco", () => Game.I.Open(new Ritmo("carnaval", "marcha", "Marchinha do Escapamento", 136, 26, "O bloco inteiro copiou o seu passo. Até o passo errado.", () => FestKit.Confetti(Game.I.player.transform.position + Vector3.up * 1.6f, 60), "Ô abre a garagem!", "Que eu quero passar!", "Meu carro é velho...", "Mas não vai parar!"))); });
        Tables(new Vector2(3.6f, -12), new Vector2(7.2f, -12.2f));
    }
    public override void People()
    {
        Folks(() => Person("zefa", Behind(0), Face(0), Pose.Work, "peruca:e86ad0")); Folks(() => Person("jurema", Behind(2), Face(2), Pose.Cheer, "bobo")); Folks(() => { var n = Neighbour("jade", L(4.6f, 4.4f), 215, Pose.Dance, "djphones"); }); Folks(() => { var g = Guest("ped09:5", L(0, 8.4f, PartDB.Car("kombi").hgt + .16f), 180, Pose.Cheer, "cartola:6a2a9a", "Alô, Vila!"); if (g) dancers.Add(g); });
        string[] c = { "ped01:1:-3.6:3.2:bobo", "ped02:3:-1.4:2.2:peruca:3aa6e0", "ped05:5:.9:3.4:crown", "ped08:4:3:2:peruca:58cf7a", "ped10:3:-2.2:5:catears", "ped07:1:2.2:5.2:cartola:e8447c", "ped11:2:-5:5.4:bobo" }; string[] say = { "Hoje eu não troco óleo, não troco pneu, só troco de fantasia!", "Eu vim de peruca azul. A peruca veio porque quis.", "Essa Kombi canta melhor desafinada!", "Cuidado com o pé! O meu e o seu.", "Miau! Quer dizer: evoé!", "Meu chapéu cabe um pastel. Testei agora há pouco.", "O bloco sai às oito. Ou às nove. O bloco já saiu?" };
        for (int k = 0; k < c.Length; k++) { int i = k; Folks(() => { var q = c[i].Split(new[] { ':' }, 5); var I = System.Globalization.CultureInfo.InvariantCulture; var g = Guest(q[0] + ":" + q[1], L(float.Parse(q[2], I), float.Parse(q[3], I)), 180 + i * 23, Pose.Dance, q[4], say[i]); if (g) dancers.Add(g); }); }
        Folks(() => Guest("ped12:4", Behind(1), Face(1), Pose.Clap, "sunglasses", "Confete é jornal picado. Notícia velha virando festa!", "Joga para cima, não no pastel da Zefa."));
    }
    protected override string GuestPrompt(Girl g) { return paper > 0 && !thrown.Contains(g) ? "[E] Jogar confete!  (" + paper + ")" : null; }
    protected override bool GuestUse(Girl g) { if (paper <= 0 || thrown.Contains(g)) return false; paper--; thrown.Add(g); FestKit.Confetti(g.transform.position + Vector3.up * 1.75f, 45, 2.4f); g.Emote("Joy", 3); g.pose = Pose.Cheer; Game.I.Say("Pegou! " + thrown.Count + "/6", UI.Pink); if (thrown.Count == 6) { paper = 0; FestGames.Won("carnaval", "confete", 25, "Seis foliões coloridos. A rua agradece, a vassoura não."); } return true; }
    public override void Tick(float dt) { t += dt; bool on = Fest.Open(ev) && peopled; foreach (var c in cannon) { var e = c.emission; if (e.enabled != on) e.enabled = on; } for (int i = 0; i < disco.Count; i++) if (disco[i].enabled) disco[i].color = Color.HSVToRGB(Mathf.Repeat(t * .13f + i * .4f, 1), .55f, 1); }
}

/// Bonfire, square dance, paper fish and love letters.
public class PartyJunina : Party
{
    Transform ring; ParticleSystem fire; AudioSource crackle; float t; static readonly Vector2 F = new Vector2(1, 3.6f);
    public override void Decor()
    {
        song = "arraial"; Frame("ARRAIÁ DA VILA", "anarriê, alavantú e óleo novo", "b8402a", "ffe9b0", "ffb52e", "d8402a", "8a5a34", new[] { "ff5f4a", "ffd23a", "4ab0e0", "6acf6a", "f090c0" }, new[] { "ffc870", "ffe2a0" });
        Do(() => { var w = M("5a3d26", .08f); var n = Kit.Node(st, L(F.x, F.y), "fogueira").transform; for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) Kit.Cyl(n, i % 2 == 0 ? new Vector3(s * .42f, .1f + i * .17f, 0) : new Vector3(0, .1f + i * .17f, s * .42f), .085f, 1.25f - i * .06f, w, i % 2 == 0 ? new Vector3(90, 0, 0) : new Vector3(0, 0, 90), false, 9); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; Kit.Ball(n, new Vector3(Mathf.Cos(a) * 1.25f, .06f, Mathf.Sin(a) * 1.25f), new Vector3(.3f, .2f, .24f), M("8f8a80", .1f), new Vector3(0, i * 40, 0)); } Deco.Col(n, new Vector3(0, .6f, 0), new Vector3(1.9f, 1.2f, 1.9f)); });
        Do(() => { fire = Fx.Flames(root, L(F.x, F.y, 1)); var s = fire.shape; s.radius = .38f; var m = fire.main; m.startSizeMultiplier = 1; crackle = Sfx.Loop("fire", root, L(F.x, F.y, 1), 0, 28); Lamp(L(F.x, F.y, 2.2f), "ff9a4a", 16, 2.4f); });
        Do(() => { Stall(0, "QUENTÃO & CIA", "sem álcool, com gengibre", "d8402a", "ffd23a"); FestKit.Food(this, At(0), -.6f, "Quentão da Zefa", 6, 4, 14, "zefa", t => FestKit.Pot(t, "7a1a2a"), "Gengibre, cravo e canela. Quem dirige bebe tranquilo!", "Se ardeu, está certo."); FestKit.Food(this, At(0), .7f, "Canjica com canela", 9, 28, 3, "zefa", t => FestKit.Bowls(t, "fbf6e6"), "Leite de coco de verdade. E amendoim escondido."); });
        Do(() => { Stall(1, "PAMONHA DA LARA", "doce, salgada e enrolada", "6aae3a", "ffe9b0"); FestKit.Food(this, At(1), -.7f, "Pamonha quentinha", 8, 32, 2, "lara", FestKit.Pamonha, "Pamonha, pamonha, pamonha! Eu falo três vezes porque funciona."); FestKit.Food(this, At(1), .7f, "Milho cozido", 6, 20, 2, "lara", FestKit.Corn, "Do sítio direto para a sua blusa. Come com guardanapo!"); });
        Do(() => { Stall(3, "PESCARIA", "peixe de papel, prêmio de verdade", "3a8fd0", "ffe9b0"); Game_(3, 0, () => "[E] Pescaria  " + Game.Brl(5), () => FestGames.Play(5, "Pescaria", () => new Pescaria())); });
        Do(() => { Stall(4, "CORREIO ELEGANTE", "a gente entrega e não conta", "e8609a", "fff2f6"); Game_(4, 0, () => Correio.Can ? "[E] Mandar um correio elegante" : "Um bilhete por dia\nA Zulmira já saiu com o seu", () => { if (Correio.Can) Game.I.Open(new Correio()); }); });
        Do(() => { Stall(2, "QUADRILHA", "inscreva-se aqui, com par ou sem", "ffd23a", "d8402a"); Game_(2, 0, () => "[E] Entrar na quadrilha", () => Game.I.Open(new Ritmo("junina", "quadrilha", "Quadrilha da Vila", 126, 26, "Anarriê! Você não pisou em ninguém. Quase ninguém.", null, "Olha a chuva!", "É mentira!", "Olha a cobra!", "Já passou!", "Anarriê!"))); });
        Do(() => { var hay = Kit.Pbr("curly_teddy_natural", .8f, Kit.Hex("e8c46a") * 1.2f, .1f, 1.5f, .25f); foreach (var q in new[] { new Vector3(7.6f, 6.4f, 20), new Vector3(8, 1, -8), new Vector3(-5.8f, 7.8f, 50), new Vector3(5.4f, 9.3f, 78) }) { Kit.Box(st, L(q.x, q.y, .24f), new Vector3(1.15f, .46f, .55f), hay, true, new Vector3(0, q.z, 0)); } Kit.Box(st, L(8, 1.02f, .68f), new Vector3(1, .42f, .5f), hay, true, new Vector3(0, 6, 0)); });
        Tables(new Vector2(3.2f, -12), new Vector2(7, -12.2f), new Vector2(-2.4f, -11.8f));
    }
    public override void People()
    {
        Folks(() => { ring = Kit.Node(crowd, L(F.x, F.y), "roda").transform; }); string[] c = { "ped01:3", "ped02:4", "ped05:1", "ped07:2", "ped08:5", "ped12:3", "ped10:0", "ped04:2" }; string[] say = { "Meu par pisou no meu pé. O meu par sou eu.", "Alavantú! Anarriê! Não sei o que é, mas eu vou.", "Esse vestido tem doze retalhos e uma flanela da oficina.", "Bigode de rolha queimada. A rolha era de radiador.", "Olha a cobra! ...Era mangueira." };
        for (int k = 0; k < 8; k++) { int i = k; Folks(() => { float a = i * 45 * Mathf.Deg2Rad; var g = Guest(c[i], L(F.x + Mathf.Cos(a) * 4.1f, F.y + Mathf.Sin(a) * 4.1f), -i * 45, Pose.Idle, i % 2 == 0 ? "strawhat+flor:ff6fb0" : "strawhat", say[i % say.Length]); if (g) { g.transform.parent.SetParent(ring, true); g.lookAtPlayer = false; dancers.Add(g); } }); }
        Folks(() => Person("zefa", Behind(0), Face(0), Pose.Work, "strawhat")); Folks(() => Neighbour("lara", Behind(1), Face(1), Pose.Idle, "strawhat")); Folks(() => Person("juca", Behind(2), Face(2), Pose.Cheer, "strawhat")); Folks(() => Person("zulmira", Behind(4), Face(4), Pose.Phone, "flor:ff5fa2")); Folks(() => Guest("ped09:4", Behind(3), Face(3), Pose.Idle, "strawhat", "O peixe rosa vale três. O rosa também é o mais esperto.", "Não vale usar ímã. Já tentaram."));
        Folks(() => Guest("ped06:3", L(6, -11.1f), 160, Pose.Drink, "strawhat", "No meu tempo a fogueira era maior. E eu também."));
    }
    public override void Tick(float dt)
    {
        t += dt; bool on = Fest.Open(ev) || Fest.Up == ev && Game.I.hour > 17; if (fire) { var e = fire.emission; e.rateOverTime = on ? 42 : 0; } if (crackle) crackle.volume = on ? .5f * Settings.SfxVol : 0; if (!ring || !peopled || Game.I.panel is Ritmo || Game.I.panel is TalkPanel) { foreach (var g in dancers) if (g && g.speed > 0) g.speed = 0; return; }
        bool walk = Mathf.Repeat(t, 15) < 9.5f; if (walk) { ring.Rotate(0, -13.5f * dt, 0); } foreach (var g in dancers) if (g) { g.speed = walk ? .97f : 0; if (!walk && g.pose == Pose.Idle) g.pose = Mathf.Repeat(t, 30) < 15 ? Pose.Clap : Pose.Dance; else if (walk && g.pose != Pose.Idle) g.pose = Pose.Idle; }
    }
}

/// The big tree, wrapping presents, lost ornaments, and Father Christmas in an old Opala at five.
public class PartyNatal : Party
{
    Transform car; float drive = -1; Vector3[] way; readonly List<Transform> wheels = new List<Transform>(); AudioSource eng; bool there; readonly List<GameObject> balls = new List<GameObject>(); int found; Transform star;
    static readonly Vector3[] lost = { new Vector3(-93.4f, .28f, 26.4f), new Vector3(-101.4f, .28f, 27), new Vector3(-97, .88f, 17.6f), new Vector3(-129.6f, .14f, 45.2f), new Vector3(-113.2f, .14f, 45.4f), new Vector3(-126.4f, .14f, 19.6f) }; static readonly string[] cols = { "e8303a", "ffd23a", "3aa6e0", "e86ad0", "58cf7a", "ff8a3a" };
    public override void Decor()
    {
        song = "natal_vila"; Frame("NATAL DA VILA", "tem espaço na mesa e na garagem", "1f7a46", "fff2d0", "d8262c", "f8f4ea", "1f7a46", new[] { "d8262c", "f8f4ea", "2f9a5a" }, new[] { "ffd27a", "ff7a6a", "8affa0", "8ad0ff" }); way = new[] { L(-20.6f, -13.6f, 0), L(-10, -13.6f, 0), L(-3.5f, -12.6f, 0), L(1.5f, -8.6f, 0), L(5.6f, -3.2f, 0) };
        Do(() =>
        {
            var n = Kit.Node(st, L(-.5f, 5.6f, 0), "arvore").transform; Kit.Cyl(n, new Vector3(0, .5f, 0), .26f, 1.2f, M("5a3d26", .08f), null, false, 12); Kit.Cone(n, new Vector3(0, .24f, 0), .75f, .6f, .48f, M("8a3a2a", .3f), null, 16); string[] g = { "1f6a3a", "237444", "1f6a3a", "2a7f4c", "237444", "2f8a54" }; for (int i = 0; i < 6; i++) { float r = 2.5f - i * .4f; Kit.Cone(n, new Vector3(0, 1.45f + i * .95f, 0), r, r * .3f, 1.45f, M(g[i], .08f), new Vector3(0, i * 17, 0), 13); }
            for (int i = 0; i < 74; i++) { float u = (i + .5f) / 74, y = .95f + u * 5.9f, r = Mathf.Lerp(2.42f, .2f, u) * (1 - .12f * Mathf.Repeat(y / .95f, 1)), a = i * 2.39996f; var p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); if (i % 3 == 0) Kit.Ball(n, p, Vector3.one * .17f, M(cols[i / 3 % 6], .85f, .3f)); else Kit.Ball(n, p, Vector3.one * .06f, Kit.Glow(Kit.Hex(new[] { "ffd27a", "ff7a6a", "8affa0", "8ad0ff" }[i % 4]), 2.2f)); } Deco.Col(n, new Vector3(0, 1.4f, 0), new Vector3(2.4f, 2.8f, 2.4f));
            for (int i = 0; i < 11; i++) { float a = i * .571f, s = .26f + i % 4 * .07f; var q = Kit.Node(n, new Vector3(Mathf.Cos(a) * (2 + i % 2 * .35f), 0, Mathf.Sin(a) * (2 + i % 2 * .35f)), "presente", new Vector3(0, i * 31, 0)).transform; Kit.Box(q, new Vector3(0, s / 2, 0), new Vector3(s * 1.2f, s, s), M(cols[i % 6], .4f), false); Kit.Box(q, new Vector3(0, s / 2, 0), new Vector3(s * .2f, s + .012f, s + .012f), M("fff6e0", .4f), false); Kit.Box(q, new Vector3(0, s / 2, 0), new Vector3(s * 1.2f + .012f, s + .014f, s * .2f), M("fff6e0", .4f), false); foreach (int z in new[] { -1, 1 }) Kit.Ball(q, new Vector3(z * .05f, s + .03f, 0), new Vector3(.1f, .06f, .05f), M("fff6e0", .4f), new Vector3(0, 0, z * 25)); }
        });
        Do(() => { star = Kit.Node(root, L(-.5f, 5.6f, 7.35f), "estrela").transform; var m = Kit.Glow(Kit.Hex("ffd84d"), Story.Has("fg_natal_enfeites") ? 3 : .8f); for (int i = 0; i < 5; i++) Kit.Cone(star, Quaternion.Euler(0, 0, i * 72) * new Vector3(0, .22f, 0), .13f, .005f, .34f, m, new Vector3(0, 0, i * 72), 5); Kit.Ball(star, Vector3.zero, new Vector3(.3f, .3f, .16f), m); Lamp(L(-.5f, 2.6f, 3), "ffd9a0", 12, 1.6f); });
        Do(() => { Stall(0, "RABANADA", "a primeira é sempre pouca", "d8262c", "f8f4ea"); FestKit.Food(this, At(0), -.6f, "Rabanada com canela", 8, 26, 3, "zefa", t => FestKit.Goods_(t, "pao", 3, .9f), "Pão velho e carinho novo. É a receita inteira.", "Uma para você, uma para o caminho."); FestKit.Food(this, At(0), .7f, "Chocolate quente", 7, 10, 12, "zefa", t => FestKit.Goods_(t, "xicara", 3), "Trinta graus lá fora e o povo pedindo chocolate quente. Eu faço."); });
        Do(() => { Stall(1, "EMBRULHO SOLIDÁRIO", "presentes para o abrigo", "1f7a46", "f8f4ea"); var t = Kit.Node(st, At(1).TransformPoint(new Vector3(0, 1, -.55f)), "x").transform; for (int i = 0; i < 4; i++) Kit.Box(t, new Vector3(0, .1f, (i - 1.5f) * .6f), new Vector3(.24f, .2f, .26f), M(cols[i], .4f), false, new Vector3(0, i * 13, 0)); Game_(1, 0, () => "[E] Ajudar a embrulhar", () => Game.I.Open(new Ritmo("natal", "embrulho", "Embrulho solidário", 104, 22, "Vinte presentes, quatro com o seu dedo colado junto. Lindos.", null, "Dobra a ponta!", "Passa a fita!", "Puxa o laço!", "Próximo!"))); });
        Do(() => { Stall(2, "ACHADOS E PERDIDOS", "alguém viu os enfeites?", "ffd23a", "1f7a46"); Game_(2, 0, () => Story.Has("fg_natal_enfeites") ? "A estrela acendeu. Obrigada!" : "Seis enfeites da árvore sumiram pela praça e pelo largo\nAchados: " + Found + "/6", () => Game.I.Say(Story.Has("fg_natal_enfeites") ? "Todos no lugar!" : "Procure perto da igreja, no coreto e nos cantos do largo.", UI.Yellow)); });
        Do(() => { found = Found; for (int k = 0; k < 6; k++) { if (Story.Has("fg_natal_e" + k) || Story.Has("fg_natal_enfeites")) continue; int i = k; var g = Kit.Node(root, lost[i], "enfeite"); Kit.Ball(g.transform, Vector3.zero, Vector3.one * .24f, Kit.Glow(Kit.Hex(cols[i]), .5f)); Kit.Cyl(g.transform, new Vector3(0, .13f, 0), .03f, .04f, M("ffd23a", .8f, .8f), null, false, 10); var c = g.AddComponent<SphereCollider>(); c.radius = .3f; c.isTrigger = true; balls.Add(g); Simple.On(g, () => "[E] Pegar o enfeite", p => Pick(i, g), 3); } });
        Do(() => { car = Car_("opala", "b3202c", way[0], 90); eng = Sfx.Loop("idle", car, Vector3.up, 0, 45); foreach (var x in car.GetComponentsInChildren<Transform>()) if (x.name == "roda") wheels.Add(x); there = Game.I.hour >= 17.4f || Game.I.day != ev.From(Game.I.day); if (there) Put(1); var s = Kit.Node(car, new Vector3(-.1f, PartDB.Car("opala").hgt + .02f, -.35f), "saco").transform; Kit.Ball(s, new Vector3(0, .2f, 0), new Vector3(.8f, .5f, .7f), M("a8703c", .05f)); for (int i = 0; i < 4; i++) Kit.Box(s, new Vector3((i - 1.5f) * .2f, .44f, i % 2 * .12f), Vector3.one * .18f, M(cols[i], .4f), false, new Vector3(10, i * 25, 8)); });
        Tables(new Vector2(7.4f, -12.4f), new Vector2(7.6f, 3.4f));
    }
    static int Found { get { int n = 0; for (int i = 0; i < 6; i++) if (Story.Has("fg_natal_e" + i)) n++; return n; } }
    void Pick(int i, GameObject g) { Story.Set("fg_natal_e" + i); balls.Remove(g); UnityEngine.Object.Destroy(g); Sfx.Play("coin"); int n = Found; Game.I.Say("Enfeite " + n + " de 6!", UI.Yellow); if (n < 6) return; FestGames.Won("natal", "enfeites", 50, "Os seis enfeites voltaram e a estrela acendeu!"); if (star) foreach (var r in star.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Kit.Glow(Kit.Hex("ffd84d"), 3); FestKit.Confetti(L(-.5f, 5.6f, 7), 60); }
    void Put(float u) { float len = 0; for (int i = 1; i < way.Length; i++) len += (way[i] - way[i - 1]).magnitude; Vector3 P(float s) { for (int i = 1; i < way.Length; i++) { float l = (way[i] - way[i - 1]).magnitude; if (s <= l || i == way.Length - 1) return Vector3.LerpUnclamped(way[i - 1], way[i], s / l); s -= l; } return way[way.Length - 1]; } float d = u * len; Vector3 f = P(d + 1.3f), b = P(Mathf.Max(0, d - 1.3f)); if (d < 1.3f) b = way[0] - (way[1] - way[0]).normalized * (1.3f - d); car.SetPositionAndRotation((f + b) / 2, Quaternion.LookRotation(f - b)); }
    public override void People()
    {
        Folks(() => Person("zefa", Behind(0), Face(0), Pose.Work, "noel")); Folks(() => Person("clarice", Behind(1), Face(1), Pose.Work, "elfo")); Folks(() => { if (there) Santa(); }); Folks(() => Neighbour("yuki", L(3.1f, 7.4f), 200, Pose.Clap, "noel")); Folks(() => Guest("ped02:1", Behind(2), Face(2), Pose.Think, "elfo", "Seis bolas de vidro. Eu só virei para espirrar.", "O Caramelo tem álibi. Eu perguntei."));
        string[] c = { "ped05:3", "ped08:2", "ped07:5" }; for (int k = 0; k < 3; k++) { int i = k; Folks(() => { var g = Guest(c[i], L(-3.6f + i * .95f, 1.9f - i * .1f), 175, Pose.Clap, "noel", "O coral ensaia toda terça. Afina toda quarta.", "Eu faço a segunda voz. A primeira é do Fusca do padre."); if (g) dancers.Add(g); }); } Folks(() => Guest("ped06:6", L(6.6f, 2.4f), 60, Pose.Idle, "scarf", "Pedi um carburador. Todo ano eu peço um carburador.")); Folks(() => Guest("ped01:4", L(1.8f, 1.4f), 330, Pose.Point, "noel", "Olha o tamanho dessa árvore! Coube na Kombi, sabia? Em três viagens."));
    }
    void Santa() { Services.Add("nicolau", "Tenho um pedido de Natal", () => { Story.Set("fgift"); string[] g = { "bombom", "cafe", "velaouro", "pelucia" }; Story.Run("item:" + g[Game.I.day % g.Length], "nicolau"); Game.I.Speak("Papai Noel", "Comportada? Vi a sua lista de clientes. Está aprovada, com louvor e com graxa.", Girl.Portrait("ped06")); }, () => !Story.Has("fgift")); var n = Person("nicolau", L(3.5f, -2.6f), 205, Pose.Wave, "noel+barba"); if (n.girl) n.girl.Tint(new Color(1.25f, .3f, .28f)); }
    public override void Tick(float dt)
    {
        if (star) star.Rotate(0, dt * 25, 0); if (there || !car || Game.I.paused) return; var g = Game.I; if (drive < 0) { if (g.hour >= 17 && peopled) { drive = 0; g.Speak("Rádio Vila FM", "Abram caminho! O Papai Noel dobrou a esquina, e o Opala veio andando sozinho!"); eng.clip = EngineTone.Get(PartDB.Engines[PartDB.Car("opala").engine], false); eng.Play(); } else return; }
        var me = g.player.Driving ? g.player.car.transform.position : g.player.transform.position; var q = car.InverseTransformPoint(me); bool stop = q.z > 0 && q.z < 5.5f && Mathf.Abs(q.x) < 1.6f; float v = stop ? 0 : Mathf.Lerp(3.4f, .8f, Mathf.InverseLerp(.8f, 1, drive)); drive += v * dt / 30; Put(Mathf.Min(1, drive)); foreach (var w in wheels) if (w) w.Rotate(v / .32f * Mathf.Rad2Deg * dt, 0, 0, Space.Self); eng.volume = .5f * Settings.SfxVol; eng.pitch = .75f + v * .05f; if (drive < 1) return;
        there = true; eng.Stop(); Sfx.At("door", car.position, .8f); Sfx.Play("win", .7f); FestKit.Confetti(car.position + Vector3.up * 2, 60); if (peopled) Santa(); Story.Set("fg_natal_noel"); StoryBus.Fire("fest_santa", g.day);
    }
}
