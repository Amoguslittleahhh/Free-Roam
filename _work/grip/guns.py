from fit import *
def u(*a): a=np.array(a,float); return a/np.linalg.norm(a)
# strong hand: web = point on the back of the grip just under the receiver tail (y,z); pitch = how far the hand points down (deg); half = half width of the grip
R={ 'glock17':dict(idx=(0.022, 0.024, 0.03),web=(.012,-.079),pitch=4,half=.015,trig=(0,.012,-.013)),
 'mp5':dict(idx=(0.027, 0.04, 0.05),web=(.030,-.062),pitch=6,half=.016,trig=(0,.015,.028)),
 'sar21':dict(idx=(0.024, 0.006, 0.024),web=(-.004,-.087),pitch=8,half=.016,trig=(0,-.004,-.027)),
 'm16a4':dict(idx=(0.027, 0.04, -0.09),web=(.030,-.203),pitch=8,half=.016,trig=(0,.015,-.13)),
 'ak47':dict(idx=(0.022, 0.055, -0.085),web=(.030,-.197),pitch=6,half=.014,trig=(0,.035,-.123)),
 'r870':dict(idx=(0.028, -0.002, -0.125),web=(.032,-.236),pitch=26,half=.018,trig=(0,-.018,-.167)),
 'awm':dict(idx=(0.045, -0.014, -0.2),web=(-.018,-.309),pitch=6,half=.022,trig=(-.013,-.035,-.233),xc=-.013),
 'p90':dict(idx=(0.032, -0.004, 0.135),web=(-.012,.028),pitch=8,half=.022,trig=(0,-.03,.075)) }
# support hand: under = palm under the forend (bottom y, z), post = wrapped round a vertical member, wrap = over the firing hand (pistol)
L={ 'glock17':dict(kind='wrap'),
 'mp5':dict(kind='under',thin=1,y=.055,z=.225,half=.02),
 'sar21':dict(kind='under',y=-.011,z=.165,half=.031),
 'm16a4':dict(kind='under',y=.058,z=.150,half=.033),
 'ak47':dict(kind='under',thin=1,y=.055,z=.150,half=.015),
 'r870':dict(kind='under',thin=1,y=-.008,z=.115,half=.02),
 'awm':dict(kind='under',thin=1,y=-.018,z=.070,half=.024,xc=-.013),
 'p90':dict(kind='post',web=(-.022,.172),down=(-.055,-.05),half=.022) }
R['m16a4'].update(idx=(.027,.020,-.095),mid=(-.022,-.024,-.165),web=(.016,-.211))
R['awm'].update(idx=(.021,-.014,-.200))
R['sar21'].update(idx=(.025,-.017,.016),mid=(-.021,-.046,-.074),web=(-.023,-.097))
R['r870'].update(pitch=8,web=(.030,-.246),mid=(-.023,-.010,-.222),idx=(.028,.004,-.140))
L['p90'].update(fv=(.34,.12,.93))
L['awm'].update(y=-.036,z=-.055)
L['m16a4'].update(z=.100)
# magazine holds (left hand, fingers round the front edge): web on the rear-left edge, 'down' along the magazine
MAG={'mp5':dict(web=(-.045,.088),down=(-1,0),half=.018),'sar21':dict(web=(-.050,-.215),down=(-1,.10),half=.012),'m16a4':dict(web=(-.055,-.070),down=(-1,.18),half=.021),'ak47':dict(web=(-.035,-.030),down=(-1,.55),half=.012)}
CM=[(0,0),(40,0),(-40,0)]
def right(h,g,T=None,iters=450,starts=None):
    T=gun_tris(g) if T is None else T; c=R[g]; y,z=c['web']; xc=c.get('xc',0.); s=SDF(T,(xc-.085,y-.15,z-.12),(xc+.085,y+.08,z+.19))
    p=c['pitch']*D2R; psi=10*D2R; fz=np.array([0,-math.sin(p),math.cos(p)]); f=math.cos(psi)*fz+math.sin(psi)*np.array([-1.,0,0]); n=-math.cos(psi)*np.array([1.,0,0])-math.sin(psi)*fz
    l=np.cross(f,n); at=np.array([xc+c['half'],y,z])+l*.038+f*.012
    r=fit(h,s,at,f,n,[3,3,2]+[68,72,38]*3,(25,0,10,15,20),index_straight=True,iters=iters,starts=starts,web=[xc+.004,y+.004,z-.006],avoid=(*c['trig'],.016),tips=[(1,c['idx'],.9),(0,(xc-c['half']-.009,y-.020,z+.052),1.0)]+([(2,c['mid'],.8)] if 'mid' in c else []),cmcs=CM); return r,s,T
