"""where the Glock's support hand goes into the firing hand: hh6.py <folder> <body>"""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
d,b=sys.argv[1:3]; q=pickle.load(open(f'_work/grip/{d}/{b}_glock17_R.pkl','rb')); r=pickle.load(open(f'_work/grip/{d}/{b}_glock17_L.pkl','rb')); h,hr=hand(b,'L'),hand(b,'R'); P,p=skin(h,r['v'])
for x in q:
    m=measure([(soup(hr,x['v']),P)])[0]; m[p==-2]=99; v=x['v'][hr.seg>-2]; sg=hr.seg[hr.seg>-2]
    for i in np.argsort(m)[:8]: k=np.argmin(((v-P[i])**2).sum(1)); print('%.1f'%m[i],'L',p[i],'-> R',sg[k],P[i].round(3))
