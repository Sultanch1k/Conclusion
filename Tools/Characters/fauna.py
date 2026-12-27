"""Wild animals and the arrow. blender -b --factory-startup -P fauna.py -- [Boar|Wolf|Arrow]   (writes out/Fauna.fbx, fauna.json)
Front looks to -Y, which is Unity +Z. Every moving part has its origin in the joint; joints go to fauna.json."""
import sys,os; WANT=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
sys.argv=['x','--','none']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P, json
PR=P.PARTS; PR.clear(); JOINT={}
def prop(n,at,*subs):
    at=V(*at); JOINT[n]=at.tolist()
    P.part(n,['Hips'],*[((lambda p,f=f:f(p+at)),m,tuple(V(*lo)-at),tuple(V(*hi)-at),v,t,None,None) for f,m,lo,hi,v,t in subs],slot='Prop')
def coat_(f,a,k=1.): return bump(f,lambda p:a*(np.sin(p[:,0]*61*k+3*np.sin(p[:,2]*23*k))*np.sin(p[:,1]*37*k+2*np.sin(p[:,2]*31*k))+.6*np.sin(p[:,2]*71*k+p[:,1]*45*k)))
def skin(f,y,z,sink=.004): # half width of a head at a height, so that eyes sit on the fur
    x=np.linspace(0,.3,1200); return float(x[np.argmax(f(np.column_stack([x,np.full(1200,y),np.full(1200,z)]))>0)])-sink
B=lambda x,y0,y1,z0,z1:((-x,y0,z0),(x,y1,z1))
# ---------------------------------------------------------------- boar
raw=un(ell((0,-.27,.63),(.245,.37,.30)),ell((0,.10,.58),(.235,.44,.255)),ell((0,.42,.59),(.205,.27,.25)),ell((0,-.27,.82),(.12,.32,.13)),k=.12)
body=coat_(raw,.006)
def mane(p):
    y=p[:,1]; top=np.interp(y,[-.62,-.40,-.20,.05,.35,.62],[.86,.965,.985,.89,.85,.74]); s=np.abs(np.modf((y+1)/.055)[0]-.5)*2
    return np.maximum(np.maximum(p[:,2]-top-.035*(1-s)-.025*np.sin(y*40)*.4,-(p[:,2]-top+.12)),np.abs(p[:,0])-.020-.35*np.clip(top-p[:,2],0,1))*.6
prop('Boar_Body',(0,0,.62),(body,'Boar',*B(.33,-.75,.80,.25,1.08),.020,2600),(both(mane,lambda p:np.abs(p[:,1]+.02)-.60),'Bristle',*B(.12,-.7,.7,.66,1.10),.011,1100),
 (both(grow(raw,.010),lambda p:p[:,2]-.42-.03*np.sin(p[:,1]*30),k=.01),'BoarPale',*B(.33,-.7,.75,.25,.5),.018,500))
h0=un(cone((0,-.45,.68),(0,-.78,.63),.225,.155),cone((0,-.78,.61),(0,-1.13,.48),.135,.066),mir(ell((.075,-.74,.62),(.09,.14,.12))),k=.09)
ex=skin(h0,-.885,.665); eyes=mir(ell((ex,-.885,.665),(.016,.022,.020)))
prop('Boar_Head',(0,-.50,.67),(coat_(h0,.005),'Boar',*B(.30,-1.2,-.2,.35,.95),.014,1900),(both((lambda p:np.maximum(np.hypot(p[:,0]/1.1,p[:,2]-.475)-.066,np.abs(p[:,1]+1.182)-.030)),lambda p:.016+9*(p[:,1]>-1.196)-np.hypot(np.abs(p[:,0])-.028,p[:,2]-.48)*1.,k=.006),'Snout',*B(.1,-1.23,-1.13,.38,.57),.007,360),
 (mir(both(un(cone((.115,-.68,.75),(.150,-.68,.85),.055,.060),cone((.150,-.68,.85),(.185,-.69,.955),.056,.010),k=.02),lambda p:-(ell((.150,-.755,.86),(.036,.055,.075))(p)),k=.01)),'Bristle',*B(.27,-.8,-.58,.68,1.0),.009,460),
 (mir(tube([(.055,-1.02,.455),(.098,-1.055,.475),(.112,-1.045,.545),(.098,-1.015,.595)],[.020,.018,.013,.004])),'Tusk',*B(.15,-1.10,-.98,.42,.63),.006,300),(eyes,'EyeDark',*B(.19,-.93,-.84,.62,.71),.005,140),
 (both(both(grow(h0,.014),lambda p:np.abs(p[:,2]-.80)-.10),lambda p:np.abs(p[:,0])-.045*np.clip((p[:,1]+.93)/.28,0,1),k=.01),'Bristle',*B(.1,-.95,-.25,.66,.96),.012,260))
