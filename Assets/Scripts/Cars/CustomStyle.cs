using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

/// One sticker on the livery: placed on a face of the car (0 left, 1 right, 2 top, 3 front, 4 back) in metres (x to the right, y up, as the viewer of that face sees it).
public class Stamp
{
    public string kind = "i:favorite", c1 = "ff6fa8", c2 = "ffffff", text = ""; public int face; public float x, y, size = .3f, rot, alpha = 1; public bool flip, mirror, edge = true;
    public Stamp Copy() { return (Stamp)MemberwiseClone(); }
}

/// The look of one vehicle: key -> value ("" = as it left the factory) plus the stickers. Everything the booth can do is in here; Cars/CustomCar.cs shows it.
public class Style
{
    readonly SortedDictionary<string, string> d = new SortedDictionary<string, string>(StringComparer.Ordinal); public readonly List<Stamp> stamps = new List<Stamp>(); static readonly CultureInfo I = CultureInfo.InvariantCulture;
    public string this[string k] { get { string v; return d.TryGetValue(k, out v) ? v : ""; } set { if (string.IsNullOrEmpty(value)) d.Remove(k); else d[k] = value; } }
    public bool Has(string k) { return d.ContainsKey(k); } public IEnumerable<string> Keys { get { return d.Keys; } } public bool Empty { get { return d.Count == 0 && stamps.Count == 0; } }
    public float F(string k, float def) { string v; float f; return d.TryGetValue(k, out v) && float.TryParse(v, NumberStyles.Float, I, out f) ? f : def; } public void F_(string k, float v) { d[k] = v.ToString("0.###", I); }
    public Color C(string k, string def) { string v; return Kit.Hex(d.TryGetValue(k, out v) ? v : def); }
    /// Colour as a shader value: a = 1 when it was chosen, 0 when not.
    public Color Z(string k) { string v; if (!d.TryGetValue(k, out v)) return Color.clear; return Kit.Hex(v); }
    public string Text
    {
        get { var b = new StringBuilder(); foreach (var k in d) b.Append(k.Key).Append('=').Append(Esc(k.Value)).Append('\n'); foreach (var s in stamps) b.Append("*").Append(string.Join("|", s.kind, s.c1, s.c2, Esc(s.text), s.face.ToString(), s.x.ToString("0.###", I), s.y.ToString("0.###", I), s.size.ToString("0.###", I), s.rot.ToString("0.#", I), (s.flip ? "f" : "") + (s.mirror ? "m" : "") + (s.edge ? "e" : ""), s.alpha.ToString("0.##", I))).Append('\n'); return b.ToString(); }
        set
        {
            d.Clear(); stamps.Clear(); if (string.IsNullOrEmpty(value)) return; foreach (var l in value.Split('\n'))
            {
                if (l.Length < 2) continue; if (l[0] == '*') { var q = l.Substring(1).Split('|'); if (q.Length < 10) continue; try { stamps.Add(new Stamp { kind = q[0], c1 = q[1], c2 = q[2], text = q[3], face = Mathf.Clamp(int.Parse(q[4], I), 0, 4), x = float.Parse(q[5], I), y = float.Parse(q[6], I), size = float.Parse(q[7], I), rot = float.Parse(q[8], I), flip = q[9].Contains("f"), mirror = q[9].Contains("m"), edge = q[9].Contains("e"), alpha = q.Length > 10 ? Mathf.Clamp(float.Parse(q[10], I), .1f, 1) : 1 }); } catch (FormatException) { } continue; }
                int e = l.IndexOf('='); if (e > 0) d[l.Substring(0, e)] = l.Substring(e + 1);
            }
        }
    }
    /// Is this girl (null = any) on the car as a movable sticker of at least this size?
    public bool HasGirl(string id, float size) { return stamps.Any(p => (p.kind[0] == 'a' || p.kind[0] == 'p' || p.kind[0] == 'g') && p.size >= size && (id == null || p.kind.Substring(2).Split('+')[0] == id)); }
    static string Esc(string s) { return (s ?? "").Replace('|', '/').Replace('\n', ' ').Replace('\r', ' '); }
    public Style() { } public Style(string t) { Text = t; } public Style Clone() { return new Style(Text); }
    public Color Neon { get { return C("neon", "ff4fa8"); } }

