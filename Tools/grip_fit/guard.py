import sys; sys.path.insert(0,'_work/grip'); import numpy as np
from PIL import Image, ImageDraw
import fit3; from fit3 import *
gs=['m16a4','mp5','awm','ak47','r870','glock17','p90','sar21']; S=3200; W=560; O=Image.new('RGB',(W*4,W*2),'white')
for n,g in enumerate(gs):
    T=gun_tris(g); t=RC[g]['trig']; cy,cz=t[1]-.03,t[2]-.03; I=Image.new('RGB',(W,W),'white'); d=ImageDraw.Draw(I); o=np.argsort(-T.mean(1)[:,0])
    for i in o:
        q=T[i]; 
        if abs(q[:,2]-cz).min()>.12 or abs(q[:,1]-cy).min()>.12: continue
        nn=np.cross(q[1]-q[0],q[2]-q[0]); nn=nn/(np.linalg.norm(nn)+1e-12); b=int(110+110*abs(nn[0])); d.polygon([(W/2-(a[2]-cz)*S,W/2-(a[1]-cy)*S) for a in q],fill=(b,b,b+10))
    for k in range(-9,10):
        z=round(cz,2)+k*.01; X=W/2-(z-cz)*S; d.line([(X,0),(X,W)],fill=(255,190,190)); d.text((X+1,2+10*(k%2)),'%.2f'%z,fill=(200,0,0)); y=round(cy,2)+k*.01; Y=W/2-(y-cy)*S; d.line([(0,Y),(W,Y)],fill=(190,190,255)); d.text((2,Y),'%.2f'%y,fill=(0,0,200))
    d.ellipse([W/2-(t[2]-cz)*S-4,W/2-(t[1]-cy)*S-4,W/2-(t[2]-cz)*S+4,W/2-(t[1]-cy)*S+4],fill=(255,0,0)); d.text((200,30),g+' trig '+str(t)+' web '+str(RC[g]['web']),fill=(0,0,0)); O.paste(I,((n%4)*W,(n//4)*W))
O.save('_work/grip/guards.png'); 
