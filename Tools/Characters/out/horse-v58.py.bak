"""A saddle horse of the steppe. blender -b --factory-startup -P horse.py -- [view]   (writes out/Horse.fbx, horse.json)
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
# ---------------------------------------------------------------- trunk with the saddle
br=un(ell((0,-.42,1.12),(.225,.33,.30)),ell((0,.02,1.09),(.250,.48,.275)),ell((0,.46,1.14),(.245,.31,.29)),ell((0,-.40,1.33),(.095,.26,.12)),ell((0,-.62,1.08),(.17,.17,.20)),k=.14)
# A woven blanket, the wooden saddle on it, the girth and the stirrups.
cloth=both(grow(br,.016),lambda p:np.maximum(np.abs(p[:,1]+.06)-.33,1.02+.02*np.sin(p[:,1]*30)-p[:,2]),k=.012)
band=both(grow(br,.021),lambda p:np.maximum(np.abs(np.abs(p[:,1]+.06)-.285)-.022,1.03-p[:,2]),k=.006)
seat=un(both(grow(br,.055),lambda p:np.maximum(np.abs(p[:,1]+.06)-.21,1.20-p[:,2]),k=.03),ell((0,-.25,1.475),(.075,.045,.085)),ell((0,.145,1.455),(.150,.045,.075)),k=.03)
girth=both(grow(br,.012),lambda p:np.abs(p[:,1]+.12)-.030,k=.006)
strap=mir(tube([(.262,-.10,1.22),(.295,-.11,1.02),(.300,-.11,.80)],[.012,.012,.012]))
iron=mir(lambda p:np.hypot(np.hypot(p[:,0]-.302,(p[:,2]-.735)*.95)-.062,p[:,1]+.11)-.011)
prop('Horse_Body',(0,0,1.10),(br,'Horse',*B(.36,-.92,.86,.72,1.56),.020,3000),(cloth,'Blanket',*B(.38,-.45,.33,.95,1.52),.015,900),(band,'BlanketEdge',*B(.38,-.45,.33,.95,1.52),.011,500),
 (seat,'Leather',*B(.36,-.36,.25,1.12,1.62),.012,900),(girth,'LeatherDark',*B(.36,-.20,-.04,.72,1.5),.012,300),(strap,'LeatherDark',*B(.36,-.16,-.06,.76,1.26),.007,220),(iron,'Iron',*B(.40,-.16,-.06,.65,.82),.006,240))
# ---------------------------------------------------------------- neck and head in one piece
nk=un(cone((0,-.56,1.17),(0,-.88,1.62),.185,.105),ell((0,-.60,1.13),(.17,.17,.21)),cone((0,-.52,1.30),(0,-.80,1.62),.095,.075),k=.09)
sk=un(ell((0,-.955,1.690),(.092,.145,.105)),mir(ell((.040,-.95,1.645),(.058,.105,.080))),cone((0,-1.02,1.670),(0,-1.300,1.470),.080,.056),ell((0,-1.315,1.455),(.060,.062,.058)),k=.055)
hd=un(nk,sk,k=.06); ex=skin(hd,-1.035,1.708,-.003)
def mane(p):
    y=p[:,1]; top=np.interp(y,[-.98,-.90,-.80,-.70,-.60,-.48,-.40],[1.800,1.800,1.765,1.665,1.545,1.440,1.40]); s=np.abs(np.modf((y*.8+p[:,2]*.6+4)/.050)[0]-.5)*2
    # It falls to the right side of the neck.
    side=np.clip(top-p[:,2],0,.3); c=np.interp(side,[0,.05,.3],[0,.055,.150])
    return np.maximum(np.maximum(p[:,2]-top-.012*(1-s),top-p[:,2]-.23-.03*np.sin(y*46)),np.abs(p[:,0]-c)-.026-.012*s)*.55
strap_=lambda q,w:both(grow(hd,.008),lambda p:np.abs(q(p))-w,k=.004)
nose=strap_(lambda p:(p[:,1]+1.185)*.80+(p[:,2]-1.555)*.58,.013); cheek=strap_(lambda p:np.maximum(np.abs(p[:,2]-1.62-.62*(p[:,1]+1.02))-.0,-1.175-p[:,1])*1.,.012); brow=strap_(lambda p:np.where(p[:,2]>1.60,(p[:,1]+.915)*.95-(p[:,2]-1.70)*.25,1.),.013)
ear=mir(un(both(cone((.058,-.895,1.775),(.078,-.905,1.905),.036,.006),lambda p:-(ell((.070,-.945,1.850),(.018,.026,.055))(p)),k=.006),k=0))
blaze=both(grow(hd,.004),lambda p:np.maximum(np.maximum(np.abs(p[:,0])-.020-.012*np.sin(p[:,2]*22),1.50+.0*p[:,2]-p[:,2]),p[:,1]*.62+p[:,2]*-.78+1.965),k=.006)
rein=mir(tube([(.070,-1.245,1.475),(.135,-.95,1.40),(.155,-.62,1.44),(.070,-.36,1.555),(0,-.30,1.575)],[.0085]*5))
prop('Horse_Head',(0,-.56,1.22),(hd,'Horse',*B(.24,-1.42,-.34,.88,1.86),.0145,2600),(mane,'Mane',*B(.24,-1.02,-.36,1.14,1.84),.011,1100),(ell((.012,-1.02,1.775),(.036,.085,.040)),'Mane',*B(.08,-1.14,-.90,1.70,1.85),.010,160),
 (ear,'Horse',*B(.14,-.98,-.84,1.72,1.93),.007,360),(blaze,'HorsePale',*B(.08,-1.40,-1.0,1.44,1.80),.008,220),(both(grow(hd,.003),lambda p:p[:,1]+1.285,k=.01),'Muzzle',*B(.10,-1.40,-1.24,1.36,1.54),.008,240),
 (mir(ell((.026,-1.365,1.475),(.012,.013,.015))),'EyeDark',*B(.06,-1.39,-1.33,1.44,1.51),.005,80),(mir(ell((ex,-1.035,1.708),(.013,.022,.021))),'EyeDark',*B(.13,-1.08,-1.0,1.67,1.75),.005,140),
 (nose,'LeatherDark',*B(.12,-1.27,-1.05,1.40,1.66),.007,260),(brow,'LeatherDark',*B(.14,-1.0,-.84,1.56,1.84),.007,300))
prop('Horse_Tail',(0,.72,1.24),(un(tube([(0,.70,1.26),(0,.82,1.22),(0,.90,1.02),(0,.90,.78),(0,.87,.55)],[.030,.052,.070,.066,.018]),k=0),'Mane',*B(.12,.62,1.02,.48,1.34),.013,520))
# ---------------------------------------------------------------- legs
hoof=lambda y:both(cone((0,y-.030,.0),(0,y-.004,.105),.066,.046),lambda p:-p[:,2]+.003,k=.008)
prop('Horse_Fore',(0,-.46,1.00),(un(ell((0,-.45,1.00),(.085,.150,.215)),cone((0,-.46,.90),(0,-.47,.58),.076,.046),k=.07),'Horse',*B(.14,-.66,-.24,.50,1.24),.014,640))
prop('Horse_ForeShin',(0,-.47,.58),(un(ell((0,-.475,.57),(.047,.052,.060)),tube([(0,-.47,.56),(0,-.465,.36),(0,-.465,.20),(0,-.490,.10)],[.040,.031,.038,.036]),k=.02),'HorseLeg',*B(.08,-.58,-.38,.06,.65),.009,480),(hoof(-.50),'Hoof',*B(.10,-.62,-.40,-.01,.12),.009,240))
prop('Horse_Hind',(0,.50,1.04),(un(ell((0,.50,1.03),(.105,.215,.250)),cone((0,.50,.88),(0,.66,.60),.100,.050),k=.09),'Horse',*B(.16,.22,.80,.52,1.32),.015,700))
prop('Horse_HindShin',(0,.66,.61),(un(tube([(0,.645,.63),(0,.675,.585),(0,.640,.38),(0,.605,.20),(0,.580,.10)],[.044,.048,.034,.040,.036]),k=.02),'HorseLeg',*B(.08,.50,.76,.06,.70),.009,480),(hoof(.575),'Hoof',*B(.10,.45,.68,-.01,.12),.009,240))
COLORS=dict(Horse='8A5230',HorseLeg='4A2F20',HorsePale='EFE3CF',Muzzle='5A3B2C',Mane='2E2019',EyeDark='17120F',Hoof='2B2320',Blanket='9C2F2A',BlanketEdge='E0B24A',Leather='7A4A28',LeatherDark='4B2D1B',Iron='8C9096')
for m,c in COLORS.items(): material(m,hexc(c),RAMP)
for x in [x for x in bpy.data.objects]: bpy.data.objects.remove(x)
obs={n:build(n) for n in PR}
for b in obs.values(): b.vertex_groups.clear()
print('TRIS',sum(len(b.data.polygons) for b in obs.values()))
if VIEW:
    shown=[]
    for n,b in obs.items():
        j=JOINT[n]; sx=0
        if 'Fore' in n or 'Hind' in n:
            w=.125 if 'Fore' in n else .13
            c=b.copy(); bpy.context.scene.collection.objects.link(c); c.location=(-w,j[1],j[2]); sx=w; shown.append(c)
        b.location=(sx,j[1],j[2]); shown.append(b)
    stage(shown,{'side':((4.9,-.6,1.5),(0,-.2,.95),50),'front':((2.4,-3.9,1.9),(0,-.2,1.0),50)},'v-Horse-'); sys.exit()
if ICON: # head and neck for the belt and the backpack
    from mathutils import Vector
    sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.render.film_transparent=True; sc.render.image_settings.color_mode='RGBA'; sc.view_settings.view_transform='Standard'; sc.render.resolution_x=sc.render.resolution_y=160
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.80,.84,.92,1); bg.inputs[1].default_value=.8
    for e,r,c in((3.4,(48,0,-38),(1,.94,.84)),(1.3,(65,0,140),(.75,.85,1))):
        l=bpy.data.lights.new('s','SUN'); l.energy=e; l.color=c; l.angle=.3; o=bpy.data.objects.new('s',l); o.rotation_euler=[math.radians(a) for a in r]; sc.collection.objects.link(o)
    for n,b in obs.items():
        b.location=JOINT[n]; b.hide_render=n!='Horse_Head'
    cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co; cam.type='ORTHO'; cam.ortho_scale=1.12
    co.location=(-5.2,-3.2,2.5); co.rotation_euler=(Vector((0,-.88,1.46))-Vector(co.location)).to_track_quat('-Z','Y').to_euler()
    os.makedirs(TEX+'icons',exist_ok=True); sc.render.filepath=TEX+'icons/Horse.png'; bpy.ops.render.render(write_still=True); sys.exit()
bpy.ops.export_scene.fbx(filepath=TEX+'Horse.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump(dict(colors=COLORS,joints=JOINT),open(TEX+'horse.json','w'),indent=1); print('PART done')
