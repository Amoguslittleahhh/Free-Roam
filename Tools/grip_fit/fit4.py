"""Support hands again (2026-12-23): the forend lies on the roots of the fingers, not deep in the thumb web, so the fingers bend round it and end below its top edge. Firing hands are kept."""
import sys; sys.path.insert(0,'_work/grip')
import fit3; from fit3 import *
from PIL import Image
CAP={'ak47':.110,'m16a4':.112,'mp5':.104,'sar21':.046,'awm':.034,'r870':.046}      # highest place for a fingertip
FL={'ak47':[34,72,36]*4,'m16a4':[38,48,28]*4,'mp5':[34,72,30]*4,'sar21':[36,56,30]*4,'awm':[34,74,36]*4,'r870':[36,66,36]*4}
SHX={'ak47':-.022,'m16a4':-.010,'mp5':-.022,'sar21':-.016,'awm':-.022,'r870':-.014}
b2=fit3.body.replace('def fit2(','def fit5(').replace('arm=None,','arm=None,cap=None,curl=5.,',1)
b2=b2.replace('.6*((a[:,3+3*s0:]-fl0[3+3*s0:])**2)','curl*((a[:,3+3*s0:]-fl0[3+3*s0:])**2)')
b2=b2.replace('L=L+Lc*2','L=L+Lc*3.2')
mark='        if zmax is not None:'; assert mark in b2
b2=b2.replace(mark,"        if cap is not None:\n            for q in (1,2,3,4):\n                m=tipv[q]; L=L+.03*torch.relu((v[:,m,1].max(1)[0]-cap)*1000)**2\n"+mark,1)
b2=b2.replace('    order=lambda a:a','    tipv={q:(seg==q*3+2).nonzero()[:,0] for q in (1,2,3,4)}')
exec(b2)
def left4(h,g,it):
    T=gun_tris(g); c=LC[g]; xc=c.get('xc',0.); y,z=c['y'],c['z']; s=SDF(T,(xc-.10,y-.06,z-.13),(xc+.10,y+.12,z+.14)); q=LF[g]
    return fit5(h,s,(xc+SHX[g],y,z),u(*q['f']),u(*q['n']),FL[g],(25,0,5,8,8),arm=aim_arm(g,'L'),cap=CAP[g],wmax=30.,ww=.05,iters=it,starts=ST,palmw=1.5,cmcs=[(0,0),(40,0),(-40,0)],tips=[(0,(xc-c['half']-.008,y+.024,z+(.070 if g=='r870' else .085)),2.)],thumbdir=[.05,.22,.97],ori=14.,zmax=ZM[g]),T
EXTRA=0.
if __name__=='__main__':
    if len(sys.argv)>6: a=[float(x) for x in sys.argv[6].split(',')]; SHX={k:a[0] for k in SHX}; CAP={k:v+a[1] for k,v in CAP.items()}; TAG=sys.argv[7]
    else: TAG=''
    bd,what,it=sys.argv[1],sys.argv[2].split(','),int(sys.argv[3]); torch.set_num_threads(int(sys.argv[4])); os.makedirs('_work/grip/out4',exist_ok=True); H=Hand(bd,'L'); HR=Hand(bd,'R')
    for g in what:
        r,T=left4(H,g,it); d=pickle.load(open(f'_work/grip/out2/{bd}_{g}.pkl','rb')); d['L']=r; pickle.dump(d,open(f'_work/grip/out4/{bd}_{g}{TAG}.pkl','wb'))
        print(bd,g,TAG,'loss %.0f pen %.1f n%d wrist %.0f'%(r['loss'],r['pen'],r['npen'],r['wrist']),'flex',r['ang'][3:].round().astype(int).tolist(),'gaps',[(k,round(v,1)) for k,v in r['gaps'].items() if v>5],flush=True)
        I=[(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100)),(d['R']['v'],HR.faces,(225,170,135)),(r['v'],H.faces,(150,190,225))]; Image.fromarray(sheet(I,r['v'][H.seg>=0].mean(0),size=300)).save(f'_work/grip/out4/{bd}_{g}{TAG}.png')
