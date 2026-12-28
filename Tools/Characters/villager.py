"""blender -b --factory-startup -P villager.py -- [preview names|export]"""
import bpy,sys,os,math,numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from sdf import *; import parts as P,charm
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['preview']
OUT='D:/CONCLUSION/Checks/Shots/'
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def srgb(c): c=np.asarray(c,float); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def hexc(s): return tuple(srgb([int(s[i:i+2],16)/255 for i in(0,2,4)]))+(1,)

def ramp(path):
    n=64; v=np.linspace(0,1,n)[:,None]; u=np.linspace(0,1,n)[None,:]
    s=(v*v*(3-2*v))[...,None]; dark=V(.50,.40,.44); c=dark+(1-dark)*s
    c=c*(1+(V(.93,.50,.46)-1)*u[...,None]); im=np.ones((n,n,4),np.float32); im[...,:3]=c
    i=bpy.data.images.new('VillagerRamp',n,n); i.pixels[:]=im.ravel(); i.filepath_raw=path; i.file_format='PNG'; i.save(); return i
def eye(path):
    n=256; y,x=np.mgrid[0:n,0:n]/(n-1)*2-1; r=np.hypot(x,y); st=lambda a,b,t:np.clip((t-a)/(b-a),0,1)
    c=np.ones((n,n,3))*V(.95,.93,.90); a=np.arctan2(y,x)
    iris=V(.30,.42,.33)*(1+.18*np.sin(a*17)[...,None]*st(.2,.45,r)[...,None])*(1.25-.6*st(-.5,.5,y))[...,None]
    m=(1-st(.60,.64,r))[...,None]; c=c*(1-m)+iris*m
    m=((1-st(.60,.64,r))*st(.53,.59,r))[...,None]; c=c*(1-.75*m)
    m=(1-st(.29,.33,r))[...,None]; c=c*(1-m)+V(.05,.04,.05)*m
    m=(1-st(.10,.135,np.hypot(x+.20,y-.22)))[...,None]; c=c*(1-m)+m
    c=c*(1-.38*st(.05,.75,y))[...,None]
    im=np.ones((n,n,4),np.float32); im[...,:3]=np.clip(c,0,1)
    i=bpy.data.images.new('VillagerEye',n,n); i.pixels[:]=im.ravel(); i.filepath_raw=path; i.file_format='PNG'; i.save(); return i
def iris(path,tone):
    # A larger, calmer iris with a dark rim, light pooled at the bottom and two highlights. One picture per eye colour.
    n=256; y,x=np.mgrid[0:n,0:n]/(n-1)*2-1; r=np.hypot(x,y); st=lambda a,b,t:np.clip((t-a)/(b-a),0,1)
    c=np.ones((n,n,3))*V(.97,.95,.93); a=np.arctan2(y,x); T=V(*[int(tone[i:i+2],16)/255 for i in(0,2,4)])
    I=T*(1.35-.85*st(-.55,.45,y))[...,None]*(1+.07*np.sin(a*23)*st(.25,.5,r))[...,None]+.10*st(.0,.6,-y)[...,None]*(1-st(.35,.62,r))[...,None]
    m=(1-st(.665,.705,r))[...,None]; I=I*(1-.72*st(.52,.68,r))[...,None]; c=c*(1-m)+I*m
    m=(1-st(.30,.37,r))[...,None]; c=c*(1-m)+V(.045,.035,.045)*m
    m=(1-st(.115,.15,np.hypot(x+.22,y-.20)))[...,None]; c=c*(1-m)+m
    m=.55*(1-st(.045,.09,np.hypot(x-.20,y+.24)))[...,None]; c=c*(1-m)+m
    c=c*(1-.34*st(.18,.62,y))[...,None]
    im=np.ones((n,n,4),np.float32); im[...,:3]=np.clip(c,0,1)
    i=bpy.data.images.new(os.path.basename(path),n,n); i.pixels[:]=im.ravel(); i.filepath_raw=path; i.file_format='PNG'; i.save(); return i
TEX='D:/CONCLUSION/Tools/Characters/out/'; os.makedirs(TEX,exist_ok=True)
RAMP,EYE=ramp(TEX+'VillagerRamp.png'),eye(TEX+'VillagerEye.png')

BONES={ # name: head, tail, parent
 'Hips':((0,.0,.94),(0,0,1.04),None),'Spine':((0,0,1.04),(0,0,1.20),'Hips'),'Chest':((0,0,1.20),(0,.01,1.43),'Spine'),
 'Neck':((0,.012,1.43),(0,.014,1.535),'Chest'),'Head':((0,.014,1.535),(0,.014,1.82),'Neck')}
