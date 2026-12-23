"""Packs the second round (_work/grip/out2) over the first into GripHolds.json: <body>/<gun>/R|L, <gun>.trg/R (finger on the trigger), <gun>.mag|rack|bolt|catch|shell"""
import sys; sys.path.insert(0,'_work/grip')
from fit import *; import pickle,glob
H={}; D={e['k']:e for e in json.load(open('Assets/Resources/GripHolds.json'))['e'] if '/wheel/' in e['k']}; worst=[]
def add(b,what,side,r):
    k=b+side
    if k not in H: H[k]=Hand(b,side)
    rd=lambda a:[round(float(x),6) for x in a]
    e=dict(k=f'{b}/{what}/{side}',s=round(H[k].s,6),p=rd(r['pos']),q=rd(quat(r['R'].astype(float))),f=[x for m in r['fing'] for x in rd(quat(m.astype(float)/np.linalg.norm(m,axis=0)))]); D[e['k']]=e; worst.append((round(r['pen'],1),r['npen'],e['k']))
for f in sorted(glob.glob('_work/grip/out2/*.pkl')):
    b,w=os.path.basename(f)[:-4].split('_',1); d=pickle.load(open(f,'rb'))
    if '.' in w: add(b,w,d['side'],d['r'])
    else: add(b,w,'R',d['R']); add(b,w,'L',d['L']); add(b,w+'.trg','R',d['T'])
json.dump(dict(e=list(D.values())),open('Assets/Resources/GripHolds.json','w'),separators=(',',':')); print(len(D),'holds; deepest mm:',sorted(worst)[::-1][:12])
