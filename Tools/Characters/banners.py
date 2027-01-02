"""The standards of the khan and of the king (block 61): the same pole as the Cossack one, another cloth.
blender -b --factory-startup -P banners.py -- [preview names]   (writes out/Banners.fbx, banners.json).   The front looks to -Y.
[ПРОПОЗИЦІЯ] The sign of the Girays is the comb-shaped tamga; the shade of the cloth and the stripes of the king are ours."""
import os
_W=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'war.py'),encoding='utf8').read()
exec(_W.split('\n# the mast: 6 m')[0].split('import os\n',1)[1])
for m,c in dict(KhanBlue='2E6E9E',KhanGold='E2B03E').items():
    COLORS[m]=c
    if m not in bpy.data.materials: material(m,hexc(c),RAMP)
bar=lambda x,z,a,b:(lambda p:np.maximum(np.abs(p[:,0]-x)-a,np.abs(p[:,2]-z)-b))
many=lambda *F:(lambda p:np.min([f(p) for f in F],axis=0))
tamga=many(bar(.78,4.18,.34,.055),bar(.78,3.93,.055,.30),bar(.495,3.93,.055,.30),bar(1.065,3.93,.055,.30))
stripe=lambda p:np.maximum(np.abs(p[:,2]-3.92+.05*p[:,0]**2*.25)-.22,flag(p)-.012)
pole=(un(cone((0,0,0),(0,0,4.95),.042,.030),*[cone((s*.34,0,0),(0,0,.75),.030) for s in(-1,1)],cone((0,.36,0),(0,0,.75),.030),k=.008),'WoodDark',(-.4,-.1,-.03),(.4,.42,5.0),.020,700)
moon=lambda p:np.maximum(np.maximum(np.hypot(p[:,0],p[:,2]-5.16)-.13,-(np.hypot(p[:,0],p[:,2]-5.22)-.11)),np.abs(p[:,1])-.016)
spear=un(loft([(4.93,0,0,.030,.030),(5.02,0,0,.055,.020),(5.12,0,0,.050,.014),(5.30,0,0,.006,.006)]),ell((0,0,4.93),(.045,.045,.035)),k=.01)
def standard(n,cloth,parts,edge,top): prop(n,pole,(flagG(),cloth,(-.02,-.2,3.05),(2.05,.2,4.75),.026,2400),*parts,(on_flag(hem),edge,(0,-.2,3.05),(2.05,.2,4.75),.018,1500),(top,'Brass',(-.15,-.08,4.85),(.15,.08,5.34),.011,300),lod=.3)
standard('Banner_Khan','KhanBlue',[(on_flag(tamga),'KhanGold',(.35,-.2,3.55),(1.2,.2,4.35),.014,1100)],'KhanGold',un(moon,ell((0,0,4.98),(.045,.045,.06)),k=.01))
standard('Banner_Crown','Red',[(on_flag(stripe),'Cream',(0,-.2,3.55),(2.05,.2,4.25),.016,1300)],'Yellow',spear)
exec('sc=bpy.context.scene; RES='+_T.split('\nsc=bpy.context.scene; RES=')[1].replace('Folk.fbx','Banners.fbx').replace('folk.json','banners.json'))
