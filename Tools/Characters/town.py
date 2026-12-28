"""The town over the river (block 32): log houses with shingles, the town hall over an arcade, the tower of the castle, the rampart, the gates, stalls and a well.
blender -b --factory-startup -P town.py -- [preview names]   (writes out/Town.fbx, town.json).   The front of everything looks to -Y, as in folk.py.
[ПРОПОЗИЦІЯ] The town is ours. Its features follow the descriptions of small Volhynian towns, see Docs/Research/commonwealth-1648.md."""
import os
_T=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
PR.clear(); LOD.clear()
for m,c in dict(Beam='8F6C47',Turf='7F8F4C',Canvas='DDD0B0',Crimson='8E2A2C',Bronze='9A7440',Blue='3F5F7E',Shake='7E746A',Paper='EADFC2').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
both_=lambda *f:(lambda p:np.maximum.reduce([q(p) for q in f]))
grooves=lambda f,s=.29,d=.045:bump(f,lambda p:d*(1-np.abs(np.sin(p[:,2]*np.pi/s)))**2+.006*np.sin(p[:,0]*5+p[:,1]*4+np.floor(p[:,2]/s)*2.1))
arc=lambda x0,x1,y,z,h,w,t:(lambda p:np.maximum(np.maximum(np.abs(p[:,1]-y)-t,np.abs(p[:,0]-(x0+x1)/2)-(x1-x0)/2),np.maximum(p[:,2]-z,np.minimum(z-.16,z-.16-h*np.clip(np.abs(p[:,0]-(x0+x1)/2)/((x1-x0)/2),0,1)**2.6)-p[:,2])))

# ---------------------------------------------------------------- the house of a townsman: the room of house.py behind walls of logs
stone=lambda f:bump(f,lambda p:.030*np.sin(p[:,0]*5.1+1)*np.sin(p[:,1]*4.7)*np.sin(p[:,2]*9+.6)+.012*np.sin(p[:,0]*13)*np.sin(p[:,2]*21))
frontW=grooves(minus(slab(-OX,OX,-OY,-IY,-.02,TOP,.05),opening,hole2(-2.08,-3,-1.5),hole2(2.08,-3,-1.5)))
corner=lambda x,y,z1=TOP:box((x,y,z1/2),(.13,.13,z1/2),.03)
sill=slab(-3.56,3.56,-2.36,-2.20,-.03,.42,.05)
wide('Town_Front',(frontW,'Beam',(-3.55,-2.36,-.05),(3.55,-1.98,2.92),.032,6000),(minus(stone(sill),slab(-.72,.72,-3,-1.5,-1,2,.01)),'Stone',(-3.66,-2.46,-.05),(3.66,-2.12,.5),.045,500),
 (un(w1,w2,df,corner(-3.42,-2.24),corner(3.42,-2.24),k=0),'WoodDark',*F(-3.65,3.65,-.03,2.95),.022,2900),(un(s1,s2,k=0),'Blue',*F(-3.05,3.05,.95,2.2),.016,1700),(un(g1,g2,k=0),'Glass',*F(-2.7,2.7,1,2.15),.03,60),
 (un(*[box((x,-2.02,1.02),(.60,.09,.035),.02) for x in(-2.08,2.08)],k=0),'Wood',(-2.8,-2.2,.95),(2.8,-1.85,1.1),.022,200))
