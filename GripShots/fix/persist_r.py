# persist_r.py "<FIT line>" [sig]: writes the right-hand fit into SarHold.Firing() (no sig) or into the saved holds file (with sig)
import sys,re,json,math
t=sys.argv[1].split()
def F(k,n): i=t.index(k); return [float(x) for x in t[i+1:i+1+n]]
wr,fw,do,mcp,pip,dip,fy,th=F('wr',3),F('fwd',3),F('dorsal',3),F('mcp',4),F('pip',4),F('dip',4),F('fy',4),F('th',4)
c=lambda a:', '.join(('%g'%x)+'f' for x in a)
if len(sys.argv)<3:
    p='Assets/FreeRoam/SarHold.cs'; s=open(p,encoding='utf-8').read(); n0=s
    s=re.sub(r'Vector3 fwd = new Vector3\([^)]*\)\.normalized, dorsal = new Vector3\([^)]*\)\.normalized;','Vector3 fwd = new Vector3(%s).normalized, dorsal = new Vector3(%s).normalized;'%(c(fw),c(do)),s,1)
    s=re.sub(r'Vector3 wr = new Vector3\([^)]*\); float\[\] thF = \{[^}]*\}, mcpF = \{[^}]*\}, pipF = \{[^}]*\}, dipF = \{[^}]*\};','Vector3 wr = new Vector3(%s); float[] thF = { %s }, mcpF = { %s }, pipF = { %s }, dipF = { %s };'%(c(wr),c(th),c(mcp),c(pip),c(dip)),s,1)
    s=re.sub(r'mcp = mcpF, pip = pipF, dip = dipF, fy = new\[\] \{[^}]*\},','mcp = mcpF, pip = pipF, dip = dipF, fy = new[] { %s },'%c(fy),s,1)
    assert s!=n0; open(p,'w',encoding='utf-8').write(s)
else:
    p='Assets/Resources/SarHoldRefined.json'; d=json.load(open(p)); nm=lambda v:[a/math.sqrt(sum(b*b for b in v)) for a in v]
    d['sig']=int(sys.argv[2]); d['r']=dict(wrist=wr,fwd=nm(fw),dorsal=nm(do),mcp=mcp,pip=pip,dip=dip,fy=fy,th=th); json.dump(d,open(p,'w'),separators=(',',':'))
