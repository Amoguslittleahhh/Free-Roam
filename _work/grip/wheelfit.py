import numpy as np, json
from PIL import Image, ImageDraw
seats={"HondaE":(-.37,.55,-.25),"Camry":(-.37,.50,-.35),"Accent":(-.36,.52,-.35),"Prius":(-.37,.52,-.40),"Fortuner":(.40,.72,-.25),"Porsche930":(-.36,.42,-.55),"Vellfire":(.42,.75,.15)}
def ray(T,o,d):
    a,b,c=T[:,0],T[:,1],T[:,2]; e1=b-a; e2=c-a; p=np.cross(d,e2); det=(e1*p).sum(1); ok=abs(det)>1e-12; inv=np.where(ok,1/np.where(ok,det,1),0)
    s=o-a; u=(s*p).sum(1)*inv; q=np.cross(s,e1); v=(q*d).sum(1)*inv; t=(e2*q).sum(1)*inv; h=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-4); return np.sort(t[h])
res={}; rng=np.random.default_rng(0)
out=Image.new('RGB',(7*420,1100),'white')
for k,(n,s) in enumerate(seats.items()):
    s=np.array(s); a=np.fromfile(f'_work/grip/d/car_{n}.bin','<f4').reshape(-1,10); T=a[:,1:].reshape(-1,3,3)-s; c=T.reshape(-1,3) if len(T)<30000 else T.mean(1)
    # search circles: centre near x=0, plane tilted back 5..40 deg, radius .16-.2; score = angular coverage of points within 12 mm of the circle
    P=c[(c[:,2]>.35)&(c[:,1]>.02)&(c[:,1]<.7)]; P=P[rng.permutation(len(P))[:25000]]
    best=(-1,)
    def score(cx,cy,cz,tilt,r,tol=.012):
        nrm=np.array([0,np.sin(tilt),-np.cos(tilt)]); up=np.array([0,np.cos(tilt),np.sin(tilt)])   # wheel faces the driver (-z) and up
        q=P-np.array([cx,cy,cz]); h=q@nrm; u=q[:,0]; v=q@up; rr=np.hypot(u,v); d=np.hypot(rr-r,h); m=d<tol
        ang=((np.arctan2(v[m],u[m])/(2*np.pi)+.5)*48).astype(int)%48; cnt=np.bincount(ang,minlength=48); near=((rr<r*.93)&(rr>r*.75)&(abs(h)<.01)); 
        return (cnt>0).sum()+ .2*np.minimum(cnt,5).mean()-0.002*0
    for it in range(6000):
        q=(rng.uniform(-.05,.05),rng.uniform(.12,.55),rng.uniform(.4,1.15),np.radians(rng.uniform(5,40)),rng.uniform(.165,.2)); sc=score(*q,tol=.02)
        if sc>best[0]: best=(sc,q)
    q=np.array(best[1]); sc=score(*q); sg=np.array([.02,.03,.03,.1,.01])
    for it in range(4000):
        if it%1000==999: sg*=.45
        w=q+rng.normal(size=5)*sg
        if not .155<w[4]<.21: continue
        s2=score(*w)
        if s2>sc: sc,q=s2,w
    # rim tube radius: how far around the circle's centre line the surface points sit (median)
    cx,cy,cz,tilt,r=q; nrm=np.array([0,np.sin(tilt),-np.cos(tilt)]); up=np.array([0,np.cos(tilt),np.sin(tilt)]); g=P-np.array([cx,cy,cz]); h=g@nrm; rr=np.hypot(g[:,0],g@up)
    for _ in range(12):
        m=(np.hypot(rr-r,h)<.028); r=.5*(np.percentile(rr[m],3)+np.percentile(rr[m],97)); dh=.5*(np.percentile(h[m],3)+np.percentile(h[m],97)); h=h-dh*.5; cy+=nrm[1]*dh*.5; cz+=nrm[2]*dh*.5
    m=np.hypot(rr-r,h)<.028; tube=np.median(np.hypot(rr-r,h)[m])
    back=[ray(T,np.array([x,y,.32]),np.array([0,0,-1.])) for y in (.2,.3) for x in (0,.04)]; cush=[ray(T,np.array([x,.42,z]),np.array([0,-1.,0])) for z in (.2,.3) for x in (0,.04)]
    B=[.32-b[0] for b in back if len(b)]; C=[.42-b[0] for b in cush if len(b)]
    res[n]=dict(c=[float(cx+s[0]),float(cy+s[1]),float(cz+s[2])],tilt=float(np.degrees(tilt)),r=float(r),tube=float(tube),back=[float(b+s[2]) for b in B],cush=[float(b+s[1]) for b in C])
    print(n,'cov %.1f'%sc,'rel centre',np.round([cx,cy,cz],3),'tilt %.0f r %.3f tube %.4f'%(np.degrees(tilt),r,tube),'back rel z',np.round(B,3),'cushion rel y',np.round(C,3))
    im=Image.new('RGB',(420,1100),'white'); d=ImageDraw.Draw(im); X=T.mean(1); X=X[abs(X[:,0])<.36]
    for i in range(0,len(X),max(1,len(X)//50000)):
        x,y,z=X[i]; d.point((210+x*500,470-y*500),fill=(120,120,120)); 
        if abs(x)<.2: d.point((110+z*220,900-y*220),fill=(120,120,120))
    for t in np.linspace(0,2*np.pi,90):
        p=np.array([cx,cy,cz])+np.array([1,0,0])*r*np.cos(t)+up*r*np.sin(t); d.ellipse((210+p[0]*500-1,470-p[1]*500-1,210+p[0]*500+1,470-p[1]*500+1),fill=(255,0,0)); d.ellipse((110+p[2]*220-1,900-p[1]*220-1,110+p[2]*220+1,900-p[1]*220+1),fill=(255,0,0))
    d.ellipse((106,896,114,904),outline=(0,0,255)); 
    if B: x=110+np.median(B)*220; d.line((x,780,x,890),fill=(0,160,0))
    if C: y=900-np.median(C)*220; d.line((120,y,220,y),fill=(0,160,0))
    d.text((5,5),n,fill=(0,0,0)); out.paste(im,(k*420,0))
out.save('_work/grip/wheels.png'); json.dump(res,open('_work/grip/wheels.json','w'),indent=1)
