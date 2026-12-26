"""Three original songs for the town festivals: python Tools/fest_music.py -> Assets/Resources/Audio/music/{arraial,marchinha,natal_vila}.ogg (instruments and mastering from music.py)."""
import sys
from music import *
def arraial():      # quadrilha: accordion, triangle, zabumba
    s=Song('arraial',126,32); A='D D A7 A7 D D A7 D'; B='G D A7 D G D A7 D'; [section(s,b,c) for b,c in ((0,A),(8,B),(16,A),(24,B))]
    a=mel('F#5/.5 F#5/.5 A5/.5 F#5/.5 D5/1 A4/1 | F#5/.5 F#5/.5 A5/.5 F#5/.5 D5/2 | E5/.5 E5/.5 G5/.5 E5/.5 C#5/1 A4/1 | E5/.5 G5/.5 E5/.5 C#5/.5 A4/2 | D5/.5 F#5/.5 A5/1 A5/.5 F#5/.5 D5/1 | F#5/.5 A5/.5 F#5/.5 D5/.5 F#5/2 | G5/.5 E5/.5 C#5/.5 E5/.5 G5/.5 E5/.5 C#5/1 | D5/1 A4/1 D5/2',8)
    b=mel('B5/1 G5/.5 B5/.5 D5/2 | A5/1 F#5/.5 A5/.5 D5/2 | G5/.5 E5/.5 C#5/.5 E5/.5 A4/1 C#5/1 | D5/.5 F#5/.5 A5/.5 F#5/.5 D5/2 | B5/.5 B5/.5 G5/1 D5/1 G5/1 | A5/.5 A5/.5 F#5/1 D5/1 F#5/1 | E5/.5 G5/.5 E5/.5 C#5/.5 A4/.5 C#5/.5 E5/1 | D5/2 -/2',8)
    s.melody('ld',sanfona,a,0,.25,.05,leg=.8); s.melody('ld',sanfona,b,8,.25,.05,leg=.85); s.melody('ld',sanfona,a,16,.22,.05,leg=.8); s.melody('ld',flute,a,16,.12,-.3,12,leg=.8,chk=False); s.melody('ld',sanfona,b,24,.25,.05,leg=.85); s.melody('ld',flute,b,24,.10,-.3,12,leg=.8,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,55); r=bassn(c,33); f=r+7 if r<38 else r-5
        for q in (.5,1.5,2.5,3.5): [s.note('gt',sanfona,m,i*4+q,.22,.055,-.35) for m in v]
        for q,m in ((0,r),(1,f),(2,r),(3,f)): s.note('bs',finger,m,i*4+q,.7,.30)
        dr(s,surdo,i,[0,1.5,2,3.5],.36,m=64,acc=[1,.6,1,.6]); dr(s,rim,i,[1,3],.09); dr(s,tri,i,[k/4 for k in range(16) if k%4!=2],.028,pan=.35,acc=[.7,.5,.6]*4)
    B_=s.bus; master(s,filt(B_['gt'],180,5000)+B_['bs']+B_['dr']+filt(B_['ld'],200,6500)+reverb(B_['ld']+B_['gt']*.5+B_['dr']*.4,1.0)*.18,1.1)
