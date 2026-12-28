using System.Collections;
using System.Linq;
using Conclusion.AI;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public class BuildPlayTests
{
    HamletServer host;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        host.player.GetComponent<PlayerView>().enabled=false;
    }
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=at+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    Buildable Rule(string id)=>host.farm.build.list.First(b=>b.id==id);
    // Walks over the yard until the host accepts a place, the hero stands in front.
    Vector3 Spot(Buildable b)
    {
        for(int x=-16;x<=16;x+=2) for(int z=-8;z<=2;z+=2)
        {
            var at=new Vector3(x,0,z);
            var stand=at+Vector3.back*Mathf.Min(6,b.size.z/2+2);
            if(!NavMesh.SamplePosition(stand,out var g,.3f,NavMesh.AllAreas)) continue;
            Stand(g.position);
            if(host.CheckPlace(b,at,0)==null) return at;
        }
        Assert.Fail("No place for "+b.id+": "+host.CheckPlace(b,Vector3.zero,0));
        return default;
    }
    Building Last=>host.Buildings[host.Buildings.Count-1];
    void Finish() { var b=Last; if(b.Waits) host.Stack(b,host.Store,1,int.MaxValue); for(int i=0;i<200 && !b.Ready;i++) host.Advance(600); Assert.True(b.Ready); }

    [UnityTest] public IEnumerator AStoreCostsWoodAddsRoomAndGivesHalfBack()
    {
        var rule=Rule("Storage");
        host.Bag.Add(Item.Wood,20);
        int wood=host.Store[Item.Wood], room=host.Store.Capacity, own=host.Bag[Item.Wood];
        var at=Spot(rule);
        Assert.IsNotNull(host.Build("other",rule.id,at,0));
        Assert.IsNotNull(host.Build(Owner,rule.id,at+Vector3.forward*30,0));
        Assert.IsNull(host.Build(Owner,rule.id,at,0));
        Assert.AreEqual(wood,host.Store[Item.Wood],"The store pays for nothing by itself");
        Assert.AreEqual(0,host.Bag[Item.Wood]); Assert.AreEqual(30-own,Last.Lacks(Item.Wood)); Assert.True(Last.Planned);
        Assert.AreEqual(room,host.Store.Capacity,"Only a finished store helps");
        Assert.IsNotNull(host.Build(Owner,rule.id,at,0));
        Finish();
        Assert.AreEqual(room+200,host.Store.Capacity);
        // The new store opens the same pantry.
        Stand(Last.Site.access.position);
        yield return null;
        Assert.True(host.IsPantry(host.Nearby()));
        int food=host.Bag[Item.Food];
        Assert.True(host.Transfer(Owner,Item.Food,false,1));
        Assert.AreEqual(food+1,host.Bag[Item.Food]);
        wood=host.Store[Item.Wood];
        Assert.IsNull(host.Demolish(Owner,Last));
        Assert.AreEqual(wood+15,host.Store[Item.Wood]);
        Assert.AreEqual(room,host.Store.Capacity);
        Assert.False(host.Buildings.Any(b=>b.Rule.id==rule.id));
    }

    [UnityTest] public IEnumerator PartsComeOneAfterAnotherAndTheModelReplacesThem()
    {
        host.Bag.Add(Item.Wood,60);
        var rule=Rule("Storage");
        Assert.IsNull(host.Build(Owner,rule.id,Spot(rule),0));
        var b=Last;
        var work=b.Work;
        Assert.NotNull(work,"The model must be readable");
        Assert.Greater(work.Count,8);
        double whole=b.DoneAt-b.Started;
        host.Advance(whole*.4);
        yield return null;
        int early=work.Shown;
        Assert.Greater(early,0);
        host.Advance(whole*.4);
        yield return null;
        Assert.Greater(work.Shown,early);
        Assert.Less(work.Shown,work.Count);
        Assert.AreEqual(1,b.transform.GetChild(0).lossyScale.y/rule.scale,.01f,"Nothing is stretched");
        Finish();
        yield return new WaitForSeconds(1);
        Assert.True(b.Work==null);
        Assert.True(b.transform.GetChild(0).gameObject.activeInHierarchy);
    }

    [UnityTest] public IEnumerator BadPlacesAreRefused()
    {
        host.Store.Add(Item.Wood,200);
        var fence=Rule("Fence");
        Stand(host.trader.access.position);
        yield return null;
        Assert.IsNotNull(host.CheckPlace(fence,host.player.transform.position,0),"On the hero");
        Assert.IsNotNull(host.CheckPlace(fence,host.trader.access.position+Vector3.right*.5f,0),"In front of the stall");
        var field=host.Fields[0];
        Stand(field.access.position);
        Assert.IsNotNull(host.CheckPlace(fence,field.transform.position,0),"On the field");
        Assert.IsNotNull(host.CheckPlace(fence,new Vector3(float.NaN,0,0),0));
        host.Store.Take(Item.Wood,host.Store[Item.Wood]);
        Spot0(out var at);
        Assert.IsNull(host.CheckPlace(fence,at,0),"A place is marked with empty hands too");
        void Spot0(out Vector3 p) { host.Store.Add(Item.Wood,3); p=Spot(fence); host.Store.Take(Item.Wood,3); }
    }

    [UnityTest] public IEnumerator TwoBenchesWorkAtTheSameTime()
    {
        host.Store.Add(Item.Board,40);
        host.Store.Add(Item.Stone,20);
        host.Store.Add(Item.Wood,10);
        var rule=Rule("Bench");
        Assert.IsNull(host.Build(Owner,rule.id,Spot(rule),0));
        Finish();
        host.Bag.Add(Item.Wood,10);
        var fresh=Last.Site;
        int board=System.Array.FindIndex(host.farm.recipes,r=>r.product==Item.Board);
        Stand(fresh.access.position);
        yield return null;
        Assert.True(host.Craft(Owner,board));
        Assert.False(host.Craft(Owner,board));
        var old=host.sites.First(s=>s.kind==SiteKind.Bench && s!=fresh);
        Stand(old.access.position);
        yield return null;
        Assert.True(host.Craft(Owner,board));
        Assert.True(old.Shop.Busy && fresh.Shop.Busy);
        var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(host.Capture()));
        Assert.IsNull(d.Problem());
        Assert.AreEqual(2,d.crafts.Length);
        Assert.AreEqual(1,d.buildings.Count(b=>b.kind=="Bench"));
        Assert.IsNotNull(host.Demolish(Owner,Last),"Busy or too far");
        int have=host.Bag[Item.Board];
        host.Advance(7200);
        Assert.AreEqual(have+2,host.Bag[Item.Board],"Both, though he stands at one of them"); Assert.AreEqual(0,fresh.Shop.Waiting);
    }

    [UnityTest] public IEnumerator PeopleStepOverAFenceAndAnimalsDoNot()
    {
        host.Bag.Add(Item.Wood,120);
        var rule=Rule("Fence");
        // A closed square of eight sections, two on each side.
        var c=Yard();
        float w=rule.size.x;
        Stand(c);
        for(int side=0;side<4;side++) for(int i=-1;i<=1;i+=2)
        {
            var turn=Quaternion.Euler(0,side*90,0);
            Assert.IsNull(host.Build(Owner,"Fence",c+turn*new Vector3(i*w/2,0,w),side*90),$"{side} {i}");
        }
        yield return new WaitForSeconds(.6f);
        var path=new NavMeshPath();
        Assert.True(NavMesh.SamplePosition(c,out var inside,.6f,NavMesh.AllAreas));
        NavMeshHit outside=default;
        Assert.True(Enumerable.Range(0,12).Any(i=>NavMesh.SamplePosition(c+Quaternion.Euler(0,i*30,0)*Vector3.back*4.5f,out outside,.3f,NavMesh.AllAreas)));
        NavMesh.CalculatePath(outside.position,inside.position,~(1<<Building.Hop),path);
        Assert.AreNotEqual(NavMeshPathStatus.PathComplete,path.status,"Closed for animals");
        NavMesh.CalculatePath(outside.position,inside.position,NavMesh.AllAreas,path);
        Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status,"Open for people");
        var r=host.family[0];
        r.Agent.Warp(outside.position);
        Stand(c);
        Assert.True(host.Command(Owner,r,"Follow"));
        for(float end=Time.time+12;Vector3.Distance(r.transform.position,c)>2.4f;) { Assert.Less(Time.time,end,"Did not come in"); yield return null; }
        // A wolf outside has to break through.
        host.yard=Rect.MinMaxRect(99,99,100,100);
        var wolf=host.wild.First(p=>p.wolf);
        foreach(var p in host.wild) if(p!=wolf) p.Wound(1000,false);
        host.hunt=Object.Instantiate(host.hunt);
        host.hunt.helpRange=0;
        wolf.Agent.Warp(outside.position);
        wolf.Settle(outside.position);
        int sections=host.Buildings.Count;
        for(int i=0;i<3 && wolf.Mood is not (Conclusion.World.Mood.Chase or Conclusion.World.Mood.Attack);i++) { wolf.Provoke(true); yield return null; }
        yield return new WaitForSeconds(3);
        Assert.AreEqual(sections,host.Buildings.Count,"The fence holds for a while");
        Assert.AreEqual(0,host.Harmed);
        for(float end=Time.time+12;host.Buildings.Count==sections;) { Assert.Less(Time.time,end,"Did not break in "+wolf.Mood+" "+wolf.transform.position); if(wolf.Mood==Conclusion.World.Mood.Calm) wolf.Provoke(true); yield return null; }
    }
    Vector3 Yard()
    {
        foreach(var x in Enumerable.Range(-20,41)) foreach(var z in Enumerable.Range(-22,44))
        {
            var p=new Vector3(x,0,z);
            if(Physics.CheckBox(p+Vector3.up*1.2f,new Vector3(2.5f,1,2.5f),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
            if(host.sites.Any(s=>Mathf.Abs(s.access.position.x-x)<2.9f && Mathf.Abs(s.access.position.z-z)<2.9f)) continue;
            if(host.family.Any(r=>Vector3.Distance(r.transform.position,p)<4)) continue;
            bool flat=true;
            for(int i=-2;i<=2 && flat;i+=2) for(int k=-2;k<=2;k+=2) flat&=NavMesh.SamplePosition(p+new Vector3(i,0,k),out var h,.4f,NavMesh.AllAreas) && Mathf.Abs(h.position.y)<.3f;
            if(flat) return p;
        }
        Assert.Fail("No open ground");
        return default;
    }
}
