import numpy as np
from PIL import Image, ImageDraw
seats={"HondaE":(-.37,.55,-.25),"Camry":(-.37,.50,-.35),"Accent":(-.36,.52,-.35),"Prius":(-.37,.52,-.40),"Fortuner":(.40,.72,-.25),"Porsche930":(-.36,.42,-.55),"Vellfire":(.42,.75,.15)}
out=Image.new('RGB',(7*420,900),'white'); rng=np.random.default_rng(1)
for k,(n,s) in enumerate(seats.items()):
    a=np.fromfile(f'_work/grip/d/car_{n}.bin','<f4').reshape(-1,10); mat=a[:,0].astype(int); T=a[:,1:].reshape(-1,3,3); c=T.mean(1)-np.array(s)
    im=Image.new('RGB',(420,900),'white'); d=ImageDraw.Draw(im)
    pal=rng.integers(0,220,(64,3))
    for i in range(0,len(c),max(1,len(c)//60000)):
        x,y,z=c[i]; col=tuple(int(q) for q in pal[mat[i]])
        d.point((210+x*600,440-y*560),fill=col); d.point((20+z*420,890-y*560),fill=col)
    d.text((5,5),n+str(len(c)),fill=(0,0,0)); out.paste(im,(k*420,0))
out.save('_work/grip/wheels.png')
