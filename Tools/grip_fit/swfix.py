# Final holds, 2026-12-24: SPW=60 NB=20 DIP=20 swfix.py glock17 260 s6 "FROM=['map','_work/grip/alt_ak/s3Swat_glock17_L.pkl']" "SH_=[(.0,0,0),(-.006,-.004,.006),(.004,-.008,.008)]" palmw=2.5 "wmax=28." curl=4.
#                          SPW=60 NB=30 DIP=30 swfix.py sar21 260 s6 "FROM=['map','_work/grip/alt_ak/s3Swat_sar21_L.pkl']"
# swfix.py <glock17|sar21> <iters> <tag> [k=v ..]: the officer's support hand again, from several finished holds shifted a little (args replace arguments of the fit)
import sys; sys.path.insert(0,'_work/grip')
import fit6 as M6; from fit6 import *
torch.set_num_threads(4); q='3*((fa[:,s0:,2]-.55*fa[:,s0:,1])**2)'; assert q in M6.b6; exec(M6.b6.replace(q,'DIP*((fa[:,s0:,2]-.55*fa[:,s0:,1])**2)').replace('4*(sp**2).sum(1)','SPW*((sp-sp.mean(1,keepdim=True))**2).sum(1)'),M6.__dict__); M6.SPW=float(os.environ.get('SPW','4')); M6.DIP=float(os.environ.get('DIP','20')); M6.NB=float(os.environ.get('NB','20'))   # evener fingers than fit6's own weights
g,it,tag=sys.argv[1],int(sys.argv[2]),sys.argv[3]; h=Hand('Swat','L'); over={}; SH_=[(0,0,0),(-.006,0,0),(0,-.008,.004),(0,0,.010)]; FROM=['map','now']
for q in sys.argv[4:]: k,v=q.split('=',1); (globals().__setitem__(k,eval(v)) if k in('SH_','FROM') else over.__setitem__(k,eval(v)))
def load(q):
    if q=='map': return mapped('Swat',g+'_L')
    d=pickle.load(open(f'_work/grip/out6/Swat_{g}_L.pkl' if q=='now' else q,'rb')); return d if isinstance(d,dict) else d[1]
def capsules(r,h):
    """the fingers of a hand whose triangles are unusable, as closed tubes round the bones, as thick as its skin points say"""
    o=[]; J=r['J']
    for k in range(15):
        a=J[h.hb[k]]; b=J[h.hb[k+1]] if k%3<2 else J[[j for j in range(h.n) if h.par[j]==h.hb[k]][0]]; p=r['v'][h.seg==k]; e=b-a; L=np.linalg.norm(e); e=e/L; t=np.clip((p-a)@e,0,L); rad=float(np.median(np.linalg.norm(p-a-t[:,None]*e,axis=1)))*.96
        x=np.cross(e,[1,0,0] if abs(e[0])<.8 else [0,1,0]); x/=np.linalg.norm(x); y=np.cross(e,x); C=[(x*math.cos(q)+y*math.sin(q))*rad for q in np.arange(12)*math.pi/6]
        for i in range(12):
            c,d=C[i],C[(i+1)%12]; o+=[[a+c,a+d,b+d],[a+c,b+d,b+c],[a,a+c,a+d],[b,b+d,b+c]]
    return np.array(o)
sdf=[None]
if g=='glock17':
    rr=pickle.load(open('_work/grip/out6/Swat_glock17_R.pkl','rb'))[0]; CAP=capsules(rr,Hand('Swat','R')); S0=M6.SDF
    def S1(T,lo,hi): sdf[0]=S0(np.concatenate([T,CAP]),lo,hi); return sdf[0]
    M6.SDF=S1
init=[]
for q in FROM:
    for s in SH_: r=dict(load(q)); r['pos']=r['pos']+np.array(s); init.append(r)
f0=M6.fit6
def f1(*a,**k): k['init']=init; k['starts']=[(0,0,0)]; k.pop('rolls',None); k.update(over); return f0(*a,**k)
M6.fit6=f1; M6.PRE=None; r,T=(M6.pistolL if g=='glock17' else M6.under)(h,g,it); M6.fit6=f0; n=f'{tag}Swat_{g}_L'; sd=r['sd']; b=np.argsort(sd)[:6]
print(tag,g,show(r),'pos',r['pos'].round(3),'sp',r['sp'].round(),'deep',[(int(h.seg[i]),round(-float(sd[i]),1),(r['v'][i]*1000).round().astype(int).tolist()) for i in b],flush=True); pickle.dump(r,open(f'_work/grip/out6/{n}.pkl','wb'))
O=[gm(T)]
if sdf[0] is not None:
    for q in (f'_work/grip/keep_r4/Swat_{g}_L.pkl',f'_work/grip/out6/{n}.pkl'): v=torch.tensor(pickle.load(open(q,'rb'))['v'],dtype=F); x=sdf[0](v).numpy()*1000; x[h.seg<-1]=99; print('   against solid firing fingers',q[-28:],'deepest %.1f, deeper than 1.5: %d'%(-x.min(),(x<-1.5).sum()),{k:round(float(np.percentile(x[(h.seg==k)&h.pad],12)),1) for k in range(3,15)})
if g=='glock17': O.append((pickle.load(open(f'_work/grip/out6/Swat_{g}_R.pkl','rb'))[0]['v'],Hand('Swat','R').faces,(225,170,135)))
pic(O+[(r['v'],h.faces,(150,190,225))],r,h,n)
