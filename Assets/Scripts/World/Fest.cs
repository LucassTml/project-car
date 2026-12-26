using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The calendar of the town: a month of 28 days with a car show every Saturday and four festivals. Everything follows from day and hour, so a missed party simply comes again.
/// Built and run by FestDirector; parties: FestParty.cs, games: FestGames.cs, car show: Show.cs, words: FestTalk.cs and Voice/_talk/festas.txt.
public static class Fest
{
    public class Ev
    {
        public string id, name, icon, col, where, what, radio, today; public int d0, days; public float open, close; public Vector3 at;
        /// First day of the running or next one, counted from a day.
        public int From(int day) { for (int k = 0; k <= Month; k++) if (On(day + k) == this) { int d = day + k; while (d > 1 && On(d - 1) == this && k == 0) d--; return d; } return day; }
    }
    public const int Month = 28; public static readonly Vector3 Largo = new Vector3(-121.5f, 0, 33), Praca = new Vector3(-84, .16f, 262);
    /// Bare earth beside the church where the parties take place (Town keeps plants away from it).
    public static readonly Rect Ground = Rect.MinMaxRect(-131.5f, 18.5f, -111.6f, 47);
    public static readonly Ev Show = new Ev { id = "expo", name = "Exposição de Carros", icon = "emoji_events", col = "ffb52e", where = "Praça do Centro", what = "Inscreva um carro ou uma moto seus e enfrente os jurados.", open = 9, close = 17, at = Praca, days = 1, radio = "Alô, Vila! Amanhã, sábado, tem Exposição de Carros na Praça do Centro, das 9 às 17. Lava esse carro, minha gente!", today = "Hoje é sábado de Exposição! Praça do Centro, das 9 às 17. Jurado bravo, prêmio em dinheiro e pastel na praça!" };
    public static readonly Ev[] Parties = {
        new Ev { id = "fusca", name = "Festa do Fusca", icon = "directions_car", col = "6fc3df", d0 = 3, days = 2, open = 10, close = 24, at = Largo, where = "Largo da Igreja", what = "Fusca de toda cor, empurra-empurra, quiz e pastel.", radio = "Amanhã começa a Festa do Fusca, no Largo da Igreja! Dois dias de motor atrás e alegria na frente!", today = "Tem Festa do Fusca no Largo da Igreja! Leve moedas, buzina e paciência para ouvir história!" },
        new Ev { id = "carnaval", name = "Carnaval da Vila", icon = "celebration", col = "e86ad0", d0 = 10, days = 2, open = 10, close = 24, at = Largo, where = "Largo da Igreja", what = "O bloco Unidos do Escapamento, trio elétrico em cima da Kombi, confete.", radio = "Amanhã é Carnaval! O bloco Unidos do Escapamento sai no Largo da Igreja. A Kombi do trio já está tossindo de emoção!", today = "É Carnaval na Vila! Marchinha, confete e a Kombi mais barulhenta do Brasil, no Largo da Igreja!" },
        new Ev { id = "junina", name = "Festa Junina", icon = "local_fire_department", col = "ff8a3a", d0 = 17, days = 2, open = 10, close = 24, at = Largo, where = "Largo da Igreja", what = "Fogueira, quadrilha, pescaria, correio elegante, canjica e pamonha.", radio = "Amanhã tem arraial no Largo da Igreja! Fogueira, quadrilha e canjica. Quem não tem par, a gente arruma!", today = "Olha o arraial! Fogueira acesa no Largo da Igreja, pamonha quentinha e correio elegante para os tímidos!" },
        new Ev { id = "natal", name = "Natal da Vila", icon = "park", col = "3fb56a", d0 = 24, days = 2, open = 10, close = 24, at = Largo, where = "Largo da Igreja", what = "A árvore grande, embrulho solidário e o Papai Noel de carro antigo, às 17h.", radio = "Amanhã a Vila acende a árvore de Natal no Largo da Igreja. E o Papai Noel vem de Opala, se o Opala quiser!", today = "É Natal na Vila! Às 17 horas o Papai Noel chega de Opala vermelho no Largo da Igreja. Torçam pela bateria!" } };
    public static IEnumerable<Ev> All { get { yield return Show; foreach (var p in Parties) yield return p; } }
    public static Ev Get(string id) { foreach (var e in All) if (e.id == id) return e; return null; }
    public static readonly string[] Week = { "seg", "ter", "qua", "qui", "sex", "sáb", "dom" };
    public static int Dom(int day) { return (day - 1) % Month + 1; }
    public static Ev On(int day) { if (day < 1) return null; int d = Dom(day); if (Shelf.Weekday(day) == 5) return Show; /* Saturday */ foreach (var p in Parties) if (d >= p.d0 && d < p.d0 + p.days) return p; return null; }
    static int Day { get { return Game.I.day; } } static float Hour { get { return Game.I.hour; } }
    /// People, music and games.
    public static bool Open(Ev e) { return e != null && On(Day) == e && Hour >= e.open && Hour < e.close; }
    public static bool Open(string id) { return Open(Get(id)); }
    /// Decorations: from early morning of the first day until everybody has gone home.
    public static Ev Up { get { var e = On(Day); if (e == null || On(Day - 1) != e && Hour < 6 || On(Day + 1) != e && Hour >= e.close + (e == Show ? 1 : 0)) return null; return e; } }
    /// Days until the event opens (0 = today or running).
    public static int Until(Ev e) { for (int k = 0; k <= Month; k++) if (On(Day + k) == e && !(k == 0 && Hour >= e.close)) return k; return Month; }
    public static string When(Ev e)
    {
        if (Open(e)) return "agora, até as " + (e.close >= 24 ? "0" : e.close.ToString("0")) + "h"; int k = Until(e); string h = "às " + e.open.ToString("0") + "h"; return k == 0 ? "hoje, " + h : k == 1 ? "amanhã, " + h : Shelf.DayName(Day + k) + ", daqui a " + k + " dias";
    }

