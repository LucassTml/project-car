"""Builds the game's recorded sounds: python Tools/audio_bank.py <folder with the downloaded packs>
 effects -> Assets/Resources/Audio/sfx/<name>_<n>.ogg   (trimmed, faded, equal loudness)      engines -> Assets/Resources/Audio/engine/<type>_<low|high>.wav (seamless loops)
Sources: Kenney (CC0), rubberduck '100 CC0 SFX' and '100 CC0 metal and wood SFX' (CC0), ziph 'some sounds' (CC0), qubodup 'Car Engine Loop' (CC-BY 3.0)."""
import sys,os,glob,subprocess,wave
import numpy as np
S=sys.argv[1]; R=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Assets','Resources','Audio'); rng=np.random.default_rng(8)
def load(p,sr=44100): b=subprocess.run(['ffmpeg','-v','error','-i',p,'-f','f32le','-ac','1','-ar',str(sr),'-'],capture_output=True).stdout; return np.frombuffer(b,'<f4').astype(float)
def find(n):
    l=[p for p in glob.glob(os.path.join(S,'**',n),recursive=True)]; assert l,n; return l[0]
def lufs(x,sr=44100):
    # loudness of the loudest 80 ms, lightly weighted against rumble
    y=np.diff(x,prepend=0)*.6+x*.4; w=int(.08*sr); w=min(w,len(y)); e=np.convolve(y*y,np.ones(w)/w,'valid').max(); return 10*np.log10(e+1e-12)
def save(name,i,x,db,sr=44100,maxlen=2.5):
    a=np.abs(x); th=a.max()*.012; k=np.where(a>th)[0]; x=x[max(0,k[0]-int(.002*sr)):k[-1]+int(.03*sr)][:int(maxlen*sr)].copy(); f=int(.003*sr); x[:f]*=np.linspace(0,1,f); g=min(len(x)//3,int(.06*sr)); x[-g:]*=np.linspace(1,0,g)**1.5
    x*=10**((db-lufs(x))/20); pk=np.abs(x).max(); x=x*(.7/pk) if pk>.7 else x; d=os.path.join(R,'sfx'); os.makedirs(d,exist_ok=True); subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(sr),'-ac','1','-i','-','-c:a','libvorbis','-q:a','5',os.path.join(d,'%s_%d.ogg'%(name,i))],input=x.astype('<f4').tobytes())
