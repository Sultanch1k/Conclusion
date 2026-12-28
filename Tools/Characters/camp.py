"""The camp of the army (block 30): the tent of the hetman, small tents, wagons, cannons, the banner, the fire and things for the hands.
blender -b --factory-startup -P camp.py -- [preview names]   (writes out/Camp.fbx, camp.json).   The front of everything looks to -Y, as in folk.py.
[ПРОПОЗИЦІЯ] No source describes this camp, see Docs/Research/leaders-1648.md."""
import os
_T=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
PR.clear(); LOD.clear()
for m,c in dict(Canvas='DDD0B0',CanvasB='C9B78F',Crimson='8E2A2C',Bronze='9A7440',Paper='EADFC2',Straw='CDAE62',Blanket='4E5F6E',Wax='A8302A',Carpet='8E2A2C',Feather='F6F1E4').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
ang=lambda p:np.arctan2(p[:,1],p[:,0])
rad=lambda p:np.hypot(p[:,0],p[:,1])
knot=lambda x,y,z,r=.03:ell((x,y,z),(r,r,r))
# Cloth is too thin for the grid of a field, so its two sides are laid out as rows of points. The field still gives normals and shade.
_field=build.__globals__['mesh']
build.__globals__['mesh']=lambda f,lo,hi,vox:f.grid if hasattr(f,'grid') else _field(f,lo,hi,vox)
def sheet_of(f,*sheets,thick=.024):
    ps,qs,base=[],[],0
    for P_,N_,closed in sheets:
        n,m=P_.shape[:2]; N_=N_/np.linalg.norm(N_,axis=2,keepdims=True); i=np.arange(n*m).reshape(n,m)
        if closed: i=np.vstack([i,i[:1]])
        a,b,c,d=i[:-1,:-1].ravel(),i[1:,:-1].ravel(),i[1:,1:].ravel(),i[:-1,1:].ravel(); out=np.column_stack([a,b,c,d]); k=n*m
        rim=[]
        def strip(u): rim.append(np.column_stack([u[:-1],u[:-1]+k,u[1:]+k,u[1:]]))
        strip(i[:,0]); strip(i[::-1,-1])
        if not closed: strip(i[-1,:]); strip(i[0,::-1])
        ps+=[(P_+N_*thick).reshape(-1,3),(P_-N_*thick).reshape(-1,3)]; qs+=[out+base,out[:,::-1]+k+base]+[r+base for r in rim]; base+=2*k
    g=lambda p:f(p)
    g.grid=(np.concatenate(ps),np.concatenate(qs)); return g
def around(a,z,r,slant=0.):
    A,Z=np.meshgrid(a,z,indexing='ij'); R_=r(A,Z); c=math.cos(slant); return np.stack([R_*np.cos(A),R_*np.sin(A),Z],2),np.stack([np.cos(A)*c,np.sin(A)*c,np.full(A.shape,math.sin(slant))],2)

# ---------------------------------------------------------------- the tent of the hetman: round, 6.2 m wide, open to -Y
RT,WALL,PEAK=3.05,2.05,4.65
door=lambda p,w=.95:np.maximum(np.abs(p[:,0])-w,p[:,1])
fold=lambda p:.035*np.sin(ang(p)*26)*np.clip(1.15-p[:,2]/WALL,.15,1)
cloth=lambda p:np.maximum(np.maximum(np.abs(rad(p)-RT-fold(p))-.030,np.maximum(p[:,2]-WALL,-.02-p[:,2])),-door(p))
def cone_r(z): t=np.clip((z-WALL+.05)/(PEAK-WALL),0,1); return (RT+.20)*(1-t)-.22*np.sin(np.pi*t)+.05
def topcloth(p): return np.maximum(np.maximum(np.abs(rad(p)-cone_r(p[:,2])-.012*np.sin(ang(p)*26))*.76-.026,p[:,2]-PEAK+.05),WALL-.06-p[:,2])
seams=un(*[tube([((RT+.22)*math.cos(a),(RT+.22)*math.sin(a),WALL-.02),((RT+.20)*.55*math.cos(a),(RT+.20)*.55*math.sin(a),2.95+.12),((RT+.20)*.22*math.cos(a),(RT+.20)*.22*math.sin(a),3.78),(.06*math.cos(a),.06*math.sin(a),PEAK-.03)],[.034,.034,.032,.028]) for a in np.arange(8)*math.pi/4+math.pi/8],k=0)
def valance(p): return np.maximum(np.abs(rad(p)-RT-.21-.012*np.sin(ang(p)*26))-.020,np.maximum(p[:,2]-WALL-.03,WALL-.30-.13*np.abs(np.sin(ang(p)*12))-p[:,2]))
flap=lambda s:(lambda p:np.maximum(np.maximum(np.hypot(p[:,0]-s*(1.06+.10*np.sin(p[:,2]*2.4)),p[:,1]+2.98)-.135-.030*np.sin(np.arctan2(p[:,1]+2.98,p[:,0]-s*1.06)*7),p[:,2]-WALL),-p[:,2]))
ropes=[(a,(RT+.16)*math.cos(a),(RT+.16)*math.sin(a),(RT+1.45)*math.cos(a),(RT+1.45)*math.sin(a)) for a in np.arange(8)*math.pi/4+math.pi/8]
da=math.asin(.95/RT)
wallG=sheet_of(cloth,(*around(np.linspace(-math.pi/2+da,1.5*math.pi-da,157),np.linspace(-.02,WALL,6),lambda a,z:RT+.035*np.sin(a*26)*np.clip(1.15-z/WALL,.15,1)),False))
roofG=sheet_of(topcloth,(*around(np.arange(104)*2*math.pi/104,np.linspace(WALL-.05,PEAK-.06,11),lambda a,z:cone_r(z)+.012*np.sin(a*26),.88),True))
def valanceG():
    a=np.arange(144)*2*math.pi/144; A,k=np.meshgrid(a,np.linspace(0,1,4),indexing='ij'); lo=WALL-.30-.13*np.abs(np.sin(A*12)); Z=lo+(WALL+.03-lo)*k; r=RT+.21+.012*np.sin(A*26)
    return sheet_of(valance,(np.stack([r*np.cos(A),r*np.sin(A),Z],2),np.stack([np.cos(A),np.sin(A),0*A],2),True),thick=.016)
