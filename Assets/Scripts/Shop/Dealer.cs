using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// New cars bought in town arrive at Hana's own garage after some days. The building and its counter live in World/.
public static class Dealer
{
    [Serializable] public class Order { public string car; public Color col; public int day; }
    [Serializable] class S { public List<Order> l = new List<Order>(); }
    public static readonly List<Order> Orders = new List<Order>();
    /// Parking places of the garage at home: xyz position, w yaw. Filled by the world builder.
    public static readonly List<Vector4> Garage = new List<Vector4>();
    public static bool Buy(CarDef d, Color col, float price, int days)
    {
        if (!Game.I.Pay(price, "Concessionária: " + d.name)) return false; Orders.Add(new Order { car = d.id, col = col, day = Game.I.day + days }); Game.I.Say(d.name + " comprado! Chega na garagem da sua casa em " + days + (days == 1 ? " dia." : " dias."), Kit.Hex("a8ffb0")); StoryBus.Fire("car_ordered:" + d.id, price); return true;
    }
    /// First free place in the garage, or the kerb in front of the house.
    public static Vector4 Spot() { foreach (var g in Garage) if (!Car.All.Any(c => c && Vector2.Distance(new Vector2(c.transform.position.x, c.transform.position.z), new Vector2(g.x, g.z)) < 2.4f)) return g; return new Vector4(Layout.House.x - 6, .1f, 5.9f, 90); }
    static void Morning()
    {
        foreach (var o in Orders.Where(o => o.day <= Game.I.day).ToList()) { Orders.Remove(o); var d = PartDB.Car(o.car); if (d == null) continue; var s = Spot(); var c = Car.Create(d, new Vector3(s.x, s.y, s.z), s.w, o.col); c.Complete(.98f, .02f); c.owned = true; Game.I.Say("Seu " + d.name + " chegou! Está na garagem de casa.", Kit.Hex("ffe08a")); StoryBus.Fire("car_bought:" + d.id); }
    }
    public static void Persist() { Orders.Clear(); Game.I.OnNewDay += Morning; SaveGame.Register("dealer", () => JsonUtility.ToJson(new S { l = Orders }), t => { Orders.Clear(); if (!string.IsNullOrEmpty(t)) Orders.AddRange(JsonUtility.FromJson<S>(t).l); }); }
}