def left(h,g,T,rh=None,iters=450,starts=None):
    c=L[g]; xc=c.get('xc',0.)
    if c['kind']=='under':
        y,z=c['y'],c['z']; s=SDF(T,(xc-.10,y-.06,z-.13),(xc+.10,y+.12,z+.14)); thin=c.get('thin'); f=u(.90,-.04,.42) if thin else u(.86,.22,.46); n=u(.04,.99,-.02) if thin else u(-.12,.97,-.1)
        return fit(h,s,(xc-.004,y,z),f,n,([62,62,34,66,64,35,70,64,35,72,62,34] if thin else [48,42,22,52,45,24,55,46,25,56,46,25]),(25,0,5,8,8),iters=iters,starts=starts,palmw=2.2 if thin else 1.2,cmcs=CM,tips=[(0,(xc-c['half']-.008,y+.022,z+.075),.8)]),s
    if c['kind']=='post':
        y,z=c['web']; s=SDF(T,(xc-.085,y-.14,z-.17),(xc+.085,y+.08,z+.10)); d=u(0,*c['down']); fz=u(0,-d[2],d[1]); fz=fz if fz[2]>0 else -fz; f=u(*c['fv']) if 'fv' in c else u(*(fz*.95+np.array([.3,0,0]))); n=u(1,0,-.25) if 'fv' in c else u(1,0,0)
        return fit(h,s,np.array([-c['half'],y,z])+d*.045+fz*-.03,f,n,[60,60,30]*4,(25,0,10,15,20),iters=iters,starts=starts,cmcs=CM,tips=[(0,(c['half']*.2,y-.01,z-.05),.3)]),s
    # two-handed pistol hold: the support palm fills the free left side of the grip, its fingers over the firing fingers, thumb forward under the slide
    HT=rh['v'][Hand(h.body,'R').faces]; y,z=-.02,-.07; s=SDF(np.concatenate([T,HT]),(-.09,-.14,-.17),(.10,.09,.13)); f=u(.35,-.42,.86); n=u(.94,.0,-.30)
    return fit(h,s,(-.018,-.018,-.055),f,n,[50,60,30]*4,(12,0,2,4,4),iters=iters,starts=starts,cmcs=CM,tips=[(0,(-.024,.024,.020),1.),(1,(.030,-.020,-.040),.9)],ori=15.),s
def mag(h,g,iters=300,starts=None):
    G=json.load(open(f'Assets/Resources/Guns/{g}.json')); T=np.concatenate([np.array(p['v'],float).reshape(-1,3,3)+np.array(p.get('pv') or [0,0,0]) for p in G['parts'] if p.get('n')=='mag'])
    c=MAG[g]; y,z=c['web']; s=SDF(T,(-.085,y-.16,z-.10),(.085,y+.08,z+.17)); d=u(0,*c['down']); fz=u(0,-d[2],d[1]); fz=fz if fz[2]>0 else -fz; f=u(*(fz*.95+np.array([.25,0,0]))); n=u(1,0,-.2)
    return fit(h,s,np.array([-c['half'],y,z])+d*.045+fz*.015,f,n,[45,60,32]*4,(20,0,5,10,12),iters=iters,starts=starts,cmcs=CM,tips=[(0,(-c['half']-.008,y+.030,z+.045),.6)],palmw=1.6),T
def sheet(items,c,half=.13,views=('right','left','front','rear','below','top'),size=330): return np.concatenate([render(items,VIEWS[k],c,half,size) for k in views],1)