prop('Boar_Tail',(0,.66,.66),(un(tube([(0,.64,.66),(0,.71,.60),(0,.73,.48),(0,.72,.38)],[.024,.018,.014,.012]),ell((0,.72,.34),(.026,.026,.06)),k=.02),'Bristle',*B(.08,.58,.80,.24,.72),.009,220))
prop('Boar_Fore',(0,-.30,.52),(coat_(un(ell((0,-.29,.52),(.085,.135,.18)),cone((0,-.30,.44),(0,-.31,.26),.072,.050),k=.06),.004),'Boar',*B(.13,-.48,-.12,.18,.74),.013,520))
hoof=lambda y:mir(both(cone((.021,y-.02,.0),(.017,y,.085),.034,.026),lambda p:-p[:,2]+.004,k=.008))
prop('Boar_ForeShin',(0,-.31,.27),(un(ell((0,-.31,.27),(.047,.052,.055)),cone((0,-.31,.26),(0,-.31,.08),.040,.032),k=.03),'Bristle',*B(.08,-.40,-.22,.04,.35),.010,260),(hoof(-.32),'Hoof',*B(.08,-.42,-.24,-.01,.12),.008,220))
prop('Boar_Hind',(0,.42,.54),(coat_(un(ell((0,.42,.53),(.095,.175,.20)),cone((0,.42,.42),(0,.50,.28),.082,.046),k=.07),.004),'Boar',*B(.14,.20,.66,.18,.78),.013,560))
prop('Boar_HindShin',(0,.50,.29),(un(ell((0,.50,.29),(.043,.055,.055)),cone((0,.50,.28),(0,.47,.08),.038,.031),k=.03),'Bristle',*B(.08,.38,.60,.04,.37),.010,260),(hoof(.46),'Hoof',*B(.08,.36,.56,-.01,.12),.008,220))
# ---------------------------------------------------------------- wolf
wr=un(ell((0,-.26,.61),(.150,.29,.205)),ell((0,.12,.645),(.118,.36,.145)),ell((0,.40,.63),(.130,.22,.165)),ell((0,-.42,.70),(.150,.20,.185)),k=.12)
prop('Wolf_Body',(0,0,.64),(coat_(wr,.006,1.1),'Wolf',*B(.24,-.72,.70,.32,.96),.016,2400),
 (both(grow(coat_(wr,.006,1.1),.009),lambda p:.735+.02*np.sin(p[:,1]*42)+.25*np.abs(p[:,0])-p[:,2],k=.01),'WolfDark',*B(.24,-.72,.70,.66,.99),.014,900),
 (both(grow(wr,.010),lambda p:p[:,2]-.505-.02*np.sin(p[:,1]*36),k=.01),'WolfPale',*B(.24,-.70,.66,.32,.60),.015,500))