prop('Pavilion',(wallG,'Canvas',(-3.2,-3.2,-.04),(3.2,3.2,2.1),.052,5200),(roofG,'CanvasB',(-3.45,-3.45,1.95),(3.45,3.45,4.7),.060,5200),(seams,'Crimson',(-3.4,-3.4,1.95),(3.4,3.4,4.72),.032,2600),
 (valanceG(),'Crimson',(-3.4,-3.4,1.55),(3.4,3.4,2.12),.040,3400),(un(flap(1),flap(-1),k=0),'Crimson',(-1.4,-3.25,-.03),(1.4,-2.7,2.1),.030,1500),
 (un(cone((0,0,0),(0,0,5.05),.075,.05),k=0),'WoodDark',(-.12,-.12,-.02),(.12,.12,5.1),.028,260),
 (un(ell((0,0,5.10),(.10,.10,.11)),cone((0,0,5.18),(0,0,5.38),.028,.008),k=.02),'Brass',(-.14,-.14,4.95),(.14,.14,5.42),.014,240),
 (un(*[cone((x,y,WALL-.03),(X,Y,.05),.013) for _,x,y,X,Y in ropes],k=0),'Withy',(-4.6,-4.6,0),(4.6,4.6,2.1),.018,900),
 (un(*[cone((X,Y,-.02),(X*1.012,Y*1.012,.22),.030,.026) for _,x,y,X,Y in ropes],k=0),'WoodDark',(-4.7,-4.7,-.05),(4.7,4.7,.26),.026,500),
 (lambda p:np.maximum(np.maximum(np.abs(p[:,0])-1.35,np.abs(p[:,1]+.2)-1.75),np.abs(p[:,2]-.022-.004*np.sin(p[:,0]*9))-.016),'Carpet',(-1.45,-2.05,-.02),(1.45,1.65,.06),.034,500),
 (un(*[lambda p,q=q:np.maximum(np.abs(np.maximum(np.abs(p[:,0])-1.35+q,np.abs(p[:,1]+.2)-1.75+q))-.028,np.abs(p[:,2]-.030)-.014) for q in(.10,.26)],k=0),'Yellow',(-1.45,-2.05,0),(1.45,1.65,.07),.020,1100),lod=.22)

# ---------------------------------------------------------------- a small tent: 3 m wide, 3.4 m deep, the ridge along Y
H,W2,D2=2.35,1.55,1.70
slope=math.hypot(H,W2)
sheet=lambda p:(np.abs(p[:,0])*H+p[:,2]*W2-H*W2)/slope+.10*np.sin(np.clip(p[:,2]/H,0,1)*np.pi)*.8+.010*np.sin(p[:,1]*7)
skin=lambda p:np.maximum(np.maximum(np.abs(sheet(p))-.026,np.abs(p[:,1])-D2),-.02-p[:,2])
back=lambda p:np.maximum(np.maximum(sheet(p),np.abs(p[:,1]-D2+.04+.02*np.sin(p[:,0]*9))-.024),-.02-p[:,2])
side=lambda s:(lambda p:np.maximum(np.maximum(np.maximum(sheet(p),np.abs(p[:,1]+D2-.05-.05*np.sin(p[:,0]*8))-.024),(.40+.40*(1-p[:,2]/H))-s*p[:,0]),-.02-p[:,2]))
pegs=[(s*W2*1.02,y,s*(W2+.62),y*1.04) for s in(-1,1) for y in(-1.55,0,1.55)]
def slopeG(s):
    Y,t=np.meshgrid(np.linspace(-D2,D2,16),np.linspace(-.01,1,9),indexing='ij'); Z=H*t; X=(H*W2-Z*W2-slope*(.08*np.sin(np.clip(t,0,1)*np.pi)+.010*np.sin(Y*7)))/H
    return np.stack([s*X,Y,Z],2)[::s],np.stack([np.full(X.shape,s*H),0*X,np.full(X.shape,W2)],2),False
