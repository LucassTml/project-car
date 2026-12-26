using System;
using System.Collections.Generic;
using UnityEngine;

/// People and words of the car show: judges, owners with their cars, and what the judges say about a car. Conversations: festas.txt.
public static class ShowTalk
{
    public class Rival { public string id, car, col, mods = "", what; public float orig, prep, som, visual; public bool open; public float Of(string cat) { return cat == "orig" ? orig : cat == "prep" ? prep : cat == "som" ? som : cat == "visual" ? visual : (orig + prep + som + visual) / 4 + .8f; } }
    /// Basic marks at the first show; they grow with the player's wins.
    public static readonly Rival[] Rivals = {
        new Rival { id = "amaro", car = "opala", col = "3a2f4a", what = "Opala 100% original", orig = 7.4f, prep = 3.8f, som = 5.6f, visual = 5.8f }, new Rival { id = "lurdes", car = "fusca", col = "c9d8a0", what = "Fusca de única dona", orig = 7.8f, prep = 2.4f, som = 4.4f, visual = 5.6f },
        new Rival { id = "tonho", car = "gol", col = "f4c21e", mods = "turbo,intercooler,escape,freios", open = true, what = "Gol turbo de garagem", orig = 2.6f, prep = 7.2f, som = 6.6f, visual = 5.4f }, new Rival { id = "marta", car = "miata", col = "2f8a6a", mods = "suspensao,pneus", what = "Miata de estrada", orig = 5.8f, prep = 5.4f, som = 5, visual = 7 },
        new Rival { id = "dirceu", car = "maverick", col = "e05a1e", mods = "blower,escape,pneus", open = true, what = "Maverick V8 com blower", orig = 3.4f, prep = 7.6f, som = 7.8f, visual = 6.6f }, new Rival { id = "cleo", car = "kombi", col = "f0a0c0", mods = "suspensao", what = "Kombi de sorvete", orig = 5.2f, prep = 3, som = 3.6f, visual = 7.6f },
        new Rival { id = "ivan", car = "cb", col = "a02030", mods = "escape", what = "CB 750 de quatro bocas", orig = 6.4f, prep = 5.6f, som = 7.2f, visual = 6 }, new Rival { id = "sol", car = "civic", col = "8a5ae0", mods = "escape,suspensao,aerofolio,bancos", what = "Civic de encontro", orig = 3, prep = 6.4f, som = 6.8f, visual = 7.4f },
        new Rival { id = "horacio", car = "etype", col = "1f5a3a", what = "Jaguar guardado a sete chaves", orig = 8, prep = 5, som = 6.2f, visual = 7.2f }, new Rival { id = "pri", car = "saveiro", col = "e8447c", mods = "suspensao,escape,weber", open = true, what = "Saveiro rebaixada com som", orig = 3.4f, prep = 6, som = 7.4f, visual = 7 } };
    public static readonly string[] Judges = { "ataide", "odete", "bibi" };
    public static void People(Action<string, string, int, string, string, string, string, string> X)
    {
        const string W = "Exposição, aos sábados"; X("cida", "ped10", 3, "Dona Cida", "Inscrições", "ffb52e", W, "Tem uma prancheta, três canetas e nenhuma paciência com motor pingando."); X("ataide", "ped12", 6, "Seu Ataíde", "Jurado de originalidade", "d9b48a", W, "Reconhece parafuso trocado pelo cheiro."); X("odete", "ped03", 2, "Odete", "Jurada de mecânica", "8fc7e8", W, "Trinta anos de retífica. Julga motor de olhos fechados e ouvido aberto."); X("bibi", "ped08", 3, "Bibi", "Jurada de estilo", "ff8fd0", W, "Fotografa roda antes de dizer bom dia.");
        X("amaro", "ped04", 6, "Amaro", "Opala original", "b9a0d8", W, "Trocou a tampa do cinzeiro em 1998 e ainda se arrepende."); X("lurdes", "ped03", 1, "Dona Lurdes", "Fusca de única dona", "c9d8a0", W, "Comprou zero em 1975. O plástico do banco também é de 1975."); X("tonho", "ped07", 5, "Tonho", "Gol turbo", "f4c21e", W, "Montou o turbo na garagem da mãe. A mãe segurou a lanterna."); X("marta", "ped05", 4, "Marta", "Miata", "7fd8b0", W, "Só anda sem capota. Inclusive na chuva, inclusive em agosto.");
        X("dirceu", "ped06", 5, "Dirceu", "Maverick V8", "ff9a5a", W, "Fala baixo, porque o carro já grita."); X("cleo", "ped01", 1, "Cléo", "Kombi de sorvete", "ffb0d0", W, "O freezer gasta mais que o motor. O motor já reclamou."); X("ivan", "ped02", 6, "Ivan", "CB 750", "d86a7a", W, "Quatro escapes, quatro cilindros, nenhuma dúvida."); X("sol", "ped11", 1, "Sol", "Civic", "b89aff", W, "Tem planilha de cada parafuso. E aba para os parafusos que sobraram.");
        X("horacio", "ped09", 4, "Horácio", "Jaguar E-Type", "8fc0a0", W, "Veio de luva. Trouxe outra luva para guardar a luva."); X("pri", "ped10", 5, "Pri", "Saveiro de som", "ff7fb0", W, "Mede distância em quarteirões que ouvem o grave.");
    }
    public class Cat { public string id, name, icon, look; public float fee; }
    public static readonly Cat[] Cats = {
        new Cat { id = "orig", name = "Originalidade", icon = "verified", fee = 60, look = "Peças certas e inteiras, cor de fábrica, nada de kit. Carro limpo e sem ferrugem." }, new Cat { id = "prep", name = "Preparação", icon = "bolt", fee = 60, look = "Quanto o motor rende de verdade para o peso do carro, e a qualidade do serviço." },
        new Cat { id = "som", name = "Ronco", icon = "graphic_eq", fee = 60, look = "Escape, admissão e motor redondo. Deixe ligado: os jurados pedem uma acelerada." }, new Cat { id = "visual", name = "Visual", icon = "palette", fee = 60, look = "Pintura, rodas, enfeites e brilho. Sujeira tira muito ponto." }, new Cat { id = "geral", name = "Melhor da Praça", icon = "emoji_events", fee = 120, look = "O carro inteiro: estado, estilo, som e história. Prêmio em dobro." } };
    public static Cat CatOf(string id) { foreach (var c in Cats) if (c.id == id) return c; return Cats[0]; }

