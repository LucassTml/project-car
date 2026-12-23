"""Flat, precise interface shapes (v4): charcoal plates with a hairline edge, one cut corner and a small pink index mark.  python Tools/ui_flat.py"""
from PIL import Image, ImageDraw, ImageFilter
O='Assets/Resources/Pic/'; S=4
def h(c,a=255): return tuple(int(c[i:i+2],16) for i in (0,2,4))+(a,)
def shape(w,r,cut):
    """rounded square w x w (supersampled) with the lower right corner cut off"""
    m=Image.new('L',(w*S,w*S),0); d=ImageDraw.Draw(m); d.rounded_rectangle((0,0,w*S-1,w*S-1),r*S,fill=255)
    if cut: d.polygon([(w*S,(w-cut)*S),((w-cut)*S,w*S),(w*S,w*S)],fill=0)
    return m
def make(name,n,pad,r,cut,fill,edge=None,ew=1.5,mark=None,shadow=0):
    w=n-2*pad; im=Image.new('RGBA',(n*S,n*S),(0,0,0,0)); m=shape(w,r,cut); full=Image.new('L',(n*S,n*S),0); full.paste(m,(pad*S,pad*S))
    if shadow:
        sh=full.filter(ImageFilter.GaussianBlur(pad*S*.33)); im.paste((8,5,12,255),(0,0)+im.size); off=Image.new('L',(n*S,n*S),0); off.paste(sh,(0,int(pad*S*.16))); im.putalpha(off.point(lambda v:int(v*shadow)))
    if edge: im.paste(Image.new('RGBA',im.size,edge),(0,0),full)
    e=int(ew*S) if edge else 0; inner=Image.new('L',(n*S,n*S),0); k=shape(w,r,cut).resize((w*S-2*e,w*S-2*e),Image.LANCZOS); inner.paste(k,(pad*S+e,pad*S+e))
    body=Image.new('RGBA',im.size,fill)
    # replace (not blend) so that a translucent fill stays translucent
    im=Image.composite(body,im,inner)
    if mark: d=ImageDraw.Draw(im); d.rectangle((int((pad+10)*S),pad*S,int((pad+34)*S),int((pad+3)*S)),fill=mark)
    im.resize((n,n),Image.LANCZOS).save(O+name+'.png')
P=h('ff6fa8')
make('panel',160,24,7,14,h('17141c',244),h('453d4f'),1.5,P,.55)
make('panel_soft',120,16,5,10,h('17141c',214),h('ffffff',34),1.2,None,.28)
make('panel_cream',168,24,5,16,h('f3ede1'),h('b9ab98'),1.5,h('c2385f'),.5)
make('btn',110,16,5,9,h('2a2532',250),h('5a5066'),1.4,None,.18)
make('btn_h',110,16,5,9,h('362d40',255),P,1.8,None,.25)
make('btn_a',110,16,5,9,h('1c1823',255),P,1.8)
make('pink',110,16,5,9,h('d63f7c'),h('ff8fbc'),1.4,None,.2)
make('pink_h',110,16,5,9,h('e9558f'),h('ffd0e2'),1.6,None,.3)
make('slot',72,0,4,0,h('0f0d13',170),h('ffffff',26),1.2)
make('slot_h',72,0,4,0,h('2c2330',220),P,1.8)
make('field',60,0,4,0,h('f3ede1'),h('b9ab98'),1.4)
make('chip',56,0,6,0,h('ffffff'))
