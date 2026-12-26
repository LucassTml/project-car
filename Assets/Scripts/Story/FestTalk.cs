using System;
using System.Collections.Generic;
using UnityEngine;

/// People, missions and small texts of the festivals. The conversations are in Resources/Voice/_talk/festas.txt.
public static class FestTalk
{
    static void X(string id, string model, int dye, string name, string job, string col, string where, string bio) { Cast.All[id] = new CastInfo { id = id, name = name, job = job, color = Kit.Hex(col), where = where, bio = bio, love = "cafe", like = "bombom flores bolo" }; Cast.Models[id] = model; if (dye > 0) Cast.Dye[id] = dye; }
    /// People who only come with the parties.
    static void People()
    {
        X("zefa", "ped03", 5, "Dona Zefa", "Barraca de comida", "ffb56b", "Festas do Largo", "Frita pastel há quarenta anos no mesmo tacho. O tacho já pediu aposentadoria."); X("valdemar", "ped06", 4, "Seu Valdemar", "Clube do Fusca", "6fc3df", "Festa do Fusca", "Sabe o número do chassi do primeiro Fusca. Não sabe onde deixou os óculos.");
        X("jurema", "ped08", 1, "Jurema", "Puxadora do bloco", "e86ad0", "Carnaval da Vila", "Ensaia o ano inteiro para dois dias. E reclama nos outros trezentos e sessenta e três."); X("juca", "ped04", 5, "Juca", "Marcador da quadrilha", "ff8a3a", "Festa Junina", "Grita \"olha a chuva\" desde 1994. Acertou uma vez.");
        X("zulmira", "ped10", 1, "Zulmira", "Correio elegante", "ff8fb8", "Festa Junina", "Lê todos os bilhetes antes de entregar. Controle de qualidade, segundo ela."); X("nicolau", "ped06", 0, "Papai Noel", "Papai Noel", "ff6a6a", "Natal da Vila", "Diz que se chama Nicolau e que mora longe. O Opala tem placa daqui."); X("clarice", "ped01", 2, "Clarice", "Embrulho solidário", "8fe0a8", "Natal da Vila", "Embrulha até bicicleta. A bicicleta continua parecendo bicicleta.");
        ShowTalk.People(X);
    }
    public static void Register() { Services.Add("jade", "Aumenta o som!", () => { if (FestDirector.Cur != null && FestDirector.Cur.music) { FestDirector.Cur.music.pitch = FestDirector.Cur.music.pitch > 1.02f ? 1 : 1.06f; Game.I.Say("A Jade piscou e girou um botão que não devia existir.", UI.Pink); } }, () => Fest.Open("carnaval")); }