for s,x in(('Left',1),('Right',-1)):
    m=lambda p:(x*p[0],p[1],p[2])
    BONES[s+'Shoulder']=(m((.035,.004,1.405)),m(tuple(P.S)),'Chest'); BONES[s+'UpperArm']=(m(tuple(P.S)),m(tuple(P.E+V(0,.008,0))),s+'Shoulder')
    BONES[s+'LowerArm']=(m(tuple(P.E+V(0,.008,0))),m(tuple(P.W)),s+'UpperArm'); BONES[s+'Hand']=(m(tuple(P.W)),m(tuple(P.W+.12*P.D)),s+'LowerArm')
    BONES[s+'UpperLeg']=(m((.098,.004,.91)),m((.108,-.006,.50)),'Hips'); BONES[s+'LowerLeg']=(m((.108,-.006,.50)),m((.108,.018,.10)),s+'UpperLeg')
    BONES[s+'Foot']=(m((.108,.018,.10)),m((.114,-.10,.035)),s+'LowerLeg'); BONES[s+'Toes']=(m((.114,-.10,.035)),m((.116,-.175,.035)),s+'Foot')

def weights(pts,allow,name):
    c=[]
    for a in allow: c+=[a] if a in BONES else [s+a for s in('Left','Right') if s+a in BONES]
    if 'Skirt' in c: c.remove('Skirt')
    D=[]
    for b in c:
        a,e=V(*BONES[b][0]),V(*BONES[b][1]); d=e-a; t=np.clip((pts-a)@d/(d@d),0,1); q=np.linalg.norm(pts-a-t[:,None]*d,axis=1)
        if b.endswith('Shoulder'): q=q+.045
        if b=='Hips': q=np.maximum(q-.05,.0)
        D.append(q)
    D=np.array(D).T; W=1/(D+.012)**(4.5)
    for i,b in enumerate(c):
        if b.startswith('Left'): W[:,i]*=np.clip((pts[:,0]+.03)/.06,0,1)
        if b.startswith('Right'): W[:,i]*=np.clip((.03-pts[:,0])/.06,0,1)
    if 'Skirt' in allow: # cloth follows the thighs softly, never the shins
        z=pts[:,2]; k=np.clip((.99-z)/.22,0,1)*(.90 if name in('Coat_Sleeveless','Zhupan') else .66); low=z<.98; sw=np.clip(.5+pts[:,0]/(.10 if name in('Coat_Sleeveless','Zhupan') else .26),0,1); sw=sw*sw*(3-2*sw)
        for i,b in enumerate(c):
            if b=='LeftUpperLeg': W[low,i]=(k*sw)[low]
            elif b=='RightUpperLeg': W[low,i]=(k*(1-sw))[low]
            elif b=='Hips': W[low,i]=(1-k)[low]
            else: W[low,i]=np.where(z[low]>.95,W[low,i]*0,0)
    W/=np.maximum(W.sum(1,keepdims=True),1e-12); W[W<.03]=0; W/=np.maximum(W.sum(1,keepdims=True),1e-12)
    return c,W

