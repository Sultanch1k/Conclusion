"""Landmarks of an old story and the things that were hidden by them (block 60).
blender -b --factory-startup -P finds.py -- [preview names]   (writes out/Finds.fbx, finds.json).   Z is up, the front looks to -Y."""
import os
_T=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'folk.py'),encoding='utf8').read()
exec(_T.split('\nsc=bpy.context.scene; RES=')[0])
PR.clear(); LOD.clear()
for m,c in dict(OldStone='8F8B80',OldStoneDark='6E6B62',Moss='6F7F48',OldWood='7A6450',OldWoodDark='54443A',Earth60='6B4F36',Brass='C8923C',BrassOld='7F6B3A',Verdigris='4F8F7C',ClayOld='B0693F',Wax60='A3262E',Paper60='E6D6AE',RagRed='A8323A',Cushion60='7C1428').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
def rock(x,y,z,a,b,c,s=0.):
    """A boulder with flat worn sides."""
    N=[(math.cos(t+s)*math.cos(u),math.sin(t+s)*math.cos(u),math.sin(u)) for u in(-.5,.15,.8) for t in np.arange(6)*math.pi/3+u]
    return lambda p:smax(ell((x,y,z),(a,b,c))(p),np.max([((p[:,0]-x)/a*n[0]+(p[:,1]-y)/b*n[1]+(p[:,2]-z)/c*n[2]-.86)*min(a,b,c) for n in N],axis=0),.02)
# ---------------------------------------------------------------- landmarks of the first story: every one is known from afar
prop('Mark_Cross',(bump(un(box((0,0,.72),(.13,.085,.74),.03),box((0,0,1.06),(.43,.085,.13),.03),*[ell((x,0,z),(.17,.088,.17)) for x,z in((-.43,1.06),(.43,1.06),(0,1.48))],k=.03),lambda p:.012*np.sin(p[:,0]*23+p[:,2]*9)*np.sin(p[:,2]*17)),'OldStone',*bx(.7,.2,-.05,1.75),.026,900),
 (un(rock(-.22,-.08,.06,.34,.28,.17,.3),rock(.27,.06,.05,.30,.26,.15,1.1),k=.02),'OldStoneDark',*bx(.7,.45,-.1,.28),.03,320),(un(ell((-.40,0,1.20),(.13,.10,.05)),ell((.05,.02,1.62),(.12,.09,.045)),ell((-.14,-.20,.20),(.18,.12,.04)),k=.02),'Moss',*bx(.65,.4,.1,1.75),.024,240))
spokes=lambda c,r,n:un(*[cone(c,(c[0]+r*math.cos(a),c[1],c[2]+r*math.sin(a)),.030,.026) for a in n],k=0)
prop('Mark_Wheel',(un(cone((0,.12,0),(.03,.12,1.05),.075,.062),(lambda p:np.maximum(ring(0,0,1.10,.60,.052)(p),-(np.hypot(p[:,0]-.62,p[:,2]-1.32)-.27))),spokes((0,0,1.10),.60,[.0+i*math.pi/4 for i in(0,2,3,4,5,6,7)]),ell((0,0,1.10),(.12,.13,.12)),k=.008),'OldWood',*bx(.75,.30,-.03,1.85),.024,1500),
 (un(*[ring(0,y,1.10,.10,.018) for y in(-.10,.10)],k=0),'Iron',*bx(.2,.2,.9,1.3),.014,200),(rock(.05,.14,.02,.34,.28,.13,.7),'OldStoneDark',*bx(.5,.5,-.1,.2),.03,160))
prop('Mark_Tree',(bump(un(loft([(-.05,0,0,.42,.38),(.20,0,0,.27,.25),(.70,.02,0,.22,.20),(1.10,.0,0,.24,.19)]),cone((-.06,0,.95),(-.52,.05,2.05),.15,.035),cone((.08,0,.95),(.50,-.06,1.70),.14,.045),cone((-.33,.03,1.58),(-.72,-.05,1.80),.05,.018),cone((.34,-.03,1.42),(.36,.10,2.05),.05,.016),*[cone((.1*math.cos(a),.1*math.sin(a),.16),(.60*math.cos(a),.56*math.sin(a),-.03),.10,.03) for a in(.4,1.9,3.3,4.9)],k=.06),lambda p:.014*np.sin(np.arctan2(p[:,1],p[:,0])*9+p[:,2]*3)),'OldWoodDark',*bx(.95,.7,-.06,2.2),.030,1900),
 (un(cone((0,-.02,.98),(.02,-.03,1.62),.07,.006),cone((.03,.03,.95),(.01,.04,1.42),.05,.006),k=.01),'OldWood',*bx(.25,.25,.85,1.7),.02,220))