def lp(x,fc,sr=44100): X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/sr); return np.fft.irfft(X/(1+(f/fc)**4),len(x))
def hp(x,fc,sr=44100): X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/sr); return np.fft.irfft(X*(f/fc)**4/(1+(f/fc)**4),len(x))
B={ # name: (level dB, files, low-pass)
'click':(-27,['click_002.ogg','click_003.ogg'],7000),'tick':(-34,['tick_001.ogg'],6000),'error':(-27,['error_004.ogg'],5000),'cash':(-25,['handleCoins.ogg','handleCoins2.ogg'],9000),'coin':(-26,['confirmation_001.ogg'],8000),'pickup':(-28,['cloth1.ogg','handleSmallLeather.ogg','handleSmallLeather2.ogg'],8000),
'drop':(-23,['metal_hit_03.ogg','metalPot1.ogg','metal_falling_01.ogg'],7000),'dropsoft':(-24,['wood_hit_03.ogg','wood_hit_05.ogg','dropLeather.ogg'],6000),'bolt':(-27,['metalClick.ogg','tools_04.ogg','tools_05.ogg'],8000),'clunk':(-23,['metalLatch.ogg','metal_close_01.ogg','lock_open_01.ogg'],6500),'snap':(-19,['wood_breaking_01.ogg'],9000),'strip':(-22,['metal_spring_01.ogg'],7000),
'card':(-25,['card-slide-1.ogg','card-slide-3.ogg','card-slide-5.ogg','card-place-2.ogg'],9000),'chips':(-25,['chips-stack-1.ogg','chips-stack-4.ogg','chip-lay-2.ogg'],9000),'shuffle':(-25,['card-shuffle.ogg'],9000),'door':(-22,['doorClose_1.ogg','doorClose_4.ogg','door_close_02.ogg'],6000),'dooropen':(-23,['doorOpen_1.ogg','doorOpen_2.ogg'],6000),'box':(-24,['paper_01.ogg','paper_03.ogg','cards-pack-open-1.ogg'],8000),
'page':(-26,['bookFlip1.ogg','bookFlip2.ogg','bookFlip3.ogg'],8000),'bookopen':(-25,['bookOpen.ogg'],8000),'bookclose':(-25,['bookClose.ogg'],8000),'step':(-33,['footstep00.ogg','footstep02.ogg','footstep04.ogg','footstep06.ogg','footstep08.ogg'],5000),'splash':(-24,['splash_01.ogg'],7000),'gear':(-24,['gear01.wav','gear04.wav','gear07.wav'],7000),'handbrake':(-24,['handbrake.wav'],7000),
'switch':(-29,['switch_003.ogg','switch_005.ogg'],7000),'open':(-28,['open_001.ogg'],7000),'close':(-28,['close_001.ogg'],7000),'keys':(-26,['keys_02.ogg','keys_05.ogg'],8000),'spring':(-25,['spring_03.ogg'],7000),'throw':(-27,['cloth3.ogg','cloth4.ogg'],7000),'slam':(-21,['metal_slam_01.ogg'],5500),'tool':(-26,['tools_01.ogg','tools_07.ogg','tools_10.ogg'],8000)}
def effects():
    n=0
    for k,(db,fs,fc) in B.items():
        for i,f in enumerate(fs): save(k,i,lp(load(find(f)),fc),db); n+=1
    print(n,'effects')
