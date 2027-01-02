#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The thing of three owners: a person without a horse, a pick or coins goes from the shelf to the last word.
public class Case60PlayTests : Wire48Base
{
    [OneTimeSetUp] public void Before()=>HamletServer.Market56Wanted=true;
    [OneTimeTearDown] public void After()=>HamletServer.Market56Wanted=null;
    void Stand(Vector3 at) { var c=host.Hero.Body; c.enabled=false; c.transform.position=host.land.Rest(at)+Vector3.up*.05f; c.enabled=true; Physics.SyncTransforms(); }
    CaseData D=>host.Hero.Stable.cases;
    bool Act(int op,int n=0) { bool ok=host.CaseAct(op,n); Debug.Log($"CASE60T op {op} {n} {ok}: {host.Notice}"); return ok; }

    // In Crimea the shelf stood at the very rail: E opened the shelf and a newcomer could not get his first horse.
    [UnityTest,Timeout(120000)] public IEnumerator TheHorseOfTheInnIsUnderTheHand()
    {
        yield return new WaitForSeconds(2); var close=new List<string>(); string At(Vector3 a,Vector3 b)=>Vector3.Distance(a,b).ToString("0.0");
        foreach(var d in host.Posts56)
        {
            var q=d.transform.position; foreach(var m in host.Marks60) if(Vector3.Distance(m.transform.position,q)<6) close.Add($"{d.inn.id} {m.name} {At(m.transform.position,q)}");
            foreach(var m in host.Tables61) if(Vector3.Distance(m.transform.position,q)<5.5f) close.Add($"{d.inn.id} {m.name} {At(m.transform.position,q)}");
            foreach(var m in host.Desks56) if(Vector3.Distance(m.transform.position,q)<5) close.Add($"{d.inn.id} desk {m.name} {At(m.transform.position,q)}");
        }
        Assert.IsEmpty(close,string.Join("; ",close));
    }
    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Scout()
    {
        yield return new WaitForSeconds(2); var hits=new Collider[32]; var meshes=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.bounds.size.x<40 && m.bounds.size.z<40).Select(m=>m.bounds).ToArray();
        foreach(var s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan})
        {
            // Before the desk nearest to the ruler: every newcomer comes by.
            var ruler=host.NeighbourNamed(s switch{Side.Host=>"Іван Виговський",Side.Crown=>"Сидір",Side.Free=>"Захар",Side.Tsar=>"Гаврило",_=>"Мустафа"}).transform.position; var desk=host.Desks56.Where(d=>d.inn.side==s).OrderBy(d=>(d.transform.position-ruler).sqrMagnitude).First(); var gate=s is Side.Crown or Side.Free && NavMesh.SamplePosition(ruler,out var hall,6,NavMesh.AllAreas)?hall.position:host.BeforeDesk(desk); string best=null; float least=1e9f;
            for(float x=-34;x<=34;x+=.75f) for(float z=-34;z<=34;z+=.75f)
            {
                var at=host.land.Rest(gate+new Vector3(x,0,z)); float away=new Vector2(x,z).magnitude; if(away<5 || host.Posts56.Any(d=>Vector3.Distance(d.transform.position,at)<7) || host.Tables61.Any(d=>Vector3.Distance(d.transform.position,at)<5.5f)) continue; float slope=0; for(int a=0;a<8;a++) { var c=at+Quaternion.Euler(0,a*45,0)*Vector3.forward*1.6f; slope=Mathf.Max(slope,Mathf.Abs(host.land.Rest(c).y-at.y)); } if(slope>.2f) continue;
                var mid=at+Vector3.up*1.35f; int n=Physics.OverlapSphereNonAlloc(mid,1.15f,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); if(Enumerable.Range(0,n).Any(i=>!(hits[i] is CharacterController) && !(hits[i] is TerrainCollider))) continue;
                var box=new Bounds(at+Vector3.up*1.2f,new Vector3(3.4f,2,3.4f)); if(meshes.Any(m=>m.Intersects(box))) continue;
                if(!NavMesh.SamplePosition(at,out var f,.5f,NavMesh.AllAreas) || !NavMesh.SamplePosition(gate,out var g,2,NavMesh.AllAreas)) continue; var path=new NavMeshPath(); if(!NavMesh.CalculatePath(g.position,f.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) continue; float walk=0; for(int i=1;i<path.corners.Length;i++) walk+=Vector3.Distance(path.corners[i-1],path.corners[i]); if(walk>away*1.6f+8) continue;
                float cost=Mathf.Abs(away-(s is Side.Crown or Side.Free?16:8))+slope*10; if(cost<least) { least=cost; var way=gate-at; best=string.Format(System.Globalization.CultureInfo.InvariantCulture,"[Side.{0}]=new({1:0.0}f,{2:0.0}f,{3:0}f),",s,at.x,at.z,Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg); }
            }
            Debug.Log("SHELF60 "+(best ?? s+" NONE")+" from desk "+desk.inn.id+" ruler "+Vector3.Distance(ruler,desk.transform.position)); yield return null;
        }
    }

    [UnityTest,Explicit,Timeout(300000)] public IEnumerator Ways()
    {
        yield return new WaitForSeconds(2); var at=host.NeighbourNamed("Захар").transform.position; var way=new NavMeshPath();
        foreach(var p in host.land.places.OrderBy(p=>(p.at-new Vector2(at.x,at.z)).sqrMagnitude).Take(14)) { bool fits=host.Spots60(p,new System.Random(5),4,false,out var s); int mesh=0; for(int i=0;i<200;i++) { var q=host.land.Rest(new Vector3(p.at.x+Random.Range(-40f,40f),0,p.at.y+Random.Range(-40f,40f))); if(NavMesh.SamplePosition(q,out _,.8f,NavMesh.AllAreas)) mesh++; } Debug.Log($"WAYS60 {p.name} {(p.at-new Vector2(at.x,at.z)).magnitude:0} m fits {fits} {s?.Length} mesh {mesh}/200"); }
    }
    // On foot from the shelf to the place of every case: nobody has a horse yet.
    [UnityTest,Timeout(600000)] public IEnumerator EveryPlaceIsNearItsShelf()
    {
        yield return new WaitForSeconds(2); var bad=new List<string>();
        IEnumerator Road(string name,Vector3 from,Vector3 to,System.Action<float> tell) { var far=new Wayfinder(host.land.half); far.Aim(to); var w=new List<Vector3>(); float len=0; bool ok=false; for(int i=0;i<600 && !ok;i++) { ok=far.Reach(from,host.land,w,out len); if(!ok) yield return null; } Debug.Log($"ROAD60 {name} straight {Vector3.Distance(from,to):0} road {(ok?len:-1):0}"); tell(ok?len:9999); }
        foreach(var r in CaseBook60.all) { var p=host.land.places.First(x=>x.name==r.place); float l=0; yield return Road(r.side+" "+r.place,host.Before60(r.side),host.land.Rest(new Vector3(p.at.x,0,p.at.y)),x=>l=x); if(l>900) bad.Add(r.place+" "+l); foreach(var who in r.who) { yield return Road(r.side+"   "+who,host.Before60(r.side),host.NeighbourNamed(who).transform.position,x=>l=x); } }
        var free=host.Before60(Side.Free); foreach(var p in host.land.places.OrderBy(p=>(p.at-new Vector2(free.x,free.z)).sqrMagnitude).Take(9)) yield return Road("near Free: "+p.name+" fits "+host.Spots60(p,new System.Random(5),4,false,out _),free,host.land.Rest(new Vector3(p.at.x,0,p.at.y)),_=>{});
        Assert.AreEqual(0,bad.Count,string.Join("; ",bad));
    }
    // Where a newcomer really opens his eyes on a server: beside the inn that has his room, on the near bank for a Cossack.
    [UnityTest,Timeout(200000)] public IEnumerator ANewcomerWakesByHisOwnRoom()
    {
        int k=0; foreach(var s in new[]{Side.Free,Side.Host,Side.Crown,Side.Tsar,Side.Khan}) { var name="new"+k++; Guest(name,side:s); yield return Until(()=>host.Visitors.Exists(v=>v.Name==name),15); var v=host.Visitors.Find(x=>x.Name==name); var at=v.transform.position; yield return Until(()=>host.Registry.ByKey(v.Key)!=null,8); var inn=host.Registry.FirstInn(s); Debug.Log($"WAKE60 {s} {inn.id} {Vector2.Distance(inn.at,new(at.x,at.z)):0}"); Assert.Less(Vector2.Distance(inn.at,new(at.x,at.z)),40,s.ToString()); Assert.AreEqual(inn.id,host.Registry.ByKey(v.Key).inn); }
    }
    // On his own feet along the golden line, from the inn where a newcomer wakes to the shelf of his country: rails, bridges and doors are real here.
    [UnityTest,Timeout(600000)] public IEnumerator FromTheInnToTheShelf()
    {
        yield return new WaitForSeconds(2); var bad=new List<string>(); var c=host.Hero.Body; c.enabled=true;
        foreach(var s in new[]{Side.Free,Side.Host,Side.Crown,Side.Tsar,Side.Khan})
        {
            var inn=host.Registry.FirstInn(s); var from=host.BeforeDesk(host.Desks56.First(d=>d.inn==inn)); var to=host.Before60(s); var far=new Wayfinder(host.land.half); far.Aim(to); var way=new List<Vector3>(); Stand(from); yield return null;
            float length=0; bool reached=false; for(int i=0;i<600 && !reached;i++) { reached=far.Reach(from,host.land,way,out length); yield return null; } Assert.True(reached,s.ToString()); int n=1; int last=0; float t=0, held=0, best=1e9f; var path=new NavMeshPath(); Vector3[] near=null; int k=1; float look=0; var stuck=Vector3.zero;
            while(n<way.Count && t<400)
            {
                for(int step=0;step<12;step++)
                {
                    const float dt=.033f; t+=dt; var at=c.transform.position; while(n<way.Count && Vector2.Distance(new(at.x,at.z),new(way[n].x,way[n].z))<2.5f) n++; for(int j=n+1;j<Mathf.Min(way.Count,n+5);j++) if(Vector2.Distance(new(at.x,at.z),new(way[j].x,way[j].z))<Mathf.Max(5,Vector3.Distance(way[j-1],way[j])-1)) n=j; if(n>=way.Count) break;
                    if(t>look) { look=t+1; near=null; k=1; int m=n; while(m<way.Count-1 && Vector3.Distance(at,way[m])<14) m++; if(NavMesh.SamplePosition(at,out var p0,3,NavMesh.AllAreas) && NavMesh.SamplePosition(way[m],out var p1,4,NavMesh.AllAreas) && NavMesh.CalculatePath(p0.position,p1.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete && path.corners.Length>1) near=path.corners; }
                    while(near!=null && k<near.Length-1 && Vector2.Distance(new(at.x,at.z),new(near[k].x,near[k].z))<.6f) k++; var go=(near!=null?near[k]:way[n])-at; go.y=0; if(held>1.5f) go=Quaternion.Euler(0,held%6<3?75:-75,0)*go; c.Move(go.normalized*5*dt+Vector3.down*6*dt); float left=(way.Count-n)*1000+Vector3.Distance(at,way[n]); if(left<best-.5f || n>last) { last=n; best=left; held=0; } else held+=dt; if(held>12) { stuck=at; break; }
                }
                if(held>12) break; yield return null;
            }
            bool ok=n>=way.Count; Debug.Log($"WAY60 {s} {length:0} m in {t:0} s {(ok?"comes":"STUCK at "+stuck+" going to "+way[Mathf.Min(n,way.Count-1)])}"); if(!ok) bad.Add(s+" "+stuck); if(!ok) foreach(var x in Physics.OverlapSphere(stuck+Vector3.up,1.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) if(!(x is CharacterController)) Debug.Log($"WAY60 {s} against {x.name} of {x.transform.parent?.name} {x.GetType().Name} {x.bounds.center} {x.bounds.size}");
            if(!ok) Debug.Log($"WAY60 {s} mesh {(near==null?"none":string.Join(" ",near.Take(5)))} k {k} line {string.Join(" ",way.Skip(Mathf.Max(0,n-2)).Take(5))}");
        }
        // How far everything of a Cossack lies from each of his two inns.
        foreach(var inn in Addresses.Current.list.Where(x=>x.deed==Deed56.Inn && x.side==Side.Free)) { var from=host.BeforeDesk(host.Desks56.First(d=>d.inn==inn)); foreach(var (name,to) in new[]{("shelf",host.Before60(Side.Free)),("station",host.NeighbourNamed(host.NearestStation(from).keeper).transform.position)}) { var far=new Wayfinder(host.land.half); far.Aim(to); var w=new List<Vector3>(); float len=0; for(int i=0;i<600 && !far.Reach(from,host.land,w,out len);i++) yield return null; Debug.Log($"WAY60 inn {inn.id} {name} {host.NearestStation(from).keeper} straight {Vector3.Distance(from,to):0} road {len:0}"); } }
        Assert.AreEqual(0,bad.Count,string.Join("; ",bad));
    }
    // Every case can be walked: the shelf, the witnesses, the spots, for several people.
    [UnityTest,Timeout(600000)] public IEnumerator EveryCaseHasItsPlaces()
    {
        yield return new WaitForSeconds(2); Assert.AreEqual(15,CaseBook60.all.Length); foreach(var s in new[]{Side.Host,Side.Crown,Side.Free,Side.Tsar,Side.Khan}) { Assert.NotNull(host.StandOf(s),s.ToString()); Assert.True(NavMesh.SamplePosition(host.Before60(s),out _,1,NavMesh.AllAreas),s.ToString()); Assert.AreEqual(3,CaseBook60.all.Count(c=>c.side==s)); }
        var bad=new List<string>(); for(int no=0;no<CaseBook60.all.Length;no++)
        {
            var r=CaseBook60.all[no]; foreach(var w in r.who) Assert.NotNull(host.NeighbourNamed(w),w); var p=System.Array.Find(host.land.places,x=>x.name==r.place); Assert.NotNull(p,r.place);
            for(int seed=1;seed<4;seed++)
            {
                double t=Time.realtimeSinceStartupAsDouble; bool fits=host.Spots60(p,new System.Random(seed*977+no),4,r.kind==1,out var at); if(!fits) bad.Add($"{r.place} {seed}: {at?.Length}"); float ms=(float)(Time.realtimeSinceStartupAsDouble-t)*1000; if(at.Length==0) continue; float far=at.Max(x=>new Vector2(x.x-p.at.x,x.z-p.at.y).magnitude); if(seed==1 || ms>40) Debug.Log($"CASE60 places {r.place} {ms:0} ms, farthest {far:0} m"); Assert.Less(far,135);
                foreach(var a in at) Assert.Less(host.land.LotAt(a),0,r.place);
            }
            yield return null;
        }
        Assert.AreEqual(0,bad.Count,string.Join("; ",bad));
    }

    IEnumerator Walk(int no,int end)
    {
        var r=CaseBook60.all[no]; Assert.AreEqual(no,HamletServer.NextCase(D,r.side)); Stand(host.Before60(r.side)); yield return new WaitForSeconds(.6f);
        Assert.False(Act(HamletServer.CaseBegin,(no+1)%15),"out of turn"); Assert.True(Act(HamletServer.CaseBegin,no)); Assert.False(Act(HamletServer.CaseBegin,no)); Assert.False(Act(HamletServer.CaseHear,2),"the third comes last"); Assert.False(Act(HamletServer.CaseSolve,HamletServer.AnswerOf(r,D.seed)),"too early");
        foreach(int i in new[]{1,0,2}) { Stand(host.land.Rest(new Vector3(r.side==Side.Host?900:-900,0,300))); if(!host.ByWitness(host.Hero,r,i)) Assert.False(Act(HamletServer.CaseHear,i),"from afar"); var n=host.NeighbourNamed(r.who[i]); Stand(n.isActiveAndEnabled?n.transform.position+n.transform.forward*1.2f:host.Before60(r.side)); Assert.True(Act(HamletServer.CaseHear,i)); yield return null; }
        Assert.AreEqual(2,D.step); Assert.AreEqual(0,D.marks.Length,"places are not told early"); int right=HamletServer.AnswerOf(r,D.seed); Assert.False(Act(HamletServer.CaseSolve,right+1)); Assert.AreEqual(2,D.step); Assert.True(Act(HamletServer.CaseSolve,right)); Assert.AreEqual(3,D.step);
        if(r.kind==1) { Assert.AreEqual(1,D.marks.Length); for(int i=0;i<3;i++) { Stand(D.marks[^1]+Vector3.right); yield return Until(()=>D.marks.Length==i+2,6); } Assert.AreEqual(4,D.marks.Length); }
        int aim=System.Array.IndexOf(D.kinds,HamletServer.AimOf(r,D.seed)); Assert.GreaterOrEqual(aim,0); Assert.False(Act(HamletServer.CaseDig,aim==0?1:0),"far or empty");
        if(r.kind!=1) { int no2=(aim+1)%4; Stand(D.marks[no2]+Vector3.right*1.3f); yield return null; Assert.False(Act(HamletServer.CaseDig,no2)); Assert.AreEqual(3,D.step); }
        Stand(D.marks[aim]+Vector3.right*1.3f); yield return new WaitForSeconds(.6f); var near=host.Nearby(); Assert.NotNull(near); Assert.AreEqual(aim,near.GetComponent<CaseMark>()?.mark ?? -2,near.name); Assert.True(Act(HamletServer.CaseDig,aim)); Assert.False(Act(HamletServer.CaseDig,aim)); Assert.False(Act(HamletServer.CaseClean),"at once"); yield return new WaitForSeconds(1.7f); Assert.True(Act(HamletServer.CaseClean)); Assert.AreEqual(5,D.step); Assert.AreEqual(0,D.marks.Length);
        int coins=host.Bag[Item.Coin], gifts=host.Gifts60.Length; if(end<2) Assert.False(Act(HamletServer.CaseFinish,end),"not here"); if(end==0) Stand(host.Before60(r.side)); if(end==1) Stand(host.HeirSpot(r).Value+Vector3.forward); Assert.True(Act(HamletServer.CaseFinish,end)); Assert.False(Act(HamletServer.CaseFinish,end),"once"); Assert.AreEqual(-1,D.active);
        Assert.AreEqual(end==1?coins+HamletServer.CasePay:coins,host.Bag[Item.Coin]); Assert.AreEqual(gifts+(end==0?1:0),host.Gifts60.Length); Assert.AreEqual(end,D.Done(no).end); Stand(host.Before60(r.side)); Assert.False(Act(HamletServer.CaseBegin,no),"a closed case stays closed");
    }
    [UnityTest,Timeout(600000)] public IEnumerator ThreeCasesThreeEnds()
    {
        yield return new WaitForSeconds(2); Assert.AreEqual(0,host.Bag[Item.Horse]); int first=CaseBook60.First(Side.Khan);
        // All eight great things have masters: nobody is the worse for it here.
        for(int i=0;i<HamletServer.relics.Length;i++) { var d=host.Relic(i); d.who="other"; d.name="Інший"; }
        for(int k=0;k<3;k++) yield return Walk(first+k,(k+1)%3);
        Assert.AreEqual(3,D.done.Length); Assert.AreEqual(-1,HamletServer.NextCase(D,Side.Khan));
        // Saved and read again: the ends stay, a half-done case goes on from the same place, and nothing can be taken twice.
        int next=CaseBook60.First(Side.Host); var r=CaseBook60.all[next]; Stand(host.Before60(Side.Host)); yield return null; Assert.True(Act(HamletServer.CaseBegin,next)); foreach(int i in new[]{0,1,2}) { var n=host.NeighbourNamed(r.who[i]); Stand(n.isActiveAndEnabled?n.transform.position+n.transform.forward*1.2f:host.Before60(r.side)); Assert.True(Act(HamletServer.CaseHear,i)); } Assert.True(Act(HamletServer.CaseSolve,HamletServer.AnswerOf(r,D.seed)));
        var back=JsonUtility.FromJson<StableData>(JsonUtility.ToJson(host.Hero.Stable)).Sound(host.Horses); Assert.AreEqual(3,back.cases.done.Length); Assert.AreEqual(3,back.cases.step); CollectionAssert.AreEqual(D.marks,back.cases.marks); CollectionAssert.AreEqual(D.kinds,back.cases.kinds);
        // An old save knows nothing of it.
        Assert.AreEqual(-1,JsonUtility.FromJson<StableData>("{}").Sound(host.Horses).cases.active);
        // A mark nobody can reach any more is laid anew.
        D.marks[0]=new Vector3(D.marks[0].x,0,D.marks[0].z); int round=D.round; D.marks=new Vector3[0]; D.kinds=new int[0]; yield return Until(()=>D.marks.Length==4,8); Assert.AreEqual(round+1,D.round); Assert.AreEqual(3,D.step);
        Assert.True(Act(HamletServer.CaseLeave)); Assert.AreEqual(-1,D.active); Assert.AreEqual(3,D.done.Length);
    }

    // A guest hears of his own case only, and never of the salt.
    [UnityTest,Timeout(300000)] public IEnumerator TwoAtOneShelf()
    {
        var g=Guest("anna",side:Side.Khan); yield return Until(()=>host.Visitors.Exists(v=>v.Name=="anna"),15); var a=host.Visitors.Find(v=>v.Name=="anna"); int no=CaseBook60.First(Side.Khan); var r=CaseBook60.all[no]; Stand(host.Before60(Side.Khan)); Put(a,host.Before60(Side.Khan)+Vector3.right*.5f); yield return null;
        Assert.True(Act(HamletServer.CaseBegin,no)); host.ServeCase(a.Fighter,HamletServer.CaseBegin,no,out bool ok); Assert.True(ok); Assert.AreNotEqual(D.seed,a.Fighter.Stable.cases.seed,"everybody has his own riddle");
        foreach(var f in new[]{host.Hero,a.Fighter}) for(int i=0;i<3;i++) { f.Stable.cases.heard=7; f.Stable.cases.step=2; } host.ServeCase(a.Fighter,HamletServer.CaseSolve,HamletServer.AnswerOf(r,a.Fighter.Stable.cases.seed),out ok); Assert.True(ok); Assert.AreEqual(0,D.marks.Length); Assert.AreEqual(4,a.Fighter.Stable.cases.marks.Length);
        foreach(var b in new[]{D.seed,a.Fighter.Stable.cases.seed}) Debug.Log("CASE60 seed "+b); Assert.True(Act(HamletServer.CaseLeave));
    }

    [UnityTest,Explicit,Timeout(600000)] public IEnumerator Pictures()
    {
        Directory.CreateDirectory("D:/CONCLUSION/Checks/Look60"); var eyes=host.player.GetComponentInChildren<PlayerView>(true) ?? Object.FindAnyObjectByType<PlayerView>(FindObjectsInactive.Include); eyes.enabled=true; var hud=Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include); yield return new WaitForSeconds(3);
        var doc=Object.FindAnyObjectByType<UIDocument>(); var ui=new RenderTexture(1600,900,24); doc.panelSettings.targetTexture=ui; IEnumerator Snap(string n) { yield return new WaitForSeconds(.5f); RenderTexture.active=ui; GL.Clear(true,true,new Color(.45f,.55f,.4f)); RenderTexture.active=null; for(int j=0;j<3;j++) yield return null; var image=new Texture2D(1600,900,TextureFormat.RGB24,false); RenderTexture.active=ui; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); RenderTexture.active=null; File.WriteAllBytes("D:/CONCLUSION/Checks/Look60/"+n+".png",image.EncodeToPNG()); }
        var cam=new GameObject("eye").AddComponent<Camera>(); cam.depth=50; cam.fieldOfView=45; cam.farClipPlane=500; cam.enabled=false;
        void Take(string n,Vector3 aim,Vector3 off) { cam.transform.position=aim+off; var low=host.land.Height(cam.transform.position)+.8f; if(cam.transform.position.y<low) cam.transform.position=new(cam.transform.position.x,low,cam.transform.position.z); cam.transform.LookAt(aim); var rt=new RenderTexture(1280,720,24); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1280,720,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1280,720),0,0); t.Apply(); File.WriteAllBytes("D:/CONCLUSION/Checks/Look60/"+n+".png",t.EncodeToPNG()); cam.targetTexture=null; }
        int first=CaseBook60.First(Side.Khan); foreach(var s in new[]{Side.Khan,Side.Host,Side.Crown,Side.Free,Side.Tsar}) { Stand(host.Before60(s)+host.StandOf(s).transform.forward*2); yield return new WaitForSeconds(1.2f); var t=host.StandOf(s).transform; Take("shelf_"+s,t.position+Vector3.up*.6f,t.forward*4.5f+t.right*2+Vector3.up*1.9f); }
        for(int k=0;k<3;k++)
        {
            var r=CaseBook60.all[first+k]; Stand(host.Before60(Side.Khan)); yield return null; Assert.True(Act(HamletServer.CaseBegin,first+k)); D.heard=3; hud.OpenCase(); yield return Snap("say"+k); D.heard=7; D.step=2; yield return Snap("riddle"+k); Assert.True(Act(HamletServer.CaseSolve,HamletServer.AnswerOf(r,D.seed)));
            for(int i=0;i<3 && r.kind==1;i++) { Stand(D.marks[^1]+Vector3.right); yield return Until(()=>D.marks.Length==i+2,6); } int aim=System.Array.IndexOf(D.kinds,HamletServer.AimOf(r,D.seed)); Stand(D.marks[aim]+new Vector3(1.5f,0,1.5f)); hud.OpenCase(); yield return Snap("field"+k); for(int i=0;i<D.marks.Length;i++) Take($"mark{k}{i}",D.marks[i]+Vector3.up*.8f,new Vector3(3.2f,1.5f,4.2f));
            Assert.True(Act(HamletServer.CaseDig,aim)); hud.OpenCase(); yield return Snap("clean"+k); yield return new WaitForSeconds(1.5f); Assert.True(Act(HamletServer.CaseClean)); yield return Snap("end"+k); Stand(host.Before60(Side.Khan)); Assert.True(Act(HamletServer.CaseFinish,k==1?2:0)); yield return Snap("last"+k);
        }
        hud.Toggle(GameHud.Panel.Quests); yield return Snap("list"); doc.panelSettings.targetTexture=null;
    }
}
#endif
