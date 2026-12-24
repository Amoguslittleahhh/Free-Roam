"""Third generation (2026-12-23, after the strict review): the elbow swings as it does in the game (Human.Arm), the wrist may bend only as far as a real one sideways, and the hand may start rolled round the gun."""
import sys,os; sys.path.insert(0,'_work/grip')
import fit3; from fit3 import *
from PIL import Image
SW=torch.tensor([-15.,0,15,30,45,60,75])*D2R
def wrist6(h,P,R,arm):
    """bend of the wrist (deg), its sideways part (+ toward the little finger) and the reach, at the elbow swing the game would choose. arm = (shoulder, side sign, elbow cost)"""
    S=torch.tensor(arm[0],dtype=F); sd=arm[1]; to=P-S; raw=to.norm(dim=1); d=torch.clamp(raw,.05,UA+FA-.004)[:,None]; dr=to/raw[:,None]; c=torch.clamp((UA*UA+d*d-FA*FA)/(2*UA*d),-.999,.999); sn=(1-c*c).sqrt()
    dn=torch.tensor([.45*sd,-1.,-.15]); b=dn-dr*(dr*dn).sum(1,keepdim=True); b=b/b.norm(dim=1,keepdim=True); x=torch.cross(dr,b,dim=1)*sd; f=R@torch.tensor(h.f,dtype=F); l=R@torch.tensor(h.l,dtype=F); A=[];D=[];C=[];EE=[]
    for a in SW:
        bb=b*torch.cos(a)+x*torch.sin(a); E=S+(dr*c+bb*sn)*UA; EE.append(E); fo=P-E; fo=fo/fo.norm(dim=1,keepdim=True); w=torch.acos(torch.clamp((fo*f).sum(1),-.9999,.9999))/D2R; A.append(w); D.append(-torch.asin(torch.clamp((fo*l).sum(1),-.999,.999))/D2R); hi=torch.relu(E[:,1]-S[1]+.08); C.append(.018*w*w+arm[2]*(a/D2R)**2+1800*hi*hi)
    A,D,C=torch.stack(A),torch.stack(D),torch.stack(C); k=C.argmin(0,keepdim=True); wrist6.E=torch.stack(EE).gather(0,k[...,None].expand(-1,-1,3))[0]; return A.gather(0,k)[0],D.gather(0,k)[0],raw,k[0]
b6=fit3.body.replace('def fit2(','def fit6(').replace('arm=None,','arm=None,cap=None,curl=5.,rolls=None,thw=1.,dev=(12.,25.),fw=1.,init=None,trigd=None,kn=None,xm=None,gb=None,fore=0.,tx=None,floor=None,zlo=None,',1)
def rep(a,b,n=1):
    global b6
    assert b6.count(a)>=1,a; b6=b6.replace(a,b)
rep('        k=min(1.,it/(iters*.45)); pen=torch.relu(-sd-.6)**2','''        k=min(1.,it/(iters*.45)); pen=torch.relu(-sd-.6)**2
        if len(FQ): cq=v[:,FQ].mean(2); pen=torch.cat([pen,torch.relu(-sdf(cq)*1000-.6)**2],1)''')
