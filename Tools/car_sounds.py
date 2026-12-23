"""Sounds that tell the player what is wrong with a car, plus keys, handbrake, old-PC and money sounds.
  python Tools/car_sounds.py <folder with the CC0 packs, see audio_bank.py>
one-shots -> Assets/Resources/Audio/sfx/<name>_<n>.ogg      seamless loops -> Assets/Resources/Audio/loops/<name>.wav
Every loop is written on a circle (events and noise wrap around), so there is no seam. The report at the end checks peak, loudness, seam and how different the loops are from each other."""
import sys,os,glob,subprocess,wave
import numpy as np
S=sys.argv[1]; R=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Assets','Resources','Audio'); rng=np.random.default_rng(21); SR=32000; HR=44100; pi=np.pi
def load(n,sr=HR):
    p=[p for p in glob.glob(os.path.join(S,'**',n),recursive=True)]; assert p,n
    x=np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',p[0],'-f','f32le','-ac','1','-ar',str(sr),'-'],capture_output=True).stdout,'<f4').astype(float); a=np.abs(x); k=np.where(a>a.max()*.02)[0]; x=x[k[0]:k[-1]]; return x/a.max()
def filt(x,lo=None,hi=None,sr=HR,sl=2):
    n=len(x); X=np.fft.rfft(x,2*n); f=np.fft.rfftfreq(2*n,1/sr)+1e-3; m=np.ones(len(f))
    if lo: m/=1+(lo/f)**(2*sl)
    if hi: m/=1+(f/hi)**(2*sl)
    return np.fft.irfft(X*m,2*n)[:n]
def cfilt(x,lo=None,hi=None,sr=SR,sl=2):    # same on a circle
    X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/sr)+1e-3; m=np.ones(len(f))
    if lo: m/=1+(lo/f)**(2*sl)
    if hi: m/=1+(f/hi)**(2*sl)
    return np.fft.irfft(X*m,len(x))
def noise(N,lo,hi,sr=SR,sl=2):              # circular noise band, rms 1
    x=cfilt(rng.normal(0,1,N),lo,hi,sr,sl); return x/np.sqrt((x**2).mean())
def env(N,rate,sr=SR,lo=0): x=noise(N,None,rate,sr); return np.clip(1+.5*x,lo,3)
def modes(fr,dec,amp,d,sr=SR,bend=0):       # struck metal: a few ringing partials with a short noisy hit
    t=np.arange(int(d*sr))/sr; x=sum(a*np.sin(2*pi*f*t*(1+bend*np.exp(-t*60))+rng.random()*6)*np.exp(-t*k) for f,k,a in zip(fr,dec,amp)); return x*np.minimum(1,t*2500)
def click(d=.004,sr=SR): n=int(d*sr); return rng.normal(0,1,n)*np.exp(-np.arange(n)/n*4)
def put(b,x,at,g=1,wrap=True):
    i=np.arange(len(x))+int(at)
    if wrap: np.add.at(b,i%len(b),x*g)
    else: i=i[i<len(b)]; b[i]+=x[:len(i)]*g
def add(*l):
    n=max(len(x) for x in l); o=np.zeros(n)
    for x in l: o[:len(x)]+=x
    return o
def wloud(x,sr):
    # K-weighting like loudness of the loudest 400 ms (or everything when shorter)
    X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/sr)+1e-3; m=1/np.sqrt(1+(45/f)**4)*(1+.58*(f/1500)**2/(1+(f/1500)**2)); y=np.fft.irfft(X*m,len(x)); w=min(len(y),int(.4*sr)); c=np.concatenate([[0],np.cumsum(y*y)]); return 10*np.log10((c[w:]-c[:-w]).max()/w+1e-12)-.7
def soft(x,pk): m=np.abs(x).max(); return x if m<=pk else np.tanh(x/pk*1.0)*pk if m<pk*1.6 else np.tanh(x/pk*.8)/np.tanh(.8*m/pk)*pk
LO=[]; ON=[]
def loop(name,x,db,pk=.7):
    x=x-x.mean(); x*=10**((db-wloud(x,SR))/20); x=soft(x,pk); d=os.path.join(R,'loops'); os.makedirs(d,exist_ok=True); w=wave.open(os.path.join(d,name+'.wav'),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype('<i2').tobytes()); w.close(); LO.append((name,x))
