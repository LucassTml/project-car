using System.Collections.Generic;
using UnityEngine;

/// Slow wear from use and quicker wear from abuse. Normal driving takes many hours of play to finish a part; boiling the engine, living in the red zone, dirty oil or no air filter shorten that a lot.
public static class Aging
{
    /// Hours of normal use from new (100 %) to troublesome (about 35 %).
    static readonly Dictionary<string, float> hours = new Dictionary<string, float> {
        { "plug", 6 }, { "airfilter", 5 }, { "oilfilter", 7 }, { "vbelt", 8 }, { "timingbelt", 13 }, { "timingchain", 40 }, { "tensioner", 16 }, { "waterpump", 24 }, { "alternator", 26 }, { "coil", 14 }, { "coilpack", 15 }, { "distributor", 12 }, { "wires", 11 }, { "fuelpump", 14 }, { "carb", 13 }, { "injectors", 15 }, { "sensor", 24 }, { "throttle", 26 }, { "ecu", 60 }, { "headgasket", 34 }, { "head", 60 }, { "camshaft", 45 }, { "pushrods", 38 }, { "oilpump", 40 }, { "oilcooler", 30 }, { "fanshroud", 60 }, { "mainbearing", 42 }, { "rodbearing", 40 }, { "piston", 48 }, { "crank", 90 }, { "block", 200 }, { "exmanifold", 60 }, { "clutch", 45 }, { "gearbox", 50 }, { "flywheel", 90 }, { "starter", 60 },
        { "battery", 40 }, { "radiator", 60 }, { "hoses", 28 }, { "fan", 36 }, { "thermostat", 28 }, { "fuelline", 20 }, { "exhaust", 22 }, { "fueltank", 90 }, { "shocksF", 20 }, { "shocksR", 21 }, { "wheel", 13 }, { "chain", 12 } };
    static readonly HashSet<string> oily = new HashSet<string> { "mainbearing", "rodbearing", "piston", "camshaft", "pushrods", "crank", "oilpump", "timingchain" }, hot = new HashSet<string> { "headgasket", "head", "hoses", "vbelt", "timingbelt", "coil", "waterpump", "fan", "thermostat", "plug", "piston" }, revvy = new HashSet<string> { "piston", "rodbearing", "timingbelt", "timingchain", "tensioner", "camshaft", "pushrods", "vbelt", "alternator", "waterpump" };
    static bool Off(Car c) { return Creative.On || Dev.NoWear || Story.Plain || !c || !c.owned; }

    /// How hard the engine is being treated right now, 1 = normal. Shown nowhere; the player feels it in the bill.
    public static float Abuse(Motor m, float throttle)
    {
        float a = 1, x = m.rpm / m.spec.redline; if (m.temp > 105) a += (m.temp - 105) * .5f; if (x > .9f) a += 3; if (throttle > .8f && x < .28f) a += 1.5f; if (m.temp < 40 && x > .62f) a += 2.5f; return a;
    }
    public static void Engine(Motor m, float dt, float throttle)
    {
        var c = m.car; if (Off(c)) return; m.ageT += dt; if (m.ageT < 1) return; float t = m.ageT; m.ageT = 0; float x = m.rpm / m.spec.redline, use = .35f + x * .9f + throttle * .35f;
        float heat = m.temp > 105 ? 1 + (m.temp - 105) * .3f : 1, rev = x > .9f ? 4 : 1, oil = (m.oilDirt > .7f ? 1 + (m.oilDirt - .7f) * 9 : 1) * (m.oilP < .8f && m.rpm > 1200 ? 5 : 1) * (m.temp < 40 && x > .62f ? 3 : 1) * (throttle > .8f && x < .28f ? 2.2f : 1), dust = m.Has("airfilter") ? 1 : 5;
        for (int k = 0; k < 2; k++) { var a = k == 0 ? (Assembly)m : c; foreach (var s in a.slots) { float h; if (!s.part || k == 1 && (s.def.fam == "wheel" || s.def.fam.StartsWith("shocks") || s.def.fam.StartsWith("brakes")) || !hours.TryGetValue(s.def.fam, out h)) continue; string f = s.def.fam; float r = use * .45f * Dif.Now.wear / (h * 3600); if (oily.Contains(f)) r *= oil; if (hot.Contains(f)) r *= heat; if (revvy.Contains(f)) r *= rev; if (f == "piston") r *= dust; if (f == "airfilter" && c.surface == 1) r *= 5; if (s.part.def.quality > 1) r *= .7f; s.part.cond = Mathf.Max(.02f, s.part.cond - r * t); } }
        if (c.charge < .1f && c["battery"] != null) c["battery"].Hurt(t * .0001f); // a flat battery dies young
    }
    /// Tyres and dampers, by the way the car is driven.
    public static void Chassis(Car c, float dt, float slip)
    {
        if (Off(c) || Mathf.Abs(c.speed) < 1) return; float v = Mathf.Abs(c.speed) / 14; for (int i = 0; i < c.slots.Count; i++) { var s = c.slots[i]; float h; if (!s.part || !hours.TryGetValue(s.def.fam, out h)) continue; bool w = s.def.fam == "wheel", d = s.def.fam == "shocksF" || s.def.fam == "shocksR"; if (!w && !d) continue; s.part.cond = Mathf.Max(.02f, s.part.cond - dt * v * .45f * Dif.Now.wear / (h * 3600) * (w ? 1 + slip * 26 : c.surface == 1 ? 4 : 1)); }
        if (c.hand01 > .5f) c["brakesR"].Hurt(dt * .0011f * v); // driving off with the handbrake on
    }
}
