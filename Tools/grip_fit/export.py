import sys; sys.path.insert(0,'_work/grip')
from fit import *; import pickle,glob
H={}; E=[]; worst=[]
def add(b,what,side,r):
    k=b+side
    if k not in H: H[k]=Hand(b,side)
    rd=lambda a:[round(float(x),6) for x in a]
    E.append(dict(k=f'{b}/{what}/{side}',s=round(H[k].s,6),p=rd(r['pos']),q=rd(quat(r['R'].astype(float))),f=[x for m in r['fing'] for x in rd(quat(m.astype(float)/np.linalg.norm(m,axis=0)))]))
    worst.append((round(r['pen'],1),r['npen'],E[-1]['k']))
for f in sorted(glob.glob('_work/grip/out/*.pkl')):
    b,w=os.path.basename(f)[:-4].split('_',1); d=pickle.load(open(f,'rb'))
    if w.endswith('_mag'): add(b,w[:-4]+'.mag','L',d)
    else:
        for s in 'RL': add(b,w,s,d[s])
json.dump(dict(e=E),open('Assets/Resources/GripHolds.json','w'),separators=(',',':')); print(len(E),'holds; deepest skin-in-metal mm:',sorted(worst)[::-1][:6]); print([e['k'] for e in E if 'wheel' in e['k'] or 'mag' in e['k']])
