"""Starter motor and first explosions, made from a small physical model (no recordings).
Loops crank_1/4/6/8 = an engine turned at 250 rpm: every compression slows the motor, so its whine sags and rises.
One-shots: start_engage, start_release, fireup1/4/6/8 (uneven first bangs that run up to a flare)."""
import sys, os
sys.argv = [sys.argv[0], ''] ; _d = os.path.dirname(os.path.abspath(__file__)); __file__ = os.path.join(_d, 'car_sounds.py')
exec(open(__file__, encoding='utf-8').read().split('# ---------- cabin')[0])      # shared helpers only
def crank(n):
    rev=60/250; cyc=2*rev; reps=max(1,round(1.92/cyc)); N=int(round(cyc*reps*SR)); t=T(N); pulses=n*reps
    ph=np.arange(N)/N*pulses; comp=(.5-.5*np.cos(2*pi*(ph%1)))**(1.3 if n>=6 else 1.7); depth={1:.34,4:.24,6:.16,8:.13}[n]
    w=1+depth*(.5-comp)*1.6; w/=w.mean(); turns=N/SR/rev
    def tone(k,ph0=0): c=max(1,round(k*turns)); return np.sin(2*pi*np.cumsum(w)/N*c+ph0)           # k = events per turn of the crank, closes on the loop
    mesh=132 if n>1 else 44; load_=.45+.75*comp
    x=(.50*tone(mesh)+.26*tone(mesh*2,.7)+.10*tone(mesh*3,.3)+.20*tone(mesh/9*2,1.1)+.16*tone(mesh/9*4))*load_                 # pinion on the ring gear, armature hum
    x+=.10*tone(mesh+1)*load_+.10*tone(mesh-1)*load_                                                       # a ring gear is never perfectly round
    x+=noise(N,700,2600)*.10*load_+noise(N,160,520)*.16*comp
    low=np.zeros(N)
    for i in range(pulses):
        g=1+.10*rng.normal(); q=T(int(.13*SR)); put(low,(np.sin(2*pi*(74-150*q)*q)*np.exp(-q*26)+.35*np.sin(2*pi*148*q)*np.exp(-q*40))*np.minimum(1,q*300),(i+.60)/pulses*N,g)      # body thump after each compression
        put(low,filt(rng.normal(0,1,int(.07*SR)),180,1100,SR)*np.exp(-T(int(.07*SR))*45)*1.1,(i+.80)/pulses*N,.35*g)                                     # breath in the intake
    x+=low*{1:.55,4:.95,6:.85,8:.95}[n]; loop('crank_%d'%n,cfilt(x,45 if n>1 else 80,5200),-19)
def fire(n,f0,size):
    L=int(1.5*HR); x=np.zeros(L); t=.0; r=250.; k=0
    while t<1.25:
        prog=min(1,t/.42); r=(280+ (2300 if n==1 else 1500)*prog**1.5) if t<.5 else r*.9985; gap=120/(r*max(n,1)); g=(1.25 if k in(0,2) else .55+.3*rng.random()) if t<.22 else .8*np.exp(-(t-.22)*1.9)+.05
        d=.16; q=T(int(d*HR),HR); f=f0*(1+.05*rng.normal()); b=np.sin(2*pi*(f*q+f*.5*np.exp(-q*40)/40))*np.exp(-q*(16+10*prog))+.75*np.sin(2*pi*f*2.03*q+.4)*np.exp(-q*26)+.35*np.sin(2*pi*f*4.1*q)*np.exp(-q*40)+.62*filt(rng.normal(0,1,len(q)),140,1900)*np.exp(-q*38)
        put(x,b*np.minimum(1,q*700),t*HR,g*size,False); t+=gap*(1+(.25*rng.normal() if t<.2 else .03*rng.normal())); k+=1
    e=np.arange(L)/HR; x+=filt(rng.normal(0,1,L),90,700)*np.clip(e*6,0,1)*np.exp(-e*2.6)*.10*size; x*=np.minimum(1,np.exp(-(e-1.0)*6)); shot('fireup%d'%n,0,filt(x,32,4200),-17,.85,fade=.25)
if __name__=='__main__':
    for n in(1,4,6,8): crank(n)
    fire(1,118,.8); fire(4,82,1); fire(6,74,1); fire(8,58,1.1)
    q=T(int(.22*HR),HR); a=np.zeros(int(.30*HR)); put(a,modes([420,980,2100,3300],[40,60,90,130],[1,.6,.35,.2],.2,HR,.2),0,1,False); put(a,modes([610,1450,2700],[50,80,120],[.8,.5,.2],.14,HR,.1),.034*HR,.9,False); put(a,np.sin(2*pi*(90+900*q)*q)*np.minimum(1,q*40)*np.exp(-q*9)*.25,.04*HR,1,False); shot('start_engage',0,a,-20)
    q=T(int(.42*HR),HR); a=np.sin(2*pi*(620*q-560*q*q))*np.exp(-q*8)*.5+filt(rng.normal(0,1,len(q)),500,2200)*np.exp(-q*12)*.15; put(a,modes([520,1300],[60,90],[.8,.4],.1,HR,.1),.03*HR,.8,False); shot('start_release',0,a,-24)
    for n,x in LO: X=np.abs(np.fft.rfft(x))**2; f=np.fft.rfftfreq(len(x),1/SR); print(n,'%.2fs peak %.2f loud %.1f seam %.2f centre %.0f'%(len(x)/SR,np.abs(x).max(),wloud(x,SR),abs(x[0]-x[-1])/np.percentile(np.abs(np.diff(x)),99.5),(X*f).sum()/X.sum()))
    for n,i,x in ON: X=np.abs(np.fft.rfft(x))**2; f=np.fft.rfftfreq(len(x),1/HR); print(n,'%.2fs peak %.2f loud %.1f centre %.0f'%(len(x)/HR,np.abs(x).max(),wloud(x,HR),(X*f).sum()/X.sum()))