prop('Mark_Well',(bump((lambda p:np.maximum(np.abs(np.hypot(p[:,0],p[:,1])-.58)-.11,np.abs(p[:,2]-.26)-.30)),lambda p:-.020*((np.abs(np.sin(np.arctan2(p[:,1],p[:,0])*6+(np.floor(p[:,2]/.18)%2)*1.57))<.10)|(np.abs(np.mod(p[:,2],.18)-.09)>.078))),'OldStone',*bx(.75,.75,-.06,.62),.026,1500),
 (un(cone((.95,0,0),(.95,0,1.75),.085,.07),cone((.95,0,1.72),(1.42,.03,.15),.055,.07),cone((.95,0,1.72),(.66,-.04,1.98),.05,.035),k=.01),'OldWood',(.5,-.2,-.03),(1.6,.2,2.1),.026,520),(un(ell((-.45,-.38,.56),(.20,.14,.04)),ell((.2,.55,.56),(.22,.10,.04)),k=.01),'Moss',*bx(.75,.75,.45,.65),.024,200))
# ---------------------------------------------------------------- piles of stones, told apart by their number
def cairn(n):
    S=[rock(0,0,.16,.42,.36,.20,.2),rock(.03,-.02,.44,.31,.27,.17,1.),rock(-.03,.02,.69,.23,.20,.14,1.9),rock(.01,0,.90,.16,.15,.12,.6)][:n]
    return un(*S,k=.006)
for n in(1,2,3,4):
    t=(.33,.58,.80,1.0)[n-1]
    prop('Mark_Cairn%d'%n,(cairn(n),'OldStone',*bx(.55,.5,-.05,1.1),.026,360+220*n),(ell((-.16,-.10,(.32,.57,.79,.98)[n-1]-.02),(.11,.09,.035)),'Moss',*bx(.4,.4,.2,1.1),.02,90))
prop('Mark_Rag',(bump(cone((0,0,-.05),(.05,0,1.25),.032,.024),lambda p:.004*np.sin(p[:,2]*40)),'OldWood',*bx(.15,.15,-.06,1.3),.016,200),(bump(lambda p:np.maximum(np.maximum(np.abs(p[:,1]-.045*np.sin(p[:,0]*13))-.011,np.abs(p[:,2]-1.06+.22*(p[:,0]-.05))-.13-.03*np.sin(p[:,0]*31)),np.maximum(.03-p[:,0],p[:,0]-.48-.05*np.sin(p[:,2]*40))),lambda p:.0),'RagRed',(-.02,-.1,.7),(.6,.1,1.3),.016,420))
prop('Mark_Pit',((lambda p:smax(np.maximum(ell((0,0,0),(.62,.56,.20))(p),-ell((0,0,.16),(.40,.36,.24))(p)),-p[:,2]-.04,.02)),'Earth60',*bx(.75,.7,-.08,.3),.03,500),(un(*[rock(.50*math.cos(a),.46*math.sin(a),.13,.09,.08,.07,a) for a in(.5,2.1,3.0,4.6,5.5)],k=0),'OldStoneDark',*bx(.7,.65,-.02,.28),.02,300))
# ---------------------------------------------------------------- what was hidden. Nought is where it stands
prop('Find_Clasp',((lambda p:np.maximum(np.maximum(np.hypot(p[:,0],p[:,2]-.075)-.070-.006*np.cos(np.arctan2(p[:,2]-.075,p[:,0])*8),np.abs(p[:,1])-.010),.0)) and (lambda p:np.maximum(np.hypot(p[:,0],p[:,2]-.075)-.070-.006*np.cos(np.arctan2(p[:,2]-.075,p[:,0])*8),np.abs(p[:,1])-.010)),'BrassOld',*bx(.1,.03,-.01,.17),.0042,900),
 (un(ring(0,-.010,.075,.056,.0065),ring(0,-.010,.075,.022,.0050),*[cone((.024*math.cos(a),-.010,.075+.024*math.sin(a)),(.052*math.cos(a),-.010,.075+.052*math.sin(a)),.0042) for a in np.arange(6)*math.pi/3+.5],cone((-.10,.006,.075),(.10,.006,.075),.0055),k=0),'Brass',*bx(.12,.04,-.01,.17),.0034,1300),
 (un(ell((.045,-.006,.032),(.020,.008,.014)),ell((-.050,-.006,.110),(.016,.008,.012)),k=.002),'Verdigris',*bx(.1,.03,-.01,.17),.0036,160),lod=0)
