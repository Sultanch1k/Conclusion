"""Things for learning (block 29): an open book. Same way as folk.py.   blender -b --factory-startup -P study.py -- [preview names]   (writes out/Book.fbx, study.json)"""
import sys,os
MINE=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); sys.argv=['x','--']
exec(open(os.path.join(HERE,'folk.py'),encoding='utf8').read().split('\nsc=bpy.context.scene; RES')[0].replace("ARGS=sys.argv","_A=sys.argv"))
PR.clear(); LOD.clear()
for m,c in dict(Page='F1E6CC',Cover='7A3A2C',Ink='8B7762').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
def leaf(f,s,a=.20): # one half of the book, turned a little to the reader
    c,n=math.cos(s*a),math.sin(s*a)
    return lambda p:f(np.column_stack([c*p[:,0]+n*p[:,1],-n*p[:,0]+c*p[:,1],p[:,2]]))
# The reader looks from -Y, the top of the page is +Z.
prop('Book',(un(*[leaf(box((s*.083,.012,0),(.083,.006,.118),.004),s) for s in(-1,1)],cone((0,.012,-.112),(0,.012,.112),.010),k=.004),'Cover',(-.2,-.06,-.14),(.2,.05,.14),.006,420),
 (un(*[leaf(bump(box((s*.076,-.006,0),(.074,.012,.108),.006),lambda p:.004*np.cos(p[:,0]*42)),s) for s in(-1,1)],k=.003),'Page',(-.18,-.07,-.13),(.18,.03,.13),.006,520),
 (un(*[leaf(box((s*.076,-.0215,z),((.052 if i%4!=3 else .036),.0016,.0030),.001),s) for s in(-1,1) for i,z in enumerate(np.linspace(.078,-.078,9))],k=0),'Ink',(-.16,-.08,-.10),(.16,0,.10),.0028,900),lod=0)
sc=bpy.context.scene; RES=(900,700); stage.__globals__["RES"]=RES
if MINE:
    b=build('Book',1.); b.vertex_groups.clear(); print('PART',len(b.data.polygons),[round(x,3) for x in b.dimensions]); b.location.z=.2
    stage([b],{'':((.16,-.62,.62),(0,0,.2),45)},'v-Book'); sys.exit()
b=build('Book',1.); b.vertex_groups.clear(); print('PART',len(b.data.polygons),[round(x,3) for x in b.dimensions])
bpy.ops.export_scene.fbx(filepath=TEX+'Book.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
json.dump({m:COLORS[m] for m in('Page','Cover','Ink')},open(TEX+'study.json','w'),indent=1); print('PART done')
