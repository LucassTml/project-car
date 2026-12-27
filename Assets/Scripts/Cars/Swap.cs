using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Engine swaps: which engine goes into which car, what it needs, and what it costs in weight, heat and wear.
/// A swapped car carries a copy of its CarDef with the other engine in it (CarDef.stock points back), so everything that asks for car.def.engine gets the engine that is really fitted.
public static class Swap
{
    /// Kits only this job needs. They are fitted like the tuning kits (carry to the car, hold E) and live in car.mods.
    public static readonly ModDef[] Kits = {
        new ModDef { id = "coxins", name = "Kit de coxins e flange", what = "Suportes e flange de câmbio usinados. Sem isso, outro motor nem encosta no cofre.", icon = "extension", price = 890, moto = true },
        new ModDef { id = "coxinsc", name = "Coxins caseiros", what = "Chapa, solda e fé. Encaixa igual, mas treme, e o que treme se solta.", icon = "construction", price = 220, moto = true },
        new ModDef { id = "agua", name = "Kit de água para carro a ar", what = "Suporte do radiador na frente e canos por baixo do assoalho, para pôr motor a água onde só havia vento.", icon = "water_drop", price = 980 },
        new ModDef { id = "radg", name = "Radiador de três fileiras", what = "Troca muito mais calor. Quase obrigatório quando o motor novo é bem mais forte que o velho.", icon = "device_thermostat", price = 1150 },
        new ModDef { id = "embr", name = "Embreagem e semieixos reforçados", what = "Para o torque chegar ao chão sem moer o que está no caminho.", icon = "album", price = 1480 } };
    public static ModDef KitOf(string id) { foreach (var k in Kits) if (k.id == id) return k; return null; }
    static EngineSpec E(string id) { return PartDB.Engines[id]; }

    // ---------------- the definition of a car with another engine
    static readonly Dictionary<string, CarDef> made = new Dictionary<string, CarDef>();
    public static CarDef Def(CarDef d, string eng)
    {
        d = d.Stock; if (string.IsNullOrEmpty(eng) || eng == d.engine || !PartDB.Engines.ContainsKey(eng)) return d; CarDef c; string k = d.id + "+" + eng; if (made.TryGetValue(k, out c)) return c;
        c = d.Copy(); c.stock = d; c.engine = eng; var a = E(d.engine); var b = E(eng); c.mass = Mathf.Round(d.mass + Mass(b) - Mass(a));
        // longer gearing for a strong or lazy engine, shorter for one that screams
        c.gr = d.gr * Mathf.Pow(b.redline / a.redline, .6f) * Mathf.Pow(a.torque / b.torque, .25f); float worth = (d.price + .75f * (Price(b) - Price(a))) * (d.price > 100000 ? .9f : 1); c.price = Mathf.RoundToInt(Mathf.Max(d.price * .7f, worth) / 50) * 50; return made[k] = c;
    }
    /// Weight of a dressed engine with its gearbox, kg.
    public static float Mass(EngineSpec e) { switch (e.arch) { case "S": return 20 + e.disp * 75; case "B": return 95 + e.disp * 10; case "F": return 115 + e.disp * 26; case "V": return 130 + e.disp * 21; default: return 58 + e.n * 10 + e.disp * 22; } }
    /// What a good used engine costs.
    public static float Price(EngineSpec e) { return Mathf.Round((900 + 20 * e.hp) * Mathf.Sqrt(e.pf) * (e.efi ? 1.15f : 1) / 50) * 50; }
    public static string Name(EngineSpec e) { int i = e.title.IndexOf(" ("); return i > 0 ? e.title.Substring(0, i) : e.title; }
    static float Top(EngineSpec e) { return e.arch == "S" ? .47f : e.arch == "I" ? e.efi ? .52f : .64f : .60f; }

