import json, sys, time, os, math, numpy as np, ctypes
try: ctypes.windll.kernel32.SetPriorityClass(ctypes.windll.kernel32.GetCurrentProcess(),0x40)   # idle priority: the user is gaming
except Exception: pass
import torch; torch.set_num_threads(3); F=torch.float32
SC={'Remy':1.76,'Swat':1.72,'Lewis':1.71,'Jody':1.59}
VOX=.0015
class Hand:
    def __init__(s,body,side):
        s.body,s.side=body,side; B=[];P={};V=[];W=[];Fc=[];mesh=-1;base=0;bp={}
        for l in open(f'_work/grip/d/{body}_{side}.txt'):
            t=l.split()
            if t[0]=='H': s.H=float(t[1])
            elif t[0]=='B': f=np.array(t[4:],float); B.append((t[1],int(t[2]),int(t[3]),f[:12].reshape(3,4),f[12:].reshape(3,4)))
            elif t[0]=='M': base=len(V); bp={}
            elif t[0]=='P': bp[int(t[1])]=np.array(t[2:],float).reshape(3,4)
            elif t[0]=='V':
                v=np.array(t[1:4]+['1'],float); w={}
                for i in range(4,len(t),2): w[int(t[i])]=float(t[i+1])
                tot=sum(w.values()); V.append({b:(x/tot,bp[b]@v) for b,x in w.items()})
            elif t[0]=='F': Fc.append([base+int(x) for x in t[1:]])
        s.B=B; s.n=len(B); s.s=SC[body]/s.H; s.names=[b[0] for b in B]
        # vertices in each bone's own space (4 influences at most)
        K=max(len(v) for v in V); N=len(V); idx=np.zeros((N,K),int); wt=np.zeros((N,K)); loc=np.zeros((N,K,3))
        for i,v in enumerate(V):
            for k,(b,(x,p)) in enumerate(v.items()): idx[i,k]=b; wt[i,k]=x; loc[i,k]=p
        hand=1; wm=[np.vstack([b[3],[0,0,0,1]]) for b in B]; hr=wm[hand][:3,:3]; hr=hr/np.linalg.norm(hr,axis=0)
        # bind world positions / normals
        bw=np.zeros((N,3))
        for k in range(K): bw+=wt[:,k:k+1]*(np.einsum('nij,nj->ni',np.stack([wm[b][:3,:3] for b in idx[:,k]]),loc[:,k])+np.stack([wm[b][:3,3] for b in idx[:,k]]))
        Fc=np.array(Fc); nr=np.zeros((N,3)); fn=np.cross(bw[Fc[:,1]]-bw[Fc[:,0]],bw[Fc[:,2]]-bw[Fc[:,0]]); [np.add.at(nr,Fc[:,k],fn) for k in range(3)]; nr/=np.linalg.norm(nr,axis=1,keepdims=True)+1e-12
        cen=bw.mean(0)
        s.faces=Fc; s.dots=False; s.bind=bw; pos=[m[:3,3] for m in wm]
        hb={b[2]:i for i,b in enumerate(B) if b[2]>=0}; s.hb=hb   # human bone 0..14 (thumb, index, middle, ring, little x3) -> list index
        def ch(i): return [j for j in range(len(B)) if B[j][1]==i]
        fdir=pos[hb[6]]-pos[hand]; fdir/=np.linalg.norm(fdir); lit=pos[hb[12]]-pos[hb[3]]; lit-=fdir*(lit@fdir); lit/=np.linalg.norm(lit)
        # f x n = l for the right hand -> n = l x f ; left hand mirrored
        pn=np.cross(lit,fdir) if side=='R' else np.cross(fdir,lit)
        s.f,s.pn,s.l=[hr.T@v for v in (fdir,pn,lit)]   # hand frame in the hand bone's local axes
        # flexion axes in every finger joint's local space
        s.par=[b[1] for b in B]; s.L=[np.vstack([b[4],[0,0,0,1]]) for b in B]
        s.fl=np.zeros((15,3)); s.sp=np.zeros((5,3)); s.seglen={}; s.pad=np.zeros((N,),bool); dom=idx[np.arange(N),wt.argmax(1)]; s.dom=dom
        inv={v:k for k,v in hb.items()}
        s.seg=np.array([inv.get(d,-1) for d in dom]); s.seg[dom==0]=-2
        if body=='Swat':   # its exported triangles are unusable (second sub-mesh offset lost): take each vertex's outward direction from the bone it hangs on
            nr=np.zeros((N,3))
            for i in range(N):
                b=dom[i]; k=[j for j in range(len(B)) if B[j][1]==b]; a0=pos[b]
                if s.seg[i]==-1: o=(bw[i]-a0)@pn; nr[i]=pn*np.sign(o) if abs(o)>.003 else 0; continue
                e=(pos[k[0]] if k else a0+(a0-pos[B[b][1]]))-a0; t=np.clip((bw[i]-a0)@e/(e@e),0,1); q=bw[i]-a0-t*e; nr[i]=q/(np.linalg.norm(q)+1e-9)
            Fc=np.stack([np.arange(N)]*3,1); s.faces=Fc; s.dots=True
        for h in range(15):
            i=hb[h]; c=ch(i); tip=pos[hb[h+1]] if h%3<2 else (pos[c[0]] if c else pos[i]+(pos[i]-pos[B[i][1]])); d=tip-pos[i]; d/=np.linalg.norm(d)
            if h<3: tow=lit-d*(lit@d); tow/=np.linalg.norm(tow); q=pn-d*(pn@d); q/=np.linalg.norm(q); pd=.45*q+.9*tow; pd/=np.linalg.norm(pd)
            else: pd=pn-d*(pn@d); pd/=np.linalg.norm(pd)
            ax=np.cross(d,pd); Rw=wm[i][:3,:3]/np.linalg.norm(wm[i][:3,:3],axis=0); s.fl[h]=Rw.T@ax
            if h%3==0: s.sp[h//3]=Rw.T@pd; 
            m=s.seg==h; s.pad|=m&((nr@pd)>.35)
            s.seglen[h]=np.linalg.norm(tip-pos[i])*s.s
            if h==0: s.thd=Rw.T@d
            if h==3: s.idir=hr.T@d
        m=(s.seg==-1)&((nr@pn)>.35)
        rel=(bw-pos[hand])@fdir; mid=np.linalg.norm(pos[hb[6]]-pos[hand]); side_=((bw-pos[hand])@lit)
        s.pad|=m&(rel>mid*.15)
        # palm patches: knuckle row, thenar, hypothenar, middle
        s.patch=np.full(N,-1); k=m&(rel>mid*.15); lo=np.percentile(side_[k],50)
        s.patch[k&(rel>mid*.68)]=0; s.patch[k&(rel<=mid*.68)&(side_<lo)]=1; s.patch[k&(rel<=mid*.68)&(side_>=lo)]=2
        mm=(pos[hb[1]]+pos[hb[3]])/2-pn*0; dd=np.linalg.norm(bw-(.5*pos[hb[1]]+.5*pos[hb[3]]),axis=1); s.webi=np.argsort(dd+99*(~((s.seg==-1)|(s.seg==0)|(s.seg==1)|(s.seg==3))))[:max(4,N//150)]
        s.palmc=hr.T@((bw[k&(rel>mid*.3)].mean(0)-pos[hand]))*s.s
        T=lambda a:torch.tensor(np.asarray(a),dtype=F)
        s.tidx=torch.tensor(idx); s.twt=T(wt); s.tloc=T(loc); s.tL=T(np.stack(s.L)); s.tfl=T(s.fl); s.tsp=T(s.sp); s.tthd=T(s.thd)
        s.N=N
    def pose(s,pos,R,ang,splay,cmc):
        # pos Bx3, R Bx3x3 (hand bone in target space), ang Bx15 flexion (thumb 0..2 too), splay Bx4, cmc Bx2 (thumb abduction, twist)
        B=pos.shape[0]; M=[None]*s.n; I=torch.eye(4).expand(B,4,4); M[1]=I; s.lr={}
        M[0]=torch.linalg.inv(s.tL[1]).expand(B,4,4)   # the forearm stays in line with the hand while fitting
        inv={v:k for k,v in s.hb.items()}
        for i in range(2,s.n):
            Lm=s.tL[i].expand(B,4,4)
            if i in inv:
                h=inv[i]; D=rod(s.tfl[h].expand(B,3)*ang[:,h:h+1])
                if h%3==0:
                    if h==0: D=rod(s.tsp[0].expand(B,3)*cmc[:,0:1])@rod(s.tthd.expand(B,3)*cmc[:,1:2])@D
                    else: D=rod(s.tsp[h//3].expand(B,3)*splay[:,h//3-1:h//3])@D
                if h%3==2 and getattr(s,'tipR',None) is not None: D=s.tipR[h//3][None]@D   # the nail turned or the tip leaned by hand in the grip editor
                Q=torch.zeros(B,4,4); Q[:,:3,:3]=D; Q[:,3,3]=1; Lm=Lm@Q; s.lr[h]=Lm[:,:3,:3]
            M[i]=M[s.par[i]]@Lm
        A=torch.stack(M,1)   # B n 4 4
        out=0
        for k in range(s.tidx.shape[1]):
            a=A[:,s.tidx[:,k]]; out=out+s.twt[:,k][None,:,None]*(torch.einsum('bnij,nj->bni',a[...,:3,:3],s.tloc[:,k])+a[...,:3,3])
        s.J=A[:,:,:3,3]*s.s@R.transpose(1,2)+pos[:,None]
        return out*s.s@R.transpose(1,2)+pos[:,None]
def rod(v):
    th=(v*v).sum(-1,keepdim=True).add(1e-12).sqrt(); k=v/th; K=torch.zeros(v.shape[0],3,3); K[:,0,1]=-k[:,2];K[:,0,2]=k[:,1];K[:,1,0]=k[:,2];K[:,1,2]=-k[:,0];K[:,2,0]=-k[:,1];K[:,2,1]=k[:,0]
    t=th[...,None]; return torch.eye(3)+torch.sin(t)*K+(1-torch.cos(t))*K@K
def gun_tris(n):
    g=json.load(open(f'Assets/Resources/Guns/{n}.json')); T=[]
    for p in g['parts']: T.append(np.array(p['v'],float).reshape(-1,3,3)+np.array(p.get('pv') or [0,0,0]))
    T=np.concatenate(T)
    if n in('awm','r870'): T=(T*np.array([-1.,1,1]))[:,::-1].copy()   # these models came in mirrored (bolt, port on the left): the game flips them too
    if n=='awm':   # the grip two centimetres longer, as in GunKit.AwmGrip
        ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); z=T[:,:,2]; T[:,:,1]-=np.where((z>-.264)|(z<-.40),0,.022*ss(-.055,-.095,T[:,:,1])*ss(-.385,-.310,z))
    return T
def samples(T,h):
    out=[]
    for a,b,c in T:
        L=max(np.linalg.norm(b-a),np.linalg.norm(c-a),np.linalg.norm(c-b)); n=max(1,int(math.ceil(L/h)))
        i,j=np.meshgrid(np.arange(n+1),np.arange(n+1),indexing='ij'); m=i+j<=n; u=i[m]/n; v=j[m]/n; out.append(a+np.outer(u,b-a)+np.outer(v,c-a))
    return np.concatenate(out)
class SDF:
    def __init__(s,T,lo,hi):
        s.lo=np.array(lo); dim=np.ceil((np.array(hi)-s.lo)/VOX).astype(int)+1; s.dim=dim; pts=[]
        m=((T.max(1)>s.lo-.01)&(T.min(1)<np.array(hi)+.01)).all(1)
        p=samples(T[m],VOX*.7); q=np.round((p-s.lo)/VOX).astype(int); ok=((q>=0)&(q<dim)).all(1); p,q=p[ok],q[ok]
        near=torch.full((*dim,3),99.); near[q[:,0],q[:,1],q[:,2]]=torch.tensor(p,dtype=F)
        g=torch.stack(torch.meshgrid(*[torch.arange(d)*VOX+l for d,l in zip(dim,s.lo)],indexing='ij'),-1).float(); d=((near-g)**2).sum(-1)
        occ=torch.zeros(*dim,dtype=torch.bool); occ[q[:,0],q[:,1],q[:,2]]=True
        for st in (32,16,8,4,2,1,1):
            for ax in range(3):
                for sg in (st,-st):
                    n2=torch.roll(near,sg,ax); 
                    sl=[slice(None)]*4; sl[ax]=slice(0,sg) if sg>0 else slice(sg,None); n2[tuple(sl)]=99.
                    d2=((n2-g)**2).sum(-1); u=d2<d; near[u]=n2[u]; d[u]=d2[u]
        # inside = metal on both sides along x (guns are flat shells, open meshes included)
        a=torch.cummax(occ.byte(),0)[0].bool(); b=torch.flip(torch.cummax(torch.flip(occ,[0]).byte(),0)[0],[0]).bool(); ins=a&b
        s.g=(d.sqrt()*torch.where(ins,-1.,1.)); s.tlo=torch.tensor(s.lo,dtype=F); s.tdim=torch.tensor(dim)
    def __call__(s,p):
        u=(p-s.tlo)/VOX; c=torch.minimum(torch.clamp(u,min=0.),(s.tdim-1.001).float()); ext=((u-c)**2).sum(-1).add(1e-12).sqrt()*VOX
        i=c.detach().long(); f=c-i; r=0
        for a in (0,1):
            for b in (0,1):
                for e in (0,1):
                    w=(f[...,0] if a else 1-f[...,0])*(f[...,1] if b else 1-f[...,1])*(f[...,2] if e else 1-f[...,2]); r=r+w*s.g[i[...,0]+a,i[...,1]+b,i[...,2]+e]
        return r+ext
D2R=math.pi/180
def fit(h,sdf,at,f,n,flex,thumb,index_straight=False,iters=450,starts=None,wpos=0.,verbose=False,ori=30.,avoid=None,thumbdir=None,web=None,webw=.06,tips=(),cmcs=None,palmw=1.2):
    """at: where the palm centre should start (target space), f/n: wrist->knuckles and palm-facing directions"""
    f=np.array(f,float); f/=np.linalg.norm(f); n=np.array(n,float); n-=f*(n@f); n/=np.linalg.norm(n); l=np.cross(f,n) if h.side=='R' else np.cross(n,f)
    A=np.stack([f,n,l],1)@np.stack([h.f,h.pn,h.l],1).T
    U,_,Vt=np.linalg.svd(A); A=U@Vt; R0=torch.tensor(A,dtype=F)
    starts=starts or [(0,0,0),(12,0,0),(-12,0,0),(0,.01,0),(0,-.01,0),(0,0,.01)]
    B=len(starts); rv0=torch.stack([torch.tensor(l*a*D2R,dtype=F) for a,_,_ in starts])
    Rs=rod(rv0)@R0; p0=torch.stack([torch.tensor(np.array(at)+l*b-n*(.012+c)-(A@h.palmc),dtype=F) for a,b,c in starts])
    rv=torch.zeros(B,3,requires_grad=True); dp=torch.zeros(B,3,requires_grad=True)
    fl0=torch.tensor([thumb[2],thumb[3],thumb[4]]+list(flex),dtype=F)*D2R; ang=(fl0*.6).repeat(B,1).clone().requires_grad_(True); sp=torch.zeros(B,4,requires_grad=True); cmc=(torch.tensor(cmcs if cmcs else [thumb[:2]]*B,dtype=F)*D2R).clone().requires_grad_(True)
    opt=torch.optim.Adam([{'params':[rv],'lr':.012},{'params':[dp],'lr':.0012},{'params':[ang],'lr':.03},{'params':[sp],'lr':.01},{'params':[cmc],'lr':.03}])
    lo=torch.tensor([-25,-15,-20]+[-10,0,0]*4,dtype=F)*D2R; hi=torch.tensor([45,60,75]+[92,108,72]*4,dtype=F)*D2R
    seg=torch.tensor(h.seg); pad=torch.tensor(h.pad); patch=torch.tensor(h.patch); solid=seg>-2
    groups=[]
    for k in range(15):
        m=(seg==k)&pad
        if m.sum()<3: continue
        if index_straight and k in (3,4,5): continue
        w={0:.25,1:.8,2:1.4}.get(k, (1.1,1.,1.4)[k%3]); groups.append((m.nonzero()[:,0],w))
    for k,w in ((0,palmw),(1,palmw*1.1),(2,palmw*1.1)): groups.append(((patch==k).nonzero()[:,0],w))
    idxv=(seg>=3)&(seg<=5); idxi=idxv.nonzero()[:,0]; solidi=solid.nonzero()[:,0]
    order=lambda a:a
    for it in range(iters):
        opt.zero_grad(); R=rod(rv)@Rs; a=torch.minimum(torch.maximum(ang,lo),hi)
        v=h.pose(p0+dp,R,a,sp,cmc); sd=sdf(v[:,solidi])*1000.; full=torch.full((B,h.N),99.); full=full.index_copy(1,solidi,sd)
        k=min(1.,it/(iters*.45)); pen=torch.relu(-sd-.6)**2
        L=(4+26*k)*pen.sum(1)/40.; Lc=0
        for g,w in groups:
            x=full[:,g]; tau=1.5; sm=-tau*torch.logsumexp(-x/tau,1)+tau*math.log(max(1,len(g)*.25)); e=torch.abs(sm); Lc=Lc+w*torch.where(e<6,e*e/12,e-3)
        L=L+Lc*2
        if index_straight:
            j=h.J; i0,i1,i2=[j[:,h.hb[q]] for q in (3,4,5)]; d=(i2-i0); d=d/d.norm(dim=1,keepdim=True); L=L+90*(1-d[:,2])+ (a[:,3:6]**2).sum(1)*25+(a[:,3]**2)*0
            x=full[:,idxi]; sm=-1.5*torch.logsumexp(-x/1.5,1)+1.5*math.log(len(idxi)*.12); e=sm.abs(); L=L+1.2*torch.where(e<6,e*e/12,e-3)
        # natural fingers: DIP follows PIP, neighbours alike, little splay, thumb near its rest
        fa=a[:,3:].reshape(B,4,3); s0=1 if index_straight else 0
        L=L+3*((fa[:,s0:,2]-.55*fa[:,s0:,1])**2).sum(1)+2.*((fa[:,s0+1:]-fa[:,s0:-1])**2).sum((1,2))+14*(sp**2).sum(1)+3*((ang-a)**2).sum(1)*10
        L=L+.6*((a[:,3+3*s0:]-fl0[3+3*s0:])**2).sum(1)+1.2*((a[:,:3]-fl0[:3])**2).sum(1)+.7*(cmc**2).sum(1)+40*(torch.relu(cmc.abs()-60*D2R)**2).sum(1)
        L=L+ori*(rv**2).sum(1)+wpos*(dp**2).sum(1)*1e4
        for k,tp,w in tips:   # rough places for finger ends: huber pull in mm, weak near the target
            c=[j for j in range(h.n) if h.par[j]==h.hb[k*3+2]]; q=(h.J[:,c[0] if c else h.hb[k*3+2]]-torch.tensor(tp,dtype=F))*1000; q=(q**2).sum(1).add(1e-6).sqrt(); L=L+w*torch.where(q<15,q*q/30,q-7.5)
        if web is not None:
            q=(v[:,torch.tensor(h.webi)].mean(1)-torch.tensor(web,dtype=F))*1000; q=(q**2).sum(1).add(1e-6).sqrt(); L=L+webw*torch.where(q<12,q*q/2,12*q-72)
        if thumbdir is not None:
            j=h.J; d=j[:,h.hb[2]]-j[:,h.hb[1]]; d=d/d.norm(dim=1,keepdim=True); L=L+12*(1-(d*torch.tensor(thumbdir,dtype=F)).sum(1))
        if avoid is not None:   # keep the thumb clear of the trigger
            tv=v[:,(seg<=2)&(seg>=0)]; q=(tv-torch.tensor(avoid[:3],dtype=F)).norm(dim=2); L=L+ (torch.relu(avoid[3]-q)*1000).pow(2).mean(1)
        L.sum().backward(); opt.step()
        if it==int(iters*.7): 
            for g in opt.param_groups: g['lr']*=.3
    b=int(L.argmin()); 
    with torch.no_grad():
        R=(rod(rv)@Rs); a=torch.minimum(torch.maximum(ang,lo),hi); P=p0+dp; v=h.pose(P,R,a,sp,cmc)[b]; sd=sdf(v)*1000; sd[~solid]=99
        r=dict(pos=P[b].numpy(),R=R[b].numpy(),fing=[h.lr[k][b].numpy() for k in range(15)],v=v.numpy(),sd=sd.numpy(),J=h.J[b].numpy(),ang=(a[b]/D2R).numpy(),sp=(sp[b]/D2R).numpy(),cmc=(cmc[b]/D2R).detach().numpy(),loss=float(L[b]))
        gaps={}
        for k in range(15):
            m=(seg==k)&pad; 
            if m.sum(): gaps[k]=float(np.percentile(sd[m].numpy(),12))
        for k in range(3): gaps['p%d'%k]=float(np.percentile(sd[patch==k].numpy(),12))
        r['gaps']=gaps; r['pen']=float(-sd.min()); r['npen']=int((sd<-1.5).sum())
    return r
def quat(m):
    t=np.trace(m)
    if t>0: s=math.sqrt(t+1)*2; q=[(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,.25*s]
    else:
        i=int(np.argmax(np.diag(m))); j,k=(i+1)%3,(i+2)%3; s=math.sqrt(1+m[i,i]-m[j,j]-m[k,k])*2; q=[0]*4; q[i]=.25*s; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s; q[3]=(m[k,j]-m[j,k])/s
    q=np.array(q); return (q/np.linalg.norm(q)).tolist()
def render(items,view,centre,half,size=520):
    """painter-free z-buffer render: items = [(verts, faces, rgb)] ; view = rotation matrix rows (right, up, toward viewer)"""
    img=np.full((size,size,3),245,np.uint8); zb=np.full((size,size),-1e9); V=np.array(view,float); L=np.array([.35,.6,.72]); L/=np.linalg.norm(L)
    for v,f,c in items:
        if len(f)==len(v) and (f[:,0]==f[:,1]).all():   # points only: a little cross of triangles at each vertex
            e=.0028*np.array([[1,0,0],[-.5,.87,0],[-.5,-.87,0],[0,1,0],[0,-.5,.87],[0,-.5,-.87],[0,0,1],[.87,0,-.5],[-.87,0,-.5]]); v=(v[:,None]+e[None]).reshape(-1,3); f=np.arange(len(v)).reshape(-1,3)
        q=(v-np.array(centre))@V.T; px=(q[:,0]/half+1)*size/2; py=(1-q[:,1]/half)*size/2; t=np.stack([px,py,q[:,2]],1)[f]; w=q[f]; nn=np.cross(w[:,1]-w[:,0],w[:,2]-w[:,0]); nn/=np.linalg.norm(nn,axis=1,keepdims=True)+1e-12
        sh=.35+.65*np.abs(nn@L)
        for k in range(len(t)):
            a,b,d=t[k]; x0,x1=int(max(0,min(a[0],b[0],d[0]))),int(min(size-1,max(a[0],b[0],d[0])+1)); y0,y1=int(max(0,min(a[1],b[1],d[1]))),int(min(size-1,max(a[1],b[1],d[1])+1))
            if x1<x0 or y1<y0: continue
            den=(b[1]-d[1])*(a[0]-d[0])+(d[0]-b[0])*(a[1]-d[1])
            if abs(den)<1e-9: continue
            X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); u=((b[1]-d[1])*(X-d[0])+(d[0]-b[0])*(Y-d[1]))/den; vv=((d[1]-a[1])*(X-d[0])+(a[0]-d[0])*(Y-d[1]))/den; ww=1-u-vv; m=(u>=-1e-3)&(vv>=-1e-3)&(ww>=-1e-3)
            if not m.any(): continue
            z=u*a[2]+vv*b[2]+ww*d[2]; m&=z>zb[y0:y1+1,x0:x1+1]; zb[y0:y1+1,x0:x1+1][m]=z[m]; img[y0:y1+1,x0:x1+1][m]=(np.array(c)*sh[k]).astype(np.uint8)
    return img
VIEWS={'right':[[0,0,-1.],[0,1,0],[1,0,0]],'left':[[0,0,1.],[0,1,0],[-1,0,0]],'front':[[-1.,0,0],[0,1,0],[0,0,1]],'rear':[[1.,0,0],[0,1,0],[0,0,-1]],'below':[[0,0,1.],[1,0,0],[0,-1,0]],'top':[[1.,0,0],[0,0,1],[0,1,0]]}
