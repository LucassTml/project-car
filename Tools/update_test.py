"""Tests the update button without the internet:  python Tools/update_test.py <work folder>
Makes a small old and new "game", serves the new one from this PC (with one broken answer and one cut-off), lets the real game update the old folder and compares the result byte by byte."""
import sys, os, shutil, subprocess, threading, http.server, random, hashlib, time
here = os.path.dirname(os.path.abspath(__file__)); W = os.path.abspath(sys.argv[1]); shutil.rmtree(W, ignore_errors=True); rnd = random.Random(5); old, new, web = [os.path.join(W, x) for x in ('jogo com espaço', 'novo', 'web')]
def put(d, p, b): f = os.path.join(d, p); os.makedirs(os.path.dirname(f), exist_ok=True); open(f, 'wb').write(b)
A = rnd.randbytes(30_000_000); B = bytes(5_000_000) + rnd.randbytes(1_000_000); C = b'letra ' * 400_000
for d in (old, new): put(d, 'Dados/igual.bin', B)
put(old, 'Dados/grande.assets', A); put(new, 'Dados/grande.assets', A[:9_000_000] + rnd.randbytes(700_000) + A[9_000_000:21_000_000] + A[21_300_000:]); put(old, 'velho.txt', b'sai'); put(new, 'sub/novo.txt', C); put(old, 'Jogo.exe', b'1' * 9000); put(new, 'Jogo.exe', b'2' * 9000); put(new, 'vazio.dat', b'')
port = 8931; base = 'http://127.0.0.1:%d/' % port
for d, v, o in ((old, '7.0', os.path.join(W, 'lixo')), (new, '7.1', web)): print(subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(here, 'update_pack.py'), d, v, o, base], capture_output=True, text=True).stdout.strip())
put(old, 'minhas_coisas.txt', b'fica'); f = os.path.join(old, 'Dados', 'grande.assets'); b = bytearray(open(f, 'rb').read()); b[25_000_000] ^= 1; open(f, 'wb').write(b)    # own file stays; a damaged byte must be repaired
hits = {'n': 0, 'bytes': 0}
class H(http.server.BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def do_GET(self):
        d = open(os.path.join(web, os.path.basename(self.path)), 'rb').read(); r = self.headers.get('Range'); hits['n'] += 1
        if r:
            if hits['n'] == 3: self.send_response(500); self.end_headers(); return
            a, e = r.split('=')[1].split('-'); d = d[int(a):int(e) + 1]; self.send_response(206); self.send_header('Content-Length', str(len(d))); self.end_headers(); hits['bytes'] += len(d)
            if hits['n'] == 4: self.wfile.write(d[:len(d) // 2]); return
            for i in range(0, len(d), 200_000): self.wfile.write(d[i:i + 200_000]); time.sleep(.01)
        else: self.send_response(200); self.send_header('Content-Length', str(len(d))); self.end_headers(); self.wfile.write(d)
s = http.server.ThreadingHTTPServer(('127.0.0.1', port), H); s.handle_error = lambda *a: None; threading.Thread(target=s.serve_forever, daemon=True).start()
out = os.path.join(W, 'out'); os.makedirs(out); game = os.path.join(here, '..', 'Build', 'Project B-Car.exe')
subprocess.run([sys.executable, os.path.join(here, 'hidden.py'), '80', os.path.abspath(game), '-selftest', out, 'update', '-updateurl', base, '-updatedir', old, '-screen-fullscreen', '0', '-popupwindow', '-screen-width', '1280', '-screen-height', '720', '-logFile', os.path.join(out, 'player.log')], capture_output=True)
for i in range(40):
    if not os.path.exists(os.path.join(old, 'atualizacao', 'novo')): break
    time.sleep(.5)
time.sleep(1); print(open(os.path.join(out, 'log_update.txt'), encoding='utf-8').read())
def tree(d): return {os.path.relpath(os.path.join(r, f), d).replace('\\', '/'): hashlib.sha256(open(os.path.join(r, f), 'rb').read()).hexdigest() for r, _, fs in os.walk(d) for f in fs}
o, n = tree(old), tree(new); bad = [k for k in n if k != 'versao.json' and o.get(k) != n[k]]; print('different:', bad, '| removed old file:', 'velho.txt' not in o, '| own file kept:', 'minhas_coisas.txt' in o, '| list new:', '"7.1"' in open(os.path.join(old, 'versao.json'), encoding='utf-8').read(), '| left over:', [k for k in o if k.startswith('atualizacao/')], '| served %.1f MB in %d answers' % (hits['bytes'] / 1e6, hits['n']))
