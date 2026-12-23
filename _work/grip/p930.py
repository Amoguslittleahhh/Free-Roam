import numpy as np
from PIL import Image, ImageDraw
out=Image.new('RGB',(2000,1000),'white')
for k,(n,s) in enumerate({"Porsche930":(-.36,.42,-.55),"Fortuner":(.40,.72,-.25)}.items()):
    a=np.fromfile(f'_work/grip/d/car_{n}.bin','<f4').reshape(-1,10); T=a[:,1:].reshape(-1,3,3)-np.array(s); im=Image.new('RGB',(1000,1000),'white'); d=ImageDraw.Draw(im)
    for t in T:
        c=t.mean(0)
        if abs(c[0])>.33 or c[1]<-.2 or c[1]>.8: continue
        if .45<c[2]<1.1: d.polygon([(250+p[0]*700,600-p[1]*700) for p in t],outline=(int(255*min(1,max(0,(c[2]-.45)/.65))),60,60))
        if abs(c[0])<.15: d.polygon([(560+p[2]*320,600-p[1]*320) for p in t],outline=(60,60,60))
    for z in np.arange(-.2,1.3,.1): d.line((560+z*320,300,560+z*320,700),fill=(200,200,255)); d.text((560+z*320,700),f'{z:.1f}',fill=(0,0,255))
    for y in np.arange(-.2,.8,.1): d.line((0,600-y*700,500,600-y*700),fill=(200,200,255)); d.text((0,600-y*700),f'{y:.1f}',fill=(0,0,255)); d.line((500,600-y*320,1000,600-y*320),fill=(200,255,200)); d.text((975,600-y*320),f'{y:.1f}',fill=(0,120,0))
    out.paste(im,(k*1000,0))
out.save('_work/grip/p930.png')
