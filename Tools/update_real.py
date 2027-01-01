"""A real old copy updates itself from the real release:  python Tools/update_real.py <work folder> <old zip> <new tag, e.g. v8.0>
Unpacks the old zip, presses "Atualizar" in that old game (invisible desktop), waits until the new version starts by itself, compares every file with the new list."""
import sys, os, json, shutil, subprocess, hashlib, time, zipfile
here=os.path.dirname(os.path.abspath(__file__)); W=os.path.abspath(sys.argv[1]); base='https://github.com/LucassTml/project-car/releases/download/%s/'%sys.argv[3]; shutil.rmtree(W,ignore_errors=True); os.makedirs(W)
subprocess.run([r'C:\Windows\System32\tar.exe','-xf',os.path.abspath(sys.argv[2]),'-C',W],check=True); g=os.path.join(W,[d for d in os.listdir(W) if d.startswith('Oficina')][0]); out=os.path.join(W,'out'); os.makedirs(out); exe=os.path.join(g,'Project B-Car.exe'); old=json.load(open(os.path.join(g,'versao.json'),encoding='utf-8')); print('old version',old['version'],flush=True)
# The invisible desktop goes away with its last program. During a big copy no program is left on it, and the new game could not start: hold it open here.
import ctypes; _u=ctypes.WinDLL('user32'); _u.CreateDesktopW.restype=ctypes.c_void_p; _u.CreateDesktopW.argtypes=[ctypes.c_wchar_p,ctypes.c_wchar_p,ctypes.c_void_p,ctypes.c_ulong,ctypes.c_ulong,ctypes.c_void_p]; hold=_u.CreateDesktopW('oficina_tests',None,None,0,0x10000000,None); print('desktop held:',bool(hold))
p=subprocess.Popen([sys.executable,os.path.join(here,'hidden.py'),'420',exe,'-selftest',out,'update','-updateurl',base,'-screen-fullscreen','0','-popupwindow','-screen-width','1280','-screen-height','720','-logFile',os.path.join(out,'player.log')],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
def running(): return subprocess.run(['powershell','-NoProfile','-Command',"Get-CimInstance Win32_Process -Filter \"Name='Project B-Car.exe'\" | Where-Object { $_.ExecutablePath -eq '%s' } | ForEach-Object { \"$($_.ProcessId) $($_.CommandLine -like '*selftest*')\" }"%exe],capture_output=True,text=True).stdout.split('\n')
again=None; t0=time.time()
while time.time()-t0<430:
    time.sleep(3); q=[x.split() for x in running() if x.strip()]; n=[x for x in q if x[1]=='False']
    if n: again=n[0][0]; break
    if p.poll() is not None and not q and time.time()-t0>60:
        t1=time.time()                                   # a big update takes a while to copy
        while time.time()-t1<200 and not again:
            time.sleep(3); q=[x.split() for x in running() if x.strip()]; again=q[0][0] if q else None
        print('copying and restarting took %.0f s'%(time.time()-t1)); wk=os.path.join(g,'atualizacao'); print('left in the work folder:',os.listdir(wk) if os.path.isdir(wk) else None); break
time.sleep(5); print(open(os.path.join(out,'log_update.txt'),encoding='utf-8').read()); print('new game started by itself:',bool(again),'after %.0f s'%(time.time()-t0))
if again: subprocess.run(['taskkill','/F','/PID',again],capture_output=True)
time.sleep(2); m=json.load(open(os.path.join(g,'versao.json'),encoding='utf-8')); bad=[f['p'] for f in m['files'] if not os.path.exists(os.path.join(g,f['p'])) or hashlib.sha256(open(os.path.join(g,f['p']),'rb').read()).hexdigest()!=f['s']]; print('version now',m['version'],'files',len(m['files']),'different:',bad[:5])
