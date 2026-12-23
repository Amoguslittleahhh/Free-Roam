# both hands on a steering wheel rim (wheel frame at the hand: x right, y up in the wheel plane, z away from the driver; the rim's centre line passes through the origin)
import sys; sys.path.insert(0,'_work/grip')
from guns import *; import pickle; from PIL import Image
torch.set_num_threads(2); r0,tb=.175,.0165
def torus(cx):
    P=[];n,m=72,12
    pt=lambda i,j:(cx+(r0+tb*math.cos(2*math.pi*j/m))*math.cos(2*math.pi*i/n),(r0+tb*math.cos(2*math.pi*j/m))*math.sin(2*math.pi*i/n),tb*math.sin(2*math.pi*j/m))
    for i in range(n):
        for j in range(m): a,b,c,d=pt(i,j),pt(i+1,j),pt(i+1,j+1),pt(i,j+1); P+= [(a,b,c),(a,c,d)]
    return np.array(P)
for body in sys.argv[1].split(','):
    out={}; rows=[]
    for side,sg in (('L',1.),('R',-1.)):
        h=Hand(body,side); T=torus(sg*r0); s=SDF(T,(-.09,-.12,-.13),(.09,.12,.13)); f=u(sg*.22,-.10,.95); n=u(sg*.95,0,-.25)
        r=fit(h,s,np.array([-sg*tb,-.004,-.012]),f,n,[55,62,32]*4,(20,0,5,10,12),iters=300,starts=[(0,0,0),(10,0,0),(-10,0,0)],cmcs=CM,tips=[(0,(sg*.012,.058,-tb-.007),.8)],palmw=1.5)
        print(body,side,'loss %.0f pen %.1f n%d'%(r['loss'],r['pen'],r['npen']),sorted(((round(v,1),k) for k,v in r['gaps'].items()),key=lambda z:-z[0])[:4],r['ang'].round().astype(int).tolist(),flush=True); out[side]=r
        rows.append(sheet([(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(70,70,75)),(r['v'],h.faces,(225,170,135))],[0,0,0],size=300))
    Image.fromarray(np.concatenate(rows,0)).save(f'_work/grip/out/{body}_wheel.png'); pickle.dump(out,open(f'_work/grip/out/{body}_wheel.pkl','wb'))
