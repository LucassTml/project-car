"""Writes Tools/guide_story.md from TestOutput/guide_data.txt (made by the game: ./cam.sh out "x,0,2,0,0,0,10;wait:3;do:story_guide;wait:1"), so the guide always matches the data."""
import re,os
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'); L=open(R+'/TestOutput/guide_data.txt',encoding='utf-8').read().split('# JOBS\n')
src=open(R+'/Assets/Scripts/Story/Cast.cs',encoding='utf-8').read(); N={m[1]:m[2] for m in re.finditer(r'\bP\("(\w+)", "([^"]+)"',src)}; W={m[1]:m[2] for m in re.finditer(r'\bP\("(\w+)", "[^"]+", "[^"]*", "\w+", "([^"]*)"',src)}
for m in re.finditer(r'X\("(\w+)", "\w+", "([^"]+)", "[^"]*", "\w+", "([^"]*)"',src): N[m[1]]=m[2]; W[m[1]]=m[3]
Q=[]; 
for b in re.split(r'(?m)^## ',L[0])[1:]:
    l=b.strip().split('\n'); f=[x.strip() for x in l[0].split(' | ')]; id,kind,title,who,where,need,pay=(f+['']*7)[:7]; Q.append(dict(id=id,kind=kind,title=title,who=who,where=where,need=need[4:].strip(),pay=pay,desc=l[1],steps=[x[3:] for x in l[2:] if x.startswith(' - ')]))
T={q['id']:q['title'] for q in Q}; J=[ [x.strip() for x in l.split(' | ')] for l in L[1].strip().split('\n')]; JT={j[0]:j[6] for j in J}
MOD=dict(escape='escape esportivo',freios='freios maiores',intercooler='intercooler',nitro='nitro',pneus='pneus macios',suspensao='suspensão esportiva',turbo='kit turbo',weber='kit de admissão e acerto')
FAULT=dict(air='filtro de ar sujo: troque',alt='alternador fraco: troque',battery='bateria morta: troque',belt='correia V frouxa ou gasta: troque e regule a tensão',brakes='pastilhas da frente gastas',brakesrear='freio traseiro gasto',carbjets='giclês do carburador sujos ou errados',clutch='disco de embreagem gasto',coil='bobina fraca: troque',coilpack='bobina múltipla fraca: troque',cooler='radiador de óleo sujo ou vazando',dist='distribuidor com defeito',exhaust='escapamento furado',fan='ventoinha queimada',filterfuel='filtro de combustível entupido',fuelpump='bomba de combustível fraca',gasket='junta do cabeçote queimada',gato='um gato no cofre: abra e olhe',gearbox='câmbio gasto',goiaba='uma goiaba no escapamento: tire',head='cabeçote empenado e junta queimada',hose='mangueira do radiador furada: troque e complete a água',ign='ponto de ignição errado: acerte pelo manual',intake='entrada falsa de ar no coletor: aperte ou troque',knock='bronzina de biela batendo',mains='bronzinas de mancal gastas',mix='mistura rica demais: regule',moeda='uma moeda na roda: tire',oil='óleo velho: troque óleo e filtro',oilwrong='óleo da viscosidade errada: troque',perereca='uma perereca no motor: tire com carinho',piston='pistão e anéis gastos',plug1='uma vela ruim: troque',plugs='velas gastas: troque todas',radiator='radiador entupido',sensor='sensor de rotação ou injeção com defeito',shocks='amortecedores da frente gastos',shocksrear='amortecedores de trás gastos',shroud='falta a chapa ou defletor da ventilação',starter='motor de partida fraco',thermo='válvula termostática presa: troque',timing='correia dentada fora do ponto: alinhe as marcas',timingold='correia dentada velha: troque e ponha no ponto',valvecover='tampa de válvulas vazando: junta nova',waterpump="bomba d'água gasta: troque",wheels='rodas soltas: aperte no torque',wires='cabos de vela fora de ordem: siga a ordem de ignição',wiresold='cabos de vela velhos: troque')
def cond(n):
    o=[]
    for c in [x.strip() for x in n.split(',') if x.strip()]:
        if c.startswith('done='): o.append('depois de "%s"'%T[c[5:]])
        elif c.startswith('sj>='): o.append('%s serviços da campanha feitos'%c[4:])
        elif c.startswith('job_'): o.append('depois do serviço %s ("%s")'%(c[4:],JT.get(c[4:],'')))
        elif c.startswith('seen='): o.append('depois de conversar com %s no Encontro (conversa nº %s)'%(N[c[5:].split('_')[0]],c[-1]))
        elif c.startswith('day>='): o.append('a partir do dia '+c[5:])
        elif c.startswith('rep>='): o.append('reputação '+c[5:])
        elif c.startswith('ch>='): o.append('capítulo '+c[4:])
        else: o.append({'wheels':'ter um carro seu que já funcionou','golruns':'o Gol já deu a primeira partida','bought':'já ter comprado um carro'}.get(c,c))
    return '; '.join(o) or 'desde o começo'
