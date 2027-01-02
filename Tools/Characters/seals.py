"""Six wax seals of the story (block 58): a relief in red wax, lit from the upper left. Only numpy.
blender -b --factory-startup -P seals.py   (writes out/seals/Seal_0..5.png and a sheet to Checks/Shots/v-seals.png).   [ПРОПОЗИЦІЯ] The signs are ours."""
import numpy as np, zlib, struct, os, math
N=768; OUT='D:/CONCLUSION/Tools/Characters/out/seals/'; os.makedirs(OUT,exist_ok=True)
y,x=np.mgrid[1:-1:N*1j,-1:1:N*1j]*1.; x=x*1.; 
def png(path,a):
    h,w,_=a.shape; raw=b''.join(b'\0'+a[i].tobytes() for i in range(h)); c=lambda t,d:struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+c(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+c(b'IDAT',zlib.compress(raw,9))+c(b'IEND',b''))
mn=lambda *a:np.minimum.reduce(a); mx=lambda *a:np.maximum.reduce(a)
def box(cx,cy,w,h,a=0,r=.02):
    c,s=math.cos(math.radians(a)),math.sin(math.radians(a)); u,v=(x-cx)*c+(y-cy)*s,-(x-cx)*s+(y-cy)*c; qx,qy=abs(u)-w+r,abs(v)-h+r
    return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
