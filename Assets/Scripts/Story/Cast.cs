using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class CastInfo { public string id, name, job, bio, where, love = "", like = ""; public Color color; public bool voiced; }

/// Everybody in the neighbourhood: names, colours, tastes.
public static class Cast
{
    public static readonly Dictionary<string, CastInfo> All = new Dictionary<string, CastInfo>(); public static readonly List<string> Order = new List<string>();
    static void P(string id, string name, string job, string col, string where, string love, string like, string bio) { All[id] = new CastInfo { id = id, name = name, job = job, color = Kit.Hex(col), where = where, love = love, like = like, bio = bio, voiced = true }; Order.Add(id); }
    static Cast()
    {
        P("hana", "Hana", "Mecânica (em treinamento)", "ff9fc8", "", "", "", "Você. 22 anos, graxa até o cotovelo e uma oficina inteira para aprender.");
        P("akemi", "Akemi", "AutoPeças Akemi", "9fd0ff", "Balcão da AutoPeças, vizinha da oficina", "cafe", "livro manga", "Era engenheira de motores numa montadora. Largou tudo e abriu uma loja de peças. Fala pouco, acerta muito.");
        P("tereza", "Dona Tereza", "Vizinha, dona do Fusca azul", "c9b6ff", "Calçada da oficina", "flores", "bombom bolo", "Professora aposentada. Tem um Fusca desde 1975 e uma opinião sobre tudo.");
        P("aya", "Aya", "Piloto da Liga da Vila", "f2f4ff", "Autódromo", "velaouro", "chaveiro cafe", "Corre de Supra branco e fala como quem está sempre na última volta.");
        P("kenji", "Kenji", "Dono da Yamada Performance", "ffb56b", "Na M3, por aí", "disco", "cafe relogio", "Terno caro, M3 brilhando, proposta na mão. Quer o terreno da oficina.");
        P("malu", "Malu", "Dona do Fliperama Akihabara do Bairro", "8dffd0", "Fliperama", "fita", "manga adesivo", "Sabe o recorde de cada máquina e o nome de quem bateu.");
        P("rafa", "Rafa", "Borracharia da Rafa", "7fe39a", "Borracharia / rua", "chaveiro", "bombom adesivo", "Troca um pneu em quatro minutos e queima ele em dois.");
        P("yuki", "Yuki", "Padeira da Padaria Estrela", "ffe3a3", "Padaria Estrela", "livro", "flores pelucia", "Acorda às quatro para fazer pão e pede desculpa até para a massa.");
        P("sakura", "Sakura", "Dona do Cassino", "ff8fa8", "Cassino da Sakura", "cha", "flores disco", "Elegante, sempre uma jogada na frente. Conheceu seu avô melhor do que conta.");
        P("mika", "Mika", "Recepcionista do cassino", "ffd23f", "Bar do cassino", "adesivo", "bombom pelucia", "Unha de três centímetros, energia de trezentos volts.");
        P("luna", "Luna", "Crupiê e poeta", "a99bff", "Mesa de blackjack", "livro", "cha flores", "De dia dorme, de noite distribui cartas e versos.");
        P("yumi", "Yumi", "Frentista do posto", "ffc78f", "Posto de gasolina", "travesseiro", "bombom manga", "Gêmea da Yuki. Faz conta de cabeça mais rápido que a bomba, mas prefere não fazer.");
        P("bia", "Bia", "Craque do campinho", "a8f06a", "Campinho / rua", "chuteira", "pelucia adesivo", "Fala de futebol o tempo todo e quase sempre está falando da vida.");
        P("nina", "Nina", "Streamer", "ff9bf0", "Na rua, filmando", "adesivo", "pelucia manga", "Filma tudo. Tem doze mil seguidores e ainda fica nervosa ao vivo.");
        P("duda", "Duda", "Motogirl das entregas", "ffe066", "De moto, na sua porta", "cafe", "chaveiro bombom", "Conhece cada buraco da cidade pelo nome.");
        P("tiao", "Seu Tião", "Ferro-velho", "d9a066", "Ferro-velho, avenida de trás", "cha", "cafe bolo", "Não joga nada fora. Nem memória.");
        P("cris", "Cris", "Agente de trânsito", "8fb8ff", "Esquina da rua principal", "disco", "cafe chaveiro", "Multa com pena no coração, principalmente se o carro for antigo.");
        P("lara", "Lara", "Feirante da Kombi", "ffa07a", "Feira / Kombi", "bolo", "flores cafe", "Acorda antes do sol e vende manga cantando.");
        P("iris", "Íris", "Estudante de mecânica", "b08ad0", "Pela oficina, com caderno", "manga", "livro cha", "Toda de preto em pleno verão. Pergunta o porquê do porquê.");
        P("jo", "Jô", "Chefe de box", "ff8a5c", "Boxes do autódromo", "velaouro", "chaveiro cafe", "Cronômetro no pescoço, apelido para todo mundo.");
        P("carol", "Carol", "Veterinária", "9be8c8", "Clínica / praça", "pelucia", "livro flores", "Cuida do Caramelo e finge que não tem favorito.");
        // new in v4
        P("helena", "Helena", "Colecionadora de clássicos", "e8b48a", "Garagem de clássicos", "relogio", "flores disco", "Trinta anos, nove carros e nenhum da década dela. Usa luva para dirigir e para dar bronca.");
        P("rin", "Rin", "Piloto de drift", "ff6a78", "Estacionamento do Encontro", "chaveiro", "cafe adesivo", "Anda de lado melhor do que muita gente anda para a frente. Fala pouco. O pneu fala por ela.");
        P("mel", "Mel", "Preparadora de turbo", "ffb04a", "Galpão do turbo", "velaouro", "bombom adesivo", "Mede felicidade em quilos de pressão. Dorme cinco horas e acorda espirrando.");
        P("valentina", "Valentina", "Vendedora de carros de luxo", "9fc4ff", "Salão Valentina Motors", "relogio", "cafe flores", "Vende conversível até em dia de granizo. Nunca mentiu: só escolhe bem a ordem das verdades.");
        P("kaori", "Kaori", "Tricampeã do autódromo", "a8c8ff", "Autódromo", "cha", "velaouro livro", "Decora cada curva antes do café. Quer uma rival à altura e já decidiu que vai ser você.");
        P("jade", "Jade", "DJ e montadora de som", "5af0d8", "Encontro / paredão", "disco", "fita adesivo", "O porta-malas dela tem mais watts que a rua inteira. Pede desculpa aos vizinhos com bolo.");
        P("zoe", "Zoe", "Diagnóstico móvel, a Doutora do Motor", "c9a0ff", "Onde o carro parou", "livro", "cafe fita", "Ausculta motor com estetoscópio e receita vela nova. O jaleco já foi branco uma vez.");
        P("clara", "Clara", "Surfista e mecânica de praia", "7ae0ee", "Praia do Sossego", "manga", "chaveiro bolo", "Troca óleo olhando o mar. Se a onda estiver boa, o orçamento sai amanhã.");
        Far(); P("vo", "Vovô Tanaka", "Seu avô", "ffcf9f", "Em algum lugar do litoral", "", "", "Deixou a oficina, um Gol desmontado e um bilhete. Foi ver o mar.");
    }
    /// People of the new places. They are not in Order, so the notebook does not count them among the neighbours until you meet them.
    static void X(string id, string model, string name, string job, string col, string where, string bio) { All[id] = new CastInfo { id = id, name = name, job = job, color = Kit.Hex(col), where = where, bio = bio, love = "cafe", like = "bombom flores bolo" }; Models[id] = model; }
    public static readonly Dictionary<string, string> Models = new Dictionary<string, string>();
    static void Far()
    {
        X("neide", "ped03", "Dona Neide", "Mãe da Lara", "ffc9a0", "Sítio da Lara", "Conversa com galinha e com motor. A galinha responde mais."); X("marina", "ped05", "Marina", "Quiosque da praia", "9be8c8", "Praia do Sossego", "Frita peixe, conserta coração e sabe quem estacionou em cima da calçada."); X("batista", "ped06", "Seu Batista", "Pescador", "a9c6d9", "Ponta do píer", "Pesca desde antes de existir o píer. O peixe da história dele cresce todo ano."); X("renata", "ped01", "Renata", "Gerente do Banco da Vila", "ffd84d", "Banco, no Centro", "Fala em juros como quem fala do tempo. No fundo, torce por você.");
        X("marcelo", "ped12", "Marcelão", "Leiloeiro", "ffb56b", "Pátio de Leilões", "Fala trezentas palavras por minuto. Vendeu até a própria moto sem querer."); X("paula", "ped10", "Paula", "Chefe do depósito", "ff9f6b", "Depósito Entrega Já", "Organiza trezentas caixas de cabeça e perde a caneta que está na orelha."); X("vick", "ped02", "Lucas", "Organiza o Encontro", "c9a0ff", "Estacionamento do Encontro", "Som, neon e regra clara: quem canta pneu lava a rua."); X("taina", "ped08", "Tainá", "Guarda do mirante", "8fd48a", "Mirante da Capivara", "Vende milho, conta tucano e multa quem joga lixo na serra."); X("caio", "ped09", "Caio", "Turbo & Cia", "ff7fb5", "Rua do Comércio", "Para ele, tudo na vida é falta de pressão."); X("felipe", "ped07", "Felipe", "Karaokê Desafinados", "ffd23f", "Karaokê, no Centro", "Dá nota de zero a cem e chora em toda balada."); X("jorge", "ped04", "Jorge", "Frentista do Maré Alta", "7fd6ff", "Posto Maré Alta", "Filosofa enquanto a bomba conta os litros."); Meet(); X("farmacia", "ped11", "Vick", "Farmacêutica", "9be8c8", "Farmácia Vida Longa", "Entende letra de médico. Só ela.");
    }
    /// Shopkeepers and the owners at the car meet (new in v5).
    static void Meet()
    {
        X("ivete", "ivete", "Nonna Ivete", "Dona da cantina", "ff8a6a", "Cantina, no Centro", "Mede farinha no olho e gente no prato. Ninguém sai com fome. Ninguém sai, na verdade."); X("rogerio", "ped12", "Rogério", "Vendedor de móveis", "d9a066", "Móveis Bom Gosto, no Centro", "Testa cada sofá pessoalmente. Por horas."); X("flora", "ped05", "Flora", "Florista", "ff9cc4", "Floricultura Bem-me-quer, no Centro", "Conversa com as samambaias e pede desculpa às rosas na hora de cortar."); X("faisca", "ped06", "Seu Faísca", "Técnico de eletrônica", "ffd23a", "Eletrônica Faísca, no Centro", "Já levou tanto choque que acerta a hora sem relógio."); X("brigite", "brigite", "Brigite", "Treinadora", "ffd23a", "Academia Ferro Velho, no Centro", "Levanta um motor AP com as pernas e o astral com um grito."); X("ligia", "ligia", "Lígia", "Livreira", "c9a0ff", "Livraria & Sebo Traça, no Centro", "Sabe o fim de todos os livros e conta só o de quem fala alto."); X("ze", "ped04", "Seu Zé", "Dono do bar", "7fe39a", "Bar do Zé, na vila", "Serve caldo, conselho e fiado. O fiado acabou em 1998."); X("padre", "padre", "Padre Anselmo", "Pároco", "bfe0ee", "Igreja da praça, na vila", "Benze carro, criança e carburador. Já foi mecânico de kart."); X("nelson", "ped02", "Nelson", "Jornaleiro", "9fd0ff", "Banca de jornal, na vila", "Lê todas as notícias antes de vender. Dá a opinião junto, de graça.");
        X("dani", "dani", "Dani", "Supra turbo", "ff7fb5", "Encontro, das 19h às 4h", "Engenheira de dia, piloto de semáforo nunca. O Supra branco é o terceiro turbo dela. Os dois primeiros ensinaram."); X("bel", "ped05", "Bel", "Miata de curva", "ff9bf0", "Encontro, das 19h às 4h", "Acha reta uma perda de tempo. Troca pneu como quem troca de sapato."); X("theo", "ped09", "Theo", "Civic aspirado", "ffd84d", "Encontro, das 19h às 4h", "Músico. Afina escape de ouvido e não quer saber de turbo."); X("otavio", "otavio", "Otávio", "Maverick com blower", "b9bdc0", "Encontro, das 19h às 4h", "Fala baixo porque o carro fala alto. Conhece todos os frentistas pelo nome."); X("guga", "guga", "Guga", "Chevette ressuscitado", "a99bff", "Encontro, das 19h às 4h", "Já fez tudo errado, na ordem errada. Hoje dá aula do que não fazer."); X("nanda", "nanda", "Nanda", "Gol de arrancada e curva", "7fd6ff", "Encontro, das 19h às 4h", "Pesa até o parafuso. Vendeu o banco de trás e não contou para a família."); X("kiko", "ped02", "Kiko", "Ninja verde", "7fe39a", "Encontro; de dia, no trailer", "Vive a dez mil giros. Só para para trocar o óleo, e troca muito.");
        foreach (var d in "ivete:3 rogerio:1 flora:2 faisca:4 brigite:5 ligia:1 ze:2 padre:6 nelson:4 dani:4 bel:1 theo:5 otavio:6 guga:1 nanda:3 kiko:2".Split(' ')) { var q = d.Split(':'); Dye[q[0]] = int.Parse(q[1]); }
    }
    /// Clothes dye of people who share a model (index into Folk.Dyes).
    public static readonly Dictionary<string, int> Dye = new Dictionary<string, int>();
    static readonly CastInfo unknown = new CastInfo { id = "?", name = "Alguém", job = "", bio = "", where = "", color = Kit.Hex("e0d6ea") };
    public static CastInfo Get(string id) { CastInfo c; if (All.TryGetValue(id ?? "", out c)) return c; string n; if (id != null && Girl.Names.TryGetValue(id, out n)) return new CastInfo { id = id, name = n, job = "", bio = "", where = "", color = unknown.color }; return unknown; }
    public static string Name(string id) { return Get(id).name; }
    /// Our emotion names to the models' expression names.
    public static string Expr(string emo) { switch (emo) { case "happy": case "laugh": case "love": case "shy": return "Joy"; case "fun": case "think": case "n": return "Fun"; case "sad": return "Sorrow"; case "angry": return "Angry"; case "surprised": return "Surprised"; } return "Fun"; }
    /// Little sticker version for chats, mail and menus. Moods: happy sad angry surprised love sleepy think thumbs. Falls back to the portrait.
    static Func<string, string, Texture> chib; static bool chibLooked; public static Texture Chibi(string id, string mood)
    {
        if (!chibLooked) { chibLooked = true; var m = typeof(Girl).GetMethod("Chibi", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(string) }, null); if (m != null) chib = (a, b) => (Texture)m.Invoke(null, new object[] { a, b }); }
        Texture t = chib != null ? chib(Models.ContainsKey(id) ? Models[id] : id, mood) : null; return t ? t : Face(id, mood == "love" || mood == "thumbs" ? "happy" : mood);
    }
    public static void Forget() { faces.Clear(); }
    /// Head of the chibi, for lists.
    public static Texture ChibiFace(string id, string mood) { var t = Girl.ChibiFace(Models.ContainsKey(id) ? Models[id] : id, mood); return t ? t : Face(id); }
    static bool looked; static Func<string, string, Texture> bust; static readonly Dictionary<string, Texture> faces = new Dictionary<string, Texture>();
    /// Best picture we have: Girl.Bust(id, emotion) when the girls module provides it, else the portrait.
    public static Texture Face(string id, string emo = "fun")
    {
        if (!looked) { looked = true; foreach (var m in typeof(Girl).GetMethods(BindingFlags.Public | BindingFlags.Static)) if (m.Name == "Bust") { var ps = m.GetParameters(); if (ps.Length == 2 && ps[0].ParameterType == typeof(string) && ps[1].ParameterType == typeof(string)) { var mm = m; bust = (a, b) => (Texture)mm.Invoke(null, new object[] { a, b }); } } }
        string k = id + "/" + Expr(emo); Texture t; if (faces.TryGetValue(k, out t) && t) return t; if (Event.current != null && Event.current.type != EventType.Repaint) return null;
        if (bust != null) t = bust(Models.ContainsKey(id) ? Models[id] : id, Expr(emo)); if (!t) t = Girl.Portrait(Npc.ModelOf(id)); faces[k] = t; return t;
    }
}

