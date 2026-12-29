using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Everything that can be ordered, by id. Part ids come from PartDB; the rest is listed here.
public static class ShopStock
{
    public class Extra { public string id, name, note, icon; public int price; public float mass; }
    public static readonly Extra[] Extras = {
        new Extra{id="oil:20W50",name="Óleo de motor 20W50, 4 L",note="Mineral, grosso. Para motores antigos.",price=98,mass=4,icon="oil_barrel"}, new Extra{id="oil:15W40",name="Óleo de motor 15W40, 4 L",note="O meio do caminho.",price=124,mass=4,icon="oil_barrel"}, new Extra{id="oil:5W30",name="Óleo de motor 5W30, 4 L",note="Sintético fininho, para motores modernos.",price=189,mass=4,icon="oil_barrel"}, new Extra{id="coolant",name="Aditivo de radiador, 5 L",note="Pronto para usar. Cor-de-rosa.",price=48,mass=5,icon="water_drop"}, new Extra{id="brake",name="Fluido de freio DOT 4",note="Longe da pintura!",price=32,mass=1,icon="water_drop"}, new Extra{id="etanol",name="Galão com 20 L de etanol",note="Da usina para você.",price=105,mass=18,icon="local_gas_station"}, new Extra{id="gasolina",name="Galão com 20 L de gasolina",note="Gasolina comum.",price=145,mass=18,icon="local_gas_station"}, new Extra{id=Scanner.Id,name="Scanner de diagnóstico Olho Vivo",note="Aponte para a peça e leia tipo, estado e aperto, sem desmontar. Vira a ferramenta [5].",price=Scanner.Price,mass=1,icon="troubleshoot"}, new Extra{id="sabao",name="Kit de lavagem: balde, sabão e esponja",note="Lava seis carros na mão. Esfregue com o mouse.",price=42,mass=3,icon="soap"}, new Extra{id="extinguisher",name="Extintor de incêndio",note="Tomara que você nunca precise.",price=120,mass=5,icon="fire_extinguisher"} };
    /// A tool that is sold only once, and only to a workshop with a name.
    public static bool Single(string id) { return id == Scanner.Id; } public static bool ToolsOpen { get { return Scanner.Offered; } }
    /// Is this on sale here ("pc", "akemi", "posto", "turbo", ...)?
    public static bool Shown(string id, string shop) { return id != Scanner.Id || (shop == "pc" || shop == "turbo") && Scanner.Offered; }
    public static Extra X(string id) { if (id.StartsWith("mod:")) { var m = Car.ModOf(id.Substring(4)); return m == null ? null : new Extra { id = id, name = m.name, note = m.what, price = m.price, mass = 8, icon = m.icon }; } return Extras.FirstOrDefault(e => e.id == id); }
    /// Price for Hana: friends make it cheaper.
    public static int Price(string id) { var x = X(id); int p = x != null ? x.price : PartDB.Parts[id].price; return Mathf.Max(1, Mathf.RoundToInt(p * Story.PriceFactor(id))); }
    public static string Name(string id) { var x = X(id); return x != null ? x.name : PartDB.Parts[id].name; }
    public static float Mass(string id) { var x = X(id); return x != null ? x.mass : PartDB.Parts[id].mass; }
    public static Carryable Spawn(string id, Vector3 pos)
    {
        if (id.StartsWith("mod:")) return ModItem.Make(id.Substring(4), pos); if (id == Scanner.Id) { Scanner.Give(); return null; } if (id == WashKit.Id) return FluidItem.Make(id, WashKit.Uses, WashKit.Uses, pos); if (id == "extinguisher") return ToolItem.Extinguisher(pos); if (id.StartsWith("oil:")) return FluidItem.Make(id, 4, 4, pos); if (id == "coolant") return FluidItem.Make(id, 5, 5, pos); if (id == "brake") return FluidItem.Make(id, .5f, .5f, pos); if (id == "etanol" || id == "gasolina") return FluidItem.Make(id, 20, 20, pos); return PartItem.Make(PartDB.Parts[id], 1, pos, null, Random.Range(0, 360));
    }
}

/// Orders on their way.
public class Deliveries : MonoBehaviour
{
    public static Deliveries I; public class Order { public List<string> ids; public float left; } public readonly List<Order> orders = new List<Order>(); void Awake() { I = this; }
    public void Add(List<string> ids, bool express) { orders.Add(new Order { ids = ids, left = express ? Story.HeartLevel("duda") >= 3 ? 9 : 18 : 75 }); }
    void Update()
    {
        if (Game.I.title) return; for (int i = 0; i < orders.Count; i++) { var o = orders[i]; o.left -= Time.deltaTime; if (o.left > 0) continue; orders.RemoveAt(i--); for (int k = 0; k < o.ids.Count; k += 8) BoxItem.Make(o.ids.Skip(k).Take(8).ToList(), Layout.Delivery + new Vector3(Random.Range(-.6f, .6f), .3f + k * .05f, Random.Range(-.4f, .4f) - k * .06f)); Sfx.At("horn", Layout.Delivery, .8f, 1.5f); Voice.Play("duda", "hi1", null, .7f); Game.I.Say("Bibiii! A Duda deixou uma caixa na frente da oficina.", UI.Yellow); }
    }
}