MATS=['Skin','Hair','Linen','ClothA','ClothB','Trim','Accent','Leather','Sole','Fur','Bead','Lips','Wood','Metal','Brass','Leaf','ClothC']
def material(n,color,tex,rough=.8):
    m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=='BSDF_PRINCIPLED')
    i=t.nodes.new('ShaderNodeTexImage'); i.image=tex; mx=t.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1
    t.links.new(i.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=color; t.links.new(mx.outputs[2],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; return m

SHINE=dict(Skin=.58,Hair=.46,Leather=.52,Sole=.6,Metal=.4,Brass=.35,Lips=.42,Bead=.35)
def gloss():
    for n,x in SHINE.items():
        b=next(q for q in bpy.data.materials[n].node_tree.nodes if q.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=x
        if n in('Metal','Brass'): b.inputs['Metallic'].default_value=.55
def build(name,lod=1.):
    spec=P.PARTS[name]; mirrored=name.startswith('Hands'); vs,fs,ms,uv,ns,order=[],[],[],[],[],[]; base=0
    full=un(*[s[0] for s in spec['subs']],k=0)
    for f,mat,lo,hi,vox,tris,occ,tint in spec['subs']:
        p,q=mesh(f,lo,hi,vox)
        me=bpy.data.meshes.new('t'); me.from_pydata(p.tolist(),[],q.tolist()); ob=bpy.data.objects.new('t',me); bpy.context.scene.collection.objects.link(ob)
        d=ob.modifiers.new('d','DECIMATE'); d.ratio=min(1,tris*lod/(2*len(q)))
        ev=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); p=np.array([v.co for v in ev.vertices]); T=[tuple(x.vertices) for x in ev.polygons]
        bpy.data.objects.remove(ob)
        nn=grad(f,p,.0025); shade=ao(full,p,nn); bl=tint(p) if tint else np.zeros(len(p))
        for side in((1,-1) if mirrored else (1,)):
            k=V(side,1,1); vs.append(p*k); ns.append(nn*k); uv.append(np.column_stack([.03+.94*bl,.04+.92*shade]))
            fs+=[tuple(base+i for i in(t if side>0 else t[::-1])) for t in T]; ms+=[mat]*len(T); base+=len(p)
    if spec['slot']=='Head': # eyeballs, planar UV facing forward
        EY,r,big=spec.get('eye',(P.EYE,.0262,1.))
        for side in(1,-1):
            c=V(*P.h(side*EY[0],*EY[1:])); n0,n1=(16,8) if lod==1 else (10,5); pt=[];
            for i in range(n1+1):
                for j in range(n0):
                    t=i/n1*math.pi*.55; a=j/n0*2*math.pi; pt.append(V(math.sin(t)*math.cos(a),-math.cos(t),math.sin(t)*math.sin(a)))
            pt=np.array(pt); toe=side*.10; R=np.array([[math.cos(toe),-math.sin(toe),0],[math.sin(toe),math.cos(toe),0],[0,0,1]])
            vs.append(c+(pt@R.T)*r); ns.append(pt@R.T); uv.append(np.column_stack([.5+pt[:,0]*.5/big,.5+pt[:,2]*.5/big]))
            for i in range(n1):
                for j in range(n0):
                    a,b,c2,d2=i*n0+j,i*n0+(j+1)%n0,(i+1)*n0+(j+1)%n0,(i+1)*n0+j
                    for t in((a,c2,b),(a,d2,c2)): 
                        if len({tuple(np.round(pt[q],6)) for q in t})==3: fs.append(tuple(base+q for q in t)); ms.append('Eye')
            base+=len(pt)
    vs,ns,uv=np.concatenate(vs),np.concatenate(ns),np.concatenate(uv)
    me=bpy.data.meshes.new(name+('' if lod==1 else '_LOD1')); me.from_pydata(vs.tolist(),[],fs); used=list(dict.fromkeys(ms))
    for m in used: me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
    me.polygons.foreach_set('material_index',[used.index(m) for m in ms]); me.polygons.foreach_set('use_smooth',[True]*len(fs))
    l=me.uv_layers.new(name='UV'); idx=np.zeros(len(me.loops),int); me.loops.foreach_get('vertex_index',idx); l.data.foreach_set('uv',uv[idx].ravel().astype(np.float32))
    me.update(); me.normals_split_custom_set_from_vertices(ns.tolist())
    # face winding must agree with the field normals
    ob=bpy.data.objects.new(me.name,me); bpy.context.scene.collection.objects.link(ob)
    c,Wt=weights(vs,spec['bones'],name)
    for i,b in enumerate(c):
        g=ob.vertex_groups.new(name=b)
        for v in np.nonzero(Wt[:,i])[0]: g.add([int(v)],float(Wt[v,i]),'REPLACE')
    fl=np.mean([(np.cross(vs[t[1]]-vs[t[0]],vs[t[2]]-vs[t[0]])@ns[t[0]])>0 for t in fs[:400]])
    print('PART',name,len(vs),len(fs),'outward %.2f'%fl); return ob

RES=(700,900)
def stage(objs,cams,prefix):
    sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x,sc.render.resolution_y=RES
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.55,.62,.70,1); bg.inputs[1].default_value=.75
    for e,r,c in((3.2,(50,0,-35),(1,.93,.82)),(1.0,(60,0,130),(.7,.8,1))):
        l=bpy.data.lights.new('s','SUN'); l.energy=e; l.color=c; l.angle=.15; o=bpy.data.objects.new('s',l); o.rotation_euler=[math.radians(a) for a in r]; sc.collection.objects.link(o)
    sc.view_settings.view_transform='Standard'
    c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co
    from mathutils import Vector
    for n,(e,t,lens) in cams.items():
        co.location=e; co.rotation_euler=(Vector(t)-Vector(e)).to_track_quat('-Z','Y').to_euler(); c.lens=lens; sc.render.filepath=OUT+prefix+n+'.png'; bpy.ops.render.render(write_still=True)

if A[0]=='preview':
    for i,n in enumerate(A[1:]):
        o=P.OUTFITS[n]
        for m in list(bpy.data.materials): bpy.data.materials.remove(m)
        for x in list(bpy.data.objects): bpy.data.objects.remove(x)
        for m in MATS: material(m,hexc({**dict(Wood='8A5F3A',Metal='99A2A6'),**o['colors']}[m]),RAMP)
        material('Eye',(1,1,1,1),iris(TEX+'Iris_'+o['colors']['Iris']+'.png',o['colors']['Iris']) if 'Iris' in o['colors'] else EYE,.25)
        gloss()
        obs=[build(q) for q in o['parts'].split()+(A[1:].index(n)<1)*['Tool_Axe']]
        stage(obs,{'full':((.9,-4.3,1.35),(0,0,.95),60),'face':((.28,-1.25,1.68),(0,0,1.62),70),'back':((-1.6,3.9,1.5),(0,0,.95),60)},'b-'+n+'-')

# ================================================================ rig, clips, export
from mathutils import Matrix,Vector,Quaternion
def rig():
    a=bpy.data.armatures.new('Rig'); o=bpy.data.objects.new('Rig',a); bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active=o; bpy.ops.object.mode_set(mode='EDIT')
    for n,(hd,tl,p) in BONES.items():
        b=a.edit_bones.new(n); b.head=hd; b.tail=tl; b.parent=a.edit_bones.get(p) if p else None
    bpy.ops.object.mode_set(mode='POSE')
    for b in o.pose.bones: b.rotation_mode='QUATERNION'
    return o
X,Y,Z=Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)); Dv=Vector(P.D)
def pose(c):
    """Readable controls (degrees) to rotations about the rest axes. Positive = forward / bend."""
    g=lambda k,d=0:c.get(k,d); R=lambda ax,a:Matrix.Rotation(math.radians(a),3,ax); q={}
    q['Hips']=R(Z,g('hipYaw'))@R(X,g('hipLean'))@R(Y,g('hipRoll'))
    for b,w in(('Spine',.45),('Chest',.55)): q[b]=R(Z,g('twist')*w)@R(X,g('lean')*w)@R(Y,g('side')*w)
    q['Neck']=R(X,g('nod')*.4)@R(Z,g('look')*.4); q['Head']=R(X,g('nod')*.6)@R(Z,g('look')*.6)@R(Y,g('tilt'))
    for s,x in(('L',1),('R',-1)):
        n='Left' if x>0 else 'Right'; d=Vector((x*Dv.x,0,Dv.z)); ax=d.cross(-Y)
        q[n+'Shoulder']=R(Y,-x*g('shrug'+s)); q[n+'UpperArm']=R(X,-g('arm'+s))@R(Y,x*(43-g('out'+s,4)))@R(d,x*g('roll'+s))
        q[n+'LowerArm']=R(ax,g('elbow'+s,14)); q[n+'Hand']=R(ax,g('wrist'+s))@R(d,x*g('turn'+s))
        t,k=g('leg'+s),g('knee'+s,2); q[n+'UpperLeg']=R(X,-t)@R(Y,-x*g('wide'+s,1.5)); q[n+'LowerLeg']=R(X,k); q[n+'Foot']=R(X,t*1.-k+g('foot'+s)-g('hipLean')); q[n+'Toes']=R(X,-g('toe'+s))
    return q,Vector((g('x'),g('y'),g('z')))
