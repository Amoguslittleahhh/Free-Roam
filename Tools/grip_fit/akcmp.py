# akcmp.py <pkl..>: as akpath.py, for the stance of 2026-12-23 and for calmer ones (tip, length drawn out, rifle raised)
import sys; sys.path.insert(0,'_work/grip')
import akpath as A; from akpath import *
UP=np.array([.36,.9,.24]); S0=A.SG.copy()
for q in sys.argv[1:]:
    d=pickle.load(open(q,'rb')); d=d if isinstance(d,dict) else d[1]; h=Hand('Swat' if 'Swat' in q else 'Remy','L'); print(q,'pen %.1f'%d['pen'],'f.mag %.0f'%math.degrees(math.acos((d['R']@h.f)@u(0,-1,.55))),'thumb end',d['v'][(h.seg==2)&h.pad].mean(0).round(3),'belt %.0f/%.0f'%bend(h,d,BELT)[:2])
    for tip,ln,up in((-28,.15,0),(-14,.08,0),(-14,.08,.04),(-14,.08,.08),(-10,.07,.04)): A.SG=S0-UP*up; print('   tip %d len %.2f up %.2f '%(tip,ln,up),'  '.join('%.0f/%.0f'%bend(h,d,seen(k,tip,ln))[:2] for k in(0,.42,.7,1)))
    A.SG=S0
