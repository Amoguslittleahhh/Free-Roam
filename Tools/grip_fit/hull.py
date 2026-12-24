# hull.py: distance to the OUTER skin of the gun only (surfaces buried in the metal, like the magazine inside the grip, make fit.SDF call deep skin shallow).  hull.py <gun> <names>: true depth
import sys; sys.path.insert(0,'_work/grip')
import fit; from fit6 import *
def outer(T,lo,hi,V=.0015):
    """the triangles that can be seen from outside along x or z or y"""
    P=[];I=[]
    for i,(a,b,c) in enumerate(T):
        if (np.maximum(np.maximum(a,b),c)<np.array(lo)).any() or (np.minimum(np.minimum(a,b),c)>np.array(hi)).any(): continue
        p=samples(T[i:i+1],V*.7); P.append(p); I.append(np.full(len(p),i))
    P=np.concatenate(P); I=np.concatenate(I); keep=np.zeros(len(T),bool); q=np.round(P/V).astype(int); seen=np.zeros(len(P),bool)
    for ax in range(3):
        o=[k for k in range(3) if k!=ax]; key=q[:,o[0]]*100003+q[:,o[1]]; _,inv=np.unique(key,return_inverse=True); mx=np.full(inv.max()+1,-9e9); mn=np.full(inv.max()+1,9e9); np.maximum.at(mx,inv,P[:,ax]); np.minimum.at(mn,inv,P[:,ax]); seen|=(P[:,ax]>mx[inv]-.0012)|(P[:,ax]<mn[inv]+.0012)
    n=np.bincount(I,minlength=len(T)); s=np.bincount(I[seen],minlength=len(T)); return T[(n>0)&(s>.02*n)]
if __name__=='__main__':
    g=sys.argv[1]; T=gun_tris(g)
    for q in sys.argv[2:]:
        d=pickle.load(open(f'_work/grip/out6/{q}.pkl','rb')); sd='R' if q.endswith('_R') else 'L'; h=Hand('Swat' if 'Swat' in q else 'Remy',sd); L=[d] if isinstance(d,dict) else ([d[1]] if isinstance(d[0],str) else list(d))
        for r in L:
            v=r['v']; m=h.seg>-2; c=v[m].mean(0); O=outer(T,c-.12,c+.12); s=SDF(O,c-.12,c+.12); x=s(torch.tensor(v,dtype=F)).numpy()*1000; x[~m]=99; b=np.argsort(x)[:40]; o={}
            for i in b: o.setdefault(int(h.seg[i]),(round(float(-x[i]),1),(v[i]*1000).round().astype(int).tolist()))
            print(q,'tris %d of %d'%(len(O),len(T)),'n>1.5: %d'%(x<-1.5).sum(),dict(list(o.items())[:5]))
