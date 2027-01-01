using System.IO;
using UnityEngine;

/// Photo mode [P]: walk the camera freely, pose Hana, blur the background, add a frame, save a picture.
public class Photo : IPanel, IEscape
{
    Vector3 pos; float yaw, pitch, fov = 45, blur, bright = 0; bool ui = true, third0; int pose, face, frame; float t0; string saved; float savedT; readonly Player p;
    static readonly string[] Faces = { "Fun", "Joy", "Sorrow", "Angry" }, FaceN = { "Sorriso", "Alegria", "Tristinha", "Brava" }, Frames = { "Nenhuma", "Polaroid", "Corações", "Cinema" }; static Pose[] poses;
    public Photo() { p = Game.I.player; pos = p.cam.transform.position; yaw = p.cam.transform.eulerAngles.y; pitch = Mathf.DeltaAngle(0, p.cam.transform.eulerAngles.x); third0 = p.third; p.third = true; p.ForceView(); if (!p.Driving) pos -= Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.9f; Hud.Hide = true; t0 = Time.unscaledTime; poses = (Pose[])System.Enum.GetValues(typeof(Pose)); }
    public void OnClose() { p.third = third0; p.photo = null; p.ForceView(); Hud.Hide = false; Gfx.Focus(0); p.cam.fieldOfView = Settings.Fov; }
    public bool OnEscape() { return false; }
    /// Player calls this at the end of its LateUpdate instead of moving the camera.
    public void Tick()
    {
        if (Follow) { p.cam.transform.position = Follow.TransformPoint(followAt); p.cam.transform.rotation = Quaternion.LookRotation(Follow.TransformPoint(followTo) - p.cam.transform.position); p.cam.fieldOfView = followFov; return; }
        float dt = Time.unscaledDeltaTime; if (Input.GetMouseButton(1)) { yaw += In.GetAxisRaw("Mouse X") * 2 * Settings.Sens; pitch = Mathf.Clamp(pitch - In.GetAxisRaw("Mouse Y") * 2 * Settings.Sens, -85, 85); } var q = Quaternion.Euler(pitch, yaw, 0); var v = q * new Vector3(In.GetAxisRaw("Horizontal"), 0, In.GetAxisRaw("Vertical")) + Vector3.up * ((In.GetKey(KeyCode.E) ? 1 : 0) - (In.GetKey(KeyCode.Q) ? 1 : 0)); float sp = In.GetKey(KeyCode.LeftShift) ? 5 : 1.6f; var c0 = p.transform.position + Vector3.up; if (p.Driving) c0 = p.car.transform.position + Vector3.up; pos = c0 + Vector3.ClampMagnitude(pos + v * sp * dt - c0, 14); if (pos.y < p.transform.position.y + .12f) pos.y = p.transform.position.y + .12f;
        fov = Mathf.Clamp(fov - Input.mouseScrollDelta.y * 2.5f, 12, 90); p.cam.transform.position = pos; p.cam.transform.rotation = q; p.cam.fieldOfView = fov; if (blur > .02f) Gfx.Focus(Vector3.Distance(pos, c0 + Vector3.up * .3f), Mathf.Lerp(9, 1.2f, blur)); else Gfx.Focus(0); if (p.body && !p.Driving) { p.body.pose = poses[pose]; p.body.Emote(Faces[face], .3f); } if (Input.GetKeyDown(KeyCode.H)) ui = !ui; if (Input.GetKeyDown(KeyCode.Space)) Shoot();
    }
    void Shoot() { Game.I.StartCoroutine(Take()); }
    System.Collections.IEnumerator Take() { bool u = ui; ui = false; hideAll = true; yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); hideAll = false; ui = u; var d = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures), "Oficina do Vovô"); try { Directory.CreateDirectory(d); var f = Path.Combine(d, "foto_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"); File.WriteAllBytes(f, t.EncodeToPNG()); saved = "Salva em Imagens > Project B-Car"; } catch (System.Exception e) { Debug.LogWarning(e.Message); saved = "Não consegui salvar a foto."; } savedT = Time.unscaledTime; Object.Destroy(t); Sfx.Play("shutter"); StoryBus.Fire("photo"); }
    bool hideAll; static Transform Follow; static Vector3 followAt, followTo; static float followFov;
    /// Pictures of something that moves (tests).
    public static void Peek(Transform t, Vector3 at, Vector3 to, float fov) { var p = Game.I.player; Follow = t; followAt = at; followTo = to; followFov = fov; if (p.photo == null) { p.photo = new Photo { ui = false, hideAll = true }; Game.I.Open(p.photo); } if (p.body) p.body.SetHidden(true); p.Teleport(t.TransformPoint(new Vector3(-9, 0, 0)), 0); }
    public void Draw()
    {
        if (frame == 1) { var c = UI.Cream; UI.Rect(new Rect(-700, 0, 3320, 46), c); UI.Rect(new Rect(-700, 900, 3320, 180), c); UI.Rect(new Rect(-700, 0, 746, 1080), c); UI.Rect(new Rect(1874, 0, 746, 1080), c); UI.T(new Rect(90, 924, 1500, 110), "Oficina do Vovô, dia " + Game.I.day, UI.Hand, 62, TextAnchor.MiddleLeft, UI.Plum); UI.Img(new Rect(1700, 934, 90, 90), "heart", UI.Pink); }
        if (frame == 2) for (int i = 0; i < 26; i++) { float a = i * 47.3f, hx = i % 2 == 0 ? (a * 3.1f) % 260 : 1660 + (a * 2.3f) % 220, hy = (i * 83) % 1040, s = 40 + (i * 29) % 60; UI.Img(new Rect(hx, hy, s, s), i % 3 == 0 ? "star" : "heart", i % 3 == 0 ? UI.Yellow : UI.Pink); }
        if (frame == 3) { UI.Rect(new Rect(-700, 0, 3320, 120), Color.black); UI.Rect(new Rect(-700, 960, 3320, 120), Color.black); }
        if (hideAll) return; if (saved != null && Time.unscaledTime - savedT < 3) { float k = Time.unscaledTime - savedT; if (k < .25f) UI.Rect(new Rect(-700, 0, 3320, 1080), new Color(1, 1, 1, 1 - k * 4)); UI.Panel(new Rect(660, 40, 600, 66)); UI.T(new Rect(660, 40, 600, 64), saved, UI.Bold, 22, TextAnchor.MiddleCenter, UI.Green); } if (!ui) return;
        var r = new Rect(1540, 200, 350, 640); UI.Panel(r); UI.T(new Rect(r.x + 26, r.y + 18, 300, 44), "Modo foto", UI.H2, 30); float y = r.y + 78; System.Action<string, string, System.Action<int>> P = (n, val, f) => { UI.T(new Rect(r.x + 26, y, 300, 26), n, UI.Small, 17, null, UI.Pink); y += 26; if (UI.Button(new Rect(r.x + 24, y, 46, 42), "", false, true, "chevron_left")) f(-1); UI.T(new Rect(r.x + 74, y, 202, 42), val, UI.Bold, 20, TextAnchor.MiddleCenter); if (UI.Button(new Rect(r.xMax - 70, y, 46, 42), "", false, true, "chevron_right")) f(1); y += 54; };
        P("Pose", (pose + 1) + " / " + poses.Length, d => pose = (pose + d + poses.Length) % poses.Length); P("Expressão", FaceN[face], d => face = (face + d + 4) % 4); P("Moldura", Frames[frame], d => frame = (frame + d + 4) % 4); UI.T(new Rect(r.x + 26, y, 300, 26), "Fundo desfocado", UI.Small, 17, null, UI.Pink); blur = UI.Slider(new Rect(r.x + 36, y + 28, 270, 30), blur, 0, 1); y += 72; UI.T(new Rect(r.x + 26, y, 300, 26), "Hora do dia", UI.Small, 17, null, UI.Pink); UI.T(new Rect(r.x + 200, y, 124, 26), ((int)Game.I.hour).ToString("00") + "h", UI.Small, 17, TextAnchor.UpperRight); y += 40; if (UI.Button(new Rect(r.x + 24, y, 302, 58), "Tirar foto", true, true, "photo_camera")) Shoot(); if (UI.Button(new Rect(r.x + 24, y + 68, 302, 48), "Fechar", false, true, "close", 19)) { Game.I.Close(); return; }
        if (Settings.Hints) UI.Prompt(800, 1010, "[W A S D] mover   [E] sobe   [Q] desce   [RMB] olhar   roda: zoom   [Espaço] foto   [H] esconder");
    }
}
