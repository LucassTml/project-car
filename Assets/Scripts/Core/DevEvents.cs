using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The event page of the developer tools: click the text box and every event of the game is listed; typing narrows the list down (any part of the name or of the description, small typos forgiven).
public static class DevEvents
{
    class Ev { public string id, what; public float v; public Action run; } static List<Ev> all; static string txt = "", val = "0"; static Vector2 sc; static int sel; static bool wasFocus; static string last;
    static void Make()
    {
        all = new List<Ev>(); Action<string, string, float> A = (id, w, v) => all.Add(new Ev { id = id, what = w, v = v }); Action<string, string, Action> D = (id, w, f) => all.Add(new Ev { id = id, what = w, run = f });
        Rare.Dev_(D); // rare parts, spare engines, swap kits
        // things that change the state of the story directly
        foreach (var q in Quests.Order) { var k = q; D("missao.comecar:" + k.id, "Começar a missão \"" + k.title + "\"", () => Quests.Begin(k.id)); D("missao.concluir:" + k.id, "Dar por concluída \"" + k.title + "\"", () => { Quests.Active.RemoveAll(r => r.def.id == k.id); Story.Set("q_" + k.id); if (k.end != null) k.end(); }); }
        foreach (var j in Campaign.Jobs_) { var k = j; if (k.id != "tutorial") D("cliente.chamar:" + k.id, "E-mail de " + Cast.Name(k.girl) + ": " + k.subject, () => { Story.Set("job_" + k.id, 0); Campaign.Push(k.id); }); }
        foreach (var c in PartDB.Cars) { A("first_start:" + c.id, "Primeira partida: " + c.name, 0); A("car_bought:" + c.id, "Comprou: " + c.name, c.price); A("test_drive:" + c.id, "Rodou 1 km com: " + c.name, 1); A("job_done:" + c.id, "Serviço entregue: " + c.name, 1); }
        foreach (var r in Race.Names()) { A("race_finish:" + r, "Terminou a corrida \"" + r + "\" (valor = posição)", 1); A("race_best:" + r, "Melhor tempo em \"" + r + "\" (valor = segundos)", 60); }
        foreach (var g in Cast.Order) { var k = g; D("amizade:" + k, "Mais um coração com " + Cast.Name(k), () => Story.Love(k, 6)); A("customer:" + k, Cast.Name(k) + " chegou como cliente", 0); }
        foreach (var m in Car.Mods) A("mod:" + m.id, "Instalou: " + m.name, 0); foreach (var f in PartDB.Fam.Values) A("fit:" + f.id, "Encaixou: " + f.title, 0); foreach (var a in new[] { "pastel", "batebate", "capivara", "pecas", "rodovia", "passinho", "pinball" }) A("arcade:" + a, "Pontos no fliperama \"" + a + "\" (valor = pontos)", 5000);
        foreach (var s in new[] { "blackjack_win|Ganhou no blackjack", "blackjack_natural|Blackjack de primeira", "roulette_win|Ganhou na roleta", "slot_jackpot|Jackpot no caça-níquel", "fortune_win|Ganhou no bicho", "dog_sit|Caramelo sentou", "dog_pet|Fez carinho no Caramelo", "dog_paw|Caramelo deu a pata", "photo|Tirou foto", "carwash|Lavou o carro", "tow|Chamou o guincho", "debt_paid|Quitou o IPTU", "ending|Final da história", "hand_on|Puxou o freio de mão", "hand_off|Soltou o freio de mão", "key_off|Desligou a chave", "mines_win|Venceu o Campo Minado", "cans_sold|Vendeu latinhas", "fish_sold|Vendeu peixe", "album_complete|Completou o álbum" }) { var p = s.Split('|'); A(p[0], p[1], 1); }
        D("chuva", "Começar a chover", () => { Weather.Rain = 1; Weather.Wet = 1; Weather.Set(1, 300); }); D("sol", "Parar a chuva", () => { Weather.Set(0, 600); }); D("dia.seguinte", "Pular para amanhã", () => Game.I.Sleep()); D("mensagens", "Mensagens novas no Papinho", Zap.Test); D("quebrar.motor", "O motor mais perto explode", () => { var m = Near(); if (m) m.Boom("BUM! Cortesia do modo dev.", "teste"); }); D("fogo.motor", "O motor mais perto pega fogo", () => { var m = Near(); if (m) m.Ignite("teste"); }); D("desgastar", "Gasta todas as peças do carro mais perto em 20%", () => { var m = Near(); if (m && m.car) foreach (var a in new Assembly[] { m, m.car }) foreach (var s in a.slots) s.Hurt(.2f); });
        foreach (var f in Faults.All) if (!f.quirk && f.kit == null) { var k = f; D("defeito:" + k.id, "No seu carro mais perto: \"" + k.say + "\"", () => { var m = Near(); if (m && m.car && Faults.Fits(k, m.car.def)) k.make(m.car); else Game.I.Say("Esse defeito não serve nesse carro."); }); }
    }
    static Motor Near() { var p = Game.I.player.transform.position; return Car.All.Where(c => c && c.motor).OrderBy(c => (c.transform.position - p).sqrMagnitude).Select(c => c.motor).FirstOrDefault(); }
    static string Plain(string s) { var n = s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD); return new string(n.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()); }
    /// Lower is better; -1 = no match. Words may come in any order; letters may be missing ("rcefin" finds race_finish).
    public static int Score(string id, string what, string q)
    {
        q = Plain(q).Trim(); if (q == "") return 0; string a = Plain(id), b = Plain(what); if (a.StartsWith(q)) return 1; if (a.Contains(q)) return 2 + a.IndexOf(q); if (b.Contains(q)) return 40 + b.IndexOf(q); var w = q.Split(new[] { ' ', ':', '_', '.' }, StringSplitOptions.RemoveEmptyEntries); if (w.Length > 1 && w.All(x => (a + " " + b).Contains(x))) return 80;
        int i = 0, gap = 0; foreach (char c in a) { if (i < q.Length && c == q[i]) i++; else if (i > 0 && i < q.Length) gap++; } if (i == q.Length) return 120 + gap; foreach (var x in w) if (x.Length > 3 && (a + " " + b).Split(' ', ':', '_', '.').Any(y => Near1(x, y))) return 200; return -1;
    }
    static bool Near1(string a, string b) { if (Mathf.Abs(a.Length - b.Length) > 1) return false; int d = 0, i = 0, j = 0; while (i < a.Length && j < b.Length) { if (a[i] == b[j]) { i++; j++; continue; } if (++d > 1) return false; if (a.Length > b.Length) i++; else if (a.Length < b.Length) j++; else { i++; j++; } } return d + (a.Length - i) + (b.Length - j) <= 1; }
    static List<Ev> hits = new List<Ev>();
    static void Fire(Ev e, string raw) { float v; if (!float.TryParse(val.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) v = 0; if (e != null && e.run != null) e.run(); else StoryBus.Fire(raw, v); Game.I.Say("Evento: " + raw, UI.Green); }
    public static void Draw(Rect b, ref float y)
    {
        if (all == null) Make(); UI.T(new Rect(b.x, y, b.width, 30), "Clique na caixa para ver todos os eventos. Escreva para filtrar. ↑ ↓ escolhe, Enter dispara, Tab completa.", UI.Small, 18); y += 34; var ev = Event.current; bool enter = false;
        if (ev.type == EventType.KeyDown && hits.Count > 0) { if (ev.keyCode == KeyCode.DownArrow) { sel = Mathf.Min(sel + 1, hits.Count - 1); ev.Use(); } else if (ev.keyCode == KeyCode.UpArrow) { sel = Mathf.Max(0, sel - 1); ev.Use(); } else if (ev.keyCode == KeyCode.Tab) { txt = hits[sel].id; val = hits[sel].v.ToString("0"); ev.Use(); } else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { enter = true; ev.Use(); } if (sel * 46 < sc.y) sc.y = sel * 46; if (sel * 46 > sc.y + 330) sc.y = sel * 46 - 330; }
        txt = UI.Field(new Rect(b.x, y, 470, 46), txt, 60, "evento, pessoa, carro, peça..."); val = UI.Field(new Rect(b.x + 482, y, 110, 46), val, 9, "valor"); if (txt != last) { last = txt; sel = 0; sc = Vector2.zero; hits = all.Select(e => new { e, s = Score(e.id, e.what, txt) }).Where(x => x.s >= 0).OrderBy(x => x.s).Select(x => x.e).ToList(); }
        var exact = all.Find(e => e.id == txt); if (UI.Button(new Rect(b.x + 604, y, 210, 46), "Disparar", true, txt != "" || enter, "bolt", 20) || enter) { var e = exact ?? (enter && hits.Count > 0 ? hits[sel] : null); Fire(e, e != null ? e.id : txt); } y += 54;
        UI.T(new Rect(b.x, y, b.width, 26), hits.Count + (hits.Count == 1 ? " evento" : " eventos"), UI.Tiny, 16); y += 26; var v = new Rect(b.x, y, b.width, 380); UI.Slot(v); sc = GUI.BeginScrollView(new Rect(v.x + 4, v.y + 4, v.width - 8, v.height - 8), sc, new Rect(0, 0, v.width - 30, hits.Count * 46)); int i0 = Mathf.Max(0, (int)(sc.y / 46) - 1), i1 = Mathf.Min(hits.Count, i0 + 11);
        for (int i = i0; i < i1; i++) { var e = hits[i]; var r = new Rect(0, i * 46, v.width - 30, 44); if (i == sel) UI.Rect(r, new Color(1, .43f, .66f, .25f)); else if (UI.Hover(r) > .2f) UI.Rect(r, new Color(1, 1, 1, .07f)); UI.T(new Rect(12, r.y + 1, 330, 42), e.id, UI.Bold, 18, TextAnchor.MiddleLeft, e.run != null ? UI.Yellow : UI.Cream); UI.T(new Rect(346, r.y + 1, v.width - 390, 42), e.what.Length > 62 ? e.what.Substring(0, 60) + "..." : e.what, UI.Small, 16, TextAnchor.MiddleLeft, Kit.Hex("c9c0cf")); if (UI.Hit(r)) { if (txt == e.id) Fire(e, e.id); else { txt = last = e.id; val = e.v.ToString("0"); sel = i; } } }
        GUI.EndScrollView(); y += 392;
    }
    public static void TestType(string s) { txt = s; }
}
