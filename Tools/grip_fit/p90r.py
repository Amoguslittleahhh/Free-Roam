# the P90's firing hand: the finished hold, with only the ring and little finger moved up inside the finger hole
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
torch.set_num_threads(8); bd=sys.argv[1]; h=Hand(bd,'R'); r=pickle.load(open(f'_work/grip/keep_r3/{bd}_p90_R.pkl','rb'))[0]; T=gun_tris('p90'); s=SDF(T,(-.085,-.14,-.02),(.085,.03,.14)); tt=lambda k:torch.tensor(np.array(k),dtype=F)[None]
P,R,A,Sp,C=tt(r['pos']),tt(r['R']),tt(r['ang'])*D2R,tt(r['sp'])*D2R,tt(r['cmc'])*D2R; seg=torch.tensor(h.seg); print('sp',r['sp'],'ang',np.round(r['ang']))
P0=samples(T,.003); tg=[torch.tensor([leftx(P0,a,b)-.007,a,b],dtype=F) for a,b in ((-.058,.036),(-.0725,.030))]
base=A[0,9:15].clone(); st=[(0,0),(10,0),(-10,0),(0,-12),(0,12),(15,-10)]; x=torch.stack([torch.cat([base+a*D2R,Sp[0,2:4]+b*D2R]) for a,b in st]).requires_grad_(True); opt=torch.optim.Adam([x],lr=.02); n=len(st)
lo=torch.cat([torch.tensor([0.,0,0,0,0,0]),torch.tensor([-24.,-24.])])*D2R; hi=torch.cat([torch.tensor([95.,105,80,95,105,80]),torch.tensor([24.,24.])])*D2R
def pose(y): a=torch.cat([A.repeat(n,1)[:,:9],y[:,:6]],1); q=torch.cat([Sp.repeat(n,1)[:,:2],y[:,6:]],1); return h.pose(P.repeat(n,1),R.repeat(n,1,1),a,q,C.repeat(n,1))
mv=(seg>=9).nonzero()[:,0]; rn=((seg>=9)&(seg<12)).nonzero()[:,0]; pk=(seg>=12).nonzero()[:,0]; md=((seg>=6)&(seg<9)).nonzero()[:,0]
def gap(v,a,b): d=torch.cdist(v[:,a],v[:,b]).min(2)[0]*1000; return d
for i in range(420):
    opt.zero_grad(); y=torch.minimum(torch.maximum(x,lo),hi); v=pose(y); sd=s(v[:,mv])*1000; L=2.*torch.relu(-sd-.5).pow(2).sum(1)*min(1,i/150)+.4*(torch.relu((-.0800-v[:,pk,1])*1000)*(v[:,pk,2]>.022)).pow(2).sum(1)
    for k,t in ((11,0),(14,1)): m=((seg==k)&torch.tensor(h.pad)).nonzero()[:,0]; L=L+3*((v[:,m].mean(1)-tg[t])*1000).pow(2).sum(1).add(1).sqrt()*2
    for a,b in ((rn,md),(pk,rn)):   # neighbours lie side by side: their middles 15 mm apart
        for j in range(3): ca=v[:,(seg==(9 if a is rn else 12)+j)].mean(1); cb=v[:,(seg==(6 if a is rn else 9)+j)].mean(1); L=L+.6*torch.relu(15.5-(ca-cb).norm(dim=1)*1000).pow(2)
    L=L+20*(y[:,:6]-base).pow(2).sum(1); L.sum().backward(); opt.step()
with torch.no_grad():
    b=int(L.argmin()); y=torch.minimum(torch.maximum(x,lo),hi); y=y[b:b+1].repeat(n,1); v=pose(y); o=dict(r); o['ang']=torch.cat([A[0,:9],y[0,:6]]).numpy()/D2R; o['sp']=torch.cat([Sp[0,:2],y[0,6:]]).numpy()/D2R; o['fing']=[h.lr[k][0].numpy() for k in range(15)]; o['v']=v[0].numpy(); sd=s(v[:1])[0]*1000; o['pen']=float(-sd[h.seg>=0].min()); print('loss',L[b].item(),'pen',o['pen'],'sp',o['sp'].round(),'ang',o['ang'].round()[9:],'pinky y',(o['v'][h.seg>=12][:,1].min()*100).round(2))
t=trigger(h,'p90',o,s); print('trig',t['miss'],t['pen'],t['ta']); pickle.dump((o,t),open(f'_work/grip/out6/{bd}_p90_R.pkl','wb')); pic([gm(T),(o['v'],h.faces,(225,170,135))],o,h,f'{bd}_p90_R',half=.095); pic([gm(T),(t['v'],h.faces,(225,170,135))],t,h,f'{bd}_p90_T',half=.095)
