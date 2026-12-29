using System;
using System.Collections.Generic;
using UnityEngine;

/// What moves, glows and sounds in the village: bell, candles, radio, footprints, doors, small finds, the feast. Lives in the region's moving part, so it costs nothing far away.
public class ValeLife : MonoBehaviour
{
    public static ValeLife I; Region.Area area; Transform dyn; float t; Light candle, lampR; readonly List<Renderer> flames = new List<Renderer>(); AudioSource radio; string song = ""; Transform bell, shedL, shedR, gate, prints, feast, home, box; GameObject shedCar, secretCar, pull, lockGo; float swing, shedA, gateA; readonly List<KeyValuePair<string, GameObject>> finds = new List<KeyValuePair<string, GameObject>>(); Light secretLamp; GameObject note;
    public static bool Night { get { float h = Game.I.hour; return h >= 22 || h < 4; } }
    public static bool Shed { get { return Story.Has("vl_open"); } } public static bool Alive { get { return Quests.Done("vale"); } }
    static Material M(string h, float s = .15f, float m = 0) { return Buildings.M(h, s, m); }
    static Vector3 Ch(float x, float z, float y = .16f) { return ValeVila.Na(ValeVila.Capela, x, z, y); }

    public static void Make(Region.Area a) { var c = Kit.Node(a.dyn, Vector3.zero, "ValeLife").AddComponent<ValeLife>(); c.area = a; c.dyn = c.transform; I = c; c.Build(); c.Look(true); }
    static GameObject Hot(Transform p, Vector3 at, Vector3 size, string name, Func<string> prompt, Action use, float range = 2.6f) { var g = Kit.Node(p, at, name); var b = g.AddComponent<BoxCollider>(); b.size = size; b.isTrigger = true; Simple.On(g, prompt, _ => use(), range); return g; }
    void Read(Vector3 at, Vector3 size, string prompt, string say) { Hot(dyn, at, size, "ler", () => "[E] " + prompt, () => { Game.I.Say(say, UI.Cream); Sfx.Play("paper"); }); }

    /// Paper label glued on the front of a box, as big as the box allows. The name used to hang in the air and vanished in the turned boxes.
    static void Tag(GameObject g, int side, string name)
    {
        var b = Kit.LocalBounds(g); float k = g.transform.localScale.x, w = Mathf.Min(b.size.x * k - .05f, .46f), z = side > 0 ? b.max.z : b.min.z; var q = Kit.Node(g.transform.parent, g.transform.TransformPoint(new Vector3(b.center.x, b.center.y, z)) - g.transform.parent.position, "etiqueta").transform; q.position = g.transform.TransformPoint(new Vector3(b.center.x, b.center.y, z)); q.rotation = g.transform.rotation * Quaternion.Euler(0, side > 0 ? 180 : 0, 0);
        Kit.Box(q, new Vector3(0, 0, -.008f), new Vector3(w, .13f, .006f), M("f0e6c8", .05f), false); Fit(Kit.Text(q, new Vector3(0, 0, -.016f), name, .08f, Kit.Hex("2a1d14")), w - .04f);
    }
    /// Makes a text narrower than w metres.
    public static TextMesh Fit(TextMesh t, float w) { float x = t.GetComponent<Renderer>().localBounds.size.x; if (x > w) t.characterSize *= w / x; return t; }