circ=lambda cx,cy,r:np.hypot(x-cx,y-cy)-r
def seg(ax,ay,bx,by,r0,r1=None):
    r1=r0 if r1 is None else r1; dx,dy=bx-ax,by-ay; t=np.clip(((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy),0,1); return np.hypot(x-ax-t*dx,y-ay-t*dy)-(r0+(r1-r0)*t)
def path(ps,r0,r1=None):
    n=len(ps)-1; r1=r0 if r1 is None else r1; return mn(*[seg(*ps[i],*ps[i+1],r0+(r1-r0)*i/n,r0+(r1-r0)*(i+1)/n) for i in range(n)])
arcp=lambda cx,cy,r,a,b,n=18:[(cx+r*math.cos(math.radians(a+(b-a)*i/n)),cy+r*math.sin(math.radians(a+(b-a)*i/n))) for i in range(n+1)]
def house():
    roof=mx(y-.44+.0*x+abs(x)*.80-.0,-(y+.02)) ; roof=mx((y-.46+abs(x)*.82)/1.29,-(y-.04)); body=box(0,-.20,.34,.25); body=mx(body,-box(0,-.29,.085,.17),-box(-.20,-.12,.055,.055),-box(.20,-.12,.055,.055))
    return mn(mx(roof,abs(x)-.50),body,box(.26,.34,.05,.13))
def road():
    h=path(arcp(0,.02,.34,-58,238),.095); nails=mn(*[circ(.34*math.cos(math.radians(a)),.02+.34*math.sin(math.radians(a)),.030) for a in(-30,0,32,148,180,210)]); ends=mn(box(.20,-.31,.10,.05,25),box(-.20,-.31,.10,.05,-25))
    return mn(mx(h,-nails),ends)
def people():
    def man(cx,cy,s): return mn(circ(cx,cy+.17*s,.115*s),mx(np.hypot((x-cx)/.24/s,(y-cy+.26*s)/.28/s)-1,-(y-cy+.28*s)/.24/s)*.24*s)
    f=man(0,.10,1.28); a=mn(man(-.34,.02,1.),man(.34,.02,1.)); return mn(f,mx(a,-(f-.045)))
def trade():
    pan=lambda s,d:mn(mx(circ(s*.33,-.06+d,.17),y+.06-d),seg(s*.33,.27+d,s*.33-.15,-.05+d,.014),seg(s*.33,.27+d,s*.33+.15,-.05+d,.014))
    return mn(seg(0,.42,0,-.36,.035),seg(-.35,.31,.35,.23,.032),circ(0,.44,.055),pan(-1,.04),pan(1,-.04),box(0,-.40,.20,.045))
def science():
    pg=lambda s:mx((abs(s*x-.235)-.215),abs(y+.10-.10*np.sin(np.clip(s*x/.45,0,1)*math.pi)+.0)-.235); b=mn(pg(1),pg(-1)); lines=mn(*[mx(abs(y+.04+.11*i-.10*np.sin(np.clip(abs(x)/.45,0,1)*math.pi))-.014,abs(abs(x)-.235)-.145) for i in range(3)])
    return mn(mx(b,-lines,-(abs(x)-.016)),path([(.05,.16),(.16,.34),(.33,.50)],.012,.058),seg(.0,.06,.06,.18,.012))
def sabre():
    def one(s):
        P=[(-.34*s,-.34),(.20*s,-.18),(.41*s,.42)]; q=[tuple((1-u)**2*P[0][k]+2*u*(1-u)*P[1][k]+u*u*P[2][k] for k in(0,1)) for u in np.linspace(0,1,22)]
        return mn(path(q,.056,.020),seg(-.36*s,-.345,-.50*s,-.40,.040),circ(-.51*s,-.40,.055),seg(-.37*s,-.23,-.30*s,-.45,.030))
    b,c=one(1),one(-1); return mn(b,mx(c,-(b-.030)))
rng=np.random.default_rng(5); th=np.arctan2(y,x); rad=np.hypot(x,y); sheet=[]
def smooth(a,n):
    for _ in range(3):
        for ax in(0,1):
            c=np.cumsum(np.pad(a,[(n+1,n) if k==ax else (0,0) for k in(0,1)],mode='edge'),axis=ax); a=(np.take(c,range(2*n+1,c.shape[ax]),ax)-np.take(c,range(0,c.shape[ax]-2*n-1),ax))/(2*n+1)
    return a
for i,f in enumerate((house,road,people,trade,science,sabre)):
    ph=rng.uniform(0,6.28,6); edge=.90+.020*np.sin(3*th+ph[0])+.018*np.sin(5*th+ph[1])+.010*np.sin(9*th+ph[2])+.030*np.exp(-((np.angle(np.exp(1j*(th-ph[3]))))/.22)**2)
    d=f(); rel=np.clip(-d/.045,0,1); rel=rel*rel*(3-2*rel); t=np.clip((edge-rad)/.11,0,1); rim=np.sqrt(1-(1-t)**2)
    dish=np.clip((.715-rad)/.05,0,1); dish=dish*dish*(3-2*dish); beads=np.clip(1-np.hypot((np.mod(th/(2*math.pi)*44,1)-.5)*2*math.pi*.665/44,rad-.665)/.030,0,1)**.5
    h=rim*.15-dish*.060+beads*.030*(dish>.2)+rel*.062+.004*np.sin(x*9+ph[4])*np.sin(y*8+ph[5]); h=smooth(h,2)
    gy,gx=np.gradient(h,2/(N-1)); n=np.stack([-gx,gy,np.ones_like(h)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True)
    L=np.array([-.50,.62,.62]); L/=np.linalg.norm(L); H=L+np.array([0,0,1]); H/=np.linalg.norm(H); dif=np.clip(n@L,0,1); sp=np.clip(n@H,0,1)**38; ao=np.clip(1-(smooth(h,14)-h)*9,.45,1.15)
    col=np.array([.74,.13,.11])[None,None]*(.34+.98*dif[...,None])*ao[...,None]+np.array([1,.78,.66])*sp[...,None]*.42; al=np.clip((edge-rad)/.008,0,1)
    a=np.concatenate([np.clip(col,0,1)**.92,al[...,None]],-1); a[...,:3]*=a[...,3:]; a=a.reshape(N//3,3,N//3,3,4).mean((1,3)); a[...,:3]/=np.maximum(a[...,3:],1e-4); im=(np.clip(a,0,1)*255+.5).astype(np.uint8); png(OUT+'Seal_%d.png'%i,im); sheet.append(im)
s=np.concatenate(sheet,1).astype(float); k=s[...,3:]/255; s[...,:3]=s[...,:3]*k+np.array([245,235,205])*(1-k); s[...,3]=255; png('D:/CONCLUSION/Checks/Shots/v-seals.png',s.astype(np.uint8)); print('PART seals')