def panelG(y,a,b,out,amp,freq):
    k,t=np.meshgrid(np.linspace(0,1,9),np.linspace(-.01,.965,9),indexing='ij'); Z=H*t; x1=(H*W2-Z*W2-slope*.08*np.sin(np.clip(t,0,1)*np.pi))/H; X0=np.maximum(a(t),-x1) if a else -x1; X=X0+(np.maximum(x1-X0,.01))*k
    S=b; Q=np.stack([S*X,np.full(X.shape,y)-out*amp*np.sin(S*X*freq),Z],2); return (Q if S*out<0 else Q[::-1]),np.stack([0*X,np.full(X.shape,float(out)),0*X],2),False
skinG=sheet_of(skin,slopeG(1),slopeG(-1),thick=.018); backG=sheet_of(back,panelG(D2-.04,None,1,1,.02,9),thick=.014)
wing=lambda t:.40+.40*(1-t); sidesG=sheet_of(un(side(1),side(-1),k=0),panelG(-D2+.05,wing,1,-1,.05,8),panelG(-D2+.05,wing,-1,-1,.05,8),thick=.014)
prop('Tent',(skinG,'Canvas',(-1.7,-1.8,-.04),(1.7,1.8,2.45),.042,2600),(backG,'CanvasB',(-1.6,1.5,-.04),(1.6,1.8,2.4),.036,600),(sidesG,'CanvasB',(-1.65,-1.85,-.04),(1.65,-1.5,2.4),.034,900),
 (un(*[cone((0,y,0),(0,y,H+.22),.045,.036) for y in(-1.62,1.62)],cone((0,-1.95,H-.02),(0,1.95,H-.02),.036),k=0),'WoodDark',(-.1,-2.02,-.02),(.1,2.02,2.62),.022,500),
 (un(*[cone((x*.523,y,.95),(X,Y,.05),.013) for x,y,X,Y in pegs],*[cone((0,s*1.7,H+.1),(0,s*3.0,.05),.011) for s in(1,)],k=0),'Withy',(-2.3,-1.8,0),(2.3,3.1,2.6),.015,520),
 (un(*[cone((X,Y,-.02),(X*1.015,Y,.18),.026,.022) for x,y,X,Y in pegs],k=0),'WoodDark',(-2.35,-1.8,-.05),(2.35,1.8,.22),.022,240),lod=.25)
prop('Pallet',(bump(slab(-.48,.48,-1.0,1.0,0,.17,.06),lambda p:.014*np.sin(p[:,0]*31)*np.sin(p[:,1]*27)),'Straw',*bx(.55,1.08,-.02,.22),.026,700),
 (bump(slab(-.50,.50,-1.02,.42,.13,.235,.05),lambda p:.010*np.sin(p[:,1]*11)+.006*np.sin(p[:,0]*13)),'Blanket',(-.56,-1.08,.1),(.56,.5,.27),.022,600),
 (bump(ell((0,.79,.205),(.34,.17,.058)),lambda p:.006*np.sin(p[:,0]*17)),'Canvas',(-.4,.5,.1),(.4,.98,.34),.020,300))

# ---------------------------------------------------------------- wagons: along X, the shaft to +X
wheel=lambda cx,cy,r=.52:(lambda p:(lambda x,y,z:(lambda d,a:np.minimum(np.minimum(np.maximum(np.abs(d-r+.06)-.050,np.abs(y)-.046),np.maximum(d-.11+.18*np.abs(y),np.abs(y)-.14)),
  np.maximum(np.hypot(d*np.sin(a-np.pi/5*np.round(a/(np.pi/5))),y)-.028,d-r+.05)))(np.hypot(x,z),np.arctan2(z,x)))(p[:,0]-cx,p[:,1]-cy,p[:,2]-r))
