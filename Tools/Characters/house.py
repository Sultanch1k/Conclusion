"""The house one can walk into and the furniture for it. blender -b --factory-startup -P house.py -- [preview names|room]   (writes out/House.fbx, house.json)
The kit of village.py gives the shapes. Every part of the house keeps the middle of the house as its origin, the door looks to -Y."""
import sys,os
ARGS=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); sys.argv=['x','--']
exec(open(os.path.join(HERE,'village.py'),encoding='utf8').read().split('def clear():')[0])
PR.clear(); LOD.clear()
def prop(n,*subs,lod=0): P.part(n,['Hips'],*[tuple(s)+(None,None) for s in subs],slot='Prop'); LOD[n]=lod
# The kit draws a house of 6.9 x 4.5 m. People live in this one, so it is longer by 2*GX beside the door and deeper by 2*GY in the middle.
GX,GY,AX,AY=.60,.50,1.05,.90
def longer(f):
    def g(p):
        q=p.copy(); ax,ay=np.abs(p[:,0]),np.abs(p[:,1])
        q[:,0]=np.sign(p[:,0])*(ax-np.clip(ax-AX,0,GX)); q[:,1]=np.sign(p[:,1])*(ay-np.clip(ay-AY,0,GY)); return f(q)
    return g
far=lambda v:tuple(c+(g if c>a else -g if c<-a else 0) for c,a,g in zip(v,(AX,AY,9),(GX,GY,0)))
def wide(n,*subs): prop(n,*[(longer(s[0]),s[1],far(s[2]),far(s[3]))+tuple(s[4:]) for s in subs])
rot=lambda f,a:(lambda p,M=R('Z',-a):f(p@M.T)) # turns a shape about the vertical by a degrees
move=lambda f,x,y,z=0:(lambda p:f(p-V(x,y,z)))
minus=lambda a,*b:(lambda p:np.maximum(a(p),-np.minimum.reduce([q(p) for q in b])))
slab=lambda x0,x1,y0,y1,z0,z1,r=.0:box(((x0+x1)/2,(y0+y1)/2,(z0+z1)/2),((x1-x0)/2,(y1-y0)/2,(z1-z0)/2),r)

# ---------------------------------------------------------------- the house: half 3.46 x 2.26, walls 0.2 thick
OX,OY,T,TOP=3.46,2.26,.20,2.84
IX,IY=OX-T,OY-T
opening=slab(-.64,.64,-3,-1.5,-.2,2.12,.02)
hole2=lambda x,y0,y1:slab(x-.50,x+.50,y0,y1,1.04,2.08,.03)
clay=lambda f:bump(f,lump(.012))
front=clay(minus(slab(-OX,OX,-OY,-IY,-.02,TOP,.05),opening,hole2(-2.08,-3,-1.5),hole2(2.08,-3,-1.5)))
wide('House_Front',(front,'Lime',(-3.55,-2.36,-.05),(3.55,-1.98,2.92),.034,5200),
 (minus(clay(slab(-3.56,3.56,-2.36,-2.20,-.03,.51,.05)),slab(-.72,.72,-3,-1.5,-1,2,.01)),'Dado',(-3.66,-2.46,-.05),(3.66,-2.12,.6),.045,500),
 (un(w1,w2,df,k=0),'WoodDark',*F(-2.95,2.95,-.03,2.4),.020,2600),(un(s1,s2,k=0),'Shutter',*F(-3.05,3.05,.95,2.2),.016,1700),(un(g1,g2,k=0),'Glass',*F(-2.7,2.7,1,2.15),.03,60),
 (un(*[box((x,-2.02,1.02),(.60,.09,.035),.02) for x in(-2.08,2.08)],k=0),'Wood',(-2.8,-2.2,.95),(2.8,-1.85,1.1),.022,200))