FPS=30
def clip(o,name,sec,fn):
    act=bpy.data.actions.new(name); act.use_fake_user=True; o.animation_data_create(); o.animation_data.action=act; n=round(sec*FPS); prev={}
    for f in range(0,n+1,1):
        q,l=pose(fn(f/n))
        for b,m in q.items():
            pb=o.pose.bones[b]; r=pb.bone.matrix_local.to_3x3(); w=(r.inverted()@m@r).to_quaternion()
            if b in prev and prev[b].dot(w)<0: w.negate()
            prev[b]=w; pb.rotation_quaternion=w; pb.keyframe_insert('rotation_quaternion',frame=f)
        pb=o.pose.bones['Hips']; pb.location=pb.bone.matrix_local.to_3x3().inverted()@l; pb.keyframe_insert('location',frame=f)
    print('CLIP',name,n); return act
s_=lambda t,k=1,p=0:math.sin(2*math.pi*(t*k+p))
def keys(ks):
    def f(t):
        for (a,p),(b,q) in zip(ks,ks[1:]):
            if a<=t<=b:
                u=(t-a)/(b-a); u=u*u*(3-2*u); return {k:p.get(k,q.get(k,0))*(1-u)+q.get(k,p.get(k,0))*u for k in {*p,*q}}
        return ks[-1][1]
    return f
def gait(sw,kn,arm,lean,bob,el,duty):
    def f(t):
        c=dict(lean=lean,hipLean=lean*.3,nod=-lean*.9,twist=-7*s_(t)*arm/28,hipYaw=5*s_(t),hipRoll=2.2*s_(t,1,.25),z=-bob*.9+bob*math.cos(4*math.pi*(t+duty)))
        for s,p in(('L',0),('R',.5)):
            a=s_(t,1,p); v=math.cos(2*math.pi*(t+p)) # v>0: leg travels forward
            c['leg'+s]=sw*a+sw*.18; c['knee'+s]=6+kn*max(0,v)**1.3+(kn*.18)*max(0,a)*(v<0); c['foot'+s]=(-16*max(0,a)*(v>-.6) if sw<30 else 0)+ (sw*.55)*max(0,-a)*(1 if v>-.6 else .4); c['toe'+s]=0
            c['arm'+s]=-arm*a; c['elbow'+s]=el+ (el*.25)*-a; c['out'+s]=6
        return c
    return f
