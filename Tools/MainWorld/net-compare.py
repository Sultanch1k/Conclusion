# Compares what every game wrote down with what the host had at the same moment of the world.
import bisect,math,statistics as S
me={'host':'Кость','g1':'Марічка','g2':'Іван','g3':'Петро'}
def load(n):
    out=[]
    for l in open(f'D:/CONCLUSION/Checks/net-{n}.log',encoding='utf-8',errors='replace'):
        if not l.startswith('POS '): continue
        p=l.split(); d={}
        for x in p[2:]:
            a=x.split(':')
            if len(a)==3: d[me[n] if a[0]=='me' else a[0]]=(float(a[1]),float(a[2]))
        out.append((float(p[1]),d))
    return out
h=load('host'); t=[x[0] for x in h]
print('host frames',len(h),'clock',t[0],t[-1])
for g in('g1','g2','g3'):
    err={}
    for s,d in load(g):
        if 'Кость' not in d: continue   # at home
        i=bisect.bisect(t,s)
        if not 0<i<len(t) or t[i]-t[i-1]>60: continue
        for k,(x,z) in d.items():
            best=None
            # A picture is up to a quarter of a second old, so take the nearest place of the host's track around that time.
            for j in range(max(1,i-2),min(len(t),i+2)):
                a,b=h[j-1][1].get(k),h[j][1].get(k)
                if not a or not b: continue
                dx,dz=b[0]-a[0],b[1]-a[1]; L=dx*dx+dz*dz
                u=0 if L<1e-9 else max(0,min(1,((x-a[0])*dx+(z-a[1])*dz)/L))
                e=math.hypot(a[0]+u*dx-x,a[1]+u*dz-z); best=e if best is None else min(best,e)
            if best is not None: err.setdefault(k,[]).append(best)
    print(g,{k:(len(v),round(S.median(v),2),round(max(v),2)) for k,v in sorted(err.items())})
