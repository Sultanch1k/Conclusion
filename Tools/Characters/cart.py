"""The cart of the merchant. blender -b --factory-startup -P cart.py   (writes out/Cart.fbx and a picture)"""
import sys,os; sys.argv=['x','--','none']
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P
PR=P.PARTS; PR.clear()
def wheel(cx,cy,r=.46):
    def f(p):
        x,y,z=p[:,0]-cx,p[:,1]-cy,p[:,2]-r; d=np.hypot(x,z)
        rim=np.maximum(np.abs(d-r+.055)-.045,np.abs(y)-.042)
        hub=np.maximum(d-.095+.18*np.abs(y),np.abs(y)-.12)
        s=np.pi/4; a=np.arctan2(z,x); a=a-s*np.round(a/s); spoke=np.maximum(np.hypot(d*np.sin(a),y)-.026,d-r+.05)
        return np.minimum(np.minimum(rim,hub),spoke)
    return f
def tyre(cx,cy,r=.46):
    return lambda p:np.maximum(np.abs(np.hypot(p[:,0]-cx,p[:,2]-r)-r+.004)-.011,np.abs(p[:,1]-cy)-.047)
W=[(x,y) for x in(-.82,.82) for y in(-.80,.80)]
side=lambda s:un(tube([(-1.36,s*.80,1.26),(1.36,s*.80,1.26)],[.036,.036]),tube([(-1.28,s*.55,.74),(1.28,s*.55,.74)],[.040,.040]),
 *[cone((x,s*.55,.74),(x,s*.80,1.26),.022) for x in np.linspace(-1.2,1.2,9)],k=.004)
frame=un(box((0,0,.70),(1.27,.52,.028),.01),*[box((0,y,.63),(1.30,.045,.05),.012) for y in(-.30,.30)],*[box((s*1.25,0,.86),(.026,.52,.15),.012) for s in(1,-1)],k=.0)
under=un(*[cone((x,-.80,.46),(x,.80,.46),.046) for x in(-.82,.82)],*[box((x,0,.535),(.07,.46,.06),.015) for x in(-.82,.82)],
 tube([(.8,0,.55),(1.7,0,.52),(3.05,0,.46)],[.050,.046,.036]),tube([(2.86,-.62,.50),(2.86,0,.53),(2.86,.62,.50)],[.034,.042,.034]),k=.01)
sacks=un(*[bump(ell(c,r),lambda p:.010*np.sin(p[:,0]*17)*np.sin(p[:,1]*15)) for c,r in(((-.80,-.16,.94),(.34,.25,.21)),((-.72,.24,.93),(.33,.22,.20)),((-.78,.03,1.19),(.31,.24,.17)))],k=.015)
ties=un(*[ell(c,(.05,.05,.05)) for c in((-.44,-.16,.98),(-.37,.24,.97),(-.45,.03,1.22))],k=0)
P.part('Cart',['Hips'],
 (un(*[wheel(*w) for w in W],k=0),'Wood',(-1.32,-.96,-.02),(1.32,.96,.96),.017,5200,None,None),
 (un(*[tyre(*w) for w in W],k=0),'Iron',(-1.32,-.96,-.03),(1.32,.96,.96),.013,1500,None,None),
 (frame,'Wood',(-1.34,-.58,.55),(1.34,.58,1.04),.022,900,None,None),
 (un(side(1),side(-1),k=0),'WoodDark',(-1.42,-.88,.66),(1.42,.88,1.32),.016,2600,None,None),
 (under,'WoodDark',(-.95,-.86,.38),(3.12,.86,.62),.020,1200,None,None),slot='Prop')
P.part('CartLoad',['Hips'],(sacks,'Linen',(-1.2,-.5,.68),(-.35,.5,1.42),.022,1100,None,None),(ties,'Withy',(-.52,-.24,.9),(-.3,.32,1.3),.014,150,None,None),slot='Prop')
COL=dict(Wood='9A6B3F',WoodDark='6B452A',Iron='4A4A50',Linen='D8CDB4',Withy='8A6A44')
for m,c in COL.items(): material(m,hexc(c),RAMP)
r=rig(); obs=[build(n,1.) for n in('Cart','CartLoad')]
for b in obs: b.vertex_groups.clear(); print('PART size',b.name,tuple(round(v,2) for v in b.dimensions),len(b.data.polygons))
bpy.data.objects.remove(r)
bpy.ops.export_scene.fbx(filepath=TEX+'Cart.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
stage(obs,{'':((3.6,-4.6,2.5),(.5,0,.62),45)},'q-cart')
