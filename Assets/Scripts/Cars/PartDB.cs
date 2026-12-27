using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What a kind of part is, for the manual. Text is descriptive on purpose: the player has to understand it.
public class Family
{
    public string id, title, pt, cat, what, how, where, fail; public int price; public float mass; public bool race;
}
/// A concrete thing you can buy.
public class PartDef
{
    public string id, fam, cls, tag, name, note; public bool rare; /* see Shop/Rare.cs: never in a shop */ public int price; public float quality = 1, mass = 1; public int n = 4;
    public Family F { get { return PartDB.Fam[fam]; } }
}
public class SlotDef
{
    public string id, fam, cls, want; public Vector3 pos, euler; public string[] needs = new string[0], cover = new string[0]; public float nm; public int bolts; public int idx;
}
public class EngineSpec
{
    public string id, title, arch, cam, oil, fuel; public int n; public bool efi, water; public float disp, hp, torque, redline, oilCap, coolCap, ign, mix, pf; public int[] firing; public List<SlotDef> slots;
    public float Len { get { return arch == "B" ? .36f : arch == "V" ? .5f : arch == "F" ? .42f : n * .1f + .08f; } }
}
public enum Kind { Car, Van, Moto }
public class CarDef
{ public Kind kind = Kind.Car;
    public bool Moto { get { return kind == Kind.Moto; } } public string id, name, year, engine, drive, body, blurb; public int price; public float len, wid, hgt, wb, mass, gr, wr = .29f, ax, top, flake = .25f, rake = 26, wing, eyeY; /* wing: 1 = the model already has a big rear wing */ public Color color, color2 = new Color(.93f, .91f, .85f); public bool rear, trans;
    public float[] prof; // see CarBody
    /// Set on the copy that a car gets when another engine is fitted: the car as it left the factory (see Cars/Swap.cs).
    public CarDef stock; public CarDef Stock { get { return stock ?? this; } } public CarDef Copy() { return (CarDef)MemberwiseClone(); }
    /// Own gear ratios (up to 6 gears), null = Car.Ratios.
    public float[] ratios; public float[] Ratios { get { return ratios ?? Car.Ratios; } }
}

public static partial class PartDB
{
    public static readonly Dictionary<string, Family> Fam = new Dictionary<string, Family>();
    public static readonly Dictionary<string, PartDef> Parts = new Dictionary<string, PartDef>();
    public static readonly Dictionary<string, EngineSpec> Engines = new Dictionary<string, EngineSpec>();
    public static readonly List<CarDef> Cars = new List<CarDef>();
    static bool ready;

    static void F(string id, string title, string pt, string cat, int price, float mass, string what, string how, string where, string fail, bool race = false)
    { Fam[id] = new Family { id = id, title = title, pt = pt, cat = cat, price = price, mass = mass, what = what, how = how, where = where, fail = fail, race = race }; }