backS=slab(-3.56,3.56,2.20,2.36,-.03,.42,.05)
wide('Town_Back',(grooves(slab(-OX,OX,IY,OY,-.02,TOP,.05)),'Beam',(-3.55,1.98,-.05),(3.55,2.36,2.92),.036,3200),(stone(backS),'Stone',(-3.66,2.1,-.05),(3.66,2.46,.5),.05,400),(un(corner(-3.42,2.24),corner(3.42,2.24),k=0),'WoodDark',(-3.65,2.0,-.03),(3.65,2.45,2.95),.03,160))
def endW(a,lowly=False):
    side=lambda f:rot(f,a); top=.5 if lowly else 2.92; c=lowcut if lowly else (lambda f:f); w=grooves(slab(-IY,IY,-OX,-IX,-.02,TOP,.05) if lowly else minus(slab(-IY,IY,-OX,-IX,-.02,TOP,.05),hole2(0,-4,-3)))
    lo=(-3.75,-2.2,-.05) if a<0 else (2.95,-2.2,-.05); hi=(-2.95,2.2,top) if a<0 else (3.75,2.2,top); base=(side(c(stone(slab(-2.24,2.24,-3.56,-3.40,-.03,.42,.05)))),'Stone',lo,hi,.045,400)
    return ((side(c(w)),'Beam',lo,hi,.036,600),base) if lowly else ((side(w),'Beam',lo,hi,.034,3400),base,(side(wS),'WoodDark',lo,hi,.022,1000),(side(sS),'Blue',lo,hi,.018,800),(side(gS),'Glass',lo,hi,.03,40))
wide('Town_Left',*endW(-90)); wide('Town_Right',*endW(90)); wide('Town_LeftLow',*endW(-90,True)); wide('Town_RightLow',*endW(90,True))
wide('Town_FrontLow',(lowcut(frontW),'Beam',(-3.55,-2.36,-.05),(3.55,-1.98,.5),.034,900),(lowcut(minus(stone(sill),slab(-.72,.72,-3,-1.5,-1,2,.01))),'Stone',(-3.66,-2.46,-.05),(3.66,-2.12,.5),.045,400),(frame,'WoodDark',*F(-1.0,1.0,-.03,.5),.022,300))
wide('Town_BackLow',(lowcut(grooves(slab(-OX,OX,IY,OY,-.02,TOP,.05))),'Beam',(-3.55,1.98,-.05),(3.55,2.36,.5),.04,600),(lowcut(stone(backS)),'Stone',(-3.66,2.1,-.05),(3.66,2.46,.5),.05,300))
def shed(p): # the shingles of the porch
    y=p[:,1]+GY; z=2.86+.235*(y+2.45); c=(y+4.55)/.30; i=np.floor(c); w=(c-i); u=p[:,0]/.27+.5*(i%2); j=np.floor(u)
    d=(p[:,2]-z-.045*(1-w)-.014*hash2(i,j)+.012*np.clip((np.abs(u-j-.5)-.40)/.08,0,1)); d=np.maximum(d*.95,-(p[:,2]-z+.13)); return smax(d,smax(np.abs(p[:,0])-3.92-GX,np.maximum(-4.50-y,y+2.2),.04),.05)
prop('Town_Roof',(roof(4.12+GX,3.0+GY,2.52,5.75,3.35,'shake',.22),'Shake',*bx(4.4+GX,3.3+GY,2.1,6.0),.055,9000),(shed,'Shake',(-4.05-GX,-4.7-GY,2.0),(4.05+GX,-2.1-GY,3.1),.045,3600),
 (un(cone((-3.4,0,5.76),(3.4,0,5.76),.075),*[cone((s*3.35,0,5.7),(s*3.35,0,6.25),.05,.02) for s in(-1,1)],k=.02),'WoodDark',*bx(3.6,.2,5.6,6.3),.026,400),(stone(chim(-2.85,1.60,3.2,6.0,.36)),'Stone',(-3.5,.95,3.3),(-2.2,2.25,6.25),.045,400))
px=(-3.35,-1.31,1.31,3.35); PY=-3.66
wide('Town_Porch',(un(*[box((x,PY,1.17),(.085,.085,1.17),.025) for x in px],*[arc(a+.08,b-.08,PY,2.30,.42,0,.055) for a,b in zip(px[:-1],px[1:])],box((0,PY,2.34),(3.72,.10,.09),.025),*[box(((a+b)/2,PY,.72),((b-a)/2,.045,.04),.012) for a,b in((-3.35,-1.31),(1.31,3.35))],
  *[box((a+(b-a)*(i+.5)/5,PY,.36),(.045,.03,.36),.01) for a,b in((-3.35,-1.31),(1.31,3.35)) for i in range(5)],k=.008),'WoodDark',(-3.9,-3.95,-.03),(3.9,-3.4,2.55),.024,2800))

