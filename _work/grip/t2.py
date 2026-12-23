import sys; sys.path.insert(0,'_work/grip')
from guns import *; from PIL import Image
body=sys.argv[1]; only=sys.argv[2].split(','); it=int(sys.argv[3]); hr,hl=Hand(body,'R'),Hand(body,'L'); rows=[]
st=[(0,0,0),(8,.004,0),(-8,-.004,0)]
for g in only:
    r,s,T=right(hr,g,iters=it,starts=st); print(g,'R loss %.1f pen %.1f n%d'%(r['loss'],r['pen'],r['npen']),{k:round(v,1) for k,v in r['gaps'].items()},r['ang'].round().astype(int).tolist(),flush=True)
    G=(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100))
    q,s2=left(hl,g,T,r,iters=it,starts=st); print(g,'L loss %.1f pen %.1f n%d'%(q['loss'],q['pen'],q['npen']),{k:round(v,1) for k,v in q['gaps'].items()},q['ang'].round().astype(int).tolist(),flush=True)
    I=[G,(r['v'],hr.faces,(225,170,135)),(q['v'],hl.faces,(150,190,225))]; rows.append(sheet(I,r['v'][hr.seg>=0].mean(0))); rows.append(sheet(I,q['v'][hl.seg>=0].mean(0)))
Image.fromarray(np.concatenate(rows,0)).save('_work/grip/t2_%s.png'%body)
