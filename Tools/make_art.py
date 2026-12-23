# Makes the tileable noise map (R soft fbm, G cracks, B blotches, A fine grain) and the shop-sign atlas (4 x 8 made-up shops, white text on black).
import numpy as np
from PIL import Image, ImageDraw, ImageFont
rng=np.random.default_rng(7); S=512
def value(f,seed):
    g=np.random.default_rng(seed).random((f,f)); x=np.arange(S)*f/S; i=x.astype(int); t=x-i; t=t*t*t*(t*(t*6-15)+10); a=g[np.ix_(i,i)]; b=g[np.ix_(i,(i+1)%f)]; c=g[np.ix_((i+1)%f,i)]; d=g[np.ix_((i+1)%f,(i+1)%f)]; u,v=t[None,:],t[:,None]; return (a*(1-u)+b*u)*(1-v)+(c*(1-u)+d*u)*v
def fbm(f,o,seed): 
    r=sum(value(f*2**k,seed+k)*.5**k for k in range(o)); return (r-r.min())/(r.max()-r.min())
def eq(a): # flat histogram so thresholds in the shaders mean area fractions
    o=np.argsort(np.argsort(a.ravel())); return (o/o.max()).reshape(a.shape)
yy,xx=np.mgrid[0:S,0:S]/S
wx=(xx+.05*(fbm(6,3,50)-.5))%1; wy=(yy+.05*(fbm(6,3,60)-.5))%1; P=rng.random((26,2)); d=[]
for p in P: a=np.abs(wx-p[0]); b=np.abs(wy-p[1]); d.append(np.hypot(np.minimum(a,1-a),np.minimum(b,1-b)))
d=np.sort(np.array(d),0); crack=np.clip(1-(d[1]-d[0])/.0075,0,1)*(.4+.6*fbm(8,3,70))
Image.fromarray((np.stack([eq(fbm(4,6,1)),crack,eq(fbm(7,4,20)),eq(fbm(64,3,30))],-1)*255).astype(np.uint8)).save('Assets/Resources/Art/noise.png')
names="KOPI CORNER|LUCKY MART|SUNRISE BAKERY|TAN'S TAILOR|NOODLE HOUSE|CITY OPTICS|GOLDEN WOK|BLOOM FLORIST|QUICK PRINT|HARBOUR BOOKS|PET PALS|SMILE DENTAL|FRESH FRUITS|BYTE REPAIRS|JADE TEA ROOM|HAIR STUDIO 8|PLAZA PHARMACY|OCEAN SEAFOOD|SPIN LAUNDRY|TOY BOX|RAMEN ALLEY|KEY & LOCK|IRON GYM|MELODY MUSIC|SATAY KING|BIKE WORKS|LITTLE CLINIC|GREEN GROCER|NIGHT OWL CAFE|MONEY CHANGER|HOME & HARDWARE|CURRY LEAF".split('|')
F=['arialbd.ttf','georgiab.ttf','trebucbd.ttf','impact.ttf','verdanab.ttf','segoeuib.ttf']
W,H=512,128; A=Image.new('L',(W*4,H*8),0); D=ImageDraw.Draw(A)
for i,n in enumerate(names):
    x,y=(i%4)*W,(i//4)*H; z=84
    while True:
        f=ImageFont.truetype('C:/Windows/Fonts/'+F[i%len(F)],z); b=D.textbbox((0,0),n,font=f)
        if b[2]-b[0]<W-60 and b[3]-b[1]<H-44: break
        z-=2
    D.text((x+(W-(b[2]-b[0]))/2-b[0],y+(H-(b[3]-b[1]))/2-b[1]),n,font=f,fill=255)
    if i%3==0: D.rectangle((x+14,y+12,x+W-15,y+H-13),outline=200,width=3)
A.save('Assets/Resources/Art/signs.png')
