using System;
using System.Collections.Generic;
using UnityEngine;

/// Newer places: AutoPeças Akemi next to the workshop, Rafa's tyre shop, the car wash and Lara's market stall.
public static partial class Buildings
{
    /// Dims the sky light inside an open-fronted shop.
    public static void RoomFor(Transform n, float w, float od, float ambient)
    {
        Vector3 a = n.TransformPoint(new Vector3(-w / 2, 0, 0)), b = n.TransformPoint(new Vector3(w / 2, 3.5f, od)); bool back = n.forward.z < 0; Gfx.AddRoom(Vector3.Min(a, b), Vector3.Max(a, b), ambient, back ? .12f : 3.5f, back ? 3.5f : .12f);
    }

    static void Akemi(Transform st, Transform dyn)
    {
        const float g = .14f, X = -17; var n = Shop(st, X, 8, 0, 9.4f, 10, 7, "e8dff0", "7a2f5a", "AutoPeças Akemi", "peça certa, sem conversa fiada", "3a1f3f", "ff9cd0"); RoomFor(n, 9.4f, 7, .68f);
        Bx(n, -4.5f, 4.5f, g, g + .012f, .2f, 7, Kit.Pbr("terrazzo_tiles", 1.6f, Kit.Hex("fff0f6") * 1.1f, 1.3f));
        // counter, walls full of parts
        Deco.Put("akemidesk", n, new Vector3(-1.0f, g, 4.5f)); Deco.Col(n, new Vector3(-1.0f, g + .52f, 4.5f), new Vector3(2.9f, 1.05f, .62f)); foreach (float x in new[] { -2.95f, .1f }) Deco.Put("partswall", n, new Vector3(x, g, 6.72f)); Deco.Put("partswall", n, new Vector3(4.2f, g, 4.0f), 90); Deco.Put("partswall", n, new Vector3(-4.2f, g, 2.6f), -90, .96f); Deco.Col(n, new Vector3(4.2f, 1.3f, 4), new Vector3(.45f, 2.5f, 3)); Deco.Col(n, new Vector3(-4.2f, 1.3f, 2.6f), new Vector3(.45f, 2.5f, 3));
        Deco.Put("oiltower", n, new Vector3(2.0f, g, 1.7f), 10, .95f); Deco.Col(n, new Vector3(2.0f, .6f, 1.7f), new Vector3(1.05f, 1.1f, 1.05f)); Deco.Put("tyrewall", n, new Vector3(3.0f, g + .1f, 6.85f), 0, .92f); Deco.Prop("bar_chair_round_01", n, -1.8f, g, 3.75f, 0, .9f); Deco.Prop("bar_chair_round_01", n, -.6f, g, 3.7f, 60, .9f); Deco.Prop("potted_plant_01", n, -3.95f, g, .85f, 20, .9f); Deco.Prop("potted_plant_02", n, 3.95f, g, 1.6f, 70, .8f); Deco.Put("maneki", n, new Vector3(-2.2f, g + 1.055f, 4.5f), 0, .7f);
        for (int i = 0; i < 6; i++) { float x = -3.6f + i * .5f; Kit.MeshObj(n, Kit.TorusMesh(.19f, .022f, 20, 6), M("c9ced6", .75f, .9f), new Vector3(x, 2.95f, 6.5f), new Vector3(90, 0, 0)); Kit.Cyl(n, new Vector3(x, 2.95f, 6.5f), .06f, .04f, M("2a2c30", .4f), new Vector3(90, 0, 0), false, 14); }
        Sign(n, -2.6f, .8f, 2.68f, 3.05f, 4.32f, "BALCÃO", "3a1f3f", "ff9cd0"); foreach (float x in new[] { -2.2f, .4f }) Kit.Cyl(n, new Vector3(x, 3.2f, 4.28f), .012f, .32f, M("2a2c30"), null, false, 6);
        Deco.Pic("w_signs/jp", n, new Vector3(-4.45f, 2.3f, 5.2f), .8f, 1.06f, new Vector3(0, -90, 0)); Deco.Pic("w_signs/aberto", n, new Vector3(4.2f, 1.9f, -.03f), .55f, .28f); Deco.Prop("wall_clock", n, -4.43f, 2.5f, 6.1f, -90, 1.2f); Deco.Prop("cardboard_box_01", n, 3.6f, g, 2.35f, 25); Deco.Put("boxstack", n, new Vector3(1.55f, g, 6.0f), 10, .8f); Deco.Prop("hand_truck", n, 2.4f, g, 5.6f, 140);
        Interior(n, new Vector3(-1, 3, 3.6f), 8); var l = Kit.Lamp(dyn, n.TransformPoint(new Vector3(-1, 2.4f, 5.4f)), Kit.Hex("ffb8e0"), 4.5f, .9f); NearRoom.On(l.gameObject, l.transform.position, 40, null, new[] { l });
        CounterPanel.Place(dyn, "akemi", n); Npc.Place("akemi", dyn, n.TransformPoint(new Vector3(-1.0f, g, 5.35f)), 180, Pose.Idle); Deco.Prop("potted_plant_01", n, -4.55f, .12f, -.55f, 0, .9f); Deco.Prop("planter_box_01", n, 4.4f, .12f, -.5f); Deco.Put("bush_flor", n, new Vector3(4.4f, .5f, -.5f), 0, .8f);
        // the alley between the two shops is Caramelo's
        Deco.Put("dogset", st, new Vector3(-10.9f, 0, 9.4f), 0, .95f); Deco.Col(st, new Vector3(-10.9f, .4f, 9.4f), new Vector3(.75f, .8f, .8f)); Bx(st, -12.3f, -9.2f, -.02f, .03f, 7.6f, 13, Concrete); Deco.Slab(st, new Vector3(-12.3f, 0, 13), new Vector3(-9.2f, 2.2f, 13.2f), Brick); Deco.Prop("wooden_crate_02", st, -11.9f, .03f, 11.6f, 80); Deco.Put("tyrestack", st, new Vector3(-9.75f, .03f, 11.8f)); Deco.Prop("hand_truck", st, -9.6f, .03f, 10.6f, 90); Deco.Pic("w_signs/cao", st, new Vector3(-10.75f, 1.5f, 12.98f), .8f, .8f); Town.Occupy(-12.5f, -9, 7, 13.5f);
    }