tyre=lambda cx,cy,r=.52:(lambda p:np.maximum(np.abs(np.hypot(p[:,0]-cx,p[:,2]-r)-r+.004)-.012,np.abs(p[:,1]-cy)-.052))
W4=[(x,y) for x in(-1.02,1.02) for y in(-.84,.84)]
body=un(slab(-1.55,1.55,-.58,.58,.78,.84,.01),*[box((x,0,.70),(.05,.55,.05),.012) for x in(-1.1,0,1.1)],k=0)
boards=un(*[slab(-1.58,1.58,s*.60-.022,s*.60+.022,.80+.165*i,.80+.165*i+.155,.010) for s in(-1,1) for i in range(4)],*[slab(e*1.56-.022,e*1.56+.022,-.58,.58,.80+.165*i,.80+.165*i+.155,.010) for e in(-1,1) for i in range(3)],k=0)
stakes=un(*[box((x,s*.645,1.12),(.034,.026,.40),.008) for s in(-1,1) for x in(-1.35,-.45,.45,1.35)],*[cone((x,-.86,.52),(x,.86,.52),.050) for x in(-1.02,1.02)],*[box((x,0,.62),(.075,.48,.06),.015) for x in(-1.02,1.02)],k=.004)
shaft=un(cone((1.0,0,.60),(3.35,0,.50),.055,.038),cone((3.10,-.60,.56),(3.10,.60,.56),.036),k=.01)
wagon=[(un(*[wheel(*w) for w in W4],k=0),'Wood',(-1.6,-1.02,-.02),(1.6,1.02,1.08),.019,4600),(un(*[tyre(*w) for w in W4],k=0),'Iron',(-1.6,-1.0,-.03),(1.6,1.0,1.08),.014,1300),
 (body,'Wood',(-1.6,-.62,.6),(1.6,.62,.88),.026,500),(boards,'Wood',(-1.64,-.66,.76),(1.64,.66,1.5),.020,1900),(stakes,'WoodDark',(-1.45,-.95,.44),(1.45,.95,1.56),.020,1200),(shaft,'WoodDark',(.9,-.66,.42),(3.42,.66,.66),.022,500)]
hoop=lambda p:np.hypot(p[:,1],np.maximum(p[:,2]-1.42,0)*1.02)
tilt=lambda p:np.maximum(np.maximum(np.abs(np.where(p[:,2]>1.42,hoop(p),np.abs(p[:,1]))-.67-.012*np.cos(p[:,0]*4.2*2))-.022,np.abs(p[:,0])-1.62-.05*np.sin(p[:,1]*5)),1.18-p[:,2])
def tiltG():
    prof=[(-.67,1.18),(-.67,1.30)]+[(-.67*math.cos(b),1.42+.67*math.sin(b)/1.02) for b in np.linspace(0,math.pi,15)]+[(.67,1.30),(.67,1.18)]; nrm=[(-1,0)]*2+[(-math.cos(b),math.sin(b)) for b in np.linspace(0,math.pi,15)]+[(1,0)]*2
    x=np.linspace(-1.62,1.62,15); P_=np.array([[(u,y*(1+.018*math.cos(u*8.4)),z+.02*math.cos(u*8.4)*(z>1.42)) for y,z in prof] for u in x]); return sheet_of(tilt,(P_,np.array([[(0,a,b) for a,b in nrm] for _ in x]),False),thick=.018)
prop('WagonCovered',*wagon,(tiltG(),'Canvas',(-1.75,-.75,1.1),(1.75,.75,2.2),.036,2200),(un(*[lambda p,x=x:np.maximum(np.hypot(np.where(p[:,2]>1.42,hoop(p),np.abs(p[:,1]))-.635,p[:,0]-x)-.020,1.15-p[:,2]) for x in(-1.5,-.5,.5,1.5)],k=0),'Withy',(-1.6,-.72,1.1),(1.6,.72,2.12),.018,700),lod=.25)
prop('WagonOpen',*wagon,(un(sack(-1.05,-.20,.84,.95,10),sack(-.55,.22,.84,1.,-20),sack(-.10,-.18,.84,.92,40),lying(-.85,.10,1.28,.9,15),k=0),'Sack',(-1.5,-.6,.8),(.35,.6,1.75),.028,2200),
 (lambda p,f=barrel(0,0,.78):f(p-V(.72,0,.84)),'Wood',(.35,-.4,.8),(1.1,.4,1.6),.024,700),(un(*[(lambda p,b=b:b(p-V(.72,0,.84))) for b in bands(0,0,.78)],k=0),'Iron',(.35,-.4,.8),(1.1,.4,1.6),.016,500),lod=.25)

