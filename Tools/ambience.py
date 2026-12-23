"""Background noise of places, synthesised on a circle (no seam): python Tools/ambience.py [name ...]  ->  Assets/Resources/Audio/amb/<name>.ogg  (stereo, 32 kHz) """
import numpy as np,subprocess,os,sys
SR=32000; pi=np.pi; OUT=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Assets','Resources','Audio','amb'); rng=np.random.default_rng(77)
def T(d): return np.arange(int(d*SR))/SR
def filt(x,lo=None,hi=None,sl=2):
    X=np.fft.rfft(x,axis=-1); f=np.fft.rfftfreq(x.shape[-1],1/SR)+1e-3; m=np.ones(len(f))
    if lo: m/=1+(lo/f)**(2*sl)
    if hi: m/=1+(f/hi)**(2*sl)
    return np.fft.irfft(X*np.sqrt(m),x.shape[-1],axis=-1)
def nz(N,lo,hi,sl=2,ch=2): x=filt(rng.normal(0,1,(ch,N)),lo,hi,sl); return x/np.sqrt((x**2).mean())
def pink(N,lo,hi): X=np.fft.rfft(rng.normal(0,1,(2,N))); f=np.fft.rfftfreq(N,1/SR)+1; x=filt(np.fft.irfft(X/np.sqrt(f),N),lo,hi,1); return x/np.sqrt((x**2).mean())
def slow(N,rate,lo=.3,hi=1): x=nz(N,None,rate,2,1)[0]; x=(x-x.min())/(x.max()-x.min()); return lo+(hi-lo)*x
def put(b,x,at,g=1,pan=0): i=(int(at)+np.arange(len(x)))%b.shape[1]; np.add.at(b[0],i,x*g*np.sqrt((1-pan)/2)); np.add.at(b[1],i,x*g*np.sqrt((1+pan)/2))
def rev(x,sec=1.6,hi=3500,g=.4):
    N=x.shape[1]; n=min(N,int(sec*SR)); r=np.random.default_rng(3); o=[]
    for c in (0,1): h=np.zeros(N); h[:n]=r.normal(0,1,n)*np.exp(-np.arange(n)/SR*6/sec); h=filt(h,250,hi,1); h/=np.sqrt((h**2).sum()); o.append(np.fft.irfft(np.fft.rfft(x[c])*np.fft.rfft(h),N))
    return x+g*np.array(o)
def tone(f,e,h=.12): p=2*pi*np.cumsum(f)/SR; return (np.sin(p)+h*np.sin(2*p))*e
def save(n,x,db,pk=.7):
    x=x-x.mean(1,keepdims=True); X=np.abs(np.fft.rfft(x.mean(0)))**2; f=np.fft.rfftfreq(x.shape[1],1/SR); y=filt(x,60,None,1); y=y+.55*filt(y,1800,None,1); x=x*10**(db/20)/np.sqrt((y**2).mean()); a=np.abs(x); x=np.where(a>pk*.7,np.sign(x)*(pk*.7+pk*.3*np.tanh((a-pk*.7)/(pk*.3))),x); os.makedirs(OUT,exist_ok=True); p=os.path.join(OUT,n+'.ogg')
    subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac','2','-i','-','-c:a','libvorbis','-q:a','2.5',p],input=x.T.astype('<f4').tobytes()); print('%-11s %4.0fs loud %.0f pk %.2f seam %.2f centroid %5.0f >5k %4.1f%% stereo %.2f %dkB'%(n,x.shape[1]/SR,db,np.abs(x).max(),abs(x[0,0]-x[0,-1])/np.percentile(np.abs(np.diff(x[0])),99.5),(X*f).sum()/X.sum(),100*X[f>5000].sum()/X.sum(),1-np.sqrt((x.mean(0)**2).mean()/(x**2).mean()),os.path.getsize(p)//1024),flush=True)
