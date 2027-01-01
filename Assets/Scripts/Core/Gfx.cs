using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

/// Picture quality: deferred lighting, post effects, interior light volumes, room reflections.
public static class Gfx
{
    public static int Quality = 2;                    // 0 low, 1 medium, 2 high, 3 ultra
    /// The smallest preset (below low). Shadows: 4 = none at all.
    public static bool Lite;
    /// How many people walk about, and how many nameless customers stand in shops.
    public static int Crowd { get { return Lite ? 6 : Fast == 2 || Quality == 0 ? 10 : Fast == 1 || Quality == 1 ? 14 : 18; } } public static int Guests { get { return Lite ? 3 : Quality == 0 ? 5 : 9; } }
    public static bool MotionBlur, Mirrors = true, VSync = true; public static float Brightness = 1; public static int FpsCap = 0;
    /// Single choices from the options screen; -1 = follow the quality preset. AA: 0 off, 1 FXAA, 2 SMAA, 3 TAA.
    public static int AA = 2, Shadows = -1, AO = -1, SSR = -1, Textures = -1, View = -1, MirrorQ = 1; public static bool Bloom_ = true, Vig = true; public static float Scale = 1;
    /// "Mais FPS": 0 off, 1 almost the same picture for much less work, 2 everything that costs is cut. Works on top of the chosen quality.
    public static int Fast; public static float ScaleNow { get { return Scale > 1.01f ? Scale : Scale * (Fast == 1 ? .85f : Fast == 2 ? .68f : 1); } }
    static PostProcessResources res; static PostProcessVolume vol; static readonly List<PostProcessLayer> layers = new List<PostProcessLayer>();
    static AmbientOcclusion ao; static Bloom bloom; static ColorGrading grade; static ScreenSpaceReflections ssr; static Vignette vig; static MotionBlur mb; static DepthOfField dof;

