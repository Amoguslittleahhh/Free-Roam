"""Second round of fits (2026-12-23): like fit.py, plus the arm behind the hand (the wrist may not be folded), the firing finger on the trigger, and every place the hands go in a reload."""
import sys; sys.path.insert(0,'_work/grip')
from fit import *; from guns import R as RC, L as LC, MAG, u, sheet
import pickle
SH={}
for l in open('_work/grip/shoulders.txt'):
    a=l.split(None,2)
    if len(a)==3 and a[1]=='aim':
        p=a[2].split(';'); SH[a[0]]=([float(x) for x in p[0].split(',')],[float(x) for x in p[1].split(',')])
UA,FA=.256,.231
def euler(x,y,z):   # Unity Quaternion.Euler(x,y,z) as a matrix
    x,y,z=[a*D2R for a in (x,y,z)]; cx,sx,cy,sy,cz,sz=math.cos(x),math.sin(x),math.cos(y),math.sin(y),math.cos(z),math.sin(z)
    return np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])@np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])
WAY={'ak47':(14,18,-22,.33,.17),'m16a4':(14,18,-16,.33,.17),'mp5':(18,18,-16,.33,.17),'sar21':(20,24,-20,.33,.17),'p90':(6,30,-30,.33,.17),'awm':(8,16,-20,.30,.17),'glock17':(24,14,-14,.34,.02),'r870':(10,22,-42,.38,.15)}
MID={'ak47':(0,-.058,.0145),'m16a4':(0,-.09,-.02),'mp5':(0,-.06,.10),'sar21':(0,-.075,-.186),'p90':(0,.045,.045),'awm':(-.013,-.01,-.155),'glock17':(0,-.035,-.065),'r870':(0,-.02,-.08)}
def reload_arm(g,side):   # shoulder and 'down' in gun space while the gun is held for the magazine change
    up,left,roll,fwd,down=WAY[g]; M=euler(-up,-left,-roll); s=1.0; mid=np.array([0.034,0,0]); gunp=mid+np.array([0,-down,fwd]); S=np.array([-.17 if side=='L' else .17,0,0]); q=M.T@(S-gunp)+np.array(MID[g]); return q,M.T@np.array([(-.5 if side=='L' else .5),-1.,-.1])
def together(h,index_straight,free):   # fingers lie side by side, as skin and tendons hold them: neighbours parallel, no wider apart than a finger
    j=h.J; L=0.; fs=[k for k in (1,2,3,4) if not(index_straight and k==1)]
    for a,b in zip(fs[:-1],fs[1:]):
        if (a in free)!=(b in free): continue
        for q in (0,1):
            u1=j[:,h.hb[a*3+q+1]]-j[:,h.hb[a*3+q]]; u2=j[:,h.hb[b*3+q+1]]-j[:,h.hb[b*3+q]]; L=L+90*(1-(u1*u2).sum(1)/(u1.norm(dim=1)*u2.norm(dim=1)))
        for q in (1,2): d=(j[:,h.hb[a*3+q]]-j[:,h.hb[b*3+q]]).norm(dim=1)*1000; L=L+.05*torch.relu(d-21.)**2+.05*torch.relu(15.-d)**2
    return L
def aim_arm(g,side): return np.array(SH[g][0 if side=='L' else 1]),np.array([-.5 if side=='L' else 1. if g=='r870' else .5,-.45 if g=='r870' and side=='R' else -1.,-.1])   # a shotgun's straight stock is held with the elbow out
def wrist(h,P,R,arm):
    S=torch.tensor(arm[0],dtype=F); dn=torch.tensor(arm[1],dtype=F); to=P-S; d=torch.clamp(to.norm(dim=1,keepdim=True),.05,UA+FA-.004); dr=to/to.norm(dim=1,keepdim=True); c=(UA*UA+d*d-FA*FA)/(2*UA*d); c=torch.clamp(c,-.999,.999); sn=(1-c*c).sqrt()
    b=dn-dr*(dr*dn).sum(1,keepdim=True); b=b/b.norm(dim=1,keepdim=True); E=S+(dr*c+b*sn)*UA; fo=P-E; fo=fo/fo.norm(dim=1,keepdim=True); hd=(R@torch.tensor(h.f,dtype=F)); return torch.acos(torch.clamp((fo*hd).sum(1),-.999,.999))/D2R,(P-S).norm(dim=1)
