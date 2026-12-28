"""Builds the PDF guide.  python Tools/guide/guide.py <dump.tsv> <story.md> <pictures folder> <out.pdf>     (story.md is written by the self-test and the story data)"""
import sys,re,os,html,subprocess,tempfile
dump,story,pics,out=sys.argv[1:5]; here=os.path.dirname(os.path.abspath(__file__)); root=os.path.dirname(os.path.dirname(here))
rows=[l.rstrip('\n').split('\t') for l in open(dump,encoding='utf-8')]
def brl(v): return 'R$\u00a0'+format(int(float(v)),',').replace(',','.')
def pct(v): v=float(v.replace(',','.')); return '+%d%%'%round(v*100) if v else ''
mods='| Kit | Preço | Efeito | Observação |\n|---|---|---|---|\n'
for r in rows:
    if r[0]=='MOD':
        ef=[x for x in (pct(r[4]) and pct(r[4])+' de potência',pct(r[5]) and pct(r[5])+' de aderência',pct(r[6]) and pct(r[6])+' de freio') if x]; obs=r[9]; obs+=' Precisa do turbo.' if r[8]=='turbo' else ''; obs+=' Serve em moto.' if r[7]=='True' else ''
        mods+='| **%s** | %s | %s | %s |\n'%(r[2],brl(r[3]),'<br>'.join(ef) or '-',obs)
cars='| Carro | Ano | Potência | Peso | Tração |\n|---|---|---|---|---|\n'
for r in sorted((r for r in rows if r[0]=='CAR'),key=lambda r:float(r[5])): cars+='| **%s** | %s | %s cv | %s kg | %s |\n'%(r[2],r[3],r[5],r[6].split('.')[0],{'RWD':'traseira','FWD':'dianteira','AWD':'integral','FF':'dianteira','FR':'traseira','RR':'traseira'}.get(r[7],r[7]))
toc=[]
def inline(t):
    t=html.escape(t,quote=False).replace('&lt;br&gt;','<br>'); t=re.sub(r'\*\*(.+?)\*\*',r'<b>\1</b>',t); t=re.sub(r'(?<!\*)\*([^*]+)\*(?!\*)',r'<i>\1</i>',t); return re.sub(r'`([^`]+)`',r'<kbd>\1</kbd>',t)
def md(txt,part):
    o=[]; L=txt.split('\n'); i=0; lst=None
    def close():
        nonlocal lst
        if lst: o.append('</%s>'%lst); lst=None
    while i<len(L):
        l=L[i].rstrip()
        m=re.match(r'^(#{1,4}) (.+)',l)
        if m:
            close(); n=len(m.group(1)); a='h%d'%len(toc); toc.append((n,m.group(2),a,part)); o.append('<h%d id="%s">%s</h%d>'%(n,a,inline(m.group(2)),n))
        elif l.startswith('|') and i+1<len(L) and re.match(r'^\|[-| :]+\|$',L[i+1].strip()):
            close(); hd=[c.strip() for c in l.strip('|').split('|')]; o.append('<table><thead><tr>'+''.join('<th>%s</th>'%inline(c) for c in hd)+'</tr></thead><tbody>'); i+=2
            while i<len(L) and L[i].startswith('|'): o.append('<tr>'+''.join('<td>%s</td>'%inline(c.strip()) for c in L[i].strip().strip('|').split('|'))+'</tr>'); i+=1
            o.append('</tbody></table>'); continue
        elif l.startswith('> '): close(); o.append('<div class="box aviso"><p>%s</p></div>'%inline(l[2:]))
        elif l.startswith(':::'):
            close(); k=l[3:].strip(); o.append('<div class="box %s">'%k if k else '</div>')
        elif re.match(r'^!\[',l): m=re.match(r'^!\[(.*?)\]\((.+?)\)',l); close(); o.append('<figure><img src="%s"><figcaption>%s</figcaption></figure>'%('file:///'+os.path.abspath(os.path.join(pics,m.group(2))).replace('\\','/'),inline(m.group(1))))
        elif re.match(r'^\s*[-*] ',l):
            if lst!='ul': close(); o.append('<ul>'); lst='ul'
            o.append('<li>%s</li>'%inline(re.sub(r'^\s*[-*] ','',l)))
        elif re.match(r'^\s*\d+\. ',l):
            if lst!='ol': close(); o.append('<ol>'); lst='ol'
            o.append('<li>%s</li>'%inline(re.sub(r'^\s*\d+\. ','',l)))
        elif not l.strip(): close()
        else: close(); o.append('<p>%s</p>'%inline(l))
        i+=1
    close(); return '\n'.join(o)
