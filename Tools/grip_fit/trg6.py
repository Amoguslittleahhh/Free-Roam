"""the trigger finger alone on a finished hand: trg6.py <pkl> <name> <out folder> tipdirx padx pady padz.   Many random bends, the best refined; everything else stays."""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
src,n,dst=sys.argv[1:4]; dx=float(sys.argv[4]); torch.manual_seed(0); torch.set_num_threads(4); d=pickle.load(open(src,'rb')); r=d[1]; b=n.split('_')[0]; h=hand(b,'R'); w=n.split('_')[1]; t=lambda a:torch.tensor(np.asarray(a,float),dtype=F); T=t([float(x) for x in sys.argv[5:8]]); a,sp,c,_=angles(h,r['fing']); C=capsules(h); rt=t(radii(h,r['v'],r['J'],C)); seg=torch.tensor(h.seg)
V=r['v'][h.seg>-2]; s=TrueSDF(metal(w),V.min(0)-.035,V.max(0)+.035); tip=((seg==5)&torch.tensor(h.pad)).nonzero()[:,0]; im=((seg>=3)&(seg<=5)).nonzero()[:,0]; d0=t([dx,0,math.sqrt(1-dx*dx)]); f0=rt[None,None]-fingerdist(t(r['v'])[None][:,im],t(r['J'])[None],C,torch.zeros(1)); lo,hi=t([-24,15,8,-28]),t([60,95,60,14])
def cost(y):
    k=len(y); A=torch.cat([t(a[:3]).repeat(k,1),y[:,:3],t(a[6:]).repeat(k,1)],1); S=torch.cat([y[:,3:],t(sp[1:]).repeat(k,1)],1); v=h.pose(t(r['pos']).repeat(k,1),t(r['R']).repeat(k,1,1),A*D2R,S*D2R,t(c).repeat(k,1)*D2R); q=h.J; mi=(v[:,tip].mean(1)-T).norm(dim=1)*1000; dd=q[:,C[5][2]]-q[:,C[5][1]]; dd=dd/dd.norm(dim=1,keepdim=True); ax=s(axis_pts(q,C)[:,3:6])*1000; cap=torch.relu(rt[3:6][None,:,None]*.95-ax).amax((1,2)); sk=torch.relu(-s(v[:,im])*1000).amax(1); fd=torch.relu((rt[None,None]-fingerdist(v[:,im],q,C,torch.zeros(1)))[:,:,6:9]-torch.relu(f0[:,:,6:9].amax())-.5).amax((1,2))
    return mi+10*(1-(dd*d0).sum(1))+2*cap+3*sk+2*fd+.1*(y[:,2]-.6*y[:,1]).abs(),mi,cap,sk,fd,dd,v,q
Y=[]
with torch.no_grad():
    for _ in range(40): y=lo+(hi-lo)*torch.rand(512,4); L=cost(y)[0]; Y.append((L.min(),y[L.argmin()]))
y=torch.stack([q[1] for q in sorted(Y,key=lambda q:float(q[0]))[:12]]).requires_grad_(True); opt=torch.optim.Adam([y],lr=.5)
for i in range(120): opt.zero_grad(); cost(torch.minimum(torch.maximum(y,lo),hi))[0].sum().backward(); opt.step()
with torch.no_grad():
    y=torch.minimum(torch.maximum(y,lo),hi); L=cost(y); k=int(L[0].argmin()); y=y[k:k+1]; L,mi,cap,sk,fd,dd,v,q=cost(y); print(n,'bends',y[0].numpy().round(),'miss %.1f capsule %.1f skin %.1f other finger %.1f'%(mi[0],cap[0],sk[0],fd[0]),'tip dir',dd[0].numpy().round(2))
    o=dict(r); g=y[0].numpy(); o['ang']=np.r_[a[:3],g[:3],a[6:]].astype(np.float32); o['sp']=np.r_[g[3:],sp[1:]].astype(np.float32); o['cmc']=c.astype(np.float32); o['fing']=[h.lr[k][0].numpy().copy() for k in range(15)]; o['v']=v[0].numpy(); o['J']=q[0].numpy(); o['ta']=g.round().tolist()
os.makedirs(dst,exist_ok=True); pickle.dump((d[0],o),open(f'{dst}/{n}.pkl','wb'))