# fit() again with more terms: patch the text of the first one so the two stay the same method
src=open('_work/grip/fit.py').read(); a=src.index('def fit(h,sdf'); b=src.index('def quat(m)'); body=src[a:b]
body=body.replace("def fit(h,sdf,at,f,n,flex,thumb,","def fit2(h,sdf,at,f,n,flex,thumb,arm=None,wmax=25.,ww=.05,idz=90.,zmax=None,free=(),").replace('L=L+90*(1-d[:,2])','L=L+idz*(1-d[:,2])')
body=body.replace("        if avoid is not None:","        if arm is not None:\n            wa,reach=wrist(h,p0+dp,R,arm); L=L+ww*torch.relu(wa-wmax)**2+4e4*torch.relu(reach-(UA+FA)*.985)**2\n        if zmax is not None: L=L+(torch.relu(v[:,:,2]-zmax)*1000).pow(2).mean(1)*3.\n        if avoid is not None:")
body=body.replace("        w={0:.25,1:.8,2:1.4}.get(k,","        if k//3 in free: continue\n        w={0:.25,1:.8,2:1.4}.get(k,")
body=body.replace("        r['gaps']=gaps;","        r['wrist']=float(wrist(h,P,R,arm)[0][b]) if arm is not None else -1\n        r['gaps']=gaps;")
body=body.replace('2.*((fa[:,s0+1:]-fa[:,s0:-1])**2)','NB*((fa[:,s0+1:]-fa[:,s0:-1])**2)'); NB=8.; body=body.replace('        for k,tp,w in tips:','        L=L+together(h,index_straight,free)\n        for k,tp,w in tips:',1); body=body.replace('cmcs if cmcs else','(cmcs*B)[:B] if cmcs else'); body=body.replace('14*(sp**2)','4*(sp**2)'); body=body.replace('L=(4+26*k)*pen','L=(4+26*k+280*max(0.,it/iters-.62)+1600*(it>.84*iters))*pen')
exec(body)
def box(c,s,rake=0):
    s=np.array(s)/2; P=np.array([[x,y,z] for x in(-1,1) for y in(-1,1) for z in(-1,1)])*s; M=euler(rake,0,0); P=P@M.T+np.array(c); Q=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]; return np.array([[P[q[0]],P[q[1]],P[q[2]]] for q in Q]+[[P[q[0]],P[q[2]],P[q[3]]] for q in Q])
def cyl(r,l,n=16):
    A=[(math.cos(2*math.pi*i/n)*r,math.sin(2*math.pi*i/n)*r) for i in range(n)]; T=[]
    for i in range(n):
        p,q=A[i],A[(i+1)%n]; a,b,c,d=[np.array([*v,z]) for v,z in((p,-l/2),(q,-l/2),(q,l/2),(p,l/2))]; T+=[[a,b,c],[a,c,d],[a,b,np.array([0,0,-l/2])],[c,d,np.array([0,0,l/2])]]
    return np.array(T)
GM={'glock17':((0,-.022,-.060),(.020,.105,.030),17),'awm':((-.014,-.010,-.155),(.018,.080,.082),0)}
def mags(g):
    if g in GM: return box(*GM[g])
    G=json.load(open(f'Assets/Resources/Guns/{g}.json')); T=np.concatenate([np.array(p['v'],float).reshape(-1,3,3)+np.array(p.get('pv') or [0,0,0]) for p in G['parts'] if p.get('n')=='mag'])
    if g=='ak47':   # the model's magazine label covers only its lower half
        X=np.concatenate([np.array(p['v'],float).reshape(-1,3,3)+np.array(p.get('pv') or [0,0,0]) for p in G['parts'] if p.get('n')!='mag' and p['c'][0]<.03]); c=X.mean(1); T=np.concatenate([T,X[(c[:,1]<.046)&(c[:,2]>-.056)&(c[:,2]<.06)]])
    if g=='m16a4': c=T.mean(1); T=T[(c[:,1]<=-.004)&(c[:,2]>=-.095)]
    return T
