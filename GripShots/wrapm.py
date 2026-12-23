import sys,numpy as np
def load(s):
    V=[];cur=None;g={}
    for ln in open(s+'/scan.obj'):
        if ln.startswith('v '): V.append([float(a) for a in ln.split()[1:4]])
        elif ln.startswith('usemtl'): cur=ln.split()[1]; g.setdefault(cur,set())
        elif ln.startswith('f '):
            for t in ln.split()[1:]: g[cur].add(int(t.split('/')[0])-1)
    V=np.array(V); return V[list(g['hand_right'])],V[list(g['artist_right'])]
for s in sys.argv[1:]:
    H,G=load(s)
    b=(H[:,1]>-0.26)&(H[:,1]<-0.18)&(H[:,2]>0.28)&(H[:,2]<0.46)
    gb=(G[:,1]>-0.26)&(G[:,1]<-0.18)&(G[:,2]>0.28)&(G[:,2]<0.46)
    print(s[-15:],'hand x range %.3f..%.3f'%(H[b,0].min(),H[b,0].max()),'gun x %.3f..%.3f'%(G[gb,0].min(),G[gb,0].max()),'nHand',b.sum())