# ---------------------------------------------------------------- the town hall: an arcade below, one room and the bell above. 7.2 x 6
HX,HY=3.25,2.65
hp=[(x,y) for x in(-HX,-1.1,1.1,HX) for y in(-HY,HY)]+[(x,0) for x in(-HX,HX)]
prop('HallBase',(un(*[box((x,y,1.40),(.15,.15,1.40),.035) for x,y in hp],*[box((x,y,.12),(.21,.21,.12),.03) for x,y in hp],*[arc(a+.15,b-.15,y,2.80,.55,0,.07) for y in(-HY,) for a,b in((-HX,-1.1),(-1.1,1.1),(1.1,HX))],k=.012),'WoodDark',*bx(3.6,3.,-.03,2.95),.034,3200),
 (un(plank(-HX,HX,HY-.05,HY+.05,.05,2.75,22),k=0),'Beam',(-3.4,2.5,0),(3.4,2.8,2.85),.034,1500),(stone(slab(-3.5,3.5,-2.9,2.9,-.12,.055,.03)),'Stone',*bx(3.6,3.,-.15,.12),.07,900),lod=.3)
wall2=grooves(slab(-3.42,3.42,-2.82,2.82,2.86,5.45,.05),.30,.04)
fr2=un(*[box((x,y,4.15),(.13,.13,1.32),.03) for x in(-3.42,3.42) for y in(-2.82,2.82)],*[box((0,y,z),(3.58,.12,.11),.03) for y in(-2.86,2.86) for z in(2.90,5.42)],*[box((x,0,z),(.12,2.95,.11),.03) for x in(-3.46,3.46) for z in(2.90,5.42)],k=.01)
def win2(x,y=-2.86,z=4.25): f0,s0,g0=window(x,z,y); return f0,s0,g0
W2_=[win2(x) for x in(-2.2,0,2.2)]; S2_=[tuple(rot(f,a) for f in window(0,4.25,-3.46)) for a in(-90,90)]
tb=lambda x,y,z0,z1,r:box((x,y,(z0+z1)/2),(r,r,(z1-z0)/2),.02)
prop('HallTop',(wall2,'Beam',*bx(3.55,2.95,2.8,5.55),.045,4200),(un(fr2,*[w[0] for w in W2_],*[w[0] for w in S2_],k=0),'WoodDark',*bx(3.95,3.35,2.75,5.6),.030,5200),(un(*[w[1] for w in W2_],*[w[1] for w in S2_],k=0),'Blue',*bx(3.95,3.35,3.5,5.),.022,3600),
 (un(*[w[2] for w in W2_],*[w[2] for w in S2_],k=0),'Glass',*bx(3.8,3.2,3.6,4.9),.035,200),(roof(4.15,3.55,5.30,8.25,1.35,'shake',.22),'Shake',*bx(4.4,3.8,4.9,8.5),.050,7600),
 # the bell under its own roof
 (un(tb(0,0,7.6,8.95,.80),*[box((x,y,9.55),(.09,.09,.75),.02) for x in(-.70,.70) for y in(-.70,.70)],*[box((0,y,10.22),(.86,.08,.08),.02) for y in(-.74,.74)],*[box((x,0,10.22),(.08,.86,.08),.02) for x in(-.74,.74)],*[box((0,y,9.12),(.80,.04,.04),.01) for y in(-.74,.74)],*[box((x,0,9.12),(.04,.80,.04),.01) for x in(-.74,.74)],k=.01),'WoodDark',*bx(1.,1.,7.5,10.4),.034,1800),
 (roof(1.22,1.22,10.18,12.05,.04,'shake',.12),'Shake',*bx(1.4,1.4,9.95,12.3),.032,2200),
 (un(loft([(9.42,0,0,.36,.36),(9.50,0,0,.32,.32),(9.72,0,0,.22,.22),(9.92,0,0,.17,.17),(10.02,0,0,.05,.05)]),ell((0,0,9.40),(.07,.07,.09)),cone((0,0,10.0),(0,0,10.2),.03),k=.01),'Bronze',*bx(.45,.45,9.25,10.25),.024,700),
 (un(cone((0,0,11.95),(0,0,13.0),.022,.014),ell((0,0,12.25),(.09,.09,.09)),lambda p:np.maximum(np.maximum(np.abs(p[:,1])-.012,np.abs(p[:,2]-12.72)-.13+.10*np.clip(p[:,0]/.55,0,1)),np.maximum(.02-p[:,0],p[:,0]-.55)),k=0),'Brass',(-.15,-.15,11.9),(.65,.15,13.1),.018,400),
 # the scales over the arcade: here goods are weighed
 (un(cone((-.52,-3.02,3.30),(.52,-3.02,3.30),.024),cone((0,-3.02,3.30),(0,-3.02,3.48),.018),*[cone((s*.50,-3.02,3.30),(s*.50+a,-3.02,3.02),.007) for s in(-1,1) for a in(-.13,.13)],*[lambda p,s=s:np.maximum(np.hypot(np.hypot(p[:,0]-s*.50,p[:,1]+3.02)/.17,(p[:,2]-3.03)/.07)*.07-.07,p[:,2]-3.03) for s in(-1,1)],k=0),'Brass',(-.8,-3.25,2.9),(.8,-2.8,3.55),.012,900),lod=.22)

