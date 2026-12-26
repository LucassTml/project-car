using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Engine pallets in the workshop, the welding corner for home-made mounts, and the slow effects of swaps and rare parts on every car.
public class SwapWorld : MonoBehaviour
{
    public class Pallet { public Transform t; public Motor m; public string quest = ""; }
    public static SwapWorld I; public static readonly List<Pallet> Pallets = new List<Pallet>(); static readonly Vector3[] Spots = { new Vector3(1.75f, .01f, 20.75f), new Vector3(.35f, .01f, 20.75f) };
    static string standQuest = ""; float t, said = -99;

    public static void Build(Transform root)
    {
        I = new GameObject("SwapWorld").AddComponent<SwapWorld>(); Pallets.Clear(); var wood = Kit.Pbr("wooden_planks", .8f, Kit.Hex("d9b98a"), .7f);
        foreach (var p in Spots)
        {
            var n = Kit.Node(root, p, "palete").transform; var st = Kit.Node(n, Vector3.zero, "st").transform; for (int i = 0; i < 6; i++) Kit.Box(st, new Vector3(0, .125f, -.42f + i * .168f), new Vector3(1, .022f, .12f), wood, false); foreach (float x in new[] { -.44f, 0, .44f }) { Kit.Box(st, new Vector3(x, .065f, 0), new Vector3(.09f, .09f, .94f), wood, false); Kit.Box(st, new Vector3(x, .012f, 0), new Vector3(.1f, .018f, .96f), wood, false); }
            foreach (float z in new[] { -.16f, .16f }) Kit.Box(st, new Vector3(0, .155f, z), new Vector3(.34f, .036f, .07f), wood, false); Town.Merge(st, 0); Deco.Col(n, new Vector3(0, .07f, 0), new Vector3(1, .14f, .96f)); var pal = new Pallet { t = n }; Pallets.Add(pal); var z2 = Kit.Trigger(n, new Vector3(0, .1f, -.5f), new Vector3(1, .22f, .12f), "palete_uso"); Simple.On(z2.gameObject, () => Prompt(pal), q => Use(pal), 3);
        }
        var w = Kit.Trigger(root, new Vector3(-7.3f, .55f, 19.9f), new Vector3(.7f, 1.1f, .7f), "solda"); Simple.On(w.gameObject, () => "[E] Soldar coxins caseiros   chapa " + Game.Brl(220) + ", 3 horas\n<color=#e5daed>encaixam qualquer troca de motor, mas tremem</color>", q => Weld(), 3);
        SaveGame.Register("swap", ToJson, FromJson); Services.Add("caio", "Troca de motor: kits e conselho", () => Game.I.Open(new SwapPanel(0)), () => Story.Has("golruns")); Services.Add("tiao", "Tem motor inteiro?", () => Game.I.Open(new SwapPanel(1)), () => Story.Has("golruns")); RareWorld.Build(root);
    }
    static void Weld()
    {
        var g = Game.I; if (g.player.held) { g.Say("Solte o que está na mão antes de soldar."); return; } if (!g.Pay(220, "Chapa e eletrodo")) return; g.hour += 3; g.fade = 1; g.fatigue = Mathf.Min(100, g.fatigue + 12); Sfx.Play("bolt"); g.player.Pick(ModItem.Make("coxinsc", g.player.transform.position + Vector3.up)); g.Say("Três horas, duas bolhas no dedo e quatro coxins tortos. Mas são seus.", UI.Yellow);
    }