    void Build()
    {
        // ---- chapel: bell with a rope, candles after ten at night
        bell = Kit.Node(dyn, Ch(0, 0, 6), "sino").transform; Deco.Put("vale_sino", bell, new Vector3(0, -.62f, 0), 0, 1.15f); Kit.Cyl(dyn, Ch(.28f, .55f, 2.9f), .014f, 3.6f, M("b9a27a"), null, false, 6); Kit.Ball(dyn, Ch(.28f, .55f, 1.12f), Vector3.one * .07f, M("8a6a40"));
        Hot(dyn, Ch(.28f, .55f, 1.5f), new Vector3(.3f, 1.4f, .3f), "corda", () => "[E] Puxar a corda do sino", Ring); candle = Kit.Lamp(dyn, Ch(0, 7, 2.1f), Kit.Hex("ffbe7c"), 12, 1.7f); for (int i = 0; i < 9; i++) flames.Add(Kit.Ball(dyn, Ch(-.75f + i * .19f, 7.45f + (i % 2) * .16f, 1.4f + .12f + (i % 3) * .03f), new Vector3(.03f, .065f, .03f), Kit.Glow(Kit.Hex("ffb648"), 3)).GetComponent<Renderer>());
        Read(Ch(1.9f, 8.3f, 1.5f), new Vector3(1, 1, .4f), "Ler o papel na parede", "\"SINAIS DO SINO. Missa: três. Incêndio: não para. Casamento: até o padre reclamar. Trole: isso é com o Olavo.\"");
        { var q = Kit.Node(dyn, Ch(1.9f, 8.43f, 1.6f), "papel").transform; Kit.Box(q, Vector3.zero, new Vector3(.34f, .46f, .006f), M("e9dfc0", .05f), false); Kit.Text(q, new Vector3(0, .13f, -.008f), "SINAIS\nDO SINO", .055f, Kit.Hex("3a2a1c")); }
        // ---- radio in the third house (nº 5), always plugged into nothing
        var rp = ValeVila.Casa(2, 1.9f, 2.5f, .64f); Deco.Prop("boombox", dyn, rp, 200, 1); lampR = Kit.Lamp(dyn, rp + Vector3.up * .5f, Kit.Hex("ff9d4a"), 4, 1.1f); radio = Sfx.Loop("campo", dyn, rp, .55f, 60); var lp = radio.gameObject.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = 2600; radio.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 320; radio.Stop();
        Hot(dyn, rp + Vector3.up * .12f, new Vector3(.6f, .4f, .4f), "radio", () => Quests.IsActive("vale") && ValeMist.StepNow == 3 ? null : "[E] Mexer no rádio", () => { Sfx.Play("switch"); Game.I.Say(Night ? "Só pega uma estação. Ela só toca música de quem está com saudade." : "Pilhas novas. Numa vila abandonada desde 1987. Hum.", UI.Cream); });
        // ---- the locked shed: two doors, boxes with names, the pick-up under its tarp
        var sh = Kit.Node(dyn, ValeVila.Na(ValeVila.Galpao, 0, 0, .02f), "galpao").transform; shedL = Leaf(sh, -1.4f, 1); shedR = Leaf(sh, 1.4f, -1); box = Kit.Node(sh, Vector3.zero, "caixas").transform; string[] fam = { "Família Prado", "Zeferino", "Dona Tonica", "Os gêmeos", "Seu Olavo", "Benedita", "Jurandir", "Família Lima", "A professora", "Quirino", "Dirce", "Sem nome (gato?)" };
        for (int i = 0; i < 12; i++) { var at = i < 9 ? new Vector3(-3.15f, .73f + i / 3 * .7f, 1.5f + i % 3 * 1.5f) : new Vector3(-1.4f + (i - 9) * 1.4f, 1.43f, 5.62f); float yaw = i < 9 ? 90 : 0; Tag(Deco.Prop(i % 4 == 3 ? "wooden_crate_01" : "cardboard_box_01", box, at, yaw + i * 9 % 14 - 7, i % 4 == 3 ? .8f : 1.1f), i < 9 ? 1 : -1, fam[i]); }
        Deco.Prop("painted_wooden_chair_01", sh, new Vector3(-1.75f, .06f, 3.9f), 150); Deco.Prop("modified_thermos", sh, new Vector3(-2.95f, .73f, 4.9f)); Kit.Lamp(box, new Vector3(-.6f, 2.5f, 3), Kit.Hex("ffc27a"), 8, 1.6f); Kit.Ball(box, new Vector3(-.6f, 2.72f, 3), Vector3.one * .09f, Kit.Glow(Kit.Hex("ffc27a"), 2.4f)); Deco.Prop("hanging_industrial_lamp", box, new Vector3(-.6f, 2.72f, 3), 0, .7f);
        lockGo = Kit.Node(sh, new Vector3(0, 1.15f, -.1f), "cadeado"); Kit.Box(lockGo.transform, Vector3.zero, new Vector3(.12f, .1f, .05f), M("c79a3c", .7f, .8f), false); Kit.Torus(lockGo.transform, new Vector3(0, .06f, 0), .04f, .012f, M("aab2b8", .6f, .8f), new Vector3(90, 0, 0)); for (int i = 0; i < 9; i++) Kit.Box(lockGo.transform, new Vector3(-.28f + i * .07f, .07f + Mathf.Abs(i - 4) * .02f, .01f), new Vector3(.055f, .03f, .02f), M("7d8387", .5f, .7f), false, new Vector3(0, 0, i * 40));
        Hot(lockGo.transform, new Vector3(0, .1f, -.05f), new Vector3(.8f, .7f, .3f), "tranca", () => Shed ? null : "[E] Olhar o cadeado", () => ValeMist.Lock(), 2.8f);
        // ---- footprints from the chapel to the shed: a boot, and three little toes beside it
        prints = Kit.Node(dyn, Vector3.zero, "pegadas").transform; var mud = Kit.Mat(Kit.Hex("2f2117"), .35f); var pt = ValeMist.Steps; float side = 1, acc = 0; var mb = new MB(); for (int i = 0; i < pt.Length - 1; i++) { Vector3 a = pt[i], b = pt[i + 1]; var d = (b - a).normalized; var r = new Vector3(d.z, 0, -d.x); float L = (b - a).magnitude; for (; acc < L; acc += .62f) { side = -side; var c = a + d * acc + r * side * .13f + Vector3.up * .045f; Foot(mb, c, d, r, .055f, .14f); Foot(mb, c - d * .17f, d, r, .045f, .07f); if (side > 0) for (int k = 0; k < 2; k++) { var h = a + d * (acc + k * .3f) + r * (.52f + k * .08f) + Vector3.up * .045f; foreach (float w in new[] { -34f, 0, 34 }) { var dd = Quaternion.Euler(0, w, 0) * d; Foot(mb, h + dd * .04f, dd, new Vector3(dd.z, 0, -dd.x), .009f, .045f); } } } acc -= L; } Kit.MeshObj(prints, mb.Mesh(), mud, Vector3.zero, null, null, "pegadas").GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // ---- the mill's whistle: a cord at the boiler
        var us = Kit.Node(dyn, ValeVila.Na(ValeVila.Usina, 5.2f, 1.1f, .1f), "apito").transform; Kit.Cyl(us, new Vector3(0, 1.7f, 0), .05f, .5f, M("c79a3c", .75f, .9f), null, false, 14); Kit.Cyl(us, new Vector3(0, 2.02f, 0), .085f, .08f, M("c79a3c", .75f, .9f), null, false, 14); Kit.Cyl(us, new Vector3(0, 2.2f, 0), .075f, .3f, M("c79a3c", .75f, .9f), null, false, 14); Kit.Cyl(us, new Vector3(.14f, 1.5f, 0), .009f, 1, M("d9c9a4"), null, false, 6); Kit.Ball(us, new Vector3(.14f, 1, 0), Vector3.one * .06f, M("a8352c", .4f));
        Hot(us, new Vector3(0, 1.5f, 0), new Vector3(.7f, 1.6f, .7f), "cordinha", () => Alive ? "[E] Puxar a cordinha do apito" : ValeMist.StepNow == 8 ? null : "[E] Olhar o apito da usina", () => { if (Alive) ValeSound.Whistle(us.position + Vector3.up * 4, 2.2f); else Game.I.Say("Um apito de latão, inteiro. Só tem um buraco onde devia ter uma peça. A cordinha está nova.", UI.Cream); });
        // ---- things to look at
        Read(ValeVila.Casa(0, 1.8f, 2.2f, .6f), new Vector3(.9f, .5f, .6f), "Olhar a mesa", "Uma mesa posta para três. Alguém tira o pó dela toda semana."); Read(ValeVila.Casa(0, -1.4f, 5.4f, 1.6f), new Vector3(.8f, .8f, .3f), "Olhar o retrato", "Um homem de quepe, uma menina de casaco grande demais. Atrás: \"Zeferino e Neide, 1986\"."); Read(ValeVila.Casa(3, -2.7f, 5.1f, .4f), new Vector3(.6f, .7f, .6f), "Olhar o vaso", "O maquinista Olavo morava aqui. A menina dele riscava a parede. Ele nunca pintou por cima.");
        Read(P(-14.35f, 22.2f, .75f), new Vector3(1.8f, .8f, 2.8f), "Ler a plaquinha do trole", "\"TROLE Nº 2. Só sai do paiol quando o sino manda.\""); Read(P(-21.6f, -5.6f, 1), new Vector3(.9f, 1.6f, .8f), "Olhar a bomba", "Gasolina a dezessete centavos. Hana respira fundo e não chora."); Read(ValeVila.Na(ValeVila.Usina, -4, 6.4f, 1.4f), new Vector3(3, 2, 2.4f), "Olhar a moenda", "Três rolos de ferro maiores que você. Moía cana e, segundo o aviso, manga de camisa."); Read(ValeVila.Na(ValeVila.Loja, -1.6f, -3.5f, 1.3f), new Vector3(1.2f, .7f, .8f), "Ler o caderno de fiado", "\"Zeferino: 2 kg de café. Paga quando o apito tocar.\" A página inteira está assim.");
        // the resting bench of the square
        Town.Bench(dyn, ValeVila.Banco, 200); Hot(dyn, ValeVila.Banco + Vector3.up * .5f, new Vector3(1.8f, .9f, .9f), "banco", () => Game.I.hour >= 5 && Game.I.hour < 22 ? "[E] Sentar e esperar a noite (22h)" : "[E] Descansar as pernas", () => { if (Game.I.hour >= 5 && Game.I.hour < 22) { Game.I.fade = 1; Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 10); Game.I.hour = 22.05f; Game.I.Say("Você cochilou no banco. Escureceu, e a vila ficou mais acordada.", UI.Cream); t = 0; } else Game.I.Say("Dá para ouvir os grilos. E mais alguma coisa.", UI.Cream); });
        // ---- small finds, once each
        Find("vl_a0", ValeVila.Casa(1, 1.6f, 4.4f, .16f), "can_rusted", "Pegar a lata", 35, "Uma lata de biscoito com R$ 35 em moeda velha. O Seu Zé aceita. O Seu Zé aceita tudo."); Find("vl_a1", ValeVila.Na(ValeVila.Loja, 3.6f, -6.2f, .18f), "oil_tin", "Pegar a lata de óleo", 0, "Óleo de 1986, lacrado. Ainda é óleo."); Find("vl_a2", ValeVila.Na(ValeVila.Usina, -10.6f, 9.4f, .5f), "pipe_wrench", "Pegar a chave grifo", 60, "Uma chave grifo da usina. O Seu Tião paga R$ 60 e ainda faz cafuné nela."); Find("vl_a3", P(36.4f, 9.6f, .02f), "rubber_duck_toy", "Pegar o patinho", 20, "Um patinho de borracha embaixo da caixa d'água. Mergulhou em 1987 e só pousou agora. Vale R$ 20 e um sorriso."); Find("vl_a4", ValeVila.G(16.6f, -19.2f, .05f), "old_tyre", "Pegar o pneu", 45, "Pneu diagonal, original. Um colecionador dá R$ 45 e um abraço.");
        // ---- the store under the mound: boards and ivy, no word about it
        gate = Kit.Node(dyn, ValeVila.Na(ValeVila.Paiol, 0, -.36f, .02f), "tabuas").transform; var wd = Kit.Pbr("wooden_planks", 1.7f, Kit.Hex("8a7860")); for (int i = 0; i < 12; i++) Kit.Box(gate, new Vector3(-2.35f + i * .427f, 1.7f, 0), new Vector3(.41f, 3.4f, .06f), wd, false, new Vector3(0, 0, i % 3 - 1)); foreach (float y in new[] { .7f, 2.5f }) Kit.Box(gate, new Vector3(0, y, -.06f), new Vector3(4.9f, .2f, .05f), wd, false, new Vector3(0, 0, y > 1 ? -1.5f : 1)); Deco.Col(gate, new Vector3(0, 1.7f, 0), new Vector3(5, 3.4f, .2f)); for (int i = 0; i < 13; i++) Deco.Put(i % 3 == 0 ? "samambaia" : i % 3 == 1 ? "bush" : "fern", gate, new Vector3(-2.3f + i * .38f, i % 3 == 0 ? 2.7f : i % 3 == 1 ? .1f + (i % 2) * .8f : -.05f, -.3f), i * 70, 1.1f + (i % 4) * .2f);
        // ---- after the whistle
        feast = Kit.Node(dyn, Vector3.zero, "festa").transform; home = Kit.Node(dyn, Vector3.zero, "volta").transform; Alive_();
    }
    static Vector3 P(float x, float z, float y = 0) { return Vale.P(x, z, y); }
    static void Foot(MB m, Vector3 c, Vector3 d, Vector3 r, float w, float l) { int k = m.v.Count; for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; m.v.Add(c + r * Mathf.Cos(a) * w + d * Mathf.Sin(a) * l); m.n.Add(Vector3.up); m.uv.Add(Vector2.zero); } for (int i = 1; i < 7; i++) { m.t.Add(k); m.t.Add(k + i + 1); m.t.Add(k + i); } }
    static Transform Leaf(Transform p, float x, int s)
    {
        var h = Kit.Node(p, new Vector3(x, 0, -.02f), "porta").transform; var wd = Kit.Pbr("wooden_planks", 1.7f, Kit.Hex("8d7a60")); for (int i = 0; i < 4; i++) Kit.Box(h, new Vector3(s * (.18f + i * .345f), 1.36f, 0), new Vector3(.335f, 2.66f, .05f), wd, false); foreach (float y in new[] { .5f, 2.2f }) Kit.Box(h, new Vector3(s * .69f, y, -.045f), new Vector3(1.36f, .16f, .04f), wd, false); Kit.Box(h, new Vector3(s * .69f, 1.35f, -.045f), new Vector3(.13f, 2.05f, .035f), wd, false, new Vector3(0, 0, s * 38)); var c = Deco.Col(h, new Vector3(s * .69f, 1.36f, 0), new Vector3(1.38f, 2.7f, .1f)); return h;
    }
    void Find(string key, Vector3 at, string prop, string prompt, int money, string say)
    {
        var g = Kit.Node(dyn, at, "achado"); Deco.Prop(prop, g.transform, Vector3.zero, at.x * 31); Simple.On(g, () => "[E] " + prompt, _ => { Story.Set(key); g.SetActive(false); Sfx.Play("pickup"); if (money > 0) Game.I.Earn(money, "Achado no vale"); Game.I.Say(say, UI.Green); if (money == 0) FluidItem.Make("oil:20w50", 1, 1, at + Vector3.up * .3f); StoryBus.Fire("vale_find:" + key); }, 2.8f); finds.Add(new KeyValuePair<string, GameObject>(key, g));
    }
    // ---------- the bell. It can do more than ring.
    int a, b; float last = -99; bool second, wait;
    public void Ring()
    {
        float gap = Time.time - last; if (gap < .4f) return; last = Time.time; swing = 1; ValeSound.Bell(bell.position); Fx.Burst(bell.position, new Color(.8f, .78f, .7f), 3, 1, .05f);
        if (gap > 9 || a == 0) { a = 1; b = 0; second = false; } else if (gap < 2) { if (second) b++; else a++; } else if (!second) { second = true; b = 1; } else { a = 1; b = 0; second = false; } wait = true;
    }
    void Bell_() { if (!wait || Time.time - last < 2) return; wait = !second; if (second && a == 5 && b == 2 && !Story.Has("vl_gate")) { a = 0; Story.Set("vl_gate"); Sfx.At("door_garage", gate.position, 1, .7f); Sfx.Play("clunk"); Game.I.Say("Lá atrás, alguma coisa pesada destravou.", UI.Yellow); StoryBus.Fire("vale_secret:gate"); } }

    // ---------- what the player sees now
    void Update()
    {
        if (swing > 0) { swing = Mathf.Max(0, swing - Time.deltaTime * .4f); bell.localRotation = Quaternion.Euler(Mathf.Sin((1 - swing) * 22) * 32 * swing, 0, 0); } Bell_(); if (candle.enabled) candle.intensity = 1.5f + Mathf.PerlinNoise(Time.time * 5, 0) * .4f;
        float d = Time.deltaTime; if (Shed && shedA < 1) { shedA = Mathf.Min(1, shedA + d * .8f); Doors(); } if (Story.Has("vl_gate") && gateA < 1) { gateA = Mathf.Min(1, gateA + d * .22f); Doors(); } t -= d; if (t < 0) { t = .4f; Look(false); }
    }
    void Doors() { float e = shedA * shedA * (3 - 2 * shedA); shedL.localRotation = Quaternion.Euler(0, 112 * e, 0); shedR.localRotation = Quaternion.Euler(0, -112 * e, 0); e = gateA * gateA * (3 - 2 * gateA); gate.position = ValeVila.Na(ValeVila.Paiol, -4.75f * e, -.36f - .2f * Mathf.Min(1, e * 8), .02f); }
    void Look(bool now)
    {
        bool n = Night, alive = Alive; int st = ValeMist.StepNow; bool lit = n || st == 2 && Game.I.hour >= 21.9f; if (candle.enabled != lit) { candle.enabled = lit; } foreach (var f in flames) f.enabled = lit; string want = st == 3 || n && !alive ? "campo" : alive && Game.I.hour >= 8 && Game.I.hour < 22 ? "forro_radio" : ""; if (want != song) { song = want; if (want == "") radio.Stop(); else { radio.clip = Sfx.Clip(want); radio.Play(); } } lampR.enabled = want != ""; prints.gameObject.SetActive(!alive && (n || st == 4)); lockGo.SetActive(!Shed);
        if (!Shed && shedA > 0) { shedA = 0; Doors(); } if (!Story.Has("vl_gate") && gateA > 0) { gateA = 0; Doors(); } if (now) { shedA = Shed ? 1 : 0; gateA = Story.Has("vl_gate") ? 1 : 0; Doors(); } foreach (var f in finds) { bool on = !Story.Has(f.Key); if (f.Value.activeSelf != on) f.Value.SetActive(on); } box.gameObject.SetActive(Shed);
        bool car = Shed && !Story.Has("vl_pick"); if (car != (shedCar != null)) { if (car) { shedCar = Kit.Node(dyn, ValeVila.Na(ValeVila.Galpao, 1.35f, 3.05f, .1f), "kombi_lona", new Vector3(0, 180, 0)); Bits.ParkedCar(shedCar.transform, "kombipk", ValeCars.Green, Vector3.zero, 0, .5f, .1f); } else Destroy(shedCar); }
        car = Story.Has("vl_gate"); if (car != (secretLamp != null)) { if (car) { secretLamp = Kit.Lamp(dyn, ValeVila.Na(ValeVila.Paiol, 0, 4.4f, 2.7f), Kit.Hex("ffd9a0"), 11, 1.9f); note = Kit.Node(dyn, ValeVila.Na(ValeVila.Paiol, 1.72f, 2.4f, .16f), "carta_olavo"); Deco.Prop("wooden_crate_02", note.transform, Vector3.zero, 10); Kit.Box(note.transform, new Vector3(0, .42f, 0), new Vector3(.3f, .008f, .22f), M("efe4c4", .05f), false, new Vector3(0, 24, 0)); Simple.On(note, () => Story.Has("vl_ouro") ? "[E] Reler o bilhete do Olavo" : "[E] Ler o bilhete", _ => ValeCars.Secret()); } else { Destroy(secretLamp.gameObject); if (note) Destroy(note); } }
        car = car && !Story.Has("vl_ouro"); if (car != (secretCar != null)) { if (car) { secretCar = Kit.Node(dyn, ValeVila.Na(ValeVila.Paiol, -.3f, 5, .08f), "carro_paiol", new Vector3(0, 180, 0)); Bits.ParkedCar(secretCar.transform, "etype", ValeCars.Gold, Vector3.zero, 0, .9f, .05f); } else Destroy(secretCar); }
        bool party = st == 9 || alive && Story.V("q_vale") == Game.I.day && Game.I.hour < 23; if (party != feast.childCount > 0) { if (party) Feast(); else foreach (Transform c in feast) Destroy(c.gameObject); } if (home.gameObject.activeSelf != (alive || st == 9)) { home.gameObject.SetActive(alive || st == 9); } if (lamps != (alive && (Game.I.hour > 18 || Game.I.hour < 5.8f))) { lamps = !lamps; foreach (var l in homeLights) l.enabled = lamps; foreach (var r in homeGlow) r.enabled = lamps; }
        foreach (var g in day) if (g) { bool on = alive && Game.I.hour >= 8.5f && Game.I.hour < 18.5f; if (g.activeSelf != on) g.SetActive(on); }
    }
    bool lamps; readonly List<Light> homeLights = new List<Light>(); readonly List<Renderer> homeGlow = new List<Renderer>(); readonly List<GameObject> day = new List<GameObject>();
    /// The village after the whistle: flags, light in the windows, coffee on a table, somebody at home by day.
    void Alive_()
    {
        foreach (var q in new[] { new Vector4(-29, 3.6f, -8, 5.2f), new Vector4(-8, 5.2f, 9, 5.2f), new Vector4(9, 5.2f, 26, 5.2f) }) Deco.Bunting(home, P(q.x, q.y, 4.3f), P(q.z, q.w, 4.3f), .8f, .5f, "f0c04a", "d9583f", "5fa08a", "f2ead2"); foreach (int i in new[] { 0, 2, 3, 4 }) { var g = Kit.Box(home, ValeVila.Casa(i, -1.8f, .02f, 1.55f), new Vector3(1.05f, .95f, .012f), Kit.Glow(Kit.Hex("ffc070"), 1.6f), false).GetComponent<Renderer>(); g.enabled = false; homeGlow.Add(g); if (i != 4) { var l = Kit.Lamp(home, ValeVila.Casa(i, -1.4f, -1.4f, 1.9f), Kit.Hex("ffb868"), 7, 1.5f); l.enabled = false; homeLights.Add(l); } }
        var tb = Kit.Node(home, P(-24.6f, 12.2f, .03f), "cafe", new Vector3(0, 20, 0)).transform; Deco.Prop("dining_table", tb, Vector3.zero, 0, .8f, true); Deco.Prop("modified_thermos", tb, new Vector3(-.3f, .62f, 0)); Deco.Prop("tea_set_01", tb, new Vector3(.25f, .62f, 0), 0, .9f); Hot(tb, new Vector3(0, .8f, 0), new Vector3(1.4f, .6f, .8f), "cafezinho", () => Story.V("vl_cafe") == Game.I.day ? "[E] Outro café? Um por dia" : "[E] Tomar um café da vila (de graça)", () => { if (Story.V("vl_cafe") == Game.I.day) { Game.I.Say("Um por dia. A Dona Neide conta as xícaras.", UI.Cream); return; } Story.Set("vl_cafe", Game.I.day); Game.I.hunger = Mathf.Max(0, Game.I.hunger - 12); Game.I.fatigue = Mathf.Max(0, Game.I.fatigue - 25); Sfx.Play("open"); Game.I.Say("Café coado no pano. Acorda até motor afogado.", UI.Green); });
        foreach (var q in new[] { new Vector4(-25.2f, 6.5f, 5, 150), new Vector4(4.4f, -5.6f, 9, 20) }) { var g = Kit.Node(dyn, Vector3.zero, "moradora"); int k = day.Count; Npc.Place(k == 0 ? "ped08" : "ped06", g.transform, P(q.x, q.y, .02f), q.w, k == 0 ? Pose.Sweep : Pose.Idle, k == 0 ? "dirce" : "jura").gameObject.AddComponent<FaceFree>(); /* feet on the ground: grass here, road there */ g.SetActive(false); day.Add(g); }
    }
    void Feast()
    {
        var l = new List<string> { "lara", "batista", "faisca", "marina", "rafa" }; if (Quests.Done("c6")) l.Add("vo"); if (ValeMist.StepNow != 9) { l.Add("neide"); l.Add("tiao"); } Pose[] ps = { Pose.Cheer, Pose.Laugh, Pose.Clap, Pose.Dance, Pose.Cheer, Pose.HandsBehind, Pose.Laugh, Pose.Shy }; var c = P(-20, 7);
        for (int i = 0; i < l.Count; i++) { float a = (i * 43 - 40) * Mathf.Deg2Rad; var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (4.1f + i % 2 * .6f); p.y = Vale.H + .03f; var d = c - p; Girl.Spawn(Npc.ModelOf(l[i]), feast, p, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ps[i]); } if (l.Count == 0) Kit.Node(feast, Vector3.zero);
    }
}