    static void Borracharia(Transform st, Transform dyn)
    {
        const float g = .14f; var n = Shop(st, 109, 8, 0, 10, 10, 7, "f4e6c0", "2f3f8f", "Borracharia do Rafa", "pneus • rodas • drift aos sábados", "1f2f7a", "ffd23a"); RoomFor(n, 10, 7, .7f); Bx(n, -4.8f, 4.8f, g, g + .012f, .2f, 7, Kit.Pbr("concrete_floor_worn_001", 3, Kit.Hex("dfe6f4") * 1.35f, 1.2f, 1, .2f));
        Deco.Put("tyrewall", n, new Vector3(-3.1f, g + .2f, 6.85f)); Deco.Put("tyrewall", n, new Vector3(-.4f, g + .2f, 6.85f)); Deco.Put("tyrerack", n, new Vector3(4.45f, g, 4.8f), 90); Deco.Put("tyrerack", n, new Vector3(4.45f, g, 3.0f), 90); Deco.Col(n, new Vector3(4.45f, .8f, 3.9f), new Vector3(.6f, 1.4f, 3.5f)); Deco.Put("tyre_machine", n, new Vector3(-2.4f, g, 4.2f), 20); Deco.Col(n, new Vector3(-2.4f, .7f, 4.2f), new Vector3(.8f, 1.2f, .8f)); Deco.Put("compressor", n, new Vector3(-4.35f, g, 4.4f), -90); Deco.Col(n, new Vector3(-4.35f, .6f, 4.4f), new Vector3(.5f, 1, 1.2f)); Deco.Put("trolley_jack", n, new Vector3(.8f, g, 3.0f), -30); foreach (var q in new[] { new Vector2(-4.2f, 1.5f), new Vector2(-3.55f, 1.3f), new Vector2(4.2f, 1.2f) }) { Deco.Put("tyrestack", n, new Vector3(q.x, g, q.y), q.x * 40); Deco.Col(n, new Vector3(q.x, g + .37f, q.y), new Vector3(.58f, .74f, .58f)); }
        Bx(n, 1.3f, 3.3f, g, 1.05f, 5.6f, 6.1f, M("2f3f8f", .4f), true); Bx(n, 1.25f, 3.35f, 1.05f, 1.1f, 5.55f, 6.15f, Wood); Deco.Prop("CashRegister_01", n, 2.8f, 1.1f, 5.85f, 180, .6f); Deco.Prop("boombox", n, 1.8f, 1.1f, 5.85f, 0, .7f); Deco.Pic("w_signs/fiado", n, new Vector3(2.4f, 2.3f, 6.93f), 1.2f, .8f); Deco.Prop("tool_cart", n, new Vector3(-.4f, g, 5.6f), 0, .9f, true); Deco.Poster(n, "rafa", 1, new Vector3(-4.73f, 2.1f, 2.6f), 1.3f, -90, 2); Deco.Bunting(n, new Vector3(-4.7f, 3.2f, 1.4f), new Vector3(4.7f, 3.2f, 1.4f), .25f, .3f, "2f3f8f", "ffd23a", "f4f4f0"); Interior(n, new Vector3(0, 3, 3.5f), 8);
        for (int i = 0; i < 3; i++) Kit.MeshObj(n, Kit.TorusMesh(.34f, .14f, 22, 10), M(new[] { "ffd23a", "f4f4f0", "2f3f8f" }[i], .3f), new Vector3(4.6f - i * .06f, .26f + i * .27f, -.6f)); CounterPanel.Place(dyn, "borracharia", n); Npc.Place("rafa", dyn, n.TransformPoint(new Vector3(-1.2f, g, 3.0f)), 190, Pose.Idle);
    }

