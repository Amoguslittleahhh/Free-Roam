# cut.py gun handpkl y1,y2,..: horizontal cuts through the gun (black) and the hand (orange), seen from above, cm grid, muzzle to the left
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
from PIL import ImageDraw
g,p,ys=sys.argv[1:4]; idx=int(sys.argv[4]) if len(sys.argv)>4 else 1; z0,z1=(float(q)/100 for q in sys.argv[5].split(',')) if len(sys.argv)>5 else (-.04,.14)
T=gun_tris(g); hs=[]
for q in p.split('+'):
    d=pickle.load(open(f'_work/grip/out6/{q}.pkl','rb')); bd=q.replace('a_','').split('_')[0]; sd='R' if q.endswith('_R') else 'L'; h=Hand(bd,sd); r=(d[idx] if sd=='R' else d) if isinstance(d,dict) or sd=='R' else d[1]; hs.append((r['v'][h.faces],(230,110,40) if sd=='R' else (40,110,230)))
def cut(M,y):
    o=[]
    a=M[:,:,1]-y; m=(a.min(1)<0)&(a.max(1)>0)
    for t,b in zip(M[m],a[m]):
        q=[]
        for i in range(3):
            j=(i+1)%3
            if b[i]*b[j]<0: k=b[i]/(b[i]-b[j]); q.append(t[i]+(t[j]-t[i])*k)
        if len(q)==2: o.append(q)
    return o
S=50*100; W=int((z1-z0)*S); H=int(.10*S); ys=[float(q)/100 for q in ys.split(',')]; A=Image.new('RGB',(W*2,H*((len(ys)+1)//2)),'white'); d=ImageDraw.Draw(A)
for n,y in enumerate(ys):
    ox,oy=(n%2)*W,(n//2)*H; f=lambda q:(ox+(z1-q[2])*S,oy+(.05-q[0])*S)
    for k in range(int(z0*100),int(z1*100)+1): d.line([f((-.05,0,k/100)),f((.05,0,k/100))],fill=(255,170,170) if k%5==0 else (240,225,225)); d.text(f((.049,0,k/100)),str(k),fill=(200,0,0))
    for k in range(-5,6): d.line([f((k/100,0,z0)),f((k/100,0,z1))],fill=(170,170,255) if k==0 else (225,225,240))
    for a,b in cut(T,y): d.line([f(a),f(b)],fill=(0,0,0),width=2)
    d.rectangle([ox+W,oy,ox+W+W,oy+H],fill='white') if n%2==0 else None
    for M,c in hs:
        for a,b in cut(M,y): d.line([f(a),f(b)],fill=c,width=2)
    d.text((ox+10,oy+H-16),f'y {y*100:.1f}  (right side of the gun up)',fill=(0,120,0))
A.save('_work/film/cut.jpg',quality=90); print(A.size)
