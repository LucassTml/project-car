using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;

/// The chapters and the side stories. A quest starts by itself when its condition (4th argument) holds. See Quests.cs for the building blocks.
static class QuestData
{
    static bool Has(string k) { return Story.Has(k); }
    static Vector3 V(float x, float z, float y = .1f) { return new Vector3(x, y, z); }
    /// The surface under a point (bench, counter), so letters do not float when the furniture changes.
    static Vector3 Rest(float x, float z, float top = 1.7f, float def = .95f) { RaycastHit h; return Physics.Raycast(new Vector3(x, top, z), Vector3.down, out h, 1.4f, 1, QueryTriggerInteraction.Ignore) ? h.point : new Vector3(x, def, z); }
    static void Letter(string key, string convo, float x, float z) { if (Story.WasSeen(convo)) return; Minis.Thing(key, Rest(x, z), () => "[E] Uma carta com a letra do Vovô", () => { Minis.Remove(key); TalkPanel.Start(convo); }, t => { Kit.Box(t, new Vector3(0, .006f, 0), new Vector3(.24f, .008f, .16f), Kit.Mat(Kit.Hex("f6ecd2"), .2f), true, new Vector3(0, 12, 0)); Kit.Cyl(t, new Vector3(0, .013f, 0), .02f, .006f, Kit.Mat(Kit.Hex("b3202c"), .6f)); }); }
    static void Recorder(Transform t)
    {
        Kit.Box(t, new Vector3(0, .05f, 0), new Vector3(.34f, .1f, .2f), Kit.Mat(Kit.Hex("3a3a42"), .45f)); Kit.Box(t, new Vector3(-.04f, .102f, 0), new Vector3(.12f, .008f, .08f), Kit.Mat(Kit.Hex("e9dcc0"), .3f), false); foreach (var s in new[] { -1f, 1f }) Kit.Cyl(t, new Vector3(-.04f + s * .025f, .108f, 0), .012f, .006f, Kit.Mat(Color.black, .5f)); for (int i = 0; i < 5; i++) Kit.Box(t, new Vector3(.1f, .104f, -.07f + i * .033f), new Vector3(.05f, .012f, .022f), Kit.Mat(Kit.Hex(i == 0 ? "c0303a" : "9a9aa4"), .4f), false);
    }
    static void Tape(string convo, string label) { if (Story.WasSeen(convo)) return; Minis.Remove("fita"); Minis.Thing("fita", Rest(-5.4f, 21.3f), () => "[E] Tocar a fita: " + label, () => { Sfx.Play("tick"); TalkPanel.Start(convo); }, Recorder, 2.6f); }
    static bool Sys(string l) { int a, b; Campaign.Progress(Campaign.Lesson(l), out a, out b); return b > 0 && a >= b; }
    static Vector3? Stand() { return Workshop.Stand ? Workshop.Stand.position + Vector3.up * .6f : (Vector3?)null; }
    static Vector3? GolAt() { var g = Campaign.Gol; return g ? g.transform.position + Vector3.up * 1.6f : (Vector3?)null; }
    static Vector3? Above(string loan) { var c = Minis.Get(loan); return c ? c.transform.position + Vector3.up * 1.8f : (Vector3?)null; }
    static Quest Last { get { return Quests.Order[Quests.Order.Count - 1]; } }
    static Vector3? Gate() { return Layout.TrackGate + Vector3.up * 2; }

    public static void Make() { Main(); Side(); MissionData.Make(); ShopMissions.Make(); ValeTalk.Make(); AguaTalk.Make(); }