SR=32000
def engines():
    rec=load(find('engine-loop-1-normalized.wav'),SR); rec=rec-rec.mean(); n=len(rec); X=np.abs(np.fft.rfft(rec*np.hanning(n))); f=np.fft.rfftfreq(n,1/SR); band=(f>15)&(f<140)
    # firing frequency: best harmonic comb
    best=max((sum(X[int(round(k*fr*n/SR))] for k in range(1,9)),fr) for fr in np.arange(18,120,.25)); fr=best[1]; print('recording fires at',fr,'Hz'); K=int(round(fr*n/SR))
    T={'b4':(4,'B',98,430),'i4':(4,'I',112,520),'i4s':(4,'I',135,640),'i6':(6,'I',82,380),'s1':(1,'S',128,700),'s2':(2,'S',118,650),'s4':(4,'S',165,900),'d4':(4,'I',74,330)}; out=os.path.join(R,'engine'); os.makedirs(out,exist_ok=True)
    for name,(cyl,arch,pipe,body) in T.items():
        for lvl,rpm in (('low',1400),('high',4200)):
            fire=rpm/120*cyl; cyc=(24 if lvl=='low' else 60) if cyl>1 else (28 if lvl=='low' else 70); N=int(round(cyc*120/rpm*SR)); d=np.zeros(N); t=np.arange(int(SR*(.16 if lvl=='low' else .07)))/SR; amp=.9+.2*rng.random(cyl); off=(rng.random(cyl)-.5)*.03+(np.array([.09 if arch=='B' and i%2 else 0 for i in range(cyl)])); drift=np.convolve(rng.normal(0,1,cyc*cyl+8),np.ones(8)/8,'same')
            dec=34 if lvl=='low' else 62
            for y in range(cyc):
                for i in range(cyl):
                    at=((y+(i+off[i]+.012*rng.normal())/cyl)*120/rpm)*SR; a=amp[i]*(1+.10*rng.normal()+.12*drift[y*cyl+i]); w=1+.03*rng.normal(); noise=rng.normal(0,1,len(t)); noise=np.convolve(noise,np.ones(9)/9,'same')
                    p=np.exp(-t*dec)*np.minimum(1,t*900)*(np.sin(2*np.pi*pipe*w*t*(1+.12*np.exp(-t*40)))+.38*np.sin(2*np.pi*pipe*2.02*w*t+.4)*np.exp(-t*20)+.22*np.sin(2*np.pi*body*w*t)*np.exp(-t*55)+.9*noise*np.exp(-t*70)); ix=(int(at)+np.arange(len(t)))%N; np.add.at(d,ix,a*p)
            # exhaust pipe reflections, valve train, then the real recording brought to the same firing rate
            for ms,g in ((5.3,.34),(9.1,.22),(13.7,.12)): d=d+np.roll(d,int(ms/1000*SR*112/pipe))*g
            tick=np.zeros(N); 
            for q in range(cyc*cyl*2): j=int((q+rng.random()*.15)/(cyc*cyl*2)*N); m=min(60,N-j); tick[j:j+m]+=np.exp(-np.arange(m)/9)*rng.normal(0,1,m)
            d/=np.sqrt((d**2).mean()); tick=hp(tick,1500,SR); tick/=np.sqrt((tick**2).mean())
            fires=cyc*cyl; reps=max(1,int(round(fires/K))); src=np.tile(rec,reps); r=np.interp(np.arange(N)*(len(src)/N),np.arange(len(src)+1),np.append(src,src[0])); r=hp(r,90,SR); r/=np.sqrt((r**2).mean()); mix={'S':.35,'B':.55,'I':.6}[arch]
            x=d*(1-mix*.45)+r*mix+tick*(.05 if lvl=='low' else .08)*(1.7 if arch=='B' else 1); x=lp(x,3800 if lvl=='low' else 5200,SR); x-=x.mean(); x/=np.sqrt((x**2).mean()); x=np.tanh(x*.55)/.55; x*=10**(-17/20)/np.sqrt((x**2).mean()); x*=min(1,.9/np.abs(x).max())
            w=wave.open(os.path.join(out,name+'_'+lvl+'.wav'),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype('<i2').tobytes()); w.close(); X=np.abs(np.fft.rfft(x))**2; fq=np.fft.rfftfreq(N,1/SR); print(name,lvl,'%.1fs seam %.3f centroid %.0f Hz above4k %.2f%%'%(N/SR,abs(x[0]-x[-1]),(X*fq).sum()/X.sum(),100*X[fq>4000].sum()/X.sum()))
effects(); engines()
def loop(name,x,db=-20):
    x=x-x.mean(); x*=10**(db/20)/np.sqrt((x**2).mean()); x=np.tanh(x*1.2)/1.2; w=wave.open(os.path.join(R,'engine',name+'.wav'),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
def band(N,lo,hi,sl=2):
    # circular noise with a smooth band, loops without a seam
    f=np.fft.rfftfreq(N,1/SR)+1e-3; m=1/(1+(lo/f)**(2*sl))/(1+(f/hi)**(2*sl)); X=m*np.exp(2j*np.pi*rng.random(len(f))); x=np.fft.irfft(X,N); return x/np.sqrt((x**2).mean())
def loops():
    N=SR*3; t=np.arange(N)/SR; am=1+.25*band(N,1,9)
    loop('skid',(band(N,820,1080,5)*.8+band(N,1450,1900,4)*.35+band(N,300,2600,1)*.35)*am,-24); loop('road',band(N,60,420,1)+.25*band(N,700,1600,1),-24); loop('wind',band(N,180,900,1)*(1+.3*band(N,.4,2.5)),-26); loop('steam',band(N,2500,7000,1),-28); loop('gravel',band(N,250,2200,1)*(1+.8*np.abs(band(N,8,40))),-25)
    x=load(find('generic_car_startengine.wav'),SR); a,b=CR; c=x[int(a*SR):int(b*SR)].copy(); n=int(.05*SR); c[:n]=c[:n]*np.linspace(0,1,n)+c[-n:]*np.linspace(1,0,n); loop('crank',lp(c[:-n],4500,SR),-21)
CR=(.2,.72)
loops()