ST=[(0,0,0),(10,.004,0),(-10,-.004,0)]
def right(h,g,it):
    T=gun_tris(g); c=RC[g]; y,z=c['web']; xc=c.get('xc',0.); s=SDF(T,(xc-.085,y-.15,z-.12),(xc+.085,y+.08,z+.19)); p=c['pitch']*D2R; psi=10*D2R; fz=np.array([0,-math.sin(p),math.cos(p)]); f=math.cos(psi)*fz+math.sin(psi)*np.array([-1.,0,0]); n=-math.cos(psi)*np.array([1.,0,0])-math.sin(psi)*fz; l=np.cross(f,n)
    return fit2(h,s,np.array([xc+c['half'],y,z])+l*.038+f*.012,f,n,[3,3,2]+[68,72,38]*3,(25,0,10,15,20),arm=aim_arm(g,'R'),wmax=35.,ww=.035,idz=700.,index_straight=True,iters=it,starts=ST,web=[xc+.004,y+.004,z-.006],avoid=(*c['trig'],.014),tips=[(1,c['idx'],.9),(0,(xc-c['half']-.009,y-.020,z+.052),1.0)]+([(2,c['mid'],.8)] if 'mid' in c else []),cmcs=[(0,0),(40,0),(-40,0)]),s,T
def trigger(h,g,r,s,it=420):
    """the firing finger alone bends onto the trigger (the rest of the hand stays): it slides down off the receiver, in through the guard from the right, and lies with its pad on the blade"""
    c=RC[g]; tg=TG.get(g,c['trig']); t=torch.tensor(np.array(tg,float)+np.array([.004,0,.0085]),dtype=F); R=torch.tensor(r['R'],dtype=F)[None]; P=torch.tensor(r['pos'],dtype=F)[None]; a0=torch.tensor(r['ang'],dtype=F)*D2R; sp0=torch.tensor(r['sp'],dtype=F)*D2R; cm=torch.tensor(r['cmc'],dtype=F)[None]*D2R
    x=torch.tensor([[a,b,c_,d] for a,b,c_ in((25.,45.,20.),(5.,40.,20.),(-6.,55.,25.),(40.,25.,12.)) for d in(-20.,0.,20.)])*D2R; B=len(x); x.requires_grad_(True); opt=torch.optim.Adam([x],lr=.02); seg=torch.tensor(h.seg); m=((seg>=3)&(seg<=5)).nonzero()[:,0]; tip=((seg==(4 if g=='p90' else 5))&torch.tensor(h.pad)).nonzero()[:,0]
    lo=torch.tensor([-15.,0,0,-28.])*D2R; hi=torch.tensor([80.,95.,65.,28.])*D2R
    def pose(y): n=len(y); a=a0.repeat(n,1).clone(); a=torch.cat([a[:,:3],y[:,:3],a[:,6:]],1); q=torch.cat([y[:,3:4],sp0[1:].repeat(n,1)],1); return h.pose(P.repeat(n,1),R.repeat(n,1,1),a,q,cm.repeat(n,1))
    for i in range(it):
        opt.zero_grad(); y=torch.minimum(torch.maximum(x,lo),hi); v=pose(y); sd=s(v[:,m])*1000; d=(v[:,tip].mean(1)-t)*1000; L=(d**2).sum(1).add(1e-6).sqrt()+(.0+1.2*max(0.,i/it-.25))*(torch.relu(-sd-.8)**2).sum(1)/4+9.*(y[:,2]-.5*y[:,1])**2+1.0*y[:,3]**2; L.sum().backward(); opt.step()
        if i==int(it*.75): opt.param_groups[0]['lr']=.006
    with torch.no_grad():
        y=torch.minimum(torch.maximum(x,lo),hi); v=pose(y); sd=s(v[:,m])*1000; d=(v[:,tip].mean(1)-t).norm(dim=1)*1000; b=int((d+4*torch.relu(-sd.min(1)[0]-1.5)).argmin()); v=pose(y[b:b+1]); o=dict(r); o['fing']=[h.lr[k][0].numpy() for k in range(15)]; o['v']=v[0].numpy(); o['pen']=float(-sd[b].min()); o['npen']=int((sd[b]<-1.5).sum()); o['miss']=float(d[b]); o['wrist']=-1; o['ta']=(y[b]/D2R).numpy().round().tolist()
    return o
