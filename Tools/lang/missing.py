#!/usr/bin/env python3
# Lists the Portuguese strings without English.   missing.py [-n]   (-n = count only)
# To translate new ones: step.py (see its header), or add "portuguese<TAB>english" lines to Assets/Resources/Text/en_extra.txt.
import sys, io
sys.path.insert(0, __file__.replace('\\', '/').rsplit('/', 1)[0])
from common import *
sys.stdout.reconfigure(encoding='utf-8')
m = pending(); total = len(collect())
if '-n' not in sys.argv:
    for k, f in m: print(k + '\t' + f)
print('%d without English of %d (%d in the table, %d left as they are)' % (len(m), total, len(table()), len(skipped())), file=sys.stderr)