rep('    order=lambda a:a','    FQ=torch.tensor(h.faces[(h.seg[h.faces]>-2).all(1)] if not h.dots else np.zeros((0,3),int))\n    order=lambda a:a')
rep('.6*((a[:,3+3*s0:]-fl0[3+3*s0:])**2)','(curl*(a[:,3+3*s0:]-fl0[3+3*s0:])**2)')
rep('L=L+Lc*2','L=L+Lc*2.6+500*(torch.relu(sp.abs()-SPL*D2R)**2).sum(1)')
rep("            wa,reach=wrist(h,p0+dp,R,arm); L=L+ww*torch.relu(wa-wmax)**2+4e4*torch.relu(reach-(UA+FA)*.985)**2\n","            wa,dv,reach,_=wrist6(h,p0+dp,R,arm); L=L+ww*torch.relu(wa-wmax)**2+.12*torch.relu(dv-dev[1])**2+.12*torch.relu(-dv-dev[0])**2+4e4*torch.relu(reach-(UA+FA)*.985)**2\n")
rep("r['wrist']=float(wrist(h,P,R,arm)[0][b]) if arm is not None else -1","r['wrist'],r['dev'],r['swing']=(lambda q:(float(q[0][b]),float(q[1][b]),float(SW[q[3][b]]/D2R)))(wrist6(h,P,R,arm)) if arm is not None else (-1,0,0)")
rep('        if zmax is not None:',"        if gb is not None: q=v[:,seg>=(gb[2] if len(gb)>2 else 6)]; L=L+(gb[3] if len(gb)>3 else GBW)*(torch.relu((q[...,1]-gb[1])*1000)*(q[...,2]>gb[0])).pow(2).sum(1)\n        if tx is not None: q=v[:,(seg<=2)&(seg>=0)]; L=L+.5*torch.relu((q[...,0]-tx)*1000).pow(2).sum(1)\n        if fore>0 and arm is not None:\n            W=p0+dp; to=wrist6.E-W; to=to/to.norm(dim=1,keepdim=True); q=torch.stack([W+to*t for t in(.025,.05,.075,.10,.13)],1); L=L+fore*torch.relu(28.-sdf(q)*1000).pow(2).sum(1)\n        if zlo is not None: q=v[:,seg>=3]; L=L+.3*(torch.relu((zlo-q[...,2])*1000)).pow(2).mean(1)*60\n        if floor is not None: q=v[:,seg>=floor[0]]; L=L+.5*(torch.relu((floor[1]-q[...,1])*1000)*(q[...,2]>floor[2])).pow(2).sum(1)\n        if cap is not None:\n            for q in (1,2,3,4): L=L+CW*torch.relu((v[:,tipv[q],1].max(1)[0]-cap)*1000)**2\n        if zmax is not None:")
rep('    order=lambda a:a','    tipv={q:(seg==q*3+2).nonzero()[:,0] for q in (1,2,3,4)}')
rep('w={0:.25,1:.8,2:1.4}.get(k,','w={0:.25*thw,1:.8*thw,2:1.4*thw}.get(k,')
rep("    rv=torch.zeros(B,3,requires_grad=True)","    if PRE: init=PRE; rolls=None\n    if rolls is not None:\n        piv=torch.tensor(rolls[0],dtype=F); Z=torch.stack([rod(torch.tensor([[0,0,q*D2R]],dtype=F))[0] for q in rolls[1] for _ in range(B)]); n0=len(rolls[1]); Rs=Z@Rs.repeat(n0,1,1); p0=piv+(Z@(p0.repeat(n0,1)-piv)[...,None])[...,0]; B*=n0\n    rv=torch.zeros(B,3,requires_grad=True)")
rep("cmc=(torch.tensor((cmcs*B)[:B] if cmcs else [thumb[:2]]*B","cmc=(torch.tensor((list(cmcs)*B)[:B] if cmcs else [thumb[:2]]*B")
rep("    opt=torch.optim.Adam([{'params':[rv]","""    if init is not None:   # go on from a finished hold (or several), turned and shifted a little
        with torch.no_grad():
            IT=lambda k,m:torch.tensor(np.stack([q[k] for q in init for _ in range(m)]),dtype=F); m=B; ax=IT('R',m)@torch.tensor(h.l,dtype=F); ag=torch.tensor([a for _ in init for a,_,_ in starts],dtype=F)[:,None]*D2R*.5; Rs=rod(ax*ag)@IT('R',m); nn=IT('R',m)@torch.tensor(h.pn,dtype=F); p0=IT('pos',m)-nn*.002; a0=IT('ang',m)*D2R; s0_=torch.clamp(IT('sp',m),-14,14)*D2R; c0=IT('cmc',m)*D2R; B=len(a0)
        rv=torch.zeros(B,3,requires_grad=True); dp=torch.zeros(B,3,requires_grad=True); ang=a0.clone().requires_grad_(True); sp=s0_.clone().requires_grad_(True); cmc=c0.clone().requires_grad_(True)
    opt=torch.optim.Adam([{'params':[rv]""")
