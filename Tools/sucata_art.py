"""Textures of the junkyard, all computed (no photos): rust for BR/Scrap (Tex/sucata_*) and the painted ground of the yard (Tex/w_yard_*.bytes, seen from above, 32 x 28.5 m)."""
import os,io,numpy as np
from PIL import Image,ImageDraw,ImageFilter
R=np.random.default_rng(27); T=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','Resources','Tex')
def fbm(n,beta,seed,lo=1,hi=1e9):
    """Tiling noise with a 1/f^beta spectrum, 0..1 by rank-free scaling."""
    r=np.random.default_rng(seed); f=np.fft.fftfreq(n)*n; k=np.hypot(*np.meshgrid(f,f)); k[0,0]=1; a=k**-beta*(k>=lo)*(k<=hi); a[0,0]=0; x=np.fft.ifft2(np.fft.fft2(r.standard_normal((n,n)))*a).real; x=(x-x.mean())/x.std(); return 1/(1+np.exp(-1.7*x))
def lerp(a,b,t): return a+(b-a)*t[...,None]
def rust(n=1024):
    a,b,c,d=fbm(n,1.5,1),fbm(n,1.1,2,6),fbm(n,.55,3,24),fbm(n,1.7,4); col=lerp(np.array([70,34,20.]),np.array([150,78,38.]),a); col=lerp(col,np.array([186,110,58.]),np.clip(b*2.2-1.2,0,1)); col=lerp(col,np.array([44,26,20.]),np.clip(d*2.4-1.45,0,1)); col*=(.72+.5*c)[...,None]
    save(col,'sucata_d.jpg'); h=b*.5+c*.6; gx,gy=np.roll(h,-1,1)-np.roll(h,1,1),np.roll(h,-1,0)-np.roll(h,1,0); s=2.4; nz=1/np.sqrt((gx*s)**2+(gy*s)**2+1); save(np.stack([(-gx*s*nz*.5+.5)*255,(gy*s*nz*.5+.5)*255,(nz*.5+.5)*255],-1),'sucata_n.jpg')
    g=1-.55*np.clip(fbm(n,1.3,5)*2-1.0,0,1)-.25*c; im=Image.new('L',(n,n),0); dr=ImageDraw.Draw(im)
    for _ in range(260):
        x,y=R.random(2)*n; an=R.normal(0,.35)+(np.pi/2 if R.random()<.3 else 0); L=R.uniform(10,90); dr.line([(x,y),(x+np.cos(an)*L,y+np.sin(an)*L)],fill=int(R.uniform(60,200)),width=1)
    sc=np.asarray(im)/255; save(np.stack([np.clip(g-sc*.5,0,1)*255,(.72+.24*c)*255,np.clip(.62*a+.28*b+.1*c+sc*-.12,0,1)*255],-1),'sucata_arm.jpg')
