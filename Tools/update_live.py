"""End-to-end test of the update button against the real release page:  python Tools/update_live.py <work folder> <pack url>
A copy of the game gets one file removed and one damaged, a local list claims to be version 9.9 and forwards the download to GitHub. The game must repair itself, close, swap the files and start again."""
import sys, os, json, shutil, subprocess, threading, http.server, hashlib, time
here = os.path.dirname(os.path.abspath(__file__)); W = os.path.abspath(sys.argv[1]); url = sys.argv[2]; src = os.path.join(here, '..', 'Build'); g = os.path.join(W, 'jogo'); shutil.rmtree(W, ignore_errors=True); shutil.copytree(src, g); base = 'http://127.0.0.1:8932/'
m = json.load(open(os.path.join(g, 'versao.json'), encoding='utf-8')); m['version'] = '9.9'; m['pack'] = base + 'x.pack'; lst = json.dumps(m).encode()
a = os.path.join(g, 'OficinaKawaii_Data', 'resources.assets'); f = open(a, 'r+b'); f.seek(-3_000_000, 2); f.write(b'estragado' * 1000); f.close(); os.remove(os.path.join(g, 'OficinaKawaii_Data', 'resources.resource'))
class H(http.server.BaseHTTPRequestHandler):
    def log_message(self, *x): pass
    def do_GET(self):
        if self.path.endswith('.pack'): self.send_response(302); self.send_header('Location', url); self.end_headers(); return
        self.send_response(200); self.send_header('Content-Length', str(len(lst))); self.end_headers(); self.wfile.write(lst)
s = http.server.ThreadingHTTPServer(('127.0.0.1', 8932), H); threading.Thread(target=s.serve_forever, daemon=True).start(); out = os.path.join(W, 'out'); os.makedirs(out)
exe = os.path.join(g, 'Project B-Car.exe'); p = subprocess.Popen([sys.executable, os.path.join(here, 'hidden.py'), '110', exe, '-selftest', out, 'update', '-updateurl', base, '-screen-fullscreen', '0', '-popupwindow', '-screen-width', '1280', '-screen-height', '720', '-logFile', os.path.join(out, 'player.log')], stdout=subprocess.DEVNULL)
def running(): return subprocess.run(['powershell', '-NoProfile', '-Command', "Get-CimInstance Win32_Process -Filter \"Name='Project B-Car.exe'\" | Where-Object { $_.ExecutablePath -eq '%s' } | ForEach-Object { \"$($_.ProcessId) $($_.CommandLine -like '*selftest*')\" }" % exe], capture_output=True, text=True).stdout.split('\n')
again = None
for i in range(60):
    time.sleep(2); q = [x.split() for x in running() if x.strip()]; n = [x for x in q if x[1] == 'False']
    if n: again = n[0][0]; break
time.sleep(4); print(open(os.path.join(out, 'log_update.txt'), encoding='utf-8').read()); print('started again by itself:', bool(again))
if again: subprocess.run(['taskkill', '/F', '/PID', again], capture_output=True)
time.sleep(1); bad = [f['p'] for f in m['files'] if f['p'] not in ('LEIA-ME.txt',) and (not os.path.exists(os.path.join(g, f['p'])) or hashlib.sha256(open(os.path.join(g, f['p']), 'rb').read()).hexdigest() != f['s'])]; print('files that differ from the release:', bad)