rep('        if zmax is not None:',"        if kn is not None: q=(h.J[:,h.hb[3]]-torch.tensor(kn[:3],dtype=F)).norm(dim=1)*1000; L=L+kn[3]*torch.where(q<10,q*q/20,q-5)\n        if xm is not None: q=v[:,(seg>=xm[0]*3)&(seg<15)]; L=L+(torch.relu((q[...,0]-xm[1])*1000*xm[2])**2).mean(1)*.6\n        if trigd is not None: L=L+.06*torch.relu((h.J[:,h.hb[3]]-torch.tensor(trigd[:3],dtype=F)).norm(dim=1)*1000-trigd[3])**2\n        if trigd is not None and len(trigd)>4:\n            q=(h.J[:,h.hb[3]]-torch.tensor(trigd[4],dtype=F)).norm(dim=1)*1000; L=L+trigd[5]*torch.where(q<12,q*q/24,q-6)\n        if zmax is not None:")
PRE=None; GBW=.25; CW=.03; SPL=14.
def mapped(bd,name,part=None):
    """a finished hold of the player's hand, turned into this body's bones"""
    d=pickle.load(open(f'_work/grip/out6/Remy_{name}.pkl','rb')); r=dict(d if isinstance(d,dict) else d[part]); side='R' if name.endswith('_R') or name in('ak47.rack','awm.bolt') else 'L'; a,b=Hand('Remy',side),Hand(bd,side); A=np.stack([a.f,a.pn,a.l],1); Bm=np.stack([b.f,b.pn,b.l],1); Ro=r['R']; r['R']=Ro@A@np.linalg.inv(Bm); U,_,V=np.linalg.svd(r['R']); r['R']=U@V; r['pos']=r['pos']+Ro@a.palmc-r['R']@b.palmc; return r
exec(b6)
exec(open('_work/grip/trig6.py').read())
def armL(g,k=.0022): return (SH[g][0],-1.,k)
def armR(g,k=.0022): return (SH[g][1],1.,k)
TG['mp5']=(0,.008,.029); TG['p90']=(0,-.030,.086); TG['sar21']=(0,-.001,-.014); RC['mp5'].update(idx=(.026,.020,.045),web=(.022,-.060)); RC['p90'].update(idx=(.028,-.022,.120),web=(-.038,.018)); RC['r870'].update(idx=(.024,-.010,-.138),web=(.030,-.254))
UN={ # palm place x, y; z; f, n; flex; cap; thumb end
 'ak47':dict(x=-.012,y=.055,z=.135,cap=.112,fl=[42,72,36]*4,th=(-.020,.080,.215),zm=.205),
 'm16a4':dict(x=-.006,y=.058,z=.110,cap=.099,fl=[44,48,28]*4,th=(-.036,.082,.185),zm=.205,thw=5.,ww=.15),
 'mp5':dict(x=-.014,y=.055,z=.185,cap=.102,curl=14.,fl=[36,66,32]*4,th=(-.029,.085,.262),zm=.284),
 'sar21':dict(x=-.008,y=-.012,z=.145,cap=.046,fl=[46,54,30]*4,th=(-.036,.012,.220),zm=.235),
 'awm':dict(cw=.12,spl=6.,x=-.022,y=-.034,z=-.030,cap=.015,fl=[42,70,36]*4,th=(-.035,.004,.050),zm=.20,ww=.25),
 'r870':dict(cw=.10,curl=14.,x=-.015,y=-.010,z=.106,cap=.021,fl=[50,66,40]*4,th=(-.028,.012,.165),zm=.186,thw=4.,zlo=.047,ww=.12)}
F0=u(.74,.12,.66); N0=u(-.10,.97,-.10)
def under(h,g,it,rolls=(12,0,-18,-36)):
    global CW,SPL; CW=UN[g].get('cw',.03); SPL=UN[g].get('spl',14.)
    T=gun_tris(g); c=UN[g]; xc=LC[g].get('xc',0.); y,z=c['y'],c['z']; s=SDF(T,(xc-.10,y-.06,z-.15),(xc+.10,y+.12,z+.15)); fl=c['fl']; PP=samples(T,.003); th=c['th']; th=(leftx(PP,th[1],th[2])-.0085,th[1],th[2])
    return fit6(h,s,(xc+(c['x']-xc if g=='awm' else c['x']),y,z),F0,N0,fl,(25,0,5,8,8),arm=armL(g),cap=c['cap'],wmax=18.,ww=c.get('ww',.05),zlo=c.get('zlo'),iters=it,starts=[(0,0,0),(12,.004,0)],rolls=((xc,y+.028,z),rolls),palmw=3.,thw=1.6,cmcs=[(0,0),(25,0),(-25,0)],tips=[(0,th,c.get('thw',2.2))],ori=10.,zmax=c['zm'],curl=c.get('curl',4.)),T
