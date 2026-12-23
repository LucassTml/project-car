"""Composes and synthesises all music: python Tools/music.py [track ...]   -> Assets/Resources/Audio/music/<name>.ogg
Notes, tails, delay and reverb all wrap around a circle as long as the song, so every track loops without a seam. Target -16 LUFS, peak below -1 dB.
Prints notes that clash with their chord (nobody can listen here), length, loudness and peak."""
import numpy as np,subprocess,os,sys,re,zlib
SR=44100; pi=np.pi; OUT=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Assets','Resources','Audio','music')
PC={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}; f0=lambda m:440*2**((m-69)/12)
Q={'':[0,4,7],'m':[0,3,7],'maj9':[0,4,7,11,14],'m9':[0,3,7,10,14],'m7':[0,3,7,10],'7':[0,4,7,10],'13':[0,4,10,14,21],'7b9':[0,4,7,10,13],'m6':[0,3,7,9],'dim7':[0,3,6,9],'m7b5':[0,3,6,10],'7b13':[0,4,10,20],'sus':[0,5,7,10,14],'5':[0,7]}
def pc(s): return PC[s[0]]+s.count('#')-s[1:].count('b')
def chord(n): m=re.match(r'([A-G][#b]?)(.*)',n); r=pc(m[1])%12; return r,[(r+i)%12 for i in Q[m[2]]]
def voice(n,lo=54): r,p=chord(n); return sorted(lo+(q-lo)%12 for q in dict.fromkeys(p if len(p)<4 else p[1:]))      # the bass has the root
def bassn(n,lo=36): return lo+(chord(n)[0]-lo)%12
def mel(s,bars):
    o=[]; t=0
    for k in s.replace('|',' ').split():
        a,d=k.split('/'); d=float(d)
        if a!='-': o.append((t,12*(int(a[-1])+1)+pc(a[:-1]),d))
        t+=d
    assert abs(t-bars*4)<1e-6,(s[:40],t,bars*4); return o
# ---------- sounds ----------
def T(d): return np.arange(max(8,int(d*SR)))/SR
def rel(x,r=.05): n=min(len(x),int(r*SR)); x[-n:]*=np.linspace(1,0,n); return x
def table(h):       # one cycle from harmonic amplitudes
    X=np.zeros(1025,complex); X[1:len(h)+1]=-1j*np.array(h)*1024; return np.append(np.fft.irfft(X,2048),0)
TB={}
def osc(kind,f,t,det=0,top=9000,ph=0):
    K=max(1,min(200,int(top/np.max(f)))); k=(kind,K)
    if k not in TB: n=np.arange(1,K+1); a={'saw':1/n,'sq':(n%2)/n,'tri':(n%2)/n**2*np.where(n%4==1,1,-1),'pulse':np.sin(pi*n*.25)/n,'reed':1/n**.8*(1+.5*np.cos(n*1.7))}[kind]*np.cos(n/(K+1)*pi/2); y=table(a); TB[k]=y/np.abs(y).max()
    p=(f*(1+det)*t+ph)%1*2048 if np.isscalar(f) else (np.cumsum(f*(1+det))/SR+ph)%1*2048
    i=p.astype(int); return TB[k][i]+(TB[k][i+1]-TB[k][i])*(p-i)
