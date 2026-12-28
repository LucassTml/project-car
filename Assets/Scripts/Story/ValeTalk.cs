using System.Collections.Generic;
using UnityEngine;

/// People, papers and the mission of the Vale do Apito. Conversations: Resources/Voice/_talk/vale.txt.
public static class ValeTalk
{
    static void X(string id, string model, int dye, string name, string job, string col, string where, string bio) { Cast.All[id] = new CastInfo { id = id, name = name, job = job, color = Kit.Hex(col), where = where, bio = bio, love = "cafe", like = "bombom flores bolo" }; Cast.Models[id] = model; if (dye > 0) Cast.Dye[id] = dye; }
    public static void Make()
    {
        X("zito", "ped04", 3, "Zito", "Cronometrista do barro", "e0a050", "Pista do Barro", "Tem dois cronômetros: um que funciona e um que era do pai."); X("lurdinha", "ped10", 2, "Lurdinha", "Caldo de cana", "9bd06a", "Pista do Barro", "Mói cana desde menina e tem opinião sobre a sua tração."); X("gil", "ped02", 4, "Gil", "Trilheiro", "6fc3df", "Pista do Barro", "Caiu em todas as curvas da pista. Deu nome a cada uma.");
        X("dirce", "ped08", 5, "Dirce", "Voltou para a casa nº 5", "ffb56b", "Vila do Apito", "Saiu da vila com seis anos. Voltou com três netos e uma vassoura."); X("jura", "ped06", 3, "Seu Jurandir", "Voltou para a vila", "a9c6d9", "Vila do Apito", "Era o goleiro do time da usina. Ainda não aceitou o placar de 86.");
        Missions.Offer("vale", "historia", "O apito das cinco e dez", "neide", "no Sítio da Lara", "wheels, sj>=4", "Na vila abandonada da usina, a capela acende sozinha, um rádio toca sem luz elétrica, e a galinha da Dona Neide volta de lá de barriga cheia.", 900, 8, 8);
        var q = Quests.Last; q.note = "vale_fim"; q.end = () => { ValeCars.Pickup(); Story.Love("tiao", 5); Story.Love("lara", 3); };
        Quests.TalkTo("neide", "neide_vale1", "Converse com a Dona Neide, no Sítio da Lara.");
        Missions.Do("", ValeMist.Letters); Missions.Do("", () => new ValeMist.Late()); Missions.Do("", ValeMist.Radio); Missions.Do("", ValeMist.Prints); Missions.Do("", ValeMist.Door);
        var s = Quests.TalkTo("tiao", "tiao_vale1", "Tem alguém no galpão. Fale com ele."); s.at = () => ValeMist.ShedDoor + new Vector3(-1.2f, 1.7f, 2);
        Missions.Do("", () => new Haul { load = "Peças do apito", carText = "Pegue um carro seu. A estrada da usina é de terra, mas é gente boa.", plain = true }.Add("o", "gancho de latão", () => ValeMist.Hook, "na entrada da sua oficina, ao lado dos pneus. É onde você pendura o boné", () => ValeMist.Pad(0), "ao lado do apito, dentro da usina", Valve, "\"Então era você.\" O gancho sai com um giro só. É a língua do apito.").Add("o", "cilindro de ar", Haul.At_("borracharia.porta", 1.3f, .2f), "na Borracharia da Rafa", () => ValeMist.Pad(1), "ao lado do apito, dentro da usina", Bottle, "\"Ar para um apito? Leva dois. Mentira, leva um.\" A Rafa não perguntou mais nada."));
        Missions.Do("", ValeMist.Whistle); s = Quests.TalkTo("neide", "neide_vale2", "Tem gente chegando na praça da vila. Fale com a Dona Neide."); s.at = () => ValeVila.Praca + new Vector3(1.4f, 1.8f, -4.4f); Mato.Quiet(q); MatoTalk.Make();
    }
    static void Valve(Transform t) { var b = Kit.Mat(Kit.Hex("d2a03c"), .8f, .9f); Kit.Box(t, new Vector3(0, .15f, .05f), new Vector3(.2f, .3f, .02f), Kit.Mat(Kit.Hex("7a5634"), .2f), false, new Vector3(-6, 0, 0)); Kit.Ball(t, new Vector3(0, .22f, -.02f), new Vector3(.2f, .12f, .2f), Kit.Mat(Kit.Hex("b3322c"), .15f)); Kit.Cyl(t, new Vector3(0, .185f, -.1f), .085f, .012f, Kit.Mat(Kit.Hex("b3322c"), .15f), new Vector3(12, 0, 0), false, 16); Kit.Cyl(t, new Vector3(0, .03f, 0), .06f, .06f, b, null, false, 16); Kit.Cyl(t, new Vector3(0, .09f, 0), .03f, .08f, b, null, false, 12); Kit.Torus(t, new Vector3(0, .15f, 0), .035f, .012f, b, new Vector3(90, 0, 0)); }
    static void Bottle(Transform t) { var c = Kit.Mat(Kit.Hex("3d7fb0"), .45f, .3f); Kit.Cyl(t, new Vector3(0, .1f, 0), .09f, .5f, c, new Vector3(90, 0, 0), false, 16); Kit.Ball(t, new Vector3(0, .1f, .25f), new Vector3(.18f, .18f, .14f), c); Kit.Cyl(t, new Vector3(0, .1f, .34f), .025f, .08f, Kit.Mat(Kit.Hex("c79a3c"), .7f, .8f), new Vector3(90, 0, 0), false, 10); foreach (int s in new[] { -1, 1 }) Kit.Box(t, new Vector3(s * .08f, .015f, 0), new Vector3(.04f, .03f, .3f), Kit.Mat(Kit.Hex("5b3a22")), false); }