    // ---------------------------------------------------------------- what can be chosen
    public class Val { public string v, name, note, look; public float price; }
    public class Opt { public string key, name, cat, note, need; public char kind; public float price, a, b, def; public string unit = ""; public Val[] vals; public Func<Car, bool> fits; public bool paint; }
    public static readonly string[] Cats = { "Pintura", "Faixas", "Adesivos", "Rodas", "Carroceria", "Luz e vidro", "Interior", "Meus visuais" }, CatIcons = { "format_paint", "format_color_fill", "auto_awesome", "trip_origin", "directions_car", "lightbulb", "airline_seat_recline_normal", "favorite" };
    const string Mine = "rodas:x:palito,x:orbital,x:gaucha,x:cruz,x:turbina,x:raiada,x:calota,x:ferro,x:split,x:dez,x:flor,x:pata,x:shuriken,x:floco"; static List<Opt> all; public static List<Opt> All { get { if (all == null) Make(); return all; } } public static Opt Of(string key) { return All.Find(o => o.key == key); }
    static string cat; static readonly Func<Car, bool> AnyCar = c => true, Four = c => !c.Moto, Bike = c => c.Moto, NoVan = c => !c.Moto && c.def.kind != Kind.Van, Van = c => c.def.kind == Kind.Van;
    static Val V(string v, string name, float price, string note = "", string look = null) { return new Val { v = v, name = name, price = price, note = note, look = look }; }
    static Opt L(string key, string name, Func<Car, bool> fits, params Val[] v) { var l = v.ToList(); l.Insert(0, V("", "De fábrica", 0)); var o = new Opt { key = key, name = name, cat = cat, kind = 'l', vals = l.ToArray(), fits = fits }; all.Add(o); return o; }
    static Opt C_(string key, string name, float price, Func<Car, bool> fits, string need = null) { var o = new Opt { key = key, name = name, cat = cat, kind = 'c', price = price, fits = fits, need = need }; all.Add(o); return o; }
    static Opt S(string key, string name, float price, float a, float b, float def, string unit, Func<Car, bool> fits, string need = null) { var o = new Opt { key = key, name = name, cat = cat, kind = 's', price = price, a = a, b = b, def = def, unit = unit, fits = fits, need = need }; all.Add(o); return o; }
    static Opt T(string key, string name, float price, int max, Func<Car, bool> fits, string note = "") { var o = new Opt { key = key, name = name, cat = cat, kind = 't', price = price, b = max, fits = fits, note = note }; all.Add(o); return o; }
    /// Factory colours everybody in Brazil has seen in a car park.
    public static readonly string[] Factory = { "f4f2ea|Branco Paina", "e8e2cf|Bege Alabastro", "c9ccd0|Prata Lunar", "7d8288|Cinza Grafite", "17171a|Preto Ninja", "c9302c|Vermelho Rubi", "8f1d22|Vermelho Montana", "7a2340|Vinho Bordô", "f07818|Laranja Boreal", "f2b62a|Amarelo Ouro", "f3d23c|Amarelo Java", "b9a26a|Dourado Safári", "6a4a30|Marrom Barroco", "7f8f3a|Verde Abacate", "2f7d4f|Verde Folha", "1f4a34|Verde Amazonas", "7fb8a4|Verde Hippie", "7fc6d6|Azul Pavão", "2c6fb0|Azul Copacabana", "26406e|Azul Netuno", "8a6fd0|Roxo Ametista", "ff7fb5|Rosa-choque", "ffc2dc|Rosa Bebê", "38d0c0|Turquesa" };
    /// "" = no colour of this name.
    public static string NameOf(Color c) { string best = ""; float bd = .02f; foreach (var f in Factory) { var k = Kit.Hex(f.Substring(0, 6)); float e = (k.r - c.r) * (k.r - c.r) + (k.g - c.g) * (k.g - c.g) + (k.b - c.b) * (k.b - c.b); if (e < bd) { bd = e; best = f.Substring(7); } } return best; }
    static void Make()
    {
        all = new List<Opt>();
        cat = "Pintura"; C_("col", "Cor da lataria", 650, AnyCar);
        L("fin", "Acabamento", AnyCar, V("brilho", "Brilho puro", 120, "Verniz duplo, zero purpurina."), V("acet", "Acetinado", 260, "Brilha baixinho, tipo pétala."), V("fosco", "Fosco", 340, "Não reflete nada. Nem conselho."), V("metal", "Metálico", 300, "Grão grosso de alumínio."), V("perola", "Perolado", 520, "Outra cor aparece no contorno."), V("camaleao", "Camaleão", 980, "Muda de cor conforme você anda em volta."), V("cromo", "Cromado", 1650, "Um espelho com placa."));
        C_("flip", "Segunda cor do efeito", 0, AnyCar, "fin:perola,camaleao"); L("two", "Saia e blusa", AnyCar, V("1", "Reta", 420), V("2", "V da Kombi", 560), V("3", "Diagonal", 460), V("4", "Degradê", 620), V("7", "Onda", 520), V("5", "Traseira", 480), V("6", "Frente", 480));
        C_("c.two", "Cor de baixo", 0, AnyCar, "two"); S("twoh", "Altura da divisão", 0, .25f, 1.35f, .72f, "m", AnyCar, "two"); C_("c.fil", "Filete na divisão", 90, AnyCar, "two");
        C_("c.teto", "Teto", 240, Four); C_("c.capo", "Capô", 220, Four); C_("c.tampa", "Tampa traseira", 220, Four); C_("c.portas", "Portas", 260, Four); C_("c.esp", "Retrovisores", 70, Four); C_("c.seg", "Segunda cor de fábrica", 160, AnyCar);
        C_("c.para", "Para-choques", 190, Four); C_("c.crom", "Cromados e frisos", 260, AnyCar); S("cromb", "Brilho dos frisos", 0, .2f, .95f, .85f, "", AnyCar, "c.crom"); foreach (var o in all) o.paint = true;
        cat = "Faixas"; L("fx", "Faixas", AnyCar, V("dupla", "Duplas de corrida", 260), V("central", "Central larga", 220), V("lado", "Deslocada", 240), V("trio", "Trio de rali", 320), V("gti", "Filete na cintura", 140), V("baixa", "Lateral baixa", 220), V("ss", "Capô escuro SS", 360), V("hockey", "Taco de hóquei", 280), V("anos70", "Arco-íris anos 70", 390), V("raio", "Raio", 340), V("golfo", "Banda cruzada", 380), V("pontos", "Pontinhos que somem", 330), V("fita", "Fita de presente", 300, "Com laço e tudo."));
        C_("c.f1", "Cor da faixa", 0, AnyCar, "fx"); C_("c.f2", "Segunda cor", 0, AnyCar, "fx"); C_("c.f3", "Terceira cor", 0, AnyCar, "fx"); S("fxw", "Largura", 0, .5f, 1.8f, 1, "x", AnyCar, "fx");
        L("chama", "Chamas", AnyCar, V("1", "Clássicas", 480), V("2", "Fogo fino", 460), V("3", "Tribal", 520), V("4", "Chamas no capô", 540)); C_("c.ch1", "Cor de fora", 0, AnyCar, "chama"); C_("c.ch2", "Cor de dentro", 0, AnyCar, "chama");
        L("xad", "Xadrez", AnyCar, V("barra", "Barra lateral", 220), V("fim", "Traseira que desfaz", 320), V("teto", "Teto", 260), V("capo", "Meio capô", 240)); C_("c.xad", "Cor do xadrez", 0, AnyCar, "xad");
        T("num", "Número de corrida", 120, 3, AnyCar); L("numst", "Estilo do número", AnyCar, V("quadro", "Placa quadrada", 0), V("seco", "Só o número", 0), V("neon", "Contorno grosso", 0)).need = "num"; C_("c.num", "Cor do número", 0, AnyCar, "num"); C_("c.numb", "Fundo do número", 0, AnyCar, "num");
        T("nome", "Letreiro na lateral", 280, 26, AnyCar, "Nome da loja, da banda, do gato."); T("nome2", "Linha de baixo", 60, 34, AnyCar, "Telefone, horário, juras de amor."); L("nomest", "Letra", AnyCar, V("mao", "Pincel", 0), V("fina", "Condensada", 0), V("fofa", "Redondinha", 0)).need = "nome"; C_("c.nome", "Cor do letreiro", 0, AnyCar, "nome"); C_("c.nomeb", "Contorno do letreiro", 0, AnyCar, "nome"); S("nomes", "Tamanho do letreiro", 0, .5f, 1.6f, 1, "x", AnyCar, "nome");
        C_("adesivo", "", 0, c => false); L("itlay", "Lugar da arte", Four, V("lado", "Lateral inteira", 900), V("tras", "Lateral de trás", 620)).need = "adesivo"; C_("c.ita", "Fundo da arte", 0, Four, "itlay"); T("placa", "Texto da placa", 90, 8, AnyCar, "Até 8 letras. A lei finge que não viu."); T("banner", "Faixa do para-brisa", 130, 20, Four); C_("c.ban", "Cor da faixa do vidro", 0, Four, "banner"); C_("c.bant", "Cor da letra do vidro", 0, Four, "banner");
        cat = "Rodas"; L("rodas", "Modelo", Four, V("rimstar", "Estrela", 1800), V("rimmesh", "Tela", 2600), V("rimheart", "Coração", 2200), V("rimdeep", "Fundo de panela", 1900), V("x:palito", "Palito", 1500), V("x:orbital", "Orbital", 1700), V("x:gaucha", "Gaúcha", 1400), V("x:cruz", "Cruz de malta", 1650), V("x:turbina", "Turbina", 2100), V("x:raiada", "Raiada", 2300), V("x:calota", "Calota lua", 780), V("x:ferro", "Ferro de furo", 520), V("x:split", "Três peças", 3200), V("x:dez", "Dez dedos", 1750), V("x:flor", "Flor", 2150), V("x:pata", "Patinha", 2250), V("x:shuriken", "Shuriken", 1980), V("x:floco", "Floco de neve", 2400));
        C_("c.roda", "Cor da roda", 160, AnyCar); C_("c.aba", "Cor da aba", 120, Four, Mine); S("aro", "Aro", 380, .58f, .80f, .67f, "", Four, Mine); S("tala", "Tala", 260, .75f, 1.4f, 1, "x", Four, Mine); L("banda", "Lateral do pneu", AnyCar, V("branca", "Faixa branca", 220), V("larga", "Banda larga anos 50", 260), V("fina", "Risco fino", 160), V("letra", "Letras pintadas", 280)); C_("c.banda", "Cor da lateral", 0, AnyCar, "banda");
        S("altf", "Altura da frente", 320, -.08f, .06f, 0, "cm", Four); S("altr", "Altura de trás", 320, -.08f, .06f, 0, "cm", Four); S("bitf", "Bitola da frente", 180, -.02f, .07f, 0, "cm", Four); S("bitr", "Bitola de trás", 180, -.02f, .07f, 0, "cm", Four); S("camf", "Cambagem da frente", 150, -12, 2, 0, "°", Four); S("camr", "Cambagem de trás", 150, -12, 2, 0, "°", Four); C_("c.pin", "Cor das pinças de freio", 140, AnyCar);
        cat = "Carroceria"; L("aero", "Aerofólio", Four, V("pato", "Rabo de pato", 420), V("labio", "Lábio discreto", 260), V("gt", "Asa GT", 1250, "Aceita roupa no varal."), V("teto", "De teto", 480), V("duplo", "Bandeja dupla", 980), V("coracao", "Asa de coração", 890));
        L("lip", "Spoiler dianteiro", Four, V("queixo", "Queixo", 340), V("lamina", "Lâmina com tirantes", 620), V("asinhas", "Lâmina e asinhas", 760)); L("saia", "Saias laterais", Four, V("reta", "Retas", 380), V("lamina", "Lâminas", 460), V("tubo", "Estribo de tubo", 420)); L("alarg", "Alargadores", Four, V("liso", "Lisos", 690), V("rebite", "Parafusados", 780)); C_("c.alarg", "Cor dos apliques", 80, Four, "aero,lip,saia,alarg,tomada");
        L("tomada", "Capô", c => !c.Moto && c.def.kind != Kind.Van, V("scoop", "Tomada de ar", 360), V("dupla", "Duas narinas", 390), V("ripas", "Aberturas laterais", 330), V("pinos", "Pinos de capô", 120)); L("bag", "Bagageiro", c => !c.Moto && c.def.body != "roadster", V("vazio", "Só o bagageiro", 320), V("malas", "Malas de viagem", 520), V("prancha", "Prancha de surfe", 690), V("feira", "Caixotes de feira", 430), V("bike", "Bicicleta", 610), V("luzes", "Barra de luzes", 740));
        L("bau", "Traseira da moto", Bike, V("bau", "Baú", 320), V("cesta", "Cestinha", 190), V("grade", "Bagageirinho", 160)); L("bolha", "Frente da moto", Bike, V("bolha", "Bolha", 280), V("mao", "Protetor de mão", 150));
        L("visor", "Janelas", Four, V("sol", "Quebra-sol de fora", 310, "Boné para carro."), V("calha", "Calhas de chuva", 140)); L("persiana", "Persianas", NoVan, V("tras", "No vidro de trás", 460), V("lado", "Nas janelas de trás", 380), V("todas", "Nas duas", 760)); L("lama", "Para-barros", Four, V("borracha", "Borracha preta", 90), V("cor", "Vermelho de rali", 130), V("frase", "Frase de caminhão", 160, "\"Não me siga, estou perdida\""));
        L("tip", "Ponteira", Four, V("tipbig:ffffff", "Canhão", 350), V("tipheart:ff7fb5", "Coração", 420), V("tipdual:ffffff", "Dupla", 390), V("x:lado", "Lateral", 480), V("x:chifre", "Para cima", 640, "Escola japonesa de discrição.")); L("gancho", "Gancho de reboque", Four, V("aro", "Argola", 90), V("fita", "Fita", 70), V("bola", "Engate de bola", 210)); C_("c.gan", "Cor do gancho", 0, Four, "gancho:aro,fita"); L("antena", "Antena", AnyCar, V("teto", "No teto", 60), V("chicote", "Chicote de rádio", 130), V("raposa", "Com rabinho", 180, "1985 mandou lembranças."), V("bolinha", "Com bolinha", 80), V("pipa", "Corta-pipa", 40)); L("milha", "Rosto", Four, V("dois", "Dois faróis de milha", 340), V("quatro", "Quatro de rali", 620), V("cilios", "Cílios", 150, "Ela piscou para mim."));
        cat = "Luz e vidro"; C_("c.farol", "Lente do farol", 160, AnyCar); C_("c.luz", "Cor do facho", 220, AnyCar); C_("c.lant", "Lente da lanterna", 160, AnyCar); C_("neon", "Neon embaixo", 900, AnyCar); L("neonm", "Jeito do neon", AnyCar, V("pulsa", "Respirando", 120), V("arco", "Arco-íris", 260)).need = "neon"; L("vidro", "Película", Four, V(".02,.025,.03,.50", "Fumê leve", 280), V(".012,.014,.018,.80", "Escuro", 480), V(".003,.003,.004,.96", "Limusine", 620, "Cuidado com a ré."), V(".55,.10,.30,.42", "Rosé", 520), V(".05,.20,.42,.45", "Azul", 520), V(".32,.14,.50,.48", "Lilás", 520), V(".45,.30,.04,.45", "Âmbar", 520), V(".30,.42,.46,.66", "Espelhada", 700)); C_("c.cab", "Luz da cabine", 180, Four);
        cat = "Interior"; C_("c.int", "Forração e painel", 520, Four); L("capa", "Bancos", Four, V("3", "Couro liso", 640), V("5", "Couro matelassê", 820), V("0", "Pelúcia", 280), V("1", "Oncinha", 320), V("2", "Xadrez", 300), V("4", "Escocês", 380), V("6", "Listrado", 330)); C_("c.capa", "Cor dos bancos", 0, Four, "capa");
        L("volante", "Volante", Four, V("steersport", "Esportivo", 690), V("steerheart", "Coração", 540), V("x:madeira", "Madeira", 780), V("x:fino", "Aro fino clássico", 460), V("x:gatinho", "Orelhinhas", 520)); C_("c.vol", "Cor do volante", 60, Four, "volante"); L("manopla", "Manopla do câmbio", Four, V("bola", "Bola oito", 90), V("resina", "Siri na resina", 140, "Todo tio já teve um."), V("cogumelo", "Cogumelo", 120), V("coracao", "Coração", 110), V("katana", "Cabo de katana", 260), V("alum", "Alumínio torneado", 180));
        L("painel", "Em cima do painel", Four, V("plushcat:ffffff", "Gatinho", 150), V("plushcapi:ffffff", "Capivara", 190), V("x:cabeca", "Cachorro que concorda", 130, "Concorda com tudo. Até com a multa."), V("x:flor", "Vasinho de flor", 110), V("x:ventilador", "Ventiladorzinho", 95), V("x:hana", "Mini Hana", 220)); L("espelho", "No retrovisor", Four, V("dice:ff7fb5", "Dadinhos", 120), V("x:pinho", "Pinheirinho", 25), V("x:cd", "CD", 10, "Vale mais pendurado do que tocando."), V("x:sapato", "Sapatinho", 60), V("x:sino", "Sininho da sorte", 85)); L("pelu", "Atrás do banco", Four, V("urso", "Urso grande", 180), V("turma", "Turma de pelúcias", 340), V("almofada", "Almofadas de crochê", 150), V("som", "Caixas de som", 720));
        foreach (var k in new[] { "adesivo" }) Of(k).kind = 'g'; Of("adesivo").fits = Four; Of("adesivo").name = "Arte das meninas"; Of("adesivo").price = 450; Of("adesivo").cat = "Faixas"; all.Insert(all.FindIndex(o => o.key == "adesivo"), new Opt { key = "itacapo", name = "Arte no capô", cat = "Faixas", kind = 'g', price = 520, fits = Four });
    }
    static readonly Dictionary<string, string> suffix = new Dictionary<string, string> { { "rodas", "c.roda" }, { "volante", "c.vol" }, { "capa", "c.capa" } }, basic = new Dictionary<string, string> { { "rimstar", "e6e9ee" }, { "rimmesh", "d8a83a" }, { "rimheart", "ff6fae" }, { "rimdeep", "34363e" }, { "steersport", "e8387c" }, { "steerheart", "ff7fb5" }, { "0", "ff8fc0" }, { "1", "d89a4a" }, { "2", "e8e4da" }, { "3", "a8623a" }, { "4", "b8342e" }, { "5", "f0e6d6" }, { "6", "3a6ab0" } };
    /// The value in the form the older cosmetics use ("rimstar:e6e9ee"), or null.
    public string Look(string g) { var v = this[g]; if (v == "" || v == "-") return null; string c; if (!suffix.TryGetValue(g, out c)) return v; var col = this[c]; if (col == "") col = v.Contains(":") && !v.StartsWith("x:") ? v.Substring(v.LastIndexOf(':') + 1) : basic.TryGetValue(v, out col) ? col : "d5d8dc"; if (v.StartsWith("x:")) return v + ":" + col; int i = v.IndexOf(':'); return (i < 0 ? v : v.Substring(0, i)) + ":" + col; }
    /// Does option o apply now (its parent is chosen)?
    public bool Open(Opt o) { if (o.need == null) return true; int c = o.need.IndexOf(':'); if (c < 0) return o.need.Split(',').Any(k => this[k] != ""); return o.need.Substring(c + 1).Split(',').Contains(this[o.need.Substring(0, c)]); }
    /// Already bought on the PC: costs nothing here.
    static bool Bought(string key, string v) { return Cosmetics.All.Any(c => c.group == "carro_" + key && Cosmetics.Owned.Contains(c.id) && c.id != "" && Kind_(c, v)); }
    static bool Kind_(Cosmetic c, string v) { string q; return worth.TryGetValue(c.id, out q) && (v == q || v.Split(':')[0] == q); }
    static readonly Dictionary<string, string> worth = new Dictionary<string, string> { { "carro_rodas_estrela", "rimstar" }, { "carro_rodas_tela", "rimmesh" }, { "carro_rodas_coracao", "rimheart" }, { "carro_rodas_panela", "rimdeep" }, { "carro_volante_esportivo", "steersport" }, { "carro_volante_coracao", "steerheart" }, { "carro_capa_pelucia", "0" }, { "carro_capa_oncinha", "1" }, { "carro_capa_xadrez", "2" }, { "carro_espelho_dados", "dice" }, { "carro_painel_gato", "plushcat" }, { "carro_painel_capivara", "plushcapi" }, { "carro_tip_canhao", "tipbig" }, { "carro_tip_coracao", "tipheart" }, { "carro_vidro_escuro", ".012,.014,.018,.80" }, { "carro_vidro_rosa", ".55,.10,.30,.42" }, { "carro_neon_rosa", "ff4fa8" }, { "carro_neon_azul", "38d0ff" }, { "carro_neon_roxo", "9a4aff" }, { "carro_adesivo_akemi", "akemi" }, { "carro_adesivo_aya", "aya" } };
    public static float PriceOf(string key, string v) { if (v == "" || v == "-") return 0; var o = Of(key); if (o == null) return 0; if (Bought(key, v)) return 0; if (o.kind == 'l') { var q = Array.Find(o.vals, x => x.v == v); return q == null ? 0 : q.price; } return o.price; }
    public class Line { public string name; public float price; public bool paint; }
    /// The bill for going from one look to another. Taking things off is free; colours of things that are already priced are included.
    public static List<Line> Bill(Style from, Style to)
    {
        var l = new List<Line>(); foreach (var k in from.d.Keys.Union(to.d.Keys)) { string a = from[k], b = to[k]; if (a == b) continue; var o = Of(k); if (o == null) continue; float p = PriceOf(k, b); string nm = o.name; if (o.kind == 'l' && b != "") { var q = Array.Find(o.vals, x => x.v == b); nm = q == null ? nm : o.name + ": " + q.name; } else if (b == "" || b == "-") nm = "Tirar: " + o.name.ToLower(); if (p > 0 || o.paint || o.need == null) l.Add(new Line { name = nm, price = p, paint = o.paint }); }
        int n = to.stamps.Count - from.stamps.Count; if (n > 0) l.Add(new Line { name = n + (n == 1 ? " adesivo" : " adesivos"), price = to.stamps.Skip(from.stamps.Count).Sum(StampPrice) }); return l;
    }
    public static float StampPrice(Stamp s) { return Mathf.Round((s.kind[0] == 'a' ? 160 : s.kind[0] == 'g' || s.kind[0] == 'p' ? 90 : s.kind[0] == 'b' || s.kind[0] == 's' ? 45 : 30) * (1 + s.size)); }
    /// 0..1 how much work went into this look (car show, conversations).
    public float Work(Car c) { if (Empty) return 0; float w = 0; foreach (var k in d) { var o = Of(k.Key); if (o == null || k.Value == "-") continue; float p = PriceOf(k.Key, k.Value); w += o.paint ? .07f : p > 0 ? .06f : .01f; } w += Mathf.Min(.2f, stamps.Count * .04f); return Mathf.Clamp01(w); }

