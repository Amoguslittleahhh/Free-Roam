import sys; sys.path.insert(0,'_work/grip')
from guns import *; import pickle
torch.set_num_threads(2); h=Hand('Swat','R'); best=None
for web,mid in (((-.031,-.100),(-.021,-.052,-.078)),((-.016,-.098),(-.021,-.050,-.076))):
    R['sar21'].update(web=web,mid=mid); r,s,T=right(h,'sar21',iters=380,starts=[(0,0,0),(-14,0,0),(14,0,0)]); print(web,'loss %.0f pen %.1f n%d'%(r['loss'],r['pen'],r['npen']),flush=True)
    if best is None or r['pen']+r['npen']*.2<best['pen']+best['npen']*.2: best=r
o='_work/grip/out/Swat_sar21.pkl'; d=pickle.load(open(o,'rb'))
if best['pen']<d['R']['pen']: d['R']=best; pickle.dump(d,open(o,'wb')); print('saved')
