using System.Collections.Generic;

/// Papers kept in the notebook.
public class Paper { public string id, title, text; }
public static class Papers_
{
    static readonly List<Paper> all = new List<Paper>(); static void P(string id, string title, string text) { all.Add(new Paper { id = id, title = title, text = text }); } public static Paper Get(string id) { return all.Find(p => p.id == id); }
    static Papers_()
    {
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
        P("fim", "O bilhete do mar", "'Hana: fui comprar pão. Volto logo. Desta vez é verdade. — Vovô'");
    }
}
