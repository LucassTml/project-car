using UnityEngine;

/// The missions of the forest round the ghost village: a small mystery in five steps and the night that ends it. Conversations: Resources/Voice/_talk/mato.txt. Places: World/Mato.cs.
public static class MatoTalk
{
    /// Achievements of this story: id, name, how, secret. Unlocked through StoryBus "feat:<id>".
    public static readonly string[] Feats = {
        "vale_apito|O apito das cinco e dez|Faça a Vila do Apito ouvir o apito de novo.|", "vale_desenhos|Quem riscou isto?|Ache os três desenhos escondidos da Ceci.|", "vale_clotilde|Galinha quieta|Siga a Clotilde até onde ela parou.|", "vale_bomba|Eco de quatorze segundos|Conserte a bomba do riacho com peças de carro.|",
        "vale_foto|Uma árvore a mais|Fotografe os três lugares das notas de jornal.|", "vale_ceci|A menina do Olavo|Traga a Cecília de volta à casa nº 6.|", "vale_comprido|Ele só olha|Acenda o último lampião e não vá embora correndo.|secreta", "vale_olavo|Açúcar Queimado|Ache o que o patrão escondeu.|secreta", "mar_tereza|Nove e meio|Leve a Dona Tereza ao mar sem nenhum susto.|" };
    static void Got(string id) { StoryBus.Fire("feat:" + id, 1); }
    /// Once after loading: what an older save has already done counts too.
    public static void Again() { string[] q = { "vale", "vale_apito", "mt_caixa", "vale_desenhos", "mt_clotilde", "vale_clotilde", "mt_bomba", "vale_bomba", "mt_foto", "vale_foto", "mt_ceci", "vale_ceci" }; for (int i = 0; i < q.Length; i += 2) if (Quests.Done(q[i])) Got(q[i + 1]); if (Vigia.Owned) Got("vale_comprido"); if (Story.Has("vl_ouro")) Got("vale_olavo"); }
    static void T(string npc, string convo, string text = null) { Quests.TalkTo(npc, convo, text); }
    static Vector3 Ch(float x, float z, float y) { return ValeVila.Na(ValeVila.Capela, x, z, y); }
    static bool Dark { get { return Game.I.hour >= 19 || Game.I.hour < 5; } } static bool Deep { get { return Game.I.hour >= 21 || Game.I.hour < 4.5f; } }
    static readonly Vector3 PraiaCeci = new Vector3(-205, .75f, -262);

