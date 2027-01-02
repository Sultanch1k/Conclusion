"""Pictures of the finds and landmarks for the notebook: transparent, 384 x 384. blender -b --factory-startup -P finds_icons.py"""
import os
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'finds.py'),encoding='utf8').read().split('\nfor k in LOD')[0])
sc=bpy.context.scene; stage.__globals__['RES']=(384,384)
OUT='D:/CONCLUSION/Checks/Estate56/Assets/Resources/Finds/Icons/'; os.makedirs(OUT,exist_ok=True)
import mathutils
for n in PR:
    if n in('Find_Stand','Find_Shelf','Mark_Pit','Mark_Rag'): continue
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    b=build(n,1.); b.vertex_groups.clear(); V=[v.co for v in b.data.vertices]; lo=[min(v[i] for v in V) for i in range(3)]; hi=[max(v[i] for v in V) for i in range(3)]; c=mathutils.Vector([(a+d)/2 for a,d in zip(lo,hi)]); r=max(hi[0]-lo[0],hi[2]-lo[2])
    stage([b],{'':((c.x-r*.55,c.y-r*2.6,c.z+r*.55),tuple(c),42)},'i-'+n)
    for o in list(bpy.data.objects):
        if o.type=='MESH' and o!=b: bpy.data.objects.remove(o)
    cam=sc.camera; cam.location=c+mathutils.Vector((-r*.45,-r*2.6,r*.45)); cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.type='ORTHO'; cam.data.ortho_scale=r*1.18
    sc.render.film_transparent=True; sc.render.image_settings.file_format='PNG'; sc.render.image_settings.color_mode='RGBA'; sc.render.resolution_x=sc.render.resolution_y=384; sc.render.filepath=OUT+n+'.png'; bpy.ops.render.render(write_still=True); print('ICON',n)
