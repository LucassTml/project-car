# fills MirrorFix.Table from the last mirfit log
python -I - "$1" <<'P'
import sys,re
rows=[l.split('ROW',1)[1].strip() for l in open(sys.argv[1],encoding='utf-8') if l.startswith('ROW')]
p='Assets/Scripts/Cars/MirrorFix.cs'; s=open(p,encoding='utf-8',newline='').read()
a=s.index('float[]> {\n')+len('float[]> {\n'); b=s.index('    };\n',a); s=s[:a]+'        '+'\n        '.join(rows)+'\n'+s[b:]; open(p,'w',encoding='utf-8',newline='').write(s); print(len(rows))
P