    /// Full effects on a camera (player, title, cutscene).
    public static void Setup(Camera c)
    {
        c.allowHDR = true; c.allowMSAA = false; c.renderingPath = RenderingPath.DeferredShading;
        if (!res) res = Resources.Load<PostProcessResources>("PostProcessResources"); if (!res) { Debug.LogError("PostProcessResources missing"); return; }
        var l = c.gameObject.AddComponent<PostProcessLayer>(); l.Init(res); l.volumeLayer = 1; l.volumeTrigger = c.transform; l.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing; layers.Add(l); Volume(); Apply(); if (far[Tiny] > 0) Limits(c);
    }
    static void Volume()
    {
        if (vol) return;
        ao = ScriptableObject.CreateInstance<AmbientOcclusion>(); ao.enabled.Override(true); ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance); ao.intensity.Override(.75f); ao.thicknessModifier.Override(1.4f); ao.ambientOnly.Override(false);
        bloom = ScriptableObject.CreateInstance<Bloom>(); bloom.enabled.Override(true); bloom.intensity.Override(2.2f); bloom.threshold.Override(1.05f); bloom.softKnee.Override(.6f); bloom.diffusion.Override(6.5f); bloom.clamp.Override(14f);
        grade = ScriptableObject.CreateInstance<ColorGrading>(); grade.enabled.Override(true); grade.gradingMode.Override(GradingMode.HighDefinitionRange); grade.tonemapper.Override(Tonemapper.Neutral); grade.postExposure.Override(.18f); grade.contrast.Override(9); grade.saturation.Override(13); grade.temperature.Override(4);
        vig = ScriptableObject.CreateInstance<Vignette>(); vig.enabled.Override(true); vig.intensity.Override(.2f); vig.smoothness.Override(.5f);
        ssr = ScriptableObject.CreateInstance<ScreenSpaceReflections>(); ssr.enabled.Override(false); ssr.preset.Override(ScreenSpaceReflectionPreset.Medium); ssr.maximumMarchDistance.Override(25); ssr.distanceFade.Override(.3f); ssr.vignette.Override(.4f);
        mb = ScriptableObject.CreateInstance<MotionBlur>(); mb.enabled.Override(false); mb.shutterAngle.Override(140); mb.sampleCount.Override(8);
        dof = ScriptableObject.CreateInstance<DepthOfField>(); dof.enabled.Override(false); dof.focusDistance.Override(3); dof.aperture.Override(3.2f); dof.focalLength.Override(60); dof.kernelSize.Override(KernelSize.Medium);
        vol = PostProcessManager.instance.QuickVolume(0, 100, ao, bloom, grade, vig, ssr, mb, dof); vol.isGlobal = true; Object.DontDestroyOnLoad(vol.gameObject);
    }
    /// Blur the background behind something at this distance (0 = off). For dialogue close-ups and menus.
    public static void Focus(float dist, float aperture = 3.2f) { Volume(); dof.enabled.Override(dist > 0 && Quality > 0); if (dist > 0) { dof.focusDistance.Override(dist); dof.aperture.Override(aperture); } }

    public static void SetQuality(int q) { Quality = Mathf.Clamp(q, 0, 3); Apply(); }
    public static void Apply()
    {
        int q = Quality; QualitySettings.shadows = q == 0 ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All; QualitySettings.shadowResolution = q >= 2 ? UnityEngine.ShadowResolution.VeryHigh : q == 1 ? UnityEngine.ShadowResolution.High : UnityEngine.ShadowResolution.Medium;
        QualitySettings.shadowDistance = new[] { 30, 60, 90, 130 }[q]; QualitySettings.shadowCascades = q <= 1 ? 2 : 4; QualitySettings.shadowCascade2Split = .28f; QualitySettings.shadowCascade4Split = new Vector3(.06f, .17f, .42f); QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.shadowNearPlaneOffset = 3;
        QualitySettings.antiAliasing = 0; QualitySettings.pixelLightCount = new[] { 3, 5, 8, 10 }[q]; QualitySettings.anisotropicFiltering = q == 0 ? AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable; QualitySettings.skinWeights = q == 0 ? SkinWeights.TwoBones : SkinWeights.FourBones; QualitySettings.lodBias = new[] { 1f, 1.5f, 2, 3 }[q]; QualitySettings.globalTextureMipmapLimit = q == 0 ? 1 : 0; QualitySettings.softParticles = q > 1;
        QualitySettings.vSyncCount = VSync ? 1 : 0; Application.targetFrameRate = VSync || FpsCap <= 0 ? -1 : FpsCap;
        int sq = Shadows < 0 || Shadows > 3 ? q : Shadows; if (Shadows >= 0 && Shadows < 4) { QualitySettings.shadows = sq == 0 ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All; QualitySettings.shadowResolution = sq >= 2 ? UnityEngine.ShadowResolution.VeryHigh : sq == 1 ? UnityEngine.ShadowResolution.High : UnityEngine.ShadowResolution.Medium; QualitySettings.shadowDistance = new[] { 30, 60, 90, 130 }[sq]; QualitySettings.shadowCascades = sq <= 1 ? 2 : 4; }
        if (Shadows == 4 || Lite && Shadows < 0) QualitySettings.shadows = UnityEngine.ShadowQuality.Disable; if (Lite) { QualitySettings.pixelLightCount = 2; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable; QualitySettings.lodBias = .7f; QualitySettings.skinWeights = SkinWeights.TwoBones; } Reach();
        if (Fast > 0 && !Lite) { QualitySettings.shadowDistance = Mathf.Min(QualitySettings.shadowDistance, Fast == 1 ? 58 : 34); QualitySettings.shadowCascades = 2; QualitySettings.shadowCascade2Split = Fast == 1 ? .22f : .3f; if (QualitySettings.shadowResolution > UnityEngine.ShadowResolution.High) QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High; if (Fast == 2 && QualitySettings.shadows != UnityEngine.ShadowQuality.Disable) QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly; QualitySettings.pixelLightCount = Mathf.Min(QualitySettings.pixelLightCount, Fast == 1 ? 5 : 3); QualitySettings.lodBias = Mathf.Min(QualitySettings.lodBias, Fast == 1 ? 1.7f : 1.1f); QualitySettings.softParticles = false; if (Fast == 2) QualitySettings.skinWeights = SkinWeights.TwoBones; }
        full = QualitySettings.shadowDistance; inRoom = false; roomT = 0; if (Textures >= 0) QualitySettings.globalTextureMipmapLimit = 2 - Textures; if (View >= 0) QualitySettings.lodBias = new[] { 1f, 2f, 3.4f }[View];
        if (!vol) return; layers.RemoveAll(l => !l); foreach (var l in layers) { l.antialiasingMode = Fast == 2 && AA > 1 ? PostProcessLayer.Antialiasing.FastApproximateAntialiasing : AA == 0 ? PostProcessLayer.Antialiasing.None : AA == 1 ? PostProcessLayer.Antialiasing.FastApproximateAntialiasing : AA == 3 ? PostProcessLayer.Antialiasing.TemporalAntialiasing : PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing; l.temporalAntialiasing.jitterSpread = .75f; l.temporalAntialiasing.sharpness = .28f; l.temporalAntialiasing.stationaryBlending = .93f; l.temporalAntialiasing.motionBlending = .78f; l.subpixelMorphologicalAntialiasing.quality = SubpixelMorphologicalAntialiasing.Quality.High; l.fastApproximateAntialiasing.keepAlpha = false; RenderScale.On(l.GetComponent<Camera>()); }
        ao.enabled.Override(Fast < 2 && (AO < 0 ? q > 0 : AO > 0)); ssr.enabled.Override(Fast == 0 && (SSR < 0 ? q >= 3 : SSR > 0)); ssr.preset.Override(ScreenSpaceReflectionPreset.Medium); mb.enabled.Override(MotionBlur); bloom.enabled.Override(Bloom_); vig.enabled.Override(Vig); bloom.fastMode.Override(q < 2 || Fast > 0); grade.postExposure.Override(.18f + (Brightness - 1) * 1.5f);
    }

    /// Screen pixels of a world point, whatever size the picture is rendered at.
    public static Vector3 ToScreen(Camera c, Vector3 w) { var v = c.WorldToViewportPoint(w); return new Vector3(v.x * Screen.width, v.y * Screen.height, v.z); }

    // ---------- distance limits ----------
    const int Tiny = 12, Small = 13; static readonly float[] far = new float[32], shadowFar = new float[32];
    /// Things that cannot be seen from afar get their own layers with a shorter drawing distance; the tiniest cast no shadow. Only scenery: nothing that moves, is picked up or has a collider of its own.
    public static void Optimise(Transform world, Light sun)
    {
        int a = 0, b = 0, c = 0; foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.gameObject.layer != 0 || r.GetComponent<Collider>() || r.GetComponentInParent<Rigidbody>() || r.GetComponentInParent<Girl>() || r.GetComponentInParent<Assembly>() || r.GetComponentInParent<Carryable>()) continue; var s = r.bounds.size; float m = Mathf.Max(s.x, Mathf.Max(s.y, s.z)); if (m <= 0) continue;
            if (m < .22f) { r.shadowCastingMode = ShadowCastingMode.Off; c++; } if (m < .55f) { r.gameObject.layer = Tiny; a++; } else if (m < 2.2f) { r.gameObject.layer = Small; b++; }
        }
        for (int i = 0; i < 32; i++) far[i] = shadowFar[i] = 0; ready = true; Reach(); if (sun) sun.layerShadowCullDistances = shadowFar; foreach (var l in layers) if (l) Limits(l.GetComponent<Camera>()); Lean.Apply(world); ShopSight.Take(world); Debug.Log("[gfx] near-only objects: " + a + " tiny, " + b + " small, " + c + " without shadow");
    }
    static bool ready;
    /// Small things disappear earlier on low settings.
    static void Reach() { GrassField.Reach = Lite ? 16 : Quality == 0 ? 28 : Quality == 1 ? 38 : 46; if (!ready) return; int v = View >= 0 ? View : Lite ? 0 : Quality == 0 ? 1 : 2; far[Tiny] = Lite ? 14 : v == 0 ? 20 : v == 1 ? 26 : 32; far[Small] = Lite ? 48 : v == 0 ? 65 : v == 1 ? 85 : 110; shadowFar[Tiny] = 12; shadowFar[Small] = 38; shadowFar[14] = 9; if (Fast > 0) { GrassField.Reach = Mathf.Min(GrassField.Reach, Fast == 1 ? 30 : 18); far[Tiny] = Mathf.Min(far[Tiny], Fast == 1 ? 24 : 16); far[Small] = Mathf.Min(far[Small], Fast == 1 ? 80 : 52); shadowFar[Small] = Fast == 1 ? 22 : 12; shadowFar[Tiny] = 7; shadowFar[14] = 6; } foreach (var l in layers) if (l) Limits(l.GetComponent<Camera>()); }
    static void Limits(Camera c) { c.layerCullDistances = far; c.layerCullSpherical = true; }

    // ---------- interiors ----------
    static readonly Vector4[] rMin = new Vector4[12], rMax = new Vector4[12], rFade = new Vector4[12]; static int rN;
    public static void ClearRooms() { rN = 0; Shader.SetGlobalFloat("_RoomN", 0); }
    /// Inside this world-space box the sky light is multiplied by 'ambient' (0..1). Make it reach the middle of the walls. zFade0 / zFade1: metres over which daylight reaches in from the -Z / +Z face (big for an open garage door, .12 for a wall).
    public static void AddRoom(Vector3 min, Vector3 max, float ambient, float zFade0 = .12f, float zFade1 = .12f, float xFade = .12f)
    {
        if (rN >= 12) { Debug.LogWarning("too many rooms"); return; } rMin[rN] = new Vector4(min.x, min.y - .5f, min.z, ambient); rMax[rN] = max; rFade[rN] = new Vector4(xFade, .12f, zFade0, zFade1); rN++;
        Shader.SetGlobalVectorArray("_RoomMin", rMin); Shader.SetGlobalVectorArray("_RoomMax", rMax); Shader.SetGlobalVectorArray("_RoomFade", rFade); Shader.SetGlobalFloat("_RoomN", rN);
    }
    static float full = 90, roomT; static bool inRoom;
    /// Inside a building the sun only draws shadows of the near surroundings: about half the shadow work, and sharper ones.
    public static void RoomShadows(Vector3 eye) { if ((roomT -= Time.unscaledDeltaTime) > 0) return; roomT = .25f; bool r = Inside(eye); if (r == inRoom) return; inRoom = r; QualitySettings.shadowDistance = r ? Mathf.Min(full, 48) : full; }
    public static bool Inside(Vector3 p) { for (int i = 0; i < rN; i++) if (p.x > rMin[i].x && p.y > rMin[i].y && p.z > rMin[i].z && p.x < rMax[i].x && p.y < rMax[i].y && p.z < rMax[i].z) return true; return false; }
    /// Warmer evenings, cooler rain.
    public static void Mood(float temperature, float saturation, float exposure) { if (!vol) return; grade.temperature.Override(temperature); grade.saturation.Override(saturation); grade.postExposure.Override(exposure + (Brightness - 1) * 1.5f); }
    static readonly List<ReflectionProbe> probes = new List<ReflectionProbe>(); static int next;
    /// Box-projected reflections for a room, or a whole area. Re-rendered now and then as the day passes (one at a time).
    public static ReflectionProbe Probe(Vector3 centre, Vector3 size, int resolution = 128, bool box = true, int importance = 1)
    {
        var p = new GameObject("Probe").AddComponent<ReflectionProbe>(); p.transform.position = centre; p.size = size; p.boxProjection = box; p.importance = importance; p.mode = ReflectionProbeMode.Realtime; p.refreshMode = ReflectionProbeRefreshMode.ViaScripting; p.resolution = resolution; p.cullingMask = 1 | 1 << 14; p.nearClipPlane = .1f; p.farClipPlane = box ? 60 : 350; p.hdr = true; p.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; p.shadowDistance = box ? 20 : 60; p.blendDistance = box ? .5f : 0; probes.Add(p); return p;
    }
    public static void ClearProbes() { probes.Clear(); }
    public static void RefreshProbes(bool all = false) { probes.RemoveAll(p => !p); if (all) { foreach (var p in probes) p.RenderProbe(); return; } if (Lite && Probed > 0 && Time.unscaledTime - Probed < 60) return; if (probes.Count > 0) { Probed = Time.unscaledTime; probes[next++ % probes.Count].RenderProbe(); } } public static float Probed;

    /// A real mirror picture: small camera rendered on demand. Call Render only while it can be seen.
    public static Camera MirrorCam(string name, int w, int h, float fov, out RenderTexture rt)
    {
        rt = new RenderTexture(w, h, 16, RenderTextureFormat.DefaultHDR) { name = name, useMipMap = false }; var c = new GameObject(name).AddComponent<Camera>(); c.enabled = false; c.targetTexture = rt; c.fieldOfView = fov; c.nearClipPlane = .05f; c.farClipPlane = 220; c.renderingPath = RenderingPath.Forward; c.allowMSAA = false; c.allowHDR = true; c.useOcclusionCulling = false; return c;
    }
}

