#!/usr/bin/env python3
# Collects every player-facing Portuguese string (code + data) into Tools/lang/pt.tsv:  <escaped text> TAB <source file>
# Composed strings ("Faltam " + n + ". " + x, $"...") become patterns with {0} {1}. Run from anywhere.
import os, re, io, glob
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SKIPFILE = re.compile(r'(Test|^V\d|^Dev|^ZFight|^Lang)', re.I)
# calls whose string arguments are never shown
NOCALL = set('Hex Load LoadAll Find FindChild Log LogWarning LogError Play At Loop Node Shader Register Contains StartsWith EndsWith IndexOf Replace Split Trim TrimEnd Equals GetKey Parse TryGetValue ContainsKey Remove Spot Seen Done Flag Pic Img Icon Tex Mat Clip Exists React Emote Emote2 Combine Format_ GetFloat GetInt SetFloat SetInt SetColor SetTexture PropertyToID Find_ EnableKeyword DisableKeyword CompilerServices Run_ Seat Anim Trigger Sound Ambient Key_ Convo Pool Body Face Expr On_ Id Frac'.split())
NOCALL -= {'Seat'}
TOK = re.compile(r'''(?P<c>//[^\n]*|/\*.*?\*/)|(?P<v>\$@"(?:[^"]|"")*"|@\$"(?:[^"]|"")*"|@"(?:[^"]|"")*")|(?P<i>\$"(?:\\.|\{\{|\{(?:[^{}"]|"(?:\\.|[^"\\])*"|\{[^{}]*\})*\}|[^"\\{])*")|(?P<s>"(?:\\.|[^"\\\n])*")|(?P<h>'(?:\\.[^']*|[^'\\])')|(?P<w>[A-Za-z_]\w*|\d[\w.]*)|(?P<o>\+\+|\+=|==|!=|=>|<=|>=|&&|\|\||\?\?|\?\.|::|[^\s])''', re.S)
ESC = {'n':'\n','t':'\t','r':'','"':'"','\\':'\\',"'":"'",'0':''}
def unq(t):
    if t.startswith('@'): return t[2:-1].replace('""','"')
    return re.sub(r'\\(u[0-9a-fA-F]{4}|.)', lambda m: chr(int(m.group(1)[1:],16)) if m.group(1)[0]=='u' else ESC.get(m.group(1), m.group(1)), t[1:-1])
def lex(src):
    out=[]
    for m in TOK.finditer(src):
        k=m.lastgroup
        if k=='c': continue
        out.append((k,m.group()))
    return out
OPEN={')':'(',']':'[','}':'{'}
def back(T,i):  # start index of the operand ending at i
    j=i
    while j>=0:
        k,v=T[j]
        if v in (')',']'):
            d=0
            while j>=0:
                if T[j][1]==v: d+=1
                elif T[j][1]==OPEN[v]:
                    d-=1
                    if d==0: break
                j-=1
            if j>0 and (T[j-1][0]=='w' and T[j-1][1] not in ('return','case') or T[j-1][1] in (')',']','>')): j-=1; continue
            return max(j,0)
        if k in ('w','s','i','v','h'):
            if j>0 and T[j-1][1] in ('.','?.'): j-=2; continue
            return j
        return j+1
    return 0
def fwd(T,i):  # end index (inclusive) of the operand starting at i
    j=i; n=len(T)
    while j<n and T[j][1] in ('-','!'): j+=1
    if j<n and T[j][1]=='new': j+=1
    def skip(j):
        o=T[j][1]; c={'(':')','[':']','{':'}'}[o]; d=0
        while j<n:
            if T[j][1]==o: d+=1
            elif T[j][1]==c:
                d-=1
                if d==0: break
            j+=1
        return j
    if j<n and T[j][1]=='(': j=skip(j)
    while j+1<n:
        v=T[j+1][1]
        if v in ('.','?.'): j+=2
        elif v in ('(','[','{'):
            if v=='{': break
            j=skip(j+1)
        else: break
    return min(j,n-1)
def interp(t):
    s=t[t.index('"')+1:-1]; out=''; i=0; n=0
    while i<len(s):
        if s[i:i+2] in ('{{','}}'): out+=s[i]; i+=2
        elif s[i]=='{':
            d=0
            while i<len(s):
                d+=(s[i]=='{')-(s[i]=='}'); i+=1
                if d==0: break
            out+='{%d}'%n; n+=1
        elif s[i]=='\\': out+=ESC.get(s[i+1],s[i+1]); i+=2
        else: out+=s[i]; i+=1
    return out
def caller(T,i):  # name of the call/indexer that directly encloses token i
    d=0; j=i-1
    while j>=0 and i-j<200:
        v=T[j][1]
        if v in (')',']','}'): d+=1
        elif v in ('(','[','{'):
            if d==0:
                return (T[j-1][1] if j>0 else ''), v, sum(1 for x in range(j+1,i) if T[x][1]==',')
            d-=1
        elif v==';' and d==0: break
        j-=1
    return '', '', 0