GB={'p90':(.062,-.0485,6,.8),'m16a4':(-.150,-.007),'mp5':(-.006,-.012),'awm':(-.264,-.059),'ak47':(-.131,.012),'r870':(-.190,-.038),'glock17':(-.036,-.004)}
FT={ # where the ends of the middle, ring and little finger lie on the left side of the grip (y,z)
 'ak47':[(.003,-.166),(-.016,-.174),(-.035,-.180)],'m16a4':[(-.016,-.178),(-.036,-.190),(-.054,-.200)],'mp5':[(-.021,-.030),(-.041,-.036),(-.060,-.043)],'sar21':[(-.034,-.080),(-.054,-.086),(-.073,-.090)],
 'awm':[(-.068,-.290),(-.084,-.291),(-.099,-.292)],'r870':[(-.014,-.248),(-.030,-.254),(-.045,-.262)],'p90':[(-.058,.036),(-.073,.020),(-.086,.002)],'glock17':[(-.014,-.057),(-.033,-.062),(-.051,-.067)]}
PT={'r870':float(os.environ.get('R870P','14')),'glock17':4}
TH={'r870':(-.026,.020,-.215),'glock17':(-.025,.016,-.012)}   # end of the thumb
def leftx(P,y,z):
    q=P[(abs(P[:,1]-y)<.006)&(abs(P[:,2]-z)<.006)]; return float(q[:,0].min()) if len(q) else -.015
WARM=not os.environ.get('NOWARM')
def INIT(bd,g):
    o=[pickle.load(open(f'_work/grip/keep_b4_wrap/{bd}_{g}.pkl','rb'))['R']]
    if g=='p90': o=[pickle.load(open(f'_work/grip/keep_r3/{bd}_p90_R.pkl','rb'))[0]]; o[0]['pos']=o[0]['pos']+np.array([0,-.014,0])
    if g=='r870': o=[pickle.load(open('_work/grip/r870_new3.pkl','rb'))]
    return o
TW={'mp5':3.,'m16a4':3.}; TD={'mp5':64.,'m16a4':64.}; FLOOR={}; PSI={'r870':26,'p90':28}; WW={'r870':.12,'p90':.15}
if os.environ.get('RV'):
    for q in os.environ['RV'].split(';'): exec(q)   # try other numbers without editing
def firing(h,g,it):
    T=gun_tris(g); P0=samples(T,.003); c=RC[g]; y,z=c['web']; xc=c.get('xc',0.); s=SDF(T,(xc-.085,y-.15,z-.12),(xc+.085,y+.08,z+.19)); p=PT.get(g,c['pitch'])*D2R; psi=PSI.get(g,12)*D2R; fz=np.array([0,-math.sin(p),math.cos(p)]); f=math.cos(psi)*fz+math.sin(psi)*np.array([-1.,0,0]); n=-math.cos(psi)*np.array([1.,0,0])-math.sin(psi)*fz; l=np.cross(f,n)
    tips=[(k+2,(leftx(P0,a,b)-.007,a,b),TW.get(g,1.6 if (g,k) in(('p90',2),('r870',0),('r870',2)) else 1.1)) for k,(a,b) in enumerate(FT[g])]
    return fit6(h,s,np.array([xc+c['half'],y,z])+l*.038+f*.012,f,n,[3,3,2]+[66,76,40]*3,(25,0,10,15,20),arm=armR(g),wmax=42. if g=='r870' else 30.,ww=WW.get(g,.03),dev=(18.,32.),idz=300.,webw=.15,index_straight=True,iters=it,starts=[(0,0,0),(12,.004,0),(-12,-.004,0)],init=INIT(h.body,g) if WARM and not PRE else None,trigd=(*c['trig'],TD.get(g,72.),(xc+c['half']+.014,c['trig'][1]+.006,c['trig'][2]-.056),{'r870':4.,'p90':1.,'mp5':1.5}.get(g,.5)),web=[xc+.004,y+.004,z-.006] if g not in PSI or g=='r870' else [xc+.004,y+.004,z],avoid=(*c['trig'],.014),gb=GB.get(g),tips=[(1,c['idx'],.7),(0,TH.get(g,(xc-c['half']-.009,y-.020,z+.052)),2.2)]+tips,cmcs=[(0,0),(20,0),(-25,0)],curl=1.5,thw=1.2,floor=FLOOR.get(g)),s,T