    static void Main()
    {
        Quests.Q("tutorial", "O Fusca que não quer pegar", "tereza", "", "A primeira cliente da oficina reaberta: Dona Tereza e o seu Fusca azul.");
        Quests.S("Ajude a Dona Tereza.", () => Has("job_tutorial"), Tutorial.Target).live = Tutorial.Text;

        Quests.Q("c1a", "A oficina reabriu", "akemi", "done=tutorial", "O Vovô foi ver o mar e deixou uma carta, um Gol em pedaços e a chave. A vizinhança já está sabendo.");
        Quests.S("Leia a carta que o Vovô deixou no balcão.", () => Story.WasSeen("vo_carta1"), () => Minis.Spot("carta1"), () => Letter("carta1", "vo_carta1", 5.5f, 10.8f));
        Quests.TalkTo("akemi", "akemi_q1", "Apresente-se à Akemi, na loja de peças ao lado.");
        Quests.Fix("s01", "Aceite o serviço da Yuki no e-mail do computador e conserte o carro."); Quests.Fix("s02", "Conserte o carro do time da Bia.");
        Last.end = () => Story.Set("chapter", 1);

        Quests.Q("gol", "O Gol do Vovô", null, "done=c1a", "Ele desmontou o motor em 2009 para trocar uma junta. A cada cliente você entende mais uma parte. Um dia, tudo volta para o lugar.");
        Quests.S("", () => Sys("bottom"), Stand).live = () => EngineGuide.Text("Gol: parte de baixo do motor", EngineGuide.Slots("bottom"));
        Quests.S("", () => Sys("head") && Sys("oil"), Stand, () => EngineGuide.Learned("bottom")).live = () => EngineGuide.Text("Gol: óleo e parte de cima", EngineGuide.Slots("oil", "head"));
        Quests.S("", () => Sys("timing") && Sys("belts"), Stand, () => EngineGuide.Learned("oil", "head")).live = () => EngineGuide.Text("Gol: sincronismo e correias", EngineGuide.Slots("timing", "belts"));
        Quests.S("", () => Sys("clutch") && Sys("plugs"), Stand, () => EngineGuide.Learned("timing", "belts")).live = () => EngineGuide.Text("Gol: embreagem, câmbio e velas", EngineGuide.Slots("clutch", "plugs"));
        Quests.S("Use a girafa para pôr o motor no Gol.", () => { var g = Campaign.Gol; return g && g.motor; }, GolAt, () => EngineGuide.Learned("clutch", "plugs"));
        Quests.S("", () => { var g = Campaign.Gol; return g && g.motor && g.Faults().Count <= 1; }, GolAt).live = () => { var g = Campaign.Gol; var f = g ? g.Faults() : null; return f == null || f.Count == 0 ? "O Gol está completo!" : "Termine o Gol: faltam " + f.Count + " acertos. O próximo: " + f[0] + "."; };
        Quests.On("first_start:gol", "Óleo, água, etanol. Entre no Gol e dê a primeira partida.", null, GolAt).done = () => Has("golruns");
        Last.rep = 10; Last.note = "primeira_partida";

        Quests.Q("c1b", "O homem de terno", "kenji", "done=c1a, sj>=4", "Um M3 estacionou na frente da oficina. O dono dele trouxe uma proposta, e uma dívida que você não conhecia.");
        Quests.TalkTo("kenji", "kenji_q1", "Um tal de Kenji Yamada quer falar com você."); Quests.TalkTo("tereza", "tereza_q2", "Pergunte à Dona Tereza se a dívida é verdade."); Quests.S("Pague a primeira parcela do IPTU (R$ 1.000) no Banco, pelo computador.", () => Story.V("debtpaid") >= 1000);
        Last.end = () => Story.Set("chapter", 2);

        Quests.Q("c2a", "Fita nº 1", "rafa", "done=c1b, sj>=7", "A Rafa achou um gravador no fundo de um pneu. Na etiqueta: 'Para a Hana, quando ela tiver graxa na unha'.");
        Quests.TalkTo("rafa", "rafa_q1", "A Rafa achou alguma coisa do seu avô."); Quests.S("Escute a fita no gravador, em cima da bancada.", () => Story.WasSeen("vo_fita1"), () => Minis.Spot("fita"), () => Tape("vo_fita1", "nº 1"));

        Quests.Q("c2b", "O número 27", "tiao", "done=c2a, sj>=10", "Na fita, o Vovô fala de um carro de corrida. O Seu Tião guarda tudo. Talvez guarde isso também.");
        Quests.TalkTo("tiao", "tiao_q1", "Procure o Seu Tião no ferro-velho, na avenida de trás.");
        Quests.S("Ache a porta com o número 27 no meio da sucata.", () => Has("porta27"), () => Minis.Spot("porta27"), () => { if (!Has("porta27")) Minis.Thing("porta27", Layout.Junkyard + V(-7.5f, 3.4f, .05f), () => "[E] Uma porta amarela... número 27", () => { Story.Set("porta27"); Story.Note("porta27"); Minis.Remove("porta27"); }, Door27); });
        Quests.TalkTo("tiao", "tiao_q2", "Mostre a porta para o Seu Tião."); Quests.S("Escute a fita nº 2 na bancada.", () => Story.WasSeen("vo_fita2"), () => Minis.Spot("fita"), () => Tape("vo_fita2", "nº 2"));

        Quests.Q("c2c", "Asfalto de verdade", "aya", "done=c2b, sj>=12", "A Liga da Vila corre no autódromo novo, depois do posto. Dizem que tem uma piloto que não sorri.");
        Quests.TalkTo("aya", "aya_q1", "Vá ao autódromo e conheça a Aya. Fica a leste, pela estrada depois do posto."); Quests.On("race_finish:*", "Complete uma corrida no autódromo. Chegar em último também conta.", null, Gate).done = () => Story.V("races") > 0; Quests.TalkTo("jo", "jo_q1", "Fale com a Jô, a chefe de box.");
        Last.end = () => { Story.Set("chapter", 3); if (Story.V("wins") > 0) Story.Set("won_any"); }; Last.money = 300;

        Quests.Q("c3a", "A moça da fotografia", "sakura", "done=c2c, sj>=15", "Numa foto de 1989 tem o Vovô, um Opala amarelo, e uma moça de leque que você já viu em algum lugar.");
        Quests.TalkTo("sakura", "sakura_q1", "Mostre a foto para a Sakura, no cassino."); Quests.S("Escute a fita nº 3 na bancada.", () => Story.WasSeen("vo_fita3"), () => Minis.Spot("fita"), () => Tape("vo_fita3", "nº 3"));

        Quests.Q("c3b", "O que aconteceu em 89", "kenji", "done=c3a, sj>=18", "O Kenji cresceu ouvindo uma história sobre o seu avô. Você tem a outra metade dela numa fita.");
        Quests.TalkTo("tiao", "tiao_q3", "Pergunte ao Seu Tião quem mais estava lá."); Quests.S("Escute a fita nº 4 na bancada.", () => Story.WasSeen("vo_fita4"), () => Minis.Spot("fita"), () => Tape("vo_fita4", "nº 4")); Quests.TalkTo("kenji", "kenji_q2", "Conte ao Kenji o que está na fita.");
        Last.end = () => Story.Set("chapter", 4);

        Quests.Q("festa", "O primeiro ronco", "tereza", "done=gol, golruns", "O Gol pegou. Doze anos de silêncio, e agora a rua inteira ouviu.");
        Quests.TalkTo("tereza", "tereza_q3", "A Dona Tereza ouviu o motor lá da calçada."); Quests.TalkTo("akemi", "akemi_q2", "Conte para a Akemi. Ela vai fingir que não se importa."); Quests.Ring("vo", "vo_fone1"); Last.rep = 5;

        Quests.Q("divida", "Dívida é dívida", null, "done=c1b, sj>=9", "O IPTU atrasado da oficina: quinze mil reais. Dá para pagar aos poucos, no banco do computador.", true);
        Quests.S("", () => Quests.Debt <= 0).live = () => "Pague o IPTU no banco do computador. Faltam " + Game.Brl(Quests.Debt) + "."; Last.note = "recibo"; Last.rep = 6;

        Quests.Q("c5a", "A Liga da Vila", "aya", "done=c3b, done=festa, sj>=20", "Sua oficina tem carro, tem equipe e tem rival. Falta a taça.");
        Quests.TalkTo("aya", "aya_q2", "A Aya tem um lugar na grade para você."); Quests.On("race_finish:*", "Corra com o Gol do Vovô no autódromo.", v => Story.LastCar == "gol", Gate); Quests.TalkTo("kenji", "kenji_q3", "O Kenji quer conversar antes da final."); Quests.On("race_finish:*", "Vença uma corrida da Liga da Vila.", v => v == 1, Gate);
        Last.end = () => { Story.Set("chapter", 5); Story.Set("won_any"); }; Last.money = 3000; Last.note = "taca";

        Quests.Q("c6", "O caminho do mar", "vo", "done=c5a, sj>=24", "O telefone toca mais cedo que o normal. Do outro lado tem barulho de onda.");
        Quests.Ring("vo", "vo_fone2"); Quests.Fix("s36", "Faça o Opala da fotografia cantar de novo. A Sakura vai trazer."); Quests.S("Volte para casa e durma. Amanhã é um dia grande.", () => Game.I.day > Story.V("job_s36"), () => Layout.House + Vector3.up * 1.6f);
        Quests.S("Tem alguém na porta da oficina.", () => Quests.Near(Layout.Workshop + Vector3.forward * 2, 7), () => Layout.Workshop + new Vector3(-2.4f, 1.8f, 1.6f), VoHome); Quests.TalkTo("vo", "vo_fim1", "...");
        Last.end = () => { Story.Set("chapter", 6); Story.Set("fim"); var o = Car.Create(Minis.Def("opala"), new Vector3(-13, .05f, 5.9f), 90, Kit.Hex("e6b422")); o.Complete(.95f, .02f); o.owned = true; Game.I.Open(new EndPanel()); };

        // ---------- part two: the climb that was never finished
        Quests.Q("zoe0", "Doutora do Motor", "zoe", "sj>=3", "Uma moça de jaleco está ouvindo os carros da rua. Um por um.", true); Quests.TalkTo("zoe", "zoe_q1", "Converse com a Zoe, na calçada perto da padaria."); Last.love = 2;
        Quests.Q("mel0", "Turbo não é brinquedo", "mel", "job_u02", "A Mel põe turbo em tudo. Agora ela quer ver um no SEU carro.", true); Quests.TalkTo("mel", "mel_q1", "Fale com a Mel, em frente à oficina."); Missions.Mod("turbo", "Instale um kit turbo em um carro seu (Peças, Preparação)."); Quests.TalkTo("mel", "mel_q2", "Mostre o turbo para a Mel."); Last.love = 3; Last.lesson = "turbo";

        Quests.Q("c7a", "Quatro minutos e onze", "vo", "done=c6", "O Vovô achou um cronômetro parado no fundo da mala. Falta terminar uma corrida de 1989.");
        Quests.TalkTo("vo", "vo_p1", "O Vovô quer mostrar uma coisa."); Quests.TalkTo("helena", "helena_q1", "Procure a Helena, na Estrela Motors, no Centro."); Quests.Fix("u08", "Ouça o clássico da Helena e ache o capricho dele."); Quests.TalkTo("helena", "helena_q2", "Fale com a Helena."); Last.end = () => Story.Set("chapter", 7); Last.money = 2000;
        Quests.Q("c7b", "A rainha da pista", "kaori", "done=c7a, sj>=26", "Tem um carro branco no autódromo que não faz barulho de esforço. A dona dele também não.");
        Quests.TalkTo("kaori", "kaori_q1", "Conheça a Kaori, no autódromo."); Quests.On("race_finish:*", "Termine uma corrida no pódio, entre os três primeiros.", v => v <= 3, Gate); Quests.TalkTo("valentina", "valentina_q1", "A Valentina pediu para você passar na Estrela Motors. Sozinha."); Quests.TalkTo("kenji", "kenji_q4", "Leve o contrato para o Kenji."); Last.end = () => Story.Set("chapter", 8);
        Quests.Q("c8a", "O número na mureta", "rin", "done=c7b", "Uma piloto calada desce a Serra da Capivara toda noite. Ela sabe de alguma coisa.");
        Quests.TalkTo("rin", "rin_q1", "Fale com a Rin, perto do autódromo."); Quests.S("Suba até o mirante da serra, de noite (depois das 18h).", () => Quests.Near(new Vector3(-528, 0, 218), 26) && (Game.I.hour >= 18 || Game.I.hour < 5), () => new Vector3(-528, Land.Y(-528, 218) + 2, 218)); Quests.TalkTo("rin", "rin_q2", "Volte e conte à Rin o que você viu.");
        Quests.Q("c8b", "Equipe 27", "jade", "done=c8a", "Piloto, turbo, doutora, chapéu. Falta som, falta apoio, falta melancia.");
        Quests.TalkTo("jade", "jade_q1", "A Jade quer entrar na equipe. Ela não vai aceitar um não."); Quests.Fix("u03", "Conserte a elétrica do carro de som da Jade."); Quests.TalkTo("jade", "jade_q2", "Ouça o som da Jade."); Quests.TalkTo("clara", "clara_q1", "Chame a Clara, na Praia do Sossego, para o carro de apoio."); Last.love = 2;
        Quests.Q("c9", "A Subida", "kaori", "done=c8b, sj>=28", "O regulamento é claro: carro preparado, inteiro, e uma equipe local. O resto é estrada.");
        Quests.S("", () => Climb() != null).live = ClimbText; Quests.On("race_finish:*", "Vença uma corrida da Liga com o carro preparado. A Kaori vai estar olhando.", v => v == 1 && Ready27(Game.I.player.car), Gate); Quests.S("Agora a serra. Leve o carro preparado até o mirante. O Vovô está com o cronômetro.", () => Quests.Near(new Vector3(-528, 0, 218), 26) && Game.I.player.car && Ready27(Game.I.player.car), () => new Vector3(-528, Land.Y(-528, 218) + 2, 218)); Quests.TalkTo("kaori", "kaori_q2", "A Kaori está esperando no autódromo."); Quests.TalkTo("vo", "vo_fim2", "O Vovô quer te mostrar o cronômetro.");
        Last.money = 40000; Last.rep = 15; Last.end = () => { Story.Set("chapter", 9); Story.Set("fim2"); Game.I.Open(new EndPanel(2)); };
    }
    /// A car the rules of the climb accept: turbo, bigger brakes, sport suspension, nothing broken.
    static bool Ready27(Car c) { return c && c.owned && c.Mod("turbo") && c.Mod("freios") && c.Mod("suspensao") && c.motor && !c.motor.seized; }
    static Car Climb() { return Car.All.Find(Ready27); }
    static string ClimbText() { Car b = null; int bn = -1; foreach (var c in Car.All) if (c && c.owned) { int n = (c.Mod("turbo") ? 1 : 0) + (c.Mod("freios") ? 1 : 0) + (c.Mod("suspensao") ? 1 : 0); if (n > bn) { bn = n; b = c; } } if (!b) return "Você precisa de um carro."; var l = new List<string>(); if (!b.Mod("turbo")) l.Add("turbo"); if (!b.Mod("freios")) l.Add("freios maiores"); if (!b.Mod("suspensao")) l.Add("suspensão esportiva"); return l.Count == 0 ? "O " + b.def.name + " precisa de um motor inteiro." : "Prepare um carro seu para a Subida. No " + b.def.name + " faltam: " + string.Join(", ", l) + "."; }
    static void Door27(Transform m) { Kit.Box(m, new Vector3(0, .5f, 0), new Vector3(1.1f, .95f, .07f), Kit.Mat(Kit.Hex("e6b422"), .5f), true, new Vector3(-14, 20, 0)); Kit.Text(m, new Vector3(-.03f, .52f, -.07f), "27", .5f, Kit.Hex("1d1d20"), new Vector3(-14, 20, 0)); }

