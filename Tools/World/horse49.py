"""python -X utf8 horse49.py  From the roads of the 48 world (routes.json) makes the distances of the post and the race courses: Horses/HorseRoads.cs."""
import json,heapq,math,collections
B='D:/CONCLUSION/Checks/B48/Tools/World/'; OUT='D:/CONCLUSION/Checks/Lead48/Assets/Scripts/World/Horses/HorseRoads.cs'
m=json.load(open(B+'out48/routes.json',encoding='utf8')); N=[(n['x'],n['z']) for n in m['nodes']]
w=json.load(open('D:/CONCLUSION/Checks/Lead48/map48.json',encoding='utf8'))
adj=collections.defaultdict(list)
for i,e in enumerate(m['edges']):
    if e['crossing']!='ferry': adj[e['a']].append((e['b'],e['length'],i)); adj[e['b']].append((e['a'],e['length'],i))
def dj(s,ban=()):
    d={s:0};pr={};q=[(0,s)]
    while q:
        c,u=heapq.heappop(q)
        if c>d[u]: continue
        for v,L,i in adj[u]:
            c2=c+L*(6 if i in ban else 1)
            if c2<d.get(v,1e9)-1e-6: d[v]=c2;pr[v]=(u,i);heapq.heappush(q,(c2,v))
    return d,pr
def way(pr,s,t):
    ns=[t];es=[]
    while ns[-1]!=s: u,i=pr[ns[-1]]; ns.append(u);es.append(i)
    return ns[::-1],es[::-1]
near=lambda x,z:min(adj,key=lambda i:(math.dist(N[i],(x,z)),i))
st=[('YamHost',-57.8,77.45,'Криничанське коло'),('YamCrown',-424.19,-2.72,'Мостищенський гін'),('YamTsar',2.04,633.69,'Путивльська верста'),('YamKhan',-62.31,-672.02,'Ханський байге'),('YamSich',527.57,-352.56,'Січовий обʼїзд')]
elen=[e['length'] for e in m['edges']]
places=[(p['name'],near(p['x'],p['z'])) for p in w['places']]
rows=[];courses=[]
for id,x,z,name in st:
    s=near(x,z); d,pr=dj(s)
    rows.append([round(d.get(n,0)) for _,n in places])
    best=None; far=sorted(n for n in d if 150<d[n]<480)
    for u in far:
        a,ea=way(pr,s,u); d2,p2=dj(u,set(ea))
        for v in far[::3]:
            if v==u or v not in d2: continue
            b,eb=way(p2,u,v)
            if sum(elen[i] for i in ea+eb)>900: continue
            d3,p3=dj(v,set(ea+eb)) if False else (None,None)
            c,ec=way(pr,s,v); c=c[::-1]
            al=ea+eb+ec; L=sum(elen[i] for i in al)
            if not 760<=L<=1080: continue
            uniq=sum(elen[i] for i in set(al))/L
            sc=uniq-abs(L-900)/3000
            if best is None or sc>best[0]: best=(sc,L,uniq,a+b[1:]+c[1:])
    # The gates stand where roads bend and meet: between them a road may curve.
    pts=[N[i] for i in best[3]]; out=pts
    keep=[out[0]]
    for q in out[1:-1]:
        if math.dist(keep[-1],q)>=25: keep.append(q)
    keep.append(out[-1]); courses.append((id,name,keep,round(best[1])))
    print(id,name,'metres',round(best[1]),'unique',round(best[2],2),'gates',len(keep))
f=lambda v:f'{v:.1f}f'.replace('.0f','')
s='''using UnityEngine;

namespace Conclusion.World
{
    // Made by Tools/World/horse49.py from the roads of the world. Do not edit by hand.
    public static class HorseRoads
    {
        public static readonly string[] stations={'''+','.join(f'"{i[0]}"' for i in st)+'''};
        public static readonly string[] names={'''+','.join(f'"{n}"' for n,_ in places)+'''};
        public static readonly Vector2[] spots={'''+','.join(f'new({f(N[i][0])},{f(N[i][1])})' for _,i in places)+'''};
        // Metres by road from every station, zero where only a ferry goes.
        public static readonly int[][] metres={'''+',\n            '.join('new[]{'+','.join(map(str,r))+'}' for r in rows)+'''};
        public static readonly string[] courses={'''+','.join(f'"{c[1]}"' for c in courses)+'''};
        public static readonly int[] lengths={'''+','.join(str(c[3]) for c in courses)+'''};
        public static readonly Vector2[][] gates=
        {
'''+',\n'.join('            new Vector2[]{'+','.join(f'new({f(x)},{f(z)})' for x,z in c[2])+'}' for c in courses)+'''
        };
    }
}
'''
open(OUT,'w',encoding='utf8',newline='\n').write(s); [print(st[i][0],sorted(r)) for i,r in enumerate(rows)]
