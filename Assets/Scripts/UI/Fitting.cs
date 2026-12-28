using UnityEngine;

/// "How do I set this?" screens: a live picture, a gauge with the right zone, and three short steps. One for every thing that is adjusted with the screwdriver.
/// Which parts are adjusted, and with which screen (UI/Tuning.cs).
public static class AdjustPanel { public static bool Has(string fam) { return fam == "timingbelt" || fam == "timingchain" || fam == "distributor" || fam == "carb" || fam == "vbelt"; } }