nk=un(cone((0,-.45,.72),(0,-.68,.85),.150,.105),ell((0,-.56,.74),(.135,.13,.17)),k=.08)
sk=un(ell((0,-.76,.885),(.092,.120,.088)),mir(ell((.058,-.75,.85),(.062,.085,.070))),k=.05); mz=un(cone((0,-.84,.862),(0,-1.035,.825),.056,.036),k=0)
hd=un(nk,sk,mz,k=.045); wx=skin(hd,-.862,.900,-.003)
prop('Wolf_Head',(0,-.50,.76),(coat_(hd,.004,1.2),'Wolf',*B(.22,-1.12,-.28,.5,1.02),.012,2000),(both(grow(hd,.007),lambda p:np.maximum(p[:,2]-.835-.012*np.sin(p[:,1]*50)+.35*np.clip(-.9-p[:,1],0,1),p[:,1]+.60+.022*np.sin(p[:,2]*75)+.5*(.8-p[:,2])),k=.01),'WolfPale',*B(.2,-1.1,-.55,.6,.9),.011,560),
 (both(grow(hd,.007),lambda p:np.maximum(.925-p[:,2]+.5*np.abs(p[:,0])+.9*np.clip(-.82-p[:,1],0,1)*-1,-.98-p[:,1]),k=.01),'WolfDark',*B(.2,-1.05,-.35,.84,1.0),.011,360),
 (mir(un(both(un(cone((.058,-.70,.93),(.070,-.70,.985),.052,.046),cone((.070,-.70,.985),(.086,-.695,1.055),.044,.007),k=.02),lambda p:-(ell((.074,-.758,.995),(.028,.040,.055))(p)),k=.008),k=0)),'WolfDark',*B(.15,-.80,-.62,.88,1.12),.007,520),
 (ell((0,-1.060,.842),(.026,.022,.020)),'EyeDark',*B(.05,-1.10,-1.02,.80,.88),.006,110),(mir(ell((wx,-.862,.900),(.010,.014,.011))),'Amber',*B(.1,-.90,-.83,.87,.94),.004,120),(mir(ell((wx+.006,-.868,.900),(.006,.008,.008))),'EyeDark',*B(.1,-.90,-.85,.88,.93),.003,60))
