using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Conclusion.World {
 public sealed class Street48:MonoBehaviour {
  [System.Serializable] public class Road {
   public int a,b;
   public float length;
   public Vector3[] via;
  }
  [System.Serializable] public class Town {
   public Vector3[] nodes;
   public Road[] roads;
   [System.NonSerialized] public List<Road>[] links;
   public void Index(){
    if(links!=null)return;
    links=new List<Road>[nodes.Length];
    for(int i=0;i<links.Length;i++)links[i]=new List<Road>();
    foreach(var r in roads){links[r.a].Add(r);links[r.b].Add(r);}
   }
  }
  public Town[] towns;
  readonly List<Road> chain=new();
  float[] cost=new float[0];bool[] done=new bool[0];Road[] prev=new Road[0];
  // Short indoor moves stay local. The graph supplies intermediate corners only.
  public bool Plan(Vector3 from,Vector3 to,List<Vector3> output){
   output.Clear();
   if((from-to).sqrMagnitude<25)return false;
   Town town=null;int start=-1,end=-1;
   float best=2*45*45;
   foreach(var t in towns){
    float ca=45*45,cb=45*45;int a=-1,b=-1;
    for(int i=0;i<t.nodes.Length;i++){
     float da=(t.nodes[i]-from).sqrMagnitude,db=(t.nodes[i]-to).sqrMagnitude;
     if(da<ca){a=i;ca=da;}if(db<cb){b=i;cb=db;}
    }
    if(a>=0&&b>=0&&a!=b&&ca+cb<best){town=t;start=a;end=b;best=ca+cb;}
   }
   if(town==null)return false;
   town.Index();int n=town.nodes.Length;
   if(cost.Length<n){cost=new float[n];done=new bool[n];prev=new Road[n];}
   for(int i=0;i<n;i++){cost[i]=float.PositiveInfinity;done[i]=false;prev[i]=null;}
   cost[start]=0;
   while(true){
    int u=-1;float min=float.PositiveInfinity;
    for(int i=0;i<n;i++)if(!done[i]&&cost[i]<min){u=i;min=cost[i];}
    if(u<0)return false;if(u==end)break;done[u]=true;
    foreach(var r in town.links[u]){
     int v=r.a==u?r.b:r.a;
     if(cost[v]<=min+r.length)continue;
     cost[v]=min+r.length;prev[v]=r;
    }
   }
   chain.Clear();
   for(int u=end;u!=start;){
    var r=prev[u];chain.Add(r);u=u==r.a?r.b:r.a;
   }
   int at=start;
   void Push(Vector3 v){
    if(!NavMesh.SamplePosition(v,out var hit,2,1))return;
    if((hit.position-(output.Count>0?output[output.Count-1]:from)).sqrMagnitude>1)output.Add(hit.position);
   }
   Push(town.nodes[start]);
   for(int i=chain.Count-1;i>=0;i--){
    var r=chain[i];bool forward=at==r.a;
    for(int k=0;k<r.via.Length;k++)Push(r.via[forward?k:r.via.Length-1-k]);
    at=forward?r.b:r.a;Push(town.nodes[at]);
   }
   return output.Count>0;
  }
 }
}
