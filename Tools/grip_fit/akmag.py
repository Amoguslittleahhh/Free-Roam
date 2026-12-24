# Final holds, 2026-12-24 (then renamed to Remy_/Swat_ak47.mag):
#   OUT=-14,.08 THX=-.016 WMAX=16 CURL=6 THW=16 ORI=4 KN=-.025,-.062,.068,3 PALM=3 akmag.py Remy 260 a4 .30,-.15,.95 .95,.1,-.35 -.014,-.060,.0 .4 _work/grip/keep_r3/Remy_ak47.mag.pkl
#   the same with Swat, warm from that hold (alt_ak/swat0.pkl)
# akmag.py <body> <iters> <tag> "fx,fy,fz" "nx,ny,nz" "x,y,z palm" ww [warm pkl]: the hand on the AK's magazine, with the wrist weighed at every pose of the change (akpath.py), not only half-way
import sys; sys.path.insert(0,'_work/grip')
import fit6 as M6; from fit6 import *; from akpath import seen,BELT,bend
torch.set_num_threads(4); w1=M6.wrist6
q='40*(torch.relu(cmc.abs()-60*D2R)**2)'; assert q in M6.b6; exec(M6.b6.replace(q,'600*(torch.relu(cmc.abs()-50*D2R)**2)'),M6.__dict__)   # the thumb's root turns no further than a real one
M6.NB=float(os.environ.get('NB','8'))
OUT=[float(x) for x in os.environ.get('OUT','-28,.15').split(',')]
import akpath; akpath.SG=akpath.SG-np.array([.36,.90,.24])*float(os.environ.get('RAISE','0'))   # the rifle held that much higher (metres) than on 2026-12-23
ARMS=[(seen(0,-28,.15),18.),(seen(.42,*OUT),6.),(seen(1,*OUT),0.),(BELT,0.)][:int(os.environ.get('NARM','4'))]
def many(h,P,R,arm):
    """the worst bend over the change; every pose may take a little more than the first (reach counts only where the magazine sits in the gun)"""
    A=[];D=[]   # (wrist6 leaves the elbow in fit6.wrist6.E, which is this function while fitting)
    for i,(S,_) in enumerate(ARMS):
        a,d,q,k=w1(h,P,R,(S,-1.,.0022)); A.append(a); D.append(d)
        if i==0: q0,k0,E0=q,k,many.E
    A=torch.stack(A); D=torch.stack(D); many.E=E0; j=D.abs().argmax(0,keepdim=True); return 8.*torch.logsumexp(A/8.,0)-8.*math.log(2.),D.gather(0,j)[0],q0,k0
if __name__=='__main__':
    bd,it,tag=sys.argv[1],int(sys.argv[2]),sys.argv[3]; v3=lambda q:tuple(float(x) for x in q.split(',')); f,n,at=map(v3,sys.argv[4:7]); ww=float(sys.argv[7]); h=Hand(bd,'L'); G=gun_tris('ak47'); T=mags('ak47'); y,z=MAG['ak47']['web']
    kw={}
    if len(sys.argv)>8: d=pickle.load(open(sys.argv[8],'rb')); kw['init']=[d if isinstance(d,dict) else d[1]]
    s=SDF(G,(-.085,y-.16,z-.10),(.085,y+.08,z+.17)); M6.wrist6=many; many.E=None
    r=M6.fit6(h,s,at,u(*f),u(*n),[48,62,34]*4,(20,0,5,10,12),tips=[(0,(float(os.environ.get('THX','-.004')),.016,-.066),float(os.environ.get('THW','2.4')))],palmw=float(os.environ.get('PALM','1.8')),ori=float(os.environ.get('ORI','12')),fore=.3,arm=(ARMS[0][0],-1.,.0022),wmax=float(os.environ.get('WMAX','26')),ww=ww,dev=(20.,25.),iters=it,starts=ST+[(20,0,0),(-20,0,0),(35,0,0),(-35,0,0)],cmcs=[(0,0),(25,0),(-25,0),(0,-20)],curl=float(os.environ.get('CURL','8')),kn=tuple(float(x) for x in os.environ.get('KN','-.024,-.032,.047,1.5').split(',')),**kw)
    M6.wrist6=w1; fv=r['R']@h.f; name=f'{tag}{bd}_ak47.mag'; print(tag,bd,show(r),'f',fv.round(2),'f.mag %.0f'%math.degrees(math.acos(fv@u(0,-1,.55))),'pos',r['pos'].round(3),'cmc',r['cmc'].round(),'| '+' '.join('%.0f/%.0f'%bend(h,r,S)[:2] for S,_ in ARMS),flush=True)
    pickle.dump(('L',r),open(f'_work/grip/out6/{name}.pkl','wb')); pic([gm(T),(r['v'],h.faces,(150,190,225))],r,h,name)
