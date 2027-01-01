using System.Collections;
using System.Linq;
using UnityEngine;

/// v13: styles of the workshop and playable characters: buying, switching, saving, loading, new game, names in the texts. ./selftest.sh v13visual
public partial class SelfTest
{
    /// do:senta0 .. senta15 = somebody on the seat number n of the shops, seen from the side.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void V13Sit()
    {
        Do["fala"] = () => { Hud.Hide = false; Game.I.Speak("Akemi", "Hana, minha filha, obrigada pela ajuda! A oficina da Hana está linda."); }; Do["conversa"] = () => { Hud.Hide = false; TalkPanel.Start("vo_carta1"); };
        string[] who = { "akemi", "ped12", "tereza", "tiao", "bia", "ped03", "kenji", "luna" };
        for (int k = 0; k < 16; k++) { int i = k; Do["senta" + i] = () => { Region.Now(); var l = global::Spots.Names.Where(x => x.Contains(".mesa")).OrderBy(x => x).ToList(); if (i >= l.Count) return; var at = global::Spots.Pos(l[i]); float yaw = global::Spots.Yaw(l[i]); var g = Girl.Spawn(who[i % who.Length], null, at, yaw, i % 2 == 0 ? Pose.Talk : Pose.Drink); g.seated = true; var side = Quaternion.Euler(0, yaw + (i % 2 == 0 ? 55 : -60), 0); var p = Game.I.player; p.Teleport(at + side * Vector3.forward * 1.75f + Vector3.up * .05f, side.eulerAngles.y + 180); p.SetPitch(24); Debug.Log("[senta] " + i + " " + l[i]); }; }
    }
    IEnumerator V13Visual()
    {
        var g = Game.I; float t0; Check("starts as Vovô's workshop", Look.Id == "mecanica" && Quem.Now.id == "hana", Look.Id + " " + Quem.Now.id);
        g.money = 100; Check("no money, no paint", !Estilos.Buy("corrida") && Look.Id == "mecanica"); g.money = 20000; float m = g.money; Check("buy one", Estilos.Buy("corrida") && Look.Id == "corrida" && Mathf.Abs(m - g.money - Look.Get("corrida").price) < 1); Check("only once", !Estilos.Buy("corrida"));
        foreach (var s in Look.All) { t0 = Time.realtimeSinceStartup; Look.Set(s.id); P("  " + s.id + " in " + ((Time.realtimeSinceStartup - t0) * 1000).ToString("F0") + " ms"); yield return null; yield return null; Check("one set of furniture: " + s.id, GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(x => x.name == "workshop_style") == 1); }
        Look.Set("kawaii"); yield return null; var home = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name == "kawaii" && x.root.GetComponentsInChildren<Transform>(true).Length > 0).ToList(); int inHouse = home.Count(x => { for (var t = x; t; t = t.parent) if (t.name == "HomeInside") return x.gameObject.activeSelf; return false; }), inGarage = home.Count(x => { for (var t = x; t; t = t.parent) if (t.name == "GarageInside") return x.gameObject.activeSelf; return false; }); Check("house and garage follow", inHouse > 0 && inGarage > 0, inHouse + " " + inGarage);
        Check("not for free", !Estilos.Use("rua") || Creative.On); Estilos.Use("corrida"); Quem.Set("tadeu"); Girl.Wardrobe(); yield return null;
        Check("name in texts", Quem.Fix("Oi, Hana! Bem-vinda à casa da Hana.") == "Oi, Tadeu! Bem-vindo à casa do Tadeu.", Quem.Fix("Oi, Hana! Bem-vinda à casa da Hana.")); Check("whole words", Quem.Fix("Hanabi e HANAAA!") == "Hanabi e TADEUUU!", Quem.Fix("Hanabi e HANAAA!")); Check("he speaks for himself", Quem.Own("Obrigada, estou pronta.") == "Obrigado, estou pronto."); Check("body follows", g.player.body && g.player.body.Height > 1.7f, "" + (g.player.body ? g.player.body.Height : 0));
        float h = g.money; g.Earn(200, "Guincho: teste"); Check("towing bonus", Mathf.Abs(g.money - h - 220) < 1, "" + (g.money - h));
        Check("saved", SaveGame.SaveTo(1)); Look.Set("kawaii"); Quem.Set("hana"); Estilos.Owned.Clear(); yield return null; Check("loaded", SaveGame.Load()); yield return null; Check("style is back", Look.Id == "corrida" && Estilos.Owned.Contains("corrida"), Look.Id); Check("player is back", Quem.Now.id == "tadeu", Quem.Now.id);
        foreach (var p in Quem.All) { Quem.Set(p.id); Girl.Wardrobe(); yield return null; Check("model of " + p.id, g.player.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 1 && Girl.Chibi("hana", "happy") && Girl.Portrait("hana")); }
        SaveGame.ResetMods(); yield return null; Check("a new game starts plain", Look.Id == "mecanica" && Quem.Now.id == "hana" && !Estilos.Owned.Contains("corrida"), Look.Id + " " + Quem.Now.id);
    }
}
