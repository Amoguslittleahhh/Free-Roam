# the resting trigger finger: straight along the receiver above the guard (the rest of the hand stays).  rest.py <body> <guns>
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
torch.set_num_threads(4); bd=sys.argv[1]
AT={'mp5':(.046,.050),'m16a4':(.047,-.088),'awm':(-.004,-.205),'p90':(.004,.125)}
SWAT={'mp5':(.040,.040),'awm':(-.012,-.226)}   # an officer's finger is shorter and his knuckle lies further back: places it can reach
if bd=='Swat': AT.update(SWAT)
for g in sys.argv[2].split(','):
    f=f'_work/grip/out6/{bd}_{g}_R.pkl'; h=Hand(bd,'R'); r,t0=pickle.load(open(f,'rb')); T=gun_tris(g); P0=samples(T,.003); y0,z0=AT[g]; xs=rightx(P0,y0,z0); tg=torch.tensor([xs+.007,y0,z0],dtype=F); s=SDF(T,(-.085,y0-.10,z0-.12),(.085,y0+.08,z0+.09))
    tt=lambda k:torch.tensor(np.array(k),dtype=F)[None]; P,R,A,Sp,C=tt(r['pos']),tt(r['R']),tt(r['ang'])*D2R,tt(r['sp'])*D2R,tt(r['cmc'])*D2R; seg=torch.tensor(h.seg); m=((seg>=3)&(seg<=5)).nonzero()[:,0]; tip=((seg==5)&torch.tensor(h.pad)).nonzero()[:,0]
    x=(torch.tensor([[a,4.,3.,d] for a in(-10.,5.,20.) for d in(-22.,-8.,8.,22.)])*D2R).requires_grad_(True); n=len(x); opt=torch.optim.Adam([x],lr=.02); lo=torch.tensor([-25.,0,0,-27])*D2R; hi=torch.tensor([60.,30,20,27])*D2R
    def pose(y): k=len(y); a=torch.cat([A.repeat(k,1)[:,:3],y[:,:3],A.repeat(k,1)[:,6:]],1); q=torch.cat([y[:,3:],Sp.repeat(k,1)[:,1:]],1); return h.pose(P.repeat(k,1),R.repeat(k,1,1),a,q,C.repeat(k,1))
    for i in range(300):
        opt.zero_grad(); y=torch.minimum(torch.maximum(x,lo),hi); v=pose(y); sd=s(v[:,m])*1000; d=(v[:,tip].mean(1)-tg)*1000; L=(d**2).sum(1).add(1e-6).sqrt()*2+min(1,i/80)*2*torch.relu(-sd-.4).pow(2).sum(1)+3*(y[:,1:3]**2).sum(1)
        if bd=='Swat' and g in SWAT: z=s(v[:,tip])*1000; L=L+3*(-1.5*torch.logsumexp(-z/1.5,1)+1.5*math.log(len(tip)*.25)-.5).abs()   # the pad itself on the metal
        L.sum().backward(); opt.step()
    with torch.no_grad(): y=torch.minimum(torch.maximum(x,lo),hi); b=int(L.argmin()); v=pose(y[b:b+1]); fing=[h.lr[k][0].numpy() for k in range(15)]; o=dict(r); o['fing']=fing; o['v']=v[0].numpy(); a=np.array(r['ang'],float).copy(); a[3:6]=y[b,:3].numpy()/D2R; o['ang']=a; q=np.array(r['sp'],float).copy(); q[0]=float(y[b,3]/D2R); o['sp']=q; sd=s(v[:1][:,m])[0]*1000
    print(bd,g,'pad off the metal: nearest %.1f, middle %.1f'%(float(s(v[0,tip]).min()*1000),float(s(v[0,tip]).median()*1000)),'pad at',v[0,tip].mean(0).numpy().round(3),'lowest',float(v[0,m][:,1].min().round(decimals=3)),'miss %.1f'%float((v[0,tip].mean(0)-tg).norm()*1000),'pen %.1f'%float(-sd.min()),(y[b]/D2R).numpy().round()); pickle.dump((o,t0),open(f,'wb')); pic([gm(T),(o['v'],h.faces,(225,170,135))],o,h,f'{bd}_{g}_R',half=.095)
