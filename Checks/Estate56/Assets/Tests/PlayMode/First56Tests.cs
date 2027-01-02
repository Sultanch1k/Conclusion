#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class First56Tests : Wire48Base
{
    [OneTimeSetUp] public void Before() { HamletServer.Market56Wanted=true; }
    [OneTimeTearDown] public void After() { HamletServer.Market56Wanted=null; }
    // In every country the first errand is a letter to somebody near the ruler.
    [UnityTest,Timeout(300000)] public IEnumerator TheFirstErrandIsNear()
    {
        yield return new WaitForSeconds(1); var f=host.Hero; var t=f.Stable.tale; t.begun=true; t.off=false; t.step=System.Array.FindIndex(HamletServer.taleNew,x=>x.key=="errand");
        foreach(Side s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan})
        {
            var h=host.Houses.First(x=>x.Rule.id==HamletServer.Ruler(s)); var q=host.First56(f,h); var n=host.folk.First(x=>x && x.home==h.Rule.id);
            Assert.NotNull(q,s+" has a first errand"); float d=Vector3.Distance(q.at,n.transform.position); Debug.Log($"FIRST56 {s}: {n.called} to {q.target}, {d:0} m, {q.reward} coins"); Assert.Less(d,300,s.ToString());
        }
        // A stranger with no good name yet gets it from his own ruler by simply talking to him, and the night is no hindrance.
        var mine=host.Houses.First(x=>x.Rule.id==HamletServer.Ruler(host.MySide)); var ruler=host.folk.First(x=>x && x.home==mine.Rule.id);
        void Stand(Vector3 at) { var c=f.Body; c.enabled=false; c.transform.position=at; c.enabled=true; Physics.SyncTransforms(); }
        Stand(ruler.transform.position+ruler.transform.forward*1.4f+Vector3.up*.1f); yield return null;
        Assert.True(host.Speak(HamletServer.Owner,Parley.Greet,ruler)); Assert.True(host.Speak(HamletServer.Owner,Parley.Talk,ruler)); var o=host.OfferOf(mine); Assert.NotNull(o,"an offer"); Assert.AreEqual(60,o.reward);
        Assert.True(host.Speak(HamletServer.Owner,Parley.Accept,ruler)); var got=host.ChargeOf(mine); Assert.NotNull(got); var to=host.NeighbourNamed(got.target); Assert.AreEqual(to.transform.position,host.Whereto(got));
        Stand(to.transform.position+to.transform.forward*1.2f+Vector3.up*.1f); yield return new WaitForSeconds(2); Assert.AreEqual(1,got.have,"handed over"); int had=host.Bag[Item.Coin];
        Stand(ruler.transform.position+ruler.transform.forward*1.4f+Vector3.up*.1f); yield return null; Assert.True(host.Speak(HamletServer.Owner,Parley.Account,ruler)); Assert.GreaterOrEqual(host.Bag[Item.Coin],had+60); yield return new WaitForSeconds(2);
        Assert.AreNotEqual("errand",HamletServer.taleNew[t.step].key,"the story goes on");
    }
    // Whoever stands on a strip of the common field may sow it: every strip has its own name and can be reached.
    [UnityTest,Timeout(300000)] public IEnumerator EveryStripCanBeSown()
    {
        yield return new WaitForSeconds(1); var strips=host.sites.Where(s=>s && s.Plot!=null && HamletServer.IsShared(s.Lot)).ToArray(); int bad=0; var c=host.Hero.Body;
        foreach(var g in strips.GroupBy(s=>host.Ticket(s.transform)).Where(g=>g.Count()>1)) { bad++; Debug.Log($"STRIP56 same name {g.Key} x{g.Count()} lots {string.Join(",",g.Select(s=>s.Lot))}"); }
        foreach(var s in strips)
        {
            var at=host.land.Rest(s.access.position); c.enabled=false; var to=s.transform.position-at; to.y=0; c.transform.SetPositionAndRotation(at+Vector3.up*.05f,to.sqrMagnitude>.01f?Quaternion.LookRotation(to):Quaternion.identity); c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(.3f);
            float off=Vector3.Distance(c.transform.position,s.access.position); var seen=host.Nearby();
            if(off>1.5f || seen!=s.transform) { bad++; Debug.Log($"STRIP56 {s.name} lot {s.Lot} off {off:0.0} ground {at.y:0.0} access {s.access.position} offers {seen?.name} centre {Vector3.Distance(s.transform.position,at):0.0}"); }
        }
        Debug.Log($"STRIP56 strips {strips.Length} bad {bad}"); Assert.AreEqual(0,bad);
        // The very key a person presses: the list of seeds opens over an empty strip, and the chosen seed goes into the ground.
        var s1=strips[0]; var spot=host.land.Rest(s1.access.position); c.enabled=false; c.transform.position=spot+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); yield return new WaitForSeconds(.3f);
        var hud=Object.FindAnyObjectByType<GameHud>(); Assert.True(hud.Open(host.Nearby()),"E opens the choice of seeds"); host.Bag.Add(Item.Seeds,10);
        var no=host.Sow(HamletServer.Owner,s1,host.Sowable(host.Bag).First().item); Debug.Log("STRIP56 sow says "+no); for(float end=Time.time+60;s1.Plot.Stage!=Phase.Growing && Time.time<end;) yield return null; Assert.AreEqual(Phase.Growing,s1.Plot.Stage);
    }
}
#endif