IDLE=dict(legL=2,kneeL=5,legR=-1,kneeR=3,wideL=4,wideR=4,armL=2,armR=4,outL=7,outR=7,elbowL=18,elbowR=22,z=-.004)
def idle(t): return {**IDLE,'lean':1+1.3*s_(t,2),'shrugL':1.2*s_(t,2),'shrugR':1.2*s_(t,2),'look':9*s_(t),'nod':-1+1.5*s_(t,2,.1),'hipRoll':1.6*s_(t),'x':.012*s_(t),'armL':2+2*s_(t,2,.2),'armR':4+2*s_(t,2,.3)}
ST=dict(legL=20,kneeL=26,legR=-14,kneeR=12,wideL=6,wideR=7,z=-.045)
chop=keys([(0,{**ST,'lean':8,'twist':0,'armR':52,'armL':50,'outR':-6,'outL':-14,'elbowR':42,'elbowL':44,'wristR':0,'nod':-4}),
  (.42,{**ST,'z':-.02,'lean':-12,'twist':-26,'armR':138,'armL':112,'outR':4,'outL':-22,'elbowR':74,'elbowL':74,'wristR':24,'nod':8,'look':18}),
  (.50,{**ST,'z':-.02,'lean':-13,'twist':-27,'armR':142,'armL':115,'outR':4,'outL':-22,'elbowR':78,'elbowL':76,'wristR':26,'nod':9,'look':19}),
  (.63,{**ST,'z':-.075,'lean':25,'twist':10,'armR':56,'armL':52,'outR':-10,'outL':-20,'elbowR':12,'elbowL':16,'wristR':-34,'nod':-12,'look':-6}),
  (.74,{**ST,'z':-.072,'lean':23,'twist':9,'armR':55,'armL':52,'outR':-10,'outL':-20,'elbowR':15,'elbowL':18,'wristR':-32,'nod':-11,'look':-5}),
  (1,{**ST,'lean':8,'twist':0,'armR':52,'armL':50,'outR':-6,'outL':-14,'elbowR':42,'elbowL':44,'wristR':0,'nod':-4})])
B_=dict(legL=34,kneeL=44,legR=6,kneeR=34,wideL=7,wideR=8,z=-.105,hipLean=14,nod=-14)
def gather(t):
    a,b=max(0,s_(t))**.8,max(0,-s_(t))**.8
    return {**B_,'lean':26+3*s_(t,2),'twist':10*s_(t),'armR':38+38*a,'elbowR':70-52*a,'armL':38+38*b,'elbowL':70-52*b,'outR':2,'outL':2,'wristR':14*a,'wristL':14*b,'look':-7*s_(t)}
def reap(t):
    u=s_(t); return {**B_,'z':-.15,'legL':42,'kneeL':58,'legR':10,'kneeR':46,'hipLean':20,'lean':40+3*s_(t,1,.25),'twist':20*u,'armR':58+6*s_(t,1,.2),'outR':12-22*u,'elbowR':26+14*u,'wristR':-10,'armL':62,'outL':-6+8*u,'elbowL':34,'nod':-22,'look':-8*u}
def sleep(t): return dict(lean=1.2*s_(t),armL=2,armR=3,outL=11,outR=13,elbowL=10,elbowR=16,wideL=4,wideR=5,footL=22,footR=26,kneeL=4,kneeR=8,legR=4,nod=7,look=12)
def trade(t):
    k=max(0,s_(t))**.7; return {**idle(t),'armL':8,'elbowL':78,'outL':20,'rollL':-42,'armR':16+26*k,'elbowR':34+48*k+7*s_(t,4)*k,'outR':10+9*k,'rollR':24*k,'turnR':-20*k,'nod':3*s_(t,3),'look':7*s_(t,1,.1),'tilt':3*k}
def talk(t):
    a,b=max(0,s_(t))**.7,max(0,s_(t,1,.42))**.7
    return {**idle(t),'armR':14+30*a,'elbowR':30+62*a+8*s_(t,3)*a,'outR':8+12*a,'rollR':22*a,'turnR':-34*a,'armL':10+24*b,'elbowL':26+56*b,'outL':8+10*b,'rollL':20*b,'turnL':-30*b,'nod':4*s_(t,2),'tilt':5*s_(t,1,.2),'look':5*s_(t)}
def hold(t): return {**idle(t),'armR':14+1.5*s_(t),'elbowR':74+2*s_(t,1,.2),'outR':10,'wristR':0}
def carry(t): return {**idle(t),**{k+s:v for s in 'LR' for k,v in dict(arm=22+1.2*s_(t),elbow=66+1.5*s_(t,1,.2),out=0,wrist=0).items()}}
AIR=dict(armL=40,armR=6,outL=34,outR=36,elbowL=40,elbowR=44)
jump=keys([(0,dict(legL=38,kneeL=62,legR=30,kneeR=66,z=-.10,lean=20,armL=-34,armR=-38,outL=12,outR=12,elbowL=26,elbowR=28,nod=-14)),
  (.22,{**AIR,'legL':16,'kneeL':8,'legR':-16,'kneeR':18,'footL':26,'footR':30,'lean':-4,'armL':46,'armR':-18,'outL':38,'outR':30}),
  (.55,{**AIR,'legL':44,'kneeL':62,'legR':8,'kneeR':54,'footL':12,'footR':24,'lean':8,'nod':-4}),
  (.85,{**AIR,'legL':22,'kneeL':18,'legR':4,'kneeR':16,'footL':8,'footR':12,'lean':6,'armL':18,'armR':8,'nod':4}),
  (1,{**AIR,'legL':24,'kneeL':24,'legR':8,'kneeR':24,'footL':6,'footR':8,'lean':9,'armL':12,'armR':6,'nod':3})])
