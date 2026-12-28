using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// A thing that can be wrong with a customer's car. say = how the owner puts it, more = answer to "tell me more", after = if you give it back like that.
public class Fault { /* v4: an order for an upgrade instead of a defect */ public string kit; public string id, say, more, after, sys; public float pay; public int level; public string[] need; public bool dead, quirk; public Func<CarDef, EngineSpec, bool> can; public Action<Car> make; }

public static class Faults
{
    public static readonly List<Fault> All = new List<Fault>(); static readonly Dictionary<string, HashSet<string>> slotsOf = new Dictionary<string, HashSet<string>>(); static Fault last;
    static Slot At(Car c, string id) { return (c.motor ? c.motor[id] : null) ?? c[id]; }
    static void Worn(Car c, string id, float v = .12f) { var s = At(c, id); if (s != null && s.part) { s.part.cond = v; s.part.Refresh(); } }
    static void WornFam(Car c, string fam, float v) { foreach (var a in new Assembly[] { c.motor, c }) foreach (var s in a.slots) if (s.def.fam == fam && s.part) { s.part.cond = v; s.part.Refresh(); } }
    static void Loose(Car c, string id, float k) { var s = At(c, id); if (s != null) s.torque = s.def.nm * k; }
    static void Swap(Car c, Slot s, string tag) { if (s == null || !s.part) return; string id = s.def.fam + "." + s.def.cls + "." + tag; if (!PartDB.Parts.ContainsKey(id)) return; float q = s.torque; var it = s.asm.Remove(s); UnityEngine.Object.DestroyImmediate(it.gameObject); s.asm.Fill(s, PartDB.Parts[id], .85f, q); }
    /// need: slots (or part families) the car must have for this fault to make sense.
    static Fault L(string id, float pay, int lvl, string sys, string need, string say, string more, string after, Action<Car> mk, Func<CarDef, EngineSpec, bool> can = null) { last = new Fault { id = id, pay = pay, level = lvl, sys = sys, need = need == "" ? new string[0] : need.Split(' '), say = say, more = more, after = after, make = mk, can = can }; All.Add(last); return last; }