def marchinha():    # carnival march: brass, surdo on two, tambourines
    s=Song('marchinha',136,32); A='F F C7 C7 C7 C7 F F'; B='Bb F C7 F Bb F C7 F'; [section(s,b,c) for b,c in ((0,A),(8,A),(16,B),(24,B))]
    a=mel('A4/.5 C5/.5 F5/1 F5/.5 E5/.5 D5/1 | C5/1 A4/1 F4/2 | G4/.5 C5/.5 E5/1 E5/.5 D5/.5 C5/1 | Bb4/1 G4/1 C5/2 | E5/.5 E5/.5 G5/1 E5/.5 C5/.5 Bb4/1 | C5/.5 D5/.5 E5/.5 G5/.5 E5/2 | F5/1 C5/.5 A4/.5 C5/1 F5/1 | A5/1 F5/1 F5/1 -/1',8)
    b=mel('D5/.5 F5/.5 Bb5/1 F5/1 D5/1 | C5/.5 F5/.5 A5/1 F5/1 C5/1 | E5/.5 G5/.5 Bb5/1 G5/1 E5/1 | F5/1 A5/1 C5/2 | Bb5/1 F5/.5 D5/.5 F5/1 Bb4/1 | A5/1 F5/.5 C5/.5 F5/1 A4/1 | G5/.5 E5/.5 C5/.5 E5/.5 G5/1 Bb5/1 | A5/1 F5/1 F5/1 -/1',8)
    for k,(n,t) in enumerate(((a,0),(a,8),(b,16),(b,24))):
        s.melody('ld',trumpet,n,t,.25,.1,leg=.85); s.melody('l2',sanfona,n,t,.12,-.25,leg=.8,chk=False)
        if k%2: s.melody('l2',flute,n,t,.10,.35,12,leg=.85,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,56); r=bassn(c,33); f=r+7 if r<38 else r-5
        for q in (.5,1.5,2.5,3.5): [s.note('gt',nylon,m,i*4+q,.22,.10,-.3) for m in v]
        for q,m in ((0,r),(1,f),(2,r),(3,f)): s.note('bs',synbass if 0 else finger,m,i*4+q,.6,.32)
        dr(s,surdo,i,[1,3],.42,m=58); dr(s,surdo,i,[0,2],.22,m=74); dr(s,tamb,i,[0,.5,.75,1.5,2,2.5,2.75,3.5],.10,pan=-.3,acc=[1,.6,.8,.7]*2); dr(s,shaker,i,[k/4 for k in range(16)],.05,pan=.3,acc=[1,.5,.7,.5]*4); dr(s,softsn,i,[k/2 for k in range(8)],.06,acc=[.6,1]*4)
        if i%8==7: dr(s,softsn,i,[2,2.5,2.75,3,3.25,3.5,3.75],.13)
    B_=s.bus; master(s,filt(B_['gt'],200,6000)+B_['bs']+B_['dr']+B_['ld']+filt(B_['l2'],250,6500)+reverb(B_['ld']+B_['l2']+B_['dr']*.4,1.1)*.2,1.1)
def natal_vila():   # bells, flute and nylon guitar
    s=Song('natal_vila',104,32); A='C Am F G7 C Am Dm7 G7'; B='F C G7 C F C G7 C'; [section(s,b,c) for b,c in ((0,A),(8,B),(16,A),(24,B))]
    a=mel('E5/1 G5/1 E5/.5 D5/.5 C5/1 | C5/1 E5/1 A4/2 | A4/1 C5/1 F5/1 C5/1 | D5/1.5 B4/.5 G4/2 | E5/1 G5/1 C6/1 G5/1 | A5/1 E5/1 C5/2 | D5/1 F5/1 A5/1 F5/1 | G5/1 D5/1 B4/2',8)
    b=mel('A5/1 F5/1 C5/1 F5/1 | G5/1 E5/1 C5/2 | B4/1 D5/1 F5/1 D5/1 | E5/1 G5/1 E5/2 | A5/.5 A5/.5 F5/1 A5/1 C6/1 | G5/.5 G5/.5 E5/1 G5/2 | F5/1 D5/1 B4/1 D5/1 | C5/3 -/1',8)
    s.melody('ld',vibes,a,0,.27,.1); s.melody('ld',vibes,b,8,.27,.1); s.melody('ld',flute,a,16,.20,-.1); s.melody('ld',vibes,a,16,.10,.3,12,chk=False); s.melody('ld',flute,b,24,.18,-.1); s.melody('ld',vibes,b,24,.16,.25,chk=False)
    for i,o,l,c in each(s):
        v=voice(c,55); r=bassn(c,36)
        for k in range(8): s.note('gt',nylon,([r+12]+v+v[::-1]+v)[k],i*4+k/2,.8,.15,-.25)
        for m in v: s.note('pd',pad,m,i*4,4.1,.045)
        s.note('bs',upright,r,i*4,1.8,.26); s.note('bs',upright,r+7 if r<41 else r-5,i*4+2,1.8,.2)
        for q in range(4): s.note('dr',tri,60,i*4+q,.5,.030,.4)
        dr(s,shaker,i,[k/2 for k in range(8)],.05,pan=.3,acc=[1,.6]*4)
    B_=s.bus; master(s,B_['gt']+filt(chorus(B_['pd']),200,2400)+B_['bs']+B_['dr']+B_['ld']+reverb(B_['ld']+B_['gt']*.5+B_['dr'],2.2)*.3,.9,tgt=-17.0)
if __name__=='__main__':
    for f in (arraial,marchinha,natal_vila):
        if len(sys.argv)<2 or f.__name__ in sys.argv[1:]: f()
