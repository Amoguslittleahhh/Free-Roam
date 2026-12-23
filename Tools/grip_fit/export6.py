"""Packs the third round (_work/grip/out6) into GripHolds.json: <body>/<gun>/R|L, <gun>.trg/R, <gun>.mag|rack|bolt|catch|shell|push. Steering-wheel holds stay as they are."""
import sys; sys.path.insert(0,'_work/grip')
from fit import *; import pickle,glob
H={}; D={e['k']:e for e in json.load(open('Assets/Resources/GripHolds.json'))['e']}; worst=[]
def add(b,what,side,r):
    k=b+side
    if k not in H: H[k]=Hand(b,side)
    rd=lambda a:[round(float(x),6) for x in a]
    D[f'{b}/{what}/{side}']=dict(k=f'{b}/{what}/{side}',s=round(H[k].s,6),p=rd(r['pos']),q=rd(quat(r['R'].astype(float))),f=[x for m in r['fing'] for x in rd(quat(m.astype(float)/np.linalg.norm(m,axis=0)))]); worst.append((round(r['pen'],1),r['npen'],f'{b}/{what}/{side}'))
for f in sorted(glob.glob('_work/grip/out6/*.pkl')):
    b,w=os.path.basename(f)[:-4].split('_',1); d=pickle.load(open(f,'rb'))
    if '.' in w: add(b,w,d[0],d[1])
    elif w.endswith('_R'): add(b,w[:-2],'R',d[0]); add(b,w[:-2]+'.trg','R',d[1])
    elif w.endswith('_L'): add(b,w[:-2],'L',d)
json.dump(dict(e=list(D.values())),open('Assets/Resources/GripHolds.json','w'),separators=(',',':')); print(len(D),'holds,',len(worst),'new; deepest mm:',sorted(worst)[::-1][:8])