prop('Find_Bell',(cut(un(loft([(.0,0,0,.082,.082),(.015,0,0,.078,.078),(.06,0,0,.056,.056),(.11,0,0,.045,.045),(.135,0,0,.020,.020)]),k=0),loft([(-.02,0,0,.070,.070),(.06,0,0,.045,.045),(.11,0,0,.030,.030)]),k=.003),'BrassOld',*bx(.1,.1,-.02,.16),.0045,1000),
 (un(*[lambda p,z=z,r=r:np.hypot(np.hypot(p[:,0],p[:,1])-r,p[:,2]-z)-.0055 for z,r in((.012,.080),(.050,.0610),(.100,.0475))],ring(0,0,.150,.020,.0065),ell((0,0,-.006),(.014,.014,.014)),k=0),'Brass',*bx(.1,.1,-.03,.19),.0038,1100),(un(ell((.055,-.045,.03),(.018,.014,.016)),ell((-.045,-.030,.075),(.014,.014,.018)),k=.002),'Verdigris',*bx(.1,.1,-.01,.12),.004,180),lod=0)
prop('Find_Jug',(bump(loft([(0,0,0,.055,.055),(.03,0,0,.080,.080),(.10,0,0,.100,.100),(.17,0,0,.078,.078),(.21,0,0,.045,.045),(.245,0,0,.052,.052)]),lambda p:.0018*np.sin(p[:,2]*130)),'ClayOld',*bx(.13,.13,-.01,.26),.0062,1000),
 (un(*[lambda p,z=z,r=r:np.hypot(np.hypot(p[:,0],p[:,1])-r,p[:,2]-z)-.0055 for z,r in((.075,.095),(.125,.0975))],*[ell((.0985*math.cos(a),.0985*math.sin(a),.100),(.010,.010,.010)) for a in np.arange(12)*math.pi/6],k=0),'Flour',*bx(.13,.13,.04,.15),.0046,900),
 (un(ell((0,0,.250),(.050,.050,.020)),cone((.030,-.030,.245),(.044,-.046,.205),.013,.006),k=.006),'Wax60',*bx(.08,.08,.18,.28),.005,300),(rot(cone((-.02,0,.26),(.02,0,.33),.020),0) if False else cone((.0,0,.25),(.028,0,.335),.019,.019),'Paper60',*bx(.07,.05,.22,.37),.005,180),lod=0)
# ---------------------------------------------------------------- where the country keeps what was given to it
prop('Find_Stand',(un(box((0,0,.03),(.34,.30,.035),.01),box((0,0,.42),(.20,.18,.38),.015),box((0,0,.83),(.34,.30,.030),.01),*[box((x,y,.86),(.02,.02,.035),.005) for x in(-.31,.31) for y in(-.27,.27)],k=.008),'WoodDark',*bx(.45,.4,-.01,.95),.018,700),
 (un(lambda p:np.maximum(np.abs(p[:,2]-.895)-.030-.012*np.cos(p[:,0]*6)*np.cos(p[:,1]*7),np.maximum(np.abs(p[:,0])-.27,np.abs(p[:,1])-.23)),k=0),'Cushion60',*bx(.32,.28,.84,.96),.014,400),(un(*[ell((x,y,.895),(.028,.028,.028)) for x in(-.27,.27) for y in(-.23,.23)],box((0,-.185,.52),(.14,.012,.085),.004),k=0),'Brass',*bx(.35,.3,.4,.95),.010,500))
prop('Find_Shelf',(un(box((0,0,.0),(.36,.13,.022),.006),*[lambda p,x=x:np.maximum(np.maximum(np.abs(p[:,0]-x)-.018,-(p[:,1]+.11)),np.maximum(p[:,2],np.maximum(p[:,1]-.13,-(p[:,2]+.20-(p[:,1]+.11)*-.0)+(.13-p[:,1])*.75-.18))) for x in(-.26,.26)],k=.004),'WoodDark',*bx(.42,.18,-.25,.05),.011,400),lod=0)
for k in LOD: LOD[k]=0
exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Finds.fbx').replace('folk.json','finds.json'))
