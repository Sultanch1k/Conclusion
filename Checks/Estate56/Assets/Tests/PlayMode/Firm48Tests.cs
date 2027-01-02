#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

// Block 46: the places of business, the river and the people of the courts.
public class Firm48Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    string Do(Fighter f,FirmAct what,Firm p,int n,out bool ok)
    {
        var a=new object[]{f,(byte)what,System.Array.IndexOf(host.Firms.places,p),n,false};
        var word=(string)typeof(HamletServer).GetMethod("ServeFirm",F).Invoke(host,a); ok=(bool)a[4]; return word;
    }
    void Give(Fighter f,Item i,int n) { var bag=(Stock)typeof(Fighter).GetProperty("Bag",F).GetValue(f); typeof(Stock).GetMethod("Grow",F).Invoke(bag,new object[]{40}); typeof(Stock).GetMethod("Add",F).Invoke(bag,new object[]{i,n}); }
    int Purse(Fighter f)=>((Stock)typeof(Fighter).GetProperty("Bag",F).GetValue(f))[Item.Coin];
    void Stand(Fighter f,Firm p) { var c=f.Body; var k=host.NeighbourNamed(p.keeper).transform; c.enabled=false; c.transform.position=k.position+k.forward*1.5f+Vector3.up*.05f; c.enabled=true; }

    [UnityTest] public IEnumerator AllBusinessesHaveReachableKeepers()
    {
        yield return null; Assert.AreEqual(14,host.Firms.places.Length);Assert.AreEqual(5,host.GetComponent<Ferry48>().routes.Length);
        foreach(var n in host.folk) { Assert.NotNull(host.HomeOf(n),n.called+" would show an empty window"); }
        // Every place can be walked to from the road beside it, and its keeper is there.
        foreach(var p in host.Firms.places)
        {
            var keeper=host.NeighbourNamed(p.keeper);Assert.NotNull(keeper,p.keeper);
            var visits=keeper.day.SelectMany(s=>s.spots).Where(v=>v && v.transform.parent && v.transform.parent.name=="Neighbour walks").ToArray();
            Assert.AreEqual(2,visits.Length,p.id);
            foreach(var v in visits)Assert.Less(Vector3.Distance(host.SpotOf(p),v.transform.position),8f,p.id);
            Assert.Less(Vector3.Distance(host.SpotOf(p),keeper.transform.position),10,p.id);
            Assert.True(NavMesh.SamplePosition(host.SpotOf(p),out var hit,1.5f,NavMesh.AllAreas),p.id);
        }
    }

    [UnityTest] public IEnumerator ABathIsBoughtWorksBreaksAndIsSoldToAnotherPlayer()
    {
        var a=Guest("anna"); yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,10);
        var me=host.Hero; var anna=(Fighter)typeof(Visitor).GetProperty("Fighter",F).GetValue(host.Visitors.Find(v=>v.Id=="anna"));
        var p=host.Firms.places.First(x=>x.id=="Banya"); var d=host.StateOf(p);
        Give(me,Item.Coin,9000); Give(anna,Item.Coin,9000); Give(me,Item.Wood,40); Give(me,Item.Stone,20); Give(me,Item.Brick,20);
        Do(me,FirmAct.Buy,p,host.PriceOf(p),out bool ok); Assert.False(ok,"Nobody buys from afar");
        Stand(me,p); Stand(anna,p);
        int had=Purse(me), price=host.PriceOf(p);
        Do(me,FirmAct.Buy,p,1,out ok); Assert.False(ok,"Only the price that was shown");
        Do(me,FirmAct.Buy,p,price,out ok); Assert.True(ok); Assert.AreEqual(had-price,Purse(me)); Assert.True(host.Mine(d));
        Do(me,FirmAct.Supply,p,0,out ok); Assert.True(ok);
        d.broken=false; int stock=d.stock; typeof(HamletServer).GetMethod("Workday",F).Invoke(host,new object[]{p,d});
        Assert.Greater(d.till,0); Assert.AreEqual(stock-p.daily,d.stock); Assert.Greater(d.taxed,0);
        int till=d.till; had=Purse(me); Do(me,FirmAct.Collect,p,0,out ok); Assert.True(ok); Assert.AreEqual(had+till,Purse(me)); Assert.AreEqual(0,d.till);
        // A broken stove feeds nobody.
        d.broken=true; typeof(HamletServer).GetMethod("Workday",F).Invoke(host,new object[]{p,d}); Assert.AreEqual(0,d.till);
        Do(me,FirmAct.Repair,p,0,out ok); Assert.True(ok); Assert.False(d.broken);
        // A guest pays, and the owner has it in the till.
        Do(anna,FirmAct.Use,p,0,out ok); Assert.True(ok); Assert.Greater(d.till,0);
        Do(anna,FirmAct.Collect,p,0,out ok); Assert.False(ok,"Not her till");
        Do(anna,FirmAct.Buy,p,p.price,out ok); Assert.False(ok,"Not for sale");
        Do(me,FirmAct.Price,p,2,out ok); Assert.True(ok); int ask=Mathf.RoundToInt(p.price*1.5f); had=Purse(me); till=d.till;
        Do(anna,FirmAct.Buy,p,ask,out ok); Assert.True(ok); Assert.False(host.Mine(d));
        yield return Until(()=>Purse(me)==had+ask+till,4); Assert.AreEqual(had+ask+till,Purse(me));
    }

    [UnityTest] public IEnumerator ThePostCarriesFromLandToLandAndTheGiftsLast()
    {
        yield return null;
        var me=host.Hero; Give(me,Item.Coin,500);
        var from=host.Firms.places.First(x=>x.id=="YamHost"); var to=host.Firms.places.First(x=>x.id=="YamSich"); host.StateOf(from).broken=false;
        Stand(me,from); int had=Purse(me); Do(me,FirmAct.Ride,from,System.Array.IndexOf(host.Firms.places,to),out bool ok); Assert.True(ok);
        Assert.AreEqual(had-host.RideCost(from,to),Purse(me)); Assert.Less(Vector3.Distance(me.Place,host.SpotOf(to)),3);
        var inn=host.Firms.places.First(x=>x.id=="Shynok"); host.StateOf(inn).broken=false; Stand(me,inn); Do(me,FirmAct.Use,inn,0,out ok); Assert.True(ok);
        Assert.IsNotEmpty(host.BoonNote());
        // The file keeps all of it.
        var data=JsonUtility.FromJson<FirmsData>(JsonUtility.ToJson(typeof(HamletServer).GetMethod("FirmsFor",F).Invoke(host,new object[]{null})));
        typeof(HamletServer).GetMethod("RestoreFirms",F).Invoke(host,new object[]{data}); Assert.IsNotEmpty(host.BoonNote());
    }
}

#endif