TG={}
# support hand: the forend lies across the palm from the heel to the root of the forefinger, thumb along the near side, fingers up the far side, wrist nearly straight behind it
ZM={'mp5':.284,'sar21':.235,'m16a4':.205,'ak47':.205,'r870':.188,'awm':.20}
LC['mp5'].update(z=.180); LC['r870'].update(z=.088); LC['sar21'].update(z=.140)
LF={'mp5':dict(f=(.62,.20,.76),n=(-.10,.97,-.18)),'sar21':dict(f=(.60,.22,.77),n=(-.14,.96,-.20)),'m16a4':dict(f=(.60,.22,.77),n=(-.12,.96,-.20)),'ak47':dict(f=(.62,.20,.76),n=(-.10,.97,-.18)),'r870':dict(f=(.62,.20,.76),n=(-.10,.97,-.18)),'awm':dict(f=(.60,.22,.77),n=(-.10,.96,-.20))}
def left(h,g,T,rh,it):
    c=LC[g]; xc=c.get('xc',0.); arm=aim_arm(g,'L')
    if c['kind']=='under':
        y,z=c['y'],c['z']; s=SDF(T,(xc-.10,y-.06,z-.13),(xc+.10,y+.12,z+.14)); thin=c.get('thin'); q=LF[g]
        return fit2(h,s,(xc-.006,y,z),u(*q['f']),u(*q['n']),([58,58,32,62,60,34,66,62,34,68,60,34] if thin else [44,40,22,48,43,24,52,45,25,54,46,25]),(25,0,5,8,8),arm=arm,wmax=30.,ww=.05,iters=it,starts=ST,palmw=2.2 if thin else 1.3,cmcs=[(0,0),(40,0),(-40,0)],tips=[(0,(xc-c['half']-.008,y+.024,z+.085),.8)],ori=14.,zmax=ZM[g]),s
    if c['kind']=='post':
        y,z=c['web']; s=SDF(T,(xc-.085,y-.14,z-.17),(xc+.085,y+.08,z+.10)); d=u(0,*c['down']); n=u(1,0,-.25)
        return fit2(h,s,np.array([-c['half'],y,z])+d*.045+u(0,-d[2],d[1])*-.03,u(*c['fv']),n,[60,60,30]*4,(25,0,10,15,20),arm=arm,wmax=30.,ww=.05,iters=it,starts=ST,cmcs=[(0,0),(40,0),(-40,0)],tips=[(0,(c['half']*.2,y-.01,z-.05),.3)],ori=14.,zmax=.208),s
    HT=rh['v'][Hand(h.body,'R').faces]; s=SDF(np.concatenate([T,HT]),(-.10,-.15,-.20),(.10,.09,.14)); arm=(np.array([-.20,-.17,-.585]),arm[1])
    return fit2(h,s,(-.020,-.024,-.050),u(.42,-.30,.86),u(.90,.10,-.38),[52,62,32]*4,(12,0,2,4,4),arm=arm,wmax=22.,ww=.09,iters=it,starts=ST,cmcs=[(0,0),(40,0),(-40,0)],tips=[(0,(-.024,.020,.030),1.),(1,(.026,-.022,-.030),.9)],ori=8.),s