# ---------------------------------------------------------------- a cannon, the muzzle to -Y
tip=math.radians(5); gun=lambda f:(lambda p:f((p-V(0,0,.92))@R('X',math.degrees(tip)).T))
tubeY=lambda st_:(lambda p:un(*[cone((0,a[0],0),(0,b[0],0),a[1],b[1]) for a,b in zip(st_[:-1],st_[1:])],k=.012)(p))
barrelG=tubeY([(.62,.150),(.30,.142),(-.35,.118),(-1.02,.092),(-1.10,.125)])
rings=un(*[lambda p,y=y,r=r:np.maximum(rad(p[:,[0,2,1]])-r,np.abs(p[:,1]-y)-.022) for y,r in((.58,.170),(.26,.158),(-.32,.134),(-.98,.108),(-1.09,.135))],k=0)
bore=lambda p:np.maximum(rad(p[:,[0,2,1]])-.055,p[:,1]+.75)
prop('Cannon',(gun(cut(un(barrelG,rings,ell((0,.72,0),(.062,.075,.062)),cone((0,.62,0),(0,.70,0),.05),cone((-.24,0,-.02),(.24,0,-.02),.048),k=.008),bore,k=.004)),'Bronze',(-.3,-1.25,.6),(.3,.95,1.25),.018,2400),
 ((lambda p:un(wheel(0,-.52,.60),wheel(0,.52,.60),k=0)(np.column_stack([p[:,1],p[:,0],p[:,2]]))),'Wood',(-.72,-.66,-.02),(.72,.66,1.24),.020,2600),
 ((lambda p:un(tyre(0,-.52,.60),tyre(0,.52,.60),k=0)(np.column_stack([p[:,1],p[:,0],p[:,2]]))),'Iron',(-.62,-.66,-.03),(.62,.66,1.24),.014,900),
 (un(*[lambda p,s=s:np.maximum(np.abs(p[:,0]-s*.21)-.042,np.maximum(np.abs(p[:,2]-(.80-.36*np.clip(p[:,1]+.30,0,3)+.02))-.115,np.maximum(-.46-p[:,1],p[:,1]-2.02))) for s in(-1,1)],*[box((0,y,z),(.21,.05,.05),.012) for y,z in((-.30,.76),(.55,.50),(1.35,.22),(1.92,.06))],cone((-.62,0,.60),(.62,0,.60),.052),k=.006),'WoodDark',(-.68,-.55,-.03),(.68,2.1,.98),.022,1500),
 (un(*[lambda p,s=s,y=y:np.maximum(np.abs(p[:,0]-s*.21)-.050,np.maximum(np.abs(p[:,2]-(.80-.36*np.clip(p[:,1]+.30,0,3)+.02))-.122,np.abs(p[:,1]-y)-.035)) for s in(-1,1) for y in(-.10,.75,1.6)],k=0),'Iron',(-.3,-.3,0),(.3,1.75,1.0),.018,700),lod=.25)
balls=[(x*.17,y*.17,.085) for x in range(3) for y in range(3)]+[(.085+x*.17,.085+y*.17,.205) for x in range(2) for y in range(2)]+[(.17,.17,.325)]
prop('Shot',(un(*[ell((x-.17,y-.17,z),(.086,.086,.086)) for x,y,z in balls],k=0),'Iron',(-.3,-.3,-.02),(.3,.3,.44),.016,1500),(un(cone((.52,-.55,.03),(.50,1.10,.05),.022),cone((.52,-.55,.03),(.52,-.80,.03),.062),k=.004),'Wood',(.4,-.9,-.04),(.62,1.15,.14),.014,360))

# ---------------------------------------------------------------- the banner: crimson with a cross, as in the encyclopaedia, the picture itself is ours
wave=lambda p:.085*np.sin(p[:,0]*3.6+.5)*np.clip(p[:,0]*1.4,0,1)+.03*np.sin(p[:,2]*3+p[:,0]*2)
tail=lambda p:1.95-.50*np.clip(1-np.abs(p[:,2]-3.92)/.40,0,1)
flag=lambda p:np.maximum(np.maximum(np.abs(p[:,1]-wave(p))*.92-.015,np.abs(p[:,2]-3.92+.05*p[:,0]**2*.25)-.66),np.maximum(.03-p[:,0],p[:,0]-tail(p)))
def on_flag(g): return lambda p:np.maximum(np.abs(p[:,1]-wave(p))*.92-.024,g(p))
cross=lambda p:np.minimum(np.maximum(np.abs(p[:,0]-.78)-.055,np.abs(p[:,2]-3.94)-.40),np.minimum(np.maximum(np.abs(p[:,0]-.78)-.25,np.abs(p[:,2]-4.06)-.050),np.maximum(np.abs(p[:,0]-.78)-.12,np.abs(p[:,2]-4.22)-.036)))
hem=lambda p:np.maximum(np.maximum(np.abs(np.maximum(np.abs(p[:,2]-3.92+.05*p[:,0]**2*.25)-.60,p[:,0]-tail(p)+.06))-.030,flag(p)-.012),-p[:,0])
def flagG():
    k,z=np.meshgrid(np.linspace(0,1,27),np.linspace(-.66,.66,15),indexing='ij'); X=.02+k*(1.95-.50*np.clip(1-np.abs(z)/.40,0,1)-.02); Z=3.92+z-.0125*X**2; q=np.stack([X,0*X,Z],2); q[...,1]=wave(q.reshape(-1,3)).reshape(X.shape); return sheet_of(flag,(q[::-1],np.stack([0*X,0*X-1.,0*X],2)*-1,False),thick=.014)
prop('Banner',(un(cone((0,0,0),(0,0,4.95),.042,.030),*[cone((s*.34,.28*s*0,0),(0,0,.75),.030) for s in(-1,1)],cone((0,.36,0),(0,0,.75),.030),k=.008),'WoodDark',(-.4,-.1,-.03),(.4,.42,5.0),.020,700),
 (flagG(),'Crimson',(-.02,-.2,3.05),(2.05,.2,4.75),.026,2400),(on_flag(cross),'Yellow',(.4,-.2,3.4),(1.15,.2,4.45),.014,1100),(on_flag(hem),'Yellow',(0,-.2,3.05),(2.05,.2,4.75),.018,1500),
 (un(loft([(4.93,0,0,.030,.030),(5.02,0,0,.055,.020),(5.12,0,0,.050,.014),(5.30,0,0,.006,.006)]),ell((0,0,4.93),(.045,.045,.035)),k=.01),'Brass',(-.08,-.08,4.85),(.08,.08,5.34),.011,260),lod=.3)