/// "Manter fluidez": when the PC cannot hold 50 pictures a second the image is rendered a little smaller, and grows back when there is room.
public class Smooth : MonoBehaviour
{
    public static float K = 1; static bool on; public static bool On { get { return on; } set { on = value; if (!on && K < 1) { K = 1; Fit(); } } } float sum, good, top = 1; int n; float hold = 4;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { var g = new GameObject("Smooth"); DontDestroyOnLoad(g); g.AddComponent<Smooth>(); }
    static void Fit() { var p = Game.I ? Game.I.player : null; if (p && p.cam) RenderScale.On(p.cam); }
    void Update()
    {
        if (!on || !Boot.Ready || !Game.I || Game.I.title || Game.I.paused || !Application.isFocused) { sum = 0; n = 0; hold = 2; return; } float dt = Time.unscaledDeltaTime; if ((hold -= dt) > 0 || dt > .25f) return; sum += dt; n++; if (sum < 1.2f) return; float a = sum / n; sum = 0; n = 0;
        if (a > 1 / 50f && K > .56f) { if (good > 0) top = Mathf.Max(.55f, K - .1f); K = Mathf.Max(.55f, K - (a > 1 / 35f ? .2f : .1f)); good = 0; Fit(); hold = .6f; } else if (a < 1 / 57f) { good += 1.2f; if (good > 14 && K < top - .01f) { K = Mathf.Min(top, K + .1f); good = .1f; Fit(); hold = .6f; } if (good > 90) { top = 1; good = 1; } }
    }
}

