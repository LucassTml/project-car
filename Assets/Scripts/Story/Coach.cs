using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Guidance for the first customers. It looks at the state of the car, so any order of doing things works.
/// Job 1: every step with a reason. Job 2: where to look, but the player finds it. Job 3: only the method. After that nothing: the manual, the ears and (for money) Zoe.
public static class Coach
{
    static readonly Vector3 PC = new Vector3(7.55f, 1.15f, 21.4f); static Vector3? at; public static Vector3? At { get { return at; } }
    /// The first three story jobs. Fitted parts still show their condition and nobody else turns up.
    public static bool Early { get { return !Story.Plain && !Creative.On && Story.V("storyjobs") < 4; } }
    static int Level { get { return (int)Story.V("storyjobs") - 1; } } // the tutorial itself counts as one

    static Slot BadSlot(Car c, Job j, out Slot empty)
    {
        empty = null; Slot bad = null; foreach (var a in new Assembly[] { c.motor, c }) if (a) foreach (var s in a.slots) { if (!s.part) { if (empty == null || j.bad.Contains(s.def.id)) empty = s; } else if (bad == null && (s.part.cond < .3f || !s.RightTag)) bad = s; } return bad;
    }
    static string Say(string t, Vector3? p = null) { at = p; return t; }
    static Vector3 HoodAt(Car c) { foreach (var z in c.GetComponentsInChildren<Zone>()) if (z.name == "hood") return z.transform.position; return c.transform.position; }
    static readonly string[] books = { "Sintomas" };

