"""Pictures of the dyer's table and of painted signs. blender -b --factory-startup -P dyes_icons.py"""
import os
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'dyes.py'),encoding='utf8').read().split('\nfor k in LOD')[0])
sc=bpy.context.scene; stage.__globals__['RES']=(384,384)
OUT='D:/CONCLUSION/Checks/Estate56/Assets/Resources/Dyes/Icons/'; os.makedirs(OUT,exist_ok=True)
import mathutils
def shot(name,parts,paint=None,yaw=.45):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    B=[build(n,1.) for n in parts]
    if paint:
        m=bpy.data.materials['SignPaint']; src=bpy.data.materials[paint]
        for b in B:
            for s in b.material_slots:
                if s.material==m: s.material=src
    for b in B: b.vertex_groups.clear()
    g=bpy.data.materials.get('SignGold')
    if g:
        for n in g.node_tree.nodes:
            if n.type=='BSDF_PRINCIPLED':
                for l in list(n.inputs['Base Color'].links): g.node_tree.links.remove(l)
                n.inputs['Base Color'].default_value=(.80,.42,.04,1)
    V=[v.co for b in B for v in b.data.vertices]; lo=[min(v[i] for v in V) for i in range(3)]; hi=[max(v[i] for v in V) for i in range(3)]; c=mathutils.Vector([(a+d)/2 for a,d in zip(lo,hi)]); r=max(hi[0]-lo[0],hi[2]-lo[2])
    stage(B,{'':((c.x-r*.55,c.y-r*2.6,c.z+r*.55),tuple(c),42)},'i-'+name)
    for o in list(bpy.data.objects):
        if o.type=='MESH' and o not in B: bpy.data.objects.remove(o)
    cam=sc.camera; cam.location=c+mathutils.Vector((-r*yaw,-r*2.6,r*.45)); cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.type='ORTHO'; cam.data.ortho_scale=r*1.18
    sc.render.film_transparent=True; sc.render.image_settings.file_format='PNG'; sc.render.image_settings.color_mode='RGBA'; sc.render.resolution_x=sc.render.resolution_y=384; sc.render.filepath=OUT+name+'.png'; bpy.ops.render.render(write_still=True); print('ICON',name)
shot('Table',['Dye_Table'])
shot('Sign_Bare',['Sign_Post','Sign_Board'])
shot('Sign_Red',['Sign_Board'],'DyeRed',.1); shot('Sign_Amber',['Sign_Board'],'DyeAmber',.1); shot('Sign_Blue',['Sign_Board'],'DyeBlue',.1)
for n in('Sun','Ear','Star','Wave'): shot('Crest_'+n,['Crest_'+n],None,0)
shot('Sign_Gold',['Sign_Board','Sign_Frame'],None,.1); shot('Clear',['Dye_Flask'])
