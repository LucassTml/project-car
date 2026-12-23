using System;

/// Things that happen in the game are announced here; the story and quests listen.
public static class StoryBus
{
    public static event Action<string, float> OnEvent;
    /// e.g. Fire("race_finish:circuito", 1) value = position;  Fire("arcade:pastel_run", 1200) value = score;  Fire("first_start:gol");  Fire("blackjack_win", 250);  Fire("dog_sit")
    public static void Fire(string what, float value = 0) { if (OnEvent != null) OnEvent(what, value); }
}
