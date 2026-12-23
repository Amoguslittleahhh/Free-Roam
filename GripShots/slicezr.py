import sys, numpy as np
from PIL import Image, ImageDraw
scan, out = sys.argv[1], sys.argv[2]; zs=[float(a) for a in sys.argv[3:]]
V=[];groups={};cur=None
for ln in open(scan+'/scan.obj'):
    if ln.startswith('v '): V.append([float(a) for a in ln.split()[1:4]])
    elif ln.startswith('usemtl'): cur=ln.split()[1]; groups.setdefault(cur,[])
    elif ln.startswith('f '):
        idx=[int(t.split('/')[0])-1 for t in ln.split()[1:]]
        for k in range(1,len(idx)-1): groups[cur].append((idx[0],idx[k],idx[k+1]))
V=np.array(V)
print({m:(len(T), V[np.array(T).ravel()].min(0).round(3).tolist(), V[np.array(T).ravel()].max(0).round(3).tolist()) for m,T in groups.items()})
col={'artist_right':(0,0,0),'hand_right':(255,140,0),'hand_left':(30,144,255)}
L=V[np.array(groups[sys.argv[0] and 'hand_right']).ravel()]
S=9000; W=600
img=Image.new('RGB',(W*len(zs),W),'white'); d=ImageDraw.Draw(img)
for k,z0 in enumerate(zs):
    ox=k*W
    sel=L[np.abs(L[:,2]-z0)<0.02]; cx,cy=(sel[:,0].mean(),sel[:,1].mean()) if len(sel) else (L[:,0].mean(),L[:,1].mean())
    if k==0: c0=(cx,cy)
    cx,cy=c0
    d.text((ox+5,5),'z=%.3f'%z0,fill=(0,0,0))
    for m,T in groups.items():
        for a,b,c in T:
            p=V[[a,b,c]]; s=p[:,2]-z0
            if s.min()>0 or s.max()<0: continue
            pts=[]
            for i,j in((0,1),(1,2),(2,0)):
                if s[i]*s[j]<0:
                    u=s[i]/(s[i]-s[j]); pts.append(p[i]+u*(p[j]-p[i]))
            if len(pts)==2:
                f=lambda q:(ox+W/2+(q[0]-cx)*S, W/2-(q[1]-cy)*S)
                d.line([f(pts[0]),f(pts[1])],fill=col.get(m,(0,160,0)),width=2)
img.save(out)