    // ---------- one mission for every party; they can be done again next month ----------
    static readonly Vector3 Sitio = new Vector3(-226.4f, .8f, 200);
    public static Vector3 Trio { get { return Fest.Largo + new Vector3(4.2f, .05f, 3); } } public static Vector3 Barraca { get { return Fest.Largo + new Vector3(-5.2f, .05f, -3.4f); } }
    static void Party(string ev, string kind, string title, string giver, string where, string desc, int money, int love, int rep) { Missions.Offer("f_" + ev, kind, title, giver, where, "on_" + ev + ", !fd_" + ev, desc, money, love, rep); var q = Quests.Last; q.repeat = true; q.end = () => { Game.I.Earn(money, title); Game.I.rep = Mathf.Min(100, Game.I.rep + rep); Story.Love(giver, love); Story.Set("fd_" + ev); FestGames.Souvenir(ev); }; }
    public static void Missions_()
    {
        People(); var Q = Quests.Last; Func<Vector3> church = () => Folk.At("igreja.vaga");
        Party("fusca", "carro", "A Kombi do pastel", "padre", "na igreja, ao lado da festa", "A Dona Zefa tem massa, tem recheio e tem fila. Só não tem Kombi: a bateria morreu com o tacho dentro.", 380, 3, 3);
        Quests.TalkTo("padre", "padre_festa1"); ShopMissions.FixAndBring("kombi", "ffd23a", "battery", "A Kombi do pastel está na frente da oficina. A bateria morreu: compre uma nova e troque.", church, "Leve a Kombi do pastel até a frente da igreja.");
        Party("carnaval", "entrega", "Som para o trio", "jade", "no trio elétrico, no Largo da Igreja", "O trio elétrico tem Kombi, tem luz e tem bloco. As caixas de som ficaram na eletrônica do Seu Faísca.", 340, 3, 3);
        Quests.TalkTo("jade", "jade_festa1"); Missions.Do("", () => new Haul { Loan = Van("f_carnaval"), load = "Caixas de som", fragile = 2.4f, broken = "Uma caixa caiu e agora só toca o grave.", carText = "Pegue um carro seu, ou o furgão emprestado na frente da igreja." }.Add("a", "caixa de som grande", Haul.At_("eletronica.porta", 1.5f, .3f), "na porta da Eletrônica Faísca, no Centro", () => Trio, "no trio elétrico, no Largo da Igreja", Box).Add("a", "caixa de som média", Haul.At_("eletronica.porta", 1.5f, .3f), "na porta da Eletrônica Faísca", () => Trio + new Vector3(0, 0, 1), "no trio elétrico", Box).Add("a", "mala de cabos", Haul.At_("eletronica.porta", 1.5f, .3f), "na porta da Eletrônica Faísca", () => Trio + new Vector3(0, 0, 2), "no trio elétrico", Case)); Quests.Last.retry = 1; Quests.Last.clean = () => Minis.Return("f_carnaval");
        Party("junina", "entrega", "Milho para a pamonha", "lara", "na barraca, no Largo da Igreja", "A Lara vendeu pamonha para a rua inteira. Falta um detalhe: o milho, que ainda está no sítio.", 320, 3, 3);
        Quests.TalkTo("lara", "lara_festa1"); Missions.Do("", () => new Haul { Loan = Van("f_junina"), load = "Balaios de milho", fragile = 2.8f, broken = "Virou pipoca antes da hora.", carText = "Pegue um carro seu, ou o furgão emprestado na frente da igreja." }.Add("o", "balaio de milho", Haul.At_(Sitio), "no Sítio da Lara", () => Barraca, "na barraca da pamonha, no Largo da Igreja", Corn).Add("o", "balaio de milho", Haul.At_(Sitio), "no Sítio da Lara", () => Barraca + new Vector3(0, 0, .9f), "na barraca da pamonha", Corn).Add("o", "balaio de palha", Haul.At_(Sitio), "no Sítio da Lara", () => Barraca + new Vector3(0, 0, 1.8f), "na barraca da pamonha", Corn)); Quests.Last.retry = 1; Quests.Last.clean = () => Minis.Return("f_junina");
        Party("natal", "carro", "O trenó tem seis cilindros", "padre", "na igreja, ao lado da festa", "O Papai Noel da Vila anda de Opala. O Opala anda quando quer. E é Natal.", 460, 3, 4);
        Quests.TalkTo("padre", "padre_festa2"); ShopMissions.FixAndBring("opala", "b3202c", "plugs", "O Opala do Papai Noel está na frente da oficina, tremendo na lenta. Veja as velas e troque as ruins.", church, "Leve o Opala até a frente da igreja, antes que as crianças percebam.");
    }
    static Car Van(string id) { return Minis.Loan(id, Minis.Def("fiorino", "van"), Folk.At("igreja.vaga") + new Vector3(11, 0, 0), 90, "f4f4f0"); }
    static Material M(string h, float s = .3f) { return Buildings.M(h, s); }
    static void Box(Transform t) { Kit.Box(t, new Vector3(0, .24f, 0), new Vector3(.36f, .48f, .32f), M("1c1c22")); Kit.Cyl(t, new Vector3(0, .2f, -.165f), .13f, .02f, M("44444f", .5f), new Vector3(90, 0, 0)); Kit.Cyl(t, new Vector3(0, .4f, -.165f), .05f, .02f, M("55555f", .5f), new Vector3(90, 0, 0)); }
    static void Case(Transform t) { Kit.Box(t, new Vector3(0, .13f, 0), new Vector3(.5f, .26f, .3f), M("6a3f80")); Kit.Box(t, new Vector3(0, .28f, 0), new Vector3(.16f, .04f, .04f), M("2a2a30")); }
    static void Corn(Transform t) { Kit.Cone(t, new Vector3(0, .13f, 0), .17f, .24f, .26f, M("b98350", .1f), null, 16); for (int i = 0; i < 12; i++) { float a = i * 2.4f, r = i < 4 ? .06f : .15f; Kit.Cyl(t, new Vector3(Mathf.Cos(a) * r, .29f, Mathf.Sin(a) * r), .028f, .2f, M(i % 4 == 3 ? "8ab04a" : "ffc83a"), new Vector3(Mathf.Sin(a) * 25, 0, -Mathf.Cos(a) * 25), false, 8); } }

    // ---------- starting and ending ----------
    /// A festival begins: last month's marks are wiped.
    public static void Fresh(string id) { Story.Set("fd_" + id, 0); Story.ClearPrefix("fg_" + id); Story.Set("fgift", 0); }
    /// It is over: what is still open for it goes back to where it came from.
    public static void Over(string id) { string q = "f_" + id; if (Quests.IsActive(q)) { var d = Quests.Def(q); Quests.Drop(q); Game.I.Say("A festa acabou antes de \"" + d.title + "\". No mês que vem tem outra.", UI.Yellow); } }

    // ---------- letters of the correio elegante ----------
    public static readonly string[] Verses = { "\"Seu sorriso pega de primeira, até no frio.\"", "\"Se amizade fosse óleo, a nossa nunca baixava.\"", "\"Você é a peça que nenhuma loja tem.\"", "\"Contigo eu vou até de ré na subida.\"" };
    public static readonly string[] Replies = { "Li três vezes. Na terceira eu já estava sorrindo antes de abrir.", "Guardei dentro do manual do carro. É o lugar mais seguro que eu tenho.", "Fingi que não sabia quem mandou. A sua letra tem graxa, viu?", "Vou responder com bolo. Pode ser?" };
    public static readonly string[] Wishes = { "Um jogo de velas novinho", "Uma caixa de bombom para dividir", "Só um abraço e um café" };
}
