# parts.py gun y0 y1 z0 z1 : seen from the right and the left; magazine-marked faces coloured by height rule, others grey; outlines of faces
import sys; sys.path.insert(0,'_work/grip')
import json,numpy as np
from PIL import Image,ImageDraw
g=sys.argv[1]; y0,y1,z0,z1=(float(q)/100 for q in sys.argv[2:6]); d=json.load(open(f'Assets/Resources/Guns/{g}.json')); S=int(900/(z1-z0)); W,H=int((z1-z0)*S),int((y1-y0)*S); A=Image.new('RGB',(W*2,H),'white')
L=[]
for p in d['parts']:
    T=np.array(p['v'],float).reshape(-1,3,3)+np.array(p.get('pv') or [0,0,0]); n=p.get('n') or ''
    for t in T: L.append((t,n,p['c']))
print({n:sum(1 for a in L if a[1]==n) for n in set(a[1] for a in L)})
for side in (0,1):
    dr=ImageDraw.Draw(A); f=(lambda q:(W*side+(q[2]-z0)*S,(y1-q[1])*S)) if side==0 else (lambda q:(W*side+(z1-q[2])*S,(y1-q[1])*S))
    for t,n,c in sorted(L,key=lambda a:(a[0][:,0].mean() if side==0 else -a[0][:,0].mean())):
        if t[:,2].max()<z0 or t[:,2].min()>z1 or t[:,1].max()<y0 or t[:,1].min()>y1: continue
        m=np.cross(t[1]-t[0],t[2]-t[0]); m=m/(np.linalg.norm(m)+1e-12); b=.45+.5*abs(m[0]); cen=t.mean(0)
        if n=='mag': col=(255,150,60) if not (cen[1]>-.004 or cen[2]<-.095) else (120,200,120)
        else: col=(170,170,190)
        if g!='m16a4' and n=='mag': col=(255,150,60)
        if n not in('mag',''): col=(120,150,255)
        dr.polygon([f(q) for q in t],fill=tuple(int(x*b) for x in col),outline=(60,60,60))
    dr.rectangle([W*side,0,W*side+W-1,H-1],outline=(0,0,0))
    for k in range(int(z0*100)-1,int(z1*100)+2,1):
        x=f((0,0,k/100))[0]
        if W*side<=x<W*side+W: dr.line([(x,0),(x,8 if k%5 else 20)],fill=(255,0,0)); dr.text((x+2,6),str(k),fill=(255,0,0))
    for k in range(int(y0*100)-1,int(y1*100)+2): y=(y1-k/100)*S; dr.line([(W*side,y),(W*side+(8 if k%5 else 20),y)],fill=(0,0,255)); dr.text((W*side+10,y),str(k),fill=(0,0,255))
A.save('_work/film/parts.jpg',quality=90); print(A.size)
