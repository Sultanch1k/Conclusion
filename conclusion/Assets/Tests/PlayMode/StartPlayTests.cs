using System;
using System.Collections;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

// The first day: nobody is stuck without a workbench, and everybody finds his way.
public class StartPlayTests : WirePlay
{
    const string Owner=HamletServer.Owner;
    const byte Settle=12;
    int Hands(Item i)=>Array.FindIndex(host.farm.recipes,r=>r.product==i && r.station==SiteKind.Hands);
    void Stand(Vector3 at)
    {
        host.player.enabled=false;
        host.player.transform.position=host.land.Rest(at)+Vector3.up*.05f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }
    void Finish(Fighter f) { for(int i=0;i<4000 && f.Making!=null;i++) host.Advance(60); Assert.IsNull(f.Making); }

    [UnityTest] public IEnumerator TheFirstBenchAsksForNothingThatOnlyABenchGives()
    {
        yield return null;
        int board=Hands(Item.Board);
        var bench=host.farm.build.list.First(b=>b.id=="Bench");
        // Far from any chest the wood is taken from the backpack and the boards go back there.
        Stand(new Vector3(-40,0,-10));
        int empty=host.Bag[Item.Wood];
        if(empty>0) host.Bag.Take(Item.Wood,empty);
        Assert.IsNotNull(host.MakeByHand(Owner,board,1),"Without wood");
        host.Bag.Add(Item.Wood,7);
        Assert.IsNull(host.MakeByHand(Owner,board,5));
        Assert.IsNotNull(host.MakeByHand(Owner,board,1),"Two works at once");
        Assert.AreEqual(4,host.Bag[Item.Wood]);
        Finish(host.Hero);
        Assert.AreEqual(2,host.Bag[Item.Board]);
        Assert.AreEqual(1,host.Bag[Item.Wood]);
        // At home it is no different: what lies in the chest has to be taken first.
        Stand(new Vector3(0,0,-4));
        host.Bag.Take(Item.Board,host.Bag[Item.Board]); host.Bag.Take(Item.Wood,host.Bag[Item.Wood]);
        int need=bench.Cost.First(p=>p.item==Item.Board).n, wood=bench.Cost.Where(p=>p.item==Item.Wood).Sum(p=>p.n);
        host.Store.Add(Item.Wood,need*3);
        Assert.IsNotNull(host.MakeByHand(Owner,board,need),"The chest is only for keeping");
        host.Bag.Add(Item.Wood,need*3);
        Assert.IsNull(host.MakeByHand(Owner,board,need));
        Finish(host.Hero);
        Assert.AreEqual(need,host.Bag[Item.Board]);
        host.Bag.Add(Item.Wood,wood);
        Assert.True(host.Bag.Has(bench.Cost));
        // Nothing for the workbench may come from the workbench alone.
        foreach(var p in bench.Cost) Assert.True(host.sites.Any(s=>s.Product==p.item) || Hands(p.item)>=0,p.item.ToString());
        // A workshop recipe is not for bare hands.
        Assert.IsNotNull(host.MakeByHand(Owner,Array.FindIndex(host.farm.recipes,r=>r.product==Item.Armour),1));
    }

