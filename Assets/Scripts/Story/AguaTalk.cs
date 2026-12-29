using System;
using System.Collections.Generic;
using UnityEngine;

/// People and missions of the sea and the beach. Conversations: Resources/Voice/_talk/agua.txt. What there is to do: AguaActs.cs, AguaJogos.cs.
public static class AguaTalk
{
    static void X(string id, string model, int dye, string name, string job, string col, string where, string bio) { Cast.All[id] = new CastInfo { id = id, name = name, job = job, color = Kit.Hex(col), where = where, bio = bio, love = "cafe", like = "bombom flores bolo" }; Cast.Models[id] = model; Cast.Dye[id] = dye; }
    public static void Make()
    {
        X("dalva", "ped10", 4, "Dalva", "Aluga barcos", "ffd84d", "Trapiche, na Praia do Sossego", "Vinte anos de casa de máquinas em navio cargueiro. Deu a volta ao mundo duas vezes e não sabe nadar."); X("lia", "ped01", 5, "Lia", "Bióloga marinha", "7fd6ff", "Ponta do trapiche", "Conhece quatorze golfinhos pelo nome. Eles conhecem ela pelo sanduíche."); X("ondino", "ped06", 1, "Seu Ondino", "Faroleiro", "ff8a7a", "Ilha do Farol", "Trinta e um anos acordando o mar inteiro na hora certa."); X("bebel", "ped05", 6, "Bebel", "Dona do Bar do Meio", "9be8c8", "Bar do Meio, no banco de areia", "Abre quando a maré deixa. Já perdeu quatro mesas para o oceano."); X("duarte", "ped09", 1, "Duarte", "Tricampeão de caiaque", "ff9f6b", "Bar do Meio, no banco de areia", "Tricampeão da regata que ele mesmo inventou."); X("mirela", "ped08", 1, "Mirela", "Salva-vidas", "ff6a5a", "Torre da praia", "Apita com sotaque. Nunca perdeu um banhista, só a paciência."); X("zeca", "ped04", 2, "Zeca Rabiola", "Pipeiro", "8fd0ff", "Na areia, perto do quiosque", "Faz pipa há quarenta anos e nunca usou cerol. Tem todos os dedos para provar."); X("tati", "ped11", 3, "Tati", "Professora de altinha", "ffb0d0", "Na areia, perto da rede de vôlei", "Dá aula de futebol sem gol, sem time e sem deixar a bola cair.");
        StoryBus.OnEvent -= OnBus; StoryBus.OnEvent += OnBus; Action<string, string, string, string, string, string, string, int, int, int> O = (id, kind, title, giver, wh, need, desc, money, love, rep) => { Missions.Offer(id, kind, title, giver, wh, need, desc, money, love, rep); Quests.Last.retry = 1; };

        // ---- 1. an old outboard: three parts, then by ear
        O("ag_motor", "carro", "O motor chamado Alfredo", "dalva", "no trapiche dos barcos, na praia", "done=c1a, sj>=2", "A Dalva consertou navio cargueiro por vinte anos e perdeu para um motorzinho de popa de 1983.", 230, 6, 2); T("dalva", "dalva_m1");
        Missions.Use("Vela nova: na caixa de ferramentas da plataforma do trapiche.", "Pegar a vela nova", new Vector3(-202.6f, AguaMapa.Deck, -313.2f), "Vela B7. A mesma da mobilete do padre.", Toolbox); Missions.Use("Cabo de partida: no poste, mais para o fundo do trapiche.", "Pegar o cabo de partida", new Vector3(-199.0f, AguaMapa.Deck, -332.2f), "Corda nova, nó velho. Nó de quem sabe.", CoilLook); Missions.Use("Gasolina fresca: na entrada do trapiche.", "Pegar o galão", new Vector3(-197.1f, AguaMapa.Deck, -285.0f), "Cheira a gasolina e a boas intenções.", Can);
        Missions.Do("", () => new JogoAct { at = PopaGame.Stand, stand = PopaGame.Stand + new Vector3(0, .06f, 1.25f), yaw = 180, text = "Monte tudo e faça o motor pegar. Ele está no cavalete, ao lado do quiosque da Dalva.", prompt = "Regular o motor de popa", more = "abra o afogador, puxe a corda, depois ajuste de ouvido", game = () => new PopaGame(), start = PopaGame.Put, stop = PopaGame.Clear }); T("dalva", "dalva_m2");

        // ---- 2. the ghost net
        O("ag_rede", "ape", "A rede que pesca sozinha", "batista", "na ponta do píer", "done=ag_motor", "Tem uma rede perdida boiando lá fora. E um pneu. E uma máquina de lavar.", 290, 5, 3); T("batista", "batista_a1"); Missions.Do("", () => new GanchoAct()); T("batista", "batista_a2", "Conte ao Seu Batista, na ponta do píer.");

        // ---- 3. keep-up
        O("ag_altinha", "ape", "A regra é não cair", "tati", "na areia, perto da rede de vôlei", "done=tutorial, sj>=2", "Altinha com dois é pingue-pongue triste. A Tati procura alguém com dois pés.", 90, 5, 1); T("tati", "tati_m1"); Missions.Do("", () => new AltinhaAct()); T("tati", "tati_m2");

        // ---- 4. a kite that plays five bells
        O("ag_pipa", "ape", "Cinco sinos no vento", "zeca", "na areia, perto do quiosque", "done=c1a, sj>=4", "O Zeca pendurou sinos em balões. Quem toca é a pipa. Quem solta a pipa é você.", 120, 5, 1); T("zeca", "zeca_m1");
        Missions.Do("", () => new JogoAct { at = Land.P(PipaGame.Spot.x, PipaGame.Spot.z, .02f), stand = Land.P(PipaGame.Spot.x, PipaGame.Spot.z, .1f), yaw = 180, text = "Pegue a pipa do Zeca, na areia, e encoste nos cinco sinos.", prompt = "Soltar pipa", when = () => Weather.Rain < .4f, notNow = "Com esta chuva a pipa vira sopa de papel. Espere passar.", game = () => new PipaGame() }); T("zeca", "zeca_m2");

        // ---- 5. the contest
        O("ag_vara", "ape", "Dezenove anos sem perder", "batista", "na ponta do píer", "done=a_pesca, done=ag_rede, sj>=6", "O Seu Batista ganha o concurso de pesca há dezenove anos. Ele não aguenta mais.", 260, 6, 2); T("batista", "batista_a3");
        Missions.Do("", () => new JogoAct { at = VaraGame.Spot + new Vector3(2.6f, 0, .4f), stand = VaraGame.Spot + Vector3.up * .06f, yaw = 180, text = "Vá até a ponta do píer e comece o concurso. Você precisa passar do peso do Seu Batista.", prompt = "Começar o concurso de pesca", more = "sombra grande, peixe grande", game = () => new VaraGame() }); T("batista", "batista_a4");

        // ---- 6. aground
        O("ag_encalhado", "ape", "Boa Vontade não falta", "dalva", "no trapiche dos barcos, na praia", "done=ag_rede", "A traineira Boa Vontade encalhou no Bar do Meio. Pela quarta vez.", 330, 5, 3); T("dalva", "dalva_m3"); Missions.Do("", () => new ReboqueAct()); T("bebel", "bebel_m1", "Pare no Bar do Meio e fale com a Bebel.");

        // ---- 7. the regatta
        O("ag_regata", "corrida", "O troféu é uma calota", "duarte", "no Bar do Meio, no banco de areia", "done=ag_encalhado, sj>=6", "Quatro caiaques a motor, nove boias e um tricampeão que inventou a própria regata.", 420, 5, 5); T("duarte", "duarte_m1"); Missions.Do("", () => new RegataAct()); T("duarte", "duarte_m2", "Fale com o Duarte, no Bar do Meio."); Quests.Last.end = () => { Got("agua_regata"); Story.Love("bebel", 3); };

        // ---- 8. the wind takes four
        O("ag_resgate", "ape", "Um flamingo, um jacaré e meia melancia", "mirela", "na torre de salva-vidas, na praia", "done=ag_rede, sj>=7", "Virou o vento e quatro banhistas estão indo embora de boia. Um deles acenou para um navio.", 350, 6, 5); T("mirela", "mirela_m1"); Missions.Do("", () => new ResgateAct()); T("mirela", "mirela_m2", "Fale com a Mirela, na torre de salva-vidas.");

        // ---- 9. by night to the lighthouse
        O("ag_farol", "entrega", "Vidro francês, pedra brasileira", "dalva", "no trapiche dos barcos, na praia", "done=ag_encalhado, sj>=9", "A lâmpada nova do farol tem que atravessar dezesseis pedras no escuro. A luz do farol ajuda, quando passa.", 460, 5, 5); T("dalva", "dalva_m4"); Missions.Do("", () => new FarolAct()); T("ondino", "ondino_m1", "Suba a escada do cais e fale com o faroleiro.");
        Missions.Do("", () => new JogoAct { at = Land.P(BuzinaGame.Spot.x - .9f, BuzinaGame.Spot.z - .6f, .02f), stand = Land.P(BuzinaGame.Spot.x, BuzinaGame.Spot.z, .08f), yaw = 235, text = "Afine a buzina de nevoeiro, ao pé da torre.", prompt = "Afinar a buzina", more = "três notas; o copo mostra quando elas combinam", game = () => new BuzinaGame() }); T("ondino", "ondino_m2", "Fale com o Seu Ondino."); Quests.Last.end = () => { Got("agua_farol"); Story.Love("ondino", 6); };

        // ---- 10. dolphins
        O("ag_golfinho", "ape", "Quem chega gritando não vê golfinho", "lia", "na ponta do trapiche dos barcos", "done=ag_rede, sj>=5", "A Lia reconhece golfinho pela voz. Falta alguém que saiba andar devagar.", 280, 6, 2); T("lia", "lia_m1"); Missions.Do("", () => new GolfinhoAct()); T("lia", "lia_m2", "Leve as fotos para a Lia, na ponta do trapiche."); Quests.Last.end = () => Got("agua_golfinho");
    }
    static void T(string npc, string convo, string text = null) { Quests.TalkTo(npc, convo, text); } static void Got(string id) { StoryBus.Fire("feat:" + id, 1); }
    static void Toolbox(Transform t) { var r = Kit.Mat(Kit.Hex("c8322a"), .45f, .2f); Kit.Box(t, new Vector3(0, .12f, 0), new Vector3(.46f, .2f, .22f), r); Kit.Box(t, new Vector3(0, .24f, 0), new Vector3(.47f, .04f, .23f), Kit.Mat(Kit.Hex("8f2320"), .45f, .2f), false); Kit.Box(t, new Vector3(0, .30f, 0), new Vector3(.2f, .03f, .03f), Kit.Mat(Kit.Hex("2b2a30"), .3f), false); }
    static void CoilLook(Transform t) { for (int i = 0; i < 4; i++) Kit.Torus(t, new Vector3(0, .03f + i * .045f, 0), .17f - i % 2 * .02f, .022f, Kit.Mat(Kit.Hex("f2b81e"), .2f)); Kit.Cyl(t, new Vector3(.16f, .2f, 0), .025f, .14f, Kit.Mat(Kit.Hex("17151a"), .3f), new Vector3(90, 0, 0)); }
    static void Can(Transform t) { Deco.Put("galao_gasolina", t, Vector3.zero, 20); }