# ---------------------------------------------------------------- the tower of the castle, 5 x 5, 14 m with the flag
TX=2.3
ashlar=lambda p:(lambda side,u,v:(lambda j:(lambda u:(lambda i:np.minimum(np.minimum(u-i,1-u+i)*.62,np.minimum(v-j,1-v+j)*.38))(np.floor(u)))(u+.5*(j%2)))(np.floor(v)))(None,np.where(np.abs(p[:,0])>np.abs(p[:,1]),p[:,1],p[:,0])/.62,p[:,2]/.38)
stones=lambda p:box((0,0,1.75),(TX+.12*0,TX,1.78),.08)(p)-.10*np.clip((1.2-p[:,2])/3,0,1)-.045*np.clip(ashlar(p)/.09,0,1)**.5
logT=grooves(slab(-TX+.06,TX-.06,-TX+.06,TX-.06,3.45,6.55,.05),.32,.05)
hoard=lambda p:np.maximum(np.maximum(np.abs(p[:,0]),np.abs(p[:,1]))-2.72+.018*(np.abs(np.sin(np.where(np.abs(p[:,0])>np.abs(p[:,1]),p[:,1],p[:,0])*np.pi/.26))<.16),np.maximum(6.42-.10*(np.floor(np.where(np.abs(p[:,0])>np.abs(p[:,1]),p[:,1],p[:,0])/.26)%2)-p[:,2],p[:,2]-8.25))
loops=lambda p:np.minimum.reduce([np.maximum(np.maximum(np.abs(p[:,a]-x)-.10,np.abs(p[:,2]-7.55)-.26),2.4-np.abs(p[:,1-a])) for a in(0,1) for x in(-1.6,-.55,.55,1.6)]) 
dT,fT=door(.72,2.05,-TX-.06)
prop('Tower',(stones,'Stone',*bx(2.55,2.55,-.05,3.62),.050,6500),(logT,'Beam',*bx(2.35,2.35,3.4,6.6),.045,3400),(minus(hoard,loops),'Beam',*bx(2.85,2.85,6.25,8.35),.034,6500),(slab(-2.5,2.5,-2.5,2.5,6.9,8.2),'Soot',*bx(2.6,2.6,6.8,8.3),.2,60),
 (un(*[box((x,y,5.0),(.14,.14,1.6),.03) for x in(-2.22,2.22) for y in(-2.22,2.22)],*[cone((a*x,2.2*s,5.75),(a*x,2.66*s,6.42),.07) for x in(.7,1.9) for a in(-1,1) for s in(-1,1)],*[cone((2.2*s,a*x,5.75),(2.66*s,a*x,6.42),.07) for x in(.7,1.9) for a in(-1,1) for s in(-1,1)],*[box((0,s*2.70,z),(2.82,.07,.08),.02) for s in(-1,1) for z in(6.95,8.2)],*[box((s*2.70,0,z),(.07,2.82,.08),.02) for s in(-1,1) for z in(6.95,8.2)],k=.01),'WoodDark',*bx(2.9,2.9,3.3,8.35),.034,3800),
 (fT,'WoodDark',(-1.1,-2.75,-.03),(1.1,-2.1,2.5),.022,700),(dT,'Wood',(-.8,-2.6,0),(.8,-2.2,2.2),.016,900),(un(*[box((s*.36,-2.52,z),(.30,.016,.036),.012) for s in(1,-1) for z in(.62,1.62)],k=0),'Iron',(-.75,-2.6,.5),(.75,-2.4,1.75),.012,300),
 (un(*[box((x,y,4.9),(.07,.09,.34),.01) for x in(0,) for y in(-2.22,2.22)],*[box((x,0,4.9),(.09,.07,.34),.01) for x in(-2.22,2.22)],*[box((x,-2.33,2.6),(.06,.09,.28),.01) for x in(-1.5,1.5)],k=0),'Soot',*bx(2.45,2.45,2.2,5.3),.022,300),
 (roof(3.25,3.25,8.08,11.7,.05,'shake',.20),'Shake',*bx(3.5,3.5,7.7,12.),.048,6500),(cone((0,0,11.4),(0,0,14.4),.055,.032),'WoodDark',*bx(.12,.12,11.3,14.45),.026,160),
 ((lambda p:np.maximum(np.maximum(np.abs(p[:,1]-.10*np.sin(p[:,0]*3.4)*np.clip(p[:,0],0,1))-.016,np.maximum(.03-p[:,0],p[:,0]-1.75+.42*np.clip(1-np.abs(p[:,2]-13.80)/.24,0,1))),np.abs(p[:,2]-13.80)-.46)),'Crimson',(-.02,-.2,13.25),(1.85,.2,14.35),.024,900),
 ((lambda p:np.maximum(np.maximum(np.abs(p[:,1]-.10*np.sin(p[:,0]*3.4)*np.clip(p[:,0],0,1))-.021,np.maximum(.03-p[:,0],p[:,0]-1.70+.42*np.clip(1-np.abs(p[:,2]-13.80)/.24,0,1))),np.abs(p[:,2]-13.80)-.15)),'Flour',(-.02,-.2,13.55),(1.85,.2,14.05),.020,600),lod=.2)

