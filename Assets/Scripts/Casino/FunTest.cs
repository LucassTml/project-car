using System.IO;
using UnityEngine;

/// Automated checks and asset dumps for casino / arcade / track (only reachable from the self-test runner).
public static class FunTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Reg()
    {
        SelfTest.Do["fun_dump"] = () => { string d = Path.Combine(Path.GetTempPath(), "fun_faces"); Directory.CreateDirectory(d); foreach (var pf in Resources.LoadAll<GameObject>("Girls")) { var t = Girl.Portrait(pf.name) as Texture2D; if (t) File.WriteAllBytes(Path.Combine(d, pf.name + ".png"), t.EncodeToPNG()); } };
        SelfTest.Do["bj"] = () => { Go(Blackjack.I); }; SelfTest.Do["bj_bot"] = () => { Game.I.money = 50000; Blackjack.Bot = true; Go(Blackjack.I); };
        SelfTest.Do["rl"] = () => { Go(Roulette.I); }; SelfTest.Do["rl_bot"] = () => { Game.I.money = 50000; Roulette.Bot = true; Go(Roulette.I); };
        SelfTest.Do["slot"] = () => Go(SlotMachine.All[1]); SelfTest.Do["slot_b"] = () => Go(SlotMachine.All[4]); SelfTest.Do["slot_bot"] = () => { Game.I.money = 50000; SlotMachine.Bot = true; Go(SlotMachine.All[4]); };
        SelfTest.Do["pin"] = () => { Go(Pinball.I); }; SelfTest.Do["pin_bot"] = () => { Game.I.money = 500; Pinball.Bot = true; Go(Pinball.I); }; SelfTest.Do["fort"] = () => Go(Fortune.I); SelfTest.Do["fort_bet"] = () => Fortune.I.TestBet(); SelfTest.Do["up"] = () => Game.I.Close();
        foreach (var id in new[] { "pastel", "batebate", "capivara", "pecas", "rodovia", "passinho" }) { string q = id; SelfTest.Do["arc_" + q] = () => { Game.I.money = 5000; Cabinet.Bot = true; var c = Cabinet.All.Find(x => x.g.Id == q); Go(c); }; } SelfTest.Do["claw"] = () => { Game.I.money = 5000; Claw.Bot = true; Go(Claw.All[0]); }; SelfTest.Do["claw2"] = () => { Claw.Bot = true; Go(Claw.All[1]); }; SelfTest.Do["tickets"] = () => { ArcadeSave.AddTickets(400); foreach (var q in Arcade.Stickers) if (q[0] < 'm') ArcadeSave.Give("st_" + q); Game.I.Open(new TicketPanel()); }; System.Func<string, float, Car> Mk = (id, z) => { var c = Car.Create(PartDB.Car(id), new Vector3(292, .1f, -34), 90); c.Complete(.95f, .01f); c.owned = true; c.fuel = 30; return c; }; foreach (var e in Race.Events) { string q = e.id; SelfTest.Do["race_" + q] = () => { var g = Game.I; g.money = 9000; g.player.Teleport(Track.Office + Vector3.forward * 2, 0); Race.Bot = true; var c = Race.I.Mine() ?? Mk(CarId, 0); Race.I.StartEvent(Race.Events.Find(x => x.id == q)); }; } foreach (var id in new[] { "gol", "opala", "supra", "miata" }) { string q = id; SelfTest.Do["car_" + q] = () => { CarId = q; Mk(q, 0); }; } SelfTest.Do["raceinfo"] = () => { Debug.Log("[fun] L=" + TrackMap.L.ToString("F0") + Race.I.Info()); foreach (var e in Race.Events) if (e.kind == 0) Debug.Log("[fun] ai lap " + e.id + " " + TrackMap.LapTime(TrackMap.Profile(e.grip, e.vmax, e.acc, 6.5f + e.grip * 3)).ToString("F1")); }; SelfTest.Do["office"] = () => Game.I.Open(new RacePanel()); SelfTest.Do["fast"] = () => Time.timeScale = 6; SelfTest.Do["money"] = () => Debug.Log("[fun] money " + Game.I.money); SelfTest.Do["skip"] = () => { };
    }
    static string CarId = "gol";
    static void Go(Seat s) { var g = Game.I; if (g.panel != null) g.Close(); g.player.Teleport(s.transform.TransformPoint(new Vector3(0, .1f, 1.9f)), s.transform.eulerAngles.y + 180); Seat.TestReset(); Seat.FakeMouse = new Vector3(Screen.width * .5f, Screen.height * .4f); s.Sit(); }
}