class Song:
    def __init__(s,name,bpm,bars,swing=0,seed=None): s.name=name; s.b=60/bpm; s.bars=bars; s.N=int(round(bars*4*s.b*SR)); s.bus={}; s.sw=swing; s.rng=np.random.default_rng(seed or zlib.crc32(name.encode())); s.cache={}; s.bad=[]; s.form=[None]*bars
    def time(s,beat): e=beat*2 if s.sw16 is False else beat*4; q=e%2; e+=(s.sw if abs(q-1)<.02 else 0); return e/(2 if s.sw16 is False else 4)*s.b
    sw16=False
    def put(s,bus,x,beat,g=1,pan=0,hum=.004):
        if bus not in s.bus: s.bus[bus]=np.zeros((2,s.N))
        i=(int((s.time(beat)+s.rng.normal()*hum)*SR)+np.arange(len(x)))%s.N; B=s.bus[bus]; np.add.at(B[0],i,x*g*np.sqrt((1-pan)/2)*1.414) if len(x)>s.N else None
        if len(x)<=s.N: B[0][i]+=x*(g*np.sqrt(1-pan)); B[1][i]+=x*(g*np.sqrt(1+pan))
    def note(s,bus,fn,m,beat,d,g=1,pan=0,hum=.004):
        k=(fn.__name__,m,round(d,3))
        if k not in s.cache: s.cache[k]=fn(m,d*s.b,s.rng)
        s.put(bus,s.cache[k],beat,g*(1+.08*s.rng.normal()),pan,hum)
    def noise(s,d): return s.rng.normal(0,1,max(8,int(d*SR)))
    def check(s,notes,bar0):
        for t,m,d in notes:
            c=s.form[(bar0+int(t//4))%s.bars]; c=c if isinstance(c,str) else c[int(t%4//2)] if c else None
            if c and d>=.5 and m%12 not in chord(c)[1] and (m-1)%12 in chord(c)[1] and (d>=1 or t%1==0): s.bad.append('%s@%.1f/%s'%(m,bar0*4+t,c))
    def melody(s,bus,fn,notes,bar0,g=1,pan=0,tr=0,leg=1.0,chk=True):
        if chk: s.check(notes,bar0)
        for t,m,d in notes: s.note(bus,fn,m+tr,bar0*4+t,d*leg,g,pan)
def filt(x,lo=None,hi=None,sl=2):
    X=np.fft.rfft(x,axis=-1); f=np.fft.rfftfreq(x.shape[-1],1/SR)+1e-3; m=np.ones(len(f))
    if lo: m/=1+(lo/f)**(2*sl)
    if hi: m/=1+(f/hi)**(2*sl)
    return np.fft.irfft(X*np.sqrt(m),x.shape[-1],axis=-1)
def bell(x,fc,db,w=1): X=np.fft.rfft(x,axis=-1); f=np.fft.rfftfreq(x.shape[-1],1/SR)+1e-3; return np.fft.irfft(X*10**(db/20*np.exp(-(np.log2(f/fc)/w)**2)),x.shape[-1],axis=-1)
def reverb(x,sec=1.8,pre=.018,hi=5200,lo=220):
    r=np.random.default_rng(5); N=x.shape[-1]; n=min(N,int(sec*1.3*SR)); t=np.arange(n)/SR; o=[]
    for c in (0,1): h=np.zeros(N); k=r.normal(0,1,n)*np.exp(-t*6.9/sec)*np.minimum(1,t*60); h[:n]=np.roll(k,0); h=filt(h,lo,hi,1); h=np.roll(h,int(pre*SR)); h/=np.sqrt((h**2).sum()); o.append(np.fft.irfft(np.fft.rfft(x[c]*.7+x[1-c]*.3)*np.fft.rfft(h),N))
    return np.array(o)
def echo(x,sec,fb=.4,n=4,hi=3500):
    y=np.zeros_like(x); z=filt(x,250,hi,1)
    for i in range(1,n+1): z=z[::-1]; y+=np.roll(z,int(i*sec*SR),1)*fb**i
    return y
def chorus(x,d=.0032,rate=.6):
    N=x.shape[-1]; t=np.arange(N); cyc=max(1,round(rate*N/SR)); o=[]
    for c in (0,1): p=(t-(d*SR)*(1.6+np.sin(2*pi*cyc*t/N+c*pi/2)))%N; i=p.astype(int); fr=p-i; o.append(x[c]*.75+.55*(x[c][i]*(1-fr)+x[c][(i+1)%N]*fr))
    return np.array(o)
# -- keys, strings, winds
def ep(m,d,r): t=T(d+.35); f=f0(m); a=np.minimum(1,t/.004)*np.exp(-t*(1.1+m/90)); x=np.sin(2*pi*f*t+(1.25*np.exp(-t*4)+.18)*np.sin(2*pi*f*t))+.13*np.exp(-t*14)*np.sin(2*pi*f*14*t if f<500 else 2*pi*f*5*t); x*=a*(1+.10*np.sin(2*pi*4.6*t)); return rel(x*np.where(t<d,1,np.exp(-(t-d)*14)),.06)
def piano(m,d,r):
    t=T(d+.7); f=f0(m); x=np.zeros(len(t)); B=.00035*2**((m-60)/14); K=min(16,int(8500/f))
    for n in range(1,K+1): fn=f*n*np.sqrt(1+B*n*n); a=1/n**1.25*(1 if n%7 else .3)*np.exp(-n*.06*max(0,(m-50)/20)); k=(.55+.32*n)*2**((m-60)/20); x+=a*(np.sin(2*pi*fn*t+n)*np.exp(-t*k)+.45*np.sin(2*pi*fn*1.0009*t+n*2)*np.exp(-t*k*.42))
    h=r.normal(0,1,len(t))*np.exp(-t*170); x+=np.convolve(h,np.ones(12)/12,'same')*.35; return rel(x*np.minimum(1,t/.0025)*np.where(t<d,1,np.exp(-(t-d)*9))*.5,.08)
def nylon(m,d,r):
    n=SR/f0(m); L=int(n); b=r.uniform(-1,1,L); 
    for _ in range(5): b=(b+np.roll(b,1))/2
    c=int(L*.18); b=b-np.roll(b,c); dec=.9965-.0011*max(0,m-50)/12; o=[]
    for _ in range(int((d+.3)*SR)//L+1): o.append(b); b=dec*(.52*b+.48*np.roll(b,1))
    x=np.concatenate(o); p=np.arange(int(len(x)*n/L)-2)*L/n; x=np.interp(p,np.arange(len(x)),x)[:int((d+.3)*SR)]; t=np.arange(len(x))/SR; x=x/np.abs(x).max(); return rel(x*np.where(t<d,1,np.exp(-(t-d)*18)),.05)
def vibes(m,d,r): t=T(max(d,.5)+1.3); f=f0(m); return rel(np.minimum(1,t/.003)*(np.sin(2*pi*f*t)*np.exp(-t*2.1)*(1+.22*np.sin(2*pi*5.2*t))+.28*np.sin(2*pi*f*3.98*t)*np.exp(-t*9)+.06*np.sin(2*pi*f*9.9*t)*np.exp(-t*24)),.3)
def flute(m,d,r): t=T(d+.09); v=.0045*np.minimum(1,np.maximum(0,t-.18)*4)*np.sin(2*pi*5.1*t); f=f0(m)*(1+v-.012*np.exp(-t*45)); p=2*pi*np.cumsum(f)/SR; br=np.convolve(r.normal(0,1,len(t)),np.ones(9)/9,'same'); e=np.minimum(1,t/.045)*np.where(t<d,1,np.exp(-(t-d)*38)); return rel(e*(np.sin(p)+.22*np.sin(2*p+.4)+.09*np.sin(3*p)+br*.10),.03)
def trumpet(m,d,r): t=T(d+.08); v=.005*np.minimum(1,np.maximum(0,t-.2)*4)*np.sin(2*pi*5.4*t); f=f0(m)*(1+v-.02*np.exp(-t*40)); x=osc('pulse',f,t,top=6500); x=bell(bell(x,1500,9,.5),420,-7,.8); e=np.minimum(1,t/.022)*(.75+.25*np.exp(-t*7))*np.where(t<d,1,np.exp(-(t-d)*45)); return rel(x*e*.7,.03)
def sanfona(m,d,r): t=T(d+.05); f=f0(m); x=sum(osc('reed',f,t,c,6500,i*.3) for i,c in enumerate((-.004,.0005,.0045)))+.35*osc('reed',f/2,t,0,5000); e=np.minimum(1,t/.02)*(1+.05*np.sin(2*pi*6*t))*np.where(t<d,1,np.exp(-(t-d)*60)); return rel(x*e*.33,.03)
def pan_(m,d,r): t=T(max(d,.3)+.7); f=f0(m); return rel(np.minimum(1,t/.004)*(np.sin(2*pi*f*t+.9*np.exp(-t*12)*np.sin(2*pi*2*f*t))*np.exp(-t*4.2)+.4*np.sin(2*pi*2.003*f*t)*np.exp(-t*7)+.14*np.sin(2*pi*3.01*f*t)*np.exp(-t*11)),.15)
def organ(m,d,r): t=T(d+.03); f=f0(m); x=np.sin(2*pi*f*t)+.6*np.sin(2*pi*2*f*t)+.35*np.sin(2*pi*3*f*t)+.12*np.sin(2*pi*4*f*t); return rel(x*np.minimum(1,t/.006)*.5,.025)
# -- synths
def pad(m,d,r): t=T(d+.7); f=f0(m); x=sum(osc('saw',f,t,c,3800,r.random()) for c in (-.006,-.002,.0025,.0065)); return rel(x*np.minimum(1,t/.35)*np.where(t<d,1,np.exp(-(t-d)*5))*.25,.2)
def stab(m,d,r): t=T(d+.12); f=f0(m); x=sum(osc('saw',f,t,c,7000,r.random()) for c in (-.007,0,.006)); return rel(x*np.minimum(1,t/.004)*np.where(t<d,np.exp(-t*2.2),np.exp(-d*2.2-(t-d)*28))*.33,.03)
def lead(m,d,r): t=T(d+.12); v=.004*np.minimum(1,np.maximum(0,t-.2)*5)*np.sin(2*pi*5.6*t); f=f0(m)*(1+v); x=osc('saw',f,t,-.003,7500)+osc('saw',f,t,.004,7500,.4)+.6*osc('sq',f/2,t,0,4000); return rel(x*np.minimum(1,t/.008)*np.where(t<d,.8+.2*np.exp(-t*6),.8*np.exp(-(t-d)*26))*.33,.03)
def super_(m,d,r): t=T(d+.18); f=f0(m); x=sum(osc('saw',f,t,c,9500,r.random()) for c in (-.011,-.0065,-.002,.002,.007,.0115)); return rel(x*np.minimum(1,t/.005)*np.where(t<d,1,np.exp(-(t-d)*18))*.2,.05)
def cowbell(m,d,r): t=T(.42); f=f0(m); x=osc('sq',f,t,0,7000)+.8*osc('sq',f*1.504,t,0,7000); x=bell(x,f*2,7,.7); return rel(x*np.minimum(1,t/.0015)*(.65*np.exp(-t*26)+.35*np.exp(-t*8))*.4,.1)
# -- basses
def upright(m,d,r): t=T(d+.12); f=f0(m); x=np.sin(2*pi*f*t)+.5*np.sin(4*pi*f*t+.3)*np.exp(-t*4)+.24*np.sin(6*pi*f*t)*np.exp(-t*8)+np.convolve(r.normal(0,1,len(t)),np.ones(30)/30,'same')*np.exp(-t*60)*.8; return rel(x*np.minimum(1,t/.006)*np.exp(-t*1.7)*np.where(t<d,1,np.exp(-(t-d)*30)),.04)
def finger(m,d,r): t=T(d+.05); f=f0(m); x=.8*np.sin(2*pi*f*t)+.75*osc('saw',f,t,0,650)+.35*osc('saw',f,t,0,2200)*np.exp(-t*16); return rel(x*np.minimum(1,t/.004)*np.exp(-t*1.4)*np.where(t<d,1,np.exp(-(t-d)*50))*.6,.02)
def synbass(m,d,r): t=T(d+.03); f=f0(m); x=osc('saw',f,t,0,1500)+.7*osc('sq',f,t,.002,900)+.9*np.sin(2*pi*f*t); return rel(x*np.minimum(1,t/.003)*np.exp(-t*2.4)*.45,.02)
def b808(m,d,r): t=T(d+.1); f=f0(m)*(1+1.6*np.exp(-t*45)); p=2*pi*np.cumsum(f)/SR; x=np.tanh(2.6*np.sin(p)*np.exp(-t*.9)); return rel(x*np.minimum(1,t/.002)*np.where(t<d,1,np.exp(-(t-d)*30))*.8,.04)
# -- drums
def kick(m,d,r): t=T(.34); return rel(np.sin(2*pi*(m*t+2.1*(1-np.exp(-t*34))))*np.exp(-t*10.5)+np.convolve(r.normal(0,1,len(t)),np.ones(8)/8,'same')*np.exp(-t*260)*.4,.05)
def kick2(m,d,r): t=T(.4); return rel(np.tanh(1.8*np.sin(2*pi*(m*t+3.3*(1-np.exp(-t*30))))*np.exp(-t*8)),.05)
def hp(x,k=2):
    for _ in range(k): x=np.diff(x,prepend=0)
    return x/ (np.abs(x).max()+1e-9)
def snare(m,d,r): t=T(.26); n=r.normal(0,1,len(t)); n=np.convolve(hp(n,1),np.ones(3)/3,'same'); return rel((np.sin(2*pi*185*t)*np.exp(-t*26)*.7+np.sin(2*pi*278*t)*np.exp(-t*34)*.3+n*np.exp(-t*17)*1.1),.04)
def softsn(m,d,r): t=T(.2); n=np.convolve(r.normal(0,1,len(t)),np.ones(5)/5,'same'); return rel(np.sin(2*pi*172*t)*np.exp(-t*30)*.8+n*np.exp(-t*24)*1.3,.04)
def clap(m,d,r): t=T(.28); n=hp(np.convolve(r.normal(0,1,len(t)),np.ones(4)/4,'same'),1); e=sum(np.where(t>=a,np.exp(-(t-a)*k),0) for a,k in ((0,160),(.011,160),(.022,150),(.031,20))); return rel(n*np.minimum(e,1.2),.04)
def hat(m,d,r): t=T(.05); return rel(hp(r.normal(0,1,len(t)),2)*np.exp(-t*95),.01)
def ohat(m,d,r): t=T(.24); return rel(hp(r.normal(0,1,len(t)),2)*np.exp(-t*14),.04)
def ride(m,d,r): t=T(.8); x=sum(np.sin(2*pi*f*t+i)*np.exp(-t*(5+i*.7)) for i,f in enumerate((3010,4230,5170,6350,7420))); return rel((x*.25+hp(r.normal(0,1,len(t)),2)*np.exp(-t*9)*.35)*(.45+.55*np.exp(-t*30)),.2)
def brush(m,d,r): t=T(.32); n=np.convolve(r.normal(0,1,len(t)),np.ones(4)/4,'same'); return rel(n*np.sin(pi*np.minimum(1,t/.32))**1.5*.8,.04)
def shaker(m,d,r): t=T(.08); return rel(hp(r.normal(0,1,len(t)),2)*np.sin(pi*t/t[-1])**2,.01)
def rim(m,d,r): t=T(.06); return rel((np.sin(2*pi*1720*t)+.6*np.sin(2*pi*2480*t)+.5*np.sin(2*pi*480*t))*np.exp(-t*85),.01)
def tamb(m,d,r): t=T(.07); return rel((np.sin(2*pi*890*t)+.5*np.sin(2*pi*1420*t))*np.exp(-t*75)+hp(r.normal(0,1,len(t)),1)*np.exp(-t*160)*.4,.01)
def surdo(m,d,r): t=T(.55); return rel(np.sin(2*pi*(m*t+.5*(1-np.exp(-t*30))))*np.exp(-t*6.5),.1)
def tri(m,d,r): t=T(.9 if d>.4 else .10); return rel(sum(np.sin(2*pi*f*t)*g for f,g in ((4180,.6),(6930,.4),(9240,.15)))*np.exp(-t*(6 if d>.4 else 42)),.02)
# ---------- mixing ----------
def pump(s,beats=1,depth=.7,rel_=.75):     # everything ducks under the kick
    n=int(s.b*beats*SR); p=(np.arange(s.N)/(s.b*beats*SR))%1; return 1-depth*np.exp(-(p/rel_)*4.2)*(1-np.exp(-p*400)*0)
def sweep(x,cut):       # time-varying low-pass: blend between fixed cut-offs (cut: per-sample Hz)
    F=[350,700,1400,2800,5600,14000]; Y=[filt(x,None,f,2) for f in F]; p=np.clip(np.log2(cut/350),0,4.999); i=p.astype(int); fr=p-i; o=np.zeros_like(x)
    for k in range(6): w=np.where(i==k,1-fr,0)+np.where(i==k-1,fr,0); o+=Y[k]*w
    return o
def curve(s,pts): b=[p[0]*4*s.b for p in pts]; return np.interp(np.arange(s.N)/SR,b,[p[1] for p in pts])
def shelf(x,fc,db): X=np.fft.rfft(x,axis=-1); f=np.fft.rfftfreq(x.shape[-1],1/SR); k=(f/fc)**2/(1+(f/fc)**2); return np.fft.irfft(X*10**(db/20*k),x.shape[-1],axis=-1)
def master(s,x,drive=1.0,q=3,air=13000,tgt=-16.0,bright=5.5,low=0):
    sd=(x[0]-x[1])/2; md=(x[0]+x[1])/2; sd=sd+.9*filt(sd,260,None,1); x=shelf(np.array([md+sd,md-sd]),2200,bright)      # wider above the bass, more air
    if low: x=x+filt(x,None,130,1)*(10**(low/20)-1)
    x=filt(x,32,None,2); x=x/np.sqrt((x**2).mean())*.16; e=np.sqrt(np.convolve((x**2).mean(0),np.ones(4410)/4410,'same')); e=np.convolve(e,np.ones(8820)/8820,'same'); x=x*(np.maximum(e,1e-3)/.16)**-.28; x=np.tanh(x*1.25*drive)/1.25/drive; x=filt(x,None,air,1)
    os.makedirs(OUT,exist_ok=True); p=os.path.join(OUT,s.name+'.ogg')
    def loud(y): e=subprocess.run(['ffmpeg','-hide_banner','-nostats','-f','f32le','-ar',str(SR),'-ac','2','-i','-','-af','ebur128','-f','null','-'],input=np.concatenate([y,y[:,:SR*2]],1).T.astype('<f4').tobytes(),capture_output=True).stderr.decode(); return float(re.findall(r'I:\s+(-?[\d.]+) LUFS',e)[-1])
    for _ in range(3): x=x*10**((tgt-loud(x))/20); pk=np.abs(x).max(); x=np.where(np.abs(x)>.62,np.sign(x)*(.62+.24*np.tanh((np.abs(x)-.62)/.24)),x)
    subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac','2','-i','-','-c:a','libvorbis','-q:a',str(q),p],input=x.T.astype('<f4').tobytes()); X=np.abs(np.fft.rfft(x.mean(0)))**2; f=np.fft.rfftfreq(s.N,1/SR); X/=X.sum(); st=np.percentile(np.abs(np.diff(x[0])),99.9); y=filt(x,400); w=np.sqrt((y.mean(0)**2).mean()/((y**2).mean()))
    sec=np.array([np.sqrt((c**2).mean()) for c in np.array_split(x.mean(0),8)]); print('%-15s %5.1fs %5.1f LUFS pk %.2f seam %.2f bass %2.0f%% mid %2.0f%% high %2.0f%% mono %.2f dyn %s %4dkB clashes: %s'%(s.name,s.N/SR,loud(x),np.abs(x).max(),abs(x[0,0]-x[0,-1])/st,100*X[f<200].sum(),100*X[(f>=200)&(f<2000)].sum(),100*X[f>=2000].sum(),w,' '.join('%.0f'%(20*np.log10(v/sec.max())) for v in sec),os.path.getsize(p)//1024,' '.join(s.bad) or 'none'),flush=True)
def section(s,bar,names):
    for i,c in enumerate(names.split()): s.form[bar+i]=c.split(',') if ',' in c else c
def each(s): 
    for i,c in enumerate(s.form):
        if c is None: continue
        if isinstance(c,list): yield i,0,2,c[0]; yield i,2,2,c[1]
        else: yield i,0,4,c
def dr(s,fn,bar,beats,g,bus='dr',pan=0,m=50,acc=None):
    for i,q in enumerate(beats): s.note(bus,fn,m,bar*4+q,.2,g*(acc[i] if acc else 1),pan,.003)
S16=lambda p:[i/4 for i,c in enumerate(p.replace(' ','')) if c in 'xX']; A16=lambda p:[1 if c=='X' else .6 for c in p.replace(' ','') if c in 'xX']
# ---------- the songs ----------
def bossa_tarde():
    s=Song('bossa_tarde',132,44); A='Am7 D7b9 Gm9 C13 Fmaj9 Bbmaj9 Em7b5 A7b13'; B='Dm9 G13 Cmaj9 Am9 Bbmaj9 Bbm6 Am7 C13'
    section(s,0,'Fmaj9 Bbmaj9 Em7b5 A7b13'); [section(s,b,c) for b,c in ((4,A),(12,A),(20,B),(28,A),(36,A))]; a=mel('E5/1.5 C5/.5 D5/1 E5/1 | D5/.5 C5/1 A4/.5 F#4/2 | A4/.5 Bb4/1 D5/.5 F5/1.5 D5/.5 | E5/2 D5/.5 C5/.5 A4/1 | C5/1.5 A4/.5 G4/.5 A4/1.5 | D5/1 F5/.5 A5/1 F5/.5 D5/1 | E5/.5 D5/1 Bb4/.5 G4/1 Bb4/1 | A4/1 C#5/.5 E5/2.5',8)
    a2=mel('E5/.5 G5/1 E5/.5 C5/1 E5/1 | F#5/.5 A5/1 F#5/.5 D5/2 | F5/1.5 D5/.5 Bb4/1 A4/1 | G4/.5 Bb4/1 D5/.5 E5/2 | A5/1.5 G5/.5 E5/.5 C5/1.5 | D5/.5 F5/1 A5/.5 C6/1 A5/1 | G5/.5 E5/1 D5/.5 Bb4/2 | C#5/.5 E5/.5 G5/1 A5/2',8); b=mel('F5/2 E5/.5 F5/.5 A5/1 | E5/1.5 D5/.5 B4/2 | D5/1 E5/.5 G5/1.5 E5/1 | C5/1 B4/.5 C5/2.5 | D5/.5 F5/1 D5/.5 C5/1 A4/1 | Db5/1 F5/.5 G5/1.5 F5/1 | E5/2 C5/1 G4/1 | A4/1 Bb4/.5 D5/.5 E5/2',8)
    s.melody('ld',flute,a,4,.30,.1); s.melody('ld',flute,a,12,.26,.1); s.melody('vb',vibes,[(t,m,d) for i,(t,m,d) in enumerate(a) if i%3==0],12,.12,-.4,12,chk=False); s.melody('ld',ep,b,20,.24,.15); s.melody('ld',flute,b,20,.13,.1); s.melody('ld',vibes,a2,28,.26,.15); s.melody('ld',flute,a,36,.28,.1)
    for i,o,l,c in each(s):
        v=voice(c,52); p=[(0,1),(1.5,.8),(2.5,.9),(3.5,.7)] if i%2==0 else [(.5,.8),(1.5,.9),(3,1)]
        for q,g in p:
            for j,m in enumerate(v): s.note('gt',nylon,m,i*4+q+j*.012,.9,.15*g,-.3)
        r=bassn(c,33); f=r+7 if r<38 else r-5
        for q,m,d,g in ((0,r,1.4,1),(1.5,f,.5,.7),(2,f,1.4,.9),(3.5,r,.5,.65)): s.note('bs',upright,m,i*4+q,d,.34*g)
        if i>=12:
            for m in v: s.note('ep',ep,m+12 if m<58 else m,i*4,3.6,.035,.35)
        if i>=2: dr(s,shaker,i,[k/2 for k in range(8)],.05,pan=.3,acc=[1,.55,.8,.6,1,.55,.8,.7]); dr(s,rim,i,[0,1.5,3] if i%2==0 else [1,2.5],.075,pan=-.15)
        if i>=4: dr(s,kick,i,[0,1.5,2,3.5],.22,acc=[1,.5,.9,.5],m=52); dr(s,brush,i,[1,3],.035,pan=.1)
    B_=s.bus; dry=filt(B_['gt'],90,6000)+B_['bs']+chorus(B_['ep'])+B_['dr']+filt(B_['ld'],200,8000)+B_['vb']; wet=reverb(B_['gt']*.5+B_['ld']+B_['vb']+B_['dr']*.4+B_['ep'],1.5); master(s,dry+wet*.28+echo(B_['ld'],s.b*1.5,.3,3)*.35)
def samba_lounge():
    s=Song('samba_lounge',102,36); s.sw16=True; s.sw=.06; A='Dmaj9 B7b9 Em9 A13 F#m7 B7b9 Em9 A13'; B='Gmaj9 Gm6 F#m7 Fdim7 Em9 A13 Dmaj9 A13'
    section(s,0,'Em9 A13 Dmaj9 A13'); [section(s,b,c) for b,c in ((4,A),(12,B),(20,A),(28,B))]
    a=mel('F#5/.75 E5/.75 D5/.5 A4/1 B4/.5 C#5/.5 | D#5/1.5 C5/.5 A4/1 F#4/1 | G4/.75 B4/.75 D5/.5 F#5/1 E5/1 | C#5/1.5 B4/.5 A4/2 | A4/.75 C#5/.75 E5/.5 C#5/1 E5/1 | F#5/.5 D#5/1 C5/.5 A4/2 | B4/.5 D5/.5 G5/1 F#5/.5 E5/1.5 | E5/.5 C#5/.5 A4/.5 B4/.5 C#5/2',8); b=mel('D5/1 B4/.5 D5/1 F#5/1.5 | E5/.5 D5/.5 Bb4/.5 G4/.5 Bb4/2 | C#5/.75 A4/.75 E5/.5 C#5/2 | D5/1 B4/.5 G#4/.5 B4/2 | G4/.5 B4/.5 D5/.5 F#5/.5 E5/2 | G5/.5 F#5/.5 E5/.5 C#5/.5 B4/2 | A4/1 D5/.5 F#5/2.5 | E5/2 C#5/1 -/1',8)
    s.melody('ld',vibes,a,4,.30,.15); s.melody('ld',flute,b,12,.24,.05); s.melody('ld',vibes,b,12,.10,.3,-12,chk=False); s.melody('ld',flute,a,20,.22,.05); s.melody('ld',vibes,[(t,m,d) for t,m,d in a],20,.14,-.3,12,chk=False); s.melody('ld',vibes,b,28,.30,.15)
    for i,o,l,c in each(s):
        v=voice(c,55)
        for q in S16('x..x..x. .x.x..x.') if i%2==0 else S16('..x..x.x ..x.x..x'):
            for j,m in enumerate(v): s.note('pn',piano,m,i*4+q,.35,.12,-.25)
        r=bassn(c,33); f=r+7 if r<38 else r-5
        for q,m,g in ((0,r,.7),(.75,f,.5),(1,f,.8),(2,f,1),(2.75,r,.55),(3,r,.8)): s.note('bs',upright,m,i*4+q,.7,.33*g)
        dr(s,surdo,i,[1,3],.34,m=62,acc=[.7,1]); dr(s,surdo,i,[3.75] if i%4==3 else [],.2,m=74)
        if i>=2: dr(s,shaker,i,[k/4 for k in range(16)],.045,pan=.35,acc=[1,.45,.5,.8]*4)
        if i>=4: p='x.x..x.x .x.x..x.'; dr(s,tamb,i,S16(p),.055,pan=-.4); dr(s,rim,i,S16('x..x..x. ..x.x...'),.05,pan=.15); dr(s,hat,i,[.5,1.5,2.5,3.5],.05,pan=.2)
    B_=s.bus; master(s,filt(B_['pn'],120,7000)*.9+B_['bs']+B_['dr']+B_['ld']+reverb(B_['pn']*.6+B_['ld']+B_['dr']*.35,1.4)*.27)
def city_pop():
    s=Song('city_pop',110,44); A='Dmaj9 C#7 F#m9 Em9,A13 Dmaj9 C#7 F#m9 A13'; B='Bm9 C#m7 Dmaj9 Esus Bm9 C#7 F#m9 Esus'
    [section(s,b,c) for b,c in ((0,'Dmaj9 C#7 F#m9 Esus'),(4,A),(12,A),(20,B),(28,A),(36,B))]; a=mel('-/.5 C#5/.5 E5/.5 F#5/1 E5/.5 C#5/1 | G#5/1 F5/.5 G#5/.5 B5/1 G#5/1 | A5/1.5 G#5/.5 E5/1 C#5/1 | D5/.5 F#5/.5 E5/1 C#5/1 B4/1 | -/.5 C#5/.5 E5/.5 F#5/.5 A5/1 F#5/1 | G#5/.5 F5/.5 C#5/1 F5/.5 G#5/1.5 | A5/.5 B5/.5 C#6/1 B5/.5 A5/.5 G#5/1 | F#5/1.5 E5/.5 C#5/2',8)
    b=mel('D5/1 F#5/.5 A5/1.5 F#5/1 | E5/1 G#5/.5 B5/1.5 G#5/1 | A5/.5 F#5/.5 E5/1 F#5/2 | E5/.5 F#5/.5 A5/1 B5/2 | D5/1 F#5/.5 A5/1.5 C#6/1 | B5/1 G#5/1 F5/2 | A5/1.5 G#5/.5 E5/2 | F#5/.5 A5/.5 B5/1 E5/2',8)
    s.melody('ld',lead,a,4,.17); s.melody('ld',lead,a,12,.15); s.melody('l2',ep,a,12,.10,.4,12,chk=False); s.melody('ld',lead,b,20,.18); s.melody('l2',vibes,a,28,.22,.2); s.melody('ld',lead,b,36,.18); s.melody('l2',ep,b,36,.12,-.4,-12,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,56)
        for m in v: s.note('ep',ep,m,i*4+o,l*.95,.085,.25); s.note('pd',pad,m,i*4+o,l,.05,-.1)
        for q in ((o+1.5,o+1.75) if l==2 else (1.5,2.25,3.5)):
            for m in v: s.note('st',stab,m+12,i*4+q,.18,.045,-.35 if i%2 else .35)
        r=bassn(c,30)
        for q,m in zip(S16('x..x x.x. ..x x.x.x')[:9] if l==4 else S16('x..x x.x.'),(0,0,12,10 if '7' in c or 'm' in c else 7,0,0,12,7,12)): s.note('bs',finger,r+m,i*4+o+q,.22 if m else .4,.30)
        if o: continue
        if i>=4 or i>1: dr(s,kick,i,[0,2,2.75] if i%2 else [0,1.75,2],.42,m=50,acc=[1,.8,.8]); dr(s,snare,i,[1,3],.20); dr(s,clap,i,[1,3],.10,pan=.1)
        dr(s,hat,i,[k/4 for k in range(16)],.045,pan=-.2,acc=[1,.4,.7,.4]*4); dr(s,ohat,i,[.5,2.5],.035,pan=.2)
        if i%8==3: dr(s,snare,i,[3.25,3.5,3.75],.13,acc=[.6,.8,1])
    B_=s.bus; master(s,chorus(B_['ep'])+filt(B_['pd'],250,2600)+filt(B_['st'],300,6000)+B_['bs']+B_['dr']+filt(B_['ld'],250,5200)+B_['l2']+reverb(B_['ld']+B_['st']+B_['ep']*.6+B_['dr']*.35+B_['l2'],1.6)*.26+echo(B_['ld'],s.b*.75,.38,4)*.35,1.1,low=-3)
def lofi_oficina():
    s=Song('lofi_oficina',76,28); s.sw16=True; s.sw=.17; A='Abmaj9 Gm7 Cm9 Bbm9 Abmaj9 Gm7 Cm9 Eb13'; B='Fm9 Bb13 Ebmaj9 C7b9 Fm9 Bb13 Ebmaj9 C7b9'; section(s,0,'Abmaj9 Gm7 Cm9 Bbm9'); [section(s,b,c) for b,c in ((4,A),(12,B),(20,A))]
    a=mel('G5/1 Eb5/.5 C5/1.5 -/1 | D5/.5 F5/.5 D5/1 Bb4/2 | Eb5/1 D5/.5 G4/2.5 | C5/.5 Db5/.5 F5/1 C5/2 | -/1 C5/.5 Eb5/.5 G5/1 Bb5/1 | F5/1.5 D5/.5 Bb4/2 | G4/.5 Bb4/.5 D5/1 Eb5/2 | Db5/.5 C5/.5 Bb4/1 G4/2',8); b=mel('Ab4/1 C5/1 Eb5/.5 G5/1.5 | F5/1 D5/.5 C5/.5 G4/2 | F5/.5 G5/.5 Bb5/1 G5/2 | E5/1 Db5/.5 Bb4/.5 G4/2 | -/.5 C5/.5 Eb5/1 G5/1 Eb5/1 | D5/.5 F5/.5 G5/1 F5/2 | Bb4/.5 D5/.5 F5/1 G5/2 | E5/1.5 Db5/.5 C5/2',8)
    s.melody('ld',piano,a,4,.24,.1); s.melody('ld',vibes,b,12,.22,.15); s.melody('ld',piano,a,20,.22,.1); s.melody('ld',flute,[(t,m,d) for i,(t,m,d) in enumerate(a) if d>=1],20,.09,-.3,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,53)
        for q,d,g in ((0,1.6,1),(1.75,.7,.6),(2.5,1.4,.8)): [s.note('ep',ep,m,i*4+q+j*.02,d,.115*g,-.15) for j,m in enumerate(v)]
        r=bassn(c,32); [s.note('bs',finger,r+m,i*4+q,d,.36) for q,m,d in ((0,0,1.4),(1.75,7,.25),(2.5,0,.9),(3.5,12 if r<37 else 7,.4))]
        if i>=2: dr(s,kick,i,[0,1.75,2.5] if i%2 else [0,.75,2.5],.40,m=47,acc=[1,.6,.85]); dr(s,softsn,i,[1,3],.24); dr(s,softsn,i,[3.75] if i%4==3 else [],.08)
        if i>=4: dr(s,hat,i,[k/2 for k in range(8)]+[1.25,3.25],.055,pan=.2,acc=[.6,1]*4+[.4,.4])
    r=s.rng; cr=np.zeros((2,s.N)); k=r.integers(0,s.N,int(s.N/SR*9)); cr[:,k]=r.normal(0,1,(2,len(k)))*.12; cr=filt(cr,900,6000,1)+filt(r.normal(0,1,(2,s.N)),400,4000,1)*.0035; B_=s.bus; n=s.N; t=np.arange(n); w=(t+38*np.sin(2*pi*round(n/SR*.55)*t/n)+5*np.sin(2*pi*round(n/SR*6)*t/n))%n; j=w.astype(int); fr=w-j; mu=B_['ep']+B_['ld']+reverb(B_['ep']*.5+B_['ld'],1.6)*.3; mu=mu[:,j]*(1-fr)+mu[:,(j+1)%n]*fr       # tape wobble
    master(s,filt(mu,110,3800,1)+filt(B_['bs'],None,900)+filt(B_['dr'],None,7000,1)+cr,1.15,air=8500)
def future_funk():
    s=Song('future_funk',120,48); A='Fmaj9 G13 Em7 Am9'; B='Dm9 Em7 Fmaj9 G13'; [section(s,b*4,c) for b,c in enumerate((A,A,A,A,B,B,A,A,B,B,A,A))]
    a=mel('E5/.5 -/.25 E5/.25 D5/.5 C5/.5 A4/1 C5/1 | D5/.5 -/.25 D5/.25 B4/.5 G4/.5 A4/1 B4/1 | B4/.5 D5/.5 G5/1 E5/.5 D5/1.5 | C5/.5 E5/.5 B4/1 A4/2',4); b=mel('A5/1 F5/.5 E5/.5 D5/1 F5/1 | G5/1 E5/.5 D5/.5 B4/2 | A5/.5 G5/.5 E5/1 C5/2 | B4/.5 D5/.5 E5/1 D5/2',4)
    for k in (2,3,6,7,10): s.melody('ld',lead,a,k*4,.15,.1); s.melody('l2',ep,a,k*4,.10,-.3,12,chk=False)
    for k in (4,5,8,9): s.melody('ld',super_,b,k*4,.17); s.melody('l2',vibes,b,k*4,.10,.4,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,55)
        for q in S16('x..x..x. x.x..x..') if i%4<3 else S16('x..x..x. x.xxxx..'):
            for m in v: s.note('st',stab,m,i*4+q,.3,.085,.15 if i%2 else -.15); s.note('ep',ep,m+12,i*4+q,.3,.03)
        r=bassn(c,33)
        if i>=8: [s.note('bs',finger,r+(12 if k%2 else 0),i*4+k/2,.32,.30) for k in range(8)]
        else: s.note('bs',finger,r,i*4,2,.2)
        if i>=4: dr(s,kick2,i,[0,1,2,3],.42,m=50); dr(s,ohat,i,[.5,1.5,2.5,3.5],.055,pan=.1)
        if i>=8: dr(s,clap,i,[1,3],.17); dr(s,hat,i,[k/4 for k in range(16)],.04,pan=-.25,acc=[1,.4,.6,.5]*4)
        if i%8==7: dr(s,snare,i,[2,2.5,3,3.25,3.5,3.75],.12,acc=[.5,.6,.7,.8,.9,1])
    B_=s.bus; p=pump(s,1,.62)*1.0; p=np.where(np.arange(s.N)<16*s.b*SR,1,p); cut=curve(s,[(0,500),(7.8,3000),(8,9000),(24,9000),(26,900),(31.8,9000),(47,9000),(48,500)]); mu=sweep(chorus(B_['st'])+B_['ep'],cut)*p; ld=filt(B_['ld'],300,6500); master(s,mu+B_['bs']*p+B_['dr']+(ld+B_['l2'])*(.4+.6*p)+reverb(ld+B_['l2']+B_['st']*.35+B_['dr']*.2,1.5)*.24*p+echo(ld,s.b*.75,.36,4)*.3*p,1.25,low=-5)
def phonk_corrida():
    s=Song('phonk_corrida',144,48); A='F#m F#m D E'; B='Bm F#m D C#7'; [section(s,b*4,c) for b,c in enumerate((A,A,A,A,B,B,A,A,B,B,A,A))]
    a=mel('F#5/.5 F#5/.25 A5/.5 F#5/.25 E5/.5 C#5/.5 E5/.5 F#5/1 | F#5/.5 F#5/.25 A5/.5 F#5/.25 C#6/.5 B5/.5 A5/.5 F#5/1 | D5/.5 F#5/.25 A5/.5 F#5/.25 D5/.5 F#5/.5 A5/.5 B5/1 | B5/.5 G#5/.25 E5/.5 G#5/.25 B5/.5 G#5/.5 E5/.5 E5/1',4); b=mel('B5/.75 F#5/.75 D5/.5 F#5/.5 B5/.5 D6/1 | C#6/.75 A5/.75 F#5/.5 A5/.5 C#6/.5 A5/1 | A5/.75 F#5/.75 D5/.5 A5/.5 B5/.5 A5/1 | G#5/.75 F5/.75 C#5/.5 F5/.5 G#5/.5 B5/1',4)
    for k in range(12): s.melody('cb',cowbell,b if k in(4,5,8,9) else a,k*4,.20 if k!=6 else .12,.05,-12 if k%2 else 0)
    for k in (8,9,10,11): s.melody('ld',super_,b if k in (8,9) else a,k*4,.07,0,-12,chk=False)
    for i,o,l,c in each(s):
        r=bassn(c,26)
        for m in voice(c,50): s.note('pd',pad,m,i*4,4,.09)
        if i>=8 and i//4!=6:
            for q,d in ((0,1.2),(1.5,.45),(2.25,.7),(3.25,.6)): s.note('bs',b808,r+(12 if q==3.25 and i%2 else 0),i*4+q,d,.34)
        else: s.note('bs',b808,r,i*4,2.5,.22)
        if i>=4: dr(s,clap,i,[2] if i<8 else [1,3],.20); dr(s,hat,i,[k/2 for k in range(8)],.06,pan=.2)
        if i>=8 and i//4!=6: dr(s,kick2,i,[0,1.5,2.25,3.25] if i%2 else [0,1.5,2.25],.40,m=46); dr(s,snare,i,[1,3],.17); dr(s,hat,i,[k/4 for k in range(16)],.045,pan=-.2,acc=[.6,.4,1,.5]*4); 
        if i%4==3: dr(s,hat,i,[3+k/6 for k in range(6)],.07,pan=.3)
    B_=s.bus; p=pump(s,2,.35); bs=np.tanh(B_['bs']*2.2)/2; master(s,filt(B_['cb'],350,6000,1)+sweep(B_['pd'],curve(s,[(0,350),(8,1400),(16,800),(24,400),(31,2500),(48,350)]))*p+bs+B_['dr']+filt(B_['ld'],300,5000)*p+reverb(B_['cb']+B_['ld']+B_['dr']*.2,1.3)*.24+echo(B_['cb'],s.b*.75,.3,3)*.25,1.35,low=-6)
def eurobeat_turbo():
    s=Song('eurobeat_turbo',156,56); A='F G Em Am F G E7 Am'; B='Am F C G Am F G E7'; section(s,0,'F G Em Am F G E7 E7'); [section(s,b,c) for b,c in ((8,A),(16,B),(24,A),(32,B),(40,A),(48,A))]
    a=mel('C6/.75 A5/.75 F5/.5 C6/.5 D6/.5 C6/1 | B5/.75 G5/.75 D5/.5 B5/.5 C6/.5 B5/1 | G5/.75 B5/.75 E6/.5 D6/.5 B5/.5 G5/1 | A5/.5 C6/.5 E6/1 D6/.5 C6/.5 A5/1 | C6/.75 A5/.75 F5/.5 A5/.5 C6/.5 F6/1 | D6/.75 B5/.75 G5/.5 B5/.5 D6/.5 G6/1 | E6/1 D6/.5 B5/.5 G#5/1 B5/1 | A5/3 -/1',8); b=mel('E5/1 C5/.5 D5/.5 E5/2 | F5/1 E5/.5 C5/.5 A4/2 | G5/1 E5/.5 G5/.5 C6/2 | B5/1 A5/.5 G5/.5 D5/2 | E5/.5 A5/.5 C6/1 B5/.5 A5/1.5 | A5/1 F5/.5 A5/.5 C6/2 | B5/1 D6/1 G5/2 | G#5/1 B5/1 E6/2',8)
    for k in (8,24,40,48): s.melody('ld',super_,a,k,.15); 
    s.melody('l2',trumpet,a,48,.10,.2,-12,chk=False)
    for k in (16,32): s.melody('l2',lead,b,k,.19,.05)
    s.melody('l2',super_,b,32,.06,-.3,12,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,57); r=bassn(c,33)
        for k in range(8): s.note('bs',synbass,r+(12 if k%2 else 0),i*4+k/2,.38,.34); s.note('bs',synbass,r+12,i*4+k/2+.25,.18,.16)
        for q in (0,.75,1.5,2,2.75,3.5): [s.note('st',stab,m,i*4+q,.22,.06,.3 if m%2 else -.3) for m in v]
        for m in v: s.note('pd',pad,m+12,i*4,4,.035)
        if i%2==0 or i>=40: [s.note('ar',ep,v[k%len(v)]+12*(1+k//len(v)%2),i*4+k/4,.2,.035,.45 if k%2 else -.45) for k in range(16)]
        if i>=4: dr(s,kick2,i,[0,1,2,3],.42,m=52); dr(s,ohat,i,[.5,1.5,2.5,3.5],.06,pan=.12)
        if i>=8: dr(s,snare,i,[1,3],.20); dr(s,clap,i,[1,3],.12); dr(s,hat,i,[k/4 for k in range(16)],.035,pan=-.2)
        if i%8==7: dr(s,snare,i,[2+k/4 for k in range(8)],.15,acc=[.4+.08*k for k in range(8)])
    B_=s.bus; p=pump(s,1,.45); ld=filt(B_['ld'],300,8000); master(s,(filt(B_['st'],250,6500)+filt(B_['pd'],400,5000)+B_['ar'])*p+B_['bs']*p+B_['dr']+ld+filt(B_['l2'],250,6500)+reverb(ld+B_['l2']+B_['st']*.4+B_['dr']*.25,1.5)*.25+echo(ld+B_['l2'],s.b*.75,.34,4)*.3,1.3,low=-6)
def piano_noite():
    s=Song('piano_noite',66,28); A='Cmaj9 Am9 Fmaj9 Gsus Em7 Am9 Dm9 G13'; B='Fmaj9 Fm6 Em7 A7b9 Dm9 G13 Cmaj9 Gsus'; section(s,0,'Cmaj9 Am9 Fmaj9 Gsus'); [section(s,b,c) for b,c in ((4,A),(12,B),(20,A))]
    a=mel('E5/2 D5/1 G4/1 | C5/3 B4/1 | A4/1 C5/1 E5/2 | D5/3 -/1 | B4/1 D5/1 G5/2 | E5/2 C5/2 | F5/1 E5/1 A4/2 | B4/2 D5/1 -/1',8); b=mel('A5/2 G5/1 E5/1 | Ab5/1 F5/1 C5/2 | B4/1 D5/1 G5/2 | E5/1 C#5/1 Bb4/2 | A4/1 D5/1 F5/1 E5/1 | D5/2 B4/2 | E5/3 D5/1 | C5/2 D5/2',8)
    s.melody('pn',piano,a,4,.42,.12,leg=1.2); s.melody('pn',piano,b,12,.40,.12,leg=1.2); s.melody('pn',piano,a,20,.36,.12,leg=1.2); s.melody('fl',flute,[(t,m,d) for t,m,d in a if d>=2],20,.07,-.25,chk=False); s.melody('pn',piano,[(t+.5,m,.5) for t,m,d in a if d>=2],20,.12,.4,12,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,55); r=bassn(c,36); up=[r,r+7,r+12]+[m for m in v][:3]
        for k in range(8): m=[r,r+7,v[0],v[1],v[-1],v[1],v[0],r+7 if r+7<v[0] else v[2 % len(v)]][k]; s.note('pn',piano,m,i*4+k/2,1.6 if k else 3.2,.21 if k%4==0 else .13,-.3+.08*k,.010)
        for m in v: s.note('pd',pad,m,i*4,4.2,.05 if i<4 else .075)
        s.note('bs',upright,r,i*4,3.4,.13)
    B_=s.bus; master(s,filt(B_['pn'],50,7000,1)+filt(chorus(B_['pd']),200,1700)+B_['bs']+B_['fl']+reverb(B_['pn']+B_['pd']*.4+B_['fl'],2.8,.03,4000)*.38,.8,tgt=-17.0)
def jazz_cassino():
    s=Song('jazz_cassino',134,44,swing=.32); A='Gm9 C13 Fmaj9 Dm9 Gm9 C13 Am7 D7b9'; B='Bbmaj9 Eb13 Am7 D7b9 Gm9 C13 Fmaj9 C13'; section(s,0,'Gm9 C13 Am7 D7b9'); [section(s,b,c) for b,c in ((4,A),(12,A),(20,B),(28,A),(36,B))]
    a=mel('-/.5 D5/.5 F5/.5 A5/.5 G5/1 F5/1 | E5/.5 G5/.5 Bb4/1 A4/2 | -/.5 C5/.5 E5/.5 G5/.5 A5/1.5 G5/.5 | F5/1 E5/.5 D5/.5 A4/2 | Bb4/.5 D5/.5 F5/.5 A5/.5 Bb5/1 A5/1 | G5/.5 E5/.5 D5/.5 Bb4/.5 C5/2 | -/.5 E5/.5 G5/.5 E5/.5 C5/1 G4/1 | F#4/.5 A4/.5 C5/.5 Eb5/.5 D5/2',8); b=mel('D5/1.5 F5/.5 A5/2 | G5/.5 F5/.5 Db5/.5 C5/.5 Bb4/2 | C5/1.5 E5/.5 G5/2 | F#5/.5 Eb5/.5 C5/.5 A4/.5 F#4/2 | G4/.5 Bb4/.5 D5/.5 F5/.5 A5/2 | Bb5/.5 A5/.5 G5/.5 E5/.5 D5/2 | C5/1 A4/1 G4/.5 A4/1.5 | -/4',8)
    solo=mel('Bb5/.5 A5/.5 G5/.5 F5/.5 D5/.5 F5/.5 A4/1 | Bb4/.5 D5/.5 E5/.5 G5/.5 A5/1 -/1 | G5/.5 E5/.5 C5/.5 A4/.5 C5/.5 E5/.5 G5/1 | F5/.5 A5/.5 C6/1 A5/.5 F5/.5 E5/1 | D5/.5 Bb4/.5 G4/.5 Bb4/.5 D5/.5 F5/.5 A5/1 | G5/1 E5/.5 C5/.5 Bb4/2 | C5/.5 E5/.5 G5/.5 A5/.5 G5/.5 E5/.5 C5/1 | Eb5/.5 C5/.5 A4/.5 F#4/.5 A4/2',8)
    s.melody('ld',trumpet,a,4,.25,.1); s.melody('ld',vibes,a,12,.27,-.15); s.melody('ld',trumpet,b,20,.25,.1); s.melody('ld',piano,solo,28,.30,-.2); s.melody('ld',trumpet,b,36,.23,.1); s.melody('ld',vibes,b,36,.10,.35,12,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,55); n=[(k-53)%12 for k in chord(c)[1]]; r=bassn(c,33); nx=s.form[(i+1)%s.bars]; q=chord(c)[1]; w=[r,r+(q[1]-r)%12,r+(q[2]-r)%12,bassn(nx,33)+(1 if i%2 else -1)]
        for k,m in enumerate(w): s.note('bs',upright,m,i*4+k,.92,.36 if k%2==0 else .31)
        for t in ((1.5,3) if i%3==0 else (0,2.5) if i%3==1 else (.5,1.5,3.5)): [s.note('pn',piano,m,i*4+t,.35,.105,.3) for m in v]
        dr(s,ride,i,[0,1,1.5,2,3,3.5],.055,pan=.3,acc=[.8,1,.6,.8,1,.6]); dr(s,hat,i,[1,3],.08,pan=-.25); dr(s,brush,i,[0,1,2,3],.05,acc=[.6,1,.6,1]); dr(s,kick,i,[0,2],.12,m=52)
        if i%4==3: dr(s,softsn,i,[2.5,3.5],.09)
    B_=s.bus; master(s,B_['bs']+filt(B_['pn'],150,7000)+B_['dr']+B_['ld']+reverb(B_['pn']+B_['ld']+B_['dr']*.5,1.2)*.25)
def forro_radio():
    s=Song('forro_radio',112,40); A='G7 G7 C G7 F C Dm7 G7'; B='C G7 Dm7 G7 C F G7 C'; [section(s,b,c) for b,c in ((0,A),(8,A),(16,B),(24,A),(32,B))]
    a=mel('B4/.5 D5/.5 E5/.5 D5/.5 F5/.5 D5/.5 B4/1 | G4/.5 B4/.5 D5/.5 B4/.5 G4/2 | E5/.5 G5/.5 E5/.5 C5/.5 D5/.5 E5/.5 C5/1 | B4/.5 D5/.5 B4/.5 A4/.5 G4/2 | F5/.5 A5/.5 F5/.5 C5/.5 A4/1 C5/1 | E5/.5 D5/.5 C5/.5 G4/.5 E5/2 | F5/.5 E5/.5 D5/.5 C5/.5 A4/1 D5/1 | B4/.5 A4/.5 F4/.5 B4/.5 G4/2',8); b=mel('G5/1 E5/.5 C5/.5 E5/1 G5/1 | F5/1 D5/.5 B4/.5 D5/2 | A4/.5 D5/.5 F5/1 E5/.5 D5/1.5 | B4/.5 D5/.5 F5/.5 D5/.5 B4/2 | E5/.5 G5/.5 C6/1 G5/.5 E5/1.5 | A5/.5 G5/.5 F5/.5 E5/.5 C5/2 | D5/.5 F5/.5 B4/.5 D5/.5 G4/1 B4/1 | C5/3 -/1',8)
    s.melody('ld',sanfona,a,8,.25,.05,leg=.85); s.melody('ld',sanfona,b,16,.25,.05,leg=.9); s.melody('ld',flute,a,24,.24,.1,12,leg=.9); s.melody('ld',sanfona,b,32,.25,.05,leg=.9); s.melody('ld',flute,b,32,.10,-.3,12,chk=False); s.melody('ld',sanfona,a,0,.17,.05,leg=.7)
    for i,o,l,c in each(s):
        v=voice(c,54); r=bassn(c,33); f=r+7 if r<38 else r-5
        for q in (.5,1.5,2.5,3.5): [s.note('gt',nylon,m,i*4+q,.3,.12,-.35) for m in v]
        for q,m,d in ((0,r,.7),(.75,r,.25),(1.5,f,.5),(2,r,.7),(2.75,f,.25),(3.5,f,.5)): s.note('bs',finger,m,i*4+q,d,.30)
        dr(s,surdo,i,[0,.75,2,2.75],.38,m=66,acc=[1,.7,1,.7]); dr(s,rim,i,[1.5,3.5],.09); dr(s,tri,i,[k/4 for k in range(16) if k%4!=2],.028,pan=.35,acc=[.7,.5,.6]*4); [s.note('dr',tri,60,i*4+k+.5,.5,.034,.35) for k in range(4)]; dr(s,shaker,i,[k/4 for k in range(16)],.03,pan=-.3,acc=[1,.4,.7,.4]*4)
    B_=s.bus; master(s,filt(B_['gt'],150,6000)+B_['bs']+B_['dr']+filt(B_['ld'],200,6500)+reverb(B_['ld']+B_['gt']*.5+B_['dr']*.4,1.1)*.2,1.1)
def praia_dub():
    s=Song('praia_dub',148,44); A='C C Am Am F F G G'; B='Dm7 Dm7 Em7 Em7 F F G G'; section(s,0,'C C F G'); [section(s,b,c) for b,c in ((4,A),(12,A),(20,B),(28,A),(36,B))]
    a=mel('E5/1 G5/1 E5/.5 D5/.5 C5/1 | -/1 G4/1 C5/1 D5/1 | E5/1.5 D5/.5 C5/2 | A4/2 -/2 | A4/1 C5/1 F5/1 E5/.5 C5/.5 | D5/.5 C5/1.5 A4/2 | B4/1 D5/1 G5/2 | F5/.5 D5/.5 B4/1 -/2',8); b=mel('F5/2 E5/1 D5/1 | A4/3 -/1 | G5/2 E5/1 D5/1 | B4/3 -/1 | A5/1 G5/.5 F5/.5 C5/2 | F5/1 A5/1 C6/2 | B5/1 G5/1 D5/2 | G5/3 -/1',8)
    s.melody('ld',pan_,a,4,.30,.15); s.melody('ld',flute,a,12,.22,.05); s.melody('ld',pan_,b,20,.30,.15); s.melody('ld',pan_,a,28,.22,.15); s.melody('ld',flute,a,28,.10,-.2,12,chk=False); s.melody('ld',flute,b,36,.20,.05); s.melody('ld',pan_,[(t,m,d) for t,m,d in b if d>=2],36,.16,.35,12,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,57); r=bassn(c,31)
        for q in (1,3): [s.note('gt',nylon,m,i*4+q,.22,.13,-.3) for m in v]; [s.note('og',organ,m,i*4+q,.2,.055,.3) for m in v]
        for q in (.5,1.5,2.5,3.5): [s.note('og',organ,m-12,i*4+q,.2,.03,.3) for m in v]
        for q,m,d in (((0,0,.9),(1,4 if 'm' not in c else 3,.45),(1.5,7,.9),(3,12,.8)) if i%2==0 else ((0,0,1.4),(2,7,.45),(2.5,4 if 'm' not in c else 3,.9))): s.note('bs',finger,r+m,i*4+q,d,.40)
        if i>=2: dr(s,kick,i,[2],.42,m=50); dr(s,rim,i,[2],.13); dr(s,hat,i,[0,1,1.5,2,3,3.5],.06,pan=.2,acc=[.7,1,.5,.7,1,.5])
        if i%8==7: dr(s,tamb,i,[2.5,3,3.25,3.5],.10,pan=-.3)
    B_=s.bus; gt=filt(B_['gt'],250,5000); master(s,gt+filt(B_['og'],None,3000)+filt(B_['bs'],None,1200)*1.05+B_['dr']+B_['ld']+reverb(B_['ld']+gt*.6+B_['dr']*.4,1.8)*.25+echo(gt+B_['ld']*.5+B_['dr']*.15,s.b*1.5,.45,5)*.35)
ALL=[bossa_tarde,samba_lounge,city_pop,lofi_oficina,future_funk,phonk_corrida,eurobeat_turbo,piano_noite,jazz_cassino,forro_radio,praia_dub]
if __name__=='__main__':
    w=[f.__name__ for f in ALL if len(sys.argv)<2 or f.__name__ in sys.argv[1:]]
    if len(w)>1:        # one process per song, at most six at once
        ps=[]; 
        for n in w:
            while sum(p.poll() is None for p in ps)>=6: import time; time.sleep(.1)
            ps.append(subprocess.Popen([sys.executable,os.path.abspath(__file__),n],env=dict(os.environ,OMP_NUM_THREADS='1',OPENBLAS_NUM_THREADS='1')))
        sys.exit(max(p.wait() for p in ps))
    else: globals()[w[0]]()
