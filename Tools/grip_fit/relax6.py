"""Pushes the skin out of the metal of a finished hold and changes as little else as possible, measured with true6.TrueSDF.
  python _work/grip/relax6.py <name in out6> [iters] [k=v ..]     writes _work/grip/out6_new/<name>.pkl and a before/after sheet
A firing hand is relaxed as one hand with two forefingers (at rest, on the trigger). The Glock's support hand also keeps out of both firing hands."""
import sys,os; sys.path.insert(0,'_work/grip')
from true6 import *
from true6 import _H
import fit6
from fit6 import *
NEW='_work/grip/out6_new'
O=dict(pen=6.,slack=.2,stay=.02,dp=.02,dr=.02,da=.004,even=.02,con=1.5,web=.3,trig=3.,coll=1.,cmc=.002,wr=.3,dw=1.,ddev=2.,hh=.8,clear=.95,th=1.,scan=0.,tx=0.,ty=0.,tz=0.,tw=0.,tk=0.,remy=0.,axis=1.,td=0.,dip=0.,dx=0.,dy=0.,bk=0.,ext=0.,pin=0.,isc=0.,nat=0.,px=0.,py=0.,pz=0.,touch=2.,mx=0.,my=0.,mz=0.,seed=0.)
def arm_of(name,side):
    b,w=name.split('_',1); g,_,k=w.replace('_R','').replace('_L','').partition('.')
    if not k: return armR(g) if side=='R' else armL(g)
    key=f'{g}.{k}'; return (np.array([.027,.079,-.770]),1.,.0022) if key=='awm.bolt' else (np.array(SHM[key]),-1.,.0022) if key in SHM else rarm(g,side)
def soup(h,v):
    T=v[h.faces[(h.seg[h.faces]>-2).all(1)]]; return out(T)
def capsule(a,b,r,n=12,m=4):
    d=b-a; l=np.linalg.norm(d); d=d/l; x=np.cross(d,np.eye(3)[np.argmin(abs(d))]); x/=np.linalg.norm(x); y=np.cross(d,x); ring=[]
    for e,s0 in ((a,-1),(b,1)):
        for k in (range(m+1) if s0<0 else range(m,-1,-1)): th=math.pi/2*(1-k/m); ring.append(e+s0*d*r*math.sin(th)+r*math.cos(th)*np.array([x*math.cos(2*math.pi*i/n)+y*math.sin(2*math.pi*i/n) for i in range(n)]))
    return out(np.array([t for p,q in zip(ring[:-1],ring[1:]) for i in range(n) for t in ([p[i],p[(i+1)%n],q[(i+1)%n]],[p[i],q[(i+1)%n],q[i]])]))
def solid_(h,x):
    """the hand as closed metal: its own skin, or, for the officer's loose points, a capsule on every bone and along the palm"""
    if not h.dots: return soup(h,x['v'])
    C=capsules(h); J=x['J']; r=radii(h,x['v'],J,C)/1000; T=[capsule(J[i],J[e],q) for (f,i,e,k),q in zip(C,r)]; pn=x['R']@h.pn; p=x['v'][h.seg==-1]
    for f in range(1,5): a,b=J[1],J[h.hb[f*3]]; t=(p-a)@(b-a)/((b-a)@(b-a)); m=(t>.35)&(t<1)&(np.linalg.norm(p-a-t[:,None]*(b-a),axis=1)<.022); q=(p[m]-a-t[m][:,None]*(b-a))@pn; T.append(capsule(a+(b-a)*.35,b,float(np.percentile(abs(q),50))))
    return np.concatenate(T)
def discs(h,v,J):
    """the officer's points as little discs lying on the skin, so that a picture shows a surface"""
    P=[];n0=[]
    for f,i,e,k in capsules(h): p=v[h.seg==k]; a,d=J[i],J[e]-J[i]; t=np.clip((p-a)@d/(d@d),0,1); q=p-a-t[:,None]*d; P.append(p); n0.append(q)
    p=v[h.seg==-1]; a=J[1]; ks=[J[h.hb[f*3]] for f in range(5)]; best=None
    for b in ks: d=b-a; t=np.clip((p-a)@d/(d@d),0,1); q=p-a-t[:,None]*d; l=np.linalg.norm(q,axis=1); best=(q,l) if best is None else (np.where((l<best[1])[:,None],q,best[0]),np.minimum(l,best[1]))
    P=np.concatenate(P+[p]); N=np.concatenate(n0+[best[0]]); N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9; x=np.cross(N,np.array([.3,.5,.81])); x/=np.linalg.norm(x,axis=1,keepdims=True); y=np.cross(N,x); r=.0042; c=[P+r*(x*math.cos(i*math.pi/3)+y*math.sin(i*math.pi/3)) for i in range(6)]; T=np.stack([np.stack([P,c[i],c[(i+1)%6]],1) for i in range(6)],1).reshape(-1,3,3); return T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3)