    public static void Init()
    {
        if (ready) return; ready = true;
        // ---- parte de baixo
        F("block", "Bloco do motor", "O alicerce", "Parte de baixo", 1400, 28, "A peça fundida onde tudo é parafusado. Os furos são os cilindros; galerias por dentro levam óleo e, nos motores a água, o líquido de arrefecimento.", "A combustão empurra o pistão para baixo no cilindro. O bloco segura essa força e leva o calor embora.", "No cavalete enquanto você monta. No carro, fica preso nos coxins.", "Uma biela saindo pela lateral (\"biela na janela\") acaba com ele. Bloco novo dói no bolso.");
        F("mainbearing", "Bronzinas de mancal", "Casquilhos do virabrequim", "Parte de baixo", 140, .5f, "Meias-luas de metal macio que forram os berços onde o virabrequim gira.", "O virabrequim nunca encosta nelas: ele flutua num filme de óleo sob pressão, com alguns centésimos de milímetro.", "Direto nos berços do bloco. Pense no que vai por cima: depois que ele entrar, você não alcança mais os berços.", "Sem elas é metal com metal: o motor ronca grosso, a pressão de óleo some e o virabrequim morre.");
        F("crank", "Virabrequim", "A girabrequim, como diz o Seu Tião", "Parte de baixo", 780, 11, "Transforma o sobe e desce dos pistões em rotação.", "Cada pistão empurra um colo fora do centro. A ponta da frente toca as correias; a de trás carrega o volante.", "Deitado nos berços já forrados, no fundo do bloco, preso pelas capas de mancal. Aqui o torque é de verdade.", "Capa frouxa faz bater. Apertada demais, não gira solto.");
        F("rodbearing", "Bronzinas de biela", "Casquilhos de biela", "Parte de baixo", 120, .3f, "Casquilhos menores, dois por biela.", "Mesma ideia do filme de óleo, só que estes levam a pancada de cada combustão.", "Entre os colos do virabrequim e o olho grande das bielas. Então entram antes de as bielas fecharem.", "O famoso \"bateu biela\": uma batida que acompanha o giro. Pare na hora ou compre um bloco.");
        F("piston", "Pistão com biela", "O conjunto que trabalha", "Parte de baixo", 190, 1.1f, "Pistão, anéis, pino e biela num conjunto só. Um por cilindro.", "Os anéis seguram o gás queimando em cima e o óleo embaixo. A biela balança com o virabrequim.", "Desce pelo cilindro por cima, e a biela é parafusada no virabrequim por baixo. O bloco tem que estar aberto. Os parafusos são pequenos, mas críticos.", "Anel gasto: fumaça azul e compressão fraca. Parafuso de biela frouxo: a biela sai para passear.");
        F("oilpump", "Bomba de óleo", "O coração do motor", "Lubrificação", 210, 1.2f, "Uma bombinha de engrenagens tocada pelo próprio motor.", "Puxa o óleo do cárter e empurra pelo filtro até cada bronzina.", "Embaixo do bloco, perto do virabrequim, no espaço que o cárter vai fechar.", "Sem bomba, sem pressão. O motor soa normalzinho por uns trinta segundos.");
        F("oilpan", "Cárter", "A bacia do óleo", "Lubrificação", 180, 2.5f, "A bacia lá embaixo que guarda o óleo.", "O óleo cai aqui e esfria antes de a bomba puxar de novo. Tem o bujão de dreno.", "Fecha o bloco por baixo, depois de tudo o que mora lá dentro. É chapa fina: aperto leve e por igual.", "Frouxo: poça no chão. Apertado demais: flange empenada... e poça no chão.");
        F("oilfilter", "Filtro de óleo", "Troque junto com o óleo", "Lubrificação", 35, .4f, "Papel sanfonado dentro de uma latinha.", "Segura a limalha antes que ela chegue nas bronzinas.", "Rosqueado na lateral do bloco. Aperto de mão e mais um pouquinho.", "Esquecido: chafariz de óleo. Velho: desgaste devagarinho em tudo.");
        F("oilcooler", "Radiador de óleo", "Só nos motores a ar", "Lubrificação", 260, 1f, "Radiadorzinho aletado para o óleo dos motores a ar.", "Sem água, é o óleo que carrega boa parte do calor.", "Em pé na carcaça, dentro do vento da ventoinha. Por isso entra antes da capela.", "O motor cozinha na primeira subida.");
        // ---- cabeçote
        F("headgasket", "Junta do cabeçote", "A junta que todo mundo queima", "Cabeçote", 70, .2f, "Sanduíche fino de metal e fibra, com furos para cilindros, óleo e água.", "Separa três coisas que nunca podem se encontrar: fogo, óleo e água. O diâmetro importa: tem que ser o da cilindrada do motor.", "Deitada no bloco limpo, antes de o cabeçote descer em cima.", "Fumaça branca e adocicada, óleo cor de café com leite, borbulha no radiador, fervura. Sem junta, o motor nem pega.");
        F("head", "Cabeçote", "A tampa dos cilindros", "Cabeçote", 950, 9, "Tampa de alumínio dos cilindros, com as válvulas e os dutos.", "As válvulas deixam a mistura entrar e a queima sair. A câmara em cima de cada pistão tem a forma feita aqui.", "Sobre a junta, em cima do bloco. É o maior torque da parte de cima: braço cansado não resolve.", "Pouco torque queima a junta. Fervura empena. Ponto errado entorta as válvulas.");
        F("camshaft", "Comando de válvulas", "O maestro", "Cabeçote", 380, 2.2f, "Um eixo com ressaltos em forma de ovo.", "Cada ressalto abre uma válvula na hora certa. Ele gira exatamente na metade do giro do virabrequim.", "Nos seus mancais. Com comando no cabeçote, lá em cima; nos motores de vareta, dentro do bloco, com engrenagens marcadas.", "Sem ele nenhuma válvula abre, e o motor gira igual máquina de lavar vazia.");
        F("pushrods", "Varetas e balancins", "O tec-tec do Fusca", "Cabeçote", 240, 1.3f, "Varetas finas e compridas e as alavanquinhas que elas empurram.", "Levam o movimento do comando até válvulas que ficam longe dele.", "Pelos tubos, entre os tuchos e os cabeçotes. Precisa do comando e dos cabeçotes no lugar.", "Frouxas, fazem tec-tec. Faltando, cilindro morto.");
        F("valvecover", "Tampa de válvulas", "Onde se põe o óleo", "Cabeçote", 90, 1f, "A tampa que leva a tampinha do óleo.", "Mantém o óleo dentro e a poeira fora das válvulas.", "Última peça em cima do cabeçote. Torque bem levinho.", "Óleo para todo lado, fumaça no coletor de escape, vizinho bravo.");
        // ---- sincronismo
        F("crankpulley", "Polia do virabrequim", "Polia e engrenagem", "Sincronismo", 130, 1.6f, "Engrenagem dentada e polia da correia em V, na ponta do virabrequim.", "Toca o comando (na metade do giro) e a correia do alternador.", "Na frente do virabrequim.", "Se afrouxar, o ponto do comando sai andando.");
        F("campulley", "Polia do comando", "A da marquinha", "Sincronismo", 110, .8f, "Tem exatamente o dobro de dentes da polia do virabrequim.", "Leva a marca de ponto. Com o cilindro 1 em cima, a marca aponta para a referência.", "Na frente do comando de válvulas.", "Frouxa: a marca foge e a válvula encontra o pistão.");
        F("tensioner", "Tensor da correia", "O esticador", "Sincronismo", 85, .4f, "Rolete com mola ou excêntrico.", "Mantém a correia dentada esticada para ela não pular dente.", "Na frente do bloco, ao lado do caminho da correia. É mais fácil passar a correia com ele já no lugar.", "Correia frouxa bate, depois pula dente.");
        F("timingbelt", "Correia dentada", "Trocou aos 50 mil?", "Sincronismo", 75, .2f, "Correia de borracha com dentes.", "Amarra o virabrequim ao comando. Depois de montar, confira a marca com a chave de fenda: ZERO dente fora é a única resposta certa.", "Em volta da polia do virabrequim, da polia do comando e do tensor.", "Um dente fora: motor preguiçoso. Dois: mal funciona. Três ou mais: pistão e válvula se cumprimentam.");
        F("timingchain", "Corrente de comando", "Corrente ou engrenagens", "Sincronismo", 160, .9f, "A versão de metal da correia dentada.", "Mesmo serviço, mesmas marcas. Acerte com a chave de fenda depois de montar.", "Entre o virabrequim e o comando, na frente.", "O mesmo drama da correia fora do ponto.");
        // ---- arrefecimento
        F("waterpump", "Bomba d'água", "Faz a água andar", "Arrefecimento", 130, 1.4f, "Uma turbina que mantém a água circulando.", "Tocada por correia. Leva a água quente do bloco para o radiador e de volta.", "Na frente do bloco.", "Temperatura sobe no trânsito, pinga pelo eixo.");
        F("thermostat", "Válvula termostática", "Não jogue fora!", "Arrefecimento", 45, .2f, "Uma válvula que funciona com cera.", "Fechada a frio, para o motor esquentar logo; abre lá pelos 87 °C.", "No alojamento por onde a água sai do cabeçote.", "Travada fechada: ferve. Arrancada: alojamento vazando (sim, tem gente que tira; não, não pode).");
        F("fanshroud", "Ventoinha e capela", "O chapéu do motor a ar", "Arrefecimento", 290, 3.5f, "A carenagem grande de lata em cima do motor a ar.", "Uma ventoinha no eixo do dínamo sopra ar pelas aletas dos cilindros.", "Por cima dos cilindros e do radiador de óleo. O alternador é preso nela.", "Sem ela, os 120 °C chegam antes da próxima esquina.");
        F("radiator", "Radiador", "Olho na água!", "Arrefecimento", 320, 4, "Muitos tubinhos com aletas entre duas caixas.", "O ar que passa tira o calor da água.", "Na frente do carro, atrás da grade.", "Entupido ou furado: vapor no primeiro semáforo.", true);
        F("hoses", "Mangueiras do radiador", "Superior e inferior", "Arrefecimento", 60, .5f, "Mangueiras de borracha, em cima e embaixo, com abraçadeiras.", "Ligam o motor e o radiador num circuito só.", "Da válvula termostática e da bomba até o radiador. As duas pontas precisam existir.", "Abraçadeira frouxa: poça colorida e cheirinho doce.");
        F("fan", "Eletroventilador", "A ventoinha elétrica", "Arrefecimento", 170, 1.4f, "Ventoinha elétrica.", "Puxa ar pelo radiador quando o carro está parado.", "Atrás do radiador.", "Na estrada vai bem, no congestionamento ferve.");
        // ---- ignição
        F("distributor", "Distribuidor", "Onde se acerta o ponto", "Ignição", 210, 1, "Uma chave giratória que entrega a alta tensão a um cilindro de cada vez.", "Girar o corpo muda QUANDO a faísca acontece (graus antes do ponto morto superior). Veja a ficha do seu motor.", "Na lateral do bloco, tocado pelo comando ou por um eixo auxiliar. Encoste o parafuso, acerte o ponto e só então aperte.", "Adiantado: batida de pino e pistão furado. Atrasado: fraco, quente e beberrão.");
        F("coil", "Bobina de ignição", "12 volts entram, 25 mil saem", "Ignição", 95, .8f, "Um transformador: 12 V entram, uns 25 mil V saem.", "Cada vez que o platinado ou o módulo abre o circuito, sai uma faísca.", "No cofre do motor, ligada ao distribuidor.", "O motor vira, vira e nunca pega.");
        F("coilpack", "Bobina múltipla", "Sem distribuidor", "Ignição", 220, .7f, "Substituta eletrônica da bobina e do distribuidor.", "O módulo manda a faísca, então não há ponto para acertar.", "Na ponta do cabeçote.", "Cilindros mortos aos pares.");
        F("plug", "Vela de ignição", "Quente ou fria", "Ignição", 22, .1f, "A faísca pula o vão dela e acende a mistura.", "O grau térmico importa. Motor a etanol tem taxa alta e quer vela FRIA; motor a gasolina quer vela QUENTE.", "Uma rosqueada no cabeçote por cilindro. Rosca pequena em alumínio mole: cuidado com o torque.", "Quente demais: batida de pino. Fria demais: encharca e falha. Rosca espanada: choro.");
        F("wires", "Cabos de vela", "Cuidado com a ordem", "Ignição", 80, .4f, "Cabos grossos e bem isolados.", "Cada terminal da tampa do distribuidor tem que chegar no cilindro certo. O rotor visita os terminais em círculo; os cilindros queimam na ORDEM DE IGNIÇÃO. Não é a mesma lista.", "Do distribuidor (ou da bobina) até as velas. Ligue um por um.", "Cabo trocado: tosse, fogo pelo carburador, não pega.");
        F("ecu", "Módulo de injeção", "O cérebro", "Ignição", 480, .6f, "O computador do motor injetado.", "Lê os sensores e decide combustível e faísca.", "Na parede corta-fogo, com um conector grandão.", "Sem módulo: sem faísca, sem combustível, sem graça.");
        F("sensor", "Sensor de rotação", "Pequeno e decisivo", "Ignição", 90, .1f, "Um captador magnético olhando a roda dentada do virabrequim.", "Conta para o módulo onde estão os pistões.", "Ao lado da polia do virabrequim.", "Vira bonito, mas nunca pega.");
        F("battery", "Bateria", "12 V numa caixa pesada", "Elétrica", 330, 13, "12 volts numa caixa pesada.", "Alimenta partida, ignição e faróis. O alternador carrega de volta.", "Na bandeja, no carro.", "Clec. Clec. Clec.");
        F("alternator", "Alternador", "A usina", "Elétrica", 380, 4.5f, "Um gerador tocado pela correia.", "Faz uns 14 V para o carro funcionar e a bateria carregar.", "Na frente, do lado do motor (a ar: em cima, com a ventoinha no eixo).", "Luz vermelha da bateria, depois farol fraco, depois volta a pé.");
        F("vbelt", "Correia do alternador", "Correia em V", "Elétrica", 30, .1f, "Correia de borracha em V.", "Leva a força da polia do virabrequim. Em muitos motores toca também a bomba d'água; nos a ar, a ventoinha!", "Em volta da polia do virabrequim e do alternador. Acerte a tensão: firme, mas não corda de violão.", "Frouxa: grita, não carrega e não refresca. Esticada demais: mata os rolamentos do alternador.");
        F("starter", "Motor de arranque", "O nheco-nheco", "Elétrica", 340, 4, "Motor elétrico forte com uma engrenagenzinha.", "Joga a engrenagem na cremalheira do volante e gira o motor a uns 200 rpm.", "Ao lado do volante, na traseira do bloco.", "Um claque só, ou um zumbido que não gira nada.");
        // ---- alimentação
        F("intake", "Coletor de admissão", "Reparte a mistura", "Alimentação", 260, 3, "Tubos que repartem a mistura entre os cilindros.", "Os pistões chupam por ele.", "No lado de admissão do cabeçote.", "Frouxo: entrada de ar falsa, marcha lenta pobre e nervosa.");
        F("carb", "Carburador", "Pura arte, zero eletrônica", "Alimentação", 420, 2.5f, "Mistura combustível e ar sem eletrônica nenhuma.", "O ar que passa correndo pela garganta puxa combustível dos giclês. ETANOL PRECISA DE GICLÊ MAIOR que gasolina, uns 30% a mais. O parafuso de mistura faz o ajuste fino: conte as voltas a partir de fechado.", "Em cima do coletor de admissão.", "Rico: fumaça preta. Pobre: quente, estourando, fraco. Giclê errado não se conserta no parafuso.");
        F("throttle", "Corpo de borboleta", "TBI", "Alimentação", 390, 1.5f, "Controla só o ar; do combustível cuidam os bicos.", "O pedal abre uma borboleta e o módulo faz o resto.", "Na boca do coletor de admissão.", "Marcha lenta oscilando.");
        F("injectors", "Bicos injetores", "Bicos e flauta", "Alimentação", 360, .9f, "Válvulas elétricas que borrifam combustível.", "O módulo abre cada um por alguns milésimos de segundo.", "No coletor de admissão, perto do cabeçote.", "Entupidos: falha e sensação de carro chocho.");
        F("airfilter", "Filtro de ar", "O pulmão", "Alimentação", 45, .6f, "Papel sanfonado na sua caixa.", "Deixa a poeira da rua fora dos cilindros.", "Em cima do carburador ou da borboleta.", "Sem ele: ronco lindo, vida curta. Entupido: rico e lento.");
        F("fuelpump", "Bomba de combustível", "Mecânica ou elétrica", "Alimentação", 140, .8f, "Puxa o combustível do tanque.", "As antigas são empurradas por um ressalto dentro do motor; carro injetado usa bomba elétrica.", "Na lateral do bloco (mecânica) ou na linha, perto do tanque.", "Pega, funciona uns segundos, morre. Frouxa: você sente o cheiro. Não fume.");
        F("fuelline", "Mangueira de combustível", "Barata e perigosa", "Alimentação", 40, .3f, "A mangueira do tanque até a bomba e o carburador.", "É só uma mangueira. Respeite mesmo assim.", "Entre o tanque e o motor.", "Vazamento em cima de escapamento quente é churrasco.");
        F("fueltank", "Tanque de combustível", "Vive na reserva", "Alimentação", 310, 7, "Guarda o combustível.", "Tem a boia do marcador.", "Embaixo ou dentro do porta-malas.", "Ferrugem nele entope tudo o que vem depois.");
        // ---- escape
        F("exmanifold", "Coletor de escape", "Não encoste quente", "Escape", 230, 4, "Junta os gases queimados que saem do cabeçote.", "Fica em brasa depois de uma puxada boa.", "No lado de escape do cabeçote.", "Barulho de trator e cheiro de queimado.", true);
        F("exhaust", "Escapamento", "Tubo e abafador", "Escape", 280, 8, "Tubo e silencioso.", "Deixa o gás sair sem escândalo.", "Embaixo do carro, do coletor até o para-choque traseiro.", "A cidade inteira sabe que você está chegando.", true);
        // ---- transmissão
        F("flywheel", "Volante do motor", "Não é o da direção", "Transmissão", 260, 7, "Disco pesado com uma cremalheira em volta.", "A inércia dele carrega o motor entre uma explosão e outra. O arranque morde os dentes.", "Na traseira do virabrequim. Torque alto.", "Volante solto a 4 mil giros é uma serra circular.");
        F("clutch", "Kit de embreagem", "Disco, platô e rolamento", "Transmissão", 340, 4, "Disco de atrito e platô.", "Prende o motor ao câmbio e solta quando você pisa no pedal.", "No volante do motor, antes de o câmbio esconder os dois.", "O giro sobe e a velocidade não. Cheiro de cabelo queimado.", true);
        F("gearbox", "Câmbio", "A caixa de marchas", "Transmissão", 1200, 25, "Engrenagens que trocam velocidade por força.", "A primeira multiplica o torque; a última poupa combustível.", "Parafusado atrás do motor, por cima do volante e da embreagem.", "Chia, depois arranha, depois nada.");
        // ---- chassi
        F("shocksF", "Amortecedores dianteiros", "Par com molas", "Suspensão e freios", 360, 5, "Um par de amortecedores com molas.", "Fazem o carro parar de pular.", "Eixo dianteiro, dos dois lados.", "Sensação de barco. Cada buraco vale por dois.", true);
        F("shocksR", "Amortecedores traseiros", "Par com molas", "Suspensão e freios", 320, 5, "Um par de amortecedores com molas.", "Iguais aos da frente, para o conforto de quem vai atrás.", "Eixo traseiro, dos dois lados.", "A traseira quica nas curvas.", true);
        F("brakesF", "Pastilhas de freio", "Freio dianteiro", "Suspensão e freios", 110, 1, "Pastilhas de atrito para os discos da frente.", "A frente faz uns 70% da freada.", "Atrás das rodas dianteiras, então as rodas saem primeiro.", "Grito de ferro com ferro, freada comprida.");
        F("brakesR", "Lonas de freio", "Freio traseiro", "Suspensão e freios", 95, 1, "Sapatas dentro dos tambores de trás.", "Seguram o carro também no freio de mão.", "Atrás das rodas traseiras.", "O freio de mão vira enfeite.");
        F("wheel", "Roda com pneu", "Calibrou?", "Suspensão e freios", 280, 12, "Aro e pneu.", "Quatro pedacinhos de borracha são tudo o que encosta no chão.", "Uma em cada cubo. Parafuso de roda também tem torque.", "Balança, balança, e a sua própria roda te ultrapassa.");
        // ---- motos
        F("chain", "Corrente e coroa", "Kit relação", "Moto", 120, 1.6f, "Corrente, pinhão e coroa.", "Leva a força do câmbio até a roda de trás.", "Do pinhão, na saída do câmbio, até a coroa na roda traseira.", "Seca e frouxa: estala, pula dente e escapa na subida.");

        // ---- engines
        E(new EngineSpec { id = "ap", title = "VW AP 1.8 (água)", arch = "I", cam = "belt", n = 4, water = true, disp = 1.8f, hp = 96, torque = 150, redline = 6200, oil = "20W50", oilCap = 3.5f, coolCap = 5.5f, fuel = "etanol", ign = 12, mix = 2.5f, firing = new[] { 1, 3, 4, 2 }, pf = 1 });
        E(new EngineSpec { id = "vw", title = "VW Boxer 1300/1600 (a ar)", arch = "B", cam = "gear", n = 4, water = false, disp = 1.6f, hp = 54, torque = 105, redline = 4900, oil = "20W50", oilCap = 2.5f, coolCap = 0, fuel = "gasolina", ign = 7.5f, mix = 2f, firing = new[] { 1, 4, 3, 2 }, pf = .85f });
        E(new EngineSpec { id = "gm4", title = "GM 1.4/1.6 (Chevette)", arch = "I", cam = "belt", n = 4, water = true, disp = 1.6f, hp = 73, torque = 116, redline = 5900, oil = "20W50", oilCap = 3.5f, coolCap = 6.5f, fuel = "gasolina", ign = 10, mix = 3, firing = new[] { 1, 3, 4, 2 }, pf = .9f });
        E(new EngineSpec { id = "gm6", title = "GM 250 \"4100\" (Opala)", arch = "I", cam = "chain", n = 6, water = true, disp = 4.1f, hp = 140, torque = 290, redline = 4900, oil = "20W50", oilCap = 4.5f, coolCap = 9, fuel = "gasolina", ign = 8, mix = 3.5f, firing = new[] { 1, 5, 3, 6, 2, 4 }, pf = 1.5f });
        E(new EngineSpec { id = "fire", title = "Fiat 1.0 (Uno)", arch = "I", cam = "belt", n = 4, water = true, efi = true, disp = 1f, hp = 56, torque = 81, redline = 6300, oil = "15W40", oilCap = 3, coolCap = 5, fuel = "gasolina", firing = new[] { 1, 3, 4, 2 }, pf = .8f });
        E(new EngineSpec { id = "b6", title = "Mazda B6 1.6 16V (Miata)", arch = "I", cam = "belt", n = 4, water = true, efi = true, disp = 1.6f, hp = 116, torque = 136, redline = 7200, oil = "5W30", oilCap = 3.6f, coolCap = 6, fuel = "gasolina", firing = new[] { 1, 3, 4, 2 }, pf = 1.7f });
        E(new EngineSpec { id = "s50", title = "BMW S50 3.0 (M3)", arch = "I", cam = "chain", n = 6, water = true, efi = true, disp = 3f, hp = 286, torque = 320, redline = 7300, oil = "5W30", oilCap = 6.5f, coolCap = 10, fuel = "gasolina", firing = new[] { 1, 5, 3, 6, 2, 4 }, pf = 3.4f });
        E(new EngineSpec { id = "jz", title = "Toyota 2JZ 3.0 (Supra)", arch = "I", cam = "belt", n = 6, water = true, efi = true, disp = 3f, hp = 330, torque = 440, redline = 6900, oil = "5W30", oilCap = 5.4f, coolCap = 9.5f, fuel = "gasolina", firing = new[] { 1, 5, 3, 6, 2, 4 }, pf = 3.8f });
        E(new EngineSpec { id = "gmf1", title = "GM 1.0 MPFI (Corsa)", arch = "I", cam = "belt", n = 4, water = true, efi = true, disp = 1f, hp = 60, torque = 82, redline = 6400, oil = "15W40", oilCap = 3.2f, coolCap = 5.3f, fuel = "gasolina", firing = new[] { 1, 3, 4, 2 }, pf = .9f });
        E(new EngineSpec { id = "fiasa", title = "Fiat Fiasa 1.5 (Fiorino, Strada)", arch = "I", cam = "belt", n = 4, water = true, disp = 1.5f, hp = 82, torque = 125, redline = 5900, oil = "15W40", oilCap = 3.4f, coolCap = 5.8f, fuel = "etanol", ign = 11, mix = 2.5f, firing = new[] { 1, 3, 4, 2 }, pf = .85f });
        E(new EngineSpec { id = "gmf2", title = "GM Família II 2.0 (Monza)", arch = "I", cam = "belt", n = 4, water = true, disp = 2f, hp = 110, torque = 170, redline = 6000, oil = "20W50", oilCap = 3.8f, coolCap = 7, fuel = "etanol", ign = 10, mix = 2.75f, firing = new[] { 1, 3, 4, 2 }, pf = 1.15f });
        E(new EngineSpec { id = "cht", title = "Ford CHT 1.6 (Escort, Del Rey)", arch = "I", cam = "chain", n = 4, water = true, disp = 1.6f, hp = 86, torque = 126, redline = 5900, oil = "20W50", oilCap = 3.3f, coolCap = 5.6f, fuel = "etanol", ign = 12, mix = 2.25f, firing = new[] { 1, 3, 4, 2 }, pf = .95f });
        E(new EngineSpec { id = "d16", title = "Honda D16 1.6 16V (Civic)", arch = "I", cam = "belt", n = 4, water = true, efi = true, disp = 1.6f, hp = 125, torque = 142, redline = 7100, oil = "5W30", oilCap = 3.5f, coolCap = 5.5f, fuel = "gasolina", firing = new[] { 1, 3, 4, 2 }, pf = 1.6f });
        // motos: tudo numa carcaça só, poucas peças
        E(new EngineSpec { id = "m100", title = "Motinha 100 (Biz)", arch = "S", cam = "chain", n = 1, disp = .1f, hp = 9, torque = 10f, redline = 8500, oil = "20W50", oilCap = .8f, fuel = "gasolina", ign = 10, mix = 1.75f, firing = new[] { 1 }, pf = .5f });
        E(new EngineSpec { id = "m125", title = "Moto 125 OHC (CG)", arch = "S", cam = "chain", n = 1, disp = .125f, hp = 12.5f, torque = 10.5f, redline = 9000, oil = "20W50", oilCap = 1f, fuel = "gasolina", ign = 12, mix = 2f, firing = new[] { 1 }, pf = .55f });
        E(new EngineSpec { id = "m250", title = "Trail 250 (XT)", arch = "S", cam = "chain", n = 1, disp = .25f, hp = 21, torque = 23, redline = 8500, oil = "20W50", oilCap = 1.4f, fuel = "gasolina", ign = 12, mix = 2.25f, firing = new[] { 1 }, pf = .8f });
        E(new EngineSpec { id = "m400", title = "Bicilíndrica 400 (CB)", arch = "S", cam = "chain", n = 2, disp = .4f, hp = 42, torque = 35, redline = 9500, oil = "20W50", oilCap = 2.6f, fuel = "gasolina", ign = 14, mix = 2.25f, firing = new[] { 1, 2 }, pf = 1f });
        E(new EngineSpec { id = "m600", title = "Quatro em linha 600 (esportiva)", arch = "S", cam = "chain", n = 4, disp = .6f, hp = 98, torque = 64, redline = 12500, oil = "5W30", oilCap = 3.4f, fuel = "gasolina", ign = 16, mix = 2.5f, firing = new[] { 1, 2, 4, 3 }, pf = 2f });
        ExtraEngines(); BuildParts(); BuildCars(); Rare.Register();
    }
    static void E(EngineSpec s) { s.slots = s.arch == "B" ? Boxer(s) : s.arch == "V" ? Vee(s) : s.arch == "F" ? Flat(s) : s.arch == "S" ? Small(s) : Inline(s); Engines[s.id] = s; }
    static SlotDef S(EngineSpec e, string id, string fam, Vector3 p, float nm, int bolts, string needs = "", string cover = "", string want = null)
    { return new SlotDef { id = id, fam = fam, cls = Cls(fam, e), pos = p, nm = nm, bolts = bolts, needs = Sp(needs), cover = Sp(cover), want = want }; }
    static string[] Sp(string s) { return s == "" ? new string[0] : s.Split(' '); }
    /// Physical fit class: which parts go in at all (not whether they are RIGHT).
    static string Cls(string fam, EngineSpec e)
    {
        switch (fam) { case "plug": case "oilfilter": case "coil": case "fuelline": case "battery": return "uni"; case "wires": return "n" + e.n; case "exhaust": return e.arch == "S" ? "moto" : e.id; case "carb": return e.arch == "B" ? "vwcarb" : e.arch == "S" ? "motocarb" : "carb"; default: return e.id; }
    }
    static List<SlotDef> Inline(EngineSpec e)
    {
        var L = new List<SlotDef>(); float h = e.Len / 2; bool chain = e.cam == "chain"; string drive = chain ? "timingchain" : "timingbelt"; float t = Mathf.Lerp(1, 1.1f, e.pf - 1);
        string pist = "", plugs = ""; for (int i = 1; i <= e.n; i++) { pist += (i > 1 ? " " : "") + "piston" + i; plugs += (i > 1 ? " " : "") + "plug" + i; }
        L.Add(S(e, "block", "block", new Vector3(0, .14f, 0), 45, 4));
        L.Add(S(e, "mainbearing", "mainbearing", new Vector3(0, .05f, 0), 0, 0, "block", "crank"));
        L.Add(S(e, "crank", "crank", new Vector3(0, .05f, 0), 65, 10, "block", pist + " oilpan"));
        L.Add(S(e, "rodbearing", "rodbearing", new Vector3(0, .05f, 0), 0, 0, "crank", pist + " oilpan"));
        for (int i = 0; i < e.n; i++) { var s = S(e, "piston" + (i + 1), "piston", new Vector3(0, .2f, Z(e, i)), 45, 2, "crank", "head oilpan"); s.idx = i; L.Add(s); }
        L.Add(S(e, "oilpump", "oilpump", new Vector3(.03f, -.035f, h * .45f), 20, 3, "crank", "oilpan"));
        L.Add(S(e, "oilpan", "oilpan", new Vector3(0, -.065f, 0), 20, 14, "block"));
        L.Add(S(e, "oilfilter", "oilfilter", new Vector3(.18f, .09f, .02f), 15, 1, "block"));
        L.Add(S(e, "headgasket", "headgasket", new Vector3(0, .284f, 0), 0, 0, "block", "head", e.id == "ap" ? "1.8" : null));
        L.Add(S(e, "head", "head", new Vector3(0, .345f, 0), 90, 10, "block", "valvecover camshaft"));
        L.Add(S(e, "camshaft", "camshaft", new Vector3(0, .412f, 0), 20, 5, "head", "valvecover"));
        L.Add(S(e, "valvecover", "valvecover", new Vector3(0, .445f, 0), 10, 8, "head"));
        L.Add(S(e, "crankpulley", "crankpulley", new Vector3(0, .05f, h + .035f), 85, 1, "crank", drive + " vbelt"));
        L.Add(S(e, "campulley", "campulley", new Vector3(0, .412f, h + .03f), 80, 1, "camshaft", drive));
        if (!chain) L.Add(S(e, "tensioner", "tensioner", new Vector3(.075f, .22f, h + .03f), 25, 1, "block", drive));
        L.Add(S(e, drive, drive, new Vector3(0, .23f, h + .03f), 0, 0, "crankpulley campulley", "vbelt"));
        L.Add(S(e, "waterpump", "waterpump", new Vector3(-.085f, .19f, h + .02f), 20, 4, "block", "vbelt"));
        L.Add(S(e, "thermostat", "thermostat", new Vector3(-.1f, .33f, h - .01f), 10, 2, "head"));
        for (int i = 0; i < e.n; i++) { var s = S(e, "plug" + (i + 1), "plug", new Vector3(.145f, .36f, Z(e, i)), 25, 1, "head", "wires", e.fuel == "etanol" ? "cold" : "hot"); s.idx = i; L.Add(s); }
        if (e.efi)
        {
            L.Add(S(e, "coilpack", "coilpack", new Vector3(.02f, .39f, -h - .03f), 10, 3, "head"));
            L.Add(S(e, "wires", "wires", new Vector3(.17f, .4f, 0), 0, 0, "coilpack " + plugs));
            L.Add(S(e, "sensor", "sensor", new Vector3(.1f, .06f, h + .03f), 10, 1, "block"));
        }
        else
        {
            L.Add(S(e, "distributor", "distributor", new Vector3(.18f, .24f, -h * .45f), 15, 1, "block"));
            L.Add(S(e, "wires", "wires", new Vector3(.17f, .4f, 0), 0, 0, "distributor " + plugs));
        }
        L.Add(S(e, "intake", "intake", new Vector3(-.19f, .37f, 0), 25, 8, "head"));
        if (e.efi) { L.Add(S(e, "injectors", "injectors", new Vector3(-.15f, .425f, 0), 10, 2, "intake")); L.Add(S(e, "throttle", "throttle", new Vector3(-.31f, .4f, h * .6f), 10, 4, "intake")); L.Add(S(e, "airfilter", "airfilter", new Vector3(-.31f, .43f, h * .6f + .15f), 5, 2, "throttle")); }
        else { L.Add(S(e, "carb", "carb", new Vector3(-.27f, .46f, 0), 15, 4, "intake", "airfilter", e.fuel)); L.Add(S(e, "airfilter", "airfilter", new Vector3(-.27f, .565f, 0), 5, 1, "carb")); L.Add(S(e, "fuelpump", "fuelpump", new Vector3(.17f, .13f, h * .55f), 20, 2, "block")); }
        L.Add(S(e, "exmanifold", "exmanifold", new Vector3(-.17f, .29f, 0), 25, 8, "head"));
        L.Add(S(e, "alternator", "alternator", new Vector3(-.21f, .1f, h - .04f), 40, 2, "block", "vbelt"));
        L.Add(S(e, "vbelt", "vbelt", new Vector3(0, .05f, h + .07f), 0, 0, "crankpulley alternator waterpump"));
        L.Add(S(e, "flywheel", "flywheel", new Vector3(0, .05f, -h - .025f), 75, 6, "crank", "clutch gearbox"));
        L.Add(S(e, "clutch", "clutch", new Vector3(0, .05f, -h - .06f), 25, 6, "flywheel", "gearbox"));
        L.Add(S(e, "gearbox", "gearbox", new Vector3(0, .06f, -h - .25f), 60, 6, "block"));
        L.Add(S(e, "starter", "starter", new Vector3(.17f, .02f, -h + .06f), 45, 2, "block"));
        return L;
    }
    /// Motorcycle engine: crank, gearbox and oil share one case.
    static List<SlotDef> Small(EngineSpec e)
    {
        var L = new List<SlotDef>(); float w = Mathf.Max(.5f, e.n * .5f) * .1f; L.Add(S(e, "block", "block", new Vector3(0, .12f, 0), 40, 4)); string pist = "", plugs = ""; for (int i = 1; i <= e.n; i++) { pist += (i > 1 ? " " : "") + "piston" + i; plugs += (i > 1 ? " " : "") + "plug" + i; }
        for (int i = 0; i < e.n; i++) { var s = S(e, "piston" + (i + 1), "piston", new Vector3(Sx(e, i), .25f, .03f), 12, 2, "block", "head"); s.idx = i; L.Add(s); }
        L.Add(S(e, "headgasket", "headgasket", new Vector3(0, .325f, .035f), 0, 0, pist, "head")); L.Add(S(e, "head", "head", new Vector3(0, .365f, .04f), 22, 4, "headgasket", "camshaft valvecover")); L.Add(S(e, "camshaft", "camshaft", new Vector3(0, .41f, .045f), 10, 2, "head", "valvecover")); L.Add(S(e, "timingchain", "timingchain", new Vector3(-w - .02f, .27f, .035f), 0, 0, "camshaft", "valvecover")); L.Add(S(e, "valvecover", "valvecover", new Vector3(0, .435f, .045f), 8, 4, "head"));
        for (int i = 0; i < e.n; i++) { var s = S(e, "plug" + (i + 1), "plug", new Vector3(e.n > 1 ? Sx(e, i) : w + .03f, .385f, e.n > 1 ? .13f : .05f), 14, 1, "head", "", "hot"); s.idx = i; L.Add(s); }
        L.Add(S(e, "carb", "carb", new Vector3(0, .355f, -.10f), 10, 2, "head", "airfilter", e.fuel)); L.Add(S(e, "airfilter", "airfilter", new Vector3(0, .36f, -.20f), 4, 1, "carb")); L.Add(S(e, "exmanifold", "exmanifold", new Vector3(.05f, .30f, .13f), 18, 2, "head"));
        L.Add(S(e, "clutch", "clutch", new Vector3(w + .075f, .10f, -.06f), 12, 5, "block")); L.Add(S(e, "alternator", "alternator", new Vector3(-w - .075f, .11f, .03f), 40, 1, "block")); L.Add(S(e, "starter", "starter", new Vector3(0, .17f, .13f), 10, 2, "block")); return L;
    }
    public static float Sx(EngineSpec e, int i) { return (i - (e.n - 1) * .5f) * .095f; }
    public static float Z(EngineSpec e, int i) { return (e.n - 1) * .05f - i * .1f; } // cylinder 1 at the pulley end
    static List<SlotDef> Boxer(EngineSpec e)
    {
        var L = new List<SlotDef>(); float h = .18f;
        L.Add(S(e, "block", "block", new Vector3(0, .13f, 0), 45, 4));
        L.Add(S(e, "mainbearing", "mainbearing", new Vector3(0, .13f, 0), 0, 0, "block", "crank"));
        L.Add(S(e, "crank", "crank", new Vector3(0, .13f, 0), 35, 6, "block", "piston1 piston2 piston3 piston4"));
        L.Add(S(e, "rodbearing", "rodbearing", new Vector3(0, .13f, 0), 0, 0, "crank", "piston1 piston2 piston3 piston4"));
        L.Add(S(e, "camshaft", "camshaft", new Vector3(0, .05f, 0), 15, 3, "block", "piston1 piston2 piston3 piston4 oilpan"));
        L.Add(S(e, "timingchain", "timingchain", new Vector3(0, .09f, h - .03f), 0, 0, "crank camshaft", "crankpulley oilpan"));
        for (int i = 0; i < 4; i++) { var s = S(e, "piston" + (i + 1), "piston", new Vector3(i < 2 ? .23f : -.23f, .13f, i % 2 == 0 ? .075f : -.075f), 45, 2, "crank", i < 2 ? "headR" : "headL"); s.idx = i; s.euler = new Vector3(0, 0, i < 2 ? -90 : 90); L.Add(s); }
        foreach (var sd in new[] { "R", "L" }) { float x = sd == "R" ? 1 : -1; var s = S(e, "head" + sd, "head", new Vector3(x * .34f, .13f, 0), 32, 8, sd == "R" ? "piston1 piston2" : "piston3 piston4", "valvecover" + sd + " pushrods"); s.euler = new Vector3(0, 0, -x * 90); L.Add(s); }
        L.Add(S(e, "pushrods", "pushrods", new Vector3(0, .06f, 0), 25, 4, "headL headR camshaft", "valvecoverL valvecoverR"));
        foreach (var sd in new[] { "R", "L" }) { float x = sd == "R" ? 1 : -1; var s = S(e, "valvecover" + sd, "valvecover", new Vector3(x * .405f, .13f, 0), 8, 1, "head" + sd); s.euler = new Vector3(0, 0, -x * 90); L.Add(s); }
        L.Add(S(e, "oilpump", "oilpump", new Vector3(0, .05f, h + .01f), 20, 4, "block camshaft", "crankpulley"));
        L.Add(S(e, "oilpan", "oilpan", new Vector3(0, -.01f, 0), 7, 6, "block")); // strainer plate
        L.Add(S(e, "oilcooler", "oilcooler", new Vector3(-.09f, .33f, -.04f), 7, 3, "block", "fanshroud"));
        L.Add(S(e, "fanshroud", "fanshroud", new Vector3(0, .42f, -.05f), 15, 4, "block headL headR"));
        L.Add(S(e, "crankpulley", "crankpulley", new Vector3(0, .13f, h + .05f), 45, 1, "crank", "vbelt"));
        L.Add(S(e, "alternator", "alternator", new Vector3(0, .43f, .08f), 60, 2, "fanshroud", "vbelt"));
        L.Add(S(e, "vbelt", "vbelt", new Vector3(0, .13f, h + .05f), 0, 0, "crankpulley alternator"));
        L.Add(S(e, "distributor", "distributor", new Vector3(.09f, .29f, .13f), 12, 1, "block"));
        L.Add(S(e, "fuelpump", "fuelpump", new Vector3(-.09f, .29f, .14f), 20, 2, "block"));
        for (int i = 0; i < 4; i++) { var s = S(e, "plug" + (i + 1), "plug", new Vector3(i < 2 ? .33f : -.33f, .21f, i % 2 == 0 ? .075f : -.075f), 30, 1, i < 2 ? "headR" : "headL", "wires", "hot"); s.idx = i; s.euler = new Vector3(0, 0, 90); L.Add(s); }
        L.Add(S(e, "wires", "wires", new Vector3(.09f, .33f, .13f), 0, 0, "distributor plug1 plug2 plug3 plug4"));
        L.Add(S(e, "intake", "intake", new Vector3(0, .27f, .05f), 20, 4, "headL headR"));
        L.Add(S(e, "carb", "carb", new Vector3(0, .38f, .24f), 18, 2, "intake", "airfilter", e.fuel));
        L.Add(S(e, "airfilter", "airfilter", new Vector3(0, .5f, .24f), 5, 1, "carb"));
        L.Add(S(e, "exmanifold", "exmanifold", new Vector3(0, .02f, .1f), 20, 8, "headL headR"));
        L.Add(S(e, "flywheel", "flywheel", new Vector3(0, .13f, -h - .025f), 300, 1, "crank", "clutch gearbox"));
        L.Add(S(e, "clutch", "clutch", new Vector3(0, .13f, -h - .06f), 25, 6, "flywheel", "gearbox"));
        L.Add(S(e, "gearbox", "gearbox", new Vector3(0, .12f, -h - .25f), 30, 4, "block"));
        L.Add(S(e, "starter", "starter", new Vector3(.17f, .2f, -h - .02f), 30, 2, "block"));
        return L;
    }