    static void Side()
    {
        var bakery = Layout.Bakery + new Vector3(0, .1f, -3);
        Quests.Q("bolo", "Bolo não gosta de freada", "yuki", "job_s01, sj>=3", "Um bolo de três andares, uma Kombi emprestada e muitas lombadas.", true);
        Quests.TalkTo("yuki", "yuki_s1", "A Yuki precisa de uma mãozinha na padaria.");
        Last.retry = 1; Missions.Do("", () => new Haul { Loan = Minis.Loan("bolo", Minis.Def("kombi", "van"), new Vector3(Layout.Bakery.x + 7, .05f, 5.7f), 90), car = c => false, load = "Bolo da Yuki", fragile = 3.2f, broken = "O bolo virou... pudim. A Yuki não ficou brava. Isso é pior.", carText = "Use a Kombi da padaria, parada na porta." }.Add("o", "bolo", Haul.At_("padaria.porta", 2), "na mesinha, na porta da padaria", () => Layout.Casino + new Vector3(0, .1f, 3.4f), "para a Sakura, no cassino", Haul.Cake, null, false, "sakura"));
        Quests.TalkTo("sakura", "sakura_s1", "Entregue o bolo para a Sakura."); Last.clean = () => Minis.Return("bolo"); Last.money = 150; Last.love = 4;

        Quests.Q("caramelo", "Procura-se: Caramelo", "carol", "sj>=5", "O cachorro mais famoso da rua sumiu bem no dia do banho.", true);
        Quests.TalkTo("carol", "carol_s1", "A Carol está preocupada com o Caramelo.");
        Clue("pata1", Layout.Bakery + new Vector3(3, .1f, -2.2f), "Pegadas com farinha", "Pegadas de farinha indo para o campinho. Alguém tomou café na padaria."); Clue("pata2", new Vector3(20, .1f, 52), "Uma bola babada", "Bola babada, ainda quentinha. As pegadas atravessam para o boteco."); Clue("pata3", Layout.Boteco + new Vector3(2.5f, .1f, 2.2f), "Um prato lambido", "Um prato de torresmo, limpo como louça de comercial. Tem um rabo abanando ali perto do cassino...");
        Quests.S("Achou! Chegue perto do Caramelo.", () => { var d = Dog; return !d || Vector3.Distance(d.transform.position, Game.I.player.transform.position) < 2.6f; }, () => Dog ? (Vector3?)(Dog.transform.position + Vector3.up) : null, () => { if (Dog && Vector3.Distance(Dog.transform.position, Game.I.player.transform.position) > 12) Dog.transform.position = Layout.Casino + new Vector3(-11, .12f, 1.6f); });
        Quests.TalkTo("carol", "carol_s2", "Conte para a Carol que o fugitivo foi localizado."); Last.love = 4; Last.money = 60;

        Quests.Q("pastel", "Emergência de pastel", "malu", "sj>=6", "A Malu está há seis horas na mesma partida e não pode largar o controle.", true);
        Quests.TalkTo("malu", "malu_s1", "A Malu está gritando do fliperama. É fome."); Quests.TalkTo("yuki", "yuki_s2", "Peça o pastel especial na Padaria Estrela."); Quests.TalkTo("malu", "malu_s2", "Leve o pastel para a Malu antes que esfrie."); Last.love = 3; Last.note = "fichas";

        Quests.Q("chupeta", "Chupeta na avenida", "nina", "job_s11, sj>=9, bought", "A bateria da Nina morreu ao vivo, com doze mil pessoas assistindo.", true);
        Quests.Ring("nina", "nina_s1"); Quests.S("Pare um carro seu, ligado, do lado do carro da Nina. Depois use os cabos.", () => Has("chupeta"), () => Above("nina"), JumpStart); Quests.Ring("nina", "nina_s2"); Last.end = () => Minis.Return("nina"); Last.love = 4; Last.rep = 3;

        Quests.Q("empurra", "Empurra que pega", "cris", "job_s10, sj>=11", "Um carro parado no meio da faixa. A lei é clara: alguém tem que empurrar.", true);
        Quests.TalkTo("cris", "cris_s1", "A Cris está apitando sem parar.");
        Quests.S("Vá para trás do carro e segure [E] para empurrar até o meio-fio.", () => Has("empurrou"), () => Above("empurra"), () => { if (Has("empurrou")) return; var c = Minis.Loan("empurra", Minis.Def("brasilia", "fusca", "uno"), new Vector3(72, .05f, 2.3f), 270); c.charge = 0; Pushable.On(c, () => Story.Set("empurrou"), new Vector3(62, .05f, 2.3f), new Vector3(52, .05f, 4), new Vector3(46, .05f, 5.7f)); });
        Quests.TalkTo("cris", "cris_s2", "Avise a Cris que a via está livre."); Last.end = () => Minis.Return("empurra"); Last.love = 4; Last.note = "multa";

        Quests.Q("foto", "Luz de cinco da tarde", "nina", "sj>=8, job_s11", "A Nina quer uma foto do Fusca azul no pôr do sol. O Fusca da Dona Tereza nunca foi modelo.", true);
        Quests.TalkTo("nina", "nina_s3", "A Nina teve uma ideia. Isso costuma dar trabalho."); Quests.TalkTo("tereza", "tereza_s1", "Peça o Fusca emprestado para a Dona Tereza.");
        Quests.S("Leve o Fusca até o fim da rua, a oeste, e tire a foto entre 16h30 e 18h30.", () => Has("fotofusca"), () => PhotoReady ? Minis.Spot("tripe") : Minis.Driving("foto") ? PhotoAt + Vector3.up * 1.5f : Above("foto"), PhotoScene);
        Quests.TalkTo("nina", "nina_s4", "Mostre a foto para a Nina."); Last.end = () => { Minis.Return("foto"); Minis.Remove("tripe"); }; Last.love = 3; Last.rep = 3; Last.money = 200; Last.note = "foto_fusca";

        Quests.Q("entregas", "Um dia de Duda", "duda", "sj>=10", "A Duda torceu o pé. As encomendas não torceram.", true);
        Quests.TalkTo("duda", "duda_s1", "A Duda está sentada, com o pé para cima. Isso nunca acontece.");
        Last.retry = 1; Missions.Do("", () => new Haul { Loan = Minis.Loan("duda", Minis.Def("cg", "moto", "uno"), new Vector3(13, .05f, 5.9f), 270), car = c => false, load = "Encomendas", fragile = 1.6f, broken = "A caixa fez 'crec'. A Duda ouviu daqui.", seconds = 210, clock = "Prazo da Duda", late = "Passou do prazo. A Duda já está mancando atrás de você.", carText = "Use a moto da Duda, na porta da oficina." }.Add("a", "encomenda do Zé", Haul.At_(new Vector3(10.6f, .1f, 6.6f)), "ao lado da moto", Haul.At_("boteco.porta"), "no Bar do Zé", Haul.Parcel, "Zé: \"Pode deixar no balcão. Ou no chão. Ou no coração.\"").Add("a", "encomenda da Yuki", Haul.At_(new Vector3(10.6f, .1f, 6.6f)), "ao lado da moto", Haul.At_("padaria.porta"), "na padaria", Haul.Parcel, "Yuki: \"São as forminhas! Obrigada, obrigada, desculpa!\"").Add("a", "encomenda da Sakura", Haul.At_(new Vector3(10.6f, .1f, 6.6f)), "ao lado da moto", () => Layout.Casino + new Vector3(0, .1f, 3.4f), "na porta do cassino", Haul.Parcel, "\"Baralhos novos.\" Só isso, no recibo.")); Last.clean = () => Minis.Return("duda");
        Quests.TalkTo("duda", "duda_s2", "Conte para a Duda como foi."); Last.end = () => Minis.Return("duda"); Last.love = 5; Last.money = 260;

        Quests.Q("recorde", "Três letras na tela", "malu", "done=pastel, sj>=9", "O recorde da máquina do fundo é de um tal de 'TNK'. Desde 1987.", true);
        Quests.TalkTo("malu", "malu_s3", "A Malu quer te mostrar uma tela de recordes."); Quests.On("arcade:*", "Jogue no fliperama e faça mais de 1.000 pontos em qualquer máquina.", v => v >= 1000, () => Layout.Arcade + Vector3.up * 2); Quests.TalkTo("malu", "malu_s4", "Mostre a pontuação para a Malu."); Last.love = 4; Last.note = "tnk";

        Quests.Q("verso", "Páginas soltas", "luna", "sj>=8", "O caderno de poemas da Luna perdeu três páginas. O vento gosta de ler.", true);
        Quests.TalkTo("luna", "luna_s1", "A Luna está olhando para o chão da rua, procurando."); Page("pagina1", new Vector3(37, .13f, -7), "\"A roda gira, e eu também, sem sair da mesa.\""); Page("pagina2", new Vector3(16, .13f, 6.4f), "\"Quem embaralha a noite não escolhe a carta do dia.\""); Page("pagina3", new Vector3(-12, .13f, -6.5f), "\"Há motores que dormem. Não é o mesmo que morrer.\""); Quests.TalkTo("luna", "luna_s2", "Devolva as páginas para a Luna."); Last.love = 5; Last.note = "poema";

        Quests.Q("tempo", "Volta no quarteirão", "rafa", "job_s14, sj>=13", "A Rafa jura que ninguém dá a volta no quarteirão em um minuto e trinta e cinco.", true);
        Quests.TalkTo("rafa", "rafa_s1", "A Rafa está com um cronômetro. Cuidado.");
        Quests.S("Dê a volta no quarteirão com o carro da Rafa.", () => Has("rota_rafa"), () => Minis.Driving("rafa") ? Minis.RouteAt() : Above("rafa"), () => { Minis.Loan("rafa", Minis.Def("chevette", "gol"), new Vector3(-20, .05f, 5.9f), 270, "2f7d4f"); Minis.Route("rota_rafa", "Volta no quarteirão", 95, true, new Vector3(-60, .05f, 2.2f), new Vector3(-150, .05f, 60), new Vector3(-60, .05f, 142), new Vector3(60, .05f, 142), new Vector3(150, .05f, 70), new Vector3(40, .05f, 2.2f)); }).live = Minis.RouteText;
        Quests.TalkTo("rafa", "rafa_s2", "Devolva o carro, inteiro, para a Rafa."); Last.end = () => Minis.Return("rafa"); Last.love = 5; Last.money = 200;

        Quests.Q("feira", "A Kombi que dormiu na feira", "lara", "job_s16, sj>=14", "A Lara voltou de carona e a Kombi ficou. Ela esquenta. Alguém precisa trazer com jeitinho.", true);
        Quests.Ring("lara", "lara_s1");
        Quests.S("Busque a Kombi na avenida de trás e traga até a oficina sem ferver.", () => Minis.Driving("lara") && Quests.Near(Layout.Workshop + Vector3.back * 3, 9), () => Minis.Driving("lara") ? Layout.Workshop + new Vector3(0, 2, -3) : Above("lara"), () => Minis.Loan("lara", Minis.Def("kombi", "van"), new Vector3(-78, .05f, 145.8f), 90)).live = () => { var c = Minis.Get("lara"); return Minis.Driving("lara") && c.motor ? "Traga a Kombi até a oficina. Temperatura: " + c.motor.temp.ToString("F0") + " °C" + (c.motor.temp > 105 ? "  DEVAGAR!" : "") : "Busque a Kombi da Lara na avenida de trás."; };
        Quests.TalkTo("lara", "lara_s2", "Avise a Lara que a Kombi dormiu em casa."); Last.end = () => Minis.Return("lara"); Last.love = 5; Last.money = 180;

        Quests.Q("panfleto", "Panfletos ao vento", "mika", "sj>=7", "Mil panfletos, um ventilador e uma Mika.", true);
        Quests.TalkTo("mika", "mika_s1", "A Mika está correndo atrás de papel."); foreach (var f in new[] { V(58, 6.4f), V(33, -6.6f), V(70, -6.4f) }) Page("panf" + (int)f.x, f + Vector3.up * .03f, "\"CASSINO DA SAKURA: hoje a sorte está de bom humor!\"", "Panfleto rosa"); Quests.TalkTo("mika", "mika_s2", "Devolva os panfletos para a Mika."); Last.love = 4;

        Quests.Q("encomenda", "Encomenda para o box 3", "akemi", "done=c2c, sj>=13", "A Akemi não sai do balcão. Mas a peça precisa sair.", true);
        Quests.TalkTo("akemi", "akemi_s1", "A Akemi tem uma encomenda urgente."); Quests.TalkTo("jo", "jo_s1", "Leve a caixa para a Jô, no autódromo."); Quests.TalkTo("akemi", "akemi_s2", "Conte para a Akemi o que a Jô disse."); Last.love = 5; Last.money = 120;

        Quests.Q("soneca", "Turno da soneca", "yumi", "job_s07, sj>=8", "A Yumi não dorme há vinte minutos.", true);
        Quests.TalkTo("yumi", "yumi_s1", "A Yumi do posto quer pedir um favor. Quando acordar."); Quests.S("Compre um travesseiro de pescoço (loja on-line, em Presentes).", () => Story.V("g_travesseiro") > 0); Quests.TalkTo("yumi", "yumi_s2", "Leve o travesseiro para a Yumi."); Last.love = 5;

        Quests.Q("emprestado", "O que o Zé não devolveu", "tiao", "done=c2b, sj>=11", "O Vovô emprestou peças do Gol em 2010. O Seu Tião sabe onde foram parar.", true);
        Quests.TalkTo("tiao", "tiao_s1", "O Seu Tião lembrou de umas peças do Gol."); Quests.S("Compre um café especial (loja on-line, em Presentes).", () => Story.V("g_cafe") > 0); Quests.TalkTo("tiao", "tiao_s2", "Troque o café pelas peças com o Seu Tião."); Last.love = 4;
    }

