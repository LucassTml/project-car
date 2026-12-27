using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Marks from the real state of a car: every part, paint, dirt, kits, looks, exhaust and what the engine gives.
public class ShowSheet
{
    public float orig, prep, som, visual, geral, cond, power; public readonly List<KeyValuePair<string, string>> bad = new List<KeyValuePair<string, string>>(); public readonly List<string> good = new List<string>(); public string car;
    public float Of(string cat) { return cat == "orig" ? orig : cat == "prep" ? prep : cat == "som" ? som : cat == "visual" ? visual : geral; }
    void Bad(string k, string part = null) { bad.Add(new KeyValuePair<string, string>(k, part)); }
    static float C01(float v) { return Mathf.Clamp01(v); }
    /// Paint of the factory (or very close to it).
    static bool Factory(Car c) { var p = c.Paint; var d = c.def.color; return Mathf.Abs(p.r - d.r) + Mathf.Abs(p.g - d.g) + Mathf.Abs(p.b - d.b) < .16f; }
    static readonly string[] looks = { "rodas", "volante", "capa", "espelho", "painel", "neon", "tip", "vidro", "adesivo", "faixa" };

    /// rev = how far the engine was revved while the judges listened (share of the red line), -1 = nobody asked.
    public static ShowSheet Rate(Car c, string cat = "geral", float rev = -1)
    {
        var s = new ShowSheet { car = c.def.name }; int n = 0, miss = 0, loose = 0, other = 0; float sum = 0, eng = 0, chs = 0; int ne = 0, nc = 0; Slot worst = null, worstC = null, lost = null, slack = null, foreign = null; Assembly aw = null, awc = null, al = null, asl = null, af = null;
        foreach (var a in new Assembly[] { c.motor, c })
        {
            if (!a) continue; foreach (var q in a.slots)
            {
                n++; float v = q.part ? q.Cond : 0; sum += v; bool m = a == c.motor; if (m) { eng += v; ne++; } else { chs += v; nc++; } if (!q.part) { miss++; lost = q; al = a; continue; }
                if (m && (worst == null || v < worst.Cond)) { worst = q; aw = a; } if (!m && (worstC == null || v < worstC.Cond)) { worstC = q; awc = a; } if (!q.Tight) { loose++; slack = q; asl = a; } if (Mathf.Abs(q.part.def.quality - 1) > .001f || !q.RightTag) { other++; foreign = q; af = a; }
            }
        }
        float cond = n > 0 ? sum / n : 0, engine = ne > 0 ? eng / ne : 0, chassis = nc > 0 ? chs / nc : 0; bool noMotor = !c.motor; if (noMotor) cond *= .5f; s.cond = cond; int tune = c.motor ? c.Faults().Count(f => !f.Contains(":")) : 0; float trouble = Mathf.Min(3.2f, miss * .5f + loose * .22f + tune * .25f + (noMotor ? 2 : 0));
        float clean = 1 - C01(c.dirt), metal = 1 - C01(c.rust), genuine = n > 0 ? 1 - C01(other / (n * .5f)) : 0, kits = c.mods.Count; bool paint = Factory(c) && string.IsNullOrEmpty(c.livery) && c.Look("faixa") == null && c.Look("adesivo") == null && c.StylePoints == 0; int year; int.TryParse(c.def.year.Substring(0, Mathf.Min(4, c.def.year.Length)), out year); float old = year > 0 ? C01((2000 - year) / 35f) : .5f;
        // --- original
        s.orig = 10 * (.36f * cond + .20f * genuine + .14f * C01(1 - kits * .3f) + .10f * (paint ? 1 : .25f) + .10f * metal + .10f * old) * (.72f + .28f * clean) - trouble;
        // --- tuned: what the engine really gives, measured when it runs, otherwise judged by its parts
        var spec = PartDB.Engines[c.def.engine]; float health = noMotor ? 0 : c.motor.running ? C01(c.motor.power) : Mathf.Pow(engine, .6f) * (miss > 0 && al == c.motor ? .3f : 1); s.power = c.CvNow * health; float per = s.power / Mathf.Max(.08f, c.TargetMass / 1000) / (c.Moto ? 2.3f : 1), gain = c.CvNow / spec.hp - 1; float parts = c.motor ? c.motor.slots.Count(q => q.part && q.part.def.quality > 1.01f) / Mathf.Max(1f, c.motor.slots.Count) : 0; int run = c.mods.Count(m => m == "freios" || m == "pneus" || m == "suspensao" || m == "gaiola" || m == "leve" || m == "intercooler");
        s.prep = 10 * (.34f * C01(Mathf.Log(Mathf.Max(1, per / 45)) / Mathf.Log(7.5f)) + .24f * C01(gain / .7f) * health + .14f * C01(run / 4f) + .08f * C01(parts * 2) + .20f * cond) - trouble;
        // --- sound
        var ex = c["exhaust"]; float pipe = ex == null ? .7f : ex.part ? C01(ex.Cond * 1.3f) : 0; float voice = spec.n >= 8 ? 1 : spec.n >= 6 ? .85f : spec.arch == "B" ? .7f : c.Moto && spec.n >= 4 ? .85f : c.Moto ? .5f : .6f; bool on = c.motor && c.motor.running; float cough = on ? c.motor.missLevel : 0;
        s.som = 10 * (.24f * voice + .24f * pipe + (c.Mod("escape") ? .20f : .05f) + (c.Mod("weber") ? .06f : 0) + (c.Mod("turbo") || c.Mod("blower") ? .08f : 0) + (c.Look("tip") != null ? .02f : 0) + .12f * engine + (rev < 0 ? .06f : on ? .04f + .06f * C01(rev / .75f) : 0)) * (1 - .5f * C01(cough * 2)) - trouble * .7f; if (noMotor) s.som = 0;
        // --- looks
        int nice = looks.Count(l => c.Look(l) != null) + (string.IsNullOrEmpty(c.livery) ? 0 : 1) + (c.Mod("aerofolio") ? 1 : 0) + (c.Mod("suspensao") ? 1 : 0) + (c.Mod("bancos") ? 1 : 0) + c.StylePoints; s.visual = 10 * (.24f * clean + .18f * metal + .10f * chassis + .08f * cond + .30f * C01(nice / (c.Moto ? 2f : 6f)) + (paint ? .04f + .05f * old : .10f)) - Mathf.Min(1.5f, miss * .4f);
        float best = Mathf.Max(s.orig, s.prep); s.geral = .38f * best + .2f * s.visual + .16f * s.som + 2.6f * cond * (.7f + .3f * clean) - trouble * .3f;
        s.orig = Mathf.Clamp(s.orig, 0, 10); s.prep = Mathf.Clamp(s.prep, 0, 10); s.som = Mathf.Clamp(s.som, 0, 10); s.visual = Mathf.Clamp(s.visual, 0, 10); s.geral = Mathf.Clamp(s.geral, 0, 10);
        // --- words: the most useful first, for the class the car stands in
        if (noMotor) s.Bad("falta", "o motor"); else if (miss > 0) s.Bad("falta", al.Label(lost)); if (cat == "som" && !on && !noMotor) s.Bad("mudo"); if (loose > 0) s.Bad("solta", asl.Label(slack)); if (tune > 0) s.Bad("ajuste");
        if (worst != null && worst.Cond < .55f) s.Bad("peca", aw.Label(worst)); if (cat == "som" && pipe < .6f) s.Bad("escaper"); if (cat == "som" && !c.Mod("escape")) s.Bad("escapef"); if (cat == "som" && cough > .12f) s.Bad("falha"); if (c.dirt > .22f) s.Bad("sujo"); if (c.rust > .15f) s.Bad("ferrugem");
        if (cat == "orig") { if (kits > 0) s.Bad("kit"); if (other > 0) s.Bad("paralela", af.Label(foreign)); if (!paint) s.Bad("cor"); } if (cat == "prep" && s.prep < 8.5f) s.Bad("fraco"); if ((cat == "visual" || cat == "geral") && nice < 4) s.Bad("simples"); if (worstC != null && worstC.Cond < .6f) s.Bad("chassis", awc.Label(worstC)); if (worst != null && worst.Cond >= .55f && worst.Cond < .85f) s.Bad("peca", aw.Label(worst));
        if (cond > .88f && trouble < .3f) s.good.Add("cond"); if (cat == "orig" && kits == 0 && genuine > .95f) s.good.Add("orig"); if (cat != "orig" && gain > .3f && health > .6f) s.good.Add("forca"); if (s.som > 7.4f) s.good.Add("som"); if (c.dirt < .08f && c.rust < .05f) s.good.Add(cat == "visual" ? "brilho" : "limpo"); if (nice >= 4) s.good.Add("estilo"); if (s.good.Count == 0 && s.Of(cat) > 6) s.good.Add("geral"); return s;
    }
    /// Marks of one of the other cars at a level; the same all day.
    public static float Rival(ShowTalk.Rival r, string cat, float level, int day) { float b = r.Of(cat), h = Town.Hash(day * .37f + b, Array.IndexOf(ShowTalk.Rivals, r) * 1.7f + cat.Length) - .5f; return Mathf.Clamp(b + (9.45f - b) * (1 - Mathf.Exp(-level * .16f)) + h * .9f, 2, 9.8f); }
}