wide('House_Back',(clay(slab(-OX,OX,IY,OY,-.02,TOP,.05)),'Lime',(-3.55,1.98,-.05),(3.55,2.36,2.92),.05,1600),(clay(slab(-3.56,3.56,2.20,2.36,-.03,.51,.05)),'Dado',(-3.66,2.1,-.05),(3.66,2.46,.6),.05,400))
# a small window in each end wall
wS,sS,gS=window(0,1.56,-3.50)
def end(a):
    side=lambda f:rot(f,a); w=clay(minus(slab(-IY,IY,-OX,-IX,-.02,TOP,.05),hole2(0,-4,-3))); lo=(-3.75,-2.2,-.05) if a<0 else (2.95,-2.2,-.05); hi=(-2.95,2.2,2.92) if a<0 else (3.75,2.2,2.92)
    return (side(w),'Lime',lo,hi,.034,3000),(side(clay(slab(-2.24,2.24,-3.56,-3.40,-.03,.51,.05))),'Dado',lo,hi,.045,400),(side(wS),'WoodDark',lo,hi,.022,1000),(side(sS),'Shutter',lo,hi,.018,800),(side(gS),'Glass',lo,hi,.03,40)
wide('House_Left',*end(-90)); wide('House_Right',*end(90))
# what is left of a wall while the camera looks over it
CUT=.44
lowcut=lambda f:(lambda p:np.maximum(f(p),p[:,2]-CUT))
frame=lambda p:np.maximum(df(p),p[:,2]-CUT)
wide('House_FrontLow',(lowcut(front),'Lime',(-3.55,-2.36,-.05),(3.55,-1.98,.5),.034,700),(lowcut(minus(clay(slab(-3.56,3.56,-2.36,-2.20,-.03,.51,.05)),slab(-.72,.72,-3,-1.5,-1,2,.01))),'Dado',(-3.66,-2.46,-.05),(3.66,-2.12,.5),.045,400),(frame,'WoodDark',*F(-1.0,1.0,-.03,.5),.022,300))
wide('House_BackLow',(lowcut(clay(slab(-OX,OX,IY,OY,-.02,TOP,.05))),'Lime',(-3.55,1.98,-.05),(3.55,2.36,.5),.045,400),(lowcut(clay(slab(-3.56,3.56,2.20,2.36,-.03,.51,.05))),'Dado',(-3.66,2.1,-.05),(3.66,2.46,.5),.05,300))
def endlow(a):
    side=lambda f:rot(f,a); lo=(-3.75,-2.2,-.05) if a<0 else (2.95,-2.2,-.05); hi=(-2.95,2.2,.5) if a<0 else (3.75,2.2,.5)
    return (side(lowcut(slab(-IY,IY,-OX,-IX,-.02,TOP,.05))),'Lime',lo,hi,.045,400),(side(lowcut(clay(slab(-2.24,2.24,-3.56,-3.40,-.03,.51,.05)))),'Dado',lo,hi,.045,300)
wide('House_LeftLow',*endlow(-90)); wide('House_RightLow',*endlow(90))
wide('House_Floor',(bump(slab(-3.36,3.36,-2.16,2.16,-.06,.03,.01),lambda p:.006*np.sin(p[:,0]*3.1)*np.sin(p[:,1]*4.3)),'Floor',(-3.45,-2.25,-.1),(3.45,2.25,.1),.055,900),(slab(-.62,.62,-2.42,-1.98,-.05,.045,.02),'WoodDark',(-.75,-2.5,-.1),(.75,-1.9,.12),.02,200))
def eave(p):
    y=p[:,1]+GY; z=2.86+.235*(y+2.45); c=(y+4.55)/.55; fr=c-np.floor(c); x=p[:,0]
    d=p[:,2]-z-.05*(1-fr)**1.5-.012*np.sin(x*27)-.009*np.sin(x*61)-.03*np.sin(x*1.1)**2; d=np.maximum(d*.95,-(p[:,2]-z+.17))
    return smax(d,smax(np.abs(x)-3.92-GX,np.maximum(-4.56-y,y+2.2),.06),.08)
