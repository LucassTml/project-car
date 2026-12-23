"""Japanese voices for the game, made offline with Kokoro-82M (Apache-2.0) through kokoro-onnx, G2P by misaki[ja].

  python Tools/voice_ja.py <folder with kokoro-v1.0.onnx and voices-v1.0.bin> [id ...] [--check]

Reads Assets/Resources/Voice/_jp/<id>.txt (key|emotion|Japanese text), writes Assets/Resources/Voice/<id>/<key>.ogg.
Every clip: silence trimmed, soft fades, -19 LUFS, true peak below -2 dB.  Needs: kokoro-onnx misaki fugashi unidic-lite jaconv mojimoji pyopenjtalk-plus pyloudnorm soundfile scipy, ffmpeg with rubberband.
"""
import sys, os, subprocess, tempfile
from concurrent.futures import ThreadPoolExecutor
import numpy as np, soundfile as sf, pyloudnorm
from scipy.signal import resample_poly
SR = 24000; ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'Voice'); LUFS = -19.0; PEAK = 10 ** (-4.2 / 20)

# id: voice blend, speed, pitch in semitones, formants in semitones
V = {
 'hana':   ('jf_alpha .6 jf_tebukuro .4', 1.08, .9, 1.0), 'akemi': ('jf_alpha .7 af_nicole .3', .98, .3, .2),
 'mika':   ('jf_tebukuro .5 jf_alpha .3 zf_xiaoyi .2', 1.15, 1.8, 1.2), 'sakura': ('jf_gongitsune .65 ff_siwis .35', .93, .8, .2),
 'luna':   ('jf_nezumi .65 af_nicole .35', .90, 1.6, .8), 'yuki': ('jf_tebukuro .6 jf_nezumi .4', .98, 1.2, 1.5),
 'yumi':   ('jf_gongitsune .5 jf_nezumi .5', .87, 1.4, .8), 'bia': ('jf_alpha .65 af_bella .35', 1.15, 2.8, 1.2),
 'nina':   ('jf_alpha .6 af_jessica .4', 1.10, 3.4, 1.8), 'duda': ('jf_alpha .6 af_sky .4', 1.12, .9, .2),
 'rafa':   ('jf_alpha .6 zf_xiaoni .4', 1.14, 2.0, .6), 'aya': ('jf_alpha .65 bf_emma .35', 1.0, -.8, -.3),
 'malu':   ('jf_tebukuro .6 jf_alpha .4', 1.14, 2.4, 2.0), 'tereza': ('jf_gongitsune .7 bf_isabella .3', .95, -1.2, -1.0),
 'tiao':   ('jm_kumo .65 am_onyx .35', .95, .3, -.8), 'kenji': ('jm_kumo .6 zm_yunyang .4', 1.0, 4.0, 1.0),
 'cris':   ('jf_alpha .6 bf_isabella .4', 1.0, .6, 0), 'lara': ('jf_alpha .6 hf_alpha .4', 1.1, 1.6, .3),
 'iris':   ('jf_nezumi .6 bf_lily .4', .94, .6, .2), 'jo': ('jf_alpha .6 af_bella .4', 1.06, -2.2, -1.0),
 'carol':  ('jf_tebukuro .6 jf_gongitsune .4', .98, .3, .9), 'vo': ('jm_kumo .65 am_santa .35', .90, 1.4, -.6),
 'ped01':  ('jf_alpha .6 ff_siwis .4', 1.05, .5, 0), 'ped02': ('jm_kumo .6 am_puck .4', 1.08, 4.5, 1.4), 'ped03': ('jf_gongitsune .6 bf_lily .4', .92, -1.8, -1.2),
 'ped04':  ('jm_kumo .6 am_michael .4', 1.05, 2.0, .3), 'ped05': ('jf_alpha .6 zf_xiaobei .4', 1.0, 1.2, .6), 'ped06': ('jm_kumo .7 bm_lewis .3', .88, .8, -.9),
 'ped07':  ('jm_kumo .6 bm_fable .4', 1.0, 3.2, .8), 'ped08': ('jf_alpha .6 af_aoede .4', 1.1, 0, -.3), 'ped09': ('jm_kumo .6 hm_omega .4', .98, 2.6, .5),
 'ped10':  ('jf_gongitsune .6 af_heart .4', .97, .4, 0), 'ped11': ('jf_alpha .6 bf_emma .4', 1.06, 1.0, .5), 'ped12': ('jm_kumo .6 bm_george .4', 1.0, 1.2, -.2),
}
MOOD = {'happy': (1.03, .5), 'surprised': (1.04, .8), 'laugh': (1.03, .5), 'fun': (1.03, .3), 'angry': (1.05, .2), 'sad': (.92, -.5), 'shy': (.95, .2), 'think': (.95, -.2)}

def trim(x):
    n = 240; e = np.sqrt(np.convolve(x * x, np.ones(n) / n, 'same')); on = np.where(e > max(.004, e.max() * .025))[0]
    return x[max(0, on[0] - 900): on[-1] + 2200] if len(on) else x
