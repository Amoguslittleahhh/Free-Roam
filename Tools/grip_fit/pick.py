# keeps, for every hold, the better of the last two rounds (out2 against keep); lists what is still deeper than 2 mm and where
import sys; sys.path.insert(0,'_work/grip')
from fit import *; import pickle,glob,shutil
NM=['thumb','index','middle','ring','little']
def sc(r): return max(0,r['pen']-1.0)*4+sum(max(0,abs(v)-7)*.25 for v in r['gaps'].values())+max(0,r['wrist']-50)/5+r.get('miss',0)/4
H={}
for f in sorted(glob.glob('_work/grip/out2/*.pkl')):
    k='_work/grip/keep/'+os.path.basename(f); a=pickle.load(open(f,'rb'))
    if os.path.exists(k):
        b=pickle.load(open(k,'rb')); ch=[]
        if 'r' in a:
            if sc(b['r'])<sc(a['r'])-.01 and 'ak47.mag' not in f and 'awm.mag' not in f: a=b; ch.append('')
        else:
            if sc(b['R'])+sc(b['T'])<sc(a['R'])+sc(a['T'])-.01: a['R'],a['T']=b['R'],b['T']; ch.append('R')   # the trigger finger belongs to its hand
            if sc(b['L'])<sc(a['L'])-.01 and 'glock17' not in f: a['L']=b['L']; ch.append('L')
        if ch: pickle.dump(a,open(f,'wb')); print('kept older',os.path.basename(f),ch)
    body=os.path.basename(f).split('_')[0]
    for n,r,side in ([('',a['r'],a['side'])] if 'r' in a else [(x,a[x],'L' if x=='L' else 'R') for x in 'RLT']):
        if r['pen']>2.0:
            key=body+side
            if key not in H: H[key]=Hand(body,side)
            h=H[key]; m=r['sd']<-1.5; seg=h.seg[m] if len(r['sd'])==h.N else []; print('  deep',os.path.basename(f)[:-4],n,'%.1f mm'%r['pen'],{(NM[s//3]+str(s%3) if s>=0 else 'palm'):int((seg==s).sum()) for s in set(seg)})