    static void K(string kit, float pay, string say, string more, string after) { L("kit_" + kit, pay, 2, "kit", "", say, more, after, c => { c.mods.Remove(kit); }, (d, e) => d.kind != Kind.Moto || Car.Mods.First(m => m.id == kit).moto).kit = kit; }
    static Faults()
    {
        // ---- simple
        L("plug1", 90, 0, "plugs", "plug wires", "Na lenta ele treme, como se um cilindro estivesse de folga.", "Treme parado e melhora um pouquinho acelerando. Só um lado do motor parece preguiçoso.", "Continua tremendo!", c => Worn(c, "plug1", .08f));
        L("plugs", 160, 0, "plugs", "plug wires", "Na lenta ele treme que nem liquidificador cheio de açaí.", "As velas? Moço, eu nem sabia que carro tinha vela. Só bolo.", "Ainda treme na lenta!", c => { foreach (var s in c.motor.slots) if (s.def.fam == "plug" && s.def.idx % 2 == 0) { s.part.cond = .1f; s.part.Refresh(); } });
        L("wrongplugs", 170, 1, "plugs", "plug wires", "Meu primo trocou as velas e agora ele bate pino na subida.", "Ele comprou 'as mais baratas que serviam'. Rosqueou, serviu.", "Continua batendo pino, e meu primo continua falando.", c => { foreach (var s in c.motor.slots) if (s.def.fam == "plug" && s.part) Swap(c, s, s.part.def.tag == "cold" ? "hot" : "cold"); });
        L("oil", 130, 0, "oil", "oilpan", "Não troco o óleo desde a Copa. A de 2014.", "Puxei a vareta uma vez. Veio brigadeiro.", "O óleo ainda parece brigadeiro.", c => { c.motor.oil *= .5f; c.motor.oilDirt = .97f; Worn(c, "oilfilter", .15f); });
        L("oilover", 90, 0, "oil", "oilpan", "Completei o óleo até a boca, pra garantir. Agora sai fumaça azul.", "Usei quatro litros. Tinha óleo lá dentro já? Tinha.", "Ainda sai fumaça azul.", c => c.motor.oil = c.motor.spec.oilCap * 1.55f);
        L("oilwrong", 110, 1, "oil", "oilpan", "Pus um óleo fininho, de carro novo, porque era mais caro. Aí a luzinha começou a piscar.", "O moço do posto disse que caro é sempre melhor.", "A luz de óleo ainda pisca.", c => c.motor.oilType = c.motor.spec.oil == "5W30" ? "20W50" : "5W30");
        L("panloose", 140, 0, "oil", "oilpan", "Tem uma pocinha preta na garagem todo dia de manhã.", "É só uma mancha do tamanho de uma pizza. Média. Tá, grande.", "A pizza preta voltou pra garagem.", c => { Loose(c, "oilpan", .3f); c.motor.oil *= .72f; });
        L("filterloose", 95, 0, "oil", "oilfilter", "Trocaram meu filtro de óleo ontem e hoje o motor está babando.", "Foi rapidinho, o rapaz estava com pressa pra almoçar.", "Ainda está babando óleo.", c => { Loose(c, "oilfilter", .15f); c.motor.oil *= .7f; });
        L("belt", 140, 0, "belts", "vbelt", "Ele grita que nem porquinho toda vez que acelero, e uma luz vermelha me dá oi.", "Grita mais de manhã e quando ligo o farol.", "O porquinho voltou!", c => { c.motor.beltTen = .12f; Worn(c, "vbelt", .18f); });
        L("belttight", 100, 0, "belts", "vbelt", "Meu cunhado apertou a correia 'até cantar'. Cantou.", "Dá pra tocar cavaquinho nela.", "A correia ainda está cantando.", c => c.motor.beltTen = .92f);
        L("air", 110, 0, "air", "airfilter", "Ficou fraco e solta fumaça preta. Toda semana eu pego estrada de terra pro sítio.", "O filtro? Que filtro?", "Continua a fumaça preta.", c => Worn(c, "airfilter", .05f));
        L("brakes", 230, 0, "brakes", "brakesF wheel", "Quando eu freio ele grita. Aí eu grito também.", "É ferro com ferro. A rua inteira já sabe que eu cheguei.", "Os freios ainda gritam.", c => Worn(c, "brakesF", .06f));
        L("brakesrear", 190, 0, "brakes", "brakesR wheel", "O freio de mão virou enfeite. Estacionei na ladeira e ele foi passear sozinho.", "Parou na mangueira da vizinha. Ela ganhou manga, eu ganhei bronca.", "O freio de mão continua de enfeite.", c => Worn(c, "brakesR", .05f));
        L("brakefluid", 90, 0, "brakes", "brakesF", "O pedal do freio vai até o chão, tenho que bombear.", "Três bombadas e uma reza.", "Ainda tenho que bombear o freio.", c => c.brakeFluid = .28f);
        L("battery", 120, 0, "electric", "battery", "Toda manhã preciso de dois vizinhos e uma descida pra ele pegar.", "Faz 'tec'. Só 'tec'. E os vizinhos já estão se escondendo.", "Morreu de novo hoje cedo.", c => { Worn(c, "battery", .06f); c.charge = .08f; }).dead = true;
        L("wheels", 100, 0, "chassis", "wheel", "O volante samba a 60 por hora. Meu cunhado trocou os pneus.", "Ele apertou com a mão. Disse que tem mão forte.", "Ainda está sambando!", c => { int k = 0; foreach (var s in c.slots) if (s.def.fam == "wheel" && k++ % 3 == 0) s.torque = s.def.nm * .25f; });
        L("tyres", 240, 0, "chassis", "wheel", "Na chuva ele vira barco. Os pneus estão mais lisos que discurso de político.", "Dá pra ver a cor do ar lá dentro.", "Ainda escorrega.", c => { int k = 0; foreach (var s in c.slots) if (s.def.fam == "wheel" && k++ % 2 == 0) { s.part.cond = .12f; s.part.Refresh(); } });
        L("shocks", 260, 0, "chassis", "shocksF", "Depois de cada buraco ele pula feito barco.", "Minha mãe enjoou indo pra igreja.", "Continua navegando nos buracos.", c => Worn(c, "shocksF", .08f));
        L("shocksrear", 240, 0, "chassis", "shocksR", "A traseira quica nas curvas, parece cabrito.", "Tirei os sacos de cimento de lá. Continua quicando.", "O cabrito continua lá atrás.", c => Worn(c, "shocksR", .08f));
        L("exhaust", 210, 0, "exhaust", "exhaust", "Está tão barulhento que o papagaio do vizinho aprendeu a imitar.", "O papagaio faz melhor.", "O papagaio ainda está treinando.", c => Worn(c, "exhaust", .05f));
        L("filterfuel", 120, 0, "fuel", "fuelline", "Tem cheiro de combustível dentro do carro, bem forte.", "Não, eu não fumo perto. Mais.", "O cheiro de combustível continua.", c => Loose(c, "fuelline", .5f));
        // ---- a bit of thinking
        L("coil", 200, 1, "ignition", "coil", "Morreu na frente da padaria. Gira, gira e nada.", "O motor de arranque gira forte. Tem combustível. Só não acende.", "Morreu de novo.", c => Worn(c, "coil", 0f), (d, e) => !e.efi).dead = true;
        L("wires", 180, 1, "ignition", "wires distributor", "Meu primo lavou o motor e agora ele tosse e cospe FOGO.", "Ele tirou os cabos pra secar. Pôs de volta 'mais ou menos'.", "Ainda cospe fogo.", c => { var w = c.motor.wires; int t = w[1]; w[1] = w[2]; w[2] = t; }, (d, e) => e.n >= 4);
        L("wiresold", 170, 1, "ignition", "wires", "De noite dá pra ver uns raiozinhos azuis no motor. É bonito, mas ele falha.", "Em dia de chuva nem adianta tentar.", "Ainda falha, e os raiozinhos continuam.", c => Worn(c, "wires", .1f));
        L("dist", 260, 1, "ignition", "distributor", "Tem hora que ele anda bem, tem hora que parece que esqueceu como faz.", "Falha em todos os cilindros, sem ordem nenhuma.", "Ainda esquece como anda.", c => Worn(c, "distributor", .12f));
        L("ign", 200, 1, "ignition", "distributor", "Ele bate pino, parece alguém jogando moeda dentro do motor. O moço do posto 'regulou'.", "Ele girou uma peça até o motor 'ficar esperto'.", "Ainda bate pino.", c => c.motor.ign += 11, (d, e) => !e.efi);
        L("ignlate", 190, 1, "ignition", "distributor", "Está fraco, esquenta e bebe. Mexeram no distribuidor.", "Piso até o fundo e ele pensa antes.", "Continua pensando antes de andar.", c => c.motor.ign -= 9, (d, e) => !e.efi);
        L("mix", 180, 1, "fuel", "carb", "Bebe mais que meu tio no Carnaval, e fede a combustível.", "Faz quatro por litro. Descendo.", "Ainda bebe demais.", c => c.motor.mix += 2.25f, (d, e) => !e.efi);
        L("mixlean", 180, 1, "fuel", "carb", "Regularam o carburador pra economizar. Economizou até a força.", "Estala, dá uns soquinhos e esquenta.", "Continua dando soquinho.", c => c.motor.mix = Mathf.Max(0, c.motor.mix - 1.4f), (d, e) => !e.efi);
        L("carbjets", 330, 2, "fuel", "carb", "Comprei um carburador na internet, serviu certinho! Mas ele não anda direito.", "Na caixa veio escrito um combustível. Eu uso o outro. Tem diferença?", "O carburador da internet continua estranho.", c => { var s = c.motor["carb"]; Swap(c, s, s.part.def.tag == "etanol" ? "gasolina" : "etanol"); c.motor.mix = c.motor.spec.mix; }, (d, e) => !e.efi);
        L("intake", 170, 1, "fuel", "intake", "A lenta fica subindo e descendo sozinha, parece que ele está respirando nervoso.", "E dá um chiado, tipo pneu furado.", "Ainda está respirando nervoso.", c => Loose(c, "intake", .28f));
        L("fuelpump", 240, 1, "fuel", "fuelpump", "Pega, anda dois quarteirões e apaga. Todo dia.", "Tem tanque cheio. Eu juro, tenho a nota.", "Apagou de novo no segundo quarteirão.", c => Worn(c, "fuelpump", 0f)).dead = true;
        L("inj", 320, 1, "fuel", "injectors", "Não tem força na subida, um dos pistões está de greve.", "Limpei com 'aditivo milagroso'. Não houve milagre.", "Ainda está de greve.", c => Worn(c, "injectors", .14f), (d, e) => e.efi);
        L("coilpack", 300, 1, "ignition", "coilpack", "Ele falha dos dois lados ao mesmo tempo. Que nem eu na segunda-feira.", "A luzinha amarela do motor acendeu. Eu pus fita isolante em cima.", "Ainda falha em dupla.", c => Worn(c, "coilpack", .12f), (d, e) => e.efi);
        L("sensor", 230, 1, "ignition", "sensor", "Gira forte, tem gasolina, e não pega nem com simpatia.", "O carro é moderno, tem computador. Acho que o computador está cego.", "Continua sem pegar.", c => Worn(c, "sensor", 0f), (d, e) => e.efi).dead = true;
        L("hose", 190, 1, "cooling", "hoses", "Ponho água todo dia e tem uma poça rosa na garagem.", "A mangueira está mais remendada que calça de festa junina.", "A poça voltou.", c => { Loose(c, "hoses", .1f); Worn(c, "hoses", .2f); c.motor.coolant *= .3f; }, (d, e) => e.water);
        L("thermo", 210, 1, "cooling", "thermostat", "O ponteiro vai pro vermelho no segundo semáforo. E a água está no nível!", "O radiador fica frio e o motor ferve. Pode isso?", "Continua fervendo.", c => Worn(c, "thermostat", .1f), (d, e) => e.water);
        L("fan", 220, 1, "cooling", "fan", "Na estrada vai bem, mas ferve na fila da escola.", "É só parar que ele começa a cozinhar.", "Ferveu de novo na fila da escola.", c => Worn(c, "fan", .02f), (d, e) => e.water);
        L("waterpump", 290, 1, "cooling", "waterpump", "Esquenta sempre, parado ou andando, e pinga na frente do motor.", "E faz um 'rrrr' na frente, tipo gato rouco.", "O gato rouco voltou.", c => { Worn(c, "waterpump", .08f); c.motor.coolant *= .6f; }, (d, e) => e.water);
        L("radiator", 340, 1, "cooling", "radiator", "Uma pedra acertou a frente na estrada. Agora solta vapor que nem feijoada.", "Dá pra fazer café na grade.", "Ainda solta vapor.", c => { Worn(c, "radiator", .1f); c.motor.coolant *= .4f; }, (d, e) => e.water);
        L("cooler", 420, 2, "cooling", "oilcooler", "Cheira a quente em toda subida e a luz do óleo pisca quando paro.", "Motor a ar, sabe? Quem esfria ele é o óleo e a fé.", "Está se cozinhando de novo.", c => Worn(c, "oilcooler", .02f), (d, e) => !e.water);
        L("shroud", 400, 1, "cooling", "fanshroud", "Desde a última revisão ele cozinha. Sobrou uma chapa grande no porta-malas.", "A chapa está meio amassada. Eu usei de bandeja.", "Continua cozinhando.", c => Worn(c, "fanshroud", .06f), (d, e) => !e.water);
        L("alt", 300, 1, "electric", "alternator", "O farol vai ficando fraquinho, fraquinho, bem romântico. Aí morre.", "Troquei a bateria e durou uma semana.", "O farol está sumindo de novo.", c => { Worn(c, "alternator", 0f); c.charge = .2f; });
        L("altloose", 130, 1, "electric", "alternator", "Tem um 'nhec-nhec' na frente e a luz da bateria pisca nos buracos.", "Se eu seguro com a mão ele para. Não recomendo.", "O nhec-nhec continua.", c => { Loose(c, "alternator", .2f); c.motor.beltTen = .2f; });
        L("starter", 280, 1, "electric", "starter", "Viro a chave: CLONC. Chuto o motor: pega. Meu pé está doendo.", "Tem que chutar do lado certo. Eu já sei o lugar.", "CLONC de novo.", c => Worn(c, "starter", .05f));
        L("manifold", 180, 1, "exhaust", "exmanifold", "Virou trator. E tem um cheirinho de queimado perto do motor.", "Faz 'pá-pá-pá' quando está frio.", "O trator continua.", c => Loose(c, "exmanifold", .3f));
        L("valvecover", 120, 1, "head", "valvecover", "Pinga óleo no coletor e sobe uma fumacinha no semáforo. Todo mundo olha.", "Minha filha apertou a tampa. Ela tem seis anos.", "Ainda sobe fumacinha no semáforo.", c => { Loose(c, c.motor["valvecover"] != null ? "valvecover" : "valvecoverL", .15f); c.motor.oil *= .74f; });
        // ---- serious
        L("clutch", 620, 2, "clutch", "clutch gearbox", "O motor grita e o carro vai passear. E cheira a cabelo queimado.", "Na subida da igreja uma senhora me ultrapassou. A pé.", "Ainda patina.", c => Worn(c, "clutch", .1f));
        L("gearbox", 1350, 2, "clutch", "gearbox", "A segunda marcha só entra se eu pedir por favor. E em voz alta.", "Uiva na terceira. Lobisomem mesmo.", "Ainda uiva.", c => Worn(c, "gearbox", .2f));
        L("timing", 480, 2, "timing", "timingbelt", "Trocaram a correia e desde então ele tem a força de um hamster.", "Anda. Tecnicamente anda.", "Hamster. Ainda.", c => c.motor.camTeeth = Random.value < .5f ? 1 : -1, (d, e) => e.cam == "belt");
        L("timingold", 560, 2, "timing", "timingbelt tensioner", "A correia dentada venceu faz... quatro anos. Ela está com barulho de tapinha.", "'Tap, tap, tap.' Como se quisesse me avisar de alguma coisa.", "Continua o tapinha.", c => { Worn(c, "timingbelt", .16f); Loose(c, "tensioner", .3f); }, (d, e) => e.cam == "belt");
        L("gasket", 850, 2, "head", "headgasket", "Fumaça branca, cheiro doce, e a água some sem deixar poça.", "A tampinha do óleo está com maionese dentro.", "A fumaça branca voltou.", c => { Worn(c, "headgasket", .1f); c.motor.coolant *= .5f; });
        L("headloose", 420, 2, "head", "head", "Refizeram o cabeçote e ficou um 'psss, psss' cansado.", "O rapaz não tinha torquímetro. Disse que ele 'é' o torquímetro.", "Psss. Ainda.", c => { foreach (var s in c.motor.slots) if (s.def.fam == "head") s.torque = s.def.nm * .5f; });
        L("knock", 1500, 3, "bottom", "rodbearing", "Tem um toc-toc-toc grave que acompanha o acelerador. Meu marido mandou aumentar o rádio.", "Já está no volume vinte e dois.", "TOC-TOC-TOC.", c => Worn(c, "rodbearing", .1f));
        L("mains", 1650, 3, "bottom", "mainbearing", "É um ronco fundo, lá de baixo, e a luz do óleo acende na lenta.", "Parece trovão longe. Mas é o meu carro perto.", "O trovão continua.", c => { Worn(c, "mainbearing", .1f); });
        L("piston", 1700, 3, "bottom", "piston", "Deixa uma nuvem azul. A vizinhança me chama de fumacê.", "Um litro de óleo por semana. Já tenho desconto no posto.", "Ainda sou o fumacê.", c => { Worn(c, "piston1", .1f); Worn(c, "piston2", .14f); });
        L("head", 2100, 3, "head", "head", "Continuei andando com o ponteiro no vermelho. Só 40 quilômetros! Agora não tem força.", "Eu achei que vermelho era a cor dele.", "Sem força nenhuma.", c => { foreach (var s in c.motor.slots) if (s.def.fam == "head") Worn(c, s.def.id, .15f); });
        // ---- not broken at all: the owner wants more
        K("escape", 260, "Quero que ele ronque bonito. Escape esportivo, dá para fazer?", "Bonito, não escandaloso. Tá, um pouco escandaloso.", "Continua com voz de liquidificador."); K("weber", 480, "Quero fôlego: admissão nova, bem acertada.", "Li que respirar melhor é metade da potência. Quero as duas metades.", "Não senti diferença nenhuma na subida."); K("turbo", 1100, "Quero turbo. Pronto, falei.", "Eu sei que esquenta, eu sei que é perigoso, eu sei que é caro. Quero turbo.", "Cadê o tchiu? Eu pedi o tchiu."); K("intercooler", 520, "E um intercooler, por favor. Ar quente é ar preguiçoso.", "O turbo dele sua. Eu suo junto.", "Continua quente que nem chapa de pastel."); K("suspensao", 420, "Baixa e firme. Quero suspensão esportiva.", "Minha rua tem três lombadas. Eu aceito o destino.", "Ainda inclina que nem barco."); K("freios", 380, "Ele anda mais do que freia. Quero freio maior.", "Ontem eu parei com o pé e com a fé.", "Continuo parando com a fé."); K("nitro", 620, "Quero uma garrafinha de nitro. Para emergência.", "Emergência é quando o cara do lado olha para mim no semáforo.", "Cadê o botão da emergência?"); K("aerofolio", 200, "Quero um aerofólio. É pela aerodinâmica. Juro.", "Tá bom, é pela foto.", "A traseira continua pelada."); K("leve", 300, "Quero ele mais leve. Pode tirar o que não precisa.", "O banco de trás só leva a minha sogra.", "Ele continua pesado. E a sogra também.");
        K("pneus", 280, "Pneu macio, daqueles que grudam.", "Quero sentir a curva, não rezar por ela.", "Continua cantando pneu em curva de padaria.");
        // ---- strange ones: nothing is worn, something does not belong there
        foreach (var q in Quirk.Kinds) { L(q.id, q.pay, 0, "", q.need, q.say, q.more, q.after, c => { }).quirk = true; }
    }
    public static Fault Get(string id) { return All.Find(f => f.id == id); }
    static HashSet<string> SlotsOf(CarDef d) { HashSet<string> h; if (slotsOf.TryGetValue(d.id + d.engine, out h)) return h; h = new HashSet<string>(); foreach (var s in PartDB.Engines[d.engine].slots.Concat(PartDB.CarSlots(d))) { h.Add(s.id); h.Add(s.fam); } return slotsOf[d.id + d.engine] = h; }
    public static bool Fits(Fault f, CarDef d) { if (f == null) return false; var h = SlotsOf(d); return f.need.All(h.Contains) && (f.can == null || f.can(d, PartDB.Engines[d.engine])); }
    /// Applies the faults and notes which slots went bad, for the bill.
    public static void Make(Car c, Job j)
    {
        foreach (var id in j.faults) { var f = Get(id); if (f != null) f.make(c); } var bad = new List<string>(); foreach (var a in new Assembly[] { c.motor, c }) foreach (var s in a.slots) if (s.part && (s.part.cond < .3f || !s.RightTag)) bad.Add(s.def.id); j.bad = bad.ToArray();
    }
    /// Is this fault still there?
    public static bool Still(Fault f, Car c, Job j)
    {
        if (f.kit != null) return !c.Mod(f.kit); if (f.quirk) return !j.quirkDone; var m = c.motor; if (!m) return true; var bad = c.Faults(); if (bad.Count == 0) return false; foreach (var n in f.need) foreach (var a in new Assembly[] { m, c }) foreach (var s in a.slots) if ((s.def.id == n || s.def.fam == n) && (!s.part || s.part.cond < .3f || !s.Tight || !s.RightTag)) return true;
        switch (f.id) { case "wires": for (int i = 0; i < m.spec.n; i++) if (m.wires[i] != m.spec.firing[i]) return true; return false; case "ign": case "ignlate": return Mathf.Abs(m.ign - m.spec.ign) > 2.6f; case "mix": case "mixlean": return Mathf.Abs(m.mix - m.spec.mix) > .6f; case "timing": return m.camTeeth != 0; case "belttight": case "belt": return m.beltTen < .3f || m.beltTen > .72f; case "oil": case "oilover": return m.oil > m.spec.oilCap * 1.3f || m.oil < m.spec.oilCap * .75f || m.oilDirt > .75f; case "oilwrong": return m.oilType != m.spec.oil; case "brakefluid": return c.brakeFluid < .6f; } return false;
    }
}

