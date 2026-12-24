"""A firing hand whose trigger finger lies flat ACROSS the front of the blade: the whole hand slides forward round the grip until the finger is long enough.
  python _work/grip/press6.py <name> <blade front z mm> <blade half width mm> <pad x mm> <pad y mm> [k=v ..]    out6 -> press6/ + close pictures; then fin-like bookkeeping is done here too"""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
OP=dict(it=420,pen=6.,axis=2.,con=1.5,stay=.004,da=.004,even=.02,coll=1.,wr=.4,dw=6.,mid=1.2,dirx=.94,fw0=4.,fw1=16.,tx=0.,ty=0.,tz=0.,tk=0.,fmax=99.,fk=.0,web=2.5,seed=0,src=0,nat=.004,bend=.03,pmin=35.,pmax=60.,dmin=15.,dmax=35.,far=.02,ypr=.4,zo=0.,mlo=-6.,fc=0.)
def close(n,T,x,h,c,f):
    r=[]
    for tv in ((-.62,-.12,.78),(-.15,-.93,.33),(.75,-.45,.48),(0,1.,.02)):
        tv=np.array(tv)/np.linalg.norm(tv); up=np.array([0,0,1.]) if abs(tv[1])>.9 else np.array([0,1.,0]); up=up-tv*(up@tv); up/=np.linalg.norm(up); r.append(render([gm(T),skinpic(h,x,(225,170,135))],[np.cross(up,-tv),up,tv],c,.048,450))
    Image.fromarray(np.concatenate(r,1)).save(f)
