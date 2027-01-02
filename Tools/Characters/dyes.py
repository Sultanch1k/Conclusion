"""The dyer's table and the painted signs (block 61).
blender -b --factory-startup -P dyes.py -- [preview names]   (writes out/Dyes.fbx, dyes.json).   Z is up, the front looks to -Y."""
import os
_T=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'finds.py'),encoding='utf8').read()
exec(_T.split('\n# ---------------------------------------------------------------- landmarks')[0])
for m,c in dict(SignPaint='D9CDB4',SignGold='E0AE3C',SignInk='2B2622',DyeRed='A3262E',DyeAmber='D9922B',DyeBlue='2F5D94',Copper61='B4673A',Soot='2E2A28',Glaze61='5B7F78').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
cyl=lambda x,y,z0,z1,r0,r1=None:loft([(z0,x,y,r0,r0),(z1,x,y,r1 or r0,r1 or r0)])
# ---------------------------------------------------------------- the table: a thick board, a copper kettle on a clay hearth, three pots of paint, a book
pots=[(-.52,-.16),(-.30,-.20),(-.08,-.16)]
prop('Dye_Table',(bump(un(box((0,0,.80),(.86,.40,.035),.012),*[box((x,y,.39),(.05,.05,.39),.012) for x in(-.74,.74) for y in(-.29,.29)],box((0,.29,.28),(.72,.03,.05),.01),box((0,.36,1.06),(.80,.03,.03),.008),*[box((x,.36,.94),(.03,.03,.14),.006) for x in(-.76,.76)],k=.006),lambda p:.003*np.sin(p[:,0]*40+np.sin(p[:,1]*9))),'WoodDark',*bx(.95,.5,-.02,1.15),.022,1100),
 (un(*[cyl(x,y,.83,.96,.075,.085) for x,y in pots],cyl(.24,.20,.83,1.00,.06,.05),k=0),'Glaze61',*bx(.7,.4,.8,1.02),.011,1900),
 *[(cyl(x,y,.955,.972,.066),m,(x-.09,y-.09,.93),(x+.09,y+.09,1.),.012,90) for (x,y),m in zip(pots,('DyeRed','DyeAmber','DyeBlue'))],
 (un(cyl(.46,-.02,.82,.90,.21,.23),k=0),'ClayOld',(.2,-.3,.8),(.75,.28,.95),.018,220),
 (cut(loft([(.90,.46,-.02,.10,.10),(.96,.46,-.02,.185,.185),(1.08,.46,-.02,.205,.205),(1.15,.46,-.02,.185,.185),(1.18,.46,-.02,.20,.20)]),loft([(1.02,.46,-.02,.13,.13),(1.10,.46,-.02,.150,.150),(1.30,.46,-.02,.150,.150)]),k=.006),'Copper61',(.2,-.3,.85),(.75,.28,1.25),.012,1500),
 (cyl(.46,-.02,1.10,1.125,.158),'DyeBlue',(.25,-.25,1.04),(.68,.2,1.12),.014,90),(cone((.40,-.06,1.08),(.66,.12,1.50),.016,.013),'OldWood',(.3,-.2,1.0),(.75,.25,1.55),.012,120),
 (un(box((-.60,.16,.850),(.13,.10,.018),.006),k=0),'Cushion60',(-.8,0,.8),(-.4,.35,.9),.010,90),(box((-.60,.16,.874),(.12,.09,.008),.003),'Paper60',(-.8,0,.84),(-.4,.35,.9),.008,80))
# ---------------------------------------------------------------- a sign on a post. Nought is the foot of the post, the board hangs to +X
prop('Sign_Post',(bump(un(box((0,0,1.10),(.055,.055,1.12),.012),box((.42,0,2.02),(.46,.035,.040),.010),cone((.03,0,1.68),(.36,0,2.00),.028,.028),ell((0,0,2.26),(.075,.075,.075)),k=.01),lambda p:.003*np.sin(p[:,2]*30)),'WoodDark',(-.12,-.12,-.05),(.95,.12,2.38),.022,700),
 (un(*[cone((x,0,1.99),(x,0,1.84),.008,.008) for x in(.22,.70)],k=0),'Iron',(.15,-.05,1.8),(.78,.05,2.03),.010,120))
