using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Block 67: the gables of the houses of trade were five boxes on top of each other and looked like stairs. Each box becomes a slice of one straight gable.
// The roofs of the bakery and the barber become the second part of their model and get tiles. The old file is kept in Checks/Backup/67-firm.
public static class Gable67Art
{
    const string book="Assets/Art/Village/Wide/FirmMeshes.asset";
    sealed class Brick { public List<int> at=new(); public Vector3 mid, size, along; public float low, high, wide, thin; }
    public static void Build()
    {
        int done=0, roofs=0;
        foreach(var m in AssetDatabase.LoadAllAssetsAtPath(book).OfType<Mesh>())
        {
            var p=m.vertices; var tri=m.triangles; var n=m.normals; var bricks=Split(p,tri); bool changed=false;
            var slices=bricks.Where(b=>Mathf.Abs(b.thin-.2f)<.02f && b.wide>.3f && b.high-b.low>.3f && b.high-b.low<.9f).ToList();
            foreach(var pile in slices.GroupBy(b=>(Mathf.RoundToInt(b.mid.x*10),Mathf.RoundToInt(b.mid.z*10))))
            {
                var five=pile.OrderBy(b=>b.low).ToArray(); if(five.Length!=5 || five.Zip(five.Skip(1),(a,b)=>a.wide-b.wide).Any(x=>x<.3f)) continue;
                var head=five[0].at.Where(i=>p[i].y>five[0].high-.01f).Select(i=>Vector3.Dot(p[i]-five[0].mid,five[0].along)).ToArray(); if(head.Max()-head.Min()<five[0].wide-.05f) continue; // already straight
                float deep=five[0].wide/.9f, step=(five[4].low-five[0].low)/4, foot=five[0].low;
                float Wide(float y) { float k=Mathf.Clamp01((y-foot)/(step*5)); return Mathf.Max(.02f,Mathf.Min(deep,(1-k)*(deep+1.2f)-.16f)); }
                // The lowest slice is as wide as the wall, so the knee of the line lies between two slices only once.
                foreach(var b in five) foreach(int i in b.at) { bool top=p[i].y>(b.low+b.high)/2; float y=top?b.low+step:b.low; float s=Vector3.Dot(p[i]-b.mid,b.along); p[i]+=b.along*(Mathf.Sign(s)*Wide(y)/2-s); if(top) p[i].y=y+(b==five[4]?0:.004f); }
                done++; changed=true;
            }
            if(changed) { var used=new HashSet<int>(slices.SelectMany(b=>b.at)); for(int t=0;t<tri.Length;t+=3) if(used.Contains(tri[t])) { var c=Vector3.Cross(p[tri[t+1]]-p[tri[t]],p[tri[t+2]]-p[tri[t]]); if(c.sqrMagnitude>1e-10f) n[tri[t]]=n[tri[t+1]]=n[tri[t+2]]=c.normalized; } m.vertices=p; m.normals=n; m.RecalculateBounds(); EditorUtility.SetDirty(m); }
            if(m.name is "Bakery_4E8C78" or "Barber_A33B32" && m.subMeshCount==1)
            {
                // The two slopes are the only big things in this paint that lie aslant.
                var slopes=new HashSet<int>(bricks.Where(b=>b.at.Count>=8 && b.high-b.low>1 && b.size.x>1.5f && b.size.z>1.5f).OrderByDescending(b=>b.size.x*b.size.z).Take(2).SelectMany(b=>b.at)); if(slopes.Count==0) { Debug.Log("ART no slopes in "+m.name); continue; }
                var rest=new List<int>(); var roof=new List<int>(); for(int t=0;t<tri.Length;t+=3) (slopes.Contains(tri[t])?roof:rest).AddRange(new[]{tri[t],tri[t+1],tri[t+2]}); m.subMeshCount=2; m.SetTriangles(rest,0); m.SetTriangles(roof,1); EditorUtility.SetDirty(m); roofs++; Debug.Log($"ART roof {m.name} {roof.Count/3} of {tri.Length/3}");
            }
        }
        AssetDatabase.SaveAssets(); Debug.Log($"ART gables {done} roofs {roofs}");
    }
    static List<Brick> Split(Vector3[] p,int[] tri)
    {
        var up=Enumerable.Range(0,p.Length).ToArray(); int Top(int i) { while(up[i]!=i) i=up[i]=up[up[i]]; return i; }
        var seen=new Dictionary<(int,int,int),int>(); for(int i=0;i<p.Length;i++) { var k=(Mathf.RoundToInt(p[i].x*1000),Mathf.RoundToInt(p[i].y*1000),Mathf.RoundToInt(p[i].z*1000)); if(seen.TryGetValue(k,out int o)) up[Top(i)]=Top(o); else seen[k]=i; }
        for(int t=0;t<tri.Length;t+=3) { up[Top(tri[t])]=Top(tri[t+1]); up[Top(tri[t+2])]=Top(tri[t+1]); }
        var all=new List<Brick>();
        foreach(var g in Enumerable.Range(0,p.Length).GroupBy(Top))
        {
            var b=new Brick{at=g.ToList()}; var low=p[g.First()]; var high=low; foreach(int i in g) { low=Vector3.Min(low,p[i]); high=Vector3.Max(high,p[i]); } b.mid=(low+high)/2; b.size=high-low; b.low=low.y; b.high=high.y;
            // The longer level edge of an upright box, whichever way it is turned.
            var foot=g.Where(i=>p[i].y<low.y+.005f).Select(i=>p[i]).ToList(); var corners=new List<Vector3>(); foreach(var q in foot) if(!corners.Any(c=>(c-q).sqrMagnitude<1e-6f)) corners.Add(q);
            if(corners.Count==4) { var order=corners.Skip(1).Select(c=>c-corners[0]).OrderBy(c=>c.sqrMagnitude).ToArray(); b.thin=order[0].magnitude; b.wide=order[1].magnitude; b.along=order[1].normalized; }
            all.Add(b);
        }
        return all;
    }
}