def pay(p):
    m=re.match(r'R\$ (\d+) rep (\d+) amizade (\d+)',p); o=[]
    if int(m[1]): o.append('R$ '+format(int(m[1]),',').replace(',','.'))
    if int(m[2]): o.append('+%s de reputação'%m[2])
    if int(m[3]): o.append('+%s de amizade'%m[3])
    return ', '.join(o)
XTRA=dict(tutorial='pagamento do conserto e a lição "ignição"',c1a='dois serviços pagos',gol='o Gol do Vovô funcionando',c6='o Opala amarelo da Equipe 27',h_banco='R$ 2.000 a menos na dívida',h_leilao='um VW Voyage (o lance sai do seu bolso)',v2='R$ 500 a menos na dívida',v6='R$ 600 a menos na dívida',a_quiz='R$ 60 por resposta certa',c_freio='chaveiro de pistão',l_livros='livro de poesia',l_volta='vale um treino: você cansa pela metade no dia',a_pesca='a vara de pescar fica com você')
FIX=dict(tutorial=['Fale com a Dona Tereza, aceite o serviço e abra o capô do Fusca.','Consulte o livro na página da bobina, pegue a chave e solte a bobina.','Abra a caixa, ponha a bobina nova e aperte no torque.','Entre no carro, ligue o motor, desligue e devolva a chave para ela.'],
 gol=['Dicas: perto do motor, a tarefa diz que tipo de peça falta. [T] pede a próxima dica: tipo, nome, depois o motivo e a página do manual.','Atenção: as bronzinas de mancal da prateleira estão gastas (22%) e as de biela não vieram. Compre as duas antes de fechar o virabrequim e os pistões.','Motor no suporte da oficina, parte de baixo: bronzinas, virabrequim e pistões.','Bomba de óleo, cárter, junta 1.8 e cabeçote.','Comando, polias, correia dentada no ponto e correia V.','Volante, embreagem, câmbio e velas frias (o motor é a etanol).','Use a girafa para pôr o motor no Gol.','Termine o que a lista na tela pedir, ponha óleo, água e etanol, e dê a primeira partida.'],
 bolo=['Fale com a Yuki na padaria.','Pegue o bolo na mesinha, na porta da padaria, e ponha na Kombi pelo lado do passageiro (E).','Dirija até o cassino sem freada brusca. Se o bolo quebrar, tem outro esperando na padaria.','Pare perto do cassino, tire o bolo da Kombi e entregue para a Sakura.','Converse com a Sakura.'],
 feira=['Atenda a ligação da Lara.','Busque a Kombi na avenida de trás e traga até a oficina devagar, sem deixar ferver (olhe a temperatura na tela).','Avise a Lara.'],
 c9=['Prepare um carro seu com kit turbo, freios maiores e suspensão esportiva, e motor inteiro.','Vença uma corrida da Liga com esse carro.','Leve o mesmo carro até o Mirante da Capivara.','Fale com a Kaori, no autódromo.','Fale com o Vovô, na oficina.'],
 tempo=['Fale com a Rafa.','Dê a volta no quarteirão com o Chevette dela, passando pelos pontos, em até 95 segundos.','Devolva o carro.'], entregas=['Fale com a Duda.','Ponha as três encomendas no bagageiro da moto dela.','Entregue no Bar do Zé, na padaria e no cassino antes do fim do prazo.','Conte para a Duda.'], divida=['Pague os R$ 15.000 do IPTU no banco do computador, aos poucos. Algumas missões abatem parte.'])