def day():      # bem-te-vi, sabia, rolinha and sparrows, near and far, over soft air
    N=30*SR; near=np.zeros((2,N)); far=np.zeros((2,N))
    def btv(p):
        for d,a,b,at in ((.10,2300,3000,0),(.09,2700,3000,.15),(.38,3500,2350,.29)): t=T(d); yield at,tone((a+(b-a)*(t/d)**.8)*p,np.sin(pi*t/d)**.6*.9,.25)
    for at,p,pan,b,g in ((2.1,1,-.6,near,.5),(3.6,1,-.6,near,.45),(12.4,.96,.7,far,.5),(14.0,.96,.7,far,.45),(22.8,1.03,.2,far,.6)):
        for o,x in btv(p): put(b,x,(at+o)*SR,g,pan)
    for at,pan in ((6.2,.5),(17.3,-.4),(26.0,.35)):       # sabia: slow, fluty, wandering phrase
        q=at
        for k in range(7): d=rng.uniform(.14,.3); t=T(d); f=rng.uniform(1700,2700); g=rng.uniform(-350,500); put(far,tone(f+g*np.sin(pi*t/d*rng.uniform(.5,1.2))+45*np.sin(2*pi*22*t),np.sin(pi*t/d)**.7,.08),q*SR,.55,pan); q+=d+rng.uniform(.03,.14)
    for at,pan in ((9.0,-.8),(10.9,-.8),(20.1,.8)):       # rolinha: low coo in twos
        for k in range(4): t=T(.17); put(far,tone(560+35*np.sin(pi*t/.17),np.sin(pi*t/.17),.05),(at+k*.36)*SR,.45,pan)
    for g in range(9):                                      # sparrows
        at=rng.uniform(0,30); pan=rng.uniform(-.9,.9); 
        for k in range(rng.integers(3,9)): d=rng.uniform(.035,.07); t=T(d); f=rng.uniform(3600,4700); put(near if g%3==0 else far,tone(f*(1-.22*t/d)+260*np.sin(2*pi*70*t),np.sin(pi*t/d),.1),at*SR,rng.uniform(.10,.22),pan); at+=rng.uniform(.09,.3)
    b=filt(near,1000,6500)+filt(rev(far,1.8,3600,.8),350,4200,1)*.6; save('dia',b+pink(N,150,2200)*.018,-30)
def night():
    N=24*SR; b=np.zeros((2,N)); t=np.arange(N)/SR
    for f,r,duty,pan,g in ((4150,15,.45,-.7,.5),(4420,13,.5,.55,.42),(3780,18,.4,.1,.3),(4700,21,.4,-.2,.16)): 
        f=round(f*24)/24; pr=np.clip(np.sin(2*pi*r*t)*2.2+duty,0,1); per=[1.5,2,1.2,3][int(r)%4]; ph=np.clip(np.sin(2*pi*t/per+r)*3+1.1,0,1); x=np.sin(2*pi*f*t+.5*np.sin(2*pi*r*t))*pr*ph*slow(N,.2,.5,1); put(b,x,0,g,pan)
    for k in range(26):                                     # little tree frogs: soft hollow toc
        q=T(.09); f=rng.choice([1020,1180,1340]); put(b,np.sin(2*pi*f*q*(1+.05*np.exp(-q*50)))*np.exp(-q*48)*np.minimum(1,q*500),rng.uniform(0,24)*SR,rng.uniform(.25,.6),rng.uniform(-.9,.9))
    for at in (7.3,19.0): 
        for k in range(3): q=T(.3); put(b,tone(330-18*q/.3+4*np.sin(2*pi*6*q),np.sin(pi*q/.3)**1.2,.1),(at+k*.55+(.25 if k else 0))*SR,.3,.75)      # owl far away
    save('noite',filt(rev(b,1.5,3800,.35),250,5200,1)+pink(N,120,900)*.03,-32)
