# only the trigger finger again:  retrig.py <body> <guns> [prefix]
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
torch.set_num_threads(5); bd=sys.argv[1]; pre=sys.argv[3] if len(sys.argv)>3 else ''
for g in sys.argv[2].split(','):
    f=f'_work/grip/out6/{pre}{bd}_{g}_R.pkl'; h=Hand(bd,'R'); r,t0=pickle.load(open(f,'rb')); T=gun_tris(g); c=TG.get(g,RC[g]['trig']); s=SDF(T,(-.085,c[1]-.10,c[2]-.10),(.085,c[1]+.08,c[2]+.09)); t=trigger(h,g,r,s); v=t['v']; print(g,'miss %.1f pen %.1f n%d'%(t['miss'],t['pen'],t['npen']),t['ta'],'tip past %.0f'%((v[h.seg==5][:,2].max()-c[2])*1000)); pickle.dump((r,t),open(f,'wb')); pic([gm(T),(t['v'],h.faces,(225,170,135))],t,h,f'{pre}{bd}_{g}_T',half=.095)
