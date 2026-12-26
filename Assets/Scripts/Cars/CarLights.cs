using UnityEngine;

/// Head lights like in a real car: side lights, dipped beam with a sharp upper edge, main beam that reaches far, and fog lamps.
public partial class Car
{
    /// 0 off, 1 side lights, 2 dipped beam, 3 main beam.
    public int lightMode; public bool fog, flash; public bool lights { get { return lightMode >= 2; } set { lightMode = value ? 2 : 0; } }
    float beamI = 2.2f; int beamNow = -1; Light fogLamp; static Texture2D low, high; public bool MainBeam { get { return flash || lightMode == 3; } }
    /// What shines now: 0 nothing, 1 dipped, 2 main.
    public int BeamState { get { return MainBeam ? 2 : lightMode == 2 ? 1 : 0; } }
    static readonly string[] LightName = { "Luzes apagadas.", "Lanternas.", "Farol baixo.", "Farol alto." };
    /// L: off, side lights, dipped beam and round again.
    public void NextLight() { lightMode = lightMode == 0 ? 1 : lightMode == 1 ? 2 : 0; Sfx.Play("tick"); Game.I.Say(LightName[lightMode]); }
    public void ToggleMain() { if (lightMode < 2) return; lightMode = lightMode == 3 ? 2 : 3; Sfx.Play("tick", 1.1f); Game.I.Say(LightName[lightMode]); }
    public void ToggleFog() { fog = !fog; Sfx.Play("tick"); Game.I.Say(fog ? "Farol de neblina ligado." : "Farol de neblina desligado."); }
    /// Lamp glow of the front for the body: side lights are dim, main beam is glaring.
    float FrontGlow { get { return MainBeam ? 1.7f : lightMode == 2 ? 1 : lightMode == 1 ? .28f : 0; } }
    void Beams(bool power)
    {
        int s = power ? BeamState : 0; if (s != beamNow)
        {
            beamNow = s; if (!low) { low = Cookie(false); high = Cookie(true); } foreach (var l in beams) { l.enabled = s > 0; if (s == 0) continue; bool h = s == 2; l.cookie = h ? high : low; l.spotAngle = h ? 58 : 84; l.range = h ? Moto ? 85 : 120 : Moto ? 34 : 46; l.transform.localEulerAngles = new Vector3(h ? 1.2f : .8f, 0, 0); }
            beamI = s == 2 ? Moto ? 2.7f : 3f : 3.1f; foreach (var l in beams) l.intensity = beamI;
        }
        bool f = power && fog; if (f && !fogLamp) { fogLamp = Kit.Lamp(transform, new Vector3(0, Moto ? .5f : .38f, def.len / 2 + .06f), Kit.Hex("ffe08a"), 19, 4.2f); fogLamp.type = LightType.Spot; fogLamp.spotAngle = 118; fogLamp.transform.localEulerAngles = new Vector3(9, 0, 0); fogLamp.name = "neblina"; } if (fogLamp && fogLamp.enabled != f) fogLamp.enabled = f;
    }
    /// Light pattern: dipped = bright below the horizon, dark above, with the small rise towards the right kerb; main = a round far spot.
    static Texture2D Cookie(bool far)
    {
        const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = far ? "farol_alto" : "farol_baixo" }; var c = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1, r = Mathf.Sqrt(u * u + v * v), edge = Mathf.Clamp01((1 - r) * 6), a;
                if (far) a = (Mathf.Exp(-r * r * 9) + .30f * Mathf.Exp(-(u * u * 2.2f + v * v * 7))) * edge; else { float cut = -.02f + Mathf.Clamp(u, 0, .35f) * .22f, below = Mathf.Clamp01((cut - v) / .035f); a = (.95f * Mathf.Exp(-(u * u * 3.2f + (v + .10f) * (v + .10f) * 34)) + .20f * Mathf.Exp(-(u * u * 2.4f + (v + .20f) * (v + .20f) * 14))) * below * edge + .012f * edge; }
                byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255); c[y * n + x] = new Color32(b, b, b, b);
            }
        t.SetPixels32(c); t.Apply(true, true); return t;
    }
}
