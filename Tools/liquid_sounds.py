"""Sounds of liquids, from CC0 recordings (rubberduck: 40 water/splash/slime sounds; qubodup: bottle and drink sounds).
python Tools/liquid_sounds.py <folder with splash/ and bottle/> <Assets/Resources/Audio>"""
import sys,os,glob,subprocess
import numpy as np
src,out=sys.argv[1:3]; SR=44100; rng=np.random.default_rng(5)
def rd(f): return np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f,'-ac','1','-ar',str(SR),'-f','f32le','-'],capture_output=True,check=True).stdout,np.float32).astype(float)
def wr(a,f,peak=.7):
    a=a/max(1e-6,np.abs(a).max())*peak; p=subprocess.Popen(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac','1','-i','-','-c:a','libvorbis','-q:a','4',f],stdin=subprocess.PIPE); p.communicate(a.astype(np.float32).tobytes()); print(os.path.basename(f),round(len(a)/SR,2),'s')
def band(a,lo,hi):
    X=np.fft.rfft(a); f=np.fft.rfftfreq(len(a),1/SR); X*=1/(1+(f/hi)**6)*(1 if lo<=0 else 1/(1+(lo/np.maximum(f,1))**6)); return np.fft.irfft(X,len(a))
def loop(a,x=.25):  # crossfade the end into the start
    n=int(x*SR); w=np.linspace(0,1,n); b=a[:-n].copy(); b[:n]=b[:n]*np.sqrt(w)+a[-n:]*np.sqrt(1-w); return b
def fit(a,n): return np.tile(a,int(np.ceil(n/len(a))))[:n]
def res(a,k): return np.interp(np.arange(0,len(a)-1,k),np.arange(len(a)),a)
sp=os.path.join(src,'splash'); W=[rd(os.path.join(sp,'loop_water_0%d.ogg'%i)) for i in (1,2,3)]; B=[rd(os.path.join(sp,'bubble_0%d.ogg'%i)) for i in (1,2,3)]
def glugs(n,rate,lo,hi,gain):
    y=np.zeros(n); t=.05
    while t<n/SR-.5: b=res(B[rng.integers(3)],rng.uniform(lo,hi)); i=int(t*SR); m=min(len(b),n-i); y[i:i+m]+=b[:m]*rng.uniform(.6,1)*gain; t+=rng.normal(1/rate,.06/rate*2)
    return y
n=int(5*SR)
# thick liquid out of a bottle: slow deep glugs over a soft stream
os.makedirs(os.path.join(out,'loops'),exist_ok=True)
a=band(fit(W[1],n),120,2600)*.55+band(glugs(n,3.1,.55,.8,1.3),60,1800); wr(loop(a),os.path.join(out,'loops','pour_oil.ogg'))
a=band(fit(W[1],n),160,6500)*.8+glugs(n,4.6,.85,1.25,.8); wr(loop(a),os.path.join(out,'loops','pour_water.ogg'))
a=band(fit(W[0],n),90,4200)*.7+glugs(n,5.5,.7,1.0,.55); wr(loop(a),os.path.join(out,'loops','pour_can.ogg'))
# the pump of a petrol station: electric motor, meter ticking, liquid in the hose
t=np.arange(n)/SR; hum=sum(np.sin(2*np.pi*f*t+p)*g for f,g,p in ((60,.5,0),(120,.8,1),(180,.25,2),(240,.35,.5),(360,.16,1.1),(480,.10,.2)))*(1+.05*np.sin(2*np.pi*7*t)); noise=band(rng.normal(size=n),300,1500)*.35; click=np.zeros(n)
for k in np.arange(.02,n/SR-.02,.125): i=int(k*SR); m=int(.006*SR); click[i:i+m]+=rng.normal(size=m)*np.exp(-np.arange(m)/60)*.35
wr(loop(hum*.32+noise*.5+band(fit(W[2],n),200,2400)*.75+click),os.path.join(out,'loops','fuel_pump.ogg'),.6)
# running out: last drops
a=np.zeros(int(1.3*SR)); 
for k,g in ((0,.9),(.22,.7),(.5,.55),(.86,.4)): b=res(B[int(k*10)%3],1.1+k*.3); i=int(k*SR); m=min(len(b),len(a)-i); a[i:i+m]+=b[:m]*g
wr(a,os.path.join(out,'sfx','drip_0.ogg'),.5)
bt=glob.glob(os.path.join(src,'bottle','*','bottle-open-0[135].flac')); [wr(rd(f),os.path.join(out,'sfx','cap_open_%d.ogg'%i),.6) for i,f in enumerate(sorted(bt))]
bt=glob.glob(os.path.join(src,'bottle','*','bottle-close-0[124].flac')); [wr(rd(f),os.path.join(out,'sfx','cap_close_%d.ogg'%i),.6) for i,f in enumerate(sorted(bt))]
bt=glob.glob(os.path.join(src,'bottle','*','bottle-shake-0[258].flac')); [wr(rd(f),os.path.join(out,'sfx','slosh_%d.ogg'%i),.5) for i,f in enumerate(sorted(bt))]