def press(n,zf,hw,px,py,**o):
    o={**OP,**o}; src='_work/grip/out6'; d=pickle.load(open(f'{src}/{n}.pkl','rb')); assert n not in('Remy_sar21_R','Remy_sar21_L'); b,w=n.split('_')[:2]; h=hand(b,'R'); t=lambda a:torch.tensor(np.asarray(a,float),dtype=F); torch.manual_seed(int(o['seed'])); T=metal(w)
    a0,sp0,c0,_=angles(h,d[1]['fing']); a0,sp0,c0=t(a0)*D2R,t(sp0)*D2R,t(c0)*D2R; R0,p0=t(d[1]['R']),t(d[1]['pos'])
    with torch.no_grad(): V0=h.pose(p0[None],R0[None],a0[None],sp0[None],c0[None]); J0=h.J.clone()
    V=V0[0].numpy()[h.seg>-2]; sdf=TrueSDF(T,V.min(0)-.035,V.max(0)+.04); seg,pad,patch=torch.tensor(h.seg),torch.tensor(h.pad),torch.tensor(h.patch); C=capsules(h); rad=radii(h,V0[0].numpy(),J0[0].numpy(),C); rt=t(rad)
    e=torch.tensor(edges(h)); part=torch.tensor(skin(h,V0[0].numpy())[1]); solid=(part>-2).nonzero()[:,0]; fc=torch.tensor(h.faces[(h.seg[h.faces]>-2).all(1)]) if not h.dots else None
    def pts(v): P=torch.cat([v,(v[:,e[:,0]]+v[:,e[:,1]])/2],1)[:,solid] if len(e) else v[:,solid]; return torch.cat([P,v[:,fc].mean(2)],1) if fc is not None else P
    fi=torch.tensor(np.nonzero(h.seg>=0)[0]); own=t(np.array([[99. if h.seg[i]//3==c[0] else 0. for c in C] for i in fi.tolist()])); base=torch.tensor(np.array([[h.seg[i]%3==0 and c[3]%3==0 for c in C] for i in fi.tolist()])); need=torch.minimum(fingerdist(V0[:,fi],J0,C,own),rt); need=torch.where(base,need,torch.maximum(need,rt*.93))
    sd0=sdf(V0)[0]*1000; G=[]
    for m in [((seg==k)&pad) for k in list(range(3))+list(range(6,15))]+[((seg==-1) if f==5 else (seg//3==f)&(seg>=0)) for f in (0,2,3,4,5)]:
        m=m.nonzero()[:,0]
        if len(m)>2 and float(sd0[m].min())<3.: G.append(m)
    webi=torch.tensor(h.webi); im=((seg>=3)&(seg<=5)).nonzero()[:,0]; dpad=((seg==5)&pad).nonzero()[:,0]; arm=arm_of(n,'R'); w0=wrist6(h,p0[None],R0[None],arm)[0]; tj=C[2][2]; tg=t([o['tx'],o['ty'],o['tz']])
    S=[(f,y,s) for f in np.linspace(o['fw0'],o['fw1'],4) for y in (-6.,6.) for s in (0.,4.)]; B=len(S); piv=V0[0,webi].mean(0); Z=torch.stack([rod(t([[0,y*D2R,0]]))[0] for _,y,_ in S]); Rs=Z@R0; Ps=piv+(Z@(p0-piv))+t([[s*.001,0,f*.001] for f,_,s in S])
    dp=torch.zeros(B,3,requires_grad=True); rv=torch.zeros(B,3,requires_grad=True); da=torch.zeros(B,15,requires_grad=True); ds=torch.zeros(B,4,requires_grad=True); dc=torch.zeros(B,2,requires_grad=True)
    lo=torch.minimum(t([-25,-15,-20]+[-18,5,5]+[-10,0,0]*3)*D2R,a0-1e-3); hi=torch.maximum(t([50,60,75]+[60,75,45]+[92,108,72]*3)*D2R,a0+1e-3); lo[3:6]=t([-18,5,5])*D2R; hi[3:6]=t([60,75,45])*D2R; sl=torch.maximum(torch.tensor(18*D2R),sp0.abs()); sl[0]=26*D2R
    opt=torch.optim.Adam([dict(params=[dp],lr=.0004),dict(params=[rv],lr=.004),dict(params=[da],lr=.01),dict(params=[ds],lr=.006),dict(params=[dc],lr=.012)])
    def state(): return Ps+dp,rod(rv)@Rs,torch.minimum(torch.maximum(a0+da,lo),hi),torch.minimum(torch.maximum(sp0+ds,-sl),sl),c0+dc
    rr=float(rad[5]); tgt=t([px*.001,py*.001,(zf+rr+.4+o['zo'])*.001])
    def finger(v,J,a):
        D,E=J[:,C[5][1]],J[:,C[5][2]]; dd=(E-D)/(E-D).norm(dim=1,keepdim=True); M=D+dd*(torch.clamp((D[:,0]-tgt[0])/torch.clamp(-dd[:,0],min=.3),.008,.022))[:,None]   # where the end joint crosses the blade
        miss=(M-tgt)*1000; con_=sdf(v[:,dpad]).min(1)[0]*1000; b=a[:,3:6]/D2R; cb=torch.relu(o['pmin']-b[:,1])**2+torch.relu(b[:,1]-o['pmax'])**2+torch.relu(o['dmin']-b[:,2])**2+torch.relu(b[:,2]-o['dmax'])**2+torch.relu(o['mlo']-b[:,0])**2
        return o['mid']*(miss[:,0]**2*.5+miss[:,1]**2*o['ypr']*.5+miss[:,2]**2)+90*torch.relu(o['dirx']+dd[:,0])*10+60*dd[:,1]**2+o['bend']*cb+1.*torch.relu(con_.abs()-.5)**2,miss,dd,con_
    def search():
        with torch.no_grad():
            P,R,a,s,c=state(); K=900; out_=[]
            for j in range(B):
                bst=(1e9,None)
                for _ in range(4):
                    y=torch.rand(K,4)*t([50,50,30,40])*D2R+t([-15,22,8,-26])*D2R; aa=a[j:j+1].repeat(K,1); aa[:,3:6]=y[:,:3]; ss=s[j:j+1].repeat(K,1); ss[:,0]=y[:,3]; vv=h.pose(P[j:j+1].repeat(K,1),R[j:j+1].repeat(K,1,1),aa,ss,c[j:j+1].repeat(K,1)); q=h.J; l=finger(vv,q,aa)[0]+8*torch.relu(rt[3:6][None,:,None]*.95-sdf(axis_pts(q,C)[:,3:6])*1000).amax((1,2))**2*(1 if h.dots else .3)+8*torch.relu(-sdf(vv[:,im])*1000).amax(1)**2; i=int(l.argmin())
                    if float(l[i])<bst[0]: bst=(float(l[i]),y[i].clone())
                da[j,:]=a[j]-a0; da[j,3:6]=bst[1][:3]-a0[3:6]; ds[j,0]=bst[1][3]-sp0[0]; out_.append(bst[0])
            return out_
    IT=int(o['it'])
    for it in range(IT):
        if it in (0,int(IT*.3)): q=search(); print('   finger search from',len(S),'hands: best',round(min(q),1),'worst',round(max(q),1))
        opt.zero_grad(); P,R,a,s,c=state(); k=min(1.,it/(IT*.5)); v=h.pose(P,R,a,s,c); J=h.J; x=pts(v); sd=sdf(x)*1000; late=it>.8*IT
        L=o['pen']*(.15+.85*k+3*late)*(torch.relu(-sd-.2)**2).sum(1); f,miss,dd,con_=finger(v,J,a); L=L+f*(1+late)
        if h.dots: L=L+o['axis']*3*(.15+.85*k)*(torch.relu(rt[None,:,None]*.95-sdf(axis_pts(J,C))*1000)**2).sum((1,2))
        sv=sdf(v)*1000
        for m in G: L=L+o['con']*torch.relu(-.4*torch.logsumexp(-sv[:,m]/.4,1)-.4)**2
        L=L+3*torch.relu(sv[:,webi].min(1)[0]-o['web'])**2+o['stay']*(((v-V0)*1000)**2).sum(2)[:,(seg>5)|(seg==-1)].mean(1)
        L=L+o['coll']*(torch.relu(need-fingerdist(v[:,fi],J,C,own)-.2)**2).sum((1,2)); D=da/D2R; Fg=D[:,6:].reshape(B,3,3); L=L+o['da']*((D[:,:3]**2).sum(1)+(D[:,6:]**2).sum(1)+((dc/D2R)**2).sum(1)*.5)+o['even']*((Fg[:,1:]-Fg[:,:-1])**2).sum((1,2))/3+.02*((ds[:,1:]/D2R)**2).sum(1)
        fa=a[:,6:].reshape(B,3,3)/D2R; L=L+o['nat']*((fa[:,:,2]-.5*fa[:,:,1])**2).sum(1)+.01*(torch.relu(20-fa[:,:,2])**2).sum(1)
        if o['tk']: L=L+o['tk']*(((J[:,tj]-tg)*1000)**2).sum(1)
        wa,dv,_,_=wrist6(h,P,R,arm); L=L+o['wr']*torch.relu(wa-w0-o['dw'])**2+.1*torch.relu(dv.abs()-34)**2
        L.sum().backward(); opt.step()
        if it==int(IT*.7):
            for g in opt.param_groups: g['lr']*=.3
    with torch.no_grad():
        P,R,a,s,c=state(); i=int(L.argmin()); order_=L.argsort()[:4]; print('   losses',[(round(float(L[j])),tuple(np.round(S[j],0))) for j in order_])
        r=dict(d[1]); g=lambda x:x[i].numpy().astype(np.float32).copy(); r.update(pos=g(P),R=g(R),ang=g(a/D2R),sp=g(s/D2R),cmc=g(c/D2R)); v=h.pose(P[i:i+1],R[i:i+1],a[i:i+1],s[i:i+1],c[i:i+1]); r.update(fing=[h.lr[k_][0].numpy().copy() for k_ in range(15)],v=v[0].numpy().copy(),J=h.J[0].numpy().copy()); J=r['J']; k0=J0[0,C[3][1]].numpy()*1000
        E=J[C[5][2]]*1000; tipx=r['v'][h.seg==5][:,0].min()*1000; print(n,'knuckle moved',(J[C[3][1]]*1000-k0).round(1),'bends',r['ang'][3:6].round(),'end joint dir',dd[i].numpy().round(2),'crosses at',(miss[i].numpy()+tgt.numpy()*1000).round(1),'pad gap %.1f'%con_[i],'skin tip x %.1f (blade edge %.1f)'%(tipx,-hw),'wrist %.0f -> %.0f'%(w0[0],wa[i]),'web gap %.1f'%sv[i,webi].min())
    q=r['v'][(h.seg==5)|(h.seg==4)]*1000; ed=edges(h); ed=ed[(np.isin(h.seg[ed[:,0]],(4,5)))&(np.isin(h.seg[ed[:,1]],(4,5)))] if len(ed) else ed; V_=r['v']*1000; q=np.concatenate([q]+[V_[ed[:,0]]*(1-u_)+V_[ed[:,1]]*u_ for u_ in (.25,.5,.75)]) if len(ed) else q
    print('   distance of the finger from the front face, from the right edge to the left:',[(round(x_),round(float((q[(abs(q[:,0]-x_)<2.5)&(abs(q[:,1]-py)<9)][:,2]).min()-zf),1) if ((abs(q[:,0]-x_)<2.5)&(abs(q[:,1]-py)<9)).any() else None) for x_ in np.linspace(hw,-hw,5)])
    os.makedirs('_work/grip/press6',exist_ok=True); pickle.dump((r,r),open(f'_work/grip/press6/{n}.pkl','wb')); close(n,T,r,h,np.array([.004,py*.001,zf*.001]),f'_work/grip/press6/{n}.png'); return r
if __name__=='__main__':
    torch.set_num_threads(4); a=sys.argv; press(a[1],*map(float,a[2:6]),**{k.split('=')[0]:float(k.split('=')[1]) for k in a[6:]})
