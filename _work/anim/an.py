import math, sys
D = [[float(x) for x in l.split()[:19]] for l in open('_work/anim/trace.txt').read().strip().splitlines()[1:]]
D = D[15:]  # skip the acceleration
sp = sum(math.hypot(r[3], r[4]) for r in D) / len(D)
print(sys.argv[1] if len(sys.argv) > 1 else '', 'frames', len(D), 'speed %.2f' % sp, 'rate %.2f' % (sum(r[5] for r in D) / len(D)), 'velz %.2f' % (sum(r[6] for r in D) / len(D)))
out = []
for n, i in zip(['heelL', 'heelR', 'toeL', 'toeR'], [7, 10, 13, 16]):
    ymin = min(r[i + 1] for r in D); s = []
    for k in range(1, len(D)):
        if D[k][i + 1] < ymin + 0.02 and D[k - 1][i + 1] < ymin + 0.02:
            s.append(math.hypot(D[k][i] - D[k - 1][i], D[k][i + 2] - D[k - 1][i + 2]) / (D[k][0] - D[k - 1][0]))
    s.sort(); out.append('%s n=%d med=%.3f' % (n, len(s), s[len(s) // 2] if s else -1))
print('  ', ' | '.join(out))