shield=lambda h,g=0.:(lambda p:smax(np.maximum(np.abs(p[:,0]-.46)-.33-g,np.maximum(p[:,2]-1.85-g,1.36-g+np.abs(p[:,0]-.46)*.22-p[:,2]+(-.05))),np.abs(p[:,1])-h,.012))
prop('Sign_Board',(shield(.022),'SignPaint',(.05,-.06,1.2),(.87,.06,1.92),.014,700))
prop('Sign_Frame',((lambda p:np.maximum(shield(.034,.022)(p),-shield(.2,-.012)(p))),'SignGold',(.03,-.07,1.2),(.90,.07,1.95),.012,1100))
prop('Dye_Flask',(loft([(0,0,0,.060,.060),(.03,0,0,.082,.082),(.09,0,0,.080,.080),(.14,0,0,.034,.034),(.20,0,0,.030,.030),(.215,0,0,.038,.038)]),'Glaze61',*bx(.1,.1,-.01,.23),.006,900),(cyl(0,0,.205,.245,.026,.030),'OldWood',*bx(.05,.05,.19,.26),.006,120),(un(box((0,-.083,.065),(.035,.006,.026),.004),k=0),'Paper60',(-.05,-.1,.02),(.05,-.06,.11),.005,60),lod=0)
M=(.46,1.60)
# What a feast is known by. Two faces, so that it is seen from both sides of the road.
def both(f): return un(lambda p:np.maximum(f(p),np.abs(np.abs(p[:,1])-.026)-.009),k=0)
def seg(a,b,r):
    a=np.array(a); b=np.array(b); d=b-a
    def f(p):
        q=p[:,[0,2]]-np.array(M)-a; t=np.clip((q@d)/(d@d),0,1); return np.hypot(*(q-t[:,None]*d).T)-r
    return f
disc=lambda x,z,r:(lambda p:np.hypot(p[:,0]-M[0]-x,p[:,2]-M[1]-z)-r)
many=lambda *F:(lambda p:np.min([f(p) for f in F],axis=0))
def star(n,r0,r1):
    def f(p):
        x=p[:,0]-M[0]; z=p[:,2]-M[1]+.01; return np.min([np.maximum(np.abs(x*math.cos(a)-z*math.sin(a))*.94-(r1-(x*math.sin(a)+z*math.cos(a)))*.30,-(x*math.sin(a)+z*math.cos(a))-.01) for a in np.arange(n)*2*math.pi/n],axis=0)
    return f
R=lambda a,r:(r*math.sin(a),r*math.cos(a))
CR=dict(Sun=many(disc(0,0,.075),*[seg(R(a,.11),R(a,.17),.014) for a in np.arange(8)*math.pi/4]),
 Ear=many(seg((0,-.17),(0,.12),.011),*[seg((0,z),(s*.07,z+.06),.019) for z in(-.07,-.01,.05,.10) for s in(-1,1)],seg((0,.12),(0,.18),.019)),
 Star=many(star(5,.07,.19)),
 Wave=many(*[seg((x/10*.18*2-.18,z+.028*math.sin(x*1.25)),((x+1)/10*.18*2-.18,z+.028*math.sin((x+1)*1.25)),.014) for x in range(10) for z in(-.08,0,.08)]))
for n,f in CR.items(): prop('Crest_'+n,(both(f),'SignInk',(.2,-.05,1.35),(.72,.05,1.86),.0085,900))
for k in LOD: LOD[k]=0
exec('sc=bpy.context.scene; RES='+open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read().split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Dyes.fbx').replace('folk.json','dyes.json'))
