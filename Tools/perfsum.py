"""python Tools/perfsum.py log_perf-2.txt ...   : slowest places and the median"""
import sys,re,statistics as st
for f in sys.argv[1:]:
    r=[(float(m.group(3)),float(m.group(4)),m.group(1).strip(),m.group(2)) for m in re.finditer(r'(.{20})\s+([\d.]+)h\s+avg ([\d.,]+) ms \([^)]*\)\s+p95 ([\d.,]+)',open(f,encoding='utf-8').read().replace(',','.'))]
    if not r: print(f,'no data'); continue
    a=[x[0] for x in r]; print('%s: %d places, median %.1f ms (%.0f fps), slowest: %s'%(f.split('/')[-1],len(r),st.median(a),1000/st.median(a),'; '.join('%s %sh %.1f ms (p95 %.1f)'%(x[2],x[3],x[0],x[1]) for x in sorted(r,reverse=True)[:5])))
