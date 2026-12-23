using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What each shopkeeper does for you (answers in their conversation), and what stays afterwards: gym form, loan, savings, voucher.
public static class ShopWork
{
    static bool Pay(float v, string what) { if (Game.I.Pay(v, what)) return true; Sfx.Play("error"); return false; } static void Say(string s, Color? c = null) { Game.I.Say(s, c ?? UI.Green); }
    static bool Today(string k) { return Story.V(k) == Game.I.day; } static void Mark(string k) { Story.Set(k, Game.I.day); }
    static Car Near() { Car b = null; float d = 60; var p = Game.I.player.transform.position; foreach (var c in Car.All) if (c && c.owned) { float q = (c.transform.position - p).magnitude; if (q < d) { d = q; b = c; } } return b; }
    /// The car you came with: used by the conditions mod_turbo, mods, car_here in the dialogues.
    public static float Val(string k) { var c = Near(); if (k == "car_here") return c ? 1 : 0; if (!c) return 0; return k == "mods" ? c.mods.Count : c.Mod(k.Substring(4)) ? 1 : 0; }
    static readonly string[] Lessons = { "plugs", "oil", "air", "belts", "cooling", "brakes", "electric", "fuel", "order", "head", "timing", "clutch", "listen" };

    public static void Make()
    {
        Story.Acts["cupom"] = () => { Story.Set("cupom", Game.I.day + 3); Say("Cupom do Encontro: 10% de desconto na loja da Akemi por 3 dias!", UI.Yellow); }; Story.Acts["esperar"] = () => { Game.I.Close(); Folk.Wait(); };
        Services.Add("vick", "Espero aqui até as 19h", Folk.Wait, () => !MeetNight.Open);
        Services.Add("farmacia", "Energético (R$ 12)", () => { if (Pay(12, "Energético")) { Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 35); Mark("energ"); Say("O sono foi embora. Volta amanhã, com juros."); } }, () => !Today("energ")); Services.Add("farmacia", "Vitamina para a oficina (R$ 25)", () => { if (Pay(25, "Vitaminas")) { Mark("form"); Say("Hoje você cansa pela metade."); } }, () => !Today("form"));
        Services.Add("ivete", "Prato do dia (R$ 26)", () => { if (Pay(26, "Cantina da Nonna Ivete")) { Game.I.hunger = 0; Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 18); Mark("form"); Sfx.Play("eat"); Say("Nhoque da Nonna: fome zerada e disposição pelo resto do dia!"); } });
        Services.Add("ze", "Caldo de feijão (R$ 14)", () => { if (Pay(14, "Bar do Zé")) { Game.I.hunger = Mathf.Max(0, Game.I.hunger - 50); Sfx.Play("eat"); Say("Quente, grosso e com torresmo por cima."); } }); Services.Add("ze", "Qual é a fofoca de hoje?", () => Gossip("ze"));
        Services.Add("nelson", "Jornal do dia (R$ 4)", () => { if (Pay(4, "Jornal")) Gossip("nelson"); });
        Services.Add("flora", "Buquê de girassol (R$ 20)", () => Gift("flores", 20)); Services.Add("flora", "Flor para a capelinha (R$ 8)", () => { if (Pay(8, "Flor")) { Mark("vela"); Game.I.rep = Mathf.Min(100, Game.I.rep + 1); Say("A Flora deixa na capelinha para você. Reputação +1."); } }, () => !Today("vela"));
        Services.Add("ligia", "Manual usado (R$ 60)", () => { var l = Lessons.FirstOrDefault(x => Campaign.Lesson(x) != null && !Story.Lessons.Contains(x)); if (l == null) { Say("Você já tem todos os manuais da prateleira.", UI.Yellow); return; } if (Pay(60, "Manual de oficina")) Story.Learn(l); }, () => Lessons.Any(x => Campaign.Lesson(x) != null && !Story.Lessons.Contains(x))); Services.Add("ligia", "Livro de poesia (R$ 18)", () => Gift("livro", 18));
        Services.Add("faisca", "Carregar a bateria do carro (R$ 30)", () => { var c = Near(); if (!c) { Say("Traga o carro até a porta.", UI.Yellow); return; } if (Pay(30, "Carga de bateria")) { c.charge = 1; Say("Bateria do " + c.def.name + " cheia."); } }); Services.Add("faisca", "Cartucho usado (R$ 36)", () => Gift("fita", 36));
        Services.Add("brigite", "Treinar (R$ 15)", () => { if (Pay(15, "Academia")) { Mark("treino"); Mark("form"); Story.Add("treinos", 1); Game.I.hunger = Mathf.Min(100, Game.I.hunger + 10); Say("Treino nº " + (int)Story.V("treinos") + "! Hoje você cansa pela metade." + (Story.V("treinos") == 5 ? " Cinco treinos: agora você cansa menos TODO dia." : "")); } }, () => !Today("treino"));
        Services.Add("felipe", "Cantar uma (R$ 10)", () => { if (Pay(10, "Karaokê")) Game.I.Open(new SingPanel(p => { if (p >= 80 && !Today("canto")) { Mark("canto"); Game.I.Earn(40, "Prêmio do karaokê"); } else Say("Pontuação: " + (int)p + (p >= 60 ? ". A plateia sobreviveu!" : ". O microfone pediu demissão."), UI.Pink); })); });
        Services.Add("padre", "Acender uma vela (R$ 5)", () => { if (Pay(5, "Vela")) { Mark("vela"); Game.I.rep = Mathf.Min(100, Game.I.rep + 1); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 10); Say("Um minuto de silêncio. Faz bem. Reputação +1."); } }, () => !Today("vela"));
        Services.Add("rogerio", "Ver coisas para a casa", () => Game.I.Open(new FurniturePanel())); Services.Add("caio", "Quanto o meu carro rende?", Dyno);
        Services.Add("renata", "Empréstimo de R$ 3.000", () => { Story.Set("loan", 3300); Story.Set("loanday", Game.I.day); Game.I.Earn(3000, "Empréstimo do Banco da Vila"); Say("Devolva R$ 3.300 em até 10 dias. Depois são R$ 50 por dia de atraso.", UI.Yellow); }, () => Story.V("loan") <= 0); Services.Add("renata", "Pagar o empréstimo", () => { float v = Mathf.Min(Story.V("loan"), Mathf.Max(0, Game.I.money)); if (v < 1) { Sfx.Play("error"); return; } if (Pay(v, "Empréstimo do banco")) { Story.Add("loan", -v); Say(Story.V("loan") < 1 ? "Empréstimo quitado!" : "Ainda faltam " + Game.Brl(Story.V("loan")) + "."); if (Story.V("loan") < 1) Story.Set("loan", 0); } }, () => Story.V("loan") > 0);
        Services.Add("renata", "Guardar R$ 1.000 na poupança", () => { if (Pay(1000, "Poupança")) { Story.Add("poup", 1000); Say("Na poupança: " + Game.Brl(Story.V("poup")) + ". Rende 0,5% por dia."); } }, () => Story.V("poup") < 20000 && Game.I.money >= 1000); Services.Add("renata", "Sacar a poupança", () => { float v = Story.V("poup"); Story.Set("poup", 0); Game.I.Earn(v, "Saque da poupança"); }, () => Story.V("poup") > 0 && (Game.I.money < 1000 || Story.V("poup") >= 20000));
    }
    static void Gift(string id, float v) { if (Pay(v, Gifts.Get(id).name)) { Story.Add("g_" + id, 1); Say("Na mochila: " + Gifts.Get(id).name, UI.Yellow); } }
    /// Tells about a mission that waits somewhere.
    static void Gossip(string who) { var l = Quests.Available().Where(q => q.giver != null && q.giver != who).ToList(); if (l.Count == 0) { Game.I.Speak(Cast.Name(who), "Hoje a rua está quieta. Quieta demais. Compra outro café.", Cast.Face(who)); return; } var x = l[(Game.I.day * 7 + (int)Game.I.hour) % l.Count]; Game.I.Speak(Cast.Name(who), "Dizem que " + Cast.Name(x.giver) + " está precisando de ajuda, " + Folk.Text(x.giver, x.where) + ". \"" + x.title + "\". Eu não falei nada, hein.", Cast.Face(who)); Quests.Pin(x.id); }
    static void Dyno()
    {
        var c = Near(); if (!c) { Game.I.Speak("Caio", "Carro imaginário rende muito, mas não passa na bancada. Traz o de verdade!", Cast.Face("caio")); return; } string next = c.Moto ? "escape" : !c.Mod("escape") ? "escape" : !c.Mod("weber") ? "weber" : !c.Mod("freios") ? "freios" : !c.Mod("turbo") && !c.Mod("blower") ? "turbo" : c.Mod("turbo") && !c.Mod("intercooler") ? "intercooler" : !c.Mod("suspensao") ? "suspensao" : !c.Mod("pneus") ? "pneus" : null; if (next != null && c.Mod(next)) next = null; float temp = c.motor ? c.motor.temp : 0;
        Game.I.Speak("Caio", c.def.name + ": " + c.CvNow.ToString("F0") + " cavalos na soma dos kits. " + (temp > 105 ? "E está fervendo! Resolve o arrefecimento antes de pedir mais." : next == null ? "Não falta nada. Falta só você parar de olhar para ele e dirigir." : "O próximo passo que eu daria: " + Car.ModOf(next).name.ToLower() + ". Está no computador, em Peças, Preparação."), Cast.Face("caio"));
    }
    static int day = -1; static float slow;
    public static void Tick(float dt)
    {
        var g = Game.I; if (day != g.day) { if (day >= 0 && g.day == day + 1) { float p = Story.V("poup"); if (p > 0) Story.Set("poup", p * 1.005f); if (Story.V("loan") > 0 && g.day > Story.V("loanday") + 10) { Story.Add("loan", 50); g.Say("O banco cobrou R$ 50 de atraso no empréstimo.", UI.Pink); } } day = g.day; }
        float k = Story.V("form") == g.day ? .5f : Story.V("treinos") >= 5 ? .25f : 0; if (k > 0) g.fatigue = Mathf.Max(0, g.fatigue - dt * .03f * k); if ((slow -= dt) > 0) return; slow = 5; if (g.day >= 2 && MeetNight.Open && g.hour >= 19 && !Story.Has("meetnews") && Quests.Done("tutorial") && g.panel == null) { Story.Set("meetnews"); g.Speak("Lucas", "Hana! Aqui é o Lucas, do Encontro de carros. Todo dia, das 19h às 4h, no estacionamento do Centro. Vem ver os carros e conversar com os donos!", Cast.Face("vick")); }
    }
}