/// Renders a camera larger (supersampling: the cleanest edges there are) or smaller (speed) than the window and fits the picture to the screen.
public class RenderScale : MonoBehaviour
{
    Camera cam, show; RenderTexture rt; int w, h; float k = 1;
    public static void On(Camera c) { if (!c) return; var r = c.GetComponent<RenderScale>(); if (!r) { if (Mathf.Abs(Gfx.ScaleNow * Smooth.K - 1) < .01f) return; r = c.gameObject.AddComponent<RenderScale>(); r.cam = c; } r.k = Gfx.ScaleNow * Smooth.K; r.Fit(); }
    void Fit()
    {
        bool own = rt && cam.targetTexture == rt; if (cam.targetTexture && !own) return; int nw = Mathf.RoundToInt(Screen.width * k), nh = Mathf.RoundToInt(Screen.height * k); if (Mathf.Abs(k - 1) < .01f) { Free(); return; } if (rt && nw == w && nh == h) return; Free(); w = nw; h = nh;
        rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "RenderScale", filterMode = FilterMode.Bilinear }; cam.targetTexture = rt; show = new GameObject("RenderScaleShow").AddComponent<Camera>(); show.transform.SetParent(transform, false); show.cullingMask = 0; show.clearFlags = CameraClearFlags.Nothing; show.depth = cam.depth + 50; show.allowHDR = show.allowMSAA = false; show.renderingPath = RenderingPath.Forward; show.gameObject.AddComponent<RenderScaleShow>().src = this;
    }
    void Free() { if (rt) { if (cam && cam.targetTexture == rt) cam.targetTexture = null; rt.Release(); Destroy(rt); rt = null; } if (show) Destroy(show.gameObject); show = null; w = h = 0; }
    void Update() { if (rt && (Mathf.RoundToInt(Screen.width * k) != w || Mathf.RoundToInt(Screen.height * k) != h)) Fit(); if (show) show.enabled = cam.enabled; }
    void OnDestroy() { Free(); } public RenderTexture Picture { get { return rt; } }
}
public class RenderScaleShow : MonoBehaviour { public RenderScale src; void OnPostRender() { if (src && src.Picture) Graphics.Blit(src.Picture, (RenderTexture)null); } }
