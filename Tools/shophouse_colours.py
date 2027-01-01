# The flat picture of the shophouse (Resources/Props/Shophouse/Shophouse_far.png) in the other colours of PropInstancer's liveries, without the shop names.
# python Tools/shophouse_colours.py
import numpy as np
from PIL import Image
D='Assets/Resources/Props/Shophouse/'
# sRGB colours of wall, trim, shutters, the same as in PropInstancer.Liveries
SETS=[((226,196,128),(238,232,216),(74,110,96)),((214,152,140),(240,232,220),(86,70,58)),((162,186,150),(236,232,214),(120,58,44)),((232,226,210),(196,204,206),(58,92,128)),((204,170,186),(244,240,236),(60,64,72)),((146,170,172),(224,216,206),(70,92,96))]
WALL=np.array((146,170,172.)); TRIM=np.array((196,181,180.))
lin=lambda c:np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4); srgb=lambda c:np.where(c<=0.0031308,c*12.92,1.055*np.clip(c,0,None)**(1/2.4)-0.055)
im=np.asarray(Image.open(D+'Shophouse_far.png')).astype(float); rgb=im[...,:3].copy(); a=im[...,3]
# no names: the letters on the wall, on the board and on the glass
yy,xx=np.mgrid[0:1024,0:2048]
def fill(x0,y0,x1,y1,c): rgb[y0:y1,x0:x1]=c
fill(40,786,106,852,rgb[775:783,45:100].mean((0,1))); fill(50,884,222,904,(226,226,226)); fill(112,926,206,966,(150,150,150))
r,g,b=rgb[...,0],rgb[...,1],rgb[...,2]; mx=rgb.max(2); wall=(b-r>mx*0.06)&(mx>40); warm=(r-b>mx*0.03)&(r-b<mx*0.22)&(mx>70)&(r-g<mx*0.16); front=(xx<272)
shut=warm&((xx>112)&(xx<162)&(yy>775)&(yy<864)|(xx>848)&(xx<902)&(yy>768)&(yy<834)|(xx>1416)&(xx<1467)&(yy>768)&(yy<834)|(xx>1534)&(xx<1573)&(yy>927)&(yy<983)|(xx>1620)&(xx<1665)&(yy>927)&(yy<983))
for i,(w,t,s) in enumerate(SETS):
    o=lin(rgb/255)
    for m,f,c in ((wall,WALL,w),(warm&~shut,TRIM,t),(shut,TRIM,s)): o[m]*=lin(np.array(c)/255.)/lin(f/255)
    al=(a/255.)[...,None]; h=lambda z:z.reshape(512,2,1024,2,-1).mean((1,3)); A=h(al); C=h(o*al)/np.maximum(A,1e-4)   # halved without pulling in the black around it
    q=np.dstack((np.clip(srgb(C)*255,0,255),A[...,0]*255)).astype(np.uint8); Image.fromarray(q).save(D+'Shophouse_far_%d.png'%(i+1))
W=Image.new('RGB',(1380,460*3))
for i in range(6): W.paste(Image.open(D+'Shophouse_far_%d.png'%(i+1)).convert('RGB').crop((0,280,460,512)).resize((690,348)),((i%2)*690,(i//2)*348))
W.save('_work/look/shfar.jpg')
