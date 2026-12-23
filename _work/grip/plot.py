# side silhouettes of every gun with a 1 cm / 5 cm grid, to read grip and forend positions
import json
from PIL import Image, ImageDraw
S=2000; out=Image.new('RGB',(2*1000,4*520),'white')
for k,n in enumerate(['glock17','mp5','sar21','m16a4','ak47','r870','awm','p90']):
    g=json.load(open(f'Assets/Resources/Guns/{n}.json'))
    im=Image.new('RGB',(1000,520),'white'); d=ImageDraw.Draw(im)
    z0,z1=g['bmin'][2],g['bmax'][2]; sc=min(960/(z1-z0),480/(g['bmax'][1]-g['bmin'][1]),2200)
    X=lambda z:20+(z-z0)*sc
    Y=lambda y:500-(y-g['bmin'][1])*sc
    for p in g['parts']:
        pv=p.get('pv') or [0,0,0]; v=p['v']; c=tuple(int(80+150*x) for x in p['c'])
        for i in range(0,len(v),9):
            d.polygon([(X(v[i+j*3+2]+pv[2]),Y(v[i+j*3+1]+pv[1])) for j in range(3)],fill=c,outline=(0,0,0) if False else None)
    import math
    z=math.ceil(z0/0.05)*0.05
    while z<z1: d.line([(X(z),0),(X(z),520)],fill=(255,0,0)); d.text((X(z)+1,1),f'{z:.2f}',fill=(255,0,0)); z+=0.05
    y=math.ceil(g['bmin'][1]/0.05)*0.05
    while y<g['bmax'][1]: d.line([(0,Y(y)),(1000,Y(y))],fill=(0,0,255)); d.text((1,Y(y)+1),f'{y:.2f}',fill=(0,0,255)); y+=0.05
    d.text((450,500),n,fill=(0,0,0)); out.paste(im,((k%2)*1000,(k//2)*520))
out.save('_work/grip/guns.png')