def skinpic(h,x,col): return (x['v'],h.faces,col) if not h.dots else (*discs(h,x['v'],x['J']),col)
def capsules(h):
    """finger bones and how thick the skin is round them: [(finger, bone, end, radius)]"""
    C=[]; wm=h.bind
    for k in range(15):
        i=h.hb[k]; e=h.hb[k+1] if k%3<2 else next((j for j in range(h.n) if h.par[j]==i),None)
        if e is not None: C.append((k//3,i,e,k))
    return C
def radii(h,v,J,C):
    r=[]
    for f,i,e,k in C:
        p=v[h.seg==k]; a,d=J[i],J[e]-J[i]; t=np.clip((p-a)@d/(d@d),0,1); r.append(float(np.percentile(np.linalg.norm(p-a-t[:,None]*d,axis=1),45 if h.dots else 60))*1000)
    return np.array(r)
def fingerdist(v,J,C,own):
    """distance (mm) of every finger's skin points from the bones of the other fingers: batch x points x bones (99 for its own)"""
    a=J[:,[c[1] for c in C]][:,None]; d=J[:,[c[2] for c in C]][:,None]-a; q=v[:,:,None]-a; t=torch.clamp((q*d).sum(-1)/(d*d).sum(-1),0,1); return ((q-t[...,None]*d)**2).sum(-1).add(1e-12).sqrt()*1000+own
def axis_pts(J,C,n=9): w=torch.linspace(0,1,n)[None,None,:,None]; return J[:,[c[1] for c in C]][:,:,None]*(1-w)+J[:,[c[2] for c in C]][:,:,None]*w
def bones_in(name,h,r,what):
    """the officer: mm of every finger inside the metal if it is as round as its points say (his loose points can miss an edge between them)"""
    q=lambda a:torch.tensor(np.asarray(a,float),dtype=F)[None]; a,sp,c,_=angles(h,r['fing']); h.pose(q(r['pos']),q(r['R']),q(a)*D2R,q(sp)*D2R,q(c)*D2R); J=h.J[0].numpy(); C=capsules(h); rad=radii(h,r['v'],J,C); P=axis_pts(torch.tensor(J,dtype=F)[None],C)[0].numpy().reshape(-1,3); m=measure([(metal(what),P)])[0].reshape(len(C),-1).min(1); d=np.maximum(0,rad-m); return ' '.join('%s %.1f'%('TIMRL'[f],d[f*3:f*3+3].max()) for f in range(5))
def othersdfs(name,v,d='_work/grip/out6_new'):
    """the firing hand under the Glock's support hand"""
    b=name.split('_')[0]; f=f'{d}/{b}_glock17_R.pkl'; f=f if os.path.exists(f) else f'_work/grip/out6/{b}_glock17_R.pkl'; q=pickle.load(open(f,'rb')); hr=hand(b,'R')
    return [TrueSDF(solid_(hr,x),v.min(0)-.02,v.max(0)+.02,.002) for x in q]
def relax(name,iters=500,**o):
    assert name not in ('Remy_sar21_L','Remy_sar21_R'),'set by the user by hand: do not refit'
    o={**O,**o}; L0=holds(name); side=L0[0][1]; b=name.split('_')[0]; h=hand(b,side); what=L0[0][3]; rs=[x[2] for x in L0]; nb=len(rs); t=lambda a:torch.tensor(np.asarray(a,float),dtype=F)
    A=[angles(h,r['fing']) for r in rs]; ang0=t(np.stack([a[0] for a in A]))*D2R; sp0=t(np.stack([a[1] for a in A]))*D2R; cmc0=t(A[0][2])*D2R; R0=t(rs[0]['R']); p0=t(rs[0]['pos']); V0=t(np.stack([r['v'] for r in rs])); idx=torch.tensor([3,4,5])
    tp0=None
    if o['remy']:   # start from the player's finished hold on this body's bones
        n_=name.split('_',1)[1]; hq=hand('Remy',side); M=[mapped(b,n_,q if nb>1 else 1) for q in range(nb)]; A=[angles(hq,m['fing']) for m in M]; ang0=t(np.stack([a[0] for a in A]))*D2R; sp0=t(np.stack([a[1] for a in A]))*D2R; cmc0=t(A[0][2])*D2R; R0=t(M[0]['R']); p0=t(M[0]['pos'])
        ct=capsules(hq)[2][2]; o['tx'],o['ty'],o['tz']=M[0]['J'][ct].tolist(); tp0=t(M[-1]['v'][(hq.seg==5)&hq.pad].mean(0)); jq=M[-1]['J']; cq=capsules(hq)[5]; td0=t(jq[cq[2]]-jq[cq[1]]); td0=td0/td0.norm(); print('   thumb end',[round(o[k],3) for k in('tx','ty','tz')],'trigger pad',tp0.numpy().round(3).tolist())
        with torch.no_grad(): V0=h.pose(p0.repeat(nb,1),R0.repeat(nb,1,1),ang0,sp0,cmc0.repeat(nb,1))
    with torch.no_grad(): v=h.pose(p0.repeat(nb,1),R0.repeat(nb,1,1),ang0,sp0,cmc0.repeat(nb,1)); assert (v-V0).abs().max()<2e-4,float((v-V0).abs().max()); J0=h.J.clone()
    sh=t([o['mx'],o['my'],o['mz']])*.001; p0=p0+sh; V0=V0+sh; J0=J0+sh
    allv=V0.numpy()[:,h.seg>-2].reshape(-1,3); sdf=TrueSDF(metal(what),allv.min(0)-(.035 if o['remy'] else .02),allv.max(0)+(.035 if o['remy'] else .02)); more=othersdfs(name,allv) if what=='glock17' and name.endswith('_L') else []
    e=torch.tensor(edges(h)); part=torch.tensor(skin(h,rs[0]['v'])[1]); solid=(part>-2).nonzero()[:,0]; fc=torch.tensor(h.faces[(h.seg[h.faces]>-2).all(1)]) if not h.dots else None
    def pts(v): P=torch.cat([v,(v[:,e[:,0]]+v[:,e[:,1]])/2],1)[:,solid] if len(e) else v[:,solid]; return torch.cat([P,v[:,fc].mean(2)],1) if fc is not None else P
    C=capsules(h); axw=torch.ones(1,len(C),1); axw[0,5]=0. if o['pin'] else 1.; rad=radii(h,rs[0]['v'],rs[0]['J'],C); fi=torch.tensor(np.nonzero(h.seg>=0)[0]); own=torch.tensor(np.array([[99. if h.seg[i]//3==c[0] else 0. for c in C] for i in fi.tolist()]),dtype=F); rt=torch.tensor(rad,dtype=F); need=torch.minimum(fingerdist(V0[:,fi],J0,C,own),rt); base=torch.tensor(np.array([[h.seg[i]%3==0 and c[3]%3==0 for c in C] for i in fi.tolist()])); need=torch.where(base,need,torch.maximum(need,rt*o['clear']))   # knuckles may crowd as they did, the rest of the fingers may not
    seg,pad,patch=torch.tensor(h.seg),torch.tensor(h.pad),torch.tensor(h.patch); G=[]; near=lambda x:torch.stack([m(x) for m in [sdf]+more]).min(0)[0]*1000; sd0=near(V0)
    for q in range(nb):
        for m in [((seg==k)&pad) for k in range(15)]+[patch==k for k in range(3)]:
            m=m.nonzero()[:,0]
            if len(m)>=3 and float(sd0[q,m].min())<o['touch']: G.append((q,m))
        for f in range(6):
            m=((seg==-1) if f==5 else (seg//3==f)&(seg>=0)).nonzero()[:,0]
            if float(sd0[q,m].min())<o['touch']: G.append((q,m))
    wst=torch.where((seg>=0)&(seg<3),o['th'],1.); wda=torch.tensor([o['th']]*3+[1.]*12); webi=torch.tensor(h.webi); tip=((seg==5)&pad).nonzero()[:,0]; arm=arm_of(name,side); w0,dv0,_,_=wrist6(h,p0[None],R0[None],arm); pn=R0@t(h.pn); l=R0@t(h.l); f_=R0@t(h.f)
    S=[(0,0,0,0),(-2,0,0,0),(-4,0,0,0),(-2,0,0,4),(-2,0,0,-4),(-2,2,0,0),(-2,-2,0,0),(-2,0,-3,0)]; S=S+[(-2,0,-6,0),(-2,0,-11,0),(-3,0,-6,4),(-3,0,-6,-4)] if o['bk'] else S; B=len(S); dp=(torch.stack([(pn*a+l*c+f_*d)*.001 for a,c,d,_ in S])).clone().requires_grad_(True); rv=torch.stack([l*g*D2R for *_,g in S]).clone().requires_grad_(True)
    da=torch.zeros(B,15,requires_grad=True); ds=torch.zeros(B,4,requires_grad=True); dc=torch.zeros(B,2,requires_grad=True); di=torch.zeros(B,4,requires_grad=True)
    if o['td']: G=[(q,m) for q,m in G if not(q==1 and 3<=int(seg[m[0]])<=5)]
    tipj=C[2][2]; tgt=t([o['tx'],o['ty'],o['tz']])
    if o['scan']:   # look for another place for the thumb first: thousands of thumbs on the hand as it is
        torch.manual_seed(int(o['seed'])); best=[]
        with torch.no_grad():
            tm=((seg>=0)&(seg<3)).nonzero()[:,0]; ti=(fi[:,None]==tm[None]).any(1); fo=torch.tensor([c[0]!=0 for c in C])
            for _ in range(int(o['scan'])):
                n=256; a=ang0[:1].repeat(n,1); a[:,:3]=torch.rand(n,3)*t([65,70,70])*D2R+t([-22,-12,-10])*D2R; c=(torch.rand(n,2)*2-1)*t([55,60])*D2R; P=(p0-pn*.002).repeat(n,1); v=h.pose(P,R0.repeat(n,1,1),a,sp0[:1].repeat(n,1),c); J=h.J
                sd=near(v[:,tm]); d=fingerdist(v[:,fi],J,C,own); col=torch.relu(rt-d)**2; m=(own[:,0]==0)|(own[:,0]>0); cl=col[:,ti][:,:,fo].sum((1,2))+col[:,~ti][:,:,~fo].sum((1,2)); L=torch.relu(-sd-.3).pow(2).sum(1)*.5+cl+2*torch.relu(sd[:,pad[tm]].min(1)[0]-1)**2+o['tw']*(J[:,tipj]-tgt).norm(dim=1)*1000+.004*((c/D2R)**2).sum(1)+.003*((a[:,:3]/D2R-t([12,18,18]))**2).sum(1)
                k=L.topk(3,largest=False)[1]; best+=[(float(L[i]),a[i,:3].clone(),c[i].clone()) for i in k]
        best.sort(key=lambda x:x[0]); print('   thumb search',[(round(q[0],1),(q[1]/D2R).round().int().tolist(),(q[2]/D2R).round().int().tolist()) for q in best[:3]]); ang0=ang0.clone(); ang0[:,:3]=best[0][1]; cmc0=best[0][2]
        with torch.no_grad(): V0=h.pose(p0.repeat(nb,1),R0.repeat(nb,1,1),ang0,sp0,cmc0.repeat(nb,1))
    if nb>1: tpt=(tp0 if tp0 is not None else V0[1,tip].mean(0))+t([o['px'],o['py'],o['pz']])*.001
    if o['dx']: td0=t([o['dx'],o['dy'],math.sqrt(1-o['dx']**2-o['dy']**2)])
    opt=torch.optim.Adam([dict(params=[dp],lr=.0004),dict(params=[rv],lr=.004),dict(params=[da,di],lr=.01),dict(params=[ds],lr=.005),dict(params=[dc],lr=.012)])
    lo=torch.minimum(t([-25,-15,-20]+[-10,0,0]*4)*D2R,ang0.min(0)[0]); hi=torch.maximum(t([50,60,75]+[92,108,72]*4)*D2R,ang0.max(0)[0]); lo1=lo[3:6].clone(); lo1[0]=min(float(lo1[0]),-o['ext']*D2R) if o['ext'] else lo1[0]; sl=torch.maximum(torch.tensor(14*D2R),sp0.abs().max(0)[0]); hist=None
    def state():
        P=p0+dp; R=rod(rv)@R0; a=torch.minimum(torch.maximum(ang0[0]+da,lo),hi); s=torch.minimum(torch.maximum(sp0[0]+ds,-sl),sl); c=cmc0+dc; out_=[(a,s)]
        if nb>1: a1=torch.minimum(torch.maximum(ang0[1,3:6]+di[:,:3],lo1),hi[3:6]); out_.append((torch.cat([a[:,:3],a1,a[:,6:]],1),torch.cat([sp0[1,:1]+di[:,3:],s[:,1:]],1)))
        return P,R,out_,c
    def index_search():   # the trigger finger anew, from where every start has brought the hand
        with torch.no_grad():
            P,R,Q,c=state(); im=((seg>=3)&(seg<=5)).nonzero()[:,0]; K=700
            for j in range(B):
                bst=(1e9,None)
                for _ in range(int(o['isc'])):
                    y=torch.rand(K,4)*t([75,80,45,34])*D2R+t([-24,10,8,-26])*D2R; a=Q[1][0][j:j+1].repeat(K,1); a[:,3:6]=y[:,:3]; sj=Q[1][1][j:j+1].repeat(K,1); sj[:,0]=y[:,3]; vv=h.pose(P[j:j+1].repeat(K,1),R[j:j+1].repeat(K,1,1),a,sj,c[j:j+1].repeat(K,1)); q=h.J; mi=(vv[:,tip].mean(1)-tpt).norm(dim=1)*1000; dd=q[:,C[5][2]]-q[:,C[5][1]]; dd=dd/dd.norm(dim=1,keepdim=True); ax=sdf(axis_pts(q,C)[:,3:6])*1000; pe=torch.relu(rt[3:6][None,:,None]*.95-ax).amax((1,2)); pv=torch.relu(-sdf(vv[:,im])*1000).amax(1); fd=torch.relu(rt[None,None,6:9]-fingerdist(vv[:,im],q,C,torch.zeros(1))[:,:,6:9]-6).amax((1,2)); l=mi+12*(1-(dd*td0).sum(1))+2*pe+2*pv+fd+.05*((y[:,2]-.55*y[:,1])/D2R).abs(); i=int(l.argmin())
                    if float(l[i])<bst[0]: bst=(float(l[i]),y[i].clone(),float(mi[i]))
                di[j,:3]=bst[1][:3]-ang0[1,3:6]; di[j,3]=bst[1][3]-sp0[1,0]
            if 1: print('   index search, last start: cost %.1f miss %.1f'%(bst[0],bst[2]),(bst[1]/D2R).round().int().tolist())
    for it in range(iters):
        if o['isc'] and it==int(iters*.5): index_search()
        opt.zero_grad(); P,R,Q,c=state(); L=0; k=min(1.,it/(iters*.5))
        for q,(a,s) in enumerate(Q):
            v=h.pose(P,R,a,s,c); J=h.J; x=pts(v); sd=sdf(x)*1000; pen=torch.relu(-sd-o['slack'])**2; L=L+o['pen']*(.15+.85*k+3*(it>.8*iters))*pen.sum(1)/nb
            for m in more: L=L+o['pen']*(.15+.85*k)*(torch.relu(-m(x)*1000-o['hh'])**2).sum(1)/len(more)
            sv=near(v)
            for gq,m in G:
                if gq==q: y=sv[:,m]; sm=-.4*torch.logsumexp(-y/.4,1); L=L+o['con']*torch.relu(sm-.3)**2/nb
            L=L+o['stay']*((((v-V0[q])*1000)**2).sum(2)*wst)[:,seg>-2].mean(1)
            d=fingerdist(v[:,fi],J,C,own); L=L+o['coll']*(torch.relu(need[q]-d-.2)**2).sum((1,2))/nb
            if h.dots and o['axis']: ax=axis_pts(J,C); sa=sdf(ax)*1000; L=L+o['axis']*o['pen']*(.15+.85*k)*((torch.relu(rt[None,:,None]*.95-sa)**2)*axw).sum((1,2))/nb*.5
            if o['pin']: L=L+o['pin']*(((J[:,[C[5][1],C[5][2]]]-J0[0,[C[5][1],C[5][2]]])*1000)**2).sum((1,2))
            if q==1 and o['td']: dd=J[:,C[5][2]]-J[:,C[5][1]]; L=L+o['td']*(1-(dd*td0).sum(1)/dd.norm(dim=1))
            if q==1 and o['dip']: L=L+o['dip']*((torch.relu(28*D2R-a[:,5])/D2R)**2+(torch.relu(35*D2R-a[:,4])/D2R)**2)
            if q==1: L=L+o['trig']*(((v[:,tip].mean(1)-tpt)*1000)**2).sum(1)
        if o['tk']: L=L+o['tk']*(J[:,tipj]-tgt).norm(dim=1)*1000
        a=Q[0][0]; D=da/D2R; Fg=D[:,3:].reshape(B,4,3); s0=1 if nb>1 else 0
        L=L+o['dp']*((dp*1000)**2).sum(1)+o['dr']*((rv/D2R)**2).sum(1)+o['da']*(D**2*wda).sum(1)+o['cmc']*o['th']*((dc/D2R)**2).sum(1)+o['da']*((ds/D2R)**2).sum(1)*2+o['da']*(0. if o['isc'] else .2 if o['td'] else 1.)*((di/D2R)**2).sum(1)+o['even']*((Fg[:,s0+1:]-Fg[:,s0:-1])**2).sum((1,2))/3
        if o['nat']: L=L+o['nat']*((Fg[:,s0:]*0+a[:,3:].reshape(B,4,3)[:,s0:]/D2R)[:,:,2]-.5*a[:,3:].reshape(B,4,3)[:,s0:,1]/D2R).pow(2).sum(1)
        if nb>1: wy=(v[:,webi]-V0[1,webi]).mean(1)[:,1]*1000; L=L+o['web']*torch.relu(-wy-.5)**2
        wa,dv,_,_=wrist6(h,P,R,arm); L=L+o['wr']*(torch.relu(wa-w0-o['dw'])**2+torch.relu(dv.abs()-dv0.abs()-o['ddev'])**2)
        L.sum().backward(); opt.step()
        if it==int(iters*.7):
            for g in opt.param_groups: g['lr']*=.3
    with torch.no_grad():
        P,R,Q,c=state(); bst=int(L.argmin()); wa,dv,_,sw=wrist6(h,P,R,arm); res=[]
        for q,(a,s) in enumerate(Q):
            v=h.pose(P,R,a,s,c); r=dict(rs[q]); f=lambda x:x[bst].numpy().astype(np.float32).copy(); sd=sdf(v[bst])*1000; sd[seg<=-2]=99; sd=sd.numpy()
            r.update(pos=f(P),R=f(R),ang=f(a/D2R),sp=f(s/D2R),cmc=f(c/D2R),fing=[h.lr[k][bst].numpy().copy() for k in range(15)],v=f(v),J=f(h.J),sd=sd,pen=float(-sd.min()),npen=int((sd<-1.5).sum()),loss=float(L[bst]))
            gp={k:float(np.percentile(sd[m],12)) for k in range(15) if (m:=(h.seg==k)&h.pad).sum()}; gp.update({'p%d'%k:float(np.percentile(sd[h.patch==k],12)) for k in range(3)}); r['gaps']=gp
            if q==0: r.update(wrist=float(wa[bst]),dev=float(dv[bst]),swing=float(SW[sw[bst]]/D2R))
            else:
                r.update(wrist=-1,dev=float(dv[bst]),swing=float(SW[sw[bst]]/D2R),ta=np.r_[r['ang'][3:6],r['sp'][0]].round().tolist()); tg=np.array(TG.get(what,RC[what]['trig']),float)+np.array([.004,0,.0085]); r['miss']=float(np.linalg.norm(r['v'][tip.numpy()].mean(0)-tg)*1000)
            if q==1: print('   pad %.1f mm from where it was sent'%(np.linalg.norm(r['v'][tip.numpy()].mean(0)-tpt.numpy())*1000))
            res.append(r)
    n=L0[0][2]; new=(side,res[0]) if '.' in name.split('_',1)[1] else tuple(res) if nb>1 else res[0]; report(name,new,rs,res,h,float(w0),float(dv0)); return new
def cross(h,v):
    """deepest skin (mm) of one finger inside another, exact, per pair"""
    if h.dots: return None
    T=[soup_f(h,v,f) for f in range(5)]; return [(v[(h.seg>=0)&(h.seg//3!=f)],T[f]) for f in range(5)]
def soup_f(h,v,f): m=(h.seg//3==f)&(h.seg>=0); return v[h.faces[m[h.faces].all(1)]]
def crossmm(h,vs):
    J=[(T,p) for v in vs for p,T in cross(h,v)]; m=measure(J); return [max(0.,-min(float(x.min()) for x in m[i*5:i*5+5])) for i in range(len(vs))]
def report(name,new,rs,res,h,w0,d0):
    os.makedirs(NEW,exist_ok=True); pickle.dump(new,open(f'{NEW}/{name}.pkl','wb')); print(name); table([name]); os.environ['DIR']=NEW; table([name]); os.environ.pop('DIR')
    r,q=rs[0],res[0]; a0=np.stack([angles(h,x['fing'])[0] for x in rs]); da=np.stack([x['ang'] for x in res])-a0; tr=lambda a,b:math.degrees(math.acos(np.clip((np.trace(a.astype(float)@b.astype(float).T)-1)/2,-1,1))); pc=lambda x:x['pos'].astype(float)+x['R'].astype(float)@h.palmc
    print(f'   wrist {w0:.0f}->{q["wrist"]:.0f} dev {d0:.0f}->{q["dev"]:.0f}; palm moved {((pc(q)-pc(r))*1000).round(1).tolist()} mm, turned {tr(q["R"],r["R"]):.1f} deg; skin moved mean {np.linalg.norm(q["v"]-r["v"],axis=1)[h.seg>-2].mean()*1000:.1f} max {np.linalg.norm(q["v"]-r["v"],axis=1)[h.seg>-2].max()*1000:.1f}'); print('   bends',[x.astype(int).tolist() for x in np.stack([x['ang'] for x in res]).round()],'\n   change',[x.astype(int).tolist() for x in da.round()],'sp',q['sp'].round(1).tolist(),'was',angles(h,r['fing'])[1].round(1).tolist(),'cmc',q['cmc'].round(1).tolist(),'was',angles(h,r['fing'])[2].round(1).tolist())
    if not h.dots: print('   finger in finger mm: before',np.round(crossmm(h,[x['v'] for x in rs]),1),'after',np.round(crossmm(h,[x['v'] for x in res]),1))
    if h.dots:
        for i in range(len(rs)): print('   round fingers in metal mm:',bones_in(name,h,rs[i],holds(name)[0][3]),'->',bones_in(name,h,res[i],holds(name)[0][3]))
    if len(res)>1: print('   trigger miss %.1f -> %.1f; web moved %s mm'%(rs[1]['miss'],res[1]['miss'],((res[0]['v'][h.webi]-rs[0]['v'][h.webi]).mean(0)*1000).round(1).tolist()))
    w=name.split('_',1)[1]; T=metal(w.replace('_R','').replace('_L','')); rows=[]; other=[]
    if name.endswith('glock17_L'): f=f'{NEW}/{name[:-1]}R.pkl'; f=f if os.path.exists(f) else f'_work/grip/out6/{name[:-1]}R.pkl'; hr=hand(name.split('_')[0],'R'); oq=pickle.load(open(f,'rb')); other=[skinpic(hr,oq[1],(225,170,135))]; print('   in the firing hand mm:',handhand(name,rs[0],oq),'->',handhand(name,res[0],oq))
    c=rs[0]['v'][h.seg>=0].mean(0)
    for i in range(len(rs)):
        for x in (rs[i],res[i]): rows.append(sheet([gm(T)]+other+[skinpic(h,x,(150,190,225) if h.side=='L' else (225,170,135))],c,half=.085,size=300))
    big=[sheet([gm(T)]+other+[skinpic(h,x,(150,190,225) if h.side=='L' else (225,170,135))],c,half=.075,size=420,views=('right','left','below','front')) for x in res]; Image.fromarray(np.concatenate(big)).save(f'{NEW}/{name}_big.png')
    Image.fromarray(np.concatenate(rows)).save(f'{NEW}/{name}.png')
def handhand(name,r,oq):
    h=hand(name.split('_')[0],'L'); hr=hand(name.split('_')[0],'R')
    P,p=skin(h,r['v']); P=P[p>-2]; m=measure([(solid_(hr,x),P) for x in oq]); return [round(max(0.,-float(x.min())),1) for x in m]
if __name__=='__main__':
    torch.set_num_threads(4); k=dict(a.split('=') for a in sys.argv[2:] if '=' in a); it=[int(a) for a in sys.argv[2:] if '=' not in a]; relax(sys.argv[1],*(it or [500]),**{a:float(b) for a,b in k.items()})