# ---------------------------------------------------------------- the fire
stones=un(*[bump(ell((.62*math.cos(a),.62*math.sin(a),.07),(.14+.02*math.sin(a*5),.12,.11)),lambda p:.010*np.sin(p[:,0]*23)*np.sin(p[:,1]*21)) for a in np.arange(11)*.5712],k=0)
prop('Campfire',(stones,'Stone',*bx(.82,.82,-.05,.22),.026,1500),(un(*[cone((.40*math.cos(a),.40*math.sin(a),.05),(-.10*math.cos(a+.4),-.10*math.sin(a+.4),.20),.055,.045) for a in np.arange(6)*1.047],k=0),'Bark',*bx(.55,.55,-.02,.3),.020,700),
 (un(*[ell((.15*math.cos(a),.15*math.sin(a),.085),(.10,.09,.05)) for a in np.arange(5)*1.2566],ell((0,0,.11),(.12,.12,.06)),k=.02),'Ember',*bx(.32,.32,0,.2),.020,400),
 (un(*[cone((.92*math.cos(a),.92*math.sin(a),0),(-.05*math.cos(a),-.05*math.sin(a),1.72),.034,.028) for a in(.35,2.45,4.55)],knot(0,0,1.62,.07),k=.01),'WoodDark',*bx(1.05,1.05,-.03,1.82),.020,700),
 (un(cone((0,0,1.60),(0,0,.98),.008),ring(0,0,.80,.30,.010,1),k=0),'Iron',*bx(.36,.08,.45,1.65),.009,360),
 (minus(loft([(.43,0,0,.10,.10),(.48,0,0,.23,.23),(.62,0,0,.295,.295),(.76,0,0,.275,.275),(.80,0,0,.30,.30)]),loft([(.50,0,0,.18,.18),(.62,0,0,.26,.26),(.84,0,0,.25,.25)])),'Iron',*bx(.36,.36,.4,.86),.016,1300),(disk(0,0,.71,.262,.02),'Brew',*bx(.3,.3,.66,.76),.03,100))
prop('LogSeat',(lambda p:np.maximum(np.maximum(np.hypot(p[:,1],p[:,2]-.215)-.232-.005*np.sin(np.arctan2(p[:,2]-.215,p[:,1])*11+1.3*np.sin(p[:,0]*5))-.004*np.sin(p[:,0]*31),np.abs(p[:,0])-.97),p[:,2]-.436),'Bark',(-1.05,-.3,-.08),(1.05,.3,.5),.026,900),
 (un(slab(-.955,.955,-.105,.105,.425,.452,.008),*[lambda p,s=s:np.maximum(np.maximum(np.hypot(p[:,1],p[:,2]-.215)-.195,np.abs(p[:,0]-s*.965)-.014),p[:,2]-.425) for s in(-1,1)],k=0),'Wood',(-1.02,-.25,-.02),(1.02,.25,.48),.022,420))

# ---------------------------------------------------------------- the table of the scribe, his chest and scrolls
scroll=lambda x,y,z,l,a,r=.022:move(rot(un(cone((-l/2,0,r),(l/2,0,r),r),*[lambda p,s=s:np.maximum(np.abs(np.hypot(p[:,1],p[:,2]-r)-r*.6)-.002,np.abs(p[:,0]-s*l/2)-.003) for s in(-1,1)],k=0),a),x,y,z)
sheetP=lambda x,y,z,w,h,a:move(rot(lambda p:np.maximum(np.maximum(np.abs(p[:,0])-w/2,np.abs(p[:,1])-h/2),np.abs(p[:,2]-.004-.006*np.sin(p[:,0]*14))-.0035),a),x,y,z)
prop('ScribeTable',(un(*[box((0,-.24+.16*i,.735),(.80,.076,.022),.008) for i in range(4)],*[cone((x,s*.34,0),(x,-s*.22,.72),.032) for x in(-.62,.62) for s in(-1,1)],cone((-.62,0,.37),(.62,0,.37),.026),k=.004),'Wood',*bx(.88,.42,-.03,.79),.020,1500),
 (un(sheetP(-.10,.02,.757,.34,.24,8),sheetP(.02,-.08,.763,.30,.22,-14),sheetP(.44,.08,.757,.26,.20,30),scroll(-.52,.12,.757,.34,24),scroll(-.50,.04,.757,.30,5),scroll(-.52,.075,.798,.30,14),k=0),'Paper',(-.75,-.32,.75),(.7,.34,.86),.0085,1500),
 (un(loft([(.757,.26,.16,.036,.036),(.80,.26,.16,.042,.042),(.822,.26,.16,.020,.020),(.836,.26,.16,.024,.024)]),k=0),'Clay',(.2,.1,.75),(.32,.22,.85),.007,240),
 (un(cone((.262,.165,.82),(.335,.215,1.03),.0045,.003),(lambda p:ell((.315,.20,.985),(.014,.006,.075))(p)),k=.002),'Flour',(.24,.14,.8),(.37,.25,1.08),.005,160),
 (un(cone((.62,-.14,.757),(.62,-.14,.90),.022),k=0),'Straw',(.57,-.2,.75),(.67,-.08,.93),.008,100),(un(disk(.62,-.14,.764,.052,.007),k=0),'Iron',(.55,-.22,.75),(.70,-.06,.79),.007,120),
 (un(ell((.10,-.13,.772),(.022,.022,.007)),ell((-.52,-.045,.79),(.016,.016,.010)),cone((.52,-.02,.757),(.52,-.02,.80),.018),k=0),'Wax',(-.56,-.18,.75),(.56,.02,.82),.0055,200))
