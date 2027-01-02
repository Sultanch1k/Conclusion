#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Whoever stands still costs next to nothing, and whoever moves is told about at once.
public class Quiet55Tests : Wire48Base
{
    [UnityTest,Timeout(120000)] public IEnumerator OnlyThoseWhoMoveAreToldAboutEachTime()
    {
        Guest("a"); Guest("b"); yield return Until(()=>host.Company.Count==2,20);
        var all=host.Company.Select(c=>c.who.GetComponent<Visitor>()).ToArray(); Assert.AreEqual(2,all.Length);
        var here=host.land.Rest(host.trader.access.position); var a=all[0]; var b=all[1];
        void Put(Visitor v,Vector3 p) { var c=v.GetComponent<CharacterController>(); c.enabled=false; v.transform.position=p; c.enabled=true; }
        Put(a,here); Put(b,here+Vector3.right*2); yield return new WaitForSeconds(2);
        var box=typeof(Link).GetMethod("Letterbox",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        var members=(System.Collections.IEnumerable)typeof(Link).GetField("members",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(Link.Current);
        object m=null; foreach(var x in members) if((Visitor)x.GetType().GetField("who").GetValue(x)==a) m=x;
        int Size() => ((System.Collections.Generic.List<byte[]>)box.Invoke(Link.Current,new[]{m})).Sum(l=>l.Length);
        int full=Link.Current.Pictures(a).Sum(l=>l.Length);
        long calm=0; int n=0; for(float end=Time.time+2;Time.time<end;n++) { calm+=Size(); yield return null; }
        Debug.Log($"QUIET full {full} average {calm/n}"); Assert.Less(calm/n,full*.7f,"the still ones are left out");
        // The one who moves is in every letter.
        int with=0; for(int i=0;i<20;i++) { Put(b,here+Vector3.right*(2+i*.1f)); yield return null; if(Size()>=43+28*2) with++; }
        Assert.GreaterOrEqual(with,19);
    }
}
#endif
