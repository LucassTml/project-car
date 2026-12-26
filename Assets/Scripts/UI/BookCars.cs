using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The manual's sheet of every vehicle, the album they are picked from, the fold-out of the engine in pieces, and small pictures for the lists.
public partial class BookPanel
{
    // id | class | what to watch | history. Numbers never live here: they come from PartDB, so they cannot go wrong.
    static readonly string[] CarText = {
        "gol|P|A correia dentada tem hora marcada: arrebentou, o pistão encontra a válvula. E motor a álcool não gosta de manhã fria.|O quadrado nasceu em 1980 e virou o carro do Brasil. O nosso eu comprei usado, briguei com ele a vida inteira e nunca pensei em vender.",
        "fusca|C|Não tem água para ferver, mas tem óleo para cozinhar. A correia que toca a ventoinha é a vida dele, e a bateria mora lá atrás, no calor.|Feito aqui de 1959 a 1986, e de novo nos anos 90 porque o presidente pediu. Aprendi mecânica em um: se você entende um Fusca, entende metade do mundo.",
        "opala|C|Seis cilindros pesam na frente: gasta amortecedor, pastilha e paciência. A corrente do comando faz barulho antes de pedir socorro.|Foi o primeiro carro da Chevrolet feito no Brasil, em 1968. Já foi carro de família, de polícia e de ladrão, às vezes no mesmo mês.",
        "chevette|P|A força vai para as rodas de trás e a traseira é leve. Com pneu gasto e chuva, ele mostra o caminho de casa de lado.|Chegou em 1973 e ficou vinte anos. Todo rapaz da Vila já teve um, e todo rapaz já deu uma rodada com ele na praça.",
        "uno|P|É injetado: se falhar, olhe sensor, bobina e bicos antes de culpar o motor. Correia dentada na data certa e ele dura para sempre.|O Mille inventou o carro popular. Quadrado, leve e teimoso: vi um carregar uma geladeira no teto e ainda ultrapassar.",
        "kombi|T|É um motor de Fusca empurrando mais de uma tonelada. Subida longa pede óleo em dia e marcha baixa.|Saiu de linha só em 2013, depois de mais de cinquenta anos quase igual. Já foi feira, escola, igreja e casa. Às vezes tudo na mesma Kombi.",
        "brasilia|C|Mesma receita do Fusca: óleo limpo e correia firme. O motor fica embaixo do porta-malas, então a mala esquenta.|A ideia era um Fusca com espaço para gente. Tua avó queria a amarela. Eu disse que chamava atenção demais, e era exatamente por isso.",
        "miata|E|Gira alto e gosta. Correia dentada e óleo fino em dia, sempre. Teto de pano na chuva é escolha sua.|A Mazda olhou para os conversíveis ingleses e fez um que não quebrava. Pouco motor, pouco peso e um sorriso enorme.",
        "m3|E|Seis em linha que gira muito: olho no óleo fino e na temperatura. As peças custam como joia, então cuide antes.|Veio de navio quando a importação abriu, nos anos 90. O dono anterior vendeu para pagar o seguro. Não ria, pode acontecer com você.",
        "supra|E|O motor aguenta quase tudo. O resto do carro é que precisa acompanhar: freio, pneu e embreagem primeiro.|O 2JZ virou lenda porque os japoneses fizeram um bloco forte demais. Meu primo jura que é o motor mais honesto que já existiu.",
        "voyage|P|É Gol por baixo, então vale tudo que vale para o Gol. Porta-malas cheio pede amortecedor bom atrás.|Um Gol com porta-malas, para quem casou. Foi até vendido nos Estados Unidos com o nome de Fox, e voltou cheio de história.",
        "parati|P|A traseira longa carrega peso e gasta amortecedor. Confira os pneus de trás antes da praia.|A Parati era a perua da juventude: prancha, violão e areia no tapete até hoje. A nossa turma cabia inteira, com o cachorro.",
        "saveiro|T|Vazia, a traseira pula; carregada, a frente fica leve. Pneu bom e freio de trás em dia.|O Gol que arrumou emprego. De semana leva cimento, de sábado leva som. O dono diz que as duas coisas são trabalho.",
        "corsa|P|Injetado e econômico. Se a lenta ficar esquisita, comece pelo sensor e pelas velas. Correia dentada no prazo.|Quando saiu em 94, teve fila, ágio e briga em concessionária. Redondo num país de carro quadrado, parecia coisa do futuro.",
        "palio|P|Mesmo motorzinho do Uno, com mais carro em cima. Pede giro na subida: não tenha vergonha de reduzir.|A Fiat fez o Palio para o mundo e ele começou por Minas. É tão comum que todo mundo já entrou no Palio errado no estacionamento.",
        "strada|T|Motor a álcool com carburador: acerte a mistura e a partida fria melhora. Caçamba cheia come pastilha.|Nasceu de um Palio que queria trabalhar. Hoje tem uma em toda obra, com um balde, uma escada e um cachorro que manda em tudo.",
        "monza|P|Motor grande a álcool: bebe bem e esquenta se a ventoinha ou a termostática falharem. Olhe a água.|Nos anos 80 foi o carro mais vendido do país, três anos seguidos. Quem chegava de Monza no baile não precisava saber dançar.",
        "escort|E|O comando é por corrente e o carburador é sensível. Lenta que sobe e desce: limpe e acerte antes de trocar peça.|XR3: três letras que faziam o bairro sair na janela. O teu tio colou o adesivo antes de ter o carro.",
        "santana|P|É grande com motor de Gol: cuide da embreagem e do sistema de arrefecimento, que trabalham mais.|Foi o Volkswagen de gente importante. Depois virou táxi e aprendeu a cidade inteira. Os dois serviços ele fez de cabeça erguida.",
        "delrey|C|Corrente no comando e carburador. O conforto pesa: amortecedor cansado aqui parece barco.|Um Corcel de gravata, com relógio digital no teto. A tua avó foi em um para o casamento da Glória e só falava do relógio.",
        "puma|C|Carroceria de fibra não enferruja, mas trinca. O motor é de Fusca: óleo, correia e boa.|Esportivo brasileiro de verdade, numa época em que importar era proibido. Leve como um pastel. Eu e o Tião fizemos um andar mais do que devia.",
        "civic|E|O motor vive em cima. Óleo fino em dia e correia dentada no prazo, porque ele passa a vida perto do vermelho.|Chegou importado e ensinou que motor pequeno também canta. O Rafa olha para ele como quem olha para vitrine de padaria.",
        "c20|T|Muito peso e seis cilindros: pastilha, pneu e gasolina vão embora depressa. Corrente do comando é forte, mas escute.|Na fazenda, quem tinha C-20 tinha amigos. Todo mundo precisava buscar alguma coisa no domingo.",
        "furgao|T|Baú cheio e motor a ar: confira o óleo toda semana. O peso é todo dos freios, e os freios são teus.|A Kombi sem janelas do padeiro, do jornaleiro e do carteiro. Aquele piano que ela levou ainda está na igreja.",
        "kombipk|T|Motor embaixo da caçamba, a ar. Não cubra as entradas de vento da lateral com a lona da feira.|Três tampas que abrem e uma caçamba alta, boa para montar banca. A banana amadureceu muitas vezes no caminho.",
        "fiorino|T|Motor a álcool de comando por correia. Anda carregada o dia inteiro: óleo, embreagem e pastilha antes de qualquer enfeite.|Pegaram a frente do Uno e puseram um quarto atrás. Entregou metade das coisas que você já comprou na vida.",
        "besta|T|Não é mais a original: o motor é de Kombi e fica atrás. Peça de motor é de Volkswagen, não de Kia.|O diesel fundiu, a retífica pediu um absurdo e o dono teve uma ideia. Eu falei que não ia dar certo. Deu. Não conte para ele.",
        "sprinter|T|É pesada demais para o motor que tem. Subida em primeira, óleo sempre no nível e fé nos freios.|A lotação da Vila. O motorista trocou o motor numa noite para não perder a linha da manhã. Metade do bairro já dormiu nela.",
        "cg|M|Corrente e coroa gastam e esticam. Um litro de óleo só: se baixar um pouco, já é muito.|A 125 que carrega o país desde os anos 70. Motor simples, conserto na calçada. Se todo motor fosse assim, eu tinha tirado férias.",
        "biz|M|Tem menos de um litro de óleo: olhe o nível sempre. O freio de trás trabalha mais do que devia.|Fizeram para quem tem pressa e sacola. A Dona Tereza queria uma, e eu escondi o folheto.",
        "xt|M|Terra entope filtro de ar e come corrente. Voltou da trilha, limpe os dois.|Alta, magra e sem medo de buraco. Fui com uma até Ubatuba pela serra e cheguei com metade da estrada na bota.",
        "cb|M|Dois cilindros: se um falhar, você sente no guidão. Confira os cabos e as duas velas juntas.|Nos anos 80 era a moto que parava o posto. Quem tinha uma ganhava apelido, e o apelido ficava.",
        "ninja|M|Quatro cilindros e giro de costureira nervosa. Pneu, corrente e freio são itens de sobrevivência. Óleo fino, sempre.|Moto de quem lê o manual de joelhos. Eu andei uma vez, até a esquina. Voltei empurrando de respeito.",
        "maverick|C|V8 esquenta no trânsito e bebe na estrada. Água, ventoinha e uma conversa franca com o frentista.|A Ford respondeu ao Opala com oito cilindros. Perdeu nas vendas e ganhou nas lembranças de todo mundo.",
        "charger|C|Comprido, pesado e forte: os freios sofrem primeiro. E são muitos litros de água, confira se estão todos lá.|O Dodjão foi feito em São Bernardo e fazia o chão tremer na frente do cinema. O dono sempre fingia que era sem querer.",
        "etype|C|Leva bastante óleo e bastante água. Deixe esquentar com calma antes de acelerar: motor inglês toma chá primeiro.|Lançado em 1961, com um capô que é metade do carro. Só vi dois de perto. Nos dois, tirei o boné.",
        "p911|C|Seis cilindros a ar, com muito óleo fazendo o serviço da água. E o motor fica atrás do eixo: não tire o pé no meio da curva.|O RS de 73 tem o rabinho de pato para segurar a traseira no chão. O bisavô dele era primo do Fusca, e a família se parece.",
        "r34|E|Dois turbos de fábrica: óleo fino novo e um minuto de lenta antes de desligar. Correia dentada, sem atraso.|Proibido em metade do mundo e desejado na outra metade. O japonês que me vendeu a miniatura chorou, imagina o de verdade.",
        "rx7|E|Aqui dentro bate um V8 de Corvette, não o rotativo. Peça de motor é de GM, e a traseira perdoa pouco.|A Mazda fez com motor rotativo, que gira em vez de subir e descer. Alguém cansou da conta e trocou. Os puristas ainda não me cumprimentam.",
        "gt3|E|Gira até nove mil: óleo fino, na quantidade exata, e aquecido antes. Seis cilindros com água, ao contrário do avô de 73.|Página colada depois. O Kenji trouxe um aqui só para eu ouvir a partida. Eu pedi para ele ligar de novo.",
        "m4|E|Muita força nas rodas de trás e muito peso: pneu e freio acabam primeiro. Quase tudo é eletrônico, comece pelos sensores.|Página colada depois. Tem mais computador que a lan house da Malu. Mas embaixo da tampa de plástico, ainda é um seis em linha."
    };
    static readonly string[] ClsKey = { "", "*", "P", "C", "E", "T", "M", "#" }, ClsName = { "Todos", "Meus", "Populares", "Clássicos", "Esportivos", "Trabalho", "Motos", "Motores" }; static Dictionary<string, string[]> carText;
    static string[] About(string id) { if (carText == null) { carText = new Dictionary<string, string[]>(); foreach (var l in CarText) { var q = l.Split('|'); carText[q[0]] = q; } } string[] r; return carText.TryGetValue(id, out r) ? r : new[] { id, "P", "", "" }; }
    static string ClassOf(CarDef c) { int i = System.Array.IndexOf(ClsKey, About(c.id)[1]); return i == 2 ? "Popular" : i == 3 ? "Clássico" : i == 4 ? "Esportivo" : i == 5 ? c.kind == Kind.Van ? "Trabalho, van" : "Trabalho" : "Moto"; }
    /// Same rules as Car.ModBlocked, for a car nobody has built yet. null = fits.
    public static string ModNo(CarDef d, ModDef m) { if (d.kind == Kind.Moto && !m.moto) return "não cabe em moto"; if (m.id == "blower" && PartDB.Engines[d.engine].arch != "V") return "só em V8"; if (m.id == "gaiola" && d.kind == Kind.Van) return "não vai em van"; return null; }
    static string Arch(EngineSpec e) { return e.arch == "B" ? "boxer, a ar" : e.arch == "F" ? e.water ? "boxer, a água" : "boxer, a ar" : e.arch == "V" ? "em V" : e.arch == "S" ? e.n == 1 ? "um só, a ar" : "em linha, moto" : "em linha"; }
    static string Num(float v) { return v.ToString("0.###", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")); }

    // ---------- small pictures ----------
    static readonly Dictionary<string, PartDef> thumbDef = new Dictionary<string, PartDef>(); static int thumbFrame, thumbN;
    static Texture Thumb(string fam)
    {
        if (fam == null) return null; if (fam[0] == '@') return Creative.Pic(PartDB.Car(fam.Substring(1))); if (fam[0] == '#') return BookStage.EnginePic(fam.Substring(1)); if (fam[0] == '*') return BookStage.EnginePic(eng); PartDef d; string k = fam + eng; if (!thumbDef.TryGetValue(k, out d)) thumbDef[k] = d = BookStage.DefOf(fam, eng); if (thumbFrame != Time.frameCount) { thumbFrame = Time.frameCount; thumbN = 0; } if (!thumbSeen.Contains(d.id)) { if (Event.current.type != EventType.Repaint || ++thumbN > 3) return null; thumbSeen.Add(d.id); } return PartIcon.Get(d);
    }
    static readonly HashSet<string> thumbSeen = new HashSet<string>();
    static void Follow(string q) { int i = pages.FindIndex(p => p.fam == q || p.title == q); if (i >= 0 && i != page) Turn(i, pages[i].tab); }

    // ---------- the sheet ----------
    class Row_ { public string k, v; } static List<Row_> rows; static string rowsId; static Car mineCar;
    static void MakeRows(CarDef d, EngineSpec e)
    {
        rowsId = d.id; rows = new List<Row_>(); mineCar = Car.All.FirstOrDefault(c => c && c.owned && c.def.Stock == d); System.Action<string, string> A = (k, v) => rows.Add(new Row_ { k = k, v = v }); var cs = PartDB.CarSlots(d); var w = cs.Where(s => s.fam == "wheel").ToList(); float up = 1 + (mineCar ? Car.Mods.Where(m => mineCar.Mod(m.id)).Sum(m => m.power) : 0);
        if (mineCar && mineCar.Swapped) { A("Motor trocado", "o seu tem " + Swap.Name(PartDB.Engines[mineCar.def.engine]) + ", " + Num(Mathf.Round(mineCar.CvNow)) + " cv"); up = 1; } A("Potência", Num(e.hp) + " cv" + (up > 1.001f ? ", o seu tem " + Mathf.Round(e.hp * up) + " cv" : "")); A("Torque", Num(e.torque) + " N·m" + (up > 1.001f ? ", o seu tem " + Mathf.Round(e.torque * up) + " N·m" : "")); A("Peso", Num(d.mass) + " kg"); A("Tração", d.drive == "FWD" ? "dianteira" : d.kind == Kind.Moto ? "traseira, por corrente" : d.rear ? "traseira, com motor atrás" : "traseira");
        A("Combustível", e.fuel + ", tanque de " + (d.kind == Kind.Moto ? 14 : d.kind == Kind.Van ? 52 : 45) + " L"); A("Óleo", e.oil + ", " + Num(e.oilCap) + " L"); A("Água", e.water ? Num(e.coolCap) + " L" : "não tem, esfria com vento"); A("Ordem de ignição", e.n == 1 ? "um cilindro só" : string.Join("-", e.firing)); A("Ponto e mistura", e.efi ? "a injeção cuida dos dois" : Num(e.ign) + "° de avanço, " + Num(e.mix) + " voltas"); A("Comando", e.cam == "belt" ? "por correia dentada" : e.cam == "gear" ? "por engrenagem" : "por corrente"); A("Aperto das rodas", string.Join(" e ", w.Select(s => Num(s.nm)).Distinct()) + " N·m, " + w[0].bolts + (w[0].bolts > 1 ? " parafusos" : " porca")); A("Tamanho", Num(d.len) + " m de comprimento, " + Num(d.wid) + " de largura"); A("Preço de tabela", Game.Brl(d.price));
    }
    void CarPage(CarDef d)
    {
        var e = PartDB.Engines[d.engine]; if (carId != d.id || eng != d.engine || rowsId != d.id) { carId = d.id; eng = d.engine; BookStage.Car_ = d; BookStage.Hood = BookStage.XRay = false; MakeRows(d, e); } var ab = About(d.id); Title(d.name, ClassOf(d) + ", " + d.year); if (mineCar) { UI.Chip(new Rect(L.x + 500, L.y + 146, 244, 36), UI.Pink, 14); UI.Icon(new Rect(L.x + 506, L.y + 146, 34, 36), "favorite", Color.white, 23); UI.T(new Rect(L.x + 540, L.y + 146, 200, 35), "você tem este carro", UI.Bold, 18, TextAnchor.MiddleLeft, Color.white); }
        Photo(new Rect(L.x + 66, L.y + 208, 668, 392), "car:" + d.id, d.blurb, .6f); float y = L.y + 664; bool mo = d.kind == Kind.Moto; if (!mo && UI.Button(new Rect(L.x + 66, y, 236, 46), BookStage.Hood ? "Fechar o capô" : d.rear ? "Abrir o motor" : "Abrir o capô", false, true, "directions_car", 18)) BookStage.Hood = !BookStage.Hood; if (UI.Button(new Rect(mo ? L.x + 66 : L.x + 312, y, 200, 46), BookStage.XRay ? "Ver inteiro" : "Raio-X", false, true, "visibility", 18)) BookStage.XRay = !BookStage.XRay; if (UI.Button(new Rect(mo ? L.x + 276 : L.x + 522, y, 212, 46), "Outro carro", false, true, "grid_view", 18)) OpenGrid(null, true);
        string h = ab[3]; UI.T(new Rect(L.x + 66, y + 58, 676, 150), h, UI.Paper, UI.Height(h, UI.Paper, 676) > 118 ? 20 : 22);
        float x = R.x + 56, yy = R.y + 48; UI.T(new Rect(x + 12, yy, 200, 36), "Motor", UI.Paper, 20, TextAnchor.MiddleLeft); if (UI.Button(new Rect(x + 214, yy - 3, 476, 40), e.title, false, true, "description", 17)) { Follow("#" + e.id); return; } yy += 41;
        for (int i = 0; i < rows.Count; i++) { if (i % 2 == 0) UI.Chip(new Rect(x, yy, 690, 31), new Color(.9f, .5f, .55f, .13f), 8); UI.T(new Rect(x + 12, yy, 210, 31), rows[i].k, UI.Paper, 19, TextAnchor.MiddleLeft); UI.T(new Rect(x + 220, yy, 466, 31), rows[i].v, UI.HandB, 22, TextAnchor.MiddleLeft); yy += 31; }
        yy += 8; UI.T(new Rect(x, yy, 500, 34), mo ? "Preparação que cabe nela" : "Preparação que cabe nele", UI.PaperH, 24, TextAnchor.MiddleLeft, Kit.Hex("b0304f")); yy += 36; for (int i = 0; i < Car.Mods.Length; i++) { var m = Car.Mods[i]; var r = new Rect(x + i % 3 * 232, yy + i / 3 * 31, 226, 28); var no = ModNo(d, m); bool on = mineCar && mineCar.Mod(m.id); UI.Chip(r, on ? UI.Pink : no == null ? Kit.Hex("bfe3c4") : new Color(.5f, .4f, .4f, .12f), 10); var c = on ? Color.white : no == null ? Kit.Hex("23553a") : new Color(.35f, .2f, .22f, .55f); UI.Icon(new Rect(r.x + 4, r.y, 26, r.height), no == null ? m.icon : "close", c, 18); UI.T(new Rect(r.x + 32, r.y, 194, r.height - 1), no == null ? m.name : mo ? m.name : m.name.Split(' ')[0] + ": " + no, UI.Bold, 15, TextAnchor.MiddleLeft, c); } yy += 5 * 31 + 22;
        Note(new Rect(x + 14, yy, 660, R.yMax - 86 - yy), ab[2], "Fique de olho", UI.Height(ab[2], UI.Hand, 610) > 62 ? 20 : 22);
    }

    // ---------- the album ----------
    static int cls, shelf; static readonly List<string> cards = new List<string>(); static int cardsKey = -1;
    static bool Mine(string id) { foreach (var c in Car.All) if (c && (c.owned || c.job != null) && c.def.id == id) return true; return false; }
    static void Fill(int k, List<string> l) { l.Clear(); if (ClsKey[k] == "#") { foreach (var e in PartDB.Engines.Keys) l.Add("#" + e); return; } foreach (var c in PartDB.Cars) if (k == 0 || (k == 1 ? Mine(c.id) : About(c.id)[1] == ClsKey[k])) l.Add("@" + c.id); }
    static int Chips(Rect r, int cur, int n) { float w = r.width / n; for (int i = 0; i < n; i++) { var q = new Rect(r.x + i * w, r.y, w - 5, r.height); float h = UI.Hover(q); UI.Chip(q, i == cur ? UI.Pink : Color.Lerp(Kit.Hex("ecdcc0"), Kit.Hex("ffd3e4"), h), 12); UI.T(q, ClsName[i], UI.Bold, 16, TextAnchor.MiddleCenter, i == cur ? Color.white : Kit.Hex("5a3a4a")); if (UI.Hit(q)) cur = i; } return cur; }
    void Album()
    {
        int k = Chips(new Rect(L.x + 48, L.y + 158, 712, 36), cls, ClsKey.Length); if (k != cls || cardsKey != k) { cls = cardsKey = k; shelf = 0; Fill(k, cards); } const int PerL = 12, Per = 27; if (cards.Count == 0) UI.T(new Rect(L.x + 58, L.y + 230, 660, 80), "Nenhum carro seu por enquanto. O Gol está esperando.", UI.Hand, 28);
        for (int i = 0; i < Per && shelf * Per + i < cards.Count; i++) { string id = cards[shelf * Per + i]; bool lf = i < PerL; int j = lf ? i : i - PerL; var r = new Rect((lf ? L.x + 46 : R.x + 42) + j % 3 * 240, (lf ? L.y + 210 : R.y + 46) + j / 3 * 162, 232, 154); if (Card(r, id, false)) { Follow(id); return; } }
        int n = (cards.Count + Per - 1) / Per; if (n > 1) { if (UI.Button(new Rect(R.xMax - 330, R.yMax - 74, 60, 46), "", false, shelf > 0, "chevron_left")) { shelf--; Sfx.Play("card"); } if (UI.Button(new Rect(R.xMax - 262, R.yMax - 74, 60, 46), "", false, shelf < n - 1, "chevron_right")) { shelf++; Sfx.Play("card"); } }
    }
    static bool Card(Rect r, string id, bool on, string note = null, float fade = 1)
    {
        float h = UI.Hover(r); UI.Chip(r, on ? Kit.Hex("ffd3e4") : Color.Lerp(Kit.Hex("f3e6cd"), Kit.Hex("fffaf0"), h), 10); var t = Thumb(id); var o = GUI.color; GUI.color = new Color(1, 1, 1, fade * o.a); var p = new Rect(r.x + 8, r.y + 4 - h * 3, r.width - 16, r.height - 56); if (t) UI.Img(p, t, null, ScaleMode.ScaleToFit); else UI.Icon(p, "hourglass_empty", new Color(.3f, .15f, .2f, .3f), 36); bool e = id[0] == '#'; string nm = e ? PartDB.Engines[id.Substring(1)].title : Short(PartDB.Car(id.Substring(1))); int c = nm.IndexOf('('); if (c > 0) nm = nm.Substring(0, c).Trim(); UI.T(new Rect(r.x + 4, r.yMax - 52, r.width - 8, 28), nm, UI.PaperH, UI.Width(nm, UI.PaperH) > (r.width - 8) * 2 ? 16 : 19, TextAnchor.MiddleCenter);
        UI.T(new Rect(r.x + 4, r.yMax - 27, r.width - 8, 24), note ?? (e ? Num(PartDB.Engines[id.Substring(1)].hp) + " cv" : PartDB.Car(id.Substring(1)).year), UI.PaperS, 15, TextAnchor.MiddleCenter); GUI.color = o; if (!e && Mine(id.Substring(1))) UI.Icon(new Rect(r.x + 6, r.y + 4, 26, 26), "favorite", UI.Pink, 21); return UI.Hit(r);
    }

    // ---------- the fold-out ----------
    static bool whole; static List<string> engIds;
    void Poster()
    {
        var e = PartDB.Engines[eng]; if (engIds == null) engIds = PartDB.Engines.Keys.ToList(); int i = engIds.IndexOf(eng); Title("O motor em pedaços", e.title); if (UI.Button(new Rect(R.x + 54, R.y + 86, 56, 50), "", false, true, "chevron_left")) Pick(engIds[(i + engIds.Count - 1) % engIds.Count]); if (UI.Button(new Rect(R.x + 116, R.y + 86, 56, 50), "", false, true, "chevron_right")) Pick(engIds[(i + 1) % engIds.Count]); if (UI.Button(new Rect(R.x + 184, R.y + 86, 236, 50), "Pelo carro", false, true, "grid_view", 19)) OpenGrid(null, false); if (UI.Button(new Rect(R.x + 432, R.y + 86, 136, 50), "Ficha", false, true, "description", 19)) { Follow("#" + eng); return; } if (UI.Button(new Rect(R.x + 580, R.y + 86, 166, 50), whole ? "Separar" : "Juntar", true, true, whole ? "unfold_more" : "unfold_less", 19)) whole = !whole;
        BookStage.Explode = whole ? 0 : 1; Photo(new Rect(L.x + 60, L.y + 206, 1480, 600), "engine:" + eng, "Clique em qualquer peça. A página dela conta o resto.", .15f); BookStage.Explode = -1;
    }
    static void Pick(string id) { eng = id; var c = PartDB.Cars.FirstOrDefault(x => x.engine == id); if (c != null) { carId = c.id; BookStage.Car_ = c; } Sfx.Play("card"); }
    static bool gridOpens; static void OpenGrid(string fam, bool opens) { grid = true; gridFam = fam; gridOpens = opens; gridT = Time.unscaledTime; Sfx.Play("card"); }

    // ---------- tests ----------
    public static int PageCount { get { if (pages == null) Make(); return pages.Count; } }
    /// Turn to a page by number and say what it is, for the picture test.
    public static string TestPage(int i) { page = i; tab = pages[i].tab; grid = false; return pages[i].fam ?? pages[i].title; }
    public static void TestIndex(int t, string q = "") { page = -1; tab = t; search = q; grid = false; }
    public static string TestText(string id) { var a = About(id); return a[2] == "" || a[3] == "" ? "no text" : null; }
}
public partial class BookStage
{
    static readonly Dictionary<string, Texture2D> engPic = new Dictionary<string, Texture2D>(); static int engFrame = -1;
    /// Small picture of a whole engine, one per frame.
    public static Texture2D EnginePic(string id)
    {
        Texture2D t; if (engPic.TryGetValue(id, out t) && t) return t; if (Event.current != null && Event.current.type != EventType.Repaint || engFrame == Time.frameCount) return null; engFrame = Time.frameCount; var g = Kit.Node(null, new Vector3(0, -330, 0), "engpic"); var a = g.AddComponent<RigAsm>(); a.enabled = false; a.Put(PartDB.Engines[id].slots); foreach (var s in a.slots) { var v = Kit.Node(s.anchor, Vector3.zero, "v"); PartShapes.Build(PartDB.Right(s.def), v.transform, s, 1); foreach (var tm in v.GetComponentsInChildren<TextMesh>()) tm.gameObject.SetActive(false); } Kit.SetLayer(g, 20); foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false; var b = B(g); t = PartIcon.Snap(b.center, Quaternion.Euler(16, 215, 0), b.extents.magnitude * 3.9f, 26, 384, 260); g.SetActive(false); Destroy(g); engPic[id] = t; return t;
    }
}
