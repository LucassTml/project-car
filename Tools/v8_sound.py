"""V8 engine loops from the recorded six: firing raised to eight pulses per cycle, plus the uneven left/right bank throb of a cross-plane crank.  python Tools/v8_sound.py"""
import wave,numpy as np
D='Assets/Resources/Audio/engine/'
def rd(f):
    w=wave.open(D+f); n=w.getnframes(); a=np.frombuffer(w.readframes(n),'<i2').astype(float)/32768; a=a.reshape(-1,w.getnchannels()).mean(1); return a,w.getframerate()
def spec(x,f): X=np.fft.rfft(x); q=np.fft.rfftfreq(len(x)); return np.fft.irfft(X*f(q),len(x))   # circular, so the loop stays seamless
for part,rpm in (('low',1400),('high',4200)):
    a,sr=rd(f'i6_{part}.wav'); cyc=120/rpm*sr; N=round(len(a)/cyc); t=np.tile(a,4); m=round(3*N*cyc); idx=np.arange(m)*len(t)/m; six=np.interp(idx,np.arange(len(t)+1),np.append(t,t[0]))   # 4/3 faster
    C=3*N; ph=np.arange(m)*C/m; amp=np.array([1,.62,.95,.5,1,.7,.86,.55]); fire=np.zeros(m); rng=np.random.default_rng(8)
    k=np.arange(C*8); pos=k/8*m/C+rng.normal(0,.0006*sr*.3,len(k)); fire[(pos.round().astype(int))%m]=amp[k%8]*(1+rng.normal(0,.05,len(k)))
    tt=np.arange(m)/sr; ir=sum(g*np.exp(-tt*d)*np.sin(2*np.pi*f*tt) for f,d,g in ((78,34,1),(155,60,.8),(290,95,.45),(520,150,.25),(900,260,.12))); noise=rng.normal(0,1,m)*np.exp(-tt*220)*.10; pulse=np.fft.irfft(np.fft.rfft(fire)*np.fft.rfft(ir+noise),m); pulse/=np.abs(pulse).max()
    env=np.interp(ph%1*8,np.arange(9),np.append(amp,amp[0])); mix=.55*six/np.abs(six).max()*env+.75*pulse; mix=spec(mix,lambda q:np.minimum(1,(q*sr/45+1e-9)**2)/np.sqrt(1+(q*sr/(1900 if part=='low' else 3600))**4)); r0=np.sqrt((a**2).mean()); mix*=r0/np.sqrt((mix**2).mean()); pk=np.abs(mix).max(); mix=np.tanh(mix/.9)*.9 if pk>.9 else mix
    w=wave.open(D+f'v8_{part}.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes((mix*32767).astype('<i2').tobytes()); w.close(); X=np.abs(np.fft.rfft(mix)); f=np.fft.rfftfreq(m,1/sr); print(part,'cycles',C,'sec %.2f'%(m/sr),'rms %.3f vs six %.3f'%(np.sqrt((mix**2).mean()),r0),'peak %.2f'%np.abs(mix).max(),'seam %.3f'%abs(mix[0]-mix[-1]),'strongest Hz',sorted(f[np.argsort(X)[-6:]].round().astype(int)))