    [UnityTest] public IEnumerator AGuestWorksWithHisHandsToo()
    {
        var a=Guest("anna");
        yield return Until(()=>host.Company.Count==1 && a.IsConnectedClient,10);
        var anna=host.Visitors.Find(v=>v.Id=="anna");
        Put(anna,new Vector3(-40,0,-10));
        yield return null;
        byte ask=(byte)Enum.Parse(typeof(Link).GetNestedType("Ask",System.Reflection.BindingFlags.NonPublic),"Handmade");
        void Wish(int index,int n)=>Tell(a,w=>{ w.Write(ask); w.Write((byte)index); w.Write((byte)n); },"ask");
        int had=anna.Bag[Item.Board];
        Wish(Hands(Item.Board),2);
        yield return new WaitForSecondsRealtime(.4f);
        Assert.IsNull(anna.Fighter.Making,"No wood, no work");
        anna.Bag.Add(Item.Wood,6);
        Wish(1,2);
        yield return new WaitForSecondsRealtime(.4f);
        Assert.IsNull(anna.Fighter.Making,"That one needs a bench");
        Wish(Hands(Item.Board),2);
        yield return Until(()=>anna.Fighter.Making!=null,3);
        Assert.NotNull(anna.Fighter.Making);
        Finish(anna.Fighter);
        Assert.AreEqual(had+2,anna.Bag[Item.Board]);
        Assert.AreEqual(0,anna.Bag[Item.Wood]);
    }

    [UnityTest] public IEnumerator AFlagCanBeTakenOffAndTheGameCanBeLeft()
    {
        host.player.GetComponent<PlayerView>().enabled=true;
        var hud=Object.FindAnyObjectByType<GameHud>();
        for(int i=0;i<5;i++) yield return null;
        Stand(new Vector3(0,0,-6));
        hud.GoTo(new Vector3(40,0,-60),"Ваша позначка");
        yield return null; yield return null;
        Assert.AreEqual(GameHud.Guide.Chosen,hud.Leading); Assert.True(hud.Flagged);
        hud.GoNowhere();
        yield return null; yield return null;
        Assert.AreNotEqual(GameHud.Guide.Chosen,hud.Leading);
        // The flag of an errand goes away too, and the errand itself stays.
        var list=(System.Collections.Generic.List<Quest>)host.Quests;
        var q=new Quest{id="flag test",kind=QuestKind.Letter,target=host.folk[0].called,need=1,tier=1,taken=true,reward=10,until=host.Seconds+90000};
        list.RemoveAll(x=>x.taken);
        list.Add(q);
        yield return null; yield return null;
        Assert.AreEqual(GameHud.Guide.Errand,hud.Leading);
        hud.GoNowhere();
        yield return null; yield return null;
        Assert.False(hud.Flagged); Assert.True(list.Contains(q) && q.taken);
        // With the mouse: a click sets the flag, a click on it or the right button anywhere takes it off.
        hud.Toggle(GameHud.Panel.Map);
        yield return new WaitForSecondsRealtime(.6f);
        var paper=UnityEngine.UIElements.UQueryExtensions.Q(hud.Document.rootVisualElement,null,"paper");
        void Mouse(Vector2 on,int button)
        {
            var e=new Event{type=EventType.MouseDown,button=button,clickCount=1,mousePosition=UnityEngine.UIElements.VisualElementExtensions.LocalToWorld(paper,on)};
            using var down=UnityEngine.UIElements.PointerDownEvent.GetPooled(e);
            paper.panel.visualTree.SendEvent(down);
        }
        var place=new Vector2(paper.layout.width*.42f,paper.layout.height*.8f);
        for(int button=0;button<2;button++)
        {
            Mouse(place,0);
            yield return null; yield return null;
            Assert.AreEqual(GameHud.Guide.Chosen,hud.Leading,"A click sets the flag");
            var flag=UnityEngine.UIElements.UQueryExtensions.Q(paper,null,"flag");
            Mouse(button==0?new Vector2(flag.style.left.value.value,flag.style.top.value.value):new Vector2(30,30),button);
            yield return null; yield return null;
            Assert.False(hud.Flagged,"Button "+button);
        }
        hud.Toggle(GameHud.Panel.Map);
        yield return null;
        // One click asks, the second one leaves.
        int left=0;
        var quits=GameHud.Quits;
        GameHud.Quits=()=>left++;
        try
        {
            hud.Toggle(GameHud.Panel.Settings);
            yield return null; yield return null;
            UnityEngine.UIElements.Button Way()=>UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(hud.Document.rootVisualElement).ToList().Single(b=>b.text.StartsWith("Вийти з гри") || b.text.StartsWith("Точно вийти"));
            void Click() { var b=Way(); using var e=UnityEngine.UIElements.NavigationSubmitEvent.GetPooled(); e.target=b; b.SendEvent(e); }
            Click();
            yield return new WaitForSecondsRealtime(.5f);
            Assert.AreEqual(0,left); StringAssert.StartsWith("Точно вийти",Way().text);
            Click();
            yield return null;
            Assert.AreEqual(1,left);
        }
        finally { GameHud.Quits=quits; }
    }