# ---------------------------------------------------------------- the rampart, 4 m of it along X. The town is behind it (+Y)
prof=lambda z:np.interp(z,[0,.45,1.05,1.25],[1.75,1.42,.86,.62])
bank=lambda p:np.maximum(np.maximum((np.abs(p[:,1])-prof(p[:,2]))*.72-.05*np.sin(p[:,0]*np.pi/2*2+1)*np.sin(p[:,2]*4)-.030*np.sin(p[:,0]*np.pi*2+p[:,1]*5),p[:,2]-1.22-.03*np.sin(p[:,0]*np.pi)),np.maximum(np.abs(p[:,0])-2.04,-.35-p[:,2]))
def pales(z0,z1,n=14):
    s=4./n
    def f(p):
        i=np.clip(np.floor((p[:,0]+2)/s),0,n-1); x=p[:,0]+2-(i+.5)*s; k=.5*np.sin(i*2.3+1)+.5*np.sin(i*4.1); r=.130+.008*k; top=z1+.10*k; q=np.hypot(x,p[:,1]-.02*k); return np.maximum(np.maximum(q-r,(q*1.0+(p[:,2]-top)*.55)*.88),z0-p[:,2])
    return f
rails=lambda z:un(*[cone((-2.03,.17,q),(2.03,.17,q),.052) for q in z],k=0)
prop('Rampart',(bank,'Turf',(-2.1,-1.95,-.4),(2.1,1.95,1.4),.075,1300),(pales(.95,3.25),'Beam',(-2.05,-.2,.9),(2.05,.2,3.45),.034,3600),(rails((1.75,2.55)),'WoodDark',(-2.08,.05,1.6),(2.08,.3,2.7),.03,260),lod=.18)
prop('Palisade',(pales(-.25,2.75),'Beam',(-2.05,-.2,-.3),(2.05,.2,2.95),.034,3600),(rails((.75,1.95)),'WoodDark',(-2.08,.05,.6),(2.08,.3,2.1),.03,260),(stone(slab(-2.04,2.04,-.30,.30,-.3,.14,.08)),'Stone',(-2.1,-.4,-.3),(2.1,.4,.25),.06,360),lod=.18)

