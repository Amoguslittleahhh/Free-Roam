import sys, numpy as np
from PIL import Image, ImageDraw
scan, out, cz, cy = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4]); xs=[float(a) for a in sys.argv[5:]]
V=[];groups={};cur=None
for ln in open(scan+'/scan.obj'):
    if ln.startswith('v '): V.append([float(a) for a in ln.split()[1:4]])
    elif ln.startswith('usemtl'): cur=ln.split()[1]; groups.setdefault(cur,[])
    elif ln.startswith('f '):
        idx=[int(t.split('/')[0])-1 for t in ln.split()[1:]]
        for k in range(1,len(idx)-1): groups[cur].append((idx[0],idx[k],idx[k+1]))
V=np.array(V)
col={'artist_right':(0,0,0),'hand_right':(255,140,0),'hand_left':(30,144,255)}
S=5000; W=700
img=Image.new('RGB',(W*len(xs),W),'white'); d=ImageDraw.Draw(img)
for k,x0 in enumerate(xs):
    ox=k*W; d.text((ox+5,5),'x=%.4f  centre z %.3f y %.3f, 10mm grid'%(x0,cz,cy),fill=(0,0,0))
    for g in range(-7,8): d.line([(ox+W/2+g*0.01*S,0),(ox+W/2+g*0.01*S,W)],fill=(230,230,230)); d.line([(ox,W/2+g*0.01*S),(ox+W,W/2+g*0.01*S)],fill=(230,230,230))
    for m,T in groups.items():
        for a,b,c in T:
            p=V[[a,b,c]]; s=p[:,0]-x0
            if s.min()>0 or s.max()<0: continue
            pts=[]
            for i,j in((0,1),(1,2),(2,0)):
                if s[i]*s[j]<0:
                    u=s[i]/(s[i]-s[j]); pts.append(p[i]+u*(p[j]-p[i]))
            if len(pts)==2:
                f=lambda q:(ox+W/2+(q[2]-cz)*S, W/2-(q[1]-cy)*S)
                d.line([f(pts[0]),f(pts[1])],fill=col.get(m,(0,160,0)),width=2)
img.save(out)
