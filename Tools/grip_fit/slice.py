"""outline of a gun near its middle plane, seen from the left, with a cm grid: slice.py gun y0 y1 z0 z1 [xmax]"""
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
from PIL import ImageDraw
def draw(g,y0,y1,z0,z1,xm=.004,hands=()):
    T=gun_tris(g); S=int(900/max(y1-y0,z1-z0)); I=Image.new('RGB',(int((z1-z0)*S),int((y1-y0)*S)),(255,255,255)); d=ImageDraw.Draw(I); f=lambda p:((z1-p[2])*S,(y1-p[1])*S)
    m=T[(T[:,:,0].min(1)<xm)&(T[:,:,0].max(1)>-xm)]; o=np.argsort(m[:,:,0].mean(1))[::-1]
    for t in m[o]: n=np.cross(t[1]-t[0],t[2]-t[0]); n/=np.linalg.norm(n)+1e-12; c=int(120+90*abs(n[0])-60*abs(n[2])); d.polygon([f(p) for p in t],fill=(c,c,c+15))
    for v,F_,col in hands:
        q=v[F_]; 
        for t in q[np.argsort(q[:,:,0].mean(1))[::-1]]: d.line([f(t[0]),f(t[1]),f(t[2]),f(t[0])],fill=col)
    for k in range(int(z0*100)-1,int(z1*100)+2): x=(z1-k*.01)*S; d.line([(x,0),(x,I.height)],fill=(255,120,120) if k%5==0 else (255,215,215)); d.text((x+2,2),str(k),fill=(200,0,0))
    for k in range(int(y0*100)-1,int(y1*100)+2): y=(y1-k*.01)*S; d.line([(0,y),(I.width,y)],fill=(120,120,255) if k%5==0 else (215,215,255)); d.text((2,y+2),str(k),fill=(0,0,200))
    return I
if __name__=='__main__':
    O=[]
    for a in sys.argv[1:]:
        g,*r=a.split(','); r=list(map(float,r)); O.append(draw(g,*[q/100 for q in r[:4]],*( [r[4]/1000] if len(r)>4 else []))); 
    W=sum(i.width for i in O)+8*len(O); A=Image.new('RGB',(W,max(i.height for i in O)),(0,0,0)); x=0
    for i in O: A.paste(i,(x,0)); x+=i.width+8
    A.save('_work/film/slice.jpg',quality=90); print(A.size)
