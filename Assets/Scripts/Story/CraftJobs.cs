using System.Linq;
using UnityEngine;

/// v6: jobs that use what the Gol taught: half an engine at a time. Conversations: _talk/oficio.txt.
static class CraftJobs
{
    static Quest Q { get { return Quests.Last; } } static void T(string npc, string convo, string text = null) { Quests.TalkTo(npc, convo, text); }
    static readonly string[] Low = { "mainbearing", "crank", "rodbearing", "piston", "oilpump", "oilpan", "crankpulley" }, Top = { "headgasket", "head", "camshaft", "valvecover" };
    static void O(string id, string title, string giver, string where, string need, string desc, int money, int love, int rep) { Missions.Offer(id, "carro", title, giver, where, "golruns, " + need, desc, money, love, rep); }
    static void OnStand(string what, string engine, string[] fams, string[] ready, params string[] missing) { string id = Q.id; Missions.Do(what, () => new Bench { what = what, engine = engine, fams = fams, ready = ready, missing = missing }); Q.clean = () => Bench.Take(id); }
    public static void Make()
    {
        O("o_junta", "Cabeça quente", "neide", "no Sítio da Lara", "sj>=10", "O Gol do sítio ferveu no meio da colheita. O motor chegou antes do carro.", 1250, 4, 4); T("neide", "neide_o1"); OnStand("Motor da Neide: refaça a parte de cima", "ap", Top, Low, "headgasket"); T("neide", "neide_o2", "Avise a Dona Neide que o motor ficou pronto.");
        O("o_fundo", "O trovão do Nelson", "nelson", "na banca de jornal", "sj>=13", "O Chevette do Nelson faz um barulho que assusta até manchete.", 2150, 4, 4); T("nelson", "nelson_o1"); ShopMissions.FixAndBring("chevette", "8a2f2f", "knock mains", "O Chevette do Nelson está na frente da oficina, com barulho grave lá embaixo. Descubra o que está gasto e troque.", () => Folk.At("banca.vaga"), "Leve o Chevette até a banca."); T("nelson", "nelson_o2", "Entregue a chave ao Nelson.");
        O("o_ponto", "Dois dentes fora", "caio", "na Turbo & Cia, no Centro", "sj>=15", "O Caio trocou uma correia ouvindo rádio. A música era boa. A correia, nem tanto.", 1050, 4, 3); T("caio", "caio_o1"); ShopMissions.FixAndBring("escort", "e6e6ea", "timing", "O Escort do Caio está na frente da oficina. Pega mal e não tem força: alguma coisa perdeu o ponto.", () => Folk.At("turbo.vaga"), "Leve o Escort até a Turbo & Cia."); T("caio", "caio_o2", "Entregue a chave ao Caio.");
        O("o_caixa", "Motor numa caixa", "tiao", "no ferro-velho", "sj>=18, done=o_junta", "O Seu Tião desmontou um motor para limpar. Isso foi em março. De 2016.", 3400, 5, 5); T("tiao", "tiao_o1"); OnStand("Motor do Tião: do bloco até o ponto", "ap", Low.Concat(Top).Concat(new[] { "campulley", "tensioner", "timingbelt" }).ToArray(), new string[0], "rodbearing", "timingbelt"); T("tiao", "tiao_o2", "Conte para o Seu Tião.");
        O("o_opala", "Seis em linha", "theo", "no Encontro, das 19h às 4h", "sj>=22, done=o_fundo", "O Theo quer o motor do Opala com embreagem nova. A cabeça dele também esquentou, mas isso você não conserta.", 2600, 5, 5); T("theo", "theo_o1"); OnStand("Motor do Opala do Theo: cabeçote e embreagem", PartDB.Car("opala").engine, Top.Concat(new[] { "flywheel", "clutch" }).ToArray(), Low, "headgasket", "clutch"); T("theo", "theo_o2", "Conte para o Theo, no Encontro.");
    }
}