    static readonly string[] CarFams = { "radiator", "hoses", "fan", "coil", "battery", "ecu", "fueltank", "fuelline", "exhaust", "shocksF", "shocksR", "brakesF", "brakesR", "wheel" }, MotoFams = { "coil", "battery", "fueltank", "exhaust", "shocksF", "shocksR", "brakesF", "brakesR", "wheel", "chain" };
    static readonly HashSet<string> Uni = new HashSet<string> { "battery", "fueltank", "shocksF", "shocksR", "brakesF", "brakesR", "wheel", "chain" };
    static void BuildParts()
    {
        foreach (var e in Engines.Values)
        {
            bool mt = e.arch == "S"; var own = mt ? MotoFams : CarFams; foreach (var fam in e.slots.Select(s => s.fam).Distinct().Concat(own))
            {
                var f = Fam[fam]; string cls = own.Contains(fam) ? CarCls(fam, e.id) : e.slots.First(s => s.fam == fam).cls; float pf = cls == e.id ? e.pf : cls == "moto" ? .45f : 1; string sh = cls == e.id ? " " + Short(e.id) : cls == "moto" ? " de moto" : "";
                if (fam == "plug") { Add(fam, cls, "cold", " fria", 1, "Grau térmico frio, ponta comprida. Para motor a etanol."); Add(fam, cls, "hot", " quente", 1, "Grau térmico quente. Para motor a gasolina."); continue; }
                if (fam == "carb") { foreach (var fu in new[] { "etanol", "gasolina" }) { if (mt) { Add(fam, cls, fu, " de moto p/ " + fu, 1, "Giclê para " + fu + ".", "", .5f); Add(fam, cls, fu, " de moto Racing p/ " + fu, 1.35f, "Carburador de competição para " + fu + ".", "race", .5f); continue; } Add(fam, cls, fu, (cls == "vwcarb" ? " Solex 30 " : " H34 ") + "p/ " + fu, 1, "Giclê para " + fu + "."); Add(fam, cls, fu, " Weber 40 p/ " + fu, 1.35f, "Carburador de competição, giclê para " + fu + ".", "race"); } continue; }
                if (fam == "headgasket" && e.id == "ap") { foreach (var d in new[] { "1.8", "2.0" }) { Add(fam, cls, d, " AP " + d, 1, "Furo para o motor " + d + "."); Add(fam, cls, d, " AP " + d + " paralela", .55f, "Cópia baratinha para o motor " + d + ".", "eco"); } continue; }
                if (fam == "oilfilter" || fam == "fuelline" || fam == "vbelt" || fam == "wires") { Add(fam, cls, null, sh + (fam == "wires" ? " " + e.n + " cil." : ""), 1, "Peça original.", "", pf, e.n); continue; }
                Add(fam, cls, null, sh, 1, "Peça original.", "", pf, e.n); Add(fam, cls, null, sh + " paralela", .55f, "Paralela. Barata. Você leva o que paga.", "eco", pf, e.n);
                if (f.race) Add(fam, cls, null, sh + " Racing", 1.35f, "Peça de performance.", "race", pf, e.n);
            }
        }
    }
    public static string CarCls(string fam, string eng) { bool mt = Engines[eng].arch == "S"; if (mt) return Uni.Contains(fam) || fam == "exhaust" ? "moto" : "uni"; return fam == "radiator" || fam == "hoses" || fam == "exhaust" || fam == "ecu" ? eng : "uni"; }
    static string Short(string e) { switch (e) { case "ap": return "AP"; case "vw": return "Boxer"; case "gm4": return "GM 1.6"; case "gm6": return "GM 4100"; case "fire": return "Fiat 1.0"; case "b6": return "B6"; case "s50": return "S50"; case "gmf1": return "GM 1.0"; case "fiasa": return "Fiasa 1.5"; case "gmf2": return "GM 2.0"; case "cht": return "CHT"; case "d16": return "D16"; case "m100": return "Biz 100"; case "m125": return "CG 125"; case "m250": return "XT 250"; case "m400": return "CB 400"; case "m600": return "600 4c"; case "v302": return "302 V8"; case "v318": return "318 V8"; case "ls1": return "LS1 V8"; case "xk": return "XK 4.2"; case "f27": return "2.7 flat-6"; case "f40": return "4.0 flat-6"; case "rb26": return "RB26"; case "s58": return "S58"; default: return "2JZ"; } }
    static void Add(string fam, string cls, string tag, string suffix, float q, string note, string v = "", float pf = 1, int n = 4)
    {
        string id = fam + "." + cls + (tag != null ? "." + tag : "") + (v != "" ? "." + v : ""); if (Parts.ContainsKey(id)) return; var f = Fam[fam];
        float m = v == "eco" ? .48f : v == "race" ? 2.4f : 1; Parts[id] = new PartDef { id = id, fam = fam, cls = cls, tag = tag, name = f.title + suffix, note = note, quality = q, mass = f.mass, n = n, price = Mathf.Max(5, Mathf.RoundToInt(f.price * pf * m / 5) * 5) };
    }
    public static PartDef Right(SlotDef s) { string id = s.fam + "." + s.cls + (s.want != null ? "." + s.want : ""); return Parts[id]; }
    /// Height of the closed bonnet above the middle of the car at z (a little less than the real one).
    public static float HoodAt(CarDef c, float z) { return Mathf.Lerp(c.prof[1], c.prof[0], Mathf.Clamp01((z - c.prof[5]) / (c.len / 2 - c.prof[5]))); }
    public static List<SlotDef> CarSlots(CarDef c)
    {
        var e = Engines[c.engine]; var L = new List<SlotDef>(); float fz = c.len / 2 - .22f, w = c.wid / 2; float by = .62f;
        float ax = c.ax, fire = c.wb / 2 - .35f + ax; // firewall-ish z
        if (c.kind == Kind.Moto)
        {
            System.Action<string, string, Vector3, float, int, string, string> M = (id, fam, p, nm, b, needs, cover) => L.Add(new SlotDef { id = id, fam = fam, cls = CarCls(fam, e.id), pos = p, nm = nm, bolts = b, needs = Sp(needs), cover = Sp(cover) }); float hf = c.wb / 2, r = c.wr, st = c.prof[2];
            M("coil", "coil", new Vector3(.05f, st - .06f, .30f), 8, 2, "", "fueltank"); M("battery", "battery", new Vector3(-.10f, st - .24f, -.20f), 5, 2, "", ""); M("fueltank", "fueltank", new Vector3(0, c.prof[0], c.prof[1]), 12, 2, "", ""); M("exhaust", "exhaust", new Vector3(.15f, r + .02f, -.30f), 22, 3, "", "");
            M("shocksF", "shocksF", new Vector3(0, r, hf), 30, 4, "", "wheelFL"); M("shocksR", "shocksR", new Vector3(0, r + .20f, -hf + .10f), 35, 4, "", ""); M("brakesF", "brakesF", new Vector3(-.075f, r, hf), 25, 2, "", ""); M("brakesR", "brakesR", new Vector3(.07f, r, -hf), 25, 2, "", "wheelRL"); M("chain", "chain", new Vector3(-.10f, r, -hf), 45, 4, "wheelRL", ""); M("wheelFL", "wheel", Vector3.zero, 60, 1, "", "brakesF"); M("wheelRL", "wheel", Vector3.zero, 80, 1, "", "chain"); return L;
        }
        System.Action<string, string, Vector3, float, int, string, string> A = (id, fam, p, nm, b, needs, cover) => L.Add(new SlotDef { id = id, fam = fam, cls = CarCls(fam, e.arch == "S" || c.rear && fam == "exhaust" ? c.Stock.engine : e.id) /* behind the axle the silencer is the one of the body */, pos = p, nm = nm, bolts = b, needs = Sp(needs), cover = Sp(cover) });
        bool low = c.id == "miata" || c.id == "supra" || c.id == "rx7" || c.id == "etype" || c.id == "gt3"; float ry = low ? .435f : .52f, rz = low ? fz - .34f : fz; float lidY = HoodAt(c, fire), cy = Mathf.Min(.8f, lidY - .145f), ey = Mathf.Min(.8f, lidY - .125f); if (c.kind == Kind.Van && c.rear) { rz = c.len / 2 - .085f; ry = .45f; } /* in front of the driver's feet, not among them */ else if (c.rear && c.id != "gt3" && c.id != "brasilia") { rz = c.wb / 2 + .22f + ax + .26f; ry = Mathf.Clamp(HoodAt(c, rz) - .22f, .41f, .47f); } /* between the petrol tank and the nose, under the front lid */ /* low noses: the radiator stands further back and lower, under the bonnet */
        if (e.water) { A("radiator", "radiator", new Vector3(0, ry, rz), 10, 4, "", "fan"); A("hoses", "hoses", new Vector3(-.12f, ry + .14f, rz - .1f), 5, 4, "radiator", ""); A("fan", "fan", new Vector3(.05f, ry, rz - .07f), 10, 4, "radiator", ""); }
        if (e.efi) { A("ecu", "ecu", c.rear ? new Vector3(-.26f, .66f, -c.wb / 2 - .11f + ax) : new Vector3(.3f, ey, fire), 10, 2, "", ""); A("fuelpump", "fuelpump", new Vector3(.35f, .25f, -c.wb / 2 + .25f + ax), 10, 2, "fueltank", ""); L[L.Count - 1].cls = e.id; if (!Parts.ContainsKey("fuelpump." + e.id)) { Add("fuelpump", e.id, null, " elétrica " + Short(e.id), 1, "Bomba elétrica.", "", e.pf); Add("fuelpump", e.id, null, " elétrica " + Short(e.id) + " paralela", .55f, "Bomba elétrica paralela.", "eco", e.pf); } }
        else A("coil", "coil", c.rear ? new Vector3(-.26f, .66f, -c.wb / 2 - .11f + ax) : c.id == "etype" ? new Vector3(.36f, .66f, fire) : new Vector3(.42f, cy, fire), 10, 2, "", "");
        A("battery", "battery", c.rear && c.kind == Kind.Van ? new Vector3(.44f, .60f, -c.wb / 2 - .45f + ax) : c.rear ? new Vector3(-.47f, .60f, -c.wb / 2 - .23f + ax) : c.id == "etype" ? new Vector3(-.42f, .52f, fire + .02f) : new Vector3(-w + .27f, Mathf.Min(.68f, HoodAt(c, fire + .12f) - .20f), fire + .12f), 10, 2, "", "");
        A("fueltank", "fueltank", new Vector3(0, .34f, c.rear ? c.wb / 2 + .22f + ax : -c.len / 2 + .5f), 25, 4, "", "");
        A("fuelline", "fuelline", c.rear ? new Vector3(-.3f, .5f, -c.wb / 2 - .05f + ax) : new Vector3(.32f, .62f, fire + .14f), 5, 2, "fueltank", "");
        A("exhaust", "exhaust", new Vector3(.18f, .2f, c.rear ? -c.len / 2 + .12f : -c.wb * .28f), 25, 3, "", "");
        A("shocksF", "shocksF", new Vector3(0, .42f, c.wb / 2 + ax), 60, 4, "", "wheelFL wheelFR"); A("shocksR", "shocksR", new Vector3(0, .42f, -c.wb / 2 + ax), 60, 4, "", "wheelRL wheelRR");
        A("brakesF", "brakesF", new Vector3(0, .3f, c.wb / 2 + ax), 30, 4, "", "wheelFL wheelFR"); A("brakesR", "brakesR", new Vector3(0, .3f, -c.wb / 2 + ax), 30, 4, "", "wheelRL wheelRR");
        A("wheelFL", "wheel", Vector3.zero, 110, 4, "", ""); A("wheelFR", "wheel", Vector3.zero, 110, 4, "", ""); A("wheelRL", "wheel", Vector3.zero, 110, 4, "", ""); A("wheelRR", "wheel", Vector3.zero, 110, 4, "", "");
        return L;
    }
    static CarDef C(string id, string name, string year, string eng, string drive, string body, int price, float len, float wid, float hgt, float wb, float mass, float gr, string col, string blurb, params float[] prof)
    { var c = new CarDef { id = id, name = name, year = year, engine = eng, drive = drive, body = body, price = price, len = len, wid = wid, hgt = hgt, wb = wb, mass = mass, gr = gr, color = Kit.Hex(col), blurb = blurb, rear = Engines[eng].arch == "B" || Engines[eng].arch == "F", trans = eng == "fire", prof = prof, kind = body == "van" ? Kind.Van : body == "moto" ? Kind.Moto : Kind.Car }; Cars.Add(c); return c; }
    static void BuildCars()
    {
        // The bodies are made by Resources/Models/cars/src~/cars_def.py; sizes here must agree with it.
        // prof: hoodFrontY, hoodBackY, beltY, trunkFrontY, trunkBackY, windshieldBaseZ, roofFrontZ, roofBackZ, rearGlassBaseZ  (z from centre, + front)
        C("gol", "VW Gol LS \"quadrado\"", "1986", "ap", "FWD", "boxy", 9500, 3.81f, 1.60f, 1.38f, 2.36f, 900, 4.1f, "c9302c", "O Gol quadrado. Metade do país aprendeu a dirigir em um.", .74f, .88f, .92f, .92f, .86f, .72f, .22f, -1.15f, -1.62f);
        C("fusca", "VW Fusca 1300", "1975", "vw", "RWD", "beetle", 14000, 4.03f, 1.55f, 1.50f, 2.40f, 780, 4.4f, "7fc6d6", "Motor do lado errado, coração no lugar certo.", .66f, .93f, .95f, .93f, .52f, .62f, .30f, -.62f, -1.18f).wr = .32f;
        var op = C("opala", "Chevrolet Opala SS", "1976", "gm6", "RWD", "coupe", 32000, 4.67f, 1.76f, 1.38f, 2.67f, 1180, 3.1f, "f0a818", "Seis cilindros e muita conversa de oficina inclusa.", .80f, .90f, .93f, .93f, .84f, .62f, .10f, -.80f, -1.35f); op.wr = .325f; op.color2 = Kit.Hex("17171a");
        C("chevette", "Chevrolet Chevette", "1984", "gm4", "RWD", "sedan", 8200, 4.12f, 1.57f, 1.32f, 2.39f, 880, 4.1f, "e8e2cf", "Tração traseira, pneu careca e chuva: poesia.", .74f, .87f, .90f, .90f, .82f, .62f, .15f, -.72f, -1.18f);
        C("uno", "Fiat Uno Mille", "1994", "fire", "FWD", "boxy", 7800, 3.64f, 1.55f, 1.44f, 2.36f, 800, 4.6f, "f4f4f0", "Com escada no teto anda mais. Todo mundo sabe.", .76f, .90f, .94f, .94f, .86f, .86f, .36f, -1.30f, -1.66f).wr = .285f;
        var kb = C("kombi", "VW Kombi", "1997", "vw", "RWD", "van", 21000, 4.40f, 1.72f, 1.94f, 2.40f, 1150, 5.2f, "6fae9c", "Leva a barraca de pastel, a banda e o cachorro. Tudo junto.", 1.05f, 1.08f, 1.10f, 1.10f, 1.06f, 2.05f, 1.72f, -1.95f, -2.10f); kb.wr = .325f; kb.color2 = Kit.Hex("f2ead8"); kb.flake = .05f;
        C("brasilia", "VW Brasília", "1978", "vw", "RWD", "boxy", 11500, 4.01f, 1.61f, 1.43f, 2.40f, 890, 4.3f, "e6c22e", "Amarela, de portas abertas... você conhece a música.", .74f, .88f, .92f, .92f, .84f, .80f, .32f, -1.05f, -1.60f).wr = .30f;
        C("miata", "Mazda Miata NA", "1992", "b6", "RWD", "roadster", 62000, 3.95f, 1.67f, 1.22f, 2.27f, 960, 4.3f, "d11f2a", "A resposta é sempre Miata. E o farol levanta!", .70f, .84f, .86f, .87f, .80f, .42f, .02f, -.55f, -.78f).wr = .30f;
        C("m3", "BMW M3 E36", "1995", "s50", "RWD", "coupe", 165000, 4.43f, 1.71f, 1.34f, 2.70f, 1460, 3.2f, "3c4db0", "Veio quando o Collor abriu os portos. O seguro não está incluso.", .76f, .90f, .93f, .97f, .92f, .60f, .02f, -.85f, -1.40f).wr = .315f;
        C("supra", "Toyota Supra MK4", "1994", "jz", "RWD", "sport", 420000, 4.51f, 1.81f, 1.27f, 2.55f, 1500, 3.3f, "f07818", "Aquilo é um Supra?!", .66f, .85f, .88f, .93f, .90f, .50f, -.02f, -.70f, -1.50f).wr = .32f;
        // ---- a turma nova
        C("voyage", "VW Voyage LS", "1987", "ap", "FWD", "sedan", 9900, 4.06f, 1.60f, 1.38f, 2.36f, 930, 4.1f, "8a96a0", "Um Gol de terno. O porta-malas engole a feira inteira.", .74f, .88f, .92f, .92f, .86f, .845f, .325f, -.735f, -1.235f).ax = .125f;
        C("parati", "VW Parati GL", "1989", "ap", "FWD", "wagon", 12500, 4.08f, 1.60f, 1.38f, 2.36f, 960, 4.1f, "26406e", "Prancha no teto, cachorro atrás, praia na sexta.", .74f, .88f, .92f, .92f, .86f, .855f, .335f, -1.60f, -1.90f).ax = .135f;
        C("saveiro", "VW Saveiro CL", "1990", "ap", "FWD", "pickup", 13800, 4.10f, 1.60f, 1.38f, 2.36f, 920, 4.1f, "e8e6de", "Metade Gol, metade caçamba, cem por cento som alto.", .74f, .88f, .92f, .92f, .90f, .865f, .345f, -.215f, -.295f).ax = .145f;
        C("corsa", "Chevrolet Corsa Wind", "1996", "gmf1", "FWD", "hatch", 13500, 3.73f, 1.61f, 1.42f, 2.44f, 870, 4.5f, "7a2f8f", "Redondinho e roxo. Em 94 tinha fila de espera.", .64f, .91f, .95f, .95f, .88f, .89f, .30f, -1.30f, -1.66f);
        C("palio", "Fiat Palio ELX", "1998", "fire", "FWD", "hatch", 14800, 3.74f, 1.63f, 1.44f, 2.37f, 900, 4.6f, "c0392b", "Quatro portas e um milhão de primos iguais.", .64f, .92f, .95f, .95f, .88f, .91f, .34f, -1.38f, -1.70f);
        C("strada", "Fiat Strada Working", "1999", "fiasa", "FWD", "pickup", 18500, 4.42f, 1.63f, 1.44f, 2.72f, 1000, 4.4f, "2f6f5a", "Trabalha de segunda a sábado. No domingo, churrasco.", .64f, .92f, .95f, .94f, .92f, 1.25f, .68f, 0, -.10f).ax = .165f;
        C("monza", "Chevrolet Monza SL/E", "1988", "gmf2", "FWD", "sedan", 12800, 4.37f, 1.67f, 1.36f, 2.57f, 1050, 3.7f, "6f7780", "O carro do gerente do banco. Direção macia, ar gelado (às vezes).", .75f, .89f, .93f, .93f, .87f, .79f, .22f, -.92f, -1.52f);
        C("escort", "Ford Escort XR3", "1986", "cht", "FWD", "hatch", 16500, 3.99f, 1.64f, 1.37f, 2.40f, 930, 4.0f, "f2f2ee", "Aerofólio, friso vermelho e o pôster no quarto de todo mundo.", .74f, .89f, .92f, .91f, .82f, .81f, .26f, -1.10f, -1.62f);
        C("santana", "VW Santana GLS", "1990", "ap", "FWD", "sedan", 17500, 4.53f, 1.70f, 1.42f, 2.55f, 1080, 3.9f, "39424e", "Já foi táxi, já foi presidência. Quatro portas e respeito.", .75f, .91f, .95f, .95f, .88f, .89f, .33f, -1.04f, -1.58f);
        C("delrey", "Ford Del Rey Ghia", "1985", "cht", "FWD", "sedan", 10900, 4.50f, 1.67f, 1.36f, 2.44f, 1030, 4.1f, "5a4632", "Relógio digital no teto. Luxo é isso.", .78f, .89f, .93f, .92f, .86f, .77f, .24f, -.98f, -1.42f);
        C("puma", "Puma GTE", "1974", "vw", "RWD", "sport", 48000, 4.00f, 1.58f, 1.16f, 2.40f, 690, 4.1f, "b5271f", "Fibra de vidro, motor de Fusca e alma de Ferrari.", .55f, .80f, .83f, .82f, .70f, .53f, -.04f, -.62f, -1.45f).wr = .30f;
        C("civic", "Honda Civic Si", "1993", "d16", "FWD", "hatch", 39000, 4.07f, 1.70f, 1.34f, 2.57f, 1020, 4.3f, "2f8f6a", "Importado, giro alto. O Rafa sonha com um.", .64f, .87f, .92f, .92f, .86f, .99f, .30f, -1.22f, -1.72f);
        var c2 = C("c20", "Chevrolet C-20", "1992", "gm6", "RWD", "pickup", 42000, 4.95f, 2.00f, 1.82f, 2.95f, 1750, 4.1f, "8c2f2a", "Puxa cavalo, areia e o carro dos outros. Bebe como gente grande.", 1.02f, 1.09f, 1.12f, 1.11f, 1.10f, .99f, .52f, -.24f, -.34f); c2.wr = .37f;
        // ---- vans e utilitários
        var kf = C("furgao", "VW Kombi Furgão", "1995", "vw", "RWD", "van", 18000, 4.40f, 1.72f, 1.94f, 2.40f, 1080, 5.2f, "f2ead8", "Sem janela atrás. Já entregou pão, jornal e um piano.", 1.05f, 1.08f, 1.10f, 1.10f, 1.06f, 2.05f, 1.72f, -1.95f, -2.10f); kf.wr = .325f; kf.color2 = kf.color; kf.flake = .05f;
        var kp = C("kombipk", "VW Kombi Pick-up", "1988", "vw", "RWD", "van", 23000, 4.40f, 1.72f, 1.94f, 2.40f, 1060, 5.2f, "3f6fa8", "A caminhonete da feira. Cheira a banana para sempre.", 1.05f, 1.08f, 1.10f, 1.10f, 1.06f, 2.05f, 1.72f, 1.02f, .98f); kp.wr = .325f; kp.color2 = Kit.Hex("f2ead8"); kp.flake = .05f;
        var fi = C("fiorino", "Fiat Fiorino Furgão", "1995", "fiasa", "FWD", "boxy", 15500, 4.10f, 1.55f, 1.86f, 2.58f, 960, 4.5f, "f4f4f0", "Um Uno que engoliu um armário.", .76f, .90f, .94f, .94f, .92f, 1.09f, .60f, -1.98f, -2.0f); fi.wr = .285f; fi.ax = .12f; fi.kind = Kind.Van; fi.top = 1.44f;
        var be = C("besta", "Kia Besta \"convertida\"", "1994", "vw", "RWD", "van", 26000, 4.52f, 1.70f, 1.98f, 2.35f, 1130, 5.2f, "d9d6cc", "O diesel morreu, o dono pôs um motor de Kombi atrás. Funciona!", .98f, 1.02f, 1.12f, 1.05f, 1.03f, 2.11f, 1.58f, -2.1f, -2.2f); be.wr = .31f; be.ax = .10f; be.color2 = Kit.Hex("6a6e74");
        var sp = C("sprinter", "Lotação Vila Kawaii", "1998", "vw", "RWD", "van", 34000, 5.35f, 1.90f, 2.45f, 3.05f, 1180, 5.4f, "f1f0ec", "Dezesseis lugares, vinte e três passageiros e um motor de Fusca valente.", .90f, 1.09f, 1.24f, 1.14f, 1.13f, 1.955f, 1.45f, -2.58f, -2.62f); sp.wr = .33f; sp.ax = .22f; sp.color2 = Kit.Hex("2467b5");
        // ---- motos. prof: tankY, tankZ, seatY, barY, barZ, seatZ, footY, footZ
        C("cg", "Honda CG 125", "1994", "m125", "RWD", "moto", 5200, 1.95f, .74f, 1.06f, 1.28f, 104, 10f, "c0262b", "Leva pizza, remédio, recado. O Brasil anda nela.", .80f, .16f, .775f, 1.02f, .32f, -.22f, .32f, .02f).wr = .30f;
        C("biz", "Honda Biz 100", "2001", "m100", "RWD", "moto", 4300, 1.86f, .70f, 1.04f, 1.22f, 92, 11.5f, "e86aa6", "Cabe o capacete embaixo do banco. E um abacaxi.", .62f, -.28f, .755f, 1.00f, .30f, -.24f, .30f, .06f).wr = .28f;
        C("xt", "Yamaha XT 250", "1990", "m250", "RWD", "moto", 9800, 2.12f, .82f, 1.18f, 1.40f, 128, 8.6f, "f2f2ee", "Buraco? Que buraco?", .92f, .16f, .875f, 1.13f, .32f, -.24f, .37f, .02f).wr = .335f;
        C("cb", "Honda CB 400", "1982", "m400", "RWD", "moto", 13500, 2.10f, .76f, 1.10f, 1.40f, 172, 7.6f, "7a1f24", "A primeira moto grande de muita gente. Ronco de respeito.", .84f, .18f, .795f, 1.05f, .34f, -.26f, .33f, -.02f).wr = .32f;
        C("ninja", "Esportiva 600", "1996", "m600", "RWD", "moto", 36000, 2.05f, .72f, 1.12f, 1.41f, 185, 7.2f, "2f9f4a", "Dobra o cotovelo, reza e vai.", .86f, .16f, .805f, .97f, .36f, -.30f, .38f, -.16f).wr = .305f;
        // ---- v4: antigos de coleção e esportivos (carrocerias em src~/perf_def.py)
        { var k = C("maverick", "Ford Maverick GT V8", "1974", "v302", "RWD", "coupe", 185000, 4.58f, 1.78f, 1.36f, 2.62f, 1270, 3.6f, "e8b41c", "Bebe por oito e anda por dez. O frentista conhece você pelo nome.", .835f, .92f, .965f, .955f, .845f, .59f, .02f, -.70f, -1.35f); k.wr = .325f; k.color2 = Kit.Hex("17171a"); }
        { var k = C("charger", "Dodge Charger R/T", "1975", "v318", "RWD", "coupe", 260000, 4.96f, 1.81f, 1.38f, 2.82f, 1470, 3.5f, "5a1a6e", "Dodjão de respeito. Estacionar é esporte, acelerar é terapia.", .865f, .925f, .975f, .955f, .87f, .69f, .16f, -1.02f, -1.45f); k.wr = .33f; k.color2 = Kit.Hex("141416"); k.ax = -.02f; }
        { var k = C("etype", "Jaguar E-Type 4.2", "1966", "xk", "RWD", "gt", 650000, 4.45f, 1.656f, 1.22f, 2.44f, 1240, 3.4f, "1f4a34", "O Enzo disse que era o carro mais bonito do mundo. Ninguém teve coragem de discordar.", .55f, .815f, .85f, .80f, .60f, .36f, -.06f, -.72f, -1.40f); k.wr = .325f; k.ax = .13f; k.eyeY = 1.02f; }
        { var k = C("p911", "Porsche 911 Carrera RS", "1973", "f27", "RWD", "beetle", 640000, 4.10f, 1.652f, 1.32f, 2.27f, 960, 4.1f, "f4f2ea", "É um Fusca que fez faculdade, academia e um empréstimo.", .52f, .87f, .925f, .92f, .60f, .57f, .10f, -.46f, -1.10f); k.wr = .315f; k.ax = .02f; k.flake = .03f; }
        { var k = C("r34", "Nissan Skyline GT-R R34", "2001", "rb26", "RWD", "coupe", 890000, 4.60f, 1.784f, 1.36f, 2.665f, 1560, 4.2f, "1f3f9a", "O Godzilla. Seu pôster de adolescente agora vaza óleo na sua garagem.", .745f, .935f, .98f, .985f, .905f, .67f, .04f, -.88f, -1.25f); k.wr = .33f; k.ax = .02f; k.wing = 1; k.ratios = new[] { 3.83f, 2.36f, 1.69f, 1.31f, 1f, .79f }; }
        { var k = C("rx7", "Mazda RX-7 FD", "1999", "ls1", "RWD", "sport", 380000, 4.285f, 1.76f, 1.23f, 2.425f, 1310, 3.4f, "e8c81e", "O motor rotativo pediu demissão. Entrou um V8 no lugar. Não conte para o fã-clube.", .49f, .835f, .895f, .90f, .80f, .57f, -.04f, -.72f, -1.35f); k.wr = .32f; k.ax = -.03f; k.wing = 1; k.ratios = new[] { 2.66f, 1.78f, 1.30f, 1f, .80f, .63f }; }
        { var k = C("gt3", "Porsche 911 GT3", "2022", "f40", "RWD", "sport", 900000, 4.573f, 1.852f, 1.279f, 2.457f, 1430, 4.3f, "3aa0d8", "Nove mil giros. A vizinha já sabe a que horas você sai para o trabalho.", .54f, .875f, .945f, .95f, .74f, .75f, .16f, -.42f, -1.30f); k.wr = .345f; k.ax = .045f; k.wing = 1; k.ratios = new[] { 3.75f, 2.38f, 1.72f, 1.34f, 1.08f, .88f }; }
        { var k = C("m4", "BMW M4 G82", "2023", "s58", "RWD", "coupe", 720000, 4.794f, 1.888f, 1.393f, 2.857f, 1700, 3.6f, "6a8a1e", "A grade cresceu tanto que quase tem CEP próprio. Mas anda, viu?", .75f, .97f, 1.005f, 1.01f, .935f, .84f, .10f, -.80f, -1.50f); k.wr = .345f; k.ax = .02f; k.ratios = new[] { 4.11f, 2.32f, 1.54f, 1.18f, 1f, .85f }; }
        foreach (var c in Cars) CarSlots(c); // registers electric pumps
    }
    public static CarDef Car(string id) { return TowRig.Find(id) ?? Cars.First(c => c.id == id); }
}