def wind():
    N=26*SR; x=sum(nz(N,lo,hi,1)*slow(N,.35,.1,1)**1.5*g for lo,hi,g in ((90,300,1),(260,700,.8),(600,1500,.38),(1400,3200,.14))); save('vento',x*slow(N,.12,.5,1),-29)
def sea():
    N=32*SR; b=pink(N,60,500)*.22
    for k in range(5):
        L=int(11*SR); t=np.arange(L)/SR; pan=rng.uniform(-.5,.5); at=k*6.4*SR+rng.uniform(-.7,.7)*SR; up=np.exp(-((t-4.1)/1.5)**2); br=np.where(t<4.4,np.exp(-((t-4.4)/.55)**2),np.exp(-(t-4.4)/1.7)); fo=np.where(t<5,np.exp(-((t-5)/.8)**2),np.exp(-(t-5)/2.6))
        for lo,hi,e,g in ((90,420,up,.9),(300,1500,br,.8),(1500,5200,fo,.26)): put(b,nz(L,lo,hi,1,1)[0]*e,at,g*rng.uniform(.8,1.1),pan); put(b,nz(L,lo,hi,1,1)[0]*e,at,g*.5,-pan)
    save('mar',b,-26)
def city():
    N=30*SR; b=pink(N,45,420)*.8*slow(N,.15,.7,1)+pink(N,400,1600)*.10
    for k in range(6):      # cars passing a few blocks away
        d=rng.uniform(4.5,8); t=T(d); e=np.sin(pi*t/d)**3; x=(nz(len(t),110,650,1,1)[0]*.8+np.sin(2*pi*np.cumsum(rng.uniform(58,85)*(1.06-.1*t/d))/SR)*.5)*e; p=rng.choice([-1,1]); at=k*5*SR+rng.uniform(0,2)*SR; put(b,x*(.5+.5*t/d),at,.8,p*.8); put(b,x*(1-.5*t/d),at,.8,-p*.8)
    for at,f,pan in ((8.2,392,.6),(8.5,392,.6),(23.4,440,-.7)): t=T(.16); put(b,filt((np.sin(2*pi*f*t)+np.sin(2*pi*f*1.26*t))*np.minimum(1,t*80)*np.minimum(1,(.16-t)*50),None,1400,1),at*SR,.16,pan)
    for k in range(7): q=T(.12); put(b,np.sin(2*pi*620*q)*np.exp(-q*50),(14+k*.52)*SR,.10,.4)     # somebody hammering far away
    save('cidade',rev(b,1.2,1800,.3),-31)
V=np.array([(730,1200,2500),(430,2050,2600),(290,2200,3000),(480,900,2450),(330,800,2300),(600,1750,2500)])
def babble(N,voices,rate=4.6,seed=1):
    r=np.random.default_rng(seed); b=np.zeros((2,N))
    for v in range(voices):
        f0=r.uniform(105,150) if v%2 else r.uniform(185,250); pan=r.uniform(-.9,.9); g=r.uniform(.3,1); at=r.uniform(0,4)*SR; sc=1 if v%2 else 1.16
        while at<N:
            ph=int(r.integers(4,11)); a=V[r.integers(6)]
            for k in range(ph):
                d=r.uniform(.10,.25); t=T(d); c=V[r.integers(6)]; u=(t/d); f=f0*(1.12-.22*k/ph+.05*np.sin(pi*u)); p=2*pi*np.cumsum(f)/SR; x=np.zeros(len(t)); F=(a[:,None]*(1-u)+c[:,None]*u)*sc
                for h in range(1,int(2800/f0)): w=h*f; x+=np.sin(h*p)/h**.7*sum(q/(1+((w-F[i])/(70+30*i))**2) for i,q in enumerate((1,.55,.25)))
                put(b,x*np.sin(pi*u)**.55,at,g,pan); at+=(d*r.uniform(.8,1.15))*SR; a=c
            at+=r.uniform(.4,2.6)*SR
    return b/np.sqrt((b**2).mean())