# the same wall where it climbs the hill of the castle: the pales stand upright, their feet follow the slope down to +X
climb=lambda f,s=.52:(lambda p:f(np.stack([p[:,0],p[:,1],p[:,2]+s*p[:,0]],1))*.88)
prop('PalisadeSlope',(climb(pales(-.55,2.75)),'Beam',(-2.05,-.2,-1.7),(2.05,.2,4.0),.034,3600),(climb(rails((.75,1.95))),'WoodDark',(-2.08,.05,-.5),(2.08,.3,3.2),.03,260),lod=.18)

# ---------------------------------------------------------------- the gate: 3.7 m wide and 3.2 m high, a guard room above
legs=un(*[box((s*x,y,1.75),(.15,.15,1.75),.03) for s in(-1,1) for x in(2.02,3.12) for y in(-1.30,1.30)],box((0,-1.30,3.42),(3.35,.15,.14),.03),box((0,1.30,3.42),(3.35,.15,.14),.03),*[box((s*x,0,3.42),(.13,1.45,.13),.03) for s in(-1,1) for x in(2.02,3.12)],*[cone((s*1.92,y,2.45),(s*1.20,y,3.32),.075) for s in(-1,1) for y in(-1.30,1.30)],k=.012)
prop('GateBase',(legs,'WoodDark',*bx(3.5,1.6,-.03,3.6),.036,3000),(un(*[grooves(slab(min(s*2.08,s*3.06),max(s*2.08,s*3.06),-1.24,1.24,-.02,3.36,.03),.30,.04) for s in(-1,1)],k=0),'Beam',*bx(3.2,1.4,-.05,3.45),.040,2600),
 # the leaves stand open inwards
 (un(*[lambda p,s=s:np.maximum(np.maximum(np.abs(p[:,0]-s*1.80)-.045-.0*p[:,1],np.abs(p[:,1]-2.10)-.86),np.abs(p[:,2]-1.62)-1.52)+.012*(np.abs(np.sin((p[:,1]-1.24)*np.pi/.215))<.14) for s in(-1,1)],k=0),'Wood',*bx(1.95,3.05,0,3.2),.026,1100),
 (un(*[box((s*1.80,2.10,z),(.075,.84,.05),.012) for s in(-1,1) for z in(.65,2.55)],k=0),'Iron',*bx(1.95,3.05,.5,2.7),.018,500),lod=.25)
up=grooves(slab(-3.30,3.30,-1.62,1.62,3.52,5.55,.04),.30,.045)
slits=lambda p:np.minimum.reduce([np.maximum(np.maximum(np.abs(p[:,0]-x)-.13,np.abs(p[:,2]-4.62)-.24),1.45-np.abs(p[:,1])) for x in(-2.3,-1.15,0,1.15,2.3)])
prop('GateTop',(minus(up,slits),'Beam',*bx(3.45,1.75,3.45,5.65),.040,4200),(slab(-3.1,3.1,-1.48,1.48,3.7,5.4),'Soot',*bx(3.2,1.6,3.6,5.5),.2,60),(un(*[box((x,y,4.5),(.12,.12,1.05),.03) for x in(-3.28,3.28) for y in(-1.6,1.6)],*[box((0,s*1.66,z),(3.42,.07,.08),.02) for s in(-1,1) for z in(3.60,5.48)],k=.01),'WoodDark',*bx(3.5,1.85,3.4,5.7),.032,1300),
 (roof(3.95,2.25,5.38,7.55,2.5,'shake',.20),'Shake',*bx(4.2,2.5,5.0,7.8),.048,5200),(un(cone((-2.5,0,7.56),(2.5,0,7.56),.065),*[cone((s*2.5,0,7.5),(s*2.5,0,8.0),.045,.018) for s in(-1,1)],k=.02),'WoodDark',*bx(2.7,.15,7.4,8.05),.026,300),lod=.22)