def shot(name,i,x,db,pk=.7,maxlen=4,fade=.03):
    x=x[:int(maxlen*HR)].copy(); f=int(.002*HR); x[:f]*=np.linspace(0,1,f); g=min(len(x)//3,int(fade*HR)); x[-g:]*=np.linspace(1,0,g)**1.5; x*=10**((db-wloud(x,HR))/20); x=soft(x,pk); d=os.path.join(R,'sfx'); subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(HR),'-ac','1','-i','-','-c:a','libvorbis','-q:a','5',os.path.join(d,'%s_%d.ogg'%(name,i))],input=x.astype('<f4').tobytes()); ON.append((name,i,x))
T=lambda N,sr=SR:np.arange(N)/sr
def res(x,to,sr=HR): return np.interp(np.linspace(0,len(x)-1,int(len(x)/to)),np.arange(len(x)),x)

# ---------- cabin ----------
def cabin():
    tick=filt(load('metalClick.ogg'),300,7000)[:int(.05*HR)]; latch=filt(load('metalLatch.ogg'),120,6000)
    for k in range(2):
        n=8-k; x=np.zeros(int(.62*HR)); at=.0
        for i in range(n): put(x,res(tick,.86+.05*i+.02*rng.random()),at*HR,.75+.25*rng.random(),False); put(x,modes([1850+70*i,3120,640],[130,190,90],[.35,.18,.3],.05,HR),at*HR,.8,False); at+=.050+.006*i+.006*rng.random()
        creak=filt(rng.normal(0,1,len(x)),250,900)*np.exp(-((T(len(x),HR)-.28)/.2)**2)*.05; shot('hand_up',k,x+creak,-24)
        y=np.zeros(int(.5*HR)); put(y,tick,0,.55,False); put(y,modes([95,170,410],[24,30,48],[1,.6,.25],.3,HR),.085*HR,.9,False); put(y,latch[:int(.2*HR)],.08*HR,.6,False); put(y,filt(load('spring_03.ogg'),400,4000)[:int(.2*HR)],.1*HR,.10,False); shot('hand_down',k,res(y,1+.06*k),-24)
    sw=filt(load('switch_003.ogg'),200,7000); ks=filt(load('keys_02.ogg'),500,8000)[:int(.22*HR)]
    x=np.zeros(int(.6*HR)); put(x,ks,0,.35,False); put(x,sw,.15*HR,.9,False); put(x,modes([520,1240,2900],[60,85,140],[.6,.4,.2],.08,HR),.152*HR,.6,False); put(x,modes([2100,3400],[150,190],[.5,.3],.05,HR),.29*HR,.35,False); shot('key_on',0,x,-26)     # keys, lock, relay
    x=np.zeros(int(.45*HR)); put(x,modes([430,980,2300],[60,85,140],[.7,.4,.15],.08,HR),0,.7,False); put(x,res(sw,.85),0,.8,False); put(x,ks,.09*HR,.28,False); shot('key_off',0,x,-26)
    # engine shutting down: firing pulses get slower and heavier, then the block rocks back twice
    for k in range(2):
        x=np.zeros(int(1.7*HR)); t=0; r=26.0
        while r>5.5: d=.11; q=T(int(d*HR),HR); put(x,(np.sin(2*pi*(58+r)*q)+.5*np.sin(2*pi*118*q)+.25*filt(rng.normal(0,1,len(q)),200,900))*np.exp(-q*30)*np.minimum(1,q*400),t*HR,.5+.5*r/26,False); t+=1/r; r*=.925-.02*k
        for a,g,f in ((.02,.9,46),(.17,.55,42),(.33,.28,39)): put(x,modes([f,f*2.3,210,460],[13,20,40,60],[1,.4,.16,.08],.3,HR),(t+a)*HR,g,False)
        put(x,modes([1400,2300],[60,90],[.1,.06],.08,HR),(t+.05)*HR,.7,False); shot('engine_off',k,filt(x,28,3500)[:int((t+.62)*HR)],-22,.75,fade=.15)
    # weak battery: the solenoid chatters and gives up
    for k in range(2):
        x=np.zeros(int(.95*HR)); t=0; n=7+2*k; clk=filt(load('metal_close_01.ogg'),180,5000)[:int(.05*HR)]
        for i in range(n): g=1-.075*i; put(x,clk,t*HR,.55*g,False); put(x,modes([310,730,1650],[70,95,130],[.7,.5,.25],.06,HR,.1),t*HR,g,False); q=T(int(.045*HR),HR); put(x,np.sin(2*pi*(95-3*i)*q)*np.sin(pi*q/.045)*.28,(t+.008)*HR,g,False); t+=.062+.005*i+.006*rng.random()
        shot('start_click',k,x[:int((t+.12)*HR)],-22)
    # tired starter: four slow, uneven compressions; the motor's whine sags on every one
    N=int(2.2*SR); t=T(N); f4=4/2.2; ph=t*f4+.035*np.sin(2*pi*t/2.2); load_=(.5-.5*np.cos(2*pi*ph))**1.6; w=62*(1.42-.75*load_); w*=np.round(w.mean()*2.2)/2.2/w.mean(); p=2*pi*np.cumsum(w)/SR; x=(np.sin(p)+.55*np.sin(2*p+.6)+.4*np.sin(5*p)+.22*np.sin(11*p)+.10*np.sin(17*p))*(.55+.55*load_)+noise(N,250,1400)*.16*(1.25-load_)
    for i in range(4): put(x,modes([52,96,190],[14,20,34],[1,.6,.25],.3),(i+.55)/4*N,.9)
    loop('start_slow',cfilt(x,38,3600),-20)
# ---------- engine bay ----------
def bay():
    N=2*SR; t=T(N)
    # belt: slipping rubber, a singing 1.15 kHz stack with a fast flutter
    fl=11; p=2*pi*1150*t+2.6*np.sin(2*pi*fl*t)+1.2*np.sin(2*pi*4*t); a=.62+.38*np.sin(2*pi*fl*t+.8)+.1*noise(N,None,20); x=(np.sin(p)+.42*np.sin(2*p+.5)+.30*np.sin(3*p)+.08*np.sin(4*p))*np.clip(a,.1,2)+noise(N,900,2600)*.10; loop('belt_squeal',cfilt(x,500,4300),-23)
    # dry wheel / alternator bearing: a rolling low growl
    r=9; a=.6+.4*np.sin(2*pi*r*t)+.15*np.sin(2*pi*2*r*t+1); x=noise(N,170,360,sl=3)*a+.55*np.sin(2*pi*118*t+.7*np.sin(2*pi*r*t))+.35*np.sin(2*pi*236*t+.9*np.sin(2*pi*r*t))+.12*noise(N,600,1300)*a; loop('bearing_hum',cfilt(x,70,1700),-21)
    x=noise(N,1700,5200,sl=1)*.8+noise(N,2350,2650,sl=4)*.42; x*=1+.07*noise(N,None,14); loop('vacuum_hiss',cfilt(x,900,7500),-26)
    # tappets: light, even ticking, 14 per second, one valve worse than the others
    N=2*SR; x=np.zeros(N); n=28
    for i in range(n): g=1.0 if i%4==0 else .55+.12*rng.random(); put(x,np.concatenate([click(.0015)*.5,np.zeros(8)]),i/n*N,g*.4); put(x,modes([1750+45*(i%4),2700,3900],[190,240,320],[.8,.5,.15],.03),(i/n+.0012*rng.normal())*N if i else 0,g)
    loop("tappet",cfilt(x,900,5000)+noise(N,200,900)*.004,-25)
    # rod knock: deep, hollow, heavy double knock from the bottom of the engine
    x=np.zeros(N)
    for i in range(14): g=1 if i%2==0 else .62; put(x,modes([148,297,512,860],[26,36,58,90],[1,.75,.42,.16],.2,bend=.12),(i/14+(.012 if i%2 else 0))*N,g)
    loop('rod_knock',cfilt(x,70,1900),-19,.8)
    # pinging: loose marbles in a can, irregular, comes in little rushes
    x=np.zeros(N); a=np.clip(noise(N,None,5)*.7+.5,0,2)
    for q in np.sort(rng.random(150))*N: g=a[int(q)]*(.35+.65*rng.random()); f=rng.uniform(.88,1.14); put(x,modes([3700*f,5100*f,2600*f],[170,240,130],[.7,.4,.35],.035),q,g)
    loop('ping',cfilt(x,1300,6500),-25)
    # blown gasket / holed pipe: chuffing puffs that follow the engine
    x=np.zeros(N)
    for i in range(24): q=T(int(.09*SR)); g=(1,.6,.85,.7)[i%4]*(1+.1*rng.normal()); put(x,(filt(rng.normal(0,1,len(q)),350,2300,SR)*1.5+.5*np.sin(2*pi*92*q))*np.exp(-q*34)*np.minimum(1,q*260),i/24*N,g)
    loop('exhaust_leak',cfilt(x,70,3400)+noise(N,500,2200)*.03,-20)
    # boiling radiator
    N=3*SR; x=noise(N,400,1500,sl=1)*.035
    for q in rng.random(150)*N: f=rng.uniform(210,720); d=rng.uniform(.03,.085); y=T(int(d*SR)); put(x,np.sin(2*pi*(f*y+f*.9*y*y/d*.5))*np.sin(pi*y/d)**1.2,q,rng.uniform(.25,1)*(500/f)**.4)
    for q in rng.random(9)*N: y=T(int(.16*SR)); put(x,np.sin(2*pi*(95*y+160*y*y))*np.sin(pi*y/.16),q,.9)
    loop('boil',cfilt(x,80,2600),-22)
    N=2*SR; t=T(N); x=.6*np.sin(2*pi*200*t)+.8*np.sin(2*pi*400*t+.5*np.sin(2*pi*25*t))+.35*np.sin(2*pi*800*t+1)+.14*np.sin(2*pi*1200*t)+noise(N,700,2400)*.13; x*=1+.06*np.sin(2*pi*25*t)+.03*noise(N,None,8); loop('fuel_pump',cfilt(x,140,3200),-27)
    # turbo at mid speed; the car changes the pitch
    p=2*pi*2100*t+1.5*np.sin(2*pi*3*t)+.7*np.sin(2*pi*7*t); x=np.sin(p)*.7+.16*np.sin(1.5*p)+noise(N,1700,2600,sl=3)*.5+noise(N,800,4200,sl=1)*.22; loop('turbo_spool',cfilt(x,600,5200)*(1+.06*noise(N,None,6)),-26)
    x=noise(N,500,5200,sl=1)*(1+.10*noise(N,8,45))+noise(N,90,240)*.55+noise(N,3000,3500,sl=4)*.18; loop('nitro',cfilt(x,70,8000),-20)
    for k in range(2):
        d=.55 if k==0 else .75; q=T(int(d*HR),HR); x=filt(rng.normal(0,1,len(q)),900,6500)*np.exp(-q*(7 if k==0 else 5))+filt(rng.normal(0,1,len(q)),350,1400)*np.exp(-q*11)*.9
        if k: x*=.30+.70*np.clip(np.sin(2*pi*(27*q-9*q*q)),0,1)**.7
        shot('blowoff',k,x*np.minimum(1,q*180),-21)
# ---------- wheels and gearbox ----------
def chassis():
    N=2*SR; t=T(N); r=5; turn=.55+.45*np.sin(2*pi*r*t)**3+.12*noise(N,None,25); x=noise(N,420,1300,sl=2)*turn+noise(N,1800,3100,sl=3)*.38*np.clip(turn,0,2)**2
    g=np.zeros(N)
    for q in rng.random(420)*N: put(g,modes([rng.uniform(700,1500),rng.uniform(1700,2700)],[120,170],[.6,.4],.03),q,rng.random()*turn[int(q)])
    loop('brake_grind',cfilt(x+g*.8,220,4300),-21)
    p=2*pi*2350*t+.9*np.sin(2*pi*3*t)+.25*np.sin(2*pi*9*t); a=.72+.28*np.sin(2*pi*3*t+1); x=np.sin(p)*a+.20*np.sin(2*p)*a*a+.10*np.sin(.5*p+.3)+noise(N,2200,2500,sl=4)*.06; loop('brake_squeal',cfilt(x,900,5600),-26)
    x=np.zeros(N)       # constant-velocity joint on full lock: sharp clacks, one per ball
    for i in range(12): g=(1,.7,.85)[i%3]; put(x,modes([880,1520,2480,420],[75,105,150,55],[.9,.7,.35,.5],.09),(i/12)*N,g); put(x,click(.002),i/12*N,g*.35)
    loop('cv_click',cfilt(x,280,4600),-21,.75)
    g1=filt(load('gear04.wav'),200,5000)
    for k in range(2):
        d=.62+.12*k; n=int(d*HR); x=np.zeros(n); q=0; f=92-14*k
        while q<d: put(x,modes([540,1130,1870,2900],[95,120,170,220],[.6,.8,.45,.2],.04,HR),q*HR,.5+.5*rng.random(),False); q+=1/(f*(1-.35*q/d))*(1+.12*rng.normal())
        y=T(n,HR); x*=np.minimum(1,y*30)*np.minimum(1,(d-y)*14); x+=filt(rng.normal(0,1,n),500,2600)*.25*np.sin(pi*y/d); put(x,g1[:int(.2*HR)],(d-.12)*HR,.9,False); shot('gear_grind',k,filt(x,160,4800),-21)
def drive():     # both follow road speed: recorded at a middle speed, the car changes the pitch
    N=2*SR; t=T(N)      # worn gearbox: gear mesh tone with side bands, a tooth that is worse than the others
    m=2*pi*610*t+.8*np.sin(2*pi*12*t); x=np.sin(m)+.55*np.sin(2*m+.7)+.28*np.sin(3*m)+.35*np.sin(m*305/610)+noise(N,500,1500)*.10; x*=.8+.2*np.sin(2*pi*12*t+.4)+.05*noise(N,None,10); loop('gear_whine',cfilt(x,250,2600),-24)
    # worn tyre or wheel bearing: wide low drone that throbs once per turn
    a=.55+.45*np.sin(2*pi*4*t)+.18*np.sin(2*pi*8*t+1); x=noise(N,85,210,sl=3)*a+.6*np.sin(2*pi*92*t+.5*np.sin(2*pi*4*t))*a+noise(N,220,520,sl=2)*.22; loop('wheel_hum',cfilt(x,55,800),-20)
# ---------- old PC, letters, money, garage ----------
def misc():
    def bell(f,d,g=1,br=1.0): t=T(int(d*HR),HR); return g*np.minimum(1,t*300)*(np.sin(2*pi*f*t+.8*br*np.exp(-t*9)*np.sin(2*pi*3.01*f*t))*np.exp(-t*3.6/d*1.3)+.22*np.sin(2*pi*2*f*t)*np.exp(-t*8/d))
    def pad(f,d): t=T(int(d*HR),HR); e=np.sin(pi*np.minimum(1,t/d))**.7; return e*sum(np.sin(2*pi*f*(1+c)*t+i)+.3*np.sin(4*pi*f*(1+c)*t) for i,c in enumerate((-.0025,0,.003)))
    def verb(x,d=1.2,g=.25): n=int(d*HR); h=rng.normal(0,1,n)*np.exp(-np.arange(n)/HR*5/d*1.1); h=filt(h,250,4500); h/=np.sqrt((h**2).sum()); L=len(x)+n; return np.fft.irfft(np.fft.rfft(x,L)*(1+0j)+g*np.fft.rfft(x,L)*np.fft.rfft(h,L),L)
    m=lambda k:440*2**((k-69)/12)
    x=np.zeros(int(2.6*HR))                 # own little start-up tune: warm open chord, three glass notes
    for k in (50,57,62,66,69): put(x,pad(m(k),2.3),0,.11,False)
    for a,k,g in ((.25,81,.5),(.55,78,.42),(.85,86,.5),(1.15,85,.3)): put(x,bell(m(k),1.3,g,.5),a*HR,1,False)
    shot('xp_start',0,verb(x,1.4,.35),-23,.7,4,.6)
    shot('xp_ding',0,verb(add(bell(m(83),.9,.7,.6),bell(m(76),.9,.35,.4)),.6,.15),-25,fade=.3); x=np.zeros(int(.6*HR)); put(x,bell(m(64),.4,.8,.8),0,1,False); put(x,bell(m(58),.5,.9,.8),.11*HR,1,False); put(x,modes([140],[25],[.5],.12,HR),0,1,False); shot('xp_error',0,x,-25,fade=.15)
    x=np.zeros(int(.09*HR)); put(x,modes([1500,2600],[260,380],[.6,.4],.03,HR),0,1,False); put(x,modes([1250,2200],[300,400],[.4,.25],.03,HR),.052*HR,.7,False); shot('xp_click',0,x,-31)
    x=np.zeros(int(.9*HR)); put(x,filt(load('paper_02.ogg'),600,7000)[:int(.25*HR)],0,.10,False)
    for a,k in ((.05,79),(.17,84),(.29,88)): put(x,bell(m(k),.7,.6,1.1),a*HR,1,False)
    shot('mail',0,verb(x,.8,.2),-25,fade=.3)
    for i,n in enumerate(('paper_02.ogg','paper_04.ogg','bookFlip2.ogg')): shot('paper',i,filt(load(n),250,8000),-27,maxlen=.9)
    # roller door: chain and slats, a rumble, then it lands
    n=int(2.6*HR); t=T(n,HR); x=filt(rng.normal(0,1,n),60,260)*.5*np.minimum(1,t*4); sl=[filt(load('metal_sheet_0%d.ogg'%i),150,5000)[:int(.16*HR)] for i in (1,3,5)]; q=.05; i=0
    while q<2.05: put(x,res(sl[i%3],.9+.2*rng.random()),q*HR,.32+.1*rng.random(),False); put(x,modes([240,610,1300],[45,70,110],[.4,.3,.15],.08,HR),q*HR,.7,False); q+=.088+.02*rng.random(); i+=1
    x*=np.where(t<2.1,1,np.exp(-(t-2.1)*18)); put(x,filt(load('metal_slam_01.ogg'),50,4500)[:int(.5*HR)],2.08*HR,1.1,False); put(x,modes([62,118,260],[12,18,30],[1,.6,.3],.4,HR),2.08*HR,1,False); shot('door_garage',0,x,-22,.8,fade=.2)
    # big payment: drawer, bell and a shower of coins
    x=np.zeros(int(1.9*HR)); put(x,latch2:=filt(load('metalLatch.ogg'),150,6000),0,.6,False)
    for f,g in ((2093,.5),(2637,.4),(3136,.3)): put(x,bell(f,1.2,g,.3),.10*HR,.55,False)
    c=[filt(load(n),500,8500) for n in ('handleCoins.ogg','handleCoins2.ogg','chips-stack-1.ogg')]
    for i in range(6): put(x,res(c[i%3],.95+.12*rng.random())[:int(.5*HR)],(.22+i*.15)*HR,.6-.06*i,False)
    shot('cash_big',0,x,-22,.75,fade=.25)
cabin(); bay(); chassis(); drive(); misc()
# ---------- report ----------
def feat(x):
    X=np.abs(np.fft.rfft(x))**2; f=np.fft.rfftfreq(len(x),1/SR); X/=X.sum(); b=[X[(f>=a)&(f<c)].sum() for a,c in ((0,150),(150,400),(400,900),(900,1800),(1800,3200),(3200,16000))]; h=int(.004*SR); e=np.sqrt((x[:len(x)//h*h].reshape(-1,h)**2).mean(1)); E=np.abs(np.fft.rfft(e-e.mean())); ef=np.fft.rfftfreq(len(e),.004); k=(ef>1)&(ef<40); rate=ef[k][E[k].argmax()]; dep=e.std()/e.mean(); s=np.sort(X)[::-1]; ton=s[:12].sum(); return np.array([np.sqrt(v) for v in b]+[dep*.6,min(1,E[k].max()/E.sum()*4)*np.log2(rate)/6,ton]),(X*f).sum(),rate,dep,ton,X[f>5000].sum()
print('%-13s %5s %6s %6s %6s %6s %5s %5s %5s %6s'%('loop','sec','peak','loud','seam','centr','rate','depth','tone','>5k%')); F=[]
for n,x in LO: v,c,r,d,t,h=feat(x); F.append((n,v)); st=np.abs(np.diff(x)); print('%-13s %5.2f %6.2f %6.1f %6.2f %6.0f %5.1f %5.2f %5.2f %6.2f'%(n,len(x)/SR,np.abs(x).max(),wloud(x,SR),abs(x[0]-x[-1])/np.percentile(st,99.5),c,r,d,t,h*100))
P=sorted((np.linalg.norm(a[1]-b[1]),a[0],b[0]) for i,a in enumerate(F) for b in F[i+1:]); print('closest pairs:',', '.join('%s/%s %.2f'%(b,c,a) for a,b,c in P[:6]))
for n,i,x in ON: X=np.abs(np.fft.rfft(x))**2; f=np.fft.rfftfreq(len(x),1/HR); print('%s_%d %.2fs pk %.2f loud %.1f c %.0f'%(n,i,len(x)/HR,np.abs(x).max(),wloud(x,HR),(X*f).sum()/X.sum()),end=' | ')
print()