    // ---------- achievements ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Feats_()
    {
        Feats.Extra.Add(() => { Feats.Add("Vila", "agua_nado", "pool", "Quem tem boca nada", "Nade 500 metros."); Feats.Add("Vila", "agua_ilhas", "sailing", "Terra à vista", "Visite o farol, o Bar do Meio e o canal do mangue."); Feats.Add("Vila", "agua_farol", "lightbulb", "Quem conta o tempo não tem medo", "Leve a lâmpada ao farol e afine a buzina."); Feats.Add("Jogos", "agua_regata", "emoji_events", "Calota de ouro", "Vença a regata dos caiaques a motor."); Feats.Add("Vila", "agua_golfinho", "waves", "O Vírgula voltou", "Fotografe os golfinhos com a Lia."); Feats.Add("Carros", "agua_carro", "scuba_diving", "Carro anfíbio", "Leve um carro para nadar.", true); });
    }
    static void OnBus(string e, float v)
    {
        if (e == "place:farol" || e == "place:banco" || e == "place:mangue") { string k = "ag_v_" + e.Substring(6); if (!Story.Has(k)) Story.Set(k); if (Story.Has("ag_v_farol") && Story.Has("ag_v_banco") && Story.Has("ag_v_mangue")) Got("agua_ilhas"); }
    }
    public static void Papers(Action<string, string, string> P)
    {
        P("ag_palafita", "Bilhete da palafita", "Quem achou, achou.\n\nEste dinheiro era para comprar um barco. Aí eu conheci a Marlene e comprei um Fusca. Foi melhor.\n\nSe você chegou até aqui de barco, então já tem o que eu queria. Gaste com alguém que saiba dançar.\n\nA., 1979");
    }
}