    // ---------- car wash at the petrol station ----------
    /// The game may replace what "clean" means for a car. Called when the brushes have done their work.
    public static Action<Car> OnWash = c => { if (c && c.body != null && c.body.paint) c.body.paint.SetFloat("_Grime", .04f); };
    static void CarWash(Transform st, Transform dyn)
    {
        var at = new Vector3(88.7f, .035f, -23.5f); Deco.Put("carwash", st, at, 180); foreach (float x in new[] { -2.1f, 2.1f }) foreach (float z in new[] { -3f, 0, 3 }) Deco.Col(st, at + new Vector3(x, 1.45f, z), new Vector3(.18f, 2.9f, .18f));
        var b = Kit.Node(dyn, at + new Vector3(2.9f, 0, 3.3f), "lavarapido", new Vector3(0, 180, 0)); Deco.Put("controlbox", b.transform, Vector3.zero); b.AddComponent<Washer>().centre = at; Simple.On(b, () => b.GetComponent<Washer>().Text(), p => b.GetComponent<Washer>().Go(), 3);
        SelfTest.Do["wash"] = () => { var c = Car.All.Find(x => x && x.def.id == "fusca") ?? Car.All[0]; c.transform.position = at + Vector3.up * .4f; Physics.SyncTransforms(); b.GetComponent<Washer>().Go(); };
        SelfTest.Do["dogride"] = () => { var c = Car.All.Find(x => x && x.def.id == "fusca") ?? Car.All[0]; c.transform.position = new Vector3(0, .5f, -2); Physics.SyncTransforms(); Dog.I.Command("vem"); Dog.I.transform.position = new Vector3(2, 0, -2); Game.I.player.Enter(c); };
        Deco.Prop("plastic_crate_02", st, at.x + 2.9f, .035f, at.z + 1.8f, 20); Deco.Prop("industrial_pastic_container", st, at.x + 2.95f, .035f, at.z + .9f, 80); Deco.Prop("WetFloorSign_01", st, at.x + 1.5f, .035f, at.z + 4.2f, 30); Deco.Put("oils", st, at + new Vector3(2.9f, .26f, 1.8f), 90, .35f);
    }

