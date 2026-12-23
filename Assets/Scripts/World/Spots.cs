using System.Collections.Generic;
using UnityEngine;

/// Named places in shops and public spaces where people stand, sit or park. The buildings register them, the people, missions and the map use them.
/// Names: "<shop>.porta" (pavement in front of the door), "<shop>.balcao" (behind the counter), "<shop>.cliente1..3" (standing customers), "<shop>.mesa1..2" (seats), "<shop>.vaga" (kerb in front, for cars).
public static class Spots
{
    public struct S { public Vector3 pos; public float yaw; }
    static readonly Dictionary<string, S> all = new Dictionary<string, S>();
    public static void Set(string name, Vector3 world, float yaw) { all[name] = new S { pos = world, yaw = yaw }; }
    /// Local place inside a shop node; yaw is relative to the shop (0 = facing away from the street, 180 = facing the street).
    public static void Set(string name, Transform shop, Vector3 local, float yaw) { Set(name, shop.TransformPoint(local), shop.eulerAngles.y + yaw); }
    public static bool Has(string name) { return all.ContainsKey(name); }
    public static bool Get(string name, out S s) { return all.TryGetValue(name, out s); }
    public static Vector3 Pos(string name) { S s; return all.TryGetValue(name, out s) ? s.pos : Vector3.zero; }
    public static float Yaw(string name) { S s; return all.TryGetValue(name, out s) ? s.yaw : 0; }
    public static IEnumerable<string> Names { get { return all.Keys; } }

    /// Shop ids by a word in their sign.
    static readonly string[] Ids = { "Farm:farmacia", "Turbo:turbo", "Cantina:cantina", "Banco:banco", "Móveis:moveis", "Flori:floricultura", "Eletr:eletronica", "Karao:karaoke", "Academia:academia", "Livraria:livraria", "Padaria:padaria", "Bar do:boteco", "Akemi:akemi", "Borracharia:borracharia" };
    public static string IdOf(string sign) { foreach (var i in Ids) { var q = i.Split(':'); if (sign.Contains(q[0])) return q[1]; } return null; }
    /// First guess for every shop; the builder of the shop may set better ones afterwards.
    public static void Defaults(Transform n, string sign, float w, float od)
    {
        var id = IdOf(sign); if (id == null) return; const float g = .14f; Set(id + ".porta", n, new Vector3(0, g, -1.1f), 0); Set(id + ".balcao", n, new Vector3(-1, g, od - .9f), 180); Set(id + ".cliente1", n, new Vector3(w * .18f, g, od * .42f), 20); Set(id + ".cliente2", n, new Vector3(-w * .24f, g, od * .36f), -30); Set(id + ".cliente3", n, new Vector3(w * .28f, g, od * .22f), 140); Set(id + ".vaga", n, new Vector3(0, .05f, -5f), 90);
    }
}
