import sys; sys.path.insert(0,'_work/grip')
from guns import *; import pickle; from PIL import Image
torch.set_num_threads(2); rows=[]
for b in sys.argv[1].split(','):
    h=Hand(b,'L')
    for g in MAG:
        r,T=mag(h,g,300,[(0,0,0),(10,0,0),(-10,0,0)]); print(b,g,'loss %.0f pen %.1f n%d'%(r['loss'],r['pen'],r['npen']),sorted(((round(v,1),k) for k,v in r['gaps'].items()),key=lambda z:-z[0])[:4],flush=True)
        pickle.dump(r,open(f'_work/grip/out/{b}_{g}_mag.pkl','wb')); rows.append(sheet([(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100)),(r['v'],h.faces,(150,190,225))],r['v'][h.seg>=0].mean(0),size=240))
    Image.fromarray(np.concatenate(rows,0)).save(f'_work/grip/out/{b}_mags.png')
