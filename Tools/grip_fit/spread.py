# spread.py <names in out6>: angle between neighbouring fingers (first and second bone) and the distance between their middle joints, mm
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
for q in sys.argv[1:]:
    d=pickle.load(open(f'_work/grip/out6/{q}.pkl','rb') if '/' not in q else open(q,'rb')); r=d if isinstance(d,dict) else d[1] if isinstance(d[0],str) else d[0]; h=Hand('Swat' if 'Swat' in q else 'Remy','R' if q.endswith('_R') else 'L'); J=r['J']; b=lambda f,k:u(*(J[h.hb[f*3+k+1]]-J[h.hb[f*3+k]])); ang=lambda x,y:round(math.degrees(math.acos(min(1,x@y))))
    print(q,'between fingers, bone 1',[ang(b(f,0),b(f+1,0)) for f in(1,2,3)],'bone 2',[ang(b(f,1),b(f+1,1)) for f in(1,2,3)],'joint 2 apart',[round(1000*np.linalg.norm(J[h.hb[f*3+1]]-J[h.hb[f*3+4]])) for f in(1,2,3)],'joint 3 apart',[round(1000*np.linalg.norm(J[h.hb[f*3+2]]-J[h.hb[f*3+5]])) for f in(1,2,3)])
