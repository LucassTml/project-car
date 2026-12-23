"""Synthesises the menu tune (lo-fi bossa) and saves Assets/Resources/Audio/menu.ogg"""
import numpy as np,subprocess,os,wave
SR=44100; rng=np.random.default_rng(3); BPM=84; b=60/BPM; bars=16; N=int(bars*4*b*SR); L=np.zeros(N+SR*4); R=np.zeros(N+SR*4)
f=lambda m:440*2**((m-69)/12)
def add(x,t,pan=0,g=1): i=int(t*SR); n=min(len(x),len(L)-i); L[i:i+n]+=x[:n]*g*np.sqrt((1-pan)/2); R[i:i+n]+=x[:n]*g*np.sqrt((1+pan)/2)
def pluck(m,d,bright=.5):
    # Karplus-Strong nylon string
    n=int(SR/f(m)); buf=rng.uniform(-1,1,n); 
    for _ in range(int(3+(1-bright)*8)): buf=(buf+np.roll(buf,1))/2
    T=int(d*SR); out=np.empty(T); k=0; dec=.996-.0006*max(0,m-55)/12
    reps=T//n+1; cur=buf
    o=[]
    for _ in range(reps): o.append(cur); cur=dec*(.5*cur+.5*np.roll(cur,1))
    out=np.concatenate(o)[:T]; e=np.ones(T); r=int(.05*SR); e[-r:]=np.linspace(1,0,r); return out*e/ (np.abs(out[:SR//10]).max()+1e-6)
def ep(m,d,v=1):
    t=np.arange(int(d*SR))/SR; a=np.minimum(1,t/.006)*np.exp(-t*1.5); x=np.sin(2*np.pi*f(m)*t+1.1*np.exp(-t*5)*np.sin(2*np.pi*f(m)*2*t))+.18*np.exp(-t*9)*np.sin(2*np.pi*f(m)*7*t); r=int(.08*SR); x*=a; x[-r:]*=np.linspace(1,0,r); return x*v
def bass(m,d): t=np.arange(int(d*SR))/SR; x=np.sin(2*np.pi*f(m)*t)+.35*np.sin(4*np.pi*f(m)*t)*np.exp(-t*5); return x*np.minimum(1,t/.01)*np.exp(-t*1.8)*np.minimum(1,(d-t)/.04)
def shaker(d=.07): n=int(d*SR); x=rng.normal(0,1,n); x=np.diff(x,prepend=0); x=np.diff(x,prepend=0); return x*np.hanning(n)*.12
def rim(): n=int(.05*SR); t=np.arange(n)/SR; return (np.sin(2*np.pi*1700*t)+np.sin(2*np.pi*2350*t)*.6)*np.exp(-t*90)
def kick(): n=int(.25*SR); t=np.arange(n)/SR; return np.sin(2*np.pi*(48*t+18*(1-np.exp(-t*30))/30*4))*np.exp(-t*12)
# Fmaj9 | Em7 A7 | Dm9 | G13 | Fmaj9 Bb13 | Am9 D9 | Dm9 G7 | Cmaj9
Ch=[([53,57,60,64,67],41),([52,55,59,62,66],40),([50,57,60,65,64],38),([53,59,64,65,69],43),([53,57,60,64,67],41),([55,59,60,64,69],45),([50,57,60,65,64],38),([52,55,59,62,67],36)]
A=[(0,76),(1.5,72),(2,74),(3,72),(4,71),(5.5,69),(6,67),(8,69),(9.5,72),(10,76),(11,74),(12,71),(14,67),(16,69),(17,72),(17.5,76),(18,79),(19.5,77),(20,76),(22,72),(24,74),(25.5,72),(26,69),(27,65),(28,67),(30,64)]
pat=[(0,1),(1.5,.8),(2,.9),(3.5,.85)]; pat2=[(0,1),(1,.7),(2.5,.9),(3,.8)]
for bar in range(bars):
    c,bn=Ch[bar%8]; t0=bar*4*b
    for i,(q,v) in enumerate(pat if bar%2==0 else pat2):
        for j,m in enumerate(c[1:]): add(pluck(m+12 if m<54 else m,1.6,.42),t0+q*b+j*.007+rng.uniform(0,.006),-.35,.13*v)
    for q,m in ((0,bn),(1.5,bn+7),(2,bn),(3.5,bn+7 if bn<41 else bn-5)): add(bass(m,.9*b),t0+q*b,0,.33)
    for m in c: add(ep(m+12,3.8*b,.9),t0+.01,.3,.028)
    for e in range(8): add(shaker(),t0+e*b/2+(.03 if e%2 else 0),.25,.5 if e%2 else .32)
    for q in ((0,1.5,3) if bar%2==0 else (1,2.5)): add(rim(),t0+q*b,-.1,.05)
    for q in (0,1.5,2,3.5): add(kick(),t0+q*b,0,.22 if q in(0,2) else .13)
for k in range(2):
    for i,(q,m) in enumerate(A):
        d=((A[i+1][0] if i+1<len(A) else 32)-q)*b; x=ep(m,max(.5,d*1.05),1); t=np.arange(len(x))/SR; add(x,(k*32+q)*b+.012,.12,.13 if k==0 else .11)
        if k==1 and i%3==0: add(ep(m+4,max(.5,d),.6),(32+q)*b+.02,-.2,.06)
S=np.stack([L,R],1); S[:len(S)-N]+=S[N:]*1.0; S=S[:N]           # wrap the tails so the loop is seamless
def rev(x):
    out=x.copy()
    for d,g in ((.0297,.32),(.0371,.3),(.0411,.28),(.0437,.26)): n=int(d*SR); y=x.copy(); acc=x.copy(); 
    y=np.zeros_like(x)
    for d,g in ((.031,.22),(.047,.18),(.071,.14),(.103,.1),(.149,.07),(.211,.05)): y+=np.roll(x,int(d*SR),0)*g
    k=np.ones(24)/24; y=np.stack([np.convolve(y[:,c],k,'same') for c in (1,0)],1); return x+y
S=rev(S); k=np.ones(5)/5; S=np.stack([np.convolve(S[:,c],k,'same') for c in (0,1)],1); S=np.tanh(S/np.abs(S).max()*1.5)*.72
o=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Assets/Resources/Audio'); os.makedirs(o,exist_ok=True); w=os.path.join(o,'menu.wav'); h=wave.open(w,'wb'); h.setnchannels(2); h.setsampwidth(2); h.setframerate(SR); h.writeframes((S*32767).astype('<i2').tobytes()); h.close()
subprocess.run(['ffmpeg','-v','error','-y','-i',w,'-c:a','libvorbis','-q:a','5',os.path.join(o,'menu.ogg')]); os.remove(w); print(N/SR,'s rms',np.sqrt((S**2).mean()))