    // ---------------------------------------------------------------- the random button
    static string Pick(params string[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }
    static string Hsv(float h, float s, float v) { return ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(Mathf.Repeat(h, 1), Mathf.Clamp01(s), Mathf.Clamp01(v))).ToLower(); }
    /// A look that hangs together: one main colour, one that goes with it, and a handful of parts.
    public static Style Dice(Car c)
    {
        var s = new Style(); float h = UnityEngine.Random.value, h2 = h + Pick("0.5", "0.08", "-0.08", "0.33").Let(x => float.Parse(x, I)); string main = UnityEngine.Random.value < .3f ? Factory[UnityEngine.Random.Range(0, Factory.Length)].Substring(0, 6) : Hsv(h, UnityEngine.Random.Range(.35f, .85f), UnityEngine.Random.Range(.55f, .97f)), second = UnityEngine.Random.value < .45f ? Pick("f6f4ee", "17171a") : Hsv(h2, UnityEngine.Random.Range(.4f, .9f), UnityEngine.Random.Range(.5f, 1));
        s["col"] = main; Func<float, bool> R = p => UnityEngine.Random.value < p;
        Action<string, float> Any = (k, p) => { var o = Of(k); if (R(p) && o.fits(c)) s[k] = o.vals[UnityEngine.Random.Range(1, o.vals.Length)].v; };
        Any("fin", .6f); if (s["fin"] == "perola" || s["fin"] == "camaleao") s["flip"] = Hsv(h2 + .1f, .8f, 1); if (R(.3f)) { Any("two", 1); s["c.two"] = second; if (R(.6f)) s["c.fil"] = "f6f4ee"; } else if (R(.3f) && !c.Moto) s["c.teto"] = second;
        if (R(.5f)) { Any("fx", 1); s["c.f1"] = second; s["c.f2"] = Hsv(h2 + .12f, .8f, .95f); } else if (R(.3f)) { Any("chama", 1); s["c.ch1"] = Hsv(h2, .85f, 1); s["c.ch2"] = "ffe27a"; } if (R(.25f)) s["num"] = UnityEngine.Random.Range(1, 100).ToString();
        if (!c.Moto) { Any("rodas", .8f); if (R(.5f)) s["c.roda"] = R(.5f) ? second : Pick("e6e9ee", "d8a83a", "26262b", "f6f4ee"); if (s["rodas"] != "") s.F_("aro", UnityEngine.Random.Range(.62f, .76f)); Any("banda", .3f); float low = UnityEngine.Random.Range(0, .06f); if (R(.6f)) { s.F_("altf", -low); s.F_("altr", -low); } if (R(.3f)) { s.F_("camf", -UnityEngine.Random.Range(1, 5)); s.F_("camr", -UnityEngine.Random.Range(1, 5)); } foreach (var k in new[] { "aero", "lip", "saia", "tomada", "bag", "visor", "antena", "milha", "tip", "gancho" }) Any(k, .22f); if (R(.35f)) s["neon"] = Hsv(h2, .75f, 1); Any("vidro", .3f); if (R(.4f)) { Any("capa", 1); s["c.capa"] = second; } if (R(.3f)) s["c.int"] = second; Any("volante", .4f); Any("manopla", .5f); Any("painel", .5f); Any("espelho", .5f); Any("pelu", .3f); }
        else { if (R(.5f)) s["c.roda"] = second; Any("bau", .3f); Any("bolha", .3f); Any("antena", .2f); if (R(.3f)) s["neon"] = Hsv(h2, .75f, 1); }
        return s;
    }
}
static class LetX { public static R Let<T, R>(this T t, Func<T, R> f) { return f(t); } }
public static class StyleFor
{
    /// The part of a look that makes sense on another vehicle.
    public static Style For(this Style s, Car c) { var n = s.Clone(); foreach (var k in s.Keys.ToList()) { var o = Style.Of(k); if (o != null && !o.fits(c)) n[k] = ""; } foreach (var o in Style.All) if (n[o.key] != "" && o.need != null && !n.Open(o)) n[o.key] = ""; return n; }
}