def strings_of(src):
    T=lex(src); used=set(); res=[]
    for i,(k,v) in enumerate(T):
        if k not in 'siv' or i in used: continue
        # walk the + chain
        a=i
        while a-1>0 and T[a-1][1]=='+': a=back(T,a-2)
        parts=[]; j=a; guard=0
        while True:
            e=fwd(T,j); parts.append((j,e))
            if e+2<len(T) and T[e+1][1]=='+': j=e+2
            else: break
        if not any(s<=i<=e for s,e in parts): parts=[(i,i)]
        pat=''; n=0; lit=False
        for s,e in parts:
            kk,vv=T[s]
            if s==e and kk in 'sv': used.add(s); pat+=unq(vv); lit=True
            elif s==e and kk=='i': used.add(s); q=interp(vv); 
            elif s==e and kk=='h': pat+=unq(vv) if len(vv)<=4 else ''
            else: pat+='\x01%d\x02'%n; n+=1
            if s==e and kk=='i':
                pat+=re.sub(r'\{(\d+)\}',lambda m:'\x01%d\x02'%(n+int(m.group(1))),q); n+=len(re.findall(r'\{\d+\}',q)); lit=True
        if not lit: continue
        m=[0]
        def num(_):
            x='{%d}'%m[0]; m[0]+=1; return x
        pat=re.sub('\x01\\d+\x02',num,pat)
        prev=T[a-1][1] if a>0 else ''
        nxt=T[parts[-1][1]+1][1] if parts[-1][1]+1<len(T) else ''
        if prev in ('==','!=','case') or nxt in ('==','!='): continue
        name,br,argi=caller(T,a)
        if br=='[' and name!='new' and name not in (']','=',','): continue
        if br=='(' and name in NOCALL: continue
        if br=='(' and name in ('Text','Sign') and False: pass
        res.append(pat)
    return res
WORDS=set('agora aberto aberta fechado fechada hoje amanhã ontem sim não novo nova usado usada bom boa ruim cheio cheia vazio vazia solto solta apertado apertada motor roda pneu freio porta capô banco mala caçamba bagageiro óleo água gasolina etanol diesel aditivo fluido vela bobina bateria radiador filtro correia junta cabeçote bloco pistão biela anel mola disco pastilha tambor lona amortecedor cabo mangueira parafuso porca chave macaco cavalete pintura farol lanterna vidro para-choque paralama escapamento carburador distribuidor alternador embreagem câmbio diferencial volante dia dias hora horas semana semanas min minutos segundos vez vezes peça peças carro carros moto motos cliente clientes serviço serviços reais de da do em no na com sem para por ou e a o um uma falta faltam pronto pronta feito feita entregue pago paga grátis livre ocupado ligado desligado alto baixo esquerda direita frente trás dianteiro dianteira traseiro traseira leve pesado manhã tarde noite domingo segunda terça quarta quinta sexta sábado ponto marcha ré neutro neto neta vô vó gol fusca'.split())
def keep(s):
    t=re.sub(r'<[^>]*>|\{\d+\}|\[[^\]]{1,12}\]',' ',s).strip()
    if not re.search(r'[A-Za-zÀ-ÿ]{2}',t) and t not in ('e','a','o','é'): 
        if not re.search(r'[A-Za-zÀ-ÿ]',t) or len(s)<3 or '{' not in s: return False
    if re.fullmatch(r'[0-9a-fA-F]{6}([0-9a-fA-F]{2})?',t): return False
    if ' ' not in t and re.search(r'[\\/]|\.(txt|json|png|ogg|wav|cs|exe|zip)$|_',t): return False
    if re.fullmatch(r'[a-z0-9.:+\-#]+',t) and t not in WORDS and s==t: return False
    if re.fullmatch(r'[a-z]+[A-Z]\w*',t): return False   # camelCase ids
    if re.fullmatch(r'(-?\d+(\.\d+)?[ ,;]*)+',t): return False
    return True
def esc(s): return s.replace('\\','\\\\').replace('\n','\\n').replace('\t','\\t')
def pieces(s):
    if '|' in s:
        for p in s.split('|'):
            p=p.strip()
            if p: yield p
    else: yield s.strip() if s.strip() else s
def talk(src):
    for raw in src.split('\n'):
        s=raw.strip().lstrip('\ufeff')
        if not s or s[0] in '#@-=': continue
        def tail(s,a,b):
            if s.endswith(b) and a in s: return s[:s.rindex(a)].strip()
            return s
        if s[0]=='%': s=s[s.index(' ')+1:].strip() if ' ' in s else ''
        if s.startswith('?'):
            yield tail(tail(s.lstrip('?').strip(),'[',']'),'{','}'); continue
        s=tail(s,'[',']'); k=s.find(':')
        yield s[k+1:].strip() if 0<=k<=24 else s
def collect():
    out={}
    def add(t,f):
        for p in pieces(t):
            if keep(p) and p not in out: out[p]=f
    for f in sorted(glob.glob(ROOT+'/Assets/Resources/Voice/_talk/*.txt')):
        for t in talk(io.open(f,encoding='utf-8-sig').read()): add(t,'talk/'+os.path.basename(f))
    for f in sorted(glob.glob(ROOT+'/Assets/Scripts/**/*.cs',recursive=True)):
        b=os.path.basename(f)
        if SKIPFILE.search(b): continue
        for t in strings_of(io.open(f,encoding='utf-8-sig').read()): add(t,os.path.relpath(f,ROOT+'/Assets/Scripts').replace('\\','/'))
    for l in io.open(ROOT+'/Assets/Resources/Text/creditos.txt',encoding='utf-8-sig').read().split('\n'):
        if l.strip(): add(l.strip(),'creditos')
    f=ROOT+'/Assets/Resources/Text/novidades.txt'
    for l in io.open(f,encoding='utf-8-sig').read().split('\n'):
        l=l.strip()
        if l.startswith('#'): add(l.split('|')[-1].strip(),'novidades')
        elif l: add(l.lstrip('-').strip(),'novidades')
    return out
if __name__=='__main__':
    o=collect()
    with io.open(ROOT+'/Tools/lang/pt.tsv','w',encoding='utf-8',newline='\n') as w:
        for t,f in o.items(): w.write(esc(t)+'\t'+f+'\n')
    print(len(o),'strings,',sum(len(t) for t in o),'chars')