prop('Wolf_Tail',(0,.58,.70),(coat_(tube([(0,.56,.70),(0,.66,.62),(0,.72,.48),(0,.74,.34)],[.040,.058,.066,.026]),.005,1.3),'Wolf',*B(.12,.45,.86,.26,.80),.012,520),(both(tube([(0,.72,.46),(0,.74,.34),(0,.74,.28)],[.064,.036,.008]),lambda p:p[:,2]-.42,k=.01),'WolfDark',*B(.12,.6,.86,.24,.48),.011,160))
prop('Wolf_Fore',(0,-.30,.58),(coat_(un(ell((0,-.29,.57),(.058,.105,.155)),cone((0,-.30,.50),(0,-.31,.32),.052,.034),k=.05),.003),'Wolf',*B(.10,-.44,-.14,.26,.76),.010,460))
paw=lambda y:un(ell((0,y-.03,.030),(.036,.058,.030)),mir(ell((.016,y-.075,.022),(.015,.024,.020))),k=.012)
prop('Wolf_ForeShin',(0,-.31,.33),(both(un(tube([(0,-.31,.33),(0,-.31,.18),(0,-.315,.05)],[.036,.028,.026]),paw(-.31),k=.02),lambda p:-p[:,2]+.002),'WolfLeg',*B(.06,-.44,-.22,-.01,.39),.008,480))
prop('Wolf_Hind',(0,.40,.60),(coat_(un(ell((0,.40,.58),(.068,.145,.165)),cone((0,.40,.48),(0,.52,.32),.060,.032),k=.06),.003),'Wolf',*B(.11,.22,.62,.26,.78),.010,480))
prop('Wolf_HindShin',(0,.52,.33),(both(un(tube([(0,.52,.34),(0,.49,.18),(0,.45,.05)],[.034,.026,.025]),paw(.45),k=.02),lambda p:-p[:,2]+.002),'WolfLeg',*B(.06,.32,.60,-.01,.40),.008,480))
# ---------------------------------------------------------------- bear
br=un(ell((0,-.40,.86),(.33,.40,.36)),ell((0,.10,.82),(.33,.52,.34)),ell((0,.52,.80),(.32,.34,.34)),ell((0,-.36,1.10),(.20,.30,.16)),ell((0,-.62,.86),(.24,.26,.26)),k=.16)
shag=lambda f,a=.012:bump(f,lambda p:a*(np.sin(p[:,0]*31+3*np.sin(p[:,2]*13))*np.sin(p[:,1]*21+2*np.sin(p[:,2]*17))+.5*np.sin(p[:,2]*47+p[:,1]*29+2*np.sin(p[:,0]*19))))
prop('Bear_Body',(0,0,.86),(shag(br),'Bear',*B(.44,-.98,.94,.38,1.36),.022,2900),(both(grow(shag(br),.010),lambda p:1.02+.03*np.sin(p[:,1]*24)+.35*np.abs(p[:,0])-p[:,2],k=.012),'BearDark',*B(.44,-.98,.94,.9,1.38),.020,900))
bh=un(cone((0,-.60,.93),(0,-.92,1.02),.225,.185),ell((0,-1.00,1.04),(.170,.185,.160)),mir(ell((.095,-.97,.99),(.090,.13,.105))),k=.09); bm=un(cone((0,-1.10,.995),(0,-1.315,.955),.092,.066),ell((0,-1.27,.975),(.062,.07,.050)),k=.03)
bx=skin(un(bh,bm,k=.05),-1.115,1.075,-.002)
prop('Bear_Head',(0,-.68,.95),(shag(un(bh,cone((0,-1.08,1.0),(0,-1.14,.99),.10,.09),k=.05),.007),'Bear',*B(.32,-1.24,-.36,.66,1.28),.015,2100),(bm,'BearPale',*B(.13,-1.42,-1.08,.86,1.08),.009,620),
 (mir(cut(un(cone((.115,-.93,1.15),(.150,-.93,1.225),.062,.056),ell((.152,-.93,1.225),(.060,.036,.058)),k=.02),ell((.156,-.985,1.232),(.032,.040,.034)),k=.008)),'BearDark',*B(.25,-1.03,-.85,1.08,1.32),.009,560),
 (un(ell((0,-1.375,.985),(.040,.028,.030)),k=0),'EyeDark',*B(.06,-1.42,-1.33,.94,1.03),.007,130),(mir(ell((bx,-1.115,1.075),(.012,.017,.016))),'EyeDark',*B(.16,-1.16,-1.07,1.03,1.12),.005,130))
