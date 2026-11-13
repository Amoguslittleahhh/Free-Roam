import re,sys
log=sys.argv[1]; rows=[]
for l in open(log,newline='').read().replace(chr(13),' ').split(chr(10)):
    if l.startswith('###'): p=l.split(); rows.append((p[1:13],p[-1]))
fing=['index','middle','ring','little']; best={f:[] for f in fing}
for vals,d in rows:
    rep=open(d+'/report.txt',encoding='utf-8',errors='ignore').read()
    blk=rep.split('LEFT hand, real mesh')[-1].split('\n\n')[0]
    r7=rep.split('RULE 7')[1].split('RULE 8')[0]
    for i,f in enumerate(fing):
        m=re.search(r'^  %s\s+min\s+(-?[\d.]+|far) mm\s+inside\s+\d+ verts \(deepest ([\d.]+) mm\)'%f,blk,re.M)
        pen=float(m.group(2)) if m else 99
        gap=0
        for g in re.finditer(r'^  LEFT %s (\w+)\s+nearest ([\d.]+|far) mm, quarter-of-skin within ([\d.]+|far) mm   GAP'%f,r7,re.M):
            a=g.group(2); q=g.group(3); a=30 if a=='far' else float(a); q=30 if q=='far' else float(q); gap+=max(0,a-1.5)+max(0,q-5)
        best[f].append((pen*10+gap,pen,gap,vals[3*i:3*i+3],d))
for f in fing:
    print(f)
    for s in sorted(best[f])[:3]: print('  score %.1f pen %.1f gap %.1f %s %s'%s)