    // ---------------- pallets
    static string Prompt(Pallet p)
    {
        var s = Workshop.OnStand; string a = p.m ? Swap.Name(p.m.spec) + ", " + p.m.spec.hp.ToString("F0") + " cv" : null; if (!p.m && !s) return "Palete de motor, vazio\n<color=#e5daed>guarda o motor que está no cavalete</color>"; if (p.m && s) return "Palete: " + a + "\n[E] Trocar com o motor do cavalete"; return p.m ? "Palete: " + a + "\n[E] Levar para o cavalete" : "[E] Passar o motor do cavalete para o palete";
    }
    static void Use(Pallet p)
    {
        if (Game.I.player.held) { Game.I.Say("Para mexer em motor, mãos livres."); return; } var s = Workshop.OnStand; if (!s && !p.m) { Sfx.Play("error", .5f); return; } if (s && !s.Has("block") && s.slots.All(x => !x.part)) { Destroy(s.gameObject); s = null; Workshop.OnStand = null; }
        var m = p.m; string q = p.quest; Workshop.OnStand = null; p.m = null; p.quest = ""; if (s) Put(p, s, standQuest); standQuest = q; if (m) Workshop.PutOnStand(m); Sfx.At("shutter", p.t.position, .7f); Game.I.fade = .8f;
    }
    static void Put(Pallet p, Motor m, string quest) { p.m = m; p.quest = quest ?? ""; m.car = null; m.stand = p.t; m.transform.SetParent(p.t, false); m.transform.localPosition = new Vector3(0, m.Small ? .17f : .25f, .04f); m.transform.localRotation = Quaternion.Euler(0, 180, 0); m.transform.localScale = Vector3.one; }
    public static Pallet Free { get { return Pallets.Find(p => !p.m); } }
    /// A used engine arrives. False when there is no room.
    public static bool Deliver(string eng, float cond, string quest = "") { var p = Free; if (p == null) return false; Put(p, Swap.Make(eng, cond, p.t), quest); return true; }
    public static void Sell(Pallet p) { if (!p.m) return; float v = Value(p.m); Game.I.Earn(v, "Motor usado: " + Swap.Name(p.m.spec)); Destroy(p.m.gameObject); p.m = null; p.quest = ""; }
    /// What Seu Tião pays: every part counts by its condition.
    public static float Value(Motor m) { float a = 0, b = 0; foreach (var s in m.slots) { float w = PartDB.Right(s.def).price; b += w; if (s.part && s.part.cond > .05f) a += w * s.part.cond; } return Mathf.Round(Swap.Price(m.spec) * .55f * (b > 0 ? a / b : 0) * (m.seized ? .5f : 1) / 10) * 10; }
    /// The donor engine of a job that was given back.
    public static void TakeBack(string quest) { foreach (var p in Pallets) if (p.m && p.quest == quest) { Destroy(p.m.gameObject); p.m = null; p.quest = ""; } if (standQuest == quest && Workshop.OnStand) { Destroy(Workshop.OnStand.gameObject); Workshop.OnStand = null; } if (standQuest == quest) standQuest = ""; }
    /// The job is done: what is left over stays in the workshop.
    public static void Keep(string quest) { foreach (var p in Pallets) if (p.quest == quest) p.quest = ""; if (standQuest == quest) standQuest = ""; }
    public static Vector3? Where(string quest) { foreach (var p in Pallets) if (p.m && p.quest == quest) return p.t.position + Vector3.up * .9f; return standQuest == quest && Workshop.OnStand ? Workshop.Stand.position + Vector3.up * .6f : (Vector3?)null; }
    public static bool OnStand(string quest) { return standQuest == quest && Workshop.OnStand; }

    // ---------------- save
    [Serializable] class SPal { public int i; public string motor, quest; } [Serializable] public class SLoan { public string quest, eng, motor, parts; public List<string> mods; public bool has, hood; } [Serializable] class Data { public List<SPal> pal = new List<SPal>(); public string stand = ""; public List<SLoan> loans = new List<SLoan>(); }
    static readonly List<SLoan> loans = new List<SLoan>();
    static string ToJson() { var d = new Data { stand = standQuest }; for (int i = 0; i < Pallets.Count; i++) if (Pallets[i].m) d.pal.Add(new SPal { i = i, motor = SaveGame.MotorText(Pallets[i].m), quest = Pallets[i].quest }); foreach (var q in SwapJobs.Ids) { var c = Minis.Get(q); if (c) d.loans.Add(new SLoan { quest = q, eng = c.def.engine, has = c.motor, motor = c.motor ? SaveGame.MotorText(c.motor) : "", parts = SaveGame.PartsText(c), mods = c.mods.ToList(), hood = c.hoodOpen }); } return JsonUtility.ToJson(d); }
    static void FromJson(string js)
    {
        foreach (var p in Pallets) { if (p.m) Destroy(p.m.gameObject); p.m = null; p.quest = ""; } standQuest = ""; loans.Clear(); if (string.IsNullOrEmpty(js)) return; var d = JsonUtility.FromJson<Data>(js); standQuest = d.stand ?? ""; loans.AddRange(d.loans); foreach (var s in d.pal) if (s.i < Pallets.Count) Put(Pallets[s.i], SaveGame.MotorFrom(s.motor, Pallets[s.i].t), s.quest);
    }
    /// The state a borrowed car had when the game was saved (once).
    public static SLoan TakeLoan(string quest) { var l = loans.Find(x => x.quest == quest); loans.Remove(l); return l; }

    void Update()
    {
        if (!Game.I || Game.I.title || Game.I.paused) return; if (!Workshop.OnStand) standQuest = ""; t += Time.deltaTime; if (t < .25f) return; float dt = t; t = 0; var all = Car.All;
        for (int i = 0; i < all.Count; i++)
        {
            var c = all[i]; if (!c) continue; c.SwapTick(dt); if (!c.Swapped || !c.motor) continue; var m = c.motor;
            if (m.running && c.driver && c.CoolK < .85f && m.temp > 108 && Time.time - said > 60) { said = Time.time; Game.I.Say("O ponteiro não para de subir: o radiador é pequeno para esse motor.", UI.Yellow); }
            if (m.running && c.owned) { string k = "swapran_" + c.def.id + "_" + c.def.engine; if (!Story.Has(k)) { Story.Set(k); Game.I.rep = Mathf.Min(100, Game.I.rep + 3); Game.I.Say(c.def.name + " com motor " + Swap.Name(m.spec) + ": pegou!  Reputação +3", UI.Green); Sfx.Play("win"); StoryBus.Fire("swap_run:" + c.def.id + ":" + c.def.engine); } }
        }
    }
}
