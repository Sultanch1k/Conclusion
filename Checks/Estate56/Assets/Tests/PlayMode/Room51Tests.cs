#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 51: every homestead has room for the house and the shop its owner is asked to build.
public class Room51Tests : Wire48Base
{
    object Call(string name,int lot)=>typeof(HamletServer).GetMethods(F).First(m=>m.Name==name && m.GetParameters().Length>0 && m.GetParameters()[0].ParameterType==typeof(int)).Invoke(host,new object[]{lot});
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    [UnityTest] public IEnumerator EveryHomesteadHasRoomForAHouse()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5); yield return new WaitForSeconds(1);
        var t=typeof(HamletServer); var check=t.GetMethods(F).First(m=>m.Name=="CheckPlace" && m.GetParameters().Length==5);
        object me=t.GetProperty("Here",F).GetValue(host); var lot=me.GetType().GetField("lot",F);
        t.GetField("fitting",F).SetValue(host,true); int poor=0,all=0,tight=0;
        foreach(int i in Enumerable.Range(0,host.land.lots.Length))
        {
            Homesteads.Current.Clear(i); yield return null; yield return null;
            lot.SetValue(me,i); var l=host.land.lots[i]; all++; string line=$"ROOM51 {i} {l.name} {l.half} {l.side} turn {l.turn:0}";
            var fits=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<(Vector3 at,float turn)>>();
            foreach(var id in new[]{"House","Field"})
            {
                var b=host.farm.build.list.First(x=>x.id==id); int good=0; fits[id]=new(); var why=new System.Collections.Generic.Dictionary<string,int>();
                float r=l.half.magnitude;
                for(float x=-r;x<=r;x+=2) for(float z=-r;z<=r;z+=2) for(int q=0;q<4;q++)
                {
                    var at=host.land.Rest(new Vector3(l.at.x+x,0,l.at.y+z)); var no=(string)check.Invoke(host,new object[]{me,b,at,l.turn+q*90f,null});
                    if(no==null) { good++; fits[id].Add((at,l.turn+q*90)); } else if(no!="Це вже не ваша земля") { why.TryGetValue(no,out int n); why[no]=n+1; }
                }
                line+=$" | {id} {good} ({string.Join(", ",why.OrderByDescending(k=>k.Value).Take(3).Select(k=>k.Key+" "+k.Value))})";
                if(id=="House" && good==0) poor++;
            }
            // Both at once: rectangles along the fence that do not touch each other.
            var hs=host.farm.build.list.First(x=>x.id=="House").size; var fs=host.farm.build.list.First(x=>x.id=="Field").size; bool both=false;
            foreach(var h in fits["House"])
            {
                foreach(var g in fits["Field"])
                {
                    var d=Quaternion.Euler(0,-l.turn,0)*(g.at-h.at); bool hq=Mathf.RoundToInt((h.turn-l.turn)/90)%2!=0, fq=Mathf.RoundToInt((g.turn-l.turn)/90)%2!=0;
                    if(Mathf.Abs(d.x)>((hq?hs.z:hs.x)+(fq?fs.z:fs.x))/2+.1f || Mathf.Abs(d.z)>((hq?hs.x:hs.z)+(fq?fs.x:fs.z))/2+.1f) { both=true; break; }
                }
                if(both) break;
            }
            line+=$" | house {hs} field {fs} both {both}"; if(!both) tight++;
            Debug.Log(line); yield return null;
        }
        Debug.Log($"ROOM51 all {all} without room {poor} without both {tight}"); t.GetField("fitting",F).SetValue(host,false); Assert.AreEqual(0,poor); Assert.AreEqual(0,tight,"A house and a field together");
    }
    [UnityTest] public IEnumerator ASettledYardHasRoomForTheHouseAndTheField()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var lots=host.land.lots; var homes=new System.Collections.Generic.List<int>();
        foreach(Side side in System.Enum.GetValues(typeof(Side))) foreach(float half in new[]{9f,13f})
        {
            int n=System.Array.FindIndex(lots,l=>l.side==side && Mathf.Approximately(l.half.x,half)); if(n<0) continue;
            typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Found" && m.GetParameters().Length==3).Invoke(host,new object[]{n,"room-"+n,"Сусід"}); Call("PlaceChest",n); Call("MoveIn",n); homes.Add(n);
        }
        yield return new WaitForSeconds(3);
        var t=typeof(HamletServer); var check=t.GetMethods(F).First(m=>m.Name=="CheckPlace" && m.GetParameters().Length==5);
        object me=t.GetProperty("Here",F).GetValue(host); var lot=me.GetType().GetField("lot",F); t.GetField("fitting",F).SetValue(host,true);
        var hr=host.farm.build.list.First(x=>x.id=="House"); var fr=host.farm.build.list.First(x=>x.id=="Field"); int bad=0;
        Assert.IsNotEmpty(homes); foreach(int i in homes)
        {
            var l=host.land.lots[i]; lot.SetValue(me,i); var spots=new System.Collections.Generic.List<(Vector3 at,float turn)>[2]; var why=new System.Collections.Generic.Dictionary<string,int>();
            for(int k=0;k<2;k++)
            {
                spots[k]=new(); float r=l.half.magnitude;
                for(float x=-r;x<=r;x+=.75f) for(float z=-r;z<=r;z+=.75f) for(int q=0;q<4;q++)
                {
                    var at=host.land.Rest(new Vector3(l.at.x+x,0,l.at.y+z)); var no=(string)check.Invoke(host,new object[]{me,k==0?hr:fr,at,l.turn+q*90f,null});
                    if(no==null) spots[k].Add((at,q)); else if(k==0 && no!="Це вже не ваша земля") { why.TryGetValue(no,out int n); why[no]=n+1; }
                }
            }
            int pairs=0,good=0;
            foreach(var g in spots[1]) { bool room=false; foreach(var h in spots[0])
            {
                var d=Quaternion.Euler(0,-l.turn,0)*(g.at-h.at); bool hq=h.turn%2!=0, fq=g.turn%2!=0;
                if(Mathf.Abs(d.x)>((hq?hr.size.z:hr.size.x)+(fq?fr.size.z:fr.size.x))/2+.1f || Mathf.Abs(d.z)>((hq?hr.size.x:hr.size.z)+(fq?fr.size.x:fr.size.z))/2+.1f) { room=true; break; }
            } pairs++; if(room) good++; }
            string things=string.Join("; ",host.sites.Where(s=>s.Lot==i).Select(s=>{ var p=Quaternion.Euler(0,-l.turn,0)*(s.transform.position-new Vector3(l.at.x,0,l.at.y)); return $"{s.kind} {p.x:0.0},{p.z:0.0}"; }));
            Debug.Log($"ROOM51S {i} {l.name} {l.half} house {spots[0].Count} field {spots[1].Count}, of them {good} leave room for a house | {string.Join(", ",why.OrderByDescending(k=>k.Value).Take(4).Select(k=>k.Key+" "+k.Value))} | {things}");
            if(good==0) bad++; yield return null;
        }
        t.GetField("fitting",F).SetValue(host,false); Assert.AreEqual(0,bad);
    }
}
#endif