    public static void Make()
    {
        Cast.All["ceci"] = new CastInfo { id = "ceci", name = "Cecília", job = "Professora", color = Kit.Hex("d8c06a"), where = "Praia do Sossego", bio = "Aos seis anos riscava as paredes da vila. Hoje dá giz para os outros.", love = "livro", like = "bombom flores bolo" }; Cast.Models["ceci"] = "ped01"; Cast.Dye["ceci"] = 2;
        StoryBus.OnEvent -= OnBus; StoryBus.OnEvent += OnBus; System.Action<string, string, string, string, string, string, int, int> O = (id, title, giver, where, need, desc, money, love) => Missions.Offer(id, "historia", title, giver, where, need, desc, money, love, 3);

        // ---- 1. a child's drawings
        O("mt_caixa", "Sem nome (gato?)", "dirce", "na Vila do Apito, de dia", "done=vale", "O Seu Tião guardou quarenta e três caixas de quarenta e três famílias. A Dirce contou de novo: são quarenta e quatro.", 220, 4); T("dirce", "dirce_mato1"); Quests.Last.note = "mato_gato";
        Missions.Do("", () => new ValeMist.Seek { text = "Abra a caixa \"Sem nome (gato?)\", na prateleira do fundo do galpão da usina.", range = 2.6f }.Add(ValeVila.Na(ValeVila.Galpao, 1.4f, 5.5f, 1.62f), "Abrir a caixa sem nome", "Papel de criança, giz de cera e nenhum gato.", null, () => { Story.Note("mato_d1"); Game.I.Open(new DrawPanel(1, "Atrás, em letra torta: \"o resto eu iscondi. onde o santo fais sombra, onde o moço anota o fiado e onde a água dormia\"")); }, new Vector3(.8f, .6f, .6f)));
        Missions.Do("", () => new ValeMist.Seek { text = "Ache os outros desenhos da Ceci na vila.\n\"Onde o santo faz sombra, onde o moço anota o fiado e onde a água dormia.\"", hintAfter = 260, hint = "O santo mora na capela. O fiado, no armazém. E a água dormia no alto, em cima de quatro pernas." }
            .Add(Ch(-.95f, 8.15f, .2f), "Puxar o papel de trás do altar", "Giz de cera preto. Gastou o lápis inteiro numa pessoa só.", Sheet, () => Game.I.Open(new DrawPanel(2, "\"elas olham pra ele\". Seis galinhas, de costas para a casa."))).Add(ValeVila.Na(ValeVila.Loja, 2.45f, -4.15f, .16f), "Puxar o papel de trás do balcão", "Entre duas contas de fiado: a vila de noite.", Sheet, () => Game.I.Open(new DrawPanel(3, "\"o moço só olha\". Tem uma menina na janela. Ela está sorrindo."))).Add(Water, "Pegar a lata enferrujada", "Dentro da lata, um papel seco: a mesma menina, a mesma figura.", Tin, () => { Story.Note("mato_desenhos"); Game.I.Say("Atrás: \"quando a luz apaga ele conta as casas\".", UI.Cream); }));
        T("dirce", "dirce_mato2", "Mostre os desenhos para a Dirce. Ela fica na vila de dia."); Quests.Last.end = () => Got("vale_desenhos");

        // ---- 2. the hen
        O("mt_clotilde", "Galinha quieta", "neide", "no Sítio da Lara", "done=mt_caixa", "A Clotilde saiu e não voltou. As outras galinhas param de cacarejar às dez da noite e ficam olhando para a serra.", 180, 5); T("neide", "neide_mato1"); Quests.Last.note = "mato_pe";
        Missions.Do("", () => new CallAct()); Missions.Do("", () => new ValeMist.Seek { text = "O chão da clareira está mexido. Olhe em volta da Clotilde.", hintAfter = 70, hint = "Perto dela, na terra. Aponte a lanterna para baixo." }.Add(MatoLife.FootAt(0) + Vector3.up * .1f, "Olhar a marca no chão", "Um pé descalço. Comprido demais. O seguinte está a três metros. E não tem um terceiro.", StillHen, null, new Vector3(1.1f, .5f, 1.1f)));
        Missions.Do("", () => new Haul { load = "Clotilde", carText = "A Clotilde não vai a pé. Traga um carro seu até a vila.", plain = true }.Add("a", "Clotilde", () => CallAct.Way(3), "na clareira", Haul.At_(new Vector3(-207.6f, 1.8f, 216)), "para a Dona Neide, no Sítio da Lara", ValeCare.Hen, "Ela desceu do seu braço como quem desce de um táxi.", false, "neide"));
        T("neide", "neide_mato2"); Quests.Last.end = () => { Story.Love("lara", 2); Got("vale_clotilde"); };

        // ---- 3. the pump
        O("mt_bomba", "Água para o campinho", "jura", "na Vila do Apito, de dia", "done=mt_clotilde", "O Seu Jurandir quer o campinho verde para a revanche. A bomba do riacho está sem bateria, sem correia, sem óleo e sem mangueira.", 420, 5); T("jura", "jura_mato1"); Quests.Last.note = "mato_zumbido";
        Missions.Do("", () => new Haul { load = "Mangueira", carText = "Pegue um carro seu. A Estrada do Riacho é de barro.", plain = true }.Add("o", "rolo de mangueira", Haul.At_("borracharia.porta", 1.3f, .2f), "na Borracharia da Rafa", () => { var p = Mato.Pump + new Vector3(1.9f, 0, 1.2f); p.y = Land.Y(p.x, p.z) + .05f; return p; }, "ao lado da bomba, antes da ponte de madeira", Hose, "Rolo novo, encaixe velho. Entrou com um tapa."));
        Missions.Do("", () => new PumpAct()); T("jura", "jura_mato2", "Conte ao Seu Jurandir. Ele fica na vila de dia."); Quests.Last.end = () => Got("vale_bomba");

        // ---- 4. three pictures
        O("mt_foto", "Uma árvore a mais", "nelson", "na banca de jornal", "done=mt_bomba", "O Nelson achou três notas de rodapé: 1931, 1958 e 1987. Três pessoas que nunca se viram, o mesmo mato, a mesma frase.", 380, 5); T("nelson", "nelson_mato1"); Quests.Last.note = "mato_foto";
        var s = Missions.Do("", () => new ValeMist.Seek { photo = true, when = () => Dark, range = 3.2f, notNow = "As três notas falam da noite. Volte à vila depois das 19h, com a câmera e a lanterna.", text = "Fotografe os três lugares das notas de jornal. Elas estão no caderno [J].\nA ponte de 1931, a pedra de 1958 e a clareira de 1987.", hintAfter = 300, hint = "Procure onde alguém empilhou três pedrinhas. Quem viu, marcou o lugar." }
            .Add(Mato.G(-383.5f, -30.4f, .1f), "Fotografar a ponte de madeira", "1931. A ponte, o riacho, o escuro. Nada.", Cairn, null, new Vector3(.9f, .8f, .9f), Mato.G(-394, -34.5f, 1)).Add(Mato.G(-326.4f, 40.6f, .1f), "Fotografar a vila daqui de cima", "1958. A vila inteira, luz por luz.", Cairn, null, new Vector3(.9f, .8f, .9f), ValeVila.Praca + Vector3.up * 2).Add(Mato.G(Mato.Clear2.x - 1.4f, Mato.Clear2.y - 3.4f, .1f), "Fotografar as árvores da clareira", "1987. Árvores. Só árvores.", Cairn, null, new Vector3(.9f, .8f, .9f), Mato.Gap(4) + Vector3.up * 2.4f));
        s.start = Before(s.start, () => Story.Note("mato_jornal")); T("nelson", "nelson_mato2", "Leve o filme para o Nelson, na banca."); Quests.Last.end = () => Got("vale_foto");

        // ---- 5. the girl who drew
        O("mt_ceci", "A menina que riscava a parede", "dirce", "na Vila do Apito, de dia", "done=mt_foto", "A Dirce achou a Ceci. Tem mais de quarenta anos, dá aula na praia e perguntou por um último desenho.", 350, 5); T("dirce", "dirce_mato3"); Quests.Last.note = "mato_tchau";
        Missions.Do("", () => new Trip { who = "ceci", carText = "Pegue um carro seu (moto não!) e busque a Cecília na avenida da praia.", car = c => !c.Moto, chat = new[] { "Esta estrada era mais comprida. Ou eu era mais curta.", "Eu ensino as crianças a desenhar o que elas veem. O difícil é não dizer o que é.", "O meu pai dirigia o trole. Ele parava para as galinhas. A vila inteira atrasava e ninguém buzinava.", "Está vendo as árvores? Eu contava todas, da janela do caminhão. Eu queria ver se faltava alguma." } }.To(PraiaCeci, "Busque a Cecília no calçadão da praia.").To(Vale.P(20, .4f, .05f), "Leve a Cecília até a casa nº 6, na Vila do Apito. Com calma."));
        T("ceci", "ceci_mato1", "Converse com a Cecília, na frente da casa nº 6."); s = Quests.Last.steps[Quests.Last.steps.Count - 1]; s.start = PutCeci; T("jura", "jura_mato3", "Pergunte ao Seu Jurandir. Ele fica na vila de dia."); s = Quests.Last.steps[Quests.Last.steps.Count - 1]; s.start = PutCeci; T("dirce", "dirce_mato4", "Pergunte à Dirce. Ela fica na vila de dia."); s = Quests.Last.steps[Quests.Last.steps.Count - 1]; s.start = PutCeci; T("ceci", "ceci_mato2", "Volte para a Cecília, na casa nº 6."); s = Quests.Last.steps[Quests.Last.steps.Count - 1]; s.start = PutCeci;
        Quests.Last.clean = () => Extra.Remove("ceci"); Quests.Last.end = () => { Game.I.Open(new DrawPanel(4, "O último desenho. \"tchau moço\"")); Got("vale_ceci"); };

        // ---- 6. the night
        O("mt_neblina", "Os três lampiões", "tiao", "no ferro-velho", "done=mt_ceci, done=c7b, sj>=26", "O Seu Tião quer contar por que são nove velas. E tem três lampiões no mato que ninguém acende há um mês.", 0, 8); T("tiao", "tiao_mato1"); Quests.Last.note = "mato_vulto";
        Missions.Do("", () => new ValeMist.Seek { when = () => Deep, notNow = "Os lampiões se acendem de noite. Esteja na vila depois das 21h, a pé e com a lanterna [F].\nO banco da praça é bom para esperar.", text = "Acenda os três lampiões do mato.\nOnde o trole dormia. Na pedra de onde se vê a vila inteira. Na clareira da Clotilde.", hintAfter = 300, hint = "O paiol fica atrás da usina: suba a encosta. A pedra está mais acima. A clareira fica depois do galpão, para o lado da serra." }
            .Add(Lantern(0), "Acender o lampião", "A chama pegou de primeira. Tinha querosene novo.", null, () => Light(0), new Vector3(.4f, .55f, .4f)).Add(Lantern(1), "Acender o lampião", "Daqui se vê a vila inteira. Ela também vê você.", null, () => Light(1), new Vector3(.4f, .55f, .4f)).Add(Lantern(2), "Acender o lampião", "O último. Não vá embora correndo.", null, () => Light(2), new Vector3(.4f, .55f, .4f)));
        Missions.Do("", () => new MeetAct());
        Missions.Do("", () => new ValeMist.Seek { text = "Ficou alguma coisa no chão, onde ele estava.", hintAfter = 60, hint = "Na beira da clareira, entre dois troncos." }.Add(Trace(), "Pegar a figura de madeira", "Madeira preta, duas pedras claras. Está morna.", Vigia.Lying, Vigia.Get, new Vector3(.6f, .5f, .6f)));
        T("tiao", "tiao_mato2", "Conte para o Seu Tião, no ferro-velho."); Quests.Last.end = () => Vigia.Keep();
        foreach (var q in Quests.Order) if (q.id.StartsWith("mt_")) Mato.Quiet(q);
    }
    static System.Action Before(System.Action a, System.Action first) { return () => { first(); a(); }; }
    static void PutCeci() { Extra.Put("ceci", Vale.P(27.4f, -5.6f, .03f), 0); }
    /// Under the water tank with its four legs.
    static Vector3 Water { get { return ValeVila.G(ValeVila.Caixa.x - .4f, ValeVila.Caixa.y - .5f, .05f); } }
    static Vector3 Lantern(int i) { return Mato.Lamp(i) + Quaternion.Euler(0, i == 0 ? 180 : i == 1 ? 200 : 90, 0) * new Vector3(.02f, 1.72f, -.31f); }
    static void Light(int i) { Story.Set("mt_luz" + i); Mato.Lamps(); Sfx.Play("switch"); }
    /// Where it stood, one step into the clearing.
    static Vector3 Trace() { var c = Mato.Clareira; var p = Story.Has("mt_x") ? new Vector3(Story.V("mt_x"), 0, Story.V("mt_z")) : Mato.Gap(0); p = Vector3.MoveTowards(p, new Vector3(c.x, 0, c.z), .9f); p.y = Land.Y(p.x, p.z) + .02f; return p; }
    static void OnBus(string e, float v)
    {
        if (e == "quest:vale") Got("vale_apito"); else if (e == "vale_vigia") Got("vale_comprido"); else if (e == "vale_secret:car") Got("vale_olavo"); else if (e == "quest:e_passeio" && Story.V("mf_e_passeio_mood") > 95) Got("mar_tereza");
    }
    // ---------- looks ----------
    static void Sheet(Transform t) { var m = Kit.Mat(Kit.Hex("e9dfc2"), .05f); Kit.Box(t, new Vector3(0, .012f, 0), new Vector3(.3f, .005f, .21f), m, false, new Vector3(3, 22, 0)); Kit.Box(t, new Vector3(.02f, .018f, .01f), new Vector3(.012f, .004f, .15f), Kit.Mat(Kit.Hex("17151a"), .1f), false, new Vector3(3, 40, 0)); }
    /// She does not move from the spot while the ground is looked at.
    static void StillHen(Transform t) { ValeCare.Hen(Kit.Node(t, CallAct.Way(3) - t.position, "clotilde", new Vector3(0, CallAct.Yaw, 0)).transform); }
    static void Tin(Transform t) { Deco.Prop("can_rusted", t, Vector3.zero, 40); }
    static void Cairn(Transform t) { var m = Kit.Mat(Kit.Hex("8d8a80"), .1f); Kit.Ball(t, new Vector3(0, -.06f, 0), new Vector3(.3f, .14f, .26f), m, new Vector3(4, 20, 3)); Kit.Ball(t, new Vector3(.01f, .04f, 0), new Vector3(.21f, .11f, .18f), m, new Vector3(-5, 70, 4)); Kit.Ball(t, new Vector3(0, .12f, .01f), new Vector3(.13f, .08f, .11f), m, new Vector3(3, 140, -5)); }
    static void Hose(Transform t) { var m = Kit.Mat(Kit.Hex("2f6b45"), .4f); for (int i = 0; i < 4; i++) Kit.Torus(t, new Vector3(0, .03f + i * .05f, 0), .24f - (i % 2) * .02f, .026f, m); Kit.Cyl(t, new Vector3(.24f, .22f, 0), .03f, .08f, Kit.Mat(Kit.Hex("c79a3c"), .7f, .8f), new Vector3(90, 0, 0), false, 12); }

