using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// "Papinho": the neighbours write to Hana now and then. An answer costs nothing and moves a heart a little.
public static class Zap
{
    class M { public string who, text; public string[] opts, back; public int[] love; } [Serializable] class S1 { public int id, day, pick = -1; } [Serializable] class S { public List<S1> l = new List<S1>(); public int next; }
    static S s = new S(); static int sel = -1; static Vector2 sc; static readonly List<M> all = new List<M>();
    static void A(string who, string text, string a, string ra, int la, string b, string rb, int lb) { all.Add(new M { who = who, text = text, opts = new[] { a, b }, back = new[] { ra, rb }, love = new[] { la, lb } }); }
    static Zap()
    {
        A("akemi", "Chegou um lote de bronzina. Separei a sua medida. Não precisa agradecer.", "Obrigada mesmo assim! ♥", "...De nada. Traz café.", 1, "Quanto?", "O preço da etiqueta. Boa noite.", 0);
        A("tereza", "Hana, minha filha, como se manda foto por aqui? O Fusca está lindo hoje.", "É no clipe, Dona Tereza!", "Mandei uma foto do meu dedo. O próximo é o Fusca.", 1, "Depois eu passo aí e mostro", "Passe, que tem bolo de fubá.", 1);
        A("yuki", "Desculpa incomodar! Sobraram seis sonhos na padaria. Quer? Desculpa!", "QUERO", "Vou guardar no saquinho com seu nome. Desculpa a demora!", 1, "Estou de dieta", "Desculpa! Dou para o Caramelo então? Ele aceitou.", 0);
        A("nina", "amigaaa, posso filmar você apertando parafuso? o chat pediu", "Pode, mas sem o meu nariz sujo", "o nariz sujo É o conteúdo", 1, "Hoje não, estou cheia de serviço", "ok, filmo a porta da oficina com música triste", 0);
        A("rafa", "Achei um pneu de Opala na beira da estrada. Novo. É crime ficar com ele?", "Tem um Opala sem pneu por perto?", "...Tem. Vou devolver. Que raiva.", 1, "Achado não é roubado", "Boa. Vou dormir abraçado com ele. Abraçada. Com ele.", 0);
        A("duda", "Entrega sua ficou na chuva. A caixa morreu, a peça vive.", "Você está bem? Se secou?", "Agora estou. Obrigada por perguntar primeiro de mim.", 2, "Ufa, a peça era cara", "Era. Eu também sou, tá?", 0);
        A("malu", "Bateram o seu recorde no fliperama. Não vou dizer quem. Foi a Bia.", "Prepara a ficha. Estou indo.", "Já limpei o botão. Com respeito.", 1, "Deixa ela ser feliz", "Ela está sendo. Bem alto.", 0);
        A("bia", "Se o time ganhar domingo eu pinto o cabelo de verde. Mais verde.", "Vou torcer contra o seu cabelo", "traidora... mas eu ri", 1, "Quero foto!", "se perder, foto do choro serve?", 1);
        A("luna", "Escrevi um verso: 'o ás caiu / a noite não'. O que você sente?", "Um pouco de frio", "Era exatamente isso.", 1, "Que faltou uma palavra", "Faltou. De propósito. Mas você notou.", 1);
        A("sakura", "Seu avô devia uma partida de cartas a esta casa. A dívida é hereditária?", "Marque a hora", "Quando a lua estiver bonita. Traga coragem.", 1, "Só a conta de luz é hereditária", "Haha. Você tem o humor dele.", 1);
        A("mika", "MIGA quebrei a unha abrindo garrafa. Tem cola de junta aí???", "Tem, mas não serve em gente", "Então vou de curativo de gatinho. Olha que fofo.", 1, "Passa aqui que eu ajudo", "Você é um anjo com graxa!!", 1);
        A("yumi", "Gasolina baixou três centavos. Avisei você antes do meu chefe. Boa noite.", "Você é a melhor", "Eu sei. zzz", 1, "São três da tarde, Yumi", "Isso explica o sol.", 0);
        A("iris", "Por que a ordem de ignição não é 1-2-3-4? Pensei nisso a noite inteira.", "Para o virabrequim não torcer", "Então o motor também precisa de equilíbrio emocional. Anotado.", 1, "Boa pergunta. Me conta quando descobrir", "Vou descobrir. Com desenhos.", 1);
        A("aya", "Pista livre às seis. Não é convite. É informação.", "Seis em ponto?", "Seis menos cinco. Quem chega em ponto já perdeu a primeira curva.", 1, "Às seis eu durmo", "O asfalto não.", 0);
        A("jo", "O tempo da pista caiu com a chuva. Pneu frio, juízo quente. Repete.", "Pneu frio, juízo quente", "Boa menina.", 1, "Juízo eu não prometo", "Ninguém promete. Por isso eu tenho extintor.", 0);
        A("carol", "O Caramelo veio aqui sozinho, sentou na balança e foi embora. 24 quilos.", "Ele cuida da própria saúde", "Melhor que muito dono. Beijo nele.", 1, "Foi o pão da Yuki", "Confessou com o rabo.", 1);
        A("lara", "Manga a três por cinco! Para você, cinco por três. Matemática do carinho.", "Guarda dez!", "Dez então são seis. Acho. Vem logo.", 1, "Você vai falir, Lara", "Vou. Mas doce.", 1);
        A("cris", "Aviso: amanhã tem fiscalização na avenida. Lanterna queimada é multa.", "Obrigada pelo aviso ♥", "Não avisei nada. Boa noite, cidadã.", 1, "E Fusca antigo?", "Fusca antigo eu escolto.", 1);
        A("tiao", "minha neta istalou isso aqui no telefone.  tem peça de chevete. vem ve.", "Vou sim, Seu Tião!", "traz um cafe.  sem asucar.  ordem medica.", 1, "Guarda pra mim?", "guardo desde 1987 posso guarda mais", 1);
        A("zoe", "Curiosidade do dia: 40% dos motores que eu visito só queriam óleo. 60% também.", "Vou checar o meu agora", "Assim eu fico sem trabalho. Que orgulho.", 1, "E os outros?", "Não há outros. Troque o óleo.", 0);
        A("mel", "HANA e se a gente pusesse DOIS turbos??? pergunta séria", "Um de cada vez, Mel", "tá. mas o segundo eu já comprei", 1, "E se fossem três?", "eu sabia que você era a pessoa certa", 2);
        A("rin", "Seu escape está desalinhado. Vi pela sombra.", "Você viu pela SOMBRA?", "Sim.", 1, "Vou arrumar", "Bom.", 1);
        A("helena", "Querida, um E-Type não se compra. Ele aceita você ou não. Passe para conhecê-lo.", "Vou de roupa limpa", "Vá de mãos limpas. A roupa ele perdoa.", 1, "Ele aceita graxa?", "Dele mesmo, sim.", 1);
        A("jade", "testando grave: tum tum tum. tremeu a sua janela?", "Tremeu a rua", "PERFEITO vou aumentar", 1, "Jade, são dez da noite", "tum tum (baixinho) (com amor)", 1);
        A("clara", "Mar liso, sol bom e uma Kombi que não pega. Vida difícil.", "Já olhou a bobina?", "Molhou de maresia! Você é bruxa.", 2, "Pega um jacaré por mim", "Peguei dois. Um era seu.", 1);
        A("valentina", "Chegou um carro que combina com você. Não estou vendendo. Estou apresentando.", "Quanto custa a apresentação?", "Um café. O carro custa um pouquinho mais.", 1, "Só olho com os olhos", "É assim que começa.", 0);
        A("kaori", "Vi seu tempo no quadro. Estava torto. O quadro, não o tempo.", "Vai melhorar", "Vai precisar.", 1, "O seu também estava", "...Interessante.", 1);
    }
    public static int Unread { get { return s.l.Count(x => x.pick < 0); } }
    public static void Persist() { Game.I.OnNewDay += Morning; SaveGame.Register("zap", () => JsonUtility.ToJson(s), t => { s = string.IsNullOrEmpty(t) ? new S() : JsonUtility.FromJson<S>(t); sel = -1; }); }
    static void Morning() { if (Story.Plain || Creative.On || !Quests.Done("tutorial")) return; for (int k = 0; k < 2 && s.next < all.Count * 2; k++) { int tries = 0; while (tries++ < all.Count) { int i = s.next++ * 7 % all.Count; var m = all[i]; if (!Girl.Exists(m.who) || !Cast.All.ContainsKey(m.who) || s.l.Any(x => x.id == i)) continue; s.l.Insert(0, new S1 { id = i, day = Game.I.day }); break; } } if (Unread > 0) { Sfx.Play("mail", .6f); Game.I.Say("Mensagem nova no Papinho, no computador."); } }
    public static void Test() { for (int i = 0; i < 6; i++) if (s.l.All(x => x.id != i * 4)) s.l.Add(new S1 { id = i * 4, day = 1, pick = i % 3 - 1 }); }
    public static void Draw(Rect W)
    {
        var L = new Rect(W.x + 8, W.y + 8, 330, W.height - 16); ComputerPanel.P(L, "field"); UI.Rect(new Rect(L.x + 2, L.y + 2, L.width - 4, 54), Kit.Hex("c9f0d0")); ComputerPanel.T(new Rect(L.x + 14, L.y + 2, 300, 54), "Contatos (" + s.l.Count + ")", 20, Kit.Hex("1f6a35"), TextAnchor.MiddleLeft, true);
        if (s.l.Count == 0) { ComputerPanel.T(new Rect(W.x + 350, W.y + 260, W.width - 360, 80), "Ninguém escreveu ainda. As vizinhas aparecem aos poucos.", 20, Kit.Hex("5e5b50"), TextAnchor.MiddleCenter); return; } if (sel < 0 || sel >= s.l.Count) sel = 0;
        sc = GUI.BeginScrollView(new Rect(L.x + 2, L.y + 58, L.width - 4, L.height - 62), sc, new Rect(0, 0, L.width - 26, s.l.Count * 74)); for (int i = 0; i < s.l.Count; i++) { var m = all[s.l[i].id]; var r = new Rect(0, i * 74, L.width - 6, 72); if (sel == i) UI.Rect(r, Kit.Hex("d6e8ff")); else if (UI.Hover(r) > .3f) UI.Rect(r, Kit.Hex("eef5ff")); var f = Cast.Chibi(m.who, "happy"); if (f) UI.Img(new Rect(r.x + 6, r.y + 3, 64, 64), f, null, ScaleMode.ScaleToFit); ComputerPanel.T(new Rect(r.x + 80, r.y + 10, 220, 28), Cast.Name(m.who), 19, null, TextAnchor.UpperLeft, s.l[i].pick < 0); ComputerPanel.T(new Rect(r.x + 80, r.y + 36, 230, 26), s.l[i].pick < 0 ? "● nova mensagem" : "dia " + s.l[i].day, 16, s.l[i].pick < 0 ? Kit.Hex("2f8f45") : Kit.Hex("7a7768")); if (UI.Hit(r)) sel = i; } GUI.EndScrollView();
        var x = s.l[sel]; var q = all[x.id]; var c = new Rect(L.xMax + 8, W.y + 8, W.width - 354, W.height - 16); ComputerPanel.P(c, "field"); string mood = x.pick < 0 ? "happy" : q.love[x.pick] >= 1 ? "love" : "think"; var big = Cast.Chibi(q.who, mood); if (big) UI.Img(new Rect(c.xMax - 290, c.y + 20, 270, 270), big, null, ScaleMode.ScaleToFit); float y = c.y + 26; y += Bubble(c.x + 20, y, 400, Cast.Name(q.who), q.text, Kit.Hex("ffe3ef")) + 14;
        if (x.pick >= 0) { y = Mathf.Max(y, c.y + 170); y += Bubble(c.x + 150, y, 400, "Hana", q.opts[x.pick], Kit.Hex("dcebff")) + 14; Bubble(c.x + 20, y, 400, Cast.Name(q.who), q.back[x.pick], Kit.Hex("ffe3ef")); }
        else for (int i = 0; i < 2; i++) if (ComputerPanel.Btn(new Rect(c.x + 20, c.yMax - 130 + i * 58, c.width - 40, 50), q.opts[i], i == 0, true, 19)) { x.pick = i; if (q.love[i] != 0) Story.Love(q.who, q.love[i]); Sfx.Play("xp_ding", .6f); StoryBus.Fire("zap:" + q.who); }
    }
    static float Bubble(float x, float y, float w, string n, string t, Color c) { float h = ComputerPanel.H(t, 19, w - 30) + 44; UI.Chip(new Rect(x, y, w, h), c, 12); ComputerPanel.T(new Rect(x + 15, y + 6, w, 26), n, 16, Kit.Hex("a03a68"), TextAnchor.UpperLeft, true); ComputerPanel.T(new Rect(x + 15, y + 29, w - 30, h), t, 19); return h; }
}

