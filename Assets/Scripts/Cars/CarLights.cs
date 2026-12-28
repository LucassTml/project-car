using UnityEngine;

/// Head lights like in a real car: side lights, dipped beam with a sharp upper edge, main beam that reaches far, and fog lamps.
public partial class Car
{
    /// 0 off, 1 side lights, 2 dipped beam, 3 main beam.
    public int lightMode; public bool fog, flash; public bool lights { get { return lightMode >= 2; } set { lightMode = value ? 2 : 0; } }
    int beamNow = -1; Light fogLamp; static Texture2D low, high; public bool MainBeam { get { return flash || lightMode == 3; } }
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
            // two lamps with one job each: [0] is the dipped beam and burns in both positions, [1] is the main beam and comes on top of it. They sit a little higher than the real ones, or a flat road far away would catch no light at all.
            beamNow = s; if (!low) { low = Cookie(false); high = Cookie(true); } float z = def.len / 2 + (Moto ? -.1f : .1f), y = Moto ? 1.25f : 1.35f + (def.wr - .29f) * 2;
            beams[0].enabled = s > 0; beams[0].cookie = low; beams[0].spotAngle = 104; beams[0].range = Moto ? 62 : 80; beams[0].intensity = Moto ? 3.2f : 4; beams[0].transform.localPosition = new Vector3(0, y, z); beams[0].transform.localEulerAngles = new Vector3(1.4f, 0, 0);
            beams[1].enabled = s == 2; beams[1].cookie = high; beams[1].spotAngle = 74; beams[1].range = Moto ? 170 : 240; beams[1].intensity = Moto ? 4.4f : 5.6f; beams[1].transform.localPosition = new Vector3(0, y + .55f, z); beams[1].transform.localEulerAngles = new Vector3(.9f, 0, 0);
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
                if (far) { float up = 1 - .72f * Mathf.Clamp01((v - .03f) / .10f); a = (Mathf.Exp(-(u * u * 9 + v * v * 90)) + .42f * Mathf.Exp(-(u * u * 3.4f + (v + .07f) * (v + .07f) * 26))) * up * edge; }
                else { float cut = -.012f + Mathf.Clamp(u, 0, .35f) * .16f, below = Mathf.Clamp01((cut - v) / .022f); a = (1.0f * Mathf.Exp(-(u * u * 2.6f + (v + .045f) * (v + .045f) * 420)) + .46f * Mathf.Exp(-(u * u * 2.4f + (v + .12f) * (v + .12f) * 60)) + .16f * Mathf.Exp(-(u * u * 2 + (v + .30f) * (v + .30f) * 12))) * below * edge; }
                byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255); c[y * n + x] = new Color32(b, b, b, b);
            }
        t.SetPixels32(c); t.Apply(true, true); return t;
    }
}