    // ---------- telling everybody ----------
    static float tick;
    public static void Tick(float dt)
    {
        if ((tick -= dt) > 0) return; tick = 1; var g = Game.I; if (g.Busy || g.player.Driving && g.player.car.radio < 0 && g.hour < 11 || !Quests.Done("tutorial")) return; if (g.hour < 7.5f || g.hour > 21) return;
        var now = On(Day); var next = On(Day + 1); if (now != null && now == On(Day - 1)) now = null; if (next == On(Day)) next = null; if (now != null && Hour < now.close - 1.5f) Tell("annt", now, now.today); else if (next != null) Tell("anny", next, next.radio);
    }
    static void Tell(string key, Ev e, string line)
    {
        if (Story.V(key) == Day) return; Story.Set(key, Day); Game.I.Speak("Rádio Vila FM", line); Game.I.Say(e.name + ": " + When(e) + ", " + e.where + ". Calendário no caderno [J] e no PC.", Kit.Hex(e.col)); StoryBus.Fire("fest_news:" + e.id, Day);
    }

    // ---------- map ----------
    static readonly WorldMap.Mark mark = new WorldMap.Mark();
    /// Extra pin on the map: today's event, or the one of tomorrow.
    public static WorldMap.Mark Pin { get { var e = Up ?? (Until(Show) <= 1 ? Show : Parties.FirstOrDefault(p => Until(p) <= 1)); if (e == null) return null; mark.name = e.name; mark.icon = e.icon; mark.p = e.at; mark.c = Kit.Hex(e.col); mark.sub = When(e) + " • " + e.where; return mark; } }