def casino():
    N=24*SR; b=rev(babble(N,14),1.1,2600,.9); b=filt(b,180,2600,1); b/=np.sqrt((b**2).mean())
    for k in range(16): q=T(.35); f=rng.uniform(2300,3400); put(b,(np.sin(2*pi*f*q)+.5*np.sin(2*pi*f*1.52*q))*np.exp(-q*rng.uniform(16,30)),rng.uniform(0,24)*SR,.35,rng.uniform(-.9,.9))
    sc=[523,587,659,784,880,1047]     # happy machines on the other side of the room
    for at,pan in ((3,.8),(11.5,-.8),(18.7,.6)):
        for k in range(7): q=T(.16); put(b,np.sin(2*pi*sc[rng.integers(6)]*2*q)*np.exp(-q*18),(at+k*.11)*SR,.22,pan)
    save('cassino',rev(b,.8,2600,.25),-29)
def crowd():
    N=20*SR; b=filt(rev(babble(N,18,seed=5),1.6,2600,1),200,2600,1); b/=np.sqrt((b**2).mean()); b=b*slow(N,.4,.6,1)
    for at in (5,14): L=int(3.2*SR); t=np.arange(L)/SR; e=np.sin(pi*t/3.2)**1.5; put(b,nz(L,500,2300,1,1)[0]*e,at*SR,.8,.4); put(b,nz(L,500,2300,1,1)[0]*e,at*SR,.8,-.4)
    save('torcida',b,-28)
def woods():
    N=26*SR; t=np.arange(N)/SR; b=np.zeros((2,N))
    for f,pan,g,p in ((3900,-.6,.35,2),(4350,.6,.28,3),(3600,.1,.2,1)): am=np.clip(.5+.5*np.sin(2*pi*p*t/26+f),0,1)**2; x=(nz(N,f-160,f+160,4,1)[0]*.7+np.sin(2*pi*round(f*26)/26*t+2*np.sin(2*pi*95*t))*.5)*(.7+.3*np.sin(2*pi*(28+p)*t))*am; put(b,x,0,g,pan)
    far=np.zeros((2,N))
    for at,pan in ((3.5,.7),(9.8,-.5),(16.2,.3),(22.4,-.8)):
        for k in range(5): d=.22; q=T(d); put(far,tone(1250+130*k*(1 if at>9 else -1)+300*np.sin(pi*q/d),np.sin(pi*q/d),.06),(at+k*.33)*SR,.6,pan)
    save('mata',filt(b,1500,5200,1)*.5+rev(far,2.4,3000,1)*.35+pink(N,160,1500)*.10*slow(N,.2),-31)
def rain():
    N=16*SR; b=nz(N,500,5200,1)*.55+pink(N,120,900)*.35
    for k in range(1500): q=T(.02); put(b,np.sin(2*pi*rng.uniform(900,3200)*q)*np.exp(-q*260),rng.uniform(0,16)*SR,rng.uniform(.3,1.5),rng.uniform(-1,1))
    save('chuva',b,-24)
def shop():
    N=20*SR; t=np.arange(N)/SR; b=pink(N,60,700)*.5; h=sum(np.sin(2*pi*f*t+i)*g for i,(f,g) in enumerate(((60,.5),(120,.45),(180,.12),(240,.1)))); b+=h*.35; fan=nz(N,160,900,1)*(.75+.25*np.sin(2*pi*7*t))*.5; b=b+fan
    for at in (4.1,12.6,16.9): q=T(.5); put(b,(np.sin(2*pi*1450*q)*np.exp(-q*18)+.6*np.sin(2*pi*2230*q)*np.exp(-q*26)),at*SR,.35,rng.uniform(-.7,.7))
    save('oficina',rev(b,1,2200,.3),-34)
A=[day,night,wind,sea,city,casino,crowd,woods,rain,shop]
for f in A:
    if len(sys.argv)<2 or f.__name__ in sys.argv[1:]: f()