prop('Bear_Tail',(0,.80,.90),(shag(ell((0,.86,.86),(.055,.075,.075)),.006),'BearDark',*B(.1,.74,.98,.74,.98),.012,200))
prop('Bear_Fore',(0,-.42,.74),(shag(un(ell((0,-.41,.74),(.135,.185,.24)),cone((0,-.42,.62),(0,-.43,.38),.118,.095),k=.08),.008),'Bear',*B(.20,-.66,-.18,.26,1.02),.016,620))
pad=lambda y:un(ell((0,y-.05,.055),(.095,.135,.062)),mir(ell((.040,y-.155,.045),(.036,.045,.040))),k=.025)
claw=lambda y:un(*[cone((x,y-.185,.045),(x*1.08,y-.245,.012),.013,.003) for x in(-.066,-.024,.024,.066)],k=0)
prop('Bear_ForeShin',(0,-.43,.38),(both(un(tube([(0,-.43,.40),(0,-.43,.22),(0,-.435,.08)],[.098,.082,.080]),pad(-.43),k=.04),lambda p:-p[:,2]+.002),'BearDark',*B(.14,-.68,-.30,-.01,.50),.012,620),(claw(-.43),'Tusk',*B(.10,-.70,-.60,-.01,.08),.005,240))
prop('Bear_Hind',(0,.50,.74),(shag(un(ell((0,.50,.72),(.145,.215,.26)),cone((0,.50,.58),(0,.56,.36),.128,.092),k=.09),.008),'Bear',*B(.21,.22,.78,.24,1.02),.016,640))
prop('Bear_HindShin',(0,.56,.36),(both(un(tube([(0,.56,.38),(0,.54,.20),(0,.52,.08)],[.094,.080,.078]),pad(.50),k=.04),lambda p:-p[:,2]+.002),'BearDark',*B(.14,.24,.68,-.01,.48),.012,620),(claw(.50),'Tusk',*B(.10,.23,.33,-.01,.08),.005,240))
# ---------------------------------------------------------------- arrow
fl=[lambda p,a=a:np.maximum(np.maximum(np.abs(p[:,0]*math.cos(a)+p[:,2]*math.sin(a))-.0022,-( -p[:,0]*math.sin(a)+p[:,2]*math.cos(a))),np.maximum((-p[:,0]*math.sin(a)+p[:,2]*math.cos(a))-.032+.3*np.clip(.30-p[:,1],0,1),np.abs(p[:,1]-.31)-.065)) for a in(0,2.094,4.189)]
prop('Arrow',(0,0,0),(tube([(0,-.34,0),(0,.395,0)],[.0062,.0062]),'Shaft',*B(.02,-.36,.42,-.02,.02),.004,220),(cone((0,-.33,0),(0,-.43,0),.0155,.001),'Tip',*B(.03,-.45,-.31,-.03,.03),.004,120),(un(*fl,k=0),'Fletch',*B(.045,.22,.40,-.045,.045),.0024,420))
COLORS=dict(Bear='6E4A33',BearDark='46301F',BearPale='A17C57',Boar='5F463A',BoarPale='8A6A4C',Bristle='3A2A22',Snout='B07A68',Tusk='EADFC2',EyeDark='17120F',Hoof='2B2320',Wolf='8D8A86',WolfDark='4E4D50',WolfPale='CFC6B6',WolfLeg='A8A196',Amber='D8942B',Shaft='B98A55',Tip='7E878C',Fletch='EFE6D2')
for m,c in COLORS.items(): material(m,hexc(c),RAMP)
def clear():
    for l in [x for x in bpy.data.objects]: bpy.data.objects.remove(l)
clear() if 'clear' in globals() else 0
names=[n for n in PR if not WANT or n.split('_')[0] in WANT]; obs={n:build(n) for n in names}
for b in obs.values(): b.vertex_groups.clear()
if WANT:
    shown=[]
    for n,b in obs.items():
        j=JOINT[n]; sx=.0
        if 'Fore' in n or 'Hind' in n:
            w=(.14 if 'Fore' in n else .125) if 'Boar' in n else (.19 if 'Fore' in n else .18) if 'Bear' in n else (.085 if 'Fore' in n else .08)
            c=b.copy(); bpy.context.scene.collection.objects.link(c); c.location=(-w,j[1],j[2]); sx=w
        b.location=(sx,j[1],j[2]); shown.append(b)
    if WANT[0]=='Arrow': stage(shown,{'':((.7,-.6,.35),(0,0,0),50)},'v-Arrow')
    else: stage(shown,{'side':((3.9,-.35,1.0),(0,-.25,.52),50),'front':((1.5,-2.7,1.25),(0,-.12,.55),50)},'v-'+WANT[0]+'-')
    sys.exit()
bpy.ops.export_scene.fbx(filepath=TEX+'Fauna.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(dict(colors=COLORS,joints=JOINT),open(TEX+'fauna.json','w'),indent=1); print('PART done')