# Blows. They begin and end in the pose that holds a weapon. Contact at 46 percent, 0.24 of 0.52 seconds.
GU={**IDLE,'armR':16,'elbowR':76,'outR':10,'wristR':0,'armL':14,'elbowL':48,'outL':8,'lean':2,'twist':0,'look':0,'nod':0}
hew=keys([(0,GU),(.27,{**GU,'lean':-9,'twist':-30,'armR':146,'outR':10,'elbowR':84,'wristR':30,'armL':64,'outL':-4,'elbowL':58,'look':20,'nod':8}),
  (.46,{**GU,'lean':24,'twist':20,'armR':64,'outR':-10,'elbowR':8,'wristR':-32,'armL':30,'outL':14,'elbowL':70,'look':-12,'nod':-12}),
  (.60,{**GU,'lean':27,'twist':30,'armR':36,'outR':-20,'elbowR':14,'wristR':-34,'armL':8,'outL':22,'elbowL':74,'look':-18,'nod':-14}),(1,GU)])
slash=keys([(0,GU),(.27,{**GU,'lean':-5,'twist':-42,'armR':112,'outR':58,'elbowR':86,'wristR':16,'armL':40,'outL':4,'elbowL':70,'look':30,'nod':2}),
  (.46,{**GU,'lean':12,'twist':16,'armR':82,'outR':4,'elbowR':8,'wristR':-16,'armL':16,'outL':22,'elbowL':76,'look':-10,'nod':-6}),
  (.62,{**GU,'lean':14,'twist':44,'armR':58,'outR':-34,'elbowR':26,'wristR':-24,'armL':0,'outL':30,'elbowL':70,'look':-28,'nod':-8}),(1,GU)])
back=keys([(0,GU),(.27,{**GU,'lean':2,'twist':42,'armR':84,'outR':-40,'elbowR':92,'wristR':10,'armL':4,'outL':26,'elbowL':70,'look':-26,'nod':0}),
  (.46,{**GU,'lean':8,'twist':-4,'armR':84,'outR':10,'elbowR':8,'wristR':-14,'armL':22,'outL':14,'elbowL':74,'look':4,'nod':-4}),
  (.62,{**GU,'lean':6,'twist':-36,'armR':70,'outR':58,'elbowR':18,'wristR':-18,'armL':34,'outL':6,'elbowL':78,'look':24,'nod':-4}),(1,GU)])
FI={**GU,'armR':34,'elbowR':112,'outR':4,'armL':44,'elbowL':108,'outL':2,'lean':6}
punch=keys([(0,FI),(.25,{**FI,'twist':-26,'armR':18,'elbowR':122,'outR':14,'look':18,'lean':2}),(.46,{**FI,'twist':32,'armR':88,'elbowR':5,'outR':-10,'armL':30,'look':-22,'lean':14}),
  (.60,{**FI,'twist':26,'armR':80,'elbowR':24,'outR':-8,'armL':32,'look':-18,'lean':12}),(1,FI)])
# Sitting. The origin is the middle of the seat, 0.49 above the floor, the feet are in front.
SI=dict(legL=84,legR=80,kneeL=86,kneeR=78,wideL=7,wideR=8,z=-.40,y=.06,hipLean=-4,lean=5,nod=-2,armL=16,armR=18,elbowL=44,elbowR=42,outL=0,outR=1,rollL=-16,rollR=-16,footL=-2,footR=2)
def sit(t): return {**SI,'lean':5+1.4*s_(t,2),'look':10*s_(t),'nod':-2+2*s_(t,2,.1),'side':1.2*s_(t),'shrugL':1.2*s_(t,2),'shrugR':1.2*s_(t,2)}
def dine(t):
    k=max(0,s_(t,1,-.1))**.6; return {**SI,'lean':12+3*(1-k),'armR':46+14*k,'elbowR':54+62*k,'outR':0,'rollR':-10-14*k,'wristR':10*k,'armL':44,'elbowL':52,'outL':2,'nod':-10+6*k,'look':2*s_(t)}
