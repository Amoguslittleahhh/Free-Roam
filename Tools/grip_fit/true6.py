"""The right distance to the metal: the grip page's Core (node) as a drop-in for fit.SDF, and as the judge of finished holds.
  TrueSDF(T,lo,hi)      same call as fit.SDF, metres; cached in _work/grip/sdf6 by triangles and box.   fit6t.py runs fit6.py with it
  measure([(T,P),..])   signed millimetres of points P against triangles T
  python _work/grip/true6.py [names..]   mm of skin inside metal per finger and palm, as the page shows them (no names: every pkl in out6; DIR=other folder)"""
import sys,os; sys.dont_write_bytecode=True; sys.path.insert(0,'_work/grip')
import hashlib,subprocess,tempfile,importlib.util
# by its full path: 'import export' would find _work/grip/export.py, which overwrites the game's GripHolds.json as soon as it is imported
_s=importlib.util.spec_from_file_location('grip_viewer_export','Tools/grip_viewer/export.py'); page=importlib.util.module_from_spec(_s); _s.loader.exec_module(page)
globals().update({k:v for k,v in vars(page).items() if not k.startswith('__')})
CACHE='_work/grip/sdf6'; NODE=['node','_work/grip/core6.js']; VX=.0015
def dump(a,f): np.asarray(a,np.float32).tofile(f)
class TrueSDF(SDF):
    def __init__(s,T,lo,hi,vox=VX):
        lo=np.array(lo,float); dim=np.ceil((np.array(hi)-lo)/vox).astype(int)+1; T=np.asarray(T,np.float32); k=hashlib.md5(T.tobytes()+np.round(np.r_[lo,dim,vox],6).tobytes()).hexdigest()[:16]; f=f'{CACHE}/{k}.f32'; os.makedirs(CACHE,exist_ok=True)
        if not os.path.exists(f):
            dump(T,f'{CACHE}/{k}.tri'); subprocess.run(NODE+['grid',f'{CACHE}/{k}.tri',f+'.new',*map(repr,map(float,lo)),*map(str,dim),str(vox),'4'],check=True); os.replace(f+'.new',f); os.remove(f'{CACHE}/{k}.tri')
        s.g=torch.tensor(np.fromfile(f,np.float32).reshape(dim)/1000); s.lo=lo; s.dim=dim; s.vox=vox; s.tlo=torch.tensor(lo,dtype=F); s.tdim=torch.tensor(dim)
    def __call__(s,p):
        u=(p-s.tlo)/s.vox; c=torch.minimum(torch.clamp(u,min=0.),(s.tdim-1.001).float()); ext=((u-c)**2).sum(-1).add(1e-12).sqrt()*s.vox; i=c.detach().long(); f=c-i; r=0
        for a in (0,1):
            for b in (0,1):
                for e in (0,1): r=r+(f[...,0] if a else 1-f[...,0])*(f[...,1] if b else 1-f[...,1])*(f[...,2] if e else 1-f[...,2])*s.g[i[...,0]+a,i[...,1]+b,i[...,2]+e]
        return r+ext-1e-6
def measure(jobs):
    with tempfile.TemporaryDirectory(dir='_work/grip/sdf6') as d:
        J=[]; seen={}
        for n,(T,P) in enumerate(jobs):
            if id(T) not in seen: seen[id(T)]=f'{d}/t{n}'; dump(T,seen[id(T)])
            dump(P,f'{d}/p{n}'); J.append(dict(tris=seen[id(T)],points=f'{d}/p{n}',out=f'{d}/o{n}'))
        json.dump(J,open(f'{d}/j.json','w')); subprocess.run(NODE+['points',f'{d}/j.json'],check=True); return [np.fromfile(j['out'],np.float32) for j in J]
_met={}
def metal(what):
    """the metal the page measures a hold against: sar21, sar21.mag, r870.shell .."""
    g,_,w=what.partition('.'); k=what if what in('r870.shell','glock17.mag') else g
    if k not in _met: parts=[('shell',out(cyl(.0102,.065)))] if w=='shell' else gun(g); _met[k]=np.concatenate([t for n,t in parts if k!='glock17.mag' or n=='mag'])
    return _met[k]
def edges(h):
    """ends of every edge and the part each middle belongs to, as in the page's Hand"""
    if h.dots: return np.zeros((0,2),int)
    f=h.faces; return np.unique(np.sort(np.concatenate([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]),1),axis=0)
def skin(h,v):
    e=edges(h); s=h.seg; return np.concatenate([v,(v[e[:,0]]+v[e[:,1]])/2]),np.concatenate([s,np.where((s[e[:,0]]==-2)|(s[e[:,1]]==-2),-2,np.maximum(s[e[:,0]],s[e[:,1]]))])
_H={}
def hand(b,s):
    if (b,s) not in _H: _H[b,s]=Hand(b,s)
    return _H[b,s]
def holds(name,d=None):
    """[(label, side, record, what)] of one pkl"""
    b,w=name.split('_',1); d=pickle.load(open(f"{os.environ.get('DIR','_work/grip/out6')}/{name}.pkl",'rb')) if d is None else d
    if '.' in w: return [(name,d[0],d[1],w)]
    if w.endswith('_R'): return [(name,'R',d[0],w[:-2]),(name+'.trg','R',d[1],w[:-2])]
    return [(name,'L',d,w[:-2])]
def table(names,quiet=False):
    J=[];M=[]
    for n in names:
        for lab,s,r,w in holds(n): P,p=skin(hand(n.split('_')[0],s),r['v']); p=p[p>-2] if 0 else p; J.append((metal(w),P)); M.append((lab,p,r))
    out_={}
    for (lab,p,r),mm in zip(M,measure(J)):
        deep=[];near=[]
        for q in range(6): x=mm[(p==-1) if q==5 else (p>=0)&(p//3==q)]; deep.append(max(0.,-float(x.min()))); near.append(float(abs(x).min()))
        out_[lab]=(deep,near)
        if not quiet: print(f'{lab:24s} in  '+' '.join(f"{'TIMRLP'[q]}{deep[q]:4.1f}" for q in range(6))+'   gap '+' '.join(f"{'TIMRLP'[q]}{near[q]:4.1f}" for q in range(6))+f"   wrist {r['wrist']:.0f} dev {r.get('dev',0):.0f}",flush=True)
    return out_
if __name__=='__main__':
    import glob; torch.set_num_threads(4); table(sys.argv[1:] or [os.path.basename(f)[:-4] for f in sorted(glob.glob('_work/grip/out6/*.pkl'))])
