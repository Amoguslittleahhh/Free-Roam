import sys, numpy as np
from PIL import Image, ImageDraw
scan, out = sys.argv[1], sys.argv[2]; ys=[float(a) for a in sys.argv[3:]]
V=[];groups={};cur=None
for ln in open(scan+'/scan.obj'):
    if ln.startswith('v '): V.append([float(a) for a in ln.split()[1:4]])
    elif ln.startswith('usemtl'): cur=ln.split()[1]; groups.setdefault(cur,[])
    elif ln.startswith('f '):
        idx=[int(t.split('/')[0])-1 for t in ln.split()[1:]]
        for k in range(1,len(idx)-1): groups[cur].append((idx[0],idx[k],idx[k+1]))
V=np.array(V)
col={'artist_right':(0,0,0),'hand_right':(255,140,0),'hand_left':(30,144,255)}
cx,cz=-0.12,0.36; S=4200; W=420
img=Image.new('RGB',(W*len(ys),W),'white'); d=ImageDraw.Draw(img)
for k,y0 in enumerate(ys):
    ox=k*W
    d.text((ox+5,5),'y=%.3f'%y0,fill=(0,0,0))
    for m,T in groups.items():
        for a,b,c in T:
            p=V[[a,b,c]]; s=p[:,1]-y0
            if s.min()>0 or s.max()<0: continue
            pts=[]
            for i,j in((0,1),(1,2),(2,0)):
                if s[i]*s[j]<0:
                    u=s[i]/(s[i]-s[j]); pts.append(p[i]+u*(p[j]-p[i]))
            if len(pts)==2:
                f=lambda q:(ox+W/2+(q[0]-cx)*S, W/2-(q[2]-cz)*S)
                d.line([f(pts[0]),f(pts[1])],fill=col.get(m,(0,160,0)),width=2)
img.save(out)