prop('House_Roof',(roof(4.12+GX,3.0+GY,2.52,5.3,2.5,'thatch'),'Thatch',*bx(4.4+GX,3.3+GY,2.1,5.6),.06,8000),(eave,'Thatch',(-4.05-GX,-4.7-GY,2.0),(4.05+GX,-2.1-GY,3.1),.05,3200),(un(ridge(2.5,5.3,11),k=0),'Wood',*bx(2.7,.6,4.8,5.7),.022,1000),(un(chim(-2.85,1.60,3.2,5.6),k=0),'Lime',(-3.4,1.05,3.3),(-2.3,2.15,5.8),.04,300))
wide('House_Porch',(posts,'Wood',(-3.9,-3.95,-.03),(3.9,-3.4,2.55),.026,2200))
# the leaf turns about its left edge, the origin is the hinge
prop('House_Door',(move(d1,.62,2.30),'Wood',(-.1,-.25,0),(1.34,.12,2.2),.014,1000),(un(*[box((.10,-.08,z),(.16,.022,.035),.01) for z in(.55,1.65)],ell((1.10,-.13,1.05),(.045,.05,.045)),ell((1.10,.05,1.05),(.045,.05,.045)),k=0),'Iron',(-.1,-.25,.45),(1.3,.15,1.75),.012,260))

def pot(c,s): x,y,z=c; f=loft([(z,x,y,.06*s,.06*s),(z+.09*s,x,y,.115*s,.115*s),(z+.17*s,x,y,.105*s,.105*s),(z+.225*s,x,y,.062*s,.062*s),(z+.262*s,x,y,.082*s,.082*s)]); return cut(f,cone((x,y,z+.2*s),(x,y,z+.34*s),.050*s,.050*s),k=.01)
# ---------------------------------------------------------------- the stove of the house, 1.75 x 1.55, the mouth looks to -Y
mouth=lambda p:np.maximum(arch(.33,.98,-1.4,.25)(p),.80-p[:,2])
low=lambda p:np.maximum(arch(.30,.36,-1.4,-.2)(p),.05-p[:,2])
prop('Hearth',(cut(cut(bump(un(slab(-.86,.86,-.62,.76,0,1.36,.10),slab(-.80,.80,-.10,.76,1.2,1.62,.10),slab(-.42,.42,-.05,.70,1.5,2.70,.12),slab(-.92,.92,-.70,-.40,.68,.80,.04),k=.12),lump(.010,1.5)),mouth,k=.04),low,k=.04),'Lime',*bx(1.0,.85,-.05,2.8),.034,4200),
 (minus(slab(-.90,.90,-.72,.78,-.03,.16,.04),low),'Dado',*bx(1.0,.85,-.05,.25),.034,400),
 (lambda p:smax(np.maximum(arch(.43,.98,-.68,-.52)(p),-arch(.335,.98,-2,2)(p)),.79-p[:,2],.02),'Accent',(-.5,-.75,.74),(.5,-.45,1.5),.020,600),
 (un(cone((-.2,-.15,.86),(.22,.05,.87),.065),cone((.2,-.2,.86),(-.15,.1,.89),.06),ell((0,-.02,.84),(.24,.16,.05)),k=.01),'Ember',(-.4,-.35,.76),(.4,.3,1.0),.020,300),(slab(-.32,.32,.18,.24,.80,1.3,.01),'Soot',(-.4,.1,.75),(.4,.3,1.35),.03,40),
 (un(*[cone((-.18+.12*i,-.45,.13+.02*(i%2)),(-.16+.12*i,.0,.13),.05) for i in range(4)],k=0),'Log',(-.3,-.55,.05),(.3,.1,.25),.018,300),
 (un(*[ell((x,-.60,.62+.0*x),(.05,.012,.05)) for x in(-.66,-.52,.52,.66)],*[ell((x,-.605,1.14),(.045,.012,.045)) for x in(-.62,.62)],*[cone((x,-.615,1.02),(x,-.615,1.22),.014) for x in(-.74,-.5,.5,.74)],k=0),'Shutter',(-.9,-.68,.5),(.9,-.52,1.3),.012,700),
 (un(pot((.55,.05,1.62),1.0),ell((-.52,.12,1.73),(.13,.13,.12)),k=0),'Clay',(-.75,-.1,1.55),(.8,.35,1.95),.014,500))

