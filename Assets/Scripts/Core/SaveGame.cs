using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// JSON saves in profiles and slots: player, money, owned cars, engine on the stand, customer job, loose items.
public static class SaveGame
{
    [Serializable] class SSlot { public string id, part; public float cond, tq; public bool strip; }
    [Serializable] class SMotor { public string spec; public List<SSlot> slots = new List<SSlot>(); public float oil, dirt, cool, ign, mix, belt, temp; public string oilType; public int cam; public int[] wires; public bool seized, plug; }
    [Serializable] class SCar { public string def, swap, fuelType, livery, mirrors, style; public bool job; public Vector3 pos; public float yaw, fuel, charge, brake, odo, burnt, dirt, rust; public List<string> mods; public Color col; public List<SSlot> slots = new List<SSlot>(); public bool hasMotor, hood; public SMotor motor; }
    [Serializable] class SItem { public string kind, id; public Vector3 pos; public Vector3 rot; public float cond, lit, cap; public List<string> list; public int inCar; /* 1.. = rides in that car of the list */ }
    [Serializable] class SOrder { public List<string> ids; public float left; }
    [Serializable] class Data { public int ver = 1; public float money, hour, hunger, fatigue, rep, yaw; public int day, jobs; public Vector3 pos; public List<string> collected, ledger; public List<SCar> cars = new List<SCar>(); public bool stand; public SMotor motor; public List<SItem> items = new List<SItem>(); public List<Job> offers; public bool hasJob; public Job job; public List<SOrder> orders = new List<SOrder>(); public List<SMod> mods = new List<SMod>(); }
    // ---- other systems save through here: Register("story", () => json, json => restore). load gets null on a new game (reset to defaults).
    [Serializable] class SMod { public string key, json; } static readonly Dictionary<string, KeyValuePair<Func<string>, Action<string>>> mods = new Dictionary<string, KeyValuePair<Func<string>, Action<string>>>();
    public static void Register(string key, Func<string> save, Action<string> load) { mods[key] = new KeyValuePair<Func<string>, Action<string>>(save, load); }
    static void LoadMods(List<SMod> l) { foreach (var k in mods.Keys.ToList()) { SMod m = null; if (l != null) m = l.Find(x => x.key == k); try { mods[k].Value(m == null ? null : m.json); } catch (Exception e) { Debug.LogException(e); } } }
    public static void ClearMods() { mods.Clear(); Title = null; } public static void ResetMods() { LoadMods(null); }
    public static string TestName; public static string Raw() { return File.ReadAllText(PathName); } public static bool Exists { get { return File.Exists(PathName); } }
    // ---- profiles: <data>/perfis/<n>/perfil.json, slot_<k>.json, slot_<k>.jpg. Slot 0 = automatic save, 1..MaxSlot = yours.
    [Serializable] public class Profile { public string name = "", avatar = "hana"; public float played; public int last = -1; public string created = ""; }
    [Serializable] public class SlotInfo { public string when, title; public float money, played; public int day, jobs; }
    public const int Profiles = 6, MaxSlot = 9; public static int Cur = -1, Slot; public static Profile P;
    public static string TestRoot; static string Root { get { return TestRoot ?? Path.Combine(Application.persistentDataPath, "perfis"); } } static string Dir(int p) { return Path.Combine(Root, p.ToString()); } static string SlotPath(int p, int k) { return Path.Combine(Dir(p), "slot_" + k + ".json"); }
    static string PathName { get { return TestName != null ? Path.Combine(Application.persistentDataPath, TestName) : SlotPath(Mathf.Max(0, Cur), Slot); } }
    public static Profile GetProfile(int p) { try { var f = Path.Combine(Dir(p), "perfil.json"); return File.Exists(f) ? JsonUtility.FromJson<Profile>(File.ReadAllText(f)) : null; } catch (Exception e) { Debug.LogWarning(e.Message); return null; } }
    public static void SaveProfile() { if (TestName != null || Cur < 0 || P == null) return; Directory.CreateDirectory(Dir(Cur)); File.WriteAllText(Path.Combine(Dir(Cur), "perfil.json"), JsonUtility.ToJson(P)); }
    public static void Use(int p) { Cur = p; P = GetProfile(p); PlayerPrefs.SetInt("perfil", p); }
    public static void Create(int p, string name, string avatar) { Cur = p; Slot = 0; P = new Profile { name = name, avatar = avatar, created = DateTime.Now.ToString("dd/MM/yyyy") }; SaveProfile(); PlayerPrefs.SetInt("perfil", p); }
    /// Moves the profile folder aside instead of erasing it, so a wrong click can be undone by hand.
    public static void DeleteProfile(int p) { if (!Directory.Exists(Dir(p))) return; var bin = Path.Combine(Application.persistentDataPath, "lixeira"); Directory.CreateDirectory(bin); Directory.Move(Dir(p), Path.Combine(bin, "perfil" + p + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"))); if (Cur == p) { Cur = -1; P = null; } }
    /// A file that belongs to the profile and not to one save (achievements). null while testing or without a profile.
    public static string ProfileFile(string name) { return TestName != null || Cur < 0 || !Directory.Exists(Dir(Cur)) ? null : Path.Combine(Dir(Cur), name); }
    /// The run is over: the save that was being played and every save of this profile that holds the same loan go to the bin folder. Saves from before the loan stay.
    public static int LoseRun(string mark)
    {
        int n = 0; if (TestName != null) { if (File.Exists(PathName)) { File.Delete(PathName); n++; } return n; } if (Cur < 0) return 0; var bin = Path.Combine(Application.persistentDataPath, "lixeira", "cobranca_p" + Cur + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")); for (int k = 0; k <= MaxSlot; k++) { var f = SlotPath(Cur, k); if (!File.Exists(f)) continue; bool hit = k == Slot; try { hit |= File.ReadAllText(f).Contains(mark); } catch (Exception e) { Debug.LogWarning(e.Message); } if (!hit) continue; Directory.CreateDirectory(bin); foreach (var q in new[] { f, f + ".info", Path.ChangeExtension(f, ".jpg") }) if (File.Exists(q)) File.Move(q, Path.Combine(bin, Path.GetFileName(q))); n++; }
        if (P != null) { P.last = -1; for (int k = 0; k <= MaxSlot; k++) if (File.Exists(SlotPath(Cur, k))) { P.last = k; break; } SaveProfile(); } return n;
    }
    public static SlotInfo Info(int p, int k) { try { var f = SlotPath(p, k) + ".info"; return File.Exists(f) && File.Exists(SlotPath(p, k)) ? JsonUtility.FromJson<SlotInfo>(File.ReadAllText(f)) : null; } catch { return null; } }
    public static Texture2D Shot(int p, int k) { var f = Path.ChangeExtension(SlotPath(p, k), ".jpg"); if (!File.Exists(f)) return null; var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(f)); return t; }
    public static void DeleteSlot(int p, int k) { foreach (var f in new[] { SlotPath(p, k), SlotPath(p, k) + ".info", Path.ChangeExtension(SlotPath(p, k), ".jpg") }) if (File.Exists(f)) File.Delete(f); }
    /// What the story wants written on the save card (chapter name).
    public static Func<string> Title;
    static void Extras()
    {
        if (TestName != null || Cur < 0) return; var g = Game.I; P.last = Slot; SaveProfile(); File.WriteAllText(PathName + ".info", JsonUtility.ToJson(new SlotInfo { when = DateTime.Now.ToString("dd/MM/yyyy  HH:mm"), title = Title != null ? Title() : "Oficina Kawaii", money = g.money, day = g.day, jobs = g.jobsDone, played = P.played }));
        var c = g.player.cam; if (!c) return; var rt = RenderTexture.GetTemporary(480, 270, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var o = c.targetTexture; c.targetTexture = rt; c.Render(); c.targetTexture = o; var a = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(480, 270, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 480, 270), 0, 0); t.Apply(); RenderTexture.active = a; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(Path.ChangeExtension(PathName, ".jpg"), t.EncodeToJPG(82)); UnityEngine.Object.Destroy(t);
    }
    /// Save into a chosen slot (0 = automatic).
    public static bool SaveTo(int k) { int o = Slot; Slot = k; bool ok = Save(); if (!ok) Slot = o; return ok; }
    static List<SSlot> Slots(Assembly a) { return a.slots.Where(s => s.part).Select(s => new SSlot { id = s.def.id, part = s.part.def.id, cond = s.part.cond, tq = s.torque, strip = s.stripped }).ToList(); }
    static SMotor M(Motor m) { return new SMotor { spec = m.spec.id, slots = Slots(m), oil = m.oil, dirt = m.oilDirt, cool = m.coolant, ign = m.ign, mix = m.mix, belt = m.beltTen, temp = m.temp, oilType = m.oilType, cam = m.camTeeth, wires = m.wires, seized = m.seized, plug = m.plugOut }; }
    public static bool Save()
    {
        if (Loans.Dying) return false;
        try
        {
            if (TestName == null) Directory.CreateDirectory(Path.GetDirectoryName(PathName)); var g = Game.I; var d = new Data { money = g.money, hour = g.hour, hunger = g.hunger, fatigue = g.fatigue, rep = g.rep, day = g.day, jobs = g.jobsDone, pos = g.player.Driving ? g.player.car.transform.position + g.player.car.transform.right * -1.6f + Vector3.up * .2f : g.player.transform.position, yaw = g.player.Yaw, collected = g.collected.ToList(), ledger = g.ledger, offers = Jobs.I.offers };
            var kept = new List<Car>(); foreach (var c in Car.All) if (c && (c.owned || c == Jobs.I.car)) { d.cars.Add(One(c)); kept.Add(c); }
            d.stand = Workshop.OnStand; if (d.stand) d.motor = M(Workshop.OnStand); if (Jobs.I.cur != null) { d.hasJob = true; d.job = Jobs.I.cur; }
            foreach (var i in UnityEngine.Object.FindObjectsByType<Carryable>(FindObjectsSortMode.None)) { if (i is CargoItem) continue; var pi = i as PartItem; if (pi && pi.slot != null) continue; var s = Item(i); if (i.held) s.pos = g.player.transform.position + Vector3.up * .5f; if (i.stowed) s.inCar = kept.IndexOf(i.GetComponentInParent<Car>()) + 1; d.items.Add(s); }
            foreach (var m in mods) d.mods.Add(new SMod { key = m.Key, json = m.Value.Key() }); foreach (var o in Deliveries.I.orders) d.orders.Add(new SOrder { ids = o.ids, left = o.left }); File.WriteAllText(PathName + ".tmp", JsonUtility.ToJson(d)); File.Copy(PathName + ".tmp", PathName, true); File.Delete(PathName + ".tmp"); Extras(); return true;
        }
        catch (Exception e) { Debug.LogException(e); Game.I.Say("Não consegui salvar o jogo!", UI.Red); return false; }
    }
    static SItem Item(Carryable i) { var pi = i as PartItem; var s = new SItem { pos = i.transform.position, rot = i.transform.eulerAngles }; if (pi) { s.kind = "part"; s.id = pi.def.id; s.cond = pi.cond; } else if (i is FluidItem) { var f = (FluidItem)i; s.kind = "fluid"; s.id = f.type; s.lit = f.litres; s.cap = f.cap; } else if (i is ModItem) { s.kind = "mod"; s.id = ((ModItem)i).mod; } else if (i is BoxItem) { s.kind = "box"; s.list = ((BoxItem)i).parts; } else s.kind = "ext"; return s; }
    static Carryable Item(SItem i) { Carryable c = null; if (i.kind == "part") { if (PartDB.Parts.ContainsKey(i.id)) c = PartItem.Make(PartDB.Parts[i.id], i.cond, i.pos); } else if (i.kind == "fluid") c = FluidItem.Make(i.id, i.lit, i.cap, i.pos); else if (i.kind == "mod") c = ModItem.Make(i.id, i.pos); else if (i.kind == "box") c = BoxItem.Make(i.list, i.pos); else c = ToolItem.Extinguisher(i.pos); if (c) c.transform.eulerAngles = i.rot; return c; }
    /// One loose thing as text and back.
    public static string ItemText(Carryable i) { return JsonUtility.ToJson(Item(i)); } public static Carryable ItemFrom(string js, Vector3 at) { var s = JsonUtility.FromJson<SItem>(js); s.pos = at; return Item(s); }
    static SCar One(Car c) { var p = c.transform.position; if (c.lifted) p.y = 0; return new SCar { def = c.def.id, swap = c.Swapped ? c.def.engine : "", fuelType = c.fuelType, livery = c.livery, mirrors = c.MirrorText, style = c.StyleText, job = c == Jobs.I.car, pos = p, yaw = c.transform.eulerAngles.y, fuel = c.fuel, charge = c.charge, brake = c.brakeFluid, odo = c.odo, burnt = c.burnt, dirt = c.dirt, rust = c.rust, mods = c.mods.ToList(), col = c.Paint, slots = Slots(c), hasMotor = c.motor, hood = c.hoodOpen, motor = c.motor ? M(c.motor) : null }; }
    static Car Make(SCar s) { var c = Car.Create(Swap.Def(PartDB.Car(s.def), s.swap), s.pos, s.yaw, s.col); c.owned = !s.job; c.fuel = s.fuel; c.fuelType = s.fuelType; c.charge = s.charge; c.brakeFluid = s.brake; c.odo = s.odo; c.burnt = s.burnt; c.dirt = s.dirt; c.rust = s.rust; c.MirrorText = s.mirrors; c.StyleText = s.style; if (s.mods != null) foreach (var md in s.mods) c.mods.Add(md); c.hoodOpen = s.hood; Put(c, s.slots); if (s.hasMotor) c.MountMotor(MakeMotor(s.motor, c.bay)); if (!string.IsNullOrEmpty(s.livery)) c.SetLivery(s.livery); return c; }
    /// A whole car as text and back (a customer who comes again another day).
    public static string CarText(Car c) { return JsonUtility.ToJson(One(c)); } public static Car CarFrom(string js) { return Make(JsonUtility.FromJson<SCar>(js)); }
    static void Put(Assembly a, List<SSlot> l) { foreach (var s in l) { var q = a[s.id]; if (q == null || q.part || !PartDB.Parts.ContainsKey(s.part)) continue; a.Fill(q, PartDB.Parts[s.part], s.cond, s.tq); q.stripped = s.strip; } }
    static Motor MakeMotor(SMotor s, Transform p) { var m = Motor.Create(PartDB.Engines[s.spec], p, Vector3.zero); Put(m, s.slots); m.oil = s.oil; m.oilDirt = s.dirt; m.coolant = s.cool; m.ign = s.ign; m.mix = s.mix; m.beltTen = s.belt; m.temp = s.temp; m.oilType = s.oilType ?? ""; m.camTeeth = s.cam; if (s.wires != null && s.wires.Length == m.wires.Length) m.wires = s.wires; m.seized = s.seized; m.plugOut = s.plug; return m; }
    /// One engine, or the parts of one assembly, as text (engine pallets, borrowed cars).
    public static string MotorText(Motor m) { return JsonUtility.ToJson(M(m)); } public static Motor MotorFrom(string js, Transform p) { return MakeMotor(JsonUtility.FromJson<SMotor>(js), p); }
    [Serializable] class SParts { public List<SSlot> l; } public static string PartsText(Assembly a) { return JsonUtility.ToJson(new SParts { l = Slots(a) }); } public static void PartsFrom(Assembly a, string js) { Put(a, JsonUtility.FromJson<SParts>(js).l); }
    public static bool Load()
    {
        try
        {
            var d = JsonUtility.FromJson<Data>(File.ReadAllText(PathName)); var g = Game.I; g.money = d.money; g.hour = d.hour; g.hunger = d.hunger; g.fatigue = d.fatigue; Game.Raw = true; g.rep = d.rep; Game.Raw = false; g.day = d.day; g.jobsDone = d.jobs; g.collected = new HashSet<string>(d.collected); g.ledger.AddRange(d.ledger); Jobs.I.offers.AddRange(d.offers);
            var made = new List<Car>(); foreach (var s in d.cars) { var c = Make(s); made.Add(c); if (s.job) { Jobs.I.car = c; c.job = d.job; } }
            if (d.hasJob) { Jobs.I.cur = d.job; if (d.job.state != JobState.Coming) Jobs.I.SpawnNpc(); } if (d.stand) Workshop.PutOnStand(MakeMotor(d.motor, Workshop.Stand)); foreach (var o in d.orders) Deliveries.I.orders.Add(new Deliveries.Order { ids = o.ids, left = o.left });
            foreach (var i in d.items) { var c = Item(i); if (c && i.inCar > 0 && i.inCar <= made.Count) Stow.Put(c, made[i.inCar - 1], true, true); }
            g.player.Teleport(d.pos + Vector3.up * .05f, d.yaw); LoadMods(d.mods); return true;
        }
        catch (Exception e) { Debug.LogException(e); return false; }
    }
}