def PI(bd):
    r=dict(pickle.load(open(f'_work/grip/keep_r3/{bd}_glock17_L.pkl','rb'))); o=[]
    for d in (.008,.013): q=dict(r); q['pos']=r['pos']-np.array([0,d,0]); o.append(q)
    return o
def pistolL(h,g,it):
    """two-handed pistol hold: the support palm fills the free left side, its fingers over the firing fingers, thumb forward"""
    T=gun_tris(g); r,t=pickle.load(open(f'_work/grip/out6/{h.body}_{g}_R.pkl','rb')); HR=Hand(h.body,'R')
    if HR.dots: q=r['v'][:,None]+.004*np.array([[1,0,0],[-.5,.87,0],[-.5,-.87,0]])[None]; q2=r['v'][:,None]+.004*np.array([[0,1,0],[0,-.5,.87],[0,-.5,-.87]])[None]; HT=np.concatenate([q,q2])
    else: HT=r['v'][HR.faces]
    s=SDF(np.concatenate([T,HT]),(-.10,-.15,-.20),(.10,.09,.14))
    return fit6(h,s,(-.022,-.026,-.052),u(.46,-.20,.86),u(.86,.10,-.46),[56,66,34]*4,(12,0,2,4,4),arm=armL(g),wmax=20.,ww=.05,iters=it,starts=ST,cmcs=[(0,0),(25,0),(-25,0)],palmw=1.8,curl=2.5,tips=[(0,(-.026,.018,.030),1.6),(1,(.036,-.020,-.040),.8),(2,(.038,-.037,-.046),.8),(3,(.036,-.053,-.052),.8),(4,(.032,-.068,-.058),.8)],ori=8.,gb=(-.036,-.0085,3,.6),init=PI(h.body)),np.concatenate([T,HT]) if False else T
def p90L(h,g,it):
    """round the front grip, below the muzzle; the thumb goes through the opening behind it"""
    T=gun_tris(g); P0=samples(T,.003); HR=Hand(h.body,'R'); q=pickle.load(open(f'_work/grip/out6/{h.body}_{g}_R.pkl','rb')); HT=np.concatenate([q[0]['v'][HR.faces],q[1]['v'][HR.faces]]) if not HR.dots else np.zeros((0,3,3)); s=SDF(np.concatenate([T,HT]),(-.10,-.16,.0),(.10,.06,.24)); tp=[(k+1,(-leftx(P0,a,b)+.007,a,b),1.) for k,(a,b) in enumerate([(-.040,.140),(-.057,.132),(-.073,.120),(-.086,.104)])]
    return fit6(h,s,(-.030,-.062,.108),u(.50,.32,.80),u(.86,.0,-.50),[56,64,34]*4,(25,0,10,15,20),arm=armL(g),wmax=22.,ww=.16,iters=it,starts=ST,cmcs=[(0,0),(25,0),(-25,0)],palmw=1.6,curl=2.5,kn=(-.036,-.036,.128,1.2),tips=[(0,(leftx(P0,-.014,.112)-.009,-.014,.112),2.)]+tp,tx=-.016,cap=-.022,ori=3.,zmax=.182,init=[pickle.load(open(f'_work/grip/keep_p90/{h.body}_p90_L.pkl','rb'))]),T
RW={**fit3.WAY,'p90':(-4,26,-14,.44,.24)}
def rarm(g,side):
    up,left,roll,fwd,down=RW[g]; M=euler(-up,-left,-roll); gunp=np.array([.034,-down,fwd]); S=np.array([-.17,0,.05] if side=='L' else [.17,0,-.03]); return (M.T@(S-gunp)+np.array(MID[g]),-1. if side=='L' else 1.,.0022)
