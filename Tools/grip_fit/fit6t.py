"""fit6.py with the right distance to the metal (true6.TrueSDF) in place of fit.SDF; same arguments, fit6.py itself is unchanged:
  python _work/grip/fit6t.py <Remy|Swat> <R|L|L2|S> <guns> <iters> <threads>
The player's SAR-21 hands are the user's own: refused."""
import sys,runpy; sys.path.insert(0,'_work/grip')
import true6,fit,fit2,fit3
for m in (fit,fit2,fit3): m.SDF=true6.TrueSDF
if __name__=='__main__':
    assert not(sys.argv[1]=='Remy' and sys.argv[2] in('R','L') and 'sar21' in sys.argv[3].split(',')),'set by the user by hand'
    runpy.run_path('_work/grip/fit6.py',run_name='__main__')
