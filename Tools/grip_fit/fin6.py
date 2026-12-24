"""finishes a firing hand from start6: the resting forefinger lies on the receiver, every field follows from the angles, report and pictures.  fin6.py <folder> <name>"""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
src,n=sys.argv[1:3]; torch.set_num_threads(4); d=pickle.load(open(f'{src}/{n}.pkl','rb')); b,w=n.split('_')[:2]; h=hand(b,'R'); t=lambda a:torch.tensor(np.asarray(a,float),dtype=F); V=np.concatenate([x['v'][h.seg>-2] for x in d]); s=TrueSDF(metal(w),V.min(0)-.03,V.max(0)+.03); seg=torch.tensor(h.seg); C=capsules(h); im=((seg>=3)&(seg<=5)).nonzero()[:,0]; arm=arm_of(n,'R'); a,sp,c,_=angles(h,d[0]['fing']); rt=t(radii(h,d[0]['v'],d[0]['J'],C)); P,R=t(d[0]['pos'])[None],t(d[0]['R'])[None]
def pose(a,sp): v=h.pose(P,R,t(a)[None]*D2R,t(sp)[None]*D2R,t(c)[None]*D2R); return v[0],h.J[0]
best=None
with torch.no_grad():
    for a3 in np.arange(-16,16,1.):
        for a4 in (0,4,8):
            for s0 in np.arange(sp[0]-8,sp[0]+8.1,2):
                A=a.copy(); A[3:6]=a3,a4,a4*.5; S=sp.copy(); S[0]=s0; v,J=pose(A,S); m=float(s(v[im]).min()*1000); q=float((s(axis_pts(J[None],C)[0,3:6]).amin(1)*1000-rt[3:6]).min()); dd=J[C[5][2]]-J[C[3][1]]; dd=dd/dd.norm(); L=abs(m-.4)+3*max(0,-q-.8)+40*(1-float(dd[2]))+.02*abs(s0-sp[0])+.02*a4
                if best is None or L<best[0]: best=(L,A,S,m)
    wa,dv,_,sw=wrist6(h,P,R,arm); a1,sp1,_,_=angles(h,d[1]['fing']); a1[:3]=a[:3]; a1[6:]=a[6:]; sp1[1:]=sp[1:]; res=[]
    for q,(A,S) in enumerate(((best[1],best[2]),(a1,sp1))):
        v,J=pose(A,S); sd=(s(v)*1000).numpy(); sd[h.seg<=-2]=99; r=dict(d[q]); f=lambda x:np.asarray(x).astype(np.float32).copy(); gp={k:float(np.percentile(sd[m],12)) for k in range(15) if (m:=(h.seg==k)&h.pad).sum()}; gp.update({'p%d'%k:float(np.percentile(sd[h.patch==k],12)) for k in range(3)})
        r.update(pos=f(P[0]),R=f(R[0]),ang=f(A),sp=f(S),cmc=f(c),fing=[h.lr[k][0].numpy().copy() for k in range(15)],v=v.numpy().copy(),J=J.numpy().copy(),sd=sd,pen=float(-sd.min()),npen=int((sd<-1.5).sum()),gaps=gp,wrist=float(wa[0]) if q==0 else -1,dev=float(dv[0]),swing=float(SW[sw[0]]/D2R)); res.append(r)
    tip=(h.seg==5)&h.pad; res[1]['miss']=float(np.linalg.norm(res[1]['v'][tip].mean(0)-(np.array(TG.get(w,RC[w]['trig']),float)+np.array([.004,0,.0085])))*1000); res[1]['ta']=np.r_[a1[3:6],sp1[0]].round().tolist()
rs=[x[2] for x in holds(n)]; w0,d0,_,_=wrist6(h,t(rs[0]['pos'])[None],t(rs[0]['R'])[None],arm); report(n,tuple(res),rs,res,h,float(w0[0]),float(d0[0]))