# ---------------------------------------------------------------- furniture
leg=lambda x,y,h,r=.045:tube([(x,y,0),(x,y,h*.18),(x,y,h*.30),(x,y,h*.62),(x,y,h*.72),(x,y,h)],[r*1.05,r*.78,r*1.2,r*.8,r*1.15,r])
loaf1=bump(ell((-.38,.06,.86),(.17,.13,.085)),lambda p:-.008*(np.abs(np.sin(p[:,0]*38))<.2))
bowl=lambda x,y,z,r:cut(ell((x,y,z+.02),(r,r,r*.62)),ell((x,y,z+.07),(r*.86,r*.86,r*.60)),k=.008)
prop('Table',(un(*[box((0,-.30+.20*i,.765),(.80,.094,.026),.010) for i in range(4)],*[leg(x,y,.74) for x in(-.68,.68) for y in(-.29,.29)],*[box((0,y,.67),(.66,.022,.055),.01) for y in(-.29,.29)],*[box((x,0,.67),(.022,.28,.055),.01) for x in(-.68,.68)],k=.005),'Wood',*bx(.86,.46,-.03,.85),.018,2200),
 (lambda p:np.maximum(np.abs(p[:,0])-.24,np.maximum(np.minimum(np.maximum(np.abs(p[:,2]-.797)-.007,np.abs(p[:,1])-.42),np.maximum(np.abs(np.abs(p[:,1])-.412)-.008,np.maximum(.56-p[:,2],p[:,2]-.80))),-9)),'Linen',(-.3,-.45,.5),(.3,.45,.85),.012,500),
 (lambda p:np.maximum(np.abs(p[:,0])-.243,np.maximum(np.abs(np.abs(p[:,1])-.412)-.011,np.minimum(np.abs(p[:,2]-.60)-.012,np.abs(p[:,2]-.65)-.006))),'Accent',(-.3,-.45,.55),(.3,.45,.70),.009,300),
 (loaf1,'Bread',(-.6,-.12,.75),(-.15,.25,.97),.012,400),(un(bowl(.42,-.08,.80,.13),pot((.52,.20,.79),.75),k=0),'Clay',(.2,-.25,.75),(.7,.35,1.02),.011,900))
prop('Bench',(un(box((0,0,.45),(.75,.17,.028),.012),*[box((x,0,.22),(.030,.14,.22),.012,R('Y',4*np.sign(x))) for x in(-.55,.55)],box((0,0,.20),(.56,.022,.035),.01),k=.008),'Wood',*bx(.82,.22,-.03,.5),.016,900),
 (bump(box((0,0,.487),(.60,.155,.014),.012),lambda p:.0),'ClothC',*bx(.68,.2,.46,.51),.012,200),(un(*[box((x,0,.490),(.022,.157,.014),.006) for x in(-.5,-.36,.36,.5)],k=0),'Accent',*bx(.6,.2,.465,.515),.010,250))
shelf=[box((0,.02,z),(.56,.17,.016),.008) for z in(.92,1.24,1.56)]
prop('Cupboard',(un(*[box((x,0,.92),(.026,.20,.92),.012) for x in(-.58,.58)],box((0,.185,.95),(.56,.012,.86),.006),box((0,0,.45),(.56,.19,.40),.012),box((0,0,1.86),(.64,.22,.035),.015),box((0,0,.88),(.60,.21,.022),.01),*shelf,k=.004),'Wood',*bx(.7,.26,-.03,1.95),.018,2400),
 (un(*[box((s*.275,-.197,.46),(.25,.014,.33),.012) for s in(-1,1)],k=0),'Shutter',(-.6,-.23,.1),(.6,-.17,.85),.014,400),(un(*[ell((s*.06,-.222,.48),(.02,.02,.02)) for s in(-1,1)],k=0),'Brass',(-.1,-.26,.44),(.1,-.2,.52),.008,80),
 (un(*[lambda p,x=x,z=z:np.maximum(np.hypot(p[:,0]-x,(p[:,2]-z))-.125,np.abs(p[:,1]-.115+.25*(p[:,2]-z)*.5)-.012) for z in(1.075,1.395) for x in(-.38,-.10,.18,.44)],k=0),'Linen',(-.6,.02,.92),(.62,.2,1.56),.011,1500),
 (un(*[lambda p,x=x,z=z:np.maximum(np.abs(np.hypot(p[:,0]-x,(p[:,2]-z))-.088)-.014,np.abs(p[:,1]-.105+.25*(p[:,2]-z)*.5)-.012) for z in(1.075,1.395) for x in(-.38,-.10,.18,.44)],k=0),'Accent',(-.6,.0,.92),(.62,.2,1.56),.009,1500),
 (un(pot((-.36,-.02,1.578),.85),pot((-.08,.0,1.578),.7),pot((.24,-.02,1.578),.95),bowl(-.2,-.04,.905,.10),k=0),'Clay',(-.55,-.16,.88),(.45,.14,1.88),.011,1300))