raw=open(story,encoding='utf-8').read(); raw=re.sub(r'^\d+\. (\.\.\.|…)\s*\n','',raw,flags=re.M); raw=re.sub(r'serviço [a-z]{1,3}\d+ \("([^"]+)"\)',r'serviço "\1"',raw)   # internal names out
def pic(before,f,cap):
    global raw
    if before in raw: raw=raw.replace(before,'![%s](%s)\n\n%s'%(cap,f,before),1)
pic('## Onde estão as pessoas','centro.jpg','O Centro, com a Farmácia Vida Longa e a Turbo & Cia.'); pic('## O que cada loja faz por você','encontro.jpg','O encontro de carros, todo dia das 19h às 4h.'); pic('## Missões principais, em ordem','igreja.jpg','A praça e a igreja da Vila Kawaii.'); pic('### V1. ','cantina.jpg','A Cantina da Nonna Ivete, onde a segunda metade da história se resolve à mesa.')
pic('## Vale do Apito','vale.jpg','A Usina Boa Esperança, fechada desde 1987.'); pic('### Pista do Barro','barro.jpg','A Pista do Barro, com o Zito no cronômetro das 8h às 18h.'); pic('## Cabine de pintura e dinamômetro','cabine.jpg','A cabine: tudo aparece na hora, no carro de verdade.'); pic('### Achados','achado.jpg','Um dos seis achados, atrás do moinho velho.'); pic('### Corujas da Serra','corujas.jpg','As Corujas se encontram no Mirante, das 21h às 3h.')
num=[0]
def head(m):
    if m.group(2)=='TUTORIAL' or num[0]: num[0]+=1
    return '### %s%s'%('%d. '%num[0] if num[0] and num[0]<=MAIN else '',m.group(3))
