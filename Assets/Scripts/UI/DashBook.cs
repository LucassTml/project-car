using UnityEngine;

/// The notebook page "Painel": every warning lamp of a dashboard, what it says and what to do, with the lamps of Hana's car as they are right now.
public partial class Notebook
{
    class LampNote { public string id, icon, name, says, act, col; }
    static readonly LampNote[] Lamps_ = {
        new LampNote { id = "oil", icon = "oil_barrel", col = "e23b3b", name = "Pressão do óleo", says = "O óleo não está chegando com força onde precisa. Com o motor ligado, ela tem que ficar apagada.", act = "Desligue na hora. Veja o nível na vareta, o filtro e o bujão. Nível certo e luz acesa: bomba de óleo ou bronzinas gastas." },
        new LampNote { id = "battery", icon = "battery_alert", col = "e23b3b", name = "Bateria", says = "A bateria não está recebendo carga. O carro anda com o que sobrou nela.", act = "Olhe a correia (frouxa ou velha) e o alternador. Se só pisca nos buracos, tem algo solto." },
        new LampNote { id = "temp", icon = "device_thermostat", col = "e23b3b", name = "Temperatura", says = "O motor está fervendo ou quase.", act = "Pare e espere esfriar. Depois: água, mangueiras, ventoinha, válvula termostática e bomba d'água. Tampa quente não se abre." },
        new LampNote { id = "brake", icon = "error", col = "e23b3b", name = "Freio", says = "Fluido baixo ou pastilhas no fim.", act = "Complete o fluido e olhe as pastilhas. Fluido que baixa sempre está vazando." },
        new LampNote { id = "handbrake", icon = "local_parking", col = "e23b3b", name = "Freio de mão", says = "A alavanca está puxada.", act = "Solte antes de sair [C]. Andar com ele puxado come as lonas de trás." },
        new LampNote { id = "engine", icon = "car_repair", col = "f0a020", name = "Injeção", says = "Só nos carros injetados: o módulo recebeu uma informação estranha.", act = "Sensor, bicos ou bobinas. O carro anda, mas fraco e bebendo mais." },
        new LampNote { id = "abs", icon = "speed", col = "f0a020", name = "ABS", says = "Acende só no teste da chave, nos carros que têm.", act = "Nada a fazer. Se apagou depois da partida, está bom." },
        new LampNote { id = "fuel", icon = "local_gas_station", col = "f0a020", name = "Reserva", says = "Resta pouco combustível.", act = "Posto Ipê, na mesma rua. Confira se é etanol ou gasolina." },
        new LampNote { id = "lights", icon = "highlight", col = "3fae5a", name = "Faróis", says = "Farol ligado. Verde não é defeito, é recado.", act = "Apague ao estacionar, ou a bateria amanhece vazia." },
        new LampNote { id = "left", icon = "arrow_back", col = "3fae5a", name = "Seta para a esquerda", says = "Pisca enquanto a seta está ligada.", act = "As duas juntas são o pisca-alerta." },
        new LampNote { id = "right", icon = "arrow_forward", col = "3fae5a", name = "Seta para a direita", says = "Pisca enquanto a seta está ligada.", act = "Piscou rápido demais? Lâmpada queimada." } };
    static Car LampCar { get { var p = Game.I.player; if (p.car) return p.car; Car b = null; float d = 1e9f; foreach (var c in Car.All) if (c && c.motor && (c.owned || c.job != null)) { float q = (c.transform.position - p.transform.position).sqrMagnitude; if (q < d) { d = q; b = c; } } return b && d < 900 ? b : null; } }
    void DashPage()
    {
        var c = LampCar; LampNote now = null; for (int i = 0; i < Lamps_.Length; i++) { var l = Lamps_[i]; if (l.id == sel) now = l; } if (now == null) { now = Lamps_[0]; sel = now.id; }
        UI.T(new Rect(L.x, L.y - 6, 500, 34), "Luzes do painel", UI.PaperH, 28); UI.T(new Rect(L.x, L.y + 28, 500, 30), c ? "Acesas agora " + (Haul.In(c)) + ": as que brilham." : "Ligue a chave [I] e elas acendem um instante, para teste.", UI.PaperS, 18); var box = new Rect(L.x - 6, L.y + 70, 506, 448); UI.Chip(box, Kit.Hex("241c26"), 22);
        for (int i = 0; i < Lamps_.Length; i++)
        {
            var l = Lamps_[i]; var r = new Rect(box.x + 18 + i % 4 * 120, box.y + 18 + i / 4 * 140, 110, 128); bool on = c && l.id != "left" && l.id != "right" && l.id != "abs" && c.LampState(l.id) > .1f && (c.ignitionOn || l.id == "handbrake"); if (sel == l.id) UI.Chip(r, new Color(1, .5f, .71f, .35f), 14); else if (UI.Hover(r) > 0) UI.Chip(r, new Color(1, 1, 1, .08f), 14); var col = Kit.Hex(l.col); if (on) UI.Img(new Rect(r.x - 6, r.y - 16, 122, 122), "soft", new Color(col.r, col.g, col.b, .75f)); UI.Icon(new Rect(r.x + 25, r.y + 14, 60, 60), l.icon, on ? Color.Lerp(col, Color.white, .35f) : new Color(col.r, col.g, col.b, .8f), 52); UI.T(new Rect(r.x + 2, r.y + 82, 106, 42), l.name.Replace("Pressão do óleo", "Óleo").Replace("Seta para a ", "Seta "), UI.PaperS, 15, TextAnchor.UpperCenter, UI.Cream); if (UI.Hit(r)) sel = l.id;
        }
        UI.T(new Rect(L.x, box.yMax + 14, 500, 150), "<b>Vermelha</b>: pare e resolva.\n<b>Laranja</b>: dá para andar, mas não esqueça.\n<b>Verde</b>: só está avisando.", UI.Paper, 20);
        var k = Kit.Hex(now.col); UI.Chip(new Rect(R.x, R.y + 4, 150, 150), Kit.Hex("241c26"), 26); UI.Img(new Rect(R.x - 14, R.y - 10, 178, 178), "soft", new Color(k.r, k.g, k.b, .55f)); UI.Icon(new Rect(R.x + 25, R.y + 29, 100, 100), now.icon, k, 86); UI.T(new Rect(R.x + 180, R.y + 40, 560, 60), now.name, UI.PaperH, 38); GUI.BeginGroup(new Rect(R.x, R.y + 184, R.width, R.height - 184)); float v = Par(0, "O que ela diz", now.says, R.width - 30); v = Par(v + 6, "O que fazer", now.act, R.width - 30); if (c && now.id != "abs" && now.id != "left" && now.id != "right") { bool lit = c.LampState(now.id) > .1f; v = Par(v + 6, c.def.name + ", agora", lit ? "Acesa. É com você, Hana." : "Apagada. Tudo certo por aqui.", R.width - 30); } GUI.EndGroup();
        if (UI.Button(new Rect(R.x, R.yMax - 58, 330, 54), "Abrir o manual nessa página", false, true, "menu_book", 19)) { BookPanel.GoTo("As luzes do painel"); Game.I.Open(new BookPanel()); }
    }
}