prop('ScribeChest',(un(slab(-.42,.42,-.24,.24,.04,.36,.012),(lambda p:np.maximum(np.maximum(np.hypot(p[:,1],(p[:,2]-.36)*1.25)-.25,np.abs(p[:,0])-.43),.36-p[:,2])),*[box((x,y,.03),(.03,.03,.03),.006) for x in(-.37,.37) for y in(-.19,.19)],k=0),'WoodDark',*bx(.48,.3,-.02,.6),.020,700),
 (un(*[lambda p,x=x:np.maximum(np.maximum(np.maximum(np.abs(p[:,0]-x)-.022,np.maximum(np.where(p[:,2]>.36,np.hypot(p[:,1],(p[:,2]-.36)*1.25)-.262,np.abs(p[:,1])-.252),.05-p[:,2])),0*p[:,0]-1),-1+0*p[:,0]) for x in(-.27,.27)],box((0,-.25,.33),(.05,.014,.055),.006),k=0),'Iron',*bx(.48,.3,0,.6),.014,500),
 (un(scroll(-.10,-.02,.555,.42,12,.026),scroll(.06,.03,.555,.36,-20,.024),k=0),'Paper',(-.4,-.2,.5),(.4,.2,.65),.010,360))
prop('Stool',(un(disk(0,0,.445,.19,.025),*[cone((.15*math.cos(a),.15*math.sin(a),0),(.09*math.cos(a),.09*math.sin(a),.43),.024) for a in(0,2.094,4.189)],k=.004),'Wood',*bx(.24,.24,-.02,.5),.016,500))
keg=lambda x,y,z,s=.62:(lambda p,f=barrel(0,0,s):f(p-V(x,y,z)))
kb=lambda x,y,z,s=.62:[(lambda p,b=b:b(p-V(x,y,z))) for b in bands(0,0,s)]
prop('Kegs',(un(keg(-.48,.10,0),keg(.02,.16,0),keg(-.22,.12,.56),k=0),'Wood',(-.8,-.2,-.03),(.35,.5,1.2),.020,1900),(un(*kb(-.48,.10,0),*kb(.02,.16,0),*kb(-.22,.12,.56),k=0),'Iron',(-.8,-.2,-.03),(.35,.5,1.2),.014,1300),
 (un(*[slab(.42,1.12,-.22+.0*i,.34,.02+.135*i,.145+.135*i,.008) for i in range(3)],k=0),'WoodDark',(.38,-.3,-.02),(1.2,.4,.46),.020,400),(un(*[ell((.55+.16*i,-.04+.13*j,.44),(.066,.066,.066)) for i in range(4) for j in range(3)],k=0),'Iron',(.45,-.15,.36),(1.15,.36,.54),.014,1000),
 (un(disk(-.22,.12,1.112,.145,.012),disk(.02,.16,.552,.145,.012),k=0),'WoodDark',(-.42,-.1,.5),(.25,.4,1.16),.018,160))
# pikes and muskets lean on a trestle
prop('ArmsRack',(un(*[cone((x,s*.30,0),(x,0,1.20),.030) for x in(-.75,.75) for s in(-1,1)],cone((-.95,0,1.18),(.95,0,1.18),.030),cone((-.85,-.26,.18),(.85,-.26,.18),.020),k=.006),'WoodDark',*bx(1.0,.36,-.03,1.26),.018,700),
 (un(*[cone((x,-.34,.02),(x+.05,.12,2.35),.017,.014) for x in(-.62,-.42,-.22)],*[un(cone((x,-.32,.05),(x,-.20,.42),.030,.022),cone((x,-.20,.42),(x,-.04,1.0),.022,.018),k=.01) for x in(.12,.34,.56)],k=0),'Wood',(-.75,-.42,-.02),(.7,.2,2.42),.012,900),
 (un(*[loft([(2.34,x+.05,.12,.018,.012),(2.42,x+.052,.13,.032,.010),(2.62,x+.056,.165,.003,.003)]) for x in(-.62,-.42,-.22)],*[cone((x,-.215,.42),(x,.055,1.42),.013,.011) for x in(.12,.34,.56)],k=0),'Iron',(-.7,-.3,.38),(.7,.25,2.66),.009,900))