SITS=[('Sit',4,sit),('Dine',2.6,dine)]
# Crafts of the settlement: a smith at the anvil with the iron in the left hand, a furrier who scrapes a hide on its frame.
FO=dict(legL=16,kneeL=20,legR=-10,kneeR=10,wideL=7,wideR=8,z=-.03,armL=38,elbowL=40,outL=-8,wristL=0,rollL=-10)
forge=keys([(0,{**FO,'lean':10,'twist':-4,'armR':64,'elbowR':84,'outR':6,'wristR':6,'nod':-10,'look':4}),
  (.34,{**FO,'z':-.02,'lean':4,'twist':-16,'armR':112,'elbowR':104,'outR':12,'wristR':26,'nod':-4,'look':12}),
  (.52,{**FO,'z':-.045,'lean':17,'twist':6,'armR':52,'elbowR':20,'outR':-16,'wristR':-46,'nod':-14,'look':-2}),
  (.60,{**FO,'z':-.04,'lean':15,'twist':4,'armR':56,'elbowR':32,'outR':-13,'wristR':-30,'nod':-13,'look':-1}),
  (1,{**FO,'lean':10,'twist':-4,'armR':64,'elbowR':84,'outR':6,'wristR':6,'nod':-10,'look':4})])
def scrape(t):
    u=.5+.5*s_(t,1,.25); return dict(legL=18,kneeL=22,legR=-12,kneeR=12,wideL=7,wideR=8,z=-.035-.02*u,lean=6+13*(1-u),nod=-4-8*(1-u),twist=3*s_(t),armR=48+44*u,armL=46+42*u,elbowR=46-8*u,elbowL=48-8*u,outR=-8,outL=-8,wristR=6-20*u,wristL=6-20*u,look=3*s_(t,1,.1))
TRADES=[('Forge',1.2,forge),('Scrape',1.7,scrape)]
# A book in both hands on a bench. Now and then the right hand turns a page.
def read(t):
    k=max(0,s_(t,1,.30)-.6)/.4; return {**SI,'lean':11+.8*s_(t,2),'armR':17+5*k,'armL':17,'elbowR':90+7*k,'elbowL':90,'outR':-12-9*k,'outL':-12,'rollR':14*k,'rollL':0,'turnR':-25,'turnL':-25,'wristR':6*k,'wristL':0,'nod':17+1.5*s_(t,2,.1),'look':5*s_(t,1,.05)}
STUDY=[('Read',6,read)]
# A lighter manner for grown women: the weight on one leg, folded hands, a narrow step. The same motions, so any figure may wear it.
IW=dict(legL=-2,kneeL=2,legR=7,kneeR=17,wideL=1.5,wideR=2.5,footR=6,hipYaw=5,z=-.006)
def idle_w(t):
    k=max(0,s_(t,1,-.18)-.35)/.65; k=k*k*(3-2*k)   # now and then a hand goes up to the hair
    a=dict(armL=10,elbowL=62,outL=11,rollL=52,turnL=34,wristL=10,armR=13,elbowR=66,outR=11,rollR=54,turnR=34,wristR=10); b=dict(armR=64,elbowR=132,outR=30,rollR=8,turnR=14,wristR=18)
    c={q:v*(1-k)+b.get(q,v)*k for q,v in a.items()}
    return {**IW,**c,'x':.020+.006*s_(t),'hipRoll':-3.6-.8*s_(t),'side':3.4+.6*s_(t),'lean':-1.5+1.1*s_(t,3),'twist':-4+2*s_(t),'shrugL':1.0*s_(t,3),'shrugR':1.0*s_(t,3),'look':8*s_(t,1,.1),'nod':2+2*s_(t,2,.1),'tilt':-4.5+2.5*s_(t,1,.3)}
def step_w(sw,kn,arm,lean,bob,el,duty,run=0):
    g=gait(sw,kn,arm,lean,bob,el,duty)
    def f(t):
        c=g(t); c.update(hipRoll=(4.2 if not run else 2.6)*s_(t,1,.25),hipYaw=6.5*s_(t),side=(-2.6 if not run else -1.4)*s_(t,1,.25),tilt=1.4*s_(t,1,.25),x=.010*s_(t,1,.25))
        for s in 'LR': c['wide'+s]=.2; c['out'+s]=9 if not run else 12; c['turn'+s]=-14
        return c
    return f
def talk_w(t):
    a,b=max(0,s_(t))**.7,max(0,s_(t,1,.42))**.7; i=idle_w(0.)
    return {**i,'lean':-1+1.2*s_(t,2),'armR':13+16*a,'elbowR':66+22*a+6*s_(t,3)*a,'outR':11+4*a,'rollR':54-42*a,'turnR':34-54*a,'armL':10+14*b,'elbowL':62+20*b,'outL':11+3*b,'rollL':52-36*b,'turnL':34-48*b,'nod':2+3.5*s_(t,2),'tilt':-3+6*s_(t,1,.2),'look':6*s_(t)}
WOMAN=[('IdleW',8,idle_w),('WalkW',1.0,step_w(23,42,17,1,.015,24,.10)),('RunW',.64,step_w(37,78,34,9,.032,70,.02,1)),('TalkW',3.2,talk_w)]
BLOWS=[('Hew',.52,hew),('Slash',.52,slash),('Back',.52,back),('Punch',.46,punch)]
CLIPS=[('Idle',4,idle),('Walk',1.0,gait(25,46,24,3,.018,16,.10)),('Run',.64,gait(40,82,42,13,.034,74,.02)),('Chop',1.25,chop),('Gather',2.4,gather),('Reap',1.7,reap),('Sleep',4,sleep),('Trade',5,trade),('Jump',.66,jump),('Talk',3.2,talk),('Hold',4,hold),('Carry',4,carry)]