def true_peak(x): return float(np.abs(resample_poly(x, 4, 1)).max())
def loud(x):
    y = x if len(x) > SR * .45 else np.pad(x, (0, int(SR * .45) - len(x))); return pyloudnorm.Meter(SR).integrated_loudness(np.asarray(y, float))
def limit(x):
    """Look-ahead limiter: smooth gain, no clicks."""
    need = np.minimum(1, PEAK / np.maximum(np.abs(x), 1e-6)); w = 240; p = np.pad(need, w, mode='edge'); m = np.lib.stride_tricks.sliding_window_view(p, 2 * w + 1).min(1); k = np.hanning(2 * w + 1)[1:-1]; g = np.convolve(np.pad(m, w - 1, mode='edge'), k / k.sum(), 'valid'); return x * np.minimum(g, need)
def finish(x):
    x = trim(np.asarray(x, float)); x = x - x.mean()
    for _ in range(5): x = limit(x * 10 ** ((LUFS - loud(x)) / 20))
    a, b = int(.018 * SR), int(.05 * SR); x[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2; x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b)) ** 2; return x
def shape(x, pitch, formant):
    f, p = 2 ** (formant / 12), 2 ** (pitch / 12)
    r = subprocess.run(['ffmpeg', '-v', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-af', 'asetrate=%d,aresample=%d,rubberband=tempo=%.5f:pitch=%.5f:formant=preserved:pitchq=quality,highpass=f=70' % (round(SR * f), SR, 1 / f, p / f), '-f', 'f32le', '-ar', str(SR), '-'], input=np.asarray(x, 'f4').tobytes(), stdout=subprocess.PIPE, check=True); return np.frombuffer(r.stdout, 'f4')
def write(x, path): subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', '3', '-bitexact', path], input=np.asarray(x, 'f4').tobytes(), check=True)
def f0(x):
    r = []
    for i in range(0, len(x) - 1200, 480):
        w = x[i:i + 1200]
        if np.sqrt((w * w).mean()) < .02: continue
        w = w - w.mean(); a = np.correlate(w, w, 'full')[1199:]; k = 48 + np.argmax(a[48:340])
        if a[k] > .5 * a[0]: r.append(SR / k)
    return float(np.median(r)) if r else 0
def lines(who): return [l.rstrip('\n').split('|', 2) for l in open(os.path.join(ROOT, '_jp', who + '.txt'), encoding='utf8') if l.strip()]

def make(model, ids):
    import onnxruntime as ort; from misaki import ja; from kokoro_onnx import Kokoro
    o = ort.SessionOptions(); o.intra_op_num_threads = int(os.environ.get('VOICE_THREADS', 4)); o.inter_op_num_threads = 1; k = Kokoro.from_session(ort.InferenceSession(os.path.join(model, 'kokoro-v1.0.onnx'), o, providers=['CPUExecutionProvider']), os.path.join(model, 'voices-v1.0.bin')); g = ja.JAG2P(); pool = ThreadPoolExecutor(2); jobs = []
    for who in ids:
        blend, speed, pitch, formant = V[who]; b = blend.split(); style = sum(float(b[i + 1]) * k.get_voice_style(b[i]) for i in range(0, len(b), 2)); os.makedirs(os.path.join(ROOT, who), exist_ok=True)
        for key, emo, text in lines(who):
            ms, mp = MOOD.get(emo, (1, 0)); ph, _ = g(text); x, _ = k.create(ph, voice=style, speed=speed * ms, is_phonemes=True)
            jobs.append(pool.submit(lambda x=x, p=pitch + mp, f=formant, q=os.path.join(ROOT, who, key + '.ogg'): write(finish(shape(x, p, f)), q)))
        print(who, flush=True)
    for j in jobs: j.result()
def check(ids):
    bad = 0; ls = []
    for who in ids:
        fs = []; tot = 0; L = lines(who)
        for key, emo, text in L:
            p = os.path.join(ROOT, who, key + '.ogg'); x, sr = sf.read(p); n = sum(c not in '、。!?っー ' for c in text); d = len(x) / sr; l = loud(x); t = 20 * np.log10(true_peak(x)); r = d / max(1, n); why = [w for w, c in (('rate', n > 5 and not .07 < r < .42), ('long', n <= 5 and d > 2.4), ('short', d < .22), ('loud %.1f' % l, abs(l - LUFS) > 1), ('peak %.1f' % t, t > -2), ('start', np.abs(x[:60]).max() > .05)) if c]; tot += d; ls.append(l)
            if len(x) > SR: fs.append(f0(x))
            if why: bad += 1; print('BAD', who, key, '%.2fs' % d, why, text)
        have = {f[:-4] for f in os.listdir(os.path.join(ROOT, who)) if f.endswith('.ogg')}; print(who, len(L), 'clips %.0f s  f0 %.0f' % (tot, np.median(fs) if fs else 0), 'EXTRA %s' % (have - {a[0] for a in L}) if have - {a[0] for a in L} else '')
    print('bad', bad, 'loudness %.1f..%.1f' % (min(ls), max(ls)))
if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf8'); a = [x for x in sys.argv[1:] if x != '--check']; ids = a[1:] or list(V)
    if '--check' not in sys.argv: make(a[0], ids)
    check(ids)
