"""Belongings left where the hero fell. blender -b --factory-startup -P bundle.py   (writes out/Bundle.fbx)"""
import sys,os; sys.argv=['x','--','none']
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from villager import *
import parts as P
PR=P.PARTS; PR.clear()
wr=lambda p:.009*np.sin(np.arctan2(p[:,0],p[:,1])*9)*np.clip((p[:,2]-.12)/.2,0,1)
body=un(ell((0,0,.20),(.31,.27,.22)),ell((.01,0,.40),(.14,.13,.10)),ell((.02,0,.52),(.13,.12,.045)),k=.10)
sack=both(bump(body,wr),lambda p:-p[:,2],k=.01)
# a strap round the neck of the sack and one over the side
cord=both(grow(bump(body,wr),.016),lambda p:np.abs(p[:,2]-.435)-.024,k=.008)
roll=tube([(-.36,-.27,.095),(.30,-.33,.095)],[.092,.092])
bands=un(*[both(grow(roll,.012),lambda p,x=x:np.abs(p[:,0]-x)-.022,k=.006) for x in(-.20,.13)],k=0)
pouch=both(un(box((.33,.12,.11),(.075,.12,.10),.035),box((.375,.12,.155),(.045,.125,.065),.03),k=.01),lambda p:-p[:,2],k=.01)
P.part('Bundle',['Hips'],(sack,'Sack',(-.4,-.36,-.02),(.42,.36,.62),.014,1100,None,None),(cord,'Leather',(-.3,-.3,.38),(.3,.3,.49),.009,420,None,None),
 (roll,'ClothB',(-.48,-.44,-.02),(.42,-.16,.21),.012,300,None,None),(bands,'Leather',(-.25,-.44,-.03),(.2,-.16,.22),.008,240,None,None),(pouch,'Leather',(.2,-.04,-.02),(.48,.28,.26),.011,300,None,None),slot='Prop')
COL=dict(Sack='CDB58A',Leather='7A4A2C',ClothB='7E3340')
for m,c in COL.items(): material(m,hexc(c),RAMP)
r=rig(); b=build('Bundle',1.); b.vertex_groups.clear(); bpy.data.objects.remove(r)
bpy.ops.export_scene.fbx(filepath=TEX+'Bundle.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
stage([b],{'':((.9,-1.5,.95),(0,0,.24),40)},'q-bundle')