def save(a,name): Image.fromarray(np.clip(a,0,255).astype(np.uint8)).save(os.path.join(T,name),quality=92)
def yard(W=1024,H=912):
    m=W/32.; P=lambda x,z:((x+16)*m,H-(z+.5)*m)   # image row 0 = far end; the PNG is loaded bottom-up, so v grows with z
    def layer(f,blur=0): im=Image.new('L',(W,H),0); f(ImageDraw.Draw(im)); im=im.filter(ImageFilter.GaussianBlur(blur)) if blur else im; return np.asarray(im)/255.
    N=[fbm(1024,b,s)[:H,:W] for b,s in ((1.5,11),(1.1,12),(.5,13),(1.9,14))]; o=np.zeros((H,W,3)); a=np.zeros((H,W)); sm=np.zeros((H,W)); sk=np.zeros((H,W))
    def put(col,al): nonlocal o,a; al=np.clip(al,0,1); na=al+a*(1-al); o[:]=np.where(na[...,None]>1e-4,(np.array(col)*al[...,None]+o*(a*(1-al))[...,None])/np.maximum(na,1e-4)[...,None],o); a[:]=na
    # packed, darker earth where the cars and Seu Tiao go round
    way=[(0,-1),(0,6),(-1.5,11),(-3.5,17),(-1,21.3),(4,21.5),(6.8,17.5),(5.5,12),(2.5,8.5),(0,5)]; core=layer(lambda d:d.line([P(*q) for q in way],fill=255,width=int(4.2*m),joint='curve'),26); put((104,82,60),np.clip(core*1.25*(.55+.6*N[0]),0,.86)); put((74,60,48),np.clip((N[3]*1.9-1.0),0,.5))
    for s in (-.72,.72):
        q=[]; 
        for i in range(len(way)-1):
            x0,z0=way[i]; x1,z1=way[i+1]; L=np.hypot(x1-x0,z1-z0)
            for t in np.linspace(0,1,14)[:-1]: q.append(P(x0+(x1-x0)*t+s*(z1-z0)/L,z0+(z1-z0)*t-s*(x1-x0)/L))
        r=layer(lambda d:d.line(q,fill=255,width=int(.3*m),joint='curve'),3); put((66,52,40),r*(.45+.5*N[1])); sm=np.maximum(sm,r*.35*N[1])
    # oil: big old stains under the piles, the shack, the engines; fresh drops on top
    spots=[(12.4,6.4,1.7),(11.2,8,1.1),(-11,3.3,1.2),(-12.8,15,2),(-9,22.5,1.8),(-2,24.6,1.8),(11,15.5,2.4),(4.4,16.2,1.0),(1.4,11.2,.8),(-5.2,9.8,.9),(7.4,3.8,1.1),(.4,5.2,1.3),(6,24,1.6),(-6.6,14.5,1.1)]
    def blob(d,x,z,r,seed):
        g=np.random.default_rng(seed); ph=g.random(5)*6.28; pts=[]
        for t in np.linspace(0,6.283,48): k=1+sum(np.sin(t*(j+2)+ph[j])*.13 for j in range(5)); pts.append(P(x+np.cos(t)*r*k,z+np.sin(t)*r*k*.85))
        d.polygon(pts,fill=255)
    old=layer(lambda d:[blob(d,*s,i) for i,s in enumerate(spots)],9); put((38,31,27),old*(.45+.55*N[1])); new=layer(lambda d:[blob(d,x+(i%3-1)*.5,z+(i%2)*.4,r*.42,i+50) for i,(x,z,r) in enumerate(spots)],2.5); put((20,17,17),new*.88); wet=new*(.6+.4*N[1])
    dots=layer(lambda d:[d.ellipse([x-r,y-r,x+r,y+r],fill=255) for x,y,r in zip(R.random(420)*W,R.random(420)*H,R.uniform(.8,3.4,420))],.6); put((36,28,24),dots*.6)
    # gravel, glass splinters and rust dust
    gr=layer(lambda d:[d.ellipse([x-r,y-r*.8,x+r,y+r*.8],fill=int(c)) for x,y,r,c in zip(R.random(5200)*W,R.random(5200)*H,R.uniform(.5,1.9,5200),R.uniform(90,255,5200))],.4); put((158,148,134),gr*np.clip(N[0]*2-.7,0,.75)); put((132,66,34),np.clip(old.max()*layer(lambda d:[blob(d,x,z,r*1.7,i+90) for i,(x,z,r) in enumerate(spots) if i in (3,4,5,12,10)],20)*.5*N[1],0,.5))
    # puddle in front of the crane, green at the fence
    pud=layer(lambda d:[blob(d,3.6,11.2,1.05,7),blob(d,-4.6,20.4,.8,8)],3); put((60,50,42),pud*.8); sm=np.maximum(sm,pud*.93); sk=np.maximum(sk,pud); e=np.minimum.reduce([np.tile(np.arange(W),(H,1)),np.tile(np.arange(W)[::-1],(H,1)),np.tile(np.arange(H)[:,None],(1,W))])/m; put((92,108,52),np.clip(1.25-e/1.1,0,1)*np.clip(N[0]*2.2-.6,0,.85)); sm=np.maximum(sm,wet*.8); sk=np.maximum(sk,wet)
    for n,x in (('w_yard_over',np.dstack([o,a*255])),('w_yard_mask',np.dstack([sm*255,sk*255,sk*0]))): Image.fromarray(np.clip(x,0,255).astype(np.uint8)).save(os.path.join(T,n+'.bytes'),'PNG')
    b=np.array([170,120,74.]); Image.fromarray(np.clip(lerp(np.broadcast_to(b,o.shape).copy(),o,a) if False else b*(1-a[...,None])+o*a[...,None],0,255).astype(np.uint8)).save(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','TestOutput','yard.png'))
rust(); yard()