/// Sounds nobody could record: the mill's steam whistle and the chapel's bell, computed once.
public static class ValeSound
{
    static AudioClip whistle, bell; static readonly System.Random rn = new System.Random(3);
    static AudioClip Clip(string n, float sec, Func<float, float> f) { int hz = 22050, N = (int)(sec * hz); var d = new float[N]; for (int i = 0; i < N; i++) d[i] = Mathf.Clamp(f(i / (float)hz), -1, 1); var c = AudioClip.Create(n, N, 1, hz, false); c.SetData(d, 0); return c; }
    static void Play(AudioClip c, Vector3 at, float vol, float far, float cut = 0) { var g = new GameObject("vale_som"); g.transform.position = at; var a = g.AddComponent<AudioSource>(); a.clip = c; a.spatialBlend = .92f; a.minDistance = 14; a.maxDistance = far; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; a.volume = vol; a.Play(); UnityEngine.Object.Destroy(g, cut > 0 ? cut : c.length + .2f); }
    public static void Whistle(Vector3 at, float sec = 0)
    {
        if (!whistle) { float p1 = 0, p2 = 0, p3 = 0, lp = 0; whistle = Clip("apito", 5.6f, t => { float up = Mathf.Clamp01(t / .45f), env = up * Mathf.Clamp01((5.6f - t) / 1.1f), pitch = .86f + .14f * Mathf.Sqrt(up) - .1f * Mathf.Clamp01((t - 4.5f) / 1.1f), w = 1 + .004f * Mathf.Sin(t * 33); float k = 2 * Mathf.PI / 22050; p1 += 392 * pitch * w * k; p2 += 494 * pitch * w * k; p3 += 587 * pitch * k; lp += ((float)rn.NextDouble() * 2 - 1 - lp) * .5f; return env * (.26f * Mathf.Sin(p1) + .2f * Mathf.Sin(p2) + .17f * Mathf.Sin(p3) + .08f * Mathf.Sin(p1 * 2) + .05f * Mathf.Sin(p2 * 3) + lp * .16f); }); }
        Play(whistle, at, 1, 900, sec);
    }
    public static void Bell(Vector3 at) { if (!bell) bell = Clip("sino_vale", 3.4f, t => { float s = 0; float[] f = { 262, 523, 622, 784, 1046, 1420 }, a = { .22f, .3f, .2f, .14f, .12f, .06f }, d = { .7f, 1.1f, 1.5f, 1.9f, 2.6f, 4 }; for (int i = 0; i < 6; i++) s += a[i] * Mathf.Sin(2 * Mathf.PI * f[i] * t) * Mathf.Exp(-t * d[i]); return s * Mathf.Clamp01(t * 400) * .8f; }); Play(bell, at, .9f, 260); }
}