def weave(p,a,b): return np.maximum(np.maximum(np.abs(p[:,0])-a,np.abs(p[:,1])-b),np.abs(p[:,2]-.012-.004*np.sin(p[:,0]*9)*np.sin(p[:,1]*8))-.010)
dia=lambda p,s:np.abs(np.mod(p[:,0]+s/2,s)-s/2)+np.abs(p[:,1])*.75
prop('Rug',(lambda p:weave(p,1.10,.70),'Accent',(-1.2,-.8,-.02),(1.2,.8,.06),.018,700),
 (lambda p:np.maximum(weave(p,1.02,.62)-.0025,np.minimum(np.abs(dia(p,.51)-.30)-.045,np.abs(np.abs(p[:,1])-.585)-.022)),'Trim',(-1.1,-.7,-.02),(1.1,.7,.06),.013,2600),
 (lambda p:np.maximum(weave(p,1.02,.62)-.0032,dia(p,.51)-.13),'ClothA',(-1.1,-.7,-.02),(1.1,.7,.06),.013,900),
 (un(*[cone((s*1.10,-.66+.12*i,.012),(s*1.19,-.66+.12*i+.01*(i%3-1),.008),.010) for s in(-1,1) for i in range(12)],k=0),'Linen',(-1.25,-.75,-.01),(1.25,.75,.04),.010,900))
lid2=lambda p:np.maximum(np.hypot((p[:,1])/.32,(p[:,2]-.50)/.17)*.17-.17,np.maximum(np.abs(p[:,0])-.60,.505-p[:,2]))
prop('Trunk',(un(box((0,0,.29),(.575,.295,.215),.02),lid2,k=.004),'Shutter',*bx(.66,.36,.03,.72),.018,1000),(un(*[box((x,0,.045),(.05,.30,.045),.015) for x in(-.46,.46)],k=0),'WoodDark',*bx(.6,.36,-.02,.12),.018,120),
 (un(*[lambda p,x=x:np.maximum(np.abs(p[:,0]-x)-.030,np.minimum(np.maximum(lid2(p)-.012,.50-p[:,2]),box((0,0,.29),(1,.308,.225),.02)(p))) for x in(-.42,.42)],box((0,-.31,.49),(.06,.018,.075),.015),k=0),'Iron',*bx(.7,.38,.04,.72),.014,900),
 (un(*[ell((x+.085*np.cos(a),-.300,.29+.085*np.sin(a)),(.040,.010,.040)) for x in(-.21,.21) for a in np.arange(6)*np.pi/3],k=0),'Trim',(-.4,-.33,.15),(.4,-.28,.43),.009,900),(un(*[ell((x,-.303,.29),(.035,.012,.035)) for x in(-.21,.21)],k=0),'Accent',(-.3,-.33,.22),(.3,-.28,.36),.008,160))
prop('Candle',(un(cone((0,0,.03),(0,0,1.18),.022,.018),*[cone((.0,0,.16),(.20*np.cos(a),.20*np.sin(a),.02),.018) for a in(.5,2.6,4.7)],cone((-.17,0,1.18),(.17,0,1.18),.014),*[ell((x,0,1.20+.03*(x==0)),(.055,.055,.014)) for x in(-.17,0,.17)],k=.012),'Iron',*bx(.26,.26,-.01,1.28),.011,1200),
 (un(*[cone((x,0,1.22+.03*(x==0)),(x,0,1.34+.05*(x==0)),.021) for x in(-.17,0,.17)],k=0),'Linen',(-.22,-.05,1.2),(.22,.05,1.45),.009,300),(un(*[ell((x,0,1.395+.055*(x==0)),(.013,.013,.034)) for x in(-.17,0,.17)],k=0),'Ember',(-.2,-.04,1.33),(.2,.04,1.52),.006,200))