# ---------------------------------------------------------------- stalls of the market, 2.6 x 1.7, the buyer comes from -Y
stallwood=un(*[box((x,-.48,.45),(.05,.05,.45),.012) for x in(-1.15,1.15)],*[box((x,.62,1.22),(.05,.05,1.22),.012) for x in(-1.2,1.2)],*[box((x,-.72,1.05),(.045,.045,1.05),.012) for x in(-1.2,1.2)],plank(-1.24,1.24,-.62,.05,.86,.92,4,1),slab(-1.2,1.2,-.55,-.50,.12,.86,.01),box((0,.62,2.40),(1.32,.045,.05),.012),box((0,-.72,2.06),(1.32,.04,.045),.012),k=.004)
def awning(c): # five stripes, every second one of a different colour
    def f(p):
        t=np.clip((p[:,1]+.95)/1.75,0,1); z=2.12+.34*t-.05*np.sin(t*np.pi)+.012*np.sin(p[:,0]*7); hang=np.maximum(np.maximum(np.abs(p[:,1]+.95)-.014,np.abs(p[:,0])-1.42),np.maximum(p[:,2]-2.13,1.94-.05*np.abs(np.sin(p[:,0]*np.pi/.284))-p[:,2]))
        d=np.minimum(np.maximum(np.maximum(np.abs(p[:,2]-z)-.014,np.abs(p[:,1]+.075)-.88),np.abs(p[:,0])-1.42),hang); i=np.floor((p[:,0]+1.42)/.568); own=(i%2==c); e=np.abs(np.mod(p[:,0]+1.42,.568)-.284); return np.maximum(d,np.where(own,e-.284,.284-e+.001))
    return f
def stall(name,tone,*goods): prop(name,(stallwood,'Wood',*bx(1.4,.85,-.03,2.5),.022,2200),(awning(0),tone,*bx(1.5,1.0,1.8,2.55),.016,2600),(awning(1),'Canvas',*bx(1.5,1.0,1.8,2.55),.016,2600),*goods,lod=.3)
rollc=lambda x,y,z,l=.52,r=.075:cone((x,y-l/2,z+r),(x,y+l/2,z+r),r)
stall('StallCloth','Crimson',(un(*[rollc(-.95+.18*i,-.28,.92) for i in(0,3)],rollc(-.77,-.28,1.05),k=0),'Accent',(-1.15,-.6,.88),(-.2,.05,1.25),.014,500),(un(*[rollc(-.95+.18*i,-.28,.92) for i in(1,4)],k=0),'Blue',(-1.0,-.6,.88),(-.05,.05,1.15),.014,400),(un(*[rollc(-.95+.18*i,-.28,.92) for i in(2,)],rollc(-.42,-.28,1.05),k=0),'Yellow',(-.8,-.6,.88),(-.2,.05,1.25),.014,400),
 (un(*[pot((.28+.26*i,-.38+.22*(i%2),.92),.85) for i in range(4)],k=0),'Clay',(.1,-.62,.88),(1.2,.05,1.2),.012,1700),(un(*[cone((-1.05+.35*i,.60,2.36),(-1.05+.35*i,.60,1.86),.035,.055) for i in(0,2,5)],k=0),'HideB',(-1.2,.5,1.8),(1.0,.7,2.4),.016,500),(un(*[cone((-1.05+.35*i,.60,2.36),(-1.05+.35*i,.60,1.80),.030,.060) for i in(1,3,4,6)],k=0),'Yellow',(-1.0,.5,1.75),(1.2,.7,2.4),.016,500))
