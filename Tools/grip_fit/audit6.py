"""every hold in keep_r6 against its successor in out6: fields agree with each other, skin in metal before and after, fresh pictures"""
import sys,glob; sys.path.insert(0,'_work/grip')
from relax6 import *
import shutil
N=[os.path.basename(f)[:-4] for f in sorted(glob.glob('_work/grip/keep_r6/*.pkl'))]; N=[n for n in N if n not in('Remy_sar21_L','Remy_sar21_R')]; t=lambda a:torch.tensor(np.asarray(a,float),dtype=F)[None]; bad=0
for n in N:
    H=holds(n); h=hand(n.split('_')[0],H[0][1])
    for lab,s,r,w in H:
        v=h.pose(t(r['pos']),t(r['R']),t(r['ang'])*D2R,t(r['sp'])*D2R,t(r['cmc'])*D2R)[0].numpy(); e1=abs(v-r['v']).max()*1000; e2=max(abs(h.lr[k][0].numpy()-r['fing'][k]).max() for k in range(15)); e3=abs(h.J[0].numpy()-r['J']).max()*1000; o=abs(r['R']@r['R'].T-np.eye(3)).max()
        if max(e1,e3)>.05 or e2>1e-3 or o>1e-4: bad+=1; print('MISMATCH',lab,e1,e2,e3,o)
    if len(H)==2 and (abs(H[0][2]['pos']-H[1][2]['pos']).max()>1e-6 or abs(H[0][2]['R']-H[1][2]['R']).max()>1e-5 or abs(np.delete(H[0][2]['ang'],[3,4,5])-np.delete(H[1][2]['ang'],[3,4,5])).max()>1e-3): bad+=1; print('two hands',n)
print(len(N),'files, fields that disagree:',bad)
if 'pics' in sys.argv:
    for n in N:
        H=holds(n); h=hand(n.split('_')[0],H[0][1]); T=metal(H[0][3]); col=(150,190,225) if H[0][1]=='L' else (225,170,135); o=[]
        if n.endswith('glock17_L'): q=pickle.load(open(f'_work/grip/out6/{n[:-1]}R.pkl','rb'))[0]; o=[(q['v'],hand(n[:4],'R').faces,(225,170,135))]
        for i,(lab,s,r,w) in enumerate(H):
            m=n if i==0 else n[:-1]+'T'
            if i and not os.path.exists(f'_work/grip/keep_r6/{m}.png'): shutil.copy2(f'_work/grip/out6/{m}.png','_work/grip/keep_r6/')
            pic([gm(T)]+o+[(r['v'],h.faces,col)],r,h,m,half=.095 if len(H)==2 else .105)