def rightx(P,y,z): return -leftx(P*np.array([-1.,1,1]),y,z)
def side_tips(T,yz,w,right=True,first=1):
    P=samples(T,.003); return [(k+first,((rightx(P,a,b)+.007) if right else (leftx(P,a,b)-.007),a,b),w) for k,(a,b) in enumerate(yz)]
GM['awm']=((-.014,-.030,-.155),(.018,.110,.082),0)
SHM={'ak47.mag':(-.225,.27,-.32),'sar21.mag':(-.23,.215,-.325),'p90.mag':(-.246,.120,-.215),'p90.rack':(-.232,.225,-.262)}   # the left shoulder as the gun sees it, measured in the game half-way through the magazine's travel
def station6(h,key,it):
    g,w=key.split('.'); side='R' if key in('ak47.rack','awm.bolt') else 'L'; arm=(np.array([.027,.079,-.770]),1.,.0022) if key=='awm.bolt' else rarm(g,side); arm=(np.array(SHM[key]),-1.,.0022) if key in SHM else arm; G=gun_tris(g); k0=dict(fore=.3 if w=='mag' else 0.,arm=arm,wmax=28.,ww=.05,iters=it,starts=ST,cmcs=[(0,0),(25,0),(-25,0)],curl=2.5)
    if w=='mag':
        T=mags(g); lo,hi=T.reshape(-1,3).min(0),T.reshape(-1,3).max(0)
        if g=='glock17':
            c=np.array(GM[g][0]); M=euler(17,0,0); d=M@np.array([0,1.,0]); fr=M@np.array([0,0,1.]); s=SDF(T,c-.12,c+.12); A=lambda x,y,z:c+M@np.array([x,y,z])
            return fit6(h,s,c-d*.050+fr*.012+np.array([-.008,0,0]),u(*(d*.78+fr*.55+np.array([.20,0,0]))),u(*(np.array([.35,0,0])+d*.50-fr*.75)),[30,12,8]+[52,58,30]+[62,70,36]+[68,74,40],(20,0,5,10,12),palmw=1.4,kn=(*A(-.004,-.044,.028),2.5),tips=[(1,A(0,.036,.024),2.),(0,A(-.018,.004,-.002),1.4),(2,A(.018,-.016,.002),1.2),(3,A(.018,-.034,.002),.8),(4,A(.014,-.050,.0),.6)],ori=8.,free=(1,),**{**k0,'curl':torch.tensor([90.]*3+[4.]*9)}),T,side
        if g=='awm':   # the ten-round magazine stands four centimetres out of the stock: thumb on the left of it, fingers on the right, before it moves
            c=np.array(GM[g][0]); s=SDF(np.concatenate([G,T]),c-.13,c+.13); return fit6(h,s,(-.026,-.098,-.160),u(.55,.25,.80),u(.60,.78,-.18),[46,66,38]*4,(20,0,5,10,12),palmw=1.4,tips=[(0,(-.031,-.066,-.126),2.)]+[(k+1,(.003,-.066-.002*k,-.124-.019*k),1.6) for k in range(4)],ori=8.,**k0),np.concatenate([G,T]),side
        if g=='p90':
            s=SDF(G,(-.10,-.04,-.24),(.10,.18,.13)); return fit6(h,s,(-.020,.076,-.050),u(.88,-.06,.47),u(.16,-.97,-.16),[46,50,30]*4,(25,0,8,10,12),palmw=1.8,tips=[(0,(-.031,.052,-.010),1.4)]+side_tips(T,[(.054,.030),(.054,.010),(.054,-.010),(.054,-.030)],1.2),ori=8.,**k0),T,side
        c=dict(MAG[g]); y,z=c['web']
        if g=='m16a4': y-=.022
        if g=='sar21': y-=.006
        s=SDF(G,(-.085,y-.16,z-.10),(.085,y+.08,z+.17)); d=u(0,*c['down']); fz=u(0,-d[2],d[1]); fz=fz if fz[2]>0 else -fz; th=(-c['half']-.009,y+(-.006 if g!='mp5' else .012),z+.046,2.4)
        if g=='ak47': th=(-.004,.016,-.066,2.4)      # on the catch behind the magazine
        return fit6(h,s,np.array([-c['half'],y,z])+d*.050+fz*.015,u(*(fz*.90+np.array([.34,.0,0])-d*.10)),u(1,0,-.25),[48,62,34]*4,(20,0,5,10,12),tips=[(0,th[:3],th[3])],palmw=1.8,ori=10.,**k0),T,side
    if w=='push':   # the last centimetres: the open palm drives the magazine home
        if g=='glock17': c=np.array(GM[g][0]); M=euler(17,0,0); d=M@np.array([0,1.,0]); b=c-d*.0525; s=SDF(np.concatenate([G,mags(g)]),b-.12,b+.12); at,f,n=b-d*.004,u(*(np.array([.50,0,.0])+(M@np.array([0,0,1.]))*.86)),d
        else: b=np.array([-.014,-.050,-.155]); s=SDF(np.concatenate([G,mags(g)]),b-.12,b+.12); at,f,n=b,u(.50,.0,.86),u(0,1.,0)
        return fit6(h,s,at,f,n,[16,24,14]*4,(10,0,5,8,8),palmw=2.6,tips=[],ori=20.,free=(1,2,3,4),**{**k0,'curl':10.}),np.concatenate([G,mags(g)]),side
    if w=='shell':
        T=cyl(.0102,.065); s=SDF(T,(-.13,-.13,-.13),(.13,.13,.13)); return fit6(h,s,(-.030,-.044,-.034),u(.45,.45,.77),u(.50,.62,-.60),[44,46,26,48,50,28]+[74,88,48,80,92,50],(30,10,8,14,16),tips=[(0,(-.0125,-.002,-.002),4.),(1,(.012,.003,.012),4.),(2,(.012,-.003,-.010),4.)],palmw=.0,ori=4.,free=(3,4),**{**k0,'curl':3.}),T,side
    if key=='glock17.rack': s=SDF(G,(-.12,-.02,-.22),(.12,.16,.10)); return fit6(h,s,(-.030,.046,-.066),u(.55,.70,.45),u(.80,-.58,-.08),[36,62,36]*4,(25,0,8,10,12),palmw=1.6,tips=[(0,(-.022,.044,-.108),.6)]+side_tips(G,[(.044,-.034),(.044,-.051),(.044,-.068),(.044,-.084)],1.8),ori=8.,**k0),G,side
    if key=='sar21.rack': s=SDF(G,(-.20,.0,-.08),(.10,.18,.20)); return fit6(h,s,(-.092,.070,.066),u(.96,.10,.22),u(.20,-.10,-.97),[14,34,18]+[80,96,54]*3,(10,0,14,18,20),palmw=.0,tips=[(1,(.003,.0865,.0705),7.),(0,(-.030,.092,.030),1.2)],ori=14.,free=(2,3,4),**k0),G,side
    if key=='p90.rack': s=SDF(G,(-.14,-.08,.02),(.08,.12,.28)); return fit6(h,s,(-.098,.010,.138),u(.86,.08,.50),u(.46,-.02,-.88),[24,44,24]+[82,96,54]*3,(20,0,8,10,12),palmw=.0,zmax=.192,xm=(2,-.026,1.),tips=[(1,(-.021,.014,.1785),6.),(0,(-.034,.036,.150),.8)],ori=6.,free=(2,3,4),**k0),G,side
    if w=='catch':
        at,p=((-.034,-.060,-.066),(-.021,.040,-.098)) if g=='m16a4' else ((-.032,-.012,.112),(-.020,.040,.060)); s=SDF(G,(-.13,-.18,at[2]-.11),(.11,.14,at[2]+.14)); return fit6(h,s,at,u(.34,.10,.93),u(.94,.0,-.34),[50,62,34]*4,(10,0,0,0,0),palmw=1.4,tips=[(0,p,5.)],ori=5.,**{**k0,'ww':.05,'curl':6.}),G,side
    if key=='ak47.rack':
        G=np.concatenate([G,box((.025,.086,.020),(.024,.009,.011)),box((.036,.090,.022),(.006,.020,.013))]); s=SDF(G,(-.04,-.02,-.16),(.20,.20,.14)); return fit6(h,s,(.070,.078,-.036),u(-.28,.12,.95),u(-.84,.05,-.54),[40,80,44,42,82,46]+[74,90,48]*2,(15,0,10,14,16),palmw=.0,tips=[(1,(.030,.092,.036),5.),(2,(.030,.076,.036),4.)],ori=8.,free=(3,4),zmax=.058,**k0),G,side
    if key=='awm.bolt': s=SDF(G,(-.05,-.12,-.40),(.17,.14,-.10)); return fit6(h,s,(.062,-.004,-.300),u(-.22,.06,.97),u(-.80,-.50,-.22),[40,56,30,48,60,32]+[74,82,46]*2,(25,0,8,12,14),palmw=.0,tips=[(0,(.026,.004,-.240),4.),(1,(.040,.021,-.224),4.),(2,(.045,.008,-.220),2.5)],ori=6.,free=(3,4),**k0),G,side