    /// Papers for the notebook (called by Papers_).
    public static void Papers(System.Action<string, string, string> P)
    {
        MatoTalk.Papers(P);
        P("vale_c1", "Carta do Zeferino para a filha", "Neide, minha filha,\n\nse o caminhão já levou vocês, não se preocupe com o casaco. Eu guardo. Deixei um bolo no forno, quem chegar primeiro tira.\n\nHoje o apito tocou pela última vez. Toquei mais comprido que o normal. O fiscal reclamou. Eu disse que a corda prendeu.\n\nSeu pai, Zeferino");
        P("vale_c2", "Aviso ao pessoal da vila", "Tirei a língua do apito para ninguém vender. Está com quem conserta as coisas.\n\nFica combinado: quando ele tocar de novo, é porque dá para voltar.\n\nAssinaram 43 famílias. A galinha não assinou, mas estava presente.");
        P("vale_c3", "Livro de ponto, última página", "Confissão de Zeferino, homem do apito.\n\nO relógio da usina sempre foi dez minutos atrasado. O apito das cinco tocava às cinco e dez. A vila dormiu dez minutos a mais por trinta anos, e ninguém reclamou.\n\nSó o Tião da caldeira sabe. Ele usa essa hora até em cadeado.\n\nSe perguntarem, eu nunca escrevi isto.");
        P("vale_fim", "A vila que ficou esperando", "O fantasma era o Seu Tião. Vela na capela, pilha no rádio e milho para a Clotilde, toda noite, desde 1987. \"Casa com rádio ligado não está abandonada. Está esperando.\"\n\nO apito tocou às cinco e dez, fosse que hora fosse.\n\nA Dona Neide achou o casaco. Não serve mais. Ela vestiu mesmo assim.");
        P("vale_olavo", "Bilhete do Olavo", "Quem achou, achou bem.\n\nNa noite em que fugiu com o nosso pagamento, o patrão me mandou esconder isto aqui \"até a poeira baixar\". Disse que era sucata. Sucata inglesa, de 1966.\n\nTranquei com o sino, do jeito que a minha menina riscou na parede. Ele nunca teve coragem de voltar. Eu nunca contei a ninguém.\n\nFique com o carro. Só peço uma coisa: buzine na frente do armazém. Todo mundo ali tem esse dinheiro para receber.\n\nOlavo, maquinista do trole nº 2");
    }
}