# a great drum that calls the camp
prop('Drum',(un(loft([(.12,0,0,.20,.20),(.28,0,0,.34,.34),(.56,0,0,.42,.42),(.70,0,0,.42,.42)]),k=0),'Bronze',*bx(.48,.48,.08,.76),.024,700),(disk(0,0,.715,.425,.020),'Paper',*bx(.48,.48,.68,.76),.026,160),
 (un(*[cone((.44*math.cos(a),.44*math.sin(a),.70),(.30*math.cos(a+.3),.30*math.sin(a+.3),.22),.008) for a in np.arange(10)*.628],lambda p:np.maximum(np.abs(rad(p)-.432)-.012,np.abs(p[:,2]-.695)-.022),k=0),'Withy',*bx(.5,.5,.15,.76),.010,500),
 (un(*[cone((.40*math.cos(a),.40*math.sin(a),0),(.26*math.cos(a),.26*math.sin(a),.34),.030) for a in(.5,2.6,4.7)],k=0),'WoodDark',*bx(.5,.5,-.03,.4),.018,260))

# ---------------------------------------------------------------- for the hands: the handle along Z, the fist at nought
prop('Mace',(un(cone((0,0,-.17),(0,0,.29),.0135,.0125),k=0),'Crimson',(-.03,-.03,-.2),(.03,.03,.32),.006,260),
 (un(*[lambda p,z=z,r=r:np.maximum(rad(p)-r,np.abs(p[:,2]-z)-.009) for z,r in((-.17,.022),(-.075,.019),(.075,.019),(.285,.024))],bump(ell((0,0,.352),(.050,.050,.062)),lambda p:.0042*np.cos(ang(p)*8)),ell((0,0,.422),(.012,.012,.018)),k=.002),'Brass',(-.07,-.07,-.2),(.07,.07,.46),.0052,900),
 (un(*[ell((.0515*math.cos(a),.0515*math.sin(a),.352),(.0075,.0075,.011)) for a in np.arange(4)*1.571+.39],k=0),'Wax',(-.07,-.07,.32),(.07,.07,.39),.0034,200),lod=0)
prop('Pike',(cone((0,0,-1.05),(0,0,1.15),.0165,.0145),'Wood',(-.03,-.03,-1.08),(.03,.03,1.18),.009,260),(loft([(1.10,0,0,.020,.020),(1.20,0,0,.014,.012),(1.25,0,0,.034,.010),(1.46,0,0,.003,.003)]),'Iron',(-.05,-.03,1.08),(.05,.03,1.48),.006,200),
 (bump(lambda p:np.maximum(rad(p)-.030-.018*np.clip((1.13-p[:,2])/.12,0,1),np.abs(p[:,2]-1.07)-.06),lambda p:.004*np.sin(ang(p)*9)),'Crimson',(-.06,-.06,.98),(.06,.06,1.16),.007,240),lod=0)

# a bunch of heron feathers in a brooch, for the hat of the hetman. The front looks to -Y, the brooch is at nought. Feathers are light all through, so no shade gathers between them.
_ao=build.__globals__['ao']; BRIGHT=['Plume']; _build=build
def build(name,lod=1.):
    build_ao=(lambda full,p,nn,*a:np.maximum(_ao(full,p,nn,*a),.86)) if name in BRIGHT else _ao
    _build.__globals__['ao']=build_ao
    try: return _build(name,lod)
    finally: _build.__globals__['ao']=_ao
def feather(x0,lean,h,w,back):
    def f(p):
        t=np.clip((p[:,2]+.01)/h,0,1); cx=x0+lean*t; cy=back*t**1.8; wide=w*(.35+.65*np.sin(np.pi*np.clip(t*.80+.20,0,1))**.8)*np.clip((1.02-t)*9,.25,1)
        return np.maximum(np.maximum(np.hypot((p[:,0]-cx)/wide,(p[:,1]-cy)/.011)-1,(p[:,2]-h)*40),(-.01-p[:,2])*40)*.0095
    return f
prop('Plume',(un(feather(0,.004,.205,.030,.085),feather(-.012,-.048,.165,.026,.070),feather(.012,.050,.170,.026,.095),k=0),'Feather',(-.11,-.03,-.02),(.11,.13,.22),.0050,900),(ell((0,-.004,0),(.024,.012,.026)),'Brass',(-.04,-.03,-.04),(.04,.02,.04),.005,160),(ell((0,-.016,.002),(.010,.008,.012)),'Wax',(-.02,-.03,-.02),(.02,0,.02),.003,90),lod=0)

exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Camp.fbx').replace('folk.json','camp.json'))