/// Things for home and workshop at the furniture shop: the cosmetics of those groups, a little cheaper than on the PC.
public class FurniturePanel : IPanel
{
    int page; public void OnClose() { }
    public void Draw()
    {
        var l = Cosmetics.All.Where(c => (c.cat == "Casa" || c.cat == "Oficina" || c.cat == "Caramelo") && !Cosmetics.Owned.Contains(c.id)).ToList(); var r = new Rect(460, 200, 1000, 660); UI.Panel(r); UI.T(new Rect(r.x, r.y + 24, r.width, 50), "Móveis Bom Gosto", UI.H2, 34, TextAnchor.MiddleCenter); UI.T(new Rect(r.x, r.y + 70, r.width, 30), l.Count == 0 ? "Você já levou a loja inteira!" : "Entrega na hora. O Rogério carrega. Devagar.", UI.Label, 20, TextAnchor.MiddleCenter); int pages = Mathf.Max(1, (l.Count + 9) / 10); page = Mathf.Clamp(page, 0, pages - 1);
        for (int i = 0; i < 10 && page * 10 + i < l.Count; i++) { var c = l[page * 10 + i]; var q = new Rect(r.x + 40 + i % 2 * 466, r.y + 116 + i / 2 * 88, 454, 80); if (UI.Button(q, "<b>" + c.name + "</b>   " + Game.Brl(c.price) + "\n<size=16>" + c.note + "</size>")) if (!Cosmetics.Buy(c.id)) Sfx.Play("error"); }
        if (pages > 1 && UI.Button(new Rect(r.x + 400, r.yMax - 78, 200, 52), "Mais  " + (page + 1) + "/" + pages)) page = (page + 1) % pages; if (UI.Close(r)) Game.I.Close();
    }
}