/// Things you can give to people.
public class Gift { public string id, name, note; public int price; }
public static class Gifts
{
    public static readonly Gift[] All = {
        new Gift { id = "bombom", name = "Caixa de bombom", note = "A caixa amarela. Todo mundo briga pelo mesmo.", price = 14 }, new Gift { id = "flores", name = "Buquê de girassol", note = "Virado para quem recebe.", price = 28 }, new Gift { id = "cafe", name = "Café especial da serra", note = "Torra média, notas de chocolate e segunda-feira.", price = 34 },
        new Gift { id = "manga", name = "Mangá usado", note = "Volume 7. Ninguém nunca acha o volume 1.", price = 18 }, new Gift { id = "livro", name = "Livro de poesia", note = "Com dedicatória de um desconhecido.", price = 25 }, new Gift { id = "disco", name = "Vinil de bossa", note = "Chia um pouco. Faz parte.", price = 45 },
        new Gift { id = "adesivo", name = "Cartela de adesivos", note = "Brilham. Muito.", price = 9 }, new Gift { id = "chaveiro", name = "Chaveiro de pistão", note = "Um pistão de verdade, de brinquedo.", price = 16 }, new Gift { id = "velaouro", name = "Vela de ignição dourada", note = "Não funciona. É linda.", price = 60 },
        new Gift { id = "cha", name = "Chá verde do Japão", note = "Da lata que o vovô comprava.", price = 38 }, new Gift { id = "bolo", name = "Bolo de rolo", note = "Trezentas camadas de goiabada, no mínimo.", price = 30 }, new Gift { id = "pelucia", name = "Pelúcia de capivara", note = "Em paz com o mundo.", price = 32 },
        new Gift { id = "fita", name = "Cartucho 16-bit", note = "Precisa assoprar.", price = 48 }, new Gift { id = "travesseiro", name = "Travesseiro de pescoço", note = "Formato de sonho.", price = 26 }, new Gift { id = "chuteira", name = "Cadarço de chuteira cromado", note = "Dá sorte em pênalti.", price = 15 }, new Gift { id = "relogio", name = "Relógio de painel antigo", note = "Parado às 4h20 desde 1978.", price = 52 } };
    public static Gift Get(string id) { return Array.Find(All, g => g.id == id); }
}
