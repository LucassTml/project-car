"""Exact replacements in files, safe for both kinds of line endings: sub(path, [(old, new), ...]); every old text must be there once."""
def sub(p,pairs):
    s=open(p,encoding='utf-8',newline='').read(); crlf='\r\n' in s; s=s.replace('\r\n','\n'); bad=0
    for a,b in pairs:
        n=s.count(a)
        if n!=1: print('!!',p,n,a[:110]); bad+=1; continue
        s=s.replace(a,b)
    if bad: raise SystemExit(1)
    open(p,'w',encoding='utf-8',newline='').write(s.replace('\n','\r\n') if crlf else s)
