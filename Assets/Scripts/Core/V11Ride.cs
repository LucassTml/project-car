using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// v11, mode "carona11": Dona Tereza's trip to the beach, driven on the real road with the real suspension: calmly, then roughly. Also where every mission person stands, and the frog under the bonnet.
public partial class SelfTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void RideDo()
    {
        foreach (var id in new[] { "uno", "brasilia", "kombi", "fusca", "gol", "opala" }) { var k = id; Do["sapo_" + k] = () => { foreach (var o in Car.All.ToList()) if (o) { if (o.motor) Destroy(o.motor.gameObject); Destroy(o.gameObject); } var c = Car.Create(PartDB.Car(k), new Vector3(-60, .1f, 40), 0); c.Complete(.8f); c.hoodOpen = true; Quirk.Attach(c, new Job { faults = new[] { "perereca" } }); Hud.Hide = true; var q = c.GetComponentInChildren<Quirk>(); Debug.Log("[frog] " + k + " " + (q ? c.transform.InverseTransformPoint(q.transform.position).ToString("F2") : "-")); }; }
        Do["tereza_praia"] = () => { Story.Set("q_tutorial"); Hud.Hide = true; Quests.Resume("e_passeio", 2, false); };
    }
    /// Along the marked route at the wished speed (m/s). rough: full brake again and again, wheel thrown about.
    static IEnumerator RideAlong(Car car, Vector3 goal, float kmh, float limit, bool rough, System.Action<float> done, bool keys = false)
    {
        var p = Game.I.player; Route.To(goal); var way = Route.Path.ToList(); int k = 1; float t = 0, kb = 0, ks = 0, kt = 0; while (t < limit)
        {
            float dt = Time.deltaTime; t += dt; var me = car.transform.position; while (k < way.Count - 1 && new Vector2(way[k].x - me.x, way[k].z - me.z).magnitude < 5 + Mathf.Abs(car.speed) * .45f) k++; float left = new Vector2(goal.x - me.x, goal.z - me.z).magnitude; if (left < 6 || k >= way.Count - 1 && left < 12) { p.TestInput(0, .5f, 0, false); if (Mathf.Abs(car.speed) < .6f) break; yield return null; continue; }
            var l = car.transform.InverseTransformPoint(way[k]); float ang = Mathf.Atan2(l.x, Mathf.Max(.1f, l.z)) * Mathf.Rad2Deg, bend = 0; for (int i = k; i < Mathf.Min(way.Count - 2, k + 4); i++) { var a = way[i] - way[Mathf.Max(0, i - 1)]; var b = way[i + 1] - way[i]; a.y = b.y = 0; bend = Mathf.Max(bend, Vector3.Angle(a, b)); }
            float want = Mathf.Min(kmh / 3.6f, rough ? 99 : Mathf.Lerp(kmh / 3.6f, 4.5f, bend / 34)); want = Mathf.Min(want, 3 + left * .35f); bool stamp = rough && t % 7 > 5.4f; float v = car.speed; if (keys) { /* a keyboard knows only everything or nothing */ kt = Mathf.MoveTowards(kt, v < want ? 1 : 0, dt * 3.5f); kb = Mathf.MoveTowards(kb, v > want + 1.6f ? 1 : 0, dt * 5); float h = Mathf.Clamp(ang / 22, -1, 1); h = Mathf.Abs(h) > .07f && ks * Mathf.Sign(h) < Mathf.Abs(h) ? Mathf.Sign(h) : 0; /* taps */ ks = Mathf.MoveTowards(ks, h, dt * (h == 0 || h * ks < 0 ? 4.4f : 2.6f)); p.TestInput(kt, kb, ks, false); } else p.TestInput(stamp ? 0 : Mathf.Clamp01((want - v) * .5f), stamp ? 1 : Mathf.Clamp((v - want - .8f) * .16f, 0, .5f), Mathf.Clamp(ang / 22, -1, 1), false); if (!car.motor.running) { car.ignitionOn = true; car.motor.running = true; car.motor.rpm = 1300; } yield return null;
        }
        Route.Clear(); if (done != null) done(t);
    }
    IEnumerator V11Ride()
    {
        var g = Game.I; var p = g.player; Story.Plain = false; Story.Set("plain", 0); Story.Set("q_tutorial"); Story.Set("wheels"); g.hour = 10; g.money = 9000; yield return null; foreach (var o in Car.All.ToList()) if (o) Destroy(o.gameObject); yield return null; Region.Now(); yield return new WaitForSeconds(.5f); foreach (var tr in Traffic.All) tr.gameObject.SetActive(false);
        foreach (var id in new[] { "gol", "fusca" }) for (int mode = 0; mode < 3; mode++)
        {
            bool rough = mode == 2, keys = mode == 1; if (sub != null && sub != "" && !sub.Contains(id)) continue;
            Quests.Active.Clear(); Missions.StopAll(); Story.ClearPrefix("mf_e_passeio"); Story.Set("q_e_passeio", 0); Story.Set("ran_" + id); var c = Car.Create(PartDB.Car(id), new Vector3(-30, .1f, -2.2f), 270); c.Complete(.9f, .02f); c.owned = true; c.fuel = 30; c.charge = 1; yield return new WaitForSeconds(.4f); p.Enter(c); c.ignitionOn = true; c.motor.running = true; c.motor.rpm = 1400; c.motor.temp = 80; c.autoBox = true; c.Hand(false); c.gear = 1;
            Quests.Resume("e_passeio", 1, false); yield return new WaitForSeconds(.3f); var trip = Missions.Of("e_passeio") as Trip; if (trip == null) { Check("the trip runs", false); yield break; } yield return RideAlong(c, trip.legs[0].p, 25, 25, false, null); float t0 = Time.time; while (!trip.started && Time.time - t0 < 5) { p.TestInput(0, .6f, 0, false); yield return null; } Check("Dona Tereza gets in", trip.started, c.transform.position.ToString("F0")); float took = 0; var route = RideAlong(c, trip.legs[1].p, rough ? 75 : 52, 150, rough, x => took = x, keys); float most = 0, sum = 0, note = 0; var hist = new int[12]; string where = "";
            while (route.MoveNext()) { most = Mathf.Max(most, trip.feel.G); hist[Mathf.Clamp((int)trip.feel.G, 0, 11)]++; sum++; if (trip.feel.G > 8 && !rough && Time.time > note) { note = Time.time + 1; where += "\n      " + trip.feel.Part.ToString("F1") + " at " + c.transform.position.ToString("F0") + " " + (c.speed * 3.6f).ToString("F0") + " km/h, mood " + trip.Mood.ToString("F1"); } if (trip.Done || !Quests.IsActive("e_passeio")) break; yield return route.Current; } p.TestInput(0, 1, 0, false); t0 = Time.time; while (!trip.Done && Time.time - t0 < 3) yield return null;
            string info = "mood " + trip.Mood.ToString("F0") + " %, " + took.ToString("F0") + " s, most " + most.ToString("F1") + " m/s2 [" + string.Join(" ", hist.Select(h => (h * 100 / Mathf.Max(1, sum)).ToString("F0"))) + "] at " + c.transform.position.ToString("F0") + where; if (!rough) { Check(id + (keys ? ", keyboard" : "") + ": a calm trip loses less than 5 %", trip.Mood > 95, info); Check("arrived", trip.Done, info); } else Check(id + ": rough driving is felt", trip.Mood < 90, info);
            Quests.Active.Clear(); Missions.StopAll(); if (p.Driving) p.Leave(); Destroy(c.motor.gameObject); Destroy(c.gameObject); yield return null;
        }
    }
}
