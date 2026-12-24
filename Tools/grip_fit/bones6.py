"""the officer's fingers as round as they are, against the metal (true6 checks only his loose points): bones6.py <folder> names.."""
import sys; sys.path.insert(0,'_work/grip')
from relax6 import *
os.environ['DIR']='_work/grip/'+sys.argv[1]
for n in sys.argv[2:]:
    for lab,s,r,w in holds(n): print('%-22s'%lab,bones_in(n,hand(n.split('_')[0],s),r,w))
