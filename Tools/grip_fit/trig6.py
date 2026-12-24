def trigger(h,g,r,s,it=420):
    """the firing finger alone bends onto the trigger (the rest of the hand stays): it slides down off the receiver, in through the guard from the right, and lies with its pad on the blade"""
    c=RC[g]; tg=TG.get(g,c['trig']); t=torch.tensor(np.array(tg,float)+np.array([.004,0,.0085]),dtype=F); R=torch.tensor(r['R'],dtype=F)[None]; P=torch.tensor(r['pos'],dtype=F)[None]; a0=torch.tensor(r['ang'],dtype=F)*D2R; sp0=torch.tensor(r['sp'],dtype=F)*D2R; cm=torch.tensor(r['cmc'],dtype=F)[None]*D2R
    tseg=(seg_:=torch.tensor(h.seg)==5).nonzero()[:,0]
    x=torch.tensor([[a,b,c_,d] for a,b,c_ in((25.,45.,20.),(5.,40.,20.),(-6.,55.,25.),(40.,25.,12.),(-10.,80.,40.),(20.,70.,35.)) for d in(-24.,-8.,8.,24.)])*D2R; B=len(x); x.requires_grad_(True); opt=torch.optim.Adam([x],lr=.02); seg=torch.tensor(h.seg); m=((seg>=3)&(seg<=5)).nonzero()[:,0]; tip=((seg==5)&torch.tensor(h.pad)).nonzero()[:,0]
    sb=float(r['sp'][0]); lo=torch.tensor([-15.,0,0,max(-30.,sb-24)])*D2R; hi=torch.tensor([80.,95.,65.,min(30.,sb+24)])*D2R
    def pose(y): n=len(y); a=a0.repeat(n,1).clone(); a=torch.cat([a[:,:3],y[:,:3],a[:,6:]],1); q=torch.cat([y[:,3:4],sp0[1:].repeat(n,1)],1); return h.pose(P.repeat(n,1),R.repeat(n,1,1),a,q,cm.repeat(n,1))
    for i in range(it):
        opt.zero_grad(); y=torch.minimum(torch.maximum(x,lo),hi); v=pose(y); sd=s(v[:,m])*1000; d=(v[:,tip].mean(1)-t)*1000; L=(d**2).sum(1).add(1e-6).sqrt()+(.0+3.*max(0.,i/it-.25))*(torch.relu(-sd-.8)**2).sum(1)/4+9.*(y[:,2]-.5*y[:,1])**2+1.0*y[:,3]**2+.06*torch.relu((v[:,tseg,2].max(1)[0]-t[2])*1000-9.)**2; L.sum().backward(); opt.step()
        if i==int(it*.75): opt.param_groups[0]['lr']=.006
    with torch.no_grad():
        y=torch.minimum(torch.maximum(x,lo),hi); v=pose(y); sd=s(v[:,m])*1000; d=(v[:,tip].mean(1)-t).norm(dim=1)*1000; b=int((d+4*torch.relu(-sd.min(1)[0]-1.5)).argmin()); v=pose(y[b:b+1]); o=dict(r); o['fing']=[h.lr[k][0].numpy() for k in range(15)]; o['v']=v[0].numpy(); o['pen']=float(-sd[b].min()); o['npen']=int((sd[b]<-1.5).sum()); o['miss']=float(d[b]); o['wrist']=-1; o['ta']=(y[b]/D2R).numpy().round().tolist()
    return o