    // ---------------- scenes
    static readonly Vector3 PhotoAt = new Vector3(-118, .05f, 5.6f);
    static bool PhotoReady { get { var c = Minis.Get("foto"); return c && Vector3.Distance(c.transform.position, PhotoAt) < 9; } } static bool GoldenHour { get { return Game.I.hour >= 16.5f && Game.I.hour <= 18.5f; } }
    static void PhotoScene()
    {
        if (Has("fotofusca")) return; Minis.Loan("foto", Minis.Def("fusca", "brasilia"), new Vector3(-13, .05f, 5.9f), 270, "7fc6d6");
        Minis.Thing("tripe", PhotoAt + new Vector3(3.5f, .1f, -11.4f), () => !PhotoReady ? "Tripé da Nina\nFalta o Fusca no enquadramento" : !GoldenHour ? "Tripé da Nina\nA luz boa é das 16h30 às 18h30" : "[E] Tirar a foto", () => { if (!PhotoReady || !GoldenHour) { Sfx.Play("error"); return; } var c = Minis.Get("foto"); var p = Game.I.player; p.TestAim(c, p.transform.position, c.transform.position + Vector3.up * .8f, false); Minis.Photo("Azulão, 1975. Continua lindo.", () => Story.Set("fotofusca")); },
            m => { var k = Kit.Mat(Kit.Hex("2a2a30"), .4f); foreach (var a in new[] { 0f, 120f, 240f }) Kit.Pipe(m, new[] { new Vector3(0, 1.1f, 0), Quaternion.Euler(0, a, 0) * new Vector3(.2f, 0, 0) }, .012f, k); Kit.Box(m, new Vector3(0, 1.18f, 0), new Vector3(.17f, .11f, .09f), k); Kit.Cyl(m, new Vector3(0, 1.18f, .07f), .035f, .07f, k, new Vector3(90, 0, 0)); });
    }
    static Car Helper(Car dead) { return Car.All.Find(c => c && c != dead && c.owned && c.motor && c.motor.running && Vector3.Distance(c.transform.position, dead.transform.position) < 7.5f); }
    static void JumpStart()
    {
        if (Has("chupeta")) return; var c = Minis.Loan("nina", Minis.Def("miata", "uno"), new Vector3(-104, .05f, 5.8f), 270, "ff9bf0"); c.charge = .04f; c.hoodOpen = true;
        Minis.Thing("cabos", c.transform.position + new Vector3(-2.6f, 0, 0), () => Helper(c) ? "[E] Ligar os cabos de chupeta" : "Cabos de chupeta\nPrecisa de um carro seu com o motor ligado aqui perto", () => { if (!Helper(c)) { Sfx.Play("error"); return; } Sfx.Play("backfire", .5f); Fx.Burst(c.transform.position + Vector3.up, Kit.Hex("8fd8ff"), 18, 3, .2f); c.charge = .9f; c.ignitionOn = true; if (c.motor) { c.motor.running = true; c.motor.rpm = 1200; } Story.Set("chupeta"); Minis.Remove("cabos"); },
            m => { Kit.Torus(m, new Vector3(0, .04f, 0), .2f, .02f, Kit.Mat(Kit.Hex("c0303a"), .4f)); Kit.Torus(m, new Vector3(.06f, .07f, .03f), .19f, .02f, Kit.Mat(Kit.Hex("1d1d20"), .4f)); });
    }
    static Dog dog; static Dog Dog { get { if (!dog) dog = UnityEngine.Object.FindFirstObjectByType<Dog>(); return dog; } }
    static void Clue(string key, Vector3 p, string name, string text) { Quests.S("Siga a pista do Caramelo.", () => Has(key), () => p + Vector3.up, () => { if (!Has(key)) Minis.Thing(key, p, () => "[E] " + name, () => { Story.Set(key); Game.I.Say(text, UI.Yellow); Sfx.Play("bark", .6f); Minis.Remove(key); }, Paws); }); }
    static void Paws(Transform t) { var m = Kit.Mat(Kit.Hex("f3ead8"), .1f); for (int i = 0; i < 4; i++) { var o = new Vector3((i % 2) * .16f - .08f, .012f, i * .22f - .3f); Kit.Cyl(t, o, .035f, .006f, m); for (int k = -1; k < 2; k++) Kit.Cyl(t, o + new Vector3(k * .03f, 0, .045f), .013f, .006f, m); } }
    static void Page(string key, Vector3 p, string text, string name = "Uma página solta") { Quests.S(name + ": recolha do chão.", () => Has(key), () => p + Vector3.up * .5f, () => { if (!Has(key)) Minis.Thing(key, p, () => "[E] " + name, () => { Story.Set(key); Game.I.Say(text, UI.Cream); Sfx.Play("card"); Minis.Remove(key); }, t => Kit.Box(t, new Vector3(0, .01f, 0), new Vector3(.21f, .004f, .3f), Kit.Mat(Kit.Hex(name[0] == 'P' ? "ff9ccc" : "fbf6ea"), .1f), false, new Vector3(0, 25, 3))); }); }
    /// From here on Vovô sits in front of his workshop.
    static void VoHome() { Story.Set("vo_home"); PlaceVo(); }
    public static void PlaceVo() { if (Story.Has("vo_home") && !Npc.Find("vo")) Npc.Place("vo", Story.Root, new Vector3(-2.4f, .02f, 9.4f), 180, Pose.Idle); }
}

