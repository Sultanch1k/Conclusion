#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Block 51: everyday fish is cheap, a rare one is a prize, and a legend lives in one place of the world.
public class Fish51Tests : Wire48Base
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    object Call(string name,params object[] a)=>typeof(HamletServer).GetMethods(F).First(m=>m.Name==name && m.GetParameters().Length==a.Length && m.GetParameters().Zip(a,(x,y)=>x.ParameterType.IsInstanceOfType(y)).All(x=>x)).Invoke(host,a);
    T Priv<T>(string field)=>(T)typeof(HamletServer).GetField(field,F).GetValue(host);
    Angling Line(Vector3 at,bool bait) { var a=new Angling{at=at}; typeof(Angling).GetField("baited",F).SetValue(a,bait); return a; }

    object HouseArg(FolkHouse h)=>typeof(HamletServer).GetMethods(F).First(m=>m.Name=="RegardOf" && m.GetParameters().Length==2 && m.GetParameters()[0].ParameterType.Name=="Ties").GetParameters()[1].ParameterType==typeof(string)?h.Rule.id:h;

    [UnityTest] public IEnumerator ARareFishIsAPrizeAndALegendIsOne()
    {
        yield return Until(()=>host.Bag[Item.Horse]==1,5);
        var f=host.Hero; var r=host.farm.angling; var far=new Vector3(5000,0,5000);
        for(int i=0;i<400;i++) { var a=Line(far,true); Call("Choose",a); Assert.AreEqual(0,r.All[a.kind].prize,"Nothing rare comes to a place that was not fed"); }
        var feed=Priv<System.Collections.Generic.Dictionary<(int,int),float>>("chummed"); feed[(Mathf.FloorToInt(far.x/14),Mathf.FloorToInt(far.z/14))]=Time.time+999;
        int rare=0; for(int i=0;i<3000;i++) { var a=Line(far,true); Call("Choose",a); var k=r.All[a.kind]; Assert.False(k.legend); if(k.prize>0) { rare++; Assert.GreaterOrEqual(a.kg,k.least); } }
        Debug.Log($"FISH51 rare {rare} of 3000"); Assert.That(rare,Is.InRange(50,300));

        // The court pays for the fish and not for the piece.
        host.Bag.Take(Item.BigFish,host.Bag[Item.BigFish]); var big=Line(far,true); big.kind=System.Array.FindIndex(r.All,k=>k.id=="Sturgeon"); big.kg=40; Call("Beach",f,big);
        Assert.AreEqual(1,host.Bag[Item.BigFish]); host.Bag.Add(Item.BigFish,1); Assert.AreEqual(1,host.Capture().trophies.Length); Assert.IsNull(host.Capture().Problem());
        var house=host.Houses.First(h=>h.Rule.wants.Any(w=>w.item==Item.BigFish)); int at=System.Array.FindIndex(house.Rule.wants,w=>w.item==Item.BigFish);
        var bring=typeof(HamletServer).GetMethods(F).First(m=>m.Name=="Bring" && m.GetParameters().Length==7); var ties=Call("TiesOf",f.Key); var regard=typeof(HamletServer).GetMethods(F).First(m=>m.Name=="RegardOf" && m.GetParameters().Length==2 && m.GetParameters()[0].ParameterType.IsInstanceOfType(ties)).Invoke(host,new[]{ties,HouseArg(house)});
        int Give() { int had=host.Bag[Item.Coin]; var a=new object[]{f,ties,regard,house,at,1,false}; bring.Invoke(host,a); Assert.True((bool)a[6]); return host.Bag[Item.Coin]-had; }
        int prize=Give(), plain=Give(); Debug.Log($"FISH51 sturgeon {prize} plain {plain}");
        Assert.Greater(prize,200); Assert.Less(plain,150); Assert.AreEqual(0,host.Capture().trophies.Length);

        yield return Until(()=>Call("LegendSpot")!=null,12);
        var spot=(Vector3?)Call("LegendSpot"); Debug.Log($"FISH51 legend at {spot}"); Assert.NotNull(spot,"The legend has a place to live"); var den=spot.Value;
        feed[(Mathf.FloorToInt(den.x/14),Mathf.FloorToInt(den.z/14))]=Time.time+999; Angling one=null;
        for(int i=0;i<600 && one==null;i++) { var a=Line(den,true); Call("Choose",a); if(r.All[a.kind].legend) one=a; }
        Assert.NotNull(one); Call("Beach",f,one); Assert.Null((Vector3?)Call("LegendSpot"),"There is no second one"); Assert.Greater(Give(),800);
    }
}
#endif
