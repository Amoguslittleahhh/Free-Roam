import re,sys
log=sys.argv[1]; rows=[]
for l in open(log,newline='').read().replace(chr(13),' ').split(chr(10)):
    if l.startswith('###'): p=l.split(); rows.append((p[1:4],p[-1]))
res=[]
for vals,d in rows:
    rep=open(d+'/report.txt',encoding='utf-8',errors='ignore').read()
    blk=rep.split('LEFT hand, real mesh')[0].split('RIGHT hand, real mesh')[-1]
    pen=0
    for m in re.finditer(r'^  (palm|thumb|index|middle|ring|little)\s+min\s+(?:-?[\d.]+|far) mm\s+inside\s+\d+ verts \(deepest ([\d.]+) mm\)',blk,re.M): pen=max(pen,float(m.group(2)))
    r7=rep.split('RULE 7')[1].split('RULE 8')[0]; gap=0; n=0
    for g in re.finditer(r'^  RIGHT (.+?)\s+nearest ([\d.]+|far) mm, quarter-of-skin within ([\d.]+|far) mm   GAP',r7,re.M):
        a=g.group(2); q=g.group(3); a=30 if a=='far' else float(a); q=30 if q=='far' else float(q); gap+=max(0,a-1.5)+max(0,q-5); n+=1
    res.append((pen*10+gap,pen,gap,n,vals,d))
for r in sorted(res)[:6]: print('score %.1f pen %.1f gap %.1f segs %d  %s %s'%r)
