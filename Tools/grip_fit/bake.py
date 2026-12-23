# bake.py <body> <iters> <gun,...|all> : fit both hands, save _work/grip/out/<body>_<gun>.pkl and a picture; finished guns are skipped (use -f to redo)
import sys; sys.path.insert(0,'_work/grip')
from guns import *; import pickle; from PIL import Image
force='-f' in sys.argv; a=[x for x in sys.argv[1:] if x not in('-f','-l')]; body=a[0]; it=int(a[1]); torch.set_num_threads(2)
hr,hl=Hand(body,'R'),Hand(body,'L'); st=[(0,0,0),(8,.004,0),(-8,-.004,0)]
for g in (list(R) if a[2]=='all' else a[2].split(',')):
    o=f'_work/grip/out/{body}_{g}'
    if os.path.exists(o+'.pkl') and not force and '-l' not in sys.argv: continue
    try:
        lo='-l' in sys.argv; old=pickle.load(open(o+'.pkl','rb')) if lo else None; r,s,T=(old['R'],None,gun_tris(g)) if lo else right(hr,g,iters=it,starts=st); q,_=left(hl,g,T,r,iters=it,starts=st)
    except Exception as e: print(g,'ERR',repr(e),flush=True); continue
    for n,x in (('R',r),('L',q)): print(body,g,n,'loss %.0f pen %.1f n%d'%(x['loss'],x['pen'],x['npen']),'gap max',sorted(((round(v,1),k) for k,v in x['gaps'].items()),key=lambda z:-z[0])[:4],x['ang'].round().astype(int).tolist(),flush=True)
    G=(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100)); I=[G,(r['v'],hr.faces,(225,170,135)),(q['v'],hl.faces,(150,190,225))]
    im=np.concatenate([sheet(I,r['v'][hr.seg>=0].mean(0),size=300),sheet(I,q['v'][hl.seg>=0].mean(0),size=300)],0); Image.fromarray(im).save(o+'.png')
    pickle.dump(dict(R=r,L=q),open(o+'.pkl','wb'))