petal=lambda c,r,n:un(*[ell((c[0]+r*np.cos(a),c[1]+r*.35*np.sin(a),c[2]+r*np.sin(a)),(r*.72,r*.5,r*.72)) for a in np.arange(n)*2*np.pi/n],k=.004)
heads=[((.02,-.03,.78),.05),((-.12,.02,.70),.045),((.13,.04,.72),.045),((-.05,.08,.88),.04),((.10,-.06,.60),.04)]
prop('Vase',(cut(loft([(0,0,0,.09,.09),(.10,0,0,.15,.15),(.22,0,0,.155,.155),(.34,0,0,.09,.09),(.40,0,0,.115,.115)]),cone((0,0,.30),(0,0,.5),.075,.08),k=.01),'Clay',*bx(.2,.2,-.02,.45),.013,900),
 (lambda p:np.maximum(np.abs(np.hypot(p[:,0],p[:,1])-.152)-.016,np.abs(p[:,2]-.17-.012*np.sin(np.arctan2(p[:,1],p[:,0])*9))-.010),'Linen',*bx(.2,.2,.1,.25),.009,500),
 (un(*[cone((h0[0]*.2,h0[1]*.2,.34),h0,.009) for h0,_ in heads],*[ell((.09*np.cos(a),.09*np.sin(a),.52+.05*(i%2)),(.055,.022,.10)) for i,a in enumerate(np.arange(6)*1.05)],k=.006),'LeafGreen',(-.25,-.22,.32),(.25,.22,.92),.010,900),
 (un(*[petal(h0,r0,5) for h0,r0 in heads[:3]],k=0),'Accent',(-.25,-.15,.6),(.25,.12,.9),.010,900),(un(*[petal(h0,r0,5) for h0,r0 in heads[3:]],k=0),'Trim',(-.2,-.15,.5),(.25,.18,.98),.010,500))
def pelt(p):
    x,y=np.abs(p[:,0]),p[:,1]; body=np.hypot(x/.52,(y-.02)/.80)-1; a=np.hypot((x-.62)/.30,(y+.42)/.17)-1; b=np.hypot((x-.60)/.30,(y-.52)/.17)-1; h0=np.hypot(x/.20,(y+.92)/.22)-1
    d=smin(smin(smin(body*.5,a*.17,.12),b*.17,.12),h0*.2,.10)+.012*np.sin(np.arctan2(y,p[:,0])*23); return np.maximum(d,np.abs(p[:,2]-.018-.012*np.clip(-d*4,0,1))-.016)