    // ---------- the page (notebook, PC, posters) ----------
    static Ev sel;
    /// Draws the month and the next dates into any light coloured rectangle.
    public static void Page(Rect r)
    {
        var ink = Kit.Hex("4a2a3a"); int d0 = Day - Dom(Day) + 1; float top = r.y + 6, cw = Mathf.Min(102, r.width * .56f / 7), ch = Mathf.Min(96, (r.height - 150) / 4); UI.T(new Rect(r.x, top, 600, 40), "Calendário da Vila", UI.PaperH, 32, null, ink); UI.T(new Rect(r.x, top + 42, 700, 30), "Hoje: " + Shelf.DayName(Day) + ", dia " + Day, UI.PaperS, 20, null, ink); top += 84;
        for (int i = 0; i < 7; i++) UI.T(new Rect(r.x + i * cw, top, cw, 26), Week[i], UI.PaperS, 18, TextAnchor.MiddleCenter, ink); top += 28;
        for (int i = 0; i < Month; i++)
        {
            int day = d0 + i; var e = On(day); var c = new Rect(r.x + i % 7 * cw + 2, top + i / 7 * ch + 2, cw - 4, ch - 4); bool now = day == Day, past = day < Day; UI.Chip(c, e != null ? Color.Lerp(Kit.Hex(e.col), Color.white, past ? .75f : .25f) : new Color(1, 1, 1, past ? .25f : .6f), 8);
            if (now) { UI.Rect(new Rect(c.x, c.yMax - 6, c.width, 6), UI.Pink); UI.Rect(new Rect(c.x, c.y, 4, c.height), UI.Pink); } UI.T(new Rect(c.x + 10, c.y + 4, 60, 28), day.ToString(), UI.PaperH, now ? 24 : 20, null, past ? new Color(ink.r, ink.g, ink.b, .45f) : ink);
            if (e != null) { UI.Icon(new Rect(c.center.x - 20, c.y + 24, 40, 40), e.icon, past ? new Color(ink.r, ink.g, ink.b, .4f) : ink, 34); if (UI.Hit(c)) sel = e; }
        }
        float x = r.x + cw * 7 + 26, w = r.xMax - x - 8, y = r.y + 10; UI.T(new Rect(x, y, w, 34), "Próximas datas", UI.PaperH, 25, null, ink); y += 40; var list = All.OrderBy(Until).ToList();
        foreach (var e in list)
        {
            var b = new Rect(x, y, w, 0); float h = UI.Height(e.what, UI.PaperS, w - 66) + 62; b.height = h; UI.Chip(b, sel == e ? Color.Lerp(Kit.Hex(e.col), Color.white, .45f) : new Color(1, 1, 1, .5f), 8); UI.Chip(new Rect(b.x + 8, b.y + 10, 42, 42), Kit.Hex(e.col), 8); UI.Icon(new Rect(b.x + 8, b.y + 10, 42, 42), e.icon, ink, 30);
            UI.T(new Rect(b.x + 60, b.y + 6, w - 66, 28), e.name, UI.PaperH, 21, null, ink); UI.T(new Rect(b.x + 60, b.y + 32, w - 66, 26), When(e), UI.PaperS, 17, null, Kit.Hex("b03a6a")); GUI.Label(new Rect(b.x + 60, b.y + 54, w - 66, h - 56), e.what, UI.PaperS); if (UI.Hit(b)) sel = e; y += h + 8;
        }
        if (sel != null && y + 60 < r.yMax && UI.Button(new Rect(x, y + 4, Mathf.Min(330, w), 52), "Caminho até " + (sel == Show ? "a praça" : "o largo"), true, true, "place", 19)) { Route.To(sel.at); Game.I.Say("Caminho traçado no mapa: " + sel.where + ".", UI.Yellow); }
    }
    /// The same page on a wall calendar or a poster.
    public class Panel : IPanel { readonly float t0 = Time.unscaledTime; public void OnClose() { } public void Draw() { UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(.05f, .02f, .07f, .55f)); var p = new Rect(250, 110 + (1 - UI.Pop(t0)) * 40, 1420, 830); UI.CreamPanel(p); Page(new Rect(p.x + 50, p.y + 40, p.width - 130, p.height - 80)); if (UI.Close(p)) Game.I.Close(); } }

    /// Developer: jump to the day and hour of an event.
    public static void Jump(string id, float hour = -1) { var e = Get(id); var g = Game.I; int d = e.From(g.day); if (d < g.day || d == g.day && g.hour > e.close) d = e.From(g.day + 1); g.day = d; g.hour = hour < 0 ? e == Show ? 9.2f : 18.2f : hour; FestDirector.I.Rush(); g.player.Teleport(e.at + (e == Show ? new Vector3(-17, .2f, 0) : new Vector3(11.5f, .3f, -8)), e == Show ? 90 : -75); }
}