# everything the hands take hold of in a reload. 'on': the object, at / f / n: palm, wrist->knuckles, palm normal, tips: (finger 0 thumb.., place, weight)
def station(h,key,it):
    g=key.split('.')[0]; w=key.split('.')[1]; side='R' if key in('ak47.rack','awm.bolt') else 'L'; arm=reload_arm(g,side) if key!='awm.bolt' else aim_arm(g,'R'); kw=dict(arm=arm,wmax=32.,ww=.05,iters=it,starts=ST,cmcs=[(0,0),(40,0),(-40,0)]); G=gun_tris(g)
    if key=='ak47.rack': G=np.concatenate([G,box((.025,.086,.020),(.024,.009,.011)),box((.036,.090,.022),(.006,.020,.013))])   # the charging handle the model lacks (GunKit adds the same one)
    if w=='mag':
        T=mags(g)
        if g=='glock17':   # base plate in the palm, forefinger up the front edge
            c=np.array(GM[g][0]); M=euler(17,0,0); top=c+M@np.array([0,.045,.017]); s=SDF(T,c-.12,c+.12); d=M@np.array([0,1.,0]); return fit2(h,s,c-d*.052+np.array([-.012,-.004,0]),u(*(d*.80+np.array([.25,0,.45]))),u(*(np.array([.75,0,-.2])+d*.45)),[12,14,8]+[58,66,34]*3,(20,0,5,10,12),palmw=1.4,tips=[(1,top+np.array([0,0,.008]),1.2),(0,c+M@np.array([-.016,.012,-.004]),.9)],ori=8.,**kw),T,side
        if g=='awm': c=np.array(GM[g][0]); s=SDF(T,c-.12,c+.12); return fit2(h,s,c+np.array([-.010,-.050,.0]),u(.50,.35,.80),u(.45,.88,-.1),[40,48,26]*4,(20,0,5,10,12),palmw=1.4,tips=[(0,c+np.array([-.020,-.005,.030]),.8),(2,c+np.array([.020,-.005,.030]),.8)],ori=8.,**kw),T,side
        if g=='p90': s=SDF(T,(-.10,-.04,-.24),(.10,.18,.13)); return fit2(h,s,(-.004,.071,-.055),u(.45,-.12,.88),u(.10,-.98,-.12),[30,36,22]*4,(25,0,8,10,12),palmw=1.4,tips=[(0,(-.032,.045,.010),.9),(1,(.032,.045,.030),.8),(3,(.032,.042,-.020),.6)],ori=8.,**kw),T,side
        c=MAG[g]; y,z=c['web']; s=SDF(T,(-.085,y-.16,z-.10),(.085,y+.08,z+.17)); d=u(0,*c['down']); fz=u(0,-d[2],d[1]); fz=fz if fz[2]>0 else -fz
        return fit2(h,s,np.array([-c['half'],y,z])+d*.050+fz*.015,u(*(fz*.90+np.array([.30,.0,0])-d*.15)),u(1,0,-.2),[45,60,32]*4,(20,0,5,10,12),tips=[(0,(-c['half']-.008,y+.024,z+.045),.6)],palmw=1.6,ori=12.,**kw),T,side
    if w=='shell':   # a cartridge between thumb and two fingers, nose forward
        T=cyl(.0102,.065); s=SDF(T,(-.13,-.13,-.13),(.13,.13,.13)); return fit2(h,s,(-.022,-.050,-.030),u(.35,.45,.82),u(.35,.80,-.35),[38,44,26,42,48,28,58,62,34,64,64,34],(30,10,8,12,14),tips=[(0,(-.012,.0,.004),2.5),(1,(.012,.003,.012),2.5),(2,(.012,-.004,-.010),2.0)],palmw=.0,ori=5.,free=(3,4),**kw),T,side
    if key=='glock17.rack': s=SDF(G,(-.12,-.02,-.22),(.12,.16,.10)); return fit2(h,s,(-.004,.069,-.062),u(.90,-.08,.40),u(.06,-.99,.0),[48,46,24]*4,(25,0,8,10,12),palmw=1.4,tips=[(0,(-.018,.052,-.085),1.2),(1,(.017,.050,-.045),1.2),(2,(.017,.050,-.062),1.2),(3,(.017,.050,-.080),1.)],ori=8.,**kw),G,side
    if key=='sar21.rack':   # the cocking lever lies on top of the receiver, under the sight: the hand comes in from the left through that gap, the forefinger hooks in front of the lever and draws it back
        s=SDF(G,(-.20,.0,-.08),(.10,.18,.20)); return fit2(h,s,(-.088,.056,.080),u(.90,.20,.38),u(.30,-.08,-.95),[14,30,16,66,92,52,72,94,54,74,92,54],(10,0,14,18,20),palmw=.0,tips=[(1,(.004,.0985,.064),6.),(0,(-.050,.050,.105),.8)],ori=14.,free=(2,3,4),**kw),G,side
    if key=='p90.rack': s=SDF(G,(-.14,-.08,.02),(.08,.12,.28)); return fit2(h,s,(-.066,.010,.095),u(.42,.05,.90),u(.88,.0,-.47),[34,56,30,36,58,32,56,66,36,60,66,36],(20,0,8,10,12),palmw=.4,zmax=.195,tips=[(1,(-.016,.019,.176),3.),(2,(-.016,.003,.174),2.)],ori=6.,free=(3,4),**kw),G,side
    if key in('m16a4.catch','mp5.catch'):   # the bolt catch on the left of the receiver: pressed with the thumb, the fingers round the magazine well
        p={'m16a4.catch':(-.018,.026,-.070),'mp5.catch':(-.018,.018,.030)}[key]; z=p[2]; s=SDF(G,(-.13,-.12,z-.10),(.11,.14,z+.18)); return fit2(h,s,(-.028,-.055,z+.055),u(.22,.35,.90),u(.95,.0,-.20),[40,52,28]*4,(10,0,0,0,0),palmw=.8,tips=[(0,p,3.)],ori=5.,**{**kw,'ww':.14}),G,side
    if key=='ak47.rack':   # firing hand, palm toward the shooter, forefinger and middle finger hooked in front of the charging handle
        s=SDF(G,(-.04,-.02,-.16),(.20,.20,.14)); return fit2(h,s,(.066,.078,-.040),u(-.22,.12,.97),u(-.86,.05,-.45),[30,62,34,34,66,36,58,78,42,64,80,42],(15,0,10,14,16),palmw=.0,tips=[(1,(.036,.090,.036),3.),(2,(.036,.076,.034),2.)],ori=8.,free=(3,4),zmax=.055,**kw),G,side
    if key=='awm.bolt': s=SDF(G,(-.05,-.12,-.40),(.17,.14,-.10)); return fit2(h,s,(.060,-.015,-.285),u(-.45,.20,.87),u(-.75,.25,-.55),[35,52,28,42,56,30,55,62,34,60,62,34],(25,0,8,12,14),palmw=.3,tips=[(0,(.036,-.002,-.236),1.8),(1,(.044,.014,-.222),2.)],ori=6.,free=(3,4),**kw),G,side