/// The two vehicles one can win here: ordinary models with their own paint, badge and story. Marked in the car's list of modifications, so they survive save and load.
public static class ValeCars
{
    public const string Mark = "vale_", Green = "5f7f4a", Cream = "efe3bd", Gold = "9a5f1c";
    static Vector3 G(Vector3 p) { p.y += .12f; return p; }
    static Car Make(string id, string car, string col, Vector3 at, float yaw, float cond, float rust) { var c = Car.Create(PartDB.Car(car), at, yaw, Kit.Hex(col)); c.Complete(cond, .04f); c.owned = true; c.rust = rust; c.mods.Add(Mark + id); c.fuel = 18; Dress(c); return c; }
    public static Car Of(string id) { return Car.All.Find(c => c && c.mods.Contains(Mark + id)); }
    /// Badge and second colour, also for cars out of a save.
    public static void Dress(Car c)
    {
        if (c.transform.Find("emblema_vale")) return; bool ouro = c.mods.Contains(Mark + "ouro"); c.body.paint.SetColor("_Color2", Kit.Hex(ouro ? "2a1a10" : Cream)); var t = Kit.Node(c.transform, Vector3.zero, "emblema_vale").transform; var p = c.def.prof; foreach (int s in new[] { -1, 1 }) { if (ouro) { Kit.Box(t, new Vector3(s * (c.def.wid / 2 - .012f), p[1] - .2f, p[5] + .2f), new Vector3(.012f, .05f, .3f), Kit.Mat(Kit.Hex("e0b850"), .85f, .9f), false); Kit.Text(t, new Vector3(s * (c.def.wid / 2 - .003f), p[1] - .2f, p[5] + .2f), "Açúcar Queimado", .032f, Kit.Hex("2a1a10"), new Vector3(0, -s * 90, 0)); } else { Kit.Text(t, new Vector3(s * (c.def.wid / 2 + .006f), 1.02f, c.def.len * .28f), "USINA\nBOA ESPERANÇA", .085f, Kit.Hex("f6ecca"), new Vector3(0, -s * 90, 0)); } }
    }
    public static void Pickup() { if (Story.Has("vl_pick")) return; Story.Set("vl_pick"); var c = Make("apito", "kombipk", Green, G(ValeVila.Na(ValeVila.Galpao, 1.35f, -5.2f, 0)), 180, .8f, .08f); c.dirt = .3f; Game.I.Say("A Kombi da Usina é sua! Ela está na frente do galpão.", UI.Green); StoryBus.Fire("vale_car:apito"); }
    /// The boss's car behind the boards.
    public static void Secret()
    {
        Story.Note("vale_olavo"); Sfx.Play("paper"); if (Story.Has("vl_ouro")) { Game.I.Say("\"Buzine na frente do armazém. Todo mundo ali tem esse dinheiro para receber.\"", UI.Cream); return; }
        Story.Set("vl_ouro"); var c = Make("ouro", "etype", Gold, G(ValeVila.Na(ValeVila.Paiol, -.3f, 5, 0)), 180, .74f, 0); c.dirt = .9f; c.charge = .05f; c.fuel = 3; Game.I.fade = .4f; Sfx.Play("win"); Game.I.Say("E-Type \"Açúcar Queimado\", 1966. O carro do patrão. Agora é seu.", UI.Yellow); Game.I.Say("A bateria dormiu desde 1987. Uma chupeta, ou o guincho, e ele acorda.", UI.Cream); StoryBus.Fire("vale_secret:car");
    }
}
