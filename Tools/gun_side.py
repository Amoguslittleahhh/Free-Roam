import sys, numpy as np
from PIL import Image, ImageDraw
# usage: gun_side.py out.png axis(x|y|z view-from) cu cv half [xclip lo hi]   side view of GripShots/fix/surf.obj + mag + charge (gun space)
def load(path, off=(0,0,0)):
    V=[];F=[]
    for l in open(path):
        p=l.split()
        if p and p[0]=='v': V.append([float(p[1])+off[0],float(p[2])+off[1],float(p[3])+off[2]])
        elif p and p[0]=='f': F.append([int(x)-1 for x in p[1:4]])
    return np.array(V),np.array(F)
out=sys.argv[1]; view=sys.argv[2]; cu=float(sys.argv[3]); cv=float(sys.argv[4]); half=float(sys.argv[5])
sl=(float(sys.argv[6]),float(sys.argv[7])) if len(sys.argv)>7 else None   # keep triangles whose mean x (or view-depth axis) is within
sets=[('GripShots/fix/surf.obj',(0,0,0),(120,120,130)),('GripShots/fix/magSurf.obj',(0,0.0094,-0.1787),(220,120,40)),('GripShots/fix/chargeSurf.obj',(0,0.0838,0.0083),(200,40,40))]
W=900; img=Image.new('RGB',(W,W),(240,240,244)); d=ImageDraw.Draw(img); s=W/(2*half)
ax={'x':(2,1,0),'y':(0,2,1),'z':(0,1,2)}[view]   # (horizontal axis, vertical axis, depth axis)
for path,off,col in sets:
    V,F=load(path,off); T=V[F]; dep=T[:,:,ax[2]].mean(1)
    if sl: k=(dep>=sl[0])&(dep<=sl[1]); T=T[k]; dep=dep[k]
    for i in np.argsort(-dep if view!='x' else dep):
        t=T[i]; pts=[((t[j,ax[0]]-cu)*s+W/2, W/2-(t[j,ax[1]]-cv)*s) for j in range(3)]
        shade=0.75+0.25*((i*37)%7)/7
        d.polygon(pts,fill=tuple(int(c*shade) for c in col),outline=(60,60,60))
for g in np.arange(-0.4,0.4,0.05):
    x=(g-cu)*s+W/2; d.line([(x,0),(x,12)],fill=(0,0,0)); d.text((x+2,12),f"{g:.2f}",fill=(0,0,0))
    y=W/2-(g-cv)*s; d.line([(0,y),(12,y)],fill=(0,0,0)); d.text((14,y),f"{g:.2f}",fill=(0,0,0))
d.text((300,20),f"view {view}: horizontal axis {'zyx'[ax[0]] if False else ['x','y','z'][ax[0]]}, vertical {['x','y','z'][ax[1]]}",fill=(0,0,0))
img.save(out)
