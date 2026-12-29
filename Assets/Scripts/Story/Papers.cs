using System.Collections.Generic;

/// Papers kept in the notebook.
public class Paper { public string id, title, text; }
public static class Papers_
{
    static readonly List<Paper> all = new List<Paper>(); static void P(string id, string title, string text) { all.Add(new Paper { id = id, title = title, text = text }); } public static IEnumerable<string> Ids { get { foreach (var p in all) yield return p.id; } } public static Paper Get(string id) { return all.Find(p => p.id == id); }
    static Papers_()
    {
        ValeTalk.Papers(P); AguaTalk.Papers(P);
        P("carta1", "A carta no balcão", "Hana,\n\nse você está lendo isto, é porque achou a chave embaixo do vaso. Eu sabia que você ia olhar embaixo do vaso.\n\nFui ver o mar. Não precisa se preocupar, eu levei casaco.\n\nA oficina é sua. O Gol também, só que ele está um pouco desmontado. Não conserte com pressa. Pressa é a mãe do parafuso que sobra.\n\nA vizinhança é boa. Deixe que ela te ensine o resto.\n\nCom amor e um pouco de graxa,\nVovô\n\nP.S.: o café bom está atrás da lata de óleo.");
        P("proposta", "Guardanapo do Kenji", "Uma conta feita à caneta num guardanapo do mirante: o terreno, o preço, a dívida.\n\nEmbaixo, riscado: 'comprar'. Escrito por cima: 'sócio?'\n\nTem uma mancha de café em forma de coração. Ele jura que foi sem querer.");
        P("iniciais", "Iniciais no píer", "T.T. + G. — 1974\n\nTanaka e Glória. A Vovó.\n\nSeu Batista disse que um senhor vem todo dia passar a mão nessa madeira.");
        P("capivara", "Quem fez a capivara", "Esculpida em 1989 por dois homens que tinham perdido uma corrida e precisavam rir de alguma coisa.\n\nO Vovô fez a chave. O Tião fez a pose. Os óculos foram ideia da Sakura.\n\nEla olha para uma casinha azul.");
        P("bilhete_mar", "Bilhete na porta azul", "Hana,\n\nse você achou a casinha, então já aprendeu a parte mais difícil: olhar para onde a capivara olha.\n\nAinda não é hora. Termine o Gol. Eu quero ouvir daqui.\n\nTem pão na lata. Fui pescar. Mal, como sempre.\n\nVovô");
        P("tereza_mar", "Conchinha da Dona Tereza", "Ela me deu uma conchinha e disse que era a nota da direção.\n\nNove e meio. Meio ponto fica para a próxima viagem.");
        P("recorde_serra", "Lista do mirante", "RECORDE DA SERRA\n1. Hana — a Tainá escreveu com caneta permanente\n2. T. Tanaka, 1979 (de Fusca)\n3. Rafa (nega)\n4. K. Yamada (nega mais ainda)");
        P("relatorio", "Relatório da Cris", "Ocorrência nº 27: Santana cinza.\nConclusão: o motorista gosta de passear.\n\nNo dia seguinte a Cris me mandou um pedaço de bolo e um bilhete: 'Eu sabia desde o começo.'");
        P("m3", "Bilhete no para-brisa", "'Você freia tarde. Eu também freava. Parabéns. — K.Y.'\n\nEle prendeu com o limpador. Do lado certo do vidro, com muito cuidado.");
        P("clipe", "O clipe da Nina", "Quarenta mil visualizações. O comentário mais curtido: 'a mecânica do carro vermelho é a verdadeira estrela'.\n\nFoi a mãe da Nina que escreveu.");
        P("postais", "Cartões-postais da Vila", "Quatro fotos, impressas pela prefeitura. No verso, em letra miúda: 'Fotos: Nina e Hana'.\n\nO Kenji comprou trinta.");
        P("filhotes", "Certidão de nascimento", "Parafina, Manga, Sargento, Octano e Capitão.\nMãe: Pipoca. Pai: não declarado.\n\nO Caramelo assinou com a pata.");
        P("segredos", "Mapa dos lugares sem nome", "A capelinha. A moeda. O gibi. A pedra. A garrafa. O chiclete.\n\nA Tainá desenhou uma estrelinha em cada um e escreveu: 'agora você é daqui'.");
        P("fita1", "Fita nº 1: graxa na unha", "Ele guardou um gravador dentro de um pneu porque 'pneu é o único lugar que a Rafa olha'.\n\nDisse que motor é conversa: a gente pergunta, ele responde. E que já correu. De verdade. Num Opala.");
        P("porta27", "A porta amarela", "Porta esquerda de um Opala. Amarelo-ouro, número 27 pintado à mão.\nPor dentro, a lápis: 'Copa da Serra, 1989'.");
        P("fita2", "Fita nº 2: o vinte e sete", "Copa da Serra, 1989. O Opala amarelo número 27. O Vovô liderava até a última volta.\n\nEle não terminou a corrida. E não quis dizer por quê.");
        P("foto89", "Fotografia de 1989", "O Vovô de macacão, magro, rindo. O Opala atrás. Uma moça de leque, linda e séria.\n\nNo verso: 'S. T. T. — o time inteiro'.\nSakura, Tião, Tanaka.");
        P("fita3", "Fita nº 3: as mãos", "As mãos dele tremem. Faz anos. Ele não consegue mais segurar o torquímetro.\n\nNão me contou para eu não ficar com pena. Foi embora para eu não ter que assistir.\n\nVovô bobo.");
        P("fita4", "Fita nº 4: a última volta", "O carro do Takeshi Yamada, pai do Kenji, bateu e pegou fogo na última volta. O Vovô parou o Opala na liderança e tirou ele de lá. Com as mãos.\n\nPerdeu a corrida, queimou as mãos e nunca corrigiu quem contou a história errada: 'O homem já tinha perdido o carro. Não precisava perder o orgulho também'.");
        P("primeira_partida", "A primeira partida do Gol", "Ele tossiu, pensou, e pegou.\n\nDoze anos. Um motor inteiro que passou pela minha mão, parafuso por parafuso.\n\nEu chorei. Mas era a fumaça.");
        P("fone1", "Ligação do Vovô", "Ele ouviu o motor pelo telefone. Ficou quieto um tempão.\n\nAí disse: 'Segundo cilindro está um tiquinho atrasado'. E desligou para eu não ouvir que ele estava chorando.");
        P("recibo", "Recibo do IPTU", "PREFEITURA MUNICIPAL\nImóvel: Oficina Tanaka\nSituação: QUITADO\n\nEmoldurar!!!");
        P("taca", "A taça da Liga da Vila", "É de plástico, torta e tem um adesivo de R$ 19,90 embaixo.\n\nA coisa mais bonita que eu já ganhei.");
        P("fichas", "Dez fichas douradas", "Vale dez partidas no fliperama da Malu. 'Validade: até o fim do mundo ou da energia elétrica.'");
        P("multa", "Uma multa da Cris", "Infração: empurrar veículo com simpatia excessiva.\nValor: um pastel de queijo.");
        P("foto_fusca", "O Azulão no pôr do sol", "A Dona Tereza pediu uma cópia grande. E outra. Disse que é para as irmãs. Ela é filha única.");
        P("tnk", "TNK", "O recorde da máquina do fundo, desde 1987, é do Vovô. TNK. Tanaka.\n\nAgora tem HNA logo embaixo.");
        P("poema", "O poema da Luna", "Há motores que dormem.\nNão é o mesmo que morrer.\nUma menina com graxa no rosto\nencosta o ouvido no ferro\ne espera,\ncomo quem escuta o mar.");
        P("promessa", "Caderno de promessas", "Página 27, letra do Vovô:\n\n'Prometo cuidar da Kombi da igreja enquanto eu tiver mão. Se um dia eu não tiver, a minha neta tem.'\n\nA data é do dia em que eu nasci.");
        P("jornal89", "A Gazeta da Vila, 1989", "EQUIPE 27 PERDE A SUBIDA NA ÚLTIMA CURVA\n\nA multa da prefeitura, a mesma que virou parte da dívida, é do dia seguinte: 'óleo na pista'.\n\nA foto está cortada no meio. Falta alguém do lado direito.");
        P("ladob", "Lado B", "'Hana, se você virou a fita, você é curiosa. Ótimo. Mecânico sem curiosidade é só alguém com chave na mão.'\n\nDepois tem quarenta minutos de rádio de pescaria.");
        P("gloria", "Quem segurava a lanterna", "Glória Tanaka nunca apertou um parafuso. Ela segurava a lanterna, e dizia: 'olha de novo'.\n\nO Vovô diz que ela consertou metade dos carros da vila assim.");
        P("quermesse", "Contas da quermesse", "Pastel: 212. Cadeiras quebradas: 1. Telhas novas: 340.\n\nMúsicas que a Jade prometeu não tocar e tocou: 6.");
        P("assinaturas", "Abaixo-assinado do Centro", "Trinta e uma assinaturas, uma pata de gato e uma mancha de molho.\n\nNo verso, a Valentina escreveu a lápis: 'Eu também assinaria.'");
        P("bencao", "Uma pétala no painel", "O padre benzeu o carro, o capacete, a chave de roda e, por engano, o Caramelo.\n\nA pétala de girassol ficou presa no velocímetro.");
        P("mesa", "Foto da mesa torta", "Nove mesas, trinta e quatro pessoas, um cachorro.\n\nA Nonna mandou emoldurar. Embaixo ela escreveu: 'Família é quem ajuda a lavar a louça.'");
        P("dica_turbo", "Dica da Dani: turbo", "Conserta, freia, sopra. Nessa ordem.\n\nO turbo dá uns 45% a mais, acima de 2.500 rpm. Gasta junta do cabeçote, bronzina de biela e pistão, e esquenta. Com intercooler: mais 8% e só um quarto do desgaste e do calor.\n\nMotor cansado + turbo = fumaça branca.");
        P("dica_curva", "Dica da Bel: curva", "Pneu macio: +16% de aderência, em qualquer piso. Suspensão esportiva: +7%, cinco centímetros mais baixo.\n\nFreie reto, depois vire. Volante tremendo é roda solta.");
        P("dica_aspirado", "Dica do Theo: aspirado", "Escape: +6%. Admissão e acerto: +12%. Sem calor extra e sem espera.\n\nPonto adiantado demais bate pino. Atrasado demais fica mole, esquenta e bebe. O número está no manual do motor.");
        P("dica_blower", "Dica do Otávio: blower", "Só em V8: +30% desde a marcha lenta. Não combina com turbo.\n\nMuita força pede embreagem boa e engate com respeito.");
        P("dica_pino", "Dica do Guga: bate pino", "Olhe nesta ordem: combustível (motor a etanol não gosta de gasolina), vela (etanol pede vela fria), ponto adiantado, temperatura acima de 108 °C.\n\nE torquímetro na biela. Sempre.");
        P("dica_peso", "Dica da Nanda: peso", "Alívio de peso: -12%, e melhora tudo. Gaiola: +4% na curva, pesa 2%. Freios maiores: +40%.\n\nTroque de marcha perto do fim do giro, antes do corte.");
        P("dica_calor", "Dica do Kiko: temperatura", "Ferve andando: água, bomba, termostato, radiador. Ferve só parado: ventoinha.\n\nAcima de 108 °C o óleo envelhece rápido. 128 empena o cabeçote. 148 funde.");
        P("fim", "O bilhete do mar", "'Hana: fui comprar pão. Volto logo. Desta vez é verdade. — Vovô'");
    }
}