/// Harmless mysteries hiding in a car. The object can be found, looked at and taken out.
public class Quirk : MonoBehaviour
{
    public class K { public string id, need, say, more, after, look, take, found; public float pay; }
    public static readonly K[] Kinds = {
        new K { id = "goiaba", pay = 120, need = "exhaust", say = "Ele perdeu a força do nada e assobia. Fiu-fiu. Os cachorros vêm atrás.", more = "Estacionei embaixo de uma goiabeira. Isso importa?", after = "Fiu-fiu. Ainda.", look = "[E] Olhar dentro do escapamento", take = "[E] Puxar a... goiaba?!", found = "Era uma goiaba. Madura. Inteira. Dentro do escapamento." },
        new K { id = "gato", pay = 110, need = "battery", say = "O motor está miando. Eu sei como isso soa.", more = "Mia só de manhã, quando está frio lá fora e quentinho lá dentro.", after = "Miau. O motor ainda mia.", look = "[E] Tem dois olhos olhando pra você", take = "[E] Chamar: psss, psss", found = "Um gatinho laranja sai, se espreguiça e vai embora como se fosse o dono do carro." },
        new K { id = "moeda", pay = 90, need = "wheel", say = "Tem um tlim-tlim-tlim numa roda, igual carnê de loja caindo da escada.", more = "Aumenta com a velocidade. Já rezei, já lavei.", after = "Tlim-tlim-tlim.", look = "[E] Tem algo preso na roda", take = "[E] Tirar da calota", found = "Uma moeda de um cruzeiro de 1978 e um grampo de cabelo. O mistério tinha troco." },
        new K { id = "perereca", pay = 100, need = "battery", say = "Abri o capô e ALGO PULOU DE VOLTA PRA DENTRO.", more = "É verde. Tem opinião.", after = "Ela ainda mora lá.", look = "[E] Algo verde está te julgando", take = "[E] Convidar a perereca a sair", found = "A perereca saiu no seu tempo e foi direto pra planta do escritório. Agora ela mora aqui." } };
    static K Of(string id) { return System.Array.Find(Kinds, k => k.id == id); }
    public static bool Is(string id) { return Of(id) != null; }
    public static void Attach(Car c, Job j)
    {
        if (j.quirkDone) return; foreach (var id in j.faults)
        {
            var k = Of(id); if (k == null || !c) continue; float back = -c.def.len / 2; Vector3 p = id == "goiaba" ? new Vector3(c.def.rear ? -.2f : .38f, .24f, back - .08f) : id == "moeda" ? c["wheelFL"] != null ? c["wheelFL"].anchor.localPosition + new Vector3(-.16f, 0, 0) : new Vector3(-.2f, .3f, c.def.wb / 2) : c.transform.InverseTransformPoint(c.bay.TransformPoint(new Vector3(-.22f, .5f, -.05f)));
            var g = Kit.Node(c.transform, p, "quirk_" + id); g.layer = 11; var b = g.AddComponent<SphereCollider>(); b.radius = .16f; b.isTrigger = true; var t = g.transform; bool seen = false; g.AddComponent<Quirk>();
            if (id == "goiaba") { Kit.Ball(t, Vector3.zero, Vector3.one * .075f, Kit.Mat(Kit.Hex("9fbf3a"), .4f)); Kit.Ball(t, new Vector3(0, .01f, -.028f), Vector3.one * .03f, Kit.Mat(Kit.Hex("ff8a9a"), .4f)); }
            else if (id == "gato") { var o = Kit.Mat(Kit.Hex("e8963a"), .1f); Kit.Ball(t, Vector3.zero, new Vector3(.2f, .13f, .24f), o); Kit.Ball(t, new Vector3(0, .09f, .11f), new Vector3(.12f, .11f, .11f), o); foreach (var s in new[] { -1f, 1f }) { Kit.Cone(t, new Vector3(s * .035f, .155f, .11f), .025f, .002f, .045f, o); Kit.Ball(t, new Vector3(s * .028f, .1f, .162f), Vector3.one * .02f, Kit.Glow(Kit.Hex("b8ff5a"), 1.4f)); } Kit.Torus(t, new Vector3(.03f, -.03f, -.05f), .11f, .017f, o); }
            else if (id == "perereca") { Perch(c, t); Frog.On(t).car = c; b.center = Vector3.up * .06f; b.radius = .2f; }
            else { Kit.Cyl(t, Vector3.zero, .022f, .004f, Kit.Mat(Kit.Hex("c9a94a"), .8f, .9f), new Vector3(0, 0, 90)); Kit.Pipe(t, new[] { new Vector3(-.01f, .02f, 0), new Vector3(-.01f, -.02f, .015f), new Vector3(-.01f, .015f, .02f) }, .002f, Kit.Mat(Color.black, .6f)); }
            var z = g.AddComponent<Zone>(); z.prompt = () => (id == "gato" || id == "perereca") && !c.BayOpen ? null : seen ? k.take : k.look; z.use = pl => { if (!seen) { seen = true; Sfx.Play(id == "gato" ? "spin" : "talk"); return; } j.quirkDone = true; Game.I.Say(k.found, UI.Yellow); Sfx.Play("win", .7f); StoryBus.Fire("quirk:" + id); Destroy(g); }; z.hold = (pl, dt) => { };
        }
    }
    /// On top of the battery (that is what she guards), or on the highest thing in the bay when the battery is out: always in plain sight.
    public static void Perch(Car c, Transform t)
    {
        var q = c["battery"]; Bounds best = default(Bounds); if (q != null && q.part && q.part.Vis) { foreach (var r in q.part.Vis.GetComponentsInChildren<MeshRenderer>()) if (best.size == Vector3.zero) best = r.bounds; else best.Encapsulate(r.bounds); } else if (c.motor) foreach (var a in c.motor.slots) if (a.part && a.part.Vis && (a.def.fam == "airfilter" || a.def.fam == "valvecover" || a.def.fam == "fanshroud")) foreach (var r in a.part.Vis.GetComponentsInChildren<MeshRenderer>()) if (r.bounds.max.y > best.max.y || best.size == Vector3.zero) best = r.bounds;
        if (best.size != Vector3.zero) t.position = new Vector3(best.center.x, best.max.y - .004f, best.center.z); t.rotation = c.transform.rotation * Quaternion.Euler(0, c.def.rear ? 160 : -20, 0);
    }
}

