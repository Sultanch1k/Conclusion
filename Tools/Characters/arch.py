"""Block 65: what stands between the houses. A landmark for the square of every capital, gardens, trees, lamps, seats.
blender -b --factory-startup -P arch.py   (writes out/Arch.fbx, arch.json).   Z is up, the front looks to -Y, nought is on the ground."""
import os
_H=os.path.dirname(os.path.abspath(__file__))
_T=open(os.path.join(_H,'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
PR.clear(); LOD.clear()
_R=open(os.path.join(_H,'relic.py'),encoding='utf8').read(); exec(_R[_R.index('ang=lambda'):_R.index('# ---- the golden mace')])
for m,c in dict(A65Gold='E2AC3F',A65Bronze='8C6A35',A65Marble='C9A99A',A65Pale='E9E1D2',A65Stone='A39B8E',A65StoneDark='7C756B',A65Wood='8A5C36',A65Dark='4E3423',A65White='F2EBDD',A65Green='3F7D5E',A65Shake='7D6A55',A65Water='5FB4C9',A65Tile='2E7F92',A65Leaf='5E9440',A65LeafB='47793A',A65LeafC='86A94A',A65Cypress='3B6442',A65Birch='ECE7DB',A65Soil='6B4A33',A65Red='C8402F',A65Pink='D9698C',A65Yellow='EDBE38',A65Blue='5470B8',A65Glow='FFD27A',A65Iron='3B3F45',A65Crimson='9E2A33',A65Skin='C98E3F').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
cyl=lambda x,y,z0,z1,r0,r1=None:loft([(z0,x,y,r0,r0),(z1,x,y,r1 or r0,r1 or r0)])
ball=lambda x,y,z,r:ell((x,y,z),(r,r,r))
def oct_(r,z0,z1,n=8,r1=None):
    def f(p):
        a=np.arctan2(p[:,1],p[:,0]); k=2*math.pi/n; a=(a+k/2)%k-k/2; rr=r+((r1 if r1 is not None else r)-r)*np.clip((p[:,2]-z0)/(z1-z0),0,1)
        return np.maximum(np.hypot(p[:,0],p[:,1])*np.cos(a)-rr*math.cos(k/2),np.maximum(z0-p[:,2],p[:,2]-z1))
    return f
steps=lambda rs,h,n=8:un(*[oct_(r,i*h-.3*(i==0),(i+1)*h,n) for i,r in enumerate(rs)],k=.008)
bell=lambda x,z,s:cut(loft([(z-.62*s,x,0,.50*s,.50*s),(z-.54*s,x,0,.46*s,.46*s),(z-.36*s,x,0,.35*s,.35*s),(z-.10*s,x,0,.28*s,.28*s),(z+.02*s,x,0,.18*s,.18*s),(z+.06*s,x,0,.04*s,.04*s)]),ell((x,0,z-.62*s),(.42*s,.42*s,.46*s)))
# ---- Hetmanate: a wooden bell tower with a pear-shaped crown
rafters=lambda r,z0,z1:[cone((sx*r,sy*r,z0),(sx*r*.9,sy*r*.9,z1),.15,.13) for sx in(-1,1) for sy in(-1,1)]
logs=lambda p:np.maximum(np.maximum(np.maximum(np.abs(p[:,0]),np.abs(p[:,1]))-1.62-.055*np.abs(np.sin(p[:,2]*9.8)),.30-p[:,2]),p[:,2]-3.1)
pear=loft([(7.15,0,0,1.30,1.30),(7.45,0,0,1.38,1.38),(7.95,0,0,1.18,1.18),(8.45,0,0,.62,.62),(8.75,0,0,.34,.34),(9.0,0,0,.40,.40),(9.25,0,0,.30,.30),(9.7,0,0,.05,.05)])
hip=lambda r0,r1,z0,z1:(lambda p:np.maximum(np.maximum(np.maximum(np.abs(p[:,0]),np.abs(p[:,1]))-(r0+(r1-r0)*np.clip((p[:,2]-z0)/(z1-z0),0,1))-.03*np.abs(np.sin(p[:,2]*9)),z0-p[:,2]),p[:,2]-z1))
prop('Arch_Host',(steps([2.5,2.2],.16,4),'A65Stone',*bx(2.6,2.6,-.3,.36),.07,500),(cut(logs,un(box((0,-1.7,1.35),(.52,.4,1.0),.03),lambda p:np.hypot(p[:,0],p[:,2]-2.35)+np.where(p[:,1]<-1.2,0,9)-.52)),'A65Wood',*bx(1.9,1.9,.2,3.2),.055,3600),
 (un(*rafters(1.32,3.4,5.9),*[box((0,s*1.28,3.95),(1.3,.05,.06),.01) for s in(-1,1)],*[box((s*1.28,0,3.95),(.05,1.3,.06),.01) for s in(-1,1)],*[box((s*1.28,y,3.68),(.035,.035,.28),.01) for s in(-1,1) for y in np.linspace(-1,1,7)],*[box((x,s*1.28,3.68),(.035,.035,.28),.01) for s in(-1,1) for x in np.linspace(-1,1,7)],box((0,0,5.72),(1.3,.10,.11),.02),box((0,0,3.38),(1.5,1.5,.05),.01),box((0,-1.50,1.30),(.50,.05,.95),.02),k=.008),'A65Dark',*bx(1.7,1.7,.3,6.1),.050,3800),
 (un(hip(2.12,1.25,3.05,3.42),hip(1.95,1.05,5.88,7.15),k=.01),'A65Shake',*bx(2.3,2.3,2.95,7.25),.060,2200),(pear,'A65Green',*bx(1.5,1.5,7.0,9.8),.050,1500),
 (un(box((0,0,10.2),(.028,.028,.55),.01),box((0,0,10.38),(.24,.026,.028),.01),ball(0,0,9.70,.13),k=.01),'A65Gold',*bx(.4,.2,9.5,10.9),.022,700),(un(bell(-.0,5.45,1.15),k=0),'A65Bronze',*bx(.7,.7,4.5,5.65),.030,900),lod=.2)
# ---- the King's column: red marble, and a king with a cross and a sabre
king=un(loft([(7.62,0,0,.27,.24),(8.0,0,0,.24,.20),(8.45,0,0,.17,.14),(8.75,0,0,.22,.15),(8.92,0,0,.10,.09)]),ball(0,-.01,9.07,.125),cone((.20,0,8.80),(.42,-.16,8.66),.065,.05),cone((-.20,0,8.80),(-.36,-.14,8.52),.065,.05),loft([(7.66,0,.10,.34,.26),(8.5,0,.10,.24,.14),(8.8,0,.07,.20,.10)]),k=.05)
prop('Arch_Crown',(steps([2.3,1.95,1.6],.24,8),'A65Stone',*bx(2.4,2.4,-.3,.8),.07,800),(un(box((0,0,1.55),(.78,.78,.84),.03),box((0,0,.80),(.92,.92,.10),.03),box((0,0,2.40),(.94,.94,.10),.03),box((0,0,7.52),(.50,.50,.08),.02),loft([(6.95,0,0,.33,.33),(7.25,0,0,.38,.38),(7.45,0,0,.50,.50)]),loft([(2.5,0,0,.52,.52),(2.66,0,0,.50,.50),(2.74,0,0,.41,.41)]),k=.01),'A65Pale',*bx(1.0,1.0,.66,7.66),.045,2600),
 (bump(loft([(2.70,0,0,.385,.385),(4.3,0,0,.385,.385),(7.0,0,0,.315,.315)]),lambda p:.006*np.sin(p[:,2]*7+3*np.arctan2(p[:,1],p[:,0]))),'A65Marble',*bx(.45,.45,2.65,7.05),.045,900),
 (un(king,cone((.42,-.18,7.75),(.42,-.18,9.85),.028),box((.42,-.18,9.52),(.20,.024,.026),.008),k=.008),'A65Gold',*bx(.72,.50,7.55,9.95),.026,2800),(un(*[box((s*(.785 if ax==0 else 0),s*(.785 if ax==1 else 0),1.55),((.02,.50,.44) if ax==0 else (.50,.02,.44)),.02) for s in(-1,1) for ax in(0,1)],rope([(-.36,-.16,8.5),(-.50,-.28,8.1),(-.48,-.40,7.75)],.022),k=0),'A65Bronze',*bx(.85,.85,1.0,8.6),.030,1100),lod=.22)
# ---- the Sich: kettledrums under a post with horse tails, where the council is called
drum=lambda x,y,s:loft([(.42,x,y,.10*s,.10*s),(.52,x,y,.30*s,.30*s),(.78,x,y,.46*s,.46*s),(1.06,x,y,.50*s,.50*s)])
tail=lambda x,z:un(loft([(z-1.25,x,-.02,.03,.03),(z-.9,x,-.02,.12,.10),(z-.35,x,0,.10,.09),(z,x,0,.05,.05)]),k=.02)
prop('Arch_Free',(steps([2.5,2.15],.17,10),'A65StoneDark',*bx(2.6,2.6,-.3,.4),.07,600),(un(cone((0,.3,.2),(0,.3,7.4),.19,.11),cone((-1.15,.3,6.2),(1.15,.3,6.2),.07),cone((0,.3,5.2),(-.9,.3,6.2),.05),cone((0,.3,5.2),(.9,.3,6.2),.05),*[cone((x+.34*math.cos(a),-.95+.34*math.sin(a),.3),(x+.20*math.cos(a),-.95+.20*math.sin(a),.72),.045) for x in(-.85,.85) for a in(.5,2.6,4.7)],box((0,.3,.52),(.42,.42,.22),.04),k=.01),'A65Dark',*bx(1.7,1.5,.2,7.5),.045,2600),
 (un(*[drum(x,-.95,1.25) for x in(-.85,.85)],k=0),'A65Bronze',*bx(1.6,1.7,.35,1.10),.038,1500),(un(*[cyl(x,-.95,1.045,1.10,.625) for x in(-.85,.85)],k=0),'A65White',*bx(1.6,1.7,1.0,1.15),.022,800),(un(*[tail(x,6.1) for x in(-1.05,1.05)],tail(0,5.0),k=0),'A65Crimson',*bx(1.3,.5,3.6,6.2),.028,1700),
 (un(*[ball(x,.3,z,.14) for x,z in((-1.15,6.2),(1.15,6.2),(0,7.52))],*[lambda p,x=x:np.maximum(np.abs(np.hypot(p[:,0]-x,p[:,1]+.95)-.635)-.022,np.abs(p[:,2]-1.0)-.05) for x in(-.85,.85)],k=0),'A65Gold',*bx(1.6,1.7,.9,7.7),.030,1300),lod=.25)
# ---- Moscow: the great bell under a tent of shingles
tent=lambda r0,z0,z1:(lambda p:np.maximum(oct_(r0,z0,z1,8,.12)(p)-.035*np.abs(np.sin(p[:,2]*8)),z0-p[:,2]))
prop('Arch_Tsar',(steps([2.7,2.35],.18,8),'A65White',*bx(2.8,2.8,-.3,.42),.07,700),(un(*[loft([(.35,1.72*math.cos(a),1.72*math.sin(a),.24,.24),(.9,1.72*math.cos(a),1.72*math.sin(a),.30,.30),(1.5,1.72*math.cos(a),1.72*math.sin(a),.20,.20),(2.2,1.72*math.cos(a),1.72*math.sin(a),.27,.27),(3.2,1.72*math.cos(a),1.72*math.sin(a),.20,.20)]) for a in np.arange(8)*math.pi/4+math.pi/8],cut(oct_(2.05,3.1,3.65),oct_(1.55,3.0,3.8)),k=.01),'A65White',*bx(2.2,2.2,.3,3.7),.055,3800),
 (un(tent(2.35,3.62,7.7),k=0),'A65Green',*bx(2.5,2.5,3.5,7.8),.060,2200),(un(ell((0,0,8.15),(.42,.42,.44)),loft([(8.4,0,0,.24,.24),(8.85,0,0,.03,.03)]),box((0,0,9.3),(.026,.026,.5),.008),box((0,0,9.48),(.22,.024,.026),.008),box((0,0,9.2),(.13,.024,.024),.008,R('Y',18)),k=.02),'A65Gold',*bx(.6,.6,7.6,9.9),.028,1500),
 (un(bell(0,2.75,2.1),k=0),'A65Bronze',*bx(1.3,1.3,1.3,2.95),.040,1500),(un(*[lambda p,z=z,r=r:np.maximum(np.abs(np.hypot(p[:,0],p[:,1])-r)-.025,np.abs(p[:,2]-z)-.03) for z,r in((1.66,.99),(2.05,.72))],k=0),'A65Gold',*bx(1.2,1.2,1.55,2.2),.022,1000),(box((0,0,3.0),(1.9,.13,.14),.02),'A65Dark',*bx(2.0,.3,2.8,3.2),.05,160),lod=.22)
# ---- Crimea: a fountain of white marble, water from bowl to bowl
basin=cut(oct_(2.15,-.3,.72),oct_(1.85,.18,.9),k=.02)
bowl=lambda r,z:cut(loft([(z-.30*r,0,0,.12,.12),(z-.12*r,0,0,r*.72,r*.72),(z+.10,0,0,r,r)]),ell((0,0,z+.14),(r*.88,r*.88,.17)))
prop('Arch_Khan',(un(steps([2.55],.14,8),basin,loft([(.0,0,0,.34,.34),(.5,0,0,.22,.22),(1.2,0,0,.17,.17),(1.42,0,0,.24,.24)]),bowl(1.12,1.62),loft([(1.5,0,0,.16,.16),(2.35,0,0,.10,.10)]),bowl(.62,2.55),loft([(2.5,0,0,.08,.08),(2.95,0,0,.06,.06),(3.05,0,0,.13,.13),(3.25,0,0,.02,.02)]),k=.02),'A65Pale',*bx(2.65,2.65,-.3,3.35),.045,6500),
 (un(oct_(1.9,.50,.58),cyl(0,0,1.64,1.69,.98),cyl(0,0,2.56,2.60,.53),*[rope([(1.06*math.cos(a),1.06*math.sin(a),1.70),(1.25*math.cos(a),1.25*math.sin(a),1.45),(1.34*math.cos(a),1.34*math.sin(a),.56)],.028) for a in np.arange(8)*math.pi/4],*[rope([(.58*math.cos(a),.58*math.sin(a),2.62),(.70*math.cos(a),.70*math.sin(a),2.35),(.74*math.cos(a),.74*math.sin(a),1.68)],.020) for a in np.arange(6)*math.pi/3],k=0),'A65Water',*bx(2.0,2.0,.45,2.8),.030,4200),
 (un(*[box((1.995*math.cos(a),1.995*math.sin(a),.36),(.022,.56,.20),.01,R('Z',math.degrees(a))) for a in np.arange(8)*math.pi/4],k=0),'A65Tile',*bx(2.2,2.2,.1,.6),.026,900),(un(*[ell((2.02*math.cos(a),2.02*math.sin(a),.36),(.06,.06,.11)) for a in np.arange(8)*math.pi/4],ball(0,0,3.28,.075),k=0),'A65Gold',*bx(2.2,2.2,.2,3.4),.022,900),lod=.25)
# ---- small things of the street
prop('Lamp65',(un(cone((0,0,-.2),(0,0,2.75),.075,.055),cone((0,0,2.55),(0,-.52,2.72),.035),cone((0,0,2.2),(0,-.36,2.66),.025),k=.01),'A65Dark',*bx(.15,.65,-.2,2.85),.026,700),(un(box((0,-.50,2.26),(.15,.15,.016),.005),box((0,-.50,2.58),(.16,.16,.016),.005),*[box((sx*.13,-.50+sy*.13,2.42),(.012,.012,.16),.003) for sx in(-1,1) for sy in(-1,1)],loft([(2.59,0,-.5,.16,.16),(2.70,0,-.5,.03,.03)]),k=0),'A65Iron',*bx(.2,.7,2.2,2.75),.014,900),(box((0,-.50,2.42),(.09,.09,.12),.02),'A65Glow',*bx(.14,.65,2.25,2.6),.02,120),lod=.3)
prop('Seat65',(un(box((0,0,.45),(.85,.19,.035),.012),box((0,.17,.80),(.85,.03,.13),.012),*[box((s*.66,0,.22),(.05,.17,.23),.015) for s in(-1,1)],*[cone((s*.66,.16,.4),(s*.66,.20,.95),.035) for s in(-1,1)],k=.008),'A65Wood',*bx(.95,.3,-.02,1.0),.024,900))
leafy=lambda f,a=.06,k=4.6:bump(f,lambda p:a*np.sin(p[:,0]*k)*np.sin(p[:,1]*k*1.1)*np.sin(p[:,2]*k*1.05))
apples=[(1.47*math.cos(i*2.4)*math.sqrt(1-h*h),1.47*math.sin(i*2.4)*math.sqrt(1-h*h),2.75+1.0*h) for i,h in enumerate(np.linspace(-.75,.55,26))]
prop('Apple65',(un(cone((0,0,-.2),(.05,0,1.6),.19,.13),cone((.05,0,1.3),(.7,.2,2.3),.10,.05),cone((.05,0,1.3),(-.6,-.25,2.3),.10,.05),k=.04),'A65Dark',*bx(.9,.5,-.2,2.5),.05,500),(leafy(un(ell((0,0,2.75),(1.35,1.35,.95)),*[ell((.75*math.cos(a),.75*math.sin(a),2.72+.2*math.sin(a*3)),(.80,.80,.62)) for a in np.arange(5)*1.2566],ell((.1,0,3.35),(.85,.85,.55)),k=.12)),'A65Leaf',*bx(1.8,1.8,1.6,4.2),.085,2600),(un(*[ball(*p,.085) for p in apples],k=0),'A65Red',*bx(1.7,1.7,1.7,3.7),.036,1700),lod=.2)
prop('Linden65',(un(cone((0,0,-.2),(0,0,2.6),.24,.15),k=0),'A65Dark',*bx(.3,.3,-.2,2.7),.05,300),(bump(loft([(1.9,0,0,.7,.7),(2.7,0,0,1.55,1.55),(4.2,0,0,1.5,1.5),(5.6,0,0,.95,.95),(6.5,0,0,.15,.15)]),lambda p:.11*np.sin(p[:,0]*5.5)*np.sin(p[:,1]*5.1)*np.sin(p[:,2]*5)),'A65LeafB',*bx(1.9,1.9,1.7,6.8),.11,2600),lod=.2)
prop('Birch65',(un(rope([(0,0,-.2),(.08,0,2.2),(0,.05,4.6),(.06,0,6.3)],.14,.04),k=0),'A65Birch',*bx(.35,.35,-.2,6.5),.04,500),(un(*[box((.02+.05*math.sin(z*3),-.10+.20*(i%2),z),(.09,.06,.035),.01) for i,z in enumerate((.5,.95,1.3,1.75,2.1))],k=0),'A65Iron',*bx(.3,.3,.3,2.3),.03,200),(leafy(un(loft([(2.3,.05,0,.45,.45),(3.0,0,0,.98,.98),(4.2,0,0,.95,.95),(5.6,0,0,.62,.62),(6.9,0,0,.10,.10)]),*[ell((.72*math.cos(a),.72*math.sin(a),2.85+.45*i),(.50,.50,.72)) for i,a in enumerate((.3,2.5,4.6,1.4,3.6))],k=.12),.085,4.),'A65LeafC',*bx(1.6,1.6,1.7,7.1),.085,2200),lod=.2)
prop('Cypress65',(cone((0,0,-.2),(0,0,.9),.15,.13),'A65Dark',*bx(.25,.25,-.2,1),.05,150),(bump(loft([(.55,0,0,.35,.35),(1.5,0,0,.72,.72),(3.4,0,0,.62,.62),(5.4,0,0,.30,.30),(6.8,0,0,.04,.04)]),lambda p:.05*np.sin(p[:,2]*9+4*np.arctan2(p[:,1],p[:,0]))),'A65Cypress',*bx(.95,.95,.4,6.9),.075,1900),lod=.2)
# ---- gardens in their own fences, 5 x 3.4, with the gap in front
GXX,GYY=2.5,1.7
def ring_(panel,gap=.55): return un(panel(-GXX,GYY,GXX,GYY),panel(-GXX,-GYY,-GXX,GYY),panel(GXX,-GYY,GXX,GYY),panel(-GXX,-GYY,-gap,-GYY),panel(gap,-GYY,GXX,-GYY),k=0)
def line(a,b): a=np.array(a); b=np.array(b); return a,b,np.linalg.norm(b-a)
def wattle(x0,y0,x1,y1):
    a,b,L_=line((x0,y0),(x1,y1)); n=max(2,int(L_/.42)); f=[cone((*(a+(b-a)*i/n),-.1),(*(a+(b-a)*i/n),1.02+.05*(i%2)),.040) for i in range(n+1)]; d=(b-a)/L_; q=np.array([-d[1],d[0]])
    def weave(p):
        u=(p[:,:2]-a)@d; v=(p[:,:2]-a)@q; z=p[:,2]; k=np.floor(z/.115); w=v-.042*np.sin(u*math.pi/.42*(1)+k*math.pi); return np.maximum(np.maximum(np.hypot(w,(z/.115-k-.5)*.115)-.056,np.maximum(.04-z,z-.90)),np.maximum(-u,u-L_))
    return un(*f,weave,k=0)
def pales_(x0,y0,x1,y1,h=1.15,w=.115,point=True):
    a,b,L_=line((x0,y0),(x1,y1)); d=(b-a)/L_; q=np.array([-d[1],d[0]]); n=max(2,round(L_/(w*2.15)))
    def f(p):
        u=(p[:,:2]-a)@d; v=(p[:,:2]-a)@q; s=L_/n; i=np.clip(np.floor(u/s),0,n-1); c=u-(i+.5)*s; top=h-(np.abs(c)*.9 if point else 0)+.03*np.sin(i*2.3); pale=np.maximum(np.maximum(np.abs(c)-w*.92,np.abs(v)-.028),np.maximum(p[:,2]-top,-.1-p[:,2])); rail=np.minimum(*[np.maximum(np.maximum(np.abs(p[:,2]-z)-.045,np.abs(v-.05)-.03),np.maximum(-u,u-L_)) for z in(.32,.85)]); return np.minimum(pale,rail)
    return f
def wall_(x0,y0,x1,y1,h=.82):
    a,b,L_=line((x0,y0),(x1,y1)); d=(b-a)/L_; q=np.array([-d[1],d[0]])
    def f(p): u=(p[:,:2]-a)@d; v=(p[:,:2]-a)@q; return np.maximum(np.maximum(np.abs(v)-.15+.02*np.sin(u*7+np.floor(p[:,2]/.2)*2)*np.sin(p[:,2]*15),np.maximum(p[:,2]-h,-.2-p[:,2])),np.maximum(-u-.15,u-L_-.15))
    return f
beds_=un(*[box((s*1.30,y,.06),(.95,.34,.10),.06) for s in(-1,1) for y in(-.85,0,.85)],k=0)
def plants(seed,r,hz,n=7):
    g=np.random.RandomState(seed); return [(s*1.30+(i-(n-1)/2)*.27+g.uniform(-.03,.03),y+g.uniform(-.12,.12),hz*g.uniform(.8,1.2)) for s in(-1,1) for y in(-.85,0,.85) for i in range(n)]
def garden(n,fence,fm,stalks,bloom,bm,bloom2,bm2,tris=5200,step=.030):
    pl=plants(len(n),0,stalks); half=[p for i,p in enumerate(pl) if i%2==0]; other=[p for i,p in enumerate(pl) if i%2]
    prop(n,(fence,fm,*bx(GXX+.3,GYY+.3,-.2,1.35),step,tris),(beds_,'A65Soil',*bx(2.4,1.3,-.05,.25),.05,420),(un(*[un(cone((x,y,.1),(x,y,z),.018,.014),ell((x,y,z*.55),(.10,.10,z*.34)),k=.01) for x,y,z in pl],k=0),'A65Leaf',*bx(2.4,1.4,.05,stalks*1.3),.034,3600),
     (un(*[bloom(x,y,z) for x,y,z in half],k=0),bm,*bx(2.5,1.5,.1,stalks*1.5),.030,1600),(un(*[bloom2(x,y,z) for x,y,z in other],k=0),bm2,*bx(2.5,1.5,.1,stalks*1.5),.030,1600),lod=.12)
flower=lambda r:(lambda x,y,z:ell((x,y,z),(r,r,r*.55)))
mallow=lambda x,y,z:un(*[ball(x+.05*math.sin(t*9),y-.03,z*t,.062) for t in(.6,.8,1.)],k=0)
sunny=lambda x,y,z:ell((x,y-.04,z),(.125,.045,.125))
cabbage=lambda x,y,z:ball(x,y,.20,.13)
garden('Garden_Host',ring_(wattle),'A65Wood',1.15,mallow,'A65Pink',sunny,'A65Yellow',9000)
garden('Garden_Free',ring_(lambda *a:pales_(*a,h=1.05,w=.10)),'A65Dark',.95,sunny,'A65Yellow',cabbage,'A65LeafC',7000)
garden('Garden_Crown',ring_(lambda *a:pales_(*a,h=.85,w=.06)),'A65White',.62,flower(.10),'A65Red',flower(.09),'A65White',8000)
garden('Garden_Tsar',ring_(lambda *a:pales_(*a,h=1.2,w=.13)),'A65Shake',.55,cabbage,'A65LeafC',flower(.085),'A65Blue',6000)
garden('Garden_Khan',ring_(wall_),'A65Pale',.70,flower(.12),'A65Red',flower(.11),'A65Pink',4200)
if __name__=='__main__': exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Arch.fbx').replace('folk.json','arch.json'))