    /// Text for a story job, or null when the player is on their own.
    public static string Text(string job, string who)
    {
        at = null; if (Story.Plain || Level > 2 || Level < 0) return null; var J = Jobs.I; var j = J.cur; bool mine = j != null && j.story == job;
        if (!mine)
        {
            if (j != null) return null; if (Game.I.panel is ComputerPanel) return Say("Abra o <b>Correio</b>, escolha o e-mail de " + who + " (tem uma estrela ★) e clique em \"Pode trazer!\"."); return Level == 0 ? Say("Trabalho chega por e-mail. Vá ao computador, no fundo da oficina, mire na tela e aperte [E].", PC) : Say("Aceite o serviço de " + who + " (★) no computador.", PC);
        }
        var c = J.car; if (j.state == JobState.Coming || !c) return Say(j.who + " está a caminho. Deixe o box da direita livre.", Jobs.BayPos + Vector3.up); if (j.state == JobState.Waiting) return Say(Level == 0 ? "Converse com " + j.who + ". Preste atenção em COMO o carro se comporta: fumaça, som, quando acontece. Isso é o sintoma." : "Escute o que " + j.who + " tem a dizer.", J.BodyRoot ? J.BodyRoot.transform.position + Vector3.up * 1.75f : (Vector3?)null);
        if (Level == 2) return Say("Agora é com você: ouça o carro, procure o sintoma no manual [B] e confira peça por peça. Travou? A Zoe vende uma dica no site dela, no computador.");
        Slot empty, bad = BadSlot(c, j, out empty); var p = Game.I.player; if (Game.I.panel is BookPanel) Story.Set("co_book" + Level);
        if (!Story.Has("co_book" + Level)) return Say(Level == 0 ? "Fraco e com fumaça preta. Cada sintoma aponta para um sistema. Abra o manual [B], aba <b>Sintomas</b>, e procure por \"fumaça preta\"." : "Treme na lenta. O que faz um cilindro só faltar ao trabalho? Procure em <b>Sintomas</b>, no manual [B].");
        if (Level == 1)
        {
            if (bad != null && !c.BayOpen) return Say("Abra o capô e tire as peças suspeitas para olhar de perto. Na mão, você vê o estado de cada uma."); if (empty != null) return Say("Peça ruim sai, peça boa entra. Compare as outras do mesmo tipo: defeito gosta de companhia. O torque certo está na ficha da peça, no manual.", empty.anchor.position); if (bad != null) return Say("Ainda tem peça ruim aí dentro. Confira uma por uma."); if (c.Faults().Count > 0) return Say("Quase. Tem parafuso sem torque ou regulagem fora. A chave [2] mostra."); return Say("Ligue, escute a lenta e compare com antes. Lisinho? Devolva as chaves a " + j.who + ".", J.BodyRoot ? J.BodyRoot.transform.position + Vector3.up * 1.75f : (Vector3?)null);
        }
        // level 0: the air filter, hand in hand
        if (bad != null)
        {
            Vector3 b = bad.anchor.position; string n = c.motor[bad.def.id] != null ? c.motor.Label(bad).ToLower() : c.Label(bad).ToLower(); if (!c.BayOpen) return Say("O manual diz: fumaça preta é combustível demais ou AR de menos. Vamos ver por onde o motor respira. Abra " + (c.def.rear ? "a tampa do motor, atrás" : "o capô") + ".", HoodAt(c));
            if (bad.torque >= 1) return Say(p.tool != Tool.Wrench ? "Este é o " + n + ". Para tirar, primeiro solte os parafusos: chave de torque, tecla [2]." : "Mire no " + n + " e segure o botão DIREITO até soltar.", b); return Say("Solto. Aperte [E] para tirar o " + n + " e olhe o estado dele.", b);
        }
        if (empty != null)
        {
            var h = p.held as PartItem; bool good = h && h.def.fam == empty.def.fam && h.cond > .5f; string n = PartDB.Fam[empty.def.fam].title.ToLower(); if (good) return Say("Encaixe o " + n + " novo onde está brilhando: botão ESQUERDO.", empty.anchor.position); if (h) return Say("Achou o culpado: \"" + PartItem.Word(h.cond) + "\". Largue com [G] e vamos comprar um novo.");
            var it = Object.FindObjectsByType<PartItem>(FindObjectsSortMode.None).FirstOrDefault(x => x.slot == null && x.def.fam == empty.def.fam && x.def.cls == empty.def.cls && x.cond > .5f); if (it) return Say("Pegue o " + n + " novo.", it.transform.position + Vector3.up * .2f);
            if (p.held is BoxItem) return Say("Abra a caixa com [Q]."); string fam = empty.def.fam; var bx = Object.FindObjectsByType<BoxItem>(FindObjectsSortMode.None).FirstOrDefault(x => x.parts.Any(q => PartDB.Parts.ContainsKey(q) && PartDB.Parts[q].fam == fam)); if (bx) return Say("A entrega chegou! Mire na caixa e abra com [Q].", bx.transform.position + Vector3.up * .5f); if (Deliveries.I.orders.Count > 0) return Say("A Duda está trazendo. Enquanto isso, passeie, tome um café, leia o manual.");
            if (Game.I.panel is ComputerPanel) return Say("Abra <b>Peças</b>, confira se está \"Para: " + c.def.name.Split('"')[0].Trim() + "\", categoria <b>" + PartDB.Fam[empty.def.fam].cat + "</b>, compre o " + n + " e faça o pedido. A cliente paga as peças depois."); return Say("Compre um " + n + " novo no computador: site da AutoPeças Akemi.", PC);
        }
        foreach (var a in new Assembly[] { c.motor, c }) foreach (var s in a.slots) if (s.part && !s.Tight) return Say("Encaixado com os dedos não vale. Chave [2], botão ESQUERDO, até " + s.def.nm.ToString("F0") + " N·m. Cada peça tem o seu torque: está na ficha dela, no manual.", s.anchor.position);
        if (c.Faults().Count > 0) return Say("Falta um detalhe: " + c.Faults()[0] + ".", HoodAt(c)); if (!Story.Has("co_test") && !(c.motor.running && (Story.V("co_test") == 0))) return Say("Conserto sem teste é palpite. Entre no carro [E] e dê a partida segurando [K]. Olhe a fumaça.", c.transform.TransformPoint(new Vector3(-c.def.wid / 2, 1, c.SeatPos(0).z + .2f))); Story.Set("co_test");
        return Say(p.Driving ? "Limpo! Desligue com [I] e desça com [E]." : "Pronto. Devolva as chaves a " + j.who + ". Você acabou de fazer o ciclo inteiro: sintoma, manual, peça, torque, teste.", p.Driving || !J.BodyRoot ? (Vector3?)null : J.BodyRoot.transform.position + Vector3.up * 1.75f);
    }
}
