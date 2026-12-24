# hs.py pkl gun y0 y1 z0 z1 xmax [t]: side outline with the hand, plus numbers
import sys; sys.path.insert(0,'_work/grip')
from fit6 import *
from slice import draw
O=[]
for a in sys.argv[1:]:
    p,g,y0,y1,z0,z1,xm=a.split(','); d=pickle.load(open(f'_work/grip/out6/{p}.pkl','rb')); bd=p.replace('a_','').split('_')[0]; sd='R' if p.endswith('_R') else 'L'; h=Hand(bd,sd); r=d[1] if sd=='R' else d; v=r['v']
    F_=h.faces[(h.seg[h.faces]>=0).all(1)]; O.append(draw(g,*[float(q)/100 for q in (y0,y1,z0,z1)],float(xm)/1000,[(v,F_,(200,90,30))]))
    tip=(h.seg==5)&h.pad; print(p,'index pad',(v[tip].mean(0)*100).round(1),'little tip y',(v[h.seg==14][:,1].min()*100).round(1),(v[h.seg==14][:,1].max()*100).round(1),'middle tip y',(v[h.seg==8][:,1].min()*100).round(1),(v[h.seg==8][:,1].max()*100).round(1))
A=Image.new('RGB',(sum(i.width for i in O),max(i.height for i in O))); x=0
for i in O: A.paste(i,(x,0)); x+=i.width
A.save('_work/film/slice.jpg',quality=88)