KEYS=['ak47.mag','m16a4.mag','mp5.mag','sar21.mag','glock17.mag','awm.mag','p90.mag','r870.shell','glock17.rack','sar21.rack','p90.rack','m16a4.catch','mp5.catch','ak47.rack','awm.bolt']
if len(sys.argv)>5: ST[:]=[(0,0,0),(16,.008,0),(-16,-.008,0),(4,.014,.004),(-4,-.014,.004),(8,0,.012),(-22,.004,.006)]
if __name__=='__main__':
    body,what,it=sys.argv[1],sys.argv[2].split(','),int(sys.argv[3]); torch.set_num_threads(int(sys.argv[4]) if len(sys.argv)>4 else 2); os.makedirs('_work/grip/out2',exist_ok=True); H={s:Hand(body,s) for s in 'RL'}
    fmt=lambda r:'loss %.0f pen %.1f n%d wrist %.0f'%(r['loss'],r['pen'],r['npen'],r['wrist'])+' gaps '+str(sorted(((round(v,1),k) for k,v in r['gaps'].items()),key=lambda z:-z[0])[:4])
    for k in what:
        try:
            if '.' in k:
                r,T,side=station(H[side0:='R' if k in('ak47.rack','awm.bolt') else 'L'],k,it); print(body,k,side,fmt(r),flush=True); I=[(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100)),(r['v'],H[side].faces,(225,170,135) if side=='R' else (150,190,225))]; Image=__import__('PIL.Image',fromlist=['Image']); Image.fromarray(sheet(I,r['v'][H[side].seg>=0].mean(0),size=300)).save(f'_work/grip/out2/{body}_{k}.png'); pickle.dump(dict(side=side,r=r),open(f'_work/grip/out2/{body}_{k}.pkl','wb'))
            else:
                r,s,T=right(H['R'],k,it); t=trigger(H['R'],k,r,s); q,_=left(H['L'],k,T,r,it); print(body,k,'R',fmt(r),'| trigger miss %.1f pen %.1f'%(t['miss'],t['pen']),'| L',fmt(q),flush=True)
                Image=__import__('PIL.Image',fromlist=['Image']); G=(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100)); I=[G,(r['v'],H['R'].faces,(225,170,135)),(q['v'],H['L'].faces,(150,190,225))]; J=[G,(t['v'],H['R'].faces,(225,170,135))]
                Image.fromarray(np.concatenate([sheet(I,r['v'][H['R'].seg>=0].mean(0),size=300),sheet(J,r['v'][H['R'].seg>=0].mean(0),size=300),sheet(I,q['v'][H['L'].seg>=0].mean(0),size=300)],0)).save(f'_work/grip/out2/{body}_{k}.png'); pickle.dump(dict(R=r,T=t,L=q),open(f'_work/grip/out2/{body}_{k}.pkl','wb'))
        except Exception as e: import traceback; traceback.print_exc(); print(body,k,'ERR',repr(e),flush=True)