/// The last page.
public class EndPanel : IPanel
{
    readonly float t0 = Time.unscaledTime; readonly string T; public EndPanel(int part = 1) { T = part == 1 ? T1 : T2; }
    const string T2 = "A SUBIDA\n\n\nTrês minutos e cinquenta e oito.\n\nA estrada da serra continua aberta. Tem uma placa nova na última curva, pintada à mão: 27.\n\nA Kaori aparece às quintas. Ela come o pão devagar agora.\n\nA Rin desenhou todas vocês no caderno. Não mostra para ninguém.\n\nA Mel pôs um turbo na cafeteira. Funciona.\n\nA Valentina dirigiu um dos carros. Com lenço no cabelo.\n\nO Kenji levou o pai até a mureta. Os dois ficaram um tempo lá.\n\nE o cronômetro está na parede da oficina, andando.\nAlguém dá corda nele todo dia.\n\n\n\nObrigada por jogar até aqui.\nA porta continua aberta.";
    const string T1 = "OFICINA DO VOVÔ\n\n\nO Vovô voltou a morar na casa da esquina.\nEle não aperta mais parafuso. Ele aponta.\n\nO Kenji estaciona o M3 na sua frente toda sexta. Para o café, diz ele.\n\nA Akemi pendurou uma foto sua atrás do balcão. Nega até hoje.\n\nA Dona Tereza ensina a rua inteira a dirigir no Azulão.\n\nO Caramelo tomou banho. Uma vez.\n\nE o Gol...\no Gol nunca mais ficou parado.\n\n\n\nObrigada por jogar.\nA oficina continua aberta: tem sempre mais um carro na porta.";
    public void OnClose() { StoryBus.Fire("ending"); }
    public void Draw() { float u = Time.unscaledTime - t0; UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.07f, .03f, .09f, Mathf.Clamp01(u * .7f) * .93f)); var s = new GUIStyle(UI.Center) { fontSize = 34, alignment = TextAnchor.UpperCenter }; UI.L(new Rect(360, Mathf.Max(60, 1000 - u * 46), 1200, 1300), T, s); if (u > 6 && UI.Button(new Rect(840, 980, 240, 58), "Continuar", true)) Game.I.Close(); }
}
