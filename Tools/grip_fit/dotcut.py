# dotcut.py <gun> <pkl names with +> <heights cm> <z0,z1 cm> <out.jpg> [bone 0 rest / 1 trigger]: cut.py for the officer's hands, whose triangles are unusable: skin points within 3 mm of the cut
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
from PIL import ImageDraw
g,p,ys,zz,out=sys.argv[1:6]; wh=int(sys.argv[6]) if len(sys.argv)>6 else 0; z0,z1=(float(q)/100 for q in zz.split(',')); T=gun_tris(g); S=6000; ys=[float(q)/100 for q in ys.split(',')]; W=int((z1-z0)*S); H=int(.13*S); A=Image.new('RGB',(W*2,H*((len(ys)+1)//2)),'white'); d=ImageDraw.Draw(A); COL=[(230,110,40),(40,110,230)]
for n,y in enumerate(ys):
    ox,oy=(n%2)*W,(n//2)*H; f=lambda x,z:(ox+(z1-z)*S,oy+(.065-x)*S)
    a=T[:,:,1]-y; m=(a.min(1)<0)&(a.max(1)>0)
    for t,b in zip(T[m],a[m]):
        q=[t[i]+(t[(i+1)%3]-t[i])*(b[i]/(b[i]-b[(i+1)%3])) for i in range(3) if b[i]*b[(i+1)%3]<0]
        if len(q)==2 and all(z0<e[2]<z1 for e in q): d.line([f(q[0][0],q[0][2]),f(q[1][0],q[1][2])],fill=(0,0,0),width=2)
    for k,q in enumerate(p.split('+')):
        r=pickle.load(open(f'_work/grip/out6/{q}.pkl','rb')); sd='R' if q.endswith('_R') else 'L'; h=Hand('Swat' if 'Swat' in q else 'Remy',sd); r=r if isinstance(r,dict) else r[wh] if sd=='R' else r[1]
        for v,s in zip(r['v'],h.seg):
            if abs(v[1]-y)<.003 and abs(v[0])<.063 and z0<v[2]<z1: c=f(v[0],v[2]); d.ellipse([c[0]-3,c[1]-3,c[0]+3,c[1]+3],fill=COL[sd=='L']); d.text((c[0]+4,c[1]-5),'p' if s<0 else 'TIMRL'[s//3],fill=(120,120,120))
    d.rectangle([ox,oy,ox+W-1,oy+H-1],outline=(180,180,180)); d.text((ox+8,oy+H-16),f'y {y*100:.1f} (right side up, muzzle left)',fill=(0,120,0))
A.save(out,quality=90)