    // ---------------- does it go in?
    /// null = it can be made to fit, otherwise the plain reason.
    public static string Blocked(CarDef car, EngineSpec e)
    {
        var d = car.Stock; if (e.id == d.engine) return null; var o = E(d.engine); string nm = Short(d);
        if (d.kind == Kind.Moto) { if (e.arch != "S") return "Motor de carro em moto? O quadro dobra antes de você sentar."; if (e.n > 1 || o.n > 1) return "O quadro foi desenhado em volta do motor dela. Só entre as de um cilindro dá para trocar."; if (e.disp > o.disp * 2.3f) return "Motor grande demais para esse quadro: ele torce na primeira arrancada."; return null; }
        if (e.arch == "S") { if (e.disp < .39f) return "Esse motor carrega uma pizza. Um carro, não."; if (d.mass > 950 || d.kind == Kind.Van) return "Motor de moto quase não tem torque: não tira " + d.mass.ToString("F0") + " kg do lugar. Só em carro bem leve, até 950 kg."; return null; }
        bool flat = e.arch == "B" || e.arch == "F";
        if (d.rear) { if (flat) return null; if (e.arch == "V") return "Um V8 não passa entre os para-lamas de trás. E o " + nm + " empinaria."; if (e.n > 4) return "Seis em linha atrás do eixo: a polia sai pelo para-choque. Ali só cabe quatro cilindros."; return e.hp / d.mass < .036f ? Weak(e, d) : null; }
        if (flat) return "O câmbio desse motor carrega o diferencial dentro e foi feito para ir atrás do banco. Na frente do " + nm + " não tem onde ligar as rodas.";
        if (d.drive == "FWD" && e.n > 4) return "Tração dianteira: câmbio e semieixos dividem o cofre com o motor. " + (e.arch == "V" ? "Oito" : "Seis") + " cilindros não sobram espaço nem para a mão.";
        if (e.hp / d.mass < .036f) return Weak(e, d); if (Room(d) < .9f * e.Len + .07f) return "Comprido demais: a polia encosta no radiador antes de o câmbio chegar no lugar."; Vector3 p, r; float s; Pose(Def(d, e.id), out p, out r, out s); if (p.y < .15f) return "Alto demais: ou o motor raspa no chão, ou o capô não fecha."; return null;
    }
    static string Weak(EngineSpec e, CarDef d) { return "Fraco demais: " + e.hp.ToString("F0") + " cv para " + d.mass.ToString("F0") + " kg. Na primeira ladeira você desce e empurra."; }
    static string Short(CarDef d) { return d.name.Split('"')[0].Trim(); }
    /// Free length under the bonnet, from the bell housing to the fan.
    static float Room(CarDef d) { bool low = d.id == "miata" || d.id == "supra" || d.id == "rx7" || d.id == "etype"; float rz = d.len / 2 - .22f - (low ? .34f : 0); return rz - .10f - (d.prof[5] + .14f) + (d.trans ? 1 : 0); }
    /// Which kits are still missing on this car for this engine.
    public static List<ModDef> Need(Car c, EngineSpec e)
    {
        var l = new List<ModDef>(); var d = c.def.Stock; if (e.id == d.engine) return l; if (!c.Mod("coxins") && !c.Mod("coxinsc")) l.Add(KitOf("coxins")); if (d.kind != Kind.Moto && e.water && !E(d.engine).water && !c.Mod("agua")) l.Add(KitOf("agua")); return l;
    }
    /// Reason why the hoist will not lower this engine now, or null.
    public static string Why(Car c, EngineSpec e)
    {
        if (e.id == c.def.engine) return null; if (c.job != null) return "O dono pediu conserto, não outro motor."; if (Minis.IsLoan(c) && !SwapJobs.Wants(c, e.id)) return "Esse carro é emprestado e veio para outro serviço."; if (c.def.id == "gol" && c.owned && !Story.Has("golruns") && !Story.Plain) return "Primeiro o motor do Vovô. Depois que o Gol pegar com ele, a conversa é outra.";
        var b = Blocked(c.def, e); if (b != null) return b; var n = Need(c, e); if (n.Count > 0) return "Falta no carro: " + string.Join(" e ", n.Select(k => k.name.ToLower())) + "."; if (c.Mod("blower") && e.arch != "V") return "O blower só conversa com V8. Com ele no carro, esse motor não entra."; return null;
    }
    /// For Car.ModBlocked: rules of the swap kits.
    public static string KitBlocked(Car c, string id)
    {
        if (KitOf(id) == null) return null; if (id == "agua") { if (c.Moto) return "Moto, com radiador de carro? Só se for para fazer café."; if (E(c.def.Stock.engine).water) return "O " + c.def.name + " já nasceu com água."; } if (id == "coxinsc" && c.Mod("coxins")) return "O kit usinado já está no lugar, e é melhor."; if (id == "radg" && !E(c.def.engine).water && !c.Mod("agua")) return "Motor a ar não tem radiador de água para trocar."; return null;
    }