    [UnityTest] public IEnumerator TheNavigatorKnowsTheWayToEveryPlace()
    {
        host.player.GetComponent<PlayerView>().enabled=true;
        var hud=Object.FindAnyObjectByType<GameHud>();
        for(int i=0;i<5;i++) yield return null;
        Stand(new Vector3(0,0,-6));
        foreach(var p in host.land.places.Where(p=>p.chart))
        {
            var at=new Vector3(p.at.x,0,p.at.y);
            if(Vector3.Distance(at,host.player.transform.position)<12) continue;
            hud.GoTo(at,p.name);
            yield return null;
            yield return null;
            Assert.AreEqual(GameHud.Guide.Chosen,hud.Leading);
            yield return Until(()=>hud.WayKnown,10);
            Assert.True(hud.WayKnown,p.name);
            float straight=new Vector2(at.x,at.z+6).magnitude;
            Assert.That(hud.Distance,Is.InRange(straight-2,straight*2.6f+20),p.name);
            for(int i=2;i<hud.Route.Count;i++) Assert.False(NavMesh.Raycast(hud.Route[i-1],hud.Route[i],out _,NavMesh.AllAreas),p.name+" through a wall at "+hud.Route[i]);
        }
        // Step by step across the river: the way never turns a walker back.
        Stand(new Vector3(-50,0,30));
        var town=host.land.places.First(p=>p.name=="Мостище");
        hud.GoTo(new Vector3(town.at.x,0,town.at.y),town.name);
        // The way is looked at four times a second.
        yield return new WaitForSecondsRealtime(.35f);
        yield return Until(()=>hud.WayKnown,10);
        float left=float.MaxValue;
        for(int i=0;i<300 && hud.Leading==GameHud.Guide.Chosen;i++)
        {
            var man=host.player.transform.position;
            var d=hud.Route[1]-man;
            d.y=0;
            if(d.magnitude<.4f && hud.Route.Count>2) { d=hud.Route[2]-man; d.y=0; }
            Stand(man+Vector3.ClampMagnitude(d,2));
            yield return new WaitForSecondsRealtime(.27f);
            if(hud.Leading!=GameHud.Guide.Chosen) break;
            if(i>0) Assert.Less(hud.Distance,left+2.5f,"Back at "+host.player.transform.position);
            left=Mathf.Min(left,hud.Distance);
        }
        Assert.AreNotEqual(GameHud.Guide.Chosen,hud.Leading,"Did not arrive, left "+left);
        hud.GoTo(new Vector3(host.land.lots[0].at.x,0,host.land.lots[0].at.y),"Далека ділянка");
        // The way is looked at four times a second.
        yield return new WaitForSecondsRealtime(.35f);
        yield return Until(()=>hud.WayKnown,10);
        // Whoever comes to the spot has arrived.
        Assert.True(hud.WayKnown,"And back again");
        Vector3 goal=hud.BoundFor, end=hud.Route[^1];
        Assert.Less(new Vector2(goal.x-end.x,goal.z-end.z).magnitude,20);
        Stand(end);
        yield return new WaitForSecondsRealtime(.6f);
        Assert.AreNotEqual(GameHud.Guide.Chosen,hud.Leading);
        hud.GoNowhere();
        yield return null;
        Assert.AreNotEqual(GameHud.Guide.Chosen,hud.Leading);
    }
}
