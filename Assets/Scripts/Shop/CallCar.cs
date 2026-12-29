using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// "Chamar meu carro": somebody brings one of the player's cars to the nearest street, for money, after a short wait.
public class CallCar : MonoBehaviour
{
    static CallCar I; Car car; float left; Vector3 at; float yaw; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (I) return; var g = new GameObject("CallCar"); DontDestroyOnLoad(g); I = g.AddComponent<CallCar>(); }
    public static bool Waiting { get { return I && I.car; } }
    static Vector3 Me { get { var p = Game.I.player; return p.Driving ? p.car.transform.position : p.transform.position; } }
    public static float Price(Car c) { return Mathf.Round((30 + Vector3.Distance(c.transform.position, Me) * .09f) / 5) * 5; }
    /// null = can be called, otherwise the reason.
    public static string Why(Car c)
    {
        if (Waiting) return "Já tem um a caminho"; if (c == Game.I.player.car) return "Você está nele"; if (Vector3.Distance(c.transform.position, Me) < 35) return "Está aqui perto"; if (c.lifted || c.LiftNow > .01f) return "Está no elevador"; if (TowRig.Carrying(c) || c.dyno) return "Está preso"; if (!c.AllWheels) return "Falta roda"; if (!c.motor || c.motor.seized || !c.motor.Has("block")) return "O motor não funciona"; if (c.fuel < .3f) return "Sem combustível"; if (c.Flipped) return "Está virado"; return null;
    }
    public static List<Car> Mine { get { return Car.All.Where(c => c && c.owned && c.def.id != TowRig.Id).OrderBy(c => Vector3.Distance(c.transform.position, Me)).ToList(); } }
    /// A free place at the side of the nearest road.
    static bool Spot(Car c, out Vector3 p, out float yaw)
    {
        float s, off; var r = Roads.Nearest(Me, out s, out off); p = Me; yaw = 0; if (r == null || Vector3.Distance(r.Beside(s, 0), Me) > 60) return false; float side = Mathf.Max(1.6f, r.half - c.def.wid / 2 - .25f); for (int i = 0; i < 24; i++) { float q = s + (i % 2 == 0 ? 1 : -1) * (5 + i / 2 * 5); if (q < 4 || q > r.Length - 4) continue; var v = r.Beside(q, side, .1f); float y = r.Yaw(q); v.y = RoadLife.Ground(v, v.y + 2) + .05f; if (Physics.CheckBox(v + Vector3.up * 1.1f, new Vector3(c.def.wid / 2 + .3f, .7f, c.def.len / 2 + .5f), Quaternion.Euler(0, y, 0), 1 | 1 << 9 | 1 << 10, QueryTriggerInteraction.Ignore)) continue; p = v; yaw = y; return true; } return false;
    }
    public static bool Order(Car c)
    {
        var w = Why(c); if (w != null) { Game.I.Say(w + ".", UI.Yellow); return false; } if (!Spot(c, out I.at, out I.yaw)) { Game.I.Say("Não tem rua por perto para deixar o carro.", UI.Yellow); return false; } if (!Game.I.Pay(Price(c), "Trazer o " + c.def.name)) return false; I.car = c; I.left = Mathf.Clamp(Vector3.Distance(c.transform.position, Me) / 22, 12, 45); Sfx.Play("mail", .6f); Game.I.Say("O " + c.def.name + " está a caminho. Uns " + Mathf.CeilToInt(I.left / 5) * 5 + " segundos.", UI.Green); return true;
    }
    void Update()
    {
        if (!car) { car = null; return; } var g = Game.I; if (!g || g.title || g.paused) { if (g && g.title) car = null; return; } if ((left -= Time.deltaTime) > 0) return; var c = car; if (c.driver) { car = null; return; } if (!Spot(c, out at, out yaw)) { left = 3; return; } car = null; c.lifted = false; c.Place(at, yaw); c.Hand(true); c.fuel = Mathf.Max(.2f, c.fuel - .4f); Physics.SyncTransforms(); Sfx.At("horn", at, .8f, 1.1f); g.Say("O " + c.def.name + " chegou. Está na beira da rua.", UI.Green); StoryBus.Fire("car_called:" + c.def.id);
    }
    /// Seconds until it arrives now (tests).
    public static void Hurry() { if (I) I.left = 0; }
}
/// The list to choose from.
public class CallPanel : IPanel
{
    Vector2 sc; public void OnClose() { }
    public void Draw()
    {
        var l = CallCar.Mine; var r = new Rect(560, 170, 800, 740); UI.CreamPanel(r); UI.T(new Rect(r.x + 50, r.y + 28, 620, 56), "Chamar meu carro", UI.PaperH, 38); UI.T(new Rect(r.x + 50, r.y + 84, 700, 34), "Alguém traz até a rua mais perto de você.", UI.PaperS, 20); if (UI.Close(r)) { Game.I.Close(); return; }
        var v = new Rect(r.x + 40, r.y + 134, 720, r.height - 170); sc = GUI.BeginScrollView(v, sc, new Rect(0, 0, 690, l.Count * 82)); if (l.Count == 0) UI.T(new Rect(0, 40, 690, 60), "Você ainda não tem carro.", UI.PaperS, 22, TextAnchor.UpperCenter);
        for (int i = 0; i < l.Count; i++) { var c = l[i]; var q = new Rect(0, i * 82, 690, 74); UI.Rect(q, new Color(.35f, .2f, .3f, .07f)); UI.Icon(new Rect(q.x + 12, q.y + 14, 46, 46), c.Moto ? "two_wheeler" : "directions_car", UI.Plum, 34); UI.T(new Rect(q.x + 74, q.y + 8, 370, 34), c.def.name, UI.PaperS, 22, TextAnchor.MiddleLeft); var w = CallCar.Why(c); UI.T(new Rect(q.x + 74, q.y + 40, 370, 28), Region.Name(c.transform.position) + (w != null ? "  •  " + w : ""), UI.PaperS, 17, TextAnchor.MiddleLeft); if (UI.Button(new Rect(q.xMax - 210, q.y + 11, 196, 52), w == null ? Game.Brl(CallCar.Price(c)) : "Não dá", w == null, w == null, null, 20)) { Game.I.Close(); CallCar.Order(c); break; } } GUI.EndScrollView();
    }
}
