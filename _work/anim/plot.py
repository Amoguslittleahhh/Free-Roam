import json,sys
from PIL import Image,ImageDraw
d=json.load(open(sys.argv[1])); names=['Idle','Walk','Jog','Sprint','Drive','Rifle','Pistol']
E=[(0,1),(1,2),(2,3),(3,4),(0,5),(5,6),(6,7),(7,8),(0,9),(9,10),(10,11),(11,12),(2,13),(13,14),(14,15),(2,16),(16,17),(17,18)]
S=110; W=160; H=230
for k in ['1','2','3']:
    fr=d[k]['f']; im=Image.new('RGB',(W*8,H*2),(235,235,235)); dr=ImageDraw.Draw(im)
    for i in range(8):
        f=fr[i*3]
        for row,(a,b) in enumerate([(2,1),(0,1)]):
            ox=i*W+W//2; oy=row*H+H-15
            dr.line([(i*W,oy),(i*W+W,oy)],fill=(0,150,0))
            for e in E:
                c=(220,0,0) if e[1] in(5,6,7,8) else ((0,0,220) if e[1] in (9,10,11,12) else (0,0,0))
                p=f[e[0]];q=f[e[1]]
                dr.line([(ox+p[a]*S,oy-p[b]*S),(ox+q[a]*S,oy-q[b]*S)],fill=c,width=3)
    dr.text((5,5),names[int(k)]+' side (top) / front (bottom); red=left leg',fill=(0,0,0))
    im.save(sys.argv[2]+'/'+names[int(k)]+'.png')