prop('Pelt',(bump(pelt,lambda p:.006*np.sin(p[:,0]*31+3*np.sin(p[:,1]*9))*np.sin(p[:,1]*27)),'Fur',(-1.0,-1.2,-.02),(1.0,.9,.08),.020,3000),(un(bump(ell((0,-.98,.085),(.15,.19,.10)),lump(.004,6)),*[ell((s*.10,-.86,.17),(.042,.025,.045)) for s in(-1,1)],k=.03),'Fur',(-.22,-1.22,-.02),(.22,-.75,.25),.013,700),(un(ell((0,-1.165,.085),(.035,.03,.028)),*[ell((s*.062,-1.09,.145),(.015,.015,.015)) for s in(-1,1)],k=0),'Soot',(-.12,-1.24,.04),(.12,-1.05,.19),.008,160))
prop('Rack',(un(*[cone((x,.06,0),(x,.10,1.42),.036,.030) for x in(-.52,.52)],*[box((0,.085,z),(.56,.022,.045),.012) for z in(.42,1.18)],*[box((x,-.02,.03),(.035,.20,.030),.012) for x in(-.52,.52)],*[cone((x,.06,1.19),(x,-.05,1.22),.014) for x in(-.40,-.20,.02,.24,.42)],k=.006),'Wood',*bx(.62,.26,-.03,1.5),.016,1500),
 (un(lambda p:np.maximum(np.abs(np.hypot(p[:,0]+.95,p[:,2]-.72)-.66)-.012,np.maximum(np.abs(p[:,1]+.01)-.012,np.maximum(.20-p[:,2],p[:,2]-1.10))),k=0),'Iron',(-.5,-.05,.15),(-.2,.05,1.15),.010,500),(un(tube([(-.40,-.01,1.09),(-.42,-.01,1.17),(-.46,-.01,1.27)],[.020,.018,.022]),cone((-.50,-.01,1.10),(-.31,-.01,1.10),.012),k=.004),'Brass',(-.55,-.06,1.03),(-.25,.05,1.33),.009,300),
 (un(tube([(.20,-.03,.16),(.36,-.03,.42),(.38,-.03,.74),(.36,-.03,1.06),(.20,-.03,1.34)],[.012,.020,.024,.020,.012]),k=0),'Withy',(.1,-.08,.1),(.45,.03,1.4),.011,500),(cone((.20,-.03,.18),(.20,-.03,1.32),.005),'Linen',(.18,-.05,.15),(.22,-.01,1.36),.006,60),
 (un(cone((-.05,-.02,.10),(-.05,-.02,1.30),.016),k=0),'WoodDark',(-.1,-.06,.05),(0,.03,1.34),.010,200),(un(lambda p:np.maximum(np.hypot((p[:,0]+.05)*1.0,(p[:,2]-1.18))-.115,np.maximum(np.abs(p[:,1]+.02)-.014,-.045-p[:,0])),k=0),'Iron',(-.1,-.06,1.02),(.1,.03,1.34),.009,300))
prop('Corner',(un(*[cone((x,y,0),(x,y,.80),.028) for x in(-.36,.36) for y in(-.16,.16)],box((0,0,.81),(.42,.21,.022),.01),box((0,0,.62),(.38,.18,.012),.006),box((0,.185,1.38),(.30,.020,.34),.012),box((0,.15,1.05),(.36,.05,.018),.008),k=.004),'WoodDark',*bx(.5,.26,-.03,1.76),.015,1600),
 (box((0,.158,1.40),(.235,.008,.275),.004),'Trim',(-.27,.13,1.1),(.27,.18,1.7),.012,60),(un(ell((0,.150,1.44),(.115,.010,.135)),box((0,.150,1.22),(.15,.008,.10),.05),k=.02),'Accent',(-.2,.12,1.1),(.2,.17,1.6),.010,300),(un(ell((0,.140,1.475),(.055,.010,.068)),k=0),'Skin',(-.08,.12,1.38),(.08,.16,1.56),.008,120),
 (lambda p:np.maximum(np.minimum(np.maximum(np.abs(np.abs(p[:,0])-.345-.03*np.sin((p[:,2]-1)*5))-.055,np.maximum(.98-p[:,2],p[:,2]-1.74)),np.maximum(np.abs(p[:,2]-1.74-.03*np.cos(p[:,0]*6))-.05,np.abs(p[:,0])-.40)),np.abs(p[:,1]-.145)-.010),'Linen',(-.5,.1,.95),(.5,.2,1.85),.011,900),
 (lambda p:np.maximum(np.abs(np.abs(p[:,0])-.345-.03*np.sin((p[:,2]-1)*5))-.050,np.maximum(np.minimum(np.abs(p[:,2]-1.05)-.018,np.minimum(np.abs(p[:,2]-1.12)-.009,np.abs(p[:,2]-1.17)-.009)),np.abs(p[:,1]-.145)-.013)),'Accent',(-.5,.1,.98),(.5,.2,1.22),.008,500),
 (un(cone((.0,-.04,.835),(.0,-.04,.92),.030),k=0),'Clay',(-.06,-.1,.82),(.06,.02,.96),.009,120),(ell((0,-.04,.965),(.013,.013,.032)),'Ember',(-.03,-.07,.92),(.03,-.01,1.01),.006,60),(un(ell((-.24,-.02,.86),(.10,.08,.045)),k=0),'Bread',(-.36,-.12,.81),(-.12,.08,.92),.010,160))
NEW=dict(Clay='B0643F',Accent='A8392C',Trim='D2A24E',Floor='A9825A',ClothA='2F6470',ClothB='7E3340',ClothC='46703F',Bread='C98B4B',Fur='5A4333',LeafGreen='5F8A42',Skin='E3AE85')
for m,c in NEW.items():
    if m not in COLORS: COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)

