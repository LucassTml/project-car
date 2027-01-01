using System.Collections.Generic;
using UnityEngine;

/// Posters and illustrations with the girls (Resources/Pic/art_*.jpg, made by Tools/girl_art.py from cutouts of the real models). `tall` = portrait format, else landscape.
public static class GirlArt
{
    public class Item { public string file, title, note; public bool tall = true; public float price = 60; public Texture2D Tex { get { return Resources.Load<Texture2D>("Pic/art_" + file); } } public float Aspect { get { var t = Tex; return t ? t.width / (float)t.height : .667f; } } }
    static Item I(string f, string t, string n, float p, bool tall = true) { return new Item { file = f, title = t, note = n, price = p, tall = tall }; }
    public static readonly Item[] All = {
        I("calendario", "Calendário da oficina", "Janeiro nunca acaba, mas é bonito.", 40),
        I("rainha", "Grande Prêmio da Vila", "Kaori, carro 01, zero modéstia.", 70),
        I("meianoite", "Midnight Drift", "Capa do single que só toca de madrugada.", 85),
        I("estrada", "Estrada do Sol (LP)", "City pop de garagem, com direito a chiado.", 85, false),
        I("revista", "Turbo & Cia nº 208", "A capa em que a Valentina não piscou.", 45),
        I("doutora", "Oficina Total", "Edição especial: o motor também tem sentimentos.", 45),
        I("verao", "Sal & Graxa", "Cheiro de protetor solar e óleo 20W50.", 65),
        I("cha", "Hora do café", "Akemi e Yuki em reunião muito importante.", 60, false),
        I("boost", "BOOST!", "Se a parede tremer, é só o quadro.", 65),
        I("som", "Jade Sound System", "Os vizinhos já pediram autógrafo e silêncio.", 70),
        I("entrega", "Duda Express", "Chega antes da fome.", 50),
        I("lua", "Noite de poesia", "Luna, a lua e um blefe.", 70),
        I("sakura", "Cassino da Sakura", "A casa sempre sorri.", 75),
        I("rivais", "Rivais", "Aya contra Kaori. A arquibancada escolheu as duas.", 90, false),
        I("banda", "Orquestra da Vila", "Cinco meninas, nenhum instrumento.", 80, false),
        I("girassol", "Girassol", "Um domingo sem capô aberto.", 60) };
}
public partial class Girl
{
    /// Poster number n of GirlArt.All (wraps around).
    public static Texture Art(int n) { var a = GirlArt.All; return a.Length == 0 ? null : a[(n % a.Length + a.Length) % a.Length].Tex; }
    /// One transparent cutout: name;girl[+girl2...];Pose;yaw;emotion;x;y;height;w;h  (several girls side by side with + , poses and yaws too)
    public static void Cut(string file, string[] q)
    {
        System.Func<string, float> F = s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); var who = q[1].Split('+'); var po = q[2].Split('+'); var ya = q[3].Split('+'); var em = q[4].Split('+'); var o = new Vector3(0, -300, 0); var l = new List<GameObject>(); float x = F(q[5]), y = F(q[6]), h = F(q[7]); int W = int.Parse(q[8]), H = int.Parse(q[9]);
        for (int i = 0; i < who.Length; i++)
        {
            var id = who[i].Split('@'); var at = o; if (id.Length > 1) { var v = id[1].Split(','); at += new Vector3(F(v[0]), 0, F(v[1])); }
            if (id[0].StartsWith("car:")) { var c = Car.Create(PartDB.Car(id[0].Substring(4)), at, F(ya[i % ya.Length])); c.Complete(.98f); c.rb.isKinematic = true; c.enabled = false; foreach (var lg in c.GetComponentsInChildren<LODGroup>()) lg.ForceLOD(0); Kit.SetLayer(c.gameObject, 20); l.Add(c.gameObject); continue; }
            var g = Spawn(id[0], null, at, F(ya[i % ya.Length]), (Pose)System.Enum.Parse(typeof(Pose), po[i % po.Length])); g.lookAtPlayer = false; g.studio = true; g.idle = g.home; g.emo = em[i % em.Length]; g.emoW = g.emo == "" ? 0 : 1; g.emoT = 9; if (po[i % po.Length] == "Idle") g.idle = 1; g.legMode = -1; for (int k = 0; k < 3; k++) g.Solve(1); g.camLook = o + new Vector3(x, 1.4f, -6); for (int k = 0; k < 3; k++) g.Write(1, 0); g.FaceNow(); g.Props(); g.SpringReset(); for (int k = 0; k < 60; k++) g.Springs(1 / 60f); g.StudioLight(); Kit.SetLayer(g.gameObject, 20); l.Add(g.gameObject);
        }
        float d = 8, pitch = q.Length > 10 ? F(q[10]) : 2; var t = PartIcon.Snap(o + new Vector3(x, y, 0), Quaternion.Euler(pitch, 0, 0), d, 2 * Mathf.Atan(h * .5f / d) * Mathf.Rad2Deg, W, H, new Color(0, 0, 0, 0)); System.IO.File.WriteAllBytes(file, t.EncodeToPNG()); Destroy(t); foreach (var g in l) { g.SetActive(false); Destroy(g); }
    }
}