MAIN=len(re.findall(r'^### ',raw[raw.index('## Missões principais'):raw.index('## Histórias dos vizinhos')],flags=re.M)); raw=re.sub(r'^###( )([A-Z0-9_]+)\. (.+)$',head,raw,flags=re.M)
raw=re.sub(r'^####( )([A-Z0-9_]+)\. ',r'#### ',raw,flags=re.M); cnt=[0]
def row(m): cnt[0]+=1; return '| %d |'%cnt[0]
raw=re.sub(r'^\| [a-z]{1,3}\d+ \|',row,raw,flags=re.M); raw=re.sub(r'R\$ (\d)(\d{3})\b',r'R$ \1.\2',raw).replace('R$ ','R$\u00a0').replace('| Mão de obra |','| Valor |')
raw=raw.replace('; won_any','; ter vencido uma corrida'); raw=re.sub(r'^(\d+\. )([a-zà-ú])',lambda m:m.group(1)+m.group(2).upper(),raw,flags=re.M)
body=md(raw,1); tech=md(open(os.path.join(here,'motor.md'),encoding='utf-8').read().replace('@@MODS@@',mods).replace('@@CARS@@',cars),2)
def url(p): return 'file:///'+os.path.abspath(p).replace('\\','/')
f=os.path.join(root,'Assets','Resources','Fonts'); fonts={n.lower():n for n in os.listdir(f)}
def font(*k): return next((url(os.path.join(f,fonts[n])) for n in fonts if all(x in n for x in k) and n.endswith(('.ttf','.otf'))),'')
index=''.join('<a class="t%d" href="#%s"><span>%s</span></a>'%(n,a,inline(t)) for n,t,a,p in toc if n<=3)
cover=next((url(os.path.join(pics,n)) for n in ('capa.jpg','capa.png') if os.path.exists(os.path.join(pics,n))),'')
page='''<!doctype html><html lang="pt-BR"><meta charset="utf-8"><title>Oficina Kawaii: guia do jogo</title><style>
@font-face{font-family:C;src:url("%s");font-weight:400}@font-face{font-family:C;src:url("%s");font-weight:700}@font-face{font-family:D;src:url("%s");font-weight:700}
@page{size:A4;margin:17mm 16mm 17mm}@page:first{margin:0}*{box-sizing:border-box}body{font:10.4pt/1.5 C,sans-serif;color:#2b1d2c;margin:0;-webkit-print-color-adjust:exact;print-color-adjust:exact}
.cover{height:296.5mm;position:relative;background:#1d1420 center/cover no-repeat;color:#fff;break-after:page;overflow:hidden}.cover:after{content:"";position:absolute;inset:0;background:linear-gradient(180deg,rgba(20,10,25,.10) 35%%,rgba(20,10,25,.92) 82%%)}.cover div{position:absolute;left:18mm;right:18mm;bottom:22mm;z-index:1}.cover img{width:112mm;display:block;margin-bottom:6mm}.cover h1{font:700 30pt/1.1 D;margin:0;color:#fff;border:0;padding:0;break-before:auto}.cover p{font-size:13pt;margin:3mm 0 0;color:#ffd3e4}
h1,h2,h3{font-family:D,sans-serif;line-height:1.15;break-after:avoid}h1{font-size:25pt;color:#c22c6d;margin:0 0 5mm;padding-bottom:2.5mm;border-bottom:2px solid #ff7fb5;break-before:page}h2{font-size:15.5pt;color:#5a2350;margin:7mm 0 2mm}h3{font-size:12.5pt;color:#c22c6d;margin:5mm 0 1mm}h4{font:700 11.4pt D;color:#c22c6d;margin:4mm 0 .5mm;break-after:avoid}
p{margin:0 0 2.3mm}ul,ol{margin:0 0 2.6mm;padding-left:5.5mm}li{margin:.5mm 0}table{border-collapse:collapse;width:100%%;margin:2mm 0 4mm;font-size:9.2pt;line-height:1.35}th{text-align:left;background:#5a2350;color:#fff;padding:1.6mm 2.2mm;font-weight:700}td{padding:1.4mm 2.2mm;border-bottom:.3mm solid #ecd9e2;vertical-align:top}tr{break-inside:avoid}tbody tr:nth-child(even){background:#fdf4f8}
kbd{font:700 8.6pt C;background:#2b1d2c;color:#fff;border-radius:2px;padding:.2mm 1.4mm}.box{border-left:3px solid #ff7fb5;background:#fff0f6;padding:2.5mm 4mm 1mm;margin:3mm 0;break-inside:avoid}.box.aviso{border-color:#e8942c;background:#fff6e8}figure{margin:3mm 0 4mm;break-inside:avoid}figure img{width:100%%;border-radius:2mm;display:block}figcaption{font-size:8.6pt;color:#7a5f74;margin-top:1mm}
.toc{columns:3;column-gap:7mm}.toc .t3{padding-left:3mm;font-size:8.2pt;margin:.35mm 0;color:#5b4457}.toc a{display:block;color:inherit;text-decoration:none;break-inside:avoid;line-height:1.3}.toc .t1{font:700 12.5pt D;color:#c22c6d;margin:3mm 0 .8mm}.toc .t2{margin:1.6mm 0 .4mm;font:700 9.6pt C;color:#5a2350}
</style><section class="cover" style="background-image:url('%s')"><div><img src="%s"><h1>Guia do jogo</h1><p>A história, as missões na ordem certa e como preparar um motor</p></div></section>
<h1>Conteúdo</h1><nav class="toc">%s</nav>%s%s</html>'''%(font('barlow-medium'),font('barlow-semibold'),font('barlowcondensed-bold'),cover,url(os.path.join(root,'Assets','Resources','Pic','logo.png')),index,body,tech)
h=os.path.join(tempfile.gettempdir(),'guia_oficina.html'); open(h,'w',encoding='utf-8').write(page); edge=r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
subprocess.run([edge,'--headless=new','--disable-gpu','--user-data-dir='+os.path.join(tempfile.gettempdir(),'edge_guia'),'--no-pdf-header-footer','--allow-file-access-from-files','--print-to-pdf='+os.path.abspath(out),url(h)],timeout=90,capture_output=True); print(os.path.getsize(out)//1024,'KB')
