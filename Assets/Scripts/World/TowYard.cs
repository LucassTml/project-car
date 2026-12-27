using UnityEngine;

/// The yard of the tow truck: an open lot between house 29's neighbours and the Pet Shop Caramelo, right across from the workshop.
public static partial class Buildings
{
    static void TowYard(Transform st, Transform dyn)
    {
        var n = Kit.Node(st, new Vector3(-6, 0, -8), "patio_guincho", new Vector3(0, 180, 0)).transform; Town.Occupy(n, -5, 5, -.3f, 11); const float g = .145f; var wall = Paint("f3d9a0", 1.1f); var band = M("2f6f8f", .3f); var steel = M("5a6068", .55f, .6f); var or = M("e8641c", .4f);
        Bx(n, -4.95f, 4.95f, -.1f, g, 0, 10.9f, Concrete, true); foreach (float s in new[] { -1f, 1f }) { Bx(n, s * 4.9f - .09f, s * 4.9f + .09f, g, 2.7f, .1f, 10.9f, wall, true); Bx(n, s * 4.9f - .11f, s * 4.9f + .11f, g, .75f, .1f, 10.9f, band); Bx(n, s * 4.9f - .13f, s * 4.9f + .13f, 2.7f, 2.78f, .06f, 10.92f, M("f2ead8")); } Bx(n, -4.95f, 4.95f, g, 3.1f, 10.8f, 10.98f, wall, true); Bx(n, -4.9f, 4.9f, g, .75f, 10.78f, 10.8f, band);
        // roof on posts over the back half
        foreach (float x in new[] { -4.6f, 4.6f }) foreach (float z in new[] { 3.2f, 7f, 10.6f }) Kit.Cyl(n, new Vector3(x, 1.95f, z), .06f, 3.65f, steel, null, false, 12); foreach (float z in new[] { 3.2f, 7f, 10.6f }) Bx(n, -4.7f, 4.7f, 3.72f, 3.84f, z - .05f, z + .05f, steel); var roof = Kit.Box(n, new Vector3(0, 3.98f, 6.9f), new Vector3(10, .06f, 8.3f), Zinc, true, new Vector3(-2.2f, 0, 0)); Bx(n, -5, 5, 3.52f, 4.06f, 2.72f, 2.78f, or); Kit.Text(n, new Vector3(0, 3.80f, 2.70f), "GUINCHO DO TIÃO  24 H", .34f, Kit.Hex("fff4e2")); 
        // hazard paint where the truck stands, chocks for the wheels
        for (int i = 0; i < 12; i++) foreach (float x in new[] { -2.15f, 1.05f }) Bx(n, x, x + .14f, g + .006f, g + .012f, .9f + i * .8f, 1.3f + i * .8f, i % 2 == 0 ? M("f0b41c", .2f) : M("2a2a2c", .2f)); Bx(n, -1.75f, 0.75f, g, g + .12f, 9.7f, 9.86f, M("f0b41c", .3f), true);
        // work corner
        Deco.Prop("Barrel_01", n, 4.1f, g, 9.9f); Deco.Prop("barrel_03", n, 3.35f, g, 10.2f, 30); Tyres(n, 4.2f, 8.3f, 4); Tyres(n, 3.5f, 8.7f, 2, .1f); Deco.Prop("hand_truck", n, 4.45f, g, 6.9f, -90); Deco.Prop("industrial_pastic_container", n, 2.4f, g, 10.1f, 8); Deco.Prop("plastic_monobloc_chair_01", n, 3.6f, g, 5.4f, 60); Deco.Prop("concrete_cat_statue", n, 4.45f, g, 1, -140, .8f); Deco.Prop("potted_plant_04", n, -4.3f, g, .8f);
        for (int i = 0; i < 4; i++) { Kit.Cyl(n, new Vector3(-4.78f, 1.75f, 4.6f + i * .55f), .012f, .10f, steel, new Vector3(0, 0, 90), false, 6); Kit.Torus(n, new Vector3(-4.76f, 1.52f, 4.6f + i * .55f), .19f, i % 2 == 0 ? .022f : .015f, i % 2 == 0 ? M("f0a020", .2f) : steel, new Vector3(90, 90, 0)); } Bx(n, -4.8f, -4.72f, 1.2f, 2.1f, 7.4f, 8.9f, M("8a5a33", .2f)); foreach (var q in new[] { "crowbar_01:7.6", "adjustable_wrench:7.95", "cross_pein_hammer:8.3", "bolt_cutters_01:8.65" }) { var w = q.Split(':'); var t = Deco.Prop(w[0], n, new Vector3(-4.68f, 1.65f, float.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture)), 0); if (t) t.transform.localRotation = Quaternion.Euler(0, 90, 90); }
        // the wall towards the street: rules, a phone box light
        Bx(n, 4.76f, 4.80f, 1.05f, 2.35f, 2.3f, 4.1f, M("22302a", .1f)); Kit.Text(n, new Vector3(4.745f, 2.12f, 3.2f), "COMO FUNCIONA", .15f, Kit.Hex("ffd84d"), new Vector3(0, 90, 0)); Kit.Text(n, new Vector3(4.745f, 1.63f, 3.2f), "1. toca o telefone\n2. você aceita (ou não)\n3. a chave destrava\n4. depois, devolva aqui", .095f, Kit.Hex("f7f3e0"), new Vector3(0, 90, 0)); Poster(n, "rafa", new Vector3(-4.79f, 1.6f, 2.4f), 1, -90, true, 1); Interior(n, new Vector3(0, 3.3f, 6.5f)); foreach (float x in new[] { -2.4f, 2.4f }) { Bx(n, x - .5f, x + .5f, 3.6f, 3.66f, 6.4f, 6.6f, M("dfe3e6", .4f)); Bx(n, x - .46f, x + .46f, 3.575f, 3.60f, 6.43f, 6.57f, Kit.Glow(Kit.Hex("fff0c8"), .9f)); }
        var b = Kit.Trigger(dyn, new Vector3(-10.72f, 1.7f, -11.2f), new Vector3(.3f, 1.4f, 1.9f), "quadro_guincho"); Simple.On(b.gameObject, () => TowService.Notice, p => { }, 3);
    }
}