stall('StallFood','Herb',(un(*[bump(ell((-.95+.24*i,-.36+.18*(i%2),1.0),(.13,.10,.075)),lambda p:-.007*(np.abs(np.sin(p[:,0]*38))<.2)) for i in range(4)],k=0),'Bread',(-1.15,-.6,.88),(-.05,.05,1.12),.012,900),
 (cut(bump(loft([(.92,.45,-.28,.24,.19),(1.0,.45,-.28,.30,.23),(1.10,.45,-.28,.32,.25)]),lambda p:.008*np.sin(p[:,0]*40)*np.sin(p[:,2]*60)),loft([(.97,.45,-.28,.25,.19),(1.2,.45,-.28,.31,.24)]),k=.01),'Withy',(.05,-.6,.88),(.85,.05,1.15),.014,900),
 (un(*[ell((.45+.16*math.cos(a)*(k%2+.4),-.28+.12*math.sin(a),1.09),(.055,.055,.055)) for k,a in enumerate(np.arange(9)*.698)],k=0),'Accent',(.1,-.55,1.0),(.8,-.0,1.2),.013,700),(un(pot((1.02,-.36,.92),1.),k=0),'Clay',(.85,-.55,.88),(1.2,-.15,1.25),.012,500),
 (un(sack(-.85,.30,0,.9,10),sack(-.38,.34,0,.85,-25),k=0),'Sack',(-1.2,.05,-.03),(-.1,.62,.75),.024,1200),(un(*[cone((-.9+.3*i,.60,2.36),(-.9+.3*i,.60,2.02),.030,.045) for i in range(7)],k=0),'HerbDry',(-1.05,.5,1.95),(1.05,.7,2.4),.016,600))

# ---------------------------------------------------------------- the well of the square
prop('TownWell',(un(*[slab(-.78,.78,s*.70-.075,s*.70+.075,.02+.19*i,.19+.19*i,.03) for s in(-1,1) for i in range(5)],*[slab(s*.70-.075,s*.70+.075,-.78,.78,.115+.19*i*1.0-.095*0,.285+.19*i,.03) for s in(-1,1) for i in range(4)],k=0),'Beam',*bx(.92,.92,-.03,1.05),.028,1800),(slab(-.62,.62,-.62,.62,.35,.42),'Water',*bx(.7,.7,.3,.5),.06,40),
 (un(*[box((s*.86,0,1.18),(.07,.07,1.18),.02) for s in(-1,1)],cone((-1.05,0,1.72),(1.05,0,1.72),.07),cone((1.05,0,1.72),(1.05,.34,1.55),.022),*[box((s*.86,0,2.34),(.06,.78,.05),.015) for s in(-1,1)],k=.006),'WoodDark',*bx(1.2,.9,-.03,2.5),.026,1000),
 (roof(1.25,1.02,2.26,3.05,.95,'shake',.10),'Shake',*bx(1.4,1.2,2.05,3.2),.030,2200),(un(*[lambda p,x=x:np.maximum(np.abs(np.hypot(p[:,1],p[:,2]-1.72)-.085)-.013,np.abs(p[:,0]-x)-.10) for x in(0,)],cone((0,-.085,1.70),(0,-.085,1.16),.011),k=0),'Withy',(-.15,-.15,1.1),(.15,.15,1.85),.012,300),
 ((lambda p:tub(0,-.085,.15,.24)(p-V(0,0,.94))),'Wood',(-.22,-.32,.9),(.22,.15,1.24),.014,500),lod=.3)
SETS=dict(house=['Town_Front','Town_Back','Town_Left','Town_Right','Town_Roof','Town_Porch'],hall=['HallBase','HallTop'],gate=['GateBase','GateTop'])
if ARGS and ARGS[0] in SETS:
    stage.__globals__['RES']=(1300,950); obs=[]
    for n in SETS[ARGS[0]]: b=build(n,1.); b.vertex_groups.clear(); print('PART',n,len(b.data.polygons)); obs.append(b)
    H=max(v.co.z for o in obs for v in o.data.vertices); stage(obs,{'':((H*1.15,-H*2.5,H*1.15),(0,0,H*.45),38)},'v-t-'+ARGS[0]); sys.exit()
exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Town.fbx').replace('folk.json','town.json'))
