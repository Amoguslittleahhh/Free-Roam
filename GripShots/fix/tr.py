import re,sys
L=[l for l in open(sys.argv[1]) if ' R hand' in l]
t0=float(L[0].split()[0]); n=0
for l in L:
    t=float(l.split()[0])-t0
    m=re.search(r' R (.*?) L (.*?) \| fixR',l); R,Lh=m.group(1),m.group(2)
    def bad(s):
        h=float(re.search(r'hand ([\d.]+)',s).group(1)); a=float(re.search(r'arm ([\d.]+)',s).group(1)); b=float(re.search(r'body ([\d.-]+)',s).group(1)); return h>0.3 or a>0.3 or b>0.3
    if bad(R) or bad(Lh): n+=1; print('%.1f R %s || L %s'%(t,R if bad(R) else 'ok',Lh if bad(Lh) else 'ok'))
print('%d samples, %d with a reading'%(len(L),n))