/// Minesweeper, the reason nothing got done in 2003.
public static class Mines
{
    const int N = 10, B = 14; static int[] v; static bool[] open_, flag; static bool dead, won, first = true; static float t0, tEnd; static int paid = -1;
    static readonly string[] C = { "", "0000ff", "007b00", "ff0000", "00007b", "7b0000", "007b7b", "000000", "7b7b7b" };
    static void New() { v = new int[N * N]; open_ = new bool[N * N]; flag = new bool[N * N]; dead = won = false; first = true; t0 = tEnd = 0; }
    static void Lay(int safe) { int k = 0; while (k < B) { int i = UnityEngine.Random.Range(0, N * N); if (v[i] == 9 || Mathf.Abs(i % N - safe % N) < 2 && Mathf.Abs(i / N - safe / N) < 2) continue; v[i] = 9; k++; } for (int i = 0; i < N * N; i++) if (v[i] != 9) v[i] = Around(i).Count(j => v[j] == 9); first = false; t0 = Time.unscaledTime; }
    static IEnumerable<int> Around(int i) { for (int y = -1; y < 2; y++) for (int x = -1; x < 2; x++) { int a = i % N + x, b = i / N + y; if ((x != 0 || y != 0) && a >= 0 && b >= 0 && a < N && b < N) yield return b * N + a; } }
    static void Open(int i) { var q = new Stack<int>(); q.Push(i); while (q.Count > 0) { int j = q.Pop(); if (open_[j] || flag[j]) continue; open_[j] = true; if (v[j] == 0) foreach (var k in Around(j)) q.Push(k); } }
    public static void Draw(Rect W)
    {
        if (v == null) New(); const float Z = 56; var g = new Rect(W.center.x - N * Z / 2, W.y + 92, N * Z, N * Z); UI.Rect(new Rect(g.x - 4, W.y + 14, g.width + 8, 66), Kit.Hex("c0c0c0")); ComputerPanel.T(new Rect(g.x + 10, W.y + 14, 160, 66), "<b>" + (B - flag.Count(f => f)).ToString("000") + "</b>", 34, Kit.Hex("d01010"), TextAnchor.MiddleLeft); float t = first ? 0 : (dead || won ? tEnd : Time.unscaledTime) - t0; ComputerPanel.T(new Rect(g.xMax - 170, W.y + 14, 160, 66), "<b>" + Mathf.Min(999, (int)t).ToString("000") + "</b>", 34, Kit.Hex("d01010"), TextAnchor.MiddleRight);
        var face = new Rect(g.center.x - 30, W.y + 17, 60, 60); if (ComputerPanel.Btn(face, "")) New(); var ch = Cast.Chibi("hana", dead ? "sad" : won ? "love" : "happy"); if (ch) UI.Img(new Rect(face.x + 4, face.y + 2, 52, 54), ch, null, ScaleMode.ScaleToFit);
        for (int i = 0; i < N * N; i++)
        {
            var r = new Rect(g.x + i % N * Z, g.y + i / N * Z, Z, Z); bool o = open_[i] || dead && v[i] == 9; UI.Rect(r, Kit.Hex("808080")); if (o) { UI.Rect(new Rect(r.x + 1, r.y + 1, Z - 1, Z - 1), Kit.Hex(v[i] == 9 ? "ff8a8a" : "c0c0c0")); if (v[i] == 9) UI.Icon(r, "brightness_7", Color.black, 36); else if (v[i] > 0) ComputerPanel.T(r, v[i].ToString(), 32, Kit.Hex(C[v[i]]), TextAnchor.MiddleCenter, true); }
            else { UI.Rect(new Rect(r.x, r.y, Z - 3, Z - 3), Color.white); UI.Rect(new Rect(r.x + 3, r.y + 3, Z - 6, Z - 6), Kit.Hex("c0c0c0")); if (flag[i]) UI.Icon(r, "flag", Kit.Hex("d01010"), 32); }
            var e = Event.current; if (!dead && !won && e.type == EventType.MouseDown && r.Contains(e.mousePosition) && !open_[i]) { if (e.button == 1) { flag[i] = !flag[i]; Sfx.Play("tick", .5f); } else if (!flag[i]) { if (first) Lay(i); if (v[i] == 9) { dead = true; tEnd = Time.unscaledTime; Sfx.Play("xp_error"); } else { Open(i); Sfx.Play("xp_click", .6f); if (Enumerable.Range(0, N * N).All(k => open_[k] || v[k] == 9)) { won = true; tEnd = Time.unscaledTime; Sfx.Play("win", .7f); StoryBus.Fire("mines_win", tEnd - t0); if (paid != Game.I.day) { paid = Game.I.day; Game.I.Earn(25, "Aposta com a Malu no Campo Minado"); } } } } e.Use(); }
        }
    }
}
