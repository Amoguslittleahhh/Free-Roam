"""which finger goes into which: python _work/grip/fing6.py <out6|out6_new> names..   (points of A inside the skin of B, mm, joint 0 base 1 middle 2 tip)"""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
def pairs(h,v,lim=1.):
    m=measure([(T,p) for p,T in cross(h,v)]); o=[]
    for f in range(5):
        s=h.seg[(h.seg>=0)&(h.seg//3!=f)]; x=m[f]
        for a in range(5):
            for j in range(3):
                y=x[s==a*3+j]
                if len(y) and y.min()<-lim: o.append((round(-float(y.min()),1),int((y<-lim).sum()),f"{'TIMRL'[a]}{j} in {'TIMRL'[f]}"))
    return sorted(o)[::-1]
if __name__=='__main__':
    os.environ['DIR']='_work/grip/'+sys.argv[1]
    for n in sys.argv[2:]:
        for lab,s,r,w in holds(n): print(sys.argv[1],lab,pairs(hand(n.split('_')[0],s),r['v']))