    /// Papers for the notebook (called by ValeTalk.Papers).
    public static void Papers(System.Action<string, string, string> P)
    {
        P("mato_d1", "Desenho da Ceci, 6 anos", "Giz de cera. A vila, a capela, um sol torto. No meio das árvores, um risco preto mais alto que a capela. O risco tem dois olhos.\n\nAtrás:\n\"o resto eu iscondi. onde o santo fais sombra, onde o moço anota o fiado e onde a água dormia\"");
        P("mato_desenhos", "Os desenhos da Ceci", "Quatro folhas com o mesmo risco preto. Em cada uma ele está mais perto das casas.\n\n\"elas olham pra ele\"\n\"o moço só olha\"\n\"quando a luz apaga ele conta as casas\"\n\nNinguém nos desenhos está com medo.");
        P("mato_gato", "Quarenta e quatro caixas", "A caixa \"Sem nome (gato?)\" era da Ceci, a menina do Olavo.\n\nPara a Dirce, a figura comprida é um poste. Ou um cabideiro. Ou o sereno.\n\nDe noite a vila inteira fechava a janela que dava para o mato.");
        P("mato_pe", "Uma marca na clareira", "Um pé descalço, do tamanho do meu antebraço com a mão. O outro, a três metros. Depois, nada.\n\nOs grilos pararam todos ao mesmo tempo. Voltaram quando nós saímos.\n\nA Dona Neide diz que não se assobia lá. Por educação.");
        P("mato_zumbido", "O eco", "A bomba do riacho funciona. Desligada, ela fez barulho por mais quatorze segundos. Do outro lado da estrada.\n\nSeu Jurandir: onça.\nDirce: sereno.\nDona Neide: vento.\n\nNa vila cada um escolheu o seu.");
        P("mato_jornal", "Três notas de rodapé", "1931. \"O lenhador B. afirma que, junto à ponte de madeira do riacho, os sapos silenciaram e que havia um poste onde nunca houve poste.\"\n\n1958. \"Crianças que subiram à pedra grande, acima da vila da usina, contaram as luzes das casas. Dizem que alguém, ao lado delas, contava também.\"\n\n1987. \"O vigia noturno procurou uma clareira depois do galpão, para os lados da serra. Ficou tudo quieto, disse. Perguntado se teve medo, respondeu que teve pena.\"\n\nOs três empilharam pedrinhas no lugar.");
        P("mato_foto", "Terceira foto do filme", "Árvores da clareira, à noite. O Nelson voltou lá de dia e contou.\n\nNa foto tem uma árvore a mais.\n\n\"Tem coisa que não é notícia. É vizinho.\"");
        P("mato_tchau", "O último desenho", "\"tchau moço\"\n\nNa última noite a Ceci deu tchau do caminhão. Ele olhou para a própria mão, como se nunca tivesse visto para que servia.\n\nAí ele levantou.");
        P("mato_vulto", "A nona vela", "Eu acendi os três. Fiquei. Ele estava entre dois troncos, e eu achei que era um tronco.\n\nDepois ele virou o rosto.\n\nNão fez nada. Inclinou a cabeça, devagar, como quem tenta lembrar um nome. Aí veio a neblina, e os grilos voltaram.\n\nDeixou uma figura de madeira. O Seu Tião continua acendendo os lampiões. Para o costume.");
    }
}