/// A tree frog with an opinion: blinks, breathes, turns to whoever looks and croaks now and then.
public class Frog : MonoBehaviour
{
    public Car car; float seat; Transform body, throat, lidL, lidR; float t, blink, croak = 1.5f, puff;
    public static Frog On(Transform p)
    {
        var f = p.gameObject.AddComponent<Frog>(); var b = f.body = Kit.Node(p, Vector3.zero, "ra").transform; b.localScale = Vector3.one * 1.35f; var g = Kit.Mat(Kit.Hex("46b83e"), .78f); var d = Kit.Mat(Kit.Hex("2f8f34"), .75f); var w = Kit.Mat(Kit.Hex("f2f3c9"), .6f); var o = Kit.Mat(Kit.Hex("ff8a2a"), .6f); var k = Kit.Mat(Color.black, .95f);
        Kit.Ball(b, new Vector3(0, .034f, -.012f), new Vector3(.082f, .056f, .105f), g); Kit.Ball(b, new Vector3(0, .045f, .036f), new Vector3(.078f, .046f, .062f), g); Kit.Ball(b, new Vector3(0, .026f, .008f), new Vector3(.070f, .042f, .096f), w); f.throat = Kit.Ball(b, new Vector3(0, .030f, .046f), new Vector3(.056f, .032f, .036f), w).transform; Kit.Box(b, new Vector3(0, .0375f, .0665f), new Vector3(.044f, .0016f, .004f), Kit.Mat(Kit.Hex("1f5f25"), .3f), false);
        foreach (var s in new[] { -1f, 1f })
        {
            Kit.Ball(b, new Vector3(s * .029f, .066f, .040f), Vector3.one * .031f, g); Kit.Ball(b, new Vector3(s * .035f, .067f, .045f), Vector3.one * .025f, Kit.Mat(Kit.Hex("ffb52e"), .95f)); Kit.Ball(b, new Vector3(s * .0445f, .067f, .049f), new Vector3(.006f, .017f, .011f), k); var lid = Kit.Ball(b, new Vector3(s * .034f, .069f, .044f), Vector3.one * .0285f, d).transform; if (s < 0) f.lidL = lid; else f.lidR = lid;
            Kit.Ball(b, new Vector3(s * .048f, .024f, -.030f), new Vector3(.034f, .040f, .072f), g, null).transform.localRotation = Quaternion.Euler(0, s * 18, 0); Kit.Ball(b, new Vector3(s * .058f, .010f, -.002f), new Vector3(.020f, .016f, .058f), d).transform.localRotation = Quaternion.Euler(0, s * -14, 0); Kit.Ball(b, new Vector3(s * .040f, .018f, .036f), new Vector3(.017f, .034f, .019f), g).transform.localRotation = Quaternion.Euler(-18, 0, s * 20);
            for (int i = -1; i < 2; i++) { Kit.Ball(b, new Vector3(s * (.046f + i * .009f), .004f, .052f - Mathf.Abs(i) * .004f), new Vector3(.009f, .006f, .012f), o); Kit.Ball(b, new Vector3(s * (.064f + i * .010f), .004f, .028f - Mathf.Abs(i) * .004f), new Vector3(.010f, .006f, .014f), o); }
        } return f;
    }
    void Update()
    {
        var p = Game.I ? Game.I.player : null; if (!p || !p.cam) return; var to = p.cam.transform.position - transform.position; if (to.sqrMagnitude > 64) return; float dt = Time.deltaTime; t += dt; if ((seat -= dt) < 0) { seat = .5f; var was = transform.position; Quirk.Perch(car, transform); if ((was - transform.position).sqrMagnitude > .0004f) { puff = 1; Sfx.At("croak", transform.position, .7f, 1.2f); } } if ((blink -= dt) < -.13f) blink = Random.Range(1.6f, 4.5f); float shut = blink < 0 ? 1 : .0f; foreach (var l in new[] { lidL, lidR }) if (l) l.localScale = Vector3.one * .0285f * (shut > 0 ? 1.02f : .2f);
        if ((croak -= dt) < 0) { croak = Random.Range(3.5f, 8f); puff = 1; Sfx.At("croak", transform.position, .8f, Random.Range(.94f, 1.08f)); } puff = Mathf.MoveTowards(puff, 0, dt * 1.4f); throat.localScale = new Vector3(.056f, .032f, .036f) * (1 + puff * .55f + .05f * Mathf.Sin(t * 5)); body.localPosition = Vector3.up * .0012f * Mathf.Sin(t * 5); to.y = 0; if (to.sqrMagnitude > .04f) body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(to), dt * 1.6f);
    }
}
