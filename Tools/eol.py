"""Gives every changed file the line endings it has in git (even mixed ones), so diffs and merges only show real changes."""
import subprocess, difflib, os
root=subprocess.check_output(['git','rev-parse','--show-toplevel'],text=True).strip(); os.chdir(root)
for f in subprocess.check_output(['git','diff','--name-only','--','*.cs','*.md','*.txt','*.py','*.sh'],text=True).split('\n'):
    if not f or not os.path.isfile(f): continue
    old=subprocess.check_output(['git','show',':'+f]).split(b'\n'); new=open(f,'rb').read().split(b'\n')
    a=[x.rstrip(b'\r') for x in old]; b=[x.rstrip(b'\r') for x in new]; cr=sum(x.endswith(b'\r') for x in old)*2>len(old); out=[x+(b'\r' if cr and i<len(b)-1 else b'') for i,x in enumerate(b)]
    for t,i1,i2,j1,j2 in difflib.SequenceMatcher(None,a,b,autojunk=False).get_opcodes():
        if t=='equal': out[j1:j2]=old[i1:i2]
        elif i1<len(old):
            c=old[min(i1,len(old)-2)].endswith(b'\r') if len(old)>1 else cr
            for j in range(j1,j2): out[j]=b[j]+(b'\r' if c and j<len(b)-1 else b'')
    d=b'\n'.join(out)
    if d!=open(f,'rb').read(): open(f,'wb').write(d)