def step(t):
    t=re.sub(r'\{Entre num carro seu que esteja funcionando\.\}','',t); m=re.search(r'\{(.*?)\}\s*$',t); note=m[1] if m else ''; t=re.sub(r'\s*\{.*?\}\s*$','',t).strip()
    t=re.sub(r'\[(\d+) s\]',r'(tempo: \1 segundos)',t); t=re.sub(r'\[carga: (.*?)\]',r'(carga frágil: \1; dirija macio)',t); t=t.replace('[passageira]','(ela vai com você; dirija macio)').replace('[noite]','(só depois das 19h)'); t=re.sub(r'\[rival: (\w+)\]',lambda m:'(corrida contra um %s)'%m[1].capitalize(),t); t=t.replace(' > ',' → ')
    return t+((' '+note) if note and note not in t else '')
def show(q,lv='###'):
    o='%s %s. %s\n'%(lv,q['id'].upper(),q['title']); w=q['where'] or W.get(q['who'],''); 
    if q['who']: o+='**Quem:** %s%s. '%(N[q['who']],' ('+w+')' if w else '')
    o+='**Quando:** %s.\n\n*%s*\n\n'%(cond(q['need']),q['desc']); last=None; k=0; rows=[]
    for s in FIX.get(q['id']) or [step(x) for x in q['steps']]:
        if s==last: rows[-1][1]+=1; continue
        last=s; rows.append([s,1])
    for i,(s,c) in enumerate(rows): o+='%d. %s%s\n'%(i+1,s,' (%d vezes)'%c if c>1 else '')
    p=', '.join(x for x in (pay(q['pay']),XTRA.get(q['id'],'')) if x)
    return o+'\n**Recompensa:** %s.\n\n'%(p or 'a história continua')
G=lambda k:[q for q in Q if q['kind']==k]
o=open(R+'/Tools/guide_intro.md',encoding='utf-8').read().strip()+'\n\n## Missões principais, em ordem\n\nCada capítulo começa sozinho quando a condição é cumprida. O objetivo aparece na tela e no mapa. Os "serviços da campanha" são os consertos que chegam por e-mail ou pela porta (lista no fim).\n\n'
o+=''.join(show(q) for q in G('principal')); o+='## Capítulos do Centro, da igreja e do comércio (principais, novos)\n\nEles correm ao lado da história, um de cada vez. Num jogo salvo antigo, começam do primeiro e não travam nada.\n\n'+''.join(show(q) for q in G('principal-nova'))
o+='## Histórias dos vizinhos\n\nTambém começam sozinhas, no máximo três ao mesmo tempo.\n\n'+''.join(show(q) for q in G('historinha'))
o+='## Missões secundárias\n\nQuem tem uma missão fica com um "!" em cima da cabeça. Elas também estão no caderno [J] e no quadro da oficina. Se falhar, dá para tentar de novo.\n\n'
for k,n in [('historia','História e pistas do Vovô'),('entrega','Entregas e caronas'),('corrida','Corridas e perseguições'),('carro','Carro preparado ou para consertar'),('ape','A pé e curiosas'),('bico','Bicos (podem ser repetidos)')]: o+='### '+n+'\n\n'+''.join(show(q,'####') for q in G(k))
o+='## Serviços da campanha\n\nChegam por e-mail no computador da oficina. Aceite, espere o carro, converse, conserte, ligue o motor e devolva a chave. O valor é a mão de obra; as peças entram na conta do cliente.\n\n| Nº | Cliente | Assunto | O que é | Mão de obra | Quando |\n|---|---|---|---|---|---|\n'
for j in J:
    if j[0]=='tutorial': continue
    f=[('instalar '+MOD[x[4:]] if x.startswith('kit_') else FAULT.get(x,x)) for x in j[3].split('+')]; o+='| %s | %s | %s | %s | %s | %s |\n'%(j[0],j[1],j[6],'; '.join(f),j[4],cond(j[5][4:].strip()) if j[5][4:].strip() else 'na ordem')
open(R+'/Tools/guide_story.md','w',encoding='utf-8',newline='\n').write(o); print(len(o),{k:len(G(k)) for k in set(q['kind'] for q in Q)})
