"""Signed distance modelling for CONCLUSION art. Numpy only, meshes are built for Blender.
A shape is a function (N,3)->(N,). Units are metres, z up, the figure faces -Y."""
import numpy as np
V=lambda *a: np.array(a,float)

def ell(c,r):
    c,r=V(*c),V(*r)
    def f(p):
        q=(p-c)/r; k0=np.linalg.norm(q,axis=1); k1=np.linalg.norm(q/r,axis=1)
        return np.where(k1<1e-9,-r.min(),k0*(k0-1)/np.maximum(k1,1e-9))
    return f
def cone(a,b,ra,rb=None,sx=1.):
    """Capsule with varying radius."""
    a,b=V(*a),V(*b); rb=ra if rb is None else rb; d=b-a; l=max(d@d,1e-12)
    def f(p):
        t=np.clip((p-a)@d/l,0,1); return np.linalg.norm(p-a-t[:,None]*d,axis=1)-(ra+(rb-ra)*t)
    return f
def tube(pts,rad):
    pts=[V(*p) for p in pts]
    return un(*[cone(pts[i],pts[i+1],rad[i],rad[i+1]) for i in range(len(pts)-1)],k=0)
def box(c,h,r=.01,R=None):
    c,h=V(*c),V(*h)-r
    def f(p):
        q=p-c
        if R is not None: q=q@R
        q=np.abs(q)-h
        return np.linalg.norm(np.maximum(q,0),axis=1)+np.minimum(q.max(1),0)-r
    return f
def smin(a,b,k):
    if k<=0: return np.minimum(a,b)
    h=np.maximum(k-np.abs(a-b),0)/k; return np.minimum(a,b)-h*h*k*.25
def un(*fs,k=.02):
    def f(p):
        d=fs[0](p)
        for g in fs[1:]: d=smin(d,g(p),k)
        return d
    return f
def cut(a,b,k=.01): return lambda p:-smin(-a(p),b(p),k)
def both(a,b,k=.0): return lambda p:-smin(-a(p),-b(p),k)
def grow(a,t): return lambda p:a(p)-t
def bump(a,g): return lambda p:a(p)-g(p)
def mir(a): return lambda p:a(np.column_stack([np.abs(p[:,0]),p[:,1],p[:,2]]))
def flip(a): return lambda p:a(p*V(-1,1,1))
def half(n,d): 
    n=V(*n)/np.linalg.norm(n); return lambda p:p@n-d
def loft(rows,k=8.):
    """Vertical body of elliptical sections: rows of (z, cx, cy, rx, ry), smoothly interpolated."""
    r=np.array(sorted(rows),float); z=r[:,0]
    m=np.gradient(r,z,axis=0) if len(r)>2 else np.zeros_like(r)
    def f(p):
        q=np.clip(p[:,2],z[0],z[-1]); i=np.clip(np.searchsorted(z,q)-1,0,len(z)-2); h=z[i+1]-z[i]; t=(q-z[i])/h
        w=lambda c:((2*t**3-3*t**2+1)*r[i,c]+(t**3-2*t**2+t)*h*m[i,c]+(-2*t**3+3*t**2)*r[i+1,c]+(t**3-t**2)*h*m[i+1,c])
        rx,ry=np.maximum(w(3),.003),np.maximum(w(4),.003); x=(p[:,0]-w(1))/rx; y=(p[:,1]-w(2))/ry
        k0=np.sqrt(x*x+y*y); k1=np.sqrt((x/rx)**2+(y/ry)**2)
        d=np.where(k1<1e-6,-np.minimum(rx,ry),k0*(k0-1)/np.maximum(k1,1e-6))*.9
        c=np.maximum(z[0]-p[:,2],p[:,2]-z[-1]); return -smin(-d,-c,.012)
    return f

def grad(f,p,e=1e-3):
    g=np.column_stack([f(p+V(*(e*(np.arange(3)==i))))-f(p-V(*(e*(np.arange(3)==i)))) for i in range(3)])
    return g/np.maximum(np.linalg.norm(g,axis=1),1e-12)[:,None]

def mesh(f,lo,hi,s):
    """Naive surface nets, projected onto the surface."""
    lo,hi=V(*lo),V(*hi); n=np.ceil((hi-lo)/s).astype(int)+1
    ax=[lo[i]+s*np.arange(n[i]) for i in range(3)]
    G=np.stack(np.meshgrid(*ax,indexing='ij'),-1).reshape(-1,3)
    d=np.concatenate([f(c) for c in np.array_split(G,max(1,len(G)//200000))]).reshape(n)
    b=d<0; assert b.any(),'empty shape'
    acc=np.zeros(tuple(n-1)+(3,)); cnt=np.zeros(tuple(n-1))
    for a in range(3):
        o=[i for i in range(3) if i!=a]
        s0=[slice(None)]*3; s1=[slice(None)]*3; s0[a]=slice(0,-1); s1[a]=slice(1,None)
        x=b[tuple(s0)]!=b[tuple(s1)]; I=np.argwhere(x); da=d[tuple(s0)][x]; db=d[tuple(s1)][x]
        pt=I.astype(float); pt[:,a]+=da/(da-db)
        for u in (0,1):
            for v in (0,1):
                c=I.copy(); c[:,o[0]]-=u; c[:,o[1]]-=v
                ok=((c>=0)&(c<n-1)).all(1); np.add.at(acc,tuple(c[ok].T),pt[ok]); np.add.at(cnt,tuple(c[ok].T),1)
    cell=cnt>0; idx=-np.ones(cell.shape,int); idx[cell]=np.arange(cell.sum())
    P=lo+s*(acc[cell]/cnt[cell][:,None]); F=[]
    for a in range(3):
        o=[(a+1)%3,(a+2)%3]; s0=[slice(None)]*3; s1=[slice(None)]*3; s0[a]=slice(0,-1); s1[a]=slice(1,None)
        x=b[tuple(s0)]!=b[tuple(s1)]; I=np.argwhere(x); sg=b[tuple(s0)][x]
        ok=((I[:,o]>0)&(I[:,o]<n[o]-1)).all(1); I=I[ok]; sg=sg[ok]; q=[]
        for u,v in((1,1),(0,1),(0,0),(1,0)):
            c=I.copy(); c[:,o[0]]-=u; c[:,o[1]]-=v; q.append(idx[tuple(c.T)])
        q=np.column_stack(q); q[~sg]=q[~sg][:,::-1]; F.append(q)
    F=np.concatenate(F)
    for _ in range(3): P-=np.clip(f(P),-s*.5,s*.5)[:,None]*grad(f,P)
    return P,F

def ao(f,P,N,steps=(.012,.03,.06,.10)):
    o=np.zeros(len(P)); w=1.
    for h in steps: o+=w*np.maximum(0,h-f(P+N*h))/h; w*=.75
    return np.clip(1-.42*o,.0,1)
