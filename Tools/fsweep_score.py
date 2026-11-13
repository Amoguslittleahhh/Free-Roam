import re,sys,collections
# usage: fsweep_score.py log -> best grid point per finger (right hand): lowest (penetration*10 + gap excess)
log=sys.argv[1]; hand=sys.argv[2] if len(sys.argv)>2 else 'RIGHT'
rows=[]
for l in open(log,newline='').read().replace(chr(13),' ').split(chr(10)):
    if l.startswith('###'):
        p=l.split(); rows.append((p[1:10],p[-1]))
fing=['middle','ring','little']; best={f:[] for f in fing}
for k,(vals,d) in enumerate(rows):
    try: rep=open(d+'/report.txt',encoding='utf-8',errors='ignore').read()
    except Exception: continue
    blk=rep.split('LEFT hand, real mesh')[0].split('RIGHT hand, real mesh')[-1] if hand=='RIGHT' else rep.split('LEFT hand, real mesh')[-1]
    r7=rep.split('RULE 7')[1].split('RULE 8')[0]
    for i,f in enumerate(fing):
        m=re.search(r'^  %s\s+min\s+(-?[\d.]+|far) mm\s+inside\s+\d+ verts \(deepest ([\d.]+) mm\)'%f,blk,re.M)
        pen=float(m.group(2)) if m else 99
        gap=0
        for g in re.finditer(r'^  %s %s (\w+)\s+nearest ([\d.]+|far) mm, quarter-of-skin within ([\d.]+|far) mm   GAP'%(hand,f),r7,re.M):
            n=g.group(2); q=g.group(3); n=30 if n=='far' else float(n); q=30 if q=='far' else float(q); gap+=max(0,n-1.5)+max(0,q-5)
        v=vals[3*i:3*i+3]; best[f].append((pen*10+gap,pen,gap,v,d))
for f in fing:
    b=sorted(best[f])[:4]; print(f)
    for s in b: print('  score %.1f pen %.1f gap %.1f  %s %s'%(s[0],s[1],s[2],s[3],s[4]))
