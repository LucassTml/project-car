using UnityEngine;

/// How hard this game is: money, pay, time limits, wear, hunger, hints. Chosen for a new game, can be changed in the options at any time, stored in the save (Story value "dif", 0 = normal).
public static class Dif
{
    public class L { public int id; public string name, icon, text; public float start, pay, time, wear, hunger, think, hint; }
    /// In the order of the menu.
    public static readonly L[] All = {
        new L { id = 1, name = "Tranquila", icon = "spa", text = "Mais dinheiro, mais tempo nas missões, peças que duram mais.", start = 5000, pay = 1.25f, time = 1.5f, wear = .6f, hunger = .6f, think = 30, hint = .5f },
        new L { id = 0, name = "Normal", icon = "build", text = "O jogo como ele é. Erros custam, mas dá para respirar.", start = 3200, pay = 1, time = 1, wear = 1, hunger = 1, think = 60, hint = 1 },
        new L { id = 2, name = "Difícil", icon = "local_fire_department", text = "Pouco dinheiro, pagamento menor, relógio apertado.", start = 1500, pay = .75f, time = .78f, wear = 1.4f, hunger = 1.3f, think = 120, hint = 1.5f },
        new L { id = 3, name = "Raiz", icon = "whatshot", text = "Quase sem dinheiro, sem dica do [T], sem faixa verde de torque. Só o manual e o ouvido.", start = 700, pay = .6f, time = .65f, wear = 1.8f, hunger = 1.6f, think = 1e9f, hint = 2 } };
    public static int Pending;
    static int seen = -1; static L now = All[1]; public static L Now { get { int k = Creative.On ? 0 : (int)Story.V("dif"); if (k != seen) { seen = k; now = System.Array.Find(All, x => x.id == k) ?? All[1]; } return now; } }
    public static float Pay(float v) { var n = Now; return n.pay == 1 || v <= 0 ? v : Mathf.Max(1, Mathf.Round(v * n.pay)); }
    public static float Time_(float s) { return s <= 0 ? s : Mathf.Round(s * Now.time); }
    public static void Set(int id) { Story.Set("dif", id); }
    /// Right after a new game was made.
    public static void Begin() { Set(Pending); Game.I.money = Now.start; }
}
