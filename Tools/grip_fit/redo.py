import sys; sys.path.insert(0,'_work/grip')
from guns import *; import pickle; from PIL import Image
torch.set_num_threads(2); b=sys.argv[1]; st=[(0,0,0),(12,0,0),(-12,0,0)]
o=f'_work/grip/out/{b}_r870.pkl'; d=pickle.load(open(o,'rb')); h=Hand(b,'R'); r,s,T=right(h,'r870',iters=300,starts=st); print(b,'r870 R loss %.0f pen %.1f n%d'%(r['loss'],r['pen'],r['npen']),r['gaps'],flush=True); d['R']=r; pickle.dump(d,open(o,'wb'))
G=lambda T:(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100)); im=[sheet([G(T),(r['v'],h.faces,(225,170,135))],r['v'][h.seg>=0].mean(0),size=300)]
if b=='Swat': L['p90'].pop('fv',None)
if b=='Remy': Image.fromarray(im[0]).save('_work/grip/out/Remy_redo.png'); sys.exit()
o=f'_work/grip/out/{b}_p90.pkl'; d=pickle.load(open(o,'rb')); h=Hand(b,'L'); T=gun_tris('p90'); q,_=left(h,'p90',T,d['R'],iters=300,starts=st); print(b,'p90 L loss %.0f pen %.1f n%d'%(q['loss'],q['pen'],q['npen']),q['gaps'],flush=True); d['L']=q; pickle.dump(d,open(o,'wb'))
im.append(sheet([G(T),(q['v'],h.faces,(150,190,225)),(d['R']['v'],Hand(b,'R').faces,(225,170,135))],q['v'][h.seg>=0].mean(0),size=300)); Image.fromarray(np.concatenate(im,0)).save(f'_work/grip/out/{b}_redo.png')