    // ---------- what the judges say; {p} = the part in question ----------
    static readonly Dictionary<string, string> say = new Dictionary<string, string> {
        { "falta", "Falta uma peça aqui, minha filha: {p}. Sem isso eu só posso julgar a coragem." }, { "peca", "Achei peça cansada: {p}. Troque isso e volte." }, { "solta", "Encostei e balançou: {p}. Torque também é capricho." }, { "ajuste", "Motor fora de regulagem. Ponto, mistura ou correia: ache qual." }, { "paralela", "Peça que não é a de fábrica: {p}. Para originalidade, isso pesa." }, { "kit", "Bonito o kit, mas original ele não é. Aqui eu queria ver o carro que saiu da fábrica." }, { "cor", "Essa cor não está no catálogo do ano. Linda. Mas não está." },
        { "sujo", "Tem uma camada de estrada em cima da pintura. O lava-rápido abre cedo, viu?" }, { "ferrugem", "Vi ferrugem na lata. Uma funilaria antes da próxima, e a nota muda." }, { "fraco", "Motor honesto, mas quieto. Admissão, escape ou um turbo mudariam essa conversa." }, { "escapef", "Escape de rua, som de rua. Um esportivo já dava outra voz." }, { "escaper", "Escape cansado: ouvi um chiado que não é música." }, { "mudo", "Eu queria ouvir ligado! Deixe o motor funcionando quando a gente chegar." }, { "falha", "Está falhando na lenta. Vela, cabo ou carburador, procure." },
        { "simples", "Falta personalidade! Roda, faixa, um neon... me surpreende!" }, { "chassis", "Pneu, freio e amortecedor também contam. Dê uma olhada aqui: {p}." } };
    static readonly Dictionary<string, string> praise = new Dictionary<string, string> {
        { "cond", "Mecânica de relojoeiro. Dá para comer em cima da tampa de válvulas." }, { "orig", "Parafuso de fábrica, lacre de fábrica. Chorei um pouquinho aqui." }, { "forca", "Isso anda! Dá para ver na embreagem e na sua cara." }, { "som", "Que ronco! O pombo da praça mudou de endereço." }, { "brilho", "Eu me vi na porta. E estava ótima." }, { "estilo", "Tirei dezessete fotos. Dezoito agora." }, { "limpo", "Limpo até onde ninguém olha. Eu olhei." }, { "geral", "Carro inteiro, sem segredo e sem vergonha. Parabéns." } };
    public static string Hint(string key, string part) { string s; if (!say.TryGetValue(key, out s)) return ""; string p = string.IsNullOrEmpty(part) ? "a peça" : part.ToLower(); return s.Replace("{p}", p).Replace("{P}", char.ToUpper(p[0]) + p.Substring(1)); }
    public static string Praise(string key) { string s; return praise.TryGetValue(key, out s) ? s : praise["geral"]; }
    /// Said about the other cars while the round goes by.
    static readonly string[] others = { "Ano passado estava pior. Melhorou bem.", "Bonito trabalho. Discreto não é, mas bonito é.", "Hum. Já vi esse retrovisor em outro carro.", "Gostei. Anota aí: gostei.", "Pinga uma gotinha. Uma só. Eu vi.", "Esse aqui dorme em garagem, dá para notar.", "O dono fala mais que o motor. Mas o motor fala bem." };
    public static string Other(int i) { return others[Mathf.Abs(i) % others.Length]; }
}