    // ---------------- where it sits
    public static void Pose(CarDef d, out Vector3 p, out Vector3 rot, out float scale)
    {
        const float K = .9f; var o = E(d.Stock.engine); var e = E(d.engine); scale = K; float z0 = d.rear ? -d.wb / 2 - .36f + d.ax : d.trans ? d.prof[5] + .42f : d.prof[5] + o.Len / 2 * K + .14f, y = d.rear ? .2f : .25f; rot = new Vector3(0, d.rear ? 180 : d.trans ? 90 : 0, 0); p = new Vector3(d.trans ? .16f : 0, y, z0); if (d.stock != null) Settle(d, o, e, K, z0, y, ref p, ref rot); Fit(d, e, ref p, ref scale);
    }
    /// Bodies whose lid leaves less room than the plain rule expects: shift (up, forward) and size of the engine. Checked by the "poke" self-test.
    static void Fit(CarDef d, EngineSpec e, ref Vector3 p, ref float scale)
    {
        if (d.id == "fusca") { bool flat = e.arch == "B" || e.arch == "F"; scale *= flat ? .93f : .86f; p.z += flat ? .075f : .12f; p.y -= flat ? .015f : .02f; } else if (d.rear && e.arch == "I") { bool p9 = d.id == "p911" || d.id == "gt3"; p.z += p9 ? .01f : d.id == "puma" ? .13f : .07f; scale *= p9 || d.id == "puma" ? .90f : .95f; } else if ((d.id == "brasilia" || d.id == "puma") && e.arch == "F") p.z += .04f;
    }
    static void Settle(CarDef d, EngineSpec o, EngineSpec e, float K, float z0, float y, ref Vector3 p, ref Vector3 rot)
    {
        // the bell housing stays where it was; a longer engine grows away from it
        if (d.rear) { p.z = z0 + K / 2 * (o.Len - e.Len); if (e.arch == "I") { rot.z = 38; p.y = .24f; } /* laid on its side, the way the vans of the factory did it */ }
        else { if (!d.trans) p.z = d.prof[5] + e.Len / 2 * K + .14f; float hood = Mathf.Lerp(d.prof[1], d.prof[0], Mathf.Clamp01((p.z + .05f - d.prof[5]) / (d.len / 2 - d.prof[5]))); p.y = Mathf.Min(y, hood - .025f - K * Top(e)); }
    }
    // ---------------- trade-offs in words, for the planner and the prompts
    public static List<string> Notes(CarDef car, EngineSpec e)
    {
        var d = car.Stock; var o = E(d.engine); var l = new List<string>(); var n = Def(d, e.id); float dm = n.mass - d.mass; if (Mathf.Abs(dm) > 8) l.Add((dm > 0 ? "+" : "−") + Mathf.Abs(dm).ToString("F0") + " kg " + (d.rear ? "lá atrás" : "no eixo da frente") + (dm > 40 ? d.rear ? ": a frente fica leve e boba na curva" : ": ele vai querer seguir reto na curva" : dm < -25 ? ": entra na curva mais fácil" : ""));
        if (e.hp > o.hp * 1.25f && e.water) l.Add("o radiador de fábrica foi feito para " + o.hp.ToString("F0") + " cv, e este tem " + e.hp.ToString("F0")); if (e.torque > o.torque * 1.5f) l.Add("embreagem e semieixos vão sofrer com " + e.torque.ToString("F0") + " N·m"); if (e.hp > o.hp * 1.6f) l.Add("os freios continuam os mesmos. Pense nisso antes da descida"); if (e.fuel != o.fuel) l.Add("bebe " + e.fuel + ", e o tanque pode ter " + o.fuel); if (e.arch == "S" && d.kind != Kind.Moto) l.Add("só acorda acima de 6.000 giros"); return l;
    }
    /// A complete used engine, dry, with everything bolted on.
    public static Motor Make(string eng, float cond, Transform p)
    {
        var m = Motor.Create(E(eng), p, Vector3.zero); foreach (var s in m.slots) m.Fill(s, PartDB.Right(s.def), Mathf.Clamp(cond + Random.Range(-.12f, .12f), .33f, 1), s.def.nm); m.Tune(); m.oil = 0; m.oilType = ""; m.coolant = 0; foreach (var s in m.slots) if (s.def.fam == "wires") s.part.Refresh(); return m;
    }
    /// Chassis parts this engine wants and the car does not have in that version (radiator, hoses, exhaust, module...).
    public static List<string> Around(CarDef car, string eng) { var d = car.Stock; var have = new HashSet<string>(PartDB.CarSlots(d).Select(s => s.id + s.cls)); return PartDB.CarSlots(Def(d, eng)).Where(s => !have.Contains(s.id + s.cls)).Select(s => PartDB.Right(s).id).ToList(); }

    // ---------------- the hoist
    public static string HoistText(Car c, Motor m)
    {
        if (m.spec.id == c.def.engine || !c.BayOpen) return null; var w = Why(c, m.spec); return w != null ? "Girafa: " + Name(m.spec) + " no " + c.def.name + "\n<color=#ffc27a>" + w + "</color>" : "[E] Descer o " + Name(m.spec) + " no " + c.def.name + "   <color=#ffe27a>troca de motor</color>";
    }
    /// True when the engine may go in; turns the car into a car with that engine.
    public static bool Ready(Car c, Motor m)
    {
        if (m.spec.id == c.def.engine) return true; var w = Why(c, m.spec); if (w != null) { Game.I.Say(w, Kit.Hex("ffc27a")); Sfx.Play("error"); return false; }
        var l = c.Refit(m.spec.id); Game.I.Say(l.Count == 0 ? "Encaixou. Agora é ligar tudo o que o motor novo pede." : "Não servem no motor novo e ficaram no chão: " + string.Join(", ", l.Select(i => i.def.F.title.ToLower())) + ".", UI.Yellow); StoryBus.Fire("swap:" + c.def.id + ":" + m.spec.id); return true;
    }
}
