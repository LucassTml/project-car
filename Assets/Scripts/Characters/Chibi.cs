using UnityEngine;

/// Original hand-built chibi figurines: big head, tiny body. Collectables for the shelf at home.
public static class Chibi
{
    static Material T(string hex) { var m = new Material(Kit.Sh("Toon")); m.color = Kit.Hex(hex); m.SetFloat("_Cutoff", 0); m.SetFloat("_Outline", .0012f); return m; }
    public static GameObject Make(string id, Transform parent, Vector3 pos, float scale = 1, float yaw = 180)
    {
        string hair = "ff8fbf", cloth = "3b6fd0", eye = "3aa0d8", extra = "goggles"; switch (id) { case "chibi_mika": hair = "2c2536"; cloth = "8a2be2"; eye = "ff8a1a"; extra = "ears"; break; case "chibi_sakura": hair = "ffe9a8"; cloth = "ff9cc8"; eye = "4a7fe0"; extra = "ribbon"; break; case "chibi_luna": hair = "dfeaff"; cloth = "1c2c5a"; eye = "7be04a"; extra = "horns"; break; case "chibi_yuki": hair = "2a3a78"; cloth = "f0f0f0"; eye = "e05a2a"; extra = "clip"; break; case "chibi_bia": hair = "8a4a2a"; cloth = "f2c230"; eye = "3a9a5a"; extra = "buns"; break; }
        var g = Kit.Node(parent, pos, id, new Vector3(0, yaw, 0)); g.transform.localScale = Vector3.one * scale; var t = g.transform; var H = T(hair); var S = T("ffe3d3"); var C = T(cloth); var W = T("ffffff"); var K = T("2a1a22"); K.SetFloat("_Outline", 0); W.SetFloat("_Outline", 0); var E = T(eye); E.SetFloat("_Outline", 0); var P = T("ff9fb0"); P.SetFloat("_Outline", 0);
        Kit.Cyl(t, new Vector3(0, .008f, 0), .055f, .016f, T("ffffff")); foreach (var s in new[] { -1f, 1f }) { Kit.Cyl(t, new Vector3(s * .016f, .038f, 0), .011f, .045f, S); Kit.Ball(t, new Vector3(s * .016f, .021f, .004f), new Vector3(.027f, .018f, .036f), T("7a3a2a")); Kit.Cyl(t, new Vector3(s * .036f, .082f, .004f), .008f, .04f, S, new Vector3(0, 0, s * 38)); Kit.Ball(t, new Vector3(s * .049f, .068f, .006f), Vector3.one * .018f, S); }
        Kit.Cone(t, new Vector3(0, .072f, 0), .037f, .02f, .055f, C); Kit.Cone(t, new Vector3(0, .052f, 0), .042f, .034f, .012f, W); Kit.Ball(t, new Vector3(0, .098f, .018f), new Vector3(.022f, .014f, .01f), T("e0559a")); Kit.Ball(t, new Vector3(0, .15f, 0), new Vector3(.112f, .1f, .104f), S);
        Kit.Ball(t, new Vector3(0, .163f, -.012f), new Vector3(.132f, .112f, .116f), H); for (int i = 0; i < 6; i++) { float a = -48 + i * 19.2f; var q = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, .05f); Kit.Ball(t, new Vector3(q.x, .182f - Mathf.Abs(a) * .0002f, q.z - .001f), new Vector3(.029f, .042f, .02f), H, new Vector3(14, a, (i - 2.5f) * 5)); }
        foreach (var s in new[] { -1f, 1f }) { Kit.Ball(t, new Vector3(s * .056f, .135f, .012f), new Vector3(.024f, .075f, .03f), H, new Vector3(0, 0, s * -7)); float ex = s * .023f, ez = .0475f; Kit.Ball(t, new Vector3(ex, .144f, ez), new Vector3(.021f, .029f, .008f), K); Kit.Ball(t, new Vector3(ex, .142f, ez + .0014f), new Vector3(.017f, .023f, .008f), E); Kit.Ball(t, new Vector3(ex, .144f, ez + .003f), new Vector3(.009f, .012f, .006f), K); Kit.Ball(t, new Vector3(ex - .004f, .15f, ez + .0045f), Vector3.one * .0062f, W); Kit.Ball(t, new Vector3(s * .034f, .128f, .043f), new Vector3(.012f, .006f, .004f), P); }
        Kit.Ball(t, new Vector3(0, .125f, .0505f), new Vector3(.009f, .005f, .004f), T("d8586a"));
        foreach (var s in new[] { -1f, 1f }) switch (extra)
            {
                case "goggles": Kit.Cyl(t, new Vector3(s * .02f, .207f, .036f), .015f, .012f, T("d8a03a"), new Vector3(60, 0, 0)); Kit.Cyl(t, new Vector3(s * .02f, .211f, .041f), .011f, .008f, T("8fe3ff"), new Vector3(60, 0, 0)); Kit.Ball(t, new Vector3(s * .07f, .12f, -.02f), new Vector3(.03f, .085f, .03f), H, new Vector3(0, 0, s * 16)); break;
                case "ears": Kit.Cone(t, new Vector3(s * .038f, .222f, 0), .02f, .002f, .036f, H, new Vector3(0, 0, -s * 18), 10); Kit.Cone(t, new Vector3(s * .038f, .221f, .006f), .012f, .001f, .026f, P, new Vector3(0, 0, -s * 18), 10); Kit.Ball(t, new Vector3(s * .078f, .12f, -.015f), new Vector3(.026f, .1f, .026f), H, new Vector3(0, 0, s * 20)); break;
                case "ribbon": Kit.Ball(t, new Vector3(s * .02f + .035f, .218f, -.005f), new Vector3(.032f, .024f, .012f), T("38b08a"), new Vector3(0, 0, s * 20)); Kit.Ball(t, new Vector3(s * .045f, .09f, -.045f), new Vector3(.04f, .12f, .03f), H); break;
                case "horns": Kit.Cone(t, new Vector3(s * .06f, .215f, 0), .009f, .003f, .045f, T("2ad0c0"), new Vector3(0, 0, -s * 14), 8); break;
                case "clip": if (s > 0) { Kit.Box(t, new Vector3(.04f, .186f, .044f), new Vector3(.02f, .005f, .004f), T("ff5a2a"), false, new Vector3(0, 0, 45)); Kit.Box(t, new Vector3(.04f, .186f, .044f), new Vector3(.02f, .005f, .004f), T("ff5a2a"), false, new Vector3(0, 0, -45)); } break;
                case "buns": Kit.Ball(t, new Vector3(s * .05f, .215f, -.01f), Vector3.one * .046f, H); break;
            }
        return g;
    }
}
