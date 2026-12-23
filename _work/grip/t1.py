import sys; sys.path.insert(0,'_work/grip')
from fit import *
from PIL import Image
t=time.time(); h=Hand('Remy','R'); print('hand',h.N,'f',h.f.round(2),'pn',h.pn.round(2),'l',h.l.round(2),'len',{k:round(v*1000) for k,v in h.seglen.items()},'pads',[(int(((h.seg==k)&h.pad).sum())) for k in range(15)],[int((h.patch==k).sum()) for k in range(3)],round(time.time()-t,1))
T=gun_tris('m16a4'); t=time.time(); web=np.array([0,.03,-.205]); s=SDF(T,(-.09,-.17,-.36),(.09,.13,-.02)); print('sdf',s.dim,round(time.time()-t,1))
ax=np.array([0,-.11,-.057]); ax/=np.linalg.norm(ax); fz=np.array([0,-ax[2],ax[1]]); fz=fz if fz[2]>0 else -fz; psi=25*D2R
f=math.cos(psi)*fz+math.sin(psi)*np.array([-1,0,0]); n=math.cos(psi)*np.array([-1.,0,0])-math.sin(psi)*fz; n=-n if n[0]>0 else n
t=time.time(); r=fit(h,s,web+ax*.045+np.array([.016,0,0]),f,n,[5,5,3]+[65,75,40]*3,(20,0,10,15,20),index_straight=True)
print('fit',round(time.time()-t,1),'loss',r['loss'],'pen',r['pen'],r['npen'],{k:round(v,1) for k,v in r['gaps'].items()}); print(r['ang'].round().reshape(5,3).tolist(),r['sp'].round(),r['cmc'].round())
G=(T.reshape(-1,3),np.arange(len(T)*3).reshape(-1,3),(90,95,100)); Hm=(r['v'],h.faces,(225,170,135)); c=r['v'].mean(0)
im=np.concatenate([render([G,Hm],VIEWS[k],c,.12,420) for k in ('right','left','front','rear')],1); Image.fromarray(im).save('_work/grip/t1.png')
