using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// "Atualizar" in the main menu: asks the public download page for the newest version, downloads only the pieces this copy does not have, puts the new files together in a side folder,
/// then closes the game, swaps the files and starts it again. Saves are not in the game folder and are never touched. Made by Tools/update_pack.py.
public class Updater : MonoBehaviour
{
    public const string Version = "13.0", Page = "https://github.com/LucassTml/project-b-car/", OldPage = "https://github.com/LucassTml/project-car/"; /* the lists keep naming the old address: 12.0 and older only accept that one, and GitHub leads it to the new name */
    /// In the lists the game file is always called "OficinaKawaii"; on the disk it has whatever name this copy has.
    static string exe; static string Exe { get { if (exe != null) return exe; if (File.Exists(Path.Combine(Dir, "OficinaKawaii.exe"))) return exe = "OficinaKawaii"; foreach (var d in Directory.GetDirectories(Dir, "*_Data")) { var n = Path.GetFileName(d); n = n.Substring(0, n.Length - 5); if (File.Exists(Path.Combine(Dir, n + ".exe"))) return exe = n; } return exe = "OficinaKawaii"; } } static string Lo(string p) { return p.StartsWith("OficinaKawaii.exe") || p.StartsWith("OficinaKawaii_Data/") ? Exe + p.Substring(13) : p; }
    [Serializable] public class F { public string p, s, c; public long n; } [Serializable] public class Man { public string version, date, notes, pack; public long size; public List<F> files = new List<F>(); }
    struct Piece { public string h; public int raw, len; public long off; }
    public enum St { Idle, Asking, Same, Newer, Offline, Working, Ready, Failed }
    public static Updater I; public St state; public Man now, next; public float progress; public long todo, done; public string error = "", step = ""; bool cancel; int busy;
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static string Base { get { return Arg("-updateurl") ?? Page; } } static string ListUrl { get { var t = Arg("-updateurl"); return t != null ? t + "versao.json" : Page + "releases/latest/download/versao.json"; } }
    public static string Dir { get { return Arg("-updatedir") ?? Path.GetDirectoryName(Application.dataPath); } } static string Work { get { return Path.Combine(Dir, "atualizacao"); } }
    public static void Init() { if (I) return; var g = new GameObject("Updater"); DontDestroyOnLoad(g); I = g.AddComponent<Updater>(); if (!Settings.Testing || Arg("-updateurl") != null) I.Ask(); }
    public void Ask() { if (state == St.Working || state == St.Asking || state == St.Ready) return; state = St.Asking; error = ""; StartCoroutine(AskIt()); }
    IEnumerator AskIt()
    {
        using (var w = UnityWebRequest.Get(ListUrl)) { w.timeout = 20; yield return w.SendWebRequest(); if (w.result != UnityWebRequest.Result.Success) { state = St.Offline; error = w.responseCode == 404 ? "A página de atualizações ainda não tem nenhuma versão." : "Sem resposta da página de atualizações. Confira a internet."; yield break; } try { next = JsonUtility.FromJson<Man>(w.downloadHandler.text); } catch { next = null; } }
        if (next == null || next.files.Count == 0 || !next.pack.StartsWith(Base) && !(Base == Page && next.pack.StartsWith(OldPage))) { state = St.Offline; error = "A lista de atualização veio estranha. Tente mais tarde."; yield break; }
        try { var f = Path.Combine(Dir, "versao.json"); now = File.Exists(f) ? JsonUtility.FromJson<Man>(File.ReadAllText(f)) : null; } catch { now = null; }
        if (Compare(next.version, Version) <= 0) { state = St.Same; yield break; }
        var have = new HashSet<string>(); if (now != null) foreach (var f in now.files) foreach (var p in Cut(f)) have.Add(p.h); todo = 0; var seen = new HashSet<string>(); foreach (var f in next.files) foreach (var p in Cut(f)) if (!have.Contains(p.h) && seen.Add(p.h)) todo += p.len; state = St.Newer;
    }
    public static int Compare(string a, string b) { var x = a.Split('.'); var y = b.Split('.'); for (int i = 0; i < Mathf.Max(x.Length, y.Length); i++) { int p = 0, q = 0; if (i < x.Length) int.TryParse(x[i], out p); if (i < y.Length) int.TryParse(y[i], out q); if (p != q) return p < q ? -1 : 1; } return 0; }
    static IEnumerable<Piece> Cut(F f) { if (string.IsNullOrEmpty(f.c)) yield break; foreach (var s in f.c.Split(' ')) { var q = s.Split(':'); yield return new Piece { h = q[0], raw = int.Parse(q[1]), off = long.Parse(q[2]), len = int.Parse(q[3]) }; } }
    static bool Safe(string p) { return !string.IsNullOrEmpty(p) && !Path.IsPathRooted(p) && p.IndexOf("..", StringComparison.Ordinal) < 0 && p.IndexOfAny(new[] { ':', '"', '%', '*', '?', '<', '>', '|', '&', '^' }) < 0; }
    static string Hex(byte[] b, int n) { var s = new System.Text.StringBuilder(n); for (int i = 0; i < n / 2; i++) s.Append(b[i].ToString("x2")); return s.ToString(); }
    public static string Size(long b) { return b > 1000000000 ? (b / 1e9).ToString("F1") + " GB" : b > 1000000 ? (b / 1e6).ToString("F0") + " MB" : (b / 1e3).ToString("F0") + " KB"; }
    public void Cancel() { cancel = true; } public void Begin() { if (state != St.Newer && state != St.Failed) return; if (next == null) return; state = St.Working; cancel = false; progress = 0; done = 0; error = ""; StartCoroutine(Run()); }
    void Fail(string t) { state = St.Failed; error = t; step = ""; }