def assemble(names,lods=(1.,.26)):
    o=rig(); obs=[]
    for n in names:
        for l in lods:
            b=build(n,l); b.parent=o; m=b.modifiers.new('Rig','ARMATURE'); m.object=o; obs.append(b)
    return o,obs
if A[0]=='export' or A[0]=='poses':
    pass
if A[0]=='poses':
    who=A[1]; o_=P.OUTFITS[who]
    for m in MATS: material(m,hexc({**dict(Wood='8A5F3A',Metal='99A2A6'),**o_['colors']}[m]),RAMP)
    material('Eye',(1,1,1,1),iris(TEX+'Iris_'+o_['colors']['Iris']+'.png',o_['colors']['Iris']) if 'Iris' in o_['colors'] else EYE,.25)
    gloss(); tool={'Chop':'Tool_Axe','Reap':'Tool_Sickle','Hew':'Tool_Axe','Slash':'Tool_Axe','Back':'Tool_Axe','Forge':'Tool_Axe'}
    o,obs=assemble(o_['parts'].split()+['Tool_Axe','Tool_Sickle'],(1.,)); first=True
    for spec in A[2:]:
        n,t=spec.split(':'); c=next(c for c in CLIPS+BLOWS+SITS+TRADES+STUDY+WOMAN if c[0]==n)
        if n not in bpy.data.actions: clip(o,*c)
        o.animation_data.action=bpy.data.actions[n]; o.animation_data.action_slot=bpy.data.actions[n].slots[0]
        bpy.context.scene.frame_set(round(float(t)*c[1]*30))
        for b in obs:
            if b.name.startswith('Tool'): b.hide_render=b.name!=tool.get(n)
        stage(obs,{'':((2.5,-3.7,1.4),(0,0,.95),55)},'p-'+n+t.replace('.','')+'-')
        for l in [x for x in bpy.data.objects if x.type in('LIGHT','CAMERA')]: bpy.data.objects.remove(l)
if A[0]=='blows':
    # Only bones and moves. The avatar of Villager.fbx reads them.
    FPS=60; o=rig(); bpy.context.scene.render.fps=60
    for c in BLOWS: clip(o,*c)
    if bpy.context.mode!='OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    for b in o.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    bpy.ops.export_scene.fbx(filepath=TEX+'Blows.fbx',object_types={'ARMATURE'},add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL',bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.1,use_armature_deform_only=True,path_mode='STRIP')
if A[0] in('sits','trades','study'):
    # Only bones and moves. The avatar of Villager.fbx reads them.
    o=rig(); bpy.context.scene.render.fps=30
    for c in dict(sits=SITS,trades=TRADES,study=STUDY)[A[0]]: clip(o,*c)
    if bpy.context.mode!='OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    for b in o.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    bpy.ops.export_scene.fbx(filepath=TEX+dict(sits='Sits.fbx',trades='Trades.fbx',study='Study.fbx')[A[0]],object_types={'ARMATURE'},add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL',bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.1,use_armature_deform_only=True,path_mode='STRIP')
def EXPORT(path):
    bpy.ops.export_scene.fbx(filepath=path,object_types={'ARMATURE','MESH'},add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.2,use_armature_deform_only=True,path_mode='STRIP')
if A[0]=='charm':
    # Only what is new: the parts of charm.py on the same bones and the four moves. Villager.fbx itself is not touched.
    for m in MATS+['Eye']: bpy.data.materials.new(m)
    o,obs=assemble(charm.NEW); bpy.context.scene.render.fps=30
    for c in WOMAN: clip(o,*c)
    if bpy.context.mode!='OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    for b in o.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    EXPORT(TEX+'Charm.fbx')
    import json; json.dump({n:P.PARTS[n]['slot'] for n in charm.NEW},open(TEX+'charm.json','w'),indent=1)
if A[0]=='export':
    for m in MATS+['Eye']: bpy.data.materials.new(m)
    o,obs=assemble(list(P.PARTS))
    bpy.context.scene.render.fps=30
    for c in CLIPS: clip(o,*c)
    bpy.ops.object.mode_set(mode='OBJECT') if bpy.context.mode!='OBJECT' else None
    for b in o.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
    bpy.ops.export_scene.fbx(filepath=TEX+'Villager.fbx',object_types={'ARMATURE','MESH'},add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.2,use_armature_deform_only=True,path_mode='STRIP')
    bpy.ops.wm.save_as_mainfile(filepath=TEX+'Villager.blend')
    import json; json.dump(dict(outfits=P.OUTFITS,slots={n:p['slot'] for n,p in P.PARTS.items()}),open(TEX+'villager.json','w'),indent=1)
