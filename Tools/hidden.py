"""Run a program on its own invisible Windows desktop, below normal priority, so it never shows a window or takes focus.
  python Tools/hidden.py <timeout seconds> <program> [args...]      exit code 124 = timed out (only this process is stopped)"""
import ctypes as C,sys,subprocess
from ctypes import wintypes as W
u=C.WinDLL('user32',use_last_error=True); k=C.WinDLL('kernel32',use_last_error=True)
class SI(C.Structure): _fields_=[('cb',W.DWORD),('r1',W.LPWSTR),('desktop',W.LPWSTR),('title',W.LPWSTR),('x',W.DWORD),('y',W.DWORD),('w',W.DWORD),('h',W.DWORD),('cx',W.DWORD),('cy',W.DWORD),('fill',W.DWORD),('flags',W.DWORD),('show',W.WORD),('r2',W.WORD),('r3',C.c_void_p),('i',W.HANDLE),('o',W.HANDLE),('e',W.HANDLE)]
class PI(C.Structure): _fields_=[('p',W.HANDLE),('t',W.HANDLE),('pid',W.DWORD),('tid',W.DWORD)]
u.CreateDesktopW.restype=W.HANDLE; u.CreateDesktopW.argtypes=[W.LPCWSTR,W.LPCWSTR,C.c_void_p,W.DWORD,W.DWORD,C.c_void_p]
d=u.CreateDesktopW('oficina_tests',None,None,0,0x10000000,None)
if not d: print('no hidden desktop, not starting',C.get_last_error()); sys.exit(3)
s=SI(); s.cb=C.sizeof(SI); s.desktop='oficina_tests'; s.flags=1; s.show=4; p=PI(); cmd=C.create_unicode_buffer(subprocess.list2cmdline(sys.argv[2:]))
if not k.CreateProcessW(None,cmd,None,None,False,0x4000|0x08000000,None,None,C.byref(s),C.byref(p)): print('could not start',C.get_last_error()); sys.exit(4)
import os
if os.environ.get('AFF'): k.SetProcessAffinityMask.argtypes=[W.HANDLE,C.c_size_t]; k.SetProcessAffinityMask(p.p,int(os.environ['AFF'],0)) # AFF=0xF: only these processor threads, like a weaker PC
r=k.WaitForSingleObject(p.p,int(float(sys.argv[1])*1000))
if r==0x102: k.TerminateProcess(p.p,124); k.WaitForSingleObject(p.p,5000)
c=W.DWORD(); k.GetExitCodeProcess(p.p,C.byref(c)); sys.exit(c.value if c.value<256 else 1)