def show(r): return 'loss %.0f pen %.1f n%d wrist %.0f dev %.0f swing %.0f'%(r['loss'],r['pen'],r['npen'],r['wrist'],r.get('dev',0),r.get('swing',0))+' flex '+str(r['ang'][3:].round().astype(int).tolist())+' gaps '+str([(k,round(v,1)) for k,v in r['gaps'].items() if v>4])
def pic(items,r,h,name,half=.105,views=('right','left','front','rear','below','top')): Image.fromarray(sheet(items,r['v'][h.seg>=0].mean(0),half=half,size=300,views=views)).save(f'_work/grip/out6/{name}.png')
def gm(T): return (T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100))
if __name__=='__main__':
    bd,kind,what,it=sys.argv[1],sys.argv[2],sys.argv[3].split(','),int(sys.argv[4]); torch.set_num_threads(int(sys.argv[5])); os.makedirs('_work/grip/out6',exist_ok=True)
    for g in what:
        if bd!='Remy' and not os.environ.get('COLD'): PRE=[mapped(bd,g+('_R' if kind=='R' else '_L' if kind in('L','L2') else ''),0 if kind=='R' else 1)]
        if kind=='L':
            h=Hand(bd,'L'); r,T=under(h,g,it); print(bd,g,'L',show(r),flush=True); pickle.dump(r,open(f'_work/grip/out6/{bd}_{g}_L.pkl','wb')); pic([gm(T),(r['v'],h.faces,(150,190,225))],r,h,f'{bd}_{g}_L')
        if kind=='R':
            h=Hand(bd,'R'); r,sd,T=firing(h,g,it); t=trigger(h,g,r,sd); print(bd,g,'R',show(r),'| trig miss %.1f pen %.1f'%(t['miss'],t['pen']),flush=True); TG_=os.environ.get('TAG',''); pickle.dump((r,t),open(f'_work/grip/out6/{TG_}{bd}_{g}_R.pkl','wb')); pic([gm(T),(r['v'],h.faces,(225,170,135))],r,h,f'{TG_}{bd}_{g}_R',half=.095); pic([gm(T),(t['v'],h.faces,(225,170,135))],t,h,f'{TG_}{bd}_{g}_T',half=.095)
        if kind=='L2':
            h=Hand(bd,'L'); r,T=(pistolL if g=='glock17' else p90L)(h,g,it); HR=Hand(bd,'R'); rr=pickle.load(open(f'_work/grip/out6/{bd}_{g}_R.pkl','rb'))[0]; print(bd,g,'L',show(r),flush=True); pickle.dump(r,open(f'_work/grip/out6/{bd}_{g}_L.pkl','wb')); pic([gm(T),(rr['v'],HR.faces,(225,170,135)),(r['v'],h.faces,(150,190,225))],r,h,f'{bd}_{g}_L')
        if kind=='S':
            h=Hand(bd,'R' if g in('ak47.rack','awm.bolt') else 'L'); r,T,side=station6(h,g,it); print(bd,g,side,show(r),flush=True); pickle.dump((side,r),open(f'_work/grip/out6/{bd}_{g}.pkl','wb')); pic([gm(T),(r['v'],h.faces,(150,190,225) if side=='L' else (225,170,135))],r,h,f'{bd}_{g}')