def clear():
    for l in [x for x in bpy.data.objects if x.type in('LIGHT','CAMERA')]: bpy.data.objects.remove(l)
sc=bpy.context.scene; RES=(1500,900); stage.__globals__["RES"]=RES
HOUSE=[n for n in PR if n.startswith('House_') and not n.endswith('Low')]
def make(n):
    b=build(n,1.); b.vertex_groups.clear(); print('PART',n,len(b.data.polygons),[round(x,2) for x in b.dimensions]); return b
if ARGS and ARGS[0]=='room':
    skip=ARGS[1:] or ['House_Front','House_Roof','House_Porch','House_Door','House_Right']
    put=dict(Hearth=(-2.85,1.60,0),Table=(1.35,.95,0),Bench=(1.35,.20,0),Cupboard=(.35,2.30,0),Rug=(-.2,-.6,0),Trunk=(-3.2,-2.0,0),Candle=(3.3,2.05,0),Vase=(3.3,-2.2,0),Corner=(3.2,2.30,0))
    obs=[make(n) for n in HOUSE if n not in skip]
    for n,(x,y,a) in put.items(): b=make(n); b.location=(x,y,.03); b.rotation_euler.z=math.radians(a); obs.append(b)
    stage(obs,{'':((4.2,-8.6,6.6),(0,.1,.7),36)},'v-room'); sys.exit()
if ARGS and ARGS[0]=='icons':
    # The same three quarter view on nothing, for the cards of the build window.
    want=dict(b_House=None,b_Table='Table',b_Seat='Bench',b_Hearth='Hearth',b_Cupboard='Cupboard',b_Trunk='Trunk',b_Rug='Rug',b_Candle='Candle',b_Vase='Vase',b_Pelt='Pelt',b_Rack='Rack',b_Corner='Corner')
    sc.render.film_transparent=True; stage.__globals__['RES']=(256,256); stage.__globals__['OUT']=TEX+'icons/'
    os.makedirs(TEX+'icons',exist_ok=True)
    for icon,n in want.items():
        if len(ARGS)>1 and icon not in ARGS: continue
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        obs=[make(n)] if n else [make(q) for q in HOUSE if not q.endswith('Low')]
        if not n: next(o for o in obs if o.name.startswith('House_Door')).location=(-.62,-2.30-GY,0)
        bpy.context.view_layer.update()
        P0=np.array([o.matrix_world@v.co for o in obs for v in o.data.vertices]); lo,hi=P0.min(0),P0.max(0); mid=(lo+hi)/2; d=V(.52,-.95,.62); d/=np.linalg.norm(d)
        if not n: d=V(.45,-1,.36); d/=np.linalg.norm(d)
        if n in('Rug','Pelt'): d=V(.3,-.7,.95); d/=np.linalg.norm(d)
        u=np.cross(V(0,0,1),d); u/=np.linalg.norm(u); w=np.cross(d,u); q=P0-mid; half_=max(np.abs(q@u).max(),np.abs(q@w).max()); far=half_*1.12/math.tan(math.radians(14))
        cm=((q@w).max()+(q@w).min())/2; mid=mid+w*cm
        stage(obs,{'':(tuple(mid+d*(far+half_*.4)),tuple(mid),18/math.tan(math.radians(14)))},icon)
    sys.exit()
if ARGS:
    x=0; obs=[]
    for n in ARGS:
        b=make(n); lo=min(v.co.x for v in b.data.vertices); hi=max(v.co.x for v in b.data.vertices); b.location.x=x-lo; x+=hi-lo+.35; obs.append(b)
    H=max(b.dimensions.z for b in obs); stage(obs,{'':((x/2-x*.30,-1.5*max(x,H*1.3),H*.9+.4),(x/2,0,H*.42),42)},'v-'+ARGS[0]); sys.exit()
obs=[make(n) for n in PR]
bpy.ops.export_scene.fbx(filepath=TEX+'House.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(COLORS,open(TEX+'house.json','w'),indent=1); print('PART done')
