"""Calm background noise made from recordings (all CC0, OpenGameArt: Thimras "Park ambiences", syncopika "cricket sounds", Randommind "sea and river wave sounds"), plus a soft radiator bubble.
python Tools/ambience_rec.py <folder with the recordings>   -> Resources/Audio/amb/{dia,noite,vento,mata,cidade}.ogg, loops/boil.wav"""
import sys,os,subprocess,numpy as np
src=sys.argv[1]; sys.argv=[sys.argv[0],'none']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import ambience as A
SR=A.SR; filt=A.filt; rng=np.random.default_rng(5)
def rec(f,t0=0,t1=None,rate=1.0):
    r=subprocess.run(['ffmpeg','-v','error','-i',os.path.join(src,f),'-f','f32le','-ar',str(int(SR/rate)),'-ac','2','-'],capture_output=True).stdout; x=np.frombuffer(r,'<f4').reshape(-1,2).T.astype(float); return x[:,int(t0*SR):None if t1 is None else int(t1*SR)]
def loop(x,sec,fade=5.0):   # equal-power cross-fade of the end into the start: no seam
    n=int(sec*SR); f=int(fade*SR); assert x.shape[1]>=n+f,(x.shape,n+f); y=x[:,:n].copy(); k=np.linspace(0,1,f); y[:,:f]=y[:,:f]*np.sin(k*np.pi/2)+x[:,n:n+f]*np.cos(k*np.pi/2); return y
def unit(x): return x/np.sqrt((x**2).mean())
def calm(x,ratio=.5):       # evens out loud single events
    e=np.sqrt(filt((x**2).mean(0)[None],None,3)[0].clip(1e-12)); m=np.median(e); return x*np.where(e>m,(e/m)**(-ratio),1)
def far(x): return filt(x,None,2600,1)   # air swallows the high end of distant sounds
air=lambda s,lo=90,hi=700: A.pink(int(s*SR),lo,hi)*A.slow(int(s*SR),.12,.6,1)
def day(): b=unit(calm(filt(loop(rec('park_ambience_birds.wav'),56),350,7000,2),.45)); A.save('dia',b*.75+.5*filt(b,None,2200,1)+air(56)*.30,-34)
def night():
    c=rec('cricketsounds090613.wav',rate=.86); c=unit(calm(filt(loop(c,38),1500,6000,2),.7)); c2=np.roll(c[::-1],int(17.3*SR),1); N=c.shape[1]; w=A.slow(N,.10,.15,1); A.save('noite',far(far(c))*w*.8+far(far(far(c2)))*.55*(1.15-w)+air(38,80,520)*.95,-38,.5)
def wind(): b=unit(calm(filt(loop(rec('park_ambience_wind.wav'),36),70,900,1),.6)); A.save('vento',b,-33)
def woods(): b=unit(calm(filt(loop(rec('park_ambience_birds.wav',4),52,4),350,5200,2),.6)); r=unit(filt(loop(rec('park_ambience_river.wav',2),52,4),200,2600,1)); A.save('mata',b*.7+r*.22+air(52)*.35,-34)
def city(): N=40*SR; b=A.pink(N,55,420)*A.slow(N,.10,.65,1)+A.pink(N,350,900)*.07; A.save('cidade',b,-38)
def boil():                 # low bubbles and a breath of steam, nothing sharp
    N=6*SR; b=np.zeros((2,N))
    for k in range(120):
        d=rng.uniform(.05,.16); t=A.T(d); f=rng.uniform(110,360); x=np.sin(2*np.pi*np.cumsum(f*(1+1.1*(t/d)**2))/SR)*np.sin(np.pi*t/d)**1.4; A.put(b,x,rng.uniform(0,6)*SR,rng.uniform(.2,1)**2,rng.uniform(-.3,.3))
    b=filt(b,70,900,1)+A.nz(N,250,900,1)*A.slow(N,.8,.2,1)*.055; m=b.mean(0); m*=.30/np.abs(m).max(); import wave; p=os.path.join(os.path.dirname(A.OUT),'loops','boil.wav'); w=wave.open(p,'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((m*32767).astype('<i2').tobytes()); w.close(); print('boil',len(m)/SR)
for f in (day,night,wind,woods,city,boil): f()
