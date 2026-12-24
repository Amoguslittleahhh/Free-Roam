"""press6/<name>.pkl gets its resting forefinger back (from the hold in keep_r7, straight), then fin6 lays it on the receiver.  rest6.py names.."""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
for n in sys.argv[1:]:
    d=pickle.load(open(f'_work/grip/press6/{n}.pkl','rb')); old=pickle.load(open(f'_work/grip/keep_r7/{n}.pkl','rb'))[0]; h=hand(n[:4],'R'); t=lambda a:torch.tensor(np.asarray(a,float),dtype=F)[None]; r=dict(d[1]); A=r['ang'].copy(); S=r['sp'].copy(); A[3:6]=0; S[0]=angles(h,old['fing'])[1][0]
    v=h.pose(t(r['pos']),t(r['R']),t(A)*D2R,t(S)*D2R,t(r['cmc'])*D2R)[0]; o=dict(old); o.update({k:r[k] for k in('pos','R','cmc')},ang=A,sp=S,v=v.numpy().copy(),J=h.J[0].numpy().copy(),fing=[h.lr[k][0].numpy().copy() for k in range(15)]); pickle.dump((o,d[1]),open(f'_work/grip/press6/{n}.pkl','wb'))
