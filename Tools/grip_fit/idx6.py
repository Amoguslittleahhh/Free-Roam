"""what the trigger finger can do from a given hand: best index bends for a hand shifted back/out by some mm.  idx6.py <folder> <name> tipdirx padx pady padz"""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
os.environ['DIR']='_work/grip/'+sys.argv[1]; n=sys.argv[2]; dx=float(sys.argv[3]); pt=np.array([float(x) for x in sys.argv[4:7]]); torch.manual_seed(0); torch.set_num_threads(4)
r=holds(n)[1][2]; b=n.split('_')[0]; h=hand(b,'R'); w=holds(n)[1][3]; t=lambda a:torch.tensor(np.asarray(a,float),dtype=F); a,sp,c,_=angles(h,r['fing']); C=capsules(h); rad=radii(h,r['v'],r['J'],C); J=r['J']
print('knuckle',J[C[3][1]].round(3),'segments',[round(np.linalg.norm(J[C[k][2]]-J[C[k][1]])*1000) for k in(3,4,5)],'thick',rad[3:6].round(1))
s=TrueSDF(metal(w),r['v'][h.seg>-2].min(0)-.03,r['v'][h.seg>-2].max(0)+.03); tip=((h.seg==5)&h.pad).nonzero()[0]; m=((h.seg>=3)&(h.seg<=5)).nonzero()[0]; T=t(pt); d0=t([dx,0,math.sqrt(1-dx*dx)])
for back in (0,3,6,9,12):
  for side in (0,4):
    best=[]
    with torch.no_grad():
        for _ in range(14):
            k=512; A=t(a).repeat(k,1); A[:,3:6]=torch.rand(k,3)*t([80,85,55])+t([-24,5,5]); S=t(sp).repeat(k,1); S[:,0]=torch.rand(k)*44-30; P=(t(r['pos'])+t([side/1000,0,-back/1000])).repeat(k,1)
            v=h.pose(P,t(r['R']).repeat(k,1,1),A*D2R,S*D2R,t(c).repeat(k,1)*D2R); Q=h.J; pad=v[:,tip].mean(1); miss=(pad-T).norm(dim=1)*1000; d=Q[:,C[5][2]]-Q[:,C[5][1]]; d=d/d.norm(dim=1,keepdim=True); ax=s(axis_pts(Q,C)[:,3:6])*1000; pen=torch.relu(t(rad[3:6])[None,:,None]*.95-ax).amax((1,2)); L=miss+12*(1-(d*d0).sum(1))+2*pen+.02*(A[:,5]-.6*A[:,4]).abs(); i=int(L.argmin()); best.append((float(L[i]),float(miss[i]),float(pen[i]),A[i,3:6].round().int().tolist(),round(float(S[i,0])),d[i].numpy().round(2).tolist()))
    print('back',back,'out',side,min(best))
