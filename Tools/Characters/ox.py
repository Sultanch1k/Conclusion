"""The grey ox of the steppe with lyre horns, and the yoke for two. blender -b --factory-startup -P ox.py -- [view]   (writes out/Ox.fbx, ox.json)
Front looks to -Y, which is Unity +Z. Every moving part has its origin in the joint; joints go to horse.json."""
import sys,os; VIEW='view' in sys.argv; ICON='icon' in sys.argv
sys.argv=['x','--','none']; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P, json
PR=P.PARTS; PR.clear(); JOINT={}
def prop(n,at,*subs):
    at=V(*at); JOINT[n]=at.tolist()
    P.part(n,['Hips'],*[((lambda p,f=f:f(p+at)),m,tuple(V(*lo)-at),tuple(V(*hi)-at),v,t,None,None) for f,m,lo,hi,v,t in subs],slot='Prop')
def skin(f,y,z,sink=.004):
    x=np.linspace(0,.4,1600); return float(x[np.argmax(f(np.column_stack([x,np.full(1600,y),np.full(1600,z)]))>0)])-sink
B=lambda x,y0,y1,z0,z1:((-x,y0,z0),(x,y1,z1))
O=(0,0,1.05)
br=un(ell((0,-.50,1.06),(.27,.36,.37)),ell((0,.02,1.02),(.31,.52,.34)),ell((0,.50,1.10),(.26,.32,.31)),ell((0,-.50,1.38),(.10,.24,.12)),ell((0,-.74,.98),(.15,.20,.26)),k=.14)
dew=lambda p:np.maximum(ell((0,-.84,.86),(.030,.20,.24))(p),-9)
prop('Ox_Body',O,(un(br,dew,k=.05),'OxCoat',*B(.40,-1.10,.90,.56,1.60),.020,2600),(un(tube([(0,.78,1.30),(0,.87,1.18),(0,.88,.90),(0,.87,.66)],[.030,.022,.016,.014]),k=0),'OxCoat',*B(.06,.70,.96,.60,1.36),.011,260),(un(ell((0,.87,.58),(.036,.036,.085)),k=0),'OxDark',*B(.06,.78,.96,.46,.70),.011,160))
N=(0,-.78,1.22)
hd=un(ell((0,-.80,1.22),(.15,.24,.20)),ell((0,-1.02,1.30),(.125,.16,.150)),cone((0,-1.04,1.27),(0,-1.34,1.10),.112,.074),k=.08)
muz=un(ell((0,-1.345,1.085),(.088,.070,.072)),k=0)
ears=mir(un(cone((.10,-.98,1.345),(.27,-.96,1.315),.040,.022),k=.01))
eyes=mir(ell((.108,-1.10,1.315),(.014,.022,.020)))
horn=mir(tube([(.070,-1.00,1.415),(.190,-1.00,1.470),(.330,-1.02,1.590),(.355,-1.03,1.760),(.285,-1.00,1.920)],[.040,.037,.030,.021,.006]))
tip=mir(tube([(.352,-1.030,1.800),(.325,-1.016,1.868),(.284,-1.000,1.926)],[.0205,.0150,.0075]))
prop('Ox_Head',N,(un(hd,ears,k=.02),'OxCoat',*B(.32,-1.48,-.50,.94,1.52),.014,1700),(muz,'OxDark',*B(.13,-1.46,-1.24,.98,1.19),.012,220),(eyes,'EyeDark',*B(.15,-1.14,-1.06,1.28,1.35),.006,120),(horn,'Horn',*B(.42,-1.10,-.92,1.36,1.96),.0115,700),(tip,'OxDark',*B(.40,-1.08,-.94,1.76,1.96),.008,180))
prop('Ox_Fore',(0,-.52,.96),(un(ell((0,-.50,.94),(.100,.150,.22)),cone((0,-.52,.86),(0,-.53,.50),.085,.055),cone((0,-.53,.50),(0,-.52,.14),.050,.043),k=.05),'OxCoat',*B(.16,-.72,-.28,.10,1.20),.014,620),(un(cone((0,-.53,.10),(0,-.54,.02),.052,.064),k=0),'Hoof',*B(.10,-.64,-.42,0,.14),.011,120))
prop('Ox_Hind',(0,.52,1.00),(un(ell((0,.52,.98),(.115,.205,.25)),cone((0,.54,.84),(0,.66,.54),.100,.055),cone((0,.66,.54),(0,.60,.14),.050,.043),k=.06),'OxCoat',*B(.17,.24,.80,.10,1.28),.015,660),(un(cone((0,.59,.10),(0,.58,.02),.052,.064),k=0),'Hoof',*B(.10,.48,.70,0,.14),.011,120))
# The yoke lies on two necks, 1.1 m apart, the pole goes back to the wagon.
prop('Ox_Yoke',(0,0,0),(un(cone((-.95,-.72,1.52),(.95,-.72,1.52),.050,.050),cone((0,-.72,1.48),(0,1.55,.70),.045,.055),*[cone((x+s*.20,-.72,1.55),(x+s*.20,-.74,.98),.020,.018) for x in(-.55,.55) for s in(-1,1)],*[cone((x-.20,-.74,.99),(x+.20,-.74,.99),.020,.020) for x in(-.55,.55)],k=.008),'Wood',*B(1.05,-.86,1.66,.60,1.66),.016,900))
COLORS=dict(OxCoat='A9A59B',OxDark='3A3532',EyeDark='17120F',Horn='E6DCC4',Hoof='2B2320',Wood='8A5F3A')
for m,c in COLORS.items(): material(m,hexc(c),RAMP)
for x in [x for x in bpy.data.objects]: bpy.data.objects.remove(x)
obs={n:build(n) for n in PR}
for b in obs.values(): b.vertex_groups.clear()
print('PART TRIS',sum(len(b.data.polygons) for b in obs.values()))
if VIEW:
    shown=[]
    for n,b in obs.items():
        j=JOINT[n]; sx=0
        if 'Fore' in n or 'Hind' in n:
            w=.15; c=b.copy(); bpy.context.scene.collection.objects.link(c); c.location=(-w,j[1],j[2]); sx=w; shown.append(c)
        b.location=(sx,j[1],j[2]); shown.append(b)
    obs['Ox_Yoke'].hide_render=True
    stage(shown,{'side':((4.9,-.9,1.5),(0,-.2,.95),50),'front':((2.4,-3.9,1.9),(0,-.3,1.0),50)},'v-Ox-'); sys.exit()
bpy.ops.export_scene.fbx(filepath=TEX+'Ox.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(dict(colors=COLORS,joints=JOINT),open(TEX+'ox.json','w'),indent=1); print('PART done')
