using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class FeelPlayTests
{
    HamletServer host;
    GameHud hud;
    const string Owner=HamletServer.Owner;
    [UnitySetUp] public IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MainWorld");
        yield return null; yield return null;
        host=Object.FindAnyObjectByType<HamletServer>();
        hud=Object.FindAnyObjectByType<GameHud>();
    }
    void Stand(Vector3 p)
    {
        host.player.enabled=false;
        host.player.transform.position=p+Vector3.up*.03f;
        host.player.enabled=true;
        Physics.SyncTransforms();
    }

    // The agreed tempo in real seconds.
    [UnityTest] public IEnumerator DayCropAndLabourHaveTheirOwnPace()
    {
        float clock=host.gameSecondsPerSecond*host.farm.normal;
        Assert.AreEqual(20*60,86400/clock,1);
        Assert.AreEqual(180,host.farm.growHours*3600/clock,1);
        var tree=host.sites.First(s=>s.kind==SiteKind.Timber);
        // The plain axe of the beginning works at four fifths of a good one.
        Assert.AreEqual(6.25,3600/(host.Rate(tree)*host.farm.workPace*host.farm.handPace)/clock,.1);
        Assert.AreEqual(5,host.farm.sowHours*3600/host.farm.workPace/clock,.1);
        yield return null;
    }

    [UnityTest] public IEnumerator JumpLeavesTheGroundOnceAndLands()
    {
        yield return new WaitForSeconds(.2f);
        float ground=host.player.transform.position.y, top=ground;
        Assert.False(host.JumpIntent("other"));
        Assert.True(host.JumpIntent(Owner));
        Assert.False(host.JumpIntent(Owner),"No second jump in the air");
        var pose=host.player.GetComponent<VillagerPose>();
        yield return null;
        yield return null;
        Assert.AreEqual(VillagerPose.Motion.Jump,pose.Current);
        float start=Time.time;
        while(host.Airborne)
        {
            Assert.Less(Time.time-start,1.5f);
            top=Mathf.Max(top,host.player.transform.position.y);
            yield return null;
        }
        Assert.That(top-ground,Is.InRange(.8f,1.3f));
        Assert.AreEqual(ground,host.player.transform.position.y,.1f);
        Assert.AreEqual(1,host.Jumps);
    }

    [UnityTest] public IEnumerator ConversationHoldsAttentionAndHelpsOnce()
    {
        var r=host.family[0];
        Assert.False(host.Talk("other",r));
        Stand(host.sites.First(s=>s.kind==SiteKind.Stone).access.position);
        Assert.False(host.Talk(Owner,r),"Too far away");
        host.Attend(Owner,r,true);
        Assert.False(r.Listening);
        Stand(r.transform.position+Vector3.right*1.5f);
        hud.OpenMenu(r);
        Assert.True(r.Listening && hud.MenuOpen);
        Assert.AreEqual(0,r.Agent.speed);
        float before=r.State.SocialNeed;
        Assert.True(host.Talk(Owner,r));
        Assert.Greater(r.State.SocialNeed,before);
        Assert.False(host.Talk(Owner,r),"One talk does not fill the need");
        foreach(Topic t in System.Enum.GetValues(typeof(Topic))) Assert.IsNotEmpty(host.Answer(r,t));
        hud.CloseMenu();
        Assert.False(r.Listening);
        Assert.Greater(r.Agent.speed,0);
        yield return null;
    }

    [UnityTest] public IEnumerator EveryPanelDrawsAndCloses()
    {
        var root=hud.Document.rootVisualElement;
        foreach(GameHud.Panel p in System.Enum.GetValues(typeof(GameHud.Panel)))
        {
            if(p==GameHud.Panel.None) continue;
            hud.Toggle(p);
            yield return null; yield return null;
            // There is nobody to exchange with here. TogetherPlayTests draws this window with a real exchange.
            if(p==GameHud.Panel.Deal) { Assert.False(hud.Busy,"No exchange, no window"); continue; }
            // The same with a neighbour: SettlementPlayTests talks to a real one.
            if(p==GameHud.Panel.Folk) { Assert.False(hud.Busy,"Nobody to talk to, no window"); continue; }
            // Nor is there a house to buy in: VenuePlayTests opens one.
            if(p==GameHud.Panel.Venue) { Assert.False(hud.Busy,"No house, no window"); continue; }
            Assert.AreEqual(p,hud.Shown,p.ToString());
            Assert.Greater(root.Q(className:"page").childCount,0,p.ToString());
            hud.Toggle(p);
            Assert.False(hud.Busy);
        }
        foreach(var texture in hud.kit.items.Concat(hud.kit.symbols)) Assert.NotNull(texture);
        Assert.AreEqual((int)Item.Count,hud.kit.items.Length);
    }

    [UnityTest] public IEnumerator HandsShowWhatTheBackpackHolds()
    {
        var view=host.player.GetComponent<HandView>();
        var figure=host.player.GetComponent<VillagerPose>();
        for(int i=0;i<=(int)Item.Musket;i++)
            Assert.True((Item)i==Item.Axe || view.items.Any(h=>h.item==(Item)i && h.mesh && h.materials.All(m=>m)),((Item)i).ToString());
        Assert.False(host.Equip("other",Item.Bow));
        Assert.False(host.Equip(Owner,Item.Food),"There is no bread in the backpack yet");
        Assert.True(host.Equip(Owner,Item.Axe));
        yield return null; yield return null;
        Assert.AreEqual("Tool_Axe",figure.visual.Held);
        Assert.False(view.Model.enabled);
        host.Bag.Add(Item.Food,1);
        Assert.True(host.Equip(Owner,Item.Food));
        yield return null; yield return null;
        Assert.True(view.Model.enabled);
        Assert.IsNull(figure.visual.Held);
        Assert.Less(Vector3.Distance(view.Model.transform.position,figure.animator.GetBoneTransform(HumanBodyBones.RightHand).position),.35f);
        host.Bag.Take(Item.Food,1);
        yield return null; yield return null;
        Assert.AreEqual(Item.Count,host.InHand);
        Assert.False(view.Model.enabled,"The hand empties with the last piece");
    }

    [UnityTest] public IEnumerator FootstepsNeedMovement()
    {
        var sound=host.player.GetComponent<VillagerSound>();
        host.player.GetComponent<PlayerView>().enabled=false;
        foreach(var f in typeof(SoundKit).GetFields())
        {
            var value=f.GetValue(sound.kit);
            if(value is AudioClip[] set) { Assert.IsNotEmpty(set,f.Name); CollectionAssert.AllItemsAreNotNull(set,f.Name); }
            else Assert.True(value as AudioClip,f.Name);
        }
        yield return new WaitForSeconds(.3f);
        Assert.False(sound.source.isPlaying);
        bool heard=false;
        for(float t=0;t<1.5f && !heard;t+=Time.deltaTime)
        {
            host.MoveIntent(Owner,Vector3.back,false);
            yield return null;
            heard|=sound.source.isPlaying;
        }
        Assert.True(heard);
    }
}