    static void Feira(Transform st, Transform dyn)
    {
        var o = new Vector3(-92.2f, .12f, 10.4f); Deco.Put("stall", st, o); Deco.Col(st, o + new Vector3(0, .5f, 0), new Vector3(2.7f, 1, 1.2f)); Npc.Place("lara", dyn, o + new Vector3(.3f, 0, 1.15f), 180, Pose.Wave); foreach (var q in new[] { new Vector3(1.95f, .2f, 10), new Vector3(2.0f, .8f, -20), new Vector3(-1.9f, .3f, 40) }) Deco.Prop(q.y > .5f ? "wooden_crate_02" : "plastic_crate_01", st, o.x + q.x, o.y, o.z + q.y, q.z); Deco.Prop("wicker_basket_01", st, o.x - 1.7f, o.y, o.z - .75f, 0, 1.3f); Deco.Prop("bananas", st, o.x - 1.7f, o.y + .08f, o.z - .75f, 30, .7f);
        var f = Kit.Node(st, o + new Vector3(-.55f, .95f, -.55f), "frutas"); Deco.Col(f.transform, Vector3.zero, new Vector3(1.4f, .5f, .5f)); Sell(f, "Sacola de frutas", 7, 26, 4, "Lara", "lara", "Leva a manga, que tá um mel! Colhi hoje de madrugada.", "Moça bonita não paga... paga sim, mas ganha uma laranja.", "Fruta é a gasolina de quem trabalha, viu?");
        Deco.Prop("plastic_monobloc_chair_01", st, -44.3f, .12f, 6.95f, 172 + 180); Deco.Put("pot_flor", st, new Vector3(-43.6f, .12f, 7.1f)); Deco.Put("pot_bou", st, new Vector3(-45.1f, .12f, 7.15f)); Deco.Put("pot_fern", st, new Vector3(-43.25f, .12f, 6.8f));
    }
}

/// Runs the car wash: money, water, foam, clean paint.
public class Washer : MonoBehaviour
{
    public Vector3 centre; float t; Car car; ParticleSystem foam;
    Car Here() { Car best = null; float d = 3.2f; foreach (var c in Car.All) if (c) { float q = Vector2.Distance(new Vector2(c.transform.position.x, c.transform.position.z), new Vector2(centre.x, centre.z)); if (q < d) { d = q; best = c; } } return best; }
    public string Text() { return t > 0 ? "Lavando... " + Mathf.CeilToInt(t) + " s" : Here() ? "[E] Lavar o carro   " + Game.Brl(15) : "Lava-rápido Espumão\nEstacione o carro embaixo das escovas"; }
    public void Go()
    {
        if (t > 0) return; car = Here(); if (!car) { Sfx.Play("error"); return; } if (!Game.I.Pay(15, "Lava-rápido")) return; t = 6; Sfx.At("splash", centre); StoryBus.Fire("carwash");
        if (!foam) { foam = new GameObject("espuma").AddComponent<ParticleSystem>(); foam.transform.position = centre + Vector3.up * 2.6f; var m = foam.main; m.startLifetime = 1.6f; m.startSpeed = .4f; m.startSize = new ParticleSystem.MinMaxCurve(.08f, .3f); m.gravityModifier = .5f; m.startColor = new Color(1, .96f, 1, .75f); m.maxParticles = 500; var s = foam.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(3.2f, .1f, 5); foam.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(Kit.Sh("Particle")) { mainTexture = Kit.Tex("softdot", 32, 32, (x, y) => { float r = new Vector2(x - .5f, y - .5f).magnitude * 2; return new Color(1, 1, 1, Mathf.Clamp01(1 - r)); }, false) }; } var e = foam.emission; e.rateOverTime = 260; foam.Play();
    }
    void Update() { if (t <= 0) return; float o = t; t -= Time.deltaTime; if ((int)o != (int)t && t > 0) Sfx.At("splash", centre, .25f, .8f); if (t > 0) return; var e = foam.emission; e.rateOverTime = 0; if (car && Buildings.OnWash != null) Buildings.OnWash(car); Game.I.Say("Brilhando! Dá até para usar o capô de espelho.", Kit.Hex("9fe0ff")); Sfx.Play("coin"); }
}