    IEnumerator Run()
    {
        // 1. what do we already have? Every old piece is checked, a damaged file is simply downloaded again
        step = "Conferindo os arquivos que você já tem..."; var src = new Dictionary<string, KeyValuePair<string, long>>(); string parts = Path.Combine(Work, "pedacos"), fresh = Path.Combine(Work, "novo"); string dir = Dir; Lo(Exe); var old = now; var nx = next; var need = new List<Piece>(); long total = 0, room = 0;
        var t1 = Task.Run(() =>
        {
            foreach (var f in nx.files) if (!Safe(f.p)) throw new Exception("caminho inválido na lista"); Directory.CreateDirectory(parts); if (Directory.Exists(fresh)) Directory.Delete(fresh, true); Directory.CreateDirectory(fresh); var want = new HashSet<string>(); foreach (var f in nx.files) { total += f.n; foreach (var p in Cut(f)) want.Add(p.h); }
            long read = 0; if (old != null) using (var sha = SHA256.Create()) foreach (var f in old.files) { if (cancel) return; var path = Path.Combine(dir, Lo(f.p)); if (!Safe(f.p) || !File.Exists(path)) continue; using (var s = File.OpenRead(path)) foreach (var p in Cut(f)) { var b = new byte[p.raw]; long at = s.Position; if (Fill(s, b) < p.raw) break; read += p.raw; progress = .12f * Mathf.Clamp01(read / (total + 1f)); if (want.Contains(p.h) && !src.ContainsKey(p.h) && Hex(sha.ComputeHash(b), 20) == p.h) src[p.h] = new KeyValuePair<string, long>(path, at); } }
            var seen = new HashSet<string>(); foreach (var f in nx.files) foreach (var p in Cut(f)) if (!src.ContainsKey(p.h) && seen.Add(p.h) && !(File.Exists(Path.Combine(parts, p.h)) && new FileInfo(Path.Combine(parts, p.h)).Length == p.raw)) need.Add(p); need.Sort((a, b) => a.off.CompareTo(b.off)); room = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))).AvailableFreeSpace;
        }); while (!t1.IsCompleted) yield return null; if (t1.IsFaulted) { Fail("Não consegui preparar a pasta do jogo (" + Why(t1.Exception) + "). Se ele estiver em Arquivos de Programas, mude a pasta de lugar."); yield break; } if (cancel) { state = St.Newer; yield break; }
        todo = 0; foreach (var p in need) todo += p.len; if (room < total + todo + 200000000) { Fail("Falta espaço no disco: preciso de " + Size(total + todo + 200000000) + " livres por alguns minutos."); yield break; }
        // 2. download the missing pieces, neighbours together, three requests at a time
        step = "Baixando"; var jobs = new Queue<List<Piece>>(); List<Piece> cur = null; long end = -1, len = 0; foreach (var p in need) { if (cur == null || p.off != end || len > 6000000) { cur = new List<Piece>(); jobs.Enqueue(cur); len = 0; } cur.Add(p); len += p.len; end = p.off + p.len; }
        busy = 0; while ((jobs.Count > 0 || busy > 0) && error == "" && !cancel) { while (busy < 3 && jobs.Count > 0 && error == "") { busy++; StartCoroutine(Fetch(jobs.Dequeue(), parts)); } progress = .12f + .70f * (todo > 0 ? (float)((double)done / todo) : 1); yield return null; } while (busy > 0) yield return null; if (cancel) { state = St.Newer; yield break; } if (error != "") { Fail(error); yield break; }
        // 3. put the new files together
        step = "Montando a versão nova..."; long wrote = 0; var gone = new List<string>();
        var t2 = Task.Run(() =>
        {
            using (var sha = SHA256.Create()) foreach (var f in nx.files)
                {
                    if (cancel) return; var o = old != null ? old.files.Find(x => x.p == f.p) : null; var here = Path.Combine(dir, Lo(f.p)); if (o != null && o.s == f.s && File.Exists(here) && new FileInfo(here).Length == f.n && Cut(f).All(p => src.ContainsKey(p.h))) { wrote += f.n; continue; }
                    var to = Path.Combine(fresh, Lo(f.p)); Directory.CreateDirectory(Path.GetDirectoryName(to)); using (var h = SHA256.Create()) { using (var w = File.Create(to)) foreach (var p in Cut(f)) { byte[] b; KeyValuePair<string, long> q; if (src.TryGetValue(p.h, out q)) { b = new byte[p.raw]; using (var s = new FileStream(q.Key, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16)) { s.Position = q.Value; if (Fill(s, b) < p.raw) throw new Exception("arquivo mudou"); } } else b = File.ReadAllBytes(Path.Combine(parts, p.h)); w.Write(b, 0, b.Length); h.TransformBlock(b, 0, b.Length, null, 0); wrote += b.Length; progress = .82f + .17f * Mathf.Clamp01(wrote / (total + 1f)); } h.TransformFinalBlock(new byte[0], 0, 0); if (Hex(h.Hash, 64) != f.s) throw new Exception("conferência falhou em " + f.p); }
                }
            if (old != null) foreach (var f in old.files) if (Safe(f.p) && !nx.files.Exists(x => x.p == f.p)) gone.Add(Lo(f.p)); File.WriteAllText(Path.Combine(fresh, "versao.json"), JsonUtility.ToJson(nx)); Script(gone);
        }); while (!t2.IsCompleted) yield return null; if (t2.IsFaulted) { Fail("Não consegui montar a versão nova (" + Why(t2.Exception) + "). Nada foi mudado no seu jogo."); yield break; } if (cancel) { state = St.Newer; yield break; }
        progress = 1; step = ""; state = St.Ready;
    }
    static string Why(Exception e) { while (e.InnerException != null) e = e.InnerException; Debug.LogWarning("[update] " + e); return e.Message; }
    static int Fill(Stream s, byte[] b) { int n = 0; while (n < b.Length) { int k = s.Read(b, n, b.Length - n); if (k <= 0) break; n += k; } return n; }
    IEnumerator Fetch(List<Piece> l, string parts)
    {
        long a = l[0].off, b = l[l.Count - 1].off + l[l.Count - 1].len - 1, before = 0; for (int tr = 0; tr < 4; tr++)
        {
            using (var w = UnityWebRequest.Get(next.pack))
            {
                w.SetRequestHeader("Range", "bytes=" + a + "-" + b); var op = w.SendWebRequest(); float idle = 0; ulong last = 0; while (!op.isDone) { if (cancel) { w.Abort(); busy--; yield break; } if (w.downloadedBytes != last) { idle = 0; done += (long)(w.downloadedBytes - last); before += (long)(w.downloadedBytes - last); last = w.downloadedBytes; } else if ((idle += Time.unscaledDeltaTime) > 40) { w.Abort(); break; } yield return null; }
                if (w.result == UnityWebRequest.Result.Success && w.responseCode == 206 && w.downloadHandler.data != null && w.downloadHandler.data.Length == b - a + 1)
                {
                    var d = w.downloadHandler.data; done += d.Length - before; var t = Task.Run(() => { using (var sha = SHA256.Create()) foreach (var p in l) { var raw = new byte[p.raw]; int o = (int)(p.off - a); if (p.len == p.raw) Buffer.BlockCopy(d, o, raw, 0, p.raw); else using (var z = new DeflateStream(new MemoryStream(d, o, p.len), CompressionMode.Decompress)) Fill(z, raw); if (Hex(sha.ComputeHash(raw), 20) != p.h) throw new Exception("pedaço estragado"); var f = Path.Combine(parts, p.h); File.WriteAllBytes(f + ".t", raw); if (File.Exists(f)) File.Delete(f); File.Move(f + ".t", f); } });
                    while (!t.IsCompleted) yield return null; if (!t.IsFaulted) { busy--; yield break; } Why(t.Exception); before = d.Length;
                }
                done -= before; before = 0;
            }
            for (float q = 0; q < 1.5f * (tr + 1) && !cancel; q += Time.unscaledDeltaTime) yield return null;
        }
        if (error == "") error = "O download parou no meio. O que já baixou fica guardado: tente de novo."; busy--;
    }
    /// Waits until the game is closed, moves the new files over the old ones and starts the game again. Only names from our own list are deleted. The new files stay complete in their folder until every one was moved.
    static void Script(List<string> gone)
    {
        int pid = System.Diagnostics.Process.GetCurrentProcess().Id; string sys = "%SystemRoot%\\System32\\"; var s = new System.Text.StringBuilder(); s.Append("@echo off\r\ncd /d \"%~dp0..\"\r\nset n=0\r\n:espera\r\n" + sys + "tasklist.exe /FI \"PID eq " + pid + "\" /NH | " + sys + "find.exe \"" + pid + "\" >nul && (" + sys + "ping.exe -n 2 127.0.0.1 >nul & goto espera)\r\n");
        s.Append(":troca\r\n" + sys + "robocopy.exe \"atualizacao\\novo\" \".\" /E /IS /IT /R:8 /W:1 /NFL /NDL /NJH /NJS >\"atualizacao\\troca.log\"\r\nif errorlevel 8 (set /a n+=1 & if %n% LSS 5 (" + sys + "ping.exe -n 3 127.0.0.1 >nul & goto troca) else goto fim)\r\n"); foreach (var g in gone) s.Append("del /q \"" + g.Replace('/', '\\') + "\" 2>nul\r\n");
        s.Append("rmdir /s /q \"atualizacao\\novo\"\r\nrmdir /s /q \"atualizacao\\pedacos\"\r\n:fim\r\n" + (Arg("-updatedir") == null ? "start \"\" \"" + Exe + ".exe\"\r\n" : "") + "exit\r\n"); File.WriteAllText(Path.Combine(Work, "trocar.cmd"), s.ToString(), new System.Text.UTF8Encoding(false));
    }
    /// Closes the game and lets the script do the rest.
    public void Swap()
    {
        if (state != St.Ready) return; try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"), Arguments = "/c \"\"" + Path.Combine(Work, "trocar.cmd") + "\"\"", WorkingDirectory = Dir, UseShellExecute = false, CreateNoWindow = true }); Application.Quit(); } catch (Exception e) { Fail("Não consegui começar a troca (" + e.Message + ")."); }
    }

    // ---------- screen ----------
    public static bool News { get { return I && (I.state == St.Newer || I.state == St.Ready); } }
    static Vector2 sc;
    public void Draw(Rect r)
    {
        UI.T(new Rect(r.x + 50, r.y + 116, 900, 40), "Sua versão: <b>" + Version + "</b>" + (next != null && state != St.Offline ? "      Mais nova: <b>" + next.version + "</b>  <color=#aaa593>" + next.date + "</color>" : ""), UI.Label, 26); var c = new Rect(r.x + 50, r.y + 176, r.width - 100, 300); UI.Slot(c); string t = "";
        switch (state) { case St.Asking: t = "Perguntando se tem novidade..."; break; case St.Same: t = "Você já está com a versão mais nova. Pode ir sujar as mãos."; break; case St.Offline: case St.Failed: t = "<color=#ffc27a>" + error + "</color>"; break; case St.Idle: t = "Aperte o botão para procurar uma versão nova."; break; default: if (next != null) t = "<b>Novidades da versão " + next.version + "</b>\n\n" + next.notes; break; }
        float h = UI.Height(t, UI.Label, c.width - 70); sc = GUI.BeginScrollView(new Rect(c.x + 20, c.y + 16, c.width - 30, c.height - 32), sc, new Rect(0, 0, c.width - 60, h)); UI.L(new Rect(0, 0, c.width - 70, h), t, UI.Label); GUI.EndScrollView(); float y = c.yMax + 22;
        if (state == St.Working) { UI.T(new Rect(c.x, y, c.width, 34), step + (step == "Baixando" ? "  " + Size(Math.Min(done, todo)) + " de " + Size(todo) : ""), UI.Label, 22); UI.Bar(new Rect(c.x, y + 42, c.width - 230, 20), progress, UI.Pink); UI.T(new Rect(c.xMax - 220, y + 32, 90, 40), Mathf.RoundToInt(progress * 100) + "%", UI.Bold, 22, TextAnchor.MiddleLeft); if (UI.Button(new Rect(c.xMax - 130, y + 28, 130, 48), "Parar", false, !cancel, "close", 19)) Cancel(); }
        else if (state == St.Newer || state == St.Failed && next != null) { if (UI.Button(new Rect(c.x, y + 8, 420, 66), state == St.Failed ? "Tentar de novo" : "Baixar  (" + Size(todo) + ")", true, true, "save", 25)) Begin(); UI.T(new Rect(c.x + 446, y + 8, c.width - 450, 66), "Só o que mudou é baixado. Seus jogos salvos não são tocados.", UI.Small, 20, TextAnchor.MiddleLeft); }
        else if (state == St.Ready) { if (UI.Button(new Rect(c.x, y + 8, 420, 66), "Fechar e atualizar", true, true, "restart_alt", 25)) Swap(); UI.T(new Rect(c.x + 446, y + 8, c.width - 450, 66), "Tudo pronto. O jogo fecha, troca os arquivos e abre sozinho.", UI.Small, 20, TextAnchor.MiddleLeft); }
        else if (UI.Button(new Rect(c.x, y + 8, 420, 66), "Procurar atualização", true, state != St.Asking, "sync", 25)) Ask();
    }
}
